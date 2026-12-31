using System.Globalization;

namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    // Compact authoring format. Integers are percentage points except for
    // Happiness, which uses the same absolute points as the simulation.
    private static (NationEffect Effect, float Amount) ReadBenefit(string token)
    {
        int number = 0;
        while (number < token.Length && char.IsLetter(token[number])) number++;
        var effect = Enum.Parse<NationEffect>(token[..number]);
        float amount = int.Parse(token[number..], CultureInfo.InvariantCulture);
        return (effect, effect == NationEffect.Happiness ? amount : amount / 100f);
    }

    private static TraitRule ReadTrait(string name, string category, string terms, string description, Government? owner)
    {
        var rule = new TraitRule { Name=name, Category=category, Description=description, ExclusiveTo=owner };
        foreach (var token in terms.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            int separator = token.IndexOf(':');
            var (effect, amount) = ReadBenefit(token[(separator+1)..]);
            if (separator < 0) rule.Effects.Add(effect, amount);
            else
            {
                if (rule.Conditional != null) throw new InvalidDataException("Only one condition per trait.");
                rule.Conditional = new(Enum.Parse<TraditionCondition>(token[..separator]),effect,amount);
            }
        }
        return rule;
    }

    partial void RegisterTraditions()
    {
        foreach (var line in SharedDefinitions.Split('\n',StringSplitOptions.RemoveEmptyEntries))
        {
            var row = line.TrimEnd('\r').Split('|');
            Traits.Add(Enum.Parse<NationTrait>(row[0]),ReadTrait(row[1],row[2],row[3],row[4],null));
        }
        RegisterSignatures();
        _conflicts.Add(Ordered(NationTrait.IndependentTraders, NationTrait.CollectivistOwnership));
        _conflicts.Add(Ordered(NationTrait.ExportSpecialists, NationTrait.DomesticMarketFocus));
        _conflicts.Add(Ordered(NationTrait.SelfSufficient, NationTrait.CreditEconomy));
        _conflicts.Add(Ordered(NationTrait.AggressiveCommanders, NationTrait.StrategicPatience));
        _conflicts.Add(Ordered(NationTrait.PracticalEngineering, NationTrait.Experimental));
        _conflicts.Add(Ordered(NationTrait.Communal, NationTrait.Individualistic));
        _conflicts.Add(Ordered(NationTrait.Hospitable, NationTrait.Reserved));
        _conflicts.Add(Ordered(NationTrait.Decentralised, NationTrait.Centralised));
        _conflicts.Add(Ordered(NationTrait.Reformist, NationTrait.Traditionalist));
        _conflicts.Add(Ordered(NationTrait.Isolationist, NationTrait.Internationalist));
        _conflicts.Add(Ordered(NationTrait.LateGameSpecialists, NationTrait.EarlyGameSpecialists));
        _conflicts.Add(Ordered(NationTrait.NightOwls, NationTrait.EarlyRisers));
        _conflicts.Add(Ordered(NationTrait.Workaholics, NationTrait.Procrastinators));
        _conflicts.Add(Ordered(NationTrait.Decentralised, NationTrait.Bureaucratic));
        foreach (var line in SynergyDefinitions.Split('\n',StringSplitOptions.RemoveEmptyEntries))
        {
            var row = line.TrimEnd('\r').Split('|');
            var first = Enum.Parse<NationTrait>(row[0]);
            var second = Enum.Parse<NationTrait>(row[1]);
            var (effect,amount) = ReadBenefit(row[2]);
            if (!Traits.ContainsKey(first) || !Traits.ContainsKey(second) || !Compatible(first,second))
                throw new InvalidDataException($"Unavailable tradition pair {row[3]}.");
            _pairings.Add(Ordered(first,second),new(first,second,row[3],effect,amount));
        }
        Synergies = _pairings.Values.ToArray();
        _sharedPairs = Synergies.Where(p => Traits[p.First].ExclusiveTo == null && Traits[p.Second].ExclusiveTo == null).ToArray();
    }

    partial void RegisterSignatures();

    private const string SharedDefinitions = """
Industrious|Industrious|Economy|Industry12 Construction6 Happiness-3|Long shifts keep workshops and building sites busy at the cost of family time.
Frugal|Frugal|Economy|Upkeep-9 Repairs10 Trade-5|Repairing kit instead of replacing it cuts the army bill and quiets the markets.
CommerciallyMinded|Commercially Minded|Economy|Trade14 Hauling5 TaxDiscontent8|Fast delivery keeps stalls busy. Merchants resist a larger tax share.
Entrepreneurial|Entrepreneurial|Economy|Trade9 Industry8 Storage-6 Surplus:Construction8|Entrepreneurs convert warehouse space into workshops and reinvest surplus gold in new buildings.
Resourceful|Resourceful|Economy|Materials6 Repairs14 Quarrying-6|Crews salvage parts for repairs and spend less time at the quarry.
WealthAccumulators|Wealth Accumulators|Economy|Storage15 Trade7 Growth-8|Families postpone expansion to accumulate goods and gold.
IndependentTraders|Independent Traders|Economy|Trade11 Sailing7 Influence-6|Independent sellers sail farther under a weaker national banner.
ExportSpecialists|Export Specialists|Economy|Trade12 Hauling8 Storage-7|Export houses keep goods moving instead of holding them in reserve.
DomesticMarketFocus|Domestic Market Focus|Economy|Trade9 Happiness3 Sailing-8|Local market days bring neighbours together but keep captains in port.
BargainHunters|Bargain Hunters|Economy|Trade8 Repairs8 Industry-6 LowReserves:Trade8|Second-hand goods support repairs and draw more shoppers when money runs short.
FinancialDiscipline|Financial Discipline|Economy|Upkeep-10 TaxDiscontent-7 Training-6|Strict expense controls hold taxes and upkeep in check by rationing drills.
CollectivistOwnership|Collectivist Ownership|Economy|Industry10 Storage7 Trade-7|Common workshops pool their equipment and leave fewer goods for private sales.
LuxuryConsumers|Luxury Consumers|Economy|Happiness5 Trade7 Storage-10|Demand for luxuries lifts morale and market revenue while filling valuable storage space.
SelfSufficient|Self-Sufficient|Economy|Food8 Materials8 Trade-13|Households prioritise food and building supplies over selling abroad.
OpportunisticInvestors|Opportunistic Investors|Economy|Construction7 Trade8 Happiness-2 Surplus:Industry12|Speculative ventures push construction and commerce, with a factory boom in rich years.
HouseholdSavings|Household Savings|Economy|Growth8 TaxDiscontent-9 Trade-7|Savings make family life easier but reduce spending at stalls.
InfrastructureInvestors|Infrastructure Investors|Economy|Roadworks17 Hauling9 CivicBuilding-8|Road funds divert crews from civic projects to haulage corridors.
EfficientAdministration|Efficient Administration|Economy|CivicBuilding13 TaxDiscontent-8 Happiness-2|Lean offices build public facilities quickly and collect taxes with little personal attention.
CreditEconomy|Credit Economy|Economy|Trade13 Construction7 TaxDiscontent11 LowReserves:Happiness-3|Borrowing accelerates commerce and construction. Empty coffers expose families to debt.
StrategicStockpilers|Strategic Stockpilers|Economy|Storage19 Hauling5 Growth-7|Reserve convoys fill depots before families expand.
Militaristic|Militaristic|Military|Training11 Infantry8 TaxDiscontent7|Mandatory exercises strengthen foot troops and leave taxpayers paying for drills.
ProfessionalSoldiers|Professional Soldiers|Military|Damage8 Training9 Upkeep12|A salaried fighting force hits harder and trains fast at a premium.
CitizenMilitia|Citizen Militia|Military|Training13 Upkeep-7 Industry-8|Factory workers rotate through affordable militia service.
DefensiveSpecialists|Defensive Specialists|Military|Fortification16 TowerDamage10 March-7|Engineers train tower crews and wall builders at the expense of field speed.
AggressiveCommanders|Aggressive Commanders|Military|Damage10 March6 Recovery-11|Officers press the advance before wounded troops can recuperate.
RapidMobilisation|Rapid Mobilisation|Military|Training16 March6 Storage-9|Muster stores give recruits an early start and leave less room for civilian goods.
TacticalDiscipline|Tactical Discipline|Military|Infantry9 Archery9 Training-10|Longer drills teach foot troops and bow crews to strike together.
VeteranCulture|Veteran Culture|Military|Training8 Recovery12 Upkeep8|Veterans coach replacements and organise convalescence in return for pensions.
ExpertArchers|Expert Archers|Military|Archery18 Scouting6 Infantry-7|Scouts mark targets for long-range volleys while close combat receives less practice.
CavalryTradition|Cavalry Tradition|Military|March10 Scouting11 Upkeep11|Mounted outriders set a quicker pace but require extra provisions.
SiegeEngineers|Siege Engineers|Military|Siege17 Repairs9 TowerDamage-7|Siege crews know how to break or mend a wall, with less training for tower guards.
MountainFighters|Mountain Fighters|Military|Infantry10 Quarrying8 Hauling-6|Mountain companies learn close combat alongside stonecutters on narrow trails.
ForestFighters|Forest Fighters|Military|Archery10 Foraging11 Siege-8|Woodland patrols live off the forest and train with bows instead of siege engines.
CoastalDefenders|Coastal Defenders|Military|TowerDamage14 Shipbuilding9 Infantry-6|Watch posts and shipyards take priority over inland infantry.
MartialHonour|Martial Honour|Military|Damage6 Influence8 Upkeep7|Public honours reward courage and bring prestige at a recurring cost.
StrategicPatience|Strategic Patience|Military|Fortification11 Upkeep-8 March-7|Disciplined garrisons conserve resources while waiting behind strong defences.
FlexibleFormations|Flexible Formations|Military|March8 Training10 Archery-6|Recruits rehearse changes of pace and formation instead of longbow practice.
ExperiencedOfficers|Experienced Officers|Military|Training9 Damage7 TaxDiscontent7|Senior officers raise standards and attract scrutiny of the military budget.
LogisticsFirst|Logistics First|Military|Hauling11 Storage9 Damage-6|Supply echelons move and hold more stock at the cost of striking power.
LastStand|Last Stand|Military|TowerDamage10 Recovery8 Growth-6 LowTrust:Infantry14|Under pressure, reserve defenders reinforce foot troops while families postpone growth.
Curious|Curious|Science and Technology|Research10 Scouting8 Industry-5|Curious scouts bring back questions that draw craftspeople away from routine production.
Inventive|Inventive|Science and Technology|Research13 Repairs9 Materials-7|Inventors turn spare supplies into prototypes and better repair techniques.
Experimental|Experimental|Science and Technology|Research15 Industry6 Happiness-4|Trials speed discovery and production but disturb ordinary routines.
AcademicExcellence|Academic Excellence|Science and Technology|Research17 CivicBuilding7 Trade-9|Scholarships attract researchers and builders to campuses instead of markets.
PracticalEngineering|Practical Engineering|Science and Technology|Construction9 Repairs11 Research-5|Engineers concentrate on reliable buildings and repairs rather than theory.
IndependentResearchers|Independent Researchers|Science and Technology|Research14 Scouting7 TaxDiscontent9|Independent field studies produce discoveries but compete for public funding.
CollaborativeResearch|Collaborative Research|Science and Technology|Research11 CivicBuilding10 Influence-7|Shared laboratories and civic workshops weaken the prestige of individual patrons.
ScientificRivalry|Scientific Rivalry|Science and Technology|Research12 Influence8 Happiness-3|Rival institutes race for discoveries, raising prestige and workplace tension.
RapidPrototyping|Rapid Prototyping|Science and Technology|Industry11 Research8 Storage-7|Prototype batches accelerate research but consume warehouse space.
KnowledgePreservation|Knowledge Preservation|Science and Technology|Research8 Storage11 Construction-6|Archives protect plans and tools while slowing approval of new works.
EarlyAdopters|Early Adopters|Science and Technology|Industry10 Research7 Repairs-9|Crews embrace new techniques before replacement parts are common.
TraditionalExpertise|Traditional Expertise|Science and Technology|Repairs15 Industry8 Research-8|Master craftspeople pass down durable methods but resist unfamiliar theories.
OpenResearch|Open Research|Science and Technology|Research12 Trade8 Influence-8|Publishing discoveries fosters trade but surrenders some national distinction.
FieldResearchers|Field Researchers|Science and Technology|Research9 Foraging12 CivicBuilding-7|Field researchers document wild foods and spend less time building institutions.
ExceptionalTeachers|Exceptional Teachers|Science and Technology|Training10 Research11 Growth-6|Extended apprenticeships prepare recruits and scholars but delay family formation.
MechanicallyGifted|Mechanically Gifted|Science and Technology|Repairs15 IronMining8 Foraging-7|Tinkerers keep iron equipment working and leave less time to gather wild foods.
AstronomicalCuriosity|Astronomical Curiosity|Science and Technology|Research9 Sailing11 Industry-6|Star tables speed navigation while observatories compete with workshops.
NaturalPhilosophers|Natural Philosophers|Science and Technology|Research9 Harvest10 IronMining-6|Natural historians record harvests and discourage disturbance of ore beds.
AdaptiveTechnology|Adaptive Technology|Science and Technology|Research8 Repairs10 Training-5 LowReserves:Industry10|Researchers adapt equipment to available supplies, especially when funds run thin.
InterdisciplinaryScholars|Interdisciplinary Scholars|Science and Technology|Research10 Industry9 Training-7|Cross-trained scholars share methods with factories and spend less time drilling.
FamilyOriented|Family Oriented|Society|Growth13 Housebuilding9 Trade-8|Families build homes together and draw workers away from markets.
Communal|Communal|Society|Happiness4 Recovery8 TaxDiscontent6|Shared care lifts spirits while increasing sensitivity to its tax burden.
Individualistic|Individualistic|Society|Trade9 Scouting9 CivicBuilding-9|Independent ventures prosper while communal projects wait.
HighlyCompetitive|Highly Competitive|Society|Training9 Industry10 Happiness-3|Workshops and drill yards chase records under constant pressure.
Cooperative|Cooperative|Society|Construction8 Hauling9 Trade-6|Crews pool carts and labour instead of competing for customers.
Compassionate|Compassionate|Society|Recovery14 Happiness3 Damage-6|Caregivers heal neighbours quickly and discourage harsh combat.
ProudHeritage|Proud Heritage|Society|Influence12 CivicBuilding7 Research-7|Heritage halls extend national influence while protecting established ways.
SociallyMobile|Socially Mobile|Society|Growth10 Training7 Storage-8|New households and apprentices move often, limiting their stored possessions.
Hospitable|Hospitable|Society|Happiness4 Trade9 Food-6|Hosts welcome travellers and sell more goods but set aside food for guests.
Reserved|Reserved|Society|TaxDiscontent-12 Research6 Influence-8|Quiet study and tolerable taxes come with a smaller public presence.
IndependentHouseholds|Independent Households|Society|Housebuilding12 Food7 CivicBuilding-8|Families build and feed themselves before contributing to public works.
StrongNeighbourhoods|Strong Neighbourhoods|Society|Housebuilding11 Repairs11 March-6|Neighbourhood teams rebuild quickly but keep defenders near home.
MultigenerationalFamilies|Multigenerational Families|Society|Growth11 Recovery10 Housebuilding-7|Family caregivers share responsibilities while larger homes take longer to build.
CivicParticipation|Civic Participation|Society|CivicBuilding14 Happiness3 Industry-7|Residents leave shifts to build public spaces and take pride in them.
VolunteerCulture|Volunteer Culture|Society|Repairs11 Training10 Materials-6|Volunteer crews practise emergency repairs during gathering time.
RespectForElders|Respect for Elders|Society|Recovery9 TaxDiscontent-8 Growth-5|Elders receive care and mediate disputes while households postpone expansion.
YouthEmpowerment|Youth Empowerment|Society|Growth9 Research8 Upkeep6|Scholarships encourage young families while the army pays more to retain veterans.
NaturalLeadership|Natural Leadership|Society|Influence11 Training8 TaxDiscontent8|Charismatic organisers draw followers and recruits but face demands for accountability.
Optimistic|Optimistic|Society|Happiness5 Growth6 Storage-6|Confidence encourages larger families and lighter reserves.
ResilientCommunities|Resilient Communities|Society|Recovery12 Repairs11 Trade-7 LowTrust:Happiness3|Local relief crews put rebuilding ahead of trade and restore morale during distrust.
Bureaucratic|Bureaucratic|Governance|CivicBuilding14 Storage9 Construction-7|Clerks specialise in civic plans and inventory records while private permits wait.
Decentralised|Decentralised|Governance|Housebuilding11 Foraging9 Influence-9|Local communities build and gather independently of the central authority.
Centralised|Centralised|Governance|Influence12 CivicBuilding8 TaxDiscontent10|Capital projects spread state authority and intensify tax disputes.
TransparentGovernment|Transparent Government|Governance|TaxDiscontent-14 Happiness3 CivicBuilding-8|Open hearings ease resentment but extend public building schedules.
LoyalCitizens|Loyal Citizens|Governance|Influence9 TaxDiscontent-8 Trade-5|Patriotic purchasing builds loyalty but narrows commercial choices.
IndependentThinkers|Independent Thinkers|Governance|Research12 Scouting6 TaxDiscontent8|Independent investigators question both the frontier and public budgets.
PoliticalActivism|Political Activism|Governance|Influence9 Happiness3 Industry-6 HighTax:Happiness-4|Political meetings give citizens a voice and interrupt shifts. High taxes provoke protests.
ConstitutionalTradition|Constitutional Tradition|Governance|TaxDiscontent-11 CivicBuilding9 Training-7|Written guarantees protect taxpayers and limit hurried recruitment.
StrongInstitutions|Strong Institutions|Governance|CivicBuilding14 Recovery8 Upkeep7|Professional institutions support public works and medical care with permanent staff.
FlexibleAdministration|Flexible Administration|Governance|Construction9 Roadworks10 Storage-7|Mobile administrators accelerate works by keeping offices lightly stocked.
PublicAccountability|Public Accountability|Governance|TaxDiscontent-12 Trade7 Construction-7|Spending reviews reassure taxpayers and merchants but delay permits.
LocalAutonomy|Local Autonomy|Governance|FarmBuilding12 Housebuilding11 CivicBuilding-10|Villages direct builders to farms and homes before national offices.
ParticipatoryBudgeting|Participatory Budgeting|Governance|Happiness4 Roadworks9 TaxDiscontent6|Residents choose road improvements and watch the resulting tax bill closely.
CoalitionBuilders|Coalition Builders|Governance|Influence10 Trade8 Training-6|Coalitions extend commercial reach while debating recruitment.
StableSuccession|Stable Succession|Governance|TaxDiscontent-9 Influence8 Research-5|Predictable succession eases tax disputes but entrenches familiar policy.
MeritAppointments|Merit Appointments|Governance|Training9 CivicBuilding11 Happiness-3|Competitive examinations improve public works and training but create disappointed applicants.
Reformist|Reformist|Governance|Research9 CivicBuilding12 Repairs-8|Reform commissions prioritise new institutions over maintaining old ones.
Traditionalist|Traditionalist|Governance|Influence10 Recovery8 Research-7|Customary obligations support neighbours and preserve older methods.
EmergencyPreparedness|Emergency Preparedness|Governance|Storage13 Repairs8 Trade-5 ShortMeals:Hauling10|Emergency stores and repair depots train relief carriers for food shortages.
PragmaticGovernance|Pragmatic Governance|Governance|Industry9 Construction7 Influence-5|Practical administrators favour output over ceremonial prestige.
HunterGatherers|Hunter Gatherers|Food and Survival|Foraging17 Scouting7 Harvest-10|Hunters scout new gathering grounds but tend fewer crops.
SkilledFarmers|Skilled Farmers|Food and Survival|Harvest15 FarmBuilding9 Foraging-9|Cultivation and field construction take precedence over gathering.
ExperiencedFisherfolk|Experienced Fisherfolk|Food and Survival|Sailing12 Foraging9 Harvest-7|Fishing crews read the tides and gather food from the wild rather than farm.
AnimalHusbandry|Animal Husbandry|Food and Survival|FarmBuilding13 Food7 Timber-7|Livestock enclosures improve food production and compete for timber.
EfficientKitchens|Efficient Kitchens|Food and Survival|Food10 Recovery7 Storage-6|Efficient kitchens feed patients promptly and keep smaller pantries.
FoodPreservation|Food Preservation|Food and Survival|Storage15 Food6 Industry-7|Preserving the harvest diverts factory space into food stores.
DiverseDiet|Diverse Diet|Food and Survival|Recovery10 Happiness3 Harvest-6 FullMeals:Growth8|Varied meals aid recovery and encourage families when everyone eats well.
EmergencyForaging|Emergency Foraging|Food and Survival|Foraging8 Hauling6 Harvest-5 ShortMeals:Foraging17|Emergency teams switch from fields to the wild when meals fall short.
SeasonalPlanning|Seasonal Planning|Food and Survival|Harvest10 Storage10 Trade-7|Seasonal reserves keep more of the harvest away from markets.
CommunalFeasts|Communal Feasts|Food and Survival|Happiness5 Influence7 Food-8|Feasts win public affection and prestige by serving extra food.
AgriculturalInnovation|Agricultural Innovation|Food and Survival|Harvest11 Research10 FarmBuilding-8|Crop trials improve harvests while slowing work on farm buildings.
WildFoodKnowledge|Wild Food Knowledge|Food and Survival|Foraging13 Research8 IronMining-8|Naturalists teach foragers to recognise new foods and preserve wild sites.
ExpertBakers|Expert Bakers|Food and Survival|Food9 Trade7 Timber-6|Bakers bring more food and customers to town at the expense of firewood.
OrchardCulture|Orchard Culture|Food and Survival|Harvest12 Happiness3 Quarrying-9|Fruit gardens support happy households but constrain stone extraction.
StrategicGrainReserves|Strategic Grain Reserves|Food and Survival|Storage18 Harvest7 Growth-9|Granaries stockpile grain before supporting new households.
LowWaste|Low Waste|Food and Survival|Food7 Materials5 Hauling-5|Sorting reusable scraps recovers supplies but slows loaded carriers.
SustainableHarvests|Sustainable Harvests|Food and Survival|Foraging8 Harvest9 Industry-6|A mix of gathering and field work protects harvests and limits industrial labour.
RuralExpertise|Rural Expertise|Food and Survival|FarmBuilding14 Repairs9 Roadworks-8|Rural craftspeople repair equipment and build barns before roads.
AdaptableDiet|Adaptable Diet|Food and Survival|Foraging10 Recovery8 Trade-7 ShortMeals:Happiness4|Flexible diets ease distress when common foods become scarce.
CulinaryExcellence|Culinary Excellence|Food and Survival|Trade10 Happiness4 Food-8|Fine cooking draws customers and lifts morale but consumes produce.
Adventurous|Adventurous|Exploration and Environment|Scouting14 March6 Storage-7|Explorers equip light parties and carry little stock.
NomadicTradition|Nomadic Tradition|Exploration and Environment|March10 Hauling8 Housebuilding-12|Mobile camps move quickly and avoid permanent housing.
MountainBorn|Mountain Born|Exploration and Environment|Quarrying15 Scouting8 Roadworks-8|Ridge scouts locate stone, but building mountain roads takes time.
ForestDwellers|Forest Dwellers|Exploration and Environment|Timber12 Foraging10 Quarrying-8|Woodland harvests and gathering take priority over quarries.
CoastalHeritage|Coastal Heritage|Exploration and Environment|Sailing11 Shipbuilding10 Housebuilding-7|Coastal towns train sailors and shipwrights before house builders.
DesertAdaptation|Desert Adaptation|Exploration and Environment|Hauling9 Foraging10 Growth-6|Desert crossings reward resourceful carriers and constrain new settlement.
ColdAdaptation|Cold Adaptation|Exploration and Environment|Storage13 Recovery7 March-6|Winter reserves help the sick while heavy clothing slows marches.
WildernessSurvival|Wilderness Survival|Exploration and Environment|Foraging12 Recovery11 Trade-8|Wilderness remedies sustain isolated households outside commercial networks.
Explorers|Explorers|Exploration and Environment|Scouting16 Sailing7 Fortification-8|Explorers chart distant shores and neglect permanent defences.
NaturalConservationists|Natural Conservationists|Exploration and Environment|Foraging11 Influence6 Timber-12|Protected woodland supports foraging and civic pride while limiting logging.
SustainableBuilders|Sustainable Builders|Exploration and Environment|Repairs12 Housebuilding9 Quarrying-7|Builders reuse fittings and stone in homes instead of cutting fresh blocks.
EfficientWaterUse|Efficient Water Use|Exploration and Environment|Harvest10 Food5 Industry-6 ShortMeals:Harvest9|Irrigation crews protect harvests by rationing industrial water.
WildlifeEnthusiasts|Wildlife Enthusiasts|Exploration and Environment|Scouting9 Foraging9 Timber-8|Wildlife observers survey habitats before gathering and restrict felling.
AntEnthusiasts|Ant Enthusiasts|Exploration and Environment|Research9 Scouting8 Quarrying-7|Colony surveys train patient researchers and scouts while limiting excavation.
GeographicalKnowledge|Geographical Knowledge|Exploration and Environment|Roadworks11 Scouting10 FarmBuilding-7|Route surveys open new roads and compete for rural surveyors.
EnvironmentalAwareness|Environmental Awareness|Exploration and Environment|Recovery8 Harvest8 IronMining-8|Pollution controls protect health and crops but slow iron extraction.
SkilledNavigators|Skilled Navigators|Exploration and Environment|Sailing16 Trade7 March-7|Mariners chart profitable routes and draw recruits from the land forces.
WeatherWatchers|Weather Watchers|Exploration and Environment|Sailing9 Harvest9 Research-6|Local forecasts help sailors and growers but occupy researchers.
LongDistanceTravellers|Long Distance Travellers|Exploration and Environment|Hauling11 March8 Recovery-9|Long journeys keep carriers and armies moving with fewer rest stops.
FrontierSettlers|Frontier Settlers|Exploration and Environment|Housebuilding12 Scouting9 Trade-7|Pioneers build new homes beyond established markets.
Diplomatic|Diplomatic|Diplomacy and Culture|Influence11 Trade6 Damage-6|Negotiators project authority and build markets while avoiding direct confrontation.
Isolationist|Isolationist|Diplomacy and Culture|Storage12 Fortification10 Trade-15|Closed borders encourage reserves and fortifications while restricting trade.
Internationalist|Internationalist|Diplomacy and Culture|Trade12 Sailing8 Influence-6|International exchange expands seaborne trade but dilutes local authority.
CulturalAmbassadors|Cultural Ambassadors|Diplomacy and Culture|Influence11 Trade8 Industry-8|Touring artists carry national prestige and commerce abroad between workshop shifts.
Peacekeepers|Peacekeepers|Diplomacy and Culture|Recovery10 Influence8 Siege-11|Peacekeepers restore local confidence while neglecting siege drills.
SkilledNegotiators|Skilled Negotiators|Diplomacy and Culture|Trade11 TaxDiscontent-6 Training-6|Skilled negotiators secure revenue and settle tax disputes before recruiting.
TrustedPartners|Trusted Partners|Diplomacy and Culture|Trade10 Hauling7 Upkeep5|Dependable delivery contracts support markets while raising the cost of army supply.
AllianceBuilders|Alliance Builders|Diplomacy and Culture|Influence10 Shipbuilding8 TaxDiscontent7|Joint naval commitments extend reach and provoke budget disputes.
Cosmopolitan|Cosmopolitan|Diplomacy and Culture|Growth9 Trade9 Influence-6|Diverse trading towns draw families but dilute central influence.
CulturalPreservation|Cultural Preservation|Diplomacy and Culture|CivicBuilding13 Influence7 Industry-8|Preservation grants bring prestige to public buildings and tie up craftspeople.
ArtisticExpression|Artistic Expression|Diplomacy and Culture|Happiness4 Influence8 Materials-7|Artists turn raw materials into works that inspire residents and visitors.
FestivalCulture|Festival Culture|Diplomacy and Culture|Happiness5 Trade6 Training-7|Seasonal festivals fill markets and interrupt drills.
ReligiousDevotion|Religious Devotion|Diplomacy and Culture|Recovery8 Influence11 Trade-8|Religious duties fund local care and lend authority while reducing market time.
ReligiousTolerance|Religious Tolerance|Diplomacy and Culture|Happiness4 TaxDiscontent-7 Influence-5|Freedom of belief eases civic friction and limits official influence.
MusicalTradition|Musical Tradition|Diplomacy and Culture|Training8 Happiness4 Industry-7|Musicians set the pace for drills and celebrations while workshops wait.
Storytellers|Storytellers|Diplomacy and Culture|Influence9 Scouting8 Research-5|Travellers spread news and local knowledge through stories instead of formal study.
ArchitecturalPrestige|Architectural Prestige|Diplomacy and Culture|CivicBuilding15 Influence7 Housebuilding-8|Monumental public commissions draw builders away from housing.
NationalPride|National Pride|Diplomacy and Culture|Happiness3 Influence12 TaxDiscontent8|National celebrations foster pride and attract scrutiny of public spending.
CulturalCuriosity|Cultural Curiosity|Diplomacy and Culture|Research9 Trade8 Fortification-7|Visiting teachers and traders share ideas in open towns.
HospitalityTradition|Hospitality Tradition|Diplomacy and Culture|Growth9 Happiness3 Food-7|Guests often settle with their hosts, increasing the demand for meals.
MarathonWorkers|Marathon Workers|Specialised Traits|Construction10 Hauling9 Recovery-9|Endurance crews finish long jobs with less time to recuperate.
PrecisionCraftsmen|Precision Craftsmen|Specialised Traits|Industry12 Repairs9 Construction-6|Careful fabrication yields dependable parts but slows assembly on site.
MasterBuilders|Master Builders|Specialised Traits|Construction13 Repairs8 Materials-8|Master builders finish projects quickly and require a reliable supply of materials.
UrbanPlanners|Urban Planners|Specialised Traits|Housebuilding14 Roadworks10 FarmBuilding-10|Planners reserve construction crews for housing and streets.
RuralCommunities|Rural Communities|Specialised Traits|FarmBuilding12 Harvest10 CivicBuilding-10|Rural districts build working farms before administrative centres.
MaritimeEngineers|Maritime Engineers|Specialised Traits|Shipbuilding15 Repairs9 IronMining-7|Marine engineers repair docks and build ships at the expense of mining shifts.
IndustrialExpertise|Industrial Expertise|Specialised Traits|Industry16 IronMining6 Happiness-3|Iron and factory specialists keep demanding production schedules.
Cartographers|Cartographers|Specialised Traits|Scouting14 Roadworks8 Trade-6|Survey parties chart roads while merchants wait for maps.
ProfessionalAthletes|Professional Athletes|Specialised Traits|Training12 Recovery10 Upkeep9|Professional conditioning and recovery staff raise military running costs.
CompetitiveGamingCulture|Competitive Gaming Culture|Specialised Traits|Training10 Research8 Recovery-7|Match analysis sharpens drills and study but lengthens practice sessions.
ClimbingEnthusiasts|Climbing Enthusiasts|Specialised Traits|Scouting12 Recovery7 Hauling-6|Climbers scout difficult ground and practise rescue with light loads.
AnimalLovers|Animal Lovers|Specialised Traits|FarmBuilding11 Happiness3 Industry-6|Care for working animals brings satisfaction and diverts workshop labour.
DedicatedEducators|Dedicated Educators|Specialised Traits|Research13 Training7 TaxDiscontent8|Extra tuition improves study and drills at public expense.
CommunityOrganisers|Community Organisers|Specialised Traits|CivicBuilding12 Hauling7 Trade-7|Community organisers direct carriers to public projects before markets.
ScientificMethod|Scientific Method|Specialised Traits|Research16 Scouting5 Construction-8|Replication and field observation delay the introduction of new building designs.
SpecialistWorkforce|Specialist Workforce|Specialised Traits|Industry13 Materials6 Growth-7|Specialised trades concentrate labour in extraction and manufacturing.
SkilledMechanics|Skilled Mechanics|Specialised Traits|Repairs17 Industry7 Research-8|Mechanics keep factories running by reinforcing familiar methods.
MilitaryFamilies|Military Families|Specialised Traits|Training10 Upkeep-7 Growth-6|Service households prepare and support recruits while delaying expansion.
MerchantFamilies|Merchant Families|Specialised Traits|Trade12 Growth7 CivicBuilding-9|Family trading firms expand their households before funding civic projects.
ExperiencedAdministrators|Experienced Administrators|Specialised Traits|CivicBuilding11 TaxDiscontent-10 Trade-5|Seasoned administrators deliver public works with less tax resentment and fewer merchants.
MainCharacterSyndrome|Main Character Syndrome|Quirky and Experimental Traits|Influence11 Happiness-3 LowTrust:Training15|A single national star attracts attention. Public criticism inspires intensive training.
PlotArmour|Plot Armour|Quirky and Experimental Traits|Recovery13 Upkeep8 LowTrust:Recovery9|Veteran medics rescue survivors of a bad chapter. Fatal wounds remain fatal.
UnderdogMentality|Underdog Mentality|Quirky and Experimental Traits|Training8 Influence-6 LowReserves:Damage11|A lack of prestige encourages hard training and fierce resistance on a shoestring.
LateGameSpecialists|Late Game Specialists|Quirky and Experimental Traits|Research7 Foraging-7 Late:Industry18|Industrial specialists sacrifice early gathering for a manufacturing surge from Age 11.
EarlyGameSpecialists|Early Game Specialists|Quirky and Experimental Traits|Research-6 Foraging9 Early:Construction14|Frontier builders race through the opening Ages but neglect longer studies.
ExtremelyStubborn|Extremely Stubborn|Quirky and Experimental Traits|Fortification13 March-7 LowTrust:TowerDamage14|Defenders refuse to move and man the towers when public confidence collapses.
Perfectionists|Perfectionists|Quirky and Experimental Traits|Repairs16 Construction-9 FullMeals:Industry12|Inspectors slow assembly in exchange for exceptional maintenance and well-fed precision crews.
Workaholics|Workaholics|Quirky and Experimental Traits|Industry14 Happiness-5 Surplus:Construction11|Teams build and manufacture relentlessly when well financed, wearing down morale.
Procrastinators|Procrastinators|Quirky and Experimental Traits|Construction-9 Happiness4 LowTrust:Repairs19|Deferred maintenance buys leisure until complaints force emergency repairs.
NightOwls|Night Owls|Quirky and Experimental Traits|Industry10 Recovery-6 Surplus:Industry8|Night shifts shorten sleep and expand further when extra wages are affordable.
EarlyRisers|Early Risers|Quirky and Experimental Traits|Harvest11 Trade-6 FullMeals:Hauling9|Early work fills carts before market opening, especially after a full breakfast.
DramaticPersonalities|Dramatic Personalities|Quirky and Experimental Traits|Influence13 TaxDiscontent10 HighTrust:Happiness4|Public dramas attract an audience that celebrates success and protests taxes.
MemeCulture|Meme Culture|Quirky and Experimental Traits|Influence9 Research-6 LowTax:Trade10|Cheap jokes travel quickly. Low taxes turn attention into sales.
HeroWorship|Hero Worship|Quirky and Experimental Traits|Training11 TaxDiscontent8 HighTrust:Infantry10|Admiration for champions fills drill yards and inspires confident infantry.
RidiculouslyCompetitive|Ridiculously Competitive|Quirky and Experimental Traits|Training12 Happiness-4 HighTrust:Industry12|Supporters demand new records, bringing their enthusiasm into workshops when trust is high.
AccidentalGeniuses|Accidental Geniuses|Quirky and Experimental Traits|Research12 Industry-6 LowReserves:Research11|Improvising on a thin budget uncovers unexpected discoveries and disrupts production.
ChaoticCreativity|Chaotic Creativity|Quirky and Experimental Traits|Research9 Construction-8 LowTax:Industry13|Lightly taxed workshops test unusual designs without settling on standard building plans.
AgainstAllOdds|Against All Odds|Quirky and Experimental Traits|Recovery8 Trade-6 ShortMeals:Damage11|When food runs short, merchants volunteer to support a last military push.
SomehowItWorks|Somehow It Works|Quirky and Experimental Traits|Repairs9 Materials-5 LowReserves:Construction13|Crews improvise repairs from spare material and finish stalled builds on tight budgets.
OneMoreTurn|One More Turn|Quirky and Experimental Traits|Construction7 Recovery-6 FullMeals:Research11|Well-fed workers put in an extra study session at the expense of rest.
""";

    private const string SynergyDefinitions = """
Militaristic|VeteranCulture|Recovery7|Veterans' association
FamilyOriented|AgriculturalInnovation|Harvest6|Inherited crop records
CompetitiveGamingCulture|RidiculouslyCompetitive|Training7|Ranked practice ladder
ScientificMethod|AntEnthusiasts|Research7|Ant colony observatory
ClimbingEnthusiasts|UnderdogMentality|Scouting8|First ascent club
StrategicPatience|DefensiveSpecialists|TowerDamage7|Defensive contingency plans
NightOwls|IndustrialExpertise|Industry6|Overnight factory rotation
Resourceful|LowWaste|Materials5|By-product exchange
Isolationist|SelfSufficient|Industry7|Domestic substitutes
MainCharacterSyndrome|HeroWorship|Influence6|Rival heroes
Industrious|PrecisionCraftsmen|Repairs7|Toolroom apprenticeships
Frugal|HouseholdSavings|TaxDiscontent-5|Household rainy-day funds
CommerciallyMinded|Cosmopolitan|Trade5|Cosmopolitan market halls
Entrepreneurial|RapidPrototyping|Industry6|Prototype workshops
Resourceful|SkilledMechanics|Repairs6|Cannibalised spares
WealthAccumulators|StrategicStockpilers|Storage7|Long-term reserves
IndependentTraders|SkilledNavigators|Sailing7|Independent merchant charts
ExportSpecialists|MaritimeEngineers|Shipbuilding6|Export shipyards
DomesticMarketFocus|Cooperative|Hauling5|Cooperative market runs
BargainHunters|SkilledNegotiators|Trade5|Collective bargaining
FinancialDiscipline|PublicAccountability|TaxDiscontent-6|Open expenditure books
CollectivistOwnership|Communal|Housebuilding7|Community land trusts
LuxuryConsumers|ArtisticExpression|Influence6|Patronage of the arts
SelfSufficient|SkilledFarmers|FarmBuilding7|Subsistence gardens
OpportunisticInvestors|CreditEconomy|Trade6|Venture lending
HouseholdSavings|MultigenerationalFamilies|Growth6|Extended-family deposits
InfrastructureInvestors|UrbanPlanners|Roadworks7|Boulevard commissions
EfficientAdministration|MeritAppointments|CivicBuilding7|Public service examinations
CreditEconomy|MerchantFamilies|Hauling6|Merchant credit notes
StrategicStockpilers|StrategicGrainReserves|Storage6|Strategic granaries
ProfessionalSoldiers|ExperiencedOfficers|Training6|Officer academy
CitizenMilitia|MilitaryFamilies|Infantry7|Muster families
DefensiveSpecialists|CoastalDefenders|Fortification8|Breakwater garrisons
AggressiveCommanders|RapidMobilisation|March5|Flying columns
TacticalDiscipline|ExpertArchers|Archery7|Volley discipline
CavalryTradition|NomadicTradition|Scouting8|Mounted wayfinders
SiegeEngineers|MasterBuilders|Siege8|Sappers' school
MountainFighters|MountainBorn|Infantry7|Ridge companies
ForestFighters|ForestDwellers|Archery7|Woodland blinds
MartialHonour|NationalPride|Training6|Guard of honour
FlexibleFormations|LogisticsFirst|March6|Mobile columns
LastStand|AgainstAllOdds|TowerDamage8|Last redoubt
Curious|Adventurous|Scouting6|Field notebooks
Inventive|MechanicallyGifted|Industry7|Machine patents
Experimental|ChaoticCreativity|Research6|Workshop accidents
AcademicExcellence|DedicatedEducators|Research6|Endowed chairs
PracticalEngineering|SkilledMechanics|Repairs8|Engineers' guild
IndependentResearchers|IndependentThinkers|Research6|Independent journals
CollaborativeResearch|InterdisciplinaryScholars|Research6|Shared reading rooms
ScientificRivalry|HighlyCompetitive|Influence5|Discovery prizes
KnowledgePreservation|CulturalPreservation|CivicBuilding7|National archives
EarlyAdopters|AdaptiveTechnology|Industry6|Testing lines
TraditionalExpertise|Traditionalist|Repairs8|Master craft registers
OpenResearch|Internationalist|Research7|Open lectures
FieldResearchers|WildFoodKnowledge|Foraging7|Botanical field guides
ExceptionalTeachers|YouthEmpowerment|Training6|Youth apprenticeships
AstronomicalCuriosity|SkilledNavigators|Sailing8|Celestial navigation
NaturalPhilosophers|EnvironmentalAwareness|Harvest7|Soil surveys
FamilyOriented|IndependentHouseholds|Housebuilding6|Starter homes
Communal|StrongNeighbourhoods|Recovery6|Street kitchens
Individualistic|IndependentThinkers|Trade6|Independent publishing
HighlyCompetitive|ProfessionalAthletes|Training7|Athletics meets
Cooperative|VolunteerCulture|Repairs7|Mutual rebuilding
Compassionate|Peacekeepers|Recovery7|Field hospitals
ProudHeritage|ArchitecturalPrestige|Influence6|Heritage walks
SociallyMobile|MeritAppointments|Growth5|Scholarship families
Hospitable|HospitalityTradition|Trade6|Travellers' inns
Reserved|Isolationist|Storage6|Quiet provisioning
StrongNeighbourhoods|CommunityOrganisers|CivicBuilding7|Block committees
MultigenerationalFamilies|RespectForElders|Recovery6|Family nursing
CivicParticipation|ParticipatoryBudgeting|TaxDiscontent-6|Open budget sessions
VolunteerCulture|EmergencyPreparedness|Repairs8|Civil response brigades
NaturalLeadership|ConstitutionalTradition|Influence6|Public inauguration
Optimistic|ResilientCommunities|Happiness2|Recovery celebrations
Bureaucratic|StrongInstitutions|CivicBuilding7|Permanent planning office
Decentralised|LocalAutonomy|FarmBuilding7|Village charters
Centralised|FlexibleAdministration|Roadworks6|National road commission
TransparentGovernment|PublicAccountability|TaxDiscontent-6|Citizens' audit
LoyalCitizens|StableSuccession|Happiness2|Peaceful succession
PoliticalActivism|Reformist|Influence5|Public petitions
ConstitutionalTradition|StableSuccession|TaxDiscontent-5|Orderly transition
StrongInstitutions|ExperiencedAdministrators|CivicBuilding6|Municipal standards
FlexibleAdministration|PragmaticGovernance|Construction5|Fast-track permits
ParticipatoryBudgeting|CommunityOrganisers|Housebuilding7|Community housing vote
CoalitionBuilders|AllianceBuilders|Influence6|Allied delegations
EmergencyPreparedness|EmergencyForaging|Foraging8|Relief expeditions
HunterGatherers|WildFoodKnowledge|Foraging7|Seasonal tracking
SkilledFarmers|AgriculturalInnovation|Harvest6|Seed trials
ExperiencedFisherfolk|CoastalHeritage|Sailing7|Tidal pilots
AnimalHusbandry|AnimalLovers|Food5|Humane livestock care
EfficientKitchens|ExpertBakers|Food5|Shared bread ovens
FoodPreservation|StrategicGrainReserves|Storage7|Preserved grain depots
DiverseDiet|AdaptableDiet|Recovery6|Balanced rations
SeasonalPlanning|WeatherWatchers|Harvest6|Seasonal almanacs
CommunalFeasts|FestivalCulture|Happiness2|Festival tables
OrchardCulture|NaturalConservationists|Harvest7|Protected fruit groves
LowWaste|SustainableBuilders|Repairs7|Reclaimed fittings
SustainableHarvests|EnvironmentalAwareness|Foraging7|Rotating foraging grounds
RuralExpertise|RuralCommunities|FarmBuilding7|Village barn raising
CulinaryExcellence|HospitalityTradition|Trade6|Guest menus
Adventurous|SkilledNavigators|Scouting7|Horizon patrols
NomadicTradition|LongDistanceTravellers|March7|Seasonal migration maps
MountainBorn|ClimbingEnthusiasts|Scouting8|High pass expeditions
ForestDwellers|WildFoodKnowledge|Foraging7|Woodland larders
CoastalHeritage|SkilledNavigators|Sailing7|Harbour pilotage
DesertAdaptation|EfficientWaterUse|Growth5|Cistern settlements
ColdAdaptation|FoodPreservation|Storage7|Winter root cellars
WildernessSurvival|EmergencyForaging|Recovery7|Wilderness first aid
Explorers|GeographicalKnowledge|Scouting8|Continental surveys
NaturalConservationists|WildlifeEnthusiasts|Foraging6|Wildlife corridors
SustainableBuilders|EnvironmentalAwareness|Housebuilding6|Low-impact homes
EfficientWaterUse|AgriculturalInnovation|Harvest6|Precision irrigation
WildlifeEnthusiasts|AntEnthusiasts|Research7|Social insect studies
AntEnthusiasts|CollaborativeResearch|Research6|Colony census teams
GeographicalKnowledge|Cartographers|Roadworks6|Published route atlas
EnvironmentalAwareness|NaturalConservationists|Harvest6|Watershed protection
SkilledNavigators|ExportSpecialists|Sailing7|Tidal route charts
WeatherWatchers|AstronomicalCuriosity|Sailing6|Seasonal star charts
LongDistanceTravellers|LogisticsFirst|Hauling7|Relay depots
FrontierSettlers|IndependentHouseholds|Housebuilding7|Free homesteads
Diplomatic|SkilledNegotiators|Trade6|Treaty concessions
Isolationist|ColdAdaptation|Fortification7|Sheltered winter passes
Internationalist|AllianceBuilders|Influence7|International congress
CulturalAmbassadors|CulturalCuriosity|Influence6|Cultural exchange missions
Peacekeepers|VeteranCulture|Recovery7|Veterans' peace corps
SkilledNegotiators|FinancialDiscipline|TaxDiscontent-6|Budget compromise
TrustedPartners|AllianceBuilders|Trade6|Allied supply contracts
AllianceBuilders|ProfessionalSoldiers|Influence6|Mutual guarantee pact
Cosmopolitan|HospitalityTradition|Growth6|Welcome houses
CulturalPreservation|Storytellers|Influence7|Oral history archives
ArtisticExpression|MusicalTradition|Happiness2|Public performances
FestivalCulture|HospitalityTradition|Trade6|Festival inns
ReligiousDevotion|CommunalFeasts|Influence6|Temple festivals
ReligiousTolerance|Cosmopolitan|Happiness2|Interfaith neighbourhoods
MusicalTradition|TacticalDiscipline|Training6|Marching bands
Storytellers|RespectForElders|Research6|Elder testimony
ArchitecturalPrestige|MasterBuilders|CivicBuilding8|Monumental commissions
NationalPride|HeroWorship|Influence7|Gallery of champions
CulturalCuriosity|Curious|Research7|Visiting scholar lectures
HospitalityTradition|AdaptableDiet|Food5|Flexible guest menus
MarathonWorkers|HighlyCompetitive|Industry7|Shift records
PrecisionCraftsmen|SkilledMechanics|Repairs7|Interchangeable fittings
MasterBuilders|UrbanPlanners|Construction6|Master zoning plans
UrbanPlanners|StrongNeighbourhoods|Housebuilding7|Shared courtyards
RuralCommunities|SkilledFarmers|Harvest6|Village field rotation
MaritimeEngineers|SkilledNavigators|Shipbuilding7|Navigator trials
IndustrialExpertise|MechanicallyGifted|Industry6|Machine workshops
Cartographers|Explorers|Scouting7|Exploration charts
ProfessionalAthletes|ClimbingEnthusiasts|Recovery7|Climbing physiotherapy
CompetitiveGamingCulture|TacticalDiscipline|Training6|Team practice routines
ClimbingEnthusiasts|WildernessSurvival|Scouting6|Backcountry ascents
AnimalLovers|WildlifeEnthusiasts|Recovery6|Wildlife rehabilitation
DedicatedEducators|ExceptionalTeachers|Research7|Teacher training colleges
CommunityOrganisers|CivicParticipation|CivicBuilding7|Resident associations
ScientificMethod|Experimental|Research8|Controlled trials
SpecialistWorkforce|IndustrialExpertise|Industry7|Specialist production cells
SkilledMechanics|VolunteerCulture|Construction6|Mobile repair benches
MilitaryFamilies|VeteranCulture|Training7|Regimental households
MerchantFamilies|IndependentTraders|Trade6|Family partnerships
ExperiencedAdministrators|EfficientAdministration|TaxDiscontent-6|Joint audit office
MainCharacterSyndrome|Adventurous|Scouting7|The hero's journey
PlotArmour|AgainstAllOdds|Recovery7|Narrow escape stories
UnderdogMentality|LastStand|Infantry6|Defiant rearguard
LateGameSpecialists|EarlyAdopters|Research7|Technology transfer office
EarlyGameSpecialists|FrontierSettlers|FarmBuilding7|First settlement crews
ExtremelyStubborn|StrategicPatience|Fortification7|Endurance defences
Perfectionists|PrecisionCraftsmen|Industry7|Zero-defect workshops
Workaholics|MarathonWorkers|Construction6|Double-shift crews
Procrastinators|Optimistic|Happiness2|Leisure clubs
NightOwls|AstronomicalCuriosity|Research6|Observatory night watch
EarlyRisers|SkilledFarmers|Harvest7|Sunrise teams
DramaticPersonalities|ArtisticExpression|Influence6|Street theatre
MemeCulture|CompetitiveGamingCulture|Trade6|Tournament merchandise
HeroWorship|NaturalLeadership|Training6|Hall of local heroes
RidiculouslyCompetitive|ScientificRivalry|Research7|Challenge prizes
AccidentalGeniuses|Experimental|Research7|Surprising trial results
ChaoticCreativity|ArtisticExpression|Happiness2|Improvisation festivals
AgainstAllOdds|UnderdogMentality|Recovery7|Comeback coaching
SomehowItWorks|SkilledMechanics|Repairs8|Improvised machinery
OneMoreTurn|Curious|Research6|Midnight study rooms
NomadicTradition|ExperiencedFisherfolk|Scouting8|Outrider caravans
MountainBorn|PracticalEngineering|Roadworks6|Switchback engineers
ForestDwellers|NaturalConservationists|Timber6|Coppice management
CoastalHeritage|DomesticMarketFocus|Sailing6|Coastal fish markets
DesertAdaptation|WildernessSurvival|Foraging7|Oasis route lore
ColdAdaptation|WildernessSurvival|Recovery6|Winter shelters
WildernessSurvival|WildFoodKnowledge|Foraging7|Emergency plant guides
Explorers|LongDistanceTravellers|March6|Expedition pace
NaturalConservationists|AnimalLovers|Happiness2|Sanctuary volunteers
SustainableBuilders|PracticalEngineering|Materials6|Reusable scaffolds
EfficientWaterUse|SkilledFarmers|Food6|Shared irrigation pumps
WildlifeEnthusiasts|FieldResearchers|Research7|Migratory tagging
AntEnthusiasts|DedicatedEducators|Research6|Classroom formicaria
GeographicalKnowledge|LongDistanceTravellers|Hauling6|Route milestones
EnvironmentalAwareness|FieldResearchers|Research6|Habitat inventories
SkilledNavigators|ExceptionalTeachers|Trade7|Navigation schools
WeatherWatchers|Traditionalist|Harvest7|Seasonal forecasts
LongDistanceTravellers|MarathonWorkers|Hauling7|Endurance couriers
FrontierSettlers|CommunityOrganisers|Housebuilding6|Frontier cooperatives
Diplomatic|AllianceBuilders|Influence6|Permanent embassies
Isolationist|StrategicStockpilers|Storage6|Emergency stockyards
Internationalist|KnowledgePreservation|Research7|International journals
CulturalAmbassadors|MusicalTradition|Influence7|Musical delegations
Peacekeepers|DefensiveSpecialists|Fortification7|Neutral fortresses
SkilledNegotiators|IndependentTraders|Trade6|Merchant interpreters
TrustedPartners|PublicAccountability|TaxDiscontent-6|Public contracts register
AllianceBuilders|CoastalDefenders|TowerDamage8|Allied signal towers
Cosmopolitan|LuxuryConsumers|Trade7|Imported luxuries
CulturalPreservation|ArchitecturalPrestige|CivicBuilding6|Historic preservation plans
ArtisticExpression|CulturalPreservation|Research5|Conservation studios
FestivalCulture|MusicalTradition|Happiness2|Summer concerts
ReligiousDevotion|RespectForElders|Recovery6|Elder chaplaincies
ReligiousTolerance|CulturalAmbassadors|Trade5|Pilgrim safe conduct
MusicalTradition|Storytellers|Influence6|Ballads of state
Storytellers|HeroWorship|Happiness2|Heroic epics
ArchitecturalPrestige|UrbanPlanners|Influence6|Capital avenues
NationalPride|ProudHeritage|Influence5|Heritage parade
CulturalCuriosity|FieldResearchers|Research6|Expedition translators
HospitalityTradition|Compassionate|Recovery6|Travellers' hospices
Adventurous|CoastalHeritage|Sailing8|Ocean expeditions
MarathonWorkers|Industrious|Materials6|Long quarry shifts
PrecisionCraftsmen|MechanicallyGifted|Industry6|Calibrated machine tools
MasterBuilders|SustainableBuilders|Repairs7|Salvaged building materials
UrbanPlanners|ParticipatoryBudgeting|Housebuilding7|Neighbourhood planning grants
RuralCommunities|OrchardCulture|Growth6|Orchard homesteads
MaritimeEngineers|CoastalDefenders|Fortification7|Harbour engineers
IndustrialExpertise|SkilledMechanics|Repairs8|Industrial service depots
Cartographers|MountainFighters|March6|Mountain road charts
ProfessionalAthletes|MartialHonour|Infantry6|Service fitness corps
CompetitiveGamingCulture|ScientificMethod|Research7|Match data laboratory
ClimbingEnthusiasts|MountainFighters|March7|Fixed rope lines
AnimalLovers|CavalryTradition|Recovery6|Mounted rescue teams
DedicatedEducators|KnowledgePreservation|Research6|Reference libraries
CommunityOrganisers|Compassionate|Recovery7|Local relief stations
ScientificMethod|AgriculturalInnovation|Harvest7|Controlled field trials
SpecialistWorkforce|ExceptionalTeachers|Training7|Industrial apprenticeships
SkilledMechanics|SiegeEngineers|Siege8|Field artillery workshops
MilitaryFamilies|FamilyOriented|Recovery7|Service dependants' fund
MerchantFamilies|SociallyMobile|Trade7|Shopkeeper scholarships
ExperiencedAdministrators|Bureaucratic|TaxDiscontent-6|Uniform assessment tables
MainCharacterSyndrome|DramaticPersonalities|Happiness2|Celebrity pageants
PlotArmour|FlexibleFormations|Infantry7|Last-second manoeuvres
UnderdogMentality|LoyalCitizens|Influence6|Defiant loyalists
LateGameSpecialists|InterdisciplinaryScholars|Industry7|Applied research institutes
EarlyGameSpecialists|HunterGatherers|Foraging7|Founders' hunting parties
ExtremelyStubborn|MountainFighters|Fortification7|Unyielding strongholds
Perfectionists|ScientificMethod|Research7|Replication studies
Workaholics|RapidPrototyping|Industry6|Overnight prototyping
Procrastinators|StrategicPatience|Upkeep-5|Delayed recruitment drives
NightOwls|MusicalTradition|Happiness2|Moonlit concerts
EarlyRisers|ExperiencedFisherfolk|Food6|Dawn fishing fleets
DramaticPersonalities|PoliticalActivism|Influence6|Pamphlet battles
MemeCulture|Storytellers|Influence7|Travelling satire
HeroWorship|VeteranCulture|Training7|Veterans' lecture circuit
RidiculouslyCompetitive|ProfessionalAthletes|Recovery6|Sports medicine clinics
AccidentalGeniuses|NaturalPhilosophers|Research7|Unplanned discoveries
ChaoticCreativity|Inventive|Industry6|Experimental workshops
AgainstAllOdds|ResilientCommunities|Repairs7|Disaster reconstruction
SomehowItWorks|AdaptiveTechnology|Construction6|Repurposed tools
OneMoreTurn|NightOwls|Research6|After-hours reading clubs
MarriagePortions|FamilyOriented|Growth6|Household dowries
TravellingDiet|CivicParticipation|Influence7|Provincial hearings
InheritedOrchards|OrchardCulture|Harvest8|Grafted heritage trees
ClientsOfTheForum|MerchantFamilies|Trade7|Family sponsorships
PetitionsToTheCrown|TransparentGovernment|TaxDiscontent-6|Open royal petitions
EdictOfPlenty|StrategicGrainReserves|Storage7|Crown grain guarantees
InterrealmBridges|InfrastructureInvestors|Roadworks7|Cross-border road fund
TutorToTheHeir|ExceptionalTeachers|Research7|Royal tutorial college
DynasticAnnals|KnowledgePreservation|Research7|Imperial manuscript library
PortApprentices|MaritimeEngineers|Shipbuilding7|Chartered naval schools
TrialsOfSteel|ProfessionalAthletes|Training8|Palace athletic trials
RoyalCharts|SkilledNavigators|Sailing7|Admiralty pilot books
VotiveGranaries|ReligiousDevotion|Food6|Temple relief kitchens
AuntsGuardianship|MultigenerationalFamilies|Growth6|Extended household care
TravellingArchives|Cartographers|Scouting8|Provincial survey library
SalonDebates|IndependentThinkers|Research7|Private salons
ExperimentalFarms|AgriculturalInnovation|Harvest7|Royal crop trials
FederalPostRoads|LongDistanceTravellers|Hauling7|Interprovincial couriers
ReturnMarch|UnderdogMentality|March6|Exile volunteer columns
VillageGuarantees|LocalAutonomy|Influence7|Local protector councils
OrderOfTheBow|ExpertArchers|Archery7|Archers' confraternity
EstateStewards|ExperiencedAdministrators|TaxDiscontent-6|Estate account books
CourtAstronomers|AstronomicalCuriosity|Research8|Royal star tables
RoyalPatronageOfArts|ArtisticExpression|Influence7|Palace exhibitions
SettlersPatents|FrontierSettlers|Housebuilding7|Annexation land grants
CrimpSpecialists|ClimbingEnthusiasts|Training7|Grip training camps
AnalystDesks|CompetitiveGamingCulture|Research7|Tactical replay studies
TestKitchen|CulinaryExcellence|Food6|Trial tasting menus
StolenCharts|SkilledNavigators|Scouting8|Captured pilot books
ElevatedTramways|UrbanPlanners|Hauling8|Metropolitan transit authority
HeraldsOfTheBlood|ProudHeritage|Influence6|Heraldic registers
DuchySurveys|GeographicalKnowledge|Roadworks7|Provincial route maps
SharedGeneralStaff|ExperiencedOfficers|Training7|Joint officer exercises
CrownConvoys|ExperiencedFisherfolk|Sailing6|Fishing fleet escorts
TempleCoronation|FestivalCulture|Happiness2|Coronation feast
RoyalWeavers|PrecisionCraftsmen|Industry7|Court textile guild
LibraryGuards|DefensiveSpecialists|Fortification6|Archive citadels
RouteSettersGuild|ClimbingEnthusiasts|Scouting7|Regional climbing guides
AcademyTryouts|HighlyCompetitive|Training7|Open trials
RooftopAllotments|EfficientWaterUse|Harvest7|Urban rain gardens
""";
}
