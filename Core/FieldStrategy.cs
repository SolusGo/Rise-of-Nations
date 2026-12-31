namespace Sovereign.Core;

public sealed partial class Simulation
{
    private delegate FieldDecision IssueOrder(Manoeuvre action,Point destination,string reason);

    private static bool MayChase(Wing? wing,Point pursuit)
    {
        if(wing==null || wing.Delegate==Delegation.Manual)return true;
        return wing.Orders.BreakRanks && wing.Station.DistanceTo(pursuit)<=Math.Min(wing.Radius,wing.Orders.Pursuit);
    }

    private bool LocalOutnumbered(Wing w,int own)
    {
        int visible=0;
        foreach(var c in _people.Around(w.Centre,18))
            if(c.Nation!=w.Nation && c.Unit!=null && (c.Position-w.Centre).LengthSquared<=18*18 &&
                LegalMark(w.Nation,c) && ++visible>own)return true;
        return false;
    }

    private Citizen? PursuitTarget(Wing w)
    {
        // A screen of closer, unbroken troops must not turn an order to
        // pursue into an unrestricted charge on those troops.
        float nearest=Math.Min(w.Orders.Pursuit,w.Radius);
        Citizen? best=null;
        foreach(var c in _people.Around(w.Station,nearest))
        {
            if(c.Field is not {Routed:true} || c.Nation==w.Nation || w.Station.DistanceTo(c.Position)>nearest ||
                !LegalMark(w.Nation,c))continue;
            if(best==null || c.Position.DistanceTo(w.Centre)<best.Position.DistanceTo(w.Centre))best=c;
        }
        return best;
    }

    private Point DefensiveGround(Wing w,Point toward)
    {
        var side=new Point(-toward.Y,toward.X);
        Point best=w.Station;
        float Score(Point p)=>Terrain.Height(p)-3*Terrain.Slope(p)-(FloodAt(p)?6:0)-p.DistanceTo(w.Station)*.2f;
        float score=Score(best);
        for(int i=-1;i<=1;i++)
        for(int j=-1;j<=1;j++)
        {
            var at=w.Station+toward*(4*i)+side*(4*j);
            if(!Terrain.Walkable(at) || BlocksMovement(w.Nation,at))continue;
            float next=Score(at);
            if(next>score+.4f && Navigation.Clear(w.Station,at,TravelBarrier(w.Nation))){score=next;best=at;}
        }
        return best;
    }

    private void MusterDefence(int nation,IEnumerable<Citizen> cluster)
    {
        int previous=FieldArmy.Sequence;
        var doctrine=State.Nations[nation].Profile?.Doctrine;
        var sorted=cluster.Where(c=>c.Field is not ({Training:>0} or {WeaponTicks:>0})).OrderByDescending(c=>c.Experience).ThenBy(c=>c.Id).ToArray();
        int keep=doctrine switch
        {
            MilitaryDoctrine.Fortress=>sorted.Length/4,
            MilitaryDoctrine.Attrition=>sorted.Length/5,
            MilitaryDoctrine.Imperial=>sorted.Length/6,
            MilitaryDoctrine.ProfessionalArmy=>sorted.Length/8,
            _=>0
        };
        if(keep<3)keep=0;
        // Retain a mix of capabilities in the front line. Drawing the last
        // citizens by ID alone can accidentally keep every archer in reserve.
        var reserve=sorted.GroupBy(ArmGroup).OrderByDescending(group=>group.Count())
            .SelectMany(group=>group.Reverse().SkipLast(1)).Take(keep).Select(c=>c.Id).ToArray();
        var line=sorted.Select(c=>c.Id).Except(reserve);
        Organise(nation,line,FieldArmy.Rules.AiGrouping,true,100);
        if(reserve.Length>0)MusterWing(nation,reserve,8,"Local reserve");

        var wings=FieldArmy.Wings.Values.Where(w=>w.Id>previous).ToArray();
        var front=wings.Where(w=>!w.Reserve && w.Number is 1 or 5 or 6).MaxBy(w=>w.Members.Count)
            ?? wings.FirstOrDefault(w=>!w.Reserve);
        var missile=wings.FirstOrDefault(w=>w.Number is 2 or 7);
        foreach(var wing in wings)
        {
            if(wing!=front && front!=null)wing.Link=front.Id;
            else if(wing!=missile && missile!=null)wing.Link=missile.Id;
            if(wing.Reserve)
            {
                wing.ReserveThreshold=doctrine==MilitaryDoctrine.Attrition?70:60;
                DelegateWing(wing,Delegation.HoldReserve);
            }
            else if(wing.Number==9 && front!=null)DelegateWing(wing,Delegation.ProtectCommander);
            else DelegateWing(wing,Delegation.Automatic);
        }
    }

