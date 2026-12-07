use crate::services::docker::{
    docker_compose_all, docker_container_action, fetch_docker_logs, refresh_docker_status,
};
use crate::services::health::refresh_all_ports;
use crate::services::vbox::{refresh_vbox_status, vbox_infra_group_action, vbox_vm_action};
use crate::state::{PortStatus, SharedState, WebServerState};
use crate::ui::theme::{self, Palette, AMBER, BURGUNDY, CRIMSON, EMERALD, GOLD, ROSE};
use crate::ui::topology::{draw_lab_topology_tab, draw_node_icon, TopologyViewState};
use egui::{
    Align, Color32, Context, FontId, Frame, Layout, Margin, ProgressBar, RichText, Rounding,
    ScrollArea, Sense, Stroke, Vec2,
};
use std::time::Duration;
use tokio::runtime::Handle;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
enum NavTab {
    Dashboard,
    Topology,
    Docker,
    VirtualBox,
    Ports,
    Audit,
    WebServer,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
enum PortFilter {
    All,
    Online,
    Offline,
    Docker,
    VirtualBox,
}

pub struct AdminZentralaApp {
    state: SharedState,
    rt: Handle,
    dark_mode: bool,
    active_tab: NavTab,
    port_filter: PortFilter,
    port_search: String,
    audit_note: String,
    topology_view: TopologyViewState,
}

impl AdminZentralaApp {
    pub fn new(cc: &eframe::CreationContext<'_>, state: SharedState, rt: Handle) -> Self {
        let dark_mode = true;
        theme::apply_theme(&cc.egui_ctx, dark_mode);

        Self {
            state,
            rt,
            dark_mode,
            active_tab: NavTab::Dashboard,
            port_filter: PortFilter::All,
            port_search: String::new(),
            audit_note: String::new(),
            topology_view: TopologyViewState::default(),
        }
    }

    fn trigger_manual_refresh(&self) {
        let st = self.state.clone();
        if let Ok(mut guard) = self.state.write() {
            guard.push_audit("Osasuna", "Eskuzko TCP ataken egiaztapena abiarazi da");
        }
        self.rt.spawn(async move {
            refresh_all_ports(st).await;
        });
    }

    fn draw_brand_badge(&self, ui: &mut egui::Ui) {
        let (rect, _) = ui.allocate_exact_size(Vec2::splat(42.0), Sense::hover());
        let painter = ui.painter();

        let (bg, border, t_color, one_color) = if self.dark_mode {
            (Color32::from_rgb(26, 22, 24), GOLD, Color32::from_rgb(250, 247, 242), GOLD)
        } else {
            (Color32::from_rgb(250, 247, 242), BURGUNDY, BURGUNDY, Color32::from_rgb(28, 25, 23))
        };

        painter.rect(rect, Rounding::same(10.0), bg, Stroke::new(1.8_f32, border));
        painter.text(
            rect.center() + Vec2::new(-5.5, -1.0),
            egui::Align2::CENTER_CENTER,
            "T",
            FontId::proportional(20.0),
            t_color,
        );
        painter.text(
            rect.center() + Vec2::new(7.5, -1.0),
            egui::Align2::CENTER_CENTER,
            "1",
            FontId::proportional(20.0),
            one_color,
        );
        painter.line_segment(
            [
                rect.left_bottom() + Vec2::new(9.0, -7.0),
                rect.right_bottom() + Vec2::new(-9.0, -7.0),
            ],
            Stroke::new(1.5_f32, GOLD),
        );
    }

    fn draw_sidebar(&mut self, ctx: &Context, p: Palette) {
        egui::SidePanel::left("sidebar")
            .resizable(false)
            .exact_width(235.0)
            .frame(
                Frame::none()
                    .fill(p.sidebar_bg)
                    .inner_margin(Margin::symmetric(14.0, 16.0))
                    .stroke(Stroke::new(1.0_f32, p.card_border)),
            )
            .show(ctx, |ui| {
                // Brand Header
                ui.horizontal(|ui| {
                    self.draw_brand_badge(ui);
                    ui.add_space(6.0);
                    ui.vertical(|ui| {
                        ui.label(
                            RichText::new("1T JATETXEA")
                                .size(15.0)
                                .strong()
                                .color(p.text_primary),
                        );
                        ui.label(
                            RichText::new("IT Kontrol Zentrala · Rust")
                                .size(11.0)
                                .color(GOLD),
                        );
                    });
                });

                ui.add_space(18.0);
                ui.label(
                    RichText::new("NABIGAZIOA")
                        .size(10.5)
                        .strong()
                        .color(p.text_muted),
                );
                ui.add_space(6.0);

                self.nav_button(ui, p, NavTab::Dashboard, "Aginte-panela");
                self.nav_button(ui, p, NavTab::Topology, "Laborategi Fisikoa & Cisco");
                self.nav_button(ui, p, NavTab::Docker, "Docker Edukiontziak");
                self.nav_button(ui, p, NavTab::VirtualBox, "VirtualBox Makinak (4)");
                self.nav_button(ui, p, NavTab::Ports, "Atakak eta Osasuna");
                self.nav_button(ui, p, NavTab::Audit, "Auditoretza Log-a");
                self.nav_button(ui, p, NavTab::WebServer, "Web Zerbitzaria (:5000)");

                // Bottom admin selector + theme toggle
                ui.with_layout(Layout::bottom_up(Align::LEFT), |ui| {
                    ui.add_space(4.0);
                    let theme_label = if self.dark_mode {
                        "Gai argira aldatu"
                    } else {
                        "Gai ilunera aldatu"
                    };
                    if ui
                        .add_sized([ui.available_width(), 32.0], egui::Button::new(theme_label))
                        .clicked()
                    {
                        self.dark_mode = !self.dark_mode;
                        theme::apply_theme(ctx, self.dark_mode);
                    }

                    ui.add_space(10.0);

                    if let Ok(mut guard) = self.state.write() {
                        let admins = guard.admins.clone();
                        let mut selected = guard.active_admin.clone();

                        ui.label(
                            RichText::new("IT ADMINISTRATZAILEA")
                                .size(10.5)
                                .strong()
                                .color(p.text_muted),
                        );
                        ui.add_space(4.0);
                        egui::ComboBox::from_id_salt("admin_selector")
                            .width(ui.available_width())
                            .selected_text(&selected)
                            .show_ui(ui, |ui| {
                                for admin in &admins {
                                    ui.selectable_value(
                                        &mut selected,
                                        admin.id.clone(),
                                        format!("{} — {}", admin.id, admin.full_name),
                                    );
                                }
                            });

                        if selected != guard.active_admin {
                            guard.active_admin = selected.clone();
                            guard.push_audit(
                                "Saioa",
                                format!("Administratzaile aktiboa aldatu da: {selected}"),
                            );
                        }
                    }
                });
            });
    }

