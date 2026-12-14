# Interfazeen Garapena (IG) — Mugarri Guztien Egiaztapena

> **Azterketa-data:** 2026-12-14  
> **Iturri ofizialak:** [1_mugarria.png](../../1_mugarria.png), [2_mugarria.png](../../2_mugarria.png), [3_1_mugarria.png](../../3_1_mugarria.png), [3_2_mugarria.png](../../3_2_mugarria.png), [interfaze_garapena_egin_beharrak.png](../egin-beharrak-IG/interfaze_garapena_egin_beharrak.png)  
> **Dokumentu osagarriak:** [1_Mugarria_IG_Diseinu_Sistema_eta_Estilo_Gida.pdf](1_Mugarria_IG_Diseinu_Sistema_eta_Estilo_Gida.pdf), [1_Mugarria_IG_Interfazeen_Garapena.pdf](1_Mugarria_IG_Interfazeen_Garapena.pdf), [Interfaze_Garapena_Txostena_Oso_Nielsen_Gestalt.pdf](Interfaze_Garapena_Txostena_Oso_Nielsen_Gestalt.pdf), [interfaze_garapena_txostena.md](../interfaze_garapena_txostena.md)

---

## Laburpen Exekutiboa

| Atala | Guztira | Eginda | Partziala | Falta da |
| :--- | :---: | :---: | :---: | :---: |
| **1. Mugarria (IG puntuak: #3, #4, #5)** | 3 | 3 | 0 | 0 |
| **2. Mugarria (IG puntuak: #2, #3)** | 2 | 2 | 0 | 0 |
| **3. Mugarria (IG puntuak: #6, #7, #8)** | 3 | 2 | 1 | 0 |
| **IG Ebaluazio-Errubrika (`egin-beharrak-IG`)** | 11 | 11 | 0 | 0 |

**Ondorio nagusia:** Interfazeen Garapeneko alde teknikoa, diseinu-sistema, klase-diagramak, JavaFX eta C# aplikazioak, Nielsen/Gestalt azterketa eta ebaluazio-errubrikako **11 puntuak %100ean beteta** daude. **Puntu bakarra** dago partzialki (3. Mugarriko #7): GitHub-en parte-hartzaile guztien commit-ak izatea (`git shortlog -sn --all`-en 2 egile bakarrik agertzen dira).

---

## 1. Mugarria — Interfazeen Garapena (IG)

- [x] **#3 TPV eta Gerente aplikazioen diseinua (DrawIO PDF formatuan)**
  - **Ebidentzia:** `04_dokumentazioa/garapen_diagramak/klase_diagrama.drawio` eta `04_dokumentazioa/garapen_diagramak/klase_diagrama.drawio.pdf` (3 orri bektorial: Sistema Osoa, Gerente JavaFX MVC, eta TPV C# WinForms `TxataForm` barne).
- [x] **#4 Gerente aplikazioa martxan jartzea (Login zerbitzariko APIaren kontra)**
  - **Ebidentzia:** `01_aplikazioak/admin/admin_desktop_java/` (`SaioHasieraKontrolagailua.java` + `ApiBezeroa.java`) `/health` egiaztatzen du eta `POST /api/v1/auth/login` bidez autentifikatzen da (`http://192.168.20.5:5050/api/v1` edo `API_BASE_URL`).
- [x] **#5 Diseinu sistema sortuta egotea**
  - **Ebidentzia:** *Warm Hospitality v2.0* diseinu-sistema dokumentatuta eta inplementatuta (`UI/Theme.cs` TPV C#-n, `design/figma/README.md` Gerente JavaFX-n, eta `00_estilo_gida.png`).

---

## 2. Mugarria — Interfazeen Garapena (IG)

- [x] **#2 Gerente aplikazioan erabiltzaileak kudeatzeko aukera (TPV login kontrola)**
  - **Ebidentzia:** `LangileakKontrolagailua.java`-k langileak sortu, editatu, aktibatu/desaktibatu eta txata gaitu/desgaitu egiten ditu. Desaktibatutako langileek ezin dute TPV C#-n (`LoginForm.cs`) saiorik hasi (`LangileakController.cs` / `AuthController.cs` balidazioa).
- [x] **#3 Aplikazioen diseinu sistema sortuta eta PDF-an entregatuta**
  - **Ebidentzia:** [1_Mugarria_IG_Diseinu_Sistema_eta_Estilo_Gida.pdf](1_Mugarria_IG_Diseinu_Sistema_eta_Estilo_Gida.pdf) eta `01_aplikazioak/admin/komunak/desktop_javafx_core/UI_UX_diseinua_koloreak_figma/T1_Jatetxea_Diseinu_Sistema_eta_Koloreak.pdf` sortuta daude kolore-paleta, tipografia, osagai eta neurriekin.

---

## 3. Mugarria — Interfazeen Garapena (IG)

- [x] **#6 Dokumentazioa ongi osatuta entregatu (Klase diagrama)**
  - **Ebidentzia:** `klase_diagrama.drawio.pdf` (3 orri bektorial), [interfaze_garapena_txostena.md](../interfaze_garapena_txostena.md), [Interfaze_Garapena_Txostena_Oso_Nielsen_Gestalt.pdf](Interfaze_Garapena_Txostena_Oso_Nielsen_Gestalt.pdf) eta [1_Mugarria_IG_Interfazeen_Garapena.pdf](1_Mugarria_IG_Interfazeen_Garapena.pdf).
- [ ] **#7 C# eta Javako aplikazioak OOP + Git-en parte-hartzaile guztien commit-ak** *(Partziala)*
  - [x] **OOP eta kodea GitHub-en:** C# (`BaseTpvForm`, `IApiService`, `IDpiEgokigarria`, `ApiService`) eta JavaFX (`BaseAdminKontrolagailua`, `ApiKontratua`, `PantailaFreskagarria`, `KontrolagailuFabrika`) OOP osoarekin igota daude.
  - [ ] **Taldekide guztien commit-ak:** `git shortlog -sn --all` komandoak `765 Ander Urien Goierri` eta `5 Aguado` erakusten ditu; taldeko gainerako partaideek beren GitHub kontuetatik commit-ak egin eta igo behar dituzte.
- [x] **#8 Aplikazio guztietako diseinu sistema + Nielsen eta Gestalt**
  - **Ebidentzia:** [interfaze_garapena_txostena.md](../interfaze_garapena_txostena.md) dokumentuaren **10. atalean** (Nielsen-en 5 heuristiko) eta **11. atalean** (Gestalt-en 4 lege) aplikatuta eta irudiekin justifikatuta daude.

---

## IG Ebaluazio-Errubrika Osoa (`interfaze_garapena_egin_beharrak.png` — 11 puntu)

### Dokumentuan
- [x] **Diseinu sistema PDF-an eta dokumentuan dago, eta aplikazio guztiekin bat dator** → [1_Mugarria_IG_Diseinu_Sistema_eta_Estilo_Gida.pdf](1_Mugarria_IG_Diseinu_Sistema_eta_Estilo_Gida.pdf) + `T1_Jatetxea_Diseinu_Sistema_eta_Koloreak.pdf`.
- [x] **Klase diagrama (DrawIO, TPV eta Gerente) PDF-an eta dokumentuan dago, eta aplikazioarekin bat dator** → `04_dokumentazioa/garapen_diagramak/klase_diagrama.drawio.pdf` (3 orri).
- [x] **Nielsen: 10 heuristikatik 5 aplikatu eta justifikatuta daude** → [interfaze_garapena_txostena.md](../interfaze_garapena_txostena.md) (10. atala).
- [x] **Gestalt: 4 arau aplikatu eta justifikatuta daude** → [interfaze_garapena_txostena.md](../interfaze_garapena_txostena.md) (11. atala).

### Aplikazioa Erakustean
- [x] **Mahaigaineko aplikazioa JavaFX-ekin garatua** → `01_aplikazioak/admin/admin_desktop_java/` (13 kontroladore, FXML + CSS).
- [x] **Gerente aplikazioan login-a egin daiteke zerbitzariko APIaren kontra** → `SaioHasieraKontrolagailua.java` + `ApiBezeroa.java` (`192.168.20.5:5050/api/v1`).
- [x] **Gerente aplikazioak erabiltzaileak kudeatzen ditu, txata aktibatuz eta desaktibatuz, eta txata funtzionatzen du** → `LangileakKontrolagailua.java` + `TxataKontrolagailua.java`.
- [x] **Aktibatutako erabiltzaileek bakarrik egin dezakete login-a TPV-an** → `LoginForm.cs` + API `aktibo` egiaztapena.
- [x] **Stocka kudeatzen du (stocka handitu, salmenta-prezioa eta erositako kopurua aldatu)** → `OsagaiakKontrolagailua.java` (osagaiak/lehengaiak, stock mugimenduak) + `MenuaKontrolagailua.java` (plateren salmenta-prezioak).

### Kodean
- [x] **MVC patroia: bistak kontrolerrekin lotuta, API-aren dei egokiak** → FXML bistak (`resources/fxml/*.fxml`) + JavaFX kontroladoreak + `ApiBezeroa.java`; C#-n Forms + `ApiService.cs`.
- [x] **Java eta C# aplikazioak objektuei bideratuta daude (herentzia, interfazeak...)** → `BaseAdminKontrolagailua`, `ApiKontratua`, `PantailaFreskagarria` (Java); `BaseTpvForm`, `IApiService`, `IDpiEgokigarria` (C#).

---

## Falta Dena eta Azken Egitekoak

1. **[Derrigorrezkoa — 3. Mugarria #7]** Taldeko gainerako partaideek ere beren GitHub kontuetatik commit-ak egin eta `main` adarrera igotzea (alderdi tekniko eta dokumental guztiak — [Interfaze_Garapena_Txostena_Oso_Nielsen_Gestalt.pdf](Interfaze_Garapena_Txostena_Oso_Nielsen_Gestalt.pdf) eta `figma/README.md` `fakturak`/`txata` barne — dagoeneko osatuta daude).
