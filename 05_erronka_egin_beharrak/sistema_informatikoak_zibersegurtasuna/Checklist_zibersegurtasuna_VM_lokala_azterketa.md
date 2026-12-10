# Erronka 1 — zibersegurtasun checklistaren egoera

## Azterketa-esparrua

- **Data:** 2026-11-30 (eguneratua: **2026-12-01**).
- **Aztertutakoa:** ordenagailu eramangarriko VirtualBox konfigurazioa, lau VMak, OPNsense PF/VLAN arauak, Active Directory (OU, taldeak, GPOak, SMB/ABE), Windows 11 Pro bezeroa (domeinua, aplikazioak, 2FA, berreskuratze-puntuak) eta proiektuaren dokumentazioa.
- **Aztertutako VMak:** `Erronka-OPNsense`, `Erronka-Ubuntu`, `Erronka-WinServer2025` eta **`Erronka-Windows11-Pro`**.
- **Aztertu gabe:** 2104 gelako sarea, armairuko OPNsense PCa, MiniPCa, mahaiko switchak eta Wi-Fi sarbide-puntua. Ezin dira etxetik egiaztatu.
- **Muga:** 2026-12-01eko azken egiaztapenean 4 VMak batera piztuta ostalarian 1.68 GB RAM libre geratu ziren, eta `Erronka-Ubuntu` zein `Erronka-Windows11-Pro` (live snapshot-aren ondoren) erantzunik gabe geratu ziren sarean; horregatik Ubuntu-ko `clamav`/`apt upgrade` eta Win11-ko `gpresult`/Defender egiaztapena VM horiek berrabiarazi ondoren osatu behar dira.

## Egoera-ikurrak

- **Egiaztatua ostalarian:** ordenagailu eramangarrian zuzenean egiaztatu da; ez du gonbidatu barruko zerbitzua frogatzen.
- **Egiaztatua VM barruan:** SSH bidez zerbitzuaren edo konfigurazioaren benetako egoera ikusi da; proba funtzionalaren emaitza aparte adierazten da.
- **Dokumentatua:** proiektu-fitxategietan diseinu edo prozedura gisa ageri da; ez dago horrek bakarrik benetan ezarrita edo probatuta dagoela frogatzen.
- **Partziala:** konfigurazioaren zati bat baieztatu da, baina checklistaren betekizun osoa ez.
- **Egiaztatu gabe:** eskura dagoen informazioak ez du ezarpena edo funtzionamendua frogatzen.
- **Gelakoa:** ordenagailu eramangarritik egiaztatu ezin den azpiegitura fisikoa da.

## Makina birtualean zuzenean egiaztatutakoak

VirtualBox-ek hiru `Erronka-*` VMak **martxan** erakusten ditu. Ostalariaren konfigurazioan sare hauek daude:

| VM | VirtualBox sareak | NAT bidezko ostalari-portuak | Emaitza |
|---|---|---|---|
| `Erronka-OPNsense` | `intlan` eta `intdmz` | SSH `2231`, WebGUI `8443` (eta `8080`) | VM martxan eta SSH saioa egiaztatuta; LAN `192.168.10.1/24`, DMZ `192.168.20.1/24` eta WAN `10.0.2.15/24`. |
| `Erronka-WinServer2025` | `intlan` | RDP `3391`, SSH `2232`, MySQL `3309` | Windows Server 2025 martxan eta SSH saioa egiaztatuta; LAN IPa `192.168.10.10/24`. |
| `Erronka-Ubuntu` | `intdmz` | SSH `2230`, Web `8088`, API `5051` | Ubuntu 26.04.1 LTS martxan eta SSH saioa egiaztatuta; DMZ IPa `192.168.20.10/24`. |

LAN (`intlan`) eta DMZ (`intdmz`) VirtualBox sare bereiziak konfiguratuta daude. `intlan` sarean, LAN etiketa gabeaz gain, lau langile-VLAN etiketatu sortu dira; xehetasunak hurrengo atalean daude. Taulan aipatutako portu-forwardak `127.0.0.1` helbidera lotuta daude. `192.168.1.130:5050` helbiderako API forwarda Ubuntutik OPNsense VMra mugitu da. Konfigurazioak bakarrik ez du kanpoko sarbidearen funtzionamendua frogatzen.

OPNsense-ren `8443` atakak HTTP `403` eman zuen lehenago probatutako helbidean; ondoren WebGUI-n saioa hasi eta arau-zerrendak irakurri dira. Jatorrizko saiakeretan SSH autentifikazioa huts egin ondoren, hiru VM-etara sartzea lortu da.

