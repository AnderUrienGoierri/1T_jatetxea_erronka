using Jatetxea.Api.DTO;
using Jatetxea.Api.Models;
using Jatetxea.Api.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NHibernate;

namespace Jatetxea.Api.Controllers;

[ApiController]
[Route("api/v1/iritziak")]
public class IritziakController : BaseApiKontroladorea
{
    private readonly IritziaRepository _repo;

    public IritziakController(ISessionFactory sessionFactory, IritziaRepository repo) : base(sessionFactory)
    {
        _repo = repo;
    }

    [HttpGet]
    public async Task<IActionResult> LortuGuztiak([FromQuery] bool barneEzabatuak = false)
    {
        var iritziak = await _repo.LortuGuztiakAsync(barneEzabatuak);
        var zerrenda = iritziak.Select(DtoraBihurtu).ToList();
        return SuccessList(zerrenda, 200, "Iritziak ondo berreskuratu dira.");
    }

    [HttpGet("estatistikak")]
    public async Task<IActionResult> LortuEstatistikak()
    {
        var dto = await _repo.LortuEstatistikakAsync();
        return Success(dto, 200, "Iritzien estatistikak ondo kalkulatu dira.");
    }

    [HttpPost]
    public async Task<IActionResult> Sortu([FromBody] IritziaSortuDto dto)
    {
        if (dto.Balorazioa < 0 || dto.Balorazioa > 5)
            return BadRequestError("Balorazioak 0 eta 5 izar artean egon behar du.");

        var (emaitza, statusCode, errorea) = await _repo.SortuAsync(dto);
        if (emaitza == null)
        {
            return statusCode == 409
                ? ConflictError(errorea ?? "Tiket-kode hori dagoeneko erabilita dago.")
                : BadRequestError(errorea ?? "Ezin izan da iritzia balidatu.");
        }

        return CreatedResult(emaitza, 201, "Iritzia egiaztatu eta arrakastaz gorde da.");
    }

    [Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Ezabatu(int id, [FromQuery] bool hard = false)
    {
        bool ezabatua = await _repo.EzabatuAsync(id, hard);
        if (!ezabatua)
            return NotFoundError(hard
                ? $"Ez da aurkitu {id} ID-a duen iritzirik."
                : $"Ez da aurkitu {id} ID-a duen iritzi aktiborik.");

        return Success(
            new { id, ezabatua = true, mota = hard ? "hard" : "soft" },
            200,
            hard ? "Iritzia behin betiko ezabatu da." : "Iritzia desgaitu da.");
    }

    private static IritziaDTO DtoraBihurtu(Iritzia i) => new()
    {
        Id = i.Id,
        BezeroaId = i.Bezeroa.Id,
        BezeroIzena = i.Bezeroa.Izena,
        BezeroEmaila = i.Bezeroa.Emaila,
        TiketZenbakia = i.TiketZenbakia,
        Balorazioa = i.Balorazioa,
        Testua = i.Testua,
        SortzeData = i.SortzeData.ToString("yyyy-MM-dd HH:mm:ss")
    };
}
