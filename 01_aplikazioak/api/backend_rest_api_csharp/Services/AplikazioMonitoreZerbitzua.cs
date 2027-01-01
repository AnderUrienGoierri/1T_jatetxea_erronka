using System.Collections.Concurrent;
using System.Globalization;
using System.Text;

namespace Jatetxea.Api.Services;

/// <summary>
/// APIra konektatzen diren bezero/aplikazio bakoitzaren egoera erregistratzen duen eredua.
/// </summary>
public class KonektatutakoAppInfo
{
    public string Id { get; set; } = string.Empty;
    public string Izena { get; set; } = string.Empty;
    public string Mota { get; set; } = string.Empty;
    public string Rola { get; set; } = string.Empty; // "Admin", "Jangela", "Barra", "Sukaldea", "Biltokia", "Kanpokoa / Web Publikoa"
    public string IpHelbidea { get; set; } = "-";
    public DateTime AzkenKonexioa { get; set; } = DateTime.MinValue;
    public string AzkenEskaera { get; set; } = "-";
    public int EskaerakGuztira { get; set; } = 0;

    /// <summary>
    /// Aplikazio honetan saioa hasi edo eskaerak egin dituzten erabiltzaileen zerrenda eta azken ordua.
    /// </summary>
    public ConcurrentDictionary<string, DateTime> Erabiltzaileak { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Azken 35 segundoetan eskaeraren bat egin badu, aplikazioa AKTIBO dagoela kontsideratzen da.
    /// </summary>
    public bool AktiboDago => AzkenKonexioa != DateTime.MinValue && (DateTime.UtcNow - AzkenKonexioa).TotalSeconds <= 35;

    public string Egoera
    {
        get
        {
            if (AzkenKonexioa == DateTime.MinValue) return "DESKONEKTATUTA";
            double seconds = (DateTime.UtcNow - AzkenKonexioa).TotalSeconds;
            if (seconds <= 35) return "AKTIBO";
            if (seconds <= 90) return "ISILIK";
            return "DESKONEKTATUTA";
        }
    }

    public string AzkenOrduaFormatua
    {
        get
        {
            if (AzkenKonexioa == DateTime.MinValue) return "Ez da konektatu";
            return Jatetxea.Api.Helpers.OrduHelper.ToEuskalHerriaOrdua(AzkenKonexioa);
        }
    }

    /// <summary>
    /// Azken 'segundoMuga' segundoetan jarduera izan duten erabiltzaile aktiboak itzultzen ditu (lehenetsia: 300 s / 5 min).
    /// </summary>
    public List<string> LortuErabiltzaileAktiboak(int segundoMuga = 300)
    {
        var muga = DateTime.UtcNow.AddSeconds(-segundoMuga);
        return Erabiltzaileak
            .Where(kv => kv.Value >= muga)
            .OrderByDescending(kv => kv.Value)
            .Select(kv => kv.Key)
            .ToList();
    }

    public string FormatErabiltzaileakTestua(int segundoMuga = 300)
    {
        var aktiboak = LortuErabiltzaileAktiboak(segundoMuga);
        if (aktiboak.Count == 0) return string.Empty;
        if (aktiboak.Count == 1) return $"Erabiltzailea: {aktiboak[0]}";
        return $"Erabiltzaileak: {string.Join(", ", aktiboak)} ({aktiboak.Count} langile)";
    }
}

/// <summary>
/// REST APIari egindako HTTP dei bakoitzaren log erregistroa.
/// </summary>
public class ApiEskaeraLogEntry
{
    public long Id { get; set; }
    public string Data { get; set; } = string.Empty;
    public string Ordua { get; set; } = string.Empty;
    public string Metodoa { get; set; } = string.Empty;
    public string Bidea { get; set; } = string.Empty;
    public int EgoeraKodea { get; set; }
    public long IraupenaMs { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string AppIzena { get; set; } = string.Empty;
    public string Rola { get; set; } = string.Empty;
    public string Ip { get; set; } = string.Empty;
    public string Erabiltzailea { get; set; } = "-";
    public string Lekua { get; set; } = "-";
    public string Makina { get; set; } = "-";
    public string WinErabiltzailea { get; set; } = "-";
}

/// <summary>
/// REST APIari eskaerak egiten dizkioten bezeroak (Admin, Jangela, Barra, Sukaldea, Biltokia)
/// denbora errealean identifikatu, rol bidez sailkatu, konektatutako erabiltzaileak zenbatu eta monitorizatzen dituen zerbitzu zentrala.
/// </summary>
public static class AplikazioMonitoreZerbitzua
{
    private static readonly ConcurrentDictionary<string, KonektatutakoAppInfo> Apps = new();
    private static readonly ConcurrentQueue<ApiEskaeraLogEntry> EskaeraLogak = new();
    private static long _logSekuentzia = 0;
    private static long _erroreakGuztira = 0;
    private const int MaxLogKopurua = 250;
    private const int MaxAppsKopurua = 100;
    private const int MaxErabiltzaileakPerApp = 50;
    private static readonly object LogFileLock = new();

