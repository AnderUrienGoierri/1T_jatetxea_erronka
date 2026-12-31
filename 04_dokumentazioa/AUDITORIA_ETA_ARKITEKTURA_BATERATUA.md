# 1T Jatetxea — Auditoria, Arkitektura Bateratua eta Segurtasun Erreferentzia

Dokumentu hau **1T Jatetxea** monorepositorio osoaren auditoria teknikoaren emaitza eta **egia-iturri bakarra (Single Source of Truth)** da. IP helbide, portu, zerbitzu, kontratu eta segurtasun-arau guztiak hemen finkatuta daude.

---

## 1. Erabaki Arkitektoniko Kanonikoak

| Eremua | Erabaki Ofiziala | Oharrak |
| :--- | :--- | :--- |
| **Barneko Txata** | **Java NDJSON `:5555`** (`01_aplikazioak/txat_java_app/TxatAplikazioa`) | Desktop C# TPV, JavaFX KDS/BDS/Biltegia, Admin Desktop eta Android Komandera aplikazio guztiek protokolo hau hitz egiten dute. Docker Compose bietan integratuta dago (`chat-java/Dockerfile`). `TxatZerb/` (C#) etorkizuneko WIP gisa gordeta dago. Legacy Node Socket.IO (`:3001`) kenduta. |
| **Admin IT Zentrala** | **Rust `:5001`** (`01_aplikazioak/admin/admin_IT_zentrala_rust`) | Ofiziala eta kanonikoa (`build_release.ps1` bidez eraikia). `.NET` web zerbitzaria (`:5000`) `net11.0`-tik **`net10.0`**-ra jaitsita mantentzen da CI bateragarritasunerako. `launcher/` (WinForms zaharra) kenduta. |
| **Docker Compose** | Bi fitxategi kanoniko: erroko `docker-compose.yml` eta `03_laborategi_fisikoa/docker-compose.dmz.yml` | Beste 4 kopia zaharkitu/erredundante kenduta (`1T_Jatetxea_Entorno_Birtuala/docker-compose*.yml`, `odoo_erp/docker-compose.yml`). |
| **Datu-basea** | **MySQL 8.4** (`14` taula + `3` bista) | `--default-authentication-plugin` flag kenduta eta `--mysql-native-password=ON` erabilita. |
| **Artefakto Binarioak** | **Git-etik kanpo** | `publish_win_x64/`, `tpv_app.zip`, `TxatZerb/publish_win64/` eta erroko `Admin_IT_Zentrala.exe` kenduta (~243 MB garbituta) eta `.gitignore`-n blokeatuta. |

---

## 2. Sare, VLAN eta IP Matrize Kanonikoa

| Nodoa | Sarea / VLAN | NIC / Interfazea | IP Bateratua | VBox NAT (127.0.0.1) | Zerbitzu Nagusiak |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Goierri Gateway** | WAN (`VLAN 30`) | — | `192.168.115.254` | — | Internet irteera |
| **OPNsense 25.7** | WAN / LAN / DMZ | `re2` WAN, `re0` LAN, `re1` OPT1/DMZ | `192.168.115.159` / `192.168.10.1` / `192.168.20.1` | Web `:8443`, SSH `:2231` | Suebakia, routing, NAT |
| **Windows Server 2025** | LAN (`VLAN 10`) | Ethernet | `192.168.10.5` | RDP `:3391`, MySQL `:3309`, SSH `:2232` | AD (`jatetxea.local`), DNS, DHCP, MySQL 8.4 (`:3306`) |
| **Windows 11 Pro** | LAN (`VLAN 10`) | Ethernet | `192.168.10.10` | RDP `:3392`, SSH `:2222` | Bezero appak, kudeaketa tresnak |
| **Ubuntu Server (DMZ)** | DMZ (`VLAN 20`) | `enp1s0` | `192.168.20.5` | API `:5051`, Web `:8088`, SSH `:2230` | Docker: REST API (`:5050`), Web PHP 8.4 (`:80`), Java NDJSON Txat (`:5555`), Odoo (`:8070`), phpMyAdmin (`127.0.0.1:8081`) |
| **Linksys Wi-Fi AP** | DMZ (`VLAN 20`) | AP / Bridge | `192.168.20.2` | — | Wi-Fi `Taldea1` (WPA2-AES) |
| **Cisco SG200-50** | MGMT (`VLAN 1`) | SVI | `192.168.1.254` | — | VLAN 10/20/30 kommutazioa |

**Suebaki arau kritikoa:** OPNsense-k DMZ (`192.168.20.0/24`) -> LAN (`192.168.10.0/24`) trafiko guztia blokeatzen du, **`192.168.20.5 -> 192.168.10.5:3306` (TCP)** salbuespen bakarrarekin.

