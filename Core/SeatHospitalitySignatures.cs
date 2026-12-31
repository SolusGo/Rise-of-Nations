namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterHospitalitySignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.CommunityKitchenSociety].PairBonus.Add(NationEffect.Food, 0.12f);
        Governments[Government.HotelAndRestaurantLeague].PairBonus.Add(NationEffect.Housebuilding, 0.12f);
        Governments[Government.SeafoodRestaurantState].PairBonus.Add(NationEffect.Food, 0.11f);
        Governments[Government.VegetarianCommonwealth].PairBonus.Add(NationEffect.Harvest, 0.11f);
        Governments[Government.ChocolateCompany].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.IceCreamFederation].PairBonus.Add(NationEffect.Storage, 0.11f);
        Governments[Government.FoodPreservationGuild].PairBonus.Add(NationEffect.Storage, 0.13f);
        Governments[Government.AgriculturalRestaurantCommune].PairBonus.Add(NationEffect.Harvest, 0.12f);
        Governments[Government.CulinaryCompetitionLeague].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.InternationalCuisineRepublic].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.SoupKitchenCommonwealth].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.NationalCateringCompany].PairBonus.Add(NationEffect.Hauling, 0.12f);
        ReadSignatureGroup(additions,HospitalitySignatures);
    }

    private const string HospitalitySignatures = """
CommunityKitchenSociety|KitchenStewards|Kitchen Stewards|Food16 Training12 Industry-15|Stewards organise cooks and record what each household contributes.|kitchen|1|Opening a community kitchen
CommunityKitchenSociety|SharedServings|Shared Servings|Recovery16 Happiness5 Storage-14 Milestone:Growth16|A completed meal service shows households the benefit of pooled supplies.|servings|After a collective meal is served
CommunityKitchenSociety|HouseholdContributions|Household Contributions|Storage17 TaxDiscontent-12 Trade-15 LowReserves:Food16|Neighbours provide ingredients together when the treasury cannot buy enough.
CommunityKitchenSociety|DeliveryRotas|Delivery Rotas|Hauling16 March11 Storage-15 Displaced:Recovery16|Volunteers bring meals to households beyond walking distance of the kitchen.
CommunityKitchenSociety|ExtraPlaces|Extra Places|Growth15 Happiness5 Materials-14 ShortMeals:Food15|Families make room at shared tables when neighbours miss meals.
CommunityKitchenSociety|CommonUtensils|Common Utensils|Repairs16 Materials12 Industry-16 Tools:Food15|Cooks maintain shared utensils and replace broken handles before service.
CommunityKitchenSociety|VolunteerCooks|Volunteer Cooks|Training15 Recovery12 Trade-16 TeachingStaff:Harvest15|Experienced cooks show volunteers how to prepare unfamiliar local crops.
CommunityKitchenSociety|WasteRegisters|Waste Registers|Research16 Storage12 Growth-14 FullMeals:Materials15|Comparisons of servings and leftovers help kitchens order more accurately.
HotelAndRestaurantLeague|GuesthouseCharters|Guesthouse Charters|Housebuilding17 Trade11 Materials-15|Local operators prepare rooms and dining space before accepting bookings.|hotel|2|Opening a guesthouse
HotelAndRestaurantLeague|VisitorLedgers|Visitor Ledgers|Research16 Storage12 Influence-15 Milestone:Trade16|A completed stay supplies a reference for planning the next guest service.|stays|After a guest completes a stay
HotelAndRestaurantLeague|BreakfastOrders|Breakfast Orders|Food16 Hauling12 Storage-16 CommercialStaff:Trade16|Suppliers receive a count of expected guests before each delivery.
HotelAndRestaurantLeague|LinenRotations|Linen Rotations|Recovery16 Storage13 Trade-15 Textiles:Repairs15|Spare cloth keeps rooms available while damaged bedding is repaired.
HotelAndRestaurantLeague|PortArrivals|Port Arrivals|Sailing16 Growth11 Research-14 Fuel:Hauling15|Hosts meet guests at the harbour and arrange onward transport.
HotelAndRestaurantLeague|OverflowRooms|Overflow Rooms|Housebuilding16 Recovery13 Industry-15 Displaced:Happiness5|Local inns maintain spare space for arrivals without accommodation.
HotelAndRestaurantLeague|HospitalityClasses|Hospitality Classes|Training16 Influence11 Food-14 TeachingStaff:Research15|Trainees prepare a full dining service under experienced hosts.
HotelAndRestaurantLeague|InnPlots|Inn Plots|FarmBuilding16 Harvest12 Growth-14 ShortMeals:Food16|Guesthouses reserve a small plot to supplement local purchases.
SeafoodRestaurantState|CatchMenus|Catch Menus|Research16 Food12 Trade-15|Cooks select a menu after comparing the season with available marine produce.|menu|1|Planning a seafood menu
SeafoodRestaurantState|HarbourPlates|Harbour Plates|Trade16 Sailing12 Storage-14 Milestone:Happiness5|A served meal brings the harbour's seasonal catch to neighbourhood tables.|plates|After a seafood plate is served
SeafoodRestaurantState|MorningLandings|Morning Landings|Sailing17 March11 Recovery-14 FullMeals:Hauling15|Carriers meet the first returning boats before markets open.
SeafoodRestaurantState|CoveredFishStalls|Covered Fish Stalls|Storage16 Trade12 Timber-14 Textiles:Food16|Shaded counters protect incoming catches between landing and cooking.
SeafoodRestaurantState|SeasonalAlternatives|Seasonal Alternatives|Foraging16 Growth11 Trade-14 ShortMeals:Food17|Local gatherers help kitchens find alternatives during poor fishing seasons.
SeafoodRestaurantState|DocksideColdRooms|Dockside Cold Rooms|Storage17 Food12 Industry-15 Fuel:Hauling16|Insulated rooms provide time to organise deliveries beyond the harbour.
SeafoodRestaurantState|KitchenBoats|Kitchen Boats|Shipbuilding16 Repairs11 Trade-14 Tools:Sailing15|Shipwrights adapt small craft for carrying cooking supplies between coastal stops.
SeafoodRestaurantState|CatchHistories|Catch Histories|Research15 Influence12 Food-14 TeachingStaff:Harvest15|Teachers compare years of catch records with the timing of inland harvests.
VegetarianCommonwealth|PlantMenuPlans|Plant Menu Plans|Harvest16 Research12 Trade-15|Household cooks compare field crops with gathered ingredients before ordering.|garden|1|Planning a plant menu
VegetarianCommonwealth|DiverseTables|Diverse Tables|Food16 Happiness5 Storage-15 Milestone:Recovery16|A completed plant menu gives households another option when supplies change.|menus|After a plant menu is served
VegetarianCommonwealth|PulseContracts|Pulse Contracts|FarmBuilding16 Food12 Industry-14 ShortMeals:Hauling16|Growers reserve reliable crops for kitchens serving hungry districts.
VegetarianCommonwealth|GardenExchanges|Garden Exchanges|Foraging17 Growth11 Trade-15 Displaced:Food15|Neighbourhood growers share gathered food and seeds with new arrivals.
VegetarianCommonwealth|SeasonalPickling|Seasonal Pickling|Storage16 Harvest12 Growth-15 Tools:Food16|Prepared vegetables remain available between growing seasons.
VegetarianCommonwealth|MarketVariety|Market Variety|Trade16 Research12 Storage-16 CommercialStaff:Happiness5|Buyers seek vegetables missing from the neighbourhood's regular deliveries.
VegetarianCommonwealth|CommunityAllotments|Community Allotments|FarmBuilding17 Happiness4 Timber-14 LowReserves:Harvest15|Small plots give households an alternative when market purchases become difficult.
VegetarianCommonwealth|PlantCookerySchools|Plant Cookery Schools|Training16 Foraging12 Trade-15 TeachingStaff:Research15|Students compare ways of preparing cultivated and gathered ingredients.
ChocolateCompany|SupplierContracts|Supplier Contracts|Trade16 Influence12 Materials-15|Buyers agree on ingredient quality and delivery arrangements before production.|source|1|Contracting a supplier
ChocolateCompany|FinishedBatches|Finished Batches|Industry16 Storage11 Growth-14 Milestone:Trade16|A completed batch establishes the level of supply needed for future orders.|batches|After a batch is finished
ChocolateCompany|ConfectioneryMoulds|Confectionery Moulds|Materials16 Repairs12 Timber-15 Tools:Industry16|Specialist makers repair damaged moulds before replacing an entire set.
ChocolateCompany|FlavourReviewers|Flavour Reviewers|Research16 Happiness4 Food-14 CommercialStaff:Influence15|Visiting merchants and residents compare samples before sale.
ChocolateCompany|GiftPackaging|Gift Packaging|Industry16 Influence11 Materials-15 Textiles:Trade16|Local wrappers prepare small presentation cases for distant customers.
ChocolateCompany|CoolingBenches|Cooling Benches|Storage17 Industry11 Growth-15 Fuel:Recovery15|Cooled workspaces let confectioners rest batches between stages.
ChocolateCompany|LongSupplyRoutes|Long Supply Routes|Sailing16 Hauling12 Food-15 CommercialStaff:Storage15|Merchants coordinate the transfer of specialist ingredients after a voyage.
ChocolateCompany|SmallBatchLessons|Small Batch Lessons|Training16 Research12 Food-14 TeachingStaff:Materials15|Instructors use limited quantities to demonstrate the next production technique.
IceCreamFederation|FreezerCrews|Freezer Crews|Repairs16 Industry12 Materials-16|Crews prepare insulated storage before accepting temperature-sensitive supplies.|freezer|1|Preparing cold storage
IceCreamFederation|SummerScoops|Summer Scoops|Trade16 Happiness5 Storage-16 Milestone:Influence15|A completed service attracts seasonal visitors to the federation's stalls.|scoops|After a customer is served
IceCreamFederation|IceDeliveries|Ice Deliveries|Hauling17 Storage11 Food-15 Fuel:Trade15|Carriers reserve part of each load for cooling material on longer routes.
IceCreamFederation|SeasonalCounters|Seasonal Counters|CivicBuilding17 Trade11 Materials-15 FullMeals:Growth15|Temporary counters serve family gatherings after ordinary meals are secure.
IceCreamFederation|InsulationWorkshops|Insulation Workshops|Materials16 Repairs13 Industry-14 Textiles:Storage16|Fitters use spare cloth to protect cold compartments in transit.
IceCreamFederation|TemperatureLogs|Temperature Logs|Research16 Storage12 Trade-16 Tools:Industry15|Operators record storage conditions between batches and compare equipment.
IceCreamFederation|OffSeasonTraining|Off Season Training|Training17 Recovery10 Growth-15 TeachingStaff:Research14|Stallholders use quiet periods to learn new preparation methods.
IceCreamFederation|NeighbourhoodTreats|Neighbourhood Treats|Happiness6 Growth10 Food-15 HighTrust:Trade16|Host families share occasional treats with visitors during neighbourhood events.
FoodPreservationGuild|CellarLicences|Cellar Licences|Storage17 Construction11 Trade-15|Inspectors examine new storage space before accepting long-term orders.|preserve|1|Opening a preservation cellar
FoodPreservationGuild|StoredDeliveries|Stored Deliveries|Hauling16 Trade12 Research-14 Milestone:Influence15|A delivered preservation contract provides evidence for future buyers.|deliveries|After a preservation contract is delivered
FoodPreservationGuild|JarExchange|Jar Exchange|Materials16 Storage12 Industry-14 Tools:Repairs15|Customers return empty jars so the guild can inspect and reuse them.
FoodPreservationGuild|ReservePickling|Reserve Pickling|Food16 Harvest12 Growth-15 ShortMeals:Storage16|Growers preserve part of their harvest for periods of poor supply.
FoodPreservationGuild|CellarVentilation|Cellar Ventilation|Repairs16 Research12 Materials-15 Fuel:Recovery15|Workers inspect ventilation before opening a long-stored consignment.
FoodPreservationGuild|DispatchSeals|Dispatch Seals|Trade16 Influence11 Industry-15 Textiles:Hauling15|Visible seals let carriers identify ready orders without disturbing their contents.
FoodPreservationGuild|DryingHouses|Drying Houses|CivicBuilding16 Food11 Timber-14 FullMeals:Storage15|The guild maintains shared drying space for surplus harvests.
FoodPreservationGuild|PreservationApprentices|Preservation Apprentices|Training16 Industry11 Food-14 TeachingStaff:Materials15|Apprentices practise selecting durable containers and preparing labels.
AgriculturalRestaurantCommune|CommunalFarmsteads|Communal Farmsteads|FarmBuilding16 Growth12 Materials-15|New households receive a place in the growing rota and a seat at the table.|farm|1|Establishing a commune
AgriculturalRestaurantCommune|KitchenHarvests|Kitchen Harvests|Food17 Hauling10 Storage-14 Milestone:Happiness5|A harvest delivered to the kitchen makes the shared growing plan visible to residents.|harvests|After a harvest reaches the kitchen
AgriculturalRestaurantCommune|GardenShifts|Garden Shifts|Harvest16 Training12 Trade-15 FullMeals:Recovery15|Cooks and fieldworkers alternate duties once the kitchen has enough food.
AgriculturalRestaurantCommune|ShortSupplyPaths|Short Supply Paths|Roadworks16 Hauling13 Timber-15 Tools:Food15|Crews maintain direct paths between working plots and preparation rooms.
AgriculturalRestaurantCommune|SeedlingShares|Seedling Shares|Growth16 FarmBuilding11 Industry-14 Displaced:Harvest16|New households receive young plants and access to shared fields.
AgriculturalRestaurantCommune|SeasonalLessonPlots|Seasonal Lesson Plots|Research16 Foraging11 Food-14 TeachingStaff:Training15|Students compare field crops with edible plants gathered near the kitchen.
AgriculturalRestaurantCommune|FoodWasteAudits|Food Waste Audits|Storage16 Materials12 Research-14 LowReserves:Food16|The commune reviews unused portions before committing to new purchases.
AgriculturalRestaurantCommune|OpenFarmDays|Open Farm Days|Trade16 Happiness5 Harvest-15 CommercialStaff:Influence14|Visitors meet growers at work and share meals beside the fields.
CulinaryCompetitionLeague|ContestNotices|Contest Notices|Influence17 Trade12 Materials-16|Judges publish the challenge and invite cooks to select their ingredients.|contest|1|Announcing a cooking competition
CulinaryCompetitionLeague|WinningDishes|Winning Dishes|Happiness5 Research13 Trade-16 Milestone:Training15|A judging round provides a recipe for the next generation of competitors.|contests|After a contest is completed
CulinaryCompetitionLeague|IngredientStewards|Ingredient Stewards|Storage16 Food12 Influence-15 ShortMeals:Recovery14|Stewards check household needs before ingredients are reserved for a contest.
CulinaryCompetitionLeague|TimedKitchenRounds|Timed Kitchen Rounds|March16 Training12 Growth-14 Tools:Industry15|Teams practise preparing several orders against a shared clock.
CulinaryCompetitionLeague|PanelRotation|Panel Rotation|Research17 TaxDiscontent-12 Industry-14 LowTrust:Influence16|Changing judges give previously overlooked entrants an independent hearing.
CulinaryCompetitionLeague|MarketShowcases|Market Showcases|Trade16 Growth12 Storage-16 CommercialStaff:Happiness5|Vendors introduce competitors to customers after the judging ends.
CulinaryCompetitionLeague|SpecialistWorkshops|Specialist Workshops|Industry16 Research12 Timber-15 TeachingStaff:Materials15|Cooks teach specialist handling techniques in small practical sessions.
CulinaryCompetitionLeague|CookhouseCrews|Cookhouse Crews|Repairs16 Recovery11 Storage-14 FullMeals:Training15|Rested service crews return the kitchen to working order between contests.
InternationalCuisineRepublic|CulinaryDelegations|Culinary Delegations|Influence16 Sailing12 Materials-15|Cooks travel under an agreed exchange programme to learn regional methods.|exchange|1|Opening a culinary exchange
InternationalCuisineRepublic|AdaptedRecipes|Adapted Recipes|Research16 Food12 Storage-15 Milestone:Trade16|A successful exchange gives visiting merchants a reason to source new ingredients.|cuisines|After a recipe is introduced
InternationalCuisineRepublic|KitchenInterpreters|Kitchen Interpreters|Training16 Influence12 Trade-16 TeachingStaff:Research15|Tutors help visiting cooks explain quantities and unfamiliar techniques.
InternationalCuisineRepublic|SeasonalSubstitutes|Seasonal Substitutes|Foraging17 Harvest11 Trade-16 ShortMeals:Food16|Growers identify local alternatives when foreign supplies fall short.
InternationalCuisineRepublic|HostRestaurants|Host Restaurants|Growth16 Trade11 Materials-15 Displaced:Happiness5|Host households reserve places for recent arrivals at shared dinners.
InternationalCuisineRepublic|VisitingMarketDays|Visiting Market Days|Trade16 Scouting12 Food-14 CommercialStaff:Hauling16|Visiting cooks compare ingredients with sellers from distant settlements.
InternationalCuisineRepublic|CulturalRecipeArchives|Cultural Recipe Archives|Storage16 Research12 Materials-16 CapitalLost:Influence16|Distributed recipe collections preserve the results of earlier exchanges.
InternationalCuisineRepublic|SharedFeastEquipment|Shared Feast Equipment|Materials16 Repairs12 Trade-15 Tools:CivicBuilding15|Cooperating districts lend serving equipment to public halls.
SoupKitchenCommonwealth|ReliefKitchenPlans|Relief Kitchen Plans|Food16 CivicBuilding12 Materials-14|A permanent kitchen gives volunteers a place to collect and prepare donated food.|relief|1|Establishing a soup kitchen
SoupKitchenCommonwealth|PriorityServings|Priority Servings|Recovery17 Hauling11 Trade-15 Milestone:Happiness6|A completed relief service shows vulnerable households where to seek help.|recipients|After a resident receives relief
SoupKitchenCommonwealth|DonationRegisters|Donation Registers|Storage16 TaxDiscontent-12 Trade-16 LowTrust:Influence15|Residents can trace contributions from collection through service.
SoupKitchenCommonwealth|HouseboundDeliveries|Housebound Deliveries|Hauling17 Recovery12 Growth-15 Displaced:Food15|Carriers take meals to people unable to reach the serving queue.
SoupKitchenCommonwealth|ReservePortions|Reserve Portions|Food16 Storage12 Trade-15 ShortMeals:Recovery17|The commonwealth keeps a second service available during shortages.
SoupKitchenCommonwealth|CommunityBakers|Community Bakers|Industry16 Happiness5 Storage-15 Tools:Food15|Bakers volunteer workbench time to prepare additional servings.
SoupKitchenCommonwealth|NeighbourReferrals|Neighbour Referrals|Growth16 Recovery10 Research-15 Arrears:Happiness5|Neighbourhood contacts direct households with missing wages toward available support.
SoupKitchenCommonwealth|OpenDonationDays|Open Donation Days|Influence16 Trade11 Food-15 Surplus:Storage15|Prosperous markets host collections for the community pantry.
NationalCateringCompany|CateringDesks|Catering Desks|Research16 Trade12 Industry-16|Planners compare meal counts and delivery times before accepting an event.|cater|1|Opening a catering office
NationalCateringCompany|CompletedBanquets|Completed Banquets|Influence17 Food10 Storage-15 Milestone:Trade16|A completed contract gives the kitchen a reference for future bookings.|contracts|After a scheduled contract is fulfilled
NationalCateringCompany|FieldCaterers|Field Caterers|March16 Hauling12 Trade-16 Mobilised:Recovery16|Mobile teams serve large companies without closing neighbourhood kitchens.
NationalCateringCompany|CivicReceptions|Civic Receptions|CivicBuilding16 Happiness5 Food-14 HighTrust:Influence15|Public hosts set aside seats for residents at formal gatherings.
NationalCateringCompany|KitchenConvoys|Kitchen Convoys|Hauling18 Storage10 Industry-15 Fuel:March15|Carriers schedule separate journeys for supplies and serving equipment.
NationalCateringCompany|ServingCrews|Serving Crews|Training16 Recovery12 Storage-14 Veterans:Hauling15|Experienced crews coordinate loading and service for large events.
NationalCateringCompany|ReusableTableware|Reusable Tableware|Materials17 Repairs11 Growth-14 Tools:Industry15|Caterers repair shared equipment before ordering replacement sets.
NationalCateringCompany|EmergencyCancellations|Emergency Cancellations|Food16 TaxDiscontent-11 Trade-15 ShortMeals:Happiness5|A meal shortage gives household deliveries priority over ceremonial commitments.
""";
}
