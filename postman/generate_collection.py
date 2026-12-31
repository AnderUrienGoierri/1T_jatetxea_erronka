import json
from pathlib import Path

collection = {
    "info": {
        "_postman_id": "c8a2e783-f368-45e1-88c9-1a7f0e9d1234",
        "name": "1T Jatetxea REST API",
        "description": "1T Jatetxea erronkako ASP.NET Core Web API zentralaren Postman bilduma osoa. Taula eta eragiketa guztien kontsulta eta probak biltzen ditu: Sistema, Mahaiak, Lehengaiak, Platerak, Eskaerak (KDS), Erreserbak, Langileak (JWT), Bezeroak, Iritziak, Ordainketak, Hornitzaileak, Fakturak, Txostenak eta Barne Txata.",
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"
    },
    "auth": {
        "type": "bearer",
        "bearer": [
            {"key": "token", "value": "{{jwtToken}}", "type": "string"}
        ]
    },
    "item": []
}

def make_req(name, method, url_path, query=None, body_json=None, desc="", auth_bearer=False, no_auth=False, test_script=None, base_var="{{baseUrl}}", formdata=None):
    headers = [
        {"key": "X-App-Id", "value": "postman", "type": "text"}
    ]
    if formdata is None:
        headers.insert(0, {"key": "Content-Type", "value": "application/json", "type": "text"})
    raw_url = base_var + (("/" + url_path) if url_path else "")
    path_segments = [p for p in url_path.split("/") if p]
    
    url_obj = {
        "raw": raw_url,
        "host": [base_var],
        "path": path_segments
    }
    
    if query:
        url_obj["query"] = query
        query_str = "&".join([f"{q['key']}={q['value']}" for q in query])
        url_obj["raw"] += "?" + query_str
        
    req_obj = {
        "method": method,
        "header": headers,
        "url": url_obj,
        "description": desc
    }

    if no_auth:
        req_obj["auth"] = {"type": "noauth"}
    elif auth_bearer:
        req_obj["auth"] = {
            "type": "bearer",
            "bearer": [
                {"key": "token", "value": "{{jwtToken}}", "type": "string"}
            ]
        }

    req = {
        "name": name,
        "request": req_obj,
        "response": []
    }

    if test_script:
        req["event"] = [
            {
                "listen": "test",
                "script": {
                    "type": "text/javascript",
                    "exec": test_script
                }
            }
        ]
    
    if formdata is not None:
        req["request"]["body"] = {
            "mode": "formdata",
            "formdata": formdata
        }
    elif body_json is not None:
        req["request"]["body"] = {
            "mode": "raw",
            "raw": json.dumps(body_json, indent=2, ensure_ascii=False),
            "options": {
                "raw": {
                    "language": "json"
                }
            }
        }
    return req

# 00. Health & Sistema
f00 = {
    "name": "00. Health & Sistema",
    "item": [
        make_req("GET 01. API Informazioa eta Endpoint Zerrenda", "GET", "", desc="APIaren oinarrizko erroa. Informazio orokorra eta erabilgarri dauden bideak itzultzen ditu."),
        make_req("GET 02. Health Check (Datu-basearen konexio egoera)", "GET", "health", desc="APIaren eta MySQL datu-basearen osasun egoera (UP / DOWN) eta latentezia egiaztatzen du."),
        make_req("GET 03. Aplikazio Monitore Egoera Laburpena", "GET", "aplikazioak-linean", desc="Konektatuta dauden bezero eta aplikazioen egoera laburpena (Android, Web, KDS, etab.)."),
        make_req("GET 04. API Logak", "GET", "api-logak", query=[{"key": "limit", "value": "50"}], desc="APIra egindako azken eskaeren erregistroa (monitore logak)."),
        make_req("GET 05. API Log Fitxategiak Zerrendatu", "GET", "api-logak/fitxategiak", desc="Diskoan gordetako eguneroko API log fitxategien zerrenda."),
        make_req("GET 06. API Log Fitxategia Irakurri", "GET", "api-logak/fitxategia", query=[{"key": "data", "value": "2026-12-18"}], desc="Data zehatz bateko log fitxategiaren edukia testu lauan itzultzen du."),
        make_req("GET 07. Zerbitzuaren Egoera Orokorra (Service Status)", "GET", "system/service-status", desc="APIaren eta datu-basearen zerbitzu-egoera xehatua.")
    ]
}

