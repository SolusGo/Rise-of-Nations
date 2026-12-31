namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterScienceSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.PhysicsInstitute].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.ArchaeologicalSociety].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.GeologicalInstitute].PairBonus.Add(NationEffect.Quarrying, 0.13f);
        Governments[Government.MeteorologicalBureau].PairBonus.Add(NationEffect.Harvest, 0.11f);
        Governments[Government.OceanographicInstitute].PairBonus.Add(NationEffect.Sailing, 0.12f);
        Governments[Government.MathematicalAcademy].PairBonus.Add(NationEffect.Research, 0.12f);
        ReadSignatureGroup(additions,ScienceSignatures);
    }

    private const string ScienceSignatures = """
ResearchCollective|VisitingFellows|Visiting Fellows|Research14 CivicBuilding11 Trade-12|Guest scholars bring practical questions to the collective's meeting rooms.|fellowship|1|Awarding a fellowship
ResearchCollective|JointAuthorship|Joint Authorship|Research16 Happiness4 Influence-14 Milestone:Training15|After a successful collaboration, the authors teach recruits how to share difficult work.|projects|After a joint project is completed
ResearchCollective|InstrumentLibrary|Instrument Library|Storage15 Repairs11 Industry-14 Tools:Research13|A lending library keeps delicate instruments working across several projects.
ResearchCollective|CompetingProposals|Competing Proposals|Research17 Influence9 Happiness-5 TeachingStaff:Industry14|Faculty panels select promising workshop proposals at the cost of bruised professional pride.
AcademyOfEngineers|ChallengeExaminers|Challenge Examiners|Construction13 Research11 Repairs-12|Practical examinations draw experienced builders away from maintenance calls.|certify|1|Assessing an engineering challenge
AcademyOfEngineers|StampedDrawings|Stamped Drawings|Industry15 Materials12 Research-14 Milestone:Roadworks16|A certified design can be reused on distant stretches of road.|certificates|After an engineering project is certified
AcademyOfEngineers|FailureArchives|Failure Archives|Storage16 Repairs12 Construction-13 Steel:Fortification14|Engineers retain failed components and study how steel structures broke under load.
AcademyOfEngineers|ResidentEngineers|Resident Engineers|CivicBuilding16 Hauling10 March-12|Permanent site teams coordinate deliveries for complex public works.
AstronomersCircle|ObservatoryPatrons|Observatory Patrons|Research16 CivicBuilding10 TaxDiscontent13|Public subscriptions raise an observation tower above the settlement.|observatory|1|Establishing an observatory
AstronomersCircle|EpochTables|Epoch Tables|Research14 Scouting12 Industry-14 Milestone:Sailing17|Long runs of consistent sightings give navigators a dependable reference.|campaigns|After an observation campaign is completed
AstronomersCircle|EclipseGatherings|Eclipse Gatherings|Influence16 Happiness4 Harvest-13 HighTrust:Research14|Crowds leave fieldwork to observe predictions in the company of trusted scholars.
AstronomersCircle|PrecisionClockmakers|Precision Clockmakers|Industry15 Repairs11 Trade-13 Tools:Scouting14|Clockmakers supply surveyors with instruments for timing celestial observations.
BotanicalSociety|LivingCollections|Living Collections|Research14 FarmBuilding12 Materials-14|An enclosed garden gives scholars a permanent collection of regional plants.|garden|1|Establishing a conservation garden
BotanicalSociety|VarietyExchange|Variety Exchange|Harvest16 Trade10 Storage-13 Milestone:Food16|Growers distribute samples of newly catalogued varieties to local farms.|varieties|After a plant variety is catalogued
BotanicalSociety|OrchardWardens|Orchard Wardens|Foraging17 Recovery10 Timber-13 ShortMeals:Harvest14|Wardens protect fruit trees from logging and direct neighbours to ripe crops.
BotanicalSociety|PressedSpecimens|Pressed Specimens|Storage16 Research12 Hauling-14 TeachingStaff:Influence13|Teachers curate fragile dried specimens for visiting naturalists.
CartographersGuild|SurveyContracts|Survey Contracts|Scouting16 Roadworks9 Trade-12|Licensed mapmakers trace routes to new settlements before merchants arrive.|survey|1|Commissioning a map survey
CartographersGuild|ReciprocalAtlases|Reciprocal Atlases|Influence15 Scouting10 Research-13 Milestone:Trade16|An exchange of verified charts gives merchants reliable access to unfamiliar routes.|exchanges|After a verified map is exchanged
CartographersGuild|ContourSchools|Contour Schools|Research13 Construction12 Quarrying-14 TeachingStaff:Fortification14|Survey instructors teach builders how to fit works to steep hillsides.
CartographersGuild|PackMaps|Pack Maps|Hauling16 March10 Storage-12 Textiles:Scouting14|Folded cloth charts help carriers and patrols choose a shorter route.
InventorsUnion|DemonstrationModels|Demonstration Models|Research16 Industry11 Materials-14|Working models show manufacturers what a new mechanism can do.|prototype,drill|1|Developing a prototype
InventorsUnion|RoyaltyPools|Royalty Pools|Trade15 Happiness4 TaxDiscontent14 Milestone:Industry17|Shared royalties fund workshop improvements after the first licence is issued.|licences|After a production licence is issued
InventorsUnion|RepairPatents|Repair Patents|Repairs18 Materials9 Trade-14 Tools:Recovery13|Inventors publish repair methods for the tools needed in emergency work.
InventorsUnion|IndependentFabricators|Independent Fabricators|Industry16 Growth9 CivicBuilding-13 IndustrialStaff:Construction14|Small workshops take commissions for building parts from local families.
Technocracy|PracticalAppointments|Practical Appointments|Research13 Industry12 Influence-14|Candidates demonstrate their skill before assuming a technical post.|appointment,appoint-|1|Making a technical appointment
Technocracy|OfficeRecords|Office Records|TaxDiscontent-12 Storage13 Trade-14 Milestone:CivicBuilding17|A completed appointment supplies a record of what public works actually cost.|tenures|After a technical tenure is completed
Technocracy|TechnicalAppeals|Technical Appeals|Happiness5 Research12 Construction-16 LowTrust:Influence14|Residents may challenge technical decisions before work goes ahead.
Technocracy|CompetencyRotations|Competency Rotations|Training16 Repairs10 Industry-14 Veterans:Scouting13|Specialists rotate through maintenance posts and learn fieldcraft from former soldiers.
PhysicsInstitute|OpticalBench|Optical Bench|Research17 Scouting9 Materials-13|Careful polishing produces lenses for observation rooms and field telescopes.|instrument|1|Acquiring an instrument
PhysicsInstitute|RepeatedMeasurements|Repeated Measurements|Research16 Repairs11 Industry-15 Milestone:Influence16|Independent observations establish a reputation for reliable measurements.|replications|After an observation is replicated
PhysicsInstitute|PendulumStandards|Pendulum Standards|Construction15 Industry11 Trade-14 Tools:Roadworks13|A common time standard helps builders coordinate heavy lifts and road crews.
PhysicsInstitute|HeatEngines|Heat Engines|Industry18 Hauling10 Food-15 Fuel:Shipbuilding14|Experimental engines move heavy loads and find a second use in well-supplied yards.
PhysicsInstitute|QuietChambers|Quiet Chambers|CivicBuilding15 Research13 Happiness-5|Quiet observation rooms restrict noisy activity in surrounding streets.
PhysicsInstitute|PortChronometers|Port Chronometers|Trade14 Sailing11 Materials-12 CommercialStaff:Hauling14|Port merchants use synchronised clocks to arrange departures and onward freight.
PhysicsInstitute|StressModels|Stress Models|Fortification16 Repairs11 Quarrying-14 Steel:Construction15|Small structural models reveal where steel braces can carry a wall.
PhysicsInstitute|VisitingLectures|Visiting Lectures|Influence16 Research11 Industry-14 TeachingStaff:Happiness5|Public demonstrations take theorists out of workshops and into crowded lecture halls.
ArchaeologicalSociety|ExcavationPermits|Excavation Permits|Scouting15 Research11 Construction-14|New works pause while excavators establish a site's historical value.|excavate|1|Opening an excavation
ArchaeologicalSociety|ReconstructedCourtyards|Reconstructed Courtyards|CivicBuilding17 Happiness4 Materials-14 Milestone:Influence16|A restored site becomes a gathering place for visitors and residents.|restored|After a historical site is restored
ArchaeologicalSociety|StratigraphyLessons|Stratigraphy Lessons|Research16 Quarrying10 March-13 TeachingStaff:Scouting13|Students learn to read deposits before stonecutters open a new face.
ArchaeologicalSociety|SalvagedMasonry|Salvaged Masonry|Repairs17 Materials11 Industry-14 Displaced:Housebuilding16|Stone cleared from excavations is set aside for rebuilding damaged homes.
ArchaeologicalSociety|MuseumStores|Museum Stores|Storage18 Influence10 Trade-15|Recovered objects stay in guarded collections for public study.
ArchaeologicalSociety|OralSiteHistories|Oral Site Histories|Scouting14 Happiness5 Research-12 Veterans:Influence15|Residents identify forgotten sites and veterans recall earlier defences.
ArchaeologicalSociety|ConservationMortar|Conservation Mortar|Construction14 Repairs13 Harvest-14 Tools:Fortification15|Specialists develop mortar suitable for repairing weathered walls.
ArchaeologicalSociety|GuidedRuinWalks|Guided Ruin Walks|Trade15 Roadworks11 Quarrying-14 HighTrust:Growth13|Guides keep visitor trails open around areas protected from quarrying.
GeologicalInstitute|TerrainSections|Terrain Sections|Scouting15 Quarrying12 Roadworks-14|Geologists inspect exposed slopes before road builders close the cut.|geology|1|Surveying terrain
GeologicalInstitute|DocumentedVeins|Documented Veins|Research14 IronMining13 Trade-14 Milestone:Industry16|A recorded deposit gives manufacturers confidence to expand production.|deposits|After a deposit is documented
GeologicalInstitute|AggregateMaps|Aggregate Maps|Materials15 Roadworks12 Timber-13|Stone surveys identify sources of local aggregate for road crews.
GeologicalInstitute|FaultSurveys|Fault Surveys|Fortification15 Repairs13 Construction-15 Displaced:Recovery16|Inspectors flag unstable ground and advise families rebuilding after displacement.
GeologicalInstitute|SpecimenCabinets|Specimen Cabinets|Storage15 Research12 Industry-14 TeachingStaff:Influence14|Labelled samples give visiting scholars an accessible record of local rock.
GeologicalInstitute|CoreDrillers|Core Drillers|IronMining18 Scouting9 Materials-14 Tools:Quarrying14|Drillers look beneath surface deposits before committing a quarry crew.
GeologicalInstitute|SpringSurveys|Spring Surveys|Food14 FarmBuilding12 Industry-13 ShortMeals:Foraging13|Surveyors find water for farms and guide hungry households to fertile ground.
GeologicalInstitute|BedrockFoundations|Bedrock Foundations|Construction16 Housebuilding11 Hauling-14 Steel:Fortification13|Builders anchor homes and steel defences to exposed bedrock.
MeteorologicalBureau|ObservationPosts|Observation Posts|Scouting15 CivicBuilding11 Growth-13|Observation huts extend the bureau's reporting network into unsettled land.|station|1|Opening a weather station
MeteorologicalBureau|VerifiedForecasts|Seasonal Outlooks|Research16 Harvest10 Trade-14 Milestone:Influence15|Farmers bring neighbours to the bureau for its seasonal forecasts.|forecasts|After issuing a seasonal outlook
MeteorologicalBureau|GaleSignals|Gale Signals|Sailing16 Recovery11 Shipbuilding-12 Fuel:Scouting14|Crews watch for signal lamps marking a dangerous approach.
MeteorologicalBureau|FrostCalendars|Frost Calendars|Food14 Harvest13 Trade-15 ShortMeals:Storage16|Growers reserve late crops and increase stores before a lean winter.
MeteorologicalBureau|RainGauges|Rain Gauges|FarmBuilding17 Research9 Timber-12|Carpenters fit standard gauges around new fields for irrigation planning.
MeteorologicalBureau|SeasonalFreightTables|Seasonal Freight Tables|Hauling16 Storage11 March-14 CommercialStaff:Trade14|Merchants book shipments in favourable seasons and wait out uncertain crossings.
MeteorologicalBureau|StormShelters|Storm Shelters|Recovery16 Housebuilding12 Materials-15 Displaced:Happiness6|Temporary shelter plans give displaced families somewhere dry to gather.
MeteorologicalBureau|WeatherBalloons|Weather Balloons|Scouting18 Research10 Industry-13 Textiles:Influence13|Cloth envelopes carry instruments above the roofs in a public demonstration.
OceanographicInstitute|ResearchCruises|Research Cruises|Sailing15 Scouting12 Trade-14|Captains reserve space for investigators and their surveying equipment.|expedition|1|Launching a coastal expedition
OceanographicInstitute|SoundingCharts|Sounding Charts|Research14 Sailing13 Hauling-15 Milestone:Shipbuilding16|Completed voyages reveal how much draught the coastal yards can accommodate.|voyages|After a research voyage is completed
OceanographicInstitute|TidalWindows|Tidal Windows|Hauling16 Trade11 Storage-14 CommercialStaff:Sailing13|Merchants time deliveries to meet vessels at high water.
OceanographicInstitute|CoastalNurseries|Coastal Nurseries|Food14 Foraging13 Shipbuilding-15 ShortMeals:Recovery13|Protected coastal habitats supplement local diets during food shortages.
OceanographicInstitute|DeepWaterGear|Deep Water Gear|Industry15 Repairs12 Materials-15 Tools:Research14|Workshop crews maintain the instruments lowered into deeper water.
OceanographicInstitute|MarineArchives|Marine Archives|Storage17 Research11 Timber-14 TeachingStaff:Influence14|Teachers preserve drawings and observations for future visiting crews.
OceanographicInstitute|ShoalMarkers|Shoal Markers|Sailing17 Scouting10 Roadworks-13|Survey launches mark hidden shallows before turning to inland routes.
OceanographicInstitute|HarbourSampling|Harbour Sampling|CivicBuilding15 Recovery11 Trade-14 HighTrust:Happiness5|Public reports on coastal conditions reassure families living beside the harbour.
MathematicalAcademy|ProblemSeminars|Problem Seminars|Research16 Happiness4 Industry-13|Open problems draw skilled workers into evening discussions.|seminar|1|Holding a seminar
MathematicalAcademy|PlanningTheorems|Planning Theorems|Research14 Construction12 Trade-13 Milestone:Roadworks17|An accepted proof gives road planners a simpler way to compare alternative routes.|proofs|After a proof is accepted
MathematicalAcademy|PackingProblems|Packing Problems|Storage18 Hauling11 Research-15 CommercialStaff:Trade14|Market examples teach students to pack more cargo into a fixed space.
MathematicalAcademy|LandDivision|Land Division|Housebuilding16 FarmBuilding11 Growth-14 Displaced:Construction13|Surveyors lay out equitable plots for displaced families and growers.
MathematicalAcademy|ProjectiveDrawing|Projective Drawing|Construction16 CivicBuilding11 Repairs-13 Tools:Industry14|Geometric drawings let different workshops contribute parts to one building.
MathematicalAcademy|NavigationExercises|Navigation Exercises|Sailing16 Scouting12 Harvest-15 TeachingStaff:Research14|Trainee navigators solve practical problems in position and distance.
MathematicalAcademy|AllocationTables|Allocation Tables|TaxDiscontent-13 Materials12 Happiness-4 ShortMeals:Food15|Mathematicians publish strict rules for dividing scarce goods.
MathematicalAcademy|PublicConjectures|Public Conjectures|Influence16 Research10 TaxDiscontent13 HighTrust:Happiness5|Civic patrons reward residents who solve publicly posted problems.
""";
}
