namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterCommerceSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.MultinationalCorporation].PairBonus.Add(NationEffect.Trade, 0.1f);
        Governments[Government.TechnologyCorporation].PairBonus.Add(NationEffect.Research, 0.1f);
        Governments[Government.RetailEmpire].PairBonus.Add(NationEffect.Trade, 0.09f);
        Governments[Government.SupermarketChain].PairBonus.Add(NationEffect.Food, 0.1f);
        Governments[Government.FurnitureCompany].PairBonus.Add(NationEffect.Housebuilding, 0.1f);
        Governments[Government.HotelCorporation].PairBonus.Add(NationEffect.Trade, 0.09f);
        Governments[Government.ElectronicsManufacturer].PairBonus.Add(NationEffect.Industry, 0.1f);
        ReadSignatureGroup(additions,CommerceSignatures);
    }

    private const string CommerceSignatures = """
ArchitectsGuild|MasterplanStudio|Masterplan Studio|Construction14 Roadworks10 Repairs-12 Tools:Housebuilding12|Survey equipment helps designers lay out new housing before crews return to existing sites.|blueprint|1|Drafting a masterplan
ArchitectsGuild|BlindDesignJury|Blind Design Jury|Research14 TaxDiscontent-10 CivicBuilding-11|Anonymous design reviews reassure taxpayers but extend the approval period for civic commissions.
ArchitectsGuild|MaterialLibrary|Material Library|Materials15 Quarrying8 Trade-10 IndustrialStaff:Repairs11|Workshops match stone samples to damaged facades before selling spare blocks.
ArchitectsGuild|CivicPerspective|Civic Perspective|Influence14 CivicBuilding12 Housebuilding-13|The guild reserves prominent sites for public buildings and keeps their approaches clear.
CarBrand|ChassisPrototypes|Chassis Prototypes|Research15 Repairs9 Materials-13 Steel:Industry13|Prototype teams take vehicles apart to refine repairs and transfer proven designs to steel workshops.|chassis,chassis2,chassis3|2|Building a vehicle prototype
CarBrand|CivilianFleetLeasing|Civilian Fleet Leasing|Hauling15 Trade9 Upkeep12 Fuel:March10|Commercial carriers bring in customers while service fleets receive extra mileage from fuel reserves.
CarBrand|SparePartsWarranty|Spare Parts Warranty|Repairs17 Industry9 Storage-13 Tools:Hauling11|The company stocks replacement parts at the expense of warehouse space and keeps equipped carriers moving.
CarBrand|ModelYearShowroom|Model Year Showroom|Trade15 Happiness3 Research-11|Launch events bring customers to see the next model while engineers answer questions away from the laboratory.
ClothingStore|SeasonalPatternCutters|Seasonal Pattern Cutters|Industry13 Materials12 Storage-12 Textiles:Trade14|Cutters use fabric efficiently and fill seasonal orders when the shelves hold enough cloth.|pattern,season1,season2,season3,season4|1|Designing seasonal wear
ClothingStore|RepairCounter|Repair Counter|Repairs17 Happiness3 Trade-10|Customers bring worn clothing back for repair and buy fewer replacements.
ClothingStore|HouseholdFittings|Household Fittings|Growth12 Recovery10 Industry-12 Textiles:Happiness4|Tailors visit families at home and offer a wider choice when textile stocks allow.
ClothingStore|RegionalDyers|Regional Dyers|Trade13 Research11 Food-12|Dyers test colours for regional customers on land formerly reserved for food crops.
MerchantRepublic|FamilyExpeditionBonds|Family Expedition Bonds|Trade15 Sailing10 Storage-13 CommercialStaff:Influence11|Merchant houses release capital for voyages and use their presence at market to influence policy.|voyage,rival|1|Sponsoring an expedition
MerchantRepublic|HarbourArbitration|Harbour Arbitration|TaxDiscontent-13 Trade12 Shipbuilding-12|Port officials settle disputes over customs fees before releasing new ship commissions.
MerchantRepublic|JointCargoPools|Joint Cargo Pools|Hauling15 Storage11 Influence-13|Independent houses consolidate loads without waiting for the republic to set freight terms.
MerchantRepublic|VoyageTutors|Voyage Tutors|Scouting14 Sailing12 Training-13 Veterans:Research10|Experienced crews train returning service members to record unfamiliar coasts for future voyages.
SoftwareCooperative|ModuleMaintainers|Module Maintainers|Repairs16 Research10 Industry-13 TeachingStaff:CivicBuilding12|Administrators adapt compatible modules to public building work with help from local scholars.|module,module2,module4|1|Integrating a software module
SoftwareCooperative|ReleaseWindows|Release Windows|Industry14 Storage9 Trade-12 Late:Hauling14|The cooperative schedules updates outside warehouse hours and coordinates advanced delivery systems.
SoftwareCooperative|LegacySupportDesk|Legacy Support Desk|Happiness4 Repairs12 Research-13 LowReserves:Materials11|Supporting older equipment delays new features but saves replacement costs when funds run short.
SoftwareCooperative|InterfaceStandards|Interface Standards|Research14 Training11 Influence-12 IndustrialStaff:Industry11|Independent workshops teach compatible interfaces and choose which programmes to install.
MultinationalCorporation|ForeignBranchOffices|Foreign Branch Offices|Trade16 Influence9 Upkeep12 CommercialStaff:Hauling12|Resident agents pay for escorts and coordinate carriers in active commercial districts.|office,office-|2|Opening a foreign office
MultinationalCorporation|ConsolidatedTreasury|Consolidated Treasury|Storage17 Materials10 Growth-13|Headquarters pools subsidiary reserves before approving new family housing.
MultinationalCorporation|LocalDirectorMandates|Local Director Mandates|Industry15 Training10 Influence-13|Branch directors choose local apprentices and set production priorities without central review.
MultinationalCorporation|MarineFreightDivision|Marine Freight Division|Sailing15 Hauling10 Shipbuilding-13 Fuel:Trade13|Existing vessels spend more time on delivery routes and expand trade when fuel is plentiful.
MultinationalCorporation|AuditedRemittances|Audited Remittances|TaxDiscontent-14 Research10 Trade-13|Published transfers expose bookkeeping errors and delay payments between subsidiaries.
MultinationalCorporation|DivisionalProcurement|Divisional Procurement|Materials15 Construction10 Storage-12 Tools:Repairs12|Branch purchasers send supplies directly to sites for building and equipment maintenance.
MultinationalCorporation|ExpatriateLodgings|Expatriate Lodgings|Housebuilding15 Growth11 Food-14|Branch offices accommodate visiting households and provide meals while families settle.
MultinationalCorporation|RegionalTrainingCentre|Regional Training Centre|Training15 Research10 Industry-13 TeachingStaff:Trade12|Branch managers study regional business practice with local scholars before returning to their posts.
TechnologyCorporation|RoadmapReview|Roadmap Review|Research16 Industry9 Trade-13 TeachingStaff:Training11|External scholars help staff learn planned product changes before the sales launch.|roadmap,roadmap2,roadmap3|1|Financing product research
TechnologyCorporation|EarlyAccessProgramme|Early Access Programme|Trade13 Research13 Happiness-4|Customers pay to try unfinished products and put up with defects during testing.
TechnologyCorporation|BackwardCompatibility|Backward Compatibility|Repairs17 Materials9 Research-13 Tools:Industry11|Technicians reuse serviceable components and keep older assembly equipment running.
TechnologyCorporation|GenerationChangeover|Generation Changeover|Industry15 Training11 Storage-13|Technicians learn new production techniques while unsold stock occupies warehouse shelves.
TechnologyCorporation|PatentLicensingOffice|Patent Licensing Office|Trade15 Influence10 Construction-13|Designers negotiate manufacturing rights before taking new construction work.
TechnologyCorporation|RepairableDevices|Repairable Devices|Repairs16 Happiness4 Trade-13|Accessible components let owners extend the useful life of each purchase.
TechnologyCorporation|HardwareAccelerator|Hardware Accelerator|Industry15 IronMining9 Materials-13 Steel:Research12|Hardware trials consume metal and let researchers test stronger parts when steel is available.
TechnologyCorporation|SharedDeveloperCampus|Shared Developer Campus|CivicBuilding15 Research9 Housebuilding-12 Late:Trade11|A campus reserves housing sites for product teams and attracts specialist firms in later ages.
RetailEmpire|ShopRefitCrews|Shop Refit Crews|Construction14 Repairs11 Trade-12 Tools:Storage12|Contractors close shops to rearrange shelves and use tools to reclaim stockroom space.|fitout,counter-|1|Refitting a shop
RetailEmpire|StreetCornerLeases|Street Corner Leases|Trade15 Growth10 Housebuilding-13|Neighbourhood stores attract customers and take ground floor space from residents.
RetailEmpire|MerchandiseRotation|Merchandise Rotation|Hauling15 Happiness3 Storage-12|Customers see a changing selection as carriers move goods out of back rooms.
RetailEmpire|CentralReturnsDesk|Central Returns Desk|Repairs16 Materials10 Industry-13|Staff recover parts from returned purchases before assembling fresh stock.
RetailEmpire|LoyaltyDiscounts|Loyalty Discounts|Growth11 Happiness5 Trade-14 LowTrust:Influence11|Repeat customers pay less and help restore confidence after poor service.
RetailEmpire|FootfallSurveys|Footfall Surveys|Scouting15 Research10 CivicBuilding-12 CommercialStaff:Trade12|Merchants map customer journeys before agreeing where public amenities belong.
RetailEmpire|OutOfTownStores|Out of Town Stores|Storage18 Roadworks9 Hauling-13|Large sites require longer deliveries and finance improvements to approach roads.
RetailEmpire|NightDeliveries|Night Deliveries|Hauling16 Trade9 Recovery-13 Fuel:Industry11|Night shifts keep shop fronts open and let fuelled carriers serve factories before morning.
SupermarketChain|RefrigeratedDepots|Refrigerated Depots|Storage18 Food9 Materials-13 Fuel:Hauling14|Insulated stores protect fresh produce and fuel reserves allow longer delivery runs.|cold|2|Funding cold storage
SupermarketChain|ShortDatedSales|Short Dated Sales|Food14 Happiness4 Trade-14 ShortMeals:Recovery12|Reduced prices put food into hungry households before stock goes to waste.
SupermarketChain|FarmGateCollection|Farm Gate Collection|Harvest15 Hauling10 Storage-13|Drivers collect crops at harvest and skip intermediate storehouses.
SupermarketChain|RegionalProduceBuyers|Regional Produce Buyers|Trade15 Food10 Influence-12 CommercialStaff:Harvest12|Local buyers negotiate directly with growers and plan the next harvest with market staff.
SupermarketChain|BakeryCounters|Bakery Counters|Food16 Growth8 Timber-12|On-site ovens draw families to the shops and need steady supplies of wood.
SupermarketChain|EmergencyFoodParcels|Emergency Food Parcels|Recovery15 Food10 Storage-14 Displaced:Happiness4|Distribution centres set aside stock for families forced out of their homes.
SupermarketChain|ReusableCrates|Reusable Crates|Materials15 Repairs11 Hauling-12 Tools:Food10|Workers mend damaged crates and make longer return journeys to recover empties.
SupermarketChain|CentralSortingLines|Central Sorting Lines|Industry15 Storage10 Growth-12 IndustrialStaff:Food13|Experienced operators sort incoming produce on extended shifts that leave less time at home.
FurnitureCompany|FurnitureCatalogue|Furniture Catalogue|Trade15 Research10 Timber-12 CommercialStaff:Growth11|Customers compare printed designs with sales agents before furnishing a new home.|catalogue,frame2,frame3|1|Publishing a furniture catalogue
FurnitureCompany|ModularJoinery|Modular Joinery|Housebuilding15 Repairs11 Industry-13 Tools:Materials13|Interchangeable joints simplify repairs and let equipped workshops reuse offcuts.
FurnitureCompany|BespokeCabinets|Bespoke Cabinets|Storage18 Trade9 Construction-12|Custom fittings use space efficiently and keep joiners away from construction sites.
FurnitureCompany|UpholsteryDepartment|Upholstery Department|Happiness4 Industry12 Storage-13 Textiles:Recovery12|Fabric rolls fill stockrooms and provide comfortable seats for households recovering at home.
FurnitureCompany|FirstHomeSets|First Home Sets|Growth14 Housebuilding10 Trade-13 Displaced:Happiness3|Complete furnishing sets cost less for households moving into a home after displacement.
FurnitureCompany|TimberSeasoningSheds|Timber Seasoning Sheds|Timber15 Materials11 FarmBuilding-13|Drying frames preserve timber and take sites that could support agricultural buildings.
FurnitureCompany|DeliveryAssemblyService|Delivery Assembly Service|Hauling14 Repairs12 Training-13|Installers accompany orders and correct faults before returning to training.
FurnitureCompany|PublicHallFurnishings|Public Hall Furnishings|CivicBuilding15 Influence10 Timber-14|A citywide seating contract displays the firm's work and consumes seasoned lumber.
HotelCorporation|HotelReception|Hotel Reception|Trade14 Recovery11 Food-13 CommercialStaff:Influence12|Reception staff arrange meals and introductions between visiting merchants.|reception|1|Registering visitor accommodation
HotelCorporation|LaundryExchange|Laundry Exchange|Recovery15 Happiness4 Hauling-13 Textiles:Growth11|Clean linen travels between hotels and a well-stocked laundry can accommodate larger families.
HotelCorporation|SeasonalGuestLists|Seasonal Guest Lists|Research13 Storage12 Trade-13|Managers compare visitor records before offering discounted rooms in quieter periods.
HotelCorporation|TransferCoaches|Transfer Coaches|Hauling15 Roadworks10 Upkeep12 Fuel:Trade11|Paid escorts accompany travellers to hotels and fuel reserves permit extra bookings.
HotelCorporation|ConferenceSuites|Conference Suites|Influence14 CivicBuilding11 Housebuilding-13|Hotels reserve space for public meetings that might otherwise become apartments.
HotelCorporation|KitchenApprentices|Kitchen Apprentices|Training15 Food10 Industry-13 ShortMeals:Recovery11|Trainees help hotel kitchens prepare meals for visitors and hungry residents.
HotelCorporation|EmergencyRoomBlocks|Emergency Room Blocks|Housebuilding14 Recovery11 Trade-14 Displaced:Happiness4|Hotels reserve unoccupied rooms for households without permanent shelter.
HotelCorporation|HarbourReceptionHouses|Harbour Reception Houses|Sailing14 Trade12 Timber-13|Landing crews guide visitors to lodgings built from the same timber as the docks.
ElectronicsManufacturer|CircuitDesigners|Circuit Designers|Research16 Industry10 Materials-13 IndustrialStaff:Repairs12|Manufacturing technicians help designers trace faults before further batches consume components.|circuit|2|Designing a circuit
ElectronicsManufacturer|PrecisionAssemblyRooms|Precision Assembly Rooms|Industry16 Training9 Construction-12 Tools:Research11|Technicians learn fine assembly in rooms where calibrated tools support development trials.
ElectronicsManufacturer|ComponentSorting|Component Sorting|Materials15 Storage11 Trade-12|Warehouses keep compatible parts together before releasing stock to retailers.
ElectronicsManufacturer|PortableTestingKits|Portable Testing Kits|Repairs16 Scouting10 Industry-13|Technicians leave the factory to test devices along field routes.
ElectronicsManufacturer|AssemblyRework|Assembly Rework|Repairs17 Materials10 Trade-14 LowReserves:Industry12|Rejected devices return to the line for repair when replacement stock is too expensive.
ElectronicsManufacturer|PowerEfficiencyRatings|Power Efficiency Ratings|Research15 TaxDiscontent-10 Industry-13 Late:Trade13|Published comparisons explain operating costs and help buyers choose advanced devices.
ElectronicsManufacturer|InstrumentOrders|Instrument Orders|Scouting14 Sailing11 Materials-13 Steel:Industry12|Surveyors and navigators receive precision instruments made with durable metal casings.
ElectronicsManufacturer|ConsumerServiceSchools|Consumer Service Schools|Training15 Happiness3 Research-11 TeachingStaff:Repairs13|Instructors use public lessons to teach owners how to maintain devices.
""";
}
