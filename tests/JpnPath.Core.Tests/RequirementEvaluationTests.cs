using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Domain.Requirements;
using JpnPath.Core.Models;

namespace JpnPath.Core.Tests;

/// <summary>
/// The rule engine. These are the tests that stop the application from quietly
/// turning a conditional requirement into a mandatory one.
/// </summary>
public class RequirementEvaluationTests
{
    private static readonly InformationSource OfficialSource = new()
    {
        Id = 1,
        Organization = "Immigration Services Agency of Japan",
        Url = "https://www.moj.go.jp/isa/",
        IsOfficial = true
    };

    private static DocumentDefinition Definition(
        RequirementLevel baseLevel = RequirementLevel.ConfirmWithAuthority,
        int? sourceId = 1) =>
        new()
        {
            Id = 10,
            Key = "doc.test",
            BaseRequirementLevel = baseLevel,
            SourceId = sourceId
        };

    private static RequirementContext Context(params (string Attribute, string? Value)[] facts) =>
        RequirementContext.FromFacts(
            facts.ToDictionary(f => f.Attribute, f => f.Value),
            new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Category3_employer_makes_the_company_document_conditional()
    {
        var evaluator = new RequirementEvaluator();

        var conditions = new List<DocumentCondition>
        {
            new()
            {
                Id = 1,
                DocumentDefinitionId = 10,
                Attribute = RequirementAttributes.EmployerCategory,
                Operator = ConditionOperator.In,
                Value = "3,4",
                ResultLevel = RequirementLevel.Conditional,
                Priority = 0
            }
        };

        var result = evaluator.Evaluate(
            Definition(),
            conditions,
            Context((RequirementAttributes.EmployerCategory, "3")),
            OfficialSource);

        Assert.Equal(RequirementLevel.Conditional, result.Level);
        Assert.Equal(1, result.MatchedConditionId);
    }

    [Fact]
    public void Category1_employer_does_not_receive_the_category_three_document()
    {
        var evaluator = new RequirementEvaluator();

        var conditions = new List<DocumentCondition>
        {
            new()
            {
                Id = 1,
                Attribute = RequirementAttributes.EmployerCategory,
                Operator = ConditionOperator.In,
                Value = "3,4",
                ResultLevel = RequirementLevel.Conditional,
                Priority = 0
            },
            new()
            {
                Id = 2,
                Attribute = RequirementAttributes.EmployerCategory,
                Operator = ConditionOperator.In,
                Value = "1,2",
                ResultLevel = RequirementLevel.NotApplicable,
                Priority = 1
            }
        };

        var result = evaluator.Evaluate(
            Definition(),
            conditions,
            Context((RequirementAttributes.EmployerCategory, "1")),
            OfficialSource);

        Assert.Equal(RequirementLevel.NotApplicable, result.Level);
    }

    [Fact]
    public void An_unanswered_question_produces_ConfirmWithAuthority_not_a_guess()
    {
        var evaluator = new RequirementEvaluator();

        var conditions = new List<DocumentCondition>
        {
            new()
            {
                Id = 1,
                Attribute = RequirementAttributes.EmployerCategory,
                Operator = ConditionOperator.In,
                Value = "3,4",
                ResultLevel = RequirementLevel.Required,
                Priority = 0
            }
        };

        // The user chose "I do not know", so the fact is absent.
        var result = evaluator.Evaluate(
            Definition(),
            conditions,
            Context((RequirementAttributes.EmployerCategory, null)),
            OfficialSource);

        Assert.Equal(RequirementLevel.ConfirmWithAuthority, result.Level);
        Assert.Equal(ReasonKeys.InformationMissing, result.ReasonKey);
        Assert.Contains(RequirementAttributes.EmployerCategory, result.UnknownAttributes);
        Assert.True(result.NeedsMoreInformation);
    }

    [Fact]
    public void The_first_matching_condition_by_priority_wins()
    {
        var evaluator = new RequirementEvaluator();

        var conditions = new List<DocumentCondition>
        {
            new()
            {
                Id = 2,
                Attribute = RequirementAttributes.EmployerCategory,
                Operator = ConditionOperator.In,
                Value = "1,2,3,4",
                ResultLevel = RequirementLevel.Recommended,
                Priority = 5
            },
            new()
            {
                Id = 1,
                Attribute = RequirementAttributes.EmployerCategory,
                Operator = ConditionOperator.Equals,
                Value = "3",
                ResultLevel = RequirementLevel.Conditional,
                Priority = 0
            }
        };

        var result = evaluator.Evaluate(
            Definition(),
            conditions,
            Context((RequirementAttributes.EmployerCategory, "3")),
            OfficialSource);

        Assert.Equal(RequirementLevel.Conditional, result.Level);
        Assert.Equal(1, result.MatchedConditionId);
    }

    [Fact]
    public void Without_conditions_the_base_level_applies()
    {
        var evaluator = new RequirementEvaluator();

        var result = evaluator.Evaluate(
            Definition(RequirementLevel.Required),
            [],
            Context(),
            OfficialSource);

        Assert.Equal(RequirementLevel.Required, result.Level);
        Assert.Equal(ReasonKeys.AlwaysRequiredForPathway, result.ReasonKey);
    }

    [Fact]
    public void A_requirement_without_an_official_source_is_never_presented_as_required()
    {
        var evaluator = new RequirementEvaluator();

        var result = evaluator.Evaluate(
            Definition(RequirementLevel.Required, sourceId: null),
            [],
            Context(),
            source: null);

        Assert.Equal(RequirementLevel.ConfirmWithAuthority, result.Level);
        Assert.Equal(ReasonKeys.NoVerifiedSource, result.ReasonKey);
    }

    [Fact]
    public void A_source_that_is_not_official_cannot_make_something_required()
    {
        var evaluator = new RequirementEvaluator();

        var blog = new InformationSource
        {
            Id = 99,
            Organization = "Someone's blog",
            Url = "https://example.com/blog",
            IsOfficial = false
        };

        var result = evaluator.Evaluate(
            Definition(RequirementLevel.Required, sourceId: 99),
            [],
            Context(),
            blog);

        Assert.Equal(RequirementLevel.ConfirmWithAuthority, result.Level);
    }

    [Fact]
    public void A_source_that_has_not_been_verified_still_carries_its_level()
    {
        var evaluator = new RequirementEvaluator();

        // Verification freshness is surfaced separately in the UI; it does not
        // silently change what the requirement is.
        Assert.Null(OfficialSource.LastVerifiedAt);

        var result = evaluator.Evaluate(
            Definition(RequirementLevel.Required),
            [],
            Context(),
            OfficialSource);

        Assert.Equal(RequirementLevel.Required, result.Level);
    }

    [Fact]
    public void A_malformed_condition_does_not_become_a_requirement()
    {
        var evaluator = new RequirementEvaluator();

        var conditions = new List<DocumentCondition>
        {
            new()
            {
                Id = 1,
                Attribute = string.Empty,
                Operator = ConditionOperator.Equals,
                Value = "3",
                ResultLevel = RequirementLevel.Required
            }
        };

        var result = evaluator.Evaluate(Definition(), conditions, Context(), OfficialSource);

        Assert.Equal(RequirementLevel.ConfirmWithAuthority, result.Level);
        Assert.Equal(ReasonKeys.UnsupportedCondition, result.ReasonKey);
    }

    [Fact]
    public void A_requirement_that_is_not_yet_in_force_does_not_apply()
    {
        var evaluator = new RequirementEvaluator();

        var definition = Definition(RequirementLevel.Required);
        definition.EffectiveFrom = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.FromHours(9));

        var result = evaluator.Evaluate(definition, [], Context(), OfficialSource);

        Assert.Equal(RequirementLevel.NotApplicable, result.Level);
        Assert.Equal(ReasonKeys.OutsideEffectivePeriod, result.ReasonKey);
    }

