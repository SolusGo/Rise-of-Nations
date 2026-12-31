namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    // The catalogue is independent of serialized IDs. Legacy rows resolve
    // through the original names and keep every existing rule and term.
    private void RegisterSeats()
    {
        foreach (var row in SeatDefinitions.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var fields = row.TrimEnd('\r').Split('|');
            var id = Enum.Parse<Government>(fields[0]);
            if (fields[5].Length == 0)
            {
                if (!Governments.TryGetValue(id, out var old) || old.Name != fields[3] ||
                    old.Traits.Length < GovernmentRule.SignatureCount ||
                    old.Traits.Take(GovernmentRule.SignatureCount).Any(t => !Traits.TryGetValue(t,out var r) || r.ExclusiveTo != id))
                    throw new InvalidDataException($"Missing or invalid founding identity for {id}.");
            }
            else
            {
                Governments.Add(id,new GovernmentRule
                {
                    Name = fields[3],
                    Description = fields[4],
                    LeaderTitle = fields[5],
                    Succession = Enum.Parse<SuccessionMode>(fields[6]),
                    TermDays = int.Parse(fields[7]),
                    Group = Enum.Parse<GovernmentGroup>(fields[8]),
                    Focus = Enum.Parse<AiFocus>(fields[9]),
                    Traits = [Enum.Parse<NationTrait>(fields[11]),Enum.Parse<NationTrait>(fields[12])]
                });
            }
            var rule = Governments[id];
            rule.CatalogueNumber = int.Parse(fields[1]);
            rule.Category = fields[2];
            rule.Mechanic = fields[4];
            rule.Complexity = int.Parse(fields[10]);
        }
        RegisterTraditions();
        foreach (var (id,rule) in Governments)
            rule.SignatureTraits = rule.Traits.Where(t => Traits.TryGetValue(t,out var r) && r.ExclusiveTo == id).ToArray();
        foreach (var trait in Traits.Values)
            if (trait.Category.Length == 0)
                trait.Category = trait.ExclusiveTo is {} owner ? Governments[owner].Category : "Founding traditions";
        SharedTraits = Traits.Where(t => t.Value.ExclusiveTo == null).Select(t => t.Key).ToArray();
    }

    partial void RegisterTraditions();

    // ID | number | category | name | brief | title | succession | term | group | focus | complexity | shared suggestions
    private const string SeatDefinitions = """
Monarchy|1|Monarchies and Aristocracies|Crowned Monarchy|Dynastic marriages, legitimate heirs and disputed royal succession.||Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
ElectiveKingdom|2|Monarchies and Aristocracies|Elective Kingdom|Secure the support of competing noble electors through royal promises.||Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
GrandDuchy|3|Monarchies and Aristocracies|Grand Duchy|Consolidate smaller duchies through inheritance and negotiated privileges.||Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
Oligarchy|4|Monarchies and Aristocracies|Patrician Oligarchy|Rival wealthy households compete for governing seats and public contracts.||Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
ConstitutionalMonarchy|5|Monarchies and Aristocracies|Constitutional Monarchy|Balance royal prerogatives against parliamentary authority.||Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
AbsoluteMonarchy|6|Monarchies and Aristocracies|Absolute Monarchy|Issue royal decrees while managing accumulating opposition to personal rule.|Sovereign|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
DualMonarchy|7|Monarchies and Aristocracies|Dual Monarchy|Govern two constituent realms with separate budgets and shared institutions.|High Monarch|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
RegencyKingdom|8|Monarchies and Aristocracies|Regency Kingdom|Govern through temporary regents until a designated heir matures.|Lord Regent|Appointment|0|Traditional|Balanced|3|Artisans|Wardens
ImperialDynasty|9|Monarchies and Aristocracies|Imperial Dynasty|Develop a multigenerational imperial legacy through dynastic accomplishments.|Dynast|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
MerchantCrown|10|Monarchies and Aristocracies|Merchant Crown|Sell monopolies and commercial privileges to finance the royal household.|Crown Merchant|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
WarriorMonarchy|11|Monarchies and Aristocracies|Warrior Monarchy|Royal legitimacy depends on victories and personal military leadership.|War Sovereign|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
MaritimeKingdom|12|Monarchies and Aristocracies|Maritime Kingdom|Commission royal expeditions and establish protected overseas possessions.|Lord Admiral|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
SacredKingship|13|Monarchies and Aristocracies|Sacred Kingship|Fulfil ceremonial obligations that maintain the ruler's spiritual authority.|Anointed Sovereign|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
MatrilinealKingdom|14|Monarchies and Aristocracies|Matrilineal Kingdom|Manage inheritance through maternal family lines and marriage alliances.|Queen Mother|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
RotatingCrown|15|Monarchies and Aristocracies|Rotating Crown|Noble houses alternate rule according to negotiated succession agreements.|Crown Bearer|ClanRotation|16|Traditional|Balanced|3|Artisans|Wardens
PalaceAristocracy|16|Monarchies and Aristocracies|Palace Aristocracy|Competing court factions struggle for access to royal appointments.|High Chamberlain|Patricians|16|Traditional|Balanced|3|Artisans|Wardens
EnlightenedDespotism|17|Monarchies and Aristocracies|Enlightened Despotism|Sponsor ambitious reforms while controlling resistance from established elites.|Royal Reformer|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
FederalMonarchy|18|Monarchies and Aristocracies|Federal Monarchy|Regional crowns contribute troops and taxation to a common sovereign.|King of Crowns|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
ExiledMonarchy|19|Monarchies and Aristocracies|Exiled Monarchy|Recover confiscated estates and rebuild legitimacy among displaced subjects.|Sovereign in Exile|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
RoyalProtectorate|20|Monarchies and Aristocracies|Royal Protectorate|Manage dependent territories through appointed royal protectors.|Lord Protector|Appointment|0|Traditional|Balanced|3|Artisans|Wardens
KnightlyMonarchy|21|Monarchies and Aristocracies|Knightly Monarchy|Establish chivalric orders with competing vows and territorial obligations.|Knight Sovereign|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
HereditaryPrincipality|22|Monarchies and Aristocracies|Hereditary Principality|Divide or concentrate family estates between eligible successors.|Prince|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
ScholarMonarchy|23|Monarchies and Aristocracies|Scholar Monarchy|Demonstrate royal competence through examinations and intellectual patronage.|Royal Scholar|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
CeremonialCrown|24|Monarchies and Aristocracies|Ceremonial Crown|Shape national unity through public appearances and ceremonial patronage.|Keeper of the Crown|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
CrownOfConquest|25|Monarchies and Aristocracies|Crown of Conquest|Integrate conquered titles without overwhelming the royal administration.|High Conqueror|Hereditary|0|Traditional|Balanced|3|Artisans|Wardens
CityState|26|Democratic Systems|City State|Develop civic districts competing for representation in the city assembly.||PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
Charter|27|Democratic Systems|Neutral Charter|Negotiate foundational rules while preserving broad internal neutrality.||PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
SovereignAssembly|28|Democratic Systems|Citizen Assembly|Convene citizens physically for major national decisions.||PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
Commonwealth|29|Democratic Systems|Civic Commonwealth|Accumulate civic obligations and redeem them for public services.||PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
DirectDemocracy|30|Democratic Systems|Direct Democracy|Conduct binding citizen referendums on national proposals.||PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
FederalRepublic|31|Democratic Systems|Federal Republic|Negotiate taxation and authority between member states.||PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
JudicialRepublic|32|Democratic Systems|Judicial Republic|Resolve constitutional disputes through precedent-setting judicial decisions.||PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
MunicipalLeague|33|Democratic Systems|Municipal League|Coordinate independent municipalities through collective development agreements.||PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
Parliamentary|34|Democratic Systems|Parliamentary Republic|Form governing coalitions and survive confidence votes.||PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
SortitionSenate|35|Democratic Systems|Sortition Senate|Randomly selected citizens bring their occupations and experiences into government.||PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
PresidentialRepublic|36|Democratic Systems|Presidential Republic|Campaign for executive mandates and exercise limited veto powers.|President|PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
SemiPresidentialRepublic|37|Democratic Systems|Semi-Presidential Republic|Divide responsibilities between president and prime minister.|State President|PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
RepresentativeDemocracy|38|Democratic Systems|Representative Democracy|Draw constituencies and respond to regional electoral competition.|Assembly Speaker|Parliament|10|Civic|Balanced|2|CommunalCare|Surveyors
ParticipatoryDemocracy|39|Democratic Systems|Participatory Democracy|Allocate portions of the public budget through citizen proposals.|Citizens' Delegate|PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
LiquidDemocracy|40|Democratic Systems|Liquid Democracy|Citizens delegate their votes to trusted representatives for individual issues.|Proxy Speaker|PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
ConsensusDemocracy|41|Democratic Systems|Consensus Democracy|Negotiate compromises until major constituencies withdraw their objections.|Consensus Convenor|PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
DeliberativeDemocracy|42|Democratic Systems|Deliberative Democracy|Commission citizen panels to investigate difficult policy questions.|Citizens' Moderator|Sortition|7|Civic|Balanced|2|CommunalCare|Surveyors
CouncilRepublic|43|Democratic Systems|Council Republic|Settlement councils elect delegates to progressively larger assemblies.|Council Chair|Parliament|10|Civic|Balanced|2|CommunalCare|Surveyors
BicameralRepublic|44|Democratic Systems|Bicameral Republic|Reconcile legislation between population-based and territorial chambers.|Joint Speaker|Parliament|10|Civic|Balanced|2|CommunalCare|Surveyors
ConstitutionalRepublic|45|Democratic Systems|Constitutional Republic|Amend a binding constitution through supermajority procedures.|Constitutional President|PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
GreenRepublic|46|Democratic Systems|Green Republic|Citizens vote on long-term environmental commitments and conservation budgets.|Green Chancellor|Parliament|10|Civic|Balanced|2|CommunalCare|Surveyors
SocialRepublic|47|Democratic Systems|Social Republic|Maintain a negotiated social contract covering housing, wages and food.|Social Chancellor|Parliament|10|Civic|Balanced|2|CommunalCare|Surveyors
CooperativeRepublic|48|Democratic Systems|Cooperative Republic|Public enterprises elect representatives according to employee participation.|Cooperative Delegate|GuildBallot|9|Civic|Balanced|2|CommunalCare|Surveyors
PirateDemocracy|49|Democratic Systems|Pirate Democracy|Crews vote on national expeditions and the distribution of spoils.|Elected Captain|CrewBallot|11|Civic|Balanced|2|CommunalCare|Surveyors
FrontierDemocracy|50|Democratic Systems|Frontier Democracy|Newly founded settlements earn political representation through development.|Frontier Speaker|PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
DigitalDemocracy|51|Democratic Systems|Digital Democracy|Develop communication infrastructure for faster remote citizen participation.|Digital Moderator|PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
CitizensInitiativeRepublic|52|Democratic Systems|Citizens' Initiative Republic|Gather signatures to place proposed legislation on the national agenda.|Ballot Convenor|PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
TownMeetingFederation|53|Democratic Systems|Town Meeting Federation|Organise rotating national meetings hosted by different settlements.|Town Speaker|ClanRotation|16|Civic|Balanced|2|CommunalCare|Surveyors
RecallDemocracy|54|Democratic Systems|Recall Democracy|Citizens can initiate mid-term removal of underperforming officials.|Recallable President|PopularVote|9|Civic|Balanced|2|CommunalCare|Surveyors
CoalitionCommonwealth|55|Democratic Systems|Coalition Commonwealth|Sustain agreements between ideological blocs with incompatible priorities.|Coalition Premier|Parliament|10|Civic|Balanced|2|CommunalCare|Surveyors
ImperialBureaucracy|56|Authoritarian Systems|Imperial Bureaucracy|Establish administrative offices and manage document backlogs.||Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
Directorate|57|Authoritarian Systems|Military Directorate|Balance the interests and loyalties of senior commanders.||Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
MilitaryDictatorship|58|Authoritarian Systems|Military Dictatorship|Maintain officer allegiance while limiting rival military power.|Field Marshal|Officers|14|Military|Military|4|ProfessionalArmy|Wardens
PersonalistDictatorship|59|Authoritarian Systems|Personalist Dictatorship|Concentrate authority around a leader whose absence destabilises institutions.|Supreme Leader|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
OnePartyState|60|Authoritarian Systems|One-Party State|Resolve internal party factions through leadership congresses.|General Secretary|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
EmergencyGovernment|61|Authoritarian Systems|Emergency Government|Renew or surrender emergency powers as national crises evolve.|Emergency Director|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
SecurityState|62|Authoritarian Systems|Security State|Allocate security personnel between public protection and institutional oversight.|Security Chief|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
CentralisedAutocracy|63|Authoritarian Systems|Centralised Autocracy|Manage command delays between the capital and distant settlements.|Autocrat|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
TechnocraticDictatorship|64|Authoritarian Systems|Technocratic Dictatorship|Enforce expert development plans despite popular disagreement.|Chief Technocrat|Examination|11|Military|Military|4|ProfessionalArmy|Wardens
SupremeCouncil|65|Authoritarian Systems|Supreme Council|Divide executive control among powerful unelected councillors.|Council President|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
CorporateDictatorship|66|Authoritarian Systems|Corporate Dictatorship|Control political participation through ownership of essential industries.|Chief Executive|CorporateBoard|15|Military|Military|4|ProfessionalArmy|Wardens
RevolutionaryDirectorate|67|Authoritarian Systems|Revolutionary Directorate|Preserve revolutionary legitimacy while consolidating administrative power.|First Commissar|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
MilitaryJunta|68|Authoritarian Systems|Military Junta|Negotiate rotating command between competing branches of the military.|Junta Chair|Officers|14|Military|Military|4|ProfessionalArmy|Wardens
SurveillanceRepublic|69|Authoritarian Systems|Surveillance Republic|Balance abstract public monitoring coverage against declining trust.|Director of Surveillance|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
AuthoritarianFederation|70|Authoritarian Systems|Authoritarian Federation|Assign autonomy selectively to prevent regional administrative collapse.|Federal Commander|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
EmergencyProtectorate|71|Authoritarian Systems|Emergency Protectorate|Protect vulnerable territories while facing demands to restore self-government.|Protector|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
BureaucraticAbsolutism|72|Authoritarian Systems|Bureaucratic Absolutism|Standardise administrative procedures to control corruption and delay.|Chief Administrator|Examination|11|Military|Military|4|ProfessionalArmy|Wardens
NationalUnityState|73|Authoritarian Systems|National Unity State|Absorb opposition organisations into negotiated national institutions.|Unity Leader|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
CommandEconomyState|74|Authoritarian Systems|Command Economy State|Assign production priorities through centrally controlled distribution schedules.|Planning Commissioner|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
ExecutivePresidency|75|Authoritarian Systems|Executive Presidency|Spend executive authority to bypass legislative delays at political cost.|Executive President|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
ImperialViceroyalty|76|Authoritarian Systems|Imperial Viceroyalty|Appoint regional viceroys and audit their tribute obligations.|Viceroy|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
ManagedDemocracy|77|Authoritarian Systems|Managed Democracy|Balance controlled electoral competition against public demands for reform.|Presiding Candidate|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
StrongmanRepublic|78|Authoritarian Systems|Strongman Republic|Demonstrate leadership through public commitments with escalating expectations.|Supreme President|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
PermanentMobilisationState|79|Authoritarian Systems|Permanent Mobilisation State|Rotate civilians between productive labour and military preparedness.|Mobilisation Marshal|Officers|14|Military|Military|4|ProfessionalArmy|Wardens
DissolvingAutocracy|80|Authoritarian Systems|Dissolving Autocracy|Manage a gradual transfer of absolute authority into emerging institutions.|Transitional Governor|Appointment|0|Military|Military|4|ProfessionalArmy|Wardens
TradeUnion|81|Communist and Socialist Systems|Trade Union|Negotiate collective bargaining agreements across organised professions.||Parliament|10|Civic|Balanced|3|Artisans|Granaries
WorkersCooperative|82|Communist and Socialist Systems|Workers' Cooperative|Workers vote on investment and the distribution of enterprise surpluses.||Parliament|10|Civic|Balanced|3|Artisans|Granaries
CommunistState|83|Communist and Socialist Systems|Communist State|Establish multiyear national production plans and redistribute collective output.|First Secretary|Appointment|0|Civic|Balanced|3|Artisans|Granaries
SocialistRepublic|84|Communist and Socialist Systems|Socialist Republic|Balance public ownership with independent household and business activity.|People's President|PopularVote|9|Civic|Balanced|3|Artisans|Granaries
SyndicalistFederation|85|Communist and Socialist Systems|Syndicalist Federation|Industrial unions operate production chains and negotiate mutual support.|Syndicate Chair|GuildBallot|9|Civic|Balanced|3|Artisans|Granaries
CouncilCommunism|86|Communist and Socialist Systems|Council Communism|Workers' councils coordinate local production through regional delegates.|Council Delegate|Parliament|10|Civic|Balanced|3|Artisans|Granaries
AgrarianSocialism|87|Communist and Socialist Systems|Agrarian Socialism|Organise collective harvests and distribute land according to household needs.|Agrarian Secretary|GrowerBallot|9|Civic|Balanced|3|Artisans|Granaries
MarketSocialism|88|Communist and Socialist Systems|Market Socialism|Public enterprises compete while returning profits to national services.|Planning Secretary|Parliament|10|Civic|Balanced|3|Artisans|Granaries
DemocraticSocialism|89|Communist and Socialist Systems|Democratic Socialism|Win electoral mandates for welfare expansion and public ownership.|Social Premier|Parliament|10|Civic|Balanced|3|Artisans|Granaries
CommunalRepublic|90|Communist and Socialist Systems|Communal Republic|Maintain communal stores with household-level distribution agreements.|Commune Speaker|Parliament|10|Civic|Balanced|3|Artisans|Granaries
IndustrialCommune|91|Communist and Socialist Systems|Industrial Commune|Unite factories into production networks with shared maintenance responsibilities.|Works Delegate|CraftBallot|13|Civic|Balanced|3|Artisans|Granaries
ResourceDistributionCouncil|92|Communist and Socialist Systems|Resource Distribution Council|Allocate scarce resources through transparent priority queues.|Distribution Chair|Parliament|10|Civic|Balanced|3|Artisans|Granaries
LabourCommonwealth|93|Communist and Socialist Systems|Labour Commonwealth|Convert completed public labour into transferable service entitlements.|Labour Premier|Parliament|10|Civic|Balanced|3|Artisans|Granaries
PlannedFederation|94|Communist and Socialist Systems|Planned Federation|Coordinate regional production plans with national supply requirements.|Federal Planner|Parliament|10|Civic|Balanced|3|Artisans|Granaries
ParticipatorySocialism|95|Communist and Socialist Systems|Participatory Socialism|Citizens propose production targets and vote on investment priorities.|Budget Convenor|Parliament|10|Civic|Balanced|3|Artisans|Granaries
CooperativeConfederation|96|Communist and Socialist Systems|Cooperative Confederation|Negotiate shared logistics between autonomous cooperative enterprises.|Cooperative Chair|GuildBallot|9|Civic|Balanced|3|Artisans|Granaries
PublicHousingState|97|Communist and Socialist Systems|Public Housing State|Establish housing guarantees that govern settlement growth and construction.|Housing Commissioner|Parliament|10|Civic|Balanced|3|Artisans|Granaries
UniversalProvisionRepublic|98|Communist and Socialist Systems|Universal Provision Republic|Maintain guaranteed minimum access to food and essential services.|Provision Secretary|Parliament|10|Civic|Balanced|3|Artisans|Granaries
PostScarcityCollective|99|Communist and Socialist Systems|Post-Scarcity Collective|Gradually remove resource restrictions as automation thresholds are reached.|Collective Coordinator|Parliament|10|Civic|Balanced|3|Artisans|Granaries
MutualAidCommune|100|Communist and Socialist Systems|Mutual Aid Commune|Organise voluntary assistance networks between households and settlements.|Mutual Aid Organiser|Parliament|10|Civic|Balanced|3|Artisans|Granaries
TribalCouncil|101|Tribal and Kinship Societies|Council of Clans|Negotiate shared decisions between family clans with separate loyalties.||ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
HighlandClans|102|Tribal and Kinship Societies|Highland Clans|Resolve ancestral territorial disputes through gatherings and shared defence.||ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
TundraCommune|103|Tribal and Kinship Societies|Tundra Commune|Coordinate winter shelters and seasonal communal provisions.||ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
WetlandCompact|104|Tribal and Kinship Societies|Wetland Compact|Allocate water access and maintain collective flood protection.||ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
TribalConfederacy|105|Tribal and Kinship Societies|Tribal Confederacy|Unite autonomous tribes through shared military and ceremonial commitments.|High Chief|ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
ElderCouncil|106|Tribal and Kinship Societies|Elder Council|Accumulate embodied knowledge through the surviving elder population.|Chief Elder|ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
MatriarchalClan|107|Tribal and Kinship Societies|Matriarchal Clan|Manage extended household networks through senior family representatives.|Matriarch|Hereditary|0|Frontier|Frontier|2|Agrarian|Wardens
WarriorTribe|108|Tribal and Kinship Societies|Warrior Tribe|Promote proven warriors through public trials and military accomplishments.|War Chief|Champion|6|Frontier|Frontier|2|Agrarian|Wardens
HunterCouncil|109|Tribal and Kinship Societies|Hunter Council|Allocate hunting grounds according to wildlife populations and seasonal demand.|Master Hunter|Champion|6|Frontier|Frontier|2|Agrarian|Wardens
GathererConfederation|110|Tribal and Kinship Societies|Gatherer Confederation|Establish rotating gathering rights to preserve natural resources.|First Gatherer|ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
RiverClanSociety|111|Tribal and Kinship Societies|River Clan Society|Coordinate settlements according to river access and seasonal movement.|River Elder|ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
AncestralFellowship|112|Tribal and Kinship Societies|Ancestral Fellowship|Preserve family histories and inherit ancestral obligations.|Ancestral Speaker|ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
SacredGroveCouncil|113|Tribal and Kinship Societies|Sacred Grove Council|Protect ceremonial landscapes used for political gatherings.|Grove Keeper|Synod|14|Frontier|Frontier|2|Agrarian|Wardens
KinshipFederation|114|Tribal and Kinship Societies|Kinship Federation|Form binding relationships between families across separate settlements.|Kin Speaker|ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
SeasonalCouncil|115|Tribal and Kinship Societies|Seasonal Council|Change governing representatives according to seasonal economic priorities.|Season Keeper|ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
GreatGatheringSociety|116|Tribal and Kinship Societies|Great Gathering Society|Assemble dispersed communities for periodic leadership and resource decisions.|Gathering Host|ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
MountainClanCompact|117|Tribal and Kinship Societies|Mountain Clan Compact|Coordinate mountain passes, sheltered valleys and shared transport.|Mountain Elder|ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
CoastalClanLeague|118|Tribal and Kinship Societies|Coastal Clan League|Negotiate fishing waters and rescue responsibilities between coastal households.|Shore Speaker|ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
OralTraditionCouncil|119|Tribal and Kinship Societies|Oral Tradition Council|Pass national knowledge through named storytellers and apprentices.|Lore Keeper|ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
GiftEconomySociety|120|Tribal and Kinship Societies|Gift Economy Society|Build reciprocal obligations through ceremonial exchanges of real resources.|Gift Bearer|ClanRotation|16|Frontier|Frontier|2|Agrarian|Wardens
FeudalEmpire|121|Feudal Systems|Feudal Empire|Grant territories to vassals who maintain their own military obligations.||Hereditary|0|Traditional|Military|3|Agrarian|ProfessionalArmy
MountainHold|122|Feudal Systems|Mountain Hold|Assign fortress households responsibility for supplies, mining and defence.||Hereditary|0|Traditional|Military|3|Agrarian|ProfessionalArmy
FeudalKingdom|123|Feudal Systems|Feudal Kingdom|Negotiate service contracts between sovereign and hereditary lords.|High King|Hereditary|0|Traditional|Military|3|Agrarian|ProfessionalArmy
MarcherLordship|124|Feudal Systems|Marcher Lordship|Grant frontier commanders exceptional authority over border settlement.|Marchlord|Hereditary|0|Traditional|Military|3|Agrarian|ProfessionalArmy
KnightlyFiefdom|125|Feudal Systems|Knightly Fiefdom|Assign land in exchange for equipped military service.|Knight Commander|Hereditary|0|Traditional|Military|3|Agrarian|ProfessionalArmy
ManorConfederation|126|Feudal Systems|Manor Confederation|Develop manor estates through negotiated labour obligations.|Lord of Manors|ClanRotation|16|Traditional|Military|3|Agrarian|ProfessionalArmy
MerchantFiefdom|127|Feudal Systems|Merchant Fiefdom|Lease regional trading rights in exchange for public infrastructure.|Merchant Lord|Patricians|16|Traditional|Military|3|Agrarian|ProfessionalArmy
EcclesiasticalPrincipality|128|Feudal Systems|Ecclesiastical Principality|Administer religious estates and secular settlements through competing councils.|Prince-Bishop|Synod|14|Traditional|Military|3|Agrarian|ProfessionalArmy
CastleLeague|129|Feudal Systems|Castle League|Maintain a network of autonomous castle commanders.|Castellan|ClanRotation|16|Traditional|Military|3|Agrarian|ProfessionalArmy
BaronialRepublic|130|Feudal Systems|Baronial Republic|Negotiate charters with powerful territorial barons.|First Baron|Patricians|16|Traditional|Military|3|Agrarian|ProfessionalArmy
TributeEmpire|131|Feudal Systems|Tribute Empire|Extract negotiated tribute while managing tributary independence.|Tribute Emperor|Hereditary|0|Traditional|Military|3|Agrarian|ProfessionalArmy
LandedAristocracy|132|Feudal Systems|Landed Aristocracy|Consolidate agricultural estates through mortgages and inheritance.|Lord of Estates|Patricians|16|Traditional|Military|3|Agrarian|ProfessionalArmy
FrontierPrincipality|133|Feudal Systems|Frontier Principality|Reward successful settlers with local titles and development rights.|Frontier Prince|Hereditary|0|Traditional|Military|3|Agrarian|ProfessionalArmy
ImperialMarches|134|Feudal Systems|Imperial Marches|Coordinate semi-independent military provinces against common threats.|Margrave|Hereditary|0|Traditional|Military|3|Agrarian|ProfessionalArmy
VassalConfederation|135|Feudal Systems|Vassal Confederation|Elect a temporary high lord during collective emergencies.|First Vassal|ClanRotation|16|Traditional|Military|3|Agrarian|ProfessionalArmy
Theocracy|136|Religious Governments|Theocracy|Interpret religious mandates while maintaining spiritual authority.||Synod|14|Faith|Balanced|3|CommunalCare|Granaries
ArchivePriesthood|137|Religious Governments|Archive Priesthood|Preserve sacred records that unlock institutional privileges.||Synod|14|Faith|Balanced|3|CommunalCare|Granaries
HospitallerState|138|Religious Governments|Hospitaller State|Establish protected care networks for travellers and wounded citizens.||Synod|14|Faith|Balanced|3|CommunalCare|Granaries
MonasticOrder|139|Religious Governments|Monastic Order|Organise self-sufficient monasteries with specialised disciplines.||Synod|14|Faith|Balanced|3|CommunalCare|Granaries
OracleCouncil|140|Religious Governments|Oracle Council|Interpret uncertain predictions and commit to contingency plans.||Synod|14|Faith|Balanced|3|CommunalCare|Granaries
PilgrimLeague|141|Religious Governments|Pilgrim League|Establish pilgrimage routes, hospitality sites and seasonal gatherings.||Synod|14|Faith|Balanced|3|CommunalCare|Granaries
ReformSynod|142|Religious Governments|Reform Synod|Debate institutional reforms while managing doctrinal divisions.||Synod|14|Faith|Balanced|3|CommunalCare|Granaries
SacredDynasty|143|Religious Governments|Sacred Dynasty|Confirm royal succession through ceremonial recognition.||Synod|14|Faith|Balanced|3|CommunalCare|Granaries
ShrineFederation|144|Religious Governments|Shrine Federation|Maintain independent shrines competing for patronage.||Synod|14|Faith|Balanced|3|CommunalCare|Granaries
TempleCity|145|Religious Governments|Temple City|Develop a central ceremonial complex through collective labour.||Synod|14|Faith|Balanced|3|CommunalCare|Granaries
PapalRepublic|146|Religious Governments|Papal Republic|Convene an electoral conclave among senior religious officials.|Pontiff|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
MissionaryOrder|147|Religious Governments|Missionary Order|Establish voluntary cultural missions in consenting foreign settlements.|Mission Superior|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
AsceticCommonwealth|148|Religious Governments|Ascetic Commonwealth|Adopt voluntary restrictions in exchange for communal achievements.|First Ascetic|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
MonasticFederation|149|Religious Governments|Monastic Federation|Coordinate multiple orders with competing interpretations of service.|Abbot General|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
HolySee|150|Religious Governments|Holy See|Mediate disputes between other nations through recognised moral authority.|Holy Father|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
CathedralState|151|Religious Governments|Cathedral State|Construct multigenerational ceremonial monuments funded through patronage.|Cathedral Dean|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
MysticalFellowship|152|Religious Governments|Mystical Fellowship|Develop philosophical traditions through contemplative retreats.|Mystic Guide|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
ClericalRepublic|153|Religious Governments|Clerical Republic|Balance elected representatives against senior spiritual officials.|Clerical President|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
PropheticMovement|154|Religious Governments|Prophetic Movement|Pursue publicly declared predictions and respond to unfulfilled expectations.|Prophet|Appointment|0|Faith|Balanced|3|CommunalCare|Granaries
SacredCouncil|155|Religious Governments|Sacred Council|Reach agreement through representatives of several religious communities.|High Elder|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
CovenantSociety|156|Religious Governments|Covenant Society|Establish binding communal promises with periodically renewed commitments.|Covenant Speaker|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
TempleGuardians|157|Religious Governments|Temple Guardians|Protect sacred sites and rescue endangered cultural artefacts.|Temple Captain|Officers|14|Faith|Balanced|3|CommunalCare|Granaries
ReligiousCommonwealth|158|Religious Governments|Religious Commonwealth|Establish voluntary community service and shared charitable institutions.|First Minister|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
WanderingMission|159|Religious Governments|Wandering Mission|Operate a mobile spiritual leadership visiting settlements.|Travelling Preacher|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
CultOfPersonality|160|Religious Governments|Cult of Personality|Build a personality-centred movement dependent on leader reputation.|Exalted One|Appointment|0|Faith|Balanced|3|CommunalCare|Granaries
ApocalypticFellowship|161|Religious Governments|Apocalyptic Fellowship|Prepare emergency resources around predicted national catastrophes.|Last Prophet|Appointment|0|Faith|Balanced|3|CommunalCare|Granaries
AstralPriesthood|162|Religious Governments|Astral Priesthood|Organise ceremonial calendars around observed celestial events.|High Astrologer|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
NatureFaith|163|Religious Governments|Nature Faith|Protect culturally significant ecosystems through seasonal obligations.|Grove Speaker|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
AncestorVenerationState|164|Religious Governments|Ancestor Veneration State|Maintain memorial traditions tied to real national family histories.|Keeper of Ancestors|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
InterfaithRepublic|165|Religious Governments|Interfaith Republic|Negotiate shared institutions between multiple belief communities.|Interfaith Convenor|Synod|14|Faith|Balanced|3|CommunalCare|Granaries
ArcherBrotherhood|166|Military Governments|Archer Brotherhood|Establish professional archery schools and compete in marksmanship trials.||Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
BorderLegion|167|Military Governments|Border Legion|Rotate experienced companies between threatened border sectors.||Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
FortressCommand|168|Military Governments|Fortress Command|Establish defensive zones whose readiness depends on integrated fortifications.||Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
KnightlyOrder|169|Military Governments|Knightly Order|Assign vows and specialised duties to individual knightly companies.||Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
MercenaryCompany|170|Military Governments|Mercenary Company|Accept military contracts and negotiate service payment.||Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
PeoplesMilitia|171|Military Governments|People's Militia|Convert local civilian groups into temporary defensive companies.||Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
RoyalGuard|172|Military Governments|Royal Guard|Develop elite protection units around designated national figures.||Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
SiegeGuild|173|Military Governments|Siege Guild|Design specialised siege projects and certify siege engineers.||Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
Stratocracy|174|Military Governments|Stratocracy|Grant political influence according to military service and rank.||Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
RangerCompact|175|Military Governments|Ranger Compact|Maintain dispersed patrol territories and intelligence networks.||Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
MilitaryAcademy|176|Military Governments|Military Academy|Develop officer classes through practical training and field examinations.|Commandant|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
ExpeditionaryForce|177|Military Governments|Expeditionary Force|Organise long-distance military campaigns with staged logistics.|Expedition Commander|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
VeteranRepublic|178|Military Governments|Veteran Republic|Establish veteran settlements and allocate political privileges for completed service.|Veterans' Marshal|PopularVote|9|Military|Military|3|ProfessionalArmy|Surveyors
WarriorFederation|179|Military Governments|Warrior Federation|Compete for leadership through inter-company military exercises.|War Speaker|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
CavalryDominion|180|Military Governments|Cavalry Dominion|Maintain breeding programmes, remount reserves and mounted traditions.|Master of Horse|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
ArtilleryDirectorate|181|Military Governments|Artillery Directorate|Develop specialised artillery crews and coordinated battery deployments.|Master Gunner|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
DefensiveCoalition|182|Military Governments|Defensive Coalition|Build shared regional defence plans with allied nations.|Defence Chair|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
MilitaryIndustrialState|183|Military Governments|Military Industrial State|Coordinate weapons production contracts with mobilisation objectives.|Chief of Ordnance|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
ProfessionalArmyRepublic|184|Military Governments|Professional Army Republic|Manage career advancement, military salaries and pension commitments.|General of the Army|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
GuerrillaCouncil|185|Military Governments|Guerrilla Council|Establish abstract local resistance networks when territory is occupied.|Resistance Commander|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
NavalMilitaryState|186|Military Governments|Naval Military State|Allocate political responsibility according to fleet command.|Fleet Admiral|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
StrategicCommand|187|Military Governments|Strategic Command|Develop conditional contingency plans for multiple theatres of war.|Chief Strategist|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
HonourGuardConfederacy|188|Military Governments|Honour Guard Confederacy|Assign ceremonial honours that carry real military obligations.|Guard Commander|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
PeacekeepingDirectorate|189|Military Governments|Peacekeeping Directorate|Conduct agreed interventions and maintain international peacekeeping mandates.|Peacekeeping Marshal|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
LastStandRepublic|190|Military Governments|Last Stand Republic|Prepare layered evacuation and defence plans for existential threats.|Defence Captain|Officers|14|Military|Military|3|ProfessionalArmy|Surveyors
ArchitectsGuild|191|Corporate Governments|Architects' Guild|Design settlement masterplans and compete for architectural commissions.||CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
CarBrand|192|Corporate Governments|Car Brand|Develop vehicle generations and secure civilian and military contracts.||CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
ClothingStore|193|Corporate Governments|Clothing Store|Design seasonal collections using physically available textiles.||CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
MerchantRepublic|194|Corporate Governments|Merchant Republic|Competing merchant families finance expeditions and influence legislation.||CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
SoftwareCooperative|195|Corporate Governments|Software Cooperative|Develop modular administrative programmes with compatibility and maintenance costs.||CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
MultinationalCorporation|196|Corporate Governments|Multinational Corporation|Establish international subsidiaries with separate balance sheets.|Global Chief Executive|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
TechnologyCorporation|197|Corporate Governments|Technology Corporation|Manage product development roadmaps and successive product generations.|Technology Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
RetailEmpire|198|Corporate Governments|Retail Empire|Optimise shop placement, inventory turnover and customer satisfaction.|Retail President|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
SupermarketChain|199|Corporate Governments|Supermarket Chain|Coordinate perishable stock between regional distribution centres.|Supermarket Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
FurnitureCompany|200|Corporate Governments|Furniture Company|Manufacture configurable household furnishings using available materials.|Chief Designer|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
HotelCorporation|201|Corporate Governments|Hotel Corporation|Establish accommodation networks and attract international visitors.|Hotel President|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
ElectronicsManufacturer|202|Corporate Governments|Electronics Manufacturer|Develop increasingly sophisticated consumer devices.|Electronics Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
ToyCompany|203|Corporate Governments|Toy Company|Create product collections tied to household demographics and seasonal demand.|Master Toymaker|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
PublishingCompany|204|Corporate Governments|Publishing Company|Commission original books and establish educational distribution networks.|Publisher|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
AgriculturalCorporation|205|Corporate Governments|Agricultural Corporation|Negotiate cultivation contracts across privately managed farms.|Agriculture Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
PharmaceuticalCorporation|206|Corporate Governments|Pharmaceutical Corporation|Fund abstract healthcare innovation, regulate production quality and improve treatment access.|Pharmaceutical Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
CosmeticsCompany|207|Corporate Governments|Cosmetics Company|Develop consumer brands with ingredient sourcing and cultural preferences.|Brand President|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
TelecommunicationsCompany|208|Corporate Governments|Telecommunications Company|Expand communication coverage and manage access subscriptions.|Network Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
InsuranceCorporation|209|Corporate Governments|Insurance Corporation|Underwrite economic risks and fulfil claims following actual disasters.|Chief Underwriter|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
RealEstateCompany|210|Corporate Governments|Real Estate Company|Develop residential estates and respond to changing housing demand.|Property Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
ConstructionConglomerate|211|Corporate Governments|Construction Conglomerate|Manage competing construction divisions and large development contracts.|Building Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
SpaceCorporation|212|Corporate Governments|Space Corporation|Finance commercial launch projects and establish orbital service agreements.|Launch Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
EntertainmentConglomerate|213|Corporate Governments|Entertainment Conglomerate|Coordinate multiple entertainment divisions through shared intellectual properties.|Entertainment President|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
SportswearCompany|214|Corporate Governments|Sportswear Company|Sponsor athletes and develop equipment through competition feedback.|Sportswear Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
LuxuryGoodsCompany|215|Corporate Governments|Luxury Goods Company|Establish prestigious products with controlled availability.|House Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
FarmingEquipmentCompany|216|Corporate Governments|Farming Equipment Company|Design machinery according to specific agricultural challenges.|Machinery President|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
RestaurantFranchise|217|Corporate Governments|Restaurant Franchise|Grant regional operators rights to reproduce approved restaurant formats.|Franchise Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
AuctionCorporation|218|Corporate Governments|Auction Corporation|Establish recurring commercial auctions for scarce production assets.|Chief Auctioneer|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
ConsultingCompany|219|Corporate Governments|Consulting Company|Resolve organisational problems through time-limited advisory contracts.|Managing Consultant|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
RecruitmentAgency|220|Corporate Governments|Recruitment Agency|Match available citizens with vacancies through commissioned placements.|Recruitment Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
SecurityCompany|221|Corporate Governments|Security Company|Negotiate settlement protection contracts and assign guards.|Security Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
AerospaceManufacturer|222|Corporate Governments|Aerospace Manufacturer|Coordinate specialised component production for aircraft programmes.|Aerospace President|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
ShippingCorporation|223|Corporate Governments|Shipping Corporation|Manage commercial shipping schedules and cargo contracts.|Shipping Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
AnimationStudio|224|Corporate Governments|Animation Studio|Produce original animated projects through competing creative departments.|Studio Director|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
CorporateConglomerate|225|Corporate Governments|Corporate Conglomerate|Acquire and coordinate subsidiaries while managing integration costs.|Group President|CorporateBoard|15|Business|Commerce|2|TradeNetwork|Artisans
BankingHouse|226|Financial Institutions|Banking House|Provide development loans and balance deposits against outstanding credit.||Patricians|16|Business|Commerce|4|TradeNetwork|Granaries
AuctionExchange|227|Financial Institutions|Auction Exchange|Establish price discovery through competitive bidding for goods.||Patricians|16|Business|Commerce|4|TradeNetwork|Granaries
CentralBank|228|Financial Institutions|Central Bank|Manage monetary stability using an abstract simulation of currency issuance.|Bank Governor|Appointment|0|Business|Commerce|4|TradeNetwork|Granaries
InvestmentFund|229|Financial Institutions|Investment Fund|Allocate capital among domestic enterprises and infrastructure.|Fund Manager|Patricians|16|Business|Commerce|4|TradeNetwork|Granaries
CooperativeBank|230|Financial Institutions|Cooperative Bank|Members collectively vote on regional credit distribution.|Cooperative Treasurer|GuildBallot|9|Business|Commerce|4|TradeNetwork|Granaries
InsuranceMutual|231|Financial Institutions|Insurance Mutual|Pool contributions to recover from actual household and settlement losses.|Mutual Chair|GuildBallot|9|Business|Commerce|4|TradeNetwork|Granaries
MerchantBank|232|Financial Institutions|Merchant Bank|Finance international expeditions against expected commercial returns.|Senior Banker|Patricians|16|Business|Commerce|4|TradeNetwork|Granaries
DevelopmentBank|233|Financial Institutions|Development Bank|Issue infrastructure loans tied to public development milestones.|Development Governor|Patricians|16|Business|Commerce|4|TradeNetwork|Granaries
StockExchange|234|Financial Institutions|Stock Exchange|Operate simulated company valuations responding to production and confidence.|Exchange President|Patricians|16|Business|Commerce|4|TradeNetwork|Granaries
TreasuryRepublic|235|Financial Institutions|Treasury Republic|Manage long-term public debt and national repayment commitments.|Treasurer-General|PopularVote|9|Business|Commerce|4|TradeNetwork|Granaries
CreditUnion|236|Financial Institutions|Credit Union|Establish local savings groups supporting household development.|Credit Union Chair|GuildBallot|9|Business|Commerce|4|TradeNetwork|Granaries
VentureCapitalState|237|Financial Institutions|Venture Capital State|Fund risky inventions and retain ownership of successful innovations.|Chief Investor|Patricians|16|Business|Commerce|4|TradeNetwork|Granaries
SovereignWealthFund|238|Financial Institutions|Sovereign Wealth Fund|Invest accumulated national surpluses into long-term productive assets.|Investment Steward|Patricians|16|Business|Commerce|4|TradeNetwork|Granaries
PensionCommonwealth|239|Financial Institutions|Pension Commonwealth|Maintain retirement funds across generations of working citizens.|Pensions Trustee|Patricians|16|Business|Commerce|4|TradeNetwork|Granaries
CommodityExchange|240|Financial Institutions|Commodity Exchange|Negotiate future delivery agreements for physical resources.|Exchange Broker|Patricians|16|Business|Commerce|4|TradeNetwork|Granaries
ResearchCollective|241|Scientific Institutions|Research Collective|Allocate scholars between competing collaborative research projects.||FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
AcademyOfEngineers|242|Scientific Institutions|Academy of Engineers|Certify engineering projects through increasingly difficult practical challenges.||FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
AstronomersCircle|243|Scientific Institutions|Astronomers' Circle|Establish observatories and complete long-term celestial observation campaigns.||FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
BotanicalSociety|244|Scientific Institutions|Botanical Society|Catalogue regional plant diversity and establish conservation gardens.||FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
CartographersGuild|245|Scientific Institutions|Cartographers' Guild|Commission map surveys and exchange verified geographic knowledge.||FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
InventorsUnion|246|Scientific Institutions|Inventors' Union|Develop prototypes and decide which inventions receive production licences.||FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
Technocracy|247|Scientific Institutions|Technocracy|Appoint experts according to demonstrated technical competence.||FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
PhysicsInstitute|248|Scientific Institutions|Physics Institute|Conduct abstract fundamental research through limited observation facilities.|Chief Physicist|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
ArchaeologicalSociety|249|Scientific Institutions|Archaeological Society|Discover and reconstruct historical sites from campaign ruins.|Chief Archaeologist|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
GeologicalInstitute|250|Scientific Institutions|Geological Institute|Survey terrain and establish documented geological resource maps.|Chief Geologist|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
MeteorologicalBureau|251|Scientific Institutions|Meteorological Bureau|Establish local weather observations and forecast seasonal risks.|Chief Forecaster|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
OceanographicInstitute|252|Scientific Institutions|Oceanographic Institute|Map marine environments and plan coastal research expeditions.|Chief Oceanographer|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
MathematicalAcademy|253|Scientific Institutions|Mathematical Academy|Complete theoretical research challenges that unlock planning capabilities.|Professor of Mathematics|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
RoboticsInstitute|254|Scientific Institutions|Robotics Institute|Develop automation prototypes and certify their reliability.|Chief Roboticist|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
EnvironmentalInstitute|255|Scientific Institutions|Environmental Institute|Establish long-term monitoring of pollution and ecosystem health.|Chief Ecologist|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
MaterialsLaboratory|256|Scientific Institutions|Materials Laboratory|Evaluate alternative construction materials through abstract durability testing.|Laboratory Director|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
AgriculturalResearchInstitute|257|Scientific Institutions|Agricultural Research Institute|Conduct controlled field trials comparing crop performance.|Agronomy Director|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
WildlifeResearchSociety|258|Scientific Institutions|Wildlife Research Society|Establish observation programmes and track non-invasive wildlife records.|Principal Naturalist|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
MyrmecologicalSociety|259|Scientific Institutions|Myrmecological Society|Discover, document and protect simulated ant colonies.|Chief Myrmecologist|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
ArchaeologicalExpedition|260|Scientific Institutions|Archaeological Expedition|Organise mobile field teams recovering valuable historical artefacts.|Expedition Curator|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
LinguisticAcademy|261|Scientific Institutions|Linguistic Academy|Document languages and develop translation support for foreign relations.|Chief Linguist|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
PhilosophyInstitute|262|Scientific Institutions|Philosophy Institute|Develop competing philosophical schools influencing public institutions.|First Philosopher|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
ScientificExpeditionaryState|263|Scientific Institutions|Scientific Expeditionary State|Organise research missions into previously unexplored regions.|Expedition Director|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
InnovationRepublic|264|Scientific Institutions|Innovation Republic|Establish open challenges rewarding citizen-generated inventions.|Innovation Minister|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
ExperimentalMethodSociety|265|Scientific Institutions|Experimental Method Society|Require independent replication before adopting major discoveries.|Research Convenor|FacultyBallot|12|Science|Balanced|4|Surveyors|Artisans
Meritocracy|266|Educational Institutions|Examination State|Select government officials through national competency examinations.||FacultyBallot|12|Science|Balanced|2|CommunalCare|Surveyors
UniversitySenate|267|Educational Institutions|University Senate|Balance faculty representation and competing academic departments.||FacultyBallot|12|Science|Balanced|2|CommunalCare|Surveyors
PublicSchoolDistrict|268|Educational Institutions|Public School District|Establish school catchments and track educational access.|School Superintendent|FacultyBallot|12|Science|Balanced|2|CommunalCare|Surveyors
PrivateAcademy|269|Educational Institutions|Private Academy|Attract students through prestige and scholarship programmes.|Academy Principal|FacultyBallot|12|Science|Balanced|2|CommunalCare|Surveyors
BoardingSchool|270|Educational Institutions|Boarding School|Manage residential education, student welfare and alumni networks.|Headmaster|FacultyBallot|12|Science|Balanced|2|CommunalCare|Surveyors
VocationalCollege|271|Educational Institutions|Vocational College|Train workers directly for available national occupations.|College Principal|FacultyBallot|12|Science|Balanced|2|CommunalCare|Surveyors
MilitaryBoardingAcademy|272|Educational Institutions|Military Boarding Academy|Develop cadets through education and leadership exercises.|Academy Commandant|Officers|14|Science|Balanced|2|CommunalCare|Surveyors
OpenUniversity|273|Educational Institutions|Open University|Distribute adult learning across settlements through flexible courses.|University Chancellor|FacultyBallot|12|Science|Balanced|2|CommunalCare|Surveyors
ApprenticeshipGuild|274|Educational Institutions|Apprenticeship Guild|Pair experienced workers with apprentices who inherit professional knowledge.|Master Apprentice|GuildBallot|9|Science|Balanced|2|CommunalCare|Surveyors
LibraryCommonwealth|275|Educational Institutions|Library Commonwealth|Build connected libraries and distribute accumulated national knowledge.|Chief Librarian|FacultyBallot|12|Science|Balanced|2|CommunalCare|Surveyors
TeachersFederation|276|Educational Institutions|Teachers' Federation|Assign travelling teachers to districts with educational shortages.|Teachers' Chair|GuildBallot|9|Science|Balanced|2|CommunalCare|Surveyors
InternationalUniversity|277|Educational Institutions|International University|Host foreign scholars through negotiated academic exchanges.|University Rector|FacultyBallot|12|Science|Balanced|2|CommunalCare|Surveyors
ScholarshipFoundation|278|Educational Institutions|Scholarship Foundation|Fund talented citizens from disadvantaged households.|Scholarship Trustee|FacultyBallot|12|Science|Balanced|2|CommunalCare|Surveyors
StudentRepublic|279|Educational Institutions|Student Republic|Student organisations compete to influence educational priorities.|Student President|PopularVote|9|Science|Balanced|2|CommunalCare|Surveyors
LifelongLearningSociety|280|Educational Institutions|Lifelong Learning Society|Support citizens changing professions throughout their lives.|Education Convenor|FacultyBallot|12|Science|Balanced|2|CommunalCare|Surveyors
MedicalCollege|281|Healthcare Organisations|Medical College|Train physicians through supervised abstract clinical education.||FacultyBallot|12|Science|Balanced|2|CommunalCare|Granaries
HospitalNetwork|282|Healthcare Organisations|Hospital Network|Coordinate patient referrals between specialised treatment facilities.|Chief Physician|FacultyBallot|12|Science|Balanced|2|CommunalCare|Granaries
PublicHealthAuthority|283|Healthcare Organisations|Public Health Authority|Allocate preventative healthcare services according to regional needs.|Health Commissioner|FacultyBallot|12|Science|Balanced|2|CommunalCare|Granaries
EmergencyResponseService|284|Healthcare Organisations|Emergency Response Service|Dispatch rescue teams to actual accidents and disasters.|Incident Commander|Appointment|0|Science|Balanced|2|CommunalCare|Granaries
RehabilitationInstitute|285|Healthcare Organisations|Rehabilitation Institute|Help injured citizens return to suitable occupations.|Chief Therapist|FacultyBallot|12|Science|Balanced|2|CommunalCare|Granaries
RuralHealthcareUnion|286|Healthcare Organisations|Rural Healthcare Union|Maintain mobile healthcare coverage across remote settlements.|Rural Health Director|FacultyBallot|12|Science|Balanced|2|CommunalCare|Granaries
VolunteerAmbulanceState|287|Healthcare Organisations|Volunteer Ambulance State|Organise citizen response teams and emergency transport.|Volunteer Captain|PopularVote|9|Science|Balanced|2|CommunalCare|Granaries
VeterinaryCouncil|288|Healthcare Organisations|Veterinary Council|Maintain livestock and wildlife welfare through abstract veterinary services.|Chief Veterinarian|FacultyBallot|12|Science|Balanced|2|CommunalCare|Granaries
MentalWellnessFoundation|289|Healthcare Organisations|Mental Wellness Foundation|Manage community stress, rest opportunities and social support.|Foundation Director|FacultyBallot|12|Science|Balanced|2|CommunalCare|Granaries
UniversalHealthcareRepublic|290|Healthcare Organisations|Universal Healthcare Republic|Negotiate service commitments against staffing and funding constraints.|Health Secretary|PopularVote|9|Science|Balanced|2|CommunalCare|Granaries
AgrarianUnion|291|Agricultural Governments|Agrarian Union|Organise regional planting agreements and shared harvest labour.||GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
OrchardLeague|292|Agricultural Governments|Orchard League|Establish multiyear fruit cultivation and orchard succession plans.||GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
FarmingCommune|293|Agricultural Governments|Farming Commune|Coordinate communal fields and collective storage responsibilities.|Commune Steward|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
PastoralKingdom|294|Agricultural Governments|Pastoral Kingdom|Manage grazing rights and herd movement through seasonal pastures.|Shepherd King|Hereditary|0|Food|Frontier|2|Agrarian|Granaries
GrainRepublic|295|Agricultural Governments|Grain Republic|Establish strategic grain reserves and international grain agreements.|Grain Commissioner|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
RiceFederation|296|Agricultural Governments|Rice Federation|Maintain coordinated irrigation and shared water allocation.|Rice Council Chair|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
VineyardConfederacy|297|Agricultural Governments|Vineyard Confederacy|Develop regional agricultural specialities through harvest quality.|Vineyard Speaker|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
PlantationCouncil|298|Agricultural Governments|Plantation Council|Balance large agricultural estates with worker welfare and local land access.|Plantation Steward|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
BeekeepersCommonwealth|299|Agricultural Governments|Beekeepers' Commonwealth|Maintain pollination coverage and seasonal honey production.|Master Apiarist|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
AgriculturalCooperative|300|Agricultural Governments|Agricultural Cooperative|Pool farm machinery and negotiate shared operating schedules.|Cooperative Manager|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
AgriculturalExportState|301|Agricultural Governments|Agricultural Export State|Fulfil regional export quotas without compromising domestic nutrition.|Export Commissioner|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
PermacultureSociety|302|Agricultural Governments|Permaculture Society|Develop complementary crop ecosystems and sustainable soil management.|Permaculture Steward|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
SeedPreservationUnion|303|Agricultural Governments|Seed Preservation Union|Maintain seed diversity and recover from local crop failures.|Seed Keeper|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
LivestockRepublic|304|Agricultural Governments|Livestock Republic|Organise livestock markets and balance herd sizes against feed supply.|Livestock Chair|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
IrrigationKingdom|305|Agricultural Governments|Irrigation Kingdom|Coordinate canals and water rights across farming districts.|Water King|Hereditary|0|Food|Frontier|2|Agrarian|Granaries
GreenhouseFederation|306|Agricultural Governments|Greenhouse Federation|Develop protected agriculture with material and heating requirements.|Greenhouse Director|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
MountainFarmingLeague|307|Agricultural Governments|Mountain Farming League|Construct terraced fields and maintain slope infrastructure.|Terrace Steward|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
MushroomCultivationGuild|308|Agricultural Governments|Mushroom Cultivation Guild|Establish food production in suitable sheltered facilities.|Master Cultivator|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
OrchardMonastery|309|Agricultural Governments|Orchard Monastery|Preserve specialist cultivation techniques through agricultural apprenticeships.|Orchard Abbot|Synod|14|Food|Frontier|2|Agrarian|Granaries
HarvestFestivalRepublic|310|Agricultural Governments|Harvest Festival Republic|Organise seasonal harvest events linked to genuine production surpluses.|Festival Host|GrowerBallot|9|Food|Frontier|2|Agrarian|Granaries
MiningSyndicate|311|Industrial Governments|Mining Syndicate|Allocate extraction rights across competing mining concessions.||CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
ConstructionFirm|312|Industrial Governments|Construction Firm|Accept development contracts with deadlines, material deliveries and workforce constraints.||CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
EnergyUtility|313|Industrial Governments|Energy Utility|Maintain power generation capacity and prioritise service interruptions.||CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
GlassmakersGuild|314|Industrial Governments|Glassmakers' Guild|Develop specialised glass products for construction and research.||CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
SteelConsortium|315|Industrial Governments|Steel Consortium|Coordinate iron processing and industrial steel contracts.||CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
TimberCompany|316|Industrial Governments|Timber Company|Balance forestry concessions against regrowth and construction demand.||CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
VolcanicEnclave|317|Industrial Governments|Volcanic Enclave|Exploit hazardous geothermal terrain while planning emergency evacuations.||CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
FactoryRepublic|318|Industrial Governments|Factory Republic|Establish production lines with configurable shifts and maintenance schedules.|Works President|CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
IndustrialFederation|319|Industrial Governments|Industrial Federation|Coordinate specialised manufacturing districts through interdependent production chains.|Industrial Chair|CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
ShipbreakingCompany|320|Industrial Governments|Shipbreaking Company|Salvage eligible retired vessels and recover existing materials.|Salvage Director|CorporateBoard|15|Industry|Commerce|3|Artisans|Granaries
ToolmakersCouncil|321|Industrial Governments|Toolmakers' Council|Produce specialist tools matched to national workforce shortages.|Master Toolmaker|CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
CeramicGuild|322|Industrial Governments|Ceramic Guild|Develop kiln production and storage container supply.|Master Potter|CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
TextileFederation|323|Industrial Governments|Textile Federation|Manage seasonal clothing requirements and industrial textile demand.|Textile Commissioner|CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
PaperMillState|324|Industrial Governments|Paper Mill State|Produce administrative materials supporting expanding government institutions.|Chief Papermaker|CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
MachineryWorks|325|Industrial Governments|Machinery Works|Commission specialised production equipment for existing industries.|Works Manager|CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
PrecisionEngineeringGuild|326|Industrial Governments|Precision Engineering Guild|Certify components with demanding performance requirements.|Master Engineer|CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
RecyclingCommonwealth|327|Industrial Governments|Recycling Commonwealth|Recover materials from demolished buildings and discarded goods.|Recycling Steward|CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
IndustrialAutomationState|328|Industrial Governments|Industrial Automation State|Replace selected labour requirements with maintained automation infrastructure.|Automation Director|CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
ArtisanRepublic|329|Industrial Governments|Artisan Republic|Develop master artisans and limited production of exceptional goods.|First Artisan|CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
MegaprojectAuthority|330|Industrial Governments|Megaproject Authority|Coordinate multistage national construction programmes spanning several Ages.|Chief Builder|CraftBallot|13|Industry|Commerce|3|Artisans|Granaries
RailwayCompany|331|Transportation Governments|Railway Company|Develop railway concessions and schedule passenger and freight services.||GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
AirlineAlliance|332|Transportation Governments|Airline Alliance|Establish connecting passenger networks and coordinate international journeys.||GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
CourierCompany|333|Transportation Governments|Courier Company|Fulfil time-sensitive delivery contracts through physical couriers.||GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
TruckingFederation|334|Transportation Governments|Trucking Federation|Manage depot networks and long-distance vehicle delivery routes.|Haulage Commissioner|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
TaxiCooperative|335|Transportation Governments|Taxi Cooperative|Respond to household transport demand with assigned civilian vehicles.|Taxi Chair|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
PublicTransitAuthority|336|Transportation Governments|Public Transit Authority|Establish scheduled routes connecting housing to workplaces.|Transit Commissioner|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
MaritimeFreightCompany|337|Transportation Governments|Maritime Freight Company|Manage containerised cargo capacity and delivery windows.|Freight Director|CorporateBoard|15|Industry|Commerce|3|TradeNetwork|Surveyors
NationalPostalService|338|Transportation Governments|National Postal Service|Deliver correspondence between real households and institutions.|Postmaster General|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
CanalAuthority|339|Transportation Governments|Canal Authority|Develop navigable infrastructure and allocate passage rights.|Canal Commissioner|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
BridgeBuildersUnion|340|Transportation Governments|Bridge Builders' Union|Commission strategic crossings and maintain access agreements.|Chief Bridge Engineer|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
HighwayAuthority|341|Transportation Governments|Highway Authority|Develop road classifications, maintenance and traffic capacity.|Highway Commissioner|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
LogisticsCorporation|342|Transportation Governments|Logistics Corporation|Coordinate multimodal delivery contracts across national supply networks.|Logistics Director|CorporateBoard|15|Industry|Commerce|3|TradeNetwork|Surveyors
AirportAdministration|343|Transportation Governments|Airport Administration|Allocate limited departure and arrival capacity between aircraft.|Airport Director|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
CaravanCompany|344|Transportation Governments|Caravan Company|Organise escorted merchant caravans with scheduled departure requirements.|Caravan Master|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
FerryOperator|345|Transportation Governments|Ferry Operator|Run repeated civilian crossings between isolated settlements.|Ferry Captain|CrewBallot|11|Industry|Commerce|3|TradeNetwork|Surveyors
RailwayEngineeringGuild|346|Transportation Governments|Railway Engineering Guild|Design rail infrastructure that responds to geographical constraints.|Rail Engineer|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
BicycleCourierRepublic|347|Transportation Governments|Bicycle Courier Republic|Establish low-cost short-distance urban delivery networks.|Lead Courier|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
FreightBrokerage|348|Transportation Governments|Freight Brokerage|Match available carriers to outstanding commercial loads.|Freight Broker|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
InternationalTransportUnion|349|Transportation Governments|International Transport Union|Negotiate shared transport corridors with foreign governments.|Transport Commissioner|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
SpaceTransitAuthority|350|Transportation Governments|Space Transit Authority|Develop long-distance launch and landing schedules for future transportation.|Orbital Dispatcher|GuildBallot|9|Industry|Commerce|3|TradeNetwork|Surveyors
BaseballFranchise|351|Sports Organisations|Baseball Franchise|Develop batting orders, pitching rotations and a competitive league season.||TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
BasketballClub|352|Sports Organisations|Basketball Club|Manage a starting five, substitutions and coordinated tactical plays.||TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
BoxingGym|353|Sports Organisations|Boxing Gym|Train individual fighters and negotiate progressively prestigious bouts.||TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
ChessFederation|354|Sports Organisations|Chess Federation|Develop ranked competitors through tactical and positional tournaments.||TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
CricketBoard|355|Sports Organisations|Cricket Board|Manage touring schedules, player fatigue and multi-stage competitions.||TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
CyclingFederation|356|Sports Organisations|Cycling Federation|Organise stage races with specialist riders and team support.||TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
FootballClub|357|Sports Organisations|Football Club|Develop youth academies, transfer players, manage tactics and supporter confidence.||TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
IceHockeyClub|358|Sports Organisations|Ice Hockey Club|Manage line rotations, physical endurance and seasonal competition.||TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
MotorsportTeam|359|Sports Organisations|Motorsport Team|Design vehicles, manage drivers and make race-day strategic decisions.||TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
RacingStable|360|Sports Organisations|Racing Stable|Develop competitive animals through training, rest and welfare management.||TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
RugbyUnion|361|Sports Organisations|Rugby Union|Train coordinated forward and backline units with distinct responsibilities.||TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
WrestlingLeague|362|Sports Organisations|Wrestling League|Organise rivalries, championship lineages and audience-driven performances.||TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
BoulderingGym|363|Sports Organisations|Bouldering Gym|Set climbing problems, grade routes, train climbers and host competitions.|Head Setter|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
SportClimbingFederation|364|Sports Organisations|Sport Climbing Federation|Develop endurance, technical climbing and competitive qualification pathways.|Climbing Commissioner|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
AthleticsFederation|365|Sports Organisations|Athletics Federation|Train competing athletes across distinct track and field disciplines.|Athletics President|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
SwimmingFederation|366|Sports Organisations|Swimming Federation|Develop training facilities, relay teams and qualification standards.|Chief Swim Coach|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
TennisAcademy|367|Sports Organisations|Tennis Academy|Manage individual professional careers and tournament calendars.|Academy Coach|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
BadmintonClub|368|Sports Organisations|Badminton Club|Develop singles and doubles partnerships around complementary player abilities.|Club Captain|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
VolleyballClub|369|Sports Organisations|Volleyball Club|Manage rotational formations, specialist positions and team chemistry.|Volleyball President|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
TableTennisAssociation|370|Sports Organisations|Table Tennis Association|Develop playstyle matchups through technical training.|Association Chair|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
GymnasticsFederation|371|Sports Organisations|Gymnastics Federation|Design routines balancing technical difficulty and execution quality.|Gymnastics Director|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
MartialArtsAcademy|372|Sports Organisations|Martial Arts Academy|Develop martial schools, instructors and graded examinations.|Grandmaster|Champion|6|Competitive|Military|2|ProfessionalArmy|CommunalCare
WeightliftingFederation|373|Sports Organisations|Weightlifting Federation|Manage weight categories, personal records and recovery periods.|Lifting Commissioner|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
MarathonOrganisation|374|Sports Organisations|Marathon Organisation|Design race routes and manage endurance event logistics.|Race Director|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
SurfingAssociation|375|Sports Organisations|Surfing Association|Select competition locations according to coastal conditions.|Chief Surfer|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
SkiResort|376|Sports Organisations|Ski Resort|Develop seasonal facilities, route difficulty and visitor capacity.|Resort Director|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
SkateboardingCulture|377|Sports Organisations|Skateboarding Culture|Design public parks and organise creative performance competitions.|Skate Captain|Champion|6|Competitive|Military|2|ProfessionalArmy|CommunalCare
GolfClub|378|Sports Organisations|Golf Club|Construct courses shaped by terrain and host prestigious tournaments.|Club Chair|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
ArcheryFederation|379|Sports Organisations|Archery Federation|Run competition circuits and equipment standardisation.|Master Archer|Champion|6|Competitive|Military|2|ProfessionalArmy|CommunalCare
MultiSportCommittee|380|Sports Organisations|Multi-Sport Committee|Qualify national athletes across multiple sporting disciplines.|Committee President|TeamBoard|11|Competitive|Military|2|ProfessionalArmy|CommunalCare
EsportOrganization|381|Esports and Gaming|Esport Organization|Manage competitive rosters, coaching, scrims, sponsorships and international tournaments.||TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
GameStudio|382|Esports and Gaming|Game Studio|Develop original games through design, development, testing and release cycles.||TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
EsportsAcademy|383|Esports and Gaming|Esports Academy|Identify young competitive talent and promote players into professional teams.|Academy Manager|TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
StreamingGuild|384|Esports and Gaming|Streaming Guild|Coordinate individual creators, audience overlap and collaborative broadcasts.|Stream Coordinator|TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
SpeedrunningCommunity|385|Esports and Gaming|Speedrunning Community|Complete campaigns and production challenges under timed conditions.|Record Holder|Champion|6|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
CompetitiveGamingLeague|386|Esports and Gaming|Competitive Gaming League|Establish league divisions, promotion and relegation systems.|League Commissioner|TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
StrategyGamingClub|387|Esports and Gaming|Strategy Gaming Club|Analyse simulated strategic challenges and develop specialised doctrines.|Club Strategist|TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
ArcadeNation|388|Esports and Gaming|Arcade Nation|Build entertainment venues and manage competing attractions.|Arcade Champion|Champion|6|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
GamingHardwareCompany|389|Esports and Gaming|Gaming Hardware Company|Develop hardware generations with performance and production tradeoffs.|Hardware Director|CorporateBoard|15|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
GamePublisher|390|Esports and Gaming|Game Publisher|Finance independent developers and negotiate release contracts.|Executive Producer|CorporateBoard|15|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
IndieGameCollective|391|Esports and Gaming|Indie Game Collective|Coordinate small creative teams under limited development budgets.|Creative Lead|TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
VirtualRealityFederation|392|Esports and Gaming|Virtual Reality Federation|Develop immersive training facilities and virtual competitions.|Virtual Commissioner|TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
TabletopGamingSociety|393|Esports and Gaming|Tabletop Gaming Society|Create original rulesets and organise community campaigns.|Game Master|TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
TournamentOrganiser|394|Esports and Gaming|Tournament Organiser|Host national and international brackets with qualification requirements.|Tournament Director|TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
ProfessionalCoachingNetwork|395|Esports and Gaming|Professional Coaching Network|Assign specialist coaches to improve competitive performance.|Head Coach|TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
GamingConvention|396|Esports and Gaming|Gaming Convention|Organise seasonal exhibitions, announcements and international attendance.|Convention Chair|TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
GamePreservationSociety|397|Esports and Gaming|Game Preservation Society|Recover and archive original historical games created by the simulation.|Chief Archivist|TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
SandboxBuildersUnion|398|Esports and Gaming|Sandbox Builders' Union|Conduct community-designed construction challenges.|Chief Builder|TeamBoard|11|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
ModdingCommunity|399|Esports and Gaming|Modding Community|Develop optional national rule variations through community contributions.|Maintainer|GuildBallot|9|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
RankedLadderRepublic|400|Esports and Gaming|Ranked Ladder Republic|Allocate prestige through skill ratings and seasonal competitive resets.|Top Seed|Champion|6|Competitive|Commerce|3|TradeNetwork|ProfessionalArmy
FashionHouse|401|Arts and Entertainment|Fashion House|Design collections and influence regional clothing preferences.||CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
FilmStudio|402|Arts and Entertainment|Film Studio|Produce original films using actors, crews, sets and shooting schedules.||CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
MuseumTrust|403|Arts and Entertainment|Museum Trust|Acquire legitimate historical collections and organise exhibitions.||CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
MusicConservatory|404|Arts and Entertainment|Music Conservatory|Educate performers and develop original national musical traditions.||CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
TheatreRepublic|405|Arts and Entertainment|Theatre Republic|Commission plays, stage performances and respond to audience reception.||CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
WritersRepublic|406|Arts and Entertainment|Writers' Republic|Patronise authors and establish literary movements.||CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
TravellingCircus|407|Arts and Entertainment|Travelling Circus|Move attractions between settlements and build international reputation.|Ringmaster|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
OperaHouse|408|Arts and Entertainment|Opera House|Coordinate large performance productions with specialist workers.|Opera Director|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
ArtistCommune|409|Arts and Entertainment|Artist Commune|Allocate studios and support emerging artistic movements.|First Artist|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
DanceAcademy|410|Arts and Entertainment|Dance Academy|Train performance groups and develop regional dance traditions.|Dance Principal|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
AnimationCollective|411|Arts and Entertainment|Animation Collective|Develop original animated productions through collaborative creative pipelines.|Lead Animator|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
PhotographySociety|412|Arts and Entertainment|Photography Society|Document actual national milestones through simulated photographic collections.|Chief Photographer|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
ArchitecturalMovement|413|Arts and Entertainment|Architectural Movement|Develop visual design standards across entire settlements.|Chief Architect|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
SculptureGuild|414|Arts and Entertainment|Sculpture Guild|Produce public monuments based on real national figures and events.|Master Sculptor|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
NationalOrchestra|415|Arts and Entertainment|National Orchestra|Manage performers, rehearsal schedules and original concert programmes.|Conductor|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
ComedyClub|416|Arts and Entertainment|Comedy Club|Respond to national events through original satire and public performances.|Master of Ceremonies|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
FestivalFederation|417|Arts and Entertainment|Festival Federation|Organise rotating cultural festivals between settlements.|Festival Director|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
TalentAgency|418|Arts and Entertainment|Talent Agency|Discover performers and match them with appropriate productions.|Talent Manager|CorporateBoard|15|Arts|Balanced|2|Artisans|CommunalCare
CulturalHeritageFoundation|419|Arts and Entertainment|Cultural Heritage Foundation|Preserve historic buildings through renovation and public funding.|Heritage Director|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
StreetArtRepublic|420|Arts and Entertainment|Street Art Republic|Establish public art districts responding to citizen participation.|Lead Muralist|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
CreativeAdvertisingAgency|421|Arts and Entertainment|Creative Advertising Agency|Develop promotional campaigns for real national industries.|Creative Director|CorporateBoard|15|Arts|Balanced|2|Artisans|CommunalCare
PuppeteersGuild|422|Arts and Entertainment|Puppeteers' Guild|Produce travelling educational shows for geographically isolated communities.|Master Puppeteer|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
StorytellingLeague|423|Arts and Entertainment|Storytelling League|Develop collective fictional narratives shaped by national history.|First Storyteller|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
ThemeParkCorporation|424|Arts and Entertainment|Theme Park Corporation|Build attractions and manage visitor queues and entertainment demand.|Park Director|CorporateBoard|15|Arts|Balanced|2|Artisans|CommunalCare
CulturalExportState|425|Arts and Entertainment|Cultural Export State|Negotiate international distribution of original cultural works.|Cultural Envoy|CraftBallot|13|Arts|Balanced|2|Artisans|CommunalCare
NewspaperSyndicate|426|Media Organisations|Newspaper Syndicate|Publish reports about actual campaign events and influence public debate.||GuildBallot|9|Arts|Commerce|3|TradeNetwork|Surveyors
StreamingNetwork|427|Media Organisations|Streaming Network|Manage broadcasting schedules, viewership and creator contracts.||GuildBallot|9|Arts|Commerce|3|TradeNetwork|Surveyors
NationalBroadcaster|428|Media Organisations|National Broadcaster|Allocate public broadcasting time between information and entertainment.|Director General|GuildBallot|9|Arts|Commerce|3|TradeNetwork|Surveyors
RadioRepublic|429|Media Organisations|Radio Republic|Develop regional broadcast coverage through transmission infrastructure.|Chief Presenter|GuildBallot|9|Arts|Commerce|3|TradeNetwork|Surveyors
InvestigativeJournalismGuild|430|Media Organisations|Investigative Journalism Guild|Investigate simulated government controversies through available evidence.|Investigations Editor|GuildBallot|9|Arts|Commerce|3|TradeNetwork|Surveyors
DocumentaryStudio|431|Media Organisations|Documentary Studio|Produce historical accounts of genuine campaign events.|Documentary Director|GuildBallot|9|Arts|Commerce|3|TradeNetwork|Surveyors
NewsAgency|432|Media Organisations|News Agency|Sell verified information to consenting foreign nations.|Editor in Chief|GuildBallot|9|Arts|Commerce|3|TradeNetwork|Surveyors
SocialMediaCompany|433|Media Organisations|Social Media Company|Manage virtual communities and evolving public discussions.|Platform Director|CorporateBoard|15|Arts|Commerce|3|TradeNetwork|Surveyors
PodcastFederation|434|Media Organisations|Podcast Federation|Host conversations between named political and cultural figures.|Podcast Host|GuildBallot|9|Arts|Commerce|3|TradeNetwork|Surveyors
IndependentPressRepublic|435|Media Organisations|Independent Press Republic|Protect editorial independence while sustaining publication finances.|Press President|PopularVote|9|Arts|Commerce|3|TradeNetwork|Surveyors
SportsBroadcastingNetwork|436|Media Organisations|Sports Broadcasting Network|Negotiate event coverage rights and audience subscriptions.|Broadcast Producer|GuildBallot|9|Arts|Commerce|3|TradeNetwork|Surveyors
EducationalBroadcastingUnion|437|Media Organisations|Educational Broadcasting Union|Distribute academic lessons to underserved settlements.|Education Broadcaster|GuildBallot|9|Arts|Commerce|3|TradeNetwork|Surveyors
LocalMediaCooperative|438|Media Organisations|Local Media Cooperative|Establish town-specific reporting priorities and regional representation.|Community Editor|GuildBallot|9|Arts|Commerce|3|TradeNetwork|Surveyors
PublicInformationBureau|439|Media Organisations|Public Information Bureau|Coordinate official information during national emergencies.|Information Commissioner|Appointment|0|Arts|Commerce|3|TradeNetwork|Surveyors
HistoricalChronicleSociety|440|Media Organisations|Historical Chronicle Society|Compile, compare and curate accounts of national history.|Chief Chronicler|GuildBallot|9|Arts|Commerce|3|TradeNetwork|Surveyors
Restaurant|441|Food and Hospitality|Restaurant|Design menus using existing food supplies and respond to customer reviews.||KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
BakersGuild|442|Food and Hospitality|Bakers' Guild|Establish bakery production schedules and regional bread specialities.||KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
CoffeeRoasters|443|Food and Hospitality|Coffee Roasters|Develop sourcing relationships, roasting preferences and café culture.||KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
CulinaryAcademy|444|Food and Hospitality|Culinary Academy|Train chefs and unlock original recipes through ingredient experimentation.||KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
DairyCooperative|445|Food and Hospitality|Dairy Cooperative|Coordinate milk collection, processing and spoilage management.||KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
FisherfolkCouncil|446|Food and Hospitality|Fisherfolk Council|Allocate fishing rights and respond to changing fish populations.||KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
SpiceCompany|447|Food and Hospitality|Spice Company|Establish high-value ingredient routes and culinary trade agreements.||KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
TeaHouse|448|Food and Hospitality|Tea House|Develop social gathering establishments and regional tea preferences.||KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
VineyardRepublic|449|Food and Hospitality|Vineyard Republic|Develop harvest-based product vintages and long-term storage decisions.||KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
FastFoodChain|450|Food and Hospitality|Fast Food Chain|Standardise production for rapid service and consistent supply.|Franchise President|CorporateBoard|15|Food|Commerce|2|Agrarian|TradeNetwork
FineDiningRepublic|451|Food and Hospitality|Fine Dining Republic|Pursue prestigious culinary reviews through complex dishes.|Chef Patron|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
StreetFoodFederation|452|Food and Hospitality|Street Food Federation|Allocate vendor locations according to moving crowds.|Street Food Captain|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
FoodTruckNation|453|Food and Hospitality|Food Truck Nation|Relocate mobile kitchens in response to changing local demand.|Fleet Chef|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
CommunityKitchenSociety|454|Food and Hospitality|Community Kitchen Society|Provide collective meals through shared food contributions.|Community Cook|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
HotelAndRestaurantLeague|455|Food and Hospitality|Hotel and Restaurant League|Coordinate accommodation bookings with visitor food requirements.|Guild Caterer|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
SeafoodRestaurantState|456|Food and Hospitality|Seafood Restaurant State|Design menus according to seasonal marine catches.|Seafood Chef|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
VegetarianCommonwealth|457|Food and Hospitality|Vegetarian Commonwealth|Develop diverse plant-based nutrition supply chains.|Head Gardener|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
ChocolateCompany|458|Food and Hospitality|Chocolate Company|Establish specialist ingredient sourcing and luxury food production.|Master Chocolatier|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
IceCreamFederation|459|Food and Hospitality|Ice Cream Federation|Manage temperature-sensitive products and seasonal customer demand.|Ice Cream Commissioner|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
FoodPreservationGuild|460|Food and Hospitality|Food Preservation Guild|Develop long-term food preservation contracts.|Master Preserver|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
AgriculturalRestaurantCommune|461|Food and Hospitality|Agricultural Restaurant Commune|Operate an integrated farm-to-table production network.|Kitchen Steward|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
CulinaryCompetitionLeague|462|Food and Hospitality|Culinary Competition League|Conduct cooking contests using ingredients sourced from actual inventories.|Champion Chef|Champion|6|Food|Commerce|2|Agrarian|TradeNetwork
InternationalCuisineRepublic|463|Food and Hospitality|International Cuisine Republic|Introduce recipes through cultural exchange agreements.|Culinary Ambassador|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
SoupKitchenCommonwealth|464|Food and Hospitality|Soup Kitchen Commonwealth|Prioritise feeding vulnerable households through donations and relief.|Soup Kitchen Steward|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
NationalCateringCompany|465|Food and Hospitality|National Catering Company|Provision military, civic and ceremonial events through scheduled contracts.|Chief Caterer|KitchenSeniority|11|Food|Commerce|2|Agrarian|TradeNetwork
BanditKingdom|466|Criminal and Outlaw Governments|Bandit Kingdom|Manage outlaw camp loyalty and negotiate abstract territorial protection.||Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
BountyHunters|467|Criminal and Outlaw Governments|Bounty Hunters|Accept lawful simulated contracts to locate wanted fictional campaign figures.||Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
FreebootersLeague|468|Criminal and Outlaw Governments|Freebooters' League|Distribute expedition proceeds between independent crews.||Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
SalvageSyndicate|469|Criminal and Outlaw Governments|Salvage Syndicate|Compete for legitimate recovery rights following destruction.||Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
SmugglerRing|470|Criminal and Outlaw Governments|Smuggler Ring|Manage abstract illicit trade pressure and diplomatic consequences.||Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
ThievesGuild|471|Criminal and Outlaw Governments|Thieves' Guild|Maintain fictional guild influence through abstract underworld assignments.||Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
OutlawConfederacy|472|Criminal and Outlaw Governments|Outlaw Confederacy|Negotiate truces between competing outlaw groups.|Outlaw Chief|Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
BlackMarketRepublic|473|Criminal and Outlaw Governments|Black Market Republic|Balance unofficial markets against national economic stability.|Market Boss|Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
PirateSyndicate|474|Criminal and Outlaw Governments|Pirate Syndicate|Coordinate shared maritime bases and independent fictional crews.|Pirate Admiral|CrewBallot|11|Outlaws|Military|4|Wardens|TradeNetwork
UndergroundArena|475|Criminal and Outlaw Governments|Underground Arena|Organise regulated fictional combat spectacles and championship rivalries.|Arena Champion|Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
RogueTraders|476|Criminal and Outlaw Governments|Rogue Traders|Undertake uncertain commercial expeditions beyond established markets.|Rogue Broker|Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
ExiledBrotherhood|477|Criminal and Outlaw Governments|Exiled Brotherhood|Rebuild a displaced organisation through negotiated pardons and alliances.|Brotherhood Captain|Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
CrimeFamily|478|Criminal and Outlaw Governments|Crime Family|Manage fictional family succession and competing internal loyalties.|Family Head|Hereditary|0|Outlaws|Military|4|Wardens|TradeNetwork
OutcastColony|479|Criminal and Outlaw Governments|Outcast Colony|Integrate displaced citizens with diverse backgrounds.|Outcast Speaker|Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
RenegadeMercenaries|480|Criminal and Outlaw Governments|Renegade Mercenaries|Balance independent military contracts against international recognition.|Company Captain|Officers|14|Outlaws|Military|4|Wardens|TradeNetwork
FenceNetwork|481|Criminal and Outlaw Governments|Fence Network|Operate an abstract disputed-goods economy with restitution opportunities.|Chief Fence|Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
HiddenBazaar|482|Criminal and Outlaw Governments|Hidden Bazaar|Host concealed fictional markets exposed to changing political pressure.|Bazaar Keeper|Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
RebelTraders|483|Criminal and Outlaw Governments|Rebel Traders|Supply politically isolated communities through abstract campaign agreements.|Rebel Broker|Champion|6|Outlaws|Military|4|Wardens|TradeNetwork
DisgracedNobility|484|Criminal and Outlaw Governments|Disgraced Nobility|Restore historical family status through public achievements.|Dispossessed Lord|Hereditary|0|Outlaws|Military|4|Wardens|TradeNetwork
ReformedOutlawRepublic|485|Criminal and Outlaw Governments|Reformed Outlaw Republic|Transition from fictional illicit revenue to legitimate enterprise.|Rehabilitation Chair|PopularVote|9|Outlaws|Military|4|Wardens|TradeNetwork
ShadowCabinet|486|Secret Societies|Shadow Cabinet|Influence competing public institutions through hidden fictional faction support.||Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
IlluminatedCouncil|487|Secret Societies|Illuminated Council|Uncover a generated chain of fictional historical mysteries.|First Illuminant|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
MaskedRepublic|488|Secret Societies|Masked Republic|Separate public leadership titles from private successor identities.|Masked Speaker|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
HiddenLibrary|489|Secret Societies|Hidden Library|Recover concealed knowledge archives from historical campaign sites.|Keeper of Texts|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
SilentBrotherhood|490|Secret Societies|Silent Brotherhood|Coordinate national activity through secret ceremonial agreements.|Silent Master|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
OrderOfTheCompass|491|Secret Societies|Order of the Compass|Complete geographic mysteries through exploration.|Master Navigator|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
VeiledCourt|492|Secret Societies|Veiled Court|Maintain competing public and private diplomatic priorities.|Veiled Regent|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
PhilosophersCircle|493|Secret Societies|Philosophers' Circle|Influence national development through competing ideological manuscripts.|Circle Elder|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
SecretAcademy|494|Secret Societies|Secret Academy|Develop specialist apprentices through concealed fictional examinations.|Hidden Rector|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
AncientOrder|495|Secret Societies|Ancient Order|Recover institutional traditions lost across earlier Ages.|Grand Master|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
SocietyOfWitnesses|496|Secret Societies|Society of Witnesses|Monitor documented events and adjudicate conflicting historical claims.|Chief Witness|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
KeeperOfSeals|497|Secret Societies|Keeper of Seals|Control access to significant historical archives through elected custodians.|High Sealkeeper|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
CouncilOfMasks|498|Secret Societies|Council of Masks|Rotate anonymous public offices and reveal identities after serving terms.|Mask Bearer|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
ForgottenBrotherhood|499|Secret Societies|Forgotten Brotherhood|Reconnect dispersed members through surviving historical records.|Last Initiate|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
SocietyOfTheLastDoor|500|Secret Societies|Society of the Last Door|Pursue a procedurally assembled national mystery with branching resolutions.|Door Warden|Sortition|7|Outlaws|Balanced|4|Surveyors|Wardens
ArcticExpedition|501|Nomadic Governments|Arctic Expedition|Establish temporary research camps with severe seasonal supply requirements.||ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
DesertCaravan|502|Nomadic Governments|Desert Caravan|Coordinate water capacity and movement between trade destinations.||ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
Confederation|503|Nomadic Governments|Frontier Confederation|Move national development priorities along expanding settlement frontiers.||ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
NomadConfederacy|504|Nomadic Governments|Nomad Confederacy|Relocate designated mobile institutions between seasonal camps.||ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
OasisConfederacy|505|Nomadic Governments|Oasis Confederacy|Negotiate temporary access to essential resource locations.||ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
SteppeKhanate|506|Nomadic Governments|Steppe Khanate|Coordinate mounted households, grazing lands and seasonal assembly points.||ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
WanderingKingdom|507|Nomadic Governments|Wandering Kingdom|Relocate the royal court and portable administrative services.|Wandering Monarch|Hereditary|0|Frontier|Frontier|4|Surveyors|Granaries
MigratoryRepublic|508|Nomadic Governments|Migratory Republic|Vote on seasonal relocation between established destinations.|Caravan Speaker|PopularVote|9|Frontier|Frontier|4|Surveyors|Granaries
PastoralConfederacy|509|Nomadic Governments|Pastoral Confederacy|Move livestock through a negotiated grazing circuit.|Herding Chief|ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
TravellingMerchants|510|Nomadic Governments|Travelling Merchants|Operate mobile trading communities without permanent market dependence.|Caravan Merchant|ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
WanderingScholars|511|Nomadic Governments|Wandering Scholars|Exchange educational services for accommodation and supplies.|Travelling Scholar|ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
MobileWorkshopGuild|512|Nomadic Governments|Mobile Workshop Guild|Travel between settlements completing temporary production contracts.|Workshop Master|ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
RefugeeCaravan|513|Nomadic Governments|Refugee Caravan|Find safe destinations while maintaining community cohesion.|Refugee Guide|ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
SeasonalFisherfolk|514|Nomadic Governments|Seasonal Fisherfolk|Move temporary fishing camps according to resource availability.|Seasonal Skipper|ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
PilgrimCaravan|515|Nomadic Governments|Pilgrim Caravan|Visit distant cultural destinations through multistage national journeys.|Pilgrim Guide|ClanRotation|16|Frontier|Frontier|4|Surveyors|Granaries
ShipwrightGuild|516|Maritime Governments|Shipwright Guild|Design ship classes and fulfil negotiated naval construction contracts.||CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
FreePort|517|Maritime Governments|Free Port|Manage harbour access rights and international commercial privileges.||CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
PirateRepublic|518|Maritime Governments|Pirate Republic|Vote on naval expeditions and distribute actual captured resources.||CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
Admiralty|519|Maritime Governments|Admiralty|Establish naval theatres and promote officers through service records.||CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
FloatingCity|520|Maritime Governments|Floating City|Develop mobile maritime administrative facilities where supported.||CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
HanseaticLeague|521|Maritime Governments|Hanseatic League|Establish interconnected merchant ports with shared commercial privileges.||CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
IslandFederation|522|Maritime Governments|Island Federation|Coordinate separate island governments and inter-island representation.||CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
LighthouseCompact|523|Maritime Governments|Lighthouse Compact|Maintain navigation coverage across dangerous coastal routes.||CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
NavalArsenal|524|Maritime Governments|Naval Arsenal|Develop dockyard specialisations and naval construction reserves.||CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
PearlPrincipality|525|Maritime Governments|Pearl Principality|Manage valuable marine resource sites and long-term ecological recovery.||CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
RiverRepublic|526|Maritime Governments|River Republic|Coordinate upstream and downstream transport obligations.||CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
WhalingFleet|527|Maritime Governments|Whaling Fleet|Manage historically themed marine expeditions, conservation pressures and economic transition.||CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
CoastalTradingLeague|528|Maritime Governments|Coastal Trading League|Coordinate scheduled merchant voyages between regional harbours.|Trading Captain|CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
OceanicExplorationState|529|Maritime Governments|Oceanic Exploration State|Commission voyages with discovery objectives and return requirements.|Voyage Leader|CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
MaritimeRescueUnion|530|Maritime Governments|Maritime Rescue Union|Maintain rescue readiness and respond to vessels in distress.|Rescue Captain|CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
HarbourRepublic|531|Maritime Governments|Harbour Republic|Allocate scarce docking capacity between civilian and military ships.|Harbour President|CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
FishingFleetFederation|532|Maritime Governments|Fishing Fleet Federation|Coordinate offshore fishing areas and vessel maintenance.|Fleet Speaker|CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
MarineResearchCommonwealth|533|Maritime Governments|Marine Research Commonwealth|Establish coastal observation stations and maritime research missions.|Ocean Research Director|CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
NavalEngineeringAcademy|534|Maritime Governments|Naval Engineering Academy|Train specialised ship engineers and conduct vessel trials.|Engineering Admiral|CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
ArchipelagoCommonwealth|535|Maritime Governments|Archipelago Commonwealth|Maintain distributed public services between geographically isolated islands.|Island Speaker|CrewBallot|11|Maritime|Commerce|3|Surveyors|TradeNetwork
ForestWardens|536|Environmental Governments|Forest Wardens|Designate protected forests and regulate sustainable timber harvests.||PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
WildlifeSanctuary|537|Environmental Governments|Wildlife Sanctuary|Rescue displaced animals and maintain suitable protected habitats.|Chief Warden|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
AnimalSanctuary|538|Environmental Governments|Animal Sanctuary|Care for rescued animals and attract voluntary public donations.|Animal Keeper|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
ConservationRepublic|539|Environmental Governments|Conservation Republic|Establish national conservation targets through protected land agreements.|Conservation President|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
NationalParkAuthority|540|Environmental Governments|National Park Authority|Develop public visitor facilities while maintaining ecosystem integrity.|Park Superintendent|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
ReforestationCommonwealth|541|Environmental Governments|Reforestation Commonwealth|Restore depleted forests and monitor long-term regrowth.|Chief Forester|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
ClimateCouncil|542|Environmental Governments|Climate Council|Plan settlement adaptation against changing seasonal conditions.|Climate Commissioner|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
WaterConservationLeague|543|Environmental Governments|Water Conservation League|Allocate scarce water resources through conservation commitments.|Water Commissioner|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
RiverGuardians|544|Environmental Governments|River Guardians|Protect connected waterways from upstream industrial pressure.|River Warden|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
SustainableCityState|545|Environmental Governments|Sustainable City State|Develop compact settlements with measurable environmental standards.|Green Mayor|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
RenewableEnergyFederation|546|Environmental Governments|Renewable Energy Federation|Transition industry towards geographically appropriate energy sources.|Energy Commissioner|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
WildernessPreservationOrder|547|Environmental Governments|Wilderness Preservation Order|Preserve contiguous natural habitats during territorial expansion.|Wilderness Warden|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
EcologicalRestorationGuild|548|Environmental Governments|Ecological Restoration Guild|Rehabilitate previously damaged industrial districts.|Restoration Master|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
EnvironmentalResearchRepublic|549|Environmental Governments|Environmental Research Republic|Balance regional economic decisions against ecological observations.|Research Secretary|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
AnimalWelfareCommonwealth|550|Environmental Governments|Animal Welfare Commonwealth|Establish humane livestock management and wildlife protection standards.|Animal Advocate|PopularVote|9|Frontier|Frontier|3|Agrarian|Surveyors
ExilesCouncil|551|Revolutionary Movements|Exiles' Council|Maintain political recognition while seeking a permanent homeland.||PopularVote|9|Civic|Military|4|CommunalCare|Wardens
UndergroundRepublic|552|Revolutionary Movements|Underground Republic|Restore representative institutions following political suppression.||PopularVote|9|Civic|Military|4|CommunalCare|Wardens
RevolutionaryState|553|Revolutionary Movements|Revolutionary State|Manage revolutionary enthusiasm and the transition to permanent government.|Revolutionary Chair|PopularVote|9|Civic|Military|4|CommunalCare|Wardens
LiberationFront|554|Revolutionary Movements|Liberation Front|Coordinate restoration of politically occupied territories.|Front Commander|Officers|14|Civic|Military|4|CommunalCare|Wardens
ReformistMovement|555|Revolutionary Movements|Reformist Movement|Build broad support for gradual institutional reform.|Reform Leader|PopularVote|9|Civic|Military|4|CommunalCare|Wardens
PeasantRepublic|556|Revolutionary Movements|Peasant Republic|Redistribute agricultural responsibilities following rural political mobilisation.|Peasant Delegate|PopularVote|9|Civic|Military|4|CommunalCare|Wardens
WorkersRevolution|557|Revolutionary Movements|Workers' Revolution|Transfer control of productive institutions to organised workers.|Workers' Chair|GuildBallot|9|Civic|Military|4|CommunalCare|Wardens
StudentRevolution|558|Revolutionary Movements|Student Revolution|Mobilise academic communities around educational and political reform.|Student Leader|PopularVote|9|Civic|Military|4|CommunalCare|Wardens
ConstitutionalConvention|559|Revolutionary Movements|Constitutional Convention|Assemble delegates to draft a new national political system.|Convention Speaker|PopularVote|9|Civic|Military|4|CommunalCare|Wardens
IndependenceMovement|560|Revolutionary Movements|Independence Movement|Establish diplomatic recognition and viable domestic institutions.|Independence Leader|PopularVote|9|Civic|Military|4|CommunalCare|Wardens
TransitionalCouncil|561|Revolutionary Movements|Transitional Council|Complete a limited governing mandate before a scheduled transfer of power.|Interim Chair|Appointment|0|Civic|Military|4|CommunalCare|Wardens
RestorationMovement|562|Revolutionary Movements|Restoration Movement|Rebuild a former government through support from surviving institutions.|Restoration Leader|PopularVote|9|Civic|Military|4|CommunalCare|Wardens
AntiCorruptionRepublic|563|Revolutionary Movements|Anti-Corruption Republic|Investigate simulated misuse of public funds and restore accountability.|Inspector General|Examination|11|Civic|Military|4|CommunalCare|Wardens
DecentralisationMovement|564|Revolutionary Movements|Decentralisation Movement|Transfer authority from the capital into local governments.|Regional Convenor|ClanRotation|16|Civic|Military|4|CommunalCare|Wardens
NationalReconciliationCouncil|565|Revolutionary Movements|National Reconciliation Council|Negotiate settlements between previously hostile national factions.|Mediation Chair|PopularVote|9|Civic|Military|4|CommunalCare|Wardens
UtopianCommonwealth|566|Utopian Societies|Utopian Commonwealth|Establish ambitious national wellbeing standards and fulfil them sustainably.|Common Steward|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
EgalitarianRepublic|567|Utopian Societies|Egalitarian Republic|Reduce disparities in consumption and access to public services.|Equal Delegate|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
PacifistFederation|568|Utopian Societies|Pacifist Federation|Resolve external disputes through mediation and non-military agreements.|Peace Convenor|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
ScientificUtopia|569|Utopian Societies|Scientific Utopia|Guarantee educational opportunities and reward collective discoveries.|Chief Scientist|Examination|11|Civic|Balanced|3|CommunalCare|Artisans
GardenCity|570|Utopian Societies|Garden City|Integrate housing, agriculture and natural areas into coordinated settlements.|Garden Mayor|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
HappinessRepublic|571|Utopian Societies|Happiness Republic|Treat measured citizen wellbeing as the primary government performance requirement.|Wellbeing Minister|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
PostWorkSociety|572|Utopian Societies|Post-Work Society|Gradually reduce working hours through verified productivity improvements.|Leisure Commissioner|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
UniversalEducationState|573|Utopian Societies|Universal Education State|Guarantee continuous education across every age group.|Education Secretary|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
CooperativeParadise|574|Utopian Societies|Cooperative Paradise|Eliminate preventable shortages through inter-household assistance.|Cooperative Speaker|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
OpenKnowledgeSociety|575|Utopian Societies|Open Knowledge Society|Exchange research openly while managing cultural and diplomatic consequences.|Knowledge Curator|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
ArtisticUtopia|576|Utopian Societies|Artistic Utopia|Give citizens protected creative time and establish public cultural institutions.|Arts Steward|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
UniversalSanctuary|577|Utopian Societies|Universal Sanctuary|Accept displaced populations while maintaining integration and infrastructure.|Sanctuary Keeper|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
EcologicalUtopia|578|Utopian Societies|Ecological Utopia|Maintain measurable harmony between resource use and regeneration.|Ecological Steward|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
CompassionateCommonwealth|579|Utopian Societies|Compassionate Commonwealth|Prioritise recovery of the most disadvantaged households.|First Carer|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
FederationOfFriendship|580|Utopian Societies|Federation of Friendship|Establish relationship networks linking citizens of different nations.|Friendship Ambassador|Sortition|7|Civic|Balanced|3|CommunalCare|Artisans
MinistryRepublic|581|Dystopian Societies|Ministry Republic|Manage institutional rivalry between powerful government ministries.|First Minister|Appointment|0|Traditional|Military|5|Wardens|Granaries
EndlessBureaucracy|582|Dystopian Societies|Endless Bureaucracy|Process escalating procedural requirements and resolve administrative congestion.|Chief Clerk|Appointment|0|Traditional|Military|5|Wardens|Granaries
CorporateMegacity|583|Dystopian Societies|Corporate Megacity|Balance corporate development against increasingly unequal living conditions.|City Executive|CorporateBoard|15|Traditional|Military|5|Wardens|Granaries
AlgorithmicState|584|Dystopian Societies|Algorithmic State|Delegate policy decisions to an imperfect simulated decision system.|System Administrator|Appointment|0|Traditional|Military|5|Wardens|Granaries
RationCardRepublic|585|Dystopian Societies|Ration Card Republic|Distribute essential resources through restrictive entitlement systems.|Ration Commissioner|Appointment|0|Traditional|Military|5|Wardens|Granaries
ConcreteCommonwealth|586|Dystopian Societies|Concrete Commonwealth|Pursue extreme urban density while mitigating social and environmental costs.|Works Commissioner|Appointment|0|Traditional|Military|5|Wardens|Granaries
PerpetualEmergencyState|587|Dystopian Societies|Perpetual Emergency State|Maintain public compliance with continually renewed emergency measures.|Emergency Director|Appointment|0|Traditional|Military|5|Wardens|Granaries
MinistryOfHappiness|588|Dystopian Societies|Ministry of Happiness|Resolve disparities between reported public satisfaction and actual wellbeing.|Happiness Minister|Appointment|0|Traditional|Military|5|Wardens|Granaries
ScheduledSociety|589|Dystopian Societies|Scheduled Society|Assign regulated daily activities while managing resistance to rigidity.|Chief Scheduler|Appointment|0|Traditional|Military|5|Wardens|Granaries
MeritRankingState|590|Dystopian Societies|Merit Ranking State|Assign occupational privileges through changing national performance rankings.|First Ranked|Examination|11|Traditional|Military|5|Wardens|Granaries
VerticalCity|591|Dystopian Societies|Vertical City|Concentrate development into expensive multi-tier residential districts.|High Administrator|Appointment|0|Traditional|Military|5|Wardens|Granaries
ConsumptionRepublic|592|Dystopian Societies|Consumption Republic|Maintain economic activity against escalating consumption expectations.|Consumption Director|Appointment|0|Traditional|Military|5|Wardens|Granaries
DebtSociety|593|Dystopian Societies|Debt Society|Manage escalating household debt and the risk of economic restructuring.|Chief Creditor|Patricians|16|Traditional|Military|5|Wardens|Granaries
MechanicalBureaucracy|594|Dystopian Societies|Mechanical Bureaucracy|Automate government services while responding to exceptional citizen needs.|Mechanical Comptroller|Appointment|0|Traditional|Military|5|Wardens|Granaries
ThePerfectPlan|595|Dystopian Societies|The Perfect Plan|Execute an inflexible development sequence and manage unexpected disruptions.|Chief Planner|Appointment|0|Traditional|Military|5|Wardens|Granaries
AdventurersGuild|596|Fantasy Governments|Adventurers' Guild|Generate quests and dispatch named adventuring parties.||Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
AlchemistsLodge|597|Fantasy Governments|Alchemists' Lodge|Discover fictional material transformations through abstract fantasy experimentation.||Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
DragonCourt|598|Fantasy Governments|Dragon Court|Negotiate tribute and territorial agreements with original fictional guardian creatures.||Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
DwarvenKingdom|599|Fantasy Governments|Dwarven Kingdom|Develop ancestral underground halls and master craftsmanship traditions.||Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
ElvenCourt|600|Fantasy Governments|Elven Court|Preserve ancient landscapes and maintain multigenerational diplomatic agreements.||Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
OrcWarband|601|Fantasy Governments|Orc Warband|Resolve leadership challenges through martial trials and collective achievements.||Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
SkyMonastery|602|Fantasy Governments|Sky Monastery|Establish elevated retreats and maintain difficult supply routes.||Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
UndeadDominion|603|Fantasy Governments|Undead Dominion|Maintain fictional ancestral echoes through memorial energy.||Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
WizardCouncil|604|Fantasy Governments|Wizard Council|Research original magical disciplines through competing schools.||Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
KingdomOfGiants|605|Fantasy Governments|Kingdom of Giants|Commission monumental construction requiring exceptional material deliveries.|Giant King|Hereditary|0|Fantasy|Frontier|4|Wardens|Artisans
FairyCourt|606|Fantasy Governments|Fairy Court|Negotiate unpredictable seasonal bargains with original woodland spirits.|Fairy Queen|Hereditary|0|Fantasy|Frontier|4|Wardens|Artisans
ArcaneRepublic|607|Fantasy Governments|Arcane Republic|Establish legal frameworks for the use of fictional magical abilities.|Arcane Chancellor|PopularVote|9|Fantasy|Frontier|4|Wardens|Artisans
EnchantedForest|608|Fantasy Governments|Enchanted Forest|Respond to a procedurally simulated relationship with the surrounding wilderness.|Forest Guardian|Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
GuildOfHeroes|609|Fantasy Governments|Guild of Heroes|Recruit, develop and assign exceptional named champions.|Hero Captain|Champion|6|Fantasy|Frontier|4|Wardens|Artisans
DemonCourt|610|Fantasy Governments|Demon Court|Negotiate fictional infernal agreements with explicitly visible future consequences.|Demon Sovereign|Hereditary|0|Fantasy|Frontier|4|Wardens|Artisans
AngelicOrder|611|Fantasy Governments|Angelic Order|Maintain protective vows and resolve abstract spiritual obligations.|Archangel|Synod|14|Fantasy|Frontier|4|Wardens|Artisans
RuneKingdom|612|Fantasy Governments|Rune Kingdom|Design original fictional inscriptions for specialised building effects.|Rune King|Hereditary|0|Fantasy|Frontier|4|Wardens|Artisans
CrystalCommonwealth|613|Fantasy Governments|Crystal Commonwealth|Allocate magical crystal resonance between competing districts.|Crystal Keeper|Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
PhoenixDynasty|614|Fantasy Governments|Phoenix Dynasty|Rebuild political institutions after defeat through limited renewal cycles.|Phoenix Emperor|Hereditary|0|Fantasy|Frontier|4|Wardens|Artisans
KingdomOfDreams|615|Fantasy Governments|Kingdom of Dreams|Convert citizen aspirations into temporary national dream projects.|Dream Monarch|Hereditary|0|Fantasy|Frontier|4|Wardens|Artisans
MirrorRealm|616|Fantasy Governments|Mirror Realm|Maintain an abstract parallel representation of national decisions.|Mirror Regent|Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
KingdomOfShadows|617|Fantasy Governments|Kingdom of Shadows|Develop an original shadow influence system responding to simulated daylight.|Shadow King|Hereditary|0|Fantasy|Frontier|4|Wardens|Artisans
EternalWinterCourt|618|Fantasy Governments|Eternal Winter Court|Establish permanent cold-adapted institutions and seasonal resource planning.|Frost Regent|Hereditary|0|Fantasy|Frontier|4|Wardens|Artisans
SunKingdom|619|Fantasy Governments|Sun Kingdom|Allocate stored solar energy between ceremonial and productive uses.|Sun King|Hereditary|0|Fantasy|Frontier|4|Wardens|Artisans
MoonlitRepublic|620|Fantasy Governments|Moonlit Republic|Organise specialised nighttime production and lunar festivals.|Moon Speaker|PopularVote|9|Fantasy|Frontier|4|Wardens|Artisans
RealmOfSpirits|621|Fantasy Governments|Realm of Spirits|Preserve the memories of deceased citizens through ancestral institutions.|Spirit Medium|Synod|14|Fantasy|Frontier|4|Wardens|Artisans
ElementalCouncil|622|Fantasy Governments|Elemental Council|Balance competing elemental schools with distinct landscape interactions.|First Elementalist|Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
KingdomOfBeasts|623|Fantasy Governments|Kingdom of Beasts|Form fictional guardian bonds with eligible wildlife populations.|Beast Sovereign|Hereditary|0|Fantasy|Frontier|4|Wardens|Artisans
FloatingCastleDominion|624|Fantasy Governments|Floating Castle Dominion|Maintain elevated fortresses through specialised fictional infrastructure.|Castle Lord|Hereditary|0|Fantasy|Frontier|4|Wardens|Artisans
ChronomancerAssembly|625|Fantasy Governments|Chronomancer Assembly|Store limited temporal opportunities to accelerate individual projects without rewinding the simulation.|Timekeeper|Appointment|0|Fantasy|Frontier|4|Wardens|Artisans
CyberneticRepublic|626|Science-Fiction Governments|Cybernetic Republic|Develop voluntary citizen augmentation programmes with maintenance requirements.||Examination|11|Science|Balanced|5|Surveyors|Artisans
SpaceAgency|627|Science-Fiction Governments|Space Agency|Establish multistage exploration missions and scientific milestones.||Examination|11|Science|Balanced|5|Surveyors|Artisans
MachineIntelligence|628|Science-Fiction Governments|Machine Intelligence|Coordinate automated institutions through abstract processing capacity.|Central Intelligence|Examination|11|Science|Balanced|5|Surveyors|Artisans
HiveMind|629|Science-Fiction Governments|Hive Mind|Synchronise distributed administrative decisions through collective coordination.|Hive Queen|Hereditary|0|Science|Balanced|5|Surveyors|Artisans
GalacticFederation|630|Science-Fiction Governments|Galactic Federation|Establish an expanding diplomatic federation with shared development objectives.|Federation President|PopularVote|9|Science|Balanced|5|Surveyors|Artisans
PlanetaryDirectorate|631|Science-Fiction Governments|Planetary Directorate|Manage geographically distributed authorities through planetary planning.|Planetary Director|Examination|11|Science|Balanced|5|Surveyors|Artisans
GenerationShip|632|Science-Fiction Governments|Generation Ship|Maintain a closed-community survival programme across multiple generations.|Generation Captain|CrewBallot|11|Science|Balanced|5|Surveyors|Artisans
TerraformingAuthority|633|Science-Fiction Governments|Terraforming Authority|Conduct gradual, bounded terrain restoration and adaptation projects.|Terraforming Commissioner|Examination|11|Science|Balanced|5|Surveyors|Artisans
OrbitalRepublic|634|Science-Fiction Governments|Orbital Republic|Develop orbital services dependent on functioning ground infrastructure.|Orbital Speaker|PopularVote|9|Science|Balanced|5|Surveyors|Artisans
StellarMonarchy|635|Science-Fiction Governments|Stellar Monarchy|Establish a dynasty pursuing progressively ambitious celestial projects.|Stellar Sovereign|Hereditary|0|Science|Balanced|5|Surveyors|Artisans
QuantumCouncil|636|Science-Fiction Governments|Quantum Council|Allocate fictional advanced computing capacity between research programmes.|Quantum Chair|Examination|11|Science|Balanced|5|Surveyors|Artisans
SyntheticCommonwealth|637|Science-Fiction Governments|Synthetic Commonwealth|Negotiate civil participation for gradually automated institutions.|Synthetic Steward|Examination|11|Science|Balanced|5|Surveyors|Artisans
NanotechnologyCooperative|638|Science-Fiction Governments|Nanotechnology Cooperative|Maintain fictional advanced manufacturing systems through resource allocation.|Nanofabricator|GuildBallot|9|Science|Balanced|5|Surveyors|Artisans
InterstellarTradingLeague|639|Science-Fiction Governments|Interstellar Trading League|Prepare abstract future trade expeditions and long-term commercial commitments.|Interstellar Broker|Examination|11|Science|Balanced|5|Surveyors|Artisans
GalacticEmpire|640|Science-Fiction Governments|Galactic Empire|Manage escalating administrative distance and regional governor autonomy.|Galactic Emperor|Hereditary|0|Science|Balanced|5|Surveyors|Artisans
SpaceExplorersUnion|641|Science-Fiction Governments|Space Explorers' Union|Establish exploration records and complete successive frontier milestones.|Star Captain|CrewBallot|11|Science|Balanced|5|Surveyors|Artisans
PostHumanRepublic|642|Science-Fiction Governments|Post-Human Republic|Manage fictional societal transformation through voluntary identity choices.|Post-Human President|PopularVote|9|Science|Balanced|5|Surveyors|Artisans
VirtualNation|643|Science-Fiction Governments|Virtual Nation|Transfer eligible administrative services into simulated virtual institutions.|Virtual Governor|Examination|11|Science|Balanced|5|Surveyors|Artisans
ArtificialIntelligenceCouncil|644|Science-Fiction Governments|Artificial Intelligence Council|Resolve conflicting recommendations from specialised decision systems.|AI Convenor|Examination|11|Science|Balanced|5|Surveyors|Artisans
MegastructureCollective|645|Science-Fiction Governments|Megastructure Collective|Combine national industries into enormous multistage construction programmes.|Megastructure Architect|Examination|11|Science|Balanced|5|Surveyors|Artisans
DysonInitiative|646|Science-Fiction Governments|Dyson Initiative|Pursue a long-term fictional stellar energy collection project.|Solar Director|Examination|11|Science|Balanced|5|Surveyors|Artisans
ExoplanetFoundation|647|Science-Fiction Governments|Exoplanet Foundation|Prepare candidate founding expeditions through strict resource commitments.|Exoplanet Trustee|Examination|11|Science|Balanced|5|Surveyors|Artisans
GalacticArchive|648|Science-Fiction Governments|Galactic Archive|Preserve national histories through redundant advanced storage institutions.|Galactic Archivist|Examination|11|Science|Balanced|5|Surveyors|Artisans
AstralResearchUnion|649|Science-Fiction Governments|Astral Research Union|Complete abstract observations of distant fictional astronomical phenomena.|Principal Astronomer|Examination|11|Science|Balanced|5|Surveyors|Artisans
TimeCapsuleSociety|650|Science-Fiction Governments|Time Capsule Society|Send resources and institutional commitments to future generations.|Custodian of Time|Examination|11|Science|Balanced|5|Surveyors|Artisans
ReplicationDirectorate|651|Science-Fiction Governments|Replication Directorate|Develop fictional automated production templates with strict material conservation.|Replication Director|Examination|11|Science|Balanced|5|Surveyors|Artisans
DroneCommonwealth|652|Science-Fiction Governments|Drone Commonwealth|Allocate automated service fleets between production and transport.|Drone Coordinator|Examination|11|Science|Balanced|5|Surveyors|Artisans
FrontierSpaceColony|653|Science-Fiction Governments|Frontier Space Colony|Sustain remote logistical outposts and establish independent institutions.|Colonial Governor|Examination|11|Science|Balanced|5|Surveyors|Artisans
GalacticCustodians|654|Science-Fiction Governments|Galactic Custodians|Protect shared environmental and historical assets across nations.|Galactic Warden|Examination|11|Science|Balanced|5|Surveyors|Artisans
SingularityAssembly|655|Science-Fiction Governments|Singularity Assembly|Manage a branching advanced automation transition with uncertain social consequences.|Singularity Speaker|Examination|11|Science|Balanced|5|Surveyors|Artisans
TheProtagonist|656|Character Governments|The Protagonist|Complete branching personal story arcs through actual national accomplishments.|Protagonist|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheGenius|657|Character Governments|The Genius|Predict potential future crises and prepare conditional responses.|Genius|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheConqueror|658|Character Governments|The Conqueror|Develop a personal legacy through territorial campaigns.|Conqueror|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheImmortal|659|Character Governments|The Immortal|Witness successive generations while retaining a persistent original leadership identity.|Immortal|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheHero|660|Character Governments|The Hero|Gain public trust through personally sponsored emergency resolutions.|Hero|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheVillain|661|Character Governments|The Villain|Accumulate fictional notoriety while managing international opposition.|Villain|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheCelebrity|662|Character Governments|The Celebrity|Maintain popularity through appearances, accomplishments and public controversies.|Celebrity|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheStrategist|663|Character Governments|The Strategist|Prepare conditional strategic plans with rewards for accurate anticipation.|Strategist|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheMentor|664|Character Governments|The Mentor|Train successors who inherit selected abilities and institutional knowledge.|Mentor|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheChosenOne|665|Character Governments|The Chosen One|Fulfil generated prophecies with multiple possible interpretations.|Chosen One|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheLazyRuler|666|Character Governments|The Lazy Ruler|Delegate responsibilities while balancing minister competence and ambition.|Lazy Ruler|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheOrdinaryGuy|667|Character Governments|The Ordinary Guy|Begin with minimal specialisation and develop through lived experience.|Ordinary Guy|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheAntKeeper|668|Character Governments|The Ant Keeper|Establish a simulated collection of documented ant colonies and research records.|Ant Keeper|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheSpeedrunner|669|Character Governments|The Speedrunner|Complete national objectives within increasingly ambitious time requirements.|Speedrunner|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
ThePhilosopher|670|Character Governments|The Philosopher|Develop an evolving personal philosophy through difficult political decisions.|Philosopher|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheScientist|671|Character Governments|The Scientist|Conduct an abstract lifelong research programme with competing interests.|Scientist|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheExplorer|672|Character Governments|The Explorer|Establish a personal record of geographic discoveries.|Explorer|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheMerchant|673|Character Governments|The Merchant|Build a personal commercial dynasty through legitimate investments and trade.|Merchant|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheGeneral|674|Character Governments|The General|Develop individual tactical doctrines through recorded military campaigns.|General|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
ThePacifist|675|Character Governments|The Pacifist|Resolve international disputes without initiating armed conflict.|Pacifist|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheGambler|676|Character Governments|The Gambler|Make explicitly bounded, fictional risk-reward decisions with recovery safeguards.|Gambler|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheCollector|677|Character Governments|The Collector|Assemble legitimate historical collections through trade, discovery and craftsmanship.|Collector|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
ThePerfectionist|678|Character Governments|The Perfectionist|Maintain demanding national quality standards and manage associated delays.|Perfectionist|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheComedian|679|Character Governments|The Comedian|Develop public performances responding to contemporary national events.|Comedian|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheArchitect|680|Character Governments|The Architect|Design a recognisable national city-building legacy.|Architect|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheClimber|681|Character Governments|The Climber|Establish climbing facilities and pursue increasingly difficult personal climbing achievements.|Climber|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheGamer|682|Character Governments|The Gamer|Complete evolving challenges across different competitive disciplines.|Gamer|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheUnderdog|683|Character Governments|The Underdog|Gain momentum by overcoming disadvantages against stronger nations.|Underdog|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheRival|684|Character Governments|The Rival|Develop a dynamic lifelong rivalry with another eligible national leader.|Rival|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheTeacher|685|Character Governments|The Teacher|Educate citizens who can become prominent national figures.|Teacher|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheInventor|686|Character Governments|The Inventor|Create a personal portfolio of original prototypes and practical applications.|Inventor|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheHistorian|687|Character Governments|The Historian|Record, investigate and preserve significant campaign events.|Historian|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheDreamer|688|Character Governments|The Dreamer|Commit resources to ambitious national visions before conventional requirements are met.|Dreamer|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheSurvivor|689|Character Governments|The Survivor|Recover from successive crises while developing adaptive personal skills.|Survivor|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheJudge|690|Character Governments|The Judge|Establish a history of rulings with long-term institutional consequences.|Judge|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheDiplomat|691|Character Governments|The Diplomat|Negotiate increasingly difficult multilateral agreements.|Diplomat|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
ThePhilanthropist|692|Character Governments|The Philanthropist|Invest personal and institutional resources into voluntary public causes.|Philanthropist|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheGardener|693|Character Governments|The Gardener|Transform settlement environments into interconnected cultivated landscapes.|Gardener|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheRevolutionary|694|Character Governments|The Revolutionary|Build support for successive phases of social and political reform.|Revolutionary|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
TheNobody|695|Character Governments|The Nobody|Rise from obscurity through a generated personal history and national achievements.|Nobody|Appointment|0|Traditional|Balanced|4|CommunalCare|Surveyors
MemeRepublic|696|Internet Cultures|Meme Republic|Develop original cultural jokes responding to actual simulation events.|Chief Memer|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
OnlineForum|697|Internet Cultures|Online Forum|Moderate competing discussion communities and citizen proposals.|Forum Administrator|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
ContentCreatorNation|698|Internet Cultures|Content Creator Nation|Maintain a sustainable publication schedule and audience loyalty.|Lead Creator|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
ViralVideoCollective|699|Internet Cultures|Viral Video Collective|Produce short original entertainment releases with uncertain popularity.|Video Coordinator|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
FanCommunity|700|Internet Cultures|Fan Community|Organise conventions and projects celebrating original national cultural works.|Fan President|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
OnlineMarketplace|701|Internet Cultures|Online Marketplace|Connect regional sellers and manage public trust in transactions.|Marketplace Director|CorporateBoard|15|Arts|Commerce|3|TradeNetwork|CommunalCare
ReviewSiteRepublic|702|Internet Cultures|Review Site Republic|Evaluate public services and commercial offerings through citizen reviews.|Head Reviewer|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
WikiCommonwealth|703|Internet Cultures|Wiki Commonwealth|Build a collaborative national knowledge archive with editorial oversight.|Chief Editor|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
LivestreamRepublic|704|Internet Cultures|Livestream Republic|Host scheduled live events influenced by audience participation.|Livestream Host|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
VirtualCommunity|705|Internet Cultures|Virtual Community|Maintain connected national interest groups across remote settlements.|Community Manager|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
InternetCafeFederation|706|Internet Cultures|Internet Café Federation|Establish shared access facilities and competitive gaming venues.|Café Manager|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
DigitalArtCollective|707|Internet Cultures|Digital Art Collective|Coordinate original creative commissions and exhibitions.|Digital Curator|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
CommunityModeratorCouncil|708|Internet Cultures|Community Moderator Council|Resolve disputes through transparent community standards.|Chief Moderator|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
SubscriptionSociety|709|Internet Cultures|Subscription Society|Maintain optional public membership programmes with recurring benefits.|Subscription Director|CorporateBoard|15|Arts|Commerce|3|TradeNetwork|CommunalCare
InfluencerRepublic|710|Internet Cultures|Influencer Republic|Build relationships between prominent personalities and public institutions.|Lead Influencer|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
ViralChallengeLeague|711|Internet Cultures|Viral Challenge League|Organise harmless, original community challenges across settlements.|Challenge Champion|Champion|6|Arts|Commerce|3|TradeNetwork|CommunalCare
RecommendationEngineState|712|Internet Cultures|Recommendation Engine State|Manage abstract recommendation priorities and cultural diversity.|Chief Recommender|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
OpenSourceRepublic|713|Internet Cultures|Open Source Republic|Coordinate collaborative development and public release of national projects.|Lead Maintainer|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
OnlineEducationNetwork|714|Internet Cultures|Online Education Network|Distribute remote courses and verify learning achievements.|Online Dean|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
CommunityServer|715|Internet Cultures|Community Server|Establish specialised community channels, elected moderators and shared projects.|Server Administrator|PopularVote|9|Arts|Commerce|3|TradeNetwork|CommunalCare
AntKeepingSociety|716|Hobby-Based Governments|Ant Keeping Society|Maintain simulated colony displays and participate in ethical educational exhibitions.|Colony Keeper|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
RockClimbingClub|717|Hobby-Based Governments|Rock Climbing Club|Explore natural climbing areas, protect access and develop climbing communities.|Climbing Captain|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
AquariumFederation|718|Hobby-Based Governments|Aquarium Federation|Establish aquatic exhibitions with habitat and welfare requirements.|Aquarium Keeper|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
BirdwatchingSociety|719|Hobby-Based Governments|Birdwatching Society|Document seasonal bird sightings and establish observation locations.|Chief Birdwatcher|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
GardeningClub|720|Hobby-Based Governments|Gardening Club|Organise local gardening competitions and community garden projects.|Head Gardener|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
ModelRailwaySociety|721|Hobby-Based Governments|Model Railway Society|Build miniature representations of real national rail networks.|Model Superintendent|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
AstronomyClub|722|Hobby-Based Governments|Astronomy Club|Host public observation nights and observational competitions.|Observing Chair|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
HikingFederation|723|Hobby-Based Governments|Hiking Federation|Establish scenic trails and maintain safe visitor facilities.|Trail Leader|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
HistoricalReenactmentSociety|724|Hobby-Based Governments|Historical Reenactment Society|Recreate fictional campaign events through voluntary performances.|Reenactment Marshal|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
CollectorsRepublic|725|Hobby-Based Governments|Collectors' Republic|Establish specialised collections and public exchange exhibitions.|Chief Collector|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
CampingCommonwealth|726|Hobby-Based Governments|Camping Commonwealth|Maintain seasonal camps and outdoor recreation programmes.|Camp Leader|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
FishingClub|727|Hobby-Based Governments|Fishing Club|Conduct sustainable recreational fishing competitions.|Fishing Captain|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
CookingSociety|728|Hobby-Based Governments|Cooking Society|Exchange household recipes and host neighbourhood culinary events.|Head Cook|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
PhotographyClub|729|Hobby-Based Governments|Photography Club|Complete themed photographic challenges based on regional landscapes.|Club Photographer|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
BoardGameSociety|730|Hobby-Based Governments|Board Game Society|Organise original game nights and local competitive leagues.|Game Steward|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
BookClubRepublic|731|Hobby-Based Governments|Book Club Republic|Select reading programmes and conduct national literary discussions.|Book Chair|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
CatLoversRepublic|732|Hobby-Based Governments|Cat Lovers' Republic|Rescue simulated cats, establish shelters and coordinate adoptions.|Chief Cat Keeper|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
DogTrainingFederation|733|Hobby-Based Governments|Dog Training Federation|Develop trained companion animals for suitable civilian assistance.|Head Trainer|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
FitnessRepublic|734|Hobby-Based Governments|Fitness Republic|Establish public exercise programmes reflecting citizen preferences and recovery.|Fitness Coach|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
HobbyWorkshopGuild|735|Hobby-Based Governments|Hobby Workshop Guild|Provide shared workshop facilities supporting citizen crafting projects.|Workshop Steward|TeamBoard|11|Competitive|Frontier|2|Surveyors|CommunalCare
TheOneCityRepublic|736|Absurd and Experimental Governments|The One City Republic|Develop a single extraordinary settlement under a permanent founding restriction.|Mayor|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheGovernmentOfYesterday|737|Absurd and Experimental Governments|The Government of Yesterday|Receive limited institutional benefits from preserving previous Age practices.|Yesterday's Governor|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheEternalConstructionSite|738|Absurd and Experimental Governments|The Eternal Construction Site|Maintain an evolving national construction project that continuously changes requirements.|Foreman|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheNationOfProcrastination|739|Absurd and Experimental Governments|The Nation of Procrastination|Defer decisions for potential advantages while accumulating deadlines.|Acting Procrastinator|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheMinistryOfBadIdeas|740|Absurd and Experimental Governments|The Ministry of Bad Ideas|Choose unconventional national experiments with unpredictable but bounded consequences.|Chief Experimenter|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheRepublicOfMeetings|741|Absurd and Experimental Governments|The Republic of Meetings|Resolve national issues through committees whose membership and duration must be managed.|Committee Chair|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheNationOfCats|742|Absurd and Experimental Governments|The Nation of Cats|Allocate ceremonial authority according to a simulated national cat population.|First Cat|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheInfiniteQueue|743|Absurd and Experimental Governments|The Infinite Queue|Manage a single national priority queue for major public undertakings.|Queue Marshal|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheEmpireOfOne|744|Absurd and Experimental Governments|The Empire of One|Designate one unusually influential citizen whose responsibilities must be carefully scheduled.|Sole Emperor|Hereditary|0|Civic|Balanced|5|Agrarian|Artisans
TheRepublicOfLuck|745|Absurd and Experimental Governments|The Republic of Luck|Accumulate limited opportunities to influence eligible random outcomes.|Lucky Citizen|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheGovernmentOfOpposites|746|Absurd and Experimental Governments|The Government of Opposites|Pursue inverted policy objectives with explicitly communicated consequences.|Contrarian|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheNationThatNeverSleeps|747|Absurd and Experimental Governments|The Nation That Never Sleeps|Coordinate staggered shifts while preventing exhaustion.|Night Supervisor|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheWorldsLargestRestaurant|748|Absurd and Experimental Governments|The World's Largest Restaurant|Develop the entire national economy around feeding an enormous public dining network.|Head Chef|KitchenSeniority|11|Civic|Balanced|5|Agrarian|Artisans
TheMinistryOfHappinessSurveys|749|Absurd and Experimental Governments|The Ministry of Happiness Surveys|Manage increasingly elaborate public consultations and survey fatigue.|Survey Minister|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheCountryOfElections|750|Absurd and Experimental Governments|The Country of Elections|Hold frequent elections while managing uninterrupted public services.|President|PopularVote|9|Civic|Balanced|5|Agrarian|Artisans
TheKingdomOfPaperwork|751|Absurd and Experimental Governments|The Kingdom of Paperwork|Create administrative documents that unlock additional institutional permissions.|Royal Clerk|Hereditary|0|Civic|Balanced|5|Agrarian|Artisans
TheRepublicOfComplaints|752|Absurd and Experimental Governments|The Republic of Complaints|Resolve registered citizen complaints through a public accountability system.|Chief Complaint Officer|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheNationOfIntroverts|753|Absurd and Experimental Governments|The Nation of Introverts|Develop distributed public services that minimise mandatory gatherings.|Quiet Delegate|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheExtrovertCommonwealth|754|Absurd and Experimental Governments|The Extrovert Commonwealth|Establish social networks through frequent voluntary community events.|Social Host|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheCompetitiveQueue|755|Absurd and Experimental Governments|The Competitive Queue|Reward settlements that complete coordinated infrastructure challenges.|Queue Champion|Champion|6|Civic|Balanced|5|Agrarian|Artisans
TheCountryWithNoCapital|756|Absurd and Experimental Governments|The Country With No Capital|Distribute national institutions among multiple settlements.|Wandering Speaker|ClanRotation|16|Civic|Balanced|5|Agrarian|Artisans
TheRotatingGovernment|757|Absurd and Experimental Governments|The Rotating Government|Rotate governing institutions according to a published schedule.|Rotating Chair|ClanRotation|16|Civic|Balanced|5|Agrarian|Artisans
TheEmpireOfRoads|758|Absurd and Experimental Governments|The Empire of Roads|Build national identity through continuous transport connectivity.|Road Emperor|Hereditary|0|Civic|Balanced|5|Agrarian|Artisans
TheKingdomOfSmallThings|759|Absurd and Experimental Governments|The Kingdom of Small Things|Accumulate national achievements through thousands of bounded everyday accomplishments.|Small King|Hereditary|0|Civic|Balanced|5|Agrarian|Artisans
TheNationalWaitingRoom|760|Absurd and Experimental Governments|The National Waiting Room|Prioritise public requests according to genuine waiting times.|Receptionist|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheRepublicOfSideQuests|761|Absurd and Experimental Governments|The Republic of Side Quests|Generate branching optional objectives from citizen needs.|Quest Giver|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheMainCharacterRepublic|762|Absurd and Experimental Governments|The Main Character Republic|Citizens compete for national prominence through personal achievements.|Main Character|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheTutorialNation|763|Absurd and Experimental Governments|The Tutorial Nation|Receive progressively difficult guided national development challenges.|Guide|Sortition|7|Civic|Balanced|5|Agrarian|Artisans
TheFinalBossEmpire|764|Absurd and Experimental Governments|The Final Boss Empire|Prepare for escalating international opposition as national dominance increases.|Final Boss|Champion|6|Civic|Balanced|5|Agrarian|Artisans
TheCompletelyNormalCountry|765|Absurd and Experimental Governments|The Completely Normal Country|Attempt to maintain ordinary national life while increasingly unusual events demand explanations.|Ordinary President|PopularVote|9|Civic|Balanced|5|Agrarian|Artisans
""";
}
