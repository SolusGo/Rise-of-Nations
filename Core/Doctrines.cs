namespace Sovereign.Core;

public enum MilitaryDoctrine { Fortress, Blitzkrieg, Attrition, Raider, Imperial, DefensiveOpportunist, ProfessionalArmy }

public sealed record DoctrineRule(float Recruitment, float Mobility, float EconomicTargets, float Occupation,
    float Risk, int MinimumForce, int CommitmentDays, float HomeReserve);

public sealed record CampaignOperation(int Target, Point Objective, int Started, int ReviewDay, float Confidence, string Reason)
{
    public int[]? Participants { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int ReliefWar { get; init; }
}

public sealed partial class Simulation
{
    public static string DoctrineName(MilitaryDoctrine type) => type switch
    {
        MilitaryDoctrine.DefensiveOpportunist => "Defensive opportunist",
        MilitaryDoctrine.ProfessionalArmy => "Professional army", _ => type.ToString()
    };

    private (int Regulars, int Levies) SustainableForce(Nation nation, Citizen[] people, DoctrineRule doctrine)
    {
        if (people.Length < (HasAges ? 6 : 5) || nation.MealCoverage < .97f || nation.Amount(Resource.Food) < people.Length * 1.6f)
            return default;
        int minimumWorkers = Math.Max(4, (int)Math.Ceiling(people.Length * .54f));
        int replacements = people.Count(p => p.Adult && p.Age < Rules.RetirementAge && p.Health > 0) - minimumWorkers;
        if (replacements <= 0) return default;
        int preference = Math.Max(1, (int)(people.Length * doctrine.Recruitment));
        int target = Math.Min(replacements, preference);

        // Both thresholds count the whole army, including trainees. Only paid
        // troops need a payroll forecast. Ages retains its small home guard.
        float perSoldier = .74f * Policy(nation.Id).Factor(NationEffect.Upkeep);
        float netGold = Math.Max(0, nation.Production[(int)Resource.Gold] - nation.Consumption[(int)Resource.Gold]);
        int affordable = (int)((nation.Amount(Resource.Gold) / 10 + netGold) / perSoldier);
        int guard = Math.Min(target, Math.Clamp(people.Length / 12, 1, 3));
        int regulars = people.Length < 6 ? 0 : Math.Min(target, Math.Max(affordable, guard));
        return (regulars, HasAges ? guard : target);
    }

    // Keep a full civilian payday and two days of actual service costs in hand.
    // A brief surge in gold before the daily payroll is not a recruiting surplus.
    internal float ServiceBudget(Nation nation, Citizen[] people, Building[] sites)
    {
        float wages = 0, upkeep = 0;
        foreach (var person in people)
        {
            if (person.Unit is UnitKind kind)
            {
                if (person.UnpaidServiceDays > 0) return float.PositiveInfinity;
                upkeep += Rules.Units[kind].Upkeep;
            }
            else if ((person.Workplace != 0 || person.WorkOrder == WorkerOrder.Gather) &&
                !person.Reserved && person.StrikeUntilDay <= Day)
                wages += WageDue(nation, person);
        }
        foreach (var site in sites)
            foreach (var training in site.Queue) upkeep += Rules.Units[training.Kind].Upkeep;
        return wages * (1 - EffectiveWageTax(nation.Id)) + 2 * upkeep * Policy(nation.Id).Factor(NationEffect.Upkeep);
    }

    internal void ReviewServicePay(Nation nation, Citizen[] people)
    {
        if (!nation.Computer || !people.Any(p => p.Unit is not null && p.UnpaidServiceDays >= 2) ||
            FindEnemy(nation.Id, nation.Capital, 49, true) is not null) return;
        var guard = people.Where(p => p.Unit is not null && p.UnpaidServiceDays >= 2 && p.Embarked == 0 &&
                !p.ManualMilitaryOrder && !p.Moving && p.Activity != Activity.Fighting &&
                nation.Operation?.Participants?.Contains(p.Id) != true &&
                p.Position.DistanceTo(nation.Capital) <= 35)
            .OrderBy(p => p.Health / Rules.Units[p.Unit!.Value].Health).ThenByDescending(p => p.UnpaidServiceDays)
            .ThenBy(p => p.Experience).ThenBy(p => p.Id).FirstOrDefault();
        if (guard is null || FindEnemy(nation.Id, guard.Position, 24, true) is not null) return;
        int days = guard.UnpaidServiceDays;
        if (Demobilise(nation.Id, [guard.Id]) > 0)
            nation.PlanningNote = $"Returned {guard.PersonalName} to civilian work after {days} missed upkeep payments";
    }

