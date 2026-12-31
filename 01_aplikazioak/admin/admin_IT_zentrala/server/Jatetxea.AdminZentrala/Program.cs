using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Portua konfiguratu (ADMIN_IT_BIND_HOST lehenetsia: 127.0.0.1:5000 - IT Kontrol Zentrala)
string requestedBindHost = Environment.GetEnvironmentVariable("ADMIN_IT_BIND_HOST")?.Trim() ?? "127.0.0.1";
if (string.IsNullOrEmpty(requestedBindHost)) requestedBindHost = "127.0.0.1";
string? apiToken = Environment.GetEnvironmentVariable("ADMIN_IT_API_TOKEN")?.Trim();
if (string.IsNullOrEmpty(apiToken)) apiToken = null;

string? bindAuditWarning = null;
if (!IPAddress.TryParse(requestedBindHost, out var bindIp))
{
    bindAuditWarning = $"ADMIN_IT_BIND_HOST baliogabea ('{requestedBindHost}'); 127.0.0.1 helbidera itzultzen da.";
    Console.Error.WriteLine($"[SEGURTASUNA] {bindAuditWarning}");
    bindIp = IPAddress.Loopback;
}
else if (!IPAddress.IsLoopback(bindIp) && apiToken == null)
{
    bindAuditWarning = $"ADMIN_IT_BIND_HOST={bindIp} ukatu da ADMIN_IT_API_TOKEN ezarri gabe dagoelako; 127.0.0.1 helbidean lotzen da.";
    Console.Error.WriteLine($"[SEGURTASUNA] {bindAuditWarning}");
    bindIp = IPAddress.Loopback;
}

builder.WebHost.ConfigureKestrel(options =>
{
    options.Listen(bindIp, 5000);
});

// CORS localhost jatorrietara soilik mugatu
builder.Services.AddCors(options =>
{
    options.AddPolicy("LocalOnly", p => p
        .WithOrigins(
            "http://localhost:5000",
            "http://127.0.0.1:5000",
            "http://localhost:5001",
            "http://127.0.0.1:5001")
        .WithMethods("GET", "POST", "OPTIONS")
        .WithHeaders("Authorization", "Content-Type", "X-Admin-User"));
});
builder.Services.AddHttpClient("AppHealth", client => client.Timeout = TimeSpan.FromSeconds(2));

// Kalkulatu erroko karpeta dinamikoki eta sendo
static string LocateProjectRoot(string baseDir)
{
    string? cur = baseDir;
    while (!string.IsNullOrEmpty(cur))
    {
        if (File.Exists(Path.Combine(cur, "docker-compose.yml")) ||
            Directory.Exists(Path.Combine(cur, "01_aplikazioak")))
        {
            return cur;
        }
        var parent = Directory.GetParent(cur);
        if (parent == null) break;
        cur = parent.FullName;
    }
    return AppContext.BaseDirectory;
}

string projectRoot = LocateProjectRoot(builder.Environment.ContentRootPath);
if (!File.Exists(Path.Combine(projectRoot, "docker-compose.yml")))
{
    projectRoot = LocateProjectRoot(AppContext.BaseDirectory);
}

string webRootCandidate = Path.Combine(projectRoot, "01_aplikazioak", "admin", "admin_IT_zentrala", "server", "Jatetxea.AdminZentrala", "wwwroot");
if (Directory.Exists(webRootCandidate))
{
    builder.Environment.WebRootPath = webRootCandidate;
    builder.Environment.WebRootFileProvider = new PhysicalFileProvider(webRootCandidate);
}

var app = builder.Build();
var azkenAppJarduera = new ConcurrentDictionary<string, DateTimeOffset>(StringComparer.OrdinalIgnoreCase);
string? TryGetVmSshPassword()
{
    string? pw = Environment.GetEnvironmentVariable("JATETXEA_VM_SSH_PASSWORD")
        ?? Environment.GetEnvironmentVariable("JATETXEA_VM_SSH_PASSWORD", EnvironmentVariableTarget.User);
    return string.IsNullOrWhiteSpace(pw) ? null : pw;
}
const string ubuntuSshHostKey = "SHA256:l1krvo/cl5OMMOSPrWGu/Y0lDxgzfYxgGvT4Zmo43ss";
string[] allowedVms = { "Erronka-OPNsense", "Erronka-WinServer2025", "Erronka-Ubuntu", "Erronka-Windows11-Pro" };
var allowedDockerServices = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    "jatetxea-db", "jatetxea-api", "jatetxea-web", "jatetxea-chat", "jatetxea-kds-tv",
    "jatetxea-odoo", "db-odoo", "phpmyadmin", "adminer",
    "jatetxea_mysql", "jatetxea_api", "jatetxea_web_php", "jatetxea_chat", "jatetxea_kds_tv",
    "jatetxea_odoo_erp", "jatetxea_odoo_postgres", "jatetxea_phpmyadmin", "jatetxea_postgreSQL_adminer"
};
bool IsAllowedDockerName(string name) =>
    !string.IsNullOrWhiteSpace(name) &&
    !name.StartsWith('-') &&
    Regex.IsMatch(name, @"^[a-zA-Z0-9_.-]+$");

bool IsValidEnvId(string id) =>
    !string.IsNullOrWhiteSpace(id) &&
    Regex.IsMatch(id, @"^[a-zA-Z0-9_-]+$");

app.UseCors("LocalOnly");
if (apiToken != null)
{
    byte[] expectedTokenBytes = Encoding.UTF8.GetBytes(apiToken);
    app.Use(async (context, next) =>
    {
        if (HttpMethods.IsPost(context.Request.Method))
        {
            string authHeader = context.Request.Headers.Authorization.FirstOrDefault() ?? "";
            string provided = authHeader.StartsWith("Bearer ", StringComparison.Ordinal)
                ? authHeader["Bearer ".Length..]
                : "";
            byte[] providedBytes = Encoding.UTF8.GetBytes(provided);
            bool authorized = providedBytes.Length == expectedTokenBytes.Length &&
                CryptographicOperations.FixedTimeEquals(providedBytes, expectedTokenBytes);
            if (!authorized)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    Success = false,
                    Message = "Baimenik gabe (ADMIN_IT_API_TOKEN Bearer tokena beharrezkoa da)."
                });
                return;
            }
        }
        await next();
    });
}
app.UseDefaultFiles();
app.UseStaticFiles();

// Osasun egiaztapena
app.MapGet("/health", () => Results.Ok(new { status = "OK", app = "Admin IT Zentrala", port = 5000 }));

// Ziurtatu erroan (/) IT Kontrol Zentralaren web interfazea (index.html) irekitzen dela beti
app.MapGet("/", async (HttpContext context) =>
{
    string indexPath = Path.Combine(app.Environment.WebRootPath ?? "", "index.html");
    if (!File.Exists(indexPath))
    {
        indexPath = Path.Combine(projectRoot, "01_aplikazioak", "admin", "admin_IT_zentrala", "server", "Jatetxea.AdminZentrala", "wwwroot", "index.html");
    }
    if (!File.Exists(indexPath))
    {
        indexPath = Path.Combine(AppContext.BaseDirectory, "wwwroot", "index.html");
    }
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.SendFileAsync(indexPath);
});

// Oinarrizko bideak kalkulatu (docker-compose.yml biltegiaren erroan dago)
string dockerDir = projectRoot;
string envDir = Path.Combine(projectRoot, "02_azpiegitura_birtuala", "1T_Jatetxea_Entorno_Birtuala");
if (!Directory.Exists(envDir))
{
    envDir = Path.Combine(projectRoot, "1T_Jatetxea_Entorno_Birtuala");
}

string envJsonPath = Path.Combine(envDir, "config", "environments.json");
bool IsVirtualBoxProfile()
{
    try
    {
        if (!File.Exists(envJsonPath)) return false;
        using var config = JsonDocument.Parse(File.ReadAllText(envJsonPath));
        string? profile = config.RootElement.TryGetProperty("active_profile", out var ap) ? ap.GetString() : null;
        return string.Equals(profile, "vbox_erronka", StringComparison.OrdinalIgnoreCase);
    }
    catch
    {
        return false;
    }
}

HashSet<string> LoadAllowedEnvProfiles()
{
    var ids = new HashSet<string>(StringComparer.Ordinal);
    try
    {
        if (File.Exists(envJsonPath))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(envJsonPath));
            if (doc.RootElement.TryGetProperty("profiles", out var prfs) && prfs.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in prfs.EnumerateObject())
                {
                    if (IsValidEnvId(prop.Name)) ids.Add(prop.Name);
                }
            }
        }
    }
    catch { }
    return ids;
}

string vmDir = Path.Combine(projectRoot, "02_azpiegitura_birtuala", "erronka_egitura");
if (!Directory.Exists(vmDir))
{
    vmDir = Path.Combine(projectRoot, "erronka_egitura");
}

string labDir = Path.Combine(projectRoot, "03_laborategi_fisikoa");
if (!Directory.Exists(labDir))
{
    labDir = Path.Combine(projectRoot, "laborategi_fisikoa");
}
string vboxPath = @"C:\Program Files\Oracle\VirtualBox\VBoxManage.exe";

// Auditoretza log-a (hari-segurua)
var auditLock = new object();
var auditLogs = new List<AuditLogItem>();

void LogAction(string user, string action, string details)
{
    lock (auditLock)
    {
        auditLogs.Insert(0, new AuditLogItem(DateTime.Now.ToString("HH:mm:ss"), user, action, details));
        if (auditLogs.Count > 100) auditLogs.RemoveAt(auditLogs.Count - 1);
    }
}

if (bindAuditWarning != null)
{
    LogAction("Sistema", "SEGURTASUN_OHARRA", bindAuditWarning);
}

// ---------------------------------------------------------------------------
// 1. ADMIN TALDEAREN APIA
// ---------------------------------------------------------------------------
app.MapGet("/api/admins", () =>
{
    return Results.Ok(new[]
    {
        new { Id = "AnderU", Izena = "Ander Urien", Rola = "IT Lead / FullStack Arkitektoa" },
        new { Id = "Julen",  Izena = "Julen",       Rola = "Sare eta Suebaki Administratzailea" },
        new { Id = "Iker",   Izena = "Iker",        Rola = "Sistemen eta Birtualizazio Ingeniaria" },
        new { Id = "Aratz",  Izena = "Aratz",       Rola = "Zibersegurtasun eta Ebaluazio Teknikaria" }
    });
});

app.MapGet("/api/audit", () =>
{
    AuditLogItem[] snapshot;
    lock (auditLock)
    {
        snapshot = auditLogs.ToArray();
    }
    return Results.Ok(snapshot);
});

// ---------------------------------------------------------------------------
// 2. DOCKER KUDEAKETA APIA (BANAKA, GUZTIAK ETA FLUXU KOORDINATUA)
// ---------------------------------------------------------------------------
app.MapGet("/api/docker/status", async () =>
{
    try
    {
        var output = await RunCommandAsync("docker", "compose ps --format json", dockerDir);
        var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var containers = new List<object>();

        foreach (var l in lines)
        {
            try
            {
                using var doc = JsonDocument.Parse(l);
                var root = doc.RootElement;
                containers.Add(new
                {
                    Name = root.TryGetProperty("Name", out var n) ? n.GetString() : "",
                    Service = root.TryGetProperty("Service", out var s) ? s.GetString() : "",
                    State = root.TryGetProperty("State", out var st) ? st.GetString() : "",
                    Status = root.TryGetProperty("Status", out var su) ? su.GetString() : "",
                    Publishers = root.TryGetProperty("Publishers", out var pb) ? pb.ToString() : ""
                });
            }
            catch { }
        }

        if (containers.Count == 0)
        {
            var psOut = await RunCommandAsync("docker", "ps -a --filter \"name=jatetxea_\" --format \"{{.Names}}|{{.Status}}|{{.State}}|{{.Ports}}\"", dockerDir);
            foreach (var pl in psOut.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = pl.Split('|');
                if (parts.Length >= 3)
                {
                    containers.Add(new
                    {
                        Name = parts[0],
                        Service = parts[0].Replace("jatetxea_", ""),
                        State = parts[2],
                        Status = parts[1],
                        Publishers = parts.Length > 3 ? parts[3] : ""
                    });
                }
            }
        }

        bool dockerDaemonOk = !output.Contains("failed to connect to the docker API") && !output.Contains("error during connect");

        return Results.Ok(new
        {
            Success = true,
            DockerRunning = dockerDaemonOk,
            Containers = containers
        });
    }
    catch (Exception ex)
    {
        return Results.Ok(new { Success = false, DockerRunning = false, Error = ex.Message, Containers = Array.Empty<object>() });
    }
});

// Docker Daemon atzeko planoan piztu (minimizatuta / RAM aurreztuz)
app.MapPost("/api/docker/daemon/start", async (HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";

    // 1. Egiaztatu Docker martxan dagoen jada
    try
    {
        var checkOut = await RunCommandAsync("docker", "info --format \"{{.ServerVersion}}\"", dockerDir);
        if (!string.IsNullOrWhiteSpace(checkOut) && !checkOut.Contains("error") && !checkOut.Contains("failed to connect"))
        {
            LogAction(user, "DOCKER_DAEMON_CHECK", "Docker martxan dago jada.");
            return Results.Ok(new { Success = true, Message = "Docker martxan dago jada." });
        }
    }
    catch { }

    LogAction(user, "DOCKER_DAEMON_START", "Docker Desktop atzeko planoan (minimizatuta) pizten...");

    // 2. Docker Desktop bidea bilatu
    string[] posizioak = new[]
    {
        @"C:\Program Files\Docker\Docker\Docker Desktop.exe",
        Environment.ExpandEnvironmentVariables(@"%ProgramFiles%\Docker\Docker\Docker Desktop.exe"),
        Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Programs\Docker\Docker\Docker Desktop.exe")
    };

    string? dockerExe = posizioak.FirstOrDefault(File.Exists);

    if (dockerExe == null)
    {
        return Results.Ok(new { Success = false, Message = "Ez da 'Docker Desktop.exe' aurkitu sistema eragilean." });
    }

    try
    {
        // Docker Desktop abiarazi leiho nagusia ireki gabe (minimizatuta / atzean, RAM aurreztuz)
        var psi = new ProcessStartInfo
        {
            FileName = dockerExe,
            Arguments = "--unattended --minimized",
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Minimized
        };
        Process.Start(psi);
    }
    catch (Exception ex)
    {
        return Results.Ok(new { Success = false, Message = $"Errorea Docker Desktop abiaraztean: {ex.Message}" });
    }

    // 3. Itxaron Docker Daemon erantzuteko prest egon arte (gehienez 36 segundo)
    bool konektatuta = false;
    for (int i = 0; i < 18; i++)
    {
        await Task.Delay(2000);
        try
        {
            var infoOut = await RunCommandAsync("docker", "info --format \"{{.ServerVersion}}\"", dockerDir);
            if (!string.IsNullOrWhiteSpace(infoOut) && !infoOut.Contains("error") && !infoOut.Contains("failed to connect"))
            {
                konektatuta = true;
                break;
            }
        }
        catch { }
    }

    if (konektatuta)
    {
        LogAction(user, "DOCKER_DAEMON_OK", "Docker Desktop atzeko planoan arrakastaz konektatu da.");
        return Results.Ok(new { Success = true, Message = "Docker Desktop arrakastaz piztu da atzeko planoan (minimizatuta)!" });
    }

    return Results.Ok(new { Success = false, Message = "Docker Desktop abiarazteko agindua bidali da, baina oraindik kargatzen ari da. Eguneratu segundo batzuk barru." });
});

// Docker Desktop prozesuak itzali (RAM memoria askatzeko)
app.MapPost("/api/docker/daemon/stop", async (HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    LogAction(user, "DOCKER_DAEMON_STOP", "Docker Desktop itzaltzen eta memoria askatzen...");

    try
    {
        // Docker edukiontziak lehenengo gelditu modu ordenatuan
        await RunCommandAsync("docker", "compose stop", dockerDir);

        // Docker Desktop prozesuak gelditu
        await RunCommandAsync("powershell", "-NoProfile -Command \"Get-Process 'Docker Desktop','com.docker.backend','com.docker.build','docker-agent' -ErrorAction SilentlyContinue | Stop-Process -Force\"", dockerDir);

        LogAction(user, "DOCKER_DAEMON_STOP_OK", "Docker Desktop arrakastaz itzali da eta RAM memoria askatu da.");
        return Results.Ok(new { Success = true, Message = "Docker Desktop itzali da eta RAM memoria askatu da." });
    }
    catch (Exception ex)
    {
        return Results.Ok(new { Success = false, Message = $"Errorea Docker itzaltzean: {ex.Message}" });
    }
});

// Banakako ekintzak (start, stop, pause, unpause, restart)
app.MapPost("/api/docker/action/{service}/{action}", async (string service, string action, HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    action = action.ToLowerInvariant();

    var validActions = new[] { "start", "stop", "restart", "pause", "unpause" };
    if (!validActions.Contains(action))
    {
        return Results.BadRequest(new { Success = false, Message = "Ekintza baliogabea. Baimenduak: start, stop, restart, pause, unpause" });
    }

    if (!IsAllowedDockerName(service) || !allowedDockerServices.Contains(service))
    {
        return Results.BadRequest(new { Success = false, Message = $"Zerbitzu edo edukiontzi izena ez dago baimenduta: {service}" });
    }

    LogAction(user, $"DOCKER_{action.ToUpper()}", $"Zerbitzua: {service}");

    // Edukiontzi izena zerbitzu izenera mapatu
    string composeService = service.ToLowerInvariant() switch
    {
        "jatetxea_mysql" => "jatetxea-db",
        "jatetxea_api" => "jatetxea-api",
        "jatetxea_web_php" => "jatetxea-web",
        "jatetxea_chat" => "jatetxea-chat",
        "jatetxea_kds_tv" => "jatetxea-kds-tv",
        "jatetxea_odoo_erp" => "jatetxea-odoo",
        "jatetxea_odoo_postgres" => "db-odoo",
        "jatetxea_phpmyadmin" => "phpmyadmin",
        "jatetxea_postgresql_adminer" => "adminer",
        _ => service
    };

    string[] cmdArgs = (action == "start" && composeService == "jatetxea-api")
        ? new[] { "compose", "up", "-d", "--no-deps", "jatetxea-api" }
        : new[] { "compose", action, composeService };

    var outText = await RunCommandArgsAsync("docker", cmdArgs, dockerDir);
    if (outText.Contains("no such service") || outText.Contains("No such container"))
    {
        outText = await RunCommandArgsAsync("docker", new[] { action, service }, dockerDir);
    }

    // Datu-baseak abiaraztean kudeaketa web interfazeak ere ziurtatu
    if (action == "start")
    {
        if (composeService == "jatetxea-db")
        {
            _ = RunCommandArgsAsync("docker", new[] { "compose", "up", "-d", "phpmyadmin", "adminer" }, dockerDir);
        }
        else if (composeService == "db-odoo")
        {
            _ = RunCommandArgsAsync("docker", new[] { "compose", "up", "-d", "adminer" }, dockerDir);
        }
    }

    return Results.Ok(new { Success = true, Action = action, Service = service, Output = outText });
});

// Taldeko ekintzak (guztiak batera: up, down, pause, unpause, restart)
app.MapPost("/api/docker/all/{action}", async (string action, HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    action = action.ToLowerInvariant();

    string cmdArgs = action switch
    {
        "up" => "compose up -d",
        "down" => "compose down",
        "pause" => "compose pause",
        "unpause" => "compose unpause",
        "restart" => "compose restart",
        "stop" => "compose stop",
        "start" => "compose start",
        _ => "compose ps"
    };

    LogAction(user, $"DOCKER_ALL_{action.ToUpper()}", "Edukiontzi guztiak aldi berean kudeatzen");
    var outText = await RunCommandAsync("docker", cmdArgs, dockerDir);
    return Results.Ok(new { Success = true, Action = action, Output = outText });
});

// FLUXU KOORDINATUA: URRATSEZ URRATSEKO ABIARAZTE INTEGRALA
app.MapPost("/api/docker/flow/start", async (HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    LogAction(user, "FLUXU_KOORDINATUA_START", "Abiarazte koordinatua martxan (DB -> Backend -> Frontend)");

    var steps = new List<object>();

    // 1. URRATSA: Datu-Baseak (MySQL + PostgreSQL + phpMyAdmin + Adminer)
    var step1 = await RunCommandAsync("docker", "compose up -d jatetxea-db db-odoo phpmyadmin adminer", dockerDir);
    steps.Add(new { Phase = 1, Name = "Datu-Baseak (MySQL 3308, PostgreSQL 5432, phpMyAdmin 8081, Adminer 8082)", Status = "Martxan jarrita", Output = step1 });
    await Task.Delay(2500); // DB initializazio tartea

    // 2. URRATSA: Backend eta API Zentrala (.NET API + Chat)
    var step2 = await RunCommandAsync("docker", "compose up -d jatetxea-api jatetxea-chat", dockerDir);
    steps.Add(new { Phase = 2, Name = "Backend eta Negozio Logika (API 5050 & Chat TCP 5555)", Status = "Martxan jarrita", Output = step2 });
    await Task.Delay(2000);

    // 3. URRATSA: Bezeroak, Web Publikoa eta KDS Pantailak
    var step3 = await RunCommandAsync("docker", "compose up -d jatetxea-web jatetxea-kds-tv jatetxea-odoo", dockerDir);
    steps.Add(new { Phase = 3, Name = "Frontend eta Kudeaketa (Web PHP 8085, KDS TV 8086, Odoo 8070)", Status = "Martxan jarrita", Output = step3 });

    return Results.Ok(new { Success = true, Message = "Fluxu koordinatua arrakastaz burutu da.", Steps = steps });
});

// FLUXU KOORDINATUA: URRATSEZ URRATSEKO GELDITZE SEGURUA
app.MapPost("/api/docker/flow/stop", async (HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    LogAction(user, "FLUXU_KOORDINATUA_STOP", "Gelditze koordinatua martxan (Frontend -> Backend -> DB)");

    var steps = new List<object>();

    // 1. URRATSA: Frontendak itzali lehenik (eskaera berririk ez sartzeko)
    var step1 = await RunCommandAsync("docker", "compose stop jatetxea-web jatetxea-kds-tv jatetxea-odoo", dockerDir);
    steps.Add(new { Phase = 1, Name = "Frontendak Gelditu (Web, KDS TV, Odoo)", Output = step1 });

    // 2. URRATSA: Backend API eta Txata itzali
    var step2 = await RunCommandAsync("docker", "compose stop jatetxea-api jatetxea-chat", dockerDir);
    steps.Add(new { Phase = 2, Name = "Backend Zerbitzuak Gelditu (API, Chat)", Output = step2 });

    // 3. URRATSA: Datu-baseak segurtasunez ixtea (datu ustelkeria ekiditeko)
    var step3 = await RunCommandAsync("docker", "compose stop jatetxea-db db-odoo", dockerDir);
    steps.Add(new { Phase = 3, Name = "Datu-Baseak Seguru Itzali (MySQL, Postgres)", Output = step3 });

    return Results.Ok(new { Success = true, Message = "Gelditze koordinatua amaituta.", Steps = steps });
});

app.MapGet("/api/docker/logs/{service}", async (string service) =>
{
    if (!IsAllowedDockerName(service) || !allowedDockerServices.Contains(service))
    {
        return Results.BadRequest(new { Success = false, Message = $"Zerbitzu edo edukiontzi izena ez dago baimenduta: {service}" });
    }
    string composeService = service.ToLowerInvariant() switch
    {
        "jatetxea_mysql" => "jatetxea-db",
        "jatetxea_api" => "jatetxea-api",
        "jatetxea_web_php" => "jatetxea-web",
        "jatetxea_chat" => "jatetxea-chat",
        "jatetxea_kds_tv" => "jatetxea-kds-tv",
        "jatetxea_odoo_erp" => "jatetxea-odoo",
        "jatetxea_odoo_postgres" => "db-odoo",
        "jatetxea_phpmyadmin" => "phpmyadmin",
        "jatetxea_postgresql_adminer" => "adminer",
        _ => service
    };
    var outText = await RunCommandArgsAsync("docker", new[] { "compose", "logs", "--tail=60", composeService }, dockerDir);
    return Results.Ok(new { Service = service, Logs = outText });
});

// ---------------------------------------------------------------------------
// 3. VIRTUALBOX MAKINA BIRTUALEEN APIA
// ---------------------------------------------------------------------------
app.MapGet("/api/vbox/status", async () =>
{
    if (!File.Exists(vboxPath))
    {
        return Results.Ok(new { Success = false, Installed = false, Message = "VBoxManage.exe ez da aurkitu sisteman." });
    }

    try
    {
        var runningOut = await RunCommandAsync(vboxPath, "list runningvms", vmDir);
        var specs = new[]
        {
            new { Name = "Erronka-OPNsense",      SshPort = 2231, RdpPort = 0,    WebPort = 8443, ApiPort = 0    },
            new { Name = "Erronka-WinServer2025", SshPort = 2232, RdpPort = 3391, WebPort = 0,    ApiPort = 3309 },
            new { Name = "Erronka-Ubuntu",        SshPort = 2230, RdpPort = 0,    WebPort = 8088, ApiPort = 5051 },
            new { Name = "Erronka-Windows11-Pro", SshPort = 2222, RdpPort = 3392, WebPort = 0,    ApiPort = 0    }
        };

        var vmTasks = specs.Select(async s =>
        {
            bool isRunning = runningOut.Contains($"\"{s.Name}\"");
            int memMb = 0;
            int cpus = 0;
            int cpuCap = 100;
            int vramMb = 0;
            try
            {
                var info = await RunCommandAsync(vboxPath, $"showvminfo \"{s.Name}\" --machinereadable", vmDir);
                foreach (var line in info.Split('\n'))
                {
                    var trimmed = line.Trim();
                    if (trimmed.StartsWith("memory=") && int.TryParse(trimmed[7..], out int m)) memMb = m;
                    else if (trimmed.StartsWith("cpus=") && int.TryParse(trimmed[5..], out int c)) cpus = c;
                    else if (trimmed.StartsWith("cpuexecutioncap=") && int.TryParse(trimmed[16..], out int cap)) cpuCap = cap;
                    else if (trimmed.StartsWith("vram=") && int.TryParse(trimmed[5..], out int vr)) vramMb = vr;
                }
            }
            catch { }

            bool sshOpen = isRunning && s.SshPort > 0 && (await TestPortWithLatencyAsync("127.0.0.1", s.SshPort, 500)).Online;
            bool rdpOpen = isRunning && s.RdpPort > 0 && (await TestPortWithLatencyAsync("127.0.0.1", s.RdpPort, 500)).Online;
            bool webOpen = isRunning && s.WebPort > 0 && (await TestPortWithLatencyAsync("127.0.0.1", s.WebPort, 500)).Online;
            bool apiOpen = isRunning && s.ApiPort > 0 && (await TestPortWithLatencyAsync("127.0.0.1", s.ApiPort, 500)).Online;

            return new
            {
                Name = s.Name,
                Running = isRunning,
                Status = isRunning ? "Running" : "Stopped",
                MemoryMb = memMb,
                Cpus = cpus,
                CpuCap = cpuCap,
                VramMb = vramMb,
                SshPort = s.SshPort,
                SshOpen = sshOpen,
                RdpPort = s.RdpPort,
                RdpOpen = rdpOpen,
                WebPort = s.WebPort,
                WebOpen = webOpen,
                ApiPort = s.ApiPort,
                ApiOpen = apiOpen
            };
        });

        var vms = await Task.WhenAll(vmTasks);
        return Results.Ok(new { Success = true, Installed = true, Vms = vms, Host = HostMemoryHelper.GetHostResources() });
    }
    catch (Exception ex)
    {
        return Results.Ok(new { Success = false, Error = ex.Message });
    }
});

