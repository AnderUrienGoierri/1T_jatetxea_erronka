using System.Security.Claims;
using Jatetxea.Api.DTO;
using Jatetxea.Api.Helpers;
using Jatetxea.Api.Models;
using Jatetxea.Api.Repositories;
using Jatetxea.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NHibernate;

namespace Jatetxea.Api.Controllers;

[ApiController]
[Route("api/v1/langileak")]
public class LangileakController : BaseApiKontroladorea
{
    private readonly IConfiguration _config;
    private readonly LangileaRepository _repo;

    public LangileakController(ISessionFactory sessionFactory, IConfiguration config, LangileaRepository repo)
        : base(sessionFactory)
    {
        _config = config;
        _repo = repo;
    }

    /// <summary>
    /// Datu-baseko langileen zerrenda itzultzen du (TPV login pantailako avatarrak
    /// eta kudeaketa-aplikazioko langile-taula betetzeko erabiltzen da).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> LortuGuztiak([FromQuery] bool barneEzabatuak = false)
    {
        bool daKudeatzailea = User.Identity?.IsAuthenticated == true &&
            (User.IsInRole("Admin") || User.IsInRole("AdminIT") || User.IsInRole("Kudeatzailea"));

        bool benetakoBarneEzabatuak = daKudeatzailea && barneEzabatuak;
        var langileak = await _repo.LortuGuztiakAsync(benetakoBarneEzabatuak);

        var zerrenda = daKudeatzailea
            ? langileak.Select(DtoraBihurtu).ToList()
            : langileak
                .Where(l => l.Aktibo)
                .Select(l =>
                {
                    var dto = DtoraBihurtu(l);
                    dto.NanDni = "";
                    dto.Emaila = "";
                    return dto;
                })
                .ToList();

        return SuccessList(zerrenda, 200, "Langileak ondo berreskuratu dira.");
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> LortuIdBidez(int id)
    {
        var l = await _repo.LortuIdBidezAsync(id);
        if (l == null)
            return NotFoundError($"Ez da aurkitu {id} ID-a duen langilerik.");

        return Success(DtoraBihurtu(l), 200, "Langilea ondo aurkitu da.");
    }

    /// <summary>
    /// Langilearen autentifikazioa (POST /api/v1/langileak/login):
    /// 1) Sarrera balidatzen du (erabiltzailea/ID + pasahitza/PIN).
    /// 2) MySQL-en langilea bilatzen du (LangileaRepository.BilatuLoginAsync) eta aktibo dagoela egiaztatzen du.
    /// 3) PIN/pasahitza BCrypt bidez egiaztatzen du (SegurtasunHelper.EgiaztatuPin) eta behar bada hash-era migratzen du.
    /// 4) HS256 JWT tokena sortu (JwtHelper.SortuTokena) eta LoginEmaitzaDto itzultzen du.
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> SaioaHasi([FromBody] LangileLoginDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Pasahitza) && !string.IsNullOrWhiteSpace(dto.Pin))
            dto.Pasahitza = dto.Pin;

        if (string.IsNullOrWhiteSpace(dto.Erabiltzailea) || string.IsNullOrWhiteSpace(dto.Pasahitza))
            return BadRequestError("Erabiltzailea/PIN eta pasahitza beharrezkoak dira.");

        string erab = dto.Erabiltzailea.Trim();
        int posibleId = int.TryParse(erab, out int idBalioa) ? idBalioa : -1;

        var langilea = await _repo.BilatuLoginAsync(erab, posibleId);
        if (langilea == null)
            return Unauthorized(new { status = "error", message = "Erabiltzailea edo PINa ez da zuzena." });

        if (!langilea.Aktibo)
            return Unauthorized(new { status = "error", message = "Langile hau desgaituta dago." });

        bool pasahitzZuzena = SegurtasunHelper.EgiaztatuPin(dto.Pasahitza, langilea.PasahitzaHash, out bool berrituBeharDa);
        if (!pasahitzZuzena)
            return Unauthorized(new { status = "error", message = "Erabiltzailea edo PINa ez da zuzena." });

