using SQLite;

namespace JpnPath.Core.Data;

/// <summary>
/// Owns the single SQLite connection. Repositories depend on this abstraction so
/// that no ViewModel ever sees SQLite implementation details.
/// </summary>
public interface IAppDatabase
{
    /// <summary>Returns the connection, creating and migrating the schema once.</summary>
    Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default);

    string DatabasePath { get; }
}