# 01. Mahaiak
f01 = {
    "name": "01. Mahaiak",
    "item": [
        make_req("GET 01. Mahai Guztiak Lortu", "GET", "mahaiak", desc="Jatetxeko mahai aktibo guztien zerrenda."),
        make_req("GET 02. Mahai Guztiak (Ezabatuak barne)", "GET", "mahaiak", query=[{"key": "barneEzabatuak", "value": "true", "description": "Logikoki ezabatutako mahaiak ere itzuli"}], desc="Mahai guztiak lortu, logikoki ezabatutakoak barne."),
        make_req("GET 03. Mahai Bakarra ID bidez", "GET", "mahaiak/1", desc="ID zehatza duen mahaiaren datuak lortu."),
        make_req("GET 04. Mahai Libreak / Disponibleak", "GET", "mahaiak/disponibleak", query=[
            {"key": "data", "value": "2026-11-20"},
            {"key": "txanda", "value": "Bazkaria_1"},
            {"key": "pertsonaKopurua", "value": "2"}
        ], desc="Data eta txanda jakin batean Libre egoeran dauden mahaiak itzultzen ditu."),
        make_req("POST 05. Mahai Berria Sortu", "POST", "mahaiak", body_json={
            "zenbakia": 15,
            "edukiera": 4,
            "kokapena": "Terraza"
        }, desc="Mahai berria gehitu datu-basean."),
        make_req("PUT 06. Mahaia Eguneratu", "PUT", "mahaiak/1", body_json={
            "zenbakia": 1,
            "edukiera": 4,
            "kokapena": "Jantoki Nagusia"
        }, desc="Mahai baten zenbakia, edukiera eta kokapena eguneratu."),
        make_req("PUT 07. Mahaiaren Egoera Eguneratu", "PUT", "mahaiak/1/egoera", body_json={
            "egoera": "Okupatuta"
        }, desc="Mahaiaren egoera aldatu (Libre, Okupatuta, Erreserbatuta, Garbitzen)."),
        make_req("DELETE 08. Mahaia Ezabatu (Soft Delete)", "DELETE", "mahaiak/12", query=[{"key": "hard", "value": "false", "description": "false = Soft Delete (ezabatua=1)"}], desc="Mahaia logikoki ezabatu (ezabatua=1 marka jarriz)."),
        make_req("DELETE 09. Mahaia Behin Betiko Ezabatu (Hard Delete)", "DELETE", "mahaiak/12", query=[{"key": "hard", "value": "true", "description": "true = Datu-basetik guztiz ezabatu"}], desc="Mahaia datu-basetik behin betiko ezabatu."),
        make_req("PUT 10. Mahaia Berreskuratu (Restore)", "PUT", "mahaiak/12/restore", desc="Logikoki ezabatutako mahaia berreskuratu (ezabatua=0).")
    ]
}

