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

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct PortStatus {
    pub id: String,
    pub name: String,
    pub host: String,
    pub port: u16,
    pub layer: String,
    pub vlan: String,
    pub web_url: Option<String>,
    pub online: bool,
    pub latency_ms: Option<u64>,
    pub checked_at: String,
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
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct VBoxVmInfo {
    pub name: String,
    pub os: String,
    pub role: String,
    pub installed: bool,
    pub running: bool,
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
    pub lab_last_scan: String,
    pub lab_ping_output: String,
    pub tailscale_ip: Option<String>,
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
            lab_last_scan: "--:--:--".into(),
            lab_ping_output: String::new(),
            tailscale_ip: None,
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
    let items: Vec<(&str, &str, &str, u16, &str, &str, Option<&str>)> = vec![
        ("admin_it", "Admin IT Zentrala", "127.0.0.1", 5000, "Ostalaria", "VLAN 10", Some("http://localhost:5000")),
        ("rest_api", "Backend REST API (.NET 10)", "127.0.0.1", 5050, "Docker", "VLAN 10", Some("http://localhost:5050/swagger")),
        ("mysql_db", "MySQL 8 (jatetxea_db)", "127.0.0.1", 3308, "Docker", "VLAN 10", None),
        ("web_php", "Web Publikoa (PHP / Apache)", "127.0.0.1", 8085, "Docker", "VLAN 20", Some("http://localhost:8085")),
        ("chat_io", "Barne Txata (Socket.IO)", "127.0.0.1", 3001, "Docker", "VLAN 10", None),
        ("kds_tv", "Sukaldea KDS TV Web", "127.0.0.1", 8086, "Docker", "VLAN 10", Some("http://localhost:8086")),
        ("odoo_erp", "Odoo 17 HR ERP", "127.0.0.1", 8070, "Docker", "VLAN 10", Some("http://localhost:8070")),
        ("postgres_odoo", "PostgreSQL 15 (Odoo DB)", "127.0.0.1", 5432, "Docker", "VLAN 10", None),
        ("phpmyadmin", "phpMyAdmin (MySQL UI)", "127.0.0.1", 8081, "Docker", "VLAN 10", Some("http://localhost:8081")),
        ("adminer", "Adminer (PostgreSQL UI)", "127.0.0.1", 8082, "Docker", "VLAN 10", Some("http://localhost:8082")),
        ("opnsense_gui", "OPNsense WebGUI", "127.0.0.1", 8443, "VirtualBox", "VLAN 99", Some("https://127.0.0.1:8443")),
        ("win_rdp", "Windows Server RDP", "127.0.0.1", 3391, "VirtualBox", "VLAN 10", None),
    ];

    items
        .into_iter()
        .map(|(id, name, host, port, layer, vlan, url)| PortStatus {
            id: id.into(),
            name: name.into(),
            host: host.into(),
            port,
            layer: layer.into(),
            vlan: vlan.into(),
            web_url: url.map(String::from),
            online: false,
            latency_ms: None,
            checked_at: "--:--:--".into(),
        })
        .collect()
}
