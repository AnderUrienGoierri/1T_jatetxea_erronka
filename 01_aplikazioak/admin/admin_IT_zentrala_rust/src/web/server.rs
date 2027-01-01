use crate::services::api_logs::refresh_api_monitor;
use crate::services::docker::{
    docker_compose_all, docker_container_action, fetch_docker_logs, refresh_docker_status,
};
use crate::services::funnel::{refresh_public_funnel_status, set_public_funnel};
use crate::services::health::refresh_all_ports;
use crate::services::lab::{
    launch_rdp_for_node, launch_ssh_for_node, refresh_lab_topology, run_ping_tool,
};
use crate::services::setup::run_setup_scan;
use crate::services::vbox::{
    refresh_vbox_status, vbox_infra_group_action, vbox_set_win11_network_mode, vbox_vm_action,
};
use crate::state::{SharedState, WebServerState};
use axum::{
    extract::{ConnectInfo, Path, Request, State},
    http::{
        header::{self, HeaderName},
        Method, StatusCode,
    },
    middleware::{self, Next},
    response::{Html, IntoResponse, Response},
    routing::{get, post},
    Json, Router,
};
use serde::Deserialize;
use serde_json::{json, Value};
use std::net::{IpAddr, Ipv4Addr, SocketAddr};
use tower_http::cors::{Any, CorsLayer};

pub const DEFAULT_PORT: u16 = 5001;

const MOBILE_UI_HTML: &str = include_str!("mobile_ui.html");

fn constant_time_eq(a: &[u8], b: &[u8]) -> bool {
    if a.len() != b.len() {
        return false;
    }
    let mut diff = 0u8;
    for (&x, &y) in a.iter().zip(b.iter()) {
        diff |= x ^ y;
    }
    diff == 0
}

/// Baimendu bakarrik loopback, LAN pribatua (RFC1918) eta Tailscale VPN (100.64.0.0/10) bezeroak.
fn is_trusted_private_ip(ip: IpAddr) -> bool {
    match ip {
        IpAddr::V4(v4) => {
            let o = v4.octets();
            v4.is_loopback()
                || o[0] == 10
                || (o[0] == 172 && (16..=31).contains(&o[1]))
                || (o[0] == 192 && o[1] == 168)
                || (o[0] == 100 && (64..=127).contains(&o[1]))
        }
        IpAddr::V6(v6) => {
            if let Some(v4) = v6.to_ipv4_mapped() {
                return is_trusted_private_ip(IpAddr::V4(v4));
            }
            v6.is_loopback() || (v6.segments()[0] & 0xfe00) == 0xfc00
        }
    }
}

async fn security_guard(
    State(expected_token): State<Option<String>>,
    ConnectInfo(peer): ConnectInfo<SocketAddr>,
    req: Request,
    next: Next,
) -> Response {
    if !is_trusted_private_ip(peer.ip()) {
        return (
            StatusCode::FORBIDDEN,
            Json(json!({
                "ok": false,
                "error": "Sare pribatutik, USBtik edo Tailscale VPNtik soilik sar daiteke."
            })),
        )
            .into_response();
    }

    if req.method() == Method::POST {
        if let Some(ref token) = expected_token {
            let provided = req
                .headers()
                .get(header::AUTHORIZATION)
                .and_then(|v| v.to_str().ok())
                .and_then(|v| v.strip_prefix("Bearer "))
                .unwrap_or("");
            if !constant_time_eq(provided.as_bytes(), token.as_bytes()) {
                return (
                    StatusCode::UNAUTHORIZED,
                    Json(json!({
                        "ok": false,
                        "error": "Baimenik gabe (ADMIN_IT_API_TOKEN beharrezkoa da)."
                    })),
                )
                    .into_response();
            }
        }
    }
    next.run(req).await
}

async fn index_handler() -> Html<&'static str> {
    Html(MOBILE_UI_HTML)
}

async fn health_handler(State(state): State<SharedState>) -> Json<Value> {
    let (host, ts_ip, wifi_ip, online, total) = state
        .read()
        .map(|g| {
            (
                g.system.host_name.clone(),
                g.tailscale_ip.clone(),
                g.host_wifi.ip.clone(),
                g.online_count(),
                g.ports.len(),
            )
        })
        .unwrap_or_default();

    Json(json!({
        "status": "ok",
        "engine": "rust-axum",
        "service": "1T Jatetxea IT Kontrol Zentrala",
        "port": DEFAULT_PORT,
        "host_name": host,
        "tailscale_ip": ts_ip,
        "wifi_ip": wifi_ip,
        "online_services": online,
        "total_services": total
    }))
}

