use crate::services::vbox::MANAGED_VMS;
use crate::state::{SetupCheckItem, SetupState, SetupVmItem, SharedState};
use chrono::Local;
use std::path::{Path, PathBuf};
use std::time::Duration;
use tokio::io::{AsyncBufReadExt, BufReader};
use tokio::process::Command;
use tokio::time::timeout;

#[cfg(windows)]
const CREATE_NO_WINDOW: u32 = 0x08000000;

fn hidden_cmd(program: &str) -> Command {
    let mut cmd = Command::new(program);
    #[cfg(windows)]
    {
        cmd.creation_flags(CREATE_NO_WINDOW);
    }
    cmd
}

pub fn find_project_root() -> PathBuf {
    if let Ok(exe) = std::env::current_exe() {
        let mut dir = exe.parent().map(PathBuf::from);
        for _ in 0..7 {
            if let Some(ref cur) = dir {
                if cur.join("docker-compose.yml").exists() && cur.join("01_aplikazioak").exists() {
                    return cur.clone();
                }
                dir = cur.parent().map(PathBuf::from);
            }
        }
    }
    if let Ok(cwd) = std::env::current_dir() {
        let mut dir = Some(cwd);
        for _ in 0..7 {
            if let Some(ref cur) = dir {
                if cur.join("docker-compose.yml").exists() && cur.join("01_aplikazioak").exists() {
                    return cur.clone();
                }
                dir = cur.parent().map(PathBuf::from);
            }
        }
    }
    let fallback = PathBuf::from(r"C:\Dev\GoierriEskola\1T_jatetxea_erronka");
    if fallback.exists() {
        return fallback;
    }
    std::env::current_dir().unwrap_or_else(|_| PathBuf::from("."))
}

pub fn detect_ova_folder(project_root: &Path) -> String {
    let mut candidates: Vec<PathBuf> = Vec::new();
    if let Some(parent) = project_root.parent() {
        candidates.push(parent.join("Erronka_VMs"));
    }
    candidates.push(project_root.join("Erronka_VMs"));
    for drive in ["E", "D", "F", "C"] {
        candidates.push(PathBuf::from(format!(r"{drive}:\Erronka_VMs")));
    }

    for c in candidates {
        if c.is_dir() {
            return c.to_string_lossy().to_string();
        }
    }
    r"E:\Erronka_VMs".into()
}

fn find_vboxmanage() -> PathBuf {
    let win_default = PathBuf::from(r"C:\Program Files\Oracle\VirtualBox\VBoxManage.exe");
    if win_default.exists() {
        return win_default;
    }
    PathBuf::from("VBoxManage")
}

async fn probe_command_version(program: &str, args: &[&str]) -> Option<String> {
    let mut cmd = hidden_cmd(program);
    cmd.args(args);
    match timeout(Duration::from_secs(4), cmd.output()).await {
        Ok(Ok(out)) if out.status.success() => {
            let stdout = String::from_utf8_lossy(&out.stdout).trim().to_string();
            let stderr = String::from_utf8_lossy(&out.stderr).trim().to_string();
            let combined = if !stdout.is_empty() { stdout } else { stderr };
            let first_line = combined.lines().next().unwrap_or("Instalatuta").trim();
            Some(first_line.chars().take(72).collect())
        }
        _ => None,
    }
}

async fn check_tool(
    id: &str,
    name: &str,
    description: &str,
    required: bool,
    winget_id: &str,
    download_url: &str,
    program: &str,
    args: &[&str],
    fallback_paths: &[&str],
) -> SetupCheckItem {
    let mut version = probe_command_version(program, args).await;
    if version.is_none() {
        for p in fallback_paths {
            if Path::new(p).exists() {
                version = probe_command_version(p, args).await.or_else(|| Some("Instalatuta".into()));
                if version.is_some() {
                    break;
                }
            }
        }
    }

    SetupCheckItem {
        id: id.into(),
        name: name.into(),
        description: description.into(),
        required,
        installed: version.is_some(),
        version: version.unwrap_or_else(|| "Instalatu gabe".into()),
        winget_id: winget_id.into(),
        download_url: download_url.into(),
    }
}

