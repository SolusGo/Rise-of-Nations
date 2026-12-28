namespace Sovereign.Core;

internal static partial class TacticalChecks
{
    private static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException("Tactical commands. " + detail);
    }

    private static Simulation Field(Balance rules, int count, bool local = false)
    {
        int previous = rules.StartingCitizens;
        try
        {
            rules.StartingCitizens = count;
            var game = Simulation.New(rules, 42, world: new WorldSettings(LocalStores: local, Diplomacy: true));
            foreach (var country in game.State.Nations) country.Computer = false;
            return game;
        }
        finally { rules.StartingCitizens = previous; }
    }

    private static void Step(Simulation game, int seconds)
    {
        for (int i = 0; i < seconds * game.Rules.TickRate; i++) game.Advance();
    }

    internal static void Run(Balance rules)
    {
        Formations(rules);
        Orders(rules);
        QueuedMarch(rules);
        GateMarch(rules);
        Defence(rules);
        Rally(rules);
        Field(rules,5).VerifyNavalRally();
        Console.WriteLine("Formation placement, marching speed, mixed queues, gates, tracking, defence, physical resupply, naval and recruitment rallies passed.");
    }

    private static void Formations(Balance rules)
    {
        var game = Field(rules, 50);
        var units = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        for (int i = 0; i < 40; i++)
        {
            units[i].Unit = i switch { 0 => UnitKind.Scout, 1 => UnitKind.FlagBearer, < 8 => UnitKind.Archer, _ => UnitKind.Infantry };
            units[i].Order = Order.Hold;
            units[i].OrderPoint = units[i].Position;
        }
        int[] army = units.Take(40).Select(p => p.Id).ToArray();
        var plan = new FormationPlan(Formation.Line, 8, 1.6f, new(1,0), Cohesion.Strict, 4);
        var center = game.State.Nations[0].Capital;
        var target = center + new Point(14, 0);
        string before = game.Save();
        var preview = game.TacticalOrder(0, army, Tactic.Move, target, plan, preview: true);
        Check(preview.Count == 40 && preview.All(s => s.Accepted), "Line slots not available");
        Check(preview.Select(p => p.Position).Distinct().Count() == 40, "Overlapping destination markers");
        var turned = game.TacticalOrder(0, army, Tactic.Move, target, plan with { Facing = new(0,-1), Width = 5, Spacing = 1.8f }, true);
        Check(turned.Zip(preview).All(p => p.First.Position != p.Second.Position), "Rotate, change width and spacing");
        foreach (var shape in Enum.GetValues<Formation>())
        {
            var arranged = game.TacticalOrder(0, army, Tactic.Move, target, plan with { Shape = shape, Width = 0 }, true);
            var valid = arranged.Where(s => s.Accepted).ToArray();
            Check(valid.Length > 0 && valid.DistinctBy(s => s.Position).Count() == valid.Length, $"{shape} needs separate spots");
            Check(valid.All(s => game.Terrain.Walkable(s.Position) && !game.BlocksMovement(0, s.Position)), $"{shape} obstacles");
        }
        var blocked = game.TacticalOrder(0, army, Tactic.Move, center, plan, preview: true);
        Check(blocked.Any(slot => slot.Adjusted), "Avoid town hall walls");
        Check(before == game.Save(), "Preview changed campaign state");
        var issued = game.TacticalOrder(0, army, Tactic.Move, target, plan);
        Check(preview.SequenceEqual(issued), "Preview differed from assignment");
        foreach (var slot in issued)
        {
            var c = game.State.Citizens[slot.Id];
            Check(c.Moving && c.OrderPoint == slot.Position && c.Destination == slot.Position && c.Path[^1] == slot.Position,
                "Actual navigation did not match formation");
        }
        before = game.Save();
        var invalid = game.TacticalOrder(0, army, Tactic.Move, new(9999,9999), plan);
        Check(invalid.All(r => !r.Accepted) && game.Save() == before, "Rejected order must retain successful movement");
        game.Advance();
        Check(game.MoveSpeed(units[0]) <= game.MoveSpeed(units[3]) + .001f || units[3].Tactics!.Status != "",
            "Fast scout should match slower ranks");
        Check(game.ChangeCohesion(0, army, plan with { Cohesion = Cohesion.Free }) == army.Length && units[0].Tactics!.Status == "",
            "Immediate override");
        var mixed = game.TacticalOrder(0, units.Select(c => c.Id), Tactic.Move, target, plan);
        Check(mixed.Count == 50 && mixed.All(s => s.Accepted && game.State.Citizens[s.Id].Destination == s.Position),
            "Mixed military and workers");
        var worker = units[^1];
        var march = worker.Destination;
        var attack = game.TacticalOrder(0, units.Select(c => c.Id), Tactic.AttackMove, target, plan);
        Check(attack.Count(r => r.Accepted) == 40 && worker.Destination == march, "No civilian charge");
        var snapshot = CampaignSnapshot.Capture(game.State);
        Check(snapshot.Citizens[army[0]].Tactics is { Action: Tactic.AttackMove } saved &&
            !ReferenceEquals(saved, units[0].Tactics), "Save snapshot is isolated");
        var reloaded = Simulation.Load(rules, game.Save());
        Step(game, 2);
        Step(reloaded, 2);
        Check(game.Save() == reloaded.Save(), "Movement save and deterministic continuation");
    }

    private static void Orders(Balance rules)
    {
        var game = Field(rules, 8, true);
        var squad = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var captain = squad[0];
        var charge = squad[1];
        captain.Unit = UnitKind.Infantry;
        squad[2].Unit = UnitKind.FlagBearer;
        var company = game.FormCompany(0, [captain.Id, squad[2].Id], "Rangers")!;
        company.PreferredFormation = new(Formation.Staggered, 2, 2.5f, Cohesion: Cohesion.Standard);
        var center = game.State.Nations[0].Capital;
        Point target = center + new Point(14,0);
        var one = new[] { captain.Id };
        Check(game.TacticalOrder(0, one, Tactic.Regroup, target, new())[0].Accepted &&
            captain.Tactics?.Plan.Shape == Formation.Staggered && !squad[2].Moving, "Company settings, single command");
        Check(game.AttackRange(captain) == rules.Units[UnitKind.Infantry].Range &&
            game.SupportRange(squad[2]) >= rules.Units[UnitKind.FlagBearer].StandardRadius &&
            game.VisionRange(captain) == rules.Vision.SoldierRadius, "Visibility, support and weapon ranges");
        Check(game.TacticalOrder(0, one, Tactic.Follow, default, new(), follow: charge.Id, radius:3)[0].Accepted,
            "Start following a worker");
        Check(game.ResumeAfterFollow(0, one) == 1 && captain.OrderPoint == target, "Resume previous movement");
        game.TacticalOrder(0, one, Tactic.Escort, default, new(), follow: charge.Id, radius: 3);
        game.TacticalOrder(0, [charge.Id], Tactic.Move, target, new());
        Step(game, 7);
        Check(captain.Position.DistanceTo(charge.Position) < 6 && captain.Objective?.Id == charge.Id, "Escort moving worker");
        charge.Nation = 1;
        Step(game, 1);
        Check(captain.Tactics == null && captain.Objective == null && captain.Order == Order.Hold, "Lost friendly contact");
        charge.Nation = 0;
        Check(game.TacticalOrder(0, one, Tactic.Defend, target, new(), radius: 5)[0].Accepted &&
            captain.Tactics is { Action: Tactic.Defend, Radius: 5 }, "Set defence radius");
        int enemy = game.State.Citizens.Values.First(p => p.Nation == 1).Id;
        Check(!game.TacticalOrder(0, one, Tactic.Follow, default, new(), follow: enemy)[0].Accepted &&
            captain.Tactics?.Action == Tactic.Defend, "Hostile follow rejected");
        Check(game.TacticalOrder(0, one, Tactic.Retreat, target, new(), refuge: RetreatTo.Selected)[0].Accepted &&
            captain.Order == Order.Move, "Disengage toward player point");
        Check(game.TacticalOrder(0, one, Tactic.Home, default, new())[0].Accepted &&
            captain.Destination.DistanceTo(center) < 10, "Home settlement");
        Check(!game.TacticalOrder(0, one, Tactic.Retreat, default, new(), refuge: RetreatTo.Medical)[0].Accepted,
            "Missing medical facility");
        captain.Rations = 0;
        float food = game.State.Nations[0].Amount(Resource.Food);
        Check(game.TacticalOrder(0, one, Tactic.Resupply, default, new())[0].Accepted &&
            captain.Rations == 0 && game.State.Nations[0].Amount(Resource.Food) == food, "No remote stock transfer");
        Step(game, 8);
        Check(captain.Rations > 0 && game.State.Nations[0].Amount(Resource.Food) < food, "Physical depot pickup");
        captain.Rations = 2.5f * rules.Meal;
        Check(game.TacticalOrder(0, one, Tactic.Resupply, default, new())[0].Accepted, "Top up a half-full pack");
        Step(game, 1);
        Check(captain.Rations > 2.5f * rules.Meal, "Explicit resupply exceeds automatic trigger threshold");
        Check(game.TacticalOrder(0, one, Tactic.Follow, default, new(), follow:squad[2].Id)[0].Accepted &&
            !game.TacticalOrder(0, [squad[2].Id], Tactic.Follow, default, new(), follow:captain.Id)[0].Accepted,
            "Reject a circular follow chain");
    }

    private static void QueuedMarch(Balance rules)
    {
        var game = Field(rules, 5);
        var squad = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        squad[0].Unit = UnitKind.Infantry;
        squad[1].Unit = UnitKind.Scout;
        int[] ids = [squad[0].Id,squad[1].Id,squad[2].Id];
        var center = game.State.Nations[0].Capital;
        var first = center + new Point(16,0);
        var second = center + new Point(16,12);
        var plan = new FormationPlan(Formation.Line, 3, 2, new Point(0,1), Cohesion.Strict);
        var dispatch = game.DispatchTactic(0,ids,Tactic.Move,first,plan,queue:true);
        Check(dispatch.All(d => d.Accepted && d.Number == 0) &&
            squad.Take(3).Select(c=>c.Tactics?.Group).Distinct().Count()==1,"Idle mixed ranks started one march");
        var queued = game.DispatchTactic(0,ids,Tactic.Move,second,plan,queue:true);
        Check(queued.All(d=>d.Accepted && d.Number == 1),"All mixed ranks queued a second march");
        long group = squad[0].Orders.Single().Intent!.Group;
        Check(squad[2].PendingTasks!.Single().March?.Group == group && squad[2].Tactics?.Group != group,
            "Shared queue group is distinct from the current march");
        game = Simulation.Load(rules,game.Save());
        Step(game,12);
        foreach (var receipt in queued)
        {
            var c = game.State.Citizens[receipt.Id];
            Check(c.Position.DistanceTo(receipt.Destination) < 1 && c.Orders.Count == 0 &&
                c.PendingTasks == null && c.Tactics?.Group == group, "Reach queued slot after reload");
        }
        game.DispatchTactic(0,ids,Tactic.Move,first,plan);
        game.DispatchTactic(0,ids,Tactic.Move,second,plan,true);
        game.DispatchTactic(0,ids,Tactic.Move,first,plan,true);
        foreach (int id in ids)
        {
            var c = game.State.Citizens[id];
            if (c.Unit != null) c.LoopRoute = c.PauseOrders = true;
            else c.PausedWorkQueue = true;
        }
        game.DispatchTactic(0,ids,Tactic.Hold,default,plan);
        Check(ids.All(id=>game.State.Citizens[id] is { PauseOrders:false, LoopRoute:false,
            PausedWorkQueue:false, Orders.Count:0, PendingTasks:null, Moving:false }),"Replacement clears queue pause and loop");
    }

    private static void GateMarch(Balance rules)
    {
        var game = Field(rules,5);
        Point gate = game.State.Nations[0].Capital + new Point(0,11);
        for (int i=-3; i<=3; i++)
        {
            var at = gate + new Point(i * Simulation.WallSpacing, 0);
            Check(game.Place(0,i==0 ? BuildingKind.Gate : BuildingKind.Wall,at,out string why),why);
            game.At(at)!.Progress = 1;
        }
        game.State.RoadRevision++;
        var soldiers = game.State.Citizens.Values.Where(c => c.Nation==0).Take(4).ToArray();
        for (int i = 0; i<soldiers.Length; i++)
        {
            soldiers[i].Unit = i%2==0 ? UnitKind.Infantry : UnitKind.Scout;
            soldiers[i].Position = gate + new Point((i-1.5f)*1.25f,-4);
        }
        var march = game.DispatchTactic(0,soldiers.Select(c=>c.Id),Tactic.Move,gate+new Point(0,6),
            new FormationPlan(Formation.Line,4,Cohesion:Cohesion.Strict));
        Check(march.All(s=>s.Accepted) && soldiers.All(c=>c.Path.Contains(gate)), "Compress through a shared gate");
        soldiers[0].TrafficWait = 32;
        game.Advance();
        Check(soldiers[0].Tactics?.DetachedUntil>game.Tick,"Blocked straggler released from pace calculation");
        Step(game,20);
        Check(march.All(slot=>game.State.Citizens[slot.Id].Position.DistanceTo(slot.Destination)<1.1f),
            "Scatter into assigned ranks after a gate");
    }

    private static void Defence(Balance rules)
    {
        var game = Field(rules,5);
        Check(game.DeclareWar(0,1,"Defence drill")==null,"Start lawful hostilities");
        var guard = game.State.Citizens.Values.First(c=>c.Nation==0);
        var enemy = game.State.Citizens.Values.First(c=>c.Nation==1);
        var at = game.State.Nations[0].Capital + new Point(18,0);
        guard.Unit = enemy.Unit = UnitKind.Infantry;
        guard.Position = at;
        enemy.Position = at + new Point(1,0);
        enemy.Stance = SoldierStance.Passive;
        game.Command(1,[enemy.Id],Order.Hold,enemy.Position,Formation.Line);
        game.TacticalOrder(0,[guard.Id],Tactic.Defend,at,new(),radius:4);
        float before = enemy.Health;
        Step(game,2);
        Check(enemy.Health<before,"Defender attacked a hostile in the protected area");
        enemy.Position = at + new Point(9,0);
        Step(game,4);
        Check(guard.Position.DistanceTo(at)<1 && guard.Activity==Activity.Guarding,"Defender did not chase past the perimeter");
    }

    private static void Rally(Balance rules)
    {
        var game = Field(rules, 10, true);
        var home = game.State.Nations[0].Capital;
        Check(game.Place(0, BuildingKind.Barracks, home + new Point(-13,0), out var why), why);
        var site = game.State.Buildings.Values.Last();
        var workers = game.State.Citizens.Values.Where(c => game.CanOrder(c,0)).Select(c => c.Id).ToArray();
        Check(game.OrderConstruction(0, workers, site.Id) > 0, "Staff barracks site");
        for (int i = 0; i < 90 && !site.Complete; i++) Step(game,1);
        Check(site.Complete, "Finish barracks");
        game.ReleaseWorkers(0, workers);
        for (int i = 0; i < 20 && !game.OnDuty(site); i++) Step(game,1);
        Point target = home + new Point(0,12);
        Check(game.SetRallyPoint(0, site.Id, target) == null, "Set default rally");
        Check(game.SetRallyPoint(0, site.Id, new(999,999)) != null && game.RallyFor(site)?.Position == target,
            "Invalid rally must preserve previous rally");
        Check(game.SetRallyPoint(0, site.Id, target, kind: UnitKind.Scout, disabled: true) == null &&
            game.RallyFor(site, UnitKind.Scout)?.Disabled == true, "Suspend scout deployment");
        var issue = game.Recruit(0, site.Id, UnitKind.Militia);
        Check(issue == null, "Recruit for rally " + issue);
        int trainee = site.Queue.Single().Citizen;
        game = Simulation.Load(rules, game.Save());
        site = game.State.Buildings[site.Id];
        var soldier = game.State.Citizens[trainee];
        for (int i = 0; i < 70 && soldier.Tactics == null; i++) Step(game,1);
        Check(soldier.Unit == UnitKind.Militia && soldier.Rations >= rules.Meal && soldier.Moving &&
            soldier.Destination.DistanceTo(target) <= 2, "Trained, provisioned recruit deployed to rally");
        Step(game, 10);
        Check(soldier.Position.DistanceTo(target) < 2, "Rally reached");
        Check(game.SetRallyPoint(0, site.Id, null) == null && game.RallyFor(site) == null, "Clear rally");
    }
}

