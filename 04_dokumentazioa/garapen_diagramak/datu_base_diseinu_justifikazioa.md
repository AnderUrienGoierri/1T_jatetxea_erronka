# Datu-Basearen Diseinuaren Berrikuspena eta Erabaki Teknikoen Justifikazioa

Dokumentu honek **1T Jatetxea** proiektuko datu-basearen (`jatetxea_db`) diseinuaren inguruan irakaslearekin aztertutako proposamenak, hartutako erabakiak eta horien arrazoi teknikoak biltzen ditu.

---

## 1. Laburpen Exekutiboa

| Proposamena / Aldaketa | Erabakia | Arrazoia labur |
|---|---|---|
| `langile_bajak`, `langile_kontratuak` eta `langile_fitxaketak` ER diagramatik ezkutatzea | **Onartua (diagramatik kenduta)** | Odoo ERP-k kudeatzen ditu (`odoo_employee_id` bidez lotuta); gure aplikazioek ez dituzte zuzenean kontsultatzen. |
| `bezeroak` taula ezabatzea (bezeroen login-ik ez dagoelako) | **Mantentzea gomendatzen da** | Ez da autentifikazio-taula bat, `erreserbak`, `iritziak` eta `fakturak` normalizatzeko (3NF) kontaktu-taula baizik. |
| `ordainketak` eta `fakturak` taulak bateratzea | **Bereizita mantentzea gomendatzen da** | `fakturak`-ek hornitzaileen erosketa-fakturak eta stocka ere kudeatzen ditu; batzeak NULL-ez betetako 35+ zutabeko taula desnormalizatua sortuko luke. |
| `fakturak` eta `bezeroak` lerrokatzea (`bezeroa_id` + `nif`, `helbidea`) | **Aplikatua (SQL + API + DBak + ER)** | `fakturak` taulako `bezero_nif`, `bezero_izena` eta `bezero_helbidea` testu-zutabe errepikatuak kendu dira, eta `bezeroa_id` FK bidez lotu da `bezeroak` taularekin. |
| Iritzien egiaztapena tiket-kode bidez (`iritziak.tiket_zenbakia`) | **Aplikatua (SQL + API + Web + Flutter + DBak + ER)** | Login-ik jarri gabe spam eta iritzi faltsuak saihesteko, ordaindutako tiket baliodun batek (`ordainketak.tiket_zenbakia`) behin bakarrik utzi dezake iritzia. |
| DBA kalitate-hobekuntzak (osotasuna + errendimendua) | **Aplikatua (SQL + DB fisikoa + DB birtuala)** | `erreserbak.slot_aktiboa` UNIQUE hobetua, `fk_ordainketak_langileak` FK, finantza `CHECK`ak eta 3 errendimendu-indize berri. |

---

## 2. Proposamenen Azterketa Xehatua

### 2.1. HR Taulak (`langile_bajak`, `langile_kontratuak`, `langile_fitxaketak`) ER Diagramatik Ezkutatzea

