-- =====================================================================
-- 1T JATETXEA - HASIERAKO DATUAK (DML - SEED)
-- Exekuzio ordena: 01_egitura_schema.sql ondoren (02_hasierako_datuak.sql)
-- Barne: 9 hornitzaile, 65 lehengai, 64 plater/edari (14 kategoria), errezeta osoak,
--        11 mahai, 15 langile (BCrypt), bezeroak, 11 faktura eta 2 iritzi egiaztatu.
-- =====================================================================

SET NAMES utf8mb4;
USE jatetxea_db;

-- =====================================================================
-- 0. HORNITZAILEAK (9 HORNITZAILE — PRODUKTU ETA ZERBITZU MOTA BAKOITZEKO BAT)
-- =====================================================================
INSERT INTO hornitzaileak (id, izena, cif, produktu_mota, bez_ehunekoa, telefonoa, emaila, helbidea) VALUES
(1, 'Goierri Okela S.L.', 'B20123456', 'Haragia', 10.00, '943112201', 'eskaerak@goierriokela.eus', 'Kale Nagusia 14, Beasain'),
(2, 'Kantauri Arrainak S.A.', 'A20987654', 'Arraina eta Itsaskia', 10.00, '943112202', 'arraina@kantauriarrainak.eus', 'Portu Kalea 8, Getaria'),
(3, 'Ordiziako Barazki Koop.', 'F20345678', 'Barazkiak eta Fruituak', 10.00, '943112203', 'kooperatiba@ordiziakobarazkiak.eus', 'Plaza Nagusia 3, Ordizia'),
(4, 'Goierriko Esnekiak eta Gazta S.L.', 'B20456789', 'Esnekiak, Gazta eta Arrautzak', 10.00, '943112204', 'salmentak@goierriesnekiak.eus', 'Baserri Bidea 5, Idiazabal'),
(5, 'Euskal Okindegia eta Oinarrizkoak S.L.', 'B20567890', 'Okindegia, Olioa eta Oinarrizkoak', 10.00, '943112205', 'banaketa@euskalokindegia.eus', 'Industrialdea 12, Lazkao'),
(6, 'Euskal Upeltegiak & Edariak', 'B20778899', 'Ardoak, Sagardoa eta Likoreak', 21.00, '943112206', 'upeltegia@euskalupeltegiak.eus', 'Ardo Etorbidea 22, Tolosa'),
(7, 'Alzola eta Edari Banatzailea S.L.', 'B20889900', 'Urak, Garagardoak eta Freskagarriak', 21.00, '943112207', 'logistik@alzolaedariak.eus', 'Urola Kalea 18, Elgoibar'),
(8, 'Baque Kafeak eta Infusioak S.A.', 'A48112233', 'Kafea eta Infusioak', 10.00, '944112208', 'horniketa@baquekafeak.eus', 'Ibaizabal 9, Durango'),
(9, 'Iberdrola Energia', 'A48010615', 'Energia eta Hornidurak', 21.00, '900225235', 'enpresak@iberdrola.es', 'Plaza Euskadi 5, Bilbo'),
(10, 'Pastificio Toscano & Italia Artisauak S.L.', 'B20991122', 'Pasta Freskoak eta Gazta Italiarrak', 10.00, '943112210', 'ordini@pastificiotoscano.eus', 'Via Emilia 42 / Donostia Logistika');

-- =====================================================================
-- 1. LEHENGAIAK (65 OSAGAI: SUKALDEA + BARRAKO EDARIAK — 3NF hornitzailea_id FK)
-- =====================================================================
INSERT INTO lehengaiak (izena, unitatea, uneko_stocka, gutxieneko_stocka, kostu_unitarioa, hornitzailea_id) VALUES
-- Sukaldeko lehengaiak
('Euskal Okela Txuleta', 'kg', 12.000, 5.000, 22.00, 1),
('Idiazabal Gazta', 'kg', 4.500, 2.000, 18.00, 4),
('Tolosako Babarruna', 'kg', 15.000, 5.000, 9.00, 3),
('Bakailao Gazitua', 'kg', 8.000, 3.000, 16.50, 2),
('Oliba Olio Birjina', 'l', 25.000, 10.000, 8.50, 5),
('Tipula', 'kg', 20.000, 5.000, 1.20, 3),
('Krema eta Hojaldrea', 'kg', 2.000, 3.000, 6.00, 5),
('Intxaurrak', 'kg', 5.000, 1.500, 12.00, 3),
('Sagardo Membrilloa', 'kg', 4.000, 1.000, 8.00, 4),
('Urdaiazpiko Iberikoa', 'kg', 6.000, 2.000, 48.00, 1),
('Ogia eta Tomatea', 'kg', 10.000, 3.000, 2.50, 5),
('Txangurro Haragia', 'kg', 4.000, 1.500, 35.00, 2),
('Esnea', 'l', 40.000, 15.000, 1.10, 4),
('Irina', 'kg', 25.000, 10.000, 1.00, 5),
('Antxoak Kantaurikoak', 'kg', 5.000, 2.000, 28.00, 2),
('Piparrak eta Olibak', 'kg', 6.000, 2.000, 9.50, 3),
('Puerroak eta Barazkiak', 'kg', 20.000, 5.000, 1.80, 3),
('Patatak', 'kg', 50.000, 15.000, 0.90, 3),
('Arroza', 'kg', 30.000, 10.000, 1.50, 5),
('Boletus Onddoak', 'kg', 8.000, 2.500, 26.00, 3),
('Barazki Salda', 'l', 25.000, 8.000, 2.00, 3),
('Legatza Freskoa', 'kg', 12.000, 4.000, 24.00, 2),
('Baratxuria eta Gindilla', 'kg', 5.000, 1.500, 4.00, 3),
('Sagardo Ozpina', 'l', 10.000, 3.000, 3.50, 5),
('Txipiroiak', 'kg', 10.000, 3.000, 22.00, 2),
('Txipiroi Tinta', 'kg', 2.000, 0.500, 18.00, 2),
('Euskal Arkumea', 'kg', 15.000, 5.000, 19.00, 1),
('Txerri Solomoa', 'kg', 12.000, 4.000, 11.00, 1),
('Esnegaina', 'l', 15.000, 5.000, 3.80, 4),
('Arrautzak', 'kg', 12.000, 4.000, 3.20, 4),
('Eztia', 'kg', 6.000, 2.000, 12.00, 4),
('Ardi Esnea Mamia', 'l', 12.000, 4.000, 4.50, 4),
-- Barrako eta edarietako lehengaiak
('Sagardo Botila', 'unitatea', 60.000, 20.000, 2.20, 6),
('Txakolin Botila', 'unitatea', 36.000, 12.000, 7.50, 6),
('Ardo Beltza Crianza Botila', 'unitatea', 48.000, 15.000, 8.00, 6),
('Ardo Beltza Erreserba Botila', 'unitatea', 24.000, 8.000, 14.00, 6),
('Ardo Gorri Botila', 'unitatea', 30.000, 10.000, 6.50, 6),
('Etxeko Ardoa Upela', 'l', 80.000, 25.000, 2.50, 6),
('Basqueland Garagardo Botila', 'unitatea', 48.000, 15.000, 1.80, 7),
('Garagardo Upela', 'l', 100.000, 30.000, 1.90, 7),
('Garagardo 00 Botila', 'unitatea', 36.000, 12.000, 1.20, 7),
('Ur Botila 1L', 'unitatea', 100.000, 30.000, 0.70, 7),
('Ur Gasdun Botila', 'unitatea', 48.000, 15.000, 0.80, 7),
('Freskagarri Lata', 'unitatea', 80.000, 25.000, 0.90, 7),
('Sagar Zuku Botila', 'unitatea', 30.000, 10.000, 1.40, 7),
('Kafe Aleak', 'kg', 8.000, 2.500, 16.00, 8),
('Patxaran Botila', 'l', 10.000, 3.000, 12.00, 6),
('San Pellegrino Ur Botila 75cl', 'unitatea', 40.000, 12.000, 1.30, 7),
('Alzola Ur Botila 50cl', 'unitatea', 90.000, 25.000, 0.45, 7),
('Sagardo Ekologiko Botila', 'unitatea', 42.000, 12.000, 3.10, 6),
('Sagardo Aparduna Botila', 'unitatea', 24.000, 8.000, 5.20, 6),
('Chianti Classico Botila', 'l', 24.000, 6.000, 14.00, 6),
('Prosecco Valdobbiadene Botila', 'l', 18.000, 5.000, 11.50, 6),
('Tonika Premium Botila', 'unitatea', 60.000, 20.000, 1.10, 7),
('Limoia eta Menta Freskoa', 'kg', 12.000, 3.000, 3.20, 3),
('Mosto Gorria Botila', 'unitatea', 45.000, 15.000, 0.95, 7),
('Peroni Garagardo Botila', 'unitatea', 48.000, 15.000, 1.35, 7),
('Infusio Poltsak (Kamamila/Teak)', 'unitatea', 150.000, 40.000, 0.25, 8),
('Limoncello Botila', 'l', 8.000, 2.000, 14.50, 6),
('Amaretto Botila', 'l', 6.000, 2.000, 16.00, 6),
('Orujo Belar Botila', 'l', 8.000, 2.000, 11.00, 6),
('Aperol Botila', 'l', 12.000, 3.000, 13.50, 6),
('Ginebra Premium eta Vermut', 'l', 14.000, 4.000, 22.00, 6),
('Ron Zuria eta Zaharra Botila', 'l', 12.000, 3.000, 16.00, 6),
('Whisky eta Vodka Botila', 'l', 12.000, 3.000, 18.50, 6),
-- Pasta fresko eta italiar lehengaiak
('Tagliatelle Pasta Freskoa', 'kg', 14.000, 4.000, 7.80, 10),
('Spaghetti Brontze-Moldekoa', 'kg', 16.000, 5.000, 4.90, 10),
('Pappardelle Pasta Freskoa', 'kg', 12.000, 4.000, 8.20, 10),
('Ravioli Ricotta eta Espinaka', 'kg', 12.000, 4.000, 10.50, 10),
('Guanciale Erromatarra', 'kg', 6.000, 2.000, 22.00, 10),
('Parmigiano Reggiano 24h', 'kg', 8.000, 2.500, 26.50, 10),
('Pecorino Romano D.O.P.', 'kg', 6.000, 2.000, 24.00, 10),
('Trufa Beltz Krema eta Olioa', 'kg', 2.500, 0.500, 68.00, 10),
('Txahal-Masaila', 'kg', 12.000, 4.000, 15.50, 1),
('Gurina eta Salbia Freskoa', 'kg', 8.000, 2.000, 9.20, 4);

