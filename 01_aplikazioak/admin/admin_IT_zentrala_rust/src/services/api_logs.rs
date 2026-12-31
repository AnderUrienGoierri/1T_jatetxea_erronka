use crate::state::{ApiAppSummary, ApiHealthSnapshot, ApiLogEntry, SharedState};
use chrono::{Duration as ChronoDuration, Local};
use serde_json::Value;
use std::collections::HashMap;
use std::path::PathBuf;
use std::time::{Duration, Instant};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::TcpStream;

const AUTO_CANDIDATES: &[(&str, u16)] = &[
    ("192.168.20.5", 5050),
    ("127.0.0.1", 5050),
    ("127.0.0.1", 5051),
];

struct HttpResponse {
    status_code: u16,
    body: String,
    elapsed_ms: u64,
}

async fn http_get(host: &str, port: u16, path: &str, timeout_ms: u64) -> Result<HttpResponse, String> {
    let start = Instant::now();
    let addr = format!("{host}:{port}");

    let mut stream = tokio::time::timeout(Duration::from_millis(timeout_ms), TcpStream::connect(&addr))
        .await
        .map_err(|_| format!("Denbora-muga ({addr})"))?
        .map_err(|e| format!("Konexio errorea ({addr}): {e}"))?;

    let client_host = std::env::var("COMPUTERNAME").unwrap_or_else(|_| "Win11Pro".to_string());
    let client_user = std::env::var("USERNAME").unwrap_or_else(|_| "-".to_string());
    let req = format!(
        "GET {path} HTTP/1.1\r\nHost: {host}:{port}\r\nUser-Agent: AdminIT-Zentrala-Rust/1.0\r\nX-App-Id: admin_it\r\nX-App-Name: Admin IT Zentrala (Rust)\r\nX-Client-Host: {client_host}\r\nX-Client-User: {client_user}\r\nAccept: application/json\r\nConnection: close\r\n\r\n"
    );

    tokio::time::timeout(Duration::from_millis(timeout_ms), stream.write_all(req.as_bytes()))
        .await
        .map_err(|_| "Idazketa denbora-muga".to_string())?
        .map_err(|e| format!("Idazketa errorea: {e}"))?;

    let mut raw = Vec::with_capacity(8192);
    let mut buf = [0u8; 4096];
    let read_res = tokio::time::timeout(Duration::from_millis(timeout_ms), async {
        loop {
            match stream.read(&mut buf).await {
                Ok(0) => break Ok(()),
                Ok(n) => {
                    raw.extend_from_slice(&buf[..n]);
                    if raw.len() > 2 * 1024 * 1024 {
                        break Ok(());
                    }
                }
                Err(e) => break Err(e),
            }
        }
    })
    .await;

    match read_res {
        Ok(Ok(())) => {}
        Ok(Err(e)) => return Err(format!("Irakurketa errorea: {e}")),
        Err(_) => return Err("Erantzun denbora-muga".to_string()),
    }

    let elapsed_ms = start.elapsed().as_millis() as u64;
    let Some(sep_idx) = find_subslice(&raw, b"\r\n\r\n") else {
        return Err("HTTP erantzun baliogabea".to_string());
    };
    let headers_part = String::from_utf8_lossy(&raw[..sep_idx]);
    let body_bytes = &raw[sep_idx + 4..];

    let status_code = headers_part
        .lines()
        .next()
        .and_then(|line| line.split_whitespace().nth(1))
        .and_then(|code| code.parse::<u16>().ok())
        .unwrap_or(0);

    let is_chunked = headers_part
        .lines()
        .any(|l| l.to_ascii_lowercase().contains("transfer-encoding: chunked"));

    let decoded_bytes = if is_chunked {
        decode_chunked_bytes(body_bytes)
    } else {
        body_bytes.to_vec()
    };
    let body = String::from_utf8_lossy(&decoded_bytes).into_owned();

    Ok(HttpResponse {
        status_code,
        body,
        elapsed_ms,
    })
}

fn find_subslice(haystack: &[u8], needle: &[u8]) -> Option<usize> {
    haystack.windows(needle.len()).position(|w| w == needle)
}

