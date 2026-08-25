using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Data.Seed;

/// <summary>
/// Task templates. Tasks tied to a document inherit that document conditions, so
/// a task only appears when the underlying requirement applies to the user.
///
/// Tasks that are practical preparation rather than a legal requirement are
/// levelled as Recommended or Optional and carry no immigration claim.
/// </summary>
public static class SeedChecklists
{
    public static IReadOnlyList<ChecklistSeed> All() =>
    [
        // ---------------------------------------------------------------- Preparation
        new()
        {
            Key = "task.check-passport-validity",
            StageKey = SeedKeys.Stages.Preparation,
            TitleKey = "Task_CheckPassportValidity_Title",
            DescriptionKey = "Task_CheckPassportValidity_Desc",
            BaseRequirementLevel = RequirementLevel.Required,
            DocumentKey = "doc.passport",
            SourceKey = SeedKeys.Sources.Mofa,
            SortOrder = 10
        },
        new()
        {
            Key = "task.collect-degree-certificate",
            StageKey = SeedKeys.Stages.Preparation,
            TitleKey = "Task_CollectDegreeCertificate_Title",
            DescriptionKey = "Task_CollectDegreeCertificate_Desc",
            BaseRequirementLevel = RequirementLevel.Conditional,
            DocumentKey = "doc.degree-certificate",
            SourceKey = SeedKeys.Sources.IsaProcedures,
            SortOrder = 20
        },
        new()
        {
            Key = "task.translate-degree-certificate",
            StageKey = SeedKeys.Stages.Preparation,
            TitleKey = "Task_TranslateDegreeCertificate_Title",
            DescriptionKey = "Task_TranslateDegreeCertificate_Desc",
            BaseRequirementLevel = RequirementLevel.Conditional,
            DocumentKey = "doc.degree-certificate",
            SourceKey = SeedKeys.Sources.IsaProcedures,
            SortOrder = 30
        },
        new()
        {
            Key = "task.collect-work-experience-evidence",
            StageKey = SeedKeys.Stages.Preparation,
            TitleKey = "Task_CollectWorkExperience_Title",
            DescriptionKey = "Task_CollectWorkExperience_Desc",
            BaseRequirementLevel = RequirementLevel.Conditional,
            DocumentKey = "doc.work-experience-evidence",
            SourceKey = SeedKeys.Sources.IsaProcedures,
            SortOrder = 40
        },
        new()
        {
            Key = "task.prepare-japanese-study",
            StageKey = SeedKeys.Stages.Preparation,
            TitleKey = "Task_PrepareJapaneseStudy_Title",
            DescriptionKey = "Task_PrepareJapaneseStudy_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SortOrder = 50
        },

        // ---------------------------------------------------------------- Employment
        new()
        {
            Key = "task.receive-employment-contract",
            StageKey = SeedKeys.Stages.Employment,
            TitleKey = "Task_ReceiveEmploymentContract_Title",
            DescriptionKey = "Task_ReceiveEmploymentContract_Desc",
            BaseRequirementLevel = RequirementLevel.Required,
            DocumentKey = "doc.employment-contract",
            SourceKey = SeedKeys.Sources.IsaProcedures,
            SortOrder = 60
        },
        new()
        {
            Key = "task.ask-employer-category",
            StageKey = SeedKeys.Stages.Employment,
            TitleKey = "Task_AskEmployerCategory_Title",
            DescriptionKey = "Task_AskEmployerCategory_Desc",
            BaseRequirementLevel = RequirementLevel.Required,
            SourceKey = SeedKeys.Sources.IsaProcedures,
            SortOrder = 70
        },
        new()
        {
            Key = "task.confirm-job-description",
            StageKey = SeedKeys.Stages.Employment,
            TitleKey = "Task_ConfirmJobDescription_Title",
            DescriptionKey = "Task_ConfirmJobDescription_Desc",
            BaseRequirementLevel = RequirementLevel.Required,
            DocumentKey = "doc.job-description",
            SourceKey = SeedKeys.Sources.IsaProcedures,
            SortOrder = 80
        },

        // ---------------------------------------------------------------- COE
        new()
        {
            Key = "task.complete-coe-form",
            StageKey = SeedKeys.Stages.Coe,
            TitleKey = "Task_CompleteCoeForm_Title",
            DescriptionKey = "Task_CompleteCoeForm_Desc",
            BaseRequirementLevel = RequirementLevel.Required,
            DocumentKey = "doc.coe-application-form",
            SourceKey = SeedKeys.Sources.IsaProcedures,
            SortOrder = 100
        },
        new()
        {
            Key = "task.prepare-coe-photograph",
            StageKey = SeedKeys.Stages.Coe,
            TitleKey = "Task_PrepareCoePhotograph_Title",
            DescriptionKey = "Task_PrepareCoePhotograph_Desc",
            BaseRequirementLevel = RequirementLevel.Required,
            DocumentKey = "doc.coe-photograph",
            SourceKey = SeedKeys.Sources.IsaProcedures,
            SortOrder = 110
        },
        new()
        {
            Key = "task.collect-employer-documents",
            StageKey = SeedKeys.Stages.Coe,
            TitleKey = "Task_CollectEmployerDocuments_Title",
            DescriptionKey = "Task_CollectEmployerDocuments_Desc",
            BaseRequirementLevel = RequirementLevel.Conditional,
            DocumentKey = "doc.company-registration",
            SourceKey = SeedKeys.Sources.IsaProcedures,
            SortOrder = 120
        },
        new()
        {
            Key = "task.track-coe-progress",
            StageKey = SeedKeys.Stages.Coe,
            TitleKey = "Task_TrackCoeProgress_Title",
            DescriptionKey = "Task_TrackCoeProgress_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SourceKey = SeedKeys.Sources.Isa,
            SortOrder = 130
        },

        // ---------------------------------------------------------------- Visa
        new()
        {
            Key = "task.book-embassy-appointment",
            StageKey = SeedKeys.Stages.Visa,
            TitleKey = "Task_BookEmbassyAppointment_Title",
            DescriptionKey = "Task_BookEmbassyAppointment_Desc",
            BaseRequirementLevel = RequirementLevel.Required,
            SourceKey = SeedKeys.Sources.EmbassyMyanmar,
            SortOrder = 200
        },
        new()
        {
            Key = "task.complete-visa-form",
            StageKey = SeedKeys.Stages.Visa,
            TitleKey = "Task_CompleteVisaForm_Title",
            DescriptionKey = "Task_CompleteVisaForm_Desc",
            BaseRequirementLevel = RequirementLevel.Required,
            DocumentKey = "doc.visa-application-form",
            SourceKey = SeedKeys.Sources.Mofa,
            SortOrder = 210
        },
        new()
        {
            Key = "task.check-coe-validity",
            StageKey = SeedKeys.Stages.Visa,
            TitleKey = "Task_CheckCoeValidity_Title",
            DescriptionKey = "Task_CheckCoeValidity_Desc",
            BaseRequirementLevel = RequirementLevel.Required,
            DocumentKey = "doc.coe-original",
            SourceKey = SeedKeys.Sources.Mofa,
            SortOrder = 220
        },

        // ---------------------------------------------------------------- Departure
        new()
        {
            Key = "task.book-flight",
            StageKey = SeedKeys.Stages.Departure,
            TitleKey = "Task_BookFlight_Title",
            DescriptionKey = "Task_BookFlight_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SortOrder = 300
        },
        new()
        {
            Key = "task.confirm-accommodation",
            StageKey = SeedKeys.Stages.Departure,
            TitleKey = "Task_ConfirmAccommodation_Title",
            DescriptionKey = "Task_ConfirmAccommodation_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SortOrder = 310
        },
        new()
        {
            Key = "task.prepare-initial-money",
            StageKey = SeedKeys.Stages.Departure,
            TitleKey = "Task_PrepareInitialMoney_Title",
            DescriptionKey = "Task_PrepareInitialMoney_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SortOrder = 320
        },
        new()
        {
            Key = "task.save-emergency-contacts",
            StageKey = SeedKeys.Stages.Departure,
            TitleKey = "Task_SaveEmergencyContacts_Title",
            DescriptionKey = "Task_SaveEmergencyContacts_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SortOrder = 330
        },

        // ---------------------------------------------------------------- Arrival
        new()
        {
            Key = "task.receive-residence-card",
            StageKey = SeedKeys.Stages.Arrival,
            TitleKey = "Task_ReceiveResidenceCard_Title",
            DescriptionKey = "Task_ReceiveResidenceCard_Desc",
            BaseRequirementLevel = RequirementLevel.Required,
            DocumentKey = "doc.residence-card",
            SourceKey = SeedKeys.Sources.IsaResidenceCard,
            SortOrder = 400
        },
        new()
        {
            Key = "task.register-residence",
            StageKey = SeedKeys.Stages.Arrival,
            TitleKey = "Task_RegisterResidence_Title",
            DescriptionKey = "Task_RegisterResidence_Desc",
            BaseRequirementLevel = RequirementLevel.Required,
            DocumentKey = "doc.residence-registration",
            SourceKey = SeedKeys.Sources.Soumu,
            SortOrder = 410
        },
        new()
        {
            Key = "task.enrol-insurance-pension",
            StageKey = SeedKeys.Stages.Arrival,
            TitleKey = "Task_EnrolInsurancePension_Title",
            DescriptionKey = "Task_EnrolInsurancePension_Desc",
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            SourceKey = SeedKeys.Sources.Mhlw,
            SortOrder = 420
        },
        new()
        {
            Key = "task.open-bank-account",
            StageKey = SeedKeys.Stages.Arrival,
            TitleKey = "Task_OpenBankAccount_Title",
            DescriptionKey = "Task_OpenBankAccount_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SortOrder = 430
        },
        new()
        {
            Key = "task.get-mobile-phone",
            StageKey = SeedKeys.Stages.Arrival,
            TitleKey = "Task_GetMobilePhone_Title",
            DescriptionKey = "Task_GetMobilePhone_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SortOrder = 440
        },

        // ---------------------------------------------------------------- First 30 days
        new()
        {
            Key = "task.receive-my-number",
            StageKey = SeedKeys.Stages.First30Days,
            TitleKey = "Task_ReceiveMyNumber_Title",
            DescriptionKey = "Task_ReceiveMyNumber_Desc",
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            SourceKey = SeedKeys.Sources.DigitalAgency,
            SortOrder = 500
        },
        new()
        {
            Key = "task.learn-garbage-rules",
            StageKey = SeedKeys.Stages.First30Days,
            TitleKey = "Task_LearnGarbageRules_Title",
            DescriptionKey = "Task_LearnGarbageRules_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SortOrder = 510
        },
        new()
        {
            Key = "task.learn-commute-route",
            StageKey = SeedKeys.Stages.First30Days,
            TitleKey = "Task_LearnCommuteRoute_Title",
            DescriptionKey = "Task_LearnCommuteRoute_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SortOrder = 520
        },
        new()
        {
            Key = "task.save-local-emergency-info",
            StageKey = SeedKeys.Stages.First30Days,
            TitleKey = "Task_SaveLocalEmergencyInfo_Title",
            DescriptionKey = "Task_SaveLocalEmergencyInfo_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SourceKey = SeedKeys.Sources.FireAndDisasterAgency,
            SortOrder = 530
        },

        // ---------------------------------------------------------------- First 90 days
        new()
        {
            Key = "task.review-documents",
            StageKey = SeedKeys.Stages.First90Days,
            TitleKey = "Task_ReviewDocuments_Title",
            DescriptionKey = "Task_ReviewDocuments_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SortOrder = 600
        },
        new()
        {
            Key = "task.note-residence-card-expiry",
            StageKey = SeedKeys.Stages.First90Days,
            TitleKey = "Task_NoteResidenceCardExpiry_Title",
            DescriptionKey = "Task_NoteResidenceCardExpiry_Desc",
            BaseRequirementLevel = RequirementLevel.Required,
            DocumentKey = "doc.residence-card",
            SourceKey = SeedKeys.Sources.IsaResidenceCard,
            SortOrder = 610
        },
        new()
        {
            Key = "task.understand-tax-basics",
            StageKey = SeedKeys.Stages.First90Days,
            TitleKey = "Task_UnderstandTaxBasics_Title",
            DescriptionKey = "Task_UnderstandTaxBasics_Desc",
            BaseRequirementLevel = RequirementLevel.Recommended,
            SourceKey = SeedKeys.Sources.NationalTaxAgency,
            SortOrder = 620
        }
    ];
}
