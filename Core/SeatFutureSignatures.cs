namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterFutureSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.SpaceExplorersUnion].PairBonus.Add(NationEffect.Scouting, 0.12f);
        Governments[Government.PostHumanRepublic].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.VirtualNation].PairBonus.Add(NationEffect.CivicBuilding, 0.11f);
        Governments[Government.ArtificialIntelligenceCouncil].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.MegastructureCollective].PairBonus.Add(NationEffect.Construction, 0.12f);
        Governments[Government.DysonInitiative].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.ExoplanetFoundation].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.GalacticArchive].PairBonus.Add(NationEffect.Storage, 0.12f);
        Governments[Government.AstralResearchUnion].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.TimeCapsuleSociety].PairBonus.Add(NationEffect.Storage, 0.11f);
        Governments[Government.ReplicationDirectorate].PairBonus.Add(NationEffect.Repairs, 0.11f);
        Governments[Government.DroneCommonwealth].PairBonus.Add(NationEffect.Hauling, 0.11f);
        Governments[Government.FrontierSpaceColony].PairBonus.Add(NationEffect.CivicBuilding, 0.11f);
        Governments[Government.GalacticCustodians].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.SingularityAssembly].PairBonus.Add(NationEffect.Training, 0.11f);
        ReadSignatureGroup(additions,FutureSignatures);
    }

    private const string FutureSignatures = """
SpaceExplorersUnion|FrontierCommissions|Frontier Commissions|Scouting17 Research12 Industry-17|The union assigns a recorder to each outward survey.|frontier|1|Commissioning a survey
SpaceExplorersUnion|DistanceTables|Distance Tables|Training18 March12 Research-16 Milestone:Scouting16|A verified journey sets the next class a distance to beat.|records|After a frontier record is entered
SpaceExplorersUnion|BorderSketches|Border Sketches|Research17 Roadworks12 Timber-17 Early:March16|Surveyors draw the approaches to unfamiliar territory.
SpaceExplorersUnion|ExplorerHostels|Explorer Hostels|Recovery17 Housebuilding12 Scouting-16 Displaced:Growth15|Returning explorers open spare rooms to new arrivals.
SpaceExplorersUnion|TrailRations|Trail Rations|Foraging17 Food12 Hauling-17 ShortMeals:March16|Teams gather provisions along their outward routes.
SpaceExplorersUnion|InstrumentCarriers|Instrument Carriers|Hauling18 Scouting11 Trade-17 Tools:Research16|Porters carry delicate instruments beyond the road.
SpaceExplorersUnion|FrontierReports|Frontier Reports|Influence17 Training12 March-17 TeachingStaff:Research16|Teachers present reports from named explorers.
SpaceExplorersUnion|GuideExchanges|Guide Exchanges|March17 Trade12 Storage-16 CommercialStaff:Influence15|Merchants arrange guides for the next crossing.
PostHumanRepublic|IdentityRights|Identity Rights|Influence17 Recovery12 Scouting-17|Applicants hear their right to withdraw before enrolment.|rights|1|Adopting an identity charter
PostHumanRepublic|ReflectionJournals|Reflection Journals|Research17 Training12 Growth-16 Milestone:Happiness5|A participant who completes reflection shares their experience.|choices|After a resident completes reflection
PostHumanRepublic|ArchiveMentors|Archive Mentors|Storage17 Research12 Materials-16 TeachingStaff:Training16|Archivists help volunteers learn unfamiliar duties.
PostHumanRepublic|SelfDirectedCraft|Self Directed Craft|Industry17 Materials12 Trade-17 Tools:Repairs16|Makers choose their projects and maintain their equipment.
PostHumanRepublic|ChangeOfCourse|Change of Course|Recovery18 Growth11 Research-17 LowTrust:Influence16|Volunteers can step away without losing support.
PostHumanRepublic|ConsentHearings|Consent Hearings|TaxDiscontent-15 Influence12 Storage-17 Displaced:Happiness5|New residents can question service obligations in person.
PostHumanRepublic|FlexibleApprenticeships|Flexible Apprenticeships|Training17 March12 Industry-17 Veterans:Recovery15|Former soldiers try new roles before committing.
PostHumanRepublic|OpenRoleHouses|Open Role Houses|CivicBuilding17 Happiness5 Timber-17 FullMeals:Growth15|Households meet people who have chosen different paths.
VirtualNation|ServiceNetworkClerks|Service Network Clerks|CivicBuilding17 Research12 Food-17|Clerks identify work suited to a virtual office.|network|1|Registering a service network
VirtualNation|FirstServiceDays|First Service Days|Storage17 Training12 Influence-17 Milestone:Hauling16|Working service records help carriers organise future rounds.|days|After a virtual service day is completed
VirtualNation|HostTechnicians|Host Technicians|Repairs18 Industry11 Trade-17 Tools:Materials15|Technicians maintain the public host between sessions.
VirtualNation|PaperReserves|Paper Reserves|Storage18 Materials11 Growth-17 CapitalLost:Influence16|Spare forms keep offices open after an interruption.
VirtualNation|HouseholdTerminals|Household Terminals|Housebuilding17 Training12 Scouting-17 Displaced:Recovery16|Hosts teach newcomers how to request services.
VirtualNation|RoutingEngineers|Routing Engineers|Hauling18 Roadworks11 Research-17 CommercialStaff:Trade16|Carriers compare proposed routes against actual roads.
VirtualNation|PowerRotations|Power Rotations|Recovery17 Industry12 Growth-17 Fuel:Repairs16|Engineers alternate operating and service shifts.
VirtualNation|PersonalHearings|Personal Hearings|Influence17 Happiness4 Storage-16 LowTrust:TaxDiscontent-15|Residents may request a meeting outside the network.
ArtificialIntelligenceCouncil|EngineAppointments|Engine Appointments|Research17 Influence12 Hauling-17|Advisers compare food, works and welfare models.|panel|1|Seating the three engines
ArtificialIntelligenceCouncil|AdoptedAdvice|Adopted Advice|Training17 CivicBuilding12 Growth-17 Milestone:Influence16|An adopted policy gives reviewers a case to study.|decisions|After the council adopts advice
ArtificialIntelligenceCouncil|ProvisioningForecasts|Provisioning Forecasts|Food17 Storage12 March-16 ShortMeals:Hauling16|The council compares household supply with recent consumption.
ArtificialIntelligenceCouncil|WorksReturns|Works Returns|Materials17 Research12 Growth-17 IndustrialStaff:Construction16|Workshops report output before the next assessment.
ArtificialIntelligenceCouncil|WelfareEvaluators|Welfare Evaluators|Recovery17 Happiness5 Research-17 Displaced:Training16|Reviewers interview households missed by automated reports.
ArtificialIntelligenceCouncil|DissentRegisters|Dissent Registers|Storage17 Research12 Trade-17 LowTrust:Influence16|Clerks preserve the reasons behind minority advice.
ArtificialIntelligenceCouncil|ModelArbitration|Model Arbitration|TaxDiscontent-15 Training12 Industry-17 HighTax:Happiness5|Human delegates weigh conflicting estimates of household costs.
ArtificialIntelligenceCouncil|TrialPolicies|Trial Policies|Construction17 Industry12 Influence-17 Tools:Repairs16|Workers test advice on a small project before wider adoption.
MegastructureCollective|SpanCommissioners|Span Commissioners|Construction18 Research11 Trade-17|Commissioners compare plans for a national crossing.|span|1|Commissioning a great span
MegastructureCollective|OpenedSpans|Opened Spans|Roadworks17 March12 Hauling-17 Milestone:Trade16|A completed span links previously distant markets.|works|After a great span is completed
MegastructureCollective|FoundationBarges|Foundation Barges|Sailing17 Quarrying12 Industry-17 CommercialStaff:Hauling16|Barges take dressed stone to the foundations.
MegastructureCollective|BracingCrews|Bracing Crews|Timber17 Repairs12 Food-17 Tools:Construction16|Joiners brace the frame before the main lift.
MegastructureCollective|DualDeliveries|Dual Deliveries|Hauling18 Storage11 Growth-17 IndustrialStaff:Materials16|Foremen coordinate deliveries from forest and quarry.
MegastructureCollective|RivetingTeams|Riveting Teams|IronMining17 Training12 Trade-17 Steel:Industry16|Apprentices learn to join the heaviest sections.
MegastructureCollective|LongShiftLodges|Long Shift Lodges|Recovery17 Housebuilding12 March-16 FullMeals:Happiness5|Builders sleep near the site between long shifts.
MegastructureCollective|InspectionWalkways|Inspection Walkways|Scouting17 Repairs12 Materials-17 Veterans:March16|Inspection teams walk the full length of every span.
DysonInitiative|CollectorProposals|Collector Proposals|Research17 Construction12 Trade-17|Designers compare collector plans before purchasing the first ring.|collector|1|Approving the collector
DysonInitiative|DispatchedLight|Dispatched Light|Storage17 Repairs12 Growth-16 Milestone:Industry16|A successful discharge establishes a workshop power schedule.|dispatches|After light is supplied to workshops
DysonInitiative|CollectorFrames|Collector Frames|Timber17 Materials12 Research-16 Tools:Construction16|Joiners prepare supports for successive rings.
DysonInitiative|AlignmentClasses|Alignment Classes|Training17 Research12 Industry-17 TeachingStaff:Influence15|Students practise aligning mirrors on a small model.
DysonInitiative|LightBanks|Light Banks|Storage18 Industry11 Scouting-17 Surplus:Recovery16|Engineers reserve light for later workshop shifts.
DysonInitiative|ArcInspectors|Arc Inspectors|Repairs18 Scouting11 Growth-17 Steel:Construction16|Crews inspect joints as each ring comes online.
DysonInitiative|DispatchCommittees|Dispatch Committees|TaxDiscontent-15 Influence12 Timber-17 LowTrust:Trade15|Representatives explain which yards receive stored light.
DysonInitiative|SolarWorkOrders|Solar Work Orders|Industry18 Hauling11 Trade-17 IndustrialStaff:Materials16|Foremen prepare parts before the next discharge.
ExoplanetFoundation|CandidateWorldReports|Candidate World Reports|Scouting18 Research12 Harvest-16|Mission leaders compare prospective founding sites.|candidate|1|Selecting a candidate world
ExoplanetFoundation|FoundingTrials|Founding Trials|Training17 Recovery12 Growth-17 Milestone:Research16|A successful simulation informs the next intake.|launches|After a founding trial succeeds
ExoplanetFoundation|FlightProvisions|Flight Provisions|Storage18 Food11 Trade-17 ShortMeals:Foraging16|Mission planners retain enough food for households at home.
ExoplanetFoundation|ManifestScales|Manifest Scales|Materials17 Hauling12 Research-17 Tools:Repairs16|Carriers measure every load before sealing it.
ExoplanetFoundation|StewardRestPeriods|Steward Rest Periods|Recovery18 March11 Industry-16 Veterans:Training16|Experienced stewards teach crews to recognise fatigue.
ExoplanetFoundation|SettlementPrototypes|Settlement Prototypes|Housebuilding17 CivicBuilding12 Scouting-17 Early:Construction16|Founders assemble practice shelters near the launch ground.
ExoplanetFoundation|CrewInterviews|Crew Interviews|Influence17 Happiness4 Growth-17 LowTrust:TaxDiscontent-16|Volunteers can discuss the personal cost of a long journey.
ExoplanetFoundation|LandingSimulations|Landing Simulations|Training17 FarmBuilding12 Trade-17 TeachingStaff:Harvest16|Growers test the crops needed after arrival.
GalacticArchive|ArchiveFounders|Archive Founders|Storage18 Research11 Trade-17|Clerks prepare an index of domestic events.|archive|1|Opening the archive
GalacticArchive|MirrorCopies|Mirror Copies|Training17 Storage12 Timber-16 Milestone:Research16|A second copy brings verified records into a new classroom.|copies|After a historical event is mirrored
GalacticArchive|BackupSchools|Backup Schools|CivicBuilding17 Training12 March-17 CapitalLost:Influence16|Schools retain essential records away from central offices.
GalacticArchive|RestorationReaders|Restoration Readers|Repairs17 Research12 Growth-16 Tools:Storage15|Readers reconstruct damaged pages from surviving copies.
GalacticArchive|FamilyAccessHours|Family Access Hours|Happiness5 Influence12 Scouting-17 Displaced:Recovery16|Families can consult records even after moving.
GalacticArchive|RecordCouriers|Record Couriers|March17 Hauling12 Timber-17 Early:Storage15|Couriers carry copies between independent hosts.
GalacticArchive|HistoricalComparisons|Historical Comparisons|Research17 Training12 Food-16 TeachingStaff:Influence15|Students examine conflicting accounts of the same event.
GalacticArchive|SealedCases|Sealed Cases|Materials17 Storage12 Industry-16 LowReserves:Repairs15|Archivists restore old document cases for repeated use.
AstralResearchUnion|OpticsFounders|Optics Founders|Research16 Industry11 Timber-13|Lens makers select instruments for three observation windows.|optics|1|Commissioning instruments
AstralResearchUnion|ConfirmedSignals|Confirmed Signals|Scouting16 Research11 Hauling-13 Milestone:Training16|The first recorded signal guides later observers.|observations|After a signal is recorded
AstralResearchUnion|CrimsonReaders|Crimson Readers|Training16 March11 Industry-13 TeachingStaff:Research15|Students rotate duties during the Crimson Bridge window.
AstralResearchUnion|SpiralCharts|Spiral Charts|Storage16 Research11 Growth-13 Tools:Influence15|Instrument makers preserve readings from the Silent Spiral.
AstralResearchUnion|LanternGatherings|Lantern Gatherings|Happiness4 CivicBuilding11 Research-13 FullMeals:Influence16|Residents gather outdoors to watch the Ivory Lantern.
AstralResearchUnion|CalibrationCrews|Calibration Crews|Repairs16 Training11 Trade-13 Steel:Industry16|Crews correct small changes in the instrument mount.
AstralResearchUnion|SignalMessengers|Signal Messengers|March16 Influence11 Storage-13 Early:Scouting15|Riders take observations to distant reading rooms.
AstralResearchUnion|ObserverHostels|Observer Hostels|Housebuilding16 Recovery11 Timber-13 Displaced:Training16|Visiting students stay near the night watch.
TimeCapsuleSociety|AnniversaryTrustees|Anniversary Trustees|Storage16 Influence11 Growth-13|Trustees record the date and purpose of every seal.|trust|1|Establishing a capsule trust
TimeCapsuleSociety|HonouredPromises|Honoured Promises|TaxDiscontent-14 Training11 March-13 Milestone:Happiness5|A promise kept encourages support for the next generation.|opened|After a capsule is honoured
TimeCapsuleSociety|TeachingBequests|Teaching Bequests|Research16 Training11 Hauling-13 TeachingStaff:Influence16|Teachers prepare lessons for future recipients.
TimeCapsuleSociety|FutureHomesFund|Future Homes Fund|Housebuilding16 Materials11 Trade-13 Displaced:Growth16|Planners keep modest homes ready for the next intake.
TimeCapsuleSociety|CapsuleMasons|Capsule Masons|Quarrying16 Repairs11 Harvest-13 Tools:CivicBuilding16|Masons build accessible vaults beneath public halls.
TimeCapsuleSociety|UnbrokenSeals|Unbroken Seals|Influence15 Happiness4 Storage-13 LowTrust:TaxDiscontent-15|Households witness each anniversary opening.
TimeCapsuleSociety|YearBooks|Year Books|Training16 Research11 Industry-13 Late:Storage16|Archivists add a volume for every full year of service.
TimeCapsuleSociety|TrusteeCorrespondence|Trustee Correspondence|March16 Trade11 Growth-13 CommercialStaff:Hauling15|Trustees contact distant heirs before a capsule matures.
ReplicationDirectorate|TemplateEngineers|Template Engineers|Industry16 Repairs11 Timber-13|Engineers prepare the bench for one template at a time.|bench|1|Commissioning a template bench
ReplicationDirectorate|InstalledComponents|Installed Components|Training16 Materials11 March-13 Milestone:Repairs16|Installers teach apprentices to account for every component.|used|After a component is installed
ReplicationDirectorate|BracePatterns|Brace Patterns|Timber16 Construction11 Trade-13 Tools:Hauling16|Joiners cut braces to standard lengths.
ReplicationDirectorate|StoneMoulds|Stone Moulds|Quarrying16 Repairs11 Food-13 IndustrialStaff:Construction16|Cutters fit each stone to a common pattern.
ReplicationDirectorate|InputBalances|Input Balances|Storage16 Research11 Influence-13 LowReserves:Materials15|Clerks reconcile finished parts with workshop inputs.
ReplicationDirectorate|SmallBatchCarriers|Small Batch Carriers|Hauling16 Industry11 Scouting-13 Early:Trade15|Carriers organise local deliveries in sets of three.
ReplicationDirectorate|FitChecks|Fit Checks|Repairs16 Research11 Harvest-13 Steel:Training16|Inspectors test the shape of fittings before installation.
ReplicationDirectorate|OpenSpecifications|Open Specifications|Training16 Influence11 Growth-13 TeachingStaff:Industry16|The directorate publishes instructions for approved parts.
DroneCommonwealth|FleetCharters|Fleet Charters|Hauling16 Research11 Growth-13|Officials assign the first units to workshop and delivery service.|fleet|1|Chartering a service fleet
DroneCommonwealth|CompletedShifts|Completed Shifts|Storage16 Industry11 Trade-13 Milestone:Hauling16|Shift logs identify days when carriers are most useful.|shifts|After a fleet shift is completed
DroneCommonwealth|ServiceBays|Service Bays|Repairs16 CivicBuilding11 Timber-13 Tools:Industry16|Mechanics prepare spare equipment for the next rotation.
DroneCommonwealth|WearLogs|Wear Logs|Research16 Training11 Materials-13 IndustrialStaff:Repairs15|Operators learn to anticipate maintenance from earlier shifts.
DroneCommonwealth|CargoPriorities|Cargo Priorities|Trade16 March11 Industry-13 CommercialStaff:Hauling16|Market agents arrange collections while carriers are available.
DroneCommonwealth|WorkshopPriorityLists|Workshop Priority Lists|Industry16 Materials11 Recovery-13 Surplus:Trade15|Producers reserve the fleet for large outstanding orders.
DroneCommonwealth|StandbyPorters|Standby Porters|Recovery16 Hauling11 Training-13 Displaced:Growth16|Residents cover essential deliveries during a shutdown.
DroneCommonwealth|QuietServiceHours|Quiet Service Hours|Happiness4 Repairs11 March-13 LowTrust:Influence15|Maintenance is scheduled around nearby households.
FrontierSpaceColony|FrontierMandates|Frontier Mandates|Influence16 Scouting11 Trade-13|Officials identify settlements far enough to need independent services.|mandate|1|Approving the frontier mandate
FrontierSpaceColony|AutonomyRolls|Autonomy Rolls|Training16 Growth11 Industry-13 Milestone:CivicBuilding16|An autonomous council trains officers for other outposts.|councils|After an outpost gains a council
FrontierSpaceColony|OutpostCarriers|Outpost Carriers|Hauling16 March11 Food-13 LowReserves:Materials16|Carriers measure supply needs against distance.
FrontierSpaceColony|WaystationLumber|Waystation Lumber|Timber16 Storage11 Harvest-13 Tools:Repairs16|Crews keep timber near the most isolated stations.
FrontierSpaceColony|SettlerQuarters|Settler Quarters|Housebuilding16 Recovery11 Trade-13 Displaced:Happiness5|Resident hosts prepare rooms while supplies arrive.
FrontierSpaceColony|SupplyContinuity|Supply Continuity|Storage16 Food11 Scouting-13 ShortMeals:Foraging16|Families plan meals across gaps in delivery.
FrontierSpaceColony|OuterDistrictRoads|Outer District Roads|Roadworks16 Construction11 Research-13 Early:March16|Settlers improve paths between the capital and the outpost.
FrontierSpaceColony|RegionalPetitionDays|Regional Petition Days|TaxDiscontent-14 Influence11 Industry-13 CapitalLost:Recovery15|New councils hear requests that once travelled to the capital.
GalacticCustodians|CustodyCharters|Custody Charters|Influence16 Foraging11 Industry-13|Custodians prepare a register of historical and natural assets.|custody|1|Adopting the custody charter
GalacticCustodians|PreservedRecords|Preserved Records|Research16 Storage11 Hauling-13 Milestone:Influence16|A domestic event provides evidence for a shared register.|records|After a domestic record is preserved
GalacticCustodians|ForestMonitors|Forest Monitors|Scouting16 Training11 Timber-13 Early:Foraging15|Volunteers maintain a visible record of local woodland.
GalacticCustodians|SharedResearchTerms|Shared Research Terms|Research16 Trade11 Growth-13 TeachingStaff:Influence16|Schools compare their priorities before agreeing joint work.
GalacticCustodians|ConservationStores|Conservation Stores|Storage16 Materials11 Timber-13 LowReserves:Repairs16|The reserve retains recovered parts to limit new timber use.
GalacticCustodians|VisitingCustodians|Visiting Custodians|March16 Recovery11 Trade-13 CommercialStaff:Training15|Custodians travel with merchants to reach partner institutions.
GalacticCustodians|PublicStewardship|Public Stewardship|Happiness4 CivicBuilding11 Hauling-13 LowTrust:TaxDiscontent-15|Officials explain the cost of preserving woodland.
GalacticCustodians|TreatyReviews|Treaty Reviews|Influence16 Research11 Materials-13 HighTrust:Trade16|Partners review the register before renewing commitments.
SingularityAssembly|TransitionDelegates|Transition Delegates|Training16 Influence11 Materials-13|Households elect representatives to oversee the first trial.|assembly|1|Convening a transition assembly
SingularityAssembly|AdoptedTransitions|Adopted Transitions|Research16 Recovery11 Growth-13 Milestone:Training16|A successful transition leaves a model for later trials.|transitions|After an automation trial succeeds
SingularityAssembly|CarePilots|Care Pilots|Recovery16 Growth11 Industry-13 Displaced:Happiness5|Service teams focus their first trials on arriving families.
SingularityAssembly|IndustrialPilots|Industrial Pilots|Industry16 Materials11 Recovery-14 Tools:Repairs15|Workshops reserve equipment for a limited automation trial.
SingularityAssembly|TestimonyRegisters|Testimony Registers|Storage16 Research11 Trade-13 LowTrust:Influence16|Clerks preserve testimony from households affected by a change.
SingularityAssembly|PublicSafeguards|Public Safeguards|TaxDiscontent-14 Happiness4 March-13 HighTax:Recovery15|Delegates examine the cost of continuing an unpopular trial.
SingularityAssembly|OutputEvidence|Output Evidence|Timber16 Quarrying11 Training-13 IndustrialStaff:Industry15|Supply yards report measured output before each review.
SingularityAssembly|IndependentAssessments|Independent Assessments|Research16 Scouting11 Trade-13 TeachingStaff:Training15|Observers visit districts outside the trial to compare results.
""";
}
