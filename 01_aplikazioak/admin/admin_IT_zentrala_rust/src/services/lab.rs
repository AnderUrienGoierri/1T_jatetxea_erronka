use crate::state::{HostWifiInfo, LabNode, SharedState};
use chrono::Local;
use std::net::IpAddr;
use std::time::{Duration, Instant};
use sysinfo::Networks;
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
            subtitle: "WAN 192.168.115.159 · LAN .10.1 · DMZ .20.1".into(),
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
            name: "Admin Portatila (Lokala)".into(),
            ip: "127.0.0.1".into(),
            subtitle: "Ostalaria · IT Kontrol Zentrala :5001".into(),
            zone: 2,
            vlan_tags: vec!["VLAN 10".into()],
            probe_ports: vec![5001],
            ssh_target: None,
            rdp_target: None,
            web_url: Some("http://localhost:5001".into()),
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
            ip: "192.168.20.2".into(),
            subtitle: "L2 Bridge · WiFi 802.11 · Mahaiko Switch Uplink".into(),
            zone: 2,
            vlan_tags: vec!["WIFI".into(), "VLAN 10".into()],
            probe_ports: vec![80, 443],
            ssh_target: None,
            rdp_target: None,
            web_url: Some("http://192.168.20.2".into()),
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

pub fn default_virtual_lab_nodes() -> Vec<LabNode> {
    vec![
        LabNode {
            id: "v_internet".into(),
            name: "Internet / ISP".into(),
            ip: "8.8.8.8".into(),
            subtitle: "DNS Publikoa · WAN Irteera".into(),
            zone: 0,
            vlan_tags: vec!["WAN".into()],
            probe_ports: vec![53, 443],
            ssh_target: None,
            rdp_target: None,
            web_url: None,
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "v_host_wifi".into(),
            name: "Ostalariaren Wi-Fi Sarea".into(),
            ip: "DHCP".into(),
            subtitle: "Sare Nagusia · NAT Bridge".into(),
            zone: 0,
            vlan_tags: vec!["WIFI".into(), "WAN".into()],
            probe_ports: vec![],
            ssh_target: None,
            rdp_target: None,
            web_url: None,
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "v_opnsense".into(),
            name: "Erronka-OPNsense".into(),
            ip: "192.168.10.1".into(),
            subtitle: "LAN .10.1 · DMZ .20.1 · NAT :8443 / SSH :2231".into(),
            zone: 1,
            vlan_tags: vec!["WAN".into(), "intlan".into(), "intdmz".into(), "NAT".into()],
            probe_ports: vec![8443, 2231],
            ssh_target: Some("root@127.0.0.1 -p 2231".into()),
            rdp_target: None,
            web_url: Some("http://127.0.0.1:8443".into()),
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "v_vbox_switch".into(),
            name: "VirtualBox Switch".into(),
            ip: "192.168.10.0/24 · .20.0/24".into(),
            subtitle: "intlan + intdmz · NAT Port Forwarding".into(),
            zone: 1,
            vlan_tags: vec!["intlan".into(), "intdmz".into(), "NAT".into()],
            probe_ports: vec![],
            ssh_target: None,
            rdp_target: None,
            web_url: None,
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "v_win_server".into(),
            name: "Erronka-WinServer2025".into(),
            ip: "192.168.10.5".into(),
            subtitle: "AD DC · MySQL :3306 · NAT RDP :3391 / SSH :2232".into(),
            zone: 1,
            vlan_tags: vec!["intlan".into(), "NAT".into()],
            probe_ports: vec![3391, 3309, 2232],
            ssh_target: Some("ander@127.0.0.1 -p 2232".into()),
            rdp_target: Some("127.0.0.1:3391".into()),
            web_url: None,
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "v_ubuntu_dmz".into(),
            name: "Erronka-Ubuntu (DMZ)".into(),
            ip: "192.168.20.5".into(),
            subtitle: "API :5050 · Web :80 · NAT :5051 / SSH :2230".into(),
            zone: 1,
            vlan_tags: vec!["intdmz".into(), "NAT".into()],
            probe_ports: vec![5051, 8088, 2230],
            ssh_target: Some("ander@127.0.0.1 -p 2230".into()),
            rdp_target: None,
            web_url: Some("http://127.0.0.1:5051/swagger".into()),
            online: false,
            latency_ms: None,
        },
        LabNode {
            id: "v_admin_laptop".into(),
            name: "Admin Portatila (Ostalaria)".into(),
            ip: "127.0.0.1".into(),
            subtitle: "IT Kontrol Zentrala (:5001) · VirtualBox Host".into(),
            zone: 2,
            vlan_tags: vec!["WIFI".into(), "NAT".into()],
            probe_ports: vec![5001],
            ssh_target: None,
            rdp_target: None,
            web_url: Some("http://localhost:5001".into()),
            online: true,
            latency_ms: Some(0),
        },
        LabNode {
            id: "v_win11_vm".into(),
            name: "Erronka-Windows11-Pro".into(),
            ip: "192.168.10.10".into(),
            subtitle: "intlan DHCP · NAT RDP :3392 / SSH :2222".into(),
            zone: 2,
            vlan_tags: vec!["intlan".into(), "WIFI".into(), "NAT".into()],
            probe_ports: vec![2222, 3392],
            ssh_target: Some("1t-jatetxea@127.0.0.1 -p 2222".into()),
            rdp_target: Some("127.0.0.1:3392".into()),
            web_url: None,
            online: false,
            latency_ms: None,
        },
    ]
}