# 02. Lehengaiak & Stocka
f02 = {
    "name": "02. Lehengaiak & Stocka",
    "item": [
        make_req("GET 01. Lehengaia Guztiak Lortu", "GET", "lehengaiak", desc="Biltegian dauden lehengai aktibo guztiak lortu."),
        make_req("GET 02. Lehengaia Guztiak (Ezabatuak barne)", "GET", "lehengaiak", query=[{"key": "barneEzabatuak", "value": "true"}], desc="Lehengai guztiak, ezabatuak barne."),
        make_req("GET 03. Lehengaia Bakarra ID bidez", "GET", "lehengaiak/1", desc="ID zehatza duen lehengaiaren datuak eta uneko stocka."),
        make_req("GET 04. Stock Gutxieneko Alertak", "GET", "lehengaiak/alertak", desc="Gutxieneko mailatik behera dauden lehengaiak eta proposatutako erosketa kopurua."),
        make_req("POST 05. Lehengaia Berria Sortu", "POST", "lehengaiak", body_json={
            "izena": "Oliba Olio Birjina Estra",
            "unitatea": "l",
            "unekoStocka": 25.0,
            "gutxienekoStocka": 10.0,
            "kostuUnitarioa": 8.50,
            "hornitzailea": "Goierri Olioak Koop."
        }, desc="Lehengai berri bat erregistratu biltegian."),
        make_req("PUT 06. Lehengaia Eguneratu", "PUT", "lehengaiak/1", body_json={
            "izena": "Euskal Okela Txuleta",
            "unitatea": "kg",
            "gutxienekoStocka": 5.0,
            "kostuUnitarioa": 22.50,
            "hornitzaileaId": 1,
            "hornitzailea": "Goierri Okela S.L."
        }, desc="Lehengai baten izena, unitatea, gutxieneko stocka eta kostu unitarioa eguneratu."),
        make_req("POST 07. Albarana Sarrera (Stock Handitu)", "POST", "lehengaiak/sarrera", body_json={
            "lehengaiaId": 1,
            "kantitatea": 10.0,
            "hornitzaileaId": 1,
            "hornitzailea": "Goierri Okela S.L.",
            "oharrak": "Faktura: 2026-F042"
        }, desc="Hornitzailearen sarrera/albarana jaso eta lehengaiaren stocka gehitzen du."),
        make_req("DELETE 08. Lehengaia Ezabatu (Soft Delete)", "DELETE", "lehengaiak/1", query=[{"key": "hard", "value": "false"}], desc="Lehengaia logikoki ezabatu."),
        make_req("DELETE 09. Lehengaia Behin Betiko Ezabatu (Hard Delete)", "DELETE", "lehengaiak/1", query=[{"key": "hard", "value": "true"}], desc="Lehengaia behin betiko ezabatu."),
        make_req("PUT 10. Lehengaia Berreskuratu (Restore)", "PUT", "lehengaiak/1/restore", desc="Logikoki ezabatutako lehengaia berreskuratu.")
    ]
}

# 03. Platerak & Menua
f03 = {
    "name": "03. Platerak & Menua",
    "item": [
        make_req("GET 01. Plater Guztiak Lortu", "GET", "platerak", desc="Menuko plater aktibo guztiak lortu."),
        make_req("GET 02. Platerak Kategoriaren Arabera", "GET", "platerak", query=[{"key": "kategoria", "value": "Bigarrena"}], desc="Kategoria zehatz bateko platerak iragazi (Sarrerakoa, Lehena, Bigarrena, Postrea, Edaria)."),
        make_req("GET 03. Plater Guztiak (Ezabatuak barne)", "GET", "platerak", query=[{"key": "barneEzabatuak", "value": "true"}], desc="Plater guztiak, ezabatuak barne."),
        make_req("GET 04. Plater Bakarra ID bidez", "GET", "platerak/1", desc="ID zehatza duen plateraren xehetasunak."),
        make_req("GET 05. Plateren Erabilgarritasuna (Stockaren arabera)", "GET", "platerak/erabilgarritasuna", desc="Biltegiko uneko stockarekin plater bakoitzetik zenbat anoa prestatu daitezkeen kalkulatzen du."),
        make_req("GET 06. Plateraren Eskandalloa (Osagaiak)", "GET", "platerak/1/eskandalloa", desc="Plateraren osagaien zerrenda eta proportzioak (eskandallo teknikoa)."),
        make_req("POST 07. Plater Berria Sortu (Eskandallo barne)", "POST", "platerak", body_json={
            "izena": "Txuleta Eusko Label",
            "deskribapena": "Kiloko txuleta txingarretan erreta patata frijituekin",
            "kategoria": "Bigarrena",
            "prezioa": 38.50,
            "alergenoak": None,
            "osagaiak": [
                {"lehengaiaId": 1, "kantitatea": 1.0, "unitatea": "kg"},
                {"lehengaiaId": 2, "kantitatea": 0.25, "unitatea": "kg"}
            ]
        }, desc="Plater berria sortu bere osagaiekin batera."),
        make_req("PUT 08. Platera Eguneratu (Eskandallo barne)", "PUT", "platerak/1", body_json={
            "izena": "Txuleta Eusko Label",
            "deskribapena": "Kiloko txuleta txingarretan erreta patata frijituekin eta piperrekin",
            "kategoria": "Bigarrena",
            "prezioa": 39.50,
            "alergenoak": None,
            "osagaiak": [
                {"lehengaiaId": 1, "kantitatea": 1.0, "unitatea": "kg"},
                {"lehengaiaId": 2, "kantitatea": 0.25, "unitatea": "kg"}
            ]
        }, desc="Plater baten datuak eta osagaiak (eskandalloa) eguneratu."),
        make_req("DELETE 09. Platera Ezabatu (Soft Delete)", "DELETE", "platerak/1", query=[{"key": "hard", "value": "false"}], desc="Platera logikoki ezabatu menutik."),
        make_req("DELETE 10. Platera Behin Betiko Ezabatu (Hard Delete)", "DELETE", "platerak/1", query=[{"key": "hard", "value": "true"}], desc="Platera behin betiko ezabatu."),
        make_req("PUT 11. Platera Berreskuratu (Restore)", "PUT", "platerak/1/restore", desc="Logikoki ezabatutako platera berreskuratu."),
        make_req("POST 12. Plateraren Irudia Igo (Multipart)", "POST", "platerak/1/irudia", formdata=[
            {"key": "fitxategia", "type": "file", "src": "", "description": "Irudi-fitxategia (.jpg, .jpeg, .png, .webp, gehienez 5 MB)"}
        ], desc="Plater edo edari baten irudi publikoa igotzen du media/public/platerak karpetara."),
        make_req("DELETE 13. Plateraren Irudia Ezabatu", "DELETE", "platerak/1/irudia", desc="Plater edo edari baten irudi pertsonalizatua ezabatzen du."),
        make_req("GET 14. Plateraren Irudi Publikoa Ikusi (Media)", "GET", "media/public/platerak/platera_1.jpg", base_var="{{serverUrl}}", desc="APIak /media/public bidez zerbitzatzen duen plateraren irudi publikoa eskuratu.")
    ]
}

