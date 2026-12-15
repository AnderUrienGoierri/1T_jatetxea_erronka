using System.Data;
using Jatetxea.Api.DTO;
using Jatetxea.Api.Models;
using NHibernate;
using NHibernate.Linq;

namespace Jatetxea.Api.Repositories;

public class IritziaRepository : OinarrizkoRepository<Iritzia>
{
    public IritziaRepository(ISessionFactory sessionFactory) : base(sessionFactory) { }

    public async Task<List<Iritzia>> LortuGuztiakAsync(bool barneEzabatuak = false)
    {
        using var session = IrekiSaioa();
        IQueryable<Iritzia> query = session.Query<Iritzia>();
        if (!barneEzabatuak)
            query = query.Where(i => !i.Ezabatua && i.Aktibo);

        return await query
            .Fetch(i => i.Bezeroa)
            .OrderByDescending(i => i.SortzeData)
            .ToListAsync();
    }

    public async Task<BalorazioEstatistikakDTO> LortuEstatistikakAsync()
    {
        using var session = IrekiSaioa();
        var errenkada = await session.CreateSQLQuery(@"
            SELECT guztira_iritziak, bataz_besteko_balorazioa,
                   bost_izarrak, lau_izarrak, hiru_izarrak, bi_izarrak, izar_bat, zero_izar
            FROM v_balorazio_orokorrak
            LIMIT 1;")
            .UniqueResultAsync<object[]>();

        if (errenkada == null)
            return new BalorazioEstatistikakDTO();

        return new BalorazioEstatistikakDTO
        {
            GuztiraIritziak = errenkada[0] == null || errenkada[0] is DBNull ? 0 : Convert.ToInt32(errenkada[0]),
            BatazBestekoBalorazioa = errenkada[1] == null || errenkada[1] is DBNull ? 0 : Convert.ToDecimal(errenkada[1]),
            BostIzarrak = errenkada[2] == null || errenkada[2] is DBNull ? 0 : Convert.ToInt32(errenkada[2]),
            LauIzarrak = errenkada[3] == null || errenkada[3] is DBNull ? 0 : Convert.ToInt32(errenkada[3]),
            HiruIzarrak = errenkada[4] == null || errenkada[4] is DBNull ? 0 : Convert.ToInt32(errenkada[4]),
            BiIzarrak = errenkada[5] == null || errenkada[5] is DBNull ? 0 : Convert.ToInt32(errenkada[5]),
            IzarBat = errenkada[6] == null || errenkada[6] is DBNull ? 0 : Convert.ToInt32(errenkada[6]),
            ZeroIzar = errenkada[7] == null || errenkada[7] is DBNull ? 0 : Convert.ToInt32(errenkada[7])
        };
    }

    public async Task<(IritziaDTO? Emaitza, int StatusCode, string? Errorea)> SortuAsync(IritziaSortuDto dto)
    {
        string tiketNorm = (dto.TiketZenbakia ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(tiketNorm))
            return (null, 400, "Tiket-kodea derrigorrezkoa da iritzia argitaratzeko (adib. TK-20261214-0001).");

        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        // 1. Egiaztatu tiket-kodea benetan ordaindutako salmenta-faktura/tiket bati dagokiola
        var fakturaTiketa = await session.Query<Faktura>()
            .FirstOrDefaultAsync(f => f.TiketZenbakia == tiketNorm && f.Egoera == "Ordaindua" && !f.Ezabatua);

        if (fakturaTiketa == null)
        {
            await RollbackSeguruaAsync(tx);
            return (null, 400, $"'{tiketNorm}' tiket-kodea ez da baliozkoa edo ez dagokio ordaindutako eskaera bati.");
        }

        // 2. Egiaztatu tiket horrekin dagoeneko ez dela iritzirik argitaratu
        bool badagoIritzia = await session.Query<Iritzia>()
            .AnyAsync(i => i.TiketZenbakia == tiketNorm && !i.Ezabatua);

        if (badagoIritzia)
        {
            await RollbackSeguruaAsync(tx);
            return (null, 409, $"'{tiketNorm}' tiket-kodearekin dagoeneko argitaratu da iritzi bat.");
        }

        Bezeroa? bezeroa = null;
        if (dto.BezeroaId.HasValue && dto.BezeroaId.Value > 0)
        {
            bezeroa = await session.GetAsync<Bezeroa>(dto.BezeroaId.Value);
        }
        else if (!string.IsNullOrWhiteSpace(dto.BezeroEmaila))
        {
            string emailNorm = dto.BezeroEmaila.Trim().ToLower();
            bezeroa = await session.Query<Bezeroa>().FirstOrDefaultAsync(b => b.Emaila == emailNorm);
            if (bezeroa == null)
            {
                bezeroa = new Bezeroa
                {
                    Izena = string.IsNullOrWhiteSpace(dto.BezeroIzena) ? "Bezero Anonimoa" : dto.BezeroIzena.Trim(),
                    Abizena = string.IsNullOrWhiteSpace(dto.BezeroAbizena) ? "-" : dto.BezeroAbizena.Trim(),
                    Telefonoa = string.IsNullOrWhiteSpace(dto.BezeroTelefonoa) ? "-" : dto.BezeroTelefonoa.Trim(),
                    Emaila = emailNorm,
                    Ezabatua = false,
                    SortzeData = DateTime.Now
                };
                await session.SaveAsync(bezeroa);
            }
        }

        if (bezeroa == null)
        {
            await RollbackSeguruaAsync(tx);
            return (null, 400, "Bezeroa ezinbestekoa da (bezeroaId edo bezeroEmaila bidali behar da).");
        }

        var iritzia = new Iritzia
        {
            Bezeroa = bezeroa,
            TiketZenbakia = tiketNorm,
            Balorazioa = dto.Balorazioa,
            Testua = dto.Testua,
            Aktibo = true,
            Ezabatua = false,
            SortzeData = DateTime.Now
        };

        await session.SaveAsync(iritzia);
        await tx.CommitAsync();

        var emaitza = new IritziaDTO
        {
            Id = iritzia.Id,
            BezeroaId = bezeroa.Id,
            BezeroIzena = bezeroa.Izena,
            BezeroEmaila = bezeroa.Emaila,
            TiketZenbakia = iritzia.TiketZenbakia,
            Balorazioa = iritzia.Balorazioa,
            Testua = iritzia.Testua,
            SortzeData = iritzia.SortzeData.ToString("yyyy-MM-dd HH:mm:ss")
        };
        return (emaitza, 201, null);
    }

    public async Task<bool> EzabatuAsync(int id, bool hard)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        var iritzia = await session.GetAsync<Iritzia>(id, LockMode.Upgrade);
        if (hard)
        {
            if (iritzia == null)
            {
                await RollbackSeguruaAsync(tx);
                return false;
            }
            await session.DeleteAsync(iritzia);
        }
        else
        {
            if (iritzia == null || iritzia.Ezabatua)
            {
                await RollbackSeguruaAsync(tx);
                return false;
            }
            iritzia.Ezabatua = true;
            iritzia.Aktibo = false;
            iritzia.EzabatzeData = DateTime.Now;
            await session.UpdateAsync(iritzia);
        }

        await tx.CommitAsync();
        return true;
    }
}