// Portatilaren RAM fisikoa, memoria birtuala (commit) eta CPU nukleoak denbora errealean
app.MapGet("/api/system/resources", () =>
{
    return Results.Ok(new { Success = true, Host = HostMemoryHelper.GetHostResources() });
});

// VirtualBox VM baten CPU muga (zuzenean edo itzalita) eta RAM/vCPU (itzalita) eguneratu
app.MapPost("/api/vbox/resources/{vm}", async (string vm, VmResourceUpdateRequest req, HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    string? matchedVm = allowedVms.FirstOrDefault(v => v.Equals(vm, StringComparison.OrdinalIgnoreCase));
    if (matchedVm == null)
    {
        return Results.BadRequest(new { Success = false, Message = $"Makina ezezaguna: {vm}" });
    }

    if (!File.Exists(vboxPath))
    {
        return Results.BadRequest(new { Success = false, Message = "VBoxManage.exe ez da aurkitu." });
    }

    try
    {
        var runningOut = await RunCommandAsync(vboxPath, "list runningvms", vmDir);
        bool isRunning = runningOut.Contains($"\"{matchedVm}\"");
        var changes = new List<string>();

        if (req.CpuCap.HasValue)
        {
            int cap = Math.Clamp(req.CpuCap.Value, 20, 100);
            string[] capArgs = isRunning
                ? new[] { "controlvm", matchedVm, "cpuexecutioncap", cap.ToString() }
                : new[] { "modifyvm", matchedVm, "--cpuexecutioncap", cap.ToString() };
            await RunCommandArgsAsync(vboxPath, capArgs, vmDir);
            changes.Add($"CPU muga %{cap}");
        }

        if (req.MemoryMb.HasValue || req.Cpus.HasValue)
        {
            if (isRunning)
            {
                return Results.BadRequest(new
                {
                    Success = false,
                    Message = "RAM edo vCPU aldatzeko, makina itzalita egon behar da. CPU muga (%) bakarrik alda daiteke martxan dagoenean."
                });
            }

            var modArgs = new List<string> { "modifyvm", matchedVm };
            if (req.MemoryMb.HasValue)
            {
                int mem = Math.Clamp(req.MemoryMb.Value, 512, 16384);
                modArgs.Add("--memory");
                modArgs.Add(mem.ToString());
                changes.Add($"RAM {mem} MB");
            }
            if (req.Cpus.HasValue)
            {
                int c = Math.Clamp(req.Cpus.Value, 1, Math.Max(1, Environment.ProcessorCount));
                modArgs.Add("--cpus");
                modArgs.Add(c.ToString());
                changes.Add($"{c} vCPU");
            }
            await RunCommandArgsAsync(vboxPath, modArgs, vmDir);
        }

        string summary = changes.Count > 0 ? string.Join(", ", changes) : "Aldaketarik ez";
        LogAction(user, "VBOX_RESOURCES", $"{matchedVm}: {summary}");
        return Results.Ok(new { Success = true, Message = $"{matchedVm} eguneratuta: {summary}" });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { Success = false, Message = ex.Message });
    }
});

// Urruneko sarbide zuzena ireki (SSH, RDP, WebGUI edo 06_makina_birtual_sistema karpeta)
app.MapPost("/api/vbox/connect/{vm}/{protocol}", (string vm, string protocol, HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    string proto = protocol.ToLowerInvariant();
    string? matchedVm = allowedVms.FirstOrDefault(v => v.Equals(vm, StringComparison.OrdinalIgnoreCase));

    string docsDir = Path.Combine(projectRoot, "06_makina_birtual_sistema");

    if (proto == "folder")
    {
        if (!string.Equals(vm, "docs", StringComparison.OrdinalIgnoreCase) && matchedVm == null)
        {
            return Results.BadRequest(new { Success = false, Message = $"Makina edo baliabide ezezaguna: {vm}" });
        }
        LogAction(user, "VBOX_CONNECT_FOLDER", $"Karpeta: {vm}");
        if (Directory.Exists(docsDir))
        {
            LaunchInteractiveProcess("explorer.exe", $"\"{docsDir}\"", docsDir);
            return Results.Ok(new { Success = true, Message = "06_makina_birtual_sistema karpeta irekita." });
        }
        return Results.BadRequest(new { Success = false, Message = "06_makina_birtual_sistema karpeta ez da aurkitu." });
    }

    if (matchedVm == null)
    {
        return Results.BadRequest(new { Success = false, Message = $"Makina ezezaguna: {vm}" });
    }

    string vmLower = matchedVm.ToLowerInvariant();
    LogAction(user, $"VBOX_CONNECT_{proto.ToUpperInvariant()}", $"Makina: {matchedVm}");

    if (proto == "rdp" && (vmLower.Contains("winserver") || vmLower.Contains("windows11")))
    {
        bool isWin11 = vmLower.Contains("windows11");
        int rdpPort = isWin11 ? 3392 : 3391;
        string rdpUser = isWin11 ? "JATETXEA\\anderu" : ".\\ander";
        string rdpFile = Path.Combine(Path.GetTempPath(), isWin11 ? "jatetxea_windows11.rdp" : "jatetxea_winserver2025.rdp");
        File.WriteAllText(rdpFile,
            $"full address:s:127.0.0.1:{rdpPort}\r\n" +
            $"username:s:{rdpUser}\r\n" +
            (isWin11 ? "enablecredsspsupport:i:0\r\n" : "") +
            "prompt for credentials:i:1\r\n" +
            "screen mode id:i:2\r\n" +
            "smart sizing:i:1\r\n" +
            "desktopwidth:i:1920\r\n" +
            "desktopheight:i:1080\r\n");

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{rdpFile}\"",
                UseShellExecute = true
            });
        }
        catch
        {
            LaunchInteractiveProcess("mstsc.exe", $"\"{rdpFile}\"", projectRoot);
        }

        return Results.Ok(new { Success = true, Message = $"{matchedVm} Control Remoto (RDP 127.0.0.1:{rdpPort}) irekita." });
    }

    if (proto == "ssh")
    {
        bool isWindows11 = vmLower == "erronka-windows11-pro";
        string sshHost = vmLower.Contains("opnsense")
            ? "root@127.0.0.1"
            : isWindows11 ? "1t-jatetxea@127.0.0.1" : "ander@127.0.0.1";
        int sshPort = isWindows11
            ? 2222
            : vmLower.Contains("opnsense")
            ? 2231
            : vmLower.Contains("winserver") ? 2232 : 2230;
        string sshOptions = isWindows11
            ? "-o StrictHostKeyChecking=ask -o IdentitiesOnly=yes -i \"$env:USERPROFILE\\.ssh\\id_ed25519\""
            : "-o StrictHostKeyChecking=no";

        string psScript = Path.Combine(Path.GetTempPath(), $"jatetxea_ssh_{matchedVm}.ps1");
        File.WriteAllText(psScript,
            "$env:SSH_ASKPASS_REQUIRE = 'never'\r\n" +
            $"$host.UI.RawUI.WindowTitle = '1T Jatetxea - {matchedVm} (PowerShell SSH)'\r\n" +
            $"Write-Host '======================================================' -ForegroundColor Cyan\r\n" +
            $"Write-Host '  1T JATETXEA - {matchedVm} (SSH :{sshPort})' -ForegroundColor Cyan\r\n" +
            "Write-Host '  Pasahitza eskatzen bada, idatzi; ez da pantailan agertuko.' -ForegroundColor DarkGray\r\n" +
            $"Write-Host '======================================================' -ForegroundColor Cyan\r\n" +
            $"ssh {sshOptions} -p {sshPort} {sshHost}\r\n" +
            "if ($LASTEXITCODE -ne 0) { Write-Host 'SSH konexioak huts egin du. Egiaztatu erabiltzailea, pasahitza eta makinaren egoera.' -ForegroundColor Red }\r\n");

        Process.Start(new ProcessStartInfo
        {
            FileName = "conhost.exe",
            Arguments = $"powershell.exe -NoExit -ExecutionPolicy Bypass -File \"{psScript}\"",
            WorkingDirectory = projectRoot,
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Normal
        });
        return Results.Ok(new { Success = true, Message = $"PowerShell SSH terminala irekita: ssh -p {sshPort} {sshHost}" });
    }

    if (proto == "web")
    {
        string url = vmLower.Contains("opnsense")
            ? "http://127.0.0.1:8443"
            : "http://127.0.0.1:8088";
        LaunchInteractiveProcess("cmd.exe", $"/c start \"\" \"{url}\"", projectRoot);
        return Results.Ok(new { Success = true, Message = $"Nabigatzailean irekita: {url}" });
    }

    if (proto == "api")
    {
        string url = vmLower.Contains("ubuntu")
            ? "http://127.0.0.1:5051/swagger"
            : "http://127.0.0.1:5051/health";
        LaunchInteractiveProcess("cmd.exe", $"/c start \"\" \"{url}\"", projectRoot);
        return Results.Ok(new { Success = true, Message = $"API dokumentazioa irekita: {url}" });
    }

    return Results.BadRequest(new { Success = false, Message = $"Protokolo ezezaguna: {protocol}" });
});

// 3 makina birtualetako zerbitzuen egoera erreala aztertu.
app.MapGet("/api/vbox/health-check", async () =>
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };

    async Task<object> ProbeHttp(string id, string name, string vm, string url)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var resp = await http.GetAsync(url);
            sw.Stop();
            string body = await resp.Content.ReadAsStringAsync();
            string detail = $"HTTP {(int)resp.StatusCode} ({resp.ReasonPhrase})";
            if (id == "dmz_api" && resp.IsSuccessStatusCode)
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(body);
                    string st = doc.RootElement.TryGetProperty("status", out var sEl) ? sEl.GetString() ?? "" : "";
                    string db = doc.RootElement.TryGetProperty("database", out var dEl) ? dEl.GetString() ?? "" : "";
                    string srv = doc.RootElement.TryGetProperty("server", out var svEl) ? svEl.GetString() ?? "" : "";
                    detail = $"{st} · DB: {db} ({srv})";
                }
                catch { }
            }
            return new { Id = id, Name = name, Vm = vm, Url = url, Online = resp.IsSuccessStatusCode, LatencyMs = sw.ElapsedMilliseconds, Detail = detail };
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new { Id = id, Name = name, Vm = vm, Url = url, Online = false, LatencyMs = sw.ElapsedMilliseconds, Detail = ex.Message };
        }
    }

    async Task<object> ProbeTcp(string id, string name, string vm, string host, int port, string okText)
    {
        var (online, ms) = await TestPortWithLatencyAsync(host, port, 1200);
        return new
        {
            Id = id,
            Name = name,
            Vm = vm,
            Url = $"{host}:{port}",
            Online = online,
            LatencyMs = ms,
            Detail = online ? okText : "Portua itxita edo makina itzalita"
        };
    }

    async Task<object> ProbePostgres()
    {
        string? ubuntuSshPassword = TryGetVmSshPassword();
        if (ubuntuSshPassword == null)
        {
            return new { Id = "dmz_postgres", Name = "DMZ PostgreSQL 15 (jatetxea_odoo)", Vm = "Erronka-Ubuntu", Url = "jatetxea_odoo_postgres:5432", Online = (bool?)null, LatencyMs = 0L, Detail = "JATETXEA_VM_SSH_PASSWORD ez dago konfiguratuta" };
        }
        var sw = Stopwatch.StartNew();
        bool? online = null;
        string detail;
        var psi = new ProcessStartInfo
        {
            FileName = "plink.exe",
            Arguments = $"-batch -hostkey \"{ubuntuSshHostKey}\" -P 2230 -pw \"{ubuntuSshPassword}\" ander@127.0.0.1 \"docker exec jatetxea_odoo_postgres pg_isready -q -h 127.0.0.1 -U odoo -d jatetxea_odoo\"",
            WorkingDirectory = projectRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        try
        {
            using var process = Process.Start(psi) ?? throw new InvalidOperationException("SSH prozesua ezin izan da abiarazi.");
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try
            {
                await process.WaitForExitAsync(timeout.Token);
                string error = await errorTask;
                await outputTask;
                if (process.ExitCode == 0)
                {
                    online = true;
                    detail = "PostgreSQL pg_isready: konexioak onartzen";
                }
                else if (process.ExitCode == 1 && string.IsNullOrWhiteSpace(error))
                {
                    online = false;
                    detail = "PostgreSQL ez dago prest";
                }
                else
                {
                    detail = "Ezin izan da PostgreSQL egoera egiaztatu (SSH edo Docker)";
                    Console.Error.WriteLine($"PostgreSQL egiaztapenak huts egin du (exit {process.ExitCode}): {error}");
                }
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
                detail = "PostgreSQL egiaztapenaren denbora agortu da";
                Console.Error.WriteLine(detail);
            }
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            detail = "Ezin izan da PostgreSQL egoera egiaztatu (SSH)";
            Console.Error.WriteLine($"PostgreSQL egiaztapenak huts egin du: {ex.Message}");
        }
        sw.Stop();
        return new { Id = "dmz_postgres", Name = "DMZ PostgreSQL 15 (jatetxea_odoo)", Vm = "Erronka-Ubuntu", Url = "jatetxea_odoo_postgres:5432", Online = online, LatencyMs = sw.ElapsedMilliseconds, Detail = detail };
    }

    var checks = await Task.WhenAll(
        ProbeHttp("dmz_api",       "DMZ REST API (.NET 10)",      "Erronka-Ubuntu",        "http://127.0.0.1:5051/health"),
        ProbeHttp("dmz_web",       "DMZ Web Publikoa (PHP 8.4)", "Erronka-Ubuntu",        "http://127.0.0.1:8088"),
        ProbeHttp("dmz_odoo",      "DMZ Odoo 17 ERP",            "Erronka-Ubuntu",        "http://127.0.0.1:8069/web/login"),
        ProbeTcp ("lan_mysql",     "LAN MySQL 8.4 (jatetxea_db)","Erronka-WinServer2025", "127.0.0.1", 3309, "MySQL TCP 3306/3309 aktibo"),
        ProbePostgres(),
        ProbeTcp ("lan_rdp",       "WinServer Control Remoto",   "Erronka-WinServer2025", "127.0.0.1", 3391, "RDP (3389/3391) prest"),
        ProbeTcp ("opnsense_gui",  "OPNsense WebGUI",            "Erronka-OPNsense",      "127.0.0.1", 8443, "WebGUI (:8443) portua irekita"),
        ProbeTcp ("opnsense_ssh",  "OPNsense SSH / Suebakia",    "Erronka-OPNsense",      "127.0.0.1", 2231, "SSH (2231) aktibo")
    );

    return Results.Ok(new
    {
        Success = true,
        CheckedAt = DateTime.Now.ToString("HH:mm:ss"),
        Checks = checks
    });
});

// VM barruko zerbitzuen kontrol zuzena (start / stop / restart SSH bidez)
app.MapPost("/api/vbox/service/{id}/{action}", async (string id, string action, HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    string svcId = id.ToLowerInvariant();
    string act = action.ToLowerInvariant();
    LogAction(user, $"VBOX_SVC_{act.ToUpperInvariant()}", $"Zerbitzua: {svcId}");

    string? pw = TryGetVmSshPassword();
    if (pw == null)
    {
        return Results.Json(new { Success = false, Message = "JATETXEA_VM_SSH_PASSWORD ez dago konfiguratuta." }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    string args = "";
    if (svcId == "dmz_api" || svcId == "dmz_web" || svcId == "dmz_odoo")
    {
        string container = svcId switch { "dmz_api" => "jatetxea_api_dmz", "dmz_odoo" => "jatetxea_odoo_erp", _ => "jatetxea_web_dmz" };
        string dockerAct = act switch { "start" => "start", "stop" => "stop", _ => "restart" };
        string remoteCmd = $"echo '{pw}' | sudo -S docker {dockerAct} {container}";
        args = $"-batch -hostkey \"SHA256:l1krvo/cl5OMMOSPrWGu/Y0lDxgzfYxgGvT4Zmo43ss\" -P 2230 -pw \"{pw}\" ander@127.0.0.1 \"{remoteCmd}\"";
    }
    else if (svcId == "lan_mysql" || svcId == "lan_rdp")
    {
        string winSvc = svcId == "lan_mysql" ? "MySQL84" : "TermService";
        string psAct = act switch { "start" => $"Start-Service {winSvc}", "stop" => $"Stop-Service {winSvc} -Force", _ => $"Restart-Service {winSvc} -Force" };
        args = $"-batch -hostkey \"SHA256:5So9tWeThNqWRGpW28u2N9xHh6KTArugyd+AMZVLQYU\" -P 2232 -pw \"{pw}\" ander@127.0.0.1 \"powershell -NoProfile -Command \\\"{psAct}\\\"\"";
    }
    else if (svcId == "opnsense_gui" || svcId == "opnsense_ssh")
    {
        string opnCmd = svcId == "opnsense_gui" ? "configctl webgui restart" : "configctl filter reload";
        args = $"-batch -hostkey \"SHA256:tGuOiRAvWDByTJmCP7Z1eb4uemlzOo4vju6ulbHSJnw\" -P 2231 -pw \"{pw}\" root@127.0.0.1 \"{opnCmd}\"";
    }
    else
    {
        return Results.BadRequest(new { Success = false, Message = $"Zerbitzu ezezaguna: {id}" });
    }

    string output = await RunCommandAsync("plink.exe", args, projectRoot);
    return Results.Ok(new { Success = true, Id = svcId, Action = act, Message = $"{svcId} -> {act} burututa.", Output = output });
});

// 3 makina birtualetako zuzeneko zerbitzuak eta Ubuntuko Docker egoera
app.MapGet("/api/vbox/live-services", async () =>
{
    string? pw = TryGetVmSshPassword();
    if (pw == null)
    {
        return Results.Ok(new
        {
            Success = false,
            Message = "JATETXEA_VM_SSH_PASSWORD ez dago konfiguratuta.",
            CheckedAt = DateTime.Now.ToString("HH:mm:ss"),
            Ubuntu = new { Online = false, Containers = Array.Empty<object>(), SystemServices = Array.Empty<object>(), Error = "JATETXEA_VM_SSH_PASSWORD ez dago konfiguratuta." },
            WinServer = new { Online = false, Services = Array.Empty<object>(), Error = "JATETXEA_VM_SSH_PASSWORD ez dago konfiguratuta." },
            Opnsense = new { Online = false, Services = Array.Empty<object>(), Error = "JATETXEA_VM_SSH_PASSWORD ez dago konfiguratuta." }
        });
    }
    const string hkUbuntu = ubuntuSshHostKey;
    const string hkWin    = "SHA256:5So9tWeThNqWRGpW28u2N9xHh6KTArugyd+AMZVLQYU";
    const string hkOpn    = "SHA256:tGuOiRAvWDByTJmCP7Z1eb4uemlzOo4vju6ulbHSJnw";

    static List<string> CleanLines(string raw) =>
        raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
           .Select(l => l.Trim())
           .Where(l => !string.IsNullOrWhiteSpace(l)
                    && !l.StartsWith("[sudo:", StringComparison.OrdinalIgnoreCase)
                    && !l.StartsWith("Keyboard-interactive", StringComparison.OrdinalIgnoreCase)
                    && !l.StartsWith("End of keyboard-interactive", StringComparison.OrdinalIgnoreCase)
                    && !l.StartsWith("#< CLIXML", StringComparison.OrdinalIgnoreCase)
                    && !l.StartsWith("<Objs ", StringComparison.OrdinalIgnoreCase))
           .ToList();

    var ubuntuTask = Task.Run(async () =>
    {
        string cmd = $"echo '{pw}' | sudo -S docker ps -a --format '{{{{.Names}}}}|{{{{.Image}}}}|{{{{.State}}}}|{{{{.Status}}}}|{{{{.Ports}}}}' 2>/dev/null; echo '---SYS---'; systemctl is-active docker ssh 2>/dev/null || true";
        string args = $"-batch -hostkey \"{hkUbuntu}\" -P 2230 -pw \"{pw}\" ander@127.0.0.1 \"{cmd}\"";
        var (success, raw, error) = await RunLiveServiceCommandAsync(args, projectRoot);
        if (!success)
            return new { Online = false, Containers = new List<object>(), SystemServices = new List<object>(), Error = error };
        var lines = CleanLines(raw);
        var containers = new List<object>();
        var sysServices = new List<object>();
        bool inSys = false;
        string[] sysNames = { "docker", "ssh" };
        int sysIdx = 0;
        foreach (var line in lines)
        {
            if (line == "---SYS---") { inSys = true; continue; }
            if (!inSys)
            {
                var p = line.Split('|');
                if (p.Length >= 4)
                {
                    string state = p[2].Trim().ToLowerInvariant();
                    containers.Add(new
                    {
                        Name = p[0].Trim(),
                        Image = p[1].Trim(),
                        State = state,
                        Status = p[3].Trim(),
                        Ports = p.Length >= 5 ? p[4].Trim() : "",
                        Running = state == "running"
                    });
                }
            }
            else if (sysIdx < sysNames.Length)
            {
                string st = line.Trim().ToLowerInvariant();
                sysServices.Add(new { Name = sysNames[sysIdx++], Status = st, Running = st == "active" });
            }
        }
        return new { Online = lines.Count > 0, Containers = containers, SystemServices = sysServices, Error = (string?)null };
    });

    var winTask = Task.Run(async () =>
    {
        string psScript = "$ProgressPreference='SilentlyContinue'; Get-Service MySQL84,DHCPServer,NTDS,LanmanServer,TermService,sshd -EA SilentlyContinue | ForEach-Object { \"$($_.Name)|$($_.Status)|$($_.DisplayName)\" }";
        string b64 = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(psScript));
        string args = $"-batch -hostkey \"{hkWin}\" -P 2232 -pw \"{pw}\" ander@127.0.0.1 \"powershell -NoProfile -NonInteractive -EncodedCommand {b64}\"";
        var (success, raw, error) = await RunLiveServiceCommandAsync(args, projectRoot);
        if (!success)
            return new { Online = false, Services = new List<object>(), Error = error };
        var services = new List<object>();
        foreach (var line in CleanLines(raw))
        {
            var p = line.Split('|');
            if (p.Length >= 3)
            {
                string st = p[1].Trim();
                services.Add(new
                {
                    Name = p[0].Trim(),
                    Status = st,
                    DisplayName = p[2].Trim(),
                    Running = st.Equals("Running", StringComparison.OrdinalIgnoreCase)
                });
            }
        }
        return new { Online = services.Count > 0, Services = services, Error = (string?)null };
    });

    var opnTask = Task.Run(async () =>
    {
        string args = $"-batch -hostkey \"{hkOpn}\" -P 2231 -pw \"{pw}\" root@127.0.0.1 \"pgrep -l 'lighttpd|unbound|sshd|kea|dhcpd|syslog-ng'\"";
        var (success, raw, error) = await RunLiveServiceCommandAsync(args, projectRoot);
        if (!success)
            return new { Online = false, Services = new List<object>(), Error = error };
        var lines = CleanLines(raw);
        var runningProcs = lines.Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "").ToHashSet(StringComparer.OrdinalIgnoreCase);
        var svcDefs = new (string Id, string Label, string[] Procs)[]
        {
            ("lighttpd",  "WebGUI (lighttpd)",    new[] { "lighttpd" }),
            ("unbound",   "DNS Resolver (unbound)",new[] { "unbound" }),
            ("sshd",      "SSH Zerbitzaria",       new[] { "sshd" }),
            ("dhcp",      "DHCP Zerbitzaria",      new[] { "kea-dhcp4", "dhcpd" }),
            ("syslog",    "Log Zerbitzaria",       new[] { "syslog-ng" })
        };
        var services = svcDefs.Select(d =>
        {
            bool up = d.Procs.Any(pr => runningProcs.Contains(pr));
            return (object)new { Name = d.Id, DisplayName = d.Label, Status = up ? "Running" : "Stopped", Running = up };
        }).ToList();
        return new { Online = lines.Count > 0, Services = services, Error = (string?)null };
    });

    await Task.WhenAll(ubuntuTask, winTask, opnTask);
    return Results.Ok(new
    {
        Success = true,
        CheckedAt = DateTime.Now.ToString("HH:mm:ss"),
        Ubuntu = ubuntuTask.Result,
        WinServer = winTask.Result,
        Opnsense = opnTask.Result
    });
});

// Ubuntuko Docker edukiontziaren kontrol zuzena (start / stop / restart)
app.MapPost("/api/vbox/docker/{container}/{action}", async (string container, string action, HttpContext ctx) =>
{
    if (!IsAllowedDockerName(container))
        return Results.BadRequest(new { Success = false, Message = "Edukiontzi izen baliogabea." });

    string act = action.ToLowerInvariant() switch { "start" => "start", "stop" => "stop", _ => "restart" };
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    LogAction(user, $"DOCKER_{act.ToUpperInvariant()}", $"Ubuntu Docker: {container}");

    string? pw = TryGetVmSshPassword();
    if (pw == null)
        return Results.Json(new { Success = false, Message = "JATETXEA_VM_SSH_PASSWORD ez dago konfiguratuta." }, statusCode: StatusCodes.Status503ServiceUnavailable);
    string remoteCmd = $"echo '{pw}' | sudo -S docker {act} {container} 2>&1";
    string output = await RunCommandArgsAsync("plink.exe", new[] { "-batch", "-hostkey", ubuntuSshHostKey, "-P", "2230", "-pw", pw, "ander@127.0.0.1", remoteCmd }, projectRoot);
    return Results.Ok(new { Success = true, Container = container, Action = act, Message = $"Docker {container} -> {act} burututa.", Output = output });
});

