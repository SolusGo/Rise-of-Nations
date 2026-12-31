namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void StandardCensusTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var camp=s.State.Nations[0].Capital+new Point(0,19);
        var line=s.Battalion(0,200,camp,UnitKind.Infantry);
        s.MusterWing(0,line.Select(c=>c.Id),1,"Standards");
        var flag=line[0];
        flag.Unit=UnitKind.FlagBearer;
        flag.Position=camp;
        line[1].Position=camp+new Point(rules.Units[flag.Unit.Value].StandardRadius,0);
        s.RefreshPeople();
        void Compare()
        {
            foreach(var c in line)
                ExpectField(s.StandardNear(c)==s.StandardNear(c,s._fieldStandards),"Divergent flag radius or allegiance");
        }
        Compare();
        ExpectField(s.StandardNear(flag,s._fieldStandards)==null && s.StandardNear(line[1],s._fieldStandards)!=null,
            "Self or boundary bonus");
        flag.Field!.Captor=1;
        Compare();
        ExpectField(s.StandardNear(line[1],s._fieldStandards)==null,"Captured standard conferred morale");
        flag.Field.Captor=-1;
        flag.Health=0;
        Compare();
        Console.WriteLine("PASS standard census matches crowd scan at radius, capture and death");
    }

    private static void EscapeRoutesTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var camp=s.State.Nations[0].Capital+new Point(0,20);
        var army=s.Battalion(1,120,camp,UnitKind.Infantry,15);
        var wing=s.MusterWing(1,army.Select(c=>c.Id),1,"Long withdrawal")!;
        wing.Refuge=RetreatTo.Settlement;
        var seed=s.Save();
        var warm=Load(rules,seed);
        var cold=Load(rules,seed);
        cold.ReuseRoutes=false;
        cold.Navigation.ShareCorridors=false;
        var retreat=new Disposition(wing.Plan,camp,Manoeuvre.Retreat);
        warm.ProfileTicks=new();
        var group=warm.FieldArmy.Wings[wing.Id];
        var preview=warm.Deploy(group,retreat,true);
        var routes=warm.Deploy(group,retreat);
        var direct=cold.Deploy(cold.FieldArmy.Wings[wing.Id],retreat);
        ExpectField(routes.Count==120 && routes.All(r=>r.Accepted) && routes.SequenceEqual(preview) &&
            routes.SequenceEqual(direct) && warm.ProfileTicks.RouteHits>0,"Shared evacuation changed routes or skipped validation");
        var hall=warm.State.Buildings.Values.Single(b=>b.Nation==1&&b.Kind==BuildingKind.TownHall);
        var barrier=warm.TravelBarrier(1);
        foreach(var c in warm.Ranks(group))
        {
            var a=c.Position;
            foreach(var b in c.Path)
            {
                ExpectField(warm.Navigation.Clear(a,b,barrier),"Evacuation crosses blocked terrain");
                a=b;
            }
            ExpectField(a==warm.Entrance(hall,c.Id),"Lost personal entrance");
        }
        ExpectField(warm.Save()==cold.Save(),"Cached evacuation diverged");
        var resumed=Load(rules,warm.Save());
        warm.FieldSeconds(2);
        resumed.FieldSeconds(2);
        ExpectField(warm.Save()==resumed.Save(),"Reloaded evacuation diverged");
        Console.WriteLine("PASS 120 long withdrawals with warm and cold caches, all legs clear, exact destination, reload");
    }

    private static void FieldShapeTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var target=s.State.Nations[0].Capital+new Point(0,18);
        var troops=s.Battalion(0,24,target-new Point(0,6),UnitKind.Infantry,8);
        for(int i=0;i<troops.Length;i++)
        {
            var kind=i switch {0=>UnitKind.FlagBearer, <8=>UnitKind.Archer, <16=>UnitKind.Spearman, _=>UnitKind.Infantry};
            troops[i].Unit=kind;
            troops[i].Health=rules.Units[kind].Health;
        }
        var ids=troops.Select(c=>c.Id).ToArray();
        var wing=s.MusterWing(0,ids.Concat(ids),1,"Mixed guard")!;
        var shapes=Enum.GetValues<Formation>();
        foreach(var shape in shapes)
        {
            var plan=new FormationPlan(shape,5,1.15f,new(.6f,.8f),RankGap:.8f,Arc:135);
            var order=new Disposition(plan,target,Manoeuvre.Regroup);
            var prior=s.State.TacticalSequence;
            var preview=s.Deploy(wing,order,true);
            ExpectField(s.State.TacticalSequence==prior,$"{shape} preview issued an order");
            var actual=s.Deploy(wing,order);
            var accepted=actual.Where(slot=>slot.Accepted).ToArray();
            ExpectField(actual.Count==ids.Length && actual.Select(slot=>slot.Id).Distinct().Count()==ids.Length &&
                accepted.Length==ids.Length && actual.SequenceEqual(preview),
                $"{shape} assigned {accepted.Length}/{ids.Length} ranks or changed the preview");
            for(int i=0;i<accepted.Length;i++)
            {
                var slot=accepted[i];
                var person=s.State.Citizens[slot.Id];
                ExpectField(person.Field!.Slot==i && person.Field.Post==slot.Position &&
                    person.Destination==slot.Position && s.Terrain.Walkable(slot.Position) && !s.BlocksMovement(0,slot.Position),
                    $"{shape} lost slot {i} between assignment and navigation");
                for(int j=0;j<i;j++)
                    ExpectField(slot.Position.DistanceTo(accepted[j].Position)>=.8999f,
                        $"{shape} overlaps ranks {i} and {j}");
            }
        }
        Console.WriteLine($"PASS {shapes.Length} shapes · dense rotated mixed ranks · unique destinations, clearance and preview agreement");
    }

    private static void ProtectedSquareTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var centre=s.State.Nations[0].Capital+new Point(0,18);
        var archers=s.Battalion(0,3,centre,UnitKind.Archer,3);
        archers[1].Unit=UnitKind.FlagBearer;
        archers[1].Health=rules.Units[UnitKind.FlagBearer].Health;
        var support=s.DeployTest(archers,Formation.Line,Manoeuvre.Stop,centre);
        var outer=s.Battalion(0,16,centre-new Point(0,8),UnitKind.Infantry,4);
        var guard=s.MusterWing(0,outer.Select(c=>c.Id),1,"Square guard")!;
        s.Deploy(guard,new(new(Formation.Square,Spacing:2,Facing:new(0,1)),guard.Centre,Manoeuvre.Stop));
        guard.Link=support.Id;
        s.DelegateWing(guard,Delegation.ProtectArchers);
        s.Decide(guard,s.Ranks(guard).ToArray());
        ExpectField(guard.Action==Manoeuvre.Advance && guard.Target.DistanceTo(support.Centre)<.01f &&
            guard.Members.Count==16 && support.Members.Count==3 && !guard.Members.Intersect(support.Members).Any(),
            "Linked square did not enclose an independent support formation");
        var normals=new HashSet<Point>();
        int corners=0;
        foreach(var soldier in outer)
        {
            var f=soldier.Field!;
            var delta=f.Post!.Value-guard.Target;
            var x=Math.Abs(delta.X);
            var y=Math.Abs(delta.Y);
            ExpectField(Math.Abs(Math.Max(x,y)-4)<.02f && Dot(f.Aim,delta)>3.95f,"Square edge or facing is incorrect");
            if(x>3.95f && y>3.95f)corners++;
            normals.Add(f.Aim);
        }
        ExpectField(normals.Count==4 && corners==4,"Square does not occupy all corners and face all four directions");
        s.FieldSeconds(9);
        ExpectField(outer.All(c=>s.InWing(c)==guard && c.Field!.ShieldUp && c.Position.DistanceTo(c.Field.Post!.Value)<1.35f) &&
            archers.All(c=>s.InWing(c)==support && c.Position.DistanceTo(guard.Target)<2),
            $"Square failed to settle around protected archers and standard: {guard.Integrity:0}% integrity");
        Console.WriteLine("PASS linked hollow square · four occupied corners and outward shield arcs · archers and standard inside");
    }

    private static void CaptiveOfficerTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var point=s.State.Nations[0].Capital+new Point(0,18);
        var home=s.Battalion(0,5,point,UnitKind.Infantry,5);
        var away=s.Battalion(1,5,point+new Point(0,2.6f),UnitKind.Infantry,5);
        foreach(var c in home.Concat(away))c.Stance=SoldierStance.Passive;
        var company=s.FormCompany(0,home.Select(c=>c.Id),"Home guard")!;
        var opponents=s.FormCompany(1,away.Select(c=>c.Id),"Visiting guard")!;
        var defenders=s.DeployTest(home,Formation.Line,Manoeuvre.Stop,point);
        s.DeployTest(away,Formation.Line,Manoeuvre.Stop,away[2].Position);
        var officer=s.State.Citizens[defenders.Officer];
        var deputy=home.Last(c=>c!=officer);
        var rival=away[2];
        defenders.Deputy=deputy.Id;
        defenders.RuleReady=0;
        defenders.Refuge=RetreatTo.Settlement;
        defenders.Rules.Add(new(Trigger.CommanderLost,Response.Retreat));
        var population=(s.Population(0),s.Population(1));
        officer.Experience=36;
        officer.EquipmentWear=23;
        var rank=s.Rank(officer);
        var name=officer.PersonalName;
        // Immobilised routed soldiers are within reach of opposing guards.
        // The normal review pass determines surrender and succession.
        foreach(var c in new[]{officer,rival})
        {
            c.Field!.Routed=true;
            c.Field.Resolve=3;
        }
        s.FieldSeconds(1);
        ExpectField(officer.Field!.Captor==1 && rival.Field!.Captor==0 &&
            !FieldFit(officer,0) && !FieldFit(rival,1) && s.InWing(officer)==null && s.InWing(rival)==null &&
            !s.TacticalOrder(0,[officer.Id],Tactic.Move,point,new()).Single().Accepted,
            "Surrendered personnel remained available for active service");
        ExpectField(defenders.Officer==deputy.Id && defenders.Succession>0 && defenders.LastRule.StartsWith("Rule 1") &&
            defenders.Action==Manoeuvre.Retreat && s.Ranks(defenders).All(c=>c.Tactics?.Action==Tactic.Retreat && c.Moving),
            $"Deputy failed to order withdrawal after capture: {defenders.Decision}");
        ExpectField(!s.ReleaseCaptive(0,officer.Id,true) && officer.Field!.Captor==1 && rival.Field!.Captor==0,
            "A non-captor ordered an exchange");
        var loaded=Load(rules,s.Save());
        var a=loaded.State.Citizens[officer.Id];
        var b=loaded.State.Citizens[rival.Id];
        ExpectField(a.Field!.Captor==1 && b.Field!.Captor==0 && loaded.ReleaseCaptive(1,a.Id,true) &&
            !loaded.ReleaseCaptive(1,a.Id,true) && a.Field.Captor<0 && b.Field.Captor<0 && a.Field.Routed && b.Field.Routed,
            "Custody or one-time exchange did not survive reload");
        ExpectField(a.PersonalName==name && a.Nation==0 && b.Nation==1 && a.Company==company.Id && b.Company==opponents.Id &&
            loaded.State.Companies[a.Company].Members.Count(id=>id==a.Id)==1 &&
            loaded.State.Companies[b.Company].Members.Count(id=>id==b.Id)==1 &&
            loaded.Rank(a)==rank && a.EquipmentWear==23 && a.Health==officer.Health &&
            population==(loaded.Population(0),loaded.Population(1)) &&
            !loaded.TacticalOrder(0,[a.Id],Tactic.AttackMove,point,new()).Single().Accepted,
            "Exchange lost identity, rank, equipment, health, recovery or population accounting");
        loaded.FieldSeconds(10);
        var hall=loaded.State.Nations[0].Capital;
        ExpectField(!a.Field!.Routed && a.Position.DistanceTo(hall)<9 &&
            loaded.Ranks(loaded.FieldArmy.Wings[defenders.Id]).All(c=>c.Position.DistanceTo(hall)<9),
            "Released officer and withdrawing soldiers failed to reach safety and recover");
        Console.WriteLine("PASS real surrender · deputy succession and retreat · custody through reload · exchange and recovery");
    }
}
