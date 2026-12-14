# TPV C# (Windows Forms) — Login Sistemaren Azalpen Zehatza

Dokumentu honek **TPV C# mahaigaineko aplikazioaren** (`01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp`) saio-hasiera (login) prozesu osoa azaltzen du: interfazeko osagaietatik hasita, deitzen diren `.cs` fitxategi eta metodo guztietatik pasatuz, REST API backend-ean eta datu-basean egiaztapena nola egiten den arte.

---

## 1. Arkitektura eta Fluxu Orokorra

TPV C# aplikazioak **ez du zuzenean MySQL datu-basera konektatzen**. Autentifikazio guztia **ASP.NET Core REST API** zentralaren bidez (`POST /api/v1/langileak/login`) egiten du, HTTP/JSON eskaerak erabiliz.

```mermaid
sequenceDiagram
    actor Langilea as Langilea (TPV)
    box AliceBlue TPV · WinForms Bezeroa
        participant UI as LoginForm (TPV)
        participant Main as FormNagusia (TPV)
        participant API_Client as ApiService (TPV)
    end
    box LavenderBlush REST API · Backend ASP.NET Core
        participant Backend as LangileakController (API)
        participant Repo as LangileaRepository (API · NHibernate)
        participant Sec as SegurtasunHelper / JwtHelper (API)
    end

    Note over UI,API_Client: 1. Abiaraztea eta API/DB egiaztapena
    UI->>API_Client: CheckHealthAsync() -> GET /health
    API_Client-->>UI: (apiOk, dbOk, mezua)
    UI->>API_Client: GetLangileakAsync() -> GET /api/v1/langileak
    API_Client-->>UI: List<LangileaDto>
    UI->>UI: BistaratuLangileak() (Aktibo && DaBaimendua)

    Note over Langilea,UI: 2. Langilea hautatu eta PINa sartu
    Langilea->>UI: Avatar txartela klikatu -> HautatuLangilea()
    Langilea->>UI: Teklatu numerikoa / teklatu fisikoa -> KeypadBotoiaKlikatua()
    Langilea->>UI: "HASI SAIOA" botoia edo Enter -> LoginExekutatuAsync()

    Note over UI,Sec: 3. Autentifikazioa API bidez
    UI->>API_Client: LoginAsync(erabiltzailea, _pin)
    API_Client->>Backend: POST /api/v1/langileak/login { erabiltzailea, pasahitza }
    Backend->>Repo: BilatuLoginAsync(erab, posibleId)
    Repo-->>Backend: Langilea entitatea (MySQL)
    Backend->>Backend: Aktibo == true egiaztatu
    Backend->>Sec: EgiaztatuPin(pasahitza, PasahitzaHash) [BCrypt]
    Sec-->>Backend: true / false (+ berrituBeharDa)
    Backend->>Sec: SortuTokena(langilea, _config) [JWT HS256]
    Backend-->>API_Client: HTTP 200 ApiResponse<LoginEmaitzaDto>
    API_Client-->>UI: (arrakasta: true, mezua, langilea)

    Note over UI,Main: 4. Saioa gorde eta pantaila nagusia ireki
    UI->>API_Client: EzarriUnekoLangilea(izena, erabiltzailea, rola)
    UI->>Main: new FormNagusia(sesioLangilea, _api).Show()
    UI->>UI: Hide()
```

---

## 2. Inplikatutako Fitxategiak