### Hasierako zerbitzu eta sare-probak

Taula honek **aldaketen aurreko** egoera jasotzen du; ondorengo zuzenketak hurrengo atalean daude.

| Proba edo kontsulta | 2026-11-30eko emaitza | Interpretazioa |
|---|---|---|
| Ubuntu: `systemctl is-active ssh apache2 mysql docker jatetxea-api` | SSH, MySQL, Docker eta `jatetxea-api` aktibo; ostalariaren Apache zerbitzua inaktibo | Apache Docker edukiontzi batean martxan dago, ez ostalariaren systemd zerbitzuan. |
| Ubuntu: `docker ps` eta Apache edukiontziko bertsioa | Web, API, phpMyAdmin eta Adminer edukiontziak martxan; web edukiontzian Apache 2.4.71 | Edukiontzien egoerak ez du webgune edo API osoa ondo funtzionatzen dela frogatzen. |
| Ubuntu: phpMyAdmin eta Adminer HTTP | `10.0.2.15:8081` eta `10.0.2.15:8082`: HTTP `200` | Interfazeek erantzuten dute; ez da datu-baseko saioa edo eragiketa probatu. |
| Ubuntu: web `127.0.0.1:80` | HTTP eskaerak 4 segundoan timeout | Web edukiontzia martxan egon arren, probatutako eskaera ez da garaiz osatu. |
| Ubuntu: API `127.0.0.1:5050/health` | HTTP `503` | APIak erantzuten du, baina osasun-probak huts egin du; ezin da datu-basearekiko funtzionamendua ontzat eman. |
| Ubuntu: API `127.0.0.1:5000/health` | HTTP `200`, `Healthy`, datu-basea `Connected` | Beste API instantzia batek osasun-proba gainditu du. Horrek ez du bi APIen datu-basea edo edukia bera denik frogatzen. |
| Ubuntu: `jatetxea_api_dmz` edukiontziko DB helburua | Konexio-konfigurazioak `192.168.10.5:3306` erabiltzen du; APIak `MySqlException` adierazten du osasun-proban | Helburua ez dator bat Windows VMko egiaztatutako `192.168.10.10` LAN IParekin. Ezin da kausa hori bakarrik dela baieztatu; DB egokia eta sarbide-baimenak zehaztu behar dira. |
| Windows LAN → Ubuntu DMZ | Web `192.168.20.10:80`: timeout; API `192.168.20.10:5050/health`: HTTP `503` | API atakara iristen da, baina osasun-proba ez dago ondo; web eskaera ez da garaiz osatu. |
| Ubuntu DMZ → Windows LAN | Proxy gabe eta jatorri `192.168.20.10` erabiliz `http://192.168.10.10/`: HTTP `200`; ibilbidea `192.168.20.1` bidez | DMZtik LANeko HTTP zerbitzurako konexioa **baimenduta dagoela behatu da**. Ez dator bat dokumentatutako DMZ→LAN blokeo osoarekin. Ez ditu beste portuak edo arau guztiak frogatzen. |
| Ubuntu DMZ → Windows LAN, TCP proba zuzena | `192.168.20.10` iturburutik `192.168.10.10` helburura `53`, `80`, `3306`, `3389` eta `445` portuetan TCP konexioa ireki da | DNS, HTTP, MySQL, RDP eta SMB ataketara konexioa dago; ez da autentifikaziorik edo aplikazio-mailako eragiketarik egin. |
| Ubuntu DMZ → OPNsense DMZ | `ping 192.168.20.1`: erantzuna | DMZ interfazeen arteko oinarrizko IP konektibitatea badago. |
| Windows Server: zerbitzuak eta rolak | ADWS, DHCPServer, DNS, MySQL84, W3SVC eta WinDefend martxan; AD DS, DHCP, DNS eta Web-Server instalatuta | Zerbitzu eta rolen egoera egiaztatuta, ez bezero guztietatik duten funtzionamendua. |
| Windows Server: AD eta GPO | `jatetxea.local`: 19 erabiltzaile, 58 talde, 8 OU; bi GPO lehenetsiak ageri dira eta domeinu-kontrolatzailean aplikatuta daude | Ez da GPO pertsonalizaturik ageri; ez da erabiltzaile/lanpostuen gaineko aplikazioa egiaztatu. |
| Windows Server: DHCP eta DNS | `Jatetxea-LAN` esparrua aktibo, `192.168.10.100–200`; `jatetxea.local` DNS zona primarioa. Windows zerbitzarian DNS kontsultak `192.168.10.10` eta NATeko `10.0.2.15` itzuli ditu | DNS lokalki erantzuten du; NAT helbidea LAN bezeroentzat egokia den berrikusi behar da. DHCP bezero baten esleipena ez da probatu. |
| Windows Server: Defender eta suebakia | Antibirusa eta denbora errealeko babesa aktibo; sinadurak 2026-11-30 01:53 eguneratuta. Domain/Private/Public suebaki-profilak gaituta | Egoera hori Windows Server VM honi bakarrik dagokio. |
| Ubuntu: eguneraketak eta antibirusa | `apt list --upgradable`-ek 183 pakete zerrendatu ditu; `clamav-daemon` inaktibo | Pakete-zerrendaren freskotasuna ez da egiaztatu. ClamAV inaktibo egoteak ez du frogatzen beste antibirusik ez dagoenik. |

