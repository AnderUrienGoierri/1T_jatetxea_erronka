# 1T Jatetxea Entornoa: Sistema Integratua, Docker Edukiontziak eta Sare Zentralita

Ongi etorri **1T Jatetxea Entornoa** biltegira. Karpeta nagusi honek jatetxearen sistema osoa kudeatzeko beharrezko Docker konfigurazioak, zerbitzu anitzeko orkestrazioa, sare zentralita eta 3 makina birtualen simulazio-ingurunea biltzen ditu.

---

## 1. Sistema Orokorraren Laburpena

Soluzio honek jatetxe baten behar teknologiko guztiak estaltzen ditu:
1. **Sare eta Zibersegurtasuna (4 Makina Birtual — Eskolako IP Bateratuak):**
   * **`Erronka-OPNsense` (`192.168.10.1` LAN / `192.168.20.1` DMZ):** Sare segmentazioa (WAN, LAN `intlan`, DMZ `intdmz`) eta Zero-Trust trafiko kontrola. WebGUI: `http://192.168.10.1:8443/` (SSH `:22`).
   * **`Erronka-WinServer2025` (`192.168.10.5`):** Barneko zerbitzari nagusia (Active Directory `jatetxea.local`, DNS, DHCP eta MySQL 8.4 `:3306` `skip-name-resolve`-rekin) eta IT kudeaketarako mahaigaineko lasterbideak.
   * **`Erronka-Ubuntu` DMZ (`192.168.20.5`):** Docker Compose edukiontziak: ASP.NET Core REST API (`:5050`), Web publikoa (`:80`), phpMyAdmin (`:8081`), Adminer (`:8082`), Odoo 17 ERP (`:8069`) eta SSH (`:22`).
   * **`Erronka-Windows11-Pro` (`192.168.10.10`):** Bezeroen aplikazioak (TPV, JavaFX, nabigatzailea) eta IT administratzaileentzako OPNsense WebGUI/SSH zein Ubuntu DMZ SSH lasterbideak.
2. **Docker Edukiontzien Ekosistema:**
   * Aplikazio bakoitzak bere edukiontzi independentea du, banaka aztertu eta kontrolatzeko.
3. **Sare Zentralita Dinamikoa (`switch-env.ps1`):**
   * WiFi sare ezberdinetan (Goierri Eskolan, Tolosako etxean, etxean edo lokalean) aplikazio bezero guztiak klik bakarrean birbideratzeko automatizazioa.
4. **Bezero Anitzeko Interfazeak:**
   * C# Desktop TPV (Kutxak eta barra).
   * JavaFX Desktop KDS / BDS / Biltegia (Sukaldea eta stocka).
   * Flutter Zerbitzaria (Mugikorrak eta tabletak).
   * Flutter Bezeroa (Erreserbak eta eskaerak).
   * Android TV Sukaldea (KDS telebista adimendunaren pantaila).
   * Odoo 17 ERP (Erabiltzaileen baimenak, fitxaketak eta bajak).

---

## 2. Direktorioen Egitura

```text
1T_Jatetxea_Entornoa/
├── docker/
│   ├── api/             # ASP.NET Core (.NET 10) REST API Dockerfile
│   ├── web/             # PHP 8.2 Apache Dockerfile
│   ├── db/              # MySQL 8.0 Datu-base Dockerfile
│   ├── odoo/            # Odoo 17 Community eta konfigurazioa (odoo.conf)
│   ├── chat/            # Barne Txat Zerbitzaria (Node.js / Socket.IO)
│   └── sukaldea_tv/     # Sukaldeko Android TVrako KDS panela (Nginx)
├── config/
│   └── environments.json # Sare profilak (localhost, tolosako_etxea, eskola, etxean, vbox)
├── scripts/
│   ├── switch-env.ps1          # WiFi sareen zentralita automatikoa
│   ├── start-all.ps1           # Docker edukiontzi guztiak abiaraztea
│   ├── stop-all.ps1            # Edukiontzi guztiak gelditzea
│   └── test-connectivity.ps1   # Zerbitzuen osasuna egiaztatzea
├── doc/
│   ├── 01_arkitektura_eta_makina_birtualak.md
│   ├── 02_docker_ekosistema_eta_edukiontziak.md
│   ├── 03_wifi_sareak_eta_zentralita.md
│   └── 04_bezeroen_konexio_gida.md
├── docker-compose.yml              # Tokiko simulazio osoa (7 edukiontzi)
├── docker-compose.vbox-windows.yml # Windows Server VMrako Docker fitxategia
├── docker-compose.vbox-ubuntu.yml  # Ubuntu DMZ VMrako Docker fitxategia
└── README.md
```