# 04. Eskaerak & Komandak (KDS)
f04 = {
    "name": "04. Eskaerak & Komandak (KDS)",
    "item": [
        make_req("GET 01. Eskaera Guztiak Lortu", "GET", "eskaerak", desc="Eskaera guztien zerrenda."),
        make_req("GET 02. Eskaerak Egoeraren Arabera Iragazi", "GET", "eskaerak", query=[{"key": "egoera", "value": "Irekia"}], desc="Egoera zehatz batean dauden eskaerak (Irekia, Sukaldean, Zerbitzatua, Kobratua, Ezeztatua)."),
        make_req("GET 03. Eskaera Bakarra Lerroekin ID bidez", "GET", "eskaerak/1", desc="Eskaera baten xehetasun osoa bere plater lerroekin batera."),
        make_req("POST 04. Eskaera Berria Sortu (Mahaia Ireki)", "POST", "eskaerak", body_json={
            "mahaiaId": 1,
            "langileaId": 1,
            "pertsonaKopurua": 2
        }, desc="Mahaian eskaera/kontu berria ireki."),
        make_req("POST 05. Komanda Osoa Sortu (Batch Transakzio Atomikoa)", "POST", "eskaerak/komanda-osoa", body_json={
            "mahaiaId": 1,
            "langileaId": 1,
            "pertsonaKopurua": 2,
            "bidaliSukaldera": True,
            "lerroak": [
                {"plateraId": 1, "kantitatea": 2, "oharrak": "Lehenengoak batera"},
                {"plateraId": 2, "kantitatea": 2, "oharrak": "Haragia gutxi eginda"}
            ]
        }, desc="Mahaian komanda ireki eta hainbat plater lerro transakzio atomiko bakarrean sortu."),
        make_req("POST 06. Eskaerari Plater Lerroa Gehitu", "POST", "eskaerak/1/lerroak", body_json={
            "plateraId": 2,
            "kantitatea": 2,
            "oharrak": "Haragia gutxi eginda, mesedez"
        }, desc="Irekita dagoen eskaera bati plater bat edo gehiago gehitu."),
        make_req("POST 07. Komanda Sukaldera Bidali (KDS)", "POST", "eskaerak/1/sukaldera", desc="Eskaerako plater berriak sukaldera bidali (KDS pantailan agertzeko) eta stocka deskontatu."),
        make_req("PUT 08. Eskaera Orokorraren Egoera Eguneratu", "PUT", "eskaerak/1/egoera", body_json={
            "egoera": "Zerbitzatua"
        }, desc="Eskaera osoaren egoera aldatu (Irekia, Sukaldean, Zerbitzatua, Kobratua, Ezeztatua)."),
        make_req("PUT 09. Plater Lerro Zehatzaren Egoera Aldatu (KDS Ekintza)", "PUT", "eskaerak/lerroak/1/egoera", body_json={
            "egoera": "Prestatua"
        }, desc="Sukaldariak lerro bakoitzaren egoera aldatzen du (Eskatua -> Sukaldean -> Prestatua -> Zerbitzatua)."),
        make_req("DELETE 10. Eskaera Lerroa Ezabatu", "DELETE", "eskaerak/lerroak/1", desc="Eskaera bateko plater lerro zehatz bat ezabatu."),
        make_req("DELETE 11. Eskaera Ezeztatu / Ezabatu", "DELETE", "eskaerak/1", desc="Eskaera ezeztatu eta mahaia libre utzi.")
    ]
}