async fn overview_handler(State(state): State<SharedState>) -> Json<Value> {
    let snapshot = state
        .read()
        .map(|g| {
            let filtered_logs: Vec<_> = g
                .api_monitor
                .logs
                .iter()
                .filter(|l| l.id > g.api_monitor.cleared_before_id)
                .take(150)
                .cloned()
                .collect();

            json!({
                "system": g.system,
                "last_refresh": g.last_refresh,
                "active_admin": g.active_admin,
                "admins": g.admins,
                "online_count": g.online_count(),
                "total_ports": g.ports.len(),
                "avg_latency_ms": g.avg_latency_ms(),
                "public_funnel": g.public_funnel,
                "ports": g.ports,
                "vbox": {
                    "available": g.vbox_available,
                    "busy": g.vbox_busy,
                    "vms": g.vbox_vms
                },
                "docker": {
                    "available": g.docker_available,
                    "busy": g.docker_busy,
                    "containers": g.docker_containers,
                    "logs_target": g.docker_logs_target
                },
                "physical_lab": {
                    "last_scan": g.lab_last_scan,
                    "tailscale_ip": g.tailscale_ip,
                    "local_lab_ips": g.local_lab_ips,
                    "via_tailscale": g.via_tailscale,
                    "host_wifi": g.host_wifi,
                    "nodes": g.lab_nodes
                },
                "virtual_lab": {
                    "last_scan": g.lab_last_scan,
                    "host_wifi": g.host_wifi,
                    "nodes": g.virtual_lab_nodes
                },
                "api_monitor": {
                    "health": g.api_monitor.health,
                    "apps": g.api_monitor.apps,
                    "logs": filtered_logs,
                    "total_requests": g.api_monitor.total_requests,
                    "error_requests": g.api_monitor.error_requests,
                    "selected_target": g.api_monitor.selected_target,
                    "source_mode": g.api_monitor.source_mode,
                    "last_updated": g.api_monitor.last_updated,
                    "paused": g.api_monitor.paused
                },
                "setup": {
                    "scanned": g.setup.scanned,
                    "scanning": g.setup.scanning,
                    "busy": g.setup.busy,
                    "winget_available": g.setup.winget_available,
                    "docker_daemon_running": g.setup.docker_daemon_running,
                    "project_root": g.setup.project_root,
                    "ova_folder": g.setup.ova_folder,
                    "shortcut_exists": g.setup.shortcut_exists,
                    "machine_configured": g.setup.machine_configured,
                    "needs_attention": g.setup.needs_attention,
                    "last_scan": g.setup.last_scan,
                    "tools": g.setup.tools,
                    "vms": g.setup.vms
                },
                "audit": g.audit.iter().take(80).cloned().collect::<Vec<_>>()
            })
        })
        .unwrap_or_else(|_| json!({ "error": "state_lock" }));

    Json(snapshot)
}

async fn refresh_all_handler(State(state): State<SharedState>) -> (StatusCode, Json<Value>) {
    tokio::join!(
        refresh_all_ports(state.clone()),
        refresh_vbox_status(state.clone()),
        refresh_docker_status(state.clone()),
        refresh_lab_topology(state.clone()),
        refresh_api_monitor(state.clone()),
    );
    (StatusCode::OK, Json(json!({ "ok": true })))
}

#[derive(Deserialize)]
struct AdminSelectPayload {
    admin: String,
}

async fn admin_select_handler(
    State(state): State<SharedState>,
    Json(payload): Json<AdminSelectPayload>,
) -> (StatusCode, Json<Value>) {
    if let Ok(mut g) = state.write() {
        if g.admins.iter().any(|a| a.id == payload.admin) {
            g.active_admin = payload.admin.clone();
            g.push_audit(
                "Sistema",
                format!("Administratzaile aktiboa aldatu da (mugikorretik): {}", payload.admin),
            );
            return (StatusCode::OK, Json(json!({ "ok": true, "admin": payload.admin })));
        }
    }
    (
        StatusCode::BAD_REQUEST,
        Json(json!({ "ok": false, "error": "Administratzaile ezezaguna" })),
    )
}

async fn admins_handler(State(state): State<SharedState>) -> Json<Value> {
    let admins = state.read().map(|g| g.admins.clone()).unwrap_or_default();
    Json(json!(admins))
}

