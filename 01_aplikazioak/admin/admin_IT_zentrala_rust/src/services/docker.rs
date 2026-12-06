use crate::state::{DockerContainerInfo, SharedState};
use std::path::PathBuf;
use std::time::Duration;
use tokio::process::Command;
use tokio::time::timeout;

#[cfg(windows)]
const CREATE_NO_WINDOW: u32 = 0x08000000;

const ALLOWED_CONTAINERS: &[&str] = &[
    "jatetxea_mysql",
    "jatetxea_api",
    "jatetxea_web_php",
    "jatetxea_chat",
    "jatetxea_kds_tv",
    "jatetxea_odoo_postgres",
    "jatetxea_odoo_erp",
    "jatetxea_phpmyadmin",
    "jatetxea_postgreSQL_adminer",
    "jatetxea-db",
    "jatetxea-api",
    "jatetxea-web",
    "jatetxea-chat",
    "jatetxea-kds-tv",
    "db-odoo",
    "jatetxea-odoo",
    "phpmyadmin",
    "adminer",
];

pub fn is_allowed_container(name: &str) -> bool {
    ALLOWED_CONTAINERS.contains(&name)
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

pub async fn refresh_docker_status(state: SharedState) {
    let mut cmd = hidden_command("docker");
    cmd.args([
        "ps",
        "-a",
        "--format",
        "{{.Names}}|{{.Image}}|{{.State}}|{{.Status}}|{{.Ports}}",
    ]);

    let result = timeout(Duration::from_secs(4), cmd.output()).await;
    match result {
        Ok(Ok(out)) if out.status.success() => {
            let stdout = String::from_utf8_lossy(&out.stdout);
            let mut containers = Vec::new();
            for line in stdout.lines() {
                let parts: Vec<&str> = line.splitn(5, '|').collect();
                if parts.len() == 5 {
                    let name = parts[0].trim().to_string();
                    let is_project = name.starts_with("jatetxea_")
                        || is_allowed_container(&name);
                    if is_project {
                        containers.push(DockerContainerInfo {
                            name,
                            image: parts[1].trim().to_string(),
                            state: parts[2].trim().to_string(),
                            status: parts[3].trim().to_string(),
                            ports: parts[4].trim().to_string(),
                        });
                    }
                }
            }
            containers.sort_by(|a, b| a.name.cmp(&b.name));
            if let Ok(mut guard) = state.write() {
                guard.docker_available = true;
                guard.docker_containers = containers;
            }
        }
        _ => {
            if let Ok(mut guard) = state.write() {
                guard.docker_available = false;
            }
        }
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

pub async fn docker_container_action(
    state: SharedState,
    container: &str,
    action: &str,
) -> Result<String, String> {
    if !is_allowed_container(container) {
        return Err(format!("Edukiontzi izena ez dago baimenduta: {container}"));
    }
    let verb = match action {
        "start" | "stop" | "restart" => action,
        _ => return Err(format!("Ekintza ez onartua: {action}")),
    };

    if let Ok(mut g) = state.write() {
        g.docker_busy = true;
        g.push_audit("Docker", format!("{container} -> {verb} exekutatzen..."));
    }

    let mut cmd = hidden_command("docker");
    cmd.args([verb, container]);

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
            let err = String::from_utf8_lossy(&out.stderr).trim().to_string();
            Err(err)
        }
        Ok(Err(e)) => Err(format!("Docker errorea: {e}")),
        Err(_) => Err("Denbora-muga gaindituta (25s)".into()),
    };

    refresh_docker_status(state).await;
    outcome
}

pub async fn fetch_docker_logs(state: SharedState, container: &str) -> Result<String, String> {
    if !is_allowed_container(container) {
        return Err(format!("Edukiontzi izena ez dago baimenduta: {container}"));
    }

    let mut cmd = hidden_command("docker");
    cmd.args(["logs", "--tail", "80", container]);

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
        Ok(Err(e)) => Err(format!("Ezin izan dira log-ak irakurri: {e}")),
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
