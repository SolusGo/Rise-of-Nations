namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterLaboratorySignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.RoboticsInstitute].PairBonus.Add(NationEffect.Industry, 0.12f);
        Governments[Government.EnvironmentalInstitute].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.MaterialsLaboratory].PairBonus.Add(NationEffect.Materials, 0.11f);
        Governments[Government.AgriculturalResearchInstitute].PairBonus.Add(NationEffect.Harvest, 0.12f);
        Governments[Government.WildlifeResearchSociety].PairBonus.Add(NationEffect.Scouting, 0.12f);
        Governments[Government.MyrmecologicalSociety].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.ArchaeologicalExpedition].PairBonus.Add(NationEffect.Scouting, 0.11f);
        Governments[Government.LinguisticAcademy].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.PhilosophyInstitute].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.ScientificExpeditionaryState].PairBonus.Add(NationEffect.Scouting, 0.12f);
        Governments[Government.InnovationRepublic].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.ExperimentalMethodSociety].PairBonus.Add(NationEffect.Research, 0.13f);
        ReadSignatureGroup(additions,LaboratorySignatures);
    }

    private const string LaboratorySignatures = """
RoboticsInstitute|ReliabilityRigs|Reliability Rigs|Research15 Repairs12 Materials-14|A dedicated bench lets mechanics trace faults before workshop trials.|bench|1|Building a test rig
RoboticsInstitute|CertifiedMechanisms|Certified Mechanisms|Industry17 Construction9 Trade-14 Milestone:Hauling15|A certified mechanism gives carriers a reliable way to move heavy loads.|certified|After a prototype is certified
RoboticsInstitute|ModularActuators|Modular Actuators|Repairs18 Industry10 Storage-15 Tools:Construction14|Mechanics exchange worn actuators at the nearest equipped workshop.
RoboticsInstitute|SafetyInterlocks|Safety Interlocks|Recovery16 Happiness4 Industry-13 IndustrialStaff:Repairs14|Workshop staff test each safeguard before resuming production.
RoboticsInstitute|AutomatedSorting|Automated Sorting|Storage17 Hauling12 Growth-14 Fuel:Trade14|Mechanical sorters direct incoming goods to storage or onward sale.
RoboticsInstitute|MachineVision|Machine Vision|Scouting16 Research12 TaxDiscontent14 Late:Industry15|Public investment in instruments gives later factories more accurate inspection methods.
RoboticsInstitute|ReclaimedComponents|Reclaimed Components|Materials15 Repairs12 Trade-13 Steel:Industry14|Mechanics strip retired machines to supply parts for new steel assemblies.
RoboticsInstitute|OperatorRetraining|Operator Retraining|Training16 Research10 Construction-13 Displaced:Happiness5|Operators teach new skills to workers who have lost their homes.
EnvironmentalInstitute|MonitoringPosts|Monitoring Posts|Scouting14 Research13 Timber-14|Observers keep stands of woodland intact around their measuring stations.|monitor|1|Opening a monitoring post
EnvironmentalInstitute|RestorationMaps|Restoration Maps|Foraging16 Recovery11 Quarrying-14 Milestone:Influence15|Residents share a record of habitats restored to health.|restorations|After a restoration is completed
EnvironmentalInstitute|RiparianBuffers|Riparian Buffers|Food15 Harvest11 Timber-14 ShortMeals:Foraging15|Protected vegetation shelters food sources along the water's edge.
EnvironmentalInstitute|CleanWorkshopRules|Clean Workshop Rules|Happiness5 Recovery13 Industry-16 IndustrialStaff:Research14|Workshops test cleaner methods during shorter production shifts.
EnvironmentalInstitute|WasteAudits|Waste Audits|Materials15 Storage12 Construction-14 Tools:Repairs13|Auditors set aside reusable offcuts and send damaged equipment for repair.
EnvironmentalInstitute|PublicExposureReports|Public Exposure Reports|Influence16 Research12 Trade-14 LowTrust:Happiness5|Regular reports give wary residents a local record of environmental risks.
EnvironmentalInstitute|HabitatCrossings|Habitat Crossings|Roadworks16 Foraging10 Hauling-14|Road builders leave safe paths through feeding grounds and divert heavy freight.
EnvironmentalInstitute|NeighbourhoodAirSurveys|Neighbourhood Air Surveys|Housebuilding16 Recovery12 Materials-14 Displaced:Growth13|Housing teams use local observations to choose healthier sites for families.
MaterialsLaboratory|SamplePreparation|Sample Preparation|Research16 Quarrying10 Construction-13|Stonecutters prepare comparable samples before builders select a material.|sample|1|Preparing material samples
MaterialsLaboratory|DurabilityReports|Durability Reports|Repairs17 Materials11 Trade-13 Milestone:Fortification16|A published test report guides the choice of facing for defensive walls.|reports|After a durability report is completed
MaterialsLaboratory|WeatheringYards|Weathering Yards|Research14 Repairs13 Storage-15 Late:Housebuilding15|Builders compare years of exposure before choosing a new residential finish.
MaterialsLaboratory|AlternativeBinders|Alternative Binders|Construction16 Materials12 Quarrying-15|Experimental binders let builders make greater use of locally available aggregate.
MaterialsLaboratory|TensileFabricTests|Tensile Fabric Tests|Research14 Industry12 Trade-15 Textiles:Sailing16|Cloth samples tested under strain inform the design of stronger sails.
MaterialsLaboratory|RefractoryLinings|Refractory Linings|IronMining16 Repairs12 Materials-15 Fuel:Industry16|Heat resistant linings keep metalworking equipment in service for longer.
MaterialsLaboratory|LightweightFrames|Lightweight Frames|Housebuilding17 Hauling10 Fortification-14 Steel:CivicBuilding14|Lighter frames reach home sites quickly and leave steel available for civic halls.
MaterialsLaboratory|ReuseStandards|Reuse Standards|Storage15 Materials13 Construction-15 Tools:Repairs14|Reusable components are measured and stored before a structure is repaired.
AgriculturalResearchInstitute|PairedTestPlots|Paired Test Plots|FarmBuilding17 Research10 Food-13|Matched plots sacrifice part of the immediate harvest for a fair comparison.|plots|1|Establishing trial plots
AgriculturalResearchInstitute|YieldRegisters|Yield Registers|Harvest17 Storage10 Trade-13 Milestone:Food16|Completed trials show growers which crops give the most dependable meals.|comparisons|After a crop comparison is completed
AgriculturalResearchInstitute|FallowRotation|Fallow Rotation|Food14 Recovery11 Harvest-12 FullMeals:Research14|Growers rest exhausted plots and use well-fed seasons to study recovery.
AgriculturalResearchInstitute|SeedWeighing|Seed Weighing|Materials11 Research15 Industry-13 Tools:Harvest15|Precise weighing helps equipped farms compare seed use against yield.
AgriculturalResearchInstitute|FarmerFieldSchools|Farmer Field Schools|Research14 FarmBuilding12 TaxDiscontent13 TeachingStaff:Growth14|Teachers visit working farms and help families establish their own plots.
AgriculturalResearchInstitute|DroughtPlots|Drought Plots|Foraging16 Food12 Growth-14 ShortMeals:Recovery15|Trials of hardy crops direct hungry households to reliable alternatives.
AgriculturalResearchInstitute|CooperativeHarvestTrials|Cooperative Harvest Trials|Harvest16 Happiness4 Hauling-13 CommercialStaff:Trade14|Neighbours compare results before merchants place orders for the next season.
AgriculturalResearchInstitute|TrialBarns|Trial Barns|Storage18 FarmBuilding10 Timber-14|Separate barns keep each harvest identifiable until the results are recorded.
WildlifeResearchSociety|ObservationHides|Observation Hides|Scouting17 Research9 Timber-13|Small shelters let observers spend long periods near undisturbed woodland.|watch|1|Commissioning a wildlife watch
WildlifeResearchSociety|FieldSightings|Field Sightings|Foraging14 Research13 March-14 Milestone:Influence15|A published sighting gives the society evidence for conservation appeals.|records|After a wildlife record is published
WildlifeResearchSociety|MigrationCorridors|Migration Corridors|Scouting15 Roadworks11 Quarrying-14|Surveyors guide new roads around paths used by migrating wildlife.
WildlifeResearchSociety|QuietPatrols|Quiet Patrols|Scouting17 Foraging10 March-14 Veterans:Training14|Experienced patrols teach recruits to move without disturbing their surroundings.
WildlifeResearchSociety|TrackLibraries|Track Libraries|Storage15 Research12 Trade-14 TeachingStaff:Scouting13|Teachers catalogue drawings of tracks for the next generation of fieldworkers.
WildlifeResearchSociety|HabitatWardens|Habitat Wardens|Recovery16 Foraging11 Timber-15 LowTrust:Happiness5|Wardens settle disputes over access to gathering grounds.
WildlifeResearchSociety|SeasonalExclusionZones|Seasonal Exclusion Zones|Food14 Growth11 Harvest-14 FullMeals:Research15|Researchers can study protected breeding grounds when food supplies permit.
WildlifeResearchSociety|CoastalCounts|Coastal Counts|Sailing16 Research11 Shipbuilding-14 Tools:Scouting14|Observers borrow small vessels and optical instruments to count coastal animals.
MyrmecologicalSociety|NestSurveyors|Nest Surveyors|Scouting16 Research10 Construction-14|Survey teams mark occupied ground before builders begin digging.|survey|1|Surveying for colonies
MyrmecologicalSociety|SeasonalColonyLedger|Seasonal Colony Ledger|Research17 Influence9 Harvest-14 Milestone:Foraging15|A full season of notes reveals where gatherers can work around protected nests.|seasons|After a colony observation season is completed
MyrmecologicalSociety|TrailSketches|Trail Sketches|Hauling15 Scouting12 March-14 TeachingStaff:Roadworks14|Students compare branching trails with the routes used by settlement carriers.
MyrmecologicalSociety|ProtectedMounds|Protected Mounds|Foraging16 Happiness4 Quarrying-15|Residents preserve nesting grounds and gather around their undisturbed margins.
MyrmecologicalSociety|ObservationLenses|Observation Lenses|Research16 Repairs10 Trade-14 Tools:Influence14|Instrument makers maintain small lenses for public demonstrations.
MyrmecologicalSociety|SoilDisturbanceMaps|Soil Disturbance Maps|FarmBuilding15 Research12 Construction-13 Displaced:Housebuilding14|Survey maps identify clear ground for fields and emergency housing.
MyrmecologicalSociety|MicrohabitatShelters|Microhabitat Shelters|Recovery15 CivicBuilding12 Timber-14|Shade structures protect observation sites and give visitors a place to rest.
MyrmecologicalSociety|NaturalistNotebooks|Naturalist Notebooks|Influence16 Storage10 Industry-13 Textiles:Research14|Cloth-bound notebooks protect field observations on repeated journeys.
ArchaeologicalExpedition|FieldCommissions|Field Commissions|Scouting16 March11 Trade-14|A standing expedition team can leave for a reported site at short notice.|team|2|Commissioning a field team
ArchaeologicalExpedition|TravellingExhibits|Travelling Exhibits|Influence17 Happiness4 Hauling-14 Milestone:Trade16|The first travelling exhibit opens a regular market for visiting households.|exhibits|After an artefact is exhibited
ArchaeologicalExpedition|PaddedTransitCases|Padded Transit Cases|Storage17 Recovery9 Materials-14 Textiles:Hauling15|Crews line transit cases to protect fragile objects on rough routes.
ArchaeologicalExpedition|PortableConservation|Portable Conservation|Repairs16 Research12 Trade-15 Tools:Materials14|An equipped team can stabilise recovered objects with materials already on site.
ArchaeologicalExpedition|ExpeditionGuides|Expedition Guides|Scouting17 Foraging12 Influence-14 Veterans:March14|Veterans advise guides on safe approaches to remote sites.
ArchaeologicalExpedition|ProvenanceRegisters|Provenance Registers|Research15 Influence11 Hauling-14 TeachingStaff:Trade13|Scholars trace each object to its place of discovery before public display.
ArchaeologicalExpedition|MobileStorehouses|Mobile Storehouses|Storage17 Hauling10 Construction-14 Fuel:March15|Reusable storage units let an expedition move between field sites.
ArchaeologicalExpedition|LocalCustodians|Local Custodians|Happiness5 CivicBuilding13 Trade-15 HighTrust:Influence15|Communities retain recovered objects in local halls and invite visitors on agreed terms.
LinguisticAcademy|ComparativeLexicons|Comparative Lexicons|Research16 Trade9 Industry-13|Specialists compile common terms used in trade and official correspondence.|lexicon|1|Compiling a lexicon
LinguisticAcademy|InterpretersAbroad|Interpreters Abroad|Influence17 Research10 Growth-14 Milestone:Trade16|An interpreted conversation establishes terms for subsequent commercial exchanges.|dialogues|After an interpreted dialogue
LinguisticAcademy|BilingualSchools|Bilingual Schools|Research15 Growth11 TaxDiscontent14 TeachingStaff:Happiness5|Teachers offer lessons in both the local language and that of newcomers.
LinguisticAcademy|PortInterpreters|Port Interpreters|Sailing16 Trade12 Storage-14 CommercialStaff:Hauling13|Interpreters help ship crews and dock workers agree where each load should go.
LinguisticAcademy|CourtTranslators|Court Translators|TaxDiscontent-14 Happiness5 Influence-13 LowTrust:Recovery13|Residents can explain grievances to a court in their preferred language.
LinguisticAcademy|RegionalGlossaries|Regional Glossaries|Scouting15 Research12 March-14|Surveyors pause to record place names and local descriptions of the terrain.
LinguisticAcademy|MultilingualSignage|Multilingual Signage|Roadworks16 Hauling11 Materials-14 Displaced:Recovery15|Wayfinding signs help carriers and displaced households locate essential services.
LinguisticAcademy|ApprenticeInterpreters|Apprentice Interpreters|Training15 Influence12 Trade-14 Veterans:Scouting13|Retired patrol leaders teach apprentices how to communicate on unfamiliar frontiers.
PhilosophyInstitute|EndowedChairs|Endowed Chairs|Research17 CivicBuilding9 TaxDiscontent14|Endowments give competing schools permanent teaching rooms.|school|1|Endowing a school
PhilosophyInstitute|RecordedDebates|Recorded Debates|Research15 Happiness4 Construction-13 Milestone:Influence16|Published debate records bring the institute's arguments to a wider public.|debates|After a debate is completed
PhilosophyInstitute|PracticalEthics|Practical Ethics|Recovery15 TaxDiscontent-12 Industry-14 LowTrust:Happiness5|Scholars spend working hours mediating disputes over care and public duties.
PhilosophyInstitute|SchoolsOfLogic|Schools of Logic|Research17 Training10 Growth-14 TeachingStaff:Industry14|Instructors teach apprentices to test an argument before changing workshop practice.
PhilosophyInstitute|PublicGardens|Public Gardens|Happiness6 CivicBuilding10 Materials-14|Open walks give rival schools a peaceful meeting place.
PhilosophyInstitute|CivicVirtueLectures|Civic Virtue Lectures|Influence16 Training10 Trade-14 Mobilised:Recovery15|Public lecturers ask recruits to consider their obligations to wounded neighbours.
PhilosophyInstitute|HouseholdDialogues|Household Dialogues|Growth15 Happiness4 Research-13 Displaced:Housebuilding15|Families host small discussion circles and organise shelter for displaced neighbours.
PhilosophyInstitute|TreasurySceptics|Treasury Sceptics|TaxDiscontent-13 Research12 Construction-14 HighTax:Influence14|Public spending plans face sustained questioning before a new building is approved.
ScientificExpeditionaryState|ExpeditionBudgets|Expedition Budgets|Scouting17 Hauling10 CivicBuilding-14|Field teams receive dedicated carriers and provisions for long journeys.|expedition|2|Financing an expedition
ScientificExpeditionaryState|ReturnSymposia|Return Symposia|Influence16 Research12 Industry-14 Milestone:Training16|Returning explorers train the next party using evidence from their journey.|returns|After a successful expedition returns
ScientificExpeditionaryState|AdvanceCamps|Advance Camps|March16 Recovery11 Storage-15 Displaced:Housebuilding14|Temporary field shelters can be adapted to receive displaced households.
ScientificExpeditionaryState|SurveyVessels|Survey Vessels|Sailing17 Shipbuilding11 Trade-15 Fuel:Scouting15|Specialist crews prepare research vessels for longer coastal surveys.
ScientificExpeditionaryState|SpecimenCouriers|Specimen Couriers|Hauling17 Research9 Food-13 Textiles:Storage15|Carriers wrap delicate finds for the journey to a permanent collection.
ScientificExpeditionaryState|FrontierProvisioning|Frontier Provisioning|Foraging18 March9 Trade-14 ShortMeals:Food15|Expeditions rely on local gathering and report food sources to settlements in need.
ScientificExpeditionaryState|EquipmentRegisters|Equipment Registers|Repairs16 Storage11 March-13 Tools:Scouting14|Survey parties check each instrument at departure and return.
ScientificExpeditionaryState|FieldCorrespondence|Field Correspondence|Research15 Influence12 Hauling-13 TeachingStaff:Happiness5|Teachers read expedition letters aloud to residents awaiting news.
InnovationRepublic|OpenChallengeNotices|Open Challenge Notices|Research15 Influence10 Materials-12|Public notices invite residents to submit a working solution to a shared problem.|challenge|1|Announcing a challenge
InnovationRepublic|PrizeDemonstrations|Prize Demonstrations|Happiness5 Trade12 Industry-13 Milestone:Research16|A winning demonstration gives other inventors a starting point for further study.|awards|After a prize is awarded
InnovationRepublic|HouseholdInventions|Household Inventions|Housebuilding16 Repairs11 Trade-15 Displaced:Construction15|Residents adapt everyday tools to the needs of families rebuilding homes.
InnovationRepublic|WorkshopJuries|Workshop Juries|Industry16 Research11 TaxDiscontent14 IndustrialStaff:Influence14|Working manufacturers sit on a public panel judging new devices.
InnovationRepublic|PrototypeGrants|Prototype Grants|Research17 Materials10 Storage-15 Surplus:Industry16|Cash reserves finance a production run for the most promising designs.
InnovationRepublic|AccessibleTools|Accessible Tools|Repairs16 Growth10 Trade-12 Tools:Training14|New tool designs help families maintain equipment and teach inexperienced workers.
InnovationRepublic|PublicDesignArchive|Public Design Archive|Storage17 Research12 Influence-14 TeachingStaff:CivicBuilding14|Teachers keep building plans available to any neighbourhood that can use them.
InnovationRepublic|UnsolvedProblemsBoard|Unsolved Problems Board|Research14 Happiness5 Industry-15 LowReserves:Materials15|Residents propose inexpensive alternatives when the treasury cannot fund elaborate solutions.
ExperimentalMethodSociety|ProtocolRegistry|Protocol Registry|Research16 Storage11 Construction-14|Researchers publish a procedure before work begins and retain a copy for independent review.|protocol|1|Registering a protocol
ExperimentalMethodSociety|IndependentConfirmation|Independent Confirmation|Research17 Influence10 Industry-15 Milestone:Repairs16|Once a result is repeated, maintenance crews can adopt the tested method.|replications|After a result is independently replicated
ExperimentalMethodSociety|ControlWorkshops|Control Workshops|Industry16 Materials10 Trade-14 IndustrialStaff:Research15|One workshop keeps the established method so new practices can be compared fairly.
ExperimentalMethodSociety|BlindReviewPanels|Blind Review Panels|TaxDiscontent-13 Research12 Influence-15 LowTrust:Happiness5|Reviewers assess proposals without knowing the identity of the author.
ExperimentalMethodSociety|NegativeResultsArchive|Negative Results Archive|Storage18 Research9 Trade-14 TeachingStaff:Materials14|Teachers use records of failed experiments to prevent costly repetitions.
ExperimentalMethodSociety|CalibrationSchedules|Calibration Schedules|Repairs17 Research11 Industry-15 Tools:Construction14|Instrument checks delay production but give builders more dependable measurements.
ExperimentalMethodSociety|IndependentFieldTrials|Independent Field Trials|Scouting17 Harvest10 Food-14 FullMeals:FarmBuilding15|Growers set aside a second plot to check a promising field result.
ExperimentalMethodSociety|EvidenceHearings|Evidence Hearings|Happiness5 Influence12 Research-14 HighTrust:Training13|Residents question investigators in public before instructors teach a new practice.
""";
}