    [Fact]
    public void A_requirement_that_has_been_withdrawn_does_not_apply()
    {
        var evaluator = new RequirementEvaluator();

        var definition = Definition(RequirementLevel.Required);
        definition.EffectiveTo = new DateTimeOffset(2025, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));

        var result = evaluator.Evaluate(definition, [], Context(), OfficialSource);

        Assert.Equal(RequirementLevel.NotApplicable, result.Level);
    }

    [Theory]
    [InlineData(ConditionOperator.Equals, "Dispatch", "Dispatch", ConditionResult.Match)]
    [InlineData(ConditionOperator.Equals, "Dispatch", "DirectEmployment", ConditionResult.NoMatch)]
    [InlineData(ConditionOperator.NotEquals, "Dispatch", "DirectEmployment", ConditionResult.Match)]
    [InlineData(ConditionOperator.In, "3,4", "4", ConditionResult.Match)]
    [InlineData(ConditionOperator.In, "3,4", "2", ConditionResult.NoMatch)]
    [InlineData(ConditionOperator.NotIn, "3,4", "2", ConditionResult.Match)]
    [InlineData(ConditionOperator.GreaterThanOrEqual, "10", "10", ConditionResult.Match)]
    [InlineData(ConditionOperator.GreaterThanOrEqual, "10", "9", ConditionResult.NoMatch)]
    [InlineData(ConditionOperator.LessThanOrEqual, "3", "2", ConditionResult.Match)]
    [InlineData(ConditionOperator.IsTrue, "true", "true", ConditionResult.Match)]
    [InlineData(ConditionOperator.IsFalse, "false", "false", ConditionResult.Match)]
    [InlineData(ConditionOperator.IsTrue, "true", "false", ConditionResult.NoMatch)]
    public void Each_operator_behaves_as_documented(
        ConditionOperator op,
        string expected,
        string actual,
        ConditionResult outcome)
    {
        var condition = new DocumentCondition
        {
            Attribute = "Fact",
            Operator = op,
            Value = expected
        };

        var result = ConditionEvaluator.Evaluate(condition, Context(("Fact", actual)));

        Assert.Equal(outcome, result);
    }

    [Fact]
    public void A_numeric_comparison_against_a_missing_answer_is_undetermined()
    {
        var condition = new DocumentCondition
        {
            Attribute = RequirementAttributes.RelevantWorkExperienceYears,
            Operator = ConditionOperator.GreaterThanOrEqual,
            Value = "10"
        };

        var result = ConditionEvaluator.Evaluate(
            condition,
            Context((RequirementAttributes.RelevantWorkExperienceYears, null)));

        Assert.Equal(ConditionResult.Undetermined, result);
    }

    [Fact]
    public void Unknown_answers_on_the_profile_do_not_reach_the_rules_as_values()
    {
        var profile = new UserProfile
        {
            EmployerCategory = EmployerCategory.Unknown,
            EmploymentType = EmploymentType.Unknown,
            HasUniversityDegree = TriState.Unknown,
            RelevantWorkExperienceYears = -1
        };

        var context = RequirementContext.FromProfile(profile);

        Assert.False(context.IsKnown(RequirementAttributes.EmployerCategory));
        Assert.False(context.IsKnown(RequirementAttributes.EmploymentType));
        Assert.False(context.IsKnown(RequirementAttributes.HasUniversityDegree));
        Assert.False(context.IsKnown(RequirementAttributes.RelevantWorkExperienceYears));
    }

    [Fact]
    public void Answers_the_user_did_give_reach_the_rules()
    {
        var profile = new UserProfile
        {
            EmployerCategory = EmployerCategory.Category3,
            EmploymentType = EmploymentType.Dispatch,
            HasUniversityDegree = TriState.Yes,
            IsLanguageRelatedOccupation = TriState.No,
            RelevantWorkExperienceYears = 4
        };

        var context = RequirementContext.FromProfile(profile);

        Assert.Equal("3", context.GetValue(RequirementAttributes.EmployerCategory));
        Assert.Equal("Dispatch", context.GetValue(RequirementAttributes.EmploymentType));
        Assert.Equal("true", context.GetValue(RequirementAttributes.HasUniversityDegree));
        Assert.Equal("false", context.GetValue(RequirementAttributes.IsLanguageRelatedOccupation));
        Assert.Equal("4", context.GetValue(RequirementAttributes.RelevantWorkExperienceYears));
    }

    [Fact]
    public void The_evaluation_is_deterministic_for_the_same_inputs()
    {
        var evaluator = new RequirementEvaluator();

        var conditions = new List<DocumentCondition>
        {
            new()
            {
                Id = 1,
                Attribute = RequirementAttributes.EmployerCategory,
                Operator = ConditionOperator.In,
                Value = "3,4",
                ResultLevel = RequirementLevel.Conditional
            }
        };

        var context = Context((RequirementAttributes.EmployerCategory, "4"));

        var first = evaluator.Evaluate(Definition(), conditions, context, OfficialSource);
        var second = evaluator.Evaluate(Definition(), conditions, context, OfficialSource);

        Assert.Equal(first.Level, second.Level);
        Assert.Equal(first.ReasonKey, second.ReasonKey);
        Assert.Equal(first.MatchedConditionId, second.MatchedConditionId);
    }
}
