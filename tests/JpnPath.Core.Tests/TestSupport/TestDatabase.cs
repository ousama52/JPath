using JpnPath.Core.Data;
using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Data.Seed;
using JpnPath.Core.Domain.Requirements;
using JpnPath.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace JpnPath.Core.Tests.TestSupport;

/// <summary>
/// A real SQLite database in a temporary file, seeded with the bundled reference
/// data. Using the real database rather than a stub is what makes these tests
/// exercise the queries and the seeding as well as the rules.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private readonly string _path;

    private TestDatabase(string path, AppDatabase database, TestClock clock)
    {
        _path = path;
        Database = database;
        Clock = clock;

        Settings = new SettingsRepository(database);
        Sources = new SourceRepository(database);
        Pathways = new PathwayRepository(database);
        Stages = new StageRepository(database);
        Definitions = new DocumentDefinitionRepository(database);
        Conditions = new DocumentConditionRepository(database);
        Templates = new ChecklistTemplateRepository(database);
        Guides = new GuideRepository(database);
        Phrases = new PhraseRepository(database);

        Profiles = new UserProfileRepository(database);
        ChecklistItems = new ChecklistRepository(database);
        UserDocuments = new UserDocumentRepository(database);
        Deadlines = new DeadlineRepository(database);
        Appointments = new AppointmentRepository(database);
        Contacts = new ContactRepository(database);
        Notes = new NoteRepository(database);
        Expenses = new ExpenseRepository(database);
        ScheduledNotifications = new ScheduledNotificationRepository(database);

        Evaluator = new RequirementEvaluator();
        Localization = new LocalizationService(Settings);
    }

    public AppDatabase Database { get; }

    public TestClock Clock { get; }

    public ISettingsRepository Settings { get; }

    public ISourceRepository Sources { get; }

    public IPathwayRepository Pathways { get; }

    public IStageRepository Stages { get; }

    public IDocumentDefinitionRepository Definitions { get; }

    public IDocumentConditionRepository Conditions { get; }

    public IChecklistTemplateRepository Templates { get; }

    public IGuideRepository Guides { get; }

    public IPhraseRepository Phrases { get; }

    public IUserProfileRepository Profiles { get; }

    public IChecklistRepository ChecklistItems { get; }

    public IUserDocumentRepository UserDocuments { get; }

    public IDeadlineRepository Deadlines { get; }

    public IAppointmentRepository Appointments { get; }

    public IContactRepository Contacts { get; }

    public INoteRepository Notes { get; }

    public IExpenseRepository Expenses { get; }

    public IScheduledNotificationRepository ScheduledNotifications { get; }

    public IRequirementEvaluator Evaluator { get; }

    public ILocalizationService Localization { get; }

    public static async Task<TestDatabase> CreateAsync(TestClock? clock = null)
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "jpnpath-tests",
            Guid.NewGuid().ToString("N") + ".db3");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var database = new AppDatabase(path, NullLogger<AppDatabase>.Instance);
        var instance = new TestDatabase(path, database, clock ?? new TestClock());

        await database.GetConnectionAsync().ConfigureAwait(false);

        return instance;
    }

    /// <summary>Installs the bundled reference data, exactly as the app does at start up.</summary>
    public async Task<SeedResult> SeedAsync()
    {
        var seeder = new DataSeeder(
            Sources,
            Pathways,
            Stages,
            Definitions,
            Conditions,
            Templates,
            Guides,
            Phrases,
            NullLogger<DataSeeder>.Instance);

        return await seeder.SeedAsync().ConfigureAwait(false);
    }

    public RequirementService CreateRequirementService() =>
        new(Definitions, Conditions, UserDocuments, Sources, Stages, Evaluator, Clock);

    public ChecklistService CreateChecklistService() =>
        new(
            Templates,
            ChecklistItems,
            Conditions,
            Stages,
            Sources,
            Evaluator,
            Clock,
            NullLogger<ChecklistService>.Instance);

    public DocumentService CreateDocumentService() =>
        new(
            UserDocuments,
            Definitions,
            CreateRequirementService(),
            Clock,
            NullLogger<DocumentService>.Instance);

    public DeadlineService CreateDeadlineService() =>
        new(
            Deadlines,
            CreateRequirementService(),
            Localization,
            Clock,
            NullLogger<DeadlineService>.Instance);

    public DashboardService CreateDashboardService() =>
        new(
            ChecklistItems,
            CreateRequirementService(),
            CreateDocumentService(),
            CreateDeadlineService(),
            Appointments,
            Localization,
            Clock);

    public async ValueTask DisposeAsync()
    {
        await Database.DisposeAsync().ConfigureAwait(false);

        try
        {
            if (File.Exists(_path))
            {
                File.Delete(_path);
            }
        }
        catch (IOException)
        {
            // A leftover temporary file is not worth failing a test run over.
        }
    }
}
