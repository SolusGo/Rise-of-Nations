namespace Sovereign.Core;

public sealed partial class Simulation
{
    public static void VerifyFieldSoak(Balance rules,int days)
    {
        if(days<7 || days>360)throw new ArgumentOutOfRangeException(nameof(days));
        FieldConditionsTrial(rules);
        ReliefHandoffTrial(rules);
        var doctrines=Enum.GetValues<MilitaryDoctrine>();
        int reinforcements=0;
        for(int index=0;index<doctrines.Length;index+=2)
            reinforcements+=AutonomousFront(rules,42+index,days,doctrines[index],doctrines[(index+1)%doctrines.Length]);
        ExpectField(reinforcements>0,"No reserves committed during any war");
    }

    private static void ReliefHandoffTrial(Balance rules)
    {
        var s=FieldTest(rules);
        var n=s.State.Nations[0];
        n.Computer=true;
        n.Profile=n.Profile! with {Doctrine=MilitaryDoctrine.Fortress};
        var at=n.Capital+new Point(0,18);
        var line=s.Battalion(0,16,at,UnitKind.Infantry);
        var archers=s.Battalion(0,6,at-new Point(0,3),UnitKind.Archer);
        foreach(var c in archers)c.ShotsUsed=Quiver;
        var standard=s.Battalion(0,2,at-new Point(0,5),UnitKind.FlagBearer);
        var scouts=s.Battalion(1,1,at+new Point(0,15),UnitKind.Infantry);
        scouts[0].Stance=SoldierStance.Passive;
        s.MusterDefence(0,line.Concat(archers).Concat(standard));
        var home=s.FieldArmy.Wings.Values.Where(w=>w.Nation==0).ToArray();
        var front=home.Single(w=>w.Number==1);
        var guard=home.Single(w=>w.Reserve);
        var missiles=home.Single(w=>w.Number==2);
        s.RequestRelief(front);
        var noRelief=Load(rules,s.Save());
        noRelief.FieldArmy.Rules.CommitReserves=false;
        noRelief.FieldSeconds(1);
        s.FieldSeconds(1);
        ExpectField(guard.Relieving==front.Id && noRelief.FieldArmy.Wings[guard.Id].Relieving==0 &&
            missiles.Action==Manoeuvre.Resupply && archers.Any(c=>c.Moving),
            $"Reserve policy or automatic resupply: {guard.Decision} / {missiles.Decision}");
        scouts[0].Health=0;
        s.FieldSeconds(18);
        var blocked=home.Where(w=>w.Delegate!=Delegation.Manual).ToArray();
        ExpectField(blocked.Length==0 && archers.All(c=>Arrows(c)>0),
            $"No contact but strategic planner still excluded {string.Join(", ",blocked.Select(w=>$"{w.Name}/{w.Delegate}/{w.Action}"))}; quivers {archers.Sum(Arrows)}");
        Console.WriteLine("PASS autonomous reserve policy and ammunition pickup · strategic handoff after contact");
    }

