# Datuen Atzipena (DA) — Mugarri Guztien Egiaztapena

> **Azterketa-data:** 2026-12-14  
> **Iturri ofizialak:** [1_mugarria.png](../../1_mugarria.png), [2_mugarria.png](../../2_mugarria.png), [3_1_mugarria.png](../../3_1_mugarria.png), [3_2_mugarria.png](../../3_2_mugarria.png), [datu_atzipena_egin_beharrak.png](../egin-beharrak-DA/datu_atzipena_egin_beharrak.png)  
> **Dokumentu osagarriak:** [1_Mugarria_DA_Datu_Atzipena.pdf](1_Mugarria_DA_Datu_Atzipena.pdf), [nhibernate_migrazioa_eta_transakzioak.md](../nhibernate_migrazioa_eta_transakzioak.md), [T1_jatetxea_erronka_balidazioak_transakzioak.pdf](../../../04_dokumentazioa/espezifikazioak/T1_jatetxea_erronka_balidazioak_transakzioak.pdf)

---

## Laburpen Exekutiboa

| Atala | Guztira | Eginda | Partziala | Falta da |
| :--- | :---: | :---: | :---: | :---: |
| **1. Mugarria (DA puntuak: #1, #2)** | 2 | 2 | 0 | 0 |
| **2. Mugarria (DA jarraipena: DB + API + TPV)** | 1 | 1 | 0 | 0 |
| **3. Mugarria (DA puntuak: #9, #10, #11, #12, #13)** | 5 | 5 | 0 | 0 |
| **DA Ebaluazio-Errubrika (`egin-beharrak-DA`)** | 17 | 17 | 0 | 0 |

**Ondorio nagusia:** **1., 2. eta 3. mugarrietako DA puntu guztiak (%100, 8/8)** eta **DA ebaluazio-errubrikako 17 puntu guztiak (%100, 17/17)** beteta eta egiaztatuta daude. TPV C# aplikazioan eguneroko `.log` fitxategi-erregistratzailea (`Services/TpvLogger.cs`) eta `UserControl` berrerabilgarria (`Controls/TpvEgoeraBarraControl.cs`) gehitu dira (`0` errore, `0` abisu).

---

## 1. Mugarria — Datuen Atzipena (DA)

- [x] **#1 Datu-basearen diseinua sortuta eta zerbitzariko DBan sartuta**
  - **Ebidentzia:** `db/01_egitura_schema.sql` (**18 taula + 3 bista**), `04_dokumentazioa/garapen_diagramak/EER_diagarama_datu_basea.pdf` eta `entitate_erlazio_diagrama.drawio.pdf`.
  - **Zerbitzariko argazkiak eta konexioa:** `04_dokumentazioa/WinServer2025_VM_mysql_db_jatetxea_argazkia.png` eta `WinServer2025_VM_mysql_konexioa.png`; MySQL 8.4 martxan bai fisikoan bai VM-an (`192.168.10.5:3306`, `skip-name-resolve`).
- [x] **#2 Mahai gaineko TPV aplikazioa martxan jartzea (Login APIaren kontra)**
  - **Ebidentzia:** `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/` (`.NET 10.0-windows`), `LoginForm.cs` + `ApiService.cs` + `appsettings.json` (`http://192.168.20.5:5050/api/v1`).

---

## 2. Mugarria — Datuen Atzipenaren Jarraipena (DA)

*(2. Mugarriko zerrendan ez zegoen `DA` etiketadun errenkada propiorik, baina azpiegiturako eta aplikazioetako DA osagaiak egiaztatu dira.)*

- [x] **MySQL 8.4 + API (`/health` Healthy) + phpMyAdmin (`:8081`) + TPV erabiltzaile aktiboen balidazioa**
  - **Ebidentzia:** `Erronka-Ubuntu` eta eskola fisikoko Ubuntu DMZ-tik `http://192.168.20.5:5050/health` → `200 Healthy (Connected, 192.168.10.5:3306)`.

---

## 3. Mugarria — Datuen Atzipena (DA)

- [x] **#9 TPV aplikazioa garatzea (Visual .NET, GitHub-en igota)**
  - **Ebidentzia:** `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/` osoa GitHub-en igota (Login, Mahaiak, Eskaerak, Xehetasunak, Erreserbak, Ordainketa, Tiketa, Txata).
- [x] **#10 MySQL Server instalatuta eta Hibernate/NHibernate-ekin bat etortzea**
  - **Ebidentzia:** MySQL 8.4 (`192.168.10.5:3306`, `jatetxea_db`, 18 taula) eta `01_aplikazioak/api/backend_rest_api_csharp/Mappings/` (**17 FluentNHibernate mapeo**) guztiz sinkronizatuta.
- [x] **#11 APIa garatu NHibernate erabilita**
  - **Ebidentzia:** `backend_rest_api_csharp` (.NET 10 + FluentNHibernate, `NHibernateHelper.cs`, `MySqlConnectorDriver.cs`, `OinarrizkoRepository.cs`, **15 kontroladore**, **81 ibilbide** + Postman bilduma eguneratuta `postman/` karpetan).
- [x] **#12 Transakzioen zerrenda dokumentuan kodeari erreferentzia eginez**
  - **Ebidentzia:** [nhibernate_migrazioa_eta_transakzioak.md](../nhibernate_migrazioa_eta_transakzioak.md) (5. atala) eta [T1_jatetxea_erronka_balidazioak_transakzioak.pdf](../../../04_dokumentazioa/espezifikazioak/T1_jatetxea_erronka_balidazioak_transakzioak.pdf).
- [x] **#13 Konkurrentzi kontrola dokumentuan kodeari erreferentzia eginez**
  - **Ebidentzia:** [nhibernate_migrazioa_eta_transakzioak.md](../nhibernate_migrazioa_eta_transakzioak.md) (6. eta 7. atalak: `IsolationLevel.ReadCommitted` + `LockMode.Upgrade` eta 9 konkurrentzia-kasu kode-erreferentziekin).

---

## DA Ebaluazio-Errubrika Osoa (`datu_atzipena_egin_beharrak.png` — 17 puntu)

### Aplikazioa Erakustean (12 puntu)
- [x] **MySQL zerbitzaria instalatuta dago eta NHibernate aplikazioarekin bat dator** → `192.168.10.5:3306` (`jatetxea_db`) + 17 FluentNHibernate mapeo.
- [x] **Datu-basearen E/E diagrama eta zerbitzariko DBan sortuta dagoela erakusten duen argazkia** → `EER_diagarama_datu_basea.pdf` + `WinServer2025_VM_mysql_db_jatetxea_argazkia.png`.
- [x] **Datu-baseetan CRUD zereginak eta kontsultak NHibernate (ORM) erabilita egiten dira** → `OinarrizkoRepository.cs` + 15 kontroladore `NHibernate.ISession`-ekin.
- [x] **TPV-ak datu-baseetarako konexioa du (APIaren bidez); login-a APIaren kontra frogatzen da** → `LoginForm.cs` + `ApiService.cs` (`POST /api/v1/auth/login`).
- [x] **TPV-ak komandak editatzen ditu stocka aldatuz** → `EskaeraForm.cs` + `EskaerakController.cs` (`stock_mugimenduak` eta `lehengaiak` eguneratzen ditu).
- [x] **Stockik ez badago, komanda ezin da burutu** → `EskaerakController.cs`-k stocka balidatzen du eskaera baieztatzean.
- [x] **TPV-ak komandak bukatzen ditu** → `OrdainketaForm.cs` + `OrdainketakController.cs` (mahaia libratu eta eskaera itxi).
- [x] **TPV-ak tiketa sortzen du (inprimatzeko aukera)** → `TiketIkusteaForm.cs` (`btnInprimatu` eta `btnGorde` `.txt` esportazioarekin).
- [x] **Eragiketa bakoitza `.log` fitxategi batean erregistratzen da (egunean fitxategi bat)** → Sistema osoko log zentrala REST APIan (`AplikazioMonitoreZerbitzua.cs` → `logs/jatetxea_yyyy-MM-dd.log`, `./logs:/data/logs` Docker bolumenarekin + `GET /api/v1/api-logak/fitxategiak` eta `/fitxategia`: Jantokia, Barra, Sukaldea, Biltokia, Admin JavaFX, TPV C#, Android eta Web ekintza guztiak) + TPV C# tokiko erregistroa (`Services/TpvLogger.cs` → `logs/tpv_yyyy-MM-dd.log`).
- [x] **Aplikazioa resizable da** → `IDpiEgokigarria.cs`, `Theme.AttachModalDpiAdaptation` eta `08_responsive_800x500.png` egiaztatuta.
- [x] **Form-zatiak (erabiltzaile-kontrolak) erabili dira kodea ez errepikatzeko** → `Controls/TpvEgoeraBarraControl.cs` (`System.Windows.Forms.UserControl`) sortu da eta `FormNagusia.cs` zein `TxataForm.cs`-n integratu da (`BaseTpvForm.cs` eta modal berrerabilgarriekin batera).
- [x] **Mugikorretik eta Javatik API bera erabiltzen da (positiboki baloratuko da)** → Android Komandera (`zerbitzaria_komandera_android`), Gerente JavaFX (`admin_desktop_java`) eta TPV C#-k API bera (`:5050/api/v1`) kontsumitzen dute.

### Kodean (2 puntu)
- [x] **Mapaketa-fitxategiak konfiguratuta daude (ORM tresna instalatu, konfiguratu eta IDEarekin integratu)** → `Mappings/*.cs` (17 FluentNHibernate klase), `NHibernateHelper.cs`, `MySqlConnectorDriver.cs`.
- [x] **C#-ko kodea objektuei bideratua da eta NHibernate kodeak espero den kode-ordena jarraitzen du** → `Models/` + `Mappings/` + `Data/` + `Repositories/` + `Controllers/` banaketa garbia.

### Dokumentuan (3 puntu)
- [x] **Transakzioak kudeatu ditu; zerrenda osoa dago dokumentuan, kodearen erreferentziarekin** → [nhibernate_migrazioa_eta_transakzioak.md](../nhibernate_migrazioa_eta_transakzioak.md) (5. atala).
- [x] **Isolamendu maila aukeratu eta justifikatu du (zein, noiz eta zergatik)** → `IsolationLevel.ReadCommitted` + `LockMode.Upgrade` justifikatuta (6. atala).
- [x] **Konkurrentzia-egoera guztiak azalduta daude, kodearen erreferentziarekin** → 9 konkurrentzia-egoera azalduta (7. atala).

---

## Egoera Orokorra

Datuen Atzipena (DA) moduluko mugarri eta ebaluazio-errubrika puntu guztiak (**17/17 ✅**) osatuta eta egiaztatuta daude.
