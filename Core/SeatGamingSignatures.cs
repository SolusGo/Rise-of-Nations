namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterGamingSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.EsportsAcademy].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.StreamingGuild].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.SpeedrunningCommunity].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.CompetitiveGamingLeague].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.StrategyGamingClub].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.ArcadeNation].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.GamingHardwareCompany].PairBonus.Add(NationEffect.Repairs, 0.12f);
        Governments[Government.GamePublisher].PairBonus.Add(NationEffect.Trade, 0.11f);
        ReadSignatureGroup(additions,GamingSignatures);
    }

    private const string GamingSignatures = """
GameStudio|DesignBriefs|Design Briefs|Research15 Materials11 Trade-14|Detailed sketches give each designer a plan for the next playable title.|puzzle,campaign|1|Preparing a game design
GameStudio|ReleaseLibrary|Release Library|Storage16 Influence11 Industry-14 Milestone:Trade16|Released works give the studio a catalogue to show prospective buyers.|releases|After a tested game is released
GameStudio|SecondOpinions|Second Opinions|Research16 Training12 Growth-14 TeachingStaff:Recovery15|Independent reviewers teach workers how to spot faults early.
GameStudio|CreatorSabbaticals|Creator Sabbaticals|Recovery17 Happiness5 Trade-15 LowTrust:Influence15|The studio gives exhausted makers time away from public demonstrations.
EsportsAcademy|TalentTrials|Talent Trials|Scouting16 Training12 Growth-15|Academy observers compare promising adults in practical demonstrations.|scout|1|Holding an academy trial
EsportsAcademy|FirstTeamPlaces|First Team Places|Influence16 Recovery12 Industry-15 Milestone:Happiness5|The first promotion gives prospective players a local example to follow.|promotions|After a trainee joins the professional team
EsportsAcademy|PrecisionCoaches|Precision Coaches|Training17 Archery10 Materials-14 TeachingStaff:Research15|Instructors compare accuracy under different time limits.
EsportsAcademy|TeamCallPractice|Team Call Practice|March16 Infantry12 Trade-15 Veterans:Training15|Cadets rehearse rapid changes of direction on a teammate's call.
EsportsAcademy|PlayerResidences|Player Residences|Housebuilding16 Recovery12 Trade-14 Displaced:Growth15|Shared accommodation lets trainees continue after a household move.
EsportsAcademy|PracticeEquipmentPool|Practice Equipment Pool|Storage17 Materials11 Research-15 Tools:Repairs15|Teams circulate and maintain practice equipment between sessions.
EsportsAcademy|ClubScholarships|Club Scholarships|Growth16 Happiness4 TaxDiscontent14 LowReserves:Training15|Small grants keep places open to applicants with little money.
EsportsAcademy|GraduationExhibitions|Graduation Exhibitions|Trade16 Influence13 Industry-15 CommercialStaff:Happiness5|Senior players host visiting merchants at an open exhibition.
StreamingGuild|CreatorAuditions|Creator Auditions|Influence17 Research10 Trade-14|Guild judges seek presenters with different interests and audiences.|guild|1|Recruiting two creators
StreamingGuild|JointProgrammes|Joint Programmes|Happiness5 Influence12 Materials-15 Milestone:Trade16|A successful collaboration helps sponsors reach listeners outside their usual audience.|joint|After a collaborative programme
StreamingGuild|AudienceDiaries|Audience Diaries|Research16 Storage11 Influence-14 TeachingStaff:Training15|Trainees compare audience reports to identify repeated material.
StreamingGuild|IndependentHosts|Independent Hosts|Growth14 Trade13 Research-15 LowTrust:Happiness5|Individual hosts receive space to answer concerns from local households.
StreamingGuild|TravellingCommentators|Travelling Commentators|March16 Scouting12 Industry-14 Veterans:Influence15|Presenters visit local contests and invite experienced competitors to speak.
StreamingGuild|SharedStudioHours|Shared Studio Hours|CivicBuilding16 Recovery11 Trade-15 Fuel:Industry14|Presenters take turns using a common hall and its equipment.
StreamingGuild|ProgrammeExchanges|Programme Exchanges|Trade16 Research11 Storage-14 CommercialStaff:Hauling15|Merchants arrange for guest performers to tour nearby markets.
StreamingGuild|QuietIntervals|Quiet Intervals|Recovery17 Happiness4 Influence-14 FullMeals:Growth15|The guild schedules breaks between performances to give families time together.
SpeedrunningCommunity|OfficialTimekeepers|Official Timekeepers|Research16 Training10 Trade-15|Independent timekeepers record the starting conditions of each attempt.|clock,relay|1|Opening a timed challenge
SpeedrunningCommunity|VerifiedFinishes|Verified Finishes|Influence16 Industry12 Storage-15 Milestone:Research15|A verified finish gives later challengers a route to study.|finishes|After a verified finish
SpeedrunningCommunity|SplitTimers|Split Timers|Hauling16 March11 Recovery-15 Tools:Industry15|Crews compare the timing of each stage from collection to delivery.
SpeedrunningCommunity|OpeningRoutes|Opening Routes|Scouting16 Timber12 Trade-15 Early:Construction15|Runners map the shortest approaches to an early timber supply.
SpeedrunningCommunity|PracticeSeasons|Practice Seasons|Training16 Recovery12 Influence-15 ShortMeals:Food16|Competitors rehearse food collection before attempting a mixed campaign.
SpeedrunningCommunity|PersonalBests|Personal Bests|Happiness5 Research12 Industry-14 HighTrust:Influence15|Competitors publish individual improvements alongside official records.
SpeedrunningCommunity|RelayWorkshops|Relay Workshops|Industry16 Hauling12 Growth-15 IndustrialStaff:Materials14|Workers practise passing materials between consecutive production teams.
SpeedrunningCommunity|AttemptReviews|Attempt Reviews|Repairs17 Research11 Trade-15 LowReserves:Storage15|Teams examine failed attempts to identify equipment and supplies worth retaining.
CompetitiveGamingLeague|DivisionDraws|Division Draws|Research15 Influence12 Trade-13|The commission compares applicants before seeding the opening divisions.|draw|1|Seeding two divisions
CompetitiveGamingLeague|SeasonTicketsOffice|Season Tickets Office|Trade16 Storage11 Industry-14 Milestone:Happiness5|A complete season gives residents a reason to reserve places for the next one.|seasons|After a league season is completed
CompetitiveGamingLeague|ChallengerCamps|Challenger Camps|Training17 Recovery10 Influence-14 TeachingStaff:Research15|Lower division players receive extra instruction before the playoff.
CompetitiveGamingLeague|FixtureMarshals|Fixture Marshals|Scouting17 March11 Trade-14 Veterans:Training15|Experienced officials guide visiting teams between competitive venues.
CompetitiveGamingLeague|PromotionReports|Promotion Reports|Influence15 Research13 Materials-14 LowTrust:TaxDiscontent-15|Public reports explain the result of each contested promotion.
CompetitiveGamingLeague|RelegationSupport|Relegation Support|Recovery16 Growth12 Trade-14 Displaced:Happiness5|Members help demoted players and their families find new opportunities.
CompetitiveGamingLeague|SpectatorTransport|Spectator Transport|Roadworks16 Hauling11 Storage-14 CommercialStaff:Trade15|Carriers reserve additional capacity for large fixtures.
CompetitiveGamingLeague|ClubMeetingRooms|Club Meeting Rooms|CivicBuilding16 Happiness5 Research-14 FullMeals:Influence15|Teams invite supporters to meet players between seasons.
StrategyGamingClub|ScenarioWriters|Scenario Writers|Research17 Scouting10 Industry-14|Designers prepare opposing plans for members to analyse.|study|1|Setting up a challenge
StrategyGamingClub|AnnotatedVictories|Annotated Victories|Training16 Influence12 Materials-14 Milestone:Research16|A successful strategic study enters the club's teaching archive.|studies|After a strategy study is solved
StrategyGamingClub|HarvestDoctrine|Harvest Doctrine|Harvest17 Storage11 March-14 ShortMeals:Food15|Players learn to maintain supplies through a long contest.
StrategyGamingClub|MobileColumns|Mobile Columns|March17 Hauling10 Fortification-14 Veterans:Scouting16|Fast-moving formations practise disrupting exposed supply routes.
StrategyGamingClub|LayeredDefence|Layered Defence|Fortification16 Repairs12 Harvest-14 Steel:TowerDamage15|Defensive plans combine durable construction with rapid maintenance.
StrategyGamingClub|OppositionBriefings|Opposition Briefings|Scouting16 Research11 Influence-14 TeachingStaff:Training16|Members rotate through the opposing role before presenting a solution.
StrategyGamingClub|ReserveCommitments|Reserve Commitments|Storage16 Infantry12 Industry-15 Mobilised:Recovery15|The club recommends holding a fresh reserve behind active companies.
StrategyGamingClub|PublicStrategyTables|Public Strategy Tables|Happiness5 Influence12 Construction-15 LowTrust:Research15|Residents can question a plan by taking a seat in the next exercise.
ArcadeNation|GalleryCharters|Gallery Charters|CivicBuilding16 Trade12 Growth-14|A licensed hall brings new attractions to an existing public venue.|venue|1|Opening a games gallery
ArcadeNation|VisitorRegisters|Visitor Registers|Research15 Influence12 Trade-15 Milestone:Happiness5|Attendance records help the gallery adapt its programmes to residents.|sessions|After an arcade session
ArcadeNation|SkillTables|Skill Tables|Training16 Industry12 Storage-15 Tools:Repairs15|Craftspeople build and maintain tables for timed challenges.
ArcadeNation|SocialEvenings|Social Evenings|Happiness6 Growth10 Industry-15 Displaced:Recovery15|Neighbourhood games bring new arrivals into local social circles.
ArcadeNation|FloorHosts|Floor Hosts|Influence16 Trade12 Research-15 CommercialStaff:Hauling15|Hosts guide visitors between attractions and neighbouring stalls.
ArcadeNation|ServiceIntervals|Service Intervals|Repairs17 Recovery11 Trade-15 Steel:Materials15|Mechanics restore worn mechanisms while the floor is closed.
ArcadeNation|FamilyAdmissions|Family Admissions|Growth16 Happiness4 Storage-15 LowReserves:Trade15|Reduced household admissions keep a quiet gallery in use.
ArcadeNation|RotatingExhibits|Rotating Exhibits|Storage16 Scouting12 Industry-14 TeachingStaff:Research15|Curators seek unfamiliar games to rotate through the available space.
GamingHardwareCompany|DesignBench|Design Bench|Research16 Industry12 Timber-14|Engineers compare power requirements before committing to a new design.|chip,performance|1|Designing a hardware unit
GamingHardwareCompany|GenerationCatalogues|Generation Catalogues|Storage16 Research12 Trade-15 Milestone:Influence16|A shipped model gives visiting makers a reference for the next generation.|generations|After a hardware generation ships
GamingHardwareCompany|EfficientComponents|Efficient Components|Materials16 Repairs12 Industry-14 Tools:Hauling15|Compact assemblies conserve stock and simplify transport.
GamingHardwareCompany|HighOutputDevices|High Output Devices|Industry17 Trade10 Recovery-15 Fuel:Research15|Specialists run demanding equipment to explore performance limits.
GamingHardwareCompany|ThermalControls|Thermal Controls|Recovery16 Research12 Construction-15 Steel:Repairs15|Engineers study how reinforced housings shed heat during extended use.
GamingHardwareCompany|BenchOperators|Bench Operators|Training16 Industry12 Research-15 IndustrialStaff:Materials14|Experienced operators teach recruits to prepare each new batch.
GamingHardwareCompany|EnclosureWorkshops|Enclosure Workshops|Timber16 Materials11 Trade-15 Tools:Industry16|Small workshops supply fitted cases for working devices.
GamingHardwareCompany|SpareDeviceLoans|Spare Device Loans|Happiness5 Storage12 Trade-15 LowReserves:Recovery15|Households borrow replacement devices while awaiting repairs.
GamePublisher|OpenCalls|Open Calls|Influence16 Research12 Storage-14|The publisher advertises opportunities to creators without an established audience.|call|1|Advertising an open call
GamePublisher|IndependentReleases|Independent Releases|Trade16 Happiness4 Industry-14 Milestone:Influence16|A finished independent title draws attention to the next local creator.|releases|After an independent title is published
GamePublisher|AdvanceGuarantees|Advance Guarantees|Growth16 Storage10 Trade-15 Arrears:Recovery15|Contracted makers retain their advances if a project stalls.
GamePublisher|CreatorRoyalties|Creator Royalties|Happiness5 Trade12 TaxDiscontent14 CommercialStaff:Growth15|Authors share in the value of the work they deliver to market.
GamePublisher|ContractReaders|Contract Readers|Research16 TaxDiscontent-12 Industry-14 LowTrust:Influence15|Independent readers explain the obligations of both parties before signing.
GamePublisher|CreativeLeave|Creative Leave|Recovery17 Happiness4 Trade-15 TeachingStaff:Research15|Makers can take time away from a demanding commission to consult a mentor.
GamePublisher|DistributionLists|Distribution Lists|Hauling16 Trade12 Materials-15 Textiles:Storage15|Publishers organise deliveries and protect finished work before dispatch.
GamePublisher|BacklistEditions|Backlist Editions|Storage17 Influence10 Industry-14 Late:Trade16|A preserved catalogue gives new audiences access to earlier releases.
""";
}
