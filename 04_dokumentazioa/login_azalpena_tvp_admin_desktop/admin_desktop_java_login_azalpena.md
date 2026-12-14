# Admin Desktop Java (JavaFX) — Login Sistemaren Azalpen Zehatza

Dokumentu honek **Admin Desktop Java (JavaFX) kudeaketa-aplikazioaren** (`01_aplikazioak/admin/admin_desktop_java/admin_desktop_java`) saio-hasiera (login) prozesu osoa azaltzen du: FXML interfazeko elementuetatik hasita, Java kontrolagailu, API bezero eta ereduetatik pasatuz, REST API backend-ean eta datu-basean egiaztapena nola egiten den eta kudeaketa-ingurunea nola abiarazten den arte.

---

## 1. Arkitektura eta Fluxu Orokorra

Admin Desktop Java aplikazioak **ez du zuzenean MySQL datu-basera konektatzen** (`saio-hasiera.fxml`-ean bertan adierazten den bezala: *"Konexioa: REST API · Ez da datu-basera zuzenean konektatzen"*). Autentifikazio guztia **ASP.NET Core REST API** zentralaren bidez (`POST /api/v1/langileak/login`) egiten du, eta UI haria (JavaFX Application Thread) ez blokeatzeko, sare-deiak atzeko planoan exekutatzen ditu `EkintzaAsinkronoak` bidez.

```mermaid
sequenceDiagram
    actor Admin as Kudeatzailea / Admin
    box AliceBlue Admin Desktop Java · JavaFX Bezeroa
        participant App as JatetxeaKudeaketaAplikazioa (Admin)
        participant UI as SaioHasieraKontrolagailua (Admin)
        participant Main as DiseinuNagusiaKontrolagailua (Admin)
        participant Async as EkintzaAsinkronoak (Admin)
        participant Client as ApiBezeroa (Admin)
    end
    box LavenderBlush REST API · Backend ASP.NET Core
        participant Backend as LangileakController (API)
        participant Repo as LangileaRepository (API · NHibernate)
        participant Sec as SegurtasunHelper / JwtHelper (API)
    end

    Note over App,Client: 1. Abiaraztea eta API osasun-egiaztapena
    App->>App: start() -> ApiBezeroa.ingurunetikSortu() -> erakutsiSaioHasiera()
    UI->>Async: initialize() -> eguneratuApiEgoera() (10s Timeline)
    Async->>Client: egiaztatuOsasuna() -> GET /health (fallback URL zerrendarekin)
    Client-->>UI: ApiOsasuna(apiKonektatuta, datuBaseaKonektatuta, mezua)

    Note over Admin,UI: 2. Kredentzialak sartu
    Admin->>UI: usernameField + pinField bete
    Admin->>UI: "Saioa hasi" (signInButton) -> hasiSaioa()
    UI->>UI: erabiltzailea/pina hutsik ez daudela egiaztatu

    Note over UI,Sec: 3. Autentifikazio asinkronoa + Rol egiaztapena
    UI->>Async: EkintzaAsinkronoak.exekutatu(() -> apiClient.saioaHasi(erab, pin))
    Async->>Client: saioaHasi(erabiltzailea, pasahitza)
    Client->>Backend: POST /api/v1/langileak/login { erabiltzailea, pasahitza }
    Backend->>Repo: BilatuLoginAsync(erab, posibleId)
    Repo-->>Backend: Langilea entitatea (MySQL)
    Backend->>Backend: Aktibo == true egiaztatu
    Backend->>Sec: EgiaztatuPin(pasahitza, PasahitzaHash) [BCrypt]
    Sec-->>Backend: true / false (+ berrituBeharDa)
    Backend->>Sec: SortuTokena(langilea, _config) [JWT HS256]
    Backend-->>Client: HTTP 200 JSON { status, data: { langilea, token, ... } }
    Client->>Client: Gson -> KudeatzaileErabiltzailea
    Client->>Client: user.daKudeatzailea() egiaztatu (Admin/Kudeatzailea...)
    Client-->>UI: KudeatzaileErabiltzailea

    Note over UI,Main: 4. Saioa sortu eta lan-eremua ireki
    UI->>UI: healthCheckTimeline.stop()
    UI->>App: erakutsiLanEremua(new KudeatzaileSaioa(langilea, pina))
    App->>Main: diseinu-nagusia.fxml kargatu (KontrolagailuFabrika bidez)
    Main->>Main: hasiTxatPresentzia(TCP:5555), erakutsiLaburpena(), eguneratuZerbitzuEgoera()
```

