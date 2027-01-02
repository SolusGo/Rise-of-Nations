using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Sovereign.Core;

public sealed partial class Terrain
{
    internal const int CrossingSeed = 40982311;
    partial void ShapeScenario(Point point, ref float height)
    {
        // Two banks and a 4 m deck. The only legal surface at the centre is the bridge.
        if (_seed != CrossingSeed || Math.Abs(point.X)>46 || Math.Abs(point.Y)>46) return;
        height=Math.Abs(point.Y)<=4 && Math.Abs(point.X)>2 ? -2 : 3;
    }
}

public sealed partial class Simulation
{
    private static void ExpectField(bool value,string reason)
    {
        if(!value)throw new InvalidOperationException(reason);
    }

    private static Simulation FieldTest(Balance rules,int nations=2,int age=0)
    {
        var s=New(rules,42,world:new(MapSize.Large,nations,Ages:age==0?null:new(age,age)));
        foreach(var n in s.State.Nations)n.Computer=false;
        return s;
    }

    private Citizen[] Battalion(int owner,int count,Point centre,UnitKind kind,int width=20) =>
        TrialRanks(owner,count,centre,kind,width);

    private Wing DeployTest(Citizen[] troops,Formation shape,Manoeuvre act,Point point)
    {
        var wing=MusterWing(troops[0].Nation,troops.Select(c=>c.Id),ArmGroup(troops[0]),shape.ToString())!;
        var d=new Disposition(wing.Plan with{Shape=shape,Facing=troops[0].Field!.Facing,Width=Math.Min(troops.Length,20)},point,act);
        var preview=Deploy(wing,d,true);
        var issued=Deploy(wing,d);
        ExpectField(issued.Any(x=>x.Accepted),"Placement failed "+shape+" "+issued.FirstOrDefault().Error);
        ExpectField(issued.Where(x=>x.Accepted).All(x=>preview.Contains(x)),"Preview mismatch");
        return wing;
    }

    private void FieldSeconds(int seconds)
    {
        for(int i=0;i<Rules.TickRate*seconds;i++)Advance();
    }

