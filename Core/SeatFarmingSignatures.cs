namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterFarmingSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.FarmingCommune].PairBonus.Add(NationEffect.Storage, 0.12f);
        Governments[Government.PastoralKingdom].PairBonus.Add(NationEffect.March, 0.11f);
        Governments[Government.GrainRepublic].PairBonus.Add(NationEffect.Storage, 0.13f);
        Governments[Government.RiceFederation].PairBonus.Add(NationEffect.Harvest, 0.12f);
        Governments[Government.VineyardConfederacy].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.PlantationCouncil].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.BeekeepersCommonwealth].PairBonus.Add(NationEffect.Harvest, 0.11f);
        Governments[Government.AgriculturalCooperative].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.AgriculturalExportState].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.PermacultureSociety].PairBonus.Add(NationEffect.Foraging, 0.12f);
        Governments[Government.SeedPreservationUnion].PairBonus.Add(NationEffect.Storage, 0.12f);
        Governments[Government.LivestockRepublic].PairBonus.Add(NationEffect.Trade, 0.11f);
        Governments[Government.IrrigationKingdom].PairBonus.Add(NationEffect.FarmBuilding, 0.12f);
        Governments[Government.GreenhouseFederation].PairBonus.Add(NationEffect.Food, 0.12f);
        Governments[Government.MountainFarmingLeague].PairBonus.Add(NationEffect.Roadworks, 0.12f);
        Governments[Government.MushroomCultivationGuild].PairBonus.Add(NationEffect.Harvest, 0.11f);
        Governments[Government.OrchardMonastery].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.HarvestFestivalRepublic].PairBonus.Add(NationEffect.Happiness, 5f);
        ReadSignatureGroup(additions,FarmingSignatures);
    }

    private const string FarmingSignatures = """
AgrarianUnion|FieldAgreements|Field Agreements|Harvest16 Training11 Trade-15|Districts agree which crews will help each field before grain ripens.|accord|1|Agreeing a regional labour pact
AgrarianUnion|HarvestSettlements|Harvest Settlements|Food15 Happiness4 Storage-14 Milestone:Hauling16|After neighbours honour a harvest pact, carriers agree to serve both districts.|harvests|After a harvest pact is fulfilled
AgrarianUnion|SeasonalLodgers|Seasonal Lodgers|Housebuilding15 Growth10 Timber-13 Displaced:Harvest16|Spare rooms bring displaced households within reach of seasonal work.
AgrarianUnion|SharedThreshingFloors|Shared Threshing Floors|FarmBuilding16 Materials10 Industry-13 Tools:Storage14|Growers equip one threshing floor for several neighbouring farms.
OrchardLeague|SuccessionGrafts|Succession Grafts|Research15 FarmBuilding12 Trade-14|Elder growers mark promising branches for the next generation.|graft|1|Arranging orchard grafts
OrchardLeague|VintageNotebooks|Vintage Notebooks|Harvest16 Research10 Timber-13 Milestone:Trade15|Records of repeated yields give fruit buyers confidence in future deliveries.|vintages|After a multiyear crop is harvested
OrchardLeague|FruitDryingRacks|Fruit Drying Racks|Storage16 Food12 Materials-14 ShortMeals:Recovery15|Families set aside dried fruit for seasons when meals fall short.
OrchardLeague|ShelterBelts|Shelter Belts|Foraging16 Recovery10 Quarrying-14 FullMeals:Growth15|Orchard margins shelter visitors and provide additional gathering space.
FarmingCommune|GranaryRotas|Granary Rotas|Storage17 Training11 Trade-15|Households rotate through weighing, recording and guarding communal stores.|rota|1|Drawing up a granary rota
FarmingCommune|CommonMeasures|Common Measures|Food16 TaxDiscontent-10 Growth-14 Milestone:Happiness5|A complete contribution round shows that every household uses the same measure.|rounds|After a communal deposit round
FarmingCommune|HarvestBrigades|Harvest Brigades|Harvest18 March9 Recovery-14 FullMeals:Hauling15|Well-fed crews hurry between fields and help carry the crop.
FarmingCommune|FarmhouseDormitories|Farmhouse Dormitories|FarmBuilding16 Housebuilding12 Timber-15 Displaced:Growth14|Shared quarters make room for families joining the commune.
FarmingCommune|CommonGroundRules|Common Ground Rules|Happiness5 Foraging12 Construction-14 LowTrust:Influence15|Public meetings protect agreed access to verges and uncultivated plots.
FarmingCommune|CollectiveToolCare|Collective Tool Care|Repairs16 Materials12 Harvest-14 Tools:Industry15|A common repair day extends the working life of shared equipment.
FarmingCommune|GrainKitchen|Grain Kitchen|Food17 Recovery10 Trade-14 ShortMeals:Happiness5|Shared ovens give hungry households a dependable place to eat.
FarmingCommune|StorehouseReceipts|Storehouse Receipts|Storage16 Trade12 Influence-15 CommercialStaff:Hauling14|Merchants accept grain receipts when organising deliveries.
PastoralKingdom|PasturePermits|Pasture Permits|Foraging16 Influence11 FarmBuilding-14|The crown marks seasonal grazing grounds before growers fence new fields.|permit|1|Issuing a grazing permit
PastoralKingdom|SeasonalDroves|Seasonal Droves|March16 Food11 Storage-14 Milestone:Growth15|A successful herd move establishes a route for families following the animals.|moves|After a seasonal herd transfer
PastoralKingdom|RoyalDroveRoads|Royal Drove Roads|Roadworks16 Hauling12 Harvest-14|Drovers receive wide lanes through cultivated districts.
PastoralKingdom|WinterFodder|Winter Fodder|Storage17 Recovery11 Trade-14 ShortMeals:Food16|Keepers reserve feed to protect the herd through a difficult winter.
PastoralKingdom|WoolTithes|Wool Tithes|Materials15 Influence11 TaxDiscontent14 Textiles:Trade16|The court claims a share of wool and sells surplus cloth abroad.
PastoralKingdom|WatchShepherds|Watch Shepherds|Scouting17 Foraging11 Industry-15 Veterans:Training14|Retired patrol leaders teach shepherds to read distant movement.
PastoralKingdom|TravellingHouseholds|Travelling Households|Growth15 March11 Construction-14 Displaced:Recovery15|Herders share equipment and shelter with families on the move.
PastoralKingdom|PastureFairs|Pasture Fairs|Trade17 Happiness4 Storage-15 CommercialStaff:Hauling15|Seasonal markets bring buyers and carriers to the herd.
GrainRepublic|GrainEnvoys|Grain Envoys|Influence16 Trade11 Industry-14|Delegates negotiate the quantities and timing of grain deliveries.|embassy,negotiation|1|Guaranteeing a grain shipment
GrainRepublic|ShipmentGuarantees|Shipment Guarantees|Hauling17 Storage10 Growth-14 Milestone:Influence16|A confirmed shipment establishes the republic's reputation for reliable supply.|shipments|After a grain shipment is confirmed
GrainRepublic|EmergencySilos|Emergency Silos|Storage18 Food12 Trade-16 ShortMeals:Recovery15|Reserve grain stays near households likely to miss meals.
GrainRepublic|PublicWeighhouses|Public Weighhouses|CivicBuilding16 TaxDiscontent-11 Materials-14 CommercialStaff:Trade15|Buyers and growers can witness each load being weighed.
GrainRepublic|MillingConcessions|Milling Concessions|Industry16 Harvest12 TaxDiscontent14 Tools:Food15|Equipped millers receive first access to the season's grain.
GrainRepublic|PortElevators|Port Elevators|Storage16 Sailing12 Timber-14 Fuel:Hauling16|Powered equipment moves grain between ships and harbour stores.
GrainRepublic|DomesticPriority|Domestic Priority|Food17 Happiness4 Trade-16 ShortMeals:Storage16|Households buy first when the export season overlaps a shortage.
GrainRepublic|ReserveAuditors|Reserve Auditors|Research16 TaxDiscontent-11 Harvest-14 LowTrust:Influence15|Independent counters publish what remains after the harvest levy.
RiceFederation|PaddySluices|Paddy Sluices|FarmBuilding17 Repairs11 Materials-15|Water crews fit control gates along the edges of new fields.|sluice|1|Installing a paddy sluice
RiceFederation|SharedFloodingCalendar|Shared Flooding Calendar|Harvest17 Food10 Trade-14 Milestone:Growth14|A completed irrigation cycle lets several households plan the next planting together.|cycles|After an irrigated crop cycle
RiceFederation|ChannelWalkers|Channel Walkers|Scouting15 Repairs12 Industry-14 Tools:FarmBuilding15|Inspectors carry tools along the channels and repair damaged banks.
RiceFederation|TransplantingTeams|Transplanting Teams|Training16 Harvest11 Recovery-14 FullMeals:March14|Seasonal crews practise moving quickly between prepared fields.
RiceFederation|EmbankmentCrews|Embankment Crews|Fortification16 Construction11 Quarrying-14 Displaced:Housebuilding15|Builders use their experience maintaining banks to protect new homes.
RiceFederation|WaterShareCourts|Water Share Courts|TaxDiscontent-14 Happiness5 CivicBuilding-15 LowTrust:Influence14|A local hearing gives downstream households a voice in water disputes.
RiceFederation|DrySeasonStores|Dry Season Stores|Storage18 Food11 Growth-14 ShortMeals:Hauling15|Carriers distribute stored rice while the fields await water.
RiceFederation|PaddyFootbridges|Paddy Footbridges|Roadworks17 March10 Timber-14 CommercialStaff:Trade15|Raised crossings let growers reach market without trampling wet fields.
VineyardConfederacy|TastingPanels|Tasting Panels|Research15 Trade12 Harvest-15|Growers set aside part of each crop for independent tasting.|tasting|1|Certifying harvest quality
VineyardConfederacy|RegionalLabels|Regional Labels|Influence16 Storage11 Industry-14 Milestone:Trade16|A certified vintage gives a district a recognised mark of origin.|labels|After a vintage label is issued
VineyardConfederacy|TerraceTrellises|Terrace Trellises|FarmBuilding16 Harvest11 Timber-15 Tools:Repairs14|Specialist crews maintain wooden supports across sloping vineyards.
VineyardConfederacy|CellarMasters|Cellar Masters|Storage18 Training10 Trade-13 TeachingStaff:Research15|Experienced keepers teach apprentices to compare vintages kept in reserve.
VineyardConfederacy|PickingWindows|Picking Windows|Harvest17 March10 Recovery-14 FullMeals:Hauling14|Pickers call for carriers as soon as the fruit is ready.
VineyardConfederacy|GrowerAssemblies|Grower Assemblies|Happiness5 Influence13 Research-14 LowTrust:TaxDiscontent-13|Neighbouring growers settle quality disputes in public.
VineyardConfederacy|CooperContracts|Cooper Contracts|Industry16 Timber12 Storage-14 Tools:Trade14|The confederacy reserves timber and trained coopers for export containers.
VineyardConfederacy|HarvestGuests|Harvest Guests|Trade16 Growth10 Food-14 Surplus:Happiness5|Prosperous vineyards invite visitors to stay with local families.
PlantationCouncil|EstateCharters|Estate Charters|TaxDiscontent-14 FarmBuilding11 Trade-14|Council clerks publish access terms before an estate hires workers.|charter|1|Preparing an estate access charter
PlantationCouncil|LeaseReviews|Lease Reviews|Research15 Happiness5 Harvest-14 Milestone:Growth15|A fulfilled estate agreement gives families confidence to settle.|leases|After an estate agreement is fulfilled
PlantationCouncil|WorkerCottages|Worker Cottages|Housebuilding17 Recovery11 Materials-15 Displaced:Happiness5|Estate owners set aside well-maintained rooms for seasonal households.
PlantationCouncil|BreakSchedules|Break Schedules|Recovery17 Happiness5 Industry-16 FullMeals:Harvest14|Supervised pauses help well-fed field crews sustain long harvests.
PlantationCouncil|IndependentPayClerks|Independent Pay Clerks|TaxDiscontent-13 Influence11 Trade-15 Arrears:Recovery16|Clerks record outstanding wages away from estate supervision.
PlantationCouncil|RoadEasements|Road Easements|Roadworks16 Hauling13 Harvest-15 CommercialStaff:Trade14|Public rights of way preserve market access through large fields.
PlantationCouncil|KitchenAllotments|Kitchen Allotments|Food15 FarmBuilding12 Timber-14 ShortMeals:Foraging15|Workers cultivate small food plots beside the main crop.
PlantationCouncil|ForemanTraining|Foreman Training|Training16 Repairs10 Growth-14 Tools:Industry15|Supervisors learn to identify faulty equipment before assigning a crew.
BeekeepersCommonwealth|ApiaryGrants|Apiary Grants|FarmBuilding16 Foraging11 Materials-14|Growers set aside flowering margins and shared spaces for hives.|hives,hive|1|Establishing or moving an apiary
BeekeepersCommonwealth|HoneyMarkets|Honey Markets|Trade15 Food12 Storage-14 Milestone:Happiness5|The first seasonal harvest brings residents together around a new local market.|honey|After a honey harvest
BeekeepersCommonwealth|PollinationRoutes|Pollination Routes|Harvest17 March10 Trade-14 FullMeals:Growth14|Keepers move between flowering plots to cover the growing district.
BeekeepersCommonwealth|MeadowAgreements|Meadow Agreements|Foraging18 Influence9 Timber-14 HighTrust:Harvest15|Trusted neighbours protect flowering ground from clearance.
BeekeepersCommonwealth|WaxWorkshops|Wax Workshops|Industry16 Materials11 Food-14 Tools:Repairs15|Small workshops use wax for fittings and protective coatings.
BeekeepersCommonwealth|HiveShelters|Hive Shelters|Repairs17 FarmBuilding10 Timber-14 Textiles:Recovery14|Keepers fit shade cloth and repair weathered covers before the season.
BeekeepersCommonwealth|SeasonalObservers|Seasonal Observers|Research16 Scouting10 Harvest-13 TeachingStaff:Influence15|Trainees record seasonal flowering patterns for visiting growers.
BeekeepersCommonwealth|FamilyHoneyStores|Family Honey Stores|Storage16 Growth11 Trade-14 ShortMeals:Food16|Local families reserve part of each harvest for leaner months.
AgriculturalCooperative|MachineryTimetables|Machinery Timetables|Hauling15 FarmBuilding13 Trade-14|The cooperative allocates machine time before crews leave the depot.|calendar|1|Scheduling shared equipment
AgriculturalCooperative|SharedOperators|Shared Operators|Training16 Harvest12 Industry-15 Milestone:Repairs16|A completed shift gives the next operator a record of maintenance needs.|shifts|After a machinery shift is completed
AgriculturalCooperative|EquipmentSheds|Equipment Sheds|Storage18 Repairs10 Timber-14 Tools:FarmBuilding14|Sheltered benches let mechanics prepare shared implements between shifts.
AgriculturalCooperative|FuelShares|Fuel Shares|Hauling17 Harvest10 Storage-15 Fuel:Industry16|Members reserve power for the next field before releasing fuel to workshops.
AgriculturalCooperative|BreakdownPool|Breakdown Pool|Repairs18 Materials11 Trade-15 LowReserves:Recovery15|Contributed parts keep emergency repairs affordable when funds run short.
AgriculturalCooperative|FieldAccessLanes|Field Access Lanes|Roadworks17 March11 FarmBuilding-15|Wide lanes take land out of cultivation so crews can move between plots.
AgriculturalCooperative|MemberInduction|Member Induction|Training15 Happiness5 Industry-15 TeachingStaff:Research14|Experienced operators welcome new members with practical demonstrations.
AgriculturalCooperative|HarvestPriorityLists|Harvest Priority Lists|Food16 TaxDiscontent-11 Influence-13 ShortMeals:Harvest16|Fields feeding hungry households receive the earliest available machine shifts.
AgriculturalExportState|SurplusSurveys|Surplus Surveys|Research16 Scouting10 Harvest-14|Inspectors compare field output with the food needed at home.|survey|1|Surveying export supplies
AgriculturalExportState|QuotaCertificates|Quota Certificates|Influence16 Hauling11 Storage-14 Milestone:Trade16|A fulfilled quota earns growers standing with distant buyers.|quotas|After an export quota is fulfilled
AgriculturalExportState|NutritionFloor|Nutrition Floor|Food17 Growth10 Trade-15 ShortMeals:Happiness5|Families retain a protected food share before merchants fill export orders.
AgriculturalExportState|PortGranaries|Port Granaries|Storage17 Sailing11 Materials-14 CommercialStaff:Hauling16|Waterfront stores collect outgoing loads close to waiting ships.
AgriculturalExportState|ExportGrading|Export Grading|Trade17 Research10 Food-14 IndustrialStaff:Materials13|Packing houses sort consignments by quality before sale.
AgriculturalExportState|ColdFreight|Cold Freight|Hauling16 Storage12 Industry-14 Fuel:Trade16|Carriers reserve fuel for longer journeys with perishable goods.
AgriculturalExportState|SeasonalContracts|Seasonal Contracts|Harvest17 Training10 Growth-14 FullMeals:Influence14|Experienced harvesters move between contracts after households have eaten.
AgriculturalExportState|AlternativeBuyers|Alternative Buyers|Trade16 March11 Research-15 LowReserves:Hauling15|Travelling agents find immediate buyers for crops awaiting collection.
PermacultureSociety|MulchExchanges|Mulch Exchanges|Materials15 FarmBuilding12 Trade-14|Growers share ground cover made from unused plant material.|mulch|1|Renewing the soil
PermacultureSociety|CompanionPlots|Companion Plots|Harvest16 Food12 Timber-14 Milestone:Growth15|A working combination of crops gives households a model for new plots.|guilds|After complementary crops are established
PermacultureSociety|EdibleBorders|Edible Borders|Foraging17 Food11 Construction-15 ShortMeals:Recovery15|Families gather along field boundaries protected from building work.
PermacultureSociety|RotatingGroundCover|Rotating Ground Cover|Recovery15 Harvest12 Industry-14 TeachingStaff:Research14|Teachers compare how quickly different planted areas recover.
PermacultureSociety|GravityWatering|Gravity Watering|FarmBuilding16 Roadworks11 Quarrying-14 Tools:Repairs15|Crews follow the natural slope when laying low-maintenance water lines.
PermacultureSociety|CommunityNurseries|Community Nurseries|Growth15 Happiness5 Storage-14 Displaced:FarmBuilding16|Neighbourhood growers share young plants with newly arrived families.
PermacultureSociety|ForestGardens|Forest Gardens|Foraging18 Timber10 Harvest-15 FullMeals:Materials14|Growers alternate fruiting trees with carefully managed woodland.
PermacultureSociety|HandToolExchange|Hand Tool Exchange|Repairs17 Materials11 Industry-15 LowReserves:Training15|When new equipment is unaffordable, neighbours teach one another basic repairs.
SeedPreservationUnion|SeedArchives|Seed Archives|Storage17 Research12 Materials-15|Curators preserve samples in separately labelled containers.|archive|1|Preserving a seed library
SeedPreservationUnion|RecoveryPlantings|Recovery Plantings|FarmBuilding17 Growth11 Trade-14 Milestone:Harvest16|A replanted field demonstrates which saved varieties can restore production.|recoveries|After a failed field is replanted
SeedPreservationUnion|NeighbourSeedLoans|Neighbour Seed Loans|Food17 Happiness5 Storage-14 ShortMeals:Hauling16|Households deliver part of their seed stock to neighbours with poor crops.
SeedPreservationUnion|IsolatedTestBeds|Isolated Test Beds|Research16 Harvest11 Construction-14 Tools:FarmBuilding15|Small fenced plots keep different varieties identifiable.
SeedPreservationUnion|DuplicateCollections|Duplicate Collections|Storage18 Influence10 Trade-14 CapitalLost:Food16|A distant copy of the collection can resupply farms after losing the capital.
SeedPreservationUnion|SeedHistories|Seed Histories|Research15 Influence12 Industry-14 TeachingStaff:Growth14|Teachers record the families and places associated with each variety.
SeedPreservationUnion|TravellingCollectors|Travelling Collectors|Scouting17 Foraging10 Growth-14 CommercialStaff:Trade15|Collectors seek unfamiliar crops along working merchant routes.
SeedPreservationUnion|DryingRooms|Drying Rooms|CivicBuilding16 Storage12 Timber-14 Fuel:Recovery14|Warm, covered rooms keep vital reserves ready for emergency use.
LivestockRepublic|StockFairs|Stock Fairs|Trade16 FarmBuilding12 Timber-15|Market organisers fit temporary livestock pens beside working farms.|market|1|Organising a stock fair
LivestockRepublic|RecordedSales|Recorded Sales|Research14 Hauling13 Trade-14 Milestone:Influence16|Completed sales provide a trusted record of fair market values.|sales|After a livestock sale
LivestockRepublic|FeedRations|Feed Rations|Food16 Storage11 Growth-14 ShortMeals:Recovery15|Tighter feed allocations protect household stores during shortages.
LivestockRepublic|DrovingContracts|Droving Contracts|March17 Scouting10 Industry-14 Veterans:Training15|Experienced escorts teach handlers how to reach market over unfamiliar ground.
LivestockRepublic|MarketWateringPoints|Market Watering Points|Recovery16 Roadworks11 Materials-14 FullMeals:Happiness5|Road crews install rest stops beside major market routes.
LivestockRepublic|CommonGrazingCourts|Common Grazing Courts|Happiness5 TaxDiscontent-12 Trade-15 LowTrust:Influence15|Market towns hear complaints about unequal access to pasture.
LivestockRepublic|StableBuilders|Stable Builders|FarmBuilding17 Repairs10 Timber-15 Tools:Construction14|Joiners use repeated stall designs to build and maintain shelters.
LivestockRepublic|WinterHerdCounts|Winter Herd Counts|Research16 Storage11 Harvest-15 TeachingStaff:Food14|Students compare winter numbers with the feed remaining in reserve.
IrrigationKingdom|CanalRights|Canal Rights|Influence16 FarmBuilding10 Trade-14|Royal clerks assign turns at each branch of the canal.|rights|1|Allocating canal access
IrrigationKingdom|DownstreamDeliveries|Downstream Deliveries|Harvest16 Repairs12 Industry-15 Milestone:Happiness5|A completed water delivery demonstrates that distant farms can rely on the crown.|turns|After an irrigation turn is delivered
IrrigationKingdom|ChannelMasons|Channel Masons|Quarrying16 Construction12 Timber-15 Tools:Repairs14|Masons fit stone linings and mend damaged gates.
IrrigationKingdom|GatehouseRecords|Gatehouse Records|Storage15 Research12 Trade-15 TeachingStaff:Influence14|Apprentices record the dates and districts served by each gate.
IrrigationKingdom|TowpathContracts|Towpath Contracts|Roadworks16 Hauling11 FarmBuilding-14 CommercialStaff:Trade15|Canal-side land is reserved for carriers and merchants.
IrrigationKingdom|DroughtPriorities|Drought Priorities|Food17 TaxDiscontent-10 Growth-14 ShortMeals:Harvest16|The crown directs scarce water toward the fields feeding its hungriest districts.
IrrigationKingdom|FloodRefuge|Flood Refuge|Recovery17 Fortification10 Trade-14 Displaced:Housebuilding15|Raised structures provide shelter while households rebuild.
IrrigationKingdom|DistrictWaterCouncils|District Water Councils|Happiness5 Research11 Influence-14 LowTrust:TaxDiscontent-14|Local representatives compare allocations before petitioning the crown.
GreenhouseFederation|GlazingCrews|Glazing Crews|FarmBuilding17 Repairs12 Materials-16|Specialist fitters install and maintain transparent growing shelters.|glaze|1|Glazing a greenhouse
GreenhouseFederation|ProtectedBatches|Protected Batches|Harvest17 Storage11 Industry-15 Milestone:Food16|The first sheltered crop shows families how to extend the growing season.|batches|After a sheltered crop is harvested
GreenhouseFederation|HeatAgreements|Heat Agreements|Food16 Industry10 Trade-14 Fuel:Harvest17|Growers share heating equipment when fuel stocks permit.
GreenhouseFederation|FrameSalvage|Frame Salvage|Materials16 Repairs12 Construction-15 Steel:FarmBuilding16|Reusable steel frames pass between shelters at the end of a season.
GreenhouseFederation|VentilationRounds|Ventilation Rounds|Recovery15 Research12 Harvest-15 Tools:Repairs15|Growers inspect working conditions and service the roof mechanisms.
GreenhouseFederation|SeedlingDeliveries|Seedling Deliveries|Hauling17 Growth10 Storage-14 Displaced:FarmBuilding15|Young plants travel first to households establishing new plots.
GreenhouseFederation|WinterProduceStalls|Winter Produce Stalls|Trade16 Happiness5 Food-15 CommercialStaff:Hauling15|Market agents arrange winter delivery of protected produce.
GreenhouseFederation|SchoolGlasshouses|School Glasshouses|Research16 CivicBuilding11 Materials-15 TeachingStaff:Harvest15|School plots let pupils compare sheltered harvests with outdoor crops.
MountainFarmingLeague|ContourStakes|Contour Stakes|Scouting16 Construction11 Timber-14|Survey teams mark safe alignments across sloping agricultural land.|contour|1|Surveying a terrace
MountainFarmingLeague|TerraceMasons|Terrace Masons|Quarrying17 FarmBuilding10 Harvest-14 Milestone:Repairs16|Working terraces give masons experience repairing damaged slopes.|terraces|After a terrace is completed
MountainFarmingLeague|SwitchbackTrails|Switchback Trails|Roadworks18 March10 Hauling-14 Veterans:Scouting14|Mountain patrols mark narrow routes for people travelling on foot.
MountainFarmingLeague|RetainingWalls|Retaining Walls|Fortification16 Materials12 Industry-14 Tools:Construction15|Crews reserve stone and tools to stabilise cultivated slopes.
MountainFarmingLeague|MountainPorters|Mountain Porters|Hauling16 Recovery10 Trade-14 Textiles:March15|Porters carry supplies in fitted packs suited to steep trails.
MountainFarmingLeague|HighPastureStores|High Pasture Stores|Storage16 Foraging12 Growth-15 ShortMeals:Food16|Stores near upland gathering grounds ease winter shortages.
MountainFarmingLeague|SlopeInspectionDays|Slope Inspection Days|Repairs17 Research10 Harvest-14 Displaced:Housebuilding15|Crews pause fieldwork to inspect ground above recently occupied homes.
MountainFarmingLeague|TerraceCooperatives|Terrace Cooperatives|Happiness5 Harvest12 Influence-14 HighTrust:FarmBuilding15|Neighbouring farms pool labour when a new terrace benefits them all.
MushroomCultivationGuild|ShelteredBeds|Sheltered Beds|FarmBuilding16 Materials11 Timber-14|Guild carpenters fit covered growing beds inside suitable buildings.|spawn|1|Preparing mushroom beds
MushroomCultivationGuild|SeasonalFlushes|Seasonal Flushes|Food16 Trade11 Storage-14 Milestone:Growth15|A reliable harvest provides an additional source of meals for growing households.|flushes|After a mushroom harvest
MushroomCultivationGuild|CellarLeases|Cellar Leases|Storage17 Industry10 Housebuilding-15 CommercialStaff:Trade15|Traders lease sheltered rooms for sorting and packing produce.
MushroomCultivationGuild|ReusedRacks|Reused Racks|Repairs16 Materials13 Trade-15 Tools:FarmBuilding14|Guild workshops adapt old shelving for use in covered growing rooms.
MushroomCultivationGuild|CollectionBaskets|Collection Baskets|Hauling16 Harvest10 Industry-13 Textiles:Storage15|Woven liners protect delicate produce between collection and sale.
MushroomCultivationGuild|GuildTasters|Guild Tasters|Research15 Influence11 Harvest-14 TeachingStaff:Trade14|Apprentices learn the quality standards buyers expect at market.
MushroomCultivationGuild|DryGoodsStalls|Dry Goods Stalls|Storage16 Trade11 Food-14 ShortMeals:Recovery15|Preserved stock provides a second supply when fresh meals run short.
MushroomCultivationGuild|CoordinatedPicking|Coordinated Picking|Harvest17 March11 Growth-14 FullMeals:Happiness5|Guild members complete the picking round together before sharing a meal.
OrchardMonastery|OrchardNovices|Orchard Novices|Training15 Harvest12 Trade-15|New students spend their first term working alongside experienced growers.|teach|1|Training a specialist grower
OrchardMonastery|MasterGardeners|Master Gardeners|Research16 Foraging10 Industry-14 Milestone:Harvest16|Graduating growers carry specialist methods to neighbouring orchards.|graduates|After a grower graduates
OrchardMonastery|CloisterTrees|Cloister Trees|Food15 Happiness4 Timber-13 FullMeals:Growth15|Quiet fruit gardens remain open to families after communal meals.
OrchardMonastery|GraftingManuals|Grafting Manuals|Research15 Storage12 Trade-13 TeachingStaff:FarmBuilding15|Teachers preserve illustrated instructions for establishing a new orchard.
OrchardMonastery|PruningWorkshops|Pruning Workshops|Repairs16 Timber11 Harvest-14 Tools:Materials15|Craftspeople maintain pruning tools and reuse removed branches.
OrchardMonastery|GuesthouseMeals|Guesthouse Meals|Recovery16 Food11 Storage-15 Displaced:Happiness5|Visitors without homes receive meals in the monastery guesthouse.
OrchardMonastery|MonasticPlantMarkets|Monastic Plant Markets|Trade16 Influence12 Growth-15 CommercialStaff:Hauling14|Travelling merchants collect young trees from the monastery gate.
OrchardMonastery|PreservationCellars|Preservation Cellars|Storage17 Recovery10 Materials-14 ShortMeals:Food15|The monastery reserves preserved fruit for difficult seasons.
HarvestFestivalRepublic|VillageInvitations|Village Invitations|Influence16 March10 Harvest-14|Messengers carry invitations across the producing districts.|invite|1|Inviting villagers
HarvestFestivalRepublic|FeastTraditions|Feast Traditions|Happiness6 Trade10 Food-15 Milestone:Growth15|A feast supported by a real surplus brings distant families together.|feasts|After a harvest feast
HarvestFestivalRepublic|MarketDecorations|Market Decorations|Trade16 Influence11 Materials-14 Textiles:Happiness5|Weavers hang their work over visiting merchants' stalls.
HarvestFestivalRepublic|FestivalKitchens|Festival Kitchens|Food16 Hauling12 Industry-15 FullMeals:Recovery15|Mobile kitchens share the season's surplus after regular meals are secure.
HarvestFestivalRepublic|GrowerPrizes|Grower Prizes|Harvest16 Research11 TaxDiscontent14 TeachingStaff:Influence15|Judges invite successful growers to explain their methods in public.
HarvestFestivalRepublic|TravellingPerformers|Travelling Performers|Happiness5 March12 Trade-15 HighTrust:Growth14|Local hosts welcome performers travelling between celebrations.
HarvestFestivalRepublic|VolunteerCleanup|Volunteer Cleanup|Recovery16 Repairs11 Harvest-14 Tools:CivicBuilding14|Volunteers restore shared buildings and return borrowed equipment after the festivities.
HarvestFestivalRepublic|LeftoverParcels|Leftover Parcels|Storage16 Hauling12 Trade-15 ShortMeals:Food16|Carriers take the remaining food to districts facing shortfalls.
""";
}