        if (berrituBeharDa && !string.IsNullOrWhiteSpace(dto.Pasahitza))
        {
            try
            {
                await _repo.EguneratuHashAsync(langilea.Id, SegurtasunHelper.HashPin(dto.Pasahitza));
            }
            catch
            {
                // Isilpeko erregistroa: login-a arrakastatsua da hala ere
            }
        }

        var langileaDto = DtoraBihurtu(langilea);
        var (jwtToken, iraungitzea) = JwtHelper.SortuTokena(langilea, _config);

        var loginEmaitza = new LoginEmaitzaDto
        {
            Arrakasta = true,
            Mezua = $"Ongi etorri, {langileaDto.Izena} ({langileaDto.Rola})!",
            Langilea = langileaDto,
            Token = jwtToken,
            TokenMota = "Bearer",
            IraungitzeData = iraungitzea.ToString("yyyy-MM-ddTHH:mm:ssZ")
        };

        string appId = AplikazioMonitoreZerbitzua.IdentifikatuAplikazioa(HttpContext);
        AplikazioMonitoreZerbitzua.ErregistratuErabiltzailea(appId, langileaDto.Izena);

        return Success(loginEmaitza, 200, "Saioa arrakastaz hasi da.");
    }

    [Authorize]
    [HttpGet("nire-profila")]
    public IActionResult LortuNireProfila()
    {
        var profila = new
        {
            id = User.FindFirstValue(ClaimTypes.NameIdentifier),
            izena = User.FindFirstValue(ClaimTypes.Name),
            erabiltzailea = User.FindFirstValue("erabiltzailea"),
            rola = User.FindFirstValue(ClaimTypes.Role),
            saila = User.FindFirstValue("saila")
        };

        return Success(profila, 200, "JWT tokena baliozkoa da eta profila berreskuratu da.");
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpPost]
    public async Task<IActionResult> Sortu([FromBody] LangileaSortuDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequestError("Datu baliogabeak bidali dira.");
        if (!RolaBaliozkoa(dto.Rola))
            return BadRequestError("Langilearen rola ez da baliozkoa.");

        try
        {
            var (saila, kargua) = SailaEtaKarguaRoletik(dto.Rola);
            var langilea = new Langilea
            {
                Erabiltzailea = dto.Erabiltzailea.Trim(),
                PasahitzaHash = SegurtasunHelper.HashPin(dto.Pasahitza),
                Izena = dto.Izena.Trim(),
                Abizena = dto.Abizena.Trim(),
                NanDni = dto.NanDni.Trim(),
                Emaila = dto.Emaila.Trim(),
                Rola = dto.Rola,
                Saila = saila,
                Kargua = kargua,
                Aktibo = true,
                TxataAktibo = dto.TxataAktibo,
                Ezabatua = false,
                SortzeData = DateTime.Now
            };

            await _repo.SortuAsync(langilea);
            return CreatedResult(DtoraBihurtu(langilea), 201, "Langilea arrakastaz sortu da.");
        }
        catch (Exception ex) when (LortuMySqlSalbuespena(ex)?.Number == 1062)
        {
            return ConflictError("Erabiltzaile-izena, NANa edo emaila jada erregistratuta dago.");
        }
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Eguneratu(int id, [FromBody] LangileaEguneratuDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequestError("Langilearen datuak ez dira baliozkoak.");
        if (!RolaBaliozkoa(dto.Rola))
            return BadRequestError("Langilearen rola ez da baliozkoa.");

        try
        {
            string? hashedPin = string.IsNullOrWhiteSpace(dto.Pasahitza)
                ? null
                : SegurtasunHelper.HashPin(dto.Pasahitza);

            bool eguneratua = await _repo.EguneratuAsync(id, dto, hashedPin);
            if (!eguneratua)
                return NotFoundError($"Ez da aurkitu {id} ID-a duen langile aktiborik.");

            return Success(new
            {
                id,
                erabiltzailea = dto.Erabiltzailea.Trim(),
                izena = dto.Izena.Trim(),
                abizena = dto.Abizena.Trim(),
                nanDni = dto.NanDni.Trim(),
                emaila = dto.Emaila.Trim(),
                rola = dto.Rola,
                txataAktibo = dto.TxataAktibo,
                aktibo = dto.Aktibo,
                pinEguneratua = hashedPin != null
            }, 200, "Langilearen datuak eguneratu dira.");
        }
        catch (Exception ex) when (LortuMySqlSalbuespena(ex)?.Number == 1062)
        {
            return ConflictError("Erabiltzaile-izena, NANa edo emaila jada erregistratuta dago.");
        }
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpPut("{id:int}/txata")]
    public async Task<IActionResult> EguneratuTxata(int id, [FromBody] LangileTxataDto dto)
    {
        bool eguneratua = await _repo.EguneratuTxataAsync(id, dto.TxataAktibo);
        if (!eguneratua)
            return NotFoundError($"Ez da aurkitu {id} ID-a duen langile aktiborik.");

        return Success(new { id, txataAktibo = dto.TxataAktibo }, 200,
            dto.TxataAktibo ? "Langilearen barne-txata aktibatu da." : "Langilearen barne-txata desaktibatu da.");
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpPut("{id:int}/aktibo")]
    public async Task<IActionResult> EguneratuAktibo(int id, [FromBody] LangileAktiboDto dto)
    {
        bool eguneratua = await _repo.EguneratuAktiboAsync(id, dto.Aktibo);
        if (!eguneratua)
            return NotFoundError($"Ez da aurkitu {id} ID-a duen langile aktiborik.");

        return Success(new { id, aktibo = dto.Aktibo }, 200,
            dto.Aktibo ? "Langilea aktibatu da." : "Langilea desgaitu da.");
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desaktibatu(int id)
    {
        bool desaktibatua = await _repo.DesaktibatuAsync(id);
        if (!desaktibatua)
            return NotFoundError($"Ez da aurkitu {id} ID-a duen langile aktiborik.");

        return Success(new { id, aktibo = false, ezabatua = true }, 200, "Langilea desgaitu da.");
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpPost("migratu-hashak")]
    public async Task<IActionResult> MigratuHashak()
    {
        int eguneratuak = await _repo.MigratuHashakAsync();
        return Success(new { mezua = $"{eguneratuak} langileren PINak BCrypt hash-era bihurtu dira.", eguneratuak }, 200, "Migrazioa ondo burutu da.");
    }

    private static LangileaDTO DtoraBihurtu(Langilea l) => new()
    {
        Id = l.Id,
        Erabiltzailea = l.Erabiltzailea,
        Izena = l.Izena,
        Abizena = l.Abizena,
        NanDni = l.NanDni,
        Emaila = l.Emaila,
        Rola = l.Rola,
        Aktibo = l.Aktibo,
        TxataAktibo = l.TxataAktibo,
        Ezabatua = l.Ezabatua
    };

    private static (string Saila, string Kargua) SailaEtaKarguaRoletik(string rola) => rola switch
    {
        "Sukaldaria" => ("Sukaldea", "Sukaldaria"),
        "Barrakoa" => ("Barra", "Barrakoa"),
        "Biltegikoa" => ("Biltegia", "Biltegikoa"),
        "Kudeatzailea" => ("Zuzendaritza", "Kudeatzailea"),
        "AdminIT" => ("Sistemak_IT", "AdminIT"),
        "Admin" => ("Sistemak_IT", "Admin"),
        _ => ("Jantokia", "Zerbitzaria")
    };

    private static bool RolaBaliozkoa(string rola)
        => new[] { "Zerbitzaria", "Sukaldaria", "Barrakoa", "Biltegikoa", "Kudeatzailea", "AdminIT", "Admin" }
            .Contains(rola, StringComparer.Ordinal);
}
