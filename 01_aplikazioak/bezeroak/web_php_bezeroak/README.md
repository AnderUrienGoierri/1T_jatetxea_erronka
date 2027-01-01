# 1T Jatetxea · Web PHP Bezeroak (`web_php_bezeroak`)

**T1 Jatetxea (*Osteria eta Parrilla*)** jatetxearen webgune publikoa: karta digital eleaniztuna, EB 1169/2011 alergeno-ikurrak, online mahai-erreserbak, bezeroen iritziak eta Goierri Berrikuntza Guneko mapa interaktiboa.

| Hasiera (Hero) | Karta Digitala (`Pastak` barne) | Mugikorra |
| :---: | :---: | :---: |
| ![Web Hero](docs/img/01_web_hero_desktop.png) | ![Web Karta](docs/img/02_web_karta_desktop.png) | ![Web Mugikorra](docs/img/03_web_mobile.png) |

---

## 1. Informazio Orokorra eta Helbideak

- **Kokapena:** `01_aplikazioak/bezeroak/web_php_bezeroak`
- **Teknologia:** PHP 8.4, Apache 2.4, HTML5, Vanilla JavaScript, T1 v2.0 CSS diseinu-sistema (*Evening Espresso, Chianti Burgundy & Antique Gold*).
- **Sarbide Helbideak:**
  - **Publikoa (HTTPS · Tailscale Funnel):** `https://1taldea-dmz.taila8fb4c.ts.net/`
  - **DMZ Zerbitzaria (Fisikoa):** `http://192.168.20.5/` (portua `:80`)
  - **VirtualBox NAT (Ostalaria):** `http://127.0.0.1:8088/`
  - **Docker Compose Lokala:** `http://localhost:8085/` (Docker barruan `:80`)
- **REST API Konexioa:**
  - Barne-sarean (`Docker`): `http://jatetxea-api:5000/api/v1` (PHP proxy-en bidez: `assets/php/api.php`, `health.php`, `irudia.php`).
  - Kanpoko / DMZ bezeroentzat: `http://192.168.20.5:5050/api/v1` edo `http://localhost:5050/api/v1` (`X-App-Id: web_php`).

---

## 2. Ezaugarri Nagusiak

- **5 Hizkuntza (`EU`, `ES`, `EN`, `IT`, `ZH`):** bandera SVG lokalekin (`assets/img/flags/`) eta UI + 68 plater/edariren itzulpen osoekin (`i18n.js`, `menu_translations.js`).
- **Karta Digitala (68 aukera · 15 kategoria):** `Sarrerakoak`, `Lehen Platerak`, **`Pastak`** (4 pasta fresko artisau), `Bigarren Platerak`, `Postreak` eta `Edariak` (10 azpikategoria).
- **Alergenoak (EB 1169/2011):** 14 SVG ikono bektorial eta hover/focus xehetasun-tooltip eleaniztunak.
- **API & DB Egoera Adierazlea:** goiko eskuineko puntu berdea (`online`), laranja (`warning`, DB arazoa) edo gorria (`offline`), same-origin `assets/php/health.php` proxy bidez egiaztatua (HTTPS bateragarria).
- **HERO Slideshow Errealista:** T1 Jatetxearen **Jangela** eta **Barra** argazki errealistak txandakatuta (`assets/img/hero/`).
- **Modu Argia / Iluna:** goiko eskuineko ezarpenen menutik alda daiteke (`localStorage`).
- **Kokapena eta Harremana:** Goierri Berrikuntza Gunea (`Arranomendia Kalea 5, Ordizia`) mapa interaktiboarekin eta Google Maps esteka zuzenarekin.

---

## 3. Fitxategien Egitura

```text
web_php_bezeroak/
├── index.php                         # Orri nagusia (Hero, Karta, Erreserba, Iritziak, Kontaktua)
├── .env                              # API_BASE_URL konfigurazioa
├── docs/img/                         # Dokumentazioko pantaila-irudi eguneratuak
└── assets/
    ├── css/                          # style.css, nav.css, karta.css, erreserbak.css, iritziak.css, kontaktua.css
    ├── js/                           # config.js, i18n.js, menu_translations.js, karta.js, erreserbak.js, iritziak.js, app.js
    ├── php/                          # api.php, health.php, irudia.php, header.php, karta.php, erreserbak.php, iritziak.php, footer.php
    └── img/                          # T1 logoak, flags/ (5 SVG), hero/ (Jangela & Barra), platerak/ (platera_1..68.jpg)
```

---

## 4. Exekuzioa eta Hedapena

```bash
# Proiektuaren erroan:
docker compose up -d jatetxea-web
```

Nabigatzailean ireki: `http://localhost:8085/` (edo publikoan `https://1taldea-dmz.taila8fb4c.ts.net/`).
