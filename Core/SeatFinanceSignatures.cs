namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterFinanceSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.CentralBank].PairBonus.Add(NationEffect.TaxDiscontent, -0.1f);
        Governments[Government.InvestmentFund].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.CooperativeBank].PairBonus.Add(NationEffect.Growth, 0.1f);
        Governments[Government.InsuranceMutual].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.MerchantBank].PairBonus.Add(NationEffect.Sailing, 0.1f);
        Governments[Government.DevelopmentBank].PairBonus.Add(NationEffect.Roadworks, 0.12f);
        Governments[Government.StockExchange].PairBonus.Add(NationEffect.Trade, 0.1f);
        Governments[Government.TreasuryRepublic].PairBonus.Add(NationEffect.TaxDiscontent, -0.12f);
        Governments[Government.CreditUnion].PairBonus.Add(NationEffect.Housebuilding, 0.12f);
        Governments[Government.VentureCapitalState].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.SovereignWealthFund].PairBonus.Add(NationEffect.Storage, 0.12f);
        Governments[Government.PensionCommonwealth].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.CommodityExchange].PairBonus.Add(NationEffect.Hauling, 0.11f);
        ReadSignatureGroup(additions,FinanceSignatures);
    }

    private const string FinanceSignatures = """
BankingHouse|LoanAppraisers|Loan Appraisers|Construction14 Research8 Trade-11|Surveyors estimate the productive value of each proposed building before lending begins.|appraise|1|Inspecting a development loan
BankingHouse|ReturningPrincipal|Returning Principal|Storage13 TaxDiscontent-8 Industry-12 Milestone:Housebuilding16|Repaid credit provides the capital for a second round of residential lending.|repaid|After a development loan is repaid
BankingHouse|GranaryReceipts|Granary Receipts|Food11 Storage16 Growth-13 ShortMeals:Hauling14|Depositors can pledge grain and call in deliveries during a shortage.
BankingHouse|BranchSafes|Branch Safes|Fortification16 Repairs8 CivicBuilding-12|Masons fit secure vaults beneath bank branches before taking on civic contracts.
AuctionExchange|IllustratedLots|Illustrated Lots|Research13 Trade12 Materials-11|Drawings let distant buyers compare lots before the exchange opens.|catalogue|1|Attracting bidders
AuctionExchange|HammerPrices|Hammer Prices|Trade14 Industry9 Storage-12 Milestone:Influence12|Recorded sales establish a public benchmark respected beyond the exchange.|auctions|After a completed auction
AuctionExchange|ReverseAuctions|Reverse Auctions|Roadworks14 Construction9 Happiness-5|Competing contractors underbid one another for the right to build public roads.
AuctionExchange|UnclaimedLots|Unclaimed Lots|Storage17 Repairs11 Trade-13 LowReserves:Materials14|Repairers restore unsold consignments and salvage the least valuable when cash runs low.
CentralBank|IssueAuditors|Issue Auditors|TaxDiscontent-15 Research9 Trade-12|Independent examiners compare circulating notes with the reserves backing them.|audit|1|Auditing monetary reserves
CentralBank|SettlementFinality|Settlement Finality|Hauling14 Industry11 Storage-15 Milestone:Trade15|Reliable settlement lets exporters ship without waiting for a second confirmation.|stable|After a period of monetary stability
CentralBank|EmergencyLiquidity|Emergency Liquidity|Recovery16 Happiness4 Growth-14 LowReserves:Trade15|Temporary credit keeps essentials available during a run on the treasury.
CentralBank|NoteEngravers|Note Engravers|Influence17 Research7 Industry-11|A small engraving school turns each issue of banknotes into an exhibition of national art.
CentralBank|SterilisationBonds|Sterilisation Bonds|Storage18 TaxDiscontent-8 Construction-15 Surplus:Happiness5|The bank takes spare funds out of circulation to dampen the cost of living.
CentralBank|InterbankClearing|Interbank Clearing|Trade17 Hauling9 CivicBuilding-15 CommercialStaff:Industry11|Merchants settle reciprocal bills together before placing the next round of orders.
CentralBank|WageIndexation|Wage Indexation|Happiness6 Growth8 TaxDiscontent14 Arrears:Recovery14|Regular pay reviews protect families but leave taxpayers carrying the adjustment.
CentralBank|RegionalIssueOffices|Regional Issue Offices|CivicBuilding14 Roadworks11 Influence-13|District offices distribute notes locally and maintain the routes linking them.
InvestmentFund|AllocationCommittee|Allocation Committee|Research14 Trade9 Construction-10|Directors compare expected yields before shifting funds between industries.|rebalance|1|Shifting investment focus
InvestmentFund|DividendReinvestment|Dividend Reinvestment|Industry16 Storage9 Growth-11 Milestone:CivicBuilding16|The first successful investment finances a programme of public buildings.|yields|After an investment pays a return
InvestmentFund|BridgePortfolio|Bridge Portfolio|Roadworks18 Hauling10 Repairs-13|Capital follows heavily travelled crossings at the expense of smaller maintenance jobs.
InvestmentFund|FoundryHoldings|Foundry Holdings|IronMining17 Industry12 Food-15 Steel:Construction12|A stake in iron works gives builders priority when steel accumulates.
InvestmentFund|TimberPartnerships|Timber Partnerships|Timber18 Materials9 Quarrying-14|The fund takes a share of sawmill output in exchange for new equipment.
InvestmentFund|TenantCoownership|Tenant Coownership|Housebuilding17 Happiness4 TaxDiscontent12 Displaced:Growth12|Rental projects reserve shares for tenants and give growing families priority during a housing shortage.
InvestmentFund|WorkingCapitalDesk|Working Capital Desk|Trade15 Materials10 Storage-14 CommercialStaff:Hauling12|Short advances pay suppliers so merchants can dispatch goods sooner.
InvestmentFund|PatientCapital|Patient Capital|Research16 Growth10 Trade-14 Late:Industry15|Directors back apprenticeships whose largest factory gains arrive in later ages.
CooperativeBank|ProxyBallots|Proxy Ballots|Happiness5 TaxDiscontent-12 Influence-11|Absent members entrust a neighbour with their vote on district credit.|ballot|1|Convening cooperative members
CooperativeBank|RatifiedBudgets|Ratified Budgets|FarmBuilding16 Housebuilding11 Construction-12 Milestone:Roadworks15|A ratified lending programme links financed plots with new roads.|ratified|After meeting a regional lending objective
CooperativeBank|FarmMachineryPool|Farm Machinery Pool|Harvest18 Repairs10 Trade-13 Tools:Industry11|Growers borrow implements from a workshop that also serves local manufacturers.
CooperativeBank|MemberGuarantees|Member Guarantees|Growth14 Housebuilding13 Storage-13 LowTrust:Recovery12|Neighbours stand surety for family loans and help borrowers recover when confidence falls.
CooperativeBank|VillageTreasurers|Village Treasurers|CivicBuilding14 TaxDiscontent-10 Trade-12|Local clerks keep branch accounts open for inspection at the meeting hall.
CooperativeBank|CommonTransportLoan|Common Transport Loan|Hauling18 Roadworks8 Research-12|An elected committee lends first to carriers who serve more than one village.
CooperativeBank|EqualCreditLimits|Equal Credit Limits|Happiness6 Growth9 Industry-16|Small borrowers share the available credit before larger manufacturers can apply.
CooperativeBank|HarvestInstalments|Harvest Instalments|Food13 Storage14 Growth-12 FullMeals:Trade13|Loans fall due after the harvest, releasing well-fed households to trade their surplus.
InsuranceMutual|DamageAssessors|Damage Assessors|Repairs14 Scouting10 CivicBuilding-11|Travelling assessors record the condition of damaged homes before crews arrive.|survey|1|Assessing household damage
InsuranceMutual|ReplacementCover|Replacement Cover|Storage16 Materials10 Trade-14 Milestone:Housebuilding16|A successful claim establishes plans for replacement homes.|claims|After the mutual settles a claim
InsuranceMutual|NeighbourhoodFirebreaks|Neighbourhood Firebreaks|Fortification15 Recovery12 Timber-14|Residents leave gaps between timber buildings to limit the spread of loss.
InsuranceMutual|ContinuityInsurance|Continuity Insurance|Industry14 Repairs12 Growth-15 Arrears:Happiness5|Workshop reserves support repairs and soften hardship when wages fall behind.
InsuranceMutual|WidowBenefits|Widow Benefits|Growth15 Happiness4 Upkeep14 Veterans:Recovery16|A levy supports bereaved households and former soldiers returning to civilian work.
InsuranceMutual|MobileClaimsOffice|Mobile Claims Office|March13 Roadworks13 Trade-14 CapitalLost:Influence13|Clerks travel with the relief column to keep settlements represented after losing the capital.
InsuranceMutual|MutualFoodCover|Mutual Food Cover|Food15 Storage11 Industry-14 ShortMeals:Foraging16|Participating households release stores and organise gathering parties in lean seasons.
InsuranceMutual|RepairDeductibles|Repair Deductibles|Materials14 TaxDiscontent-12 Happiness-4|Members supply the first materials for minor repairs to keep common contributions low.
MerchantBank|MarineUnderwriters|Marine Underwriters|Sailing14 Research9 Trade-11|A voyage survey weighs hazards before the bank agrees to cover cargo.|underwrite|1|Insuring overseas cargo
MerchantBank|ReturnedBills|Returned Bills|Trade17 Storage10 Influence-14 Milestone:Shipbuilding15|Settled expedition bills persuade shipwrights to expand their yards.|voyages|After a financed voyage succeeds
MerchantBank|FreightAdvances|Freight Advances|Hauling16 Sailing12 Storage-15|Carriers draw part of the freight charge before collecting a shipment.
MerchantBank|DocksideFactors|Dockside Factors|Trade16 Shipbuilding10 Food-14 CommercialStaff:Repairs13|Bank agents arrange repairs for merchants waiting at the wharf.
MerchantBank|BottomryLoans|Bottomry Loans|Shipbuilding18 Trade10 Growth-13 LowReserves:Sailing12|Captains short of ready money pledge their vessel to finance another voyage.
MerchantBank|OverlandCorrespondents|Overland Correspondents|Roadworks14 Influence11 Sailing-12|Inland banking agents maintain the courier routes used to settle foreign accounts.
MerchantBank|ExportPackingCredit|Export Packing Credit|Storage15 Sailing12 Industry-12 Textiles:Hauling14|The bank funds padded cases and pays porters to handle fragile exports.
MerchantBank|ReturningCrewFund|Returning Crew Fund|Recovery16 Happiness5 Upkeep12|A share of each expedition budget supports recuperation ashore.
DevelopmentBank|SiteInspectors|Site Inspectors|Scouting14 Construction10 Trade-13|Inspectors visit stalled works before approving an extension.|inspect|1|Extending a public works deadline
DevelopmentBank|CompletionCertificates|Completion Certificates|Research13 Influence12 Storage-12 Milestone:CivicBuilding17|The first completed loan supplies a model for future public tenders.|works|After a financed project is completed
DevelopmentBank|PublicUtilityBonds|Public Utility Bonds|CivicBuilding18 Growth9 TaxDiscontent15|A pledge of future revenues pays for facilities in growing settlements.
DevelopmentBank|ApproachRoads|Approach Roads|Roadworks19 Hauling7 Repairs-14|Each project receives a funded access route before maintenance allocations begin.
DevelopmentBank|StoneSupplyLoans|Stone Supply Loans|Quarrying18 Materials11 Timber-14 Tools:Construction12|Quarry equipment loans give larger building projects a steadier supply of stone.
DevelopmentBank|EmergencyRebuilding|Emergency Rebuilding|Repairs17 Housebuilding12 Industry-15 Displaced:Hauling14|Households left without homes receive priority deliveries for rebuilding.
DevelopmentBank|IrrigationFinance|Irrigation Finance|FarmBuilding18 Harvest11 Trade-15|The bank accepts future crops as repayment for irrigation works.
DevelopmentBank|WorksiteRetention|Worksite Retention|Storage14 Repairs13 Construction-14|Part of the contract is held back until builders correct defects.
StockExchange|PublicFilings|Public Filings|Research14 Influence10 Industry-12|Company officers publish production accounts before seeking another listing.|disclose|1|Restoring shareholder confidence
StockExchange|TurnoverIndex|Turnover Index|Trade18 Hauling9 Storage-14 Milestone:Research14|Settled share trades provide a new series of figures for market analysis.|trades|After a completed share trade
StockExchange|FactoryListings|Factory Listings|Industry17 Construction10 Happiness-5 IndustrialStaff:Trade13|Mill owners list shares to raise capital for expanding their works.
StockExchange|MinorityProtection|Minority Protection|TaxDiscontent-14 Happiness4 Influence-12|Small shareholders can challenge directors before a local hearing.
StockExchange|OpeningBell|Opening Bell|Trade16 March10 Recovery-13|Early market hours favour fast messengers and leave runners little rest.
StockExchange|SecurityReceipts|Security Receipts|Storage18 Materials11 Growth-14 CommercialStaff:Trade11|Merchants can pledge inspected stock to cover purchases on the exchange.
StockExchange|CircuitBreakers|Circuit Breakers|Recovery14 TaxDiscontent-10 Trade-14 LowTrust:Happiness6|Trading pauses preserve confidence when a loss of trust threatens a panic.
StockExchange|DividendCalendar|Dividend Calendar|Growth13 Happiness4 Storage-13 Surplus:Housebuilding14|Regular distributions help families plan purchases and larger home improvements.
TreasuryRepublic|DebtConversionDesk|Debt Conversion Desk|TaxDiscontent-13 Research10 CivicBuilding-14|Trained clerks renegotiate repayment dates before a bond matures.|refinance|1|Extending a bond term
TreasuryRepublic|RedemptionRegister|Redemption Register|Influence16 Growth9 Trade-12 Milestone:Construction15|Repayment on the public record brings builders back to the tender room.|redeemed|After a sovereign bond is redeemed
TreasuryRepublic|SinkingFund|Sinking Fund|Storage19 Upkeep-9 Industry-14 Surplus:Recovery13|The republic sets aside part of every surplus for leaner years.
TreasuryRepublic|RoadTollPledge|Road Toll Pledge|Roadworks18 Repairs12 Trade-16|Future toll receipts secure loans for road construction and maintenance.
TreasuryRepublic|BudgetHearings|Budget Hearings|Happiness5 TaxDiscontent-11 Construction-13 HighTax:Influence13|Open hearings explain the cost of servicing public debt to heavily taxed districts.
TreasuryRepublic|DefenceDebentures|Defence Debentures|Fortification18 Training10 Growth-14 Mobilised:Upkeep-11|Long bonds spread the cost of maintaining a large garrison.
TreasuryRepublic|WagePriority|Wage Priority|Recovery15 Happiness4 Research-12 Arrears:Industry15|Outstanding wages take precedence over new research commissions.
TreasuryRepublic|DebtCeiling|Debt Ceiling|Upkeep-13 Materials11 Construction-13 LowReserves:Repairs16|When new borrowing is constrained, the treasury favours maintaining existing buildings.
CreditUnion|SavingsOrganisers|Savings Organisers|Growth13 CivicBuilding12 Trade-14|Outreach workers recruit families at a network of neighbourhood meeting halls.|organise|1|Expanding the savings circle
CreditUnion|FirstHomeGrants|First Home Grants|Happiness5 Materials9 Storage-12 Milestone:Housebuilding17|A successful grant gives builders a repeatable plan for starter homes.|grants|After a household receives a grant
CreditUnion|PassbookAccounts|Passbook Accounts|Storage16 TaxDiscontent-11 Influence-13|Families keep their own dated record of deposits and contributions.
CreditUnion|WeddingShares|Wedding Shares|Growth17 Happiness4 Trade-15 LowTax:Housebuilding14|New couples exchange savings shares and put spare income toward a home.
CreditUnion|ToolPurchaseClub|Tool Purchase Club|Industry14 Repairs11 Trade-12 Tools:Materials13|Members buy workshop tools in bulk and share them with local builders.
CreditUnion|EmergencyWithdrawals|Emergency Withdrawals|Recovery17 Hauling9 Storage-13 ShortMeals:Food14|Emergency withdrawals pay for food deliveries when meals run short.
CreditUnion|SmallGardenLoans|Small Garden Loans|FarmBuilding16 Food12 Quarrying-13|Homeowners use modest advances to establish household gardens.
CreditUnion|SchoolSavingsBooks|School Savings Books|Research14 Growth10 Industry-11 TeachingStaff:Influence13|Teachers oversee accounts that introduce young savers to local institutions.
VentureCapitalState|FounderMentors|Founder Mentors|Research16 Industry8 Trade-12|Experienced inventors coach founders through the first prototype cycle.|mentor|1|Mentoring a prototype team
VentureCapitalState|PatentRoyalties|Patent Royalties|Trade16 Influence10 TaxDiscontent13 Milestone:Research16|Licensing income from the first patent supports another round of experiments.|patents|After an invention earns a patent
VentureCapitalState|WorkshopIncubators|Workshop Incubators|Industry17 CivicBuilding9 Storage-14 Tools:Repairs13|Shared workshops give inventors access to equipment and repair benches.
VentureCapitalState|PilotOrders|Pilot Orders|Construction14 Materials12 Growth-13|Builders agree to purchase small runs of otherwise unproven components.
VentureCapitalState|FailedVentureSalvage|Failed Venture Salvage|Repairs15 Materials12 Happiness-4 LowReserves:Industry14|Unsuccessful ventures return reusable parts to workshops short of capital.
VentureCapitalState|SeedGrants|Seed Grants|Research16 Happiness4 TaxDiscontent14 Early:Industry12|Small public grants help early workshops try unfamiliar production methods.
VentureCapitalState|EquipmentLeasing|Equipment Leasing|Hauling15 Industry11 Storage-15 Fuel:Trade14|Manufacturers lease vehicles and machinery to expand deliveries when fuel is plentiful.
VentureCapitalState|FounderBuyouts|Founder Buyouts|Growth14 Trade11 Research-13 Surplus:Happiness5|Inventors can sell their interests and use the proceeds to support their families.
SovereignWealthFund|AssetHedges|Asset Hedges|Storage17 Research8 Trade-12|Analysts arrange protection for assets held through a downturn.|hedge|1|Insuring long-term assets
SovereignWealthFund|VestingSchedule|Vesting Schedule|CivicBuilding16 Industry11 Growth-13 Milestone:Influence15|A matured investment demonstrates that the fund can sustain public commitments.|vested|After a long-term investment vests
SovereignWealthFund|IntergenerationalShares|Intergenerational Shares|Growth16 Happiness4 Construction-14 Late:Research15|Assets reserved for future generations eventually endow advanced study.
SovereignWealthFund|MineRoyalties|Mine Royalties|IronMining17 Quarrying12 TaxDiscontent13|A public stake in mines expands extraction and attracts scrutiny of the revenue share.
SovereignWealthFund|ForestEndowment|Forest Endowment|Timber16 Foraging11 Industry-14|Income from managed woodland supports continued access for gatherers.
SovereignWealthFund|InfrastructureTrust|Infrastructure Trust|Roadworks17 Repairs12 Storage-14 Surplus:Hauling14|A portion of national savings finances road maintenance and additional freight capacity.
SovereignWealthFund|StabilisationReserve|Stabilisation Reserve|Recovery16 Food10 Trade-15 LowReserves:Happiness6|A protected food reserve softens the impact of an empty treasury.
SovereignWealthFund|PortHoldings|Port Holdings|Shipbuilding17 Sailing11 FarmBuilding-14 CommercialStaff:Trade13|The fund invests in shipyards and lets merchants manage port concessions.
PensionCommonwealth|ServiceReviewers|Service Reviewers|Research13 Recovery12 Industry-13|Reviewers check long service records before workers draw a pension.|review|1|Reviewing pension eligibility
PensionCommonwealth|FirstAnnuities|First Annuities|Growth14 Happiness5 TaxDiscontent15 Milestone:Influence14|The first benefits paid establish confidence in the commonwealth's long promises.|pensions|After a pension is paid
PensionCommonwealth|RetiredCraftsmen|Retired Craftsmen|Repairs17 Industry9 Growth-13 Tools:Research13|Retired makers maintain workshop tools and demonstrate their methods.
PensionCommonwealth|HouseholdSurvivors|Household Survivors|Growth15 Recovery13 Storage-15 Displaced:Housebuilding15|A pension follows a surviving household to its new home after displacement.
PensionCommonwealth|VeteranContributions|Veteran Contributions|Training15 Upkeep-11 Trade-13 Veterans:Happiness5|Former soldiers advise recruits and help pensioners claim service benefits.
PensionCommonwealth|PensionGardens|Pension Gardens|Harvest16 Food11 Materials-12|Pensioners share allotments that supplement their regular rations.
PensionCommonwealth|DeferredRetirement|Deferred Retirement|Industry16 Research10 Happiness-5 TeachingStaff:Training14|Senior specialists remain on duty to train replacements before leaving their posts.
PensionCommonwealth|CostOfLivingReview|Cost of Living Review|TaxDiscontent-13 Happiness5 Trade-16 ShortMeals:Hauling13|A review of living costs redirects carriers to pension households during shortages.
CommodityExchange|DeliveryBrokers|Delivery Brokers|Trade15 Hauling11 Storage-14|Brokers match contracts with carriers able to meet a physical delivery date.|broker|1|Negotiating commodity terms
CommodityExchange|WarehouseWarrants|Warehouse Warrants|Storage18 Influence9 Research-12 Milestone:Trade16|The first completed delivery gives merchants confidence in warehouse receipts.|delivered|After a commodity contract is fulfilled
CommodityExchange|GradeInspectors|Grade Inspectors|Research15 Materials10 Trade-13 IndustrialStaff:Industry14|Inspectors grade shipments so workshops can use consistent raw materials.
CommodityExchange|GrainFutures|Grain Futures|Harvest16 Storage13 Growth-15 ShortMeals:Food15|Advance commitments reserve part of the coming harvest for hungry districts.
CommodityExchange|TimberLots|Timber Lots|Timber17 Construction11 FarmBuilding-13|Builders contract for measured lots of timber before the cutting season.
CommodityExchange|OreContracts|Ore Contracts|IronMining18 Industry10 Hauling-14 Steel:Repairs12|Metalworkers reserve future ore shipments to keep steel repair shops supplied.
CommodityExchange|CoastalFreightTerms|Coastal Freight Terms|Sailing15 Trade13 Roadworks-14 Fuel:Hauling14|Coastal buyers arrange the onward journey before consignments reach the port.
CommodityExchange|SettlementMargins|Settlement Margins|TaxDiscontent-11 Storage17 Construction-14 LowTrust:Recovery13|Both parties lodge extra stock to cover losses if confidence fails.
""";
}
