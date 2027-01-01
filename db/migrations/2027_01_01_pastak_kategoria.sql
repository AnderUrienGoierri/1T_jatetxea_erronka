-- =====================================================================
-- MIGRAZIOA: 'Pastak' kategoria + hornitzailea + lehengaiak + 4 plater + errezetak
-- Idempotentea (behin baino gehiagotan exekuta daiteke segurtasunez)
-- =====================================================================
USE jatetxea_db;

-- 1. Platerak taulako kategoria ENUM-ari 'Pastak' gehitu
ALTER TABLE platerak
    MODIFY COLUMN kategoria ENUM(
        'Sarrerakoa', 'Lehena', 'Pastak', 'Bigarrena', 'Postrea',
        'Urak', 'Freskagarriak', 'Garagardoak', 'Sagardoak', 'Ardoak',
        'Kafeak', 'Infusioak', 'Likoreak', 'Konbinatuak', 'Koktailak'
    ) NOT NULL;

-- 2. Hornitzaile italiar berria (ID=10)
INSERT INTO hornitzaileak (id, izena, cif, produktu_mota, bez_ehunekoa, telefonoa, emaila, helbidea)
VALUES (10, 'Pastificio Toscano & Italia Artisauak S.L.', 'B20991122', 'Pasta Freskoak eta Gazta Italiarrak', 10.00, '943112210', 'ordini@pastificiotoscano.eus', 'Via Emilia 42 / Donostia Logistika')
ON DUPLICATE KEY UPDATE
    izena = VALUES(izena),
    produktu_mota = VALUES(produktu_mota),
    emaila = VALUES(emaila),
    helbidea = VALUES(helbidea);

-- 3. Lehengai berriak (10 osagai berri, hornitzaileei lotuta)
INSERT IGNORE INTO lehengaiak (izena, unitatea, uneko_stocka, gutxieneko_stocka, kostu_unitarioa, hornitzailea_id) VALUES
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

-- 4. 4 pasta plater berriak (ID 65..68 finkoak)
INSERT INTO platerak (id, izena, deskribapena, kategoria, prezioa, alergenoak, irudi_erreferentzia, aktibo, ezabatua) VALUES
(65, 'Tagliatelle freskoak onddo eta trufarekin', 'Etxean egindako tagliatelle freskoak, garaiko onddo salteatuak, Parmigiano Reggiano 24 hilabeteko krema eta trufa beltz olioa', 'Pastak', 16.50, 'Glutena, Arrautza, Laktosa', NULL, 1, 0),
(66, 'Spaghetti alla Carbonara tradizionala', 'Brontzezko moldean egindako spaghettiak, guanciale kurruskaria, baserriko gorringoa, Pecorino Romano eta piperbeltz ehoa', 'Pastak', 15.00, 'Glutena, Arrautza, Laktosa', NULL, 1, 0),
(67, 'Pappardelle txahal-masail ragu-arekin', 'Pappardelle zabalak, su motelean ardo beltzez gisaturiko Euskal Herriko txahal-masailen raguarekin eta gazta birrinduarekin', 'Pastak', 18.50, 'Glutena, Arrautza, Laktosa, Sulfitoak', NULL, 1, 0),
(68, 'Ravioli ricotta eta espinakekin', 'Artisau ravioliak ricotta krematsuz eta espinaka freskoz beteak, gurin txigortua, salbia hostoak eta intxaur xehatuak', 'Pastak', 16.00, 'Glutena, Arrautza, Laktosa, Fruitu lehorrak', NULL, 1, 0)
ON DUPLICATE KEY UPDATE
    izena = VALUES(izena),
    deskribapena = VALUES(deskribapena),
    kategoria = VALUES(kategoria),
    prezioa = VALUES(prezioa),
    alergenoak = VALUES(alergenoak),
    aktibo = 1,
    ezabatua = 0;

-- 5. Errezetak / Eskandalloak (plater_osagaiak)
INSERT IGNORE INTO plater_osagaiak (platera_id, lehengaia_id, kantitatea)
SELECT p.id, l.id, 0.160 FROM platerak p, lehengaiak l WHERE p.id = 65 AND l.izena = 'Tagliatelle Pasta Freskoa'
UNION ALL SELECT p.id, l.id, 0.080 FROM platerak p, lehengaiak l WHERE p.id = 65 AND l.izena = 'Boletus Onddoak'
UNION ALL SELECT p.id, l.id, 0.035 FROM platerak p, lehengaiak l WHERE p.id = 65 AND l.izena = 'Parmigiano Reggiano 24h'
UNION ALL SELECT p.id, l.id, 0.015 FROM platerak p, lehengaiak l WHERE p.id = 65 AND l.izena = 'Trufa Beltz Krema eta Olioa'
UNION ALL SELECT p.id, l.id, 0.150 FROM platerak p, lehengaiak l WHERE p.id = 66 AND l.izena = 'Spaghetti Brontze-Moldekoa'
UNION ALL SELECT p.id, l.id, 0.060 FROM platerak p, lehengaiak l WHERE p.id = 66 AND l.izena = 'Guanciale Erromatarra'
UNION ALL SELECT p.id, l.id, 0.050 FROM platerak p, lehengaiak l WHERE p.id = 66 AND l.izena = 'Arrautzak'
UNION ALL SELECT p.id, l.id, 0.035 FROM platerak p, lehengaiak l WHERE p.id = 66 AND l.izena = 'Pecorino Romano D.O.P.'
UNION ALL SELECT p.id, l.id, 0.160 FROM platerak p, lehengaiak l WHERE p.id = 67 AND l.izena = 'Pappardelle Pasta Freskoa'
UNION ALL SELECT p.id, l.id, 0.140 FROM platerak p, lehengaiak l WHERE p.id = 67 AND l.izena = 'Txahal-Masaila'
UNION ALL SELECT p.id, l.id, 0.040 FROM platerak p, lehengaiak l WHERE p.id = 67 AND l.izena = 'Tipula'
UNION ALL SELECT p.id, l.id, 0.030 FROM platerak p, lehengaiak l WHERE p.id = 67 AND l.izena = 'Parmigiano Reggiano 24h'
UNION ALL SELECT p.id, l.id, 0.180 FROM platerak p, lehengaiak l WHERE p.id = 68 AND l.izena = 'Ravioli Ricotta eta Espinaka'
UNION ALL SELECT p.id, l.id, 0.035 FROM platerak p, lehengaiak l WHERE p.id = 68 AND l.izena = 'Gurina eta Salbia Freskoa'
UNION ALL SELECT p.id, l.id, 0.025 FROM platerak p, lehengaiak l WHERE p.id = 68 AND l.izena = 'Parmigiano Reggiano 24h'
UNION ALL SELECT p.id, l.id, 0.015 FROM platerak p, lehengaiak l WHERE p.id = 68 AND l.izena = 'Intxaurrak';