    fn nav_button(&mut self, ui: &mut egui::Ui, p: Palette, tab: NavTab, label: &str) {
        let is_active = self.active_tab == tab;
        let fill = if is_active { BURGUNDY } else { Color32::TRANSPARENT };
        let text_color = if is_active { Color32::WHITE } else { p.text_primary };

        let btn = egui::Button::new(RichText::new(label).size(13.5).color(text_color))
            .fill(fill)
            .stroke(if is_active {
                Stroke::new(1.0_f32, GOLD)
            } else {
                Stroke::NONE
            })
            .rounding(Rounding::same(8.0));

        if ui.add_sized([ui.available_width(), 36.0], btn).clicked() {
            self.active_tab = tab;
        }
        ui.add_space(4.0);
    }

    fn draw_topbar(&mut self, ctx: &Context, p: Palette) {
        let (host, os, web_state, last_refresh) = self
            .state
            .read()
            .map(|g| {
                (
                    g.system.host_name.clone(),
                    g.system.os_name.clone(),
                    g.web_server.clone(),
                    g.last_refresh.clone(),
                )
            })
            .unwrap_or_default();

        egui::TopBottomPanel::top("topbar")
            .exact_height(60.0)
            .frame(
                Frame::none()
                    .fill(p.card_bg)
                    .inner_margin(Margin::symmetric(20.0, 12.0))
                    .stroke(Stroke::new(1.0_f32, p.card_border)),
            )
            .show(ctx, |ui| {
                ui.horizontal_centered(|ui| {
                    let title = match self.active_tab {
                        NavTab::Dashboard => "Aginte-panela",
                        NavTab::Topology => "Laborategi Fisikoa & Cisco Topologia Interaktiboa",
                        NavTab::Docker => "Docker Edukiontziak eta Compose",
                        NavTab::VirtualBox => "VirtualBox Makina Birtualak",
                        NavTab::Ports => "TCP Ataken Osasun Matrizea",
                        NavTab::Audit => "Auditoretza Erregistroa",
                        NavTab::WebServer => "Barneko HTTP Zerbitzaria (:5000)",
                    };

                    ui.vertical(|ui| {
                        ui.label(RichText::new(title).size(17.0).strong().color(p.text_primary));
                        ui.label(
                            RichText::new(format!("{host} · {os} · Eguneratua: {last_refresh}"))
                                .size(11.0)
                                .color(p.text_muted),
                        );
                    });

                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        if ui
                            .add(
                                egui::Button::new(RichText::new("Freskatu").color(Color32::WHITE))
                                    .fill(BURGUNDY)
                                    .rounding(Rounding::same(8.0)),
                            )
                            .clicked()
                        {
                            self.trigger_manual_refresh();
                        }

                        ui.add_space(8.0);

                        let (pill_text, pill_color) = match web_state {
                            WebServerState::Running(port) => {
                                (format!("● http://localhost:{port} (Rust)"), EMERALD)
                            }
                            WebServerState::PortOccupied(port) => {
                                (format!("● :{port} (Okupatuta)"), AMBER)
                            }
                            WebServerState::Starting => ("● :5001 Abiarazten...".into(), GOLD),
                            WebServerState::Error(_) => ("● Web errorea".into(), ROSE),
                        };

                        if ui
                            .add(
                                egui::Button::new(RichText::new(pill_text).color(pill_color).size(11.5))
                                    .fill(p.pill_bg)
                                    .stroke(Stroke::new(1.0_f32, pill_color))
                                    .rounding(Rounding::same(16.0)),
                            )
                            .on_hover_text("Ireki Rust egoera-orria (http://localhost:5001)")
                            .clicked()
                        {
                            ctx.open_url(egui::OpenUrl::new_tab("http://localhost:5001"));
                        }

                        ui.add_space(6.0);

                        let dotnet_up = self
                            .state
                            .read()
                            .map(|g| {
                                g.ports
                                    .iter()
                                    .any(|pt| pt.id == "admin_it" && pt.port == 5000 && pt.online)
                            })
                            .unwrap_or(false);
                        let dn_col = if dotnet_up { EMERALD } else { GOLD };

                        if ui
                            .add(
                                egui::Button::new(
                                    RichText::new("● http://localhost:5000 (.NET)")
                                        .color(dn_col)
                                        .size(11.5),
                                )
                                .fill(p.pill_bg)
                                .stroke(Stroke::new(1.0_f32, dn_col))
                                .rounding(Rounding::same(16.0)),
                            )
                            .on_hover_text("Abiarazi .NET (:5000) behar bada eta ireki nabigatzailean")
                            .clicked()
                        {
                            let st = self.state.clone();
                            let ctx_clone = ctx.clone();
                            self.rt.spawn(async move {
                                launch_dotnet_server_and_open(&st, &ctx_clone).await;
                            });
                        }
                    });
                });
            });
    }

    fn draw_dashboard(&mut self, ui: &mut egui::Ui, ctx: &Context, p: Palette) {
        let snapshot = match self.state.read() {
            Ok(g) => g.clone(),
            Err(_) => return,
        };

        let online = snapshot.online_count();
        let total = snapshot.ports.len();
        let avg_lat = snapshot
            .avg_latency_ms()
            .map(|ms| format!("{ms} ms"))
            .unwrap_or_else(|| "—".into());

        // 4 KPI Cards
        ui.columns(4, |cols| {
            self.kpi_card(
                &mut cols[0],
                p,
                "ZERBITZUAK ONLINE",
                &format!("{online} / {total}"),
                if online > 0 { EMERALD } else { AMBER },
                Some(online as f32 / total.max(1) as f32),
            );
            self.kpi_card(
                &mut cols[1],
                p,
                "CPU ERABILERA",
                &format!("{:.1}%", snapshot.system.cpu_percent),
                if snapshot.system.cpu_percent > 85.0 { ROSE } else { GOLD },
                Some((snapshot.system.cpu_percent / 100.0).clamp(0.0, 1.0)),
            );
            self.kpi_card(
                &mut cols[2],
                p,
                "RAM MEMORIA",
                &format!(
                    "{:.1} / {:.1} GB",
                    snapshot.system.ram_used_gb, snapshot.system.ram_total_gb
                ),
                if snapshot.system.ram_percent > 85.0 { ROSE } else { EMERALD },
                Some((snapshot.system.ram_percent / 100.0).clamp(0.0, 1.0)),
            );
            self.kpi_card(&mut cols[3], p, "BATEZ BESTEKO LATENTZIA", &avg_lat, GOLD, None);
        });

        ui.add_space(18.0);
        ui.label(
            RichText::new("Zerbitzuen eta Ataken Egoera (Denbora Errealean)")
                .size(15.0)
                .strong()
                .color(p.text_primary),
        );
        ui.add_space(8.0);

        // 3-column grid of service cards
        let chunks = snapshot.ports.chunks(3);
        for row in chunks {
            ui.columns(3, |cols| {
                for (i, port) in row.iter().enumerate() {
                    self.service_card(&mut cols[i], ctx, p, port);
                }
            });
            ui.add_space(8.0);
        }

        ui.add_space(12.0);
        ui.label(
            RichText::new("Azken Auditoretza Ekintzak")
                .size(15.0)
                .strong()
                .color(p.text_primary),
        );
        ui.add_space(6.0);

        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::same(12.0))
            .show(ui, |ui| {
                for entry in snapshot.audit.iter().take(6) {
                    ui.horizontal(|ui| {
                        ui.label(RichText::new(&entry.timestamp).monospace().size(11.5).color(p.text_muted));
                        ui.label(RichText::new(format!("[{}]", entry.admin)).strong().size(12.0).color(GOLD));
                        ui.label(RichText::new(format!("{}:", entry.category)).size(12.0).color(CRIMSON));
                        ui.label(RichText::new(&entry.message).size(12.0).color(p.text_primary));
                    });
                }
            });
    }

    fn kpi_card(
        &self,
        ui: &mut egui::Ui,
        p: Palette,
        title: &str,
        value: &str,
        accent: Color32,
        progress: Option<f32>,
    ) {
        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(12.0))
            .inner_margin(Margin::same(14.0))
            .show(ui, |ui| {
                ui.set_min_height(78.0);
                ui.label(RichText::new(title).size(10.5).strong().color(p.text_muted));
                ui.add_space(6.0);
                ui.label(RichText::new(value).size(22.0).strong().color(accent));
                if let Some(frac) = progress {
                    ui.add_space(8.0);
                    ui.add(ProgressBar::new(frac).desired_height(5.0).fill(accent));
                }
            });
    }

    fn service_card(&self, ui: &mut egui::Ui, ctx: &Context, p: Palette, port: &PortStatus) {
        let status_color = if port.online { EMERALD } else { ROSE };
        let status_label = if port.online { "ONLINE" } else { "OFFLINE" };

        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::same(12.0))
            .show(ui, |ui| {
                ui.horizontal(|ui| {
                    let (icon_rect, _) = ui.allocate_exact_size(Vec2::splat(24.0), Sense::hover());
                    draw_tech_icon(ui.painter(), port, icon_rect.center());
                    ui.add_space(4.0);
                    ui.label(RichText::new("●").color(status_color).size(12.0));
                    ui.label(RichText::new(&port.name).strong().size(13.0).color(p.text_primary));
                });

                ui.add_space(4.0);
                ui.horizontal(|ui| {
                    ui.label(
                        RichText::new(format!("{}:{}", port.host, port.port))
                            .monospace()
                            .size(11.5)
                            .color(p.text_muted),
                    );
                    ui.label(RichText::new("·").color(p.text_muted));
                    ui.label(RichText::new(&port.vlan).size(11.0).color(GOLD));
                    ui.label(RichText::new("·").color(p.text_muted));
                    ui.label(RichText::new(&port.layer).size(11.0).color(p.text_muted));
                });

                ui.add_space(8.0);
                ui.horizontal(|ui| {
                    let lat = port
                        .latency_ms
                        .map(|ms| format!("{status_label} ({ms} ms)"))
                        .unwrap_or_else(|| status_label.to_string());
                    ui.label(RichText::new(lat).size(11.5).strong().color(status_color));

                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        if let Some(ref url) = port.web_url {
                            if ui
                                .add(
                                    egui::Button::new(RichText::new("Ireki").size(11.0))
                                        .rounding(Rounding::same(6.0)),
                                )
                                .on_hover_text(url)
                                .clicked()
                            {
                                ctx.open_url(egui::OpenUrl::new_tab(url));
                            }
                        } else if port.id == "mysql_db" {
                            if ui
                                .add(
                                    egui::Button::new(RichText::new("MySQL Client").size(11.0))
                                        .rounding(Rounding::same(6.0)),
                                )
                                .on_hover_text(format!(
                                    "Ireki MySQL Client ({}:{} / jatetxea_db)",
                                    port.host, port.port
                                ))
                                .clicked()
                            {
                                let _ = crate::services::lab::launch_mysql_client(
                                    &self.state,
                                    &port.host,
                                    port.port,
                                );
                            }
                        } else if port.id == "win11_vm_rdp" {
                            let (vbox_ok, busy, vm_installed, vm_running) = self
                                .state
                                .read()
                                .map(|g| {
                                    let vm = g
                                        .vbox_vms
                                        .iter()
                                        .find(|v| v.name == "Erronka-Windows11-Pro");
                                    (
                                        g.vbox_available,
                                        g.vbox_busy,
                                        vm.map(|v| v.installed).unwrap_or(false),
                                        vm.map(|v| v.running).unwrap_or(false),
                                    )
                                })
                                .unwrap_or((false, false, false, false));

                            ui.add_enabled_ui(vbox_ok && vm_installed && !busy, |ui| {
                                if vm_running {
                                    if ui
                                        .add(
                                            egui::Button::new(
                                                RichText::new("Itzali").size(11.0).color(Color32::WHITE),
                                            )
                                            .fill(ROSE)
                                            .rounding(Rounding::same(6.0)),
                                        )
                                        .on_hover_text("Itzali Erronka-Windows11-Pro (ACPI)")
                                        .clicked()
                                    {
                                        let st = self.state.clone();
                                        self.rt.spawn(async move {
                                            let _ = vbox_vm_action(st, "Erronka-Windows11-Pro", "stop").await;
                                        });
                                    }
                                    if ui
                                        .add(
                                            egui::Button::new(RichText::new("RDP").size(11.0))
                                                .rounding(Rounding::same(6.0)),
                                        )
                                        .on_hover_text("Ireki RDP (127.0.0.1:3392)")
                                        .clicked()
                                    {
                                        #[cfg(windows)]
                                        {
                                            let rdp_addr = if port.online && port.port == 3389 {
                                                format!("{}:{}", port.host, port.port)
                                            } else {
                                                "127.0.0.1:3392".to_string()
                                            };
                                            let _ = std::process::Command::new("mstsc")
                                                .arg(format!("/v:{rdp_addr}"))
                                                .spawn();
                                        }
                                    }
                                } else {
                                    if ui
                                        .add(
                                            egui::Button::new(
                                                RichText::new("Hasi (GUI)").size(11.0).color(Color32::BLACK),
                                            )
                                            .fill(EMERALD)
                                            .rounding(Rounding::same(6.0)),
                                        )
                                        .on_hover_text("Abiarazi Erronka-Windows11-Pro leihoarekin")
                                        .clicked()
                                    {
                                        let st = self.state.clone();
                                        self.rt.spawn(async move {
                                            let _ = vbox_vm_action(st, "Erronka-Windows11-Pro", "start-gui").await;
                                        });
                                    }
                                    if ui
                                        .add(
                                            egui::Button::new(RichText::new("Headless").size(11.0))
                                                .rounding(Rounding::same(6.0)),
                                        )
                                        .on_hover_text("Abiarazi Erronka-Windows11-Pro atzeko planoan (Headless)")
                                        .clicked()
                                    {
                                        let st = self.state.clone();
                                        self.rt.spawn(async move {
                                            let _ = vbox_vm_action(st, "Erronka-Windows11-Pro", "start-headless").await;
                                        });
                                    }
                                }
                            });
                        } else if port.id == "win_rdp" {
                            if ui
                                .add(
                                    egui::Button::new(
                                        RichText::new("Control Remoto").size(11.0).color(Color32::BLACK),
                                    )
                                    .fill(EMERALD)
                                    .rounding(Rounding::same(6.0)),
                                )
                                .on_hover_text(format!(
                                    "Ireki RDP / Control Remoto ({}:{})",
                                    port.host, port.port
                                ))
                                .clicked()
                            {
                                if port.host == "127.0.0.1" {
                                    #[cfg(windows)]
                                    {
                                        let _ = std::process::Command::new("mstsc")
                                            .arg(format!("/v:{}:{}", port.host, port.port))
                                            .spawn();
                                    }
                                } else {
                                    let _ = crate::services::lab::launch_rdp_for_node(
                                        &self.state,
                                        "win_server",
                                    );
                                }
                            }
                            if ui
                                .add(
                                    egui::Button::new(RichText::new("SSH").size(11.0))
                                        .rounding(Rounding::same(6.0)),
                                )
                                .on_hover_text(if port.host == "127.0.0.1" {
                                    "Ireki SSH terminala (Administrador@127.0.0.1:2232)"
                                } else {
                                    "Ireki SSH terminala (Administrador@192.168.10.5)"
                                })
                                .clicked()
                            {
                                if port.host == "127.0.0.1" {
                                    #[cfg(windows)]
                                    {
                                        let _ = std::process::Command::new("cmd")
                                            .args([
                                                "/C",
                                                "start",
                                                "1T Jatetxea WinServer SSH",
                                                "ssh",
                                                "-o",
                                                "StrictHostKeyChecking=no",
                                                "-p",
                                                "2232",
                                                "Administrador@127.0.0.1",
                                            ])
                                            .spawn();
                                    }
                                } else {
                                    let _ = crate::services::lab::launch_ssh_for_node(
                                        &self.state,
                                        "win_server",
                                    );
                                }
                            }
                        }
                    });
                });
            });
    }

    fn draw_docker_tab(&mut self, ui: &mut egui::Ui, p: Palette) {
        let (available, busy, containers, logs_target, logs_text) = self
            .state
            .read()
            .map(|g| {
                (
                    g.docker_available,
                    g.docker_busy,
                    g.docker_containers.clone(),
                    g.docker_logs_target.clone(),
                    g.docker_logs_text.clone(),
                )
            })
            .unwrap_or((false, false, Vec::new(), None, String::new()));

        ui.horizontal(|ui| {
            let status_color = if available { EMERALD } else { ROSE };
            let status_text = if available {
                format!("● Docker aktibo ({} edukiontzi)", containers.len())
            } else {
                "● Docker Daemon ez dago eskuragarri".into()
            };
            ui.label(RichText::new(status_text).strong().color(status_color));

            ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                ui.add_enabled_ui(!busy, |ui| {
                    if ui
                        .add(
                            egui::Button::new(RichText::new("Gelditu Guztia (down)").color(Color32::WHITE))
                                .fill(ROSE)
                                .rounding(Rounding::same(8.0)),
                        )
                        .clicked()
                    {
                        let st = self.state.clone();
                        self.rt.spawn(async move {
                            let _ = docker_compose_all(st, "down").await;
                        });
                    }

                    if ui
                        .add(
                            egui::Button::new(RichText::new("Altxatu Guztia (up -d)").color(Color32::WHITE))
                                .fill(EMERALD)
                                .rounding(Rounding::same(8.0)),
                        )
                        .clicked()
                    {
                        let st = self.state.clone();
                        self.rt.spawn(async move {
                            let _ = docker_compose_all(st, "up").await;
                        });
                    }

                    if ui.button("Eguneratu").clicked() {
                        let st = self.state.clone();
                        self.rt.spawn(async move {
                            refresh_docker_status(st).await;
                        });
                    }
                });

                if busy {
                    ui.spinner();
                }
            });
        });

        ui.add_space(12.0);

        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::same(12.0))
            .show(ui, |ui| {
                if containers.is_empty() {
                    ui.label(
                        RichText::new(
                            "Ez da 1T Jatetxeko Docker edukiontzirik aurkitu (abiarazi Docker Desktop edo sakatu 'Altxatu Guztia').",
                        )
                        .color(p.text_muted),
                    );
                } else {
                    egui::ScrollArea::horizontal().show(ui, |ui| {
                    egui::Grid::new("docker_table")
                        .num_columns(6)
                        .striped(true)
                        .spacing([12.0, 10.0])
                        .show(ui, |ui| {
                            for h in ["Ostalaria", "Edukiontzia", "Irudia", "Egoera", "Atakak", "Ekintzak"] {
                                ui.label(RichText::new(h).strong().size(12.0).color(GOLD));
                            }
                            ui.end_row();

                            for c in &containers {
                                let running = c.state == "running";
                                let st_color = if running { EMERALD } else { ROSE };

                                ui.label(RichText::new(&c.host_label).size(11.0).color(GOLD));
                                ui.label(RichText::new(&c.name).strong().color(p.text_primary));
                                ui.label(RichText::new(&c.image).monospace().size(11.5).color(p.text_muted));
                                ui.label(RichText::new(&c.status).strong().size(11.5).color(st_color));
                                ui.label(
                                    RichText::new(if c.ports.is_empty() { "—" } else { &c.ports })
                                        .monospace()
                                        .size(11.0)
                                        .color(p.text_muted),
                                );

                                ui.horizontal(|ui| {
                                    ui.add_enabled_ui(!busy, |ui| {
                                        let verb = if running { "stop" } else { "start" };
                                        let label = if running { "Gelditu" } else { "Hasi" };
                                        if ui.button(label).clicked() {
                                            let st = self.state.clone();
                                            let name = c.name.clone();
                                            self.rt.spawn(async move {
                                                let _ = docker_container_action(st, &name, verb).await;
                                            });
                                        }
                                        if ui.button("Berrabiarazi").clicked() {
                                            let st = self.state.clone();
                                            let name = c.name.clone();
                                            self.rt.spawn(async move {
                                                let _ = docker_container_action(st, &name, "restart").await;
                                            });
                                        }
                                        if ui.button("Log-ak").clicked() {
                                            let st = self.state.clone();
                                            let name = c.name.clone();
                                            self.rt.spawn(async move {
                                                let _ = fetch_docker_logs(st, &name).await;
                                            });
                                        }
                                    });
                                });
                                ui.end_row();
                            }
                        });
                    });
                }
            });

        if let Some(target) = logs_target {
            ui.add_space(14.0);
            ui.horizontal(|ui| {
                ui.label(
                    RichText::new(format!("Azken 80 lerroetako log-ak — {target}"))
                        .strong()
                        .color(GOLD),
                );
                if ui.button("Freskatu log-ak").clicked() {
                    let st = self.state.clone();
                    let name = target.clone();
                    self.rt.spawn(async move {
                        let _ = fetch_docker_logs(st, &name).await;
                    });
                }
            });
            ui.add_space(6.0);
            Frame::none()
                .fill(Color32::from_rgb(14, 12, 15))
                .stroke(Stroke::new(1.0_f32, p.card_border))
                .rounding(Rounding::same(10.0))
                .inner_margin(Margin::same(12.0))
                .show(ui, |ui| {
                    ScrollArea::vertical().max_height(240.0).show(ui, |ui| {
                        ui.label(
                            RichText::new(&logs_text)
                                .monospace()
                                .size(11.5)
                                .color(Color32::from_rgb(226, 232, 240)),
                        );
                    });
                });
        }
    }

    fn draw_vbox_tab(&mut self, ui: &mut egui::Ui, p: Palette) {
        let (available, busy, vms) = self
            .state
            .read()
            .map(|g| (g.vbox_available, g.vbox_busy, g.vbox_vms.clone()))
            .unwrap_or((false, false, Vec::new()));

        ui.horizontal(|ui| {
            let color = if available { EMERALD } else { AMBER };
            let txt = if available {
                let running = vms.iter().filter(|v| v.running).count();
                format!("● VirtualBox prest ({running} / {} martxan)", vms.len())
            } else {
                "● VBoxManage ez da aurkitu ostalarian".into()
            };
            ui.label(RichText::new(txt).strong().color(color));

            ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                ui.add_enabled_ui(available && !busy, |ui| {
                    if ui
                        .add(
                            egui::Button::new(RichText::new("Itzali 3 VM (ACPI)").color(Color32::WHITE))
                                .fill(ROSE)
                                .rounding(Rounding::same(8.0)),
                        )
                        .clicked()
                    {
                        let st = self.state.clone();
                        self.rt.spawn(async move {
                            let _ = vbox_infra_group_action(st, "stop").await;
                        });
                    }
                    if ui
                        .add(
                            egui::Button::new(RichText::new("Abiarazi 3 VM (Headless)").color(Color32::WHITE))
                                .fill(EMERALD)
                                .rounding(Rounding::same(8.0)),
                        )
                        .clicked()
                    {
                        let st = self.state.clone();
                        self.rt.spawn(async move {
                            let _ = vbox_infra_group_action(st, "start-headless").await;
                        });
                    }
                    if ui.button("Eguneratu").clicked() {
                        let st = self.state.clone();
                        self.rt.spawn(async move {
                            refresh_vbox_status(st).await;
                        });
                    }
                });
                if busy {
                    ui.spinner();
                }
            });
        });

        ui.add_space(12.0);

        for vm in &vms {
            let st_col = if vm.running {
                EMERALD
            } else if vm.installed {
                AMBER
            } else {
                ROSE
            };
            let st_txt = if !vm.installed {
                "INSTALATU GABE"
            } else {
                match vm.vm_state.as_str() {
                    "running" => "MARTXAN",
                    "paused" => "PAUSATUTA (Detenida)",
                    "saved" => "GORDETA (Saved)",
                    "aborted" => "ETENDA (Aborted)",
                    _ => "GELDITUTA",
                }
            };

            Frame::none()
                .fill(p.card_bg)
                .stroke(Stroke::new(1.0_f32, p.card_border))
                .rounding(Rounding::same(10.0))
                .inner_margin(Margin::same(14.0))
                .show(ui, |ui| {
                    ui.horizontal(|ui| {
                        let icon_id = match vm.name.as_str() {
                            "Erronka-OPNsense" => "opnsense",
                            "Erronka-WinServer2025" => "win_server",
                            "Erronka-Ubuntu" => "ubuntu_dmz",
                            _ => "win11_vm",
                        };
                        let (icon_rect, _) = ui.allocate_exact_size(Vec2::splat(26.0), Sense::hover());
                        draw_node_icon(ui.painter(), icon_id, icon_rect.center(), st_col);
                        ui.add_space(6.0);
                        ui.vertical(|ui| {
                            ui.horizontal(|ui| {
                                ui.label(RichText::new("●").color(st_col).size(14.0));
                                ui.label(RichText::new(&vm.name).strong().size(14.0).color(p.text_primary));
                                ui.label(RichText::new(st_txt).strong().size(11.0).color(st_col));
                            });
                            ui.label(
                                RichText::new(format!("{} · {}", vm.os, vm.role))
                                    .size(12.0)
                                    .color(p.text_muted),
                            );
                        });

                        ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                            ui.add_enabled_ui(available && vm.installed && !busy, |ui| {
                                if vm.running {
                                    if ui.button("Itzali (ACPI)").clicked() {
                                        let st = self.state.clone();
                                        let name = vm.name.clone();
                                        self.rt.spawn(async move {
                                            let _ = vbox_vm_action(st, &name, "stop").await;
                                        });
                                    }
                                    if ui.button("Pausatu").clicked() {
                                        let st = self.state.clone();
                                        let name = vm.name.clone();
                                        self.rt.spawn(async move {
                                            let _ = vbox_vm_action(st, &name, "pause").await;
                                        });
                                    }
                                } else if vm.vm_state == "paused" {
                                    if ui.button("Itzali (Poweroff)").clicked() {
                                        let st = self.state.clone();
                                        let name = vm.name.clone();
                                        self.rt.spawn(async move {
                                            let _ = vbox_vm_action(st, &name, "poweroff").await;
                                        });
                                    }
                                    if ui
                                        .add(
                                            egui::Button::new(
                                                RichText::new("Jarraitu (Resume)").color(Color32::BLACK),
                                            )
                                            .fill(EMERALD),
                                        )
                                        .clicked()
                                    {
                                        let st = self.state.clone();
                                        let name = vm.name.clone();
                                        self.rt.spawn(async move {
                                            let _ = vbox_vm_action(st, &name, "resume").await;
                                        });
                                    }
                                } else {
                                    if ui.button("Hasi (GUI)").clicked() {
                                        let st = self.state.clone();
                                        let name = vm.name.clone();
                                        self.rt.spawn(async move {
                                            let _ = vbox_vm_action(st, &name, "start-gui").await;
                                        });
                                    }
                                    if ui.button("Hasi (Headless)").clicked() {
                                        let st = self.state.clone();
                                        let name = vm.name.clone();
                                        self.rt.spawn(async move {
                                            let _ = vbox_vm_action(st, &name, "start-headless").await;
                                        });
                                    }
                                }
                            });
                        });
                    });
                });
            ui.add_space(8.0);
        }
    }

    fn draw_ports_tab(&mut self, ui: &mut egui::Ui, ctx: &Context, p: Palette) {
        ui.horizontal(|ui| {
            ui.add(
                egui::TextEdit::singleline(&mut self.port_search)
                    .hint_text("Bilatu zerbitzua, ataka edo VLAN...")
                    .desired_width(260.0),
            );
            ui.add_space(8.0);
            for (filter, label) in [
                (PortFilter::All, "Guztiak"),
                (PortFilter::Online, "Online"),
                (PortFilter::Offline, "Offline"),
                (PortFilter::Docker, "Docker"),
                (PortFilter::VirtualBox, "VirtualBox"),
            ] {
                let selected = self.port_filter == filter;
                if ui
                    .selectable_label(selected, RichText::new(label).size(12.5))
                    .clicked()
                {
                    self.port_filter = filter;
                }
            }
        });

        ui.add_space(12.0);

        let ports = self
            .state
            .read()
            .map(|g| g.ports.clone())
            .unwrap_or_default();
        let query = self.port_search.to_lowercase();

        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::same(12.0))
            .show(ui, |ui| {
                egui::Grid::new("ports_table")
                    .num_columns(6)
                    .striped(true)
                    .spacing([18.0, 10.0])
                    .show(ui, |ui| {
                        for h in ["Zerbitzua", "Helbidea", "Geruza", "VLAN", "Egoera", "Ekintza"] {
                            ui.label(RichText::new(h).strong().size(12.0).color(GOLD));
                        }
                        ui.end_row();

                        for port in ports {
                            let filter_ok = match self.port_filter {
                                PortFilter::All => true,
                                PortFilter::Online => port.online,
                                PortFilter::Offline => !port.online,
                                PortFilter::Docker => port.layer == "Docker",
                                PortFilter::VirtualBox => port.layer == "VirtualBox",
                            };
                            let search_ok = query.is_empty()
                                || port.name.to_lowercase().contains(&query)
                                || port.port.to_string().contains(&query)
                                || port.vlan.to_lowercase().contains(&query);

                            if !filter_ok || !search_ok {
                                continue;
                            }

                            let color = if port.online { EMERALD } else { ROSE };
                            let status = if port.online {
                                format!("ONLINE ({} ms)", port.latency_ms.unwrap_or(0))
                            } else {
                                "OFFLINE".into()
                            };

                            ui.label(RichText::new(&port.name).strong().color(p.text_primary));
                            ui.label(RichText::new(format!("{}:{}", port.host, port.port)).monospace());
                            ui.label(&port.layer);
                            ui.label(RichText::new(&port.vlan).color(GOLD));
                            ui.label(RichText::new(status).strong().color(color));
                            if let Some(ref url) = port.web_url {
                                if ui.button("Ireki").clicked() {
                                    ctx.open_url(egui::OpenUrl::new_tab(url));
                                }
                            } else {
                                ui.label(RichText::new("—").color(p.text_muted));
                            }
                            ui.end_row();
                        }
                    });
            });
    }

    fn draw_audit_tab(&mut self, ui: &mut egui::Ui, p: Palette) {
        ui.horizontal(|ui| {
            ui.add(
                egui::TextEdit::singleline(&mut self.audit_note)
                    .hint_text("Gehitu auditoretza-ohar bat (adib. 'Suebakiko arauak egiaztatuta')...")
                    .desired_width(420.0),
            );
            if ui.button("Erregistratu").clicked() && !self.audit_note.trim().is_empty() {
                let note = self.audit_note.trim().to_string();
                if let Ok(mut guard) = self.state.write() {
                    guard.push_audit("Oharra", note);
                }
                self.audit_note.clear();
            }
        });

        ui.add_space(12.0);

        let entries = self
            .state
            .read()
            .map(|g| g.audit.clone())
            .unwrap_or_default();

        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::same(12.0))
            .show(ui, |ui| {
                egui::Grid::new("audit_table")
                    .num_columns(4)
                    .striped(true)
                    .spacing([16.0, 8.0])
                    .show(ui, |ui| {
                        for h in ["Ordua", "Administratzailea", "Kategoria", "Mezua"] {
                            ui.label(RichText::new(h).strong().color(GOLD));
                        }
                        ui.end_row();

                        for e in entries {
                            ui.label(RichText::new(e.timestamp).monospace().color(p.text_muted));
                            ui.label(RichText::new(e.admin).strong().color(p.text_primary));
                            ui.label(RichText::new(e.category).color(CRIMSON));
                            ui.label(e.message);
                            ui.end_row();
                        }
                    });
            });
    }

    fn draw_web_server_tab(&self, ui: &mut egui::Ui, ctx: &Context, p: Palette) {
        let (web_state, has_wwwroot) = self
            .state
            .read()
            .map(|g| (g.web_server.clone(), g.wwwroot_found))
            .unwrap_or((WebServerState::Starting, false));

        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(12.0))
            .inner_margin(Margin::same(18.0))
            .show(ui, |ui| {
                ui.label(
                    RichText::new("Axum HTTP Zerbitzari Hibridoa")
                        .size(16.0)
                        .strong()
                        .color(p.text_primary),
                );
                ui.add_space(6.0);

                match web_state {
                    WebServerState::Running(port) => {
                        ui.label(
                            RichText::new(format!("Egoera: ONLINE (http://localhost:{port}/)"))
                                .strong()
                                .color(EMERALD),
                        );
                        ui.label(format!(
                            "Web interfazea (wwwroot): {}",
                            if has_wwwroot {
                                "Egungo admin_IT_zentrala/wwwroot kargatuta"
                            } else {
                                "Barneko HTML panel arina aktibo"
                            }
                        ));
                    }
                    WebServerState::PortOccupied(port) => {
                        ui.label(
                            RichText::new(format!(
                                "Egoera: {port} ataka kanpoko zerbitzari batek (.NET) hartuta dauka"
                            ))
                            .strong()
                            .color(AMBER),
                        );
                        ui.label("Biak batera exekuta daitezke arazorik gabe: .NET zerbitzaria nabigatzailean eta Rust egui mahaigainean.");
                    }
                    WebServerState::Starting => {
                        ui.label(RichText::new("Egoera: Abiarazten...").color(GOLD));
                    }
                    WebServerState::Error(err) => {
                        ui.label(RichText::new(format!("Errorea: {err}")).color(ROSE));
                    }
                }

                ui.add_space(12.0);
                ui.horizontal(|ui| {
                    if ui.button("Ireki Rust Web (:5001)").clicked() {
                        ctx.open_url(egui::OpenUrl::new_tab("http://localhost:5001"));
                    }
                    if ui
                        .add(
                            egui::Button::new(
                                RichText::new("Abiarazi eta Ireki .NET (:5000)").color(Color32::WHITE),
                            )
                            .fill(BURGUNDY)
                            .rounding(Rounding::same(8.0)),
                        )
                        .clicked()
                    {
                        let st = self.state.clone();
                        let ctx_clone = ctx.clone();
                        self.rt.spawn(async move {
                            launch_dotnet_server_and_open(&st, &ctx_clone).await;
                        });
                    }
                });

                ui.add_space(16.0);
                ui.label(RichText::new("1. Faseko REST API Endpointak:").strong().color(GOLD));
                ui.add_space(6.0);
                for ep in [
                    "GET /health",
                    "GET /api/admins",
                    "GET /api/audit",
                    "GET /api/system/resources",
                    "GET /api/health/ports",
                ] {
                    ui.label(RichText::new(format!("  •  {ep}")).monospace());
                }
            });
    }
}

