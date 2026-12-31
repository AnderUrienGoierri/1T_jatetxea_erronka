using Jatetxea.Api.DTO;
using Jatetxea.Api.Models;
using Jatetxea.Api.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NHibernate;

namespace Jatetxea.Api.Controllers;

[ApiController]
[Route("api/v1/fakturak")]
public partial class FakturakController : BaseApiKontroladorea
{
    private static readonly string[] MotaBaliozkoak = { "Salmenta", "Erosketa" };
    private static readonly string[] AzpimotaBaliozkoak = { "Sinplifikatua", "Osoa" };
    private static readonly string[] EgoeraBaliozkoak = { "Ordaindua", "Zain", "Ezeztatua", "Itzulita" };

    private readonly FakturaRepository _repo;

    public FakturakController(ISessionFactory sessionFactory, FakturaRepository repo) : base(sessionFactory)
    {
        _repo = repo;
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpGet]
    public async Task<IActionResult> LortuGuztiak(
        [FromQuery] string? mota = null,
        [FromQuery] string? egoera = null,
        [FromQuery] bool barneEzabatuak = false)
    {
        var fakturak = await _repo.LortuGuztiakAsync(mota, egoera, barneEzabatuak);
        var zerrenda = fakturak.Select(MapFakturaDto).ToList();
        return SuccessList(zerrenda, 200, "Fakturak ondo berreskuratu dira.");
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpGet("laburpena")]
    public async Task<IActionResult> LortuFinantzaLaburpena()
    {
        var aktiboak = await _repo.LortuAktiboakAsync();
        var salmentak = aktiboak.Where(f => f.Mota == "Salmenta").ToList();
        var erosketak = aktiboak.Where(f => f.Mota == "Erosketa").ToList();

        var laburpena = new FinantzaLaburpenaDto
        {
            SalmentakGuztira = salmentak.Sum(f => f.Guztira),
            GastuakGuztira = erosketak.Sum(f => f.Guztira),
            JasotakoBez = salmentak.Sum(f => f.BezZenbatekoa),
            OrdaindutakoBez = erosketak.Sum(f => f.BezZenbatekoa),
            SalmentaKopurua = salmentak.Count,
            GastuKopurua = erosketak.Count
        };

        return Success(laburpena, 200, "Finantza laburpena ondo kalkulatu da.");
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> LortuIdBidez(int id)
    {
        var faktura = await _repo.LortuIdBidezAsync(id);
        if (faktura == null)
            return NotFoundError($"Ez da aurkitu {id} ID-a duen fakturarik.");

        return Success(MapFakturaDto(faktura), 200, "Faktura aurkitu da.");
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpPost]
    public async Task<IActionResult> Sortu([FromBody] FakturaSortuDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Kontzeptua))
            return BadRequestError("Kontzeptua derrigorrezkoa da.");
        if (!MotaBaliozkoak.Contains(dto.Mota, StringComparer.Ordinal))
            return BadRequestError($"Faktura mota ez da baliozkoa. Balio onargarriak: {string.Join(", ", MotaBaliozkoak)}");
        string azpimota = string.IsNullOrWhiteSpace(dto.Azpimota) ? "Sinplifikatua" : dto.Azpimota.Trim();
        if (!AzpimotaBaliozkoak.Contains(azpimota, StringComparer.Ordinal))
            return BadRequestError($"Azpimota ez da baliozkoa. Balio onargarriak: {string.Join(", ", AzpimotaBaliozkoak)}");
        string egoera = string.IsNullOrWhiteSpace(dto.Egoera) ? "Ordaindua" : dto.Egoera.Trim();
        if (!EgoeraBaliozkoak.Contains(egoera, StringComparer.Ordinal))
            return BadRequestError($"Faktura egoera ez da baliozkoa. Balio onargarriak: {string.Join(", ", EgoeraBaliozkoak)}");

        decimal oinarria = Math.Max(0, dto.OinarriZergagarria);
        decimal bezEhunekoa = dto.BezEhunekoa;
        decimal bezZenbatekoa = Math.Round(oinarria * (bezEhunekoa / 100m), 2);
        decimal guztira = dto.Guztira.HasValue && dto.Guztira.Value > 0
            ? dto.Guztira.Value
            : oinarria + bezZenbatekoa;

