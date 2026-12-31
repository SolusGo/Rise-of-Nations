namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterKinshipSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.TribalConfederacy].PairBonus.Add(NationEffect.Training, 0.09f);
        Governments[Government.ElderCouncil].PairBonus.Add(NationEffect.Research, 0.1f);
        Governments[Government.MatriarchalClan].PairBonus.Add(NationEffect.Growth, 0.09f);
        Governments[Government.WarriorTribe].PairBonus.Add(NationEffect.Infantry, 0.08f);
        Governments[Government.HunterCouncil].PairBonus.Add(NationEffect.Foraging, 0.1f);
        Governments[Government.GathererConfederation].PairBonus.Add(NationEffect.Foraging, 0.09f);
        Governments[Government.RiverClanSociety].PairBonus.Add(NationEffect.Sailing, 0.09f);
        Governments[Government.AncestralFellowship].PairBonus.Add(NationEffect.Influence, 0.09f);
        Governments[Government.SacredGroveCouncil].PairBonus.Add(NationEffect.Happiness, 3f);
        Governments[Government.KinshipFederation].PairBonus.Add(NationEffect.Growth, 0.09f);
        Governments[Government.SeasonalCouncil].PairBonus.Add(NationEffect.Harvest, 0.09f);
        Governments[Government.GreatGatheringSociety].PairBonus.Add(NationEffect.Influence, 0.1f);
        Governments[Government.MountainClanCompact].PairBonus.Add(NationEffect.Hauling, 0.1f);
        Governments[Government.CoastalClanLeague].PairBonus.Add(NationEffect.Sailing, 0.1f);
        Governments[Government.OralTraditionCouncil].PairBonus.Add(NationEffect.Research, 0.1f);
        Governments[Government.GiftEconomySociety].PairBonus.Add(NationEffect.Trade, 0.09f);
        ReadSignatureGroup(additions,KinshipSignatures);
    }

    private const string KinshipSignatures = """
TribalCouncil|FeastMediators|Feast Mediators|Happiness4 Influence9 Food-10 HighTrust:TaxDiscontent-12|Trusted hosts settle disputes over contributions while families share a generous supper.|feast|1|Convening a feast
TribalCouncil|FamilyWorkPledges|Family Work Pledges|Housebuilding13 Repairs11 Harvest-11|Families promise labour to one another's homes even during fieldwork.
TribalCouncil|ClanGuestRights|Clan Guest Rights|Growth12 Trade8 Storage-11|Each household keeps rooms open for visiting relatives and their goods.
TribalCouncil|JointHuntingClaims|Joint Hunting Claims|Foraging14 Scouting9 Influence-11|Related families mark their own gathering routes before submitting them to council.
HighlandClans|BoundaryCairns|Boundary Cairns|Scouting13 Quarrying11 Construction-10|Stonecutters and guides leave building crews to mark disputed ridgelines.|survey|1|Surveying a boundary
HighlandClans|ReciprocalWatchfires|Reciprocal Watchfires|TowerDamage15 Fortification8 Timber-11|Neighbouring clans maintain fuel stacks for the common defence of their passes.
HighlandClans|PastureArbitration|Pasture Arbitration|Food13 TaxDiscontent-10 March-12 LowTrust:Happiness4|Pausing a muster to hear grazing claims can reconcile disgruntled families.
HighlandClans|ValleySureties|Valley Sureties|Trade12 Storage11 Influence-10|Households guarantee safe passage for goods across disputed land under local authority.
TundraCommune|ShelterLiningGuild|Shelter Lining Guild|Housebuilding15 Recovery9 Trade-11|Specialists reserve hides and woven mats for warm sleeping quarters before the exchange.|shelter|2|Insulating a shelter
TundraCommune|SharedFuelRounds|Shared Fuel Rounds|Timber14 Hauling10 Training-11 LowReserves:Recovery11|Neighbours carry fuel to distant homes and keep sickrooms warm when money is scarce.
TundraCommune|ThawInventory|Thaw Inventory|Storage15 Materials10 March-11|Travellers sort winter equipment for reuse before moving camp.
TundraCommune|WinterMealPartners|Winter Meal Partners|Food14 Happiness3 Foraging-10 ShortMeals:Hauling13|Households share cooking shifts and send food ahead to shelters facing shortages.
WetlandCompact|LeveeCrews|Levee Crews|Repairs16 Fortification9 FarmBuilding-12|Each settlement supplies work parties to strengthen flood banks before expanding its fields.|levee|2|Building a levee
WetlandCompact|WaterTurns|Water Turns|Harvest14 TaxDiscontent-8 Industry-10|Households share irrigation hours even when workshops must wait for water.
WetlandCompact|RisingWaterSignals|Rising Water Signals|Scouting13 Recovery10 Timber-10|Marked poles and watch huts let families raise an early alarm along the channels.
WetlandCompact|CommonDrainageCut|Common Drainage Cut|Construction13 Hauling11 Foraging-12 ShortMeals:Harvest12|New channels serve fields and freight at the expense of wild gathering grounds.
TribalConfederacy|MusterCircles|Muster Circles|Training13 Infantry11 Trade-10|Contingents meet to practise together before opening their trading grounds.|muster|1|Convening a muster
TribalConfederacy|HostTribeRotation|Host Tribe Rotation|Influence12 Roadworks10 Storage-12|Each host improves the approaches and opens its stores for visiting leaders.
TribalConfederacy|SharedDrumCalls|Shared Drum Calls|March13 Training9 Recovery-10|Common signals bring scattered contingents together with little time for rest.
TribalConfederacy|CeremonialEscorts|Ceremonial Escorts|Scouting12 Archery12 Upkeep11|Skilled archers guide visiting delegates through unfamiliar country for a service allowance.
TribalConfederacy|IndependentCampRights|Independent Camp Rights|Growth12 Housebuilding11 Influence-12|Constituent tribes establish their own quarters without seeking a common ruling.
TribalConfederacy|FederatedGrainGifts|Federated Grain Gifts|Food12 Storage13 Trade-12 ShortMeals:Hauling15|Members hold promised grain back from sale and transport it to partners facing shortages.
TribalConfederacy|PledgeWitnesses|Pledge Witnesses|TaxDiscontent-10 Happiness4 Research-10 HighTrust:Influence12|Trusted witnesses preserve the terms of shared obligations instead of studying new proposals.
TribalConfederacy|CommonRepairSeason|Common Repair Season|Repairs16 Materials10 Industry-11|Members bring tools and supplies to restore one another's meeting grounds.
ElderCouncil|ApprenticePairs|Apprentice Pairs|Research15 Training9 Industry-12|An elder and a younger worker leave production together to practise a difficult craft.|apprentice|1|Recruiting an apprentice
ElderCouncil|WalkingHistories|Walking Histories|Scouting14 Influence8 March-11|Elders lead deliberate walks through the places named in boundary accounts.
ElderCouncil|CareHouseSeats|Care House Seats|Recovery15 CivicBuilding10 TaxDiscontent12|Public contributions keep members in care connected to the council chamber.
ElderCouncil|SeasonalMemory|Seasonal Memory|Harvest15 Foraging9 Trade-11 ShortMeals:Food11|Older residents recall which wild foods sustained households after poor crops.
ElderCouncil|IntergenerationalHomes|Intergenerational Homes|Housebuilding14 Growth9 Storage-10|Several generations share a compound with living quarters in place of private stores.
ElderCouncil|DemonstrationBenches|Demonstration Benches|Repairs14 Industry11 Materials-12|Retired artisans dismantle useful tools to teach apprentices how to restore them.
ElderCouncil|NamedSuccessors|Named Successors|Influence12 Research9 Training-10 HighTrust:CivicBuilding13|Respected elders entrust their records to students who will organise future council halls.
ElderCouncil|ReducedTravelDuty|Reduced Travel Duty|Recovery14 Happiness4 Hauling-12|Younger carriers split long routes to spare elders the most demanding journeys.
MatriarchalClan|HouseholdCircle|Household Circle|Influence11 Recovery11 Industry-10|Senior family representatives coordinate care shifts during council meetings.|circle|1|Convening the circle
MatriarchalClan|MothersStoreKeys|Mothers' Store Keys|Storage16 Food8 Trade-11 ShortMeals:Hauling14|Senior women maintain family stocks and send baskets to homes with empty kitchens.
MatriarchalClan|SistersWorkshops|Sisters' Workshops|Industry13 Materials11 FarmBuilding-11|Related households pool craft tools ahead of expanding their outbuildings.
MatriarchalClan|SharedCradles|Shared Cradles|Growth14 Recovery8 Training-11|Childcare moves between relatives and releases new parents from long service courses.
MatriarchalClan|LineageCourtyards|Lineage Courtyards|Housebuilding14 Happiness4 Quarrying-12|Related families reserve a courtyard and bring stonecutters home to build around it.
MatriarchalClan|MarriageMessengers|Marriage Messengers|Scouting13 Trade10 Storage-10|Messengers coordinate visits between households and carry gifts from family stores.
MatriarchalClan|EldestDaughtersLedger|Eldest Daughter's Ledger|Research12 TaxDiscontent-11 Influence-10|Family record keepers explain obligations without asking the central office to intervene.
MatriarchalClan|GrandmothersGarden|Grandmothers' Garden|Harvest13 Foraging10 Timber-12 FullMeals:Growth11|Older growers protect seed plots and help new households settle when there is food to spare.
WarriorTribe|TrialGrounds|Trial Grounds|Training15 Infantry8 FarmBuilding-11|Public contests need level ground that farmers might otherwise put to use.|trials|2|Opening the trials
WarriorTribe|RecordedDeeds|Recorded Deeds|Influence14 Research8 March-11|Warriors stay to give witnesses time to record their deeds before departure.
WarriorTribe|ReturningChampions|Returning Champions|Recovery13 Training12 Upkeep11|Decorated fighters receive care and a stipend while teaching the next company.
WarriorTribe|ArcheryChallenge|Archery Challenge|Archery16 Scouting8 Materials-11|Competitors learn distance and cover on courses that consume arrows and targets.
WarriorTribe|ShieldEnduranceTrial|Shield Endurance Trial|Infantry14 March9 Recovery-12 FullMeals:Training11|Well-fed candidates practise longer on the march and need more time to recover afterwards.
WarriorTribe|DefendersHonours|Defenders' Honours|TowerDamage14 Fortification10 Siege-11|The highest defensive honours favour tower crews over expedition engineers.
WarriorTribe|ServiceFamiliesFeast|Service Families' Feast|Happiness5 Growth8 Food-11 HighTrust:Influence10|Families host returning warriors and honour widely respected leaders at a costly meal.
WarriorTribe|OpenRankChallenge|Open Rank Challenge|Training13 Scouting10 Influence-12|Scouts can win promotion in public trials without a commander's sponsorship.
HunterCouncil|WildlifeCensus|Wildlife Census|Scouting15 Research9 Food-10|Tracking teams record the size of herds before hunters take their share.|survey|1|Surveying wildlife
HunterCouncil|SeasonalClosures|Seasonal Closures|Foraging16 Recovery7 Trade-12 ShortMeals:Harvest12|Households turn to crops and wild plants while hunting grounds recover.
HunterCouncil|SharedTrackingCamps|Shared Tracking Camps|Scouting14 March10 Housebuilding-11|Trackers move between temporary camps and postpone permanent homes.
HunterCouncil|HouseholdMeatShares|Household Meat Shares|Food14 Growth9 Trade-12|Families receive portions of the catch before the remainder goes to market.
HunterCouncil|FieldButchery|Field Butchery|Materials13 Storage11 Hauling-12|Hunters cure hides and preserve meat before beginning the return journey.
HunterCouncil|QuietRangeRules|Quiet Range Rules|Archery15 Foraging8 Siege-11|Grounds are reserved for bow practice and gathering instead of siege exercises.
HunterCouncil|WateringPlaceWardens|Watering Place Wardens|Scouting13 Food11 Upkeep11|Paid wardens guide hunting parties away from depleted watering places.
HunterCouncil|LongHuntRelief|Long Hunt Relief|Recovery14 Hauling9 Training-11 LowReserves:Foraging13|Relief crews bring supplies to distant camps and gather substitutes when funds are low.
GathererConfederation|GatheringCalendar|Gathering Calendar|Foraging15 Research9 Hauling-11|Local observers record ripening dates and stagger the return of gathering parties.|rotate|1|Rotating harvesting rights
GathererConfederation|SeedScatterRule|Seed Scatter Rule|Harvest13 Foraging12 Food-11|Part of each collection goes back into the soil to renew future plots.
GathererConfederation|CommonDryingRacks|Common Drying Racks|Storage16 Food9 Timber-12|Communities share timber racks to preserve fruit and roots between gathering seasons.
GathererConfederation|ClosedGrovePaths|Closed Grove Paths|Foraging14 Scouting9 Roadworks-12|Rotating closures teach guides alternative paths and rule out permanent access roads.
GathererConfederation|ReciprocalPickingPermits|Reciprocal Picking Permits|Trade11 Growth11 Influence-12|Families settle near the edges of neighbouring ranges by exchanging gathering rights.
GathererConfederation|BarkHarvestLimits|Bark Harvest Limits|Research12 Recovery11 Timber-13|Medicinal trees remain available for treatment and study under strict harvesting limits.
GathererConfederation|BasketRelay|Basket Relay|Hauling15 Materials10 Industry-11 ShortMeals:Food13|Craft workers make carrying baskets and help bring food back quickly during shortages.
GathererConfederation|FruitWatch|Fruit Watch|Scouting13 Harvest11 Training-10 Early:Foraging11|Young scouts learn where fruit ripens before taking part in military exercises.
RiverClanSociety|CrossingKeepers|Crossing Keepers|Hauling14 Sailing11 Upkeep12|Paid ferry crews guide vessels through busy crossing points.|crossing|2|Establishing a crossing
RiverClanSociety|SeasonalLandings|Seasonal Landings|Shipbuilding14 Trade10 Roadworks-11|Households shift landing stages as channels change and delay inland routes.
RiverClanSociety|UpriverScouts|Upriver Scouts|Scouting15 Sailing8 Recovery-10|Crews follow unfamiliar tributaries through long days on the water.
RiverClanSociety|FloodplainAgreements|Floodplain Agreements|Harvest14 Growth9 Housebuilding-12|River families reserve fertile land for crops and build their homes on higher ground.
RiverClanSociety|SharedCanoeRacks|Shared Canoe Racks|Shipbuilding15 Repairs10 Timber-12|Travellers leave craft at common racks where carpenters replace worn timbers.
RiverClanSociety|RiverbankKitchens|Riverbank Kitchens|Food13 Recovery10 Storage-11 ShortMeals:Hauling12|Kitchens at landing places feed travellers from the stores and move supplies by boat in a shortage.
RiverClanSociety|DownstreamTradeDays|Downstream Trade Days|Trade15 Happiness3 Training-11|Crew members join floating markets on dates formerly reserved for drill.
RiverClanSociety|FloodRouteMemory|Flood Route Memory|Scouting12 Roadworks13 Research-11 HighTrust:March10|Trusted guides lead columns along raised paths mapped by earlier generations.
AncestralFellowship|AncestorRoll|Ancestor Roll|Research13 Influence11 Trade-12|Record keepers trace household obligations before cataloguing commercial claims.|archive|1|Recording an ancestor
AncestralFellowship|InheritedRepairOaths|Inherited Repair Oaths|Repairs16 Construction8 Materials-11|Descendants supply materials for the bridges their ancestors pledged to maintain.
AncestralFellowship|FamilyMemorialPlots|Family Memorial Plots|Growth11 Happiness4 FarmBuilding-12|Returning families settle near memorial grounds protected from agricultural building.
AncestralFellowship|HeirloomTools|Heirloom Tools|Materials14 Industry9 Research-12 LowReserves:Repairs13|Households preserve old implements and repair them when new equipment is unaffordable.
AncestralFellowship|AncestralGuestDebts|Ancestral Guest Debts|Hauling12 Trade12 Storage-11|Guests repay earlier hospitality by carrying goods drawn from family reserves.
AncestralFellowship|InheritedWatchDuties|Inherited Watch Duties|TowerDamage13 Training11 Growth-12|Households teach younger members to take the watch before starting families of their own.
AncestralFellowship|MemorialKitchens|Memorial Kitchens|Food14 Happiness4 Trade-12 FullMeals:Influence10|Families mark remembrance days with shared meals that strengthen a well-fed fellowship.
AncestralFellowship|LineageDisputeHearings|Lineage Dispute Hearings|TaxDiscontent-13 Influence9 Construction-11|Witnesses settle conflicting claims to ancestral land before contractors enter a site.
SacredGroveCouncil|GroveMarkers|Grove Markers|Influence14 Foraging8 Timber-12|Carved boundary posts protect meeting places and gathering grounds from timber cutting.|ward|1|Marking a grove
SacredGroveCouncil|OpenAirDeliberations|Open Air Deliberations|Happiness4 TaxDiscontent-10 March-11|Residents hear contribution requests beneath the trees before agreeing to a muster.
SacredGroveCouncil|CeremonialPaths|Ceremonial Paths|Roadworks14 Scouting10 Quarrying-12|Guides maintain quiet footpaths and restrict nearby stone extraction.
SacredGroveCouncil|MedicinalUnderstorey|Medicinal Understorey|Recovery16 Foraging10 FarmBuilding-13|Keepers protect healing herbs from clearance for agricultural structures.
SacredGroveCouncil|CouncilTreeNursery|Council Tree Nursery|Timber12 Harvest10 Housebuilding-11 Early:Foraging13|Nurseries protect young trees and wild foods on land that could have become housing.
SacredGroveCouncil|VisitingGroveWardens|Visiting Grove Wardens|Training12 Influence11 Upkeep10|Paid wardens travel between councils to teach the customary protection rules.
SacredGroveCouncil|SeedOffering|Seed Offering|Harvest15 Happiness3 Food-10 FullMeals:Growth11|Households reserve part of a good harvest for planting ceremonies and welcome new families.
SacredGroveCouncil|ProtectedSprings|Protected Springs|Food14 Recovery10 Industry-12|Meeting groves keep drinking water free of waste by excluding workshops from the springs.
KinshipFederation|KinVisits|Kin Visits|March11 Growth12 Industry-11|Members take leave from workshops to visit relatives in distant settlements.|visit|1|Arranging a visit
KinshipFederation|ReciprocalGuardianship|Reciprocal Guardianship|Recovery15 Happiness4 Training-12|Families take turns caring for one another's dependants during service absences.
KinshipFederation|SettlementBridesChests|Settlement Brides' Chests|Trade13 Housebuilding10 Storage-12|Households exchange furnishings for new homes across settlement boundaries.
KinshipFederation|SharedFamilyGranaries|Shared Family Granaries|Storage15 Hauling11 Influence-12 ShortMeals:Food13|Related households move grain across districts without waiting for approval during hunger.
KinshipFederation|KinshipRoadDuties|Kinship Road Duties|Roadworks15 Repairs10 Harvest-11|Each family maintains the stretch of road leading to its relatives and leaves fewer hands for the harvest.
KinshipFederation|CrossTownWorkshops|Cross Town Workshops|Industry14 Training10 Trade-12|Relatives teach their crafts in another settlement before accepting public orders.
KinshipFederation|GuestMediation|Guest Mediation|TaxDiscontent-12 Influence10 March-11 LowTrust:Happiness4|Trusted visitors hear disputes over contributions when families are unwilling to meet local officials.
KinshipFederation|JourneyHostels|Journey Hostels|Recovery13 Scouting12 Materials-11|Families leave supplies along known routes so visiting relatives can rest safely.
SeasonalCouncil|SeasonalSpeakers|Seasonal Speakers|Influence12 Training11 Trade-12|Incoming representatives learn public duties from the outgoing speakers before returning to work.|nominate|1|Nominating a speaker
SeasonalCouncil|SowingMandate|Sowing Mandate|FarmBuilding15 Harvest10 Industry-13 Early:Growth10|Spring representatives release tools and labour for new fields that support young settlements.
SeasonalCouncil|SummerWorkParties|Summer Work Parties|Construction14 Roadworks12 Recovery-11|Long daylight hours let workers build and pave until late in the evening.
SeasonalCouncil|AutumnStocktake|Autumn Stocktake|Storage16 Hauling10 March-12|The autumn council counts and delivers provisions before authorising troop movements.
SeasonalCouncil|WinterStudyCircles|Winter Study Circles|Research15 Repairs9 Trade-12|During the quieter season residents study old designs and mend tools at home.
SeasonalCouncil|TransitionalRations|Transitional Rations|Food13 Recovery11 Storage-12 ShortMeals:Foraging14|Reserves cover the change of season and the incoming speaker calls gatherers if they fail.
SeasonalCouncil|MarketSeasonCharter|Market Season Charter|Trade15 Sailing9 Training-10|The trading delegation opens the sailing season before recruiting new crews for drill.
SeasonalCouncil|ReturnOfTheSpeaker|Return of the Speaker|Happiness4 TaxDiscontent-11 Influence-10|Retiring speakers answer questions about contributions and return powers to their communities.
GreatGatheringSociety|GatheringRunners|Gathering Runners|March13 Scouting11 Recovery-12|Messengers cross long distances to summon dispersed households in time.|invite|2|Summoning the gathering
GreatGatheringSociety|SeasonalExchangeGround|Seasonal Exchange Ground|Trade15 Growth7 FarmBuilding-11|Families meet to exchange provisions on land held open for the gathering.
GreatGatheringSociety|GuestFireCircles|Guest Fire Circles|Happiness5 Recovery8 Timber-13|Visitors share warmth and news around fires that consume local fuel reserves.
GreatGatheringSociety|HostSettlementQuotas|Host Settlement Quotas|Food13 Storage12 TaxDiscontent12 ShortMeals:Hauling15|Each host contributes stores and sends carts to short-handed groups before the meeting.
GreatGatheringSociety|PublicAppointmentRing|Public Appointment Ring|Training13 Influence10 Construction-11 HighTrust:Happiness3|Open selection draws future leaders from building crews and earns approval among trusting residents.
GreatGatheringSociety|TemporaryLodges|Temporary Lodges|Housebuilding15 Hauling9 Materials-12|Light frames carried between meetings use up cloth and timber.
GreatGatheringSociety|SharedRouteSongs|Shared Route Songs|Scouting13 Research11 March-12|Travellers rehearse the way to the next meeting by stopping at familiar landmarks.
GreatGatheringSociety|WorkBeforeDeparture|Work Before Departure|Repairs15 CivicBuilding9 Trade-12|Every delegation repairs the meeting hall before setting out to exchange goods.
MountainClanCompact|PassWaystations|Pass Waystations|Hauling15 Recovery10 Upkeep12|Paid keepers offer shelter and fresh carriers to travellers crossing exposed passes.|waystation|2|Establishing a waystation
MountainClanCompact|ShelteredTerraces|Sheltered Terraces|Harvest15 FarmBuilding10 Quarrying-13|Stone retained for terrace walls keeps sheltered plots in cultivation.
MountainClanCompact|RidgeWarningPosts|Ridge Warning Posts|TowerDamage16 Scouting9 Housebuilding-12|Families carry building supplies up to lookout posts overlooking the valleys.
MountainClanCompact|RopeBridgeCrews|Rope Bridge Crews|Roadworks16 Repairs9 Timber-13|Teams replace decking and anchor beams on bridges shared by several clans.
MountainClanCompact|AvalancheStores|Avalanche Stores|Storage16 Food8 Hauling-12 ShortMeals:Recovery11|Food cached above the valley floor keeps isolated households healthy during shortages.
MountainClanCompact|PackTrainEscorts|Pack Train Escorts|March12 Scouting12 Trade-11|Local guides delay the departure of merchants to teach guards the crossing routes.
MountainClanCompact|PassTollCompact|Pass Toll Compact|Roadworks14 TaxDiscontent-10 Influence-12|Clans retain authority over contributions to trails that all travellers use.
MountainClanCompact|HighPastureShelters|High Pasture Shelters|Housebuilding13 Growth11 Industry-12|Families move away from valley workshops to tend highland grazing camps.
CoastalClanLeague|ShoreWatch|Shore Watch|Scouting15 Recovery9 Upkeep11|Paid observers alert local rescue crews when a vessel fails to return.|watch|1|Organising a shore watch
CoastalClanLeague|SharedFishingRights|Shared Fishing Rights|Food15 Sailing8 Trade-12 ShortMeals:Hauling14|Crews distribute fish ashore before selling any catch and supply isolated households in lean times.
CoastalClanLeague|RescueBoatReserve|Rescue Boat Reserve|Shipbuilding16 Recovery9 Materials-12|Boatbuilders set aside spare hulls and fittings for distress calls.
CoastalClanLeague|TideTables|Tide Tables|Research13 Sailing12 Industry-11|Coastal observers leave workshops to record the changing tide and publish sailing times.
CoastalClanLeague|NetRepairHalls|Net Repair Halls|Repairs16 Food9 Timber-12|Large drying frames let crews mend gear in time for the next fishing trip.
CoastalClanLeague|BeachLandingRota|Beach Landing Rota|Hauling14 Trade11 Sailing-12|Crews unload at assigned times and wait offshore if they arrive early.
CoastalClanLeague|HeadlandBeacons|Headland Beacons|TowerDamage15 Scouting10 Quarrying-12|Stone workers build high signals that guard the approaches and guide returning boats.
CoastalClanLeague|SeaFamiliesFund|Sea Families' Fund|Growth12 Happiness4 Trade-11 Surplus:Recovery12|Families put aside fishing income to support injured crews and dependants in prosperous seasons.
OralTraditionCouncil|StorytellerSchool|Storyteller School|Research15 Training10 Industry-12|Apprentices spend working hours memorising the accounts of earlier generations.|train|1|Training a storyteller
OralTraditionCouncil|RouteRecitations|Route Recitations|Scouting15 March10 Trade-12|Guides teach travellers to recognise water and shelter before leading commercial parties.
OralTraditionCouncil|CraftVerses|Craft Verses|Repairs15 Industry10 Research-12 LowReserves:Materials11|Memorised procedures preserve practical skills and teach reuse when imports are unaffordable.
OralTraditionCouncil|GenealogyDuets|Genealogy Duets|Influence12 Growth10 Construction-12|Two narrators compare family histories before settling land claims for new homes.
OralTraditionCouncil|HarvestRefrains|Harvest Refrains|Harvest14 Food11 Training-12|Field workers rehearse crop instructions together in time normally reserved for drill.
OralTraditionCouncil|PublicMemoryTrials|Public Memory Trials|Training12 Happiness4 Recovery-10|Candidates compete to recount difficult stories in long public sessions.
OralTraditionCouncil|ListenersCorrections|Listeners' Corrections|Research14 TaxDiscontent-9 Influence-11 LowTrust:Happiness3|Public corrections to old obligations reassure households during a loss of trust in the speakers.
OralTraditionCouncil|JourneyingApprentices|Journeying Apprentices|Scouting12 Research13 Hauling-11|Students accompany distant teachers and occupy seats on supply carts.
GiftEconomySociety|GiftBearers|Gift Bearers|Influence14 Trade9 Storage-12|Appointed travellers carry valuables to neighbouring households to establish ties.|envoy|1|Appointing a gift bearer
GiftEconomySociety|ReturnGiftLedgers|Return Gift Ledgers|Research12 TaxDiscontent-10 Industry-11|Record keepers check reciprocal obligations before asking artisans for further work.
GiftEconomySociety|CeremonialSurplus|Ceremonial Surplus|Happiness5 Influence8 Storage-12 Surplus:Growth11|Prosperous households present useful gifts to newly established families during public ceremonies.
GiftEconomySociety|FeastInvitations|Feast Invitations|Food13 Growth10 Trade-12|Hosts set aside produce for guests who may become permanent neighbours.
GiftEconomySociety|ToolExchanges|Tool Exchanges|Materials15 Repairs10 Industry-12 LowReserves:Construction12|Borrowed tools let households finish buildings when there is little money for replacements.
GiftEconomySociety|SharedCarryingDuty|Shared Carrying Duty|Hauling15 March9 Training-10|Recipients return favours by accompanying travelling parties in place of drill.
GiftEconomySociety|HospitalityChains|Hospitality Chains|Recovery14 Scouting10 Food-12|Families share local knowledge and meals with travellers vouched for by past guests.
GiftEconomySociety|PublicForgiveness|Public Forgiveness|Happiness4 TaxDiscontent-12 Trade-11 LowTrust:Influence10|Releasing households from old gift debts can restore a leader's public standing.
""";
}
