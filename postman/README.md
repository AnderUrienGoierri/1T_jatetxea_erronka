# 1T Jatetxea - Postman API Bilduma eta Ingurunea

Karpeta honek 1T Jatetxea proiektuko ASP.NET Core REST API osoaren Postman bilduma (Collection v2.1) eta ingurune aldagaiak (Environment) biltzen ditu, zuzenean Postman-en inportatu eta probak egiteko prest.

---

## 1. Fitxategiak

| Fitxategia | Deskribapena |
|---|---|
| `1T_Jatetxea_REST_API.postman_collection.json` | APIko kontroladore, taula eta metodo guztien bilduma (GET, POST, PUT, DELETE). |
| `1T_Jatetxea_Local.postman_environment.json` | Ingurune aldagaia lokalerako eta sareetarako (`localhost:5050`, `baseUrl`, `serverUrl`, `jwtToken`). |
| `1T_Jatetxea_DMZ_Fisikoa.postman_environment.json` | Sistema fisikoko DMZ ingurunerako (`192.168.20.5:5050`, `jwtToken`). |
| `1T_Jatetxea_VM_DMZ.postman_environment.json` | Makina birtualeko DMZ ingurunerako (`127.0.0.1:5051`, `jwtToken`). |
| `generate_collection.py` | Bilduma automatikoki berreraikitzeko Python script laguntzailea. |

---

## 2. Nola Inportatu Postman-en eta JWT Autentifikazioa

1. Ireki **Postman**.
2. Egin klik goiko ezkerreko **Import** botoian.
3. Arrastatu fitxategi hauek edo hautatu eskuz:
   - `postman/1T_Jatetxea_REST_API.postman_collection.json`
   - `postman/1T_Jatetxea_Local.postman_environment.json`
   - `postman/1T_Jatetxea_DMZ_Fisikoa.postman_environment.json` (sistema fisikoa: `192.168.20.5:5050`)
   - `postman/1T_Jatetxea_VM_DMZ.postman_environment.json` (makina birtuala: `127.0.0.1:5051`)
4. Goiko eskuineko inguruneen zabalgarrian (Environment dropdown), hautatu erabili nahi duzun ingurunea: **"1T Jatetxea - Lokala & Sareak"**, **"1T Jatetxea - DMZ Fisikoa (192.168.20.5:5050)"** edo **"1T Jatetxea - Makina Birtuala (DMZ :5051)"**.
5. **JWT Tokena lortzeko:** exekutatu `06. Langileak & Saio-hasiera` -> `POST 04. Langile Login / PIN Egiaztapena` (`POST {{baseUrl}}/langileak/login`). Test script-ak automatikoki gordeko du jasotako tokena `{{jwtToken}}` aldagaian, `GET /langileak/nire-profila` eta `GET /txostenak/auditoria-segurua` bezalako endpoint babestuak zuzenean erabiltzeko.

---

## 3. Bildumaren Egitura (14 Karpeta eta Endpoint Guztiak)

### 00. Health & Sistema
- `GET 01. API Informazioa eta Endpoint Zerrenda`: `{{baseUrl}}/`
- `GET 02. Health Check (Datu-basearen konexio egoera)`: `{{baseUrl}}/health`
- `GET 03. Aplikazio Monitore Egoera Laburpena`: `{{baseUrl}}/aplikazioak-linean`
- `GET 04. API Logak`: `{{baseUrl}}/api-logak?limit=50`
- `GET 05. API Log Fitxategiak Zerrendatu`: `{{baseUrl}}/api-logak/fitxategiak`
- `GET 06. API Log Fitxategia Irakurri`: `{{baseUrl}}/api-logak/fitxategia?data=2026-12-18`
- `GET 07. Zerbitzuaren Egoera Orokorra (Service Status)`: `{{baseUrl}}/system/service-status`