-- =====================================================================
-- 2. PLATERAK ETA EDARIAK (64 AUKERA — 14 KATEGORIA ZEHATZ)
-- =====================================================================
INSERT INTO platerak (izena, deskribapena, kategoria, prezioa, alergenoak, irudi_erreferentzia) VALUES
-- Sarrerakoak (4)
('Idiazabal Gazta Dastaketa', 'Bertako gazta ondua intxaurrekin eta sagardo membrilloarekin', 'Postrea', 12.00, 'Laktosa, Fruitu lehorrak', NULL),
('Iberiar Urdaiazpiko Ezkur-jana', 'Ezkurrez elikatutako 100% iberiarra ogi txigortu eta tomatearekin', 'Sarrerakoa', 19.50, 'Glutena', NULL),
('Txangurro Kroketa Etxekoak (8 un.)', 'Itsas zapore sakoneko kroketa krematsuak', 'Sarrerakoa', 11.50, 'Krustazeoak, Glutena, Laktosa', NULL),
('Gildak eta Antxoak Olio Epelekin', 'Kantauriko antxoak, Ibarrako piparrak eta oliba berdeak', 'Sarrerakoa', 9.50, 'Arraina', NULL),
-- Lehen Platerak (4)
('Tolosako Babarrunak', 'Sakramentu guztiekin', 'Lehena', 14.00, NULL, NULL),
('Porrusalda Bakailuarekin', 'Tradizionala baratze-puerroekin eta bakailao mamitsuarekin', 'Lehena', 10.50, 'Arraina', NULL),
('Sasoiko Barazki Menestra', 'Goierriko barazki freskoak birjina olioarekin erregosiak', 'Lehena', 12.50, NULL, NULL),
('Onddo eta Idiazabal Risottoa', 'Boletus edulis onddoak eta Idiazabal gazta urtua', 'Lehena', 15.00, 'Laktosa', NULL),
-- Bigarren Platerak (6)
('Txuleta Errea (kg)', 'Euskal Okela plantxan gatz lodiarekin', 'Bigarrena', 45.00, NULL, NULL),
('Bakailaoa Bizkaitar Erara', 'Tradizionala piperrekin', 'Bigarrena', 18.50, 'Arraina', NULL),
('Legatz Errea Orio Erara', 'Parrillan errea baratxuri, gindilla eta sagardo ozpin epelarekin', 'Bigarrena', 22.00, 'Arraina', NULL),
('Txipiroiak Beren Tintan', 'Kostaldeko errezetan prestatutako txipiroi freskoak arroza zuriarekin', 'Bigarrena', 19.00, 'Moluskuak', NULL),
('Arkume Errea Labean', 'Euskal arkume errea patata panadera gozoekin', 'Bigarrena', 24.50, NULL, NULL),
('Euskal Txerri Solomoa Gazta Saltsarekin', 'Bertako txerri solomoa plantxan Idiazabal saltsa leunarekin', 'Bigarrena', 16.50, 'Laktosa', NULL),
-- Postreak (5)
('Pantxineta Etxekoa', 'Krema epelekin egina', 'Postrea', 6.00, 'Glutena, Arrautza, Laktosa', NULL),
('Goxua Tradizionala', 'Bizkotxo bustia, pastel-krema, esnegaina eta karamelo txigortua', 'Postrea', 5.50, 'Glutena, Arrautza, Laktosa', NULL),
('Idiazabal Gazta Tarta Eztiarekin', 'Etxeko tarta labean egina bertako baserriko eztiarekin', 'Postrea', 6.50, 'Laktosa, Arrautza', NULL),
('Etxeko Mamia Intxaur eta Eztiarekin', 'Latxa ardi esnearekin egindako mamia intxaurrez lagunduta', 'Postrea', 5.00, 'Laktosa, Fruitu lehorrak', NULL),
('Arroz-esnea Kanelarekin', 'Astiro egositako arroz-esne kremozua kanela hautseztatuta', 'Postrea', 4.50, 'Laktosa', NULL),
-- Urak (4)
('Ur Mineral Naturala (1L)', 'Alzola euskal iturriko ur garbia', 'Urak', 2.50, NULL, NULL),
('Ur Mineral Gasduna (50cl)', 'Burbuila fin eta freskagarriak', 'Urak', 2.20, NULL, NULL),
('San Pellegrino Ur Gasduna (75cl)', 'Italiako ur gasdun fina, mahairako bikaina', 'Urak', 3.60, NULL, NULL),
('Alzola Ur Botilatxoa (50cl)', 'Euskal iturriko ur mineral naturala', 'Urak', 1.80, NULL, NULL),
-- Freskagarriak (5)
('Freskagarria (Kola, Laranja, Limoia 33cl)', 'Hautatutako freskagarri lata', 'Freskagarriak', 2.60, NULL, 'platerak/freskagarria.jpg'),
('Etxeko Sagar Zuku Ekologikoa (25cl)', 'Sagar bertakoz egindako zuku naturala', 'Freskagarriak', 3.00, NULL, 'platerak/sagar-zukua.jpg'),
('Tonika Premium (20cl)', 'Botila hotza limoi-azalarekin zerbitzatua', 'Freskagarriak', 2.80, NULL, 'platerak/tonika.jpg'),
('Limonada Etxekoa Menta Freskoarekin', 'Limoi zukua, menta hostoak eta izotza', 'Freskagarriak', 3.40, NULL, 'platerak/limonada-menta.jpg'),
('Mosto Gorria (20cl)', 'Mahats zuku naturala, alkoholik gabea', 'Freskagarriak', 2.30, 'Sulfitoak', 'platerak/mosto-gorria.jpg'),
-- Garagardoak (5)
('Eskulangile Garagardoa Basqueland (33cl)', 'Euskal Herrian artisau moduan ekoitzitako IPA garagardoa', 'Garagardoak', 3.80, 'Glutena', NULL),
('Garagardo Kaña Zirriborroa (33cl)', 'Iturriko garagardo hotza', 'Garagardoak', 2.80, 'Glutena', NULL),
('Garagardo Zuritoa (20cl)', 'Iturriko garagardo trago laburra', 'Garagardoak', 1.80, 'Glutena', NULL),
('Garagardo 0,0% Alkohol Gabea (33cl)', 'Alkohola kendutako garagardo freskagarria', 'Garagardoak', 2.80, 'Glutena', NULL),
('Peroni Nastro Azzurro (33cl)', 'Italiako lager garagardo leun eta freskagarria', 'Garagardoak', 3.50, 'Glutena', NULL),
-- Sagardoak (3)
('Euskal Sagardo Naturala (75cl)', 'Kupako sagardo fresko eta naturala', 'Sagardoak', 4.50, 'Sulfitoak', NULL),
('Bereziartua Sagardo Ekologikoa (75cl)', 'Euskal Herriko sagar ekologiko hautatuekin egindako sagardoa', 'Sagardoak', 5.80, 'Sulfitoak', NULL),
('Sagardo Aparduna Extra (75cl)', 'Metodo tradizionalean bigarren hartziduradun euskal sagardoa', 'Sagardoak', 12.50, 'Sulfitoak', NULL),
-- Ardoak (7)
('Getariako Txakolina D.O. (75cl)', 'Hondarrabi Zuri mahatsez egindako txakolin txinpartatsua', 'Ardoak', 16.00, 'Sulfitoak', NULL),
('Errioxako Ardo Beltza Crianza D.O. (75cl)', 'Haritz upelean ondua, gorputz handikoa', 'Ardoak', 18.00, 'Sulfitoak', NULL),
('Errioxako Ardo Beltza Erreserba D.O. (75cl)', 'Hautespen berezia, dotorea eta orekatua', 'Ardoak', 26.00, 'Sulfitoak', NULL),
('Nafarroako Ardo Gorria D.O. (75cl)', 'Garnatxa mahatsa, freskoa eta fruitutsua', 'Ardoak', 14.00, 'Sulfitoak', NULL),
('Etxeko Ardoa Pitxerra (1L)', 'Upategiko ardo gaztea jantokirako', 'Ardoak', 7.00, 'Sulfitoak', NULL),
('Chianti Classico D.O.C.G. (Kopa)', 'Toscana eskualdeko Sangiovese ardo beltz dotorea', 'Ardoak', 4.80, 'Sulfitoak', NULL),
('Prosecco Valdobbiadene (Kopa)', 'Italiar apardun freskoa aperitiborako', 'Ardoak', 4.50, 'Sulfitoak', NULL),
-- Kafeak (5)
('Kafe Ebakia / Esnearekin', 'Baque kalitate goreneko kafe aleak', 'Kafeak', 1.80, 'Laktosa', NULL),
('Espresso Italiarra', 'Aroma intentsuko espresso laburra, krema lodiarekin', 'Kafeak', 1.60, NULL, NULL),
('Cappuccino Krematsua', 'Espressoa, esne aparra eta kakao ukitua', 'Kafeak', 2.50, 'Laktosa', NULL),
('Kafe Amerikanoa', 'Espresso luzatua ur beroarekin', 'Kafeak', 1.90, NULL, NULL),
('Carajillo Patxaranarekin', 'Kafe beroa Nafarroako patxaran ukituarekin', 'Kafeak', 2.90, NULL, NULL),
-- Infusioak (4)
('Kamamila Infusio Naturala', 'Lasaigarria eta digestiboa bazkalondoan', 'Infusioak', 2.00, NULL, NULL),
('Te Berdea Menta Freskoarekin', 'Te berde ekologikoa menta ukitu freskoarekin', 'Infusioak', 2.20, NULL, NULL),
('Te Beltza Earl Grey', 'Bergamota usaineko te beltz klasikoa', 'Infusioak', 2.20, NULL, NULL),
('Poleo-Menta Digestiboa', 'Infusio freskoa eta arina', 'Infusioak', 2.00, NULL, NULL),
-- Likoreak (4)
('Patxaran Tradizionala (Kopa)', 'Nafarroako basaranez egindako patxaran digestiboa', 'Likoreak', 4.00, NULL, NULL),
('Limoncello Etxekoa (Txupitoa)', 'Sorrento erara egindako limoi likore izoztua', 'Likoreak', 3.50, NULL, NULL),
('Amaretto di Saronno (Kopa)', 'Almendra gozozko italiar likorea izotzarekin', 'Likoreak', 4.50, 'Fruitu lehorrak', NULL),
('Orujo Belar Likorea (Txupitoa)', 'Belar aromatikoekin mazeratutako orujoa', 'Likoreak', 3.20, NULL, NULL),
-- Konbinatuak (4)
('Gin Tonic Premium', 'Ginebra aromatikoa, tonika premium eta limoi azala', 'Konbinatuak', 9.00, NULL, NULL),
('Ron-Kola (Barceló / Brugal)', 'Ron zaharra, kola freskagarria eta lima xerra', 'Konbinatuak', 7.50, NULL, NULL),
('Whisky-Kola / Ginger Ale', 'Whisky klasikoa izotzarekin eta aukeratutako freskagarriarekin', 'Konbinatuak', 8.00, NULL, NULL),
('Vodka-Limoi / Laranja', 'Vodka purua limoi edo laranja freskagarriarekin', 'Konbinatuak', 7.50, NULL, NULL),
-- Koktailak (4)
('Aperol Spritz Italiarra', 'Prosecco, Aperol, soda eta laranja xerra', 'Koktailak', 7.50, 'Sulfitoak', NULL),
('Negroni Klasikoa', 'Ginebra, Campari/Aperol eta vermut gorria', 'Koktailak', 8.50, 'Sulfitoak', NULL),
('Mojito Klasikoa', 'Ron zuria, lima, menta freskoa eta soda', 'Koktailak', 8.00, NULL, NULL),
('Espresso Martini', 'Vodka, espresso italiarra eta kafe likorea', 'Koktailak', 9.50, NULL, NULL),
-- Pastak (4 — ID 65..68)
('Tagliatelle freskoak onddo eta trufarekin', 'Etxean egindako tagliatelle freskoak, garaiko onddo salteatuak, Parmigiano Reggiano 24 hilabeteko krema eta trufa beltz olioa', 'Pastak', 16.50, 'Glutena, Arrautza, Laktosa', NULL),
('Spaghetti alla Carbonara tradizionala', 'Brontzezko moldean egindako spaghettiak, guanciale kurruskaria, baserriko gorringoa, Pecorino Romano eta piperbeltz ehoa', 'Pastak', 15.00, 'Glutena, Arrautza, Laktosa', NULL),
('Pappardelle txahal-masail ragu-arekin', 'Pappardelle zabalak, su motelean ardo beltzez gisaturiko Euskal Herriko txahal-masailen raguarekin eta gazta birrinduarekin', 'Pastak', 18.50, 'Glutena, Arrautza, Laktosa, Sulfitoak', NULL),
('Ravioli ricotta eta espinakekin', 'Artisau ravioliak ricotta krematsuz eta espinaka freskoz beteak, gurin txigortua, salbia hostoak eta intxaur xehatuak', 'Pastak', 16.00, 'Glutena, Arrautza, Laktosa, Fruitu lehorrak', NULL);

