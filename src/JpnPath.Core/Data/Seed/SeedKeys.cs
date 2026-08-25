namespace JpnPath.Core.Data.Seed;

/// <summary>
/// Stable keys for reference data. Seeding matches on these so re-seeding
/// updates official content in place and never duplicates or touches user rows.
/// </summary>
public static class SeedKeys
{
    public static class Sources
    {
        public const string Isa = "src.isa.portal";
        public const string IsaProcedures = "src.isa.procedures";
        public const string IsaResidenceStatusList = "src.isa.status-list";
        public const string IsaResidenceCard = "src.isa.residence-card";
        public const string Mofa = "src.mofa.visa";
        public const string EmbassyMyanmar = "src.embassy.myanmar";
        public const string Soumu = "src.soumu.residence-register";
        public const string DigitalAgency = "src.digital.mynumber";
        public const string Mhlw = "src.mhlw.insurance";
        public const string PensionService = "src.nenkin.pension";
        public const string NationalTaxAgency = "src.nta.tax";
        public const string NationalPoliceAgency = "src.npa.emergency";
        public const string FireAndDisasterAgency = "src.fdma.emergency";
        public const string MeteorologicalAgency = "src.jma.disaster";
    }

    public static class Pathways
    {
        public const string Gijinkoku = "pathway.gijinkoku";
    }

    public static class Stages
    {
        public const string Preparation = "stage.preparation";
        public const string Employment = "stage.employment";
        public const string Coe = "stage.coe";
        public const string Visa = "stage.visa";
        public const string Departure = "stage.departure";
        public const string Arrival = "stage.arrival";
        public const string First30Days = "stage.first30";
        public const string First90Days = "stage.first90";
    }
}
