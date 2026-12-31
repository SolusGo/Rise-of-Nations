namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterDefenceSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.WarriorFederation].PairBonus.Add(NationEffect.Training, 0.1f);
        Governments[Government.CavalryDominion].PairBonus.Add(NationEffect.March, 0.09f);
        Governments[Government.ArtilleryDirectorate].PairBonus.Add(NationEffect.Siege, 0.1f);
        Governments[Government.DefensiveCoalition].PairBonus.Add(NationEffect.Fortification, 0.09f);
        Governments[Government.MilitaryIndustrialState].PairBonus.Add(NationEffect.Industry, 0.1f);
        Governments[Government.ProfessionalArmyRepublic].PairBonus.Add(NationEffect.Training, 0.1f);
        Governments[Government.GuerrillaCouncil].PairBonus.Add(NationEffect.Scouting, 0.1f);
        Governments[Government.NavalMilitaryState].PairBonus.Add(NationEffect.Sailing, 0.1f);
        Governments[Government.StrategicCommand].PairBonus.Add(NationEffect.Scouting, 0.09f);
        Governments[Government.HonourGuardConfederacy].PairBonus.Add(NationEffect.Influence, 0.09f);
        Governments[Government.PeacekeepingDirectorate].PairBonus.Add(NationEffect.Recovery, 0.1f);
        Governments[Government.LastStandRepublic].PairBonus.Add(NationEffect.Fortification, 0.1f);
        ReadSignatureGroup(additions,DefenceSignatures);
    }

    private const string DefenceSignatures = """
WarriorFederation|CompanyTrials|Company Trials|Training15 Infantry11 Recovery-13|Companies practise for contests that decide who will speak for the federation.|exercise|1|Holding company trials
WarriorFederation|MixedTeamRelays|Mixed Team Relays|March14 Scouting12 Industry-13|Scouts race beside infantry and recruit local workers to staff the course.
WarriorFederation|VeteransJudges|Veterans' Judges|Influence14 Training9 Upkeep11 Veterans:Infantry9|Experienced civilian judges reward companies that demonstrate sound formation work.
WarriorFederation|SharedFieldKitchens|Shared Field Kitchens|Food13 Recovery12 Hauling-13 Mobilised:Storage12|Company cooks set aside extra food when mobilisation fills the training grounds.
WarriorFederation|ArchersTrophy|Archers' Trophy|Archery15 Influence10 Materials-13|The winning company displays its banner after a long and costly shooting contest.
WarriorFederation|EngineerContest|Engineer Contest|Fortification15 Repairs11 Training-13|Engineers compete to restore damaged walls instead of teaching new recruits.
WarriorFederation|SportsmanshipCompact|Sportsmanship Compact|Happiness4 Recovery12 Damage-6|Exercise rules reward mutual care and limit the use of force during practice.
WarriorFederation|HostingRights|Hosting Rights|Trade15 CivicBuilding8 Food-12|The host company prepares galleries for visitors and feeds rival teams.
CavalryDominion|RemountStuds|Remount Studs|March14 FarmBuilding11 Food-13|Breeders expand pasture buildings and reserve feed for replacement mounts.|breed|1|Funding the breeding programme
CavalryDominion|BloodlineRegistry|Bloodline Registry|Research14 Scouting10 Trade-12|Stud keepers compare the endurance of horses before permitting their sale.
CavalryDominion|PastureReserve|Pasture Reserve|Food14 Growth9 Construction-12 ShortMeals:Harvest12|Families keep land free for pasture and can raise additional fodder during shortages.
CavalryDominion|SaddleWorkshops|Saddle Workshops|Industry14 Materials10 Training-12|Leatherworkers teach riders to tend their tack before formal service begins.
CavalryDominion|RiderFamilies|Rider Families|Training13 Scouting12 Upkeep13 Veterans:March10|Retired riders teach new recruits how to maintain a steady pace on long journeys.
CavalryDominion|WateringStops|Watering Stops|Recovery15 Roadworks12 Hauling-13|Road crews add watering stops and give mounted companies priority over loaded carts.
CavalryDominion|RemountAuctions|Remount Auctions|Trade15 Influence8 Growth-11 Surplus:Training10|Public auctions draw visiting riders and prosperous buyers fund training ahead of housing.
CavalryDominion|HorseTransportBarges|Horse Transport Barges|Shipbuilding15 Sailing9 Timber-12|Specialist yards take extra timber to fit safe berths for animals in transit.
ArtilleryDirectorate|BatterySchool|Battery School|Training15 Siege10 Upkeep13|Instructors receive a service allowance to train complete gun teams.|drill|1|Training an artillery crew
ArtilleryDirectorate|RangeTables|Range Tables|Research16 Siege8 March-12|Crews record the results of practice shots before moving to a new position.
ArtilleryDirectorate|LimberWorkshops|Limber Workshops|Repairs15 March10 IronMining-11|Mechanics fit travelling gear to artillery before servicing mining equipment.
ArtilleryDirectorate|SupplyCaissons|Supply Caissons|Hauling15 Storage10 Industry-12 Mobilised:Siege11|Factories give up carts to supply batteries when a large share of the country serves.
ArtilleryDirectorate|ObservationDetachments|Observation Detachments|Scouting15 TowerDamage10 Infantry-10|Observers leave infantry companies to direct fire from prepared positions.
ArtilleryDirectorate|GunnersRestSchedule|Gunners' Rest Schedule|Recovery17 Training9 March-13 Veterans:Damage6|Veteran instructors teach rested gun crews to coordinate their fire before marching.
ArtilleryDirectorate|GunFoundryStandards|Gun Foundry Standards|IronMining15 Industry11 Research-13 Late:Siege12|Standard fittings speed production and improve the performance of later siege trains.
ArtilleryDirectorate|EmplacementCrews|Emplacement Crews|Fortification15 Quarrying11 Construction-13|Masons reserve stone and labour for protected battery positions.
DefensiveCoalition|JointPlanningOffice|Joint Planning Office|Influence13 Fortification11 Upkeep12|Allied planners receive permanent staff to coordinate defensive works.|coordinate|1|Coordinating an allied plan
DefensiveCoalition|CommonReliefRoads|Common Relief Roads|Roadworks16 March9 Trade-12|Armies responding to a shared emergency take precedence over merchant traffic.
DefensiveCoalition|BorderRefugeCompact|Border Refuge Compact|Housebuilding15 Recovery10 Food-13 Displaced:Hauling14|Hosts share provisions and transport with households displaced by fighting.
DefensiveCoalition|MutualInspectionDays|Mutual Inspection Days|Scouting15 Repairs10 Training-12|Inspectors exchange border reports before the next intake of recruits.
DefensiveCoalition|InteroperableStores|Interoperable Stores|Storage16 Materials9 Industry-11|Partners standardise supplies and retire some of their local production lines.
DefensiveCoalition|CoastalSupportTreaty|Coastal Support Treaty|Sailing14 TowerDamage10 Upkeep12|Member fleets keep ships ready to relieve threatened coastal towers.
DefensiveCoalition|CommonDefenceFund|Common Defence Fund|TaxDiscontent-13 Fortification9 Influence-12 HighTrust:Training11|Members limit contributions by agreement and trusted partners train together.
DefensiveCoalition|ForwardRepairAgreements|Forward Repair Agreements|Repairs15 Hauling11 Housebuilding-13 CapitalLost:Recovery15|Allies prioritise emergency repair deliveries and assist households after the capital falls.
MilitaryIndustrialState|ProcurementContracts|Procurement Contracts|Industry15 IronMining9 TaxDiscontent13|Long orders give mines a dependable customer while binding taxpayers to future payments.|contract,steel|1|Awarding a production contract
MilitaryIndustrialState|StandardReceivers|Standard Receivers|Repairs16 Materials9 Research-13 Late:Industry12|Standard patterns ease repair and enable large production runs in advanced factories.
MilitaryIndustrialState|ArmourPlateLots|Armour Plate Lots|IronMining16 Infantry9 Trade-13|Armour orders take first claim on iron that would otherwise reach market.
MilitaryIndustrialState|MobilisationStockyards|Mobilisation Stockyards|Storage18 Training7 Housebuilding-13 Mobilised:Hauling14|Warehouse compounds release equipment quickly once national service reaches a quarter of adults.
MilitaryIndustrialState|ContractAuditors|Contract Auditors|Upkeep-13 TaxDiscontent-10 Industry-11|Invoice reviews control service charges but hold production until orders are cleared.
MilitaryIndustrialState|TestFiringGrounds|Test Firing Grounds|Siege14 Research12 Food-13|The state sets productive land aside to compare newly delivered equipment.
MilitaryIndustrialState|CivilianRefitClause|Civilian Refit Clause|Repairs14 Growth11 Damage-6|Suppliers must retain workers for civilian repairs even during weapons trials.
MilitaryIndustrialState|OvertimeCanteens|Overtime Canteens|Food15 Industry8 Storage-13 Arrears:Recovery12|Factory kitchens draw down emergency stores when workers miss a wage payment.
ProfessionalArmyRepublic|CareerAcademy|Career Academy|Training16 Research9 Upkeep13|Paid tutors prepare recruits for promotion through long-term courses.|academy|1|Opening a career academy
ProfessionalArmyRepublic|PensionAccounts|Pension Accounts|Recovery15 Growth9 Trade-12 Veterans:TaxDiscontent-11|The state reserves trading income for former soldiers and publishes their entitlements.
ProfessionalArmyRepublic|ServiceWageGuarantee|Service Wage Guarantee|Training13 Happiness4 Upkeep13 Arrears:Recovery13|Contractual care continues for troops whose pay falls into arrears.
ProfessionalArmyRepublic|CompanyHousingAllowances|Company Housing Allowances|Housebuilding15 Growth10 Upkeep13|Service families receive support for housing near permanent stations.
ProfessionalArmyRepublic|PracticalPromotions|Practical Promotions|Infantry12 Scouting11 Research-11|The promotion board values field service more highly than academic study.
ProfessionalArmyRepublic|DischargeCourses|Discharge Courses|Industry13 Recovery12 Training-13 Veterans:Repairs12|Retiring soldiers learn civilian maintenance at the expense of recruit instruction.
ProfessionalArmyRepublic|SpecialistRetention|Specialist Retention|Archery12 Siege12 Upkeep14|Veteran archers and engineers receive a premium to continue their contracts.
ProfessionalArmyRepublic|PaidHomeLeave|Paid Home Leave|Happiness4 Recovery13 March-12 Mobilised:Growth10|Families receive regular visits even when the army draws heavily on the adult population.
GuerrillaCouncil|CivilResistanceCharter|Civil Resistance Charter|Influence13 Recovery11 Trade-12 CapitalLost:Happiness4|Local councils preserve public services and reassure residents when headquarters are lost.|network|1|Chartering local resistance
GuerrillaCouncil|EmergencyHouseholdGrants|Emergency Household Grants|Growth12 Food10 Storage-13 Displaced:Housebuilding14|Communities open private stores and help families without homes rebuild.
GuerrillaCouncil|VillageAutonomyPacts|Village Autonomy Pacts|TaxDiscontent-13 Industry10 Influence-13|Village councils control their own workshop contributions while central authority weakens.
GuerrillaCouncil|VeteranRepresentatives|Veteran Representatives|Training12 Happiness4 Upkeep12 Veterans:Recovery12|Former service members receive allowances to train volunteers and support injured residents.
GuerrillaCouncil|CivilRecordsNetwork|Civil Records Network|Research14 CivicBuilding9 Materials-12|Neighbourhood offices preserve household records and require their own writing supplies.
GuerrillaCouncil|MarketReopeningFund|Market Reopening Fund|Trade14 Repairs12 Storage-13 LowReserves:Hauling11|Residents release stored goods and lend carts to restore trading after a crisis.
GuerrillaCouncil|ReturnCommittees|Return Committees|Housebuilding15 Growth11 Training-13|Residents suspend service courses to prepare lodgings for returning families.
GuerrillaCouncil|ReconciliationHearings|Reconciliation Hearings|Happiness4 TaxDiscontent-12 March-12 LowTrust:Influence11|Public hearings address disputes over local contributions before forces redeploy.
NavalMilitaryState|FleetCommandOffice|Fleet Command Office|Sailing15 Influence9 Upkeep12|A permanent staff coordinates voyages with the commanders who hold political office.|admiralty|1|Opening the fleet command office
NavalMilitaryState|DocksidePromotionBoards|Dockside Promotion Boards|Shipbuilding15 Training10 Trade-12|Experienced shipwrights help assess service candidates during commercial fitting hours.
NavalMilitaryState|SeaServiceVote|Sea Service Vote|Influence13 Training12 Happiness-4 Veterans:TaxDiscontent-10|Retired crews keep voting rights on service charges that remain closed to civilians.
NavalMilitaryState|AdmiraltySupplyOffice|Admiralty Supply Office|Hauling15 Timber10 Housebuilding-12|Foresters and freight crews deliver spars to naval yards before local builders.
NavalMilitaryState|CoastalReservePay|Coastal Reserve Pay|TowerDamage13 Sailing11 Upkeep13|Paid crews take the coastal watch between voyages and keep their vessels ready.
NavalMilitaryState|ShipyardHospital|Shipyard Hospital|Recovery16 Shipbuilding9 Industry-13 Mobilised:Food12|A naval clinic draws factory workers into care and feeds crews during mobilisation.
NavalMilitaryState|FlagshipNavigationSchool|Flagship Navigation School|Scouting15 Sailing10 Training-12|Navigation trials lengthen basic instruction before officers qualify for command.
NavalMilitaryState|CommercialEscortDuty|Commercial Escort Duty|Trade16 Sailing8 Fortification-13|Commanders represent merchant vessels by escorting cargo instead of directing shore works.
StrategicCommand|TheatrePlans|Theatre Plans|Scouting15 Research10 March-13|Commanders study reports from each theatre before ordering the next advance.|plan,scarcity|1|Preparing a theatre plan
StrategicCommand|SharedCampaignReserve|Shared Campaign Reserve|Storage17 Upkeep-9 Training-12 Mobilised:Hauling14|Shared stocks cut routine service costs and supply active theatres during mobilisation.
StrategicCommand|ReliefContingency|Relief Contingency|Recovery14 March11 Siege-12 Displaced:Food13|Commanders turn siege columns into relief escorts for districts with displaced residents.
StrategicCommand|SeasonalSupplyForecast|Seasonal Supply Forecast|Harvest15 Hauling10 Industry-12 ShortMeals:Foraging14|Planners reserve field workers for harvests and widen gathering efforts when stores prove inadequate.
StrategicCommand|NavalAlternative|Naval Alternative|Shipbuilding15 Sailing11 Roadworks-13|Theatre staffs prepare sea transport before extending inland supply roads.
StrategicCommand|ForwardEngineers|Forward Engineers|Fortification15 Siege11 Housebuilding-13|Engineers prepare positions for defence and assault ahead of new civilian homes.
StrategicCommand|ReadinessReviews|Readiness Reviews|Training15 TaxDiscontent-10 Construction-12|Command reviews disclose service costs and postpone new works until accounts balance.
StrategicCommand|FallbackHeadquarters|Fallback Headquarters|CivicBuilding13 Repairs12 Influence-13 CapitalLost:March16|A dispersed staff prepares alternate offices and directs redeployment after the capital falls.
HonourGuardConfederacy|HonourInvestiture|Honour Investiture|Influence15 Training9 Upkeep13|Honoured companies earn an allowance to teach recruits the duties of their rank.|investiture|1|Holding an honour ceremony
HonourGuardConfederacy|ParadeCompany|Parade Company|March13 Infantry11 Recovery-13|A public distinction requires hours of coordinated marching practice.
HonourGuardConfederacy|CeremonialArchers|Ceremonial Archers|Archery15 Happiness3 Materials-12|Honoured archers display their skill at public celebrations using specially prepared arrows.
HonourGuardConfederacy|StandardsOnLoan|Standards on Loan|Influence13 Scouting11 March-13|Guards learn distant routes while returning borrowed honours under formal escort.
HonourGuardConfederacy|MemorialGuard|Memorial Guard|TowerDamage13 Recovery10 Upkeep12 Veterans:Training12|Former guards teach the next watch and relieve tired sentries at memorial posts.
HonourGuardConfederacy|RegimentalBenefactors|Regimental Benefactors|Storage15 Happiness4 Trade-13 Surplus:Infantry10|Merchants donate to decorated companies and equip infantry during prosperous seasons.
HonourGuardConfederacy|HonourRestitution|Honour Restitution|TaxDiscontent-13 Repairs11 Training-12|A company restores damaged homes to fulfil its public obligation before returning to drill.
HonourGuardConfederacy|ReliefColours|Relief Colours|Hauling15 Recovery9 Fortification-12 Displaced:Housebuilding14|A company awarded relief colours must transport supplies and rebuild lodgings for displaced residents.
PeacekeepingDirectorate|MandateDelegates|Mandate Delegates|Influence14 Training9 Upkeep12|Paid delegates negotiate service terms and brief companies before departure.|mandate|1|Agreeing a peacekeeping mandate
PeacekeepingDirectorate|NeutralReliefCorps|Neutral Relief Corps|Recovery17 Food8 Damage-6 Displaced:Hauling14|The corps prioritises treatment and sends additional supplies to displaced households.
PeacekeepingDirectorate|JointObservationPosts|Joint Observation Posts|Scouting16 TowerDamage8 Trade-12|Mandate observers keep watch at shared crossings and record commercial traffic.
PeacekeepingDirectorate|ConsentReviews|Consent Reviews|TaxDiscontent-13 Influence10 March-13 LowTrust:Happiness4|Public review delays deployment when residents question an agreement.
PeacekeepingDirectorate|MedicalTransportCharter|Medical Transport Charter|Hauling15 Sailing10 Storage-13|Land and sea carriers reserve space for patients before taking stores.
PeacekeepingDirectorate|ServiceRotationFund|Service Rotation Fund|Recovery15 Growth10 Upkeep13|Paid relief teams let peacekeepers return to their households between postings.
PeacekeepingDirectorate|CivilLiaisonTeams|Civil Liaison Teams|CivicBuilding13 Repairs13 Training-13|Liaison staff organise restoration work during time normally reserved for service courses.
PeacekeepingDirectorate|ObserverDebriefings|Observer Debriefings|Research15 Scouting10 March-12 Veterans:Training11|Returning observers teach the next intake after submitting their field reports.
LastStandRepublic|EvacuationShelters|Evacuation Shelters|Housebuilding15 Fortification11 Trade-13 Displaced:Recovery15|Protected quarters take over commercial plots and offer care to those without homes.|shelter|1|Preparing shelter plans
LastStandRepublic|SecondLineStores|Second Line Stores|Storage18 Food8 Hauling-13 CapitalLost:March14|Reserve provisions along alternate routes support redeployment when the capital falls.
LastStandRepublic|HouseholdMusterPoints|Household Muster Points|March13 Growth10 Industry-13|Households practise regrouping after separation during scheduled working hours.
LastStandRepublic|SalvageColumns|Salvage Columns|Materials16 Repairs10 Training-13 LowReserves:Construction12|Workers salvage equipment and reuse it for shelter when public money runs short.
LastStandRepublic|DeepWatch|Deep Watch|TowerDamage16 Scouting9 Upkeep14|Paid sentries maintain a second watch behind the outer posts.
LastStandRepublic|PriorityCareLists|Priority Care Lists|Recovery16 Hauling9 Research-12 ShortMeals:Food13|Care teams locate vulnerable households and organise urgent food deliveries during shortages.
LastStandRepublic|FinalReserveTraining|Final Reserve Training|Training15 Infantry11 Growth-13 Mobilised:Recovery11|An expanded reserve learns to relieve exhausted units even during heavy mobilisation.
LastStandRepublic|ContinuityCouncil|Continuity Council|Influence13 CivicBuilding10 Construction-12 CapitalLost:Happiness4|Local halls take over public duties and reassure residents during a loss of central authority.
""";
}