// Makina birtualetako zuzeneko log-ak eta erroreak irakurtzeko endpoint-a
app.MapGet("/api/vbox/logs/{target}", async (string target, int? lines) =>
{
    int n = Math.Clamp(lines ?? 60, 10, 200);
    string? pw = TryGetVmSshPassword();
    if (pw == null)
        return Results.Json(new { Success = false, Message = "JATETXEA_VM_SSH_PASSWORD ez dago konfiguratuta." }, statusCode: StatusCodes.Status503ServiceUnavailable);
    const string hkUbuntu = "SHA256:l1krvo/cl5OMMOSPrWGu/Y0lDxgzfYxgGvT4Zmo43ss";
    const string hkWin    = "SHA256:5So9tWeThNqWRGpW28u2N9xHh6KTArugyd+AMZVLQYU";
    const string hkOpn    = "SHA256:tGuOiRAvWDByTJmCP7Z1eb4uemlzOo4vju6ulbHSJnw";

    string args;
    string tgt = target.ToLowerInvariant();
    if (tgt == "ubuntu_api" || tgt == "ubuntu_web" || tgt == "ubuntu_odoo")
    {
        string container = tgt switch { "ubuntu_api" => "jatetxea_api_dmz", "ubuntu_odoo" => "jatetxea_odoo_erp", _ => "jatetxea_web_dmz" };
        string cmd = $"echo '{pw}' | sudo -S docker logs --tail {n} {container} 2>&1";
        args = $"-batch -hostkey \"{hkUbuntu}\" -P 2230 -pw \"{pw}\" ander@127.0.0.1 \"{cmd}\"";
    }
    else if (tgt == "ubuntu_syslog")
    {
        string cmd = $"echo '{pw}' | sudo -S journalctl -n {n} --no-pager -u docker -u ssh 2>&1";
        args = $"-batch -hostkey \"{hkUbuntu}\" -P 2230 -pw \"{pw}\" ander@127.0.0.1 \"{cmd}\"";
    }
    else if (tgt == "win_mysql")
    {
        string psScript = $"$ProgressPreference='SilentlyContinue'; $f = Get-ChildItem 'C:\\ProgramData\\MySQL\\MySQL Server 8.4\\Data\\*.err' -EA SilentlyContinue | Select-Object -First 1; if ($f) {{ Get-Content $f.FullName -Tail {n} }} else {{ 'Ez da MySQL .err fitxategirik aurkitu.' }}";
        string b64 = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(psScript));
        args = $"-batch -hostkey \"{hkWin}\" -P 2232 -pw \"{pw}\" ander@127.0.0.1 \"powershell -NoProfile -NonInteractive -EncodedCommand {b64}\"";
    }
    else if (tgt == "win_events")
    {
        string psScript = $"$ProgressPreference='SilentlyContinue'; Get-WinEvent -FilterHashtable @{{LogName='System','Application'; Level=1,2,3}} -MaxEvents {n} -EA SilentlyContinue | ForEach-Object {{ \"$($_.TimeCreated.ToString('yyyy-MM-dd HH:mm:ss')) [$($_.LevelDisplayName)] $($_.ProviderName): $(($_.Message -replace '[\\r\\n]+',' ').Trim())\" }}";
        string b64 = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(psScript));
        args = $"-batch -hostkey \"{hkWin}\" -P 2232 -pw \"{pw}\" ander@127.0.0.1 \"powershell -NoProfile -NonInteractive -EncodedCommand {b64}\"";
    }
    else if (tgt == "opn_system" || tgt == "opn_filter")
    {
        string logFile = tgt == "opn_system" ? "/var/log/system/latest.log" : "/var/log/filter/latest.log";
        args = $"-batch -hostkey \"{hkOpn}\" -P 2231 -pw \"{pw}\" root@127.0.0.1 \"tail -n {n} {logFile}\"";
    }
    else
    {
        return Results.BadRequest(new { Success = false, Message = $"Log iturri ezezaguna: {target}" });
    }

    string raw = await RunCommandAsync("plink.exe", args, projectRoot);
    var logLines = raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
        .Where(l => !l.StartsWith("[sudo:", StringComparison.OrdinalIgnoreCase)
                 && !l.StartsWith("Keyboard-interactive", StringComparison.OrdinalIgnoreCase)
                 && !l.StartsWith("End of keyboard-interactive", StringComparison.OrdinalIgnoreCase)
                 && !l.StartsWith("#< CLIXML", StringComparison.OrdinalIgnoreCase)
                 && !l.StartsWith("<Objs ", StringComparison.OrdinalIgnoreCase))
        .ToList();

    int errCount = logLines.Count(l =>
        System.Text.RegularExpressions.Regex.IsMatch(l, @"\b(error|err|fail|failed|exception|critical|fatal|denied|refused|unhealthy|warn|warning|block)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase));

    return Results.Ok(new
    {
        Success = true,
        Target = tgt,
        CheckedAt = DateTime.Now.ToString("HH:mm:ss"),
        Lines = logLines,
        ErrorCount = errCount
    });
});

app.MapPost("/api/vbox/start-all", async (HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    LogAction(user, "VBOX_START_ALL", "VirtualBox 3 makinak headless moduan abiarazten");

    string scriptPath = Path.Combine(vmDir, "hasi_makinak_headless.ps1");
    if (File.Exists(scriptPath))
    {
        _ = Task.Run(() => RunCommandAsync("powershell", $"-ExecutionPolicy Bypass -File \"{scriptPath}\"", vmDir));
        return Results.Ok(new { Success = true, Message = "Makinak atzeko planoan abiarazten ari dira." });
    }

    string[] vms = { "Erronka-Ubuntu", "Erronka-OPNsense", "Erronka-WinServer2025" };
    foreach (var vm in vms)
    {
        _ = RunCommandAsync(vboxPath, $"startvm \"{vm}\" --type headless", vmDir);
    }
    return Results.Ok(new { Success = true, Message = "VBoxManage bidez abiarazten (headless)." });
});

// VirtualBox makinak pantailarekin (GUI / Normal) abiarazteko endpoint berria
app.MapPost("/api/vbox/start-all-gui", async (HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    LogAction(user, "VBOX_START_ALL_GUI", "VirtualBox 3 makinak pantailarekin (GUI) abiarazten");

    string[] vms = { "Erronka-OPNsense", "Erronka-WinServer2025", "Erronka-Ubuntu" };
    foreach (var vm in vms)
    {
        _ = RunCommandAsync(vboxPath, $"startvm \"{vm}\" --type gui", vmDir);
    }
    return Results.Ok(new { Success = true, Message = "VirtualBox makinak pantaila irekiaz abiarazten ari dira." });
});

// Banakako makina birtualen kontrola (GUI ireki, Headless, ACPI Gelditu, Reset, Pause, Resume)
app.MapPost("/api/vbox/action/{vm}/{action}", async (string vm, string action, HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    string? matchedVm = allowedVms.FirstOrDefault(v => v.Equals(vm, StringComparison.OrdinalIgnoreCase));
    if (matchedVm == null)
    {
        return Results.BadRequest(new { Success = false, Message = $"Makina ezezaguna: {vm}" });
    }
    action = action.ToLowerInvariant();
    string[]? cmdArgs = action switch
    {
        "start-gui" => new[] { "startvm", matchedVm, "--type", "gui" },
        "start-headless" => new[] { "startvm", matchedVm, "--type", "headless" },
        "stop" => new[] { "controlvm", matchedVm, "acpipowerbutton" },
        "reset" => new[] { "controlvm", matchedVm, "reset" },
        "pause" => new[] { "controlvm", matchedVm, "pause" },
        "resume" => new[] { "controlvm", matchedVm, "resume" },
        "poweroff" => new[] { "controlvm", matchedVm, "poweroff" },
        _ => null
    };
    if (cmdArgs == null)
    {
        return Results.BadRequest(new { Success = false, Message = $"Ekintza ezezaguna: {action}" });
    }

    LogAction(user, $"VBOX_{action.ToUpper()}", $"Makina: {matchedVm}");
    string result = await RunCommandArgsAsync(vboxPath, cmdArgs, vmDir);
    return Results.Ok(new { Success = true, Vm = matchedVm, Action = action, Output = result });
});

app.MapPost("/api/vbox/stop-all", async (HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    LogAction(user, "VBOX_STOP_ALL", "VirtualBox makinak segurtasunez gelditzen (ACPI)");

    string[] vms = { "Erronka-WinServer2025", "Erronka-Ubuntu", "Erronka-OPNsense" };
    foreach (var vm in vms)
    {
        _ = RunCommandAsync(vboxPath, $"controlvm \"{vm}\" acpipowerbutton", vmDir);
    }
    return Results.Ok(new { Success = true, Message = "Itzaltze seinalea (ACPI) bidalita makina guztiei." });
});

// ---------------------------------------------------------------------------
// 3.1 APLIKAZIOAK EXEKUTATZEKO / IREKITZEKO ENDPOINT-A (WEB & MAHAIGAINA & MUGIKORRAK)
// ---------------------------------------------------------------------------
app.MapPost("/api/apps/launch/{appId}", async (string appId, HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    LogAction(user, "APP_LAUNCH", $"Aplikazioa exekutatzen: {appId}");

    string appsDir = Path.Combine(projectRoot, "01_aplikazioak");

    switch (appId.ToLowerInvariant())
    {
        case "web":
        case "jatetxea-web":
        case "web_php":
            if (IsVirtualBoxProfile())
                return Results.Ok(new { Success = true, IsUrl = true, Url = "http://127.0.0.1:8088/", Message = "Ubuntuko VMaren weba irekitzen (8088)." });
            _ = Task.Run(async () =>
            {
                await RunCommandAsync("docker", "compose up -d jatetxea-db jatetxea-api jatetxea-web", dockerDir);
            });
            return Results.Ok(new { Success = true, IsUrl = true, Url = "http://localhost:8085", Message = "Web PHP bezeroa abiarazten eta irekitzen (8085)..." });

        case "odoo":
        case "jatetxea-odoo":
        case "odoo_erp":
            _ = Task.Run(async () =>
            {
                await RunCommandAsync("docker", "compose up -d db-odoo jatetxea-odoo", dockerDir);
            });
            return Results.Ok(new { Success = true, IsUrl = true, Url = "http://localhost:8070", Message = "1T Jatetxea Odoo 17 ERP irekitzen (8070)..." });

        case "kds_tv":
        case "jatetxea-kds-tv":
            _ = Task.Run(async () =>
            {
                await RunCommandAsync("docker", "compose up -d jatetxea-kds-tv", dockerDir);
            });
            return Results.Ok(new { Success = true, IsUrl = true, Url = "http://localhost:8086", Message = "Sukaldeko KDS TV pantaila irekitzen (8086)..." });

        case "android_tv":
        case "kds_android":
        case "sukaldea_kds_android_tv":
            string androidPath = Directory.Exists(Path.Combine(appsDir, "sukalde_langileak", "sukaldea_kds_android_tv"))
                ? Path.Combine(appsDir, "sukalde_langileak", "sukaldea_kds_android_tv")
                : Path.Combine(appsDir, "sukaldea_kds_android_tv");
            if (Directory.Exists(androidPath))
            {
                string[] studioCandidates = new[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "android-studio", "bin", "studio64.exe"),
                    @"C:\Program Files\Android\Android Studio\bin\studio64.exe",
                    @"C:\Program Files\Android Studio\bin\studio64.exe"
                };
                string? studioExe = studioCandidates.FirstOrDefault(File.Exists);
                if (studioExe != null)
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/c start \"Android Studio - Sukaldea KDS\" \"{studioExe}\" \"{androidPath}\"",
                        WorkingDirectory = androidPath,
                        UseShellExecute = true
                    });
                    return Results.Ok(new { Success = true, IsUrl = false, Message = "Sukaldea Android TV (Jetpack Compose) proiektua Android Studion irekita." });
                }
                else
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/c start explorer.exe \"{androidPath}\"",
                        WorkingDirectory = androidPath,
                        UseShellExecute = true
                    });
                    return Results.Ok(new { Success = true, IsUrl = false, Message = "Sukaldea Android TV (Jetpack Compose) proiektuaren karpeta irekita." });
                }
            }
            return Results.Ok(new { Success = false, Message = "sukaldea_kds_android_tv karpeta ez da aurkitu." });

        case "zerbitzaria_android":
        case "zerbitzaria_komandera_android":
        case "komandera_android":
            string komanderaPath = Directory.Exists(Path.Combine(appsDir, "zerbitzari_langileak", "zerbitzaria_komandera_android"))
                ? Path.Combine(appsDir, "zerbitzari_langileak", "zerbitzaria_komandera_android")
                : Path.Combine(appsDir, "zerbitzaria_komandera_android");
            if (Directory.Exists(komanderaPath))
            {
                string[] studioCandidates = new[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "android-studio", "bin", "studio64.exe"),
                    @"C:\Program Files\Android\Android Studio\bin\studio64.exe",
                    @"C:\Program Files\Android Studio\bin\studio64.exe"
                };
                string? studioExe = studioCandidates.FirstOrDefault(File.Exists);
                if (studioExe != null)
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/c start \"Android Studio - Zerbitzaria Komandera\" \"{studioExe}\" \"{komanderaPath}\"",
                        WorkingDirectory = komanderaPath,
                        UseShellExecute = true
                    });
                    return Results.Ok(new { Success = true, IsUrl = false, Message = "Zerbitzaria Komandera Android (Jetpack Compose) proiektua Android Studion irekita." });
                }
                else
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/c start explorer.exe \"{komanderaPath}\"",
                        WorkingDirectory = komanderaPath,
                        UseShellExecute = true
                    });
                    return Results.Ok(new { Success = true, IsUrl = false, Message = "Zerbitzaria Komandera Android (Jetpack Compose) proiektuaren karpeta irekita." });
                }
            }
            return Results.Ok(new { Success = false, Message = "zerbitzaria_komandera_android karpeta ez da aurkitu." });

        case "api":
        case "jatetxea-api":
        case "backend_api":
        case "backend_rest_api_csharp":
        case "swagger":
            if (IsVirtualBoxProfile())
                return Results.Ok(new { Success = true, IsUrl = true, Url = "http://127.0.0.1:5051/", Message = "Ubuntuko VMaren REST APIa irekitzen (5051)." });
            // 1. REST APIa bakarrik abiarazi Dockerren (datu-basea itzalita badago ere martxan jartzeko)
            _ = RunCommandAsync("docker", "compose up -d --no-deps jatetxea-api", dockerDir);

            // 2. Kontsolako terminal-leiho erreala abiarazi zuzenean logak bistaratzeko
            string apiDir = Directory.Exists(Path.Combine(appsDir, "api", "backend_rest_api_csharp"))
                ? Path.Combine(appsDir, "api", "backend_rest_api_csharp")
                : Path.Combine(appsDir, "backend_rest_api_csharp");
            string batPath = Path.Combine(apiDir, "hasi_api_kontsola.bat");

            if (File.Exists(batPath))
            {
                LaunchInteractiveProcess(batPath, "", apiDir);
            }

            return Results.Ok(new { Success = true, IsUrl = true, Url = "http://localhost:5050/", Message = "ASP.NET Core REST API eta kontsolako logak irekita." });

        case "api_terminal":
        case "api_logs":
        case "api_console":
            string apiDirTerm = Directory.Exists(Path.Combine(appsDir, "api", "backend_rest_api_csharp"))
                ? Path.Combine(appsDir, "api", "backend_rest_api_csharp")
                : Path.Combine(appsDir, "backend_rest_api_csharp");
            string ps1PathTerm = Path.Combine(apiDirTerm, "hasi_api_kontsola.ps1");
            string batPathTerm = Path.Combine(apiDirTerm, "hasi_api_kontsola.bat");

            // PowerShell bidez (pwsh edo powershell) zuzenean terminalean ireki
            if (File.Exists(ps1PathTerm))
            {
                LaunchPowerShellScript(ps1PathTerm, apiDirTerm);
                return Results.Ok(new { Success = true, IsUrl = false, Message = "ASP.NET Core REST APIren terminaleko pantaila (PowerShell) irekita." });
            }
            if (File.Exists(batPathTerm))
            {
                LaunchInteractiveProcess(batPathTerm, "", apiDirTerm);
                return Results.Ok(new { Success = true, IsUrl = false, Message = "ASP.NET Core REST APIren terminaleko pantaila irekita." });
            }
            return Results.Ok(new { Success = false, Message = "hasi_api_kontsola.ps1 fitxategia ez da aurkitu." });

        case "chat":
        case "jatetxea-chat":
            _ = Task.Run(async () =>
            {
                await RunCommandAsync("docker", "compose up -d jatetxea-chat", dockerDir);
            });
            return Results.Ok(new { Success = true, IsUrl = false, Message = "Barne Txat zerbitzaria abiarazten (TCP :5555)." });

        case "phpmyadmin":
        case "mysql_web":
        case "mysql":
            _ = Task.Run(async () =>
            {
                await RunCommandAsync("docker", "compose up -d jatetxea-db phpmyadmin", dockerDir);
            });
            return Results.Ok(new { Success = true, IsUrl = true, Url = "http://localhost:8081", Message = "phpMyAdmin MySQL kudeatzailea abiarazten eta irekitzen (8081)..." });

        case "mysql_raw":
        case "mysql_socket":
            return Results.Ok(new { Success = true, IsUrl = true, Url = "http://localhost:3308", Message = "MySQL zerbitzariaren socket/TCP ataka gordina (3308) irekitzen (soilik zerbitzua martxan dagoela egiaztatzeko)..." });

        case "adminer":
        case "postgres_web":
        case "postgres":
            _ = Task.Run(async () =>
            {
                await RunCommandAsync("docker", "compose up -d db-odoo adminer", dockerDir);
            });
            return Results.Ok(new { Success = true, IsUrl = true, Url = "http://localhost:8082/?pgsql=db-odoo&username=odoo&db=jatetxea_odoo", Message = "Adminer PostgreSQL kudeatzailea abiarazten eta irekitzen (8082)..." });

        case "opnsense":
        case "opnsense_web":
            return Results.Ok(new { Success = true, IsUrl = true, Url = "http://127.0.0.1:8443/", Message = "OPNsense WebGUI irekita (http://127.0.0.1:8443/)." });

        case "csharp":
        case "desktop_csharp":
        case "desktop_tpv_csharp":
        case "tpv":
            string csharpDir = Directory.Exists(Path.Combine(appsDir, "zerbitzari_langileak", "desktop_tpv_csharp"))
                ? Path.Combine(appsDir, "zerbitzari_langileak", "desktop_tpv_csharp")
                : Path.Combine(appsDir, "desktop_csharp");
            try
            {
                foreach (var p in Process.GetProcessesByName("Jatetxea.Desktop"))
                {
                    try { p.Kill(); } catch { }
                }
            }
            catch { }

            string[] csharpExeCandidates = new[]
            {
                Path.Combine(csharpDir, "bin", "Release", "net10.0-windows", "Jatetxea.Desktop.exe"),
                Path.Combine(csharpDir, "bin", "Debug", "net10.0-windows", "Jatetxea.Desktop.exe"),
                Path.Combine(csharpDir, "bin", "Release", "net10.0-windows", "win-x64", "Jatetxea.Desktop.exe"),
                Path.Combine(csharpDir, "bin", "Debug", "net10.0-windows", "win-x64", "Jatetxea.Desktop.exe")
            };

            string? csharpExe = csharpExeCandidates
                .Where(File.Exists)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();

            // Egiaztatu iturburu-koderen bat (.cs / .csproj / appsettings.json) .exe baino berriagoa den
            string csharpProject = Path.Combine(csharpDir, "Jatetxea.Desktop.csproj");
            bool needsRebuild = csharpExe == null;
            if (!needsRebuild && Directory.Exists(csharpDir))
            {
                DateTime exeTime = File.GetLastWriteTimeUtc(csharpExe!);
                DateTime latestSource = Directory.EnumerateFiles(csharpDir, "*.*", SearchOption.AllDirectories)
                    .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                             && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                             && (f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                              || f.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
                              || f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                              || f.EndsWith(".resx", StringComparison.OrdinalIgnoreCase)))
                    .Select(File.GetLastWriteTimeUtc)
                    .DefaultIfEmpty(DateTime.MinValue)
                    .Max();
                if (latestSource > exeTime) needsRebuild = true;
            }

            if (needsRebuild && File.Exists(csharpProject))
            {
                await RunCommandAsync("dotnet", $"build \"{csharpProject}\" -c Release", csharpDir);
                csharpExe = csharpExeCandidates
                    .Where(File.Exists)
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .FirstOrDefault();
            }

            if (csharpExe != null && File.Exists(csharpExe))
            {
                string csharpBinDir = Path.GetDirectoryName(csharpExe)!;
                LaunchInteractiveProcess(csharpExe, "", csharpBinDir);
                return Results.Ok(new { Success = true, IsUrl = false, Message = $"C# TPV Areto & Kutxazaina (azken bertsioa) ireki da: {Path.GetFileName(Path.GetDirectoryName(csharpBinDir))}" });
            }

            string csharpBat = Path.Combine(csharpDir, "hasi_tpv_mahaigaina.bat");
            if (File.Exists(csharpBat))
            {
                LaunchInteractiveProcess(csharpBat, "", csharpDir);
                return Results.Ok(new { Success = true, IsUrl = false, Message = "C# TPV Areto & Kutxazaina aplikazioa irekitzen (hasi_tpv_mahaigaina.bat bidez)..." });
            }
            return Results.Ok(new { Success = false, Message = "Ez da hasi_tpv_mahaigaina.bat edo Jatetxea.Desktop.exe aurkitu." });

        case "kudeaketa_desktop_java":
        case "admin_desktop_java":
            string managerJavaDir = Path.Combine(appsDir, "admin", "admin_desktop_java", "admin_desktop_java");
            string managerJavaLauncher = Path.Combine(managerJavaDir, "hasi_kudeaketa_mahaigaina.bat");
            if (!File.Exists(managerJavaLauncher))
            {
                managerJavaDir = Path.Combine(appsDir, "admin", "admin_desktop_java");
                managerJavaLauncher = Path.Combine(managerJavaDir, "hasi_kudeaketa_mahaigaina.bat");
            }
            if (File.Exists(managerJavaLauncher))
            {
                LaunchInteractiveProcess(managerJavaLauncher, "", managerJavaDir);
                return Results.Ok(new { Success = true, IsUrl = false, Message = "Jatetxeko Kudeaketa JavaFX abiarazten..." });
            }
            return Results.BadRequest(new { Success = false, Message = "Kudeaketa JavaFX abiarazlea ez da aurkitu." });

        case "javafx":
        case "desktop_javafx":
        case "kds_javafx":
        case "sukaldea_kds":
        case "sukaldea":
            string sukaldeDir = Path.Combine(appsDir, "sukalde_langileak", "desktop_sukaldea_kds");
            string batSukalde = Path.Combine(sukaldeDir, "hasi_sukaldea_kds.bat");
            if (File.Exists(batSukalde))
            {
                LaunchInteractiveProcess(batSukalde, "", sukaldeDir);
                return Results.Ok(new { Success = true, IsUrl = false, Message = "JavaFX Sukaldea (KDS) irekitzen (hasi_sukaldea_kds.bat bidez)..." });
            }
            return Results.Ok(new { Success = false, Message = "Sukaldea KDS proiektua ez da aurkitu." });

        case "barra_bds":
        case "barra":
            string barraDir = Path.Combine(appsDir, "zerbitzari_langileak", "desktop_barra_bds");
            string batBarra = Path.Combine(barraDir, "hasi_barra_bds.bat");
            if (File.Exists(batBarra))
            {
                LaunchInteractiveProcess(batBarra, "", barraDir);
                return Results.Ok(new { Success = true, IsUrl = false, Message = "JavaFX Barra (BDS) irekitzen (hasi_barra_bds.bat bidez)..." });
            }
            return Results.Ok(new { Success = false, Message = "Barra BDS proiektua ez da aurkitu." });

        case "biltegia_stock":
        case "biltegia":
            string biltegiDir = Path.Combine(appsDir, "biltegi_langileak", "desktop_biltegia_stock");
            string batBiltegi = Path.Combine(biltegiDir, "hasi_biltegia_stock.bat");
            if (File.Exists(batBiltegi))
            {
                LaunchInteractiveProcess(batBiltegi, "", biltegiDir);
                return Results.Ok(new { Success = true, IsUrl = false, Message = "JavaFX Biltegia (Stock) irekitzen (hasi_biltegia_stock.bat bidez)..." });
            }
            return Results.Ok(new { Success = false, Message = "Biltegia Stock proiektua ez da aurkitu." });

        case "mobile_bezeroa":
        case "mobile_bezeroa_flutter":
        case "flutter_bezeroa":
            string bezeroaDir = Directory.Exists(Path.Combine(appsDir, "bezeroak", "mobile_bezeroa_flutter"))
                ? Path.Combine(appsDir, "bezeroak", "mobile_bezeroa_flutter")
                : Path.Combine(appsDir, "mobile_bezeroa_flutter");
            if (Directory.Exists(bezeroaDir))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c start \"1T Jatetxea - Flutter Bezeroa (Web)\" cmd /c \"flutter run -d chrome\"",
                    WorkingDirectory = bezeroaDir,
                    UseShellExecute = true
                });
                return Results.Ok(new { Success = true, IsUrl = false, Message = "Flutter Bezero Mugikorra (Chrome Web moduan) abiarazten..." });
            }
            return Results.Ok(new { Success = false, Message = "mobile_bezeroa_flutter karpeta ez da aurkitu." });

        case "mobile_zerbitzaria":
        case "mobile_zerbitzaria_flutter":
        case "flutter_zerbitzaria":
            string zerbitzariaDir = Directory.Exists(Path.Combine(appsDir, "zerbitzari_langileak", "mobile_zerbitzaria_flutter"))
                ? Path.Combine(appsDir, "zerbitzari_langileak", "mobile_zerbitzaria_flutter")
                : Path.Combine(appsDir, "mobile_zerbitzaria_flutter");
            if (Directory.Exists(zerbitzariaDir))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c start \"1T Jatetxea - Flutter Zerbitzaria (Web)\" cmd /c \"flutter run -d chrome\"",
                    WorkingDirectory = zerbitzariaDir,
                    UseShellExecute = true
                });
                return Results.Ok(new { Success = true, IsUrl = false, Message = "Flutter Zerbitzari Komandera (Chrome Web moduan) abiarazten..." });
            }
            return Results.Ok(new { Success = false, Message = "mobile_zerbitzaria_flutter karpeta ez da aurkitu." });

        case "admin_mobile":
        case "mobile_admin":
        case "admin_android":
            _ = Task.Run(async () =>
            {
                string adbPath = @"D:\Android\Sdk\platform-tools\adb.exe";
                if (!File.Exists(adbPath)) adbPath = "adb";

                // 1. Port forwarding reverse ezarri mugikorrerako
                await RunCommandAsync(adbPath, "reverse tcp:5000 tcp:5000", appsDir);
                await RunCommandAsync(adbPath, "reverse tcp:5050 tcp:5050", appsDir);

                // 2. Aplikazioa gailuan abiarazi
                await RunCommandAsync(adbPath, "shell am start -n eus.goierri.jatetxea.adminzentrala/.MainActivity", appsDir);
            });
            return Results.Ok(new { Success = true, IsUrl = false, Message = "1T IT Kontrol Zentrala mugikorrean abiarazten (USB / WiFi)..." });

        default:
            return Results.BadRequest(new { Success = false, Message = $"Aplikazio ezezaguna: {appId}" });
    }
});

