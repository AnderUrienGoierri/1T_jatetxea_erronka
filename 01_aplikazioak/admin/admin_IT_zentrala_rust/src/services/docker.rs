use crate::state::{DockerContainerInfo, SharedState};
use std::path::PathBuf;
use std::time::Duration;
use tokio::process::Command;
use tokio::time::timeout;

#[cfg(windows)]
const CREATE_NO_WINDOW: u32 = 0x08000000;

pub fn is_allowed_container(name: &str) -> bool {
    !name.is_empty()
        && !name.starts_with('-')
        && name
            .chars()
            .all(|c| c.is_ascii_alphanumeric() || matches!(c, '_' | '-' | '.'))
}

fn dmz_ssh_password() -> Option<String> {
    std::env::var("JATETXEA_DMZ_SSH_PASSWORD")
        .ok()
        .filter(|s| !s.is_empty())
}

fn locate_compose_dir() -> Option<PathBuf> {
    let candidates = [
        PathBuf::from("../../.."),
        PathBuf::from("."),
    ];
    for c in candidates {
        if c.join("docker-compose.yml").exists() {
            return Some(c);
        }
    }
    if let Ok(exe) = std::env::current_exe() {
        let mut dir = exe.parent().map(PathBuf::from);
        for _ in 0..7 {
            if let Some(ref cur) = dir {
                if cur.join("docker-compose.yml").exists() {
                    return Some(cur.clone());
                }
                dir = cur.parent().map(PathBuf::from);
            }
        }
    }
    None
}

fn hidden_command(program: &str) -> Command {
    let mut cmd = Command::new(program);
    #[cfg(windows)]
    {
        cmd.creation_flags(CREATE_NO_WINDOW);
    }
    cmd
}

fn parse_docker_ps_output(
    stdout: &str,
    host_label: &str,
    ssh_target: Option<&str>,
) -> Vec<DockerContainerInfo> {
    let mut containers = Vec::new();
    for line in stdout.lines() {
        let parts: Vec<&str> = line.splitn(5, '|').collect();
        if parts.len() == 5 {
            let name = parts[0].trim().to_string();
            if is_allowed_container(&name) {
                containers.push(DockerContainerInfo {
                    name,
                    image: parts[1].trim().to_string(),
                    state: parts[2].trim().to_string(),
                    status: parts[3].trim().to_string(),
                    ports: parts[4].trim().to_string(),
                    host_label: host_label.to_string(),
                    ssh_target: ssh_target.map(|s| s.to_string()),
                });
            }
        }
    }
    containers
}

async fn fetch_local_docker() -> (bool, Vec<DockerContainerInfo>) {
    let mut cmd = hidden_command("docker");
    cmd.args([
        "ps",
        "-a",
        "--format",
        "{{.Names}}|{{.Image}}|{{.State}}|{{.Status}}|{{.Ports}}",
    ]);
    match timeout(Duration::from_secs(3), cmd.output()).await {
        Ok(Ok(out)) if out.status.success() => {
            let stdout = String::from_utf8_lossy(&out.stdout);
            (true, parse_docker_ps_output(&stdout, "Portatila (Docker)", None))
        }
        _ => (false, Vec::new()),
    }
}

async fn fetch_remote_docker_ssh(
    ssh_args: &[&str],
    ssh_target_id: &str,
    host_label: &str,
) -> (bool, Vec<DockerContainerInfo>) {
    let mut cmd = hidden_command("ssh");
    cmd.args([
        "-o",
        "BatchMode=yes",
        "-o",
        "ConnectTimeout=3",
        "-o",
        "StrictHostKeyChecking=no",
    ]);
    cmd.args(ssh_args);
    cmd.arg("docker ps -a --format '{{.Names}}|{{.Image}}|{{.State}}|{{.Status}}|{{.Ports}}'");

    match timeout(Duration::from_secs(8), cmd.output()).await {
        Ok(Ok(out)) if out.status.success() => {
            let stdout = String::from_utf8_lossy(&out.stdout);
            (true, parse_docker_ps_output(&stdout, host_label, Some(ssh_target_id)))
        }
        _ => (false, Vec::new()),
    }
}

async fn fetch_remote_docker_plink(
    host_label: &str,
) -> (bool, Vec<DockerContainerInfo>) {
    if let Some(pw) = dmz_ssh_password() {
        let mut cmd = hidden_command("plink");
        cmd.args([
            "-batch",
            "-hostkey",
            "SHA256:3nM9tMb550sBmCN7RkHUoP4Gl661zvhM9yE3XvJ2j8c",
            "-pw",
            &pw,
            "taldea1@192.168.20.5",
            "docker ps -a --format '{{.Names}}|{{.Image}}|{{.State}}|{{.Status}}|{{.Ports}}'",
        ]);
        if let Ok(Ok(out)) = timeout(Duration::from_secs(5), cmd.output()).await {
            if out.status.success() {
                let stdout = String::from_utf8_lossy(&out.stdout);
                return (
                    true,
                    parse_docker_ps_output(&stdout, host_label, Some("plink:taldea1@192.168.20.5")),
                );
            }
        }
    }

    fetch_remote_docker_ssh(
        &["taldea1@192.168.20.5"],
        "taldea1@192.168.20.5",
        host_label,
    )
    .await
}

