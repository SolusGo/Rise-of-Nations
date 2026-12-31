namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterAbsurdSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.TheKingdomOfPaperwork].PairBonus.Add(NationEffect.CivicBuilding, 0.11f);
        Governments[Government.TheRepublicOfComplaints].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.TheNationOfIntroverts].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.TheExtrovertCommonwealth].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.TheCompetitiveQueue].PairBonus.Add(NationEffect.Construction, 0.12f);
        Governments[Government.TheCountryWithNoCapital].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.TheRotatingGovernment].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.TheEmpireOfRoads].PairBonus.Add(NationEffect.Roadworks, 0.12f);
        Governments[Government.TheKingdomOfSmallThings].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.TheNationalWaitingRoom].PairBonus.Add(NationEffect.CivicBuilding, 0.11f);
        Governments[Government.TheRepublicOfSideQuests].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.TheMainCharacterRepublic].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.TheTutorialNation].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.TheFinalBossEmpire].PairBonus.Add(NationEffect.Fortification, 0.11f);
        Governments[Government.TheCompletelyNormalCountry].PairBonus.Add(NationEffect.Happiness, 5f);
        ReadSignatureGroup(additions,AbsurdSignatures);
    }

    private const string AbsurdSignatures = """
TheKingdomOfPaperwork|FormAClerks|Form A Clerks|CivicBuilding15 Storage10 March-16|Clerks prepare the first application for permission to apply.|form|1|Filling in form A
TheKingdomOfPaperwork|GrantedPermits|Granted Permits|Research15 Influence10 Trade-16 Milestone:Training16|A granted permit gives the next applicant a useful example.|permits|After a permit is granted
TheKingdomOfPaperwork|RepairAttachments|Repair Attachments|Repairs15 Materials10 Research-16 Tools:Construction16|Builders list the fittings needed before requesting repairs.
TheKingdomOfPaperwork|TeachingAttachments|Teaching Attachments|Training15 Research10 Hauling-16 TeachingStaff:Happiness5|Tutors prepare lesson plans for the teaching application.
TheKingdomOfPaperwork|CombinedFiles|Combined Files|Storage15 Training10 Growth-16 LowReserves:Materials16|Clerks combine applications to save scarce supplies.
TheKingdomOfPaperwork|PermitDayCouriers|Permit Day Couriers|March15 Hauling10 Industry-16 Early:Roadworks15|Couriers take newly approved permissions to outlying households.
TheKingdomOfPaperwork|PublicStampRooms|Public Stamp Rooms|Influence15 Happiness4 Timber-16 LowTrust:TaxDiscontent-16|Residents can watch the clerk seal each attachment.
TheKingdomOfPaperwork|CounterMaintenance|Counter Maintenance|Industry15 Repairs10 Storage-16 CommercialStaff:Trade15|Crews maintain the counters used by regular applicants.
TheRepublicOfComplaints|ComplaintOfficers|Complaint Officers|Influence15 Recovery10 Industry-16|The desk reserves time for residents facing genuine hardship.|desk|1|Opening a complaints desk
TheRepublicOfComplaints|FundedRemedies|Funded Remedies|Training15 Research10 Trade-16 Milestone:Happiness5|A resident who received help can explain which response worked.|settled|After a complaint receives a remedy
TheRepublicOfComplaints|FiveDayWarnings|Five Day Warnings|March15 Training10 Growth-16 LowTrust:Influence16|Messengers warn officers about unanswered claims.
TheRepublicOfComplaints|FatigueRelief|Fatigue Relief|Recovery15 Happiness4 Trade-16 Veterans:Training15|Rested volunteers cover work for exhausted neighbours.
TheRepublicOfComplaints|HouseholdExplanations|Household Explanations|TaxDiscontent-13 Influence10 Storage-16 HighTax:Research16|Public officers explain the cost of each remedy.
TheRepublicOfComplaints|RepairComplaints|Repair Complaints|Repairs15 Scouting10 Industry-16 Tools:Materials15|Inspectors examine reported damage before asking for supplies.
TheRepublicOfComplaints|PublicComplaintRooms|Public Complaint Rooms|CivicBuilding15 Growth10 Trade-16 Displaced:Recovery16|New residents have space to discuss difficult housing conditions.
TheRepublicOfComplaints|RecordedRefusals|Recorded Refusals|Storage15 Research10 Hauling-16 TeachingStaff:Influence15|Students compare refused requests with successful remedies.
TheNationOfIntroverts|PostalConsultations|Postal Consultations|Recovery15 Storage10 Industry-16|Residents can ask for help in writing.|mail|1|Publishing a postal charter
TheNationOfIntroverts|QuietServiceDays|Quiet Service Days|Training15 March10 Trade-16 Milestone:Recovery16|A completed postal round helps staff refine the next route.|served|After a postal service day is completed
TheNationOfIntroverts|HomeCollectionPoints|Home Collection Points|Housebuilding15 Hauling10 Materials-16 Displaced:Growth16|Households collect correspondence close to home.
TheNationOfIntroverts|SchoolLetterboxes|School Letterboxes|CivicBuilding15 Training10 March-16 TeachingStaff:Research16|Students leave questions without attending a gathering.
TheNationOfIntroverts|PrivateReplies|Private Replies|Influence15 Happiness4 Research-16 LowTrust:TaxDiscontent-16|Officials answer sensitive questions in individual letters.
TheNationOfIntroverts|SilentReadingHours|Silent Reading Hours|Research15 Recovery10 Growth-16 FullMeals:Happiness5|Readers reserve a quiet morning for correspondence.
TheNationOfIntroverts|PostalRepairTeams|Postal Repair Teams|Repairs15 Hauling10 Timber-16 Tools:Storage16|Workers keep the smallest collection points in service.
TheNationOfIntroverts|DistributedAppointments|Distributed Appointments|Trade15 March10 Scouting-16 CommercialStaff:Influence15|Merchants offer appointments around each delivery route.
TheExtrovertCommonwealth|SocialClubHosts|Social Club Hosts|Influence15 Training10 Industry-16|Organisers reserve a meeting place for four volunteers.|club|1|Founding a social club
TheExtrovertCommonwealth|NewIntroductions|New Introductions|Recovery15 Growth10 Trade-16 Milestone:Happiness5|A new introduction gives the current circle a reason to meet again.|links|After two current members are introduced
TheExtrovertCommonwealth|HostRotations|Host Rotations|Training15 Recovery10 March-16 Veterans:Influence15|Experienced hosts share the work of arranging events.
TheExtrovertCommonwealth|GuestInvitations|Guest Invitations|March15 Trade10 Storage-16 CommercialStaff:Hauling15|Market suppliers bring invitations to distant residents.
TheExtrovertCommonwealth|PairActivities|Pair Activities|Happiness4 Industry10 Research-16 Tools:Training16|Two guests share a simple craft during their first meeting.
TheExtrovertCommonwealth|RestBetweenEvents|Rest Between Events|Recovery15 Happiness4 Growth-16 FullMeals:Influence15|Members keep a free day after each introduction.
TheExtrovertCommonwealth|OpenGuestLists|Open Guest Lists|TaxDiscontent-13 Influence10 Timber-16 LowTrust:Growth15|Residents can see who received an invitation.
TheExtrovertCommonwealth|FutureHosts|Future Hosts|CivicBuilding15 Training10 Trade-16 Displaced:Happiness5|A new circle welcomes residents who have recently moved.
TheCompetitiveQueue|DistrictQueueOffices|District Queue Offices|CivicBuilding15 Influence10 Storage-16|Officials register the order of competing districts.|queue|1|Opening the district queue
TheCompetitiveQueue|CompletedChallenges|Completed Challenges|Growth15 Trade10 Research-16 Milestone:Construction16|A winning district attracts builders for future work.|wins|After a district meets its deadline
TheCompetitiveQueue|HousingBaselines|Housing Baselines|Housebuilding15 Research10 Timber-16 Tools:Materials15|Surveyors count homes before each competition.
TheCompetitiveQueue|RoadScorekeepers|Road Scorekeepers|Roadworks15 Training10 Growth-16 Early:March16|Volunteers verify which roads were completed during the challenge.
TheCompetitiveQueue|TimedExtensions|Timed Extensions|Hauling15 Recovery10 Trade-16 LowReserves:Repairs15|Carriers use extra days to recover missing supplies.
TheCompetitiveQueue|DistrictTrophyRooms|District Trophy Rooms|Influence15 Happiness4 Industry-16 LowTrust:TaxDiscontent-15|Hosts show the work behind each award.
TheCompetitiveQueue|CombinedBuildingTeams|Combined Building Teams|Construction15 Materials10 Research-16 IndustrialStaff:Housebuilding15|Workers divide supplies between paths and homes.
TheCompetitiveQueue|RunnerUpLessons|Runner Up Lessons|Training15 Roadworks10 March-16 TeachingStaff:Influence16|Teams share what they learned after a missed deadline.
TheCountryWithNoCapital|SharedOfficeCharters|Shared Office Charters|Influence15 CivicBuilding10 Trade-16|Three districts agree how to share national duties.|compact|1|Adopting the distributed compact
TheCountryWithNoCapital|DistrictAppointments|District Appointments|Training15 Growth10 Timber-16 Milestone:Influence16|The first appointed host advises towns preparing for an office.|appointments|After a district gains an office
TheCountryWithNoCapital|ArchiveDistricts|Archive Districts|Storage15 Research10 March-16 TeachingStaff:Training16|The archives district supplies teaching materials to other towns.
TheCountryWithNoCapital|WorksDistricts|Works Districts|Construction15 Hauling10 Growth-16 Tools:Repairs16|Local builders coordinate projects beyond their host district.
TheCountryWithNoCapital|TradeDistricts|Trade Districts|Trade15 Industry10 Timber-16 CommercialStaff:Storage15|Merchant officers gather orders from separate towns.
TheCountryWithNoCapital|OfficeRelocationTeams|Office Relocation Teams|March15 Hauling10 Research-16 CapitalLost:Recovery16|Carriers keep essential records moving through a relocation.
TheCountryWithNoCapital|JointDistrictSessions|Joint District Sessions|CivicBuilding15 Recovery10 Storage-16 LowTrust:Happiness5|Officials compare their service records at a joint session.
TheCountryWithNoCapital|RegionalLodgingExchanges|Regional Lodging Exchanges|Housebuilding15 Growth10 Trade-16 Displaced:Training16|Each host district reserves rooms for incoming staff.
TheRotatingGovernment|RotationPlanners|Rotation Planners|Training15 March10 Growth-16|Stewards publish the next four days of governing duties.|rotation|1|Publishing a four-day schedule
TheRotatingGovernment|TransferredOffices|Transferred Offices|Recovery15 Influence10 Materials-16 Milestone:Training15|A completed rotation gives the next office practical experience.|rotations|After an office rotates
TheRotatingGovernment|PublicWorksTerms|Public Works Terms|Construction15 Repairs10 Industry-16 Tools:Roadworks16|Builders schedule maintenance for their turn in office.
TheRotatingGovernment|GrowerTerms|Grower Terms|Harvest15 Food10 Research-16 ShortMeals:Foraging16|Growers concentrate on household supplies during their term.
TheRotatingGovernment|TeacherTerms|Teacher Terms|Research15 CivicBuilding10 Trade-16 TeachingStaff:Happiness5|Teachers open public classes while they lead the government.
TheRotatingGovernment|HandoverClerks|Handover Clerks|Storage15 Influence10 Growth-16 LowTrust:TaxDiscontent-15|Clerks explain how to prepare a change of office.
TheRotatingGovernment|LongTermEstimates|Long Term Estimates|Materials15 Hauling10 March-16 Surplus:Trade15|Suppliers compare the cost of extending future terms.
TheRotatingGovernment|ReserveSpeakers|Reserve Speakers|Happiness4 Training10 Industry-16 Veterans:Influence16|Former delegates coach the next group of speakers.
TheEmpireOfRoads|RouteInspectorates|Route Inspectorates|Roadworks15 Scouting10 Trade-16|Inspectors choose a starting point for the connected road survey.|route|1|Chartering a road inspector
TheEmpireOfRoads|CertifiedRoads|Certified Roads|Hauling15 Influence10 Growth-16 Milestone:March16|A certificate gives travellers evidence of a continuous route.|certified|After a continuous road is certified
TheEmpireOfRoads|JunctionRepairs|Junction Repairs|Repairs15 Materials10 Storage-16 Tools:Roadworks16|Crews repair the links most likely to split a route.
TheEmpireOfRoads|StoneReserveWagons|Stone Reserve Wagons|Quarrying15 Hauling10 Research-16 LowReserves:Materials15|Workers keep repair stone close to inspection routes.
TheEmpireOfRoads|RoadsideDrills|Roadside Drills|Training15 March10 Timber-16 Veterans:Scouting16|Inspectors learn how to walk an entire road chain.
TheEmpireOfRoads|ContinuousMarkets|Continuous Markets|Trade15 Growth10 Industry-16 CommercialStaff:Hauling16|Merchants plan deliveries around certified road sections.
TheEmpireOfRoads|SurveyAnnouncements|Survey Announcements|Influence15 Research10 March-16 LowTrust:Happiness5|Inspectors announce why a certificate was delayed.
TheEmpireOfRoads|ConnectedHomes|Connected Homes|Housebuilding15 Recovery10 Trade-16 Displaced:Roadworks15|New households help extend the road to their district.
TheKingdomOfSmallThings|LittleThingsRegisters|Little Things Registers|Storage15 Industry10 Growth-16|Keepers count ordinary achievements at the close of each day.|ledger|1|Registering the little things
TheKingdomOfSmallThings|HundredCelebrations|Hundred Celebrations|Happiness4 Training10 Storage-16 Milestone:Influence16|The first hundred earns a celebration of everyday work.|celebrations|After a hundred small things are celebrated
TheKingdomOfSmallThings|SmallHarvestTallies|Small Harvest Tallies|Food15 Research10 March-16 ShortMeals:Harvest16|Growers record each unit produced during a difficult season.
TheKingdomOfSmallThings|WorkshopAttendanceBooks|Workshop Attendance Books|Training15 Industry10 Research-16 IndustrialStaff:Recovery15|A daily sample records the people still at work.
TheKingdomOfSmallThings|WoodCounters|Wood Counters|Timber15 Hauling10 Trade-16 Tools:Materials15|Observers record small deliveries from the timber camp.
TheKingdomOfSmallThings|PebbleBooks|Pebble Books|Quarrying15 Storage10 Growth-16 LowReserves:Repairs16|Stone crews keep track of pieces worth saving.
TheKingdomOfSmallThings|DailyThanks|Daily Thanks|Influence14 Happiness4 Research-16 FullMeals:Growth15|Households thank the workers behind the latest total.
TheKingdomOfSmallThings|LongCountLessons|Long Count Lessons|Research15 Training10 Industry-16 TeachingStaff:CivicBuilding15|Students follow the count towards ten thousand.
TheNationalWaitingRoom|TicketDispensers|Ticket Dispensers|CivicBuilding15 Industry10 Trade-16|Numbered tickets establish the order of service.|tickets|1|Installing a ticket dispenser
TheNationalWaitingRoom|PatientApplicants|Patient Applicants|Recovery15 Influence10 Storage-16 Milestone:Happiness5|The first served household confirms that waiting time matters.|served|After a waiting applicant is served
TheNationalWaitingRoom|PriorityRegisters|Priority Registers|Storage15 Research10 Materials-16 LowTrust:TaxDiscontent-15|Officials can demonstrate which request arrived first.
TheNationalWaitingRoom|WaitingRoomHosts|Waiting Room Hosts|Happiness4 Training10 Trade-16 Displaced:Recovery16|Attendants help newcomers understand the queue.
TheNationalWaitingRoom|CounterRepairs|Counter Repairs|Repairs14 Materials10 Research-16 Tools:CivicBuilding16|Crews keep all four seats available for use.
TheNationalWaitingRoom|EarlyArrivals|Early Arrivals|March15 Growth10 Storage-16 Early:Influence15|Distant households travel before the counter opens.
TheNationalWaitingRoom|DepartureNotices|Departure Notices|Research15 Hauling10 Trade-16 CommercialStaff:March15|Messengers identify applicants who no longer need service.
TheNationalWaitingRoom|SixDayReviews|Six Day Reviews|TaxDiscontent-13 Recovery10 Growth-16 HighTax:Influence16|A long wait triggers public scrutiny of an office.
TheRepublicOfSideQuests|FavourNotices|Favour Notices|Influence15 March10 Materials-16|Residents can publish a small request without taking on a contract.|board|1|Opening a notice board
TheRepublicOfSideQuests|AnsweredFavours|Answered Favours|Growth15 Recovery10 Trade-16 Milestone:Happiness5|A completed favour encourages residents to ask for help.|favours|After a resident receives help
TheRepublicOfSideQuests|RestVolunteers|Rest Volunteers|Recovery15 Training10 Industry-16 Veterans:March15|Volunteers cover duties for a tired neighbour.
TheRepublicOfSideQuests|MealHelpers|Meal Helpers|Food15 Hauling10 Trade-16 ShortMeals:Foraging16|Helpers bring local food to a hungry resident.
TheRepublicOfSideQuests|CompanionVisits|Companion Visits|Happiness4 Influence10 Storage-16 Displaced:Growth15|Volunteers keep new residents company while they settle.
TheRepublicOfSideQuests|NoticeRepairs|Notice Repairs|Repairs15 CivicBuilding10 Timber-16 Tools:Materials16|The board remains readable between busy days.
TheRepublicOfSideQuests|PersonalAssistance|Personal Assistance|TaxDiscontent-13 March10 Industry-16 LowTrust:Influence16|Officials handle a difficult appeal themselves.
TheRepublicOfSideQuests|HelperLessons|Helper Lessons|Training14 Research10 Hauling-16 TeachingStaff:Recovery15|Experienced volunteers explain when a neighbour needs rest.
TheMainCharacterRepublic|SpotlightRegistrars|Spotlight Registrars|Training15 Influence10 Growth-16|Two residents register their starting achievements before a contest.|stage|1|Opening the national stage
TheMainCharacterRepublic|ChronicleWinners|Chronicle Winners|Research15 Happiness4 March-16 Milestone:Influence16|The first winner earns a place in the national history.|wins|After a resident wins a title
TheMainCharacterRepublic|TradeDebuts|Trade Debuts|Industry15 Growth10 Storage-16 Tools:Training16|New workers gain recognition for their first trade.
TheMainCharacterRepublic|ServiceRecords|Service Records|Storage15 March10 Trade-16 Veterans:Influence16|Officers note the additional days each candidate served.
TheMainCharacterRepublic|JointCoaching|Joint Coaching|Recovery15 Training10 Hauling-16 FullMeals:Happiness5|Both candidates receive the same opportunity to rest.
TheMainCharacterRepublic|PublicDraws|Public Draws|TaxDiscontent-13 Research10 Growth-16 LowTrust:Influence15|Judges explain why a tie earns no title.
TheMainCharacterRepublic|RotatingPairs|Rotating Pairs|March15 Recovery10 Timber-16 Displaced:Training15|Residents arriving between rounds can join a later pairing.
TheMainCharacterRepublic|SpotlightLectures|Spotlight Lectures|CivicBuilding15 Research10 Industry-16 TeachingStaff:Influence15|Successful candidates describe how they improved.
TheTutorialNation|NationalGuides|National Guides|Training15 Research10 Storage-16|The guide introduces each development lesson in order.|guide|1|Enrolling with a guide
TheTutorialNation|ReviewedLessons|Reviewed Lessons|Influence15 Growth10 Industry-16 Milestone:Training15|A passed lesson opens a period of accelerated learning.|lessons|After a lesson is completed
TheTutorialNation|FirstHousingLesson|First Housing Lesson|Housebuilding15 Construction10 Timber-16 Early:Recovery16|Builders show new residents how to complete a home.
TheTutorialNation|FreshTimberLesson|Fresh Timber Lesson|Timber15 Materials10 Research-16 Tools:Hauling16|A working camp demonstrates the difference between output and stock.
TheTutorialNation|RoadPractice|Road Practice|Roadworks15 Training10 Trade-16 Early:March15|Students lay a short series of road segments.
TheTutorialNation|SchoolConstructionGroups|School Construction Groups|CivicBuilding15 Materials10 Growth-16 TeachingStaff:Research16|Residents contribute to the final practical exercise.
TheTutorialNation|HelpfulHints|Helpful Hints|Research15 Recovery10 Trade-16 LowTrust:Happiness5|The guide offers specific help when a group is stuck.
TheTutorialNation|GraduateDemonstrations|Graduate Demonstrations|Industry15 Influence10 Storage-16 IndustrialStaff:Training16|Makers show new classes what previous students achieved.
TheFinalBossEmpire|OppositionReviews|Opposition Reviews|Scouting15 Influence10 Growth-16|The ruler weighs current dominance against known grievances.|challenge|1|Facing the opposition
TheFinalBossEmpire|SurvivedConfrontations|Survived Confrontations|Training15 Recovery10 Storage-16 Milestone:Fortification16|A successful defence gives officers a practical example of readiness.|waves|After a confrontation is survived
TheFinalBossEmpire|PreparedMasonry|Prepared Masonry|Quarrying15 Fortification10 Trade-16 Tools:Repairs16|Masons keep stone available for rapid defensive work.
TheFinalBossEmpire|DominanceClaims|Dominance Claims|Influence15 Damage10 Trade-16 Mobilised:March15|A public challenge rallies supporters while straining commercial ties.
TheFinalBossEmpire|ReconciliationEnvoys|Reconciliation Envoys|Trade15 March10 Damage-16 LowTrust:Influence15|Delegates seek to calm a rival after a setback.
TheFinalBossEmpire|GrowingDefences|Growing Defences|TowerDamage15 Construction10 Harvest-16 Steel:Fortification16|Defenders improve strongpoints as the population grows.
TheFinalBossEmpire|ReadinessStores|Readiness Stores|Storage15 Hauling10 Research-16 LowReserves:Materials16|Crews retain essential supplies between confrontations.
TheFinalBossEmpire|OppositionLessons|Opposition Lessons|Research15 Training10 March-16 Veterans:Recovery16|Veterans discuss the cost of facing stronger opposition.
TheCompletelyNormalCountry|OrdinaryOfficeClerks|Ordinary Office Clerks|CivicBuilding15 Recovery10 Trade-16|The president assigns apparently routine incidents to an ordinary office.|routine|1|Opening an ordinary office
TheCompletelyNormalCountry|SatisfactoryExplanations|Satisfactory Explanations|Influence15 Research10 Materials-16 Milestone:Happiness5|The first sensible explanation reassures a puzzled household.|normal|After an incident is explained
TheCompletelyNormalCountry|SpareTuesdayTimetables|Spare Tuesday Timetables|Training16 March10 Trade-16 TeachingStaff:Research15|Officials revise class timetables when an extra Tuesday appears.
TheCompletelyNormalCountry|LunchtimeClockmakers|Lunchtime Clockmakers|Industry15 Repairs10 Timber-16 Tools:Food16|Clockmakers help the canteen restore sensible meal times.
TheCompletelyNormalCountry|ForwardingAddressForms|Forwarding Address Forms|Hauling15 Storage10 Growth-16 Displaced:Influence15|Clerks check why the capital has written to itself.
TheCompletelyNormalCountry|InvisibleMuseumTickets|Invisible Museum Tickets|Trade15 Happiness4 Research-16 CommercialStaff:Storage16|Ticket sellers compare reported attendance with actual receipts.
TheCompletelyNormalCountry|TomorrowCommittee|Tomorrow Committee|Research15 CivicBuilding10 March-16 LowTrust:TaxDiscontent-15|Delegates question whether tomorrow can chair today's meeting.
TheCompletelyNormalCountry|PerfectlyOrdinaryHolidays|Perfectly Ordinary Holidays|Recovery15 Growth10 Industry-16 FullMeals:Happiness5|Households take a day off while the office considers an unusual report.
""";
}