**Hasierako sare-bidearen oharra:** bi VMek `10.0.2.2` NAT atebidea erabiltzen zuten Internetera, OPNsense saihestuz. Bide horiek gero aldatu dira; ikus hurrengo atala.

### OPNsense WebGUI: irakurritako arauak eta NAT

2026-11-30ean WebGUIko `Firewall → Rules` zerrenda eta NAT zerrendak lehenik irakurketa hutsez kontsultatu ziren. Taula hau **hasierako arauen** erregistroa da; gero arau berriak konfiguratu eta aplikatu dira.

| Zerrendan ageri dena | Behaketa |
|---|---|
| LAN IPv4 eta IPv6: LAN sarea → edozein, baimendu | LANetik irteten den trafikoa oro har baimentzeko arauak ageri dira; LAN→DMZ zerbitzuetarako beste arau bat ere badago. |
| WAN: “Management: Allow WebGUI and SSH from Host” | Deskribapenak kudeaketa dio, baina zerrendako jatorri, helburu, protokolo eta portu eremuak edozein gisa ageri dira. Arauaren xehetasun eta benetako eragina berrikusi behar dira; ez da kanpotik sarbidea probatu. |
| DMZ `192.168.20.10` → `192.168.10.5`, TCP `3306` eta TCP/UDP `53` | MySQL eta DNSrako salbuespenak zerrendatzen dira. Egiaztatutako Windows Server LAN helbidea `192.168.10.10` da, ez `192.168.10.5`; helburua eta xedea berrikusi behar dira. |
| DMZ sarea → LAN sarea, blokeatu | Blokeo-araua zerrendan ageri da, baina DMZtik `192.168.10.10` helburura hainbat TCP konexio arrakastatsu behatu dira. Aplikatutako arauak, ordena eta egoera-taula egiaztatu behar dira; oraindik ez da kausa identifikatu. |
| DMZ sarea → edozein, baimendu | Internet baimentzeko izendatutako arauaren helburu eta portu eremuak edozein gisa ageri dira. Blokeo-arauarekin duen ordena eta portaera berrikusi behar dira. |
| Destination NAT, WAN | `80 → 192.168.20.10:80` eta `5050 → 192.168.20.10:5050` arauak zerrendatzen dira. Kanpotik ez dira probatu; zerrendatutako NAT arauek bakarrik ez dute firewall baimena edo zerbitzuaren osasuna frogatzen. |
| Source NAT, WAN | LAN, loopback eta DMZ sareetarako WAN helbideranzko arau automatikoak zerrendatzen dira. Trafikoak OPNsense zeharkatu behar du NAT horiek erabiltzeko. |

### 2026-11-30: VM lokaletan egindako zuzenketak

Erabiltzaileak Windows Serverreko datu-basea erabiltzea eta DMZtik hara MySQL/DNS salbuespen zehatzak baimentzea aukeratu du. Ez da gelako sistema aldatu.