// ---------------------------------------------------------------------------
// 3.2 PROIEKTUAREN KARPETA ESPLORATZAILEAN IREKITZEKO ENDPOINT-A
// ---------------------------------------------------------------------------
app.MapPost("/api/apps/open-folder/{appId}", (string appId, HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    LogAction(user, "APP_FOLDER_OPEN", $"Aplikazioaren karpeta irekitzen: {appId}");

    string appsDir = Path.Combine(projectRoot, "01_aplikazioak");
    string targetDir = appId.ToLowerInvariant() switch
    {
        "csharp" or "desktop_csharp" or "desktop_tpv_csharp" or "tpv" => Directory.Exists(Path.Combine(appsDir, "zerbitzari_langileak", "desktop_tpv_csharp"))
            ? Path.Combine(appsDir, "zerbitzari_langileak", "desktop_tpv_csharp")
            : Path.Combine(appsDir, "desktop_csharp"),
        "javafx" or "desktop_javafx" or "kds_javafx" or "sukaldea_kds" or "sukaldea" => Path.Combine(appsDir, "sukalde_langileak", "desktop_sukaldea_kds"),
        "barra_bds" or "barra" => Path.Combine(appsDir, "zerbitzari_langileak", "desktop_barra_bds"),
        "biltegia_stock" or "biltegia" => Path.Combine(appsDir, "biltegi_langileak", "desktop_biltegia_stock"),
        "javafx_core" or "javafx_parent" or "komunak" => Path.Combine(appsDir, "admin", "komunak"),
        "kudeaketa_desktop_java" or "admin_desktop_java" => Path.Combine(appsDir, "admin", "admin_desktop_java"),
        "mobile_bezeroa" or "mobile_bezeroa_flutter" or "flutter_bezeroa" => Directory.Exists(Path.Combine(appsDir, "bezeroak", "mobile_bezeroa_flutter"))
            ? Path.Combine(appsDir, "bezeroak", "mobile_bezeroa_flutter")
            : Path.Combine(appsDir, "mobile_bezeroa_flutter"),
        "mobile_zerbitzaria" or "mobile_zerbitzaria_flutter" or "flutter_zerbitzaria" => Directory.Exists(Path.Combine(appsDir, "zerbitzari_langileak", "mobile_zerbitzaria_flutter"))
            ? Path.Combine(appsDir, "zerbitzari_langileak", "mobile_zerbitzaria_flutter")
            : Path.Combine(appsDir, "mobile_zerbitzaria_flutter"),
        "android_tv" or "sukaldea_kds_android_tv" => Directory.Exists(Path.Combine(appsDir, "sukalde_langileak", "sukaldea_kds_android_tv"))
            ? Path.Combine(appsDir, "sukalde_langileak", "sukaldea_kds_android_tv")
            : Path.Combine(appsDir, "sukaldea_kds_android_tv"),
        "zerbitzaria_android" or "zerbitzaria_komandera_android" or "komandera_android" => Directory.Exists(Path.Combine(appsDir, "zerbitzari_langileak", "zerbitzaria_komandera_android"))
            ? Path.Combine(appsDir, "zerbitzari_langileak", "zerbitzaria_komandera_android")
            : Path.Combine(appsDir, "zerbitzaria_komandera_android"),
        "web" or "web_php" or "web_php_bezeroak" => Directory.Exists(Path.Combine(appsDir, "bezeroak", "web_php_bezeroak"))
            ? Path.Combine(appsDir, "bezeroak", "web_php_bezeroak")
            : Path.Combine(appsDir, "web_php"),
        "odoo" or "odoo_erp" => Directory.Exists(Path.Combine(appsDir, "admin", "odoo_erp"))
            ? Path.Combine(appsDir, "admin", "odoo_erp")
            : Path.Combine(appsDir, "odoo_erp"),
        "bezeroak" => Path.Combine(appsDir, "bezeroak"),
        "api" or "backend_api" or "backend_rest_api_csharp" => Directory.Exists(Path.Combine(appsDir, "api", "backend_rest_api_csharp"))
            ? Path.Combine(appsDir, "api", "backend_rest_api_csharp")
            : Path.Combine(appsDir, "backend_rest_api_csharp"),
        "admin_mobile" or "mobile_admin" => Path.Combine(appsDir, "admin", "admin_IT_zentrala", "mobile_android"),
        "admin_zentrala" or "admin_it_zentrala" => Path.Combine(appsDir, "admin", "admin_IT_zentrala"),
        _ => Path.Combine(appsDir, appId)
    };

    string appsRootFull = Path.GetFullPath(appsDir);
    string targetFull = Path.GetFullPath(targetDir);
    if (!targetFull.StartsWith(appsRootFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest(new { Success = false, Message = "Karpeta bidea ez dago baimenduta." });
    }

    if (Directory.Exists(targetFull))
    {
        LaunchInteractiveProcess("explorer.exe", $"\"{targetFull}\"", targetFull);
        return Results.Ok(new { Success = true, Path = targetFull, Message = $"Karpeta irekita: {Path.GetFileName(targetFull)}" });
    }

    return Results.BadRequest(new { Success = false, Message = $"Karpeta ez da aurkitu: {targetFull}" });
});

// ---------------------------------------------------------------------------
// 4. ZERBITZUEN KATALOGOA, UBIKAZIOA, FLUXUAK ETA SEKURITATEA
// ---------------------------------------------------------------------------
var zerbitzuenKatalogoa = new[]
{
    new ServiceDefinition(
        Id: "mysql",
        Izena: "MySQL Datu-Basea",
        Mota: "Datu-Base Nagusia",
        Host: "127.0.0.1",
        Port: 3308,
        Makina: "Erronka-WinServer2025 / Docker Portatila",
        Gunea: "LAN Barnea",
        Vlan: "VLAN 10",
        DockerService: "jatetxea-db",
        Fluxua: "ASP.NET Core APIak (portu 5000) eta Odoo sistemak kontsultatzen dute TCP/IP socket bidez (portu 3306 barnean, 3308 kanpoan). Bezeroek eta Web publikoak EZIN dute zuzenean DB kontsultatu.",
        Segurtasuna: "Erabiltzaile eta pasahitz zifratua. Zero-Trust printzipioa: DMZtik konexio zuzenak blokeatuta OPNsense suebakian. Soilik LANeko APIak du sarbidea.",
        Protokoloa: "MySQL Protocol (TCP / SSL gaitua)",
        HealthCheck: "SELECT 1 / TCP Port 3308"
    ),
    new ServiceDefinition(
        Id: "phpmyadmin",
        Izena: "jatetxea_phpmyadmin",
        Mota: "Datu-Basearen Web Kudeatzailea",
        Host: "127.0.0.1",
        Port: 8081,
        Makina: "Erronka-WinServer2025 / Docker Portatila",
        Gunea: "LAN Barnea",
        Vlan: "VLAN 10",
        DockerService: "phpmyadmin",
        Fluxua: "MySQL datu-basea web interfazetik kudeatzeko tresna (localhost:8081).",
        Segurtasuna: "LAN barruko kudeaketa-panela; MySQL kredentzialekin autentifikatzen da.",
        Protokoloa: "HTTP (phpMyAdmin 5.2)",
        HealthCheck: "GET http://localhost:8081/",
        AppUrl: "http://localhost:8081",
        AppLauncherId: "phpmyadmin"
    ),
    new ServiceDefinition(
        Id: "api",
        Izena: "ASP.NET Core REST API",
        Mota: "Backend Zentrala",
        Host: "127.0.0.1",
        Port: 5050,
        Makina: "Erronka-WinServer2025 / Docker Portatila",
        Gunea: "LAN Barnea",
        Vlan: "VLAN 10",
        DockerService: "jatetxea-api",
        Fluxua: "Bezero guztiek (Web PHP, C# TPV, JavaFX KDS, Flutter mugikorrak) hemen zentralizatzen dute negozio logika. HTTP/JSON REST APIa. Sukaldeko egoerak WebSocket/Polling bidez hedatzen ditu.",
        Segurtasuna: "JWT Bearer Token autentifikazioa. HTTPS / TLS 1.3 euskarria. Swagger dokumentazioa babestua. CORS politika baimendutako jatorriekin soilik.",
        Protokoloa: "HTTP/1.1 eta HTTP/2 (REST JSON)",
        HealthCheck: "GET http://localhost:5050/",
        AppUrl: "http://localhost:5050/",
        AppLauncherId: "api"
    ),
    new ServiceDefinition(
        Id: "web",
        Izena: "Web PHP Frontend",
        Mota: "Frontend Publikoa",
        Host: "127.0.0.1",
        Port: 8085,
        Makina: "Erronka-Ubuntu / Docker Portatila",
        Gunea: "DMZ Publikoa",
        Vlan: "VLAN 20",
        DockerService: "jatetxea-web",
        Fluxua: "Kanpoko bezeroek Internetetik ikusten dute (Apache 2.4 + PHP 8.4). Karta, ordutegiak eta erreserbak kontsultatzen ditu. Barneko APIarekin komunikatzen da (DMZ -> LAN baimenduta portu 5000ra).",
        Segurtasuna: "DMZ gune isolatuan kokatua. Apache segurtasun moduluak (mod_security, headers). Ezin du LANeko beste zerbitzaririk ukitu, soilik APIaren 5000 ataka.",
        Protokoloa: "HTTP / HTTPS (Apache 2.4 MPM Event)",
        HealthCheck: "GET http://localhost:8085",
        AppUrl: "http://localhost:8085",
        AppLauncherId: "web"
    ),
    new ServiceDefinition(
        Id: "chat",
        Izena: "Barne Txat Zerbitzaria",
        Mota: "Denbora Errealeko Komunikazioa",
        Host: "127.0.0.1",
        Port: 5555,
        Makina: "Erronka-Ubuntu / Docker Portatila",
        Gunea: "DMZ / LAN Barnea",
        Vlan: "VLAN 20",
        DockerService: "jatetxea-chat",
        Fluxua: "Zerbitzarien, sukaldearen eta kudeatzaileen arteko mezu azkarrak trukatzeko (NDJSON TCP socket bidez). Eskaeren aldaketak berehala jakinarazten ditu.",
        Segurtasuna: "TCP socket protokoloa (NDJSON). Jatetxearen barne/DMZ sarera mugatua.",
        Protokoloa: "NDJSON TCP (5555)",
        HealthCheck: "TCP Port 5555",
        AppUrl: null,
        AppLauncherId: "chat"
    ),
    new ServiceDefinition(
        Id: "kds_tv",
        Izena: "Sukaldea KDS TV",
        Mota: "Pantaila / Bistaratzailea",
        Host: "127.0.0.1",
        Port: 8086,
        Makina: "Sukaldeko Android TV / Nginx Portatila",
        Gunea: "LAN Barnea",
        Vlan: "VLAN 10",
        DockerService: "jatetxea-kds-tv",
        Fluxua: "Sukaldeko hormako telebistan plateren prestaketa egoerak erakusten ditu. Nginx zerbitzariak HTML5/JS interfaze arina zerbitzatzen dio Android TV Box-ari.",
        Segurtasuna: "Irakurketa soileko interfazea (Read-Only KDS). LAN barruko IPei soilik baimendua.",
        Protokoloa: "HTTP (Nginx Alpine)",
        HealthCheck: "GET http://localhost:8086",
        AppUrl: "http://localhost:8086",
        AppLauncherId: "kds_tv"
    ),
    new ServiceDefinition(
        Id: "odoo",
        Izena: "1T Jatetxea Odoo 17 ERP",
        Mota: "Enpresa Kudeaketa / HR ERP",
        Host: "127.0.0.1",
        Port: 8070,
        Makina: "Erronka-WinServer2025 / Docker Portatila",
        Gunea: "LAN Barnea",
        Vlan: "VLAN 10",
        DockerService: "jatetxea-odoo",
        Fluxua: "1T Jatetxearen ERP instantzia ofiziala Docker bidez hedatua (Portu 8070). Langileen kudeaketa osoa, fitxaketak, bajak eta kontratuak zentralizatzen ditu PostgreSQL laguntzailearekin.",
        Segurtasuna: "Odoo Erabiltzaile eta Rol hierarkia (RBAC). Sesio kudeaketa sendoa (Cookie HttpOnly + Secure).",
        Protokoloa: "HTTP / Werkzeug Python 3.11",
        HealthCheck: "GET http://localhost:8070/web/login",
        AppUrl: "http://localhost:8070",
        AppLauncherId: "odoo"
    ),
    new ServiceDefinition(
        Id: "postgres",
        Izena: "PostgreSQL Odoo DB",
        Mota: "Datu-Base Erlazionalea",
        Host: "127.0.0.1",
        Port: 5432,
        Makina: "Erronka-WinServer2025 / Docker Portatila",
        Gunea: "LAN Barnea",
        Vlan: "VLAN 10",
        DockerService: "db-odoo",
        Fluxua: "Odoo 17 ERP-aren transakzio eta taula guztiak gordetzen ditu (erabiltzaileak, HR, asistentziak).",
        Segurtasuna: "pg_hba.conf bidez Docker barneko sareari soilik baimendua. Kanpoko sarbide zuzena mugatua.",
        Protokoloa: "PostgreSQL Wire Protocol (TCP 5432)",
        HealthCheck: "TCP Port 5432",
        AppUrl: "http://localhost:8082/?pgsql=db-odoo&username=odoo&db=jatetxea_odoo",
        AppLauncherId: "adminer"
    ),
    new ServiceDefinition(
        Id: "opnsense_web",
        Izena: "OPNsense WebGUI",
        Mota: "Suebakiaren Kudeaketa",
        Host: "127.0.0.1",
        Port: 8443,
        Makina: "Erronka-OPNsense (Appliance)",
        Gunea: "Kudeaketa / Gateway",
        Vlan: "VLAN 99 / LAN",
        DockerService: null,
        Fluxua: "Suebakiaren arauak, VLAN trunking-a, NAT bideraketak eta Zero-Trust trafikoa kudeatzeko interfaze administratiboa.",
        Segurtasuna: "HTTPS enkriptatua (TLS 1.3). Bi faktoreko autentifikazioa (2FA) eta brute-force blokeoa.",
        Protokoloa: "HTTPS (Lighttpd / PHP)",
        HealthCheck: "TCP Port 8443",
        AppUrl: "http://127.0.0.1:8443/",
        AppLauncherId: "opnsense_web"
    ),
    new ServiceDefinition(
        Id: "opnsense_ssh",
        Izena: "OPNsense SSH",
        Mota: "Suebaki Urruneko Kontsola",
        Host: "127.0.0.1",
        Port: 2231,
        Makina: "Erronka-OPNsense",
        Gunea: "Kudeaketa / Gateway",
        Vlan: "VLAN 99",
        DockerService: null,
        Fluxua: "OPNsense BSD terminalera sarbide zuzena sare konfigurazio aurreratuak egiteko.",
        Segurtasuna: "Kudeaketa VLAN 99tik soilik baimendua ekoizpenean.",
        Protokoloa: "SSH-2.0 (OpenSSH FreeBSD)",
        HealthCheck: "TCP Port 2231"
    ),
    new ServiceDefinition(
        Id: "winserver_rdp",
        Izena: "WinServer2025 RDP",
        Mota: "Urruneko Mahaigaina",
        Host: "127.0.0.1",
        Port: 3391,
        Makina: "Erronka-WinServer2025",
        Gunea: "LAN Barnea",
        Vlan: "VLAN 10",
        DockerService: null,
        Fluxua: "Windows Server 2025 zerbitzariaren mahaigainera sartzeko administrazio konexioa (RDP).",
        Segurtasuna: "Network Level Authentication (NLA) aktibatuta. Portu ez-estandarra (3391) eskaneatze automatikoak ekiditeko.",
        Protokoloa: "RDP (Remote Desktop Protocol / TLS)",
        HealthCheck: "TCP Port 3391"
    ),
    new ServiceDefinition(
        Id: "winserver_ssh",
        Izena: "WinServer SSH",
        Mota: "Windows Urruneko PowerShell",
        Host: "127.0.0.1",
        Port: 2232,
        Makina: "Erronka-WinServer2025",
        Gunea: "LAN Barnea",
        Vlan: "VLAN 10",
        DockerService: null,
        Fluxua: "PowerShell remoting eta OpenSSH zerbitzaria Windows Serverren.",
        Segurtasuna: "Active Directory kredentzialekin autentifikatua. Saio guztiak Windows Event Viewer-en erregistratuak.",
        Protokoloa: "SSH-2.0 (OpenSSH Windows)",
        HealthCheck: "TCP Port 2232"
    ),
    new ServiceDefinition(
        Id: "ubuntu_ssh",
        Izena: "Ubuntu DMZ SSH",
        Mota: "Linux Urruneko Kontsola",
        Host: "127.0.0.1",
        Port: 2230,
        Makina: "Erronka-Ubuntu (DMZ)",
        Gunea: "DMZ Publikoa",
        Vlan: "VLAN 20",
        DockerService: null,
        Fluxua: "Apache eta DMZ zerbitzariaren terminalera sartzeko urruneko konexio segurua.",
        Segurtasuna: "SSH v2 protokoloa. Gako publiko/pribatu bidezko autentifikazio gomendatua. Root sarbide zuzena desgaitua.",
        Protokoloa: "SSH-2.0 (OpenSSH 9.x)",
        HealthCheck: "TCP Port 2230"
    )
};

app.MapGet("/api/health/ports", async () =>
{
    static (string Host, int Port)? GetSchoolFallback(string id) => id switch
    {
        "mysql" => ("192.168.10.5", 3306),
        "phpmyadmin" => ("192.168.20.5", 8081),
        "api" => ("192.168.20.5", 5050),
        "web" => ("192.168.20.5", 80),
        "chat" => ("192.168.20.5", 5555),
        "odoo" => ("192.168.20.5", 8069),
        "postgres" => ("192.168.20.5", 8082),
        "opnsense_web" => ("192.168.10.1", 443),
        "winserver_rdp" => ("192.168.10.5", 3389),
        "ubuntu_ssh" => ("192.168.20.5", 22),
        _ => null
    };

    var tasks = zerbitzuenKatalogoa.Select(async s =>
    {
        string activeHost = s.Host;
        int activePort = s.Port;
        var (online, latency) = await TestPortWithLatencyAsync(s.Host, s.Port, 700);
        if (!online && GetSchoolFallback(s.Id) is var (fbHost, fbPort))
        {
            var fbRes = await TestPortWithLatencyAsync(fbHost, fbPort, 900);
            if (fbRes.Online)
            {
                online = true;
                latency = fbRes.LatencyMs;
                activeHost = fbHost;
                activePort = fbPort;
            }
        }
        bool? dbConnected = null;

        if (s.Id == "api" && online)
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromMilliseconds(800) };
                http.DefaultRequestHeaders.Add("X-App-Id", "admin_it");
                http.DefaultRequestHeaders.Add("X-App-Name", "Admin IT Zentrala (Portu 5000)");
                http.DefaultRequestHeaders.UserAgent.ParseAdd("Jatetxea.AdminZentrala/1.0");
                var healthRes = await http.GetAsync($"http://{activeHost}:{activePort}/health");
                dbConnected = healthRes.IsSuccessStatusCode;
            }
            catch
            {
                dbConnected = false;
            }
        }

        string egoeraMezua = online
            ? ((s.Id == "api" && dbConnected == false) ? "API Martxan (DB Itzalita)" : "Martxan (ONLINE)")
            : "Itzalita / Ez dago erantzunik";

        string? activeAppUrl = s.AppUrl;
        if (activeAppUrl is not null && (activeHost != s.Host || activePort != s.Port))
        {
            activeAppUrl = s.Id switch
            {
                "opnsense_web" => activePort == 443 ? $"https://{activeHost}/" : $"http://{activeHost}:{activePort}/",
                "postgres" => $"http://{activeHost}:{activePort}/",
                "web" => activePort == 80 ? $"http://{activeHost}/" : $"http://{activeHost}:{activePort}/",
                _ => $"http://{activeHost}:{activePort}/"
            };
        }

        return new
        {
            s.Id,
            s.Izena,
            s.Mota,
            Endpoint = $"{activeHost}:{activePort}",
            Port = activePort,
            s.Makina,
            s.Gunea,
            s.Vlan,
            s.DockerService,
            AppUrl = activeAppUrl,
            s.AppLauncherId,
            s.Fluxua,
            s.Segurtasuna,
            s.Protokoloa,
            s.HealthCheck,
            Online = online,
            DbConnected = dbConnected,
            LatencyMs = latency,
            Egoera = egoeraMezua
        };
    });

    var results = await Task.WhenAll(tasks);
    return Results.Ok(results);
});

app.MapGet("/api/apps/status", async (IHttpClientFactory httpClientFactory, CancellationToken cancellationToken) =>
{
    using var http = httpClientFactory.CreateClient("AppHealth");
    http.DefaultRequestHeaders.Add("X-App-Id", "admin_it");
    http.DefaultRequestHeaders.Add("X-App-Name", "Admin IT Zentrala (Portu 5000)");
    bool apiOnline = false;
    bool mysqlOnline = false;
    bool virtualBox = IsVirtualBoxProfile();
    string apiRoot = virtualBox ? "http://127.0.0.1:5051" : "http://127.0.0.1:5050";

    try
    {
        using var response = await http.GetAsync($"{apiRoot}/health", cancellationToken);
        apiOnline = true;
        if (response.IsSuccessStatusCode)
        {
            using var health = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            mysqlOnline =
                health.RootElement.TryGetProperty("database", out var database) &&
                string.Equals(database.GetString(), "Connected", StringComparison.OrdinalIgnoreCase);
        }
    }
    catch (HttpRequestException)
    {
    }
    catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
    }
    catch (JsonException ex)
    {
        Console.Error.WriteLine($"API health erantzuna ezin izan da irakurri: {ex.Message}");
    }

    var mysqlPort = await TestPortWithLatencyAsync("127.0.0.1", 3308, 500);
    if (!apiOnline)
    {
        mysqlOnline = mysqlPort.Online;
    }

    var postgresTask = TestPortWithLatencyAsync("127.0.0.1", 5432, 500);
    var webTask = IsHttpEndpointRespondingAsync(http, virtualBox ? "http://127.0.0.1:8088/" : "http://127.0.0.1:8085/", cancellationToken);
    var kdsTask = IsHttpEndpointRespondingAsync(http, "http://127.0.0.1:8086/", cancellationToken);
    var odooTask = IsHttpEndpointRespondingAsync(http, "http://127.0.0.1:8070/web/login", cancellationToken);
    var chatTask = TestPortWithLatencyAsync("127.0.0.1", 5555, 500);
    var phpMyAdminTask = IsHttpEndpointRespondingAsync(http, "http://127.0.0.1:8081/", cancellationToken);
    var adminerTask = IsHttpEndpointRespondingAsync(http, "http://127.0.0.1:8082/", cancellationToken);
    var opnsenseTask = TestPortWithLatencyAsync("127.0.0.1", 8443, 500);
    var adminMobileTask = IsAndroidPackageRunningAsync("eus.goierri.jatetxea.adminzentrala");

    if (apiOnline)
    {
        try
        {
            using var response = await http.GetAsync($"{apiRoot}/api/v1/aplikazioak-linean", cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                using var activity = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
                if (activity.RootElement.TryGetProperty("aplikazioak", out var applications) &&
                    applications.ValueKind == JsonValueKind.Array)
                {
                    foreach (var application in applications.EnumerateArray())
                    {
                        if (application.TryGetProperty("aktiboDago", out var active) &&
                            active.ValueKind == JsonValueKind.True &&
                            application.TryGetProperty("id", out var id) &&
                            !string.IsNullOrWhiteSpace(id.GetString()))
                        {
                            azkenAppJarduera[id.GetString()!] = DateTimeOffset.UtcNow;
                        }
                    }
                }
            }
        }
        catch (HttpRequestException)
        {
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
        }
        catch (JsonException ex)
        {
            Console.Error.WriteLine($"Aplikazioen jarduera ezin izan da irakurri: {ex.Message}");
        }
    }

    var postgresPort = await postgresTask;
    var webOnline = await webTask;
    var kdsOnline = await kdsTask;
    var odooOnline = await odooTask;
    var chatOnline = (await chatTask).Online;
    var phpMyAdminOnline = await phpMyAdminTask;
    var adminerOnline = await adminerTask;
    var opnsenseOnline = (await opnsenseTask).Online;
    var adminMobileOnline = await adminMobileTask;

    bool HasRecentActivity(string id) =>
        azkenAppJarduera.TryGetValue(id, out var seenAt) &&
        DateTimeOffset.UtcNow - seenAt <= TimeSpan.FromSeconds(35);

    object BuildStatus(string id, string name, bool running, bool extraDependencyOnline, string extraDependency)
    {
        bool healthy = apiOnline && mysqlOnline && extraDependencyOnline;
        string state = !running ? "offline" : healthy ? "healthy" : "degraded";
        string message = !running
            ? "Itzalita edo azken 35 segundoetan hauteman gabe"
            : healthy
                ? "Martxan · APIa eta datu-basea ondo"
                : $"Martxan, baina {(!apiOnline ? "APIa" : !mysqlOnline ? "MySQL datu-basea" : extraDependency)} ez dabil";

        return new
        {
            id,
            name,
            online = running,
            state,
            message,
            apiOnline,
            databaseOnline = mysqlOnline,
            checkedAt = DateTimeOffset.UtcNow
        };
    }

    var statuses = new[]
    {
        BuildStatus("csharp_tpv", "C# TPV Areto & Kutxazaina", HasRecentActivity("csharp_tpv"), true, ""),
        BuildStatus("javafx_kds", "JavaFX Sukaldea, Barra & Biltegia",
            HasRecentActivity("desktop_sukaldea_kds") || HasRecentActivity("desktop_barra_bds") ||
            HasRecentActivity("desktop_biltegia_stock"), true, ""),
        BuildStatus("kudeaketa_desktop_java", "Jatetxeko Kudeaketa (JavaFX)", HasRecentActivity("kudeaketa_desktop_java"), true, ""),
        BuildStatus("web_php", "Web PHP Frontend Publikoa", webOnline, true, ""),
        BuildStatus("zerbitzaria_android", "Android Zerbitzaria (Komandera)", HasRecentActivity("zerbitzaria_android"), true, ""),
        BuildStatus("android_tv", "Android TV Sukaldea KDS", HasRecentActivity("android_tv"), true, ""),
        BuildStatus("kds_tv", "Sukaldea KDS TV", kdsOnline, true, ""),
        BuildStatus("odoo", "Odoo 17 ERP", odooOnline, postgresPort.Online, "PostgreSQL"),
        BuildStatus("api", "REST API", apiOnline, true, ""),
        BuildStatus("chat", "Barne Txat Zerbitzaria", chatOnline, true, ""),
        BuildStatus("phpmyadmin", "phpMyAdmin", phpMyAdminOnline, true, ""),
        BuildStatus("adminer", "Adminer PostgreSQL", adminerOnline, postgresPort.Online, "PostgreSQL"),
        BuildStatus("opnsense_web", "OPNsense WebGUI", opnsenseOnline, true, ""),
        BuildStatus("admin_mobile", "1T IT Kontrol Mugikorra", adminMobileOnline, true, "")
    };

    return Results.Ok(new
    {
        checkedAt = DateTimeOffset.UtcNow,
        apiOnline,
        databaseOnline = mysqlOnline,
        applications = statuses
    });
});

