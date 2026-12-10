# 1. Mugarria (DA & IG — Ander) — Egiaztapena eta Azalpen Teknikoa API Kodearekin

> **Data:** 2026-12-10  
> **Irakaslea / Moduluak:** Ander — **DA** (Datu Atzipena) eta **IG** (Interfazeen Garapena)  
> **Emaitza Orokorra:** **5 / 5 puntuak guztiz beteta eta kodean egiaztatuta ✅**

---

## 1. Laburpen Taula (Mugarri Check-ak)

| # | Mugarri Check-a | Eskatutako Entregagaia | Modulua | Egoera | Froga Nagusiak |
| :-: | :--- | :--- | :---: | :---: | :--- |
| **1** | **Datu basearen diseinua sortuta eta zerbitzariko DBan sartuta** | Entitate-erlazio diagrama eta zerbitzarian sortuta dagoela adierazten duen argazkia | DA - Ander | ✅ **Eginda** | `db/01_egitura_schema.sql` (18 taula + 3 bista), `EER_diagarama_datu_basea.pdf`, `entitate_erlazio_diagrama.drawio.pdf`, `WinServer2025_VM_mysql_*.png` + API `NHibernateHelper.cs` |
| **2** | **Mahai gaineko TPV aplikazioa martxan jartzea** | Aplikazioan login-a egin daitekeela APIaren kontra | DA - Ander | ✅ **Eginda** | `desktop_tpv_csharp` (`appsettings.json` -> `192.168.20.5:5050/api/v1`), `ApiService.cs` + `LoginForm.cs` -> `POST /api/v1/langileak/login` |
| **3** | **TPV eta Gerente aplikazioen diseinua** | DrawIOn egindako klase diagramen entrega PDF formatuan | IG - Ander | ✅ **Eginda** | `klase_diagrama.drawio` + `klase_diagrama.drawio.pdf` (3 orri bektorial: Sistema Osoa, Gerente JavaFX, TPV C#) |
| **4** | **Gerente aplikazioa martxan jartzea** | Aplikazioan login-a egin daitekeela zerbitzariko APIaren kontra | IG - Ander | ✅ **Eginda** | `admin_desktop_java` (`api.properties` -> `192.168.20.5:5050/api/v1`), `ApiBezeroa.java` + `SaioHasieraKontrolagailua.java` -> `POST /api/v1/langileak/login` + rol-egiaztapena |
| **5** | **Diseinu sistema sortuta egon behar da** | Diseinu-sistema eta estilo-gida | IG - Ander | ✅ **Eginda** | *Warm Hospitality v2.0*: `1_Mugarria_IG_Diseinu_Sistema_eta_Estilo_Gida.pdf`, `Theme.cs` (C#), `app.css` (JavaFX), Figma + pantaila-argazkiak |

---

## 2. Sistema Osoaren Arkitektura (Nola Konektatzen Diren)

Bi mahaigaineko aplikazioak (TPV C# eta Gerente JavaFX) zuzenean **DMZ zerbitzariko REST APIaren kontra** (`http://192.168.20.5:5050/api/v1`) autentifikatzen dira, eta APIak **NHibernate ORM** bidez **Windows Server-eko MySQL 8.4** datu-basearekin (`192.168.10.5:3306`, `jatetxea_db`) komunikatzen da:

```mermaid
flowchart LR
    TPV["TPV Mahaigaineko App\n(C# .NET 10 WinForms)\nLoginForm + ApiService"]
    GER["Gerente App\n(JavaFX 21 MVC)\nSaioHasieraKontrolagailua + ApiBezeroa"]
    API["REST API\n(ASP.NET Core + NHibernate 5.7)\nhttp://192.168.20.5:5050/api/v1\nPOST /langileak/login | GET /health"]
    DB[("MySQL 8.4 InnoDB\nWIN-U1CN1H8S33S (192.168.10.5:3306)\njatetxea_db (18 taula + 3 bista)")]

    TPV -- "POST /api/v1/langileak/login\nGET /health" --> API
    GER -- "POST /api/v1/langileak/login\nGET /health (+ isManager RBAC)" --> API
    API -- "NHibernate ISessionFactory\nBCrypt + JWT HS256" --> DB
```

---

## 3. Check Bakoitzaren Azalpen Xehatua (API Kodea Erabiliz)

### Check 1 — Datu basearen diseinua sortuta eta zerbitzariko DBan sartuta (`DA - Ander`)

#### Entregagaiak eta ebidentziak
- **SQL eskema osoa:** `db/01_egitura_schema.sql` — **18 taula** (`hornitzaileak`, `lehengaiak`, `platerak`, `plater_osagaiak`, `mahaiak`, `bezeroak`, `langileak`, `txat_mezuak`, `langile_kontratuak`, `langile_fitxaketak`, `langile_bajak`, `erreserbak`, `eskaerak`, `eskaera_lerroak`, `stock_mugimenduak`, `iritziak`, `ordainketak`, `fakturak`) eta **3 bista (`VIEW`)** (`v_erosi_beharreko_lehengaiak`, `v_plateren_stock_ahalmena`, `v_balorazio_orokorrak`).
- **Hasierako datuak:** `db/02_hasierako_datuak.sql`.
- **Entitate-Erlazio (EER/ER) diagramak PDFan:**
  - `04_dokumentazioa/garapen_diagramak/EER_diagarama_datu_basea.pdf` (MySQL Workbench `.mwb`-tik esportatua)
  - `04_dokumentazioa/garapen_diagramak/entitate_erlazio_diagrama.drawio.pdf` (DrawIO-tik esportatua)
- **Zerbitzarian sortuta dagoelako argazkiak:**
  - `04_dokumentazioa/WinServer2025_VM_mysql_db_jatetxea_argazkia.png`
  - `04_dokumentazioa/WinServer2025_VM_mysql_konexioa.png`
- **DA entregako PDF txostena:** `05_erronka_egin_beharrak/datu_atzipena/1_Mugarria_DA_Datu_Atzipena.pdf`.

#### Nola konektatzen da APIa datu-basera? (API Kodea)
`01_aplikazioak/api/backend_rest_api_csharp/Data/NHibernateHelper.cs` fitxategian **FluentNHibernate + MySQL8InnoDBDialect** erabiltzen da Singleton `ISessionFactory` batekin, eta `Mappings/` karpetako 18 klase-mapeoak automatikoki kargatzen dira:

```csharp
// 01_aplikazioak/api/backend_rest_api_csharp/Data/NHibernateHelper.cs
_sessionFactory = Fluently.Configure()
    .Database(
        MySQLConfiguration.Standard
            .Driver<MySqlConnectorDriver>()
            .Dialect<MySQL8InnoDBDialect>()
            .ConnectionString(connStr)
    )
    .Mappings(m => m.FluentMappings.AddFromAssemblyOf<BezeroaMap>())
    .ExposeConfiguration(cfg =>
    {
        cfg.SetProperty(NHibernate.Cfg.Environment.Hbm2ddlKeyWords, "none");
    })
    .BuildSessionFactory();
```

Gainera, `01_aplikazioak/api/backend_rest_api_csharp/Program.cs` fitxategiak `/health` (eta `/api/v1/health`) endpoint-a eskaintzen du. Zerbitzarian DBa konektatuta dagoen denbora errealean egiaztatzen du (`DatuBaseaMonitorZerbitzua`), eta aplikazio guztiek hori erabiltzen dute konexioa berdez erakusteko:

```csharp
// 01_aplikazioak/api/backend_rest_api_csharp/Program.cs
app.MapGet("/health", osasunEgiaztapena);
app.MapGet("/api/v1/health", osasunEgiaztapena);
// Konektatuta badago -> HTTP 200: { status: "Healthy", database: "Connected", engine: "MySQL 8.0 InnoDB" }
// Deskonektatuta badago -> HTTP 503: { status: "Unhealthy", database: "Disconnected" }
```

---

### Check 2 — Mahai gaineko TPV aplikazioa martxan jartzea (`DA - Ander`)

> **Eskatutakoa:** *Aurkeztu egin beharko da aplikazioan login-a egin daitekeela APIaren kontra.*

#### 1. APIaren Login Endpoint-a (`POST /api/v1/langileak/login`)
`01_aplikazioak/api/backend_rest_api_csharp/Controllers/LangileakController.cs` fitxategian dago login-aren logika osoa:
1. Erabiltzailea (edo IDa) bilatzen du datu-basean NHibernate bidez (`_repo.BilatuLoginAsync`).
2. Langilea **aktibo** dagoela egiaztatzen du (`langilea.Aktibo`).
3. PIN/pasahitza **BCrypt** bidez egiaztatzen du (`SegurtasunHelper.EgiaztatuPin`, WorkFactor 11; testu laua bazegoen, automatikoki BCrypt hash-era migratzen du).
4. **JWT Bearer (HS256)** token bat sortzen du (`JwtHelper.SortuTokena`) langilearen rolarekin (`ClaimTypes.Role`).
5. Saio-hasiera erregistratzen du monitore zerbitzuan (`AplikazioMonitoreZerbitzua`) eta JSON erantzuna itzultzen du.

```csharp
// 01_aplikazioak/api/backend_rest_api_csharp/Controllers/LangileakController.cs
[HttpPost("login")]
public async Task<IActionResult> SaioaHasi([FromBody] LangileLoginDto dto)
{
    if (string.IsNullOrWhiteSpace(dto.Pasahitza) && !string.IsNullOrWhiteSpace(dto.Pin))
        dto.Pasahitza = dto.Pin;

    if (string.IsNullOrWhiteSpace(dto.Erabiltzailea) || string.IsNullOrWhiteSpace(dto.Pasahitza))
        return BadRequestError("Erabiltzailea/PIN eta pasahitza beharrezkoak dira.");

    string erab = dto.Erabiltzailea.Trim();
    int posibleId = int.TryParse(erab, out int idBalioa) ? idBalioa : -1;

    var langilea = await _repo.BilatuLoginAsync(erab, posibleId);
    if (langilea == null)
        return Unauthorized(new { status = "error", message = "Erabiltzailea edo PINa ez da zuzena." });

    if (!langilea.Aktibo)
        return Unauthorized(new { status = "error", message = "Langile hau desgaituta dago." });

    bool pasahitzZuzena = SegurtasunHelper.EgiaztatuPin(dto.Pasahitza, langilea.PasahitzaHash, out bool berrituBeharDa);
    if (!pasahitzZuzena)
        return Unauthorized(new { status = "error", message = "PIN edo pasahitz okerra. Mesedez, idatzi zure 4 digituko PIN propioa." });

    var langileaDto = DtoraBihurtu(langilea);
    var (jwtToken, iraungitzea) = JwtHelper.SortuTokena(langilea, _config);

    var loginEmaitza = new LoginEmaitzaDto
    {
        Arrakasta = true,
        Mezua = $"Ongi etorri, {langileaDto.Izena} ({langileaDto.Rola})!",
        Langilea = langileaDto,
        Token = jwtToken,
        TokenMota = "Bearer",
        IraungitzeData = iraungitzea.ToString("yyyy-MM-ddTHH:mm:ssZ")
    };

    return Success(loginEmaitza, 200, "Saioa arrakastaz hasi da.");
}
```

#### 2. NHibernate Kontsulta (`LangileaRepository.cs`)
```csharp
// 01_aplikazioak/api/backend_rest_api_csharp/Repositories/LangileaRepository.cs
public async Task<Langilea?> BilatuLoginAsync(string erabiltzailea, int posibleId)
{
    using var session = IrekiSaioa();
    return await session.Query<Langilea>()
        .FirstOrDefaultAsync(l => !l.Ezabatua && (l.Erabiltzailea == erabiltzailea || l.Id == posibleId));
}
```

#### 3. TPV C# Aplikazioak Nola Kontsumitzen Duen APIa
- **Konfigurazioa** (`01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/appsettings.json`):
  ```json
  {
    "ApiBaseUrl": "http://192.168.20.5:5050/api/v1"
  }
  ```
- **API deia** (`01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Services/ApiService.cs`):
  - `CheckHealthAsync()` -> `GET /health` egiten du APIa eta MySQL konektatuta daudela egiaztatzeko.
  - `GetLangileakAsync()` -> `GET /api/v1/langileak` egiten du login pantailan langileen avatarrak kargatzeko.
  - `LoginAsync(erabiltzailea, pasahitza)` -> `POST /api/v1/langileak/login` deitzen du:

```csharp
// 01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Services/ApiService.cs
public async Task<(bool Arrakasta, string Mezua, LangileaDto? Langilea)> LoginAsync(string erabiltzailea, string pasahitza)
{
    var payload = new { erabiltzailea, pasahitza };
    var response = await _http.PostAsJsonAsync("langileak/login", payload);

    if (!response.IsSuccessStatusCode)
    {
        var apiErr = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(JsonOptions);
        return (false, apiErr?.Message ?? "PIN edo erabiltzaile okerra.", null);
    }

    var apiRes = await response.Content.ReadFromJsonAsync<ApiResponse<LoginEmaitzaDto>>(JsonOptions);
    if (apiRes?.Data != null && apiRes.Data.Arrakasta && apiRes.Data.Langilea != null)
    {
        UnekoPina = pasahitza;
        return (true, apiRes.Data.Mezua, apiRes.Data.Langilea);
    }
    return (false, apiRes?.Message ?? "Ezin izan da saioa hasi.", null);
}
```

- **Login Pantaila** (`Forms/Login/LoginForm.cs`): konexio-egoera adierazlea (puntu berdea/gorria), birkonektatzeko tenporizadore automatikoa, langileen avatarrak eta 4 digituko PIN teklatua ditu.

---

### Check 3 — TPV eta Gerente aplikazioen diseinua (`IG - Ander`)

> **Eskatutakoa:** *DrawIOn egindako klase diagramen entrega PDF formatuan.*

#### Entregagaiak
- **DrawIO iturburua:** `04_dokumentazioa/garapen_diagramak/klase_diagrama.drawio`
- **PDF entrega ofiziala:** `04_dokumentazioa/garapen_diagramak/klase_diagrama.drawio.pdf`

PDF dokumentuak **3 orri bektorial** oso ditu:
1. **1. orria — Sistema Osoa:** Domeinuko entitate guztiak (`Langilea`, `Mahaia`, `Platera`, `Eskaera`, `Faktura`, `Hornitzailea`, `TxatMezua`...), REST API kontroladoreak eta bezero-aplikazioen arteko harremanak.
2. **2. orria — Gerente Aplikazioa (`admin_desktop_java`):** JavaFX 21 MVC arkitektura (`BaseAdminKontrolagailua`, 8 kontroladoreak, `ApiKontratua`, `ApiBezeroa` eta modeloak).
3. **3. orria — TPV Aplikazioa (`desktop_tpv_csharp`):** C# .NET 10 WinForms arkitektura (`BaseTpvForm`, `IApiService`, `ApiService`, `Theme`, pantaila guztiak eta DTOak).

---

### Check 4 — Gerente aplikazioa martxan jartzea (`IG - Ander`)

> **Eskatutakoa:** *Aurkeztu egin beharko da aplikazioan login-a egin daitekeela zerbitzariko APIaren kontra.*

#### 1. Zerbitzariko APIaren Konfigurazioa (Fallback Automatikoarekin)
`01_aplikazioak/admin/admin_desktop_java/admin_desktop_java/src/main/resources/eus/goierri/jatetxea/admin/api.properties`:
```properties
api.base.url=http://192.168.20.5:5050/api/v1
api.fallback.urls=http://100.123.223.123:5050/api/v1,http://192.168.20.10:5050/api/v1,http://127.0.0.1:5051/api/v1,http://127.0.0.1:5050/api/v1
```
Lehenetsita zuzenean DMZ-ko zerbitzariko APIra (`192.168.20.5:5050/api/v1`) jotzen du, eta behar izanez gero `API_BASE_URL` ingurune-aldagaia edo fallback helbideak automatikoki probatzen ditu.

#### 2. Gerente Aplikazioaren Login Kodea (`ApiBezeroa.java` eta `SaioHasieraKontrolagailua.java`)
`ApiBezeroa.java` fitxategiak APIaren `POST /api/v1/langileak/login` endpoint-era bidaltzen ditu kredentzialak, eta gainera **rol-egiaztapena (`user.isManager()`)** egiten du kudeatzaileak/administratzaileak bakarrik sar daitezen:

```java
// 01_aplikazioak/admin/admin_desktop_java/.../api/ApiBezeroa.java
public KudeatzaileErabiltzailea login(String username, String password) throws IOException, InterruptedException {
    JsonObject response = send("POST", "/langileak/login",
            Map.of("erabiltzailea", username, "pasahitza", password));
    JsonObject data = responseObject(response, "data");
    JsonObject employee = data.has("langilea") && data.get("langilea").isJsonObject()
            ? data.getAsJsonObject("langilea") : null;
    if (employee == null) {
        throw new IOException("APIaren login erantzunak ez du langilearen informaziorik.");
    }

    KudeatzaileErabiltzailea user = gson.fromJson(employee, KudeatzaileErabiltzailea.class);
    if (!user.isManager()) {
        throw new IOException("Kudeatzaile edo administratzaile baimena behar da.");
    }
    return user;
}
```

`SaioHasieraKontrolagailua.java` kontrolagailuak 10 segundoro `GET /health` egiaztatzen du hari nagusia blokeatu gabe (`EkintzaAsinkronoak.run`), eta login-a ondo badoa `application.showWorkspace(new KudeatzaileSaioa(user, pin))` irekitzen du:

```java
// 01_aplikazioak/admin/admin_desktop_java/.../controller/SaioHasieraKontrolagailua.java
EkintzaAsinkronoak.run(
        () -> apiClient.login(username, pin),
        user -> {
            if (healthCheckTimeline != null) healthCheckTimeline.stop();
            application.showWorkspace(new KudeatzaileSaioa(user, pin));
        },
        error -> {
            showError(error.getMessage());
            signInButton.setDisable(false);
        });
```

---

### Check 5 — Diseinu sistema sortuta egon behar da (`IG - Ander`)

**T1 Jatetxea v2.0 (*Warm Hospitality*)** diseinu-sistema osoa sortuta, dokumentatuta eta aplikazio guztietan kodean ezarrita dago:

#### Dokumentazio eta entregagai ofizialak
- **Diseinu-sistema eta Estilo Gida (PDF):** `05_erronka_egin_beharrak/interfaze_garapena/1_Mugarria_IG_Diseinu_Sistema_eta_Estilo_Gida.pdf`
- **IG txosten orokorra (PDF):** `05_erronka_egin_beharrak/interfaze_garapena/1_Mugarria_IG_Interfazeen_Garapena.pdf`
- **Estilo-gida bisuala eta pantaila-argazkiak:**
  - `05_erronka_egin_beharrak/interfaze_garapena/irudiak_tpv/00_estilo_gida.png`
  - `05_erronka_egin_beharrak/interfaze_garapena/irudiak_tpv_berriak/` (`01_tpv_login.png` – `07_tpv_txata.png`)
  - `05_erronka_egin_beharrak/interfaze_garapena/irudiak_gerente/` (`01_gerente_login.png` – `08_gerente_txata.png`)

#### Kodean ezarritako tokenak (Koherentzia Bisuala)
- **Marka kolore nagusia:** *Chianti Primary* (`#881337`) eta *Antique Gold* (`#B45309`).
- **Azalerak:** *Warm Linen* (`#FAF7F2`), *Marble White* (`#FFFFFF`), *Espresso Ink* (`#1C1917`).
- **Egoera-koloreak (WCAG 2.2 AA kontrastea):** Berdea (`#15803D`), Gorria (`#B91C1C`), Laranja (`#C2410C`), Urdina (`#0369A1`), Morea (`#6D28D9`).
- **Inplementazio zuzena:**
  - **TPV C#:** `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/UI/Theme.cs` (kolore guztiak + *Cinzel*, *Plus Jakarta Sans* eta *JetBrains Mono* tipografiak).
  - **Gerente JavaFX:** `01_aplikazioak/admin/admin_desktop_java/.../resources/.../css/app.css` (`.login-brand-panel { -fx-background-color: #881337; }`, txartel biribilduak, itzalak eta 9 FXML bista).

---

## 4. Irakasleari Aurkezteko Demo Gidoi Azkarra (3 Minutu)

1. **DBa eta EER (Check 1):** Ireki `EER_diagarama_datu_basea.pdf` eta `WinServer2025_VM_mysql_db_jatetxea_argazkia.png`; nabigatzailean erakutsi `http://192.168.20.5:5050/health` (`"status": "Healthy"`, `"database": "Connected"`) eta `/swagger`.
2. **API Login kodea (Check 2 & 4 oinarria):** Erakutsi `LangileakController.cs`-eko `[HttpPost("login")]` metodoa (NHibernate + BCrypt + JWT).
3. **TPV C# Login (Check 2):** Ireki TPV aplikazioa -> erakutsi goiko puntu berdea (`192.168.20.5:5050/api/v1`) -> aukeratu zerbitzari bat -> sartu PINa -> sartu mahaien pantailara.
4. **Gerente JavaFX Login (Check 4):** Ireki Gerente aplikazioa -> erakutsi `API martxan · DB konektatuta` -> saiatu zerbitzari rolarekin (baztertzen duela erakusteko) edo zuzenean kudeatzailearekin -> sartu aginte-panelera.
5. **Klase diagramak & Diseinu sistema (Check 3 & 5):** Ireki `klase_diagrama.drawio.pdf` (3 orriak) eta `1_Mugarria_IG_Diseinu_Sistema_eta_Estilo_Gida.pdf` + `Theme.cs` / `app.css`.
