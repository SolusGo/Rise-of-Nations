namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterNatureSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.WildlifeSanctuary].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.AnimalSanctuary].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.ConservationRepublic].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.NationalParkAuthority].PairBonus.Add(NationEffect.Trade, 0.11f);
        Governments[Government.ReforestationCommonwealth].PairBonus.Add(NationEffect.Timber, 0.11f);
        Governments[Government.ClimateCouncil].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.WaterConservationLeague].PairBonus.Add(NationEffect.Food, 0.11f);
        Governments[Government.RiverGuardians].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.SustainableCityState].PairBonus.Add(NationEffect.Housebuilding, 0.11f);
        Governments[Government.RenewableEnergyFederation].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.WildernessPreservationOrder].PairBonus.Add(NationEffect.Scouting, 0.12f);
        Governments[Government.EcologicalRestorationGuild].PairBonus.Add(NationEffect.Repairs, 0.12f);
        Governments[Government.EnvironmentalResearchRepublic].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.AnimalWelfareCommonwealth].PairBonus.Add(NationEffect.Recovery, 0.11f);
        ReadSignatureGroup(additions,NatureSignatures);
    }

    private const string NatureSignatures = """
ForestWardens|ForestPlans|Forest Plans|Timber17 Research13 Industry-16|Wardens survey standing timber before agreeing which plots may be cut.|plan|1|Drawing a forest plan
ForestWardens|HarvestCycles|Harvest Cycles|Materials16 Repairs11 Growth-14 Milestone:Timber16|The first full cycle gives foresters a record of sustainable yields.|cycles|After a forestry cycle is completed
ForestWardens|WoodlandBoundaries|Woodland Boundaries|Scouting16 Influence13 Construction-15 Early:Foraging16|Wardens mark woodland edges and identify foods that can be gathered without felling.
ForestWardens|OffcutExchanges|Offcut Exchanges|Industry16 Storage13 Timber-15 LowReserves:Materials17|Workshops trade offcuts to meet demand while protected stands recover.
WildlifeSanctuary|RefugeCharters|Refuge Charters|Influence17 Scouting12 Trade-16|Neighbouring households agree where displaced animals can find shelter.|refuge|1|Chartering a refuge
WildlifeSanctuary|RescueFieldNotes|Rescue Field Notes|Research16 Recovery13 Hauling-17 Milestone:Training16|The first rescue gives new keepers a record of how an animal responded to care.|rescues|After a rescue is completed
WildlifeSanctuary|QuietHabitatZones|Quiet Habitat Zones|Foraging17 Happiness4 Timber-16 LowTrust:Influence15|Residents guide walkers around sensitive ground and keep nearby woodland standing.
WildlifeSanctuary|WildlifeWagons|Wildlife Wagons|Hauling17 March11 Industry-17 Tools:Repairs15|Mobile teams take equipment to animals that cannot safely make the return journey.
WildlifeSanctuary|SeasonalFeedBanks|Seasonal Feed Banks|Storage18 Harvest11 Trade-14 ShortMeals:Food16|Keepers plan a separate fodder supply before the hardest part of the year.
WildlifeSanctuary|ReleaseSurveys|Release Surveys|Scouting17 Research11 Materials-14 TeachingStaff:Training15|Field tutors show volunteers how to recognise suitable conditions for release.
WildlifeSanctuary|NeighbouringPaddocks|Neighbouring Paddocks|FarmBuilding17 Growth11 Timber-16 Displaced:Recovery15|Families maintain spare enclosures for animals arriving from damaged settlements.
WildlifeSanctuary|HabitatLookouts|Habitat Lookouts|CivicBuilding16 Scouting12 Food-14 FullMeals:Happiness5|Keepers open staffed viewing shelters when the refuge can spare the labour.
AnimalSanctuary|ShelterFounders|Shelter Founders|CivicBuilding17 Recovery10 Materials-15|Local carers prepare a sheltered yard and agree who will staff it.|shelter|1|Opening a shelter
AnimalSanctuary|CareDiaries|Care Diaries|Training16 Research13 Trade-17 Milestone:Happiness5|An account of the first animal's care helps residents see the value of their contributions.|cared|After an animal is cared for
AnimalSanctuary|FosterHouseholds|Foster Households|Housebuilding16 Growth12 Food-15 Displaced:Recovery17|Families keep a small amount of spare space for animals needing temporary homes.
AnimalSanctuary|DonorVisits|Donor Visits|Influence17 Trade10 Research-16 LowTrust:TaxDiscontent-14|Visitors see how donations are used and can direct future gifts to specific needs.
AnimalSanctuary|CleanPens|Clean Pens|Repairs18 Recovery11 Timber-17 Tools:FarmBuilding15|Carpenters fit removable panels to make enclosures easier to clean.
AnimalSanctuary|FeedVolunteers|Feed Volunteers|Food16 Hauling13 Industry-15 ShortMeals:Foraging16|Volunteers collect suitable feed from nearby growers during lean periods.
AnimalSanctuary|BlanketDrives|Blanket Drives|Storage16 Happiness5 Trade-16 Textiles:Recovery16|Residents bring clean bedding to the shelter in exchange for a public account of its use.
AnimalSanctuary|YoungCarers|Young Carers|Training17 Growth12 Materials-16 TeachingStaff:Influence15|Experienced carers supervise first visits and teach young residents to handle animals gently.
ConservationRepublic|ProtectionGoals|Protection Goals|Research17 Influence12 Hauling-16|Surveyors help residents define a measurable target before seeking agreement.|target|1|Setting a protection target
ConservationRepublic|SignedBoundaries|Signed Boundaries|Scouting16 Growth13 Industry-15 Milestone:Influence17|A completed agreement gives negotiators a local example of protected land.|agreements|After a protection agreement runs its full term
ConservationRepublic|SharedAccessPaths|Shared Access Paths|Roadworks17 Recovery12 Timber-16 LowTrust:Happiness5|Residents retain agreed paths through land reserved for conservation.
ConservationRepublic|LandownerAssemblies|Landowner Assemblies|TaxDiscontent-15 Influence11 Research-16 HighTax:Trade14|Landholders debate the cost of protection and the terms of local access.
ConservationRepublic|CompactFarmPlots|Compact Farm Plots|FarmBuilding17 Harvest11 Growth-16 Tools:Food15|Growers improve established plots so the settlement can leave more land untouched.
ConservationRepublic|HabitatReaders|Habitat Readers|Training17 Foraging11 Industry-16 TeachingStaff:Research16|Naturalists teach survey teams to identify plants associated with a healthy site.
ConservationRepublic|VoluntarySetbacks|Voluntary Setbacks|Repairs16 Materials13 Construction-15 LowReserves:Housebuilding16|Builders reuse older foundations to keep new work clear of the protected boundary.
ConservationRepublic|RegionalCommitments|Regional Commitments|CivicBuilding16 Influence13 Trade-17 Displaced:TaxDiscontent-15|Officers help arriving households understand the local restrictions on new building.
NationalParkAuthority|ParkSurveyTeams|Park Survey Teams|Scouting17 CivicBuilding11 Harvest-15|Surveyors identify suitable ground for paths and visitor facilities.|park|1|Surveying a park
NationalParkAuthority|VisitorCounts|Visitor Counts|Research16 Influence13 Food-16 Milestone:Trade16|A completed tour gives local suppliers an indication of visitor demand.|tours|After a park tour is completed
NationalParkAuthority|TrailRepairs|Trail Repairs|Roadworks18 Repairs10 Industry-16 Tools:March15|Park teams maintain steep trails and replace worn footbridges.
NationalParkAuthority|GuidedWalks|Guided Walks|Foraging16 Training13 Trade-15 TeachingStaff:Happiness5|Guides teach small groups how to enjoy the park without disturbing wildlife.
NationalParkAuthority|GateLodges|Gate Lodges|Housebuilding18 Recovery11 Timber-15 Surplus:Trade16|Hosts provide modest rooms at the edge of the park for visitors arriving late.
NationalParkAuthority|RestingGrounds|Resting Grounds|Recovery17 Happiness4 Construction-15 FullMeals:Growth14|The park reserves open ground for quiet recreation instead of further building.
NationalParkAuthority|SeasonalWardens|Seasonal Wardens|Scouting16 March13 Industry-16 Veterans:Influence14|Experienced walkers help manage the busiest trails during the visitor season.
NationalParkAuthority|LocalCraftStalls|Local Craft Stalls|Trade17 Industry10 Materials-16 CommercialStaff:Hauling15|Small producers share stalls near the exit to sell local work to visitors.
ReforestationCommonwealth|SeedlingNurseries|Seedling Nurseries|FarmBuilding17 Timber12 Food-17|Growers set aside prepared beds for young trees before the planting season.|nursery|1|Opening a tree nursery
ReforestationCommonwealth|MeasuredStands|Measured Stands|Research16 Storage13 Trade-17 Milestone:Timber16|The first established stand gives crews a measure of how quickly trees return.|stands|After a stand of trees is established
ReforestationCommonwealth|YoungTreeGuards|Young Tree Guards|Repairs17 Materials12 Industry-16 Tools:FarmBuilding16|Workers fit reusable guards around young trees and mend them after bad weather.
ReforestationCommonwealth|MixedPlantings|Mixed Plantings|Foraging16 Harvest13 Growth-16 ShortMeals:Food15|Families plant edible species along the edges of recovering woodland.
ReforestationCommonwealth|CommunityPlanters|Community Planters|Training16 Happiness5 Hauling-17 LowTrust:Influence14|Residents raise trees together on land where earlier planting failed.
ReforestationCommonwealth|PlantingWagons|Planting Wagons|Hauling17 March12 Timber-17 Early:Scouting15|Crews carry seedlings and water to clearings beyond the first settlement.
ReforestationCommonwealth|RecoveryPlots|Recovery Plots|Materials17 Research11 Construction-14 IndustrialStaff:Repairs15|Workshops supply reclaimed materials while depleted sites are replanted.
ReforestationCommonwealth|CanopyLessons|Canopy Lessons|Training17 Research12 Trade-15 TeachingStaff:Foraging15|Students compare ground cover beneath stands of different ages.
ClimateCouncil|SeasonalCouncillors|Seasonal Councillors|Influence17 Research11 Industry-17|Representatives compare seasonal risks before agreeing a settlement plan.|climate|1|Convening the climate council
ClimateCouncil|SeasonReviews|Season Reviews|Storage17 Growth12 Scouting-16 Milestone:Recovery15|A season of recorded outcomes lets households improve the next recovery plan.|seasons|After a district passes a seasonal assessment
ClimateCouncil|CoolCourtyards|Cool Courtyards|Housebuilding17 Happiness5 Timber-16 FullMeals:Recovery14|Builders lay out shared shaded spaces beside family homes.
ClimateCouncil|HeatShiftRotas|Heat Shift Rotas|Recovery17 Training11 Industry-17 IndustrialStaff:Hauling15|Supervisors move the heaviest jobs to cooler parts of the working day.
ClimateCouncil|EmergencyGrainRooms|Emergency Grain Rooms|Storage18 Food12 Trade-17 ShortMeals:TaxDiscontent-15|Public stores reserve food for households facing a difficult season.
ClimateCouncil|ThawInspections|Thaw Inspections|Repairs18 Roadworks10 Research-16 Tools:Construction15|Inspectors identify washed-out roads before building crews return to work.
ClimateCouncil|SeasonalMeasurements|Seasonal Measurements|Research17 Scouting10 Hauling-16 TeachingStaff:Harvest16|Students compare conditions in distant fields to improve the timing of harvests.
ClimateCouncil|RelocationHearings|Relocation Hearings|CivicBuilding16 Recovery13 Growth-17 Displaced:Influence16|Councillors hear from displaced residents before choosing sites for replacement homes.
WaterConservationLeague|WaterBudgets|Water Budgets|Research17 Food11 Trade-17|Growers and households compare their needs before the league adopts a water allowance.|water|1|Adopting a water budget
WaterConservationLeague|SavingsStatements|Savings Statements|TaxDiscontent-14 Storage12 Growth-16 Milestone:Influence15|A verified saving gives the league evidence when it asks for another commitment.|savings|After water savings are recorded
WaterConservationLeague|RoofCisterns|Roof Cisterns|Housebuilding17 Storage11 Materials-16 Tools:Recovery15|Builders collect rainwater for household use beside new homes.
WaterConservationLeague|IrrigationTurns|Irrigation Turns|FarmBuilding16 Harvest13 March-15 ShortMeals:Food17|Growers agree when each plot can draw water during a poor season.
WaterConservationLeague|LeakInspectors|Leak Inspectors|Repairs18 Scouting11 Industry-17 LowReserves:Materials15|Inspection crews find damaged fittings before a whole section must be replaced.
WaterConservationLeague|SharedWashHouses|Shared Wash Houses|CivicBuilding17 Happiness4 Timber-15 Displaced:Growth15|Households share washing facilities when more families arrive than expected.
WaterConservationLeague|ReuseTrials|Reuse Trials|Research16 Industry13 Hauling-17 IndustrialStaff:Repairs15|Workshops experiment with safe ways to reuse cooling water and maintain their equipment.
WaterConservationLeague|PublicWellHours|Public Well Hours|Recovery16 Influence13 Trade-17 LowTrust:TaxDiscontent-14|Posted opening hours give every district a known time to collect water.
RiverGuardians|BasinSurveyors|Basin Surveyors|Scouting17 Research12 Trade-16|Teams compare river conditions above and below industrial settlements.|basin|1|Surveying the basin
RiverGuardians|ClearWaterReports|Clear Water Reports|Food17 Influence11 Industry-17 Milestone:Recovery16|Evidence of a cleaner reach helps households return to ordinary river use.|clean|After a working site records pollution of one or less
RiverGuardians|UpstreamHearings|Upstream Hearings|TaxDiscontent-14 Influence12 Hauling-15 LowTrust:Research15|Officials ask upstream workshops to account for the cost of water protection.
RiverGuardians|RiversideBuffers|Riverside Buffers|Foraging17 Food12 Timber-16 ShortMeals:Harvest15|Growers leave wooded strips between the river and cultivated ground.
RiverGuardians|WorkshopSettlingTanks|Workshop Settling Tanks|Construction16 Repairs13 Quarrying-17 IndustrialStaff:Materials15|Workshop crews maintain basins where solids can settle before water leaves the yard.
RiverGuardians|MonitoringBoats|Monitoring Boats|Sailing17 Scouting12 Trade-17 Tools:Research16|Light craft carry instruments between observation points along the river.
RiverGuardians|DownstreamClinics|Downstream Clinics|Recovery17 CivicBuilding11 Growth-14 Displaced:Happiness5|Public officers open rooms for families forced to leave affected reaches.
RiverGuardians|BridgeReadings|Bridge Readings|Roadworks17 Training12 Materials-16 TeachingStaff:Scouting15|Students use bridge crossings to compare the river at fixed locations.
SustainableCityState|CityStandards|City Standards|Research17 Housebuilding10 Trade-16|Surveyors measure space and access before approving the city's building rules.|standard|1|Adopting city standards
SustainableCityState|DistrictCertificates|District Certificates|Influence16 Recovery13 Industry-17 Milestone:Construction16|A district that meets the standard gives builders a practical example to follow.|districts|After a district meets the standard
SustainableCityState|SharedWalls|Shared Walls|Housebuilding18 Materials11 Timber-17 Tools:Repairs15|Builders share structural walls and coordinate maintenance between neighbours.
SustainableCityState|ShortSupplyStreets|Short Supply Streets|Hauling17 Roadworks12 Growth-16 CommercialStaff:Trade15|Markets and stores occupy the same streets to keep journeys short.
SustainableCityState|RoofGardens|Roof Gardens|Harvest16 Happiness5 Construction-17 ShortMeals:Food15|Residents tend small gardens on roofs that could otherwise support another storey.
SustainableCityState|NeighbourhoodHalls|Neighbourhood Halls|CivicBuilding16 Influence13 Industry-17 LowTrust:TaxDiscontent-14|A compact district shares meeting space for consultations and public services.
SustainableCityState|CourtyardWorkshops|Courtyard Workshops|Industry17 Storage11 March-16 IndustrialStaff:Materials15|Makers share store rooms and reclaim usable offcuts from adjoining yards.
SustainableCityState|InfillHousing|Infill Housing|Growth17 Repairs11 Quarrying-16 Displaced:Housebuilding15|Residents fit older buildings and vacant plots for incoming households.
RenewableEnergyFederation|PowerSurveyCrews|Power Survey Crews|Research16 Scouting13 Timber-16|Survey teams compare local conditions before recommending an energy source.|power|2|Commissioning a power survey
RenewableEnergyFederation|TransitionRecords|Transition Records|Training17 Repairs11 Trade-16 Milestone:Industry17|A completed transition leaves practical instructions for the next workshop.|transitions|After an energy transition is completed
RenewableEnergyFederation|MillraceRepairs|Millrace Repairs|Repairs18 Construction10 Food-14 Tools:Industry15|Engineers restore old water channels before fitting new machinery.
RenewableEnergyFederation|WindExposureMaps|Wind Exposure Maps|Scouting16 Research13 Harvest-17 Early:Construction16|Surveyors identify exposed sites before the first large workshops are built.
RenewableEnergyFederation|SharedPowerHouses|Shared Power Houses|CivicBuilding17 Industry10 Materials-17 IndustrialStaff:Hauling16|Neighbouring workshops share the work of maintaining a common power house.
RenewableEnergyFederation|ReserveDrives|Reserve Drives|Storage17 Recovery12 Trade-17 Fuel:Repairs15|Crews retain a small stock of conventional parts while new drives are tested.
RenewableEnergyFederation|LocalEnergyShares|Local Energy Shares|TaxDiscontent-14 Influence11 Research-15 LowTrust:Happiness5|Residents receive a public account of the benefits expected from local investment.
RenewableEnergyFederation|EngineerExchanges|Engineer Exchanges|Training16 March13 Hauling-14 TeachingStaff:Industry15|Engineers visit districts where the same equipment operates under different conditions.
WildernessPreservationOrder|CorridorMaps|Corridor Maps|Scouting18 Research10 Construction-16|Surveyors identify narrow links between larger areas of open ground.|corridor|1|Mapping a corridor
WildernessPreservationOrder|ConnectedHabitats|Connected Habitats|Foraging17 Influence12 Timber-16 Milestone:Recovery16|Wardens mark quiet resting places where the habitat corridor begins.|habitats|After the first habitat is marked
WildernessPreservationOrder|NarrowCrossings|Narrow Crossings|Roadworks16 Repairs13 Trade-17 Tools:March15|Crews maintain a few reliable crossings to keep traffic off the wider habitat.
WildernessPreservationOrder|WoodlandEasements|Woodland Easements|TaxDiscontent-14 Growth12 Timber-17 LowTrust:Influence15|Families agree to leave part of their land open to seasonal movement.
WildernessPreservationOrder|FieldShelters|Field Shelters|Recovery17 Housebuilding12 Materials-16 Displaced:Scouting15|Small shelters give wardens a place to rest while checking newly settled ground.
WildernessPreservationOrder|BoundaryLessons|Boundary Lessons|Training17 Influence10 Industry-14 TeachingStaff:Foraging15|Teachers help settlers recognise the edges of protected habitat.
WildernessPreservationOrder|CompactOutposts|Compact Outposts|Fortification17 Storage11 Quarrying-15 Mobilised:Hauling15|Wardens concentrate storage and defensive work on the settled side of a corridor.
WildernessPreservationOrder|HabitatWatches|Habitat Watches|Research17 March10 Food-15 Veterans:Scouting16|Veterans walk observation routes to record how new settlements affect wildlife.
EcologicalRestorationGuild|ReclamationAccounts|Reclamation Accounts|Materials17 Research12 Trade-17|Inspectors estimate the work required to bring a damaged district back into use.|restore|1|Opening a restoration fund
EcologicalRestorationGuild|ReopenedSites|Reopened Sites|Industry16 Recovery13 Growth-16 Milestone:Repairs16|Work on the first site establishes a sequence for restoring the next one.|sites|After a site is restored
EcologicalRestorationGuild|RubbleSorting|Rubble Sorting|Quarrying16 Materials13 Hauling-17 Tools:Construction16|Crews sort reusable stone on site before sending the rest away.
EcologicalRestorationGuild|WorkshopSurveys|Workshop Surveys|Scouting17 Repairs11 Timber-16 IndustrialStaff:Research15|Experienced workers inspect old buildings and record which fittings can be saved.
EcologicalRestorationGuild|GroundRecoveryBeds|Ground Recovery Beds|FarmBuilding17 Foraging11 Industry-15 Early:Harvest16|Growers establish trial beds before restoring a large plot to cultivation.
EcologicalRestorationGuild|ResidentsFirst|Residents First|Housebuilding17 Happiness4 Trade-16 Displaced:Recovery16|The guild prepares homes for displaced residents before taking further orders.
EcologicalRestorationGuild|SalvageInventories|Salvage Inventories|Storage18 Materials11 Research-15 LowReserves:Repairs16|Clerks keep a list of recovered fittings to avoid duplicate orders.
EcologicalRestorationGuild|RenewalApprentices|Renewal Apprentices|Training17 Repairs12 March-16 TeachingStaff:Industry15|Apprentices learn restoration work on a supervised section of a damaged yard.
EnvironmentalResearchRepublic|FieldStationGrants|Field Station Grants|Research17 CivicBuilding11 Materials-17|Local councils commit space and supplies to an observation team.|field|1|Establishing a field station
EnvironmentalResearchRepublic|RegionalStudies|Regional Studies|Scouting16 Training13 Trade-17 Milestone:Influence16|A completed study earns field workers a hearing when the district sets its priorities.|studies|After a field study finds no increase in pollution
EnvironmentalResearchRepublic|BaselinePlots|Baseline Plots|Research17 FarmBuilding10 Timber-15 Early:Harvest16|Agronomists keep a small plot unchanged to compare new methods against it.
EnvironmentalResearchRepublic|WorkerObservations|Worker Observations|Industry16 Training13 Research-16 IndustrialStaff:Repairs15|Workers learn to record wear on equipment and share it with field teams.
EnvironmentalResearchRepublic|IndependentCounts|Independent Counts|Scouting17 Influence12 Hauling-16 LowTrust:TaxDiscontent-14|Neighbouring districts check one another's figures before agreeing a common expense.
EnvironmentalResearchRepublic|SampleCarriers|Sample Carriers|Hauling18 Storage10 Growth-17 Tools:Research15|Crews carry protected samples from distant stations to a central collection.
EnvironmentalResearchRepublic|SeasonalAbstracts|Seasonal Abstracts|Training16 Research13 Food-16 TeachingStaff:Influence15|Lecturers prepare short accounts of the year's findings for local residents.
EnvironmentalResearchRepublic|FoodSecurityHearings|Food Security Hearings|Food17 TaxDiscontent-11 Industry-15 ShortMeals:Foraging16|Councils ask field teams which resources can meet a temporary shortage.
AnimalWelfareCommonwealth|LivestockInspectors|Livestock Inspectors|Training17 Influence12 Trade-17|Inspectors learn to recognise poor conditions before visiting local farms.|welfare|1|Establishing welfare oversight
AnimalWelfareCommonwealth|InspectionDiaries|Inspection Diaries|Research16 Repairs13 Hauling-17 Milestone:Recovery16|A completed inspection gives stock keepers practical guidance for the next care visit.|inspections|After a welfare inspection is completed
AnimalWelfareCommonwealth|ShadedEnclosures|Shaded Enclosures|FarmBuilding17 Recovery12 Timber-17 FullMeals:Growth15|Growers provide resting space and regular care for animals in hot weather.
AnimalWelfareCommonwealth|FeedStandards|Feed Standards|Food17 Harvest11 Storage-16 ShortMeals:Foraging14|Keepers plan dependable feed supplies before expanding their herds.
AnimalWelfareCommonwealth|HumaneHandling|Humane Handling|Training17 March11 Industry-16 TeachingStaff:Happiness5|Practical classes show residents how to move animals calmly between pens.
AnimalWelfareCommonwealth|CommonVeterinaryRooms|Common Veterinary Rooms|CivicBuilding17 Recovery12 Materials-17 Displaced:Influence15|Shared facilities allow visiting carers to help newly arrived households with livestock.
AnimalWelfareCommonwealth|QuietLoadingAreas|Quiet Loading Areas|Hauling16 Repairs13 Trade-17 Tools:FarmBuilding15|Carpenters maintain secure ramps and separate waiting areas near farm gates.
AnimalWelfareCommonwealth|PublicCareReviews|Public Care Reviews|TaxDiscontent-15 Happiness4 Research-15 LowTrust:Influence15|Residents question inspectors about the cost and results of welfare visits.
""";
}
