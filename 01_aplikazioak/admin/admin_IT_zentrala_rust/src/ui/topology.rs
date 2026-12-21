use crate::services::lab::{
    launch_rdp_for_node, launch_ssh_for_node, refresh_lab_topology, run_ping_tool,
};
use crate::services::vbox::vbox_vm_action;
use crate::state::{LabNode, SharedState};
use crate::ui::theme::{Palette, AMBER, BURGUNDY, EMERALD, GOLD, ROSE};
use egui::{
    Align, Align2, Color32, Context, FontId, Frame, Layout, Margin, Pos2, Rect, RichText, Rounding,
    ScrollArea, Sense, Stroke, Vec2,
};
use tokio::runtime::Handle;

const CYAN: Color32 = Color32::from_rgb(56, 189, 248);
const PURPLE: Color32 = Color32::from_rgb(168, 85, 247);

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum VlanFilter {
    All,
    Vlan10,
    Vlan20,
    Vlan30,
    Trunk,
    Wifi,
    IntLan,
    IntDmz,
    Nat,
}

impl VlanFilter {
    fn tag(self) -> Option<&'static str> {
        match self {
            Self::All => None,
            Self::Vlan10 => Some("VLAN 10"),
            Self::Vlan20 => Some("VLAN 20"),
            Self::Vlan30 => Some("VLAN 30"),
            Self::Trunk => Some("TRUNK"),
            Self::Wifi => Some("WIFI"),
            Self::IntLan => Some("intlan"),
            Self::IntDmz => Some("intdmz"),
            Self::Nat => Some("NAT"),
        }
    }
}

pub struct TopologyViewState {
    pub filter: VlanFilter,
    pub selected_node_id: String,
    pub custom_ping_host: String,
    pub action_feedback: Option<(String, bool)>,
}

impl Default for TopologyViewState {
    fn default() -> Self {
        Self {
            filter: VlanFilter::All,
            selected_node_id: "opnsense".into(),
            custom_ping_host: "192.168.10.1".into(),
            action_feedback: None,
        }
    }
}