fn desktop_shortcut_path() -> Option<PathBuf> {
    if let Ok(profile) = std::env::var("USERPROFILE") {
        return Some(
            PathBuf::from(profile)
                .join("Desktop")
                .join("1T Jatetxea - Admin IT Zentrala.lnk"),
        );
    }
    None
}

fn is_configured_for_this_machine(project_root: &Path) -> bool {
    let marker = project_root.join("konfigurazioa_amaituta.json");
    let Ok(content) = std::fs::read_to_string(marker) else {
        return false;
    };
    let Ok(json) = serde_json::from_str::<serde_json::Value>(&content) else {
        return false;
    };
    let current_host = std::env::var("COMPUTERNAME").unwrap_or_default();
    let saved_host = json
        .get("Makina")
        .and_then(|v| v.as_str())
        .unwrap_or_default();
    !current_host.is_empty() && current_host.eq_ignore_ascii_case(saved_host)
}

pub fn append_setup_log(state: &SharedState, line: impl AsRef<str>) {
    let ts = Local::now().format("%H:%M:%S");
    let formatted = format!("[{ts}] {}\n", line.as_ref());
    if let Ok(mut g) = state.write() {
        g.setup.log_output.push_str(&formatted);
        if g.setup.log_output.len() > 40_000 {
            let mut cut = g.setup.log_output.len() - 32_000;
            while cut < g.setup.log_output.len() && !g.setup.log_output.is_char_boundary(cut) {
                cut += 1;
            }
            g.setup.log_output.drain(..cut);
        }
    }
}