    private FieldDecision ReviewReserve(Wing w,Wing? linked,IssueOrder issue)
    {
        bool Eligible(Wing other)=>other!=w && other.Nation==w.Nation && !other.Reserve &&
            other.Centre.DistanceTo(w.Station)<=w.Radius && other.Members.Count>0;
        bool Needs(Wing other)=>other.AssistanceUntil>Tick || other.StrengthPercent<w.ReserveThreshold ||
            other.Morale<45 || other.Action is Manoeuvre.Retreat or Manoeuvre.FallBack;
        Wing? support=FieldArmy.Wings.GetValueOrDefault(w.Relieving);
        if(support==null || !Eligible(support) || Tick>=w.CommittedUntil && !Needs(support))
        {
            if(linked!=null)
                support=Eligible(linked) && Needs(linked)?linked:null;
            else support=FieldArmy.Wings.Values.Where(other=>Eligible(other) && Needs(other))
                .OrderByDescending(other=>other.AssistanceUntil>Tick)
                .ThenByDescending(other=>other.Orders.Priority).ThenBy(other=>other.StrengthPercent)
                .ThenBy(other=>other.Centre.DistanceTo(w.Centre)).ThenBy(other=>other.Id).FirstOrDefault();
        }
        if(!FieldArmy.Rules.CommitReserves && w.Relieving==0)support=null;
        if(support==null)
        {
            w.Relieving=0;
            w.ReliefPost=null;
            if(w.Fire!=FireRule.Hold)SetFire(w,FireRule.Hold);
            return issue(Manoeuvre.Reserve,w.ReserveAt,"Holding reserve");
        }

        if(w.Relieving!=support.Id)
        {
            w.Relieving=support.Id;
            w.CommittedUntil=Tick+Rules.TickRate*10;
            w.ReliefPost=support.Centre;
            if(w.SavedFire is {} fire)SetFire(w,fire);
        }
        // Occupy the ground a retiring line just relinquished. Do not
        // chase the withdrawing soldiers back to their depot.
        bool retreat=support.Action is Manoeuvre.Retreat or Manoeuvre.FallBack;
        if(!retreat)w.ReliefPost=support.Centre;
        return issue(Manoeuvre.Advance,w.ReliefPost??support.Centre,
            retreat?"Replacing "+support.Name:"Relieving "+support.Name);
    }

    private FieldDecision? CoverFormation(Wing w,Wing? partner,Delegation mode,Point toward,IssueOrder issue)
    {
        bool Nearby(Wing other)=>other!=w && other.Nation==w.Nation && other.Centre.DistanceTo(w.Station)<=w.Radius;
        if(partner==null || !Nearby(partner))
            partner=FieldArmy.Wings.Values.Where(x=>Nearby(x) &&
                (mode!=Delegation.ProtectArchers || x.Number is 2 or 4 or 7) &&
                (mode!=Delegation.SupportInfantry || x.Number is 1 or 5 or 6))
                .MinBy(x=>mode==Delegation.Reinforce?x.Morale+x.StrengthPercent:x.Centre.DistanceTo(w.Centre));
        Point? ally=mode switch
        {
            Delegation.ProtectSupplies=>_people.Around(w.Station,w.Radius).Where(c=>c.Nation==w.Nation &&
                c.Health>0 && c.Embarked==0 && c.Resupply!=null && w.Station.DistanceTo(c.Position)<=w.Radius)
                .MinBy(c=>c.Position.DistanceTo(w.Centre))?.Position,
            Delegation.ProtectCommander=>State.Citizens.GetValueOrDefault(partner?.Officer??0)?.Position,
            _=>partner?.Centre
        };
        if(ally is not {} p){w.Decision="Waiting for a nearby support target";return null;}
        if(FindEnemy(w.Nation,p,20,true) is {} attacker)toward=UnitVector(attacker.Position-p);
        float offset=mode switch
        {
            Delegation.SupportInfantry=>-w.FollowDistance,
            Delegation.Reinforce=>0,
            _ when w.Plan.Shape is Formation.Square or Formation.PikeSquare or Formation.Circle=>0,
            _=>w.FollowDistance
        };
        var destination=p+toward*offset;
        if(!Terrain.Walkable(destination) || BlocksMovement(w.Nation,destination))destination=p;
        return issue(Manoeuvre.Advance,destination,mode==Delegation.ProtectSupplies?"Screening the supply train":"Covering "+partner?.Name);
    }