| Geruza | Fitxategia | Funtzio nagusia login prozesuan |
| :--- | :--- | :--- |
| **Sarrera-puntua** | `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Program.cs` | Aplikazioa abiarazten du eta `LoginForm` irekitzen du hasierako leiho gisa. |
| **Konfigurazioa** | `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/appsettings.json` | REST APIaren helbidea definitzen du (`ApiBaseUrl`). |
| **UI Diseinua** | `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Forms/Login/LoginForm.Designer.cs` | Login pantailako kontrol estatiko guztiak (goiko barra, avatar gunea, PIN puntuak, teklatu numerikoa, egoera-testua eta login botoia). |
| **UI Logika** | `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Forms/Login/LoginForm.cs` | Konexio-egiaztapena, avatarren sorkuntza dinamikoa, PINaren kudeaketa, gertaeren lotura eta login-aren exekuzioa. |
| **API Kontratua** | `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Services/IApiService.cs` | Bezeroaren API metodoen interfazea (`CheckHealthAsync`, `GetLangileakAsync`, `LoginAsync`, `EzarriUnekoLangilea`). |
| **API Bezeroa** | `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Services/ApiService.cs` | `HttpClient` bidezko deiak (`/health`, `langileak`, `langileak/login`) eta saioaren HTTP goiburuen kudeaketa. |
| **DTO Ereduak** | `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Models/Models.cs` | `ApiResponse<T>`, `LangileaDto` eta `LoginEmaitzaDto` klaseak JSON deserializaziorako. |
| **Pantaila Nagusia** | `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Forms/FormNagusia/FormNagusia.cs` | Login arrakastatsuaren ondoren irekitzen den shell nagusia eta saioa ixteko (`mnuSaioaItxi`) fluxua. |
| **Backend API** | `01_aplikazioak/api/backend_rest_api_csharp/Controllers/LangileakController.cs` | `POST /api/v1/langileak/login` endpoint-a (`SaioaHasi` metodoa). |
| **Backend Repository** | `01_aplikazioak/api/backend_rest_api_csharp/Repositories/LangileaRepository.cs` | NHibernate bidez MySQL-en langilea bilatzen (`BilatuLoginAsync`) eta hash-a eguneratzen (`EguneratuHashAsync`) du. |
| **Backend Segurtasuna** | `01_aplikazioak/api/backend_rest_api_csharp/Helpers/SegurtasunHelper.cs` eta `JwtHelper.cs` | BCrypt PIN egiaztapena (`EgiaztatuPin`), migrazio automatikoa eta JWT HS256 token sorkuntza (`SortuTokena`). |

---

## 3. Aplikazioaren Abiaraztea

`Program.cs` fitxategiko `Main()` metodoak (6-19. lerroak) High-DPI ezarpenak konfiguratu, `TpvLogger.Info("APP_HASI", ...)` erregistratu eta zuzenean login leihoa abiarazten du:

```csharp
Application.Run(new Forms.LoginForm());
```

![Program.cs — Aplikazioaren abiaraztea eta LoginForm irekitzea](irudiak/tpv_01_program_abiaraztea.png)

`LoginForm` eraikitzailean (`LoginForm.cs`, 45-376. lerroak):
1. `InitializeComponent()` exekutatzen da (`LoginForm.Designer.cs`-eko kontrol guztiak sortzeko).
2. `_api = new ApiService();` instantziatzen da. Honek `LoadBaseUrlFromConfig()` deitzen du (`ApiService.cs`, 75-101. lerroak), lehentasun ordena honetan API URL-a bilatuz:
   - `API_BASE_URL` ingurune-aldagaia.
   - `appsettings.json` fitxategiko `ApiBaseUrl` propietatea (adib. `http://192.168.20.5:5050/api/v1`).
   - Balio lehenetsia: `http://127.0.0.1:5050/api/v1`.
3. `SortuHttpClient(_baseUrl)` metodoak (`ApiService.cs`, 31-42. lerroak) `HttpClient` sortzen du **2.5 segundoko timeout-arekin** eta goiburu lehenetsi hauekin:
   - `X-App-Id: csharp_tpv`
   - `X-App-Name: C# TPV Areto & Kutxazaina`
   - `User-Agent: Jatetxea.Desktop/1.0 (WindowsForms .NET10)`
4. Kontrol dinamikoak gehitzen dira (`_pnlOfflineNotice`, `_pnlTopStatus`, `_autoKonexioTimer`) eta `Load` gertaeran (`LoginForm.cs`, 336-345. lerroak) `SaiatuKonektatzenAsync(eskuz: false)` exekutatzen da.

---

## 4. Interfazeko Elementuak eta Haien Ekintzak

### 4.1. Goiko Barra (`pnlTopBar` / `tblTopBar`)

