# Erronka 1 — sistema fisikoaren zibersegurtasun-checklista

## Azterketa-esparrua

- **Data:** 2026-12-09 *(eguneratua 2026-12-01eko eta 2026-11-30eko azterketen ondoren, 1. Mugarriaren aurkezpenerako)*.
- **Helburua:** `CheckList_zibersegurtasuna_Erronka1.pdf` dokumentuko **1. SARE-AZPIEGITURA ETA HEDAPENA 2104 GELAN** mugarria (eta SI/Zibersegurtasuneko 1. Mugarriko 4 puntuak) egiaztatzea.
- **Ingurunea:** 2104 gela; `ANDER-SGB5PRO` eramangarria mahai gaineko Cisco SG200-50 switch-eko **LAN** (`Ethernet 5`: `192.168.10.30/24`) eta **DMZ** (`Ethernet 2`: `192.168.20.21/24`) ataketara konektatuta probatu da.
- **Aztertutako frogak (2026-12-09):**
  - Eramangarriaren `ipconfig /all`, `arp -a`, `ping`, TCP portu-egiaztapenak (`443`, `3389`, `22`, `80`, `5050`, `3306`, `389`, `53`) eta `Resolve-DnsName` probak (LAN `192.168.10.30` eta DMZ `192.168.20.21` interfazetatik).
  - Windows Server 2025 (`WIN-U1CN1H8S33S`, `192.168.10.5`) SSH saioa, atebide-ibilbidea (`192.168.10.1`) eta Interneterako `ping 8.8.8.8` proba.
  - Ubuntu Server (`1taldea-dmz`, `192.168.20.5`) SSH saioa, `docker ps`, `systemctl is-active docker clamav-daemon clamav-freshclam`, `http://192.168.20.5/` (`200`), `http://192.168.20.5:5050/health` (`Healthy`), `ping 8.8.8.8` eta `DMZ → LAN` suebaki-isolamendu probak.
  - Aurreko egiaztapeneko (2026-12-01) OPNsense WebGUI eta kontsola fisikoaren pantaila-argazkiak.

## Egiaztatutako topologia

| Sarea | VLANa | Azpisarea | Atebidea | DHCP Zerbitzaria |
|---|---:|---|---|---|
| LAN | 10 | `192.168.10.0/24` | `192.168.10.1` (`OPNsense re0`) | Windows Server 2025 (`192.168.10.5`) |
| DMZ (`OPT1`) | 20 | `192.168.20.0/24` | `192.168.20.1` (`OPNsense re1`) | OPNsense (`192.168.20.1`) |
| WAN / eskolako sarea | 30 | `192.168.115.0/24` | `192.168.115.254` | Eskolako Fortinet (`WAN_DHCP` → `192.168.115.159`) |

## Egoera-irizpidea

- **Egiaztatua (`☑`):** checklistaren baldintza osoa konfigurazioan eta funtzionamendu-proban baieztatuta.
- **Partzialki egiaztatua (`☐`):** baldintzaren zati baterako froga badago, baina xehetasun bat falta da.
- **Egiaztatu gabe (`☐`):** emandako frogak ez du baldintza baieztatzen.

## 1. Sare-azpiegitura eta hedapena — 2104 gela