-- =====================================================================
-- 3. ERREZETAK / ESKANDALLOAK (PLATER_OSAGAIAK)
-- =====================================================================
-- Sukaldeko platerak
INSERT INTO plater_osagaiak (platera_id, lehengaia_id, kantitatea)
SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Txuleta Errea (kg)' AND l.izena = 'Euskal Okela Txuleta'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Txuleta Errea (kg)' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.150 FROM platerak p, lehengaiak l WHERE p.izena = 'Tolosako Babarrunak' AND l.izena = 'Tolosako Babarruna'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Tolosako Babarrunak' AND l.izena = 'Tipula'
UNION ALL SELECT p.id, l.id, 0.030 FROM platerak p, lehengaiak l WHERE p.izena = 'Tolosako Babarrunak' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.250 FROM platerak p, lehengaiak l WHERE p.izena = 'Bakailaoa Bizkaitar Erara' AND l.izena = 'Bakailao Gazitua'
UNION ALL SELECT p.id, l.id, 0.080 FROM platerak p, lehengaiak l WHERE p.izena = 'Bakailaoa Bizkaitar Erara' AND l.izena = 'Tipula'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Bakailaoa Bizkaitar Erara' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.150 FROM platerak p, lehengaiak l WHERE p.izena = 'Pantxineta Etxekoa' AND l.izena = 'Krema eta Hojaldrea'
UNION ALL SELECT p.id, l.id, 0.150 FROM platerak p, lehengaiak l WHERE p.izena = 'Idiazabal Gazta Dastaketa' AND l.izena = 'Idiazabal Gazta'
UNION ALL SELECT p.id, l.id, 0.040 FROM platerak p, lehengaiak l WHERE p.izena = 'Idiazabal Gazta Dastaketa' AND l.izena = 'Intxaurrak'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Idiazabal Gazta Dastaketa' AND l.izena = 'Sagardo Membrilloa'
UNION ALL SELECT p.id, l.id, 0.100 FROM platerak p, lehengaiak l WHERE p.izena = 'Iberiar Urdaiazpiko Ezkur-jana' AND l.izena = 'Urdaiazpiko Iberikoa'
UNION ALL SELECT p.id, l.id, 0.080 FROM platerak p, lehengaiak l WHERE p.izena = 'Iberiar Urdaiazpiko Ezkur-jana' AND l.izena = 'Ogia eta Tomatea'
UNION ALL SELECT p.id, l.id, 0.020 FROM platerak p, lehengaiak l WHERE p.izena = 'Iberiar Urdaiazpiko Ezkur-jana' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.120 FROM platerak p, lehengaiak l WHERE p.izena = 'Txangurro Kroketa Etxekoak (8 un.)' AND l.izena = 'Txangurro Haragia'
UNION ALL SELECT p.id, l.id, 0.200 FROM platerak p, lehengaiak l WHERE p.izena = 'Txangurro Kroketa Etxekoak (8 un.)' AND l.izena = 'Esnea'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Txangurro Kroketa Etxekoak (8 un.)' AND l.izena = 'Irina'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Txangurro Kroketa Etxekoak (8 un.)' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.080 FROM platerak p, lehengaiak l WHERE p.izena = 'Gildak eta Antxoak Olio Epelekin' AND l.izena = 'Antxoak Kantaurikoak'
UNION ALL SELECT p.id, l.id, 0.060 FROM platerak p, lehengaiak l WHERE p.izena = 'Gildak eta Antxoak Olio Epelekin' AND l.izena = 'Piparrak eta Olibak'
UNION ALL SELECT p.id, l.id, 0.030 FROM platerak p, lehengaiak l WHERE p.izena = 'Gildak eta Antxoak Olio Epelekin' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.200 FROM platerak p, lehengaiak l WHERE p.izena = 'Porrusalda Bakailuarekin' AND l.izena = 'Puerroak eta Barazkiak'
UNION ALL SELECT p.id, l.id, 0.150 FROM platerak p, lehengaiak l WHERE p.izena = 'Porrusalda Bakailuarekin' AND l.izena = 'Patatak'
UNION ALL SELECT p.id, l.id, 0.080 FROM platerak p, lehengaiak l WHERE p.izena = 'Porrusalda Bakailuarekin' AND l.izena = 'Bakailao Gazitua'
UNION ALL SELECT p.id, l.id, 0.020 FROM platerak p, lehengaiak l WHERE p.izena = 'Porrusalda Bakailuarekin' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.350 FROM platerak p, lehengaiak l WHERE p.izena = 'Sasoiko Barazki Menestra' AND l.izena = 'Puerroak eta Barazkiak'
UNION ALL SELECT p.id, l.id, 0.025 FROM platerak p, lehengaiak l WHERE p.izena = 'Sasoiko Barazki Menestra' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.120 FROM platerak p, lehengaiak l WHERE p.izena = 'Onddo eta Idiazabal Risottoa' AND l.izena = 'Arroza'
UNION ALL SELECT p.id, l.id, 0.100 FROM platerak p, lehengaiak l WHERE p.izena = 'Onddo eta Idiazabal Risottoa' AND l.izena = 'Boletus Onddoak'
UNION ALL SELECT p.id, l.id, 0.040 FROM platerak p, lehengaiak l WHERE p.izena = 'Onddo eta Idiazabal Risottoa' AND l.izena = 'Idiazabal Gazta'
UNION ALL SELECT p.id, l.id, 0.250 FROM platerak p, lehengaiak l WHERE p.izena = 'Onddo eta Idiazabal Risottoa' AND l.izena = 'Barazki Salda'
UNION ALL SELECT p.id, l.id, 0.020 FROM platerak p, lehengaiak l WHERE p.izena = 'Onddo eta Idiazabal Risottoa' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.350 FROM platerak p, lehengaiak l WHERE p.izena = 'Legatz Errea Orio Erara' AND l.izena = 'Legatza Freskoa'
UNION ALL SELECT p.id, l.id, 0.020 FROM platerak p, lehengaiak l WHERE p.izena = 'Legatz Errea Orio Erara' AND l.izena = 'Baratxuria eta Gindilla'
UNION ALL SELECT p.id, l.id, 0.015 FROM platerak p, lehengaiak l WHERE p.izena = 'Legatz Errea Orio Erara' AND l.izena = 'Sagardo Ozpina'
UNION ALL SELECT p.id, l.id, 0.040 FROM platerak p, lehengaiak l WHERE p.izena = 'Legatz Errea Orio Erara' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.300 FROM platerak p, lehengaiak l WHERE p.izena = 'Txipiroiak Beren Tintan' AND l.izena = 'Txipiroiak'
UNION ALL SELECT p.id, l.id, 0.080 FROM platerak p, lehengaiak l WHERE p.izena = 'Txipiroiak Beren Tintan' AND l.izena = 'Tipula'
UNION ALL SELECT p.id, l.id, 0.020 FROM platerak p, lehengaiak l WHERE p.izena = 'Txipiroiak Beren Tintan' AND l.izena = 'Txipiroi Tinta'
UNION ALL SELECT p.id, l.id, 0.080 FROM platerak p, lehengaiak l WHERE p.izena = 'Txipiroiak Beren Tintan' AND l.izena = 'Arroza'
UNION ALL SELECT p.id, l.id, 0.030 FROM platerak p, lehengaiak l WHERE p.izena = 'Txipiroiak Beren Tintan' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.500 FROM platerak p, lehengaiak l WHERE p.izena = 'Arkume Errea Labean' AND l.izena = 'Euskal Arkumea'
UNION ALL SELECT p.id, l.id, 0.150 FROM platerak p, lehengaiak l WHERE p.izena = 'Arkume Errea Labean' AND l.izena = 'Patatak'
UNION ALL SELECT p.id, l.id, 0.030 FROM platerak p, lehengaiak l WHERE p.izena = 'Arkume Errea Labean' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.250 FROM platerak p, lehengaiak l WHERE p.izena = 'Euskal Txerri Solomoa Gazta Saltsarekin' AND l.izena = 'Txerri Solomoa'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Euskal Txerri Solomoa Gazta Saltsarekin' AND l.izena = 'Idiazabal Gazta'
UNION ALL SELECT p.id, l.id, 0.060 FROM platerak p, lehengaiak l WHERE p.izena = 'Euskal Txerri Solomoa Gazta Saltsarekin' AND l.izena = 'Esnegaina'
UNION ALL SELECT p.id, l.id, 0.020 FROM platerak p, lehengaiak l WHERE p.izena = 'Euskal Txerri Solomoa Gazta Saltsarekin' AND l.izena = 'Oliba Olio Birjina'
UNION ALL SELECT p.id, l.id, 0.120 FROM platerak p, lehengaiak l WHERE p.izena = 'Goxua Tradizionala' AND l.izena = 'Krema eta Hojaldrea'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Goxua Tradizionala' AND l.izena = 'Esnegaina'
UNION ALL SELECT p.id, l.id, 0.100 FROM platerak p, lehengaiak l WHERE p.izena = 'Idiazabal Gazta Tarta Eztiarekin' AND l.izena = 'Idiazabal Gazta'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Idiazabal Gazta Tarta Eztiarekin' AND l.izena = 'Arrautzak'
UNION ALL SELECT p.id, l.id, 0.030 FROM platerak p, lehengaiak l WHERE p.izena = 'Idiazabal Gazta Tarta Eztiarekin' AND l.izena = 'Eztia'
UNION ALL SELECT p.id, l.id, 0.180 FROM platerak p, lehengaiak l WHERE p.izena = 'Etxeko Mamia Intxaur eta Eztiarekin' AND l.izena = 'Ardi Esnea Mamia'
UNION ALL SELECT p.id, l.id, 0.030 FROM platerak p, lehengaiak l WHERE p.izena = 'Etxeko Mamia Intxaur eta Eztiarekin' AND l.izena = 'Intxaurrak'
UNION ALL SELECT p.id, l.id, 0.030 FROM platerak p, lehengaiak l WHERE p.izena = 'Etxeko Mamia Intxaur eta Eztiarekin' AND l.izena = 'Eztia'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Arroz-esnea Kanelarekin' AND l.izena = 'Arroza'
UNION ALL SELECT p.id, l.id, 0.200 FROM platerak p, lehengaiak l WHERE p.izena = 'Arroz-esnea Kanelarekin' AND l.izena = 'Esnea'
-- Pastak (4 errezeta)
UNION ALL SELECT p.id, l.id, 0.160 FROM platerak p, lehengaiak l WHERE p.izena = 'Tagliatelle freskoak onddo eta trufarekin' AND l.izena = 'Tagliatelle Pasta Freskoa'
UNION ALL SELECT p.id, l.id, 0.080 FROM platerak p, lehengaiak l WHERE p.izena = 'Tagliatelle freskoak onddo eta trufarekin' AND l.izena = 'Boletus Onddoak'
UNION ALL SELECT p.id, l.id, 0.035 FROM platerak p, lehengaiak l WHERE p.izena = 'Tagliatelle freskoak onddo eta trufarekin' AND l.izena = 'Parmigiano Reggiano 24h'
UNION ALL SELECT p.id, l.id, 0.015 FROM platerak p, lehengaiak l WHERE p.izena = 'Tagliatelle freskoak onddo eta trufarekin' AND l.izena = 'Trufa Beltz Krema eta Olioa'
UNION ALL SELECT p.id, l.id, 0.150 FROM platerak p, lehengaiak l WHERE p.izena = 'Spaghetti alla Carbonara tradizionala' AND l.izena = 'Spaghetti Brontze-Moldekoa'
UNION ALL SELECT p.id, l.id, 0.060 FROM platerak p, lehengaiak l WHERE p.izena = 'Spaghetti alla Carbonara tradizionala' AND l.izena = 'Guanciale Erromatarra'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Spaghetti alla Carbonara tradizionala' AND l.izena = 'Arrautzak'
UNION ALL SELECT p.id, l.id, 0.035 FROM platerak p, lehengaiak l WHERE p.izena = 'Spaghetti alla Carbonara tradizionala' AND l.izena = 'Pecorino Romano D.O.P.'
UNION ALL SELECT p.id, l.id, 0.160 FROM platerak p, lehengaiak l WHERE p.izena = 'Pappardelle txahal-masail ragu-arekin' AND l.izena = 'Pappardelle Pasta Freskoa'
UNION ALL SELECT p.id, l.id, 0.140 FROM platerak p, lehengaiak l WHERE p.izena = 'Pappardelle txahal-masail ragu-arekin' AND l.izena = 'Txahal-Masaila'
UNION ALL SELECT p.id, l.id, 0.040 FROM platerak p, lehengaiak l WHERE p.izena = 'Pappardelle txahal-masail ragu-arekin' AND l.izena = 'Tipula'
UNION ALL SELECT p.id, l.id, 0.030 FROM platerak p, lehengaiak l WHERE p.izena = 'Pappardelle txahal-masail ragu-arekin' AND l.izena = 'Parmigiano Reggiano 24h'
UNION ALL SELECT p.id, l.id, 0.180 FROM platerak p, lehengaiak l WHERE p.izena = 'Ravioli ricotta eta espinakekin' AND l.izena = 'Ravioli Ricotta eta Espinaka'
UNION ALL SELECT p.id, l.id, 0.035 FROM platerak p, lehengaiak l WHERE p.izena = 'Ravioli ricotta eta espinakekin' AND l.izena = 'Gurina eta Salbia Freskoa'
UNION ALL SELECT p.id, l.id, 0.025 FROM platerak p, lehengaiak l WHERE p.izena = 'Ravioli ricotta eta espinakekin' AND l.izena = 'Parmigiano Reggiano 24h'
UNION ALL SELECT p.id, l.id, 0.015 FROM platerak p, lehengaiak l WHERE p.izena = 'Ravioli ricotta eta espinakekin' AND l.izena = 'Intxaurrak';

