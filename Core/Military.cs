namespace Sovereign.Core;

public readonly record struct CombatStrike(int Attacker, int Defender, Point From, Point To, int Nation, bool Ranged, float Height)
{
    // The view follows the same immutable path, lead and impact tick as combat.
    public Missile? Flight {get;init;}
}

public sealed partial class Simulation
{
    public event Action<CombatStrike>? Strike;

    public UnitRule? StandardNear(Citizen soldier) => StandardNear(soldier,_people);

    private UnitRule? StandardNear(Citizen soldier,SpatialIndex<Citizen> candidates)
    {
        if(soldier.Unit==null)return null;
        var rule=Rules.Units[UnitKind.FlagBearer];
        var radius=new Point(rule.StandardRadius,rule.StandardRadius);
        return candidates.AnyOver(soldier.Position-radius,soldier.Position+radius,(soldier,rule),static (c,q) =>
            c.Unit==UnitKind.FlagBearer && c.Id!=q.soldier.Id && c.Nation==q.soldier.Nation && c.Health>0 &&
            c.Field is not {Captor:>=0} && c.Position.DistanceTo(q.soldier.Position)<=q.rule.StandardRadius) ? rule : null;
    }

    public float Morale(Citizen soldier) => Morale(soldier,StandardNear(soldier));
    private float Morale(Citizen soldier,UnitRule? standard) => Math.Clamp(soldier.Happiness + (standard?.StandardMorale ?? 0) +
        CommandMorale(soldier) + (int)Rank(soldier) * 3 - soldier.Fatigue * .16f - (UsesFieldRations(soldier) ? soldier.Hunger * .20f + soldier.ShortMeals * 2 + (Conserving(soldier) ? 4 : 0) : 0), 0, 100);
    public static bool IsLevy(UnitKind kind) => kind is UnitKind.Militia or UnitKind.Spearman or UnitKind.Slinger or UnitKind.Clubman;
    public static string UnitName(UnitKind unit) => unit == UnitKind.FlagBearer ? "Flag Bearer" : unit.ToString();

    private void ReviewEnlistment(Nation nation, Building[] sites)
    {
        var policy = nation.Administration;
        foreach (var site in sites)
        {
            if (site.Kind != BuildingKind.Barracks || !site.Complete || site.EnlistRemaining <= 0) continue;
            var reason = IdleWorkers(nation.Id).Count(c => c.WorkOrder == WorkerOrder.Automatic) <=
                policy.FreeWorkers + policy.DedicatedBuilders ? "Protected labour reserve" :
                Recruit(nation.Id, site.Id, site.EnlistRole, enlist: true);
            if (reason is null) site.EnlistRemaining--;
            policy.LastAction = $"Barracks #{site.Id} · {reason ?? $"Training {UnitName(site.EnlistRole)}"} · {site.EnlistRemaining} remaining";
        }
    }

    public string? Recruit(int nation, int site, UnitKind kind, int company = 0, bool enlist = false)
        => QueueRecruit(nation, site, kind, company, enlist, 0);

    // Only the explicit service confirmation can enlist an office holder or heir.
    // Revalidate the people named in the warning before charging the nation.
    public string? ConfirmService(int nation, int site, UnitKind kind, int citizen, Office leader, int heir)
    {
        if ((uint)nation >= State.Nations.Count || State.Nations[nation].Computer || leader is null ||
            State.Nations[nation].Leader != leader ||
            (PresumptiveHeir(nation)?.Id ?? 0) != heir || citizen == 0 ||
            citizen != leader.Citizen && citizen != heir)
            return "The succession has changed. Review the current leadership.";
        if (!Rules.Units.ContainsKey(kind) || !State.Citizens.TryGetValue(citizen, out var person) ||
            !CanOrder(person, nation) || person.Court is not null || person.AgentMission != 0 ||
            person.Supply is not null || person.Resupply is not null || person.Freight is not null ||
            person.PendingTasks is { Count: > 0 } || person.Migration is not null || person.IslandCamp != 0 ||
            person.WorkOrder != WorkerOrder.Automatic || person.Cargo > 0 || person.RescuedFrom != 0)
            return "Service requires an available civilian with no cargo, mission or manual orders.";
        return QueueRecruit(nation, site, kind, 0, false, citizen);
    }

