# T1 Jatetxea · Bezeroen Mugikorreko Aplikazioa (`mobile_bezeroa_flutter`)

Flutter bidez garatutako Android aplikazioa bezeroek **T1 Jatetxea (*Osteria eta Parrilla*)** jatetxeko karta digitala kontsultatzeko, mahaiak denbora errealean erreserbatzeko eta iritziak uzteko.

---

## 1. Funtzionalitate Nagusiak

1. **Karta Digital Interaktiboa (`karta_screen.dart`):**
   - Kategorien araberako iragazketa azkarra (15 kategoria, `Pastak` eta edariak barne).
   - Bilaketa dinamikoa denbora errealean (plateraren izena edo osagaiak).
   - Alergenoen abisuak eta sukaldeko stock/ahalmen kontrola.

2. **Mahai Erreserbak (`erreserbak_screen.dart`):**
   - Egunaren aukeraketa egutegian eta txandaren hautaketa (Bazkaria / Afaria).
   - Mahaikide kopuruaren hautatzailea eta kokapenaren araberako mahai libreen kontsulta denbora errealean (`GET /api/v1/mahaiak/disponibleak`).
   - **HTTP 409 Conflict Kudeaketa:** Mahaia data eta txanda horretan jada erreserbatuta badago, abisu argia erakusten du.

3. **Iritziak eta Balorazioak (`iritziak_screen.dart`):**
   - Jatetxeko bezeroen batez besteko puntuazioa eta 5 izarretako balorazioak.
   - Iritzi berria uzteko formulario interaktiboa eta bezeroen iritzi publikoen zerrenda.

4. **Informazioa eta API Zerbitzariaren Ezarpenak (`info_screen.dart`, `server_settings_dialog.dart`):**
   - Osteria & Parrillaren aurkezpena, ordutegiak, kokapena eta harremanetarako datuak.
   - API Base URL konfiguratzeko panela eta `ApiStatusChip` egoera-adierazlea (`checkHealth`).

---

## 2. Diseinu-Sistema: Italiar-Euskaldun Estetika

Aplikazioak `web_php_bezeroak` eta `desktop_javafx_core`-n ezarritako identitate bisuala jarraitzen du:

- **Chianti Ardo Gorria (`#881337`):** Kolore nagusia goiburuetan eta botoi garrantzitsuetan.
- **Parmigiano Urrea (`#D4A359` / `#FCD34D`):** Prezio-etiketak, izarrak eta azentuak.
- **Albahaka Berdea (`#15803D`):** Baieztapenak eta konexio-egoera aktiboa.
- **Atzealde Epelea (`#FAF7F2` / `#FFFBEB`):** Irakurgarritasun handiko hondo argia.

---

## 3. Arkitektura eta Fitxategien Egitura

```text
mobile_bezeroa_flutter/
├── lib/
│   ├── main.dart                                    # Sarrera nagusia eta gaia
│   ├── theme/
│   │   └── app_theme.dart                           # Kolore tokenak eta Material 3 gaia
│   ├── models/
│   │   ├── platera.dart                             # Plateraren datu-eredua
│   │   ├── erreserba.dart                           # Mahai erreserbaren eredua
│   │   └── iritzia.dart                             # Iritziak eta estatistikak
│   ├── services/
│   │   └── api_service.dart                         # Backend REST API komunikazioa (X-App-Id: mobile_bezeroa)
│   └── screens/
│       ├── home_navigation_screen.dart              # Beheko 4 fitxen nabigazio barra
│       ├── karta_screen.dart                        # Karta arakatzailea eta bilaketa
│       ├── erreserbak_screen.dart                   # Mahai erreserba formularioa eta mahai libreak
│       ├── iritziak_screen.dart                     # Iritziak eta balorazio estatistikak
│       ├── info_screen.dart                         # Jatetxearen info eta API konfigurazioa
│       └── widgets/
│           ├── api_status_chip.dart                 # API konexio-egoeraren txipa
│           └── server_settings_dialog.dart          # API helbidea aldatzeko dialogoa
└── test/
    └── widget_test.dart                             # Widget proba automatikoa
```

---

## 4. Nola Ireki eta Abiarazi Android Studion

1. **Ireki Android Studio:** Aukeratu **Open** eta hautatu `01_aplikazioak/bezeroak/mobile_bezeroa_flutter` karpeta.
2. **Dependentziak eskuratu:** `flutter pub get`
3. **Abiarazi:** Konektatu Android mugikorra edo emuladorea eta exekutatu `flutter run`.

---

## 5. Backend-arekiko Konexioa

- **Android Emulator bidez:** `http://10.0.2.2:5050/api/v1` helbidea erabili (edo `:5051` VirtualBox NAT bidez).
- **Mugikor fisiko bidez (Wi-Fi `Taldea1` / LAN):** Joan aplikazioaren **Informazioa** fitxara eta sartu DMZ zerbitzariaren helbidea (`http://192.168.20.5:5050/api/v1` edo zure ordenagailuaren tokiko IPa `:5050` atakan) eta sakatu **Gorde eta Egiaztatu**.
- **Oharra:** `5000` eta `5001` atakak **IT Kontrol Zentralarenak** dira; REST APIa beti **`5050`** (edo `:5051` VirtualBox-en) atakan dago.