    private static string GarbituLogTestua(string? balioa)
    {
        if (string.IsNullOrEmpty(balioa)) return string.Empty;
        var sb = new StringBuilder(balioa.Length);
        foreach (char c in balioa)
        {
            sb.Append(c is '\r' or '\n' || char.IsControl(c) ? ' ' : c);
        }
        return sb.ToString();
    }

    private static void GehituErabiltzaileaMugatuta(KonektatutakoAppInfo app, string erabiltzailea)
    {
        string garbia = GarbituLogTestua(erabiltzailea).Trim();
        if (string.IsNullOrWhiteSpace(garbia)) return;

        var orain = DateTime.UtcNow;
        if (!app.Erabiltzaileak.ContainsKey(garbia) && app.Erabiltzaileak.Count >= MaxErabiltzaileakPerApp)
        {
            var muga = orain.AddSeconds(-300);
            foreach (var zaharra in app.Erabiltzaileak.Where(kv => kv.Value < muga).Select(kv => kv.Key).ToList())
                app.Erabiltzaileak.TryRemove(zaharra, out _);

            if (app.Erabiltzaileak.Count >= MaxErabiltzaileakPerApp)
            {
                var zaharrena = app.Erabiltzaileak.OrderBy(kv => kv.Value).Select(kv => kv.Key).FirstOrDefault();
                if (zaharrena != null)
                    app.Erabiltzaileak.TryRemove(zaharrena, out _);
            }
        }

        app.Erabiltzaileak[garbia] = orain;
    }

    private static readonly string[] RolakOrdena = 
    { 
        "Admin", 
        "Jangela", 
        "Barra", 
        "Sukaldea", 
        "Biltokia", 
        "Kanpokoa / Web Publikoa" 
    };

    static AplikazioMonitoreZerbitzua()
    {
        HasieratuAppEzagunak();
    }

    private static void HasieratuAppEzagunak()
    {
        // 1. Admin
        ErregistratuAplikazioEredua("admin_it", "Admin IT Zentrala (Portu 5000)", "Web Panela (ASP.NET Core)", "Admin");
        ErregistratuAplikazioEredua("desktop_admin_kudeaketa", "Admin JavaFX Kudeaketa Desktop", "Desktop Java (JavaFX 21)", "Admin");

        // 2. Jangela
        ErregistratuAplikazioEredua("csharp_tpv", "C# TPV Areto & Kutxazaina", "Desktop C# (Windows Forms)", "Jangela");
        ErregistratuAplikazioEredua("android_komandera", "Android Zerbitzaria (Komandera)", "Mugikorra (Jetpack Compose)", "Jangela");
        ErregistratuAplikazioEredua("android_bezeroak", "Android Bezero Aplikazioa", "Mugikorra (Jetpack Compose)", "Jangela");

        // 3. Barra
        ErregistratuAplikazioEredua("desktop_barra_bds", "JavaFX Barra BDS", "Desktop Java (JavaFX 21)", "Barra");

        // 4. Sukaldea
        ErregistratuAplikazioEredua("desktop_sukaldea_kds", "JavaFX Sukaldea KDS", "Desktop Java (JavaFX 21)", "Sukaldea");
        ErregistratuAplikazioEredua("android_tv", "Android TV Sukaldea KDS", "Telebista (Compose TV)", "Sukaldea");

        // 5. Biltokia
        ErregistratuAplikazioEredua("desktop_biltegia_stock", "JavaFX Biltegia Stock", "Desktop Java (JavaFX 21)", "Biltokia");

        // 6. Kanpokoak / Web Publikoa
        ErregistratuAplikazioEredua("web_php", "Web PHP Frontend Publikoa", "Web Apache (PHP 8.4)", "Kanpokoa / Web Publikoa");
        ErregistratuAplikazioEredua("browser_client", "Web Nabigatzailea / Swagger UI", "Nabigatzailea", "Kanpokoa / Web Publikoa");
    }

