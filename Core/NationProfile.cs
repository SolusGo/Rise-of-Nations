using System.Text.Json;

namespace Sovereign.Core;

public enum Government
{
    Charter, Monarchy, MerchantRepublic, Commonwealth, Directorate, Confederation, Parliamentary, Theocracy,
    Oligarchy, TribalCouncil, SovereignAssembly, Meritocracy,
    EsportOrganization, FootballClub, MotorsportTeam, BoxingGym,
    Restaurant, CarBrand, ClothingStore, BankingHouse, RailwayCompany, ShipwrightGuild, MiningSyndicate, ArchitectsGuild,
    PirateRepublic, FreePort, NomadConfederacy, RangerCompact, MountainHold,
    UniversitySenate, WorkersCooperative, ResearchCollective, MunicipalLeague, AgrarianUnion, TradeUnion, ImperialBureaucracy,
    FeudalEmpire, GrandDuchy, ElectiveKingdom, CityState, ConstitutionalMonarchy, FederalRepublic, DirectDemocracy,
    JudicialRepublic, SortitionSenate, Stratocracy, FortressCommand, MercenaryCompany, KnightlyOrder,
    ArcherBrotherhood, SiegeGuild, BorderLegion, PeoplesMilitia, RoyalGuard, Admiralty, IslandFederation,
    HanseaticLeague, WhalingFleet, LighthouseCompact, RiverRepublic, NavalArsenal, PearlPrincipality, FloatingCity,
    MonasticOrder, TempleCity, OracleCouncil, PilgrimLeague, SacredDynasty, HospitallerState, ReformSynod,
    ShrineFederation, ArchivePriesthood, Technocracy, MedicalCollege, AstronomersCircle, AcademyOfEngineers,
    BotanicalSociety, CartographersGuild, InventorsUnion, CyberneticRepublic, SpaceAgency, TheatreRepublic,
    MusicConservatory, FilmStudio, NewspaperSyndicate, StreamingNetwork, WritersRepublic, GameStudio, MuseumTrust,
    FashionHouse, SteelConsortium, ConstructionFirm, CourierCompany, GlassmakersGuild, TimberCompany,
    AirlineAlliance, SoftwareCooperative, EnergyUtility, AuctionExchange, BakersGuild, TeaHouse, CoffeeRoasters,
    OrchardLeague, FisherfolkCouncil, DairyCooperative, VineyardRepublic, SpiceCompany, CulinaryAcademy,
    BasketballClub, BaseballFranchise, RugbyUnion, IceHockeyClub, CyclingFederation, CricketBoard, ChessFederation,
    WrestlingLeague, RacingStable, DesertCaravan, HighlandClans, ForestWardens, OasisConfederacy, TundraCommune,
    VolcanicEnclave, WetlandCompact, SteppeKhanate, ArcticExpedition, ThievesGuild, SmugglerRing, BanditKingdom,
    FreebootersLeague, UndergroundRepublic, ExilesCouncil, BountyHunters, ShadowCabinet, SalvageSyndicate,
    DragonCourt, WizardCouncil, DwarvenKingdom, ElvenCourt, OrcWarband, AlchemistsLodge, UndeadDominion,
    SkyMonastery, AdventurersGuild
}
public enum GovernmentGroup
{
    Traditional, Civic, Business, Competitive, Frontier, Military, Maritime, Faith, Science, Arts, Industry, Food, Outlaws, Fantasy
}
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
    SeedExchange, HarvestCommons, CollectiveBargaining, Apprenticeships, ProvincialRecords, ImperialWorks,
    CommonWorkshop, OpenPastures, PalaceGuard, RoyalMint, ConvoyInsurance, FactorHouses, PublicClinics,
    CitizenBuilders, FieldHospitals, SiegeCommand, TrappersRights, RidgeBeacons, HousingAct, AuditedBudgets,
    SanctuaryRights, SacredVigils, PrivateEstates, PatronGuard, ElderHealers, WarPaths, JuryDuty, LandAllotments,
    CivilEngineers, OpenExams, ReplayAnalysis, SpeedrunLeague, AwayFixtures, VolunteerCoaches, RallyNavigation,
    PrecisionEngines, Cutmen, Counterpunch, SoupKitchens, ForagerMenu, FleetContracts, StampingPresses, WinterCoats,
    FashionHouses, MortgageBonds, DepositGuarantee, TrackGangs, SignalRooms, NavalArchitects, SeaTrials,
    Stonecutters, SafetyCages, FlyingButtresses, ModelDistricts, PrizeCrews, SmugglerCoves, PilotHouses,
    CargoAuctions, PackTrains, HorseArchers, Longbows, ForestMedicine, TunnelGangs, PassWardens, TeachingWard,
    GraduateSurveyors, SafetyStewards, SharedTools, LabApprentices, FieldStations, PublicHousing, CivicLibraries,
    CropRotation, PasturePaths, EightHourDay, ToolCommittees, TaxRegisters, ImperialCouriers, MarcherLords,
    FealtyOaths, TenantFarms, RoyalSurvey, DucalStables, ManorHouse, CrownOrchards, CourtFestivals, RoyalMoot,
    KnightlyOrders, BurgherRights, RoyalPost, CivicSquares, StoneQuays, CitizenWatch, MarketArches, CivilList,
    RoyalAssent, PeerReview, FreeSubjects, StateGrants, LandRegistry, ReserveCorps, OpenBorders, RecallVote,
    OpenForum, MutualAid, MilitiaBallots, CaseLaw, CourtCircuit, TitleDeeds, PrisonReform, CitizenPanels, EqualLots,
    CensusDay, DutyRoster, StaffCollege, SteelPhalanx, BaggageTrain, WarTaxes, MurderHoles, StoneCurtain, Sappers,
    GateGuard, PaidBlades, ContractBrokers, VeteranMedics, FlyingColumn, ShieldBrothers, ChapterHouses,
    Hospitallers, LanceDrills, YewGroves, LongDraw, VolleyPractice, WatchPerches, Counterweight, FieldForges,
    MantletCrews, BreachTeams, SignalFires, WagonForts, ForcedMarch, PioneerRoads, HomeGuard, DrillSquares,
    FarmReserves, AidStations, PalaceArmour, RoyalStandard, CeremonialDuty, VeteranPensions, DryDocks, Marines,
    SailmakerCorps, CoastBatteries, CoralHarbours, TideCharts, IslandMarkets, ShoreFarms, CountingRooms,
    HerringCasks, PilotGuild, TimberExchange, HarpoonTeams, LongVoyages, SaltRations, BoatyardQuotas, LensGrinders,
    SignalFlags, ShorePatrol, BeaconMasonry, FerryRights, BargePoles, LeveeLabour, WaterMeadows, KeelBlocks,
    FoundryOrders, ChainBooms, FleetRepairs, DiversLodges, ShellCurrency, ReefPilots, HarbourGardens,
    PontoonBuilders, FloatingBazaar, WaterCisterns, SalvageBarges, Scriptorium, HerbGardens, SilentHours,
    AbbeyMills, ProcessionalWay, VotiveGifts, StoneAltars, SanctuaryGuards, StarCharts, DivineTruce, SacredGroves,
    PropheticMarch, HostelNetwork, Wayfinders, AlmsChests, RoadsideMarkets, SolarCalendar, PriestEngineers,
    RoyalRituals, TempleGuard, FieldSurgeons, OrphanHouses, HerbalLore, MercyKitchens, VernacularPress,
    ParishGrants, LayCouncils, ConscienceVote, SacredSprings, TerraceShrines, HarvestFeasts, VotiveArchers,
    StoneTablets, Illumination, LineageRolls, VaultCustodians, AutomationLab, PlanningBureau, DataCommons,
    ExpertCadre, WardRounds, PublicHygiene, ClinicalTrials, RuralClinics, NightObservatory, LunarAlmanac,
    CelestialBearings, HorizonBeacons, BridgeTrusses, LoadTesting, MasonsSchool, Prefabrication, SeedMissions,
    GraftingHouses, GardenSchools, HealingRoots, ReliefMaps, BoundaryMarkers, SurveyParties, PilotAtlases,
    PrizeChallenges, SpareParts, MachineTools, OpenLicences, PredictiveFreight, AdaptiveTraining, GridRedundancy,
    ProcessControl, MissionControl, LaunchComplex, TestPilots, LifeSupport, TouringTroupe, OpenAuditions,
    Stagehands, MaskWorkshops, ChoirSchools, MarchingBands, PublicConcerts, ViolinMakers, LocationScouts,
    SetBuilders, BoxOffice, StuntDoubles, Couriers, Investigations, PrintingPresses, ForeignBureau, LiveCoverage,
    FanModerators, ArchiveServers, RemoteStudios, EpicCycles, OpenLibraries, PublicReadings, PaperMills,
    Playtesting, LaunchWindow, ModdingTools, SpeedTrials, RestorationLab, PublicExhibits, DigPermits, ArchiveRooms,
    RunwayShows, AtelierSchools, FabricStores, BoutiqueDistricts, BlastFurnaces, ArmourPlate, ScrapExchange,
    RailSteel, SurveyOffice, ModularHomes, PublicTenders, ConcreteCrews, RelayStations, PriorityMail, RouteManuals,
    ParcelDepots, LensWorkshops, FurnaceTeams, WindowContracts, SandPits, RiverDrives, SawmillLines, TimberFrames,
    Replanting, ExpressCargo, PilotTraining, TerminalHalls, SafetyInspections, PeerTesting, FreeUpdates,
    BuildServers, TrainingLabs, LineCrews, CoalDepots, GridPlanning, PublicLighting, OpenBids, EstateLots,
    CollectorsFair, BondedCarriers, DawnOvens, BreadTokens, Millwrights, DeliveryRounds, TeaGardens, QuietService,
    CaravanTea, TeaScholars, MorningShift, PublicDebate, TradeBlends, RoasterySchool, FruitCellars, BeeGardens,
    PruningCrews, SpringFairs, NetMenders, FishMarkets, Smokehouses, ReefCharts, ButterChurns, CalfRearing,
    MilkDeliveries, CommonPastures, TerracedVines, CellarReserves, VintageAuctions, HarvestSongs, SpiceGardens,
    OceanRoutes, TradingForts, RareSeasonings, TestKitchens, SchoolMeals, PreservesLab, MarketTastings, FastBreak,
    ShootingClinic, DraftCombine, SeasonTickets, FarmSystem, SluggerSchool, BullpenRest, AwaySeries, ScrumPacks,
    TouchlineMedics, ClubhouseFunds, JuniorLeagues, CheckingLine, RinkCrews, PowerPlay, GoalieCamp, MountainStage,
    TeamPursuit, RoadMarshals, SupportCars, PracticeNets, PavilionClubs, TeaInterval, TouringSquad, OpeningTheory,
    EndgameStudy, ClockDiscipline, DefensiveLines, TagTeams, ArenaBuilders, RingDoctors, TitleCircuit, FoalPastures,
    RouteRiders, BreedingRecords, RaceDay, WellKeepers, PackSaddles, SunCompass, DuneMarkets, HillForts, ClanFeasts,
    QuarryPaths, HighlandCharge, CoppiceRotation, ForestBows, TrailMedicine, WoodlandLodges, CanalCrews, DateGroves,
    WaterRations, Caravanserais, InsulatedHomes, SnowTrails, WinterCaches, LongNightStories, ObsidianEdges,
    AshFields, StoneShelters, ThermalForges, ReedBarges, StiltHomes, MarshPatrol, HeronGrounds, MountedArchers,
    PastureRights, CampFollowers, RapidMuster, IcePilots, PolarStores, ShelterCrews, WeatherLogs, FenceNetwork,
    SilentRunners, SafeHouses, Locksmiths, FalseHolds, NightLandings, BackAlleys, SecretAuctions, AmbushDrills,
    HillHideouts, SpoilsOfWar, RovingCamps, LetterOfMarque, BoardingAxes, ShipsCarpenter, QuietAnchorages,
    TunnelMaps, SecretBallots, Barricades, CourierCells, RefugeeClinics, FreshStarts, NewHomesteads, MemoryKeepers,
    TrackingHounds, MarksmanTrials, WarrantFees, FieldDressings, CipherClerks, Disguises, SilentContracts,
    Counterwatch, ScrapSorters, WreckDivers, RepairDepots, RubbleQuarries, DragonHoard, EmberForges, ScaledGuard,
    WingScouts, SpellLibraries, RuneWalls, ArcaneScouts, AlchemyLab, RunicAnvils, DeepGalleries, UndergroundHomes,
    ShieldHalls, SilverBows, SacredCanopy, MoonWells, LivingBridges, WarDrums, IronTusks, SiegeBeasts, HuntingPacks,
    ElixirGuild, Transmutation, GlassRetorts, SulphurContracts, BoneRamparts, GraveWatch, DeathMarch, SilentLegion,
    CloudPaths, BreathingArts, BellSchools, TerraceOrchards, QuestBoards, DungeonMaps, CampfireStories,
    PotionPouches
}
public enum FlagStyle { Sunburst, Chevron, Cross, Bicolor, Tricolor, Diagonal }
// Persisted in campaigns, presets, ruins and reconnaissance. Keep the original IDs.
public enum ArchitectureTheme
{
    Mediterranean = 0, Imperial = 1, Nordic = 2, EastAsian = 3, Gothic = 4, Frontier = 5, Mercantile = 6,
    Alpine = 7, Tudor = 8, Fachwerk = 9, Walser = 10, BlackForest = 11,
    Dutch = 12, Hanseatic = 13, Flemish = 14, Norman = 15, Irish = 16,
    Cycladic = 17, Venetian = 18, Tuscan = 19, Andalusian = 20, Provencal = 21,
    Byzantine = 22, Ottoman = 23, Persian = 24, Moorish = 25, Levantine = 26,
    Sahelian = 27, Kasbah = 28, Nubian = 29, Swahili = 30, Yemeni = 31,
    Rajput = 32, Mughal = 33, Kerala = 34, Bengali = 35, Dravidian = 36,
    Machiya = 37, Hanok = 38, Hakka = 39, Jiangnan = 40, Tibetan = 41,
    Balinese = 42, Minangkabau = 43, Khmer = 44, Thai = 45, Polynesian = 46,
    Pueblo = 47, Maya = 48, Inca = 49, Hacienda = 50, Caribbean = 51,
    ArtDeco = 52, Bauhaus = 53, Brutalist = 54, Solarium = 55, GardenCity = 56,
}
public enum NationEffect { Construction, Food, Materials, Trade, Storage, Growth, Training, Damage, Upkeep, Influence, TaxDiscontent, Happiness,
    Research, Industry, Recovery, Housebuilding, Fortification, Roadworks, Repairs, Timber,
    Quarrying, IronMining, Archery, Infantry, TowerDamage, March, Hauling, Shipbuilding,
    Sailing, Foraging, Siege, FarmBuilding, CivicBuilding, Harvest, Scouting }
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
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? OriginId { get; init; }

    // Before 0.11.198 the first twelve governments' signatures could survive
    // a change of regime. Allow those exact legacy selections on restore only.
    private NationTrait[]? Inherited { get; init; }

    internal NationProfile Restore(NationCatalog catalog)
    {
        if (Traits is null || Government > Government.ImperialBureaucracy) return Clean(catalog);
        var inherited = Traits.Where(t => t is >= NationTrait.CivicDuties and <= NationTrait.ExaminedOfficers &&
            catalog.Traits[t].ExclusiveTo != Government).ToArray();
        return (inherited.Length == 0 ? this : this with { Inherited = inherited }).Clean(catalog);
    }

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
        if (Traits.Any(t => catalog.Traits[t].ExclusiveTo is Government owner && owner != Government && Inherited?.Contains(t) != true))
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
    public const int SignatureCount = 4;
    public Dictionary<NationEffect, float> PairBonus { get; set; } = [];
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
    // Only the three founders have origin-specific discoveries and legacy seat IDs.
    public NationProfile[] Defaults { get; set; } = [];
    public NationProfile[] Presets { get; set; } = [];

    public static NationCatalog Read(string json)
    {
        static bool BadEffects(Dictionary<NationEffect, float> effects) => effects.Any(e =>
            !Enum.IsDefined(e.Key) || !float.IsFinite(e.Value) || e.Value == 0 ||
            Math.Abs(e.Value) > (e.Key == NationEffect.Happiness ? 15 : .6f));
        var catalog = JsonSerializer.Deserialize<NationCatalog>(json, Balance.Json);
        if (catalog is null || catalog.Defaults.Length != WorldSettings.FoundingPresets ||
            !Enum.GetValues<Government>().All(catalog.Governments.ContainsKey) ||
            !Enum.GetValues<NationTrait>().All(catalog.Traits.ContainsKey) ||
            catalog.Governments.Any(entry => !Enum.IsDefined(entry.Key) || !Enum.IsDefined(entry.Value.Succession) ||
                !Enum.IsDefined(entry.Value.Group) || !Enum.IsDefined(entry.Value.Focus) ||
                string.IsNullOrWhiteSpace(entry.Value.LeaderTitle) || entry.Value.PairBonus.Count != 1 ||
                BadEffects(entry.Value.PairBonus) || BadEffects(entry.Value.Effects) || entry.Value.MaxTax is < 0 or > 1 || entry.Value.StartingTax < 0 ||
                entry.Value.StartingTax > entry.Value.MaxTax || entry.Value.TermDays < 0 || entry.Value.Traits.Length < GovernmentRule.SignatureCount ||
                entry.Value.Traits.Distinct().Count() != entry.Value.Traits.Length || entry.Value.Traits.Any(trait =>
                    !catalog.Traits.TryGetValue(trait, out var rule) || rule.ExclusiveTo is Government owner && owner != entry.Key) ||
                entry.Value.Traits.Take(GovernmentRule.SignatureCount).Any(t => catalog.Traits[t].ExclusiveTo != entry.Key) ||
                entry.Value.Traits.Skip(GovernmentRule.SignatureCount).Any(t => catalog.Traits[t].ExclusiveTo.HasValue)) ||
            catalog.Traits.Any(entry => !Enum.IsDefined(entry.Key) || BadEffects(entry.Value.Effects) ||
                entry.Value.ExclusiveTo is Government owner &&
                (!catalog.Governments.TryGetValue(owner, out var rule) || !rule.Traits.Contains(entry.Key))))
            throw new InvalidDataException("The nation catalog has invalid governments, traits or starting profiles.");
        catalog.Defaults = catalog.Defaults.Select(profile => profile.Clean(catalog)).ToArray();
        if (catalog.Presets is null || catalog.Presets.Any(p => p is null || p.OriginId is not null))
            throw new InvalidDataException("Only founding nations can have a preset origin.");
        catalog.Presets = catalog.Presets.Select(p => p.Clean(catalog)).ToArray();
        if (catalog.Defaults.Concat(catalog.Presets).Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()
            != catalog.Defaults.Length + catalog.Presets.Length)
            throw new InvalidDataException("Built-in nation names must be unique.");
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
        // Rotate the first seat through the whole catalogue. Shuffle the rest
        // so neighbours in the data file do not become a block of similar rivals.
        int head = (int)((uint)seed % governments.Length);
        (governments[0], governments[head]) = (governments[head], governments[0]);
        var order = Enumerable.Range(0, names.Length).OrderBy(_ => random.Next()).ToArray();
        var pool = governments.Where(g => !foundings || !Defaults.Any(p => p.Government == g)).ToArray();
        random.Shuffle(pool.AsSpan(foundings ? 0 : 1));
        int nextGovernment = 0;
        var profiles = new NationProfile[count];
        // Generated rosters sample the full catalogue independently of the
        // gameplay random stream. Fixed founding seats keep their own designs.
        var styles = Enum.GetValues<ArchitectureTheme>();
        var styleRandom = new Random(seed ^ 0x51a7e);
        styleRandom.Shuffle(styles.AsSpan());
        for (int i = 0; i < count; i++)
        {
            if (foundings && i < Defaults.Length)
            {
                profiles[i] = Defaults[i];
                continue;
            }
            int index = order[i];
            var government = pool[nextGovernment++];
            var traits = Governments[government].Traits;
            int first = random.Next(GovernmentRule.SignatureCount);
            int second = random.Next(traits.Length - 1);
            if (second >= first) second++;
            profiles[i] = new NationProfile
            {
                Name = names[index], Color = colors[index], Accent = index % 2 == 0 ? "#243042" : "#3B2946",
                FlagStyle = (FlagStyle)(index % Enum.GetValues<FlagStyle>().Length),
                Architecture = styles[i % styles.Length],
                Doctrine = (MilitaryDoctrine)((i + index) % Enum.GetValues<MilitaryDoctrine>().Length),
                Government = government, Traits = [traits[first], traits[second]]
            };
        }
        return profiles;
    }
}