### 01. Mahaiak
- `GET 01. Mahai Guztiak Lortu`: `{{baseUrl}}/mahaiak`
- `GET 02. Mahai Guztiak (Ezabatuak barne)`: `{{baseUrl}}/mahaiak?barneEzabatuak=true`
- `GET 03. Mahai Bakarra ID bidez`: `{{baseUrl}}/mahaiak/1`
- `GET 04. Mahai Libreak / Disponibleak`: `{{baseUrl}}/mahaiak/disponibleak`
- `POST 05. Mahai Berria Sortu`: `{{baseUrl}}/mahaiak`
- `PUT 06. Mahaia Eguneratu`: `{{baseUrl}}/mahaiak/1`
- `PUT 07. Mahaiaren Egoera Eguneratu`: `{{baseUrl}}/mahaiak/1/egoera`
- `DELETE 08. Mahaia Ezabatu (Soft Delete)`: `{{baseUrl}}/mahaiak/15?hard=false`
- `DELETE 09. Mahaia Behin Betiko Ezabatu (Hard Delete)`: `{{baseUrl}}/mahaiak/15?hard=true`
- `PUT 10. Mahaia Berreskuratu (Restore)`: `{{baseUrl}}/mahaiak/15/restore`

### 02. Lehengaiak & Stocka
- `GET 01. Lehengaia Guztiak Lortu`: `{{baseUrl}}/lehengaiak`
- `GET 02. Lehengaia Guztiak (Ezabatuak barne)`: `{{baseUrl}}/lehengaiak?barneEzabatuak=true`
- `GET 03. Lehengaia Bakarra ID bidez`: `{{baseUrl}}/lehengaiak/1`
- `GET 04. Stock Gutxieneko Alertak`: `{{baseUrl}}/lehengaiak/alertak`
- `POST 05. Lehengaia Berria Sortu`: `{{baseUrl}}/lehengaiak`
- `PUT 06. Lehengaia Eguneratu`: `{{baseUrl}}/lehengaiak/1`
- `POST 07. Albarana Sarrera (Stock Handitu)`: `{{baseUrl}}/lehengaiak/sarrera`
- `DELETE 08. Lehengaia Ezabatu (Soft Delete)`: `{{baseUrl}}/lehengaiak/1?hard=false`
- `DELETE 09. Lehengaia Behin Betiko Ezabatu (Hard Delete)`: `{{baseUrl}}/lehengaiak/1?hard=true`
- `PUT 10. Lehengaia Berreskuratu (Restore)`: `{{baseUrl}}/lehengaiak/1/restore`

### 03. Platerak & Menua
- `GET 01. Plater Guztiak Lortu`: `{{baseUrl}}/platerak`
- `GET 02. Platerak Kategoriaren Arabera`: `{{baseUrl}}/platerak?kategoria=Bigarrena`
- `GET 03. Plater Guztiak (Ezabatuak barne)`: `{{baseUrl}}/platerak?barneEzabatuak=true`
- `GET 04. Plater Bakarra ID bidez`: `{{baseUrl}}/platerak/1`
- `GET 05. Plateren Erabilgarritasuna (Stockaren arabera)`: `{{baseUrl}}/platerak/erabilgarritasuna`
- `GET 06. Plateraren Eskandalloa (Osagaiak)`: `{{baseUrl}}/platerak/1/eskandalloa`
- `POST 07. Plater Berria Sortu (Eskandallo barne)`: `{{baseUrl}}/platerak`
- `PUT 08. Platera Eguneratu (Eskandallo barne)`: `{{baseUrl}}/platerak/1`
- `DELETE 09. Platera Ezabatu (Soft Delete)`: `{{baseUrl}}/platerak/1?hard=false`
- `DELETE 10. Platera Behin Betiko Ezabatu (Hard Delete)`: `{{baseUrl}}/platerak/1?hard=true`
- `PUT 11. Platera Berreskuratu (Restore)`: `{{baseUrl}}/platerak/1/restore`
- `POST 12. Plateraren Irudia Igo (Multipart)`: `{{baseUrl}}/platerak/1/irudia` (`form-data`: `fitxategia`)
- `DELETE 13. Plateraren Irudia Ezabatu`: `{{baseUrl}}/platerak/1/irudia`
- `GET 14. Plateraren Irudi Publikoa Ikusi (Media)`: `{{serverUrl}}/media/public/platerak/platera_1.jpg`