# 05. Erreserbak (Transakzionalak)
f05 = {
    "name": "05. Erreserbak (Transakzionalak)",
    "item": [
        make_req("GET 01. Erreserba Guztiak Lortu", "GET", "erreserbak", desc="Erreserba aktibo guztien zerrenda."),
        make_req("GET 02. Erreserbak Data eta Txandaren Arabera", "GET", "erreserbak", query=[
            {"key": "data", "value": "2026-11-20"},
            {"key": "txanda", "value": "Bazkaria_1"}
        ], desc="Egun eta txanda jakin bateko erreserbak iragazi."),
        make_req("GET 03. Erreserba Guztiak (Ezabatuak barne)", "GET", "erreserbak", query=[{"key": "barneEzabatuak", "value": "true"}], desc="Erreserba guztiak ezabatutakoak barne."),
        make_req("GET 04. Erreserba Bakarra ID bidez", "GET", "erreserbak/1", desc="Erreserba jakin baten xehetasunak."),
        make_req("POST 05. Erreserba Berria Sortu (Transakzio Babestua)", "POST", "erreserbak", body_json={
            "mahaiaId": 2,
            "data": "2026-11-20",
            "txanda": "Afaria_1",
            "pertsonaKopurua": 4,
            "oharrak": "Leihatila ondoan, mesedez",
            "bezeroIzena": "Miren",
            "bezeroAbizena": "Goikoetxea",
            "bezeroEmaila": "miren.goiko@example.eus",
            "bezeroTelefonoa": "600123456",
            "itxaron": 0
        }, desc="Erreserba berria sortu. Overbooking eta talken aurkako transakzio isolatua erabiltzen du."),
        make_req("DELETE 06. Erreserba Ezeztatu / Ezabatu (Soft Delete)", "DELETE", "erreserbak/1", query=[{"key": "hard", "value": "false"}], desc="Erreserba ezeztatu eta soft delete gisa markatu."),
        make_req("DELETE 07. Erreserba Behin Betiko Ezabatu (Hard Delete)", "DELETE", "erreserbak/1", query=[{"key": "hard", "value": "true"}], desc="Erreserba behin betiko ezabatu."),
        make_req("PUT 08. Erreserba Berreskuratu (Restore)", "PUT", "erreserbak/1/restore", desc="Ezeztatutako erreserba berreskuratu.")
    ]
}

