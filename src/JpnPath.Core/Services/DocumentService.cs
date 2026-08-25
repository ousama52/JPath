using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using Microsoft.Extensions.Logging;

namespace JpnPath.Core.Services;

public sealed class DocumentService : IDocumentService
{
    private readonly IUserDocumentRepository _userDocuments;
    private readonly IDocumentDefinitionRepository _definitions;
    private readonly IRequirementService _requirements;
    private readonly IClock _clock;
    private readonly ILogger<DocumentService> _logger;

    public DocumentService(
        IUserDocumentRepository userDocuments,
        IDocumentDefinitionRepository definitions,
        IRequirementService requirements,
        IClock clock,
        ILogger<DocumentService> logger)
    {
        _userDocuments = userDocuments;
        _definitions = definitions;
        _requirements = requirements;
        _clock = clock;
        _logger = logger;
    }

    public async Task<UserDocument> GetOrCreateAsync(
        int documentDefinitionId,
        CancellationToken cancellationToken = default)
    {
        var existing = await _userDocuments
            .GetByDefinitionAsync(documentDefinitionId, cancellationToken)
            .ConfigureAwait(false);

        if (existing is not null)
        {
            return existing;
        }

        var definition = await _definitions
            .GetByIdAsync(documentDefinitionId, cancellationToken)
            .ConfigureAwait(false);

        if (definition is null)
        {
            throw new InvalidOperationException(
                $"Document definition {documentDefinitionId} is not part of the reference data.");
        }

        var created = new UserDocument
        {
            DocumentDefinitionId = documentDefinitionId,
            Status = DocumentStatus.NotStarted,
            CreatedAt = _clock.UtcNow,
            UpdatedAt = _clock.UtcNow
        };

        await _userDocuments.InsertAsync(created, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Started tracking a document. DocumentDefinitionId: {DefinitionId}.",
            documentDefinitionId);

        return created;
    }