    private bool PlanOutlyingMarket(Nation nation, Building[] sites)
    {
        // Try an inhabited area outside the crowded core every fourth planning pass.
        long review = Tick / (Rules.TickRate * 4);
        if (review % 4 != nation.Id % 4 || sites.Any(b => b.Kind == BuildingKind.Marketplace && !b.Complete)) return false;
        var homes = sites.Where(b => b.Kind == BuildingKind.House && b.Complete && Residents(b.Id) > 0 &&
            b.Position.DistanceTo(nation.Capital) >= 19).ToArray();
        if (homes.Length == 0) return false;
        return Plan(nation, BuildingKind.Marketplace, homes[(Day + nation.Id) % homes.Length].Position);
    }

    private UnitKind PreferredRecruit(Nation nation, Building barracks, Citizen[] forces, DoctrineRule doctrine)
    {
        var roster = forces.Where(p => p.Unit is not null).Select(p => p.Unit!.Value).Concat(barracks.Queue.Select(q => q.Kind)).ToArray();
        int scouts = roster.Count(u => u == UnitKind.Scout), archers = roster.Count(u => u == UnitKind.Archer);
        if (roster.Length == 0 || scouts < (int)(roster.Length * doctrine.Mobility))
            return UnitKind.Scout;
        if (roster.Length >= 4 && roster.Count(u => u == UnitKind.FlagBearer) < (roster.Length + 7) / 11)
            return UnitKind.FlagBearer;
        int bows = nation.Profile!.Doctrine is MilitaryDoctrine.Fortress or MilitaryDoctrine.Attrition ? 2 : 3;
        return archers * bows <= roster.Length ? UnitKind.Archer : UnitKind.Infantry;
    }