# 06. Langileak & Saio-hasiera
f06 = {
    "name": "06. Langileak & Saio-hasiera",
    "item": [
        make_req("GET 01. Langile Guztiak Lortu", "GET", "langileak", desc="Langile aktibo guztien zerrenda (pasahitzik gabe)."),
        make_req("GET 02. Langile Guztiak (Ezabatuak barne)", "GET", "langileak", query=[{"key": "barneEzabatuak", "value": "true"}], desc="Langile guztiak, baja emandakoak barne."),
        make_req("GET 03. Langile Bakarra ID bidez", "GET", "langileak/1", desc="ID zehatza duen langilearen profil datuak."),
        make_req("POST 04. Langile Login / PIN Egiaztapena", "POST", "langileak/login", body_json={
            "erabiltzailea": "anderu",
            "pasahitza": "1234"
        }, desc="Komandera mugikorreko edo kudeaketako saio-hasiera PIN edo pasahitz bidez. JWT tokena automatikoki gordetzen du {{jwtToken}} aldagaian.", no_auth=True, test_script=[
            "const res = pm.response.json();",
            "const token = (res && res.data && res.data.token) || (res && res.token);",
            "if (token) {",
            "    pm.environment.set('jwtToken', token);",
            "    console.log('JWT tokena gordeta {{jwtToken}} aldagaian.');",
            "}"
        ]),
        make_req("GET 05. Nire Profila (JWT Autentifikatua)", "GET", "langileak/nire-profila", desc="Autentifikatutako langilearen JWT tokenetik profila berreskuratu.", auth_bearer=True),
        make_req("POST 06. Langile Berria Sortu", "POST", "langileak", body_json={
            "erabiltzailea": "ane_zerb_postman",
            "pasahitza": "1234",
            "izena": "Ane",
            "abizena": "Mendizabal",
            "nanDni": "99887766Z",
            "emaila": "ane.postman@jatetxea.eus",
            "rola": "Zerbitzaria",
            "txataAktibo": True
        }, desc="Langile berri bat erregistratu sisteman."),
        make_req("PUT 07. Langilea Eguneratu", "PUT", "langileak/1", body_json={
            "erabiltzailea": "anderu",
            "izena": "Ander",
            "abizena": "Urien Telleria",
            "nanDni": "72548901A",
            "emaila": "ander.urien@goierrieskola.eus",
            "rola": "AdminIT",
            "pasahitza": None,
            "txataAktibo": True,
            "aktibo": True
        }, desc="Langile baten datuak, rola edo PINa eguneratu."),
        make_req("PUT 08. Langilearen Txat Baimena Eguneratu", "PUT", "langileak/1/txata", body_json={
            "txataAktibo": True
        }, desc="Langile baten barne-txat baimena aktibatu edo desaktibatu."),
        make_req("PUT 09. Langilearen Aktibo Egoera Eguneratu", "PUT", "langileak/1/aktibo", body_json={
            "aktibo": True
        }, desc="Langile baten aktibo egoera aldatu."),
        make_req("DELETE 10. Langilea Desgaitu", "DELETE", "langileak/1", desc="Langile bat desgaitu (aktibo=false, ezabatua=true)."),
        make_req("POST 11. PINak BCrypt Hash-era Migratu", "POST", "langileak/migratu-hashak", desc="Testu lauko pasahitz/PIN zaharrak BCrypt hash seguruetara migratu.")
    ]
}

# 07. Bezeroak
f07 = {
    "name": "07. Bezeroak",
    "item": [
        make_req("GET 01. Bezero Guztiak Lortu", "GET", "bezeroak", desc="Erregistratutako bezero guztien zerrenda."),
        make_req("GET 02. Bezero Guztiak (Ezabatuak barne)", "GET", "bezeroak", query=[{"key": "barneEzabatuak", "value": "true"}], desc="Bezero guztiak, ezabatuak barne."),
        make_req("GET 03. Bezero Bakarra ID bidez", "GET", "bezeroak/1", desc="ID zehatza duen bezeroaren fitxa osoa."),
        make_req("POST 04. Bezero Berria Sortu", "POST", "bezeroak", body_json={
            "izena": "Jon",
            "abizena": "Agirre",
            "telefonoa": "654987321",
            "emaila": "jon.agirre@example.eus"
        }, desc="Bezero berria gehitu datu-basean."),
        make_req("PUT 05. Bezeroaren Datuak Eguneratu", "PUT", "bezeroak/1", body_json={
            "izena": "Jon",
            "abizena": "Agirre Zabala",
            "telefonoa": "654987321",
            "emaila": "jon.agirre.zabala@example.eus"
        }, desc="Bezero baten kontaktu-datuak eguneratu."),
        make_req("DELETE 06. Bezeroa Ezabatu (Soft Delete)", "DELETE", "bezeroak/1", desc="Bezeroa logikoki ezabatu (ezabatua=1).")
    ]
}

# 08. Iritziak
f08 = {
    "name": "08. Iritziak",
    "item": [
        make_req("GET 01. Iritzi Guztiak Lortu", "GET", "iritziak", desc="Jatetxeko bezeroen iritzi eta balorazio guztiak."),
        make_req("GET 02. Iritzi Estatistikak (Bataz bestekoa eta izarrak)", "GET", "iritziak/estatistikak", desc="Balorazio orokorraren estatistika kalkulatuak (bataz besteko puntuazioa, izar banaketa)."),
        make_req("POST 03. Iritzi Berria Utzi", "POST", "iritziak", body_json={
            "bezeroIzena": "Miren",
            "bezeroAbizena": "Goikoetxea",
            "bezeroEmaila": "miren.goiko@example.eus",
            "tiketZenbakia": "TK-20261118-0003",
            "balorazioa": 5,
            "testua": "Janari bikaina eta zerbitzu ezin hobea! Seguru itzuliko garela."
        }, desc="Bezeroak iritzi eta puntuazio berria utzi (0tik 5era)."),
        make_req("DELETE 04. Iritzia Ezabatu", "DELETE", "iritziak/1", desc="Iritzi bat ezabatu ID bidez.")
    ]
}

