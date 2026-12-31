namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterClubSignatures(Dictionary<Government,List<NationTrait>> additions)
    {

        ReadSignatureGroup(additions,ClubSignatures);
    }

    private const string ClubSignatures = """
BaseballFranchise|PitchingCharts|Pitching Charts|Research16 Recovery11 Trade-14|Coaches compare recovery times before announcing the pitching order.|rotation|1|Preparing the pitching rotation
BaseballFranchise|PennantArchives|Pennant Archives|Influence17 Happiness4 Storage-14 Milestone:Trade16|A completed season gives vendors new stories to share with supporters.|seasons|After a league season is completed
BaseballFranchise|LeadoffScouts|Leadoff Scouts|Scouting17 March10 Industry-14 TeachingStaff:Training15|Coaches look for quick runners to lead the batting order.
BaseballFranchise|BatMakers|Bat Makers|Timber16 Repairs11 Materials-14 Tools:Industry15|Craftspeople maintain practice bats and repair training equipment.
BasketballClub|HalfCourtSets|Half Court Sets|Training16 Research11 March-14|Players rehearse slow coordinated movements to find space near the basket.|plays|1|Preparing tactical plays
BasketballClub|BenchContributions|Bench Contributions|Recovery16 Happiness5 Industry-15 Milestone:Influence14|A completed game rewards contributions from substitutes and starters alike.|games|After a basketball game is completed
BasketballClub|NeighbourhoodCourts|Neighbourhood Courts|CivicBuilding16 Growth12 Timber-15 Displaced:Happiness5|Shared courts help recent arrivals meet local teams.
BasketballClub|DefensiveScreens|Defensive Screens|Infantry15 Training12 Damage-14 Veterans:Recovery15|Instructors adapt screening drills to develop disciplined movement in close groups.
BoxingGym|CornerTeams|Corner Teams|Training17 Recovery11 Trade-15|A dedicated corner crew coordinates rest and instruction between rounds.|camp|1|Opening a fight camp
BoxingGym|WinningPurses|Winning Purses|Influence16 Trade12 Growth-15 Milestone:CivicBuilding15|A winning fighter draws sponsors for new community training halls.|wins|After a bout is won
BoxingGym|FootworkCircles|Footwork Circles|March16 Infantry11 Industry-14 Veterans:Training15|Experienced instructors guide pairs through distance and movement drills.
BoxingGym|EquipmentChecks|Equipment Checks|Repairs17 Recovery11 Materials-15 Textiles:Happiness5|The gym replaces worn padding before admitting new trainees.
ChessFederation|OpenPairings|Open Pairings|Research15 Happiness4 Influence-14|Open tournament registration pairs newcomers with established players.|open|1|Opening a tournament
ChessFederation|TournamentBulletins|Tournament Bulletins|Influence15 Training12 Materials-14 Milestone:Research16|A finished event supplies annotated games for future study.|events|After a chess tournament
ChessFederation|SimultaneousDisplays|Simultaneous Displays|Scouting16 Research12 Industry-15 TeachingStaff:Happiness5|A visiting teacher plays several boards while residents compare ideas.
ChessFederation|RatingAppeals|Rating Appeals|TaxDiscontent-13 Research10 Trade-14 LowTrust:Influence15|An independent panel hears challenges to disputed tournament records.
CricketBoard|TourSecretaries|Tour Secretaries|March16 Trade11 Research-14|Organisers coordinate host grounds and lodging for visiting teams.|tour|1|Arranging a cricket tour
CricketBoard|SeriesHonours|Series Honours|Influence17 Growth10 Storage-14 Milestone:Happiness5|A completed tour brings supporters together for a homecoming ceremony.|series|After a tour is completed
CricketBoard|BowlingChanges|Bowling Changes|Recovery16 Training11 Industry-14 FullMeals:March15|The captain shares long spells between rested bowlers.
CricketBoard|GroundStewards|Ground Stewards|Repairs16 Harvest10 Trade-14 Tools:CivicBuilding15|Local growers and groundskeepers share tools for maintaining the pitch.
CyclingFederation|SupportRiders|Support Riders|March17 Hauling10 Trade-15|Specialist riders carry supplies to teammates during demanding stages.|support|1|Organising rider support
CyclingFederation|StageJournals|Stage Journals|Research15 Scouting12 Materials-14 Milestone:Roadworks16|A completed stage gives road crews a record of difficult surfaces.|stages|After a race stage is finished
CyclingFederation|SprintTrains|Sprint Trains|Training16 March11 Recovery-15 Veterans:Infantry14|Riders practise holding formation before releasing a final sprinter.
CyclingFederation|WheelExchanges|Wheel Exchanges|Repairs16 Materials12 Industry-15 Tools:Hauling15|Mobile mechanics exchange damaged wheels for spares during a race.
FootballClub|AcademyRecruitment|Academy Recruitment|Training16 Growth11 Trade-14|Regional coaches identify young players ready for regular instruction.|academy|1|Opening a youth academy
FootballClub|GraduateFixtures|Graduate Fixtures|Influence16 Happiness4 Industry-14 Milestone:Trade15|Supporters follow the first graduates into senior competition.|graduates|After an academy player graduates
FootballClub|TransferCommittee|Transfer Committee|Research14 Trade13 Influence-15 LowTrust:Happiness5|An elected committee publishes the terms agreed for player transfers.
FootballClub|PressingPractice|Pressing Practice|March16 Infantry12 Recovery-14 TeachingStaff:Training15|Coaches use coordinated pressure drills to teach collective movement.
IceHockeyClub|RinkMaintenance|Rink Maintenance|Repairs16 CivicBuilding12 Trade-15|Specialist crews maintain a dependable surface for practising line changes.|rink|1|Preparing rink facilities
IceHockeyClub|SeasonFixtures|Season Fixtures|Training16 Influence12 Growth-14 Milestone:Happiness5|Regular games give neighbourhood supporters a shared winter tradition.|fixtures|After a hockey fixture
IceHockeyClub|RollingLines|Rolling Lines|Recovery17 March11 Industry-15 FullMeals:Infantry14|Fresh groups replace tired players before the line loses shape.
IceHockeyClub|SkateWorkshops|Skate Workshops|Industry16 Repairs12 Storage-14 Steel:Materials14|Fitters recover serviceable blades before issuing new skates.
MotorsportTeam|ChassisDrawings|Chassis Drawings|Research16 Materials12 Industry-14|Designers compare frame weight and available components before construction.|chassis|1|Designing a chassis
MotorsportTeam|RaceTelemetry|Race Telemetry|Scouting16 Repairs12 Trade-14 Milestone:Research16|Race observations help engineers investigate the limits of a working design.|races|After a race is completed
MotorsportTeam|PitRehearsals|Pit Rehearsals|Training16 Hauling11 Growth-14 Tools:Repairs15|The service crew rehearses coordinated equipment changes between runs.
MotorsportTeam|FuelStrategies|Fuel Strategies|Storage15 March13 Industry-14 Fuel:Influence15|Drivers balance speed against the distance to their next stop.
RacingStable|StableFitters|Stable Fitters|FarmBuilding16 Repairs11 Timber-14|Fitters prepare safe stalls and equipment before accepting a new animal.|stable|1|Preparing stable facilities
RacingStable|StartingRecords|Starting Records|Research15 Recovery12 Trade-14 Milestone:Influence16|A recorded start gives visiting owners a public measure of the stable's work.|starts|After a race start
RacingStable|RestPaddocks|Rest Paddocks|Recovery17 Foraging10 Harvest-15 FullMeals:Growth15|Keepers reserve grazing space for animals resting between starts.
RacingStable|SaddleTrials|Saddle Trials|March17 Scouting11 Industry-14 Textiles:Training14|Riders try different saddle fittings under supervised conditions.
""";
}
