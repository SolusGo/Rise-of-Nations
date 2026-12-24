using System.Text.Json;

namespace Sovereign.Core;

public enum Government
{
    Charter, Monarchy, MerchantRepublic, Commonwealth, Directorate, Confederation, Parliamentary, Theocracy,
    Oligarchy, TribalCouncil, SovereignAssembly, Meritocracy,
    EsportOrganization, FootballClub, MotorsportTeam, BoxingGym,
    Restaurant, CarBrand, ClothingStore, BankingHouse, RailwayCompany, ShipwrightGuild, MiningSyndicate, ArchitectsGuild,
    PirateRepublic, FreePort, NomadConfederacy, RangerCompact, MountainHold,
    UniversitySenate, WorkersCooperative, ResearchCollective, MunicipalLeague, AgrarianUnion, TradeUnion, ImperialBureaucracy
}
public enum GovernmentGroup { Traditional, Civic, Business, Competitive, Frontier }
public enum NationTrait
{
    Artisans, Agrarian, TradeNetwork, Surveyors, Granaries, ProfessionalArmy, Wardens, CommunalCare,
    CivicDuties, OpenCharter, RoyalEstates, CrownLevies, TradeCompacts, HarbourLedgers, PublicRelief, CivicMilitia, OfficerSchools, WarFooting, FrontierCompacts, MutualDefence,
    CommitteeWorks, PartyDiscipline, TempleGranaries, PilgrimRoads, PatricianCredit, EstateManagers, KinLabour, ClanHosts, CivicService, OpenCommons, SurveyCorps, ExaminedOfficers,
    ScrimSchedule, BroadcastRights, SupportersTrust, YouthAcademy, PitCrews, PaddockSponsors, FightCamp, LocalAthletes,
    BatchCooking, SignatureMenu, AssemblyLines, EnduranceTesting, SeasonalCollections, TailorNetwork,
    ReserveBanking, MerchantCredit, StandardTimetables, GoodsSheds, SlipwayCrews, SeasonedTimber,
    DeepShafts, StockpileContracts, PatternBooks, GrandCommissions,
    ArticlesOfShare, BoardingDrills, FreeWharves, BondedWarehouses, SeasonalGrazing, CaravanGuard,
    Trailblazers, WatchRotas, StoneTerraces, DeepVaults, PublicLectures, FacultyEndowments,
    SharedSurplus, RotatingShifts, PrototypeShops, OpenFindings, PooledPurchasing, BoroughCharters,
    SeedExchange, HarvestCommons, CollectiveBargaining, Apprenticeships, ProvincialRecords, ImperialWorks
}
public enum FlagStyle { Sunburst, Chevron, Cross, Bicolor, Tricolor, Diagonal }
public enum ArchitectureTheme { Mediterranean, Imperial, Nordic, EastAsian, Gothic, Frontier, Mercantile }
public enum NationEffect { Construction, Food, Materials, Trade, Storage, Growth, Training, Damage, Upkeep, Influence, TaxDiscontent, Happiness }
public enum AiFocus { Balanced, Commerce, Military, Frontier }

public sealed record NationProfile
{
    public const int TraitLimit = 2;
    public const int NameLimit = 28;
    public const int MottoLimit = 72;
    public const int FlagByteLimit = 1_048_576;
    public string Name { get; init; } = "Aurelia";
    public string Motto { get; init; } = "";
    public string Color { get; init; } = "#E9BA62";
    public string Accent { get; init; } = "#233040";
    public Government Government { get; init; }
    public NationTrait[] Traits { get; init; } = [];
    public FlagStyle FlagStyle { get; init; }
    public ArchitectureTheme Architecture { get; init; } = ArchitectureTheme.Mediterranean;
    public MilitaryDoctrine Doctrine { get; init; } = MilitaryDoctrine.ProfessionalArmy;
    public byte[]? FlagPng { get; init; }

    public NationProfile Clean(NationCatalog catalog)
    {
        string name = Name?.Trim() ?? "";
        string motto = Motto?.Trim() ?? "";
        if (name.Length is 0 or > NameLimit || name.Any(char.IsControl))
            throw new InvalidDataException($"Enter a nation name from 1 to {NameLimit} characters.");
        if (motto.Length > MottoLimit || motto.Any(char.IsControl))
            throw new InvalidDataException($"Enter a motto of up to {MottoLimit} characters.");
        if (!catalog.Governments.ContainsKey(Government) || !Enum.IsDefined(FlagStyle) || !Enum.IsDefined(Architecture) || !Enum.IsDefined(Doctrine))
            throw new InvalidDataException("Unknown government, flag design or architectural theme.");
        if (Traits is null || Traits.Length > TraitLimit || Traits.Distinct().Count() != Traits.Length ||
            Traits.Any(t => !catalog.Traits.ContainsKey(t)))
            throw new InvalidDataException($"Select up to {TraitLimit} distinct traits.");
        if (Traits.Any(t => catalog.Traits[t].ExclusiveTo is Government owner && owner != Government))
            throw new InvalidDataException("A selected trait belongs to a different government.");
        if (FlagPng is not null && (FlagPng.Length < 8 || FlagPng.Length > FlagByteLimit ||
            !FlagPng.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })))
            throw new InvalidDataException("The embedded flag must be a PNG of at most 1 MB.");
        return this with { Name = name, Motto = motto, Color = CleanColor(Color), Accent = CleanColor(Accent) };
    }

    private static string CleanColor(string? color)
    {
        if (color is null || color.Length != 7 || color[0] != '#' || color.Skip(1).Any(c => !Uri.IsHexDigit(c)))
            throw new InvalidDataException("A nation colour must be six hexadecimal digits.");
        return color.ToUpperInvariant();
    }
}