### 04. Eskaerak & Komandak (KDS)
- `GET 01. Eskaera Guztiak Lortu`: `{{baseUrl}}/eskaerak`
- `GET 02. Eskaerak Egoeraren Arabera Iragazi`: `{{baseUrl}}/eskaerak?egoera=Irekia`
- `GET 03. Eskaera Bakarra Lerroekin ID bidez`: `{{baseUrl}}/eskaerak/1`
- `POST 04. Eskaera Berria Sortu (Mahaia Ireki)`: `{{baseUrl}}/eskaerak`
- `POST 05. Komanda Osoa Sortu (Batch Transakzio Atomikoa)`: `{{baseUrl}}/eskaerak/komanda-osoa`
- `POST 06. Eskaerari Plater Lerroa Gehitu`: `{{baseUrl}}/eskaerak/1/lerroak`
- `POST 07. Komanda Sukaldera Bidali (KDS)`: `{{baseUrl}}/eskaerak/1/sukaldera`
- `PUT 08. Eskaera Orokorraren Egoera Eguneratu`: `{{baseUrl}}/eskaerak/1/egoera`
- `PUT 09. Plater Lerro Zehatzaren Egoera Aldatu (KDS Ekintza)`: `{{baseUrl}}/eskaerak/lerroak/1/egoera`
- `DELETE 10. Eskaera Lerroa Ezabatu`: `{{baseUrl}}/eskaerak/lerroak/1`
- `DELETE 11. Eskaera Ezeztatu / Ezabatu`: `{{baseUrl}}/eskaerak/1`

### 05. Erreserbak (Transakzionalak)
- `GET 01. Erreserba Guztiak Lortu`: `{{baseUrl}}/erreserbak`
- `GET 02. Erreserbak Data eta Txandaren Arabera`: `{{baseUrl}}/erreserbak?data=2026-11-20&txanda=Bazkaria_1`
- `GET 03. Erreserba Guztiak (Ezabatuak barne)`: `{{baseUrl}}/erreserbak?barneEzabatuak=true`
- `GET 04. Erreserba Bakarra ID bidez`: `{{baseUrl}}/erreserbak/1`
- `POST 05. Erreserba Berria Sortu (Transakzio Babestua)`: `{{baseUrl}}/erreserbak`
- `DELETE 06. Erreserba Ezeztatu / Ezabatu (Soft Delete)`: `{{baseUrl}}/erreserbak/1?hard=false`
- `DELETE 07. Erreserba Behin Betiko Ezabatu (Hard Delete)`: `{{baseUrl}}/erreserbak/1?hard=true`
- `PUT 08. Erreserba Berreskuratu (Restore)`: `{{baseUrl}}/erreserbak/1/restore`

### 06. Langileak & Saio-hasiera
- `GET 01. Langile Guztiak Lortu`: `{{baseUrl}}/langileak`
- `GET 02. Langile Guztiak (Ezabatuak barne)`: `{{baseUrl}}/langileak?barneEzabatuak=true`
- `GET 03. Langile Bakarra ID bidez`: `{{baseUrl}}/langileak/1`
- `POST 04. Langile Login / PIN Egiaztapena`: `{{baseUrl}}/langileak/login` *(automatikoki gordetzen du `{{jwtToken}}`)*
- `GET 05. Nire Profila (JWT Autentifikatua)`: `{{baseUrl}}/langileak/nire-profila` *(Bearer JWT)*
- `POST 06. Langile Berria Sortu`: `{{baseUrl}}/langileak`
- `PUT 07. Langilea Eguneratu`: `{{baseUrl}}/langileak/1`
- `DELETE 08. Langilea Desgaitu`: `{{baseUrl}}/langileak/1`
- `POST 09. PINak BCrypt Hash-era Migratu`: `{{baseUrl}}/langileak/migratu-hashak`

### 07. Bezeroak
- `GET 01. Bezero Guztiak Lortu`: `{{baseUrl}}/bezeroak`
- `GET 02. Bezero Guztiak (Ezabatuak barne)`: `{{baseUrl}}/bezeroak?barneEzabatuak=true`
- `GET 03. Bezero Bakarra ID bidez`: `{{baseUrl}}/bezeroak/1`
- `POST 04. Bezero Berria Sortu`: `{{baseUrl}}/bezeroak`
- `PUT 05. Bezeroaren Datuak Eguneratu`: `{{baseUrl}}/bezeroak/1`
- `DELETE 06. Bezeroa Ezabatu (Soft Delete)`: `{{baseUrl}}/bezeroak/1`