    private IEnumerable<FieldDecision> ApplyFieldRules(Wing w,Citizen[] ranks,Wing? linked,Citizen? enemy,float gap,Point toward,
        float ammo,float days,bool hungry,IssueOrder issue)
    {
        bool Matches(Trigger when,int n)=>when switch
        {
            Trigger.LowMorale=>w.Morale<n,
            Trigger.Exhaustion=>w.Stamina<n,
            Trigger.LowAmmo=>ammo<n,
            Trigger.Hungry=>hungry,
            Trigger.LowRations=>days<n,
            Trigger.BrokenRanks=>w.Integrity<n,
            Trigger.Contact=>gap<n,
            Trigger.AllyInTrouble=>linked?.Morale<n,
            Trigger.Cavalry=>enemy!=null && Rider(enemy),
            Trigger.Losses=>w.StrengthPercent<n,
            Trigger.AllyLosses=>linked?.StrengthPercent<n,
            Trigger.CommanderLost=>w.Succession>0 && Tick-w.Succession<Rules.TickRate*5,
            Trigger.Winter=>State.World.Seasons && CurrentSeason==Season.Winter,
            Trigger.Arrived=>ranks.All(c=>!c.Moving && !c.Field!.Routed && c.RouteFailures==0 &&
                c.Field.Post is {} post && c.Position.DistanceTo(post)<1.5f),
            Trigger.AllyRetreat=>linked?.Action is Manoeuvre.Retreat or Manoeuvre.FallBack,
            Trigger.AllyRequestsHelp=>linked?.AssistanceUntil>Tick,
            Trigger.EnemyRetreat=>enemy?.Field?.Routed==true,
            Trigger.Recovered=>w.Stamina>=n && w.Morale>=n && w.StrengthPercent>=n,
            Trigger.AreaEntered=>FindEnemy(w.Nation,w.Station,Math.Min(n,w.Radius),true)!=null,
            Trigger.Outnumbered=>LocalOutnumbered(w,ranks.Length),
            _=>false
        };

        // Ordered rules use a shared recovery window. This also prevents a
        // low-priority opposite order from undoing a successful one next pass.
        for(int i=0;i<w.Rules.Count;i++)
        {
            var order=w.Rules[i];
            if(!order.Enabled || !Matches(order.When,order.Threshold) ||
               order.And!=Trigger.None && !Matches(order.And,order.SecondThreshold))continue;
            string reason=$"Rule {i+1} · {order.When} → {order.Then}";
            FieldDecision request;
            switch(order.Then)
            {
                case Response.Retreat:request=issue(Manoeuvre.Retreat,w.ReserveAt,reason);break;
                case Response.FallBack:request=issue(Manoeuvre.FallBack,w.Centre-toward*10,reason);break;
                case Response.Hold:request=issue(Manoeuvre.Stop,w.Centre,reason);break;
                case Response.Reform:request=issue(Manoeuvre.Regroup,w.Centre,reason);break;
                case Response.Charge when enemy!=null:request=issue(Manoeuvre.Charge,enemy.Position,reason);break;
                case Response.Reinforce when linked!=null:request=issue(Manoeuvre.Advance,linked.Centre,reason);break;
                case Response.Resupply:request=issue(Manoeuvre.Resupply,w.Centre,reason);break;
                case Response.Brace when ranks.Any(c=>Pole(c)&&!Rider(c)):
                    request=issue(Manoeuvre.Stop,w.Centre,reason);
                    break;
                case Response.Volley when ranks.Any(CanShoot):SetFire(w,FireRule.Volley);request=new(null,reason);break;
                case Response.ConserveAmmo when ranks.Any(Bow):SetFire(w,FireRule.Hold);request=new(null,reason);break;
                case Response.RequestSupport:RequestRelief(w);request=new(null,reason);break;
                case Response.CloseRanks:
                    request=new(new(w.Plan with {Spacing=1.2f},w.Centre,Manoeuvre.Regroup),reason);
                    break;
                case Response.ReturnToStation:request=issue(Manoeuvre.Move,w.Station,reason);break;
                case Response.EscortAlly when linked!=null:
                    request=issue(Manoeuvre.Advance,linked.Centre+toward*w.FollowDistance,reason);
                    break;
                case Response.Counterattack when enemy!=null:request=issue(Manoeuvre.Advance,enemy.Position,reason);break;
                case Response.DefendArea:request=issue(Manoeuvre.Regroup,w.Station,reason);break;
                default:continue;
            }
            yield return request;
            if(!request.Accepted)continue;
            if(order.Then==Response.Brace)w.Brace=true;
            w.LastRule=w.Decision=reason;
            w.LastRuleTick=Tick;
            w.RuleReady=Tick+Rules.TickRate*Math.Clamp(order.Cooldown,2,120);
            if(order.Then is not (Response.RequestSupport or Response.ConserveAmmo or Response.Volley))
                w.RuleHoldUntil=w.RuleReady;
            yield break;
        }
    }
}
