# 1T Jatetxea — IT Kontrol Zentrala (Rust Edizioa · Ofiziala)

`admin_IT_zentrala` kontrol-panelaren **%100 Rust natiboa** den bertsio ofiziala (`egui` / `eframe` + `axum`), eskolako **laborategi fisikoa** eta **VirtualBox laborategi birtuala** denbora errealean monitorizatzeko eta kontrolatzeko (mahaigainetik zein Android mugikorretik).

![IT Kontrol Zentrala Rust](docs/img/01_rust_it_zentrala_dashboard.jpg)

---

## Ezaugarri Nagusiak

- **Interfaze grafiko natiboa (`egui` / `eframe`):** GPU-azeleratua (60 FPS), RAM kontsumo oso txikia, Modu Iluna/Argia eta abio berehalakoa.
- **Topologia Interaktiboa (Fisikoa eta Birtuala):** 3 guneko diagrama erreala (WAN/Goierri Eskola, Rack Fisikoa, Mahaiko Tresnak / VirtualBox VMs), VLAN iragazkiak, lotura animatuak eta ekipo bakoitzaren **SSH**, **RDP**, **WebGUI** eta **Ping** sarbide zuzenak.
- **API Logak Zuzenean:** REST APIaren trafiko-taula bateratua (`EGOERA`, `APLIKAZIOA`, `ERABILTZAILEA`, `ROLA/SAILA`, `WIN/AD`, `MAKINA`, `IP`, `METODOA`, `MS`, `BIDEA`), `/health` zaratak baztertuta.
- **Docker eta VirtualBox kontrol osoa:** edukiontzien egoera, `up -d` / `down` / `restart`, log-bisorea eta 4 VirtualBox makinen kudeaketa (`headless`, `gui`, `acpipowerbutton`).
- **Barneko Web Zerbitzaria (`axum` · `0.0.0.0:5001`) + Mugikorreko Aplikazioa (`1T IT Kontrol v2.0.0`):**
  - Web interfaze moldagarria (`mobile_ui.html`) 9 fitxa guztiekin eta **Topologia Interaktibo Horizontalarekin** (pantaila osoa).
  - Android aplikazioak auto-detekzioa dauka: **USB/ADB (`127.0.0.1:5001`) → Tailscale HTTPS (`https://ander-sgb5pro.taila8fb4c.ts.net/it`) → Wi-Fi LAN**.

## Abiaraztea

```powershell
.\01_aplikazioak\admin\admin_IT_zentrala_rust\build_release.ps1
# edo zuzenean:
cd 01_aplikazioak\admin\admin_IT_zentrala_rust
cargo run --release
```

## REST API Endpointak (`http://127.0.0.1:5001/`)

- `GET /health` · `GET /api/admins` · `GET /api/audit` · `GET /api/api-logs`
- `GET /api/system/resources` · `GET /api/health/ports`
- `GET /api/docker/status` · `POST /api/docker/all/:action` · `POST /api/docker/action/:service/:action` · `GET /api/docker/logs/:service`
- `GET /api/vbox/status` · `POST /api/vbox/action/:vm/:action` · `POST /api/vbox/group/:action`
- `GET /api/lab/physical-status` · `POST /api/lab/ping` · `POST /api/lab/connect/:target/:protocol`
