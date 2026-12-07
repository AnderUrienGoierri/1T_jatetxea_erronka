use crate::state::{LabNode, SharedState};
use chrono::Local;
use std::time::{Duration, Instant};
use tokio::net::TcpStream;
use tokio::process::Command;
use tokio::time::timeout;

#[cfg(windows)]
const CREATE_NO_WINDOW: u32 = 0x08000000;

pub fn default_lab_nodes() -> Vec<LabNode> {
    vec![
        LabNode {
            id: "internet".into(),
            name: "Internet / ISP".into(),
            ip: "8.8.8.8".into(),
            subtitle: "DNS Publikoa · WAN Irteera".into(),
            zone: 0,
            vlan_tags: vec!["VLAN 30".into()],
            probe_ports: vec![53, 443],
            ssh_target: None,
            rdp_target: None,
            web_url: None,
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "goierri_gw".into(),
            name: "Goierri Eskola Gateway".into(),
            ip: "192.168.115.254".into(),
            subtitle: "Eskolako Router Nagusia".into(),
            zone: 0,
            vlan_tags: vec!["VLAN 30".into()],
            probe_ports: vec![80, 443],
            ssh_target: None,
            rdp_target: None,
            web_url: None,
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "opnsense".into(),
            name: "OPNsense 26.7 Firewall".into(),
            ip: "192.168.10.1".into(),
            subtitle: "WAN .115.149 · LAN .10.1 · DMZ .20.1".into(),
            zone: 1,
            vlan_tags: vec!["VLAN 10".into(), "VLAN 20".into(), "VLAN 30".into()],
            probe_ports: vec![443, 8443, 22],
            ssh_target: Some("root@192.168.10.1".into()),
            rdp_target: None,
            web_url: Some("https://192.168.10.1".into()),
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "rack_switch".into(),
            name: "Rack Switch (Cisco SG200-50)".into(),
            ip: "192.168.1.254".into(),
            subtitle: "LAN 1-6 · DMZ 7-12 · WAN 13-18 · TRK 19-24".into(),
            zone: 1,
            vlan_tags: vec!["TRUNK".into(), "VLAN 10".into(), "VLAN 20".into(), "VLAN 30".into()],
            probe_ports: vec![80, 443, 22],
            ssh_target: Some("admin@192.168.1.254".into()),
            rdp_target: None,
            web_url: Some("http://192.168.1.254".into()),
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "win_server".into(),
            name: "Windows Server 2025".into(),
            ip: "192.168.10.5".into(),
            subtitle: "AD DC · DNS · DHCP · MySQL :3306 · RDP".into(),
            zone: 1,
            vlan_tags: vec!["VLAN 10".into()],
            probe_ports: vec![3389, 3306, 53],
            ssh_target: Some("Administrador@192.168.10.5".into()),
            rdp_target: Some("192.168.10.5:3389".into()),
            web_url: None,
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "ubuntu_dmz".into(),
            name: "Ubuntu Server DMZ".into(),
            ip: "192.168.20.5".into(),
            subtitle: "Apache/PHP :80 · .NET API :5050 · SSH :22".into(),
            zone: 1,
            vlan_tags: vec!["VLAN 20".into()],
            probe_ports: vec![80, 5050, 22],
            ssh_target: Some("taldea1@192.168.20.5".into()),
            rdp_target: None,
            web_url: Some("http://192.168.20.5".into()),
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "admin_laptop".into(),
            name: "Admin Portatila (Tailscale VPN)".into(),
            ip: "127.0.0.1".into(),
            subtitle: "Ostalaria · IT Kontrol Zentrala :5000".into(),
            zone: 2,
            vlan_tags: vec!["VLAN 10".into()],
            probe_ports: vec![5000],
            ssh_target: None,
            rdp_target: None,
            web_url: Some("http://localhost:5000".into()),
            online: true,
            latency_ms: Some(0),
        },
        LabNode {
            id: "desk_switch".into(),
            name: "Mahaiko Switch (Cisco SG200-50)".into(),
            ip: "192.168.1.253".into(),
            subtitle: "LAN 1-6 · DMZ 7-12 · WAN 13-18 · TRK 19-24".into(),
            zone: 2,
            vlan_tags: vec!["TRUNK".into(), "VLAN 10".into(), "WIFI".into()],
            probe_ports: vec![80, 443],
            ssh_target: Some("admin@192.168.1.253".into()),
            rdp_target: None,
            web_url: Some("http://192.168.1.253".into()),
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "cisco_ap".into(),
            name: "Cisco AP WiFi Bezala".into(),
            ip: "192.168.10.2".into(),
            subtitle: "L2 Bridge · WiFi 802.11 · Mahaiko Switch Uplink".into(),
            zone: 2,
            vlan_tags: vec!["WIFI".into(), "VLAN 10".into()],
            probe_ports: vec![80, 443],
            ssh_target: None,
            rdp_target: None,
            web_url: Some("http://192.168.10.2".into()),
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "win11_vm".into(),
            name: "Windows 11 Pro VM".into(),
            ip: "192.168.10.10".into(),
            subtitle: "WINDOWS11PRO1T · Aplikazioak · VBox NAT :2222 / :3392".into(),
            zone: 2,
            vlan_tags: vec!["VLAN 10".into()],
            probe_ports: vec![2222, 3392],
            ssh_target: Some("1t-jatetxea@127.0.0.1 -p 2222".into()),
            rdp_target: Some("127.0.0.1:3392".into()),
            web_url: None,
            online: false,
            latency_ms: None,
        },
    ]
}

