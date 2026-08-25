namespace JPN_Path.Services;

/// <summary>
/// Navigation and platform interaction, behind an interface so ViewModels stay
/// testable and free of Shell and Launcher calls.
/// </summary>
public interface IAppNavigation
{
    Task GoToOnboardingAsync();

    Task GoToHomeAsync();

    Task GoToChecklistAsync();

    Task GoToDocumentsAsync();

    Task GoToDocumentDetailAsync(int documentDefinitionId);

    Task GoToDeadlinesAsync();

    Task GoToAppointmentsAsync();

    Task GoToGuideAsync();

    Task GoToGuideDetailAsync(int articleId);

    /// <summary>Navigates to a registered route. Use the constants in <see cref="Routes"/>.</summary>
    Task GoToRouteAsync(string route);

    Task GoBackAsync();

    /// <summary>
    /// Rebuilds the shell and returns to the home tab. Needed after the language
    /// changes, because the platform caches the title of every tab it has already
    /// created and will not re-read it.
    /// </summary>
    Task RestartShellAsync();

    /// <summary>Opens an official source in the browser. Returns false if it could not open.</summary>
    Task<bool> OpenUrlAsync(string url);

    Task<bool> DialAsync(string phoneNumber);

    Task<bool> ComposeEmailAsync(string address);

    Task<bool> ConfirmAsync(string title, string message, string accept, string cancel);

    Task AlertAsync(string title, string message, string dismiss);
}