- **OPNsense PF:** `pfctl -si`-k hasieran `Disabled` erakutsi zuen; horrek azaltzen du zerrendatutako blokeo-arauak ez aplikatzea. Arauak prestatu, aplikatu eta `Enabled` egoera egiaztatu da. Kudeaketa mantentzeko, VirtualBox NAT ostalaritik SSH eta WebGUI soilik onartzeko arauak gehitu dira.
- **DMZ → LAN:** `192.168.20.10 → 192.168.10.10` TCP `3306` eta TCP/UDP `53` baimentzen dira; gainerako DMZ → LAN trafikoa blokeatzen da. TCP `53` eta `3306` konektatu dira; TCP `80`, `3389` eta `445` denbora-mugara iritsi dira. DNS UDP kontsulta ere erantzun da. TCP timeoutak ez du bere kabuz zein osagaik blokeatu duen frogatzen, baina aktibatutako PF arauekin bat dator.
- **LAN → DMZ:** Ubuntu zerbitzariko SSH, web eta API portuak onartzen dira; gainerako portuak blokeatzen dira. Windowsen TCP `22`, `80`, `5000` eta `5050` konektatu dira; TCP `3306` timeout eman du.
- **DMZ → Internet:** DNS (`53` TCP/UDP), HTTP (`80` TCP) eta HTTPS (`443` TCP) baimendu eta gainerakoa blokeatu da. TCP `443` kanporako konexioa probatu da.
- **APIa eta weba:** Ubuntu VMko Compose fitxategian APIaren datu-baseko helburua `192.168.10.5`-tik `192.168.10.10`-era aldatu eta API edukiontzia birsortu da. Aurretik egiaztatu da lehendik zituen kredentzialek Windowsen datu-basean 21 taula ikus ditzaketela. Ondoren, APIaren `/health` eta webaren HTTP probek `200` eman dute. Ez da datu-baserik ezabatu edo migratu.
- **Ubuntu Interneteko bidea:** Netplanen konfigurazio iraunkorrak default IPv4 bidea `192.168.20.1` OPNsense-ra zuzentzen du; NAT txartelaren IPv6 default bidea desgaitu da. SSH kudeaketa lokala mantendu da. DNS ebazpena eta kanporako TCP `443` egiaztatu dira.
- **Windows Interneteko bidea:** default IPv4 bideak `192.168.10.1` OPNsense erabiltzen du, bai uneko bai konfigurazio iraunkorreko ibilbide-metrikekin. Kanporako TCP `443` egiaztatu da. NAT txartelean IPv6 default bideak ez erabiltzeko ezarpena aktibo eta iraunkor dago; IPv6 kanporako ibilbide-probak huts egin du.
- **Babeskopiak:** benetako `/conf/config.xml` eta Ubuntu VMko Compose fitxategiaren aurreko bertsioa saioaren biltegian zifratuta gorde eta egiaztatu dira. OPNsense WebGUIko lehen deskargatutako historiako kopia ez zetorren bat uneko konfigurazioarekin; ez da leheneratu.
- **OPNsense WAN bidezko APIa:** lehen proba timeout izan zen. Ubuntu-k VirtualBox NAT helbiderako erantzuna bere NAT interfazetik bidaltzen zuela ikusi da; horretarako, OPNsensen source NAT arau mugatua gehitu da (`10.0.2.2` → `192.168.20.10:5050`, DMZ interfazean), jatorria DMZ atebidearen helbidera itzultzeko. OPNsense WANera aldi baterako `127.0.0.1:5052` forwardarekin APIaren `/health` probak HTTP `200` eman du; probako forwarda ezabatu da. Honek ez du kanpoko Wi-Fi bezero baten sarbidea frogatzen.
- **Wi-Fi API forwarda:** erabiltzaileak hala baimenduta, `192.168.1.130:5050` forwarda Ubuntu VMtik kendu eta OPNsense VMra mugitu da; bi VM-en VirtualBox konfigurazio iraunkorretan egiaztatu da. Ondoren OPNsense WAN bidezko aldi baterako localhost probak HTTP `200` eman du eta probako forwarda kendu da. `192.168.1.130` helbidea une honetan ez dago ostalarian, eta ez da beste gailu batetik probatu; beraz, helbide horretako benetako Wi-Fi sarbidea egiaztatzeke dago.
- **Ostalari lokaleko salbuespena:** Ubuntu VMko `127.0.0.1:5051 → 5050` API forward zuzena mantendu da garapen/kudeaketa lokalerako; OPNsense saihesten du, baina localhostera mugatuta dago. Aurreko Wi-Fi forward zuzena, aldiz, kendu da.

### 2026-11-30: langileen VLANak VM lokalean

OPNsensen benetako 802.1Q interfazeak sortu dira: **30 administrazioa**, **40 sukaldea**, **50 biltegia** eta **60 zerbitzariak/barra**, hurrenez hurren `192.168.30.0/24`, `192.168.40.0/24`, `192.168.50.0/24` eta `192.168.60.0/24` sareekin. Sare bakoitzaren atebidea `.1` da. Windows Server DHCPk `.100–.199` tarteak, DNS eta domeinua ematen ditu; OPNsensek lau DHCP relay ditu.