pub async fn run_setup_scan(state: SharedState) {
    if let Ok(mut g) = state.write() {
        g.setup.scanning = true;
    }

    let project_root = find_project_root();
    let existing_ova_dir = state
        .read()
        .map(|g| g.setup.ova_folder.clone())
        .unwrap_or_default();
    let ova_folder = if !existing_ova_dir.trim().is_empty() && Path::new(existing_ova_dir.trim()).is_dir() {
        existing_ova_dir
    } else {
        detect_ova_folder(&project_root)
    };

    let vbox_path = find_vboxmanage().to_string_lossy().to_string();

    let (
        winget_ok,
        vbox_item,
        docker_item,
        dotnet_item,
        java_item,
        node_item,
        git_item,
        putty_item,
        tailscale_item,
    ) = tokio::join!(
        probe_command_version("winget", &["--version"]),
        check_tool(
            "virtualbox",
            "Oracle VirtualBox",
            "4 makina birtualak (OPNsense, WinServer2025, Ubuntu, Win11) exekutatzeko",
            true,
            "Oracle.VirtualBox",
            "https://www.virtualbox.org/wiki/Downloads",
            &vbox_path,
            &["--version"],
            &[r"C:\Program Files\Oracle\VirtualBox\VBoxManage.exe"],
        ),
        check_tool(
            "docker",
            "Docker Desktop",
            "Edukiontzi lokalak (MySQL, API, Web PHP, Txat, Odoo) kudeatzeko",
            true,
            "Docker.DockerDesktop",
            "https://www.docker.com/products/docker-desktop/",
            "docker",
            &["--version"],
            &[r"C:\Program Files\Docker\Docker\resources\bin\docker.exe"],
        ),
        check_tool(
            "dotnet",
            ".NET 10 SDK",
            "REST API nagusia (net10.0) eta Admin IT Zentrala .NET (net10.0) eraikitzeko",
            true,
            "Microsoft.DotNet.SDK.10",
            "https://dotnet.microsoft.com/download/dotnet/10.0",
            "dotnet",
            &["--version"],
            &[r"C:\Program Files\dotnet\dotnet.exe"],
        ),
        check_tool(
            "java",
            "Java JDK 21 (Temurin)",
            "Admin Desktop JavaFX eta Txat aplikazioak exekutatzeko",
            true,
            "EclipseAdoptium.Temurin.21.JDK",
            "https://adoptium.net/temurin/releases/?version=21",
            "java",
            &["-version"],
            &[],
        ),
        check_tool(
            "node",
            "Node.js LTS",
            "Txat zerbitzaria eta web tresnak exekutatzeko",
            false,
            "OpenJS.NodeJS.LTS",
            "https://nodejs.org/",
            "node",
            &["--version"],
            &[r"C:\Program Files\nodejs\node.exe"],
        ),
        check_tool(
            "git",
            "Git",
            "Proiektuaren kodea sinkronizatzeko eta eguneratzeko",
            false,
            "Git.Git",
            "https://git-scm.com/downloads",
            "git",
            &["--version"],
            &[r"C:\Program Files\Git\cmd\git.exe"],
        ),
        check_tool(
            "putty",
            "PuTTY / plink",
            "Ubuntu DMZ zerbitzarira SSH bidez konektatzeko",
            false,
            "PuTTY.PuTTY",
            "https://www.chiark.greenend.org.uk/~sgtatham/putty/latest.html",
            "plink",
            &["-V"],
            &[r"C:\Program Files\PuTTY\plink.exe"],
        ),
        check_tool(
            "tailscale",
            "Tailscale VPN",
            "Eskolako laborategi fisikora urrunetik konektatzeko (aukerakoa)",
            false,
            "Tailscale.Tailscale",
            "https://tailscale.com/download/windows",
            "tailscale",
            &["version"],
            &[r"C:\Program Files\Tailscale\tailscale.exe"],
        ),
    );

    let docker_daemon_running = if docker_item.installed {
        timeout(
            Duration::from_secs(3),
            hidden_cmd("docker").args(["info", "--format", "{{.ServerVersion}}"]).output(),
        )
        .await
        .map(|r| r.map(|o| o.status.success()).unwrap_or(false))
        .unwrap_or(false)
    } else {
        false
    };

    let installed_vm_names: Vec<String> = if vbox_item.installed {
        match timeout(
            Duration::from_secs(5),
            hidden_cmd(&vbox_path).args(["list", "vms"]).output(),
        )
        .await
        {
            Ok(Ok(out)) if out.status.success() => String::from_utf8_lossy(&out.stdout)
                .lines()
                .filter_map(|line| {
                    let s = line.find('"')? + 1;
                    let rest = &line[s..];
                    let e = rest.find('"')?;
                    Some(rest[..e].to_string())
                })
                .collect(),
            _ => Vec::new(),
        }
    } else {
        Vec::new()
    };

    let ova_dir_path = Path::new(&ova_folder);
    let vm_items: Vec<SetupVmItem> = MANAGED_VMS
        .iter()
        .map(|&(name, os, role)| {
            let installed = installed_vm_names.iter().any(|n| n == name);
            let ova_candidate = ova_dir_path.join(format!("{name}.ova"));
            let ova_found = ova_candidate.is_file();
            let ova_size_gb = if ova_found {
                std::fs::metadata(&ova_candidate)
                    .map(|m| m.len() as f64 / (1024.0 * 1024.0 * 1024.0))
                    .unwrap_or(0.0)
            } else {
                0.0
            };
            SetupVmItem {
                name: name.into(),
                os: os.into(),
                role: role.into(),
                installed,
                ova_path: if ova_found {
                    Some(ova_candidate.to_string_lossy().to_string())
                } else {
                    None
                },
                ova_size_gb,
            }
        })
        .collect();

    let tools = vec![
        vbox_item,
        docker_item,
        dotnet_item,
        java_item,
        node_item,
        git_item,
        putty_item,
        tailscale_item,
    ];

    let missing_required_tools = tools.iter().filter(|t| t.required && !t.installed).count();
    let missing_vms = vm_items.iter().filter(|v| !v.installed).count();
    let shortcut_exists = desktop_shortcut_path().map(|p| p.exists()).unwrap_or(false);
    let machine_configured = is_configured_for_this_machine(&project_root);
    let needs_attention = missing_required_tools > 0 || missing_vms > 0 || !machine_configured;

    if let Ok(mut g) = state.write() {
        let prev_log = g.setup.log_output.clone();
        let prev_busy = g.setup.busy;
        let prev_auto_prompted = g.setup.auto_prompted;
        g.setup = SetupState {
            scanned: true,
            scanning: false,
            busy: prev_busy,
            winget_available: winget_ok.is_some(),
            docker_daemon_running,
            project_root: project_root.to_string_lossy().to_string(),
            ova_folder,
            shortcut_exists,
            machine_configured,
            needs_attention,
            auto_prompted: prev_auto_prompted,
            last_scan: Local::now().format("%H:%M:%S").to_string(),
            tools,
            vms: vm_items,
            log_output: prev_log,
        };
        g.push_audit(
            "Instalazioa",
            format!(
                "Sistemaren azterketa eginda: {missing_required_tools} tresna beharrezko falta, {missing_vms} VM falta"
            ),
        );
    }
}