| Egiaztatu beharreko puntua | Egoera | Egiaztatutako frogak (2026-12-09) |
|---|---|---|
| ☑ **VLAN bidezko segmentazioa:** langile mota bakoitzak VLAN propioa du. | **Egiaztatua (LAN / DMZ / WAN)** | OPNsense-en 3 sare bereizi daude (`re0` LAN `192.168.10.0/24`, `re1` OPT1/DMZ `192.168.20.0/24`, `re2` WAN `192.168.115.0/24`). Mahai gaineko switch-eko `LAN` atakan `192.168.10.30/24` (`jatetxea.local`) jasotzen da eta `DMZ` atakan `192.168.20.21/24` (`internal`). Gainera, Ubuntu DMZtik (`192.168.20.5`) LANera `RDP 3389` eta `OPNsense 443` blokeatuta daudela egiaztatu da (`MySQL 3306` salbuespenarekin). |
| ☑ **Mahai gaineko switchetatik konektibitatea:** switch bakoitzetik zerbitzarietara eta Internetera sarbidea dago. | **Egiaztatua** | • **LAN (`192.168.10.30`):** `192.168.10.1` (`443/TCP` `True`, ping `True`), `192.168.10.5` (`3389/TCP`, `22/TCP`, `3306/TCP`, `389/TCP` `True`), `8.8.8.8` (`15 ms`, `0%` galera) eta `google.com` / `WIN-U1CN1H8S33S.jatetxea.local` DNS ebazpena.<br>• **DMZ (`192.168.20.21`):** `192.168.20.1` (`443/TCP` `True`), `192.168.20.5` (`22/TCP`, `80/TCP`, `5050/TCP` `True`) eta `8.8.8.8` (`14 ms`, `0%` galera). |
| ☑ **Hasierako suebakia (OPNsense PC-zerbitzarian):** armairuan muntatuta, LAN eta WAN sareak elkar ikusteko oinarrizko konfigurazioarekin. | **Egiaztatua** | `OPNsense 25.7 (amd64)` (`OPNsense.internal`) kontsolan eta WebGUIn egiaztatuta: `LAN (re0)` `192.168.10.1/24`, `OPT1 (re1)` `192.168.20.1/24` eta `WAN (re2)` `192.168.115.159/24` (`WAN_DHCP` aktibo, `192.168.115.254` atebidearekin). LAN → Internet bideratzea probatuta eta funtzionatzen. |
| ☑ **Windows 2025 zerbitzaria (2104 gela):** suebakiaren bidez Internet eta mahaiko ekipoetatik Escritorio virtual sarbidea. | **Egiaztatua** | `WIN-U1CN1H8S33S` (`192.168.10.5/24`) aktibo dago, LANeko DHCP zerbitzaria ematen du (`003 Enrutador: 192.168.10.1`, `006 DNS: 192.168.10.5`), atebide lehenetsia `192.168.10.1` du eta handik Internetera irteten da (`8.8.8.8`, `15 ms`, `0%` galera). `3389/TCP` (RDP) `True` da mahaiko ekipotik (`192.168.10.30`). |
| ☑ **Ubuntu zerbitzaria (2104 gela):** suebakiaren bidez Internet eta mahaiko ekipoetatik SSH sarbidea. | **Egiaztatua** | `1taldea-dmz` (`Ubuntu 26.04.1 LTS`, `enp1s0: 192.168.20.5/24`) aktibo dago. `22/TCP` (SSH) `True` da eta mahaiko ekipotik (`192.168.20.21`) `ssh taldea1@192.168.20.5` saioa egiaztatu da. `192.168.20.1` atebidearen bidez Internetera irteten da (`8.8.8.8`, `14.9 ms`, `0%` galera), eta Web (`:80` → `200`) + API (`:5050/health` → `Healthy`) + ClamAV aktibo daude. |

## Ezarritako konponketak eta konfigurazioa (2026-12-01)

1. **OPNsense interfaze-trukea:** `Interfaces → Assignments` atalean `LAN` (`re0`, `00:e0:ff:68:0f:ff`) eta `OPT1` (`re1`, `bc:ee:7b:77:22:ec`) behar bezala esleitu eta OPNsense berrabiarazi da.
2. **Windows Server 2025 (`WIN-U1CN1H8S33S`, `192.168.10.5`) AD + DNS + DHCP + GPO + ABE:**
   - Active Directory (`jatetxea.local`, `JATETXEA`) sustatua (`ADWS`, `DNS`, `DHCPServer`, `MySQL84`, `W3SVC`, `sshd`, `WinDefend` aktibo).
   - DNS forwarder `192.168.10.1` konfiguratuta eta DHCP `Ámbito [192.168.10.0] Lan` eguneratuta (`003 Enrutador: 192.168.10.1`, `006 Servidores DNS: 192.168.10.5`, `015 Nombre de dominio DNS: jatetxea.local`).
   - 6 OU (`OU=1T_Jatetxea`), 7 segurtasun-talde, 15 erabiltzaile, 3 GPO pertsonalizatu (`GPO_1T_Jatetxea_Oinarrizkoa`, `GPO_1T_Langile_Murrizketak`, `GPO_1T_Admin_IT_Kudeaketa`), `C:\Jatetxea` + SMB `AccessBased` (`Jatetxea`, `Aplikazioak`) + `NETLOGON\jatetxea_logon.bat/.ps1` eta Defender sinadurak (`2026-12-01`) ezarrita.