fn decode_chunked_bytes(input: &[u8]) -> Vec<u8> {
    let mut out = Vec::new();
    let mut rest = input;
    let mut parsed_any = false;
    loop {
        let Some(line_end) = find_subslice(rest, b"\r\n") else {
            break;
        };
        let size_line = String::from_utf8_lossy(&rest[..line_end]);
        let size_hex = size_line.split(';').next().unwrap_or("").trim();
        let Ok(size) = usize::from_str_radix(size_hex, 16) else {
            break;
        };
        parsed_any = true;
        if size == 0 {
            break;
        }
        let after_size = &rest[line_end + 2..];
        if after_size.len() < size {
            out.extend_from_slice(after_size);
            break;
        }
        out.extend_from_slice(&after_size[..size]);
        rest = after_size[size..]
            .strip_prefix(b"\r\n")
            .unwrap_or(&after_size[size..]);
    }
    if !parsed_any && out.is_empty() {
        input.to_vec()
    } else {
        out
    }
}

fn target_candidates(selected: &str) -> Vec<(&'static str, u16)> {
    match selected {
        "192.168.20.5:5050" => vec![("192.168.20.5", 5050)],
        "127.0.0.1:5050" => vec![("127.0.0.1", 5050)],
        "127.0.0.1:5051" => vec![("127.0.0.1", 5051)],
        _ => AUTO_CANDIDATES.to_vec(),
    }
}

pub async fn refresh_api_monitor(state: SharedState) {
    let (selected_target, existing_apps, existing_logs) = {
        let Ok(guard) = state.read() else {
            return;
        };
        (
            guard.api_monitor.selected_target.clone(),
            guard.api_monitor.apps.clone(),
            guard.api_monitor.logs.clone(),
        )
    };

    let candidates = target_candidates(&selected_target);
    let mut active_host: Option<(&str, u16, HttpResponse)> = None;
    let mut last_err = String::from("Ez dago erantzuten duen APIrik");

    for (host, port) in candidates {
        match http_get(host, port, "/health", 1200).await {
            Ok(resp) if resp.status_code > 0 => {
                active_host = Some((host, port, resp));
                break;
            }
            Ok(resp) => {
                last_err = format!("HTTP {} ({host}:{port})", resp.status_code);
            }
            Err(e) => {
                last_err = e;
            }
        }
    }

    let now = Local::now();
    let now_str = now.format("%H:%M:%S").to_string();
    let today_str = now.format("%Y-%m-%d").to_string();
    let yesterday_str = (now - ChronoDuration::days(1)).format("%Y-%m-%d").to_string();

    let Some((host, port, health_resp)) = active_host else {
        if let Ok(mut guard) = state.write() {
            guard.api_monitor.health = ApiHealthSnapshot {
                reachable: false,
                api_status: "Offline".into(),
                database: "Ezezaguna".into(),
                engine: "-".into(),
                server: "-".into(),
                location: "-".into(),
                latency_ms: None,
                endpoint_url: if selected_target == "Auto" {
                    "192.168.20.5:5050 / 127.0.0.1:5050".into()
                } else {
                    selected_target
                },
                checked_at: now_str.clone(),
                error_detail: Some(last_err),
            };
            guard.api_monitor.source_mode = "Lineaz kanpo".into();
            guard.api_monitor.last_updated = now_str;
        }
        return;
    };

    let default_location = if host == "192.168.20.5" {
        "Rack Fisikoa".to_string()
    } else {
        "VM / Lokala".to_string()
    };

    let endpoint_url = format!("http://{host}:{port}/api/v1");
    let health_json: Value = serde_json::from_str(&health_resp.body).unwrap_or(Value::Null);
    let health = ApiHealthSnapshot {
        reachable: true,
        api_status: health_json
            .get("status")
            .and_then(|v| v.as_str())
            .unwrap_or(if health_resp.status_code == 200 {
                "Healthy"
            } else {
                "Unhealthy"
            })
            .to_string(),
        database: health_json
            .get("database")
            .and_then(|v| v.as_str())
            .unwrap_or("-")
            .to_string(),
        engine: health_json
            .get("engine")
            .and_then(|v| v.as_str())
            .unwrap_or("MySQL")
            .to_string(),
        server: health_json
            .get("server")
            .and_then(|v| v.as_str())
            .unwrap_or("-")
            .to_string(),
        location: default_location.clone(),
        latency_ms: Some(health_resp.elapsed_ms),
        endpoint_url,
        checked_at: now_str.clone(),
        error_detail: health_json
            .get("errorea")
            .and_then(|v| v.as_str())
            .map(|s| s.to_string()),
    };

    // Fetch connected apps summary
    let apps = match http_get(host, port, "/api/v1/aplikazioak-linean", 1500).await {
        Ok(resp) if resp.status_code == 200 => parse_apps(&resp.body),
        _ => existing_apps.clone(),
    };

    // Fetch live request logs from /api/v1/api-logak, or synthesize from app activity changes
    let mut source_mode = "REST API (/api-logak)".to_string();
    let (logs, total_requests, error_requests) =
        match http_get(host, port, "/api/v1/api-logak?limit=150", 1500).await {
            Ok(resp) if resp.status_code == 200 => {
                parse_api_logs(&resp.body, &today_str, &default_location)
            }
            _ => {
                source_mode = "REST API (/aplikazioak-linean)".to_string();
                synthesize_logs_from_apps(
                    &existing_apps,
                    &apps,
                    existing_logs,
                    &today_str,
                    &yesterday_str,
                    &now_str,
                    &default_location,
                )
            }
        };

    if let Ok(mut guard) = state.write() {
        guard.api_monitor.health = health;
        guard.api_monitor.apps = apps;
        guard.api_monitor.logs = logs;
        guard.api_monitor.total_requests = total_requests;
        guard.api_monitor.error_requests = error_requests;
        guard.api_monitor.source_mode = source_mode;
        guard.api_monitor.last_updated = now_str;
    }
}

