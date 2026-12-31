namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterReligiousSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.PapalRepublic].PairBonus.Add(NationEffect.Influence, 0.1f);
        Governments[Government.MissionaryOrder].PairBonus.Add(NationEffect.Trade, 0.08f);
        Governments[Government.AsceticCommonwealth].PairBonus.Add(NationEffect.Storage, 0.09f);
        Governments[Government.MonasticFederation].PairBonus.Add(NationEffect.Research, 0.09f);
        Governments[Government.HolySee].PairBonus.Add(NationEffect.Influence, 0.1f);
        ReadSignatureGroup(additions,ReligiousSignatures);
    }

    private const string ReligiousSignatures = """
Theocracy|MandateReaders|Mandate Readers|Research13 Influence12 Industry-12|Scholars leave the workshops to compare interpretations of each public mandate.|interpret,shelter,restraint|1|Reading a mandate
Theocracy|TempleExemptions|Temple Exemptions|TaxDiscontent-15 Growth8 CivicBuilding-10|Households performing recognised service pay less towards public buildings.
Theocracy|ScribesConvocation|Scribes' Convocation|Training12 Research11 Trade-12 HighTrust:Influence13|Respected teachers gather to explain obligations and train new interpreters before market season.
Theocracy|DaysOfHospitality|Days of Hospitality|Happiness5 Food8 Storage-11|Offerings from the stores feed visitors on days set aside for public hospitality.
ArchivePriesthood|CopyistsRota|Copyists' Rota|Research15 Storage8 Training-11|Custodians keep separate copies of important records and spend less time at drill.|copy|1|Preserving an archival record
ArchivePriesthood|CharterIndex|Charter Index|TaxDiscontent-13 CivicBuilding10 Influence-12|Town officials can retrieve old grants without applying to the central priesthood.
ArchivePriesthood|FireproofRepositories|Fireproof Repositories|Repairs14 Quarrying12 Housebuilding-13|Stonecutters reinforce damaged archive rooms before taking work in residential streets.
ArchivePriesthood|ReadingPrivileges|Reading Privileges|Influence13 Research11 Happiness-4 HighTrust:Trade11|Appointed readers guard access to old contracts and give trusted merchants reliable proof of title.
HospitallerState|HospiceCharters|Hospice Charters|Recovery16 Housebuilding9 TaxDiscontent12|A district levy gives protected lodgings to travellers recovering from their journeys.|hospice|1|Establishing a hospice
HospitallerState|LitterBearers|Litter Bearers|March11 Recovery14 Training-12|Volunteers practise carrying injured residents over distance in place of combat training.
HospitallerState|RoadsideWaterCasks|Roadside Water Casks|Hauling14 Food9 Storage-12 ShortMeals:Recovery14|Carriers leave provisions along relief routes to sustain travellers who have missed meals.
HospitallerState|SafeConductLetters|Safe Conduct Letters|Trade13 Scouting10 Influence-11|Independent wayhouses honour travellers' letters and exchange reports on safe routes.
MonasticOrder|CloisterGrants|Cloister Grants|CivicBuilding14 FarmBuilding10 Trade-12|Land within the enclosure supports a study hall and working farm instead of a market.|cloister|1|Chartering a monastery
MonasticOrder|NoviceDuties|Novice Duties|Training14 Materials9 Research-10 Early:Repairs13|New members practise upkeep and toolmaking before they enter formal study.
MonasticOrder|RuleOfHospitality|Rule of Hospitality|Recovery13 Growth11 Food-12|The order shares meals with visitors and helps families establish a home nearby.
MonasticOrder|SelfReliantWorkshops|Self Reliant Workshops|Industry15 Repairs10 Hauling-13 LowReserves:Materials11|Cloister workshops mend their own tools and reuse supplies when money is scarce.
OracleCouncil|InterpretersVigil|Interpreters' Vigil|Research14 Scouting11 Recovery-12|Observers keep watch through the night before comparing their accounts with the council.|consult|1|Consulting the oracles
OracleCouncil|HedgedPlanting|Hedged Planting|Harvest14 Storage10 Trade-13 ShortMeals:Food13|Families plant a second crop against uncertain forecasts and release it during shortages.
OracleCouncil|AlternativeRoutes|Alternative Routes|March12 Hauling12 Construction-11|Crews keep a second supply route open at the expense of new construction.
OracleCouncil|DissentingReading|Dissenting Reading|Happiness4 Research10 Influence-12|Public discussion of competing forecasts encourages inquiry and limits the council's authority.
PilgrimLeague|LodgingCharters|Lodging Charters|Housebuilding15 Growth9 Storage-12|Householders gain the right to receive travellers by converting spare storerooms into beds.|hostel|1|Opening a hostel
PilgrimLeague|PilgrimFerries|Pilgrim Ferries|Sailing15 Shipbuilding9 Trade-13|Shipyards provide crossings for travellers who cannot afford the market fare.
PilgrimLeague|WaymarkCrews|Waymark Crews|Scouting14 Roadworks12 Training-13|Residents spend their service days keeping paths clear and marking junctions.
PilgrimLeague|GatheringKitchens|Gathering Kitchens|Food15 Happiness3 Hauling-12 FullMeals:Influence12|Fully provisioned gathering sites draw a wider audience to the league's seasonal meetings.
ReformSynod|PublicDisputationsHall|Public Disputations Hall|CivicBuilding13 Influence11 Research-12|Scholars organise open hearings on proposed changes before pursuing private inquiries.|debate,care|1|Holding a reform debate
ReformSynod|ProtectionForDissent|Protection for Dissent|Happiness4 Research10 Training-12 LowTrust:Influence11|Public protections let critics challenge disputed rulings and help restore confidence in the synod.
ReformSynod|GradualAdoption|Gradual Adoption|Repairs15 TaxDiscontent-9 Construction-12|Communities adapt existing halls before asking households to finance replacements.
ReformSynod|TravellingTranslators|Travelling Translators|Scouting12 Trade13 Industry-12|Interpreters take practical proposals from town to town and leave workshops short of skilled hands.
SacredDynasty|WitnessFamilies|Witness Families|Influence13 Growth10 Food-12|Established households welcome kin to confirm the next ruler's claim at a joint meal.|witness|1|Convening a recognition assembly
SacredDynasty|RegaliaWorkshop|Regalia Workshop|Industry15 Materials8 Trade-11|Artisans reserve precious materials for succession ceremonies before taking outside orders.
SacredDynasty|InterregnumWardens|Interregnum Wardens|Fortification13 Infantry12 Upkeep13 LowTrust:Recovery10|Paid wardens keep clinics and gates staffed when the succession lacks public confidence.
SacredDynasty|CoronationRemission|Coronation Remission|TaxDiscontent-15 Happiness3 Storage-12|Households celebrate the new reign with a remission paid from royal stores.
ShrineFederation|PatronageLedger|Patronage Ledger|TaxDiscontent-12 Influence11 Industry-11|Independent patrons publish accounts of gifts and take artisans away from production to verify them.|endow,shrine-|1|Endowing a shrine
ShrineFederation|RegionalCraftContests|Regional Craft Contests|Industry14 Research11 Materials-12|Shrines commission competing designs and supply materials for public demonstrations.
ShrineFederation|ReciprocalFeastDays|Reciprocal Feast Days|Trade13 Happiness4 Food-12 FullMeals:Growth11|Well-provisioned host towns attract families during reciprocal visits between shrines.
ShrineFederation|SanctuaryRoads|Sanctuary Roads|Roadworks15 Recovery10 Influence-13|Local custodians choose paths between refuges without asking the federation for approval.
TempleCity|FoundationCrews|Foundation Crews|CivicBuilding16 Construction8 Harvest-12|Collective work parties lay the foundations of public precincts before fieldwork begins.|foundation|1|Laying temple foundations
TempleCity|OfferingCourts|Offering Courts|Trade14 Storage11 Housebuilding-13|Market courts collect offerings for the complex on land set aside for housing.
TempleCity|CeremonialRehearsals|Ceremonial Rehearsals|Training13 Happiness4 Industry-12|Processions bring the city together and give recruits marching practice during workshop hours.
TempleCity|MasterBuildersSchool|Master Builders' School|Research14 Quarrying11 Repairs-12 Surplus:CivicBuilding13|Patrons finance new building techniques and pay for apprenticeships when public funds are ample.
PapalRepublic|ConclaveStewards|Conclave Stewards|Influence14 Hauling8 Training-11|Experienced stewards bring senior electors together before attending to the service calendar.|conclave|1|Convening the electorate
PapalRepublic|ClericalBallotRecords|Clerical Ballot Records|Research14 TaxDiscontent-10 Trade-12|Clerks preserve precedents and explain electoral expenses before verifying contracts.
PapalRepublic|TemporarySee|Temporary See|CivicBuilding14 Repairs9 Influence-12|A caretaker office maintains public halls without exercising the full authority of an elected leader.
PapalRepublic|VisitingElectors|Visiting Electors|Trade14 Growth10 Food-13|Electors arrive with households that buy local goods and share public meals.
PapalRepublic|ElectionSanctuary|Election Sanctuary|Recovery15 Happiness4 Upkeep12|A protected venue provides treatment and rest under a permanent guard.
PapalRepublic|DebateInSeclusion|Debate in Seclusion|Research15 Influence9 March-12 LowTrust:Happiness3|A closed hearing can cool a disputed election but postpones executive orders.
PapalRepublic|RegionalNominations|Regional Nominations|Scouting13 CivicBuilding11 Industry-12|District delegates inspect meeting places and travel to nominate members of the electoral college.
PapalRepublic|CommonEndowment|Common Endowment|Storage15 Recovery11 Housebuilding-12 Surplus:Research12|Electors set aside residences for care and finance study when the treasury permits.
MissionaryOrder|MissionHosts|Mission Hosts|Trade14 Recovery10 Food-12|Resident hosts receive invited teachers and offer food and rest before cultural meetings.|mission|1|Arranging a cultural mission
MissionaryOrder|LanguageExchanges|Language Exchanges|Research15 Influence9 Industry-12|Voluntary exchanges give artisans time to teach their language and learn another.
MissionaryOrder|TravellingBookCases|Travelling Book Cases|Storage13 Research12 Hauling-13|Protective cases preserve teaching materials and take space on visiting caravans.
MissionaryOrder|LocalInvitationRights|Local Invitation Rights|Happiness4 Trade11 Influence-12 HighTrust:Growth10|Trusted host councils decide which visitors to invite and welcome families who wish to stay.
MissionaryOrder|ReturnBriefings|Return Briefings|Scouting13 Training11 March-12|Travellers teach their successors about local customs before new journeys begin.
MissionaryOrder|GuestHouseWorkshops|Guest House Workshops|Repairs14 Materials12 Housebuilding-12|Visitors and hosts mend equipment together in rooms set aside for craft work.
MissionaryOrder|StudyVoyages|Study Voyages|Sailing14 Research10 Trade-12|Delegations travel to willing coastal hosts with teaching supplies in place of commercial cargo.
MissionaryOrder|SharedMealCustoms|Shared Meal Customs|Food13 Recovery12 Storage-12 FullMeals:Happiness3|Guests and hosts cook together and hold open meals when provisions suffice.
AsceticCommonwealth|RetreatLodgings|Retreat Lodgings|Recovery16 Research8 Trade-12|Volunteers use quiet lodging for rest and study in place of commercial accommodation.|retreat|1|Hosting a voluntary retreat
AsceticCommonwealth|VoluntarySimplicity|Voluntary Simplicity|Materials13 Storage13 Industry-12 LowReserves:Repairs14|Households give up new purchases and mend older possessions during lean years.
AsceticCommonwealth|SharedWardrobes|Shared Wardrobes|Growth12 Happiness4 Trade-13|Consenting households exchange clothing and help young families avoid costly purchases.
AsceticCommonwealth|UnadornedHalls|Unadorned Halls|CivicBuilding15 Repairs10 Influence-12|Simple halls need little maintenance and make a modest impression on visitors.
AsceticCommonwealth|QuietMarketDays|Quiet Market Days|Recovery14 Happiness4 Trade-12|Regular days of rest give participating residents time away from commercial duties.
AsceticCommonwealth|WalkingCommitments|Walking Commitments|March14 Scouting11 Hauling-13|Volunteers choose to travel on foot and carry only light loads.
AsceticCommonwealth|SparingHarvest|Sparing Harvest|Foraging15 Harvest9 Food-12 ShortMeals:Storage14|Families preserve part of each collection and extend the reserve when meals are scarce.
AsceticCommonwealth|LabourOffering|Labour Offering|Construction15 FarmBuilding9 Research-12|Volunteers spend their free days building sheds and shelters instead of studying.
MonasticFederation|ChapterRecognition|Chapter Recognition|CivicBuilding14 Influence10 Construction-12|An order must establish a recognised meeting hall before starting ordinary projects.|chapter|1|Recognising an order
MonasticFederation|RotatingTeachers|Rotating Teachers|Research15 Training11 Hauling-12|Instructors travel between communities on carts normally used for delivery.
MonasticFederation|ContemplativeChapter|Contemplative Chapter|Recovery15 Research10 Industry-13|Members of the contemplative order devote their hours to rest and scholarship.
MonasticFederation|CultivatorsChapter|Cultivators' Chapter|Harvest15 FarmBuilding11 CivicBuilding-13|Agricultural orders favour working barns over large assembly halls.
MonasticFederation|ServiceChapter|Service Chapter|Repairs15 Food10 Training-12 ShortMeals:Recovery13|Members repair public kitchens and tend underfed residents in place of drill.
MonasticFederation|CommonRuleHearings|Common Rule Hearings|TaxDiscontent-14 Happiness3 Influence-11|Independent orders agree on contributions and narrow the powers of the federal chair.
MonasticFederation|ManuscriptExchange|Manuscript Exchange|Research14 Trade11 Timber-12|Orders commission paper and exchange copies of useful works at shared markets.
MonasticFederation|RegionalGuestHouses|Regional Guest Houses|Housebuilding14 Recovery10 Storage-12 HighTrust:Growth11|Trusted orders provide visitors with accommodation in converted warehouses.
HolySee|MediationSecretariat|Mediation Secretariat|Influence15 Research9 Trade-12|Mediators consult earlier settlements before accepting commercial petitions.|mediation|1|Mediating a dispute
HolySee|NeutralMeetingGrounds|Neutral Meeting Grounds|CivicBuilding14 Happiness4 Fortification-12|Visiting parties meet in open halls on land protected from military construction.
HolySee|EnvoySafePassage|Envoy Safe Passage|March13 Scouting12 Upkeep12|A paid escort leads visiting envoys along routes agreed by both parties.
HolySee|RestitutionAccounts|Restitution Accounts|TaxDiscontent-14 Materials9 Trade-12 LowTrust:Influence12|Public accounts explain compensation and support mediators whose impartiality is disputed.
HolySee|WitnessedAgreements|Witnessed Agreements|Trade15 Influence10 Research-13|Scribes certify settlements between trading partners before returning to their own work.
HolySee|DisplacedFamiliesOffice|Displaced Families Office|Growth13 Housebuilding11 Food-13|Hosts open temporary homes and share their food with displaced families.
HolySee|PeaceConvoys|Peace Convoys|Hauling14 Recovery11 Training-13|Escort teams carry medical supplies between settlements during regular drill periods.
HolySee|SummitKitchens|Summit Kitchens|Food14 Happiness4 Storage-13 FullMeals:Influence10|Public kitchens draw from the stores and impress visiting delegations when every guest is fed.
""";
}