public sealed partial class Simulation
{
    internal void VerifyNavalRally()
    {
        Point coast = Enumerable.Range(0,24000).Select(i => Point.Polar(2.399963f * i, MathF.Sqrt(i)*1.25f))
            .First(p => Terrain.Walkable(p) && Berth(p) is Point water && Water.Open(water));
        Point berth = Berth(coast)!.Value;
        Point target = Enumerable.Range(0,128).Select(i => berth + Point.Polar(i*2.399963f, 15))
            .First(p => Water.Clear(berth, p) && Water.Open(p));
        var port = AddBuilding(0,BuildingKind.Shipyard,coast,1);
        var worker = AddCitizen(0,coast,24);
        worker.Workplace = port.Id;
        worker.Activity = Activity.Working;
        var kind = VesselKind.CoastalScout;
        var rule = Rules.Vessels[kind];
        var crew = Enumerable.Range(0,rule.Crew).Select(_ =>
        {
            var member = AddCitizen(0,coast,22);
            member.Position = Entrance(port,member.Id);
            member.Reserved = true;
            return member.Id;
        }).ToArray();
        port.VesselWork = new() { Kind=kind, Crew=crew, Progress=rule.Work };
        RefreshPeople();
        RefreshAssignments();
        if (SetRallyPoint(0,port.Id,target)!=null || SetRallyPoint(0,port.Id,State.Nations[0].Capital)==null)
            throw new InvalidOperationException("Naval rally should accept reachable open water only");
        AdvanceShipyards();
        var ship = State.Vessels.Values.Single();
        if (!ship.Moving || ship.Path[^1]!=target || !ship.Crew.SequenceEqual(crew))
            throw new InvalidOperationException("New vessel did not depart for the naval rally with its crew");
        if (ExtendCourse(0,ship.Id,berth)!=null || ship.Path[^1]!=target || ship.SeaOrders?.Single()!=berth ||
            ExtendCourse(0,ship.Id,State.Nations[0].Capital)==null || ship.Path[^1]!=target || ship.SeaOrders?.Single()!=berth)
            throw new InvalidOperationException("Queued water leg must preserve prior orders and reject land");
    }
}
