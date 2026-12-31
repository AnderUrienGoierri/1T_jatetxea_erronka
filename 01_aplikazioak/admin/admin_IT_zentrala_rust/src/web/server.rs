use crate::services::docker::{docker_compose_all, docker_container_action, fetch_docker_logs};
use crate::services::lab::{launch_rdp_for_node, launch_ssh_for_node, run_ping_tool};
use crate::services::vbox::{vbox_infra_group_action, vbox_vm_action};
use crate::state::{SharedState, WebServerState};
use axum::{
    extract::{Extension, Path, Request, State},
    http::{
        header::{self, HeaderName},
        HeaderValue, Method, StatusCode,
    },
    middleware::{self, Next},
    response::{Html, IntoResponse, Response},
    routing::{get, post},
    Json, Router,
};
use serde::Deserialize;
use serde_json::{json, Value};
use std::net::{IpAddr, Ipv4Addr, SocketAddr};
use std::path::PathBuf;
use tower_http::cors::{AllowOrigin, CorsLayer};

pub const DEFAULT_PORT: u16 = 5001;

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

async fn require_bearer_for_post(
    State(expected_token): State<Option<String>>,
    req: Request,
    next: Next,
) -> Response {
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

fn locate_wwwroot() -> Option<PathBuf> {
    let candidates = [
        PathBuf::from("../admin_IT_zentrala/server/Jatetxea.AdminZentrala/wwwroot"),
        PathBuf::from("01_aplikazioak/admin/admin_IT_zentrala/server/Jatetxea.AdminZentrala/wwwroot"),
        PathBuf::from("wwwroot"),
    ];

    for path in candidates {
        if path.join("index.html").exists() {
            return Some(path);
        }
    }

    if let Ok(exe) = std::env::current_exe() {
        let mut dir = exe.parent().map(PathBuf::from);
        for _ in 0..6 {
            if let Some(ref current) = dir {
                let candidate = current.join("01_aplikazioak/admin/admin_IT_zentrala/server/Jatetxea.AdminZentrala/wwwroot");
                if candidate.join("index.html").exists() {
                    return Some(candidate);
                }
                let sibling = current.join("admin_IT_zentrala/server/Jatetxea.AdminZentrala/wwwroot");
                if sibling.join("index.html").exists() {
                    return Some(sibling);
                }
                dir = current.parent().map(PathBuf::from);
            }
        }
    }

    None
}

async fn health_handler() -> Json<Value> {
    Json(json!({
        "status": "ok",
        "engine": "rust-axum",
        "service": "1T Jatetxea IT Kontrol Zentrala"
    }))
}

async fn admins_handler(State(state): State<SharedState>) -> Json<Value> {
    let admins = state
        .read()
        .map(|g| g.admins.clone())
        .unwrap_or_default();
    Json(json!(admins))
}

async fn audit_handler(State(state): State<SharedState>) -> Json<Value> {
    let entries = state
        .read()
        .map(|g| g.audit.clone())
        .unwrap_or_default();
    Json(json!(entries))
}

async fn system_resources_handler(State(state): State<SharedState>) -> Json<Value> {
    let sys = state
        .read()
        .map(|g| g.system.clone())
        .unwrap_or_default();
    Json(json!(sys))
}

async fn health_ports_handler(State(state): State<SharedState>) -> Json<Value> {
    let ports = state
        .read()
        .map(|g| g.ports.clone())
        .unwrap_or_default();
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
        Ok(logs) => (StatusCode::OK, Json(json!({ "ok": true, "service": service, "logs": logs }))),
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

async fn lab_status_handler(State(state): State<SharedState>) -> Json<Value> {
    let (nodes, last_scan) = state
        .read()
        .map(|g| (g.lab_nodes.clone(), g.lab_last_scan.clone()))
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

async fn fallback_index_handler(
    State(state): State<SharedState>,
    Extension(port): Extension<u16>,
) -> Html<String> {
    let (online, total, cpu, ram_used, ram_total) = state
        .read()
        .map(|g| {
            (
                g.online_count(),
                g.ports.len(),
                g.system.cpu_percent,
                g.system.ram_used_gb,
                g.system.ram_total_gb,
            )
        })
        .unwrap_or((0, 0, 0.0, 0.0, 0.0));

    Html(format!(
        r#"<!doctype html>
<html lang="eu">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width,initial-scale=1">
  <title>1T Jatetxea · IT Kontrol Zentrala (Rust)</title>
  <style>
    body {{ font-family: 'Segoe UI', system-ui, sans-serif; background: #161316; color: #faf7f2; margin: 0; padding: 2rem; }}
    .card {{ max-width: 720px; margin: 0 auto; background: #211c21; border: 1px solid #881337; border-radius: 14px; padding: 1.75rem; }}
    h1 {{ margin-top: 0; color: #faf7f2; }}
    .badge {{ display: inline-block; background: #881337; color: #fde68a; padding: 4px 10px; border-radius: 999px; font-size: 0.85rem; }}
    .grid {{ display: grid; grid-template-columns: repeat(3, 1fr); gap: 1rem; margin: 1.5rem 0; }}
    .kpi {{ background: #161316; border: 1px solid #3a2d35; border-radius: 10px; padding: 1rem; }}
    .kpi span {{ display: block; color: #a8a29e; font-size: 0.85rem; }}
    .kpi strong {{ font-size: 1.4rem; color: #d4a359; }}
    a {{ color: #d4a359; }}
  </style>
</head>
<body>
  <div class="card">
    <span class="badge">RUST · AXUM + EGUI</span>
    <h1>1T Jatetxea — IT Kontrol Zentrala</h1>
    <p>Barneko HTTP zerbitzaria martxan dago <code>http://localhost:{port}/</code> helbidean.</p>
    <div class="grid">
      <div class="kpi"><span>Zerbitzuak Online</span><strong>{online} / {total}</strong></div>
      <div class="kpi"><span>CPU Erabilera</span><strong>{cpu:.1}%</strong></div>
      <div class="kpi"><span>RAM Memoria</span><strong>{ram_used:.1} / {ram_total:.1} GB</strong></div>
    </div>
    <p>API endpointak: <a href="/health">/health</a> · <a href="/api/health/ports">/api/health/ports</a> · <a href="/api/system/resources">/api/system/resources</a> · <a href="/api/audit">/api/audit</a></p>
  </div>
</body>
</html>"#
    ))
}

pub fn start_web_server(state: SharedState, port: u16) {
    tokio::spawn(async move {
        let wwwroot = locate_wwwroot();
        let has_wwwroot = wwwroot.is_some();

        if let Ok(mut guard) = state.write() {
            guard.wwwroot_found = has_wwwroot;
        }

        let api_router = Router::new()
            .route("/health", get(health_handler))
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
            .route("/api/lab/physical-status", get(lab_status_handler))
            .route("/api/lab/ping", post(lab_ping_handler))
            .route("/api/lab/connect/:target/:protocol", post(lab_connect_handler));

        let requested_host = std::env::var("ADMIN_IT_BIND_HOST")
            .ok()
            .map(|s| s.trim().to_string())
            .filter(|s| !s.is_empty())
            .unwrap_or_else(|| "127.0.0.1".to_string());

        let api_token = std::env::var("ADMIN_IT_API_TOKEN")
            .ok()
            .map(|s| s.trim().to_string())
            .filter(|s| !s.is_empty());

        let mut bind_ip: IpAddr = match requested_host.parse() {
            Ok(ip) => ip,
            Err(_) => {
                if let Ok(mut guard) = state.write() {
                    guard.push_audit(
                        "Web",
                        format!(
                            "ADMIN_IT_BIND_HOST baliogabea ('{requested_host}'); 127.0.0.1 helbidera itzultzen da"
                        ),
                    );
                }
                IpAddr::V4(Ipv4Addr::LOCALHOST)
            }
        };

        if !bind_ip.is_loopback() && api_token.is_none() {
            if let Ok(mut guard) = state.write() {
                guard.push_audit(
                    "Segurtasuna",
                    format!(
                        "ADMIN_IT_BIND_HOST={bind_ip} ukatu da ADMIN_IT_API_TOKEN ezarri gabe dagoelako; 127.0.0.1 helbidean lotzen da"
                    ),
                );
            }
            bind_ip = IpAddr::V4(Ipv4Addr::LOCALHOST);
        }

        let allowed_origins = [
            HeaderValue::from_static("http://localhost:5001"),
            HeaderValue::from_static("http://127.0.0.1:5001"),
            HeaderValue::from_static("http://localhost:5000"),
            HeaderValue::from_static("http://127.0.0.1:5000"),
        ];
        let cors = CorsLayer::new()
            .allow_origin(AllowOrigin::list(allowed_origins))
            .allow_methods([Method::GET, Method::POST, Method::OPTIONS])
            .allow_headers([
                header::AUTHORIZATION,
                header::CONTENT_TYPE,
                HeaderName::from_static("x-admin-user"),
            ]);

        let app = api_router
            .route("/", get(fallback_index_handler))
            .layer(Extension(port))
            .layer(middleware::from_fn_with_state(
                api_token,
                require_bearer_for_post,
            ))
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
                            "Axum HTTP zerbitzaria martxan http://{bind_ip}:{port}/ (wwwroot={})",
                            if has_wwwroot { "bai" } else { "fallback" }
                        ),
                    );
                }

                if let Err(err) = axum::serve(listener, app).await {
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
                                "{port} ataka beste prozesu batek (.NET) okupatuta dauka; mahaigaineko egui moduan jarraitzen da"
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
