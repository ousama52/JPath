using Microsoft.Extensions.Logging;
using SQLite;

namespace JpnPath.Core.Data;

/// <summary>
/// The SQLite connection holder. The database is local, works with no network,
/// and is created once per process.
/// </summary>
public sealed class AppDatabase : IAppDatabase, IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ILogger<AppDatabase> _logger;
    private SQLiteAsyncConnection? _connection;

    public AppDatabase(string databasePath, ILogger<AppDatabase> logger)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            throw new ArgumentException("A database path is required.", nameof(databasePath));
        }

        DatabasePath = databasePath;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public string DatabasePath { get; }

    public async Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (_connection is not null)
        {
            return _connection;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (_connection is not null)
            {
                return _connection;
            }

            var flags =
                SQLiteOpenFlags.ReadWrite |
                SQLiteOpenFlags.Create |
                SQLiteOpenFlags.SharedCache |
                SQLiteOpenFlags.FullMutex;

            var connection = new SQLiteAsyncConnection(DatabasePath, flags);

            await connection.ExecuteAsync("PRAGMA foreign_keys = ON;").ConfigureAwait(false);
            await connection.CreateTablesAsync(CreateFlags.None, DatabaseSchema.Tables).ConfigureAwait(false);

            _connection = connection;

            // The path is intentionally not logged: it can reveal the user profile name.
            _logger.LogInformation(
                "Local database ready. Tables: {TableCount}.",
                DatabaseSchema.Tables.Length);

            return _connection;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync().ConfigureAwait(false);
            _connection = null;
        }

        _gate.Dispose();
    }
}
