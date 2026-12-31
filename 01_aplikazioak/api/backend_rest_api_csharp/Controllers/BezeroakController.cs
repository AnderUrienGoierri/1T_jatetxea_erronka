using Jatetxea.Api.DTO;
using Jatetxea.Api.Models;
using Jatetxea.Api.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NHibernate;

namespace Jatetxea.Api.Controllers;

[Authorize(Roles = "Admin,AdminIT,Kudeatzailea")]
[ApiController]
[Route("api/v1/bezeroak")]
public class BezeroakController : BaseApiKontroladorea
{
    private readonly BezeroaRepository _repo;

    public BezeroakController(ISessionFactory sessionFactory, BezeroaRepository repo) : base(sessionFactory)
    {
        _repo = repo;
    }

    [HttpGet]
    public async Task<IActionResult> LortuGuztiak([FromQuery] bool barneEzabatuak = false)
    {
        var bezeroak = await _repo.LortuGuztiakAsync(barneEzabatuak);
        var zerrenda = bezeroak.Select(DtoraBihurtu).ToList();
        return SuccessList(zerrenda, 200, "Bezeroak ondo berreskuratu dira.");
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> LortuIdBidez(int id)
    {
        var b = await _repo.LortuIdBidezAsync(id);
        if (b == null)
            return NotFoundError($"Ez da aurkitu {id} ID-a duen bezerorik.");

        return Success(DtoraBihurtu(b), 200, "Bezeroa ondo aurkitu da.");
    }

    [HttpPost]
    public async Task<IActionResult> Sortu([FromBody] BezeroaSortuDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequestError("Datu baliogabeak bidali dira.");

        try
        {
            var bezeroa = new Bezeroa
            {
                Izena = dto.Izena.Trim(),
                Abizena = dto.Abizena.Trim(),
                Nif = string.IsNullOrWhiteSpace(dto.Nif) ? null : dto.Nif.Trim(),
                Helbidea = string.IsNullOrWhiteSpace(dto.Helbidea) ? null : dto.Helbidea.Trim(),
                Telefonoa = dto.Telefonoa.Trim(),
                Emaila = dto.Emaila.Trim().ToLower(),
                Ezabatua = false,
                SortzeData = DateTime.Now
            };

            await _repo.SortuAsync(bezeroa);
            return CreatedResult(DtoraBihurtu(bezeroa), 201, "Bezeroa arrakastaz sortu da.");
        }
        catch (Exception ex) when (LortuMySqlSalbuespena(ex)?.Number == 1062)
        {
            return ConflictError($"Dagoeneko existitzen da '{dto.Emaila}' emaila edo '{dto.Nif}' NIFa duen bezero bat.");
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Eguneratu(int id, [FromBody] BezeroaSortuDto dto)
    {
        try
        {
            bool eguneratua = await _repo.EguneratuAsync(id, dto);
            if (!eguneratua)
                return NotFoundError($"Ez da aurkitu {id} ID-a duen bezerorik.");

            return Success(new { id, izena = dto.Izena, emaila = dto.Emaila }, 200, "Bezeroaren datuak ondo eguneratu dira.");
        }
        catch (Exception ex) when (LortuMySqlSalbuespena(ex)?.Number == 1062)
        {
            return ConflictError($"Dagoeneko existitzen da beste bezero bat '{dto.Emaila}' emailarekin edo '{dto.Nif}' NIFarekin.");
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Ezabatu(int id, [FromQuery] bool hard = false)
    {
        try
        {
            bool ezabatua = await _repo.EzabatuAsync(id, hard);
            if (!ezabatua)
                return NotFoundError(hard
                    ? $"Ez da aurkitu {id} ID-a duen bezerorik."
                    : $"Ez da aurkitu {id} ID-a duen bezero aktiborik.");

            return Success(
                new { id, ezabatua = true, mota = hard ? "hard" : "soft" },
                200,
                hard ? "Bezeroa behin betiko ezabatu da." : "Bezeroa desgaitu da (soft delete).");
        }
        catch (Exception ex) when (LortuMySqlSalbuespena(ex)?.Number == 1451)
        {
            return ConflictError("Bezeroa ezin da behin betiko ezabatu, erlazionatutako erreserbak edo iritziak dituelako.");
        }
    }

    private static BezeroaDTO DtoraBihurtu(Bezeroa b) => new()
    {
        Id = b.Id,
        Izena = b.Izena,
        Abizena = b.Abizena,
        Nif = b.Nif,
        Helbidea = b.Helbidea,
        Telefonoa = b.Telefonoa,
        Emaila = b.Emaila,
        Ezabatua = b.Ezabatua
    };
}
