namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterWorksSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.ToolmakersCouncil].PairBonus.Add(NationEffect.Repairs, 0.12f);
        Governments[Government.CeramicGuild].PairBonus.Add(NationEffect.Storage, 0.11f);
        Governments[Government.TextileFederation].PairBonus.Add(NationEffect.Growth, 0.11f);
        Governments[Government.PaperMillState].PairBonus.Add(NationEffect.CivicBuilding, 0.12f);
        Governments[Government.MachineryWorks].PairBonus.Add(NationEffect.Industry, 0.12f);
        Governments[Government.PrecisionEngineeringGuild].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.RecyclingCommonwealth].PairBonus.Add(NationEffect.Materials, 0.12f);
        Governments[Government.IndustrialAutomationState].PairBonus.Add(NationEffect.Industry, 0.12f);
        Governments[Government.ArtisanRepublic].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.MegaprojectAuthority].PairBonus.Add(NationEffect.Construction, 0.12f);
        ReadSignatureGroup(additions,WorksSignatures);
    }

    private const string WorksSignatures = """
ToolmakersCouncil|ToolDemandSurveys|Tool Demand Surveys|Research15 Materials12 Industry-14|Surveyors visit idle worksites to identify missing tools.|survey|1|Surveying tool demand
ToolmakersCouncil|FulfilledRequests|Fulfilled Requests|Training16 Repairs11 Trade-14 Milestone:Industry16|Successful deliveries let toolmakers plan the next round of production.|supplied|After a tool request is supplied
ToolmakersCouncil|InterchangeableHandles|Interchangeable Handles|Timber16 Repairs12 Materials-15 Tools:Harvest15|Common handles let field crews replace worn implements quickly.
ToolmakersCouncil|MobileSharpening|Mobile Sharpening|March15 Industry12 Storage-14 IndustrialStaff:Quarrying15|Grinding crews visit workshops and quarries between working shifts.
ToolmakersCouncil|LoanChests|Loan Chests|Storage16 Happiness5 Trade-14 LowReserves:Construction15|Shared tools remain available to builders short of money.
ToolmakersCouncil|MineToolOrders|Mine Tool Orders|IronMining16 Materials12 FarmBuilding-15 Steel:Repairs14|The council reserves metal for heavy tools at working mines.
ToolmakersCouncil|ApprenticeToolkits|Apprentice Toolkits|Training16 Growth11 Storage-14 TeachingStaff:Research15|Students take a kit home to practise new techniques.
ToolmakersCouncil|RuralRepairDays|Rural Repair Days|Repairs17 FarmBuilding11 Trade-14 ShortMeals:Harvest15|Mechanics prioritise farm equipment in regions short of food.
CeramicGuild|KilnFoundations|Kiln Foundations|Construction16 Quarrying10 Timber-14|Masons level stone beds before potters install firing chambers.|kiln|1|Preparing a kiln
CeramicGuild|FiringLogs|Firing Logs|Research16 Industry11 Storage-14 Milestone:Materials16|A successful firing supplies the reference for later batches.|fired|After a kiln firing
CeramicGuild|ClayJarStores|Clay Jar Stores|Storage19 Food10 Trade-15 ShortMeals:Hauling15|Sealed containers protect food sent from district reserves.
CeramicGuild|RoofTileOrders|Roof Tile Orders|Housebuilding17 Repairs11 Industry-14 Displaced:Construction15|Tile makers reserve finished stock for families awaiting shelter.
CeramicGuild|DecorativeGlazes|Decorative Glazes|Influence16 Trade12 Materials-15 Fuel:Happiness5|A well-supplied kiln produces bright ceramics for public celebrations.
CeramicGuild|WaterJars|Water Jars|Recovery16 Hauling10 Storage-14 FullMeals:Growth15|Portable ceramic vessels support workers and families on long journeys.
CeramicGuild|KilnCooperatives|Kiln Cooperatives|Industry16 Happiness5 Influence-15 LowReserves:Materials15|Small workshops share a firing chamber to conserve scarce supplies.
CeramicGuild|ClayPipeSections|Clay Pipe Sections|FarmBuilding16 Repairs12 Quarrying-15 Tools:Harvest15|Potters produce standard sections for irrigation repairs.
TextileFederation|ClothingPatterns|Clothing Patterns|Research15 Materials12 Trade-14|Cutters compare pattern layouts before committing cloth.|pattern|1|Commissioning a clothing pattern
TextileFederation|SeasonalWardrobes|Seasonal Wardrobes|Recovery16 Growth11 Storage-14 Milestone:Happiness6|A completed clothing issue helps families prepare for a change of season.|clothed|After a clothing issue
TextileFederation|WinterLinings|Winter Linings|Recovery17 March11 Materials-15 Textiles:Training14|Warm clothing gives travelling crews extra time outdoors.
TextileFederation|SailclothOrders|Sailcloth Orders|Shipbuilding16 Sailing11 Industry-14 Textiles:Trade15|The federation reserves heavy cloth for coastal yards.
TextileFederation|GarmentMending|Garment Mending|Repairs17 Materials12 Trade-15 LowReserves:Happiness5|Neighbours exchange repaired garments when purchases are difficult.
TextileFederation|LoomTenders|Loom Tenders|Industry16 Training11 Harvest-14 Tools:Repairs15|Loom operators learn to correct faults before production stops.
TextileFederation|UniformCuttingRooms|Uniform Cutting Rooms|Training15 Storage12 Trade-15 Mobilised:Upkeep-14|Standard patterns help large companies use uniform stocks efficiently.
TextileFederation|HouseholdSpinning|Household Spinning|Growth16 Happiness4 Industry-15 Displaced:Trade15|Families can sell small quantities of thread after relocating.
PaperMillState|MillwrightPlans|Millwright Plans|Construction15 Industry12 Timber-14|Builders shape heavy wooden components for the new mill.|mill|1|Opening a paper mill
PaperMillState|OfficialStationery|Official Stationery|Storage16 TaxDiscontent-11 Trade-14 Milestone:CivicBuilding15|A first issue of paper equips clerks to coordinate public works.|issued|After a paper issue
PaperMillState|FibreSalvage|Fibre Salvage|Materials16 Repairs11 Storage-15 Textiles:Industry15|Unusable cloth returns to the mill as raw material.
PaperMillState|PulpwoodContracts|Pulpwood Contracts|Timber17 Hauling11 Foraging-15 IndustrialStaff:Materials14|Commercial cutters supply timber to working paper mills.
PaperMillState|TravellingPrinters|Travelling Printers|Influence16 March12 Research-15 LowTrust:Happiness5|Printers carry public announcements into districts far from the capital.
PaperMillState|SchoolPaperAllowance|School Paper Allowance|Research17 Growth10 TaxDiscontent15 TeachingStaff:Training15|A public allowance supplies exercise sheets for practical lessons.
PaperMillState|DuplicateLedgers|Duplicate Ledgers|Storage16 Recovery12 Materials-15 CapitalLost:Influence15|Duplicate records preserve access to public services after evacuation.
PaperMillState|FormLibraries|Form Libraries|CivicBuilding16 Research11 Trade-14 CommercialStaff:Hauling15|Standard dispatch forms circulate between civic offices and merchants.
MachineryWorks|MachineCommissions|Machine Commissions|Research15 Construction12 Industry-14|Engineers survey existing equipment before accepting an upgrade order.|order|2|Commissioning an upgrade
MachineryWorks|RetrofitManuals|Retrofit Manuals|Repairs16 Training12 Materials-15 Milestone:Industry17|A completed upgrade gives mechanics a repeatable installation procedure.|upgrades|After an equipment upgrade
MachineryWorks|InterchangeableDrives|Interchangeable Drives|Industry16 Materials11 Storage-14 Steel:Repairs16|Shared metal fittings keep several types of equipment in service.
MachineryWorks|InstallationTeams|Installation Teams|March16 Construction12 Trade-15 Tools:Hauling14|Equipped mechanics accompany new machinery to distant worksites.
MachineryWorks|PowerTrials|Power Trials|Research15 Repairs12 Trade-14 Fuel:Industry16|Technicians run workshop equipment under different loads.
MachineryWorks|FarmAttachments|Farm Attachments|Harvest16 FarmBuilding12 Industry-15 Tools:Food14|Workshops set aside time to fit equipment for field use.
MachineryWorks|HoistOrders|Hoist Orders|Hauling17 Quarrying10 Materials-14 IndustrialStaff:Construction15|Specialist hoists move heavy stone from the quarry to building crews.
MachineryWorks|OperatorGuarantees|Operator Guarantees|Training15 Recovery12 TaxDiscontent14 Veterans:Happiness5|Paid instruction helps former service members operate unfamiliar equipment.
PrecisionEngineeringGuild|GaugeMakers|Gauge Makers|Research16 Repairs11 Materials-15|Precision workers make matching gauges for separate production benches.|gauge|1|Calibrating a gauge
PrecisionEngineeringGuild|CertificationMarks|Certification Marks|Industry16 Influence10 Research-14 Milestone:Trade16|A certified component gives buyers a recognised reference.|certified|After a component is certified
PrecisionEngineeringGuild|ControlledWorkshops|Controlled Workshops|Industry17 Storage10 Happiness-5 Fuel:Research15|Workshop staff regulate working conditions to keep measurements consistent.
PrecisionEngineeringGuild|ReferencePieces|Reference Pieces|Storage17 Materials12 Trade-15 Tools:Repairs15|Fitters compare worn components against carefully preserved examples.
PrecisionEngineeringGuild|AssemblyTolerances|Assembly Tolerances|Construction16 Repairs12 Industry-15 Steel:Fortification14|Fitters inspect metal joints before raising a structure.
PrecisionEngineeringGuild|IndependentInspectors|Independent Inspectors|Research16 TaxDiscontent-10 Trade-14 LowTrust:Influence16|Inspectors publish measurements separately from the workshop that made each part.
PrecisionEngineeringGuild|PrecisionApprentices|Precision Apprentices|Training16 Research12 Growth-14 TeachingStaff:Industry15|Senior makers supervise repeated measurements by each apprentice.
PrecisionEngineeringGuild|InstrumentCases|Instrument Cases|Hauling16 Storage12 Materials-14 Textiles:Scouting15|Padded cases protect field instruments during transport.
RecyclingCommonwealth|CollectionDepots|Collection Depots|Storage16 Hauling12 CivicBuilding-14|Residents bring discarded items to marked sorting points.|depot|1|Opening a recycling depot
RecyclingCommonwealth|ReclamationCrews|Reclamation Crews|Repairs17 Training10 Construction-14 Milestone:Materials17|A completed recovery teaches crews which parts survive dismantling.|recovered|After materials are recovered
RecyclingCommonwealth|SalvagedFrames|Salvaged Frames|Housebuilding16 Materials12 Trade-15 Displaced:Construction15|Reusable frames go first to families waiting for new homes.
RecyclingCommonwealth|MetalSortingLines|Metal Sorting Lines|Industry16 Storage11 Hauling-14 Steel:Repairs15|Sorters reserve sound metal stock for the repair shop.
RecyclingCommonwealth|RemnantCloth|Remnant Cloth|Materials15 Recovery11 Industry-14 Textiles:Happiness5|Neighbourhood groups turn intact scraps into simple household goods.
RecyclingCommonwealth|LocalExchangeDays|Local Exchange Days|Trade16 Happiness5 Storage-15 LowReserves:Growth14|Households exchange usable goods before buying replacements.
RecyclingCommonwealth|DeconstructionPlans|Deconstruction Plans|Research15 Repairs13 Construction-15 Tools:Timber15|Plans show where carpenters can safely recover reusable beams.
RecyclingCommonwealth|CrateReturns|Crate Returns|Hauling16 Materials11 Industry-15 CommercialStaff:Trade15|Merchants return packing crates for the next delivery.
IndustrialAutomationState|LineDesigners|Line Designers|Research16 Construction11 Trade-15|Designers map which tasks can share one automatic line.|design|1|Designing an automatic line
IndustrialAutomationState|CycleCounters|Cycle Counters|Repairs16 Research12 Industry-15 Milestone:Hauling16|Completed operating cycles reveal where continuous deliveries would help.|cycles|After an operating cycle
IndustrialAutomationState|ManualOverrides|Manual Overrides|Recovery15 Training12 Materials-14 LowReserves:Industry14|Workers practise running production manually when maintenance funds run short.
IndustrialAutomationState|ScheduledLubrication|Scheduled Lubrication|Repairs18 Materials9 Industry-14 Fuel:Construction15|Crews service heavy equipment before it returns to construction work.
IndustrialAutomationState|PartsCabinets|Parts Cabinets|Storage17 Repairs12 Trade-15 Steel:Industry14|Stored metal components keep maintenance crews supplied.
IndustrialAutomationState|TransitionClasses|Transition Classes|Training16 Happiness5 Industry-15 TeachingStaff:Research14|Instructors help workers learn how to supervise automatic equipment.
IndustrialAutomationState|RemoteCutoffs|Remote Cutoffs|Recovery16 Scouting11 Materials-14 IndustrialStaff:Repairs15|Observers alert mechanics when an unattended line needs attention.
IndustrialAutomationState|UnattendedShifts|Unattended Shifts|Industry18 Storage10 Growth-14 Tools:Hauling15|Equipped workshops keep routine production moving between staffed shifts.
ArtisanRepublic|MasterStudios|Master Studios|Industry16 Training10 Materials-14|Craftspeople equip a dedicated studio for advanced work.|studio|1|Establishing a master workshop
ArtisanRepublic|SignedPieces|Signed Pieces|Trade16 Research12 Industry-15 Milestone:Influence16|A completed exceptional piece gives its maker a public reputation.|pieces|After a piece is completed
ArtisanRepublic|LimitedCommissions|Limited Commissions|Influence17 Happiness4 Trade-15 Surplus:Materials15|Patrons supply scarce materials for a small number of works.
ArtisanRepublic|CraftDemonstrations|Craft Demonstrations|Training16 Influence12 Industry-14 CommercialStaff:Trade15|Artisans demonstrate difficult techniques before a market audience.
ArtisanRepublic|MaterialSelection|Material Selection|Materials16 Research12 Hauling-15 Tools:Repairs15|Masters test individual pieces before accepting them for restoration.
ArtisanRepublic|WorkshopCourtyards|Workshop Courtyards|Happiness5 CivicBuilding12 Trade-14 TeachingStaff:Growth15|Shared courtyards give apprentices and their families a place to meet.
ArtisanRepublic|FamilyMarks|Family Marks|Growth14 Trade12 Research-14 HighTrust:Influence16|A family mark lets returning customers recognise a trusted maker.
ArtisanRepublic|TravellingExhibitions|Travelling Exhibitions|March16 Influence11 Storage-15 Textiles:Hauling14|Cloth wrappings allow delicate works to travel between districts.
MegaprojectAuthority|MasterPlanners|Master Planners|Research16 CivicBuilding11 Trade-14|Planners divide public works into stages with separate material requirements.|plan|2|Commissioning a master plan
MegaprojectAuthority|PhaseHandover|Phase Handover|Storage16 Training12 Construction-15 Milestone:Influence17|A finished stage gives later crews a visible standard to match.|stages|After a project stage is completed
MegaprojectAuthority|ConstructionCamps|Construction Camps|Housebuilding16 Hauling11 Food-14 Displaced:Recovery15|Work crews fit spare quarters for families displaced during construction.
MegaprojectAuthority|BulkStoneOrders|Bulk Stone Orders|Quarrying18 Materials10 Trade-15 Tools:Construction14|Toolmakers supply quarries committed to long building programmes.
MegaprojectAuthority|ServiceRoads|Service Roads|Roadworks17 Hauling12 FarmBuilding-15 Fuel:Industry14|Dedicated access routes keep heavy traffic clear of settlement streets.
MegaprojectAuthority|SurveyArchives|Survey Archives|Storage16 Research13 Materials-15 Late:Construction16|Later generations can resume work from the original surveys.
MegaprojectAuthority|InspectionGalleries|Inspection Galleries|Repairs16 Fortification12 Construction-15 Steel:Recovery14|Reinforced passages let inspectors reach buried structural supports.
MegaprojectAuthority|PublicProgressDays|Public Progress Days|Happiness5 Influence13 Industry-15 LowTrust:TaxDiscontent-14|Residents visit the works and question how contributions are spent.
""";
}
