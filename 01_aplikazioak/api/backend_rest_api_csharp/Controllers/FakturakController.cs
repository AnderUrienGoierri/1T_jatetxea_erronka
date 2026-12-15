using Jatetxea.Api.DTO;
using Jatetxea.Api.Models;
using Jatetxea.Api.Repositories;
using Microsoft.AspNetCore.Mvc;
using NHibernate;

namespace Jatetxea.Api.Controllers;

[ApiController]
[Route("api/v1/fakturak")]
public partial class FakturakController : BaseApiKontroladorea
{
    private readonly FakturaRepository _repo;

    public FakturakController(ISessionFactory sessionFactory, FakturaRepository repo) : base(sessionFactory)
    {
        _repo = repo;
    }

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

    [HttpGet("{id:int}")]
    public async Task<IActionResult> LortuIdBidez(int id)
    {
        var faktura = await _repo.LortuIdBidezAsync(id);
        if (faktura == null)
            return NotFoundError($"Ez da aurkitu {id} ID-a duen fakturarik.");

        return Success(MapFakturaDto(faktura), 200, "Faktura aurkitu da.");
    }

    [HttpPost]
    public async Task<IActionResult> Sortu([FromBody] FakturaSortuDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Kontzeptua))
            return BadRequestError("Kontzeptua derrigorrezkoa da.");

        decimal oinarria = Math.Max(0, dto.OinarriZergagarria);
        decimal bezEhunekoa = dto.BezEhunekoa > 0 ? dto.BezEhunekoa : 10.00m;
        decimal bezZenbatekoa = Math.Round(oinarria * (bezEhunekoa / 100m), 2);
        decimal guztira = dto.Guztira.HasValue && dto.Guztira.Value > 0
            ? dto.Guztira.Value
            : oinarria + bezZenbatekoa;

        string zenbakia = !string.IsNullOrWhiteSpace(dto.FakturaZenbakia)
            ? dto.FakturaZenbakia.Trim()
            : $"F{DateTime.Now.Year}-{(dto.Mota == "Erosketa" ? "G" : "S")}{DateTimeOffset.UtcNow.ToUnixTimeSeconds() % 1000000:D6}";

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
                Azpimota = dto.Azpimota,
                Igorlea = igorlea,
                Hartzailea = hartzailea,
                Kontzeptua = dto.Kontzeptua.Trim(),
                HornitzaileCif = dto.HornitzaileCif,
                OinarriZergagarria = oinarria,
                BezEhunekoa = bezEhunekoa,
                BezZenbatekoa = bezZenbatekoa,
                Guztira = guztira,
                OrdainketaMetodoa = dto.OrdainketaMetodoa ?? "Txartela",
                Egoera = dto.Egoera ?? "Ordaindua",
                Data = dto.Data ?? DateTime.Now,
                Oharrak = dto.Oharrak,
                Ezabatua = false,
                SortzeData = DateTime.Now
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

    [HttpPut("{id:int}/egoera")]
    public async Task<IActionResult> EguneratuEgoera(int id, [FromBody] FakturaEgoeraEguneratuDto dto)
    {
        bool eguneratua = await _repo.EguneratuEgoeraAsync(id, dto.Egoera);
        if (!eguneratua)
            return NotFoundError($"Ez da aurkitu {id} ID-a duen faktura aktiborik.");

        return Success(new { id, egoera = dto.Egoera }, 200, "Fakturaren egoera eguneratu da.");
    }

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
        Hornitzailea = f.Mota == "Erosketa" ? f.Igorlea : null,
        HornitzaileCif = f.HornitzaileCif,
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
