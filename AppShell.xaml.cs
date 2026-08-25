using System.Globalization;
using JpnPath.Core.Localization;
using JPN_Path.Services;
using JPN_Path.Views;

namespace JPN_Path
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            RegisterRoutes();

            ApplyTabTitles();

            // The saved language is loaded after the shell is built, so the titles
            // are reapplied when the culture settles as well as on a later change.
            LocalizationResourceManager.Current.CultureChanged += OnCultureChanged;
        }

        /// <summary>
        /// Detail and modal screens are reached by route rather than by a tab, so they
        /// are registered here instead of appearing in the tab bar.
        /// </summary>
        private static void RegisterRoutes()
        {
            Routing.RegisterRoute(Routes.Onboarding, typeof(OnboardingPage));
            Routing.RegisterRoute(Routes.DocumentDetail, typeof(DocumentDetailPage));
            Routing.RegisterRoute(Routes.GuideDetail, typeof(GuideDetailPage));
            Routing.RegisterRoute(Routes.Phrases, typeof(PhrasesPage));
            Routing.RegisterRoute(Routes.Emergency, typeof(EmergencyPage));
            Routing.RegisterRoute(Routes.Contacts, typeof(ContactsPage));
            Routing.RegisterRoute(Routes.Sources, typeof(SourcesPage));
            Routing.RegisterRoute(Routes.Settings, typeof(SettingsPage));
        }

        private void OnCultureChanged(object? sender, CultureInfo culture)
        {
            // The language can change from a background start up task.
            if (MainThread.IsMainThread)
            {
                ApplyTabTitles();
                return;
            }

            MainThread.BeginInvokeOnMainThread(ApplyTabTitles);
        }

        private void ApplyTabTitles()
        {
            var resources = LocalizationResourceManager.Current;

            HomeTab.Title = resources[LocalizationKeys.Nav_Home];
            ChecklistTab.Title = resources[LocalizationKeys.Nav_Checklist];
            DocumentsTab.Title = resources[LocalizationKeys.Nav_Documents];
            DeadlinesTab.Title = resources[LocalizationKeys.Nav_Deadlines];
            GuideTab.Title = resources[LocalizationKeys.Nav_Guide];
            MoreTab.Title = resources[LocalizationKeys.Nav_More];
        }
    }
}
