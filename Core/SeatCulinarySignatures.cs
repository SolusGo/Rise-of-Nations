namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterCulinarySignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.FastFoodChain].PairBonus.Add(NationEffect.Hauling, 0.11f);
        Governments[Government.FineDiningRepublic].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.StreetFoodFederation].PairBonus.Add(NationEffect.Trade, 0.11f);
        Governments[Government.FoodTruckNation].PairBonus.Add(NationEffect.March, 0.11f);
        ReadSignatureGroup(additions,CulinarySignatures);
    }

    private const string CulinarySignatures = """
BakersGuild|OvenSchedules|Oven Schedules|Industry16 Hauling12 Timber-15|Bakers share available oven time and coordinate deliveries before dawn.|roster|1|Scheduling bakery shifts
BakersGuild|RegionalLoaves|Regional Loaves|Trade17 Food10 Materials-15 Milestone:Happiness5|A finished batch introduces the neighbourhood to its own bread speciality.|batches|After a batch of loaves is produced
BakersGuild|FlourReserves|Flour Reserves|Storage17 Food12 Growth-15 ShortMeals:Hauling16|Bakeries save dry ingredients for districts that miss a regular delivery.
BakersGuild|OvenBricklayers|Oven Bricklayers|Repairs17 Quarrying10 Harvest-14 Tools:Industry15|Specialists replace worn linings while neighbouring ovens cover orders.
CoffeeRoasters|RoastSelections|Roast Selections|Research15 Trade13 Industry-15|Roasters compare small samples before committing to a supplier.|roast|1|Selecting a roast
CoffeeRoasters|CafeGatherings|Cafe Gatherings|Happiness5 Trade11 Materials-15 Milestone:Influence16|A regular gathering brings merchants and visiting neighbours to the same table.|cafes|After a cafe gathering
CoffeeRoasters|GrowerAgreements|Grower Agreements|Harvest16 Influence12 Storage-15 CommercialStaff:Hauling14|Buyers coordinate collections with growers before the next harvest.
CoffeeRoasters|ReusableCups|Reusable Cups|Materials16 Repairs12 Trade-14 Tools:Industry15|Local workshops maintain durable serving ware for busy cafes.
CulinaryAcademy|TeachingKitchens|Teaching Kitchens|Training16 CivicBuilding11 Food-15|Instructors set aside ingredients and space for supervised lessons.|class|1|Holding a cooking lesson
CulinaryAcademy|RecipeBooks|Recipe Books|Research17 Storage11 Trade-14 Milestone:Influence15|A new recipe gives visiting cooks a reason to study local methods.|recipes|After a recipe is developed
CulinaryAcademy|PantryTrials|Pantry Trials|Food16 Materials10 Industry-14 ShortMeals:Recovery15|Students compare alternative meals made from the supplies still available.
CulinaryAcademy|DiningRoomTrainees|Dining Room Trainees|Training16 Growth12 Storage-14 TeachingStaff:Trade15|Graduates practise managing orders before joining a working kitchen.
DairyCooperative|CollectionRounds|Collection Rounds|Hauling17 Recovery10 Trade-15|Drivers make frequent stops so families can keep their own schedules.|round|1|Arranging milk collections
DairyCooperative|FreshDeliveries|Fresh Deliveries|Food17 Happiness4 Storage-15 Milestone:Trade16|Processed milk establishes a dependable local delivery service.|dairies|After milk is processed
DairyCooperative|CoveredChurns|Covered Churns|Materials16 Storage11 Industry-15 Tools:Recovery15|Cooperative workers repair sealed containers between collection rounds.
DairyCooperative|CoolStoreShares|Cool Store Shares|Storage17 Industry10 Timber-15 Fuel:Food16|Households reserve equal space in shared cooling rooms.
FisherfolkCouncil|CatchPermits|Catch Permits|Sailing16 TaxDiscontent-11 Trade-15|The council publishes fishing rights before boats leave the shore.|rights|1|Allocating fishing rights
FisherfolkCouncil|SharedCatchRecords|Shared Catch Records|Food16 Trade12 Storage-15 Milestone:Growth15|A sustainable landing gives coastal families confidence in the next season.|hauls|After a sustainable catch
FisherfolkCouncil|RestedWaters|Rested Waters|Recovery16 Foraging12 Sailing-15 ShortMeals:Food14|Crews gather along the shore while an overused fishing ground recovers.
FisherfolkCouncil|NetRepairParties|Net Repair Parties|Repairs16 Training12 Timber-14 Textiles:Hauling15|Crews gather between voyages to restore worn nets and lifting lines.
SpiceCompany|SpiceCharters|Spice Charters|Trade17 Sailing11 TaxDiscontent14|Chartered buyers negotiate access to distant ingredient markets.|guild|1|Chartering a spice route
SpiceCompany|CargoSamples|Cargo Samples|Research16 Storage11 Trade-16 Milestone:Influence15|A fulfilled delivery introduces local growers to a distant speciality.|routes|After a delivery is fulfilled
SpiceCompany|SealedTins|Sealed Tins|Materials16 Hauling12 Storage-14 Steel:Trade16|Merchants use durable packaging for small high-value consignments.
SpiceCompany|MarketTranslators|Market Translators|Influence16 Trade11 Growth-14 TeachingStaff:Research15|Teachers help visiting merchants explain unfamiliar ingredients and terms.
TeaHouse|TeaService|Tea Service|Happiness6 Trade10 Materials-14|Hosts set a common table where visitors can meet local families.|tea,blend2,blend3|1|Arranging tea service
TeaHouse|HouseConversations|House Conversations|Influence16 Recovery12 Industry-16 Milestone:Research15|A successful gathering gives residents new questions to investigate.|sessions|After a successful meeting
TeaHouse|RegionalBlends|Regional Blends|Foraging16 Food11 Storage-14 CommercialStaff:Trade16|Local gatherers bring small regional selections to visiting merchants.
TeaHouse|QuietGardens|Quiet Gardens|Recovery17 Happiness4 Timber-15 Displaced:Growth15|Hosts keep shaded spaces open for new arrivals seeking company.
VineyardRepublic|VintagePresses|Vintage Presses|Industry16 Harvest12 Materials-14|Growers share a press and coordinate which fruit must be processed first.|press|1|Preparing a vintage press
VineyardRepublic|CellarReleases|Cellar Releases|Storage17 Influence12 Trade-14 Milestone:Happiness5|A carefully timed release brings the district together after a long wait.|vintages|After a vintage is released
VineyardRepublic|HarvestDating|Harvest Dating|Research16 Storage10 Industry-14 TeachingStaff:Trade15|Trainees record the crop year and origin of each consignment.
VineyardRepublic|MatureStockAuctions|Mature Stock Auctions|Trade16 Growth12 Storage-15 Surplus:Influence15|Patrons bid on reserved stock once the republic has met immediate needs.
FastFoodChain|ServiceManuals|Service Manuals|Training16 Industry11 Research-14|Each outlet follows the same sequence from order to collection.|manual|1|Preparing service standards
FastFoodChain|RapidOrders|Rapid Orders|March16 Trade12 Storage-16 Milestone:Happiness5|A completed order shows the kitchen how to serve customers before queues form.|orders|After a quick service order
FastFoodChain|PortionGuides|Portion Guides|Food16 Materials12 Growth-15 Tools:Industry15|Measuring equipment gives kitchens consistent portions across shifts.
FastFoodChain|PeakHourTeams|Peak Hour Teams|Hauling17 Training10 Trade-14 CommercialStaff:Recovery15|Extra hands handle deliveries while regular workers take breaks.
FastFoodChain|IngredientContracts|Ingredient Contracts|Harvest16 Storage12 Trade-16 ShortMeals:Food15|Outlets reserve supplies for basic meals during shortages.
FastFoodChain|CounterLayouts|Counter Layouts|Construction15 Hauling12 Materials-14 IndustrialStaff:Trade15|Work crews fit separate counters for orders and collections.
FastFoodChain|ServiceEquipment|Service Equipment|Repairs16 Industry12 Trade-16 Steel:Materials15|Durable fittings survive repeated cleaning between busy sessions.
FastFoodChain|NeighbourhoodOutlets|Neighbourhood Outlets|Growth15 Happiness5 Materials-15 Displaced:Recovery16|Smaller outlets offer regular meals close to recently occupied housing.
FineDiningRepublic|MenuTrials|Menu Trials|Research16 Trade12 Food-15|Cooks set aside ingredients to test a sequence of dishes before service.|menu|1|Planning a fine dining menu
FineDiningRepublic|CriticVisits|Critic Visits|Influence17 Research10 Growth-15 Milestone:Trade16|A favourable review draws customers beyond the usual local audience.|stars|After a positive review
FineDiningRepublic|PresentationPlates|Presentation Plates|Industry17 Materials11 Storage-14 Tools:Influence16|Local makers produce fitted service pieces for demanding menus.
FineDiningRepublic|SeasonalPairings|Seasonal Pairings|Foraging16 Harvest12 Trade-15 FullMeals:Happiness5|Growers and gatherers compare ingredients when regular meals are secure.
FineDiningRepublic|TrainingTables|Training Tables|Training15 Recovery12 Trade-14 TeachingStaff:Research16|Senior cooks assess a full service before accepting new staff.
FineDiningRepublic|ReservationLists|Reservation Lists|Storage16 Trade11 Industry-14 CommercialStaff:Hauling15|Suppliers receive advance quantities for each confirmed booking.
FineDiningRepublic|GuestChefs|Guest Chefs|Sailing16 Influence11 Storage-14 HighTrust:Research15|Visiting chefs compare their traditions with local methods.
FineDiningRepublic|StaffSuppers|Staff Suppers|Happiness6 Recovery10 Food-14 Arrears:Growth14|The restaurant keeps a regular meal available between difficult shifts.
StreetFoodFederation|VendorPermits|Vendor Permits|Trade16 TaxDiscontent-12 Research-14|Districts assign trading places before the day's crowds arrive.|permit|1|Issuing vendor permits
StreetFoodFederation|BusyCorners|Busy Corners|Scouting16 Hauling12 Growth-14 Milestone:Trade15|A successful day identifies where future vendors should set up.|stalls|After a successful vendor day
StreetFoodFederation|FoldingCounters|Folding Counters|Materials16 Hauling10 Storage-14 Tools:Repairs15|Simple stands fold for collection when the crowd moves on.
StreetFoodFederation|SharedCanopies|Shared Canopies|Recovery16 Happiness5 Timber-15 Textiles:Trade14|Vendors share covered space during crowded market hours.
StreetFoodFederation|EveningRoutes|Evening Routes|March16 Trade11 Growth-15 Fuel:Hauling15|Operators relocate to busy streets at the end of working shifts.
StreetFoodFederation|AffordableParcels|Affordable Parcels|Food17 Happiness4 Trade-15 ShortMeals:Recovery15|Vendors reserve smaller meals for residents who have gone without.
StreetFoodFederation|CrowdObservers|Crowd Observers|Research16 Scouting12 Growth-14 CommercialStaff:Influence15|Markets share reports on which streets remain busiest throughout the day.
StreetFoodFederation|WasteCollectionCrews|Waste Collection Crews|Hauling16 Recovery12 Materials-15 IndustrialStaff:Repairs14|Shared collection crews keep public stalls and equipment available for reuse.
FoodTruckNation|MobilePermits|Mobile Permits|March16 Trade11 Research-15|Mobile crews reserve stops near homes and places of work.|kitchen|1|Permitting a mobile kitchen
FoodTruckNation|CompletedStops|Completed Stops|Hauling16 Food12 Storage-15 Milestone:Happiness6|The first successful stop gives residents a reliable meal away from home.|stops|After a mobile kitchen delivers meals
FoodTruckNation|CompactKitchens|Compact Kitchens|Industry16 Materials12 Recovery-15 Tools:Repairs14|Mechanics build lightweight preparation benches for smaller vehicles.
FoodTruckNation|RouteKitchens|Route Kitchens|Roadworks16 Recovery12 Trade-15 Fuel:Hauling16|Crews plan their next departure around the condition of connecting roads.
FoodTruckNation|MarketQueues|Market Queues|Scouting16 Trade11 Growth-14 CommercialStaff:Food15|Drivers track waiting customers before moving a kitchen to the next market.
FoodTruckNation|NeighbourhoodRelief|Neighbourhood Relief|Food16 Recovery12 Storage-15 Displaced:Growth14|Crews make additional stops near temporary housing.
FoodTruckNation|ColdCompartments|Cold Compartments|Storage17 Trade11 Materials-14 Fuel:Food15|Powered storage protects ingredients between distant stops.
FoodTruckNation|RotatingDrivers|Rotating Drivers|Training16 March11 Growth-15 Veterans:Recovery15|Crews alternate driving with kitchen tasks and supervised rest.
""";
}