fn parse_apps(body: &str) -> Vec<ApiAppSummary> {
    let Ok(val) = serde_json::from_str::<Value>(body) else {
        return Vec::new();
    };
    let Some(arr) = val.get("aplikazioak").and_then(|v| v.as_array()) else {
        return Vec::new();
    };

    arr.iter()
        .map(|item| ApiAppSummary {
            id: item.get("id").and_then(|v| v.as_str()).unwrap_or("").to_string(),
            name: item
                .get("izena")
                .and_then(|v| v.as_str())
                .unwrap_or("-")
                .to_string(),
            role: item
                .get("rola")
                .and_then(|v| v.as_str())
                .unwrap_or("-")
                .to_string(),
            ip: item
                .get("ip")
                .and_then(|v| v.as_str())
                .unwrap_or("-")
                .to_string(),
            status: item
                .get("egoera")
                .and_then(|v| v.as_str())
                .unwrap_or("DESKONEKTATUTA")
                .to_string(),
            last_request: item
                .get("azkenEskaera")
                .and_then(|v| v.as_str())
                .unwrap_or("-")
                .to_string(),
            last_time: item
                .get("azkenOrdua")
                .and_then(|v| v.as_str())
                .unwrap_or("-")
                .to_string(),
            total_requests: item
                .get("eskaerakGuztira")
                .and_then(|v| v.as_u64())
                .unwrap_or(0),
            users_text: item
                .get("erabiltzaileakTestua")
                .and_then(|v| v.as_str())
                .unwrap_or("")
                .to_string(),
        })
        .collect()
}

