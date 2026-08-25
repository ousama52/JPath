using System.Globalization;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Domain.Requirements;

/// <summary>Result of testing a single condition row.</summary>
public enum ConditionResult
{
    /// <summary>The condition is satisfied.</summary>
    Match = 0,

    /// <summary>The condition is definitely not satisfied.</summary>
    NoMatch = 1,

    /// <summary>The fact is missing, so the condition cannot be decided.</summary>
    Undetermined = 2,

    /// <summary>The condition itself is malformed and must not be trusted.</summary>
    Invalid = 3
}

/// <summary>
/// Evaluates one declarative condition against a context. Pure, side-effect free
/// and fully testable, so immigration rules never live inside UI code.
/// </summary>
public static class ConditionEvaluator
{
    public static ConditionResult Evaluate(DocumentCondition condition, RequirementContext context)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(context);

        if (string.IsNullOrWhiteSpace(condition.Attribute))
        {
            return ConditionResult.Invalid;
        }

        var actual = context.GetValue(condition.Attribute);

        if (string.IsNullOrWhiteSpace(actual))
        {
            return ConditionResult.Undetermined;
        }

        return condition.Operator switch
        {
            ConditionOperator.Equals =>
                ToResult(ValueEquals(actual, condition.Value)),

            ConditionOperator.NotEquals =>
                ToResult(!ValueEquals(actual, condition.Value)),

            ConditionOperator.In =>
                ToResult(SplitValues(condition.Value).Any(v => ValueEquals(actual, v))),

            ConditionOperator.NotIn =>
                ToResult(!SplitValues(condition.Value).Any(v => ValueEquals(actual, v))),

            ConditionOperator.GreaterThanOrEqual =>
                CompareNumeric(actual, condition.Value, static (a, b) => a >= b),

            ConditionOperator.LessThanOrEqual =>
                CompareNumeric(actual, condition.Value, static (a, b) => a <= b),

            ConditionOperator.IsTrue =>
                ToResult(IsTruthy(actual)),

            ConditionOperator.IsFalse =>
                ToResult(!IsTruthy(actual)),

            _ => ConditionResult.Invalid
        };
    }

    private static ConditionResult ToResult(bool matched) =>
        matched ? ConditionResult.Match : ConditionResult.NoMatch;

    private static bool ValueEquals(string actual, string expected) =>
        string.Equals(actual.Trim(), expected.Trim(), StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<string> SplitValues(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        return raw
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static bool IsTruthy(string value) =>
        value.Trim() is "true" or "True" or "1" or "yes" or "Yes";

    private static ConditionResult CompareNumeric(
        string actual,
        string expected,
        Func<decimal, decimal, bool> comparer)
    {
        if (!decimal.TryParse(actual, NumberStyles.Number, CultureInfo.InvariantCulture, out var left))
        {
            return ConditionResult.Undetermined;
        }

        if (!decimal.TryParse(expected, NumberStyles.Number, CultureInfo.InvariantCulture, out var right))
        {
            return ConditionResult.Invalid;
        }

        return ToResult(comparer(left, right));
    }
}
