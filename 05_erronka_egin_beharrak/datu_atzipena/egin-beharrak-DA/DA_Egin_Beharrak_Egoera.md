# Datuen Atzipena (DA) — Egin Beharren Egoera

> **Azterketa-data:** 2026-12-14  
> **Iturri-irudiak:** [datu_atzipena_egin_beharrak.png](datu_atzipena_egin_beharrak.png) · [aplikazioa_erakustean.png](aplikazioa_erakustean/aplikazioa_erakustean.png) · [kodean.png](kodean/kodean.png) · [dokumentuan.png](Dokumentuan/dokumentuan.png)

---

## Laburpen Exekutiboa

| Atala | Guztira | Eginda | Partziala | Falta da |
| :--- | :---: | :---: | :---: | :---: |
| **Aplikazioa erakustean** | 12 | 10 | 1 | 1 |
| **Kodean** | 2 | 2 | 0 | 0 |
| **Dokumentuan** | 3 | 3 | 0 | 0 |
| **Guztira** | **17** | **15** | **1** | **1** |

---

## 1. Aplikazioa Erakustean (12 puntu)

- [x] **MySQL zerbitzaria instalatuta dago eta NHibernate aplikazioarekin bat dator**
  - **Ebidentzia:** MySQL 8.4 (`192.168.10.5:3306`, `jatetxea_db`, 18 taula + 3 bista, `skip-name-resolve`) eta `01_aplikazioak/api/backend_rest_api_csharp/Mappings/` (**17 FluentNHibernate mapeo**) guztiz sinkronizatuta daude (`GET /health` → `200 Healthy / Connected`).
- [x] **Datu-basearen E/E diagrama eta zerbitzariko DBan sortuta dagoela erakusten duen argazkia**
  - **Ebidentzia:** `04_dokumentazioa/garapen_diagramak/EER_diagarama_datu_basea.pdf`, `entitate_erlazio_diagrama.drawio.pdf`, `04_dokumentazioa/WinServer2025_VM_mysql_db_jatetxea_argazkia.png` eta `WinServer2025_VM_mysql_konexioa.png`.
- [x] **Datu-baseetan CRUD zereginak eta kontsultak NHibernate (ORM) erabilita egiten dira**
  - **Ebidentzia:** `01_aplikazioak/api/backend_rest_api_csharp/Repositories/OinarrizkoRepository.cs` eta 15 kontroladore (`NHibernate.ISession`).
- [x] **TPV-ak datu-baseetarako konexioa du (APIaren bidez); login-a APIaren kontra frogatzen da**
  - **Ebidentzia:** `01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Forms/Login/LoginForm.cs`, `Services/ApiService.cs` eta `appsettings.json` (`http://192.168.20.5:5050/api/v1`).
- [x] **TPV-ak komandak editatzen ditu stocka aldatuz**
  - **Ebidentzia:** `Forms/Eskaera/EskaeraForm.cs` + `Controllers/EskaerakController.cs` (eskaera lerroak gehitzean/aldatzean `lehengaiak` stocka eta `stock_mugimenduak` taula eguneratzen dira).
- [x] **Stockik ez badago, komanda ezin da burutu**
  - **Ebidentzia:** `EskaerakController.cs`-k stock nahikoa dagoen egiaztatzen du eskaera baieztatu aurretik eta falta bada blokeatzen du.
- [x] **TPV-ak komandak bukatzen ditu**
  - **Ebidentzia:** `Forms/Ordainketa/OrdainketaForm.cs` + `Controllers/OrdainketakController.cs` (ordainketa erregistratu, eskaera itxi eta mahaia libratu).
- [x] **TPV-ak tiketa sortzen du (inprimatzeko aukera)**
  - **Ebidentzia:** `Forms/TiketIkustea/TiketIkusteaForm.cs` (`btnInprimatu` eta `btnGorde` `.txt` esportazioarekin).