---

## 2. Inplikatutako Fitxategiak

| Geruza | Fitxategia | Funtzio nagusia login prozesuan |
| :--- | :--- | :--- |
| **Sarrera-puntua** | `.../src/main/java/eus/goierri/jatetxea/admin/Abiarazlea.java` | JavaFX aplikazioa abiarazteko `main()` klase laguntzailea (`Application.launch`). |
| **Aplikazio nagusia** | `.../src/main/java/eus/goierri/jatetxea/admin/JatetxeaKudeaketaAplikazioa.java` | `ApiBezeroa` sortzen du (`ingurunetikSortu()`), `erakutsiSaioHasiera()` eta `erakutsiLanEremua(KudeatzaileSaioa)` eszenak kargatzen ditu. |
| **Konfigurazioa** | `.../src/main/resources/eus/goierri/jatetxea/admin/api.properties` | API URL nagusia (`api.base.url`) eta ordezko URL zerrenda (`api.fallback.urls`). |
| **UI Diseinua (FXML)** | `.../src/main/resources/eus/goierri/jatetxea/admin/fxml/saio-hasiera.fxml` | Login pantailako elementu grafikoak, `fx:id` identifikatzaileak eta `onAction` loturak. |
| **Kontrolagailu-fabrika** | `.../src/main/java/eus/goierri/jatetxea/admin/controller/KontrolagailuFabrika.java` | FXML kontrolagailuei mendekotasunak (`ApiBezeroa`, `JatetxeaKudeaketaAplikazioa`, `KudeatzaileSaioa`) injektatzen dizkie. |
| **Login Kontrolagailua** | `.../src/main/java/eus/goierri/jatetxea/admin/controller/SaioHasieraKontrolagailua.java` | API osasun-egiaztapen periodikoa (`eguneratuApiEgoera`), formularioaren balidazioa, login asinkronoa (`hasiSaioa`) eta errore-mezuak (`erakutsiErrorea`). |
| **Asinkronia** | `.../src/main/java/eus/goierri/jatetxea/admin/api/EkintzaAsinkronoak.java` | 4 hariko daemon `ExecutorService` + JavaFX `Task` bidez sare-eskaerak UI haria blokeatu gabe exekutatzen ditu (`exekutatu`). |
| **API Kontratua** | `.../src/main/java/eus/goierri/jatetxea/admin/api/ApiKontratua.java` | REST API bezeroaren interfazea (`egiaztatuOsasuna`, `saioaHasi`, etab.). |
| **API Bezeroa** | `.../src/main/java/eus/goierri/jatetxea/admin/api/ApiBezeroa.java` | `java.net.http.HttpClient` eta Gson bidez `/health` eta `/langileak/login` deiak egiten ditu eta `daKudeatzailea()` baimena balidatzen du. |
| **API Salbuespena** | `.../src/main/java/eus/goierri/jatetxea/admin/api/ApiSalbuespena.java` | HTTP errore-kodea (`lortuEgoeraKodea()`) eta zerbitzariaren mezua biltzen dituen `IOException` azpiklasea. |
| **Erabiltzaile Eredua** | `.../src/main/java/eus/goierri/jatetxea/admin/model/KudeatzaileErabiltzailea.java` | Langilearen datuak (`id`, `erabiltzailea`, `izena`, `rola`, `aktibo`, `txataAktibo`) eta `daKudeatzailea()` rol-egiaztapena. |
| **Saioaren Egoera** | `.../src/main/java/eus/goierri/jatetxea/admin/KudeatzaileSaioa.java` | Autentifikatutako erabiltzailea, PINa, zerbitzu-egoera eta barne txataren TCP presentzia (`hasiTxatPresentzia`, `5555` portua) gordetzen ditu. |
| **Lan-eremu Nagusia** | `.../src/main/java/eus/goierri/jatetxea/admin/controller/DiseinuNagusiaKontrolagailua.java` | Login ondorengo panel nagusia eta `itxiSaioa()` saioa ixteko metodoa. |
| **Backend API** | `01_aplikazioak/api/backend_rest_api_csharp/Controllers/LangileakController.cs` | `POST /api/v1/langileak/login` endpoint-a (`SaioaHasi`), `LangileaRepository`, `SegurtasunHelper` eta `JwtHelper`. |