* **Erabakia:** **Aplikatzea (ER diagramatik ezkutatu, datu-basean mantenduz).**
* **Justifikazioa:**
  * Gure garapeneko aplikazio operatiboek (ASP.NET Core REST API, C# TPV, Android Komandera, Java Desktop, Flutter eta Web PHP) **ez dute inon erabiltzen** hiru taula horietako bat ere.
  * Giza Baliabideen (HR) kudeaketa osoa (kontratuak, lan-orduak, fitxaketak eta bajak/oporrak) **Odoo 17 ERP** sistematik kudeatzen da, `langileak.odoo_employee_id` eremuaren bidez lotuta.
  * Horregatik, aplikazioen garapen-diagramatik hiru entitate horiek ezkutatzeak diagrama garbiagoa, irakurgarriagoa eta aplikazioen benetako irismenarekin zehatzago lerrokatua bihurtzen du.

---

### 2.2. `bezeroak` Taula Mantentzea (Bezeroen Login-ik Gabe)

* **Erabakia:** **`bezeroak` taula mantentzea.**
* **Justifikazioa:**
  1. **Ez da autentifikazio-taula bat:** `bezeroak` taulak ez dauka erabiltzaile/pasahitzik (`izena`, `abizena`, `nif`, `helbidea`, `telefonoa`, `emaila`). Bere helburua ez da login-a ematea, baizik eta bezeroen kontaktu- eta fakturazio-datuak zentralizatzea.
  2. **Normalizazioa (3NF) eta datu-errepikapena saihestea:** Gaur egun **hiru taula** daude `bezeroa_id` gako arrotzaren (FK) bidez lotuta:
     * `erreserbak` (mahai-erreserbak)
     * `iritziak` (bezeroen balorazioak)
     * `fakturak` (faktura osoak eskatzen dituzten bezero edo enpresak)
     
     Bezero berak hainbat erreserba, iritzi edo faktura egiten baditu, APIak automatikoki identifikatzen du (`emaila` edo `nif` bidez) eta ez ditu bere datuak erregistro bakoitzean errepikatzen.
  3. **Inplementazioaren koherentzia:** `bezeroak` ezabatzeak `erreserbak`, `iritziak` eta `fakturak` desnormalizatzea ekarriko luke, eta REST APIan zein bezero-aplikazioetan (Web PHP, Flutter, TPV, Android) ~50 erreferentzia berregituratzea.

---

### 2.3. `ordainketak` eta `fakturak` Taulak Bereizita Mantentzea

* **Erabakia:** **Bi taulak bereizita mantentzea.**
* **Zergatik dirudien bateragarria lehen begiratuan:**
  * Jatetxeko salmenta batean (`OrdainketakController`), eskaera bat kobratzean `ordainketak` erregistroa (TPV tiketa) eta `fakturak` erregistroa (`Salmenta` / `Sinplifikatua`) sortzen dira, zenbait eremu partekatuz (`eskaera_id`, `data`, zenbatekoa, metodoa).
* **Zergatik EZ den egokia taula bakarrean batzea:**
  1. **`fakturak` taulak bi domeinu ezberdin biltzen ditu (Salmentak + Erosketak):** `fakturak` ez da soilik bezeroen kobrantzetarako; **hornitzaileen erosketa- eta gastu-fakturak** ere kudeatzen ditu (`mota = 'Erosketa'`, `hornitzailea_id`, `epemuga_data`), eta zuzenean lotuta dago biltegiko sarrerekin (`stock_mugimenduak.faktura_id`). Kasu horietan `eskaera_id` NULL da eta ez dago TPV ordainketarik.
  2. **Taula erraldoia eta NULL-ez betea sortuko litzateke:** Bi taulak batuz gero, 35 zutabe baino gehiagoko taula bakarra geratuko litzateke:
     * Hornitzaileen erosketa-fakturetan NULL izango lirateke TPV zutabe guztiak (`tiket_zenbakia`, `jasotakoa`, `itzulitakoa`, `txartel_maskaratua`, `txartel_marka`, `operazio_kodea`, `token_zifratua`, `tiket_testua`...).
     * Bezeroen TPV tiketetan NULL izango lirateke hornitzaileen eta epemugen zutabeak (`hornitzailea_id`, `hornitzailea`, `hornitzaile_cif`, `epemuga_data`...).
  3. **Kontzeptu bereiziak dira negozio-logikan eta kontabilitatean:**
     * **`fakturak`:** dokumentu fiskal eta kontablea (oinarri zergagarria, BEZ likidazioa, `Ordaindua`/`Zain`/`Ezeztatua` egoerak, epemugak).
     * **`ordainketak`:** TPV transakzio teknikoa (eskudiruaren kanbioa, txartelaren PCI-DSS maskaraketa, Bizum/Wallet operazio-kodea, 80mm-ko inprimagailu termikoaren tiketa eta ordainketa zatituak).

---

## 3. Egindako Hobekuntza Gehigarria (Eskema + API + Diagrama Lerrokatzea)

Berrikuspenean antzeman zen `fakturak` taulan bezeroaren datuak testu lau gisa errepikatuta zeudela (`bezero_nif`, `bezero_izena`, `bezero_helbidea`), ER diagraman `bezeroa_id (FK)` agertzen zen bitartean.

Desadostasun hori konpondu eta normalizazioa indartzeko, honako aldaketa hauek aplikatu dira **SQL eskeman, hasierako datuetan, REST APIan (NHibernate) eta zerbitzari fisiko zein birtualeko MySQL datu-baseetan**:

1. **`bezeroak` taulan gehituta:** `nif VARCHAR(20) NULL` eta `helbidea VARCHAR(200) NULL`.
2. **`fakturak` taulan aldatuta:** `bezero_nif`, `bezero_izena` eta `bezero_helbidea` kendu, eta `bezeroa_id INT NULL` gehitu (`fk_faktura_bezeroa` gako arrotzarekin `bezeroak(id)` taulara, `ON DELETE SET NULL ON UPDATE CASCADE`).
3. **REST APIaren bateragarritasuna:** `FakturaMap` eta `FakturaRepository` eguneratu dira `bezeroa_id` erabiltzeko, eta `FakturaDTO`-k bezeroaren izena/NIF/helbidea harremanetik ebazten ditu, bezero-aplikazioekin bateragarritasun osoa mantenduz.

---

## 4. Tiket-Kode Bidezko Iritzien Egiaztapena (Login-ik Gabe)

Bezeroei login derrigorrezkoa ezarri gabe (jatetxeko erabiltzaile-esperientzia ez zailtzeko) baina iritzi faltsuak eta spam-a guztiz kontrolatzeko, **ordainagiriaren tiket-kode bidezko egiaztapena** inplementatu da:

1. **Datu-basea (`iritziak`):** `tiket_zenbakia VARCHAR(50) NULL UNIQUE` zutabea eta `fk_iritziak_tiketa` gako arrotza (`REFERENCES ordainketak(tiket_zenbakia)`) gehitu dira.
2. **Negozio-logika (REST API):** `POST /api/v1/iritziak` egitean, APIak egiaztatzen du `tiketZenbakia` benetan ordaindutako ordainketa bati dagokiola (`ordainketak.egoera = 'Arrakastatsua'`) eta oraindik erabili gabe dagoela (`409 Conflict` berriz saiatuz gero).
3. **Bezero-aplikazioak:** Web PHP eta Flutter aplikazioetan `Tiket-kodea (*)` eremua eta `✓ Egiaztatua` bereizgarria gehitu dira.
4. **Bezero arruntak (*walk-in*):** Eskaera edo faktura sinplifikatu batean bezeroak ez baditu datuak eman, `bezeroa_id` **`NULL`** uzten da (ez da bezero faltsurik sortzen `bezeroak` taulan).

---

## 5. DBA Kalitate- eta Errendimendu-Hobekuntzak

Datu-basearen auditoria teknikoaren ondoren, ondorengo hobekuntzak aplikatu dira `db/01_egitura_schema.sql`-en eta zerbitzari fisiko zein birtualeko MySQL 8.4 instantzietan:

1. **Erreserba ezeztatuek mahaia ez blokeatzea (`erreserbak`):** `slot_aktiboa` zutabe birtuala (`GENERATED ALWAYS AS (IF(ezabatua = 0 AND egoera <> 'Ezeztatua', 1, NULL)) VIRTUAL`) gehitu da `uq_erreserba_mahaia_data_txanda (mahaia_id, data, txanda, slot_aktiboa)` murrizketan. Horrela, erreserba bat ezeztatzean mahaia libre geratzen da berriro erreserbatzeko.
2. **Erreferentzia-osotasun osoa (`ordainketak`):** `fk_ordainketak_langileak` gako arrotza (`langilea_id -> langileak(id)`) eta `idx_ordainketa_langilea` indizea gehitu dira.
3. **Finantza-balidazioak (`CHECK`):** `fakturak` taulan (`oinarri_zergagarria >= 0`, `bez_ehunekoa BETWEEN 0 AND 100`, `bez_zenbatekoa >= 0`, `guztira >= 0`) eta `ordainketak` taulan (`jasotakoa >= zenbatekoa`, `itzulitakoa >= 0`).
4. **Errendimendu-indizeak:** `bezeroak(nif)` (fakturen bilaketetarako), `eskaera_lerroak(egoera)` (sukaldeko KDS pantailarako) eta `stock_mugimenduak(lehengaia_id, data)` (auditoria historikorako).