public class NationRule
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public Dictionary<NationEffect, float> Effects { get; set; } = [];
}

public sealed class GovernmentRule : NationRule
{
    public GovernmentGroup Group { get; set; }
    public string LeaderTitle { get; set; } = "Steward";
    public SuccessionMode Succession { get; set; }
    public int TermDays { get; set; }
    public NationTrait[] Traits { get; set; } = [];
    public float? StartingTax { get; set; }
    public float MaxTax { get; set; } = 0.4f;
    public AiFocus Focus { get; set; }
}

public sealed class TraitRule : NationRule
{
    public Government? ExclusiveTo { get; set; }
}

public sealed class NationCatalog
{
    public Dictionary<Government, GovernmentRule> Governments { get; set; } = [];
    public Dictionary<NationTrait, TraitRule> Traits { get; set; } = [];
    public NationProfile[] Defaults { get; set; } = [];

    public static NationCatalog Read(string json)
    {
        var catalog = JsonSerializer.Deserialize<NationCatalog>(json, Balance.Json);
        if (catalog is null || catalog.Defaults.Length != WorldSettings.FoundingPresets ||
            !Enum.GetValues<Government>().All(catalog.Governments.ContainsKey) ||
            !Enum.GetValues<NationTrait>().All(catalog.Traits.ContainsKey) ||
            catalog.Governments.Any(entry => entry.Value.MaxTax is < 0 or > 1 || entry.Value.StartingTax < 0 ||
                entry.Value.StartingTax > entry.Value.MaxTax || entry.Value.TermDays < 0 || entry.Value.Traits.Length < 2 ||
                entry.Value.Traits.Distinct().Count() != entry.Value.Traits.Length || entry.Value.Traits.Any(trait =>
                    !catalog.Traits.TryGetValue(trait, out var rule) || rule.ExclusiveTo is Government owner && owner != entry.Key)) ||
            catalog.Traits.Any(entry => entry.Value.ExclusiveTo is Government owner &&
                (!catalog.Governments.TryGetValue(owner, out var rule) || !rule.Traits.Contains(entry.Key))))
            throw new InvalidDataException("The nation catalog has invalid governments, traits or starting profiles.");
        catalog.Defaults = catalog.Defaults.Select(profile => profile.Clean(catalog)).ToArray();
        return catalog;
    }

    public NationProfile[] CampaignProfiles(int count, int seed, bool foundings = true)
    {
        string[] names = ["Amber Coast", "White Alder", "Sable Coast", "Juniper Vale", "Silver Sound", "Halcyon", "Ochre Hills",
            "Elm Confederacy", "Ravenford", "Tarn Republic", "Mosswater", "Gullhaven", "Copper Strand", "Violet Crown", "Windmere",
            "Briar Watch", "Ashwood", "Saffron Reach", "Royal Basin", "Redstone League"];
        string[] colors = ["#f4c83c", "#f0eee4", "#5260bd", "#38bb8b", "#95d9f6", "#d07bb9", "#e59851", "#97ac59",
            "#8d74ca", "#a6b3c4", "#7ac370", "#28bfc6", "#df7353", "#b28bda", "#e6b0cf", "#68a7e7", "#d2b486",
            "#edcc79", "#d88b97", "#c75060"];
        var governments = Enum.GetValues<Government>();
        var random = new Random(seed);
        var order = Enumerable.Range(0, names.Length).OrderBy(_ => random.Next()).ToArray();
        var profiles = new NationProfile[count];
        for (int i = 0; i < count; i++)
        {
            if (foundings && i < Defaults.Length)
            {
                profiles[i] = Defaults[i];
                continue;
            }
            int index = order[i];
            var government = governments[(i + (int)((uint)seed % governments.Length)) % governments.Length];
            var traits = Governments[government].Traits;
            int first = random.Next(traits.Length);
            profiles[i] = new NationProfile
            {
                Name = names[index], Color = colors[index], Accent = index % 2 == 0 ? "#243042" : "#3B2946",
                FlagStyle = (FlagStyle)(index % Enum.GetValues<FlagStyle>().Length),
                Architecture = (ArchitectureTheme)(i % Enum.GetValues<ArchitectureTheme>().Length),
                Doctrine = (MilitaryDoctrine)((i + index) % Enum.GetValues<MilitaryDoctrine>().Length),
                Government = government, Traits = [traits[first], traits[(first + 1) % traits.Length]]
            };
        }
        return profiles;
    }
}

public sealed class NationPolicy
{
    private readonly float[] _effects = new float[Enum.GetValues<NationEffect>().Length];
    public GovernmentRule Government { get; }

    public NationPolicy(NationCatalog catalog, NationProfile profile)
    {
        Government = catalog.Governments[profile.Government];
        Add(Government);
        foreach (var trait in profile.Traits)
            Add(catalog.Traits[trait]);
    }

    public float Adjustment(NationEffect effect) => _effects[(int)effect];
    public float Factor(NationEffect effect) => Math.Clamp(1 + Adjustment(effect), 0.3f, 2);

    private void Add(NationRule rule)
    {
        foreach (var (effect, value) in rule.Effects)
            _effects[(int)effect] += value;
    }
}