---

## 3. Aplikazioaren Abiaraztea eta Eszena Kargatzea

1. `Abiarazlea.main(String[] args)` (`Abiarazlea.java`, 9-11. lerroak) metodoak `Application.launch(JatetxeaKudeaketaAplikazioa.class, args)` exekutatzen du.
2. `JatetxeaKudeaketaAplikazioa.start(Stage primaryStage)` (`JatetxeaKudeaketaAplikazioa.java`, 20-31. lerroak):
   - `stage.setUserData(this)` gordetzen du, gero kontrolagailuek aplikazio nagusiaren instantzia eskuratu dezaten.
   - `apiClient = ApiBezeroa.ingurunetikSortu();` sortzen du (`ApiBezeroa.java`, 70-101. lerroak):
     - `api.properties` fitxategitik `api.base.url` (`http://192.168.20.5:5050/api/v1`) eta `api.fallback.urls` irakurtzen ditu.
     - `API_BASE_URL` ingurune-aldagaia ezarrita badago, hura jartzen du lehen URL gisa eta `api.properties`-ekoa fallback zerrendara pasatzen du.
     - Fallback URL lehenetsiak ere gehitzen ditu (`100.123.223.123:5050`, `192.168.20.10:5050`, `127.0.0.1:5051`, `127.0.0.1:5050`).
   - AtlantaFX `PrimerLight` gaia aplikatu eta `erakutsiSaioHasiera()` deitzen du.
3. `erakutsiSaioHasiera()` -> `kargatuEszena("/eus/goierri/jatetxea/admin/fxml/saio-hasiera.fxml", null, 1180, 760)` (`JatetxeaKudeaketaAplikazioa.java`, 33-52. lerroak):
   - `FXMLLoader`-i `KontrolagailuFabrika` esleitzen dio.
   - `KontrolagailuFabrika.call(SaioHasieraKontrolagailua.class)` (`KontrolagailuFabrika.java`, 23-25. lerroak) metodoak `new SaioHasieraKontrolagailua(apiClient, application)` sortzen du.
   - FXML kargatzean JavaFX-ek automatikoki `@FXML` eremuak injektatu eta `SaioHasieraKontrolagailua.initialize()` exekutatzen du.

![JatetxeaKudeaketaAplikazioa.java — Abiaraztea, erakutsiSaioHasiera() eta erakutsiLanEremua()](irudiak/admin_01_abiaraztea_eszena.png)

---

## 4. Interfazeko Elementuak (`saio-hasiera.fxml`) eta Haien Ekintzak

`saio-hasiera.fxml` fitxategiak bi zatiko txartel bat (`HBox.login-card`) definitzen du: ezkerrean marka-panela (`T1`, `"Jatetxea"`, `"Back-office plataforma"`) eta eskuinean login formularioa (`VBox.login-form-panel`).

| `fx:id` / Elementua | JavaFX Mota | Lotutako eremua / metodoa (`SaioHasieraKontrolagailua.java`) | Funtzioa |
| :--- | :--- | :--- | :--- |
| `apiStatusDot` | `Circle` | `@FXML private Circle apiStatusDot` | API/DB egoeraren adierazle bisuala: `#15803d` (berdea: API+DB), `#d97706` (laranja: egiaztatzen / DB deskonektatuta), `#dc2626` (gorria: API offline). |
| `apiStatusLabel` | `Label` | `@FXML private Label apiStatusLabel` | Konexio-egoeraren testua erakusten du (`"API martxan · DB konektatuta"`, `"APIra konektatu ezinik..."`, etab.). |
| `refreshApiButton` | `Button` | `@FXML private Button refreshApiButton` / `onAction="#eguneratuApiEgoera"` | `"Berritu"` botoia. APIaren osasun-egiaztapena eskuz abiarazten du. |
| `usernameField` | `TextField` | `@FXML private TextField usernameField` | Erabiltzaile-izena (edo langile IDa) sartzeko testu-eremua. |
| `pinField` | `PasswordField` | `@FXML private PasswordField pinField` | Langilearen PINa / pasahitza ezkutuan sartzeko eremua. |
| `errorLabel` | `Label` | `@FXML private Label errorLabel` | Balidazio-erroreak, `"Saioa egiaztatzen..."` egoera edo APIak itzulitako errore-mezuak bistaratzeko etiketa. |
| `signInButton` | `Button` | `@FXML private Button signInButton` / `onAction="#hasiSaioa"` | `"Saioa hasi"` botoi nagusia. `hasiSaioa()` metodoa abiarazten du. |