pub fn draw_lab_topology_tab(
    ui: &mut egui::Ui,
    ctx: &Context,
    p: Palette,
    state: &SharedState,
    rt: &Handle,
    view: &mut TopologyViewState,
) {
    let (nodes, last_scan, ping_out, mysql_online, api_online, tailscale_ip, local_lab_ips, via_tailscale, vbox_vms) = state
        .read()
        .map(|g| {
            let mysql = g.ports.iter().any(|pt| pt.port == 3308 && pt.online)
                || g.lab_nodes.iter().any(|n| n.id == "win_server" && n.online);
            let api = g.ports.iter().any(|pt| pt.port == 5050 && pt.online)
                || g.lab_nodes.iter().any(|n| n.id == "ubuntu_dmz" && n.online);
            (
                g.lab_nodes.clone(),
                g.lab_last_scan.clone(),
                g.lab_ping_output.clone(),
                mysql,
                api,
                g.tailscale_ip.clone(),
                g.local_lab_ips.clone(),
                g.via_tailscale,
                g.vbox_vms.clone(),
            )
        })
        .unwrap_or_default();

    let online_nodes = nodes.iter().filter(|n| n.online).count();
    let total_nodes = nodes.len();
    let internet_online = nodes.iter().any(|n| n.id == "internet" && n.online);

    // Header bar
    ui.horizontal(|ui| {
        ui.vertical(|ui| {
            ui.horizontal(|ui| {
                ui.label(
                    RichText::new("Goierri Eskola — Laborategi Fisikoaren Topologia Interaktiboa")
                        .size(16.0)
                        .strong()
                        .color(p.text_primary),
                );
                let (badge_txt, badge_col) = if online_nodes >= 3 {
                    ("● LABORATEGIRA KONEKTATUTA", EMERALD)
                } else {
                    ("● LOKAL / PREST MODUA", AMBER)
                };
                Frame::none()
                    .fill(p.pill_bg)
                    .stroke(Stroke::new(1.0_f32, badge_col))
                    .rounding(Rounding::same(12.0))
                    .inner_margin(Margin::symmetric(8.0, 2.0))
                    .show(ui, |ui| {
                        ui.label(RichText::new(badge_txt).size(10.5).strong().color(badge_col));
                    });

                if let Some(ref ts) = tailscale_ip {
                    Frame::none()
                        .fill(Color32::from_rgba_unmultiplied(16, 185, 129, 25))
                        .stroke(Stroke::new(1.0_f32, EMERALD))
                        .rounding(Rounding::same(12.0))
                        .inner_margin(Margin::symmetric(8.0, 2.0))
                        .show(ui, |ui| {
                            ui.label(
                                RichText::new(format!("● TAILSCALE VPN ({ts})"))
                                    .size(10.5)
                                    .strong()
                                    .color(EMERALD),
                            );
                        });
                } else if !local_lab_ips.is_empty() {
                    Frame::none()
                        .fill(Color32::from_rgba_unmultiplied(56, 189, 248, 25))
                        .stroke(Stroke::new(1.0_f32, CYAN))
                        .rounding(Rounding::same(12.0))
                        .inner_margin(Margin::symmetric(8.0, 2.0))
                        .show(ui, |ui| {
                            ui.label(
                                RichText::new(format!("● KABLE BIDEZ ({})", local_lab_ips.join(" · ")))
                                    .size(10.5)
                                    .strong()
                                    .color(CYAN),
                            );
                        });
                }
            });
            ui.label(
                RichText::new(format!(
                    "Egin klik edozein ekipotan SSH, RDP (Control Remoto), WebGUI eta Ping kontrolak irekitzeko · Azken eskanerra: {last_scan}"
                ))
                .size(11.5)
                .color(p.text_muted),
            );
        });

        ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
            if ui
                .add(
                    egui::Button::new(RichText::new("Eskaneatu Orain").color(Color32::WHITE))
                        .fill(BURGUNDY)
                        .rounding(Rounding::same(8.0)),
                )
                .clicked()
            {
                let st = state.clone();
                rt.spawn(async move {
                    refresh_lab_topology(st).await;
                });
            }
        });
    });

    ui.add_space(10.0);

    let admin_link_label: String = if via_tailscale {
        "Tailscale VPN".into()
    } else if !local_lab_ips.is_empty() {
        "Ethernet Kablea".into()
    } else {
        "LAN / Lokala".into()
    };

    let win11_short = nodes
        .iter()
        .find(|n| n.id == "win11_vm")
        .and_then(|n| n.ip.strip_prefix("192.168."))
        .map(|s| format!("DHCP · .{s}"))
        .unwrap_or_else(|| "DHCP · intlan".into());

    // 4 KPI Cards — (from, to, label, vlan_tag, color, y_offset)
    let links: &[(&str, &str, &str, &str, Color32, f32)] = &[
        ("internet", "goierri_gw", "ISP Core", "VLAN 30", EMERALD, 0.0),
        ("goierri_gw", "rack_switch", "Uplink · VLAN 30", "VLAN 30", EMERALD, 0.0),
        ("opnsense", "rack_switch", "WAN re2 · .115.149", "VLAN 30", EMERALD, -26.0),
        ("opnsense", "rack_switch", "LAN re0 · .10.1", "VLAN 10", CYAN, 0.0),
        ("opnsense", "rack_switch", "OPT1 re1 · .20.1", "VLAN 20", AMBER, 26.0),
        ("rack_switch", "win_server", "LAN · .10.5", "VLAN 10", CYAN, 0.0),
        ("rack_switch", "ubuntu_dmz", "DMZ · .20.5", "VLAN 20", AMBER, 0.0),
        ("win_server", "ubuntu_dmz", "API -> MySQL :3306", "VLAN 20", EMERALD, 0.0),
        ("rack_switch", "desk_switch", "802.1Q Trunk", "TRUNK", PURPLE, 0.0),
        ("desk_switch", "admin_laptop", admin_link_label.as_str(), "VLAN 10", CYAN, 0.0),
        ("desk_switch", "win11_vm", win11_short.as_str(), "VLAN 10", CYAN, 0.0),
        ("desk_switch", "cisco_ap", "Ethernet -> WiFi AP", "WIFI", CYAN, 0.0),
    ];

    let active_links = links
        .iter()
        .filter(|(a, b, _, _, _, _)| {
            nodes.iter().any(|n| n.id == *a && n.online)
                && nodes.iter().any(|n| n.id == *b && n.online)
        })
        .count();

    ui.columns(4, |cols| {
        kpi_box(
            &mut cols[0],
            p,
            "EKIPO FISIKOAK ONLINE",
            &format!("{online_nodes} / {total_nodes}"),
            if online_nodes > 0 { EMERALD } else { AMBER },
        );
        kpi_box(
            &mut cols[1],
            p,
            "ETHERNET & VLAN LOTURAK",
            &format!("{active_links} / {}", links.len()),
            CYAN,
        );
        kpi_box(
            &mut cols[2],
            p,
            "REST API -> MYSQL",
            if api_online && mysql_online {
                "KONEKTATUTA"
            } else {
                "ZAIN / OFFLINE"
            },
            if api_online && mysql_online { EMERALD } else { AMBER },
        );
        kpi_box(
            &mut cols[3],
            p,
            "WAN / INTERNET IRTEERA",
            if internet_online {
                "ONLINE (8.8.8.8)"
            } else {
                "OFFLINE"
            },
            if internet_online { EMERALD } else { ROSE },
        );
    });

    ui.add_space(10.0);

    // VLAN Filter Bar
    ui.horizontal(|ui| {
        ui.label(RichText::new("Iragazi VLANa:").size(12.0).color(p.text_muted));
        for (flt, label, col) in [
            (VlanFilter::All, "Guztiak", p.text_primary),
            (VlanFilter::Vlan10, "● VLAN 10 (LAN)", CYAN),
            (VlanFilter::Vlan20, "● VLAN 20 (DMZ)", AMBER),
            (VlanFilter::Vlan30, "● VLAN 30 (WAN)", EMERALD),
            (VlanFilter::Trunk, "● 802.1Q Trunk", PURPLE),
            (VlanFilter::Wifi, "● Cisco AP WiFi", CYAN),
        ] {
            let active = view.filter == flt;
            let btn = egui::Button::new(RichText::new(label).size(11.5).color(if active {
                Color32::WHITE
            } else {
                col
            }))
            .fill(if active { BURGUNDY } else { p.pill_bg })
            .rounding(Rounding::same(14.0));
            if ui.add(btn).clicked() {
                view.filter = flt;
            }
        }
    });

    ui.add_space(10.0);

    // Interactive GPU Topology Canvas
    Frame::none()
        .fill(Color32::from_rgb(13, 17, 23))
        .stroke(Stroke::new(1.0_f32, p.card_border))
        .rounding(Rounding::same(12.0))
        .inner_margin(Margin::same(12.0))
        .show(ui, |ui| {
            let running_vms: Vec<_> = vbox_vms.iter().filter(|v| v.running).collect();
            let has_running_vms = !running_vms.is_empty();
            let desired_width = ui.available_width().max(840.0);
            let desired_height = if has_running_vms { 580.0_f32 } else { 460.0_f32 };
            let (canvas_rect, _) =
                ui.allocate_exact_size(Vec2::new(desired_width, desired_height), Sense::hover());

            let painter = ui.painter_at(canvas_rect);
            let t = ctx.input(|i| i.time) as f32;

            let z2_bottom = if has_running_vms {
                canvas_rect.bottom() - 122.0
            } else {
                canvas_rect.bottom() - 4.0
            };

            // Zone boxes (zabalera eta altuera garbiak, elkar zapaldu gabe)
            let z0 = Rect::from_min_max(
                Pos2::new(canvas_rect.left() + 8.0, canvas_rect.top() + 4.0),
                Pos2::new(canvas_rect.right() - 8.0, canvas_rect.top() + 92.0),
            );
            let z1 = Rect::from_min_max(
                Pos2::new(canvas_rect.left() + 8.0, canvas_rect.top() + 104.0),
                Pos2::new(canvas_rect.right() - 8.0, canvas_rect.top() + 292.0),
            );
            let z2 = Rect::from_min_max(
                Pos2::new(canvas_rect.left() + 8.0, canvas_rect.top() + 304.0),
                Pos2::new(canvas_rect.right() - 8.0, z2_bottom),
            );

            draw_zone(
                &painter,
                z0,
                "GOIERRI ESKOLA · SARE NAGUSIA ETA INTERNET (WAN · VLAN 30 · 192.168.115.0/24)",
                EMERALD,
            );
            draw_zone(
                &painter,
                z1,
                "GELAKO RACK FISIKOA (1T JATETXEA LABORATEGIA · OPNSENSE + RACK SWITCH + ZERBITZARIAK)",
                AMBER,
            );
            draw_zone(
                &painter,
                z2,
                "MAHAI GAINEKO TRESNAK (2. SWITCH CISCO SG200-50 + CISCO AP WIFI + ADMIN PORTATILA)",
                CYAN,
            );

            // Kutxa garbiak zutabe artean tarte zabalarekin (%14 tarte etiketetarako)
            let node_rects: Vec<(&str, Rect, Color32)> = vec![
                ("internet", rel_rect(z0, 0.10, 0.28, 0.24, 0.60), EMERALD),
                ("goierri_gw", rel_rect(z0, 0.62, 0.28, 0.26, 0.60), EMERALD),
                ("opnsense", rel_rect(z1, 0.02, 0.20, 0.23, 0.64), AMBER),
                ("rack_switch", rel_rect(z1, 0.39, 0.30, 0.22, 0.44), PURPLE),
                ("win_server", rel_rect(z1, 0.74, 0.13, 0.24, 0.34), CYAN),
                ("ubuntu_dmz", rel_rect(z1, 0.74, 0.59, 0.24, 0.34), AMBER),
                ("admin_laptop", rel_rect(z2, 0.02, 0.16, 0.23, 0.35), CYAN),
                ("win11_vm", rel_rect(z2, 0.02, 0.58, 0.23, 0.35), CYAN),
                ("desk_switch", rel_rect(z2, 0.39, 0.28, 0.22, 0.46), PURPLE),
                ("cisco_ap", rel_rect(z2, 0.74, 0.28, 0.24, 0.46), CYAN),
            ];

            // Draw links first (behind nodes)
            for (from_id, to_id, label, vlan_tag, base_color, y_off) in links {
                let Some((_, r_from, _)) = node_rects.iter().find(|(id, _, _)| id == from_id) else {
                    continue;
                };
                let Some((_, r_to, _)) = node_rects.iter().find(|(id, _, _)| id == to_id) else {
                    continue;
                };

                let from_on = nodes.iter().any(|n| n.id == *from_id && n.online);
                let to_on = nodes.iter().any(|n| n.id == *to_id && n.online);
                let both_on = from_on && to_on;

                let matches_filter = view
                    .filter
                    .tag()
                    .map(|tg| tg == *vlan_tag)
                    .unwrap_or(true);

                let alpha = if matches_filter { 220 } else { 45 };
                let line_col = if both_on {
                    Color32::from_rgba_unmultiplied(
                        base_color.r(),
                        base_color.g(),
                        base_color.b(),
                        alpha,
                    )
                } else {
                    Color32::from_rgba_unmultiplied(120, 125, 140, if matches_filter { 130 } else { 35 })
                };

                let (mut p1, mut p2) = edge_points(*r_from, *r_to);
                p1.y += *y_off;
                p2.y += *y_off;

                // Marra eten animatuak (60 FPS GPU marching-ants + pakete argitsua)
                let delta = p2 - p1;
                let dist = delta.length().max(1.0);
                let dir = delta / dist;
                let dash_len = 10.0_f32;
                let gap_len = 7.0_f32;
                let step = dash_len + gap_len;
                let offset = if both_on { (t * 38.0) % step } else { 0.0 };

                let mut d = -step + offset;
                while d < dist {
                    let s0 = d.max(0.0);
                    let s1 = (d + dash_len).min(dist);
                    if s1 > s0 {
                        painter.line_segment(
                            [p1 + dir * s0, p1 + dir * s1],
                            Stroke::new(if both_on { 2.3_f32 } else { 1.3_f32 }, line_col),
                        );
                    }
                    d += step;
                }

                // Pakete argitsu animatua lotura aktiboetan
                if both_on && matches_filter {
                    let frac = (t * 0.55) % 1.0;
                    let pulse_pos = Pos2::new(
                        p1.x + (p2.x - p1.x) * frac,
                        p1.y + (p2.y - p1.y) * frac,
                    );
                    let glow = Color32::from_rgba_unmultiplied(
                        base_color.r(),
                        base_color.g(),
                        base_color.b(),
                        90,
                    );
                    painter.circle_filled(pulse_pos, 7.0, glow);
                    painter.circle_filled(pulse_pos, 3.6, *base_color);
                }

                // Midpoint pill label (kutxaren tamainara egokitua, ez zapaltzeko)
                if matches_filter {
                    let mid = Pos2::new((p1.x + p2.x) * 0.5, (p1.y + p2.y) * 0.5);
                    let pill_w = (label.len() as f32 * 5.6 + 14.0).clamp(62.0, 126.0);
                    let pill = Rect::from_center_size(mid, Vec2::new(pill_w, 17.0));
                    painter.rect(
                        pill,
                        Rounding::same(5.0),
                        Color32::from_rgb(17, 22, 30),
                        Stroke::new(1.0_f32, line_col),
                    );
                    painter.text(
                        mid,
                        Align2::CENTER_CENTER,
                        *label,
                        FontId::proportional(9.0),
                        Color32::from_rgb(226, 232, 240),
                    );
                }
            }

            // Draw interactive clickable nodes
            for (id, rect, accent) in &node_rects {
                let Some(node) = nodes.iter().find(|n| n.id == *id) else {
                    continue;
                };
                let matches_filter = view
                    .filter
                    .tag()
                    .map(|tg| node.vlan_tags.iter().any(|t| t == tg))
                    .unwrap_or(true);

                let resp = ui.interact(*rect, ui.id().with(*id), Sense::click());
                if resp.clicked() {
                    view.selected_node_id = node.id.clone();
                    view.custom_ping_host = node
                        .ip
                        .split(" · ")
                        .next()
                        .unwrap_or(&node.ip)
                        .trim()
                        .to_string();
                    view.action_feedback = None;
                }

                let selected = view.selected_node_id == node.id;
                let hovered = resp.hovered();

                let border_col = if selected {
                    GOLD
                } else if !matches_filter {
                    Color32::from_rgb(45, 52, 65)
                } else if node.online {
                    *accent
                } else {
                    Color32::from_rgb(80, 88, 102)
                };

                let bg_col = if selected {
                    Color32::from_rgb(30, 26, 36)
                } else if hovered {
                    Color32::from_rgb(24, 31, 44)
                } else {
                    Color32::from_rgb(18, 24, 34)
                };

                painter.rect(
                    *rect,
                    Rounding::same(8.0),
                    bg_col,
                    Stroke::new(if selected || hovered { 2.2_f32 } else { 1.3_f32 }, border_col),
                );

                let text_alpha = if matches_filter { 255 } else { 95 };
                let title_col = Color32::from_rgba_unmultiplied(248, 250, 252, text_alpha);
                let sub_col = Color32::from_rgba_unmultiplied(156, 163, 175, text_alpha);

                let icon_center = Pos2::new(rect.left() + 18.0, rect.top() + 19.0);
                let icon_col = Color32::from_rgba_unmultiplied(
                    accent.r(),
                    accent.g(),
                    accent.b(),
                    text_alpha,
                );
                draw_node_icon(&painter, *id, icon_center, icon_col);

                painter.text(
                    Pos2::new(rect.left() + 34.0, rect.top() + 13.0),
                    Align2::LEFT_CENTER,
                    &node.name,
                    FontId::proportional(11.5),
                    title_col,
                );
                painter.text(
                    Pos2::new(rect.left() + 34.0, rect.top() + 28.0),
                    Align2::LEFT_CENTER,
                    &node.ip,
                    FontId::monospace(10.0),
                    if matches_filter { GOLD } else { sub_col },
                );

                if rect.height() >= 68.0 {
                    painter.text(
                        Pos2::new(rect.left() + 10.0, rect.top() + 43.0),
                        Align2::LEFT_CENTER,
                        &node.subtitle,
                        FontId::proportional(9.5),
                        sub_col,
                    );
                }

                let (st_label, st_col) = if node.online {
                    let ms = node.latency_ms.unwrap_or(0);
                    (format!("● ONLINE · {ms}ms"), EMERALD)
                } else {
                    ("● OFFLINE".into(), ROSE)
                };
                painter.text(
                    Pos2::new(rect.left() + 10.0, rect.bottom() - 11.0),
                    Align2::LEFT_CENTER,
                    st_label,
                    FontId::proportional(9.5),
                    if matches_filter { st_col } else { sub_col },
                );
            }

            // Martxan dauden VirtualBox VM-ak beren gune propioan txartel oso gisa erakutsi (elkar zapaldu gabe)
            if has_running_vms {
                let z3 = Rect::from_min_max(
                    Pos2::new(canvas_rect.left() + 8.0, z2_bottom + 12.0),
                    Pos2::new(canvas_rect.right() - 8.0, canvas_rect.bottom() - 4.0),
                );
                draw_zone(
                    &painter,
                    z3,
                    "VIRTUALBOX MAKINA BIRTUALAK (ADMIN PORTATILA · MARTXAN DAUDENAK)",
                    EMERALD,
                );

                let count = running_vms.len().max(1);
                let gap = 12.0_f32;
                let inner_w = z3.width() - 24.0;
                let card_w = ((inner_w - gap * (count as f32 - 1.0)) / count as f32).max(160.0);
                let card_h = 68.0_f32;
                let start_y = z3.top() + 26.0;

                for (idx, vm) in running_vms.iter().enumerate() {
                    let x = z3.left() + 12.0 + idx as f32 * (card_w + gap);
                    let card = Rect::from_min_size(Pos2::new(x, start_y), Vec2::new(card_w, card_h));

                    let (icon_id, accent) = match vm.name.as_str() {
                        "Erronka-OPNsense" => ("opnsense", AMBER),
                        "Erronka-WinServer2025" => ("win_server", CYAN),
                        "Erronka-Ubuntu" => ("ubuntu_dmz", AMBER),
                        _ => ("win11_vm", CYAN),
                    };

                    painter.rect(
                        card,
                        Rounding::same(8.0),
                        Color32::from_rgb(18, 24, 34),
                        Stroke::new(1.3_f32, accent),
                    );
                    draw_node_icon(&painter, icon_id, Pos2::new(card.left() + 18.0, card.top() + 19.0), accent);

                    painter.text(
                        Pos2::new(card.left() + 34.0, card.top() + 14.0),
                        Align2::LEFT_CENTER,
                        &vm.name,
                        FontId::proportional(11.5),
                        Color32::from_rgb(248, 250, 252),
                    );
                    painter.text(
                        Pos2::new(card.left() + 34.0, card.top() + 29.0),
                        Align2::LEFT_CENTER,
                        &vm.os,
                        FontId::proportional(10.0),
                        GOLD,
                    );
                    painter.text(
                        Pos2::new(card.left() + 10.0, card.bottom() - 12.0),
                        Align2::LEFT_CENTER,
                        "● MARTXAN (VirtualBox)",
                        FontId::proportional(9.5),
                        EMERALD,
                    );
                }
            }
        });

    ui.add_space(12.0);

    // Selected Node Inspector + Direct Remote Controls (SSH, RDP, WebGUI, Ping)
    if let Some(selected) = nodes.iter().find(|n| n.id == view.selected_node_id) {
        draw_node_inspector(ui, ctx, p, state, rt, selected, view, &ping_out);
    }
}

