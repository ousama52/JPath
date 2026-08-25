using JpnPath.Core.Data;
using JpnPath.Core.Localization;
using JpnPath.Core.Services;
using Microsoft.Extensions.Logging;

namespace JPN_Path
{
    public partial class App : Application
    {
        private readonly IDatabaseInitializer _initializer;
        private readonly ILocalizationService _localization;
        private readonly INotificationService _notifications;
        private readonly IPlatformNotifier _platformNotifier;
        private readonly ILogger<App> _logger;

        public App(
            IDatabaseInitializer initializer,
            ILocalizationService localization,
            INotificationService notifications,
            IPlatformNotifier platformNotifier,
            ILanguageCache languageCache,
            ILogger<App> logger)
        {
            _initializer = initializer;
            _localization = localization;
            _notifications = notifications;
            _platformNotifier = platformNotifier;
            _logger = logger;

            // The language is applied before any UI exists. The shell caches the
            // title of every tab it creates, so choosing the language after the
            // shell is built leaves the navigation in the previous language while
            // the pages are in the new one.
            if (languageCache.Read() is { } language)
            {
                LocalizationResourceManager.Current.SetLanguage(language);
            }

            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(new AppShell())
            {
                Title = "JPN Path"
            };

            // Start up work runs after the window exists so a failure can be shown
            // rather than crashing before there is anything to show it on.
            window.Created += OnWindowCreated;

            return window;
        }

        private void OnWindowCreated(object? sender, EventArgs e)
        {
            if (sender is Window window)
            {
                window.Created -= OnWindowCreated;
            }

            // Fire and forget is deliberate here: the shell is already usable, and
            // any failure is logged and surfaced by the first screen that loads.
            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            try
            {
                await _initializer.InitializeAsync().ConfigureAwait(false);

                // The database is the record of the choice. Normally this agrees with
                // what was applied above; it differs only after a restore.
                await _localization.LoadSavedLanguageAsync().ConfigureAwait(false);

                if (_platformNotifier.IsSupported)
                {
                    await _platformNotifier.RequestPermissionAsync().ConfigureAwait(false);
                }

                await _notifications.RescheduleAllAsync().ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Start up did not complete.");
            }
        }
    }
}
