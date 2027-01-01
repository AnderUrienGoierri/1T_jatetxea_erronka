use crate::services::api_logs::{export_logs_to_pdf, refresh_api_monitor};
use crate::services::docker::{
    docker_compose_all, docker_container_action, fetch_docker_logs, refresh_docker_status,
};
use crate::services::health::refresh_all_ports;
use crate::services::setup::{
    find_project_root, import_all_missing_vms, import_single_vm, install_all_missing_tools,
    install_tool_via_winget, prepare_project_environment, run_setup_scan,
};
use crate::services::vbox::{
    refresh_vbox_status, vbox_infra_group_action, vbox_set_win11_network_mode, vbox_vm_action,
};
use crate::state::{PortStatus, ServiceGroup, SharedState, WebServerState};
use crate::ui::theme::{self, Palette, AMBER, BURGUNDY, CRIMSON, EMERALD, GOLD, ROSE};
use crate::ui::topology::{
    draw_lab_topology_tab, draw_node_icon, draw_virtual_lab_topology_tab, TopologyViewState,
};
use egui::{
    Align, Color32, Context, FontId, Frame, Layout, Margin, ProgressBar, RichText, Rounding,
    ScrollArea, Sense, Stroke, Vec2,
};
use std::time::Duration;
use tokio::runtime::Handle;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
enum NavTab {
    Dashboard,
    Setup,
    Topology,
    VirtualTopology,
    Docker,
    VirtualBox,
    Ports,
    ApiLogs,
    Audit,
    WebServer,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
enum ApiLogFilter {
    All,
    Ok2xx,
    Errors,
    Writes,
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
    sidebar_visible: bool,
    active_tab: NavTab,
    port_filter: PortFilter,
    port_search: String,
    api_log_filter: ApiLogFilter,
    api_log_search: String,
    api_log_date_from: String,
    api_log_time_from: String,
    api_log_date_to: String,
    api_log_time_to: String,
    api_pdf_status: Option<(bool, String)>,
    audit_note: String,
    topology_view: TopologyViewState,
    virtual_topology_view: TopologyViewState,
    physical_services_open: bool,
    virtual_services_open: bool,
}

impl AdminZentralaApp {
    pub fn new(cc: &eframe::CreationContext<'_>, state: SharedState, rt: Handle) -> Self {
        let dark_mode = true;
        theme::apply_theme(&cc.egui_ctx, dark_mode);

        Self {
            state,
            rt,
            dark_mode,
            sidebar_visible: true,
            active_tab: NavTab::Dashboard,
            port_filter: PortFilter::All,
            port_search: String::new(),
            api_log_filter: ApiLogFilter::All,
            api_log_search: String::new(),
            api_log_date_from: chrono::Local::now().format("%Y-%m-%d").to_string(),
            api_log_time_from: "00:00".into(),
            api_log_date_to: chrono::Local::now().format("%Y-%m-%d").to_string(),
            api_log_time_to: "23:59".into(),
            api_pdf_status: None,
            audit_note: String::new(),
            topology_view: TopologyViewState::default(),
            virtual_topology_view: TopologyViewState {
                selected_node_id: "v_opnsense".into(),
                custom_ping_host: "127.0.0.1".into(),
                ..TopologyViewState::default()
            },
            physical_services_open: false,
            virtual_services_open: false,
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
        if !self.sidebar_visible {
            return;
        }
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
                // Brand Header + Hide sidebar button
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
                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        if ui
                            .add(
                                egui::Button::new(RichText::new("«").size(14.0).color(p.text_muted))
                                    .fill(Color32::TRANSPARENT)
                                    .rounding(Rounding::same(6.0)),
                            )
                            .on_hover_text("Ezkutatu nabigazio zutabea")
                            .clicked()
                        {
                            self.sidebar_visible = false;
                        }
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
                let setup_alert = self
                    .state
                    .read()
                    .map(|g| g.setup.scanned && g.setup.needs_attention)
                    .unwrap_or(false);
                let setup_label = if setup_alert {
                    "Instalazioa & Azterketa (!)"
                } else {
                    "Instalazioa & Azterketa"
                };
                self.nav_button(ui, p, NavTab::Setup, setup_label);
                self.nav_button(ui, p, NavTab::Topology, "Laborategi Fisikoa & Cisco");
                self.nav_button(ui, p, NavTab::VirtualTopology, "Laborategi Birtuala (VM)");
                self.nav_button(ui, p, NavTab::Docker, "Docker Edukiontziak");
                self.nav_button(ui, p, NavTab::VirtualBox, "VirtualBox Makinak (4)");
                self.nav_button(ui, p, NavTab::Ports, "Atakak eta Osasuna");
                self.nav_button(ui, p, NavTab::ApiLogs, "API Log-ak");
                self.nav_button(ui, p, NavTab::Audit, "Auditoretza Log-a");
                self.nav_button(ui, p, NavTab::WebServer, "Web Zerbitzaria (:5001)");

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
                    let toggle_label = if self.sidebar_visible { "«" } else { "☰ Menua" };
                    let toggle_tip = if self.sidebar_visible {
                        "Ezkutatu nabigazio zutabea"
                    } else {
                        "Erakutsi nabigazio zutabea"
                    };
                    if ui
                        .add(
                            egui::Button::new(
                                RichText::new(toggle_label)
                                    .size(13.0)
                                    .strong()
                                    .color(p.text_primary),
                            )
                            .fill(p.pill_bg)
                            .stroke(Stroke::new(1.0_f32, p.card_border))
                            .rounding(Rounding::same(8.0)),
                        )
                        .on_hover_text(toggle_tip)
                        .clicked()
                    {
                        self.sidebar_visible = !self.sidebar_visible;
                    }
                    ui.add_space(8.0);

                    let title = match self.active_tab {
                        NavTab::Dashboard => "Aginte-panela",
                        NavTab::Setup => "Hasierako Azterketa eta Instalazio Morroia",
                        NavTab::Topology => "Laborategi Fisikoa & Cisco Topologia Interaktiboa",
                        NavTab::VirtualTopology => "Laborategi Birtuala & VirtualBox Topologia Interaktiboa",
                        NavTab::Docker => "Docker Edukiontziak eta Compose",
                        NavTab::VirtualBox => "VirtualBox Makina Birtualak",
                        NavTab::Ports => "TCP Ataken Osasun Matrizea",
                        NavTab::ApiLogs => "REST API Egoera eta Denbora Errealeko Log-ak",
                        NavTab::Audit => "Auditoretza Erregistroa",
                        NavTab::WebServer => "Barneko HTTP Zerbitzaria (:5001)",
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

                        ui.add_space(6.0);

                        // Web Publikoa (Tailscale Funnel) Publiko / Pribatu botoia
                        let (funnel_on, funnel_checked, funnel_busy, funnel_url, funnel_msg) = self
                            .state
                            .read()
                            .map(|g| {
                                (
                                    g.public_funnel.enabled,
                                    g.public_funnel.checked,
                                    g.public_funnel.busy,
                                    g.public_funnel.url.clone(),
                                    g.public_funnel.last_message.clone(),
                                )
                            })
                            .unwrap_or_default();

                        let (fn_label, fn_color) = if funnel_busy {
                            ("● Web: Aldatzen...".to_string(), GOLD)
                        } else if !funnel_checked {
                            ("● Web: Egiaztatzen...".to_string(), p.text_muted)
                        } else if funnel_on {
                            ("● Web: PUBLIKOA (Itzali)".to_string(), EMERALD)
                        } else {
                            ("● Web: PRIBATUA (Piztu)".to_string(), AMBER)
                        };

                        let fn_tip = if funnel_on {
                            format!(
                                "Webgunea publikoan dago: {funnel_url}\nSakatu PRIBATUAN jartzeko (Tailscale Funnel OFF)\nEgoera: {funnel_msg}"
                            )
                        } else {
                            format!(
                                "Webgunea pribatuan dago (barne-sarea / Tailscale soilik).\nSakatu PUBLIKOAN jartzeko: {funnel_url}\nEgoera: {funnel_msg}"
                            )
                        };

                        if ui
                            .add_enabled(
                                !funnel_busy,
                                egui::Button::new(RichText::new(fn_label).color(fn_color).size(11.5).strong())
                                    .fill(p.pill_bg)
                                    .stroke(Stroke::new(1.1_f32, fn_color))
                                    .rounding(Rounding::same(16.0)),
                            )
                            .on_hover_text(fn_tip)
                            .clicked()
                        {
                            let st = self.state.clone();
                            let target_enable = !funnel_on;
                            self.rt.spawn(async move {
                                crate::services::funnel::set_public_funnel(st, target_enable).await;
                            });
                        }

                        ui.add_space(6.0);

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

        let shared_ports: Vec<&PortStatus> = snapshot
            .ports
            .iter()
            .filter(|pt| pt.group == ServiceGroup::Shared)
            .collect();
        let physical_ports: Vec<&PortStatus> = snapshot
            .ports
            .iter()
            .filter(|pt| pt.group == ServiceGroup::Physical)
            .collect();
        let virtual_ports: Vec<&PortStatus> = snapshot
            .ports
            .iter()
            .filter(|pt| pt.group == ServiceGroup::Virtual)
            .collect();

        // Partekatutako zerbitzuak (Admin IT Zentrala + Windows 11 Pro VM)
        if !shared_ports.is_empty() {
            ui.horizontal(|ui| {
                ui.label(
                    RichText::new("Partekatuak (Sistema Fisikoa + Sistema Birtuala)")
                        .size(12.5)
                        .strong()
                        .color(GOLD),
                );
            });
            ui.add_space(4.0);
            ui.columns(2, |cols| {
                for (i, port) in shared_ports.iter().take(2).enumerate() {
                    self.service_card(&mut cols[i], ctx, p, port);
                }
            });
            ui.add_space(12.0);
        }

        // 1. Blokea: Sistema Fisikoa (Goierri Eskola) — hasieran ezkutatuta (dropdown)
        let phys_on = physical_ports.iter().filter(|pt| pt.online).count();
        let phys_tot = physical_ports.len();
        Frame::none()
            .fill(Color32::from_rgba_unmultiplied(245, 158, 11, 10))
            .stroke(Stroke::new(1.0_f32, Color32::from_rgba_unmultiplied(245, 158, 11, 75)))
            .rounding(Rounding::same(12.0))
            .inner_margin(Margin::same(12.0))
            .show(ui, |ui| {
                let arrow = if self.physical_services_open { "▼" } else { "▶" };
                let header_resp = ui.horizontal(|ui| {
                    ui.label(
                        RichText::new(format!("{arrow}  Sistema Fisikoa — Goierri Eskola"))
                            .size(13.5)
                            .strong()
                            .color(AMBER),
                    );
                    ui.label(
                        RichText::new(format!("({phys_on} / {phys_tot} online)"))
                            .size(12.0)
                            .strong()
                            .color(if phys_on > 0 { EMERALD } else { p.text_muted }),
                    );
                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        ui.label(
                            RichText::new(if self.physical_services_open {
                                "Itxi"
                            } else {
                                "Ireki"
                            })
                            .size(11.0)
                            .color(p.text_muted),
                        );
                    });
                });
                let click_resp = ui.interact(
                    header_resp.response.rect,
                    ui.id().with("toggle_physical_services"),
                    Sense::click(),
                );
                if click_resp.hovered() {
                    ui.ctx().set_cursor_icon(egui::CursorIcon::PointingHand);
                }
                if click_resp.clicked() {
                    self.physical_services_open = !self.physical_services_open;
                }
                if self.physical_services_open {
                    ui.add_space(8.0);
                    for row in physical_ports.chunks(3) {
                        ui.columns(3, |cols| {
                            for (i, port) in row.iter().enumerate() {
                                self.service_card(&mut cols[i], ctx, p, port);
                            }
                        });
                        ui.add_space(8.0);
                    }
                }
            });

        ui.add_space(12.0);

        // 2. Blokea: Sistema Birtuala (VirtualBox / Lokala) — hasieran ezkutatuta (dropdown)
        let virt_on = virtual_ports.iter().filter(|pt| pt.online).count();
        let virt_tot = virtual_ports.len();
        Frame::none()
            .fill(Color32::from_rgba_unmultiplied(56, 189, 248, 10))
            .stroke(Stroke::new(1.0_f32, Color32::from_rgba_unmultiplied(56, 189, 248, 75)))
            .rounding(Rounding::same(12.0))
            .inner_margin(Margin::same(12.0))
            .show(ui, |ui| {
                let arrow = if self.virtual_services_open { "▼" } else { "▶" };
                let header_resp = ui.horizontal(|ui| {
                    ui.label(
                        RichText::new(format!("{arrow}  Sistema Birtuala — VirtualBox / Lokala"))
                            .size(13.5)
                            .strong()
                            .color(Color32::from_rgb(56, 189, 248)),
                    );
                    ui.label(
                        RichText::new(format!("({virt_on} / {virt_tot} online)"))
                            .size(12.0)
                            .strong()
                            .color(if virt_on > 0 { EMERALD } else { p.text_muted }),
                    );
                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        ui.label(
                            RichText::new(if self.virtual_services_open {
                                "Itxi"
                            } else {
                                "Ireki"
                            })
                            .size(11.0)
                            .color(p.text_muted),
                        );
                    });
                });
                let click_resp = ui.interact(
                    header_resp.response.rect,
                    ui.id().with("toggle_virtual_services"),
                    Sense::click(),
                );
                if click_resp.hovered() {
                    ui.ctx().set_cursor_icon(egui::CursorIcon::PointingHand);
                }
                if click_resp.clicked() {
                    self.virtual_services_open = !self.virtual_services_open;
                }
                if self.virtual_services_open {
                    ui.add_space(8.0);
                    for row in virtual_ports.chunks(3) {
                        ui.columns(3, |cols| {
                            for (i, port) in row.iter().enumerate() {
                                self.service_card(&mut cols[i], ctx, p, port);
                            }
                        });
                        ui.add_space(8.0);
                    }
                }
            });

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
                        } else if matches!(port.id.as_str(), "mysql_db" | "phys_mysql_db" | "virt_mysql_db") {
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
                        } else if matches!(port.id.as_str(), "win_rdp" | "phys_win_rdp" | "virt_win_rdp") {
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
                                    "Ireki SSH terminala (ander@127.0.0.1:2232)"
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
                                                "ander@127.0.0.1",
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

        let phys_containers: Vec<&_> = containers
            .iter()
            .filter(|c| c.host_label.contains("Eskola"))
            .collect();
        let virt_containers: Vec<&_> = containers
            .iter()
            .filter(|c| !c.host_label.contains("Eskola"))
            .collect();

        // 1. Blokea: Docker — Sistema Fisikoa (Eskola Ubuntu 192.168.20.5)
        let phys_run = phys_containers.iter().filter(|c| c.state == "running").count();
        Frame::none()
            .fill(Color32::from_rgba_unmultiplied(245, 158, 11, 10))
            .stroke(Stroke::new(1.0_f32, Color32::from_rgba_unmultiplied(245, 158, 11, 75)))
            .rounding(Rounding::same(12.0))
            .inner_margin(Margin::same(12.0))
            .show(ui, |ui| {
                ui.horizontal(|ui| {
                    ui.label(
                        RichText::new("Docker — Sistema Fisikoa (Eskola Ubuntu · 192.168.20.5)")
                            .size(13.5)
                            .strong()
                            .color(AMBER),
                    );
                    ui.label(
                        RichText::new(format!("({phys_run} / {} martxan)", phys_containers.len()))
                            .size(12.0)
                            .strong()
                            .color(if phys_run > 0 { EMERALD } else { p.text_muted }),
                    );
                });
                ui.add_space(8.0);
                if phys_containers.is_empty() {
                    ui.label(
                        RichText::new("Ez da eskolako Docker edukiontzirik detektatu (192.168.20.5 ez dago eskuragarri SSH/plink bidez).")
                            .color(p.text_muted),
                    );
                } else {
                    self.render_docker_table(ui, p, "docker_table_phys", &phys_containers, busy);
                }
            });

        ui.add_space(12.0);

        // 2. Blokea: Docker — Sistema Birtuala (Erronka-Ubuntu VM / Lokala)
        let virt_run = virt_containers.iter().filter(|c| c.state == "running").count();
        Frame::none()
            .fill(Color32::from_rgba_unmultiplied(56, 189, 248, 10))
            .stroke(Stroke::new(1.0_f32, Color32::from_rgba_unmultiplied(56, 189, 248, 75)))
            .rounding(Rounding::same(12.0))
            .inner_margin(Margin::same(12.0))
            .show(ui, |ui| {
                ui.horizontal(|ui| {
                    ui.label(
                        RichText::new("Docker — Sistema Birtuala (Erronka-Ubuntu VM · 127.0.0.1:2230 / Lokala)")
                            .size(13.5)
                            .strong()
                            .color(Color32::from_rgb(56, 189, 248)),
                    );
                    ui.label(
                        RichText::new(format!("({virt_run} / {} martxan)", virt_containers.len()))
                            .size(12.0)
                            .strong()
                            .color(if virt_run > 0 { EMERALD } else { p.text_muted }),
                    );
                });
                ui.add_space(8.0);
                if virt_containers.is_empty() {
                    ui.label(
                        RichText::new("Ez da sistema birtualeko edo lokaleko Docker edukiontzirik aurkitu (abiarazi Erronka-Ubuntu VM edo Docker Desktop).")
                            .color(p.text_muted),
                    );
                } else {
                    self.render_docker_table(ui, p, "docker_table_virt", &virt_containers, busy);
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
                        let _ = fetch_docker_logs(st, &name, None).await;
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

    fn render_docker_table(
        &self,
        ui: &mut egui::Ui,
        p: Palette,
        grid_id: &str,
        containers: &[&crate::state::DockerContainerInfo],
        busy: bool,
    ) {
        egui::ScrollArea::horizontal().show(ui, |ui| {
            egui::Grid::new(grid_id)
                .num_columns(6)
                .striped(true)
                .spacing([12.0, 10.0])
                .show(ui, |ui| {
                    for h in ["Ostalaria", "Edukiontzia", "Irudia", "Egoera", "Atakak", "Ekintzak"] {
                        ui.label(RichText::new(h).strong().size(12.0).color(GOLD));
                    }
                    ui.end_row();

                    for c in containers {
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
                                    let ssh_t = c.ssh_target.clone();
                                    self.rt.spawn(async move {
                                        let _ = docker_container_action(st, &name, ssh_t, verb).await;
                                    });
                                }
                                if ui.button("Berrabiarazi").clicked() {
                                    let st = self.state.clone();
                                    let name = c.name.clone();
                                    let ssh_t = c.ssh_target.clone();
                                    self.rt.spawn(async move {
                                        let _ = docker_container_action(st, &name, ssh_t, "restart").await;
                                    });
                                }
                                if ui.button("Log-ak").clicked() {
                                    let st = self.state.clone();
                                    let name = c.name.clone();
                                    let ssh_t = c.ssh_target.clone();
                                    self.rt.spawn(async move {
                                        let _ = fetch_docker_logs(st, &name, ssh_t).await;
                                    });
                                }
                            });
                        });
                        ui.end_row();
                    }
                });
        });
    }

    fn draw_vbox_tab(&mut self, ui: &mut egui::Ui, p: Palette) {
        let (available, busy, vms, via_tailscale, has_local_lab_ip) = self
            .state
            .read()
            .map(|g| {
                (
                    g.vbox_available,
                    g.vbox_busy,
                    g.vbox_vms.clone(),
                    g.via_tailscale,
                    !g.local_lab_ips.is_empty(),
                )
            })
            .unwrap_or((false, false, Vec::new(), false, false));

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

                    // Erronka-Windows11-Pro sare-aldagailua (Sare Fisikoa NAT/Tailscale <-> Sare Birtuala intlan)
                    if vm.name == "Erronka-Windows11-Pro" && vm.installed {
                        ui.add_space(10.0);
                        let is_phys = vm.nic1_connected && !vm.nic2_connected;
                        let is_virt = vm.nic2_connected && !vm.nic1_connected;
                        let (mode_txt, mode_col) = if is_phys {
                            if has_local_lab_ip && !via_tailscale {
                                (
                                    "SARE FISIKOA AKTIBO (Ethernet kablea -> Eskolako mahaia)",
                                    Color32::from_rgb(56, 189, 248),
                                )
                            } else if via_tailscale {
                                (
                                    "SARE FISIKOA AKTIBO (Tailscale bidez -> Urrunetik)",
                                    Color32::from_rgb(56, 189, 248),
                                )
                            } else {
                                (
                                    "SARE FISIKOA AKTIBO (NAT -> Eskolako Rack)",
                                    Color32::from_rgb(56, 189, 248),
                                )
                            }
                        } else if is_virt {
                            ("SARE BIRTUALA AKTIBO (intlan -> WinServer2025 / OPNsense VM)", EMERALD)
                        } else if vm.nic1_connected && vm.nic2_connected {
                            ("BI TXARTELAK AKTIBO (NAT + intlan)", AMBER)
                        } else {
                            ("SARE-KABLEAK DESKONEKTATUTA", ROSE)
                        };

                        Frame::none()
                            .fill(p.bg)
                            .stroke(Stroke::new(1.0_f32, p.card_border))
                            .rounding(Rounding::same(8.0))
                            .inner_margin(Margin::symmetric(10.0, 8.0))
                            .show(ui, |ui| {
                                ui.horizontal(|ui| {
                                    ui.label(RichText::new("Sare-modua:").strong().size(12.0).color(p.text_primary));
                                    ui.label(RichText::new(format!("● {mode_txt}")).strong().size(11.5).color(mode_col));

                                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                                        ui.add_enabled_ui(available && !busy, |ui| {
                                            let virt_btn = egui::Button::new(
                                                RichText::new("Sare Birtuala (intlan)")
                                                    .size(11.5)
                                                    .strong()
                                                    .color(if is_virt { Color32::BLACK } else { p.text_primary }),
                                            )
                                            .fill(if is_virt { EMERALD } else { p.card_bg })
                                            .stroke(Stroke::new(1.0, if is_virt { EMERALD } else { p.card_border }))
                                            .rounding(Rounding::same(6.0));
                                            if ui
                                                .add(virt_btn)
                                                .on_hover_text("Konektatu intlan txartelera (Erronka-WinServer2025 + Erronka-OPNsense) eta deskonektatu NAT")
                                                .clicked()
                                            {
                                                let st = self.state.clone();
                                                self.rt.spawn(async move {
                                                    let _ = vbox_set_win11_network_mode(st, "virtual").await;
                                                });
                                            }

                                            let phys_btn = egui::Button::new(
                                                RichText::new("Sare Fisikoa (NAT / Rack)")
                                                    .size(11.5)
                                                    .strong()
                                                    .color(if is_phys { Color32::BLACK } else { p.text_primary }),
                                            )
                                            .fill(if is_phys { Color32::from_rgb(56, 189, 248) } else { p.card_bg })
                                            .stroke(Stroke::new(1.0, if is_phys { Color32::from_rgb(56, 189, 248) } else { p.card_border }))
                                            .rounding(Rounding::same(6.0));
                                            if ui
                                                .add(phys_btn)
                                                .on_hover_text("Konektatu NAT txartelera (Etxetik Tailscale bidez Eskolako Rack fisikora sartzeko) eta deskonektatu intlan")
                                                .clicked()
                                            {
                                                let st = self.state.clone();
                                                self.rt.spawn(async move {
                                                    let _ = vbox_set_win11_network_mode(st, "physical").await;
                                                });
                                            }
                                        });
                                    });
                                });
                            });
                    }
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
                    .num_columns(8)
                    .striped(true)
                    .spacing([16.0, 10.0])
                    .show(ui, |ui| {
                        for h in [
                            "Zerbitzua",
                            "Sistema",
                            "Lekua",
                            "Helbidea",
                            "Geruza",
                            "VLAN",
                            "Egoera",
                            "Ekintza",
                        ] {
                            ui.label(RichText::new(h).strong().size(12.0).color(GOLD));
                        }
                        ui.end_row();

                        for port in ports {
                            let display_ep = match self.port_filter {
                                PortFilter::Docker if port.layer != "Docker" => port
                                    .candidates
                                    .iter()
                                    .find(|c| c.layer == "Docker")
                                    .cloned(),
                                PortFilter::VirtualBox if !port.layer.starts_with("VirtualBox") => port
                                    .candidates
                                    .iter()
                                    .find(|c| c.layer.starts_with("VirtualBox"))
                                    .cloned(),
                                _ => None,
                            };

                            let (disp_host, disp_port, disp_layer, disp_loc, disp_url) =
                                if let Some(ref ep) = display_ep {
                                    (
                                        ep.host.as_str(),
                                        ep.port,
                                        ep.layer.as_str(),
                                        ep.location.as_str(),
                                        &ep.web_url,
                                    )
                                } else {
                                    (
                                        port.host.as_str(),
                                        port.port,
                                        port.layer.as_str(),
                                        port.location.as_str(),
                                        &port.web_url,
                                    )
                                };

                            let filter_ok = match self.port_filter {
                                PortFilter::All => true,
                                PortFilter::Online => port.online,
                                PortFilter::Offline => !port.online,
                                PortFilter::Docker => {
                                    port.layer == "Docker"
                                        || port.candidates.iter().any(|c| c.layer == "Docker")
                                }
                                PortFilter::VirtualBox => {
                                    port.layer.starts_with("VirtualBox")
                                        || port.candidates.iter().any(|c| c.layer.starts_with("VirtualBox"))
                                }
                            };
                            let (sistema_txt, sistema_col) = match port.group {
                                ServiceGroup::Physical => ("Fisikoa", Color32::from_rgb(56, 189, 248)),
                                ServiceGroup::Virtual => ("Birtuala", Color32::from_rgb(168, 85, 247)),
                                ServiceGroup::Shared => {
                                    if disp_layer.starts_with("Ostalaria") {
                                        ("Ostalaria", p.text_muted)
                                    } else if disp_layer.starts_with("VirtualBox") || disp_layer == "Docker" {
                                        ("Birtuala", Color32::from_rgb(168, 85, 247))
                                    } else {
                                        ("Partekatua", GOLD)
                                    }
                                }
                            };

                            let search_ok = query.is_empty()
                                || port.name.to_lowercase().contains(&query)
                                || sistema_txt.to_lowercase().contains(&query)
                                || disp_host.to_lowercase().contains(&query)
                                || disp_loc.to_lowercase().contains(&query)
                                || disp_port.to_string().contains(&query)
                                || port.vlan.to_lowercase().contains(&query);

                            if !filter_ok || !search_ok {
                                continue;
                            }

                            let is_online = port.online;
                            let color = if is_online { EMERALD } else { ROSE };
                            let status = if is_online {
                                format!("ONLINE ({} ms)", port.latency_ms.unwrap_or(0))
                            } else {
                                "OFFLINE".into()
                            };

                            ui.label(RichText::new(&port.name).strong().color(p.text_primary));
                            ui.label(RichText::new(sistema_txt).strong().color(sistema_col));
                            ui.label(RichText::new(disp_loc).color(p.text_muted));
                            ui.label(RichText::new(format!("{disp_host}:{disp_port}")).monospace());
                            ui.label(disp_layer);
                            ui.label(RichText::new(&port.vlan).color(GOLD));
                            ui.label(RichText::new(status).strong().color(color));
                            if let Some(ref url) = disp_url {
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

    fn draw_api_logs_tab(&mut self, ui: &mut egui::Ui, p: Palette) {
        let mon = self
            .state
            .read()
            .map(|g| g.api_monitor.clone())
            .unwrap_or_default();

        let active_apps = mon.apps.iter().filter(|a| a.status == "AKTIBO").count();
        let total_apps = mon.apps.len();

        // 1. Goiko 4 KPI txartelak (API Egoera, Datu-basea, Aplikazio Aktiboak, Deiak)
        ui.columns(4, |cols| {
            let (api_color, api_title) = if !mon.health.reachable {
                (ROSE, "OFFLINE".to_string())
            } else if mon.health.api_status.eq_ignore_ascii_case("Healthy") {
                (EMERALD, "Healthy".to_string())
            } else {
                (AMBER, mon.health.api_status.clone())
            };
            let latency_txt = mon
                .health
                .latency_ms
                .map(|ms| format!("{} · {ms} ms · {}", mon.health.location, mon.health.endpoint_url))
                .unwrap_or_else(|| mon.health.endpoint_url.clone());

            self.kpi_card(&mut cols[0], p, "REST API Egoera", &api_title, api_color, None);
            cols[0].label(RichText::new(latency_txt).size(10.5).color(p.text_muted));

            let db_ok = mon.health.database.eq_ignore_ascii_case("Connected");
            let db_color = if !mon.health.reachable {
                p.text_muted
            } else if db_ok {
                EMERALD
            } else {
                ROSE
            };
            let db_sub = format!("{} · {}", mon.health.engine, mon.health.server);
            self.kpi_card(&mut cols[1], p, "MySQL Datu-basea", &mon.health.database, db_color, None);
            cols[1].label(RichText::new(db_sub).size(10.5).color(p.text_muted));

            let apps_frac = if total_apps > 0 {
                Some(active_apps as f32 / total_apps as f32)
            } else {
                None
            };
            self.kpi_card(
                &mut cols[2],
                p,
                "Aplikazio Aktiboak",
                &format!("{active_apps} / {total_apps}"),
                if active_apps > 0 { EMERALD } else { GOLD },
                apps_frac,
            );
            cols[2].label(RichText::new("Jatetxeko bezero konektatuak").size(10.5).color(p.text_muted));

            self.kpi_card(
                &mut cols[3],
                p,
                "API Deiak (Saioa)",
                &format!("{} dei", mon.total_requests),
                if mon.error_requests > 0 { AMBER } else { GOLD },
                None,
            );
            cols[3].label(
                RichText::new(format!("{} errore · {}", mon.error_requests, mon.source_mode))
                    .size(10.5)
                    .color(p.text_muted),
            );
        });

        if let Some(err) = &mon.health.error_detail {
            ui.add_space(8.0);
            Frame::none()
                .fill(p.card_bg)
                .stroke(Stroke::new(1.0_f32, ROSE))
                .rounding(Rounding::same(8.0))
                .inner_margin(Margin::symmetric(12.0, 8.0))
                .show(ui, |ui| {
                    ui.label(RichText::new(format!("API oharra: {err}")).color(ROSE).size(12.0));
                });
        }

        ui.add_space(12.0);

        // 2. Kontrol-barra: Helburua, Iragazkiak, Bilaketa, Pausatu/Freskatu
        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::same(12.0))
            .show(ui, |ui| {
                ui.horizontal_wrapped(|ui| {
                    ui.label(RichText::new("API Helburua:").strong().color(GOLD));
                    let mut new_target = mon.selected_target.clone();
                    egui::ComboBox::from_id_salt("api_target_combo")
                        .selected_text(&new_target)
                        .show_ui(ui, |ui| {
                            for opt in ["Auto", "192.168.20.5:5050", "127.0.0.1:5050", "127.0.0.1:5051"] {
                                ui.selectable_value(&mut new_target, opt.to_string(), opt);
                            }
                        });
                    if new_target != mon.selected_target {
                        if let Ok(mut guard) = self.state.write() {
                            guard.api_monitor.selected_target = new_target;
                            guard.api_monitor.logs.clear();
                        }
                        let st = self.state.clone();
                        self.rt.spawn(async move {
                            refresh_api_monitor(st).await;
                        });
                    }

                    ui.add_space(10.0);
                    ui.add(
                        egui::TextEdit::singleline(&mut self.api_log_search)
                            .hint_text("Bilatu bidea, aplikazioa, erabiltzailea...")
                            .desired_width(230.0),
                    );

                    for (filter, label) in [
                        (ApiLogFilter::All, "Guztiak"),
                        (ApiLogFilter::Ok2xx, "2xx OK"),
                        (ApiLogFilter::Errors, "4xx/5xx Erroreak"),
                        (ApiLogFilter::Writes, "POST/PUT/DEL"),
                    ] {
                        let active = self.api_log_filter == filter;
                        if ui
                            .add(
                                egui::Button::new(
                                    RichText::new(label).color(if active { Color32::WHITE } else { p.text_primary }),
                                )
                                .fill(if active { BURGUNDY } else { p.pill_bg })
                                .rounding(Rounding::same(14.0)),
                            )
                            .clicked()
                        {
                            self.api_log_filter = filter;
                        }
                    }

                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        if ui
                            .add(
                                egui::Button::new(RichText::new("Freskatu").color(Color32::WHITE))
                                    .fill(BURGUNDY)
                                    .rounding(Rounding::same(8.0)),
                            )
                            .clicked()
                        {
                            let st = self.state.clone();
                            self.rt.spawn(async move {
                                refresh_api_monitor(st).await;
                            });
                        }

                        let pause_lbl = if mon.paused { "Jarraitu" } else { "Pausatu" };
                        let pause_col = if mon.paused { EMERALD } else { AMBER };
                        if ui
                            .add(
                                egui::Button::new(RichText::new(pause_lbl).color(pause_col))
                                    .fill(p.pill_bg)
                                    .stroke(Stroke::new(1.0_f32, pause_col))
                                    .rounding(Rounding::same(8.0)),
                            )
                            .clicked()
                        {
                            if let Ok(mut guard) = self.state.write() {
                                guard.api_monitor.paused = !guard.api_monitor.paused;
                            }
                        }
                    });
                });
            });

        ui.add_space(12.0);

        // 3. Jatetxeko aplikazio konektatuak (denbora errealeko egoera)
        if !mon.apps.is_empty() {
            Frame::none()
                .fill(p.card_bg)
                .stroke(Stroke::new(1.0_f32, p.card_border))
                .rounding(Rounding::same(10.0))
                .inner_margin(Margin::same(12.0))
                .show(ui, |ui| {
                    ui.horizontal(|ui| {
                        ui.label(
                            RichText::new("Jatetxeko Aplikazioen Egoera")
                                .size(13.5)
                                .strong()
                                .color(p.text_primary),
                        );
                        ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                            ui.label(
                                RichText::new(format!("Eguneratua: {}", mon.last_updated))
                                    .size(11.0)
                                    .color(p.text_muted),
                            );
                        });
                    });
                    ui.add_space(8.0);
                    ScrollArea::horizontal()
                        .id_salt("api_apps_horizontal_scroll")
                        .show(ui, |ui| {
                            ui.horizontal(|ui| {
                                for app in &mon.apps {
                                    let (badge_col, dot) = match app.status.as_str() {
                                        "AKTIBO" => (EMERALD, "●"),
                                        "ISILIK" => (AMBER, "●"),
                                        _ => (p.text_muted, "○"),
                                    };
                                    Frame::none()
                                        .fill(p.pill_bg)
                                        .stroke(Stroke::new(1.0_f32, if app.status == "AKTIBO" { EMERALD } else { p.card_border }))
                                        .rounding(Rounding::same(8.0))
                                        .inner_margin(Margin::symmetric(10.0, 6.0))
                                        .show(ui, |ui| {
                                            ui.vertical(|ui| {
                                                ui.horizontal(|ui| {
                                                    ui.label(RichText::new(dot).color(badge_col).size(11.0));
                                                    ui.label(RichText::new(&app.name).strong().size(11.5).color(p.text_primary));
                                                    ui.label(RichText::new(format!("[{}]", app.role)).size(10.5).color(GOLD));
                                                });
                                                let detail = if app.total_requests > 0 {
                                                    format!("{} · {} dei · {}", app.last_request, app.total_requests, app.last_time)
                                                } else {
                                                    "Oraindik deirik gabe".into()
                                                };
                                                ui.label(RichText::new(detail).size(10.5).color(p.text_muted));
                                                if !app.users_text.is_empty() {
                                                    ui.label(RichText::new(&app.users_text).size(10.5).color(EMERALD));
                                                }
                                            });
                                        });
                                }
                            });
                        });
                });

            ui.add_space(12.0);
        }

        // 4. API Deien Log Taula (denbora errealean)
        let q = self.api_log_search.trim().to_lowercase();
        let date_from = self.api_log_date_from.trim().replace('/', "-");
        let date_to = self.api_log_date_to.trim().replace('/', "-");
        let time_from = self.api_log_time_from.trim().to_string();
        let time_to = self.api_log_time_to.trim().to_string();

        let filtered_logs: Vec<_> = mon
            .logs
            .iter()
            .filter(|l| l.id > mon.cleared_before_id)
            .filter(|l| {
                // API_Logak_Zuzenean bezala: /health zarata iragazi
                let p_low = l.path.to_lowercase();
                !(p_low == "/health"
                    || p_low == "/osasuna"
                    || p_low == "/api/v1/health"
                    || p_low == "/api/v1/osasuna"
                    || l.app_id == "api_log_monitor")
            })
            .filter(|l| {
                let hhmm: String = l.time.chars().take(5).collect();
                let entry_dt = format!("{} {}", l.date, hhmm);

                let after_start = if !date_from.is_empty() {
                    let tf = if time_from.is_empty() { "00:00" } else { time_from.as_str() };
                    entry_dt >= format!("{date_from} {tf}")
                } else if !time_from.is_empty() {
                    hhmm >= time_from
                } else {
                    true
                };

                let before_end = if !date_to.is_empty() {
                    let tt = if time_to.is_empty() { "23:59" } else { time_to.as_str() };
                    entry_dt <= format!("{date_to} {tt}")
                } else if !time_to.is_empty() {
                    hhmm <= time_to
                } else {
                    true
                };

                after_start && before_end
            })
            .filter(|l| match self.api_log_filter {
                ApiLogFilter::All => true,
                ApiLogFilter::Ok2xx => l.status_code >= 200 && l.status_code < 300,
                ApiLogFilter::Errors => l.status_code >= 400,
                ApiLogFilter::Writes => matches!(l.method.as_str(), "POST" | "PUT" | "PATCH" | "DELETE"),
            })
            .filter(|l| {
                q.is_empty()
                    || l.date.to_lowercase().contains(&q)
                    || l.path.to_lowercase().contains(&q)
                    || l.app_name.to_lowercase().contains(&q)
                    || l.user.to_lowercase().contains(&q)
                    || l.machine.to_lowercase().contains(&q)
                    || l.win_user.to_lowercase().contains(&q)
                    || l.role.to_lowercase().contains(&q)
                    || l.location.to_lowercase().contains(&q)
                    || l.ip.to_lowercase().contains(&q)
                    || l.method.to_lowercase().contains(&q)
            })
            .collect();

        // Denbora tartea (Nondik -> Nora) eta PDF esportazio barra
        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::symmetric(12.0, 9.0))
            .show(ui, |ui| {
                ui.horizontal_wrapped(|ui| {
                    ui.label(RichText::new("Nondik:").strong().color(GOLD));
                    ui.add(
                        egui::TextEdit::singleline(&mut self.api_log_date_from)
                            .hint_text("YYYY-MM-DD")
                            .desired_width(88.0),
                    );
                    ui.add(
                        egui::TextEdit::singleline(&mut self.api_log_time_from)
                            .hint_text("00:00")
                            .desired_width(48.0),
                    );

                    ui.label(RichText::new("->").strong().color(p.text_muted));

                    ui.label(RichText::new("Nora:").strong().color(GOLD));
                    ui.add(
                        egui::TextEdit::singleline(&mut self.api_log_date_to)
                            .hint_text("YYYY-MM-DD")
                            .desired_width(88.0),
                    );
                    ui.add(
                        egui::TextEdit::singleline(&mut self.api_log_time_to)
                            .hint_text("23:59")
                            .desired_width(48.0),
                    );

                    if ui.button("Gaur").clicked() {
                        let today = chrono::Local::now().format("%Y-%m-%d").to_string();
                        self.api_log_date_from = today.clone();
                        self.api_log_date_to = today;
                        self.api_log_time_from = "00:00".into();
                        self.api_log_time_to = "23:59".into();
                    }
                    if ui.button("Guztiak").clicked() {
                        self.api_log_date_from.clear();
                        self.api_log_date_to.clear();
                        self.api_log_time_from = "00:00".into();
                        self.api_log_time_to = "23:59".into();
                    }

                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        if ui
                            .add(
                                egui::Button::new(RichText::new("Esportatu PDF").color(Color32::WHITE))
                                    .fill(EMERALD)
                                    .rounding(Rounding::same(8.0)),
                            )
                            .clicked()
                        {
                            match export_logs_to_pdf(
                                &filtered_logs,
                                &mon.health,
                                &date_from,
                                &self.api_log_time_from,
                                &date_to,
                                &self.api_log_time_to,
                            ) {
                                Ok(path) => {
                                    let pstr = path.display().to_string();
                                    let _ = std::process::Command::new("cmd")
                                        .args(["/c", "start", "", &pstr])
                                        .spawn();
                                    self.api_pdf_status = Some((true, format!("PDF gordeta: {pstr}")));
                                }
                                Err(e) => {
                                    self.api_pdf_status = Some((false, e));
                                }
                            }
                        }
                    });
                });

                if let Some((ok, msg)) = &self.api_pdf_status {
                    ui.add_space(4.0);
                    ui.label(
                        RichText::new(msg)
                            .size(11.0)
                            .color(if *ok { EMERALD } else { ROSE }),
                    );
                }
            });

        ui.add_space(10.0);

        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::same(12.0))
            .show(ui, |ui| {
                ui.horizontal(|ui| {
                    ui.label(
                        RichText::new(format!("API Deien Log-a ({} erregistro · /health iragazita)", filtered_logs.len()))
                            .size(14.0)
                            .strong()
                            .color(p.text_primary),
                    );
                    if mon.paused {
                        ui.label(RichText::new("PAUSATUTA").size(11.0).strong().color(AMBER));
                    }
                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        if ui
                            .add(
                                egui::Button::new(RichText::new("Garbitu").size(11.5).color(p.text_primary))
                                    .rounding(Rounding::same(6.0)),
                            )
                            .clicked()
                        {
                            let max_id = mon.logs.iter().map(|l| l.id).max().unwrap_or(0);
                            if let Ok(mut guard) = self.state.write() {
                                guard.api_monitor.cleared_before_id = max_id;
                            }
                        }
                    });
                });
                ui.add_space(8.0);

                if filtered_logs.is_empty() {
                    ui.label(
                        RichText::new(
                            "Oraindik ez dago iragazki honekin bat datorren API deirik. Erabili jatetxeko aplikazioak (TPV, KDS, Admin, Web...) deiak denbora errealean ikusteko.",
                        )
                        .color(p.text_muted),
                    );
                } else {
                    let col_cyan = Color32::from_rgb(34, 211, 238);
                    let col_blue = Color32::from_rgb(96, 165, 250);
                    let col_magenta = Color32::from_rgb(217, 70, 239);
                    let col_header = Color32::from_rgb(56, 189, 248);

                    ScrollArea::both()
                        .id_salt("api_logs_table_scroll")
                        .max_height(460.0)
                        .auto_shrink([false, false])
                        .show(ui, |ui| {
                            egui::Grid::new("api_logs_table")
                                .num_columns(11)
                                .striped(true)
                                .spacing([12.0, 6.0])
                                .show(ui, |ui| {
                                    for h in [
                                        "ORDUA",
                                        "KOD.",
                                        "APLIKAZIOA",
                                        "MAKINA",
                                        "WIN/AD",
                                        "ERABILTZ.",
                                        "ROLA/SAILA",
                                        "METODOA",
                                        "MS",
                                        "IP",
                                        "BIDEA",
                                    ] {
                                        ui.label(RichText::new(h).monospace().strong().size(11.5).color(col_header));
                                    }
                                    ui.end_row();

                                    for entry in filtered_logs {
                                        let ordua_short: String = entry.time.chars().take(8).collect();
                                        ui.label(RichText::new(ordua_short).monospace().size(11.5).color(p.text_muted));

                                        let s_col = if entry.status_code >= 500 {
                                            ROSE
                                        } else if entry.status_code >= 400 {
                                            AMBER
                                        } else {
                                            EMERALD
                                        };
                                        ui.label(RichText::new(entry.status_code.to_string()).monospace().strong().size(11.5).color(s_col));

                                        let app_short = if entry.app_name.contains("TPV") {
                                            "TPV C#"
                                        } else if entry.app_name.contains("Barra") {
                                            "Barra BDS"
                                        } else if entry.app_name.contains("Sukalde") {
                                            "Sukaldea KDS"
                                        } else if entry.app_name.contains("Biltegi") {
                                            "Biltegia"
                                        } else if entry.app_name.contains("Admin IT") {
                                            "Admin IT"
                                        } else if entry.app_name.contains("Kudeaketa") {
                                            "Kudeaketa-Java"
                                        } else {
                                            entry.app_name.as_str()
                                        };
                                        ui.label(RichText::new(app_short).monospace().size(11.5).color(p.text_primary));

                                        ui.label(
                                            RichText::new(&entry.machine)
                                                .monospace()
                                                .size(11.5)
                                                .color(if entry.machine == "-" { p.text_muted } else { AMBER }),
                                        );

                                        ui.label(
                                            RichText::new(&entry.win_user)
                                                .monospace()
                                                .size(11.5)
                                                .color(if entry.win_user == "-" { p.text_muted } else { col_blue }),
                                        );

                                        ui.label(
                                            RichText::new(&entry.user)
                                                .monospace()
                                                .size(11.5)
                                                .color(if entry.user == "-" { p.text_muted } else { col_magenta }),
                                        );

                                        let role_label = if entry.user == "-" {
                                            if entry.app_name.contains("Admin IT") {
                                                "IT"
                                            } else if entry.app_name.contains("Sukalde") {
                                                "Sukaldea"
                                            } else if entry.app_name.contains("Barra") {
                                                "Zerb. (Barra)"
                                            } else if entry.app_name.contains("Biltegi") {
                                                "Biltegia"
                                            } else {
                                                "-"
                                            }
                                        } else {
                                            match entry.user.to_lowercase().as_str() {
                                                "anderu" | "admin" => "IT",
                                                "ander_m_zuz" | "kudeatzailea" => "Kudeatzailea",
                                                _ => match entry.role.as_str() {
                                                    "Admin" => "IT",
                                                    "Jangela" => "Zerb. (Jantokia)",
                                                    "Barra" => "Zerb. (Barra)",
                                                    "Sukaldea" => "Sukaldea",
                                                    "Biltokia" => "Biltegia",
                                                    other if !other.is_empty() => other,
                                                    _ => "-",
                                                },
                                            }
                                        };
                                        ui.label(
                                            RichText::new(role_label)
                                                .monospace()
                                                .size(11.5)
                                                .color(if role_label == "-" { p.text_muted } else { col_cyan }),
                                        );

                                        let m_col = match entry.method.as_str() {
                                            "GET" => col_cyan,
                                            "POST" => EMERALD,
                                            "PUT" | "PATCH" => AMBER,
                                            "DELETE" => ROSE,
                                            _ => p.text_primary,
                                        };
                                        ui.label(RichText::new(&entry.method).monospace().strong().size(11.5).color(m_col));

                                        ui.label(RichText::new(format!("{}ms", entry.duration_ms)).monospace().size(11.5).color(p.text_muted));
                                        ui.label(RichText::new(&entry.ip).monospace().size(11.5).color(AMBER));
                                        ui.label(RichText::new(&entry.path).monospace().size(11.5).color(p.text_primary));
                                        ui.end_row();
                                    }
                                });
                    });
                }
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
    fn draw_setup_tab(&mut self, ui: &mut egui::Ui, ctx: &Context, p: Palette) {
        let setup = match self.state.read() {
            Ok(g) => g.setup.clone(),
            Err(_) => return,
        };

        let missing_req = setup.tools.iter().filter(|t| t.required && !t.installed).count();
        let missing_all_tools = setup.tools.iter().filter(|t| !t.installed).count();
        let missing_vms = setup.vms.iter().filter(|v| !v.installed).count();
        let importable_vms = setup
            .vms
            .iter()
            .filter(|v| !v.installed && v.ova_path.is_some())
            .count();

        // 1. Goiburuko laburpen txartela
        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(
                1.2_f32,
                if setup.needs_attention { AMBER } else { EMERALD },
            ))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::same(16.0))
            .show(ui, |ui| {
                ui.horizontal_wrapped(|ui| {
                    let (badge_txt, badge_col) = if setup.scanning {
                        ("AZTERTZEN...", GOLD)
                    } else if setup.busy {
                        ("INSTALAZIOA MARTXAN...", GOLD)
                    } else if !setup.needs_attention {
                        ("SISTEMA GUZTIZ PREST", EMERALD)
                    } else {
                        ("INSTALAZIOA BEHARREZKOA", AMBER)
                    };
                    ui.label(RichText::new(badge_txt).size(15.0).strong().color(badge_col));
                    ui.add_space(12.0);
                    ui.label(
                        RichText::new(format!(
                            "Tresna beharrezkoak falta: {missing_req} · VM falta: {missing_vms} · Azken azterketa: {}",
                            setup.last_scan
                        ))
                        .size(12.0)
                        .color(p.text_muted),
                    );

                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        let scan_btn = egui::Button::new(
                            RichText::new(if setup.scanning {
                                "Aztertzen..."
                            } else {
                                "Berriro aztertu"
                            })
                            .color(Color32::WHITE),
                        )
                        .fill(BURGUNDY)
                        .rounding(Rounding::same(8.0));
                        if ui.add_enabled(!setup.scanning && !setup.busy, scan_btn).clicked() {
                            let st = self.state.clone();
                            self.rt.spawn(async move {
                                run_setup_scan(st).await;
                            });
                        }
                    });
                });

                ui.add_space(6.0);
                ui.label(
                    RichText::new(format!("Proiektuaren karpeta: {}", setup.project_root))
                        .size(11.5)
                        .monospace()
                        .color(p.text_muted),
                );
                if !setup.winget_available {
                    ui.add_space(4.0);
                    ui.label(
                        RichText::new(
                            "OHARRA: 'winget' ez da aurkitu ordenagailu honetan. Instalazio automatikorako Windows App Installer (winget) behar da, edo erabili Web botoiak.",
                        )
                        .size(11.5)
                        .color(ROSE),
                    );
                }
            });

        ui.add_space(14.0);

        // 2. Beharrezko Programak eta SDK-ak
        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::same(16.0))
            .show(ui, |ui| {
                ui.horizontal_wrapped(|ui| {
                    ui.label(
                        RichText::new("1. BEHARREZKO PROGRAMAK ETA SDK-AK")
                            .size(13.0)
                            .strong()
                            .color(GOLD),
                    );
                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        if missing_all_tools > 0 && setup.winget_available {
                            if ui
                                .add_enabled(
                                    !setup.busy,
                                    egui::Button::new(
                                        RichText::new(format!(
                                            "Instalatu Falta diren Guztiak ({missing_all_tools})"
                                        ))
                                        .size(12.0)
                                        .color(Color32::WHITE),
                                    )
                                    .fill(p.pill_bg)
                                    .stroke(Stroke::new(1.0_f32, GOLD))
                                    .rounding(Rounding::same(7.0)),
                                )
                                .clicked()
                            {
                                let st = self.state.clone();
                                self.rt.spawn(async move {
                                    install_all_missing_tools(st, true).await;
                                });
                            }
                            ui.add_space(6.0);
                        }

                        if missing_req > 0 && setup.winget_available {
                            if ui
                                .add_enabled(
                                    !setup.busy,
                                    egui::Button::new(
                                        RichText::new(format!(
                                            "Instalatu Beharrezkoak ({missing_req})"
                                        ))
                                        .size(12.0)
                                        .strong()
                                        .color(Color32::WHITE),
                                    )
                                    .fill(BURGUNDY)
                                    .rounding(Rounding::same(7.0)),
                                )
                                .clicked()
                            {
                                let st = self.state.clone();
                                self.rt.spawn(async move {
                                    install_all_missing_tools(st, false).await;
                                });
                            }
                        }
                    });
                });

                ui.add_space(8.0);
                for tool in &setup.tools {
                    Frame::none()
                        .fill(p.pill_bg)
                        .stroke(Stroke::new(1.0_f32, p.card_border))
                        .rounding(Rounding::same(8.0))
                        .inner_margin(Margin::symmetric(12.0, 8.0))
                        .show(ui, |ui| {
                            ui.horizontal(|ui| {
                                let (st_txt, st_col) = if tool.installed {
                                    ("[OK]", EMERALD)
                                } else if tool.required {
                                    ("[FALTA]", ROSE)
                                } else {
                                    ("[AUKERAKOA]", AMBER)
                                };
                                ui.label(
                                    RichText::new(st_txt)
                                        .size(11.5)
                                        .monospace()
                                        .strong()
                                        .color(st_col),
                                );
                                ui.add_space(6.0);
                                ui.vertical(|ui| {
                                    ui.horizontal(|ui| {
                                        ui.label(
                                            RichText::new(&tool.name)
                                                .size(13.0)
                                                .strong()
                                                .color(p.text_primary),
                                        );
                                        if tool.id == "docker" && tool.installed {
                                            let (d_txt, d_col) = if setup.docker_daemon_running {
                                                ("· Daemon martxan", EMERALD)
                                            } else {
                                                ("· Docker Desktop itzalita dago", AMBER)
                                            };
                                            ui.label(RichText::new(d_txt).size(11.0).color(d_col));
                                        }
                                    });
                                    ui.label(
                                        RichText::new(format!(
                                            "{} — {}",
                                            tool.description, tool.version
                                        ))
                                        .size(11.0)
                                        .color(p.text_muted),
                                    );
                                });

                                ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                                    if ui
                                        .add(
                                            egui::Button::new(
                                                RichText::new("Web").size(11.0).color(p.text_primary),
                                            )
                                            .fill(Color32::TRANSPARENT)
                                            .stroke(Stroke::new(1.0_f32, p.card_border))
                                            .rounding(Rounding::same(6.0)),
                                        )
                                        .on_hover_text(&tool.download_url)
                                        .clicked()
                                    {
                                        ctx.open_url(egui::OpenUrl::new_tab(&tool.download_url));
                                    }

                                    if !tool.installed && setup.winget_available {
                                        ui.add_space(6.0);
                                        if ui
                                            .add_enabled(
                                                !setup.busy,
                                                egui::Button::new(
                                                    RichText::new("Instalatu")
                                                        .size(11.5)
                                                        .color(Color32::WHITE),
                                                )
                                                .fill(BURGUNDY)
                                                .rounding(Rounding::same(6.0)),
                                            )
                                            .clicked()
                                        {
                                            let st = self.state.clone();
                                            let name = tool.name.clone();
                                            let wid = tool.winget_id.clone();
                                            self.rt.spawn(async move {
                                                install_tool_via_winget(st, name, wid).await;
                                            });
                                        }
                                    }
                                });
                            });
                        });
                    ui.add_space(4.0);
                }
            });

        ui.add_space(14.0);

        // 3. VirtualBox 4 Makina Birtualak (.ova inportazioa)
        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::same(16.0))
            .show(ui, |ui| {
                ui.horizontal_wrapped(|ui| {
                    ui.label(
                        RichText::new("2. VIRTUALBOX 4 MAKINA BIRTUALAK (.OVA INPORTAZIOA)")
                            .size(13.0)
                            .strong()
                            .color(GOLD),
                    );
                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        if importable_vms > 0 {
                            if ui
                                .add_enabled(
                                    !setup.busy,
                                    egui::Button::new(
                                        RichText::new(format!(
                                            "Inportatu Falta diren VM Guztiak ({importable_vms})"
                                        ))
                                        .size(12.0)
                                        .strong()
                                        .color(Color32::WHITE),
                                    )
                                    .fill(BURGUNDY)
                                    .rounding(Rounding::same(7.0)),
                                )
                                .clicked()
                            {
                                let st = self.state.clone();
                                self.rt.spawn(async move {
                                    import_all_missing_vms(st).await;
                                });
                            }
                        }
                    });
                });

                ui.add_space(8.0);
                ui.horizontal(|ui| {
                    ui.label(
                        RichText::new(".ova karpeta:")
                            .size(12.0)
                            .color(p.text_muted),
                    );
                    let mut ova_dir_edit = setup.ova_folder.clone();
                    let resp = ui.add(
                        egui::TextEdit::singleline(&mut ova_dir_edit)
                            .desired_width(360.0)
                            .font(FontId::monospace(12.0)),
                    );
                    if resp.changed() {
                        if let Ok(mut g) = self.state.write() {
                            g.setup.ova_folder = ova_dir_edit;
                        }
                    }
                    if ui
                        .add_enabled(
                            !setup.scanning && !setup.busy,
                            egui::Button::new("Egiaztatu .ova fitxategiak"),
                        )
                        .clicked()
                    {
                        let st = self.state.clone();
                        self.rt.spawn(async move {
                            run_setup_scan(st).await;
                        });
                    }
                });

                ui.add_space(8.0);
                for vm in &setup.vms {
                    Frame::none()
                        .fill(p.pill_bg)
                        .stroke(Stroke::new(1.0_f32, p.card_border))
                        .rounding(Rounding::same(8.0))
                        .inner_margin(Margin::symmetric(12.0, 8.0))
                        .show(ui, |ui| {
                            ui.horizontal(|ui| {
                                let (st_txt, st_col) = if vm.installed {
                                    ("[INSTALATUTA]", EMERALD)
                                } else {
                                    ("[FALTA]", ROSE)
                                };
                                ui.label(
                                    RichText::new(st_txt)
                                        .size(11.5)
                                        .monospace()
                                        .strong()
                                        .color(st_col),
                                );
                                ui.add_space(6.0);
                                ui.vertical(|ui| {
                                    ui.label(
                                        RichText::new(format!("{} ({})", vm.name, vm.os))
                                            .size(13.0)
                                            .strong()
                                            .color(p.text_primary),
                                    );
                                    let ova_info = match &vm.ova_path {
                                        Some(path) => format!(
                                            "{} · .ova prest: {:.2} GB ({path})",
                                            vm.role, vm.ova_size_gb
                                        ),
                                        None => format!(
                                            "{} · Ez da {}.ova aurkitu hautatutako karpetan",
                                            vm.role, vm.name
                                        ),
                                    };
                                    ui.label(RichText::new(ova_info).size(11.0).color(p.text_muted));
                                });

                                ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                                    if !vm.installed {
                                        if let Some(ova_path) = &vm.ova_path {
                                            if ui
                                                .add_enabled(
                                                    !setup.busy,
                                                    egui::Button::new(
                                                        RichText::new("Inportatu .ova")
                                                            .size(11.5)
                                                            .color(Color32::WHITE),
                                                    )
                                                    .fill(BURGUNDY)
                                                    .rounding(Rounding::same(6.0)),
                                                )
                                                .clicked()
                                            {
                                                let st = self.state.clone();
                                                let name = vm.name.clone();
                                                let path = ova_path.clone();
                                                self.rt.spawn(async move {
                                                    import_single_vm(st, name, path).await;
                                                });
                                            }
                                        }
                                    }
                                });
                            });
                        });
                    ui.add_space(4.0);
                }
            });

        ui.add_space(14.0);

        // 4. Proiektuaren prestaketa + Mahaigaineko lasterbidea
        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::same(16.0))
            .show(ui, |ui| {
                ui.label(
                    RichText::new("3. PROIEKTUAREN PRESTAKETA ETA MAHAIGAINEKO LASTERBIDEA")
                        .size(13.0)
                        .strong()
                        .color(GOLD),
                );
                ui.add_space(6.0);
                ui.horizontal_wrapped(|ui| {
                    let sc_col = if setup.shortcut_exists { EMERALD } else { AMBER };
                    let sc_txt = if setup.shortcut_exists {
                        "[OK] Mahaigaineko lasterbidea sortuta"
                    } else {
                        "[FALTA] Mahaigaineko lasterbidea falta da"
                    };
                    ui.label(RichText::new(sc_txt).size(12.0).color(sc_col));
                    ui.add_space(16.0);
                    let cfg_col = if setup.machine_configured { EMERALD } else { AMBER };
                    let cfg_txt = if setup.machine_configured {
                        "[OK] Ordenagailu hau konfiguratuta"
                    } else {
                        "[PENDIENTE] Ordenagailu berria detektatua"
                    };
                    ui.label(RichText::new(cfg_txt).size(12.0).color(cfg_col));
                });

                ui.add_space(10.0);
                ui.horizontal_wrapped(|ui| {
                    if ui
                        .add_enabled(
                            !setup.busy,
                            egui::Button::new(
                                RichText::new("Sortu Lasterbidea eta Markatu Prest")
                                    .size(12.0)
                                    .strong()
                                    .color(Color32::WHITE),
                            )
                            .fill(BURGUNDY)
                            .rounding(Rounding::same(7.0)),
                        )
                        .clicked()
                    {
                        let st = self.state.clone();
                        self.rt.spawn(async move {
                            prepare_project_environment(st, false).await;
                        });
                    }

                    ui.add_space(8.0);
                    if ui
                        .add_enabled(
                            !setup.busy && setup.docker_daemon_running,
                            egui::Button::new(
                                RichText::new("Prestatu Docker (Build) + Lasterbidea")
                                    .size(12.0)
                                    .color(p.text_primary),
                            )
                            .fill(p.pill_bg)
                            .stroke(Stroke::new(1.0_f32, GOLD))
                            .rounding(Rounding::same(7.0)),
                        )
                        .on_hover_text("Docker Desktop martxan egon behar da")
                        .clicked()
                    {
                        let st = self.state.clone();
                        self.rt.spawn(async move {
                            prepare_project_environment(st, true).await;
                        });
                    }
                });
            });

        ui.add_space(14.0);

        // 5. Instalazio Kontsola (denbora errealeko log-a)
        Frame::none()
            .fill(p.card_bg)
            .stroke(Stroke::new(1.0_f32, p.card_border))
            .rounding(Rounding::same(10.0))
            .inner_margin(Margin::same(16.0))
            .show(ui, |ui| {
                ui.horizontal(|ui| {
                    ui.label(
                        RichText::new("4. INSTALAZIO KONTSOLA (LOG-AK)")
                            .size(12.5)
                            .strong()
                            .color(GOLD),
                    );
                    ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
                        if ui.button("Garbitu").clicked() {
                            if let Ok(mut g) = self.state.write() {
                                g.setup.log_output.clear();
                            }
                        }
                    });
                });
                ui.add_space(6.0);
                Frame::none()
                    .fill(Color32::from_rgb(12, 12, 16))
                    .stroke(Stroke::new(1.0_f32, p.card_border))
                    .rounding(Rounding::same(6.0))
                    .inner_margin(Margin::same(10.0))
                    .show(ui, |ui| {
                        ScrollArea::vertical()
                            .id_salt("setup_console_scroll")
                            .max_height(200.0)
                            .stick_to_bottom(true)
                            .show(ui, |ui| {
                                let text = if setup.log_output.is_empty() {
                                    "Oraindik ez da instalazio-ekintzarik abiarazi. Sakatu goiko botoiak behar diren osagaiak instalatzeko edo inportatzeko."
                                } else {
                                    &setup.log_output
                                };
                                ui.add(
                                    egui::Label::new(
                                        RichText::new(text)
                                            .monospace()
                                            .size(11.5)
                                            .color(Color32::from_rgb(215, 225, 235)),
                                    )
                                    .wrap(),
                                );
                            });
                    });
            });
    }
}