    private static void ErregistratuAplikazioEredua(string id, string izena, string mota, string rola)
    {
        Apps.TryAdd(id, new KonektatutakoAppInfo
        {
            Id = id,
            Izena = izena,
            Mota = mota,
            Rola = rola,
            IpHelbidea = "-",
            AzkenKonexioa = DateTime.MinValue,
            AzkenEskaera = "-",
            EskaerakGuztira = 0
        });
    }

    /// <summary>
    /// Sarrerako HTTP eskaeratik aplikazioa identifikatzen du goiburu eta User-Agent bidez.
    /// </summary>
    public static string IdentifikatuAplikazioa(HttpContext context)
    {
        var headers = context.Request.Headers;

        // 1. Esplizituki X-App-Id goiburua bidali bada
        if (headers.TryGetValue("X-App-Id", out var appIdVal) && !string.IsNullOrWhiteSpace(appIdVal))
        {
            string id = appIdVal.ToString().ToLowerInvariant().Trim();
            if (id.Contains("biltegi") || id.Contains("stock")) return "desktop_biltegia_stock";
            if (id.Contains("barra") || id.Contains("bds")) return "desktop_barra_bds";
            if (id.Contains("sukalde") || id.Contains("kds")) return "desktop_sukaldea_kds";
            if (id.Contains("kudeaketa") || id.Contains("admin_javafx") || id.Contains("admin_desktop")) return "desktop_admin_kudeaketa";
            if (id.Contains("csharp") || id.Contains("tpv") || id.Contains("kutxazain")) return "csharp_tpv";
            if (id.Contains("android_komandera") || id.Contains("komandera_android") || id.Contains("android_zerbitzaria")) return "android_komandera";
            if (id.Contains("android_bezero") || id.Contains("bezeroak_android")) return "android_bezeroak";
            if (id.Contains("android_tv") || id.Contains("tv")) return "android_tv";
            if (id.Contains("web") || id.Contains("php")) return "web_php";
            if (id.Contains("admin")) return "admin_it";
            string safeId = GarbituLogTestua(id).Trim();
            return safeId.Length > 64 ? safeId[..64] : safeId;
        }

        // 2. X-App-Name goiburua
        if (headers.TryGetValue("X-App-Name", out var appNameVal) && !string.IsNullOrWhiteSpace(appNameVal))
        {
            string name = appNameVal.ToString().ToLowerInvariant();
            if (name.Contains("biltegi") || name.Contains("stock")) return "desktop_biltegia_stock";
            if (name.Contains("barra") || name.Contains("bds")) return "desktop_barra_bds";
            if (name.Contains("sukalde") || name.Contains("kds")) return "desktop_sukaldea_kds";
            if (name.Contains("kudeaketa")) return "desktop_admin_kudeaketa";
            if (name.Contains("c#") || name.Contains("tpv") || name.Contains("kutxazain")) return "csharp_tpv";
            if (name.Contains("komandera") || name.Contains("zerbitzari")) return "android_komandera";
            if (name.Contains("bezero")) return "android_bezeroak";
            if (name.Contains("tv")) return "android_tv";
            if (name.Contains("admin")) return "admin_it";
            if (name.Contains("php") || name.Contains("web")) return "web_php";
        }

        // 3. User-Agent bidezko detekzio automatikoa
        string userAgent = headers.UserAgent.ToString().ToLowerInvariant();
        string path = context.Request.Path.Value?.ToLowerInvariant() ?? "";

        if (userAgent.Contains("android-komandera") || userAgent.Contains("jatetxea.komandera") || userAgent.Contains("android_komandera"))
            return "android_komandera";

        if (userAgent.Contains("android-bezero") || userAgent.Contains("jatetxea.bezeroak"))
            return "android_bezeroak";

        if (userAgent.Contains("android-tv") || userAgent.Contains("sukaldea-tv"))
            return "android_tv";

        if (userAgent.Contains("jatetxea.desktop") || userAgent.Contains("csharp") || userAgent.Contains("windowsforms"))
            return "csharp_tpv";

        if (userAgent.Contains("kudeaketa"))
            return "desktop_admin_kudeaketa";

        if (userAgent.Contains("javafx") || userAgent.Contains("java-http-client") || userAgent.Contains("java/"))
        {
            if (path.Contains("lehengai") || path.Contains("stock")) return "desktop_biltegia_stock";
            if (path.Contains("barra")) return "desktop_barra_bds";
            if (path.Contains("langileak/sortu") || path.Contains("langileak/eguneratu")) return "desktop_admin_kudeaketa";
            return "desktop_sukaldea_kds";
        }

        if (userAgent.Contains("php") || userAgent.Contains("guzzle") || userAgent.Contains("jatetxea-web-php"))
            return "web_php";

        if (userAgent.Contains("adminzentrala") || headers.ContainsKey("X-Admin-User"))
            return "admin_it";

        // 4. Referer bidezko detekzioa
        string referer = headers.Referer.ToString().ToLowerInvariant();
        if (referer.Contains(":8085")) return "web_php";
        if (referer.Contains(":8086")) return "android_tv";
        if (referer.Contains(":5000")) return "admin_it";

        // 5. Nabigatzaile arrunta / Swagger
        if (userAgent.Contains("mozilla") || userAgent.Contains("chrome") || userAgent.Contains("safari"))
            return "browser_client";

        return "bezero_ezezaguna";
    }