### 08. Iritziak
- `GET 01. Iritzi Guztiak Lortu`: `{{baseUrl}}/iritziak`
- `GET 02. Iritzi Estatistikak (Bataz bestekoa eta izarrak)`: `{{baseUrl}}/iritziak/estatistikak`
- `POST 03. Iritzi Berria Utzi`: `{{baseUrl}}/iritziak`
- `DELETE 04. Iritzia Ezabatu`: `{{baseUrl}}/iritziak/1`

### 09. Ordainketak & Tiketak
- `POST 01. Ordainketa Burutu (Txartela / Eskudirua / Bizum)`: `{{baseUrl}}/fakturak/kobratu`
- `POST 02. Ordainketa Zatikatu (Hainbat Metodo + Faktura)`: `{{baseUrl}}/fakturak/kobratu-zatikatu`
- `GET 03. Eskaeraren Ordainketa Xehetasunak Lortu`: `{{baseUrl}}/fakturak/eskaera/1`
- `GET 04. Tiket Testua Inprimatzeko Lortu (ESC/POS)`: `{{baseUrl}}/fakturak/1/inprimatu`

### 10. Hornitzaileak
- `GET 01. Hornitzaile Guztiak Lortu`: `{{baseUrl}}/hornitzaileak`
- `GET 02. Hornitzaile Bakarra ID bidez`: `{{baseUrl}}/hornitzaileak/1`
- `GET 03. Hornitzaile baten Lehengaiak`: `{{baseUrl}}/hornitzaileak/1/lehengaiak`
- `POST 04. Hornitzaile Berria Sortu`: `{{baseUrl}}/hornitzaileak`

### 11. Fakturak & Finantzak
- `GET 01. Faktura Guztiak Lortu`: `{{baseUrl}}/fakturak`
- `GET 02. Fakturak Mota eta Egoeraren Arabera Iragazi`: `{{baseUrl}}/fakturak?mota=Salmenta&egoera=Ordaindua`
- `GET 03. Finantza Laburpena (Diru-sarrerak, Gastuak, BEZa)`: `{{baseUrl}}/fakturak/laburpena`
- `GET 04. Faktura Bakarra ID bidez`: `{{baseUrl}}/fakturak/1`
- `POST 05. Faktura Berria Sortu`: `{{baseUrl}}/fakturak`
- `PUT 06. Fakturaren Egoera Eguneratu`: `{{baseUrl}}/fakturak/1/egoera`
- `DELETE 07. Faktura Ezabatu`: `{{baseUrl}}/fakturak/1?hard=false`

### 12. Txostenak & Analitika
- `GET 01. Txosten Laburpena (Analitika Agregatua)`: `{{baseUrl}}/txostenak/laburpena?top=5`
- `GET 02. Platerak Bilatu eta Paginatu`: `{{baseUrl}}/txostenak/platerak-bilatu?search=&kategoria=&sortBy=izena&sortDir=asc&page=1&pageSize=10`
- `GET 03. Auditoria Segurua (JWT: Admin/AdminIT/Kudeatzailea)`: `{{baseUrl}}/txostenak/auditoria-segurua` *(Bearer JWT)*

### 13. Barne Txata
- `GET 01. Langilearen Txat Egoera`: `{{baseUrl}}/txata/egoera/1`
- `GET 02. Txat Mezuak Lortu`: `{{baseUrl}}/txata/mezuak?gela=OROKORRA&limit=60`
- `POST 03. Txat Mezua Bidali`: `{{baseUrl}}/txata/mezuak`

---

## 4. Oinarrizko Datuak eta PINak

- Langileen PIN lehenetsiak: `1234`
- Erabiltzaile laginak:
  - `maite_zerb` (Zerbitzaria)
  - `mikel_zerb` (Zerbitzaria)
  - `unai_zerb` (Zerbitzaria)
  - `gorka_barra` (Barrakoa)
  - `anderu` (AdminIT)