pub fn draw_virtual_lab_topology_tab(
    ui: &mut egui::Ui,
    ctx: &Context,
    p: Palette,
    state: &SharedState,
    rt: &Handle,
    view: &mut TopologyViewState,
) {
    let (nodes, last_scan, ping_out, mysql_online, api_online, host_wifi, vbox_vms) = state
        .read()
        .map(|g| {
            let mysql = g
                .ports
                .iter()
                .any(|pt| pt.id == "virt_mysql_db" && pt.online)
                || g.virtual_lab_nodes
                    .iter()
                    .any(|n| n.id == "v_win_server" && n.online);
            let api = g
                .ports
                .iter()
                .any(|pt| pt.id == "virt_rest_api" && pt.online)
                || g.virtual_lab_nodes
                    .iter()
                    .any(|n| n.id == "v_ubuntu_dmz" && n.online);
            (
                g.virtual_lab_nodes.clone(),
                g.lab_last_scan.clone(),
                g.lab_ping_output.clone(),
                mysql,
                api,
                g.host_wifi.clone(),
                g.vbox_vms.clone(),
            )
        })
        .unwrap_or_default();

    let vm_running_count = vbox_vms.iter().filter(|v| v.running).count();
    let vm_total_count = vbox_vms.len().max(4);
    let online_nodes = nodes.iter().filter(|n| n.online).count();
    let total_nodes = nodes.len();

    // Header bar
    ui.horizontal(|ui| {
        ui.vertical(|ui| {
            ui.horizontal(|ui| {
                ui.label(
                    RichText::new("Laborategi Birtuala — VirtualBox Topologia Interaktiboa")
                        .size(16.0)
                        .strong()
                        .color(p.text_primary),
                );
                let (badge_txt, badge_col) = if vm_running_count > 0 {
                    (format!("● VM-AK MARTXAN ({vm_running_count}/{vm_total_count})"), EMERALD)
                } else {
                    ("● VM-AK ITZALITA".into(), AMBER)
                };
                Frame::none()
                    .fill(p.pill_bg)
                    .stroke(Stroke::new(1.0_f32, badge_col))
                    .rounding(Rounding::same(12.0))
                    .inner_margin(Margin::symmetric(8.0, 2.0))
                    .show(ui, |ui| {
                        ui.label(RichText::new(badge_txt).size(10.5).strong().color(badge_col));
                    });

                let wifi_badge = if host_wifi.connected {
                    format!("● WIFI: {} ({})", host_wifi.ssid, host_wifi.ip)
                } else {
                    format!("● SARE NAGUSIA ({})", host_wifi.ip)
                };
                let wifi_col = if host_wifi.connected { CYAN } else { AMBER };
                Frame::none()
                    .fill(Color32::from_rgba_unmultiplied(56, 189, 248, 25))
                    .stroke(Stroke::new(1.0_f32, wifi_col))
                    .rounding(Rounding::same(12.0))
                    .inner_margin(Margin::symmetric(8.0, 2.0))
                    .show(ui, |ui| {
                        ui.label(RichText::new(wifi_badge).size(10.5).strong().color(wifi_col));
                    });
            });
            ui.label(
                RichText::new(format!(
                    "Ostalariaren Wi-Fi sare nagusia eta VirtualBox VM-en egitura (NAT / intlan / intdmz) · Azken eskanerra: {last_scan}"
                ))
                .size(11.5)
                .color(p.text_muted),
            );
        });

        ui.with_layout(Layout::right_to_left(Align::Center), |ui| {
            if ui
                .add(
                    egui::Button::new(RichText::new("Eskaneatu Orain").color(Color32::WHITE))
                        .fill(BURGUNDY)
                        .rounding(Rounding::same(8.0)),
                )
                .clicked()
            {
                let st = state.clone();
                rt.spawn(async move {
                    refresh_lab_topology(st).await;
                });
            }
        });
    });

    ui.add_space(10.0);

    let v_win11_short = nodes
        .iter()
        .find(|n| n.id == "v_win11_vm")
        .and_then(|n| n.ip.strip_prefix("192.168."))
        .map(|s| format!("intlan · .{s}"))
        .unwrap_or_else(|| "intlan · DHCP".into());

    let links: &[(&str, &str, &str, &str, Color32, f32)] = &[
        ("v_internet", "v_host_wifi", "ISP · WAN", "WAN", EMERALD, 0.0),
        ("v_host_wifi", "v_vbox_switch", "VBox NAT Bridge", "NAT", EMERALD, 0.0),
        ("v_opnsense", "v_vbox_switch", "em0 WAN · NAT", "WAN", EMERALD, -22.0),
        ("v_opnsense", "v_vbox_switch", "em1 intlan · .10.1", "intlan", CYAN, 0.0),
        ("v_opnsense", "v_vbox_switch", "em2 intdmz · .20.1", "intdmz", AMBER, 22.0),
        ("v_vbox_switch", "v_win_server", "intlan · .10.5", "intlan", CYAN, 0.0),
        ("v_vbox_switch", "v_ubuntu_dmz", "intdmz · .20.5", "intdmz", AMBER, 0.0),
        ("v_win_server", "v_ubuntu_dmz", "API :5050 -> MySQL :3306", "intdmz", EMERALD, 0.0),
        ("v_vbox_switch", "v_admin_laptop", "Host NAT (:5001)", "NAT", PURPLE, 0.0),
        ("v_vbox_switch", "v_win11_vm", v_win11_short.as_str(), "intlan", CYAN, 0.0),
    ];

    let active_links = links
        .iter()
        .filter(|(a, b, _, _, _, _)| {
            nodes.iter().any(|n| n.id == *a && n.online)
                && nodes.iter().any(|n| n.id == *b && n.online)
        })
        .count();

    ui.columns(4, |cols| {
        kpi_box(
            &mut cols[0],
            p,
            "MAKINA BIRTUALAK ONLINE",
            &format!("{online_nodes} / {total_nodes}"),
            if vm_running_count > 0 { EMERALD } else { AMBER },
        );
        kpi_box(
            &mut cols[1],
            p,
            "SARE BIRTUAL LOTURAK",
            &format!("{active_links} / {}", links.len()),
            CYAN,
        );
        kpi_box(
            &mut cols[2],
            p,
            "VM API (:5051) -> MYSQL (:3309)",
            if api_online && mysql_online {
                "KONEKTATUTA"
            } else {
                "ZAIN / OFFLINE"
            },
            if api_online && mysql_online { EMERALD } else { AMBER },
        );
        let wifi_kpi = if host_wifi.connected {
            format!("{} ({})", host_wifi.ssid, host_wifi.signal)
        } else {
            "DESKONEKTATUTA".into()
        };
        kpi_box(
            &mut cols[3],
            p,
            "SARE NAGUSIA (WIFI)",
            &wifi_kpi,
            if host_wifi.connected { EMERALD } else { ROSE },
        );
    });

    ui.add_space(10.0);

    // Virtual Network Filter Bar
    ui.horizontal(|ui| {
        ui.label(RichText::new("Iragazi Sare Birtuala:").size(12.0).color(p.text_muted));
        for (flt, label, col) in [
            (VlanFilter::All, "Guztiak", p.text_primary),
            (VlanFilter::IntLan, "● intlan (LAN)", CYAN),
            (VlanFilter::IntDmz, "● intdmz (DMZ)", AMBER),
            (VlanFilter::Wifi, "● Host Wi-Fi", CYAN),
            (VlanFilter::Nat, "● VBox NAT", PURPLE),
        ] {
            let active = view.filter == flt;
            let btn = egui::Button::new(RichText::new(label).size(11.5).color(if active {
                Color32::WHITE
            } else {
                col
            }))
            .fill(if active { BURGUNDY } else { p.pill_bg })
            .rounding(Rounding::same(14.0));
            if ui.add(btn).clicked() {
                view.filter = flt;
            }
        }
    });

    ui.add_space(10.0);

    // Interactive GPU Virtual Topology Canvas
    Frame::none()
        .fill(Color32::from_rgb(13, 17, 23))
        .stroke(Stroke::new(1.0_f32, p.card_border))
        .rounding(Rounding::same(12.0))
        .inner_margin(Margin::same(12.0))
        .show(ui, |ui| {
            let desired_width = ui.available_width().max(840.0);
            let desired_height = 460.0_f32;
            let (canvas_rect, _) =
                ui.allocate_exact_size(Vec2::new(desired_width, desired_height), Sense::hover());

            let painter = ui.painter_at(canvas_rect);
            let t = ctx.input(|i| i.time) as f32;

            let z0 = Rect::from_min_max(
                Pos2::new(canvas_rect.left() + 8.0, canvas_rect.top() + 4.0),
                Pos2::new(canvas_rect.right() - 8.0, canvas_rect.top() + 92.0),
            );
            let z1 = Rect::from_min_max(
                Pos2::new(canvas_rect.left() + 8.0, canvas_rect.top() + 104.0),
                Pos2::new(canvas_rect.right() - 8.0, canvas_rect.top() + 292.0),
            );
            let z2 = Rect::from_min_max(
                Pos2::new(canvas_rect.left() + 8.0, canvas_rect.top() + 304.0),
                Pos2::new(canvas_rect.right() - 8.0, canvas_rect.bottom() - 4.0),
            );

            let wifi_title = if host_wifi.connected {
                format!(
                    "SARE NAGUSIA · ORDENAGAILUAREN WIFI-A ETA INTERNET (WAN · {} · {})",
                    host_wifi.ssid, host_wifi.ip
                )
            } else {
                "SARE NAGUSIA · ORDENAGAILUAREN WIFI-A ETA INTERNET (WAN)".into()
            };
            draw_zone(&painter, z0, &wifi_title, EMERALD);
            draw_zone(
                &painter,
                z1,
                "VIRTUALBOX SARE BIRTUALA (ERRONKA-OPNSENSE + VBOX SWITCH + ZERBITZARI VM-AK)",
                AMBER,
            );
            draw_zone(
                &painter,
                z2,
                "OSTALARIA ETA BEZERO BIRTUALAK (ADMIN PORTATILA + ERRONKA-WINDOWS11-PRO)",
                CYAN,
            );

            let node_rects: Vec<(&str, Rect, Color32)> = vec![
                ("v_internet", rel_rect(z0, 0.10, 0.28, 0.24, 0.60), EMERALD),
                ("v_host_wifi", rel_rect(z0, 0.60, 0.28, 0.28, 0.60), CYAN),
                ("v_opnsense", rel_rect(z1, 0.02, 0.20, 0.23, 0.64), AMBER),
                ("v_vbox_switch", rel_rect(z1, 0.39, 0.30, 0.22, 0.44), PURPLE),
                ("v_win_server", rel_rect(z1, 0.74, 0.13, 0.24, 0.34), CYAN),
                ("v_ubuntu_dmz", rel_rect(z1, 0.74, 0.59, 0.24, 0.34), AMBER),
                ("v_admin_laptop", rel_rect(z2, 0.10, 0.24, 0.30, 0.58), CYAN),
                ("v_win11_vm", rel_rect(z2, 0.60, 0.24, 0.30, 0.58), CYAN),
            ];

            for (from_id, to_id, label, vlan_tag, base_color, y_off) in links {
                let Some((_, r_from, _)) = node_rects.iter().find(|(id, _, _)| id == from_id) else {
                    continue;
                };
                let Some((_, r_to, _)) = node_rects.iter().find(|(id, _, _)| id == to_id) else {
                    continue;
                };

                let from_on = nodes.iter().any(|n| n.id == *from_id && n.online);
                let to_on = nodes.iter().any(|n| n.id == *to_id && n.online);
                let both_on = from_on && to_on;

                let matches_filter = view
                    .filter
                    .tag()
                    .map(|tg| tg == *vlan_tag)
                    .unwrap_or(true);

                let alpha = if matches_filter { 220 } else { 45 };
                let line_col = if both_on {
                    Color32::from_rgba_unmultiplied(
                        base_color.r(),
                        base_color.g(),
                        base_color.b(),
                        alpha,
                    )
                } else {
                    Color32::from_rgba_unmultiplied(
                        120,
                        125,
                        140,
                        if matches_filter { 130 } else { 35 },
                    )
                };

                let (mut p1, mut p2) = edge_points(*r_from, *r_to);
                p1.y += *y_off;
                p2.y += *y_off;

                let delta = p2 - p1;
                let dist = delta.length().max(1.0);
                let dir = delta / dist;
                let dash_len = 10.0_f32;
                let gap_len = 7.0_f32;
                let step = dash_len + gap_len;
                let offset = if both_on { (t * 38.0) % step } else { 0.0 };

                let mut d = -step + offset;
                while d < dist {
                    let s0 = d.max(0.0);
                    let s1 = (d + dash_len).min(dist);
                    if s1 > s0 {
                        painter.line_segment(
                            [p1 + dir * s0, p1 + dir * s1],
                            Stroke::new(if both_on { 2.3_f32 } else { 1.3_f32 }, line_col),
                        );
                    }
                    d += step;
                }

                if both_on && matches_filter {
                    let frac = (t * 0.55) % 1.0;
                    let pulse_pos = Pos2::new(
                        p1.x + (p2.x - p1.x) * frac,
                        p1.y + (p2.y - p1.y) * frac,
                    );
                    let glow = Color32::from_rgba_unmultiplied(
                        base_color.r(),
                        base_color.g(),
                        base_color.b(),
                        90,
                    );
                    painter.circle_filled(pulse_pos, 7.0, glow);
                    painter.circle_filled(pulse_pos, 3.6, *base_color);
                }

                if matches_filter {
                    let mid = Pos2::new((p1.x + p2.x) * 0.5, (p1.y + p2.y) * 0.5);
                    let pill_w = (label.len() as f32 * 5.6 + 14.0).clamp(62.0, 146.0);
                    let pill = Rect::from_center_size(mid, Vec2::new(pill_w, 17.0));
                    painter.rect(
                        pill,
                        Rounding::same(5.0),
                        Color32::from_rgb(17, 22, 30),
                        Stroke::new(1.0_f32, line_col),
                    );
                    painter.text(
                        mid,
                        Align2::CENTER_CENTER,
                        *label,
                        FontId::proportional(9.0),
                        Color32::from_rgb(226, 232, 240),
                    );
                }
            }

            for (id, rect, accent) in &node_rects {
                let Some(node) = nodes.iter().find(|n| n.id == *id) else {
                    continue;
                };
                let matches_filter = view
                    .filter
                    .tag()
                    .map(|tg| node.vlan_tags.iter().any(|t| t == tg))
                    .unwrap_or(true);

                let resp = ui.interact(*rect, ui.id().with(*id), Sense::click());
                if resp.clicked() {
                    view.selected_node_id = node.id.clone();
                    view.custom_ping_host = node
                        .ip
                        .split(':')
                        .next()
                        .unwrap_or("127.0.0.1")
                        .trim()
                        .to_string();
                    view.action_feedback = None;
                }

                let is_selected = view.selected_node_id == node.id;
                let border_col = if is_selected {
                    GOLD
                } else if resp.hovered() {
                    Color32::WHITE
                } else if !matches_filter {
                    Color32::from_rgb(45, 52, 66)
                } else if node.online {
                    *accent
                } else {
                    Color32::from_rgb(80, 86, 102)
                };

                let bg_col = if is_selected {
                    Color32::from_rgb(30, 36, 48)
                } else {
                    Color32::from_rgb(20, 25, 34)
                };

                painter.rect(
                    *rect,
                    Rounding::same(9.0),
                    bg_col,
                    Stroke::new(if is_selected { 2.2_f32 } else { 1.3_f32 }, border_col),
                );

                draw_node_icon(
                    &painter,
                    &node.id,
                    Pos2::new(rect.left() + 18.0, rect.top() + 18.0),
                    if node.online { *accent } else { Color32::GRAY },
                );

                let text_col = if matches_filter {
                    Color32::from_rgb(244, 244, 246)
                } else {
                    Color32::from_rgb(110, 118, 130)
                };

                painter.text(
                    Pos2::new(rect.left() + 34.0, rect.top() + 13.0),
                    Align2::LEFT_CENTER,
                    &node.name,
                    FontId::proportional(11.5),
                    text_col,
                );
                painter.text(
                    Pos2::new(rect.left() + 34.0, rect.top() + 27.0),
                    Align2::LEFT_CENTER,
                    &node.ip,
                    FontId::monospace(10.0),
                    if matches_filter { GOLD } else { Color32::GRAY },
                );
                if rect.height() > 64.0 {
                    painter.text(
                        Pos2::new(rect.left() + 10.0, rect.top() + 44.0),
                        Align2::LEFT_CENTER,
                        &node.subtitle,
                        FontId::proportional(9.5),
                        Color32::from_rgb(148, 163, 184),
                    );
                }

                let (st_text, st_col) = if node.online {
                    let lat = node
                        .latency_ms
                        .map(|ms| format!("● ONLINE · {ms}ms"))
                        .unwrap_or_else(|| "● ONLINE".into());
                    (lat, EMERALD)
                } else {
                    ("● OFFLINE".into(), ROSE)
                };
                painter.text(
                    Pos2::new(rect.left() + 10.0, rect.bottom() - 10.0),
                    Align2::LEFT_CENTER,
                    st_text,
                    FontId::proportional(9.5),
                    st_col,
                );
            }
        });

    ui.add_space(12.0);

    if let Some(selected) = nodes.iter().find(|n| n.id == view.selected_node_id) {
        draw_node_inspector(ui, ctx, p, state, rt, selected, view, &ping_out);
    }
}