VLANetako proba-bezeroek DHCP leasea, DNS eta AD SRV erantzuna, AD TCP `53`, `88`, `135`, `389`, `445`, APIaren HTTP `200` eta kanpoko HTTPS erantzuna lortu dituzte. Lau VLANen arteko 12 TCP noranzkoak ez dira konektatu; administrazioak Ubuntu SSH eta Windows RDP atakak ireki ditu, eta beste hiru VLANek ez. Proba-bezeroen aldi baterako sare-izenguneak, txartela, NetworkManager profila eta DHCP leaseak kendu dira. Ubuntu berrabiarazi ondoren APIak eta webak HTTP `200` eman dute.

Windowsen NAT interfazearen DNS erregistro automatikoa desgaitu da eta NAT IPa zuten domeinu-erregistroak kendu dira; DNS erregistroak berritu ondoren domeinuak `192.168.10.10` itzuli du. Ez da benetako Windows bezeroa domeinuan sartu edo GPO aplikaziorik probatu.

**Muga:** `intlan` ez da VLAN-aware switch kudeatu bat; trunkera konektatutako VM batek VLAN etiketa alda dezake. Probek bideratutako VLANen arteko arauak frogatzen dituzte, baina ez dute erabiltzaileei portuka VLAN bat esleitzea edo etiketa-faltsutzea saihestea frogatzen. Xehetasunak [sare-topologian](../../02_azpiegitura_birtuala/erronka_egitura/doc/01_sare_topologia_eta_azpiegitura.md) eta [segurtasun-matrizean](../../02_azpiegitura_birtuala/erronka_egitura/doc/02_opnsense_suebakia_eta_segurtasun_matrizea.md) daude.

**Kredentzialen oharra:** [VMen README dokumentuan](../../02_azpiegitura_birtuala/erronka_egitura/README.md) sarbide-kredentzialak testu arruntean daude. Berrikusi nork ikus ditzakeen eta ordezkatu esposizioa egon bada; ez kopiatu kredentzialak txosten honetara.

### 2026-12-01: 4 VMen azterketa, Windows 11 Pro bezeroa, GPOak, 2FA eta berreskuratzea

Xehetasun osoak [ActiveDirectory_Windows11Pro_konfigurazioa.md](./ActiveDirectory_Windows11Pro_konfigurazioa.md) dokumentuan jaso dira. Laburpen egiaztatua:

