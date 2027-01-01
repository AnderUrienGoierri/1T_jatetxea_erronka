use crate::state::SharedState;
use std::process::Command;

#[cfg(target_os = "windows")]
use std::os::windows::process::CommandExt;

#[cfg(target_os = "windows")]
const CREATE_NO_WINDOW: u32 = 0x08000000;

const DMZ_SSH_TARGET: &str = "taldea1@100.123.223.123";
pub const PUBLIC_WEB_URL: &str = "https://1taldea-dmz.taila8fb4c.ts.net/";

fn run_dmz_ssh(remote_cmd: &str) -> Result<(bool, String), String> {
    let mut cmd = Command::new("ssh");
    cmd.args([
        "-o",
        "BatchMode=yes",
        "-o",
        "ConnectTimeout=5",
        "-o",
        "StrictHostKeyChecking=no",
        DMZ_SSH_TARGET,
        remote_cmd,
    ]);
    #[cfg(target_os = "windows")]
    {
        cmd.creation_flags(CREATE_NO_WINDOW);
    }

    let output = cmd
        .output()
        .map_err(|e| format!("SSH abiarazteko errorea: {e}"))?;

    let stdout = String::from_utf8_lossy(&output.stdout).trim().to_string();
    let stderr = String::from_utf8_lossy(&output.stderr).trim().to_string();
    let combined = match (stdout.is_empty(), stderr.is_empty()) {
        (false, false) => format!("{stdout}\n{stderr}"),
        (false, true) => stdout,
        (true, false) => stderr,
        (true, true) => String::new(),
    };
    Ok((output.status.success(), combined))
}

pub async fn refresh_public_funnel_status(state: SharedState) {
    let res = tokio::task::spawn_blocking(|| run_dmz_ssh("tailscale funnel status")).await;

    let (checked, enabled, msg) = match res {
        Ok(Ok((true, out))) => {
            let lower = out.to_lowercase();
            let is_on = lower.contains("(funnel on)")
                && (lower.contains("127.0.0.1:80") || lower.contains("localhost:80"));
            if is_on {
                (true, true, "Web publikoa aktibo (Tailscale Funnel ON)".into())
            } else {
                (true, false, "Weba pribatuan (Tailscale Funnel OFF)".into())
            }
        }
        Ok(Ok((false, out))) => (
            false,
            false,
            if out.is_empty() {
                "Ezin izan da 1taldea-dmz Tailscale egoera egiaztatu".into()
            } else {
                out
            },
        ),
        Ok(Err(e)) => (false, false, e),
        Err(e) => (false, false, format!("Barne errorea: {e}")),
    };

    if let Ok(mut guard) = state.write() {
        guard.public_funnel.checked = checked;
        guard.public_funnel.enabled = enabled;
        guard.public_funnel.last_message = msg;
    }
}

pub async fn set_public_funnel(state: SharedState, enable: bool) -> (bool, String) {
    if let Ok(mut guard) = state.write() {
        if guard.public_funnel.busy {
            return (false, "Eragiketa bat martxan dago dagoeneko".into());
        }
        guard.public_funnel.busy = true;
    }

    let remote_cmd = if enable {
        "tailscale funnel --bg 80"
    } else {
        "tailscale funnel --https=443 off"
    };

    let res = tokio::task::spawn_blocking(move || run_dmz_ssh(remote_cmd)).await;

    let (ok, message) = match res {
        Ok(Ok((true, _out))) => {
            if enable {
                (
                    true,
                    format!("Web publikoa PIZTUTA: {PUBLIC_WEB_URL} (Tailscale Funnel ON)"),
                )
            } else {
                (
                    true,
                    "Web publikoa PRIBATUAN jarrita (Tailscale Funnel OFF)".into(),
                )
            }
        }
        Ok(Ok((false, out))) => {
            let lower = out.to_lowercase();
            if lower.contains("access denied") || lower.contains("operator") {
                (
                    false,
                    "Baimena falta da 1taldea-dmz-n. Exekutatu behin: ssh -t taldea1@100.123.223.123 \"sudo tailscale set --operator=taldea1\"".into(),
                )
            } else {
                (
                    false,
                    if out.is_empty() {
                        "Ezin izan da Tailscale Funnel aldatu".into()
                    } else {
                        out
                    },
                )
            }
        }
        Ok(Err(e)) => (false, e),
        Err(e) => (false, format!("Barne errorea: {e}")),
    };

    if let Ok(mut guard) = state.write() {
        guard.public_funnel.busy = false;
        if ok {
            guard.public_funnel.checked = true;
            guard.public_funnel.enabled = enable;
        }
        guard.public_funnel.last_message = message.clone();
        guard.push_audit("Web Publikoa", message.clone());
    }

    refresh_public_funnel_status(state).await;
    (ok, message)
}

pub fn start_funnel_monitor_loop(state: SharedState) {
    tokio::spawn(async move {
        refresh_public_funnel_status(state.clone()).await;
        let mut interval = tokio::time::interval(std::time::Duration::from_secs(30));
        loop {
            interval.tick().await;
            refresh_public_funnel_status(state.clone()).await;
        }
    });
}