async fn audit_handler(State(state): State<SharedState>) -> Json<Value> {
    let entries = state.read().map(|g| g.audit.clone()).unwrap_or_default();
    Json(json!(entries))
}

async fn system_resources_handler(State(state): State<SharedState>) -> Json<Value> {
    let sys = state.read().map(|g| g.system.clone()).unwrap_or_default();
    Json(json!(sys))
}

async fn health_ports_handler(State(state): State<SharedState>) -> Json<Value> {
    let ports = state.read().map(|g| g.ports.clone()).unwrap_or_default();
    Json(json!(ports))
}

async fn docker_status_handler(State(state): State<SharedState>) -> Json<Value> {
    let (available, busy, containers) = state
        .read()
        .map(|g| (g.docker_available, g.docker_busy, g.docker_containers.clone()))
        .unwrap_or((false, false, Vec::new()));
    Json(json!({
        "available": available,
        "busy": busy,
        "containers": containers
    }))
}

async fn docker_all_action_handler(
    State(state): State<SharedState>,
    Path(action): Path<String>,
) -> (StatusCode, Json<Value>) {
    match docker_compose_all(state, &action).await {
        Ok(msg) => (StatusCode::OK, Json(json!({ "ok": true, "message": msg }))),
        Err(err) => (StatusCode::BAD_REQUEST, Json(json!({ "ok": false, "error": err }))),
    }
}

async fn docker_service_action_handler(
    State(state): State<SharedState>,
    Path((service, action)): Path<(String, String)>,
) -> (StatusCode, Json<Value>) {
    match docker_container_action(state, &service, None, &action).await {
        Ok(msg) => (StatusCode::OK, Json(json!({ "ok": true, "message": msg }))),
        Err(err) => (StatusCode::BAD_REQUEST, Json(json!({ "ok": false, "error": err }))),
    }
}

async fn docker_logs_handler(
    State(state): State<SharedState>,
    Path(service): Path<String>,
) -> (StatusCode, Json<Value>) {
    match fetch_docker_logs(state, &service, None).await {
        Ok(logs) => (
            StatusCode::OK,
            Json(json!({ "ok": true, "service": service, "logs": logs })),
        ),
        Err(err) => (StatusCode::BAD_REQUEST, Json(json!({ "ok": false, "error": err }))),
    }
}

async fn vbox_status_handler(State(state): State<SharedState>) -> Json<Value> {
    let (available, busy, vms) = state
        .read()
        .map(|g| (g.vbox_available, g.vbox_busy, g.vbox_vms.clone()))
        .unwrap_or((false, false, Vec::new()));
    Json(json!({ "available": available, "busy": busy, "vms": vms }))
}

async fn vbox_action_handler(
    State(state): State<SharedState>,
    Path((vm, action)): Path<(String, String)>,
) -> (StatusCode, Json<Value>) {
    match vbox_vm_action(state, &vm, &action).await {
        Ok(msg) => (StatusCode::OK, Json(json!({ "ok": true, "message": msg }))),
        Err(err) => (StatusCode::BAD_REQUEST, Json(json!({ "ok": false, "error": err }))),
    }
}

async fn vbox_group_action_handler(
    State(state): State<SharedState>,
    Path(action): Path<String>,
) -> (StatusCode, Json<Value>) {
    match vbox_infra_group_action(state, &action).await {
        Ok(msg) => (StatusCode::OK, Json(json!({ "ok": true, "message": msg }))),
        Err(err) => (StatusCode::BAD_REQUEST, Json(json!({ "ok": false, "error": err }))),
    }
}

async fn vbox_win11_net_handler(
    State(state): State<SharedState>,
    Path(mode): Path<String>,
) -> (StatusCode, Json<Value>) {
    match vbox_set_win11_network_mode(state, &mode).await {
        Ok(msg) => (StatusCode::OK, Json(json!({ "ok": true, "message": msg }))),
        Err(err) => (StatusCode::BAD_REQUEST, Json(json!({ "ok": false, "error": err }))),
    }
}

async fn lab_status_handler(State(state): State<SharedState>) -> Json<Value> {
    let (nodes, last_scan) = state
        .read()
        .map(|g| (g.lab_nodes.clone(), g.lab_last_scan.clone()))
        .unwrap_or_default();
    Json(json!({ "last_scan": last_scan, "nodes": nodes }))
}

