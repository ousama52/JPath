using CommunityToolkit.Maui;
using JpnPath.Core;
using JpnPath.Core.Data;
using JpnPath.Core.Services;
using JPN_Path.Services;
using JPN_Path.ViewModels;
using JPN_Path.Views;
using Microsoft.Extensions.Logging;

namespace JPN_Path
{
    public static class MauiProgram
    {
        /// <summary>The local database file. It never leaves the device.</summary>
        private const string DatabaseFileName = "jpnpath.db3";

        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
            builder.Logging.SetMinimumLevel(LogLevel.Debug);
#else
            builder.Logging.SetMinimumLevel(LogLevel.Information);
#endif

            var databasePath = Path.Combine(FileSystem.AppDataDirectory, DatabaseFileName);

            AddPlatformServices(builder.Services);

            builder.Services.AddJpnPathCore(databasePath);
            AddViewModels(builder.Services);
            AddPages(builder.Services);

            return builder.Build();
        }

        private static void AddPlatformServices(IServiceCollection services)
        {
            services.AddSingleton<IAppNavigation, AppNavigation>();

            // Registered before the core so the localization service picks it up.
            services.AddSingleton<ILanguageCache, LanguageCache>();
            services.AddSingleton<IFileExporter, FileExporter>();

            services.AddSingleton<IPlatformNotifier>(provider =>
                PlatformNotifierFactory.Create(provider.GetRequiredService<ILoggerFactory>()));
        }

        private static void AddViewModels(IServiceCollection services)
        {
            // Every ViewModel is transient. The database is the source of truth and
            // each screen reloads from it when it appears, so there is nothing worth
            // caching in an instance, and a shell rebuild after a language change
            // cannot leave a stale screen behind.
            services.AddTransient<HomeViewModel>();
            services.AddTransient<ChecklistViewModel>();
            services.AddTransient<DocumentsViewModel>();
            services.AddTransient<DeadlinesViewModel>();
            services.AddTransient<GuideViewModel>();
            services.AddTransient<MoreViewModel>();
            services.AddTransient<PhrasesViewModel>();
            services.AddTransient<EmergencyViewModel>();
            services.AddTransient<ContactsViewModel>();
            services.AddTransient<SourcesViewModel>();
            services.AddTransient<SettingsViewModel>();
            services.AddTransient<OnboardingViewModel>();
            services.AddTransient<DocumentDetailViewModel>();
            services.AddTransient<GuideDetailViewModel>();
        }

        private static void AddPages(IServiceCollection services)
        {
            // Pages are transient for the same reason. The shell keeps one instance
            // per tab for as long as that shell lives, and a rebuilt shell gets fresh
            // pages that load their data on appearing.
            services.AddTransient<HomePage>();
            services.AddTransient<ChecklistPage>();
            services.AddTransient<DocumentsPage>();
            services.AddTransient<DeadlinesPage>();
            services.AddTransient<GuidePage>();
            services.AddTransient<MorePage>();
            services.AddTransient<PhrasesPage>();
            services.AddTransient<EmergencyPage>();
            services.AddTransient<ContactsPage>();
            services.AddTransient<SourcesPage>();
            services.AddTransient<SettingsPage>();
            services.AddTransient<OnboardingPage>();
            services.AddTransient<DocumentDetailPage>();
            services.AddTransient<GuideDetailPage>();
        }
    }
}
