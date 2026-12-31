namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterDystopiaSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.MinistryRepublic].PairBonus.Add(NationEffect.CivicBuilding, 0.12f);
        Governments[Government.EndlessBureaucracy].PairBonus.Add(NationEffect.Storage, 0.11f);
        Governments[Government.CorporateMegacity].PairBonus.Add(NationEffect.Industry, 0.12f);
        Governments[Government.AlgorithmicState].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.RationCardRepublic].PairBonus.Add(NationEffect.Food, 0.12f);
        Governments[Government.ConcreteCommonwealth].PairBonus.Add(NationEffect.Housebuilding, 0.12f);
        Governments[Government.PerpetualEmergencyState].PairBonus.Add(NationEffect.March, 0.11f);
        Governments[Government.MinistryOfHappiness].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.ScheduledSociety].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.MeritRankingState].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.VerticalCity].PairBonus.Add(NationEffect.Housebuilding, 0.11f);
        Governments[Government.ConsumptionRepublic].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.DebtSociety].PairBonus.Add(NationEffect.Trade, 0.11f);
        Governments[Government.MechanicalBureaucracy].PairBonus.Add(NationEffect.CivicBuilding, 0.11f);
        Governments[Government.ThePerfectPlan].PairBonus.Add(NationEffect.Construction, 0.12f);
        ReadSignatureGroup(additions,DystopiaSignatures);
    }

    private const string DystopiaSignatures = """
MinistryRepublic|DepartmentHeads|Department Heads|CivicBuilding17 Influence13 Trade-17|Ministers negotiate access to offices before the first allocation of staff.|departments|1|Establishing departments
MinistryRepublic|SettledBudgets|Settled Budgets|Storage17 Industry12 Growth-17 Milestone:TaxDiscontent-15|A settled budget gives residents an account of what each ministry spends.|budgets|After a budget is completed
MinistryRepublic|RivalBriefings|Rival Briefings|Research17 Training12 Influence-17 TeachingStaff:CivicBuilding15|Advisers test one ministry's claims against another's evidence.
MinistryRepublic|JointMaterialsOffice|Joint Materials Office|Materials18 Hauling10 Research-16 LowReserves:Repairs16|Officials agree on a common supply list when stocks fall.
MinistryRepublic|DepartmentTransfers|Department Transfers|March17 Training12 Growth-17 LowTrust:Influence15|Districts exchange officials when one ministry loses local support.
MinistryRepublic|MinistryWorkshops|Ministry Workshops|Industry17 Repairs11 Trade-17 Tools:Materials16|Each department reserves time at a common repair yard.
MinistryRepublic|EmergencyEstimates|Emergency Estimates|Recovery17 Food12 Research-17 ShortMeals:Hauling16|Officers suspend regular reviews to resolve urgent requests for food.
MinistryRepublic|MinisterialHousing|Ministerial Housing|Housebuilding17 Growth12 Industry-16 CapitalLost:CivicBuilding15|Transferred officers receive rooms near their new posts.
EndlessBureaucracy|IntakeClerks|Intake Clerks|Storage17 Training12 Growth-17|Clerks assign each request a place in the register before review.|desk|1|Registering the first desk
EndlessBureaucracy|ClearedFiles|Cleared Files|Research17 Industry11 March-17 Milestone:Recovery16|A resolved case gives staff a precedent for reducing waiting times.|cleared|After a case is cleared
EndlessBureaucracy|ParallelPaperLedgers|Parallel Paper Ledgers|Storage18 Research10 Materials-17 Tools:Industry15|Copying equipment preserves records even when a desk loses its papers.
EndlessBureaucracy|CounterRotations|Counter Rotations|Training17 Recovery12 Influence-16 LowTrust:Happiness5|Officials exchange duties before fatigue worsens service at the counter.
EndlessBureaucracy|PermitCouriers|Permit Couriers|March18 Hauling10 Trade-17 CommercialStaff:Influence15|Couriers carry decisions between offices so applicants can remain at work.
EndlessBureaucracy|OverflowAnnexes|Overflow Annexes|CivicBuilding17 Construction11 Timber-16 Late:Storage16|Extra offices make room for documents awaiting review.
EndlessBureaucracy|AppealsWindows|Appeals Windows|TaxDiscontent-15 Happiness4 Industry-17 HighTax:Influence16|Residents may challenge charges during limited public hours.
EndlessBureaucracy|PaperConservation|Paper Conservation|Materials17 Repairs12 Research-17 LowReserves:Storage16|Clerks restore worn bindings and reuse folders when supplies are scarce.
CorporateMegacity|CorporateLandOffices|Corporate Land Offices|Construction17 Trade12 Happiness-5|Company representatives arrange site access before development begins.|tower|2|Approving corporate development
CorporateMegacity|OccupiedTowers|Occupied Towers|Industry17 Growth12 Hauling-17 Milestone:Trade16|A completed project creates a new concentration of potential customers.|projects|After a project is completed
CorporateMegacity|ExecutiveFloors|Executive Floors|Influence17 Research12 Housebuilding-17 CommercialStaff:Trade16|Senior staff occupy upper floors once intended for household use.
CorporateMegacity|WorkerShuttles|Worker Shuttles|March17 Hauling12 Materials-17 Fuel:Recovery16|Company transport cuts the journey from crowded districts to work.
CorporateMegacity|SharedServiceLifts|Shared Service Lifts|Hauling18 Repairs11 Industry-17 Tools:Storage16|Repair crews keep service lifts available for deliveries between floors.
CorporateMegacity|RentPanels|Rent Panels|TaxDiscontent-15 Happiness4 Trade-17 LowTrust:Influence16|Residents may dispute rising charges before a company panel.
CorporateMegacity|CompanyTenements|Company Tenements|Housebuilding18 Growth11 Happiness-5 Displaced:Recovery16|Dormitories house arriving workers at the cost of private space.
CorporateMegacity|RetailConcessions|Retail Concessions|Trade18 Storage10 Industry-17 Surplus:Food15|Companies reserve trading space for shops willing to serve dense districts.
AlgorithmicState|ModelTrainers|Model Trainers|Research17 Training12 Trade-17|Advisers select representative examples before evaluating a policy model.|model|1|Training a policy model
AlgorithmicState|ForecastRecords|Forecast Records|Storage17 Scouting12 Influence-16 Milestone:Research17|A confirmed forecast gives reviewers a comparison for the next prediction.|forecasts|After a forecast is confirmed
AlgorithmicState|ExceptionReports|Exception Reports|Influence17 Recovery11 Industry-16 LowTrust:Happiness5|Residents flag decisions that overlooked their circumstances.
AlgorithmicState|InputReviews|Input Reviews|Research18 Training10 March-17 TeachingStaff:Influence15|Teachers show reviewers how incomplete records can distort a recommendation.
AlgorithmicState|ForemanOverrides|Foreman Overrides|Repairs17 Materials12 Research-16 Tools:Industry16|Foremen keep familiar equipment ready when model advice proves unsuitable.
AlgorithmicState|ProjectedDeliveries|Projected Deliveries|Hauling17 Trade12 Happiness-5 CommercialStaff:Storage16|Predicted demand directs delivery schedules before residents place their requests.
AlgorithmicState|PolicyTrials|Policy Trials|CivicBuilding17 Research11 Trade-17 Early:Construction15|The first districts host limited trials of unfamiliar policy recommendations.
AlgorithmicState|ForecastRations|Forecast Rations|Food17 Storage12 Influence-17 ShortMeals:TaxDiscontent-14|Officers reserve food against expected shortages and explain changes in allocation.
RationCardRepublic|EntitlementPrinters|Entitlement Printers|Storage17 Industry12 Timber-17|Printing offices prepare the first set of household ration cards.|cards|1|Issuing ration cards
RationCardRepublic|RedeemedStubs|Redeemed Stubs|Research16 Food13 Trade-17 Milestone:Hauling16|Returned cards help carriers identify the busiest collection points.|redemptions|After a ration card is redeemed
RationCardRepublic|CollectionQueues|Collection Queues|Training17 Hauling11 Happiness-5 ShortMeals:Recovery16|Stewards organise queues and help residents unable to stand for long.
RationCardRepublic|ReplacementBooks|Replacement Books|Storage18 Training11 Materials-17 Displaced:Influence16|Officials replace lost cards for households that have moved.
RationCardRepublic|SharedRationKitchens|Shared Ration Kitchens|Food17 Recovery12 Growth-17 LowReserves:Foraging15|Residents combine small allocations into meals for several households.
RationCardRepublic|EntitlementAppeals|Entitlement Appeals|TaxDiscontent-15 Happiness4 Hauling-17 LowTrust:Influence16|A review office hears complaints about missing or reduced allowances.
RationCardRepublic|ReservedDeliveryCarts|Reserved Delivery Carts|Hauling18 March11 Trade-17 Tools:Repairs15|Dedicated carts move essential goods before taking commercial orders.
RationCardRepublic|ExtraShiftVouchers|Extra Shift Vouchers|Industry17 Food12 Happiness-5 Mobilised:Training16|Long shifts qualify workers for additional meals at the distribution centre.
ConcreteCommonwealth|DensitySurveyTeams|Density Survey Teams|Construction17 Housebuilding12 Scouting-17|Planners compare available land with the number of households waiting for rooms.|plan|1|Approving a density plan
ConcreteCommonwealth|CompletedBlocks|Completed Blocks|Growth17 CivicBuilding11 Timber-17 Milestone:Hauling16|An occupied block lets carriers combine deliveries to nearby homes.|blocks|After a block is completed
ConcreteCommonwealth|StandardSlabs|Standard Slabs|Quarrying18 Materials11 Research-16 Steel:Construction15|Builders agree on a narrow range of sizes for structural panels.
ConcreteCommonwealth|SharedStairwells|Shared Stairwells|Housebuilding18 March10 Happiness-5 Tools:Repairs15|Multiple households share an entrance to leave more space for rooms.
ConcreteCommonwealth|ServiceCourtyards|Service Courtyards|Recovery17 Storage12 Construction-17 ShortMeals:Food16|Service courtyards keep space for food and rest between crowded blocks.
ConcreteCommonwealth|TransitGalleries|Transit Galleries|Roadworks17 Hauling12 Timber-17 CommercialStaff:Trade15|Covered passages link stores and homes across large developments.
ConcreteCommonwealth|BlockCouncils|Block Councils|Influence17 Happiness4 Industry-17 LowTrust:TaxDiscontent-15|Residents organise a common response to noise and maintenance charges.
ConcreteCommonwealth|VentilationCrews|Ventilation Crews|Repairs18 Recovery11 Industry-16 Fuel:Growth14|Crews maintain shared air passages in heavily occupied blocks.
PerpetualEmergencyState|EmergencyOrders|Emergency Orders|March17 Influence12 Happiness-5|Officers give public notices priority over ordinary business.|order|1|Declaring emergency powers
PerpetualEmergencyState|ReviewedTerms|Reviewed Terms|Research17 Training12 Trade-16 Milestone:TaxDiscontent-15|The first completed term provides evidence for questioning emergency expenses.|terms|After a term is completed
PerpetualEmergencyState|ReserveCrews|Reserve Crews|Hauling17 Repairs12 Harvest-17 Mobilised:Recovery15|Emergency crews replace workers called away from essential services.
PerpetualEmergencyState|EmergencyKitchens|Emergency Kitchens|Food17 Hauling12 Industry-17 ShortMeals:Foraging16|Stores supply public kitchens before ordinary workshop deliveries.
PerpetualEmergencyState|RenewalSpeakers|Renewal Speakers|Influence18 Training10 Research-16 LowTrust:Happiness5|Speakers answer residents' questions before officials request another term.
PerpetualEmergencyState|StandbyHousing|Standby Housing|Housebuilding17 Recovery11 Trade-17 Displaced:Growth16|Officials keep rooms available for families awaiting new assignments.
PerpetualEmergencyState|DutyRotations|Duty Rotations|Training17 Recovery12 Damage-16 Veterans:March16|Veterans organise rest between repeated periods of emergency duty.
PerpetualEmergencyState|TemporaryStrongpoints|Temporary Strongpoints|Fortification17 Construction11 Industry-17 CapitalLost:Influence15|Builders reinforce substitute offices before the council decides where to remain.
MinistryOfHappiness|PollingOfficers|Polling Officers|Research17 March12 Influence-17|Field officers visit residents missing from the ministry's ordinary surveys.|poll|1|Commissioning a poll
MinistryOfHappiness|VerifiedReturns|Verified Returns|Storage17 Training12 Trade-17 Milestone:Happiness5|A completed audit gives officials a basis for responding to overlooked complaints.|audits|After an audit is completed
MinistryOfHappiness|ConfidentialReplies|Confidential Replies|Influence17 Happiness4 Trade-17 LowTrust:Research16|Residents may describe conditions without giving their names in public.
MinistryOfHappiness|HouseholdEvidence|Household Evidence|Food17 Research12 Materials-17 ShortMeals:Recovery16|Inspectors compare reported satisfaction with the meals households actually receive.
MinistryOfHappiness|WorkplaceSamples|Workplace Samples|Industry17 Training12 Research-16 IndustrialStaff:Happiness5|Workshops reserve time for reviewing complaints at the end of each shift.
MinistryOfHappiness|PublicCorrections|Public Corrections|TaxDiscontent-15 Influence12 March-17 HighTax:Research16|The ministry publishes corrected figures after residents challenge the original account.
MinistryOfHappiness|FieldVisits|Field Visits|Scouting17 Recovery12 Trade-17 Displaced:Housebuilding16|Inspectors visit temporary accommodation before certifying local conditions.
MinistryOfHappiness|SurveyClassrooms|Survey Classrooms|CivicBuilding17 Research12 Trade-16 TeachingStaff:Training16|Students practise identifying groups that an official sample may overlook.
ScheduledSociety|ScheduleEditors|Schedule Editors|Industry17 Training12 Influence-17|Clerks coordinate the first timetable across households and workplaces.|roster|1|Setting a schedule
ScheduledSociety|ShiftRecords|Shift Records|Storage17 Research12 Growth-17 Milestone:Hauling16|A completed shift reveals where deliveries can be timed more closely.|shifts|After a shift is completed
ScheduledSociety|FixedMealHours|Fixed Meal Hours|Food17 Hauling12 Happiness-5 ShortMeals:Recovery16|Shared meal periods simplify deliveries but leave little choice for late arrivals.
ScheduledSociety|ScheduledRestIntervals|Scheduled Rest Intervals|Recovery18 March11 Trade-17 Mobilised:Training16|Scheduled breaks help workers sustain long periods of duty.
ScheduledSociety|AppealDays|Appeal Days|TaxDiscontent-15 Happiness4 March-17 LowTrust:Influence16|Residents can request changes to duties that interfere with family care.
ScheduledSociety|WorkshopBells|Workshop Bells|Industry17 Repairs12 Research-17 Tools:Materials15|Bells mark the times for equipment maintenance and material changes.
ScheduledSociety|StaggeredJourneys|Staggered Journeys|March17 Roadworks12 Trade-17 CommercialStaff:Hauling16|Carriers and workers use the same streets at different hours.
ScheduledSociety|StudyAllocations|Study Allocations|Training18 Research11 Industry-17 TeachingStaff:Happiness5|Each timetable reserves a short period for supervised learning.
MeritRankingState|RankingAssessors|Ranking Assessors|Research17 Training12 Happiness-5|Officials agree on which skills carry weight in the first national rankings.|rank|1|Opening the rankings
MeritRankingState|PromotionPanels|Promotion Panels|Influence17 Industry11 Growth-17 Milestone:Training16|The first promotion gives candidates a practical example of recognised skill.|promotions|After a promotion is confirmed
MeritRankingState|SecondExamination|Second Examination|Training17 Recovery12 Trade-16 LowTrust:Happiness5|Candidates can repeat a test after illness or family disruption.
MeritRankingState|WorkshopScores|Workshop Scores|Industry18 Materials10 Research-17 IndustrialStaff:Repairs15|Makers receive credit for careful use of materials as well as output.
MeritRankingState|FieldDistinctions|Field Distinctions|Scouting17 March12 Harvest-17 Veterans:Influence16|Assessors record the journeys and observations of experienced field officers.
MeritRankingState|PublicBenchmarks|Public Benchmarks|TaxDiscontent-15 Research11 Growth-17 HighTax:Influence16|The ranking board explains which privileges are funded by household charges.
MeritRankingState|OpenPracticeHalls|Open Practice Halls|CivicBuilding17 Training12 Industry-16 TeachingStaff:Research15|Tutors make practice space available to residents below the current threshold.
MeritRankingState|MeritLodgings|Merit Lodgings|Housebuilding17 Recovery11 Happiness-5 Displaced:Growth16|The highest ranked applicants receive spare accommodation close to work.
VerticalCity|FoundationEngineers|Foundation Engineers|Quarrying17 Research12 Trade-17|Engineers examine the ground before approving a tall residential frame.|foundation|2|Ordering a foundation study
VerticalCity|FinishedTiers|Finished Tiers|Housebuilding17 Growth12 Hauling-17 Milestone:Influence16|A completed tier gives planners an occupied example to show prospective residents.|tiers|After a tier is completed
VerticalCity|CounterweightTeams|Counterweight Teams|Hauling18 Training11 Industry-17 Tools:Repairs16|Trained crews manage heavy deliveries between floors.
VerticalCity|FrameReserves|Frame Reserves|Storage17 IronMining12 Trade-17 Steel:Construction16|Builders keep structural metal available for repairs to existing levels.
VerticalCity|UpperKitchens|Upper Kitchens|Food17 Storage12 Materials-17 ShortMeals:Recovery16|Residents keep common supplies above ground level to shorten collection trips.
VerticalCity|SharedLandings|Shared Landings|Recovery17 Happiness5 Housebuilding-17 Displaced:Influence15|A section of each level is reserved for residents waiting for permanent rooms.
VerticalCity|HighWindowCrews|High Window Crews|Repairs18 March10 Trade-17 Veterans:Training15|Experienced crews show new workers how to service exposed upper floors.
VerticalCity|ServiceChargesBoard|Service Charges Board|TaxDiscontent-15 Influence11 Research-17 LowTrust:Happiness5|Residents review charges for common lifts and public floors.
ConsumptionRepublic|ShopRegistrars|Shop Registrars|Trade17 Storage12 Research-17|Retailers register the goods they plan to supply before the market opens.|market|1|Establishing a consumer market
ConsumptionRepublic|FirstSalesRecords|First Sales Records|Industry17 Hauling12 Growth-17 Milestone:Trade16|A completed sale gives local suppliers a measure of demand.|sales|After a sale is made
ConsumptionRepublic|ShowroomStreets|Showroom Streets|Roadworks17 Influence12 Materials-17 CommercialStaff:Trade16|Merchants contribute to public streets with space for displaying goods.
ConsumptionRepublic|RapidTurnover|Rapid Turnover|Hauling18 Industry11 Storage-17 Surplus:Growth15|Retailers clear old stock quickly to make space for new collections.
ConsumptionRepublic|RepairConcessions|Repair Concessions|Repairs17 Trade12 Industry-17 Tools:Materials15|Shops offer maintenance when customers cannot justify a replacement.
ConsumptionRepublic|DemandSurveys|Demand Surveys|Research17 March12 Trade-16 LowTrust:TaxDiscontent-15|Interviewers ask families which purchases feel necessary to maintain their standing.
ConsumptionRepublic|PublicSamples|Public Samples|Happiness5 Food12 Storage-17 FullMeals:Influence16|Shopkeepers share samples of new foods when ordinary supplies are secure.
ConsumptionRepublic|PackagingYards|Packaging Yards|Industry17 Timber12 Research-17 IndustrialStaff:Hauling15|Local workshops make standard packaging to move purchases between districts.
DebtSociety|CreditApplications|Credit Applications|Research17 Trade12 Happiness-5|Officers compare expected earnings with the cost of household borrowing.|credit|1|Opening household credit
DebtSociety|SettledAccounts|Settled Accounts|Storage17 Influence12 Growth-17 Milestone:Recovery16|A completed settlement gives advisers a practical guide to managing later cases.|settlements|After an account is settled
DebtSociety|RepaymentCalendars|Repayment Calendars|Training17 Trade12 March-17 CommercialStaff:Research15|Local agents explain how payment dates fit seasonal incomes.
DebtSociety|EmergencyRenegotiation|Emergency Renegotiation|TaxDiscontent-15 Recovery11 Trade-17 ShortMeals:Happiness5|Families can seek revised terms when food needs take priority.
DebtSociety|SharedHouseholdBooks|Shared Household Books|Storage17 Research12 Hauling-17 TeachingStaff:Training16|Tutors help relatives compare obligations before accepting another expense.
DebtSociety|HousingGuarantees|Housing Guarantees|Housebuilding17 Growth12 Trade-17 Displaced:Recovery16|Hosts stand behind households seeking rooms after an unexpected move.
DebtSociety|DebtReviewDays|Debt Review Days|Influence18 Happiness4 Industry-16 LowTrust:TaxDiscontent-16|Officers hear complaints about household terms during public review days.
DebtSociety|RepairedAssets|Repaired Assets|Repairs18 Materials11 Growth-17 Tools:Industry16|Households extend the life of working equipment before borrowing for replacements.
MechanicalBureaucracy|CaseIntakeDesigners|Case Intake Designers|CivicBuilding17 Research12 Growth-16|Clerks arrange common requests into categories that can be handled automatically.|intake|1|Opening automatic intake
MechanicalBureaucracy|CompletedExceptions|Completed Exceptions|Training17 Recovery12 March-17 Milestone:Influence16|A resolved exception gives staff a precedent for cases outside ordinary procedure.|cases|After a case is resolved
MechanicalBureaucracy|ManualServiceDesks|Manual Service Desks|Happiness5 Influence12 Industry-17 LowTrust:TaxDiscontent-15|Residents may speak directly to an official when automatic service fails.
MechanicalBureaucracy|RecordSortingRooms|Record Sorting Rooms|Storage18 Industry11 Timber-17 Tools:Research15|Staff maintain sorting equipment and a reserve of forms for unusual applications.
MechanicalBureaucracy|MobileReviewTeams|Mobile Review Teams|March17 Training12 Storage-17 Displaced:Recovery16|Travelling officers help households without their original records.
MechanicalBureaucracy|PriorityFoodCases|Priority Food Cases|Food17 Hauling11 Trade-17 ShortMeals:Influence16|Officials review essential supply requests before routine applications.
MechanicalBureaucracy|ServiceMechanics|Service Mechanics|Repairs18 Training10 Trade-17 IndustrialStaff:Materials15|Engineers teach clerks how to keep worn equipment working between visits.
MechanicalBureaucracy|ProcessingAudits|Processing Audits|Research17 TaxDiscontent-12 Industry-17 TeachingStaff:Influence16|Independent readers compare decisions made on similar applications.
ThePerfectPlan|PlanPublishers|Plan Publishers|Influence17 Construction12 Research-17|Officials distribute the approved sequence of work to district supervisors.|plan|1|Publishing the plan
ThePerfectPlan|FinalCompletions|Final Completions|Training17 Industry12 March-17 Milestone:Influence16|A completed plan gives the council evidence for its next public commitment.|plans|After a plan is completed
ThePerfectPlan|ReservedInputs|Reserved Inputs|Storage18 Materials10 Growth-17 LowReserves:Hauling16|Supplies remain set aside until the timetable calls for their release.
ThePerfectPlan|ConstructionSequences|Construction Sequences|Construction17 Quarrying12 Trade-17 Tools:Repairs15|Building teams collect stone in the order required by the approved stages.
ThePerfectPlan|DeadlineRelief|Deadline Relief|Recovery18 Happiness5 Industry-16 LowTrust:TaxDiscontent-15|Supervisors set aside time to hear concerns when work falls behind.
ThePerfectPlan|FixedDeliveryWindows|Fixed Delivery Windows|Hauling17 March12 Storage-17 CommercialStaff:Trade16|Carriers receive a fixed time to unload each part of the next stage.
ThePerfectPlan|OfficialRevisions|Official Revisions|Research17 CivicBuilding12 Influence-17 CapitalLost:Recovery15|Clerks document the work needed to resume a plan after a change of capital.
ThePerfectPlan|ContingencyTeams|Contingency Teams|Repairs18 Hauling10 Training-17 Veterans:Construction16|Experienced workers address disruptions before they can delay later projects.
""";
}
