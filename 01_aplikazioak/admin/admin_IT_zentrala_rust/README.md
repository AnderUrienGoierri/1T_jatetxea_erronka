# 1T Jatetxea — IT Kontrol Zentrala (Rust Edizioa)

`admin_IT_zentrala` kontrol-panelaren **%100 Rust natiboa** den inplementazioa, egungo .NET bertsioaren paraleloan garatua:

- **Interfaze grafiko natiboa (`egui` / `eframe`):** GPU-azeleratua (60 FPS), RAM kontsumo oso txikia eta abio berehalakoa.
- **Laborategi Fisikoaren Topologia Interaktiboa (GPU):** 3 guneko diagrama erreala (WAN/Goierri Eskola, Gelako Rack Fisikoa, Mahaiko Tresnak), VLAN iragazkiak, lotura animatuak eta ekipo bakoitzaren **SSH**, **RDP (Control Remoto)**, **WebGUI** eta **Ping** sarbide zuzenak.
- **Docker eta VirtualBox kontrol osoa:** edukiontzien egoera, `up -d` / `down` / `restart`, log-bisorea eta 4 VirtualBox makinen kudeaketa (`headless`, `gui`, `acpipowerbutton`).
- **Barneko HTTP zerbitzaria (`axum`):** `http://localhost:5000/` atakan web panela eta `/api/*` endpointak zerbitzatzen ditu (portua beste prozesu batek okupatuta badu, mahaigaineko leihoa normaltasunez martxan mantentzen da).

## Abiaraztea

```powershell
cd 01_aplikazioak\admin\admin_IT_zentrala_rust
cargo run --release
```

## REST API Endpointak (`http://localhost:5000/`)

- `GET /health` · `GET /api/admins` · `GET /api/audit`
- `GET /api/system/resources` · `GET /api/health/ports`
- `GET /api/docker/status` · `POST /api/docker/all/:action` · `POST /api/docker/action/:service/:action` · `GET /api/docker/logs/:service`
- `GET /api/vbox/status` · `POST /api/vbox/action/:vm/:action` · `POST /api/vbox/group/:action`
- `GET /api/lab/physical-status` · `POST /api/lab/ping` · `POST /api/lab/connect/:target/:protocol`
