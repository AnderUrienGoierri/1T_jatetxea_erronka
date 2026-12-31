using MySqlConnector;

namespace Jatetxea.Api.Services;

/// <summary>
/// MySQL datu-basearen konexioa atzeko planoan aldizka (denbora errealean)
/// monitorizatzen duen zerbitzua. Egoera aldatzean (itzali edo berriz piztu),
/// kontsolan abisu argia inprimatzen du berehala.
/// </summary>
public class DatuBaseaMonitorZerbitzua : BackgroundService
{
    private readonly IConfiguration _config;
    private string _connStr = string.Empty;

    private static readonly object StatusLock = new();
    private static bool _isKonektatuta = false;
    private static string _azkenEgoeraMezua = "Konexioa hasieratzen...";
    private static string? _azkenSalbuespenMota;
    private static DateTime _azkenEgiaztapena = DateTime.MinValue;
    private static string _zerbitzariaOharra = "jatetxea_mysql:3308";

    /// <summary>
    /// Uneko egoera orokorra (beste kontroladore edo endpoint-ek kontsultatu ahal izateko)
    /// </summary>
    public static bool IsKonektatuta
    {
        get { lock (StatusLock) return _isKonektatuta; }
        private set { lock (StatusLock) _isKonektatuta = value; }
    }

    public static string AzkenEgoeraMezua
    {
        get { lock (StatusLock) return _azkenEgoeraMezua; }
        private set { lock (StatusLock) _azkenEgoeraMezua = value; }
    }

    public static string? AzkenSalbuespenMota
    {
        get { lock (StatusLock) return _azkenSalbuespenMota; }
        private set { lock (StatusLock) _azkenSalbuespenMota = value; }
    }

    public static DateTime AzkenEgiaztapena
    {
        get { lock (StatusLock) return _azkenEgiaztapena; }
        private set { lock (StatusLock) _azkenEgiaztapena = value; }
    }

    public static string ZerbitzariaOharra
    {
        get { lock (StatusLock) return _zerbitzariaOharra; }
        private set { lock (StatusLock) _zerbitzariaOharra = value; }
    }

    public DatuBaseaMonitorZerbitzua(IConfiguration config)
    {
        _config = config;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        string? envConn = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING");
        _connStr = !string.IsNullOrWhiteSpace(envConn)
            ? envConn
            : (_config.GetConnectionString("Jatetxea") ?? _config.GetConnectionString("JatetxeaRoot") ?? "");

        try
        {
            var csb = new MySqlConnectionStringBuilder(_connStr);
            ZerbitzariaOharra = $"{csb.Server}:{csb.Port}";
        }
        catch { }

        bool? aurrekoEgoera = null;

        // Atzeko planoan aldizka (3 segundoro) egiaztatzen du
        while (!stoppingToken.IsCancellationRequested)
        {
            var (konektatuta, errorea, salbuespenMota) = await EgiaztatuKonexioaAsync(stoppingToken);

            AzkenEgiaztapena = DateTime.Now;
            IsKonektatuta = konektatuta;
            AzkenSalbuespenMota = salbuespenMota;

            // Egoera aldaketa gertatu denean bakarrik inprimatu kontsolan mezu deigarria
            if (aurrekoEgoera == null || aurrekoEgoera != konektatuta)
            {
                if (konektatuta)
                {
                    AzkenEgoeraMezua = $"MySQL datu-basea KONEKTATUTA dago ({ZerbitzariaOharra}).";
                    InprimatuKonektatuta(aurrekoEgoera != null);
                }
                else
                {
                    AzkenEgoeraMezua = $"MySQL datu-basea DESKONEKTATUTA dago ({ZerbitzariaOharra}): {errorea}";
                    InprimatuDeskonektatuta(errorea);
                }

                aurrekoEgoera = konektatuta;
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task<(bool Konektatuta, string? Errorea, string? SalbuespenMota)> EgiaztatuKonexioaAsync(
        CancellationToken ct)
    {
        try
        {
            var builder = new MySqlConnectionStringBuilder(_connStr)
            {
                ConnectionTimeout = 2 // 2 segundoko muga azkar detektatzeko
            };
            await using var conn = new MySqlConnection(builder.ConnectionString);
            await conn.OpenAsync(ct);
            return (true, null, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, ex.GetType().Name);
        }
    }

    private const string AnsiRed = "\u001b[91m";
    private const string AnsiGreen = "\u001b[92m";
    private const string AnsiReset = "\u001b[0m";

    private static void InprimatuKonektatuta(bool berreskuratua)
    {
        try { Console.ForegroundColor = ConsoleColor.Green; } catch { }
        Console.WriteLine();
        Console.WriteLine($"{AnsiGreen}=================================================================={AnsiReset}");
        if (berreskuratua)
        {
            Console.WriteLine($"{AnsiGreen}[{Jatetxea.Api.Helpers.OrduHelper.NowFormatted}] [DATU-BASEA BERRESKURATUA - KONEKTATUTA]{AnsiReset}");
            Console.WriteLine($"{AnsiGreen}   -> MySQL konexioa berriz ondo ezarri da ({ZerbitzariaOharra}).{AnsiReset}");
            Console.WriteLine($"{AnsiGreen}   -> APIak eskaerak modu normalean prozesatuko ditu.{AnsiReset}");
        }
        else
        {
            Console.WriteLine($"{AnsiGreen}[{Jatetxea.Api.Helpers.OrduHelper.NowFormatted}] [DATU-BASEA OK] MySQL konexioa ondo ezarri da!{AnsiReset}");
            Console.WriteLine($"{AnsiGreen}   -> Zerbitzaria: {ZerbitzariaOharra} | Datu-basea: jatetxea_db{AnsiReset}");
        }
        Console.WriteLine($"{AnsiGreen}=================================================================={AnsiReset}");
        Console.WriteLine();
        try { Console.ResetColor(); } catch { }
    }

    private static void InprimatuDeskonektatuta(string? errorea)
    {
        try { Console.ForegroundColor = ConsoleColor.Red; } catch { }
        Console.WriteLine();
        Console.WriteLine($"{AnsiRed}=================================================================={AnsiReset}");
        Console.WriteLine($"{AnsiRed}[{Jatetxea.Api.Helpers.OrduHelper.NowFormatted}] [ADI! DATU-BASEA ITZALI DA / DESKONEKTATUTA]{AnsiReset}");
        Console.WriteLine($"{AnsiRed}   -> Kausa: Ezin izan da MySQL-ra konektatu ({ZerbitzariaOharra}).{AnsiReset}");
        if (!string.IsNullOrWhiteSpace(errorea))
        {
            Console.WriteLine($"{AnsiRed}   -> Errore mezua: {errorea}{AnsiReset}");
        }
        Console.WriteLine($"{AnsiRed}   -> Konponbidea: 'docker compose up -d jatetxea-db' exekutatu datu-basea berriz pizteko.{AnsiReset}");
        Console.WriteLine($"{AnsiRed}=================================================================={AnsiReset}");
        Console.WriteLine();
        try { Console.ResetColor(); } catch { }
    }
}

