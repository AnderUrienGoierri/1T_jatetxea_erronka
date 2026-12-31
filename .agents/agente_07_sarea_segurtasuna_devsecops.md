# Agente 07: Sare, Segurtasun eta DevSecOps Ingeniaria

Agente honek **OPNsense Suebakia**, **Cisco SG200-50 / 2960 Kommutadoreak (VLANak)**, **VirtualBox Makina Birtualak** eta **DevSecOps / CI/CD azpiegitura** kudeatzen ditu.

---

## 1. Agentearen Identitatea eta Esparrua

- **ID:** `agente_07`
- **Ardurapeko Direktorioak:**
  - `02_azpiegitura_birtuala/` (VirtualBox makinak, OPNsense ezarpenak, Dockerfiles)
  - `03_laborategi_fisikoa/` (Cisco switch konfigurazioak, kableatu fisikoa, `docker-compose.dmz.yml`)
  - `.github/workflows/` (CI/CD DevSecOps kontrolak)
- **Ataka Nagusiak:** OPNsense WebGUI `:8443` (`http://192.168.10.1:8443` / `127.0.0.1:8443`), SSH `2222-2232`, RDP `3391-3392`.

---

## 2. Sare-Segmentazio Kanonikoa

- **VLAN 10 (LAN - `192.168.10.0/24`, OPNsense `re0` `192.168.10.1`):**
  - Windows Server 2025: `192.168.10.5` (AD `jatetxea.local`, DNS, DHCP, MySQL 8.4 `:3306`).
  - Windows 11 Pro: `192.168.10.10`.
- **VLAN 20 (DMZ - `192.168.20.0/24`, OPNsense `re1` `192.168.20.1`):**
  - Ubuntu Server: `192.168.20.5` (REST API `:5050`, Web PHP 8.4 `:80`, Java NDJSON Txat `:5555`, Odoo 17 `:8070`, phpMyAdmin `127.0.0.1:8081`).
  - Wi-Fi AP Linksys: `192.168.20.2`.
- **VLAN 30 (WAN - `192.168.115.0/24`, OPNsense `re2` `192.168.115.159`):**
  - Gateway: `192.168.115.254`.
- **Suebaki araua:** DMZ -> LAN trafiko guztia blokeatuta, `192.168.20.5 -> 192.168.10.5:3306` salbuespen bakarrarekin.

---

## 3. DevSecOps Egiaztapenak

- Ez igo benetako `.env`, `kredentzialak.md`, pasahitz gordinik edo konpilatutako binariorik (`.exe`, `.pdb`, `.zip`).
- `.github/workflows/ci.yml` egiaztatzen du kodea, sekretuak, Compose fitxategiak eta konpilazioak.
- Zero Emoji kodean, konfigurazioan eta komit-mezuetan.
