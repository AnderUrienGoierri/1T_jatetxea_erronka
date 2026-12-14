<div align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="01_aplikazioak/admin/admin_IT_zentrala/server/Jatetxea.AdminZentrala/wwwroot/icons/t1_logo_dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="01_aplikazioak/admin/admin_IT_zentrala/server/Jatetxea.AdminZentrala/wwwroot/icons/t1_logo_light.svg">
    <img alt="1T Jatetxea logotipoa" src="01_aplikazioak/admin/admin_IT_zentrala/server/Jatetxea.AdminZentrala/wwwroot/icons/t1_logo_light.svg" width="120">
  </picture>

  <h1>1T Jatetxea</h1>

  <p>
    <strong>Osteria &amp; Parrilla · Jatetxe baten ekosistema digital integratua</strong><br>
    Bezeroen webgunetik hasi, TPV, Android komandera, sukalde, barra, biltegi, ERP eta sare-azpiegituraraino.
  </p>

  <p>
    <img src="https://img.shields.io/badge/.NET_10-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 10">
    <img src="https://img.shields.io/badge/JavaFX-007396?style=flat-square&logo=openjdk&logoColor=white" alt="JavaFX">
    <img src="https://img.shields.io/badge/Kotlin_Compose-7F52FF?style=flat-square&logo=kotlin&logoColor=white" alt="Kotlin Compose">
    <img src="https://img.shields.io/badge/PHP_Apache-777BB4?style=flat-square&logo=php&logoColor=white" alt="PHP Apache">
    <img src="https://img.shields.io/badge/Odoo_17-714B67?style=flat-square&logo=odoo&logoColor=white" alt="Odoo 17">
    <img src="https://img.shields.io/badge/Docker_Compose-2496ED?style=flat-square&logo=docker&logoColor=white" alt="Docker Compose">
    <img src="https://img.shields.io/badge/OPNsense-D94F00?style=flat-square&logo=opnsense&logoColor=white" alt="OPNsense">
  </p>

  <p>
    <a href="#proiektua">Proiektua</a> ·
    <a href="#arkitektura">Arkitektura</a> ·
    <a href="#aplikazioak">Aplikazioak</a> ·
    <a href="#iruditan">Iruditan</a> ·
    <a href="#abiarazte-azkarra">Abiarazte azkarra</a> ·
    <a href="#biltegiaren-egitura">Egitura</a> ·
    <a href="#dokumentazioa">Dokumentazioa</a>
  </p>
</div>

---

## Proiektua

**1T Jatetxea** jatetxe baten eguneroko jarduna eta hura sostengatzen duen azpiegitura informatiko osoa biltzen dituen monorepositorioa da. Hainbat plataforma, lengoaia eta zerbitzu elkarlanean aritzeko diseinatuta dago:

