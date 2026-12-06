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

    public async Task<IritziaDTO?> SortuAsync(IritziaSortuDto dto)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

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
            return null;
        }

        var iritzia = new Iritzia
        {
            Bezeroa = bezeroa,
            Balorazioa = dto.Balorazioa,
            Testua = dto.Testua,
            Aktibo = true,
            Ezabatua = false,
            SortzeData = DateTime.Now
        };

        await session.SaveAsync(iritzia);
        await tx.CommitAsync();

        return new IritziaDTO
        {
            Id = iritzia.Id,
            BezeroaId = bezeroa.Id,
            BezeroIzena = bezeroa.Izena,
            BezeroEmaila = bezeroa.Emaila,
            Balorazioa = iritzia.Balorazioa,
            Testua = iritzia.Testua,
            SortzeData = iritzia.SortzeData.ToString("yyyy-MM-dd HH:mm:ss")
        };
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