| Kontrol izena | Mota | Fitxategia | Funtzioa eta lotutako metodoa |
| :--- | :--- | :--- | :--- |
| `lblLogo`, `lblBrand`, `lblZerbitzariak` | `Label` | `LoginForm.Designer.cs` | T1 monograma (GDI+ bidez `Theme.DrawT1Logo`), `"T1 JATETXEA"` izenburua eta `"Zerbitzariak"` etiketa. |
| `_lblApiStatusDot` | `Label` (dinamikoa) | `LoginForm.cs` (124-139) | Egoera-puntu koloreduna: berdea (konektatuta), laranja (egiaztatzen), gorria (deskonektatuta). |
| `_lblApiStatusText` | `Label` (dinamikoa) | `LoginForm.cs` (141-151) | API/DB egoera-testua (`"API: Egiaztatzen..."`, `"API: Konektatuta"`, `"API: Deskonektatuta"`, etab.). |
| `_lblApiAddress` | `Label` (dinamikoa) | `LoginForm.cs` (153-165) | Uneko `_api.BaseUrl` helbidea erakusten du (`ToolTip` batekin). |
| `_btnTopFreskatu` | `Button` (dinamikoa) | `LoginForm.cs` (167-183) | `"Freskatu"` botoia. `Click` -> `SaiatuKonektatzenAsync(eskuz: true)`. |

### 4.2. Erdiko Login Txartela (`pnlCard` / `tblCard`)

| Kontrol izena | Mota | Fitxategia | Funtzioa eta lotutako metodoa |
| :--- | :--- | :--- | :--- |
| `pnlAvatarHost` / `pnlAvatars` | `Panel` | `LoginForm.Designer.cs` + `LoginForm.cs` (462-649) | Langileen avatar txartel horizontalak (dinamikoki sortuak `BistaratuLangileak()` metodoan). Avatar bakoitzak (`pnlCardItem`, `lblCircle`, `lblName`, `lblRole`) `Click` gertaeran `HautatuLangilea(l)` deitzen du. |
| `_pnlOfflineNotice` eta `_btnOfflineRetry` | `TableLayoutPanel` / `Button` | `LoginForm.cs` (51-104) | APIa edo DBa deskonektatuta dagoenean `pnlAvatars`-en gainean bistaratzen da. `"Berriz konektatu"` botoiak `SaiatuKonektatzenAsync(eskuz: true)` deitzen du. |
| `lblPinTitle` | `Label` | `LoginForm.Designer.cs` | Egoeraren arabera testua aldatzen du (`"SARTU PIN ZENBAKIA"` konektatuta dagoenean; errore-titulua offline dagoenean). |
| `pnlPinDots` (`lblDot1`..`lblDot4`) | `Panel` / `Label` | `LoginForm.Designer.cs` + `LoginForm.cs` (378-402) | 4 zirkulu GDI+ bidez margotuta (`SetupPinDotsPaint()`). Sartutako `_pin.Length`-ren arabera beteak edo hutsak agertzen dira (`FreskatuPinDots()`). |
| `pnlKeypad` (`btnKey0`..`btnKey9`, `btnKeyClear`, `btnKeyBack`) | `TableLayoutPanel` / `Button` | `LoginForm.Designer.cs` + `LoginForm.cs` (404-418) | Ukipen-pantailarako teklatu numerikoa. `LotuTeklatuBotoiak()` metodoak botoi guztiak `KeypadBotoiaKlikatua(txt)` metodora lotzen ditu. |
| `lblStatus` | `Label` | `LoginForm.Designer.cs` + `LoginForm.cs` (288-295) | Errore eta egoera mezuak erakusten ditu. APIa deskonektatuta badago, gainean klikatzean `SaiatuKonektatzenAsync(eskuz: true)` exekutatzen du. |
| `btnLogin` | `Button` | `LoginForm.Designer.cs` + `LoginForm.cs` (276-286) | Botoi nagusia (`"HASI SAIOA"` edo `"BERRIZ SAIATU (Konektatu)"`). Konektatuta badago `LoginExekutatuAsync()` deitzen du; bestela `SaiatuKonektatzenAsync(eskuz: true)`. |

### 4.3. Teklatu Fisikoaren Laguntza (`KeyDown`)

