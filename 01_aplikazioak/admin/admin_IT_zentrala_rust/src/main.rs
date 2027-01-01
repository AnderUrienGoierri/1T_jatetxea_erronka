#![cfg_attr(not(debug_assertions), windows_subsystem = "windows")]

mod services;
mod state;
mod ui;
mod web;

use crate::services::{
    api_logs::start_api_monitor_loop,
    docker::start_docker_monitor_loop,
    funnel::start_funnel_monitor_loop,
    health::start_health_monitor_loop,
    lab::start_lab_monitor_loop,
    setup::start_initial_setup_scan,
    system::start_system_monitor_loop,
    vbox::start_vbox_monitor_loop,
};
use crate::state::new_shared_state;
use crate::ui::app::AdminZentralaApp;
use crate::web::server::{start_web_server, DEFAULT_PORT};

fn main() -> eframe::Result<()> {
    tracing_subscriber::fmt().init();

    let runtime = tokio::runtime::Builder::new_multi_thread()
        .enable_all()
        .build()
        .expect("Ezin izan da Tokio runtime-a abiarazi");

    let shared_state = new_shared_state();
    let rt_handle = runtime.handle().clone();

    {
        let _guard = runtime.enter();
        start_web_server(shared_state.clone(), DEFAULT_PORT);
        start_system_monitor_loop(shared_state.clone());
        start_health_monitor_loop(shared_state.clone());
        start_docker_monitor_loop(shared_state.clone());
        start_vbox_monitor_loop(shared_state.clone());
        start_lab_monitor_loop(shared_state.clone());
        start_api_monitor_loop(shared_state.clone());
        start_funnel_monitor_loop(shared_state.clone());
        start_initial_setup_scan(shared_state.clone());
    }

    let native_options = eframe::NativeOptions {
        viewport: egui::ViewportBuilder::default()
            .with_title("1T Jatetxea — IT Kontrol Zentrala (Rust)")
            .with_inner_size([1240.0, 780.0])
            .with_min_inner_size([920.0, 600.0]),
        hardware_acceleration: eframe::HardwareAcceleration::Preferred,
        ..Default::default()
    };

    let res = eframe::run_native(
        "1T Jatetxea — IT Kontrol Zentrala (Rust)",
        native_options,
        Box::new(move |cc| Ok(Box::new(AdminZentralaApp::new(cc, shared_state, rt_handle)))),
    );

    if let Err(ref err) = res {
        let log_path = std::env::temp_dir().join("admin_it_zentrala_error.log");
        let _ = std::fs::write(log_path, format!("eframe startup error: {err:?}\n"));
    }

    runtime.shutdown_background();
    res
}