public sealed class NationPolicy
{
    private readonly float[] _effects = new float[Enum.GetValues<NationEffect>().Length];
    public GovernmentRule Government { get; }
    public bool SignaturePair { get; }

    public NationPolicy(NationCatalog catalog, NationProfile profile)
    {
        Government = catalog.Governments[profile.Government];
        Add(Government.Effects);
        int signatures = 0;
        foreach (var trait in profile.Traits)
        {
            var rule = catalog.Traits[trait];
            Add(rule.Effects);
            if (rule.ExclusiveTo == profile.Government) signatures++;
        }
        SignaturePair = signatures == 2;
        if (SignaturePair) Add(Government.PairBonus);
    }

    public float Adjustment(NationEffect effect) => _effects[(int)effect];
    public float Factor(NationEffect effect) => Math.Clamp(1 + Adjustment(effect), 0.3f, 2);

    public float YieldFactor(Resource material, bool cultivated = false)
    {
        var general = material switch
        {
            Resource.Food => NationEffect.Food, Resource.Gold => NationEffect.Trade, _ => NationEffect.Materials
        };
        float special = material switch
        {
            Resource.Wood => Factor(NationEffect.Timber),
            Resource.Stone => Factor(NationEffect.Quarrying),
            Resource.Iron => Factor(NationEffect.IronMining),
            Resource.Food => Factor(cultivated ? NationEffect.Harvest : NationEffect.Foraging),
            _ => 1
        };
        return Factor(general) * special;
    }