async fn run_streaming_command(
    state: &SharedState,
    program: &str,
    args: &[String],
    cwd: Option<&Path>,
) -> Result<(), String> {
    let mut cmd = hidden_cmd(program);
    cmd.args(args)
        .stdout(std::process::Stdio::piped())
        .stderr(std::process::Stdio::piped());
    if let Some(dir) = cwd {
        cmd.current_dir(dir);
    }

    let mut child = cmd
        .spawn()
        .map_err(|e| format!("Ezin izan da '{program}' abiarazi: {e}"))?;

    let stdout = child.stdout.take();
    let stderr = child.stderr.take();

    let st1 = state.clone();
    let out_task = tokio::spawn(async move {
        if let Some(out) = stdout {
            let mut reader = BufReader::new(out).lines();
            while let Ok(Some(line)) = reader.next_line().await {
                let clean = line.trim();
                if !clean.is_empty() {
                    append_setup_log(&st1, clean);
                }
            }
        }
    });

    let st2 = state.clone();
    let err_task = tokio::spawn(async move {
        if let Some(err) = stderr {
            let mut reader = BufReader::new(err).lines();
            while let Ok(Some(line)) = reader.next_line().await {
                let clean = line.trim();
                if !clean.is_empty() {
                    append_setup_log(&st2, clean);
                }
            }
        }
    });

    let status = child
        .wait()
        .await
        .map_err(|e| format!("Prozesuaren errorea: {e}"))?;
    let _ = tokio::join!(out_task, err_task);

    if status.success() {
        Ok(())
    } else {
        Err(format!("Irteera-kodea: {:?}", status.code()))
    }
}

pub async fn install_tool_via_winget(state: SharedState, tool_name: String, winget_id: String) {
    if let Ok(mut g) = state.write() {
        if g.setup.busy {
            return;
        }
        g.setup.busy = true;
        g.push_audit("Instalazioa", format!("Winget instalazioa abiarazi da: {tool_name} ({winget_id})"));
    }

    append_setup_log(&state, format!("=== {tool_name} instalatzen ({winget_id}) ==="));
    let args: Vec<String> = vec![
        "install".into(),
        "--id".into(),
        winget_id.clone(),
        "-e".into(),
        "--source".into(),
        "winget".into(),
        "--accept-package-agreements".into(),
        "--accept-source-agreements".into(),
    ];

    match run_streaming_command(&state, "winget", &args, None).await {
        Ok(()) => append_setup_log(&state, format!("[OK] {tool_name} ondo instalatu da.")),
        Err(e) => append_setup_log(&state, format!("[ERROREA] {tool_name} instalazioak huts egin du: {e}")),
    }

    if let Ok(mut g) = state.write() {
        g.setup.busy = false;
    }
    run_setup_scan(state).await;
}

