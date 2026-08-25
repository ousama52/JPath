using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Data.Seed;
using Microsoft.Extensions.Logging;

namespace JpnPath.Core.Data;

/// <summary>
/// Brings the local database to a usable state at start up: create the schema if
/// missing, record the schema version, and install the bundled reference data.
///
/// The database is never dropped here. A destructive reset exists only as an
/// explicit user action in settings.
/// </summary>
public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}

public sealed class DatabaseInitializer : IDatabaseInitializer
{
    private readonly IAppDatabase _database;
    private readonly ISettingsRepository _settings;
    private readonly IDataSeeder _seeder;
    private readonly ILogger<DatabaseInitializer> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _initialized;

    public DatabaseInitializer(
        IAppDatabase database,
        ISettingsRepository settings,
        IDataSeeder seeder,
        ILogger<DatabaseInitializer> logger)
    {
        _database = database;
        _settings = settings;
        _seeder = seeder;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (_initialized)
            {
                return;
            }

            // Creates the schema on first use.
            await _database.GetConnectionAsync(cancellationToken).ConfigureAwait(false);

            var storedVersion = await _settings
                .GetAsync(DatabaseSchema.SchemaVersionSettingKey, cancellationToken)
                .ConfigureAwait(false);

            if (!int.TryParse(storedVersion, out var version))
            {
                version = 0;
            }

            if (version > DatabaseSchema.CurrentVersion)
            {
                // A newer build has already touched this database. Refuse to guess.
                throw new InvalidOperationException(
                    $"The local data was created by a newer version of the application (schema {version}).");
            }

            if (version < DatabaseSchema.CurrentVersion)
            {
                _logger.LogInformation(
                    "Upgrading local schema from version {From} to {To}.",
                    version,
                    DatabaseSchema.CurrentVersion);

                await _settings.SetAsync(
                    DatabaseSchema.SchemaVersionSettingKey,
                    DatabaseSchema.CurrentVersion.ToString(),
                    cancellationToken).ConfigureAwait(false);
            }

            await _seeder.SeedAsync(cancellationToken).ConfigureAwait(false);

            _initialized = true;
        }
        finally
        {
            _gate.Release();
        }
    }
}
