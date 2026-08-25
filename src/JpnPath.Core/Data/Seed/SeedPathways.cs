using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Data.Seed;

/// <summary>
/// The pathway and its stages. Only the first pathway is enabled: it must work
/// end to end before others are added.
/// </summary>
public static class SeedPathways
{
    public static IReadOnlyList<VisaPathway> All() =>
    [
        new()
        {
            Key = SeedKeys.Pathways.Gijinkoku,
            JapaneseName = "技術・人文知識・国際業務",
            EnglishName = "Engineer / Specialist in Humanities / International Services",
            BurmeseName = "အင်ဂျင်နီယာ / လူမှုသိပ္ပံ / အပြည်ပြည်ဆိုင်ရာ လုပ်ငန်း",
            DescriptionKey = "Pathway_Gijinkoku_Desc",
            SortOrder = 0,
            IsAvailable = true
        }
    ];

    public static IReadOnlyList<StageSeed> Stages() =>
    [
        new(SeedKeys.Stages.Preparation, PreparationPhase.Preparation, 0,
            "事前準備", "Preparation", "ကြိုတင်ပြင်ဆင်မှု"),

        new(SeedKeys.Stages.Employment, PreparationPhase.EmploymentOrSchool, 1,
            "就職・雇用契約", "Employment and contract", "အလုပ်အကိုင်နှင့် စာချုပ်"),

        new(SeedKeys.Stages.Coe, PreparationPhase.CertificateOfEligibility, 2,
            "在留資格認定証明書交付申請", "Certificate of Eligibility application", "နေထိုင်ခွင့် အရည်အချင်း လက်မှတ်"),

        new(SeedKeys.Stages.Visa, PreparationPhase.Visa, 3,
            "査証(ビザ)申請", "Visa application", "ဗီဇာ လျှောက်ထားမှု"),

        new(SeedKeys.Stages.Departure, PreparationPhase.Departure, 4,
            "出発準備", "Departure preparation", "ထွက်ခွာမှု ပြင်ဆင်မှု"),

        new(SeedKeys.Stages.Arrival, PreparationPhase.Arrival, 5,
            "入国・上陸手続", "Arrival procedures", "ဂျပန်သို့ ရောက်ရှိမှု"),

        new(SeedKeys.Stages.First30Days, PreparationPhase.First30Days, 6,
            "最初の30日", "First 30 days", "ပထမ ၃၀ ရက်"),

        new(SeedKeys.Stages.First90Days, PreparationPhase.First90Days, 7,
            "最初の90日", "First 90 days", "ပထမ ၉၀ ရက်")
    ];

    /// <summary>A stage described without database identifiers.</summary>
    public sealed record StageSeed(
        string Key,
        PreparationPhase Phase,
        int SortOrder,
        string JapaneseName,
        string EnglishName,
        string BurmeseName)
    {
        public Stage ToStage(int pathwayId) => new()
        {
            Key = Key,
            PathwayId = pathwayId,
            Phase = Phase,
            SortOrder = SortOrder,
            JapaneseName = JapaneseName,
            EnglishName = EnglishName,
            BurmeseName = BurmeseName,
            TitleKey = "Stage_" + Phase + "_Title",
            DescriptionKey = "Stage_" + Phase + "_Desc"
        };
    }
}
