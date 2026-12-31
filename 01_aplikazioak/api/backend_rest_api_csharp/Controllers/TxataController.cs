using System.Data;
using System.Net.Http.Json;
using System.Security.Claims;
using Jatetxea.Api.DTO;
using Jatetxea.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NHibernate;
using NHibernate.Linq;

namespace Jatetxea.Api.Controllers;

/// <summary>
/// Barne-txat zerbitzuaren REST kontroladorea (Gerente JavaFX eta TPV C# arteko komunikazioa).
/// Langile bakoitzaren txata_aktibo baimena zerbitzari mailan bermatzen du eta
/// aukeran CHAT_BRIDGE_URL ezarrita badago zubi-jakinarazpenak bidaltzen ditu.
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/txata")]
public class TxataController : BaseApiKontroladorea
{
    private static readonly HttpClient ChatBridgeClient = new()
    {
        Timeout = TimeSpan.FromMilliseconds(800)
    };

    private static readonly Dictionary<string, string> GelaBaliozkoak = new(StringComparer.OrdinalIgnoreCase)
    {
        ["OROKORRA"] = "OROKORRA",
        ["ADMIN_KUDEATZAILEAK"] = "ADMIN_KUDEATZAILEAK",
        ["ZERBITZARIAK"] = "ZERBITZARIAK",
        ["SUKALDARIAK"] = "SUKALDARIAK",
        ["BILTEGIKOAK"] = "BILTEGIKOAK",
        // Bateragarritasuna aurreko izenekin
        ["Orokorra"] = "OROKORRA",
        ["Jangela"] = "ZERBITZARIAK",
        ["Barra"] = "ZERBITZARIAK",
        ["Sukaldea"] = "SUKALDARIAK",
        ["Biltegia"] = "BILTEGIKOAK"
    };

    public TxataController(ISessionFactory sessionFactory) : base(sessionFactory)
    {
    }

    /// <summary>
    /// Langile batek txata aktibatuta daukan egiaztatzen du.
    /// </summary>
    [HttpGet("egoera/{langileaId:int}")]
    public async Task<IActionResult> LortuEgoera(int langileaId)
    {
        int? deitzaileId = LortuDeitzaileId();
        if (!deitzaileId.HasValue)
            return Unauthorized(new { status = "error", code = 401, message = "Tokenaren erabiltzaile IDa ez da baliozkoa." });

        if (langileaId != deitzaileId.Value && !DaKudeatzailea())
            return StatusCode(403, new { status = "error", code = 403, message = "Ezin duzu beste langile baten txat egoera kontsultatu." });

        using var session = IrekiSaioa();
        var langilea = await session.GetAsync<Langilea>(langileaId);
        if (langilea == null || langilea.Ezabatua)
            return NotFoundError($"Ez da aurkitu {langileaId} ID-a duen langilerik.");

        bool baimenduta = langilea.Aktibo && langilea.TxataAktibo;
        return Success(new
        {
            langileaId = langilea.Id,
            izena = langilea.Izena,
            aktibo = langilea.Aktibo,
            txataAktibo = langilea.TxataAktibo,
            baimenduta
        }, 200, baimenduta ? "Txata aktibatuta dago." : "Txata desaktibatuta dago langile honentzat.");
    }

