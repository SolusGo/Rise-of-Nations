namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterFeudalSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.FeudalKingdom].PairBonus.Add(NationEffect.Influence, 0.09f);
        Governments[Government.MarcherLordship].PairBonus.Add(NationEffect.Scouting, 0.1f);
        Governments[Government.KnightlyFiefdom].PairBonus.Add(NationEffect.Training, 0.1f);
        Governments[Government.ManorConfederation].PairBonus.Add(NationEffect.Harvest, 0.09f);
        Governments[Government.MerchantFiefdom].PairBonus.Add(NationEffect.Trade, 0.1f);
        Governments[Government.EcclesiasticalPrincipality].PairBonus.Add(NationEffect.CivicBuilding, 0.08f);
        Governments[Government.CastleLeague].PairBonus.Add(NationEffect.Fortification, 0.1f);
        Governments[Government.BaronialRepublic].PairBonus.Add(NationEffect.Influence, 0.08f);
        Governments[Government.TributeEmpire].PairBonus.Add(NationEffect.Trade, 0.09f);
        Governments[Government.LandedAristocracy].PairBonus.Add(NationEffect.Harvest, 0.1f);
        Governments[Government.FrontierPrincipality].PairBonus.Add(NationEffect.Housebuilding, 0.1f);
        Governments[Government.ImperialMarches].PairBonus.Add(NationEffect.March, 0.09f);
        Governments[Government.VassalConfederation].PairBonus.Add(NationEffect.Influence, 0.09f);
        ReadSignatureGroup(additions,FeudalSignatures);
    }

    private const string FeudalSignatures = """
FeudalEmpire|ScutageRolls|Scutage Rolls|Upkeep-13 Trade9 Infantry-10 Surplus:Training12|Vassals pay in place of serving and a full treasury can train replacements.|scutage|2|Buying out an outstanding levy
FeudalEmpire|HomageCircuit|Homage Circuit|Influence13 Scouting10 Recovery-12|The court rides between keeps to confirm local obligations in person.
FeudalEmpire|WardensMesses|Wardens' Messes|Food13 March10 Storage-12|Vassals open granaries to feed passing contingents from allied estates.
FeudalEmpire|FiefBoundaryCourts|Fief Boundary Courts|TaxDiscontent-12 Harvest9 Fortification-10|Land disputes are settled before lords may extend their walls across cultivated land.
MountainHold|HouseholdBins|Household Bins|Storage15 Food11 IronMining-12 ShortMeals:Hauling13|Mining households carry grain to ration bins whenever provisions in the hold run short.|granary|1|Funding household rations
MountainHold|OreDuty|Ore Duty|IronMining16 Materials9 Housebuilding-11|Every hearth supplies a worker for the ore galleries before extending its quarters.
MountainHold|GateFamilies|Gate Families|Fortification14 TowerDamage11 Trade-13|Families living above the gates practise defence during scheduled market hours.
MountainHold|FurnaceRotation|Furnace Rotation|Industry15 Recovery9 Timber-11|Families relieve one another to keep the hold's furnaces alight around the clock.
FeudalKingdom|ServiceIndentures|Service Indentures|Training12 Influence12 March-10|Written terms settle which households will provide retainers before a campaign begins.|indenture|1|Negotiating a hereditary contract
FeudalKingdom|HeritableFees|Heritable Fees|Growth12 Trade9 TaxDiscontent12|A family business can pass to the next generation on payment of a succession fee.
FeudalKingdom|RoyalArbitrators|Royal Arbitrators|TaxDiscontent-13 Recovery9 Influence-12 LowTrust:Happiness4|Independent hearings settle old wounds when vassals no longer trust the crown.
FeudalKingdom|LimitedHostDuty|Limited Host Duty|Harvest13 Growth10 Siege-12|Lords release levies for the harvest before a long siege can begin.
FeudalKingdom|LordsEquestrians|Lord's Equestrians|March15 Scouting8 Upkeep12|Hereditary riders maintain their mounts at the crown's expense.
FeudalKingdom|TenureByRepair|Tenure by Repair|Repairs16 Roadworks10 Trade-12|Tenants maintain the sovereign's roads in place of paying rent from market earnings.
FeudalKingdom|EstateArmourers|Estate Armourers|IronMining14 Infantry10 Industry-12|Manors deliver fitted armour from local ore ahead of commercial metalwork.
FeudalKingdom|KnightServiceRegisters|Knight Service Registers|Upkeep-11 Training13 CivicBuilding-10|Clerks screen claims for military retainers before handling civic permits.
MarcherLordship|MarchSurveyParties|March Survey Parties|Scouting16 Roadworks9 March-12|Frontier parties stop at each crossing to mark a route for settlers.|survey|1|Surveying the frontier
MarcherLordship|PalatineRights|Palatine Rights|Construction14 Growth9 Influence-13 Early:Housebuilding11|Local commanders issue founding permits without the capital's approval.
MarcherLordship|BorderGarrisonPlots|Border Garrison Plots|Fortification13 Harvest11 Training-12|Guards cultivate land around their watch posts on days normally devoted to drill.
MarcherLordship|MarcherFair|Marcher Fair|Trade15 Growth8 Upkeep10|Traders and settlers meet under the protection of paid border guards.
MarcherLordship|PalisadeAllotments|Palisade Allotments|Fortification16 Timber8 FarmBuilding-12|New families cut wood for the perimeter before erecting barns.
MarcherLordship|ForwardGrainWagons|Forward Grain Wagons|Hauling14 Food11 Trade-13 ShortMeals:Storage12|Frontier orders stock field depots ahead of merchant demand when meals run low.
MarcherLordship|OutriderCourts|Outrider Courts|Scouting12 TaxDiscontent-12 Recovery-11|Mounted judges hear claims along the boundary without stopping to rest.
MarcherLordship|OutpostArmouries|Outpost Armouries|Storage14 Archery12 Materials-12|Each post holds bows and arrows made from supplies intended for civilian use.
KnightlyFiefdom|SquireEndowments|Squire Endowments|Training15 Recovery9 Upkeep12|A land grant supports young retainers through practice and convalescence.|squire|1|Endowing a squire
KnightlyFiefdom|ArmourRents|Armour Rents|IronMining15 Infantry10 Trade-11|Tenants pay in iron fittings required by their landlord's service oath.
KnightlyFiefdom|StableAcreage|Stable Acreage|March13 Scouting11 Harvest-13|The fief turns arable fields over to the mounts of scouts and messengers.
KnightlyFiefdom|EquipmentMuster|Equipment Muster|Repairs15 Training11 Construction-12|Craftsmen inspect every household's service kit before returning to building work.
KnightlyFiefdom|ShieldTenantPrivileges|Shield Tenant Privileges|Infantry13 Happiness3 TaxDiscontent10|Retainers earn household privileges paid for by tenants without equipment.
KnightlyFiefdom|FallowCampaignSeason|Fallow Campaign Season|March14 Food10 Growth-12|Campaigns wait for stockpiling and then keep service families apart for longer.
KnightlyFiefdom|ForgeApprentices|Forge Apprentices|Industry14 IronMining8 Training-9 LowReserves:Repairs13|Young smiths mend old harness during a shortage of money before joining the levy.
KnightlyFiefdom|BannerTenure|Banner Tenure|Influence13 Fortification10 Upkeep12|An estate must maintain a garrison wherever its banner flies.
ManorConfederation|HiringFairCourts|Hiring Fair Courts|TaxDiscontent-11 Harvest11 Trade-11|Tenants negotiate seasonal labour terms before the fair opens for sales.|fair|1|Arranging labour terms
ManorConfederation|CommonOvenDays|Common Oven Days|Food15 Timber7 Industry-11|Households reserve fuel and workers for communal breadmaking on agreed days.
ManorConfederation|MillersShare|Miller's Share|Industry13 Food12 Happiness-4|The miller expands processing in exchange for an unpopular share of the grain.
ManorConfederation|TenantImprovementRights|Tenant Improvement Rights|FarmBuilding15 Growth9 Influence-12 HighTrust:Harvest10|Secure tenants cultivate new plots when they trust estate promises.
ManorConfederation|AgreedCartDays|Agreed Cart Days|Hauling15 Materials10 March-12|Tenants supply carts on fixed days when the lord may not requisition them for war.
ManorConfederation|HearthRepairDues|Hearth Repair Dues|Repairs14 Housebuilding12 TaxDiscontent12|Every household contributes to maintaining occupied cottages across the estate.
ManorConfederation|PastureCommons|Pasture Commons|Food14 Foraging9 Quarrying-12|The confederation protects shared grazing and gathering land from extraction.
ManorConfederation|IndependentBailiffs|Independent Bailiffs|Storage15 TaxDiscontent-10 Trade-13|Rotating auditors check the manor's grain measures before approving sales.
MerchantFiefdom|ConcessionBonds|Concession Bonds|Trade14 Construction10 TaxDiscontent12|Leaseholders finance public improvements and recover the cost through duties.|concession|1|Granting a merchant lease
MerchantFiefdom|TollBridgeCharter|Toll Bridge Charter|Roadworks16 Hauling10 Happiness-5|A chartered company maintains its bridge and charges everyone who crosses.
MerchantFiefdom|MarketWellClause|Market Well Clause|Recovery15 Food10 Trade-13|A share of stall revenues keeps drinking water available near food markets.
MerchantFiefdom|PierMaintenanceLease|Pier Maintenance Lease|Shipbuilding14 Repairs12 Timber-13|Trading houses maintain public piers with timber from their own yards.
MerchantFiefdom|WarehouseFranchise|Warehouse Franchise|Storage18 Hauling8 Influence-12|A regional merchant controls warehouse access beyond the lord's immediate reach.
MerchantFiefdom|OpenBiddingSeason|Open Bidding Season|TaxDiscontent-13 Materials10 Construction-12 LowTrust:Influence11|Public bids delay works but help restore confidence in disputed concessions.
MerchantFiefdom|RoadsideTenantStalls|Roadside Tenant Stalls|Growth10 Trade14 FarmBuilding-11|Families settle on commercial frontages in place of agricultural buildings.
MerchantFiefdom|LeaseRenewalSurvey|Lease Renewal Survey|Research12 Scouting11 Trade-11|Route surveyors check leaseholders' promised improvements before trading rights are renewed.
EcclesiasticalPrincipality|MixedSynod|Mixed Synod|Influence13 TaxDiscontent-10 Research-10|Scholars mediate contributions between secular towns and religious estates before returning to study.|synod|1|Mediating the councils
EcclesiasticalPrincipality|ParishCommons|Parish Commons|Food13 FarmBuilding11 Influence-12|Local congregations manage kitchen gardens and barns independently of the prince.
EcclesiasticalPrincipality|CathedralPrecinct|Cathedral Precinct|CivicBuilding15 Quarrying9 Housebuilding-12|Stone goes to public halls around the cathedral before private homes.
EcclesiasticalPrincipality|SecularMarketRights|Secular Market Rights|Trade16 Growth7 Storage-10 LowTax:Industry11|The town council releases stores for sale and attracts craftsmen under light taxation.
EcclesiasticalPrincipality|EstateInfirmaries|Estate Infirmaries|Recovery16 Food10 March-12|Religious estates feed travellers and ask service companies to rest before moving on.
EcclesiasticalPrincipality|DisputedRentTribunal|Disputed Rent Tribunal|TaxDiscontent-14 Research8 Hauling-10|Documenting the claims of both councils keeps disputed deliveries at the estate.
EcclesiasticalPrincipality|ChapterGuestHouse|Chapter Guest House|Growth10 Recovery13 Trade-12|The chapter houses newcomers without charging commercial lodging rates.
EcclesiasticalPrincipality|JointSeal|Joint Seal|Construction13 Repairs12 Influence-11 HighTrust:CivicBuilding10|Trusted councils share approval of maintenance orders that once belonged to the prince.
CastleLeague|CastleBeacons|Castle Beacons|TowerDamage15 Scouting11 Timber-12|Each castellan maintains fuel for signals visible from neighbouring towers.|beacon|1|Linking a castle to the signal network
CastleLeague|IndependentArmouries|Independent Armouries|Archery14 IronMining9 Upkeep11|Local commanders hire smiths to equip archers from nearby mines.
CastleLeague|SharedMasonTrains|Shared Mason Trains|Fortification15 Repairs11 Roadworks-12|Masons move between keeps before accepting contracts to pave common roads.
CastleLeague|VisitingOfficerBillets|Visiting Officer Billets|Upkeep-10 Training11 Recovery-10|Commanders billet visiting officers under reciprocal supervision while they study garrison practice.
CastleLeague|OuterBaileyFair|Outer Bailey Fair|Trade14 Food10 Fortification-10|A market in the outer ward keeps the garrison fed and complicates wall extensions.
CastleLeague|CastleReliefRoute|Castle Relief Route|Hauling14 March11 Trade-11 ShortMeals:Food13|Relief trains reach isolated keeps before merchants when provisions run low.
CastleLeague|CastellansMoot|Castellans' Moot|Influence14 Training9 March-12|Commanders meet to plan joint exercises before taking the field.
CastleLeague|CommonCisterns|Common Cisterns|Storage15 Recovery10 Quarrying-11|Stone workers maintain reserve water chambers beneath the walls.
BaronialRepublic|MootHosts|Moot Hosts|Influence13 Growth9 Food-12|A host baron feeds petitioners who travel with their households to the moot.|moot|1|Convening the barons
BaronialRepublic|CharteredTownSeats|Chartered Town Seats|Trade14 CivicBuilding9 Influence-11|Independent towns fund assembly halls in return for a voice beside the barons.
BaronialRepublic|ConsentToLevies|Consent to Levies|TaxDiscontent-14 Training8 March-10 HighTrust:Infantry10|Units assemble slowly under negotiated quotas but trusted levies fight with conviction.
BaronialRepublic|SealOfTheEstates|Seal of the Estates|Happiness4 TaxDiscontent-11 Construction-10|No new building levy proceeds until the estates publish a joint decision.
BaronialRepublic|BaronialGameRights|Baronial Game Rights|Foraging14 Archery11 Growth-12|Protected hunting ranges train bowmen and restrict the reach of new communities.
BaronialRepublic|CommonsArbitration|Commons Arbitration|FarmBuilding14 Harvest10 Research-11|Clerks settle overlapping rights to field and barn before completing other studies.
BaronialRepublic|WardContributions|Ward Contributions|Fortification14 Storage10 Trade-12|Each barony maintains a stocked section of the common defences before exporting goods.
BaronialRepublic|CharterCopies|Charter Copies|Research13 Influence10 Timber-12|Every baron receives a written copy of each settlement at the expense of paper makers.
TributeEmpire|TributeEmbassy|Tribute Embassy|Influence14 Trade10 Upkeep12|Paid envoys negotiate the value of goods offered by independent tributaries.|embassy|1|Sending a tribute embassy
TributeEmpire|FixedGrainShare|Fixed Grain Share|Food15 Storage9 TaxDiscontent13 ShortMeals:Hauling13|Households owe a fixed contribution even when supply carts must travel further to feed the capital.
TributeEmpire|TributaryAutonomy|Tributary Autonomy|Growth12 Industry10 Influence-13|Local workshops take on new households under rules of their own choosing.
TributeEmpire|PortTributeFleet|Port Tribute Fleet|Sailing14 Hauling10 Shipbuilding-12|Ships remain on tribute runs while yards wait for crews to fit new vessels.
TributeEmpire|GiftOfStone|Gift of Stone|Quarrying16 CivicBuilding8 Roadworks-11|Quarried blocks travel to imperial halls before regional road projects.
TributeEmpire|RemissionEnvoys|Remission Envoys|TaxDiscontent-13 Growth10 Trade-12 LowTrust:Influence12|Forgiving disputed obligations helps strained communities renew allegiance.
TributeEmpire|HostCourtResidences|Host Court Residences|Housebuilding14 Research10 Food-11|Visiting officials exchange local knowledge and dine at the host court.
TributeEmpire|TributeEscorts|Tribute Escorts|Scouting13 Infantry11 Recovery-12|Tributary guards accompany consignments through repeated long journeys.
LandedAristocracy|EstateMortgageOffice|Estate Mortgage Office|Trade12 FarmBuilding13 TaxDiscontent11|Borrowed capital funds new barns and adds charges to tenant accounts.|mortgage|2|Financing a landed estate
LandedAristocracy|ConsolidatedFields|Consolidated Fields|Harvest17 Hauling8 Growth-12|Adjoining estates combine fields and remove plots reserved for future households.
LandedAristocracy|InheritanceTrusts|Inheritance Trusts|Storage15 Growth9 Influence-10|Independent trustees preserve seed and tools for younger households.
LandedAristocracy|LandRedemptionFund|Land Redemption Fund|TaxDiscontent-12 Happiness4 Trade-12 Surplus:Harvest11|Surplus rents let tenants buy back productive strips instead of sending profits to market.
LandedAristocracy|TenantCottages|Tenant Cottages|Housebuilding15 Recovery8 FarmBuilding-11|Estate masons repair living quarters before adding stalls and sheds.
LandedAristocracy|RentInProduce|Rent in Produce|Food14 Storage11 Hauling-13|Collectors carry bulky crops to the landlord's stores instead of collecting coin.
LandedAristocracy|BoundaryHedges|Boundary Hedges|Timber13 Foraging11 Construction-12|Hedges preserve fuel and berries along property lines that builders cannot cross.
LandedAristocracy|EstateTutors|Estate Tutors|Research14 Training9 Harvest-12|Heirs study administration and service before learning to supervise the harvest.
FrontierPrincipality|SettlerPatents|Settler Patents|Growth13 Housebuilding10 Influence-12|A patent lets a founding household approve neighbours without referring to the court.|patent|1|Issuing letters patent
FrontierPrincipality|TitlesByCultivation|Titles by Cultivation|FarmBuilding16 Harvest9 Timber-12 Early:Food11|New farmers secure rank by clearing fields that feed the first settlement.
FrontierPrincipality|PathfinderEstates|Pathfinder Estates|Scouting16 Roadworks9 Housebuilding-11|Surveyors earn land for recording new approaches before building their own homes.
FrontierPrincipality|FrontierCourtDays|Frontier Court Days|Influence13 TaxDiscontent-11 March-11|The prince hears frontier petitions while officers wait for fresh orders.
FrontierPrincipality|InheritedOutposts|Inherited Outposts|Fortification14 Growth9 Training-11|Family posts attract permanent settlers and reduce time available for organised drill.
FrontierPrincipality|FirstMarketExemption|First Market Exemption|Trade15 Hauling9 Storage-10 LowTax:Happiness4|Settlers move goods straight to market and celebrate where contributions remain light.
FrontierPrincipality|SurveyorsCabins|Surveyors' Cabins|Housebuilding14 Scouting11 Materials-13|Survey teams leave furnished shelters for families following their route.
FrontierPrincipality|DevelopmentPledges|Development Pledges|Construction14 Repairs10 Trade-13|Local titleholders must maintain pioneer works before running commercial enterprises.
ImperialMarches|ProvincialConvoys|Provincial Convoys|Hauling14 March12 Upkeep12|Provincial escorts rendezvous along the frontier to keep common supplies moving.|convoy|2|Coordinating military provinces
ImperialMarches|SharedFrontierMaps|Shared Frontier Maps|Scouting16 Research8 Influence-11|Military districts retain their own surveys and exchange copies with neighbours.
ImperialMarches|BorderIronworks|Border Ironworks|IronMining15 Siege10 FarmBuilding-11|March commanders supply engineers with metal before furnishing agricultural tools.
ImperialMarches|ReliefInDepth|Relief in Depth|Recovery14 Infantry11 Training-13 ShortMeals:Food12|Fresh units bring provisions and relieve exhausted troops before finishing drill.
ImperialMarches|MutualAlarmPosts|Mutual Alarm Posts|TowerDamage16 Fortification8 Timber-11|Commanders keep timber frames and signal towers ready for a common warning.
ImperialMarches|IndependentWarChests|Independent War Chests|Storage16 Upkeep-9 Influence-13|Each province buys provisions near its own troops without consulting the treasury.
ImperialMarches|FrontierCommandSchool|Frontier Command School|Training15 Scouting9 March-11|Officers learn the neighbouring march's routes before leading joint columns.
ImperialMarches|EngineersOnLoan|Engineers on Loan|Repairs16 Siege9 Industry-12|Provincial workshops release specialists to assist allies with damaged siege equipment.
VassalConfederation|EmergencyDiet|Emergency Diet|Influence14 Training8 March-13|Vassals gather to elect a commander and agree on troop requirements before mobilising.|diet|1|Calling an emergency diet
VassalConfederation|RotatingCampSeats|Rotating Camp Seats|Scouting12 Upkeep-11 Recovery-12|Commanders take turns hosting the high lord's travelling staff.
VassalConfederation|CommonDefenceOath|Common Defence Oath|Infantry13 Fortification11 Growth-12 HighTrust:Training10|Trusted vassals train together and commit households to prolonged defensive duty.
VassalConfederation|LimitedHighOffice|Limited High Office|Happiness4 TaxDiscontent-12 Influence-10|An expiring mandate reassures vassals that emergency contributions will remain temporary.
VassalConfederation|SeparateProvisionTrains|Separate Provision Trains|Hauling14 Storage12 March-13|Each estate brings its own stores and the army advances with the slowest wagon.
VassalConfederation|SiegeContributions|Siege Contributions|Siege15 Materials10 Trade-12|Vassals provide timber and fittings for the common siege train before selling them.
VassalConfederation|CrisisHostels|Crisis Hostels|Recovery14 Housebuilding10 Food-12 ShortMeals:Foraging14|Host estates shelter visiting units and gather local food when stores cannot cover meals.
VassalConfederation|RestoredLocalCharters|Restored Local Charters|Trade13 Growth10 Training-12 LowTrust:Happiness4|Restored trade rights reassure suspicious households when the common army releases its levies.
""";
}
