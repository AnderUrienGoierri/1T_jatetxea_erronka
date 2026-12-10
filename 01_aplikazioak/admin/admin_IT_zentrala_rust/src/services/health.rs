use crate::state::{PortStatus, SharedState};
use chrono::Local;
use std::time::{Duration, Instant};
use tokio::net::TcpStream;
use tokio::time::timeout;

const PROBE_TIMEOUT_MS: u64 = 800;

pub async fn probe_port(mut target: PortStatus, school_net_reachable: bool) -> PortStatus {
    let mut found = false;
    for ep in &target.candidates {
        if !school_net_reachable && ep.host.starts_with("192.168.") {
            continue;
        }
        let addr = format!("{}:{}", ep.host, ep.port);
        let started = Instant::now();
        if let Ok(Ok(_stream)) = timeout(Duration::from_millis(PROBE_TIMEOUT_MS), TcpStream::connect(&addr)).await {
            target.host = ep.host.clone();
            target.port = ep.port;
            target.layer = ep.layer.clone();
            target.location = ep.location.clone();
            target.web_url = ep.web_url.clone();
            target.online = true;
            target.latency_ms = Some(started.elapsed().as_millis() as u64);
            found = true;
            break;
        }
    }

    if !found {
        if let Some(first) = target.candidates.first() {
            target.host = first.host.clone();
            target.port = first.port;
            target.layer = first.layer.clone();
            target.location = first.location.clone();
            target.web_url = first.web_url.clone();
        }
        target.online = false;
        target.latency_ms = None;
    }

    target.checked_at = Local::now().format("%H:%M:%S").to_string();
    target
}

pub async fn refresh_all_ports(state: SharedState) {
    let (snapshot, school_net_reachable) = {
        match state.read() {
            Ok(guard) => {
                let reachable = guard.via_tailscale
                    || guard.tailscale_ip.is_some()
                    || !guard.local_lab_ips.is_empty();
                (guard.ports.clone(), reachable)
            }
            Err(_) => return,
        }
    };

    let mut handles = Vec::with_capacity(snapshot.len());
    for target in snapshot {
        handles.push(tokio::spawn(probe_port(target, school_net_reachable)));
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
