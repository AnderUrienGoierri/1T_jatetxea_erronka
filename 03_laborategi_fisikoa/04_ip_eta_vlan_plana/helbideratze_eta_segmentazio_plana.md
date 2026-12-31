# Helbideratze, Segmentazio eta Suebaki Plana (Egoera Bateratua)

Goierri Eskolako laborategi fisikoan aplikatutako IP helbide, VLAN, bideratze eta suebaki-arau kanonikoen dokumentazioa. Kredentzial guztiak biltegitik kanpo eta `.env` / ingurune-aldagai bidez kudeatzen dira.

---

## 1. Azpisareen eta VLANen Taula Kanonikoa

| VLAN ID | Izena | Sarea / CIDR | Gateway | DHCP / Esleipena | Xedea / Funtzioa |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **VLAN 10** | `LAN` | `192.168.10.0/24` | `192.168.10.1` (`OPNsense re0`) | Estatikoak / WinServer 2025 DHCP | Barne zerbitzariak (Windows Server 2025 AD/DNS/DHCP/MySQL 8.4), Windows 11 Pro (`192.168.10.10`), Admin eta taldekideen portatilak |
| **VLAN 20** | `DMZ` (`OPT1`) | `192.168.20.0/24` | `192.168.20.1` (`OPNsense re1`) | Estatikoa (`192.168.20.5`) / OPNsense DHCP | Ubuntu Server (`1taldea-dmz`), Linksys Wi-Fi AP (`192.168.20.2`), LANetik isolatuta (`TCP 3306` salbuespenarekin) |
| **VLAN 30** | `WAN` (Goierri) | `192.168.115.0/24` | `192.168.115.254` (Fortinet) | Eskolako DHCP (`192.168.115.254`) | Kanpoko sarea eta Interneterako irteera |
| **VLAN 1** | `MGMT` (Switch) | `192.168.1.0/24` | — | Estatikoa (`192.168.1.254`) | Cisco SG200-50 mahai gaineko switch-aren WebGUI kudeaketa |

---

## 2. IP Helbideen Inbentario Kanonikoa

### 2.1. VLAN 30 — WAN (`192.168.115.0/24`)
- `192.168.115.254` — Goierri Eskolako Fortinet Gateway & DHCP
- `192.168.115.159` — OPNsense `WAN (re2)` (DHCP bidez jasoa)

### 2.2. VLAN 10 — LAN (`192.168.10.0/24`)
- `192.168.10.1` — OPNsense `LAN (re0)` Gateway & WebGUI (`:8443`)
- `192.168.10.5` — Windows Server 2025 `WIN-U1CN1H8S33S` (AD `jatetxea.local`, DNS, DHCP, MySQL 8.4 `:3306`)
- `192.168.10.10` — Windows 11 Pro bezero-makina
- `192.168.10.101 - .109` — Taldekideen portatilak (Cisco SG200-50 `LAN` ataketan)

### 2.3. VLAN 20 — DMZ / OPT1 (`192.168.20.0/24`)
- `192.168.20.1` — OPNsense `OPT1 (re1)` Gateway
- `192.168.20.2` — Linksys WRT160N V2 Wi-Fi AP (`Taldea1`, AP/Bridge modua)
- `192.168.20.5` — Ubuntu Server 26.04.1 LTS `1taldea-dmz` (Docker: Web `:80`, REST API `:5050`, Java NDJSON Txat `:5555`, Odoo `:8070`, phpMyAdmin `127.0.0.1:8081`)

---

## 3. Zerbitzu eta Sarbideen Taula

| Sistema | IP / URL | Portua | Erabiltzailea | Kredentzialen iturria |
| :--- | :--- | :--- | :--- | :--- |
| **OPNsense 25.7** | `http://192.168.10.1:8443` | TCP `8443` | `root` | `.env` (`JATETXEA_OPNSENSE_PASSWORD`) |
| **Windows Server 2025** | `192.168.10.5` | TCP `3389` / `22` | `Administrador` | Laborategiko kudeatzailea (ez Git-en) |
| **MySQL 8.4 (`jatetxea_db`)** | `192.168.10.5` | TCP `3306` | `jatetxea_user` | `.env` (`DMZ_DB_PASSWORD`) — `192.168.20.5`-etik soilik |
| **Ubuntu Server DMZ** | `192.168.20.5` | TCP `22` | `taldea1` | SSH gakoa edo `.env` (`JATETXEA_DMZ_SSH_PASSWORD`) |
| **Web Publikoa (Apache/PHP 8.4)** | `http://192.168.20.5` | TCP `80` | — | Docker `jatetxea_web_dmz` |
| **REST API (.NET 10)** | `http://192.168.20.5:5050` | TCP `5050` | JWT Bearer | `POST /api/v1/langileak/login` |
| **Barne Txat (Java NDJSON)** | `192.168.20.5` | TCP `5555` | Langilearen kontua | `jatetxea_chat_dmz` (MySQL BCrypt) |
| **Odoo 17 ERP** | `http://192.168.20.5:8070` | TCP `8070` | Odoo kontua | `.env` (`ODOO_ADMIN_PASSWORD`) |
| **Cisco SG200-50** | `http://192.168.1.254` | TCP `80/443` | `cisco` | Laborategiko kudeatzailea (ez Git-en) |

---

## 4. OPNsense Suebaki-Arauak eta NAT

| Interfazea | Ordena | Ekintza | Protokoloa | Jatorria (Source) | Helburua (Destination) | Deskribapena |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **OPT1 (DMZ)** | 1 | **PASS** | `IPv4 TCP` | `192.168.20.5/32` | `192.168.10.5/32 : 3306` | `Baimendu DMZ API/Txat -> LAN MySQL (3306)` |
| **OPT1 (DMZ)** | 2 | **BLOCK** | `IPv4 *` | `OPT1 net` | `LAN net` | `Blokeatu DMZ -> LAN` (gainerako LAN osoa blokeatuta) |
| **OPT1 (DMZ)** | 3 | **PASS** | `IPv4 *` | `OPT1 net` | `* (any)` | `Baimendu DMZ -> Internet` (eguneraketak/Docker) |
| **LAN** | 1 | **PASS** | `IPv4 *` | `LAN net` | `* (any)` | `Default allow LAN to any` (LAN -> DMZ eta Internet) |
| **WAN (NAT)** | 1 | **PORT FWD** | `IPv4 TCP` | `*` | `WAN address : 80` -> `192.168.20.5:80` | `Web Publikoa DMZ (80)` |
| **WAN (NAT)** | 2 | **PORT FWD** | `IPv4 TCP` | `*` | `WAN address : 5050` -> `192.168.20.5:5050` | `REST API DMZ (5050)` |

---

## 5. Erreferentziazko Konfigurazio Komandoak

### 5.1. Windows Server 2025 (PowerShell)
```powershell
netsh interface ip set address name="Ethernet" static 192.168.10.5 255.255.255.0 192.168.10.1
netsh interface ip set dns name="Ethernet" static 192.168.10.5
```

### 5.2. Ubuntu Server DMZ (`/etc/netplan/00-installer-config.yaml`)
```bash
sudo tee /etc/netplan/00-installer-config.yaml << 'EOF'
network:
  version: 2
  ethernets:
    enp1s0:
      dhcp4: false
      addresses:
        - 192.168.20.5/24
      routes:
        - to: default
          via: 192.168.20.1
      nameservers:
        addresses: [1.1.1.1, 192.168.20.1]
EOF
sudo chmod 600 /etc/netplan/00-installer-config.yaml
sudo netplan apply
sudo systemctl enable --now ssh
```
