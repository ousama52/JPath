namespace JpnPath.Core.Domain.Enums;

/// <summary>
/// Explicit classification of how strongly a document or task is required.
/// A requirement is never represented as universally mandatory without a source.
/// </summary>
public enum RequirementLevel
{
    /// <summary>The requirement could not be classified from an official source.</summary>
    ConfirmWithAuthority = 0,
    Required = 1,
    Conditional = 2,
    Recommended = 3,
    Optional = 4,
    NotApplicable = 5
}
