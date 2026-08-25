using JpnPath.Core.Models;

namespace JpnPath.Core.Data;

/// <summary>
/// The authoritative list of tables. Schema changes are deliberate: tables are
/// created if missing and never dropped during normal execution.
/// </summary>
public static class DatabaseSchema
{
    /// <summary>Incremented whenever the shape of the schema changes.</summary>
    public const int CurrentVersion = 1;

    public const string SchemaVersionSettingKey = "schema.version";

    public static readonly Type[] Tables =
    [
        typeof(AppSetting),
        typeof(InformationSource),
        typeof(VisaPathway),
        typeof(Stage),
        typeof(DocumentDefinition),
        typeof(DocumentCondition),
        typeof(ChecklistTemplate),
        typeof(GuideArticle),
        typeof(PhraseEntry),
        typeof(UserProfile),
        typeof(ChecklistItem),
        typeof(UserDocument),
        typeof(Deadline),
        typeof(Appointment),
        typeof(Contact),
        typeof(UserNote),
        typeof(ExpenseEntry),
        typeof(ScheduledNotification)
    ];

    /// <summary>
    /// Tables that hold official reference data. These may be replaced by a
    /// re-seed. User tables are never touched by seeding.
    /// </summary>
    public static readonly Type[] ReferenceTables =
    [
        typeof(InformationSource),
        typeof(VisaPathway),
        typeof(Stage),
        typeof(DocumentDefinition),
        typeof(DocumentCondition),
        typeof(ChecklistTemplate),
        typeof(GuideArticle),
        typeof(PhraseEntry)
    ];

    /// <summary>Tables that hold data the user created. Seeding must never overwrite these.</summary>
    public static readonly Type[] UserTables =
    [
        typeof(UserProfile),
        typeof(ChecklistItem),
        typeof(UserDocument),
        typeof(Deadline),
        typeof(Appointment),
        typeof(Contact),
        typeof(UserNote),
        typeof(ExpenseEntry),
        typeof(ScheduledNotification)
    ];
}
