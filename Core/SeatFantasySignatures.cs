namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterFantasySignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.KingdomOfGiants].PairBonus.Add(NationEffect.Construction, 0.12f);
        Governments[Government.FairyCourt].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.ArcaneRepublic].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.EnchantedForest].PairBonus.Add(NationEffect.Foraging, 0.12f);
        Governments[Government.GuildOfHeroes].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.DemonCourt].PairBonus.Add(NationEffect.Influence, 0.11f);
        ReadSignatureGroup(additions,FantasySignatures);
    }

    private const string FantasySignatures = """
AdventurersGuild|QuestNotices|Quest Notices|Scouting17 Influence12 Storage-17|Guild scribes post travel details beside the names of available adventurers.|quest|1|Opening a quest contract
AdventurersGuild|ReturnedParties|Returned Parties|Training17 Recovery12 Materials-17 Milestone:Scouting16|A successful party leaves maps and advice for the next expedition.|quests|After a quest is completed
AdventurersGuild|CampfireCompanions|Campfire Companions|March17 Happiness4 Industry-16 ShortMeals:Foraging16|Adventurers share provisions and stories around a common fire.
AdventurersGuild|WornGearFund|Worn Gear Fund|Repairs18 Storage10 Trade-17 Tools:Materials16|Guild members contribute spare equipment before leaving town.
AlchemistsLodge|FirstFolios|First Folios|Research17 Storage12 Industry-17|Apprentices set aside a clean folio for the lodge's first experiments.|lodge|1|Opening the first alchemy folio
AlchemistsLodge|TransmutationRecords|Transmutation Records|Training17 Materials11 Trade-17 Milestone:Research16|A successful transformation gives the lodge a result that students can compare.|discoveries|After a transformation is discovered
AlchemistsLodge|PhialMerchants|Phial Merchants|Trade17 Hauling12 Timber-17 CommercialStaff:Industry16|Suppliers wrap fragile vessels and return empty cases to the lodge.
AlchemistsLodge|OddmentsCabinets|Oddments Cabinets|Storage18 Foraging10 Growth-17 LowReserves:Materials15|Collectors keep unusual scraps for use in the next transformation.
DragonCourt|DragonAudiences|Dragon Audiences|Influence18 March10 Food-17|Courtiers carry gifts to a guardian's chosen meeting place.|audience|1|Requesting a dragon audience
DragonCourt|TerritorialPacts|Territorial Pacts|Scouting17 Fortification12 Trade-17 Milestone:Influence16|A settled pact tells neighbouring rulers which boundaries the guardian recognises.|pacts|After a guardian agreement is concluded
DragonCourt|ScaleBanners|Scale Banners|Training17 TowerDamage11 Materials-16 Textiles:Happiness5|Keepers fly banners in the colours of each dragon above the wall.
DragonCourt|TributeCaravans|Tribute Caravans|Hauling18 Storage11 Harvest-17 Surplus:Trade16|Carriers reserve wagons for tribute and return with news from distant markets.
DwarvenKingdom|HallFounders|Hall Founders|Quarrying18 CivicBuilding11 Trade-17|Stonecutters choose sound rock before laying out an ancestral chamber.|hall|1|Chartering an ancestral hall
DwarvenKingdom|MasterworkNiches|Masterwork Niches|Storage17 Industry12 Hauling-17 Milestone:Training16|A completed masterwork occupies a teaching niche beside the hall entrance.|masterworks|After a masterwork is completed
DwarvenKingdom|DeepGallerySurveyors|Deep Gallery Surveyors|Scouting17 IronMining12 Food-17 Tools:Construction16|Surveyors trace new galleries from the oldest working faces.
DwarvenKingdom|HearthstoneMasons|Hearthstone Masons|Housebuilding17 Repairs12 March-17 Fuel:Recovery16|Masons keep family quarters warm beneath the mountain.
ElvenCourt|AncientGroveBonds|Ancient Grove Bonds|Foraging17 Influence12 Quarrying-17|Court envoys record which ancient stands each household promises to preserve.|grove|1|Making a landscape bond
ElvenCourt|LivingTreaties|Living Treaties|Research17 Growth11 Timber-17 Milestone:Influence16|An honoured compact gives descendants a precedent for renewing the agreement.|compacts|After a compact is honoured
ElvenCourt|BranchWalkers|Branch Walkers|Scouting17 Archery12 Industry-16 Veterans:March16|Experienced guides train scouts to observe the woodland from above.
ElvenCourt|GenerationalGardens|Generational Gardens|Harvest17 Recovery12 Construction-17 FullMeals:Happiness5|Families tend trees planted by grandparents for the benefit of grandchildren.
OrcWarband|TrialJudges|Trial Judges|Training17 Infantry12 Trade-17|Warband elders agree how to assess a leadership challenge in public.|trial|1|Convening a trial council
OrcWarband|ChallengeMarks|Challenge Marks|Recovery17 Damage11 Research-17 Milestone:Influence16|A recognised trial victory gives the winner a voice at the next gathering.|victories|After a leadership trial is won
OrcWarband|SharedTrophies|Shared Trophies|Happiness5 Training12 Storage-17 Veterans:Infantry16|Veterans display achievements earned by a whole company together.
OrcWarband|MarchingSmiths|Marching Smiths|Repairs17 March12 Timber-17 Steel:Damage15|Smiths travel with the challengers and repair equipment between trials.
SkyMonastery|HighRetreats|High Retreats|CivicBuilding17 Scouting12 Harvest-17|Monks scout an ascent before opening a retreat above the clouds.|retreat|1|Establishing a retreat
SkyMonastery|SummitDeliveries|Summit Deliveries|Hauling18 Training10 Research-17 Milestone:Recovery16|A completed ascent establishes a dependable place for porters to rest.|deliveries|After a shipment reaches the retreat
SkyMonastery|RopeBridges|Rope Bridges|Roadworks17 March12 Materials-17 Textiles:Repairs16|Braided lines span the gaps between steep sections of trail.
SkyMonastery|CloudStores|Cloud Stores|Storage18 Food11 Industry-17 ShortMeals:Foraging16|The monastery sets food aside against days when mist closes the trail.
UndeadDominion|MemorialCharters|Memorial Charters|CivicBuilding17 Influence12 Research-17|Keepers choose a place where families can hear the first ancestral echoes.|memorial|1|Chartering a memorial
UndeadDominion|EchoRegisters|Echo Registers|Storage17 Training12 Materials-17 Milestone:Research16|A recorded echo lets scholars compare present accounts with distant memories.|echoes|After an ancestral echo is recorded
UndeadDominion|LanternVigils|Lantern Vigils|Recovery17 Happiness5 March-17 Fuel:Influence16|Families take turns maintaining a light through the night of remembrance.
UndeadDominion|EchoingWorkshops|Echoing Workshops|Industry17 Repairs12 Timber-17 Tools:Training15|Craftspeople practise the techniques remembered in a master's echo.
WizardCouncil|CollegeFounders|College Founders|Training17 Research13 Growth-17|Founders agree how competing schools will share the first teaching chambers.|school|1|Opening a wizard college
WizardCouncil|WondersIndex|Wonders Index|Storage18 Research11 Influence-17 Milestone:Training16|The first discipline gives students a standard for comparing unfamiliar spells.|disciplines|After a magical discipline is established
WizardCouncil|SpellDebates|Spell Debates|Influence17 Happiness4 Materials-17 TeachingStaff:Research16|Professors challenge each other's theories in public performances.
WizardCouncil|EnchantedStonemasons|Enchanted Stonemasons|Quarrying17 Construction12 Trade-17 Early:CivicBuilding15|Stoneworkers carve the symbols of each college above its entrance.
KingdomOfGiants|GiantCommissions|Giant Commissions|Construction18 Influence10 Trade-17|Delegates negotiate the size of each structure with the giant builders.|monument|1|Commissioning a monument
KingdomOfGiants|CompletedColossi|Completed Colossi|Quarrying17 CivicBuilding12 Timber-17 Milestone:Influence16|A finished monument draws visitors to the kingdom's next undertaking.|monuments|After a monument is completed
KingdomOfGiants|GreatStoneSledges|Great Stone Sledges|Hauling18 Quarrying11 Food-17 Tools:Roadworks16|Carriers reinforce the approach before moving unusually large stones.
KingdomOfGiants|HighScaffoldGuild|High Scaffold Guild|Timber17 Repairs12 Harvest-17 Steel:Construction16|Joiners replace the most heavily loaded timber supports with metal fittings.
KingdomOfGiants|BuilderRations|Builder Rations|Food17 Recovery12 Storage-16 ShortMeals:Foraging16|Crews share large meals during the most demanding lifts.
KingdomOfGiants|MonumentQuays|Monument Quays|Shipbuilding17 Hauling12 Industry-17 CommercialStaff:Sailing16|Shipwrights fit heavy cargo boats for stone too large to travel by cart.
KingdomOfGiants|GiantMeasures|Giant Measures|Research17 Training12 Hauling-17 TeachingStaff:Materials16|Students practise converting giant measurements into plans that local builders can use.
KingdomOfGiants|PublicForecourts|Public Forecourts|CivicBuilding17 Happiness5 Growth-16 Surplus:Trade15|The kingdom leaves open space for markets below its largest monuments.
FairyCourt|SeasonalParleys|Seasonal Parleys|Influence17 Foraging12 Trade-17|Envoys bring gifts of the current season to a meeting with the woodland court.|parley|1|Negotiating a seasonal bargain
FairyCourt|PromisesRemembered|Promises Remembered|Research17 Recovery11 Growth-17 Milestone:Happiness5|A promise kept gives households confidence in the court's next bargain.|bargains|After a seasonal promise is kept
FairyCourt|DewCollectors|Dew Collectors|Food17 March12 Timber-17 ShortMeals:Foraging17|Early walkers gather the morning gifts left by the spirits.
FairyCourt|PetalCloaks|Petal Cloaks|Trade17 Scouting11 Storage-17 Textiles:Influence15|Weavers exchange delicate clothing at the woodland markets.
FairyCourt|LeafCalendars|Leaf Calendars|Research17 Harvest12 Materials-17 Early:Training16|The court teaches young envoys to read the seasons in changing leaves.
FairyCourt|DanceRings|Dance Rings|Happiness5 Recovery12 Timber-17 FullMeals:Growth16|Residents leave woodland circles clear for a dance after the harvest.
FairyCourt|SmallGiftBoxes|Small Gift Boxes|Storage17 Industry12 Trade-16 Tools:Repairs16|Makers prepare tiny cases for the gifts each spirit expects.
FairyCourt|ChangingTerms|Changing Terms|TaxDiscontent-15 Influence12 Research-17 LowTrust:Happiness5|Courtiers explain unexpected obligations before requesting further gifts.
ArcaneRepublic|ArcaneAssemblies|Arcane Assemblies|Influence17 Research12 Storage-17|Representatives agree how to hear the petition of a new spell user.|assembly|1|Convening the arcane assembly
ArcaneRepublic|LicensedPowers|Licensed Powers|Training17 Industry12 Growth-17 Milestone:Influence16|The first licence gives future applicants an example of recognised practice.|licences|After a magical power is licensed
ArcaneRepublic|SpellAppeals|Spell Appeals|TaxDiscontent-15 Research11 Industry-17 LowTrust:Recovery16|The republic hears claims that a rule burdens ordinary households unfairly.
ArcaneRepublic|PracticeChambers|Practice Chambers|CivicBuilding17 Training13 Timber-16 TeachingStaff:Research16|Teachers reserve a chamber for demonstrating permitted magical arts.
ArcaneRepublic|WardInspectors|Ward Inspectors|Fortification17 Repairs12 March-17 Tools:Storage15|Inspectors check protective marks on walls and the materials needed to renew them.
ArcaneRepublic|CommonIncantations|Common Incantations|Training17 Happiness4 Research-17 Early:Influence16|Novices begin with simple civic rites known to every district.
ArcaneRepublic|CharmedWorkshops|Charmed Workshops|Industry17 Materials12 Storage-17 IndustrialStaff:Repairs16|Guilds keep a record of approved enchantments used around worn machinery.
ArcaneRepublic|EnvoyExemptions|Envoy Exemptions|March17 Trade12 Influence-17 CommercialStaff:Hauling16|Visiting envoys can bring approved goods through the licensing office more quickly.
EnchantedForest|WoodlandListeners|Woodland Listeners|Scouting17 Foraging12 Growth-17|Listeners return to the same clearing to hear how the forest has changed.|listen|1|Communing with the woodland
EnchantedForest|ConservedSeasons|Conserved Seasons|Harvest17 Recovery12 Timber-17 Milestone:Influence16|A season of careful gathering wins the confidence of neighbouring woodland families.|cycles|After a season is conserved
EnchantedForest|HiddenFruitPaths|Hidden Fruit Paths|Food17 March12 Industry-17 ShortMeals:Foraging17|Guides follow winding paths to fruit groves when stored food runs short.
EnchantedForest|FallenBranchGuild|Fallen Branch Guild|Timber17 Materials12 Construction-17 LowReserves:Repairs15|Carpenters gather fallen branches before requesting living wood.
EnchantedForest|SpringwaterSongs|Springwater Songs|Happiness5 Recovery12 Trade-16 FullMeals:Training15|Families teach their children the songs that mark reliable springs.
EnchantedForest|LivingBoundaries|Living Boundaries|Influence17 Scouting12 Quarrying-17 LowTrust:TaxDiscontent-16|Wardens negotiate where new fields may reach the edge of the trees.
EnchantedForest|RootShelters|Root Shelters|Housebuilding17 Storage12 March-17 Displaced:Recovery15|Root hollows provide temporary space for families moving into the forest.
EnchantedForest|GroveObservatories|Grove Observatories|Research17 Training12 Timber-17 TeachingStaff:Scouting16|Students compare the movements of small animals with the moods of the woodland.
GuildOfHeroes|ChampionRolls|Champion Rolls|Training17 Influence12 Storage-17|The guild records the skills of each applicant before assigning a patron.|guild|1|Registering champions
GuildOfHeroes|DeedTablets|Deed Tablets|Research17 CivicBuilding12 Trade-17 Milestone:Influence17|The first completed deed gives new champions a public standard to match.|deeds|After a champion completes an assignment
GuildOfHeroes|SquireHouses|Squire Houses|Housebuilding17 Training12 Industry-17 Veterans:Recovery16|Veterans offer young assistants a place to live and practise.
GuildOfHeroes|RoadsideErrands|Roadside Errands|March17 Hauling12 Harvest-17 Early:Scouting16|New members learn distant roads on simple delivery assignments.
GuildOfHeroes|HonourFeasts|Honour Feasts|Happiness5 Food12 Trade-17 FullMeals:Growth16|Residents host a common meal when a champion returns.
GuildOfHeroes|ArmourStewards|Armour Stewards|Repairs17 Infantry12 Timber-17 Steel:Damage16|Guild smiths restore the equipment carried between assignments.
GuildOfHeroes|TownDefenders|Town Defenders|TowerDamage17 Training12 Trade-17 Mobilised:Fortification16|Experienced champions take turns teaching local watches.
GuildOfHeroes|ChampionCorrespondents|Champion Correspondents|Influence17 Research12 Food-17 CommercialStaff:March15|Travelling agents bring news of distant assignments to the guild.
DemonCourt|InfernalClerks|Infernal Clerks|Research17 Storage12 Trade-17|Clerks display the promised payment beside every later obligation.|ledger|1|Opening the infernal register
DemonCourt|SettledBargains|Settled Bargains|Training17 Recovery12 Storage-17 Milestone:Influence16|A settled contract gives future negotiators a record of the final cost.|settled|After a contract is settled
DemonCourt|DueDateBells|Due Date Bells|March17 Hauling12 Happiness-5 Arrears:Trade16|Couriers ring bells to warn debtors of approaching deadlines.
DemonCourt|ClauseReaders|Clause Readers|TaxDiscontent-15 Research12 Industry-17 TeachingStaff:Training16|Tutors compare the wording of bargains with the obligations they create.
DemonCourt|AshVaults|Ash Vaults|Storage18 Materials11 Influence-17 LowReserves:Recovery15|The court sets goods aside for claims that will mature in leaner times.
DemonCourt|CoolingChambers|Cooling Chambers|CivicBuilding17 Recovery12 Timber-17 Fuel:Repairs16|Public chambers provide a quiet space away from the court's furnaces.
DemonCourt|PublicWitnessRings|Public Witness Rings|Influence17 Happiness4 Research-17 LowTrust:TaxDiscontent-15|Residents hear the terms read aloud before a household signs.
DemonCourt|UnboundArtisans|Unbound Artisans|Repairs17 Industry12 Trade-17 Tools:Materials16|Craftspeople retain a common stock of tools outside their individual contracts.
""";
}