![saio-hasiera.fxml — Login formularioaren UI elementuak eta onAction loturak](irudiak/admin_02_fxml_interfaz.png)

---

## 5. API Konexioaren Egiaztapena (`eguneratuApiEgoera` eta `egiaztatuOsasuna`)

`SaioHasieraKontrolagailua.initialize()` (`SaioHasieraKontrolagailua.java`, 47-55. lerroak) exekutatzean:
1. Berehala `eguneratuApiEgoera()` deitzen du.
2. `Timeline` bat sortzen du **10 segundoro** `eguneratuApiEgoera()` automatikoki errepikatzeko (`Animation.INDEFINITE`).

`eguneratuApiEgoera()` (58-86. lerroak):
- `healthCheckInProgress` (`AtomicBoolean`) erabiltzen du aldi berean bi egiaztapen ez gainjartzeko.
- `EkintzaAsinkronoak.exekutatu(apiClient::egiaztatuOsasuna, ...)` deitzen du atzeko hari batean.
- `ApiBezeroa.egiaztatuOsasuna()` (`ApiBezeroa.java`, 109-183. lerroak):
  - Uneko `baseUrl`-tik `/api/v1` kendu eta `GET {apiRoot}/health` bidaltzen du (goiburuak: `X-App-Id: kudeaketa_desktop_java`, `X-App-Name: T1 Jatetxea Kudeaketa Desktop`, 2 segundoko timeout-a fallback-ak daudenean).
  - Lehen helbideak huts egiten badu, `candidateUrls` zerrendako gainerako fallback URL guztiak probatzen ditu automatikoki; bat konektatzen bada, `this.baseUrl = candidate` eguneratzen du.
  - Erantzunaren HTTP kodea (`200` edo `503`) eta JSONeko `database` eremua (`"connected"`) aztertzen ditu eta `ApiOsasuna(apiKonektatuta, datuBaseaKonektatuta, mezua)` itzultzen du.

---

## 6. Login-aren Egiaztapena Urratsez Urrats

### 6.1. Bezeroaren Balidazioa (`SaioHasieraKontrolagailua.hasiSaioa`)

Erabiltzaileak `"Saioa hasi"` sakatzean, `SaioHasieraKontrolagailua.hasiSaioa()` (`SaioHasieraKontrolagailua.java`, 89-117. lerroak) exekutatzen da:
1. `erabiltzailea = usernameField.getText().trim()` eta `pina = pinField.getText()` irakurtzen ditu.
2. Bi eremuetako bat hutsik badago (`erabiltzailea.isBlank() || pina.isBlank()`):
   - `erakutsiErrorea("Sartu erabiltzailea eta PINa.")` erakusten du eta gelditzen da.
3. UI blokeoa eta feedback-a:
   - `signInButton.setDisable(true);`
   - `errorLabel.setText("Saioa egiaztatzen...");`
4. Dei asinkronoa abiarazten du:
   ```java
   EkintzaAsinkronoak.exekutatu(
       () -> apiClient.saioaHasi(erabiltzailea, pina),
       langilea -> { ... },
       errorea -> { erakutsiErrorea(errorea.getMessage()); signInButton.setDisable(false); }
   );
   ```

![SaioHasieraKontrolagailua.java — hasiSaioa() balidazioa eta login asinkronoa](irudiak/admin_03_kontrolagailua_signin.png)

### 6.2. HTTP Eskaera eta Erantzunaren Prozesamendua (`ApiBezeroa.saioaHasi` + `bidali`)

`ApiBezeroa.saioaHasi(String erabiltzailea, String pasahitza)` (`ApiBezeroa.java`, 185-201. lerroak):
1. `bidali("POST", "/langileak/login", Map.of("erabiltzailea", erabiltzailea, "pasahitza", pasahitza))` deitzen du (`ApiBezeroa.java`, 312-351. lerroak):
   - `POST {baseUrl}/langileak/login` eskaera eraikitzen du **10 segundoko timeout-arekin**.
   - HTTP goiburuak:
     - `Accept: application/json`
     - `Content-Type: application/json`
     - `X-App-Id: kudeaketa_desktop_java`
     - `X-App-Name: T1 Jatetxea Kudeaketa Desktop`
   - Gorputza Gson bidez serializatzen du: `{"erabiltzailea":"...","pasahitza":"..."}`.
   - Erantzuna HTTP 2xx ez bada, JSONeko `message` ateratzen du eta `ApiSalbuespena(statusCode, message)` jaurtitzen du (`"API errorea (401): ..."`).
   - JSONeko `status` eremua `"error"` bada, `IOException(message)` jaurtitzen du.
