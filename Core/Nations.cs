namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void DevelopNations()
    {
        foreach (var nation in State.Nations)
        {
            var people = State.Citizens.Values.Where(c => c.Nation == nation.Id && c.Health > 0).ToArray();
            if (people.Length == 0)
                continue;
            var buildings = State.Buildings.Values.Where(b => b.Nation == nation.Id && b.Health > 0).ToArray();
            int Count(BuildingKind kind) => buildings.Count(b => b.Kind == kind);
            bool housingDue = _beds[nation.Id] <= people.Length + 2 && !buildings.Any(b => !b.Complete && b.Kind == BuildingKind.House);
            if (nation.ConstructionAutomation && housingDue && people.Count(c => c.Adult && c.Unit is null && !c.Reserved) >= 3)
                Plan(nation, BuildingKind.House, nation.HousingArea?.Center ?? nation.Capital, true);
            if (!nation.Computer)
                continue;
            MaintainLocalWorks(nation, buildings, people);
            PlanResearch(nation);
            PlanIndustrialFreight(nation, buildings, people);
            PlanNavalActivity(nation, buildings, people.Length);

            var focusPolicy = Policy(nation.Id).Government.Focus;
            var priority = new List<BuildingKind>();
            if (Count(BuildingKind.Farm) < Math.Clamp(people.Length / 25, 2, 7) &&
                (Count(BuildingKind.Farm) == 0 || nation.Amount(Resource.Food) < people.Length * 12))
                priority.Add(BuildingKind.Farm);
            if (Count(BuildingKind.Farm) > 0 && Count(BuildingKind.Farmhouse) == 0)
                priority.Add(BuildingKind.Farmhouse);
            if (Count(BuildingKind.LumberCamp) == 0 || Count(BuildingKind.LumberCamp) < 2 && nation.Amount(Resource.Wood) < 45)
                priority.Add(BuildingKind.LumberCamp);
            if (Count(BuildingKind.Marketplace) < (Day < 15 ? 1 : 2))
                priority.Add(BuildingKind.Marketplace);
            if (focusPolicy == AiFocus.Military && Count(BuildingKind.Barracks) == 0 && Day >= 3)
                priority.Add(BuildingKind.Barracks);
            if (focusPolicy == AiFocus.Commerce && Count(BuildingKind.Warehouse) == 0 && Day >= 6)
                priority.Add(BuildingKind.Warehouse);
            if (focusPolicy == AiFocus.Frontier && Count(BuildingKind.Watchtower) == 0 && Day >= 6)
                priority.Add(BuildingKind.Watchtower);
            if (Count(BuildingKind.Quarry) == 0)
                priority.Add(BuildingKind.Quarry);
            if (!priority.Contains(BuildingKind.Barracks) && Count(BuildingKind.Barracks) == 0 && Day >= 4)
                priority.Add(BuildingKind.Barracks);
            if (Count(BuildingKind.IronMine) == 0 && Day >= 6)
                priority.Add(BuildingKind.IronMine);
            if (!priority.Contains(BuildingKind.Warehouse) && Count(BuildingKind.Warehouse) == 0 && Day >= 10)
                priority.Add(BuildingKind.Warehouse);
            if (!priority.Contains(BuildingKind.Watchtower) && Day >= 7 && Count(BuildingKind.Watchtower) < Math.Min(3, 1 + Day / 14))
                priority.Add(BuildingKind.Watchtower);
            if (Day >= 16 && Count(BuildingKind.CivicOffice) == 0 && people.Length >= 18 && nation.Amount(Resource.Gold) >= 55)
                priority.Add(BuildingKind.CivicOffice);
            if (Count(BuildingKind.School) == 0 && nation.Research.Completed.Count > 0 && people.Length >= 27)
                priority.Add(BuildingKind.School);
            if (Day >= 35 && people.Length >= 22 && FoodDays(nation.Id, people.Length) >= 5)
            {
                foreach (var kind in new[] { BuildingKind.CharcoalKiln, BuildingKind.Foundry, BuildingKind.Toolworks, BuildingKind.TextileMill })
                    if (Count(kind) == 0 && Rules.Buildings[kind].Technology is string key && nation.Research.Completed.Contains(key))
                        priority.Add(kind);
                if (Count(BuildingKind.University) == 0 && people.Length >= 38 && nation.Research.Completed.Count >= 5)
                    priority.Add(BuildingKind.University);
                if (State.World.Victory == VictoryMode.Scientific && Count(BuildingKind.ResearchInstitute) == 0 &&
                    nation.Research.Completed.Contains("steam-engines")) priority.Add(BuildingKind.ResearchInstitute);
            }

            if (buildings.Count(b => !b.Complete && b.Kind != BuildingKind.House) < 2)
                foreach (var kind in priority)
                {
                    Point focus = kind == BuildingKind.Watchtower
                        ? Point.Lerp(nation.Capital, new Point(0, 0), 0.35f + 0.12f * Count(kind)) : nation.Capital;
                    if (Plan(nation, kind, focus))
                        break;
                }
            DirectTroops(nation, buildings, people);
        }
    }

    private void MaintainLocalWorks(Nation nation, Building[] buildings, Citizen[] people)
    {
        if (nation.Amount(Resource.Food) < people.Length * 3 || people.Length < 8)
            return;
        var crew = people.Where(p => CanOrder(p, nation.Id) && p.WorkOrder == WorkerOrder.Automatic &&
                p.Cargo == 0 && p.Workplace == 0 && !p.Moving)
            .Select(p => p.Id).Take(4).ToArray();
        if (crew.Length == 0) return;
        var active = buildings.FirstOrDefault(b => b.Improvement is not null);
        if (active is not null)
        {
            if (Workers(active.Id) == 0) OrderConstruction(nation.Id, crew, active.Id);
            return;
        }
        var repair = buildings.FirstOrDefault(site => site.Complete && site.Health < MaxStructureHealth(site) * .64f &&
            ImprovementProblem(nation.Id, site, ImprovementKind.Repair) is null);
        if (repair is not null)
        {
            StartImprovement(nation.Id, repair.Id, ImprovementKind.Repair);
            OrderConstruction(nation.Id, crew, repair.Id);
        }
    }

    private bool Plan(Nation nation, BuildingKind kind, Point focus, bool autonomous = false)
    {
        var rule = Rules.Buildings[kind];
        if (!nation.CanAfford(rule.Cost))
            return false;
        if (rule.Deposit is DepositKind kindOfDeposit)
            focus = Terrain.Deposits.Where(d => d.Kind == kindOfDeposit).MinBy(d => d.Position.DistanceTo(focus)).Position;

        Point? best = null;
        float score = float.PositiveInfinity;
        float turn = RandomInt(nation.Id * 1823 + (int)Tick, 314) / 50f;
        for (int i = 0; i < 90; i++)
        {
            var p = focus + Point.Polar(turn + i * 2.399963f, 1 + MathF.Sqrt(i) * 3.3f);
            if (kind == BuildingKind.House && nation.HousingArea is HousingZone zone && !zone.Contains(p, rule.Radius))
                continue;
            if (PlacementProblem(nation.Id, kind, p, false) is not null)
                continue;
            float rank = p.DistanceTo(focus) - (kind == BuildingKind.Farm ? Terrain.Fertility(p) * 28 : 0);
            if (rank >= score)
                continue;
            (score, best) = (rank, p);
        }
        return best is Point at && Place(nation.Id, kind, at, out _, autonomous);
    }

    private void DirectTroops(Nation nation, Building[] buildings, Citizen[] people)
    {
        var forces = people.Where(c => c.Unit is not null).ToArray();
        var doctrine = Rules.Doctrines.GetValueOrDefault(nation.Profile!.Doctrine) ??
            new DoctrineRule(.25f, .21f, 1, 1, .5f, 3, 3, .26f);
        var hall = buildings.FirstOrDefault(b => b.Kind == BuildingKind.TownHall && b.Complete);
        if (hall is null)
            return;
        var barracks = buildings.FirstOrDefault(b => b.Kind == BuildingKind.Barracks && b.Complete);
        if (barracks is not null && forces.Length + barracks.Queue.Count < SustainableForce(nation, people, doctrine) &&
            barracks.Queue.Count < 2 && (nation.Amount(Resource.Gold) > 16 || forces.Length == 0) &&
            nation.Amount(Resource.Food) > people.Length * 1.2f)
        {
            UnitKind preferred = PreferredRecruit(nation, barracks, forces, doctrine);
            if (Recruit(nation.Id, barracks.Id, preferred) is not null && preferred != UnitKind.Archer)
                Recruit(nation.Id, barracks.Id, UnitKind.Archer);
        }
        if (forces.Length == 0)
            return;
        var invader = FindEnemy(nation.Id, hall.Position, 49, true);
        if (invader is not null)
        {
            Command(nation.Id, forces.Select(c => c.Id), Order.AttackMove, invader.Position, Formation.Wedge);
            return;
        }
        bool militarized = Policy(nation.Id).Government.Focus == AiFocus.Military;
        if (HasReconnaissance && !nation.Intel.Structures.Values.Any(site => site.Nation != nation.Id &&
                site.Kind == BuildingKind.TownHall && site.Complete))
        {
            var scout = forces.FirstOrDefault(p => p.Unit == UnitKind.Scout && !p.Moving);
            if (scout is not null && ExploreFrom(nation.Id, scout.Position) is Point start)
                Command(nation.Id, [scout.Id], Order.Explore, start, Formation.Column);
            return;
        }
        if (HasReconnaissance)
        {
            StrategicOperation(nation, hall, forces, doctrine);
            return;
        }
        int period = militarized ? 11 : 13;
        if (Day >= (militarized ? 10 : 12) && (Day + nation.Id * 5) % period <= 2 && forces.Length >= 4 &&
            forces.Count(c => c.Position.DistanceTo(hall.Position) < 39) >= 4)
        {
            var enemies = State.Buildings.Values.Where(b => MayFight(nation.Id, b.Nation) && b.Health > 0 && b.Kind == BuildingKind.TownHall).ToArray();
            if (enemies.Length == 0)
                return;
            var enemy = enemies.OrderBy(b => b.Id).ElementAt((Day / period + nation.Id) % enemies.Length);
            var raiders = forces.Where(c => c.Position.DistanceTo(hall.Position) < 39).Take(forces.Length * 2 / 3).ToArray();
            bool newTarget = raiders.All(c => !c.Moving || c.OrderPoint.DistanceTo(enemy.Position) > 8);
            if (Command(nation.Id, raiders.Select(c => c.Id), Order.AttackMove, enemy.Position, Formation.Wedge) > 0)
            {
                if (!HasReconnaissance || raiders.Any(p => CanSeeCitizen(0, p)))
                    Tell(0, $"{nation.Name} has dispatched a raiding force.");
                if (newTarget)
                    Record(HistoricalEventKind.Raid, nation.Id, raiders[0].Id, nation.Name, enemy.Position,
                        "Raiding force dispatched", enemy.Id, raiders.Length);
            }
        }
        else if ((Day + nation.Id * 5) % period >= 6)
        {
            var returning = forces.Where(c => c.Position.DistanceTo(hall.Position) > 29 &&
                c.OrderPoint.DistanceTo(hall.Position) > 25);
            Command(nation.Id, returning.Select(c => c.Id), Order.AttackMove, hall.Position, Formation.Line);
        }
    }
}