fn parse_api_logs(body: &str, default_date: &str, default_location: &str) -> (Vec<ApiLogEntry>, u64, u64) {
    let Ok(val) = serde_json::from_str::<Value>(body) else {
        return (Vec::new(), 0, 0);
    };
    let total = val.get("guztira").and_then(|v| v.as_u64()).unwrap_or(0);
    let errors = val.get("erroreak").and_then(|v| v.as_u64()).unwrap_or(0);
    let Some(arr) = val.get("logak").and_then(|v| v.as_array()) else {
        return (Vec::new(), total, errors);
    };

    let logs = arr
        .iter()
        .map(|item| {
            let api_loc = item.get("lekua").and_then(|v| v.as_str()).unwrap_or("");
            let location = if !api_loc.is_empty() && api_loc != "-" {
                api_loc.to_string()
            } else {
                default_location.to_string()
            };
            ApiLogEntry {
                id: item.get("id").and_then(|v| v.as_u64()).unwrap_or(0),
                date: item
                    .get("data")
                    .and_then(|v| v.as_str())
                    .filter(|s| !s.is_empty())
                    .unwrap_or(default_date)
                    .to_string(),
                time: item
                    .get("ordua")
                    .and_then(|v| v.as_str())
                    .unwrap_or("-")
                    .to_string(),
                method: item
                    .get("metodoa")
                    .and_then(|v| v.as_str())
                    .unwrap_or("HTTP")
                    .to_string(),
                path: item
                    .get("bidea")
                    .and_then(|v| v.as_str())
                    .unwrap_or("/")
                    .to_string(),
                status_code: item
                    .get("egoeraKodea")
                    .and_then(|v| v.as_u64())
                    .unwrap_or(200) as u16,
                duration_ms: item
                    .get("iraupenaMs")
                    .and_then(|v| v.as_u64())
                    .unwrap_or(0),
                app_id: item
                    .get("appId")
                    .and_then(|v| v.as_str())
                    .unwrap_or("")
                    .to_string(),
                app_name: item
                    .get("appIzena")
                    .and_then(|v| v.as_str())
                    .unwrap_or("-")
                    .to_string(),
                role: item
                    .get("rola")
                    .and_then(|v| v.as_str())
                    .unwrap_or("-")
                    .to_string(),
                ip: item
                    .get("ip")
                    .and_then(|v| v.as_str())
                    .unwrap_or("-")
                    .to_string(),
                user: item
                    .get("erabiltzailea")
                    .and_then(|v| v.as_str())
                    .unwrap_or("-")
                    .to_string(),
                location,
                machine: item
                    .get("makina")
                    .and_then(|v| v.as_str())
                    .filter(|s| !s.is_empty())
                    .unwrap_or("-")
                    .to_string(),
                win_user: item
                    .get("winErabiltzailea")
                    .and_then(|v| v.as_str())
                    .filter(|s| !s.is_empty())
                    .unwrap_or("-")
                    .to_string(),
            }
        })
        .collect();

    (logs, total, errors)
}

fn synthesize_logs_from_apps(
    prev: &[ApiAppSummary],
    curr: &[ApiAppSummary],
    mut logs: Vec<ApiLogEntry>,
    today_date: &str,
    yesterday_date: &str,
    now_hms: &str,
    default_location: &str,
) -> (Vec<ApiLogEntry>, u64, u64) {
    let prev_map: HashMap<&str, &ApiAppSummary> =
        prev.iter().map(|a| (a.id.as_str(), a)).collect();

    let mut next_id = logs.first().map(|l| l.id + 1).unwrap_or(1);
    let total: u64 = curr.iter().map(|a| a.total_requests).sum();

    for app in curr {
        if app.total_requests == 0 || app.last_request == "-" {
            continue;
        }
        let changed = match prev_map.get(app.id.as_str()) {
            Some(old) => old.total_requests != app.total_requests || old.last_request != app.last_request,
            None => true,
        };
        if changed {
            let mut parts = app.last_request.splitn(2, ' ');
            let method = parts.next().unwrap_or("HTTP").to_string();
            let path = parts.next().unwrap_or(&app.last_request).to_string();
            let user = if app.users_text.is_empty() {
                "-".to_string()
            } else {
                app.users_text
                    .split(':')
                    .nth(1)
                    .unwrap_or(&app.users_text)
                    .trim()
                    .to_string()
            };
            // Atzoko konexio zaharrak (DESKONEKTATUTA eta ordua oraingoa baino beranduago) atzoko datarekin markatu
            let entry_date = if app.status == "DESKONEKTATUTA" && app.last_time.as_str() > now_hms {
                yesterday_date.to_string()
            } else {
                today_date.to_string()
            };
            logs.insert(
                0,
                ApiLogEntry {
                    id: next_id,
                    date: entry_date,
                    time: app.last_time.clone(),
                    method,
                    path,
                    status_code: 200,
                    duration_ms: 0,
                    app_id: app.id.clone(),
                    app_name: app.name.clone(),
                    role: app.role.clone(),
                    ip: app.ip.clone(),
                    user,
                    location: default_location.to_string(),
                    machine: "-".to_string(),
                    win_user: "-".to_string(),
                },
            );
            next_id += 1;
        }
    }

    if logs.len() > 150 {
        logs.truncate(150);
    }

    (logs, total, 0)
}