fn draw_node_inspector(
    ui: &mut egui::Ui,
    ctx: &Context,
    p: Palette,
    state: &SharedState,
    rt: &Handle,
    node: &LabNode,
    view: &mut TopologyViewState,
    ping_out: &str,
) {
    Frame::none()
        .fill(p.card_bg)
        .stroke(Stroke::new(1.2_f32, GOLD))
        .rounding(Rounding::same(12.0))
        .inner_margin(Margin::same(16.0))
        .show(ui, |ui| {
            ui.horizontal(|ui| {
                let st_col = if node.online { EMERALD } else { ROSE };
                ui.label(RichText::new("●").color(st_col).size(15.0));
                ui.label(
                    RichText::new(format!("{} ({})", node.name, node.ip))
                        .size(15.0)
                        .strong()
                        .color(p.text_primary),
                );
                ui.label(RichText::new(&node.subtitle).size(12.0).color(p.text_muted));
            });

            ui.add_space(10.0);

            ui.horizontal_wrapped(|ui| {
                if let Some(ref ssh) = node.ssh_target {
                    if ui
                        .add(
                            egui::Button::new(
                                RichText::new(format!("SSH Terminala ({ssh})")).color(Color32::WHITE),
                            )
                            .fill(BURGUNDY)
                            .rounding(Rounding::same(8.0)),
                        )
                        .clicked()
                    {
                        match launch_ssh_for_node(state, &node.id) {
                            Ok(m) => view.action_feedback = Some((m, true)),
                            Err(e) => view.action_feedback = Some((e, false)),
                        }
                    }
                }

                if let Some(ref rdp) = node.rdp_target {
                    if ui
                        .add(
                            egui::Button::new(
                                RichText::new(format!("Control Remoto / RDP ({rdp})"))
                                    .color(Color32::WHITE),
                            )
                            .fill(Color32::from_rgb(3, 105, 161))
                            .rounding(Rounding::same(8.0)),
                        )
                        .clicked()
                    {
                        match launch_rdp_for_node(state, &node.id) {
                            Ok(m) => view.action_feedback = Some((m, true)),
                            Err(e) => view.action_feedback = Some((e, false)),
                        }
                    }
                }

                if let Some(ref url) = node.web_url {
                    if ui
                        .add(
                            egui::Button::new(
                                RichText::new(format!("WebGUI ({url})")).color(Color32::WHITE),
                            )
                            .fill(Color32::from_rgb(21, 128, 61))
                            .rounding(Rounding::same(8.0)),
                        )
                        .clicked()
                    {
                        if let Ok(mut g) = state.write() {
                            g.push_audit("WebGUI", format!("WebGUI ireki da: {url}"));
                        }
                        ctx.open_url(egui::OpenUrl::new_tab(url));
                    }
                }

                if node.id == "ubuntu_dmz" || node.id == "v_ubuntu_dmz" {
                    let api_url = if node.id == "v_ubuntu_dmz" {
                        "http://127.0.0.1:5051/swagger"
                    } else {
                        "http://192.168.20.5:5050/swagger"
                    };
                    let btn_txt = if node.id == "v_ubuntu_dmz" {
                        "API Swagger (:5051)"
                    } else {
                        "API /health (:5050)"
                    };
                    if ui
                        .add(
                            egui::Button::new(
                                RichText::new(btn_txt).color(Color32::WHITE),
                            )
                            .fill(Color32::from_rgb(14, 116, 144))
                            .rounding(Rounding::same(8.0)),
                        )
                        .clicked()
                    {
                        ctx.open_url(egui::OpenUrl::new_tab(api_url));
                    }
                }

                // VirtualBox VM kontrol zuzenak (Piztu Headless / Itzali ACPI)
                if let Some(vm_name) = vm_name_for_node(&node.id) {
                    let (vbox_avail, vbox_busy, vm_running) = state
                        .read()
                        .map(|g| {
                            let run = g
                                .vbox_vms
                                .iter()
                                .any(|v| v.name == vm_name && v.running);
                            (g.vbox_available, g.vbox_busy, run)
                        })
                        .unwrap_or((false, false, false));

                    if vbox_avail {
                        ui.add_enabled_ui(!vbox_busy, |ui| {
                            if vm_running {
                                if ui
                                    .add(
                                        egui::Button::new(
                                            RichText::new("Itzali VM (ACPI)").color(Color32::WHITE),
                                        )
                                        .fill(ROSE)
                                        .rounding(Rounding::same(8.0)),
                                    )
                                    .clicked()
                                {
                                    let st = state.clone();
                                    let vm = vm_name.to_string();
                                    view.action_feedback =
                                        Some((format!("{vm} itzaltzen (ACPI)..."), true));
                                    rt.spawn(async move {
                                        let _ = vbox_vm_action(st.clone(), &vm, "stop").await;
                                        refresh_lab_topology(st).await;
                                    });
                                }
                            } else if ui
                                .add(
                                    egui::Button::new(
                                        RichText::new("Piztu VM (Headless)")
                                            .color(Color32::WHITE),
                                    )
                                    .fill(EMERALD)
                                    .rounding(Rounding::same(8.0)),
                                )
                                .clicked()
                            {
                                let st = state.clone();
                                let vm = vm_name.to_string();
                                view.action_feedback =
                                    Some((format!("{vm} pizten (Headless)..."), true));
                                rt.spawn(async move {
                                    let _ = vbox_vm_action(st.clone(), &vm, "start-headless").await;
                                    refresh_lab_topology(st).await;
                                });
                            }
                        });
                    }
                }

                if node.ssh_target.is_none() && node.rdp_target.is_none() && node.web_url.is_none()
                {
                    ui.label(
                        RichText::new("Ekipo honek ez du SSH/RDP/WebGUI sarbiderik (Ping erabili)")
                            .size(11.5)
                            .color(p.text_muted),
                    );
                }

                ui.add_space(8.0);
                ui.add(
                    egui::TextEdit::singleline(&mut view.custom_ping_host)
                        .hint_text("IP edo ostalaria...")
                        .desired_width(140.0),
                );
                if ui.button("Ping Proba").clicked() {
                    let st = state.clone();
                    let host = view.custom_ping_host.trim().to_string();
                    rt.spawn(async move {
                        let _ = run_ping_tool(st, &host).await;
                    });
                }
            });

            if let Some((ref msg, ok)) = view.action_feedback {
                ui.add_space(6.0);
                ui.label(
                    RichText::new(msg)
                        .size(12.0)
                        .color(if ok { EMERALD } else { ROSE }),
                );
            }

            if !ping_out.is_empty() {
                if node.id == "ubuntu_dmz" || node.id == "v_ubuntu_dmz" {
                    let api_url = if node.id == "v_ubuntu_dmz" {
                        "http://127.0.0.1:5051/swagger"
                    } else {
                        "http://192.168.20.5:5050/swagger"
                    };
                    let btn_txt = if node.id == "v_ubuntu_dmz" {
                        "API Swagger (:5051)"
                    } else {
                        "API /health (:5050)"
                    };
                    if ui
                        .add(
                            egui::Button::new(
                                RichText::new(btn_txt).color(Color32::WHITE),
                            )
                            .fill(Color32::from_rgb(14, 116, 144))
                            .rounding(Rounding::same(8.0)),
                        )
                        .clicked()
                    {
                        ctx.open_url(egui::OpenUrl::new_tab(api_url));
                    }
                }

                // VirtualBox VM kontrol zuzenak (Piztu Headless / Itzali ACPI)
                if let Some(vm_name) = vm_name_for_node(&node.id) {
                    let (vbox_avail, vbox_busy, vm_running) = state
                        .read()
                        .map(|g| {
                            let run = g
                                .vbox_vms
                                .iter()
                                .any(|v| v.name == vm_name && v.running);
                            (g.vbox_available, g.vbox_busy, run)
                        })
                        .unwrap_or((false, false, false));

                    if vbox_avail {
                        ui.add_enabled_ui(!vbox_busy, |ui| {
                            if vm_running {
                                if ui
                                    .add(
                                        egui::Button::new(
                                            RichText::new("Itzali VM (ACPI)").color(Color32::WHITE),
                                        )
                                        .fill(ROSE)
                                        .rounding(Rounding::same(8.0)),
                                    )
                                    .clicked()
                                {
                                    let st = state.clone();
                                    let vm = vm_name.to_string();
                                    view.action_feedback =
                                        Some((format!("{vm} itzaltzen (ACPI)..."), true));
                                    rt.spawn(async move {
                                        let _ = vbox_vm_action(st.clone(), &vm, "stop").await;
                                        refresh_lab_topology(st).await;
                                    });
                                }
                            } else if ui
                                .add(
                                    egui::Button::new(
                                        RichText::new("Piztu VM (Headless)")
                                            .color(Color32::WHITE),
                                    )
                                    .fill(EMERALD)
                                    .rounding(Rounding::same(8.0)),
                                )
                                .clicked()
                            {
                                let st = state.clone();
                                let vm = vm_name.to_string();
                                view.action_feedback =
                                    Some((format!("{vm} pizten (Headless)..."), true));
                                rt.spawn(async move {
                                    let _ = vbox_vm_action(st.clone(), &vm, "start-headless").await;
                                    refresh_lab_topology(st).await;
                                });
                            }
                        });
                    }
                }

                if node.ssh_target.is_none() && node.rdp_target.is_none() && node.web_url.is_none()
                {
                    ui.label(
                        RichText::new("Ekipo honek ez du SSH/RDP/WebGUI sarbiderik (Ping erabili)")
                            .size(11.5)
                            .color(p.text_muted),
                    );
                }

                ui.add_space(8.0);
                Frame::none()
                    .fill(Color32::from_rgb(12, 15, 20))
                    .stroke(Stroke::new(1.0_f32, p.card_border))
                    .rounding(Rounding::same(8.0))
                    .inner_margin(Margin::same(10.0))
                    .show(ui, |ui| {
                        ScrollArea::vertical().max_height(110.0).show(ui, |ui| {
                            ui.label(
                                RichText::new(ping_out)
                                    .monospace()
                                    .size(11.0)
                                    .color(Color32::from_rgb(203, 213, 225)),
                            );
                        });
                    });
            }

            // Ekipoaren zerbitzu guztiak eta sarbide azkarreko estekak
            let services = node_services_catalog(&node.id);
            if !services.is_empty() {
                ui.add_space(10.0);
                ui.label(
                    RichText::new("EKIPOAREN ZERBITZUAK ETA SARBIDE AZKARRA:")
                        .size(11.0)
                        .strong()
                        .color(GOLD),
                );
                ui.add_space(6.0);
                for row in services.chunks(3) {
                    ui.columns(3, |cols| {
                        for (idx, (svc_name, svc_port, svc_url)) in row.iter().enumerate() {
                            Frame::none()
                                .fill(p.pill_bg)
                                .stroke(Stroke::new(1.0_f32, p.card_border))
                                .rounding(Rounding::same(8.0))
                                .inner_margin(Margin::symmetric(10.0, 6.0))
                                .show(&mut cols[idx], |ui| {
                                    ui.horizontal(|ui| {
                                        ui.label(RichText::new("●").color(EMERALD).size(10.5));
                                        ui.label(
                                            RichText::new(*svc_name)
                                                .size(11.5)
                                                .strong()
                                                .color(p.text_primary),
                                        );
                                        if !svc_port.is_empty() {
                                            ui.label(
                                                RichText::new(*svc_port)
                                                    .monospace()
                                                    .size(10.5)
                                                    .color(p.text_muted),
                                            );
                                        }
                                        if let Some(url) = svc_url {
                                            ui.with_layout(
                                                Layout::right_to_left(Align::Center),
                                                |ui| {
                                                    if ui
                                                        .add(
                                                            egui::Button::new(
                                                                RichText::new("Ireki")
                                                                    .size(10.5)
                                                                    .color(Color32::WHITE),
                                                            )
                                                            .fill(BURGUNDY)
                                                            .rounding(Rounding::same(6.0)),
                                                        )
                                                        .on_hover_text(*url)
                                                        .clicked()
                                                    {
                                                        ctx.open_url(egui::OpenUrl::new_tab(*url));
                                                    }
                                                },
                                            );
                                        }
                                    });
                                });
                        }
                    });
                    ui.add_space(6.0);
                }
            }
        });
}

