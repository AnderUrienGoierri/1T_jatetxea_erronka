use chrono::Local;
use serde::{Deserialize, Serialize};
use std::sync::{Arc, RwLock};

pub type SharedState = Arc<RwLock<AppState>>;

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct AdminProfile {
    pub id: String,
    pub full_name: String,
    pub role: String,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
pub enum ServiceGroup {
    Shared,
    Physical,
    Virtual,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct PortEndpoint {
    pub host: String,
    pub port: u16,
    pub layer: String,
    pub location: String,
    pub web_url: Option<String>,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct PortStatus {
    pub id: String,
    pub name: String,
    pub host: String,
    pub port: u16,
    pub layer: String,
    pub location: String,
    pub vlan: String,
    pub group: ServiceGroup,
    pub web_url: Option<String>,
    pub online: bool,
    pub latency_ms: Option<u64>,
    pub checked_at: String,
    #[serde(skip)]
    pub candidates: Vec<PortEndpoint>,
}

#[derive(Debug, Clone, Serialize, Deserialize, Default)]
pub struct PublicFunnelState {
    pub enabled: bool,
    pub checked: bool,
    pub busy: bool,
    pub url: String,
    pub last_message: String,
}

#[derive(Debug, Clone, Serialize, Deserialize, Default)]
pub struct HostWifiInfo {
    pub ssid: String,
    pub adapter: String,
    pub ip: String,
    pub signal: String,
    pub connected: bool,
}

#[derive(Debug, Clone, Serialize, Deserialize, Default)]
pub struct SystemResources {
    pub cpu_percent: f32,
    pub ram_used_gb: f64,
    pub ram_total_gb: f64,
    pub ram_percent: f32,
    pub host_name: String,
    pub os_name: String,
    pub uptime_secs: u64,
    pub updated_at: String,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct AuditEntry {
    pub timestamp: String,
    pub admin: String,
    pub category: String,
    pub message: String,
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq, Eq, Default)]
pub enum WebServerState {
    #[default]
    Starting,
    Running(u16),
    PortOccupied(u16),
    Error(String),
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct DockerContainerInfo {
    pub name: String,
    pub image: String,
    pub state: String,
    pub status: String,
    pub ports: String,
    pub host_label: String,
    #[serde(skip)]
    pub ssh_target: Option<String>,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct VBoxVmInfo {
    pub name: String,
    pub os: String,
    pub role: String,
    pub installed: bool,
    pub running: bool,
    pub vm_state: String,
    #[serde(default)]
    pub nic1_connected: bool,
    #[serde(default)]
    pub nic2_connected: bool,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct LabNode {
    pub id: String,
    pub name: String,
    pub ip: String,
    pub subtitle: String,
    pub zone: u8,
    pub vlan_tags: Vec<String>,
    pub probe_ports: Vec<u16>,
    pub ssh_target: Option<String>,
    pub rdp_target: Option<String>,
    pub web_url: Option<String>,
    pub online: bool,
    pub latency_ms: Option<u64>,
}

#[derive(Debug, Clone, Serialize, Deserialize, Default)]
pub struct ApiHealthSnapshot {
    pub reachable: bool,
    pub api_status: String,
    pub database: String,
    pub engine: String,
    pub server: String,
    pub location: String,
    pub latency_ms: Option<u64>,
    pub endpoint_url: String,
    pub checked_at: String,
    pub error_detail: Option<String>,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct ApiAppSummary {
    pub id: String,
    pub name: String,
    pub role: String,
    pub ip: String,
    pub status: String,
    pub last_request: String,
    pub last_time: String,
    pub total_requests: u64,
    pub users_text: String,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct ApiLogEntry {
    pub id: u64,
    pub date: String,
    pub time: String,
    pub method: String,
    pub path: String,
    pub status_code: u16,
    pub duration_ms: u64,
    pub app_id: String,
    pub app_name: String,
    pub role: String,
    pub ip: String,
    pub user: String,
    pub location: String,
    pub machine: String,
    pub win_user: String,
}

#[derive(Debug, Clone, Default)]
pub struct ApiMonitorState {
    pub health: ApiHealthSnapshot,
    pub apps: Vec<ApiAppSummary>,
    pub logs: Vec<ApiLogEntry>,
    pub cleared_before_id: u64,
    pub total_requests: u64,
    pub error_requests: u64,
    pub selected_target: String,
    pub source_mode: String,
    pub last_updated: String,
    pub paused: bool,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct SetupCheckItem {
    pub id: String,
    pub name: String,
    pub description: String,
    pub required: bool,
    pub installed: bool,
    pub version: String,
    pub winget_id: String,
    pub download_url: String,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct SetupVmItem {
    pub name: String,
    pub os: String,
    pub role: String,
    pub installed: bool,
    pub ova_path: Option<String>,
    pub ova_size_gb: f64,
}

#[derive(Debug, Clone, Default)]
pub struct SetupState {
    pub scanned: bool,
    pub scanning: bool,
    pub busy: bool,
    pub winget_available: bool,
    pub docker_daemon_running: bool,
    pub project_root: String,
    pub ova_folder: String,
    pub shortcut_exists: bool,
    pub machine_configured: bool,
    pub needs_attention: bool,
    pub auto_prompted: bool,
    pub last_scan: String,
    pub tools: Vec<SetupCheckItem>,
    pub vms: Vec<SetupVmItem>,
    pub log_output: String,
}

#[derive(Debug, Clone)]
pub struct AppState {
    pub admins: Vec<AdminProfile>,
    pub active_admin: String,
    pub ports: Vec<PortStatus>,
    pub system: SystemResources,
    pub audit: Vec<AuditEntry>,
    pub web_server: WebServerState,
    pub wwwroot_found: bool,
    pub last_refresh: String,
    pub docker_available: bool,
    pub docker_containers: Vec<DockerContainerInfo>,
    pub docker_logs_target: Option<String>,
    pub docker_logs_text: String,
    pub docker_busy: bool,
    pub vbox_available: bool,
    pub vbox_vms: Vec<VBoxVmInfo>,
    pub vbox_busy: bool,
    pub lab_nodes: Vec<LabNode>,
    pub virtual_lab_nodes: Vec<LabNode>,
    pub host_wifi: HostWifiInfo,
    pub lab_last_scan: String,
    pub lab_ping_output: String,
    pub tailscale_ip: Option<String>,
    pub local_lab_ips: Vec<String>,
    pub via_tailscale: bool,
    pub api_monitor: ApiMonitorState,
    pub setup: SetupState,
    pub public_funnel: PublicFunnelState,
}

impl AppState {
    pub fn new() -> Self {
        let admins = vec![
            AdminProfile {
                id: "AnderU".into(),
                full_name: "Ander Urien".into(),
                role: "IT Lead / FullStack Arkitektoa".into(),
            },
            AdminProfile {
                id: "Julen".into(),
                full_name: "Julen Aguado".into(),
                role: "Sare eta Suebaki Ingeniaria (OPNsense / Cisco)".into(),
            },
            AdminProfile {
                id: "Iker".into(),
                full_name: "Iker Araujo".into(),
                role: "Sistemak eta Birtualizazioa (VirtualBox)".into(),
            },
            AdminProfile {
                id: "Aratz".into(),
                full_name: "Aratz Huegun".into(),
                role: "Zibersegurtasuna eta Ebaluazioa".into(),
            },
        ];

        let mut state = Self {
            admins,
            active_admin: "AnderU".into(),
            ports: default_port_targets(),
            system: SystemResources::default(),
            audit: Vec::new(),
            web_server: WebServerState::Starting,
            wwwroot_found: false,
            last_refresh: "--:--:--".into(),
            docker_available: false,
            docker_containers: Vec::new(),
            docker_logs_target: None,
            docker_logs_text: String::new(),
            docker_busy: false,
            vbox_available: false,
            vbox_vms: Vec::new(),
            vbox_busy: false,
            lab_nodes: crate::services::lab::default_lab_nodes(),
            virtual_lab_nodes: crate::services::lab::default_virtual_lab_nodes(),
            host_wifi: HostWifiInfo::default(),
            lab_last_scan: "--:--:--".into(),
            lab_ping_output: String::new(),
            tailscale_ip: None,
            local_lab_ips: Vec::new(),
            via_tailscale: false,
            api_monitor: ApiMonitorState {
                selected_target: "Auto".into(),
                source_mode: "Egiaztatzen...".into(),
                last_updated: "--:--:--".into(),
                health: ApiHealthSnapshot {
                    api_status: "Egiaztatzen...".into(),
                    database: "-".into(),
                    engine: "-".into(),
                    server: "-".into(),
                    endpoint_url: "-".into(),
                    checked_at: "--:--:--".into(),
                    ..Default::default()
                },
                ..Default::default()
            },
            setup: SetupState {
                last_scan: "--:--:--".into(),
                ..Default::default()
            },
            public_funnel: PublicFunnelState {
                enabled: false,
                checked: false,
                busy: false,
                url: crate::services::funnel::PUBLIC_WEB_URL.into(),
                last_message: "Egiaztatzen...".into(),
            },
        };

        state.push_audit(
            "Sistema",
            "1T Jatetxea IT Kontrol Zentrala (Rust Edizioa) abiarazi da",
        );
        state
    }

    pub fn push_audit(&mut self, category: impl Into<String>, message: impl Into<String>) {
        let entry = AuditEntry {
            timestamp: Local::now().format("%H:%M:%S").to_string(),
            admin: self.active_admin.clone(),
            category: category.into(),
            message: message.into(),
        };
        self.audit.insert(0, entry);
        if self.audit.len() > 200 {
            self.audit.truncate(200);
        }
    }

    pub fn online_count(&self) -> usize {
        self.ports.iter().filter(|p| p.online).count()
    }

    pub fn avg_latency_ms(&self) -> Option<u64> {
        let latencies: Vec<u64> = self
            .ports
            .iter()
            .filter(|p| p.online)
            .filter_map(|p| p.latency_ms)
            .collect();
        if latencies.is_empty() {
            None
        } else {
            Some(latencies.iter().sum::<u64>() / latencies.len() as u64)
        }
    }
}

pub fn new_shared_state() -> SharedState {
    Arc::new(RwLock::new(AppState::new()))
}

pub fn default_port_targets() -> Vec<PortStatus> {
    fn ep(host: &str, port: u16, layer: &str, location: &str, url: Option<&str>) -> PortEndpoint {
        PortEndpoint {
            host: host.into(),
            port,
            layer: layer.into(),
            location: location.into(),
            web_url: url.map(String::from),
        }
    }

    let items: Vec<(&str, &str, &str, ServiceGroup, Vec<PortEndpoint>)> = vec![
        // --- Partekatuak (Sistema Fisikoa + Birtuala) ---
        (
            "admin_it",
            "Admin IT Zentrala",
            "VLAN 10",
            ServiceGroup::Shared,
            vec![
                ep("127.0.0.1", 5001, "Ostalaria (Rust)", "Admin Portatila", Some("http://localhost:5001")),
                ep("127.0.0.1", 5000, "Ostalaria (.NET)", "Admin Portatila", Some("http://localhost:5000")),
            ],
        ),
        (
            "win11_vm_rdp",
            "Windows 11 Pro VM (SSH/RDP)",
            "VLAN 10",
            ServiceGroup::Shared,
            vec![
                ep("192.168.10.10", 3389, "LAN (DHCP)", "Windows 11 Pro VM", None),
                ep("127.0.0.1", 2222, "VirtualBox", "VirtualBox (NAT)", None),
                ep("127.0.0.1", 3392, "VirtualBox", "VirtualBox (NAT)", None),
            ],
        ),
        // --- Sistema Fisikoa (Goierri Eskola) ---
        (
            "phys_rest_api",
            "Backend REST API (.NET 10)",
            "VLAN 20",
            ServiceGroup::Physical,
            vec![ep("192.168.20.5", 5050, "Eskola (DMZ)", "Ubuntu DMZ", Some("http://192.168.20.5:5050/swagger"))],
        ),
        (
            "phys_mysql_db",
            "MySQL 8 (jatetxea_db)",
            "VLAN 10",
            ServiceGroup::Physical,
            vec![ep("192.168.10.5", 3306, "Eskola (WinSrv)", "Windows Server 2025", None)],
        ),
        (
            "phys_web_php",
            "Web Publikoa (PHP / Apache)",
            "VLAN 20",
            ServiceGroup::Physical,
            vec![ep("192.168.20.5", 80, "Eskola (DMZ)", "Ubuntu DMZ", Some("http://192.168.20.5/"))],
        ),
        (
            "phys_txat_java",
            "TCP Txat Zerbitzaria",
            "VLAN 20",
            ServiceGroup::Physical,
            vec![ep("192.168.20.5", 5555, "Eskola (DMZ)", "Ubuntu DMZ", None)],
        ),
        (
            "phys_odoo_erp",
            "Odoo 17 HR ERP",
            "VLAN 20",
            ServiceGroup::Physical,
            vec![ep("192.168.20.5", 8069, "Eskola (DMZ)", "Ubuntu DMZ", Some("http://192.168.20.5:8069/"))],
        ),
        (
            "phys_phpmyadmin",
            "phpMyAdmin (MySQL UI)",
            "VLAN 20",
            ServiceGroup::Physical,
            vec![ep("192.168.20.5", 8081, "Eskola (DMZ)", "Ubuntu DMZ", Some("http://192.168.20.5:8081/"))],
        ),
        (
            "phys_adminer",
            "Adminer (PostgreSQL UI)",
            "VLAN 20",
            ServiceGroup::Physical,
            vec![ep("192.168.20.5", 8082, "Eskola (DMZ)", "Ubuntu DMZ", Some("http://192.168.20.5:8082/"))],
        ),
        (
            "phys_opnsense_gui",
            "OPNsense WebGUI",
            "VLAN 10",
            ServiceGroup::Physical,
            vec![ep("192.168.10.1", 443, "Eskola (FW)", "OPNsense Firewall", Some("https://192.168.10.1"))],
        ),
        (
            "phys_win_rdp",
            "Windows Server 2025 RDP",
            "VLAN 10",
            ServiceGroup::Physical,
            vec![ep("192.168.10.5", 3389, "Eskola (WinSrv)", "Windows Server 2025", None)],
        ),
        // --- Sistema Birtuala (VirtualBox / Docker Lokala) ---
        (
            "virt_rest_api",
            "Backend REST API (.NET 10)",
            "intdmz",
            ServiceGroup::Virtual,
            vec![
                ep("127.0.0.1", 5051, "VirtualBox (DMZ)", "Erronka-Ubuntu", Some("http://127.0.0.1:5051/swagger")),
                ep("127.0.0.1", 5050, "Docker", "Docker (Lokala)", Some("http://localhost:5050/swagger")),
            ],
        ),
        (
            "virt_mysql_db",
            "MySQL 8 (jatetxea_db)",
            "intlan",
            ServiceGroup::Virtual,
            vec![
                ep("127.0.0.1", 3309, "VirtualBox (WinSrv)", "Erronka-WinServer2025", None),
                ep("127.0.0.1", 3308, "Docker", "Docker (Lokala)", None),
            ],
        ),
        (
            "virt_web_php",
            "Web Publikoa (PHP / Apache)",
            "intdmz",
            ServiceGroup::Virtual,
            vec![
                ep("127.0.0.1", 8088, "VirtualBox (DMZ)", "Erronka-Ubuntu", Some("http://127.0.0.1:8088/")),
                ep("127.0.0.1", 8085, "Docker", "Docker (Lokala)", Some("http://localhost:8085")),
            ],
        ),
        (
            "virt_txat_java",
            "TCP Txat Zerbitzaria",
            "intdmz",
            ServiceGroup::Virtual,
            vec![
                ep("127.0.0.1", 5555, "VirtualBox (DMZ)", "Erronka-Ubuntu", None),
                ep("127.0.0.1", 3001, "Docker", "Docker (Lokala)", None),
            ],
        ),
        (
            "virt_kds_tv",
            "Sukaldea KDS TV Web",
            "Docker",
            ServiceGroup::Virtual,
            vec![ep("127.0.0.1", 8086, "Docker", "Docker (Lokala)", Some("http://localhost:8086"))],
        ),
        (
            "virt_odoo_erp",
            "Odoo 17 HR ERP",
            "intdmz",
            ServiceGroup::Virtual,
            vec![
                ep("127.0.0.1", 8069, "VirtualBox (DMZ)", "Erronka-Ubuntu", Some("http://127.0.0.1:8069/")),
                ep("127.0.0.1", 8070, "Docker", "Docker (Lokala)", Some("http://localhost:8070")),
            ],
        ),
        (
            "virt_phpmyadmin",
            "phpMyAdmin (MySQL UI)",
            "intdmz",
            ServiceGroup::Virtual,
            vec![ep("127.0.0.1", 8081, "VirtualBox (DMZ)", "Erronka-Ubuntu", Some("http://127.0.0.1:8081/"))],
        ),
        (
            "virt_adminer",
            "Adminer (PostgreSQL UI)",
            "intdmz",
            ServiceGroup::Virtual,
            vec![ep("127.0.0.1", 8082, "VirtualBox (DMZ)", "Erronka-Ubuntu", Some("http://127.0.0.1:8082/"))],
        ),
        (
            "virt_opnsense_gui",
            "OPNsense WebGUI",
            "intlan",
            ServiceGroup::Virtual,
            vec![ep("127.0.0.1", 8443, "VirtualBox (FW)", "Erronka-OPNsense", Some("http://127.0.0.1:8443"))],
        ),
        (
            "virt_win_rdp",
            "Windows Server 2025 RDP",
            "intlan",
            ServiceGroup::Virtual,
            vec![ep("127.0.0.1", 3391, "VirtualBox (WinSrv)", "Erronka-WinServer2025", None)],
        ),
    ];

    items
        .into_iter()
        .map(|(id, name, vlan, group, candidates)| {
            let first = candidates[0].clone();
            PortStatus {
                id: id.into(),
                name: name.into(),
                host: first.host,
                port: first.port,
                layer: first.layer,
                location: first.location,
                vlan: vlan.into(),
                group,
                web_url: first.web_url,
                online: false,
                latency_ms: None,
                checked_at: "--:--:--".into(),
                candidates,
            }
        })
        .collect()
}
