namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterNetworkSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.HighwayAuthority].PairBonus.Add(NationEffect.Roadworks, 0.13f);
        Governments[Government.LogisticsCorporation].PairBonus.Add(NationEffect.Hauling, 0.12f);
        Governments[Government.AirportAdministration].PairBonus.Add(NationEffect.Scouting, 0.11f);
        Governments[Government.CaravanCompany].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.FerryOperator].PairBonus.Add(NationEffect.Sailing, 0.12f);
        Governments[Government.RailwayEngineeringGuild].PairBonus.Add(NationEffect.Construction, 0.11f);
        Governments[Government.BicycleCourierRepublic].PairBonus.Add(NationEffect.March, 0.12f);
        Governments[Government.FreightBrokerage].PairBonus.Add(NationEffect.Trade, 0.11f);
        Governments[Government.InternationalTransportUnion].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.SpaceTransitAuthority].PairBonus.Add(NationEffect.Research, 0.12f);
        ReadSignatureGroup(additions,NetworkSignatures);
    }

    private const string NetworkSignatures = """
HighwayAuthority|RouteClassifications|Route Classifications|Roadworks17 Research10 Trade-14|Inspectors assign each highway a class according to its expected use.|classify|1|Classifying a highway
HighwayAuthority|MaintenanceCertificates|Maintenance Certificates|Repairs16 Influence12 Construction-15 Milestone:Hauling16|An inspected road gives carriers confidence to schedule heavier loads.|inspections|After a highway inspection
HighwayAuthority|ShoulderCrews|Shoulder Crews|Recovery16 Repairs11 Industry-14 Tools:Roadworks15|Crews repair roadside stopping places before working on new lanes.
HighwayAuthority|GranularFoundations|Granular Foundations|Quarrying17 Materials12 Timber-15 Steel:Construction14|Road gangs select local stone for stable approaches to steel structures.
HighwayAuthority|FreightBypasses|Freight Bypasses|Hauling17 Happiness4 FarmBuilding-15 Fuel:Trade16|A separate freight route keeps heavy traffic away from residential streets.
HighwayAuthority|RoadsideInns|Roadside Inns|Recovery17 Trade11 Food-15 CommercialStaff:Growth14|Travellers buy meals and rest near major junctions.
HighwayAuthority|ContingencyDetours|Contingency Detours|March16 Scouting12 Trade-15 CapitalLost:Hauling16|Detour maps keep supply teams moving when the capital becomes inaccessible.
HighwayAuthority|HighwayLighting|Highway Lighting|Roadworks16 Influence11 Materials-14 Fuel:Happiness5|Public lamps mark hazardous intersections for travellers after dark.
LogisticsCorporation|TransferAgreements|Transfer Agreements|Trade16 Hauling12 Storage-15|Carriers agree on the transfer point before accepting a combined journey.|contract|1|Arranging a multimodal contract
LogisticsCorporation|ContractLedgers|Contract Ledgers|Research15 Storage13 Industry-14 Milestone:Influence16|An order delivered across several routes becomes a public reference.|contracts|After a transport contract is fulfilled
LogisticsCorporation|IntermodalSheds|Intermodal Sheds|Storage17 CivicBuilding11 Timber-14 CommercialStaff:Trade15|Merchants reserve covered space between incoming and outgoing services.
LogisticsCorporation|CommonCargoFrames|Common Cargo Frames|Materials16 Hauling12 Trade-14 Steel:Repairs15|Carriers move the same reinforced frame between several modes of transport.
LogisticsCorporation|LastMileTeams|Last Mile Teams|March17 Hauling10 Growth-15 Displaced:Recovery16|Walking crews deliver essential supplies beyond the last usable stop.
LogisticsCorporation|ColdTransferRooms|Cold Transfer Rooms|Food16 Storage11 Materials-15 Fuel:Trade16|Climate-controlled rooms keep produce between scheduled departures.
LogisticsCorporation|UnloadingDrills|Unloading Drills|Training17 Recovery10 Hauling-14 Veterans:Industry14|Experienced crews demonstrate safe unloading before resuming normal throughput.
LogisticsCorporation|ContingencyShipments|Contingency Shipments|Storage16 Sailing12 Trade-15 ShortMeals:Food16|The company keeps alternate coastal routes available for food shortages.
AirportAdministration|DepartureWindows|Departure Windows|Research15 Trade12 Industry-14|Dispatchers compare flight requests with available runway time.|slots|1|Scheduling flight slots
AirportAdministration|ArrivalRecords|Arrival Records|Scouting17 Growth10 Trade-14 Milestone:Influence15|A recorded arrival gives partners evidence of a working connection.|arrivals|After an arrival is recorded
AirportAdministration|ApronMarshallers|Apron Marshallers|Training16 Hauling11 Recovery-14 Veterans:Scouting15|Experienced marshals teach crews to direct traffic clear of loading teams.
AirportAdministration|TerminalWorkshops|Terminal Workshops|Repairs17 CivicBuilding11 Trade-15 Tools:Industry15|Equipment is serviced beside the terminal between scheduled movements.
AirportAdministration|FuelPriorityRules|Fuel Priority Rules|Storage15 TaxDiscontent-11 Trade-14 Fuel:Hauling15|A public allocation list protects fuel for essential transfers.
AirportAdministration|GroundConnections|Ground Connections|Roadworks16 March12 Materials-15 CommercialStaff:Growth15|Ground operators organise passenger journeys beyond the terminal.
AirportAdministration|ReserveStands|Reserve Stands|Recovery16 Storage12 Construction-15 Mobilised:Hauling15|Extra waiting space keeps arriving crews clear of emergency traffic.
AirportAdministration|PassengerLounges|Passenger Lounges|Happiness5 CivicBuilding12 Materials-14 Displaced:Recovery16|Unused waiting areas can shelter households between journeys.
CaravanCompany|CaravanCharters|Caravan Charters|Trade17 Training10 Materials-15|Organisers recruit escorts and register merchants before departure.|caravan|1|Organising a merchant caravan
CaravanCompany|ConvoyRecords|Convoy Records|Influence16 Scouting12 Growth-15 Milestone:Hauling16|A completed journey establishes a route other carriers can follow.|convoys|After a caravan journey is completed
CaravanCompany|PackSaddlers|Pack Saddlers|Hauling16 Materials12 Industry-15 Textiles:March15|Saddlers fit each load to the animal carrying it.
CaravanCompany|EscortRotations|Escort Rotations|Infantry14 March12 Trade-14 Veterans:Recovery16|Retired guards teach escorts to rest without leaving the caravan unattended.
CaravanCompany|WaysideWells|Wayside Wells|Recovery17 Roadworks11 Quarrying-14 ShortMeals:Foraging15|Travellers camp near water and forage before returning to the road.
CaravanCompany|BazaarBookings|Bazaar Bookings|Trade16 Storage12 Influence-14 CommercialStaff:Happiness5|Travelling sellers reserve market space before their goods arrive.
CaravanCompany|RouteScouts|Route Scouts|Scouting18 March10 Hauling-15 Tools:Research15|Survey teams travel ahead to measure difficult stretches of road.
CaravanCompany|DepartureReserves|Departure Reserves|Food16 Storage13 Growth-15 LowReserves:Recovery14|Merchants hold provisions against delays that might exhaust their cash.
FerryOperator|LandingCharters|Landing Charters|Sailing16 Influence12 Trade-15|Settlements negotiate shared use of a landing before opening a ferry.|ferry|1|Chartering a ferry
FerryOperator|ShuttleCrossings|Shuttle Crossings|Hauling16 Growth12 Shipbuilding-14 Milestone:Trade16|The first completed crossing connects customers on opposite shores.|crossings|After a ferry crossing
FerryOperator|SlipwayCarpenters|Slipway Carpenters|Timber17 Repairs11 Industry-14 Tools:Shipbuilding16|Experienced joiners maintain ferry ramps and refit small vessels.
FerryOperator|WeatherHolds|Weather Holds|Recovery17 Scouting10 Sailing-14 HighTrust:Happiness5|Passengers receive regular updates while the ferry waits for safer conditions.
FerryOperator|FamilyTickets|Family Tickets|Growth16 Happiness5 Trade-16 Displaced:Recovery16|Displaced households cross together without dividing their belongings.
FerryOperator|LoadingMarshals|Loading Marshals|Training16 Hauling12 Trade-15 CommercialStaff:Sailing15|Trained marshals coordinate passenger groups with merchants' loads.
FerryOperator|EmergencySailings|Emergency Sailings|March16 Sailing12 Storage-14 ShortMeals:Food16|Crews make additional trips to supply isolated households.
FerryOperator|ShoreWorkshops|Shore Workshops|Repairs16 Shipbuilding12 Materials-15 Steel:Construction15|Small repair yards reinforce damaged landing structures between crossings.
RailwayEngineeringGuild|GradientSurveys|Gradient Surveys|Scouting16 Research12 Roadworks-14|Engineers compare slopes and curves before a rail alignment is approved.|survey|1|Surveying a rail route
RailwayEngineeringGuild|PermanentWayCrews|Permanent Way Crews|Construction17 Repairs10 Industry-15 Milestone:Hauling16|A finished rail project gives maintenance teams a reliable freight route.|projects|After a rail project is completed
RailwayEngineeringGuild|BallastQuarries|Ballast Quarries|Quarrying18 Roadworks11 Timber-14 Tools:Materials15|Quarry workers prepare graded stone for rail approaches.
RailwayEngineeringGuild|CuttingGalleries|Cutting Galleries|Fortification16 Construction12 Harvest-15 Steel:Recovery15|Reinforced structures shelter crews in deep railway cuttings.
RailwayEngineeringGuild|SleeperContracts|Sleeper Contracts|Timber17 Materials12 Trade-15 IndustrialStaff:Construction15|Sawmills set aside straight timbers for the track gangs.
RailwayEngineeringGuild|SurveyCamps|Survey Camps|March16 Housebuilding11 Trade-14 Displaced:Happiness5|Temporary quarters along the survey route can receive displaced families.
RailwayEngineeringGuild|BridgeInspectionCars|Bridge Inspection Cars|Repairs16 Scouting12 Trade-15 Fuel:March15|Mobile inspectors examine remote crossings between scheduled services.
RailwayEngineeringGuild|DistrictStations|District Stations|CivicBuilding16 Growth12 Materials-15 CommercialStaff:Trade15|Stations beside existing settlements provide places for local merchants.
BicycleCourierRepublic|CourierCooperatives|Courier Cooperatives|March16 Trade12 Materials-14|Neighbourhood riders share a booking desk and tools.|courier|1|Opening a courier service
BicycleCourierRepublic|LocalDrops|Local Drops|Hauling15 Happiness5 Storage-14 Milestone:Trade15|A successful local delivery brings repeat requests from nearby shops.|drops|After a local delivery
BicycleCourierRepublic|CycleLanes|Cycle Lanes|Roadworks17 Recovery10 Hauling-14 Displaced:March15|Marked lanes protect riders on short journeys through residential districts.
BicycleCourierRepublic|WheelRepairKiosks|Wheel Repair Kiosks|Repairs16 Industry11 Trade-15 Tools:March15|Mechanics keep commonly needed parts close to busy intersections.
BicycleCourierRepublic|ParcelPanniers|Parcel Panniers|Storage15 Hauling12 March-15 Textiles:Trade15|Reinforced cloth panniers let riders carry larger orders.
BicycleCourierRepublic|MarketShortcuts|Market Shortcuts|Scouting16 Trade12 Research-15 CommercialStaff:Hauling14|Merchants point out entrances that save riders a longer trip.
BicycleCourierRepublic|EmergencyMessengers|Emergency Messengers|March17 Recovery10 Industry-15 LowReserves:Influence15|Riders volunteer to carry urgent notices when paid transport is scarce.
BicycleCourierRepublic|SchoolRidingLessons|School Riding Lessons|Training16 Happiness4 Research-14 TeachingStaff:Recovery15|Teachers introduce new riders to the safest neighbourhood routes.
FreightBrokerage|BrokerDesks|Broker Desks|Trade16 Research11 Storage-15|Agents compare unused carrying space with outstanding consignments.|broker|1|Arranging freight brokerage
FreightBrokerage|MatchedLoads|Matched Loads|Hauling17 Influence10 Trade-14 Milestone:Materials16|A delivered load helps the broker locate reliable carriers for construction supplies.|matches|After a matched load is delivered
FreightBrokerage|EmptyReturnRegister|Empty Return Register|Storage16 Hauling13 Industry-15 CommercialStaff:Trade15|Merchants advertise goods along routes that would otherwise return empty.
FreightBrokerage|ShortNoticeContracts|Short Notice Contracts|March16 Trade12 Happiness-5 Fuel:Hauling16|Carriers on call collect urgent orders before the next scheduled departure.
FreightBrokerage|DamageHearings|Damage Hearings|Recovery16 TaxDiscontent-11 Trade-14 LowTrust:Influence15|Independent assessors hear disputes over damaged consignments.
FreightBrokerage|CarrierReferences|Carrier References|Influence16 Training11 Research-14 Veterans:Scouting15|Former escorts report which crews handle difficult routes reliably.
FreightBrokerage|BulkCargoRates|Bulk Cargo Rates|Materials16 Trade12 Growth-14 Steel:Construction15|Buyers combine orders for heavy building supplies into economical loads.
FreightBrokerage|FoodPriorityDesk|Food Priority Desk|Food17 Hauling10 Trade-15 ShortMeals:Happiness5|Brokers direct available carriers to the settlements missing meals.
InternationalTransportUnion|CorridorNegotiators|Corridor Negotiators|Influence17 Roadworks10 Trade-15|Negotiators identify the stretches of road each partner will maintain.|corridor|1|Negotiating a treaty corridor
InternationalTransportUnion|JointPassageRights|Joint Passage Rights|March16 Trade12 Storage-14 Milestone:Hauling16|A completed agreement gives freight operators an additional route.|corridors|After a corridor is completed
InternationalTransportUnion|CommonInspectionForms|Common Inspection Forms|Research16 Materials11 Trade-14 CommercialStaff:Hauling15|Merchants use one list of goods at successive inspections.
InternationalTransportUnion|RoadsideTranslation|Roadside Translation|Happiness5 Influence12 Industry-15 TeachingStaff:Trade15|Travelling interpreters explain passage terms to visitors.
InternationalTransportUnion|MaintenanceTreaties|Maintenance Treaties|Repairs17 Roadworks11 Trade-14 Tools:Construction15|Partner crews use common fittings along the shared route.
InternationalTransportUnion|EmergencyPassage|Emergency Passage|Recovery17 March11 Storage-15 Displaced:Growth16|Negotiated rest stops give displaced households a safe place to regroup.
InternationalTransportUnion|CoastalExtensions|Coastal Extensions|Sailing16 Shipbuilding12 Materials-15 Fuel:Trade15|Partner ports add water services where an overland corridor ends.
InternationalTransportUnion|PublicTollTables|Public Toll Tables|TaxDiscontent-14 Research11 Influence-14 LowTrust:Happiness5|Residents can compare published tolls with what carriers charge.
SpaceTransitAuthority|LaunchCalendars|Launch Calendars|Research16 Scouting11 Trade-15|Planners compare proposed departure times with landing capacity.|timetable|1|Scheduling launch services
SpaceTransitAuthority|CompletedFlights|Completed Flights|Influence17 Hauling10 Storage-15 Milestone:Trade16|A completed flight establishes a commercial connection for future consignments.|flights|After a flight is completed
SpaceTransitAuthority|LandingBeacons|Landing Beacons|Scouting17 Recovery10 Materials-15 Fuel:Influence14|Powered beacons guide returning crews toward prepared landing sites.
SpaceTransitAuthority|PayloadFixtures|Payload Fixtures|Materials16 Repairs12 Industry-15 Steel:Hauling16|Specialists secure loads in reusable metal frames.
SpaceTransitAuthority|RemoteTrackingSchools|Remote Tracking Schools|Training16 Research12 Trade-15 TeachingStaff:Scouting15|Visiting operators demonstrate how to follow distant journeys.
SpaceTransitAuthority|LaunchSiteRoads|Launch Site Roads|Roadworks16 Construction12 Harvest-15 IndustrialStaff:Hauling15|Manufacturers need direct routes for unusually large components.
SpaceTransitAuthority|LongMissionStores|Long Mission Stores|Storage18 Recovery10 Growth-15 FullMeals:Research15|Crews put aside supplies for extended periods away from home.
SpaceTransitAuthority|ArrivalHalls|Arrival Halls|CivicBuilding17 Happiness4 Materials-15 Late:Influence16|Public halls let families welcome returning crews and later visitors.
""";
}
