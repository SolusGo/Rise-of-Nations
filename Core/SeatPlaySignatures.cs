namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterPlaySignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.IndieGameCollective].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.VirtualRealityFederation].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.TabletopGamingSociety].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.TournamentOrganiser].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.ProfessionalCoachingNetwork].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.GamingConvention].PairBonus.Add(NationEffect.Trade, 0.11f);
        Governments[Government.GamePreservationSociety].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.SandboxBuildersUnion].PairBonus.Add(NationEffect.Construction, 0.12f);
        Governments[Government.ModdingCommunity].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.RankedLadderRepublic].PairBonus.Add(NationEffect.Influence, 0.11f);
        ReadSignatureGroup(additions,PlaySignatures);
    }

    private const string PlaySignatures = """
IndieGameCollective|IndieTeams|Indie Teams|Research16 Happiness4 Trade-14|A small circle pools evening hours and divides work among its members.|team|1|Forming an indie team
IndieGameCollective|LaunchNotebooks|Launch Notebooks|Storage15 Influence13 Trade-14 Milestone:Research16|The first release gives later creators a record of the team's decisions.|launches|After an independent launch
IndieGameCollective|SharedWorktables|Shared Worktables|Industry16 Growth11 Storage-15 Tools:Repairs15|Members share benches and keep one another's equipment working.
IndieGameCollective|SmallGrantPanels|Small Grant Panels|TaxDiscontent-12 Research12 Industry-15 LowReserves:Materials16|A transparent grant process favours projects with modest material needs.
IndieGameCollective|CommunityCritiques|Community Critiques|Happiness5 Training11 Influence-13 LowTrust:Research15|Local testers give makers a private hearing before public demonstrations.
IndieGameCollective|CreativeRotations|Creative Rotations|Recovery16 Training12 Trade-15 TeachingStaff:Growth15|Experienced makers offer short lessons while colleagues rest.
IndieGameCollective|LimitedEditionsWorkshop|Limited Editions Workshop|Trade16 Materials11 Industry-15 Textiles:Influence15|Cloth-bound sets turn small releases into distinctive gifts.
IndieGameCollective|WorkshopNeighbours|Workshop Neighbours|Repairs16 CivicBuilding12 Trade-14 Displaced:Happiness5|Local volunteers open a shared space for creators without permanent workshops.
VirtualRealityFederation|SimulatorFitters|Simulator Fitters|Repairs16 Research13 Materials-15|Technicians fit practice rigs with equipment appropriate to the current age.|rig|2|Installing a simulator
VirtualRealityFederation|ImmersiveFinals|Immersive Finals|Influence18 Training11 Trade-14 Milestone:Happiness6|An immersive final lets spectators see why a competitor qualified.|finals|After a final is completed
VirtualRealityFederation|MotionStudies|Motion Studies|Research16 March12 Storage-15 TeachingStaff:Training14|Instructors compare simulated movement with the field exercises it represents.
VirtualRealityFederation|VenueTechnicians|Venue Technicians|Industry16 CivicBuilding11 Trade-15 Tools:Repairs16|Technicians keep equipment available between competitions.
VirtualRealityFederation|GuidedRestBreaks|Guided Rest Breaks|Recovery17 Happiness5 Training-16 FullMeals:Growth15|The federation reserves time between demanding sessions for rest and meals.
VirtualRealityFederation|PracticeScenarios|Practice Scenarios|Scouting16 Training12 Materials-14 Veterans:Infantry14|Experienced residents demonstrate terrain awareness in simulated contests.
VirtualRealityFederation|LinkedArenas|Linked Arenas|CivicBuilding15 Influence13 Industry-15 Fuel:Trade15|Powered venues share a competition programme with neighbouring halls.
VirtualRealityFederation|AccessibleControls|Accessible Controls|Growth16 Recovery10 Materials-14 Displaced:Happiness5|Loaned controls let residents use a different training venue after moving.
TabletopGamingSociety|RulesCommittees|Rules Committees|Research16 TaxDiscontent-12 Influence-14|Members write down their agreements before the campaign starts.|rules|1|Writing a ruleset
TabletopGamingSociety|CampaignJournals|Campaign Journals|Storage16 Influence12 Trade-14 Milestone:Research16|A completed campaign gives designers a record of decisions and consequences.|campaigns|After a campaign is completed
TabletopGamingSociety|TokenCarvers|Token Carvers|Timber16 Industry12 Trade-15 Tools:Materials15|Craftspeople shape matching pieces for several groups at once.
TabletopGamingSociety|MapTables|Map Tables|Scouting16 Research11 Storage-14 TeachingStaff:Training15|Tutors sketch imaginary landscapes to explain movement and supply.
TabletopGamingSociety|RotatingNarrators|Rotating Narrators|Influence15 Training12 Research-14 HighTrust:Happiness5|Members take turns guiding a session and resolving disputes.
TabletopGamingSociety|FamilyGameNights|Family Game Nights|Growth16 Happiness5 Industry-15 Displaced:Recovery15|Open tables bring recently arrived households into a regular gathering.
TabletopGamingSociety|CarryingCases|Carrying Cases|Hauling15 Storage13 Trade-15 Textiles:Repairs14|Padded cases preserve small pieces between meetings in different halls.
TabletopGamingSociety|PublicPlayDays|Public Play Days|Trade16 CivicBuilding11 Food-15 CommercialStaff:Growth14|Merchants lend public space for introductory games.
TournamentOrganiser|QualifyingOfficials|Qualifying Officials|Research16 Training10 Industry-14|Independent officials prepare entry lists before a competitive draw.|entries|1|Opening qualification
TournamentOrganiser|BracketArchives|Bracket Archives|Storage17 Influence11 Materials-15 Milestone:Trade16|Finished tournament records give future hosts a reputation with sponsors.|brackets|After a bracket is completed
TournamentOrganiser|SeedingHearings|Seeding Hearings|Happiness5 TaxDiscontent-12 Trade-14 LowTrust:Influence16|Applicants can question how the opening matchups were selected.
TournamentOrganiser|InternationalDesks|International Desks|Influence17 Sailing11 Growth-15 CommercialStaff:Trade15|Organisers coordinate arrivals and arrangements for foreign entrants.
TournamentOrganiser|VolunteerScorekeepers|Volunteer Scorekeepers|Training15 Research12 Trade-14 TeachingStaff:Materials14|Tutors demonstrate consistent scoring and reuse previous tally sheets.
TournamentOrganiser|HostFamilies|Host Families|Housebuilding15 Recovery12 Food-14 Displaced:Happiness5|Visiting competitors stay with households near the competition floor.
TournamentOrganiser|TurnaroundCrews|Turnaround Crews|Hauling16 Repairs12 Storage-15 Tools:CivicBuilding15|Crews change equipment between rounds without closing the hall.
TournamentOrganiser|SpectatorMarkets|Spectator Markets|Trade17 Happiness4 Timber-14 Surplus:Influence14|Well-funded organisers invite merchants to set up near the tournament.
ProfessionalCoachingNetwork|CoachRecruitment|Coach Recruitment|Training16 Research12 Materials-14|Specialists demonstrate a coaching session before joining the network.|coach|1|Recruiting a coach
ProfessionalCoachingNetwork|GraduationReviews|Graduation Reviews|Influence15 Happiness5 Training-14 Milestone:Research15|A graduate's progress gives coaches evidence for refining their methods.|graduates|After a coached player graduates
ProfessionalCoachingNetwork|IndividualProgrammes|Individual Programmes|Recovery16 Training11 Industry-15 Veterans:March15|Mentors adapt existing practice routines to each competitor's experience.
ProfessionalCoachingNetwork|VisitingAnalysts|Visiting Analysts|Research16 Scouting12 Trade-14 TeachingStaff:Influence15|Specialists review a local group's performance and explain their findings.
ProfessionalCoachingNetwork|MobileCoaching|Mobile Coaching|March16 Training11 Storage-14 Displaced:Growth15|Travelling instructors continue lessons when a household moves.
ProfessionalCoachingNetwork|SupportStaffCollege|Support Staff College|CivicBuilding17 Recovery10 Industry-14 Tools:Repairs15|Assistants train to keep practice spaces safe and operational.
ProfessionalCoachingNetwork|CommunityPlacements|Community Placements|Growth15 Happiness4 Trade-14 LowReserves:Training15|Network members reserve instruction time for residents without sponsors.
ProfessionalCoachingNetwork|CoachExchanges|Coach Exchanges|Influence16 Trade11 Materials-14 CommercialStaff:Research15|Merchants host guest specialists in exchange for practical demonstrations.
GamingConvention|ExhibitionBookings|Exhibition Bookings|Trade16 CivicBuilding12 Storage-15|Organisers reserve a venue for new demonstrations and guest speakers.|hall|1|Booking a venue
GamingConvention|ConventionRecords|Convention Records|Research15 Influence12 Trade-16 Milestone:Happiness5|A completed seasonal exhibition brings residents back for the next programme.|conventions|After a convention is held
GamingConvention|AnnouncementStages|Announcement Stages|Influence16 Construction10 Materials-15 Tools:Industry15|Craftspeople build reusable stages for public announcements.
GamingConvention|VisitorPasses|Visitor Passes|Growth14 Trade13 TaxDiscontent15 HighTrust:Influence16|Conveners help guests travel between public venues under a common pass.
GamingConvention|SeasonalLodgings|Seasonal Lodgings|Housebuilding17 Recovery10 Trade-15 Displaced:Happiness5|Temporarily vacant accommodation is available to displaced families.
GamingConvention|ImportDemonstrations|Import Demonstrations|Research16 Sailing10 Storage-14 CommercialStaff:Trade15|Overseas exhibitors bring unfamiliar designs to the convention floor.
GamingConvention|CrowdRoutes|Crowd Routes|Roadworks17 March10 Materials-14 Veterans:Recovery15|Experienced marshals mark routes between halls and rest areas.
GamingConvention|DisplayCases|Display Cases|Storage17 Materials10 Trade-15 Textiles:Hauling15|Reusable lined cases protect exhibits on their journey home.
GamePreservationSociety|ArchiveVaults|Archive Vaults|Storage18 Research11 Materials-15|Curators prepare protected shelves before accepting historical games.|vault|1|Establishing an archive
GamePreservationSociety|RestoredEditions|Restored Editions|Influence16 Repairs12 Trade-15 Milestone:Research16|A restored original gives scholars an example of an earlier design tradition.|restored|After a historical game is restored
GamePreservationSociety|ProvenanceNotes|Provenance Notes|Research15 Scouting12 Trade-14 TeachingStaff:Influence15|Curators follow accounts of earlier releases to identify original makers.
GamePreservationSociety|ConservationBenches|Conservation Benches|Repairs18 Industry10 Trade-15 Tools:Materials15|Technicians preserve sound parts before replacing missing pieces.
GamePreservationSociety|PublicReferenceCopies|Public Reference Copies|Happiness5 Research11 Storage-14 Displaced:Growth14|Portable copies keep collections accessible when readers move.
GamePreservationSociety|TravellingCollections|Travelling Collections|Hauling16 Influence12 Industry-15 Textiles:Trade15|Curators take restored games to districts without a permanent collection.
GamePreservationSociety|RedundantArchives|Redundant Archives|Storage18 CivicBuilding10 Materials-14 CapitalLost:Recovery16|Duplicate catalogues preserve access if the principal archive becomes inaccessible.
GamePreservationSociety|MakerInterviews|Maker Interviews|Growth15 Research12 Industry-14 Veterans:Happiness5|Older creators and returning service members explain how they played earlier editions.
SandboxBuildersUnion|CommunityBriefs|Community Briefs|Research16 Construction12 Trade-15|Residents agree on a building challenge and record its requirements.|brief|1|Issuing a building brief
SandboxBuildersUnion|ChallengeGalleries|Challenge Galleries|CivicBuilding16 Influence12 Materials-15 Milestone:Research15|Finished challenges give aspiring builders a set of local examples.|challenges|After a challenge is completed
SandboxBuildersUnion|MaterialBudgets|Material Budgets|Materials17 Storage10 Construction-14 LowReserves:Repairs16|Organisers reserve existing supplies for projects that can finish within budget.
SandboxBuildersUnion|JuniorBuilders|Junior Builders|Training16 Housebuilding11 Research-15 TeachingStaff:Construction14|Experienced builders guide newcomers through practical designs.
SandboxBuildersUnion|ReuseChallenges|Reuse Challenges|Repairs16 Materials12 Trade-16 Tools:Industry15|Teams compete to adapt usable components from earlier projects.
SandboxBuildersUnion|LandscapeModels|Landscape Models|Scouting15 Quarrying13 Trade-14 Steel:Fortification14|Builders test how a proposed structure sits against uneven ground.
SandboxBuildersUnion|ResidentJuries|Resident Juries|Happiness5 Influence11 Construction-15 Displaced:Housebuilding16|Residents assess whether proposed buildings meet urgent housing needs.
SandboxBuildersUnion|NeighbourhoodTeamwork|Neighbourhood Teamwork|Hauling16 Growth12 Storage-14 HighTrust:Construction15|Neighbours share delivery work so builders can stay on site.
ModdingCommunity|PublicProposals|Public Proposals|Research16 Influence11 Industry-15|Contributors submit small variations for discussion before adoption.|proposal|1|Soliciting proposals
ModdingCommunity|AdoptionNotes|Adoption Notes|Storage16 Training12 Trade-15 Milestone:Research16|A public record of adopted changes gives contributors material for future lessons.|adoptions|After a variation is adopted
ModdingCommunity|CompatibilitySessions|Compatibility Sessions|Repairs17 Research12 Trade-15 Tools:Materials15|Makers compare new pieces with older sets before approving a variation.
ModdingCommunity|VolunteerTranslators|Volunteer Translators|Influence16 Growth10 Storage-14 TeachingStaff:Research15|Teachers and local contributors prepare accessible versions of community rules.
ModdingCommunity|OptionalRulesClubs|Optional Rules Clubs|Happiness5 Training11 Trade-15 LowTrust:Influence14|Small groups test optional variations before the community decides whether to continue.
ModdingCommunity|CreatorRecognition|Creator Recognition|Influence17 Happiness4 Industry-14 CommercialStaff:Trade15|Local venues credit the makers whose changes attract new visitors.
ModdingCommunity|RestorationCopies|Restoration Copies|Storage16 Recovery11 Materials-14 CapitalLost:Research16|A second copy preserves earlier designs if the capital is lost.
ModdingCommunity|OpenWorkshops|Open Workshops|CivicBuilding16 Repairs12 Trade-16 Displaced:Happiness5|Travelling contributors can make changes in communal workrooms.
RankedLadderRepublic|LadderAdministrators|Ladder Administrators|Research16 Training12 Storage-14|Officials record entries and compare the strength of each opening opponent.|ladder|1|Opening ranked play
RankedLadderRepublic|SeasonRankings|Season Rankings|Influence17 Happiness4 Trade-14 Milestone:Research16|A finished season provides evidence for improving the next ranking system.|seasons|After a ranked season is completed
RankedLadderRepublic|PlacementGames|Placement Games|Training17 Scouting11 Industry-14 TeachingStaff:Research16|Newcomers demonstrate their strengths before receiving a provisional rating.
RankedLadderRepublic|SeasonBreaks|Season Breaks|Recovery16 Growth12 Trade-15 FullMeals:Happiness5|Players spend time away from competition before the ratings reset.
RankedLadderRepublic|RatingTransparency|Rating Transparency|TaxDiscontent-13 Research12 Influence-16 LowTrust:Happiness5|Officials publish each adjustment and explain disputed placements.
RankedLadderRepublic|PromotionMatches|Promotion Matches|Trade16 Influence12 Storage-15 CommercialStaff:Hauling14|Merchants support public matches between challengers and established players.
RankedLadderRepublic|ReturningContenders|Returning Contenders|Training16 Recovery12 Industry-16 Veterans:March14|Former competitors receive practice time before entering a new season.
RankedLadderRepublic|LocalLeaderboards|Local Leaderboards|Happiness5 CivicBuilding12 Research-15 Displaced:Growth14|New residents can enter a district competition close to home.
""";
}
