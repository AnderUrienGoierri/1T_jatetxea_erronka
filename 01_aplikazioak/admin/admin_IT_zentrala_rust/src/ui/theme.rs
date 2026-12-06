use egui::{Color32, Context, Rounding, Stroke, Visuals};

pub const BURGUNDY: Color32 = Color32::from_rgb(136, 19, 55);
pub const CRIMSON: Color32 = Color32::from_rgb(190, 18, 60);
pub const GOLD: Color32 = Color32::from_rgb(212, 163, 89);
pub const EMERALD: Color32 = Color32::from_rgb(16, 185, 129);
pub const ROSE: Color32 = Color32::from_rgb(244, 63, 94);
pub const AMBER: Color32 = Color32::from_rgb(245, 158, 11);

#[derive(Clone, Copy)]
pub struct Palette {
    pub bg: Color32,
    pub sidebar_bg: Color32,
    pub card_bg: Color32,
    pub card_border: Color32,
    pub text_primary: Color32,
    pub text_muted: Color32,
    pub pill_bg: Color32,
}

impl Palette {
    pub fn for_mode(dark: bool) -> Self {
        if dark {
            Self {
                bg: Color32::from_rgb(20, 17, 20),
                sidebar_bg: Color32::from_rgb(26, 22, 26),
                card_bg: Color32::from_rgb(33, 28, 33),
                card_border: Color32::from_rgb(62, 50, 58),
                text_primary: Color32::from_rgb(250, 247, 242),
                text_muted: Color32::from_rgb(168, 162, 158),
                pill_bg: Color32::from_rgb(45, 36, 43),
            }
        } else {
            Self {
                bg: Color32::from_rgb(250, 247, 242),
                sidebar_bg: Color32::from_rgb(244, 239, 231),
                card_bg: Color32::WHITE,
                card_border: Color32::from_rgb(231, 222, 214),
                text_primary: Color32::from_rgb(28, 25, 23),
                text_muted: Color32::from_rgb(112, 104, 100),
                pill_bg: Color32::from_rgb(243, 236, 228),
            }
        }
    }
}

pub fn apply_theme(ctx: &Context, dark: bool) {
    let p = Palette::for_mode(dark);
    let mut visuals = if dark {
        Visuals::dark()
    } else {
        Visuals::light()
    };

    visuals.panel_fill = p.bg;
    visuals.window_fill = p.card_bg;
    visuals.extreme_bg_color = p.sidebar_bg;
    visuals.selection.bg_fill = BURGUNDY;
    visuals.selection.stroke = Stroke::new(1.0_f32, GOLD);
    visuals.widgets.noninteractive.bg_fill = p.card_bg;
    visuals.widgets.noninteractive.bg_stroke = Stroke::new(1.0_f32, p.card_border);
    visuals.widgets.noninteractive.fg_stroke = Stroke::new(1.0_f32, p.text_primary);
    visuals.widgets.inactive.bg_fill = p.pill_bg;
    visuals.widgets.inactive.bg_stroke = Stroke::new(1.0_f32, p.card_border);
    visuals.widgets.inactive.rounding = Rounding::same(8.0);
    visuals.widgets.hovered.bg_fill = BURGUNDY;
    visuals.widgets.hovered.fg_stroke = Stroke::new(1.0_f32, Color32::WHITE);
    visuals.widgets.hovered.rounding = Rounding::same(8.0);
    visuals.widgets.active.bg_fill = CRIMSON;
    visuals.widgets.active.rounding = Rounding::same(8.0);

    ctx.set_visuals(visuals);
}
