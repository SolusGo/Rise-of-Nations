namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterForcesSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.MilitaryAcademy].PairBonus.Add(NationEffect.Training, 0.1f);
        Governments[Government.ExpeditionaryForce].PairBonus.Add(NationEffect.March, 0.09f);
        Governments[Government.VeteranRepublic].PairBonus.Add(NationEffect.Recovery, 0.09f);
        ReadSignatureGroup(additions,ForcesSignatures);
    }

    private const string ForcesSignatures = """
ArcherBrotherhood|RangeTutors|Range Tutors|Archery13 Training10 Industry-11 Veterans:Scouting10|Former soldiers teach recruits how to judge distance and scout unfamiliar ground.|school|1|Establishing an archery school
ArcherBrotherhood|FletchingTrials|Fletching Trials|Archery15 Materials8 Timber-12|Competitors test arrows for accuracy and reuse surviving fittings at a cost in shafts.
ArcherBrotherhood|RovingMarks|Roving Marks|Scouting15 March8 Training-10|Moving targets take archers across country and lengthen the recruitment course.
ArcherBrotherhood|TournamentPurses|Tournament Purses|Trade12 Influence10 Upkeep12 Surplus:Archery10|Public prizes draw merchants to the range and attract skilled archers when funds permit.
BorderLegion|SectorReliefOrders|Sector Relief Orders|March14 Recovery10 Upkeep12|Paid reserve crews take over threatened posts so the outgoing company can recover.|rotation|1|Rotating companies between sectors
BorderLegion|FrontierSupplyStations|Frontier Supply Stations|Hauling15 Storage11 Construction-12 Mobilised:Food10|Depots prioritise food deliveries when mobilisation leaves fewer workers at home.
BorderLegion|ExchangePatrols|Exchange Patrols|Scouting15 Infantry9 Fortification-11|Infantry learn their neighbouring sector before adding to their permanent defences.
BorderLegion|RotationJournals|Rotation Journals|Research13 TowerDamage11 March-12|Tower crews record each sector's landmarks before handing over their watch.
FortressCommand|WallInspectionRoutes|Wall Inspection Routes|Repairs16 Fortification9 March-13|Inspectors stop at each section of wall before releasing engineering units.|inspect|1|Inspecting the walls
FortressCommand|InterlockingTowers|Interlocking Towers|TowerDamage16 Scouting8 Housebuilding-12|Lookouts keep connecting sight lines open across potential building plots.
FortressCommand|GateCourtyards|Gate Courtyards|Infantry12 Recovery11 Trade-12 Mobilised:Fortification11|Garrison courtyards provide reserves with room to rest and rebuild under pressure.
FortressCommand|BlockhouseProvisioning|Blockhouse Provisioning|Storage17 Hauling9 FarmBuilding-13|Builders fit stockrooms inside defensive posts ahead of new farms.
KnightlyOrder|VowedCompanies|Vowed Companies|Training14 Infantry10 Growth-12 Veterans:Recovery12|Former members care for recruits who pledge long service away from home.|chapter|1|Training a vowed company
KnightlyOrder|OathOfHospitality|Oath of Hospitality|Recovery16 Food9 Siege-12|The order assigns its strongest wagons to travelling kitchens and infirmaries.
KnightlyOrder|OathOfVigilance|Oath of Vigilance|TowerDamage15 Scouting10 March-12|Companies hold long watches over the approaches to their assigned posts.
KnightlyOrder|OathOfStewardship|Oath of Stewardship|Repairs16 Harvest9 Training-12|Knights return to their estates to oversee repairs and seasonal field work.
MercenaryCompany|ContractRetainers|Contract Retainers|Upkeep-13 Training10 Trade-12|A standing agreement keeps recruits available between contracts in return for a share of earnings.|broker|1|Opening contract negotiations
MercenaryCompany|BackPayFund|Back Pay Fund|Storage14 Recovery10 Growth-12 Arrears:Happiness4|The company keeps provisions in reserve for households affected by missed pay.
MercenaryCompany|MarchAllowance|March Allowance|March15 Hauling10 Upkeep13|A travel allowance pays porters to keep pace with the company.
MercenaryCompany|SiegePremiums|Siege Premiums|Siege15 IronMining10 Upkeep13|Specialist crews earn a premium for supplying and handling siege fittings.
PeoplesMilitia|LocalReserveBooks|Local Reserve Books|Training15 TaxDiscontent-8 Industry-12|Households know when their members must leave civilian work for drill.|register|1|Registering local reserves
PeoplesMilitia|VillageMusterKitchen|Village Muster Kitchen|Food14 Recovery10 Storage-12 Mobilised:Harvest12|Volunteer cooks help released militiamen bring in crops when much of the village serves.
PeoplesMilitia|SeasonalStandDown|Seasonal Stand Down|Growth12 Harvest11 Infantry-11|Families bring part-time defenders home in time to work the fields.
PeoplesMilitia|NeighboursRedoubt|Neighbours' Redoubt|Fortification15 Housebuilding10 Trade-13 Displaced:Repairs13|Neighbours repair storm or battle damage and shelter residents without homes.
RoyalGuard|PersonalDetails|Personal Details|Infantry13 March11 Upkeep13|Paid companies practise matching their pace to the movement of national officials.|detail|1|Opening a guard detail
RoyalGuard|ChamberWatch|Chamber Watch|TowerDamage14 Recovery10 Scouting-11|Guards rotate between court entrances and rest quarters instead of patrolling distant sectors.
RoyalGuard|VettedRecruits|Vetted Recruits|Archery14 Infantry9 Training-12 Veterans:Influence10|Former soldiers vouch for skilled applicants during a longer admission process.
RoyalGuard|RelocationEscort|Relocation Escort|Hauling14 Fortification9 Industry-12 CapitalLost:March15|Workshop teams prepare emergency transport so the guard can escort displaced officials at speed.
SiegeGuild|ProjectDraughtsmen|Project Draughtsmen|Siege14 Research11 Construction-12|Guild engineers prepare detailed siege plans before returning to ordinary building work.|design,counterweight|2|Designing a siege project
SiegeGuild|CertificationTrials|Certification Trials|Repairs15 Siege10 Training-13 Veterans:Industry11|Veteran crews help workshops turn demanding certification standards into reliable production.
SiegeGuild|StoneThrowingGrounds|Stone Throwing Grounds|Quarrying15 Siege9 FarmBuilding-12|Crews reserve stone and open ground to test equipment before deployment.
SiegeGuild|MobileWorkshops|Mobile Workshops|Industry14 March10 Upkeep13|Paid repair teams carry their workshop tools alongside marching engineers.
Stratocracy|RankAssembly|Rank Assembly|Influence14 Training10 Happiness-4|Advancement courses bring service members closer to office and leave civilians underrepresented.|roll|1|Convening the rank assembly
Stratocracy|DemobilisationRights|Demobilisation Rights|Growth10 Recovery12 Upkeep11 Veterans:TaxDiscontent-12|Former soldiers keep their public standing and obtain a hearing on service charges.
Stratocracy|ReserveRepresentation|Reserve Representation|Infantry12 Influence11 Training-13 Mobilised:Happiness4|Active troops send representatives to the assembly when civilian numbers dwindle.
Stratocracy|CampaignQualifications|Campaign Qualifications|Scouting14 March10 Research-12|Candidates for senior office must travel with a field unit before returning to study.
RangerCompact|TerritorySketchbooks|Territory Sketchbooks|Scouting16 Research9 Industry-12|Rangers share detailed maps of their assigned territory between patrols.|maps|1|Surveying patrol areas
RangerCompact|NeighbouringWatchLines|Neighbouring Watch Lines|TowerDamage14 Archery10 Upkeep13|Adjacent patrols provide paid archers to relieve one another at boundary posts.
RangerCompact|PatrolForageBags|Patrol Forage Bags|Foraging16 March8 Storage-12 ShortMeals:Recovery13|Small field bags carry gathered provisions to rangers who miss regular meals.
RangerCompact|QuietRestCamps|Quiet Rest Camps|Recovery16 Scouting8 Fortification-12|Rangers build dispersed shelters along patrol routes in place of fixed strongholds.
MilitaryAcademy|OfficerClasses|Officer Classes|Training16 Research9 Upkeep12|The academy retains full-time instructors to prepare new officers.|class|1|Opening an officer class
MilitaryAcademy|FieldExaminations|Field Examinations|Scouting15 Infantry10 Training-13|A longer course assesses candidates on actual marches with infantry companies.
MilitaryAcademy|ReliefExercises|Relief Exercises|Recovery15 Hauling11 March-13 Displaced:Housebuilding13|Classes stop to practise supplying emergency homes when the census records displacement.
MilitaryAcademy|VisitingVeterans|Visiting Veterans|Influence12 Research11 Industry-10 Veterans:Training13|Former soldiers bring instructors practical accounts of field service.
MilitaryAcademy|EngineeringCadets|Engineering Cadets|Fortification14 Siege10 Roadworks-12|Cadets study both sides of a fortress engagement before joining road crews.
MilitaryAcademy|MountedExaminers|Mounted Examiners|March15 Scouting10 Upkeep13|The academy pays examiners to follow candidates on extended field visits.
MilitaryAcademy|StaffGames|Staff Games|Research15 Training10 Happiness-4|Officers rehearse difficult orders during evenings once reserved for leave.
MilitaryAcademy|SupplyLectures|Supply Lectures|Storage15 Hauling10 CivicBuilding-12 Mobilised:Food11|Students organise food depots when service contracts draw adults away from civilian work.
ExpeditionaryForce|ForwardSupplyContracts|Forward Supply Contracts|Hauling16 Storage9 Trade-12|Carriers reserve their largest wagons and warehouses for staged deliveries.|depot|2|Contracting forward supplies
ExpeditionaryForce|StagingCamps|Staging Camps|Recovery16 Fortification9 March-12|Columns halt to protect their route and allow sick members to rest.
ExpeditionaryForce|AdvanceSurveyCorps|Advance Survey Corps|Scouting17 Roadworks8 Upkeep12|Paid scouts check crossings and mark promising sites for new links.
ExpeditionaryForce|TransportFlotilla|Transport Flotilla|Shipbuilding15 Sailing10 Timber-13|Specialist yards claim timber for vessels that keep distant contingents supplied.
ExpeditionaryForce|CampaignRationPacks|Campaign Ration Packs|Food13 March11 Trade-12 ShortMeals:Foraging15|Field kitchens pack light supplies and send gathering teams out when meals fall short.
ExpeditionaryForce|PortableSupplyRecords|Portable Supply Records|Research13 Hauling13 Training-12|Staff compare the contents of each load before training the next intake.
ExpeditionaryForce|RearAreaWorkshops|Rear Area Workshops|Repairs15 Industry11 Influence-12|Workshops serving the expedition choose their own priorities far from the capital.
ExpeditionaryForce|HomewardRotation|Homeward Rotation|Recovery14 Growth10 Infantry-12 Veterans:Training13|Returning civilians teach future recruits and spend time with their households between tours.
VeteranRepublic|VeteranLandGrants|Veteran Land Grants|Housebuilding15 Growth10 FarmBuilding-13|Returning troops receive homes before new agricultural facilities open.|grant|1|Establishing a veteran settlement
VeteranRepublic|ServiceFranchise|Service Franchise|Influence13 Training11 Happiness-5 Veterans:TaxDiscontent-11|Former soldiers retain a voice in revenue decisions that civilians without service cannot exercise.
VeteranRepublic|ReserveMentors|Reserve Mentors|Training13 Infantry10 Upkeep12 Veterans:Scouting12|Veterans receive an allowance to teach fieldcraft to reserve companies.
VeteranRepublic|PensionWorkshops|Pension Workshops|Industry13 Repairs12 Trade-13 Arrears:Recovery13|Retired craftspeople repair equipment and give care to households awaiting pay.
VeteranRepublic|CampaignMemorials|Campaign Memorials|CivicBuilding15 Influence9 Quarrying-12|Former units call stonecutters home to maintain their records of service.
VeteranRepublic|DemobilisationFarms|Demobilisation Farms|Harvest15 FarmBuilding10 March-13|Households leaving the army receive practical help to begin a farm.
VeteranRepublic|ServiceCreditClinics|Service Credit Clinics|Recovery17 Happiness3 Upkeep13|A service allowance entitles veteran households to treatment after discharge.
VeteranRepublic|BorderSettlerCompanies|Border Settler Companies|Fortification14 Scouting10 Growth-12 Mobilised:Food12|Frontier families support deployed relatives with food and watch the approaches to their settlements.
""";
}
