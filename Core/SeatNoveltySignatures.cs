namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterNoveltySignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.TheGovernmentOfYesterday].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.TheEternalConstructionSite].PairBonus.Add(NationEffect.Construction, 0.12f);
        Governments[Government.TheNationOfProcrastination].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.TheMinistryOfBadIdeas].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.TheRepublicOfMeetings].PairBonus.Add(NationEffect.CivicBuilding, 0.11f);
        Governments[Government.TheNationOfCats].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.TheInfiniteQueue].PairBonus.Add(NationEffect.Hauling, 0.11f);
        Governments[Government.TheEmpireOfOne].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.TheRepublicOfLuck].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.TheGovernmentOfOpposites].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.TheNationThatNeverSleeps].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.TheWorldsLargestRestaurant].PairBonus.Add(NationEffect.Food, 0.11f);
        Governments[Government.TheMinistryOfHappinessSurveys].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.TheCountryOfElections].PairBonus.Add(NationEffect.CivicBuilding, 0.11f);
        ReadSignatureGroup(additions,NoveltySignatures);
    }

    private const string NoveltySignatures = """
TheGovernmentOfYesterday|YesterdayRegisters|Yesterday Registers|Storage14 Research11 Trade-16|Archivists select two older practices worth remembering.|archive|1|Copying yesterday’s records
TheGovernmentOfYesterday|RevivedCustoms|Revived Customs|Influence14 Training11 Growth-16 Milestone:Happiness5|A revived practice gives residents a link to earlier Ages.|revivals|After a former practice is revived
TheGovernmentOfYesterday|OlderToolPatterns|Older Tool Patterns|Repairs14 Materials11 Industry-16 Tools:Training15|Makers compare old patterns with current equipment.
TheGovernmentOfYesterday|InheritedRecipes|Inherited Recipes|Food14 Recovery11 Trade-16 ShortMeals:Foraging15|Cooks revive simple meals from the founding years.
TheGovernmentOfYesterday|PeriodChambers|Period Chambers|CivicBuilding14 Influence11 Timber-16 TeachingStaff:Research16|Teachers show pupils how earlier offices worked.
TheGovernmentOfYesterday|OriginalFoundations|Original Foundations|Quarrying14 Construction11 Storage-16 Early:Housebuilding15|Builders follow the dimensions of early stonework.
TheGovernmentOfYesterday|FormerTrades|Former Trades|Industry14 Training11 Research-16 Veterans:Recovery16|Experienced workers teach skills neglected in the previous Age.
TheGovernmentOfYesterday|OldMarketRights|Old Market Rights|Trade14 Happiness4 Industry-16 LowTrust:TaxDiscontent-15|Residents renew a familiar agreement about market charges.
TheEternalConstructionSite|WingSurveyors|Wing Surveyors|Construction14 Scouting11 Growth-16|Surveyors mark the next addition to the unfinished project.|ground|1|Surveying the next wing
TheEternalConstructionSite|ChangingFoundations|Changing Foundations|Materials14 Research11 Trade-16 Milestone:Construction16|A finished stage reveals what the next foundation requires.|stages|After a stage is completed
TheEternalConstructionSite|ReusedScaffolds|Reused Scaffolds|Timber14 Repairs11 Hauling-16 Tools:Materials15|Builders reuse platforms between successive wings.
TheEternalConstructionSite|ShiftExtensions|Shift Extensions|Recovery14 Training11 Industry-16 FullMeals:March16|Long projects require crews to exchange duties regularly.
TheEternalConstructionSite|StoneDeliveryRotas|Stone Delivery Rotas|Hauling14 Quarrying11 Research-16 CommercialStaff:Trade15|Merchants coordinate the stone needed before each deadline.
TheEternalConstructionSite|SiteDebates|Site Debates|Influence14 Happiness4 Growth-16 LowTrust:TaxDiscontent-16|Residents ask why the project needs another extension.
TheEternalConstructionSite|SiteRepairShops|Site Repair Shops|Industry14 Repairs11 Timber-16 IndustrialStaff:Construction16|Makers move their benches beside unfinished sections.
TheEternalConstructionSite|UnfinishedTours|Unfinished Tours|Trade14 Scouting11 Industry-16 Early:Influence15|Visitors inspect the progress of the national work.
TheNationOfProcrastination|PostponementRegisters|Postponement Registers|Storage14 Influence11 March-16|Clerks record when each petition must be considered.|docket|1|Opening the docket
TheNationOfProcrastination|SettledDeadlines|Settled Deadlines|Research14 Recovery11 Trade-16 Milestone:TaxDiscontent-15|A resolved petition gives the next applicant a reliable example.|settled|After a deadline is settled
TheNationOfProcrastination|LateApplications|Late Applications|March14 Training11 Storage-16 Displaced:Happiness5|Travelling clerks collect requests near the closing date.
TheNationOfProcrastination|DeferredRepairTeams|Deferred Repair Teams|Repairs14 Materials11 Construction-16 LowReserves:Hauling15|Crews restore worn equipment while larger work waits.
TheNationOfProcrastination|ConsiderationBreaks|Consideration Breaks|Happiness4 Recovery11 Industry-16 FullMeals:Research15|Petitioners have extra time to compare proposals.
TheNationOfProcrastination|FinalNotices|Final Notices|Influence14 March11 Growth-16 HighTax:Trade15|Officials deliver reminders when payments are due.
TheNationOfProcrastination|BacklogRooms|Backlog Rooms|CivicBuilding14 Storage11 Timber-16 Tools:Industry15|Joiners fit extra shelving for delayed cases.
TheNationOfProcrastination|LateNightTutors|Late Night Tutors|Training14 Research11 Food-16 TeachingStaff:Recovery15|Students learn how to finish neglected work.
TheMinistryOfBadIdeas|StrangeProposals|Strange Proposals|Research14 Influence11 Industry-16|Officers invite an unusual idea for public testing.|idea|1|Commissioning a strange idea
TheMinistryOfBadIdeas|UnexpectedFindings|Unexpected Findings|Training14 Storage11 Growth-16 Milestone:Research16|An experimental result gives students a surprise to explain.|findings|After an experiment yields findings
TheMinistryOfBadIdeas|PrototypeSalvage|Prototype Salvage|Materials14 Repairs11 Trade-16 LowReserves:Industry16|Crews recover useful parts from failed prototypes.
TheMinistryOfBadIdeas|UnlikelyVenues|Unlikely Venues|CivicBuilding14 Trade11 March-16 Early:Happiness5|Hosts open public halls to unconventional demonstrations.
TheMinistryOfBadIdeas|TrialObservers|Trial Observers|Scouting14 Research11 Storage-16 TeachingStaff:Training15|Independent observers check surprising results.
TheMinistryOfBadIdeas|ExpenseLimits|Expense Limits|TaxDiscontent-12 Research11 Growth-16 LowTrust:Influence16|Residents can inspect the project budget before a trial.
TheMinistryOfBadIdeas|SpareTestBenches|Spare Test Benches|Industry14 Repairs11 Food-16 Tools:Materials15|Makers test odd designs away from normal production.
TheMinistryOfBadIdeas|PublicExplanations|Public Explanations|Influence14 Happiness4 Trade-16 CommercialStaff:Hauling15|Officers answer questions about conspicuous purchases.
TheRepublicOfMeetings|CommitteeInvitations|Committee Invitations|Influence14 March11 Storage-16|Clerks invite two rested members to the opening session.|convene|1|Convening two members
TheRepublicOfMeetings|ApprovedMinutes|Approved Minutes|Research14 Training11 Trade-16 Milestone:CivicBuilding15|A written decision lets another office begin its work.|minutes|After a meeting is concluded
TheRepublicOfMeetings|AgendaPlanners|Agenda Planners|Storage14 Research11 March-16 TeachingStaff:Training16|Tutors compare proposed subjects with earlier meetings.
TheRepublicOfMeetings|QuietMeetingRooms|Quiet Meeting Rooms|Recovery14 Happiness4 Hauling-16 LowTrust:Influence16|Delegates can raise concerns without a crowded audience.
TheRepublicOfMeetings|ReserveDelegates|Reserve Delegates|Training14 Influence11 Growth-16 Veterans:Recovery15|Alternates learn the issues before stepping in.
TheRepublicOfMeetings|PublicSeating|Public Seating|CivicBuilding14 Materials11 Timber-16 Tools:Repairs16|Joiners maintain seats for observers and delegates.
TheRepublicOfMeetings|CommitteeMeals|Committee Meals|Food14 Storage11 Industry-16 FullMeals:Happiness5|Hosts feed delegates during long sessions.
TheRepublicOfMeetings|DistrictAgendas|District Agendas|March14 Trade11 Research-16 CommercialStaff:Influence15|Merchant groups bring district concerns to the next meeting.
TheNationOfCats|PalaceCatCensus|Palace Cat Census|Research14 Recovery11 Materials-16|Keepers count the palace cats before arranging the court.|census|1|Counting the palace cats
TheNationOfCats|WhiskeredCeremonies|Whiskered Ceremonies|Influence14 Happiness4 Storage-16 Milestone:Trade15|A palace ceremony brings visitors to nearby markets.|ceremonies|After a ceremony is completed
TheNationOfCats|CatCourtChairs|Cat Court Chairs|CivicBuilding14 Industry11 Timber-16 Tools:Repairs15|Joiners furnish the growing ceremonial court.
TheNationOfCats|PalaceFeedingRotas|Palace Feeding Rotas|Storage14 Food11 March-16 ShortMeals:Foraging16|Keepers plan meals around the court's available supplies.
TheNationOfCats|SunnyWindows|Sunny Windows|Housebuilding14 Recovery11 Trade-16 FullMeals:Growth15|Homes make space for cats resting after public duties.
TheNationOfCats|KeeperReports|Keeper Reports|Training14 Research11 Timber-16 TeachingStaff:Influence15|Students record the needs of different palace residents.
TheNationOfCats|VisitingCatHosts|Visiting Cat Hosts|March14 Influence11 Industry-16 Displaced:Happiness5|Households offer quiet rooms when the court moves.
TheNationOfCats|CeremonialCushions|Ceremonial Cushions|Industry14 Trade11 Storage-16 Textiles:Recovery16|Weavers supply soft seating for the next gathering.
TheInfiniteQueue|PriorityQueueClerks|Priority Queue Clerks|Storage14 Training11 March-16|Officers explain the exact order of national undertakings.|queue|1|Opening a priority queue
TheInfiniteQueue|DeliveredProjects|Delivered Projects|Construction14 Influence11 Growth-16 Milestone:Hauling16|A delivered project frees carriers for the next assignment.|delivered|After a project is delivered
TheInfiniteQueue|FirstLoadReserves|First Load Reserves|Materials14 Storage11 Trade-16 LowReserves:Repairs15|Stores protect supplies for the undertaking at the front.
TheInfiniteQueue|QueueAnnouncements|Queue Announcements|Influence14 Happiness4 Industry-16 LowTrust:TaxDiscontent-16|Residents can see which undertaking must finish first.
TheInfiniteQueue|WaitingCrews|Waiting Crews|Recovery14 March11 Construction-16 Veterans:Training15|Crews rotate while they wait for earlier work.
TheInfiniteQueue|WorkshopSlots|Workshop Slots|Industry14 Hauling11 Growth-16 IndustrialStaff:Materials16|Foremen reserve time for the project due next.
TheInfiniteQueue|PublicWorksBoard|Public Works Board|CivicBuilding14 Research11 March-16 Tools:Construction15|Clerks display requirements for upcoming works.
TheInfiniteQueue|DistrictClaims|District Claims|Trade14 Research11 Storage-16 CommercialStaff:Influence15|District agents present evidence for new requests.
TheEmpireOfOne|ChampionAppointments|Champion Appointments|Training14 Influence11 Trade-16|The nation reviews candidates for its single prominent office.|appoint|1|Naming a national champion
TheEmpireOfOne|CompletedDuties|Completed Duties|Research14 March11 Growth-16 Milestone:Influence16|A finished tour gives the champion experience for the next duty.|tours|After a tour of duty is completed
TheEmpireOfOne|ChampionRestDays|Champion Rest Days|Recovery14 Happiness4 Industry-16 FullMeals:Growth16|Residents keep the champion's rest days free of demands.
TheEmpireOfOne|PersonalCouriers|Personal Couriers|March14 Hauling11 Research-16 Early:Scouting15|Couriers accompany the representative beyond town.
TheEmpireOfOne|OfficeDeputies|Office Deputies|CivicBuilding14 Training11 Timber-16 Veterans:Recovery15|Deputies train to handle ordinary duties during absences.
TheEmpireOfOne|PublicDiaryPages|Public Diary Pages|Storage14 Influence11 Trade-16 LowTrust:TaxDiscontent-16|The office publishes its commitments before accepting more.
TheEmpireOfOne|ChampionWorkshops|Champion Workshops|Industry14 Research11 Storage-16 Tools:Repairs15|Makers demonstrate improvements during official visits.
TheEmpireOfOne|TravellingLodgings|Travelling Lodgings|Housebuilding14 Recovery11 March-16 Displaced:Happiness5|Local hosts prepare rooms for the travelling representative.
TheRepublicOfLuck|FestivalDraws|Festival Draws|Happiness4 Trade11 Growth-16|Organisers explain the draw before the festival begins.|chance|1|Trying a festival draw
TheRepublicOfLuck|LuckyResults|Lucky Results|Influence14 Recovery11 Storage-16 Milestone:Trade16|A successful festival attracts visitors to local traders.|wins|After a roll succeeds
TheRepublicOfLuck|ChanceRegisters|Chance Registers|Research14 Storage11 Trade-16 TeachingStaff:Training15|Students compare earlier draws with their expectations.
TheRepublicOfLuck|FreeGamePieces|Free Game Pieces|Industry14 Materials11 Timber-16 Tools:Repairs16|Carvers reuse offcuts to prepare festival counters.
TheRepublicOfLuck|PublicDrawRooms|Public Draw Rooms|CivicBuilding14 Influence11 Research-16 LowTrust:Happiness5|Spectators watch the outcome without entering the draw.
TheRepublicOfLuck|SecondChanceLessons|Second Chance Lessons|Training14 Research11 Growth-16 Veterans:Recovery16|Visitors learn when to save a limited opportunity.
TheRepublicOfLuck|SharedCelebrations|Shared Celebrations|Food14 Happiness4 Storage-16 FullMeals:Growth15|Households share food when the festival succeeds.
TheRepublicOfLuck|TravellingDraws|Travelling Draws|March14 Trade11 Materials-16 CommercialStaff:Hauling15|Market organisers bring the draw to other communities.
TheGovernmentOfOpposites|ReversedEstimates|Reversed Estimates|Research14 Trade11 Industry-16|Officials publish the cost of turning ordinary thrift upside down.|invert|1|Inverting a policy
TheGovernmentOfOpposites|RecordedReversals|Recorded Reversals|Training14 Influence11 Materials-16 Milestone:Research15|A finished reversal lets students compare both policies.|reversals|After a reversal is completed
TheGovernmentOfOpposites|ContraryMarkets|Contrary Markets|Trade14 Storage11 Growth-16 CommercialStaff:Hauling15|Sellers prepare for unusual shifts in demand.
TheGovernmentOfOpposites|ReversalBriefings|Reversal Briefings|Influence14 Training11 Research-16 LowTrust:TaxDiscontent-16|Officials explain the effect of an inverted objective.
TheGovernmentOfOpposites|TemporarySpendingRooms|Temporary Spending Rooms|CivicBuilding14 Recovery11 Timber-16 HighTax:Happiness5|Residents debate the proposed outlay in public.
TheGovernmentOfOpposites|BackwardSchedules|Backward Schedules|March14 Hauling11 Industry-16 Tools:Repairs15|Carriers rehearse a new order of deliveries.
TheGovernmentOfOpposites|AlternateMeasures|Alternate Measures|Materials14 Research11 March-16 LowReserves:Storage15|Stores compare ordinary and reversed supply estimates.
TheGovernmentOfOpposites|ReturnToRoutine|Return to Routine|Recovery14 Happiness4 Trade-16 TeachingStaff:Training15|Tutors help households resume familiar routines.
TheNationThatNeverSleeps|ShiftPairing|Shift Pairing|Training14 Recovery11 March-16|Supervisors select two volunteers for alternating duties.|roster|1|Establishing a shift roster
TheNationThatNeverSleeps|CompletedRotas|Completed Rotas|Industry14 Hauling11 Research-16 Milestone:Recovery16|A completed rotation reveals when crews need additional rest.|rotations|After a rotation is completed
TheNationThatNeverSleeps|DawnWorkers|Dawn Workers|Harvest14 March11 Food-16 Early:Training16|Morning crews prepare the fields before other shifts begin.
TheNationThatNeverSleeps|DuskWorkers|Dusk Workers|Repairs14 Storage11 Growth-16 Fuel:Industry16|Evening teams maintain equipment for the morning.
TheNationThatNeverSleeps|RestQuarters|Rest Quarters|Housebuilding14 Recovery11 Timber-16 Displaced:Happiness5|Residents reserve quiet rooms for sleeping workers.
TheNationThatNeverSleeps|NightMealDeliveries|Night Meal Deliveries|Food14 Hauling11 Trade-16 ShortMeals:Foraging16|Cooks set aside meals for late arrivals.
TheNationThatNeverSleeps|SupervisorRounds|Supervisor Rounds|Influence14 Training11 Harvest-16 IndustrialStaff:Materials15|Supervisors compare output across consecutive shifts.
TheNationThatNeverSleeps|QuietStreets|Quiet Streets|Roadworks14 Happiness4 March-16 LowTrust:Recovery15|New paths take heavy traffic around resting households.
TheWorldsLargestRestaurant|NationalMenuWriters|National Menu Writers|Food14 Research11 Storage-16|The kitchen agrees on a menu before opening the first room.|menu|1|Opening the national menu
TheWorldsLargestRestaurant|ServedDiners|Served Diners|Trade14 Growth11 Materials-16 Milestone:Happiness5|A served guest gives the kitchen its first public recommendation.|covers|After a guest is fed
TheWorldsLargestRestaurant|BulkPantryRooms|Bulk Pantry Rooms|Storage14 Hauling11 Research-16 LowReserves:Food15|Cooks keep emergency supplies near the serving line.
TheWorldsLargestRestaurant|DiningHallBuilders|Dining Hall Builders|CivicBuilding14 Construction11 Timber-16 Tools:Repairs16|Builders prepare tables for the growing dining network.
TheWorldsLargestRestaurant|CommonIngredients|Common Ingredients|Harvest14 Food11 Trade-16 ShortMeals:Foraging15|Growers agree on substitutes for scarce ingredients.
TheWorldsLargestRestaurant|TableServiceLessons|Table Service Lessons|Training14 Recovery11 Industry-16 TeachingStaff:Influence16|Experienced hosts teach new staff to pace service.
TheWorldsLargestRestaurant|DeliveryEntrances|Delivery Entrances|Roadworks14 Hauling11 Growth-16 CommercialStaff:Trade16|Delivery crews keep carts clear of waiting diners.
TheWorldsLargestRestaurant|PublicTastingNights|Public Tasting Nights|Happiness4 Influence11 Food-16 FullMeals:Growth15|Residents compare new dishes after the harvest.
TheMinistryOfHappinessSurveys|SurveyDesigners|Survey Designers|Research14 Training11 Storage-16|Interviewers choose a short opening question.|design|1|Designing a survey
TheMinistryOfHappinessSurveys|PublishedPollReports|Published Poll Reports|Influence14 Growth11 Trade-16 Milestone:Research16|A completed consultation gives later polls a baseline.|reports|After a report is completed
TheMinistryOfHappinessSurveys|SurveyRestWeeks|Survey Rest Weeks|Recovery14 Happiness4 Research-16 LowTrust:Influence15|Residents receive a break between long consultations.
TheMinistryOfHappinessSurveys|FieldInterviewers|Field Interviewers|March14 Scouting11 Industry-16 Displaced:Training16|Teams visit temporary homes to include recent arrivals.
TheMinistryOfHappinessSurveys|SampleLists|Sample Lists|Storage14 Research11 Materials-16 Tools:Industry15|Clerks maintain the record of previous interviews.
TheMinistryOfHappinessSurveys|OpenQuestionRooms|Open Question Rooms|CivicBuilding14 Training11 March-16 TeachingStaff:Research15|Participants suggest new questions in public rooms.
TheMinistryOfHappinessSurveys|MarketExitPolls|Market Exit Polls|Trade14 Influence11 Hauling-16 CommercialStaff:Growth15|Traders invite shoppers to comment on public services.
TheMinistryOfHappinessSurveys|LivingCostQuestions|Living Cost Questions|TaxDiscontent-12 Research11 Industry-16 HighTax:Happiness5|Officials ask households about the burden of contributions.
TheCountryOfElections|BallotSchedules|Ballot Schedules|Influence14 March11 Trade-16|Officers publish the next election date before campaigning begins.|ballot|1|Scheduling a popular ballot
TheCountryOfElections|CountedBallots|Counted Ballots|Training15 Storage11 Growth-16 Milestone:Influence16|A completed vote gives the next election team a tested procedure.|votes|After a ballot is completed
TheCountryOfElections|ElectionReserves|Election Reserves|Storage14 Materials11 Research-16 LowReserves:Hauling15|Officials set aside essential supplies before another ballot.
TheCountryOfElections|PublicServiceRelays|Public Service Relays|March14 Recovery11 Industry-16 Veterans:Training15|Relief workers cover duties while colleagues vote.
TheCountryOfElections|CampaignRooms|Campaign Rooms|CivicBuilding14 Happiness4 Timber-16 LowTrust:TaxDiscontent-16|Residents can question candidates in a shared venue.
TheCountryOfElections|PollingDayMarkets|Polling Day Markets|Trade14 Food11 March-16 CommercialStaff:Hauling15|Hosts prepare supplies near busy voting places.
TheCountryOfElections|NewVoterLessons|New Voter Lessons|Training14 Growth11 Research-16 TeachingStaff:Influence16|Teachers explain the frequent changes of office.
TheCountryOfElections|BallotRepairs|Ballot Repairs|Repairs14 Industry11 Materials-16 Tools:Storage16|Crews keep public voting equipment available between elections.
""";
}
