using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Services;

/// <summary>Progress across the whole journey and within the current stage.</summary>
public sealed record ProgressSummary
{
    public int MandatoryTotal { get; init; }

    public int MandatoryCompleted { get; init; }

    public int AllTotal { get; init; }

    public int AllCompleted { get; init; }

    /// <summary>
    /// Progress is measured against the tasks that actually apply and are
    /// mandatory. Counting optional suggestions would let the number drift.
    /// </summary>
    public double MandatoryFraction =>
        MandatoryTotal == 0 ? 0d : (double)MandatoryCompleted / MandatoryTotal;

    public int MandatoryPercent => (int)Math.Round(MandatoryFraction * 100d, MidpointRounding.AwayFromZero);

    public int CurrentStageOutstanding { get; init; }
}

/// <summary>One recommended action, ordered by how much it is blocking.</summary>
public sealed record NextStep
{
    public required string TitleKey { get; init; }

    public string DescriptionKey { get; init; } = string.Empty;

    public RequirementLevel Level { get; init; } = RequirementLevel.Recommended;

    public int? ChecklistItemId { get; init; }

    public int? DocumentDefinitionId { get; init; }

    public PreparationPhase Phase { get; init; } = PreparationPhase.Unknown;
}

/// <summary>Something that needs attention, already rendered into text.</summary>
public sealed record DashboardWarning
{
    public required string Message { get; init; }

    /// <summary>Higher is more urgent. Used only for ordering.</summary>
    public int Severity { get; init; }

    public int? DocumentDefinitionId { get; init; }

    public int? DeadlineId { get; init; }
}

/// <summary>Everything the home screen shows, computed in one pass.</summary>
public sealed record DashboardSnapshot
{
    public required ProgressSummary Progress { get; init; }

    public PreparationPhase CurrentPhase { get; init; } = PreparationPhase.Unknown;

    public IReadOnlyList<NextStep> NextSteps { get; init; } = [];

    public IReadOnlyList<DashboardWarning> Warnings { get; init; } = [];

    public IReadOnlyList<DeadlineView> Upcoming { get; init; } = [];

    public IReadOnlyList<Appointment> UpcomingAppointments { get; init; } = [];

    /// <summary>Profile questions that are currently blocking a decision.</summary>
    public int UnansweredQuestionCount { get; init; }
}

/// <summary>
/// Builds the home screen from the user data. Deliberately rule based: no model,
/// no inference, and the same inputs always produce the same output.
/// </summary>
public interface IDashboardService
{
    Task<DashboardSnapshot> BuildAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default);
}
