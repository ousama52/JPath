using System.Text;
using CommunityToolkit.Maui.Storage;
using Microsoft.Extensions.Logging;

namespace JPN_Path.Services;

/// <summary>
/// Writes an export to a location the user chooses and reads one back. Kept behind
/// an interface so the ViewModels do not depend on a file picker.
/// </summary>
public interface IFileExporter
{
    /// <summary>Saves text and returns the path, or null when the user cancelled.</summary>
    Task<string?> SaveTextAsync(string suggestedFileName, string content, CancellationToken cancellationToken = default);

    /// <summary>Reads text from a file the user picks, or null when cancelled.</summary>
    Task<string?> ReadTextAsync(CancellationToken cancellationToken = default);
}

public sealed class FileExporter : IFileExporter
{
    /// <summary>An export is small. Anything much larger is not one of ours.</summary>
    private const long MaximumImportBytes = 16 * 1024 * 1024;

    private readonly ILogger<FileExporter> _logger;

    public FileExporter(ILogger<FileExporter> logger)
    {
        _logger = logger;
    }

    public async Task<string?> SaveTextAsync(
        string suggestedFileName,
        string content,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content ?? string.Empty));

            var result = await FileSaver.Default
                .SaveAsync(suggestedFileName, stream, cancellationToken)
                .ConfigureAwait(false);

            if (!result.IsSuccessful)
            {
                _logger.LogInformation("The user cancelled the export or it did not complete.");
                return null;
            }

            return result.FilePath;
        }
        catch (Exception exception)
        {
            // The content is personal, so only the failure is logged.
            _logger.LogError(exception, "Saving an export failed.");
            return null;
        }
    }

    public async Task<string?> ReadTextAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var options = new PickOptions
            {
                PickerTitle = "JPN Path backup",
                FileTypes = new FilePickerFileType(
                    new Dictionary<DevicePlatform, IEnumerable<string>>
                    {
                        [DevicePlatform.Android] = ["application/json"],
                        [DevicePlatform.iOS] = ["public.json"],
                        [DevicePlatform.MacCatalyst] = ["public.json"],
                        [DevicePlatform.WinUI] = [".json"]
                    })
            };

            var file = await FilePicker.Default.PickAsync(options).ConfigureAwait(false);

            if (file is null)
            {
                return null;
            }

            await using var stream = await file.OpenReadAsync().ConfigureAwait(false);

            if (stream.CanSeek && stream.Length > MaximumImportBytes)
            {
                _logger.LogWarning("An import file was rejected because it is too large.");
                return null;
            }

            using var reader = new StreamReader(stream, Encoding.UTF8);
            return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Reading an import file failed.");
            return null;
        }
    }
}
