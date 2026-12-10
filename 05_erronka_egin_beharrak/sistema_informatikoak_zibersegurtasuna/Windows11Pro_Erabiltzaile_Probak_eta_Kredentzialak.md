# Windows 11 Pro (`WINDOWS11PRO1T`) — Erabiltzaile Motak, Kredentzialak eta Egiaztapen Gida

**Data:** 2026-12-09  
**Proiektua:** 1T Jatetxea — Goierri Eskola (2. Maila Zibersegurtasuna eta Sare Sistemak)  
**Helburua:** Windows 11 Pro bezero-makinan langile-mota bakoitzarekin (Zerbitzariak [Jantokia + Barra], Sukaldea, Biltegia eta Zuzendaritza) saioa hastea, Active Directory integrazioa, GPO politikak, sare-karpetak (`Z:\`) eta dagozkien aplikazioak behar bezala dabiltzala egiaztatzeko.

---

## 1. Saioa Hasteko Jarraibide Orokorrak (`WINDOWS11PRO1T`)

1. Windows 11 Pro-ko saio-hasierako pantailan, klikatu **Otro usuario** (behean ezkerrean).
2. Sartu erabiltzaile-izena domeinuarekin: `JATETXEA\<erabiltzailea>` (edo `<erabiltzailea>@jatetxea.local`).
3. Sartu Active Directory-ko pasahitza:
   - `winserver_barne_konfigurazioa.ps1` scriptean ezarritako hasierako pasahitz lehenetsia: **`Jatetxea2026!`**
   - *(Oharra: Proba-inguruneko pasahitz lehenetsia da; ADn eskuz aldatu baduzu, eguneratutako pasahitza erabili).*
4. **2FA (`multiOTP`) oharra:**
   - `ainhoa_chef` eta `anderu` kontuek TOTP 2FA aktibatuta dute (`multiOTP`).
   - Gainerako 13 langileek (`multiOTPWithout2FA = 1`) **pasahitzarekin bakarrik** has dezakete saioa.
   - Larrialdietarako tokiko administratzailea (`1T-JATETXEA`) 2FAtik salbuetsita dago.

---

## 2. Erabiltzaileak eta Kredentzialak Rolka

### 2.1. Zerbitzariak — Jantokia (`OU=Jantokia`, `GRP_Zerbitzariak`)

| Langilea | Kargua | Windows AD Erabiltzailea | AD Pasahitza | App PINa (TPV / PDA) | 2FA (`multiOTP`) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Mikel Arregi** | Maître / Zerbitzari Burua | `JATETXEA\mikel_zerb` | `Jatetxea2026!` | `1001` | Ez |
| **Maite Zabaleta** | Jantokiko Zerbitzaria | `JATETXEA\maite_zerb` | `Jatetxea2026!` | `1002` | Ez |
| **Unai Lasa** | Jantokiko Zerbitzaria | `JATETXEA\unai_zerb` | `Jatetxea2026!` | `1003` | Ez |

### 2.2. Zerbitzariak — Barra (`OU=Barra`, `GRP_Barrakoak`)

| Langilea | Kargua | Windows AD Erabiltzailea | AD Pasahitza | App PINa (TPV / BDS) | 2FA (`multiOTP`) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Gorka Mendizabal** | Barman / Barrako Arduraduna | `JATETXEA\gorka_barra` | `Jatetxea2026!` | `2001` | Ez |
| **Uxue Etxarri** | Barrako Zerbitzaria | `JATETXEA\uxue_barra` | `Jatetxea2026!` | `2002` | Ez |

### 2.3. Sukaldea (`OU=Sukaldea`, `GRP_Sukaldariak`)

| Langilea | Kargua | Windows AD Erabiltzailea | AD Pasahitza | App PINa (KDS) | 2FA (`multiOTP`) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Eneko Otegi** | Bigarren Sukaldaria | `JATETXEA\eneko_suk` | `Jatetxea2026!` | `3002` | Ez *(probetarako gomendatua)* |
| **Ainhoa Goikoetxea** | Chef Burua | `JATETXEA\ainhoa_chef` | `Jatetxea2026!` | `3001` | **Bai (TOTP)** |

### 2.4. Biltegia (`OU=Biltegia`, `GRP_Biltegikoak`)

| Langilea | Kargua | Windows AD Erabiltzailea | AD Pasahitza | App PINa (Stock) | 2FA (`multiOTP`) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Kepa Aldasoro** | Biltegi eta Stock Arduraduna | `JATETXEA\kepa_biltegi` | `Jatetxea2026!` | `4001` | Ez |

### 2.5. Zuzendaritza (`OU=Zuzendaritza`, `GRP_Kudeatzaileak`)

| Langilea | Kargua | Windows AD Erabiltzailea | AD Pasahitza | App PINa (Kudeaketa) | 2FA (`multiOTP`) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Ander Madinabeitia** | Zuzendaria | `JATETXEA\ander_m_zuz` | `Jatetxea2026!` | `5001` | Ez |
| **Joseba Ramos** | Zuzendaria | `JATETXEA\joseba_r_zuz` | `Jatetxea2026!` | `5002` | Ez |
| **Estebe Ormazabal** | Zuzendaria | `JATETXEA\estebe_o_zuz` | `Jatetxea2026!` | `5003` | Ez |

*(IT Administratzaileak: `anderu` [PIN `0001`, 2FA aktibatuta], `julen` [PIN `0002`], `iker` [PIN `0003`], `aratz` [PIN `0004`]).*

---

## 3. Erabiltzaile Bakoitzarekin Egiaztatu Beharrekoa

Saioa hastean (`jatetxea_logon.bat` / `jatetxea_logon.ps1` automatikoki exekutatzen da), rol bakoitzak honako hauek ikusi eta bete behar ditu:

| Rola | Ikusgai dauden karpetak (`Z:\` — ABE bidez) | Mahaigaineko lasterbideak | Baimen bereziak / Oharrak |
| :--- | :--- | :--- | :--- |
| **Zerbitzariak** (Jantokia + Barra) | `00_Aplikazioak\Zerbitzariak`<br>`02_Jantokia_Zerbitzariak`<br>`03_Barra`<br>`07_Komuna_Guztiontzat` | `1T_Jatetxea_SareKarpeta`<br>`1T_TPV_Zerbitzariak`<br>`1T_Barra_BDS` | Erabiltzaile estandarra (ez da tokiko administratzailea). |
| **Sukaldea** | `00_Aplikazioak\Sukaldea`<br>`04_Sukaldea`<br>`07_Komuna_Guztiontzat` | `1T_Jatetxea_SareKarpeta`<br>`1T_Sukaldea_KDS` | Erabiltzaile estandarra (ez da tokiko administratzailea). |
| **Biltegia** | `00_Aplikazioak\Biltegia`<br>`05_Biltegia`<br>`07_Komuna_Guztiontzat` | `1T_Jatetxea_SareKarpeta`<br>`1T_Biltegia_Stock` | Erabiltzaile estandarra (ez da tokiko administratzailea). |
| **Zuzendaritza** | **Guztiak** (`00`..`07` eta `00_Aplikazioak` barneko guztiak) | `1T_Jatetxea_SareKarpeta`, `1T_Kudeaketa_Mahaigaina`, `1T_Admin_IT_Zentrala`, `1T_TPV_Zerbitzariak`, `1T_Barra_BDS`, `1T_Sukaldea_KDS`, `1T_Biltegia_Stock` | Tokiko `Administradores` taldeko kidea. |

### Proba azkarrerako gomendatutako 5 kontuak
1. **Jantokia:** `JATETXEA\mikel_zerb` / `Jatetxea2026!` (TPV PIN: `1001`)
2. **Barra:** `JATETXEA\gorka_barra` / `Jatetxea2026!` (BDS PIN: `2001`)
3. **Sukaldea:** `JATETXEA\eneko_suk` / `Jatetxea2026!` (KDS PIN: `3002`)
4. **Biltegia:** `JATETXEA\kepa_biltegi` / `Jatetxea2026!` (Stock PIN: `4001`)
5. **Zuzendaritza:** `JATETXEA\ander_m_zuz` / `Jatetxea2026!` (Admin PIN: `5001`)

### Egiaztapen komando azkarrak (PowerShell-en saioa ireki ondoren)
```powershell
whoami /groups
net use
gpresult /R
```

---

## 4. Lotutako Dokumentuak
- [ActiveDirectory_Windows11Pro_konfigurazioa.md](./ActiveDirectory_Windows11Pro_konfigurazioa.md)
- [kredentzialak_zentrala.md](../../kredentzialak_zentrala.md)
- [winserver_barne_konfigurazioa.ps1](../../06_makina_birtual_sistema/scripts/winserver_barne_konfigurazioa.ps1)
