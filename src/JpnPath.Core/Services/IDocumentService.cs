using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Services;

/// <summary>Whether a document is recent enough for a stated issue-date limit.</summary>
public enum FreshnessResult
{
    /// <summary>No limit is stated for this document.</summary>
    NotApplicable = 0,

    /// <summary>An issue date is needed before this can be judged.</summary>
    IssueDateMissing = 1,

    Fresh = 2,

    TooOld = 3
}

/// <summary>The outcome of checking one document the user holds.</summary>
public sealed record DocumentHealth
{
    public required int DocumentDefinitionId { get; init; }

    public FreshnessResult Freshness { get; init; } = FreshnessResult.NotApplicable;

    public int? AgeInDays { get; init; }

    public int? MaximumAgeDays { get; init; }

    public bool IsExpired { get; init; }

    public int? DaysUntilExpiry { get; init; }

    /// <summary>True when the definition asks for a Japanese translation the user has not marked ready.</summary>
    public bool TranslationOutstanding { get; init; }

    public bool OriginalOutstanding { get; init; }

    public bool CopyOutstanding { get; init; }

    public bool NeedsAttention =>
        IsExpired ||
        Freshness == FreshnessResult.TooOld ||
        TranslationOutstanding ||
        OriginalOutstanding ||
        CopyOutstanding;
}

/// <summary>The result of validating user input before it is saved.</summary>
public sealed record ValidationResult
{
    public bool IsValid => Errors.Count == 0;

    /// <summary>Localization keys for the problems found.</summary>
    public IReadOnlyList<string> Errors { get; init; } = [];

    public static ValidationResult Success { get; } = new();

    public static ValidationResult Fail(params string[] errorKeys) => new() { Errors = errorKeys };
}

/// <summary>
/// Tracks the documents the user actually holds. Reference data is read only here:
/// this service only ever writes <see cref="UserDocument"/> rows.
/// </summary>
public interface IDocumentService
{
    Task<UserDocument> GetOrCreateAsync(
        int documentDefinitionId,
        CancellationToken cancellationToken = default);

    Task<ValidationResult> SaveAsync(
        UserDocument document,
        CancellationToken cancellationToken = default);

    Task SetStatusAsync(
        int userDocumentId,
        DocumentStatus status,
        CancellationToken cancellationToken = default);

    /// <summary>Validates without saving, so a screen can show problems as they type.</summary>
    ValidationResult Validate(UserDocument document, DocumentDefinition? definition = null);

    DocumentHealth CheckHealth(DocumentDefinition definition, UserDocument? document);

    Task<IReadOnlyList<DocumentHealth>> CheckAllAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks documents whose expiry date has passed as expired. Deliberate and
    /// explicit rather than a hidden side effect of reading a list.
    /// </summary>
    Task<int> RefreshExpiredAsync(CancellationToken cancellationToken = default);
}
