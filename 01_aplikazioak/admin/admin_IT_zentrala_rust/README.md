# 1T Jatetxea — IT Kontrol Zentrala (Rust Edizioa)

`admin_IT_zentrala` kontrol-panelaren **%100 Rust natiboa** den inplementazioa, egungo .NET bertsioaren paraleloan garatua:

- **Interfaze grafiko natiboa (`egui` / `eframe`):** GPU-azeleratua (60 FPS), RAM kontsumo oso txikia eta abio berehalakoa.
- **Barneko HTTP zerbitzaria (`axum`):** `http://localhost:5000/` atakan web panela eta `/api/*` endpointak zerbitzatzen ditu (portua beste prozesu batek okupatuta badu, mahaigaineko leihoa normaltasunez martxan mantentzen da).
- **Segurtasuna eta egonkortasuna:** `tokio` konkurrentzia asinkronoa, timeout zorrotzak eta modulu garbiak.

## Abiaraztea

```powershell
cd 01_aplikazioak\admin\admin_IT_zentrala_rust
cargo run --release
```

## Faseak

- **1. Fasea (Indarrean):** `egui` interfaze grafikoa (Dark/Light, 1T paleta), CPU/RAM monitorizazio natiboa (`sysinfo`), TCP ataken osasun-matrizea paraleloan, auditoretza-erregistroa eta barneko `axum` zerbitzaria `:5000` atakan.
- **2. Fasea (Hurrengoa):** Docker edukiontzien kontrola (`status`, `up/down`, `restart`, `logs`).
- **3. Fasea (Hurrengoa):** VirtualBox VMen kudeaketa, sare-profilak, laborategi fisikoa (`ping`, VLANak) eta aplikazio-abiarazleak.
