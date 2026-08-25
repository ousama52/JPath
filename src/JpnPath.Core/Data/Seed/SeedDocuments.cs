using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Domain.Requirements;

namespace JpnPath.Core.Data.Seed;

/// <summary>
/// Reference document requirements for 技術・人文知識・国際業務.
///
/// Every entry names the official organization that publishes the requirement.
/// Entries whose exact wording or applicability could not be pinned to a specific
/// published condition use <see cref="RequirementLevel.ConfirmWithAuthority"/>
/// rather than being presented as mandatory.
///
/// Employer category rules are expressed as data conditions, never as code
/// branches, so the rule and its source stay together and stay testable.
/// </summary>
public static class SeedDocuments
{
    private const string Isa = SeedKeys.Sources.IsaProcedures;
    private const string Mofa = SeedKeys.Sources.Mofa;
    private const string Embassy = SeedKeys.Sources.EmbassyMyanmar;
    private const string IsaCard = SeedKeys.Sources.IsaResidenceCard;
    private const string Soumu = SeedKeys.Sources.Soumu;

    private const string ConfirmNote =
        "Confirm the current requirement and wording with the publishing organization before relying on it.";

    public static IReadOnlyList<DocumentSeed> All() =>
    [
        // ---------------------------------------------------------------- Preparation
        new()
        {
            Key = "doc.passport",
            StageKey = SeedKeys.Stages.Preparation,
            JapaneseName = "パスポート",
            EnglishName = "Passport",
            BurmeseName = "ပတ်စပို့",
            DescriptionKey = "Doc_Passport_Desc",
            SourceKey = Mofa,
            BaseRequirementLevel = RequirementLevel.Required,
            ProvidedBy = ProvidedBy.Authority,
            OriginalRequired = true,
            CopyRequired = true,
            IssueDateRequired = true,
            ExpiryApplicable = true,
            SortOrder = 10,
            Notes = ConfirmNote
        },
        new()
        {
            Key = "doc.degree-certificate",
            StageKey = SeedKeys.Stages.Preparation,
            JapaneseName = "卒業証明書・学位証明書",
            EnglishName = "Graduation or degree certificate",
            BurmeseName = "ဘွဲ့လက်မှတ် / ကျောင်းပြီးဆုံးမှု လက်မှတ်",
            DescriptionKey = "Doc_DegreeCertificate_Desc",
            ConditionSummaryKey = "Cond_Summary_AcademicRoute",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            ProvidedBy = ProvidedBy.School,
            OriginalRequired = true,
            CopyRequired = true,
            TranslationRequired = true,
            IssueDateRequired = true,
            SortOrder = 20,
            Notes = ConfirmNote,
            Conditions =
            [
                new(RequirementAttributes.HasUniversityDegree, ConditionOperator.IsTrue, "true",
                    RequirementLevel.Required, "Cond_HasDegree_Explain", 0),
                new(RequirementAttributes.HasUniversityDegree, ConditionOperator.IsFalse, "false",
                    RequirementLevel.NotApplicable, "Cond_NoDegree_Explain", 1)
            ]
        },
        new()
        {
            Key = "doc.work-experience-evidence",
            StageKey = SeedKeys.Stages.Preparation,
            JapaneseName = "在職証明書・職歴を証明する文書",
            EnglishName = "Employment history evidence",
            BurmeseName = "အလုပ်အတွေ့အကြုံ သက်သေခံစာ",
            DescriptionKey = "Doc_WorkExperience_Desc",
            ConditionSummaryKey = "Cond_Summary_ExperienceRoute",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            ProvidedBy = ProvidedBy.Employer,
            OriginalRequired = true,
            TranslationRequired = true,
            SortOrder = 30,
            Notes = ConfirmNote,
            Conditions =
            [
                // Relied upon when the applicant does not hold a relevant degree.
                new(RequirementAttributes.HasUniversityDegree, ConditionOperator.IsFalse, "false",
                    RequirementLevel.Conditional, "Cond_NoDegreeUseExperience_Explain", 0),
                new(RequirementAttributes.HasUniversityDegree, ConditionOperator.IsTrue, "true",
                    RequirementLevel.Recommended, "Cond_DegreeExperienceOptional_Explain", 1)
            ]
        },
        new()
        {
            Key = "doc.professional-qualification",
            StageKey = SeedKeys.Stages.Preparation,
            JapaneseName = "資格・免許を証明する文書",
            EnglishName = "Professional qualification evidence",
            BurmeseName = "အသက်မွေးဝမ်းကြောင်း အရည်အချင်း သက်သေခံစာ",
            DescriptionKey = "Doc_ProfessionalQualification_Desc",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            ProvidedBy = ProvidedBy.Authority,
            CopyRequired = true,
            TranslationRequired = true,
            SortOrder = 40,
            Notes = ConfirmNote,
            Conditions =
            [
                new(RequirementAttributes.HasProfessionalQualification, ConditionOperator.IsTrue, "true",
                    RequirementLevel.Recommended, "Cond_HasQualification_Explain", 0),
                new(RequirementAttributes.HasProfessionalQualification, ConditionOperator.IsFalse, "false",
                    RequirementLevel.NotApplicable, "Cond_NoQualification_Explain", 1)
            ]
        },
        new()
        {
            Key = "doc.japanese-language-evidence",
            StageKey = SeedKeys.Stages.Preparation,
            JapaneseName = "日本語能力を証明する文書",
            EnglishName = "Japanese language ability evidence",
            BurmeseName = "ဂျပန်စာ အရည်အချင်း သက်သေခံစာ",
            DescriptionKey = "Doc_JapaneseLanguage_Desc",
            ConditionSummaryKey = "Cond_Summary_LanguageWork",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            ProvidedBy = ProvidedBy.Authority,
            CopyRequired = true,
            SortOrder = 50,
            Notes = ConfirmNote,
            Conditions =
            [
                new(RequirementAttributes.IsLanguageRelatedOccupation, ConditionOperator.IsTrue, "true",
                    RequirementLevel.Conditional, "Cond_LanguageWork_Explain", 0),
                new(RequirementAttributes.HasJapaneseLanguageCertificate, ConditionOperator.IsTrue, "true",
                    RequirementLevel.Recommended, "Cond_HasLanguageCert_Explain", 1),
                new(RequirementAttributes.IsLanguageRelatedOccupation, ConditionOperator.IsFalse, "false",
                    RequirementLevel.Optional, "Cond_NotLanguageWork_Explain", 2)
            ]
        },

        // ---------------------------------------------------------------- Employment
        new()
        {
            Key = "doc.employment-contract",
            StageKey = SeedKeys.Stages.Employment,
            JapaneseName = "労働条件を明示する文書(雇用契約書等)",
            EnglishName = "Document stating the working conditions",
            BurmeseName = "အလုပ်ခွင် အခြေအနေ ဖော်ပြသည့် စာချုပ်",
            DescriptionKey = "Doc_EmploymentContract_Desc",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.Required,
            ProvidedBy = ProvidedBy.Employer,
            OriginalRequired = true,
            CopyRequired = true,
            SortOrder = 60,
            Notes = ConfirmNote
        },
        new()
        {
            Key = "doc.job-description",
            StageKey = SeedKeys.Stages.Employment,
            JapaneseName = "申請人の活動内容等を明らかにする資料",
            EnglishName = "Material clarifying the work the applicant will perform",
            BurmeseName = "လုပ်ငန်းတာဝန် ရှင်းလင်းချက်",
            DescriptionKey = "Doc_JobDescription_Desc",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.Required,
            ProvidedBy = ProvidedBy.Employer,
            CopyRequired = true,
            SortOrder = 70,
            Notes = ConfirmNote
        },
        new()
        {
            Key = "doc.dispatch-arrangement",
            StageKey = SeedKeys.Stages.Employment,
            JapaneseName = "派遣に関する資料",
            EnglishName = "Material about the dispatch arrangement",
            BurmeseName = "စေလွှတ်ခြင်း ဆိုင်ရာ စာရွက်စာတမ်း",
            DescriptionKey = "Doc_DispatchArrangement_Desc",
            ConditionSummaryKey = "Cond_Summary_Dispatch",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            ProvidedBy = ProvidedBy.Employer,
            CopyRequired = true,
            SortOrder = 80,
            Notes = ConfirmNote,
            Conditions =
            [
                new(RequirementAttributes.EmploymentType, ConditionOperator.Equals, "Dispatch",
                    RequirementLevel.Conditional, "Cond_Dispatch_Explain", 0),
                new(RequirementAttributes.EmploymentType, ConditionOperator.In, "DirectEmployment,Contract",
                    RequirementLevel.NotApplicable, "Cond_NotDispatch_Explain", 1)
            ]
        },

        // ---------------------------------------------------------------- COE
        new()
        {
            Key = "doc.coe-application-form",
            StageKey = SeedKeys.Stages.Coe,
            JapaneseName = "在留資格認定証明書交付申請書",
            EnglishName = "Application for Certificate of Eligibility",
            BurmeseName = "နေထိုင်ခွင့် အရည်အချင်း လက်မှတ် လျှောက်လွှာ",
            DescriptionKey = "Doc_CoeApplicationForm_Desc",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.Required,
            ProvidedBy = ProvidedBy.Applicant,
            OriginalRequired = true,
            SortOrder = 100,
            Notes = ConfirmNote
        },
        new()
        {
            Key = "doc.coe-photograph",
            StageKey = SeedKeys.Stages.Coe,
            JapaneseName = "写真",
            EnglishName = "Photograph",
            BurmeseName = "ဓာတ်ပုံ",
            DescriptionKey = "Doc_CoePhotograph_Desc",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.Required,
            ProvidedBy = ProvidedBy.Applicant,
            OriginalRequired = true,
            IssueDateRequired = true,
            MaximumAgeDays = 90,
            SortOrder = 110,
            Notes = ConfirmNote
        },
        new()
        {
            Key = "doc.coe-return-envelope",
            StageKey = SeedKeys.Stages.Coe,
            JapaneseName = "返信用封筒",
            EnglishName = "Self-addressed return envelope",
            BurmeseName = "ပြန်ပို့ရန် စာအိတ်",
            DescriptionKey = "Doc_CoeReturnEnvelope_Desc",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            ProvidedBy = ProvidedBy.Applicant,
            SortOrder = 120,
            Notes = "Whether an envelope is needed depends on how the application is submitted. " + ConfirmNote
        },
        new()
        {
            Key = "doc.company-listing-evidence",
            StageKey = SeedKeys.Stages.Coe,
            JapaneseName = "上場していることを証明する文書等",
            EnglishName = "Evidence that the organization is listed or publicly funded",
            BurmeseName = "ကုမ္ပဏီ စာရင်းဝင်မှု သက်သေခံစာ",
            DescriptionKey = "Doc_CompanyListing_Desc",
            ConditionSummaryKey = "Cond_Summary_Category1",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            ProvidedBy = ProvidedBy.Employer,
            CopyRequired = true,
            SortOrder = 130,
            Notes = ConfirmNote,
            Conditions =
            [
                new(RequirementAttributes.EmployerCategory, ConditionOperator.Equals, "1",
                    RequirementLevel.Conditional, "Cond_Category1_Explain", 0),
                new(RequirementAttributes.EmployerCategory, ConditionOperator.In, "2,3,4",
                    RequirementLevel.NotApplicable, "Cond_NotCategory1_Explain", 1)
            ]
        },
        new()
        {
            Key = "doc.withholding-tax-summary",
            StageKey = SeedKeys.Stages.Coe,
            JapaneseName = "前年分の給与所得の源泉徴収票等の法定調書合計表",
            EnglishName = "Previous year statutory report summary of withholding tax",
            BurmeseName = "ယမန်နှစ် အခွန်ဖြတ်တောက်မှု စုစုပေါင်း စာရင်း",
            DescriptionKey = "Doc_WithholdingTaxSummary_Desc",
            ConditionSummaryKey = "Cond_Summary_Category2Or3",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            ProvidedBy = ProvidedBy.Employer,
            CopyRequired = true,
            SortOrder = 140,
            Notes = ConfirmNote,
            Conditions =
            [
                new(RequirementAttributes.EmployerCategory, ConditionOperator.In, "2,3",
                    RequirementLevel.Conditional, "Cond_Category2Or3_Explain", 0),
                new(RequirementAttributes.EmployerCategory, ConditionOperator.In, "1,4",
                    RequirementLevel.NotApplicable, "Cond_NotCategory2Or3_Explain", 1)
            ]
        },
        new()
        {
            Key = "doc.company-registration",
            StageKey = SeedKeys.Stages.Coe,
            JapaneseName = "登記事項証明書",
            EnglishName = "Certificate of registered matters of the company",
            BurmeseName = "ကုမ္ပဏီ မှတ်ပုံတင် သက်သေခံစာ",
            DescriptionKey = "Doc_CompanyRegistration_Desc",
            ConditionSummaryKey = "Cond_Summary_Category3Or4",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            ProvidedBy = ProvidedBy.Employer,
            OriginalRequired = true,
            IssueDateRequired = true,
            SortOrder = 150,
            Notes = ConfirmNote,
            Conditions =
            [
                new(RequirementAttributes.EmployerCategory, ConditionOperator.In, "3,4",
                    RequirementLevel.Conditional, "Cond_Category3Or4_Explain", 0),
                new(RequirementAttributes.EmployerCategory, ConditionOperator.In, "1,2",
                    RequirementLevel.NotApplicable, "Cond_NotCategory3Or4_Explain", 1)
            ]
        },
        new()
        {
            Key = "doc.company-financial-statements",
            StageKey = SeedKeys.Stages.Coe,
            JapaneseName = "直近の年度の決算文書の写し",
            EnglishName = "Copy of the most recent financial statements",
            BurmeseName = "နောက်ဆုံးနှစ် ဘဏ္ဍာရေး အစီရင်ခံစာ",
            DescriptionKey = "Doc_CompanyFinancials_Desc",
            ConditionSummaryKey = "Cond_Summary_Category3Or4",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            ProvidedBy = ProvidedBy.Employer,
            CopyRequired = true,
            SortOrder = 160,
            Notes = ConfirmNote,
            Conditions =
            [
                new(RequirementAttributes.EmployerCategory, ConditionOperator.In, "3,4",
                    RequirementLevel.Conditional, "Cond_Category3Or4_Explain", 0),
                new(RequirementAttributes.EmployerCategory, ConditionOperator.In, "1,2",
                    RequirementLevel.NotApplicable, "Cond_NotCategory3Or4_Explain", 1)
            ]
        },
        new()
        {
            Key = "doc.company-business-outline",
            StageKey = SeedKeys.Stages.Coe,
            JapaneseName = "事業内容を明らかにする資料",
            EnglishName = "Material clarifying the business of the organization",
            BurmeseName = "လုပ်ငန်း အကြောင်း ရှင်းလင်းချက်",
            DescriptionKey = "Doc_CompanyBusinessOutline_Desc",
            ConditionSummaryKey = "Cond_Summary_Category3Or4",
            SourceKey = Isa,
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            ProvidedBy = ProvidedBy.Employer,
            CopyRequired = true,
            SortOrder = 170,
            Notes = ConfirmNote,
            Conditions =
            [
                new(RequirementAttributes.EmployerCategory, ConditionOperator.In, "3,4",
                    RequirementLevel.Conditional, "Cond_Category3Or4_Explain", 0),
                new(RequirementAttributes.EmployerCategory, ConditionOperator.In, "1,2",
                    RequirementLevel.NotApplicable, "Cond_NotCategory3Or4_Explain", 1)
            ]
        },
        new()
        {
            Key = "doc.organization-representative-declaration",
            StageKey = SeedKeys.Stages.Coe,
            JapaneseName = "所属機関の代表者による申告書",
            EnglishName = "Declaration by the representative of the organization",
            BurmeseName = "အဖွဲ့အစည်း ကိုယ်စားလှယ် ကြေညာစာ",
            DescriptionKey = "Doc_RepresentativeDeclaration_Desc",
            ConditionSummaryKey = "Cond_Summary_Category3Or4",
            SourceKey = Isa,
            // Level intentionally left as ConfirmWithAuthority: the applicability of
            // this declaration was not confirmed against a published condition.
            BaseRequirementLevel = RequirementLevel.ConfirmWithAuthority,
            ProvidedBy = ProvidedBy.Employer,
            OriginalRequired = true,
            EffectiveFrom = new DateTimeOffset(2026, 4, 15, 0, 0, 0, TimeSpan.FromHours(9)),
            SortOrder = 180,
            Notes = "Applicability and effective date must be confirmed with the Immigration Services Agency.",
            Conditions =
            [
                new(RequirementAttributes.EmployerCategory, ConditionOperator.In, "3,4",
                    RequirementLevel.ConfirmWithAuthority, "Cond_Category3Or4_ConfirmExplain", 0),
                new(RequirementAttributes.EmployerCategory, ConditionOperator.In, "1,2",
                    RequirementLevel.NotApplicable, "Cond_NotCategory3Or4_Explain", 1)
            ]
        },

        // ---------------------------------------------------------------- Visa
        new()
        {
            Key = "doc.visa-application-form",
            StageKey = SeedKeys.Stages.Visa,
            JapaneseName = "査証申請書",
            EnglishName = "Visa application form",
            BurmeseName = "ဗီဇာ လျှောက်လွှာ",
            DescriptionKey = "Doc_VisaApplicationForm_Desc",
            SourceKey = Mofa,
            BaseRequirementLevel = RequirementLevel.Required,
            ProvidedBy = ProvidedBy.Applicant,
            OriginalRequired = true,
            SortOrder = 200,
            Notes = ConfirmNote
        },
        new()
        {
            Key = "doc.coe-original",
            StageKey = SeedKeys.Stages.Visa,
            JapaneseName = "在留資格認定証明書(原本)",
            EnglishName = "Certificate of Eligibility, original",
            BurmeseName = "နေထိုင်ခွင့် အရည်အချင်း လက်မှတ် မူရင်း",
            DescriptionKey = "Doc_CoeOriginal_Desc",
            SourceKey = Mofa,
            BaseRequirementLevel = RequirementLevel.Required,
            ProvidedBy = ProvidedBy.Authority,
            OriginalRequired = true,
            CopyRequired = true,
            IssueDateRequired = true,
            ExpiryApplicable = true,
            SortOrder = 210,
            Notes = "The certificate has a validity period. " + ConfirmNote
        },
        new()
        {
            Key = "doc.visa-photograph",
            StageKey = SeedKeys.Stages.Visa,
            JapaneseName = "写真(査証用)",
            EnglishName = "Photograph for the visa application",
            BurmeseName = "ဗီဇာအတွက် ဓာတ်ပုံ",
            DescriptionKey = "Doc_VisaPhotograph_Desc",
            SourceKey = Embassy,
            BaseRequirementLevel = RequirementLevel.Required,
            ProvidedBy = ProvidedBy.Applicant,
            OriginalRequired = true,
            IssueDateRequired = true,
            MaximumAgeDays = 180,
            SortOrder = 220,
            Notes = "Photograph specifications are set by the embassy or consulate. " + ConfirmNote
        },

        // ---------------------------------------------------------------- Arrival
        new()
        {
            Key = "doc.residence-card",
            StageKey = SeedKeys.Stages.Arrival,
            JapaneseName = "在留カード",
            EnglishName = "Residence card",
            BurmeseName = "နေထိုင်ခွင့် ကတ်",
            DescriptionKey = "Doc_ResidenceCard_Desc",
            SourceKey = IsaCard,
            BaseRequirementLevel = RequirementLevel.Required,
            ProvidedBy = ProvidedBy.Authority,
            OriginalRequired = true,
            IssueDateRequired = true,
            ExpiryApplicable = true,
            SortOrder = 300,
            Notes = ConfirmNote
        },
        new()
        {
            Key = "doc.residence-registration",
            StageKey = SeedKeys.Stages.Arrival,
            JapaneseName = "住民登録(転入届)",
            EnglishName = "Resident registration at the municipal office",
            BurmeseName = "နေထိုင်သူ မှတ်ပုံတင်",
            DescriptionKey = "Doc_ResidenceRegistration_Desc",
            SourceKey = Soumu,
            BaseRequirementLevel = RequirementLevel.Required,
            ProvidedBy = ProvidedBy.Authority,
            IssueDateRequired = true,
            SortOrder = 310,
            Notes = "The municipality decides the exact procedure and period. " + ConfirmNote
        }
    ];
}