impl eframe::App for AdminZentralaApp {
    fn update(&mut self, ctx: &Context, _frame: &mut eframe::Frame) {
        // Topologia pantailan 60 FPS animazio leuna; besteetan 500ms-ro CPU aurrezteko
        if self.active_tab == NavTab::Topology {
            ctx.request_repaint();
        } else {
            ctx.request_repaint_after(Duration::from_millis(500));
        }

        let p = Palette::for_mode(self.dark_mode);
        self.draw_sidebar(ctx, p);
        self.draw_topbar(ctx, p);

        egui::CentralPanel::default()
            .frame(Frame::none().fill(p.bg).inner_margin(Margin::same(20.0)))
            .show(ctx, |ui| {
                ScrollArea::vertical().show(ui, |ui| match self.active_tab {
                    NavTab::Dashboard => self.draw_dashboard(ui, ctx, p),
                    NavTab::Topology => draw_lab_topology_tab(
                        ui,
                        ctx,
                        p,
                        &self.state,
                        &self.rt,
                        &mut self.topology_view,
                    ),
                    NavTab::Docker => self.draw_docker_tab(ui, p),
                    NavTab::VirtualBox => self.draw_vbox_tab(ui, p),
                    NavTab::Ports => self.draw_ports_tab(ui, ctx, p),
                    NavTab::Audit => self.draw_audit_tab(ui, p),
                    NavTab::WebServer => self.draw_web_server_tab(ui, ctx, p),
                });
            });
    }
}