<table>
  <tr>
    <td width="33%" valign="top">
      <strong>Bezeroak</strong><br><br>
      Web atari publikoa: karta digitala, alergenoak, mahaigaineko zein mugikorreko ikuspegia, erreserbak eta iritziak.
    </td>
    <td width="33%" valign="top">
      <strong>Jatetxeko taldea</strong><br><br>
      TPV mahaigaina (C#), Android komandera, Android TV / JavaFX sukaldeko KDS pantailak, barra eta biltegiko stocka.
    </td>
    <td width="33%" valign="top">
      <strong>Sistemak eta administrazioa</strong><br><br>
      ASP.NET Core REST API nagusia, Odoo 17 HR ERP, IT Kontrol Zentrala, Docker Compose, OPNsense eta laborategi fisikoa.
    </td>
  </tr>
</table>

> [!WARNING]
> **Hezkuntza-proiektua:** konfigurazioak, pasahitzak eta datu adibideak laborategirako prestatuta daude. Ez erabili lehenetsitako kredentzialak produkzio-ingurune batean.

---

## Arkitektura

Ondoko diagramak ekosistemaren geruza nagusiak eta haien arteko komunikazioa laburbiltzen ditu:

```mermaid
flowchart TB
    subgraph CLIENTS["01 · Erabiltzaileen aplikazioak"]
        direction LR
        WEB["Web publikoa<br/>PHP · Apache"]
        TPV["TPV & Komandera<br/>C# WinForms · Android"]
        KDS["Sukaldea, Barra & Biltegia<br/>JavaFX · Android TV"]
        ADMIN_JAVA["Kudeaketa mahaigaina<br/>JavaFX · Maven"]
    end

    subgraph SERVICES["02 · Zerbitzu zentralak"]
        direction LR
        API["REST API nagusia<br/>ASP.NET Core (.NET 10)<br/>:5050"]
        CHAT["Barne txata<br/>Node.js · Socket.IO<br/>:3001"]
        ODOO["Odoo 17 ERP<br/>Giza Baliabideak<br/>:8070"]
        IT["IT Kontrol Zentrala<br/>ASP.NET Core<br/>:5000"]
    end

    subgraph DATA["03 · Datu-baseak"]
        direction LR
        MYSQL[("MySQL 8<br/>jatetxea_db · :3308")]
        PG[("PostgreSQL 15<br/>Odoo DB · :5432")]
    end

    subgraph INFRA["04 · Azpiegitura birtuala eta fisikoa"]
        direction LR
        OPN["OPNsense<br/>Suebakia · VLANs"]
        WIN["Windows Server<br/>Barne-sarea · AD"]
        UBU["Ubuntu Server<br/>DMZ · Docker"]
    end

    WEB & TPV & KDS & ADMIN_JAVA --> API
    TPV & KDS -.-> CHAT
    API --> MYSQL
    ODOO --> PG
    IT -.->|Kudeaketa eta monitorizazioa| INFRA
    IT -.->|Kontrol-panela| SERVICES

    classDef client fill:#faf7f2,stroke:#881337,color:#1c1917,stroke-width:1.5px;
    classDef service fill:#fff1f2,stroke:#be123c,color:#4c0519,stroke-width:1.5px;
    classDef db fill:#eff6ff,stroke:#1d4ed8,color:#1e3a8a,stroke-width:1.5px;
    classDef infra fill:#f8fafc,stroke:#475569,color:#0f172a,stroke-width:1.5px;

    class WEB,TPV,KDS,ADMIN_JAVA client;
    class API,CHAT,ODOO,IT service;
    class MYSQL,PG db;
    class OPN,WIN,UBU infra;
```

> [!NOTE]
> **Datu-fluxu nagusia:** bezeroen eta langileen aplikazio guztiek `ASP.NET Core REST API` zentrala kontsumitzen dute (`MySQL` datu-basearekin). `Odoo 17 ERP`-k bere `PostgreSQL` datu-basea erabiltzen du, eta `IT Kontrol Zentrala` zein `Barne txata` zerbitzu osagarri gisa jarduten dute.

---

## Aplikazioak

| Eremua | Osagaia | Teknologia | Dokumentazioa |
| :--- | :--- | :--- | :--- |
| **Bezeroak** | Web publikoa | PHP, Apache | [Webaren gida](01_aplikazioak/bezeroak/web_php_bezeroak/README.md) |
| **Jantokia** | TPV mahaigaina | C#, .NET WinForms | [TPV dokumentazioa](01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/docs/README.md) |
| **Jantokia eta barra** | Android komandera | Kotlin, Jetpack Compose | [Komanderaren gida](01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android/README.md) |
| **Sukaldea** | KDS telebista | Kotlin, Android TV | [Android TV gida](01_aplikazioak/sukalde_langileak/sukaldea_kds_android_tv/README.md) |
| **Sukaldea, barra eta biltegia** | Mahaigaineko aplikazioak | JavaFX, Maven | [Sukaldea](01_aplikazioak/sukalde_langileak/desktop_sukaldea_kds/) · [Barra](01_aplikazioak/zerbitzari_langileak/desktop_barra_bds/) · [Biltegia](01_aplikazioak/biltegi_langileak/desktop_biltegia_stock/) |
| **Administrazioa** | Kudeaketa mahaigaina | JavaFX, Maven | [Java kudeaketa gida](01_aplikazioak/admin/admin_desktop_java/README.md) |
| **Administrazioa** | IT Kontrol Zentrala | Rust (egui) · ASP.NET Core | [Kontrol-panelaren gida](01_aplikazioak/admin/admin_IT_zentrala/README.md) |
| **Administrazioa** | Odoo ERP | Odoo 17, PostgreSQL | [Odoo gida](01_aplikazioak/admin/odoo_erp/README.md) |
| **Zerbitzuak** | REST API nagusia | ASP.NET Core (.NET 10), MySQL | [API bilduma eta probak](postman/README.md) |

---

## Iruditan

Ekosistemako aplikazio nagusien pantaila-irudiak:

### TPV Mahaigaina (C# WinForms)

| Mahai-mapa eta egoerak | Komanda berria eta tiketa |
| :---: | :---: |
| ![TPV mahai-mapa](01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/docs/img/02_mahaiak_diseinua.png) | ![TPV eskaera berria](01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/docs/img/04_eskaera_diseinua.png) |
| *Areto, terrazen eta VIP gelen egoera denbora errealean* | *Platerak, oharrak eta BEZ kalkulu automatikoa* |

### Android Komandera (Kotlin · Jetpack Compose)

| Aretoko mahaiak | Jantokiko eskaera | Barra modua |
| :---: | :---: | :---: |
| <img src="01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android/img/03_mahaiak_screen.png" width="230" alt="Android komandera: aretoko mahaiak"> | <img src="01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android/img/05_eskaera_maite.png" width="230" alt="Android komandera: eskaera berria"> | <img src="01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android/img/06_barra_gorka.png" width="230" alt="Android komandera: barra modua"> |
| *Mahaien egoera eta gunekako iragazkia* | *Karta, stocka eta alergenoak* | *Edari, kafe eta koktailen ikuspegi azkarra* |

### Odoo 17 ERP (Giza Baliabideak eta Web Ataria)

| Web atari korporatiboa | Langileen kanban taula eta sailak |
| :---: | :---: |
| ![Odoo web ataria](01_aplikazioak/admin/odoo_erp/docs/img/01_web_portala_hasiera.png) | ![Odoo langileak kanban](01_aplikazioak/admin/odoo_erp/docs/img/04_langileak_kanban_eta_sailak.png) |
| *1T Jatetxea Osteria & Parrilla atari nagusia* | *15 langile, 6 sail, txandak eta etiketak* |

<details>
  <summary><strong>Ikusi irudi gehiago (TPV ordainketa, Odoo organigrama eta IT Kontrol Zentrala)</strong></summary>
  <br>
  <table>
    <tr>
      <td align="center" width="50%">
        <img src="01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/docs/img/06_ordainketa_diseinua.png" alt="TPV ordainketa pantaila"><br>
        <sub><strong>TPV · Ordainketa:</strong> eskudirua, txartela, Bizum eta bueltaren kalkulua</sub>
      </td>
      <td align="center" width="50%">
        <img src="01_aplikazioak/admin/odoo_erp/docs/img/10_it_lead_organigrama.png" alt="Odoo organigrama"><br>
        <sub><strong>Odoo ERP · Organigrama:</strong> zuzendaritza eta sailen hierarkia</sub>
      </td>
    </tr>
    <tr>
      <td align="center" colspan="2">
        <img src="01_aplikazioak/admin/odoo_erp/docs/img/00_admin_it_zentrala_odoo_online.png" alt="IT Kontrol Zentrala"><br>
        <sub><strong>IT Kontrol Zentrala:</strong> zerbitzuen egoera, VLAN, ataka eta kontrol-botoiak</sub>
      </td>
    </tr>
  </table>
</details>

---

## Abiarazte azkarra

### 1. Docker Compose bidez

Beharrezkoa: **Git**, **Docker** eta **Docker Compose**. Docker martxan dagoela, exekutatu biltegiaren erroan:

```powershell
git clone https://github.com/AnderUrienGoierri/1T_jatetxea_erronka.git
cd 1T_jatetxea_erronka
docker compose up -d --build
docker compose ps
```

Lehen abioan irudiak eraiki eta datu-baseak hasieratu behar dira; prozesu honek minutu batzuk har ditzake. Egoera egiaztatzeko erabili `docker compose logs -f`, eta zerbitzuak gelditzeko `docker compose down` (datu-bolumenak mantenduz).

### 2. Windows-eko IT Kontrol Zentrala

Windows-en, erroko [`Admin_IT_Zentrala.exe`](Admin_IT_Zentrala.exe) abiarazlea erabil daiteke (Rust aplikazio natiboa), edo [IT Kontrol Zentralaren gidan](01_aplikazioak/admin/admin_IT_zentrala/README.md) zehaztutako scriptak. Kontrol-panelak **eskolako laborategi fisikoa** eta **VirtualBox laborategi birtuala** biak monitorizatzen ditu denbora errealean (aginte-panel banatua, topologia-mapa interaktiboak, TCP ataken osasun-matrizea eta Docker edukiontzi fisiko/birtualen kudeaketa); **ez da** Docker Compose fitxategiko edukiontzi bat, ostalarian bertan abiarazten da.

### 3. Tokiko helbideak eta atakak

| Zerbitzua | Helbidea | Ataka (Docker) | Oharrak |
| :--- | :--- | :---: | :--- |
| **IT Kontrol Zentrala** | [http://localhost:5000](http://localhost:5000/) | *Ostalaria* | Bereiz abiarazita |
| **REST API nagusia** | [http://localhost:5050](http://localhost:5050/) | `5000` | ASP.NET Core (.NET 10) |
| **Web publikoa** | [http://localhost:8085](http://localhost:8085/) | `80` | PHP / Apache |
| **Odoo 17 ERP** | [http://localhost:8070](http://localhost:8070/) | `8069` | HR ERP & Web ataria |
| **KDS Web (TV)** | [http://localhost:8086](http://localhost:8086/) | `80` | Sukaldeko pantaila |
| **Barne txata** | `http://localhost:3001` | `3001` | Node.js / Socket.IO |
| **phpMyAdmin** | [http://localhost:8081](http://localhost:8081/) | `80` | MySQL administrazioa |
| **Adminer** | [http://localhost:8082](http://localhost:8082/) | `8080` | PostgreSQL administrazioa |
| **MySQL / PostgreSQL** | `localhost:3308` · `localhost:5432` | `3306` · `5432` | Datu-baseen atakak |

> [!TIP]
> `5000` ataka ostalarian **IT Kontrol Zentralarena** da; REST APIarena `5050` da. Android emuladoreetan eta mugikor fisikoetan `localhost` gailua bera denez, erabili `10.0.2.2:5050` (emuladorea) edo zure sare lokaleko IP helbidea.

---

## Biltegiaren egitura

| Karpeta | Edukia |
| :--- | :--- |
| [`01_aplikazioak/`](01_aplikazioak/) | Bezero, langile, sukalde, barra, biltegi, API eta administrazio aplikazioak |
| [`02_azpiegitura_birtuala/`](02_azpiegitura_birtuala/) | Docker fitxategiak, sare-profilak eta makina birtualen konfigurazioa |
| [`03_laborategi_fisikoa/`](03_laborategi_fisikoa/) | Hardware inbentarioa, kableatua, Cisco Packet Tracer eta sare fisikoa |
| [`04_dokumentazioa/`](04_dokumentazioa/) | Espezifikazioak, entitate-diagramak eta garapen-faseak |
| [`05_erronka_egin_beharrak/`](05_erronka_egin_beharrak/) | Ikasgaietako erronkak, mugarriak eta ariketak |
| [`db/`](db/) · [`postman/`](postman/) | MySQL eskema/hasierako datuak eta APIa probatzeko Postman bilduma |

---

## Dokumentazioa

- [Azpiegitura birtualaren gida](02_azpiegitura_birtuala/1T_Jatetxea_Entorno_Birtuala/README.md)
- [Laborategi fisikoaren gida](03_laborategi_fisikoa/README.md)
- [APIa probatzeko Postman bilduma](postman/README.md)
- [Garapen-faseak](04_dokumentazioa/Garapen_faseak/README.md)
- [Komit-mezuen hitzarmena](.github/COMMIT_CONVENTION.md)

---

<div align="center">
  <strong>1T Jatetxea</strong> · Goierri Eskola<br>
  <sub>Erronka integratua · Osteria &amp; Parrilla</sub>
</div>
