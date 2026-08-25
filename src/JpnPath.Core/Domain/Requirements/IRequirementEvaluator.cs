using JpnPath.Core.Models;

namespace JpnPath.Core.Domain.Requirements;

/// <summary>
/// Decides whether, and how strongly, a requirement applies to a user.
/// Every evaluation is deterministic so it can be covered by unit tests.
/// </summary>
public interface IRequirementEvaluator
{
    RequirementEvaluation Evaluate(
        DocumentDefinition definition,
        IReadOnlyList<DocumentCondition> conditions,
        RequirementContext context,
        InformationSource? source = null);

    RequirementEvaluation EvaluateTemplate(
        ChecklistTemplate template,
        IReadOnlyList<DocumentCondition> conditions,
        RequirementContext context,
        InformationSource? source = null);
}
