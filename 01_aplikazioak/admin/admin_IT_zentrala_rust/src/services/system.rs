use crate::state::{SharedState, SystemResources};
use chrono::Local;
use sysinfo::System;

pub struct SystemMonitor {
    sys: System,
}

impl SystemMonitor {
    pub fn new() -> Self {
        let mut sys = System::new();
        sys.refresh_cpu_usage();
        sys.refresh_memory();
        Self { sys }
    }

    pub fn sample(&mut self) -> SystemResources {
        self.sys.refresh_cpu_usage();
        self.sys.refresh_memory();

        let cpu_percent = self.sys.global_cpu_usage();
        let total_bytes = self.sys.total_memory() as f64;
        let used_bytes = self.sys.used_memory() as f64;
        let ram_total_gb = total_bytes / (1024.0 * 1024.0 * 1024.0);
        let ram_used_gb = used_bytes / (1024.0 * 1024.0 * 1024.0);
        let ram_percent = if total_bytes > 0.0 {
            ((used_bytes / total_bytes) * 100.0) as f32
        } else {
            0.0
        };

        let host_name = System::host_name().unwrap_or_else(|| "Ostalaria".into());
        let os_name = System::long_os_version()
            .or_else(System::name)
            .unwrap_or_else(|| "Windows / Linux".into());
        let uptime_secs = System::uptime();

        SystemResources {
            cpu_percent,
            ram_used_gb,
            ram_total_gb,
            ram_percent,
            host_name,
            os_name,
            uptime_secs,
            updated_at: Local::now().format("%H:%M:%S").to_string(),
        }
    }
}

pub fn start_system_monitor_loop(state: SharedState) {
    tokio::spawn(async move {
        let mut monitor = SystemMonitor::new();
        // Lehen lagina hartzeko tarte txikia CPU % zehatza izan dadin
        tokio::time::sleep(std::time::Duration::from_millis(250)).await;

        loop {
            let sample = monitor.sample();
            if let Ok(mut guard) = state.write() {
                guard.system = sample;
            }
            tokio::time::sleep(std::time::Duration::from_secs(2)).await;
        }
    });
}