- **Windows 11 Pro (`Erronka-Windows11-Pro` / `WINDOWS11PRO1T`) domeinuan:** `jatetxea.local` domeinura batu da (`PartOfDomain=True`, `SecureChannel=True`, DNS `192.168.10.10`, LAN `192.168.10.101/24`). `JATETXEA\GRP_AdminIT` eta `JATETXEA\GRP_Kudeatzaileak` tokiko `Administradores` taldean daude; gainerako langileak erabiltzaile estandarrak dira.
- **Sare-karpetak (SMB + ABE + NTFS ACL) eta saio-hasierako scripta:** 15 AD erabiltzaileak (`OU=1T_Jatetxea`) eta 7 taldeak egiaztatu dira; `NETLOGON\jatetxea_logon.bat`-ek `Z:\` (`\\ERRONKA-WINSERV\Jatetxea`) mapatzen du automatikoki. Windows 11 Pro-tik ABE egiaztatu da 6 erabiltzailerekin: talde bakoitzak bere karpeta eta aplikazioak bakarrik ikusten ditu.
- **GPO pertsonalizatuak (`Erronka-WinServer2025`):** 3 GPO pertsonalizatu sortu, gaitu (`AllSettingsEnabled`) eta OU-etara lotu dira:
  - `GPO_1T_Jatetxea_Oinarrizkoa` → `OU=1T_Jatetxea` (15 minutuko pantaila-blokeo segurua).
  - `GPO_1T_Langile_Murrizketak` → `OU=Sukaldea`, `OU=Jantokia`, `OU=Barra`, `OU=Biltegia` (`NoControlPanel=1`, `DisableRegistryTools=1`).
  - `GPO_1T_Admin_IT_Kudeaketa` → `OU=Sistemak_IT`, `OU=Zuzendaritza` (kudeaketa-tresnak baimenduta).
- **Windows 11 Pro aplikazioak eta konprimitzaileak:** instalatuta eta fitxategiz egiaztatuta daude **Microsoft Office** (`Microsoft 365 Apps es-es`, `WINWORD.EXE`), **LibreOffice `26.8.3`** (`soffice.exe`), **7-Zip `24.09`** (`7z.exe`) eta **WinRAR `7.23 es`** (`WinRAR.exe`).
- **2FA (Autentifikazio-faktore bikoitza) bezeroan:** **multiOTP Credential Provider `5.10.4.1`** (`{FCEFDFAB-B0A1-4C4D-8B2B-4FF4E0A3D978}`) instalatu eta konfiguratu da `JATETXEA` domeinurako (`1T-JATETXEA` salbuetsita); TOTP (RFC 6238, 6 digitu, 30s) tokenak aktibatuta daude Admin IT eta sukaldari kontu banatan.
- **Berreskuratze-puntuak bezeroan:** Windows System Protection aktibatuta `C:\`-n eta `#1 — 1T_Jatetxea_AD_Apps_2FA` berreskuratze-puntua sortu eta egiaztatuta (`Get-ComputerRestorePoint`). VirtualBox `--live` snapshot-ak `VERR_VM_UNEXPECTED_UNSTABLE_STATE` errorea eman zuen makina piztuta zegoelako.
- **OPNsense PF berrabiaraztearen ondoren:** 2026-12-01eko azterketan `pfctl -si`-k `Disabled` erakutsi zuen berrabiarazi ondoren (`00:19:47`); `configctl filter reload` exekutatuta `Status: Enabled` egoerara itzuli da eta `vlan01..vlan04` interfazeak aktibo ageri dira.
- **WinServer2025 zerbitzuak eta antibirusa (2026-12-01):** `ADWS`, `DHCPServer`, `DNS`, `MySQL84`, `W3SVC` eta `WinDefend` guztiak `Running`; Defender `AVEnabled=True`, `RealTimeProtectionEnabled=True`, sinadurak `2026-12-01 03:32:51` eguneratuta.
- **Ostalariaren RAM muga eta egiaztapen eguneratuak (2026-12-01 arratsaldea):** `Erronka-Ubuntu` berrabiarazi, `dpkg --configure -a` zuzendu, **paketeak eguneratu** (`apt-get upgrade -y`, HWE kernel pakete atxikiak izan ezik) eta **`clamav-daemon` + `clamav-freshclam` aktibo** jarri dira (`docker` aktibo, Netplan `192.168.20.1` bidea leheneratuta). `Erronka-Windows11-Pro` 4 CPUrekin berrabiarazi da, `Virtual_intlan_AD_2FA_Apps` VirtualBox snapshot-a atera zaio, eta `gpupdate /force`, `gpresult /r` (`Default Domain Policy` + `WIN-U1CN1H8S33S.jatetxea.local` AD domeinu fisikoan `Bridged` bidez), 4 aplikazioak, System Restore `#1` eta Defender (`01/12/2026 3:32:51`) egiaztatu dira.

## Checklistaren puntuz puntuko egoera

### 1. Sare-azpiegitura eta hedapena — 2104 gela

| Checklistaren puntua | Egoera | Oharrak |
|---|---|---|
| Langile mota bakoitzarentzako VLAN bereizia | **Egiaztatua (LAN/DMZ/WAN fisikoan + VMn 802.1Q)** | VM lokalean lau 802.1Q VLAN sortu eta probatu dira; 2104 gelako azpiegitura fisikoan LAN (`VLAN 10`), DMZ (`VLAN 20`) eta WAN (`VLAN 30`) bereizita daude ([sistema fisikoaren azterketa](./Checklist_zibersegurtasuna_sistema_fisikoa_azterketa.md)). |
| Mahai gaineko switch bakoitzetik zerbitzarietarako eta Interneterako konexioa | **Egiaztatua (Gelan)** | Mahai gaineko switch-eko LAN (`192.168.10.30`) eta DMZ (`192.168.20.21`) ataketatik zerbitzarietara (`192.168.10.5`, `192.168.20.5`) eta Internetera (`8.8.8.8`) konexioa egiaztatuta (2026-12-09). |
| OPNsense PC-zerbitzarian muntatuta, LAN/WAN oinarrizko konfigurazioarekin | **Egiaztatua (Gelan)** | Gelako `OPNsense 25.7` (`re0` LAN `192.168.10.1`, `re1` OPT1 `192.168.20.1`, `re2` WAN `192.168.115.159`) martxan eta bideratzen. |
| Windows Server 2025 gelan, Internet eta Escritorio virtual sarbidearekin | **Egiaztatua (Gelan)** | `WIN-U1CN1H8S33S` (`192.168.10.5`) aktibo, AD (`jatetxea.local`), DHCP, DNS, MySQL, Internet (`192.168.10.1` bidez) eta RDP (`3389`) sarbidearekin. |
| Ubuntu zerbitzaria gelan, Internet eta SSH sarbidearekin | **Egiaztatua (Gelan)** | `1taldea-dmz` (`192.168.20.5`) aktibo, SSH (`22`) sarbidearekin, Web (`:80`)/API (`:5050`) martxan eta Interneterako irteerarekin (`192.168.20.1` bidez). |