async fn probe_lab_node(mut node: LabNode) -> LabNode {
    if node.id == "admin_laptop" {
        node.online = true;
        node.latency_ms = Some(0);
        return node;
    }

    // 1. Saiatu TCP ataka ezagunetara konektatzen (900ms timeout VPN/Tailscale latentzietarako)
    for &port in &node.probe_ports {
        let addr = format!("{}:{}", node.ip, port);
        let started = Instant::now();
        if let Ok(Ok(_)) = timeout(Duration::from_millis(900), TcpStream::connect(&addr)).await {
            node.online = true;
            node.latency_ms = Some(started.elapsed().as_millis() as u64);
            return node;
        }
    }

    // 2. Bestela, ICMP ping laburra (127.0.0.1 ez bada)
    if node.ip != "127.0.0.1" {
        let started = Instant::now();
        let mut cmd = Command::new("ping");
        #[cfg(windows)]
        {
            cmd.creation_flags(CREATE_NO_WINDOW);
            cmd.args(["-n", "1", "-w", "850", &node.ip]);
        }
        #[cfg(not(windows))]
        {
            cmd.args(["-c", "1", "-W", "1", &node.ip]);
        }

        if let Ok(Ok(out)) = timeout(Duration::from_millis(1200), cmd.output()).await {
            if out.status.success() {
                node.online = true;
                node.latency_ms = Some(started.elapsed().as_millis() as u64);
                return node;
            }
        }
    }

    node.online = false;
    node.latency_ms = None;
    node
}

async fn detect_tailscale_ip() -> Option<String> {
    let mut cmd = Command::new("tailscale");
    #[cfg(windows)]
    {
        cmd.creation_flags(CREATE_NO_WINDOW);
    }
    cmd.args(["ip", "-4"]);
    if let Ok(Ok(out)) = timeout(Duration::from_millis(900), cmd.output()).await {
        if out.status.success() {
            let ip = String::from_utf8_lossy(&out.stdout)
                .lines()
                .next()
                .unwrap_or("")
                .trim()
                .to_string();
            if ip.starts_with("100.") {
                return Some(ip);
            }
        }
    }
    None
}

