<div align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="01_aplikazioak/admin/admin_IT_zentrala/server/Jatetxea.AdminZentrala/wwwroot/icons/t1_logo_dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="01_aplikazioak/admin/admin_IT_zentrala/server/Jatetxea.AdminZentrala/wwwroot/icons/t1_logo_light.svg">
    <img alt="1T Jatetxea logotipoa" src="01_aplikazioak/admin/admin_IT_zentrala/server/Jatetxea.AdminZentrala/wwwroot/icons/t1_logo_light.svg" width="120">
  </picture>

---

## Proiektua

**1T Jatetxea** jatetxe baten eguneroko jarduna eta hura sostengatzen duen azpiegitura informatiko osoa biltzen dituen monorepositorioa da. Plataforma, lengoaia eta sare-ingurune anitzak elkarlanean aritzeko diseinatuta dago, bai **eskolako laborategi fisikoan** bai **VirtualBox bidezko laborategi birtualean**:

<table>
  <tr>
    <td width="33%" valign="top">
      <strong>Bezeroak</strong><br><br>
      Web atari publikoa (<a href="https://1taldea-dmz.taila8fb4c.ts.net/">HTTPS publikoa</a> · PHP 8.4 / Apache · 5 hizkuntza · 68 aukera · 15 kategoria <code>Pastak</code> barne) eta Flutter mugikorreko aplikazioa (karta digitala, mahai-erreserbak eta iritziak).
    </td>
    <td width="33%" valign="top">
      <strong>Jatetxeko taldea</strong><br><br>
      TPV mahaigaina (C# WinForms), Android komandera (Kotlin), Android TV eta JavaFX sukaldeko KDS pantailak, barra, biltegiko stocka eta TCP barne-txata.
    </td>
    <td width="33%" valign="top">
      <strong>Sistemak eta IT administrazioa</strong><br><br>
      ASP.NET Core REST API nagusia (90 ibilbide, NHibernate, JWT), Odoo 17 HR ERP, Rust IT Kontrol Zentrala (`:5001`), Docker Compose, OPNsense eta Windows Server 2025 (AD / DNS / DHCP / MySQL 8.4).
    </td>
  </tr>
</table>

> [!WARNING]
> **Hezkuntza-proiektua:** konfigurazioak, pasahitzak eta datu adibideak laborategirako prestatuta daude. Ez erabili lehenetsitako kredentzialak produkzio-ingurune batean.

---

## Arkitektura

Ondoko diagramak ekosistemaren geruza nagusiak, sare-segmentazioa eta haien arteko komunikazioa laburbiltzen ditu:

```mermaid
flowchart TB
    subgraph CLIENTS["01 · Erabiltzaileen eta Langileen Aplikazioak"]
        direction LR
        WEB["Web Publikoa<br/>PHP 8.4 · Apache"]
        TPV["TPV & Komandera<br/>C# WinForms · Kotlin Android"]
        KDS["Sukaldea, Barra & Biltegia<br/>JavaFX · Android TV"]
        TXAT_APP["Barne Txata<br/>JavaFX Bezeroa"]
        ADMIN_JAVA["Kudeaketa Mahaigaina<br/>JavaFX · Maven"]
    end

    subgraph SERVICES["02 · Zerbitzu Zentralak"]
        direction LR
        API["REST API Nagusia<br/>ASP.NET Core (.NET 10) · NHibernate<br/>90 ibilbide · JWT · :5050"]
        CHAT["TCP Txat Zerbitzaria<br/>Java NDJSON (TxatAplikazioa)<br/>:5555"]
        ODOO["Odoo 17 ERP<br/>Giza Baliabideak · HR<br/>:8069 / :8070"]
        IT["IT Kontrol Zentrala<br/>Rust (egui / axum) :5001<br/>ASP.NET Core (.NET 10) :5000"]
    end

    subgraph DATA["03 · Datu-baseak"]
        direction LR
        MYSQL[("MySQL 8.4<br/>jatetxea_db · 14 taula + 3 bista<br/>:3306 / :3308")]
        PG[("PostgreSQL 15<br/>Odoo DB · :5432")]
    end

    subgraph INFRA["04 · Azpiegitura Duala (Fisikoa eta VirtualBox)"]
        direction LR
        OPN["OPNsense<br/>Suebakia · VLANs · WebGUI :8443<br/>192.168.10.1 / 192.168.20.1"]
        WIN["Windows Server 2025<br/>AD · DNS · DHCP · MySQL<br/>192.168.10.5"]
        UBU["Ubuntu Server (DMZ)<br/>Docker Compose · API · Web<br/>192.168.20.5"]
        W11["Windows 11 Pro (LAN)<br/>Bezero Appak · IT Tresnak<br/>192.168.10.10"]
    end

    WEB & TPV & KDS & ADMIN_JAVA --> API
    TPV & KDS & TXAT_APP -.-> CHAT
    API & CHAT --> MYSQL
    ODOO --> PG
    IT -.->|Topologia, Atakak, Docker, SSH/RDP| INFRA
    IT -.->|Osasun-monitorea eta Log-ak| SERVICES

    classDef client fill:#faf7f2,stroke:#881337,color:#1c1917,stroke-width:1.5px;
    classDef service fill:#fff1f2,stroke:#be123c,color:#4c0519,stroke-width:1.5px;
    classDef db fill:#eff6ff,stroke:#1d4ed8,color:#1e3a8a,stroke-width:1.5px;
    classDef infra fill:#f8fafc,stroke:#475569,color:#0f172a,stroke-width:1.5px;

    class WEB,TPV,KDS,TXAT_APP,ADMIN_JAVA client;
    class API,CHAT,ODOO,IT service;
    class MYSQL,PG db;
    class OPN,WIN,UBU,W11 infra;
```

> [!NOTE]
> **Datu-fluxu nagusia:** aplikazio guztiek `ASP.NET Core REST API` zentrala kontsumitzen dute (`NHibernate` ORM eta `JWT` autentifikazioarekin), `MySQL 8.4` (`jatetxea_db`) datu-basearekin komunikatuz. Barneko txat zerbitzari kanonikoa **Java NDJSON** (`TxatAplikazioa :5555`) da; `TxatZerb/` (C#) etorkizuneko WIP gisa gordeta dago. `Odoo 17 ERP`-k `PostgreSQL 15` darabil, eta `IT Kontrol Zentrala` (Rust `:5001`) da kontrol-panel ofiziala.

---

## Aplikazioak eta Zerbitzuak

| Eremua                        | Osagaia                             | Teknologia                         | Ataka / Helbidea  | Dokumentazioa                                                                                                                                                                                               |
| :---------------------------- | :---------------------------------- | :--------------------------------- | :---------------: | :---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Bezeroak**                  | Web publikoa (5 hizkuntza)          | PHP 8.4, Apache                    | `HTTPS` / `:80` / `:8085` | [Webaren gida](01_aplikazioak/bezeroak/web_php_bezeroak/README.md) · [Bezeroen atala](01_aplikazioak/bezeroak/README.md) |
| **Bezeroak**                  | Mugikorreko aplikazioa              | Flutter 3, Dart 3                  |        API `:5050`        | [Flutter aplikazioaren gida](01_aplikazioak/bezeroak/mobile_bezeroa_flutter/README.md)                                   |
| **Jantokia eta barra**        | TPV mahaigaina                      | C#, .NET WinForms                  |    API `:5050`    | [TPV dokumentazioa](01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/docs/README.md)                                                                                                                  |
| **Jantokia eta barra**        | Android komandera                   | Kotlin, Jetpack Compose            |    API `:5050`    | [Komanderaren gida](01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android/README.md)                                                                                                            |
| **Sukaldea**                  | KDS telebista                       | Kotlin, Android TV                 |    API `:5050`    | [Android TV gida](01_aplikazioak/sukalde_langileak/sukaldea_kds_android_tv/README.md)                                                                                                                       |
| **Sukaldea, barra, biltegia** | Mahaigaineko aplikazioak            | JavaFX, Maven                      |    API `:5050`    | [Sukaldea](01_aplikazioak/sukalde_langileak/desktop_sukaldea_kds/) · [Barra](01_aplikazioak/zerbitzari_langileak/desktop_barra_bds/) · [Biltegia](01_aplikazioak/biltegi_langileak/desktop_biltegia_stock/) |
| **Komunikazioa**              | Barne Txata (Java NDJSON kanonikoa) | JavaFX · Java TCP (`TxatAplikazioa`) |    `:5555`      | [Txat dokumentazioa](01_aplikazioak/txat_java_app/TxatAplikazioa/doc/TXAT_APLIKAZIOA_DOKUMENTAZIOA.md) · `TxatZerb/` (WIP)                                                                                |
| **Administrazioa**            | Kudeaketa mahaigaina                | JavaFX, Maven                      |    API `:5050`    | [Java kudeaketa gida](01_aplikazioak/admin/admin_desktop_java/README.md)                                                                                                                                    |
| **Administrazioa**            | IT Kontrol Zentrala (Rust, ofiziala) | Rust (`egui` / `eframe` / `axum`)  |      `:5001`      | [Rust IT Zentrala gida](01_aplikazioak/admin/admin_IT_zentrala_rust/README.md)                                                                                                                              |
| **Administrazioa**            | IT Kontrol Zentrala (Web / .NET 10) | ASP.NET Core (`.NET 10`), Web UI   |      `:5000`      | [.NET Kontrol-panelaren gida](01_aplikazioak/admin/admin_IT_zentrala/README.md)                                                                                                                             |
| **Administrazioa**            | Odoo 17 ERP (`jatetxea_hr`)         | Odoo 17, PostgreSQL 15             | `:8069` / `:8070` | [Odoo gida](01_aplikazioak/admin/odoo_erp/README.md)                                                                                                                                                        |
| **Zerbitzuak**                | REST API nagusia                    | ASP.NET Core (.NET 10), NHibernate |      `:5050`      | [API bilduma eta probak](postman/README.md)                                                                                                                                                                 |

---

## Iruditan

Ekosistemako aplikazio nagusien eta azpiegituraren pantaila-irudi eguneratuak:

### Webgune Publikoa (`web_php_bezeroak` · 5 Hizkuntza · HTTPS)

| Hasiera eta Hero (Mahaigaina) | Karta Digitala (68 aukera · `Pastak` barne) | Mugikorreko Ikuspegia |
| :---: | :---: | :---: |
| ![Web Hero](01_aplikazioak/bezeroak/web_php_bezeroak/docs/img/01_web_hero_desktop.png) | ![Web Karta](01_aplikazioak/bezeroak/web_php_bezeroak/docs/img/02_web_karta_desktop.png) | ![Web Mugikorra](01_aplikazioak/bezeroak/web_php_bezeroak/docs/img/03_web_mobile.png) |
| _T1 Jatetxearen Jangela/Barra Hero errealista eta 5 hizkuntza_ | _15 kategoria, EB 1169/2011 SVG alergenoak eta stock erreala_ | _Goiburu moldagarria, logo handia eta kontrolak goiko eskuinean_ |

### TPV Mahaigaina (C# WinForms)

|                                            Mahai-mapa eta egoerak                                             |                                         Komanda berria eta produktuak                                          |
| :-----------------------------------------------------------------------------------------------------------: | :------------------------------------------------------------------------------------------------------------: |
|  ![TPV mahai-mapa](01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/docs/img/02_mahaiak_diseinua.png)   | ![TPV eskaera berria](01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/docs/img/04_eskaera_diseinua.png) |
|                           _Areto, terrazen eta VIP gelen egoera denbora errealean_                            |                                    _Platerak, oharrak eta bilaketa azkarra_                                    |
|                                           **Ordainketa eta tiketa**                                           |                                            **Erreserben kudeaketa**                                            |
| ![TPV ordainketa](01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/docs/img/06_ordainketa_diseinua.png) | ![TPV erreserbak](01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/docs/img/05_erreserbak_diseinua.png)  |
|                              _Eskudirua, txartela, Bizum eta bueltaren kalkulua_                              |                                   _Mahaien erreserbak eta bezeroen egutegia_                                   |

### Android Komandera (Kotlin · Jetpack Compose)

| Aretoko mahaiak | Jantokiko eskaera | Barra modua |
| :---: | :---: | :---: |
| <img src="01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android/img/03_mahaiak_screen.png" width="210" alt="Android Komandera Mahaiak"> | <img src="01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android/img/05_eskaera_maite.png" width="210" alt="Android Komandera Eskaera"> | <img src="01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android/img/06_barra_gorka.png" width="210" alt="Android Komandera Barra"> |
| _Mahaien egoera eta gunekako iragazkia_ | _Karta, stocka eta alergenoak_ | _Edari, kafe eta koktailen ikuspegi azkarra_ |

### Sukaldea KDS (Android TV) eta Barne Txata (JavaFX · TCP `:5555`)

|                                     Sukaldeko KDS pantaila (Android TV)                                      |                                        Komanda-txartelak sukaldean                                         |
| :----------------------------------------------------------------------------------------------------------: | :--------------------------------------------------------------------------------------------------------: |
| ![Sukaldea KDS Android TV](01_aplikazioak/sukalde_langileak/sukaldea_kds_android_tv/img/20261116_143038.jpg) | ![Sukaldea KDS komandak](01_aplikazioak/sukalde_langileak/sukaldea_kds_android_tv/img/20261116_143122.jpg) |
|                                _Telebistan martxan dagoen komanda-monitorea_                                 |                                 _Plateren egoera eta prestaketa-denborak_                                  |
|                                     **Barne Txata · Modu argia / iluna**                                     |                                 **Barne Txata · Elkarrizketa eta taldeak**                                 |
|              ![Barne Txata 1](01_aplikazioak/txat_java_app/TxatAplikazioa/doc/txat_app_1_0.png)              |               ![Barne Txata 2](01_aplikazioak/txat_java_app/TxatAplikazioa/doc/txat_app.png)               |
|                               _Langileen eta sailen arteko TCP socket bezeroa_                               |                               _Mezuak denbora errealean (`TxatZerb :5555`)_                                |

### Odoo 17 ERP (Giza Baliabideak eta Web Ataria)

|                                Web atari korporatiboa                                 |                                  Langileen kanban taula eta sailak                                  |
| :-----------------------------------------------------------------------------------: | :-------------------------------------------------------------------------------------------------: |
| ![Odoo web ataria](01_aplikazioak/admin/odoo_erp/docs/img/01_web_portala_hasiera.png) | ![Odoo langileak kanban](01_aplikazioak/admin/odoo_erp/docs/img/04_langileak_kanban_eta_sailak.png) |
|                  _1T Jatetxea Osteria &amp; Parrilla atari nagusia_                   |                             _15 langile, 6 sail, txandak eta etiketak_                              |

<details>
  <summary><strong>Ikusi irudi gehiago (IT Kontrol Zentrala, Odoo organigrama, Sare Fisikoa eta WinServer MySQL 8.4)</strong></summary>
  <br>
  <table>
    <tr>
      <td align="center" width="50%">
        <img src="01_aplikazioak/admin/odoo_erp/docs/img/10_it_lead_organigrama.png" alt="Odoo organigrama"><br>
        <sub><strong>Odoo ERP · Organigrama:</strong> zuzendaritza eta sailen hierarkia</sub>
      </td>
      <td align="center" width="50%">
        <img src="01_aplikazioak/admin/admin_IT_zentrala_rust/docs/img/01_rust_it_zentrala_dashboard.jpg" alt="IT Kontrol Zentrala (Rust)"><br>
        <sub><strong>IT Kontrol Zentrala (Rust `:5001`):</strong> zerbitzuak, topologia fisiko/birtuala, API log-ak eta Android kontrola</sub>
      </td>
    </tr>
    <tr>
      <td align="center" width="50%">
        <img src="03_laborategi_fisikoa/irudiak/sare_fisikoa.png" alt="Laborategi fisikoaren sarea"><br>
        <sub><strong>Laborategi Fisikoa:</strong> VLAN segmentazioa, Cisco 2960 switchak eta OPNsense</sub>
      </td>
      <td align="center" width="50%">
        <img src="04_dokumentazioa/WinServer2025_VM_mysql_db_jatetxea_argazkia.png" alt="WinServer 2025 MySQL 8.4"><br>
        <sub><strong>Windows Server 2025 · MySQL 8.4:</strong> <code>jatetxea_db</code> datu-base nagusia</sub>
      </td>
    </tr>
  </table>
</details>

---

## Azpiegitura Duala

Bi inguruneek (**Goierri Eskolako laborategi fisikoa** eta **VirtualBox laborategi birtuala**) IP eskema bateratu bera erabiltzen dute, aplikazioen konfigurazioa eta administrazioa bateratzeko:

| Makina / Nodoa              | Sarea / VLAN                     |          IP Bateratua           |          Ostalaritik NAT (VBox)           | Zerbitzu Nagusiak                                                                                                    |
| :-------------------------- | :------------------------------- | :-----------------------------: | :---------------------------------------: | :------------------------------------------------------------------------------------------------------------------- |
| **`Erronka-OPNsense`**      | `intlan` / `intdmz`              | `192.168.10.1` · `192.168.20.1` |         Web `:8443` · SSH `:2231`         | Suebakia, routing, NAT eta WebGUI (`http://192.168.10.1:8443/`)                                                      |
| **`Erronka-WinServer2025`** | Barne-sarea (VLAN 10 / `intlan`) |         `192.168.10.5`          | RDP `:3391` · MySQL `:3309` · SSH `:2232` | Active Directory (`jatetxea.local`), DNS, DHCP, MySQL 8.4 (`:3306`)                                                  |
| **`Erronka-Ubuntu` (DMZ)**  | DMZ (VLAN 20 / `intdmz`)         |         `192.168.20.5`          |  API `:5051` · Web `:8088` · SSH `:2230`  | Docker: REST API (`:5050`), Web (`:80`), phpMyAdmin (`:8081`), Adminer (`:8082`), Odoo (`:8069`), TxatZerb (`:5555`) |
| **`Erronka-Windows11-Pro`** | Barne-sarea (VLAN 10 / `intlan`) |         `192.168.10.10`         |         RDP `:3392` · SSH `:2222`         | Bezero appak + IT administratzaileentzako OPNsense WebGUI/SSH eta Ubuntu SSH lasterbideak                            |

---

## Abiarazte Azkarra

### 1. Docker Compose bidez

Beharrezkoa: **Git**, **Docker** eta **Docker Compose**. Docker martxan dagoela, exekutatu biltegiaren erroan:

```powershell
git clone https://github.com/AnderUrienGoierri/1T_jatetxea_erronka.git
cd 1T_jatetxea_erronka
docker compose up -d --build
docker compose ps
```

Lehen abioan irudiak eraiki eta datu-baseak hasieratu behar dira; prozesu honek minutu batzuk har ditzake. Egoera egiaztatzeko erabili `docker compose logs -f`, eta zerbitzuak gelditzeko `docker compose down` (datu-bolumenak mantenduz).

### 2. IT Kontrol Zentrala (Rust Edizioa — Ofiziala `:5001`)

`01_aplikazioak/admin/admin_IT_zentrala_rust/` aplikazio natiboak (`egui` / `eframe` + `axum`) **eskolako laborategi fisikoa** eta **VirtualBox laborategi birtuala** kudeatzen ditu. Release exekutagarria eraikitzeko (Git-en binariorik gorde gabe):

```powershell
.\01_aplikazioak\admin\admin_IT_zentrala_rust\build_release.ps1
```

- Aginte-panela bi bloketan banatuta (Fisikoa eta Birtuala + osagai partekatuak).
- Laborategi Fisikoko eta Laborategi Birtualeko topologia-mapa interaktiboak (`SSH`, `RDP`, `WebGUI`, `Ping`).
- TCP ataken osasun-matrizea, denbora errealeko REST API log-ak (`/health` eta bezeroen jarraipena) eta Docker edukiontzi fisiko/birtualen kontrola.

### 3. APIa Probatzea (Postman)

[`postman/`](postman/README.md) karpetan APIko **81 ibilbideak** estaltzen dituen bilduma eguneratua dago (**14 karpeta, 95 eskaera**), tokiko ingurunearekin (`127.0.0.1:5051`) eta VM DMZ ingurunearekin (`192.168.20.5:5050`), JWT Bearer tokena automatikoki gordetzen duen login probarekin.

### 4. Tokiko Helbideak eta Atakak

| Zerbitzua                      | Helbidea (Lokala)                               |  Ataka (Docker / VM)  | Oharrak                                     |
| :----------------------------- | :---------------------------------------------- | :-------------------: | :------------------------------------------ |
| **IT Kontrol Zentrala (Rust)** | [http://127.0.0.1:5001](http://127.0.0.1:5001/) |      _Ostalaria_      | `build_release.ps1` (ofiziala)              |
| **IT Kontrol Zentrala (.NET 10)** | [http://127.0.0.1:5000](http://127.0.0.1:5000/) |   _Ostalaria_      | Web / `.NET 10` bertsioa                    |
| **REST API nagusia**           | [http://localhost:5050](http://localhost:5050/) | `5000` (`:5051` VBox) | ASP.NET Core (.NET 10) · Swagger `/swagger` |
| **Web publikoa**               | [https://1taldea-dmz.taila8fb4c.ts.net/](https://1taldea-dmz.taila8fb4c.ts.net/) · `http://localhost:8085` |  `80` (`:8088` VBox)  | PHP 8.4 / Apache · Tailscale Funnel HTTPS   |
| **Odoo 17 ERP**                | [http://localhost:8070](http://localhost:8070/) |        `8069`         | HR ERP &amp; Web ataria                     |
| **KDS Web (TV)**               | [http://localhost:8086](http://localhost:8086/) |         `80`          | Sukaldeko pantaila                          |
| **Barne TCP Txata**            | `localhost:5555`                                |        `5555`         | Java NDJSON (`TxatAplikazioa` kanonikoa)    |
| **phpMyAdmin**                 | [http://127.0.0.1:8081](http://127.0.0.1:8081/) |         `80`          | MySQL 8.4 administrazioa (localhost)        |
| **Adminer**                    | [http://127.0.0.1:8082](http://127.0.0.1:8082/) |        `8080`         | PostgreSQL 15 administrazioa (localhost)    |
| **MySQL / PostgreSQL**         | `127.0.0.1:3308` · `127.0.0.1:5432`             |    `3306` · `5432`    | Datu-baseen atakak (localhost)              |

> [!TIP]
> `5001` (Rust) eta `5000` (.NET) atakak ostalarian **IT Kontrol Zentralarenak** dira; REST APIarena `5050` (edo `5051` VirtualBox NAT bidez). Android emuladoreetan `10.0.2.2:5050` (edo `:5051`) erabili behar da.

---

## Biltegiaren Egitura

| Karpeta                                                  | Edukia                                                                                  |
| :------------------------------------------------------- | :-------------------------------------------------------------------------------------- |
| [`01_aplikazioak/`](01_aplikazioak/)                     | Bezero, langile, sukalde, barra, biltegi, API, barne-txat eta administrazio aplikazioak |
| [`02_azpiegitura_birtuala/`](02_azpiegitura_birtuala/)   | Docker fitxategiak, sare-profilak eta makina birtualen konfigurazioa                    |
| [`03_laborategi_fisikoa/`](03_laborategi_fisikoa/)       | Hardware inbentarioa, kableatua, Cisco Packet Tracer eta sare fisikoa                   |
| [`04_dokumentazioa/`](04_dokumentazioa/)                 | Espezifikazioak, klase/ER diagramak eta garapen-faseak                                  |
| [`TxatZerb/`](TxatZerb/)                                 | C# TCP socket txat zerbitzaria (etorkizuneko WIP; kanonikoa Java NDJSON `:5555`)       |
| [`db/`](db/) · [`postman/`](postman/)                    | MySQL 8.4 eskema (14 taula + 3 bista), hasierako datuak eta API Postman bilduma         |

---

## Dokumentazioa

- [Auditoria eta arkitektura bateratua (egia-iturri bakarra)](04_dokumentazioa/AUDITORIA_ETA_ARKITEKTURA_BATERATUA.md)

- [Azpiegitura birtualaren gida](02_azpiegitura_birtuala/1T_Jatetxea_Entorno_Birtuala/README.md)
- [Laborategi fisikoaren gida](03_laborategi_fisikoa/README.md)
- [IT Kontrol Zentralaren gida (Rust)](01_aplikazioak/admin/admin_IT_zentrala_rust/README.md)
- [APIa probatzeko Postman bilduma](postman/README.md)
- [Garapen-faseak](04_dokumentazioa/Garapen_faseak/README.md)
- [Komit-mezuen hitzarmena](.github/COMMIT_CONVENTION.md)

---

<div align="center">
  <strong>1T Jatetxea</strong> · Goierri Eskola<br>
  <sub>Erronka integratua · Osteria & Parrilla</sub>
</div>
