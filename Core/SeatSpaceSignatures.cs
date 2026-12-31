namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterSpaceSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.MachineIntelligence].PairBonus.Add(NationEffect.Industry, 0.12f);
        Governments[Government.HiveMind].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.GalacticFederation].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.PlanetaryDirectorate].PairBonus.Add(NationEffect.CivicBuilding, 0.11f);
        Governments[Government.GenerationShip].PairBonus.Add(NationEffect.Growth, 0.11f);
        Governments[Government.TerraformingAuthority].PairBonus.Add(NationEffect.FarmBuilding, 0.11f);
        Governments[Government.OrbitalRepublic].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.StellarMonarchy].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.QuantumCouncil].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.SyntheticCommonwealth].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.NanotechnologyCooperative].PairBonus.Add(NationEffect.Industry, 0.12f);
        Governments[Government.InterstellarTradingLeague].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.GalacticEmpire].PairBonus.Add(NationEffect.Influence, 0.12f);
        ReadSignatureGroup(additions,SpaceSignatures);
    }

    private const string SpaceSignatures = """
CyberneticRepublic|AugmentationAdvisers|Augmentation Advisers|Research17 Training12 March-16|Advisers explain the care required before volunteers join the programme.|programme|1|Proposing an augmentation programme
CyberneticRepublic|UpgradeHistories|Upgrade Histories|Storage17 Recovery12 Trade-16 Milestone:Repairs16|The first completed upgrade gives technicians a record of useful maintenance.|upgrades|After an upgrade is completed
CyberneticRepublic|VoluntaryRefits|Voluntary Refits|Repairs17 Training12 Materials-17 Tools:Industry16|Participants choose appointments for adjusting worn fittings.
CyberneticRepublic|CareIntervals|Care Intervals|Recovery18 Happiness4 Industry-16 LowTrust:Influence15|Volunteers can request extra time for care between shifts.
SpaceAgency|LaunchPlanners|Launch Planners|Research17 Scouting12 Materials-17|Specialists divide exploration into stages before opening the programme.|launch|2|Opening a launch programme
SpaceAgency|MissionReturns|Mission Returns|Training17 Influence12 Timber-17 Milestone:Research17|A completed mission gives students observations collected beyond the launch site.|missions|After a mission is completed
SpaceAgency|GroundTransporters|Ground Transporters|Hauling18 Repairs11 Research-16 Fuel:Industry16|Crews move large components between workshops and the launch ground.
SpaceAgency|ObservationVigils|Observation Vigils|Scouting17 Happiness4 Trade-17 TeachingStaff:Influence15|Teachers invite residents to watch and discuss visible mission milestones.
MachineIntelligence|CoreInstallers|Core Installers|Industry17 Repairs13 Growth-17|Specialists fit the first processing core in a public workshop.|core|1|Installing a processing core
MachineIntelligence|TaskHistories|Task Histories|Research17 Storage12 Hauling-16 Milestone:Industry16|A completed task gives operators a comparison for later assignments.|tasks|After a task is completed
MachineIntelligence|CapacityStewards|Capacity Stewards|Training18 Research12 Materials-16 IndustrialStaff:Repairs16|Stewards teach workshops to recognise when processing capacity is exhausted.
MachineIntelligence|ManualReviewRooms|Manual Review Rooms|CivicBuilding17 Influence12 Trade-16 LowTrust:TaxDiscontent-15|Residents can bring exceptional requests to officials outside routine processing.
MachineIntelligence|IdleCycles|Idle Cycles|Storage18 Industry10 Influence-17 Surplus:Research16|Operators reserve unused capacity for work on long research questions.
MachineIntelligence|PowerWindows|Power Windows|Repairs17 Materials12 Growth-17 Fuel:Industry16|Engineers schedule maintenance between periods of heavy demand.
MachineIntelligence|DistrictTerminals|District Terminals|CivicBuilding17 Training12 Scouting-17 Tools:Recovery15|Local offices keep equipment available for requests from distant homes.
MachineIntelligence|FallbackCouriers|Fallback Couriers|March17 Hauling12 Research-16 CapitalLost:Influence16|Messages can still travel by hand when central services are interrupted.
HiveMind|FirstContactStewards|First Contact Stewards|Influence17 Training12 Food-17|Stewards explain how a decision will reach the rest of the community.|pulse|1|Establishing the first link
HiveMind|SharedConclusions|Shared Conclusions|Research17 March12 Industry-17 Milestone:Influence16|A collective decision gives the next council an example of successful coordination.|consensus|After consensus is reached
HiveMind|NeighbourhoodLinks|Neighbourhood Links|CivicBuilding17 Recovery12 Trade-16 LowTrust:Happiness5|Small assemblies let residents discuss a proposal before joining the wider decision.
HiveMind|OutlyingVoices|Outlying Voices|Scouting17 Influence12 March-17 Displaced:Growth16|Representatives seek households beyond the usual meeting places.
HiveMind|SharedProductionNotes|Shared Production Notes|Industry17 Research12 Hauling-17 IndustrialStaff:Repairs16|Workers compare priorities before taking up the day's tools.
HiveMind|ConsentBreaks|Consent Breaks|Recovery18 Happiness4 March-17 HighTrust:Training15|Participants reserve time away from the collective to consider a new question.
HiveMind|LinkedSupplyRooms|Linked Supply Rooms|Storage17 Food12 Research-17 ShortMeals:Hauling16|Storekeepers compare requests before dispatching the day's supplies.
HiveMind|ConsensusTutors|Consensus Tutors|Training17 CivicBuilding12 Trade-17 TeachingStaff:Influence16|Tutors help residents compare competing proposals in small groups.
GalacticFederation|FederationDelegates|Federation Delegates|Influence17 March12 Research-16|Representatives meet to define which projects will serve every member.|council|1|Convening the founding council
GalacticFederation|JointUndertakings|Joint Undertakings|Construction17 Research12 Hauling-17 Milestone:Trade16|A completed federation project establishes working contacts between suppliers.|projects|After a project is completed
GalacticFederation|CommonServiceHalls|Common Service Halls|CivicBuilding17 Training12 Materials-16 CapitalLost:Recovery16|Member offices retain their own staff when the federal seat moves.
GalacticFederation|VisitingCommissioners|Visiting Commissioners|March17 Recovery12 Trade-17 CommercialStaff:Influence15|Travelling commissioners hear merchants and residents at each member settlement.
GalacticFederation|CooperativeObservatories|Cooperative Observatories|Research17 Scouting12 Timber-17 TeachingStaff:Training16|Schools share the cost of observing unfamiliar regions.
GalacticFederation|MemberContributions|Member Contributions|TaxDiscontent-15 Materials11 Research-17 LowTrust:Influence16|Delegates account publicly for each community's share of project supplies.
GalacticFederation|FrontierWelcomeTeams|Frontier Welcome Teams|Growth17 Housebuilding12 Industry-16 Displaced:Happiness5|Families arriving in a new member region receive help finding a suitable home.
GalacticFederation|SupplyConventions|Supply Conventions|Trade17 Storage12 March-17 Surplus:Hauling15|Members agree how to share stores held beyond their immediate needs.
PlanetaryDirectorate|RegionalPlanningOffices|Regional Planning Offices|CivicBuilding17 Research12 Timber-16|Local surveys identify needs before the directorate sets a common priority.|survey|1|Surveying regional needs
PlanetaryDirectorate|RegionalCompletions|Regional Completions|Industry17 Training12 Storage-17 Milestone:Influence16|A completed plan gives neighbouring authorities a practical model for cooperation.|plans|After a plan is completed
PlanetaryDirectorate|AuthorityMaps|Authority Maps|Scouting17 Influence12 Trade-16 Early:Roadworks15|Cartographers mark which offices maintain the roads between distant communities.
PlanetaryDirectorate|DistrictFoodReviews|District Food Reviews|Food17 Research12 Industry-17 ShortMeals:Hauling16|Planners compare local shortages with the cost of bringing in provisions.
PlanetaryDirectorate|SharedWorksStandards|Shared Works Standards|Construction17 Repairs12 Growth-17 Tools:Materials16|Engineers agree on fittings that can be maintained in different regions.
PlanetaryDirectorate|LocalExceptions|Local Exceptions|TaxDiscontent-15 Recovery12 March-17 LowTrust:Happiness5|Districts can explain why a common policy is difficult to apply locally.
PlanetaryDirectorate|RotatingInspectors|Rotating Inspectors|March17 Training12 Harvest-16 Veterans:Scouting16|Experienced travellers show new officials how to survey distant districts.
PlanetaryDirectorate|RemoteDepots|Remote Depots|Storage18 Hauling11 Trade-16 Displaced:Housebuilding15|Authorities retain spare fittings near isolated housing projects.
GenerationShip|FoundingCrewRolls|Founding Crew Rolls|Training17 Growth12 Research-17|The first crew selects a mixture of skills for a self-contained community.|manifest|1|Admitting the founding crew
GenerationShip|GenerationalRegisters|Generational Registers|Storage17 Influence12 Trade-16 Milestone:Training16|A new generation receives a record of the tasks its predecessors had to learn.|generations|After a generation is completed
GenerationShip|ClosedGardenBeds|Closed Garden Beds|Harvest17 Food12 Timber-17 Tools:FarmBuilding16|Growers fit growing beds into the limited space available to the crew.
GenerationShip|SharedCabins|Shared Cabins|Housebuilding17 Recovery12 Happiness-5 Displaced:Growth16|Families surrender some privacy to keep berths available for new arrivals.
GenerationShip|RepairApprenticeships|Repair Apprenticeships|Repairs18 Training11 Research-17 IndustrialStaff:Materials15|Older crew members teach successors how to reuse worn equipment.
GenerationShip|QuietDeckHours|Quiet Deck Hours|Recovery18 Happiness5 Industry-17 FullMeals:Influence15|A scheduled quiet period lets different shifts rest in shared quarters.
GenerationShip|LongVoyageStores|Long Voyage Stores|Storage18 Food11 March-16 ShortMeals:TaxDiscontent-15|The crew holds back a portion of supplies for difficult stretches of the voyage.
GenerationShip|FamilyMemoryRooms|Family Memory Rooms|CivicBuilding17 Research12 Trade-17 TeachingStaff:Happiness5|Children learn from the accounts of people who lived before the current crew.
TerraformingAuthority|RestorationPlots|Restoration Plots|Scouting17 FarmBuilding12 Trade-17|Surveyors identify a small area for the first restoration attempt.|plot|1|Surveying a restoration plot
TerraformingAuthority|AdaptationRecords|Adaptation Records|Research17 Recovery12 Industry-17 Milestone:Harvest16|A restored plot gives growers a record of which methods worked locally.|restored|After a plot is restored
TerraformingAuthority|TrialShelterBelts|Trial Shelter Belts|Timber17 Foraging12 Construction-17 Early:Food16|Workers plant protective strips beside new growing areas.
TerraformingAuthority|SoilCarriers|Soil Carriers|Hauling18 Materials11 Timber-17 Tools:FarmBuilding15|Crews move soil and protective coverings between trial plots.
TerraformingAuthority|LocalPlantBanks|Local Plant Banks|Storage17 Research12 Harvest-17 LowReserves:Foraging16|Nurseries reserve local plant material before beginning a new trial.
TerraformingAuthority|SettlerTestBeds|Settler Test Beds|FarmBuilding17 Growth12 Trade-16 Displaced:Housebuilding16|Arriving households help care for the ground around new homes.
TerraformingAuthority|SeasonalMonitoring|Seasonal Monitoring|Research17 Training12 March-17 TeachingStaff:Harvest16|Students compare plant growth between restored sites over several seasons.
TerraformingAuthority|LimitedGroundworks|Limited Groundworks|Repairs17 Materials12 Industry-17 LowTrust:Influence16|Crews maintain existing plots while residents consider further work.
OrbitalRepublic|GroundControllers|Ground Controllers|Research17 Training12 Timber-16|Controllers establish who will maintain the ground station before opening orbital service.|base|2|Commissioning ground control
OrbitalRepublic|ServiceLinks|Service Links|Scouting17 Hauling12 Industry-17 Milestone:Influence16|A working service gives distant communities a reason to maintain their combined investment.|services|After a service is established
OrbitalRepublic|AntennaCrews|Antenna Crews|Repairs18 Scouting11 Food-17 Steel:Construction16|Maintenance teams carry replacement fittings to exposed ground installations.
OrbitalRepublic|OrbitalTimetables|Orbital Timetables|March17 Research12 Hauling-17 CommercialStaff:Trade15|Merchants fit collections around the known windows for orbital service.
OrbitalRepublic|GroundPowerTeams|Ground Power Teams|Industry17 Storage12 March-17 Fuel:Repairs16|Operators retain equipment for keeping the ground station supplied.
OrbitalRepublic|CoverStations|Cover Stations|CivicBuilding17 Recovery12 Growth-17 CapitalLost:Influence16|Local staff preserve the station's responsibilities during a change of government seat.
OrbitalRepublic|SharedObservationHours|Shared Observation Hours|Training17 Research12 Trade-17 TeachingStaff:Happiness5|Schools bring residents to the station during quiet periods.
OrbitalRepublic|TrackingRoads|Tracking Roads|Roadworks17 Hauling12 Research-16 Tools:Scouting15|Crews improve the tracks leading to isolated observation posts.
StellarMonarchy|HouseAmbitions|House Ambitions|Influence17 Research12 Growth-16|Royal advisers prepare a public account of the dynasty's next ambition.|house|1|Announcing a dynastic ambition
StellarMonarchy|SuccessfulVentures|Successful Ventures|Trade17 Training12 Materials-17 Milestone:Influence16|A successful venture gives the house a claim to continued patronage.|ventures|After a venture succeeds
StellarMonarchy|StellarHeirs|Stellar Heirs|Training17 Scouting12 Research-16 TeachingStaff:Growth16|Young members of the dynasty learn how earlier expeditions were organised.
StellarMonarchy|CrownObservatories|Crown Observatories|CivicBuilding17 Research12 Industry-16 Tools:Repairs16|Court engineers maintain instruments for the next generation of observers.
StellarMonarchy|RoyalSupplyWarrants|Royal Supply Warrants|Hauling17 Materials12 Trade-17 Surplus:Storage16|Royal warrants reserve supplies before a major venture begins.
StellarMonarchy|ParadesOfReturn|Parades of Return|Happiness5 March12 Storage-17 Veterans:Training16|Returning crews display their equipment and meet future candidates.
StellarMonarchy|DistantCourtMinisters|Distant Court Ministers|Influence18 Recovery12 Trade-16 CapitalLost:CivicBuilding16|Ministers living away from the court keep local institutions functioning.
StellarMonarchy|HouseholdSubscriptions|Household Subscriptions|TaxDiscontent-15 Trade12 Research-17 LowTrust:Influence15|Advisers explain the public cost of each ambition before asking for support.
QuantumCouncil|ComputationTrustees|Computation Trustees|Research17 Influence12 March-17|Trustees allocate the first share of computing time among applicants.|compute|1|Reserving computation time
QuantumCouncil|PublishedSolutions|Published Solutions|Training17 Industry12 Hauling-17 Milestone:Research16|A successful project leaves a result that other councils can study.|solutions|After a solution is confirmed
QuantumCouncil|ResearchQueueStewards|Research Queue Stewards|Storage17 Training12 Research-17 LowTrust:TaxDiscontent-15|Stewards publish waiting times so researchers can question delays.
QuantumCouncil|CoolingServices|Cooling Services|Repairs18 Materials11 Industry-16 Fuel:Recovery15|Engineers maintain the cooling equipment used during lengthy sessions.
QuantumCouncil|CrossFacultySessions|Cross Faculty Sessions|CivicBuilding17 Research12 Hauling-17 TeachingStaff:Influence16|Several faculties share a room to compare proposed uses of limited equipment.
QuantumCouncil|SpareComponents|Spare Components|Storage18 Repairs11 Growth-17 Tools:Industry16|Specialists retain enough parts to replace worn fittings between sessions.
QuantumCouncil|RemoteApplicants|Remote Applicants|March17 Influence12 Research-17 Displaced:Training16|Travelling advisers bring proposals from households far from the council.
QuantumCouncil|PracticalAwards|Practical Awards|Industry17 Trade12 Storage-16 IndustrialStaff:Materials16|Workshops receive time for projects that reduce waste in everyday production.
SyntheticCommonwealth|ParticipationDelegates|Participation Delegates|Influence17 Training12 Industry-16|Human delegates set out the duties that a public office may assign to machines.|convention|1|Opening a participation convention
SyntheticCommonwealth|AdoptedCharters|Adopted Charters|Research17 CivicBuilding12 Storage-17 Milestone:Influence16|A charter gives other institutions a public example of agreed participation rights.|charters|After a charter is approved
SyntheticCommonwealth|ResidentSafeguards|Resident Safeguards|TaxDiscontent-15 Recovery12 Trade-16 LowTrust:Happiness5|A resident can request a personal hearing before an automated decision takes effect.
SyntheticCommonwealth|SharedDutyBoards|Shared Duty Boards|Training17 March12 Industry-16 Tools:Repairs15|Officers learn when machinery needs attention and who can provide it.
SyntheticCommonwealth|AutomationWorkshops|Automation Workshops|Industry17 Repairs12 Trade-16 IndustrialStaff:Research15|Makers compare their own production records with the work of automated equipment.
SyntheticCommonwealth|AdvisoryLibraries|Advisory Libraries|Storage18 Research12 Growth-17 TeachingStaff:Training16|Public libraries retain earlier rulings for residents learning a new charter.
SyntheticCommonwealth|TransitionalJobs|Transitional Jobs|Growth17 Training12 Materials-16 Displaced:Recovery15|Households receive support while workers learn duties created by automation.
SyntheticCommonwealth|OpenServiceCounters|Open Service Counters|CivicBuilding17 Happiness4 Industry-16 HighTrust:Trade16|Residents retain access to public offices staffed by people they know.
NanotechnologyCooperative|MicrofactoryPlanners|Microfactory Planners|Industry17 Research12 Timber-16|Cooperative engineers prepare the first production line and its material allowance.|line|2|Commissioning a microfactory
NanotechnologyCooperative|ApprovedBatches|Approved Batches|Training17 Materials12 Hauling-17 Milestone:Industry16|A completed batch gives operators an example for planning the next order.|batches|After a batch is completed
NanotechnologyCooperative|SmallPartsStores|Small Parts Stores|Storage18 Materials11 Research-17 LowReserves:Repairs16|Staff recover tiny fittings and set them aside for future maintenance.
NanotechnologyCooperative|PrecisionInspectors|Precision Inspectors|Repairs17 Research12 Trade-17 Tools:Training16|Inspectors teach operators to check small parts before assembly.
NanotechnologyCooperative|MemberOrders|Member Orders|Influence17 Trade12 Industry-16 CommercialStaff:Hauling15|Households combine small orders into deliveries a workshop can fill efficiently.
NanotechnologyCooperative|MaterialAllowances|Material Allowances|TaxDiscontent-15 Storage12 Growth-17 LowTrust:Influence16|Members inspect the quantities allocated to each producer.
NanotechnologyCooperative|AssemblyTutorials|Assembly Tutorials|Training17 Industry12 Trade-16 TeachingStaff:Research16|Tutors demonstrate how finished parts fit into familiar tools.
NanotechnologyCooperative|ReplacementRuns|Replacement Runs|Repairs18 Hauling11 Storage-17 IndustrialStaff:Materials16|Makers interrupt normal orders to provide parts for worn equipment.
InterstellarTradingLeague|ConsortiumAgents|Consortium Agents|Trade17 Influence12 March-17|Representatives agree who will answer for outstanding commitments during a long expedition.|consortium|1|Forming a trading consortium
InterstellarTradingLeague|ReturnLedgers|Return Ledgers|Storage17 Research12 Industry-17 Milestone:Trade16|A recorded return gives prospective members evidence of what a voyage can yield.|returns|After a return is received
InterstellarTradingLeague|LongDatedOrders|Long Dated Orders|Hauling17 Trade12 Growth-17 CommercialStaff:Storage16|Suppliers reserve warehouse space for contracts with distant delivery dates.
InterstellarTradingLeague|ExpeditionFamilies|Expedition Families|Recovery17 Housebuilding12 Hauling-17 Displaced:Happiness5|Members help households settle while relatives prepare for extended voyages.
InterstellarTradingLeague|OutboundProvisioners|Outbound Provisioners|Food17 Storage12 Industry-16 Surplus:Hauling16|Growers reserve durable food after the local market has been supplied.
InterstellarTradingLeague|SharedLiabilityHearings|Shared Liability Hearings|TaxDiscontent-15 Influence12 Trade-16 LowTrust:Research15|Agents explain which obligations remain if an expedition disappoints.
InterstellarTradingLeague|CargoReadinessCrews|Cargo Readiness Crews|Repairs17 Hauling12 Research-17 Tools:Industry16|Yard crews keep handling equipment ready for departures announced well in advance.
InterstellarTradingLeague|ForeignMeasures|Foreign Measures|Research17 Training12 Growth-17 Late:Trade16|Teams compare unfamiliar quantities before converting a proposal into a firm order.
GalacticEmpire|CentralAdministrators|Central Administrators|CivicBuilding17 Influence12 Scouting-17|The first office sets out which decisions must reach the imperial centre.|centre|1|Establishing a central office
GalacticEmpire|RegionalMandates|Regional Mandates|Training17 March12 Timber-17 Milestone:Influence16|A functioning regional administration gives governors a model for organising new offices.|regions|After a region is served
GalacticEmpire|GovernorResidences|Governor Residences|Housebuilding17 CivicBuilding12 Trade-17 Displaced:Recovery15|Local authorities provide rooms for officials arriving from distant districts.
GalacticEmpire|ImperialRelays|Imperial Relays|Roadworks18 March12 Materials-17 Early:Hauling16|Surveyors mark relay routes between the capital and isolated offices.
GalacticEmpire|OutlyingAppeals|Outlying Appeals|TaxDiscontent-15 Scouting12 Research-17 LowTrust:Happiness5|Inspectors take petitions from residents unable to travel to the centre.
GalacticEmpire|DelegatedWorkshops|Delegated Workshops|Industry17 Repairs12 Influence-17 IndustrialStaff:Materials16|Governors let local workshops decide how to maintain essential equipment.
GalacticEmpire|SharedImperialRecords|Shared Imperial Records|Storage17 Training12 March-17 CapitalLost:Research16|Regional archives keep copies of records needed if the centre is lost.
GalacticEmpire|LongServiceLeave|Long Service Leave|Recovery18 Growth11 Trade-17 Veterans:Training15|Senior staff return home to prepare replacements for distant appointments.
""";
}
