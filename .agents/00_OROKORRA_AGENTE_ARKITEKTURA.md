# 1T Jatetxea - Agente Anitzeko Arkitektura Orokorra

Dokumentu honek **1T Jatetxea Kudeaketa Sistema Integralaren** multi-agente egitura, portu-mapa eta egia-iturri bakarra laburbiltzen ditu. Xehetasun osoak: [AUDITORIA_ETA_ARKITEKTURA_BATERATUA.md](../04_dokumentazioa/AUDITORIA_ETA_ARKITEKTURA_BATERATUA.md).

---

## 1. Agenteen Mapa eta Espezializazioak

| Agente ID | Agentearen Rola eta Izena | Azpisistema / Esparrua | Tekno-Pilaketa |
| :--- | :--- | :--- | :--- |
| `agente_01` | **Backend REST API Arkitektoa** | `01_aplikazioak/api/backend_rest_api_csharp` | ASP.NET Core (.NET 10), NHibernate, MySQL 8.4, JWT HS256, Docker (`:5050`) |
| `agente_02` | **Admin IT Zentralaren Ingeniaria** | `01_aplikazioak/admin/admin_IT_zentrala_rust` (ofiziala `:5001`), `01_aplikazioak/admin/admin_IT_zentrala` (`.NET 10 :5000`), `01_aplikazioak/admin/odoo_erp` | Rust (`egui`/`axum` `:5001`), ASP.NET Core (`.NET 10` `:5000`), Odoo 17 ERP (`:8070` / `:8069`) |
| `agente_03` | **Desktop C# TPV Ingeniaria** | `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp` | C# .NET 10 Windows Forms, JWT Bearer, TCP NDJSON Txat (`:5555`) |
| `agente_04` | **Desktop JavaFX & Txat Sistema** | `01_aplikazioak/admin/admin_desktop_java`, `01_aplikazioak/sukalde_langileak/desktop_sukaldea_kds`, `01_aplikazioak/zerbitzari_langileak/desktop_barra_bds`, `01_aplikazioak/biltegi_langileak/desktop_biltegia_stock`, `01_aplikazioak/admin/komunak/desktop_javafx_*`, `01_aplikazioak/txat_java_app/TxatAplikazioa` | Java 21, JavaFX 21.0.6, FXML, Maven Multi-Modulua, Java NDJSON Txat (`:5555`) |
| `agente_05` | **Web PHP Garatzailea & DMZ Zaindaria** | `01_aplikazioak/bezeroak/web_php_bezeroak` | Apache, PHP 8.4, VLAN 20 DMZ (`:80` / `:8085`), cURL REST Client (Zero Direct DB Access) |
| `agente_06` | **Mugikor eta Android TV Garatzailea** | `01_aplikazioak/bezeroak/mobile_bezeroa_flutter`, `01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android`, `01_aplikazioak/sukalde_langileak/sukaldea_kds_android_tv`, `01_aplikazioak/admin/admin_IT_zentrala/mobile_android` | Flutter/Dart, Kotlin, Jetpack Compose, Retrofit, ADB Scripts |
| `agente_07` | **Sare, Segurtasun eta DevSecOps Ingeniaria** | `02_azpiegitura_birtuala`, `03_laborategi_fisikoa`, `.github/workflows` | OPNsense (`re0` LAN / `re1` DMZ / `:8443`), Cisco SG200-50, Docker Compose, CI/CD |
| `agente_08` | **Figma UI/UX Ikuskatzaile eta Auditorea** | `.gemini/`, Figma Educational Workspace | Figma Auto-Layout, Token Sistema, Inter / JetBrains Mono, Zinc Dark Mode |

---

## 2. Ataken eta Zerbitzuen Mapa Kanonikoa

```text
====================================================================================
Ataka      Zerbitzua                       Protokoloa   Helbide Ofiziala
====================================================================================
5001       Admin IT Zentrala (Rust)        HTTP         127.0.0.1:5001 (ofiziala)
5000       Admin IT Zentrala (.NET 10)     HTTP         127.0.0.1:5000 (legacy web)
5050       ASP.NET Core REST API           HTTP         DMZ 192.168.20.5:5050 / local :5050 / VBox :5051
5555       Barne Txat (Java NDJSON)        TCP/NDJSON   DMZ 192.168.20.5:5555 / local :5555
3306/3308  MySQL 8.4 (jatetxea_db)         TCP/MySQL    LAN 192.168.10.5:3306 / local 127.0.0.1:3308
80/8085    Web PHP 8.4 Publikoa            HTTP         DMZ 192.168.20.5:80 / local :8085 / VBox :8088
8086       Sukaldea KDS Web TV (Nginx)     HTTP         local :8086
8070/8069  Odoo 17 ERP                     HTTP         local :8070 / DMZ :8070 (VBox :8069)
5432       PostgreSQL 15 (Odoo DB)         TCP/PG       local 127.0.0.1:5432
8081       phpMyAdmin                      HTTP         127.0.0.1:8081
8082       Adminer                         HTTP         127.0.0.1:8082
9443       Portainer CE (Docker UI)        HTTPS        DMZ 192.168.20.5:9443 / Tailscale 100.123.223.123:9443
8443       OPNsense WebGUI                 HTTP         192.168.10.1:8443 / VBox 127.0.0.1:8443
3391/3392  WinServer / Win11 RDP           TCP/RDP      VBox NAT
2222-2232  SSH Administrazio Atakak        TCP/SSH      VBox NAT
====================================================================================
```

> [!NOTE]
> `TxatZerb/` (C# TCP `:5555`) etorkizuneko WIP gisa gordeta dago. Uneko txat-zerbitzari kanonikoa **Java NDJSON `:5555`** (`01_aplikazioak/txat_java_app/TxatAplikazioa`) da.

---

## 3. Agenteen Egiaztapen-Ateak (Quality Gates)

1. **Diseinu Ate (`agente_08`):** `.gemini/FIGMA_DISEINU_ARAUAK.md` arauak betetzen ditu (zinc iluna, semantika bakarrik, geruza-izenak = kode-izenak).
2. **Segurtasun Ate (`agente_07`):** `Zero Secret Leakage`, JWT Bearer + RBAC, Admin IT localhost binding eta isolamendu sare-arauak betetzen ditu; zero emoji.
3. **Integrazio Ate (`agente_01`/`agente_02`):** API kontratuak (`90` ibilbide totalak, `86` OpenAPI, **SSE `/api/v1/events/stream`** eta **`/* app=... */` SQL trazabilitatea**), MySQL 8.4 (`14` taula + `3` bista) eta ataka finkoak errespetatzen ditu.
