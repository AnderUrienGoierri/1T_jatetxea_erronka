# Sistema Birtualaren Egiaztapen Checklist-a (2026-12-21)

> **Egoera orokorra:** 23/23 puntu egiaztatuta eta **✅ OK**.

---

## 0. Hasierako prestaketa

- [x] **0.1.** Hiru makina birtual izango dituzu: `Erronka-Ubuntu`, `Erronka-WinServer2025`, `Erronka-OPNsense` — **✅ OK**
- [x] **0.2.** Bakoitzaren txartelen konfigurazioa (`OPNsense`: NAT + `intlan` + `intdmz`; `WinServer2025`: `intlan` bakarra aktibo, NAT kablea deskonektatuta; `Ubuntu`: `intdmz` bakarra aktibo, NAT kablea deskonektatuta) — **✅ OK**

**Erronka-OPNsense (3 txartel aktibo: NAT + `intlan` + `intdmz`):**

![0.2a — OPNsense Adaptador 1 (NAT aktibo)](argazkiak/0.2a_opnsense_nic1_nat.png)

![0.2b — OPNsense Adaptador 2 (Red interna: intlan)](argazkiak/0.2b_opnsense_nic2_intlan.png)

![0.2c — OPNsense Adaptador 3 (Red interna: intdmz)](argazkiak/0.2c_opnsense_nic3_intdmz.png)

**Erronka-Ubuntu (`intdmz` bakarra aktibo; NAT `Virtual Cable Connected` desmarkatuta):**

![0.2d — Ubuntu Adaptador 1 (NAT deskonektatuta)](argazkiak/0.2d_ubuntu_nic1_nat_off.png)

![0.2e — Ubuntu Adaptador 2 (Red interna: intdmz aktibo)](argazkiak/0.2e_ubuntu_nic2_intdmz.png)

**Erronka-WinServer2025 (`intlan` bakarra aktibo; NAT `Virtual Cable Connected` desmarkatuta):**

![0.2f — WinServer2025 Adaptador 1 (NAT deskonektatuta)](argazkiak/0.2f_winserver_nic1_nat_off.png)

![0.2g — WinServer2025 Adaptador 2 (Red interna: intlan aktibo)](argazkiak/0.2g_winserver_nic2_intlan.png)

- [x] **0.3.** Hiru ekipoak martxan jarri — **✅ OK**

### Pizteko eta itzaltzeko arauak (arazorik ez izateko)

1. **Beti garbi itzali** (ez itxi VirtualBox-eko leihoa zakar):
   - **Ubuntu:** `sudo poweroff`
   - **WinServer2025 / Win11:** `Inicio → Apagar`
   - **OPNsense:** `5) Power off system`
2. **Ordenan piztu:** lehenengo **`OPNsense`** → itxaron ~20s → **`WinServer2025`** eta **`Ubuntu`** → azkenik **`Windows11-Pro`**.
3. **Horrela** ez dira CPU/RAM kolpeak pilatzen abiaraztean eta ez da berriro `sys-kernel-config.mount`-en izoztuko (eta `WinServer2025`-en ez da `Kernel-Power 41` errorea agertuko).

---

## 1. WinServer2025 (`Erronka-WinServer2025` · `192.168.10.5`)

- [x] **1.1.** `ipconfig` konfigurazioa ikusi (`Ethernet` deskonektatuta; `Ethernet 2`: `192.168.10.5 /24`, GW `192.168.10.1`) — **✅ OK**

```powershell
ipconfig
```

- [x] **1.2.** `ping` OPNsense-ri (`192.168.10.1` → `4/4`, `0% perdidos`, `2ms`) — **✅ OK**

```powershell
ping -n 4 192.168.10.1
```

![1.1 eta 1.2 — WinServer2025 ipconfig eta ping 192.168.10.1](argazkiak/1.1_1.2_winserver_ipconfig_ping_opnsense.png)

- [x] **1.3.** `ping 8.8.8.8` (OPNsense-ren bidez, txartel bakarra `intlan` → `4/4`, `0% perdidos`, `37ms`) — **✅ OK**

```powershell
ping -n 4 8.8.8.8
```

![1.3 — WinServer2025 ping 8.8.8.8](argazkiak/1.3_winserver_ping_8888.png)