    private string? QueueRecruit(int nation, int site, UnitKind kind, int company, bool enlist, int volunteer, bool preview = false)
    {
        if(HasAges&&kind==UnitKind.Archer&&!State.Nations[nation].Research.Completed.Contains("composite-bows"))return "Research Composite bows";
        if (company != 0 && ActiveCompany(nation, company) is null) return "Company unavailable";
        if (!State.Buildings.TryGetValue(site, out var barracks) || barracks.Nation != nation ||
            barracks.Kind != BuildingKind.Barracks || !barracks.Complete || barracks.Health <= 0)
            return "Select a completed barracks";
        if (barracks.Queue.Count >= 6)
            return "Training queue is full";
        if ((company != 0 || enlist) && barracks.Queue.Count >= (barracks.AutomaticTrainingLimit ?? 6))
            return "Automatic training limit reached";
        if (Workers(site) == 0)
            return "Awaiting a trainer";
        var faction = State.Nations[nation];
        var rule = Rules.Units[kind];
        if (!CanPayNearby(nation, rule.Cost, BuildingEntrance(barracks)))
        {
            if (company == 0) return HasLocalInventories ? "Supplies for recruitment are missing nearby" : "Insufficient resources for recruitment";
            var missing = rule.Cost.Where(p => !CanPayNearby(nation, new() { [p.Key] = p.Value }, BuildingEntrance(barracks)))
                .Select(p => p.Key.ToString().ToLowerInvariant());
            return $"Short of {string.Join(", ", missing)} at barracks #{site}";
        }
        int protectedHeir = volunteer == 0 ? PresumptiveHeir(nation)?.Id ?? 0 : 0;
        bool levy = faction.Computer && !HasAges && IsLevy(kind);
        var candidates = State.Citizens.Values.Where(c => c.Nation == nation && c.Adult && c.Age < Rules.RetirementAge &&
            (!levy || !State.Buildings.TryGetValue(c.Workplace, out var job) || !FoodWork(job) || Workers(job.Id) > 1) &&
            c.Health > 45 && c.Unit is null && !c.Reserved && c.Cargo == 0 && c.Workplace != site && c.StrikeUntilDay <= Day && c.ReenlistAfter <= Day &&
            c.WorkOrder == WorkerOrder.Automatic && c.Embarked == 0 && c.Migration is null &&
            (volunteer != 0 ? c.Id == volunteer : c.Id != faction.Leader?.Citizen && c.Id != protectedHeir &&
                !ReturningForRest(faction, c)) &&
            SameShore(c.Position, barracks.Position) &&
            (company == 0 && !enlist || c.Workplace == 0 && c.Activity == Activity.Idle && !c.Moving &&
                c.Court is null && c.AgentMission == 0 && c.IslandCamp == 0 && c.RescuedFrom == 0 &&
                c.Supply is null && c.Resupply is null && c.Freight is null && c.PendingTasks is not { Count: > 0 }))
            .OrderBy(c => c.Workplace != 0)
            .ThenBy(c => levy && State.Buildings.TryGetValue(c.Workplace, out var job) && FoodWork(job))
            .ThenBy(c => c.Position.DistanceTo(barracks.Position));
        Citizen? candidate = null;
        bool eligible = false;
        foreach (var person in candidates)
        {
            eligible = true;
            Point door = Entrance(barracks, person.Id);
            if (company != 0 || volunteer != 0 || preview)
            {
                // Failed applications must leave the civilian's existing orders intact.
                var path = TravelRoute(person.Position, door, nation);
                if (path.Count == 0) continue;
                if (preview) return null;
                FollowRoute(person, door, path);
            }
            else if (!Travel(person, door)) return "No route to the barracks";
            candidate = person;
            break;
        }
        if (candidate is null)
            return eligible ? "No route to the barracks" :
                volunteer == 0 ? "No eligible civilian recruits" : "This person cannot train at that barracks now.";

        foreach (var (resource, amount) in rule.Cost)
            SpendNear(nation, resource, amount, BuildingEntrance(barracks));
        LeaveWorkplace(candidate);
        // Travel and payment succeeded. A builder enlisted before
        // reaching the depot can no longer collect the reserved stock.
        if (candidate.Supply is { Collected: false }) candidate.Supply = null;
        candidate.Reserved = true;
        candidate.Worked = 0;
        candidate.Activity = Activity.Training;
        barracks.Queue.Add(new Training { Citizen = candidate.Id, Kind = kind, Company = company });
        return null;
    }

    private void AdvanceTraining()
    {
        foreach (var barracks in State.Buildings.Values)
        {
            if (barracks.Queue.Count == 0)
                continue;
            var recruitment = barracks.Queue[0];
            if (!State.Citizens.TryGetValue(recruitment.Citizen, out var recruit))
            {
                barracks.Queue.RemoveAt(0);
                continue;
            }
            if (recruit.Nation != barracks.Nation || !recruit.Reserved || recruit.Health <= 0 || barracks.Health <= 0)
            {
                if (recruit.Reserved)
                {
                    recruit.Reserved = false;
                    Release(recruit);
                }
                barracks.Queue.RemoveAt(0);
                continue;
            }
            var rule = Rules.Units[recruitment.Kind];
            if (recruitment.ProvisionDepot != 0)
            {
                if (ContinueProvisioning(recruitment, recruit)) continue;
            }
            else
            {
                if (recruit.Moving) continue;
                recruitment.BlockedAtDoorDay = 0;
                if (!OnDuty(barracks)) continue;
                Point service = Entrance(barracks, recruit.Id);
                if (recruit.Position.DistanceTo(service) > .82f)
                {
                    Travel(recruit, service);
                    continue;
                }
                recruitment.Progress += Policy(recruit.Nation).Factor(NationEffect.Training) * ResearchFactor(recruit.Nation, NationEffect.Training) / rule.Seconds;
                if (recruitment.Progress < 1 - 0.0001f) continue;
                if (BeginProvisioning(recruitment, recruit)) continue;
            }
            recruit.Reserved = false;
            recruit.Unit = recruitment.Kind;
            BeginServiceTerm(recruit);
            recruit.ShotsUsed = recruit.EquipmentWear = 0;
            recruit.Health = rule.Health;
            recruit.Order = Order.Hold;
            recruit.OrderPoint = recruit.Position;
            recruit.Activity = Activity.Guarding;
            recruit.JoiningCompany = ActiveCompany(recruit.Nation, recruitment.Company)?.Id ?? 0;
            if (UsesFieldRations(recruit)) RefillNearbyRations(recruit);
            if (recruit.JoiningCompany == 0) PrepareDeployment(barracks, recruit);
            recruit.AwaitingDeployment = UsesFieldRations(recruit) && !State.Nations[recruit.Nation].Computer &&
                recruit.JoiningCompany == 0 && recruit.DeploymentRally is null;
            barracks.Queue.RemoveAt(0);
            Record(HistoricalEventKind.Enlistment, recruit.Nation, recruit.Id, recruit.PersonalName, recruit.Position,
                UnitName(recruitment.Kind) + (recruit.ServiceUntil == 0 ? "" : $" · {ServiceTerm(recruit)}"), barracks.Id);
            Tell(recruit.Nation, UsesFieldRations(recruit) && recruit.Rations < Rules.Meal
                ? CanFetchOwnRations(recruit, State.Nations[recruit.Nation])
                    ? $"{recruit.PersonalName} will seek food at a stocked depot before deployment."
                    : $"{recruit.PersonalName} is awaiting rations. Refill near a stocked depot before moving out."
                : $"{UnitName(recruitment.Kind)} ready for orders.");
        }
    }