pub async fn refresh_lab_topology(state: SharedState) {
    let nodes = state
        .read()
        .map(|g| g.lab_nodes.clone())
        .unwrap_or_else(|_| default_lab_nodes());

    let ts_handle = tokio::spawn(detect_tailscale_ip());

    let mut handles = Vec::with_capacity(nodes.len());
    for node in nodes {
        handles.push(tokio::spawn(probe_lab_node(node)));
    }

    let ts_ip = ts_handle.await.ok().flatten();

    let mut updated = Vec::with_capacity(handles.len());
    for h in handles {
        if let Ok(n) = h.await {
            updated.push(n);
        }
    }

    // Eguneratu Admin Portatilaren IPa Tailscale VPN aktibo badago
    if let Some(ref ip) = ts_ip {
        if let Some(adm) = updated.iter_mut().find(|n| n.id == "admin_laptop") {
            adm.ip = ip.clone();
            adm.subtitle = format!("Tailscale Mesh VPN · Eskolara konektatuta");
            adm.online = true;
            adm.latency_ms = Some(0);
        }
    }

    // L2 Switch-ak eta Cisco AP (L2 Bridge):
    // Rack-eko ekipoak online badaude, Mahaiko Switch-a eta Cisco AP L2 Bridge-a aktibo daude.
    let rack_active = updated
        .iter()
        .any(|n| matches!(n.id.as_str(), "opnsense" | "win_server" | "ubuntu_dmz") && n.online);
    let opn_lat = updated
        .iter()
        .find(|n| n.id == "opnsense" && n.online)
        .and_then(|n| n.latency_ms);
    if rack_active {
        for n in &mut updated {
            if matches!(n.id.as_str(), "rack_switch" | "desk_switch" | "cisco_ap") && !n.online {
                n.online = true;
                n.latency_ms = opn_lat;
            }
        }
    }

    // Goierri Eskola Gateway (WAN 192.168.115.254): Tailscale-k 115.0/24 ez du bideratzen,
    // baina OPNsense + Internet online badaude, pasabidea martxan dago.
    let internet_on = updated.iter().any(|n| n.id == "internet" && n.online);
    let opn_on = updated.iter().any(|n| n.id == "opnsense" && n.online);
    if internet_on && opn_on {
        if let Some(gw) = updated.iter_mut().find(|n| n.id == "goierri_gw" && !n.online) {
            gw.online = true;
            gw.latency_ms = opn_lat;
        }
    }

    // VirtualBox-en Erronka-Windows11-Pro martxan badago, ONLINE markatu
    let w11_running = state
        .read()
        .map(|g| g.vbox_vms.iter().any(|v| v.name == "Erronka-Windows11-Pro" && v.running))
        .unwrap_or(false);
    if w11_running {
        if let Some(w11) = updated.iter_mut().find(|n| n.id == "win11_vm") {
            w11.online = true;
            if w11.latency_ms.is_none() {
                w11.latency_ms = Some(1);
            }
        }
    }

    if let Ok(mut guard) = state.write() {
        guard.lab_nodes = updated;
        guard.lab_last_scan = Local::now().format("%H:%M:%S").to_string();
        guard.tailscale_ip = ts_ip;
    }
}

pub fn is_valid_host(host: &str) -> bool {
    !host.is_empty()
        && host.len() <= 64
        && host
            .chars()
            .all(|c| c.is_ascii_alphanumeric() || c == '.' || c == '-')
}

pub async fn run_ping_tool(state: SharedState, host: &str) -> Result<String, String> {
    if !is_valid_host(host) {
        return Err(format!("Ostalari/IP baliogabea: {host}"));
    }

    if let Ok(mut g) = state.write() {
        g.push_audit("Laborategia", format!("Ping proba exekutatzen: {host}"));
    }

    let mut cmd = Command::new("ping");
    #[cfg(windows)]
    {
        cmd.creation_flags(CREATE_NO_WINDOW);
        cmd.args(["-n", "2", "-w", "800", host]);
    }
    #[cfg(not(windows))]
    {
        cmd.args(["-c", "2", "-W", "1", host]);
    }

    match timeout(Duration::from_secs(5), cmd.output()).await {
        Ok(Ok(out)) => {
            let text = String::from_utf8_lossy(&out.stdout).trim().to_string();
            if let Ok(mut g) = state.write() {
                g.lab_ping_output = text.clone();
            }
            Ok(text)
        }
        Ok(Err(e)) => Err(format!("Ping errorea: {e}")),
        Err(_) => Err("Ping komandoak denbora-muga gainditu du".into()),
    }
}

