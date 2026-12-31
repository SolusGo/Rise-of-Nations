namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterTransportSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.TruckingFederation].PairBonus.Add(NationEffect.Hauling, 0.12f);
        Governments[Government.TaxiCooperative].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.PublicTransitAuthority].PairBonus.Add(NationEffect.Growth, 0.11f);
        Governments[Government.MaritimeFreightCompany].PairBonus.Add(NationEffect.Sailing, 0.12f);
        Governments[Government.NationalPostalService].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.CanalAuthority].PairBonus.Add(NationEffect.Sailing, 0.11f);
        Governments[Government.BridgeBuildersUnion].PairBonus.Add(NationEffect.Roadworks, 0.12f);
        ReadSignatureGroup(additions,TransportSignatures);
    }

    private const string TransportSignatures = """
RailwayCompany|RouteConcessions|Route Concessions|Research15 Roadworks12 Trade-14|Surveyors measure settlement access before preparing a railway charter.|concession|1|Preparing a railway concession
RailwayCompany|ThroughServices|Through Services|Hauling16 Growth12 Storage-15 Milestone:Trade16|Completed passenger and goods runs establish a reliable route to market.|services|After a railway service is completed
RailwayCompany|PlatformPorters|Platform Porters|Hauling17 Recovery10 Industry-13 CommercialStaff:Storage15|Station workers transfer heavy loads between trains and local warehouses.
RailwayCompany|LocomotiveSheds|Locomotive Sheds|Repairs16 Industry11 Timber-14 Fuel:Training15|Operating sheds give engineers a place to teach routine maintenance.
AirlineAlliance|AllianceOffices|Alliance Offices|Trade17 Influence10 CivicBuilding-15|Shared offices negotiate connecting routes between partner settlements.|alliance,partner|1|Organising an airline alliance
AirlineAlliance|ThroughTickets|Through Tickets|Growth15 Happiness4 Storage-14 Milestone:Influence16|A completed connecting journey gives passengers confidence in partner services.|connections|After a connecting journey is completed
AirlineAlliance|WeatherDiversions|Weather Diversions|Scouting17 Recovery10 Trade-14 Fuel:Hauling15|Observers identify alternative routes when normal connections are interrupted.
AirlineAlliance|BaggageTransfers|Baggage Transfers|Hauling17 Storage11 Materials-15 Textiles:Trade15|Ground crews use marked bags to keep cargo moving between services.
CourierCompany|DispatchDesks|Dispatch Desks|Hauling16 Trade11 Research-14|Clerks check deadlines and assign a waiting courier before accepting parcels.|dispatch|1|Dispatching a courier
CourierCompany|PunctualDeliveries|Punctual Deliveries|March16 Influence11 Storage-14 Milestone:Trade15|Meeting a deadline brings repeat orders from local merchants.|contracts|After an on-time delivery
CourierCompany|SpareSatchels|Spare Satchels|Storage16 March10 Industry-13 Textiles:Hauling16|Runners hand sealed bags to rested colleagues at district boundaries.
CourierCompany|RemoteCommissions|Remote Commissions|Scouting16 Recovery11 CivicBuilding-14 Displaced:Happiness5|Couriers trace households forced to move before their goods arrive.
TruckingFederation|DepotFranchises|Depot Franchises|CivicBuilding16 Trade11 Materials-15|Regional operators prepare loading space before accepting a franchise.|depot|1|Establishing a depot franchise
TruckingFederation|LongHaulLogs|Long Haul Logs|Research15 Hauling13 Industry-14 Milestone:Repairs16|A completed long journey reveals where vehicles need maintenance.|hauls|After a long-distance shipment arrives
TruckingFederation|DriverRestStops|Driver Rest Stops|Recovery17 Roadworks10 Trade-15 Fuel:March14|Roadside stations give crews a place to rest between loaded journeys.
TruckingFederation|ReturnLoads|Return Loads|Trade16 Storage11 Growth-14 CommercialStaff:Materials15|Merchants arrange for returning vehicles to collect building supplies.
TruckingFederation|DepotMechanics|Depot Mechanics|Repairs18 Training11 Industry-15 Tools:Hauling15|Each depot trains local workers to keep freight equipment moving.
TruckingFederation|BridgeWeightNotices|Bridge Weight Notices|Scouting16 Construction11 Hauling-15 Steel:Roadworks16|Surveyors divert heavy traffic while builders strengthen crossings.
TruckingFederation|RefrigeratedLoads|Refrigerated Loads|Food16 Hauling11 Storage-15 Fuel:Trade15|Fuelled carriers deliver fresh produce directly to buyers.
TruckingFederation|EmergencyFreight|Emergency Freight|Recovery16 Hauling12 Trade-15 Displaced:Housebuilding15|Displaced households receive priority for shelter materials.
TaxiCooperative|DriverLicences|Driver Licences|Training16 TaxDiscontent-10 Trade-14|Drivers demonstrate route knowledge before paying cooperative dues.|licence|1|Issuing a taxi licence
TaxiCooperative|HouseholdFares|Household Fares|Trade15 Growth12 Materials-14 Milestone:Happiness5|A completed household journey builds trust in local drivers.|fares|After a household journey is completed
TaxiCooperative|NightRanks|Night Ranks|March17 Recovery10 Happiness-4 Fuel:Influence15|Late shifts keep transport available to residents finishing work.
TaxiCooperative|SharedGarages|Shared Garages|Repairs16 CivicBuilding11 Industry-14 Tools:Materials14|Drivers share workshop space and recover serviceable parts.
TaxiCooperative|NeighbourhoodDispatch|Neighbourhood Dispatch|Scouting16 Hauling12 Trade-14 Displaced:Recovery15|Local dispatchers match vulnerable households to nearby drivers.
TaxiCooperative|FareHearings|Fare Hearings|Happiness5 TaxDiscontent-11 Influence-14 LowTrust:Trade15|A public hearing settles fare disputes between residents and drivers.
TaxiCooperative|AccessibleVehicles|Accessible Vehicles|Recovery16 Growth10 Materials-14 Steel:Repairs14|Crews adapt seating and boarding equipment for passengers needing assistance.
TaxiCooperative|MarketStands|Market Stands|Trade16 Roadworks12 Construction-14 CommercialStaff:Hauling15|Merchants reserve collection points for households carrying purchases.
PublicTransitAuthority|CommuterTimetables|Commuter Timetables|Research14 Hauling13 Trade-15|Planners compare shift times with departures from housing districts.|timetable|1|Preparing a commuter timetable
PublicTransitAuthority|WorkplaceConnections|Workplace Connections|March16 Happiness4 Storage-14 Milestone:Industry16|A completed commute shows employers which shifts the network can support.|commutes|After a commute is completed
PublicTransitAuthority|NeighbourhoodStops|Neighbourhood Stops|Housebuilding16 Roadworks12 Materials-15 Displaced:Recovery15|New residential streets receive access to essential services.
PublicTransitAuthority|PlatformShelters|Platform Shelters|CivicBuilding16 Recovery11 Timber-15 Textiles:Happiness5|Covered waiting areas protect residents between services.
PublicTransitAuthority|InterchangeHalls|Interchange Halls|Storage15 CivicBuilding13 Trade-15 CommercialStaff:Hauling16|Coordinated connections leave room for parcels and market goods.
PublicTransitAuthority|ShiftPasses|Shift Passes|Happiness5 Industry12 TaxDiscontent15 LowReserves:Growth14|Workers can reach their shifts before receiving their next pay.
PublicTransitAuthority|RollingStockWorkshops|Rolling Stock Workshops|Repairs17 Industry11 Materials-15 Tools:Training15|Fleet mechanics teach trainees to return vehicles to service.
PublicTransitAuthority|SchoolServices|School Services|Growth16 March10 Trade-15 TeachingStaff:Research15|School journeys take priority before lessons begin.
MaritimeFreightCompany|ContainerManifests|Container Manifests|Storage17 Trade11 Research-14|Clerks confirm cargo dimensions before reserving deck space.|manifest|1|Preparing a container manifest
MaritimeFreightCompany|ArrivalWindows|Arrival Windows|Sailing16 Hauling12 Storage-15 Milestone:Trade16|A completed manifest lets buyers plan purchases around the next arrival.|sailings|After a shipping manifest is fulfilled
MaritimeFreightCompany|PortCranes|Port Cranes|Hauling18 Construction10 Materials-15 Steel:Shipbuilding15|Steel lifting equipment serves cargo berths and neighbouring shipyards.
MaritimeFreightCompany|SealInspections|Seal Inspections|Research16 Influence11 Trade-14 Tools:Repairs14|Inspectors check fastenings before carriers move a container.
MaritimeFreightCompany|MixedConsignments|Mixed Consignments|Storage16 Hauling12 Industry-15 CommercialStaff:Trade15|Smaller shippers share unused capacity on a single voyage.
MaritimeFreightCompany|CoastalWarehouses|Coastal Warehouses|Storage18 Sailing10 Timber-14 ShortMeals:Food15|Port reserves can supply hungry settlements between arrivals.
MaritimeFreightCompany|HarbourTugs|Harbour Tugs|Sailing17 Repairs10 Trade-15 Fuel:Hauling16|Crews guide heavy vessels to the berth assigned for unloading.
MaritimeFreightCompany|ContainerReturns|Container Returns|Materials16 Trade11 Storage-14 LowReserves:Shipbuilding14|Returning containers carry recovered fittings back to the yard.
NationalPostalService|PostageIssues|Postage Issues|Trade15 Influence13 Materials-15|New stamps recognise local institutions and finance correspondence.|stamps|1|Issuing postage
NationalPostalService|HouseholdRounds|Household Rounds|March16 Growth10 Trade-14 Milestone:Happiness5|A completed delivery round connects families to the institutions they depend on.|letters|After a postal round is completed
NationalPostalService|ForwardingAddresses|Forwarding Addresses|Research15 Recovery11 Industry-14 Displaced:Influence15|Clerks redirect correspondence after a household changes address.
NationalPostalService|MailSortingRooms|Mail Sorting Rooms|Storage17 CivicBuilding11 Trade-14 TeachingStaff:Training15|Experienced readers teach new sorters the district lists.
NationalPostalService|RegisteredPackets|Registered Packets|Hauling16 Influence12 March-14 CommercialStaff:Trade15|Each handler records receipt before passing valuable packets onward.
NationalPostalService|PostalSavingsWindows|Postal Savings Windows|Storage16 TaxDiscontent-12 Industry-15 LowReserves:Happiness5|Residents can deposit small savings during regular visits to the post office.
NationalPostalService|RuralLetterCarriers|Rural Letter Carriers|Scouting17 March10 Harvest-14 Veterans:Roadworks14|Experienced carriers identify missing links on walking routes.
NationalPostalService|PublicNoticeBoards|Public Notice Boards|Influence15 Happiness5 Research-14 LowTrust:TaxDiscontent-14|Unclaimed notices remain visible outside the postal hall.
CanalAuthority|WaterwayConcessions|Waterway Concessions|Sailing16 Influence11 Trade-15|Operators agree on passage rights before opening a waterway.|passage|1|Arranging a waterway concession
CanalAuthority|LockPassageLogs|Lock Passage Logs|Research15 Hauling11 Industry-14 Milestone:Sailing16|A completed passage gives pilots a reliable estimate of waiting time.|passages|After a passage is completed
CanalAuthority|ChannelMaintenance|Channel Maintenance|Repairs17 Quarrying11 Harvest-14 Tools:Construction15|Stone crews repair banks and keep approaches clear.
CanalAuthority|TowpathStables|Towpath Stables|Hauling16 FarmBuilding11 Materials-15 FullMeals:March15|Rested teams help carriers move loads between crossings.
CanalAuthority|CanalWarehouses|Canal Warehouses|Storage17 Trade11 Timber-15 CommercialStaff:Hauling16|Traders hold outgoing goods near the next available passage.
CanalAuthority|GateEngineers|Gate Engineers|Training16 Repairs12 Research-15 Steel:Fortification14|Apprentices learn to maintain heavy gates under experienced supervision.
CanalAuthority|DroughtAllocations|Drought Allocations|Food15 TaxDiscontent-11 Sailing-14 ShortMeals:Harvest16|During shortages water allocations favour growers over commercial traffic.
CanalAuthority|CanalRescuePosts|Canal Rescue Posts|Recovery17 Scouting11 Storage-14 Displaced:Happiness5|Local crews keep watch beside isolated waterway settlements.
BridgeBuildersUnion|CrossingSurveys|Crossing Surveys|Scouting16 Research11 Trade-14|Surveyors compare access to both banks before drawing up plans.|plans|1|Surveying a crossing
BridgeBuildersUnion|OpeningCeremonies|Opening Ceremonies|Influence16 Happiness4 Materials-14 Milestone:Trade16|A commissioned crossing brings customers to previously isolated markets.|crossings|After a crossing is commissioned
BridgeBuildersUnion|StonePiers|Stone Piers|Quarrying17 Construction11 Timber-15 Tools:Repairs14|Quarry crews shape supports that can be repaired in place.
BridgeBuildersUnion|TimberSpans|Timber Spans|Timber18 Roadworks10 Storage-15 Displaced:Housebuilding14|Joiners assemble short crossings to reach new housing sites.
BridgeBuildersUnion|LoadNotices|Load Notices|Research14 Repairs13 Hauling-15 Steel:Construction15|Inspectors limit traffic until crews reinforce weak spans.
BridgeBuildersUnion|ApproachMarkets|Approach Markets|Trade17 Hauling10 FarmBuilding-14 CommercialStaff:Growth15|Merchants set up stalls beside newly accessible roads.
BridgeBuildersUnion|NightCrossingLamps|Night Crossing Lamps|March16 Recovery11 Industry-14 Fuel:Scouting15|Lit approaches help late travellers recognise the crossing from a distance.
BridgeBuildersUnion|PublicPassageCharters|Public Passage Charters|TaxDiscontent-13 Happiness5 Trade-14 LowTrust:Influence16|Local councils publish agreed tolls and protected household rights.
""";
}
