using System.Globalization;
using JpnPath.Core.Data.Seed;
using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Domain.Requirements;
using JpnPath.Core.Localization;
using JpnPath.Core.Tests.TestSupport;

namespace JpnPath.Core.Tests;

/// <summary>
/// Localization. Every user facing string is a resource, so a missing key is a
/// blank label in front of a real user. These tests catch that at build time.
/// </summary>
public class LocalizationTests
{
    private static readonly CultureInfo English = new("en");
    private static readonly CultureInfo Japanese = new("ja");
    private static readonly CultureInfo Burmese = new("my");

    [Fact]
    public void Every_key_resolves_in_English()
    {
        var missing = LocalizationKeys.All
            .Where(key => AppResources.GetString(key, English) == key)
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void Every_key_resolves_in_Japanese()
    {
        var missing = LocalizationKeys.All
            .Where(key => AppResources.GetString(key, Japanese) == key)
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void Every_key_resolves_in_Burmese()
    {
        var missing = LocalizationKeys.All
            .Where(key => AppResources.GetString(key, Burmese) == key)
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void The_three_languages_give_genuinely_different_text()
    {
        // A sample where a shared string would mean a translation was skipped.
        foreach (var key in new[]
                 {
                     LocalizationKeys.Nav_Home,
                     LocalizationKeys.Nav_Documents,
                     LocalizationKeys.RequirementLevel_Required,
                     LocalizationKeys.Disclaimer_Short
                 })
        {
            var english = AppResources.GetString(key, English);
            var japanese = AppResources.GetString(key, Japanese);
            var burmese = AppResources.GetString(key, Burmese);

            Assert.NotEqual(english, japanese);
            Assert.NotEqual(english, burmese);
            Assert.NotEqual(japanese, burmese);
        }
    }

    [Fact]
    public async Task Every_enum_the_UI_shows_has_a_name_in_every_language()
    {
        // GetEnumName looks up TypeName_ValueName. Asserting the resource exists
        // under exactly that name is what catches a key that does not follow the
        // convention, which would otherwise show the raw C# member name. Comparing
        // the text to the member name would not work: in English several values
        // legitimately read the same as their member name.
        await using var database = await TestDatabase.CreateAsync();

        var resources = new LocalizationResourceManager();
        var service = new Core.Services.LocalizationService(database.Settings, resources);

        var problems = new List<string>();

        void Check<TEnum>() where TEnum : struct, Enum
        {
            foreach (var value in Enum.GetValues<TEnum>())
            {
                var key = typeof(TEnum).Name + "_" + value;

                if (!AppResources.Exists(key))
                {
                    problems.Add($"missing resource {key}");
                    continue;
                }

                foreach (var language in new[]
                         {
                             AppLanguage.English, AppLanguage.Japanese, AppLanguage.Burmese
                         })
                {
                    resources.SetLanguage(language);

                    var expected = AppResources.GetString(key, resources.Culture);
                    var actual = service.GetEnumName(value);

                    if (!string.Equals(expected, actual, StringComparison.Ordinal))
                    {
                        problems.Add($"{key} ({language}) resolved to \"{actual}\"");
                    }
                }
            }
        }

        Check<RequirementLevel>();
        Check<DocumentStatus>();
        Check<DeadlineStatus>();
        Check<EmployerCategory>();
        Check<EmploymentType>();
        Check<PreparationPhase>();
        Check<TriState>();
        Check<ProvidedBy>();
        Check<ContactType>();
        Check<AppointmentType>();
        Check<GuideCategory>();
        Check<PhraseCategory>();
        Check<ExpenseCategory>();
        Check<AppLanguage>();

        Assert.Empty(problems);
    }

    [Fact]
    public void Every_requirement_reason_key_has_text()
    {
        var keys = new[]
        {
            ReasonKeys.AlwaysRequiredForPathway,
            ReasonKeys.NoConditionMatched,
            ReasonKeys.ConditionMatched,
            ReasonKeys.InformationMissing,
            ReasonKeys.NoVerifiedSource,
            ReasonKeys.OutsideEffectivePeriod,
            ReasonKeys.UnsupportedCondition
        };

        foreach (var key in keys)
        {
            foreach (var culture in new[] { English, Japanese, Burmese })
            {
                Assert.NotEqual(key, AppResources.GetString(key, culture));
            }
        }
    }

    [Fact]
    public async Task Every_key_the_seeded_content_points_at_has_text()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.SeedAsync();

        var missing = new List<string>();

        void Check(string? key, string owner)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            foreach (var culture in new[] { English, Japanese, Burmese })
            {
                if (AppResources.GetString(key, culture) == key)
                {
                    missing.Add($"{owner} -> {key} ({culture.Name})");
                }
            }
        }

        foreach (var pathway in await database.Pathways.GetAllAsync())
        {
            Check(pathway.DescriptionKey, pathway.Key);
        }

        foreach (var stage in await database.Stages.GetAllAsync())
        {
            Check(stage.TitleKey, stage.Key);
            Check(stage.DescriptionKey, stage.Key);
        }

        foreach (var definition in await database.Definitions.GetAllAsync())
        {
            Check(definition.DescriptionKey, definition.Key);
            Check(definition.ConditionSummaryKey, definition.Key);
        }

        foreach (var condition in await database.Conditions.GetAllAsync())
        {
            Check(condition.ExplanationKey, "condition " + condition.Id);
        }

        foreach (var template in await database.Templates.GetAllAsync())
        {
            Check(template.TitleKey, template.Key);
            Check(template.DescriptionKey, template.Key);
        }

        foreach (var article in await database.Guides.GetAllAsync())
        {
            Check(article.BodyKey, article.Key);
            Check(article.AppliesToKey, article.Key);
        }

        Assert.Empty(missing);
    }

    [Fact]
    public void Switching_language_changes_what_the_indexer_returns()
    {
        var resources = new LocalizationResourceManager();

        resources.SetLanguage(AppLanguage.English);
        var english = resources[LocalizationKeys.Nav_Home];

        resources.SetLanguage(AppLanguage.Japanese);
        var japanese = resources[LocalizationKeys.Nav_Home];

        resources.SetLanguage(AppLanguage.Burmese);
        var burmese = resources[LocalizationKeys.Nav_Home];

        Assert.NotEqual(english, japanese);
        Assert.NotEqual(japanese, burmese);
    }

    [Fact]
    public void Switching_language_raises_a_change_notification()
    {
        var resources = new LocalizationResourceManager();
        resources.SetLanguage(AppLanguage.English);

        var notified = false;
        resources.PropertyChanged += (_, _) => notified = true;

        resources.SetLanguage(AppLanguage.Japanese);

        Assert.True(notified);
        Assert.Equal(AppLanguage.Japanese, resources.Language);
    }

    [Fact]
    public void A_formatted_message_keeps_its_placeholders_filled()
    {
        var resources = new LocalizationResourceManager();
        resources.SetLanguage(AppLanguage.English);

        var text = resources.Format(LocalizationKeys.Home_TasksDone, 3, 10);

        Assert.Contains("3", text, StringComparison.Ordinal);
        Assert.Contains("10", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_chosen_language_is_remembered()
    {
        await using var database = await TestDatabase.CreateAsync();

        var service = new Core.Services.LocalizationService(
            database.Settings,
            new LocalizationResourceManager());

        await service.SetLanguageAsync(AppLanguage.Burmese);

        var reloaded = new Core.Services.LocalizationService(
            database.Settings,
            new LocalizationResourceManager());

        Assert.Equal(AppLanguage.Burmese, await reloaded.LoadSavedLanguageAsync());
    }

    [Fact]
    public void An_unknown_key_returns_the_key_rather_than_an_empty_label()
    {
        // A visible gap is easier to notice and fix than a blank line.
        Assert.Equal("No_Such_Key", AppResources.GetString("No_Such_Key", English));
        Assert.False(AppResources.Exists("No_Such_Key"));
    }

    [Fact]
    public void The_disclaimer_never_claims_legal_certainty()
    {
        foreach (var culture in new[] { English, Japanese, Burmese })
        {
            var text = AppResources.GetString(LocalizationKeys.Disclaimer_Full, culture);

            Assert.False(string.IsNullOrWhiteSpace(text));
            Assert.NotEqual(LocalizationKeys.Disclaimer_Full, text);
        }

        var english = AppResources.GetString(LocalizationKeys.Disclaimer_Full, English);

        Assert.Contains("not", english, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Confirm", english, StringComparison.OrdinalIgnoreCase);
    }
}
