using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using MySqlConnector;
using NHibernate;
using NHibernate.Exceptions;
using Jatetxea.Api.Data;
using Jatetxea.Api.Helpers;
using Jatetxea.Api.Repositories;
using Jatetxea.Api.Responses;
using Jatetxea.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Entzun sare-interfaze guztietan (0.0.0.0), mugikorrak Wi-Fi bidez konektatu ahal izateko
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://0.0.0.0:5050");

// Zerbitzuak gehitu kontainerrean + [Required]/[Range] balidazio akatsak ApiError formatuan itzuli
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var erroreak = context.ModelState
                .Where(e => e.Value != null && e.Value.Errors.Count > 0)
                .SelectMany(e => e.Value!.Errors.Select(x => $"{e.Key}: {x.ErrorMessage}"));

            return new BadRequestObjectResult(ApiError.Create(
                400,
                "VALIDATION_ERROR",
                "Datuak ez dira egokiak",
                string.Join(" | ", erroreak)));
        };
    });
builder.Services.AddOpenApi();

// JWT Bearer autentifikazioa + Rol bidezko baimenak (RBAC)
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = JwtHelper.LortuBalidazioParametroak(builder.Configuration);
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = 401;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(ApiError.Create(
                    401,
                    "UNAUTHORIZED",
                    "Autentifikazioa beharrezkoa da (Authorization: Bearer <token>).",
                    "Hasi saioa POST /api/v1/langileak/login endpoint-ean JWT tokena eskuratzeko."));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = 403;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(ApiError.Create(
                    403,
                    "FORBIDDEN",
                    "Ez duzu beharrezko rolik baliabide hau kontsultatzeko.",
                    "Admin, AdminIT edo Kudeatzailea rola behar da."));
            }
        };
    });
builder.Services.AddAuthorization();

// NHibernate + FluentNHibernate ISessionFactory Singleton gisa erregistratu (behin bakarrik eraikitzen da)
builder.Services.AddSingleton<ISessionFactory>(_ => NHibernateHelper.SortuSessionFactory(builder.Configuration));

// Repository geruza DI kontainerrean erregistratu (Controller -> Repository -> NHibernate)
builder.Services.AddScoped(typeof(OinarrizkoRepository<>));
builder.Services.AddScoped<BezeroaRepository>();
builder.Services.AddScoped<IritziaRepository>();
builder.Services.AddScoped<FakturaRepository>();
builder.Services.AddScoped<LangileaRepository>();

// Datu-basearen konexioa denbora errealean (atzeko planoan) monitorizatzen duen zerbitzua
builder.Services.AddHostedService<DatuBaseaMonitorZerbitzua>();
builder.Services.AddSingleton<SseEventHub>();

// CORS: CORS_ALLOWED_ORIGINS ezarrita badago horiek bakarrik baimendu; bestela edozein jatorri (lokaleko laborategirako)
var corsOrigins = (Environment.GetEnvironmentVariable("CORS_ALLOWED_ORIGINS") ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        if (corsOrigins.Length > 0)
            policy.WithOrigins(corsOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        else
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
    });
});

var app = builder.Build();

// Espero ez den edozein errore global ApiError JSON formatuan itzuli (500 SERVER_ERROR)
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var salbuespena = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        if (salbuespena != null)
            Console.WriteLine($"[API 500] {salbuespena}");

        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(ApiError.Create(
            500,
            "SERVER_ERROR",
            "Espero ez zen akats bat gertatu da zerbitzarian.",
            app.Environment.IsDevelopment() ? salbuespena?.Message : null));
    });
});

// Gorputzik gabeko errore HTTP kodeak (404 ruta ezezaguna, 405 metodo okerra...) ApiError JSON formatuan itzuli
app.UseStatusCodePages(async ctx =>
{
    var reqPath = ctx.HttpContext.Request.Path.Value ?? "";
    if (reqPath.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase) ||
        reqPath.StartsWith("/media", StringComparison.OrdinalIgnoreCase))
    {
        return;
    }

    var res = ctx.HttpContext.Response;
    if (res.HasStarted) return;
    res.ContentType = "application/json";

    var (type, message) = res.StatusCode switch
    {
        401 => ("UNAUTHORIZED", "Ez da autentikatu"),
        403 => ("FORBIDDEN", "Baimenik gabe"),
        404 => ("NOT_FOUND", "Ruta ez da aurkitu"),
        405 => ("METHOD_NOT_ALLOWED", "Metodoa ez da onartzen"),
        _ => ("ERROR", "Errorea eskaeran")
    };

    await res.WriteAsJsonAsync(ApiError.Create(res.StatusCode, type, message));
});