`LoginForm.cs` (298-334. lerroak) fitxategian `KeyPreview = true` ezarrita dago, teklatu fisikoa ere onartzeko:
- `0`-`9` edo `NumPad0`-`NumPad9` -> `KeypadBotoiaKlikatua(digit)`
- `Back` -> `KeypadBotoiaKlikatua("←")`
- `Escape` -> `KeypadBotoiaKlikatua("Clear")`
- `Enter` -> konektatuta badago `LoginExekutatuAsync()`, bestela `SaiatuKonektatzenAsync(eskuz: true)`
- `F5` -> `SaiatuKonektatzenAsync(eskuz: true)`

---

## 5. Hasierako Konexioa eta Langileen Karga (`SaiatuKonektatzenAsync`)

Pantaila irekitzean (`Load` gertaeran) edo freskatzean, `LoginForm.SaiatuKonektatzenAsync(bool eskuz)` (`LoginForm.cs`, 678-835. lerroak) exekutatzen da:

1. **API eta DB osasun-egiaztapena**: `_api.CheckHealthAsync()` (`ApiService.cs`, 107-156. lerroak) deitzen du.
   - `GET {origin}/health` eskaera bidaltzen du (2.5s timeout).
   - **HTTP 200**: `(ApiMartxan: true, DatuBaseaMartxan: true)`.
   - **HTTP 503**: `(ApiMartxan: true, DatuBaseaMartxan: false)` — APIa martxan baina MySQL deskonektatuta.
   - **Bestelako errorea / salbuespena**: `(ApiMartxan: false, DatuBaseaMartxan: false)`.
2. **Offline kasuan**: `_pnlOfflineNotice` bistaratzen da, `pnlAvatars` ezkutatzen da, eta `_autoKonexioTimer` (3 segundoro, `LoginForm.cs`, 194-214. lerroak) automatikoki saiatzen da berriro konektatzen.
3. **Langileak eskuratzea**: APIa eta DBa ondo badaude, `_api.GetLangileakAsync()` (`ApiService.cs`, 177-189. lerroak) deitzen da -> `GET /api/v1/langileak`.
4. **Iragazketa eta bistaratzea (`BistaratuLangileak`, 462-649. lerroak)**:
   - Soilik `Aktibo == true` eta `DaBaimendua(l) == true` diren langileak erakusten dira.
   - `DaBaimendua(LangileaDto l)` (441-450. lerroak) metodoak TPVan onartutako rolak iragazten ditu:
     - `Zerbitzaria` (lehentasuna 1)
     - `Barrakoa` (lehentasuna 2)
     - `AdminIT` / `Admin` (lehentasuna 3)
     - `Kudeatzailea` (lehentasuna 4)
     - *(Sukaldaria eta Biltegikoa kanpoan geratzen dira TPV login pantailan).*
   - Lehenetsitako langilea hautatzen da automatikoki (`mikel_zerb` edo zerrendako lehena) `HautatuLangilea(lehenetsia)` bidez.

![LoginForm.cs — Rol-baimenak (DaBaimendua) eta langileen iragazketa](irudiak/tpv_02_rolak_eta_iragazketa.png)

---

## 6. Login-aren Egiaztapena Urratsez Urrats

### 6.1. PINa sartzea (`KeypadBotoiaKlikatua`)

`LoginForm.cs` (842-869. lerroak):
- APIa konektatuta ez badago edo langilerik hautatu ez bada, errore-mezua erakusten du eta itzultzen da.
- `"Clear"` / `"X"` -> `_pin = string.Empty`.
- `"←"` / `"<-"` -> azken digitua ezabatzen du.
- Digitu bat (`0`-`9`) -> `_pin.Length < 4` bada, digitua gehitzen dio `_pin` aldagaiari (gehienez 4 digitu).
- `FreskatuPinDots()` deitzen du 4 zirkuluak berriro margotzeko (`Invalidate()`).

### 6.2. Bezeroaren balidazioa (`LoginExekutatuAsync`)

Erabiltzaileak `btnLogin` (`"HASI SAIOA"`) edo `Enter` sakatzean, `LoginForm.LoginExekutatuAsync()` (`LoginForm.cs`, 879-944. lerroak) exekutatzen da:
1. `_apiKonektatuta == false` bada -> `SaiatuKonektatzenAsync(eskuz: true)` exekutatzen du.
2. `_aukeratutakoLangilea == null` bada -> `"Hautatu zerbitzari bat lehenik."`.
3. `string.IsNullOrWhiteSpace(_pin)` bada -> `"Sartu 4 digituko PIN zenbakia."`.
4. Botoia desgaitzen du (`btnLogin.Enabled = false; btnLogin.Text = "EGIAZTATZEN...";`).
5. `_api.LoginAsync(_aukeratutakoLangilea.Erabiltzailea, _pin)` deitzen du.