async fn virtual_lab_status_handler(State(state): State<SharedState>) -> Json<Value> {
    let (nodes, last_scan) = state
        .read()
        .map(|g| (g.virtual_lab_nodes.clone(), g.lab_last_scan.clone()))
        .unwrap_or_default();
    Json(json!({ "last_scan": last_scan, "nodes": nodes }))
}

#[derive(Deserialize)]
struct PingPayload {
    host: String,
}

async fn lab_ping_handler(
    State(state): State<SharedState>,
    Json(payload): Json<PingPayload>,
) -> (StatusCode, Json<Value>) {
    match run_ping_tool(state, &payload.host).await {
        Ok(output) => (StatusCode::OK, Json(json!({ "ok": true, "output": output }))),
        Err(err) => (StatusCode::BAD_REQUEST, Json(json!({ "ok": false, "error": err }))),
    }
}

async fn lab_connect_handler(
    State(state): State<SharedState>,
    Path((target, protocol)): Path<(String, String)>,
) -> (StatusCode, Json<Value>) {
    let res = match protocol.as_str() {
        "ssh" => launch_ssh_for_node(&state, &target),
        "rdp" => launch_rdp_for_node(&state, &target),
        _ => Err(format!("Protokolo ez onartua: {protocol}")),
    };
    match res {
        Ok(msg) => (StatusCode::OK, Json(json!({ "ok": true, "message": msg }))),
        Err(err) => (StatusCode::BAD_REQUEST, Json(json!({ "ok": false, "error": err }))),
    }
}

#[derive(Deserialize)]
struct ApiTargetPayload {
    target: String,
}

async fn api_logs_target_handler(
    State(state): State<SharedState>,
    Json(payload): Json<ApiTargetPayload>,
) -> (StatusCode, Json<Value>) {
    let allowed = ["Auto", "192.168.20.5:5050", "127.0.0.1:5050", "127.0.0.1:5051"];
    if !allowed.contains(&payload.target.as_str()) {
        return (
            StatusCode::BAD_REQUEST,
            Json(json!({ "ok": false, "error": "Helburu baliogabea" })),
        );
    }
    if let Ok(mut g) = state.write() {
        g.api_monitor.selected_target = payload.target.clone();
    }
    refresh_api_monitor(state).await;
    (StatusCode::OK, Json(json!({ "ok": true })))
}

#[derive(Deserialize)]
struct ApiPausePayload {
    paused: bool,
}

async fn api_logs_pause_handler(
    State(state): State<SharedState>,
    Json(payload): Json<ApiPausePayload>,
) -> (StatusCode, Json<Value>) {
    if let Ok(mut g) = state.write() {
        g.api_monitor.paused = payload.paused;
    }
    (StatusCode::OK, Json(json!({ "ok": true, "paused": payload.paused })))
}

async fn api_logs_clear_handler(State(state): State<SharedState>) -> (StatusCode, Json<Value>) {
    if let Ok(mut g) = state.write() {
        let max_id = g.api_monitor.logs.iter().map(|l| l.id).max().unwrap_or(0);
        if max_id > g.api_monitor.cleared_before_id {
            g.api_monitor.cleared_before_id = max_id;
        }
    }
    (StatusCode::OK, Json(json!({ "ok": true })))
}

async fn setup_scan_handler(State(state): State<SharedState>) -> (StatusCode, Json<Value>) {
    run_setup_scan(state).await;
    (StatusCode::OK, Json(json!({ "ok": true })))
}

async fn public_web_status_handler(State(state): State<SharedState>) -> Json<Value> {
    refresh_public_funnel_status(state.clone()).await;
    let info = state
        .read()
        .map(|g| g.public_funnel.clone())
        .unwrap_or_default();
    Json(json!({ "ok": true, "funnel": info }))
}

async fn public_web_toggle_handler(
    State(state): State<SharedState>,
    Path(mode): Path<String>,
) -> Json<Value> {
    let enable = match mode.to_lowercase().as_str() {
        "on" | "public" | "publikoa" | "start" => true,
        "off" | "private" | "pribatua" | "stop" => false,
        _ => {
            return Json(json!({ "ok": false, "message": "Modu baliogabea (erabili 'on' edo 'off')" }));
        }
    };
    let (ok, msg) = set_public_funnel(state.clone(), enable).await;
    let info = state
        .read()
        .map(|g| g.public_funnel.clone())
        .unwrap_or_default();
    Json(json!({ "ok": ok, "message": msg, "funnel": info }))
}

