# 1. Mugarria (Abenduak 9) — Egoeraren eta Dokumentazioaren Azterketa

> **Azterketa-data:** 2026-12-02  
> **Oinarrizko dokumentua:** [1-Mugarria.pdf](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/05_erronka_egin_beharrak/1-Mugarria.pdf)  
> **Helburua:** Abenduaren 9ko 1. Mugarrian eskatzen diren 10 puntuak betetzen diren eta eskatutako dokumentazioa egungo egoerarekin eguneratuta dagoen egiaztatzea.

---

## Laburpen Exekutiboa

Orokorrean, **1. Mugarriko 10 puntu guztiak beteta eta dokumentazio/ebidentzia nagusiak eguneratuta daude (10/10 ✅)**. Aurkezpena egin aurretik egiaztatu beharreko xehetasun bakarra TPV C# aplikazioaren `appsettings.json`-eko API portua da (`5051` vs `5050`).

|   #    | Egin beharreko lana                                          | Modulua - Irakaslea |    Egoera     | Dokumentazioaren eguneratzea                                                                                                        |
| :----: | :----------------------------------------------------------- | :------------------ | :-----------: | :---------------------------------------------------------------------------------------------------------------------------------- |
| **1**  | Datu basearen diseinua eta zerbitzariko DBan sartzea         | DA - Ander          | ✅ **Beteta** | EER diagrama (`18` taula + `3` bista) eguneratuta ✅ eta zerbitzariko DBaren argazkiak (`WinServer2025_VM_mysql_*.png`) gordeta ✅. |
| **2**  | Mahai gaineko TPV aplikazioa martxan jartzea (Login API)     | DA - Ander          | ✅ **Beteta** | Aplikazioa eta dokumentazioa osatuta; `appsettings.json`-en `5051` portua du (`launchSettings.json`-en `5050`).                     |
| **3**  | TPV eta Gerente aplikazioen diseinua (DrawIO PDF)            | IG - Ander          | ✅ **Beteta** | `klase_diagrama.drawio.pdf` eguneratuta (2026-12-02): 3 orri bektorial (Sistema Osoa + Gerente JavaFX + TPV C#).                    |
| **4**  | Gerente aplikazioa martxan jartzea (Login API)               | IG - Ander          | ✅ **Beteta** | `admin_desktop_java` aplikazioak `ApiBezeroa` eta `SaioHasieraKontrolagailua` bidez login-a egiten du (`:5050`).                    |
| **5**  | Diseinu sistema sortuta egon behar da                        | IG - Ander          | ✅ **Beteta** | _Warm Hospitality v2.0_ diseinu-sistema dokumentatuta dago (`Theme.cs`, Figma, Estilo Gida), baina aplikazioen artean sakabanatuta. |
| **6**  | Erronkaren azpiegitura (2 SW Trunk, PatchPanel, Kableatua)   | SI - Estebe         | ✅ **Beteta** | 2104 gelan muntatuta eta 2026-12-01ean eguneratutako dokumentazioarekin.                                                            |
| **7**  | Win 2025/2026 zerbitzaria + FW Internet + Escritorio virtual | SI - Estebe         | ✅ **Beteta** | `WIN-U1CN1H8S33S` (`192.168.10.5`) aktibo, RDP (`3389`) eta Internet probatuta (2026-12-01).                                       |
| **8**  | Ubuntu zerbitzaria + FW Internet + SSH                       | SI - Estebe         | ✅ **Beteta** | `1taldea-dmz` (`192.168.20.10`) aktibo, SSH (`22`) eta Internet probatuta (2026-12-01).                                             |
| **9**  | Firewall muntatuta (OPNsense)                                | Z - Estebe          | ✅ **Beteta** | OPNsense 25.7 (`re0`/`re1`/`re2`) muntatuta eta LAN/DMZ/WAN sareak konfiguratuta (2026-12-01).                                      |
| **10** | Mugikorreko TPV aplikazioa diseinatu                         | MP - Joseba         | ✅ **Beteta** | Diseinua ez ezik, app osoa, Figma plantillak eta pantaila-argazkiak eginda daude.                                                   |

---

## Puntu Bakoitzaren Azterketa Xehatua

### 1. Datu basearen diseinua sortuta eta zerbitzariko DBan sartuta (`DA - Ander`)

- **Entregatu beharrekoa:** Datu basearen entitate erlazional diagrama eta zerbitzarian sortuta dagoela adierazten duen argazkia.
- **Egungo egoera:**
  - SQL eskema ([01_egitura_schema.sql](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/db/01_egitura_schema.sql)) sortuta dago (v3.1) eta **18 taula** + **3 bista (`VIEW`)** ditu: `hornitzaileak`, `lehengaiak`, `platerak`, `plater_osagaiak`, `mahaiak`, `bezeroak`, `langileak`, `txat_mezuak`, `langile_kontratuak`, `langile_fitxaketak`, `langile_bajak`, `erreserbak`, `eskaerak`, `eskaera_lerroak`, `stock_mugimenduak`, `iritziak`, `ordainketak`, `fakturak`.
  - Zerbitzarian (`WIN-U1CN1H8S33S`, `192.168.10.5:3306`) MySQL 8.4 martxan dago eta DMZ-ko REST APIa (`/health` -> `Healthy`) bertara konektatzen dela egiaztatuta dago ([dhcp_eta_konexio_egiaztapena_2026-12-01.md](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/03_laborategi_fisikoa/dhcp_eta_konexio_egiaztapena_2026-12-01.md)).
- **Dokumentazioaren egoera (Eguneratuta 2026-12-02 ✅):**
  1. **EER / Entitate-Erlazio diagramak eguneratuta ✅:** [EER_diagarama_datu_basea.pdf](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/04_dokumentazioa/garapen_diagramak/EER_diagarama_datu_basea.pdf) eta [entitate_erlazio_diagrama.drawio.pdf](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/04_dokumentazioa/garapen_diagramak/entitate_erlazio_diagrama.drawio.pdf) fitxategiek **18 taula + 3 bista** guztiak dituzte (`hornitzaileak`, `txat_mezuak` eta `lehengaiak.hornitzailea_id` barne), formatu bektorialean.
  2. **Zerbitzariko argazkiak gordeta ✅:** [WinServer2025_VM_mysql_db_jatetxea_argazkia.png](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/04_dokumentazioa/garapen_diagramak/WinServer2025_VM_mysql_db_jatetxea_argazkia.png) eta [WinServer2025_VM_mysql_konexioa.png](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/04_dokumentazioa/garapen_diagramak/WinServer2025_VM_mysql_konexioa.png) ebidentzia-argazkiak gordeta daude.

---

### 2. Mahai gaineko TPV aplikazioa martxan jartzea (`DA - Ander`)

- **Entregatu beharrekoa:** Aurkeztu egin beharko da aplikazioan login-a egin daitekeela APIaren kontra.
- **Egungo egoera:**
  - Aplikazioa ([desktop_tpv_csharp](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp)) osatuta eta konpilatuta dago (`.NET 10.0-windows`).
  - [LoginForm.cs](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Forms/Login/LoginForm.cs) eta [ApiService.cs](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/Services/ApiService.cs) fitxategiek APIaren `/health` eta login endpointak kontsumitzen dituzte.
  - Dokumentazio tekniko osoa (`1_tpv_analisia.md` – `6_tpv_mantentzea.md`) eguneratuta dago [desktop_tpv_csharp/docs/README.md](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/docs/README.md) karpetan.
- **Ohar teknikoa:**
  - [appsettings.json](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/appsettings.json) fitxategian `ApiBaseUrl` **`http://127.0.0.1:5051/api/v1`** bezala dago konfiguratuta, baina C# REST APIaren [launchSettings.json](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/admin/backend_rest_api_csharp/Properties/launchSettings.json) fitxategiak **`5050`** portuan entzuten du (`http://0.0.0.0:5050`). Aurkezpena egin aurretik, egiaztatu inguruneko API portuarekin (`5050` lokalean/DMZn edo `5051` Docker bidez bada) bat datorrela.

---

### 3. TPV eta Gerente aplikazioen diseinua (`IG - Ander`)

- **Entregatu beharrekoa:** DrawIOn egindako klase diagramen entrega pdf formatuan.
- **Egungo egoera (Eguneratuta 2026-12-02 ✅):**
  - [klase_diagrama.drawio](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/04_dokumentazioa/garapen_diagramak/klase_diagrama.drawio) eta [klase_diagrama.drawio.pdf](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/04_dokumentazioa/garapen_diagramak/klase_diagrama.drawio.pdf) **3 orri bektorial** osoekin daude esportatuta:
    1. **1. orria (`871.7 × 446.3 mm`):** Sistema Osoa (Domeinua `Hornitzailea` eta `TxatMezua` barne, REST API kontroladoreak eta JavaFX oinarrizko bezeroak).
    2. **2. orria (`554.2 × 259.7 mm`):** Gerente Aplikazioa (`admin_desktop_java` — JavaFX 21 MVC, `BaseAdminKontrolagailua`, 8 kontroladoreak, `ApiKontratua` eta modelo guztiak).
    3. **3. orria (`554.2 × 231.8 mm`):** TPV Aplikazioa (`desktop_tpv_csharp` — C# .NET 10 WinForms, `BaseTpvForm`, `IApiService`, `ApiService`, `Theme`, pantaila guztiak — `TxataForm` barne — eta DTOak).

---

### 4. Gerente aplikazioa martxan jartzea (`IG - Ander`)

- **Entregatu beharrekoa:** Aurkeztu egin beharko da aplikazioan login-a egin daitekeela zerbitzariko APIaren kontra.
- **Egungo egoera:**
  - [admin_desktop_java](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/admin/admin_desktop_java) (JavaFX) garatuta dago (`target/jatetxea-admin-desktop-1.0.0.jar` eraikita).
  - [SaioHasieraKontrolagailua.java](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/admin/admin_desktop_java/admin_desktop_java/src/main/java/eus/goierri/jatetxea/admin/controller/SaioHasieraKontrolagailua.java) eta [ApiBezeroa.java](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/admin/admin_desktop_java/admin_desktop_java/src/main/java/eus/goierri/jatetxea/admin/api/ApiBezeroa.java) fitxategiek `/health` egiaztatzen dute 10 segundoro eta APIaren kontra saioa hasten dute (`http://localhost:5050/api/v1` lehenetsita edo `API_BASE_URL` ingurune-aldagaiarekin, beraz `http://192.168.20.5:5050/api/v1` zerbitzariaren kontra zuzenean exekuta daiteke).

---

### 5. Diseinu sistema sortuta egon behar da (`IG - Ander`)

- **Entregatu beharrekoa:** (Ez da fitxategi zehatzik eskatzen, baina sortuta egon behar da).
- **Egungo egoera:**
  - **T1 Jatetxea v2.0 (_Warm Hospitality_)** diseinu-sistema definituta eta inplementatuta dago:
    - **TPV C#:** [Theme.cs](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/UI/Theme.cs), estilo-gida irudia (`00_estilo_gida.png`) eta Figma fitxategia (`DVmurlGmkzECO2NE6jTI8Y`).
    - **Android Komandera:** [01_UI_UX_ANDROID_ERROMA_EUSKAL_DISEINUA.md](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android/design/01_UI_UX_ANDROID_ERROMA_EUSKAL_DISEINUA.md) eta Figma estekak.
    - **Gerente JavaFX:** [design/figma/README.md](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/admin/admin_desktop_java/admin_desktop_java/design/figma/README.md) fitxategian tokenak eta neurriak jasota daude, baina ohar hau du: _"Ez da Figma kontu edo `.fig` fitxategi pribaturik sortu"_, eta `fakturak` / `txata` pantailak ez daude dokumentu horretan zerrendatuta.

---

### 6. Erronkaren azpiegitura: 2 SW (VLAN-ak Trunk lotura), PatchPanel, Kableatua (`SI - Estebe`)

- **Entregatu beharrekoa:** 2104 gelan instalakuntza eginda.
- **Egungo egoera:**
  - 2104 gelan muntatuta eta probatuta dago (2026-12-01):
    - 2 Switch fisiko (Rack-eko Switch nagusia + mahai gaineko **Cisco SG200-50**), VLAN 10 (`LAN`), VLAN 20 (`DMZ`), VLAN 30 (`WAN`) eta `802.1Q` Trunk loturarekin.
    - Pareteko hartune / patch panel eta kableatu egituratua egiaztatuta.
  - Dokumentazioa eguneratuta dago: [rack_eta_kableatu_egituratua.md](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/03_laborategi_fisikoa/03_kableatu_eta_rack/rack_eta_kableatu_egituratua.md), [switch_mahaia_dokumentazioa.md](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/03_laborategi_fisikoa/switch_mahaia_dokumentazioa.md) eta [switch_rack_dokumentazioa.md](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/03_laborategi_fisikoa/switch_rack_dokumentazioa.md).

---

### 7. Win 2026 zerbitzaria muntatuta + FW bitartez Internet + "Escritorio virtual" (`SI - Estebe`)

- **Entregatu beharrekoa:** 2104 gelan instalakuntza eginda.
- **Egungo egoera:**
  - `WIN-U1CN1H8S33S` (Windows Server 2025, `192.168.10.5/24`, VLAN 10) muntatuta eta erabat operatibo dago (Active Directory `jatetxea.local`, DNS, DHCP, MySQL 8.4, Windows Defender).
  - Mahai gaineko ekipoetatik **RDP (`3389/TCP`, `mstsc`)** bidezko sarbidea eta OPNsense suebakiaren bidezko Internet konexioa 2026-12-01ean egiaztatuta daude ([Checklist_zibersegurtasuna_sistema_fisikoa_azterketa.md](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/05_erronka_egin_beharrak/sistema_informatikoak_zibersegurtasuna/Checklist_zibersegurtasuna_sistema_fisikoa_azterketa.md)).

---

### 8. Ubuntu zerbitzaria muntatua + FW bitartez Internet + SSH (`SI - Estebe`)

- **Entregatu beharrekoa:** 2104 gelan instalakuntza eginda.
- **Egungo egoera:**
  - `1taldea-dmz` (Ubuntu Server 26.04.1 LTS, `192.168.20.10/24`, VLAN 20 DMZ) muntatuta dago, sistema eguneratuta (`0` pakete zain), ClamAV aktibo eta Docker bidez Web (`:80`) + REST API (`:5050`) martxan.
  - Mahai gaineko ekipoetatik **SSH (`22/TCP`, `ssh taldea1@192.168.20.10`)** bidezko sarbidea eta Internet konexioa 2026-12-01ean egiaztatuta daude.

---

### 9. Firewall muntatuta (OPNsense) (`Z - Estebe`)

- **Entregatu beharrekoa:** PC-Zerbitzari batean OPNsense muntatuta eta lehen konfigurazioa eginda LAN, WAN sareak elkar ikusteko. Suhesia komunikazio armairuan gordeko da.
- **Egungo egoera:**
  - **OPNsense 25.7 (amd64)** muntatuta dago 3 interfaze fisikorekin: `LAN (re0)` `192.168.10.1/24`, `OPT1/DMZ (re1)` `192.168.20.1/24` eta `WAN (re2)` `192.168.115.159/24` (`WAN_DHCP`).
  - 2026-12-01ean interfazeen esleipena konpondu zen eta LAN ↔ WAN bideratzea, DMZ DHCP eta Zero-Trust isolamendua probatuta daude ([03_laborategi_fisikoa/README.md](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/03_laborategi_fisikoa/README.md)).

---

### 10. Mugikorreko TPV aplikazioa diseinatu (`MP - Joseba`)

- **Entregatu beharrekoa:** Hausnartu eta diseinatu nolakoa izan behar den zuen APP hori. Pantailak, botoiak, irudiak, datuak…
- **Egungo egoera:**
  - Eskatutako diseinu-fasera mugatu beharrean, aplikazio osoa ([zerbitzaria_komandera_android](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android)) garatuta eta dokumentatuta dago:
    - Pantaila guztien diseinua Figman (**Smartphone UI v2.0** eta **Tablet POS v2.0**).
    - UI/UX dokumentazio zehatza ([01_UI_UX_ANDROID_ERROMA_EUSKAL_DISEINUA.md](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android/design/01_UI_UX_ANDROID_ERROMA_EUSKAL_DISEINUA.md) eta [02_FIGMA_GIDA_ETA_KOMPONENTEAK.md](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android/design/02_FIGMA_GIDA_ETA_KOMPONENTEAK.md)).
    - Pantaila-argazkiak (`img/01_login_screen.png` – `06_barra_gorka.png`) eta botoi, ikono, kolore, datu-fluxu eta gailu fisikoko probak eginda.

---

## Dokumentazio Orokorraren Egoera

- **`03_laborategi_fisikoa/` eta `05_erronka_egin_beharrak/sistema_informatikoak_zibersegurtasuna/`:** ✅ **Eguneratuta (2026-12-01).**
- **`04_dokumentazioa/Garapen_faseak/`:** ⚠️ **Eguneratu gabe.** `1-Analisia` – `6-Mantentzea` dokumentuetako checklistak (`- [ ]`) markatu gabe daude, eta zaharkitutako bide-izenak dituzte (adib. `db/datu_basea_schema.sql` jartzen du, gaur egun `db/01_egitura_schema.sql` denean).
- **`04_dokumentazioa/garapen_diagramak/`:** ✅ **Eguneratuta (2026-12-02).** `EER_diagarama_datu_basea.pdf` (18 taula + 3 bista) eta `klase_diagrama.drawio.pdf` (3 orri bektorial: Sistema Osoa, Gerente JavaFX eta TPV C#) eguneratuta daude.

---

## Abenduak 9 Aurretik Egin Beharrekoak (Ekintza-Zerrenda)

1. ~~**[1. puntua - DA]** MySQL Workbench-en (`jatetxea_mysql.mwb`) `hornitzaileak` eta `txat_mezuak` gehitu eta EER diagrama berriz esportatu.~~ ✅ **Eginda (2026-12-02)**
2. ~~**[1. puntua - DA]** Zerbitzarian datu-basea eta taulak sortuta daudela erakusten duen pantaila-argazkia atera eta repoan gorde.~~ ✅ **Eginda (2026-12-02)**
3. **[2. puntua - DA]** Egiaztatu [appsettings.json](file:///C:/Dev/GoierriEskola/1T_Jatetxea_erronka_agents/01_aplikazioak/zerbitzari_langileak/desktop_tpv_csharp/appsettings.json) fitxategiko API helbidea (`5051` vs `5050` edo `192.168.20.5:5050`) aurkezpeneko zerbitzariarekin bat datorrela.
4. ~~**[3. puntua - IG]** `klase_diagrama.drawio` eguneratu eta `klase_diagrama.drawio.pdf` 3 orriekin berriz esportatu.~~ ✅ **Eginda (2026-12-02)**
5. **[5. puntua - IG]** _(Aukerakoa)_ `admin_desktop_java/design/figma/README.md` dokumentuan `fakturak` eta `txata` pantailak gehitu diseinu-sistemaren zerrendara.