    public int Command(int nation, IEnumerable<int> ids, Order order, Point target, Formation formation, bool preserveQueue = false,
        FieldTarget? objective = null)
    {
        if (!ResolveDestination(nation, order, objective, ref target)) return 0;
        if (formation > Formation.Wedge && order is Order.Move or Order.AttackMove or Order.Patrol)
        {
            Tactic action = order == Order.Move ? Tactic.Move : order == Order.Patrol ? Tactic.Patrol : Tactic.AttackMove;
            return TacticalOrder(nation, ids.Where(id => State.Citizens.GetValueOrDefault(id)?.Unit is not null),
                action, target, new FormationPlan(formation), preserveQueue: preserveQueue).Count(s => s.Accepted);
        }
        if (order != Order.Hold && (!Terrain.Walkable(target) || HasDiplomacy && Demilitarised(nation, target)))
            return 0;
        var soldiers = ids.Distinct().Where(State.Citizens.ContainsKey).Select(id => State.Citizens[id])
            .Where(c => c.Nation == nation && c.Unit is not null && c.Health > 0 && c.Embarked == 0 &&
                c.Field is not ({ Captor:>=0 } or { Routed:true }) &&
                (order != Order.Explore || c.Unit == UnitKind.Scout) &&
                (order != Order.Focus || c.Unit != UnitKind.FlagBearer && c.Stance != SoldierStance.Passive))
            .OrderBy(c => c.Position.DistanceTo(target)).ToArray();
        if (soldiers.Length == 0)
            return 0;

        bool breach = order == Order.Focus && objective is { Structure: true } && IsRampart(State.Buildings[objective.Id].Kind);
        Point center = new(soldiers.Average(c => c.Position.X), soldiers.Average(c => c.Position.Y));
        Point forward = target - center;
        forward = forward.Length > 0.3f ? forward * (1 / forward.Length) : new Point(0, 1);
        Point side = new(-forward.Y, forward.X);
        var crossing = soldiers.Length >= 3 && order is Order.Move or Order.AttackMove or Order.Patrol or Order.Focus or Order.Escort
            ? FormationPassages(nation, center, target) : null;
        int issued = 0;
        for (int i = 0; i < soldiers.Length; i++)
        {
            var c = soldiers[i];
            Point offset = formation switch
            {
                Formation.Line => side * ((i % 10 - (Math.Min(soldiers.Length - i / 10 * 10, 10) - 1) * 0.5f) * 2) - forward * (i / 10 * 2.2f),
                Formation.Column => side * (i % 2 * 2 - 1) - forward * (i / 2 * 2.2f),
                _ => side * ((i % 2 == 0 ? -1 : 1) * ((i + 1) / 2) * 1.35f) - forward * (((i + 1) / 2) * 1.65f)
            };
            Point destination = order == Order.Hold ? c.Position :
                breach && c.Unit is not (UnitKind.Archer or UnitKind.Slinger) ? BreachApproach(nation, c.Position, target, 2.1f) :
                AccessiblePoint(nation, target + (soldiers.Length == 1 ? default : offset), 5.5f, c.Position);
            if (order == Order.Hold)
            {
                c.Path.Clear();
                c.Waypoint = 0;
            }
            else if (!(crossing is { Count: > 0 } && FormThroughPassages(c, crossing, destination)) && !Travel(c, destination))
            {
                destination = AccessiblePoint(nation, target, 5.5f, c.Position);
                if (!Travel(c, destination))
                    continue;
            }
            RelieveFieldOrder(c);
            c.Tactics = null;
            if (!preserveQueue)
            {
                if (!State.Nations[nation].Computer)
                {
                    c.AwaitingDeployment = false;
                    c.ManualMilitaryOrder = true;
                    EndRetreat(c);
                }
                c.Orders.Clear();
                c.PauseOrders = c.LoopRoute = false;
                c.JoiningCompany = 0;
                c.DeploymentRally = null;
                c.RallySource = 0;
            }
            c.GuardDestination = 0;
            c.Order = order;
            c.Objective = objective;
            c.OrderPoint = destination;
            c.PatrolReturn = order == Order.Patrol ? c.Position : null;
            c.CombatAim = null;
            c.Activity = order == Order.Hold ? Activity.Guarding : Activity.Marching;
            issued++;
        }
        return issued;
    }

    private readonly record struct Passage(float Along, Point Entry, Point Center, Point Exit, float Offset, int Id);