![LoginForm.cs — LoginExekutatuAsync() balidazioa, saio-hasiera eta FormNagusia irekitzea](irudiak/tpv_03_login_exekutatu.png)

### 6.3. HTTP Eskaera (`ApiService.LoginAsync`)

`ApiService.cs` (194-232. lerroak):
- JSON gorputza sortzen du:
  ```json
  {
    "erabiltzailea": "mikel_zerb",
    "pasahitza": "1234"
  }
  ```
- `POST {BaseUrl}/langileak/login` bidaltzen du `_http.PostAsJsonAsync("langileak/login", payload)` bidez.
- Erantzuna HTTP 2xx ez bada:
  - `TpvLogger.Errorea("LOGIN", ...)` idazten du.
  - JSONeko `message` eremua irakurtzen saiatzen da; bestela `"PIN edo erabiltzaile okerra."` itzultzen du.
- Erantzuna HTTP 200 bada:
  - `ApiResponse<LoginEmaitzaDto>` deserializatzen du (`Models.cs`, 5-54. lerroak).
  - `apiRes?.Data != null && apiRes.Data.Arrakasta && apiRes.Data.Langilea != null` egiaztatzen du.
  - Arrakastatsua bada, `UnekoPina = pasahitza;` gordetzen du memorian, `TpvLogger.Info("LOGIN", ...)` erregistratzen du eta `(true, apiRes.Data.Mezua, apiRes.Data.Langilea)` itzultzen du.

![ApiService.cs — LoginAsync() HTTP POST eskaera eta erantzunaren prozesamendua](irudiak/tpv_04_apiservice_login.png)

### 6.4. Backend REST API-aren Egiaztapena (Zerbitzaria + MySQL)

Eskaera `01_aplikazioak/api/backend_rest_api_csharp/Controllers/LangileakController.cs` fitxategiko `SaioaHasi([FromBody] LangileLoginDto dto)` metodora iristen da (45-97. lerroak):

1. **Sarrera normalizatzea eta balidatzea**:
   - `Pasahitza` hutsik badago baina `Pin` beteta badago, `dto.Pasahitza = dto.Pin` hartzen du.
   - `Erabiltzailea` edo `Pasahitza` hutsik badago -> **HTTP 400 Bad Request**.
2. **Langilea bilatzea MySQL-en (`LangileaRepository.BilatuLoginAsync`, 26-31. lerroak)**:
   - NHibernate bidez bilatzen du: `!l.Ezabatua && (l.Erabiltzailea == erabiltzailea || l.Id == posibleId)`.
   - Ez bada aurkitzen -> **HTTP 401 Unauthorized** (`"Erabiltzailea edo PINa ez da zuzena."`).
3. **Egoera aktiboa egiaztatzea**:
   - `!langilea.Aktibo` bada -> **HTTP 401 Unauthorized** (`"Langile hau desgaituta dago."`).
4. **PIN/Pasahitzaren egiaztapena (`SegurtasunHelper.EgiaztatuPin`, 23-54. lerroak)**:
   - Datu-baseko `PasahitzaHash` BCrypt formatukoa bada (`$2a$`, `$2b$`, `$2y$`, `$2x$` eta luzera >= 50): `BCrypt.Net.BCrypt.Verify(garbia, gordea)` exekutatzen du.
   - Testu laua bazen (legacy migrazioa): zuzenean konparatzen du (`StringComparison.Ordinal`) eta `berrituBeharDa = true` markatzen du; orduan `LangileakController`-ek `LangileaRepository.EguneratuHashAsync(...)` deitzen du PIN hori BCrypt (`WorkFactor = 11`) hash-era automatikoki migratzeko.
   - Okerra bada -> **HTTP 401 Unauthorized** (`"PIN edo pasahitz okerra. Mesedez, idatzi zure 4 digituko PIN propioa."`).
