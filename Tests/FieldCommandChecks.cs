namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void Decide(Wing w,Citizen[] ranks)
    {
        foreach(var _ in DecisionSteps(w,ranks)){}
    }

    public static void VerifyFieldCommand(Balance rules)
    {
        OfficerTrial(rules);
        RuleTrial(rules);
        ReliefTrial(rules);
        DoctrineTrial(rules);
        ManoeuvreTrial(rules);
        DecisionSliceTrial(rules);
        BlockedOrderTrial(rules);
        FieldCampaignTrial(rules);
        FieldAgeTrial(rules);
        FieldShapeTrial(rules);
        EscapeRoutesTrial(rules);
        StandardCensusTrial(rules);
        ProtectedSquareTrial(rules);
        CaptiveOfficerTrial(rules);
    }

    private static void BlockedOrderTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var at=s.State.Nations[0].Capital+new Point(0,13);
        var army=s.Battalion(0,120,at,UnitKind.Infantry,12);
        var line=s.DeployTest(army,Formation.Line,Manoeuvre.Stop,at);
        line.Refuge=RetreatTo.Headquarters; // These soldiers have no company.
        line.RuleReady=0;
        line.Rules.Add(new(Trigger.Recovered,Response.Retreat,0));
        line.Rules.Add(new(Trigger.Recovered,Response.CloseRanks,0));
        var delayed=Load(rules,s.Save());
        var direct=Load(rules,s.Save());
        var a=delayed.FieldArmy.Wings[line.Id];
        var b=direct.FieldArmy.Wings[line.Id];
        delayed._deadline=0;
        int yields=delayed.DecisionSteps(a,delayed.Ranks(a).ToArray()).Count();
        delayed._deadline=long.MaxValue;
        direct.Decide(b,direct.Ranks(b).ToArray());
        ExpectField(yields>=2*army.Length && a.LastRule.StartsWith("Rule 2") && a.Plan.Spacing==1.2f &&
            a.Action==Manoeuvre.Regroup && delayed.Save()==direct.Save(),
            "Blocked retreat and CloseRanks must yield both route passes in order");
        Console.WriteLine($"PASS blocked headquarters order → close ranks · {yields} yields · identical saves");

        var move=new Disposition(a.Plan,at+new Point(0,11),Manoeuvre.Move);
        foreach(var (preview,queue) in new[]{(true,false),(false,false),(false,true)})
        {
            var expected=direct.Deploy(b,move,preview,queue:queue);
            var actual=new List<TacticalSlot>();
            int frames=0;
            foreach(var _ in delayed.DeployOverFrames(a,move,actual,static ()=>true,queue,preview))
            {
                frames++;
                ExpectField(!delayed._fieldDispatch,"Dispatch flag leaked into suspended frame");
                if(!preview && frames==50)delayed.Deploy(a,move,true);
            }
            ExpectField(frames>=army.Length && actual.SequenceEqual(expected) && delayed.Save()==direct.Save(),
                "Sliced player order changed preview, dispatch or queue results");
            if(queue)ExpectField(actual.Any(t=>t.Number>0),"No follow-up was queued");
        }
        Console.WriteLine("PASS multi-frame preview, player dispatch, simultaneous cursor preview and order queue");
    }

    private static void DecisionSliceTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var at=s.State.Nations[0].Capital+new Point(0,13);
        var army=s.Battalion(0,120,at,UnitKind.Infantry,12);
        var wing=s.DeployTest(army,Formation.Line,Manoeuvre.Stop,at);
        s.Battalion(1,12,at+new Point(0,17),UnitKind.Infantry);
        s.DelegateWing(wing,Delegation.Aggressive);
        var resumed=Load(rules,s.Save());
        var continuous=Load(rules,s.Save());
        int slices=0;
        for(int tick=0;tick<rules.TickRate;tick++)
        {
            continuous.Advance();
            while(!resumed.AdvanceSlice(0))slices++;
        }
        ExpectField(slices>120 && resumed.FieldArmy.Wings[wing.Id].Action==Manoeuvre.Charge &&
            resumed.Save()==continuous.Save(),"Sliced automatic deployment diverged");
        Console.WriteLine($"PASS 120-soldier automatic charge · {slices} yields over one second · identical saves");
    }

    private static void ManoeuvreTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var at=s.State.Nations[0].Capital+new Point(0,13);
        var spears=s.Battalion(0,12,at,UnitKind.Spearman);
        var line=s.DeployTest(spears,Formation.Phalanx,Manoeuvre.Stop,at);
        var horses=s.Battalion(1,5,at+new Point(0,12),UnitKind.Scout);
        foreach(var rider in horses)rider.Field!.Horse=100;
        var cavalry=s.DeployTest(horses,Formation.Wedge,Manoeuvre.Stop,at+new Point(0,12));
        s.DelegateWing(line,Delegation.Defensive);
        s.Decide(line,spears);
        ExpectField(line.Plan.Shape==Formation.PikeSquare && line.Brace,"No pike square in response to cavalry");
        foreach(var c in spears)c.Field!.Braced=true;
        s.DelegateWing(cavalry,Delegation.Aggressive);
        s.Decide(cavalry,horses);
        ExpectField(cavalry.Action==Manoeuvre.Advance && Math.Abs(cavalry.Target.X-at.X)>4 &&
            cavalry.Decision=="Turning the spear line","Mounted officer failed to wheel past spears");
        cavalry.Orders=cavalry.Orders with {Pursuit=6};
        ExpectField(!MayChase(cavalry,at),"Unbounded personal chase");

        s=FieldTest(rules);
        var nation=s.State.Nations[0];
        nation.Profile=nation.Profile! with {Doctrine=MilitaryDoctrine.Fortress};
        var infantry=s.Battalion(0,15,at,UnitKind.Infantry);
        var archers=s.Battalion(0,5,at-new Point(0,4),UnitKind.Archer);
        s.MusterDefence(0,infantry.Concat(archers));
        var wings=s.FieldArmy.Wings.Values;
        var screen=wings.Single(w=>w.Number==1);
        var missile=wings.Single(w=>w.Number==2);
        var reserve=wings.Single(w=>w.Reserve);
        ExpectField(reserve.Members.Count==5 && missile.Members.Count==5 && reserve.Link==screen.Id &&
            reserve.Delegate==Delegation.HoldReserve && missile.Delegate==Delegation.Automatic,
            "Fortress did not keep an infantry screen, archers and linked reserve");
        var foes=s.Battalion(1,5,at+new Point(0,11),UnitKind.Infantry);
        s.DelegateWing(screen,Delegation.ProtectArchers);
        s.Decide(screen,s.Ranks(screen).ToArray());
        ExpectField(screen.Target.Y>missile.Centre.Y && screen.Target.Y<foes[0].Position.Y,
            "Infantry did not screen archers from the visible enemy");
        Console.WriteLine("PASS counter-cavalry square, mounted flank, mixed AI defence, pursuit bounds and archer screen");
    }

    private static void OfficerTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var at=s.State.Nations[0].Capital+new Point(0,14);
        var spears=s.Battalion(0,8,at,UnitKind.Spearman);
        var w=s.DeployTest(spears,Formation.Line,Manoeuvre.Stop,at);
        int commander=w.Officer;
        var temporary=spears.First(c=>c.Id!=commander);
        ExpectField(s.AssignActingOfficer(w,temporary.Id,5) && w.Officer==temporary.Id,"Temporary field appointment");
        temporary.Fatigue=98;
        ExpectField(s.SignalOrder(w,Signal.Brace)!=null,"Exhausted commander signalled brace");
        temporary.Fatigue=0;
        var far=spears.Last();
        far.Position=at+new Point(0,50);
        far.Field!.Resolve=20;
        float initial=temporary.Field!.Command;
        ExpectField(s.SignalOrder(w,Signal.Rally)==null && far.Field.Resolve==20 && temporary.Field.Command==initial,
            "Rally affected distant soldier or farmed command experience");
        var loaded=Load(rules,s.Save());
        loaded.FieldSeconds(6);
        var restored=loaded.FieldArmy.Wings[w.Id];
        ExpectField(restored.Officer==commander && restored.ActingFor==0 &&
            loaded.State.Citizens[temporary.Id].Field!.SignalsGiven==1,"Acting command failed across save");
        Console.WriteLine("PASS acting command, exhaustion, local rally, career counters and restoration");
    }

    private static void RuleTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var at=s.State.Nations[0].Capital+new Point(0,12);
        var force=s.Battalion(0,8,at,UnitKind.Spearman);
        var wing=s.DeployTest(force,Formation.Line,Manoeuvre.Stop,at);
        wing.Orders=wing.Orders with {Resume=true,Priority=90,Pursuit=12};
        wing.Rules.Add(new(Trigger.Losses,Response.FallBack,99));
        wing.Rules.Add(new(Trigger.Arrived,Response.Brace){And=Trigger.Recovered,SecondThreshold=30,Cooldown=9});
        wing.Rules.Add(new(Trigger.Arrived,Response.FallBack));
        s.FieldSeconds(4);
        ExpectField(wing.LastRule.StartsWith("Rule 2") && wing.Brace && wing.Action==Manoeuvre.Stop &&
            wing.RuleReady-wing.LastRuleTick==9*rules.TickRate,"Rule priority, combination or cooldown");
        var pattern=s.SaveArmyPattern("Rule trial",[wing])!;
        var copy=Load(rules,s.Save());
        var saved=copy.FieldArmy.Wings[wing.Id];
        ExpectField(saved.LastRule==wing.LastRule && saved.RuleHoldUntil==wing.RuleHoldUntil &&
            pattern.Wings[0].Orders.Orders==wing.Orders && pattern.Wings[0].Orders.Rules[1].And==Trigger.Recovered,
            "Rule and threshold persistence");
        s.DelegateWing(wing,Delegation.Defensive);
        s.Deploy(wing,new(wing.Plan,at+new Point(0,6),Manoeuvre.Move));
        ExpectField(wing.Delegate==Delegation.Manual && wing.ResumeMode==Delegation.Defensive,"Manual takeover");
        s.FieldSeconds(1);
        ExpectField(wing.Action==Manoeuvre.Move,"Automation interrupted movement");
        s.FieldSeconds(9);
        ExpectField(wing.Delegate==Delegation.Defensive && force.Any(c=>c.Position.Y>at.Y+4),"Resume after arrival");
        s.DelegateWing(wing,Delegation.Manual);
        ExpectField(wing.ResumeMode==Delegation.Manual,"Reclaim must cancel resume");
        Console.WriteLine("PASS compound orders, cooldown, template, direct command and optional resumption");
    }

    private static void ReliefTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var at=s.State.Nations[0].Capital+new Point(0,18);
        var first=s.DeployTest(s.Battalion(0,4,at,UnitKind.Infantry),Formation.Line,Manoeuvre.Stop,at);
        var second=s.DeployTest(s.Battalion(0,4,at+new Point(9,0),UnitKind.Infantry),Formation.Line,Manoeuvre.Stop,at+new Point(9,0));
        var reserve=s.Battalion(0,6,at-new Point(0,9),UnitKind.Archer);
        var wing=s.DeployTest(reserve,Formation.Line,Manoeuvre.Stop,at-new Point(0,9));
        second.Orders=second.Orders with {Priority=95};
        var station=at-new Point(0,8);
        s.MarkReserve(wing,station);
        s.DelegateWing(wing,Delegation.HoldReserve);
        ExpectField(wing.ReserveAt==station && wing.Fire==FireRule.Hold,"Reserve station and ammunition");
        first.Rules.Add(new(Trigger.Recovered,Response.RequestSupport,20));
        second.Rules.Add(new(Trigger.Recovered,Response.RequestSupport,20));
        s.FieldSeconds(4);
        ExpectField(wing.Relieving==second.Id && wing.Action==Manoeuvre.Advance && wing.Fire==FireRule.Free &&
            reserve.Any(c=>c.Position.Y>at.Y-7),"Reserve failed to march to priority request");
        var post=wing.ReliefPost;
        s.Deploy(second,new(second.Plan,at-new Point(0,12),Manoeuvre.FallBack));
        s.FieldSeconds(2);
        ExpectField(wing.ReliefPost==post,"A relief column chased a retiring ally");
        Console.WriteLine("PASS priority reinforcement, conservation, marked reserve and replacement post");
    }

    private static void DoctrineTrial(Balance rules)
    {
        var decisions=new HashSet<string>();
        foreach(var doctrine in Enum.GetValues<MilitaryDoctrine>())
        {
            var s=FieldTest(rules);
            var n=s.State.Nations[0];
            n.Profile=n.Profile! with {Doctrine=doctrine};
            var at=n.Capital+new Point(0,12);
            var front=s.DeployTest(s.Battalion(0,12,at,UnitKind.Infantry),Formation.Line,Manoeuvre.Stop,at);
            var opponents=s.Battalion(1,12,at+new Point(0,16),UnitKind.Infantry);
            s.DelegateWing(front,Delegation.Automatic);
            s.FieldSeconds(1);
            decisions.Add(front.Decision);
            if(doctrine==MilitaryDoctrine.Fortress)ExpectField(front.Action==Manoeuvre.Regroup,"Fortress failed to defend");
            if(doctrine==MilitaryDoctrine.Blitzkrieg)ExpectField(front.Action==Manoeuvre.Charge,"No blitz charge");
            s.DelegateWing(front,Delegation.Pursue);
            front.Orders=front.Orders with {Pursuit=8};
            opponents[0].Field!.Routed=true;
            ExpectField(s.PursuitTarget(front)==null,"Pursuit exceeded limit");
            front.Orders=front.Orders with {Pursuit=24,BreakRanks=false};
            ExpectField(s.PursuitTarget(front)==opponents[0],"Routed target selection");
            s.Decide(front,s.Ranks(front).ToArray());
            ExpectField(front.Action==Manoeuvre.Advance,"Pursuit ignored rank discipline");
        }
        ExpectField(decisions.Count>=3,"Doctrines produced indistinguishable tactical orders");
        Console.WriteLine("PASS seven doctrines, visible retreat targets, pursuit radius and cohesion permission");
    }
}