    /// <summary>
    /// Eskaera berria erregistratzen du eta kontsolan zein log zerrendan denbora errealeko mezua gordetzen du.
    /// </summary>
    private static string NormalizatuMakinaIzena(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        string h = GarbituLogTestua(raw).Trim();
        string lower = h.ToLowerInvariant();
        if (lower.Contains("win-u1cn1h8s33s") || lower.Contains("winserv") || lower.Contains("server2025"))
            return "WinServ2025";
        if (lower.Contains("windows11") || lower.Contains("win11"))
            return "Win11Pro";
        if (lower.Contains("ubuntu") || lower.Contains("1taldea-dmz") || lower.Contains("dmz"))
            return "Ubuntu-DMZ";
        return h.Length > 14 ? h[..14] : h;
    }

    public static void ErregistratuEskaera(
        string appId,
        string ipHelbidea,
        string eskaeraBidea,
        string? erabiltzailea = null,
        int egoeraKodea = 200,
        long iraupenaMs = 0,
        string? clientHost = null,
        string? clientUser = null)
    {
        if (string.IsNullOrWhiteSpace(appId)) return;

        string cleanAppId = GarbituLogTestua(appId).Trim();
        if (cleanAppId.Length > 64) cleanAppId = cleanAppId[..64];
        if (!Apps.ContainsKey(cleanAppId) && Apps.Count >= MaxAppsKopurua)
            cleanAppId = "bezero_ezezaguna";

        string cleanIp = GarbituLogTestua(ipHelbidea).Trim();
        string cleanEskaera = GarbituLogTestua(eskaeraBidea).Trim();
        string? cleanErab = string.IsNullOrWhiteSpace(erabiltzailea) ? null : GarbituLogTestua(erabiltzailea).Trim();

        var parts = cleanEskaera.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        string metodoa = parts.Length > 0 ? GarbituLogTestua(parts[0]) : "HTTP";
        string bidea = parts.Length > 1 ? GarbituLogTestua(parts[1]) : cleanEskaera;
        bool daHealth = DaHealthKontsulta(bidea);

        var app = Apps.GetOrAdd(cleanAppId, id => new KonektatutakoAppInfo
        {
            Id = id,
            Izena = FormatAppIzena(id),
            Mota = "Kanpoko Bezeroa",
            Rola = FormatAppRola(id),
            IpHelbidea = cleanIp,
            AzkenKonexioa = DateTime.UtcNow,
            AzkenEskaera = daHealth ? "-" : cleanEskaera,
            EskaerakGuztira = 0
        });

        string? detektatutakoErab;
        string appIzena;
        string appRola;
        lock (app)
        {
            app.IpHelbidea = cleanIp;
            app.AzkenKonexioa = DateTime.UtcNow;

            if (!daHealth)
            {
                app.AzkenEskaera = cleanEskaera;
                app.EskaerakGuztira++;
            }

            if (!string.IsNullOrWhiteSpace(cleanErab))
            {
                GehituErabiltzaileaMugatuta(app, cleanErab);
            }

            detektatutakoErab = !string.IsNullOrWhiteSpace(cleanErab)
                ? cleanErab
                : null;
            appIzena = GarbituLogTestua(app.Izena);
            appRola = GarbituLogTestua(app.Rola);
        }

        // /health dei arruntak (200 OK) ez dira eskaera-kontagailuan edo log zerrendan pilatzen,
        // benetako API trafikoa soilik zenbatzeko (erroreak >= 400 bai erregistratzen dira).
        if (daHealth && egoeraKodea < 400)
        {
            return;
        }

        var orain = Jatetxea.Api.Helpers.OrduHelper.EuskalHerriaNow;
        string dataStr = orain.ToString("yyyy-MM-dd");
        string ordua = orain.ToString("HH:mm:ss.fff");
        long seq = Interlocked.Increment(ref _logSekuentzia);
        if (egoeraKodea >= 400)
        {
            Interlocked.Increment(ref _erroreakGuztira);
        }

        string safeErab = string.IsNullOrWhiteSpace(detektatutakoErab) ? "-" : GarbituLogTestua(detektatutakoErab);
        string lekua = GarbituLogTestua(DetektatuLekua());
        string normHost = NormalizatuMakinaIzena(clientHost);
        string safeMakina = string.IsNullOrWhiteSpace(normHost) ? "-" : normHost;
        string safeWinUser = string.IsNullOrWhiteSpace(clientUser) ? "-" : GarbituLogTestua(clientUser).Trim();

        EskaeraLogak.Enqueue(new ApiEskaeraLogEntry
        {
            Id = seq,
            Data = dataStr,
            Ordua = ordua,
            Metodoa = metodoa,
            Bidea = bidea,
            EgoeraKodea = egoeraKodea,
            IraupenaMs = iraupenaMs,
            AppId = app.Id,
            AppIzena = appIzena,
            Rola = appRola,
            Ip = cleanIp,
            Erabiltzailea = safeErab,
            Lekua = lekua,
            Makina = safeMakina,
            WinErabiltzailea = safeWinUser
        });

        while (EskaeraLogak.Count > MaxLogKopurua && EskaeraLogak.TryDequeue(out _)) { }

        string erabLog = !string.IsNullOrWhiteSpace(detektatutakoErab) ? $" [Erabiltzailea: {safeErab}]" : "";
        string hostLog = (safeMakina != "-" || safeWinUser != "-")
            ? $" [Host: {safeMakina} | Win: {safeWinUser}]"
            : "";
        Console.WriteLine($"[{dataStr} {ordua}] [{egoeraKodea}] [APP: {appIzena}]{erabLog}{hostLog} -> {cleanEskaera} ({iraupenaMs}ms, {lekua}, IP: {cleanIp})");

        if (!DaZarataPolling(metodoa, bidea))
        {
            IdatziEgunekoLogFitxategian(
                dataStr,
                ordua,
                egoeraKodea,
                appRola,
                appIzena,
                safeErab,
                cleanIp,
                cleanEskaera,
                iraupenaMs,
                lekua);
        }
    }

