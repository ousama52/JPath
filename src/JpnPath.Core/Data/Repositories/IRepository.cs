namespace JpnPath.Core.Data.Repositories;

/// <summary>
/// Common persistence operations. Repositories hide SQLite entirely so services
/// and ViewModels never execute SQL.
/// </summary>
public interface IRepository<T> where T : class, new()
{
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<int> InsertAsync(T entity, CancellationToken cancellationToken = default);

    Task<int> UpdateAsync(T entity, CancellationToken cancellationToken = default);

    Task<int> UpsertAsync(T entity, CancellationToken cancellationToken = default);

    Task<int> DeleteAsync(T entity, CancellationToken cancellationToken = default);

    Task<int> DeleteAllAsync(CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);
}