async fn fetch_ubuntu_vm_docker() -> (bool, Vec<DockerContainerInfo>) {
    let vm_up = timeout(
        Duration::from_millis(400),
        tokio::net::TcpStream::connect("127.0.0.1:2230"),
    )
    .await
    .map(|r| r.is_ok())
    .unwrap_or(false);
    if !vm_up {
        return (false, Vec::new());
    }
    for user in ["ander", "taldea1", "ubuntu", "jatetxea"] {
        let target = format!("{user}@127.0.0.1");
        let ssh_id = format!("-p 2230 {user}@127.0.0.1");
        let (ok, list) = fetch_remote_docker_ssh(
            &["-p", "2230", &target],
            &ssh_id,
            "Ubuntu VM (127.0.0.1:2230)",
        )
        .await;
        if ok {
            return (true, list);
        }
    }
    (false, Vec::new())
}

pub async fn refresh_docker_status(state: SharedState) {
    let ((local_ok, mut local_list), (dmz_ok, mut dmz_list), (vm_ok, mut vm_list)) = tokio::join!(
        fetch_local_docker(),
        fetch_remote_docker_plink("Eskola Ubuntu (192.168.20.5)"),
        fetch_ubuntu_vm_docker()
    );

    let mut containers = Vec::new();
    containers.append(&mut dmz_list);
    containers.append(&mut vm_list);
    containers.append(&mut local_list);
    containers.sort_by(|a, b| a.host_label.cmp(&b.host_label).then_with(|| a.name.cmp(&b.name)));

    let available = !containers.is_empty() || local_ok || dmz_ok || vm_ok;
    if let Ok(mut guard) = state.write() {
        guard.docker_available = available;
        guard.docker_containers = containers;
    }
}

pub async fn docker_compose_all(state: SharedState, action: &str) -> Result<String, String> {
    let args: Vec<&str> = match action {
        "up" | "start" => vec!["compose", "up", "-d"],
        "down" | "stop" => vec!["compose", "down"],
        "restart" => vec!["compose", "restart"],
        _ => return Err(format!("Ekintza ez onartua: {action}")),
    };

    let Some(compose_dir) = locate_compose_dir() else {
        return Err("Ez da docker-compose.yml aurkitu biltegiaren erroan".into());
    };

    if let Ok(mut g) = state.write() {
        g.docker_busy = true;
        g.push_audit("Docker", format!("docker {} abiarazten...", args.join(" ")));
    }

    let mut cmd = hidden_command("docker");
    cmd.args(&args).current_dir(compose_dir);

    let res = timeout(Duration::from_secs(90), cmd.output()).await;

    if let Ok(mut g) = state.write() {
        g.docker_busy = false;
    }

    let outcome = match res {
        Ok(Ok(out)) if out.status.success() => {
            let msg = format!("docker {} arrakastaz burutu da", args.join(" "));
            if let Ok(mut g) = state.write() {
                g.push_audit("Docker", &msg);
            }
            Ok(msg)
        }
        Ok(Ok(out)) => {
            let err = String::from_utf8_lossy(&out.stderr).trim().to_string();
            if let Ok(mut g) = state.write() {
                g.push_audit("Docker", format!("Errorea ({action}): {err}"));
            }
            Err(err)
        }
        Ok(Err(e)) => Err(format!("Ezin izan da docker exekutatu: {e}")),
        Err(_) => Err("Docker komandoak denbora-muga (90s) gainditu du".into()),
    };

    refresh_docker_status(state).await;
    outcome
}

fn lookup_ssh_target(state: &SharedState, container: &str) -> Option<String> {
    state
        .read()
        .ok()
        .and_then(|g| {
            g.docker_containers
                .iter()
                .find(|c| c.name == container)
                .and_then(|c| c.ssh_target.clone())
        })
}