-- Edarien errezetak (45 edari guztiak)
INSERT INTO plater_osagaiak (platera_id, lehengaia_id, kantitatea)
SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Euskal Sagardo Naturala (75cl)' AND l.izena = 'Sagardo Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Getariako Txakolina D.O. (75cl)' AND l.izena = 'Txakolin Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Errioxako Ardo Beltza Crianza D.O. (75cl)' AND l.izena = 'Ardo Beltza Crianza Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Errioxako Ardo Beltza Erreserba D.O. (75cl)' AND l.izena = 'Ardo Beltza Erreserba Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Nafarroako Ardo Gorria D.O. (75cl)' AND l.izena = 'Ardo Gorri Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Etxeko Ardoa Pitxerra (1L)' AND l.izena = 'Etxeko Ardoa Upela'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Eskulangile Garagardoa Basqueland (33cl)' AND l.izena = 'Basqueland Garagardo Botila'
UNION ALL SELECT p.id, l.id, 0.330 FROM platerak p, lehengaiak l WHERE p.izena = 'Garagardo Kaña Zirriborroa (33cl)' AND l.izena = 'Garagardo Upela'
UNION ALL SELECT p.id, l.id, 0.200 FROM platerak p, lehengaiak l WHERE p.izena = 'Garagardo Zuritoa (20cl)' AND l.izena = 'Garagardo Upela'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Garagardo 0,0% Alkohol Gabea (33cl)' AND l.izena = 'Garagardo 00 Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Ur Mineral Naturala (1L)' AND l.izena = 'Ur Botila 1L'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Ur Mineral Gasduna (50cl)' AND l.izena = 'Ur Gasdun Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Freskagarria (Kola, Laranja, Limoia 33cl)' AND l.izena = 'Freskagarri Lata'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Etxeko Sagar Zuku Ekologikoa (25cl)' AND l.izena = 'Sagar Zuku Botila'
UNION ALL SELECT p.id, l.id, 0.010 FROM platerak p, lehengaiak l WHERE p.izena = 'Kafe Ebakia / Esnearekin' AND l.izena = 'Kafe Aleak'
UNION ALL SELECT p.id, l.id, 0.080 FROM platerak p, lehengaiak l WHERE p.izena = 'Kafe Ebakia / Esnearekin' AND l.izena = 'Esnea'
UNION ALL SELECT p.id, l.id, 0.060 FROM platerak p, lehengaiak l WHERE p.izena = 'Patxaran Tradizionala (Kopa)' AND l.izena = 'Patxaran Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'San Pellegrino Ur Gasduna (75cl)' AND l.izena = 'San Pellegrino Ur Botila 75cl'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Alzola Ur Botilatxoa (50cl)' AND l.izena = 'Alzola Ur Botila 50cl'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Bereziartua Sagardo Ekologikoa (75cl)' AND l.izena = 'Sagardo Ekologiko Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Sagardo Aparduna Extra (75cl)' AND l.izena = 'Sagardo Aparduna Botila'
UNION ALL SELECT p.id, l.id, 0.150 FROM platerak p, lehengaiak l WHERE p.izena = 'Chianti Classico D.O.C.G. (Kopa)' AND l.izena = 'Chianti Classico Botila'
UNION ALL SELECT p.id, l.id, 0.150 FROM platerak p, lehengaiak l WHERE p.izena = 'Prosecco Valdobbiadene (Kopa)' AND l.izena = 'Prosecco Valdobbiadene Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Tonika Premium (20cl)' AND l.izena = 'Tonika Premium Botila'
UNION ALL SELECT p.id, l.id, 0.120 FROM platerak p, lehengaiak l WHERE p.izena = 'Limonada Etxekoa Menta Freskoarekin' AND l.izena = 'Limoia eta Menta Freskoa'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Mosto Gorria (20cl)' AND l.izena = 'Mosto Gorria Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Peroni Nastro Azzurro (33cl)' AND l.izena = 'Peroni Garagardo Botila'
UNION ALL SELECT p.id, l.id, 0.010 FROM platerak p, lehengaiak l WHERE p.izena IN ('Espresso Italiarra', 'Cappuccino Krematsua', 'Kafe Amerikanoa', 'Carajillo Patxaranarekin', 'Espresso Martini') AND l.izena = 'Kafe Aleak'
UNION ALL SELECT p.id, l.id, 0.120 FROM platerak p, lehengaiak l WHERE p.izena = 'Cappuccino Krematsua' AND l.izena = 'Esnea'
UNION ALL SELECT p.id, l.id, 0.030 FROM platerak p, lehengaiak l WHERE p.izena = 'Carajillo Patxaranarekin' AND l.izena = 'Patxaran Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena IN ('Kamamila Infusio Naturala', 'Te Berdea Menta Freskoarekin', 'Te Beltza Earl Grey', 'Poleo-Menta Digestiboa') AND l.izena = 'Infusio Poltsak (Kamamila/Teak)'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Limoncello Etxekoa (Txupitoa)' AND l.izena = 'Limoncello Botila'
UNION ALL SELECT p.id, l.id, 0.060 FROM platerak p, lehengaiak l WHERE p.izena = 'Amaretto di Saronno (Kopa)' AND l.izena = 'Amaretto Botila'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena = 'Orujo Belar Likorea (Txupitoa)' AND l.izena = 'Orujo Belar Botila'
UNION ALL SELECT p.id, l.id, 0.060 FROM platerak p, lehengaiak l WHERE p.izena = 'Aperol Spritz Italiarra' AND l.izena = 'Aperol Botila'
UNION ALL SELECT p.id, l.id, 0.090 FROM platerak p, lehengaiak l WHERE p.izena = 'Aperol Spritz Italiarra' AND l.izena = 'Prosecco Valdobbiadene Botila'
UNION ALL SELECT p.id, l.id, 0.060 FROM platerak p, lehengaiak l WHERE p.izena IN ('Negroni Klasikoa', 'Gin Tonic Premium') AND l.izena = 'Ginebra Premium eta Vermut'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena = 'Gin Tonic Premium' AND l.izena = 'Tonika Premium Botila'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena IN ('Mojito Klasikoa', 'Ron-Kola (Barceló / Brugal)') AND l.izena = 'Ron Zuria eta Zaharra Botila'
UNION ALL SELECT p.id, l.id, 0.080 FROM platerak p, lehengaiak l WHERE p.izena = 'Mojito Klasikoa' AND l.izena = 'Limoia eta Menta Freskoa'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.izena IN ('Whisky-Kola / Ginger Ale', 'Vodka-Limoi / Laranja', 'Espresso Martini') AND l.izena = 'Whisky eta Vodka Botila'
UNION ALL SELECT p.id, l.id, 1.000 FROM platerak p, lehengaiak l WHERE p.izena IN ('Ron-Kola (Barceló / Brugal)', 'Whisky-Kola / Ginger Ale', 'Vodka-Limoi / Laranja') AND l.izena = 'Freskagarri Lata';

