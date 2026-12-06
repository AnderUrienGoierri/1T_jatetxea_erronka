use crate::state::{PortStatus, SharedState};
use chrono::Local;
use std::time::{Duration, Instant};
use tokio::net::TcpStream;
use tokio::time::timeout;

const PROBE_TIMEOUT_MS: u64 = 650;

pub async fn probe_port(mut target: PortStatus) -> PortStatus {
    let addr = format!("{}:{}", target.host, target.port);
    let started = Instant::now();

    match timeout(Duration::from_millis(PROBE_TIMEOUT_MS), TcpStream::connect(&addr)).await {
        Ok(Ok(_stream)) => {
            target.online = true;
            target.latency_ms = Some(started.elapsed().as_millis() as u64);
        }
        _ => {
            target.online = false;
            target.latency_ms = None;
        }
    }

    target.checked_at = Local::now().format("%H:%M:%S").to_string();
    target
}

pub async fn refresh_all_ports(state: SharedState) {
    let snapshot: Vec<PortStatus> = {
        match state.read() {
            Ok(guard) => guard.ports.clone(),
            Err(_) => return,
        }
    };

    let mut handles = Vec::with_capacity(snapshot.len());
    for target in snapshot {
        handles.push(tokio::spawn(probe_port(target)));
    }

    let mut updated = Vec::with_capacity(handles.len());
    for handle in handles {
        if let Ok(result) = handle.await {
            updated.push(result);
        }
    }

    if let Ok(mut guard) = state.write() {
        guard.ports = updated;
        guard.last_refresh = Local::now().format("%H:%M:%S").to_string();
    }
}

pub fn start_health_monitor_loop(state: SharedState) {
    tokio::spawn(async move {
        loop {
            refresh_all_ports(state.clone()).await;
            tokio::time::sleep(std::time::Duration::from_secs(5)).await;
        }
    });
}