    public float BuildingFactor(BuildingKind kind, bool repair)
    {
        float special = kind switch
        {
            BuildingKind.House => Factor(NationEffect.Housebuilding),
            BuildingKind.Road => Factor(NationEffect.Roadworks),
            BuildingKind.Gate or BuildingKind.Wall or BuildingKind.Watchtower => Factor(NationEffect.Fortification),
            BuildingKind.Farm or BuildingKind.Pasture or BuildingKind.Farmhouse or BuildingKind.Windmill => Factor(NationEffect.FarmBuilding),
            BuildingKind.TownHall or BuildingKind.CivicOffice or BuildingKind.MeetingHouse or BuildingKind.School or
                BuildingKind.University or BuildingKind.ResearchInstitute => Factor(NationEffect.CivicBuilding),
            _ => 1
        };
        return Factor(NationEffect.Construction) * special * (repair ? Factor(NationEffect.Repairs) : 1);
    }

    public float StrikeFactor(UnitKind kind, bool structure)
    {
        float special = kind switch
        {
            UnitKind.Archer => Factor(NationEffect.Archery),
            UnitKind.Infantry or UnitKind.Spearman or UnitKind.Militia or UnitKind.Clubman => Factor(NationEffect.Infantry),
            _ => 1
        };
        return Factor(NationEffect.Damage) * special * (structure ? Factor(NationEffect.Siege) : 1);
    }

    private void Add(Dictionary<NationEffect, float> effects)
    {
        foreach (var (effect, value) in effects)
            _effects[(int)effect] += value;
    }
}
