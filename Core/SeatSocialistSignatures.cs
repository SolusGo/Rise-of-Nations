namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterSocialistSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.CommunistState].PairBonus.Add(NationEffect.Materials, 0.09f);
        Governments[Government.SocialistRepublic].PairBonus.Add(NationEffect.Trade, 0.08f);
        Governments[Government.SyndicalistFederation].PairBonus.Add(NationEffect.Hauling, 0.09f);
        Governments[Government.CouncilCommunism].PairBonus.Add(NationEffect.CivicBuilding, 0.08f);
        Governments[Government.AgrarianSocialism].PairBonus.Add(NationEffect.Harvest, 0.1f);
        Governments[Government.MarketSocialism].PairBonus.Add(NationEffect.Trade, 0.09f);
        Governments[Government.DemocraticSocialism].PairBonus.Add(NationEffect.Happiness, 3f);
        Governments[Government.CommunalRepublic].PairBonus.Add(NationEffect.Storage, 0.1f);
        Governments[Government.IndustrialCommune].PairBonus.Add(NationEffect.Repairs, 0.1f);
        Governments[Government.ResourceDistributionCouncil].PairBonus.Add(NationEffect.Hauling, 0.08f);
        Governments[Government.LabourCommonwealth].PairBonus.Add(NationEffect.Construction, 0.08f);
        Governments[Government.PlannedFederation].PairBonus.Add(NationEffect.Materials, 0.08f);
        Governments[Government.ParticipatorySocialism].PairBonus.Add(NationEffect.Industry, 0.08f);
        Governments[Government.CooperativeConfederation].PairBonus.Add(NationEffect.Hauling, 0.09f);
        Governments[Government.PublicHousingState].PairBonus.Add(NationEffect.Housebuilding, 0.1f);
        Governments[Government.UniversalProvisionRepublic].PairBonus.Add(NationEffect.Food, 0.09f);
        Governments[Government.PostScarcityCollective].PairBonus.Add(NationEffect.Research, 0.09f);
        Governments[Government.MutualAidCommune].PairBonus.Add(NationEffect.Recovery, 0.09f);
        ReadSignatureGroup(additions,SocialistSignatures);
    }

    private const string SocialistSignatures = """
TradeUnion|ShopFloorArbitration|Shop Floor Arbitration|TaxDiscontent-11 Industry8 CivicBuilding-8|Local arbitrators settle wage claims before convening public works committees.|mediate|1|Mediating a union dispute
TradeUnion|HazardPremiums|Hazard Premiums|IronMining14 Quarrying11 Upkeep12|Bargained danger allowances attract miners and raise the rates paid to soldiers.
TradeUnion|PortersAgreement|Porters' Agreement|Hauling15 Recovery8 Trade-11|Porters share heavy loads and close the market between shifts.
TradeUnion|PooledHardshipPay|Pooled Hardship Pay|Growth9 Storage11 Industry-9 ShortMeals:Food14|Members reserve a share of each shift's output for families who miss meals.
WorkersCooperative|ReinvestmentMeeting|Reinvestment Meeting|Industry13 Research10 Trade-11 Surplus:Materials10|Members retain profits to develop equipment and buy extra supplies when funds permit.|invest|1|Approving an enterprise investment
WorkersCooperative|OneMemberOneVote|One Member One Vote|Happiness4 TaxDiscontent-9 Construction-10|Major building contracts wait for a vote by all members.
WorkersCooperative|CooperativeNurseries|Cooperative Nurseries|Growth13 Recovery7 FarmBuilding-10|Workers vote to build a nursery in place of another barn.
WorkersCooperative|WarehouseRebates|Warehouse Rebates|Hauling11 Storage14 Trade-10|Members pay their share of freight costs in return for discounted storage.
CommunistState|PlanningSecretariat|Planning Secretariat|Industry14 Research8 CivicBuilding-10|Analysts compare production plans before allocating builders to public halls.|plan|2|Opening a two-year plan
CommunistState|CollectiveGranaryKeys|Collective Granary Keys|Storage16 Food9 Trade-12 ShortMeals:Hauling11|Local committees lock away reserve grain until meal shortages justify emergency deliveries.
CommunistState|SteelTarget|Steel Target|IronMining16 Industry9 Housebuilding-12|Foundry expansion claims workers and tools from residential construction.
CommunistState|UniversalWorkPlacement|Universal Work Placement|Training12 Materials12 Happiness-4|A central bureau trains residents for occupations with persistent shortages.
CommunistState|PublicCanteenNetwork|Public Canteen Network|Food14 Recovery8 Hauling-11|Delivery rounds supply communal dining rooms before private orders.
CommunistState|HarvestDelegations|Harvest Delegations|Harvest14 FarmBuilding9 Research-11|Students help collective farms repair barns and gather crops during busy months.
CommunistState|ReallocationReserve|Reallocation Reserve|Materials14 Repairs10 Storage-11 LowReserves:Construction9|Spare materials pass directly between worksites when the treasury cannot place new orders.
CommunistState|PublicTransportScheme|Public Transport Scheme|Hauling14 Roadworks10 TaxDiscontent12|A nationally financed carrier runs regular services on newly paved routes.
SocialistRepublic|PublicEquityOffice|Public Equity Office|Trade10 Industry13 Influence-11|The state's investment office lets mixed enterprises set their own operating rules.|nationalise|1|Purchasing a public stake
SocialistRepublic|HouseholdTradingRights|Household Trading Rights|Growth11 Trade12 Storage-11 LowTax:Food10|Families sell from home and keep larger market gardens when taxes are light.
SocialistRepublic|MunicipalUtilities|Municipal Utilities|Repairs14 Housebuilding10 TaxDiscontent12|Local levies connect new homes to publicly maintained services.
SocialistRepublic|PublicLandBank|Public Land Bank|FarmBuilding12 Growth11 Quarrying-10|The republic offers young households land once reserved for future quarries.
SocialistRepublic|MixedOwnershipClinics|Mixed Ownership Clinics|Recovery15 Research8 Trade-11|Independent practices contribute equipment to public treatment and research.
SocialistRepublic|LicensedWorkshops|Licensed Workshops|Industry13 Repairs10 Materials-11|Small workshops take repair orders and purchase supplies previously reserved for larger firms.
SocialistRepublic|CommunityEmploymentDesk|Community Employment Desk|Training12 CivicBuilding10 Upkeep10|The state pays service instructors to retrain residents for municipal jobs.
SocialistRepublic|IncomeFloor|Income Floor|Happiness5 Food9 Construction-12 ShortMeals:Recovery11|The republic protects grocery budgets ahead of contracts and increases care during shortages.
SyndicalistFederation|ChainDelegates|Chain Delegates|Hauling13 Materials11 Industry-10|Representatives settle supply disputes together while their production teams wait.|pact|1|Forming a supply compact
SyndicalistFederation|SmeltersSyndicate|Smelters' Syndicate|IronMining15 Industry10 Timber-11|Metalworkers claim fuelwood and ore ahead of timber merchants.
SyndicalistFederation|ShipwrightsCompact|Shipwrights' Compact|Shipbuilding16 Repairs8 Housebuilding-10|Carpenters share slipways and accept ship orders ahead of residential work.
SyndicalistFederation|PriorityCargoCards|Priority Cargo Cards|Hauling15 Trade8 Storage-11|Union cargo moves directly from producer to customer without entering reserve stores.
SyndicalistFederation|InterunionSchool|Interunion School|Training14 Research7 Industry-10 HighTrust:Repairs12|Trusted instructors share maintenance methods between unions during paid study leave.
SyndicalistFederation|CommonAccidentFund|Common Accident Fund|Recovery14 Happiness3 Trade-11|Export earnings insure workers across dependent trades.
SyndicalistFederation|HarvestSolidarity|Harvest Solidarity|Harvest14 Food8 Quarrying-10|Quarry teams help agricultural unions bring in the crop and receive grain in return.
SyndicalistFederation|JointContractCommittee|Joint Contract Committee|TaxDiscontent-12 Materials9 Construction-11|Open supply negotiations prevent hidden charges and postpone ground breaking.
CouncilCommunism|DelegatesBench|Delegates' Bench|CivicBuilding11 Training13 Industry-10|Shop councils release skilled workers to train regional representatives.|convene|1|Convening regional delegates
CouncilCommunism|WorkplaceMandates|Workplace Mandates|Industry14 TaxDiscontent-8 Influence-12|Each delegate carries binding shop floor instructions that limit national discretion.
CouncilCommunism|RegionalClearinghouse|Regional Clearinghouse|Hauling14 Storage11 Trade-12|Councils exchange their surplus through regional depots before reaching outside markets.
CouncilCommunism|RecallablePlanners|Recallable Planners|Happiness4 Research9 Construction-11 LowTrust:TaxDiscontent-12|Workers can reopen spending plans and demand an inquiry during a loss of confidence.
CouncilCommunism|ProductiveHoursCensus|Productive Hours Census|Materials13 Industry10 Growth-10|Councils count output by the hour and leave little room for family leave.
CouncilCommunism|DelegationHostels|Delegation Hostels|Housebuilding13 Recovery10 FarmBuilding-11|Councils convert agricultural buildings into lodging for travelling delegates.
CouncilCommunism|WorkshopClinics|Workshop Clinics|Recovery13 Repairs11 Research-11|Medical and technical staff respond to accidents together before returning to study.
CouncilCommunism|ServiceCouncils|Service Councils|Training11 Infantry12 Upkeep12|Elected service delegates secure paid practice shifts for infantry.
AgrarianSocialism|ParcelCensus|Parcel Census|FarmBuilding14 Growth9 CivicBuilding-10|Land surveyors assign fields to households before reserving public building sites.|allot|1|Making a farm allotment
AgrarianSocialism|HarvestCircles|Harvest Circles|Harvest16 Recovery7 Trade-11|Families gather crops in turn and keep the proceeds for meals and rest.
AgrarianSocialism|CommonDraftTeams|Common Draft Teams|Hauling12 FarmBuilding12 March-11|Shared teams transport equipment between farms instead of supporting marching columns.
AgrarianSocialism|WidowsAllotments|Widows' Allotments|Food13 Growth9 TaxDiscontent10|Rural taxes maintain household plots after the loss of a family member.
AgrarianSocialism|SeedLendingBarns|Seed Lending Barns|Storage15 Harvest10 Industry-11 Early:FarmBuilding10|Founding farms lend seed and build barns before opening industrial workshops.
AgrarianSocialism|FieldEdgeCommons|Field Edge Commons|Foraging15 Food7 Timber-9|Families keep hedges and wild fruit trees standing for common use.
AgrarianSocialism|CollectiveThreshing|Collective Threshing|Harvest14 Materials9 Hauling-11|Shared machines recover grain and straw but require longer trips from distant fields.
AgrarianSocialism|RotatingGrazingRights|Rotating Grazing Rights|Growth10 Food13 Housebuilding-12 ShortMeals:Foraging12|Pasture rights protect household herds and release extra gathering grounds when supplies fall short.
MarketSocialism|EnterpriseTenderBoard|Enterprise Tender Board|Trade14 Construction9 TaxDiscontent10|Competing public contractors promise early completion and charge the treasury for tender preparation.|tender|1|Holding an enterprise tender
MarketSocialism|SocialDividend|Social Dividend|Happiness4 Recovery9 Storage-11 Surplus:Growth11|Enterprise returns fund clinics before reserve stores and support new families in prosperous years.
MarketSocialism|MarketTestingRooms|Market Testing Rooms|Research14 Industry9 Materials-10|Public firms use raw materials to compare competing prototypes.
MarketSocialism|ServiceProfitRule|Service Profit Rule|CivicBuilding14 Food8 Trade-12|The state reserves part of each firm's trading income for kitchens and public halls.
MarketSocialism|EnterpriseAutonomy|Enterprise Autonomy|Industry14 Trade9 Influence-12|Local managers choose which orders to accept without waiting for national approval.
MarketSocialism|TransparentSubsidies|Transparent Subsidies|TaxDiscontent-13 Influence8 Hauling-11|Public reporting clarifies support for firms and adds paperwork to subsidised deliveries.
MarketSocialism|PriceComparisonStalls|Price Comparison Stalls|Trade13 Food9 Research-11|Public market analysts help buyers compare staple prices before taking on long studies.
MarketSocialism|CapitalRenewalFund|Capital Renewal Fund|Repairs16 IronMining8 Housebuilding-10|Profitable enterprises maintain mining equipment before financing new homes.
DemocraticSocialism|WelfareCanvass|Welfare Canvass|Influence12 Growth8 Industry-10|Parents take time away from work to campaign for family services.|campaign|1|Campaigning for welfare
DemocraticSocialism|MandatedBuyouts|Mandated Buyouts|Materials12 Construction11 Trade-12 HighTrust:CivicBuilding12|A popular cabinet can redirect newly acquired contractors into public works.
DemocraticSocialism|PensionBallot|Pension Ballot|Recovery15 Happiness3 Upkeep11|An electoral commitment extends pension support to former service personnel.
DemocraticSocialism|TenantDelegates|Tenant Delegates|Housebuilding15 TaxDiscontent-7 Quarrying-11|Tenant organisers win a levy exemption and priority access to building stone.
DemocraticSocialism|SchoolLunchMandate|School Lunch Mandate|Food14 Growth9 Storage-12 ShortMeals:Recovery12|A guaranteed lunch keeps children fed and releases emergency stores when meals are scarce.
DemocraticSocialism|MunicipalFranchiseVote|Municipal Franchise Vote|Trade13 Roadworks10 Influence-11|Voters assign regional carriers the right to maintain and serve market roads.
DemocraticSocialism|ParliamentaryCostOffice|Parliamentary Cost Office|Research13 TaxDiscontent-9 CivicBuilding-11|An independent budget estimate must accompany new proposals for social infrastructure.
DemocraticSocialism|ElectoralServiceCharter|Electoral Service Charter|CivicBuilding13 Recovery10 TaxDiscontent12|A welfare majority raises revenue for treatment rooms in public buildings.
CommunalRepublic|StoreCharter|Store Charter|Storage17 CivicBuilding8 Housebuilding-11|Chartering a store gives the commune first claim on suitable buildings.|store|1|Chartering a communal store
CommunalRepublic|NumberedFamilyBaskets|Numbered Family Baskets|Food13 Hauling10 Trade-11|A fixed basket for each household goes out before market goods.
CommunalRepublic|SharedRootCellars|Shared Root Cellars|Storage15 Recovery9 FarmBuilding-11|Communal cellars preserve food for sick residents and occupy the foundations of planned barns.
CommunalRepublic|NeighbourhoodBakers|Neighbourhood Bakers|Food14 Happiness3 Timber-10|Public ovens distribute warm bread and require regular supplies of fuelwood.
CommunalRepublic|HouseholdExchanges|Household Exchanges|Trade12 Growth9 Storage-10 FullMeals:Happiness3|Families exchange unused allocations and enjoy a broader choice once everyone is fed.
CommunalRepublic|EmergencyStoreKeys|Emergency Store Keys|Hauling13 Recovery9 TaxDiscontent11 ShortMeals:Food15|Wardens can release provisions during hunger without waiting for the normal accounts.
CommunalRepublic|ReturnableContainers|Returnable Containers|Materials14 Repairs9 Industry-10|Households return damaged jars for mending before potters start fresh batches.
CommunalRepublic|CommuneDeliveryDays|Commune Delivery Days|Hauling15 March8 Trade-10|Residents share carts and march routes but suspend ordinary sales during distribution.
IndustrialCommune|WorksJunction|Works Junction|Industry14 Hauling10 Roadworks-11|A dedicated connection moves products between factories before the town streets are paved.|network|1|Connecting factory workshops
IndustrialCommune|RotatingMaintenanceCrews|Rotating Maintenance Crews|Repairs17 Training8 Industry-11|A crew from each factory learns maintenance on the next factory's machinery.
IndustrialCommune|SalvageExchange|Salvage Exchange|Materials15 Repairs8 Trade-10 LowReserves:Industry12|Retired machinery supplies spare parts when the commune cannot afford imports.
IndustrialCommune|SharedPowerHouse|Shared Power House|Industry16 IronMining9 Happiness-5|A central works runs noisy pumps that keep the mine and its suppliers operating.
IndustrialCommune|PatternLibrary|Pattern Library|Research13 Materials11 Construction-11|Factories standardise designs to cut waste before issuing new construction contracts.
IndustrialCommune|EmergencyMachineShop|Emergency Machine Shop|Repairs16 Construction9 Training-11|A mobile workshop restores damaged sites and interrupts regular instruction.
IndustrialCommune|RailAndYardUnion|Rail and Yard Union|Hauling14 Storage10 FarmBuilding-11|Warehouse crews secure additional sidings on former agricultural plots.
IndustrialCommune|OccupationalMedicine|Occupational Medicine|Recovery16 Research8 Industry-11|Factory teams study the causes of accidents during scheduled production breaks.
ResourceDistributionCouncil|QueueInspector|Queue Inspector|TaxDiscontent-14 Hauling8 Research-10|Inspectors clear duplicate claims and publish the order of delivery ahead of other studies.|audit|1|Auditing priority queues
ResourceDistributionCouncil|EssentialGoodsLane|Essential Goods Lane|Food15 Recovery8 Trade-11 ShortMeals:Hauling13|Kitchens and clinics take the first carts when a shortage threatens meals.
ResourceDistributionCouncil|RepairPriorityCards|Repair Priority Cards|Repairs15 Materials9 Construction-12|Damaged sites receive materials before new building permits are filled.
ResourceDistributionCouncil|PublicWaitingLists|Public Waiting Lists|Influence12 Happiness4 Industry-11 LowTrust:TaxDiscontent-10|Residents can challenge queue positions at an open desk during working hours.
ResourceDistributionCouncil|SpoilageDeadlines|Spoilage Deadlines|Food13 Hauling12 Storage-12|Perishable food bypasses long storage queues and goes directly to kitchens.
ResourceDistributionCouncil|SmallOrderWindow|Small Order Window|Trade13 Growth8 Materials-10|Households collect small orders before bulk materials reach large projects.
ResourceDistributionCouncil|QuarterlyStockCount|Quarterly Stock Count|Storage16 Research8 Trade-11|Officials close stores to outside buyers while checking claims against the inventory.
ResourceDistributionCouncil|StrategicExemptions|Strategic Exemptions|Fortification13 TowerDamage10 Happiness-4|Defence orders bypass the public queue and anger residents waiting for supplies.
LabourCommonwealth|ServicePassbooks|Service Passbooks|TaxDiscontent-12 CivicBuilding11 Trade-10|Public offices validate work credits before granting commercial licences.|register|1|Registering a service entitlement
LabourCommonwealth|TransferableHours|Transferable Hours|Growth11 Recovery10 Industry-10|Workers transfer paid time to relatives who need care.
LabourCommonwealth|RoadCrewCredits|Road Crew Credits|Roadworks15 Hauling10 FarmBuilding-12|Residents earn freight allowances by repairing public routes instead of farm buildings.
LabourCommonwealth|MutualRepairNotes|Mutual Repair Notes|Repairs15 Housebuilding8 Storage-11|A family can trade completed work for supplies to maintain its home.
LabourCommonwealth|ClinicTimeBank|Clinic Time Bank|Recovery16 Happiness3 Training-10 ShortMeals:Food10|Care shifts earn treatment and meal credits that workers can redeem during shortages.
LabourCommonwealth|ApprenticeRecognition|Apprentice Recognition|Training13 Research10 Construction-11|Time spent teaching counts as public service even when the building crew loses a hand.
LabourCommonwealth|SeasonalCreditFairs|Seasonal Credit Fairs|Trade14 Food8 March-11 FullMeals:Happiness3|Workers exchange credits for farm produce at fairs that delay military orders.
LabourCommonwealth|PublicLabourPension|Public Labour Pension|Growth10 Happiness4 Upkeep11|Accrued service pays retirement benefits to households and former soldiers.
PlannedFederation|RegionalPlanningOffice|Regional Planning Office|CivicBuilding13 Research11 Hauling-10|Regional analysts prepare estimates and delay dispatch until local needs are counted.|commission|1|Commissioning a regional plan
PlannedFederation|InterregionalTransfers|Interregional Transfers|Hauling15 Materials9 Trade-11|Districts exchange supplies directly before placing orders with merchants.
PlannedFederation|CapitalReserveRule|Capital Reserve Rule|Storage16 Influence8 Growth-11|Central planners hold supplies back from new settlements for national commitments.
PlannedFederation|DistrictCropFloors|District Crop Floors|Harvest14 Food10 Industry-12 ShortMeals:FarmBuilding12|Crop guarantees direct workers to failing districts and release more crews during shortages.
PlannedFederation|RevisedDeliveryWindows|Revised Delivery Windows|Hauling13 Repairs10 Storage-11|Flexible shipments serve workshops as faults arise instead of rebuilding reserves.
PlannedFederation|PlanVarianceHearings|Plan Variance Hearings|TaxDiscontent-11 Research12 Construction-10 LowTrust:Influence10|Public explanations for missed targets delay building and restore credibility after a loss of trust.
PlannedFederation|NationalMachineryPool|National Machinery Pool|IronMining13 FarmBuilding10 Quarrying-11|The plan moves heavy equipment between iron pits and large farms, bypassing local quarries.
PlannedFederation|BalancedDevelopmentGrants|Balanced Development Grants|Roadworks14 Growth10 TaxDiscontent12|A national assessment funds road links for settlements overlooked in earlier plans.
ParticipatorySocialism|TargetBallots|Target Ballots|Industry13 Influence9 Training-10|Workers agree to output targets in meetings held during regular training hours.|ballot|1|Calling a production vote
ParticipatorySocialism|PrototypeVote|Prototype Vote|Research15 Materials8 Trade-10|Citizens fund design trials before placing competing products on the market.
ParticipatorySocialism|HouseholdDemandSurvey|Household Demand Survey|Food14 Growth8 Hauling-11 ShortMeals:Storage10|Detailed food requests slow deliveries but identify extra reserve space in a shortage.
ParticipatorySocialism|CapitalProposalFair|Capital Proposal Fair|Trade14 Industry10 Happiness-4|Rival plants compete for investment at a fair where only some promises can be kept.
ParticipatorySocialism|MinorityProductionQuota|Minority Production Quota|Happiness4 Research8 Industry-10|Production teams test minority proposals during regular shifts.
ParticipatorySocialism|CitizenWorksJury|Citizen Works Jury|Construction13 TaxDiscontent-9 Repairs-10|Citizens approve new building estimates before scheduling routine maintenance.
ParticipatorySocialism|DelegatedPurchaseOrders|Delegated Purchase Orders|Materials12 Hauling12 Influence-11 HighTrust:Repairs11|Trusted workshop delegates buy repair supplies directly and leave the capital less discretion.
ParticipatorySocialism|CommunityDesignShops|Community Design Shops|CivicBuilding14 Housebuilding9 Timber-10|Residents build full-size timber models of their chosen housing projects.
CooperativeConfederation|FreightNegotiators|Freight Negotiators|Hauling15 Trade9 Influence-11|Carrier delegates settle rates without consulting the central authority.|negotiate|1|Negotiating a freight pact
CooperativeConfederation|ReturnCargoClause|Return Cargo Clause|Materials13 Trade10 Storage-11|Member firms sell spare goods on return journeys instead of holding them in reserve.
CooperativeConfederation|SharedTollReceipts|Shared Toll Receipts|Roadworks14 Repairs10 TaxDiscontent11|A common toll finances repairs on roads used by several enterprises.
CooperativeConfederation|ColdStorePartnership|Cold Store Partnership|Storage17 Food8 Industry-10|Cold stores preserve produce while tying up technicians and machinery.
CooperativeConfederation|AutonomousPortCrews|Autonomous Port Crews|Shipbuilding13 Hauling12 Sailing-11|Crews stay in port longer to complete repairs and share dock labour.
CooperativeConfederation|CarrierReliefFund|Carrier Relief Fund|Recovery13 Growth10 Trade-11 LowReserves:Hauling11|Carriers set aside freight income to maintain routes when members run short of cash.
CooperativeConfederation|JointPackingStandards|Joint Packing Standards|Materials12 Industry12 Research-11|Uniform containers reduce waste and postpone experiments with new designs.
CooperativeConfederation|DisputeExchange|Dispute Exchange|TaxDiscontent-10 Influence12 Construction-10 LowTrust:Happiness3|A confederate hearing settles contested transport charges before construction resumes.
PublicHousingState|TenancyGuarantee|Tenancy Guarantee|Housebuilding14 Growth10 Storage-12|Each new tenancy reserves building supplies for the next household on the list.|guarantee|1|Issuing a housing guarantee
PublicHousingState|MaintenanceFirst|Maintenance First|Repairs17 Recovery7 Housebuilding-11|Housing teams remove hazards in occupied homes before accepting new contracts.
PublicHousingState|CompactCourtyards|Compact Courtyards|Growth11 Happiness4 Fortification-11|Families share courtyards on land originally held for defensive works.
PublicHousingState|PublicBrickworks|Public Brickworks|Quarrying15 Construction10 Trade-11|Housing contracts absorb the output of publicly owned stone yards.
PublicHousingState|RentReviewBoards|Rent Review Boards|TaxDiscontent-13 Happiness3 Industry-11 HighTax:Growth10|Hearings cost work hours but help families stay housed under heavy taxation.
PublicHousingState|SettlementExtensions|Settlement Extensions|Roadworks14 Housebuilding10 FarmBuilding-12|Services reach new housing districts at the expense of agricultural expansion.
PublicHousingState|HousingApprentices|Housing Apprentices|Training13 Construction11 Research-10 Early:Repairs10|First-generation builders learn by repairing small homes before attending formal courses.
PublicHousingState|AccessibleDwellings|Accessible Dwellings|Recovery16 Growth8 Materials-11|Wider doors and level entrances use more material but help residents remain at home.
UniversalProvisionRepublic|ServiceClinics|Service Clinics|Recovery16 CivicBuilding9 Trade-11|Clinics guarantee treatment to residents before accepting commercial patients.|clinic|1|Funding essential services
UniversalProvisionRepublic|MinimumMealBasket|Minimum Meal Basket|Food15 Growth8 Storage-12 ShortMeals:Hauling14|Distribution gives every household a share before laying down reserves.
UniversalProvisionRepublic|OutreachRounds|Outreach Rounds|Scouting11 Recovery13 Upkeep10|Paid teams learn distant routes to families who cannot reach a service centre.
UniversalProvisionRepublic|SchoolMaterialsGrant|School Materials Grant|Research14 Training10 Materials-11|Every student receives tools drawn from public stock.
UniversalProvisionRepublic|EmergencyFuelAllowance|Emergency Fuel Allowance|Timber14 Happiness4 Trade-11|Households obtain firewood before merchants can purchase timber.
UniversalProvisionRepublic|HouseholdServiceMap|Household Service Map|Roadworks12 Hauling13 Influence-10|Local service offices plan routes to isolated homes without waiting for national orders.
UniversalProvisionRepublic|CaregiverContracts|Caregiver Contracts|Growth12 Recovery11 Industry-12|A guaranteed care shift lets parents support relatives during working hours.
UniversalProvisionRepublic|PublicServiceReserve|Public Service Reserve|Storage15 Food10 Construction-11 LowReserves:Repairs11|Money for building projects goes into stores that keep essential services running during deficits.
PostScarcityCollective|AutomationLaboratory|Automation Laboratory|Research16 Industry9 Materials-12 Late:Repairs12|Automated prototypes consume valuable parts until advanced diagnostic systems can maintain them.|automate|2|Automating production
PostScarcityCollective|UniversalToolAccess|Universal Tool Access|Materials14 Repairs11 Trade-12|Residents borrow equipment freely and spend less on replacement tools.
PostScarcityCollective|DemandForecasting|Demand Forecasting|Storage14 Hauling12 Research-10|Computing time goes into matching supplies to delivery routes before original research.
PostScarcityCollective|ReducedWorkweek|Reduced Workweek|Happiness5 Growth8 Industry-12 Late:Industry11|Shorter shifts give households more time together and automated lines recover much of the lost output.
PostScarcityCollective|OpenFabricationPlans|Open Fabrication Plans|Industry13 Construction12 Influence-12|Unrestricted fabrication drawings let builders operate independently of central direction.
PostScarcityCollective|CircularMaterialBanks|Circular Material Banks|Materials16 Storage8 Quarrying-11|Automatic sorting recovers useful inputs from waste and leaves fewer hands at quarries.
PostScarcityCollective|ProvisionFloor|Provision Floor|Food13 Recovery10 Trade-12 FullMeals:Happiness4|Basic food is freely available and well-fed households enjoy more leisure.
PostScarcityCollective|RetrainingGuarantee|Retraining Guarantee|Training15 Research8 Industry-11|Displaced workers enter paid study before taking up new production roles.
MutualAidCommune|HouseholdCoordinators|Household Coordinators|Recovery14 Hauling9 Influence-11|Neighbours organise care visits and deliveries independently of the national office.|coordinate|1|Coordinating household assistance
MutualAidCommune|BarnRaisingCrews|Barn Raising Crews|FarmBuilding17 Growth8 Industry-11 Early:Housebuilding11|Volunteers help founding households build shelter before returning to workshops.
MutualAidCommune|BorrowedCarts|Borrowed Carts|Hauling16 Trade7 Storage-11|Spare carts circulate between families instead of standing ready at warehouses.
MutualAidCommune|SpareRoomRegister|Spare Room Register|Growth11 Happiness4 Housebuilding-10|Hosts welcome new families while builders postpone residential extensions.
MutualAidCommune|CommunityHarvestCall|Community Harvest Call|Harvest15 Food9 Training-11 ShortMeals:Foraging14|Volunteers leave drill for the harvest and gather wild foods if the crop falls short.
MutualAidCommune|NeighbourhoodRepairDays|Neighbourhood Repair Days|Repairs17 Materials8 Trade-10|Residents share spare parts at weekend workshops and buy fewer replacements.
MutualAidCommune|RotatingCareShifts|Rotating Care Shifts|Recovery15 Growth9 March-11|Families relieve one another at sickbeds before releasing recruits for campaigns.
MutualAidCommune|VoluntarySubscriptions|Voluntary Subscriptions|CivicBuilding12 TaxDiscontent-11 Trade-10 HighTrust:Construction12|Trusted organisers gather contributions for public works that replace some household purchases.
""";
}
