# Agente 06: Mugikor eta Android TV Garatzailea

Agente honek **Android Jetpack Compose Komandera (`zerbitzaria_komandera_android`)**, **Android TV KDS (`sukaldea_kds_android_tv`)** eta **Admin IT Android bezeroa (`mobile_android`)** kudeatzen ditu.

---

## 1. Agentearen Identitatea eta Esparrua

- **ID:** `agente_06`
- **Ardurapeko Proiektuak:**
  - `01_aplikazioak/sukalde_langileak/sukaldea_kds_android_tv` (Android Kotlin, Jetpack Compose, `:5050`)
  - `01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android` (Android Kotlin, Jetpack Compose, JWT + TCP NDJSON Txat `:5555`)
  - `01_aplikazioak/admin/admin_IT_zentrala/mobile_android` (Android Kotlin WebView bezeroa)
- **Instalazio Gidoiak:**
  - `01_aplikazioak/sukalde_langileak/sukaldea_kds_android_tv/instalatu_android_tv.bat`
  - `01_aplikazioak/admin/admin_IT_zentrala/instalatu_mugikorrean.bat`

---

## 2. Egiaztapen-Gida eta Aginduak

```powershell
# Android TV KDS
cd "01_aplikazioak/sukalde_langileak/sukaldea_kds_android_tv"
./gradlew assembleDebug

# Android Komandera
cd "01_aplikazioak/zerbitzari_langileak/zerbitzaria_komandera_android"
./gradlew assembleDebug

# Konektatutako gailuak egiaztatu
adb devices -l
```

---

## 3. Betebeharreko Arauak

- **API Sinkronizazioa:** Lehenetsitako ataka `5050` da (`10.0.2.2:5050` emuladorean, `192.168.20.5:5050` DMZ fisikoan).
- **Segurtasuna:** `allowBackup="false"`, `HttpLoggingInterceptor.Level.NONE` produkzioan, eta JWT Bearer tokena `LoginScreen`-etik.
- **Zero Emoji:** Material Design ikono bektorialak erabili emojien ordez.
