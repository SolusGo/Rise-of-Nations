namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterNomadSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.WanderingKingdom].PairBonus.Add(NationEffect.CivicBuilding, 0.11f);
        Governments[Government.MigratoryRepublic].PairBonus.Add(NationEffect.Growth, 0.11f);
        Governments[Government.PastoralConfederacy].PairBonus.Add(NationEffect.Food, 0.11f);
        Governments[Government.TravellingMerchants].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.WanderingScholars].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.MobileWorkshopGuild].PairBonus.Add(NationEffect.Repairs, 0.12f);
        Governments[Government.RefugeeCaravan].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.SeasonalFisherfolk].PairBonus.Add(NationEffect.Sailing, 0.11f);
        Governments[Government.PilgrimCaravan].PairBonus.Add(NationEffect.Influence, 0.11f);
        ReadSignatureGroup(additions,NomadSignatures);
    }

    private const string NomadSignatures = """
ArcticExpedition|InsulatedStudyTents|Insulated Study Tents|Research17 Recovery12 Timber-16|Field teams build dry workspaces to continue observation through long winters.|research|1|Commissioning field tents
ArcticExpedition|WinterLogs|Winter Logs|Storage18 Training11 March-17 Milestone:Research16|A completed field report gives the next expedition a record of seasonal demand.|reports|After an Arctic study is completed
ArcticExpedition|SledgeParties|Sledge Parties|Hauling18 Scouting10 Growth-14 ShortMeals:Foraging15|Experienced hauliers take extra provisions to remote camps before supplies run short.
ArcticExpedition|FrostRepairs|Frost Repairs|Repairs17 Materials10 Research-16 Tools:Housebuilding16|Carpenters prioritise sound shelter over additional instruments in freezing weather.
DesertCaravan|WaterBagMakers|Water Bag Makers|Industry16 March13 Materials-17|Artisans supply caravans with vessels suited to repeated desert crossings.|water|1|Purchasing waterskins
DesertCaravan|CrossingTolls|Crossing Tolls|Trade18 Storage11 Happiness-5 Milestone:Roadworks16|A completed crossing brings in merchants willing to maintain the route.|crossings|After a desert crossing is completed
DesertCaravan|ShadeStops|Shade Stops|Recovery17 Roadworks10 Timber-14 Fuel:Hauling15|Crews fit resting places along tracks where carriers work through the heat.
DesertCaravan|LastWellScouts|Last Well Scouts|Scouting18 Foraging10 Industry-15 LowReserves:March16|Guides check the final water stop before the caravan leaves the settled road.
Confederation|OuterSurveyors|Outer Surveyors|Scouting16 Construction13 Harvest-17|Surveyors mark building ground ahead of the first planting season.|survey|1|Commissioning frontier surveys
Confederation|CharteredOutposts|Chartered Outposts|Housebuilding18 Growth11 Trade-16 Milestone:CivicBuilding16|A completed frontier district attracts public officers to the next settlement.|districts|After a frontier project is completed
Confederation|PioneerStockyards|Pioneer Stockyards|Storage17 Timber11 Research-14 LowReserves:Materials15|Crews keep cut timber on the frontier until new households can build.
Confederation|NewDistrictPatrols|New District Patrols|March16 TowerDamage13 Hauling-16 Veterans:Fortification15|Veterans organise regular watches along the outer edge of settlement.
NomadConfederacy|CollapsibleDesks|Collapsible Desks|Hauling17 CivicBuilding12 Storage-16|Joiners build portable desks for public officials who move with the camps.|pack|1|Commissioning a travelling office
NomadConfederacy|SeasonalRegisters|Seasonal Registers|Training17 Influence12 Research-15 Milestone:March15|The first relocation gives incoming clerks a practical example of the journey.|moves|After the camp is relocated
NomadConfederacy|CampAssemblyTeams|Camp Assembly Teams|Construction17 Recovery11 Timber-16 Displaced:Housebuilding16|Returning families pitch shared quarters before separate households unpack.
NomadConfederacy|TravellingArbitration|Travelling Arbitration|TaxDiscontent-15 March12 Industry-17 LowTrust:Happiness5|Arbiters accompany the camps to hear disputes over shared costs in person.
OasisConfederacy|WellDelegates|Well Delegates|Influence17 Trade12 Research-17|Resident delegates represent visiting households at negotiations over access.|council|1|Chartering an access council
OasisConfederacy|HonouredLeases|Honoured Leases|Growth16 TaxDiscontent-12 Scouting-16 Milestone:Trade17|Keeping an agreement helps merchants obtain a hearing at the next oasis.|leases|After a lease is fulfilled
OasisConfederacy|WaterCourtyards|Water Courtyards|CivicBuilding17 Recovery12 Materials-16 ShortMeals:Food16|Residents gather at shaded public wells to arrange food for new arrivals.
OasisConfederacy|SharedOrchardPaths|Shared Orchard Paths|Roadworks16 Harvest12 Industry-16 Surplus:Hauling16|Growers maintain common paths through neighbouring plots during busy harvests.
SteppeKhanate|SaddleRolls|Saddle Rolls|Training17 March12 Harvest-16|Household leaders keep a list of riders and mounts ready for assembly.|saddle|1|Opening a mounting roster
SteppeKhanate|GatheredBanners|Gathered Banners|Influence16 Scouting13 Industry-14 Milestone:March17|The first mounted assembly establishes meeting points for future rides.|assemblies|After a mounted muster is completed
SteppeKhanate|FoalingGrounds|Foaling Grounds|Recovery17 Growth11 Trade-16 FullMeals:Training15|Families care for young mounts together and share instruction between generations.
SteppeKhanate|BowDrillsOnThePlain|Bow Drills on the Plain|Archery17 March12 Materials-15 Mobilised:Scouting15|Riders practise judging distance across open country before joining a company.
WanderingKingdom|PortableSeals|Portable Seals|CivicBuilding16 Influence13 Industry-16|Royal clerks carry the charter between camps in a dedicated case.|court|1|Chartering a travelling court
WanderingKingdom|ItinerantHearings|Itinerant Hearings|TaxDiscontent-15 Recovery11 March-16 Milestone:Happiness5|A completed session gives households time to resolve old grievances.|sessions|After a court session is completed
WanderingKingdom|TentWardrobes|Tent Wardrobes|Storage18 Hauling10 Trade-14 Textiles:Influence15|Court attendants reserve space for the fabrics needed at public receptions.
WanderingKingdom|RoadsideChancery|Roadside Chancery|Roadworks17 Research10 Food-14 CommercialStaff:Trade16|Officials meet merchants on the road and compare the condition of neighbouring routes.
WanderingKingdom|MovingKitchen|Moving Kitchen|Food17 March11 Harvest-16 ShortMeals:Recovery16|The royal kitchen travels with its stores to serve households at each stop.
WanderingKingdom|RoyalBaggageTeams|Royal Baggage Teams|Hauling16 Repairs13 Scouting-15 Tools:March15|Wagon crews repair the court's equipment while the scouts rest.
WanderingKingdom|BorrowedHalls|Borrowed Halls|CivicBuilding17 Happiness5 Growth-17 LowTrust:Influence15|Local councils lend meeting rooms when the monarch visits a dissatisfied settlement.
WanderingKingdom|TravellingHeirs|Travelling Heirs|Training16 Scouting12 Research-14 CapitalLost:Influence17|Royal children learn to recognise loyal households beyond the old capital.
MigratoryRepublic|RouteElectors|Route Electors|Influence16 Scouting11 Industry-13|Delegates visit the proposed destinations before households join the register.|register|1|Opening the delegate register
MigratoryRepublic|DepartureMandates|Departure Mandates|March17 Training12 Trade-16 Milestone:Recovery15|A ratified plan lets travelling parties agree on rest days in advance.|mandates|After a relocation is ratified
MigratoryRepublic|VotesByCamp|Votes by Camp|TaxDiscontent-14 Happiness4 Research-15 LowTrust:Influence16|Each camp hears the case for moving before its representatives report back.
MigratoryRepublic|DestinationReports|Destination Reports|Research16 Roadworks13 Growth-16 TeachingStaff:Scouting15|Teachers compare the approaches to each destination for voters unable to travel.
MigratoryRepublic|SeasonalHostHomes|Seasonal Host Homes|Housebuilding16 Recovery13 Timber-16 Displaced:Happiness5|Host families fit spare rooms for visitors awaiting the next relocation.
MigratoryRepublic|DissentingCarriers|Dissenting Carriers|Hauling17 Storage11 Influence-14 LowReserves:Materials15|Carriers reserve wagons for households taking longer to decide where to settle.
MigratoryRepublic|ReunionMarkets|Reunion Markets|Trade17 Growth12 Food-16 CommercialStaff:Hauling15|Traders arrange stalls at the places where returning households meet.
MigratoryRepublic|ReturnClause|Return Clause|Repairs16 March12 CivicBuilding-15 Arrears:TaxDiscontent-16|Residents may maintain their former homes while the cost of relocation is disputed.
PastoralConfederacy|GrazingSpeakers|Grazing Speakers|Influence16 Food13 Scouting-16|Herding families appoint speakers to agree where each group can graze.|circuit|1|Opening a grazing council
PastoralConfederacy|SettledCrossings|Settled Crossings|March17 Harvest11 Industry-14 Milestone:Hauling16|A completed drive leaves carriers a reliable route between grazing grounds.|drives|After a herd transfer is completed
PastoralConfederacy|RestPastures|Rest Pastures|Recovery18 Food10 Materials-16 ShortMeals:Foraging15|Herders leave pasture standing for tired animals and lean seasons.
PastoralConfederacy|BoundaryRiders|Boundary Riders|Scouting16 March13 CivicBuilding-16 LowTrust:Influence14|Riders report damaged boundaries to the households sharing the circuit.
PastoralConfederacy|MilkWagons|Milk Wagons|Hauling18 Trade10 Storage-15 FullMeals:Growth16|Fresh milk travels straight to market while families retain a daily share.
PastoralConfederacy|CommunalPens|Communal Pens|FarmBuilding18 Repairs11 Timber-15 Tools:Materials14|Families share tools and timber to maintain temporary livestock shelters.
PastoralConfederacy|CalvingCalendar|Calving Calendar|Growth16 Research12 Hauling-17 Early:Training14|Experienced herders record the dates when the youngest animals need extra care.
PastoralConfederacy|WoolExchanges|Wool Exchanges|Trade17 Harvest11 Industry-17 Textiles:Happiness5|Families barter wool for fresh clothing during seasonal gatherings.
TravellingMerchants|ShopWagons|Shop Wagons|Trade17 Hauling12 Timber-16|Carpenters fit stalls to wagons that can serve households away from a town.|caravan|1|Equipping a mobile shop
TravellingMerchants|RoadReceipts|Road Receipts|Storage16 Research11 Influence-14 Milestone:Trade17|Receipts from a travelling sale reveal what distant households will pay for.|sales|After a travelling shop makes a sale
TravellingMerchants|MarketDayBells|Market Day Bells|Influence15 Happiness5 Scouting-14 FullMeals:Growth15|Traders announce their arrival so families can gather at a common stop.
TravellingMerchants|PackScales|Pack Scales|Materials16 Training12 Industry-17 Tools:Hauling16|Apprentices check the weight and capacity of loads before departing.
TravellingMerchants|FoldawayAwnings|Foldaway Awnings|Repairs17 Trade11 Materials-14 Textiles:March16|Light canopies protect goods without delaying the column at departure.
TravellingMerchants|HostDiscounts|Host Discounts|TaxDiscontent-13 Recovery12 Trade-15 LowTrust:Influence14|Shopkeepers reserve modest prices for households that provide lodging.
TravellingMerchants|VillageBuyers|Village Buyers|Foraging17 Food11 March-16 CommercialStaff:Storage15|Buyers spend extra time gathering produce from small local suppliers.
TravellingMerchants|SpareWheelExchanges|Spare Wheel Exchanges|Roadworks16 Repairs13 Research-16 IndustrialStaff:Hauling15|Road crews share spare wheels with the merchants supplying their tools.
WanderingScholars|BookBearers|Book Bearers|Training17 Hauling11 Harvest-14|Travelling librarians carry the books needed for each host settlement.|books|1|Packing a travelling library
WanderingScholars|HostLessons|Host Lessons|Growth15 Research13 Storage-16 Milestone:Influence16|The first hosted class gives future teachers a reference from the community.|lessons|After a hosted lesson is completed
WanderingScholars|MealsForTuition|Meals for Tuition|Food17 Training10 Trade-13 ShortMeals:Recovery16|Hosts provide a common meal in exchange for evening instruction.
WanderingScholars|VillageNotebooks|Village Notebooks|Research17 Scouting12 Industry-16 TeachingStaff:CivicBuilding15|Students compare customs and note where future classes could be held.
WanderingScholars|SeasonalLectures|Seasonal Lectures|Harvest16 Research13 March-16 Early:FarmBuilding15|Scholars stay for the harvest and teach the methods of neighbouring farms.
WanderingScholars|BorrowedBeds|Borrowed Beds|Housebuilding17 Happiness4 Materials-15 Displaced:Recovery15|Residents prepare places to sleep for teachers who arrive between terms.
WanderingScholars|SharedTranslations|Shared Translations|Trade16 Influence13 Training-15 CommercialStaff:Research14|Interpreters work with visiting merchants to explain unfamiliar measures.
WanderingScholars|RoadsideClassrooms|Roadside Classrooms|CivicBuilding16 March13 Food-14 LowTrust:TaxDiscontent-14|Open lessons along the route explain public charges to families outside the towns.
MobileWorkshopGuild|PortableVices|Portable Vices|Repairs17 Industry12 Hauling-17|Travelling makers fit each bench with secure tools for work on unfamiliar sites.|kit|1|Commissioning a portable workbench
MobileWorkshopGuild|FinishedOrders|Finished Orders|Trade16 Storage13 Growth-17 Milestone:Industry16|A fulfilled order leaves the guild a pattern for producing the next piece.|contracts|After a production contract is fulfilled
MobileWorkshopGuild|InterchangeableFittings|Interchangeable Fittings|Materials16 Repairs13 Research-17 Tools:Hauling16|Guild members agree on fittings so a small set of spare parts serves many benches.
MobileWorkshopGuild|RoadApprentices|Road Apprentices|Training16 March13 Industry-16 LowReserves:Repairs16|Apprentices learn to keep worn tools working between supply stops.
MobileWorkshopGuild|TimberAssessors|Timber Assessors|Timber18 Scouting10 Harvest-16 IndustrialStaff:Construction14|Specialists find suitable lumber for temporary workshop frames.
MobileWorkshopGuild|ForgeCarriers|Forge Carriers|Hauling17 IronMining11 Food-16 Fuel:Industry15|Carriers reserve wagon space for metal and portable forge equipment.
MobileWorkshopGuild|CustomerWorkshops|Customer Workshops|CivicBuilding16 Influence12 Materials-16 LowTrust:Training16|Residents learn to maintain purchased tools before the guild moves on.
MobileWorkshopGuild|RushCommissions|Rush Commissions|Industry18 Trade10 Happiness-4 Surplus:Hauling14|Makers work long days to fill extra orders when materials are plentiful.
RefugeeCaravan|ShelterDelegations|Shelter Delegations|Housebuilding16 Influence12 Trade-16|Families send delegates to arrange rooms before the caravan arrives.|shelter|1|Organising a shelter caravan
RefugeeCaravan|ArrivalLists|Arrival Lists|Training16 Storage11 March-14 Milestone:Happiness5|A confirmed arrival helps separated households find one another.|arrivals|After a group arrives safely
RefugeeCaravan|SharedBedding|Shared Bedding|Recovery17 Happiness4 Hauling-16 Textiles:Growth14|Households carry additional bedding to help neighbours through the journey.
RefugeeCaravan|RouteEscorts|Route Escorts|Scouting17 Infantry11 Food-16 Mobilised:March15|Experienced escorts take the outer paths while families follow a marked trail.
RefugeeCaravan|TransitMeals|Transit Meals|Food17 Storage10 Industry-14 ShortMeals:Foraging17|Cooks reserve portable food and teach families where to gather more.
RefugeeCaravan|HouseholdRepairs|Household Repairs|Repairs17 Housebuilding12 Research-16 Displaced:Recovery15|Residents help repair vacant homes before another group arrives.
RefugeeCaravan|WelcomeLessons|Welcome Lessons|Training16 Growth13 Hauling-16 TeachingStaff:Influence15|Teachers introduce new arrivals to local services and shared responsibilities.
RefugeeCaravan|FamilyWagons|Family Wagons|Hauling17 Recovery11 Materials-15 CapitalLost:March16|Neighbours reserve wagon space for those unable to walk from a lost settlement.
SeasonalFisherfolk|NetLoftCrews|Net Loft Crews|Industry16 Sailing13 Timber-16|Fishing crews hang and repair their gear between seasonal trips.|nets|1|Registering mobile fishing gear
SeasonalFisherfolk|ReturningShoals|Returning Shoals|Food17 Research11 Trade-17 Milestone:Foraging15|A completed season gives families a record of reliable coastal gathering places.|camps|After a seasonal camp is completed
SeasonalFisherfolk|ShoreTents|Shore Tents|Housebuilding17 March11 Storage-15 Textiles:Recovery16|Light shelters follow fishing families from one landing to the next.
SeasonalFisherfolk|CuringRacks|Curing Racks|Storage17 Harvest12 Timber-15 Surplus:Trade15|Crews dry the part of the catch that nearby households cannot use at once.
SeasonalFisherfolk|SharedSkiffs|Shared Skiffs|Shipbuilding17 Hauling10 Industry-16 Tools:Repairs14|Small boats are built to carry several families' equipment between camps.
SeasonalFisherfolk|TideWatchers|Tide Watchers|Scouting16 Research13 Food-15 Early:Sailing15|Observers record the safest times to move boats close to shore.
SeasonalFisherfolk|CatchShares|Catch Shares|Happiness5 Recovery11 Trade-16 ShortMeals:Food16|Each crew reserves a portion of its catch for households unable to fish.
SeasonalFisherfolk|LandingTracks|Landing Tracks|Roadworks17 Hauling10 Materials-14 CommercialStaff:Trade16|Short paths link the temporary landing to traders waiting inland.
PilgrimCaravan|JourneyScribes|Journey Scribes|Research16 March11 Industry-14|Scribes record the destinations and order of visits for each caravan.|map|1|Preparing the national journey register
PilgrimCaravan|WitnessedJourneys|Witnessed Journeys|Happiness5 Recovery11 Growth-15 Milestone:Influence16|Returning pilgrims describe their visits at a public gathering.|journeys|After a pilgrimage is completed
PilgrimCaravan|WaysideKitchens|Wayside Kitchens|Food17 CivicBuilding11 Storage-16 ShortMeals:Foraging14|Hosts prepare a common meal from food gathered along the route.
PilgrimCaravan|RestDayLodges|Rest Day Lodges|Housebuilding16 Recovery12 March-17 LowTrust:Happiness5|Scheduled rest days give travelling groups time to settle differences.
PilgrimCaravan|PilgrimTokens|Pilgrim Tokens|Trade16 Industry13 Materials-16 Tools:Influence15|Craftspeople make small keepsakes for visitors to carry between destinations.
PilgrimCaravan|HighPassPilgrims|High Pass Pilgrims|Scouting18 March10 Harvest-15 Early:Roadworks16|Guides mark the difficult stages of the route for future trail crews.
PilgrimCaravan|SharedOfferings|Shared Offerings|TaxDiscontent-14 Storage12 Trade-17 Displaced:Growth15|Families combine contributions to help new arrivals complete their visits.
PilgrimCaravan|TravellingHistorians|Travelling Historians|Training17 Research10 Hauling-16 TeachingStaff:Influence16|Teachers compare the stories collected at successive stops on the journey.
""";
}