    /// <summary>
    /// Gela bateko edo bi langileren arteko azken txat mezuak itzultzen ditu.
    /// </summary>
    [HttpGet("mezuak")]
    public async Task<IActionResult> LortuMezuak(
        [FromQuery] string gela = "OROKORRA",
        [FromQuery] int limit = 60,
        [FromQuery] int? langileaId = null,
        [FromQuery] int? hartzaileaId = null)
    {
        int? deitzaileId = LortuDeitzaileId();
        if (!deitzaileId.HasValue)
            return Unauthorized(new { status = "error", code = 401, message = "Tokenaren erabiltzaile IDa ez da baliozkoa." });

        bool daKudeatzailea = DaKudeatzailea();
        if (langileaId.HasValue && langileaId.Value != deitzaileId.Value && !daKudeatzailea)
            return StatusCode(403, new { status = "error", code = 403, message = "Ezin duzu beste langile baten izenean mezurik kontsultatu." });

        string gelaGarbia = NormalizatuGela(gela);
        if (!hartzaileaId.HasValue && string.Equals(gelaGarbia, "ADMIN_KUDEATZAILEAK", StringComparison.Ordinal) && !daKudeatzailea)
            return StatusCode(403, new { status = "error", code = 403, message = "Gela honetara sartzeko Admin, AdminIT edo Kudeatzailea rola behar da." });

        int muga = Math.Clamp(limit, 1, 200);

        using var session = IrekiSaioa();

        var deitzailea = await session.GetAsync<Langilea>(deitzaileId.Value);
        if (deitzailea == null || deitzailea.Ezabatua || !deitzailea.Aktibo)
            return StatusCode(403, new { status = "error", code = 403, message = "Langile hau desgaituta dago." });
        if (!deitzailea.TxataAktibo)
            return StatusCode(403, new { status = "error", code = 403, message = "Txata desaktibatuta daukazu. Jarri harremanetan kudeatzailearekin." });

        IQueryable<TxatMezua> kontsulta = session.Query<TxatMezua>()
            .Fetch(m => m.Langilea)
            .Fetch(m => m.Hartzailea);

        if (hartzaileaId.HasValue)
        {
            int a = langileaId ?? deitzaileId.Value;
            int b = hartzaileaId.Value;
            kontsulta = kontsulta.Where(m =>
                m.Hartzailea != null &&
                ((m.Langilea.Id == a && m.Hartzailea.Id == b) ||
                 (m.Langilea.Id == b && m.Hartzailea.Id == a)));
        }
        else
        {
            kontsulta = kontsulta.Where(m => m.Hartzailea == null && m.Gela == gelaGarbia);
        }

        var mezuak = await kontsulta
            .OrderByDescending(m => m.Id)
            .Take(muga)
            .ToListAsync();

        mezuak.Reverse();

        var zerrenda = mezuak.Select(MapToDto).ToList();
        return SuccessList(zerrenda, 200, $"{zerrenda.Count} txat mezu berreskuratu dira.");
    }