# 09. Ordainketak & Tiketak
f09 = {
    "name": "09. Ordainketak & Tiketak",
    "item": [
        make_req("POST 01. Ordainketa Burutu (Txartela / Eskudirua / Bizum)", "POST", "fakturak/kobratu", body_json={
            "eskaeraId": 1,
            "mota": "Txartela",
            "zenbatekoa": 45.50,
            "txartelZenbakia": "4532XXXXXXXX1234",
            "titularra": "Ander Urien",
            "iraungitzea": "12/28",
            "cvv": "123",
            "langileaId": 1
        }, desc="Eskaera kobratu eta ordainketa erregistratu (Txartela, Eskudirua, Bizum, etab.). Tiketa sortzen du."),
        make_req("POST 02. Ordainketa Zatikatu (Hainbat Metodo + Faktura)", "POST", "fakturak/kobratu-zatikatu", body_json={
            "eskaeraId": 1,
            "langileaId": 1,
            "sortuFaktura": True,
            "bezeroNif": "12345678Z",
            "bezeroIzena": "Ander Urien",
            "bezeroHelbidea": "Kale Nagusia 12, Beasain",
            "zatiak": [
                {"mota": "Eskudirua", "zenbatekoa": 20.00, "jasotakoa": 20.00},
                {"mota": "Txartela", "zenbatekoa": 25.50, "txartelZenbakia": "4532XXXXXXXX1234"}
            ]
        }, desc="Eskaera bakarra hainbat ordainketa-motatan zatitu eta salmenta-faktura automatikoki sortu transakzio bakarrean."),
        make_req("GET 03. Eskaeraren Ordainketa Xehetasunak Lortu", "GET", "fakturak/eskaera/1", desc="Eskaera jakin bati lotutako ordainketa eta tiketa lortu."),
        make_req("GET 04. Tiket Testua Inprimatzeko Lortu (ESC/POS)", "GET", "fakturak/1/inprimatu", desc="Tiket fisikoa inprimagailura bidaltzeko testu-formatuan lortu.")
    ]
}

# 10. Hornitzaileak
f10 = {
    "name": "10. Hornitzaileak",
    "item": [
        make_req("GET 01. Hornitzaile Guztiak Lortu", "GET", "hornitzaileak", desc="Jatetxeko hornitzaile aktibo guztien zerrenda."),
        make_req("GET 02. Hornitzaile Bakarra ID bidez", "GET", "hornitzaileak/1", desc="ID zehatza duen hornitzailearen datuak."),
        make_req("GET 03. Hornitzaile baten Lehengaiak", "GET", "hornitzaileak/1/lehengaiak", desc="Hornitzaile jakin batek hornitzen dituen lehengaien zerrenda."),
        make_req("POST 04. Hornitzaile Berria Sortu", "POST", "hornitzaileak", body_json={
            "izena": "Goierri Haragiak Berria S.L.",
            "cif": "B20999888",
            "produktuMota": "Haragiak",
            "bezEhunekoa": 10.00,
            "telefonoa": "943880011",
            "emaila": "eskaerak@goierriharagiak.eus",
            "helbidea": "Industrialdea 4, Ordizia"
        }, desc="Hornitzaile berri bat erregistratu datu-basean.")
    ]
}