    public static string LortuLogKarpeta()
    {
        string? envPath = Environment.GetEnvironmentVariable("API_LOGS_PATH");
        if (!string.IsNullOrWhiteSpace(envPath))
            return envPath.Trim();

        string dir = Directory.GetCurrentDirectory();
        for (int i = 0; i < 5; i++)
        {
            string candidate = Path.Combine(dir, "logs");
            if (Directory.Exists(candidate))
                return candidate;

            var parent = Directory.GetParent(dir);
            if (parent == null) break;
            dir = parent.FullName;
        }

        return Path.Combine(Directory.GetCurrentDirectory(), "logs");
    }

    private static bool DaHealthKontsulta(string? bidea)
    {
        string p = (bidea ?? string.Empty).Split('?', 2)[0].Trim().ToLowerInvariant();
        return p is "/health" or "/osasuna" or "/api/v1/health" or "/api/v1/osasuna";
    }

    private static bool DaZarataPolling(string metodoa, string bidea)
    {
        if (!string.Equals(metodoa, "GET", StringComparison.OrdinalIgnoreCase))
            return false;

        string p = (bidea ?? string.Empty).Trim().ToLowerInvariant();
        return p is "/" or "/health" or "/osasuna" or "/api/v1/health" or "/api/v1/osasuna"
                or "/api/v1/aplikazioak-linean" or "/favicon.ico"
            || p.StartsWith("/api/v1/api-logak")
            || p.StartsWith("/swagger")
            || p.StartsWith("/openapi");
    }