### 2. Zerbitzarien azpiegitura — MiniPCa eta VirtualBox

| Checklistaren puntua | Egoera | Oharrak |
|---|---|---|
| Linux zerbitzaria MiniPCan eta VirtualBoxen muntatuta eta martxan | **Partziala** | VirtualBoxeko Ubuntu 26.04.1 LTS martxan eta SSH bidez egiaztatuta; MiniPCa aztertu gabe. |
| Linux zerbitzaria: Apache, APIa eta phpMyAdmin eta/edo MySQL Workbench | **Partziala** | Apache eta API edukiontziak martxan, phpMyAdmin-ek HTTP `200` erantzun du; zuzenketen ondoren API osasun-probak eta webak ere HTTP `200` eman dute. Ez da phpMyAdmin-en DB saioa probatu. Ostalariaren web NAT portua `8088 → 80` da. |
| Windows Server 2025: MySQL, DHCP, DNS, AD, weba eta DB zerbitzua aktibo | **Egiaztatua (VM + Zerbitzari fisikoa)** | Bai VMn (`Erronka-WinServer2025`) bai gelako makina fisikoan (`WIN-U1CN1H8S33S`, `192.168.10.5`) AD DS (`jatetxea.local`), DHCP, DNS, Web (IIS) eta MySQL 8.4 aktibo eta egiaztatuta daude. |
| Domeinuaren kudeaketa: erabiltzaileak, taldeak eta GPOak sortu eta aplikatuta | **Egiaztatua (VM + fisikoa)** | 15 erabiltzaile, 7 talde, 6 OU, SMB+ABE sare-karpetak eta **3 GPO pertsonalizatu** (`GPO_1T_Jatetxea_Oinarrizkoa`, `GPO_1T_Langile_Murrizketak`, `GPO_1T_Admin_IT_Kudeaketa`) sortu eta OU-etara lotuta daude (`AllSettingsEnabled`) bai `Erronka-WinServer2025` VMn bai `WIN-U1CN1H8S33S` (`192.168.10.5`) zerbitzari fisikoan. `Erronka-Windows11-Pro` domeinu fisikora batuta, `gpupdate /force`, `gpresult /r` eta 4 rolen ABE probak `OK`. |

### 3. Segurtasun perimetrala eta haririk gabeko sarea

| Checklistaren puntua | Egoera | Oharrak |
|---|---|---|
| OPNsense: LAN→Internet, DMZ→Internet, LAN→DMZ eta DMZ→LAN arauak konfiguratu eta egiaztatuta | **Egiaztatua (VM + Gelan)** | Gelako OPNsense fisikoan 4 noranzkoak egiaztatuta (`LAN→Internet`, `DMZ→Internet`, `LAN→DMZ` `22/80/5050` `True`, `DMZ→LAN` blokeatuta `192.168.20.10→192.168.10.5:3306` MySQL salbuespenarekin). VM lokalean ere PF gaituta eta probatuta. |
| OPNsense arauen justifikazio teknikoa dokumentatuta | **Dokumentatua / partziala** | [Segurtasun-matrizeak](../../02_azpiegitura_birtuala/erronka_egitura/doc/02_opnsense_suebakia_eta_segurtasun_matrizea.md) jatorrizko diseinua eta VM lokaleko salbuespenak bereizten ditu. Gelako benetako arauak eta entrega-formatua egiaztatu behar dira. |
| Wi-Fi sarea instalatuta eta martxan | **Gelakoa** | Sarbide-puntua eta Wi-Fi zerbitzua fisikoki probatu behar dira. |
| Wi-Fi instalazioaren eta parametroen Word dokumentua | **Egiaztatu gabe** | Aztertutako biltegian ez da Wi-Fi konfigurazioari buruzko Word entregarik aurkitu. Markdown dokumentazioa egotea ez da eskatutako Word entrega. |

### 4. Erabiltzaileen ekipoak eta mantentze-lanak