// Zerbitzu zehatz baten xehetasun osoak eskuratzeko
app.MapGet("/api/services/{id}", async (string id) =>
{
    var s = zerbitzuenKatalogoa.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
    if (s == null) return Results.NotFound(new { Message = "Zerbitzua ez da aurkitu." });

    var (online, latency) = await TestPortWithLatencyAsync(s.Host, s.Port, 1000);

    return Results.Ok(new
    {
        s.Id,
        s.Izena,
        s.Mota,
        Endpoint = $"{s.Host}:{s.Port}",
        s.Port,
        s.Makina,
        s.Gunea,
        s.Vlan,
        s.DockerService,
        s.AppUrl,
        s.AppLauncherId,
        s.Fluxua,
        s.Segurtasuna,
        s.Protokoloa,
        s.HealthCheck,
        Online = online,
        LatencyMs = latency,
        Egoera = online ? "ONLINE" : "OFFLINE"
    });
});

// ---------------------------------------------------------------------------
// 5. SARE PROFILAK (WIFI ZENTRALITA - SWITCH-ENV ETA AUTO-DETEKZIOA)
// ---------------------------------------------------------------------------
app.MapGet("/api/env/current", async () =>
{
    var (ssid, ip) = await DetectCurrentNetworkAsync();
    string activeProfile = "etxean";
    var profilesDict = new Dictionary<string, object>();

    if (File.Exists(envJsonPath))
    {
        try
        {
            var json = await File.ReadAllTextAsync(envJsonPath);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("active_profile", out var ap))
            {
                activeProfile = ap.GetString() ?? "etxean";
            }
            if (doc.RootElement.TryGetProperty("profiles", out var prfs))
            {
                foreach (var prop in prfs.EnumerateObject())
                {
                    profilesDict[prop.Name] = JsonSerializer.Deserialize<object>(prop.Value.GetRawText())!;
                }
            }
        }
        catch { }
    }

    if (activeProfile == "vbox_erronka")
    {
        return Results.Ok(new
        {
            ActiveProfile = activeProfile,
            DetectedSsid = string.IsNullOrEmpty(ssid) ? "Kablez / Ezezaguna" : ssid,
            DetectedIp = string.IsNullOrEmpty(ip) ? "127.0.0.1" : ip,
            MatchedProfile = activeProfile,
            AutoDetected = false,
            Profiles = profilesDict
        });
    }

    // Auto-detekzio dinamikoa: bilatu profil bat SSID edo IParen arabera
    string? matchedProfile = null;
    if (!string.IsNullOrEmpty(ssid))
    {
        foreach (var kvp in profilesDict)
        {
            try
            {
                using var pdoc = JsonDocument.Parse(JsonSerializer.Serialize(kvp.Value));
                if (pdoc.RootElement.TryGetProperty("wifi_ssid", out var w))
                {
                    var wStr = w.GetString();
                    if (!string.IsNullOrEmpty(wStr) && (string.Equals(wStr, ssid, StringComparison.OrdinalIgnoreCase) || ssid.Contains(wStr, StringComparison.OrdinalIgnoreCase) || wStr.Contains(ssid, StringComparison.OrdinalIgnoreCase)))
                    {
                        matchedProfile = kvp.Key;
                        break;
                    }
                }
            }
            catch { }
        }

        if (matchedProfile == null)
        {
            if (ssid.Contains("ASUS", StringComparison.OrdinalIgnoreCase) ||
                ssid.Contains("INN-WPRIVATE", StringComparison.OrdinalIgnoreCase) ||
                ssid.Contains("innovatek", StringComparison.OrdinalIgnoreCase))
            {
                matchedProfile = "innovatek";
            }
            else if (ssid.Contains("euskaltel", StringComparison.OrdinalIgnoreCase) ||
                ssid.Contains("urite", StringComparison.OrdinalIgnoreCase) ||
                ssid.Contains("etxeko", StringComparison.OrdinalIgnoreCase))
            {
                matchedProfile = "etxean";
            }
            else if (ssid.Contains("MIWIFI", StringComparison.OrdinalIgnoreCase))
            {
                matchedProfile = "tolosako_etxea";
            }
            else if (ssid.Contains("Goierri", StringComparison.OrdinalIgnoreCase))
            {
                matchedProfile = "eskola";
            }
        }
    }

    if (matchedProfile == null && !string.IsNullOrEmpty(ip))
    {
        if (ip.StartsWith("192.168.5.") || (ip.StartsWith("192.168.1.") && !string.IsNullOrEmpty(ssid) && ssid.Contains("ASUS", StringComparison.OrdinalIgnoreCase))) matchedProfile = "innovatek";
        else if (ip.StartsWith("192.168.1.")) matchedProfile = "etxean";
        else if (ip.StartsWith("10.0.") || ip.StartsWith("172.")) matchedProfile = "eskola";
        else if (ip.StartsWith("192.168.10.")) matchedProfile = "vbox_erronka";
        else if (ip == "127.0.0.1") matchedProfile = "localhost";
    }

    matchedProfile ??= activeProfile;

    // GET /api/env/current irakurketa soilekoa da: ez du environments.json idazten ezta scriptik exekutatzen
    return Results.Ok(new
    {
        ActiveProfile = activeProfile,
        DetectedSsid = string.IsNullOrEmpty(ssid) ? "Kablez / Ezezaguna" : ssid,
        DetectedIp = string.IsNullOrEmpty(ip) ? "127.0.0.1" : ip,
        MatchedProfile = matchedProfile,
        AutoDetected = !string.IsNullOrEmpty(matchedProfile) && matchedProfile != activeProfile,
        Profiles = profilesDict
    });
});

app.MapGet("/api/env/list", async () =>
{
    if (File.Exists(envJsonPath))
    {
        try
        {
            var json = await File.ReadAllTextAsync(envJsonPath);
            using var doc = JsonDocument.Parse(json);
            var list = new List<object>();
            if (doc.RootElement.TryGetProperty("profiles", out var prfs))
            {
                foreach (var prop in prfs.EnumerateObject())
                {
                    var val = prop.Value;
                    list.Add(new
                    {
                        Id = prop.Name,
                        Deskribapena = val.TryGetProperty("deskribapena", out var d) ? d.GetString() : prop.Name,
                        WifiSsid = val.TryGetProperty("wifi_ssid", out var w) ? w.GetString() : "",
                        ApiHost = val.TryGetProperty("api_host", out var h) ? h.GetString() : "127.0.0.1",
                        ApiUrl = val.TryGetProperty("api_base_url", out var u) ? u.GetString() : $"http://{h}:5050/api/v1"
                    });
                }
            }
            return Results.Ok(list);
        }
        catch { }
    }

    return Results.Ok(new[]
    {
        new { Id = "localhost",       Deskribapena = "Tokiko Garapena (127.0.0.1)",     WifiSsid = "",              ApiHost = "127.0.0.1",     ApiUrl = "http://localhost:5050/api/v1" },
        new { Id = "etxean",          Deskribapena = "Etxeko WiFi Lokala (euskaltel_urite)", WifiSsid = "euskaltel_urite", ApiHost = "192.168.1.129", ApiUrl = "http://192.168.1.129:5050/api/v1" },
        new { Id = "tolosako_etxea",  Deskribapena = "Tolosako Etxeko WiFi Sarea",     WifiSsid = "MIWIFI_dc7U",   ApiHost = "192.168.1.166", ApiUrl = "http://192.168.1.166:5050/api/v1" },
        new { Id = "eskola",          Deskribapena = "Goierri Eskolako Laborategia",   WifiSsid = "Goierri_Ikasleak", ApiHost = "10.0.0.50",   ApiUrl = "http://10.0.0.50:5050/api/v1" },
        new { Id = "vbox_erronka",    Deskribapena = "VirtualBox DMZ/LAN Barnea",       WifiSsid = "",              ApiHost = "192.168.10.5",  ApiUrl = "http://127.0.0.1:5051/api/v1" }
    });
});