    private static void IdatziEgunekoLogFitxategian(
        string dataStr,
        string ordua,
        int egoeraKodea,
        string rola,
        string appIzena,
        string erabiltzailea,
        string ipHelbidea,
        string eskaeraBidea,
        long iraupenaMs,
        string lekua)
    {
        try
        {
            string karpeta = LortuLogKarpeta();
            string fitxategia = Path.Combine(karpeta, $"jatetxea_{dataStr}.log");
            string lerroa = $"[{dataStr} {ordua}] [{egoeraKodea}] [ROLA: {GarbituLogTestua(rola)} | APP: {GarbituLogTestua(appIzena)}] [ERAB: {GarbituLogTestua(erabiltzailea)}] [IP: {GarbituLogTestua(ipHelbidea)}] {GarbituLogTestua(eskaeraBidea)} ({iraupenaMs}ms, {GarbituLogTestua(lekua)}){Environment.NewLine}";
            lock (LogFileLock)
            {
                Directory.CreateDirectory(karpeta);
                File.AppendAllText(fitxategia, lerroa, Encoding.UTF8);
            }
        }
        catch
        {
            // Log fitxategiko erroreak ez du inoiz API eskaera eten behar
        }
    }

    public static object LortuLogFitxategiak()
    {
        string karpeta = LortuLogKarpeta();
        if (!Directory.Exists(karpeta))
            return new { fitxategiak = Array.Empty<object>() };

        var fitxategiak = Directory.GetFiles(karpeta, "jatetxea_*.log")
            .Select(f => new FileInfo(f))
            .OrderByDescending(fi => fi.Name)
            .Select(fi => new
            {
                izena = fi.Name,
                data = fi.Name.Replace("jatetxea_", "").Replace(".log", ""),
                tamainaBytes = fi.Length,
                eguneratua = fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss")
            })
            .ToList();

        return new { fitxategiak };
    }

