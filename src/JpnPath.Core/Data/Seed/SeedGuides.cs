using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Data.Seed;

/// <summary>
/// Guide articles bundled with the application so the guide works with no
/// network. Articles that describe an official procedure carry the publishing
/// organization as their source and say plainly that the municipality or
/// authority decides the details.
/// </summary>
public static class SeedGuides
{
    public sealed record GuideSeed(
        string Key,
        GuideCategory Category,
        PreparationPhase RelatedPhase,
        string JapaneseTitle,
        string EnglishTitle,
        string BurmeseTitle,
        string SourceKey,
        int SortOrder)
    {
        public GuideArticle ToArticle(int? sourceId) => new()
        {
            Key = Key,
            Category = Category,
            RelatedPhase = RelatedPhase,
            JapaneseTitle = JapaneseTitle,
            EnglishTitle = EnglishTitle,
            BurmeseTitle = BurmeseTitle,
            BodyKey = "Guide_" + KeySuffix + "_Body",
            AppliesToKey = "Guide_" + KeySuffix + "_AppliesTo",
            SourceId = sourceId,
            SortOrder = SortOrder
        };

        private string KeySuffix => Key.Replace("guide.", string.Empty).Replace("-", "_");
    }

    public static IReadOnlyList<GuideSeed> All() =>
    [
        new("guide.coe-overview", GuideCategory.Immigration, PreparationPhase.CertificateOfEligibility,
            "在留資格認定証明書とは", "What the Certificate of Eligibility is",
            "နေထိုင်ခွင့် အရည်အချင်း လက်မှတ် ဆိုတာ ဘာလဲ",
            SeedKeys.Sources.IsaProcedures, 10),

        new("guide.employer-categories", GuideCategory.Immigration, PreparationPhase.EmploymentOrSchool,
            "所属機関のカテゴリー", "Employer categories explained",
            "အလုပ်ရှင် အမျိုးအစားများ",
            SeedKeys.Sources.IsaProcedures, 20),

        new("guide.visa-application", GuideCategory.Visa, PreparationPhase.Visa,
            "査証(ビザ)申請の流れ", "How the visa application works",
            "ဗီဇာ လျှောက်ထားမှု လုပ်ငန်းစဉ်",
            SeedKeys.Sources.Mofa, 30),

        new("guide.residence-status", GuideCategory.ResidenceStatus, PreparationPhase.First90Days,
            "在留資格の管理", "Managing your status of residence",
            "နေထိုင်ခွင့် အခြေအနေ စီမံခြင်း",
            SeedKeys.Sources.IsaResidenceStatusList, 40),

        new("guide.residence-card", GuideCategory.ResidenceStatus, PreparationPhase.Arrival,
            "在留カード", "The residence card",
            "နေထိုင်ခွင့် ကတ်",
            SeedKeys.Sources.IsaResidenceCard, 50),

        new("guide.city-hall-first-visit", GuideCategory.CityHall, PreparationPhase.Arrival,
            "市区町村役場での手続き", "Your first visit to the municipal office",
            "မြို့တော်ခန်း ပထမဆုံး သွားရောက်မှု",
            SeedKeys.Sources.Soumu, 60),

        new("guide.residence-registration", GuideCategory.ResidenceRegistration, PreparationPhase.Arrival,
            "住民登録(転入届)", "Registering your residence",
            "နေထိုင်သူ မှတ်ပုံတင်ခြင်း",
            SeedKeys.Sources.Soumu, 70),

        new("guide.my-number", GuideCategory.MyNumber, PreparationPhase.First30Days,
            "マイナンバー", "My Number",
            "မိုင်နံပါတ်",
            SeedKeys.Sources.DigitalAgency, 80),

        new("guide.health-insurance", GuideCategory.Healthcare, PreparationPhase.First30Days,
            "健康保険", "Health insurance",
            "ကျန်းမာရေး အာမခံ",
            SeedKeys.Sources.Mhlw, 90),

        new("guide.pension", GuideCategory.Pension, PreparationPhase.First30Days,
            "年金", "Pension",
            "ပင်စင်",
            SeedKeys.Sources.PensionService, 100),

        new("guide.bank-account", GuideCategory.Banking, PreparationPhase.Arrival,
            "銀行口座の開設", "Opening a bank account",
            "ဘဏ်အကောင့် ဖွင့်ခြင်း",
            SeedKeys.Sources.Isa, 110),

        new("guide.housing", GuideCategory.Housing, PreparationPhase.Departure,
            "住まい探し", "Finding somewhere to live",
            "အိမ်ရာ ရှာဖွေခြင်း",
            SeedKeys.Sources.Isa, 120),

        new("guide.workplace-basics", GuideCategory.Employment, PreparationPhase.First30Days,
            "職場の基本", "Workplace basics",
            "အလုပ်ခွင် အခြေခံများ",
            SeedKeys.Sources.Mhlw, 130),

        new("guide.transportation", GuideCategory.Transportation, PreparationPhase.First30Days,
            "交通機関の使い方", "Using public transport",
            "အများပိုင် သယ်ယူပို့ဆောင်မှု",
            SeedKeys.Sources.Isa, 140),

        new("guide.emergency-numbers", GuideCategory.Emergency, PreparationPhase.Arrival,
            "緊急時の連絡先", "Emergency numbers in Japan",
            "အရေးပေါ် ဖုန်းနံပါတ်များ",
            SeedKeys.Sources.NationalPoliceAgency, 150),

        new("guide.disaster-preparedness", GuideCategory.Emergency, PreparationPhase.First30Days,
            "災害への備え", "Disaster preparedness",
            "သဘာဝဘေး ကြိုတင်ပြင်ဆင်မှု",
            SeedKeys.Sources.MeteorologicalAgency, 160),

        new("guide.garbage-rules", GuideCategory.DailyLife, PreparationPhase.First30Days,
            "ごみの出し方", "Household waste rules",
            "အမှိုက် စွန့်ပစ်ခြင်း စည်းမျဉ်း",
            SeedKeys.Sources.Isa, 170),

        new("guide.taxes", GuideCategory.DailyLife, PreparationPhase.First90Days,
            "税金の基本", "Tax basics",
            "အခွန် အခြေခံများ",
            SeedKeys.Sources.NationalTaxAgency, 180)
    ];
}
