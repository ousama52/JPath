using JpnPath.Core.Models;

namespace JpnPath.Core.Data.Seed;

/// <summary>
/// Official Japanese public bodies used as sources. Only official organizations
/// appear here. Blogs, forums and commercial immigration sites are never sources.
///
/// LastVerifiedAt is deliberately null: the bundled content was compiled from the
/// organizations listed below but has not been re-checked against the live pages
/// inside the application. The UI surfaces that state rather than implying the
/// information is confirmed current.
/// </summary>
public static class SeedSources
{
    private const string VerificationNote =
        "Bundled reference entry. Confirm the current text on the official page before relying on it.";

    public static IReadOnlyList<InformationSource> All() =>
    [
        new()
        {
            Key = SeedKeys.Sources.Isa,
            Organization = "Immigration Services Agency of Japan",
            Title = "出入国在留管理庁 (Immigration Services Agency)",
            Url = "https://www.moj.go.jp/isa/",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.IsaProcedures,
            Organization = "Immigration Services Agency of Japan",
            Title = "在留手続 (Residence procedures and application forms)",
            Url = "https://www.moj.go.jp/isa/applications/procedures/",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.IsaResidenceStatusList,
            Organization = "Immigration Services Agency of Japan",
            Title = "在留資格一覧表 (List of statuses of residence)",
            Url = "https://www.moj.go.jp/isa/applications/guide/qaq5.html",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.IsaResidenceCard,
            Organization = "Immigration Services Agency of Japan",
            Title = "在留カード (Residence card)",
            Url = "https://www.moj.go.jp/isa/applications/guide/zairyucard.html",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.Mofa,
            Organization = "Ministry of Foreign Affairs of Japan",
            Title = "ビザ (Visa information)",
            Url = "https://www.mofa.go.jp/j_info/visit/visa/",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.EmbassyMyanmar,
            Organization = "Embassy of Japan in Myanmar",
            Title = "Embassy of Japan in Myanmar",
            Url = "https://www.mm.emb-japan.go.jp/",
            Language = "en",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.Soumu,
            Organization = "Ministry of Internal Affairs and Communications",
            Title = "住民基本台帳等 (Resident registration system)",
            Url = "https://www.soumu.go.jp/main_sosiki/jichi_gyousei/c-gyousei/",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.DigitalAgency,
            Organization = "Digital Agency of Japan",
            Title = "マイナンバー (My Number)",
            Url = "https://www.digital.go.jp/policies/mynumber",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.Mhlw,
            Organization = "Ministry of Health, Labour and Welfare",
            Title = "厚生労働省 (Health insurance and labour)",
            Url = "https://www.mhlw.go.jp/",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.PensionService,
            Organization = "Japan Pension Service",
            Title = "日本年金機構 (Japan Pension Service)",
            Url = "https://www.nenkin.go.jp/",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.NationalTaxAgency,
            Organization = "National Tax Agency",
            Title = "国税庁 (National Tax Agency)",
            Url = "https://www.nta.go.jp/",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.NationalPoliceAgency,
            Organization = "National Police Agency",
            Title = "警察庁 (National Police Agency)",
            Url = "https://www.npa.go.jp/",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.FireAndDisasterAgency,
            Organization = "Fire and Disaster Management Agency",
            Title = "総務省消防庁 (Fire and Disaster Management Agency)",
            Url = "https://www.fdma.go.jp/",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        },
        new()
        {
            Key = SeedKeys.Sources.MeteorologicalAgency,
            Organization = "Japan Meteorological Agency",
            Title = "気象庁 (Japan Meteorological Agency)",
            Url = "https://www.jma.go.jp/",
            Language = "ja",
            IsOfficial = true,
            LastVerifiedAt = null,
            Notes = VerificationNote
        }
    ];
}