-- =====================================================================
-- 4. MAHAIAK (11 MAHAI)
-- =====================================================================
INSERT INTO mahaiak (zenbakia, edukiera, kokapena, egoera) VALUES
(1, 2, 'Jantoki Nagusia', 'Libre'),
(2, 4, 'Jantoki Nagusia', 'Libre'),
(3, 4, 'Jantoki Nagusia', 'Libre'),
(4, 6, 'Jantoki Nagusia', 'Libre'),
(5, 8, 'VIP', 'Libre'),
(6, 4, 'Terraza', 'Libre'),
(7, 2, 'Barra', 'Libre'),
(8, 2, 'Barra', 'Libre'),
(9, 4, 'Terraza', 'Libre'),
(10, 4, 'Terraza', 'Libre'),
(11, 6, 'VIP', 'Libre'),
(99, 99, 'Barra', 'Libre');

-- =====================================================================
-- 5. LANGILEAK (15 LANGILE BCrypt HASH-EKIN — HR ODOO 17-N KUDEATUA)
-- =====================================================================
INSERT INTO langileak (erabiltzailea, pasahitza_hash, izena, abizena, nan_dni, emaila, telefonoa, rola, saila, kargua, irudi_erreferentzia) VALUES
('anderu', '$2a$11$WjOP2N6biVYO1HrvAjYKyOmX5zpj5PZ2U16rjklM/tzSiUwNg6odG', 'Ander', 'Urien Telleria', '72548901A', 'ander.urien@goierrieskola.eus', '688112233', 'AdminIT', 'Sistemak_IT', 'IT Lead / Arkitekto Nagusia', 'langile_irudiak/anderu.png'),
('julen', '$2a$11$RqNGdk.gmKgvB5c4btG9leU8PMSBc782S1kS8PSXKsbt0D/HYVBAK', 'Julen', 'Aguado Fernández', '72548902B', 'julen.aguado@goierrieskola.eus', '688112234', 'AdminIT', 'Sistemak_IT', 'Sare eta Suebaki Ingeniaria', 'langile_irudiak/julen.png'),
('iker', '$2a$11$qJ8PWi0Cy4a4Cu.nNPwL0eDbGCPqI8M4C6c0JeqpnVmY9XmWttWUO', 'Iker', 'Araujo Dominguez', '72548903C', 'iker.araujo@goierrieskola.eus', '688112235', 'AdminIT', 'Sistemak_IT', 'Sistema Eragileak eta Birtualizazioa', 'langile_irudiak/iker.png'),
('aratz', '$2a$11$xikVH/hjNWd7KUpGt6w11Oyv4XAWbj3zzfYvUs4LXuVGkOCeUCsLC', 'Aratz', 'Huegun Flores', '72548904D', 'aratz.huegun@goierrieskola.eus', '688112236', 'AdminIT', 'Sistemak_IT', 'Zibersegurtasun eta Auditoritza Burua', 'langile_irudiak/aratz.png'),
('ainhoa_chef', '$2a$11$QznQKDnUuNCokupqxQ6RouhWUQkhtAcu6FiXjt0xxGPmNFTPoGjAG', 'Ainhoa', 'Goikoetxea', '72548905E', 'ainhoa.goikoetxea@jatetxea.eus', '677112233', 'Sukaldaria', 'Sukaldea', 'Chef Burua / Sukaldari Nagusia', 'langile_irudiak/ainhoa_chef.png'),
('eneko_suk', '$2a$11$TTG1qxhdXBNemtYawaY7OO.BKHvNx7QbzcOPHUl827LQ4QlySp0T2', 'Eneko', 'Otegi', '72548906F', 'eneko.otegi@jatetxea.eus', '677112234', 'Sukaldaria', 'Sukaldea', 'Bigarren Sukaldaria / Parrilleroa', 'langile_irudiak/eneko_suk.png'),
('mikel_zerb', '$2a$11$qpinuX7AxybylayHyOrV9eA8WCDDBAkgwa5IxwG9bB/tFbtF8EiRS', 'Mikel', 'Arregi', '72548907G', 'mikel.arregi@jatetxea.eus', '666112233', 'Zerbitzaria', 'Jantokia', 'Maître / Zerbitzari Burua', 'langile_irudiak/mikel_zerb.png'),
('maite_zerb', '$2a$11$Wv/Yf.tCrQBwRSB5TGg82ez8.P/PRRQjdznEPcVao12YgaxqKjpoS', 'Maite', 'Zabaleta', '72548908H', 'maite.zabaleta@jatetxea.eus', '666112234', 'Zerbitzaria', 'Jantokia', 'Jantokiko Zerbitzaria', 'langile_irudiak/maite_zerb.png'),
('unai_zerb', '$2a$11$2t0Np6A5k7zkDlzh8Z6dreXnGyPU45VrelaqK0M44F2VrWqXIel.O', 'Unai', 'Lasa', '72548909J', 'unai.lasa@jatetxea.eus', '666112235', 'Zerbitzaria', 'Jantokia', 'Jantokiko Zerbitzaria', 'langile_irudiak/unai_zerb.png'),
('gorka_barra', '$2a$11$40DAjzi765gK1kjGKNbzZuuPEqpS4vg3TROpZ969ODsXytQ5GxgvO', 'Gorka', 'Mendizabal', '72548910K', 'gorka.mendizabal@jatetxea.eus', '655112233', 'Barrakoa', 'Barra', 'Barman / Barrako Arduraduna', 'langile_irudiak/gorka_barra.png'),
('uxue_barra', '$2a$11$ihyQpYEQBDmHDXNoAdy/Geuahgg6.WyCh4Yu.An2QvDSrXEwZrc16', 'Uxue', 'Etxarri', '72548911L', 'uxue.etxarri@jatetxea.eus', '655112234', 'Barrakoa', 'Barra', 'Barrako Zerbitzaria', 'langile_irudiak/uxue_barra.png'),
('kepa_biltegi', '$2a$11$xwax0r.nwsIPIwwEdSr.nO3hlwxCe5TIvj21OFFeRmCRd/vk3Z2WW', 'Kepa', 'Aldasoro', '72548912M', 'kepa.aldasoro@jatetxea.eus', '644112233', 'Biltegikoa', 'Biltegia', 'Biltegi eta Stock Burua', 'langile_irudiak/kepa_biltegi.png'),
('ander_m_zuz', '$2a$11$Fo4WievPUE35eElCleMJjusW.ENeraAMmOm9T6XDgPyGR2nKjB6zm', 'Ander', 'Madinabeitia', '72548913N', 'ander.madinabeitia@jatetxea.eus', '633112233', 'Kudeatzailea', 'Zuzendaritza', 'Zuzendaritza Kontseilukoa / Zuzendaria', 'langile_irudiak/ander_m_zuz.png'),
('joseba_r_zuz', '$2a$11$S7r5PkmmbwSvI2RySPVA1OKpEu/kmIxCdJhw9ZeXmCqY6tSSzhJYy', 'Joseba', 'Ramos', '72548914P', 'joseba.ramos@jatetxea.eus', '633112234', 'Kudeatzailea', 'Zuzendaritza', 'Zuzendaritza Kontseilukoa / Zuzendaria', 'langile_irudiak/joseba_r_zuz.png'),
('estebe_o_zuz', '$2a$11$maFEcb7ZQIzRSKjH0Rm.nu/2O7YLioEgLF0KPTyyXeqS47n6aJMjK', 'Estebe', 'Ormazabal', '72548915Q', 'estebe.ormazabal@jatetxea.eus', '633112235', 'Kudeatzailea', 'Zuzendaritza', 'Zuzendaritza Kontseilukoa / Zuzendaria', 'langile_irudiak/estebe_o_zuz.png');