    private List<Passage>? FormationPassages(int nation, Point start, Point end)
    {
        CheckFortifications();
        float distance = start.DistanceTo(end);
        if (distance < 5.2f) return null;
        var candidates = new List<Passage>();
        var barrier = TravelBarrier(nation);
        Point min = new(Math.Min(start.X, end.X) - 3, Math.Min(start.Y, end.Y) - 3);
        Point max = new(Math.Max(start.X, end.X) + 3, Math.Max(start.Y, end.Y) + 3);
        foreach (var gate in (_barrierCount == 0 ? Enumerable.Empty<Building>() : _sites.Over(min, max))
                     .Where(site => site.Kind == BuildingKind.Gate && site.Complete && !site.GateClosed && site.Health > 0 && MayUseGate(nation, site.Nation)))
        {
            if (DefenseAxis(gate.Nation, gate.Position) is not Point axis || axis.Length < .01f) continue;
            Point normal = new Point(-axis.Y, axis.X) * (1 / axis.Length);
            float from = Dot(start - gate.Position, normal), to = Dot(end - gate.Position, normal);
            if (from * to >= 0 || Math.Abs(from) < 2.6f || Math.Abs(to) < 2.6f) continue;
            float crossing = from / (from - to);
            float offset = Point.Lerp(start, end, crossing).DistanceTo(gate.Position);
            if (offset > 2.75f) continue;
            Point entry = gate.Position + normal * MathF.CopySign(2.3f, from), exit = gate.Position - (entry - gate.Position);
            if (!Navigation.Clear(entry, exit, barrier)) continue;
            candidates.Add(new(crossing * distance, entry, gate.Position, exit, offset, gate.Id));
        }
        // Compress on streets, mountain saddles and land bridges. Sample
        // once for the whole formation, with bounded work on a long march.
        Point forward = (end - start) * (1 / distance);
        Point shoulder = new Point(-forward.Y, forward.X) * 2.25f;
        for (float along = 3; along <= distance - 3; along += Math.Max(1.5f, distance / 96))
        {
            Point center = start + forward * along;
            bool OpenSide(Point p) => !InBuilding(p) && (!_fieldDispatch || Terrain.Walkable(p));
            if (OpenSide(center - shoulder) || OpenSide(center + shoulder) ||
                !Terrain.Walkable(center) ||
                candidates.Any(p => MathF.Abs(along - p.Along) < 5)) continue;
            Point entry = center - forward * 2, exit = center + forward * 2;
            if (Terrain.Walkable(entry) && !barrier.Blocks(entry) && Navigation.Clear(entry, exit, barrier))
                candidates.Add(new(along, entry, center, exit, 0, 0));
        }
        if (candidates.Count == 0) return null;
        var result = new List<Passage>();
        foreach (var p in candidates.OrderBy(p => p.Along).ThenBy(p => p.Offset).ThenBy(p => p.Id))
        {
            if (result.Count > 0 && p.Along - result[^1].Along < 4.6f) continue;
            result.Add(p);
        }
        return result;
    }

    private bool FormThroughPassages(Citizen soldier, List<Passage> passages, Point destination)
    {
        var path = PassageRoute(soldier, passages, destination);
        if (path is null) return false;
        FollowRoute(soldier, destination, path);
        return true;
    }

    private List<Point>? PassageRoute(Citizen soldier, List<Passage> passages, Point destination)
    {
        Point from = soldier.Position;
        List<Point>? path = null;
        foreach (var passage in passages)
        {
            Point approach = passage.Entry - passage.Center;
            if (Dot(from - passage.Center, approach) < 0 || Dot(destination - passage.Center, approach) > 0) continue;
            var leg = TravelRoute(from, passage.Entry, soldier.Nation);
            if (leg.Count == 0) return null;
            if (path is null) path = leg;
            else path.AddRange(leg);
            path.Add(passage.Center);
            path.Add(passage.Exit);
            from = passage.Exit;
        }
        if (path is null) return null;
        var after = TravelRoute(from, destination, soldier.Nation);
        if (after.Count == 0) return null;
        path.AddRange(after);
        return path;
    }

    private static float Dot(Point a, Point b) => a.X * b.X + a.Y * b.Y;

    private readonly HashSet<int> _belligerents = [];
    private readonly List<Citizen> _fighters = [];
    private readonly List<int> _initiative = [];
    private readonly record struct HostileBounds(int Start,int Count,float Left,float Right,float Bottom,float Top);
    private readonly Dictionary<(int Nation,int First),HostileBounds> _hostileBounds = [];

    // Damage and stagger take effect immediately. Vary initiative between
    // combat pulses so that recruiting first does not win every tied strike.
    // Only shuffle belligerents, leaving peacetime service in census order.
    private void PrepareInitiative()
    {
        _hostileBounds.Clear();
        _fighters.Clear();
        _initiative.Clear();
        foreach (var c in MovementRoster())
        {
            if (c.Unit is null || c.Health <= 0 || c.Embarked != 0) continue;
            if (!HasDiplomacy || _belligerents.Contains(c.Nation)) _initiative.Add(_fighters.Count);
            _fighters.Add(c);
        }
        int pulse = unchecked((int)(Tick / Math.Max(1, Rules.TickRate / 2)));
        for (int i = _initiative.Count - 1; i > 0; i--)
        {
            int a = _initiative[i];
            int b = _initiative[RandomInt(unchecked(pulse * 1000003 + i), i + 1)];
            (_fighters[a], _fighters[b]) = (_fighters[b], _fighters[a]);
        }
    }

    private void ResolveCombat() { foreach (var _ in CombatSteps()) { } }