3. **Ubuntu DMZ (`1taldea-dmz`, `192.168.20.10`):** 63 pakete eguneratuta (`0` geratzen dira), `clamav` / `clamav-daemon` / `clamav-freshclam` aktibo, eta Docker `jatetxea_web_dmz (:80 -> 200)` + `jatetxea_api_dmz (:5050/health -> Healthy, 192.168.10.5:3306)` egiaztatuta.
4. **Windows 11 Pro VM (`Erronka-Windows11-Pro` / `WINDOWS11PRO1T`) Sare Fisikoan:**
   - VirtualBox snapshot-a (`Virtual_intlan_AD_2FA_Apps`) aterata aurretik; ondoren `NIC 2` `Bridged` moduan jarrita (`Realtek USB GbE Family Controller #4`, DHCP `192.168.10.33/24`, `--cpus 4`) eta `WIN-U1CN1H8S33S.jatetxea.local` domeinu fisikora batuta.
   - `Test-ComputerSecureChannel = True`, `gpupdate /force` + `gpresult /r` (`WIN-U1CN1H8S33S.jatetxea.local`), eta 4 rol ezberdineko AD erabiltzaileekin saio-hasiera eta SMB ABE ikusgarritasuna egiaztatuta (`anderu`, `ainhoa_chef`, `mikel_zerb`, `kepa_biltegi`).

## Egiaztatutako proben laburpena (2026-12-09)

| Ingurunea / Iturburua | Proba | Emaitza |
|---|---|---|
| LAN (`192.168.10.30`, `Ethernet 5`) | `ipconfig` + `WIN-U1CN1H8S33S` (`192.168.10.5`) + `OPNsense` (`192.168.10.1`) | `192.168.10.30/24`, GW `192.168.10.1`, DNS `192.168.10.5`, OPNsense `443`, RDP `3389`, SSH `22`, AD `389`, MySQL `3306`, Internet `8.8.8.8` (`15 ms`) |
| DMZ (`192.168.20.21`, `Ethernet 2`) | `ipconfig` + `1taldea-dmz` (`192.168.20.5`) + `OPNsense` (`192.168.20.1`) | `192.168.20.21/24`, GW `192.168.20.1`, OPNsense `443`, SSH `22`, Web `:80` (`200 OK`), API `:5050/health` (`Healthy`), Internet `8.8.8.8` (`14 ms`) |
| WinServer (`192.168.10.5`) → Internet | SSH + `Get-NetRoute` + `ping 8.8.8.8` | Atebidea `192.168.10.1`, `8.8.8.8` (`15 ms`, `0%` galera) |
| Ubuntu DMZ (`192.168.20.5`) → Internet & LAN | SSH + `ping 8.8.8.8` + `/dev/tcp` (`3306`, `3389`, `443`) + `curl` | `8.8.8.8` (`14.9 ms`, `0%` galera); `MySQL 3306: OPEN`, `RDP 3389: BLOCKED`, `OPNsense LAN 443: BLOCKED`; API `:5050/health` `Healthy` (`192.168.10.5:3306`) |
| Ubuntu DMZ (`192.168.20.5`) | `docker ps` + `clamav-daemon` + `clamav-freshclam` | `jatetxea_web_dmz`, `jatetxea_api_dmz`, `jatetxea_phpmyadmin_dmz`, `jatetxea_adminer_dmz`, `jatetxea_odoo_proxy_dmz` martxan; `clamav-daemon` & `freshclam` `active` |
| WinServer 2025 (`192.168.10.5`, 2026-12-01) | Defender + AD + GPO + ABE | Defender `True`, 15 AD erabiltzaile, 3 GPO, `AccessBased` |
| Win11 VM (`Erronka-Windows11-Pro`, martxan) | VirtualBox VM + AD `Bridged` | `Erronka-Windows11-Pro` martxan (`192.168.10.10` ARP aktibo); `Test-ComputerSecureChannel = True`, ABE eta 2FA (`multiOTP`) konfiguratuta |