fn build_docker_cmd(ssh_target: Option<&str>, docker_args: &[&str]) -> Command {
    if let Some(target) = ssh_target {
        if let Some(plink_target) = target.strip_prefix("plink:") {
            if let Some(pw) = dmz_ssh_password() {
                let mut cmd = hidden_command("plink");
                cmd.args([
                    "-batch",
                    "-hostkey",
                    "SHA256:3nM9tMb550sBmCN7RkHUoP4Gl661zvhM9yE3XvJ2j8c",
                    "-pw",
                    &pw,
                    plink_target,
                ]);
                cmd.arg(format!("docker {}", docker_args.join(" ")));
                return cmd;
            }
            let mut cmd = hidden_command("ssh");
            cmd.args([
                "-o",
                "BatchMode=yes",
                "-o",
                "ConnectTimeout=4",
                "-o",
                "StrictHostKeyChecking=no",
                plink_target,
            ]);
            cmd.arg(format!("docker {}", docker_args.join(" ")));
            return cmd;
        }
        let mut cmd = hidden_command("ssh");
        cmd.args([
            "-o",
            "BatchMode=yes",
            "-o",
            "ConnectTimeout=4",
            "-o",
            "StrictHostKeyChecking=no",
        ]);
        for part in target.split_whitespace() {
            cmd.arg(part);
        }
        cmd.arg(format!("docker {}", docker_args.join(" ")));
        cmd
    } else {
        let mut cmd = hidden_command("docker");
        cmd.args(docker_args);
        cmd
    }
}

fn format_ssh_auth_hint(ssh_target: Option<&str>) -> &'static str {
    let is_dmz = ssh_target.is_some_and(|t| t.contains("192.168.20.5"));
    if is_dmz && dmz_ssh_password().is_none() {
        " (Ezarri JATETXEA_DMZ_SSH_PASSWORD ingurune-aldagaia edo konfiguratu SSH gako bidezko sarbidea)"
    } else {
        ""
    }
}

pub async fn docker_container_action(
    state: SharedState,
    container: &str,
    ssh_target: Option<String>,
    action: &str,
) -> Result<String, String> {
    if !is_allowed_container(container) {
        return Err(format!("Edukiontzi izena ez dago baimenduta: {container}"));
    }
    let verb = match action {
        "start" | "stop" | "restart" => action,
        _ => return Err(format!("Ekintza ez onartua: {action}")),
    };

    let ssh_target = ssh_target.or_else(|| lookup_ssh_target(&state, container));

    if let Ok(mut g) = state.write() {
        g.docker_busy = true;
        g.push_audit("Docker", format!("{container} -> {verb} exekutatzen..."));
    }

    let mut cmd = build_docker_cmd(ssh_target.as_deref(), &[verb, container]);

    let res = timeout(Duration::from_secs(25), cmd.output()).await;

    if let Ok(mut g) = state.write() {
        g.docker_busy = false;
    }

    let outcome = match res {
        Ok(Ok(out)) if out.status.success() => {
            let msg = format!("{container} ({verb}) burutu da");
            if let Ok(mut g) = state.write() {
                g.push_audit("Docker", &msg);
            }
            Ok(msg)
        }
        Ok(Ok(out)) => {
            let err = format!(
                "{}{}",
                String::from_utf8_lossy(&out.stderr).trim(),
                format_ssh_auth_hint(ssh_target.as_deref())
            );
            Err(err)
        }
        Ok(Err(e)) => Err(format!(
            "Docker errorea: {e}{}",
            format_ssh_auth_hint(ssh_target.as_deref())
        )),
        Err(_) => Err("Denbora-muga gaindituta (25s)".into()),
    };

    refresh_docker_status(state).await;
    outcome
}

pub async fn fetch_docker_logs(
    state: SharedState,
    container: &str,
    ssh_target: Option<String>,
) -> Result<String, String> {
    if !is_allowed_container(container) {
        return Err(format!("Edukiontzi izena ez dago baimenduta: {container}"));
    }

    let ssh_target = ssh_target.or_else(|| lookup_ssh_target(&state, container));
    let mut cmd = build_docker_cmd(ssh_target.as_deref(), &["logs", "--tail", "80", container]);

    match timeout(Duration::from_secs(6), cmd.output()).await {
        Ok(Ok(out)) => {
            let mut combined = String::new();
            combined.push_str(&String::from_utf8_lossy(&out.stdout));
            if !out.stderr.is_empty() {
                if !combined.is_empty() {
                    combined.push('\n');
                }
                combined.push_str(&String::from_utf8_lossy(&out.stderr));
            }
            if combined.trim().is_empty() {
                combined = "(Ez dago log mezurik edukiontzi honetan)".into();
            }
            if let Ok(mut g) = state.write() {
                g.docker_logs_target = Some(container.to_string());
                g.docker_logs_text = combined.clone();
            }
            Ok(combined)
        }
        Ok(Err(e)) => Err(format!(
            "Ezin izan dira log-ak irakurri: {e}{}",
            format_ssh_auth_hint(ssh_target.as_deref())
        )),
        Err(_) => Err("Log-ak eskuratzean denbora-muga gainditu da".into()),
    }
}

pub fn start_docker_monitor_loop(state: SharedState) {
    tokio::spawn(async move {
        loop {
            refresh_docker_status(state.clone()).await;
            tokio::time::sleep(Duration::from_secs(6)).await;
        }
    });
}
