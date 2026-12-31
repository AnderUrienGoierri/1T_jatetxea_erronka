# Erronka 1 - Jatetxea Sare Sistema eta Aplikazioen Hedapena

Zibersegurtasuneko 2. mailako 2. ebaluazioko erronka teknikoa: Jatetxe-kudeaketarako plataforma osoa (`1T_Jatetxea_erronka`) hedatzea OPNsense suebakidun azpiegitura birtualizatu eta segmentatu batean (DMZ eta LAN).

> Arkitektura, IP, portu eta kontratuen egia-iturri bakarra: [AUDITORIA_ETA_ARKITEKTURA_BATERATUA.md](../../04_dokumentazioa/AUDITORIA_ETA_ARKITEKTURA_BATERATUA.md).

---

## 1. Makina Birtualen Sarbide Kanonikoak

| Makina | Sistema Eragilea | Gunea / Funtzioa | Sarbide Bidea (VBox NAT) | IP Bateratua |
| :--- | :--- | :--- | :--- | :--- |
| **Erronka-OPNsense** | OPNsense (FreeBSD) | Suebakia, routing, NAT | WebGUI: `http://127.0.0.1:8443` / SSH: `-p 2231 root@127.0.0.1` | `192.168.10.1` (`re0`) / `192.168.20.1` (`re1`) |
| **Erronka-WinServer2025** | Windows Server 2025 | LAN: AD (`jatetxea.local`), DNS, DHCP, MySQL 8.4 (`:3306`) | RDP: `127.0.0.1:3391` / MySQL: `127.0.0.1:3309` / SSH: `-p 2232 ander@127.0.0.1` | `192.168.10.5` |
| **Erronka-Ubuntu** | Ubuntu Server (DMZ) | DMZ: Docker (REST API `:5050`, Web `:80`, Java NDJSON Txat `:5555`, Odoo `:8070`) | API: `127.0.0.1:5051` / Web: `127.0.0.1:8088` / SSH: `-p 2230 ander@127.0.0.1` | `192.168.20.5` |
| **Erronka-Windows11-Pro** | Windows 11 Pro | LAN: bezero appak eta kudeaketa tresnak | RDP: `127.0.0.1:3392` / SSH: `-p 2222 1t-jatetxea@127.0.0.1` | `192.168.10.10` |

*Segurtasun-oharra: kredentzialak ez dira dokumentazio publikoan gordetzen; erabili tokiko `.env` edo pasahitz-kudeatzailea.*

---

## 2. Kudeaketa Azkarreko Script-ak

- [hasi_makinak_headless.bat](hasi_makinak_headless.bat): makina birtualak headless moduan abiarazten ditu.
- [gelditu_makinak.bat](gelditu_makinak.bat): makina birtualak modu ordenatuan itzaltzen ditu ACPI bidez.

---

## 3. Dokumentazio Teknikoa (`doc/`)

1. [00. Aurkibidea eta Proiektuaren Ikuspegi Orokorra](doc/00_aurkibidea_eta_proiektu_ikuspegia.md)
2. [01. Sare Topologia eta Azpiegitura Plana](doc/01_sare_topologia_eta_azpiegitura.md)
3. [02. OPNsense Suebakia eta Segurtasun Matrizea](doc/02_opnsense_suebakia_eta_segurtasun_matrizea.md)
4. [03. Zerbitzarien Arkitektura eta Rolak](doc/03_zerbitzarien_arkitektura_eta_rolak.md)
5. [04. Datu-Basea eta Backend API Hedapena](doc/04_datu_basea_eta_backend_api_hedapena.md)
6. [05. Bezero Aplikazioak eta Plataformak](doc/05_bezero_aplikazioak_eta_plataformak.md)
7. [06. Hedapen Gida Urratsez Urrats (Runbook)](doc/06_hedapen_gida_urratsez_urrats.md)
