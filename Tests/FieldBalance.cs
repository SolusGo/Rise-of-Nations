namespace Sovereign.Core;

public sealed partial class Simulation
{
    private enum FieldMatch { SlingWall, BowWall, Testudo, RiflePlate, Storm, Charge, Crossing }

    private readonly record struct MatchResult(int Attacks,int Replies,int Engaged,float AttackerLoss,
        float DefenderLoss,int Dead,int Broken,float MountLoss,float PeakMomentum,float ContactMomentum)
    {
        public override string ToString() =>
            $"attacks={Attacks}/{Replies} engaged={Engaged} hpLost={AttackerLoss:F0}/{DefenderLoss:F0} " +
            $"dead={Dead} broken={Broken}"+(PeakMomentum>0?$" mountHpLost={MountLoss:F0} peakMomentum={PeakMomentum:F2} contactMomentum={ContactMomentum:F2}":"");
    }

    public static void VerifyFieldBalance(Balance rules)
    {
        // Same map, same roster order, same clock. Swap national roles as well as approach
        // direction so an initiative or faction advantage cannot masquerade as a counter.
        (FieldMatch Match,int Age,int Size)[] cases=[
            (FieldMatch.SlingWall,1,6),
            (FieldMatch.BowWall,4,12),
            (FieldMatch.Testudo,8,36),
            (FieldMatch.RiflePlate,11,8),
            (FieldMatch.RiflePlate,16,24),
            (FieldMatch.Storm,5,12),
            (FieldMatch.Charge,3,4),
            (FieldMatch.Charge,8,12),
            (FieldMatch.Crossing,0,24)
        ];
        List<string> failures=[];
        int battles=0;
        Console.WriteLine("Damage and attack pairs show attacker/defender. HP losses are capped at starting health.");
        foreach(var (match,age,size) in cases)
        {
            string name=$"{match} age={(age==0?"classic":age.ToString())} {size}v{size}";
            var samples=new MatchResult[2,2];
            for(int side=0;side<2;side++)
            {
                for(int variant=0;variant<2;variant++)
                {
                    var result=RunFieldMatch(rules,match,age,size,side,variant==1);
                    samples[side,variant]=result;
                    battles++;
                    Console.WriteLine($"{name} attacker={side} {(variant==0?"control":"counter")} {result}");
                }
                var a=samples[side,0];
                var b=samples[side,1];
                void Check(bool ok,string reason){if(!ok)failures.Add($"{name} attacker={side} {reason}");}
                Check(a.Attacks>0 && a.DefenderLoss>0,"no control engagement");
                if(match is FieldMatch.Charge or FieldMatch.Crossing)
                {
                    Check(a.Replies>0 && b.Replies>0 && a.AttackerLoss>0 && b.AttackerLoss>0,
                        "no defensive contact");
                    if(match==FieldMatch.Charge)
                        Check(a.ContactMomentum>.38f && b.ContactMomentum>.38f,"riders lost the charge before impact");
                    else Check(b.Engaged>0 && b.DefenderLoss>0,"bridge assault never reached the defenders");
                }
                else if(match==FieldMatch.Storm)
                    Check(b.Attacks==0 && b.DefenderLoss==0,"storm failed to screen targets beyond effective range");
                else
                {
                    Check(a.Engaged>=size/2 && b.Engaged>=size/2,"too few soldiers fired");
                    Check(a.Replies==0 && b.Replies==0 && b.DefenderLoss>0,"invalid volley or complete immunity");
                    Check(b.DefenderLoss<a.DefenderLoss,"protection did not reduce damage");
                }
            }
            MatchResult left=samples[0,0],right=samples[1,0],leftCounter=samples[0,1],rightCounter=samples[1,1];
            float exposed=left.DefenderLoss+right.DefenderLoss;
            float protectedLoss=leftCounter.DefenderLoss+rightCounter.DefenderLoss;
            float reduction=exposed>0?1-protectedLoss/exposed:0;
            Console.WriteLine($"  {name} paired defender HP saved={reduction:P1}");
            // Broad effect bands catch inversions and near-null counters without
            // demanding identical casualties across nations, or a specific winner.
            if(match==FieldMatch.Crossing)
            {
                if(leftCounter.Engaged+rightCounter.Engaged>=left.Engaged+right.Engaged)
                    failures.Add($"{name} the bridge did not limit assault frontage");
            }
            else if(match==FieldMatch.Charge)
            {
                if(reduction<.10f || leftCounter.MountLoss+rightCounter.MountLoss<=left.MountLoss+right.MountLoss)
                    failures.Add($"{name} bracing should reduce charge damage and cost the riders more mount health");
            }
            else if(match!=FieldMatch.Storm && (reduction<.10f || reduction>.95f))
                failures.Add($"{name} protection outside the 10–95% damage reduction band");
        }
        ExpectField(failures.Count==0,string.Join(Environment.NewLine,failures));
        Console.WriteLine($"PASS {battles} simulated engagements, {cases.Length} matched comparisons in both directions");
    }

