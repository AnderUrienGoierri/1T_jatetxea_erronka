using System.Text;

namespace Jatetxea.Desktop.Services;

/// <summary>
/// TPV aplikazioko eragiketa guztiak eguneroko .log fitxategi batean erregistratzen ditu
/// (fitxategi bat eguneko: logs/tpv_yyyy-MM-dd.log).
/// </summary>
public static class TpvLogger
{
    private static readonly object _lock = new();
    private static string _unekoLangilea = "Saioa-hasi-gabe";

    public static string LogsKarpeta => Path.Combine(AppContext.BaseDirectory, "logs");

    public static string UnekoFitxategiIzena => $"tpv_{DateTime.Now:yyyy-MM-dd}.log";

    public static string UnekoFitxategiBidea => Path.Combine(LogsKarpeta, UnekoFitxategiIzena);

    public static void EzarriLangilea(string? izena)
    {
        _unekoLangilea = string.IsNullOrWhiteSpace(izena) ? "Saioa-hasi-gabe" : izena.Trim();
    }

    public static void Info(string ekintza, string mezua) => Idatzi("INFO", ekintza, mezua);

    public static void Errorea(string ekintza, string mezua) => Idatzi("ERROREA", ekintza, mezua);

    private static void Idatzi(string maila, string ekintza, string mezua)
    {
        try
        {
            lock (_lock)
            {
                Directory.CreateDirectory(LogsKarpeta);
                string lerroa = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{maila}] [{_unekoLangilea}] [{ekintza}] {mezua}{Environment.NewLine}";
                File.AppendAllText(UnekoFitxategiBidea, lerroa, Encoding.UTF8);
            }
        }
        catch
        {
            // Log idazketak ez du inoiz TPV-aren lan-fluxua eten behar
        }
    }
}