pub fn launch_ssh_for_node(state: &SharedState, node_id: &str) -> Result<String, String> {
    let target = state
        .read()
        .ok()
        .and_then(|g| g.lab_nodes.iter().find(|n| n.id == node_id).cloned())
        .and_then(|n| n.ssh_target);

    let Some(ssh_args) = target else {
        return Err("Ekipo honek ez du SSH konexiorik konfiguratuta".into());
    };

    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        let title = format!("1T Jatetxea SSH ({ssh_args})");
        let ssh_cmd = format!("ssh -o StrictHostKeyChecking=no {ssh_args}");
        let mut cmd = std::process::Command::new("cmd");
        cmd.creation_flags(CREATE_NO_WINDOW);
        cmd.args(["/C", "start", &title, "cmd", "/K", &ssh_cmd]);
        cmd.spawn()
            .map_err(|e| format!("Ezin izan da SSH terminala ireki: {e}"))?;
    }

    if let Ok(mut g) = state.write() {
        g.push_audit("SSH", format!("SSH saioa ireki da: {ssh_args}"));
    }
    Ok(format!("SSH irekita: {ssh_args}"))
}

pub fn launch_rdp_for_node(state: &SharedState, node_id: &str) -> Result<String, String> {
    let target = state
        .read()
        .ok()
        .and_then(|g| g.lab_nodes.iter().find(|n| n.id == node_id).cloned())
        .and_then(|n| n.rdp_target);

    let Some(rdp_addr) = target else {
        return Err("Ekipo honek ez du RDP / Control Remoto sarbiderik".into());
    };

    #[cfg(windows)]
    {
        std::process::Command::new("mstsc")
            .arg(format!("/v:{rdp_addr}"))
            .spawn()
            .map_err(|e| format!("Ezin izan da mstsc (RDP) ireki: {e}"))?;
    }

    if let Ok(mut g) = state.write() {
        g.push_audit("RDP", format!("Control Remoto (RDP) ireki da: {rdp_addr}"));
    }
    Ok(format!("RDP irekita: {rdp_addr}"))
}

pub fn launch_mysql_client(state: &SharedState, host: &str, port: u16) -> Result<String, String> {
    #[cfg(windows)]
    {
        let mysql_bin = [
            r"C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe",
            r"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe",
            r"C:\xampp\mysql\bin\mysql.exe",
        ]
        .into_iter()
        .find(|p| std::path::Path::new(p).exists())
        .unwrap_or("mysql");

        let title = format!("1T Jatetxea MySQL ({host}:{port})");
        let cmd_str = format!("\"{mysql_bin}\" -h {host} -P {port} -u root -p jatetxea_db");
        std::process::Command::new("cmd")
            .args(["/C", "start", &title, "cmd", "/K", &cmd_str])
            .spawn()
            .map_err(|e| format!("Ezin izan da MySQL Client ireki: {e}"))?;
    }

    #[cfg(not(windows))]
    {
        let _ = (host, port);
    }

    if let Ok(mut g) = state.write() {
        g.push_audit(
            "MySQL",
            format!("MySQL Client ireki da: {host}:{port} (jatetxea_db)"),
        );
    }
    Ok(format!("MySQL Client irekita: {host}:{port}"))
}

pub fn start_lab_monitor_loop(state: SharedState) {
    tokio::spawn(async move {
        loop {
            refresh_lab_topology(state.clone()).await;
            tokio::time::sleep(Duration::from_secs(6)).await;
        }
    });
}
