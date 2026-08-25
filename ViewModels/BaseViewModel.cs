using CommunityToolkit.Mvvm.ComponentModel;
using JpnPath.Core.Localization;
using JpnPath.Core.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path.ViewModels;

/// <summary>
/// Shared plumbing for the ViewModels: busy state, a user-facing error message and
/// a guarded way to run an operation so an exception becomes a readable message
/// rather than a crash or a silently swallowed failure.
/// </summary>
public abstract partial class BaseViewModel : ObservableObject
{
    protected BaseViewModel(ILocalizationService localization, ILogger logger)
    {
        Localization = localization ?? throw new ArgumentNullException(nameof(localization));
        Logger = logger ?? throw new ArgumentNullException(nameof(logger));

        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;
    }

    protected ILocalizationService Localization { get; }

    protected ILogger Logger { get; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>Message shown to the user. Empty when there is nothing wrong.</summary>
    [ObservableProperty]
    public partial string ErrorMessage { get; set; }

    /// <summary>Confirmation shown after a successful action. Empty otherwise.</summary>
    [ObservableProperty]
    public partial string StatusMessage { get; set; }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);

    /// <summary>Whether the screen has finished its first load.</summary>
    [ObservableProperty]
    public partial bool IsLoaded { get; set; }

    /// <summary>Called by the page when it appears. Override to load data.</summary>
    public virtual Task OnAppearingAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    protected string Text(string key) => Localization.Get(key);

    protected void ClearMessages()
    {
        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;
    }

    /// <summary>
    /// Runs an operation with the busy flag set, turning a failure into a message
    /// the user can act on while the details go to the log.
    /// </summary>
    protected async Task<bool> RunGuardedAsync(
        Func<Task> operation,
        string userErrorKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        if (IsBusy)
        {
            return false;
        }

        IsBusy = true;
        ClearMessages();

        try
        {
            await operation().ConfigureAwait(true);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Navigating away mid-load is not an error worth showing.
            return false;
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "An operation failed in {ViewModel}.", GetType().Name);
            ErrorMessage = Text(userErrorKey);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    protected void ShowValidationErrors(ValidationResult validation)
    {
        ArgumentNullException.ThrowIfNull(validation);

        ErrorMessage = validation.IsValid
            ? string.Empty
            : string.Join(Environment.NewLine, validation.Errors.Select(Text));
    }

    /// <summary>
    /// Called when the busy or loaded flags change. Screens that show an "empty"
    /// message override this to re-evaluate it, so the message is never shown while
    /// the data is still on its way.
    /// </summary>
    protected virtual void OnLoadStateChanged()
    {
    }

    partial void OnIsBusyChanged(bool value) => OnLoadStateChanged();

    partial void OnIsLoadedChanged(bool value) => OnLoadStateChanged();

    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));

    partial void OnStatusMessageChanged(string value) => OnPropertyChanged(nameof(HasStatus));
}