- [ ] **Eragiketa bakoitza `.log` fitxategi batean erregistratzen da (egunean fitxategi bat)** *(Falta da)*
  - **Egoera:** REST APIak (`Services/AplikazioMonitoreZerbitzua.cs`) deiak memorian eta kontsolan erregistratzen ditu, baina **TPV C# aplikazioak (`desktop_tpv_csharp`) ez du oraindik eguneroko `.log` fitxategirik (`logs/tpv_YYYY-MM-DD.log`) idazten**.
- [x] **Aplikazioa resizable da**
  - **Ebidentzia:** `UI/IDpiEgokigarria.cs`, `Theme.AttachModalDpiAdaptation` eta `docs/img/08_responsive_800x500.png`.
- [ ] **Form-zatiak (erabiltzaile-kontrolak) erabili dira kodea ez errepikatzeko** *(Partziala)*
  - **Egoera:** Kodea ez errepikatzeko `Forms/BaseTpvForm.cs`, `Forms/FormNagusia/FormNagusia.cs` eta modal berrerabilgarriak (`MahaikideakModal`, `OharraModal`, `ErreserbaBerriaModal`) erabili dira, baina **ez da `System.Windows.Forms.UserControl` klase espezifikorik** sortu.
- [x] **Mugikorretik eta Javatik API bera erabiltzen da (positiboki baloratuko da)**
  - **Ebidentzia:** Android Komandera (`zerbitzaria_komandera_android`), Gerente JavaFX (`admin_desktop_java`) eta TPV C#-k API bera (`:5050/api/v1`) kontsumitzen dute.

---

## 2. Kodean (2 puntu)

- [x] **Mapaketa-fitxategiak konfiguratuta daude (ORM tresna instalatu, konfiguratu eta IDEarekin integratu)**
  - **Ebidentzia:** `01_aplikazioak/api/backend_rest_api_csharp/Mappings/` (17 FluentNHibernate mapeo), `Data/NHibernateHelper.cs` eta `Data/MySqlConnectorDriver.cs`.
- [x] **C#-ko kodea objektuei bideratua da eta NHibernate kodeak espero den kode-ordena jarraitzen du**
  - **Ebidentzia:** `Models/`, `Mappings/`, `Data/`, `Repositories/` eta `Controllers/` geruzetan banatuta dago.

---

## 3. Dokumentuan (3 puntu)

- [x] **Transakzioak kudeatu ditu; zerrenda osoa dago dokumentuan, kodearen erreferentziarekin**
  - **Ebidentzia:** [nhibernate_migrazioa_eta_transakzioak.md](../nhibernate_migrazioa_eta_transakzioak.md) (5. atala) eta `04_dokumentazioa/espezifikazioak/T1_jatetxea_erronka_balidazioak_transakzioak.pdf`.
- [x] **Isolamendu maila aukeratu eta justifikatu du (zein, noiz eta zergatik)**
  - **Ebidentzia:** [nhibernate_migrazioa_eta_transakzioak.md](../nhibernate_migrazioa_eta_transakzioak.md) (6. atala: `IsolationLevel.ReadCommitted` + `LockMode.Upgrade`).
- [x] **Konkurrentzia-egoera guztiak azalduta daude, kodearen erreferentziarekin**
  - **Ebidentzia:** [nhibernate_migrazioa_eta_transakzioak.md](../nhibernate_migrazioa_eta_transakzioak.md) (7. atala: 9 konkurrentzia-egoera kode-erreferentziekin).

---

## Falta Dena eta Ixteko Ekintzak

1. **Eguneroko `.log` fitxategia gehitu TPV C# aplikazioan:** `Services/LogService.cs` sortu (`logs/tpv_yyyy-MM-dd.log`) eta login, eskaera, stock aldaketa, ordainketa eta tiket eragiketak bertan idatzi.
2. **`UserControl` berrerabilgarria sortu TPV C#-en:** Adibidez, goiburuko barra edo produktu/mahai txartel bat `UserControl` gisa atera (`BaseTpvForm` eta modalez gain).