- [x] **1.4.** OPNsense kudeatzailea WEB bidez erakutsi (`192.168.10.1:8443` → _Lobby: Dashboard_) — **✅ OK**

```powershell
Start-Process "http://192.168.10.1:8443"
```

![1.4 — OPNsense WebGUI WinServer2025-etik](argazkiak/1.4_winserver_opnsense_webgui.png)

- [x] **1.5.** Usuarios y AD erakutsi (`dsa.msc`: 6 OU + 7 talde + 15 langile) — **✅ OK**

```powershell
dsa.msc
```

![1.5 — Active Directory erabiltzaileak eta OUak](argazkiak/1.5_winserver_ad_usuarios.png)

- [x] **1.6.** Politikak (GPO) erakutsi (`gpmc.msc`: 4 GPO lotuta dagokien OU-etan) — **✅ OK**

```powershell
gpmc.msc
```

![1.6 — Group Policy Management (GPO)](argazkiak/1.6_winserver_gpo.jpg)

- [x] **1.7.** DHCP parametro guztiak erakutsi (`dhcpmgmt.msc`: `192.168.10.100–200` + VLAN 30/40/50/60) — **✅ OK**

```powershell
dhcpmgmt.msc
```

![1.7 — WinServer2025 DHCP](argazkiak/1.7_winserver_dhcp.jpg)

- [x] **1.8.** IIS aktibatuta dagoela ikusteko, web bidez `localhost` / `intranet.jatetxea.local` (_1T Jatetxea — Barne Intraneta_) — **✅ OK**

```powershell
Start-Process "http://intranet.jatetxea.local"
```

![1.8 — IIS Barne Intraneta](argazkiak/1.8_winserver_iis_intranet.png)

---

## 2. Ubuntu (`Erronka-Ubuntu` · `192.168.20.5`)

- [x] **2.1.** `ifconfig enp0s8` / `ip -br -4 a` konfigurazioa ikusi (`enp0s8`: `192.168.20.5/24`, txartel bakarra `intdmz`) — **✅ OK**
  - _Oharra bideorako:_ `127.0.0.1/8` (`lo`) makinaren `localhost` da; `172.17.0.1/16` (`docker0`) eta `172.18.0.1/16` (`br-...`) Docker edukiontzien barne-sare birtualak dira (ez dira VirtualBox txartelak).

```bash
ifconfig enp0s8
ip -br -4 a
```

![2.1a — Ubuntu ip -4 a](argazkiak/2.1_ubuntu_ip_a.png)

![2.1b — Ubuntu ifconfig enp0s8 eta ip -br -4 a](argazkiak/2.1b_ubuntu_ifconfig_enp0s8_ip_br.png)

- [x] **2.2.** `ping` OPNsense-ri (`192.168.20.1` bidez konektatuta eta `OPNsense` erantzuten) — **✅ OK**

```bash
ping -c 4 192.168.20.1
```

- [x] **2.3.** `ping 8.8.8.8` (OPNsense-ren bidez, txartel bakarra `intdmz` → `4/4`, `0% packet loss`, `22.7ms`) — **✅ OK**

```bash
ping -c 4 8.8.8.8
```

![2.2 eta 2.3 — Ubuntu ping 8.8.8.8 OPNsense bidez](argazkiak/2.2_2.3_ubuntu_ping_8888.png)

- [x] **2.4.** OPNsense kudeatzailea WEB bidez erakutsi (`http://192.168.20.1:8443` → `Server: OPNsense`) — **✅ OK**

```bash
curl -I http://192.168.20.1:8443
```
*(Nabigatzaile grafikoan irekitzeko: `sudo systemctl start gdm3` → sartu mahaigainean → ireki Firefox → `http://192.168.20.1:8443`)*

![2.4 — Ubuntu-tik OPNsense WebGUI](argazkiak/2.4_ubuntu_opnsense_web.png)

- [x] **2.5.** Apache instalatuta: `localhost` bidez orria erantzuten (`HTTP/1.1 200 OK` · `Server: Apache/2.4.71 (Debian)` · `PHP/8.4.28`) — **✅ OK**

```bash
curl -I http://localhost
```

![2.5 — Ubuntu Apache localhost](argazkiak/2.5_ubuntu_apache_localhost.png)

---