app.MapPost("/api/env/switch/{envId}", async (string envId, HttpContext ctx) =>
{
    if (!IsValidEnvId(envId))
    {
        return Results.BadRequest(new { Success = false, Message = "Sare profil ID baliogabea." });
    }
    var allowedProfiles = LoadAllowedEnvProfiles();
    if (allowedProfiles.Count == 0)
    {
        return Results.Json(new { Success = false, Message = "environments.json ez da aurkitu edo hutsik dago." }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    if (!allowedProfiles.Contains(envId))
    {
        return Results.BadRequest(new { Success = false, Message = $"Sare profila ez da existitzen: {envId}" });
    }

    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    LogAction(user, "SWITCH_ENV", $"Sare ingurunea aldatzen: {envId}");

    // environments.json eguneratu
    if (File.Exists(envJsonPath))
    {
        try
        {
            var json = await File.ReadAllTextAsync(envJsonPath);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var dict = new Dictionary<string, object>();
            dict["active_profile"] = envId;

            if (root.TryGetProperty("profiles", out var prfs))
            {
                dict["profiles"] = JsonSerializer.Deserialize<object>(prfs.GetRawText())!;
            }
            await File.WriteAllTextAsync(envJsonPath, JsonSerializer.Serialize(dict, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            return Results.BadRequest(new { Success = false, Message = $"Ezin izan da environments.json eguneratu: {ex.Message}" });
        }
    }

    string scriptPath = Path.Combine(envDir, "scripts", "switch-env.ps1");
    if (File.Exists(scriptPath))
    {
        var outText = await RunCommandArgsAsync("powershell", new[] { "-ExecutionPolicy", "Bypass", "-File", scriptPath, "-Profile", envId }, envDir);
        return Results.Ok(new { Success = true, Output = outText, Environment = envId });
    }

    return Results.Ok(new { Success = true, Output = $"Profila {envId} hautatu da.", Environment = envId });
});

// WIFI / SARE PROFIL BERRIA GEHITU
app.MapPost("/api/env/add", async (HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    using var reader = new StreamReader(ctx.Request.Body);
    var body = await reader.ReadToEndAsync();

    try
    {
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        string id = root.GetProperty("id").GetString()?.Trim().ToLowerInvariant() ?? "";
        string deskribapena = root.GetProperty("deskribapena").GetString()?.Trim() ?? id;
        string wifiSsid = root.TryGetProperty("wifi_ssid", out var ws) ? ws.GetString()?.Trim() ?? "" : "";
        string apiHost = root.GetProperty("api_host").GetString()?.Trim() ?? "127.0.0.1";
        int apiPort = root.TryGetProperty("api_port", out var ap) ? ap.GetInt32() : 5000;

        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(apiHost) || !IsValidEnvId(id))
        {
            return Results.BadRequest(new { Success = false, Message = "Id baliogarria (^[a-zA-Z0-9_-]+$) eta API Host derrigorrezkoak dira." });
        }

        LogAction(user, "ADD_ENV_PROFILE", $"Profil berria gehitu da: {id} ({deskribapena}) - Host: {apiHost}");

        // environments.json irakurri eta eguneratu
        var dataDict = new Dictionary<string, object>();
        var profilesMap = new Dictionary<string, object>();

        if (File.Exists(envJsonPath))
        {
            var oldJson = await File.ReadAllTextAsync(envJsonPath);
            using var oldDoc = JsonDocument.Parse(oldJson);
            if (oldDoc.RootElement.TryGetProperty("active_profile", out var act))
            {
                dataDict["active_profile"] = act.GetString() ?? id;
            }
            if (oldDoc.RootElement.TryGetProperty("profiles", out var prfs))
            {
                foreach (var p in prfs.EnumerateObject())
                {
                    profilesMap[p.Name] = JsonSerializer.Deserialize<object>(p.Value.GetRawText())!;
                }
            }
        }

        profilesMap[id] = new
        {
            deskribapena,
            wifi_ssid = wifiSsid,
            api_host = apiHost,
            api_port = apiPort,
            api_base_url = $"http://{apiHost}:{apiPort}/api/v1",
            web_url = $"http://{apiHost}:8085",
            chat_url = $"tcp://{apiHost}:5555",
            odoo_url = $"http://{apiHost}:8070",
            tv_kds_url = $"http://{apiHost}:8086"
        };

        dataDict["profiles"] = profilesMap;
        await File.WriteAllTextAsync(envJsonPath, JsonSerializer.Serialize(dataDict, new JsonSerializerOptions { WriteIndented = true }));

        return Results.Ok(new { Success = true, Message = $"Profil berria '{id}' arrakastaz gorde da.", ProfileId = id });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { Success = false, Message = ex.Message });
    }
});

// ---------------------------------------------------------------------------
// 6. ADARKADURA ETA TOPOLOGIA ZUHAITZA (TREE VIEW API)
// ---------------------------------------------------------------------------
app.MapGet("/api/services/tree", async () =>
{
    var tasks = zerbitzuenKatalogoa.Select(async s =>
    {
        var (online, latency) = await TestPortWithLatencyAsync(s.Host, s.Port, 1000);
        return new
        {
            s.Id,
            s.Izena,
            s.Mota,
            Endpoint = $"{s.Host}:{s.Port}",
            s.Port,
            s.Makina,
            s.Gunea,
            s.Vlan,
            s.DockerService,
            Online = online,
            LatencyMs = latency
        };
    });

    var liveServices = (await Task.WhenAll(tasks)).ToDictionary(x => x.Id);

    // 5 Mailako Arkitektura Hierarkikoa (Datu-baseak -> API -> Makinak -> OPNsense -> Bezeroak)
    var tree = new
    {
        Tiers = new[]
        {
            new
            {
                TierNumber = 1,
                TierName = "1. MAILA: DATU-BASEAK (DATA STORAGE)",
                Description = "Datuak iraunkor mantentzen dituzten motorrak (LAN barnean isolatuta)",
                Color = "sky",
                Nodes = new object[]
                {
                    new { Id = "mysql", Name = "MySQL 8.0 (jatetxea_db)", Host = "WinServer2025 (LAN)", Port = 3308, Live = liveServices.GetValueOrDefault("mysql") },
                    new { Id = "postgres", Name = "PostgreSQL 15 (odoo_db)", Host = "WinServer2025 (LAN)", Port = 5432, Live = liveServices.GetValueOrDefault("postgres") }
                }
            },
            new
            {
                TierNumber = 2,
                TierName = "2. MAILA: BACKEND & NEGOZIO LOGIKA",
                Description = "Transakzioak, JWT segurtasuna eta mezu azkarrak bideratzen dituzten zerbitzuak",
                Color = "indigo",
                Nodes = new object[]
                {
                    new { Id = "api", Name = "ASP.NET Core REST API (.NET 10 - Portu 5050)", Host = "WinServer2025 (LAN)", Port = 5050, Live = liveServices.GetValueOrDefault("api"), ConnectsTo = new[] { "mysql" } },
                    new { Id = "chat", Name = "Barne Txat Zerbitzaria (NDJSON TCP)", Host = "Ubuntu DMZ", Port = 5555, Live = liveServices.GetValueOrDefault("chat"), ConnectsTo = new[] { "mysql" } }
                }
            },
            new
            {
                TierNumber = 3,
                TierName = "3. MAILA: ZERBITZARIAK & MAKINA BIRTUALEAK",
                Description = "Sistema eragileak eta ingurune segmentatuak (Active Directory, Web, ERP)",
                Color = "purple",
                Nodes = new object[]
                {
                    new { Id = "winserver", Name = "Erronka-WinServer2025 (LAN · 192.168.10.5)", Host = "LAN Gunea", Port = 3391, Live = (object?)liveServices.GetValueOrDefault("winserver_rdp"), SubServices = "AD, DNS, DHCP, MySQL, .NET API", ConnectsTo = Array.Empty<string>() },
                    new { Id = "ubuntu", Name = "Erronka-Ubuntu (DMZ · 192.168.20.5)", Host = "DMZ Gunea", Port = 2230, Live = (object?)liveServices.GetValueOrDefault("ubuntu_ssh"), SubServices = "Apache 2.4, PHP 8.4", ConnectsTo = Array.Empty<string>() },
                    new { Id = "odoo", Name = "1T Jatetxea Odoo 17 ERP (Portu 8070)", Host = "WinServer2025 (LAN)", Port = 8070, Live = (object?)liveServices.GetValueOrDefault("odoo"), SubServices = "HR, Fitxaketak, Bajak, Kontratuak", ConnectsTo = new[] { "postgres" } },
                    new { Id = "kds_tv", Name = "Sukaldeko KDS TV (Android TV Box)", Host = "Sukaldea (LAN)", Port = 8086, Live = (object?)liveServices.GetValueOrDefault("kds_tv"), SubServices = "Nginx HTML5 KDS", ConnectsTo = new[] { "api" } }
                }
            },
            new
            {
                TierNumber = 4,
                TierName = "4. MAILA: SUEBAKIA, ROUTERRA & SEGURTASUNA",
                Description = "OPNsense Router-on-a-Stick eta Cisco Catalyst 2960 Trunk 802.1Q (Zero-Trust)",
                Color = "rose",
                Nodes = new object[]
                {
                    new { Id = "opnsense", Name = "Erronka-OPNsense Firewall (Router-on-a-Stick)", Host = "Gateway 192.168.10.1", Port = 8443, Live = (object?)liveServices.GetValueOrDefault("opnsense_web"), Rules = "WAN -> DMZ (80/443 Pass), DMZ -> LAN (5000 Pass), DMZ -> DB (Block)" },
                    new { Id = "cisco_switch", Name = "Cisco Catalyst 2960 Kommutadorea", Host = "SVI 192.168.99.2", Port = 22, Live = (object?)new { Online = true, LatencyMs = 1 }, Rules = "VLAN 10 (LAN), VLAN 20 (DMZ), VLAN 30 (WiFi), VLAN 99 (Mgmt)" }
                }
            },
            new
            {
                TierNumber = 5,
                TierName = "5. MAILA: BEZERO APLIKAZIOAK & KANPOKO PUNTUAK",
                Description = "Langile eta bezeroen gailuak (Mahaiak, Kutxak, Sukaldea eta Karta Digitala)",
                Color = "emerald",
                Nodes = new object[]
                {
                    new { Id = "web_bezeroa", Name = "Web Publikoa / Karta (PHP 8.4)", Host = "DMZ (Port 8085)", Port = 8085, Live = (object?)liveServices.GetValueOrDefault("web"), ConnectsTo = new[] { "opnsense", "api" } },
                    new { Id = "tpv_csharp", Name = "Desktop TPV Kutxa (C# WinForms)", Host = "Barra (VLAN 10)", Port = 5000, Live = (object?)new { Online = true, LatencyMs = 1 }, ConnectsTo = new[] { "api" } },
                    new { Id = "javafx_kds", Name = "Sukaldea / Barra / Biltegia (JavaFX)", Host = "Sukaldea (VLAN 10)", Port = 5000, Live = (object?)new { Online = true, LatencyMs = 1 }, ConnectsTo = new[] { "api" } },
                    new { Id = "mobile_zerbitzaria", Name = "Mobile Zerbitzaria (Flutter PDA)", Host = "WiFi Langileak (VLAN 10)", Port = 5000, Live = (object?)new { Online = true, LatencyMs = 3 }, ConnectsTo = new[] { "api" } },
                    new { Id = "mobile_bezeroa", Name = "Mobile Bezeroa (Flutter App)", Host = "WiFi Bezeroak (VLAN 30)", Port = 5000, Live = (object?)new { Online = true, LatencyMs = 3 }, ConnectsTo = new[] { "opnsense", "api" } }
                }
            }
        }
    };

    return Results.Ok(tree);
});

// ---------------------------------------------------------------------------
// 6. INGURUNE FISIKOA ETA INBENTARIOA (LIVE TOPOLOGIA ETA ZERBITZUAK)
// ---------------------------------------------------------------------------
app.MapGet("/api/lab/overview", () =>
{
    return Results.Ok(new
    {
        Topologia = "Bi Cisco SG200-50 (802.1Q Trunk) + OPNsense 25.7 (3 NIC fisiko: WAN / LAN / DMZ)",
        Vlanak = new[]
        {
            new { Vlan = 1,  Izena = "MGMT / NATIVE", Subnet = "192.168.1.0/24",   Gateway = "—",               Ekipoak = "Cisco SG200-50 Mahaia (1.254), Cisco SG200-50 Rack (1.254), Trunk Native" },
            new { Vlan = 10, Izena = "LAN_JATETXEA",  Subnet = "192.168.10.0/24",  Gateway = "192.168.10.1",    Ekipoak = "OPNsense LAN (10.1), WinServer 2025 DC/DNS/DHCP/MySQL (10.5), Admin PC (10.30/.34), Win11 Pro VM (10.33)" },
            new { Vlan = 20, Izena = "DMZ_WEB",       Subnet = "192.168.20.0/24",  Gateway = "192.168.20.1",    Ekipoak = "OPNsense OPT1 (20.1), Ubuntu Server 26.04.1 LTS (20.5: Web :80, API :5050, SSH :22)" },
            new { Vlan = 30, Izena = "WAN_ESKOLA",    Subnet = "192.168.115.0/24", Gateway = "192.168.115.254", Ekipoak = "Goierri Fortinet GW (115.254), OPNsense WAN re2 (115.159)" }
        },
        Hardwareak = new[]
        {
            new { Gailua = "Cisco SG200-50 (Mahaia)", Rola = "1. Switch-a (switch0249ea · 50 portu: LAN/DMZ/WAN + 802.1Q Trunk)" },
            new { Gailua = "Cisco SG200-50 (Rack)",   Rola = "2. Switch-a (switchf81e1e · Rack zerbitzariak + Eskolako Uplink + Trunk)" },
            new { Gailua = "OPNsense 25.7 (FreeBSD)", Rola = "Suebaki / Router nagusia (3 NIC fisiko: re0 LAN, re1 DMZ, re2 WAN)" },
            new { Gailua = "Windows Server 2025",     Rola = "MiniPC Rack (WIN-U1CN1H8S33S · AD DC, DNS, DHCP, SMB ABE, MySQL 8.0, RDP)" },
            new { Gailua = "Ubuntu Server 26.04 LTS", Rola = "MiniPC Rack (1taldea-dmz · Apache/PHP :80, .NET API :5050, SSH :22, ClamAV)" }
        }
    });
});

app.MapGet("/api/lab/physical-status", async (bool? force) =>
{
    var totalSw = Stopwatch.StartNew();

    static async Task<(bool Online, long LatencyMs)> PingHostAsync(string ip, int timeoutMs = 650)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(ip, timeoutMs);
            return (reply.Status == IPStatus.Success, reply.Status == IPStatus.Success ? reply.RoundtripTime : -1);
        }
        catch
        {
            return (false, -1);
        }
    }

    static async Task<object> ProbeTcpSvc(string id, string name, string host, int port, string proto = "TCP", string? note = null)
    {
        var (online, ms) = await TestPortWithLatencyAsync(host, port, 700);
        return new
        {
            Id = id,
            Name = name,
            Port = port,
            Protocol = proto,
            Endpoint = $"{host}:{port}",
            Online = online,
            LatencyMs = ms,
            Detail = online ? (note ?? "Aktibo / Irekita") : "Itxita edo iristezina"
        };
    }

    // 1. Detektatu portatilaren sare-txartel aktibo guztiak (Ethernet / WiFi)
    var localNics = new List<object>();
    var localLabIps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    bool hasDeskEthernetLan = false;
    bool hasDeskEthernetDmz = false;
    bool hasDeskEthernetMgmt = false;
    string tailscaleIp = "";

    try
    {
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up) continue;
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

            var ipProps = nic.GetIPProperties();
            var ipv4List = ipProps.UnicastAddresses
                .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(a => a.Address.ToString())
                .Where(ip => !ip.StartsWith("169.254.") && !ip.StartsWith("127."))
                .ToList();

            if (ipv4List.Count == 0) continue;

            string ip = ipv4List[0];
            bool isTailscaleNic = nic.Name.Contains("Tailscale", StringComparison.OrdinalIgnoreCase)
                || nic.Description.Contains("Tailscale", StringComparison.OrdinalIgnoreCase)
                || ip.StartsWith("100.");
            if (isTailscaleNic)
            {
                tailscaleIp = ip;
                continue;
            }
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
            string mac = string.Join("-", nic.GetPhysicalAddress().GetAddressBytes().Select(b => b.ToString("X2")));
            string gw = ipProps.GatewayAddresses
                .Where(g => g.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(g => g.Address.ToString())
                .FirstOrDefault() ?? "—";
            string dns = ipProps.DnsAddresses
                .Where(d => d.AddressFamily == AddressFamily.InterNetwork)
                .Select(d => d.ToString())
                .FirstOrDefault() ?? "—";
            string suffix = ipProps.DnsSuffix ?? "";
            long speedMbps = nic.Speed > 0 ? nic.Speed / 1_000_000 : 0;

            string vlan = "Beste sarea";
            bool isLab = false;
            if (ip.StartsWith("192.168.10.")) { vlan = "VLAN 10 (LAN)"; isLab = true; hasDeskEthernetLan = true; localLabIps.Add(ip); }
            else if (ip.StartsWith("192.168.20.")) { vlan = "VLAN 20 (DMZ)"; isLab = true; hasDeskEthernetDmz = true; localLabIps.Add(ip); }
            else if (ip.StartsWith("192.168.115.")) { vlan = "VLAN 30 (WAN)"; isLab = true; localLabIps.Add(ip); }
            else if (ip.StartsWith("192.168.1.")) { vlan = "VLAN 1 (Switch Mgmt)"; isLab = true; hasDeskEthernetMgmt = true; localLabIps.Add(ip); }
            else if (ip.StartsWith("172.16.")) { vlan = "Goierri Eskola WiFi"; }
            else if (ip.StartsWith("192.168.56.")) { vlan = "VirtualBox Host-Only"; }
            else if (ip.StartsWith("172.23.") || ip.StartsWith("172.17.")) { vlan = "Hyper-V / WSL"; }

            localNics.Add(new
            {
                Name = nic.Name,
                Description = nic.Description,
                Type = nic.NetworkInterfaceType.ToString(),
                Ip = ip,
                Mac = mac,
                Gateway = gw,
                Dns = dns,
                DnsSuffix = suffix,
                SpeedMbps = speedMbps,
                Vlan = vlan,
                IsLab = isLab
            });
        }
    }
    catch { }

    bool viaTailscale = !string.IsNullOrEmpty(tailscaleIp) && !hasDeskEthernetLan && !hasDeskEthernetDmz;

    // 2. Exekutatu gailu eta zerbitzu proba guztiak paraleloan
    var tPingInternet = PingHostAsync("8.8.8.8", 800);
    var tPingGoierri = PingHostAsync("192.168.115.254", 700);
    var tPingOpnWan = PingHostAsync("192.168.115.159", 700);
    var tPingOpnLan = PingHostAsync("192.168.10.1", 650);
    var tPingOpnDmz = PingHostAsync("192.168.20.1", 650);
    var tPingWinSrv = PingHostAsync("192.168.10.5", 650);
    var tPingUbuntu = PingHostAsync("192.168.20.5", 650);
    var tPingSwMgmt = PingHostAsync("192.168.1.254", 450);

    // OPNsense zerbitzuak
    var tOpnHttps = ProbeTcpSvc("opn_https", "WebGUI HTTPS", "192.168.10.1", 443, "HTTPS", "OPNsense WebGUI (https://192.168.10.1)");
    var tOpnHttp = ProbeTcpSvc("opn_http", "HTTP Redirect", "192.168.10.1", 80, "HTTP", "HTTP -> HTTPS bideraketa");
    var tOpnDns = ProbeTcpSvc("opn_dns", "Unbound DNS", "192.168.10.1", 53, "DNS", "Sareko DNS resolver-a");
    var tOpnDmzGui = ProbeTcpSvc("opn_dmz_gui", "DMZ Gateway :443", "192.168.20.1", 443, "HTTPS", "OPT1/DMZ interfazea aktibo");

    // Windows Server 2025 zerbitzuak
    var tWinDns = ProbeTcpSvc("win_dns", "DNS (jatetxea.local)", "192.168.10.5", 53, "DNS", "AD DNS barne-erresoluzioa");
    var tWinKerb = ProbeTcpSvc("win_kerb", "Active Directory (Kerberos)", "192.168.10.5", 88, "TCP", "jatetxea.local autentifikazioa");
    var tWinLdap = ProbeTcpSvc("win_ldap", "Active Directory (LDAP)", "192.168.10.5", 389, "LDAP", "6 OU · 7 talde · 15 langile · 3 GPO");
    var tWinSmb = ProbeTcpSvc("win_smb", "SMB Fitxategiak (ABE)", "192.168.10.5", 445, "SMB", "\\\\WIN-U1CN1H8S33S\\Jatetxea");
    var tWinMysql = ProbeTcpSvc("win_mysql", "MySQL 8.0 (jatetxea_db)", "192.168.10.5", 3306, "SQL", "Jatetxeko datu-base zentrala");
    var tWinRdp = ProbeTcpSvc("win_rdp", "RDP Urruneko Mahaigaina", "192.168.10.5", 3389, "RDP", "mstsc 192.168.10.5");
    var tWinRm = ProbeTcpSvc("win_winrm", "WinRM Kudeaketa", "192.168.10.5", 5985, "HTTP", "PowerShell Remoting");
    var tWinIis = ProbeTcpSvc("win_iis", "IIS Web Zerbitzaria", "192.168.10.5", 80, "HTTP", "IIS / barne web ataria");

    // Ubuntu DMZ zerbitzuak
    var tUbuSsh = ProbeTcpSvc("ubu_ssh", "OpenSSH Zerbitzaria", "192.168.20.5", 22, "SSH", "ssh taldea1@192.168.20.5");
    var tUbuOdoo = ProbeTcpSvc("ubu_odoo", "Odoo ERP (8069)", "192.168.20.5", 8069, "HTTP", "Odoo ERP webgunea");
    var tUbuOdoo70 = ProbeTcpSvc("ubu_odoo70", "Odoo ERP (8070)", "192.168.20.5", 8070, "HTTP", "Odoo ERP webgunea (:8070)");
    var tUbuTxat = ProbeTcpSvc("ubu_txat", "TCP Txat Zerbitzaria", "192.168.20.5", 5555, "TCP", "1T & Irekia · NDJSON Socket :5555");

    // HTTP sakonagoak Ubuntu DMZ Web (:80) eta API (:5050/health) (UseProxy = false zuzeneko DMZ sarbiderako)
    var tUbuWebHttp = Task.Run(async () =>
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var handler = new HttpClientHandler { UseProxy = false };
            using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(2) };
            var resp = await http.GetAsync("http://192.168.20.5/");
            sw.Stop();
            return (Online: resp.IsSuccessStatusCode, LatencyMs: sw.ElapsedMilliseconds, Detail: $"HTTP {(int)resp.StatusCode} ({resp.ReasonPhrase}) · Apache/PHP 8.4");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return (Online: false, LatencyMs: sw.ElapsedMilliseconds, Detail: $"Ez du erantzuten ({ex.GetType().Name})");
        }
    });

    var tUbuApiHealth = Task.Run(async () =>
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var handler = new HttpClientHandler { UseProxy = false };
            using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(2) };
            var resp = await http.GetAsync("http://192.168.20.5:5050/health");
            sw.Stop();
            string body = await resp.Content.ReadAsStringAsync();
            string dbStatus = "Unknown";
            string dbServer = "192.168.10.5:3306";
            string engine = "MySQL 8.0";
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("database", out var dEl)) dbStatus = dEl.GetString() ?? "Unknown";
                if (doc.RootElement.TryGetProperty("server", out var sEl)) dbServer = sEl.GetString() ?? dbServer;
                if (doc.RootElement.TryGetProperty("engine", out var eEl)) engine = eEl.GetString() ?? engine;
            }
            catch { }
            bool dbConnected = dbStatus.Equals("Connected", StringComparison.OrdinalIgnoreCase);
            return (Online: resp.IsSuccessStatusCode, DbConnected: dbConnected, LatencyMs: sw.ElapsedMilliseconds, Detail: $"Healthy · DB: {dbStatus} ({engine} @ {dbServer})");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return (Online: false, DbConnected: false, LatencyMs: sw.ElapsedMilliseconds, Detail: $"API ez dago erabilgarri ({ex.GetType().Name})");
        }
    });

    // VirtualBox VM guztien egoera (martxan daudenak bakarrik erakusteko diagraman)
    var tVboxVms = Task.Run(async () =>
    {
        bool w11Run = false, wsRun = false, opnRun = false, ubuRun = false;
        string w11Ip = "192.168.10.10", wsIp = "192.168.10.5", opnIp = "192.168.10.1", ubuIp = "192.168.20.5";
        try
        {
            if (File.Exists(vboxPath))
            {
                var runOut = await RunCommandAsync(vboxPath, "list runningvms", vmDir);
                w11Run = runOut.Contains("\"Erronka-Windows11-Pro\"");
                wsRun = runOut.Contains("\"Erronka-WinServer2025\"");
                opnRun = runOut.Contains("\"Erronka-OPNsense\"");
                ubuRun = runOut.Contains("\"Erronka-Ubuntu\"");

                async Task<string> GetGuestIp(string vmName, string preferredPrefix, string fallback)
                {
                    string? firstValid = null;
                    for (int nic = 0; nic <= 2; nic++)
                    {
                        var propOut = await RunCommandAsync(vboxPath, $"guestproperty get \"{vmName}\" \"/VirtualBox/GuestInfo/Net/{nic}/V4/IP\"", vmDir);
                        var m = System.Text.RegularExpressions.Regex.Match(propOut, @"Value:\s*([0-9\.]+)");
                        if (!m.Success) continue;
                        var candidate = m.Groups[1].Value;
                        if (candidate.StartsWith("169.254.") || candidate.StartsWith("127.")) continue;
                        if (candidate.StartsWith(preferredPrefix)) return candidate;
                        firstValid ??= candidate;
                    }
                    return firstValid ?? fallback;
                }

                if (w11Run) w11Ip = await GetGuestIp("Erronka-Windows11-Pro", "192.168.10.", w11Ip);
                if (wsRun) wsIp = await GetGuestIp("Erronka-WinServer2025", "192.168.10.", wsIp);
                if (ubuRun) ubuIp = await GetGuestIp("Erronka-Ubuntu", "192.168.20.", ubuIp);
            }
        }
        catch { }

        var pW11 = w11Run ? await PingHostAsync(w11Ip, 300) : (Online: false, LatencyMs: 0L);
        var pWs = wsRun ? await PingHostAsync(wsIp, 300) : (Online: false, LatencyMs: 0L);
        return (
            W11: (Running: w11Run, Ip: w11Ip, PingOk: pW11.Online, PingMs: pW11.LatencyMs),
            WinSrv: (Running: wsRun, Ip: wsIp, PingOk: pWs.Online, PingMs: pWs.LatencyMs),
            Opn: (Running: opnRun, Ip: opnIp, PingOk: opnRun, PingMs: 0L),
            Ubu: (Running: ubuRun, Ip: ubuIp, PingOk: ubuRun, PingMs: 0L)
        );
    });

    // Auto-detekzioa: SendARP (VLAN 10 LAN) + ICMP (VLAN 20 DMZ / WiFi) — edozein PC edo Cisco AP automatikoki detektatzeko
    var tDiscovered = LabAutoDiscovery.GetDiscoveredDevicesAsync(localLabIps, force == true);

    await Task.WhenAll(
        tPingInternet, tPingGoierri, tPingOpnWan, tPingOpnLan, tPingOpnDmz, tPingWinSrv, tPingUbuntu, tPingSwMgmt,
        tOpnHttps, tOpnHttp, tOpnDns, tOpnDmzGui,
        tWinDns, tWinKerb, tWinLdap, tWinSmb, tWinMysql, tWinRdp, tWinRm, tWinIis,
        tUbuSsh, tUbuOdoo, tUbuOdoo70, tUbuTxat, tUbuWebHttp, tUbuApiHealth, tVboxVms, tDiscovered
    );

    var pingInternet = await tPingInternet;
    var pingGoierri = await tPingGoierri;
    var pingOpnWan = await tPingOpnWan;
    var pingOpnLan = await tPingOpnLan;
    var pingOpnDmz = await tPingOpnDmz;
    var pingWinSrv = await tPingWinSrv;
    var pingUbuntu = await tPingUbuntu;
    var pingSwMgmt = await tPingSwMgmt;
    var ubuWebHttp = await tUbuWebHttp;
    var ubuApiHealth = await tUbuApiHealth;
    var vboxVms = await tVboxVms;
    var win11Vm = vboxVms.W11;
    var winSrvVm = vboxVms.WinSrv;
    var opnVm = vboxVms.Opn;
    var ubuVm = vboxVms.Ubu;
    var discoveredDevices = await tDiscovered;
    var detectedCiscoAp = discoveredDevices.FirstOrDefault(d => d.IsCiscoAp);
    var dynamicClients = discoveredDevices.Where(d => !d.IsCiscoAp).ToList();
    var arpNeighbors = dynamicClients.Select(d => (object)new
    {
        Id = d.Id,
        Ip = d.Ip,
        Mac = d.Mac,
        Hostname = d.Hostname,
        Vendor = d.Vendor,
        Vlan = d.Vlan == "VLAN 10" ? "VLAN 10 (LAN)" : "VLAN 20 (DMZ)",
        Method = d.Method,
        LatencyMs = d.LatencyMs,
        LikelyWifi = d.LikelyWifi,
        Online = true
    }).ToList();

    bool opnOnline = pingOpnLan.Online || pingOpnDmz.Online || pingOpnWan.Online;
    bool winOnline = pingWinSrv.Online;
    bool ubuOnline = pingUbuntu.Online || ubuWebHttp.Online || ubuApiHealth.Online;
    bool rackSwitchOnline = opnOnline || winOnline || ubuOnline || pingSwMgmt.Online;
    bool deskSwitchOnline = (hasDeskEthernetLan || hasDeskEthernetDmz || hasDeskEthernetMgmt) && (rackSwitchOnline || pingSwMgmt.Online);
    bool trunkActive = deskSwitchOnline && rackSwitchOnline;
    bool connectedToLab = hasDeskEthernetLan || hasDeskEthernetDmz || opnOnline || winOnline || ubuOnline;

    var ubuntuServices = new List<object>
    {
        new { Id = "ubu_web", Name = "Apache / PHP 8.4 Web Publikoa", Port = 80, Protocol = "HTTP", Endpoint = "http://192.168.20.5/", Online = ubuWebHttp.Online, LatencyMs = ubuWebHttp.LatencyMs, Detail = ubuWebHttp.Detail },
        new { Id = "ubu_api", Name = ".NET 10 REST API (/health)", Port = 5050, Protocol = "HTTP", Endpoint = "http://192.168.20.5:5050/health", Online = ubuApiHealth.Online, LatencyMs = ubuApiHealth.LatencyMs, Detail = ubuApiHealth.Detail },
        await tUbuTxat,
        await tUbuSsh,
        await tUbuOdoo,
        await tUbuOdoo70
    };

    var winServices = new List<object>
    {
        await tWinKerb,
        await tWinLdap,
        await tWinDns,
        await tWinSmb,
        await tWinMysql,
        await tWinRdp,
        await tWinRm,
        await tWinIis
    };

    var opnServices = new List<object>
    {
        await tOpnHttps,
        await tOpnHttp,
        await tOpnDns,
        await tOpnDmzGui
    };

    bool gwOnline = pingGoierri.Online || (viaTailscale && (winOnline || ubuOnline || opnOnline));
    bool opnWanOnline = pingOpnWan.Online || (viaTailscale && (winOnline || ubuOnline || opnOnline));
    bool wanInferred = !pingGoierri.Online && gwOnline;

    var nodes = new Dictionary<string, object>
    {
        ["internet"] = new
        {
            Id = "internet",
            Name = "Internet / ISP",
            Subtitle = "8.8.8.8 · Irteera 81.45.103.33",
            Zone = "WAN",
            Vlan = "Kanpokoa",
            Ip = "8.8.8.8",
            Mac = "—",
            Os = "ISP Core (10.187.3.77 → 10.143.80.4)",
            Online = pingInternet.Online,
            LatencyMs = pingInternet.LatencyMs,
            Services = new object[]
            {
                new { Id = "inet_icmp", Name = "Interneterako Irteera (ICMP)", Port = 0, Protocol = "ICMP", Endpoint = "8.8.8.8", Online = pingInternet.Online, LatencyMs = pingInternet.LatencyMs, Detail = pingInternet.Online ? $"Erantzuna {pingInternet.LatencyMs} ms" : "Konexiorik gabe" }
            }
        },
        ["goierri_gw"] = new
        {
            Id = "goierri_gw",
            Name = "Goierri Eskola Gateway",
            Subtitle = "Fortinet Firewall / DHCP + SW Goierri",
            Zone = "WAN",
            Vlan = "VLAN 30 (WAN)",
            Ip = "192.168.115.254",
            Mac = "00-09-0f-09-00-0d",
            Os = "Fortinet FortiGate · Eskolako Sare Nagusia",
            Online = gwOnline,
            LatencyMs = pingGoierri.Online ? pingGoierri.LatencyMs : (wanInferred ? pingOpnLan.LatencyMs : 0),
            Services = new object[]
            {
                new { Id = "gw_icmp", Name = "WAN Gateway / DHCP", Port = 0, Protocol = "ICMP", Endpoint = "192.168.115.254", Online = gwOnline, LatencyMs = pingGoierri.Online ? pingGoierri.LatencyMs : (wanInferred ? pingOpnLan.LatencyMs : 0), Detail = pingGoierri.Online ? $"Eskolako pasabidea OK ({pingGoierri.LatencyMs} ms)" : (wanInferred ? "Tailscale bidez aktibo (WAN irteera martxan)" : "Iristezina") }
            }
        },
        ["sw_rack"] = new
        {
            Id = "sw_rack",
            Name = "Rack Switch (Cisco SG200-50)",
            Subtitle = "switchf81e1e · 50-Port Gigabit Smart",
            Zone = "RACK",
            Vlan = "VLAN 1, 10, 20, 30 (802.1Q)",
            Ip = "192.168.1.254 (VLAN 1)",
            Mac = "ec-1d-8b-f8-1e-1e",
            Os = "Cisco SG200-50 · Startup Config Gordeta",
            Online = rackSwitchOnline,
            LatencyMs = pingOpnLan.Online ? pingOpnLan.LatencyMs : pingSwMgmt.LatencyMs,
            PortMap = new[]
            {
                new { Block = "LAN (VLAN 10 · 10UP)", Ports = "GE1–GE6 / GE25–GE30", Connected = "OPNsense LAN (re0), Windows Server 2025 (10.5)" },
                new { Block = "DMZ (VLAN 20 · 20UP)", Ports = "GE7–GE12 / GE31–GE36", Connected = "OPNsense OPT1 (re1), Ubuntu Server DMZ (20.5)" },
                new { Block = "WAN (VLAN 30 · 30UP)", Ports = "GE13–GE18 / GE37–GE42", Connected = "Goierri Uplink (115.254), OPNsense WAN (re2)" },
                new { Block = "TRUNK / MGMT (1UP, 10T, 20T, 30T)", Ports = "GE19–GE24 / GE43–GE50", Connected = "Pareteko Kableatu Egituratua ↔ Mahaiko Switch" }
            },
            Services = new object[]
            {
                new { Id = "swr_l2", Name = "L2 VLAN Switching (10/20/30)", Port = 0, Protocol = "802.1Q", Endpoint = "switchf81e1e", Online = rackSwitchOnline, LatencyMs = pingOpnLan.LatencyMs, Detail = rackSwitchOnline ? "Trafikoa aktibo VLAN guztietan" : "Ez da trafikorik detektatzen" },
                new { Id = "swr_mgmt", Name = "WebGUI Kudeaketa (VLAN 1)", Port = 80, Protocol = "HTTP", Endpoint = "http://192.168.1.254", Online = pingSwMgmt.Online, LatencyMs = pingSwMgmt.LatencyMs, Detail = pingSwMgmt.Online ? "VLAN 1 zuzenean eskuragarri" : "VLAN 1 atakatik soilik (Trunk/MGMT)" }
            }
        },
        ["opnsense"] = new
        {
            Id = "opnsense",
            Name = "OPNsense 25.7 Firewall",
            Subtitle = "OPNsense.internal · 3 NIC Fisiko",
            Zone = "RACK",
            Vlan = "WAN (30) · LAN (10) · DMZ (20)",
            Ip = "192.168.10.1 / 20.1 / 115.159",
            Mac = "re0: 00-e0-ff-68-0f-ff | re1: bc-ee-7b-77-22-ec | re2: 00-18-e7-16-65-0c",
            Os = "OPNsense 25.7 (amd64) · FreeBSD 14.3",
            Online = opnOnline,
            LatencyMs = pingOpnLan.Online ? pingOpnLan.LatencyMs : pingOpnDmz.LatencyMs,
            Interfaces = new[]
            {
                new { Name = "WAN (re2)", Ip = "192.168.115.159/24", Mac = "00-18-e7-16-65-0c", Vlan = "VLAN 30", Online = opnWanOnline, LatencyMs = pingOpnWan.Online ? pingOpnWan.LatencyMs : (wanInferred ? pingOpnLan.LatencyMs : 0) },
                new { Name = "LAN (re0)", Ip = "192.168.10.1/24", Mac = "00-e0-ff-68-0f-ff", Vlan = "VLAN 10", Online = pingOpnLan.Online, LatencyMs = pingOpnLan.LatencyMs },
                new { Name = "OPT1 / DMZ (re1)", Ip = "192.168.20.1/24", Mac = "bc-ee-7b-77-22-ec", Vlan = "VLAN 20", Online = pingOpnDmz.Online, LatencyMs = pingOpnDmz.LatencyMs }
            },
            FirewallRules = new[]
            {
                "OPT1 (1): BLOCK DMZ (192.168.20.0/24) → LAN (192.168.10.0/24) [Zero-Trust]",
                "OPT1 (2): PASS DMZ → MySQL 192.168.10.5:3306 & Internet",
                "LAN: PASS LAN (192.168.10.0/24) → Any (DMZ + Internet)"
            },
            Services = opnServices
        },
        ["winserver"] = new
        {
            Id = "winserver",
            Name = "Windows Server 2025",
            Subtitle = "WIN-U1CN1H8S33S.jatetxea.local",
            Zone = "LAN",
            Vlan = "VLAN 10 (LAN)",
            Ip = "192.168.10.5",
            Mac = "00-e0-4c-43-24-63",
            Os = "Windows Server 2025 · AD DC + DNS + DHCP + MySQL 8.0",
            Online = winOnline,
            LatencyMs = pingWinSrv.LatencyMs,
            Services = winServices
        },
        ["ubuntu_dmz"] = new
        {
            Id = "ubuntu_dmz",
            Name = "Ubuntu Server DMZ",
            Subtitle = "1taldea-dmz · Web Publikoa & REST API",
            Zone = "DMZ",
            Vlan = "VLAN 20 (DMZ)",
            Ip = "192.168.20.5",
            Mac = "00-e0-4c-22-a0-9c",
            Os = "Ubuntu Server 26.04.1 LTS · Docker + ClamAV",
            Online = ubuOnline,
            LatencyMs = pingUbuntu.LatencyMs,
            DbBridgeOk = ubuApiHealth.DbConnected,
            Services = ubuntuServices
        },
        ["sw_desk"] = new
        {
            Id = "sw_desk",
            Name = "Mahaiko Switch (Cisco SG200-50)",
            Subtitle = "switch0249ea · 50-Port Gigabit Smart",
            Zone = "MAHAIA",
            Vlan = "VLAN 1, 10, 20, 30 (802.1Q)",
            Ip = "192.168.1.254 (VLAN 1)",
            Mac = "bc-f1-f2-02-49-ea",
            Os = "Cisco SG200-50 · Startup Config Gordeta",
            Online = deskSwitchOnline,
            LatencyMs = pingOpnLan.Online ? pingOpnLan.LatencyMs : 0,
            PortMap = new[]
            {
                new { Block = "LAN (VLAN 10 · 10UP)", Ports = "GE1–GE6 / GE25–GE30", Connected = "Admin Portatila (Kable Urdina + USB-GbE), Taldekideak" },
                new { Block = "DMZ (VLAN 20 · 20UP)", Ports = "GE7–GE12 / GE31–GE36", Connected = "DMZ zuzeneko probak (192.168.20.x)" },
                new { Block = "WAN (VLAN 30 · 30UP)", Ports = "GE13–GE18 / GE37–GE42", Connected = "Goierri Eskola zuzeneko probak (192.168.115.x)" },
                new { Block = "TRUNK / MGMT (1UP, 10T, 20T, 30T)", Ports = "GE19–GE24 / GE43–GE50", Connected = "Kable Beltza Cat6 → Pareteko Hartunea → Rack Switch" }
            },
            Services = new object[]
            {
                new { Id = "swd_l2", Name = "Mahai Gaineko Switching (1 Gbps)", Port = 0, Protocol = "802.1Q", Endpoint = "switch0249ea", Online = deskSwitchOnline, LatencyMs = 0, Detail = deskSwitchOnline ? "Ethernet lotura aktibo mahaian" : "Ez dago laborategiko Ethernet loturarik" },
                new { Id = "swd_mgmt", Name = "WebGUI Kudeaketa (VLAN 1)", Port = 80, Protocol = "HTTP", Endpoint = "http://192.168.1.254", Online = pingSwMgmt.Online, LatencyMs = pingSwMgmt.LatencyMs, Detail = pingSwMgmt.Online ? "VLAN 1 eskuragarri" : "GE19–GE24 (VLAN 1) atakatik sartu" }
            }
        },
        ["admin_laptop"] = new
        {
            Id = "admin_laptop",
            Name = viaTailscale ? "Admin Portatila (Tailscale VPN)" : "Admin Portatila (ANDER-SGB5PRO)",
            Subtitle = viaTailscale ? $"Tailscale VPN Aktibo ({tailscaleIp}) · Etxetik konektatuta" : "IT Kontrol Zentrala (:5000) · Kudeaketa",
            Zone = "MAHAIA",
            Vlan = hasDeskEthernetLan ? "VLAN 10 (LAN)" : (hasDeskEthernetDmz ? "VLAN 20 (DMZ)" : (viaTailscale ? "Tailscale VPN (Etxetik)" : "Lokala")),
            Ip = localLabIps.Count > 0 ? string.Join(" · ", localLabIps) : (viaTailscale ? $"Tailscale {tailscaleIp}" : "127.0.0.1"),
            Mac = "34-99-71-E4-43-ED / 40-ED-00-F8-6F-36",
            Os = viaTailscale ? $"Windows 11 · Tailscale Mesh VPN ({tailscaleIp})" : "Windows 11 · Realtek USB GbE #3 + TP-LINK USB GbE",
            Online = true,
            LatencyMs = 0,
            Services = new object[]
            {
                new { Id = "adm_panel", Name = "IT Kontrol Zentrala (Web)", Port = 5000, Protocol = "HTTP", Endpoint = "http://localhost:5000", Online = true, LatencyMs = 0, Detail = "Kestrel .NET zerbitzaria martxan" },
                new { Id = "adm_ts", Name = "Tailscale VPN (Etxetik)", Port = 0, Protocol = "VPN", Endpoint = string.IsNullOrEmpty(tailscaleIp) ? "Deskonektatuta" : tailscaleIp, Online = !string.IsNullOrEmpty(tailscaleIp), LatencyMs = 0, Detail = viaTailscale ? "Urruneko konexioa aktibo (ez dago LAN kablez)" : (!string.IsNullOrEmpty(tailscaleIp) ? $"Prest ({tailscaleIp})" : "Ez dago aktibo") }
            }
        },
        ["win11_vm"] = new
        {
            Id = "win11_vm",
            Name = "Windows 11 Pro (VM Bridged)",
            Subtitle = "WINDOWS11PRO1T · Aplikazioen makina · Domeinuan (jatetxea.local)",
            Zone = "MAHAIA",
            Vlan = "VLAN 10 (LAN · DHCP 192.168.10.10–254)",
            Ip = win11Vm.Ip,
            Mac = "08-00-27-61-8B-54",
            Os = "Windows 11 Pro · VirtualBox Bridged (DHCP: 192.168.10.5)",
            Online = win11Vm.Running,
            LatencyMs = win11Vm.PingMs,
            Services = new object[]
            {
                new { Id = "w11_vbox", Name = "VirtualBox Makina Egoera", Port = 0, Protocol = "VBox", Endpoint = "Erronka-Windows11-Pro", Online = win11Vm.Running, LatencyMs = 0, Detail = win11Vm.Running ? $"Running · IP LAN (DHCP): {win11Vm.Ip}" : "Itzalita (Stopped)" },
                new { Id = "w11_ad", Name = "AD Domeinua + DHCP (192.168.10.5)", Port = 0, Protocol = "AD", Endpoint = "jatetxea.local", Online = win11Vm.Running && winOnline, LatencyMs = pingWinSrv.LatencyMs, Detail = (win11Vm.Running && winOnline) ? "WIN-U1CN1H8S33S domeinuarekin lotuta (DHCP 192.168.10.10–254)" : "Makina edo DC itzalita" }
            }
        },
        ["winserver_vm"] = new
        {
            Id = "winserver_vm",
            Name = "Windows Server 2025 (VM)",
            Subtitle = "ERRONKA-WINSERV · AD DC + DNS + DHCP (intlan)",
            Zone = "MAHAIA",
            Vlan = "VLAN 10 (intlan)",
            Ip = winSrvVm.Ip,
            Mac = "08-00-27-90-1C-E5",
            Os = "Windows Server 2025 · VirtualBox intlan (DHCP 10–254)",
            Online = winSrvVm.Running,
            LatencyMs = winSrvVm.PingMs,
            Services = new object[]
            {
                new { Id = "wsvm_vbox", Name = "VirtualBox Makina Egoera", Port = 0, Protocol = "VBox", Endpoint = "Erronka-WinServer2025", Online = winSrvVm.Running, LatencyMs = 0, Detail = winSrvVm.Running ? $"Running · IP intlan: {winSrvVm.Ip}" : "Itzalita (Stopped)" },
                new { Id = "wsvm_dhcp", Name = "LAN DHCP + AD/DNS (jatetxea.local)", Port = 53, Protocol = "DHCP", Endpoint = $"{winSrvVm.Ip} (10–254)", Online = winSrvVm.Running, LatencyMs = 0, Detail = winSrvVm.Running ? "Scope 192.168.10.10–254 aktibo" : "Makina itzalita" }
            }
        },
        ["opnsense_vm"] = new
        {
            Id = "opnsense_vm",
            Name = "OPNsense Firewall (VM)",
            Subtitle = "Erronka-OPNsense · VirtualBox Router/FW",
            Zone = "MAHAIA",
            Vlan = "intlan + intdmz",
            Ip = opnVm.Ip,
            Mac = "VirtualBox NAT + intlan + intdmz",
            Os = "OPNsense 26.7 · WebGUI :8443 / SSH :2231",
            Online = opnVm.Running,
            LatencyMs = 0L,
            Services = new object[]
            {
                new { Id = "opnvm_vbox", Name = "VirtualBox Makina Egoera", Port = 0, Protocol = "VBox", Endpoint = "Erronka-OPNsense", Online = opnVm.Running, LatencyMs = 0, Detail = opnVm.Running ? "Running · LAN 10.1 / DMZ 20.1" : "Itzalita (Stopped)" }
            }
        },
        ["ubuntu_vm"] = new
        {
            Id = "ubuntu_vm",
            Name = "Ubuntu Server DMZ (VM)",
            Subtitle = "Erronka-Ubuntu · Docker Web/API/Odoo + Txat",
            Zone = "MAHAIA",
            Vlan = "VLAN 20 (intdmz)",
            Ip = ubuVm.Ip,
            Mac = "08-00-27-F1-7E-AB",
            Os = "Ubuntu LTS · SSH :2230 / Txat :5555 / Web :8088 / API :5051",
            Online = ubuVm.Running,
            LatencyMs = 0L,
            Services = ubuVm.Running
                ? new object[]
                {
                    new { Id = "ubuvm_vbox", Name = "VirtualBox Makina Egoera", Port = 0, Protocol = "VBox", Endpoint = "Erronka-Ubuntu", Online = true, LatencyMs = 0L, Detail = "Running · DMZ 192.168.20.5" },
                    await ProbeTcpSvc("ubuvm_txat", "TCP Txat Zerbitzaria", "127.0.0.1", 5555, "TCP", "1T & Irekia · NDJSON Socket :5555"),
                    await ProbeTcpSvc("ubuvm_ssh", "OpenSSH Zerbitzaria", "127.0.0.1", 2230, "SSH", "ssh -p 2230 ander@127.0.0.1"),
                    await ProbeTcpSvc("ubuvm_web", "Web Publikoa (PHP 8.4)", "127.0.0.1", 8088, "HTTP", "http://127.0.0.1:8088"),
                    await ProbeTcpSvc("ubuvm_api", ".NET 10 REST API", "127.0.0.1", 5051, "HTTP", "http://127.0.0.1:5051/health"),
                    await ProbeTcpSvc("ubuvm_odoo", "Odoo ERP (8069)", "127.0.0.1", 8069, "HTTP", "http://127.0.0.1:8069")
                }
                : new object[]
                {
                    new { Id = "ubuvm_vbox", Name = "VirtualBox Makina Egoera", Port = 0, Protocol = "VBox", Endpoint = "Erronka-Ubuntu", Online = false, LatencyMs = 0L, Detail = "Itzalita (Stopped)" }
                }
        },
        ["cisco_ap"] = new
        {
            Id = "cisco_ap",
            Name = "Cisco AP WiFi Emailea",
            Subtitle = "Mahai gaineko Switch-ean konektatua (Access Point)",
            Zone = "MAHAIA",
            Vlan = detectedCiscoAp != null ? detectedCiscoAp.Vlan : "VLAN 10 / 20 (WiFi)",
            Ip = detectedCiscoAp != null ? detectedCiscoAp.Ip : "L2 Bridge (Switch Mahaia)",
            Mac = detectedCiscoAp != null ? detectedCiscoAp.Mac : "Cisco Wireless AP",
            Os = "Cisco Access Point · WiFi 802.11",
            Online = detectedCiscoAp != null || deskSwitchOnline,
            LatencyMs = detectedCiscoAp != null ? detectedCiscoAp.LatencyMs : 0L,
            Services = new object[]
            {
                new { Id = "ap_uplink", Name = "Ethernet Uplink (Mahaiko Switch)", Port = 0, Protocol = "ETH", Endpoint = "Cisco SG200-50 Mahaia", Online = deskSwitchOnline || detectedCiscoAp != null, LatencyMs = detectedCiscoAp?.LatencyMs ?? 0L, Detail = detectedCiscoAp != null ? $"Cisco AP detektatuta ({detectedCiscoAp.Ip})" : "Mahai gaineko switch-ean konektatuta" },
                new { Id = "ap_wifi", Name = "WiFi Sarbide Puntua (Bezeroak / PCak)", Port = 0, Protocol = "WiFi", Endpoint = $"{dynamicClients.Count(d => d.LikelyWifi)} WiFi gailu", Online = deskSwitchOnline || dynamicClients.Any(d => d.LikelyWifi), LatencyMs = 0L, Detail = dynamicClients.Any(d => d.LikelyWifi) ? $"{dynamicClients.Count(d => d.LikelyWifi)} bezero aktibo detektatuta" : "Seinalea igortzen / bezeroen zain" }
            }
        }
    };

    // Gehitu automatikoki detektatutako PC / gailu guztiak nodo eta lotura bezala
    var linksList = new List<object>
    {
        new { Id = "lnk_inet_gw",      From = "internet",     To = "goierri_gw",   Label = "ISP Core",             Cable = "Zuntz / Eskola Core",   Vlan = "WAN",     Online = pingInternet.Online && gwOnline, LatencyMs = pingInternet.LatencyMs },
        new { Id = "lnk_gw_swrack",    From = "goierri_gw",   To = "sw_rack",      Label = "Uplink · GE13-18",     Cable = "Ethernet Uplink",       Vlan = "VLAN 30", Online = gwOnline && rackSwitchOnline,      LatencyMs = pingGoierri.Online ? pingGoierri.LatencyMs : pingOpnLan.LatencyMs },
        new { Id = "lnk_swrack_wan",   From = "sw_rack",      To = "opnsense",     Label = "WAN re2 · .115.159",   Cable = "Ethernet (VLAN 30)",    Vlan = "VLAN 30", Online = opnWanOnline,                        LatencyMs = pingOpnWan.Online ? pingOpnWan.LatencyMs : pingOpnLan.LatencyMs },
        new { Id = "lnk_swrack_lan",   From = "sw_rack",      To = "opnsense",     Label = "LAN re0 · .10.1",      Cable = "Ethernet (VLAN 10)",    Vlan = "VLAN 10", Online = pingOpnLan.Online,                           LatencyMs = pingOpnLan.LatencyMs },
        new { Id = "lnk_swrack_dmz",   From = "sw_rack",      To = "opnsense",     Label = "OPT1 re1 · .20.1",     Cable = "Ethernet (VLAN 20)",    Vlan = "VLAN 20", Online = pingOpnDmz.Online,                           LatencyMs = pingOpnDmz.LatencyMs },
        new { Id = "lnk_swrack_win",   From = "sw_rack",      To = "winserver",    Label = "LAN GE1-6 · .10.5",    Cable = "Ethernet Cat6 (LAN)",   Vlan = "VLAN 10", Online = winOnline,                                   LatencyMs = pingWinSrv.LatencyMs },
        new { Id = "lnk_swrack_ubu",   From = "sw_rack",      To = "ubuntu_dmz",   Label = "DMZ GE7-12 · .20.5",  Cable = "Ethernet Cat6 (DMZ)",   Vlan = "VLAN 20", Online = ubuOnline,                                   LatencyMs = pingUbuntu.LatencyMs },
        new { Id = "lnk_trunk",        From = "sw_rack",      To = "sw_desk",      Label = "802.1Q TRUNK (10T/20T/30T)", Cable = "Pareteko Hartunea + Kable Beltza Cat6", Vlan = "TRUNK", Online = trunkActive, LatencyMs = pingOpnLan.LatencyMs },
        new { Id = "lnk_swdesk_admin", From = "sw_desk",      To = "admin_laptop", Label = viaTailscale ? $"Tailscale VPN · {tailscaleIp}" : $"LAN GE1 · {localLabIps.Count} kable", Cable = viaTailscale ? "Tailscale Mesh VPN (Etxetik → Laborategia)" : "Kable Urdina Cat6 (1 Gbps)", Vlan = viaTailscale ? "VPN" : "VLAN 10", Online = hasDeskEthernetLan || hasDeskEthernetDmz || viaTailscale, LatencyMs = 0L },
        new { Id = "lnk_admin_win11",  From = "admin_laptop", To = "win11_vm",     Label = $"intlan · {win11Vm.Ip}",  Cable = "VirtualBox intlan", Vlan = "VLAN 10", Online = win11Vm.Running, LatencyMs = win11Vm.PingMs },
        new { Id = "lnk_admin_winsrv", From = "admin_laptop", To = "winserver_vm", Label = $"intlan · {winSrvVm.Ip}", Cable = "VirtualBox intlan", Vlan = "VLAN 10", Online = winSrvVm.Running, LatencyMs = winSrvVm.PingMs },
        new { Id = "lnk_admin_opn",    From = "admin_laptop", To = "opnsense_vm",  Label = $"VBox · {opnVm.Ip}",      Cable = "VirtualBox intlan/dmz", Vlan = "VLAN 10", Online = opnVm.Running, LatencyMs = 0L },
        new { Id = "lnk_admin_ubu",    From = "admin_laptop", To = "ubuntu_vm",    Label = $"intdmz · {ubuVm.Ip}",    Cable = "VirtualBox intdmz", Vlan = "VLAN 20", Online = ubuVm.Running, LatencyMs = 0L },
        new { Id = "lnk_swdesk_ap",    From = "sw_desk",      To = "cisco_ap",     Label = "Ethernet → Cisco AP",  Cable = "Ethernet (Mahaiko Switch → AP)", Vlan = "WIFI", Online = deskSwitchOnline || detectedCiscoAp != null, LatencyMs = detectedCiscoAp?.LatencyMs ?? 0L },
        new { Id = "lnk_dmz_mysql",    From = "ubuntu_dmz",   To = "winserver",    Label = "API :5050 → MySQL :3306", Cable = "Fluxu Logikoa (OPNsense)", Vlan = "APP", Online = ubuApiHealth.DbConnected, LatencyMs = ubuApiHealth.LatencyMs }
    };

    int activeDynLinks = 0;
    foreach (var dev in dynamicClients)
    {
        string parentId = dev.LikelyWifi ? "cisco_ap" : "sw_desk";
        string linkLabel = dev.LikelyWifi ? $"WiFi · {dev.Ip}" : $"{dev.Vlan} · {dev.Ip}";
        string cableDesc = dev.LikelyWifi ? "WiFi (Cisco AP bidez)" : $"Ethernet (Mahaiko Switch · {dev.Vlan})";
        nodes[dev.Id] = new
        {
            Id = dev.Id,
            Name = dev.Hostname,
            Subtitle = $"{dev.Vendor} · Auto-detektatuta ({dev.Method})",
            Zone = "MAHAIA",
            Vlan = dev.Vlan == "VLAN 10" ? "VLAN 10 (LAN)" : "VLAN 20 (DMZ)",
            Ip = dev.Ip,
            Mac = dev.Mac,
            Os = $"{dev.Vendor} ({(dev.LikelyWifi ? "WiFi / Cisco AP" : "Ethernet Switch")})",
            Online = true,
            LatencyMs = dev.LatencyMs,
            IsDynamic = true,
            LikelyWifi = dev.LikelyWifi,
            Services = new object[]
            {
                new { Id = dev.Id + "_net", Name = dev.LikelyWifi ? "WiFi Konexioa (Cisco AP)" : "Ethernet Konexioa (Mahaiko Switch)", Port = 0, Protocol = dev.Method, Endpoint = dev.Ip, Online = true, LatencyMs = dev.LatencyMs, Detail = $"Automatikoki detektatuta · {dev.Vlan}" }
            }
        };
        linksList.Add(new
        {
            Id = "lnk_" + dev.Id,
            From = parentId,
            To = dev.Id,
            Label = linkLabel,
            Cable = cableDesc,
            Vlan = dev.LikelyWifi ? "WIFI" : dev.Vlan,
            Online = true,
            LatencyMs = dev.LatencyMs
        });
        activeDynLinks++;
    }

    totalSw.Stop();

    int runningVmCount = new[] { win11Vm.Running, winSrvVm.Running, opnVm.Running, ubuVm.Running }.Count(x => x);
    int baseNodes = 9 + runningVmCount;
    int baseOnline = new[] { pingInternet.Online, gwOnline, rackSwitchOnline, opnOnline, winOnline, ubuOnline, deskSwitchOnline, true, (deskSwitchOnline || detectedCiscoAp != null) }.Count(x => x) + runningVmCount;
    int totalNodes = baseNodes + dynamicClients.Count;
    int onlineNodes = baseOnline + dynamicClients.Count;

    int baseActiveLinks = new[]
    {
        pingInternet.Online && gwOnline,
        gwOnline && rackSwitchOnline,
        opnWanOnline,
        pingOpnLan.Online,
        pingOpnDmz.Online,
        winOnline,
        ubuOnline,
        trunkActive,
        hasDeskEthernetLan || hasDeskEthernetDmz || viaTailscale,
        runningVmCount > 0,
        deskSwitchOnline || detectedCiscoAp != null,
        ubuApiHealth.DbConnected
    }.Count(x => x);

    return Results.Ok(new
    {
        Timestamp = DateTime.Now.ToString("HH:mm:ss"),
        ViaTailscale = viaTailscale,
        TailscaleIp = tailscaleIp,
        ScanMs = totalSw.ElapsedMilliseconds,
        ConnectedToLab = connectedToLab,
        Summary = new
        {
            OnlineNodes = onlineNodes,
            TotalNodes = totalNodes,
            ActiveLinks = baseActiveLinks + activeDynLinks,
            TotalLinks = linksList.Count,
            DmzToMysqlOk = ubuApiHealth.DbConnected,
            InternetOk = pingInternet.Online,
            DynamicCount = dynamicClients.Count
        },
        LocalNics = localNics,
        Nodes = nodes,
        Links = linksList,
        DynamicDevices = dynamicClients,
        ArpNeighbors = arpNeighbors
    });
});