---

## 3. Abio Azkarreko Gida

### 1. Sare Profila Hautatzea (Zentralita)
Uneko WiFi sarera egokitzeko, exekutatu:

```powershell
.\scripts\switch-env.ps1
```
Aukeratu zure uneko kokapena (adibidez: `tolosako_etxea`, `eskola` edo `localhost`).

#### VirtualBox profila eramangarrian

Makina birtualak martxan daudela, hautatu `vbox_erronka` edo exekutatu:

```powershell
.\scripts\switch-env.ps1 -TargetProfile vbox_erronka
```

Profil horretan C# TPVk eta JavaFX bezeroek Ubuntuko APIa erabiltzen dute,
`http://127.0.0.1:5051/api/v1` helbidean. Weba
`http://127.0.0.1:8088/` helbidean dago. Helbide horiek eramangarrian
bakarrik daude eskuragarri; ez dute weba beste gailu batzuetara zabaltzen.
IT panelaren aplikazioen atalak URL horiek erabiltzen ditu profil honetan;
hasierako Docker zerbitzuen ikuspegia, berriz, tokiko Docker atakei dagokie.

Komandera Android telefonoaren Wi-Fi probarako, Windowsen portu-birbidalketa
bat dago `10.100.30.127:5051` helbidetik `127.0.0.1:5051` helbidera.
Suebaki-arauak `10.100.30.126` telefonoaren IPa eta sare pribatuaren profila
bakarrik baimentzen ditu. Telefonoan APIaren helbidea
`http://10.100.30.127:5051/api/v1/` da. IPak edo Wi-Fi sarea aldatuz gero,
birbidalketa eta suebaki-araua egokitu behar dira; ez dute weba zabaltzen.

JavaFX abiarazleek hautatutako profilaren `api.properties` irakurtzen dute.
`API_BASE_URL` ingurune-aldagaia aurrez ezarrita badago, hark du lehentasuna.
TPVren `appsettings.json` aldatzean, berreraiki proiektua aplikazioaren
irteerako konfigurazioa eguneratzeko.

Android Studio emuladoreko Android TV aplikazioaren helbidea
`http://10.0.2.2:5051/api/v1/` da. Aurrez aplikazioan gordetako zerbitzari
helbideak lehenetsia ordezkatzen du: beharrezkoa bada, aplikazioaren
zerbitzari-ezarpenetan hosta `10.0.2.2` eta ataka `5051` jarri.
Eskolako telebista fisikoan, berriz, eskolako APIaren benetako hosta eta
ataka konfiguratu behar dira; `10.0.2.2` emuladorearentzat soilik da.
Eskolako konexioa ez da oraindik bertan egiaztatu.

### 2. Docker Zerbitzu Guztiak Abiaraztea
Garatzailearen ordenagailuan edukiontzi guztiak altxatzeko:

```powershell
.\scripts\start-all.ps1
```

### 3. Zerbitzuen Osasuna Egiaztatzea
Zerbitzu guztiak erantzuten ari direla egiaztatzeko:

```powershell
.\scripts\test-connectivity.ps1
```

---

## 4. Portuen eta Sarbide-Puntuen Erreferentzia

| Zerbitzua | Portua | Helbidea (Localhost) | Helbidea (Sare Lokalean) |
| :--- | :--- | :--- | :--- |
| **MySQL Datu-Basea** | `3308` | `localhost:3308` | `<IP>:3308` |
| **Admin IT Zentrala** | `5000` | `http://localhost:5000/` | `http://<IP>:5000/` |
| **ASP.NET Core REST API** | `5050` (ostalaria) / `5000` (Docker barrukoa) | `http://localhost:5050/api/v1` | `http://<IP>:5050/api/v1` |
| **Web PHP Publikoa** | `8085` | `http://localhost:8085` | `http://<IP>:8085` |
| **Barne Txat Zerbitzaria** | `3001` | `http://localhost:3001` | `http://<IP>:3001` |
| **Sukaldea KDS Android TV** | `8086` | `http://localhost:8086` | `http://<IP>:8086` |
| **Odoo 17 ERP (Kudeaketa)** | `8069` | `http://localhost:8069` | `http://<IP>:8069` |

**Ez nahastu portuak:** 5000 Admin IT Zentrala da beti tokiko ostalarian. REST APIaren ostalariko ataka 5050 da; Compose-k `5050:5000` mapatzen du (ezkerrekoa ostalaria, eskuinekoa edukiontzia).