pub fn start_api_monitor_loop(state: SharedState) {
    tokio::spawn(async move {
        let mut tick = tokio::time::interval(Duration::from_secs(2));
        loop {
            tick.tick().await;
            let paused = state
                .read()
                .map(|g| g.api_monitor.paused)
                .unwrap_or(false);
            if !paused {
                refresh_api_monitor(state.clone()).await;
            }
        }
    });
}

fn pdf_escape(s: &str) -> String {
    let mut out = String::with_capacity(s.len());
    for ch in s.chars() {
        let ascii = match ch {
            'á' | 'à' | 'ä' => 'a',
            'é' | 'è' | 'ë' => 'e',
            'í' | 'ì' | 'ï' => 'i',
            'ó' | 'ò' | 'ö' => 'o',
            'ú' | 'ù' | 'ü' => 'u',
            'ñ' => 'n',
            'Ñ' => 'N',
            '·' => '-',
            c if c.is_ascii() => c,
            _ => '?',
        };
        match ascii {
            '\\' => out.push_str("\\\\"),
            '(' => out.push_str("\\("),
            ')' => out.push_str("\\)"),
            c => out.push(c),
        }
    }
    out
}

fn trunc_pad(s: &str, max_len: usize) -> String {
    let chars: Vec<char> = s.chars().collect();
    if chars.len() > max_len {
        let cut: String = chars[..max_len.saturating_sub(1)].iter().collect();
        format!("{cut}.")
    } else {
        format!("{s:<width$}", width = max_len)
    }
}