| Checklistaren puntua | Egoera | Oharrak |
|---|---|---|
| Windows 11 bezero birtualizatua, Office, LibreOffice eta konprimitzaileekin | **Egiaztatua VM barruan** | `Erronka-Windows11-Pro` (`WINDOWS11PRO1T`) martxan eta `jatetxea.local` domeinuan. Instalatuta eta egiaztatuta: **MS Office** (Microsoft 365 Apps `es-es`), **LibreOffice `26.8.3`**, **7-Zip `24.09`** eta **WinRAR `7.23 es`**. |
| Windows 11 bezeroan berreskuratze-puntuak eta 2FA | **Egiaztatua VM barruan** | Windows System Restore `#1 — 1T_Jatetxea_AD_Apps_2FA` sortuta eta egiaztatuta (`Get-ComputerRestorePoint`). **2FA**: `multiOTP Credential Provider 5.10.4.1` instalatuta eta TOTP tokenak aktibatuta Admin IT eta sukaldari kontu banatan (`1T-JATETXEA` salbuetsita). |
| Ekipo guztietako sistema eta software eguneratuta | **Egiaztatua (Ubuntu/Win11/WinServer) / gelako beste PCak falta** | Ubuntu VM eta Ubuntu fisikoa (`1taldea-dmz`) eguneratu dira (`apt-get upgrade -y`). WinServer 2025 fisikoak `KB5122871`/`KB5127690` (`2026-11-24`) ditu. |
| Ekipo guztietan antibirusa instalatuta, eguneratuta eta aktibo | **Egiaztatua (VMak + zerbitzari fisikoak)** | Windows Server 2025 fisikoan (`01/12/2026 8:18`) eta VMn Defender aktibo; Windows 11 Pro-n Defender aktibo (`01/12/2026 3:32`); Ubuntu VMn eta Ubuntu fisikoan (`1taldea-dmz`) `clamav-daemon` + `clamav-freshclam` aktibo (`108 MB` sinadura-DB deskargatuta). |

### 5. Enpresako segurtasun-dokumentazioa

| Checklistaren puntua | Egoera | Oharrak |
|---|---|---|
| Enpresako segurtasun-politika Word formatuan idatzita eta entregatuta | **Egiaztatu gabe** | Aztertutako biltegian ez da segurtasun-politikaren Word dokumenturik aurkitu. |

## Ondorio laburra

Eramangarriko **hiru zerbitzari-VMak martxan** daude. OPNsense PF aktibatu, sare-arauak aplikatu, bi zerbitzarien Interneteko bideak OPNsense-ra zuzendu eta APIaren datu-baseko helburua zuzendu dira. Lau langile-VLAN, DHCP relay eta suebaki-arauak konfiguratu eta proba-bezeroekin egiaztatu dira; portu-mailako VLAN babesa eta benetako Windows bezeroa falta dira. APIaren osasun-probak eta webak HTTP `200` eman dute.

**Lehentasunez berrikustekoak:** OPNsense WAN bidezko APIa ostalaritik probatuta dago, baina `192.168.1.130` helbidetik eta Wi-Fi bezero batetik ez. Localhosteko forward zuzenek OPNsense saihesten dute. VLAN trunkerako access-portu isolamendua falta da, eta Ubuntu-ren eguneraketak berrikusteko daude. Arau zahar zabalak konfigurazioan mantentzen dira, arau berri lehenetsien atzean; ez dira garbitu. OPNsense/Windows berrabiarazte ondorengo funtzionamendua, Windows 11 eta gelako instalazioak egiaztatu gabe daude.

## Arratsaldeko egiaztapenerako

1. 2104 gelan switch bakoitzetik zerbitzarietara/Internetera konektatu eta emaitzak jaso.
2. Armairuko OPNsense PCa, WAN/LAN konexioak eta oinarrizko nabigazioa egiaztatu.
3. Gelako Windows Server-en eta Ubuntun saioa hasi, zerbitzuen egoera eta Internet egiaztatu.
4. VLANak eta Wi-Fi sareak benetako switch/sarbide-puntuan egiaztatu; langile moten VLAN eskakizuna banan-banan alderatu.
5. OPNsense-ko arauak konfigurazio errealetik berrikusi eta LAN/DMZ/WAN noranzko bakoitza probatu.
6. Word entregak (Wi-Fi konfigurazioa eta enpresako segurtasun-politika) bilatu edo prestatu.
7. VMko access-portu isolamendua ezarri; Windows bezeroa dagokion VLANera konektatu, domeinu-elkartzea eta GPOak probatu. APIaren Wi-Fi sarbidea, OPNsense/Windows berrabiarazte ondorengo iraunkortasuna eta Windows 11 aplikazioak/berreskuratzea/2FA ere egiaztatu.

**Markatzeko irizpidea:** checklistaren oharrean esaten den bezala, elementu bat egiaztatu edo dagokion dokumentua amaitu ondoren bakarrik markatu.