    private IEnumerable<byte> CombatSteps()
    {
        Dictionary<int, HashSet<int>>? limited = null;
        // Combat cannot open a new war during this pass. Keep orders,
        // fatigue and travel live even when a unit has no legal targets.
        _belligerents.Clear();
        if (HasDiplomacy)
            foreach (var war in State.Wars.Values)
            {
                if (war.Ended is not null) continue;
                _belligerents.UnionWith(war.Attackers);
                _belligerents.UnionWith(war.Defenders);
                if (war.ObjectiveSite == 0 || !State.Nations[war.Declarer].Computer) continue;
                limited ??= [];
                if (!limited.TryGetValue(war.Declarer, out var restricted)) limited[war.Declarer] = restricted = [];
                restricted.UnionWith(war.Defenders);
            }
        PrepareInitiative();
        int processed = 0;
        foreach (var c in _fighters)
        {
            if (++processed % 64 == 0 && SliceDue) yield return 0;
            if (c.Unit is not UnitKind kind || c.Health <= 0 || c.Embarked != 0)
                continue;
            if(c.Field is { Captor:>=0 } or { Routed:true } || c.Field?.Stagger>Tick)continue;
            if(c.Field is {WeaponTicks:>0} student && WeaponTraining(c,student))continue;
            if(HasAges&&ServiceEquipment(c))continue;
            AdvanceMilitaryQueue(c);
            var wing=c.Field?.UnderOrders==true?InWing(c):null;
            // Spanning a crossbow requires both hands and a stationary stance.
            if(Weapon(c)==FieldWeapon.Crossbow && c.Moving && c.NextAttack>Time)
                c.NextAttack+=Math.Max(1,Rules.TickRate/2)*Step;
            float exertion=FieldFatigue(c,wing);
            c.Fatigue=Math.Clamp(c.Fatigue+(wing==null?exertion:Exertion(exertion)),0,100);
            if (c.Tactics is { } tactics && !ReviewTactics(c, tactics)) continue;
            c.CombatAim = null;
            if(c.Field is {GunCrew:>0} && OnLoadingDuty(c))continue;
            if(wing?.Bombard is Point impact && HeavyGun(c))
            {
                FireBattery(c,wing,impact);
                continue;
            }
            Citizen? contact = null;
            Building? marked = null;
            bool escorting = c.Order == Order.Escort, focused = c.Order == Order.Focus;
            if (escorting || focused)
            {
                if (!ResolveFieldTarget(c.Nation, c.Order, c.Objective, out contact, out marked) ||
                    focused && (c.Stance == SoldierStance.Passive || kind == UnitKind.FlagBearer ||
                        limited?.GetValueOrDefault(c.Nation)?.Contains(c.Objective!.Nation) == true &&
                        (contact is { Unit: null } || marked is not null && marked.Kind is not
                             (BuildingKind.Watchtower or BuildingKind.Barracks or BuildingKind.Gate))))
                {
                    EndFieldOrder(c);
                    continue;
                }
                if (escorting && c.Tactics is null) KeepEscortDistance(c, contact!);
            }
            if (c.Order == Order.Patrol && !c.Moving && c.Position.DistanceTo(c.OrderPoint) <= 1 && c.PatrolReturn is Point turn)
                (c.OrderPoint, c.PatrolReturn) = (turn, c.OrderPoint);
            if (kind == UnitKind.FlagBearer)
            {
                if (!c.Moving && c.Order != Order.Hold && c.Position.DistanceTo(c.OrderPoint) > .9f)
                    Travel(c, c.OrderPoint);
                if (!c.Moving) c.Activity = Activity.Guarding;
                continue;
            }
            if (c.Order == Order.Move && c.Moving)
                continue;
            if (c.Order == Order.Explore)
            {
                if (!c.Moving && ExploreFrom(c.Nation, c.Position) is Point next)
                    Travel(c, next);
                c.Activity = c.Moving ? Activity.Marching : Activity.Guarding;
                continue;
            }
            var rule = Rules.Units[kind];
            var arm=Arm(c);
            bool searchForEnemies=c.Stance!=SoldierStance.Passive && (!HasDiplomacy || _belligerents.Contains(c.Nation));
            bool sidearm=wing!=null && DrawSidearm(c,wing);
            bool shooting = CanShoot(c) && wing?.Melee!=true;
            if(shooting && (wing!=null || HeavyGun(c)) && (wing?.Fire==FireRule.Hold ||
                searchForEnemies && FindEnemy(c.Nation,c.Position,1.6f,true,duringStrikes:true)!=null))
                shooting=false;
            // A contact within sidearm reach takes precedence. A soldier in
            // the gun's dead ground must not hide more distant valid targets.
            float minimum=shooting && HeavyGun(c)?GunMinimum:0;
            float reach = FieldReach(c,shooting);
            float search = wing!=null&&wing.Action!=Manoeuvre.Charge || c.Order == Order.Hold || c.Stance == SoldierStance.Defend ? reach : Math.Max(12, reach);
            var guard = c.Tactics is { Action: Tactic.Defend or Tactic.Escort } area ? area : null;
            if (guard != null && c.Stance == SoldierStance.Advance)
                search = Math.Max(search, Math.Min(guard.Radius, VisionRange(c)));
            var restricted = limited?.GetValueOrDefault(c.Nation);
            var foe = focused ? contact : !searchForEnemies ? null :
                wing is {Focus:>0} && TryFighter(wing.Focus,out var markedSoldier) &&
                LegalMark(c.Nation,markedSoldier) && markedSoldier.Position.DistanceTo(c.Position)<=search &&
                (minimum==0 || (markedSoldier.Position-c.Position).LengthSquared>=minimum*minimum) ? markedSoldier :
                FindEnemy(c.Nation, c.Position, search, militaryOnly: escorting || wing!=null, restricted: restricted, guard: guard,minimum:minimum,duringStrikes:true);
            if (foe is { Unit: null } && HasLocalInventories && GuardedCargo(foe))
                foe = ConvoyScreen(c, foe) ?? foe;
            if (foe is not null && StructureScreens(c.Nation, c.Position, foe.Position))
                foe = null;
            var structure = focused ? marked : foe is null && !escorting && searchForEnemies
                ? FindHostileSite(c.Nation, c.Position, search, restricted, guard,minimum) : null;
            Point? target = foe?.Position ?? structure?.Position;
            if (target is Point threat && !InGuardArea(guard,threat)) target = null;
            float targetRange = reach + (structure is null ? 0 : Rules.Buildings[structure.Kind].Radius * 0.65f);
            if (target is Point point && c.Position.DistanceTo(point) <= targetRange &&
                (shooting&&wing!=null&&structure==null?FieldShotClear(c,point):ShotClear(c.Position, point)))
            {
                c.CombatAim = point;
                if(!InArc(c,point,shooting))continue;
                if(wing?.Action!=Manoeuvre.FallBack)
                {
                    c.Path.Clear();
                    c.Waypoint = 0;
                }
                c.Activity = Activity.Fighting;
                c.CombatAim = point;
                if(shooting&&!ArtilleryReady(c))continue;
                if(shooting && Weapon(c)==FieldWeapon.Crossbow && c.Moving)continue;
                if (Time >= c.NextAttack)
                {
                    bool ram = structure is not null && IsRampart(structure.Kind) && RamSupported(c);
                    var weapon=Design(c);
                    float recovery=sidearm?.72f:!shooting&&Bow(c)?1:weapon.Recovery;
                    float duration=rule.AttackSeconds*(ram?1.45f:shooting&&arm!=null?arm.Reload:recovery);
                    if(shooting && HeavyGun(c) && !PrepareCrew(c,wing,duration,out duration))continue;
                    AddFieldEffort(c, Rules.Service.MealPerAttack);
                    c.NextAttack = Time+duration;
                    // FireMissile publishes field shots once the launch path is known.
                    if(!shooting || wing==null || foe?.Unit==null)
                        Strike?.Invoke(new CombatStrike(c.Id, foe?.Id ?? 0, c.Position, point, c.Nation, shooting, 1.35f));
                    Sound?.Invoke(ram ? GameCue.Hammer : shooting ? GameCue.Archer : GameCue.Infantry, c.Position, c.Nation);
                    int stock=c.ShotsUsed;
                    float damage = StrikeDamage(c,kind,shooting,structure is not null);
                    if(c.ShotsUsed>stock)FieldShot(c,point,c.ShotsUsed-stock,foe?.Nation??structure!.Nation);
                    if(sidearm)damage*=.72f;
                    else if(shooting||!Bow(c))damage*=weapon.Damage;
                    if(wing!=null)
                    {
                        damage*=(1-c.Fatigue*.004f)*(.72f+Discipline(c)*.0035f);
                        c.NextAttack+=(c.Fatigue*.004f);
                        c.Fatigue=Math.Min(100,c.Fatigue+Exertion((shooting?1.1f:2.3f)*(sidearm?.8f:weapon.Exertion)));
                        if(shooting && foe?.Unit!=null)
                        {
                            FireMissile(c,foe,point,damage);
                            continue;
                        }
                    }
                    if (foe is not null)
                    {
                        if (foe.Unit is null && HasLocalInventories && SeizeRations(c, foe)) continue;
                        if (foe.Unit == UnitKind.Militia && foe.Order == Order.Hold && !foe.Moving) damage *= .8f;
                        if (wing==null && kind == UnitKind.Spearman && foe.Unit == UnitKind.Scout) damage *= 1.4f;
                        Wound(c,foe,c.Position,shooting?damage:ContactDamage(c,foe,damage),shooting);
                        if (foe.Health <= 0)
                        {
                            foe.DeathCause = "Combat";
                            if (HasDiplomacy && foe.Unit is null)
                                ChangeRelation(foe.Nation, c.Nation, -4, 6, "Civilian killed in combat");
                        }
                    }
                    if (structure is not null)
                    {
                        structure.Health -= damage * (ram ? 3.6f : FortDamage(c, shooting));
                        if (ram) RamImpact(c, structure);
                    }
                    RecordCombat(c.Nation, c, c.Position, foe?.Nation ?? structure!.Nation, point, foe,
                        structure is { Health: <= 0 }, missile:shooting, artillery:shooting&&HeavyGun(c));
                    AddExperience(c, foe is { Health: <= 0 } ? 3.2f : 1f);
                }
                continue;
            }

            if (target is Point pursue && (c.Order is Order.AttackMove or Order.Patrol or Order.Focus ||
                escorting && contact!.Position.DistanceTo(pursue) <= (c.Tactics?.Radius ?? 0) + 6 &&
                c.Position.DistanceTo(contact.Position) <= (c.Tactics?.Radius ?? 0) + 7) &&
                (focused || c.Stance == SoldierStance.Advance) && c.Tactics?.Plan.BreakCombat != false && MayChase(wing,pursue))
            {
                float separation = c.Position.DistanceTo(pursue);
                var approach = separation > 0 ? Point.Lerp(pursue, c.Position,
                    Math.Clamp(targetRange * 0.72f / separation, 0, 1)) : pursue;
                if (structure is not null && IsRampart(structure.Kind) && kind is not (UnitKind.Archer or UnitKind.Slinger))
                {
                    if (c.Moving && c.Destination.DistanceTo(pursue) <= targetRange) continue;
                    approach = BreachApproach(c.Nation, c.Position, pursue, targetRange * .78f);
                }
                if ((focused || wing!=null) && c.Moving && c.Destination.DistanceTo(approach) <= 2) continue;
                if (Travel(c, AccessiblePoint(c.Nation, approach, 2.2f, c.Position)))
                {
                    c.Activity = Activity.Marching;
                    continue;
                }
            }
            if (c.Order != Order.Hold && c.Position.DistanceTo(c.OrderPoint) > 0.9f)
            {
                if (!c.Moving)
                    Travel(c, c.OrderPoint);
                c.Activity = Activity.Marching;
            }
            else if (!c.Moving)
                c.Activity = Activity.Guarding;
        }

        if (HasDiplomacy && _belligerents.Count == 0) yield break;
        foreach (var tower in State.Buildings.Values)
        {
            if (tower.Kind != BuildingKind.Watchtower || !tower.Complete || tower.Health <= 0 ||
                Time < tower.NextShot || HasDiplomacy && !_belligerents.Contains(tower.Nation) || !OnDuty(tower))
                continue;
            var rule = Rules.Buildings[tower.Kind];
            var target = FindEnemy(tower.Nation, tower.Position, rule.Range, true);
            if (target is null || !ShotClear(tower.Position, target.Position, 5))
                continue;
            target.Health -= rule.Damage * Policy(tower.Nation).Factor(NationEffect.Damage) * LocalFactor(tower, NationEffect.Damage)
                * Policy(tower.Nation).Factor(NationEffect.TowerDamage);
            if (target.Health <= 0)
            {
                target.DeathCause = "Watchtower fire";
                if (HasDiplomacy && target.Unit is null)
                    ChangeRelation(target.Nation, tower.Nation, -4, 6, "Civilian killed by a watchtower");
            }
            RecordCombat(tower.Nation, null, tower.Position, target.Nation, target.Position, target, false);
            tower.NextShot = Time + rule.AttackSeconds;
            Strike?.Invoke(new CombatStrike(0, target.Id, tower.Position, target.Position, tower.Nation, true, 5.8f));
            Sound?.Invoke(GameCue.Archer, tower.Position, tower.Nation);
        }
    }