// HTTP eskaeren hoditeria konfiguratu — OpenAPI + Swagger UI ingurune guztietan (Docker barne)
app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "1T Jatetxea REST API v1 (NHibernate)");
    options.RoutePrefix = "swagger";
    options.DocumentTitle = "1T Jatetxea — REST API Dokumentazio Interaktiboa";
});

app.UseCors("AllowAll");

// Produktu-irudi publikoak bakarrik; langileen edo bezeroen argazkiak ez.
var configuredMediaPath = builder.Configuration["MediaPublicPath"];
var mediaPublicPath = string.IsNullOrWhiteSpace(configuredMediaPath)
    ? Path.Combine(builder.Environment.ContentRootPath, "media", "public")
    : (Path.IsPathRooted(configuredMediaPath)
        ? configuredMediaPath
        : Path.Combine(builder.Environment.ContentRootPath, configuredMediaPath));
mediaPublicPath = Path.GetFullPath(mediaPublicPath);
Directory.CreateDirectory(mediaPublicPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(mediaPublicPath),
    RequestPath = "/media/public",
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    }
});

// Konektatutako bezeroak eta aplikazioak denbora errealean erregistratzeko middleware-a
app.Use(async (context, next) =>
{
    string path = context.Request.Path.Value ?? "";
    var sw = System.Diagnostics.Stopwatch.StartNew();

    await next();

    sw.Stop();

    // Monitorearen polling bera ez erregistratu aplikazio arrunt gisa
    if (!path.Equals("/api/v1/aplikazioak-linean", StringComparison.OrdinalIgnoreCase) &&
        !path.StartsWith("/api/v1/api-logak", StringComparison.OrdinalIgnoreCase) &&
        !path.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase))
    {
        string appId = AplikazioMonitoreZerbitzua.IdentifikatuAplikazioa(context);
        string ip = context.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

        string? erabiltzailea = null;
        if (context.User?.Identity?.IsAuthenticated == true)
        {
            erabiltzailea = context.User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
                ?? context.User.FindFirst("izena")?.Value
                ?? context.User.FindFirst("name")?.Value
                ?? context.User.FindFirst("unique_name")?.Value
                ?? context.User.FindFirst("erabiltzailea")?.Value
                ?? context.User.FindFirst("sub")?.Value
                ?? context.User.Identity?.Name;
        }
        if (string.IsNullOrWhiteSpace(erabiltzailea) &&
            context.Request.Headers.TryGetValue("Authorization", out var authVal))
        {
            var authStr = authVal.ToString();
            if (authStr.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var jwtToken = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler()
                        .ReadJwtToken(authStr["Bearer ".Length..].Trim());
                    erabiltzailea = jwtToken.Claims.FirstOrDefault(c =>
                        c.Type == "izena" ||
                        c.Type == "name" ||
                        c.Type == "unique_name" ||
                        c.Type == "erabiltzailea" ||
                        c.Type == System.Security.Claims.ClaimTypes.Name ||
                        c.Type == "sub")?.Value;
                }
                catch { }
            }
        }
        if (string.IsNullOrWhiteSpace(erabiltzailea))
        {
            var headers = context.Request.Headers;
            if (headers.TryGetValue("X-Langilea", out var lVal) && !string.IsNullOrWhiteSpace(lVal))
                erabiltzailea = lVal.ToString();
            else if (headers.TryGetValue("X-Erabiltzailea", out var eVal) && !string.IsNullOrWhiteSpace(eVal))
                erabiltzailea = eVal.ToString();
            else if (headers.TryGetValue("X-User-Name", out var unVal) && !string.IsNullOrWhiteSpace(unVal))
                erabiltzailea = unVal.ToString();
            else if (headers.TryGetValue("X-User", out var uVal) && !string.IsNullOrWhiteSpace(uVal))
                erabiltzailea = uVal.ToString();
            else if (headers.TryGetValue("X-Admin-User", out var auVal) && !string.IsNullOrWhiteSpace(auVal))
                erabiltzailea = auVal.ToString();
        }

        string? clientHost = context.Request.Headers["X-Client-Host"].FirstOrDefault();
        string? clientUser = context.Request.Headers["X-Client-User"].FirstOrDefault();

        AplikazioMonitoreZerbitzua.ErregistratuEskaera(
            appId,
            ip,
            $"{context.Request.Method} {path}",
            erabiltzailea,
            context.Response.StatusCode,
            sw.ElapsedMilliseconds,
            clientHost,
            clientUser);
    }
});

