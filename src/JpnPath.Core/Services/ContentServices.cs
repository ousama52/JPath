using JpnPath.Core.Data.Repositories;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Localization;
using JpnPath.Core.Models;
using Microsoft.Extensions.Logging;

namespace JpnPath.Core.Services;

/// <summary>A guide article with its source resolved.</summary>
public sealed record GuideArticleView
{
    public required GuideArticle Article { get; init; }

    public InformationSource? Source { get; init; }

    public bool SourceNeedsVerification => Source is null || !Source.IsVerified;
}

public interface IGuideService
{
    Task<IReadOnlyList<GuideArticleView>> SearchAsync(
        string? query,
        GuideCategory? category = null,
        CancellationToken cancellationToken = default);

    Task<GuideArticleView?> GetAsync(int articleId, CancellationToken cancellationToken = default);
}

public sealed class GuideService : IGuideService
{
    private readonly IGuideRepository _articles;
    private readonly ISourceRepository _sources;
    private readonly ILocalizationService _localization;

    public GuideService(
        IGuideRepository articles,
        ISourceRepository sources,
        ILocalizationService localization)
    {
        _articles = articles;
        _sources = sources;
        _localization = localization;
    }

    public async Task<IReadOnlyList<GuideArticleView>> SearchAsync(
        string? query,
        GuideCategory? category = null,
        CancellationToken cancellationToken = default)
    {
        var articles = category is { } value
            ? await _articles.GetByCategoryAsync(value, cancellationToken).ConfigureAwait(false)
            : await _articles.GetAllAsync(cancellationToken).ConfigureAwait(false);

        var sources = await LoadSourcesAsync(cancellationToken).ConfigureAwait(false);

        var matches = articles.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();

            // Titles are searched in all three languages, plus the localized body,
            // so a Burmese speaker can find an article by its Japanese name too.
            matches = matches.Where(a =>
                Contains(a.SearchText, term) ||
                Contains(_localization.Get(a.BodyKey), term));
        }

        return matches
            .OrderBy(a => a.SortOrder)
            .Select(a => ToView(a, sources))
            .ToList();
    }

    public async Task<GuideArticleView?> GetAsync(int articleId, CancellationToken cancellationToken = default)
    {
        var article = await _articles.GetByIdAsync(articleId, cancellationToken).ConfigureAwait(false);

        if (article is null)
        {
            return null;
        }

        var sources = await LoadSourcesAsync(cancellationToken).ConfigureAwait(false);
        return ToView(article, sources);
    }

    private static bool Contains(string haystack, string needle) =>
        !string.IsNullOrEmpty(haystack)
        && haystack.Contains(needle, StringComparison.OrdinalIgnoreCase);

    private static GuideArticleView ToView(
        GuideArticle article,
        IReadOnlyDictionary<int, InformationSource> sources) =>
        new()
        {
            Article = article,
            Source = article.SourceId is { } id && sources.TryGetValue(id, out var source) ? source : null
        };

    private async Task<Dictionary<int, InformationSource>> LoadSourcesAsync(CancellationToken cancellationToken)
    {
        var all = await _sources.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return all.ToDictionary(s => s.Id);
    }
}

public interface IPhraseService
{
    Task<IReadOnlyList<PhraseEntry>> SearchAsync(
        string? query,
        PhraseCategory? category = null,
        CancellationToken cancellationToken = default);
}

public sealed class PhraseService : IPhraseService
{
    private readonly IPhraseRepository _phrases;

    public PhraseService(IPhraseRepository phrases)
    {
        _phrases = phrases;
    }

    public async Task<IReadOnlyList<PhraseEntry>> SearchAsync(
        string? query,
        PhraseCategory? category = null,
        CancellationToken cancellationToken = default)
    {
        var phrases = category is { } value
            ? await _phrases.GetByCategoryAsync(value, cancellationToken).ConfigureAwait(false)
            : await _phrases.GetAllAsync(cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(query))
        {
            return phrases.OrderBy(p => p.SortOrder).ToList();
        }

        var term = query.Trim();

        return phrases
            .Where(p =>
                Matches(p.Japanese, term) ||
                Matches(p.Romaji, term) ||
                Matches(p.English, term) ||
                Matches(p.Burmese, term))
            .OrderBy(p => p.SortOrder)
            .ToList();
    }

    private static bool Matches(string value, string term) =>
        !string.IsNullOrEmpty(value)
        && value.Contains(term, StringComparison.OrdinalIgnoreCase);
}

public interface ISourceService
{
    Task<IReadOnlyList<InformationSource>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<InformationSource?> GetAsync(int sourceId, CancellationToken cancellationToken = default);
}

public sealed class SourceService : ISourceService
{
    private readonly ISourceRepository _sources;

    public SourceService(ISourceRepository sources)
    {
        _sources = sources;
    }

    public async Task<IReadOnlyList<InformationSource>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var all = await _sources.GetAllAsync(cancellationToken).ConfigureAwait(false);

