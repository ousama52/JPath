namespace JpnPath.Core.Services;

/// <summary>The outcome of an export or import.</summary>
public sealed record BackupResult
{
    public bool Succeeded { get; init; }

    /// <summary>Localization key describing the failure, when it failed.</summary>
    public string ErrorKey { get; init; } = string.Empty;

    public int RecordsProcessed { get; init; }

    public static BackupResult Ok(int records) => new() { Succeeded = true, RecordsProcessed = records };

    public static BackupResult Failed(string errorKey) => new() { ErrorKey = errorKey };
}

/// <summary>
/// Exports and restores the user data as a single local file, and deletes it on
/// request. Nothing leaves the device: the caller decides where the file goes.
/// </summary>
public interface IBackupService
{
    /// <summary>Serialises the user data. Reference content is not included.</summary>
    Task<string> ExportToJsonAsync(CancellationToken cancellationToken = default);

    Task<BackupResult> ImportFromJsonAsync(string json, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes everything the user created. Official reference data is left in
    /// place so the application still works afterwards.
    /// </summary>
    Task<int> DeleteAllUserDataAsync(CancellationToken cancellationToken = default);
}
