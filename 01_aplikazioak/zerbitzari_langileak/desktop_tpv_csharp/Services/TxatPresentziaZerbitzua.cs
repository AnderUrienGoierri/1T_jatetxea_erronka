using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Jatetxea.Desktop.Models;

namespace Jatetxea.Desktop.Services;

/// <summary>
/// Saioa hasita dagoen bitartean TCP Txat zerbitzariarekiko (:5555) konexio iraunkorra
/// mantentzen du: langilea online (puntu berdearekin) agertzeko eta irakurri gabeko
/// mezuen jakinarazpenak kudeatzeko, Txat leihoa itxita egonda ere.
/// </summary>
public sealed class TxatPresentziaZerbitzua : IDisposable
{
    private readonly LangileaDto _langilea;
    private readonly ApiService _api;
    private readonly object _writeLock = new();

    private TcpClient? _tcp;
    private StreamWriter? _writer;
    private StreamReader? _reader;
    private CancellationTokenSource? _cts;
    private bool _disposed;
    private bool _started;
    private bool _txatLeihoaIrekita;

    public bool IsAuthenticated { get; private set; }
    public string LastStatusInfo { get; private set; } = "TCP Socket zerbitzarira konektatzen...";
    public int UnreadCount { get; private set; }
    public JsonElement? LatestUserListPacket { get; private set; }

    public event Action<bool, string>? ConnectionStateChanged;
    public event Action<string, JsonElement>? PacketReceived;
    public event Action<int>? UnreadCountChanged;

    public TxatPresentziaZerbitzua(LangileaDto langilea, IApiService api)
    {
        _langilea = langilea;
        _api = (api as ApiService) ?? new ApiService();
    }

    public void Start()
    {
        if (_started || _disposed) return;
        _started = true;
        _ = Task.Run(KonektatuEtaEntzunAsync);
    }

    public void SetChatWindowOpen(bool open)
    {
        _txatLeihoaIrekita = open;
        if (open && UnreadCount != 0)
        {
            UnreadCount = 0;
            UnreadCountChanged?.Invoke(0);
        }
    }

    public async Task SendPacketAsync(object packet)
    {
        string json = JsonSerializer.Serialize(packet);
        await Task.Run(() =>
        {
            lock (_writeLock)
            {
                _writer?.WriteLine(json);
            }
        });
    }

    private string EbatziTxatHosta()
    {
        string? envHost = Environment.GetEnvironmentVariable("TXAT_HOST");
        if (!string.IsNullOrWhiteSpace(envHost)) return envHost.Trim();
        try
        {
            var uri = new Uri(_api.BaseUrl);
            if (!string.IsNullOrWhiteSpace(uri.Host) && uri.Host != "localhost" && uri.Host != "127.0.0.1")
                return uri.Host;
        }
        catch { }
        return "192.168.20.5";
    }

    private async Task KonektatuEtaEntzunAsync()
    {
        _cts = new CancellationTokenSource();
        CancellationToken ct = _cts.Token;

        string primaryHost = EbatziTxatHosta();
        var candidates = primaryHost == "127.0.0.1"
            ? new[] { "127.0.0.1", "192.168.20.5" }
            : new[] { primaryHost, "127.0.0.1" };

        while (!ct.IsCancellationRequested && !_disposed)
        {
            if (string.IsNullOrWhiteSpace(_api.UnekoPina))
            {
                IsAuthenticated = false;
                LastStatusInfo = "Ez dago txatera autentifikatzeko PIN aktiborik.";
                ConnectionStateChanged?.Invoke(false, LastStatusInfo);
                break;
            }

            TcpClient? connected = null;
            foreach (string host in candidates)
            {
                if (ct.IsCancellationRequested || _disposed) break;
                TcpClient? client = null;
                try
                {
                    client = new TcpClient();
                    using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    timeoutCts.CancelAfter(2500);
                    await client.ConnectAsync(host, 5555, timeoutCts.Token);
                    client.NoDelay = true;
                    connected = client;
                    break;
                }
                catch
                {
                    try { client?.Dispose(); } catch { }
                }
            }

            if (connected == null)
            {
                IsAuthenticated = false;
                LastStatusInfo = $"Ezin izan da TCP Txat Zerbitzarira (:5555) konektatu ({string.Join(", ", candidates)}).";
                ConnectionStateChanged?.Invoke(false, LastStatusInfo);
                try { await Task.Delay(5000, ct); } catch { break; }
                continue;
            }

            string? pin = _api.UnekoPina;
            if (string.IsNullOrWhiteSpace(pin))
            {
                try { connected.Dispose(); } catch { }
                IsAuthenticated = false;
                LastStatusInfo = "Ez dago txatera autentifikatzeko PIN aktiborik.";
                ConnectionStateChanged?.Invoke(false, LastStatusInfo);
                break;
            }

            _tcp = connected;
            var stream = _tcp.GetStream();
            _reader = new StreamReader(stream, new UTF8Encoding(false));
            _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };

            await SendPacketAsync(new
            {
                type = "AUTH_1T",
                mode = "JATETXEA_1T",
                username = _langilea.Erabiltzailea,
                password = pin
            });

            try
            {
                while (!ct.IsCancellationRequested && !_disposed && _reader != null)
                {
                    string? line = await _reader.ReadLineAsync(ct);
                    if (line == null) break;
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    using var doc = JsonDocument.Parse(line);
                    JsonElement root = doc.RootElement.Clone();
                    string type = root.TryGetProperty("type", out var tEl) ? tEl.GetString() ?? "" : "";

                    if (type == "AUTH_OK")
                    {
                        IsAuthenticated = true;
                        LastStatusInfo = $"Konektatuta TCP :5555 zerbitzarira ({_langilea.Izena})";
                        ConnectionStateChanged?.Invoke(true, LastStatusInfo);
                    }
                    else if (type == "AUTH_ERROR")
                    {
                        IsAuthenticated = false;
                        LastStatusInfo = root.TryGetProperty("errorMessage", out var eEl)
                            ? eEl.GetString() ?? "Autentifikazio errorea"
                            : "Autentifikazio errorea";
                        ConnectionStateChanged?.Invoke(false, LastStatusInfo);
                    }
                    else if (type == "USER_LIST")
                    {
                        LatestUserListPacket = root;
                    }
                    else if ((type == "MSG_GROUP" || type == "MSG_PRIVATE") && !_txatLeihoaIrekita)
                    {
                        string senderId = root.TryGetProperty("senderId", out var sEl) ? sEl.GetString() ?? "" : "";
                        if (!senderId.Equals(_langilea.Erabiltzailea, StringComparison.OrdinalIgnoreCase))
                        {
                            UnreadCount++;
                            UnreadCountChanged?.Invoke(UnreadCount);
                        }
                    }

                    PacketReceived?.Invoke(type, root);
                }
            }
            catch { }

            IsAuthenticated = false;
            LastStatusInfo = "Zerbitzariarekin konexioa eten da.";
            ConnectionStateChanged?.Invoke(false, LastStatusInfo);
            try { _tcp?.Close(); } catch { }
            _tcp = null;
            _reader = null;
            _writer = null;

            if (!ct.IsCancellationRequested && !_disposed)
            {
                try { await Task.Delay(4000, ct); } catch { break; }
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            lock (_writeLock) { _writer?.WriteLine("{\"type\":\"DISCONNECT\"}"); }
        }
        catch { }
        try { _cts?.Cancel(); } catch { }
        try { _tcp?.Close(); } catch { }
        try { _cts?.Dispose(); } catch { }
    }
}