    public bool OnDuty(Building site)
    {
        float radius = Rules.Buildings[site.Kind].Radius + 1.5f;
        var reach=new Point(radius,radius);
        return _people.AnyOver(site.Position-reach,site.Position+reach,(site,radius),static (c,q) =>
            c.Workplace==q.site.Id && c.Health>0 && c.Activity==Activity.Working &&
            c.Position.DistanceTo(q.site.Position)<=q.radius);
    }

    private bool ShotClear(Point from, Point to, float elevation = 1.5f)
    {
        float start = Terrain.Height(from) + elevation, end = Terrain.Height(to) + 1;
        for (int i = 1; i < 5; i++)
        {
            float t = i * 0.2f;
            if (Terrain.Height(Point.Lerp(from, to, t)) > start + (end - start) * t)
                return false;
        }
        return true;
    }

    private static bool InGuardArea(TacticalState? guard, Point p) =>
        guard == null || guard.Anchor.DistanceTo(p) <= guard.Radius + (guard.Action == Tactic.Escort ? 6 : 0);

    // Positions and nations stay fixed for the strike pass. Recoil is
    // applied later by MoveTravelers. Bound the hostile part of each dense
    // cell once, keeping ID order and live health, capture and sight tests.
    private ReadOnlySpan<Citizen> ContactCandidates(ReadOnlySpan<Citizen> cell,int nation,Point p,float limit)
    {
        if(cell.Length<16)return cell;
        var key=(nation,cell[0].Id);
        if(!_hostileBounds.TryGetValue(key,out var bounds))
        {
            int first=cell.Length,last=-1;
            float left=float.PositiveInfinity,right=float.NegativeInfinity,bottom=left,top=right;
            for(int i=0;i<cell.Length;i++)
            {
                var c=cell[i];
                if(c.Nation==nation)continue;
                first=Math.Min(first,i);
                last=i;
                var q=c.Position;
                left=Math.Min(left,q.X);right=Math.Max(right,q.X);
                bottom=Math.Min(bottom,q.Y);top=Math.Max(top,q.Y);
            }
            bounds=new(first,Math.Max(0,last-first+1),left,right,bottom,top);
            _hostileBounds.Add(key,bounds);
        }
        if(bounds.Count==0)return default;
        float dx=Math.Max(0,Math.Max(bounds.Left-p.X,p.X-bounds.Right));
        float dy=Math.Max(0,Math.Max(bounds.Bottom-p.Y,p.Y-bounds.Top));
        return dx*dx+dy*dy>limit ? default : cell.Slice(bounds.Start,bounds.Count);
    }