fn node_services_catalog(node_id: &str) -> Vec<(&'static str, &'static str, Option<&'static str>)> {
    match node_id {
        "v_win_server" => vec![
            ("IIS Barne Intraneta", "127.0.0.1:8090", Some("http://127.0.0.1:8090/")),
            ("MySQL 8.4 (jatetxea_db)", "127.0.0.1:3309", None),
            ("Active Directory DS / LDAP", ":389 / :88", None),
            ("DNS (jatetxea.local)", ":53", None),
            ("DHCP (192.168.10.10–254)", ":67", None),
            ("SMB Sare-karpeta (ABE)", ":445 (Z:\\)", None),
            ("Control Remoto (RDP)", "127.0.0.1:3391", None),
            ("OpenSSH (VBox NAT)", "127.0.0.1:2232", None),
            ("Windows Defender + GPO", "Aktibo", None),
        ],
        "v_ubuntu_dmz" => vec![
            ("Web Bezero Publikoa (PHP)", ":8088", Some("http://127.0.0.1:8088/")),
            ("REST API Swagger (.NET 10)", ":5051", Some("http://127.0.0.1:5051/swagger")),
            ("Odoo 17 ERP", ":8069", Some("http://127.0.0.1:8069/")),
            ("phpMyAdmin (MySQL UI)", ":8081", Some("http://127.0.0.1:8081/")),
            ("Adminer (PostgreSQL UI)", ":8082", Some("http://127.0.0.1:8082/")),
            ("TCP Txat Zerbitzaria", ":5555", None),
            ("OpenSSH (VBox NAT)", "127.0.0.1:2230", None),
        ],
        "v_opnsense" => vec![
            ("OPNsense WebGUI (NAT)", "127.0.0.1:8443", Some("http://127.0.0.1:8443")),
            ("OpenSSH (VBox NAT)", "127.0.0.1:2231", None),
            ("PF Suebakia", "WAN / intlan / intdmz", None),
        ],
        "v_admin_laptop" => vec![
            ("IT Kontrol Zentrala (Rust)", ":5001", Some("http://localhost:5001")),
            ("IT Kontrol Zentrala (.NET)", ":5000", Some("http://localhost:5000")),
            ("Sukaldea KDS TV (Docker)", ":8086", Some("http://localhost:8086")),
        ],
        "v_win11_vm" => vec![
            ("OpenSSH (VBox NAT)", "127.0.0.1:2222", None),
            ("RDP Control Remoto", "127.0.0.1:3392", None),
            ("Bridge Wi-Fi / intlan", "AD + Apps", None),
        ],
        "v_host_wifi" => vec![
            ("Ostalariaren Wi-Fi Sarea", "DHCP / WAN", None),
            ("VirtualBox NAT & Bridge", "VM Irteera", None),
        ],
        "v_vbox_switch" => vec![
            ("intlan (Barne Sarea)", "192.168.10.0/24", None),
            ("intdmz (DMZ Sarea)", "192.168.20.0/24", None),
            ("NAT Port Forwarding", "127.0.0.1:*", None),
        ],
        "win_server" => vec![
            ("IIS Barne Intraneta", "192.168.10.5:80", Some("http://192.168.10.5/")),
            ("MySQL 8.4 (jatetxea_db)", ":3306", None),
            ("Active Directory DS / LDAP", ":389 / :88", None),
            ("DNS (jatetxea.local)", ":53", None),
            ("DHCP (192.168.10.10–254)", ":67", None),
            ("SMB Sare-karpeta (ABE)", ":445 (Z:\\)", None),
            ("Control Remoto (RDP)", ":3389", None),
            ("OpenSSH Zerbitzaria", ":22", None),
            ("Windows Defender + GPO", "Aktibo", None),
        ],
        "ubuntu_dmz" => vec![
            ("Web Bezero Publikoa (PHP)", ":80", Some("http://192.168.20.5/")),
            ("REST API (.NET 10)", ":5050", Some("http://192.168.20.5:5050/")),
            ("Swagger API Docs", ":5050", Some("http://192.168.20.5:5050/swagger")),
            ("Odoo 17 ERP", ":8069", Some("http://192.168.20.5:8069/")),
            ("phpMyAdmin (MySQL UI)", ":8081", Some("http://192.168.20.5:8081/")),
            ("Adminer (Odoo PostgreSQL)", ":8082", Some("http://192.168.20.5:8082/")),
            ("TCP Txat Zerbitzaria (Java)", ":5555", None),
            ("OpenSSH Zerbitzaria", ":22", None),
        ],
        "opnsense" => vec![
            ("OPNsense WebGUI (LAN)", "192.168.10.1:443", Some("https://192.168.10.1")),
            ("OPNsense WebGUI (DMZ)", "192.168.20.1:443", Some("https://192.168.20.1")),
            ("Unbound DNS", ":53", None),
            ("PF Zero-Trust Suebakia", "WAN/LAN/DMZ", None),
            ("OpenSSH", ":22", None),
        ],
        "admin_laptop" => vec![
            ("IT Kontrol Zentrala (.NET)", ":5000", Some("http://localhost:5000")),
            ("IT Kontrol Zentrala (Rust)", ":5001", Some("http://localhost:5001")),
            ("Web PHP (Docker)", ":8085", Some("http://localhost:8085")),
            ("REST API Swagger (Docker)", ":5050", Some("http://localhost:5050/swagger")),
            ("Odoo 17 ERP (Docker)", ":8070", Some("http://localhost:8070")),
            ("phpMyAdmin (Docker)", ":8081", Some("http://localhost:8081")),
            ("Adminer Postgres (Docker)", ":8082", Some("http://localhost:8082")),
        ],
        "win11_vm" => vec![
            ("OpenSSH (VBox NAT)", ":2222", None),
            ("RDP Control Remoto", ":3392", None),
            ("AD Domeinua (jatetxea.local)", "GPO", None),
            ("TPV / KDS / BDS / Biltegia", "Apps", None),
        ],
        "rack_switch" => vec![
            ("Cisco SG200-50 WebGUI", ":80", Some("http://192.168.1.254")),
            ("VLAN 10 LAN (1–6)", "20UP", None),
            ("VLAN 20 DMZ (7–12)", "20UP", None),
            ("VLAN 30 WAN (13–18)", "Uplink", None),
            ("802.1Q Trunk (19–24)", "TRUNK", None),
        ],
        "desk_switch" => vec![
            ("Cisco SG200-50 WebGUI", ":80", Some("http://192.168.1.253")),
            ("802.1Q Trunk Uplink", "TRUNK", None),
            ("WiFi AP Uplink", "VLAN 10/20", None),
        ],
        "cisco_ap" => vec![
            ("Cisco AP WebGUI", ":80", Some("http://192.168.10.2")),
            ("WiFi 802.11 L2 Bridge", "SSID", None),
        ],
        _ => Vec::new(),
    }
}