    private static void FieldConditionsTrial(Balance rules)
    {
        var s=New(rules,42,world:new(MapSize.Large,2,Seasons:true,LocalStores:true));
        foreach(var n in s.State.Nations)n.Computer=false;
        var at=s.State.Nations[0].Capital+new Point(0,16);
        var bow=s.Battalion(0,1,at,UnitKind.Archer)[0];
        var guard=s.DeployTest([bow],Formation.Line,Manoeuvre.Stop,at);
        var open=Enumerable.Range(0,16).Select(i=>at+new Point(i,0)).First(p=>!s.FieldForest(p));
        var grove=s.Terrain.Deposits.First(d=>d.Kind==DepositKind.Forest && s.Terrain.Walkable(d.Position));
        bow.Position=open;
        var range=s.AttackRange(bow);
        var pace=s.FieldPace(bow,bow.Field!)/(1-Math.Clamp(s.Terrain.Slope(open),0,.6f)*.38f);
        bow.Position=grove.Position;
        ExpectField(s.AttackRange(bow)<range && s.FieldPace(bow,bow.Field!)/(1-Math.Clamp(s.Terrain.Slope(bow.Position),0,.6f)*.38f)<pace,
            "Woodland failed to reduce range or walking pace");
        bow.Position=open;
        s.RefreshPeople();
        s.Deploy(guard,new(guard.Plan,open,Manoeuvre.Stop));
        var enemy=open+new Point(0,range*.87f);
        var target=s.Battalion(1,1,enemy,UnitKind.Infantry)[0];
        target.Stance=SoldierStance.Passive;
        s.DeployTest([target],Formation.Line,Manoeuvre.Stop,enemy);
        var winter=Load(rules,s.Save());
        winter.State.Tick=(long)(18*rules.TickRate*rules.SecondsPerDay);
        var archer=winter.State.Citizens[bow.Id];
        ExpectField(winter.CurrentSeason==Season.Winter && winter.AttackRange(archer)<range &&
            winter.BaseTravelSpeed(archer)<s.BaseTravelSpeed(bow),"Winter did not affect range and pace");
        var clear=Load(rules,s.Save());
        s.State.Weather[1]=new(1,0,WeatherHazard.Storm,1,1,3,open,1,0);
        var prepared=Load(rules,s.Save());
        prepared.State.Weather[1]=prepared.State.Weather[1] with {Prepared=true};
        s.FieldSeconds(3);
        clear.FieldSeconds(3);
        prepared.FieldSeconds(3);
        ExpectField(bow.ShotsUsed==0 && clear.State.Citizens[bow.Id].ShotsUsed>0 && prepared.State.Citizens[bow.Id].ShotsUsed>0,
            "Storm exposure and preparation did not alter actual shooting");
        var hungry=New(rules,42,world:new(MapSize.Large,2,LocalStores:true));
        foreach(var n in hungry.State.Nations)n.Computer=false;
        var man=hungry.Battalion(0,1,at,UnitKind.Infantry)[0];
        hungry.DeployTest([man],Formation.Line,Manoeuvre.Stop,at);
        var fed=Load(rules,hungry.Save());
        var peer=fed.State.Citizens[man.Id];
        peer.Rations=fed.PackTarget(peer);
        hungry.FieldSeconds((int)rules.SecondsPerDay*4);
        fed.FieldSeconds((int)rules.SecondsPerDay*4);
        ExpectField(hungry.Readiness(man)==SupplyCondition.Critical && peer.ShortMeals==0 &&
            hungry.BaseTravelSpeed(man)<fed.BaseTravelSpeed(peer) && hungry.Morale(man)<fed.Morale(peer) &&
            hungry.Discipline(man)<fed.Discipline(peer),"Four missed meals failed to weaken speed, morale and discipline");
        Console.WriteLine("PASS woodland, winter, prepared and unprepared storm firing thresholds, four-day provisioning comparison");
    }

