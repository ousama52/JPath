using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;

namespace JpnPath.Core.Services;

public sealed class DashboardService : IDashboardService
{
    /// <summary>How many recommended actions the home screen shows at once.</summary>
    private const int MaxNextSteps = 5;

    /// <summary>How far ahead the passport expiry warning starts.</summary>
    private const int PassportWarningDays = 180;

    /// <summary>How far ahead a general document expiry warning starts.</summary>
    private const int DocumentExpiryWarningDays = 90;

    private const int SeverityExpired = 100;
    private const int SeverityOverdue = 90;
    private const int SeverityExpiringSoon = 70;
    private const int SeverityTooOld = 60;
    private const int SeverityMissingRequired = 50;
    private const int SeverityTranslation = 40;
    private const int SeverityUnanswered = 20;

    private readonly IChecklistRepository _checklistItems;
    private readonly IRequirementService _requirements;
    private readonly IDocumentService _documents;
    private readonly IDeadlineService _deadlines;
    private readonly IAppointmentRepository _appointments;
    private readonly ILocalizationService _localization;
    private readonly IClock _clock;

    public DashboardService(
        IChecklistRepository checklistItems,
        IRequirementService requirements,
        IDocumentService documents,
        IDeadlineService deadlines,
        IAppointmentRepository appointments,
        ILocalizationService localization,
        IClock clock)
    {
        _checklistItems = checklistItems;
        _requirements = requirements;
        _documents = documents;
        _deadlines = deadlines;
        _appointments = appointments;
        _localization = localization;
        _clock = clock;
    }