fn kpi_box(ui: &mut egui::Ui, p: Palette, title: &str, value: &str, color: Color32) {
    Frame::none()
        .fill(p.card_bg)
        .stroke(Stroke::new(1.0_f32, p.card_border))
        .rounding(Rounding::same(10.0))
        .inner_margin(Margin::same(12.0))
        .show(ui, |ui| {
            ui.label(RichText::new(title).size(10.0).strong().color(p.text_muted));
            ui.add_space(4.0);
            ui.label(RichText::new(value).size(16.0).strong().color(color));
        });
}

fn draw_zone(painter: &egui::Painter, rect: Rect, title: &str, accent: Color32) {
    let border = Color32::from_rgba_unmultiplied(accent.r(), accent.g(), accent.b(), 110);
    let fill = Color32::from_rgba_unmultiplied(accent.r(), accent.g(), accent.b(), 10);
    painter.rect(rect, Rounding::same(10.0), fill, Stroke::new(1.0_f32, border));
    painter.text(
        Pos2::new(rect.left() + 12.0, rect.top() + 11.0),
        Align2::LEFT_CENTER,
        title,
        FontId::proportional(9.5),
        accent,
    );
}

pub fn draw_node_icon(painter: &egui::Painter, id: &str, c: Pos2, col: Color32) {
    let norm_id = match id {
        "v_internet" => "internet",
        "v_host_wifi" => "cisco_ap",
        "v_opnsense" => "opnsense",
        "v_vbox_switch" => "rack_switch",
        "v_win_server" => "win_server",
        "v_ubuntu_dmz" => "ubuntu_dmz",
        "v_admin_laptop" => "admin_laptop",
        "v_win11_vm" => "win11_vm",
        other => other,
    };
    let stroke = Stroke::new(1.5_f32, col);
    match norm_id {
        "internet" => {
            painter.circle_stroke(c, 8.0, stroke);
            painter.line_segment([Pos2::new(c.x - 8.0, c.y), Pos2::new(c.x + 8.0, c.y)], stroke);
            painter.line_segment([Pos2::new(c.x, c.y - 8.0), Pos2::new(c.x, c.y + 8.0)], stroke);
        }
        "goierri_gw" => {
            let r = Rect::from_center_size(c, Vec2::new(16.0, 10.0));
            painter.rect_stroke(r, Rounding::same(2.5), stroke);
            painter.circle_filled(Pos2::new(c.x - 4.0, c.y), 1.5, col);
            painter.circle_filled(Pos2::new(c.x + 1.0, c.y), 1.5, col);
            painter.line_segment([Pos2::new(c.x + 5.0, c.y - 5.0), Pos2::new(c.x + 5.0, c.y - 10.0)], stroke);
        }
        "opnsense" => {
            // OPNsense logo ofiziala (#D94F00)
            let opn = Color32::from_rgb(217, 79, 0);
            let s = Stroke::new(2.2_f32, opn);
            painter.line_segment([Pos2::new(c.x - 4.0, c.y - 8.0), Pos2::new(c.x + 4.0, c.y - 8.0)], s);
            painter.line_segment([Pos2::new(c.x + 4.0, c.y - 8.0), Pos2::new(c.x + 8.0, c.y - 4.0)], s);
            painter.line_segment([Pos2::new(c.x + 8.0, c.y - 4.0), Pos2::new(c.x + 8.0, c.y + 4.0)], s);
            painter.line_segment([Pos2::new(c.x + 4.0, c.y + 8.0), Pos2::new(c.x - 4.0, c.y + 8.0)], s);
            painter.line_segment([Pos2::new(c.x - 4.0, c.y + 8.0), Pos2::new(c.x - 8.0, c.y + 4.0)], s);
            painter.line_segment([Pos2::new(c.x - 8.0, c.y + 4.0), Pos2::new(c.x - 8.0, c.y - 4.0)], s);
            painter.rect_stroke(
                Rect::from_center_size(c, Vec2::new(6.5, 6.5)),
                Rounding::same(1.0),
                Stroke::new(1.5_f32, opn),
            );
        }
        "rack_switch" | "desk_switch" => {
            let r = Rect::from_center_size(c, Vec2::new(17.0, 11.0));
            painter.rect_stroke(r, Rounding::same(2.0), stroke);
            for dx in [-5.0_f32, -1.5, 2.0, 5.5] {
                painter.rect_filled(
                    Rect::from_center_size(Pos2::new(c.x + dx, c.y), Vec2::new(2.0, 4.0)),
                    Rounding::ZERO,
                    col,
                );
            }
        }
        "win_server" => {
            // Windows Server 2025 (#0078D4)
            let win_blue = Color32::from_rgb(0, 120, 212);
            for (dx, dy) in [(-4.0_f32, -4.0_f32), (4.0, -4.0), (-4.0, 4.0), (4.0, 4.0)] {
                painter.rect_filled(
                    Rect::from_center_size(Pos2::new(c.x + dx, c.y + dy), Vec2::new(6.2, 6.2)),
                    Rounding::same(0.8),
                    win_blue,
                );
            }
        }
        "win11_vm" => {
            // Windows 11 Pro (#38BDF8)
            let w11_blue = Color32::from_rgb(56, 189, 248);
            for (dx, dy) in [(-4.0_f32, -4.0_f32), (4.0, -4.0), (-4.0, 4.0), (4.0, 4.0)] {
                painter.rect_filled(
                    Rect::from_center_size(Pos2::new(c.x + dx, c.y + dy), Vec2::new(6.2, 6.2)),
                    Rounding::same(1.2),
                    w11_blue,
                );
            }
        }
        "ubuntu_dmz" => {
            // Ubuntu Circle of Friends (#E95420)
            let ubu = Color32::from_rgb(233, 84, 32);
            painter.circle_filled(c, 9.0, ubu);
            painter.circle_stroke(c, 4.5, Stroke::new(1.8_f32, Color32::WHITE));
            for (dx, dy) in [(-5.8_f32, 0.0_f32), (3.2, -5.0), (3.2, 5.0)] {
                painter.circle_filled(Pos2::new(c.x + dx, c.y + dy), 1.9, Color32::WHITE);
            }
        }
        "admin_laptop" => {
            let scr = Rect::from_center_size(Pos2::new(c.x, c.y - 2.0), Vec2::new(14.0, 9.0));
            painter.rect_stroke(scr, Rounding::same(1.5), stroke);
            painter.line_segment(
                [Pos2::new(c.x - 9.0, c.y + 5.0), Pos2::new(c.x + 9.0, c.y + 5.0)],
                Stroke::new(2.0_f32, col),
            );
        }
        "cisco_ap" => {
            painter.circle_filled(Pos2::new(c.x, c.y + 5.0), 2.2, col);
            painter.line_segment([Pos2::new(c.x - 4.0, c.y + 1.0), Pos2::new(c.x, c.y - 2.0)], stroke);
            painter.line_segment([Pos2::new(c.x, c.y - 2.0), Pos2::new(c.x + 4.0, c.y + 1.0)], stroke);
            painter.line_segment([Pos2::new(c.x - 7.0, c.y - 3.0), Pos2::new(c.x, c.y - 7.0)], stroke);
            painter.line_segment([Pos2::new(c.x, c.y - 7.0), Pos2::new(c.x + 7.0, c.y - 3.0)], stroke);
        }
        _ => {
            painter.circle_stroke(c, 7.0, stroke);
        }
    }
}

