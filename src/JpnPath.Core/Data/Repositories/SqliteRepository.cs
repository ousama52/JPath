using System.Linq.Expressions;
using JpnPath.Core.Data;
using SQLite;

namespace JpnPath.Core.Data.Repositories;

/// <summary>
/// Base SQLite repository. Derived repositories add query methods that express
/// domain intent rather than exposing raw SQL.
/// </summary>
public abstract class SqliteRepository<T> : IRepository<T> where T : class, new()
{
    protected SqliteRepository(IAppDatabase database)
    {
        Database = database ?? throw new ArgumentNullException(nameof(database));
    }

    protected IAppDatabase Database { get; }

    protected Task<SQLiteAsyncConnection> ConnectionAsync(CancellationToken cancellationToken) =>
        Database.GetConnectionAsync(cancellationToken);

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var connection = await ConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.Table<T>().ToListAsync().ConfigureAwait(false);
    }

    public async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var connection = await ConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.FindAsync<T>(id).ConfigureAwait(false);
    }

    public async Task<int> InsertAsync(T entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var connection = await ConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.InsertAsync(entity).ConfigureAwait(false);
    }

    public async Task<int> UpdateAsync(T entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var connection = await ConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.UpdateAsync(entity).ConfigureAwait(false);
    }

    public async Task<int> UpsertAsync(T entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var connection = await ConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.InsertOrReplaceAsync(entity).ConfigureAwait(false);
    }

    public async Task<int> DeleteAsync(T entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var connection = await ConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.DeleteAsync(entity).ConfigureAwait(false);
    }

    public async Task<int> DeleteAllAsync(CancellationToken cancellationToken = default)
    {
        var connection = await ConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.DeleteAllAsync<T>().ConfigureAwait(false);
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        var connection = await ConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.Table<T>().CountAsync().ConfigureAwait(false);
    }

    protected async Task<IReadOnlyList<T>> QueryAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken)
    {
        var connection = await ConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.Table<T>().Where(predicate).ToListAsync().ConfigureAwait(false);
    }

    protected async Task<T?> FirstOrDefaultAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken)
    {
        var connection = await ConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.Table<T>().Where(predicate).FirstOrDefaultAsync().ConfigureAwait(false);
    }
}