// Datu-baseko konexio-salbuespenen kudeaketa globala (503 Service Unavailable JSON garbian)
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex) when (ex is MySqlException || ex is GenericADOException || ex.InnerException is MySqlException)
    {
        MySqlException? mysqlEx = null;
        for (Exception? unekoa = ex; unekoa != null; unekoa = unekoa.InnerException)
        {
            if (unekoa is MySqlException found)
            {
                mysqlEx = found;
                break;
            }
        }

        bool konexioErrorea = mysqlEx != null && (
            mysqlEx.IsTransient ||
            mysqlEx.Number is 0 or 1042 or 1043 or 1045 or 2002 or 2003 or 2006 or 2013);

        if (!konexioErrorea)
            throw;

        context.Response.StatusCode = 503;
        context.Response.ContentType = "application/json";
        var errorea = new
        {
            status = "error",
            code = 503,
            message = "Datu-basea ez dago erabilgarri une honetan.",
            xehetasuna = app.Environment.IsDevelopment() ? (mysqlEx?.Message ?? ex.Message) : null,
            soluzioa = "Egiaztatu Docker edukiontzia ('jatetxea_mysql') 3308 portuan martxan dagoela ('docker compose up -d')."
        };
        await context.Response.WriteAsJsonAsync(errorea);
    }
});

app.UseAuthentication();
app.UseAuthorization();