fn vm_name_for_node(node_id: &str) -> Option<&'static str> {
    match node_id {
        "opnsense" | "v_opnsense" => Some("Erronka-OPNsense"),
        "win_server" | "v_win_server" => Some("Erronka-WinServer2025"),
        "ubuntu_dmz" | "v_ubuntu_dmz" => Some("Erronka-Ubuntu"),
        "win11_vm" | "v_win11_vm" => Some("Erronka-Windows11-Pro"),
        _ => None,
    }
}

fn rel_rect(parent: Rect, x: f32, y: f32, w: f32, h: f32) -> Rect {
    let min = Pos2::new(
        parent.left() + parent.width() * x,
        parent.top() + parent.height() * y,
    );
    let size = Vec2::new(parent.width() * w, parent.height() * h);
    Rect::from_min_size(min, size)
}

fn edge_points(a: Rect, b: Rect) -> (Pos2, Pos2) {
    let dx = b.center().x - a.center().x;
    let dy = b.center().y - a.center().y;
    if dx.abs() > dy.abs() * 1.15 {
        if dx >= 0.0 {
            (a.right_center(), b.left_center())
        } else {
            (a.left_center(), b.right_center())
        }
    } else if dy >= 0.0 {
        (a.center_bottom(), b.center_top())
    } else {
        (a.center_top(), b.center_bottom())
    }
}