## 3. OPNsense (`Erronka-OPNsense` · `192.168.10.1` / `192.168.20.1`)

- [x] **3.1.** Portu bakoitzaren konfigurazioa (`WAN em0` `10.0.2.15/24`, `LAN em1` `192.168.10.1/24`, `DMZ em2` `192.168.20.1/24` + VLAN 30/40/50/60) — **✅ OK**

```powershell
# Win11/WinServer nabigatzailean:
Start-Process "http://192.168.10.1:8443/ui/interfaces/overview"
```

![3.1 — OPNsense Interfaces Overview](argazkiak/3.1_opnsense_interfaces_overview.jpg)

- [x] **3.2.** DMZ aldean DHCP konfiguratuta (`Kea DHCPv4` · `DMZ` · `192.168.20.0/24` · `192.168.20.100–200`) — **✅ OK**

```powershell
Start-Process "http://192.168.10.1:8443/ui/kea/dhcp/v4#subnets"
```

![3.2a — OPNsense Kea DHCPv4 Settings](argazkiak/3.2a_opnsense_kea_dhcp_settings.png)

![3.2b — OPNsense Kea DHCPv4 DMZ Subnet](argazkiak/3.2b_opnsense_kea_dhcp_subnet_dmz.jpg)

- [x] **3.3.** Firewall-aren konfigurazioa (dena irekita — `Checklist LAN eta DMZ dena irekita`) — **✅ OK**

```powershell
# Win11/WinServer PowerShell-en (WebGUI irekitzeko):
Start-Process "http://192.168.10.1:8443/ui/firewall/filter"
```

```sh
# OPNsense Shell barruan (ssh root@192.168.10.1 → sakatu 8):
pfctl -s info | head -n 1
pfctl -sn | grep em0
```

![3.3 — OPNsense Firewall Rules](argazkiak/3.3_opnsense_firewall_rules.jpg)

---

## 4. Guztia amaitzean: itxi Ubuntu eta ireki Win11 (`Erronka-Windows11-Pro` · `192.168.10.100`)

- [x] **4.1.** Txartelaren konfigurazioa (`intlan` / `Ethernet 2`: `192.168.10.100`, GW `192.168.10.1`, Servidor DHCP `192.168.10.5` — `WinServer2025`-ek emana; `nic1` eta `nic3` deskonektatuta eta `ping 8.8.8.8` `4/4` `22ms`) — **✅ OK**

```powershell
ipconfig /all | Select-String -Pattern "Adaptador|IPv4|Servidor DHCP|Servidores DNS|Puerta de enlace"
ping -n 4 8.8.8.8
```

![4.1a — Win11 ipconfig /all DHCP 192.168.10.5](argazkiak/4.1a_win11_ipconfig_all_dhcp.jpg)

![4.1b — Win11 intlan bakarra eta ping 8.8.8.8](argazkiak/4.1b_win11_intlan_bakarra_ping_8888.png)

- [x] **4.2.** Escritorio Remoto (RDP) bidez konektatu WinServer2025-era (`192.168.10.5`) — **✅ OK** _(1.1–1.8 pantaila-argazki guztiak RDP saio horretatik hartuta daude)_

```powershell
mstsc /v:192.168.10.5
```
- [x] **4.3.** Erakutsi Dominioan sartuta dagoela (`jatetxea\anderu` · `jatetxea.local`) — **✅ OK**

```powershell
whoami; (Get-CimInstance Win32_ComputerSystem).Domain
```

![4.3 — Win11 dominioa jatetxea.local](argazkiak/4.3_win11_dominioa_jatetxea.png)

- [x] **4.4.** Erakutsi lehen aipatu duzun politika (GPO) aplikatzen zaiola (`gpresult /R`: `GPO_1T_Admin_IT_Kudeaketa`, `GPO_1T_Jatetxea_Oinarrizkoa`, `GPO_1T_Segurtasuna_eta_Mantenimendua` + Edge `intranet.jatetxea.local`) — **✅ OK**

```powershell
gpresult /R
```

![4.4a — Win11 gpresult /R GPOak](argazkiak/4.4a_win11_gpresult_gpo.png)

![4.4b — Win11 Edge intranet.jatetxea.local](argazkiak/4.4b_win11_edge_intranet.png)
