namespace JpnPath.Core.Domain.Enums;

/// <summary>
/// Operators supported by the declarative requirement condition language.
/// Conditions live in data, never inside UI code.
/// </summary>
public enum ConditionOperator
{
    Equals = 0,
    NotEquals = 1,
    In = 2,
    NotIn = 3,
    GreaterThanOrEqual = 4,
    LessThanOrEqual = 5,
    IsTrue = 6,
    IsFalse = 7
}