    private Citizen? FindEnemy(int nation, Point p, float range, bool militaryOnly = false, HashSet<int>? restricted = null,
        TacticalState? guard = null,float minimum=0,bool duringStrikes=false)
    {
        // Preserve spatial enumeration order on ties. Check expensive visibility and
        // diplomacy only when a candidate can improve the nearest legal contact.
        Citizen? best=null;
        float radius=range*range, nearest=radius, inner=minimum*minimum;
        foreach(var cell in _people.NearbyCells(p,range))
        foreach(var c in (duringStrikes?ContactCandidates(cell,nation,p,best?.Unit!=null?nearest:radius):cell))
        {
            if(c.Nation==nation || c.Health<=0 || c.Embarked!=0 || c.Field is {Captor:>=0})continue;
            if(c.Unit==null && (militaryOnly || best?.Unit!=null || restricted?.Contains(c.Nation)==true))continue;
            float distance=(p-c.Position).LengthSquared;
            if(distance<inner || distance>radius || best!=null && (best.Unit==null)==(c.Unit==null) && distance>=nearest)continue;
            if(!MayFight(nation,c.Nation)||!InGuardArea(guard,c.Position)||!CanSeeCitizen(nation,c))continue;
            best=c;nearest=distance;
        }
        return best;
    }

    private Building? FindHostileSite(int nation, Point p, float range, HashSet<int>? restricted,
        TacticalState? guard = null,float minimum=0)
    {
        // Most infantry outside contact never see a hostile building. Traverse
        // in the same cell order as Around, retaining the first equal score.
        Building? best = null;
        float score = 0, inner = minimum * minimum;
        foreach (var cell in _sites.NearbyCells(p, range + 6))
        foreach (var b in cell)
        {
            if (b.Nation == nation || b.Health <= 0 || minimum != 0 && (b.Position-p).LengthSquared < inner ||
                restricted?.Contains(b.Nation) == true && b.Kind is not
                    (BuildingKind.Watchtower or BuildingKind.Barracks or BuildingKind.Gate)) continue;
            float distance = p.DistanceTo(b.Position);
            if (!(distance <= range + Rules.Buildings[b.Kind].Radius * .65f) ||
                !MayFight(nation,b.Nation) || !InGuardArea(guard,b.Position) || !CanSeeBuilding(nation,b)) continue;
            float candidate = distance + AssaultPriority(b);
            if (best != null && candidate.CompareTo(score) >= 0) continue;
            best = b;
            score = candidate;
        }
        return best;
    }