pub async fn install_all_missing_tools(state: SharedState, include_optional: bool) {
    let targets: Vec<(String, String)> = match state.read() {
        Ok(g) => {
            if g.setup.busy {
                return;
            }
            g.setup
                .tools
                .iter()
                .filter(|t| !t.installed && (include_optional || t.required))
                .map(|t| (t.name.clone(), t.winget_id.clone()))
                .collect()
        }
        Err(_) => return,
    };

    if targets.is_empty() {
        append_setup_log(&state, "[OK] Ez dago instalatzeko tresnarik.");
        return;
    }

    if let Ok(mut g) = state.write() {
        g.setup.busy = true;
        g.push_audit(
            "Instalazioa",
            format!("{} tresna falta instalatzen Winget bidez...", targets.len()),
        );
    }

    for (name, winget_id) in targets {
        append_setup_log(&state, format!("=== {name} instalatzen ({winget_id}) ==="));
        let args: Vec<String> = vec![
            "install".into(),
            "--id".into(),
            winget_id,
            "-e".into(),
            "--source".into(),
            "winget".into(),
            "--accept-package-agreements".into(),
            "--accept-source-agreements".into(),
        ];
        match run_streaming_command(&state, "winget", &args, None).await {
            Ok(()) => append_setup_log(&state, format!("[OK] {name} instalatuta.")),
            Err(e) => append_setup_log(&state, format!("[OHARRA] {name}: {e}")),
        }
    }

    if let Ok(mut g) = state.write() {
        g.setup.busy = false;
    }
    run_setup_scan(state).await;
}

pub async fn import_single_vm(state: SharedState, vm_name: String, ova_path: String) {
    if let Ok(mut g) = state.write() {
        if g.setup.busy {
            return;
        }
        g.setup.busy = true;
        g.push_audit("VirtualBox", format!("{vm_name} inportatzen ({ova_path})..."));
    }

    let vbox = find_vboxmanage().to_string_lossy().to_string();
    append_setup_log(&state, format!("=== {vm_name} inportatzen VirtualBox-era ==="));
    append_setup_log(&state, format!("Fitxategia: {ova_path}"));

    let args = vec!["import".into(), ova_path];
    match run_streaming_command(&state, &vbox, &args, None).await {
        Ok(()) => append_setup_log(&state, format!("[OK] {vm_name} ondo inportatu da VirtualBox-era.")),
        Err(e) => append_setup_log(&state, format!("[ERROREA] {vm_name} inportatzean: {e}")),
    }

    if let Ok(mut g) = state.write() {
        g.setup.busy = false;
    }
    crate::services::vbox::refresh_vbox_status(state.clone()).await;
    run_setup_scan(state).await;
}

pub async fn import_all_missing_vms(state: SharedState) {
    let targets: Vec<(String, String)> = match state.read() {
        Ok(g) => {
            if g.setup.busy {
                return;
            }
            g.setup
                .vms
                .iter()
                .filter(|v| !v.installed)
                .filter_map(|v| v.ova_path.clone().map(|p| (v.name.clone(), p)))
                .collect()
        }
        Err(_) => return,
    };

    if targets.is_empty() {
        append_setup_log(&state, "[OHARRA] Ez da inportatzeko .ova fitxategirik aurkitu.");
        return;
    }

    if let Ok(mut g) = state.write() {
        g.setup.busy = true;
        g.push_audit(
            "VirtualBox",
            format!("{} makina birtual inportatzen...", targets.len()),
        );
    }

    let vbox = find_vboxmanage().to_string_lossy().to_string();
    for (name, ova_path) in targets {
        append_setup_log(&state, format!("=== {name} inportatzen ({ova_path}) ==="));
        let args = vec!["import".into(), ova_path];
        match run_streaming_command(&state, &vbox, &args, None).await {
            Ok(()) => append_setup_log(&state, format!("[OK] {name} ondo inportatu da.")),
            Err(e) => append_setup_log(&state, format!("[ERROREA] {name}: {e}")),
        }
    }

    if let Ok(mut g) = state.write() {
        g.setup.busy = false;
    }
    crate::services::vbox::refresh_vbox_status(state.clone()).await;
    run_setup_scan(state).await;
}