    private static void ReserveTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var point=s.State.Nations[0].Capital+new Point(0,21);
        var screen=s.Battalion(0,8,point,UnitKind.Infantry);
        var guard=s.Battalion(0,8,point-new Point(0,10),UnitKind.Spearman);
        var front=s.DeployTest(screen,Formation.Line,Manoeuvre.Stop,point);
        var relief=s.DeployTest(guard,Formation.Phalanx,Manoeuvre.Stop,point-new Point(0,10));
        relief.Link=front.Id;
        s.DelegateWing(relief,Delegation.HoldReserve);
        s.FieldSeconds(2);
        ExpectField(relief.Action==Manoeuvre.Reserve,"Reserve moved before the losses");
        var held=Load(rules,s.Save());
        held.FieldArmy.Rules.CommitReserves=false;
        foreach(var c in screen.Take(4))held.State.Citizens[c.Id].Health=0;
        held.FieldSeconds(3);
        ExpectField(held.FieldArmy.Wings[relief.Id].Action==Manoeuvre.Reserve,"Reserve commitment preference ignored");
        var traffic=new TrafficGrid();
        var subject=screen[0];var horse=guard[0];
        var origin=horse.Position;
        horse.Position=subject.Position+new Point(1.2f,0);
        horse.Field!.Horse=100;
        var next=subject.Position+new Point(.5f,0);
        traffic.Add(horse);
        ExpectField(!traffic.RoomToStep(subject,next),"No mounted clearance");
        traffic.FormationClearance(new(){MountedClearance=false});
        ExpectField(traffic.RoomToStep(subject,next),"Horse clearance remained active");
        traffic.FormationClearance(new(){Separation=125});
        ExpectField(!traffic.RoomToStep(subject,next),"Soldier separation ignored");
        horse.Field.Horse=0;horse.Position=origin;
        foreach(var c in screen.Take(4))c.Health=0;
        s.FieldSeconds(3);
        ExpectField(relief.Action==Manoeuvre.Advance && guard.Any(c=>c.Position.DistanceTo(point)<9) &&
            front.Delegate==Delegation.Manual,"Relief and independent command");
        s.DelegateWing(relief,Delegation.Manual);
        relief.Rules.Add(new(Trigger.AllyLosses,Response.Brace,70));
        s.FieldSeconds(3);
        ExpectField(relief.Brace && relief.Action==Manoeuvre.Stop && guard.Any(c=>c.Field!.Braced),
            $"Conditional order {relief.Action} {relief.Decision}");
        relief.RulesEnabled=false;
        relief.Exercising=true;
        s.FieldSeconds(3);
        ExpectField(guard.Any(c=>c.Field!.Drill>0 && c.Fatigue>0),"Exercises");
        Console.WriteLine("PASS linked reserves, relief, independent command, conditional brace and exercises");
    }

    private static void CrossingTrial(Balance rules)
    {
        var s=New(rules,Terrain.CrossingSeed,world:new(MapSize.Large,2));
        foreach(var n in s.State.Nations)n.Computer=false;
        var force=s.Battalion(0,60,new(0,-12),UnitKind.Infantry,12);
        var wing=s.DeployTest(force,Formation.Line,Manoeuvre.Move,new(0,15));
        ExpectField(force.All(c=>c.Field!.Post!=null && c.Path.Any(p=>Math.Abs(p.X)<1 && Math.Abs(p.Y)<3)),
            "The large formation did not route through the bridge");
        int widest=0;
        for(int i=0;i<rules.TickRate*80;i++)
        {
            s.Advance();
            var bridge=force.Where(c=>Math.Abs(c.Position.Y)<3.8f).ToArray();
            widest=Math.Max(widest,bridge.Length);
            ExpectField(bridge.All(c=>Math.Abs(c.Position.X)<=2),"Stepped off the bridge");
            if(force.All(c=>!c.Moving && c.Position.DistanceTo(c.OrderPoint)<1.2f))break;
        }
        s.FieldSeconds(1);
        int arrived=force.Count(c=>c.Position.DistanceTo(c.Field!.Post!.Value)<1.2f);
        foreach(var c in force.Where(c=>c.Position.DistanceTo(c.OrderPoint)>1.2f).Take(6))
            Console.WriteLine($"blocked {c.Id} {c.Position.X:F2},{c.Position.Y:F2} => {c.OrderPoint.X:F2},{c.OrderPoint.Y:F2} {c.Tactics?.Status} {c.Waypoint}/{c.Path.Count} {c.TrafficWait} {c.Activity} {c.Order} {c.Field?.Routed} {c.RouteFailures}");
        ExpectField(widest>0 && arrived==force.Length && wing.Integrity>75,
            $"Crossing {arrived}/{force.Length}, {wing.Integrity:F1}% integrity, {widest} on deck");
        Console.WriteLine($"PASS {arrived} soldiers on the far bank, {wing.Integrity:F1}% integrity, {widest} on deck at peak");
    }

    private static void ImpactTrial(Balance rules)
    {
        foreach(bool blocked in new[]{false,true})
        {
            var s=FieldTest(rules);
            var p=s.State.Nations[0].Capital+new Point(0,16);
            var rider=s.Battalion(0,1,p-new Point(0,2),UnitKind.Scout)[0];
            var target=s.Battalion(1,1,p,UnitKind.Clubman)[0];
            if(blocked)s.Battalion(1,1,p+new Point(0,.72f),UnitKind.Infantry);
            s.DeployTest([target],Formation.Line,Manoeuvre.Stop,p);
            s.DeployTest([rider],Formation.Wedge,Manoeuvre.Stop,rider.Position);
            rider.Field!.Horse=100;
            rider.Field.Momentum=1;
            ExpectField(s.ContactDamage(rider,target,10)>10 && target.Position==p,"Mounted impact");
            var resumed=Load(rules,s.Save());
            s.Advance();
            resumed.Advance();
            ExpectField((blocked?target.Position==p:target.Position.Y>p.Y) && target.Position.DistanceTo(p)<.45f &&
                target.Position==resumed.State.Citizens[target.Id].Position,"Impact clearance and replay");
        }
        Console.WriteLine("PASS mounted displacement, occupied rear rank and save before impact motion");
    }

    private static void FieldSupplyTrial(Balance rules)
    {
        foreach(bool local in new[]{false,true})
        {
            var s=New(rules,42,world:new(MapSize.Large,2,LocalStores:local));
            foreach(var n in s.State.Nations)n.Computer=false;
            var point=s.State.Nations[0].Capital+new Point(0,20);
            var archers=s.Battalion(0,4,point,UnitKind.Archer);
            var wing=s.DeployTest(archers,Formation.Line,Manoeuvre.Stop,point);
            foreach(var c in archers){c.ShotsUsed=Quiver;if(local)c.Rations=s.PackTarget(c);}
            wing.Rules.Add(new(Trigger.LowAmmo,Response.Resupply));
            s.DelegateWing(wing,Delegation.Defensive);
            if(local)wing.RuleReady=0;
            s.FieldSeconds(3);
            ExpectField(wing.Action==Manoeuvre.Resupply && archers.All(c=>c.Moving),
                $"Ammunition run local={local} {wing.Action} {wing.Decision} {archers.Count(c=>c.Moving)}");
            var loaded=Load(rules,s.Save());
            s.FieldSeconds(13);
            loaded.FieldSeconds(13);
            ExpectField(wing.Delegate==Delegation.Defensive && wing.RulesEnabled && archers.All(c=>Arrows(c)>0 &&
                Arrows(c)==Arrows(loaded.State.Citizens[c.Id])), $"Refill or delegation lost local={local}: {string.Join(",",archers.Select(Arrows))}");
            s.DelegateWing(wing,Delegation.Manual);
            ExpectField(wing.Delegate==Delegation.Manual,"Reclaim");
        }
        Console.WriteLine("PASS full rations, empty quivers, resupply, officer control, mid-route reload and reclaim");
    }

    private static void FieldPassTrial(Balance rules)
    {
        var s=New(rules,7,world:new(MapSize.Large,2));
        // This recorded bottleneck belongs to the original terrain generator.
        s.State.VariedRelief=false;
        s=Load(rules,s.Save());
        foreach(var n in s.State.Nations)n.Computer=false;
        Point p=new(-35,-15);
        var start=p-new Point(9,0);
        var end=p+new Point(9,0);
        ExpectField(!s.Terrain.Walkable(p+new Point(0,2.25f))&&!s.Terrain.Walkable(p-new Point(0,2.25f)) &&
            s.Terrain.Walkable(p),"Expected a narrow mountain pass");
        var force=s.Battalion(0,6,start,UnitKind.Infantry);
        for(int i=0;i<force.Length;i++)
        {
            force[i].Position=start+new Point(0,(i-2.5f)*1.25f);
            force[i].Field!.Facing=new(1,0);
        }
        s.RefreshPeople();
        var line=s.DeployTest(force,Formation.ShieldWall,Manoeuvre.Move,end);
        ExpectField(force.All(c=>c.Path.Any(at=>at.DistanceTo(p)<.2f)),"Ranks failed to file through the pass");
        s.FieldSeconds(1);
        var resumed=Load(rules,s.Save());
        for(int t=0;t<rules.TickRate*25;t++)
        {
            s.Advance();
            resumed.Advance();
            ExpectField(force.All(c=>s.Terrain.Walkable(c.Position)),"Walked on an impassable slope");
        }
        ExpectField(force.All(c=>c.Position.DistanceTo(c.Field!.Post!.Value)<1.2f &&
            c.Position==resumed.State.Citizens[c.Id].Position) && line.Integrity>75,
            $"Pass reformation {line.Integrity} {string.Join(",",force.Select(c=>c.Position.DistanceTo(c.OrderPoint)))}");
        Console.WriteLine("PASS mountain pass, physical compression, reform and mid-march reload");
    }

    public static void VerifyBattlefield(Balance rules)
    {
        FieldHistoryTrial(rules);
        ReserveTrial(rules);
        CrossingTrial(rules);
        ImpactTrial(rules);
        FieldPassTrial(rules);
        FieldSupplyTrial(rules);
        var s=FieldTest(rules);
        var legacy=JsonNode.Parse(s.Save())!;
        legacy["Version"]=29;legacy.AsObject().Remove("Battlefield");
        ExpectField(Load(rules,legacy.ToJsonString()).FieldArmy.Wings.Count==0,"Legacy migration");
        var centre=s.State.Nations[0].Capital+new Point(0,15);
        var men=s.Battalion(0,18,centre,UnitKind.Infantry);
        var ids=men.Select(c=>c.Id).ToArray();
        var company=s.FormCompany(0,ids,"North")!;
        s.AssignGroup(0,1,ids,false);
        var before=men.Select(c=>c.Position).ToArray();
        var a=s.DeployTest(men,Formation.ShieldWall,Manoeuvre.Regroup,centre+new Point(0,6));
        ExpectField(before.SequenceEqual(men.Select(c=>c.Position))&&men.All(c=>c.Moving),"No teleport");
        a.Locked=true;
        s.Organise(0,ids,Muster.Equipment,true);
        ExpectField(s.FieldArmy.Wings.Count==1&&men.All(c=>c.Company==company.Id)&&s.GroupMembers(0,1).Count==18,"Company and lock");
        s.FieldSeconds(5);
        ExpectField(a.Integrity>65&&men.All(c=>c.Field!.ShieldUp),"Form wall "+a.Integrity);
        var guard=men[0];
        ExpectField(s.Protection(guard,guard.Position+new Point(0,3),true)<.7f&&s.Protection(guard,guard.Position-new Point(0,3),true)==1,"Shield arc");
        int old=a.Officer;
        s.State.Citizens[old].Health=0;
        s.FieldSeconds(2);
        ExpectField(a.Members.Count==17&&a.Officer!=old&&a.Officer>0,"Succession");
        a.Rules.Add(new(Trigger.LowAmmo,Response.FallBack));
        s.FieldArmy.Templates.Add(a.Template());
        s.FieldArmy.Deployment[a.Id]=new(a.Plan,centre,Manoeuvre.March);
        var snapshot=CampaignSnapshot.Capture(s.State);
        a.Rules.Clear();
        ExpectField(snapshot.Battlefield.Wings[a.Id].Rules.Count==1,"Autosave isolation");
        var reload=Load(rules,s.Save());
        ExpectField(reload.FieldArmy.Wings[a.Id].Members.Count==17&&reload.FieldArmy.Deployment.Count==1,"Active reload");
        s.DelegateWing(a,Delegation.Aggressive);
        s.Deploy(a,new(a.Plan,a.Centre,Manoeuvre.Stop));
        ExpectField(a.Delegate==Delegation.Manual,"Reclaim");
        ExpectField(s.SignalOrder(a,Signal.Rally)==null&&s.SignalOrder(a,Signal.Inspire)!=null,"Ability recovery");
        Console.WriteLine("PASS membership, old schema, orders, physical wall, facing, succession, commander recovery and detached save");
        s=FieldTest(rules);
        var point=s.State.Nations[0].Capital+new Point(0,12);
        var bows=s.Battalion(0,6,point,UnitKind.Archer);
        var foes=s.Battalion(1,6,point+new Point(0,8),UnitKind.Infantry);
        var archers=s.DeployTest(bows,Formation.Line,Manoeuvre.Stop,point);
        s.SetFire(archers,FireRule.Hold);s.FieldSeconds(2);
        ExpectField(bows.All(c=>c.ShotsUsed==0),"Hold fire");
        s.SetFire(archers,FireRule.Volley);s.FieldSeconds(2);
        ExpectField(bows.Count(c=>c.ShotsUsed==1)>=4&&s.FieldArmy.Missiles.Count>0,"Volley");
        reload=Load(rules,s.Save());
        s.FieldSeconds(1);reload.FieldSeconds(1);
        ExpectField(foes.Any(c=>c.Health<rules.Units[UnitKind.Infantry].Health)&&foes.All(c=>c.Health==reload.State.Citizens[c.Id].Health),"Missile replay");
        var foeWing=s.DeployTest(foes,Formation.Line,Manoeuvre.Stop,foes[0].Position);
        s.DelegateWing(foeWing,Delegation.Aggressive);s.FieldSeconds(1);
        ExpectField(foeWing.Action==Manoeuvre.Charge,"Attack visible archers");
        Console.WriteLine("PASS hold fire, coordinated release, ammunition, missile replay, delegated charge");
        s=FieldTest(rules);
        point=s.State.Nations[0].Capital+new Point(0,14);
        var spears=s.Battalion(0,6,point,UnitKind.Spearman);
        var pikes=s.DeployTest(spears,Formation.Phalanx,Manoeuvre.Stop,point);
        pikes.Brace=true;s.FieldSeconds(2);
        var rider=s.Battalion(1,1,point+new Point(0,18),UnitKind.Scout)[0];
        rider.Field!.Horse=100;
        s.DeployTest([rider],Formation.Wedge,Manoeuvre.Charge,point);
        float top=0;
        for(int i=0;i<32;i++){s.Advance();top=Math.Max(top,rider.Field.Momentum);}
        ExpectField(top>.38f&&rider.Field.Horse<100&&spears[0].Field!.Braced,"Mounted approach "+top);
        var victim=spears[0];victim.Field!.Resolve=1;victim.Field.LastHit=s.Tick;
        s.FieldSeconds(1);
        ExpectField(victim.Field.Routed,"Morale break");
        s.FieldSeconds(18);
        ExpectField(!victim.Field.Routed||victim.Field.Captor>=0,"Rout recovery or surrender");
        Console.WriteLine("PASS mounted acceleration, bracing, injury, routing and recovery");
        s=FieldTest(rules);
        point=s.State.Nations[0].Capital+new Point(0,13);
        var reserve=s.Battalion(0,12,point,UnitKind.Infantry,4);
        var line=s.DeployTest(reserve,Formation.ShieldWall,Manoeuvre.Regroup,point);
        s.Deploy(line,new(line.Plan with { Width=4 },point,Manoeuvre.Regroup));
        s.FieldSeconds(5);
        var front=s.Ranks(line).Single(c=>c.Field!.Slot==1);
        var vacant=front.Field!.Post!.Value;
        var rear=s.Ranks(line).Where(c=>c.Field!.Slot>=4).ToArray();
        front.Health=0;
        s.FieldSeconds(3);
        ExpectField(line.Replacements==1 && rear.Any(c=>c.Field!.Slot==1&&c.Position.DistanceTo(vacant)<1.35f),"Close the front file");
        s.Advance();
        s.SetFire(line,FireRule.Volley);
        ExpectField(line.Volley%(rules.TickRate/2)==0,"Volley command between combat reviews");
        var continuous=Load(rules,s.Save());
        var incremental=Load(rules,s.Save());
        for(int i=0;i<rules.TickRate*16;i++)
        {
            continuous.Advance();
            while(!incremental.AdvanceSlice(0)) ExpectField(incremental.TickInProgress,"Lost tick continuation");
        }
        ExpectField(continuous.Save()==incremental.Save(),"Incremental replay diverged");
        Console.WriteLine("PASS front file relief, volley alignment and exact multi-frame battle replay");
        var bows2=s.Battalion(0,4,point+new Point(0,-7),UnitKind.Archer);
        var cover=s.DeployTest(bows2,Formation.Loose,Manoeuvre.Stop,bows2[0].Position);
        line.Link=cover.Id;
        line.Delegate=Delegation.ProtectArchers;
        var pattern=s.SaveArmyPattern("Vanguard",[line,cover])!;
        var troops=line.Members.Concat(cover.Members).ToArray();
        var beforePattern=s.Save();
        ExpectField(s.StageArmyPattern(pattern,line.Members,point,true)!=null && beforePattern==s.Save(),"Short roster changed formations");
        ExpectField(s.AvailablePattern(pattern,line.Members) is {Wings.Length:1} subset && subset.Wings[0].Partner==-1 &&
            beforePattern==s.Save(),"Partial template proposal lost the available wing or retained its missing partner");
        var patternCopy=CampaignSnapshot.Capture(s.State);
        ExpectField(s.StageArmyPattern(pattern,troops,point,true)==null && s.FieldArmy.Deployment.Count==2,"Template muster");
        s.FieldArmy.Phases.Add(new(s.FieldArmy.Deployment));
        s.FieldArmy.Rules.FriendlyFire=true;
        var phases=CampaignSnapshot.Capture(s.State);
        var savedArmy=Load(rules,s.Save()).FieldArmy;
        s.FieldArmy.Phases[0].Clear();
        ExpectField(phases.Battlefield.Phases[0].Count==2 && savedArmy.Phases[0].Count==2 &&
            savedArmy.Rules.FriendlyFire,"Staged order or field rules lost in snapshot");
        var restored=s.FieldArmy.Wings.Values.Single(x=>x.Plan.Shape==Formation.ShieldWall);
        ExpectField(restored.Link!=0 && s.FieldArmy.Deployment[restored.Id].AfterDeployment==Delegation.ProtectArchers &&
            Load(rules,s.Save()).FieldArmy.Patterns.Count==1 && patternCopy.Battlefield.Patterns.Count==1,"Pattern links or save lost");
        Console.WriteLine("PASS reusable army pattern, roster shortage, links, placement and save");

        s=FieldTest(rules,2,10);
        point=s.State.Nations[0].Capital+new Point(0,11);
        var cannon=s.Battalion(0,1,point,UnitKind.Archer)[0];
        cannon.Kit=new(){Equipped="field-cannons"};
        var battery=s.DeployTest([cannon],Formation.Line,Manoeuvre.Stop,point);
        var victims=s.Battalion(1,3,point+new Point(0,8),UnitKind.Infantry);
        var exposed=s.Battalion(1,1,point+new Point(0,9.5f),UnitKind.Archer)[0];
        exposed.Field!.Horse=100;
        exposed.Kit=new(){Equipped="field-cannons"};
        exposed.Health=1;
        exposed.ShotsUsed=7;
        exposed.NextAttack=1000;
        s.SetFire(battery,FireRule.Hold);
        s.FieldSeconds(3);
        battery.Packed=true;
        ExpectField(s.OrderBombardment(battery,victims[1].Position)!=null,"Packed gun fired");
        battery.Packed=false;
        ExpectField(s.OrderBombardment(battery,victims[1].Position)==null,"Cannot mark visible ground");
        s.FieldSeconds(1);
        ExpectField(cannon.ShotsUsed==1 && victims.Count(c=>c.Health<rules.Units[UnitKind.Infantry].Health)>=2,"Area fire and ammunition");
        s.SetFire(battery,FireRule.Hold);
        s.FieldSeconds(10);
        var report=s.State.Battles.Values.First();
        var own=report.First.Nation==0?report.First:report.Second;
        ExpectField(own.BatteriesHit>=2 && own.Engaged==1 && own.Formations!.ContainsKey(battery.Id),"Recorded battery");
        var losses=report.First.Nation==1?report.First:report.Second;
        ExpectField(losses.KitsLost==1 && losses.ShotsLost==17 && losses.MountedCasualties==1 &&
            report.ControlAtContact!=null && report.ControlAtClose!=null,"Equipment losses and ground control");
        ExpectField(own.Shots==1 && report.Trace.Count>=1 && report.Trace[^1].Attacks==report.Attacks &&
            Load(rules,s.Save()).State.Battles[report.Id].Trace.SequenceEqual(report.Trace),"Recorded field expenditure and replay");
        ExpectField(report.GroundAtContact?.Length==9 && report.GroundAtClose?.Length==9 &&
            Load(rules,s.Save()).State.Battles[report.Id].GroundAtClose!.SequenceEqual(report.GroundAtClose),"Local ground history");
        var comparison=new Engagement{GroundAtContact=[-2,-1,0,0,1,1,0,0,-2],GroundAtClose=[1,0,1,0,1,1,0,-2,-2]};
        ExpectField(GroundReport(comparison)=="Control changed at 2 of 6 observed points","Hidden territory leaked into report");
        var detached=CampaignSnapshot.Capture(s.State);
        ExpectField(s.RenameBattle(report.Id,"The southern field") && detached.Battles[report.Id].Name!=report.Name &&
            s.State.History.Where(h=>h.Kind==HistoricalEventKind.Battle&&h.Subject==report.Id).All(h=>h.Name==report.Name),"Detached battle rename");
        Console.WriteLine("PASS deployment, ground salvo, after-action roll and snapshot-safe battle rename");
        for(int age=1;age<=16;age++)
        {
            s=FieldTest(rules,2,age);
            point=s.State.Nations[0].Capital+new Point(0,14);
            var force=s.Battalion(0,5,point,age<3?UnitKind.Clubman:UnitKind.Infantry);
            s.Battalion(1,5,point+new Point(0,6),UnitKind.Clubman);
            s.DeployTest(force,Formation.Line,Manoeuvre.Charge,point+new Point(0,6));
            s.FieldSeconds(2);
            ExpectField(s.State.ActiveBattles.Count>0,"Fixed Age "+age);
        }
        Console.WriteLine("PASS skirmishes across 16 fixed Ages");
    }

    public static void ScaleBattlefield(Balance rules,int seconds=6)
    {
        Console.WriteLine($"Seed 42 · combat ticks in ms · simulated time {seconds} s");
        foreach(var (count,other,mode) in new (int,int,string)[]{
            (50,50,"cavalry"),(50,50,"pikes"),(50,50,"loose"),(100,100,"wall"),(150,150,"archers"),
            (100,250,"levies"),(250,250,"mixed"),(500,500,"mixed"),(800,1600,"large"),(1000,1000,"mixed"),(2500,2500,"mixed"),
            (500,500,"civil"),(250,250,"multi")})
        {
            if(seconds>6 && mode!="large" && count!=2500 && mode!="civil")continue;
            var s=FieldTest(rules,mode=="multi"?4:2);
            s.ProfileTicks=new();
            var centre=s.State.Nations[0].Capital+new Point(0,18);
            if(mode=="civil")s.PopulateDrill(4000);
            if(mode=="civil")foreach(var c in s.State.Citizens.Values)c.Unit=null;
            var watch=Stopwatch.StartNew();
            s.PlaceCombatants(centre,count,other,mode);
            double setup=watch.Elapsed.TotalMilliseconds;
            var samples=new double[seconds*rules.TickRate];
            for(int t=0;t<samples.Length;t++)
            {
                var before=s.ProfileTicks.RouteSources.GetValueOrDefault("SafeDestination");
                var trunk=s.ProfileTicks.RouteSources.GetValueOrDefault("RetreatCorridor");
                var formation=s.ProfileTicks.Details.GetValueOrDefault("Combat.Formations");
                watch.Restart();
                s.Advance();
                samples[t]=watch.Elapsed.TotalMilliseconds;
                if(samples[t]<240 || seconds<=6)continue;
                var after=s.ProfileTicks.RouteSources.GetValueOrDefault("SafeDestination");
                var command=s.ProfileTicks.Details.GetValueOrDefault("Combat.Formations");
                var shared=s.ProfileTicks.RouteSources.GetValueOrDefault("RetreatCorridor");
                Console.WriteLine($"  tick {s.Tick}: {samples[t]:F1} ms, formations {command.TotalMs-formation.TotalMs:F1}, refuge {after.Requests-before.Requests} in {after.TotalMs-before.TotalMs:F1} ms, sector {shared.Requests-trunk.Requests} in {shared.TotalMs-trunk.TotalMs:F1} ms");
            }
            Array.Sort(samples);
            var combat=s.ProfileTicks.Timing().First(t=>t.Stage==TickStage.Combat);
            var battles=s.State.ActiveBattles.Values.Concat(s.State.Battles.Values).ToArray();
            int hits=battles.Sum(b=>b.Attacks);
            if(seconds>6)
            {
                int losses=battles.Sum(b=>b.First.MilitaryLosses+b.Second.MilitaryLosses);
                int breaks=battles.Sum(b=>b.First.LineBreaks+b.Second.LineBreaks);
                int routs=battles.Sum(b=>b.First.Routs+b.Second.Routs);
                Console.WriteLine($"  {battles.Length} contacts, {losses} killed, {routs} routs and {breaks} broken formations");
                ExpectField(losses>0 && battles.Any(b=>b.First.Engaged>0 && b.Second.Engaged>0),"No sustained battle recorded");
            }
            Console.WriteLine($"{mode,-8} {count,4} v {other,4}   setup {setup:F0}   avg {samples.Average():F2} p50 {samples[samples.Length/2]:F2} p95 {samples[(int)(samples.Length*.95)]:F2} max {samples[^1]:F2}   combat {combat.TotalMs/combat.Samples:F2}   routes {s.ProfileTicks.RouteRequests} strikes {hits} heap {GC.GetTotalMemory(false)>>20} MiB");
            ExpectField(hits>0,"No actual engagement");
        }
    }
}
