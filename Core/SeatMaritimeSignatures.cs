namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterMaritimeSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.CoastalTradingLeague].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.OceanicExplorationState].PairBonus.Add(NationEffect.Scouting, 0.12f);
        Governments[Government.MaritimeRescueUnion].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.HarbourRepublic].PairBonus.Add(NationEffect.Hauling, 0.12f);
        Governments[Government.FishingFleetFederation].PairBonus.Add(NationEffect.Food, 0.12f);
        Governments[Government.MarineResearchCommonwealth].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.NavalEngineeringAcademy].PairBonus.Add(NationEffect.Shipbuilding, 0.12f);
        Governments[Government.ArchipelagoCommonwealth].PairBonus.Add(NationEffect.Influence, 0.11f);
        ReadSignatureGroup(additions,MaritimeSignatures);
    }

    private const string MaritimeSignatures = """
ShipwrightGuild|HullDraughtsmen|Hull Draughtsmen|Shipbuilding17 Research12 Materials-17|Guild designers compare hull plans before promising a delivery date.|design|1|Opening a hull design office
ShipwrightGuild|DeliveredHulls|Delivered Hulls|Trade17 Industry12 Growth-16 Milestone:Shipbuilding16|A completed contract gives the yard a proven design to build again.|contracts|After a vessel contract is fulfilled
ShipwrightGuild|SlipwayFitters|Slipway Fitters|Hauling16 Repairs13 Quarrying-17 Tools:Construction15|Yard crews bring fitting tools and timber to the slipway in sequence.
ShipwrightGuild|RibStock|Rib Stock|Timber18 Storage11 Harvest-16 Steel:Repairs15|Builders hold curved timber in reserve for replacing damaged ribs.
FreePort|HarbourConcessions|Harbour Concessions|Trade18 Influence10 Industry-16|Merchants agree on privileges for visiting ships before the harbour opens.|privilege|1|Issuing a free-port charter
FreePort|VisitingCaptains|Visiting Captains|Sailing17 Research11 Storage-15 Milestone:Trade16|A visiting captain brings news of buyers and conditions in distant markets.|visits|After a harbour visit is completed
FreePort|OpenQuayLabour|Open Quay Labour|Hauling16 Growth13 Training-16 CommercialStaff:Storage15|Dockworkers take on new arrivals to handle busy tides and full warehouses.
FreePort|TollPetitions|Toll Petitions|TaxDiscontent-15 Trade10 Research-15 HighTax:Happiness5|Residents petition the harbour council when visiting ships receive preferential rates.
Admiralty|TheatreCharts|Theatre Charts|Sailing18 Scouting10 Industry-15|Admirals mark coastal responsibilities on a common chart before assigning officers.|theatre|1|Establishing naval theatres
Admiralty|ServicePromotions|Service Promotions|Training17 Influence11 Growth-16 Milestone:Sailing16|Advancement through service gives experienced sailors a say in future voyages.|promotions|After a promotion is confirmed
Admiralty|ShoreCommands|Shore Commands|TowerDamage17 Recovery10 Trade-14 Mobilised:Fortification16|Officers on shore organise watches and rest periods for returning crews.
Admiralty|FleetExercises|Fleet Exercises|March17 Shipbuilding11 Harvest-16 Veterans:Training15|Veterans rehearse the movement of crews between barracks and waiting ships.
FloatingCity|FloatingDesks|Floating Desks|CivicBuilding16 Sailing13 Timber-17|Carpenters fit public workspaces aboard vessels that travel with the city.|office|1|Chartering a floating office
FloatingCity|HarbourSessions|Harbour Sessions|TaxDiscontent-14 Influence11 Hauling-15 Milestone:Growth16|A completed session gives families confidence in the city's travelling services.|sessions|After a session is completed
FloatingCity|ModularCabins|Modular Cabins|Housebuilding17 Repairs11 Materials-17 Tools:Shipbuilding15|Interchangeable cabins let crews repair living quarters between crossings.
FloatingCity|FloatingLarders|Floating Larders|Storage18 Food10 March-15 Displaced:Recovery16|Mobile kitchens retain extra supplies for families arriving at new moorings.
HanseaticLeague|LeagueArticles|League Articles|Influence17 Trade12 Storage-16|Port delegates record the privileges available to members of the merchant league.|league|1|Forming a merchant league
HanseaticLeague|ConsignmentLedgers|Consignment Ledgers|Hauling17 Research12 Industry-17 Milestone:Trade16|A completed consignment gives buyers evidence of the league's reliability.|deliveries|After a delivery is completed
HanseaticLeague|SharedWarehouses|Shared Warehouses|Storage18 Sailing11 Growth-16 Surplus:Hauling16|Members reserve space for cargo arriving ahead of the next sailing.
HanseaticLeague|PortFactors|Port Factors|Trade17 Training11 Materials-15 CommercialStaff:Influence15|Experienced agents teach apprentices to represent several ports in one market.
IslandFederation|IslandDelegations|Island Delegations|Sailing16 Influence13 Food-16|Delegates share a vessel to attend the assembly from outlying islands.|federation|1|Chartering an island assembly
IslandFederation|RecordedDivisions|Recorded Divisions|Research16 TaxDiscontent-13 Industry-17 Milestone:Happiness5|Publication of the first vote gives distant residents an account of their representation.|votes|After a vote is held
IslandFederation|FederalLandingSites|Federal Landing Sites|Construction17 Hauling10 Trade-16 Tools:Shipbuilding14|Each member contributes labour to maintain common landing facilities.
IslandFederation|FerryHearings|Ferry Hearings|CivicBuilding16 Recovery13 Scouting-15 LowTrust:Influence17|Officers visit remote islands to hear complaints from residents unable to sail.
LighthouseCompact|LanternTenders|Lantern Tenders|Sailing16 Repairs13 Timber-15|Coastal keepers agree on the signals needed for each approach.|beacon|1|Chartering harbour lights
LighthouseCompact|PassageLogs|Passage Logs|Scouting17 Research12 March-16 Milestone:Sailing15|Accounts of completed passages help crews interpret distant lights.|passages|After a passage is completed
LighthouseCompact|BeaconFuelYards|Beacon Fuel Yards|Storage17 Timber11 Trade-16 Fuel:Recovery16|Keepers reserve fuel near the lights so crews can rest between watches.
LighthouseCompact|CoastWatchHouses|Coast Watch Houses|TowerDamage17 CivicBuilding11 Industry-14 LowReserves:Repairs15|Wardens share towers with signal crews when materials for separate buildings run low.
NavalArsenal|DockyardSpecialists|Dockyard Specialists|Shipbuilding17 Training12 Growth-16|Foremen choose a speciality for each yard and assemble its first crew.|arsenal|1|Specialising a naval arsenal
NavalArsenal|LaunchInspections|Launch Inspections|Repairs17 Research12 Trade-16 Milestone:Industry16|Inspection after a launch reveals where the next hull can be assembled faster.|launches|After a vessel is launched
NavalArsenal|FittingReserves|Fitting Reserves|Storage17 IronMining12 Scouting-16 Steel:Shipbuilding15|Dockworkers keep a reserve of metal ready for fitting out new vessels.
NavalArsenal|TimberBasins|Timber Basins|Timber16 Hauling13 Harvest-17 IndustrialStaff:Materials16|Yard hands sort logs at the water's edge before moving them inland.
PearlPrincipality|DivingLicences|Diving Licences|Sailing16 Trade13 Industry-16|Local boat owners agree how many crews may work each pearl site.|pearl|1|Licensing pearl beds
PearlPrincipality|PearlAssessors|Pearl Assessors|Research17 Trade11 Growth-16 Milestone:Influence16|A certified harvest earns the principality a place among respected suppliers.|harvests|After a pearl harvest is completed
PearlPrincipality|RestingBeds|Resting Beds|Recovery17 Food11 Trade-16 LowReserves:Foraging14|Crews alternate pearl gathering with coastal food work to give the beds time to recover.
PearlPrincipality|ShellInlay|Shell Inlay|Industry17 Materials11 Storage-15 Tools:Trade16|Craftspeople work discarded shells into fittings for sale at the harbour.
RiverRepublic|RiverPilots|River Pilots|Sailing17 Hauling12 Timber-16|Pilots take responsibility for assigning cargo to the boats serving each reach.|river|1|Establishing waterway obligations
RiverRepublic|LandingReceipts|Landing Receipts|Storage16 Trade13 Research-17 Milestone:Hauling15|Proof of delivery lets crews arrange the return load before departing.|legs|After a transport leg is completed
RiverRepublic|TowpathDuties|Towpath Duties|Roadworks17 March11 Food-15 FullMeals:Recovery16|Riverside households help maintain towpaths and rest stops for boat crews.
RiverRepublic|ShallowHulls|Shallow Hulls|Shipbuilding17 Sailing12 Materials-16 Early:Scouting15|Shallow craft let an early republic study the upper reaches of its river.
WhalingFleet|FleetRefits|Fleet Refits|Shipbuilding16 Repairs13 Trade-17|Shipwrights replace worn equipment with fittings suitable for observation.|transition|1|Funding the fleet transition
WhalingFleet|MigrationRecords|Migration Records|Scouting17 Research11 Industry-15 Milestone:Sailing15|A completed survey gives crews a seasonal chart for future crossings.|surveys|After a survey is completed
WhalingFleet|AlternateCatches|Alternate Catches|Food16 Foraging13 Storage-15 ShortMeals:Recovery16|Households diversify their sources of food while the fleet changes work.
WhalingFleet|CrewRetraining|Crew Retraining|Training18 Recovery10 Harvest-15 TeachingStaff:Industry16|Experienced sailors learn repair and workshop trades during the transition.
CoastalTradingLeague|SailingLists|Sailing Lists|Trade17 Sailing11 Storage-16|Merchants reserve cargo space by publishing a common sailing list.|schedule|1|Funding maritime timetables
CoastalTradingLeague|VoyageStatements|Voyage Statements|Hauling17 Influence10 Research-15 Milestone:Trade16|A completed voyage gives buyers a public example of the league's schedule.|voyages|After a voyage is completed
CoastalTradingLeague|ReturnCargoBrokers|Return Cargo Brokers|Trade18 Storage10 Growth-16 CommercialStaff:Hauling16|Agents arrange a buyer for goods carried on the homeward voyage.
CoastalTradingLeague|CoastalClockmakers|Coastal Clockmakers|Industry16 Research13 Timber-16 Tools:Sailing15|Instrument makers help captains compare arrival times in different harbours.
CoastalTradingLeague|CrewChangeHouses|Crew Change Houses|Recovery17 Housebuilding11 Food-15 FullMeals:March15|Rested crews wait near the landing to relieve those coming off a long voyage.
CoastalTradingLeague|SharedFreightRates|Shared Freight Rates|TaxDiscontent-14 Hauling11 Industry-14 LowTrust:Influence15|The league publishes common freight rates when merchants question the cost of service.
CoastalTradingLeague|TimetabledRefits|Timetabled Refits|Repairs17 Shipbuilding12 Trade-16 Steel:Materials15|Shipwrights plan maintenance around gaps between scheduled voyages.
CoastalTradingLeague|CoastalProvisioners|Coastal Provisioners|Food17 Storage11 Research-14 Surplus:Sailing15|Suppliers set aside food for crews departing before local markets open.
OceanicExplorationState|DiscoveryCommissions|Discovery Commissions|Scouting18 Research11 Hauling-15|Sponsors ask captains to name a question that their voyage can answer.|discovery|1|Funding a discovery commission
OceanicExplorationState|ReturnedCharts|Returned Charts|Sailing17 Training12 Industry-16 Milestone:Research16|A returning crew provides students with measurements from beyond familiar waters.|returns|After an expedition returns
OceanicExplorationState|BlueWaterStores|Blue Water Stores|Storage18 Sailing10 Growth-16 LowReserves:Materials15|Crews reserve space for essential equipment before taking on passengers.
OceanicExplorationState|BoatSoundings|Boat Soundings|Scouting16 Shipbuilding12 Harvest-15 Early:Sailing16|Shipwrights build small boats for measuring unfamiliar approaches.
OceanicExplorationState|SurveyInstruments|Survey Instruments|Research17 Industry12 Trade-17 Tools:Scouting15|Local makers produce instruments that crews can repair far from home.
OceanicExplorationState|ExpeditionRations|Expedition Rations|Food17 Recovery12 March-16 ShortMeals:Foraging15|Travellers ration food for the return and study unfamiliar coastal plants.
OceanicExplorationState|FamiliesAshore|Families Ashore|Happiness5 Housebuilding11 Trade-17 Displaced:Growth16|Port families offer rooms to the dependants of crews away at sea.
OceanicExplorationState|HomecomingLectures|Homecoming Lectures|Training16 Influence13 Hauling-16 TeachingStaff:Research15|Captains describe their discoveries to apprentices before returning to work.
MaritimeRescueUnion|ReadinessRotas|Readiness Rotas|Training17 Recovery12 Trade-17|Crews divide watches to keep a rested team available along the coast.|rescue|1|Funding a relief watch
MaritimeRescueUnion|RescueReturns|Rescue Returns|Sailing16 Influence13 Industry-16 Milestone:Happiness5|A successful rescue reassures households waiting for news of missing crews.|rescues|After a rescue is completed
MaritimeRescueUnion|RapidLaunches|Rapid Launches|Shipbuilding17 March11 Materials-16 Tools:Repairs16|Builders keep small rescue craft on slipways close to the crew houses.
MaritimeRescueUnion|CoastalLookouts|Coastal Lookouts|Scouting18 TowerDamage10 Timber-16 Early:Sailing14|Observers watch from high coastal positions while ships are out of sight of the port.
MaritimeRescueUnion|DryClothingStores|Dry Clothing Stores|Storage17 Recovery12 Hauling-16 Textiles:Growth15|Stations reserve warm clothing for travellers returning without belongings.
MaritimeRescueUnion|RecoveryCots|Recovery Cots|Housebuilding16 Recovery12 Growth-14 Displaced:Happiness5|Rescue workers keep spare beds for passengers unable to travel home immediately.
MaritimeRescueUnion|TowCrews|Tow Crews|Hauling17 Sailing11 Scouting-14 Fuel:Repairs15|Crews bring damaged craft back to a yard where repairs can begin.
MaritimeRescueUnion|NeighbouringStations|Neighbouring Stations|CivicBuilding17 Influence11 Research-16 LowTrust:Training15|Nearby crews train together so that each station knows what help to expect.
HarbourRepublic|BerthClerks|Berth Clerks|Trade16 Hauling12 Scouting-15|Clerks check expected arrivals before reserving dock space.|dock|1|Chartering a berth authority
HarbourRepublic|CompletedCalls|Completed Calls|Research16 Storage13 March-16 Milestone:Sailing16|Completed calls give harbour pilots a record of how long each vessel needs.|calls|After a port call is completed
HarbourRepublic|PrioritySlips|Priority Slips|Shipbuilding17 Repairs10 Trade-14 Mobilised:Hauling16|The harbour reserves urgent repair space for ships returning during mobilisation.
HarbourRepublic|OpenDockVotes|Open Dock Votes|TaxDiscontent-13 Influence12 Industry-15 LowTrust:Happiness5|Elected stewards explain the allocation of scarce berths at an open meeting.
HarbourRepublic|WaitingMoorings|Waiting Moorings|Sailing17 Recovery11 Timber-14 FullMeals:Trade15|Crews rest and take supplies while waiting for space at the quay.
HarbourRepublic|HarbourApproaches|Harbour Approaches|Roadworks16 Hauling13 Housebuilding-15 CommercialStaff:Storage15|Merchants keep the roads into the port clear for incoming cargo.
HarbourRepublic|DocksideLodgings|Dockside Lodgings|Housebuilding17 Trade10 Storage-15 Displaced:Recovery15|Port residents furnish rooms for passengers whose vessels have to wait.
HarbourRepublic|NightUnloading|Night Unloading|Hauling18 Industry11 Happiness-5 Fuel:Trade16|Extra lighting lets port crews clear crowded berths after dark.
FishingFleetFederation|FishingPermits|Fishing Permits|Sailing16 Food13 Industry-17|Crews agree which areas to work before leaving the federation's harbours.|fishing|1|Issuing fishing licences
FishingFleetFederation|LandingWeights|Landing Weights|Research16 Hauling12 Growth-16 Milestone:Food17|A recorded catch gives suppliers a basis for estimating future food needs.|catches|After a catch is landed
FishingFleetFederation|RotatingGrounds|Rotating Grounds|Foraging17 Recovery11 Trade-17 ShortMeals:Food16|Families gather food along the shore while crews give offshore grounds a rest.
FishingFleetFederation|MendingCircles|Mending Circles|Repairs18 Training10 Harvest-16 Textiles:Sailing15|Experienced fishers show younger crews how to patch nets and sails.
FishingFleetFederation|IceHoldStores|Ice Hold Stores|Storage18 Food11 Timber-17 Surplus:Trade16|Insulated holds preserve catches that local markets cannot take immediately.
FishingFleetFederation|SkipperCouncils|Skipper Councils|Influence16 Scouting11 Industry-17 LowTrust:TaxDiscontent-15|Captains compare the condition of fishing grounds before renewing local allocations.
FishingFleetFederation|SpareSpars|Spare Spars|Timber17 Shipbuilding11 Hauling-14 Tools:Repairs17|Carpenters prepare replacement spars during the quiet part of the season.
FishingFleetFederation|FishPorters|Fish Porters|Hauling17 Trade12 Research-17 CommercialStaff:Food14|Experienced porters move the freshest catch to nearby market stalls.
MarineResearchCommonwealth|ObservationStations|Observation Stations|Research17 CivicBuilding12 Materials-16|Coastal teams choose sites with stable ground for repeated readings.|observe|1|Funding a coastal observation station
MarineResearchCommonwealth|MissionLogs|Mission Logs|Scouting16 Research13 Timber-15 Milestone:Sailing16|A completed mission gives pilots an independent record of local currents.|missions|After a research mission is completed
MarineResearchCommonwealth|TideStaffs|Tide Staffs|Construction16 Sailing12 Timber-15 Early:Scouting15|Crews place graduated markers at the water's edge before more elaborate instruments arrive.
MarineResearchCommonwealth|SpecimenRooms|Specimen Rooms|Storage17 Training12 Trade-16 TeachingStaff:Research15|Teachers arrange collections for students preparing for work at sea.
MarineResearchCommonwealth|JointSurveyBoats|Joint Survey Boats|Shipbuilding16 Influence13 Harvest-15 Tools:Repairs15|Several communities share the cost of maintaining a coastal survey vessel.
MarineResearchCommonwealth|DriftStudies|Drift Studies|Research17 Foraging10 Hauling-15 ShortMeals:Food16|Students study which shores receive the most useful edible plants.
MarineResearchCommonwealth|StormObservers|Storm Observers|Scouting17 Recovery12 Growth-17 Fuel:Sailing16|Rotating crews maintain a watch shelter when weather keeps other boats ashore.
MarineResearchCommonwealth|BeachWorkshops|Beach Workshops|Industry16 Repairs12 Trade-14 IndustrialStaff:Materials15|Makers recover equipment from the beach and adapt it for further observation.
NavalEngineeringAcademy|EngineeringFaculty|Engineering Faculty|Training17 Research11 Timber-17|Instructors prepare a course in hull stresses and vessel handling.|academy|1|Chartering the engineering academy
NavalEngineeringAcademy|GraduateBerths|Graduate Berths|Industry17 Sailing10 Trade-15 Milestone:Shipbuilding17|The first graduate brings the academy's methods into a working yard.|graduates|After an engineer graduates
NavalEngineeringAcademy|HullTrials|Hull Trials|Research17 Shipbuilding12 Storage-17 Steel:Repairs15|Engineers compare the strength of different hull fittings on the water.
NavalEngineeringAcademy|ModelBasins|Model Basins|CivicBuilding16 Training13 Materials-16 TeachingStaff:Sailing15|Students study how small hulls respond to changes in load.
NavalEngineeringAcademy|LaunchTeams|Launch Teams|Hauling17 Shipbuilding11 Harvest-14 Tools:Construction16|Students help yard teams move a hull down the slipway.
NavalEngineeringAcademy|EngineRooms|Engine Rooms|Industry17 Repairs12 Food-17 Fuel:Sailing15|Trainees practise keeping machinery running during a long voyage.
NavalEngineeringAcademy|YardExaminers|Yard Examiners|Influence17 Training10 Research-14 IndustrialStaff:Materials15|Working shipwrights assess graduates on their use of scarce supplies.
NavalEngineeringAcademy|CrewSafetyClasses|Crew Safety Classes|Recovery17 Training12 Industry-17 Veterans:Happiness5|Experienced officers teach apprentices how to support tired crews at sea.
ArchipelagoCommonwealth|IslandServiceLists|Island Service Lists|CivicBuilding16 Sailing12 Trade-16|Administrators group distant islands into manageable rounds of public service.|services|1|Funding inter-island public services
ArchipelagoCommonwealth|CompletedCircuits|Completed Circuits|Recovery17 Growth12 March-16 Milestone:Influence16|A full round gives island households a reason to rely on the next visit.|rounds|After a service round is completed
ArchipelagoCommonwealth|TravellingClinics|Travelling Clinics|Recovery18 Hauling10 Storage-16 Displaced:Happiness5|Health workers take supplies to households unable to cross the water.
ArchipelagoCommonwealth|LibraryBoats|Library Boats|Training17 Sailing11 Industry-15 TeachingStaff:Research16|Teachers visit each landing with a selection of books for local pupils.
ArchipelagoCommonwealth|IslandStores|Island Stores|Storage17 Food12 Trade-16 LowReserves:Hauling16|Communities hold spare provisions for interruptions to the next supply round.
ArchipelagoCommonwealth|FerryBuilders|Ferry Builders|Shipbuilding16 Housebuilding13 Timber-17 Tools:Repairs16|Local carpenters divide their work between ferry hulls and homes near the landing.
ArchipelagoCommonwealth|IslandAssessors|Island Assessors|TaxDiscontent-13 Scouting12 Growth-16 HighTax:Influence16|Assessors visit small islands to account for the cost of distant services.
ArchipelagoCommonwealth|CommonLandingDays|Common Landing Days|Happiness5 Trade11 Research-16 Surplus:Food15|Families exchange food and goods on the day the public service boat arrives.
""";
}
