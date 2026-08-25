using JpnPath.Core.Data;
using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Data.Seed;
using JpnPath.Core.Domain.Requirements;
using JpnPath.Core.Localization;
using JpnPath.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace JpnPath.Core;

/// <summary>
/// Registers the data and application layers. The host supplies the database path
/// and the platform notifier, which is all that differs between platforms.
/// </summary>
public static class CoreServiceRegistration
{
    public static IServiceCollection AddJpnPathCore(
        this IServiceCollection services,
        string databasePath)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (string.IsNullOrWhiteSpace(databasePath))
        {
            throw new ArgumentException("A database path is required.", nameof(databasePath));
        }

        services.AddSingleton<IAppDatabase>(provider =>
            new AppDatabase(databasePath, provider.GetRequiredService<ILogger<AppDatabase>>()));

        services.AddSingleton(LocalizationResourceManager.Current);
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IRequirementEvaluator, RequirementEvaluator>();

        AddRepositories(services);
        AddApplicationServices(services);

        return services;
    }

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddSingleton<ISettingsRepository, SettingsRepository>();
        services.AddSingleton<ISourceRepository, SourceRepository>();
        services.AddSingleton<IPathwayRepository, PathwayRepository>();
        services.AddSingleton<IStageRepository, StageRepository>();
        services.AddSingleton<IDocumentDefinitionRepository, DocumentDefinitionRepository>();
        services.AddSingleton<IDocumentConditionRepository, DocumentConditionRepository>();
        services.AddSingleton<IChecklistTemplateRepository, ChecklistTemplateRepository>();
        services.AddSingleton<IGuideRepository, GuideRepository>();
        services.AddSingleton<IPhraseRepository, PhraseRepository>();

        services.AddSingleton<IUserProfileRepository, UserProfileRepository>();
        services.AddSingleton<IChecklistRepository, ChecklistRepository>();
        services.AddSingleton<IUserDocumentRepository, UserDocumentRepository>();
        services.AddSingleton<IDeadlineRepository, DeadlineRepository>();
        services.AddSingleton<IAppointmentRepository, AppointmentRepository>();
        services.AddSingleton<IContactRepository, ContactRepository>();
        services.AddSingleton<INoteRepository, NoteRepository>();
        services.AddSingleton<IExpenseRepository, ExpenseRepository>();
        services.AddSingleton<IScheduledNotificationRepository, ScheduledNotificationRepository>();
    }

    private static void AddApplicationServices(IServiceCollection services)
    {
        services.AddSingleton<IDataSeeder, DataSeeder>();
        services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();

        services.AddSingleton<ILocalizationService>(provider => new LocalizationService(
            provider.GetRequiredService<Data.Repositories.ISettingsRepository>(),
            provider.GetRequiredService<LocalizationResourceManager>(),
            provider.GetService<ILanguageCache>()));
        services.AddSingleton<IRequirementService, RequirementService>();
        services.AddSingleton<IChecklistService, ChecklistService>();
        services.AddSingleton<IDocumentService, DocumentService>();
        services.AddSingleton<IDeadlineService, DeadlineService>();
        services.AddSingleton<IAppointmentService, AppointmentService>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<IUserProfileService, UserProfileService>();
        services.AddSingleton<IDashboardService, DashboardService>();
        services.AddSingleton<IGuideService, GuideService>();
        services.AddSingleton<IPhraseService, PhraseService>();
        services.AddSingleton<ISourceService, SourceService>();
        services.AddSingleton<IContactService, ContactService>();
        services.AddSingleton<IBackupService, BackupService>();
    }
}