    private float StrikeDamage(Citizen c, UnitKind kind, bool shooting, bool structure)
    {
        float baseDamage=Rules.Units[kind].Damage * (Arm(c)?.Strike??1) * UseEquipment(c, shooting) * ShortageFactor(c, .85f, .65f) * Policy(c.Nation).StrikeFactor(kind, structure) *
            ResearchFactor(c.Nation, NationEffect.Damage);
        var standard=StandardNear(c,_fieldStandards);
        return baseDamage*(0.92f+Morale(c,standard)*0.0012f)*(1+(standard?.StandardDamage??0));
    }

    private void RemoveCasualties()
    {
        foreach (var _ in CasualtySteps()) { }
    }

    private IEnumerable<byte> CasualtySteps()
    {
        var deaths = State.Citizens.Values.Where(c => c.Health <= 0).ToArray();
        var families = BatchHeirs(deaths);
        for (int index = 0; index < deaths.Length; index++)
        {
            // Finish each estate, history entry and notification before
            // handing a long casualty list back to the frame loop.
            if (index > 0 && index % 8 == 0 && SliceDue) yield return 0;
            var c = deaths[index];
            if(HasAges)SettleShipmentLoss(c);
            LostFreightCart(c);
            LostRationCarrier(c);
            ArchiveCitizen(c, families);
            if (c.Embarked != 0 && State.Vessels.TryGetValue(c.Embarked, out var vessel))
            {
                vessel.Passengers = vessel.Passengers.Where(id => id != c.Id).ToArray();
                vessel.Crew = vessel.Crew.Where(id => id != c.Id).ToArray();
            }
            if (c.Embarked != 0 && State.Trains.TryGetValue(c.Embarked, out var train) && train.Passengers is { } riders)
            {
                train.Passengers = riders.Where(id => id != c.Id).ToArray();
                if (train.Passengers.Length == 0) train.WaitingToUnload = false;
            }
            State.Citizens.Remove(c.Id);
            _rosterNextId = -1;
            RegisterCompanyLoss(c);
            Record(HistoricalEventKind.Death, c.Nation, c.Id, c.PersonalName, c.Position, c.DeathCause ?? "Unrecorded cause", c.FinalBattle);
            string company = State.Companies.TryGetValue(c.Company, out var force) ? $" of {force.Name}" : "";
            string cause = c.DeathCause ?? "Unrecorded cause";
            Tell(c.Nation, $"{c.PersonalName}{company} died at ({c.Position.X:0}, {c.Position.Y:0}). {cause}. See Chronicle.");
        }
        var ruins = State.Buildings.Values.Where(b => b.Health <= 0).ToArray();
        if (ruins.Length == 0)
        {
            if (deaths.Length > 0) RefreshAssignments();
            yield break;
        }
        RemoveStructures(ruins, demolished: false);
    }

    // Explicit demolition shares all normal structure-loss bookkeeping,
    // but must never flush unrelated casualties or produce a second payout.
    private void RemoveStructures(Building[] removed, bool demolished, bool cancelled = false)
    {
        var cancelledIds = cancelled ? removed.Select(b => b.Id).ToHashSet() : null;
        if (removed.Any(site => site.Complete && ChangesTravel(site))) State.RoadRevision++;
        foreach (var site in removed)
        {
            _workerRallies.Remove(site.Id);
            State.Buildings.Remove(site.Id);
            _deliveryNextId = -1;
            if(site.Kind==BuildingKind.House && (uint)site.Nation<State.Nations.Count && State.Nations[site.Nation].Seat.Number==736)
                ReviewResidentialTiers(State.Nations[site.Nation]);
            ReleaseShipProject(site);
            LoseInventory(site);
            if (demolished) ClearDemolishedSite(site);
            else LeaveRuins(site);
            if (site.Complete && !IsRouteSegment(site.Kind))
                Record(HistoricalEventKind.StructureDestroyed, site.Nation, site.Id, Rules.Buildings[site.Kind].Name,
                    site.Position, demolished ? "Demolished by owner" : "Structure lost");
            foreach (var training in site.Queue)
                if (State.Citizens.TryGetValue(training.Citizen, out var recruit))
                {
                    recruit.Reserved = false;
                    Release(recruit);
                }
            if (cancelled) continue;
            foreach (var c in State.Citizens.Values)
            {
                if (demolished) ClearDemolitionOrders(c, site.Id);
                if (c.Workplace == site.Id) Release(c);
                if (c.Home == site.Id) c.Home = 0;
                if (c.Storehouse == site.Id) c.Storehouse = 0;
            }
            if (!demolished)
                Tell(site.Nation, site.Complete ? $"{Rules.Buildings[site.Kind].Name} destroyed." : $"{Rules.Buildings[site.Kind].Name} site cleared.");
        }
        if (cancelledIds != null)
        {
            foreach (var c in State.Citizens.Values)
            {
                if (c.PendingTasks is { } tasks && tasks.RemoveAll(t => cancelledIds.Contains(t.Construction)) != 0 &&
                    tasks.Count == 0) ClearWorkerQueue(c);
                if (cancelledIds.Contains(c.Workplace)) Release(c);
                if (cancelledIds.Contains(c.Storehouse)) c.Storehouse = 0;
                if (cancelledIds.Contains(c.Home)) c.Home = 0;
            }
        }
        _sites.Clear();
        foreach (var site in State.Buildings.Values)
            _sites.Add(site.Position, site);
        RefreshAssignments();
    }
}