app.MapPost("/api/lab/connect/{target}/{protocol}", (string target, string protocol, HttpContext ctx) =>
{
    string user = ctx.Request.Headers["X-Admin-User"].FirstOrDefault() ?? "Admin";
    string t = target.ToLowerInvariant();
    string p = protocol.ToLowerInvariant();
    LogAction(user, $"LAB_CONNECT_{p.ToUpperInvariant()}", $"Gailu fisikoa: {target}");

    if (t == "opnsense" && p == "web")
    {
        LaunchInteractiveProcess("cmd.exe", "/c start \"\" \"https://192.168.10.1\"", projectRoot);
        return Results.Ok(new { Success = true, Message = "OPNsense WebGUI (https://192.168.10.1) nabigatzailean irekita." });
    }
    if (t == "opnsense" && p == "web_dmz")
    {
        LaunchInteractiveProcess("cmd.exe", "/c start \"\" \"https://192.168.20.1\"", projectRoot);
        return Results.Ok(new { Success = true, Message = "OPNsense DMZ WebGUI (https://192.168.20.1) nabigatzailean irekita." });
    }
    if (t == "opnsense" && p == "ssh")
    {
        string psScript = Path.Combine(Path.GetTempPath(), "jatetxea_fisikoa_opnsense_ssh.ps1");
        File.WriteAllText(psScript,
            "$host.UI.RawUI.WindowTitle = '1T Jatetxea - OPNsense Firewall SSH (192.168.10.1)'\r\n" +
            "ssh -o StrictHostKeyChecking=no root@192.168.10.1\r\n");
        Process.Start(new ProcessStartInfo { FileName = "conhost.exe", Arguments = $"powershell.exe -NoExit -ExecutionPolicy Bypass -File \"{psScript}\"", WorkingDirectory = projectRoot, UseShellExecute = true });
        return Results.Ok(new { Success = true, Message = "OPNsense SSH terminala (root@192.168.10.1) irekita." });
    }
    if ((t == "winserver" || t == "winserver_vm") && p == "rdp")
    {
        string rdpFile = Path.Combine(Path.GetTempPath(), "jatetxea_fisikoa_winserver.rdp");
        File.WriteAllText(rdpFile,
            "full address:s:192.168.10.5\r\n" +
            "username:s:WIN-U1CN1H8S33S\\Administrador\r\n" +
            "prompt for credentials:i:1\r\n" +
            "screen mode id:i:2\r\n" +
            "smart sizing:i:1\r\n");
        try { Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = $"\"{rdpFile}\"", UseShellExecute = true }); }
        catch { LaunchInteractiveProcess("mstsc.exe", $"\"{rdpFile}\"", projectRoot); }
        return Results.Ok(new { Success = true, Message = "Windows Server 2025 RDP (192.168.10.5) irekita." });
    }
    if ((t == "winserver" || t == "winserver_vm") && p == "ssh")
    {
        string psScript = Path.Combine(Path.GetTempPath(), "jatetxea_fisikoa_winserver_ssh.ps1");
        File.WriteAllText(psScript,
            "$host.UI.RawUI.WindowTitle = '1T Jatetxea - Windows Server 2025 SSH (192.168.10.5)'\r\n" +
            "ssh -o StrictHostKeyChecking=no Administrador@192.168.10.5\r\n");
        Process.Start(new ProcessStartInfo { FileName = "conhost.exe", Arguments = $"powershell.exe -NoExit -ExecutionPolicy Bypass -File \"{psScript}\"", WorkingDirectory = projectRoot, UseShellExecute = true });
        return Results.Ok(new { Success = true, Message = "Windows Server 2025 SSH terminala (Administrador@192.168.10.5) irekita." });
    }
    if (t == "win11_vm" && p == "rdp")
    {
        string rdpFile = Path.Combine(Path.GetTempPath(), "jatetxea_win11_pro.rdp");
        File.WriteAllText(rdpFile,
            "full address:s:127.0.0.1:3392\r\n" +
            "prompt for credentials:i:1\r\n" +
            "screen mode id:i:2\r\n" +
            "smart sizing:i:1\r\n");
        try { Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = $"\"{rdpFile}\"", UseShellExecute = true }); }
        catch { LaunchInteractiveProcess("mstsc.exe", $"\"{rdpFile}\"", projectRoot); }
        return Results.Ok(new { Success = true, Message = "Windows 11 Pro VM Control Remoto / RDP (127.0.0.1:3392) irekita." });
    }
    if (t == "win11_vm" && p == "ssh")
    {
        string psScript = Path.Combine(Path.GetTempPath(), "jatetxea_win11_pro_ssh.ps1");
        File.WriteAllText(psScript,
            "$host.UI.RawUI.WindowTitle = '1T Jatetxea - Windows 11 Pro VM SSH (127.0.0.1:2222)'\r\n" +
            "ssh -o StrictHostKeyChecking=no -p 2222 1t-jatetxea@127.0.0.1\r\n");
        Process.Start(new ProcessStartInfo { FileName = "conhost.exe", Arguments = $"powershell.exe -NoExit -ExecutionPolicy Bypass -File \"{psScript}\"", WorkingDirectory = projectRoot, UseShellExecute = true });
        return Results.Ok(new { Success = true, Message = "Windows 11 Pro VM SSH terminala (1t-jatetxea@127.0.0.1:2222) irekita." });
    }
    if ((t == "ubuntu_dmz" || t == "ubuntu_vm") && p == "ssh")
    {
        string psScript = Path.Combine(Path.GetTempPath(), "jatetxea_fisikoa_ubuntu_ssh.ps1");
        File.WriteAllText(psScript,
            "$host.UI.RawUI.WindowTitle = '1T Jatetxea - Ubuntu DMZ Fisikoa (192.168.20.5)'\r\n" +
            "Write-Host '======================================================' -ForegroundColor Cyan\r\n" +
            "Write-Host '  1T JATETXEA - UBUNTU DMZ FISIKOA (192.168.20.5)' -ForegroundColor Cyan\r\n" +
            "Write-Host '======================================================' -ForegroundColor Cyan\r\n" +
            "ssh -o StrictHostKeyChecking=no taldea1@192.168.20.5\r\n");
        Process.Start(new ProcessStartInfo
        {
            FileName = "conhost.exe",
            Arguments = $"powershell.exe -NoExit -ExecutionPolicy Bypass -File \"{psScript}\"",
            WorkingDirectory = projectRoot,
            UseShellExecute = true
        });
        return Results.Ok(new { Success = true, Message = "Ubuntu DMZ SSH terminala (taldea1@192.168.20.5) irekita." });
    }
    if ((t == "ubuntu_dmz" || t == "ubuntu_vm") && p == "web")
    {
        LaunchInteractiveProcess("cmd.exe", "/c start \"\" \"http://192.168.20.5/\"", projectRoot);
        return Results.Ok(new { Success = true, Message = "DMZ Web Publikoa (http://192.168.20.5/) irekita." });
    }
    if ((t == "ubuntu_dmz" || t == "ubuntu_vm") && p == "api")
    {
        LaunchInteractiveProcess("cmd.exe", "/c start \"\" \"http://192.168.20.5:5050/health\"", projectRoot);
        return Results.Ok(new { Success = true, Message = "DMZ REST API Health (http://192.168.20.5:5050/health) irekita." });
    }
    if ((t == "ubuntu_dmz" || t == "ubuntu_vm") && p == "odoo")
    {
        LaunchInteractiveProcess("cmd.exe", "/c start \"\" \"http://192.168.20.5:8069/\"", projectRoot);
        return Results.Ok(new { Success = true, Message = "DMZ Odoo ERP (http://192.168.20.5:8069/) irekita." });
    }
    if ((t == "sw_desk" || t == "sw_rack") && p == "web")
    {
        LaunchInteractiveProcess("cmd.exe", "/c start \"\" \"http://192.168.1.254\"", projectRoot);
        return Results.Ok(new { Success = true, Message = "Cisco SG200-50 WebGUI (http://192.168.1.254) irekita." });
    }
    if ((t == "sw_desk" || t == "sw_rack") && p == "ssh")
    {
        string psScript = Path.Combine(Path.GetTempPath(), "jatetxea_cisco_sw_ssh.ps1");
        File.WriteAllText(psScript,
            "$host.UI.RawUI.WindowTitle = '1T Jatetxea - Cisco SG200-50 SSH (192.168.1.254)'\r\n" +
            "ssh -o StrictHostKeyChecking=no admin@192.168.1.254\r\n");
        Process.Start(new ProcessStartInfo { FileName = "conhost.exe", Arguments = $"powershell.exe -NoExit -ExecutionPolicy Bypass -File \"{psScript}\"", WorkingDirectory = projectRoot, UseShellExecute = true });
        return Results.Ok(new { Success = true, Message = "Cisco Switch SSH terminala (admin@192.168.1.254) irekita." });
    }
    if (t == "cisco_ap" && p == "web")
    {
        LaunchInteractiveProcess("cmd.exe", "/c start \"\" \"http://192.168.20.2\"", projectRoot);
        return Results.Ok(new { Success = true, Message = "Cisco AP WiFi WebGUI (http://192.168.20.2) irekita." });
    }

    return Results.BadRequest(new { Success = false, Message = $"Konexio ezezaguna: {target}/{protocol}" });
});

app.MapPost("/api/lab/ping", async (HttpContext ctx) =>
{
    using var reader = new StreamReader(ctx.Request.Body);
    var body = await reader.ReadToEndAsync();
    using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
    string host = doc.RootElement.TryGetProperty("host", out var h) ? h.GetString() ?? "127.0.0.1" : "127.0.0.1";

    try
    {
        using var ping = new Ping();
        var reply = await ping.SendPingAsync(host, 1000);
        return Results.Ok(new
        {
            Host = host,
            Status = reply.Status.ToString(),
            RoundtripTime = reply.RoundtripTime,
            Success = reply.Status == IPStatus.Success
        });
    }
    catch (Exception ex)
    {
        return Results.Ok(new { Host = host, Success = false, Error = ex.Message });
    }
});

app.Run();