2. Erantzuneko `data` objektua eta barruko `langilea` JSON objektua ateratzen ditu (`erantzunObjektua(response, "data")`).
3. `gson.fromJson(employee, KudeatzaileErabiltzailea.class)` bidez Java eredura bihurtzen du.
4. **Rol-baimenaren egiaztapena bezeroan (`KudeatzaileErabiltzailea.daKudeatzailea()`)**:
   - `KudeatzaileErabiltzailea.java` (14-20. lerroak) metodoak egiaztatzen du langilearen `rola` (minuskuletan eta espaziorik gabe) multzo honetakoa den:
     - `admin`, `adminit`, `administrator`, `kudeatzailea`, `kudeatzaile`, `jabea`, `jabe`, `owner`.
   - Ez bada baimendutako rola (adibidez `Zerbitzaria`, `Sukaldaria`, `Barrakoa` edo `Biltegikoa`), `IOException("Kudeatzaile edo administratzaile baimena behar da.")` jaurtitzen du eta sarbidea ukatzen du, nahiz eta pasahitza zuzena izan.

![ApiBezeroa.java (saioaHasi) eta KudeatzaileErabiltzailea.java (daKudeatzailea)](irudiak/admin_04_apibezeroa_eta_rola.png)

### 6.3. Backend REST API-aren Egiaztapena (Zerbitzaria + MySQL)

Eskaera `01_aplikazioak/api/backend_rest_api_csharp/Controllers/LangileakController.cs` fitxategiko `SaioaHasi([FromBody] LangileLoginDto dto)` metodora iristen da (45-97. lerroak):

1. **Sarrera balidatzea**: `Erabiltzailea` eta `Pasahitza` (edo `Pin`) hutsik ez daudela egiaztatzen du; bestela **HTTP 400**.
2. **Datu-baseko bilaketa (`LangileaRepository.BilatuLoginAsync`, 26-31. lerroak)**:
   - NHibernate bidez MySQL-en bilatzen du: `!l.Ezabatua && (l.Erabiltzailea == erabiltzailea || l.Id == posibleId)`.
   - Ez bada aurkitzen -> **HTTP 401 Unauthorized** (`"Erabiltzailea edo PINa ez da zuzena."`).
3. **Egoera aktiboa egiaztatzea**:
   - `!langilea.Aktibo` bada -> **HTTP 401 Unauthorized** (`"Langile hau desgaituta dago."`).
4. **PIN/Pasahitzaren egiaztapena (`SegurtasunHelper.EgiaztatuPin`, 23-54. lerroak)**:
   - Gordetako `PasahitzaHash` BCrypt formatukoa bada (`$2a$`, `$2b$`, `$2y$`, `$2x$`), `BCrypt.Net.BCrypt.Verify(garbia, gordea)` erabiltzen du.
   - Testu laua bazen, zuzenean konparatzen du eta zuzena bada `LangileaRepository.EguneratuHashAsync(...)` bidez BCrypt hash-era (`WorkFactor = 11`) migratzen du automatikoki.
   - Okerra bada -> **HTTP 401 Unauthorized** (`"PIN edo pasahitz okerra. Mesedez, idatzi zure 4 digituko PIN propioa."`).
5. **JWT Tokena eta Erantzuna (`JwtHelper.SortuTokena`, 58-87. lerroak)**:
   - HS256 JWT Bearer tokena sortzen du (8 orduko iraungitzearekin) langilearen claim-ekin (`sub`, `unique_name`, `name`, `role`, `erabiltzailea`, `saila`).
   - `AplikazioMonitoreZerbitzua.ErregistratuErabiltzailea(appId, langileaDto.Izena)` erregistratzen du.
   - **HTTP 200 OK** itzultzen du `LoginEmaitzaDto` datuekin (`arrakasta`, `mezua`, `langilea`, `token`, `tokenMota`, `iraungitzeData`).