// Erro bidean APIaren deskribapen, datu-basearen egoera eta endpoint zerrenda osoa eskaini
app.MapGet("/", () =>
{
    bool dbKonektatuta = DatuBaseaMonitorZerbitzua.IsKonektatuta;
    string dbOharra = DatuBaseaMonitorZerbitzua.ZerbitzariaOharra;

    string[] endpoints =
    {
        // 1. Mahaiak (/api/v1/mahaiak)
        "GET    /api/v1/mahaiak (?barneEzabatuak=false) - Mahai guztien egoera",
        "GET    /api/v1/mahaiak/{id} - Mahai bakarra ID bidez",
        "POST   /api/v1/mahaiak - Mahai berria sortu",
        "PUT    /api/v1/mahaiak/{id}/egoera - Mahaiaren egoera eguneratu (Libre, Okupatuta, Erreserbatuta, Garbitzen)",
        "DELETE /api/v1/mahaiak/{id} (?hard=false) - Mahaia ezabatu (Soft/Hard)",
        "PUT    /api/v1/mahaiak/{id}/restore - Desgaitutako mahaia berreskuratu",

        // 2. Hornitzaileak eta Lehengaiak (/api/v1/hornitzaileak, /api/v1/lehengaiak)
        "GET    /api/v1/hornitzaileak - Hornitzaileen zerrenda (produktu mota eta BEZarekin)",
        "GET    /api/v1/hornitzaileak/{id}/lehengaiak - Hornitzaile baten lehengaiak",
        "POST   /api/v1/hornitzaileak - Hornitzaile berria sortu",
        "GET    /api/v1/lehengaiak (?barneEzabatuak=false) - Lehengai guztien zerrenda eta uneko stocka",
        "GET    /api/v1/lehengaiak/{id} - Lehengai bakarra ID bidez",
        "GET    /api/v1/lehengaiak/alertak - Erosketa-zerrenda: gutxieneko stocketik behera dauden lehengaiak",
        "POST   /api/v1/lehengaiak - Lehengai berria sortu",
        "POST   /api/v1/lehengaiak/sarrera - Hornitzailearen albarana + stock igoera + erosketa-faktura automatikoa",
        "DELETE /api/v1/lehengaiak/{id} (?hard=false) - Lehengaia ezabatu (Soft/Hard)",
        "PUT    /api/v1/lehengaiak/{id}/restore - Desgaitutako lehengaia berreskuratu",

        // 3. Platerak (/api/v1/platerak)
        "GET    /api/v1/platerak (?kategoria=...&barneEzabatuak=false) - Platerak zerrendatu",
        "GET    /api/v1/platerak/{id} - Plater bakarra ID bidez",
        "GET    /api/v1/platerak/erabilgarritasuna - Plater bakoitzetik zenbat anoa prestatu daitezkeen kalkulatuta",
        "GET    /api/v1/platerak/{id}/eskandalloa - Plater baten errezeta eta osagaien proportzioak",
        "POST   /api/v1/platerak - Plater berria errezeta eta osagaiekin sortu",
        "POST   /api/v1/platerak/{id}/irudia - Plater edo edari baten irudi publikoa igo (media/public/platerak)",
        "DELETE /api/v1/platerak/{id}/irudia - Plater edo edari baten irudi pertsonalizatua kendu",
        "DELETE /api/v1/platerak/{id} (?hard=false) - Platera ezabatu (Soft/Hard)",
        "PUT    /api/v1/platerak/{id}/restore - Desgaitutako platera berreskuratu",

        // 4. Erreserbak (/api/v1/erreserbak)
        "GET    /api/v1/erreserbak (?data=YYYY-MM-DD&txanda=...&barneEzabatuak=false) - Erreserba zerrenda",
        "GET    /api/v1/erreserbak/{id} - Erreserba bakarra ID bidez",
        "POST   /api/v1/erreserbak (?itxaron=ms) - Erreserba transakzional pesimista FOR UPDATE bidez (1062 -> 409 Conflict)",
        "DELETE /api/v1/erreserbak/{id} (?hard=false) - Erreserba ezeztatu edo ezabatu",
        "PUT    /api/v1/erreserbak/{id}/restore - Ezeztatutako erreserba berreskuratu",

        // 5. Eskaerak / Komandak (/api/v1/eskaerak)
        "GET    /api/v1/eskaerak (?mahaiaId=...&egoera=...&barneEzabatuak=false) - Eskaerak zerrendatu",
        "GET    /api/v1/eskaerak/{id} - Eskaera osoa lerroekin eta plateren xehetasunekin",
        "POST   /api/v1/eskaerak - Komanda berria ireki mahaian",
        "POST   /api/v1/eskaerak/{id}/lerroak - Platera gehitu komandara eta lehengaiak blokeatu/deskontatu FOR UPDATE transakzioan",
        "PUT    /api/v1/eskaerak/{id}/egoera - Eskaeraren egoera eguneratu (Irekia, Sukaldean, Prestatua, Zerbitzatua, Kobratua)",
        "PUT    /api/v1/eskaerak/lerroak/{lerroId}/egoera - KDS sukaldeko pantailarako lerroaren egoera eguneratu",
        "DELETE /api/v1/eskaerak/{id} - Eskaera ezabatu",

        // 6. Bezeroak (/api/v1/bezeroak)
        "GET    /api/v1/bezeroak (?barneEzabatuak=false) - Bezero guztien zerrenda",
        "GET    /api/v1/bezeroak/{id} - Bezero bakarra ID bidez",
        "POST   /api/v1/bezeroak - Bezero berria sortu",
        "PUT    /api/v1/bezeroak/{id} - Bezeroaren datuak eguneratu",
        "DELETE /api/v1/bezeroak/{id} (?hard=false) - Bezeroa ezabatu",

        // 7. Langileak (/api/v1/langileak)
        "GET    /api/v1/langileak (?barneEzabatuak=false) - Langileen zerrenda",
        "GET    /api/v1/langileak/{id} - Langile bakarra ID bidez",
        "POST   /api/v1/langileak - Langile berria sortu",
        "PUT    /api/v1/langileak/{id}/txata - Langilearen barne-txat baimena eguneratu",
        "PUT    /api/v1/langileak/{id}/aktibo - Langilearen aktibo egoera eguneratu",
        "POST   /api/v1/langileak/login - Langilearen saio-hasiera (PIN / erabiltzailea)",

        // 8. Iritziak (/api/v1/iritziak)
        "GET    /api/v1/iritziak (?barneEzabatuak=false) - Iritzi guztien zerrenda",
        "GET    /api/v1/iritziak/estatistikak - Iritzien estatistika orokorrak eta batez besteko balorazioa",
        "POST   /api/v1/iritziak - Bezeroaren iritzi berria (0-5 izar)",
        "DELETE /api/v1/iritziak/{id} (?hard=false) - Iritzia ezabatu",

        // 9. Fakturak eta Finantzak (/api/v1/fakturak)
        "GET    /api/v1/fakturak (?mota=Salmenta|Erosketa&egoera=...) - Salmenta eta gastu fakturen zerrenda",
        "GET    /api/v1/fakturak/laburpena - Finantza laburpena: diru-sarrerak, gastuak, mozkin garbia eta BEZa",
        "GET    /api/v1/fakturak/{id} - Faktura bakarra ID bidez",
        "POST   /api/v1/fakturak - Faktura berria erregistratu (salmenta edo hornitzaile gastua)",
        "PUT    /api/v1/fakturak/{id}/egoera - Fakturaren egoera aldatu (Ordaindua, Zain, Ezeztatua)",
        "DELETE /api/v1/fakturak/{id} - Faktura ezabatu",

        // 10. Analitika, Paginazioa, Batch Transakzioak eta JWT Segurtasuna
        "GET    /swagger - OpenAPI / Swagger UI dokumentazio interaktiboa",
        "GET    /api/v1/langileak/nire-profila [JWT] - Autentifikatutako langilearen profila",
        "GET    /api/v1/txostenak/laburpena (?hasiera=...&amaiera=...&top=5) - Analitika agregatua (Top platerak, ordainketak, langileak, biltegia)",
        "GET    /api/v1/txostenak/platerak-bilatu (?search=...&kategoria=...&minPrezioa=...&maxPrezioa=...&sortBy=...&page=1&pageSize=10) - Bilaketa eta paginazio dinamikoa",
        "GET    /api/v1/txostenak/auditoria-segurua [JWT: Admin/AdminIT/Kudeatzailea] - Rol bidez babestutako auditoria",
        "POST   /api/v1/eskaerak/komanda-osoa - Batch transakzio atomikoa (komanda + hainbat plater + stock deskontu metatua)",
        "POST   /api/v1/fakturak/kobratu - Eskaera kobratu eta salmenta-faktura/tiketa sortu",
        "POST   /api/v1/fakturak/kobratu-zatikatu - Ordainketa zatitua hainbat metodotan + faktura automatikoa transakzio bakarrean"
    };

    return Results.Ok(new
    {
        mezua = "Jatetxea Kudeaketa Sistema - REST API martxan dago!",
        datuBaseaKonektatuta = dbKonektatuta,
        datuBaseaEgoera = dbKonektatuta ? "KONEKTATUTA (Linean)" : "DESKONEKTATUTA / ITZALITA",
        datuBaseaAbisua = dbKonektatuta
            ? "MySQL konexioa aktibo eta egonkorra dago. Eragiketa guztiak eskuragarri daude."
            : "ADI! Datu-basea deskonektatuta dago. APIa martxan dago baina datu-baseko kontsultak ezin dira burutu.",
        datuBasea = dbKonektatuta
            ? $"MySQL 8.4 InnoDB ({dbOharra}) - KONEKTATUTA"
            : $"MySQL 8.4 InnoDB ({dbOharra}) - DESKONEKTATUTA / ITZALITA",
        datuBaseaXehetasunak = DatuBaseaMonitorZerbitzua.AzkenEgoeraMezua,
        azkenEgiaztapena = DatuBaseaMonitorZerbitzua.AzkenEgiaztapena != DateTime.MinValue
            ? DatuBaseaMonitorZerbitzua.AzkenEgiaztapena.ToString("yyyy-MM-dd HH:mm:ss")
            : "Hasieratzen...",
        soluzioa = dbKonektatuta
            ? null
            : "Datu-basea pizteko Rust IT Kontrol Zentrala (http://localhost:5001) erabili edo kontsolan 'docker compose up -d jatetxea-db' exekutatu.",
        bertsioa = "v1",
        orm = "NHibernate 5.7 + FluentNHibernate 3.5 (MySQL8InnoDBDialect)",
        segurtasuna = "BCrypt PIN/Pasahitzak + JWT Bearer (HS256) + RBAC",
        swagger = "/swagger",
        openapi = "/openapi/v1.json",
        arkitektura = "3-mailako arkitektura (Web PHP, Desktop C#, Desktop JavaFX, Android/TV Kotlin, Flutter)",
        transakzioak = "NHibernate ITransaction (IsolationLevel.ReadCommitted) + LockMode.Upgrade (SELECT ... FOR UPDATE) blokeo pesimistak",
        endpointsGuztira = endpoints.Length,
        endpoints
    });
});

