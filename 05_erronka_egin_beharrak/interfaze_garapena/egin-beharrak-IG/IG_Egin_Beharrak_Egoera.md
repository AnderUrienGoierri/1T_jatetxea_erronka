# Interfazeen Garapena (IG) — Egin Beharren Egoera

> **Azterketa-data:** 2026-12-14  
> **Iturri-irudia:** [interfaze_garapena_egin_beharrak.png](interfaze_garapena_egin_beharrak.png)

---

## Laburpen Exekutiboa

| Atala | Guztira | Eginda | Partziala | Falta da |
| :--- | :---: | :---: | :---: | :---: |
| **Dokumentuan** | 4 | 4 | 0 | 0 |
| **Aplikazioa erakustean** | 5 | 5 | 0 | 0 |
| **Kodean** | 2 | 2 | 0 | 0 |
| **Guztira** | **11** | **11** | **0** | **0** |

---

## 1. Dokumentuan (4 puntu)

- [x] **Diseinu sistema PDF-an eta dokumentuan dago, eta aplikazio guztiekin bat dator**
  - **Ebidentzia:** `05_erronka_egin_beharrak/interfaze_garapena/mugarriak-IG/1_Mugarria_IG_Diseinu_Sistema_eta_Estilo_Gida.pdf` eta `01_aplikazioak/admin/komunak/desktop_javafx_core/UI_UX_diseinua_koloreak_figma/T1_Jatetxea_Diseinu_Sistema_eta_Koloreak.pdf` (*Warm Hospitality v2.0*).
- [x] **Klase diagrama (DrawIO, TPV eta Gerente) PDF-an eta dokumentuan dago, eta aplikazioarekin bat dator**
  - **Ebidentzia:** `04_dokumentazioa/garapen_diagramak/klase_diagrama.drawio` eta `klase_diagrama.drawio.pdf` (3 orri bektorial: Sistema Osoa, Gerente JavaFX MVC, eta TPV C# WinForms).
- [x] **Nielsen: 10 heuristikatik 5 aplikatu eta justifikatuta daude**
  - **Ebidentzia:** [interfaze_garapena_txostena.md](../interfaze_garapena_txostena.md) (10. atala) eta [Interfaze_Garapena_Txostena_Oso_Nielsen_Gestalt.pdf](../mugarriak-IG/Interfaze_Garapena_Txostena_Oso_Nielsen_Gestalt.pdf).
- [x] **Gestalt: 4 arau aplikatu eta justifikatuta daude**
  - **Ebidentzia:** [interfaze_garapena_txostena.md](../interfaze_garapena_txostena.md) (11. atala) eta [Interfaze_Garapena_Txostena_Oso_Nielsen_Gestalt.pdf](../mugarriak-IG/Interfaze_Garapena_Txostena_Oso_Nielsen_Gestalt.pdf).

---

## 2. Aplikazioa Erakustean (5 puntu)

- [x] **Mahaigaineko aplikazioa JavaFX-ekin garatua**
  - **Ebidentzia:** `01_aplikazioak/admin/admin_desktop_java/` (13 kontroladore, FXML bistak, CSS gaiak eta Maven eraikuntza).
- [x] **Gerente aplikazioan login-a egin daiteke zerbitzariko APIaren kontra**
  - **Ebidentzia:** `SaioHasieraKontrolagailua.java` + `ApiBezeroa.java` (`/health` egiaztapena eta `POST /api/v1/auth/login` `http://192.168.20.5:5050/api/v1`-en kontra).
- [x] **Gerente aplikazioak erabiltzaileak kudeatzen ditu, txata aktibatuz eta desaktibatuz, eta txata funtzionatzen du**
  - **Ebidentzia:** `LangileakKontrolagailua.java` (langileak sortu/editatu/aktibatu eta txata gaitu/desgaitu) + `TxataKontrolagailua.java` (`TxataController.cs`-rekin konektatuta).
- [x] **Aktibatutako erabiltzaileek bakarrik egin dezakete login-a TPV-an**
  - **Ebidentzia:** `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Forms/Login/LoginForm.cs` + REST API `aktibo` balidazioa (desaktibatutako langileei saio-hasiera ukatzen zaie).
- [x] **Stocka kudeatzen du (stocka handitu, salmenta-prezioa eta erositako kopurua aldatu)**
  - **Ebidentzia:** `OsagaiakKontrolagailua.java` (osagai/lehengaien stocka handitu, erositako kopurua eta prezioa kudeatu) + `MenuaKontrolagailua.java` (plateren salmenta-prezioak aldatu).

---

## 3. Kodean (2 puntu)

- [x] **MVC patroia: bistak kontrolerrekin lotuta, API-aren dei egokiak**
  - **Ebidentzia:** JavaFX-n FXML bistak (`resources/fxml/*.fxml`) + kontroladoreak (`controller/*.java`) + `ApiBezeroa.java`; TPV C#-n `Forms/` + `Services/ApiService.cs`.
- [x] **Java eta C# aplikazioak objektuei bideratuta daude (herentzia, interfazeak...)**
  - **Ebidentzia:** Java-n `BaseAdminKontrolagailua`, `ApiKontratua`, `PantailaFreskagarria`, `KontrolagailuFabrika`; C#-n `BaseTpvForm`, `IApiService`, `IDpiEgokigarria`.

---

## Aurkezpenerako Oharrak

- IG ebaluazio-errubrikako **11/11 puntuak ✅** osatuta daude eta txosten osoa PDF formatuan dago ([Interfaze_Garapena_Txostena_Oso_Nielsen_Gestalt.pdf](../mugarriak-IG/Interfaze_Garapena_Txostena_Oso_Nielsen_Gestalt.pdf)).
- **Taldeko azken ekintza (3. Mugarria #7):** taldekide guztien GitHub commit-ak `main` adarrean egotea (`git shortlog -sn --all`).
