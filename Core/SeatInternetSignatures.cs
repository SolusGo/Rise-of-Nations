namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterInternetSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.MemeRepublic].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.OnlineForum].PairBonus.Add(NationEffect.TaxDiscontent, -0.11f);
        Governments[Government.ContentCreatorNation].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.ViralVideoCollective].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.FanCommunity].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.OnlineMarketplace].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.ReviewSiteRepublic].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.WikiCommonwealth].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.LivestreamRepublic].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.VirtualCommunity].PairBonus.Add(NationEffect.Growth, 0.11f);
        Governments[Government.InternetCafeFederation].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.DigitalArtCollective].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.CommunityModeratorCouncil].PairBonus.Add(NationEffect.TaxDiscontent, -0.11f);
        Governments[Government.SubscriptionSociety].PairBonus.Add(NationEffect.Trade, 0.11f);
        Governments[Government.InfluencerRepublic].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.ViralChallengeLeague].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.RecommendationEngineState].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.OpenSourceRepublic].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.OnlineEducationNetwork].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.CommunityServer].PairBonus.Add(NationEffect.CivicBuilding, 0.11f);
        ReadSignatureGroup(additions,InternetSignatures);
    }

    private const string InternetSignatures = """
MemeRepublic|TopicalNotebooks|Topical Notebooks|Research14 Influence13 Trade-12|Writers compare recent events before choosing a target.|jokes|1|Opening a joke book
MemeRepublic|LocalPunchlines|Local Punchlines|Happiness4 Training13 Storage-12 Milestone:Influence16|A successful joke gives new comedians a model.|hits|After a topical joke succeeds
MemeRepublic|MarketHumour|Market Humour|Trade14 March13 Industry-12 CommercialStaff:Happiness5|Travelling merchants share jokes about local prices.
MemeRepublic|ComicSketchbooks|Comic Sketchbooks|Storage14 Research13 Timber-12 TeachingStaff:Training15|Artists keep sketches of memorable public events.
MemeRepublic|OriginalCaptions|Original Captions|Training14 Influence13 Growth-12 LowTrust:Research15|Writers check the story behind each caption.
MemeRepublic|FestivalPlacards|Festival Placards|Industry14 Trade13 Materials-12 Tools:CivicBuilding15|Sign makers turn popular jokes into decorations.
MemeRepublic|HarvestFollies|Harvest Follies|Harvest14 Happiness4 Research-12 FullMeals:Growth15|Growers perform original sketches after work.
MemeRepublic|ComedyMessengers|Comedy Messengers|March14 Recovery13 Food-12 Displaced:Influence16|Performers visit communities far from the main stage.
OnlineForum|ForumFounders|Forum Founders|Influence14 Research13 March-12|Moderators agree how residents may introduce proposals.|forum|1|Launching a forum
OnlineForum|SettledMotions|Settled Motions|Training14 Recovery13 Industry-12 Milestone:TaxDiscontent-16|A resolved proposal clarifies the rules of debate.|motions|After a proposal is resolved
OnlineForum|TopicLibraries|Topic Libraries|Storage14 Training13 Growth-12 TeachingStaff:Research16|Teachers preserve discussions for later classes.
OnlineForum|WardRepresentatives|Ward Representatives|CivicBuilding14 Influence13 Trade-12 LowTrust:Happiness5|Local speakers carry proposals from smaller groups.
OnlineForum|TradeDiscussions|Trade Discussions|Trade14 Hauling13 Training-12 CommercialStaff:Storage15|Merchants compare delivery problems in open sessions.
OnlineForum|QuietThreads|Quiet Threads|Recovery14 Research13 Influence-12 Displaced:Growth15|New residents can contribute without speaking publicly.
OnlineForum|DecisionDigests|Decision Digests|Research14 Training13 Timber-12 Tools:Industry15|Clerks circulate summaries of recent decisions.
OnlineForum|BudgetModerators|Budget Moderators|TaxDiscontent-12 Influence13 Materials-12 HighTax:Trade16|Moderators separate cost questions from general debate.
ContentCreatorNation|PublishingDiaries|Publishing Diaries|Industry14 Storage13 Growth-12|Creators record how often they can publish.|schedule|1|Publishing a schedule
ContentCreatorNation|TimelyEditions|Timely Editions|Influence14 Training13 Trade-12 Milestone:Happiness5|A reliable edition gives readers a reason to return.|editions|After an edition arrives on time
ContentCreatorNation|ReleaseBuffers|Release Buffers|Storage14 Recovery13 Industry-12 LowReserves:Materials15|Creators save completed work for difficult weeks.
ContentCreatorNation|EarlyReaders|Early Readers|Research14 Training13 Influence-12 TeachingStaff:Trade15|Small groups check drafts before publication.
ContentCreatorNation|AudienceReplies|Audience Replies|Influence14 Happiness4 March-12 LowTrust:Recovery16|Creators reserve time for unanswered questions.
ContentCreatorNation|CreatorRetreats|Creator Retreats|Recovery14 Growth13 Trade-12 FullMeals:Research16|Contributors take time away between long seasons.
ContentCreatorNation|RegionalEditions|Regional Editions|Trade14 March13 Timber-12 CommercialStaff:Hauling15|Travellers deliver editions to distant readers.
ContentCreatorNation|EditingBenches|Editing Benches|Repairs14 Industry13 Research-12 Tools:Storage15|Editors maintain shared equipment between deadlines.
ViralVideoCollective|ShortFilmCollectives|Short Film Collectives|Training14 Industry13 Trade-12|Film makers pool their skills for a short production.|reel|1|Opening a film collective
ViralVideoCollective|FestivalScreenings|Festival Screenings|Happiness4 Trade13 Materials-12 Milestone:Influence16|A finished short gives the collective a public audience.|releases|After a short film is released
ViralVideoCollective|LocationWalks|Location Walks|Scouting14 March13 Harvest-12 Early:Research15|Crews search for locations near the first settlement.
ViralVideoCollective|PropReturns|Prop Returns|Materials14 Repairs13 Growth-12 LowReserves:Storage16|Crews reuse scenery between short productions.
ViralVideoCollective|CastRotations|Cast Rotations|Recovery14 Training13 Industry-12 Displaced:Happiness5|New performers share demanding roles with regular cast members.
ViralVideoCollective|AudiencePanels|Audience Panels|Research14 Influence13 Timber-12 LowTrust:TaxDiscontent-15|Local viewers explain why particular scenes succeeded.
ViralVideoCollective|OutdoorProjections|Outdoor Projections|CivicBuilding14 Trade13 Storage-12 Fuel:Happiness5|Hosts turn a public square into an evening venue.
ViralVideoCollective|CrewTransport|Crew Transport|Hauling14 March13 Food-12 Tools:Repairs15|Porters carry equipment between filming sites.
FanCommunity|NationalFanClubs|National Fan Clubs|Influence14 Growth13 Research-12|Residents choose an original national work to celebrate.|fandom|1|Founding a fan club
FanCommunity|ConventionGuests|Convention Guests|Trade14 Recovery13 Industry-12 Milestone:Happiness5|A completed gathering leaves new friendships behind.|conventions|After a gathering succeeds
FanCommunity|FanCostumiers|Fan Costumiers|Industry14 Training13 Food-12 Textiles:Trade15|Artists teach visitors to sew original costumes.
FanCommunity|DisplayCopies|Display Copies|Storage14 Materials13 Timber-12 Tools:Repairs15|Volunteers restore props for repeated exhibitions.
FanCommunity|ConventionLodgings|Convention Lodgings|Housebuilding14 Trade13 March-12 Displaced:Recovery15|Local hosts reserve rooms for travelling visitors.
FanCommunity|FestivalMarshals|Festival Marshals|March14 Influence13 Hauling-12 Veterans:Training16|Experienced stewards guide arrivals around crowded venues.
FanCommunity|CreatorQuestions|Creator Questions|Research14 Happiness4 Storage-12 TeachingStaff:Influence16|Readers meet the writers behind their favourite work.
FanCommunity|SharedSouvenirs|Shared Souvenirs|Trade14 Industry13 Growth-12 CommercialStaff:Hauling15|Merchants share shipments of locally made souvenirs.
OnlineMarketplace|RegionalListings|Regional Listings|Trade14 Storage13 Research-12|Sellers describe local goods before accepting orders.|market|1|Opening a trading platform
OnlineMarketplace|VerifiedTransactions|Verified Transactions|Influence14 Hauling13 Materials-12 Milestone:Trade15|Completed sales give buyers evidence of reliable service.|sales|After a transaction succeeds
OnlineMarketplace|DisputedOrders|Disputed Orders|TaxDiscontent-12 Research13 March-12 LowTrust:Influence15|A public desk checks claims about missed deliveries.
OnlineMarketplace|PackingHouses|Packing Houses|Hauling14 Industry13 Timber-12 Tools:Repairs16|Workers prepare safe packaging for regional goods.
OnlineMarketplace|SellerTutorials|Seller Tutorials|Training14 Trade13 Food-12 TeachingStaff:Research16|Local tutors explain prices and delivery obligations.
OnlineMarketplace|InventoryNotices|Inventory Notices|Storage14 Influence13 Growth-12 LowReserves:Materials15|Suppliers warn buyers when stocks run low.
OnlineMarketplace|RemotePickupRooms|Remote Pickup Rooms|CivicBuilding14 Storage13 Industry-12 Displaced:Happiness5|New households collect orders near temporary accommodation.
OnlineMarketplace|MarketRoutes|Market Routes|Roadworks14 Hauling13 Harvest-12 CommercialStaff:Trade15|Regional sellers maintain common delivery roads.
ReviewSiteRepublic|ReviewBoards|Review Boards|Research14 Influence13 Industry-12|Readers agree how to assess public services fairly.|reviews|1|Convening a review board
ReviewSiteRepublic|CheckedReports|Checked Reports|Training14 Storage13 Growth-12 Milestone:Trade15|A verified review helps residents choose a local supplier.|reports|After a review is verified
ReviewSiteRepublic|AnonymousReaders|Anonymous Readers|Happiness4 Research13 March-12 LowTrust:Influence15|Residents can raise concerns without public identification.
ReviewSiteRepublic|SiteVisits|Site Visits|Scouting14 Training13 Trade-12 Early:Roadworks16|Reviewers visit services outside the capital.
ReviewSiteRepublic|MarketReceipts|Market Receipts|Storage14 Trade13 Recovery-12 CommercialStaff:Hauling15|Customers retain purchase records until reviews close.
ReviewSiteRepublic|RestorationRequests|Restoration Requests|Repairs14 Influence13 Research-12 Tools:Construction16|Crews respond to confirmed service problems.
ReviewSiteRepublic|PublicScorecards|Public Scorecards|TaxDiscontent-12 Training13 Materials-12 HighTax:Happiness5|Residents compare public charges against service quality.
ReviewSiteRepublic|HospitalityReviews|Hospitality Reviews|Recovery14 Trade13 Timber-12 FullMeals:Growth15|Hosts act on suggestions from returning visitors.
WikiCommonwealth|SharedArchiveCharters|Shared Archive Charters|Research14 Training13 Growth-12|Editors establish clear rules for correcting the archive.|archive|1|Chartering the archive
WikiCommonwealth|VerifiedPages|Verified Pages|Storage14 Industry13 March-12 Milestone:Research16|A checked page becomes a reference for future contributors.|pages|After a page is verified
WikiCommonwealth|RevisionNotes|Revision Notes|Training14 Influence13 Materials-12 LowTrust:TaxDiscontent-15|Readers can trace why an account was changed.
WikiCommonwealth|SecondPageReaders|Second Page Readers|Research14 Recovery13 Storage-12 TeachingStaff:Training16|Teachers invite a second reader to assess a draft.
WikiCommonwealth|WorkshopArticles|Workshop Articles|Industry14 Research13 Trade-12 Tools:Repairs15|Makers document methods for restoring equipment.
WikiCommonwealth|RegionalHistories|Regional Histories|Scouting14 Influence13 Food-12 Displaced:Happiness5|Families contribute records from former settlements.
WikiCommonwealth|ArchiveCabinets|Archive Cabinets|Storage14 CivicBuilding13 Timber-12 Early:Research16|Public buildings reserve space for early editions.
WikiCommonwealth|SharedReferenceLists|Shared Reference Lists|Trade14 Training13 Growth-12 CommercialStaff:Influence15|Merchants prepare explanations of regional measures.
LivestreamRepublic|LiveStudioCrews|Live Studio Crews|Training14 March13 Trade-12|Crews set a public time for the first live show.|stream|1|Opening a live studio
LivestreamRepublic|ViewerQuestions|Viewer Questions|Research14 Happiness4 Industry-12 Milestone:Influence16|A finished broadcast supplies questions for future guests.|broadcasts|After a live show is completed
LivestreamRepublic|HostRestDays|Host Rest Days|Recovery14 Growth13 Research-12 FullMeals:Happiness5|Presenters rest after long question sessions.
LivestreamRepublic|StudioFitters|Studio Fitters|Repairs14 Industry13 Storage-12 Tools:CivicBuilding16|Technicians share equipment between public venues.
LivestreamRepublic|RemoteCorrespondents|Remote Correspondents|March14 Scouting13 Industry-12 Early:Training15|Local correspondents collect stories outside the studio.
LivestreamRepublic|CommunityGuests|Community Guests|Influence14 Trade13 March-12 LowTrust:Recovery16|Residents question prominent guests in public.
LivestreamRepublic|QuestionQueues|Question Queues|Storage14 Training13 Hauling-12 TeachingStaff:Research16|Moderators save unanswered questions for later lessons.
LivestreamRepublic|EventSuppliers|Event Suppliers|Hauling14 Trade13 Food-12 CommercialStaff:Industry16|Merchants coordinate deliveries around the live schedule.
VirtualCommunity|InterestNetworks|Interest Networks|Influence14 March13 Materials-12|Residents identify people in other districts with shared interests.|network|1|Establishing a community network
VirtualCommunity|DistantConnections|Distant Connections|Training14 Trade13 Industry-12 Milestone:Happiness5|An established connection gives isolated members regular company.|links|After a connection is made
VirtualCommunity|RemoteGroupHosts|Remote Group Hosts|Recovery14 CivicBuilding13 Growth-12 Displaced:Influence15|Hosts welcome residents separated from earlier communities.
VirtualCommunity|CommunityExchanges|Community Exchanges|Trade14 Storage13 Food-12 CommercialStaff:Hauling15|Interest groups exchange materials for local projects.
VirtualCommunity|QuietIntroductions|Quiet Introductions|Happiness4 Recovery13 Research-12 LowTrust:Training16|Organisers introduce hesitant members in small groups.
VirtualCommunity|TravelPools|Travel Pools|Hauling14 March13 Trade-12 Early:Roadworks16|Neighbours share transport to distant gatherings.
VirtualCommunity|DiscussionArchives|Discussion Archives|Research14 Storage13 Influence-12 TeachingStaff:Training16|Tutors preserve useful answers from regional discussions.
VirtualCommunity|MemberProjects|Member Projects|Construction14 Materials13 Trade-12 Tools:Repairs16|Groups share tools to restore local meeting spaces.
InternetCafeFederation|CafCharters|Café Charters|CivicBuilding14 Training13 Industry-12|Hosts organise public access to a shared gaming room.|cafe|1|Chartering a café
InternetCafeFederation|RecordedMatches|Recorded Matches|Recovery14 Influence13 Growth-12 Milestone:Happiness5|A completed match gives visitors a friendly rivalry.|matches|After a gaming meet is completed
InternetCafeFederation|OpenAccessHours|Open Access Hours|Training14 Growth13 Storage-12 Displaced:Recovery16|Newcomers can use equipment without owning it.
InternetCafeFederation|CafMechanics|Café Mechanics|Repairs14 Materials13 March-12 Tools:Industry15|Operators maintain the most heavily used stations.
InternetCafeFederation|TeamTables|Team Tables|Happiness4 Trade13 Research-12 FullMeals:Training15|Teams meet over a shared meal between rounds.
InternetCafeFederation|CafTournaments|Café Tournaments|Influence14 Trade13 Scouting-12 CommercialStaff:Hauling16|Local shops sponsor friendly competitions.
InternetCafeFederation|QuietPracticeRooms|Quiet Practice Rooms|Research14 Recovery13 Timber-12 TeachingStaff:Training16|Instructors reserve practice space for beginners.
InternetCafeFederation|ClosingRotas|Closing Rotas|March14 Storage13 Growth-12 Fuel:Trade16|Evening crews check equipment before closing.
DigitalArtCollective|OriginalArtCommissions|Original Art Commissions|Industry14 Research13 Food-12|Artists agree on a brief for the first original work.|canvas|1|Establishing a commission board
DigitalArtCollective|CollectiveVernissages|Collective Vernissages|Trade14 Happiness4 March-12 Milestone:Influence15|A public exhibition introduces artists to future patrons.|exhibitions|After an exhibition is completed
DigitalArtCollective|CommunityPortfolios|Community Portfolios|Storage14 Training13 Materials-12 TeachingStaff:Research15|Students compare different responses to the same brief.
DigitalArtCollective|ColourStudies|Colour Studies|Research14 Industry13 Timber-12 Tools:Trade16|Artisans test colour choices on small samples.
DigitalArtCollective|SharedDisplayRooms|Shared Display Rooms|CivicBuilding14 Trade13 Growth-12 LowTrust:Happiness5|Residents choose work for a common gallery.
DigitalArtCollective|RestoredDisplayCopies|Restored Display Copies|Repairs14 Storage13 Scouting-12 LowReserves:Materials16|Artists reuse surviving studies to repair damaged displays.
DigitalArtCollective|PrintCollectives|Print Collectives|Industry14 Hauling13 Research-12 CommercialStaff:Trade15|Makers combine printing and delivery orders.
DigitalArtCollective|TravellingArtShows|Travelling Art Shows|March14 Influence13 Food-12 Displaced:Recovery15|Exhibitions travel to communities without a gallery.
CommunityModeratorCouncil|ModerationCharters|Moderation Charters|Influence14 Training13 Storage-12|Representatives publish a common standard for disputes.|rules|1|Adopting the moderation charter
CommunityModeratorCouncil|ReasonedRulings|Reasoned Rulings|Research14 Recovery13 Growth-12 Milestone:Influence16|A resolved dispute guides later hearings.|rulings|After a dispute is resolved
CommunityModeratorCouncil|CommunityAppeals|Community Appeals|TaxDiscontent-11 Happiness4 March-12 LowTrust:Research16|Residents can ask another moderator to reconsider a decision.
CommunityModeratorCouncil|VolunteerPanels|Volunteer Panels|Training14 Growth13 Industry-12 TeachingStaff:Influence16|Teachers coach volunteers before their first hearing.
CommunityModeratorCouncil|PrivateMediationDesk|Private Mediation Desk|Recovery14 Research13 Trade-12 Displaced:Happiness5|New residents explain complaints in private.
CommunityModeratorCouncil|HearingSchedules|Hearing Schedules|March14 CivicBuilding13 Storage-12 Early:Training15|Travelling panels arrange time in public halls.
CommunityModeratorCouncil|EvidenceFiles|Evidence Files|Storage14 Influence13 Timber-12 Tools:Research16|Clerks maintain copies of evidence used in rulings.
CommunityModeratorCouncil|MerchantDisputes|Merchant Disputes|Trade14 Research13 Materials-12 CommercialStaff:Hauling15|Panels settle disagreements about delivery obligations.
SubscriptionSociety|VoluntaryRegisters|Voluntary Registers|Trade14 Influence13 Storage-12|Organisers explain membership before accepting subscriptions.|club|1|Opening a membership club
SubscriptionSociety|RenewalRecords|Renewal Records|Storage14 Research13 Industry-12 Milestone:Growth16|A renewal reveals which benefits members value.|renewals|After a subscription is renewed
SubscriptionSociety|MemberLessons|Member Lessons|Training14 Happiness4 Food-12 TeachingStaff:Research16|Volunteer teachers hold classes for new members.
SubscriptionSociety|SubscriberEquipmentPools|Subscriber Equipment Pools|Materials14 Repairs13 Trade-12 Tools:Industry16|Subscribers share the upkeep of borrowed equipment.
SubscriptionSociety|RenewalReminders|Renewal Reminders|March14 Training13 Hauling-12 CommercialStaff:Trade15|Agents deliver reminders before memberships expire.
SubscriptionSociety|OpenMembershipMeetings|Open Membership Meetings|CivicBuilding14 Influence13 Growth-12 LowTrust:TaxDiscontent-15|Members question the cost of promised benefits.
SubscriptionSociety|SeasonalHampers|Seasonal Hampers|Food14 Storage13 Industry-12 FullMeals:Happiness5|Surplus food supports a seasonal membership gathering.
SubscriptionSociety|PausedBenefits|Paused Benefits|Recovery13 Growth13 Trade-12 Displaced:Influence16|Hosts help moving households resume their memberships.
InfluencerRepublic|AmbassadorAppointments|Ambassador Appointments|Influence14 Research13 Growth-12|Public institutions agree on the role of each ambassador.|bureau|1|Appointing public ambassadors
InfluencerRepublic|DisclosedCampaigns|Disclosed Campaigns|Training14 Trade13 Materials-12 Milestone:Influence16|A successful campaign gives future partners a public example.|campaigns|After a campaign succeeds
InfluencerRepublic|StudioPartnerships|Studio Partnerships|Industry14 CivicBuilding13 March-12 Tools:Repairs16|Makers lend equipment to local presenters.
InfluencerRepublic|PublicDisclosures|Public Disclosures|TaxDiscontent-12 Research13 Timber-12 LowTrust:Happiness5|Prominent guests explain who paid for appearances.
InfluencerRepublic|AudienceVisits|Audience Visits|March14 Influence13 Research-12 CommercialStaff:Trade16|Ambassadors meet residents outside the capital.
InfluencerRepublic|LocalCampaignRooms|Local Campaign Rooms|CivicBuilding14 Happiness4 Trade-12 Displaced:Recovery15|Residents meet the representatives of nearby institutions.
InfluencerRepublic|CreatorWorkshops|Creator Workshops|Training14 Industry13 Storage-12 TeachingStaff:Research15|Presenters teach residents to produce their own accounts.
InfluencerRepublic|SupplyPartnerships|Supply Partnerships|Hauling14 Storage13 Growth-12 LowReserves:Materials16|Local suppliers pool equipment for public appearances.
ViralChallengeLeague|ChallengeLeagues|Challenge Leagues|Training14 March13 Industry-12|Hosts agree on harmless activities for participating districts.|league|1|Opening the challenge league
ViralChallengeLeague|SharedChallenges|Shared Challenges|Happiness4 Recovery13 Growth-12 Milestone:Influence16|A completed challenge gives neighbouring teams a common memory.|challenges|After a community challenge succeeds
ViralChallengeLeague|VillageRelays|Village Relays|March14 Hauling13 Trade-12 Early:Roadworks15|Teams map friendly relay courses between homes.
ViralChallengeLeague|TeamGardens|Team Gardens|Harvest14 Training13 Materials-12 FullMeals:Growth16|Residents cooperate on a community growing challenge.
ViralChallengeLeague|ChallengeAlbums|Challenge Albums|Storage15 Research13 Timber-12 TeachingStaff:Influence16|Students preserve examples for future participants.
ViralChallengeLeague|RelayPracticeGreens|Relay Practice Greens|CivicBuilding14 Recovery13 Food-12 Displaced:Happiness5|Organisers welcome new households to informal practice.
ViralChallengeLeague|SharedProps|Shared Props|Repairs14 Materials13 Research-12 Tools:Industry16|Teams adapt props between different activities.
ViralChallengeLeague|VolunteerJudges|Volunteer Judges|Influence14 Training13 March-12 LowTrust:TaxDiscontent-15|Residents take turns explaining the results.
RecommendationEngineState|CatalogueCurators|Catalogue Curators|Research14 Storage13 Trade-12|Curators select subjects for the first season.|engine|1|Opening a catalogue
RecommendationEngineState|DiverseSeasons|Diverse Seasons|Influence14 Happiness4 Materials-12 Milestone:Research16|A successful season supplies evidence of changing tastes.|cycles|After a programming season succeeds
RecommendationEngineState|MinoritySelections|Minority Selections|Training14 Growth13 Research-12 LowTrust:Happiness5|Small audiences can propose unfamiliar subjects.
RecommendationEngineState|SeasonalReviews|Seasonal Reviews|Research14 Trade13 Hauling-12 CommercialStaff:Influence16|Exhibitors compare audience response between seasons.
RecommendationEngineState|IndependentListings|Independent Listings|Trade14 Industry13 March-12 Tools:Storage15|Independent makers prepare samples for public listings.
RecommendationEngineState|ViewerSelectionDiaries|Viewer Selection Diaries|Storage14 Recovery13 Food-12 TeachingStaff:Research16|Students compare their choices with suggested topics.
RecommendationEngineState|PublicRecommendations|Public Recommendations|TaxDiscontent-12 Influence13 Industry-12 HighTax:Happiness5|Curators explain the use of public sponsorship.
RecommendationEngineState|VisitingProgrammes|Visiting Programmes|March14 Research13 Growth-12 Displaced:Training15|Hosts bring varied programmes to new settlements.
OpenSourceRepublic|SharedRepositories|Shared Repositories|Storage14 Research13 Hauling-12|Contributors preserve a common record of their work.|commons|1|Opening shared repositories
OpenSourceRepublic|PublicReleases|Public Releases|Industry14 Influence13 Trade-12 Milestone:Training16|A finished project gives newcomers a working example.|releases|After a project is released
OpenSourceRepublic|ContributorGuides|Contributor Guides|Training14 Growth13 Materials-12 TeachingStaff:Research16|Experienced contributors document how to help.
OpenSourceRepublic|IndependentChecks|Independent Checks|Research14 Repairs13 March-12 Tools:Industry16|Reviewers test a project before public release.
OpenSourceRepublic|MaintenanceClubs|Maintenance Clubs|Repairs14 Training13 Trade-12 LowReserves:Materials15|Volunteers keep older designs in service.
OpenSourceRepublic|CommunityForks|Community Forks|Influence14 Industry13 Storage-12 Early:Construction15|Residents adapt shared designs to local needs.
OpenSourceRepublic|ReleaseAnnouncements|Release Announcements|March14 Trade13 Timber-12 CommercialStaff:Hauling16|Merchants circulate news of newly available work.
OpenSourceRepublic|RecognitionLists|Recognition Lists|Happiness4 Influence13 Research-12 LowTrust:Training16|Public records credit every contributor.
OnlineEducationNetwork|RemoteCourses|Remote Courses|Training14 Research13 Trade-12|Instructors prepare lessons for distant households.|campus|1|Opening remote courses
OnlineEducationNetwork|VerifiedGraduates|Verified Graduates|Influence14 Growth13 Materials-12 Milestone:Training16|A certificate demonstrates the value of remote study.|graduates|After a student earns certification
OnlineEducationNetwork|ReturningAssignments|Returning Assignments|Hauling14 Storage13 Industry-12 Early:March16|Couriers carry completed work back to tutors.
OnlineEducationNetwork|IndependentMarkers|Independent Markers|Research14 Training13 March-12 LowTrust:Influence16|A separate tutor checks disputed assessments.
OnlineEducationNetwork|LocalStudyDesks|Local Study Desks|CivicBuilding14 Recovery13 Timber-12 Displaced:Growth15|Host towns provide places for students between homes.
OnlineEducationNetwork|PracticalHomework|Practical Homework|Repairs14 Industry13 Food-12 Tools:Training15|Students practise maintenance with household equipment.
OnlineEducationNetwork|TutorCircles|Tutor Circles|Training14 Happiness4 Storage-12 TeachingStaff:Research16|Teachers compare the progress of remote pupils.
OnlineEducationNetwork|DistanceGrants|Distance Grants|TaxDiscontent-12 Growth13 Trade-12 HighTax:Influence15|Families receive help with the cost of remote access.
CommunityServer|ChannelStewards|Channel Stewards|CivicBuilding14 Influence13 Storage-12|Members establish separate rooms for different interests.|server|1|Opening shared channels
CommunityServer|FinishedCollaborations|Finished Collaborations|Training14 Industry13 Research-12 Milestone:Happiness5|A shared project gives volunteers a reason to return.|projects|After a shared project is completed
CommunityServer|ModeratorElections|Moderator Elections|TaxDiscontent-12 Influence13 March-12 LowTrust:Training16|Members choose who will hear disputes.
CommunityServer|ProjectPledges|Project Pledges|Materials14 Storage13 Trade-12 LowReserves:Hauling15|Contributors reserve supplies for public commitments.
CommunityServer|LocalWelcomeRooms|Local Welcome Rooms|Recovery14 Growth13 Timber-12 Displaced:Influence15|New residents meet moderators before joining a project.
CommunityServer|ChannelSummaries|Channel Summaries|Research14 Training13 Industry-12 TeachingStaff:Storage16|Students keep a record of useful discussions.
CommunityServer|WorkshopChannels|Workshop Channels|Industry14 Repairs13 Growth-12 Tools:Materials15|Makers organise shared maintenance requests.
CommunityServer|ExchangeNotices|Exchange Notices|Trade14 Hauling13 Research-12 CommercialStaff:Influence16|Members advertise surplus goods in a shared market.
""";
}
