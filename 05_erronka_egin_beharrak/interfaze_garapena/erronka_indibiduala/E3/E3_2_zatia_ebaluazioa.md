# E3 — 2. Zatia: Diseinuaren Ebaluazioa

**Ariketa:** `E3_2_zatia.png` — Taldekideen diseinuen ebaluazioa  
**Aztertutako diseinua:** `1_interfazea_zirriborroa_digitalizatua.pdf` (Goierri Motors · Auto Aholkularitza — 1. Interfazea)  
**Oinarri teorikoa:** `INTERFAZEEN_GARAPENA_TEORIA_LABURPENA.pdf` eta `MVC_ETA_JAVAFX_PANE_LABURPENA.pdf`

---

## Diseinuko 3 puntu fuerte

1. **Sistemaren egoeraren ikusgarritasuna eta erabiltzailearen kontrola (Nielsen H1, H3 eta Gestalt G6 — Jarraitutasuna):**
   - Goiburuko `1. Iragazketa -> 2. Pertsonalizazioa` *stepper*-ak (urratsez urratseko barrak) argi erakusten du erabiltzaileari prozesuko zein puntutan dagoen (H1 + G6).
   - Eskuinean dagoen `6/20 auto` kontagailuak eta goiko berrezartzeko botoiak berehalako feedbacka eta hutsetik hasteko kontrol argia ematen diote (H1, H3).

2. **Karga kognitiboa murriztea eta antolaketa bisual argia (Hansen-en 2. printzipioa, Nielsen H6 eta Gestalt G1/G3):**
   - Ezkerreko panelean 5 iragazki-bloke zenbakitu daude (`1. Erabilera modua` ... `5. Markak`), eskuz idatzi beharrik gabe klik edo hautapen bidez erabiltzeko (botoiak, *slider*-ak eta *ComboBox*-ak → *gogoratu beharrean, ezagutu*, H6).
   - Gestalt-en **Hurbiltasuna (G1)** eta **Eskualde komuna (G3)** legeak ondo betetzen dira: iragazkien zona eta auto-txartelen sareta argi bereizita daude, eta txartel bakoitzak bere barruko informazioa (etiketak, irudia, izenburua, zehaztapenak, prezioa eta `Jarraitu ->`) multzo bakar gisa biltzen du.

3. **JavaFX-eko diseinu egokigarrirako (Responsive) arkitektura egokia (`MVC_ETA_JAVAFX_PANE_LABURPENA.pdf`):**
   - Zirriborroaren egitura zuzenean itzultzen da JavaFX-eko edukiontzi gomendatuetara: `BorderPane` erroan (`TOP` goiburua, `LEFT` iragazki-panela `ScrollPane` + `VBox` batean, `CENTER` auto-txartelak `FlowPane`/`TilePane` sareta batean), Z/F irakurketa-ordena naturalari jarraituz (goian-ezkerrean hasi, behean-eskuinean amaitu).

---

## Diseinuko 3 hobetzeko alderdi

1. **Iragazki aktiboen laburpenik eza, *slider* balio ikusezinak eta *reset* ikono anbiguoa (Nielsen H1, H2, H3):**
   - Eskuineko aldean ez dago aplikatutako iragazki aktiboen txip-barrarik (adib. `Gasolina ×`); beraz, ezkerreko panela korritzen bada edo iragazki asko badaude, zailagoa da unean aktibo zer dagoen ikustea (H1) eta banaka kentzea (H3).
   - `3. Aurrekontu-tartea` atalean `Gutxienekoa: (€)` eta `Gehienekoa: (€)` etiketen ondoan ez da *slider*-aren uneko zenbakizko balioa agertzen, eta goiko-eskuineko berrezartze-geziak testu-etiketarik ez duenez (H2), nahasgarria izan daiteke ("datuak freskatu" ala "iragazkiak garbitu").

2. **Balidazio logikoak (*Constraints*) eta irisgarritasuna kolore hutsean ez oinarritzeko (8. gaia, H5 eta WCAG 2.2):**
   - `3. Aurrekontu-tartea` bi *slider* bereizitan jartzean, zirriborroan ez da aurreikusten muga logikorik (*logical constraint*, 8. gaia / H5) `Gutxienekoa > Gehienekoa` ez gertatzeko.
   - `5. Markak` ataleko botoietan ez da adierazten aukeratuta edo baztertuta dauden bereizteko seinale bisualik; WCAG 2.2 (POUR — *Hautemangarria*) arauaren arabera, egoerak ezin dira kolore hutsean oinarritu, ikonoak (`✓`/`✕`) edo ertz/testu desberdinak ere behar dira.

3. **Fitts-en Legea ekintza nagusian eta egoera berezien falta (3. gaia, H9 eta Responsive 6 arauak):**
   - Txarteletako `Jarraitu ->` botoia txiki samarra da beheko ertzean; Fitts-en Legearen arabera (*Handia + Gertu = Azkar*), ekintza nagusia denez botoi zabalagoa eta nabarmenagoa izatea komeni da (gutxienez `48×48 dp` / `24×24 px` ukipen-eremua).
   - Ez da zehazten **egoera hutsa (*empty state*)** iragazkiekin `0/20 auto` ateratzen denean zer mezu eta irtenbide erakusten den (H9), ezta pantaila txikietan (`< 1000 px`) ezkerreko panela nola egokituko den (`ScrollPane` / `setVisible(false)` + `setManaged(false)`).