fn draw_tech_icon(painter: &egui::Painter, port: &PortStatus, c: egui::Pos2) {
    match port.id.as_str() {
        "opnsense_gui" => {
            draw_node_icon(painter, "opnsense", c, Color32::from_rgb(217, 79, 0));
        }
        "win_rdp" => {
            draw_node_icon(painter, "win_server", c, Color32::from_rgb(0, 120, 212));
        }
        "win11_vm_rdp" => {
            draw_node_icon(painter, "win11_vm", c, Color32::from_rgb(56, 189, 248));
        }
        "admin_it" => {
            let is_rust = port.layer.contains("Rust") || port.port == 5001;
            let (bg, txt) = if is_rust {
                (Color32::from_rgb(222, 165, 132), "RS")
            } else {
                (Color32::from_rgb(81, 43, 212), ".N")
            };
            painter.circle_filled(c, 10.0, bg);
            painter.text(
                c,
                egui::Align2::CENTER_CENTER,
                txt,
                FontId::proportional(9.5),
                if is_rust { Color32::BLACK } else { Color32::WHITE },
            );
        }
        "rest_api" => {
            painter.rect_filled(
                egui::Rect::from_center_size(c, Vec2::splat(20.0)),
                Rounding::same(5.0),
                Color32::from_rgb(81, 43, 212),
            );
            painter.text(
                c,
                egui::Align2::CENTER_CENTER,
                "C#",
                FontId::proportional(10.0),
                Color32::WHITE,
            );
        }
        "mysql_db" => {
            let blue = Color32::from_rgb(0, 117, 143);
            painter.rect_filled(
                egui::Rect::from_center_size(c, Vec2::new(20.0, 16.0)),
                Rounding::same(4.0),
                blue,
            );
            painter.text(
                c,
                egui::Align2::CENTER_CENTER,
                "SQL",
                FontId::proportional(8.5),
                Color32::from_rgb(242, 145, 17),
            );
        }
        "web_php" => {
            painter.rect_filled(
                egui::Rect::from_center_size(c, Vec2::new(22.0, 14.0)),
                Rounding::same(7.0),
                Color32::from_rgb(119, 123, 180),
            );
            painter.text(
                c,
                egui::Align2::CENTER_CENTER,
                "php",
                FontId::proportional(8.5),
                Color32::WHITE,
            );
        }
        "txat_java" => {
            painter.circle_filled(c, 10.0, Color32::from_rgb(234, 45, 46));
            painter.text(
                c,
                egui::Align2::CENTER_CENTER,
                "Jv",
                FontId::proportional(10.0),
                Color32::WHITE,
            );
        }
        "kds_tv" => {
            painter.rect_filled(
                egui::Rect::from_center_size(c, Vec2::new(20.0, 15.0)),
                Rounding::same(4.0),
                Color32::from_rgb(61, 220, 132),
            );
            painter.text(
                c,
                egui::Align2::CENTER_CENTER,
                "TV",
                FontId::proportional(9.0),
                Color32::BLACK,
            );
        }
        "odoo_erp" => {
            painter.circle_filled(c, 10.0, Color32::from_rgb(113, 75, 103));
            painter.circle_stroke(c, 5.0, Stroke::new(2.0_f32, Color32::WHITE));
        }
        "phpmyadmin" => {
            painter.rect_filled(
                egui::Rect::from_center_size(c, Vec2::splat(20.0)),
                Rounding::same(5.0),
                Color32::from_rgb(108, 120, 175),
            );
            painter.text(
                c,
                egui::Align2::CENTER_CENTER,
                "pMA",
                FontId::proportional(8.0),
                Color32::from_rgb(248, 156, 14),
            );
        }
        "adminer" => {
            painter.circle_filled(c, 10.0, Color32::from_rgb(51, 103, 145));
            painter.text(
                c,
                egui::Align2::CENTER_CENTER,
                "PG",
                FontId::proportional(9.5),
                Color32::WHITE,
            );
        }
        _ => {
            painter.circle_filled(c, 8.0, GOLD);
        }
    }
}