    public async Task<ValidationResult> SaveAsync(
        UserDocument document,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        var definition = await _definitions
            .GetByIdAsync(document.DocumentDefinitionId, cancellationToken)
            .ConfigureAwait(false);

        var validation = Validate(document, definition);

        if (!validation.IsValid)
        {
            return validation;
        }

        document.UpdatedAt = _clock.UtcNow;

        if (document.Id == 0)
        {
            document.CreatedAt = _clock.UtcNow;
            await _userDocuments.InsertAsync(document, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await _userDocuments.UpdateAsync(document, cancellationToken).ConfigureAwait(false);
        }

        // Neither the file path nor the notes are logged: both can carry personal data.
        _logger.LogInformation(
            "Document saved. DocumentDefinitionId: {DefinitionId}, status: {Status}.",
            document.DocumentDefinitionId,
            document.Status);

        return ValidationResult.Success;
    }

    public async Task SetStatusAsync(
        int userDocumentId,
        DocumentStatus status,
        CancellationToken cancellationToken = default)
    {
        var document = await _userDocuments.GetByIdAsync(userDocumentId, cancellationToken).ConfigureAwait(false);

        if (document is null)
        {
            throw new InvalidOperationException($"Document {userDocumentId} no longer exists.");
        }

        if (document.Status == status)
        {
            return;
        }

        document.Status = status;
        document.UpdatedAt = _clock.UtcNow;

        await _userDocuments.UpdateAsync(document, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Document status updated. DocumentDefinitionId: {DefinitionId}, status: {Status}.",
            document.DocumentDefinitionId,
            status);
    }

    public ValidationResult Validate(UserDocument document, DocumentDefinition? definition = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        var errors = new List<string>();

        if (document.IssueDate is { } issue && document.ExpiryDate is { } expiry && expiry < issue)
        {
            errors.Add(LocalizationKeys.Validation_ExpiryBeforeIssue);
        }

        if (document.IssueDate is { } issued && JapanTime.DaysUntil(_clock.UtcNow, issued) > 0)
        {
            errors.Add(LocalizationKeys.Validation_IssueDateInFuture);
        }

        if (definition?.IssueDateRequired == true
            && document.IssueDate is null
            && document.Status is DocumentStatus.Ready or DocumentStatus.Submitted)
        {
            // Only enforced once the user says the document is ready to use.
            errors.Add(LocalizationKeys.Validation_DateRequired);
        }

        return errors.Count == 0 ? ValidationResult.Success : new ValidationResult { Errors = errors };
    }

    public DocumentHealth CheckHealth(DocumentDefinition definition, UserDocument? document)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (document is null)
        {
            return new DocumentHealth
            {
                DocumentDefinitionId = definition.Id,
                Freshness = definition.MaximumAgeDays.HasValue
                    ? FreshnessResult.IssueDateMissing
                    : FreshnessResult.NotApplicable,
                MaximumAgeDays = definition.MaximumAgeDays,
                TranslationOutstanding = definition.TranslationRequired,
                OriginalOutstanding = definition.OriginalRequired,
                CopyOutstanding = definition.CopyRequired
            };
        }

        var now = _clock.UtcNow;

        var freshness = FreshnessResult.NotApplicable;
        int? age = null;

        if (definition.MaximumAgeDays is { } limit)
        {
            if (document.IssueDate is { } issued)
            {
                // Negative days-until means the date is in the past, which is the age.
                age = -JapanTime.DaysUntil(now, issued);
                freshness = age > limit ? FreshnessResult.TooOld : FreshnessResult.Fresh;
            }
            else
            {
                freshness = FreshnessResult.IssueDateMissing;
            }
        }

        var isExpired = false;
        int? daysUntilExpiry = null;

        if (definition.ExpiryApplicable && document.ExpiryDate is { } expiry)
        {
            daysUntilExpiry = JapanTime.DaysUntil(now, expiry);
            isExpired = daysUntilExpiry < 0;
        }

        return new DocumentHealth
        {
            DocumentDefinitionId = definition.Id,
            Freshness = freshness,
            AgeInDays = age,
            MaximumAgeDays = definition.MaximumAgeDays,
            IsExpired = isExpired || document.Status == DocumentStatus.Expired,
            DaysUntilExpiry = daysUntilExpiry,
            TranslationOutstanding = definition.TranslationRequired && !document.TranslationAvailable,
            OriginalOutstanding = definition.OriginalRequired && !document.OriginalAvailable,
            CopyOutstanding = definition.CopyRequired && !document.CopyAvailable
        };
    }

    public async Task<IReadOnlyList<DocumentHealth>> CheckAllAsync(
        UserProfile profile,
        CancellationToken cancellationToken = default)
    {
        var requirements = await _requirements
            .GetRequirementsAsync(profile, cancellationToken)
            .ConfigureAwait(false);

        return requirements
            .Where(r => r.AppliesToUser)
            .Select(r => CheckHealth(r.Definition, r.UserDocument))
            .ToList();
    }

    public async Task<int> RefreshExpiredAsync(CancellationToken cancellationToken = default)
    {
        var documents = await _userDocuments.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var definitions = await _definitions.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var definitionsById = definitions.ToDictionary(d => d.Id);

        var changed = 0;

        foreach (var document in documents)
        {
            if (document.Status is DocumentStatus.Expired or DocumentStatus.NotApplicable)
            {
                continue;
            }

            if (!definitionsById.TryGetValue(document.DocumentDefinitionId, out var definition)
                || !definition.ExpiryApplicable
                || document.ExpiryDate is not { } expiry)
            {
                continue;
            }

            if (JapanTime.DaysUntil(_clock.UtcNow, expiry) >= 0)
            {
                continue;
            }

            document.Status = DocumentStatus.Expired;
            document.UpdatedAt = _clock.UtcNow;

            await _userDocuments.UpdateAsync(document, cancellationToken).ConfigureAwait(false);
            changed++;
        }

        if (changed > 0)
        {
            _logger.LogInformation("Marked {Count} documents as expired.", changed);
        }

        return changed;
    }
}
