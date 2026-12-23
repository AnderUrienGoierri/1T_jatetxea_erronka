using System.Collections.Concurrent;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Jatetxea.Desktop.Models;

namespace Jatetxea.Desktop.UI;

/// <summary>
/// APIko produktu-irudiak eta haien cache lokala; gainerakoentzat irudi lokalak.
/// </summary>
public static class ProductImageCache
{
    private static readonly ConcurrentDictionary<string, Bitmap?> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly string BaseImagesDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Images");
    private static readonly string[] Extensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly HttpClient MediaClient = new() { Timeout = TimeSpan.FromSeconds(5) };

    private static readonly Dictionary<string, string> ExactNameImageMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["idiazabal_gazta_dastaketa"] = "platera_1",
        ["iberiar_urdaiazpiko_ezkur_jana"] = "platera_2",
        ["txangurro_kroketa_etxekoak_8_un"] = "platera_3",
        ["gildak_eta_antxoak_olio_epelekin"] = "platera_4",
        ["tolosako_babarrunak"] = "platera_5",
        ["porrusalda_bakailao_miguekin"] = "platera_6",
        ["sasoiko_barazki_menestra"] = "platera_7",
        ["onddo_eta_idiazabal_risotto_kremozua"] = "platera_8",
        ["txuleta_errea_kg"] = "platera_9",
        ["bakailaoa_bizkaitar_erara"] = "platera_10",
        ["legatz_errea_orio_erara"] = "platera_11",
        ["txipiroiak_beren_tintan"] = "platera_12",
        ["arkume_errea_labean"] = "platera_13",
        ["euskal_txerri_solomoa_gazta_saltsarekin"] = "platera_14",
        ["pantxineta_etxekoa"] = "platera_15",
        ["goxua_tradizionala"] = "platera_16",
        ["idiazabal_gazta_tarta_eztiarekin"] = "platera_17",
        ["etxeko_mamia_intxaur_eta_eztiarekin"] = "platera_18",
        ["arroz_esnea_kanelarekin"] = "platera_19",
        ["ur_mineral_naturala_1l"] = "platera_20",
        ["ur_mineral_gasduna_50cl"] = "platera_21",
        ["san_pellegrino_ur_gasduna_75cl"] = "platera_22",
        ["alzola_ur_botilatxoa_50cl"] = "platera_23",
        ["freskagarria_kola_laranja_limoia_33cl"] = "platera_24",
        ["etxeko_sagar_zuku_ekologikoa_25cl"] = "platera_25",
        ["tonika_premium_20cl"] = "platera_26",
        ["limonada_etxekoa_menta_freskoarekin"] = "platera_27",
        ["mosto_gorria_20cl"] = "platera_28",
        ["eskulangile_garagardoa_basqueland_33cl"] = "platera_29",
        ["garagardo_kana_zirriborroa_33cl"] = "platera_30",
        ["garagardo_zuritoa_20cl"] = "platera_31",
        ["garagardo_0_0_alkohol_gabea_33cl"] = "platera_32",
        ["peroni_nastro_azzurro_33cl"] = "platera_33",
        ["euskal_sagardo_naturala_75cl"] = "platera_34",
        ["bereziartua_sagardo_ekologikoa_75cl"] = "platera_35",
        ["sagardo_aparduna_extra_75cl"] = "platera_36",
        ["getariako_txakolina_d_o_75cl"] = "platera_37",
        ["errioxako_ardo_beltza_crianza_d_o_75cl"] = "platera_38",
        ["errioxako_ardo_beltza_erreserba_d_o_75cl"] = "platera_39",
        ["nafarroako_ardo_gorria_d_o_75cl"] = "platera_40",
        ["etxeko_ardoa_pitxerra_1l"] = "platera_41",
        ["chianti_classico_d_o_c_g_kopa"] = "platera_42",
        ["prosecco_valdobbiadene_kopa"] = "platera_43",
        ["kafe_ebakia_esnearekin"] = "platera_44",
        ["espresso_italiarra"] = "platera_45",
        ["cappuccino_krematsua"] = "platera_46",
        ["kafe_amerikanoa"] = "platera_47",
        ["carajillo_patxaranarekin"] = "platera_48",
        ["kamamila_infusio_naturala"] = "platera_49",
        ["te_berdea_menta_freskoarekin"] = "platera_50",
        ["te_beltza_earl_grey"] = "platera_51",
        ["poleo_menta_digestiboa"] = "platera_52",
        ["patxaran_tradizionala_kopa"] = "platera_53",
        ["limoncello_etxekoa_txupitoa"] = "platera_54",
        ["amaretto_di_saronno_kopa"] = "platera_55",
        ["orujo_belar_likorea_txupitoa"] = "platera_56",
        ["gin_tonic_premium"] = "platera_57",
        ["ron_kola_barcelo_brugal"] = "platera_58",
        ["whisky_kola_ginger_ale"] = "platera_59",
        ["vodka_limoi_laranja"] = "platera_60",
        ["aperol_spritz_italiarra"] = "platera_61",
        ["negroni_klasikoa"] = "platera_62",
        ["mojito_klasikoa"] = "platera_63",
        ["espresso_martini"] = "platera_64"
    };

    public static async Task PreloadAsync(IEnumerable<PlateraDto> platerak, Uri mediaBaseUri)
    {
        var keys = platerak.Select(p => p.IrudiErreferentzia)
            .Where(k => k != null && Regex.IsMatch(k, @"\Aplaterak/[A-Za-z0-9_-]+\.(jpg|jpeg|png|webp)\z"))
            .Distinct(StringComparer.Ordinal)
            .Cast<string>();
        await Task.WhenAll(keys.Select(key => LoadMediaAsync(key, mediaBaseUri)));
    }

    private static async Task LoadMediaAsync(string key, Uri mediaBaseUri)
    {
        string cacheKey = "media:" + key;
        if (Cache.ContainsKey(cacheKey)) return;
        string cacheDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Jatetxea", "ProductImages");
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(mediaBaseUri + key)));
        string path = Path.Combine(cacheDir, hash + ".jpg");
        try
        {
            byte[] data = await MediaClient.GetByteArrayAsync(new Uri(mediaBaseUri, key));
            using var stream = new MemoryStream(data);
            using var image = Image.FromStream(stream);
            var bitmap = new Bitmap(image);
            if (!Cache.TryAdd(cacheKey, bitmap)) bitmap.Dispose();
            Directory.CreateDirectory(cacheDir);
            await File.WriteAllBytesAsync(path, data);
            return;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException or ArgumentException or System.Runtime.InteropServices.ExternalException)
        {
            Trace.TraceWarning("Ezin izan da produktu-irudia eguneratu ({0}): {1}", key, ex.Message);
        }

        if (File.Exists(path))
        {
            var bitmap = LoadBitmapUnlocked(path);
            if (bitmap != null && !Cache.TryAdd(cacheKey, bitmap)) bitmap.Dispose();
        }
    }

    /// <summary>
    /// Plater edo edari baten irudia lortzen du cachetik (izen zehatzeko mapa lehenetsita).
    /// </summary>
    public static Bitmap? GetImage(PlateraDto platera)
    {
        // 0. Lehentasuna: 64 plater/edari ofizialen izen zehatzeko mapa (API/DB ID nahasketak eta cache zaharra saihesteko!)
        string slug = ToSlug(platera.Izena);
        if (ExactNameImageMap.TryGetValue(slug, out string? exactFile))
        {
            string platerakDir = Path.Combine(BaseImagesDir, "Platerak");
            var byExact = TryLoadFromFolder(platerakDir, exactFile);
            if (byExact != null) return byExact;
        }

        if (!string.IsNullOrEmpty(platera.IrudiErreferentzia)
            && Cache.TryGetValue("media:" + platera.IrudiErreferentzia, out var remoteImage)
            && remoteImage != null)
        {
            return remoteImage;
        }
        string cacheKey = $"p:{platera.Id}:{platera.Kategoria}:{platera.Izena}:{platera.IrudiErreferentzia}";
        return Cache.GetOrAdd(cacheKey, _ => ResolveImage(platera));
    }

    private static Bitmap? ResolveImage(PlateraDto p)
    {
        if (!Directory.Exists(BaseImagesDir)) return null;

        string platerakDir = Path.Combine(BaseImagesDir, "Platerak");
        string kategoriakDir = Path.Combine(BaseImagesDir, "Kategoriak");

        // 0. Maila: Izenaren araberako mapa zehatza (DB ID-en aldaketekiko immunea!)
        string slug = ToSlug(p.Izena);
        if (ExactNameImageMap.TryGetValue(slug, out string? exactFile))
        {
            var byExact = TryLoadFromFolder(platerakDir, exactFile);
            if (byExact != null) return byExact;
        }

        // 1. Maila: Izenaren slug zuzena fitxategi gisa
        var bySlug = TryLoadFromFolder(platerakDir, slug);
        if (bySlug != null) return bySlug;

        // 2. Maila: ID zehatza (platera_{id}.jpg/png)
        var byId = TryLoadFromFolder(platerakDir, $"platera_{p.Id}");
        if (byId != null) return byId;

        string? keywordFile = MapKeywordImage(p.Izena, p.Kategoria);
        if (!string.IsNullOrEmpty(keywordFile))
        {
            var byKeyword = TryLoadFromFolder(platerakDir, keywordFile);
            if (byKeyword != null) return byKeyword;
        }

        // 3. Maila: Kategoriaren irudia (Kategoriak/{kategoria}.jpg/png)
        string katSlug = ToSlug(p.Kategoria);
        var byKat = TryLoadFromFolder(kategoriakDir, katSlug);
        if (byKat != null) return byKat;

        // Kategoriaren alias fallback-a
        string? katAlias = MapCategoryAlias(p.Kategoria);
        if (!string.IsNullOrEmpty(katAlias))
        {
            return TryLoadFromFolder(kategoriakDir, katAlias);
        }

        return null;
    }

    private static Bitmap? TryLoadFromFolder(string dir, string baseName)
    {
        if (string.IsNullOrWhiteSpace(baseName) || !Directory.Exists(dir)) return null;

        foreach (string ext in Extensions)
        {
            string fullPath = Path.Combine(dir, baseName + ext);
            if (!File.Exists(fullPath)) continue;

            return Cache.GetOrAdd("file:" + fullPath, _ => LoadBitmapUnlocked(fullPath));
        }
        return null;
    }

    private static Bitmap? LoadBitmapUnlocked(string path)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            using var ms = new MemoryStream(bytes);
            using var temp = Image.FromStream(ms);
            return new Bitmap(temp);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Irudia "object-fit: cover" moduan marrazten du helburuko laukizuzenean (deformaziorik gabe).
    /// </summary>
    public static void DrawImageCover(Graphics g, Image img, RectangleF target)
    {
        if (target.Width <= 1 || target.Height <= 1 || img.Width <= 0 || img.Height <= 0) return;

        float targetRatio = target.Width / target.Height;
        float imgRatio = (float)img.Width / img.Height;

        RectangleF srcRect;
        if (imgRatio > targetRatio)
        {
            float srcW = img.Height * targetRatio;
            srcRect = new RectangleF((img.Width - srcW) / 2f, 0f, srcW, img.Height);
        }
        else
        {
            float srcH = img.Width / targetRatio;
            srcRect = new RectangleF(0f, (img.Height - srcH) / 2f, img.Width, srcH);
        }

        var prevInterp = g.InterpolationMode;
        var prevPixel = g.PixelOffsetMode;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(img, target, srcRect, GraphicsUnit.Pixel);
        g.InterpolationMode = prevInterp;
        g.PixelOffsetMode = prevPixel;
    }

    private static string? MapKeywordImage(string izena, string kategoria)
    {
        string s = ToSlug(izena);
        if (s.Contains("txuleta") || s.Contains("entrekot") || s.Contains("solomillo") || s.Contains("arkume") || s.Contains("haragi"))
            return "txuleta";
        if (s.Contains("bakailao") || s.Contains("legatz") || s.Contains("txipiroi") || s.Contains("arrain") || s.Contains("izokin") || s.Contains("pulpo") || s.Contains("olagarro"))
            return "bakailaoa";
        if (s.Contains("entsalada") || s.Contains("burrata") || s.Contains("barazki"))
            return "entsalada";
        if (s.Contains("kroket") || s.Contains("urdaiazpik") || s.Contains("txistor") || s.Contains("pintxo") || s.Contains("rabas"))
            return "sarrerakoa";
        if (s.Contains("pasta") || s.Contains("risotto") || s.Contains("zopa") || s.Contains("babarrun") || s.Contains("porrusalda"))
            return "lehena";
        if (s.Contains("gazta") || s.Contains("tarta") || s.Contains("tiramisu") || s.Contains("txokolate") || s.Contains("izozki") || s.Contains("flan") || s.Contains("mamia") || s.Contains("pantxineta"))
            return "postrea";
        if (s.Contains("txakolin") || s.Contains("zuri") || s.Contains("prosecco"))
            return "ardo_zuria";
        if (s.Contains("ardo") || s.Contains("chianti") || s.Contains("errioxa"))
            return "ardoak";
        if (s.Contains("sagardo"))
            return "sagardoak";
        if (s.Contains("garagardo") || s.Contains("peroni") || s.Contains("basqueland") || s.Contains("zurito") || s.Contains("kana"))
            return "garagardoak";
        if (s.Contains("cappuccino") || s.Contains("espresso") || s.Contains("kafe") || s.Contains("carajillo"))
            return "kafeak";
        if (s.Contains("te_") || s.StartsWith("te_") || s.Contains("kamamila") || s.Contains("poleo") || s.Contains("infusio"))
            return "infusioak";
        if (s.Contains("gin") || s.Contains("ron") || s.Contains("vodka") || s.Contains("whisky"))
            return "konbinatuak";
        if (s.Contains("mojito") || s.Contains("aperol") || s.Contains("negroni") || s.Contains("martini") || s.Contains("koktail"))
            return "koktailak";
        if (s.Contains("patxaran") || s.Contains("orujo") || s.Contains("limoncello") || s.Contains("amaretto") || s.Contains("likore"))
            return "likoreak";
        if (s.Contains("limonada") || s.Contains("zuku") || s.Contains("mosto") || s.Contains("tonika") || s.Contains("freskagarri") || s.Contains("kola"))
            return "freskagarriak";
        if (s.Contains("ur_") || s.Contains("ura") || s.Contains("alzola") || s.Contains("pellegrino"))
            return "urak";

        return null;
    }

    private static string? MapCategoryAlias(string kategoria)
    {
        string k = ToSlug(kategoria);
        if (k.Contains("sarrera") || k.Contains("hastek")) return "sarrerakoa";
        if (k.Contains("lehen")) return "lehena";
        if (k.Contains("bigarren") || k.Contains("haragi") || k.Contains("arrain")) return "bigarrena";
        if (k.Contains("postre")) return "postrea";
        return k;
    }

    public static string ToSlug(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        string normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        bool prevUnderscore = false;

        foreach (char c in normalized)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(c);
            if (cat == UnicodeCategory.NonSpacingMark) continue;

            char lower = char.ToLowerInvariant(c);
            if ((lower >= 'a' && lower <= 'z') || (lower >= '0' && lower <= '9'))
            {
                sb.Append(lower);
                prevUnderscore = false;
            }
            else if (!prevUnderscore && sb.Length > 0)
            {
                sb.Append('_');
                prevUnderscore = true;
            }
        }

        return sb.ToString().Trim('_');
    }
}
