namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterCharacterSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.TheSpeedrunner].PairBonus.Add(NationEffect.March, 0.12f);
        Governments[Government.ThePhilosopher].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.TheScientist].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.TheExplorer].PairBonus.Add(NationEffect.Scouting, 0.11f);
        Governments[Government.TheMerchant].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.TheGeneral].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.ThePacifist].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.TheGambler].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.TheCollector].PairBonus.Add(NationEffect.Storage, 0.11f);
        Governments[Government.ThePerfectionist].PairBonus.Add(NationEffect.Repairs, 0.11f);
        Governments[Government.TheComedian].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.TheArchitect].PairBonus.Add(NationEffect.Construction, 0.11f);
        Governments[Government.TheClimber].PairBonus.Add(NationEffect.Recovery, 0.11f);
        ReadSignatureGroup(additions,CharacterSignatures);
    }

    private const string CharacterSignatures = """
TheSpeedrunner|SpeedRecorders|Speed Recorders|March16 Training11 Research-13|Timekeepers register the leader's first national challenge.|clock|1|Opening a record book
TheSpeedrunner|RecordAttempts|Record Attempts|Recovery16 Scouting11 Trade-13 Milestone:March15|A successful run supplies timings for the next route.|records|After a speed record is set
TheSpeedrunner|TimedCargoRuns|Timed Cargo Runs|Hauling16 March11 Growth-13 Tools:Roadworks15|Teams compare the time needed to move each load.
TheSpeedrunner|SprintMentors|Sprint Mentors|Training16 Recovery11 Industry-13 Veterans:Scouting16|Experienced competitors teach when to conserve strength.
TheSpeedrunner|CheckpointRoads|Checkpoint Roads|Roadworks16 Storage11 Materials-13 Early:Hauling15|Crews prepare resupply points beside the route.
TheSpeedrunner|RecordDayCrowds|Record Day Crowds|Happiness4 Trade11 Training-13 FullMeals:Influence16|Residents gather at the finish to watch new attempts.
TheSpeedrunner|PracticeEstimates|Practice Estimates|Research16 Materials11 Growth-13 LowReserves:Repairs16|The leader estimates what each rehearsal will cost.
TheSpeedrunner|FastStarts|Fast Starts|Scouting16 March11 Research-13 Mobilised:Recovery15|Scouts prepare alternate opening routes before departure.
ThePhilosopher|EthicalJournals|Ethical Journals|Research16 Recovery11 Trade-13|The philosopher records conflicting duties in a private journal.|journal|1|Opening an ethics journal
ThePhilosopher|ConsideredChoices|Considered Choices|Training15 Influence11 Growth-13 Milestone:Research15|A difficult decision becomes a case for students to discuss.|decisions|After a dilemma is resolved
ThePhilosopher|CareArguments|Care Arguments|Recovery15 Happiness4 Industry-13 Displaced:Housebuilding16|The court hears families affected by a proposed duty.
ThePhilosopher|DutyLectures|Duty Lectures|Training16 CivicBuilding11 Trade-13 TeachingStaff:Influence15|Instructors compare public obligations with personal freedom.
ThePhilosopher|GardenMeditations|Garden Meditations|Foraging16 Growth11 Construction-13 FullMeals:Research15|The leader meets residents away from formal public rooms.
ThePhilosopher|DebateCopies|Debate Copies|Storage16 Industry11 Timber-13 Tools:Training15|Clerks preserve the opposing sides of a difficult argument.
ThePhilosopher|ReasonableContributions|Reasonable Contributions|TaxDiscontent-14 Research11 Hauling-13 LowTrust:Happiness5|Households debate whether a proposed charge is fair.
ThePhilosopher|PhilosophicalGuests|Philosophical Guests|Influence16 Trade11 Materials-13 CommercialStaff:Research16|Merchants introduce the court to unfamiliar ideas.
TheScientist|PersonalLaboratory|Personal Laboratory|Research16 Industry11 Storage-13|The scientist selects equipment for a lifetime of studies.|lab|1|Opening a research laboratory
TheScientist|ReviewedStudies|Reviewed Studies|Influence16 Training11 Harvest-13 Milestone:Research16|A completed study attracts further readers and students.|papers|After a study is completed
TheScientist|RivalFindings|Rival Findings|Research16 Scouting11 Influence-13 TeachingStaff:Training16|Independent observers compare competing claims.
TheScientist|WorkshopHypotheses|Workshop Hypotheses|Industry16 Repairs11 Growth-13 Tools:Materials15|Craftspeople test ideas proposed in the laboratory.
TheScientist|SeasonalSamples|Seasonal Samples|Harvest16 Research11 March-13 ShortMeals:Food16|Growers report observations useful during a shortage.
TheScientist|MeasuringBenches|Measuring Benches|Training16 Materials11 Trade-13 Steel:Repairs16|Students learn to maintain the instruments they use.
TheScientist|VisitingInvestigators|Visiting Investigators|March16 Influence11 Research-13 CommercialStaff:Trade16|The scientist visits distant communities to compare results.
TheScientist|SharedEquipmentCases|Shared Equipment Cases|Storage16 Hauling11 Timber-13 LowReserves:Industry15|Specialists carry equipment between temporary workspaces.
TheExplorer|AtlasBinders|Atlas Binders|Research16 Scouting11 March-13|A binder prepares pages for the leader's discoveries.|atlas|1|Chartering a personal atlas
TheExplorer|VerifiedLandmarks|Verified Landmarks|Training16 Influence11 Timber-13 Milestone:Scouting16|A documented landmark gives travellers a common reference.|discoveries|After a landmark is discovered
TheExplorer|WalkedContours|Walked Contours|March16 Roadworks11 Food-13 Early:Hauling15|The explorer walks each proposed route before recommending it.
TheExplorer|SurveyCompanions|Survey Companions|Scouting16 Recovery11 Industry-13 Veterans:Training15|Experienced guides set the pace for unfamiliar terrain.
TheExplorer|LocalPlaceNames|Local Place Names|Influence16 Happiness4 March-13 LowTrust:Research16|The atlas retains the names used by local households.
TheExplorer|CoastalNotebooks|Coastal Notebooks|Sailing16 Research11 Materials-13 Tools:Shipbuilding15|The explorer records the condition of unfamiliar landing sites.
TheExplorer|PackGuides|Pack Guides|Hauling16 Foraging11 Trade-13 ShortMeals:March16|Porters mark reliable sources of food along the route.
TheExplorer|AtlasReprints|Atlas Reprints|Industry16 Trade11 Research-13 CommercialStaff:Storage16|Merchants order copies of the most useful regional maps.
TheMerchant|HouseRegistrars|House Registrars|Trade16 Storage11 Training-13|A new merchant house keeps its own commercial books.|charter|1|Opening a trading house
TheMerchant|VentureProceeds|Venture Proceeds|Influence16 Industry11 Materials-13 Milestone:Trade16|A profitable venture attracts more suppliers to the house.|ventures|After a venture succeeds
TheMerchant|IndependentReceipts|Independent Receipts|Research16 Trade11 Industry-13 LowTrust:TaxDiscontent-14|Agents distinguish the leader's accounts from public funds.
TheMerchant|CaravanBranches|Caravan Branches|March16 Hauling11 Growth-13 CommercialStaff:Storage15|The merchant establishes branches along busy roads.
TheMerchant|FamilyApprentices|Family Apprentices|Training16 Growth11 Trade-13 TeachingStaff:Research16|Younger relatives learn the cost of carrying a debt.
TheMerchant|OverseasPartners|Overseas Partners|Sailing16 Influence11 Timber-13 Surplus:Trade16|Merchant captains seek distant buyers for surplus goods.
TheMerchant|ConsignmentCases|Consignment Cases|Materials16 Repairs11 March-13 Tools:Hauling16|Makers repair reusable cases before the next venture.
TheMerchant|HouseholdReserves|Household Reserves|Storage16 Recovery11 Trade-13 Displaced:Happiness5|The house maintains emergency supplies for travelling staff.
TheGeneral|GeneralStaffAppointments|General Staff Appointments|Training16 Influence11 Harvest-13|The commander appoints officers to study national campaigns.|staff|1|Appointing a general staff
TheGeneral|CampaignLessons|Campaign Lessons|Recovery16 Research11 March-13 Milestone:Training16|A recorded lesson informs the next class of officers.|doctrines|After a campaign lesson is recorded
TheGeneral|SupplyMarches|Supply Marches|Hauling16 March11 Research-13 Mobilised:Storage16|Quartermasters compare route timings with the needs of troops.
TheGeneral|FieldDoctrineBoards|Field Doctrine Boards|Infantry16 Training11 Industry-13 Veterans:Influence16|Experienced soldiers evaluate proposed changes to drill.
TheGeneral|RangeReviews|Range Reviews|Archery16 Scouting11 Trade-13 Tools:Training15|Officers relate range practice to recorded engagements.
TheGeneral|VeteranHistories|Veteran Histories|Research16 Recovery11 Timber-13 TeachingStaff:Influence15|Teachers preserve the recollections of soldiers who returned.
TheGeneral|RepairDetails|Repair Details|Repairs16 Fortification11 Growth-13 Steel:Materials15|Field engineers restore damaged defensive works.
TheGeneral|WatchOfficers|Watch Officers|TowerDamage16 March11 Hauling-13 CapitalLost:Scouting16|Observers regroup around the new centre of command.
ThePacifist|PeaceMissions|Peace Missions|Influence16 March11 Damage-13|Envoys invite foreign representatives to discuss a common concern.|mission|1|Establishing a mediation office
ThePacifist|QuietSettlements|Quiet Settlements|Trade16 Recovery11 Siege-13 Milestone:Influence16|A peaceful settlement opens the way for further talks.|settlements|After a peaceful settlement is reached
ThePacifist|MediatorLessons|Mediator Lessons|Training16 Research11 Damage-13 TeachingStaff:Happiness5|Students hear accounts of earlier negotiations.
ThePacifist|SharedMarketLanes|Shared Market Lanes|Roadworks16 Trade11 Fortification-13 CommercialStaff:Hauling16|Market neighbours maintain a common approach to the boundary.
ThePacifist|CivilianRefuges|Civilian Refuges|Housebuilding16 Growth11 TowerDamage-13 Displaced:Recovery16|Hosts keep rooms available for people leaving conflict.
ThePacifist|BorderCorrespondence|Border Correspondence|March16 Research11 Infantry-13 LowTrust:Influence16|The leader publishes messages exchanged with neighbouring communities.
ThePacifist|PeaceDividends|Peace Dividends|TaxDiscontent-14 Materials11 Siege-13 FullMeals:Happiness5|Households see how a settlement changes public spending.
ThePacifist|UnarmedPathfinders|Unarmed Pathfinders|Scouting16 Foraging11 Damage-13 Early:March16|Guides learn peaceful routes between isolated settlements.
TheGambler|FestivalTables|Festival Tables|Happiness4 Influence11 Materials-13|Stewards explain the limits on fictional festival tokens.|table|1|Opening a game table
TheGambler|ChosenStakes|Chosen Stakes|Research16 Training11 Growth-13 Milestone:Happiness5|A winning round gives spectators a result to compare with predictions.|rounds|After a round is won
TheGambler|CoolingBreaks|Cooling Breaks|Recovery16 Growth11 Trade-13 FullMeals:Influence16|Players share a meal before returning to another round.
TheGambler|TokenMakers|Token Makers|Industry16 Storage11 Timber-13 Tools:Repairs16|Artisans keep the free game pieces in good condition.
TheGambler|OpenOddsBoards|Open Odds Boards|Research16 Influence11 Industry-13 LowTrust:TaxDiscontent-15|The leader publishes the chances of each festival outcome.
TheGambler|BystanderBenches|Bystander Benches|CivicBuilding16 Happiness4 March-13 Displaced:Growth16|The venue provides seats for visitors who only want to watch.
TheGambler|SeasonalGameHosts|Seasonal Game Hosts|Trade16 Recovery11 Research-13 CommercialStaff:Hauling16|Hosts prepare refreshments independently of the game tokens.
TheGambler|RememberedRounds|Remembered Rounds|Training16 Storage11 Recovery-13 TeachingStaff:Research16|Teachers use old results to explain uncertainty.
TheCollector|DisplayFitters|Display Fitters|Storage16 Repairs11 Growth-13|The collector prepares separate cases for objects of different origin.|cabinet|1|Preparing collection cases
TheCollector|AcquisitionPapers|Acquisition Papers|Research15 Training11 Materials-13 Milestone:Influence16|A documented acquisition gives visitors a history of the exhibit.|exhibits|After an exhibit is acquired
TheCollector|MakerHistories|Maker Histories|Industry16 Research11 Storage-13 Tools:Trade16|Makers preserve the marks identifying their contributions.
TheCollector|CuratorJourneys|Curator Journeys|Scouting16 March11 Industry-13 Early:Foraging16|Curators document the places where they find objects.
TheCollector|CollectorExchanges|Collector Exchanges|Trade16 Influence11 Recovery-13 CommercialStaff:Hauling15|Dealers establish the ownership of each item before an exchange.
TheCollector|RestoredCabinets|Restored Cabinets|Repairs16 Materials11 Training-13 LowReserves:Storage16|The collection reuses surviving cases whenever possible.
TheCollector|GalleryLectures|Gallery Lectures|Training16 CivicBuilding11 March-13 TeachingStaff:Happiness5|Students interpret the personal stories behind familiar exhibits.
TheCollector|CarefulCarriage|Careful Carriage|Hauling16 Storage11 Scouting-13 Textiles:Repairs15|Carriers wrap fragile exhibits before transfer.
ThePerfectionist|StandardsPublications|Standards Publications|Research16 Repairs11 Trade-13|The leader publishes the required quality before work begins.|standards|1|Convening a review commission
ThePerfectionist|InspectionSeals|Inspection Seals|Training16 Materials11 Growth-13 Milestone:Industry16|A certified example shows apprentices the standard to match.|seals|After a standard is certified
ThePerfectionist|MeasuredFoundations|Measured Foundations|Quarrying16 Construction11 March-13 Tools:Repairs16|Builders check the dimensions of stone before assembly.
ThePerfectionist|QualityAppealsBoard|Quality Appeals Board|Research16 Influence11 Storage-13 LowTrust:Happiness5|The commission invites independent readers to question a rejection.
ThePerfectionist|WorkshopRevisions|Workshop Revisions|Repairs16 Industry11 Trade-13 IndustrialStaff:Materials16|Makers reuse rejected pieces in a revised design.
ThePerfectionist|DelayCompensation|Delay Compensation|TaxDiscontent-14 Recovery11 Industry-13 Displaced:Growth16|Households waiting for approval receive practical help.
ThePerfectionist|MaterialSampling|Material Sampling|Storage16 Quarrying11 Harvest-13 Steel:Construction15|Inspectors retain a sample of each accepted batch.
ThePerfectionist|FinalWalkthroughs|Final Walkthroughs|March15 Training11 Research-13 Veterans:Scouting16|Experienced reviewers walk the site before granting a seal.
TheComedian|ComedyTroupes|Comedy Troupes|Happiness4 Training11 Industry-13|The leader gathers performers to turn national events into original sketches.|troupe|1|Establishing a comedy stage
TheComedian|WarmReceptions|Warm Receptions|Influence16 Trade11 Timber-13 Milestone:Happiness5|A successful performance earns the company a wider audience.|shows|After a performance succeeds
TheComedian|ComedyRehearsalRooms|Comedy Rehearsal Rooms|CivicBuilding16 Recovery11 March-13 TeachingStaff:Training15|Young performers practise timing in a shared hall.
TheComedian|EventNotebooks|Event Notebooks|Research16 Storage11 Growth-13 LowTrust:Influence16|Writers check the facts behind jokes about recent events.
TheComedian|TravellingStages|Travelling Stages|March16 Hauling11 Industry-13 Tools:Repairs15|The troupe carries a stage that can be mended on the road.
TheComedian|ComicCostumes|Comic Costumes|Industry16 Happiness4 Storage-13 Textiles:Trade15|Tailors turn familiar public roles into stage costumes.
TheComedian|MarketSketches|Market Sketches|Trade16 Influence11 Food-13 CommercialStaff:Growth15|Short performances draw visitors to local trading days.
TheComedian|CompanyMeals|Company Meals|Food16 Recovery11 Trade-13 ShortMeals:Foraging15|Performers share provisions with backstage workers.
TheArchitect|CityPortfolios|City Portfolios|Construction16 Influence11 Trade-13|The architect sketches a common style for future public buildings.|blueprint|1|Preparing city plans
TheArchitect|RecognisedLandmarks|Recognised Landmarks|CivicBuilding16 Research11 Growth-13 Milestone:Influence16|A completed landmark gives visitors a way to recognise the city's style.|landmarks|After a landmark is recorded
TheArchitect|StoneFacades|Stone Facades|Quarrying16 Repairs11 Storage-13 Tools:Construction16|Masons retain the details of older streets while repairing them.
TheArchitect|ConnectingSquares|Connecting Squares|Roadworks16 Happiness4 Industry-13 CommercialStaff:Trade15|The architect joins markets and public offices with open squares.
TheArchitect|ModelHouses|Model Houses|Housebuilding16 Training11 Materials-13 Displaced:Growth15|Apprentices prepare an example home that can be adapted for new families.
TheArchitect|PlanCabinets|Plan Cabinets|Storage15 Research11 Trade-13 CapitalLost:CivicBuilding16|The office preserves drawings needed to reconstruct lost buildings.
TheArchitect|CraftResidencies|Craft Residencies|Industry16 Training11 Harvest-13 TeachingStaff:Materials15|Students work beside the artisans who build their designs.
TheArchitect|CommonRoofLines|Common Roof Lines|Timber16 Housebuilding11 Growth-13 Early:Repairs16|Joiners use familiar dimensions across adjoining houses.
TheClimber|ClimbingInstructors|Climbing Instructors|Training16 Recovery11 Timber-13|The leader assembles instructors before opening the first wall.|wall|1|Establishing a climbing facility
TheClimber|CompletedAscents|Completed Ascents|Influence16 Scouting11 Materials-13 Milestone:Training16|A successful climb provides a sequence for new pupils to practise.|ascents|After a climb succeeds
TheClimber|RouteExaminers|Route Examiners|Research16 March11 Industry-13 Veterans:Training16|Experienced climbers compare the difficulty of proposed routes.
TheClimber|WallMaintainers|Wall Maintainers|Repairs16 Quarrying11 Trade-13 Tools:CivicBuilding16|Crews maintain the surfaces used for repeated practice.
TheClimber|ClimberRestHouses|Climber Rest Houses|Housebuilding16 Happiness4 Storage-13 FullMeals:Recovery15|Visitors rest between climbs in modest shared quarters.
TheClimber|ApproachGuides|Approach Guides|Scouting16 March11 Timber-13 Early:Roadworks16|Guides mark the walk from the town to the practice area.
TheClimber|RopeWorkshops|Rope Workshops|Industry16 Storage11 Food-13 Textiles:Repairs15|Makers inspect the equipment returned from each session.
TheClimber|ClimbingExhibitions|Climbing Exhibitions|Trade16 Influence11 Hauling-13 CommercialStaff:Happiness5|Local businesses host public demonstrations of the leader's progress.
""";
}
