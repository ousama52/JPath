using Microsoft.Extensions.Logging;

namespace JPN_Path.Services;

/// <summary>
/// Shell based navigation plus the small number of platform calls the app makes.
/// Failures are logged and reported rather than thrown at the user.
/// </summary>
public sealed class AppNavigation : IAppNavigation
{
    private readonly ILogger<AppNavigation> _logger;

    public AppNavigation(ILogger<AppNavigation> logger)
    {
        _logger = logger;
    }

    public Task GoToOnboardingAsync() => GoToAsync(Routes.Onboarding);

    public Task GoToHomeAsync() => GoToAsync("//" + Routes.Home);

    public Task GoToChecklistAsync() => GoToAsync("//" + Routes.Checklist);

    public Task GoToDocumentsAsync() => GoToAsync("//" + Routes.Documents);

    public Task GoToDocumentDetailAsync(int documentDefinitionId) =>
        GoToAsync($"{Routes.DocumentDetail}?documentDefinitionId={documentDefinitionId}");

    public Task GoToDeadlinesAsync() => GoToAsync("//" + Routes.Deadlines);

    public Task GoToAppointmentsAsync() => GoToAsync(Routes.Appointments);

    public Task GoToGuideAsync() => GoToAsync("//" + Routes.Guide);

    public Task GoToGuideDetailAsync(int articleId) =>
        GoToAsync($"{Routes.GuideDetail}?articleId={articleId}");

    public Task GoToRouteAsync(string route) => GoToAsync(route);

    public Task RestartShellAsync()
    {
        var window = Application.Current?.Windows.FirstOrDefault();

        if (window is null)
        {
            return Task.CompletedTask;
        }

        try
        {
            // A fresh shell picks up the current language for every tab, including
            // the ones the user has not opened yet.
            window.Page = new AppShell();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Rebuilding the shell failed.");
        }

        return Task.CompletedTask;
    }

    public async Task GoBackAsync()
    {
        if (Shell.Current is null)
        {
            return;
        }

        await Shell.Current.GoToAsync("..").ConfigureAwait(true);
    }

    public async Task<bool> OpenUrlAsync(string url)
    {
        if (string.IsNullOrWhiteSpace(url)
            || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            _logger.LogWarning("Refused to open a source that is not an http or https address.");
            return false;
        }

        try
        {
            await Launcher.Default.OpenAsync(uri).ConfigureAwait(true);
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Opening an official source failed.");
            return false;
        }
    }

    public Task<bool> DialAsync(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return Task.FromResult(false);
        }

        try
        {
            if (!PhoneDialer.Default.IsSupported)
            {
                return Task.FromResult(false);
            }

            PhoneDialer.Default.Open(phoneNumber);
            return Task.FromResult(true);
        }
        catch (Exception exception)
        {
            // The number itself is not logged: it can be a personal contact.
            _logger.LogError(exception, "Opening the dialler failed.");
            return Task.FromResult(false);
        }
    }

    public async Task<bool> ComposeEmailAsync(string address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return false;
        }

        try
        {
            if (!Email.Default.IsComposeSupported)
            {
                return false;
            }

            await Email.Default
                .ComposeAsync(new EmailMessage { To = [address] })
                .ConfigureAwait(true);

            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Composing an email failed.");
            return false;
        }
    }

    public async Task<bool> ConfirmAsync(string title, string message, string accept, string cancel)
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page;

        if (page is null)
        {
            return false;
        }

        return await page.DisplayAlertAsync(title, message, accept, cancel).ConfigureAwait(true);
    }

    public async Task AlertAsync(string title, string message, string dismiss)
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page;

        if (page is null)
        {
            return;
        }

        await page.DisplayAlertAsync(title, message, dismiss).ConfigureAwait(true);
    }

    private async Task GoToAsync(string route)
    {
        if (Shell.Current is null)
        {
            _logger.LogWarning("Navigation to {Route} was requested before the shell was ready.", route);
            return;
        }

        try
        {
            await Shell.Current.GoToAsync(route).ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Navigation to {Route} failed.", route);
        }
    }
}

/// <summary>Shell route names, kept in one place rather than as literals in code.</summary>
public static class Routes
{
    public const string Home = "home";
    public const string Checklist = "checklist";
    public const string Documents = "documents";
    public const string DocumentDetail = "documentDetail";
    public const string Deadlines = "deadlines";
    public const string Appointments = "appointments";
    public const string Guide = "guide";
    public const string GuideDetail = "guideDetail";
    public const string Phrases = "phrases";
    public const string Emergency = "emergency";
    public const string Contacts = "contacts";
    public const string Sources = "sources";
    public const string Settings = "settings";
    public const string Onboarding = "onboarding";
}
