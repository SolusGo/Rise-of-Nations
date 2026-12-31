namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterManufacturingSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.FactoryRepublic].PairBonus.Add(NationEffect.Industry, 0.12f);
        Governments[Government.IndustrialFederation].PairBonus.Add(NationEffect.Hauling, 0.12f);
        Governments[Government.ShipbreakingCompany].PairBonus.Add(NationEffect.Materials, 0.12f);
        ReadSignatureGroup(additions,ManufacturingSignatures);
    }

    private const string ManufacturingSignatures = """
MiningSyndicate|ConcessionSurveys|Concession Surveys|Scouting16 Research12 Quarrying-14|Surveyors compare rival claims before issuing extraction rights.|rights|1|Surveying mining rights
MiningSyndicate|RoyaltySettlements|Royalty Settlements|Trade16 Materials11 TaxDiscontent14 Milestone:Influence15|A completed concession establishes a public record of returns.|concessions|After a mining concession is completed
MiningSyndicate|OreSortingFloors|Ore Sorting Floors|IronMining17 Storage12 Hauling-15 Tools:Industry14|Workers separate ore at the mine before sending it to workshops.
MiningSyndicate|ReliefGalleries|Relief Galleries|Recovery16 Repairs12 Industry-14 Displaced:Housebuilding15|Miners put their shoring skills to use after a collapse.
ConstructionFirm|BidEstimators|Bid Estimators|Research15 Construction12 Trade-14|Estimators inspect available labour and supplies before quoting a price.|development|1|Preparing a development tender
ConstructionFirm|HandoverBooks|Handover Books|Repairs16 Storage10 Industry-13 Milestone:Influence16|A finished contract gives future clients a record of the firm's work.|contracts|After a construction contract is completed
ConstructionFirm|TimedDeliveries|Timed Deliveries|Hauling18 Construction10 Storage-16 CommercialStaff:Trade14|Merchants send materials to active sites as crews need them.
ConstructionFirm|OvertimeAgreements|Overtime Agreements|Training15 Construction12 Happiness-5 Arrears:Recovery15|A wage agreement reserves time off for crews facing delayed pay.
EnergyUtility|GridSurveyors|Grid Surveyors|Research16 Scouting12 Materials-14|Inspectors map service interruptions before assigning repair teams.|grid|1|Surveying energy services
EnergyUtility|RestorationPriorities|Restoration Priorities|Repairs17 CivicBuilding10 Trade-14 Milestone:Happiness6|Restored service gives households a reason to trust emergency priorities.|restored|After a service interruption is resolved
EnergyUtility|FactoryLoadLimits|Factory Load Limits|Recovery16 Storage11 Industry-14 Fuel:Construction14|Power restrictions preserve supplies for essential works.
EnergyUtility|RemoteServiceTeams|Remote Service Teams|March16 Repairs11 Trade-14 CapitalLost:Influence16|Crews keep outlying districts connected when the national seat is lost.
GlassmakersGuild|GlazingOrders|Glazing Orders|Industry16 Materials11 Quarrying-14|Glassworkers schedule limited batches around the needs of builders.|glass|1|Starting glass production
GlassmakersGuild|ClearPanes|Clear Panes|Housebuilding16 CivicBuilding11 Timber-14 Milestone:Research15|Finished panes let instrument makers compare new optical designs.|panes|After a pane is finished
GlassmakersGuild|HeatRecovery|Heat Recovery|Repairs16 Industry12 Storage-15 Fuel:Materials16|Glasshouses reuse furnace heat to prepare material for the next shift.
GlassmakersGuild|CratingBenches|Crating Benches|Storage17 Hauling10 Timber-15 Textiles:Trade16|Packers protect delicate panes with wooden crates and cloth liners.
SteelConsortium|MillAgreements|Mill Agreements|Industry17 Trade11 Storage-15|Buyers and mill owners agree on a sequence of steel deliveries.|steel|1|Preparing a steel contract
SteelConsortium|CertifiedConsignments|Certified Consignments|Materials16 Influence10 Trade-14 Milestone:Shipbuilding16|A completed delivery gives shipwrights confidence in the quality of the metal.|deliveries|After a steel delivery is completed
SteelConsortium|BilletReserves|Billet Reserves|Storage18 IronMining10 Hauling-14 Steel:Fortification15|The consortium holds a second supply of metal for urgent defensive works.
SteelConsortium|RollingMillFitters|Rolling Mill Fitters|Repairs17 Training11 Industry-14 Tools:Construction15|Specialists teach apprentices to maintain the rollers used for structural sections.
TimberCompany|ForestryBoundaries|Forestry Boundaries|Scouting16 Timber12 Roadworks-15|Surveyors mark mature stands before a concession opens.|concession|1|Preparing a forestry concession
TimberCompany|CuttingRecords|Cutting Records|Research14 Materials13 Trade-15 Milestone:Construction16|A completed harvest gives builders a practical estimate of timber supply.|harvests|After a forestry concession is fulfilled
TimberCompany|RestedCompartments|Rested Compartments|Foraging17 Growth11 Timber-15 FullMeals:Recovery14|Protected forest sections give gathering households time to recover.
TimberCompany|PortableSawmills|Portable Sawmills|Hauling15 Industry12 Storage-14 Fuel:Timber16|Moving saws closer to the forest reduces the weight of outgoing loads.
VolcanicEnclave|GeothermalSoundings|Geothermal Soundings|Research16 Scouting12 Construction-14|Surveyors mark hot ground before builders enter a district.|geology|1|Surveying geothermal terrain
VolcanicEnclave|SeasonedCrews|Seasoned Crews|Quarrying16 Training11 Recovery-14 Milestone:Industry15|A completed work cycle teaches manufacturers how to plan around interruptions.|cycles|After a geothermal work cycle
VolcanicEnclave|RidgelineRefuges|Ridgeline Refuges|March17 Roadworks11 Harvest-14 Displaced:Recovery16|Clearly marked paths lead families toward safer ground.
VolcanicEnclave|HeatproofDepots|Heatproof Depots|Storage17 Fortification12 Materials-15 Steel:Repairs14|Reinforced depots shelter repair supplies close to exposed sites.
FactoryRepublic|LineSupervisors|Line Supervisors|Training16 Industry12 Trade-15|Supervisors assign workers and materials to each production line.|line|1|Setting up a production line
FactoryRepublic|BatchRegisters|Batch Registers|Research15 Storage12 Industry-14 Milestone:Repairs16|Records from a finished run show where maintenance is most useful.|runs|After a production run is completed
FactoryRepublic|RotatingLineCrews|Rotating Line Crews|Industry18 Recovery10 Growth-14 FullMeals:Hauling15|One team rests while a second takes over the workshop floor.
FactoryRepublic|GuardedMachinery|Guarded Machinery|Recovery17 Happiness4 Industry-15 Tools:Training15|Operators practise working around newly fitted machine guards.
FactoryRepublic|RepairWindows|Repair Windows|Repairs18 Materials10 Industry-14 Steel:Construction15|Planned shutdowns let mechanics reinforce worn structures.
FactoryRepublic|FactoryCanteens|Factory Canteens|Food16 Growth10 Trade-14 ShortMeals:Recovery15|A canteen keeps workers fed between consecutive shifts.
FactoryRepublic|NightDispatch|Night Dispatch|Hauling16 Trade13 Happiness-5 Fuel:Industry15|Late deliveries keep machines supplied through the night.
FactoryRepublic|ShopFloorElections|Shop Floor Elections|TaxDiscontent-13 Happiness5 Training-14 LowTrust:Influence15|Crews select representatives to question production targets.
IndustrialFederation|DistrictSpecialisation|District Specialisation|Industry16 CivicBuilding12 Trade-15|Regional workshops concentrate on the trades their district can support.|district|1|Organising a specialised district
IndustrialFederation|LinkedOrders|Linked Orders|Hauling17 Materials10 Storage-14 Milestone:Industry16|A completed chain of orders gives factories a reliable production sequence.|chains|After a production chain is completed
IndustrialFederation|BufferWarehouses|Buffer Warehouses|Storage19 Materials9 Trade-15 IndustrialStaff:Repairs14|Factories draw on nearby reserves when suppliers need time for repairs.
IndustrialFederation|InterdistrictStandards|Interdistrict Standards|Research16 Industry10 Construction-14 Tools:Hauling15|Common fittings help separate districts assemble one product.
IndustrialFederation|MutualMaintenance|Mutual Maintenance|Repairs16 Training12 Growth-14 Steel:CivicBuilding15|Districts lend skilled mechanics to neighbouring public workshops.
IndustrialFederation|FreightCouncils|Freight Councils|Trade16 Roadworks11 Influence-14 CommercialStaff:Hauling16|Merchants negotiate access to busy roads on behalf of local factories.
IndustrialFederation|SpecialistLodgings|Specialist Lodgings|Housebuilding16 Growth12 Materials-15 Displaced:Industry14|New arrivals can find rooms close to workshops needing their skills.
IndustrialFederation|LocalSupplyPacts|Local Supply Pacts|Storage16 Happiness5 Trade-15 LowReserves:Materials16|Districts reserve inputs for neighbours who cannot afford distant purchases.
ShipbreakingCompany|SalvageBerths|Salvage Berths|Shipbuilding15 CivicBuilding12 Trade-14|Yards reserve a berth where retired vessels can be safely dismantled.|yard|1|Opening a breaking yard
ShipbreakingCompany|RetirementInventories|Retirement Inventories|Storage17 Research10 Sailing-14 Milestone:Materials16|A completed dismantling gives crews a guide to reusable fittings.|retired|After a vessel is retired
ShipbreakingCompany|RecoveredSpars|Recovered Spars|Timber15 Repairs12 Industry-14 Tools:Shipbuilding15|Joiners compare salvaged spars with fresh timber before refitting a ship.
ShipbreakingCompany|PlateSorting|Plate Sorting|Industry16 Storage12 Hauling-15 Steel:Construction15|Crews set aside reusable metal plates for builders.
ShipbreakingCompany|RopeSalvage|Rope Salvage|Materials16 Hauling10 Trade-14 Textiles:Repairs15|Riggers preserve sound lengths of rope for the repair sheds.
ShipbreakingCompany|RetiredMariners|Retired Mariners|Training16 Sailing10 Growth-13 Veterans:Recovery15|Experienced mariners teach new crews how to work around heavy equipment.
ShipbreakingCompany|DockSafetyWatch|Dock Safety Watch|Recovery17 Scouting11 Industry-14 Mobilised:Training15|Watch teams keep dock workers clear of dismantling equipment.
ShipbreakingCompany|SalvageAuctions|Salvage Auctions|Trade17 Influence10 Materials-14 CommercialStaff:Happiness5|Merchants invite households to bid for fittings released by the yard.
""";
}
