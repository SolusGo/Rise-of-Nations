namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterOutlawSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.OutlawConfederacy].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.BlackMarketRepublic].PairBonus.Add(NationEffect.Trade, 0.11f);
        Governments[Government.PirateSyndicate].PairBonus.Add(NationEffect.Sailing, 0.12f);
        Governments[Government.UndergroundArena].PairBonus.Add(NationEffect.Recovery, 0.11f);
        ReadSignatureGroup(additions,OutlawSignatures);
    }

    private const string OutlawSignatures = """
BanditKingdom|CampCharters|Camp Charters|Influence16 Storage11 Trade-15|Camp representatives agree on the share of supplies needed to maintain loyalty.|camp|1|Preparing a camp charter
BanditKingdom|LocalAccords|Local Accords|Recovery16 Trade12 Industry-15 Milestone:Happiness5|A negotiated accord gives neighbouring households a dependable place to meet.|pacts|After a local accord
BanditKingdom|SharedWinterStores|Shared Winter Stores|Storage18 Food11 March-14 ShortMeals:Foraging16|A settled food reserve lets camp members spend lean periods gathering nearby.
BanditKingdom|DisputeMediators|Dispute Mediators|TaxDiscontent-14 Happiness5 Influence-15 LowTrust:Recovery16|Delegates hear disagreements over contributions before they break up the camp.
BountyHunters|LawfulWrits|Lawful Writs|Scouting16 Research12 Influence-15|Clerks verify a lawful commission before allocating a fictional search.|writ|1|Opening a lawful search
BountyHunters|VoluntaryReturns|Voluntary Returns|Recovery17 Happiness4 Trade-14 Milestone:Influence16|A peaceful return gives residents confidence in the council's agreements.|returns|After a voluntary return
BountyHunters|WitnessTravelFund|Witness Travel Fund|March16 Hauling12 TaxDiscontent14 Displaced:Recovery15|Residents without a home receive support for travel to a hearing.
BountyHunters|RecordAppeals|Record Appeals|Research17 Storage10 Growth-14 LowTrust:Happiness5|A second reader reviews conflicting accounts before a commission closes.
FreebootersLeague|CrewArticles|Crew Articles|Training16 Sailing12 Trade-14|Independent crews decide their rights to expedition proceeds before departure.|articles|1|Drafting crew articles
FreebootersLeague|ShareRecords|Share Records|Storage16 Happiness5 Industry-15 Milestone:Trade16|A completed division gives partner crews a reliable account of previous returns.|shares|After proceeds are divided
FreebootersLeague|HarbourDelegates|Harbour Delegates|Influence16 Sailing10 Growth-14 Veterans:Recovery16|Former captains speak for crews returning to port after long voyages.
FreebootersLeague|VoyageProvisions|Voyage Provisions|Food16 Hauling12 Trade-15 FullMeals:Shipbuilding15|Crews collect provisions together before assigning workers to the shipyard.
SalvageSyndicate|RecoveryLicences|Recovery Licences|Scouting16 Materials12 Trade-15|The registry checks which damaged sites have lawful recovery rights available.|licence|1|Registering salvage rights
SalvageSyndicate|ClearedClaims|Cleared Claims|Repairs17 Influence10 Growth-14 Milestone:Materials16|An approved recovery gives builders access to reusable materials.|claims|After a lawful recovery
SalvageSyndicate|HouseholdRestitution|Household Restitution|Recovery16 Housebuilding12 Storage-15 Displaced:Happiness5|Recovered fittings go first to families rebuilding lost homes.
SalvageSyndicate|SalvageExaminers|Salvage Examiners|Research16 Training11 Industry-15 Tools:Repairs16|Experienced examiners teach workers to distinguish useful fittings from debris.
SmugglerRing|CouncilBrokers|Council Brokers|Trade17 Influence12 Growth-15|Brokers represent competing traders before the council sets market terms.|broker|1|Opening a council broker office
SmugglerRing|CommercialSettlements|Commercial Settlements|Storage16 TaxDiscontent-12 Industry-14 Milestone:Trade16|A settled round of trade helps establish regular exchange with neighbouring markets.|settlements|After a completed trade round
SmugglerRing|MarketReconciliation|Market Reconciliation|Happiness5 Research12 Influence-15 LowTrust:Recovery15|Public hearings address the cost of unresolved trade disputes.
SmugglerRing|SupplierWithdrawals|Supplier Withdrawals|Materials16 Storage12 Trade-16 LowReserves:Industry15|Local reserves keep workshops supplied during interruptions to outside trade.
ThievesGuild|MembershipOaths|Membership Oaths|Influence16 Training12 Trade-15|Guild applicants pledge a period of service before accepting assignments.|oath|1|Registering a guild member
ThievesGuild|GuildAccounts|Guild Accounts|Storage16 Research11 Growth-15 Milestone:Influence16|Records of resolved assignments give members a common measure of standing.|tasks|After an assignment is resolved
ThievesGuild|ApprenticeRotas|Apprentice Rotas|Training15 Recovery12 Industry-15 TeachingStaff:Research16|Experienced members share responsibility for newcomers between assignments.
ThievesGuild|ReturnToTrade|Return to Trade|Trade16 Growth11 Influence-15 LowTrust:Happiness5|Former members establish public workshops and regain the confidence of families.
OutlawConfederacy|TruceSummits|Truce Summits|Influence17 Recovery11 Trade-15|Rival delegations meet in a shared hall to discuss the conditions for peace.|summit|1|Opening truce talks
OutlawConfederacy|SignedGuarantees|Signed Guarantees|Happiness5 Growth12 Industry-15 Milestone:Trade16|A signed truce reopens markets between previously divided communities.|truces|After a truce is signed
OutlawConfederacy|HostDelegations|Host Delegations|CivicBuilding16 Food12 Materials-15 Displaced:Recovery15|Meeting halls offer food and rest to visiting families during negotiations.
OutlawConfederacy|PactTranslators|Pact Translators|Research16 Training12 Influence-16 TeachingStaff:Trade15|Readers make local agreements intelligible to visitors from other districts.
OutlawConfederacy|NeutralHearings|Neutral Hearings|TaxDiscontent-14 Happiness5 Research-15 LowTrust:Influence16|A neutral chair hears complaints over how the pact is being observed.
OutlawConfederacy|CouncilCouriers|Council Couriers|March17 Hauling10 Industry-15 Veterans:Recovery15|Experienced messengers travel between regional councils when talks resume.
OutlawConfederacy|PeaceMarketDays|Peace Market Days|Trade16 Influence12 Food-15 CommercialStaff:Growth15|Delegates invite households to trade openly during a period of calm.
OutlawConfederacy|SettlementFunds|Settlement Funds|Storage17 Housebuilding10 Trade-14 LowReserves:Materials16|District contributions reserve construction supplies for the first period after a truce.
BlackMarketRepublic|TemporaryMarketCharters|Temporary Market Charters|Trade16 Storage12 Influence-16|Informal sellers register a temporary place at the district market.|permit|1|Chartering an unofficial market
BlackMarketRepublic|StableSessions|Stable Sessions|Growth15 Research12 Storage-14 Milestone:Happiness5|A stable trading session gives households a dependable price reference.|sessions|After a stable trading session
BlackMarketRepublic|PublicRateBoards|Public Rate Boards|TaxDiscontent-14 Trade11 Research-15 LowTrust:Influence16|Published rates let residents question unusual demands before paying.
BlackMarketRepublic|BuyerAdvocates|Buyer Advocates|Happiness5 Recovery12 Trade-15 ShortMeals:Food16|Representatives of hungry households argue for regular access to staple goods.
BlackMarketRepublic|LicensedStalls|Licensed Stalls|CivicBuilding16 Trade12 Growth-15 CommercialStaff:Materials14|Vendors gain standing by accepting the same conditions as neighbouring markets.
BlackMarketRepublic|InventoryDeclarations|Inventory Declarations|Storage16 Research12 Industry-15 Tools:Repairs15|Market clerks compare recorded supplies with the goods available for repair.
BlackMarketRepublic|TransitionAllowances|Transition Allowances|Growth16 Recovery12 TaxDiscontent14 LowReserves:Happiness5|A temporary allowance helps families move into recognised employment.
BlackMarketRepublic|SupplyGuarantees|Supply Guarantees|Food16 Hauling12 Influence-15 FullMeals:Trade15|Households reserve ordinary meal deliveries before allowing additional sales.
PirateSyndicate|MaritimeRegisters|Maritime Registers|Sailing17 Influence10 Trade-14|Independent crews record which shared facilities they are entitled to use.|flags|1|Organising a maritime syndicate
PirateSyndicate|CrewVoyages|Crew Voyages|Hauling17 Trade11 Storage-15 Milestone:Influence16|A completed voyage establishes the crew's standing with partner ports.|convoys|After a crew voyage
PirateSyndicate|BerthAllocation|Berth Allocation|Storage15 Sailing12 Trade-15 CommercialStaff:Hauling16|A common register limits how many ships compete for each landing.
PirateSyndicate|SailmakersCircle|Sailmakers Circle|Shipbuilding17 Materials10 Industry-14 Textiles:Repairs16|Sailmakers share cloth reserves and repair equipment between voyages.
PirateSyndicate|SeafarerWelfare|Seafarer Welfare|Recovery17 Happiness5 Storage-15 Veterans:Training14|Visiting crews learn from retired mariners before returning to duty.
PirateSyndicate|IslandSupplies|Island Supplies|Food16 Foraging12 Growth-14 ShortMeals:Sailing15|Coastal communities send provisions to crews whose ordinary deliveries failed.
PirateSyndicate|HullMaintenance|Hull Maintenance|Repairs18 Timber10 Trade-16 Tools:Shipbuilding16|Crews contribute workshop hours to keep returning vessels serviceable.
PirateSyndicate|PortCouncils|Port Councils|CivicBuilding17 Influence12 Industry-15 LowTrust:TaxDiscontent-14|Shared facilities are subject to a hearing attended by local residents and crews.
UndergroundArena|ArenaCodes|Arena Codes|Training16 Recovery12 Materials-14|Organisers publish exhibition rules and appoint officials before admitting competitors.|rules|1|Drafting an arena code
UndergroundArena|ExhibitionResults|Exhibition Results|Influence16 Happiness5 Industry-16 Milestone:Trade16|The outcome of a sanctioned exhibition gives spectators a new rivalry to follow.|bouts|After an exhibition bout
UndergroundArena|MedicalBreaks|Medical Breaks|Recovery17 Training11 Trade-15 FullMeals:Growth14|Officials schedule rest periods between exhibitions.
UndergroundArena|ProtectiveFittings|Protective Fittings|Repairs18 Materials12 Industry-15 Textiles:Recovery16|Fitters inspect padded equipment between public shows.
UndergroundArena|ImpartialReferees|Impartial Referees|Research16 TaxDiscontent-12 Trade-15 LowTrust:Happiness5|Spectators can ask independent officials to review a disputed result.
UndergroundArena|ChampionshipRecords|Championship Records|Storage16 Influence11 Industry-16 TeachingStaff:Training15|Coaches prepare lessons from the results of earlier championships.
UndergroundArena|CommunityTickets|Community Tickets|Trade16 Growth12 Influence-15 Displaced:Happiness5|Hosts reserve places for recently arrived households.
UndergroundArena|VenueRepairs|Venue Repairs|Repairs18 CivicBuilding10 Trade-14 Tools:Construction15|Maintenance crews inspect audience areas and prepare the next exhibition floor.
""";
}
