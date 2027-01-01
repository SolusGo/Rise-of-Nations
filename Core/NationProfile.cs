using System.Text.Json;
using System.Text.Json.Serialization;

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
    SkyMonastery, AdventurersGuild,
    // Seat of Power. Append only. Catalogue numbers are independent of saved enum values.
    AbsoluteMonarchy, DualMonarchy, RegencyKingdom, ImperialDynasty, MerchantCrown,
    WarriorMonarchy, MaritimeKingdom, SacredKingship, MatrilinealKingdom, RotatingCrown,
    PalaceAristocracy, EnlightenedDespotism, FederalMonarchy, ExiledMonarchy, RoyalProtectorate,
    KnightlyMonarchy, HereditaryPrincipality, ScholarMonarchy, CeremonialCrown, CrownOfConquest,
    PresidentialRepublic, SemiPresidentialRepublic, RepresentativeDemocracy, ParticipatoryDemocracy, LiquidDemocracy,
    ConsensusDemocracy, DeliberativeDemocracy, CouncilRepublic, BicameralRepublic, ConstitutionalRepublic,
    GreenRepublic, SocialRepublic, CooperativeRepublic, PirateDemocracy, FrontierDemocracy,
    DigitalDemocracy, CitizensInitiativeRepublic, TownMeetingFederation, RecallDemocracy, CoalitionCommonwealth,
    MilitaryDictatorship, PersonalistDictatorship, OnePartyState, EmergencyGovernment, SecurityState,
    CentralisedAutocracy, TechnocraticDictatorship, SupremeCouncil, CorporateDictatorship, RevolutionaryDirectorate,
    MilitaryJunta, SurveillanceRepublic, AuthoritarianFederation, EmergencyProtectorate, BureaucraticAbsolutism,
    NationalUnityState, CommandEconomyState, ExecutivePresidency, ImperialViceroyalty, ManagedDemocracy,
    StrongmanRepublic, PermanentMobilisationState, DissolvingAutocracy, CommunistState, SocialistRepublic,
    SyndicalistFederation, CouncilCommunism, AgrarianSocialism, MarketSocialism, DemocraticSocialism,
    CommunalRepublic, IndustrialCommune, ResourceDistributionCouncil, LabourCommonwealth, PlannedFederation,
    ParticipatorySocialism, CooperativeConfederation, PublicHousingState, UniversalProvisionRepublic, PostScarcityCollective,
    MutualAidCommune, TribalConfederacy, ElderCouncil, MatriarchalClan, WarriorTribe,
    HunterCouncil, GathererConfederation, RiverClanSociety, AncestralFellowship, SacredGroveCouncil,
    KinshipFederation, SeasonalCouncil, GreatGatheringSociety, MountainClanCompact, CoastalClanLeague,
    OralTraditionCouncil, GiftEconomySociety, FeudalKingdom, MarcherLordship, KnightlyFiefdom,
    ManorConfederation, MerchantFiefdom, EcclesiasticalPrincipality, CastleLeague, BaronialRepublic,
    TributeEmpire, LandedAristocracy, FrontierPrincipality, ImperialMarches, VassalConfederation,
    PapalRepublic, MissionaryOrder, AsceticCommonwealth, MonasticFederation, HolySee,
    CathedralState, MysticalFellowship, ClericalRepublic, PropheticMovement, SacredCouncil,
    CovenantSociety, TempleGuardians, ReligiousCommonwealth, WanderingMission, CultOfPersonality,
    ApocalypticFellowship, AstralPriesthood, NatureFaith, AncestorVenerationState, InterfaithRepublic,
    MilitaryAcademy, ExpeditionaryForce, VeteranRepublic, WarriorFederation, CavalryDominion,
    ArtilleryDirectorate, DefensiveCoalition, MilitaryIndustrialState, ProfessionalArmyRepublic, GuerrillaCouncil,
    NavalMilitaryState, StrategicCommand, HonourGuardConfederacy, PeacekeepingDirectorate, LastStandRepublic,
    MultinationalCorporation, TechnologyCorporation, RetailEmpire, SupermarketChain, FurnitureCompany,
    HotelCorporation, ElectronicsManufacturer, ToyCompany, PublishingCompany, AgriculturalCorporation,
    PharmaceuticalCorporation, CosmeticsCompany, TelecommunicationsCompany, InsuranceCorporation, RealEstateCompany,
    ConstructionConglomerate, SpaceCorporation, EntertainmentConglomerate, SportswearCompany, LuxuryGoodsCompany,
    FarmingEquipmentCompany, RestaurantFranchise, AuctionCorporation, ConsultingCompany, RecruitmentAgency,
    SecurityCompany, AerospaceManufacturer, ShippingCorporation, AnimationStudio, CorporateConglomerate,
    CentralBank, InvestmentFund, CooperativeBank, InsuranceMutual, MerchantBank,
    DevelopmentBank, StockExchange, TreasuryRepublic, CreditUnion, VentureCapitalState,
    SovereignWealthFund, PensionCommonwealth, CommodityExchange, PhysicsInstitute, ArchaeologicalSociety,
    GeologicalInstitute, MeteorologicalBureau, OceanographicInstitute, MathematicalAcademy, RoboticsInstitute,
    EnvironmentalInstitute, MaterialsLaboratory, AgriculturalResearchInstitute, WildlifeResearchSociety, MyrmecologicalSociety,
    ArchaeologicalExpedition, LinguisticAcademy, PhilosophyInstitute, ScientificExpeditionaryState, InnovationRepublic,
    ExperimentalMethodSociety, PublicSchoolDistrict, PrivateAcademy, BoardingSchool, VocationalCollege,
    MilitaryBoardingAcademy, OpenUniversity, ApprenticeshipGuild, LibraryCommonwealth, TeachersFederation,
    InternationalUniversity, ScholarshipFoundation, StudentRepublic, LifelongLearningSociety, HospitalNetwork,
    PublicHealthAuthority, EmergencyResponseService, RehabilitationInstitute, RuralHealthcareUnion, VolunteerAmbulanceState,
    VeterinaryCouncil, MentalWellnessFoundation, UniversalHealthcareRepublic, FarmingCommune, PastoralKingdom,
    GrainRepublic, RiceFederation, VineyardConfederacy, PlantationCouncil, BeekeepersCommonwealth,
    AgriculturalCooperative, AgriculturalExportState, PermacultureSociety, SeedPreservationUnion, LivestockRepublic,
    IrrigationKingdom, GreenhouseFederation, MountainFarmingLeague, MushroomCultivationGuild, OrchardMonastery,
    HarvestFestivalRepublic, FactoryRepublic, IndustrialFederation, ShipbreakingCompany, ToolmakersCouncil,
    CeramicGuild, TextileFederation, PaperMillState, MachineryWorks, PrecisionEngineeringGuild,
    RecyclingCommonwealth, IndustrialAutomationState, ArtisanRepublic, MegaprojectAuthority, TruckingFederation,
    TaxiCooperative, PublicTransitAuthority, MaritimeFreightCompany, NationalPostalService, CanalAuthority,
    BridgeBuildersUnion, HighwayAuthority, LogisticsCorporation, AirportAdministration, CaravanCompany,
    FerryOperator, RailwayEngineeringGuild, BicycleCourierRepublic, FreightBrokerage, InternationalTransportUnion,
    SpaceTransitAuthority, BoulderingGym, SportClimbingFederation, AthleticsFederation, SwimmingFederation,
    TennisAcademy, BadmintonClub, VolleyballClub, TableTennisAssociation, GymnasticsFederation,
    MartialArtsAcademy, WeightliftingFederation, MarathonOrganisation, SurfingAssociation, SkiResort,
    SkateboardingCulture, GolfClub, ArcheryFederation, MultiSportCommittee, EsportsAcademy,
    StreamingGuild, SpeedrunningCommunity, CompetitiveGamingLeague, StrategyGamingClub, ArcadeNation,
    GamingHardwareCompany, GamePublisher, IndieGameCollective, VirtualRealityFederation, TabletopGamingSociety,
    TournamentOrganiser, ProfessionalCoachingNetwork, GamingConvention, GamePreservationSociety, SandboxBuildersUnion,
    ModdingCommunity, RankedLadderRepublic, TravellingCircus, OperaHouse, ArtistCommune,
    DanceAcademy, AnimationCollective, PhotographySociety, ArchitecturalMovement, SculptureGuild,
    NationalOrchestra, ComedyClub, FestivalFederation, TalentAgency, CulturalHeritageFoundation,
    StreetArtRepublic, CreativeAdvertisingAgency, PuppeteersGuild, StorytellingLeague, ThemeParkCorporation,
    CulturalExportState, NationalBroadcaster, RadioRepublic, InvestigativeJournalismGuild, DocumentaryStudio,
    NewsAgency, SocialMediaCompany, PodcastFederation, IndependentPressRepublic, SportsBroadcastingNetwork,
    EducationalBroadcastingUnion, LocalMediaCooperative, PublicInformationBureau, HistoricalChronicleSociety, FastFoodChain,
    FineDiningRepublic, StreetFoodFederation, FoodTruckNation, CommunityKitchenSociety, HotelAndRestaurantLeague,
    SeafoodRestaurantState, VegetarianCommonwealth, ChocolateCompany, IceCreamFederation, FoodPreservationGuild,
    AgriculturalRestaurantCommune, CulinaryCompetitionLeague, InternationalCuisineRepublic, SoupKitchenCommonwealth, NationalCateringCompany,
    OutlawConfederacy, BlackMarketRepublic, PirateSyndicate, UndergroundArena, RogueTraders,
    ExiledBrotherhood, CrimeFamily, OutcastColony, RenegadeMercenaries, FenceNetwork,
    HiddenBazaar, RebelTraders, DisgracedNobility, ReformedOutlawRepublic, IlluminatedCouncil,
    MaskedRepublic, HiddenLibrary, SilentBrotherhood, OrderOfTheCompass, VeiledCourt,
    PhilosophersCircle, SecretAcademy, AncientOrder, SocietyOfWitnesses, KeeperOfSeals,
    CouncilOfMasks, ForgottenBrotherhood, SocietyOfTheLastDoor, WanderingKingdom, MigratoryRepublic,
    PastoralConfederacy, TravellingMerchants, WanderingScholars, MobileWorkshopGuild, RefugeeCaravan,
    SeasonalFisherfolk, PilgrimCaravan, CoastalTradingLeague, OceanicExplorationState, MaritimeRescueUnion,
    HarbourRepublic, FishingFleetFederation, MarineResearchCommonwealth, NavalEngineeringAcademy, ArchipelagoCommonwealth,
    WildlifeSanctuary, AnimalSanctuary, ConservationRepublic, NationalParkAuthority, ReforestationCommonwealth,
    ClimateCouncil, WaterConservationLeague, RiverGuardians, SustainableCityState, RenewableEnergyFederation,
    WildernessPreservationOrder, EcologicalRestorationGuild, EnvironmentalResearchRepublic, AnimalWelfareCommonwealth, RevolutionaryState,
    LiberationFront, ReformistMovement, PeasantRepublic, WorkersRevolution, StudentRevolution,
    ConstitutionalConvention, IndependenceMovement, TransitionalCouncil, RestorationMovement, AntiCorruptionRepublic,
    DecentralisationMovement, NationalReconciliationCouncil, UtopianCommonwealth, EgalitarianRepublic, PacifistFederation,
    ScientificUtopia, GardenCity, HappinessRepublic, PostWorkSociety, UniversalEducationState,
    CooperativeParadise, OpenKnowledgeSociety, ArtisticUtopia, UniversalSanctuary, EcologicalUtopia,
    CompassionateCommonwealth, FederationOfFriendship, MinistryRepublic, EndlessBureaucracy, CorporateMegacity,
    AlgorithmicState, RationCardRepublic, ConcreteCommonwealth, PerpetualEmergencyState, MinistryOfHappiness,
    ScheduledSociety, MeritRankingState, VerticalCity, ConsumptionRepublic, DebtSociety,
    MechanicalBureaucracy, ThePerfectPlan, KingdomOfGiants, FairyCourt, ArcaneRepublic,
    EnchantedForest, GuildOfHeroes, DemonCourt, AngelicOrder, RuneKingdom,
    CrystalCommonwealth, PhoenixDynasty, KingdomOfDreams, MirrorRealm, KingdomOfShadows,
    EternalWinterCourt, SunKingdom, MoonlitRepublic, RealmOfSpirits, ElementalCouncil,
    KingdomOfBeasts, FloatingCastleDominion, ChronomancerAssembly, MachineIntelligence, HiveMind,
    GalacticFederation, PlanetaryDirectorate, GenerationShip, TerraformingAuthority, OrbitalRepublic,
    StellarMonarchy, QuantumCouncil, SyntheticCommonwealth, NanotechnologyCooperative, InterstellarTradingLeague,
    GalacticEmpire, SpaceExplorersUnion, PostHumanRepublic, VirtualNation, ArtificialIntelligenceCouncil,
    MegastructureCollective, DysonInitiative, ExoplanetFoundation, GalacticArchive, AstralResearchUnion,
    TimeCapsuleSociety, ReplicationDirectorate, DroneCommonwealth, FrontierSpaceColony, GalacticCustodians,
    SingularityAssembly, TheProtagonist, TheGenius, TheConqueror, TheImmortal,
    TheHero, TheVillain, TheCelebrity, TheStrategist, TheMentor,
    TheChosenOne, TheLazyRuler, TheOrdinaryGuy, TheAntKeeper, TheSpeedrunner,
    ThePhilosopher, TheScientist, TheExplorer, TheMerchant, TheGeneral,
    ThePacifist, TheGambler, TheCollector, ThePerfectionist, TheComedian,
    TheArchitect, TheClimber, TheGamer, TheUnderdog, TheRival,
    TheTeacher, TheInventor, TheHistorian, TheDreamer, TheSurvivor,
    TheJudge, TheDiplomat, ThePhilanthropist, TheGardener, TheRevolutionary,
    TheNobody, MemeRepublic, OnlineForum, ContentCreatorNation, ViralVideoCollective,
    FanCommunity, OnlineMarketplace, ReviewSiteRepublic, WikiCommonwealth, LivestreamRepublic,
    VirtualCommunity, InternetCafeFederation, DigitalArtCollective, CommunityModeratorCouncil, SubscriptionSociety,
    InfluencerRepublic, ViralChallengeLeague, RecommendationEngineState, OpenSourceRepublic, OnlineEducationNetwork,
    CommunityServer, AntKeepingSociety, RockClimbingClub, AquariumFederation, BirdwatchingSociety,
    GardeningClub, ModelRailwaySociety, AstronomyClub, HikingFederation, HistoricalReenactmentSociety,
    CollectorsRepublic, CampingCommonwealth, FishingClub, CookingSociety, PhotographyClub,
    BoardGameSociety, BookClubRepublic, CatLoversRepublic, DogTrainingFederation, FitnessRepublic,
    HobbyWorkshopGuild, TheOneCityRepublic, TheGovernmentOfYesterday, TheEternalConstructionSite, TheNationOfProcrastination,
    TheMinistryOfBadIdeas, TheRepublicOfMeetings, TheNationOfCats, TheInfiniteQueue, TheEmpireOfOne,
    TheRepublicOfLuck, TheGovernmentOfOpposites, TheNationThatNeverSleeps, TheWorldsLargestRestaurant, TheMinistryOfHappinessSurveys,
    TheCountryOfElections, TheKingdomOfPaperwork, TheRepublicOfComplaints, TheNationOfIntroverts, TheExtrovertCommonwealth,
    TheCompetitiveQueue, TheCountryWithNoCapital, TheRotatingGovernment, TheEmpireOfRoads, TheKingdomOfSmallThings,
    TheNationalWaitingRoom, TheRepublicOfSideQuests, TheMainCharacterRepublic, TheTutorialNation, TheFinalBossEmpire,
    TheCompletelyNormalCountry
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
    PotionPouches,
    Industrious, Frugal, CommerciallyMinded, Entrepreneurial, Resourceful, WealthAccumulators,
    IndependentTraders, ExportSpecialists, DomesticMarketFocus, BargainHunters, FinancialDiscipline, CollectivistOwnership,
    LuxuryConsumers, SelfSufficient, OpportunisticInvestors, HouseholdSavings, InfrastructureInvestors, EfficientAdministration,
    CreditEconomy, StrategicStockpilers, Militaristic, ProfessionalSoldiers, CitizenMilitia, DefensiveSpecialists,
    AggressiveCommanders, RapidMobilisation, TacticalDiscipline, VeteranCulture, ExpertArchers, CavalryTradition,
    SiegeEngineers, MountainFighters, ForestFighters, CoastalDefenders, MartialHonour, StrategicPatience,
    FlexibleFormations, ExperiencedOfficers, LogisticsFirst, LastStand, Curious, Inventive,
    Experimental, AcademicExcellence, PracticalEngineering, IndependentResearchers, CollaborativeResearch, ScientificRivalry,
    RapidPrototyping, KnowledgePreservation, EarlyAdopters, TraditionalExpertise, OpenResearch, FieldResearchers,
    ExceptionalTeachers, MechanicallyGifted, AstronomicalCuriosity, NaturalPhilosophers, AdaptiveTechnology, InterdisciplinaryScholars,
    FamilyOriented, Communal, Individualistic, HighlyCompetitive, Cooperative, Compassionate,
    ProudHeritage, SociallyMobile, Hospitable, Reserved, IndependentHouseholds, StrongNeighbourhoods,
    MultigenerationalFamilies, CivicParticipation, VolunteerCulture, RespectForElders, YouthEmpowerment, NaturalLeadership,
    Optimistic, ResilientCommunities, Bureaucratic, Decentralised, Centralised, TransparentGovernment,
    LoyalCitizens, IndependentThinkers, PoliticalActivism, ConstitutionalTradition, StrongInstitutions, FlexibleAdministration,
    PublicAccountability, LocalAutonomy, ParticipatoryBudgeting, CoalitionBuilders, StableSuccession, MeritAppointments,
    Reformist, Traditionalist, EmergencyPreparedness, PragmaticGovernance, HunterGatherers, SkilledFarmers,
    ExperiencedFisherfolk, AnimalHusbandry, EfficientKitchens, FoodPreservation, DiverseDiet, EmergencyForaging,
    SeasonalPlanning, CommunalFeasts, AgriculturalInnovation, WildFoodKnowledge, ExpertBakers, OrchardCulture,
    StrategicGrainReserves, LowWaste, SustainableHarvests, RuralExpertise, AdaptableDiet, CulinaryExcellence,
    Adventurous, NomadicTradition, MountainBorn, ForestDwellers, CoastalHeritage, DesertAdaptation,
    ColdAdaptation, WildernessSurvival, Explorers, NaturalConservationists, SustainableBuilders, EfficientWaterUse,
    WildlifeEnthusiasts, AntEnthusiasts, GeographicalKnowledge, EnvironmentalAwareness, SkilledNavigators, WeatherWatchers,
    LongDistanceTravellers, FrontierSettlers, Diplomatic, Isolationist, Internationalist, CulturalAmbassadors,
    Peacekeepers, SkilledNegotiators, TrustedPartners, AllianceBuilders, Cosmopolitan, CulturalPreservation,
    ArtisticExpression, FestivalCulture, ReligiousDevotion, ReligiousTolerance, MusicalTradition, Storytellers,
    ArchitecturalPrestige, NationalPride, CulturalCuriosity, HospitalityTradition, MarathonWorkers, PrecisionCraftsmen,
    MasterBuilders, UrbanPlanners, RuralCommunities, MaritimeEngineers, IndustrialExpertise, Cartographers,
    ProfessionalAthletes, CompetitiveGamingCulture, ClimbingEnthusiasts, AnimalLovers, DedicatedEducators, CommunityOrganisers,
    ScientificMethod, SpecialistWorkforce, SkilledMechanics, MilitaryFamilies, MerchantFamilies, ExperiencedAdministrators,
    MainCharacterSyndrome, PlotArmour, UnderdogMentality, LateGameSpecialists, EarlyGameSpecialists, ExtremelyStubborn,
    Perfectionists, Workaholics, Procrastinators, NightOwls, EarlyRisers, DramaticPersonalities,
    MemeCulture, HeroWorship, RidiculouslyCompetitive, AccidentalGeniuses, ChaoticCreativity, AgainstAllOdds,
    SomehowItWorks, OneMoreTurn,
    MarriagePortions, HeraldsOfTheBlood, NurseryRegents, CrownWardships, ElectorsLodgings, TravellingDiet,
    KnightElectors, SealedPromises, DuchySurveys, InheritedOrchards, RiverDuchies, LettersOfPrivilege,
    HouseholdTenders, ClientsOfTheForum, MerchantVillas, PatricianSchooling, SupplyVotes, PetitionsToTheCrown,
    CivilEngineersWarrant, CommonsEscort, RoyalCommandLabour, SecretChancery, StateArsenals, EdictOfPlenty,
    PalaceWatchtowers, PersonalTreasury, CompulsoryAcademies, RoyalAmnesty, TwinTreasuries, SharedGeneralStaff,
    InterrealmBridges, PairedUniversities, CrownCompromise, RoyalTranslators, ReciprocalGranaries, CommonDockyards,
    GuardiansCouncil, TutorToTheHeir, TrustEstates, MinorityTruce, NurseryWatch, RegentsLedger,
    InterimCommand, ComingOfAgeFeasts, DynasticAnnals, DynasticPostRiders, AncestorMausoleums, ImperialFoundries,
    BannerHouseholds, GrandCanalCensus, ImperialAcademicians, MandateOfAbundance, CharteredMonopolies, CustomsHouses,
    CrownCustomsBond, CrownConvoys, MerchantMarriages, PortApprentices, RoyalFactors, GuildRedemption,
    SovereignsVanguard, CampaignRetainers, TrialsOfSteel, VictoryProcessions, OathboundArchers, SpoilsTreasury,
    RoyalSiegeTrain, HonourableWithdrawal, RoyalCharts, OverseasGovernors, NavalBounties, HarbourBastions,
    CrownTimberlands, RoyalPilotage, VictuallingYards, ExpeditionSurgeons, TempleCoronation, AnointingOils,
    RitualFasting, PriestsOfTheBoundary, SacredRegalia, VotiveGranaries, RitualGuard, OracleOfKings,
    MaternalEstates, MatriarchsAssembly, MaternalGenealogies, BridesCaravans, AuntsGuardianship, HouseAlliances,
    RoyalWeavers, SistersMilitia, CrownCircuit, TermCharters, SharedCustody, SuccessionRehearsal,
    TravellingArchives, RotatingPatronage, MutualHostages, ContinuityOfficers, AccessRolls, CourtApartments,
    SalonDebates, PrivyPurse, RoyalPages, ChamberFactions, PalacePhysician, AudienceHall,
    ImperialLectures, MandatedSchools, PublicDemonstrations, ReformCommissions, EdictsOfToleration, ExperimentalFarms,
    SurveyMonopoly, RoyalDispensaries, CrownQuotas, FederalPostRoads, PrincesCongress, CommonArmouries,
    ProvincialColleges, JointRiverPatrols, RegionalGranaries, FederalArbitration, PortableTreasury, DisplacedArtisans,
    HiddenClaimants, RetinueInHiding, PetitionsAbroad, ReturnMarch, LostEstateMaps, RepatriationHomes,
    ProtectorsCourts, FrontierWrits, TributaryRoutes, MixedGarrisons, VillageGuarantees, ProtectedHarbours,
    IndirectTaxation, ReliefProtector, OrderOfTheSpur, OrderOfTheGate, OrderOfTheBow, OrderOfTheWell,
    OrderOfTheHammer, TournamentTithes, PageAndSquire, VowOfPoverty, Primogeniture, PartibleEstates,
    CadetBranches, EstateStewards, DowerLands, BoundaryCourts, InwardMarriages, YoungerSonsCompanies,
    RoyalExaminers, PalaceLibrary, CourtAstronomers, ScholarsStipends, PublicDisputations, RoyalEngineersPrize,
    AnnotatedLaws, LibraryGuards, StateProcessions, RoyalPatronageOfArts, CoronationWorkshop, SeasonalAudience,
    CivicHonours, PatronOfHospitals, RoyalVisits, MemorialBeacons, ClaimantGenerals, OccupiedGranaries,
    FortressGovernors, AnnexationClerks, RoyalSiegeParks, SettlersPatents, TributeAuditors, CampaignClemency,
    RouteSettersGuild, ModularClimbingWalls, CrashPadLibrary, CrimpSpecialists, OutdoorBoulderGuides, YouthClimbingTeam,
    ChalkExchange, ProjectSessions, AcademyTryouts, AnalystDesks, SponsorClinics, TravelRoster,
    ApprenticeChefs, TestKitchen, DiningRoomExtensions, CriticsTable, LettersOfMarque, CareeningParties,
    StolenCharts, QuartermastersVote, VerticalLeases, ElevatedTramways, SpecialistCampuses, PedestrianSquares,
    RooftopAllotments, StackedWarehouses, MetropolitanEngineers, NeighbourhoodDevolution,
    RescueVolunteers, OpenReliefFund, LastLoaf, TorchlightSearch, RebuildingPledge, CitizensMedal,
    LifeboatHouses, BeaconNetwork, MaskedBall, PublicRetraction, TheatricalLairs, RivalsBounty,
    GrandMonologue, EscapeTunnels, StolenSpotlight, DramaticUltimatum, TourManagers, FanClubs,
    AutographStalls, PublicistsDiary, GalaBenefits, GuestPerformers, CelebrityDoubles, BehindTheScenes,
    ContingencyFiles, ScenarioReview, AccurateLedgers, EnemyModels, ReservesInDepth, TabletopExercises,
    MapRoom, HarvestForecasts, PrivateLessons, SuccessorsHandbook, DemonstrationPlot, ShadowCommands,
    ApprenticeMasons, PupilKitchens, SocraticWalks, PartingGifts, SacrificialTreasury, VerifiedOmens,
    ProphecyTrails, DreamInterpreters, PropheticHarvest, SanctuaryVows, CelestialPortents, DestinedGuard,
    DeputysSeal, SurpriseAudit, LateBreakfast, PillowCouncil, RubberStamp, SelfRunningWorkshops,
    LongWeekends, MinisterialCouriers, DayOnSite, NeighboursCart, FirstMuster, WeekendGarden,
    OddJobs, KitchenTableBudget, LunchBreakFriends, FirstPayPacket, FoundingChamber, ObservationJournal,
    SeedCacheStudies, TrailMapping, BroodCareRotas, ColonyVentilation, LivingExhibits, WorkerCastes,
    QuaysideWard, FountainWard, RampartWard, GardenWard, OpenCharterSessions, NonalignmentClause,
    FoundingWitnesses, SunsetProvisions, MeetingGreen, QuorumRunners, AssemblyKitchens, SpeakersSteps,
    HoursOwed, CivicLodgers, MutualClinic, ServiceRegister, BallotStalls, OrderedRecount,
    PriorityPoll, ReferendumFestivals, RevenueShares, InterstateDepots, JointGuardTreaty, EqualisationFund,
    CircuitHearings, ReportedJudgements, RestitutionOrders, EmergencyInjunction, SharedFireBrigades, MunicipalProcurement,
    ConnectingMarkets, TwinLibraries, WhipsList, ConfidenceSupply, OppositionBenches, CoalitionHousing,
    BuildersLot, BakersLot, VeteransLot, CaravanersLot,
    CampaignTrain, FirstHundredDays, VetoCounsel, CabinetBriefings, FarmVote, PresidentialDetail,
    NationalAddress, RunningMate, SharedPortfolio, CabinetCohabitation, DomesticPremier, ForeignPresidency,
    CountersignedOrders, DivisionOfWorks, TwoPublicSeals, JointCrisisDesk, BoundaryCommission, RuralSeats,
    UrbanSeats, CoastalSeats, MarginalDistricts, ConstituencySurgeries, LocalSpendingReturns, PostalBallots,
    NeighbourhoodGrants, SchoolProposals, VolunteerEstimates, OpenProcurementFair, BudgetTokens, ParkStewardship,
    ChildrensBudget, CivicDividend, ScienceProxies, GrainDelegates, InstantRevocation, ChainsOfTrust,
    SingleIssueBallots, ProxyRegisters, SeafarersMandate, DelegationCap,
    ObjectionRegister, VillageMediators, StandAsideRule, QuietDiplomacy, CompromiseGardens, ConsensusWorkshops,
    WholeCouncilPledge, MinorityAmendments, PanelHonoraria, WitnessProtection, FactFindingTours, PublishedEvidence,
    PublicCrossExamination, FieldDemonstrations, MinorityReport, MedicalPanel, VillageDelegations, TownDelegations,
    RegionalCaucus, DelegateRecall, CouncilApprentices, SettlementCharters, UpperCouncilLevy, CouncilReliefPool,
    HouseOfTowns, HouseOfLands, ConferenceCommittee, MoneyBillPrivilege, RegionalVeto, PairedReadings,
    JointDefenceSession, ApportionedSeats, EntrenchedRights, FiscalAmendment, PropertyGuarantees, FoundingConvention,
    RatificationCircuit, SupermajorityBudget, RightOfAssembly, JudicialIndependence,
    WetlandVotes, UrbanCanopy, ReclamationBonds, CleanRiverMandate, PollinatorReserves, GreenBelt,
    CitizenAirWatch, CircularProcurement, RentAgreement, MinimumBasket, WageBoard, PublicDispensaries,
    ShorterWorkingDay, JobGuarantee, IncomeInsurance, EmergencyTenancies, MemberDividends, RotatingForemen,
    EquipmentShares, WorkerDirectors, MutualCreditUnion, CollectivePurchasing, DockersCooperative, CooperativeChildcare,
    PrizeBallot, ElectedNavigator, CaptainsOnTrial, BoardingVote, SharedRepairDock, IslandRendezvous,
    CommonPowderChest, ShipmatesPension, HomesteadFranchise, ClaimSurveyors, RoadToRepresentation, OutpostBallots,
    PioneerPlots, TerritorialRiders, MinerDelegates, SettlementCensus,
    RemoteQuorum, BallotRelays, OpenSourceBallots, CommunityTerminals, PublicDataTrust, OnlineTraining,
    LiveServiceMap, OfflineSafeguards, DoorstepCanvass, SignatureClerks, PetitionCaravans, BallotPamphlets,
    PopularWorksBill, SchoolhouseInitiative, VeteransPetition, PetitionDeadline, HostKitchens, RotatingInns,
    PavedCircuit, LocalMinutes, TownCriers, MeetingFerries, GuestWorkshops, EmergencyVenue,
    PerformanceLedger, InterimCustodians, OpenRecallHearing, LocalRecallTeams, ReplacementBallot, ProtectionPeriod,
    IndependentScrutineers, RevokedMandates, AgrarianPact, LabourAccord, CommerceBloc, DefencePartners,
    PolicyExchange, CoalitionArbiter, MinorPartnerGuarantee, ConfidenceReserve,
    DocketClerks, DuplicateSeals, PetitionOffice, ArchiveAnnexes, RotatingCommands, QuartermastersChair,
    VeteransCaucus, JointStaffCollege, GarrisonStipends, SeparateArsenals, MarshalsInspectors, TransferWarrants,
    RetirementEstates, OathDay, CivilianQuartermasters, DividedGuard, PersonalAudiences, SealedInstructions,
    PortraitWorkshops, PalaceSecretariat, HouseholdEscort, EmergencySteward, BirthdayGrants, CeremonialAvenue,
    DelegateQuotas, FarmCaucus, WorkersPlatform, YouthLeague, CongressAmendments, BranchPress,
    DisciplineCommittee, PolicyCadres, ReliefWarrants, TemporaryShelters, SunsetHearings, ReserveWardens,
    CivilDefenceCall, RapidExemptions, StandDownPay, MobileReliefClinics, NeighbourhoodPatrols, InspectorateFiles,
    GuardRotas, MarketEscorts, InternalAudits, PublicComplaintsDesk, BorderCheckpoints, ProtectedDepots,
    RelayCouriers, ProvincialDeadlines, StandingInstructions, SignalTowers, CapitalStockyard, PriorityDispatch,
    PetitionCircuit, StandardMeasures, OutputTargets, DevelopmentModels, CompulsoryTrials, TechnicalLicences,
    EngineerHousing, PerformanceAppeals, CapitalEquipmentPlan, ExpertTriage, RotatingChairmanship, TreasurySeat,
    CommandSeat, ScholarsSeat, ProvincialSeat, CastingSeal, JointCountersignature, ClosedRetreat,
    FoundingShares, EmployeeTrust, UtilitiesFranchise, WarehouseVotes, DividendWarrants, NonvotingResearchStock,
    ControllingInterest, PortShareRegister, CadreInstitutes, FoundingPledges, BarricadeReuse, RevolutionaryPress,
    PublicKitchensCharter, VeteransInOffice, AssemblyWorkshops, OldGuardRetirement, BranchSecretariat, AdmiraltyRotation,
    GeneralStaffRotation, EngineerRotation, JointQuartering, SeniorityCalendar, BranchDepots, SharedRangeDays,
    PublicWatchStations, IndependentReviewers, PublishedCoverageMaps, LimitedRetention, MarketSafetyDesk, HarbourLookouts,
    CivicOmbudsman, PublicIncidentTables, TravellingInspectorate, DelegatedBuildingCodes, RegionalTaxWaivers, CapitalInterventionFund,
    ProvincialRoadBoards, ReservedDefencePowers, IndependentGrainStores, DualAppointments, TerritorialReliefFund, InterimGarrison,
    RestorationCalendar, ProtectedConvoys, LocalServiceExams, RefugeeHostGrants, HandoverSurveys, MandateReview,
    UniformDockets, StampedReceipts, PermitDeadlines, SalariedExaminers, CentralInspectionManual, AppealsLadder,
    ProcurementRegister, CourierReturns, UnityConvention, MinorityServiceBoards, FarmersConcord, VeteransSettlement,
    SharedFestivalGrounds, ProvincialInclusion, MixedPlanningTeams, LabourGuarantees, ProtectedFoodShift, FoundryQuotas,
    DepotTimetables, HousingAllocationOffice, MachineReplacementCycle, ExportTargets, RegionalBufferStocks, PriorityRailbeds,
    LegislativeCounsel, ProvisionalDecrees, TreasuryDirection, PublicJustification, EmergencySignature, PresidentialWorksCorps,
    SunsetCommission, MandateEnvoys, TributeAuditorsOffice, ViceregalProcession, TributeInTimber, ProvincialHostels,
    LocalRetainers, RevenueRemission, CourtAppointees, PortCollectors, OpenDebateHall, DistrictCandidateLists,
    IndependentBallotClerks, CampaignWorks, RestrictedCanvassing, RegisteredReformClubs, ElectionMarketDays, PublicResultsLedger,
    ExtendedPledgeTour, BreadPromise, MonumentDeadline, VictoryInspection, DemonstrationFarm, PatronsReliefPurse,
    PersonalRoadCrew, PromiseAuditors, CivilDefenceInstructors, HarvestLeave, AlternatingShifts, FamilyRationCards,
    ReserveToolKits, TransportRehearsals, RecuperationCycle, ReadinessBond, CivilianSecretariat, ReleasedCrownLands,
    RetiringGuard, PublishedBudgets, InterimCharters, TransferCommission, IndependentAppointments, FormerPalaceClinics,
    ShopFloorArbitration, HazardPremiums, PortersAgreement, PooledHardshipPay, ReinvestmentMeeting, OneMemberOneVote,
    CooperativeNurseries, WarehouseRebates, PlanningSecretariat, CollectiveGranaryKeys, SteelTarget, UniversalWorkPlacement,
    PublicCanteenNetwork, HarvestDelegations, ReallocationReserve, PublicTransportScheme, PublicEquityOffice, HouseholdTradingRights,
    MunicipalUtilities, PublicLandBank, MixedOwnershipClinics, LicensedWorkshops, CommunityEmploymentDesk, IncomeFloor,
    ChainDelegates, SmeltersSyndicate, ShipwrightsCompact, PriorityCargoCards, InterunionSchool, CommonAccidentFund,
    HarvestSolidarity, JointContractCommittee, DelegatesBench, WorkplaceMandates, RegionalClearinghouse, RecallablePlanners,
    ProductiveHoursCensus, DelegationHostels, WorkshopClinics, ServiceCouncils, ParcelCensus, HarvestCircles,
    CommonDraftTeams, WidowsAllotments, SeedLendingBarns, FieldEdgeCommons, CollectiveThreshing, RotatingGrazingRights,
    EnterpriseTenderBoard, SocialDividend, MarketTestingRooms, ServiceProfitRule, EnterpriseAutonomy, TransparentSubsidies,
    PriceComparisonStalls, CapitalRenewalFund, WelfareCanvass, MandatedBuyouts, PensionBallot, TenantDelegates,
    SchoolLunchMandate, MunicipalFranchiseVote, ParliamentaryCostOffice, ElectoralServiceCharter, StoreCharter, NumberedFamilyBaskets,
    SharedRootCellars, NeighbourhoodBakers, HouseholdExchanges, EmergencyStoreKeys, ReturnableContainers, CommuneDeliveryDays,
    WorksJunction, RotatingMaintenanceCrews, SalvageExchange, SharedPowerHouse, PatternLibrary, EmergencyMachineShop,
    RailAndYardUnion, OccupationalMedicine, QueueInspector, EssentialGoodsLane, RepairPriorityCards, PublicWaitingLists,
    SpoilageDeadlines, SmallOrderWindow, QuarterlyStockCount, StrategicExemptions, ServicePassbooks, TransferableHours,
    RoadCrewCredits, MutualRepairNotes, ClinicTimeBank, ApprenticeRecognition, SeasonalCreditFairs, PublicLabourPension,
    RegionalPlanningOffice, InterregionalTransfers, CapitalReserveRule, DistrictCropFloors, RevisedDeliveryWindows, PlanVarianceHearings,
    NationalMachineryPool, BalancedDevelopmentGrants, TargetBallots, PrototypeVote, HouseholdDemandSurvey, CapitalProposalFair,
    MinorityProductionQuota, CitizenWorksJury, DelegatedPurchaseOrders, CommunityDesignShops, FreightNegotiators, ReturnCargoClause,
    SharedTollReceipts, ColdStorePartnership, AutonomousPortCrews, CarrierReliefFund, JointPackingStandards, DisputeExchange,
    TenancyGuarantee, MaintenanceFirst, CompactCourtyards, PublicBrickworks, RentReviewBoards, SettlementExtensions,
    HousingApprentices, AccessibleDwellings, ServiceClinics, MinimumMealBasket, OutreachRounds, SchoolMaterialsGrant,
    EmergencyFuelAllowance, HouseholdServiceMap, CaregiverContracts, PublicServiceReserve, AutomationLaboratory, UniversalToolAccess,
    DemandForecasting, ReducedWorkweek, OpenFabricationPlans, CircularMaterialBanks, ProvisionFloor, RetrainingGuarantee,
    HouseholdCoordinators, BarnRaisingCrews, BorrowedCarts, SpareRoomRegister, CommunityHarvestCall, NeighbourhoodRepairDays,
    RotatingCareShifts, VoluntarySubscriptions,
    FeastMediators, FamilyWorkPledges, ClanGuestRights, JointHuntingClaims, BoundaryCairns, ReciprocalWatchfires,
    PastureArbitration, ValleySureties, ShelterLiningGuild, SharedFuelRounds, ThawInventory, WinterMealPartners,
    LeveeCrews, WaterTurns, RisingWaterSignals, CommonDrainageCut, MusterCircles, HostTribeRotation,
    SharedDrumCalls, CeremonialEscorts, IndependentCampRights, FederatedGrainGifts, PledgeWitnesses, CommonRepairSeason,
    ApprenticePairs, WalkingHistories, CareHouseSeats, SeasonalMemory, IntergenerationalHomes, DemonstrationBenches,
    NamedSuccessors, ReducedTravelDuty, HouseholdCircle, MothersStoreKeys, SistersWorkshops, SharedCradles,
    LineageCourtyards, MarriageMessengers, EldestDaughtersLedger, GrandmothersGarden, TrialGrounds, RecordedDeeds,
    ReturningChampions, ArcheryChallenge, ShieldEnduranceTrial, DefendersHonours, ServiceFamiliesFeast, OpenRankChallenge,
    WildlifeCensus, SeasonalClosures, SharedTrackingCamps, HouseholdMeatShares, FieldButchery, QuietRangeRules,
    WateringPlaceWardens, LongHuntRelief, GatheringCalendar, SeedScatterRule, CommonDryingRacks, ClosedGrovePaths,
    ReciprocalPickingPermits, BarkHarvestLimits, BasketRelay, FruitWatch, CrossingKeepers, SeasonalLandings,
    UpriverScouts, FloodplainAgreements, SharedCanoeRacks, RiverbankKitchens, DownstreamTradeDays, FloodRouteMemory,
    AncestorRoll, InheritedRepairOaths, FamilyMemorialPlots, HeirloomTools, AncestralGuestDebts, InheritedWatchDuties,
    MemorialKitchens, LineageDisputeHearings, GroveMarkers, OpenAirDeliberations, CeremonialPaths, MedicinalUnderstorey,
    CouncilTreeNursery, VisitingGroveWardens, SeedOffering, ProtectedSprings, KinVisits, ReciprocalGuardianship,
    SettlementBridesChests, SharedFamilyGranaries, KinshipRoadDuties, CrossTownWorkshops, GuestMediation, JourneyHostels,
    SeasonalSpeakers, SowingMandate, SummerWorkParties, AutumnStocktake, WinterStudyCircles, TransitionalRations,
    MarketSeasonCharter, ReturnOfTheSpeaker, GatheringRunners, SeasonalExchangeGround, GuestFireCircles, HostSettlementQuotas,
    PublicAppointmentRing, TemporaryLodges, SharedRouteSongs, WorkBeforeDeparture, PassWaystations, ShelteredTerraces,
    RidgeWarningPosts, RopeBridgeCrews, AvalancheStores, PackTrainEscorts, PassTollCompact, HighPastureShelters,
    ShoreWatch, SharedFishingRights, RescueBoatReserve, TideTables, NetRepairHalls, BeachLandingRota,
    HeadlandBeacons, SeaFamiliesFund, StorytellerSchool, RouteRecitations, CraftVerses, GenealogyDuets,
    HarvestRefrains, PublicMemoryTrials, ListenersCorrections, JourneyingApprentices, GiftBearers, ReturnGiftLedgers,
    CeremonialSurplus, FeastInvitations, ToolExchanges, SharedCarryingDuty, HospitalityChains, PublicForgiveness,
    ScutageRolls, HomageCircuit, WardensMesses, FiefBoundaryCourts, HouseholdBins, OreDuty,
    GateFamilies, FurnaceRotation, ServiceIndentures, HeritableFees, RoyalArbitrators, LimitedHostDuty,
    LordsEquestrians, TenureByRepair, EstateArmourers, KnightServiceRegisters, MarchSurveyParties, PalatineRights,
    BorderGarrisonPlots, MarcherFair, PalisadeAllotments, ForwardGrainWagons, OutriderCourts, OutpostArmouries,
    SquireEndowments, ArmourRents, StableAcreage, EquipmentMuster, ShieldTenantPrivileges, FallowCampaignSeason,
    ForgeApprentices, BannerTenure, HiringFairCourts, CommonOvenDays, MillersShare, TenantImprovementRights,
    AgreedCartDays, HearthRepairDues, PastureCommons, IndependentBailiffs, ConcessionBonds, TollBridgeCharter,
    MarketWellClause, PierMaintenanceLease, WarehouseFranchise, OpenBiddingSeason, RoadsideTenantStalls, LeaseRenewalSurvey,
    MixedSynod, ParishCommons, CathedralPrecinct, SecularMarketRights, EstateInfirmaries, DisputedRentTribunal,
    ChapterGuestHouse, JointSeal, CastleBeacons, IndependentArmouries, SharedMasonTrains, VisitingOfficerBillets,
    OuterBaileyFair, CastleReliefRoute, CastellansMoot, CommonCisterns, MootHosts, CharteredTownSeats,
    ConsentToLevies, SealOfTheEstates, BaronialGameRights, CommonsArbitration, WardContributions, CharterCopies,
    TributeEmbassy, FixedGrainShare, TributaryAutonomy, PortTributeFleet, GiftOfStone, RemissionEnvoys,
    HostCourtResidences, TributeEscorts, EstateMortgageOffice, ConsolidatedFields, InheritanceTrusts, LandRedemptionFund,
    TenantCottages, RentInProduce, BoundaryHedges, EstateTutors, SettlerPatents, TitlesByCultivation,
    PathfinderEstates, FrontierCourtDays, InheritedOutposts, FirstMarketExemption, SurveyorsCabins, DevelopmentPledges,
    ProvincialConvoys, SharedFrontierMaps, BorderIronworks, ReliefInDepth, MutualAlarmPosts, IndependentWarChests,
    FrontierCommandSchool, EngineersOnLoan, EmergencyDiet, RotatingCampSeats, CommonDefenceOath, LimitedHighOffice,
    SeparateProvisionTrains, SiegeContributions, CrisisHostels, RestoredLocalCharters,
    MandateReaders, TempleExemptions, ScribesConvocation, DaysOfHospitality, CopyistsRota, CharterIndex,
    FireproofRepositories, ReadingPrivileges, HospiceCharters, LitterBearers, RoadsideWaterCasks, SafeConductLetters,
    CloisterGrants, NoviceDuties, RuleOfHospitality, SelfReliantWorkshops, InterpretersVigil, HedgedPlanting,
    AlternativeRoutes, DissentingReading, LodgingCharters, PilgrimFerries, WaymarkCrews, GatheringKitchens,
    PublicDisputationsHall, ProtectionForDissent, GradualAdoption, TravellingTranslators, WitnessFamilies, RegaliaWorkshop,
    InterregnumWardens, CoronationRemission, PatronageLedger, RegionalCraftContests, ReciprocalFeastDays, SanctuaryRoads,
    FoundationCrews, OfferingCourts, CeremonialRehearsals, MasterBuildersSchool, ConclaveStewards, ClericalBallotRecords,
    TemporarySee, VisitingElectors, ElectionSanctuary, DebateInSeclusion, RegionalNominations, CommonEndowment,
    MissionHosts, LanguageExchanges, TravellingBookCases, LocalInvitationRights, ReturnBriefings, GuestHouseWorkshops,
    StudyVoyages, SharedMealCustoms, RetreatLodgings, VoluntarySimplicity, SharedWardrobes, UnadornedHalls,
    QuietMarketDays, WalkingCommitments, SparingHarvest, LabourOffering, ChapterRecognition, RotatingTeachers,
    ContemplativeChapter, CultivatorsChapter, ServiceChapter, CommonRuleHearings, ManuscriptExchange, RegionalGuestHouses,
    MediationSecretariat, NeutralMeetingGrounds, EnvoySafePassage, RestitutionAccounts, WitnessedAgreements, DisplacedFamiliesOffice,
    PeaceConvoys, SummitKitchens,
    PatronsFoundationGuild, MasterMasonLineages, MemorialWindows, ChoirSchool, StoneDeliveryPledges, GenerationalBequests,
    ScaffoldInspectors, PilgrimPrecinctInns, ContemplationGardens, PhilosophersWalks, SeasonOfSilence, OpenReflectionCircles,
    RetreatProvisions, IllustratedMeditations, ReturnToService, SmallHermitages, SeniorBenchRules, PublicQuestionsSession,
    LayScholarshipFund, JointFinanceCommittee, ParishReturningOfficers, EmergencyConsent, BenchRotation, CivicPulpits,
    PublicForecasts, UncertainHarvestReserve, WitnessedDeadlines, FailedPromiseHearings, TravellingProclaimers, RecordOfFulfilments,
    PracticalContingencies, IndependentObservers, AssemblyHosts, CommonObservanceDays, DissentingSeat, SharedSanctuaryFund,
    IntercommunityKitchens, CouncilInterpreters, IndependentCalendars, MediatorsOath, RenewalWitnesses, MutualCareClause,
    MaintenanceCovenant, GranaryUndertaking, AnnualReckoning, PledgedRescueCrews, TransferOfPromises, VoluntaryRelease,
    RescueVaults, EmergencyCarriers, RestorersCircle, NightCourtyardGuard, CatalogueOfFragments, SiteEvacuationMaps,
    CeremonialEscortSchool, OpenCollections, CharityKitchens, ServicePledges, SharedAlmshouses, VolunteerDispensaries,
    SchoolroomGifts, HouseholdVisitation, TransparentGiving, HarvestForOthers, MissionPackers, HostingCircuit,
    PortableSchool, RiversideMeetings, VisitingHealers, RoadsideHearings, ItinerantRepairs, ReturnInvitations,
    PublicRallies, PersonalEmblems, LeadersWelcomeRoad, SponsorsClinics, OfficialBiography, LoyaltyDecorations,
    ReputationHearings, PersonalReliefTrain, ContingencyCaches, ShelterRehearsals, EvacuationTrails, SeedPreservationVaults,
    CommunityReassurance, RedundantWaterworks, PostponementReviews, RebuildingTeams, ObservationCalendar, StarPilotExchange,
    SolsticeFields, MoonlitGatherings, ObservatoryMasonry, StarRecordCopies, RevisedPlantingTables, PublicSkyLessons,
    SeasonalReserves, RiverRestDays, SacredOrchardDuty, HabitatSurveyWalks, TimberRenewalPromise, LowImpactShelters,
    CeremonialSeedExchange, RestorationPilgrims, MemorialDedications, FamilyWitnessAccounts, InheritedHomeGrants, DaysOfRemembrance,
    NamedGardenPlots, LineageApprentices, MemorialRepairDuties, ReturningHouseholdRoutes, InterfaithForum, CommonSchoolCharter,
    RotatingQuietDays, SharedKitchenStandards, NeutralCivicHalls, MinorityPetitions, NeighbouringCelebrationFund, JointCustodianship,
    RangeTutors, FletchingTrials, RovingMarks, TournamentPurses, SectorReliefOrders, FrontierSupplyStations,
    ExchangePatrols, RotationJournals, WallInspectionRoutes, InterlockingTowers, GateCourtyards, BlockhouseProvisioning,
    VowedCompanies, OathOfHospitality, OathOfVigilance, OathOfStewardship, ContractRetainers, BackPayFund,
    MarchAllowance, SiegePremiums, LocalReserveBooks, VillageMusterKitchen, SeasonalStandDown, NeighboursRedoubt,
    PersonalDetails, ChamberWatch, VettedRecruits, RelocationEscort, ProjectDraughtsmen, CertificationTrials,
    StoneThrowingGrounds, MobileWorkshops, RankAssembly, DemobilisationRights, ReserveRepresentation, CampaignQualifications,
    TerritorySketchbooks, NeighbouringWatchLines, PatrolForageBags, QuietRestCamps, OfficerClasses, FieldExaminations,
    ReliefExercises, VisitingVeterans, EngineeringCadets, MountedExaminers, StaffGames, SupplyLectures,
    ForwardSupplyContracts, StagingCamps, AdvanceSurveyCorps, TransportFlotilla, CampaignRationPacks, PortableSupplyRecords,
    RearAreaWorkshops, HomewardRotation, VeteranLandGrants, ServiceFranchise, ReserveMentors, PensionWorkshops,
    CampaignMemorials, DemobilisationFarms, ServiceCreditClinics, BorderSettlerCompanies,
    CompanyTrials, MixedTeamRelays, VeteransJudges, SharedFieldKitchens, ArchersTrophy, EngineerContest,
    SportsmanshipCompact, HostingRights, RemountStuds, BloodlineRegistry, PastureReserve, SaddleWorkshops,
    RiderFamilies, WateringStops, RemountAuctions, HorseTransportBarges, BatterySchool, RangeTables,
    LimberWorkshops, SupplyCaissons, ObservationDetachments, GunnersRestSchedule, GunFoundryStandards, EmplacementCrews,
    JointPlanningOffice, CommonReliefRoads, BorderRefugeCompact, MutualInspectionDays, InteroperableStores, CoastalSupportTreaty,
    CommonDefenceFund, ForwardRepairAgreements, ProcurementContracts, StandardReceivers, ArmourPlateLots, MobilisationStockyards,
    ContractAuditors, TestFiringGrounds, CivilianRefitClause, OvertimeCanteens, CareerAcademy, PensionAccounts,
    ServiceWageGuarantee, CompanyHousingAllowances, PracticalPromotions, DischargeCourses, SpecialistRetention, PaidHomeLeave,
    CivilResistanceCharter, EmergencyHouseholdGrants, VillageAutonomyPacts, VeteranRepresentatives, CivilRecordsNetwork, MarketReopeningFund,
    ReturnCommittees, ReconciliationHearings, FleetCommandOffice, DocksidePromotionBoards, SeaServiceVote, AdmiraltySupplyOffice,
    CoastalReservePay, ShipyardHospital, FlagshipNavigationSchool, CommercialEscortDuty, TheatrePlans, SharedCampaignReserve,
    ReliefContingency, SeasonalSupplyForecast, NavalAlternative, ForwardEngineers, ReadinessReviews, FallbackHeadquarters,
    HonourInvestiture, ParadeCompany, CeremonialArchers, StandardsOnLoan, MemorialGuard, RegimentalBenefactors,
    HonourRestitution, ReliefColours, MandateDelegates, NeutralReliefCorps, JointObservationPosts, ConsentReviews,
    MedicalTransportCharter, ServiceRotationFund, CivilLiaisonTeams, ObserverDebriefings, EvacuationShelters, SecondLineStores,
    HouseholdMusterPoints, SalvageColumns, DeepWatch, PriorityCareLists, FinalReserveTraining, ContinuityCouncil,
    MasterplanStudio, BlindDesignJury, MaterialLibrary, CivicPerspective, ChassisPrototypes, CivilianFleetLeasing,
    SparePartsWarranty, ModelYearShowroom, SeasonalPatternCutters, RepairCounter, HouseholdFittings, RegionalDyers,
    FamilyExpeditionBonds, HarbourArbitration, JointCargoPools, VoyageTutors, ModuleMaintainers, ReleaseWindows,
    LegacySupportDesk, InterfaceStandards, ForeignBranchOffices, ConsolidatedTreasury, LocalDirectorMandates, MarineFreightDivision,
    AuditedRemittances, DivisionalProcurement, ExpatriateLodgings, RegionalTrainingCentre, RoadmapReview, EarlyAccessProgramme,
    BackwardCompatibility, GenerationChangeover, PatentLicensingOffice, RepairableDevices, HardwareAccelerator, SharedDeveloperCampus,
    ShopRefitCrews, StreetCornerLeases, MerchandiseRotation, CentralReturnsDesk, LoyaltyDiscounts, FootfallSurveys,
    OutOfTownStores, NightDeliveries, RefrigeratedDepots, ShortDatedSales, FarmGateCollection, RegionalProduceBuyers,
    BakeryCounters, EmergencyFoodParcels, ReusableCrates, CentralSortingLines, FurnitureCatalogue, ModularJoinery,
    BespokeCabinets, UpholsteryDepartment, FirstHomeSets, TimberSeasoningSheds, DeliveryAssemblyService, PublicHallFurnishings,
    HotelReception, LaundryExchange, SeasonalGuestLists, TransferCoaches, ConferenceSuites, KitchenApprentices,
    EmergencyRoomBlocks, HarbourReceptionHouses, CircuitDesigners, PrecisionAssemblyRooms, ComponentSorting, PortableTestingKits,
    AssemblyRework, PowerEfficiencyRatings, InstrumentOrders, ConsumerServiceSchools,
    CollectionDesigners, WoodenFigureSets, SoftToyStudio, RepairablePlaySets, SchoolPlayRooms, HolidayPackingCrews,
    ToyLendingLibrary, FamilyTestPanels, ManuscriptCommission, ClassroomEditions, TravellingBookstalls, RecycledPaperMill,
    IllustratorsRoyalties, HouseholdReadingRooms, CorrectionSlips, RegionalBooksellers, GrowerContracts, AdvanceSeedOrders,
    FieldEquipmentLeases, VariableCropDeliveries, SoilImprovementGrants, ContractorHousing, ProduceInspectionTags, PoolingAgainstLoss,
    QualityAuditOffice, AccessPartnerships, CommunityCareSchools, PatientTransportGrants, HealthResearchCharter, ClinicRepairTeams,
    PublicAccessReports, DistrictServiceAgreements, HouseBrand, BotanicalBuyingOffice, ReusableGlassCounters, CulturalPreferencePanels,
    ScentedGiftPacks, CraftColourWorkshops, RegionalDemonstrators, TransparentSourcing, RelayPlanning, SubscriberServiceDesk,
    MaintenanceVehicles, CommunityAccessPoints, SignalCoverageAtlas, LineCrewApprentices, PriorityPublicLine, OpenEquipmentPorts,
    ClaimReserves, LossAdjusters, BuilderRiskPool, MarinePolicies, SalaryProtection, FirePreventionSurveys,
    EmergencySettlementDesk, PublishedPremiums, ResidentialEstates, VacancyExchange, TenantRepairGuarantee, NeighbourhoodValuations,
    MixedUseFrontages, CommuterCorridors, StarterTenancies, ConvertedWorkshops, PublicWorksTenders, CivilEngineeringDivision,
    MaterialPurchasingDesk, ContractorTrainingYard, RedeploymentClauses, QuarryPartnership, IndependentSiteInspectors, MilestonePayments,
    LaunchFinance, GroundStationLeases, PayloadStandards, ServiceAgreements, FlightReadinessReviews, OrbitalWeatherDesk,
    FuelDeliveryWindows, PrecisionGroundworks, OriginalStoryRights, SharedCostumeStores, RegionalPerformanceTours, AdaptationCouncil,
    PublicScreeningHalls, CastShareAgreements, StudioEquipmentPool, ArchiveRestorations, AthleteSponsorship, EnduranceShoeTrials,
    TrainingKitOrders, CompetitionTailors, FieldFeedbackSessions, ClubUniformFund, WeatherproofFabricLab, TeamEquipmentExchanges,
    SignatureAtelier, NumberedEditions, CraftProvenance, PrivateFittings, CaravanSafeguards, PreciousOffcuts,
    PatronSalons, HeirloomService, FieldPrototypes, MobileThreshers, PloughForgings, RepairCallouts,
    CooperativeHireFleet, DemonstrationFields, IrrigationAttachments, SmallholderWarranty, FranchiseLicenceOffice, RegionalRecipeTrials,
    KitchenFitoutGuides, InspectionVisits, SharedIngredientOrders, ApprenticeOperators, NeighbourhoodSeating, RoyaltyReinvestment,
    LotPreparation, PublicBidRegisters, InspectionDays, WarehouseAuctions, SeasonalPlantSales, CollectorPreviews,
    FreightGuarantees, SmallBidderCredit, AuditEngagements, FixedTermTeams, ProcurementDiagnosis, WorkshopPlacementStudy,
    InterimOperationsDesk, KnowledgeHandover, IndependentForecasts, PerformanceFee, VacancyNotices, ProbationSupport,
    PortableReferences, RegionalPlacementTravel, SeasonalLabourLists, SkillsAssessmentRooms, CommissionCaps, ReturnPlacementPromise,
    ProtectionContracts, EscortRosters, WarehouseWatch, GuardReliefTeams, CommunityReportingDesk, EmergencyWardContracts,
    GateMaintenanceClause, CommercialPatrolCharter, AssemblyJigs, AlloySupplyAgreements, FlightTestSchool, ComponentCertification,
    PrecisionLogistics, ExperimentalWingShop, SupplierContinuityFund, SharedToolingSchool, FreightTimetables, BackhaulAgreements,
    PriorityFoodHolds, DrydockSlots, PilotageRetainers, PassengerCabins, PortTransferCranes, EmergencyDiversions,
    PitchRoom, CharacterWorkshop, BackgroundPainters, FrameArchive, ProductionRelay, PublicPreviewEvenings,
    ApprenticeAnimators, CostumeReferenceWardrobe, AcquisitionDesk, SharedCorporateServices, SubsidiaryAutonomy, IntegrationWorkshops,
    PortfolioReserves, MergerReviewBoard, ManagementExchanges, ConsolidatedPropertyRegister,
    LoanAppraisers, ReturningPrincipal, GranaryReceipts, BranchSafes, IllustratedLots, HammerPrices,
    ReverseAuctions, UnclaimedLots, IssueAuditors, SettlementFinality, EmergencyLiquidity, NoteEngravers,
    SterilisationBonds, InterbankClearing, WageIndexation, RegionalIssueOffices, AllocationCommittee, DividendReinvestment,
    BridgePortfolio, FoundryHoldings, TimberPartnerships, TenantCoownership, WorkingCapitalDesk, PatientCapital,
    ProxyBallots, RatifiedBudgets, FarmMachineryPool, MemberGuarantees, VillageTreasurers, CommonTransportLoan,
    EqualCreditLimits, HarvestInstalments, DamageAssessors, ReplacementCover, NeighbourhoodFirebreaks, ContinuityInsurance,
    WidowBenefits, MobileClaimsOffice, MutualFoodCover, RepairDeductibles, MarineUnderwriters, ReturnedBills,
    FreightAdvances, DocksideFactors, BottomryLoans, OverlandCorrespondents, ExportPackingCredit, ReturningCrewFund,
    SiteInspectors, CompletionCertificates, PublicUtilityBonds, ApproachRoads, StoneSupplyLoans, EmergencyRebuilding,
    IrrigationFinance, WorksiteRetention, PublicFilings, TurnoverIndex, FactoryListings, MinorityProtection,
    OpeningBell, SecurityReceipts, CircuitBreakers, DividendCalendar, DebtConversionDesk, RedemptionRegister,
    SinkingFund, RoadTollPledge, BudgetHearings, DefenceDebentures, WagePriority, DebtCeiling,
    SavingsOrganisers, FirstHomeGrants, PassbookAccounts, WeddingShares, ToolPurchaseClub, EmergencyWithdrawals,
    SmallGardenLoans, SchoolSavingsBooks, FounderMentors, PatentRoyalties, WorkshopIncubators, PilotOrders,
    FailedVentureSalvage, SeedGrants, EquipmentLeasing, FounderBuyouts, AssetHedges, VestingSchedule,
    IntergenerationalShares, MineRoyalties, ForestEndowment, InfrastructureTrust, StabilisationReserve, PortHoldings,
    ServiceReviewers, FirstAnnuities, RetiredCraftsmen, HouseholdSurvivors, VeteranContributions, PensionGardens,
    DeferredRetirement, CostOfLivingReview, DeliveryBrokers, WarehouseWarrants, GradeInspectors, GrainFutures,
    TimberLots, OreContracts, CoastalFreightTerms, SettlementMargins,
    VisitingFellows, JointAuthorship, InstrumentLibrary, CompetingProposals, ChallengeExaminers, StampedDrawings,
    FailureArchives, ResidentEngineers, ObservatoryPatrons, EpochTables, EclipseGatherings, PrecisionClockmakers,
    LivingCollections, VarietyExchange, OrchardWardens, PressedSpecimens, SurveyContracts, ReciprocalAtlases,
    ContourSchools, PackMaps, DemonstrationModels, RoyaltyPools, RepairPatents, IndependentFabricators,
    PracticalAppointments, OfficeRecords, TechnicalAppeals, CompetencyRotations, OpticalBench, RepeatedMeasurements,
    PendulumStandards, HeatEngines, QuietChambers, PortChronometers, StressModels, VisitingLectures,
    ExcavationPermits, ReconstructedCourtyards, StratigraphyLessons, SalvagedMasonry, MuseumStores, OralSiteHistories,
    ConservationMortar, GuidedRuinWalks, TerrainSections, DocumentedVeins, AggregateMaps, FaultSurveys,
    SpecimenCabinets, CoreDrillers, SpringSurveys, BedrockFoundations, ObservationPosts, VerifiedForecasts,
    GaleSignals, FrostCalendars, RainGauges, SeasonalFreightTables, StormShelters, WeatherBalloons,
    ResearchCruises, SoundingCharts, TidalWindows, CoastalNurseries, DeepWaterGear, MarineArchives,
    ShoalMarkers, HarbourSampling, ProblemSeminars, PlanningTheorems, PackingProblems, LandDivision,
    ProjectiveDrawing, NavigationExercises, AllocationTables, PublicConjectures,
    ReliabilityRigs, CertifiedMechanisms, ModularActuators, SafetyInterlocks, AutomatedSorting, MachineVision,
    ReclaimedComponents, OperatorRetraining, MonitoringPosts, RestorationMaps, RiparianBuffers, CleanWorkshopRules,
    WasteAudits, PublicExposureReports, HabitatCrossings, NeighbourhoodAirSurveys, SamplePreparation, DurabilityReports,
    WeatheringYards, AlternativeBinders, TensileFabricTests, RefractoryLinings, LightweightFrames, ReuseStandards,
    PairedTestPlots, YieldRegisters, FallowRotation, SeedWeighing, FarmerFieldSchools, DroughtPlots,
    CooperativeHarvestTrials, TrialBarns, ObservationHides, FieldSightings, MigrationCorridors, QuietPatrols,
    TrackLibraries, HabitatWardens, SeasonalExclusionZones, CoastalCounts, NestSurveyors, SeasonalColonyLedger,
    TrailSketches, ProtectedMounds, ObservationLenses, SoilDisturbanceMaps, MicrohabitatShelters, NaturalistNotebooks,
    FieldCommissions, TravellingExhibits, PaddedTransitCases, PortableConservation, ExpeditionGuides, ProvenanceRegisters,
    MobileStorehouses, LocalCustodians, ComparativeLexicons, InterpretersAbroad, BilingualSchools, PortInterpreters,
    CourtTranslators, RegionalGlossaries, MultilingualSignage, ApprenticeInterpreters, EndowedChairs, RecordedDebates,
    PracticalEthics, SchoolsOfLogic, PublicGardens, CivicVirtueLectures, HouseholdDialogues, TreasurySceptics,
    ExpeditionBudgets, ReturnSymposia, AdvanceCamps, SurveyVessels, SpecimenCouriers, FrontierProvisioning,
    EquipmentRegisters, FieldCorrespondence, OpenChallengeNotices, PrizeDemonstrations, HouseholdInventions, WorkshopJuries,
    PrototypeGrants, AccessibleTools, PublicDesignArchive, UnsolvedProblemsBoard, ProtocolRegistry, IndependentConfirmation,
    ControlWorkshops, BlindReviewPanels, NegativeResultsArchive, CalibrationSchedules, IndependentFieldTrials, EvidenceHearings,
    AnonymousPapers, AppointmentsList, PracticalExaminations, SecondSittings, FacultySpeakers, RecordedResolutions,
    RotatingFellowships, TownDelegates, WalkingSurveys, NeighbourhoodClassrooms, SchoolCrossingPatrols, SharedSchoolMeals,
    FamilyEnrolmentCards, BuildingCommittees, EveningClassrooms, SchoolGardens, EntrancePortfolios, GraduateSponsors,
    TuitionRemission, GuestMasters, PrizeExhibitions, PreparatoryTutors, PatronsGallery, ScholarLodgings,
    ResidentialWardens, AlumniLetters, DormitoryWorkshops, CommonSupper, VisitingWeekends, HouseCompetitions,
    LinenStores, StudyHallDuty, EmployerSyllabuses, PlacementContracts, DayRelease, MachineShopPractice,
    BuilderPlacements, FieldQualifications, TradeConversions, InstructorExchanges, CadetIntake, ExerciseDebriefs,
    MapRoomDuty, CadetFirstAid, QuartermasterClasses, VeteranHousemasters, CommandRotations, EngineeringExercises,
    CorrespondenceCourses, CompletionAwards, WeekendTutorials, BorrowedClassrooms, HomeStudyGrants, PortableReadingCases,
    CreditTransfers, OpenDemonstrations, ApprenticeRolls, JourneymanPieces, PairedWorkbenches, LodgingAllowance,
    CraftLineages, SharedMistakes, RotatingMasters, WorkshopInheritance, LibraryShelving, InterlibraryLoans,
    ChildrensCollections, RepairBindery, MarketReadingRooms, DepositoryCopies, LibraryCouriers, PracticalHandbooks,
    CircuitPlanners, TravellingLessons, SubstituteRegisters, SchoolhouseHosts, PortableBlackboards, LocalTeachingStipends,
    ReadingWagons, SeasonalLessons, ExchangeSecretaries, JointDegrees, VisitingScholarHomes, TranslationFellows,
    ArrivalBursaries, InternationalColloquia, SharedFieldwork, ReturningLecturers, BursaryApplications, AwardRegister,
    HardshipAllowances, ToolScholarships, MealStipends, RuralPlaces, DonorMatches, EmergencyAccommodation,
    SocietyCharters, StudentReferenda, CampusNewspapers, CooperativeCanteens, SportsSocieties, TenantAssemblies,
    DebatingUnions, WorkshopSocieties, RetrainingCentres, SecondCareers, PriorLearningCredits, FlexibleShifts,
    WorkTrials, ReturnerGrants, NeighbourhoodTutors, RetirementWorkshops,
    ClinicalTutors, GraduatePhysicians, WardLibraries, SupervisedPlacements, FacilityRegisters, ReferralTeams,
    TransportWardens, ReliefStaffPools, RegionalLinenService, FamilyWaitingRooms, MaintenanceRotations, SharedBedLists,
    DistrictPreventionTeams, CoverageReviews, CleanWaterBoards, SchoolOutreach, MarketInspectors, CommunityKitchens,
    OpenServiceMaps, HousingSurveys, StandbyTeams, RescueCitations, EmergencyLanes, RapidShoring,
    ShelterStores, VolunteerSpotters, ReserveVehicles, CapitalContingencies, ReturnPlans, SupportedPlacements,
    AdaptedBenches, ShorterJourneys, SkillsAssessments, CompanionShifts, IncomeBridges, RecreationHalls,
    MobileClinicRoutes, RemoteVisits, FieldLodgings, SupplyMules, VillageLiaisonPosts, PortableScreens,
    FarmVisitCalendars, RovingRepairCrews, VolunteerDrivers, CompletedTransfers, NeighbourCallTrees, DepotGarages,
    DonationDrives, RouteMarshals, ComfortPacks, RespiteRotas, WelfareInspectors, HerdReviews,
    PastureShelters, WildlifeCorridors, FeedAudits, DroversSchools, DraftAnimalRest, MarketPens,
    ListeningCircles, CommunityFacilitators, QuietCourtyards, NeighbourVisits, WorkerRestAgreements, FamilySupportHours,
    GardenGatherings, VeteranDiscussionGroups, CoverageNegotiators, GuaranteedTerms, SharedFundingFormula, TrainingGuarantees,
    AccessPasses, WaitingTimeReports, MinimumSupplyLists, NegotiatedOvertime,
    FieldAgreements, HarvestSettlements, SeasonalLodgers, SharedThreshingFloors, SuccessionGrafts, VintageNotebooks,
    FruitDryingRacks, ShelterBelts, GranaryRotas, CommonMeasures, HarvestBrigades, FarmhouseDormitories,
    CommonGroundRules, CollectiveToolCare, GrainKitchen, StorehouseReceipts, PasturePermits, SeasonalDroves,
    RoyalDroveRoads, WinterFodder, WoolTithes, WatchShepherds, TravellingHouseholds, PastureFairs,
    GrainEnvoys, ShipmentGuarantees, EmergencySilos, PublicWeighhouses, MillingConcessions, PortElevators,
    DomesticPriority, ReserveAuditors, PaddySluices, SharedFloodingCalendar, ChannelWalkers, TransplantingTeams,
    EmbankmentCrews, WaterShareCourts, DrySeasonStores, PaddyFootbridges, TastingPanels, RegionalLabels,
    TerraceTrellises, CellarMasters, PickingWindows, GrowerAssemblies, CooperContracts, HarvestGuests,
    EstateCharters, LeaseReviews, WorkerCottages, BreakSchedules, IndependentPayClerks, RoadEasements,
    KitchenAllotments, ForemanTraining, ApiaryGrants, HoneyMarkets, PollinationRoutes, MeadowAgreements,
    WaxWorkshops, HiveShelters, SeasonalObservers, FamilyHoneyStores, MachineryTimetables, SharedOperators,
    EquipmentSheds, FuelShares, BreakdownPool, FieldAccessLanes, MemberInduction, HarvestPriorityLists,
    SurplusSurveys, QuotaCertificates, NutritionFloor, PortGranaries, ExportGrading, ColdFreight,
    SeasonalContracts, AlternativeBuyers, MulchExchanges, CompanionPlots, EdibleBorders, RotatingGroundCover,
    GravityWatering, CommunityNurseries, ForestGardens, HandToolExchange, SeedArchives, RecoveryPlantings,
    NeighbourSeedLoans, IsolatedTestBeds, DuplicateCollections, SeedHistories, TravellingCollectors, DryingRooms,
    StockFairs, RecordedSales, FeedRations, DrovingContracts, MarketWateringPoints, CommonGrazingCourts,
    StableBuilders, WinterHerdCounts, CanalRights, DownstreamDeliveries, ChannelMasons, GatehouseRecords,
    TowpathContracts, DroughtPriorities, FloodRefuge, DistrictWaterCouncils, GlazingCrews, ProtectedBatches,
    HeatAgreements, FrameSalvage, VentilationRounds, SeedlingDeliveries, WinterProduceStalls, SchoolGlasshouses,
    ContourStakes, TerraceMasons, SwitchbackTrails, RetainingWalls, MountainPorters, HighPastureStores,
    SlopeInspectionDays, TerraceCooperatives, ShelteredBeds, SeasonalFlushes, CellarLeases, ReusedRacks,
    CollectionBaskets, GuildTasters, DryGoodsStalls, CoordinatedPicking, OrchardNovices, MasterGardeners,
    CloisterTrees, GraftingManuals, PruningWorkshops, GuesthouseMeals, MonasticPlantMarkets, PreservationCellars,
    VillageInvitations, FeastTraditions, MarketDecorations, FestivalKitchens, GrowerPrizes, TravellingPerformers,
    VolunteerCleanup, LeftoverParcels,
    ConcessionSurveys, RoyaltySettlements, OreSortingFloors, ReliefGalleries, BidEstimators, HandoverBooks,
    TimedDeliveries, OvertimeAgreements, GridSurveyors, RestorationPriorities, FactoryLoadLimits, RemoteServiceTeams,
    GlazingOrders, ClearPanes, HeatRecovery, CratingBenches, MillAgreements, CertifiedConsignments,
    BilletReserves, RollingMillFitters, ForestryBoundaries, CuttingRecords, RestedCompartments, PortableSawmills,
    GeothermalSoundings, SeasonedCrews, RidgelineRefuges, HeatproofDepots, LineSupervisors, BatchRegisters,
    RotatingLineCrews, GuardedMachinery, RepairWindows, FactoryCanteens, NightDispatch, ShopFloorElections,
    DistrictSpecialisation, LinkedOrders, BufferWarehouses, InterdistrictStandards, MutualMaintenance, FreightCouncils,
    SpecialistLodgings, LocalSupplyPacts, SalvageBerths, RetirementInventories, RecoveredSpars, PlateSorting,
    RopeSalvage, RetiredMariners, DockSafetyWatch, SalvageAuctions,
    ToolDemandSurveys, FulfilledRequests, InterchangeableHandles, MobileSharpening, LoanChests, MineToolOrders,
    ApprenticeToolkits, RuralRepairDays, KilnFoundations, FiringLogs, ClayJarStores, RoofTileOrders,
    DecorativeGlazes, WaterJars, KilnCooperatives, ClayPipeSections, ClothingPatterns, SeasonalWardrobes,
    WinterLinings, SailclothOrders, GarmentMending, LoomTenders, UniformCuttingRooms, HouseholdSpinning,
    MillwrightPlans, OfficialStationery, FibreSalvage, PulpwoodContracts, TravellingPrinters, SchoolPaperAllowance,
    DuplicateLedgers, FormLibraries, MachineCommissions, RetrofitManuals, InterchangeableDrives, InstallationTeams,
    PowerTrials, FarmAttachments, HoistOrders, OperatorGuarantees, GaugeMakers, CertificationMarks,
    ControlledWorkshops, ReferencePieces, AssemblyTolerances, IndependentInspectors, PrecisionApprentices, InstrumentCases,
    CollectionDepots, ReclamationCrews, SalvagedFrames, MetalSortingLines, RemnantCloth, LocalExchangeDays,
    DeconstructionPlans, CrateReturns, LineDesigners, CycleCounters, ManualOverrides, ScheduledLubrication,
    PartsCabinets, TransitionClasses, RemoteCutoffs, UnattendedShifts, MasterStudios, SignedPieces,
    LimitedCommissions, CraftDemonstrations, MaterialSelection, WorkshopCourtyards, FamilyMarks, TravellingExhibitions,
    MasterPlanners, PhaseHandover, ConstructionCamps, BulkStoneOrders, ServiceRoads, SurveyArchives,
    InspectionGalleries, PublicProgressDays,
    RouteConcessions, ThroughServices, PlatformPorters, LocomotiveSheds, AllianceOffices, ThroughTickets,
    WeatherDiversions, BaggageTransfers, DispatchDesks, PunctualDeliveries, SpareSatchels, RemoteCommissions,
    DepotFranchises, LongHaulLogs, DriverRestStops, ReturnLoads, DepotMechanics, BridgeWeightNotices,
    RefrigeratedLoads, EmergencyFreight, DriverLicences, HouseholdFares, NightRanks, SharedGarages,
    NeighbourhoodDispatch, FareHearings, AccessibleVehicles, MarketStands, CommuterTimetables, WorkplaceConnections,
    NeighbourhoodStops, PlatformShelters, InterchangeHalls, ShiftPasses, RollingStockWorkshops, SchoolServices,
    ContainerManifests, ArrivalWindows, PortCranes, SealInspections, MixedConsignments, CoastalWarehouses,
    HarbourTugs, ContainerReturns, PostageIssues, HouseholdRounds, ForwardingAddresses, MailSortingRooms,
    RegisteredPackets, PostalSavingsWindows, RuralLetterCarriers, PublicNoticeBoards, WaterwayConcessions, LockPassageLogs,
    ChannelMaintenance, TowpathStables, CanalWarehouses, GateEngineers, DroughtAllocations, CanalRescuePosts,
    CrossingSurveys, OpeningCeremonies, StonePiers, TimberSpans, LoadNotices, ApproachMarkets,
    NightCrossingLamps, PublicPassageCharters,
    RouteClassifications, MaintenanceCertificates, ShoulderCrews, GranularFoundations, FreightBypasses, RoadsideInns,
    ContingencyDetours, HighwayLighting, TransferAgreements, ContractLedgers, IntermodalSheds, CommonCargoFrames,
    LastMileTeams, ColdTransferRooms, UnloadingDrills, ContingencyShipments, DepartureWindows, ArrivalRecords,
    ApronMarshallers, TerminalWorkshops, FuelPriorityRules, GroundConnections, ReserveStands, PassengerLounges,
    CaravanCharters, ConvoyRecords, PackSaddlers, EscortRotations, WaysideWells, BazaarBookings,
    RouteScouts, DepartureReserves, LandingCharters, ShuttleCrossings, SlipwayCarpenters, WeatherHolds,
    FamilyTickets, LoadingMarshals, EmergencySailings, ShoreWorkshops, GradientSurveys, PermanentWayCrews,
    BallastQuarries, CuttingGalleries, SleeperContracts, SurveyCamps, BridgeInspectionCars, DistrictStations,
    CourierCooperatives, LocalDrops, CycleLanes, WheelRepairKiosks, ParcelPanniers, MarketShortcuts,
    EmergencyMessengers, SchoolRidingLessons, BrokerDesks, MatchedLoads, EmptyReturnRegister, ShortNoticeContracts,
    DamageHearings, CarrierReferences, BulkCargoRates, FoodPriorityDesk, CorridorNegotiators, JointPassageRights,
    CommonInspectionForms, RoadsideTranslation, MaintenanceTreaties, EmergencyPassage, CoastalExtensions, PublicTollTables,
    LaunchCalendars, CompletedFlights, LandingBeacons, PayloadFixtures, RemoteTrackingSchools, LaunchSiteRoads,
    LongMissionStores, ArrivalHalls,
    PitchingCharts, PennantArchives, LeadoffScouts, BatMakers, HalfCourtSets, BenchContributions,
    NeighbourhoodCourts, DefensiveScreens, CornerTeams, WinningPurses, FootworkCircles, EquipmentChecks,
    OpenPairings, TournamentBulletins, SimultaneousDisplays, RatingAppeals, TourSecretaries, SeriesHonours,
    BowlingChanges, GroundStewards, SupportRiders, StageJournals, SprintTrains, WheelExchanges,
    AcademyRecruitment, GraduateFixtures, TransferCommittee, PressingPractice, RinkMaintenance, SeasonFixtures,
    RollingLines, SkateWorkshops, ChassisDrawings, RaceTelemetry, PitRehearsals, FuelStrategies,
    StableFitters, StartingRecords, RestPaddocks, SaddleTrials,
    ForwardDrills, TryCelebrations, BacklineAngles, ReplacementBenches, RingsidePromotions, ChampionRoll,
    RehearsalPartners, TouringCostumes, BelayInstruction, FinalRouteRecords, EnduranceCircuits, HoldWorkshops,
    CliffSurveys, RopeInventories, QualificationOpens, RouteReaders, TrackClinics, MedalTables,
    ThrowingCircles, RelayExchanges, FieldEquipmentCrews, DistanceSquads, JumpingPits, ClubMeets,
    LaneAllocation, RelayStandards, PoolEngineers, OpenWaterWatches, RestIntervals, SwimSchools,
    LaneMarkers, VisitingSquads, PrivateCoaching, TitleHonours, TournamentCalendars, StringingRooms,
    CourtSurfaces, MatchAnalysts, TravelScholarships, PracticePartners, PairSelection, DoublesHonours,
    SinglesLadder, RacketServices, EveningHallSlots, ShuttleSupplies, PartnerRotations, NeighbourhoodChallenges,
    ReceptionDrills, SetLeaders, RotationCharts, BlockingPairs, SpecialistSetters, NetWorkshops,
    CommunityLeagues, TournamentHalls, SpinPractice, RubberRecords, CounterattackClasses, DefensiveExchanges,
    TableMakers, DistrictLadders, PortableSets, UmpireSchools,
    RoutineDesign, ExecutionScores, FloorSpecialists, ApparatusChecks, LandingMats, BalanceWorkshops,
    DisplayTeams, CommunityGymnasia, DojoKeepers, GradeRegisters, InstructorLineages, PartnerEtiquette,
    FootworkPaths, RestDays, PracticeUniforms, VisitingExaminers, CertifiedScales, RecordBooks,
    PlatformCarpenters, EquipmentCrews, RecoveryWeeks, CategoryStewards, DistrictChampionships, CoachingApprentices,
    CourseSurveyors, FinishingTimes, WaterStations, PaceGroups, StreetClosures, VolunteerMarshals,
    DistanceMarkers, RaceVisitors, BreakInspections, ContestReports, ShoreLookouts, BoardShapers,
    CoastalGuesthouses, TideSchools, BeachAccessPaths, SeasonalMeets, LodgePlans, GuestRegisters,
    SnowPatrols, SlopeMarkers, HeatingReserves, RentalEquipment, MountainGuides, SummerTrails,
    ParkCommittees, FestivalFilms, RampBuilders, WheelWorkshops, OpenPracticeHours, StreetArtPanels,
    RouteExchanges, PeerJudges, CourseArchitects, TournamentHosts, GroundsCrews, CaddieSchools,
    ClubhouseFunctions, WaterStewardship, VisitorCottages, PracticeGreens, BowStandards, CircuitHonours,
    TargetWorkshops, RangeStewards, ScoringJudges, ClubQuivers, DistrictQualifiers, TravellingRanges,
    SelectionCommittee, NationalDelegations, SharedTrainingCentres, TravelContingents, AlternateCompetitors, NationalColours,
    IndependentAppeals, WelcomeParades,
    DesignBriefs, ReleaseLibrary, SecondOpinions, CreatorSabbaticals, TalentTrials, FirstTeamPlaces,
    PrecisionCoaches, TeamCallPractice, PlayerResidences, PracticeEquipmentPool, ClubScholarships, GraduationExhibitions,
    CreatorAuditions, JointProgrammes, AudienceDiaries, IndependentHosts, TravellingCommentators, SharedStudioHours,
    ProgrammeExchanges, QuietIntervals, OfficialTimekeepers, VerifiedFinishes, SplitTimers, OpeningRoutes,
    PracticeSeasons, PersonalBests, RelayWorkshops, AttemptReviews, DivisionDraws, SeasonTicketsOffice,
    ChallengerCamps, FixtureMarshals, PromotionReports, RelegationSupport, SpectatorTransport, ClubMeetingRooms,
    ScenarioWriters, AnnotatedVictories, HarvestDoctrine, MobileColumns, LayeredDefence, OppositionBriefings,
    ReserveCommitments, PublicStrategyTables, GalleryCharters, VisitorRegisters, SkillTables, SocialEvenings,
    FloorHosts, ServiceIntervals, FamilyAdmissions, RotatingExhibits, DesignBench, GenerationCatalogues,
    EfficientComponents, HighOutputDevices, ThermalControls, BenchOperators, EnclosureWorkshops, SpareDeviceLoans,
    OpenCalls, IndependentReleases, AdvanceGuarantees, CreatorRoyalties, ContractReaders, CreativeLeave,
    DistributionLists, BacklistEditions,
    IndieTeams, LaunchNotebooks, SharedWorktables, SmallGrantPanels, CommunityCritiques, CreativeRotations,
    LimitedEditionsWorkshop, WorkshopNeighbours, SimulatorFitters, ImmersiveFinals, MotionStudies, VenueTechnicians,
    GuidedRestBreaks, PracticeScenarios, LinkedArenas, AccessibleControls, RulesCommittees, CampaignJournals,
    TokenCarvers, MapTables, RotatingNarrators, FamilyGameNights, CarryingCases, PublicPlayDays,
    QualifyingOfficials, BracketArchives, SeedingHearings, InternationalDesks, VolunteerScorekeepers, HostFamilies,
    TurnaroundCrews, SpectatorMarkets, CoachRecruitment, GraduationReviews, IndividualProgrammes, VisitingAnalysts,
    MobileCoaching, SupportStaffCollege, CommunityPlacements, CoachExchanges, ExhibitionBookings, ConventionRecords,
    AnnouncementStages, VisitorPasses, SeasonalLodgings, ImportDemonstrations, CrowdRoutes, DisplayCases,
    ArchiveVaults, RestoredEditions, ProvenanceNotes, ConservationBenches, PublicReferenceCopies, TravellingCollections,
    RedundantArchives, MakerInterviews, CommunityBriefs, ChallengeGalleries, MaterialBudgets, JuniorBuilders,
    ReuseChallenges, LandscapeModels, ResidentJuries, NeighbourhoodTeamwork, PublicProposals, AdoptionNotes,
    CompatibilitySessions, VolunteerTranslators, OptionalRulesClubs, CreatorRecognition, RestorationCopies, OpenWorkshops,
    LadderAdministrators, SeasonRankings, PlacementGames, SeasonBreaks, RatingTransparency, PromotionMatches,
    ReturningContenders, LocalLeaderboards,
    CollectionSketches, RegionalStyles, RemnantPatterns, TravellingFittings, ScriptWorkshops, ScreenCredits,
    SetSalvage, LocationCoordinators, CuratorialSurveys, OpeningExhibitions, CustodyRecords, ProtectiveMounts,
    TeachingStudios, StudentRecitals, InstrumentRepairs, CommunityRehearsals, PlayCommissions, OpeningReviews,
    RepertoryCostumes, StageCarpenters, WritersSalons, FirstEditions, ManuscriptCopies, PublicReadingTours,
    TourPermits, ReturningAttractions, TentMenders, WagonTeams, GuestArtists, SeasonalCamps,
    RoadsidePosters, SafetyRehearsals, ProductionScores, OpeningProductions, SceneCrews, CostumeRooms,
    UnderstudyLessons, OrchestraSeating, GuestMatinees, PatronSubscriptions, SharedStudios, CollectiveExhibits,
    PigmentWorkshops, NeighbourhoodMentors, CommonSupplies, VisitingExchanges, MovableStudios, PublicCritiques,
    EnsembleRehearsals, RegionalDances, StudioFloors, PartnerCoaching, CeremonialDress, FestivalTravel,
    RestedEnsembles, OpenDanceHalls, StoryboardRooms, ScreeningCopies, BackgroundCrews, DrawingExchanges,
    TimingReviews, ColourLibraries, SharedEquipmentPools, CommunityScreenings, AlbumEditors, MilestonePlates,
    PortableCameras, StudioBackdrops, ArchiveCustodians, DistrictCorrespondents, PublicDarkrooms, TravellingAlbums,
    DistrictStandards, CoherentDistricts, FacadeManuals, ResidentialPatterns, PublicSquares, StonePalette,
    ConsultationModels, ProtectedRooflines, MemorialCommissions, UnveilingDays, BlockSelection, FoundryCasts,
    PlinthBuilders, InscriptionRegisters, PublicNominations, RelocationFrames, SeasonProgrammes, ConcertRegisters,
    SectionalTutors, InstrumentCustodians, TouringEnsembles, SubscriberSeats, ConcertPlatforms, CommunityAudiences,
    OpenMicrophones, SatireReviews, LocalObservers, TravellingComics, LateShows, ImprovClasses,
    CommunityHosts, StageNotes, FestivalCalendars, RotatingHosts, TravellingStalls, VolunteerKitchens,
    ParadeRoutes, BorrowedDecorations, VisitingChildren, GuestQuarters, TalentAuditions, CastingRecords,
    UnderstudyContracts, TouringRepresentatives, YoungPerformersFund, RehearsalRooms, WardrobeAdvances, OpenCastingCalls,
    RenovationAppeals, ProtectedSites, OriginalFittings, MasonryApprentices, EmergencyBracing, CommunityTrusteeBoards,
    PublicHeritageRoutes, EvacuationInventories, WallPermits, MuralDistricts, NeighbourhoodPainters, MineralPigments,
    CleaningCrews, CommunityVotes, PublicArtWalks, ArrivalPortraits, CampaignPlanning, ClientResults,
    ProductDisplays, RegionalAgents, ClothBanners, TruthStandards, SmallClientPool, WorkshopVisits,
    TroupeBookings, RemoteShows, PortableTheatres, CarvedFigures, SchoolProgrammes, WayfindingGuides,
    SharedTravelAccounts, ShelterPerformances, StoryCircles, CollectedVolumes, RegionalNarrators, SharedIllustrations,
    ContinuityReaders, MarketReadings, NeighbourArchives, YoungAuthorsWorkshops, AttractionLicences, VisitorSurveys,
    QueueMarshals, RideInspectors, ParkTramways, ShadePavilions, RefreshmentStalls, SeasonalHiring,
    ExportCatalogues, ForeignLicences, RightsRegistries, FestivalDelegates, TranslationBureaux, ExportPackaging,
    MaritimeDistribution, LocalPatronageReturns,
    NewsroomDesks, IssueRegisters, LocalDeliveryRuns, ReadersLetters, ProgrammeBookings, AudienceAccounts,
    CreatorStandbys, SharedRelays, ServiceCharters, NationalBulletins, IndependentEditors, PublicLeisureHours,
    RemoteRelayCrews, EmergencyInterruptions, SchoolBroadcasts, LocalTalentHours, RegionalLicences, CoverageMaps,
    SignalSurveys, TransmitterCrews, FieldAnnouncers, MarketFrequencies, LocalLanguageHours, ReserveMasts,
    InquiryDesks, VerifiedInquiries, RecordRequests, WitnessExpenses, IndependentReaders, CorrectionsDesk,
    DistrictInvestigators, DuplicateEvidence, DocumentaryBriefs, HistoricalPremieres, WitnessInterviews, ArchiveAccess,
    LocationEquipment, NarratorWorkshops, TravellingScreenings, ReconstructionSets, AgencyRegisters, VerifiedSales,
    ForeignCorrespondents, TranslationTeams, SourceReceipts, CourierRetainers, IndependentDispatches, SubscriberBulletins,
    DiscussionForums, DebateSummaries, CommunityModerators, NeighbourhoodGroups, ExpertSessions, MarketListings,
    PrivateBreaks, AppealPanels, HostAppointments, EpisodeIndex, GuestIntroductions, RegionalInterviews,
    PublicQuestions, ListeningRooms, EquipmentSharing, SponsorNotices, EditorialCharters, SubscriptionEditions,
    PublicAccountsDesk, NeighbourSubscriptions, FreelanceColumns, PaperCooperatives, ReaderAssemblies, IndependentDistribution,
    CoverageBids, EventArchives, SpecialistCommentators, FieldPositions, SubscriberClubs, SharedScreens,
    ReplaySessions, AwayCoverage, LessonCommissions, RemoteLessons, TeacherFeedback, PrintedSupplements,
    TravellingDemonstrators, ClassroomRelays, EquipmentLoans, AdultStudyHours, TownBureaux, DistrictReports,
    RotatingEditors, MarketCorrespondence, PublicMeetingNotes, RovingJournalists, PrintingShares, LocalNotices,
    InformationOffices, IssuedAdvisories, ShelterDirectories, FieldMessengers, ReliefBulletins, ConfirmedUpdates,
    BackupEquipment, AssemblyPointMaps, ChronicleFoundations, HistoricalVolumes, WitnessRegisters, ComparativeSeminars,
    RegionalCopies, PublicCollections, RestorationTables, FamilyHistories,
    OvenSchedules, RegionalLoaves, FlourReserves, OvenBricklayers, RoastSelections, CafeGatherings,
    GrowerAgreements, ReusableCups, TeachingKitchens, RecipeBooks, PantryTrials, DiningRoomTrainees,
    CollectionRounds, FreshDeliveries, CoveredChurns, CoolStoreShares, CatchPermits, SharedCatchRecords,
    RestedWaters, NetRepairParties, SpiceCharters, CargoSamples, SealedTins, MarketTranslators,
    TeaService, HouseConversations, RegionalBlends, QuietGardens, VintagePresses, CellarReleases,
    HarvestDating, MatureStockAuctions, ServiceManuals, RapidOrders, PortionGuides, PeakHourTeams,
    IngredientContracts, CounterLayouts, ServiceEquipment, NeighbourhoodOutlets, MenuTrials, CriticVisits,
    PresentationPlates, SeasonalPairings, TrainingTables, ReservationLists, GuestChefs, StaffSuppers,
    VendorPermits, BusyCorners, FoldingCounters, SharedCanopies, EveningRoutes, AffordableParcels,
    CrowdObservers, WasteCollectionCrews, MobilePermits, CompletedStops, CompactKitchens, RouteKitchens,
    MarketQueues, NeighbourhoodRelief, ColdCompartments, RotatingDrivers,
    KitchenStewards, SharedServings, HouseholdContributions, DeliveryRotas, ExtraPlaces, CommonUtensils,
    VolunteerCooks, WasteRegisters, GuesthouseCharters, VisitorLedgers, BreakfastOrders, LinenRotations,
    PortArrivals, OverflowRooms, HospitalityClasses, InnPlots, CatchMenus, HarbourPlates,
    MorningLandings, CoveredFishStalls, SeasonalAlternatives, DocksideColdRooms, KitchenBoats, CatchHistories,
    PlantMenuPlans, DiverseTables, PulseContracts, GardenExchanges, SeasonalPickling, MarketVariety,
    CommunityAllotments, PlantCookerySchools, SupplierContracts, FinishedBatches, ConfectioneryMoulds, FlavourReviewers,
    GiftPackaging, CoolingBenches, LongSupplyRoutes, SmallBatchLessons, FreezerCrews, SummerScoops,
    IceDeliveries, SeasonalCounters, InsulationWorkshops, TemperatureLogs, OffSeasonTraining, NeighbourhoodTreats,
    CellarLicences, StoredDeliveries, JarExchange, ReservePickling, CellarVentilation, DispatchSeals,
    DryingHouses, PreservationApprentices, CommunalFarmsteads, KitchenHarvests, GardenShifts, ShortSupplyPaths,
    SeedlingShares, SeasonalLessonPlots, FoodWasteAudits, OpenFarmDays, ContestNotices, WinningDishes,
    IngredientStewards, TimedKitchenRounds, PanelRotation, MarketShowcases, SpecialistWorkshops, CookhouseCrews,
    CulinaryDelegations, AdaptedRecipes, KitchenInterpreters, SeasonalSubstitutes, HostRestaurants, VisitingMarketDays,
    CulturalRecipeArchives, SharedFeastEquipment, ReliefKitchenPlans, PriorityServings, DonationRegisters, HouseboundDeliveries,
    ReservePortions, CommunityBakers, NeighbourReferrals, OpenDonationDays, CateringDesks, CompletedBanquets,
    FieldCaterers, CivicReceptions, KitchenConvoys, ServingCrews, ReusableTableware, EmergencyCancellations,
    CampCharters, LocalAccords, SharedWinterStores, DisputeMediators, LawfulWrits, VoluntaryReturns,
    WitnessTravelFund, RecordAppeals, CrewArticles, ShareRecords, HarbourDelegates, VoyageProvisions,
    RecoveryLicences, ClearedClaims, HouseholdRestitution, SalvageExaminers, CouncilBrokers, CommercialSettlements,
    MarketReconciliation, SupplierWithdrawals, MembershipOaths, GuildAccounts, ApprenticeRotas, ReturnToTrade,
    TruceSummits, SignedGuarantees, HostDelegations, PactTranslators, NeutralHearings, CouncilCouriers,
    PeaceMarketDays, SettlementFunds, TemporaryMarketCharters, StableSessions, PublicRateBoards, BuyerAdvocates,
    LicensedStalls, InventoryDeclarations, TransitionAllowances, SupplyGuarantees, MaritimeRegisters, CrewVoyages,
    BerthAllocation, SailmakersCircle, SeafarerWelfare, IslandSupplies, HullMaintenance, PortCouncils,
    ArenaCodes, ExhibitionResults, MedicalBreaks, ProtectiveFittings, ImpartialReferees, ChampionshipRecords,
    CommunityTickets, VenueRepairs,
    ExpeditionCharters, ReturningExpeditions, IndependentCarriers, ContingencyCargo, OuterMarketSurveys, VolunteerNavigators,
    ReturnAllowances, RemoteRepairBenches, PardonPetitions, ReconciledHouseholds, ReturneeLodges, HostCouncilSeats,
    AssistanceJourneys, ServiceReferences, SharedRebuilding, CorrespondenceCircles, FamilyCompacts, RecognisedHeirs,
    BranchCouncils, IndependentTrustees, SupporterVisits, HouseholdApprenticeships, CommonPropertyRegister, FamilyFeasts,
    WelcomeOffices, NeighbourIntroductions, TemporaryWorkshops, SharedLanguageLessons, StarterPlots, CommunityRepairPacts,
    OpenMarketPlaces, HistoryExchanges, ServiceRegistries, HonouredCommissions, ReleaseClauses, CompanyProvisions,
    CivilianQualifications, ContractHearings, SharedTrainingGrounds, ForeignLiaisonStaff, ClaimsRegisters, RestitutionNotices,
    TemporaryCustody, LocalMediators, ConditionReports, ClaimantTransport, DocumentReaders, RepairedReturns,
    BazaarCharters, MarketDayRegisters, VisitorDelegates, DisputeTables, SeasonalCourtyards, SupplierGuarantees,
    TemporaryStalls, ArtisanGuestPlaces, TradeReliefLists, VerifiedSupplies, MutualReserves, SettlementEnvoys,
    RepairDeliveries, PublicContributions, TransportVolunteers, ProvisionalLodging, LineageRegisters, RestoredHonours,
    PublicServiceTerms, AncestralHomes, IndependentGenealogists, PatronageHearings, EstateRestoration, CeremonialWitnesses,
    ReformProgrammes, RegisteredEnterprises, CivilianToolGrants, OpenBudgetHearings, ReintegrationLodgings, LocalPurchasing,
    CivicServicePlacements, ReserveWageFund,
    CaucusRecorders, MotionArchives, ShadowEstimates, OppositionTutors, ClueCollectors, IlluminatedVolumes,
    RiddleChambers, DisputedDates, MarginIllustrators, TorchlitSurveys, ReplicaCollections, CouncilCorrespondents,
    PublicMaskMakers, SuccessorHandbooks, AnonymousHearings, OfficeRegalia, CeremonialGuards, HouseholdPetitions,
    QuietHandover, MaskExhibitions, ArchiveLocators, HiddenFolios, RaisedShelving, TravellingCopyists,
    LibraryCourtyards, DocumentRestorers, SiteInterpreters, IndexExchanges, OathConvenors, CeremonialVows,
    QuietWorkParties, MutualRations, VowKeepers, SharedToolsheds, SeasonalPromises, SilentProcessions,
    BearingTables, LandmarkJournals, RidgeGuides, ChartCabinets, CompassGraduations, ExplorerRestHouses,
    MilestoneCutters, MapReaders, BriefWriters, SignedUnderstandings, PublicAudiences, PrivateStudyRooms,
    EnvoyStables, GuestChambers, PublicAccountsHearings, CompromiseCouncils, EssayPatrons, OpenManuscriptReadings,
    OpposingSchools, HouseholdEthics, TreatisesOnLabour, TheCommonPurse, GardenDialogues, LettersOnPeace,
    ApprenticeSponsors, GraduationPortfolios, BlindMarking, FieldExaminers, MasterworkTrials, ArchiveExercises,
    TravellingFellowships, PatientMentors, TraditionSeekers, RenewalCharters, AncestralCraftNotes, EarlyLaws,
    AntiqueMasonry, GenerationalTutors, HarvestCustoms, OldAssemblyGrounds, WitnessAppointments, PublishedVerdicts,
    SeparateTestimonies, SurvivingLandmarks, WitnessLodgings, ComparativeLedgers, VeteranStatements, PublicRestitution,
    SealFounders, OpeningRegisters, CustodianElections, VaultMasonry, SealImpressions, ArchiveGallery,
    ArchiveCarriers, CustodialTerms, OfficeCostumiers, IdentityRecords, RotatingStewardships, HandoverRehearsals,
    AnonymisedPetitions, MaskFittings, TermReviews, RetiredBearers, ScatteredRegisters, ReunionPledges,
    ForwardingHouses, NamesInStone, ReturnCompanions, BranchHistories, CommonWorkbenches, RestoredMeetingHouses,
    ThresholdGuides, FinalTestaments, PathsUntaken, DoorframeCarvers, LastProvisions, WitnessesAtTheThreshold,
    RemoteInscriptions, ClosingFeast,
    InsulatedStudyTents, WinterLogs, SledgeParties, FrostRepairs, WaterBagMakers, CrossingTolls,
    ShadeStops, LastWellScouts, OuterSurveyors, CharteredOutposts, PioneerStockyards, NewDistrictPatrols,
    CollapsibleDesks, SeasonalRegisters, CampAssemblyTeams, TravellingArbitration, WellDelegates, HonouredLeases,
    WaterCourtyards, SharedOrchardPaths, SaddleRolls, GatheredBanners, FoalingGrounds, BowDrillsOnThePlain,
    PortableSeals, ItinerantHearings, TentWardrobes, RoadsideChancery, MovingKitchen, RoyalBaggageTeams,
    BorrowedHalls, TravellingHeirs, RouteElectors, DepartureMandates, VotesByCamp, DestinationReports,
    SeasonalHostHomes, DissentingCarriers, ReunionMarkets, ReturnClause, GrazingSpeakers, SettledCrossings,
    RestPastures, BoundaryRiders, MilkWagons, CommunalPens, CalvingCalendar, WoolExchanges,
    ShopWagons, RoadReceipts, MarketDayBells, PackScales, FoldawayAwnings, HostDiscounts,
    VillageBuyers, SpareWheelExchanges, BookBearers, HostLessons, MealsForTuition, VillageNotebooks,
    SeasonalLectures, BorrowedBeds, SharedTranslations, RoadsideClassrooms, PortableVices, FinishedOrders,
    InterchangeableFittings, RoadApprentices, TimberAssessors, ForgeCarriers, CustomerWorkshops, RushCommissions,
    ShelterDelegations, ArrivalLists, SharedBedding, RouteEscorts, TransitMeals, HouseholdRepairs,
    WelcomeLessons, FamilyWagons, NetLoftCrews, ReturningShoals, ShoreTents, CuringRacks,
    SharedSkiffs, TideWatchers, CatchShares, LandingTracks, JourneyScribes, WitnessedJourneys,
    WaysideKitchens, RestDayLodges, PilgrimTokens, HighPassPilgrims, SharedOfferings, TravellingHistorians,
    HullDraughtsmen, DeliveredHulls, SlipwayFitters, RibStock, HarbourConcessions, VisitingCaptains,
    OpenQuayLabour, TollPetitions, TheatreCharts, ServicePromotions, ShoreCommands, FleetExercises,
    FloatingDesks, HarbourSessions, ModularCabins, FloatingLarders, LeagueArticles, ConsignmentLedgers,
    SharedWarehouses, PortFactors, IslandDelegations, RecordedDivisions, FederalLandingSites, FerryHearings,
    LanternTenders, PassageLogs, BeaconFuelYards, CoastWatchHouses, DockyardSpecialists, LaunchInspections,
    FittingReserves, TimberBasins, DivingLicences, PearlAssessors, RestingBeds, ShellInlay,
    RiverPilots, LandingReceipts, TowpathDuties, ShallowHulls, FleetRefits, MigrationRecords,
    AlternateCatches, CrewRetraining, SailingLists, VoyageStatements, ReturnCargoBrokers, CoastalClockmakers,
    CrewChangeHouses, SharedFreightRates, TimetabledRefits, CoastalProvisioners, DiscoveryCommissions, ReturnedCharts,
    BlueWaterStores, BoatSoundings, SurveyInstruments, ExpeditionRations, FamiliesAshore, HomecomingLectures,
    ReadinessRotas, RescueReturns, RapidLaunches, CoastalLookouts, DryClothingStores, RecoveryCots,
    TowCrews, NeighbouringStations, BerthClerks, CompletedCalls, PrioritySlips, OpenDockVotes,
    WaitingMoorings, HarbourApproaches, DocksideLodgings, NightUnloading, FishingPermits, LandingWeights,
    RotatingGrounds, MendingCircles, IceHoldStores, SkipperCouncils, SpareSpars, FishPorters,
    ObservationStations, MissionLogs, TideStaffs, SpecimenRooms, JointSurveyBoats, DriftStudies,
    StormObservers, BeachWorkshops, EngineeringFaculty, GraduateBerths, HullTrials, ModelBasins,
    LaunchTeams, EngineRooms, YardExaminers, CrewSafetyClasses, IslandServiceLists, CompletedCircuits,
    TravellingClinics, LibraryBoats, IslandStores, FerryBuilders, IslandAssessors, CommonLandingDays,
    ForestPlans, HarvestCycles, WoodlandBoundaries, OffcutExchanges, RefugeCharters, RescueFieldNotes,
    QuietHabitatZones, WildlifeWagons, SeasonalFeedBanks, ReleaseSurveys, NeighbouringPaddocks, HabitatLookouts,
    ShelterFounders, CareDiaries, FosterHouseholds, DonorVisits, CleanPens, FeedVolunteers,
    BlanketDrives, YoungCarers, ProtectionGoals, SignedBoundaries, SharedAccessPaths, LandownerAssemblies,
    CompactFarmPlots, HabitatReaders, VoluntarySetbacks, RegionalCommitments, ParkSurveyTeams, VisitorCounts,
    TrailRepairs, GuidedWalks, GateLodges, RestingGrounds, SeasonalWardens, LocalCraftStalls,
    SeedlingNurseries, MeasuredStands, YoungTreeGuards, MixedPlantings, CommunityPlanters, PlantingWagons,
    RecoveryPlots, CanopyLessons, SeasonalCouncillors, SeasonReviews, CoolCourtyards, HeatShiftRotas,
    EmergencyGrainRooms, ThawInspections, SeasonalMeasurements, RelocationHearings, WaterBudgets, SavingsStatements,
    RoofCisterns, IrrigationTurns, LeakInspectors, SharedWashHouses, ReuseTrials, PublicWellHours,
    BasinSurveyors, ClearWaterReports, UpstreamHearings, RiversideBuffers, WorkshopSettlingTanks, MonitoringBoats,
    DownstreamClinics, BridgeReadings, CityStandards, DistrictCertificates, SharedWalls, ShortSupplyStreets,
    RoofGardens, NeighbourhoodHalls, CourtyardWorkshops, InfillHousing, PowerSurveyCrews, TransitionRecords,
    MillraceRepairs, WindExposureMaps, SharedPowerHouses, ReserveDrives, LocalEnergyShares, EngineerExchanges,
    CorridorMaps, ConnectedHabitats, NarrowCrossings, WoodlandEasements, FieldShelters, BoundaryLessons,
    CompactOutposts, HabitatWatches, ReclamationAccounts, ReopenedSites, RubbleSorting, WorkshopSurveys,
    GroundRecoveryBeds, ResidentsFirst, SalvageInventories, RenewalApprentices, FieldStationGrants, RegionalStudies,
    BaselinePlots, WorkerObservations, IndependentCounts, SampleCarriers, SeasonalAbstracts, FoodSecurityHearings,
    LivestockInspectors, InspectionDiaries, ShadedEnclosures, FeedStandards, HumaneHandling, CommonVeterinaryRooms,
    QuietLoadingAreas, PublicCareReviews,
    RecognitionPetitioners, HomelandRecords, DispersedCouncils, LettersOfWelcome, RestoredRolls, ReopenedBallots,
    ReclaimedHalls, OpenDeliberation, AssemblyMarshals, LastingCharter, VolunteerStewards, FoundingSpeeches,
    TransitionKitchens, NewTradeRules, ReturnedVolunteers, CharterSchools, ReliefMandates, DistrictRestitution,
    RestoredSupplyRoads, FamilyReturnFunds, DistrictBakers, ServiceRegisters, TemporaryCouncillors, SharedLabourTeams,
    ReformPlatforms, AdoptedClauses, NeighbourhoodCanvassers, TrialBylaws, ReformCostHearings, ReformTutors,
    GradualRepairs, HouseholdCommittees, HarvestRotas, CompletedRotations, CommonPloughs, BarnAssemblies,
    SeasonalMeals, VillageThreshers, NightPastureWatches, LabourCredits, UnionRegisters, WorkerHandoverNotes,
    ElectedForemen, ToolLibrarians, SharedYardMeals, WorkshopAuditors, ShorterShifts, UnionHousingClubs,
    SenateOrganisers, ReformedTerms, StudentKitchens, LibraryHours, OpenLecterns, TermHousing,
    CampusWorkshops, VisitingDelegates, ConventionSecretaries, RatifiedArticles, DelegateLodgings, RegionalAmendments,
    MinorityOpinions, ConventionPrinters, RulesOfDebate, CompactGuarantees, RecognitionDelegates, AcknowledgedMissions,
    ProvisionalMinistries, DomesticMarketDays, PublicSubscriptionBooks, IndependentShipyards, NationalSchoolRegisters, RestoredCapitals,
    InterimMandates, HandoverMinutes, CaretakerCrews, TermNotices, OfficerShadowing, LimitedEstimates,
    ContinuityStores, DistrictCustodians, RestorationCommittees, EndorsedClaims, FormerOfficeRolls, SurvivingCharters,
    RecoveredFurnishings, HeritageQuarters, PublicEndorsements, OldRoadMasters, AuditAppointments, ResolvedCases,
    OpenPurchases, IndependentWeighers, PublicReviewPanels, OfficeRotations, RepairReceipts, BudgetExplanations,
    DevolutionCharters, CouncilPowers, WardRepairFunds, ResidentAssessors, LocalPlotOffices, DistributedFoodRooms,
    SharedRegionalServices, RegionalApprentices, MediationTables, RecordedSettlements, MixedWorkCrews, ReturningNeighbours,
    SharedRemembrance, NeutralAssessors, JointHarvestDays, SchoolExchanges,
    LivingStandardsOffice, SustainedReviews, HouseholdGuarantees, HealthyRestDays, NeighbourhoodClinics, LongTermSupplies,
    WellbeingTutors, AuditedCommitments, AccessAssessors, ClosedGaps, CommonStoreKeys, EqualJourneyFunds,
    LocalAccessClassrooms, HousingParity, OpenToolStores, DistrictComparisons, PeaceSecretaries, WitnessedAccords,
    CivilianEscorts, OpenLetters, DemobilisationLessons, SharedFrontierMarkets, RepairPledges, LanguageCircles,
    ScholarshipTrustees, DiscoveryCredits, OpenLaboratories, FieldBursaries, DiscoveryLectures, SharedInventions,
    LateStudyGrants, CommonInstruments, GardenPlans, GreenDistricts, FruitAlleys, SharedGardenTools,
    CourtyardHomes, GardenWalks, WateringCircles, GreenRoofClasses, WellbeingInterviewers, RenewedMandates,
    ListeningDays, MealDiaries, FamilyVisits, PublicRecreationRooms, ShiftSurveys, HouseholdVotes,
    EfficiencyStudies, EarnedRest, ToolSharingRota, TimeAccounts, ProtectedAfternoons, ShortDeliveryRoutes,
    CrossShiftTutors, MaintenanceMornings, StudyAccessBoards, ContinuousTerms, EarlyReadersClubs, WorkshopLessons,
    SeniorFellowships, StudyMealGrants, DistanceTutors, PublicReadingRooms, MutualAidRegisters, MutualPantryExchanges,
    SharedPantryRounds, SpareRoomNetwork, CommonRepairDays, ReciprocalChildcare, LocalSurplusLists, ContributionCircles,
    KnowledgeExchangeDesks, PublishedFindings, PublicReferenceShelves, CrossBorderLectures, TranslatedManuals, CreditAgreements,
    CitizenReviewers, OpenCropNotes, PublicStudios, FirstExhibitionGrants, ProtectedStudioHours, MaterialLibraries,
    NeighbourhoodStages, TextileResidencies, TravellingDisplays, PublicArtClasses, WelcomeCoordinators, ConfirmedPlacements,
    ArrivalKitchens, TemporaryClassrooms, ArrivalRepairs, HostFamilyCircles, IntegrationGuides, MovingAllowances,
    EcosystemReviews, RegenerationAccounts, SelectiveTimberPlans, WildFoodCalendars, SharedGreenSpace, RestingPlotAgreements,
    MaterialRecoveryTeams, HabitatApprentices, PriorityVisitors, RecoveryVisits, WarmRoomGrants, MealCompanions,
    FamilyRespite, QuietConsultations, MobilityRepairs, TrainedNeighbours, FriendshipOffices, LastingLinks,
    ExchangeHomes, FriendshipTutors, TravellingHosts, CorrespondenceRooms, VisitingArtisans, FriendshipMeals,
    DepartmentHeads, SettledBudgets, RivalBriefings, JointMaterialsOffice, DepartmentTransfers, MinistryWorkshops,
    EmergencyEstimates, MinisterialHousing, IntakeClerks, ClearedFiles, ParallelPaperLedgers, CounterRotations,
    PermitCouriers, OverflowAnnexes, AppealsWindows, PaperConservation, CorporateLandOffices, OccupiedTowers,
    ExecutiveFloors, WorkerShuttles, SharedServiceLifts, RentPanels, CompanyTenements, RetailConcessions,
    ModelTrainers, ForecastRecords, ExceptionReports, InputReviews, ForemanOverrides, ProjectedDeliveries,
    PolicyTrials, ForecastRations, EntitlementPrinters, RedeemedStubs, CollectionQueues, ReplacementBooks,
    SharedRationKitchens, EntitlementAppeals, ReservedDeliveryCarts, ExtraShiftVouchers, DensitySurveyTeams, CompletedBlocks,
    StandardSlabs, SharedStairwells, ServiceCourtyards, TransitGalleries, BlockCouncils, VentilationCrews,
    EmergencyOrders, ReviewedTerms, ReserveCrews, EmergencyKitchens, RenewalSpeakers, StandbyHousing,
    DutyRotations, TemporaryStrongpoints, PollingOfficers, VerifiedReturns, ConfidentialReplies, HouseholdEvidence,
    WorkplaceSamples, PublicCorrections, FieldVisits, SurveyClassrooms, ScheduleEditors, ShiftRecords,
    FixedMealHours, ScheduledRestIntervals, AppealDays, WorkshopBells, StaggeredJourneys, StudyAllocations,
    RankingAssessors, PromotionPanels, SecondExamination, WorkshopScores, FieldDistinctions, PublicBenchmarks,
    OpenPracticeHalls, MeritLodgings, FoundationEngineers, FinishedTiers, CounterweightTeams, FrameReserves,
    UpperKitchens, SharedLandings, HighWindowCrews, ServiceChargesBoard, ShopRegistrars, FirstSalesRecords,
    ShowroomStreets, RapidTurnover, RepairConcessions, DemandSurveys, PublicSamples, PackagingYards,
    CreditApplications, SettledAccounts, RepaymentCalendars, EmergencyRenegotiation, SharedHouseholdBooks, HousingGuarantees,
    DebtReviewDays, RepairedAssets, CaseIntakeDesigners, CompletedExceptions, ManualServiceDesks, RecordSortingRooms,
    MobileReviewTeams, PriorityFoodCases, ServiceMechanics, ProcessingAudits, PlanPublishers, FinalCompletions,
    ReservedInputs, ConstructionSequences, DeadlineRelief, FixedDeliveryWindows, OfficialRevisions, ContingencyTeams,
    QuestNotices, ReturnedParties, CampfireCompanions, WornGearFund, FirstFolios, TransmutationRecords,
    PhialMerchants, OddmentsCabinets, DragonAudiences, TerritorialPacts, ScaleBanners, TributeCaravans,
    HallFounders, MasterworkNiches, DeepGallerySurveyors, HearthstoneMasons, AncientGroveBonds, LivingTreaties,
    BranchWalkers, GenerationalGardens, TrialJudges, ChallengeMarks, SharedTrophies, MarchingSmiths,
    HighRetreats, SummitDeliveries, RopeBridges, CloudStores, MemorialCharters, EchoRegisters,
    LanternVigils, EchoingWorkshops, CollegeFounders, WondersIndex, SpellDebates, EnchantedStonemasons,
    GiantCommissions, CompletedColossi, GreatStoneSledges, HighScaffoldGuild, BuilderRations, MonumentQuays,
    GiantMeasures, PublicForecourts, SeasonalParleys, PromisesRemembered, DewCollectors, PetalCloaks,
    LeafCalendars, DanceRings, SmallGiftBoxes, ChangingTerms, ArcaneAssemblies, LicensedPowers,
    SpellAppeals, PracticeChambers, WardInspectors, CommonIncantations, CharmedWorkshops, EnvoyExemptions,
    WoodlandListeners, ConservedSeasons, HiddenFruitPaths, FallenBranchGuild, SpringwaterSongs, LivingBoundaries,
    RootShelters, GroveObservatories, ChampionRolls, DeedTablets, SquireHouses, RoadsideErrands,
    HonourFeasts, ArmourStewards, TownDefenders, ChampionCorrespondents, InfernalClerks, SettledBargains,
    DueDateBells, ClauseReaders, AshVaults, CoolingChambers, PublicWitnessRings, UnboundArtisans,
    VowReaders, HonouredRescues, WingWardens, HaloRooms, ProtectiveBells, GiftsOfBread,
    VigilMentors, GatehouseHosts, InscriptionTutors, RecordedCarvings, LintelCutters, RuneLedgers,
    ProtectiveGlyphs, RoadsideInscriptions, HarvestSigns, SharedAlphabets, PrismTreasurers, HarmonicCycles,
    CrystalCarriers, DistrictResonators, FacetingWheels, PrismaticRoofs, SharedRefractions, DeepCrystalGalleries,
    AshCovenants, FirstRebirth, EmberShelters, RekindledWorkshops, DynasticSurvivors, AshFieldCrops,
    PhoenixBanners, RenewalReserves, DreamCouncillors, FulfilledWishes, DreamJournals, DreamersRestChambers,
    ImaginedMarkets, CloudArchitects, DreamOrchards, NightCompanions, ReflectionChambers, ConsideredReflections,
    ReversedMaps, PolishedPanels, TwinEstimates, MirroredCourtrooms, OppositeShorePilots, HouseholdDoubles,
    ShadowOffices, VeilRecords, LongShadowPaths, TwilightMarkets, ShadeGalleries, ShadowDials,
    DuskWatchers, MorningPetitions, WinterProvisioners, SurvivingWinters, SnowRoads, InsulatedWalls,
    FrostGardens, WinterHearths, ColdWeatherPatrols, EmergencySledges, SunCompanies, FlareRecords,
    DaylightKilns, SharedSundials, GoldenCanopies, NoonReserves, RadiantWorkshops, CeremonialRest,
    LunarCalendars, FullMoonFestivals, MoonWatchCrews, NightWeavers, EveningDeliveries, LunarSeedBeds,
    QuietMorningRules, MoonlitHarbours, AncestralTutors, RecoveredMemories, MemorialGardens, VoicesOfMakers,
    NamesAtHarvest, OralMaps, CarvedFamilyTrees, QuietVigils, FourSchoolCharter, BalancedAssemblies,
    EarthApprentices, CurrentReaders, CinderClasses, WindObservatories, CommonElementsStore, RotatingSchoolChairs,
    GuardianKeepers, RecognisedBonds, WildlifePaths, KeeperLodges, FeedingGrounds, SignalRibbons,
    PairedWatches, BondHistories, LevitationClerks, SuccessfulFlights, SuspendedStores, SkyRamparts,
    LiftWardens, GroundQuarters, AnchorMasons, CloudGardens, TimeSchoolFellows, RecordedAdvances,
    ClockcaseJoiners, DeferredDuties, ProjectCalendars, SavedMoments, WorkshopSynchrony, TimekeeperDiaries,
    AugmentationAdvisers, UpgradeHistories, VoluntaryRefits, CareIntervals, LaunchPlanners, MissionReturns,
    GroundTransporters, ObservationVigils, CoreInstallers, TaskHistories, CapacityStewards, ManualReviewRooms,
    IdleCycles, PowerWindows, DistrictTerminals, FallbackCouriers, FirstContactStewards, SharedConclusions,
    NeighbourhoodLinks, OutlyingVoices, SharedProductionNotes, ConsentBreaks, LinkedSupplyRooms, ConsensusTutors,
    FederationDelegates, JointUndertakings, CommonServiceHalls, VisitingCommissioners, CooperativeObservatories, MemberContributions,
    FrontierWelcomeTeams, SupplyConventions, RegionalPlanningOffices, RegionalCompletions, AuthorityMaps, DistrictFoodReviews,
    SharedWorksStandards, LocalExceptions, RotatingInspectors, RemoteDepots, FoundingCrewRolls, GenerationalRegisters,
    ClosedGardenBeds, SharedCabins, RepairApprenticeships, QuietDeckHours, LongVoyageStores, FamilyMemoryRooms,
    RestorationPlots, AdaptationRecords, TrialShelterBelts, SoilCarriers, LocalPlantBanks, SettlerTestBeds,
    SeasonalMonitoring, LimitedGroundworks, GroundControllers, ServiceLinks, AntennaCrews, OrbitalTimetables,
    GroundPowerTeams, CoverStations, SharedObservationHours, TrackingRoads, HouseAmbitions, SuccessfulVentures,
    StellarHeirs, CrownObservatories, RoyalSupplyWarrants, ParadesOfReturn, DistantCourtMinisters, HouseholdSubscriptions,
    ComputationTrustees, PublishedSolutions, ResearchQueueStewards, CoolingServices, CrossFacultySessions, SpareComponents,
    RemoteApplicants, PracticalAwards, ParticipationDelegates, AdoptedCharters, ResidentSafeguards, SharedDutyBoards,
    AutomationWorkshops, AdvisoryLibraries, TransitionalJobs, OpenServiceCounters, MicrofactoryPlanners, ApprovedBatches,
    SmallPartsStores, PrecisionInspectors, MemberOrders, MaterialAllowances, AssemblyTutorials, ReplacementRuns,
    ConsortiumAgents, ReturnLedgers, LongDatedOrders, ExpeditionFamilies, OutboundProvisioners, SharedLiabilityHearings,
    CargoReadinessCrews, ForeignMeasures, CentralAdministrators, RegionalMandates, GovernorResidences, ImperialRelays,
    OutlyingAppeals, DelegatedWorkshops, SharedImperialRecords, LongServiceLeave,
    FrontierCommissions, DistanceTables, BorderSketches, ExplorerHostels, TrailRations, InstrumentCarriers,
    FrontierReports, GuideExchanges, IdentityRights, ReflectionJournals, ArchiveMentors, SelfDirectedCraft,
    ChangeOfCourse, ConsentHearings, FlexibleApprenticeships, OpenRoleHouses, ServiceNetworkClerks, FirstServiceDays,
    HostTechnicians, PaperReserves, HouseholdTerminals, RoutingEngineers, PowerRotations, PersonalHearings,
    EngineAppointments, AdoptedAdvice, ProvisioningForecasts, WorksReturns, WelfareEvaluators, DissentRegisters,
    ModelArbitration, TrialPolicies, SpanCommissioners, OpenedSpans, FoundationBarges, BracingCrews,
    DualDeliveries, RivetingTeams, LongShiftLodges, InspectionWalkways, CollectorProposals, DispatchedLight,
    CollectorFrames, AlignmentClasses, LightBanks, ArcInspectors, DispatchCommittees, SolarWorkOrders,
    CandidateWorldReports, FoundingTrials, FlightProvisions, ManifestScales, StewardRestPeriods, SettlementPrototypes,
    CrewInterviews, LandingSimulations, ArchiveFounders, MirrorCopies, BackupSchools, RestorationReaders,
    FamilyAccessHours, RecordCouriers, HistoricalComparisons, SealedCases, OpticsFounders, ConfirmedSignals,
    CrimsonReaders, SpiralCharts, LanternGatherings, CalibrationCrews, SignalMessengers, ObserverHostels,
    AnniversaryTrustees, HonouredPromises, TeachingBequests, FutureHomesFund, CapsuleMasons, UnbrokenSeals,
    YearBooks, TrusteeCorrespondence, TemplateEngineers, InstalledComponents, BracePatterns, StoneMoulds,
    InputBalances, SmallBatchCarriers, FitChecks, OpenSpecifications, FleetCharters, CompletedShifts,
    ServiceBays, WearLogs, CargoPriorities, WorkshopPriorityLists, StandbyPorters, QuietServiceHours,
    FrontierMandates, AutonomyRolls, OutpostCarriers, WaystationLumber, SettlerQuarters, SupplyContinuity,
    OuterDistrictRoads, RegionalPetitionDays, CustodyCharters, PreservedRecords, ForestMonitors, SharedResearchTerms,
    ConservationStores, VisitingCustodians, PublicStewardship, TreatyReviews, TransitionDelegates, AdoptedTransitions,
    CarePilots, IndustrialPilots, TestimonyRegisters, PublicSafeguards, OutputEvidence, IndependentAssessments,
    OpeningChapters, PersonalMilestones, CivicStorytellers, BuilderBiographies, ExpeditionChapters, PersonalEditions,
    VeteransRecollections, UnfinishedStories, ForecastPublishers, AvertedCrises, PantryChecks, ConditionalEstimates,
    EarlyWarningWalks, ReserveDebates, MerchantsPredictions, ContingencyLectures, TerritorialRegisters, ConfirmedGains,
    CampaignRoads, ReconciliationGrants, BoundaryBuilders, VeteranCouncils, FieldBaggage, RestoredHoldings,
    EnduringTitles, GenerationalWitnesses, KeeperVigils, ContinuityChambers, LongApprenticeships, PersonalMemorials,
    AncestralHoldings, FoundersQuestions,
    SpeedRecorders, RecordAttempts, TimedCargoRuns, SprintMentors, CheckpointRoads, RecordDayCrowds,
    PracticeEstimates, FastStarts, EthicalJournals, ConsideredChoices, CareArguments, DutyLectures,
    GardenMeditations, DebateCopies, ReasonableContributions, PhilosophicalGuests, PersonalLaboratory, ReviewedStudies,
    RivalFindings, WorkshopHypotheses, SeasonalSamples, MeasuringBenches, VisitingInvestigators, SharedEquipmentCases,
    AtlasBinders, VerifiedLandmarks, WalkedContours, SurveyCompanions, LocalPlaceNames, CoastalNotebooks,
    PackGuides, AtlasReprints, HouseRegistrars, VentureProceeds, IndependentReceipts, CaravanBranches,
    FamilyApprentices, OverseasPartners, ConsignmentCases, HouseholdReserves, GeneralStaffAppointments, CampaignLessons,
    SupplyMarches, FieldDoctrineBoards, RangeReviews, VeteranHistories, RepairDetails, WatchOfficers,
    PeaceMissions, QuietSettlements, MediatorLessons, SharedMarketLanes, CivilianRefuges, BorderCorrespondence,
    PeaceDividends, UnarmedPathfinders, FestivalTables, ChosenStakes, CoolingBreaks, TokenMakers,
    OpenOddsBoards, BystanderBenches, SeasonalGameHosts, RememberedRounds, DisplayFitters, AcquisitionPapers,
    MakerHistories, CuratorJourneys, CollectorExchanges, RestoredCabinets, GalleryLectures, CarefulCarriage,
    StandardsPublications, InspectionSeals, MeasuredFoundations, QualityAppealsBoard, WorkshopRevisions, DelayCompensation,
    MaterialSampling, FinalWalkthroughs, ComedyTroupes, WarmReceptions, ComedyRehearsalRooms, EventNotebooks,
    TravellingStages, ComicCostumes, MarketSketches, CompanyMeals, CityPortfolios, RecognisedLandmarks,
    StoneFacades, ConnectingSquares, ModelHouses, PlanCabinets, CraftResidencies, CommonRoofLines,
    ClimbingInstructors, CompletedAscents, RouteExaminers, WallMaintainers, ClimberRestHouses, ApproachGuides,
    RopeWorkshops, ClimbingExhibitions,
    CompetitionCalendars, CompletedDisciplines, VarietyPractice, LocalTournamentRooms, OvertimeBreaks, PracticeEquipmentLoans,
    DistrictFixtures, TeamRefreshments, ChallengeFunds, UnexpectedWins, UnderdogWorkshops, HousingDrives,
    MorningPractice, RivalAssessments, SupporterMarkets, DeficitDiaries, RivalryRegisters, ContestedHonours,
    ComparisonTours, RivalMonuments, SecondAttemptFunds, RivalryCoaching, PublicCongratulations, SharedReceptions,
    TuitionAppointments, PupilPortfolios, EarlyLessons, MentorLibraries, TravellingStudents, ClassroomRepairTests,
    GraduateCouncillors, MealScholarships, PrototypeRooms, PatentDrawings, TestAssemblies, SampleOrders,
    WorkingModels, InventorVisits, FailureNotebooks, OpenBenchNights, HistoryOffices, AuthenticatedRecords,
    WitnessVisits, EvidenceCabinets, RegionalAccounts, ReturningWitnesses, RestoredDocuments, PublicAnniversaries,
    VisionOffices, FulfilledVisions, EarlyMaterialGrants, FutureSchoolSites, MarketModels, PrototypeMills,
    VisionPatrons, AmbitiousFoundations, ResilienceCourses, RecordedRecoveries, LeanSeasonRoutes, TemporaryBedding,
    RebuildingPractice, CrisisListeners, FieldPacks, SurvivorStories, RulingRegisters, PublishedPrecedents,
    TravellingAppealsBench, WrittenAppeals, LegalTutors, CourtAttendants, TradePrecedents, RestitutionWork,
    CongressHosts, SummitPapers, InterpreterClasses, GuestResidences, CongressRoutes, PublicCompromises,
    TableProvisions, SharedProtocols, CharitableTrustees, DeliveredGifts, GivingCircles, HousingBenefactors,
    SupplyPledges, VoluntaryLedgers, TrainingGifts, RepairEndowments, PublicGardenPlans, LinkedGardens,
    OrchardWalks, NurseryApprentices, SharedToolRacks, GardenBenches, ProduceExchanges, RainGardenBeds,
    ReformCharters, CompletedPhases, LocalSupportTeams, PublicDefenceOfCosts, HouseholdAssemblies, ReformLetters,
    WorkshopConsultations, TransitionSupplies, PersonalNotebooks, PublicRecognition, FirstEmployment, OldNeighbours,
    FirstJourneys, UnexpectedPatrons, OrdinaryLessons, RememberedBeginnings,
    TopicalNotebooks, LocalPunchlines, MarketHumour, ComicSketchbooks, OriginalCaptions, FestivalPlacards,
    HarvestFollies, ComedyMessengers, ForumFounders, SettledMotions, TopicLibraries, WardRepresentatives,
    TradeDiscussions, QuietThreads, DecisionDigests, BudgetModerators, PublishingDiaries, TimelyEditions,
    ReleaseBuffers, EarlyReaders, AudienceReplies, CreatorRetreats, RegionalEditions, EditingBenches,
    ShortFilmCollectives, FestivalScreenings, LocationWalks, PropReturns, CastRotations, AudiencePanels,
    OutdoorProjections, CrewTransport, NationalFanClubs, ConventionGuests, FanCostumiers, DisplayCopies,
    ConventionLodgings, FestivalMarshals, CreatorQuestions, SharedSouvenirs, RegionalListings, VerifiedTransactions,
    DisputedOrders, PackingHouses, SellerTutorials, InventoryNotices, RemotePickupRooms, MarketRoutes,
    ReviewBoards, CheckedReports, AnonymousReaders, SiteVisits, MarketReceipts, RestorationRequests,
    PublicScorecards, HospitalityReviews, SharedArchiveCharters, VerifiedPages, RevisionNotes, SecondPageReaders,
    WorkshopArticles, RegionalHistories, ArchiveCabinets, SharedReferenceLists, LiveStudioCrews, ViewerQuestions,
    HostRestDays, StudioFitters, RemoteCorrespondents, CommunityGuests, QuestionQueues, EventSuppliers,
    InterestNetworks, DistantConnections, RemoteGroupHosts, CommunityExchanges, QuietIntroductions, TravelPools,
    DiscussionArchives, MemberProjects, CafCharters, RecordedMatches, OpenAccessHours, CafMechanics,
    TeamTables, CafTournaments, QuietPracticeRooms, ClosingRotas, OriginalArtCommissions, CollectiveVernissages,
    CommunityPortfolios, ColourStudies, SharedDisplayRooms, RestoredDisplayCopies, PrintCollectives, TravellingArtShows,
    ModerationCharters, ReasonedRulings, CommunityAppeals, VolunteerPanels, PrivateMediationDesk, HearingSchedules,
    EvidenceFiles, MerchantDisputes, VoluntaryRegisters, RenewalRecords, MemberLessons, SubscriberEquipmentPools,
    RenewalReminders, OpenMembershipMeetings, SeasonalHampers, PausedBenefits, AmbassadorAppointments, DisclosedCampaigns,
    StudioPartnerships, PublicDisclosures, AudienceVisits, LocalCampaignRooms, CreatorWorkshops, SupplyPartnerships,
    ChallengeLeagues, SharedChallenges, VillageRelays, TeamGardens, ChallengeAlbums, RelayPracticeGreens,
    SharedProps, VolunteerJudges, CatalogueCurators, DiverseSeasons, MinoritySelections, SeasonalReviews,
    IndependentListings, ViewerSelectionDiaries, PublicRecommendations, VisitingProgrammes, SharedRepositories, PublicReleases,
    ContributorGuides, IndependentChecks, MaintenanceClubs, CommunityForks, ReleaseAnnouncements, RecognitionLists,
    RemoteCourses, VerifiedGraduates, ReturningAssignments, IndependentMarkers, LocalStudyDesks, PracticalHomework,
    TutorCircles, DistanceGrants, ChannelStewards, FinishedCollaborations, ModeratorElections, ProjectPledges,
    LocalWelcomeRooms, ChannelSummaries, WorkshopChannels, ExchangeNotices,
    ColonyClassrooms, CalmDisplays, ObservationTubes, VolunteerGuides, QuietVisitorHours, KeeperDiaries,
    ColonyArtStudies, ProtectiveDisplayStands, CliffAccessCharters, ClimbingPartners, ApproachTrails, GearExchanges,
    RestingLedges, AccessStewards, RouteSketches, VisitorShelters, AquaticHabitatBoards, HealthyExhibits,
    FilterFitters, WaterTestingDays, FeedingRotations, SmallViewingGroups, SharedTanks, AquariumHosts,
    BirdwatchingRegisters, SeasonalSightings, WoodlandHides, MigratoryMaps, DawnWalks, FieldIdentificationClasses,
    SightingExchanges, LensCases, GardenPrizeCommittees, PrizePlantings, SeedSwaps, SpadeLibraries,
    NeighbouringBorders, PlotJournals, FlowerDays, RaisedBeds, ScaleRailwayClubs, FinishedLayouts,
    MiniatureBridges, StationModels, TrackMeasurements, SpareWheelCastings, ModelTimberYards, PublicLayoutDays,
    SkyClubFounders, ObservationScores, ObserversStarCharts, DarkViewingFields, PublicLenses, NightApproachPaths,
    SkyCompetitionHosts, StarDiaryLessons, ScenicTrailCharters, FinishedHikes, TrailMarkers, HikingHosts,
    LocalWalkMaps, PackedLunchClubs, VolunteerPathCrews, TrailheadMarkets, LivingHistoryTroupes, StagedTestimony,
    CostumeRecords, HistoricalProps, WitnessRehearsals, PerformanceHalls, DistrictTours, AnnotatedScripts,
    SpecialistCollections, ExhibitionExchanges, MaterialCatalogues, TravellingCases, ExhibitLoans, SpecialistCurators,
    SmallObjectRooms, ExchangeReceptions, SeasonalCampRegisters, ReturnedCampers, CampFirewood, TentRepairs,
    WoodlandWalks, CommonCampMeals, QuietCampsites, ReturnShuttles, FishingClubCharters, DerbyScores,
    WatersideGuides, AnglingTimetables, TackleExchanges, RiverbankAccess, DerbyMarshals, ShoreStalls,
    RecipeRegisters, SharedFeasts, GuestCooks, SeasonalMenus, SmallPantryClubs, KitchenFittings,
    RecipeLessons, DeliveryBaskets, LandscapeAlbums, SelectedPictures, FieldPhotographers, LensRepairs,
    SeasonalLandscapes, PublicPrints, CaptionClasses, MobileExhibitions, BoardGameLeagues, RecordedGames,
    CounterCarvers, PracticeOpenings, GameNightHosts, TravellingBoards, LeagueTables, PlayingPieceMarkets,
    ReadingCircles, DebateRecords, BorrowedVolumes, VisitingReaders, DisputedEndings, LocalEditions,
    PublicBookRooms, ReadersPicnics, ShelterRegisters, AdoptionLetters, QuietCatRooms, BeddingMakers,
    CareLessons, AdoptionVisits, ShelterSupplies, ScratchPostRepairs, CompanionInstructors, TrainedCompanions,
    PatientHandlers, WalkingPairs, HarnessFitters, AssistanceVisits, PracticeCourses, HandlerDiaries,
    ExerciseGroups, FinishedClasses, LowImpactSessions, MovementAssessments, WalkingClubs, ExerciseHalls,
    SharedRefreshments, HomeSessions, CraftWorkshopCharters, FinishedCrafts, SharedTimberStores, ToolStewardships,
    ForgeDemonstrations, LocalCraftFairs, WorkshopAccessHours, MakerNotebooks,
    YesterdayRegisters, RevivedCustoms, OlderToolPatterns, InheritedRecipes, PeriodChambers, OriginalFoundations,
    FormerTrades, OldMarketRights, WingSurveyors, ChangingFoundations, ReusedScaffolds, ShiftExtensions,
    StoneDeliveryRotas, SiteDebates, SiteRepairShops, UnfinishedTours, PostponementRegisters, SettledDeadlines,
    LateApplications, DeferredRepairTeams, ConsiderationBreaks, FinalNotices, BacklogRooms, LateNightTutors,
    StrangeProposals, UnexpectedFindings, PrototypeSalvage, UnlikelyVenues, TrialObservers, ExpenseLimits,
    SpareTestBenches, PublicExplanations, CommitteeInvitations, ApprovedMinutes, AgendaPlanners, QuietMeetingRooms,
    ReserveDelegates, PublicSeating, CommitteeMeals, DistrictAgendas, PalaceCatCensus, WhiskeredCeremonies,
    CatCourtChairs, PalaceFeedingRotas, SunnyWindows, KeeperReports, VisitingCatHosts, CeremonialCushions,
    PriorityQueueClerks, DeliveredProjects, FirstLoadReserves, QueueAnnouncements, WaitingCrews, WorkshopSlots,
    PublicWorksBoard, DistrictClaims, ChampionAppointments, CompletedDuties, ChampionRestDays, PersonalCouriers,
    OfficeDeputies, PublicDiaryPages, ChampionWorkshops, TravellingLodgings, FestivalDraws, LuckyResults,
    ChanceRegisters, FreeGamePieces, PublicDrawRooms, SecondChanceLessons, SharedCelebrations, TravellingDraws,
    ReversedEstimates, RecordedReversals, ContraryMarkets, ReversalBriefings, TemporarySpendingRooms, BackwardSchedules,
    AlternateMeasures, ReturnToRoutine, ShiftPairing, CompletedRotas, DawnWorkers, DuskWorkers,
    RestQuarters, NightMealDeliveries, SupervisorRounds, QuietStreets, NationalMenuWriters, ServedDiners,
    BulkPantryRooms, DiningHallBuilders, CommonIngredients, TableServiceLessons, DeliveryEntrances, PublicTastingNights,
    SurveyDesigners, PublishedPollReports, SurveyRestWeeks, FieldInterviewers, SampleLists, OpenQuestionRooms,
    MarketExitPolls, LivingCostQuestions, BallotSchedules, CountedBallots, ElectionReserves, PublicServiceRelays,
    CampaignRooms, PollingDayMarkets, NewVoterLessons, BallotRepairs,
    FormAClerks, GrantedPermits, RepairAttachments, TeachingAttachments, CombinedFiles, PermitDayCouriers,
    PublicStampRooms, CounterMaintenance, ComplaintOfficers, FundedRemedies, FiveDayWarnings, FatigueRelief,
    HouseholdExplanations, RepairComplaints, PublicComplaintRooms, RecordedRefusals, PostalConsultations, QuietServiceDays,
    HomeCollectionPoints, SchoolLetterboxes, PrivateReplies, SilentReadingHours, PostalRepairTeams, DistributedAppointments,
    SocialClubHosts, NewIntroductions, HostRotations, GuestInvitations, PairActivities, RestBetweenEvents,
    OpenGuestLists, FutureHosts, DistrictQueueOffices, CompletedChallenges, HousingBaselines, RoadScorekeepers,
    TimedExtensions, DistrictTrophyRooms, CombinedBuildingTeams, RunnerUpLessons, SharedOfficeCharters, DistrictAppointments,
    ArchiveDistricts, WorksDistricts, TradeDistricts, OfficeRelocationTeams, JointDistrictSessions, RegionalLodgingExchanges,
    RotationPlanners, TransferredOffices, PublicWorksTerms, GrowerTerms, TeacherTerms, HandoverClerks,
    LongTermEstimates, ReserveSpeakers, RouteInspectorates, CertifiedRoads, JunctionRepairs, StoneReserveWagons,
    RoadsideDrills, ContinuousMarkets, SurveyAnnouncements, ConnectedHomes, LittleThingsRegisters, HundredCelebrations,
    SmallHarvestTallies, WorkshopAttendanceBooks, WoodCounters, PebbleBooks, DailyThanks, LongCountLessons,
    TicketDispensers, PatientApplicants, PriorityRegisters, WaitingRoomHosts, CounterRepairs, EarlyArrivals,
    DepartureNotices, SixDayReviews, FavourNotices, AnsweredFavours, RestVolunteers, MealHelpers,
    CompanionVisits, NoticeRepairs, PersonalAssistance, HelperLessons, SpotlightRegistrars, ChronicleWinners,
    TradeDebuts, ServiceRecords, JointCoaching, PublicDraws, RotatingPairs, SpotlightLectures,
    NationalGuides, ReviewedLessons, FirstHousingLesson, FreshTimberLesson, RoadPractice, SchoolConstructionGroups,
    HelpfulHints, GraduateDemonstrations, OppositionReviews, SurvivedConfrontations, PreparedMasonry, DominanceClaims,
    ReconciliationEnvoys, GrowingDefences, ReadinessStores, OppositionLessons, OrdinaryOfficeClerks, SatisfactoryExplanations,
    SpareTuesdayTimetables, LunchtimeClockmakers, ForwardingAddressForms, InvisibleMuseumTickets, TomorrowCommittee, PerfectlyOrdinaryHolidays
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
    public const int TraitLimit = 4;
    public const int NameLimit = 28;
    public const int MottoLimit = 72;
    public const int FlagByteLimit = 1_048_576;
    public string Name { get; init; } = "Aurelia";
    public string Motto { get; init; } = "";
    public string Color { get; init; } = "#E9BA62";
    public string Accent { get; init; } = "#233040";
    public Government Government { get; init; }
    public NationTrait[] Traits { get; init; } = [];
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public bool UnrestrictedTraits { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public string? Adjective { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public string? LeaderTitle { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public string? FounderName { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public int? FounderPortrait { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public string? NationalStory { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public string? FounderPersonality { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public SuccessionMode? Succession { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public AiFocus? Focus { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public bool? Anachronistic { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public int[]? Tendencies { get; init; }
    public FlagStyle FlagStyle { get; init; }
    public ArchitectureTheme Architecture { get; init; } = ArchitectureTheme.Mediterranean;
    public MilitaryDoctrine Doctrine { get; init; } = MilitaryDoctrine.ProfessionalArmy;
    public byte[]? FlagPng { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? FlagBackground { get; init; }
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
        if (!UnrestrictedTraits && Traits.Any(t => catalog.Traits[t].ExclusiveTo is Government owner && owner != Government && Inherited?.Contains(t) != true))
            throw new InvalidDataException("A selected trait belongs to a different government.");
        for (int i=0;i<Traits.Length;i++)
        for (int j=0;j<i;j++)
            if (!catalog.Compatible(Traits[i],Traits[j]))
                throw new InvalidDataException($"{catalog.Traits[Traits[i]].Name} conflicts with {catalog.Traits[Traits[j]].Name}.");
        if (Succession is {} succession && !Enum.IsDefined(succession) || Focus is {} focus && !Enum.IsDefined(focus) ||
            FounderPersonality is not null && !SeatPersonalities.ByName.ContainsKey(FounderPersonality))
            throw new InvalidDataException("Unknown leadership or national priority setting.");
        static string? Optional(string? value, int maximum)
        {
            if (value is null) return null;
            if (value.Any(char.IsControl) || value.Trim().Length > maximum)
                throw new InvalidDataException($"Use plain text of at most {maximum} characters.");
            return value.Trim() is {Length:>0} text ? text : null;
        }
        if (FlagPng is not null && (FlagPng.Length < 8 || FlagPng.Length > FlagByteLimit ||
            !FlagPng.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })))
            throw new InvalidDataException("The embedded flag must be a PNG of at most 1 MB.");
        if (FounderPortrait is < 1 or > 256) throw new InvalidDataException("Select a founding portrait between 1 and 256.");
        return this with { NationalStory = Optional(NationalStory,180), Name = name, Motto = motto, Color = CleanColor(Color), Accent = CleanColor(Accent),
            FlagBackground = FlagPng is null || FlagBackground is null ? null : CleanColor(FlagBackground),
            Adjective = Optional(Adjective,32), LeaderTitle = Optional(LeaderTitle,40), FounderName = Optional(FounderName,40),
            Tendencies = PoliticalIdentity.Clean(Tendencies) };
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
    public int CatalogueNumber { get; internal set; }
    public string Category { get; internal set; } = "";
    public string Mechanic { get; internal set; } = "";
    public int Complexity { get; internal set; }
    public NationTrait[] SignatureTraits { get; internal set; } = [];
    internal GovernmentRule For(NationProfile profile)
    {
        if (profile.LeaderTitle == null && profile.Succession == null && profile.Focus == null) return this;
        var rule = (GovernmentRule)MemberwiseClone();
        rule.LeaderTitle = profile.LeaderTitle ?? LeaderTitle;
        rule.Focus = profile.Focus ?? Focus;
        if (profile.Succession is {} mode && mode != Succession)
        {
            rule.Succession = mode;
            rule.TermDays = mode is SuccessionMode.Appointment or SuccessionMode.Hereditary ? 0 : TermDays > 0 ? TermDays : 12;
        }
        return rule;
    }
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
    public string Category { get; internal set; } = "";
    public Government? ExclusiveTo { get; set; }
    public ConditionalBenefit? Conditional { get; internal set; }
    internal string[]? DiscountActions { get; set; }
    public string? DiscountAction => DiscountActions?[0];
    public int DiscountGold { get; internal set; }
}

public enum TraditionCondition
{
    Early, Late, ShortMeals, FullMeals, LowReserves, Surplus, LowTax, HighTax, LowTrust, HighTrust,
    Rescued, Notorious, Popular, Foresight, Graduate, Fulfilled, Delegated, Practised, Published,
    Veterans, Mobilised, Arrears, Displaced, CapitalLost,
    Textiles, Tools, Steel, Fuel, CommercialStaff, IndustrialStaff, TeachingStaff,
    SettledClaim, CompletedLaunch, Milestone
}
public sealed record ConditionalBenefit(TraditionCondition Condition,NationEffect Effect,float Amount)
{
    internal int Institution { get; init; }
    internal string Account { get; init; } = "";
    internal string Milestone { get; init; } = "";
    public bool RequiresInstitution => Condition is >= TraditionCondition.Rescued and <= TraditionCondition.Published
        or TraditionCondition.SettledClaim or TraditionCondition.CompletedLaunch or TraditionCondition.Milestone;
    public string When => Condition switch
    {
        TraditionCondition.Early => "Ages 1–5",
        TraditionCondition.Late => "Age 11 or later",
        TraditionCondition.ShortMeals => "Meal coverage below 90%",
        TraditionCondition.FullMeals => "Meal coverage at least 99%",
        TraditionCondition.LowReserves => "Fewer than 20 gold",
        TraditionCondition.Surplus => "At least 100 gold",
        TraditionCondition.LowTax => "Tax at or below 12%",
        TraditionCondition.HighTax => "Tax at or above 25%",
        TraditionCondition.LowTrust => "Public trust below 40",
        TraditionCondition.HighTrust => "Public trust at least 70",
        TraditionCondition.Rescued => "After a successful rescue",
        TraditionCondition.Notorious => "Notoriety at least 40",
        TraditionCondition.Popular => "Popularity at least 65",
        TraditionCondition.Foresight => "After a correct forecast",
        TraditionCondition.Graduate => "After a trained pupil succeeds",
        TraditionCondition.Fulfilled => "After fulfilling a prophecy",
        TraditionCondition.Delegated => "While a minister runs the government",
        TraditionCondition.Practised => "After a successful work visit",
        TraditionCondition.Published => "After publishing an ant study",
        TraditionCondition.Veterans => "At least one former soldier in the civilian census",
        TraditionCondition.Mobilised => "At least a quarter of adults in service at the last census",
        TraditionCondition.Arrears => "A pay shortfall is recorded",
        TraditionCondition.Displaced => "At least one unhoused adult at the last census",
        TraditionCondition.CapitalLost => "While the national seat is lost",
        TraditionCondition.Textiles => "At least five textiles in stock",
        TraditionCondition.Tools => "At least four tools in stock",
        TraditionCondition.Steel => "At least five steel in stock",
        TraditionCondition.Fuel => "At least ten fuel in stock",
        TraditionCondition.CommercialStaff => "Commerce represented at the last census",
        TraditionCondition.IndustrialStaff => "Industry represented at the last census",
        TraditionCondition.TeachingStaff => "Scholarship represented at the last census",
        TraditionCondition.SettledClaim => "After paying a verified insurance claim",
        TraditionCondition.CompletedLaunch => "After completing an international launch service",
        TraditionCondition.Milestone => Milestone,
        _ => throw new InvalidOperationException()
    };
    public bool Active(Nation n) => Condition switch
    {
        TraditionCondition.Early => n.Knowledge is {Age: <=5},
        TraditionCondition.Late => n.Knowledge is {Age: >=11},
        TraditionCondition.ShortMeals => n.MealCoverage < .9f,
        TraditionCondition.FullMeals => n.MealCoverage >= .99f,
        TraditionCondition.LowReserves => n.Amount(Resource.Gold) < 20,
        TraditionCondition.Surplus => n.Amount(Resource.Gold) >= 100,
        TraditionCondition.LowTax => n.Tax <= .12f,
        TraditionCondition.HighTax => n.Tax >= .25f,
        TraditionCondition.LowTrust => n.Seat.Trust < 40,
        TraditionCondition.HighTrust => n.Seat.Trust >= 70,
        TraditionCondition.Rescued => n.Seat.Number == 660 && n.Seat.Read("rescues") > 0,
        TraditionCondition.Notorious => n.Seat.Number == 661 && n.Seat.Read("infamy") >= 40,
        TraditionCondition.Popular => n.Seat.Number == 662 && n.Seat.Read("popularity",40) >= 65,
        TraditionCondition.Foresight => n.Seat.Number == 663 && n.Seat.Read("correct") > 0,
        TraditionCondition.Graduate => n.Seat.Number == 664 && n.Seat.Read("graduates") > 0,
        TraditionCondition.Fulfilled => n.Seat.Number == 665 && n.Seat.Read("fulfilled") > 0,
        TraditionCondition.Delegated => n.Seat.Number == 666 && n.Seat.Read("delegate") > 0,
        TraditionCondition.Practised => n.Seat.Number == 667 && n.Seat.Read("practice0") > 0,
        TraditionCondition.Published => n.Seat.Number == 668 && n.Seat.Read("papers") > 0,
        TraditionCondition.Veterans => n.Seat.Census.Veterans > 0,
        TraditionCondition.Mobilised => n.Seat.Census.Adults > 0 &&
            4L * n.Seat.Census.Members[(int)PoliticalInterest.Officers] >= n.Seat.Census.Adults,
        TraditionCondition.Arrears => n.MissedPay is { Count: >0 },
        TraditionCondition.Displaced => n.Seat.Census.Unhoused > 0,
        TraditionCondition.CapitalLost => n.SeatLostDay > 0,
        TraditionCondition.Textiles => n.Amount(Resource.Textiles) >= 5,
        TraditionCondition.Tools => n.Amount(Resource.Tools) >= 4,
        TraditionCondition.Steel => n.Amount(Resource.Steel) >= 5,
        TraditionCondition.Fuel => n.Amount(Resource.Fuel) >= 10,
        TraditionCondition.CommercialStaff => n.Seat.Census.Members[(int)PoliticalInterest.Commerce] > 0,
        TraditionCondition.IndustrialStaff => n.Seat.Census.Members[(int)PoliticalInterest.Industry] > 0,
        TraditionCondition.TeachingStaff => n.Seat.Census.Members[(int)PoliticalInterest.Scholarship] > 0,
        TraditionCondition.SettledClaim => n.Seat.Number==209 && n.Seat.Read("settled")>0,
        TraditionCondition.CompletedLaunch => n.Seat.Number==212 && n.Seat.Read("launches")>0,
        TraditionCondition.Milestone => n.Seat.Number==Institution && n.Seat.Read(Account)>0,
        _ => false
    };
}

public sealed record TraitSynergy(NationTrait First,NationTrait Second,string Name,NationEffect Effect,float Amount);

public sealed partial class NationCatalog
{
    public NationTrait[] SharedTraits { get; private set; } = [];
    public TraitSynergy[] Synergies { get; private set; } = [];
    private TraitSynergy[] _sharedPairs = [];
    private readonly Dictionary<(NationTrait,NationTrait),TraitSynergy> _pairings = [];
    private readonly HashSet<(NationTrait,NationTrait)> _conflicts = [];
    private static (NationTrait,NationTrait) Ordered(NationTrait a,NationTrait b) => a < b ? (a,b) : (b,a);
    public bool Compatible(NationTrait first,NationTrait second) => first != second && !_conflicts.Contains(Ordered(first,second));
    public IEnumerable<NationTrait> AvailableTraits(Government government,bool unrestricted=false) =>
        unrestricted ? Traits.Keys : Governments[government].SignatureTraits.Concat(SharedTraits);
    internal TraitSynergy? Pairing(NationTrait first,NationTrait second) => _pairings.GetValueOrDefault(Ordered(first,second));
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
        catalog?.RegisterSeats();
        if (catalog is null || catalog.Defaults.Length != WorldSettings.FoundingPresets ||
            !Enum.GetValues<Government>().All(catalog.Governments.ContainsKey) ||
            !Enum.GetValues<NationTrait>().All(catalog.Traits.ContainsKey) ||
            catalog.Governments.Any(entry => !Enum.IsDefined(entry.Key) || !Enum.IsDefined(entry.Value.Succession) ||
                !Enum.IsDefined(entry.Value.Group) || !Enum.IsDefined(entry.Value.Focus) ||
                string.IsNullOrWhiteSpace(entry.Value.LeaderTitle) || entry.Value.PairBonus.Count != (entry.Value.SignatureTraits.Length >= 2 ? 1 : 0) ||
                BadEffects(entry.Value.PairBonus) || BadEffects(entry.Value.Effects) || entry.Value.MaxTax is < 0 or > 1 || entry.Value.StartingTax < 0 ||
                entry.Value.StartingTax > entry.Value.MaxTax || entry.Value.TermDays < 0 || entry.Value.Traits.Length < 2 ||
                entry.Value.Traits.Distinct().Count() != entry.Value.Traits.Length || entry.Value.Traits.Any(trait =>
                    !catalog.Traits.TryGetValue(trait, out var rule) || rule.ExclusiveTo is Government owner && owner != entry.Key) ||
                entry.Value.Traits.Take(entry.Value.SignatureTraits.Length).Any(t => catalog.Traits[t].ExclusiveTo != entry.Key) ||
                entry.Value.Traits.Skip(entry.Value.SignatureTraits.Length).Any(t => catalog.Traits[t].ExclusiveTo.HasValue)) ||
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

    // Keep all surviving traits and player picks. Fill open places only
    // from the incoming charter and the shared pool, even in free selection.
    public NationTrait[] SuggestReplacements(Government target,IReadOnlyList<NationTrait> kept)
    {
        var rule=Governments[target];
        var selected=new List<NationTrait>(kept);
        var goal=SeatPlatform.For(rule.CatalogueNumber).Goal;
        bool Fits(NationTrait id)=>selected.All(t=>Compatible(id,t));
        while(selected.Count<NationProfile.TraitLimit)
        {
            int signatures=selected.Count(t=>Traits[t].ExclusiveTo==target);
            if(signatures>=2 && selected.Count==2 && RecommendTraditions(target,selected.ToArray()) is {} pair)
            {
                selected.Add(pair.First);
                selected.Add(pair.Second);
                break;
            }
            NationTrait? next=null;
            int best=int.MinValue;
            foreach(var id in AvailableTraits(target))
            {
                if(!Fits(id))continue;
                var trait=Traits[id];
                int score=trait.ExclusiveTo==target && signatures<2?24:0;
                if(trait.Effects.Keys.Any(effect=>SeatPlatform.Target(effect)==goal))score+=3;
                foreach(var other in selected)
                    if(Pairing(id,other) is {} link)
                        score+=SeatPlatform.Challenge(link)==goal?8:4;
                if(score<=best)continue;
                best=score;
                next=id;
            }
            if(next==null)break;
            selected.Add(next.Value);
        }
        return selected.Skip(kept.Count).ToArray();
    }

    // Consider a rotating shortlist for generated towns. A player can ask
    // for an exhaustive match without changing either founding choice.
    public TraitSynergy? RecommendTraditions(Government government,NationTrait[] chosen)
        => ChooseTraditions(government,chosen,0,_sharedPairs.Length);

    private TraitSynergy? ChooseTraditions(Government government,NationTrait[] chosen,int offset,int limit)
    {
        if(chosen.Length!=2 || !Compatible(chosen[0],chosen[1]))return null;
        var rule=Governments[government];
        var goal=SeatPlatform.For(rule.CatalogueNumber).Goal;
        var policy=new NationPolicy(this,new NationProfile{Government=government,Traits=chosen});
        TraitSynergy? best=null;
        int score=int.MinValue;
        for(int j=0;j<_sharedPairs.Length && limit>0;j++)
        {
            var pair=_sharedPairs[(offset+j)%_sharedPairs.Length];
            if(!Compatible(chosen[0],pair.First) || !Compatible(chosen[0],pair.Second) ||
               !Compatible(chosen[1],pair.First) || !Compatible(chosen[1],pair.Second))continue;
            limit--;
            var effect=pair.Effect;
            float current=policy.Adjustment(effect);
            int points=SeatPlatform.Challenge(pair)==goal?8:SeatPlatform.Target(effect)==goal?4:0;
            if(current*pair.Amount<0)points+=3;
            if(current==0)points++;
            float total=current+pair.Amount+Traits[pair.First].Effects.GetValueOrDefault(effect)+
                Traits[pair.Second].Effects.GetValueOrDefault(effect);
            if(effect!=NationEffect.Happiness && (total>1 || total<-.7f))points-=12;
            if(points<=score)continue;
            best=pair;
            score=points;
        }
        return best;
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
        var traditionRandom = new Random(seed ^ 0x5ea7);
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
            int first = random.Next(Math.Max(1,Governments[government].SignatureTraits.Length));
            int second = random.Next(traits.Length - 1);
            if (second >= first) second++;
            // Keep the government's two recommended choices and add a
            // compatible shared pairing without advancing the roster RNG.
            NationTrait[] selected = [traits[first], traits[second]];
            int offset = traditionRandom.Next(_sharedPairs.Length);
            if(ChooseTraditions(government,selected,offset,8) is {} pair)
                selected=[..selected,pair.First,pair.Second];
            profiles[i] = new NationProfile
            {
                Name = names[index], Color = colors[index], Accent = index % 2 == 0 ? "#243042" : "#3B2946",
                FlagStyle = (FlagStyle)(index % Enum.GetValues<FlagStyle>().Length),
                Architecture = styles[i % styles.Length],
                Doctrine = (MilitaryDoctrine)((i + index) % Enum.GetValues<MilitaryDoctrine>().Length),
                Government = government, Traits = selected
            };
        }
        return profiles;
    }
}

public sealed partial class NationPolicy
{
    private readonly ConditionalBenefit[]? _conditional;
    private readonly Dictionary<string,int>? _discounts;
    public int ActionGold(string id,int gold)
    {
        if (gold <= 1 || _discounts == null) return gold;
        // Explicit variant IDs take precedence over numbered targets. For
        // example edict1 and edict2 belong to different signatures.
        if (_discounts.TryGetValue(id,out int exact)) return Math.Max(1,gold-exact);
        int end = id.Length;
        while (end > 0 && char.IsAsciiDigit(id[end-1])) end--;
        if (end==0 || end==id.Length) return gold;
        var prefix=id.AsSpan(0,end);
        if (id[end-1]!='-' && !prefix.SequenceEqual("wed") && !prefix.SequenceEqual("concession") &&
            !prefix.SequenceEqual("negotiation") && !prefix.SequenceEqual("hive") && !prefix.SequenceEqual("partner") &&
            !prefix.SequenceEqual("space")) return gold;
        return Math.Max(1,gold-_discounts.GetValueOrDefault(id[..end]));
    }
    private Nation? _traditionOwner;
    // Read current conditions rather than caching a dawn value that could
    // change mid-day or diverge after restoring an afternoon save.
    internal void ReviewTraditions(Nation n, int day) => _traditionOwner = n;
    private readonly float[] _effects = new float[Enum.GetValues<NationEffect>().Length];
    public GovernmentRule Government { get; }
    public bool SignaturePair { get; }
    public TraitSynergy[] ActiveSynergies { get; }

    public NationPolicy(NationCatalog catalog, NationProfile profile)
    {
        Government = catalog.Governments[profile.Government].For(profile);
        Add(Government.Effects);
        int signatures = 0;
        List<ConditionalBenefit>? conditional = null;
        foreach (var trait in profile.Traits)
        {
            var rule = catalog.Traits[trait];
            Add(rule.Effects);
            if (rule.Conditional is {} bonus) (conditional ??= []).Add(bonus);
            if (rule.ExclusiveTo == profile.Government && rule.DiscountActions is {} actions)
                foreach (string action in actions) (_discounts ??= [])[action] = rule.DiscountGold;
            if (rule.ExclusiveTo == profile.Government) signatures++;
        }
        _conditional = conditional?.ToArray();
        SignaturePair = signatures >= 2;
        if (SignaturePair) Add(Government.PairBonus);
        List<TraitSynergy>? active = null;
        for (int i=0;i<profile.Traits.Length;i++)
        for (int j=0;j<i;j++)
            if (catalog.Pairing(profile.Traits[i],profile.Traits[j]) is {} pair)
            {
                (active ??= []).Add(pair);
                _effects[(int)pair.Effect] += pair.Amount;
            }
        ActiveSynergies = active?.ToArray() ?? [];
    }

    public float Adjustment(NationEffect effect)
    {
        float value = _effects[(int)effect] + (_legislation?[(int)effect] ?? 0f);
        if (_conditional != null && _traditionOwner is {} owner)
            foreach (var bonus in _conditional)
                if (effect == bonus.Effect && bonus.Active(owner)) value += bonus.Amount;
        return value;
    }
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