---

## 3. Zerbitzu eta Ataka Matrize Kanonikoa

| Zerbitzua | Lokala (Docker / Ostalaria) | Docker Barruko Helbidea | DMZ Fisikoa (`192.168.20.5`) | VBox NAT (`127.0.0.1`) | Binding Segurua |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Admin IT Zentrala (Rust)** | `http://127.0.0.1:5001` | *(ostalaria)* | — | — | `ADMIN_IT_BIND_HOST=127.0.0.1` |
| **Admin IT Zentrala (.NET 10)** | `http://127.0.0.1:5000` | *(ostalaria)* | — | — | `ADMIN_IT_BIND_HOST=127.0.0.1` |
| **ASP.NET Core REST API** | `http://localhost:5050` | `http://jatetxea-api:5000` | `http://192.168.20.5:5050` | `http://127.0.0.1:5051` | Fallback portua `:5050` |
| **Java NDJSON Txat** | `tcp://localhost:5555` | `tcp://jatetxea-chat:5555` | `tcp://192.168.20.5:5555` | `tcp://127.0.0.1:5555` | `TXAT_ALLOW_DEMO_FALLBACK=false` |
| **Web PHP 8.4 Publikoa** | `http://localhost:8085` | `http://jatetxea-web:80` | `http://192.168.20.5:80` | `http://127.0.0.1:8088` | Zero Direct DB Access + `.htaccess` |
| **Sukaldea KDS Web TV** | `http://localhost:8086` | `http://jatetxea-kds-tv:80` | — | — | XSS babestuta, `DELETE` kenduta |
| **Odoo 17 ERP** | `http://localhost:8070` | `http://jatetxea-odoo:8069` | `http://192.168.20.5:8070` | `http://127.0.0.1:8069` | `list_db = False` |
| **MySQL 8.4 (`jatetxea_db`)** | `127.0.0.1:3308` | `jatetxea-db:3306` | `192.168.10.5:3306` | `127.0.0.1:3309` | `${BIND_HOST:-127.0.0.1}` |
| **PostgreSQL 15 (Odoo DB)** | `127.0.0.1:5432` | `db-odoo:5432` | — | — | `${BIND_HOST:-127.0.0.1}` |
| **phpMyAdmin** | `http://127.0.0.1:8081` | `phpmyadmin:80` | `127.0.0.1:8081` (SSH tunel) | — | Auto-login kenduta |
| **Adminer** | `http://127.0.0.1:8082` | `adminer:8080` | — | — | Auth bypass kenduta |

---

## 4. Segurtasun Neurriak eta `.env` Konfigurazioa

1. **Zero Secret Leakage:** Sekretu eta pasahitz guztiak `.env` edo ingurune-aldagaien bidez injektatzen dira (ikus erroko [`.env.example`](../.env.example)).
2. **REST API JWT + RBAC:**
   - `POST /api/v1/langileak/login` endpoint-ak HS256 JWT tokena itzultzen du (`ValidAlgorithms` finkatuta).
   - `JwtHelper` ingurune-aldagaitik (`JWT_SECRET_KEY`, min 32 karaktere) irakurtzen du gakoa; ekoizpenean hutsik badago ez du abiarazten.
   - `GET /api/v1/langileak` publiko mantentzen da login avatarrentzat baina **PII (`nanDni`, `emaila`) maskaratuta** eta aktibo dauden langileekin bakarrik autentifikatu gabe badago.
   - `GET /api/v1/platerak`, `GET /api/v1/mahaiak`, `GET /api/v1/mahaiak/disponibleak`, `POST /api/v1/erreserbak`, `GET/POST /api/v1/iritziak` eta `GET /api/v1/txostenak/platerak-bilatu` publikoak dira Web PHP-rentzat; KDS pantailentzat `GET /api/v1/eskaerak` eta egoera aurrerapena baimenduta daude (baina `Kobratua` / `Ezeztatua` eta `DELETE` operazio guztiek JWT behar dute).
   - Gainontzeko mutazio eta datu pribatuek (`langileak` kudeaketa + `/txata` + `/aktibo`, `bezeroak`, `fakturak`, `lehengaiak`, `hornitzaileak`, `txata`, `api-logak/fitxategia*`, `txostenak/laburpena`, `txostenak/auditoria-segurua`) `[Authorize]` eta rolen kontrola dute.