5. **JWT Tokena eta Erantzuna (`JwtHelper.SortuTokena`, 58-87. lerroak)**:
   - HS256 algoritmoarekin JWT Bearer tokena sortzen du (iraungitzea: 8 ordu lehenetsita), langilearen `id`, `erabiltzailea`, `izena`, `rola` eta `saila` claim-ekin.
   - `AplikazioMonitoreZerbitzua.ErregistratuErabiltzailea(appId, langileaDto.Izena)` eguneratzen du.
   - **HTTP 200 OK** itzultzen du `LoginEmaitzaDto` barruan (`arrakasta`, `mezua`, `langilea`, `token`, `tokenMota`, `iraungitzeData`).

![LangileakController.cs — POST /api/v1/langileak/login (SaioaHasi)](irudiak/backend_01_langileak_login.png)

![SegurtasunHelper.cs — EgiaztatuPin() BCrypt egiaztapena eta migrazioa](irudiak/backend_02_bcrypt_egiaztapena.png)

---

## 7. Saioa Hasi Ondoren eta Saioa Ixtea (Logout)

Login-a arrakastatsua denean (`LoginForm.cs`, 909-936. lerroak):
1. `_api.EzarriUnekoLangilea(sesioLangilea.Izena, sesioLangilea.Erabiltzailea, sesioLangilea.Rola)` deitzen da (`ApiService.cs`, 44-60. lerroak):
   - `TpvLogger.EzarriLangilea(izena)` eguneratzen du.
   - `HttpClient`-eko goiburu lehenetsietan `X-Langilea`, `X-Erabiltzailea` eta `X-Rola` gehitzen ditu (APIaren monitoreak eta auditoretzak eskaera bakoitza zein langilek egin duen jakiteko).

![ApiService.cs — EzarriUnekoLangilea() HTTP goiburuen kudeaketa](irudiak/tpv_05_apiservice_goiburuak.png)
2. `_pin` garbitzen da, PIN zirkuluak husten dira eta `_autoKonexioTimer.Stop()` gelditzen da.
3. `FormNagusia` sortzen da (`new FormNagusia(sesioLangilea, _api)`):
   - `TxatPresentziaZerbitzua` abiarazten du barne txaterako.
   - `MahaiakForm` bistaratzen du lehen pantaila gisa.
4. `LoginForm` ezkutatu (`Hide()`) eta `FormNagusia` bistaratzen da (`Show()`).

**Saioa ixtea (`FormNagusia.cs`, 78. lerroa eta `LoginForm.cs`, 920-932. lerroak)**:
- Erabiltzaileak menuko `mnuSaioaItxi` sakatzean `FormNagusia.Close()` exekutatzen da.
- Horrek `formNagusia.FormClosed` gertaera aktibatzen du `LoginForm`-en:
  - `_api.EzarriUnekoLangilea(null, null, null)` deitzen da (goiburuak eta `UnekoPina` garbitzen dira).
  - `LoginForm` berriro bistaratzen da (`Show()`), PINa garbitzen da eta `SaiatuKonektatzenAsync(eskuz: false)` exekutatzen da egoera eguneratzeko.

---

## 8. Ohar Teknikoak eta Segurtasun Xehetasunak

- **Rol-kontrola bezeroan**: TPV aplikazioak langileen zerrenda `GET /api/v1/langileak` bidez eskuratu eta UI-an bertan iragazten du (`DaBaimendua`: `Zerbitzaria`, `Barrakoa`, `AdminIT`, `Admin`, `Kudeatzailea`).
- **JWT tokenaren erabilera**: Nahiz eta REST APIak `POST /api/v1/langileak/login` erantzunean `token` (JWT Bearer) itzuli, TPV C# bezeroaren `Models.cs`-eko `LoginEmaitzaDto` klaseak `arrakasta`, `mezua` eta `langilea` soilik deserializatzen ditu; ondorengo eskaeretan langilea identifikatzeko `X-Langilea`, `X-Erabiltzailea` eta `X-Rola` HTTP goiburuak erabiltzen ditu.
- **Errore-kudeaketa**: PIN okerra edo konexio-errorea gertatzean, `lblStatus` etiketa gorriz eguneratzen da, `_pin` automatikoki husten da eta zirkuluak garbitzen dira erabiltzaileak berriro erraz sar dezan.