    /// <summary>
    /// Txat mezu berria gordetzen du (taldekoa hartzaileaId == null bada, pribatua bestela).
    /// </summary>
    [HttpPost("mezuak")]
    public async Task<IActionResult> BidaliMezua([FromBody] TxatMezuaSortuDto dto)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(dto.Testua))
            return BadRequestError("Mezuaren testua eta langilea beharrezkoak dira.");

        int? deitzaileId = LortuDeitzaileId();
        if (!deitzaileId.HasValue)
            return Unauthorized(new { status = "error", code = 401, message = "Tokenaren erabiltzaile IDa ez da baliozkoa." });

        if (dto.LangileaId != deitzaileId.Value)
            return StatusCode(403, new { status = "error", code = 403, message = "Ezin duzu beste langile baten izenean mezurik bidali." });

        string gelaGarbia = dto.HartzaileaId.HasValue ? "PRIBATUA" : NormalizatuGela(dto.Gela);
        if (!dto.HartzaileaId.HasValue && string.Equals(gelaGarbia, "ADMIN_KUDEATZAILEAK", StringComparison.Ordinal) && !DaKudeatzailea())
            return StatusCode(403, new { status = "error", code = 403, message = "Gela honetan idazteko Admin, AdminIT edo Kudeatzailea rola behar da." });

        string testuGarbia = dto.Testua.Trim();

        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        var langilea = await session.GetAsync<Langilea>(deitzaileId.Value);
        if (langilea == null || langilea.Ezabatua || !langilea.Aktibo)
        {
            await RollbackSeguruaAsync(tx);
            return StatusCode(403, new { status = "error", code = 403, message = "Langile hau desgaituta dago eta ezin du mezurik bidali." });
        }

        if (!langilea.TxataAktibo)
        {
            await RollbackSeguruaAsync(tx);
            return StatusCode(403, new { status = "error", code = 403, message = "Txata desaktibatuta daukazu. Kudeatzaileak aktibatu behar dizu." });
        }

        Langilea? hartzailea = null;
        if (dto.HartzaileaId.HasValue)
        {
            if (dto.HartzaileaId.Value == deitzaileId.Value)
            {
                await RollbackSeguruaAsync(tx);
                return BadRequestError("Ezin diozu mezu pribaturik bidali zure buruari.");
            }
            hartzailea = await session.GetAsync<Langilea>(dto.HartzaileaId.Value);
            if (hartzailea == null || hartzailea.Ezabatua || !hartzailea.Aktibo)
            {
                await RollbackSeguruaAsync(tx);
                return NotFoundError($"Ez da aurkitu {dto.HartzaileaId.Value} ID-a duen hartzailerik.");
            }
        }

        var mezua = new TxatMezua
        {
            Langilea = langilea,
            Hartzailea = hartzailea,
            Gela = gelaGarbia,
            Testua = testuGarbia,
            SortzeData = DateTime.Now
        };

        await session.SaveAsync(mezua);
        await tx.CommitAsync();

        var emaitza = MapToDto(mezua);

        // Best-effort zubia jatetxea-chat (Socket.IO :3001) zerbitzarira
        _ = JakinaraziSocketIoZerbitzariariAsync(emaitza);

        return CreatedResult(emaitza, 201, "Mezua arrakastaz bidali da.");
    }

    private static TxatMezuaDto MapToDto(TxatMezua m) => new()
    {
        Id = m.Id,
        LangileaId = m.Langilea.Id,
        LangileIzena = string.IsNullOrWhiteSpace(m.Langilea.Abizena)
            ? m.Langilea.Izena
            : $"{m.Langilea.Izena} {m.Langilea.Abizena}".Trim(),
        HartzaileaId = m.Hartzailea?.Id,
        HartzaileIzena = m.Hartzailea == null
            ? null
            : (string.IsNullOrWhiteSpace(m.Hartzailea.Abizena)
                ? m.Hartzailea.Izena
                : $"{m.Hartzailea.Izena} {m.Hartzailea.Abizena}".Trim()),
        Erabiltzailea = m.Langilea.Erabiltzailea,
        Rola = m.Langilea.Rola,
        Gela = m.Gela,
        Testua = m.Testua,
        SortzeData = m.SortzeData.ToString("yyyy-MM-dd HH:mm:ss")
    };

    private static string NormalizatuGela(string? gela)
    {
        if (string.IsNullOrWhiteSpace(gela)) return "OROKORRA";
        return GelaBaliozkoak.TryGetValue(gela.Trim(), out var kodea) ? kodea : "OROKORRA";
    }

    private int? LortuDeitzaileId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int id) && id > 0 ? id : null;

    private bool DaKudeatzailea()
        => User.IsInRole("Admin") || User.IsInRole("AdminIT") || User.IsInRole("Kudeatzailea");

    private static async Task JakinaraziSocketIoZerbitzariariAsync(TxatMezuaDto mezua)
    {
        string? chatUrl = Environment.GetEnvironmentVariable("CHAT_BRIDGE_URL");
        if (string.IsNullOrWhiteSpace(chatUrl))
            return;

        try
        {
            await ChatBridgeClient.PostAsJsonAsync(chatUrl.Trim(), new
            {
                gela = mezua.Gela.ToLowerInvariant(),
                mezua = $"{mezua.LangileIzena}: {mezua.Testua}",
                mota = "txat_mezua",
                datuak = mezua
            });
        }
        catch
        {
            // Kanpoko zubia geldituta badago ere, REST txatak guztiz funtzionatzen du
        }
    }
}
