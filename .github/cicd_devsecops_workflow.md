# CI/CD eta DevSecOps Lan-Fluxuaren Dokumentazioa

Dokumentu honek **1T Jatetxea Kudeaketa Sistema Integralerako** GitHub Actions bidezko etengabeko integrazioa (CI), segurtasun-egiaztapenak (DevSecOps) eta kode-kalitatearen kontrol automatizatuak zehazten ditu.

---

## 1. Lan-Fluxuaren Arkitektura Orokorra

CI pipeline-a `.github/workflows/ci.yml` fitxategian definituta dago eta automatikoki exekutatzen da:

- `main` adarrera egindako `push` bakoitzean.
- `main` adarrera bideratutako edozein `pull_request`-etan.

Komit berriak jarraian igortzen badira, konkurrentzia-taldeek (`concurrency`) aurreko exekuzio erredundanteak automatikoki bertan behera uzten dituzte baliabideak optimizatzeko.

```text
Commit / Pull Request
   |
   +-- 1. validate-secrets-and-commits (Linux)
   |     +-- Regex sekretu-eskaneatzea (git grep bidez)
   |     +-- Azken 10 komit-mezuetan zero emoji egiaztapena
   |
   +-- 2. backend-api-check (.NET 10, Linux)
   |     +-- REST API (01_aplikazioak/api/backend_rest_api_csharp) konpilazioa
   |
   +-- 3. admin-it-zentrala-check (.NET 10, Linux)
   |     +-- Jatetxea.AdminZentrala konpilazioa eta wwwroot/index.html egiaztapena
   |
   +-- 4. admin-it-zentrala-rust-check (Rust, Windows)
   |     +-- cargo check admin_IT_zentrala_rust proiektuan
   |
   +-- 5. txatzerb-check (.NET 8, Linux)
   |     +-- TxatZerb (etorkizuneko WIP) konpilazioa
   |
   +-- 6. admin-javafx-check (Temurin JDK 21, Linux)
   |     +-- TxatAplikazioa install + admin_desktop_java Maven probak (xvfb)
   |
   +-- 7. desktop-csharp-check (.NET 10, Windows)
   |     +-- C# WinForms TPV konpilazioa
   |
   +-- 8. javafx-kds-check (Temurin JDK 21, Linux)
   |     +-- FXML XML sintaxi balidazioa + multi-modulu Maven compile/test-compile
   |
   +-- 9. web-php-check (PHP 8.4, Linux)
   |     +-- php -l fitxategi guztietan
   |
   +-- 10. docker-compose-check (Linux)
         +-- docker compose config -q (docker-compose.yml eta docker-compose.dmz.yml)
```

---

## 2. DevSecOps eta Segurtasun Jarraibideak

### 2.1 Zero Secret Leakage (Isilpeko Datuen Isurketarik Ez)

1. **Datu-baseko pasahitzak eta kredentzialak:**
   - Erabat debekatuta dago MySQL pasahitzak, JWT gakoak, OPNsense/SSH kredentzialak edo API tokenak Git-era igotzea.
   - Ezarpen guztiak ingurune-aldagaien bidez (`.env.example` txantiloia jarraituz) kudeatu behar dira.
2. **Sekretu-eskaneatze automatikoa:**
   - CI-ak `git grep -EIi` erabiltzen du gako pribatuak, pasahitz gogorrak eta konexio-kate arriskutsuak blokeatzeko.

### 2.2 Sare eta Isolamendu Arkitektura (Least Privilege)

- **VLAN 10 (LAN Pribatua):** Windows Server 2025 (`192.168.10.5`: AD / DNS / DHCP / MySQL 8.4 `:3306`), Windows 11 Pro (`192.168.10.10`), TPV eta JavaFX bezeroak.
- **VLAN 20 (DMZ):** Ubuntu Server (`192.168.20.5`: REST API `:5050`, Web PHP 8.4 `:80`, Java NDJSON Txat `:5555`, Odoo 17 `:8070`), Linksys Wi-Fi AP (`192.168.20.2`).
- **OPNsense (`192.168.10.1` `re0` LAN / `192.168.20.1` `re1` DMZ / `192.168.115.159` WAN):** DMZ -> LAN `TCP 3306` salbuespen bakarrarekin.
- Web PHP aplikazioak ez dauka inoiz sarbide zuzenik MySQL datu-basera; REST API bidez soilik komunikatzen da.

---

## 3. Komit eta Garapen Estandarrak

1. **Conventional Commits:** `mota(esparrua): deskribapena` formatua (`feat`, `fix`, `refactor`, `docs`, `style`, `test`, `ci`, `chore`).
2. **Zero Emoji:** Kodean, iruzkinetan, dokumentazioan, komit-mezuetan eta PR tituluetan ez da onartzen inolako emojirik.
3. **Commit Atomikoak:** Pantaila edo funtzionalitate bakoitzeko komit atomiko bakar bat egiten da, probatu eta egiaztatu ondoren.
