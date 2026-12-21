# Datu-Basearen Diseinuaren Berrikuspena, 3NF Normalizazioa eta Erabaki Teknikoen Justifikazioa

Dokumentu honek **1T Jatetxea** proiektuko datu-basearen (`jatetxea_db`, bertsioa `4.0`) diseinuaren berrikuspen osoa, 3. Forma Normalaren (3NF) egiaztapena, soberako datu/taulen garbiketa eta hartutako erabaki teknikoen justifikazioa biltzen ditu.

---

## 1. Laburpen Exekutiboa (14 Taula Operatibo + 3 VIEW)

| Proposamena / Aldaketa | Erabakia | Arrazoia labur |
|---|---|---|
| `langile_bajak`, `langile_kontratuak` eta `langile_fitxaketak` ezabatzea | **Aplikatua (SQL + Seed + ER)** | Odoo 17 ERP-k kudeatzen ditu (`langileak.odoo_employee_id` bidez lotuta); aplikazio operatiboek ez dituzte inon erabiltzen (0 erreferentzia kodean). |
| `lehengaiak.hornitzailea` testu-zutabea kentzea | **Aplikatua (SQL + Seed + API + VIEW)** | 3NF urraketa (mendekotasun iragankorra `hornitzailea_id -> hornitzaileak.izena`). Orain `hornitzailea_id` FK bidez soilik ebazten da. |
| `fakturak.hornitzaile_cif` testu-zutabea kentzea | **Aplikatua (SQL + Seed + API)** | 3NF urraketa (`hornitzailea_id -> hornitzaileak.cif`). `Iberdrola Energia` hornitzaile gisa gehitu da (`id = 9`), erosketa-faktura guztiak FK bidez lotuz. |
| `ordainketak` eta `fakturak` taulak bateratzea (`igorlea` / `hartzailea`) | **Aplikatua (SQL + API + ER)** | `ordainketak` taula kendu eta finantza-eragiketa guztiak (TPV tiketak + salmenta/erosketa fakturak) `fakturak` taula bakarrean bildu dira. |
| `bezeroak` taula mantentzea eta `fakturak`-ekin lerrokatzea (`bezeroa_id`) | **Aplikatua (SQL + API + ER)** | Ez da login-taula bat, `erreserbak`, `iritziak` eta `fakturak` normalizatzeko (3NF) kontaktu- eta fakturazio-taula baizik (`nif UNIQUE`, `helbidea`). |
| Iritzien egiaztapena tiket-kode bidez (`iritziak.tiket_zenbakia`) | **Aplikatua (SQL + Seed + API + Web + Flutter + ER)** | Login-ik jarri gabe spam eta iritzi faltsuak saihesteko, ordaindutako tiket baliodun batek (`fakturak.tiket_zenbakia`) behin bakarrik utzi dezake iritzia. |
| Soberako indizeak, ENUM akatsak eta murrizketak garbitzea | **Aplikatua (SQL + API + Admin Java)** | `mahaiak.kokapena`-tik `'Barran'` bikoiztua kenduta; `fakturak` eta `bezeroak`-eko indize bikoiztuak kenduta; `platerak.izena UNIQUE`, `langileak.odoo_employee_id UNIQUE` eta `chk_txat_ez_bere_buruari` gehituta. |

---

## 2. Normalizazioaren (1NF / 2NF / 3NF) Auditoria eta Garbiketa

### 2.1. Kendutako Soberako Taulak eta Zutabe Errepikatuak