pub async fn prepare_project_environment(state: SharedState, include_docker_build: bool) {
    let project_root = find_project_root();
    if let Ok(mut g) = state.write() {
        if g.setup.busy {
            return;
        }
        g.setup.busy = true;
        g.push_audit("Instalazioa", "Proiektuaren ingurunea prestatzen...");
    }

    append_setup_log(&state, "=== Proiektuaren prestaketa abiarazten ===");

    // 1. Mahaigaineko lasterbidea sortu
    let exe_path = project_root.join("Admin_IT_Zentrala.exe");
    let icon_path = project_root.join(r"01_aplikazioak\admin\admin_IT_zentrala_rust\assets\admin_it_zentrala_rust.ico");
    if let Some(shortcut_path) = desktop_shortcut_path() {
        let ps_script = format!(
            "$ws = New-Object -ComObject WScript.Shell; \
             $s = $ws.CreateShortcut('{}'); \
             $s.TargetPath = '{}'; \
             $s.WorkingDirectory = '{}'; \
             $s.Description = '1T Jatetxea - IT Kontrol Zentrala'; \
             if (Test-Path '{}') {{ $s.IconLocation = '{},0' }}; \
             $s.Save()",
            shortcut_path.to_string_lossy().replace('\'', "''"),
            exe_path.to_string_lossy().replace('\'', "''"),
            project_root.to_string_lossy().replace('\'', "''"),
            icon_path.to_string_lossy().replace('\'', "''"),
            icon_path.to_string_lossy().replace('\'', "''"),
        );
        let args = vec![
            "-NoProfile".into(),
            "-ExecutionPolicy".into(),
            "Bypass".into(),
            "-Command".into(),
            ps_script,
        ];
        match run_streaming_command(&state, "powershell", &args, None).await {
            Ok(()) => append_setup_log(&state, "[OK] Mahaigaineko lasterbidea sortu da."),
            Err(e) => append_setup_log(&state, format!("[OHARRA] Lasterbidea sortzean: {e}")),
        }
    }

    // 2. Docker sarea eta compose eraikuntza (aukerakoa)
    if include_docker_build {
        append_setup_log(&state, "Docker sarea egiaztatzen (jatetxea_net)...");
        let _ = run_streaming_command(
            &state,
            "docker",
            &["network".into(), "create".into(), "jatetxea_net".into()],
            Some(&project_root),
        )
        .await;

        append_setup_log(&state, "Docker irudiak jaisten eta eraikitzen (docker compose build)...");
        match run_streaming_command(
            &state,
            "docker",
            &["compose".into(), "build".into()],
            Some(&project_root),
        )
        .await
        {
            Ok(()) => append_setup_log(&state, "[OK] Docker irudiak prest daude."),
            Err(e) => append_setup_log(&state, format!("[OHARRA] Docker build: {e}")),
        }
    }

    // 3. konfigurazioa_amaituta.json eguneratu makina honentzat
    let host = std::env::var("COMPUTERNAME").unwrap_or_else(|_| "Ostalaria".into());
    let user = std::env::var("USERNAME").unwrap_or_else(|_| "erabiltzailea".into());
    let marker = serde_json::json!({
        "Proiektua": "1T Jatetxea Erronka",
        "ProiektuBidea": project_root.to_string_lossy(),
        "Bertsioa": "2.0.0",
        "InstalazioData": Local::now().format("%Y-%m-%d %H:%M:%S").to_string(),
        "Erabiltzailea": user,
        "Makina": host,
        "Egoera": "KONFIGURATUA_ETA_PREST"
    });
    let marker_path = project_root.join("konfigurazioa_amaituta.json");
    match std::fs::write(
        &marker_path,
        serde_json::to_string_pretty(&marker).unwrap_or_default(),
    ) {
        Ok(()) => append_setup_log(&state, format!("[OK] Konfigurazioa gordeta: {}", marker_path.display())),
        Err(e) => append_setup_log(&state, format!("[ERROREA] Ezin izan da konfigurazioa gorde: {e}")),
    }

    if let Ok(mut g) = state.write() {
        g.setup.busy = false;
    }
    run_setup_scan(state).await;
}

pub fn start_initial_setup_scan(state: SharedState) {
    tokio::spawn(async move {
        run_setup_scan(state).await;
    });
}
