# Goierri Eskola - Laborategi Fisikoa: 1T Jatetxea Muntaketa Erreala

Dokumentu honek Goierri Eskolako zibersegurtasun eta sare laborategian gauzatutako azpiegitura fisikoaren egoera erreala, kableatua, ekipoak, helbideratzea, suebaki-arauak eta sarbide-kredentzialak jasotzen ditu.

---

## 1. Helburua eta Egungo Egoera (2026-12-01)

Ingurune birtualeko arkitektura (OPNsense, Windows Server 2025 LAN eta Ubuntu DMZ) laborategiko hardware errealera eraman da eta **erabat operatibo** dago, bi sareetan **DHCP automatikoarekin**:

- **OPNsense 25.7 (amd64):** 3 NIC fisiko bereizirekin (`re2` WAN, `re0` LAN, `re1` OPT1/DMZ) bideratzea, NAT, DMZ-ko DHCP (`192.168.20.x`) eta Zero-Trust segmentazioa kudeatzen.
- **Windows Server 2025 (`WIN-U1CN1H8S33S`):** VLAN 10 (`192.168.10.5/24`) barne-sarean konektatuta, **Active Directory (`jatetxea.local` — 6 OU, 7 talde, 15 erabiltzaile, 3 GPO, SMB ABE)**, DNS (forwarder `192.168.10.1`), LAN sareko **DHCP zerbitzaria** (`003 Enrutador: 192.168.10.1`, `006 DNS: 192.168.10.5`, `015: jatetxea.local`), MySQL 8.4, Interneterako irteera eta RDP/SSH bidez kudeagarri.
- **Ubuntu Server 26.04.1 LTS (`1taldea-dmz`):** VLAN 20 (`192.168.20.5/24`) DMZ sarean isolatuta (LAN MySQL `3306` salbuespenarekin, Internet baimenduta), sistema eguneratuta, `clamav-daemon` + `clamav-freshclam` aktibo, Docker Web/API/Txat (`:80`, `:5050`, `:5555`) martxan, **Tailscale Funnel HTTPS publikoa** (`https://1taldea-dmz.taila8fb4c.ts.net/`) aktibo eta SSH bidez kudeagarri (`taldea1@192.168.20.5`).
- **Windows 11 Pro VM (`Erronka-Windows11-Pro` / `WINDOWS11PRO1T`):** `192.168.10.10/24` (domeinura batuta: `jatetxea.local`; lehengo DHCP proba `192.168.10.33`).
- **Wi-Fi Sarbide Puntua (`LINKSYS 1` — Cisco Linksys WRT160N V2):** Mahai gaineko switch-eko DMZ (`VLAN 20`) atakan konektatuta (`LAN 1`), AP/Bridge moduan (`192.168.20.2/24`, DHCP desgaituta), `Taldea1` (`WPA2-Personal / AES`) Wi-Fi sarea eskaintzen portatil, mugikor eta tabletentzat (`192.168.20.5` Web `:80`, API `:5050`, Txat `:5555`, Odoo `:8070`).
- **Bi Switch Fisiko:** Gelako Rack-eko Switch nagusia (`SW`) eta mahai gaineko **Cisco SG200-50** Smart Switch-a (`LAN`, `DMZ`, `WAN` ataka-taldeekin).

---

## 2. Direktorioen Antolaketa

```text
03_laborategi_fisikoa/
├── README.md                                        # Gida nagusia eta laburpena (fitxategi hau)
├── sare_fisikoaren_azterketa.md                     # Sare osoaren azterketa, Mermaid diagrama eta diagnostikoa
├── dhcp_eta_konexio_egiaztapena_2026-12-01.md       # 2026-12-01 DHCP, interfaze-trukea eta sarbide proben txostena
├── wifi_ap_dmz_dokumentazioa.md                     # Linksys WRT160N V2 Wi-Fi AP (DMZ) eta Odoo sarbide dokumentazioa
├── 01_hardware_inbentarioa/                         # Ekipo fisikoen fitxa teknikoak, MACak eta OSak
│   └── inbentario_orokorra.md
├── 02_cisco_packet_tracer/                          # Simulazioa eta Cisco IOS erreferentzia-scriptak
│   ├── README.md
│   └── konfigurazio_scriptak_ios/
│       └── switch_cisco_catalyst_konfigurazioa.cfg
├── 03_kableatu_eta_rack/                            # Kableatua, switch-ak, portuak eta rack antolaketa
│   └── rack_eta_kableatu_egituratua.md
├── 04_ip_eta_vlan_plana/                            # IP/VLAN plana, suebaki-arauak, komandoak eta kredentzialak
│   └── helbideratze_eta_segmentazio_plana.md
└── irudiak/                                         # Arbeleko eskemak eta OPNsense pantaila-argazkiak
```

---

## 3. Muntaketa Errealaren Laburpen Taula

| Ekipoa / Gailua | Eremua / VLAN | IP Helbidea | Gateway | Sarbidea / Protokoloa |
| :--- | :--- | :--- | :--- | :--- |
| **Goierri Eskola Gateway** | WAN (`VLAN 30`) | `192.168.115.254/24` | `192.168.3.1` | Fortinet DHCP / Internet irteera |
| **OPNsense 25.7 (`OPNsense.internal`)** | WAN (`VLAN 30`) / LAN (`VLAN 10`, `re0`) / DMZ (`VLAN 20`, `re1`) | `192.168.115.159` (WAN)<br>`192.168.10.1` (LAN)<br>`192.168.20.1` (OPT1) | `192.168.115.254` | WebGUI: `http://192.168.10.1:8443` (`root` / `<env>`) |
| **Windows Server 2025 (`WIN-U1CN1H8S33S`)** | LAN (`VLAN 10`) | `192.168.10.5/24` | `192.168.10.1` | RDP (`3389`): `WIN-U1CN1H8S33S\Administrador` / `<env>` |
| **Ubuntu Server 26.04.1 (`1taldea-dmz`)** | DMZ (`VLAN 20`) | `192.168.20.5/24` | `192.168.20.1` | SSH (`22`): `ssh taldea1@192.168.20.5`; Web `:80`, API `:5050`, Txat `:5555`, Odoo `:8070` |
| **Linksys WRT160N V2 (`LINKSYS 1` Wi-Fi AP)** | DMZ (`VLAN 20`) | `192.168.20.2/24` | — *(AP/Bridge)* | Wi-Fi: `Taldea1` (WPA2-AES); WebGUI: `http://192.168.20.2` (`<env>`) |
| **Cisco SG200-50 (Mahai Gaineko Switch)** | Kudeaketa (`VLAN 1`) + `VLAN 10/20/30` | `192.168.1.254` *(lehenetsia)* | — | WebGUI (`http://192.168.1.254`, `<env>`) |
| **Admin Portatila (`ANDER-SGB5PRO`)** | LAN (`VLAN 10`) / DMZ (`VLAN 20`) | `192.168.10.30/24` (LAN DHCP)<br>`192.168.20.27/24` (DMZ DHCP) | `192.168.10.1` (LAN)<br>`192.168.20.1` (DMZ) | LANetik: OPNsense + RDP; DMZtik: SSH (`1taldea-dmz`) + OPNsense |