1. **Odoo HR taulak ezabatuta (`langile_kontratuak`, `langile_fitxaketak`, `langile_bajak`):**
   * Gure aplikazio operatiboek (ASP.NET Core REST API, C# TPV, Android Komandera, Java Desktop, Flutter eta Web PHP) ez dituzte hiru taula horiek inon kontsultatzen.
   * Gainera, `langile_fitxaketak.lan_orduak` eta `langile_bajak.egun_kopurua` eratorritako datu errepikatuak ziren.
   * HR kudeaketa osoa **Odoo 17 ERP** sisteman dago zentralizatuta, `langileak.odoo_employee_id (UNIQUE)` eremuaren bidez lotuta. Horrela, `jatetxea_db` **14 taula operatibotan** geratu da, ER diagramarekin 1:1 lerrokatuta.
2. **`lehengaiak.hornitzailea` kenduta (3NF zuzenketa):**
   * Aurretik `hornitzailea_id (FK)` eta `hornitzailea VARCHAR(120)` biak gordetzen ziren. Hornitzailearen izena aldatuz gero, datuak inkonsistenteak geratzen ziren.
   * Orain `hornitzailea_id` FK bidez lotzen da `hornitzaileak(id)` taularekin, eta `v_erosi_beharreko_lehengaiak` ikuspegiak zein C# APIak `LEFT JOIN` / `Fetch` bidez ebazten dute izena (0 aldaketa bezero-aplikazioetan).
3. **`fakturak.hornitzaile_cif` kenduta (3NF zuzenketa):**
   * `hornitzailea_id (FK)` bidez `hornitzaileak.cif`-etik zuzenean lortzen da. `02_hasierako_datuak.sql`-en `Iberdrola Energia` (`id = 9`, `A48010615`) gehitu da hornitzaile gisa, `F2026-G005` faktura ere FK bidez lotuta gera dadin.
4. **Soberako indizeak eta ENUM bikoiztuak garbituta:**
   * `fakturak` taulan `idx_faktura_zenbakia` eta `idx_faktura_tiket` kendu dira (`UNIQUE` murrizketak berak indizea sortzen baitu).
   * `bezeroak` taulan `nif` `UNIQUE` bihurtu da (MySQL-k hainbat `NULL` onartzen ditu) eta `idx_bezero_nif` bikoiztua kendu da.
   * `mahaiak.kokapena` ENUM-etik `'Barran'` bikoiztua kendu da (`'Barra'`, `'Jantoki Nagusia'`, `'Terraza'`, `'VIP'`).
   * `platerak.izena` `UNIQUE` jarri da kartan plater bikoizturik ez sartzeko, eta `txat_mezuak`-en `chk_txat_ez_bere_buruari` gehitu da.

---

### 2.2. Nahita Mantendutako Eremu Bereziak (Justifikazio Teknikoa)

1. **`eskaera_lerroak.unitate_prezioa` (Prezio historikoa):**
   * Ez da 3NF urraketa, baizik eta **une jakin bateko fakturazio-argazkia** (*historical snapshot*). Bihar `platerak.prezioa` aldatzen bada, iraganeko eskaeren eta tiketen zenbatekoa ez da inoiz aldatzen.
2. **`eskaerak.guztira` (Kontrolatutako cache transakzionala):**
   * TPV eta KDS pantailek milisegundotan irakurtzen duten eremua da, eta beti NHibernate transakzio pesimisten barruan eguneratzen da (`POST/DELETE /eskaerak/.../lerroak`), beraz koherentzia bermatuta dago.
3. **`fakturak.igorlea`, `hartzailea`, `oinarri_zergagarria`, `bez_zenbatekoa`, `guztira`:**
   * Lege fiskalaren arabera, jaulkitako faktura/tiket batek **aldaezina** izan behar du (nahiz eta etorkizunean bezero edo hornitzaile baten izen soziala aldatu, eta BEZ biribiltze zentimoak finkatuta gera daitezen).
4. **`platerak.alergenoak` (`VARCHAR(200)`):**
   * Karta digitalean testu informatibo gisa erakusteko eremua da; ez da alergeno bakoitzeko iragazketa erlazionalik edo txostenik egiten, beraz pragmatismoagatik testu-etiketa gisa mantentzen da.

---

## 3. Diseinu-Erabaki Nagusiak

### 3.1. `bezeroak` Taula Mantentzea (Bezeroen Login-ik Gabe)
* Ez da autentifikazio-taula bat (`erabiltzaile/pasahitz` gabe), baizik eta `erreserbak`, `iritziak` eta `fakturak` normalizatzeko (3NF) kontaktu- eta fakturazio-taula.
* Bezero arruntetan (*walk-in*) `fakturak.bezeroa_id` **`NULL`** uzten da, bezero faltsurik ez sortzeko.

### 3.2. `ordainketak` eta `fakturak` Bateratzea (`igorlea` / `hartzailea`)
* **Salmenta (`mota = 'Salmenta'`):** `igorlea = '1T Jatetxea S.L.'`, `hartzailea = bezeroa` (edo `'Bezero Arrunta'`). TPV eremu teknikoak (`tiket_zenbakia`, `jasotakoa`, `itzulitakoa`, `txartel_maskaratua`, `txartel_marka`, `operazio_kodea`, `token_zifratua`, `tiket_testua`) betetzen dira.
* **Erosketa (`mota = 'Erosketa'`):** `igorlea = hornitzailea`, `hartzailea = '1T Jatetxea S.L.'`, `hornitzailea_id (FK)` lotuta eta TPV eremuak `NULL`.

### 3.3. Tiket-Kode Bidezko Iritzien Egiaztapena
* `iritziak.tiket_zenbakia VARCHAR(50) NULL UNIQUE` + `fk_iritziak_tiketa REFERENCES fakturak(tiket_zenbakia)`.
* Ordaindutako tiket bakoitzak iritzi bakar bat ahalbidetzen du (`409 Conflict` errepikatuz gero).

### 3.4. DBA Osotasun- eta Errendimendu-Neurriak
* **`erreserbak.slot_aktiboa` (`GENERATED VIRTUAL`):** `UNIQUE (mahaia_id, data, txanda, slot_aktiboa)` murrizketak erreserba aktibo bikoitzak blokeatzen ditu, baina ezeztatutako erreserbek mahaia libre uzten dute.
* **`CHECK` murrizketak:** `uneko_stocka >= 0`, `kantitatea > 0`, `edukiera > 0`, `balorazioa BETWEEN 0 AND 5`, finantza-balio ez-negatiboak eta `jasotakoa >= guztira`.
* **Soft Delete (`ezabatua`, `ezabatze_data`) + `ON DELETE RESTRICT`:** Trazabilitate fiskal eta operatiboa mantentzeko.