    private bool StrategicOperation(Nation nation, Building hall, int population, Citizen[] force, Citizen[] defenders, DoctrineRule doctrine)
    {
        var operation = nation.Operation;
        if (operation is { ReliefWar: > 0 }) return false;
        var expedition = operation is null ? [] : force.Where(p => operation.Participants?.Contains(p.Id) ??
            p.OrderPoint.DistanceTo(operation.Objective) < 10).ToArray();
        bool unsafeReserves = nation.MealCoverage < .98f || FoodDays(nation.Id, population) < 3;
        bool noCapacity = unsafeReserves || expedition.Length > 0 && expedition.Average(Morale) < 36;
        if (operation is not null && noCapacity)
        {
            Retreat(nation.Id, expedition.Select(p => p.Id));
            nation.Operation = null;
            nation.PlanningNote = "Recalled due to low morale or unsafe food reserves";
            return false;
        }

        bool stillKnown = operation is not null && KnownForeignStructure(nation.Id, operation.Target) is KnownStructure target &&
            MayFight(nation.Id, target.Nation);
        if (operation is not null && !stillKnown)
        {
            Retreat(nation.Id, expedition.Select(p => p.Id));
            nation.Operation = null;
            nation.PlanningNote = "Recalled after the objective was lost or hostilities ended";
        }
        if (noCapacity || operation is not null && stillKnown && Day < operation.ReviewDay && expedition.Length >= doctrine.MinimumForce ||
            Day < nation.NextOperationDay)
            return false;
        nation.NextOperationDay = Day + 1 + nation.Id % 2;

        var candidates = force.Where(p => p.Health >= Rules.Units[p.Unit!.Value].Health * .45f && p.Fatigue < 72)
            .Except(defenders).OrderByDescending(p => p.Experience).ThenBy(p => p.Id).ToArray();
        if (candidates.Length < doctrine.MinimumForce)
        {
            if (nation.Operation is not null)
            {
                Retreat(nation.Id, expedition.Select(p => p.Id));
                nation.Operation = null;
            }
            nation.PlanningNote = $"Awaiting a force of {doctrine.MinimumForce} after assigning {defenders.Length} defenders";
            return true;
        }

        var warObjectives = State.Wars.Values.Where(war => war.Ended is null && war.Declarer == nation.Id && war.ObjectiveSite != 0)
            .Select(war => war.ObjectiveSite).ToHashSet();
        // Never issue a ram for an unseen wall or spend the last reserves.
        // Limited wars keep their original economic or territorial objective.
        bool canBreach = warObjectives.Count == 0 && candidates.Count(c => c.Unit == UnitKind.Infantry) >= 2;
        bool equipped = candidates.Any(c => c.RamBlows > 0);
        bool funds = nation.Amount(Resource.Wood) >= 84 && nation.Amount(Resource.Iron) >= 9 &&
            FoodDays(nation.Id, population) >= 5;
        var assembly = canBreach && !equipped && funds ? State.Buildings.Values
            .Where(b => b.Nation == nation.Id && b.Kind == BuildingKind.Barracks && b.Health > 0 && b.Complete &&
                CanPayNearby(nation.Id, RamCost, BuildingEntrance(b)))
            .OrderBy(b => b.Position.DistanceTo(hall.Position)).ThenBy(b => b.Id).FirstOrDefault() : null;
        var targets = KnownForeignStructures(nation.Id).Where(site => MayFight(nation.Id, site.Nation) && site.Complete && Day - site.SeenDay <= 12 &&
                (warObjectives.Count > 0 ? warObjectives.Contains(site.Id) && !IsPort(site.Kind) :
                    site.Kind is not (BuildingKind.Road or BuildingKind.Wall or BuildingKind.House or BuildingKind.Gate) ||
                    site.Kind == BuildingKind.Gate && canBreach && (assembly is not null || equipped)))
            .OrderByDescending(site => Value(site) - hall.Position.DistanceTo(site.Position) * .15f)
            .ThenBy(site => site.Id).Take(4);
        float high = float.NegativeInfinity;
        KnownStructure? best = null;
        Point goal = default;
        string reason = "";
        Point origin = BuildingEntrance(hall);
        foreach (var site in targets)
        {
            Point approach = site.Kind == BuildingKind.Gate ?
                BreachApproach(nation.Id, origin, site.Position, 2.1f) :
                AccessiblePoint(nation.Id, site.Position, 6, hall.Position);
            var route = TravelRoute(origin, approach, nation.Id);
            if (route.Count == 0) continue;
            float travel = TravelCost(origin, route);
            float danger = _people.Around(site.Position, 20).Count(p => p.Nation == site.Nation && p.Unit is not null &&
                p.Health > 0 && CanSeeCitizen(nation.Id, p) && p.Position.DistanceTo(site.Position) < 20);
            float score = Value(site) + candidates.Length * 2.4f - travel * .15f -
                danger * (7 - doctrine.Risk * 3) - Math.Max(0, Day - site.SeenDay) * .6f;
            if (score <= high) continue;
            best = site;
            goal = approach;
            high = score;
            reason = $"{Rules.Buildings[site.Kind].Name}, {travel:0} m-equivalent travel, {danger:0} observed defenders";
        }
        if (best is null || high < 10)
        {
            if (nation.Operation is not null)
            {
                Retreat(nation.Id, expedition.Select(p => p.Id));
                nation.Operation = null;
            }
            nation.PlanningNote = "No observed target justifies the route and risk";
            return true;
        }
        var participants = candidates.Select(p => p.Id).ToArray();
        if (best.Kind == BuildingKind.Gate && !equipped)
        {
            string? failure = EquipRam(nation.Id, participants);
            if (failure is not null)
            {
                Point door = BuildingEntrance(assembly!);
                int[] pair = candidates.Where(c => c.Unit == UnitKind.Infantry && !c.ManualMilitaryOrder)
                    .OrderBy(c => c.Position.DistanceTo(door)).ThenBy(c => c.Id)
                    .Where(c => TravelRoute(c.Position, door, nation.Id).Count > 0).Take(2).Select(c => c.Id).ToArray();
                nation.PlanningNote = pair.Length == 2 && Command(nation.Id, pair, Order.Move, door, Formation.Line) == 2 ?
                    "Gathering infantry at the barracks for a battering ram" : failure;
                return true;
            }
        }
        if (Command(nation.Id, participants, Order.AttackMove, goal,
                doctrine.Mobility > .24f ? Formation.Column : Formation.Wedge) == 0)
            return true;
        nation.Operation = new CampaignOperation(best.Id, goal, Day, Day + doctrine.CommitmentDays, high, reason)
        {
            Participants = participants
        };
        nation.PlanningNote = reason;
        if (operation?.Target != best.Id)
            Record(HistoricalEventKind.Raid, nation.Id, candidates[0].Id, nation.Name, goal, reason, best.Id, candidates.Length);
        return true;

        float Value(KnownStructure site) => (warObjectives.Contains(site.Id) ? 12 : 0) + (site.Kind switch
        {
            BuildingKind.TownHall or BuildingKind.CivicOffice => 28 * doctrine.Occupation,
            BuildingKind.Warehouse or BuildingKind.Farmhouse or BuildingKind.Farm or BuildingKind.IronMine => 25 * doctrine.EconomicTargets,
            BuildingKind.Gate => equipped ? 28 : 21, BuildingKind.Barracks => 23, BuildingKind.Watchtower => 14, _ => 17
        });
    }
}
