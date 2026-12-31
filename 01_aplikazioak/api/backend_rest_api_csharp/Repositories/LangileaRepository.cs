using System.Data;
using Jatetxea.Api.DTO;
using Jatetxea.Api.Helpers;
using Jatetxea.Api.Models;
using NHibernate;
using NHibernate.Linq;

namespace Jatetxea.Api.Repositories;

public class LangileaRepository : OinarrizkoRepository<Langilea>
{
    public LangileaRepository(ISessionFactory sessionFactory) : base(sessionFactory) { }

    /// <summary>
    /// NHibernate bidez ezabatu gabeko (edo guztiak) langileak izenaren arabera ordenatuta itzultzen ditu.
    /// </summary>
    public async Task<List<Langilea>> LortuGuztiakAsync(bool barneEzabatuak = false)
    {
        using var session = IrekiSaioa();
        var query = session.Query<Langilea>();
        if (!barneEzabatuak)
            query = query.Where(l => !l.Ezabatua);

        return await query
            .OrderBy(l => l.Izena)
            .ToListAsync();
    }

    /// <summary>
    /// Login egiaztapenerako langilea MySQL-en bilatzen du erabiltzaile-izenaren edo IDaren bidez,
    /// ezabatuta ez daudenen artean (NHibernate LINQ kontsulta).
    /// </summary>
    public async Task<Langilea?> BilatuLoginAsync(string erabiltzailea, int posibleId)
    {
        using var session = IrekiSaioa();
        return await session.Query<Langilea>()
            .FirstOrDefaultAsync(l => !l.Ezabatua && (l.Erabiltzailea == erabiltzailea || l.Id == posibleId));
    }

    /// <summary>
    /// Testu lauan gordetako PIN/pasahitza BCrypt hash berrira eguneratzen du
    /// NHibernate transakzio baten barruan (migrazio automatikoa login-ean).
    /// </summary>
    public async Task EguneratuHashAsync(int id, string hashBerria)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);
        var langilea = await session.GetAsync<Langilea>(id);
        if (langilea != null)
        {
            langilea.PasahitzaHash = hashBerria;
            await session.UpdateAsync(langilea);
            await tx.CommitAsync();
        }
    }

    public async Task<bool> EguneratuAsync(int id, LangileaEguneratuDto dto, string? hashedPin)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        var langilea = await session.GetAsync<Langilea>(id, LockMode.Upgrade);
        if (langilea == null || langilea.Ezabatua)
        {
            await RollbackSeguruaAsync(tx);
            return false;
        }

        langilea.Erabiltzailea = dto.Erabiltzailea.Trim();
        langilea.Izena = dto.Izena.Trim();
        langilea.Abizena = dto.Abizena.Trim();
        langilea.NanDni = dto.NanDni.Trim();
        langilea.Emaila = dto.Emaila.Trim();
        langilea.Rola = dto.Rola;
        if (hashedPin != null)
            langilea.PasahitzaHash = hashedPin;
        if (dto.TxataAktibo.HasValue)
            langilea.TxataAktibo = dto.TxataAktibo.Value;
        if (dto.Aktibo.HasValue)
            langilea.Aktibo = dto.Aktibo.Value;

        await session.UpdateAsync(langilea);
        await tx.CommitAsync();
        return true;
    }

    public async Task<bool> EguneratuTxataAsync(int id, bool txataAktibo)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        var langilea = await session.GetAsync<Langilea>(id, LockMode.Upgrade);
        if (langilea == null || langilea.Ezabatua)
        {
            await RollbackSeguruaAsync(tx);
            return false;
        }

        langilea.TxataAktibo = txataAktibo;
        await session.UpdateAsync(langilea);
        await tx.CommitAsync();
        return true;
    }

    public async Task<bool> EguneratuAktiboAsync(int id, bool aktibo)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        var langilea = await session.GetAsync<Langilea>(id, LockMode.Upgrade);
        if (langilea == null || langilea.Ezabatua)
        {
            await RollbackSeguruaAsync(tx);
            return false;
        }

        langilea.Aktibo = aktibo;
        await session.UpdateAsync(langilea);
        await tx.CommitAsync();
        return true;
    }

    public async Task<bool> DesaktibatuAsync(int id)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        var langilea = await session.GetAsync<Langilea>(id, LockMode.Upgrade);
        if (langilea == null || langilea.Ezabatua)
        {
            await RollbackSeguruaAsync(tx);
            return false;
        }

        langilea.Aktibo = false;
        langilea.Ezabatua = true;
        langilea.EzabatzeData = DateTime.Now;
        await session.UpdateAsync(langilea);
        await tx.CommitAsync();
        return true;
    }

    public async Task<int> MigratuHashakAsync()
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        var langileak = await session.Query<Langilea>().ToListAsync();
        int eguneratuak = 0;

        foreach (var l in langileak)
        {
            if (!string.IsNullOrWhiteSpace(l.PasahitzaHash) && !SegurtasunHelper.IsBcryptHash(l.PasahitzaHash))
            {
                l.PasahitzaHash = SegurtasunHelper.HashPin(l.PasahitzaHash);
                await session.UpdateAsync(l);
                eguneratuak++;
            }
        }

        await tx.CommitAsync();
        return eguneratuak;
    }
}