// Health Check endpoint-ak: APIa eta Datu-basea martxan dauden egiaztatzeko
var osasunEgiaztapena = () =>
{
    bool konektatuta = DatuBaseaMonitorZerbitzua.IsKonektatuta;
    string dbOharra = DatuBaseaMonitorZerbitzua.ZerbitzariaOharra;

    if (konektatuta)
    {
        return Results.Ok(new
        {
            status = "Healthy",
            egoera = "Konektatuta",
            database = "Connected",
            engine = "MySQL 8.4 InnoDB",
            server = dbOharra,
            azkenEgiaztapena = DatuBaseaMonitorZerbitzua.AzkenEgiaztapena != DateTime.MinValue
                ? DatuBaseaMonitorZerbitzua.AzkenEgiaztapena.ToString("yyyy-MM-dd HH:mm:ss")
                : null,
            timestamp = DateTime.UtcNow
        });
    }

    return Results.Json(new
    {
        status = "Unhealthy",
        egoera = "Deskonektatuta",
        database = "Disconnected",
        exceptionType = DatuBaseaMonitorZerbitzua.AzkenSalbuespenMota,
        server = dbOharra,
        errorea = DatuBaseaMonitorZerbitzua.AzkenEgoeraMezua,
        soluzioa = "Egiaztatu Docker-eko 'jatetxea_mysql' edukiontzia martxan dagoela ('docker compose up -d jatetxea-db') edo Rust IT Kontrol Zentrala (http://localhost:5001) erabili.",
        azkenEgiaztapena = DatuBaseaMonitorZerbitzua.AzkenEgiaztapena != DateTime.MinValue
            ? DatuBaseaMonitorZerbitzua.AzkenEgiaztapena.ToString("yyyy-MM-dd HH:mm:ss")
            : null,
        timestamp = DateTime.UtcNow
    }, statusCode: 503);
};