# 11. Fakturak & Finantzak
f11 = {
    "name": "11. Fakturak & Finantzak",
    "item": [
        make_req("GET 01. Faktura Guztiak Lortu", "GET", "fakturak", desc="Salmenta eta erosketa faktura guztien zerrenda."),
        make_req("GET 02. Fakturak Mota eta Egoeraren Arabera Iragazi", "GET", "fakturak", query=[
            {"key": "mota", "value": "Salmenta"},
            {"key": "egoera", "value": "Ordaindua"}
        ], desc="Fakturak mota (Salmenta/Erosketa) eta egoeraren (Ordaindua/Zain/Ezeztatua) arabera iragazi."),
        make_req("GET 03. Finantza Laburpena (Diru-sarrerak, Gastuak, BEZa)", "GET", "fakturak/laburpena", desc="Salmentak, gastuak, mozkin garbia eta BEZ likidazioa kalkulatuta."),
        make_req("GET 04. Faktura Bakarra ID bidez", "GET", "fakturak/1", desc="ID zehatza duen fakturaren xehetasunak."),
        make_req("POST 05. Faktura Berria Sortu", "POST", "fakturak", body_json={
            "mota": "Erosketa",
            "azpimota": "Osoa",
            "kontzeptua": "Hornitzailearen asteko eskaera",
            "hornitzaileaId": 1,
            "hornitzailea": "Goierri Okela S.L.",
            "hornitzaileCif": "B20123456",
            "oinarriZergagarria": 200.00,
            "bezEhunekoa": 10.00,
            "ordainketaMetodoa": "Transferentzia",
            "egoera": "Ordaindua",
            "oharrak": "Asteko hornikuntza"
        }, desc="Salmenta edo erosketa faktura berria erregistratu."),
        make_req("PUT 06. Fakturaren Egoera Eguneratu", "PUT", "fakturak/1/egoera", body_json={
            "egoera": "Ordaindua"
        }, desc="Fakturaren egoera aldatu (Ordaindua, Zain, Ezeztatua)."),
        make_req("DELETE 07. Faktura Ezabatu", "DELETE", "fakturak/1", query=[{"key": "hard", "value": "false"}], desc="Faktura logikoki edo behin betiko ezabatu.")
    ]
}

# 12. Txostenak & Analitika
f12 = {
    "name": "12. Txostenak & Analitika",
    "item": [
        make_req("GET 01. Txosten Laburpena (Analitika Agregatua)", "GET", "txostenak/laburpena", query=[
            {"key": "top", "value": "5"}
        ], desc="Top platerak, ordainketa motak, langileen salmentak eta biltegiko balioa."),
        make_req("GET 02. Platerak Bilatu eta Paginatu", "GET", "txostenak/platerak-bilatu", query=[
            {"key": "search", "value": ""},
            {"key": "kategoria", "value": ""},
            {"key": "sortBy", "value": "izena"},
            {"key": "sortDir", "value": "asc"},
            {"key": "page", "value": "1"},
            {"key": "pageSize", "value": "10"}
        ], desc="Plateren bilaketa dinamikoa, iragazketa, ordenazioa eta SQL paginazioa."),
        make_req("GET 03. Auditoria Segurua (JWT: Admin/AdminIT/Kudeatzailea)", "GET", "txostenak/auditoria-segurua", desc="Rol bidez babestutako auditoria txostena (Admin, AdminIT edo Kudeatzailea JWT tokena behar du).", auth_bearer=True)
    ]
}

# 13. Barne Txata
f13 = {
    "name": "13. Barne Txata",
    "item": [
        make_req("GET 01. Langilearen Txat Egoera", "GET", "txata/egoera/1", desc="Langile batek barne txata aktibatuta daukan egiaztatu."),
        make_req("GET 02. Txat Mezuak Lortu", "GET", "txata/mezuak", query=[
            {"key": "gela", "value": "OROKORRA"},
            {"key": "limit", "value": "60"}
        ], desc="Gela bateko (OROKORRA, ADMIN_KUDEATZAILEAK, ZERBITZARIAK, SUKALDARIAK, BILTEGIKOAK) azken mezuak."),
        make_req("POST 03. Txat Mezua Bidali", "POST", "txata/mezuak", body_json={
            "langileaId": 1,
            "gela": "OROKORRA",
            "testua": "Kaixo taldea! Zerbitzua prest dago."
        }, desc="Barne txatean mezu berria gorde eta Socket.IO bidez zabaldu.")
    ]
}

collection["item"] = [f00, f01, f02, f03, f04, f05, f06, f07, f08, f09, f10, f11, f12, f13]

output_path = Path(__file__).resolve().parent / "1T_Jatetxea_REST_API.postman_collection.json"
with open(output_path, "w", encoding="utf-8") as f:
    json.dump(collection, f, indent=2, ensure_ascii=False)

print(f"Postman bilduma ongi sortu da: {output_path}")