impl eframe::App for AdminZentralaApp {
    fn update(&mut self, ctx: &Context, _frame: &mut eframe::Frame) {
        // Lehen abiaraztean: tresna edo VM beharrezkoren bat falta bada, automatikoki ireki Instalazioa & Azterketa fitxa
        if let Ok(mut g) = self.state.write() {
            if g.setup.scanned && !g.setup.auto_prompted {
                g.setup.auto_prompted = true;
                if g.setup.needs_attention {
                    self.active_tab = NavTab::Setup;
                }
            }
        }

        // Topologia pantailan 60 FPS animazio leuna; besteetan 500ms-ro CPU aurrezteko
        if self.active_tab == NavTab::Topology || self.active_tab == NavTab::VirtualTopology {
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
                    NavTab::Setup => self.draw_setup_tab(ui, ctx, p),
                    NavTab::Topology => draw_lab_topology_tab(
                        ui,
                        ctx,
                        p,
                        &self.state,
                        &self.rt,
                        &mut self.topology_view,
                    ),
                    NavTab::VirtualTopology => draw_virtual_lab_topology_tab(
                        ui,
                        ctx,
                        p,
                        &self.state,
                        &self.rt,
                        &mut self.virtual_topology_view,
                    ),
                    NavTab::Docker => self.draw_docker_tab(ui, p),
                    NavTab::VirtualBox => self.draw_vbox_tab(ui, p),
                    NavTab::Ports => self.draw_ports_tab(ui, ctx, p),
                    NavTab::ApiLogs => self.draw_api_logs_tab(ui, p),
                    NavTab::Audit => self.draw_audit_tab(ui, p),
                    NavTab::WebServer => self.draw_web_server_tab(ui, ctx, p),
                });
            });
    }
}

fn draw_tech_icon(painter: &egui::Painter, port: &PortStatus, c: egui::Pos2) {
    let base_id = port
        .id
        .strip_prefix("phys_")
        .or_else(|| port.id.strip_prefix("virt_"))
        .unwrap_or(&port.id);
    match base_id {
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
        let server_dir = find_project_root()
            .join(r"01_aplikazioak\admin\admin_IT_zentrala\server\Jatetxea.AdminZentrala");
        let release_dll = server_dir.join(r"bin\Release\net10.0\Jatetxea.AdminZentrala.dll");
        let debug_dll = server_dir.join(r"bin\Debug\net10.0\Jatetxea.AdminZentrala.dll");
        let mut cmd = tokio::process::Command::new("dotnet");
        #[cfg(windows)]
        {
            cmd.creation_flags(0x08000000);
        }
        if release_dll.exists() {
            cmd.arg(release_dll).current_dir(&server_dir);
        } else if debug_dll.exists() {
            cmd.arg(debug_dll).current_dir(&server_dir);
        } else {
            cmd.arg("run").current_dir(&server_dir);
        }
        let _ = cmd.spawn();

        for _ in 0..60 {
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