    public async Task<DashboardSnapshot> BuildAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile.PathwayId is not { } pathwayId)
        {
            return new DashboardSnapshot
            {
                Progress = new ProgressSummary(),
                CurrentPhase = profile.CurrentPhase
            };
        }

        var items = await _checklistItems.GetByPathwayAsync(pathwayId, cancellationToken).ConfigureAwait(false);
        var requirements = await _requirements.GetRequirementsAsync(profile, cancellationToken).ConfigureAwait(false);
        var deadlines = await _deadlines.GetActiveAsync(cancellationToken).ConfigureAwait(false);

        var appointments = await _appointments
            .GetUpcomingAsync(_clock.UtcNow, cancellationToken)
            .ConfigureAwait(false);

        var progress = BuildProgress(items, profile.CurrentPhase);
        var warnings = BuildWarnings(requirements, deadlines);
        var nextSteps = BuildNextSteps(items, profile.CurrentPhase);

        var unanswered = requirements
            .SelectMany(r => r.Evaluation.UnknownAttributes)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        if (unanswered > 0)
        {
            warnings.Add(new DashboardWarning
            {
                Message = _localization.Format(LocalizationKeys.Warning_UnansweredQuestions, unanswered),
                Severity = SeverityUnanswered
            });
        }

        return new DashboardSnapshot
        {
            Progress = progress,
            CurrentPhase = profile.CurrentPhase,
            NextSteps = nextSteps,
            Warnings = warnings.OrderByDescending(w => w.Severity).ToList(),
            Upcoming = deadlines.Take(5).ToList(),
            UpcomingAppointments = appointments.Take(5).ToList(),
            UnansweredQuestionCount = unanswered
        };
    }

    private static ProgressSummary BuildProgress(
        IReadOnlyList<ChecklistItem> items,
        PreparationPhase currentPhase)
    {
        var applicable = items
            .Where(i => i.RequirementLevel != RequirementLevel.NotApplicable)
            .ToList();

        var mandatory = applicable
            .Where(i => i.RequirementLevel is RequirementLevel.Required or RequirementLevel.Conditional)
            .ToList();

        return new ProgressSummary
        {
            MandatoryTotal = mandatory.Count,
            MandatoryCompleted = mandatory.Count(i => i.IsCompleted),
            AllTotal = applicable.Count,
            AllCompleted = applicable.Count(i => i.IsCompleted),
            CurrentStageOutstanding = applicable.Count(i => !i.IsCompleted && i.Phase == currentPhase)
        };
    }

    private List<DashboardWarning> BuildWarnings(
        IReadOnlyList<ResolvedRequirement> requirements,
        IReadOnlyList<DeadlineView> deadlines)
    {
        var warnings = new List<DashboardWarning>();

        foreach (var requirement in requirements.Where(r => r.AppliesToUser))
        {
            var definition = requirement.Definition;
            var name = ResolveDisplayName(definition);
            var health = _documents.CheckHealth(definition, requirement.UserDocument);

            if (health.IsExpired)
            {
                warnings.Add(new DashboardWarning
                {
                    Message = _localization.Format(LocalizationKeys.Warning_DocumentExpired, name),
                    Severity = SeverityExpired,
                    DocumentDefinitionId = definition.Id
                });
            }
            else if (health.DaysUntilExpiry is { } days)
            {
                // The passport gets a longer horizon: replacing one takes time.
                var horizon = definition.Key == "doc.passport"
                    ? PassportWarningDays
                    : DocumentExpiryWarningDays;

                if (days <= horizon)
                {
                    var message = definition.Key == "doc.passport"
                        ? _localization.Format(LocalizationKeys.Warning_PassportExpiring, days)
                        : _localization.Format(LocalizationKeys.Warning_DocumentExpiring, name, days);

                    warnings.Add(new DashboardWarning
                    {
                        Message = message,
                        Severity = SeverityExpiringSoon,
                        DocumentDefinitionId = definition.Id
                    });
                }
            }

            if (health.Freshness == FreshnessResult.TooOld)
            {
                warnings.Add(new DashboardWarning
                {
                    Message = _localization.Format(LocalizationKeys.Warning_DocumentTooOld, name),
                    Severity = SeverityTooOld,
                    DocumentDefinitionId = definition.Id
                });
            }

            if (requirement.IsMandatory && requirement.UserDocument is null)
            {
                warnings.Add(new DashboardWarning
                {
                    Message = _localization.Format(LocalizationKeys.Warning_MissingRequiredDocument, name),
                    Severity = SeverityMissingRequired,
                    DocumentDefinitionId = definition.Id
                });
            }
            else if (health.TranslationOutstanding)
            {
                warnings.Add(new DashboardWarning
                {
                    Message = _localization.Format(LocalizationKeys.Warning_TranslationMissing, name),
                    Severity = SeverityTranslation,
                    DocumentDefinitionId = definition.Id
                });
            }
        }

        foreach (var deadline in deadlines.Where(d => d.Status == DeadlineStatus.Overdue))
        {
            warnings.Add(new DashboardWarning
            {
                Message = _localization.Format(LocalizationKeys.Warning_DeadlineOverdue, deadline.Deadline.Title),
                Severity = SeverityOverdue,
                DeadlineId = deadline.Deadline.Id
            });
        }

        return warnings;
    }

    /// <summary>
    /// Recommends what to do next: the current stage first, mandatory before
    /// optional, then in the order the reference data defines. If the current stage
    /// is clear, it looks ahead so the screen is never empty while work remains.
    /// </summary>
    private static List<NextStep> BuildNextSteps(
        IReadOnlyList<ChecklistItem> items,
        PreparationPhase currentPhase)
    {
        var outstanding = items
            .Where(i => !i.IsCompleted && i.RequirementLevel != RequirementLevel.NotApplicable)
            .ToList();

        if (outstanding.Count == 0)
        {
            return [];
        }

        return outstanding
            .OrderBy(i => i.Phase == currentPhase ? 0 : 1)
            .ThenBy(i => i.Phase)
            .ThenBy(i => LevelWeight(i.RequirementLevel))
            .ThenBy(i => i.SortOrder)
            .Take(MaxNextSteps)
            .Select(i => new NextStep
            {
                TitleKey = i.TitleKey,
                DescriptionKey = i.DescriptionKey,
                Level = i.RequirementLevel,
                ChecklistItemId = i.Id,
                DocumentDefinitionId = i.DocumentDefinitionId,
                Phase = i.Phase
            })
            .ToList();
    }

    private static int LevelWeight(RequirementLevel level) => level switch
    {
        RequirementLevel.Required => 0,
        RequirementLevel.Conditional => 1,
        RequirementLevel.ConfirmWithAuthority => 2,
        RequirementLevel.Recommended => 3,
        RequirementLevel.Optional => 4,
        _ => 5
    };

    private string ResolveDisplayName(DocumentDefinition definition) =>
        _localization.CurrentLanguage switch
        {
            AppLanguage.Japanese => definition.JapaneseName,
            AppLanguage.Burmese => string.IsNullOrWhiteSpace(definition.BurmeseName)
                ? definition.EnglishName
                : definition.BurmeseName,
            _ => definition.EnglishName
        };
}