![LangileakController.cs — POST /api/v1/langileak/login (SaioaHasi)](irudiak/backend_01_langileak_login.png)

![SegurtasunHelper.cs — EgiaztatuPin() BCrypt egiaztapena eta migrazioa](irudiak/backend_02_bcrypt_egiaztapena.png)

---

## 7. Saioa Hasi Ondoren eta Saioa Ixtea (Logout)

`apiClient.saioaHasi(erabiltzailea, pina)` ondo amaitzean, `SaioHasieraKontrolagailua.hasiSaioa()` metodoaren arrakasta-callback-ak (102-112. lerroak) honakoa egiten du:
1. `healthCheckTimeline.stop()` — login pantailako 10 segundoko egiaztapen-tenporizadorea gelditzen du.
2. `new KudeatzaileSaioa(langilea, pina)` saio-objektua sortzen du (`KudeatzaileSaioa.java`, 36-39. lerroak), autentifikatutako `KudeatzaileErabiltzailea` eta sartutako `pina` gordez.
3. `application.erakutsiLanEremua(session)` deitzen du (`JatetxeaKudeaketaAplikazioa.java`, 37-39. lerroak), `diseinu-nagusia.fxml` kargatuz eta `KontrolagailuFabrika` bidez `DiseinuNagusiaKontrolagailua` sortuz.
4. `DiseinuNagusiaKontrolagailua.initialize()` (`DiseinuNagusiaKontrolagailua.java`, 44-58. lerroak):
   - Erabiltzailearen izena eta rola erakusten ditu (`userLabel`, `bistaratzekoIzena()`).
   - `session.hasiTxatPresentzia(ebatziTxatOstalaria())` abiarazten du: atzeko hari batean (`admin-chat-presence`) TCP `5555` portura konektatzen da eta `client.authenticate1T(user.erabiltzailea, pin)` bidez barne txatean autentifikatzen da (`KudeatzaileSaioa.java`, 95-177. lerroak).
   - `erakutsiLaburpena()` (`laburpena.fxml`) eta `eguneratuZerbitzuEgoera()` (`GET /api/v1/system/service-status`) kargatzen ditu.

**Saioa ixtea (`DiseinuNagusiaKontrolagailua.itxiSaioa`, 123-138. lerroak)**:
- Uneko azpi-pantaila garbitzen du (`activeController.garbitu()`).
- `session.geldituTxatPresentzia()` bidez TCP txat bezeroa deskonektatzen du.
- `application.erakutsiSaioHasiera()` deitzen du berriro `saio-hasiera.fxml` eszenara itzultzeko.

![DiseinuNagusiaKontrolagailua.java — initialize() (txat presentzia) eta itxiSaioa()](irudiak/admin_05_saioa_eta_logout.png)

---

## 8. Ohar Teknikoak eta Segurtasun Xehetasunak

- **Rol-kontrola bikoitza vs bezeroan**: REST APIaren `POST /api/v1/langileak/login` endpoint-a bezero guztientzat komuna da (TPV, Android, Web, Admin Desktop), eta edozein langile aktiboren kredentzialak balidatzen ditu. Admin Desktop aplikazioak, beraz, `ApiBezeroa.saioaHasi()` barruan `KudeatzaileErabiltzailea.daKudeatzailea()` deitzen du kudeatzaile/administratzaile rolik ez duten langileei sarbidea blokeatzeko.
- **Fallback URL sistema**: TPV C# aplikazioarekin alderatuta (`appsettings.json`-eko URL bakarra), Java aplikazioak `api.fallback.urls` zerrenda probatzen du automatikoki `egiaztatuOsasuna()` bidez, eta erantzuten duen lehen REST API helbidera aldatzen da (`this.baseUrl = candidate`).
- **JWT tokena eta saioa**: Backend-ak `token` (JWT Bearer) itzultzen badu ere, `ApiBezeroa.saioaHasi()` metodoak `data.langilea` bakarrik erauzten du eta ez du `Authorization: Bearer` goibururik gordetzen ondorengo eskaeretarako; bezeroaren identifikazioa `X-App-Id` eta `X-App-Name` goiburuekin egiten da, eta PINa `KudeatzaileSaioa`-n gordetzen da barne txat TCP zerbitzarian (`5555` portua) autentifikatzeko.