pub fn export_logs_to_pdf(
    logs: &[&ApiLogEntry],
    health: &ApiHealthSnapshot,
    date_from: &str,
    time_from: &str,
    date_to: &str,
    time_to: &str,
) -> Result<PathBuf, String> {
    let mut dir = std::env::current_dir().unwrap_or_else(|_| PathBuf::from("."));
    if let Ok(home) = std::env::var("USERPROFILE") {
        let docs = PathBuf::from(home).join("Documents");
        if docs.exists() {
            dir = docs;
        }
    }
    let filename = format!("api_logak_{}.pdf", Local::now().format("%Y%m%d_%H%M%S"));
    let out_path = dir.join(filename);

    let rows_per_page = 34;
    let total_pages = (logs.len().max(1) + rows_per_page - 1) / rows_per_page;

    // Build page content streams (A4 Landscape: 842 x 595 pt)
    let mut page_streams: Vec<String> = Vec::new();
    let df_lbl = if date_from.trim().is_empty() { "*" } else { date_from.trim() };
    let dt_lbl = if date_to.trim().is_empty() { "*" } else { date_to.trim() };
    let from_lbl = if time_from.trim().is_empty() { "00:00" } else { time_from.trim() };
    let to_lbl = if time_to.trim().is_empty() { "23:59" } else { time_to.trim() };

    for page_idx in 0..total_pages {
        let start = page_idx * rows_per_page;
        let end = (start + rows_per_page).min(logs.len());
        let mut s = String::new();

        s.push_str("BT\n/F2 14 Tf\n36 560 Td\n");
        s.push_str(&format!(
            "({}) Tj\n",
            pdf_escape("1T JATETXEA - REST API Deien Log Txostena")
        ));
        s.push_str("/F1 9 Tf\n0 -16 Td\n");
        s.push_str(&format!(
            "({}) Tj\n",
            pdf_escape(&format!(
                "Tartea: {} {} -> {} {}  |  API: {} ({})  |  Erregistroak: {}  |  Orria {}/{}",
                df_lbl,
                from_lbl,
                dt_lbl,
                to_lbl,
                health.api_status,
                health.endpoint_url,
                logs.len(),
                page_idx + 1,
                total_pages
            ))
        ));

        s.push_str("/F3 8 Tf\n0 -20 Td\n");
        let header = format!(
            "{} {} {} {} {} {} {} {} {} {}",
            trunc_pad("Data", 10),
            trunc_pad("Ordua", 12),
            trunc_pad("Lekua", 12),
            trunc_pad("Met", 6),
            trunc_pad("Kod", 3),
            trunc_pad("ms", 5),
            trunc_pad("Aplikazioa", 24),
            trunc_pad("Erabiltzailea", 14),
            trunc_pad("Endpoint Bidea", 32),
            trunc_pad("IP", 15),
        );
        s.push_str(&format!("({}) Tj\n", pdf_escape(&header)));
        s.push_str("0 -12 Td\n");
        s.push_str(&format!("({}) Tj\n", pdf_escape(&"-".repeat(142))));

        if logs.is_empty() {
            s.push_str("0 -16 Td\n");
            s.push_str("(Ez da erregistrorik aurkitu aukeratutako denbora tartean.) Tj\n");
        } else {
            for entry in &logs[start..end] {
                s.push_str("0 -13 Td\n");
                let line = format!(
                    "{} {} {} {} {} {} {} {} {} {}",
                    trunc_pad(&entry.date, 10),
                    trunc_pad(&entry.time, 12),
                    trunc_pad(&entry.location, 12),
                    trunc_pad(&entry.method, 6),
                    trunc_pad(&entry.status_code.to_string(), 3),
                    trunc_pad(&entry.duration_ms.to_string(), 5),
                    trunc_pad(&entry.app_name, 24),
                    trunc_pad(&entry.user, 14),
                    trunc_pad(&entry.path, 32),
                    trunc_pad(&entry.ip, 15),
                );
                s.push_str(&format!("({}) Tj\n", pdf_escape(&line)));
            }
        }
        s.push_str("ET\n");
        page_streams.push(s);
    }

    // Assemble PDF objects:
    // 1: Catalog, 2: Pages, 3: F1 Helvetica, 4: F2 Helvetica-Bold, 5: F3 Courier
    // Then per page: (6 + 2*i) Page, (7 + 2*i) Content
    let mut objects: Vec<String> = Vec::new();
    let kids: Vec<String> = (0..total_pages).map(|i| format!("{} 0 R", 6 + i * 2)).collect();
    objects.push("<< /Type /Catalog /Pages 2 0 R >>".into());
    objects.push(format!(
        "<< /Type /Pages /Kids [{}] /Count {} >>",
        kids.join(" "),
        total_pages
    ));
    objects.push("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>".into());
    objects.push("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>".into());
    objects.push("<< /Type /Font /Subtype /Type1 /BaseFont /Courier >>".into());

    for (i, stream) in page_streams.iter().enumerate() {
        let content_id = 7 + i * 2;
        objects.push(format!(
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] /Resources << /Font << /F1 3 0 R /F2 4 0 R /F3 5 0 R >> >> /Contents {content_id} 0 R >>"
        ));
        objects.push(format!(
            "<< /Length {} >>\nstream\n{}endstream",
            stream.len(),
            stream
        ));
    }

    let mut pdf = String::from("%PDF-1.4\n");
    let mut offsets: Vec<usize> = Vec::with_capacity(objects.len() + 1);
    offsets.push(0);
    for (idx, obj) in objects.iter().enumerate() {
        offsets.push(pdf.len());
        pdf.push_str(&format!("{} 0 obj\n{}\nendobj\n", idx + 1, obj));
    }
    let xref_pos = pdf.len();
    pdf.push_str(&format!("xref\n0 {}\n0000000000 65535 f \n", objects.len() + 1));
    for off in &offsets[1..] {
        pdf.push_str(&format!("{off:010} 00000 n \n"));
    }
    pdf.push_str(&format!(
        "trailer\n<< /Size {} /Root 1 0 R >>\nstartxref\n{xref_pos}\n%%EOF\n",
        objects.len() + 1
    ));

    std::fs::write(&out_path, pdf.as_bytes()).map_err(|e| format!("PDF idazketa errorea: {e}"))?;
    Ok(out_path)
}