    public static (bool Badago, string FitxategiIzena, string Edukia) IrakurriLogFitxategia(string? data)
    {
        string targetDate = string.IsNullOrWhiteSpace(data)
            ? Jatetxea.Api.Helpers.OrduHelper.EuskalHerriaNow.ToString("yyyy-MM-dd")
            : data.Trim();

        if (!DateOnly.TryParseExact(targetDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            return (false, $"jatetxea_{targetDate}.log", string.Empty);

        string izena = $"jatetxea_{targetDate}.log";
        string bidea = Path.Combine(LortuLogKarpeta(), izena);
        if (!File.Exists(bidea))
            return (false, izena, string.Empty);

        lock (LogFileLock)
        {
            return (true, izena, File.ReadAllText(bidea, Encoding.UTF8));
        }
    }

    private static string DetektatuLekua()
    {
        string? env = Environment.GetEnvironmentVariable("API_LEKUA");
        if (!string.IsNullOrWhiteSpace(env)) return env.Trim();

        string machine = Environment.MachineName ?? "";
        if (machine.Contains("dmz", StringComparison.OrdinalIgnoreCase) ||
            machine.Contains("1taldea", StringComparison.OrdinalIgnoreCase) ||
            machine.Contains("rack", StringComparison.OrdinalIgnoreCase))
        {
            return "Rack Fisikoa";
        }
        return "VM / Lokala";
    }

    /// <summary>
    /// Erabiltzaile baten saio-hasiera zuzena aplikazio zehatz baten azpian erregistratzen du.
    /// </summary>
    public static void ErregistratuErabiltzailea(string appId, string erabiltzaileIzena)
    {
        if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(erabiltzaileIzena)) return;

        if (Apps.TryGetValue(appId, out var app))
        {
            lock (app)
            {
                GehituErabiltzaileaMugatuta(app, erabiltzaileIzena);
            }
        }
    }

    private static string FormatAppIzena(string id) => id switch
    {
        "admin_it" => "Admin IT Zentrala (Portu 5000)",
        "desktop_admin_kudeaketa" => "Admin JavaFX Kudeaketa Desktop",
        "csharp_tpv" => "C# TPV Areto & Kutxazaina",
        "android_komandera" => "Android Zerbitzaria (Komandera)",
        "android_bezeroak" => "Android Bezero Aplikazioa",
        "desktop_barra_bds" => "JavaFX Barra BDS",
        "desktop_sukaldea_kds" => "JavaFX Sukaldea KDS",
        "android_tv" => "Android TV Sukaldea KDS",
        "desktop_biltegia_stock" => "JavaFX Biltegia Stock",
        "web_php" => "Web PHP Frontend Publikoa",
        "browser_client" => "Web Nabigatzailea / Swagger UI",
        _ => $"Bezeroa ({id})"
    };

    private static string FormatAppRola(string id) => id switch
    {
        "admin_it" or "desktop_admin_kudeaketa" => "Admin",
        "csharp_tpv" or "android_komandera" or "android_bezeroak" => "Jangela",
        "desktop_barra_bds" => "Barra",
        "desktop_sukaldea_kds" or "android_tv" => "Sukaldea",
        "desktop_biltegia_stock" => "Biltokia",
        _ => "Kanpokoa / Web Publikoa"
    };

    public static object LortuEgoeraLaburpena()
    {
        int RolIndizea(string rola)
        {
            int idx = Array.IndexOf(RolakOrdena, rola);
            return idx >= 0 ? idx : 99;
        }

        var zerrenda = Apps.Values
            .Select(a =>
            {
                lock (a)
                {
                    var erab = a.LortuErabiltzaileAktiboak();
                    return new
                    {
                        id = a.Id,
                        izena = a.Izena,
                        mota = a.Mota,
                        rola = a.Rola,
                        ip = a.IpHelbidea,
                        aktiboDago = a.AktiboDago,
                        egoera = a.Egoera,
                        azkenEskaera = a.AzkenEskaera,
                        azkenOrdua = a.AzkenOrduaFormatua,
                        eskaerakGuztira = a.EskaerakGuztira,
                        erabiltzaileak = erab,
                        erabiltzaileKopurua = erab.Count,
                        erabiltzaileakTestua = a.FormatErabiltzaileakTestua()
                    };
                }
            })
            .OrderBy(a => RolIndizea(a.rola))
            .ThenByDescending(a => a.aktiboDago)
            .ThenBy(a => a.izena)
            .ToList();

        int aktiboak = zerrenda.Count(a => a.aktiboDago);

        return new
        {
            aktiboakGuztira = aktiboak,
            aplikazioakGuztira = zerrenda.Count,
            data = Jatetxea.Api.Helpers.OrduHelper.EuskalHerriaNow.ToString("yyyy-MM-dd HH:mm:ss"),
            rolak = RolakOrdena,
            aplikazioak = zerrenda
        };
    }

    /// <summary>
    /// Azken HTTP eskaeren log zerrenda itzultzen du (berrienetik zaharrenera).
    /// </summary>
    public static object LortuApiLogak(int limit = 150)
    {
        int mugatua = Math.Clamp(limit, 1, MaxLogKopurua);
        var logak = EskaeraLogak
            .Reverse()
            .Take(mugatua)
            .Select(l => new
            {
                id = l.Id,
                data = l.Data,
                ordua = l.Ordua,
                metodoa = l.Metodoa,
                bidea = l.Bidea,
                egoeraKodea = l.EgoeraKodea,
                iraupenaMs = l.IraupenaMs,
                appId = l.AppId,
                appIzena = l.AppIzena,
                rola = l.Rola,
                ip = l.Ip,
                erabiltzailea = l.Erabiltzailea,
                lekua = l.Lekua,
                makina = l.Makina,
                winErabiltzailea = l.WinErabiltzailea
            })
            .ToList();

        return new
        {
            guztira = Interlocked.Read(ref _logSekuentzia),
            erroreak = Interlocked.Read(ref _erroreakGuztira),
            datuBaseaKonektatuta = DatuBaseaMonitorZerbitzua.IsKonektatuta,
            data = Jatetxea.Api.Helpers.OrduHelper.EuskalHerriaNow.ToString("yyyy-MM-dd HH:mm:ss"),
            logak
        };
    }
}
