using System.Data;
using Jatetxea.Api.DTO;
using Jatetxea.Api.Models;
using NHibernate;
using NHibernate.Linq;

namespace Jatetxea.Api.Repositories;

public class BezeroaRepository : OinarrizkoRepository<Bezeroa>
{
    public BezeroaRepository(ISessionFactory sessionFactory) : base(sessionFactory) { }

    public async Task<List<Bezeroa>> LortuGuztiakAsync(bool barneEzabatuak = false)
    {
        using var session = IrekiSaioa();
        var query = session.Query<Bezeroa>();
        if (!barneEzabatuak)
            query = query.Where(b => !b.Ezabatua);

        return await query
            .OrderBy(b => b.Abizena)
            .ThenBy(b => b.Izena)
            .ToListAsync();
    }

    public async Task<bool> EguneratuAsync(int id, BezeroaSortuDto dto)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        var bezeroa = await session.GetAsync<Bezeroa>(id, LockMode.Upgrade);
        if (bezeroa == null || bezeroa.Ezabatua)
        {
            await RollbackSeguruaAsync(tx);
            return false;
        }

        bezeroa.Izena = dto.Izena.Trim();
        bezeroa.Abizena = dto.Abizena.Trim();
        bezeroa.Nif = string.IsNullOrWhiteSpace(dto.Nif) ? null : dto.Nif.Trim();
        bezeroa.Helbidea = string.IsNullOrWhiteSpace(dto.Helbidea) ? null : dto.Helbidea.Trim();
        bezeroa.Telefonoa = dto.Telefonoa.Trim();
        bezeroa.Emaila = dto.Emaila.Trim().ToLower();

        await session.UpdateAsync(bezeroa);
        await tx.CommitAsync();
        return true;
    }

    public async Task<bool> EzabatuAsync(int id, bool hard)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        var bezeroa = await session.GetAsync<Bezeroa>(id, LockMode.Upgrade);
        if (hard)
        {
            if (bezeroa == null)
            {
                await RollbackSeguruaAsync(tx);
                return false;
            }
            await session.DeleteAsync(bezeroa);
        }
        else
        {
            if (bezeroa == null || bezeroa.Ezabatua)
            {
                await RollbackSeguruaAsync(tx);
                return false;
            }
            bezeroa.Ezabatua = true;
            bezeroa.EzabatzeData = DateTime.Now;
            await session.UpdateAsync(bezeroa);
        }

        await tx.CommitAsync();
        return true;
    }
}