static void LaunchPowerShellScript(string ps1File, string workingDirectory)
{
    // PowerShell 7 (pwsh.exe) edo Windows PowerShell (powershell.exe) terminal leiho ikusgarrian ireki
    // 1. Aurkitu pwsh edo powershell exekutable errealak
    string[] pwshCandidates = new[]
    {
        @"C:\Program Files\PowerShell\7\pwsh.exe",
        @"C:\Program Files\PowerShell\7-preview\pwsh.exe",
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "pwsh.exe"),
        "pwsh.exe",
        "powershell.exe"
    };
    string pwshExe = pwshCandidates.FirstOrDefault(File.Exists) ?? "powershell.exe";

    // 2. Windows 11n conhost bidez deitzeak kontsola-leiho independente bat sortzen du
    try
    {
        var psiConhost = new ProcessStartInfo
        {
            FileName = "conhost.exe",
            Arguments = $"\"{pwshExe}\" -NoExit -ExecutionPolicy Bypass -File \"{ps1File}\"",
            WorkingDirectory = workingDirectory,
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Normal
        };
        Process.Start(psiConhost);
        return;
    }
    catch { }

    // 3. Fallback: cmd.exe /c start bidez leiho berria ireki
    try
    {
        var psiCmd = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c start \"1T Jatetxea - ASP.NET Core REST API\" \"{pwshExe}\" -NoExit -ExecutionPolicy Bypass -File \"{ps1File}\"",
            WorkingDirectory = workingDirectory,
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Normal
        };
        Process.Start(psiCmd);
        return;
    }
    catch { }

    // 4. Azken fallback: powershell.exe konbentzionala conhost bidez
    try
    {
        var psiConhostLegacy = new ProcessStartInfo
        {
            FileName = "conhost.exe",
            Arguments = $"powershell.exe -NoExit -ExecutionPolicy Bypass -File \"{ps1File}\"",
            WorkingDirectory = workingDirectory,
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Normal
        };
        Process.Start(psiConhostLegacy);
    }
    catch { }
}

// Laguntza-funtzioak
static void LaunchInteractiveProcess(string executableOrFile, string arguments, string workingDirectory)
{
    // 1. Zuzenean UseShellExecute bidez exekutatu (Windows Shell bidez)
    try
    {
        var psi = new ProcessStartInfo
        {
            FileName = executableOrFile,
            Arguments = arguments ?? "",
            WorkingDirectory = string.IsNullOrWhiteSpace(workingDirectory) ? Environment.CurrentDirectory : workingDirectory,
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Normal
        };
        Process.Start(psi);
        return;
    }
    catch { }

    // 2. cmd.exe /c start bidez
    try
    {
        var psiBat = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c start \"\" /d \"{workingDirectory}\" \"{executableOrFile}\" {arguments}".Trim(),
            WorkingDirectory = workingDirectory,
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Normal
        };
        Process.Start(psiBat);
    }
    catch { }
}

static void OpenSystemBrowser(string url)
{
    try
    {
        Type? shellType = Type.GetTypeFromProgID("Shell.Application");
        if (shellType != null)
        {
            dynamic shell = Activator.CreateInstance(shellType)!;
            shell.ShellExecute(url, "", "", "open", 1);
            return;
        }
    }
    catch { }

    try
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c start \"\" \"{url}\"",
            CreateNoWindow = true,
            UseShellExecute = true
        });
    }
    catch
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch { }
    }
}

static async Task<(bool Success, string Output, string? Error)> RunLiveServiceCommandAsync(string args, string workingDir)
{
    var psi = new ProcessStartInfo
    {
        FileName = "plink.exe",
        Arguments = args,
        WorkingDirectory = Directory.Exists(workingDir) ? workingDir : Environment.CurrentDirectory,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    };

    try
    {
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("SSH prozesua ezin izan da abiarazi.");
        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            Console.Error.WriteLine("VM zerbitzuen SSH kontsultaren denbora agortu da.");
            return (false, "", "SSH kontsultaren denbora agortu da.");
        }

        string output = await outputTask;
        string errorOutput = await errorTask;
        if (process.ExitCode != 0)
        {
            Console.Error.WriteLine($"VM zerbitzuen SSH kontsultak huts egin du (exit {process.ExitCode}): {errorOutput}");
            return (false, "", $"SSH kontsultak huts egin du (exit {process.ExitCode}).");
        }
        return (true, output, null);
    }
    catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
    {
        Console.Error.WriteLine($"VM zerbitzuen SSH kontsulta ezin izan da exekutatu: {ex.Message}");
        return (false, "", "SSH kontsulta ezin izan da exekutatu.");
    }
}

static async Task<string> RunCommandAsync(string fileName, string args, string workingDir, int timeoutMs = 60000)
{
    var psi = new ProcessStartInfo
    {
        FileName = fileName,
        Arguments = args,
        WorkingDirectory = Directory.Exists(workingDir) ? workingDir : Environment.CurrentDirectory,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    };

    try
    {
        using var process = new Process { StartInfo = psi };
        process.Start();

        var outTask = process.StandardOutput.ReadToEndAsync();
        var errTask = process.StandardError.ReadToEndAsync();

        var exitTask = process.WaitForExitAsync();
        var completed = await Task.WhenAny(exitTask, Task.Delay(timeoutMs));
        if (completed != exitTask && !process.HasExited)
        {
            try { process.Kill(entireProcessTree: true); } catch { }
            return "[TIMEOUT]: Komandoak denbora-muga gainditu du.";
        }

        string output = await outTask;
        string error = await errTask;

        return string.IsNullOrWhiteSpace(error) ? output : $"{output}\n[ERROREA]: {error}";
    }
    catch (Exception ex)
    {
        return $"[EXZEPZIOA]: {ex.Message}";
    }
}

static async Task<string> RunCommandArgsAsync(string fileName, IEnumerable<string> args, string workingDir, int timeoutMs = 60000)
{
    var psi = new ProcessStartInfo
    {
        FileName = fileName,
        WorkingDirectory = Directory.Exists(workingDir) ? workingDir : Environment.CurrentDirectory,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    };
    foreach (var arg in args)
    {
        psi.ArgumentList.Add(arg);
    }

    try
    {
        using var process = new Process { StartInfo = psi };
        process.Start();

        var outTask = process.StandardOutput.ReadToEndAsync();
        var errTask = process.StandardError.ReadToEndAsync();

        var exitTask = process.WaitForExitAsync();
        var completed = await Task.WhenAny(exitTask, Task.Delay(timeoutMs));
        if (completed != exitTask && !process.HasExited)
        {
            try { process.Kill(entireProcessTree: true); } catch { }
            return "[TIMEOUT]: Komandoak denbora-muga gainditu du.";
        }

        string output = await outTask;
        string error = await errTask;

        return string.IsNullOrWhiteSpace(error) ? output : $"{output}\n[ERROREA]: {error}";
    }
    catch (Exception ex)
    {
        return $"[EXZEPZIOA]: {ex.Message}";
    }
}

static async Task<(bool Online, long LatencyMs)> TestPortWithLatencyAsync(string host, int port, int timeoutMs)
{
    var sw = Stopwatch.StartNew();
    try
    {
        using var client = new TcpClient();
        var connectTask = client.ConnectAsync(host, port);
        var timeoutTask = Task.Delay(timeoutMs);

        var completed = await Task.WhenAny(connectTask, timeoutTask);
        if (completed == connectTask && client.Connected)
        {
            sw.Stop();
            return (true, sw.ElapsedMilliseconds);
        }

        // Loopback bada (127.0.0.1), probatu IPv6 Loopback ([::1]) ere talka/Docker relay kasuetarako
        if (host == "127.0.0.1" || host == "localhost")
        {
            try
            {
                using var client6 = new TcpClient(System.Net.Sockets.AddressFamily.InterNetworkV6);
                var task6 = client6.ConnectAsync(System.Net.IPAddress.IPv6Loopback, port);
                var comp6 = await Task.WhenAny(task6, Task.Delay(timeoutMs));
                if (comp6 == task6 && client6.Connected)
                {
                    sw.Stop();
                    return (true, sw.ElapsedMilliseconds);
                }
            }
            catch { }
        }

        sw.Stop();
        return (false, 0);
    }
    catch
    {
        sw.Stop();
        return (false, 0);
    }
}

static async Task<bool> IsHttpEndpointRespondingAsync(
    HttpClient http,
    string url,
    CancellationToken cancellationToken)
{
    try
    {
        using var response = await http.GetAsync(url, cancellationToken);
        return true;
    }
    catch (HttpRequestException)
    {
        return false;
    }
    catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
        return false;
    }
}

static async Task<bool> IsAndroidPackageRunningAsync(string packageName)
{
    string adbPath = @"D:\Android\Sdk\platform-tools\adb.exe";
    if (!File.Exists(adbPath))
    {
        adbPath = "adb";
    }

    var startInfo = new ProcessStartInfo
    {
        FileName = adbPath,
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        CreateNoWindow = true
    };
    startInfo.ArgumentList.Add("shell");
    startInfo.ArgumentList.Add("pidof");
    startInfo.ArgumentList.Add("-s");
    startInfo.ArgumentList.Add(packageName);

    try
    {
        using var process = Process.Start(startInfo);
        if (process == null)
        {
            return false;
        }

        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            return false;
        }

        return process.ExitCode == 0 && !string.IsNullOrWhiteSpace(await outputTask);
    }
    catch (Win32Exception ex)
    {
        Console.Error.WriteLine($"ADB ezin izan da exekutatu: {ex.Message}");
        return false;
    }
    catch (InvalidOperationException ex)
    {
        Console.Error.WriteLine($"Android aplikazioaren egoera ezin izan da egiaztatu: {ex.Message}");
        return false;
    }
}

static async Task<(string Ssid, string Ip)> DetectCurrentNetworkAsync()
{
    string ssid = "";
    string ip = "";
    try
    {
        var netshOut = await RunCommandAsync("netsh", "wlan show interfaces", ".");
        foreach (var line in netshOut.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("SSID") && !trimmed.StartsWith("SSID de BSSID"))
            {
                var parts = trimmed.Split(new[] { ':' }, 2);
                if (parts.Length > 1) ssid = parts[1].Trim();
            }
        }
    }
    catch { }

    try
    {
        var nics = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                        n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                        !n.Description.Contains("VirtualBox", StringComparison.OrdinalIgnoreCase) &&
                        !n.Description.Contains("Hyper-V", StringComparison.OrdinalIgnoreCase) &&
                        !n.Description.Contains("WSL", StringComparison.OrdinalIgnoreCase) &&
                        !n.Name.Contains("vEthernet", StringComparison.OrdinalIgnoreCase) &&
                        !n.Name.Contains("Virtual", StringComparison.OrdinalIgnoreCase) &&
                        !n.Name.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(n => n.GetIPProperties().GatewayAddresses.Count > 0)
            .ThenByDescending(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 || n.NetworkInterfaceType == NetworkInterfaceType.Ethernet);

        foreach (var nic in nics)
        {
            var ipProps = nic.GetIPProperties();
            var unicast = ipProps.UnicastAddresses
                .FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork &&
                                     !u.Address.ToString().StartsWith("169.254") &&
                                     !u.Address.ToString().StartsWith("127."));
            if (unicast != null)
            {
                ip = unicast.Address.ToString();
                break;
            }
        }
    }
    catch { }

    return (ssid, ip);
}

record AuditLogItem(string Time, string User, string Action, string Details);

record VmResourceUpdateRequest(int? CpuCap, int? MemoryMb, int? Cpus);

static class HostMemoryHelper
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    public static object GetHostResources()
    {
        var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (!GlobalMemoryStatusEx(ref mem))
        {
            return new
            {
                TotalRamGb = 0.0,
                UsedRamGb = 0.0,
                FreeRamGb = 0.0,
                RamPercent = 0,
                TotalCommitGb = 0.0,
                UsedCommitGb = 0.0,
                FreeCommitGb = 0.0,
                CommitPercent = 0,
                LogicalCores = Environment.ProcessorCount
            };
        }

        const double gb = 1024.0 * 1024.0 * 1024.0;
        double totalRam = mem.ullTotalPhys / gb;
        double freeRam = mem.ullAvailPhys / gb;
        double usedRam = Math.Max(0, totalRam - freeRam);
        int ramPct = totalRam > 0 ? (int)Math.Round((usedRam / totalRam) * 100.0) : 0;

        double totalCommit = mem.ullTotalPageFile / gb;
        double freeCommit = mem.ullAvailPageFile / gb;
        double usedCommit = Math.Max(0, totalCommit - freeCommit);
        int commitPct = totalCommit > 0 ? (int)Math.Round((usedCommit / totalCommit) * 100.0) : 0;

        return new
        {
            TotalRamGb = Math.Round(totalRam, 2),
            UsedRamGb = Math.Round(usedRam, 2),
            FreeRamGb = Math.Round(freeRam, 2),
            RamPercent = ramPct,
            TotalCommitGb = Math.Round(totalCommit, 2),
            UsedCommitGb = Math.Round(usedCommit, 2),
            FreeCommitGb = Math.Round(freeCommit, 2),
            CommitPercent = commitPct,
            LogicalCores = Environment.ProcessorCount
        };
    }
}

record DiscoveredLabDevice(
    string Id,
    string Ip,
    string Mac,
    string Hostname,
    string Vendor,
    string Vlan,
    string Zone,
    string Method,
    long LatencyMs,
    bool IsCiscoAp,
    bool LikelyWifi
);

static class LabAutoDiscovery
{
    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern int SendARP(int destIp, int srcIp, byte[] macAddr, ref uint physicalAddrLen);

    private static readonly object _lock = new();
    private static DateTime _lastScanUtc = DateTime.MinValue;
    private static List<DiscoveredLabDevice> _cached = new();
    private static int _scanning = 0;

    private static readonly HashSet<string> KnownStaticIps = new(StringComparer.OrdinalIgnoreCase)
    {
        "192.168.10.1", "192.168.10.5", "192.168.10.33",
        "192.168.20.1", "192.168.20.5",
        "192.168.115.159", "192.168.115.254"
    };

    private static readonly string[] CiscoOuis =
    {
        "00-00-0C", "00-23-69", "00-40-96", "BC-F1-F2", "EC-1D-8B",
        "00-1B-D4", "00-1E-13", "00-22-55", "00-26-0B", "00-62-EC",
        "58-97-BD", "70-10-5C", "84-78-AC", "A0-EC-F9", "C4-71-FE", "F0-25-72"
    };

    private static string LookupVendor(string mac)
    {
        if (string.IsNullOrWhiteSpace(mac) || mac.Length < 8) return "Sareko gailua";
        string oui = mac.Replace(':', '-').Substring(0, 8).ToUpperInvariant();
        if (CiscoOuis.Contains(oui)) return "Cisco Systems";
        if (oui is "D4-5D-64" or "BC-EE-7B" or "04-92-26" or "1C-87-2C") return "ASUSTek COMPUTER INC.";
        if (oui is "34-99-71" or "00-E0-4C" or "52-54-00") return "Realtek";
        if (oui is "40-ED-00" or "50-C7-BF" or "B0-BE-76" or "C0-06-C3") return "TP-Link";
        if (oui is "08-00-27" or "0A-00-27") return "Oracle VirtualBox";
        if (oui is "D0-57-7E" or "D2-57-7E" or "3C-97-0E" or "A4-BB-6D") return "Intel";
        if (oui is "00-15-5D") return "Microsoft Hyper-V";
        return "Ethernet / WiFi gailua";
    }

    private static bool IsRandomizedMac(string mac)
    {
        if (string.IsNullOrWhiteSpace(mac) || mac.Length < 2) return false;
        char c = char.ToUpperInvariant(mac[1]);
        return c is '2' or '6' or 'A' or 'E';
    }

    private static bool LooksLikeWifiClient(string mac, string hostname, string manufacturer)
    {
        if (IsRandomizedMac(mac)) return true;
        string h = (hostname ?? "").ToLowerInvariant();
        if (h.Contains("redmi") || h.Contains("pad") || h.Contains("iphone") || h.Contains("ipad") ||
            h.Contains("android") || h.Contains("galaxy") || h.Contains("pixel") || h.Contains("xiaomi") ||
            h.Contains("a37") || h.Contains("phone") || h.Contains("mobile"))
            return true;
        string m = (manufacturer ?? "").ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(m) && !h.StartsWith("desktop-") && !h.StartsWith("laptop-") && !h.StartsWith("pc-"))
            return true;
        return false;
    }

    private static bool LooksLikeCiscoAp(string mac, string manufacturer, string ip)
    {
        string m = (manufacturer ?? "").ToLowerInvariant();
        if (m.Contains("cisco") || m.Contains("linksys")) return true;
        if (ip == "192.168.20.2") return true;
        if (string.IsNullOrWhiteSpace(mac) || mac.Length < 8) return false;
        string oui = mac.Replace(':', '-').Substring(0, 8).ToUpperInvariant();
        return CiscoOuis.Contains(oui) || oui == "00-23-69";
    }

    private static async Task<List<DiscoveredLabDevice>?> QueryOpnsenseArpAsync(HashSet<string> localIps)
    {
        string? opnUser = Environment.GetEnvironmentVariable("JATETXEA_OPNSENSE_USER");
        string? opnPassword = Environment.GetEnvironmentVariable("JATETXEA_OPNSENSE_PASSWORD");
        if (string.IsNullOrWhiteSpace(opnUser) || string.IsNullOrWhiteSpace(opnPassword))
        {
            return null;
        }
        try
        {
            var cookies = new System.Net.CookieContainer();
            using var handler = new HttpClientHandler
            {
                UseProxy = false,
                CookieContainer = cookies,
                ServerCertificateCustomValidationCallback = (_, _, _, _) => true
            };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(3) };

            string loginHtml = await client.GetStringAsync("https://192.168.10.1/");
            var csrfMatch = System.Text.RegularExpressions.Regex.Match(
                loginHtml, @"name=""([a-zA-Z0-9_]+)""\s+value=""([a-zA-Z0-9_\-\+=]+)""");

            var formFields = new List<KeyValuePair<string, string>>
            {
                new("usernamefld", opnUser),
                new("passwordfld", opnPassword),
                new("login", "1")
            };
            if (csrfMatch.Success)
            {
                formFields.Add(new(csrfMatch.Groups[1].Value, csrfMatch.Groups[2].Value));
            }

            using var loginResp = await client.PostAsync("https://192.168.10.1/", new FormUrlEncodedContent(formFields));
            string arpJson = await client.GetStringAsync("https://192.168.10.1/api/diagnostics/interface/getArp");

            using var doc = JsonDocument.Parse(arpJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;

            var results = new List<DiscoveredLabDevice>();
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                string ip = el.TryGetProperty("ip", out var ipEl) ? ipEl.GetString() ?? "" : "";
                string mac = el.TryGetProperty("mac", out var macEl) ? macEl.GetString() ?? "" : "";
                string intf = el.TryGetProperty("intf", out var ifEl) ? ifEl.GetString() ?? "" : "";
                string intfDesc = el.TryGetProperty("intf_description", out var idEl) ? idEl.GetString() ?? "" : "";
                string manufacturer = el.TryGetProperty("manufacturer", out var mEl) ? mEl.GetString() ?? "" : "";
                string hostname = el.TryGetProperty("hostname", out var hEl) ? hEl.GetString() ?? "" : "";
                bool expired = el.TryGetProperty("expired", out var exEl) && exEl.GetBoolean();
                bool permanent = el.TryGetProperty("permanent", out var pEl) && pEl.GetBoolean();

                if (string.IsNullOrWhiteSpace(ip) || expired || permanent) continue;
                if (intf == "re2" || intfDesc.Equals("WAN", StringComparison.OrdinalIgnoreCase)) continue;
                if (KnownStaticIps.Contains(ip) || localIps.Contains(ip)) continue;

                string vlan = (intf == "re0" || ip.StartsWith("192.168.10.")) ? "VLAN 10" : "VLAN 20";
                bool isCiscoAp = LooksLikeCiscoAp(mac, manufacturer, ip);
                bool likelyWifi = !isCiscoAp && LooksLikeWifiClient(mac, hostname, manufacturer);
                string cleanVendor = !string.IsNullOrWhiteSpace(manufacturer)
                    ? manufacturer
                    : (likelyWifi ? "WiFi Gailua (MAC Pribatua)" : LookupVendor(mac.Replace(':', '-')));
                string displayName = !string.IsNullOrWhiteSpace(hostname)
                    ? hostname
                    : (isCiscoAp ? "Cisco AP WiFi Emailea" : $"{cleanVendor.Split(' ')[0]} ({ip})");

                results.Add(new DiscoveredLabDevice(
                    Id: "dyn_" + ip.Replace('.', '_'),
                    Ip: ip,
                    Mac: mac.ToUpperInvariant(),
                    Hostname: displayName,
                    Vendor: cleanVendor,
                    Vlan: vlan,
                    Zone: "MAHAIA",
                    Method: "OPNsense ARP",
                    LatencyMs: -1,
                    IsCiscoAp: isCiscoAp,
                    LikelyWifi: likelyWifi
                ));
            }

            return results
                .OrderBy(d => d.IsCiscoAp ? 0 : 1)
                .ThenBy(d => d.LikelyWifi ? 1 : 0)
                .ThenBy(d => d.Vlan)
                .ThenBy(d => int.TryParse(d.Ip.Split('.').Last(), out int n) ? n : 999)
                .ToList();
        }
        catch
        {
            return null;
        }
    }

    public static async Task<List<DiscoveredLabDevice>> GetDiscoveredDevicesAsync(HashSet<string> localIps, bool force = false)
    {
        // Lehenik OPNsense ARP API azkarra (~150ms): LAN eta DMZ VLAN guztietako gailuak (ASUS, Cisco AP, mugikorrak) zuzenean!
        bool useCache;
        lock (_lock)
        {
            useCache = !force && _lastScanUtc != DateTime.MinValue && (DateTime.UtcNow - _lastScanUtc).TotalSeconds < 4;
            if (useCache)
            {
                return _cached.Where(d => !localIps.Contains(d.Ip) && !KnownStaticIps.Contains(d.Ip)).ToList();
            }
        }

        var opnList = await QueryOpnsenseArpAsync(localIps);
        if (opnList != null)
        {
            lock (_lock)
            {
                _cached = opnList;
                _lastScanUtc = DateTime.UtcNow;
            }
            return opnList;
        }

        // Fallback: OPNsense ez badago eskuragarri, erabili aurreko SendARP atzeko planoko eskaneoa
        List<DiscoveredLabDevice> snapshot;
        lock (_lock)
        {
            snapshot = _cached.Where(d => !localIps.Contains(d.Ip) && !KnownStaticIps.Contains(d.Ip)).ToList();
        }
        if (Interlocked.CompareExchange(ref _scanning, 1, 0) == 0)
        {
            var copyLocal = new HashSet<string>(localIps, StringComparer.OrdinalIgnoreCase);
            _ = Task.Run(async () =>
            {
                try { await RunFullScanInternalAsync(copyLocal); }
                finally { Interlocked.Exchange(ref _scanning, 0); }
            });
        }
        return snapshot;
    }

    private static async Task RunFullScanInternalAsync(HashSet<string> localIps)
    {
        var found = new ConcurrentDictionary<string, DiscoveredLabDevice>(StringComparer.OrdinalIgnoreCase);

        // 1. Layer-2 SendARP sweep on VLAN 10 (192.168.10.2..130) — catches Windows PCs even with ICMP blocked!
        var lanTask = Task.Run(() =>
        {
            Parallel.For(2, 131, new ParallelOptions { MaxDegreeOfParallelism = 128 }, i =>
            {
                string ip = $"192.168.10.{i}";
                if (KnownStaticIps.Contains(ip) || localIps.Contains(ip)) return;
                try
                {
                    byte[] mac = new byte[6];
                    uint len = 6;
                    int dest = BitConverter.ToInt32(System.Net.IPAddress.Parse(ip).GetAddressBytes(), 0);
                    if (SendARP(dest, 0, mac, ref len) == 0 && len == 6)
                    {
                        string macStr = BitConverter.ToString(mac, 0, 6);
                        if (macStr == "FF-FF-FF-FF-FF-FF" || macStr == "00-00-00-00-00-00") return;
                        string vendor = LookupVendor(macStr);
                        bool isCisco = vendor == "Cisco Systems";
                        string host = "";
                        try
                        {
                            var dnsTask = System.Net.Dns.GetHostEntryAsync(ip);
                            if (dnsTask.Wait(250)) host = dnsTask.Result.HostName;
                        }
                        catch { }
                        long lat = -1;
                        try
                        {
                            using var p = new Ping();
                            var r = p.Send(ip, 150);
                            if (r.Status == IPStatus.Success) lat = r.RoundtripTime;
                        }
                        catch { }

                        found[ip] = new DiscoveredLabDevice(
                            Id: "dyn_" + ip.Replace('.', '_'),
                            Ip: ip,
                            Mac: macStr,
                            Hostname: string.IsNullOrWhiteSpace(host) ? (isCisco ? "Cisco AP WiFi" : $"PC / Gailua ({ip})") : host,
                            Vendor: vendor,
                            Vlan: "VLAN 10",
                            Zone: "MAHAIA",
                            Method: "ARP L2",
                            LatencyMs: lat,
                            IsCiscoAp: isCisco,
                            LikelyWifi: lat >= 15
                        );
                    }
                }
                catch { }
            });
        });

        // 2. Parallel ICMP sweep on VLAN 20 DMZ (192.168.20.2..60 + 100..130) — catches DMZ PCs & Cisco AP WiFi clients!
        var dmzTask = Task.Run(async () =>
        {
            var dmzRange = Enumerable.Range(2, 59).Concat(Enumerable.Range(100, 31));
            var dmzProbes = dmzRange.Select(async i =>
            {
                string ip = $"192.168.20.{i}";
                if (KnownStaticIps.Contains(ip) || localIps.Contains(ip)) return;
                try
                {
                    using var ping = new Ping();
                    var reply = await ping.SendPingAsync(ip, 220);
                    if (reply.Status == IPStatus.Success)
                    {
                        bool likelyWifi = reply.RoundtripTime >= 15;
                        found[ip] = new DiscoveredLabDevice(
                            Id: "dyn_" + ip.Replace('.', '_'),
                            Ip: ip,
                            Mac: "Routed (DMZ VLAN 20)",
                            Hostname: likelyWifi ? $"WiFi / DMZ Bezeroa ({ip})" : $"DMZ Ekipoa ({ip})",
                            Vendor: likelyWifi ? "WiFi / DMZ Bezeroa" : "DMZ Ethernet",
                            Vlan: "VLAN 20",
                            Zone: "MAHAIA",
                            Method: "ICMP DMZ",
                            LatencyMs: reply.RoundtripTime,
                            IsCiscoAp: false,
                            LikelyWifi: likelyWifi
                        );
                    }
                }
                catch { }
            });
            await Task.WhenAll(dmzProbes);
        });

        await Task.WhenAll(lanTask, dmzTask);

        var ordered = found.Values
            .OrderBy(d => d.Vlan)
            .ThenBy(d => int.TryParse(d.Ip.Split('.').Last(), out int n) ? n : 999)
            .ToList();

        lock (_lock)
        {
            _cached = ordered;
            _lastScanUtc = DateTime.UtcNow;
        }
    }
}

record ServiceDefinition(
    string Id,
    string Izena,
    string Mota,
    string Host,
    int Port,
    string Makina,
    string Gunea,
    string Vlan,
    string? DockerService,
    string Fluxua,
    string Segurtasuna,
    string Protokoloa,
    string HealthCheck,
    string? AppUrl = null,
    string? AppLauncherId = null
);