3. **Admin IT Zentrala (Rust `:5001` & .NET `:5000`):**
   - Lehenetsiz `127.0.0.1` interfazean entzuten dute (`ADMIN_IT_BIND_HOST`).
   - CORS `localhost`/`127.0.0.1` jatorrietara mugatuta.
   - `ADMIN_IT_API_TOKEN` ezartzen bada, `POST` kontrol-ruta guztiek `Authorization: Bearer <token>` eskatzen dute (eta `127.0.0.1` ez den beste interfaze batean bind egitea ukatzen da tokenik gabe).
   - Komando-injekzioak (`vbox`, `docker`, `env/switch`), Path Traversal (`open-folder`) eta XSS (`index.html`) zuzenduta.
4. **Java NDJSON Txata (`:5555`):**
   - `"admin"` backdoor pasahitza kenduta; `TXAT_ALLOW_DEMO_FALLBACK=false` lehenetsiz.
   - `DM:` eta talde-geletan `hasRoomAccess()` RBAC bermatuta (baita `HISTORY_REQ` eskaeretan ere).
   - `avatarColor` regex balidazioa (CSS injekzioaren aurka) eta socket denbora-muga / 64 KB lerro-muga.
5. **Bezero Aplikazioak (TPV, JavaFX, Android, Web PHP):**
   - TPV C#, JavaFX Core, Admin Desktop eta Android Komanderak JWT Bearer tokena gorde eta bidaltzen dute.
   - Android `HttpLoggingInterceptor.Level.NONE` (PIN eta PAN/CVV ez dira Logcat-en idazten) eta `allowBackup="false"`.
   - Web PHP: `.htaccess` bidez `.env` eta barne-partzialak babestuta, CSRF tokena formularioetan, `json_encode()` JS aldagaietan, `Host` header balidazioa eta XSS babesa `karta.js`-en.

---

## 5. Konpondutako Kontratu eta Bug Nagusien Laburpena

1. **API <-> Admin Desktop:** `PUT /api/v1/langileak/{id}/txata` eta `PUT /api/v1/langileak/{id}/aktibo` gehituta; `TxataAktibo` DTO mapeoa eta `EguneratuAsync` zuzenduta.
2. **API <-> Android TV KDS:** `Eskaera.kt` camelCase (`mahaiZenbakia`, `mahaiaId`, `langileIzena`) mapeoarekin zuzenduta (`"Mahaia -"` arazoa konponduta).
3. **API <-> KDS / Eskaerak:** `"Prestatzen"`/`"Martxan"` -> `"Sukaldean"` zuzenduta (lehen `"Prestatua"` bihurtzen zuen); `DELETE /eskaerak/{id}` stocka itzuli eta mahaia askatzen du (`Kobratua` babestuz); `MySqlException` 503 filtroa konexio-erroreetara mugatuta; `Itxaron` `0..5000ms` mugatuta; `FakturaRepository` `Ordaindua` egoerara iragazita.
4. **Desktop C# TPV:** BEZ %10 barneratua kalkulu bateratua (`EskaeraForm`), `Barrakoa` edari-azpikategoria guztiak baimenduta, `BidaliSukalderaAsync` egiaztapena, `CartItem` bikoiztua kenduta, `HttpClient`/`TcpClient` ihesak zuzenduta.
5. **JavaFX Core:** `BaseLoginController` `KeyEvent` iragazkia `Scene`-tik kentzen da pantaila aldatzean (Biltegian zenbakiak idazteko arazoa konponduta); `desktop_javafx_parent/pom.xml`-ek `TxatAplikazioa` integratzen du eta JavaFX `21.0.6`-ra bateratuta dago.
6. **Rust IT Zentrala:** UTF-8 karaktere-mugako panikoak (`setup.rs`, `api_logs.rs`) zuzenduta (`RwLock` pozoitzea saihestuz); 90 lerroko bloke bikoiztua kenduta (`topology.rs`); `1Taldea1` pasahitza kenduta; `20UP` -> `10UP` eta `192.168.20.2` / `192.168.115.159` zuzenduta.
7. **Docker & CI/CD:** `docker/api/Dockerfile` bidea (`api/backend_rest_api_csharp`), `TxatZerb/Dockerfile` proiektu-izena, `docker-compose.dmz.yml` API ataka (`:5000`), MySQL 8.4 flag-a, Adminer auth bypass eta `.github/workflows/ci.yml` (`net10.0`, Rust, `TxatZerb`, Compose check eta sekretu-eskaner zorrotza) konponduta.
8. **Higienea & Duplikatuak:** `planner/`, `launcher/`, `gradle/gradle/`, PDF/properties bikoiztuak, `.pyc`/`.bak`, dead JS/Java, Docker Compose erredundanteak eta ~243 MB binario konpilatu kenduta.