-- =====================================================================
-- 6. BEZEROAK, FAKTURAK ETA IRITZIAK (TIKET BIDEZ EGIAZTATUAK)
-- =====================================================================
INSERT INTO bezeroak (izena, abizena, nif, helbidea, telefonoa, emaila) VALUES
('Ane', 'Iparragirre', NULL, NULL, '600112233', 'ane@adibidea.eus'),
('Ion', 'Zubizarreta', NULL, NULL, '611223344', 'ion@adibidea.eus'),
('CAF S.A. Enpresa', '-', 'B75123987', 'J.M. Iturrioz 26, Beasain', '943880100', 'faktura@caf.net'),
('Goierri Valley Elkartea', '-', 'A20112233', 'Arranbide 2, Ordizia', '943160040', 'admin@goierrivalley.eus');

INSERT INTO fakturak
(hornitzailea_id, bezeroa_id, faktura_zenbakia, tiket_zenbakia, mota, azpimota, igorlea, hartzailea, kontzeptua, oinarri_zergagarria, bez_ehunekoa, bez_zenbatekoa, guztira, ordainketa_metodoa, egoera, data)
VALUES
(NULL, NULL, 'F2026-S001', 'TK-20261117-0001', 'Salmenta', 'Sinplifikatua', '1T Jatetxea S.L.', 'Bezero Arrunta', 'Jatetxe zerbitzua - Mahaia 1', 74.55, 10.00, 7.45, 82.00, 'Txartela', 'Ordaindua', '2026-11-17 14:30:00'),
(NULL, NULL, 'F2026-S002', 'TK-20261117-0002', 'Salmenta', 'Sinplifikatua', '1T Jatetxea S.L.', 'Bezero Arrunta', 'Jatetxe zerbitzua - Mahaia 3', 122.73, 10.00, 12.27, 135.00, 'Txartela', 'Ordaindua', '2026-11-17 15:15:00'),
(NULL, 3,    'F2026-S003', 'TK-20261118-0003', 'Salmenta', 'Osoa',          '1T Jatetxea S.L.', 'CAF S.A. Enpresa', 'Enpresa bazkaria (12 mahaikide)', 436.36, 10.00, 43.64, 480.00, 'Transferentzia', 'Ordaindua', '2026-11-18 15:45:00'),
(NULL, NULL, 'F2026-S004', 'TK-20261119-0004', 'Salmenta', 'Sinplifikatua', '1T Jatetxea S.L.', 'Bezero Arrunta', 'Barra eta menu kontsumoa', 45.45, 10.00, 4.55, 50.00, 'Eskudirua', 'Ordaindua', '2026-11-19 13:50:00'),
(NULL, NULL, 'F2026-S005', 'TK-20261119-0005', 'Salmenta', 'Sinplifikatua', '1T Jatetxea S.L.', 'Bezero Arrunta', 'Jatetxe zerbitzua - Mahaia 2', 89.09, 10.00, 8.91, 98.00, 'Bizum', 'Ordaindua', '2026-11-19 22:10:00'),
(NULL, 4,    'F2026-S006', 'TK-20261119-0006', 'Salmenta', 'Osoa',          '1T Jatetxea S.L.', 'Goierri Valley Elkartea', 'Batzordearen afaria (8 lagun)', 290.91, 10.00, 29.09, 320.00, 'Txartela', 'Ordaindua', '2026-11-19 22:45:00'),
(1,    NULL, 'F2026-G001', NULL,               'Erosketa', 'Osoa',          'Goierri Okela S.L.', '1T Jatetxea S.L.', 'Txuleta eta haragi freskoen hornidura', 450.00, 10.00, 45.00, 495.00, 'Transferentzia', 'Ordaindua', '2026-11-15 08:30:00'),
(2,    NULL, 'F2026-G002', NULL,               'Erosketa', 'Osoa',          'Kantauri Arrainak S.A.', '1T Jatetxea S.L.', 'Legatz eta itsaski horniketa', 320.00, 10.00, 32.00, 352.00, 'Transferentzia', 'Ordaindua', '2026-11-16 09:15:00'),
(3,    NULL, 'F2026-G003', NULL,               'Erosketa', 'Osoa',          'Ordiziako Barazki Koop.', '1T Jatetxea S.L.', 'Garaiko barazkiak, patatak eta entsaladak', 180.00, 10.00, 18.00, 198.00, 'Eskudirua', 'Ordaindua', '2026-11-17 07:45:00'),
(6,    NULL, 'F2026-G004', NULL,               'Erosketa', 'Osoa',          'Euskal Upeltegiak & Edariak', '1T Jatetxea S.L.', 'Ardoak, sagardoa eta likoreak', 520.00, 21.00, 109.20, 629.20, 'Transferentzia', 'Ordaindua', '2026-11-18 11:00:00'),
(9,    NULL, 'F2026-G005', NULL,               'Erosketa', 'Osoa',          'Iberdrola Energia', '1T Jatetxea S.L.', 'Jatetxeko argindarra eta gas hornidura (Urria)', 680.00, 21.00, 142.80, 822.80, 'Helbideratua', 'Ordaindua', '2026-11-10 12:00:00');

INSERT INTO iritziak (bezeroa_id, tiket_zenbakia, balorazioa, testua) VALUES
(1, 'TK-20261117-0001', 5, 'Txuleta zoragarria eta zerbitzu bikaina! Seguru itzuliko garela.'),
(2, 'TK-20261117-0002', 4, 'Babarrun goxoak eta giro atsegina, baina postreetan aukera zabalagoa eskertuko litzateke.');
