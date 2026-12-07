use crate::state::{SharedState, VBoxVmInfo};
use std::path::PathBuf;
use std::time::Duration;
use tokio::process::Command;
use tokio::time::timeout;

#[cfg(windows)]
const CREATE_NO_WINDOW: u32 = 0x08000000;

pub const MANAGED_VMS: &[(&str, &str, &str)] = &[
    ("Erronka-OPNsense", "FreeBSD / OPNsense", "Suebakia · VLAN 10/20/30/99"),
    ("Erronka-WinServer2025", "Windows Server 2025", "IP 192.168.10.5 · AD DC · DNS · DHCP (10–254) · MySQL"),
    ("Erronka-Ubuntu", "Ubuntu Server", "IP 192.168.20.5 · DMZ · Apache/PHP · .NET API"),
    ("Erronka-Windows11-Pro", "Windows 11 Pro", "Aplikazioen makina · DHCP 192.168.10.10–254"),
];

pub fn is_allowed_vm(name: &str) -> bool {
    MANAGED_VMS.iter().any(|(vm, _, _)| *vm == name)
}

fn find_vboxmanage() -> PathBuf {
    let win_default = PathBuf::from(r"C:\Program Files\Oracle\VirtualBox\VBoxManage.exe");
    if win_default.exists() {
        return win_default;
    }
    PathBuf::from("VBoxManage")
}

fn hidden_vbox_cmd() -> Command {
    let mut cmd = Command::new(find_vboxmanage());
    #[cfg(windows)]
    {
        cmd.creation_flags(CREATE_NO_WINDOW);
    }
    cmd
}

fn parse_vm_names(stdout: &str) -> Vec<String> {
    stdout
        .lines()
        .filter_map(|line| {
            let start = line.find('"')? + 1;
            let rest = &line[start..];
            let end = rest.find('"')?;
            Some(rest[..end].to_string())
        })
        .collect()
}

async fn query_vm_state(name: &str, in_running_list: bool) -> String {
    match timeout(
        Duration::from_secs(4),
        hidden_vbox_cmd()
            .args(["showvminfo", name, "--machinereadable"])
            .output(),
    )
    .await
    {
        Ok(Ok(out)) if out.status.success() => {
            let stdout = String::from_utf8_lossy(&out.stdout);
            for line in stdout.lines() {
                if let Some(rest) = line.strip_prefix("VMState=\"") {
                    if let Some(val) = rest.strip_suffix('"') {
                        return val.to_string();
                    }
                }
            }
            if in_running_list {
                "running".into()
            } else {
                "poweroff".into()
            }
        }
        _ => {
            if in_running_list {
                "running".into()
            } else {
                "poweroff".into()
            }
        }
    }
}

pub async fn refresh_vbox_status(state: SharedState) {
    let list_all = timeout(Duration::from_secs(4), hidden_vbox_cmd().args(["list", "vms"]).output()).await;
    let list_running = timeout(
        Duration::from_secs(4),
        hidden_vbox_cmd().args(["list", "runningvms"]).output(),
    )
    .await;

    match (list_all, list_running) {
        (Ok(Ok(all_out)), Ok(Ok(run_out))) if all_out.status.success() => {
            let installed = parse_vm_names(&String::from_utf8_lossy(&all_out.stdout));
            let running_list = parse_vm_names(&String::from_utf8_lossy(&run_out.stdout));

            let mut handles = Vec::with_capacity(MANAGED_VMS.len());
            for &(name, os, role) in MANAGED_VMS {
                let is_inst = installed.iter().any(|n| n == name);
                let in_run = running_list.iter().any(|n| n == name);
                handles.push(tokio::spawn(async move {
                    let vm_state = if is_inst {
                        query_vm_state(name, in_run).await
                    } else {
                        "missing".into()
                    };
                    VBoxVmInfo {
                        name: name.into(),
                        os: os.into(),
                        role: role.into(),
                        installed: is_inst,
                        running: vm_state == "running",
                        vm_state,
                    }
                }));
            }

            let mut vms = Vec::with_capacity(handles.len());
            for h in handles {
                if let Ok(info) = h.await {
                    vms.push(info);
                }
            }

            if let Ok(mut guard) = state.write() {
                guard.vbox_available = true;
                guard.vbox_vms = vms;
            }
        }
        _ => {
            let fallback = MANAGED_VMS
                .iter()
                .map(|(name, os, role)| VBoxVmInfo {
                    name: (*name).into(),
                    os: (*os).into(),
                    role: (*role).into(),
                    installed: false,
                    running: false,
                    vm_state: "missing".into(),
                })
                .collect();
            if let Ok(mut guard) = state.write() {
                guard.vbox_available = false;
                if guard.vbox_vms.is_empty() {
                    guard.vbox_vms = fallback;
                }
            }
        }
    }
}

pub async fn vbox_vm_action(state: SharedState, vm: &str, action: &str) -> Result<String, String> {
    if !is_allowed_vm(vm) {
        return Err(format!("VM izena ez dago baimenduta: {vm}"));
    }

    let args: Vec<&str> = match action {
        "start" | "start-headless" => vec!["startvm", vm, "--type", "headless"],
        "start-gui" => vec!["startvm", vm, "--type", "gui"],
        "resume" => vec!["controlvm", vm, "resume"],
        "pause" => vec!["controlvm", vm, "pause"],
        "stop" => vec!["controlvm", vm, "acpipowerbutton"],
        "poweroff" => vec!["controlvm", vm, "poweroff"],
        _ => return Err(format!("VM ekintza ez onartua: {action}")),
    };

    if let Ok(mut g) = state.write() {
        g.vbox_busy = true;
        g.push_audit("VirtualBox", format!("{vm} -> {action} exekutatzen..."));
    }

    let res = timeout(Duration::from_secs(30), hidden_vbox_cmd().args(&args).output()).await;

    if let Ok(mut g) = state.write() {
        g.vbox_busy = false;
    }

    let outcome = match res {
        Ok(Ok(out)) if out.status.success() => {
            let msg = format!("{vm} ({action}) burutu da");
            if let Ok(mut g) = state.write() {
                g.push_audit("VirtualBox", &msg);
            }
            Ok(msg)
        }
        Ok(Ok(out)) => Err(String::from_utf8_lossy(&out.stderr).trim().to_string()),
        Ok(Err(e)) => Err(format!("VBoxManage errorea: {e}")),
        Err(_) => Err("VBoxManage denbora-muga gaindituta (30s)".into()),
    };

    refresh_vbox_status(state).await;
    outcome
}

pub async fn vbox_infra_group_action(state: SharedState, action: &str) -> Result<String, String> {
    let core_vms = ["Erronka-OPNsense", "Erronka-WinServer2025", "Erronka-Ubuntu"];
    let mut results = Vec::new();
    for vm in core_vms {
        match vbox_vm_action(state.clone(), vm, action).await {
            Ok(m) => results.push(m),
            Err(e) => results.push(format!("{vm}: {e}")),
        }
    }
    Ok(results.join(" | "))
}

pub fn start_vbox_monitor_loop(state: SharedState) {
    tokio::spawn(async move {
        loop {
            refresh_vbox_status(state.clone()).await;
            tokio::time::sleep(Duration::from_secs(8)).await;
        }
    });
}