app.MapGet("/health", osasunEgiaztapena);
app.MapGet("/osasuna", osasunEgiaztapena).ExcludeFromDescription();
app.MapGet("/api/v1/health", osasunEgiaztapena).ExcludeFromDescription();
app.MapGet("/api/v1/osasuna", osasunEgiaztapena).ExcludeFromDescription();

// /api/v1 erroa informaziora bideratu
app.MapGet("/api/v1", () => Results.Redirect("/")).ExcludeFromDescription();

// Denbora errealean konektatutako aplikazioen zerrenda eta API eskaeren log-ak
app.MapGet("/api/v1/aplikazioak-linean", () => Results.Ok(AplikazioMonitoreZerbitzua.LortuEgoeraLaburpena()));
app.MapGet("/api/v1/api-logak", (int? limit) => Results.Ok(AplikazioMonitoreZerbitzua.LortuApiLogak(limit ?? 150)));
app.MapGet("/api/v1/api-logak/fitxategiak", () => Results.Ok(AplikazioMonitoreZerbitzua.LortuLogFitxategiak()))
    .RequireAuthorization(p => p.RequireRole("Admin", "AdminIT", "Kudeatzailea"));
app.MapGet("/api/v1/api-logak/fitxategia", (string? data) =>
{
    var (ok, izena, edukia) = AplikazioMonitoreZerbitzua.IrakurriLogFitxategia(data);
    return ok
        ? Results.Text(edukia, "text/plain; charset=utf-8")
        : Results.NotFound(new { status = "error", message = $"Ez da aurkitu {izena} log fitxategia." });
}).RequireAuthorization(p => p.RequireRole("Admin", "AdminIT", "Kudeatzailea"));

