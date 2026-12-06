using System.Data;
using NHibernate;
using NHibernate.Linq;
using ISession = NHibernate.ISession;

namespace Jatetxea.Api.Repositories;

/// <summary>
/// NHibernate-ren oinarrizko repository generikoa (Controller -> Repository -> NHibernateHelper patroia).
/// Entitate guztietarako CRUD oinarrizko eragiketak eta saio-irekiera bateratzen ditu.
/// </summary>
public class OinarrizkoRepository<T> where T : class
{
    protected readonly ISessionFactory _sessionFactory;

    public OinarrizkoRepository(ISessionFactory sessionFactory)
    {
        _sessionFactory = sessionFactory;
    }

    public ISession IrekiSaioa() => _sessionFactory.OpenSession();

    public async Task<T?> LortuIdBidezAsync(int id)
    {
        using var session = IrekiSaioa();
        return await session.GetAsync<T>(id);
    }

    public async Task<List<T>> GuztiakLortuAsync()
    {
        using var session = IrekiSaioa();
        return await session.Query<T>().ToListAsync();
    }

    public async Task<T> SortuAsync(T entitatea)
    {
        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);
        await session.SaveAsync(entitatea);
        await tx.CommitAsync();
        return entitatea;
    }

    protected static async Task RollbackSeguruaAsync(ITransaction tx)
    {
        if (tx.IsActive)
            await tx.RollbackAsync();
    }
}
