# 1T Jatetxea · Bezeroen Aplikazioak (`01_aplikazioak/bezeroak`)

Karpeta honek **T1 Jatetxea (*Osteria eta Parrilla · Italo-Euskalduna*)** jatetxeko bezeroek erabiltzen dituzten aplikazio guztiak biltzen ditu:

```text
01_aplikazioak/bezeroak/
├── web_php_bezeroak/           # Webgune publikoa, karta digital eleaniztuna, alergenoak, erreserbak, iritziak eta mapa (PHP 8.4 / Apache)
└── mobile_bezeroa_flutter/     # Bezeroen mugikorreko aplikazioa: karta digitala, mahai-erreserbak eta iritziak (Flutter / Dart)
```

---

## Pantaila-irudi Eguneratuak (`web_php_bezeroak`)

| Hasiera eta Hero (Mahaigaina) | Karta Digitala eta Kategoriak | Mugikorreko Ikuspegia |
| :---: | :---: | :---: |
| ![Web Hero Mahaigaina](web_php_bezeroak/docs/img/01_web_hero_desktop.png) | ![Web Karta Digitala](web_php_bezeroak/docs/img/02_web_karta_desktop.png) | ![Web Mugikorra](web_php_bezeroak/docs/img/03_web_mobile.png) |
| _T1 Jatetxearen Jangela/Barra argazki errealistak eta 5 hizkuntza_ | _68 aukera, 15 kategoria (`Pastak` barne) eta EB 1169/2011 alergenoak_ | _Goiburu moldagarria, logo handia eta kontrolak goiko eskuinean_ |

---

## 1. Aplikazioak

### 1.1. Web PHP Bezeroak ([`web_php_bezeroak/`](web_php_bezeroak/README.md))
- **Teknologia:** PHP 8.4, Apache 2.4, HTML5, Vanilla JavaScript eta T1 v2.0 diseinu-sistema propioa (*Evening Espresso, Chianti Burgundy & Antique Gold*, `style.css` / `nav.css` / `karta.css`).
- **Sarbide Helbideak:**
  - **Publikoa (HTTPS · Tailscale Funnel):** `https://1taldea-dmz.taila8fb4c.ts.net/`
  - **Laborategi Fisikoa / DMZ:** `http://192.168.20.5/` (portua `:80`)
  - **VirtualBox NAT (Ostalaria):** `http://127.0.0.1:8088/`
  - **Docker Compose (Lokala):** `http://localhost:8085/`
- **REST API Konexioa:**
  - Zerbitzari-barruko PHP proxy seguruaren bidez (`assets/php/api.php`, `assets/php/health.php`, `assets/php/irudia.php`) → `http://jatetxea-api:5000/api/v1` (Docker sarean) edo `http://192.168.20.5:5050/api/v1` (DMZ) / `http://localhost:5050/api/v1` (lokala), `X-App-Id: web_php` goiburuarekin.
- **Ezaugarri Nagusiak:**
  - **5 hizkuntza ofizial bandera lokalekin:** Euskara (`EU`), Español (`ES`), English (`EN`), Italiano (`IT`) eta 中文 (`ZH`), interfaze eta karta osoaren itzulpenekin (`i18n.js`, `menu_translations.js`).
  - **Karta digital osoa (68 aukera · 15 kategoria):** `Sarrerakoak`, `Lehen Platerak`, **`Pastak`** (4 pasta artisau berri), `Bigarren Platerak`, `Postreak` eta `Edariak` (10 azpikategoria).
  - **Alergeno profesionalak (EB 1169/2011):** 14 SVG ikono bektorial eta gainean pasatzean xehetasun-koadro eleaniztunak.
  - **Stock kontrola denbora errealean:** osagaien stockaren araberako eskuragarritasuna (`Agortuta` etiketa).
  - **Online mahai-erreserbak, bezeroen iritziak eta Goierri Berrikuntza Guneko mapa interaktiboa.**

### 1.2. Flutter Bezero Aplikazioa ([`mobile_bezeroa_flutter/`](mobile_bezeroa_flutter/README.md))
- **Teknologia:** Flutter 3, Dart 3 (Android, iOS eta Web laguntzarekin).
- **Plataforma Nagusia:** Android (Mugikorrak eta Tabletak).
- **REST API Konexioa (`X-App-Id: mobile_bezeroa`):**
  - **Android Emuladorea:** `http://10.0.2.2:5050/api/v1` (edo `:5051` VirtualBox NAT bidez).
  - **Sare Fisikoa / Wi-Fi (`Taldea1`):** `http://192.168.20.5:5050/api/v1`.
- **Ezaugarri Nagusiak:**
  - Karta digital interaktiboa (15 kategoria `Pastak` barne, bilaketa, alergenoak eta stock-kontrola).
  - Mahai-erreserbak denbora errealean (mahai libreak kontsultatu eta HTTP 409 gatazkak kudeatu).
  - Bezeroen iritziak eta 1-5 izarretako balorazioak kontsultatu eta uzteko atala.
  - Jatetxearen informazioa eta REST API zerbitzariaren IP konfigurazio dinamikoa (`ApiStatusChip`).