pub fn start_web_server(state: SharedState, port: u16) {
    tokio::spawn(async move {
        if let Ok(mut guard) = state.write() {
            guard.wwwroot_found = true;
        }

        let api_router = Router::new()
            .route("/", get(index_handler))
            .route("/health", get(health_handler))
            .route("/api/overview", get(overview_handler))
            .route("/api/refresh", post(refresh_all_handler))
            .route("/api/admin/select", post(admin_select_handler))
            .route("/api/admins", get(admins_handler))
            .route("/api/audit", get(audit_handler))
            .route("/api/system/resources", get(system_resources_handler))
            .route("/api/health/ports", get(health_ports_handler))
            .route("/api/docker/status", get(docker_status_handler))
            .route("/api/docker/all/:action", post(docker_all_action_handler))
            .route("/api/docker/action/:service/:action", post(docker_service_action_handler))
            .route("/api/docker/logs/:service", get(docker_logs_handler))
            .route("/api/vbox/status", get(vbox_status_handler))
            .route("/api/vbox/action/:vm/:action", post(vbox_action_handler))
            .route("/api/vbox/group/:action", post(vbox_group_action_handler))
            .route("/api/vbox/win11-network/:mode", post(vbox_win11_net_handler))
            .route("/api/lab/physical-status", get(lab_status_handler))
            .route("/api/lab/virtual-status", get(virtual_lab_status_handler))
            .route("/api/lab/ping", post(lab_ping_handler))
            .route("/api/lab/connect/:target/:protocol", post(lab_connect_handler))
            .route("/api/api-logs/target", post(api_logs_target_handler))
            .route("/api/api-logs/pause", post(api_logs_pause_handler))
            .route("/api/api-logs/clear", post(api_logs_clear_handler))
            .route("/api/setup/scan", post(setup_scan_handler))
            .route("/api/public-web/status", get(public_web_status_handler))
            .route("/api/public-web/toggle/:mode", post(public_web_toggle_handler));

        // Lehenetsita 0.0.0.0 (LAN pribatua, USB ADB reverse eta Tailscale VPN soilik onartuta middleware bidez)
        let requested_host = std::env::var("ADMIN_IT_BIND_HOST")
            .ok()
            .map(|s| s.trim().to_string())
            .filter(|s| !s.is_empty())
            .unwrap_or_else(|| "0.0.0.0".to_string());

        let api_token = std::env::var("ADMIN_IT_API_TOKEN")
            .ok()
            .map(|s| s.trim().to_string())
            .filter(|s| !s.is_empty());

        let bind_ip: IpAddr = requested_host
            .parse()
            .unwrap_or(IpAddr::V4(Ipv4Addr::UNSPECIFIED));

        let cors = CorsLayer::new()
            .allow_origin(Any)
            .allow_methods([Method::GET, Method::POST, Method::OPTIONS])
            .allow_headers([
                header::AUTHORIZATION,
                header::CONTENT_TYPE,
                HeaderName::from_static("x-admin-user"),
            ]);

        let app = api_router
            .layer(middleware::from_fn_with_state(api_token, security_guard))
            .layer(cors)
            .with_state(state.clone());

        let addr = SocketAddr::new(bind_ip, port);
        match tokio::net::TcpListener::bind(addr).await {
            Ok(listener) => {
                if let Ok(mut guard) = state.write() {
                    guard.web_server = WebServerState::Running(port);
                    guard.push_audit(
                        "Web",
                        format!(
                            "Axum HTTP/Mugikor zerbitzaria martxan http://{bind_ip}:{port}/ (LAN + Tailscale + USB)"
                        ),
                    );
                }

                if let Err(err) = axum::serve(
                    listener,
                    app.into_make_service_with_connect_info::<SocketAddr>(),
                )
                .await
                {
                    if let Ok(mut guard) = state.write() {
                        guard.web_server = WebServerState::Error(err.to_string());
                    }
                }
            }
            Err(err) => {
                if let Ok(mut guard) = state.write() {
                    if err.kind() == std::io::ErrorKind::AddrInUse {
                        guard.web_server = WebServerState::PortOccupied(port);
                        guard.push_audit(
                            "Web",
                            format!(
                                "{port} ataka beste prozesu batek okupatuta dauka; mahaigaineko egui moduan jarraitzen da"
                            ),
                        );
                    } else {
                        guard.web_server = WebServerState::Error(err.to_string());
                    }
                }
            }
        }
    });
}
