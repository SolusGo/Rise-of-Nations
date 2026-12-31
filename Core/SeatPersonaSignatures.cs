namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterPersonaSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.TheGamer].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.TheUnderdog].PairBonus.Add(NationEffect.Growth, 0.11f);
        Governments[Government.TheRival].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.TheTeacher].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.TheInventor].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.TheHistorian].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.TheDreamer].PairBonus.Add(NationEffect.Construction, 0.11f);
        Governments[Government.TheSurvivor].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.TheJudge].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.TheDiplomat].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.ThePhilanthropist].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.TheGardener].PairBonus.Add(NationEffect.Harvest, 0.11f);
        Governments[Government.TheRevolutionary].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.TheNobody].PairBonus.Add(NationEffect.Happiness, 5f);
        ReadSignatureGroup(additions,PersonaSignatures);
    }

    private const string PersonaSignatures = """
TheGamer|CompetitionCalendars|Competition Calendars|Training14 Research12 Trade-14|The leader announces a sequence of competitive disciplines.|contest|1|Adopting a competition calendar
TheGamer|CompletedDisciplines|Completed Disciplines|Recovery15 Influence12 Industry-14 Milestone:Training16|Experience in one discipline guides preparation for the next.|disciplines|After a discipline is completed
TheGamer|VarietyPractice|Variety Practice|Research15 March12 Growth-14 TeachingStaff:Scouting15|Coaches compare tactics across unfamiliar events.
TheGamer|LocalTournamentRooms|Local Tournament Rooms|CivicBuilding15 Happiness4 Timber-14 FullMeals:Trade15|Clubs offer residents a place to watch each contest.
TheGamer|OvertimeBreaks|Overtime Breaks|Recovery15 Happiness4 Trade-14 Veterans:Training16|Experienced players insist on rest after long sessions.
TheGamer|PracticeEquipmentLoans|Practice Equipment Loans|Storage15 Materials12 Research-14 Tools:Repairs16|Competitors lend spare equipment to beginners.
TheGamer|DistrictFixtures|District Fixtures|March15 Influence12 Industry-14 LowTrust:Happiness5|The leader brings competitions to overlooked districts.
TheGamer|TeamRefreshments|Team Refreshments|Food15 Hauling12 Storage-14 ShortMeals:Foraging16|Hosts organise shared meals for visiting competitors.
TheUnderdog|ChallengeFunds|Challenge Funds|Influence15 Storage12 Trade-14|Supporters pool funds before the first difficult challenge.|challenge|1|Opening a challenge fund
TheUnderdog|UnexpectedWins|Unexpected Wins|Training15 Recovery12 March-14 Milestone:Happiness5|An upset gives less experienced teams a reason to persist.|upsets|After an upset is achieved
TheUnderdog|UnderdogWorkshops|Underdog Workshops|Industry15 Training12 Materials-14 LowReserves:Repairs15|Smaller workshops share ideas for competing with larger rivals.
TheUnderdog|HousingDrives|Housing Drives|Housebuilding15 Growth12 Timber-14 Displaced:Recovery16|Families help new arrivals settle before the next attempt.
TheUnderdog|MorningPractice|Morning Practice|March15 Training12 Food-14 Early:Scouting16|The leader trains before better supplied competitors arrive.
TheUnderdog|RivalAssessments|Rival Assessments|Research15 Influence12 Hauling-14 TeachingStaff:Training15|Tutors identify which disadvantage the team can address.
TheUnderdog|SupporterMarkets|Supporter Markets|Trade15 Happiness4 Materials-14 CommercialStaff:Growth15|Stalls open near the gathering of local supporters.
TheUnderdog|DeficitDiaries|Deficit Diaries|Storage14 Research12 Trade-14 LowTrust:TaxDiscontent-15|Residents can see how the challenge fund is being spent.
TheRival|RivalryRegisters|Rivalry Registers|Research15 Influence12 Growth-14|The leader records a rival's standing before announcing a contest.|rival|1|Opening the rivalry register
TheRival|ContestedHonours|Contested Honours|Training15 Happiness4 Trade-14 Milestone:Influence16|A completed challenge attracts renewed interest from both courts.|duels|After a challenge is completed
TheRival|ComparisonTours|Comparison Tours|March15 Scouting12 Industry-14 CommercialStaff:Trade15|Visitors compare local work with the rival's achievements.
TheRival|RivalMonuments|Rival Monuments|CivicBuilding15 Quarrying12 Food-14 Tools:Construction16|Masons record the challenges remembered by both communities.
TheRival|SecondAttemptFunds|Second Attempt Funds|Storage15 Recovery12 March-14 LowReserves:Materials15|Sponsors retain enough equipment for a rematch.
TheRival|RivalryCoaching|Rivalry Coaching|Training15 Research12 Hauling-14 Veterans:Recovery16|Experienced advisers help the leader review an earlier performance.
TheRival|PublicCongratulations|Public Congratulations|Influence15 Happiness4 Research-14 LowTrust:TaxDiscontent-15|Officials recognise good performances by the rival.
TheRival|SharedReceptions|Shared Receptions|Trade14 Food12 Storage-14 FullMeals:Influence16|Hosts receive delegations from both sides of the contest.
TheTeacher|TuitionAppointments|Tuition Appointments|Training14 Growth12 Trade-14|The teacher reserves regular lessons for a willing pupil.|lessons|1|Opening personal tuition
TheTeacher|PupilPortfolios|Pupil Portfolios|Research15 Storage12 March-14 Milestone:Influence16|A graduate's work gives other residents an example to follow.|alumni|After a pupil graduates
TheTeacher|EarlyLessons|Early Lessons|Training15 Happiness4 Materials-14 Early:Research15|The teacher welcomes beginners before permanent schools open.
TheTeacher|MentorLibraries|Mentor Libraries|Storage15 CivicBuilding12 Timber-14 TeachingStaff:Training16|Tutors retain useful examples from older classes.
TheTeacher|TravellingStudents|Travelling Students|March15 Recovery12 Growth-14 Displaced:Happiness5|Visiting pupils receive rest after a difficult journey.
TheTeacher|ClassroomRepairTests|Classroom Repair Tests|Industry15 Training12 Research-14 Tools:Repairs16|Students demonstrate their skill on actual workshop equipment.
TheTeacher|GraduateCouncillors|Graduate Councillors|Influence15 Research12 Storage-14 HighTrust:CivicBuilding16|Prominent graduates advise the next school council.
TheTeacher|MealScholarships|Meal Scholarships|Food15 Training12 Trade-14 ShortMeals:Recovery16|Supporters reserve meals for pupils with little household income.
TheInventor|PrototypeRooms|Prototype Rooms|Industry15 Research12 Growth-14|The inventor prepares separate space for unfinished designs.|workshop|1|Opening an invention workshop
TheInventor|PatentDrawings|Patent Drawings|Storage15 Training12 Hauling-14 Milestone:Industry16|A recorded invention provides apprentices with a usable pattern.|patents|After a patent is recorded
TheInventor|TestAssemblies|Test Assemblies|Repairs15 Materials12 Trade-14 Tools:Construction16|The inventor tests how replacements fit existing equipment.
TheInventor|SampleOrders|Sample Orders|Trade15 Industry12 Research-14 CommercialStaff:Hauling15|Merchants commission small demonstration batches.
TheInventor|WorkingModels|Working Models|Research15 Construction12 Timber-14 Steel:Repairs16|The workshop builds miniature versions before committing full materials.
TheInventor|InventorVisits|Inventor Visits|March15 Training12 Industry-14 TeachingStaff:Influence16|Students see an invention at work in a neighbouring settlement.
TheInventor|FailureNotebooks|Failure Notebooks|Research15 Recovery12 Materials-14 LowReserves:Repairs16|The leader records which parts survived an unsuccessful test.
TheInventor|OpenBenchNights|Open Bench Nights|Happiness4 CivicBuilding12 Growth-14 IndustrialStaff:Training16|Workers share their own solutions with the inventor.
TheHistorian|HistoryOffices|History Offices|Research14 Storage12 Industry-14|The historian organises the first set of campaign documents.|chronicle|1|Establishing a history office
TheHistorian|AuthenticatedRecords|Authenticated Records|Influence15 Training12 Timber-14 Milestone:Research16|An authenticated record gives later readers a reliable reference.|records|After a record is preserved
TheHistorian|WitnessVisits|Witness Visits|March15 Recovery12 Research-14 Veterans:Influence15|The historian travels to hear the accounts of former soldiers.
TheHistorian|EvidenceCabinets|Evidence Cabinets|Storage15 Repairs12 Materials-14 Tools:CivicBuilding16|Joiners build and maintain cases for original documents.
TheHistorian|RegionalAccounts|Regional Accounts|Scouting15 Research12 Trade-14 Early:Training15|Residents compare different memories of the same settlement.
TheHistorian|ReturningWitnesses|Returning Witnesses|Housebuilding15 Influence12 Food-14 Displaced:Recovery16|Hosts offer accommodation to people giving an account of displacement.
TheHistorian|RestoredDocuments|Restored Documents|Repairs15 Training12 March-14 TeachingStaff:Research15|Senior readers teach students to conserve damaged pages.
TheHistorian|PublicAnniversaries|Public Anniversaries|Happiness4 Influence12 Timber-14 LowTrust:TaxDiscontent-15|Residents question the official account of a past decision.
TheDreamer|VisionOffices|Vision Offices|Construction15 Research12 Storage-14|The leader records an ambition before conventional funding is ready.|vision|1|Opening a vision office
TheDreamer|FulfilledVisions|Fulfilled Visions|Influence15 Happiness4 Industry-14 Milestone:Construction15|A realised ambition reassures the sponsors of the next undertaking.|visions|After a vision is fulfilled
TheDreamer|EarlyMaterialGrants|Early Material Grants|Materials15 Hauling12 Trade-14 LowReserves:Repairs16|Teams reserve essential materials before undertaking additional work.
TheDreamer|FutureSchoolSites|Future School Sites|CivicBuilding15 Training12 Timber-14 TeachingStaff:Growth16|Teachers prepare a site where a future school could open.
TheDreamer|MarketModels|Market Models|Trade15 Research12 Growth-14 CommercialStaff:Influence15|Merchants display a model of the proposed marketplace.
TheDreamer|PrototypeMills|Prototype Mills|FarmBuilding15 Industry12 Storage-14 Tools:Harvest16|Growers test machinery before seeking a permanent building.
TheDreamer|VisionPatrons|Vision Patrons|TaxDiscontent-13 Influence12 Materials-14 LowTrust:Happiness5|Sponsors explain the risks of committing funds early.
TheDreamer|AmbitiousFoundations|Ambitious Foundations|Quarrying15 Construction12 March-14 Steel:Repairs16|Masons prepare a foundation suited to a larger project.
TheSurvivor|ResilienceCourses|Resilience Courses|Recovery15 Training12 Trade-14|The survivor prepares volunteers for several kinds of hardship.|endurance|1|Beginning a resilience course
TheSurvivor|RecordedRecoveries|Recorded Recoveries|Research14 Influence12 Food-14 Milestone:Recovery16|A crisis overcome gives instructors practical experience.|crises|After a crisis is overcome
TheSurvivor|LeanSeasonRoutes|Lean Season Routes|Foraging15 March12 Industry-14 ShortMeals:Food16|Teams identify places to gather food outside town.
TheSurvivor|TemporaryBedding|Temporary Bedding|Storage15 Housebuilding12 Growth-14 Displaced:Happiness5|Households keep spare bedding ready for emergency guests.
TheSurvivor|RebuildingPractice|Rebuilding Practice|Repairs15 Construction12 Research-14 Tools:Materials16|Residents practise restoring damaged structures.
TheSurvivor|CrisisListeners|Crisis Listeners|Influence15 Recovery12 Trade-14 LowTrust:TaxDiscontent-16|The survivor hears complaints before proposing the next exercise.
TheSurvivor|FieldPacks|Field Packs|Hauling15 Scouting12 Timber-14 Mobilised:March15|Travelling teams carry enough supplies for a long watch.
TheSurvivor|SurvivorStories|Survivor Stories|Training15 Happiness4 Industry-14 Veterans:Influence16|Veterans explain how they adapted to previous losses.
TheJudge|RulingRegisters|Ruling Registers|Storage15 Influence12 Growth-14|The judge assigns each decision a place in the public record.|court|1|Opening a rulings register
TheJudge|PublishedPrecedents|Published Precedents|Research15 Training12 Trade-14 Milestone:TaxDiscontent-15|A recorded ruling helps families anticipate the next decision.|precedents|After a precedent is set
TheJudge|TravellingAppealsBench|Travelling Appeals Bench|March15 CivicBuilding12 Industry-14 Displaced:Recovery16|The court visits residents unable to reach the capital.
TheJudge|WrittenAppeals|Written Appeals|TaxDiscontent-13 Research12 Hauling-14 HighTax:Influence15|Households can cite previous decisions in a dispute about charges.
TheJudge|LegalTutors|Legal Tutors|Training15 Influence12 Materials-14 TeachingStaff:Research16|Students compare the reasons for different verdicts.
TheJudge|CourtAttendants|Court Attendants|Recovery15 Happiness4 Growth-14 LowTrust:Influence16|Attendants help unfamiliar visitors present their concerns.
TheJudge|TradePrecedents|Trade Precedents|Trade15 Storage12 Research-14 CommercialStaff:Hauling16|Merchants adapt delivery terms to earlier rulings.
TheJudge|RestitutionWork|Restitution Work|Repairs15 Materials12 March-14 Tools:Housebuilding15|Crews repair property after claims are resolved.
TheDiplomat|CongressHosts|Congress Hosts|Influence15 Trade12 Timber-14|Host offices arrange rooms for multiple delegations.|congress|1|Opening a joint congress
TheDiplomat|SummitPapers|Summit Papers|Storage15 Research12 March-14 Milestone:Influence16|A completed summit leaves shared terms for future negotiations.|summits|After a summit succeeds
TheDiplomat|InterpreterClasses|Interpreter Classes|Training15 Research12 Food-14 TeachingStaff:Happiness5|Students practise presenting proposals to foreign delegates.
TheDiplomat|GuestResidences|Guest Residences|Housebuilding15 Recovery12 Materials-14 Displaced:Growth15|Hosts keep spare rooms for delegations travelling long distances.
TheDiplomat|CongressRoutes|Congress Routes|Roadworks15 March12 Timber-14 CommercialStaff:Hauling15|Crews improve access to the joint meeting place.
TheDiplomat|PublicCompromises|Public Compromises|TaxDiscontent-13 Happiness4 Scouting-14 LowTrust:Influence16|Representatives explain the concessions made at a summit.
TheDiplomat|TableProvisions|Table Provisions|Food14 Storage12 Trade-14 FullMeals:Recovery15|Suppliers prepare meals for delegates from several nations.
TheDiplomat|SharedProtocols|Shared Protocols|CivicBuilding15 Training12 Growth-14 HighTrust:Trade16|Officials agree on procedures for later delegations.
ThePhilanthropist|CharitableTrustees|Charitable Trustees|Influence15 Storage12 Research-14|Trustees keep the leader's gifts distinct from national funds.|cause|1|Establishing a public trust
ThePhilanthropist|DeliveredGifts|Delivered Gifts|Hauling15 Recovery12 Industry-14 Milestone:Happiness5|A delivered gift shows donors how their contribution was used.|gifts|After a gift is delivered
ThePhilanthropist|GivingCircles|Giving Circles|Happiness4 Trade12 Storage-14 FullMeals:Growth15|Households arrange voluntary collections after the harvest.
ThePhilanthropist|HousingBenefactors|Housing Benefactors|Housebuilding15 Materials12 Trade-14 Displaced:Influence16|Sponsors furnish rooms for families between homes.
ThePhilanthropist|SupplyPledges|Supply Pledges|Storage15 Food12 Industry-14 ShortMeals:Hauling16|Donors reserve provisions for lean periods.
ThePhilanthropist|VoluntaryLedgers|Voluntary Ledgers|Research15 Influence12 March-14 LowTrust:TaxDiscontent-15|Residents can review the purpose of each donation.
ThePhilanthropist|TrainingGifts|Training Gifts|Training15 Recovery12 Growth-14 TeachingStaff:Research16|Benefactors support students who need time away from paid work.
ThePhilanthropist|RepairEndowments|Repair Endowments|Repairs15 CivicBuilding12 Trade-14 Tools:Materials16|The fund keeps donated facilities in working order.
TheGardener|PublicGardenPlans|Public Garden Plans|FarmBuilding15 Influence12 March-14|The gardener selects ground for a public planting.|grounds|1|Establishing public gardens
TheGardener|LinkedGardens|Linked Gardens|Harvest15 Growth12 Materials-14 Milestone:Happiness5|A finished garden gives residents a new place to meet.|gardens|After a garden is completed
TheGardener|OrchardWalks|Orchard Walks|Roadworks15 Food12 Timber-14 Early:Foraging16|Paths join orchards to the nearest homes.
TheGardener|NurseryApprentices|Nursery Apprentices|Training15 Harvest12 Trade-14 TeachingStaff:FarmBuilding15|Young growers learn to care for seedlings.
TheGardener|SharedToolRacks|Shared Tool Racks|Storage15 Repairs12 Growth-14 Tools:Harvest16|Visitors return tools to a shared rack after tending their plots.
TheGardener|GardenBenches|Garden Benches|Recovery15 Happiness4 Timber-14 Displaced:Growth16|Residents leave room for new neighbours to rest.
TheGardener|ProduceExchanges|Produce Exchanges|Trade15 Hauling12 Research-14 Surplus:Food15|Growers swap produce between connected districts.
TheGardener|RainGardenBeds|Rain Garden Beds|FarmBuilding15 Materials12 Storage-14 ShortMeals:Harvest16|Planting beds retain water close to household crops.
TheRevolutionary|ReformCharters|Reform Charters|Influence15 Research12 Timber-14|The leader publishes the aims of the first reform phase.|reform|1|Adopting a reform charter
TheRevolutionary|CompletedPhases|Completed Phases|Training15 CivicBuilding12 Research-14 Milestone:Influence16|An adopted phase gives officials experience with transition.|phases|After a phase is completed
TheRevolutionary|LocalSupportTeams|Local Support Teams|March15 Recovery12 Trade-14 LowTrust:Happiness5|Representatives visit districts where support has weakened.
TheRevolutionary|PublicDefenceOfCosts|Public Defence of Costs|TaxDiscontent-13 Training12 Storage-14 HighTax:Influence16|Speakers explain the charges needed to continue reform.
TheRevolutionary|HouseholdAssemblies|Household Assemblies|CivicBuilding15 Growth12 Industry-14 Displaced:Housebuilding16|Families participate in debates over district services.
TheRevolutionary|ReformLetters|Reform Letters|Storage15 Influence12 Trade-14 TeachingStaff:Research15|Readers compare letters sent from different communities.
TheRevolutionary|WorkshopConsultations|Workshop Consultations|Industry15 Research12 Hauling-14 IndustrialStaff:Training16|Makers identify practical changes that workers can support.
TheRevolutionary|TransitionSupplies|Transition Supplies|Materials15 Storage12 Growth-14 LowReserves:Hauling16|Planners reserve essential supplies between phases.
TheNobody|PersonalNotebooks|Personal Notebooks|Research14 Training12 Storage-14|An unknown resident begins a record of modest achievements.|memoir|1|Opening a personal record
TheNobody|PublicRecognition|Public Recognition|Influence15 Recovery12 Research-14 Milestone:Happiness5|A documented achievement gives the community a story to celebrate.|achievements|After an achievement is recorded
TheNobody|FirstEmployment|First Employment|Industry15 Growth12 Trade-14 Tools:Training16|A local maker offers a first opportunity to learn a trade.
TheNobody|OldNeighbours|Old Neighbours|Housebuilding15 Happiness4 Materials-14 Displaced:Recovery16|Former neighbours help the newcomer establish a home.
TheNobody|FirstJourneys|First Journeys|March15 Scouting12 Timber-14 Early:Foraging16|An unfamiliar route becomes the subject of the next account.
TheNobody|UnexpectedPatrons|Unexpected Patrons|Trade15 Influence12 Growth-14 CommercialStaff:Hauling15|A merchant supports the resident's first public contribution.
TheNobody|OrdinaryLessons|Ordinary Lessons|Training15 CivicBuilding12 March-14 TeachingStaff:Research16|Teachers show how everyday skills can lead to larger responsibilities.
TheNobody|RememberedBeginnings|Remembered Beginnings|Recovery15 Storage12 Industry-14 LowTrust:Influence15|The leader returns to the household that helped at the beginning.
""";
}