        return all
            .OrderBy(s => s.Organization, StringComparer.CurrentCulture)
            .ThenBy(s => s.Title, StringComparer.CurrentCulture)
            .ToList();
    }

    public Task<InformationSource?> GetAsync(int sourceId, CancellationToken cancellationToken = default) =>
        _sources.GetByIdAsync(sourceId, cancellationToken);
}

public interface IContactService
{
    Task<IReadOnlyList<Contact>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Contact>> GetEmergencyAsync(CancellationToken cancellationToken = default);

    Task<ValidationResult> SaveAsync(Contact contact, CancellationToken cancellationToken = default);

    Task DeleteAsync(int contactId, CancellationToken cancellationToken = default);
}

public sealed class ContactService : IContactService
{
    private readonly IContactRepository _contacts;
    private readonly IClock _clock;
    private readonly ILogger<ContactService> _logger;

    public ContactService(IContactRepository contacts, IClock clock, ILogger<ContactService> logger)
    {
        _contacts = contacts;
        _clock = clock;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Contact>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var all = await _contacts.GetAllAsync(cancellationToken).ConfigureAwait(false);

        return all
            .OrderByDescending(c => c.IsEmergencyContact)
            .ThenBy(c => c.Name, StringComparer.CurrentCulture)
            .ToList();
    }

    public Task<IReadOnlyList<Contact>> GetEmergencyAsync(CancellationToken cancellationToken = default) =>
        _contacts.GetEmergencyContactsAsync(cancellationToken);

    public async Task<ValidationResult> SaveAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contact);

        if (string.IsNullOrWhiteSpace(contact.Name))
        {
            return ValidationResult.Fail(LocalizationKeys.Validation_NameRequired);
        }

        contact.UpdatedAt = _clock.UtcNow;

        if (contact.Id == 0)
        {
            contact.CreatedAt = _clock.UtcNow;
            await _contacts.InsertAsync(contact, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await _contacts.UpdateAsync(contact, cancellationToken).ConfigureAwait(false);
        }

        // Neither the name nor the phone number is logged.
        _logger.LogInformation("Contact saved. ContactId: {ContactId}, type: {Type}.", contact.Id, contact.Type);

        return ValidationResult.Success;
    }

    public async Task DeleteAsync(int contactId, CancellationToken cancellationToken = default)
    {
        var contact = await _contacts.GetByIdAsync(contactId, cancellationToken).ConfigureAwait(false);

        if (contact is null)
        {
            return;
        }

        await _contacts.DeleteAsync(contact, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Contact deleted. ContactId: {ContactId}.", contactId);
    }
}

public interface IAppointmentService
{
    Task<IReadOnlyList<Appointment>> GetUpcomingAsync(CancellationToken cancellationToken = default);

    Task<ValidationResult> SaveAsync(Appointment appointment, CancellationToken cancellationToken = default);

    Task DeleteAsync(int appointmentId, CancellationToken cancellationToken = default);
}

public sealed class AppointmentService : IAppointmentService
{
    private readonly IAppointmentRepository _appointments;
    private readonly INotificationService _notifications;
    private readonly IClock _clock;
    private readonly ILogger<AppointmentService> _logger;

    public AppointmentService(
        IAppointmentRepository appointments,
        INotificationService notifications,
        IClock clock,
        ILogger<AppointmentService> logger)
    {
        _appointments = appointments;
        _notifications = notifications;
        _clock = clock;
        _logger = logger;
    }

    public Task<IReadOnlyList<Appointment>> GetUpcomingAsync(CancellationToken cancellationToken = default) =>
        _appointments.GetUpcomingAsync(_clock.UtcNow, cancellationToken);

    public async Task<ValidationResult> SaveAsync(
        Appointment appointment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(appointment);

        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(appointment.Title))
        {
            errors.Add(LocalizationKeys.Validation_TitleRequired);
        }

        if (appointment.ScheduledAt == default)
        {
            errors.Add(LocalizationKeys.Validation_DateRequired);
        }

        if (errors.Count > 0)
        {
            return new ValidationResult { Errors = errors };
        }

        appointment.UpdatedAt = _clock.UtcNow;

        if (appointment.Id == 0)
        {
            appointment.CreatedAt = _clock.UtcNow;
            await _appointments.InsertAsync(appointment, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await _appointments.UpdateAsync(appointment, cancellationToken).ConfigureAwait(false);
        }

        await _notifications.RescheduleAllAsync(cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Appointment saved. AppointmentId: {AppointmentId}, type: {Type}.",
            appointment.Id,
            appointment.Type);

        return ValidationResult.Success;
    }

    public async Task DeleteAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var appointment = await _appointments.GetByIdAsync(appointmentId, cancellationToken).ConfigureAwait(false);

        if (appointment is null)
        {
            return;
        }

        await _appointments.DeleteAsync(appointment, cancellationToken).ConfigureAwait(false);
        await _notifications.RescheduleAllAsync(cancellationToken).ConfigureAwait(false);

        _logger.LogInformation("Appointment deleted. AppointmentId: {AppointmentId}.", appointmentId);
    }
}