        DateTime orain = DateTime.Now;
        string zenbakia = !string.IsNullOrWhiteSpace(dto.FakturaZenbakia)
            ? dto.FakturaZenbakia.Trim()
            : $"F{orain.Year}-{(dto.Mota == "Erosketa" ? "G" : "S")}{orain:MMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        try
        {
            bool daErosketa = string.Equals(dto.Mota, "Erosketa", StringComparison.OrdinalIgnoreCase);
            string igorlea = !string.IsNullOrWhiteSpace(dto.Igorlea)
                ? dto.Igorlea.Trim()
                : (daErosketa
                    ? (!string.IsNullOrWhiteSpace(dto.Hornitzailea) ? dto.Hornitzailea.Trim() : "Hornitzailea")
                    : "1T Jatetxea S.L.");
            string hartzailea = !string.IsNullOrWhiteSpace(dto.Hartzailea)
                ? dto.Hartzailea.Trim()
                : (daErosketa
                    ? "1T Jatetxea S.L."
                    : (!string.IsNullOrWhiteSpace(dto.BezeroIzena) ? dto.BezeroIzena.Trim() : "Bezero Arrunta"));

            var faktura = new Faktura
            {
                FakturaZenbakia = zenbakia,
                Mota = dto.Mota,
                Azpimota = azpimota,
                Igorlea = igorlea,
                Hartzailea = hartzailea,
                Kontzeptua = dto.Kontzeptua.Trim(),
                OinarriZergagarria = oinarria,
                BezEhunekoa = bezEhunekoa,
                BezZenbatekoa = bezZenbatekoa,
                Guztira = guztira,
                OrdainketaMetodoa = dto.OrdainketaMetodoa ?? "Txartela",
                Egoera = egoera,
                Data = dto.Data ?? orain,
                Oharrak = dto.Oharrak,
                Ezabatua = false,
                SortzeData = orain
            };

            await _repo.SortuFakturaAsync(
                faktura,
                dto.EskaeraId,
                dto.HornitzaileaId,
                dto.BezeroaId,
                dto.BezeroNif,
                dto.BezeroIzena,
                dto.BezeroHelbidea);
            return CreatedResult(MapFakturaDto(faktura), 201, "Faktura arrakastaz sortu da.");
        }
        catch (Exception ex) when (LortuMySqlSalbuespena(ex)?.Number == 1062)
        {
            return ConflictError($"Dagoeneko existitzen da '{zenbakia}' zenbakia duen faktura bat.");
        }
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpPut("{id:int}/egoera")]
    public async Task<IActionResult> EguneratuEgoera(int id, [FromBody] FakturaEgoeraEguneratuDto dto)
    {
        if (!EgoeraBaliozkoak.Contains(dto.Egoera, StringComparer.Ordinal))
            return BadRequestError($"Faktura egoera ez da baliozkoa. Balio onargarriak: {string.Join(", ", EgoeraBaliozkoak)}");

        bool eguneratua = await _repo.EguneratuEgoeraAsync(id, dto.Egoera);
        if (!eguneratua)
            return NotFoundError($"Ez da aurkitu {id} ID-a duen faktura aktiborik.");

        return Success(new { id, egoera = dto.Egoera }, 200, "Fakturaren egoera eguneratu da.");
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Ezabatu(int id, [FromQuery] bool hard = false)
    {
        bool ezabatua = await _repo.EzabatuAsync(id, hard);
        if (!ezabatua)
            return NotFoundError($"Ez da aurkitu {id} ID-a duen fakturarik.");

        return Success(new { id, ezabatua = true }, 200, "Faktura ezabatu da.");
    }

    private static FakturaDTO MapFakturaDto(Faktura f) => new()
    {
        Id = f.Id,
        EskaeraId = f.Eskaera?.Id,
        HornitzaileaId = f.HornitzaileaEntitatea?.Id,
        BezeroaId = f.Bezeroa?.Id,
        LangileaId = f.Langilea?.Id,
        FakturaZenbakia = f.FakturaZenbakia,
        TiketZenbakia = f.TiketZenbakia,
        Mota = f.Mota,
        Azpimota = f.Azpimota,
        Igorlea = f.Igorlea,
        Hartzailea = f.Hartzailea,
        Kontzeptua = f.Kontzeptua,
        Hornitzailea = f.Mota == "Erosketa" ? (f.HornitzaileaEntitatea?.Izena ?? f.Igorlea) : null,
        HornitzaileCif = f.HornitzaileaEntitatea?.Cif,
        BezeroNif = f.Bezeroa?.Nif,
        BezeroIzena = f.Bezeroa != null
            ? (string.IsNullOrWhiteSpace(f.Bezeroa.Abizena) || f.Bezeroa.Abizena == "-"
                ? f.Bezeroa.Izena
                : $"{f.Bezeroa.Izena} {f.Bezeroa.Abizena}")
            : (f.Mota == "Salmenta" ? f.Hartzailea : null),
        BezeroHelbidea = f.Bezeroa?.Helbidea,
        OinarriZergagarria = f.OinarriZergagarria,
        BezEhunekoa = f.BezEhunekoa,
        BezZenbatekoa = f.BezZenbatekoa,
        Guztira = f.Guztira,
        OrdainketaMetodoa = f.OrdainketaMetodoa,
        Egoera = f.Egoera,
        Data = f.Data,
        Oharrak = f.Oharrak,
        Ezabatua = f.Ezabatua
    };
}
