namespace JpnPath.Core.Data.Seed;

/// <summary>
/// Installs and refreshes the bundled official reference data.
/// User created rows are never written to by seeding.
/// </summary>
public interface IDataSeeder
{
    Task<SeedResult> SeedAsync(CancellationToken cancellationToken = default);
}

/// <summary>What a seeding run changed. Useful for diagnostics and tests.</summary>
public sealed record SeedResult
{
    public int SourcesWritten { get; init; }

    public int PathwaysWritten { get; init; }

    public int StagesWritten { get; init; }

    public int DocumentsWritten { get; init; }

    public int ConditionsWritten { get; init; }

    public int TemplatesWritten { get; init; }

    public int GuidesWritten { get; init; }

    public int PhrasesWritten { get; init; }

    public int Total =>
        SourcesWritten + PathwaysWritten + StagesWritten + DocumentsWritten +
        ConditionsWritten + TemplatesWritten + GuidesWritten + PhrasesWritten;
}