async fn detect_host_wifi() -> HostWifiInfo {
    let mut info = HostWifiInfo::default();

    // Bilatu ostalariaren sare-IP aktiboa (Wi-Fi interfazea lehenetsiz)
    let networks = Networks::new_with_refreshed_list();
    let mut fallback_ip = String::new();
    for (iface, data) in networks.iter() {
        let iface_lower = iface.to_lowercase();
        let is_wifi = iface_lower.contains("wi-fi") || iface_lower.contains("wifi") || iface_lower.contains("wlan");
        let is_virtual = iface_lower.contains("virtualbox")
            || iface_lower.contains("vethernet")
            || iface_lower.contains("vmware")
            || iface_lower.contains("tailscale")
            || iface_lower.contains("loopback");
        for ip_net in data.ip_networks() {
            let IpAddr::V4(v4) = ip_net.addr else { continue };
            let oct = v4.octets();
            if oct[0] == 127 || (oct[0] == 169 && oct[1] == 254) || oct[0] == 100 {
                continue;
            }
            let ip_str = v4.to_string();
            if is_wifi && info.ip.is_empty() {
                info.ip = ip_str;
            } else if !is_virtual && fallback_ip.is_empty() {
                fallback_ip = ip_str;
            }
        }
    }
    if info.ip.is_empty() {
        info.ip = fallback_ip;
    }

    #[cfg(windows)]
    {
        let mut cmd = Command::new("netsh");
        cmd.creation_flags(CREATE_NO_WINDOW);
        cmd.args(["wlan", "show", "interfaces"]);
        if let Ok(Ok(out)) = timeout(Duration::from_millis(1200), cmd.output()).await {
            if out.status.success() {
                let text = String::from_utf8_lossy(&out.stdout);
                let mut state_connected = false;
                for line in text.lines() {
                    let Some((raw_k, raw_v)) = line.split_once(':') else { continue };
                    let k = raw_k.trim().to_lowercase();
                    let v = raw_v.trim().to_string();
                    if v.is_empty() {
                        continue;
                    }
                    if k == "ssid" {
                        info.ssid = v;
                    } else if k.starts_with("descrip") || k == "name" || k == "nombre" {
                        if info.adapter.is_empty() || k.starts_with("descrip") {
                            info.adapter = v;
                        }
                    } else if k.starts_with("signal") || k.starts_with("señal") {
                        info.signal = v;
                    } else if k == "state" || k == "estado" {
                        let vl = v.to_lowercase();
                        state_connected = vl.contains("connected") || vl.contains("conectado");
                    }
                }
                if state_connected && !info.ssid.is_empty() {
                    info.connected = true;
                }
            }
        }
    }

    if info.ssid.is_empty() && !info.ip.is_empty() {
        info.ssid = "Sare Nagusia".into();
        info.connected = true;
    }
    if info.ip.is_empty() {
        info.ip = "DHCP".into();
    }

    info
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

async fn detect_vbox_vm_lan_ip(vm_name: &str) -> Option<String> {
    let vbox = std::path::Path::new(r"C:\Program Files\Oracle\VirtualBox\VBoxManage.exe");
    let exe = if vbox.exists() {
        vbox.as_os_str()
    } else {
        std::ffi::OsStr::new("VBoxManage")
    };
    let mut cmd = Command::new(exe);
    #[cfg(windows)]
    {
        cmd.creation_flags(CREATE_NO_WINDOW);
    }
    cmd.args(["guestproperty", "enumerate", vm_name]);
    let out = timeout(Duration::from_millis(1800), cmd.output()).await.ok()?.ok()?;
    if !out.status.success() {
        return None;
    }
    let stdout = String::from_utf8_lossy(&out.stdout);
    let mut fallback: Option<String> = None;
    for line in stdout.lines() {
        if !line.contains("/V4/IP") {
            continue;
        }
        // Format: /VirtualBox/GuestInfo/Net/1/V4/IP = '192.168.10.10' @ ...
        let Some(after_eq) = line.split_once('=').map(|(_, r)| r) else {
            continue;
        };
        let Some(start) = after_eq.find('\'') else {
            continue;
        };
        let rest = &after_eq[start + 1..];
        let Some(end) = rest.find('\'') else {
            continue;
        };
        let ip = rest[..end].trim();
        if ip.starts_with("192.168.10.") {
            return Some(ip.to_string());
        }
        if fallback.is_none()
            && !ip.is_empty()
            && !ip.starts_with("127.")
            && !ip.starts_with("169.254.")
            && !ip.starts_with("10.0.2.")
        {
            fallback = Some(ip.to_string());
        }
    }
    fallback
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

#[derive(Default)]
struct LocalLabNetInfo {
    ips: Vec<String>,
    has_lan: bool,
    has_dmz: bool,
    has_wan: bool,
    has_mgmt: bool,
}

fn detect_local_lab_network() -> LocalLabNetInfo {
    let mut info = LocalLabNetInfo::default();
    let networks = Networks::new_with_refreshed_list();
    for (_iface, data) in networks.iter() {
        for ip_net in data.ip_networks() {
            let IpAddr::V4(v4) = ip_net.addr else {
                continue;
            };
            let oct = v4.octets();
            if oct[0] == 127 || (oct[0] == 169 && oct[1] == 254) {
                continue;
            }
            let ip_str = v4.to_string();
            let matched = if oct[0] == 192 && oct[1] == 168 && oct[2] == 10 {
                info.has_lan = true;
                true
            } else if oct[0] == 192 && oct[1] == 168 && oct[2] == 20 {
                info.has_dmz = true;
                true
            } else if oct[0] == 192 && oct[1] == 168 && oct[2] == 115 {
                info.has_wan = true;
                true
            } else if oct[0] == 192 && oct[1] == 168 && oct[2] == 1 {
                info.has_mgmt = true;
                true
            } else {
                false
            };

            if matched && !info.ips.contains(&ip_str) {
                info.ips.push(ip_str);
            }
        }
    }
    info.ips.sort();
    info
}

pub async fn refresh_lab_topology(state: SharedState) {
    let (nodes, virtual_nodes, running_vms) = state
        .read()
        .map(|g| {
            let vms: Vec<String> = g
                .vbox_vms
                .iter()
                .filter(|v| v.running)
                .map(|v| v.name.clone())
                .collect();
            (g.lab_nodes.clone(), g.virtual_lab_nodes.clone(), vms)
        })
        .unwrap_or_else(|_| (default_lab_nodes(), default_virtual_lab_nodes(), Vec::new()));

    let ts_handle = tokio::spawn(detect_tailscale_ip());
    let wifi_handle = tokio::spawn(detect_host_wifi());
    let win11_running = running_vms.iter().any(|v| v == "Erronka-Windows11-Pro");
    let win11_ip_handle = tokio::spawn(async move {
        if win11_running {
            detect_vbox_vm_lan_ip("Erronka-Windows11-Pro").await
        } else {
            None
        }
    });
    let local_net = detect_local_lab_network();

    let ts_ip = ts_handle.await.ok().flatten();
    let host_wifi = wifi_handle.await.unwrap_or_default();
    let win11_live_ip = win11_ip_handle.await.ok().flatten();
    let has_cable_lab =
        local_net.has_lan || local_net.has_dmz || local_net.has_wan || local_net.has_mgmt;
    let via_tailscale = ts_ip.is_some() && !local_net.has_lan && !local_net.has_dmz;
    let any_lab_vm_running = running_vms.iter().any(|name| {
        matches!(
            name.as_str(),
            "Erronka-OPNsense"
                | "Erronka-WinServer2025"
                | "Erronka-Ubuntu"
                | "Erronka-Windows11-Pro"
        )
    });
    let school_net_reachable = has_cable_lab || ts_ip.is_some();

    let mut handles = Vec::with_capacity(nodes.len());
    for mut node in nodes {
        let vm_running = match node.id.as_str() {
            "opnsense" => running_vms.iter().any(|v| v == "Erronka-OPNsense"),
            "win_server" => running_vms.iter().any(|v| v == "Erronka-WinServer2025"),
            "ubuntu_dmz" => running_vms.iter().any(|v| v == "Erronka-Ubuntu"),
            "win11_vm" => running_vms.iter().any(|v| v == "Erronka-Windows11-Pro"),
            _ => false,
        };

        let win11_ip_clone = win11_live_ip.clone();
        handles.push(tokio::spawn(async move {
            if node.id == "admin_laptop" {
                node.online = true;
                node.latency_ms = Some(0);
                return node;
            }
            if node.id == "internet" {
                return probe_lab_node(node).await;
            }
            if node.id == "win11_vm" {
                if let Some(ref live_ip) = win11_ip_clone {
                    node.ip = live_ip.clone();
                }
                for port in [2222u16, 3392u16] {
                    let started = Instant::now();
                    if let Ok(Ok(_)) = timeout(
                        Duration::from_millis(450),
                        TcpStream::connect(format!("127.0.0.1:{port}")),
                    )
                    .await
                    {
                        node.online = true;
                        node.latency_ms = Some(started.elapsed().as_millis() as u64);
                        return node;
                    }
                }
                if vm_running {
                    node.online = true;
                    node.latency_ms = Some(1);
                    return node;
                }
                if school_net_reachable {
                    return probe_lab_node(node).await;
                }
                node.online = false;
                node.latency_ms = None;
                return node;
            }
            // Kanpoko sare batean (ez kable, ez Tailscale): VM-ak piztuta badaude bakarrik markatu online
            if !school_net_reachable {
                if vm_running {
                    node.online = true;
                    node.latency_ms = Some(1);
                } else {
                    node.online = false;
                    node.latency_ms = None;
                }
                return node;
            }
            probe_lab_node(node).await
        }));
    }

    let mut updated = Vec::with_capacity(handles.len());
    for h in handles {
        if let Ok(n) = h.await {
            updated.push(n);
        }
    }

    // Eguneratu Admin Portatila: kable bidezko sarea lehenetsi, eta Tailscale aktibo badago bakarrik erakutsi
    if let Some(adm) = updated.iter_mut().find(|n| n.id == "admin_laptop") {
        if via_tailscale {
            let ip = ts_ip.as_deref().unwrap_or("100.x");
            adm.name = "Admin Portatila (Tailscale VPN)".into();
            adm.ip = ip.to_string();
            adm.subtitle = "Tailscale Mesh VPN · Eskolara konektatuta".into();
            adm.vlan_tags = vec!["VLAN 10".into()];
        } else if !local_net.ips.is_empty() {
            adm.name = "Admin Portatila (Kable bidez)".into();
            adm.ip = local_net.ips.join(" · ");
            let mut vlans = Vec::new();
            let mut tags = Vec::new();
            if local_net.has_lan {
                vlans.push("VLAN 10");
                tags.push("VLAN 10".into());
            }
            if local_net.has_dmz {
                vlans.push("VLAN 20");
                tags.push("VLAN 20".into());
            }
            if local_net.has_wan {
                vlans.push("VLAN 30");
                tags.push("VLAN 30".into());
            }
            if local_net.has_mgmt {
                vlans.push("Mgmt");
            }
            if tags.is_empty() {
                tags.push("VLAN 10".into());
            }
            adm.subtitle = format!("Ethernet Kablea · {}", vlans.join(" + "));
            adm.vlan_tags = tags;
        } else {
            adm.name = "Admin Portatila (Lokala)".into();
            adm.ip = "127.0.0.1".into();
            adm.subtitle = "Ostalaria · IT Kontrol Zentrala :5001".into();
            adm.vlan_tags = vec!["VLAN 10".into()];
        }
        adm.online = true;
        adm.latency_ms = Some(0);
    }

    // L2 Switch-ak eta Cisco AP (L2 Bridge):
    // Eskolako sare fisikora konektatuta bagaude (kablez edo Tailscalez) eta rack-a aktibo badago soilik.
    let opn_lat = updated
        .iter()
        .find(|n| n.id == "opnsense" && n.online)
        .and_then(|n| n.latency_ms);
    if school_net_reachable {
        let rack_active = updated
            .iter()
            .any(|n| matches!(n.id.as_str(), "opnsense" | "win_server" | "ubuntu_dmz") && n.online);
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
    }

    let internet_node = updated.iter().find(|n| n.id == "internet").cloned();
    let internet_online = internet_node.as_ref().map(|n| n.online).unwrap_or(false);
    let internet_lat = internet_node.as_ref().and_then(|n| n.latency_ms);

    let mut v_handles = Vec::with_capacity(virtual_nodes.len());
    for mut vnode in virtual_nodes {
        let vm_running = match vnode.id.as_str() {
            "v_opnsense" => running_vms.iter().any(|v| v == "Erronka-OPNsense"),
            "v_win_server" => running_vms.iter().any(|v| v == "Erronka-WinServer2025"),
            "v_ubuntu_dmz" => running_vms.iter().any(|v| v == "Erronka-Ubuntu"),
            "v_win11_vm" => running_vms.iter().any(|v| v == "Erronka-Windows11-Pro"),
            _ => false,
        };
        let wifi_clone = host_wifi.clone();
        let win11_ip_clone = win11_live_ip.clone();
        v_handles.push(tokio::spawn(async move {
            if vnode.id == "v_win11_vm" {
                if let Some(ref live_ip) = win11_ip_clone {
                    vnode.ip = live_ip.clone();
                }
            }
            match vnode.id.as_str() {
                "v_internet" => {
                    vnode.online = internet_online;
                    vnode.latency_ms = internet_lat;
                    vnode
                }
                "v_host_wifi" => {
                    if wifi_clone.connected {
                        vnode.name = format!("Wi-Fi: {}", wifi_clone.ssid);
                        vnode.ip = wifi_clone.ip.clone();
                        let mut parts = Vec::new();
                        if !wifi_clone.adapter.is_empty() {
                            parts.push(wifi_clone.adapter.clone());
                        }
                        if !wifi_clone.signal.is_empty() {
                            parts.push(format!("Seinalea: {}", wifi_clone.signal));
                        }
                        vnode.subtitle = if parts.is_empty() {
                            "Ostalariaren Wi-Fi Sare Nagusia · NAT".into()
                        } else {
                            parts.join(" · ")
                        };
                        vnode.online = true;
                        vnode.latency_ms = Some(1);
                    } else {
                        vnode.name = "Ostalariaren Wi-Fi Sarea".into();
                        vnode.ip = wifi_clone.ip.clone();
                        vnode.subtitle = "Deskonektatuta / Sare nagusirik gabe".into();
                        vnode.online = internet_online;
                        vnode.latency_ms = if internet_online { Some(1) } else { None };
                    }
                    vnode
                }
                "v_admin_laptop" => {
                    vnode.online = true;
                    vnode.latency_ms = Some(0);
                    if !wifi_clone.ip.is_empty() && wifi_clone.ip != "DHCP" {
                        vnode.ip = wifi_clone.ip;
                    }
                    vnode
                }
                "v_vbox_switch" => {
                    vnode.online = any_lab_vm_running;
                    vnode.latency_ms = if any_lab_vm_running { Some(0) } else { None };
                    vnode
                }
                _ => {
                    if !vm_running {
                        vnode.online = false;
                        vnode.latency_ms = None;
                        return vnode;
                    }
                    for &port in &vnode.probe_ports {
                        let addr = format!("127.0.0.1:{port}");
                        let started = Instant::now();
                        if let Ok(Ok(_)) = timeout(Duration::from_millis(650), TcpStream::connect(&addr)).await {
                            vnode.online = true;
                            vnode.latency_ms = Some(started.elapsed().as_millis() as u64);
                            return vnode;
                        }
                    }
                    vnode.online = true;
                    vnode.latency_ms = Some(1);
                    vnode
                }
            }
        }));
    }

    let mut v_updated = Vec::with_capacity(v_handles.len());
    for h in v_handles {
        if let Ok(n) = h.await {
            v_updated.push(n);
        }
    }

    if let Ok(mut guard) = state.write() {
        guard.lab_nodes = updated;
        guard.virtual_lab_nodes = v_updated;
        guard.host_wifi = host_wifi;
        guard.lab_last_scan = Local::now().format("%H:%M:%S").to_string();
        guard.tailscale_ip = ts_ip;
        guard.local_lab_ips = local_net.ips;
        guard.via_tailscale = via_tailscale;
    }
}

pub fn is_valid_host(host: &str) -> bool {
    !host.is_empty()
        && !host.starts_with('-')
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
        .and_then(|g| {
            g.lab_nodes
                .iter()
                .chain(g.virtual_lab_nodes.iter())
                .find(|n| n.id == node_id)
                .cloned()
        })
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
        .and_then(|g| {
            g.lab_nodes
                .iter()
                .chain(g.virtual_lab_nodes.iter())
                .find(|n| n.id == node_id)
                .cloned()
        })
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
