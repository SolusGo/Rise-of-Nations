namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    // Resolve the growing identifier set once. Registration happens on
    // catalogue load, never during a campaign day or when browsing traits.
    private static readonly Dictionary<string,NationTrait> SignatureIds =
        Enum.GetValues<NationTrait>().ToDictionary(t => t.ToString(),StringComparer.Ordinal);
    private static readonly Dictionary<string,Government> SignatureOwners =
        Enum.GetValues<Government>().ToDictionary(g => g.ToString(),StringComparer.Ordinal);

    private void ReadSignatureGroup(Dictionary<Government,List<NationTrait>> additions,string definitions)
    {
        foreach (var line in definitions.AsSpan().EnumerateLines())
        {
            if (line.IsEmpty) continue;
            var row = line.ToString().Split('|');
            var owner = SignatureOwners[row[0]];
            var trait = SignatureIds[row[1]];
            var rule = ReadTrait(row[2],Governments[owner].Category,row[3],row[4],owner);
            // A milestone binds to the owner's existing account, never a second progress counter.
            if (rule.Conditional is { Condition: TraditionCondition.Milestone } benefit)
            {
                if (row.Length != 7 || string.IsNullOrWhiteSpace(row[5]) || string.IsNullOrWhiteSpace(row[6]))
                    throw new InvalidDataException($"Missing milestone for {trait}.");
                rule.Conditional = benefit with { Institution=Governments[owner].CatalogueNumber, Account=row[5], Milestone=row[6] };
            }
            else if (row.Length == 8)
            {
                rule.DiscountActions = row[5].Split(',');
                rule.DiscountGold = int.Parse(row[6]);
                rule.Description += $" {row[7]} costs {rule.DiscountGold} less gold under {Governments[owner].Name} (minimum one).";
            }
            else if (row.Length != 5) throw new InvalidDataException($"Unexpected signature data for {trait}.");
            Traits.Add(trait,rule);
            if (!additions.TryGetValue(owner,out var list)) additions.Add(owner,list=[]);
            list.Add(trait);
        }
    }

    partial void RegisterSignatures()
    {
        var additions = new Dictionary<Government,List<NationTrait>>();
        ReadSignatureGroup(additions,SignatureDefinitions);
        RegisterAuthoritarianSignatures(additions);
        RegisterSocialistSignatures(additions);
        RegisterKinshipSignatures(additions);
        RegisterFeudalSignatures(additions);
        RegisterReligiousSignatures(additions);
        RegisterFaithSignatures(additions);
        RegisterForcesSignatures(additions);
        RegisterDefenceSignatures(additions);
        RegisterCommerceSignatures(additions);
        RegisterMarketSignatures(additions);
        RegisterEnterpriseSignatures(additions);
        RegisterFinanceSignatures(additions);
        RegisterScienceSignatures(additions);
        RegisterLaboratorySignatures(additions);
        RegisterEducationSignatures(additions);
        RegisterCareSignatures(additions);
        RegisterFarmingSignatures(additions);
        RegisterManufacturingSignatures(additions);
        RegisterWorksSignatures(additions);
        RegisterTransportSignatures(additions);
        RegisterNetworkSignatures(additions);
        RegisterClubSignatures(additions);
        RegisterAthleticSignatures(additions);
        RegisterSportSignatures(additions);
        RegisterGamingSignatures(additions);
        RegisterPlaySignatures(additions);
        RegisterArtsSignatures(additions);
        RegisterCultureSignatures(additions);
        RegisterPressSignatures(additions);
        RegisterCulinarySignatures(additions);
        RegisterHospitalitySignatures(additions);
        RegisterOutlawSignatures(additions);
        RegisterExileSignatures(additions);
        RegisterSecretSignatures(additions);
        RegisterNomadSignatures(additions);
        RegisterMaritimeSignatures(additions);
        RegisterNatureSignatures(additions);
        RegisterRevolutionSignatures(additions);
        RegisterUtopiaSignatures(additions);
        RegisterDystopiaSignatures(additions);
        RegisterFantasySignatures(additions);
        RegisterRealmSignatures(additions);
        RegisterSpaceSignatures(additions);
        RegisterFutureSignatures(additions);
        RegisterOriginSignatures(additions);
        RegisterCharacterSignatures(additions);
        RegisterPersonaSignatures(additions);
        RegisterInternetSignatures(additions);
        RegisterHobbySignatures(additions);
        RegisterNoveltySignatures(additions);
        RegisterAbsurdSignatures(additions);
        foreach (var (owner,extra) in additions)
        {
            var government = Governments[owner];
            // Retain the original signature order, then the new signatures,
            // followed by the same recommended shared traditions.
            var original = government.Traits;
            var index = Array.FindIndex(original,t => Traits[t].ExclusiveTo==null);
            if (index < 0) index = original.Length;
            government.Traits = [..original[..index],..extra,..original[index..]];
        }
        Governments[Government.AbsoluteMonarchy].PairBonus.Add(NationEffect.Influence, 0.08f);
        Governments[Government.DualMonarchy].PairBonus.Add(NationEffect.Trade, 0.07f);
        Governments[Government.RegencyKingdom].PairBonus.Add(NationEffect.Recovery, 0.09f);
        Governments[Government.ImperialDynasty].PairBonus.Add(NationEffect.CivicBuilding, 0.09f);
        Governments[Government.MerchantCrown].PairBonus.Add(NationEffect.Trade, 0.09f);
        Governments[Government.WarriorMonarchy].PairBonus.Add(NationEffect.Infantry, 0.08f);
        Governments[Government.MaritimeKingdom].PairBonus.Add(NationEffect.Sailing, 0.08f);
        Governments[Government.SacredKingship].PairBonus.Add(NationEffect.Happiness, 3f);
        Governments[Government.MatrilinealKingdom].PairBonus.Add(NationEffect.Growth, 0.07f);
        Governments[Government.RotatingCrown].PairBonus.Add(NationEffect.TaxDiscontent, -0.08f);
        Governments[Government.PalaceAristocracy].PairBonus.Add(NationEffect.CivicBuilding, 0.08f);
        Governments[Government.EnlightenedDespotism].PairBonus.Add(NationEffect.Research, 0.08f);
        Governments[Government.FederalMonarchy].PairBonus.Add(NationEffect.Hauling, 0.07f);
        Governments[Government.ExiledMonarchy].PairBonus.Add(NationEffect.Recovery, 0.08f);
        Governments[Government.RoyalProtectorate].PairBonus.Add(NationEffect.Fortification, 0.08f);
        Governments[Government.KnightlyMonarchy].PairBonus.Add(NationEffect.Training, 0.08f);
        Governments[Government.HereditaryPrincipality].PairBonus.Add(NationEffect.Housebuilding, 0.09f);
        Governments[Government.ScholarMonarchy].PairBonus.Add(NationEffect.Research, 0.09f);
        Governments[Government.CeremonialCrown].PairBonus.Add(NationEffect.Happiness, 3f);
        Governments[Government.CrownOfConquest].PairBonus.Add(NationEffect.Siege, 0.09f);
        Governments[Government.BoulderingGym].PairBonus.Add(NationEffect.Recovery, 0.09f);
        Governments[Government.TheOneCityRepublic].PairBonus.Add(NationEffect.CivicBuilding, 0.09f);
        Governments[Government.TheHero].PairBonus.Add(NationEffect.Recovery, 0.09f);
        Governments[Government.TheVillain].PairBonus.Add(NationEffect.Influence, 0.09f);
        Governments[Government.TheCelebrity].PairBonus.Add(NationEffect.Trade, 0.08f);
        Governments[Government.TheStrategist].PairBonus.Add(NationEffect.Scouting, 0.1f);
        Governments[Government.TheMentor].PairBonus.Add(NationEffect.Training, 0.09f);
        Governments[Government.TheChosenOne].PairBonus.Add(NationEffect.Happiness, 3f);
        Governments[Government.TheLazyRuler].PairBonus.Add(NationEffect.CivicBuilding, 0.08f);
        Governments[Government.TheOrdinaryGuy].PairBonus.Add(NationEffect.Construction, 0.06f);
        Governments[Government.TheAntKeeper].PairBonus.Add(NationEffect.Research, 0.09f);
        Governments[Government.PresidentialRepublic].PairBonus.Add(NationEffect.Influence, 0.08f);
        Governments[Government.SemiPresidentialRepublic].PairBonus.Add(NationEffect.CivicBuilding, 0.08f);
        Governments[Government.RepresentativeDemocracy].PairBonus.Add(NationEffect.TaxDiscontent, -0.08f);
        Governments[Government.ParticipatoryDemocracy].PairBonus.Add(NationEffect.CivicBuilding, 0.09f);
        Governments[Government.LiquidDemocracy].PairBonus.Add(NationEffect.Research, 0.08f);
        Governments[Government.ConsensusDemocracy].PairBonus.Add(NationEffect.Happiness, 3f);
        Governments[Government.DeliberativeDemocracy].PairBonus.Add(NationEffect.Research, 0.09f);
        Governments[Government.CouncilRepublic].PairBonus.Add(NationEffect.Roadworks, 0.09f);
        Governments[Government.BicameralRepublic].PairBonus.Add(NationEffect.Influence, 0.08f);
        Governments[Government.ConstitutionalRepublic].PairBonus.Add(NationEffect.TaxDiscontent, -0.09f);
        Governments[Government.GreenRepublic].PairBonus.Add(NationEffect.Foraging, 0.09f);
        Governments[Government.SocialRepublic].PairBonus.Add(NationEffect.Recovery, 0.08f);
        Governments[Government.CooperativeRepublic].PairBonus.Add(NationEffect.Industry, 0.08f);
        Governments[Government.PirateDemocracy].PairBonus.Add(NationEffect.Sailing, 0.09f);
        Governments[Government.FrontierDemocracy].PairBonus.Add(NationEffect.Housebuilding, 0.09f);
        Governments[Government.DigitalDemocracy].PairBonus.Add(NationEffect.Research, 0.09f);
        Governments[Government.CitizensInitiativeRepublic].PairBonus.Add(NationEffect.Influence, 0.08f);
        Governments[Government.TownMeetingFederation].PairBonus.Add(NationEffect.Hauling, 0.08f);
        Governments[Government.RecallDemocracy].PairBonus.Add(NationEffect.TaxDiscontent, -0.08f);
        Governments[Government.CoalitionCommonwealth].PairBonus.Add(NationEffect.Happiness, 3f);
        Governments[Government.MilitaryDictatorship].PairBonus.Add(NationEffect.Training, 0.09f);
        Governments[Government.PersonalistDictatorship].PairBonus.Add(NationEffect.Influence, 0.1f);
        Governments[Government.OnePartyState].PairBonus.Add(NationEffect.CivicBuilding, 0.09f);
        Governments[Government.EmergencyGovernment].PairBonus.Add(NationEffect.Recovery, 0.09f);
        Governments[Government.SecurityState].PairBonus.Add(NationEffect.Fortification, 0.08f);
        Governments[Government.CentralisedAutocracy].PairBonus.Add(NationEffect.Hauling, 0.09f);
        Governments[Government.TechnocraticDictatorship].PairBonus.Add(NationEffect.Research, 0.1f);
        Governments[Government.SupremeCouncil].PairBonus.Add(NationEffect.Influence, 0.08f);
    }

    // Owner | saved ID | name | effects | explanation | optional comma-separated decision IDs, rebate and label
    private const string SignatureDefinitions = """
Monarchy|MarriagePortions|Marriage Portions|Growth9 Trade6 Storage-6|Dowries circulate goods and give newlyweds a start.|wed|2|Offering a royal marriage
Monarchy|HeraldsOfTheBlood|Heralds of the Blood|Influence10 Scouting7 Upkeep6|Mounted heralds certify family claims in distant towns.
Monarchy|NurseryRegents|Nursery Regents|Recovery10 Housebuilding9 Industry-6 LowTrust:Happiness3|Court caregivers oversee refuge homes during a disputed succession.|peers|1|Convening the peers
Monarchy|CrownWardships|Crown Wardships|Training10 Research6 Growth-6|The crown educates wards before they establish families.
ElectiveKingdom|ElectorsLodgings|Electors' Lodgings|Housebuilding12 Trade6 Storage-7|Guest houses bring business to election towns but displace granaries.|repair|2|Paying electoral reparations
ElectiveKingdom|TravellingDiet|Travelling Diet|Roadworks13 Hauling6 Upkeep7|The electoral assembly requires reliable roads and an armed escort.
ElectiveKingdom|KnightElectors|Knight Electors|Infantry9 Influence7 Training-7|Noble patrons select seasoned warriors after extended trials.
ElectiveKingdom|SealedPromises|Sealed Promises|TaxDiscontent-9 CivicBuilding9 Trade-6 HighTrust:Influence6|Written promises bind the winner to public works and lend authority when honoured.|honour|2|Funding a promised office
GrandDuchy|DuchySurveys|Duchy Surveys|Scouting10 Quarrying8 TaxDiscontent7|Land surveys reveal stone deposits and taxable estates.
GrandDuchy|InheritedOrchards|Inherited Orchards|Harvest11 Recovery6 Growth-6|Old fruit trees provide food and medicine on land closed to new households.|entail|2|Arranging inheritance
GrandDuchy|RiverDuchies|River Duchies|Sailing11 Hauling7 Roadworks-7|Ducal messengers travel by river rather than highway.
GrandDuchy|LettersOfPrivilege|Letters of Privilege|Trade10 Housebuilding8 Influence-7|Privileges encourage merchants to settle but weaken central authority.|buy|2|Buying back a charter
Oligarchy|HouseholdTenders|Household Tenders|Construction9 Trade8 TaxDiscontent9|Competing houses rush to win contracts paid from taxes.|audit|1|Tender audit
Oligarchy|ClientsOfTheForum|Clients of the Forum|CivicBuilding12 Influence7 Happiness-3|Patrons command public crews and leave unconnected residents waiting.
Oligarchy|MerchantVillas|Merchant Villas|Housebuilding11 Storage9 Growth-9|Rich houses build private compounds with large storerooms.|silk|1|Awarding the Silk contract
Oligarchy|PatricianSchooling|Patrician Schooling|Research10 Training7 TaxDiscontent9 Surplus:Research6|Private tutors prepare wealthy heirs for command.
ConstitutionalMonarchy|SupplyVotes|Supply Votes|Upkeep-9 Storage9 Training-7|Parliament funds reserve stores before approving new drills.
ConstitutionalMonarchy|PetitionsToTheCrown|Petitions to the Crown|TaxDiscontent-10 Happiness3 Construction-7|Petition hearings settle disputes and delay works.|rights|2|Parliamentary time
ConstitutionalMonarchy|CivilEngineersWarrant|Civil Engineers' Warrant|CivicBuilding13 Repairs8 Siege-7|Royal engineers maintain civic buildings instead of developing siege equipment.
ConstitutionalMonarchy|CommonsEscort|Commons Escort|March7 Infantry7 Upkeep7|An elected escort gives marching foot soldiers better direction.
AbsoluteMonarchy|RoyalCommandLabour|Royal Command Labour|Construction12 Roadworks8 Happiness-4|Compulsory labour accelerates roads and buildings.|edict1|1|Construction edict
AbsoluteMonarchy|SecretChancery|Secret Chancery|Influence10 TaxDiscontent-7 Research-7|Confidential decrees minimise dissent while restricting open study.
AbsoluteMonarchy|StateArsenals|State Arsenals|IronMining11 Training8 Trade-8|State weapons orders consume iron that merchants could sell.|edict2|1|Drill edict
AbsoluteMonarchy|EdictOfPlenty|Edict of Plenty|Harvest13 Hauling7 TaxDiscontent9 HighTax:Happiness-3|Grain quotas mobilise carriers but overtax the countryside.
AbsoluteMonarchy|PalaceWatchtowers|Palace Watchtowers|TowerDamage14 Fortification8 Housebuilding-9|The capital diverts residential builders to watch posts.
AbsoluteMonarchy|PersonalTreasury|Personal Treasury|Trade10 Storage8 Happiness-3 Surplus:Influence8|The ruler concentrates customs income and displays accumulated wealth.
AbsoluteMonarchy|CompulsoryAcademies|Compulsory Academies|Research11 CivicBuilding10 Growth-8|Children spend longer studying at state institutions.
AbsoluteMonarchy|RoyalAmnesty|Royal Amnesty|Recovery12 Happiness3 Training-8 LowTrust:Influence7|Returning dissidents receive care and civilian posts.
DualMonarchy|TwinTreasuries|Twin Treasuries|Trade9 Storage9 CivicBuilding-8|A reserve in each realm places a premium on duplicated offices.|river|1|River budget
DualMonarchy|SharedGeneralStaff|Shared General Staff|Training11 March7 TaxDiscontent8|Both realms contribute officers to a common headquarters.
DualMonarchy|InterrealmBridges|Interrealm Bridges|Roadworks15 Trade6 Quarrying-7|Bridge commissions connect markets and tie up stonecutters.|hill|1|Hill budget
DualMonarchy|PairedUniversities|Paired Universities|Research13 Influence6 Industry-8|Scholars exchange findings across the realms before returning to industry.
DualMonarchy|CrownCompromise|Crown Compromise|TaxDiscontent-10 Happiness2 Influence-6|Tax concessions placate the smaller realm at the expense of royal authority.
DualMonarchy|RoyalTranslators|Royal Translators|Training8 Research8 Upkeep7|Military schools employ interpreters for incoming pupils.
DualMonarchy|ReciprocalGranaries|Reciprocal Granaries|Storage12 Hauling8 Trade-6 ShortMeals:Food6|Supply teams prioritise reserves across the crown lands.
DualMonarchy|CommonDockyards|Common Dockyards|Shipbuilding13 Repairs9 Roadworks-8|The realms pool ship timbers and repair teams at their shared naval base.
RegencyKingdom|GuardiansCouncil|Guardians' Council|CivicBuilding11 TaxDiscontent-8 Training-6|Guardians fund civil offices while limiting recruitment.|ward|1|Nomination of the ward
RegencyKingdom|TutorToTheHeir|Tutor to the Heir|Research13 Training7 Trade-8|Court tutors prepare a future ruler at the expense of market patronage.|teach|1|State lesson
RegencyKingdom|TrustEstates|Trust Estates|Storage12 Harvest8 Growth-8|Royal farms accumulate stores until the heir comes of age.
RegencyKingdom|MinorityTruce|Minority Truce|Fortification12 Recovery8 Siege-10|Regents fortify home territory and postpone foreign campaigns.
RegencyKingdom|NurseryWatch|Nursery Watch|TowerDamage12 Recovery9 Upkeep8|Guards protect the royal household and support its physicians.
RegencyKingdom|RegentsLedger|Regents' Ledger|TaxDiscontent-12 Trade7 Influence-6|Transparent accounts preserve consent and limit executive discretion.
RegencyKingdom|InterimCommand|Interim Command|March8 Scouting9 Damage-7 LowTrust:Training9|Temporary commanders favour reconnaissance over pitched battles.
RegencyKingdom|ComingOfAgeFeasts|Coming of Age Feasts|Happiness4 Influence9 Food-8 FullMeals:Growth6|A well-fed court celebrates young households and prospective heirs.
ImperialDynasty|DynasticAnnals|Dynastic Annals|Research10 Influence9 Trade-7|Court historians give scholars access to records of past emperors.|annals|1|Recording a reign
ImperialDynasty|DynasticPostRiders|Dynastic Post Riders|March8 Roadworks12 Upkeep9|Mounted imperial messengers maintain a costly network of roads.
ImperialDynasty|AncestorMausoleums|Ancestor Mausoleums|Quarrying12 CivicBuilding10 Housebuilding-10|Funerary commissions demand stone and public builders.
ImperialDynasty|ImperialFoundries|Imperial Foundries|Industry10 IronMining9 Happiness-3|Imperial furnaces work to a relentless quota.
ImperialDynasty|BannerHouseholds|Banner Households|Training10 Infantry7 Growth-7|Service families train their children for the imperial ranks.
ImperialDynasty|GrandCanalCensus|Grand Canal Census|Hauling10 Storage8 TaxDiscontent9|Porters register stock at every canal depot.
ImperialDynasty|ImperialAcademicians|Imperial Academicians|Research13 CivicBuilding8 Upkeep8|The throne employs scholars and their uniformed household staff.
ImperialDynasty|MandateOfAbundance|Mandate of Abundance|Harvest12 Influence7 Food-5 FullMeals:Happiness4|Harvest ceremonies reinforce imperial prestige when everyone has eaten.
MerchantCrown|CharteredMonopolies|Chartered Monopolies|Trade14 Storage8 TaxDiscontent12|Royal franchises fill warehouses and provoke independent merchants.|patent|1|Auctioning a monopoly
MerchantCrown|CustomsHouses|Customs Houses|CivicBuilding13 Trade7 Sailing-7|Inspectors collect tolls in newly built port offices.
MerchantCrown|CrownCustomsBond|Crown Customs Bond|Storage17 Hauling6 TaxDiscontent8|Customs seals protect valuable consignments during transfer.
MerchantCrown|CrownConvoys|Crown Convoys|Sailing12 March7 Upkeep9|Regular naval escorts train sailors and marching marines.
MerchantCrown|MerchantMarriages|Merchant Marriages|Growth10 Trade8 Influence-7|Merchant families gain influence over royal appointments through marriage.
MerchantCrown|PortApprentices|Port Apprentices|Shipbuilding11 Training9 FarmBuilding-8|Dockside schools divert apprentices from rural building trades.
MerchantCrown|RoyalFactors|Royal Factors|Trade10 Scouting8 Recovery-7|Travelling agents survey new markets between long journeys.
MerchantCrown|GuildRedemption|Guild Redemption|TaxDiscontent-9 Industry8 Storage-7 LowReserves:Trade8|Merchants exchange stored goods for threatened royal privileges.
WarriorMonarchy|SovereignsVanguard|Sovereign's Vanguard|Infantry12 March7 Upkeep10|An elite marching guard fights around the monarch.|banner|1|Campaign banner
WarriorMonarchy|CampaignRetainers|Campaign Retainers|Training10 Recovery10 Growth-8|Personal retainers recover and drill in royal camps far from home.
WarriorMonarchy|TrialsOfSteel|Trials of Steel|Damage8 IronMining9 Trade-8|The throne awards the best ore to champions before merchants.
WarriorMonarchy|VictoryProcessions|Victory Processions|Influence10 Happiness3 Training-8 HighTrust:March6|Public parades turn military confidence into prestige.
WarriorMonarchy|OathboundArchers|Oathbound Archers|Archery14 Training6 Upkeep8|Personal oaths secure a permanent corps of bowmen.
WarriorMonarchy|SpoilsTreasury|Spoils Treasury|Storage11 Hauling9 TaxDiscontent7|Royal claim agents gather stock quickly and enforce a heavy crown share.
WarriorMonarchy|RoyalSiegeTrain|Royal Siege Train|Siege15 Hauling7 March-8|Heavy engines travel with dedicated hauliers and slow the column.
WarriorMonarchy|HonourableWithdrawal|Honourable Withdrawal|March8 Recovery11 Influence-8 LowTrust:Fortification8|A retreat saves veterans at a cost to the ruler's reputation.
MaritimeKingdom|RoyalCharts|Royal Charts|Scouting11 Sailing10 CivicBuilding-8|Expedition offices train scouts and navigators before commissioning public halls.|sail|1|Commissioning a survey
MaritimeKingdom|OverseasGovernors|Overseas Governors|Influence11 Shipbuilding8 TaxDiscontent9|Overseas appointments require new ships and expensive offices.
MaritimeKingdom|NavalBounties|Naval Bounties|Training9 Sailing10 Upkeep9|The navy pays experienced sailors to train recruits.
MaritimeKingdom|HarbourBastions|Harbour Bastions|Fortification14 TowerDamage8 Trade-8|Fortified ports leave less frontage for markets.
MaritimeKingdom|CrownTimberlands|Crown Timberlands|Timber14 Shipbuilding9 Housebuilding-10|The crown reserves long timbers for ships before houses.
MaritimeKingdom|RoyalPilotage|Royal Pilotage|Sailing14 Trade6 Research-6|Seasoned navigators guide merchant ships instead of lecturing.
MaritimeKingdom|VictuallingYards|Victualling Yards|Storage14 Food6 Industry-7|Fleet stores preserve provisions in converted workshops.
MaritimeKingdom|ExpeditionSurgeons|Expedition Surgeons|Recovery14 Scouting7 Growth-7|Medical crews accompany long expeditions away from their families.
SacredKingship|TempleCoronation|Temple Coronation|Influence12 Happiness2 CivicBuilding-8|Consecration festivals draw clerks away from government offices.|rite|1|Observing a sacred feast
SacredKingship|AnointingOils|Anointing Oils|Recovery11 Trade7 Harvest-6|Apothecaries buy fine oils at the expense of the edible harvest.
SacredKingship|RitualFasting|Ritual Fasting|TaxDiscontent-8 Storage12 Happiness-3|Royal fasts preserve reserves while testing devotion.
SacredKingship|PriestsOfTheBoundary|Priests of the Boundary|Scouting9 Influence10 Training-7|Consecrated markers extend authority through field surveys.
SacredKingship|SacredRegalia|Sacred Regalia|Trade9 Industry8 Materials-7|Workshop commissions turn scarce metals into coveted regalia.
SacredKingship|VotiveGranaries|Votive Granaries|Storage13 Harvest8 Trade-8 ShortMeals:Recovery8|Temple granaries reserve offerings for hungry patients.
SacredKingship|RitualGuard|Ritual Guard|Infantry10 Fortification8 March-8|Royal attendants defend shrines but rarely travel far.
SacredKingship|OracleOfKings|Oracle of Kings|Research9 Influence9 Happiness-3 HighTrust:TaxDiscontent-7|The royal oracle advises scholars and mediates disputes when trusted.
MatrilinealKingdom|MaternalEstates|Maternal Estates|Housebuilding12 Growth9 Trade-9|Daughters inherit homes and land before opening shops.
MatrilinealKingdom|MatriarchsAssembly|Matriarchs' Assembly|CivicBuilding11 Influence8 Training-7|Senior women settle disputes in civic halls before levies gather.
MatrilinealKingdom|MaternalGenealogies|Maternal Genealogies|Research10 TaxDiscontent-9 Industry-7|Household records settle assessments but occupy skilled scribes.|lineage|1|Registering a successor
MatrilinealKingdom|BridesCaravans|Brides' Caravans|Hauling11 Trade8 Upkeep7|Family exchanges finance protected caravans.
MatrilinealKingdom|AuntsGuardianship|Aunts' Guardianship|Recovery12 Growth8 Materials-7|Relatives share childcare and health duties during gathering season.
MatrilinealKingdom|HouseAlliances|House Alliances|Influence11 Trade7 Housebuilding-7 HighTrust:Growth8|Trusted kin alliances bring merchants and families together.
MatrilinealKingdom|RoyalWeavers|Royal Weavers|Industry10 Trade9 FarmBuilding-8|Court textile contracts divert hands from farm construction.
MatrilinealKingdom|SistersMilitia|Sisters' Militia|Training12 TowerDamage9 March-10|Local militia households train together for tower defence.
RotatingCrown|CrownCircuit|Crown Circuit|Roadworks15 March6 Upkeep8|Successive houses maintain roads and pay a travelling guard.
RotatingCrown|TermCharters|Term Charters|CivicBuilding12 TaxDiscontent-9 Trade-7|A negotiated charter limits the gains of each incoming house.|pact|1|Succession pact
RotatingCrown|SharedCustody|Shared Custody|Storage12 Repairs9 Industry-7|The outgoing house delivers intact stores and public buildings.
RotatingCrown|SuccessionRehearsal|Succession Rehearsal|Training11 Influence7 Happiness-2|Frequent investitures discipline troops but tire residents.
RotatingCrown|TravellingArchives|Travelling Archives|Research10 Hauling8 Storage-8|Portable archives bring knowledge to each new capital.
RotatingCrown|RotatingPatronage|Rotating Patronage|Construction8 Trade11 TaxDiscontent10|Each new court directs contracts toward its own merchants.
RotatingCrown|MutualHostages|Mutual Hostages|TaxDiscontent-9 Recovery10 Growth-7|Noble wards receive excellent care while separated from home.
RotatingCrown|ContinuityOfficers|Continuity Officers|Upkeep-8 Infantry9 March-6 LowTrust:Influence9|The standing guard enforces continuity during a contested handover.
PalaceAristocracy|AccessRolls|Access Rolls|Influence11 Trade8 TaxDiscontent10|Court introductions earn revenue and anger excluded petitioners.|patron|1|Sponsoring a cabinet seat
PalaceAristocracy|CourtApartments|Court Apartments|Housebuilding13 CivicBuilding9 Storage-9|Noble suites occupy space once reserved for stores.
PalaceAristocracy|SalonDebates|Salon Debates|Research12 Happiness3 Training-7|Evening debates entertain scholars and keep officers away from drill.
PalaceAristocracy|PrivyPurse|Privy Purse|Trade13 TaxDiscontent-6 Influence-8|Quiet payments settle grievances at the cost of public authority.
PalaceAristocracy|RoyalPages|Royal Pages|Training11 Scouting8 Growth-7|Young courtiers spend their early careers carrying messages.
PalaceAristocracy|ChamberFactions|Chamber Factions|Industry9 Influence10 Happiness-4|Competing courtiers sponsor workshops amid constant rivalry.
PalaceAristocracy|PalacePhysician|Palace Physician|Recovery16 Research6 Trade-7|The physician teaches apprentices while keeping remedies out of trade.
PalaceAristocracy|AudienceHall|Audience Hall|CivicBuilding14 Happiness3 Materials-7 HighTrust:Influence7|Petition halls consume fine materials and reward a trusted monarch.
EnlightenedDespotism|ImperialLectures|Imperial Lectures|Research14 Influence8 Happiness-4|Compulsory lectures promote science and royal prestige.|academy|1|Royal academy
EnlightenedDespotism|MandatedSchools|Mandated Schools|CivicBuilding15 Training8 Growth-9|Long compulsory schooling trains capable recruits.
EnlightenedDespotism|PublicDemonstrations|Public Demonstrations|Research11 Trade9 Storage-8|Public experiments bring merchants into former warehouse space.
EnlightenedDespotism|ReformCommissions|Reform Commissions|Construction10 CivicBuilding9 TaxDiscontent10|Royal commissions accelerate public works through special taxes.
EnlightenedDespotism|EdictsOfToleration|Edicts of Toleration|Happiness4 Trade8 Influence-7|Freedom of worship invites commerce and weakens central ritual.
EnlightenedDespotism|ExperimentalFarms|Experimental Farms|Harvest14 Research8 Food-7|Trial plots advance cultivation at the cost of ordinary food output.
EnlightenedDespotism|SurveyMonopoly|Survey Monopoly|Scouting13 Roadworks9 Trade-8|Government surveys take precedence over merchant expeditions.
EnlightenedDespotism|RoyalDispensaries|Royal Dispensaries|Recovery13 Housebuilding7 TaxDiscontent9 LowTrust:Happiness3|Public medicine eases unrest but costs taxpayers money.
FederalMonarchy|CrownQuotas|Crown Quotas|Training12 Storage9 Happiness-4|Constituent crowns pool supplies and furnish recruits.|muster|1|Calling regional contingents
FederalMonarchy|FederalPostRoads|Federal Post Roads|Roadworks14 Hauling9 Fortification-10|Interregional routes take priority over local defences.
FederalMonarchy|PrincesCongress|Princes' Congress|TaxDiscontent-11 Influence7 Construction-8|Debating regional taxes holds up central construction.
FederalMonarchy|CommonArmouries|Common Armouries|Upkeep-9 IronMining10 Trade-7|Regional buying agreements direct iron toward inexpensive army kit.
FederalMonarchy|ProvincialColleges|Provincial Colleges|Research12 CivicBuilding9 Industry-9|Provincial rulers support colleges instead of workshops.
FederalMonarchy|JointRiverPatrols|Joint River Patrols|Sailing10 Scouting9 Upkeep8|Regional patrol crews share charts and draw regular stipends.
FederalMonarchy|RegionalGranaries|Regional Granaries|Harvest10 Storage12 TaxDiscontent9|Compulsory grain subscriptions secure regional reserves.
FederalMonarchy|FederalArbitration|Federal Arbitration|Recovery8 Happiness4 Influence-8 HighTrust:Trade7|Mediators support reconciliation and trade between confident regions.
ExiledMonarchy|PortableTreasury|Portable Treasury|Hauling13 Storage7 Influence-7|The court carries valuables with it while abandoning territorial claims.
ExiledMonarchy|DisplacedArtisans|Displaced Artisans|Industry10 Housebuilding10 Trade-9|Exiled artisans rebuild their homes before trading.
ExiledMonarchy|HiddenClaimants|Hidden Claimants|Scouting13 TaxDiscontent-6 CivicBuilding-7|Agents travel quietly and avoid ostentatious public works.
ExiledMonarchy|RetinueInHiding|Retinue in Hiding|Upkeep-10 Foraging11 Damage-7|Royal retainers gather their own meals and avoid battle.
ExiledMonarchy|PetitionsAbroad|Petitions Abroad|Trade10 Influence9 Industry-8 LowReserves:Trade7|Merchants solicit supporters abroad during a treasury crisis.
ExiledMonarchy|ReturnMarch|Return March|March11 Infantry9 Recovery-10|Veterans hurry home before recovering from exile.|return|1|Repurchasing an estate
ExiledMonarchy|LostEstateMaps|Lost Estate Maps|Scouting10 Harvest11 FarmBuilding-9|Cadastral maps reveal productive land while ownership claims delay barns.
ExiledMonarchy|RepatriationHomes|Repatriation Homes|Housebuilding16 Growth7 Trade-9 LowTrust:Happiness3|Emergency homes restore confidence among uprooted families.
RoyalProtectorate|ProtectorsCourts|Protectors' Courts|CivicBuilding13 Influence9 TaxDiscontent11|Royal courts spread influence through a costly network of offices.|protector|1|Commissioning a protector
RoyalProtectorate|FrontierWrits|Frontier Writs|Scouting12 Fortification9 Growth-8|Surveyors mark new defence lines before permitting settlement.
RoyalProtectorate|TributaryRoutes|Tributary Routes|Hauling11 Roadworks10 Trade-9|Tribute caravans take priority over private cargo.
RoyalProtectorate|MixedGarrisons|Mixed Garrisons|Training11 Infantry9 Upkeep10|Royal and local regiments drill together on a shared payroll.
RoyalProtectorate|VillageGuarantees|Village Guarantees|Housebuilding12 Happiness3 Influence-8|Local housing guarantees restrict royal interference.
RoyalProtectorate|ProtectedHarbours|Protected Harbours|Sailing12 TowerDamage8 Upkeep8|Shore batteries keep shipping lanes open through paid duty.
RoyalProtectorate|IndirectTaxation|Indirect Taxation|TaxDiscontent-10 Trade9 CivicBuilding-8|Local intermediaries collect taxes instead of central clerks.
RoyalProtectorate|ReliefProtector|Relief Protector|Recovery11 Food8 Training-8 ShortMeals:Hauling8|Protectors direct recruits toward food relief during shortages.
KnightlyMonarchy|OrderOfTheSpur|Order of the Spur|March11 Training9 Upkeep10|Knights practise rapid marches with expensive remounts.
KnightlyMonarchy|OrderOfTheGate|Order of the Gate|Fortification13 Infantry9 Scouting-8|Gate guardians train for close combat rather than reconnaissance.
KnightlyMonarchy|OrderOfTheBow|Order of the Bow|Archery14 TowerDamage9 March-9|Archers pledge long watches behind the ramparts.
KnightlyMonarchy|OrderOfTheWell|Order of the Well|Recovery13 Foraging8 Siege-8|Hospice knights seek remedies and renounce siege practice.
KnightlyMonarchy|OrderOfTheHammer|Order of the Hammer|Siege14 IronMining10 Recovery-9|Armourers mine ore for siege trains under demanding schedules.
KnightlyMonarchy|TournamentTithes|Tournament Tithes|Trade10 Training10 TaxDiscontent11|Tournament grounds attract merchants and demand tolls.
KnightlyMonarchy|PageAndSquire|Page and Squire|Infantry9 Training12 Growth-9|Long apprenticeships prepare young households for military service.
KnightlyMonarchy|VowOfPoverty|Vow of Poverty|Upkeep-11 Happiness3 Trade-8 LowReserves:Recovery7|Frugal orders maintain hospices when royal finances fail.|vow|1|Knightly vow
HereditaryPrincipality|Primogeniture|Primogeniture|Storage12 Influence8 Growth-8|Undivided estates carry greater authority at the cost of younger households.
HereditaryPrincipality|PartibleEstates|Partible Estates|Growth12 Housebuilding10 Influence-10|Dividing estates creates homes but dilutes the prince's authority.
HereditaryPrincipality|CadetBranches|Cadet Branches|Scouting10 Housebuilding10 Trade-8|Junior heirs establish new households beyond established markets.|fief|1|Grant of a fief
HereditaryPrincipality|EstateStewards|Estate Stewards|Harvest11 Storage10 Upkeep8|Stewards administer grain holdings with a paid field guard.
HereditaryPrincipality|DowerLands|Dower Lands|Food8 Recovery10 Growth-7|Protected estates feed and care for surviving spouses.
HereditaryPrincipality|BoundaryCourts|Boundary Courts|CivicBuilding11 TaxDiscontent-9 Roadworks-8|Survey disputes go to court before roads can cross an estate.
HereditaryPrincipality|InwardMarriages|Inward Marriages|Growth10 Trade8 Scouting-9|Local alliances build household businesses but discourage distant contact.
HereditaryPrincipality|YoungerSonsCompanies|Younger Sons' Companies|Training10 March10 Upkeep10|Landless heirs serve as professional officers on the march.
ScholarMonarchy|RoyalExaminers|Royal Examiners|Research13 Training9 Happiness-4|Crown examinations reward educated officers and frustrate unsuccessful candidates.|chair|1|Endowing a teaching chair
ScholarMonarchy|PalaceLibrary|Palace Library|Research14 Storage7 Trade-8|Royal librarians reserve vaults and acquire rare books.
ScholarMonarchy|CourtAstronomers|Court Astronomers|Sailing11 Research10 FarmBuilding-7|Navigation tables take precedence over rural almanacs.
ScholarMonarchy|ScholarsStipends|Scholars' Stipends|Research15 CivicBuilding6 TaxDiscontent9 Surplus:Research6|A prosperous court supports more scholars through dedicated taxes.
ScholarMonarchy|PublicDisputations|Public Disputations|Influence10 Happiness3 Research-7|Open debates build royal popularity but interrupt quiet study.
ScholarMonarchy|RoyalEngineersPrize|Royal Engineers' Prize|Construction10 Research9 Materials-8|Prizes fund experimental structures that consume extra materials.
ScholarMonarchy|AnnotatedLaws|Annotated Laws|TaxDiscontent-12 Research7 March-6|Written rulings support local study and complicate mobilisation.
ScholarMonarchy|LibraryGuards|Library Guards|Fortification12 Recovery9 Training-8|Archive guardians protect libraries and their sick custodians.
CeremonialCrown|StateProcessions|State Processions|Roadworks13 Influence9 Trade-9|Ceremonial routes need good roads and disrupt market traffic.
CeremonialCrown|RoyalPatronageOfArts|Royal Patronage of Arts|Happiness5 CivicBuilding8 TaxDiscontent10|Public galleries delight residents at the taxpayers' expense.
CeremonialCrown|CoronationWorkshop|Coronation Workshop|Industry9 Trade11 Materials-9|Paired craft and market commissions consume ceremonial materials.
CeremonialCrown|SeasonalAudience|Seasonal Audience|Happiness4 TaxDiscontent-9 Construction-8|Open audiences resolve petitions while officials suspend work.
CeremonialCrown|CivicHonours|Civic Honours|Training10 Influence8 Upkeep8|Honour guards parade distinguished citizens before new recruits.
CeremonialCrown|PatronOfHospitals|Patron of Hospitals|Recovery14 CivicBuilding8 Industry-8|Hospital patrons redirect artisans to public health facilities.
CeremonialCrown|RoyalVisits|Royal Visits|March8 Trade10 Roadworks-7 HighTrust:Happiness3|Travelling courts frequent markets and occupy road crews.|tour|1|Making a public appearance
CeremonialCrown|MemorialBeacons|Memorial Beacons|TowerDamage12 Influence8 Timber-8|Memorial watch fires strengthen the guard while consuming timber.
CrownOfConquest|ClaimantGenerals|Claimant Generals|Damage9 Influence7 Upkeep10|Generals campaign under royal titles and expect generous pay.
CrownOfConquest|OccupiedGranaries|Occupied Granaries|Storage14 Hauling9 Happiness-4|Royal quartermasters requisition stores and cargo space.
CrownOfConquest|FortressGovernors|Fortress Governors|TowerDamage13 Fortification9 Growth-9|Royal garrisons occupy land near new strongholds.
CrownOfConquest|AnnexationClerks|Annexation Clerks|CivicBuilding14 TaxDiscontent-7 Research-7|Clerks reconcile local taxes before returning to scholarship.|integrate|1|Registering the occupied title
CrownOfConquest|RoyalSiegeParks|Royal Siege Parks|Siege16 Repairs8 March-10|Engine depots keep siege equipment ready but constrain movement.
CrownOfConquest|SettlersPatents|Settlers' Patents|Housebuilding13 Scouting10 Influence-9|Settlers build on surveyed claims with limited crown oversight.
CrownOfConquest|TributeAuditors|Tribute Auditors|Trade11 Storage9 TaxDiscontent11|Royal auditors recover revenue by inspecting merchants' stores.
CrownOfConquest|CampaignClemency|Campaign Clemency|Recovery12 Happiness3 Siege-9 LowTrust:Influence8|Aid for defeated communities helps restore a contested title.
BoulderingGym|RouteSettersGuild|Route Setters' Guild|Training12 Repairs10 Trade-8|Setters train apprentices in wall maintenance before taking outside work.
BoulderingGym|ModularClimbingWalls|Modular Climbing Walls|Construction11 Quarrying9 Timber-7|Stone panels speed wall assembly while reducing demand for timber crews.|wall|1|Building or extending the wall
BoulderingGym|CrashPadLibrary|Crash Pad Library|Recovery15 Storage8 Industry-8|Shared protective pads support recovery but require workshop time.
BoulderingGym|CrimpSpecialists|Crimp Specialists|Archery11 Training9 Recovery-8|Grip drills improve bow control and strain tired hands.
BoulderingGym|OutdoorBoulderGuides|Outdoor Boulder Guides|Scouting13 Foraging8 CivicBuilding-8|Guides survey wild climbing sites and spend less time indoors.
BoulderingGym|YouthClimbingTeam|Youth Climbing Team|Growth9 Training11 Trade-9|Family coaching creates an early path into competitive sport.
BoulderingGym|ChalkExchange|Chalk Exchange|Trade12 Quarrying8 Storage-8|Climbers trade local minerals and occupy depot space.
BoulderingGym|ProjectSessions|Project Sessions|Training9 Happiness3 Industry-8 LowTrust:Recovery8|Climbers take time off to pursue difficult routes with friends.
EsportOrganization|AcademyTryouts|Academy Tryouts|Training12 Growth7 Industry-8|Junior teams recruit from apprenticeship workshops.
EsportOrganization|AnalystDesks|Analyst Desks|Research11 Scouting10 Upkeep9|Paid analysts scout opponents and publish match findings.
EsportOrganization|SponsorClinics|Sponsor Clinics|Trade10 Recovery9 Training-8|Open clinics reward sponsors and protect players between matches.
EsportOrganization|TravelRoster|Travel Roster|March10 Hauling9 Happiness-3|Road crews travel light through a tiring competitive season.
Restaurant|ApprenticeChefs|Apprentice Chefs|Training11 Food8 Industry-9|Apprentices learn to feed households before joining workshops.|chef|1|Hiring a chef
Restaurant|TestKitchen|Test Kitchen|Research11 Harvest9 Trade-8|Growers and chefs experiment with crops before selling dishes.|lesson|1|Running a kitchen workshop
Restaurant|DiningRoomExtensions|Dining Room Extensions|Construction10 Trade9 FarmBuilding-8|New dining rooms draw work away from farm buildings.|expand|3|Branch expansion
Restaurant|CriticsTable|Critics' Table|Influence10 Trade9 Food-9 FullMeals:Happiness3|Showcase meals earn prestige when civilian tables stay full.
PirateRepublic|LettersOfMarque|Letters of Marque|Sailing12 Trade8 Influence-9|Private captains seek profitable voyages beyond the republic's authority.
PirateRepublic|CareeningParties|Careening Parties|Repairs14 Shipbuilding9 Industry-9|Dock crews restore vessels before returning to land workshops.
PirateRepublic|StolenCharts|Stolen Charts|Scouting11 Sailing12 Research-9|Captured maps guide scouts and sailors while reducing formal study.
PirateRepublic|QuartermastersVote|Quartermaster's Vote|TaxDiscontent-11 Hauling9 Training-8|Crew votes resolve disputes over how to carry the spoils.
TheOneCityRepublic|VerticalLeases|Vertical Leases|Housebuilding15 Growth8 TaxDiscontent11|Stacked homes encourage families while increasing rent disputes.|build|2|Adding a storey
TheOneCityRepublic|ElevatedTramways|Elevated Tramways|Hauling12 Roadworks11 Materials-9|Urban routes move loads quickly at the cost of scarce building supplies.|transit|2|Transit line
TheOneCityRepublic|SpecialistCampuses|Specialist Campuses|Research15 CivicBuilding8 Housebuilding-10|Research blocks claim sites that could have become housing.|campus|2|Specialist college
TheOneCityRepublic|PedestrianSquares|Pedestrian Squares|Happiness5 Recovery8 Trade-8|Traffic restrictions create quiet public spaces and delay merchants.
TheOneCityRepublic|RooftopAllotments|Rooftop Allotments|Harvest11 Food8 Housebuilding-9|Food gardens compete with additional storeys.
TheOneCityRepublic|StackedWarehouses|Stacked Warehouses|Storage18 Hauling7 Construction-9|Vertical stockrooms require specialised foundations.
TheOneCityRepublic|MetropolitanEngineers|Metropolitan Engineers|Repairs14 Construction8 TaxDiscontent10|Public engineering crews maintain dense blocks at the taxpayers' expense.
TheOneCityRepublic|NeighbourhoodDevolution|Neighbourhood Devolution|Happiness4 TaxDiscontent-7 Influence-7 LowTrust:CivicBuilding10|District delegates coordinate civic reconstruction when trust falters.
TheHero|RescueVolunteers|Rescue Volunteers|March12 Recovery9 Training-8|Volunteers practise emergency triage instead of formation drill.|aid-|1|Sponsoring relief
TheHero|OpenReliefFund|Open Relief Fund|TaxDiscontent-9 CivicBuilding8 Storage-6|Public donations pay for shelters at the expense of private reserves.|reserve|1|Preparing a relief fund
TheHero|LastLoaf|Last Loaf|Food10 Happiness3 Trade-9 ShortMeals:Hauling12|Relief wagons bring bread to the hungry before serving markets.
TheHero|TorchlightSearch|Torchlight Search|Scouting15 Foraging6 Timber-7|Searchers learn the backwoods while cutting wood for torches.
TheHero|RebuildingPledge|Rebuilding Pledge|Repairs17 Housebuilding7 Fortification-9|A personal pledge gives damaged homes priority over walls.
TheHero|CitizensMedal|Citizen's Medal|Influence9 Happiness3 Upkeep7 Rescued:Training9|Decorated rescuers teach future volunteers after their first success.
TheHero|LifeboatHouses|Lifeboat Houses|Shipbuilding11 Recovery9 Industry-9|Boatyards supply rescue teams before taking workshop orders.
TheHero|BeaconNetwork|Beacon Network|TowerDamage10 Scouting12 Construction-8|Emergency beacons warn defenders but demand dedicated builders.
TheVillain|MaskedBall|Masked Ball|Trade11 Influence8 Happiness-3|Invited brokers thrive on rumours while neighbours dread the next revelation.|masque|1|Staging a public challenge
TheVillain|PublicRetraction|Public Retraction|TaxDiscontent-9 Trade8 Influence-8|A carefully timed apology restores trade at the cost of mystique.|apology|1|Funding reconciliation
TheVillain|TheatricalLairs|Theatrical Lairs|Fortification15 Quarrying8 Housebuilding-9|A fortress cut into the cliff monopolises the masons.
TheVillain|RivalsBounty|Rival's Bounty|Scouting13 Archery7 Upkeep8 Notorious:Training11|Notoriety draws bounty hunters to lucrative service.
TheVillain|GrandMonologue|Grand Monologue|Influence15 Happiness2 March-9|Crowds applaud the speeches while commanders wait for orders.
TheVillain|EscapeTunnels|Escape Tunnels|March8 IronMining10 Roadworks-8|Miners prepare secret passages ahead of public thoroughfares.
TheVillain|StolenSpotlight|Stolen Spotlight|Trade8 Industry11 Research-8|Workshop impresarios sell copies before scholars finish their prototypes.
TheVillain|DramaticUltimatum|Dramatic Ultimatum|Siege14 TowerDamage9 Trade-10|Wall crews enjoy the spectacle but travellers avoid the border.
TheCelebrity|TourManagers|Tour Managers|Roadworks11 Trade9 Repairs-8|Promoters pave routes to new venues before restoring old halls.|appear|1|Touring the settlements
TheCelebrity|FanClubs|Fan Clubs|Influence11 Happiness3 Industry-7 Popular:Trade9|Devoted supporters leave work early to sell souvenirs to large crowds.
TheCelebrity|AutographStalls|Autograph Stalls|Trade14 Hauling8 Storage-9|Portable stalls sell signed goods directly from storehouses.
TheCelebrity|PublicistsDiary|Publicist's Diary|TaxDiscontent-11 Influence7 Research-8|A regular public diary deflects criticism and occupies court scholars.
TheCelebrity|GalaBenefits|Gala Benefits|Recovery12 CivicBuilding7 Upkeep7|A benefit gala pays for clinics and requires a security detail.
TheCelebrity|GuestPerformers|Guest Performers|Happiness4 Growth6 Food-6|Visiting families enliven the stage and crowd the supper tables.
TheCelebrity|CelebrityDoubles|Celebrity Doubles|Training11 Infantry7 Recovery-8|Painful rehearsals give performers the footwork of trained fighters.
TheCelebrity|BehindTheScenes|Behind the Scenes|Industry10 Construction9 Influence-7|Stage crews build scenery quickly without seeking public credit.
TheStrategist|ContingencyFiles|Contingency Files|Storage13 Repairs8 Trade-9|A fallback plan holds materials for immediate repairs.
TheStrategist|ScenarioReview|Scenario Review|Research11 Training7 March-8|Officers delay deployment to study missed forecasts.|review|1|Abandoning a forecast
TheStrategist|AccurateLedgers|Accurate Ledgers|TaxDiscontent-10 Hauling10 CivicBuilding-9 Foresight:Trade12|A correct forecast helps merchants time their purchases.
TheStrategist|EnemyModels|Enemy Models|Scouting13 Siege9 Archery-8|Scouts reconstruct enemy fortifications for specialist engineers.
TheStrategist|ReservesInDepth|Reserves in Depth|Infantry11 Fortification8 March-10|A layered defence limits the distance a field army can cover.
TheStrategist|TabletopExercises|Tabletop Exercises|Training14 Research6 Upkeep8|Staff colleges rehearse wars with paid instructors.
TheStrategist|MapRoom|Map Room|Roadworks10 Scouting12 Housebuilding-8|Surveyors plan new routes ahead of housing extensions.
TheStrategist|HarvestForecasts|Harvest Forecasts|Harvest13 Food6 Foraging-8|Crop predictions move seasonal labour away from the woods.
TheMentor|PrivateLessons|Private Lessons|Training10 Research11 Trade-9|Personal tutoring draws promising students out of commerce.|teach-|1|Teaching a successor
TheMentor|SuccessorsHandbook|Successor's Handbook|CivicBuilding11 Influence8 Research-7 Graduate:Training10|A trained successor can teach others from a handbook of precedent.
TheMentor|DemonstrationPlot|Demonstration Plot|Harvest12 FarmBuilding9 Timber-8|Practical lessons teach farming in fields reclaimed from woodland.
TheMentor|ShadowCommands|Shadow Commands|Infantry10 March7 Upkeep9|Each command post trains an understudy on campaign.
TheMentor|ApprenticeMasons|Apprentice Masons|Quarrying12 Repairs11 Construction-9|Trainees learn stonework on small repairs before joining major projects.
TheMentor|PupilKitchens|Pupil Kitchens|Food11 Recovery7 Storage-8|Lunch kitchens draw grain from the stores to keep pupils healthy.
TheMentor|SocraticWalks|Socratic Walks|Scouting9 Research10 Industry-7|Pupils study landscapes away from the workshop.
TheMentor|PartingGifts|Parting Gifts|Happiness4 Influence7 Trade-7|Graduating pupils receive presents that would otherwise reach market.
TheChosenOne|SacrificialTreasury|Sacrificial Treasury|Influence13 TaxDiscontent-8 Trade-10|Voluntary offerings give the ruler authority over public funds.|sacrifice|1|Fulfilling a vision through sacrifice
TheChosenOne|VerifiedOmens|Verified Omens|Research9 CivicBuilding9 Industry-8 Fulfilled:Influence12|A fulfilled prophecy lends weight to the scholars' interpretation.
TheChosenOne|ProphecyTrails|Prophecy Trails|Roadworks14 Growth8 Repairs-10|New roads attract settlers before older routes are repaired.
TheChosenOne|DreamInterpreters|Dream Interpreters|Happiness4 Research7 Training-7|Night vigils inspire new ideas and disrupt morning drill.
TheChosenOne|PropheticHarvest|Prophetic Harvest|Harvest15 Storage7 Food-6|A vision of plenty encourages grain storage before daily consumption.
TheChosenOne|SanctuaryVows|Sanctuary Vows|Recovery14 Housebuilding8 Infantry-9|A vow of service sends potential soldiers into refuge work.
TheChosenOne|CelestialPortents|Celestial Portents|Sailing13 Scouting9 Trade-9|Navigators follow promising stars even on unprofitable routes.
TheChosenOne|DestinedGuard|Destined Guard|Infantry12 Archery7 Upkeep10|The chosen ruler keeps a costly mixed escort.
TheLazyRuler|DeputysSeal|Deputy's Seal|CivicBuilding14 Construction6 TaxDiscontent8 Delegated:Roadworks11|A minister with the seal can approve roads on the ruler's behalf.
TheLazyRuler|SurpriseAudit|Surprise Audit|TaxDiscontent-13 Storage8 Trade-9|Inspectors follow missing stores and interrupt exchange.|audit|1|Inspecting the accounts
TheLazyRuler|LateBreakfast|Late Breakfast|Food9 Happiness4 Industry-9|A generous morning meal postpones the first factory shift.
TheLazyRuler|PillowCouncil|Pillow Council|Influence9 Recovery10 March-9|Bedside audiences restore the court before armies receive orders.
TheLazyRuler|RubberStamp|Rubber Stamp|Construction13 Housebuilding8 Repairs-10|Routine permits go straight through while defects await review.
TheLazyRuler|SelfRunningWorkshops|Self-Running Workshops|Industry14 Materials7 Training-9|Workshop foremen draw skilled organisers out of military instruction.
TheLazyRuler|LongWeekends|Long Weekends|Happiness5 Growth7 Construction-10|Extra time at home encourages households and slows contractors.
TheLazyRuler|MinisterialCouriers|Ministerial Couriers|Hauling11 Roadworks9 Upkeep8|A paid relay carries orders between independent ministries.
TheOrdinaryGuy|DayOnSite|Day on Site|Construction7 Repairs10 Research-6 Practised:Housebuilding12|Experience on a building site helps the ruler organise home construction.
TheOrdinaryGuy|NeighboursCart|Neighbour's Cart|Hauling10 Trade6 Storage-6|Lending a cart puts stored goods into circulation.
TheOrdinaryGuy|FirstMuster|First Muster|Training9 Recovery8 Industry-8|Part-time recruits take leave from workshops to learn soldiering.
TheOrdinaryGuy|WeekendGarden|Weekend Garden|Harvest7 Happiness3 Timber-6|Small garden plots replace the edge of the woodlot.
TheOrdinaryGuy|OddJobs|Odd Jobs|Repairs10 Materials7 CivicBuilding-7|Handy residents salvage scrap between major public jobs.
TheOrdinaryGuy|KitchenTableBudget|Kitchen Table Budget|TaxDiscontent-8 Storage8 Influence-6|Households set aside savings before backing national schemes.
TheOrdinaryGuy|LunchBreakFriends|Lunch Break Friends|Recovery8 Happiness3 Hauling-7|Shared breaks lift spirits and shorten delivery rounds.
TheOrdinaryGuy|FirstPayPacket|First Pay Packet|Trade9 Growth7 Upkeep7|A basic service wage lets young families shop locally.
TheAntKeeper|FoundingChamber|Founding Chamber|Research12 Housebuilding8 Quarrying-9|Nest construction informs housing plans but consumes porous stone.|colony-|1|Establishing a colony
TheAntKeeper|ObservationJournal|Observation Journal|Research10 Influence7 Trade-7 Published:CivicBuilding12|Published field records attract support for research buildings.|publish-|1|Publishing a paper
TheAntKeeper|SeedCacheStudies|Seed Cache Studies|Storage15 Harvest7 Foraging-9|Grain keepers study dry seed chambers instead of gathering wild foods.
TheAntKeeper|TrailMapping|Trail Mapping|Hauling13 Roadworks8 Research-8|Surveyors apply foraging routes to the design of freight roads.
TheAntKeeper|BroodCareRotas|Brood Care Rotas|Growth9 Recovery9 Industry-9|Caregivers organise shifts modelled on nursery work.
TheAntKeeper|ColonyVentilation|Colony Ventilation|IronMining11 Quarrying9 Construction-8|Ventilated tunnels require more time to build above ground.
TheAntKeeper|LivingExhibits|Living Exhibits|Happiness3 Trade10 Timber-8|Visitors support woodland exhibits that limit logging.
TheAntKeeper|WorkerCastes|Worker Castes|Industry13 Materials8 Growth-9|Specialised crews work efficiently but spend less time at home.
CityState|QuaysideWard|Quayside Ward|Shipbuilding12 Hauling9 Housebuilding-8|The dock district claims waterfront plots for cranes and slips.
CityState|FountainWard|Fountain Ward|Happiness4 Recovery7 Quarrying-8|The fountain district wins stone for public baths.
CityState|RampartWard|Rampart Ward|TowerDamage13 Fortification9 Growth-8|The old wall district keeps its towers instead of opening land for settlers.
CityState|GardenWard|Garden Ward|Food10 Harvest9 CivicBuilding-9|A gardeners' delegation protects allotments from council expansion.
Charter|OpenCharterSessions|Open Charter Sessions|TaxDiscontent-10 Trade8 Training-7|Negotiators accommodate merchants and leave militia clauses for later.
Charter|NonalignmentClause|Nonalignment Clause|Upkeep-12 Growth7 Influence-8|A small guard welcomes newcomers while keeping foreign commitments modest.
Charter|FoundingWitnesses|Founding Witnesses|Influence10 Happiness3 Industry-7 HighTrust:CivicBuilding9|Trusted witnesses rally volunteers to preserve the original meeting hall.
Charter|SunsetProvisions|Sunset Provisions|Research12 Repairs8 Fortification-7|Frequent reviews favour practical revisions over permanent defences.
SovereignAssembly|MeetingGreen|Meeting Green|Happiness4 CivicBuilding9 FarmBuilding-9|A permanent meeting ground reserves land outside the town.
SovereignAssembly|QuorumRunners|Quorum Runners|March9 Scouting10 Hauling-8|Runners summon outlying voters before collecting freight.
SovereignAssembly|AssemblyKitchens|Assembly Kitchens|Food11 Recovery9 Storage-10|Citizens travelling to vote receive meals from the public stores.
SovereignAssembly|SpeakersSteps|Speaker's Steps|Influence10 Quarrying11 Construction-8|Stonecutters carve a platform for speakers ahead of ordinary contracts.
Commonwealth|HoursOwed|Hours Owed|Repairs15 Roadworks8 Industry-9|Residents repay public debts by working on the roads.
Commonwealth|CivicLodgers|Civic Lodgers|Housebuilding13 Growth7 Trade-9|Hosting families earn service credit instead of charging rent.
Commonwealth|MutualClinic|Mutual Clinic|Recovery13 Happiness3 TaxDiscontent8|Household levies purchase care for residents with service credits.
Commonwealth|ServiceRegister|Service Register|CivicBuilding11 Hauling9 Research-9|Clerks record labour contributions to public deliveries before cataloguing books.
DirectDemocracy|BallotStalls|Ballot Stalls|Trade10 TaxDiscontent-8 Storage-9|Markets host budget votes in places once reserved for stock.
DirectDemocracy|OrderedRecount|Ordered Recount|Influence9 Happiness3 March-7 LowTrust:TaxDiscontent-11|A careful recount reassures sceptical taxpayers but delays mobilisation.
DirectDemocracy|PriorityPoll|Priority Poll|Roadworks11 Housebuilding9 Fortification-8|Voters choose town improvements over new garrison works.
DirectDemocracy|ReferendumFestivals|Referendum Festivals|Growth8 Happiness4 Food-8|Polling days bring families together for communal suppers.
FederalRepublic|RevenueShares|Revenue Shares|TaxDiscontent-13 Roadworks8 Influence-8|States retain a portion of tax revenues for local roads.
FederalRepublic|InterstateDepots|Interstate Depots|Hauling12 Storage10 Housebuilding-8|State warehouses take priority at regional crossroads.
FederalRepublic|JointGuardTreaty|Joint Guard Treaty|Training10 Fortification11 March-9|Regional troops practise defending common borders before marching abroad.
FederalRepublic|EqualisationFund|Equalisation Fund|FarmBuilding12 CivicBuilding9 Trade-8 LowReserves:Repairs10|A common fund repairs poorer districts before granting trade concessions.
JudicialRepublic|CircuitHearings|Circuit Hearings|TaxDiscontent-8 Roadworks12 Hauling-7|Travelling courts requisition carts for regional hearings.
JudicialRepublic|ReportedJudgements|Reported Judgements|Research11 Influence9 CivicBuilding-9|Accessible precedents require publication before public construction proceeds.
JudicialRepublic|RestitutionOrders|Restitution Orders|Repairs13 Growth8 Trade-8|Households win compensation from negligent merchants.
JudicialRepublic|EmergencyInjunction|Emergency Injunction|Happiness3 Recovery9 Construction-7 ShortMeals:Food12|Judges suspend work during shortages and direct aid to households.
MunicipalLeague|SharedFireBrigades|Shared Fire Brigades|Repairs16 Recovery7 Upkeep8|Paid crews cross town boundaries to restore damaged neighbourhoods.
MunicipalLeague|MunicipalProcurement|Municipal Procurement|Materials11 Construction9 Trade-8|Joining orders gives councils first claim on building supplies.
MunicipalLeague|ConnectingMarkets|Connecting Markets|Hauling12 Trade11 Roadworks-8|Town agreements favour freight on existing routes over new links.
MunicipalLeague|TwinLibraries|Twin Libraries|Research12 Influence7 Industry-7|Borrowing agreements send skilled copyists from workshops into archives.
Parliamentary|WhipsList|Whip's List|Training10 Influence9 Happiness-3|Party organisers enforce strict attendance at service votes.
Parliamentary|ConfidenceSupply|Confidence Supply|Storage11 TaxDiscontent-9 Construction-8 HighTrust:Trade10|An agreed budget reassures traders while the coalition remains popular.
Parliamentary|OppositionBenches|Opposition Benches|Research9 Happiness4 Influence-9|Public criticism creates space for competing ideas and weakens cabinet authority.
Parliamentary|CoalitionHousing|Coalition Housing|Housebuilding12 CivicBuilding9 Quarrying-8|Minor parties extract guarantees for homes and local halls from the stone budget.
SortitionSenate|BuildersLot|Builder's Lot|Construction12 Repairs8 Research-8|A builder appointed by lot gives practical maintenance priority over study.
SortitionSenate|BakersLot|Baker's Lot|Food12 Harvest7 Storage-8|A working baker asks the senate to release grain early.
SortitionSenate|VeteransLot|Veteran's Lot|Training12 Recovery8 Trade-9|A former soldier sponsors rehabilitation instead of market promotion.
SortitionSenate|CaravanersLot|Caravaner's Lot|Trade12 Scouting10 FarmBuilding-9|A route guide wins senate backing for caravans before new farmsteads.
PresidentialRepublic|CampaignTrain|Campaign Train|Roadworks13 Trade9 Recovery-8|A demanding tour opens routes to regional markets and exhausts the escort.|campaign|2|Campaigning
PresidentialRepublic|FirstHundredDays|First Hundred Days|Construction11 Training8 TaxDiscontent9 Early:CivicBuilding12|The first cabinet borrows heavily to finish a public works programme.
PresidentialRepublic|VetoCounsel|Veto Counsel|Research12 TaxDiscontent-8 Industry-9|Analysts scrutinise spending bills before funding factory expansion.
PresidentialRepublic|CabinetBriefings|Cabinet Briefings|Scouting12 Influence9 Research-8|Briefings prioritise current intelligence over long investigations.
PresidentialRepublic|FarmVote|Farm Vote|Harvest14 FarmBuilding9 Storage-9|Farm grants buy field equipment before barn extensions.
PresidentialRepublic|PresidentialDetail|Presidential Detail|Infantry11 Scouting9 Upkeep10|A permanent security detail surveys every public appearance.
PresidentialRepublic|NationalAddress|National Address|Influence11 Happiness3 Training-8 LowTrust:TaxDiscontent-9|Troops attend public addresses that explain unpopular taxes.
PresidentialRepublic|RunningMate|Running Mate|CivicBuilding10 Repairs11 March-7|A deputy handles local repairs while both officeholders review campaigns.
SemiPresidentialRepublic|SharedPortfolio|Shared Portfolio|Research10 CivicBuilding10 Construction-9|Both offices supervise school design before approving construction.
SemiPresidentialRepublic|CabinetCohabitation|Cabinet Cohabitation|TaxDiscontent-11 Trade8 Influence-9|Two rival mandates find common ground on business taxation.|accord|1|A power-sharing accord
SemiPresidentialRepublic|DomesticPremier|Domestic Premier|Housebuilding13 Food9 Siege-8|The premier diverts military works funds to homes and kitchens.
SemiPresidentialRepublic|ForeignPresidency|Foreign Presidency|Influence13 Sailing9 FarmBuilding-10|Presidential missions secure maritime links before local agriculture.
SemiPresidentialRepublic|CountersignedOrders|Countersigned Orders|Upkeep-11 Training11 March-8|Dual signatures keep spending tight but slow dispatch.
SemiPresidentialRepublic|DivisionOfWorks|Division of Works|Construction12 Roadworks10 Repairs-10|Each office opens projects in its own field before funding maintenance.
SemiPresidentialRepublic|TwoPublicSeals|Two Public Seals|Happiness3 TaxDiscontent-10 Industry-7 HighTrust:Influence9|Agreement between trusted leaders lends authority to an otherwise slow approval process.
SemiPresidentialRepublic|JointCrisisDesk|Joint Crisis Desk|Recovery12 Hauling8 Research-7 ShortMeals:Food11|Both administrations release clerks and carts for urgent relief.
RepresentativeDemocracy|BoundaryCommission|Boundary Commission|Scouting11 Research8 Influence-7|Survey teams publish district boundaries independently of the government.|redraw|1|Redrawing constituencies
RepresentativeDemocracy|RuralSeats|Rural Seats|FarmBuilding14 Harvest8 CivicBuilding-9|Country delegates secure farm equipment before funding the capital.
RepresentativeDemocracy|UrbanSeats|Urban Seats|Housebuilding13 Industry8 Foraging-9|Urban delegates direct labour into housing and factory districts.
RepresentativeDemocracy|CoastalSeats|Coastal Seats|Shipbuilding13 Sailing8 Roadworks-8|Harbour constituencies prefer links by water to inland roads.
RepresentativeDemocracy|MarginalDistricts|Marginal Districts|Construction9 Trade11 TaxDiscontent9|Close races attract construction contracts at taxpayers' expense.
RepresentativeDemocracy|ConstituencySurgeries|Constituency Surgeries|Recovery10 Happiness4 Training-9|Representatives bring medical petitions to the floor before service bills.
RepresentativeDemocracy|LocalSpendingReturns|Local Spending Returns|Roadworks12 Repairs9 Influence-8|Districts reward bridge maintenance over central prestige.
RepresentativeDemocracy|PostalBallots|Postal Ballots|Hauling11 TaxDiscontent-9 Storage-7|Regular postal deliveries reach taxpayers beyond the meeting halls.
ParticipatoryDemocracy|NeighbourhoodGrants|Neighbourhood Grants|Housebuilding12 Happiness3 TaxDiscontent7|Residents use a local levy to finance their own housing proposals.|fund|2|Funding the winning proposal
ParticipatoryDemocracy|SchoolProposals|School Proposals|Research13 CivicBuilding9 Materials-8|Citizen juries grant schools first choice of building supplies.
ParticipatoryDemocracy|VolunteerEstimates|Volunteer Estimates|Repairs14 TaxDiscontent-8 Construction-9|Public cost estimates catch inflated repair bills before work begins.
ParticipatoryDemocracy|OpenProcurementFair|Open Procurement Fair|Trade12 Materials8 Storage-9|Suppliers sell goods directly to project teams at open fairs.
ParticipatoryDemocracy|BudgetTokens|Budget Tokens|Happiness3 Trade10 Influence-8|Market districts trade support for popular projects beyond central control.
ParticipatoryDemocracy|ParkStewardship|Park Stewardship|Foraging13 Recovery9 Timber-9|Citizen stewards protect edible plants and walking trails from timber crews.
ParticipatoryDemocracy|ChildrensBudget|Children's Budget|Growth11 Food8 Industry-8|Families choose school kitchens before industrial equipment.
ParticipatoryDemocracy|CivicDividend|Civic Dividend|TaxDiscontent-10 Growth7 Fortification-9 Surplus:Housebuilding13|Prosperous districts return excess defence funds as housing support.
LiquidDemocracy|ScienceProxies|Science Proxies|Research14 Industry7 Influence-9|Voters lend authority over laboratory spending to technical specialists.
LiquidDemocracy|GrainDelegates|Grain Delegates|Harvest11 Storage11 Trade-9|Farmers authorised to manage reserves withhold grain from sale.
LiquidDemocracy|InstantRevocation|Instant Revocation|TaxDiscontent-9 Happiness3 Construction-7 LowTrust:Influence10|Recalling a failed proxy restores public authority but interrupts projects.
LiquidDemocracy|ChainsOfTrust|Chains of Trust|Influence12 Trade8 Training-9 HighTrust:CivicBuilding11|Trusted delegates recruit district partners to build shared halls.
LiquidDemocracy|SingleIssueBallots|Single Issue Ballots|Archery11 TowerDamage10 Infantry-8|Defence delegates secure bows and tower crews in separate votes.
LiquidDemocracy|ProxyRegisters|Proxy Registers|Research10 TaxDiscontent-10 Hauling-7|Public delegation records require a steady flow of paperwork.|register|1|Registering delegates
LiquidDemocracy|SeafarersMandate|Seafarers' Mandate|Sailing11 Shipbuilding10 Fortification-10|Ship crews vote on the naval budget ahead of garrison captains.
LiquidDemocracy|DelegationCap|Delegation Cap|Happiness4 Growth7 Influence-9|Small mandates protect households against dominant speakers.
ConsensusDemocracy|ObjectionRegister|Objection Register|TaxDiscontent-12 Research8 Construction-9|Clerks document objections and resolve expenses before ground breaks.
ConsensusDemocracy|VillageMediators|Village Mediators|Recovery10 Happiness4 Influence-8|Mediators settle local disputes before referring them to the capital.|mediate|1|Mediating objections
ConsensusDemocracy|StandAsideRule|Stand Aside Rule|Trade10 Hauling8 TaxDiscontent7|A minority lets a supply agreement proceed while withholding budget approval.
ConsensusDemocracy|QuietDiplomacy|Quiet Diplomacy|Upkeep-12 Trade8 Scouting-10|Discreet agreements replace armed escorts along established routes.
ConsensusDemocracy|CompromiseGardens|Compromise Gardens|Harvest11 Growth9 Quarrying-8|Farmers and neighbours protect community gardens from quarry claims.
ConsensusDemocracy|ConsensusWorkshops|Consensus Workshops|Industry12 Repairs9 March-9|Workshop crews agree on maintenance shifts before supplying a march.
ConsensusDemocracy|WholeCouncilPledge|Whole Council Pledge|CivicBuilding11 Influence9 Training-8 HighTrust:Construction10|A trusted council recruits workers from every constituency for agreed projects.
ConsensusDemocracy|MinorityAmendments|Minority Amendments|Housebuilding10 TaxDiscontent-10 Fortification-9|Defence bills reserve funds for housing groups that object to new walls.
DeliberativeDemocracy|PanelHonoraria|Panel Honoraria|Research11 Influence9 TaxDiscontent8|Compensation lets households take part in longer hearings.|panel|2|Appointing a panel
DeliberativeDemocracy|WitnessProtection|Witness Protection|Scouting10 Happiness4 Upkeep8|Protected testimony informs the public through paid guards.
DeliberativeDemocracy|FactFindingTours|Fact Finding Tours|Roadworks11 Scouting11 Industry-9|Citizens inspect works across the country before judging industrial claims.
DeliberativeDemocracy|PublishedEvidence|Published Evidence|Research13 Trade8 Influence-9|Merchants and scholars examine claims independently of government briefings.
DeliberativeDemocracy|PublicCrossExamination|Public Cross Examination|TaxDiscontent-10 Training8 Construction-7|Questioning sharpens officials' preparation and extends project approvals.
DeliberativeDemocracy|FieldDemonstrations|Field Demonstrations|Harvest12 Materials7 Research-8|Panel members test crop proposals in fields and workshops before returning to study.
DeliberativeDemocracy|MinorityReport|Minority Report|Happiness4 Research7 Trade-7 LowTrust:Influence10|Publishing dissent improves credibility when public trust is scarce.
DeliberativeDemocracy|MedicalPanel|Medical Panel|Recovery15 Food7 Training-9|A health inquiry protects nutrition and shortens military drills.
CouncilRepublic|VillageDelegations|Village Delegations|FarmBuilding13 Foraging8 CivicBuilding-9|Village delegates defend foraging paths and agricultural outbuildings.
CouncilRepublic|TownDelegations|Town Delegations|Trade11 Repairs10 Food-8|Town councils direct labour from food preparation into market repairs.
CouncilRepublic|RegionalCaucus|Regional Caucus|Roadworks14 Hauling9 Industry-10|Regional speakers negotiate routes for goods between council towns.|region|1|Calling a regional council
CouncilRepublic|DelegateRecall|Delegate Recall|TaxDiscontent-11 Happiness3 Research-9|Replacing unpopular delegates delays long-term research programmes.
CouncilRepublic|CouncilApprentices|Council Apprentices|Training10 CivicBuilding11 Trade-8|Council apprentices learn public administration before commercial work.
CouncilRepublic|SettlementCharters|Settlement Charters|Growth12 Housebuilding7 Influence-9|New residents gain local representation before accepting central oversight.
CouncilRepublic|UpperCouncilLevy|Upper Council Levy|Infantry11 Training10 TaxDiscontent11|District quotas equip infantry at the expense of local taxpayers.
CouncilRepublic|CouncilReliefPool|Council Relief Pool|Recovery12 Storage8 Construction-10 ShortMeals:Hauling14|Shared stores release carts for emergency food deliveries.
BicameralRepublic|HouseOfTowns|House of Towns|Housebuilding14 Trade8 FarmBuilding-9|The population chamber gives urban markets priority in development votes.
BicameralRepublic|HouseOfLands|House of Lands|Harvest10 Timber11 CivicBuilding-8|Territorial delegates secure woodland rights and land for cultivation.
BicameralRepublic|ConferenceCommittee|Conference Committee|TaxDiscontent-9 Influence11 March-9|Members settle revenue disputes before authorising campaigns.|conference|1|Calling a conference
BicameralRepublic|MoneyBillPrivilege|Money Bill Privilege|Trade12 Storage8 Happiness-3|The lower chamber directs import fees over regional objections.
BicameralRepublic|RegionalVeto|Regional Veto|Foraging14 Growth7 Quarrying-10|A territorial veto protects settlement land from national quarries.
BicameralRepublic|PairedReadings|Paired Readings|Research13 Repairs7 Construction-8|Review in both chambers catches design defects before building begins.
BicameralRepublic|JointDefenceSession|Joint Defence Session|Fortification11 Training10 Upkeep10|A joint defence vote funds year-round exercises inside border walls.
BicameralRepublic|ApportionedSeats|Apportioned Seats|Happiness3 TaxDiscontent-9 Industry-7 HighTrust:Influence10|Regular reviews of representation strengthen a trusted national mandate.
ConstitutionalRepublic|EntrenchedRights|Entrenched Rights|Happiness4 Growth8 Training-9|Constitutional household privileges limit the length of compulsory drill.
ConstitutionalRepublic|FiscalAmendment|Fiscal Amendment|Upkeep-13 Trade7 Siege-8|A binding spending ceiling curbs military purchases and reassures merchants.
ConstitutionalRepublic|PropertyGuarantees|Property Guarantees|Housebuilding11 Industry11 Roadworks-9|Secure tenancies favour private development over compulsory road purchases.
ConstitutionalRepublic|FoundingConvention|Founding Convention|CivicBuilding13 Research8 Hauling-9 Early:Influence9|A travelling convention studies the founding charter and unites early settlements.|convention|2|Calling a convention
ConstitutionalRepublic|RatificationCircuit|Ratification Circuit|Roadworks11 Influence11 Materials-9|Ratification requires durable routes between provincial meetings.
ConstitutionalRepublic|SupermajorityBudget|Supermajority Budget|TaxDiscontent-13 Storage7 Construction-10|Proposals need broad consent before the treasury releases stocks.
ConstitutionalRepublic|RightOfAssembly|Right of Assembly|Trade9 Happiness4 Fortification-8|Meeting grounds draw traders and leave less room for fortifications.
ConstitutionalRepublic|JudicialIndependence|Judicial Independence|Research10 Recovery9 Influence-7 LowTrust:TaxDiscontent-9|Independent appeals protect taxpayers and injured workers during an unpopular term.
GreenRepublic|WetlandVotes|Wetland Votes|Foraging14 Recovery8 FarmBuilding-9|Voters preserve edible marsh plants and clean water from drainage schemes.
GreenRepublic|UrbanCanopy|Urban Canopy|Happiness4 Housebuilding7 Timber-9|Shade trees make new streets attractive but restrict cutting.
GreenRepublic|ReclamationBonds|Reclamation Bonds|Repairs13 Materials9 Quarrying-9|Quarries must recover materials and restore old sites before expanding.
GreenRepublic|CleanRiverMandate|Clean River Mandate|Food10 Sailing9 Industry-9|River protections assist fisheries and navigation while constraining workshops.
GreenRepublic|PollinatorReserves|Pollinator Reserves|Harvest14 Growth6 Construction-8|Flower corridors protect crops and limit the reach of contractors.
GreenRepublic|GreenBelt|Green Belt|FarmBuilding11 Harvest9 Housebuilding-8|Local votes preserve farmland at the edge of town.
GreenRepublic|CitizenAirWatch|Citizen Air Watch|Research12 Recovery8 IronMining-9|Observers monitor dust and win breaks for miners.
GreenRepublic|CircularProcurement|Circular Procurement|Materials12 Repairs10 Trade-10 LowReserves:Industry9|Public contracts favour refurbished tools when import money runs short.
SocialRepublic|RentAgreement|Rent Agreement|Housebuilding11 Happiness4 Trade-9|A rent settlement gives families security and lowers landlords' returns.
SocialRepublic|MinimumBasket|Minimum Basket|Food12 Growth9 Storage-10|Guaranteed groceries move from warehouses into family kitchens.
SocialRepublic|WageBoard|Wage Board|Industry13 TaxDiscontent-8 Upkeep9|A negotiated wage schedule includes service personnel.
SocialRepublic|PublicDispensaries|Public Dispensaries|Recovery16 CivicBuilding7 Materials-9|Residents secure supplies for clinics through the social contract.
SocialRepublic|ShorterWorkingDay|Shorter Working Day|Happiness5 Recovery7 Industry-10|A negotiated rest period helps families recover between shifts.
SocialRepublic|JobGuarantee|Job Guarantee|Roadworks12 Construction8 TaxDiscontent10|Guaranteed employment places idle workers on public contracts.
SocialRepublic|IncomeInsurance|Income Insurance|TaxDiscontent-11 Trade9 Fortification-9|Income protection keeps households spending and limits the defence budget.
SocialRepublic|EmergencyTenancies|Emergency Tenancies|Housebuilding12 Growth8 CivicBuilding-10 ShortMeals:Food10|Temporary leases include food assistance during household emergencies.
CooperativeRepublic|MemberDividends|Member Dividends|Trade11 Happiness3 Storage-8|Seasonal profits flow to members instead of filling warehouses.
CooperativeRepublic|RotatingForemen|Rotating Foremen|Training11 Repairs9 Industry-7|Workers exchange supervisory roles to learn maintenance skills.
CooperativeRepublic|EquipmentShares|Equipment Shares|Materials13 FarmBuilding9 Trade-10|Members pool machinery for farm construction before selling equipment.
CooperativeRepublic|WorkerDirectors|Worker Directors|Industry11 TaxDiscontent-9 Influence-8|Elected directors report directly to their workforce.
CooperativeRepublic|MutualCreditUnion|Mutual Credit Union|Housebuilding12 Trade8 Storage-8|Member deposits finance construction and small local businesses.
CooperativeRepublic|CollectivePurchasing|Collective Purchasing|Food12 Materials8 Hauling-8|Members buy necessities in bulk and fill the available carts.
CooperativeRepublic|DockersCooperative|Dockers' Cooperative|Shipbuilding12 Hauling10 Sailing-7|Crews spend longer in port to share unloading and repair work.
CooperativeRepublic|CooperativeChildcare|Cooperative Childcare|Growth11 Recovery8 Training-8|Shared nurseries draw instructors from service schools.
PirateDemocracy|PrizeBallot|Prize Ballot|Trade12 Happiness3 Upkeep10|Crews vote themselves generous shares after voyages.
PirateDemocracy|ElectedNavigator|Elected Navigator|Sailing14 Scouting9 Infantry-9|Crew ballots reward experienced pilots before land commanders.
PirateDemocracy|CaptainsOnTrial|Captains on Trial|TaxDiscontent-12 Influence8 March-8|Hearings over disputed shares delay the next expedition.
PirateDemocracy|BoardingVote|Boarding Vote|Infantry12 Training9 Sailing-8|A crew trained to take prizes spends fewer hours under sail.
PirateDemocracy|SharedRepairDock|Shared Repair Dock|Shipbuilding15 Repairs8 Timber-9|Sailors reserve timber cutters for communal refits.
PirateDemocracy|IslandRendezvous|Island Rendezvous|Scouting13 Trade7 Housebuilding-7|Temporary markets appear wherever crews meet to plan expeditions.
PirateDemocracy|CommonPowderChest|Common Powder Chest|Siege12 TowerDamage9 Storage-10|Collective munitions stores displace ordinary cargo.
PirateDemocracy|ShipmatesPension|Shipmates' Pension|Recovery12 Growth7 Upkeep9|A share of fleet wages supports injured crew and families.
FrontierDemocracy|HomesteadFranchise|Homestead Franchise|Housebuilding14 Growth8 CivicBuilding-10|Building a family home gives settlers a political stake before formal halls open.
FrontierDemocracy|ClaimSurveyors|Claim Surveyors|Scouting14 Quarrying8 Industry-9|Frontier surveys identify quarries and draw labour away from workshops.
FrontierDemocracy|RoadToRepresentation|Road to Representation|Roadworks15 Hauling7 Trade-9|New towns prioritise links to assembly routes before market building.
FrontierDemocracy|OutpostBallots|Outpost Ballots|Fortification11 TowerDamage11 Food-8|Remote voters seek stronger watch posts before local kitchens.
FrontierDemocracy|PioneerPlots|Pioneer Plots|FarmBuilding14 Harvest7 Timber-8 Early:Growth11|Young settlements offer working farms to incoming families.
FrontierDemocracy|TerritorialRiders|Territorial Riders|March12 Scouting8 Upkeep9|Mounted couriers connect frontier polls at a steady service cost.
FrontierDemocracy|MinerDelegates|Miner Delegates|IronMining13 Quarrying10 Foraging-9|Mining delegates secure extraction rights near former gathering grounds.
FrontierDemocracy|SettlementCensus|Settlement Census|Growth9 Research10 Hauling-8|Travelling enumerators record family needs and claim space on supply carts.
DigitalDemocracy|RemoteQuorum|Remote Quorum|CivicBuilding11 Research10 Roadworks-9 Late:Influence9|Distant delegates gain authority as communication systems mature.
DigitalDemocracy|BallotRelays|Ballot Relays|Scouting13 TowerDamage8 Materials-9|Signal relays extend warning time and consume precision parts.
DigitalDemocracy|OpenSourceBallots|Open Source Ballots|Research14 TaxDiscontent-7 Trade-8|Public ballot designs invite inspection and compete with private software.
DigitalDemocracy|CommunityTerminals|Community Terminals|Happiness4 CivicBuilding8 Housebuilding-9|Shared meeting rooms offer voting access on residential streets.
DigitalDemocracy|PublicDataTrust|Public Data Trust|Research11 Trade10 Influence-8|Independent trustees release commercial records for public study.
DigitalDemocracy|OnlineTraining|Online Training|Training13 Industry8 Recovery-8|Evening instruction teaches workshop skills during ordinary rest hours.
DigitalDemocracy|LiveServiceMap|Live Service Map|Repairs15 Hauling8 Research-9|Public reports guide repair crews before researchers finish formal surveys.
DigitalDemocracy|OfflineSafeguards|Offline Safeguards|Storage13 TaxDiscontent-7 Industry-8 LowTrust:Influence10|Paper reserves preserve a credible vote during public distrust.
CitizensInitiativeRepublic|DoorstepCanvass|Doorstep Canvass|Scouting9 Happiness4 Industry-8|Workers take time off to hear neighbours' concerns.
CitizensInitiativeRepublic|SignatureClerks|Signature Clerks|TaxDiscontent-12 CivicBuilding8 Trade-8|Public counters check taxpayers' signatures before processing market licences.
CitizensInitiativeRepublic|PetitionCaravans|Petition Caravans|Hauling11 Roadworks9 Training-8|Organisers share transport with villages sending petitions.
CitizensInitiativeRepublic|BallotPamphlets|Ballot Pamphlets|Research10 Influence11 Timber-8|Printed arguments reach distant readers and consume wood pulp.
CitizensInitiativeRepublic|PopularWorksBill|Popular Works Bill|Construction13 Repairs9 Storage-10|A successful works petition releases tools from public reserves.
CitizensInitiativeRepublic|SchoolhouseInitiative|Schoolhouse Initiative|Research11 Growth8 FarmBuilding-9|Parents campaign for classrooms before more agricultural buildings.
CitizensInitiativeRepublic|VeteransPetition|Veterans' Petition|Recovery14 Infantry8 Upkeep8|Former soldiers obtain better care through a petition for service funding.
CitizensInitiativeRepublic|PetitionDeadline|Petition Deadline|March10 Scouting11 Happiness-3|Couriers rush signatures to the capital through the night.
TownMeetingFederation|HostKitchens|Host Kitchens|Food11 Trade9 Storage-9|Host towns feed travelling speakers from their stores and welcome traders.
TownMeetingFederation|RotatingInns|Rotating Inns|Housebuilding12 Recovery9 FarmBuilding-9|Innkeepers prepare beds for the next meeting before adding barns.
TownMeetingFederation|PavedCircuit|Paved Circuit|Roadworks13 March8 Timber-7|Road crews reinforce each approach with heavy wooden decking.
TownMeetingFederation|LocalMinutes|Local Minutes|Research10 TaxDiscontent-9 Hauling-7|Meeting records travel with every delegation and explain local spending.
TownMeetingFederation|TownCriers|Town Criers|Influence12 Happiness3 Training-9|Public notices call residents away from drill to hear proceedings.
TownMeetingFederation|MeetingFerries|Meeting Ferries|Sailing13 Shipbuilding8 Roadworks-9|River towns arrange ferries before asking for bridges.
TownMeetingFederation|GuestWorkshops|Guest Workshops|Industry11 Repairs9 Growth-8|Visiting specialists stay for a repair season before moving on.
TownMeetingFederation|EmergencyVenue|Emergency Venue|CivicBuilding14 Recovery7 Trade-9 LowTrust:Happiness3|A politically neutral hall offers space for difficult meetings.
RecallDemocracy|PerformanceLedger|Performance Ledger|Research11 TaxDiscontent-11 Construction-8|Residents compare spending with completed works before approving new projects.
RecallDemocracy|InterimCustodians|Interim Custodians|Storage13 Repairs9 Influence-10|Caretakers protect essential stocks and avoid political initiatives.
RecallDemocracy|OpenRecallHearing|Open Recall Hearing|Happiness4 Influence7 Industry-8 LowTrust:TaxDiscontent-12|A public hearing gives dissatisfied taxpayers a route to challenge officeholders.
RecallDemocracy|LocalRecallTeams|Local Recall Teams|Scouting11 Roadworks10 Training-8|Organisers visit outlying districts to collect petitions.
RecallDemocracy|ReplacementBallot|Replacement Ballot|Training10 CivicBuilding9 Research-8|Temporary officers organise voting halls before resuming research oversight.
RecallDemocracy|ProtectionPeriod|Protection Period|Construction12 Industry9 Happiness-4|New officials complete projects during a grace period that frustrates critics.
RecallDemocracy|IndependentScrutineers|Independent Scrutineers|TaxDiscontent-12 Trade9 Upkeep7|Paid observers reassure households and local merchants.
RecallDemocracy|RevokedMandates|Revoked Mandates|Repairs11 Recovery10 Siege-9|Residents redirect cancelled war contracts to damaged settlements.
CoalitionCommonwealth|AgrarianPact|Agrarian Pact|Harvest13 Storage8 Industry-9|Farm delegates secure grain stores in exchange for supporting the cabinet.
CoalitionCommonwealth|LabourAccord|Labour Accord|Industry13 Recovery7 Upkeep10|Mutual concessions improve workshop care and raise military wages.
CoalitionCommonwealth|CommerceBloc|Commerce Bloc|Trade14 Hauling7 Fortification-9|Merchants secure freight routes before border works begin.
CoalitionCommonwealth|DefencePartners|Defence Partners|Infantry11 Fortification10 TaxDiscontent10|A defence bloc negotiates permanent garrison funding.
CoalitionCommonwealth|PolicyExchange|Policy Exchange|Research10 CivicBuilding10 March-8|Parties exchange votes on schools and civic halls before clearing deployments.
CoalitionCommonwealth|CoalitionArbiter|Coalition Arbiter|Influence10 TaxDiscontent-10 Training-9|A neutral chair settles budget disputes before approving the training calendar.
CoalitionCommonwealth|MinorPartnerGuarantee|Minor Partner Guarantee|Growth8 Happiness4 Trade-8|A small family party secures market holidays for parents.
CoalitionCommonwealth|ConfidenceReserve|Confidence Reserve|Storage14 Repairs7 Construction-8 LowTrust:Influence11|Ministers regain authority by releasing maintenance supplies during a confidence crisis.
ImperialBureaucracy|DocketClerks|Docket Clerks|CivicBuilding12 Repairs7 Research-8|A queue for repair permits clears routine cases before library requests.|registry|1|Opening an administrative office
ImperialBureaucracy|DuplicateSeals|Duplicate Seals|Hauling10 Trade8 TaxDiscontent8|Provincial counters issue freight papers locally and collect an extra fee.
ImperialBureaucracy|PetitionOffice|Petition Office|TaxDiscontent-12 Happiness3 Construction-9 LowTrust:Influence10|Hearing appeals delays contracts but restores faith in the capital during disputes.
ImperialBureaucracy|ArchiveAnnexes|Archive Annexes|Storage14 Research8 Housebuilding-9|The chancery leases residential space for stores and searchable records.
Directorate|RotatingCommands|Rotating Commands|Scouting12 Training9 Fortification-8|Senior officers learn new frontiers at the expense of permanent defensive works.
Directorate|QuartermastersChair|Quartermaster's Chair|Hauling13 Upkeep-8 Trade-9|A voting quartermaster obtains military supplies on terms merchants dislike.
Directorate|VeteransCaucus|Veterans' Caucus|Recovery11 Infantry10 Growth-9|Long-serving officers retain recovering veterans instead of releasing them to their families.
Directorate|JointStaffCollege|Joint Staff College|Research10 Archery11 March-9 HighTrust:Training9|Commanders share range studies between postings and attract recruits when the council is trusted.
MilitaryDictatorship|GarrisonStipends|Garrison Stipends|Infantry12 Fortification9 Upkeep11|Regular allowances bind defensive units to the field marshal.
MilitaryDictatorship|SeparateArsenals|Separate Arsenals|Storage14 IronMining8 Hauling-9|Dividing the iron reserve among rival commands increases supply distances.
MilitaryDictatorship|MarshalsInspectors|Marshal's Inspectors|Scouting12 Upkeep-8 Training-7|Inspections uncover inflated payrolls and interrupt officer courses.
MilitaryDictatorship|TransferWarrants|Transfer Warrants|March12 Scouting7 Recovery-8|Frequent changes of station prevent officers from building a local following.
MilitaryDictatorship|RetirementEstates|Retirement Estates|FarmBuilding13 Harvest9 Infantry-10|Senior officers leave active companies to oversee productive estates.
MilitaryDictatorship|OathDay|Oath Day|Influence12 Training8 Trade-9 LowTrust:Happiness3|A public oath closes markets for drill and reassures residents during uncertainty.
MilitaryDictatorship|CivilianQuartermasters|Civilian Quartermasters|Materials10 Hauling11 Siege-8|Civilian dispatchers deny siege commanders exclusive control of building supplies.
MilitaryDictatorship|DividedGuard|Divided Guard|TowerDamage13 Archery8 March-10|Independent tower companies secure the capital and cannot deploy quickly.
PersonalistDictatorship|PersonalAudiences|Personal Audiences|Influence12 Happiness3 CivicBuilding-8 HighTrust:Trade10|Access to the ruler attracts traders when public confidence is high and distracts civic officials.
PersonalistDictatorship|SealedInstructions|Sealed Instructions|Storage11 Fortification10 Construction-9|Private orders protect reserves and walls while contractors await the seal.
PersonalistDictatorship|PortraitWorkshops|Portrait Workshops|Industry11 Influence9 Timber-8|State commissions keep framing shops busy and consume building timber.
PersonalistDictatorship|PalaceSecretariat|Palace Secretariat|CivicBuilding13 Research8 TaxDiscontent9|Specialist clerks answer only to the palace and charge petitioners for their time.
PersonalistDictatorship|HouseholdEscort|Household Escort|Infantry11 March10 Upkeep10|A paid guard keeps pace with the ruler on provincial tours.
PersonalistDictatorship|EmergencySteward|Emergency Steward|Repairs14 Food7 Influence-9 LowTrust:Hauling12|A deputy diverts palace supplies to public repairs and dispatches relief during a loss of trust.
PersonalistDictatorship|BirthdayGrants|Birthday Grants|Happiness4 Trade9 Storage-11 Surplus:Growth9|The ruler distributes gifts from the stores and finances new households in prosperous years.
PersonalistDictatorship|CeremonialAvenue|Ceremonial Avenue|Roadworks15 Quarrying8 FarmBuilding-9|A paved route to the palace takes masons away from village construction.
OnePartyState|DelegateQuotas|Delegate Quotas|Training12 CivicBuilding10 Trade-10|District branches train delegates for public office before staffing merchants' associations.
OnePartyState|FarmCaucus|Farm Caucus|Harvest13 FarmBuilding8 Industry-9|Rural congress delegates secure implements and barns before new workshop lines.
OnePartyState|WorkersPlatform|Workers' Platform|Industry14 Recovery7 TaxDiscontent9|Factory representatives win publicly funded rest facilities for shift workers.
OnePartyState|YouthLeague|Youth League|Growth9 Training11 Research-8|Party organisers bring young families into service before advanced study.
OnePartyState|CongressAmendments|Congress Amendments|TaxDiscontent-10 Influence9 Construction-9 LowTrust:Happiness3|Reopening disputed clauses delays works but cools discontent among sceptical members.
OnePartyState|BranchPress|Branch Press|Influence13 Research7 Timber-9|Local presses distribute technical resolutions and use wood otherwise sold for construction.
OnePartyState|DisciplineCommittee|Discipline Committee|Upkeep-12 Storage9 Happiness-4|Party auditors reduce waste in military stores at the cost of intrusive inspections.
OnePartyState|PolicyCadres|Policy Cadres|Roadworks11 Hauling11 Trade-8|Organisers coordinate deliveries between districts before returning carts to merchants.
EmergencyGovernment|ReliefWarrants|Relief Warrants|Food10 Hauling11 Storage-9 ShortMeals:Foraging13|Emergency warrants release stored provisions and mobilise gatherers when meals run short.
EmergencyGovernment|TemporaryShelters|Temporary Shelters|Housebuilding15 Recovery8 Fortification-10|Shelter crews borrow tents and builders from military posts.
EmergencyGovernment|SunsetHearings|Sunset Hearings|TaxDiscontent-12 Happiness3 March-9|Reviewing emergency powers reassures households and delays deployments.
EmergencyGovernment|ReserveWardens|Reserve Wardens|Storage15 Repairs7 Trade-9|Wardens withhold critical spares from ordinary markets.
EmergencyGovernment|CivilDefenceCall|Civil Defence Call|Training13 TowerDamage8 Industry-8|Emergency shifts at the towers draw workers out of workshops.
EmergencyGovernment|RapidExemptions|Rapid Exemptions|Construction13 Roadworks9 TaxDiscontent11|Suspending permit reviews speeds emergency works and leaves unexpected bills.
EmergencyGovernment|StandDownPay|Stand Down Pay|Recovery12 Growth8 Upkeep10|A final allowance helps emergency crews return to family life.
EmergencyGovernment|MobileReliefClinics|Mobile Relief Clinics|Recovery14 March8 Research-9 LowReserves:Food9|Travelling medics leave their studies and teach basic nutrition when the treasury is strained.
SecurityState|NeighbourhoodPatrols|Neighbourhood Patrols|Recovery10 Happiness4 Upkeep9|Regular patrols assist vulnerable households and require a larger payroll.
SecurityState|InspectorateFiles|Inspectorate Files|Research12 TaxDiscontent-7 Hauling-8|Detailed expense records expose disputed charges but slow freight clearance.
SecurityState|GuardRotas|Guard Rotas|TowerDamage13 Recovery8 March-9|Short watch shifts keep sentries rested and tie reserve units to their posts.
SecurityState|MarketEscorts|Market Escorts|Trade13 Hauling9 Training-8|Uniformed escorts protect expensive consignments during scheduled drill hours.
SecurityState|InternalAudits|Internal Audits|Upkeep-11 Storage10 Influence-9|Scrutiny of official purchases cuts losses and weakens ministerial discretion.
SecurityState|PublicComplaintsDesk|Public Complaints Desk|Happiness3 CivicBuilding10 Industry-8 LowTrust:TaxDiscontent-12|A public desk takes staff from workshops to resolve charges when trust falters.
SecurityState|BorderCheckpoints|Border Checkpoints|Scouting14 Fortification8 Sailing-8|Coastal posts watch the approaches and require ships to wait for clearance.
SecurityState|ProtectedDepots|Protected Depots|Storage14 Materials8 Trade-8|Guarded yards hold raw materials outside the ordinary market.
CentralisedAutocracy|RelayCouriers|Relay Couriers|Hauling14 March9 Upkeep9|A permanent relay carries dispatches between the capital and field commands.|post|2|Establishing a relay post
CentralisedAutocracy|ProvincialDeadlines|Provincial Deadlines|Construction13 Industry9 Repairs-10|Distant districts rush to complete centrally ordered projects before correcting defects.
CentralisedAutocracy|StandingInstructions|Standing Instructions|FarmBuilding12 Harvest10 Influence-10|Farm managers follow standing seasonal rules without waiting for the capital.
CentralisedAutocracy|SignalTowers|Signal Towers|TowerDamage12 Scouting11 Timber-9|High timber platforms pass border warnings to central commanders.
CentralisedAutocracy|CapitalStockyard|Capital Stockyard|Storage16 Materials7 Roadworks-9|The centre pools materials and leaves fewer supplies for provincial roads.
CentralisedAutocracy|PriorityDispatch|Priority Dispatch|March13 Training7 Hauling-8|Military orders take precedence over routine freight at relay stations.
CentralisedAutocracy|PetitionCircuit|Petition Circuit|Roadworks13 TaxDiscontent-8 CivicBuilding-9 LowTrust:Happiness3|Officials leave their desks to hear distant grievances along the circuit.
CentralisedAutocracy|StandardMeasures|Standard Measures|Industry11 Trade10 Research-9|Uniform specifications let provincial workshops fill central orders at the expense of experimentation.
TechnocraticDictatorship|OutputTargets|Output Targets|Industry15 Materials7 Happiness-4|Expert production targets improve throughput at the cost of harsher shifts.
TechnocraticDictatorship|DevelopmentModels|Development Models|Research14 Roadworks9 Construction-9|Survey teams model transport demand before approving building projects.
TechnocraticDictatorship|CompulsoryTrials|Compulsory Trials|Harvest13 Research9 Growth-10|Agronomists reserve settlement land for controlled crop trials.
TechnocraticDictatorship|TechnicalLicences|Technical Licences|Repairs14 Industry8 Trade-9|Certification improves repair work but delays new market entrants.
TechnocraticDictatorship|EngineerHousing|Engineer Housing|Housebuilding12 Research10 TaxDiscontent11|Specialist housing attracts researchers and burdens ordinary taxpayers.
TechnocraticDictatorship|PerformanceAppeals|Performance Appeals|TaxDiscontent-11 Recovery9 Industry-8 LowTrust:Influence11|Review boards hear objections to workloads and restore authority during unrest.|symposium|1|Holding a public review
TechnocraticDictatorship|CapitalEquipmentPlan|Capital Equipment Plan|IronMining13 Quarrying10 FarmBuilding-8 Late:Industry9|Extractive machinery takes priority over farm implements and supports advanced factories.
TechnocraticDictatorship|ExpertTriage|Expert Triage|Recovery15 Food8 Happiness-4|Specialists ration food around medical needs despite objections to unequal portions.
SupremeCouncil|RotatingChairmanship|Rotating Chairmanship|TaxDiscontent-9 Happiness4 March-8|Sharing the chair reassures rival constituencies and slows military decisions.
SupremeCouncil|TreasurySeat|Treasury Seat|Storage15 Trade8 CivicBuilding-10|The treasury councillor protects trade reserves from expensive civic proposals.
SupremeCouncil|CommandSeat|Command Seat|Training12 Siege10 Upkeep11|A military councillor obtains a standing corps of siege instructors.
SupremeCouncil|ScholarsSeat|Scholars' Seat|Research15 CivicBuilding7 Industry-8|Academicians secure laboratory halls before factory extensions.
SupremeCouncil|ProvincialSeat|Provincial Seat|Roadworks12 FarmBuilding10 Influence-8|Provincial councillors exchange central privileges for local improvements.
SupremeCouncil|CastingSeal|Casting Seal|Construction12 Influence10 Happiness-4|A chair empowered to break deadlocks moves projects past unpopular votes.
SupremeCouncil|JointCountersignature|Joint Countersignature|Upkeep-10 Repairs12 Hauling-9|Two councillors approve repair bills before stores dispatch replacement parts.
SupremeCouncil|ClosedRetreat|Closed Retreat|Research10 Recovery11 Trade-9 HighTrust:Influence9|Private meetings give councillors time to recover and strengthen the authority of a trusted council.
""";
}
