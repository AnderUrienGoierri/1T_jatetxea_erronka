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

async fn query_vm_details(name: &str, in_running_list: bool) -> (String, bool, bool) {
    let default_state = if in_running_list {
        "running".to_string()
    } else {
        "poweroff".to_string()
    };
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
            let mut vm_state = default_state;
            let mut nic1 = false;
            let mut nic2 = false;
            for line in stdout.lines() {
                if let Some(rest) = line.strip_prefix("VMState=\"") {
                    if let Some(val) = rest.strip_suffix('"') {
                        vm_state = val.to_string();
                    }
                } else if line == "cableconnected1=\"on\"" {
                    nic1 = true;
                } else if line == "cableconnected2=\"on\"" {
                    nic2 = true;
                }
            }
            (vm_state, nic1, nic2)
        }
        _ => (default_state, false, false),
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
                    let (vm_state, nic1_connected, nic2_connected) = if is_inst {
                        query_vm_details(name, in_run).await
                    } else {
                        ("missing".into(), false, false)
                    };
                    VBoxVmInfo {
                        name: name.into(),
                        os: os.into(),
                        role: role.into(),
                        installed: is_inst,
                        running: vm_state == "running",
                        vm_state,
                        nic1_connected,
                        nic2_connected,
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
                    nic1_connected: false,
                    nic2_connected: false,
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

pub async fn vbox_set_win11_network_mode(state: SharedState, mode: &str) -> Result<String, String> {
    let vm = "Erronka-Windows11-Pro";
    let (nic1, nic2, label) = match mode {
        "physical" => ("on", "off", "Sare Fisikoa (NAT / Tailscale)"),
        "virtual" => ("off", "on", "Sare Birtuala (intlan)"),
        _ => return Err(format!("Sare modu ezezaguna: {mode}")),
    };

    let is_running = state
        .read()
        .ok()
        .and_then(|g| g.vbox_vms.iter().find(|v| v.name == vm).map(|v| v.running))
        .unwrap_or(false);

    if let Ok(mut g) = state.write() {
        g.vbox_busy = true;
        g.push_audit("VirtualBox", format!("{vm} sarea aldatzen -> {label}..."));
    }

    let outcome = if is_running {
        let r1 = timeout(
            Duration::from_secs(10),
            hidden_vbox_cmd().args(["controlvm", vm, "setlinkstate1", nic1]).output(),
        )
        .await;
        let r2 = timeout(
            Duration::from_secs(10),
            hidden_vbox_cmd().args(["controlvm", vm, "setlinkstate2", nic2]).output(),
        )
        .await;
        let _ = timeout(
            Duration::from_secs(10),
            hidden_vbox_cmd().args(["controlvm", vm, "setlinkstate3", "off"]).output(),
        )
        .await;
        match (r1, r2) {
            (Ok(Ok(o1)), Ok(Ok(o2))) if o1.status.success() && o2.status.success() => {
                Ok(format!("{vm} -> {label}"))
            }
            (Ok(Ok(o1)), _) if !o1.status.success() => {
                Err(String::from_utf8_lossy(&o1.stderr).trim().to_string())
            }
            (_, Ok(Ok(o2))) if !o2.status.success() => {
                Err(String::from_utf8_lossy(&o2.stderr).trim().to_string())
            }
            _ => Err("Ezin izan da VirtualBox sare-kablea aldatu".into()),
        }
    } else {
        let r = timeout(
            Duration::from_secs(10),
            hidden_vbox_cmd()
                .args([
                    "modifyvm",
                    vm,
                    "--cableconnected1",
                    nic1,
                    "--cableconnected2",
                    nic2,
                    "--cableconnected3",
                    "off",
                ])
                .output(),
        )
        .await;
        match r {
            Ok(Ok(out)) if out.status.success() => Ok(format!("{vm} -> {label}")),
            Ok(Ok(out)) => Err(String::from_utf8_lossy(&out.stderr).trim().to_string()),
            Ok(Err(e)) => Err(format!("VBoxManage errorea: {e}")),
            Err(_) => Err("VBoxManage denbora-muga gaindituta".into()),
        }
    };

    if let Ok(mut g) = state.write() {
        g.vbox_busy = false;
        match &outcome {
            Ok(m) => g.push_audit("VirtualBox", m),
            Err(e) => g.push_audit("VirtualBox", format!("Errorea ({vm}): {e}")),
        }
    }

    refresh_vbox_status(state).await;
    outcome
}

pub fn start_vbox_monitor_loop(state: SharedState) {
    tokio::spawn(async move {
        loop {
            refresh_vbox_status(state.clone()).await;
            tokio::time::sleep(Duration::from_secs(8)).await;
        }
    });
}