    private static MatchResult RunFieldMatch(Balance rules,FieldMatch match,int age,int size,int attacker,bool counter)
    {
        var s=New(rules,Terrain.CrossingSeed,world:new(MapSize.Large,2,
            Seasons:match==FieldMatch.Storm,Ages:age==0?null:new(age,age)));
        foreach(var n in s.State.Nations)n.Computer=false;
        bool charge=match==FieldMatch.Charge, crossing=match==FieldMatch.Crossing;
        bool ranged=!charge&&!crossing;
        UnitKind attack=charge?UnitKind.Scout:crossing?UnitKind.Infantry:
            match==FieldMatch.SlingWall?UnitKind.Slinger:UnitKind.Archer;
        UnitKind guard=charge?UnitKind.Spearman:match==FieldMatch.SlingWall?UnitKind.Militia:UnitKind.Infantry;
        Formation formation=charge?Formation.Phalanx:!counter?Formation.Line:match switch
        {
            FieldMatch.SlingWall or FieldMatch.BowWall=>Formation.ShieldWall,
            FieldMatch.Testudo=>Formation.Testudo,
            _=>Formation.Line
        };
        // Both banks are level. For the crossing pair translate the entire formation
        // from the near bank to the bridge, keeping the same heading and distance.
        Point centre=new(0,crossing&&counter?0:-23);
        float gap=match switch
        {
            FieldMatch.Charge or FieldMatch.Crossing=>18,
            FieldMatch.SlingWall=>7,
            FieldMatch.Storm=>rules.Units[UnitKind.Archer].Range*.81f,
            _=>9
        };
        Point direction=new(0,attacker==0?1:-1);
        Point from=centre-direction*(gap*.5f),to=centre+direction*(gap*.5f);
        if(match==FieldMatch.Storm && counter)
            s.State.Weather[1]=new(1,0,WeatherHazard.Storm,1,1,3,centre,1,0);
        var sides=new Citizen[2][];
        for(int owner=0;owner<2;owner++)
            sides[owner]=s.Battalion(owner,size,owner==attacker?from:to,owner==attacker?attack:guard,Math.Min(size,20));
        var attackers=sides[attacker];
        var defenders=sides[1-attacker];
        if(charge)
        {
            // TrialRanks normally spaces foot soldiers 1.3 m apart. Give mounted
            // troops their legal frontage and match each rider with one spear.
            for(int i=0;i<size;i++)
            {
                Point offset=new((i-(size-1)*.5f)*2.2f,0);
                attackers[i].Position=from+offset;
                attackers[i].Field!.Horse=100;
                defenders[i].Position=to+offset;
            }
            s.RefreshPeople();
            s.RefreshAssignments();
        }
        if(match==FieldMatch.RiflePlate)
        {
            foreach(var c in attackers)c.Kit=new(){Equipped="rifling"};
            if(counter)foreach(var c in defenders)c.Kit=new(){Equipped="plated-armour"};
            ExpectField(s.Studied(attackers[0],"rifling") && s.Studied(defenders[0],"plated-armour"),
                "Rifle/armour match started before its equipment was available");
        }
        var line=s.DeployTest(defenders,formation,Manoeuvre.Stop,to);
        line.Brace=charge && counter;
        if(ranged)foreach(var c in defenders)c.Stance=SoldierStance.Passive;
        if(charge)
        {
            s.FieldSeconds(2);
            ExpectField(defenders.All(c=>c.Field!.Braced==counter),"Spears were not set before the charge");
        }
        s.DeployTest(attackers,Formation.Line,charge?Manoeuvre.Charge:crossing?Manoeuvre.Advance:Manoeuvre.Stop,
            ranged?from:to);
        ExpectField(attackers.Concat(defenders).All(c=>c.Field!.UnderOrders),"Partially deployed balance fixture");

        var attackIds=attackers.Select(c=>c.Id).ToHashSet();
        var defenceIds=defenders.Select(c=>c.Id).ToHashSet();
        HashSet<int> engaged=[];
        int attacks=0,replies=0;
        float contactMomentum=0;
        s.Strike+=strike=>
        {
            if(attackIds.Contains(strike.Attacker) && defenceIds.Contains(strike.Defender))
            {
                ExpectField(strike.Ranged==ranged,"Unexpected attack type in "+match);
                engaged.Add(strike.Attacker);
                if(charge)contactMomentum=Math.Max(contactMomentum,s.State.Citizens[strike.Attacker].Field!.Momentum);
                attacks++;
            }
            if(defenceIds.Contains(strike.Attacker) && attackIds.Contains(strike.Defender))replies++;
        };
        float initialAttack=attackers.Sum(c=>c.Health),initialDefence=defenders.Sum(c=>c.Health);
        float peak=0;
        int seconds=crossing?8:4;
        for(int step=0;step<seconds*rules.TickRate;step++)
        {
            s.Advance();
            if(charge)foreach(var c in attackers)peak=Math.Max(peak,c.Field?.Momentum??0);
        }
        if(ranged)
            ExpectField(attackers.Sum(c=>c.ShotsUsed)==(attack==UnitKind.Slinger?0:attacks),
                "Ammunition and actual releases differ in "+match);
        var troops=attackers.Concat(defenders).ToArray();
        ExpectField(troops.All(c=>float.IsFinite(c.Health)),"Non-finite hit points in "+match);
        return new(attacks,replies,engaged.Count,
            initialAttack-attackers.Sum(c=>Math.Max(0,c.Health)),
            initialDefence-defenders.Sum(c=>Math.Max(0,c.Health)),
            troops.Count(c=>c.Health<=0),troops.Count(c=>c.Health>0 && c.Field is {Routed:true} or {Captor:>=0}),
            charge?attackers.Sum(c=>100-(c.Field?.Horse??0)):0,peak,contactMomentum);
    }
}