    private static int AutonomousFront(Balance rules,int seed,int days,MilitaryDoctrine home,MilitaryDoctrine away)
    {
        var s=New(rules,seed,world:new(MapSize.Standard,3,LocalStores:true,Diplomacy:true,
            HostileStart:true,Seasons:true,Ages:new(4,8,Cost:.25f)),allComputer:true);
        var point=s.State.Nations[0].Capital+new Point(0,16);
        var initial=s.State.Nations[2].Research.Completed.Count;
        var fighting=new HashSet<int>();
        var reinforcements=new HashSet<int>();
        var rearming=new HashSet<int>();
        var routed=new HashSet<int>();
        var shortages=new HashSet<int>();
        var seasons=new HashSet<Season>();
        var decisions=new HashSet<string>();
        int shots=0,contact=0,fieldDays=0,productive=0,crisis=0,checks=0;
        foreach(int n in new[]{0,1})
        {
            var owner=s.State.Nations[n];
            owner.Profile=owner.Profile! with {Doctrine=n==0?home:away};
            var post=point+new Point(0,n==0?-4:4);
            var force=s.Battalion(n,24,post,UnitKind.Infantry,8);
            for(int i=0;i<force.Length;i++)
            {
                var c=force[i];
                c.Unit=i<8?UnitKind.Infantry:i<16?UnitKind.Spearman:UnitKind.Archer;
                c.Health=rules.Units[c.Unit.Value].Health;
                c.Rations=s.PackTarget(c);
            }
            // Starting order of battle only. All movements, casualties,
            // withdrawals, relief and further recruitment are autonomous.
            s.MusterDefence(n,force);
        }
        ExpectField(s.MayFight(0,1),"Missing hostile opening");
        s.Strike+=hit=>{
            if(hit.Defender==0 || hit.Attacker==0)return;
            fighting.Add(hit.Nation);
            contact++;
            if(hit.Ranged)shots++;
        };
        var step=(int)(rules.TickRate*rules.SecondsPerDay);
        Simulation? replay=null;
        int checkpoint=0;
        for(int t=1;t<=days*step;t++)
        {
            s.Advance();
            if(replay!=null)
            {
                if(t%17==0)while(!replay.AdvanceSlice(0)){}
                else replay.Advance();
                if(t==checkpoint)
                {
                    ExpectField(s.Save()==replay.Save(),$"Replay diverged at {home}/{away}, day {s.Day}, tick {t}");
                    replay=null;
                    checks++;
                }
            }
            if(t==rules.TickRate*4+1 || t==days/2*step+1 || t==(days-1)*step)
            {
                replay=Load(rules,s.Save());
                checkpoint=Math.Min(days*step,t+step);
            }
            if(t%rules.TickRate!=0)continue;
            seasons.Add(s.CurrentSeason);
            var roster=new HashSet<int>();
            foreach(var wing in s.FieldArmy.Wings.Values)
            {
                // Casualties are removed after combat and retired from the
                // roster at the next muster. Check every live assignment.
                ExpectField(wing.Members.All(roster.Add) && wing.Members.All(id=>!s.State.Citizens.TryGetValue(id,out var man) ||
                    !FieldFit(man,wing.Nation) || man.Field?.Wing==wing.Id),
                    $"Duplicate or missing wing members at {home}/{away}, tick {t}");
                if(wing.Relieving!=0 && wing.Action==Manoeuvre.Advance)reinforcements.Add(wing.Id);
                if(wing.Action==Manoeuvre.Resupply)rearming.Add(wing.Id);
                if(wing.Decision.Length>0)decisions.Add(wing.Decision);
            }
            foreach(var c in s.State.Citizens.Values)
            {
                if(c.Unit==null)continue;
                if(c.Field?.Routed==true)routed.Add(c.Id);
                if(s.Readiness(c)>=SupplyCondition.Weakened)shortages.Add(c.Id);
                ExpectField(c.Rations>=-.001f && c.ShotsUsed is >=0 and <=Quiver && float.IsFinite(c.Position.Length) &&
                    (c.Field==null || float.IsFinite(c.Field.Resolve)),"Broken service state");
            }
            if(t%step!=0)continue;
            if(s.MayFight(0,1))fieldDays++;
            if(s.State.Nations[2].Production[(int)Resource.Food]>0)productive++;
            if(s.State.Nations.Take(2).Any(n=>n.MealCoverage<.99f))crisis++;
        }
        int idle=s.FieldArmy.Wings.Values.Count(w=>w.Delegate!=Delegation.Manual && s.Tick-w.LastContact>rules.TickRate*20 &&
            s.FieldEnemy(w,w.Radius)==null);
        int discoveries=s.State.Nations[2].Research.Completed.Count-initial;
        Console.WriteLine($"{home} vs {away} seed={seed} days={days} hostile={fieldDays} strikes={contact} missiles={shots} decisions={decisions.Count} reserveWings={reinforcements.Count} resupplyWings={rearming.Count} routs={routed.Count} shortages={shortages.Count} crisisDays={crisis} civilianHarvestDays={productive} discoveries={discoveries} seasons={seasons.Count} replays={checks} stale={idle}");
        foreach(var w in s.FieldArmy.Wings.Values.Where(w=>w.Delegate!=Delegation.Manual && s.Tick-w.LastContact>rules.TickRate*20 &&
            s.FieldEnemy(w,w.Radius)==null))
            Console.WriteLine($"  #{w.Id} {w.Delegate} {w.Action} {w.Decision} last={w.LastContact} strength={w.StrengthPercent} moving={s.Ranks(w).Count(c=>c.Moving)}");
        ExpectField(fighting.Contains(0) && fighting.Contains(1) && shots>0 && decisions.Count>1 && checks==3 &&
            productive>0 && discoveries>0 && seasons.Count==(days>=18?4:1+days/6),
            $"Autonomous war lacked contact, progression or replay evidence ({home} vs {away})");
        return reinforcements.Count;
    }
}