async fn launch_dotnet_server_and_open(state: &SharedState, ctx: &Context) {
    let already_up = tokio::time::timeout(
        Duration::from_millis(350),
        tokio::net::TcpStream::connect("127.0.0.1:5000"),
    )
    .await
    .map(|r| r.is_ok())
    .unwrap_or(false);

    if !already_up {
        if let Ok(mut g) = state.write() {
            g.push_audit("Web", ".NET IT Kontrol Zentrala (:5000) abiarazten...");
        }
        let server_dir = std::path::PathBuf::from(
            r"C:\Dev\GoierriEskola\1T_jatetxea_erronka\01_aplikazioak\admin\admin_IT_zentrala\server\Jatetxea.AdminZentrala",
        );
        let dll = server_dir.join(r"bin\Debug\net11.0\Jatetxea.AdminZentrala.dll");
        let mut cmd = tokio::process::Command::new("dotnet");
        #[cfg(windows)]
        {
            cmd.creation_flags(0x08000000);
        }
        if dll.exists() {
            cmd.arg(dll).current_dir(&server_dir);
        } else {
            cmd.args(["run", "--no-build"]).current_dir(&server_dir);
        }
        let _ = cmd.spawn();

        for _ in 0..16 {
            tokio::time::sleep(Duration::from_millis(250)).await;
            if tokio::time::timeout(
                Duration::from_millis(200),
                tokio::net::TcpStream::connect("127.0.0.1:5000"),
            )
            .await
            .map(|r| r.is_ok())
            .unwrap_or(false)
            {
                break;
            }
        }
    }

    ctx.open_url(egui::OpenUrl::new_tab("http://localhost:5000"));
}
