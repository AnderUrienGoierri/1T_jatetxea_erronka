using System.Data;
using Jatetxea.Api.Models;
using NHibernate;
using NHibernate.Linq;

namespace Jatetxea.Api.Repositories;

public class FakturaRepository : OinarrizkoRepository<Faktura>
{
    public FakturaRepository(ISessionFactory sessionFactory) : base(sessionFactory) { }

    public async Task<List<Faktura>> LortuGuztiakAsync(string? mota = null, string? egoera = null, bool barneEzabatuak = false)
    {
        using var session = IrekiSaioa();
        var query = session.Query<Faktura>();

        if (!barneEzabatuak) query = query.Where(f => !f.Ezabatua);
        if (!string.IsNullOrWhiteSpace(mota)) query = query.Where(f => f.Mota == mota);
        if (!string.IsNullOrWhiteSpace(egoera)) query = query.Where(f => f.Egoera == egoera);

        return await query
            .Fetch(f => f.Bezeroa)
            .Fetch(f => f.HornitzaileaEntitatea)
            .OrderByDescending(f => f.Data)
            .ThenByDescending(f => f.Id)
            .ToListAsync();
    }

    public new async Task<Faktura?> LortuIdBidezAsync(int id)
    {
        using var session = IrekiSaioa();
        return await session.Query<Faktura>()
            .Fetch(f => f.Bezeroa)
            .Fetch(f => f.HornitzaileaEntitatea)
            .FirstOrDefaultAsync(f => f.Id == id);
    }

    public async Task<List<Faktura>> LortuAktiboakAsync()
    {
        using var session = IrekiSaioa();
        return await session.Query<Faktura>()
            .Where(f => !f.Ezabatua && f.Egoera != "Ezeztatua")
            .ToListAsync();
    }

    public async Task<Faktura> SortuFakturaAsync(
        Faktura faktura,
        int? eskaeraId,
        int? hornitzaileaId = null,
        int? bezeroaId = null,
        string? bezeroNif = null,
        string? bezeroIzena = null,
        string? bezeroHelbidea = null)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        if (eskaeraId.HasValue)
            faktura.Eskaera = await session.GetAsync<Eskaera>(eskaeraId.Value);

        if (hornitzaileaId.HasValue)
            faktura.HornitzaileaEntitatea = await session.GetAsync<Hornitzailea>(hornitzaileaId.Value);

        Bezeroa? bezeroa = null;
        if (bezeroaId.HasValue && bezeroaId.Value > 0)
        {
            bezeroa = await session.GetAsync<Bezeroa>(bezeroaId.Value);
        }
        else if (!string.IsNullOrWhiteSpace(bezeroNif) ||
                 (!string.IsNullOrWhiteSpace(bezeroIzena) && !bezeroIzena.Trim().Equals("Bezero Arrunta", StringComparison.OrdinalIgnoreCase)))
        {
            string? nifNorm = string.IsNullOrWhiteSpace(bezeroNif) ? null : bezeroNif.Trim().ToUpperInvariant();
            string izenaNorm = string.IsNullOrWhiteSpace(bezeroIzena) ? "Bezeroa" : bezeroIzena.Trim();

            if (nifNorm != null)
                bezeroa = await session.Query<Bezeroa>().FirstOrDefaultAsync(b => b.Nif == nifNorm && !b.Ezabatua);

            if (bezeroa == null)
            {
                bezeroa = new Bezeroa
                {
                    Izena = izenaNorm.Length > 80 ? izenaNorm[..80] : izenaNorm,
                    Abizena = "-",
                    Nif = nifNorm,
                    Helbidea = string.IsNullOrWhiteSpace(bezeroHelbidea) ? null : bezeroHelbidea.Trim(),
                    Telefonoa = "-",
                    Emaila = $"bezeroa_{Guid.NewGuid():N}@faktura.local",
                    Ezabatua = false,
                    SortzeData = DateTime.Now
                };
                await session.SaveAsync(bezeroa);
            }
        }

        faktura.Bezeroa = bezeroa;

        await session.SaveAsync(faktura);
        await tx.CommitAsync();
        return faktura;
    }

    public async Task<bool> EguneratuEgoeraAsync(int id, string egoera)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        var faktura = await session.GetAsync<Faktura>(id, LockMode.Upgrade);
        if (faktura == null || faktura.Ezabatua)
        {
            await RollbackSeguruaAsync(tx);
            return false;
        }

        faktura.Egoera = egoera;
        await session.UpdateAsync(faktura);
        await tx.CommitAsync();
        return true;
    }

    public async Task<bool> EzabatuAsync(int id, bool hard)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        var faktura = await session.GetAsync<Faktura>(id, LockMode.Upgrade);
        if (faktura == null)
        {
            await RollbackSeguruaAsync(tx);
            return false;
        }

        if (hard)
        {
            await session.DeleteAsync(faktura);
        }
        else
        {
            faktura.Ezabatua = true;
            faktura.EzabatzeData = DateTime.Now;
            await session.UpdateAsync(faktura);
        }

        await tx.CommitAsync();
        return true;
    }
}