app.Use(async (context, next) =>
{
    var appId = context.Request.Headers["X-App-Id"].FirstOrDefault();
    var appName = context.Request.Headers["X-App-Name"].FirstOrDefault();
    var raw = !string.IsNullOrWhiteSpace(appId) ? appId : appName;
    if (!string.IsNullOrWhiteSpace(raw))
    {
        if (raw.Contains("tpv", StringComparison.OrdinalIgnoreCase)) raw = "TPV";
        else if (raw.Contains("barra", StringComparison.OrdinalIgnoreCase)) raw = "BARRA_BDS";
        else if (raw.Contains("sukalde", StringComparison.OrdinalIgnoreCase)) raw = "SUKALDEA_KDS";
        else if (raw.Contains("biltegi", StringComparison.OrdinalIgnoreCase)) raw = "BILTEGIA";
        else if (raw.Contains("kudeaketa", StringComparison.OrdinalIgnoreCase) || raw.Contains("admin", StringComparison.OrdinalIgnoreCase)) raw = "ADMIN";
    }
    else
    {
        var ua = context.Request.Headers.UserAgent.ToString();
        if (ua.Contains("TPV", StringComparison.OrdinalIgnoreCase) || ua.Contains("Jatetxea.Desktop", StringComparison.OrdinalIgnoreCase)) raw = "TPV";
        else if (ua.Contains("Barra", StringComparison.OrdinalIgnoreCase)) raw = "BARRA_BDS";
        else if (ua.Contains("Sukalde", StringComparison.OrdinalIgnoreCase)) raw = "SUKALDEA_KDS";
    }
    AppRequestContext.CurrentApp = raw;
    bool succeeded = false;
    try
    {
        await next();
        succeeded = true;
    }
    finally
    {
        var method = context.Request.Method;
        var path = context.Request.Path.Value ?? string.Empty;
        if (succeeded &&
            context.Response.StatusCode >= 200 && context.Response.StatusCode < 300 &&
            (method == "POST" || method == "PUT" || method == "PATCH" || method == "DELETE") &&
            (path.StartsWith("/api/v1/eskaerak", StringComparison.OrdinalIgnoreCase) ||
             path.StartsWith("/api/v1/mahaiak", StringComparison.OrdinalIgnoreCase) ||
             path.StartsWith("/api/v1/erreserbak", StringComparison.OrdinalIgnoreCase) ||
             path.StartsWith("/api/v1/platerak", StringComparison.OrdinalIgnoreCase) ||
             path.StartsWith("/api/v1/fakturak/kobratu", StringComparison.OrdinalIgnoreCase) ||
             path.StartsWith("/api/v1/fakturak/kobratu-zatikatu", StringComparison.OrdinalIgnoreCase)))
        {
            var hub = context.RequestServices.GetService<SseEventHub>();
            hub?.Broadcast("aldatu");
        }
        AppRequestContext.CurrentApp = null;
    }
});

app.MapControllers();

// Server-Sent Events (SSE): aldaketa bat dagoenean bakarrik jakinarazten die bezeroei
app.MapGet("/api/v1/events/stream", async (HttpContext ctx, SseEventHub hub) =>
{
    ctx.Response.Headers.ContentType = "text/event-stream; charset=utf-8";
    ctx.Response.Headers.CacheControl = "no-cache";
    ctx.Response.Headers.Connection = "keep-alive";

    var (clientId, reader) = hub.Subscribe();
    try
    {
        await ctx.Response.WriteAsync(": connected\n\n", ctx.RequestAborted);
        await ctx.Response.Body.FlushAsync(ctx.RequestAborted);

        await foreach (var evt in reader.ReadAllAsync(ctx.RequestAborted))
        {
            await ctx.Response.WriteAsync($"event: {evt}\ndata: {DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}\n\n", ctx.RequestAborted);
            await ctx.Response.Body.FlushAsync(ctx.RequestAborted);
        }
    }
    catch (OperationCanceledException)
    {
        // Bezeroak konexioa itxi du
    }
    finally
    {
        hub.Unsubscribe(clientId);
    }
}).ExcludeFromDescription();

app.Run();
