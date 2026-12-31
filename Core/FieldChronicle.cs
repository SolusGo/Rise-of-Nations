namespace Sovereign.Core;

public sealed record LaunchRecord(int Nation,int Defender,int Soldier,Point Target,int Shots,long Tick)
{
    public Point? Contact {get;init;}
}

public sealed class BattleSupplies
{
    public float Food {get;set;}
    public int Wood {get;set;}
    public int Steel {get;set;}
    public int Tools {get;set;}
    public int Iron {get;set;}
    public float ConvoyFood {get;set;}
    public int ConvoyAmmo {get;set;}
    public int ConvoyRepairs {get;set;}
    public float DistantFood {get;set;}
    public int DistantAmmo {get;set;}
    public int DistantRepairs {get;set;}
}

public sealed class GroundReview
{
    public long Due {get;set;}
    public int? Day {get;set;}
    public int[]? Control {get;set;}
    public string? Objective {get;set;}
}
public sealed record ContactFrame(long Tick,Point First,Point Second,int LossesA,int LossesB,int RoutsA,int RoutsB,int Attacks);

public sealed partial class Simulation
{
    // A launch precedes its impact and may miss or be an area shot. Match it
    // exactly once to an engagement. Shots with no nearby battle expire.
    private void FieldShot(Citizen shooter,Point target,int shots,int defender)
    {
        var contact=Point.Lerp(shooter.Position,target,.5f);
        Engagement? b=null;
        float nearest=float.MaxValue;
        foreach(var candidate in State.ActiveBattles.Values)
        {
            if(!Related(candidate,shooter.Nation,defender,contact))continue;
            float distance=(candidate.Position-contact).LengthSquared;
            if(distance>=nearest)continue;
            b=candidate;
            nearest=distance;
        }
        if(b!=null)
        {
            (b.First.Nation==shooter.Nation?b.First:b.Second).Shots+=shots;
            return;
        }
        var list=FieldArmy.Flights;
        if(list.Count>=4096) list.RemoveRange(0,256);
        list.Add(new(shooter.Nation,defender,shooter.Id,target,shots,Tick){Contact=contact});
    }

    private bool Related(Engagement b,int nation,int defender,Point point) =>
        (b.First.Nation==nation && (defender<0 || b.Second.Nation==defender) ||
         b.Second.Nation==nation && (defender<0 || b.First.Nation==defender)) &&
        Tick-b.LastAction<=BattleGap && b.Position.DistanceTo(point)<=24;

    private bool JointSight(Engagement b,Point p)=>!HasReconnaissance ||
        VisibilityAt(b.First.Nation,p)==Sight.Visible && VisibilityAt(b.Second.Nation,p)==Sight.Visible;

    // Record the same ground at entry, close and one day later. Mask terrain
    // that either participant could not observe. Control does not prove cause.
    private int[] GroundSample(Engagement b)
    {
        var ground=new int[9];
        for(int i=0;i<ground.Length;i++)
        {
            var p=b.Position+new Point(i%3-1,i/3-1)*12;
            ground[i]=Math.Abs(p.X)<Terrain.Half && Math.Abs(p.Y)<Terrain.Half && JointSight(b,p) && Terrain.Height(p)>0
                ? Borders.OwnerAt(p) : -2;
        }
        return ground;
    }

    private void SurveyBattleGround(Engagement b,bool closing)
    {
        var ground=GroundSample(b);
        if(!closing)
        {
            b.GroundAtContact=ground;
            b.ControlAtContact=ground[4];
            var war=State.Wars.Values.FirstOrDefault(w=>w.Ended==null && w.ObjectiveSite>0 &&
                (w.Declarer==b.First.Nation && w.Defender==b.Second.Nation ||
                 w.Declarer==b.Second.Nation && w.Defender==b.First.Nation));
            var target=_sites.Around(b.Position,24).Where(s=>s.Complete && s.Health>0 &&
                (s.Nation==b.First.Nation || s.Nation==b.Second.Nation) &&
                (s.Id==war?.ObjectiveSite || s.Kind is BuildingKind.TownHall or BuildingKind.Watchtower or BuildingKind.Gate or BuildingKind.Barracks) &&
                s.Position.DistanceTo(b.Position)<=24 && JointSight(b,s.Position))
                .OrderByDescending(s=>s.Id==war?.ObjectiveSite).ThenBy(s=>s.Position.DistanceTo(b.Position)).ThenBy(s=>s.Id).FirstOrDefault();
            if(target!=null)
            {
                b.ObjectiveSite=target.Id;
                b.Objective=(target.Id==war?.ObjectiveSite?"War objective · ":"")+
                    $"{State.Nations[target.Nation].Name} · {Rules.Buildings[target.Kind].Name}";
            }
            return;
        }
        b.GroundAtClose=ground;
        b.ControlAtClose=ground[4];
        b.ObjectiveResult=CheckObjective(b);
    }

    private string? CheckObjective(Engagement b)
    {
        if(b.ObjectiveSite==0)return null;
        if(State.Buildings.TryGetValue(b.ObjectiveSite,out var site) && JointSight(b,site.Position))
            return site.Health>0?"owned by "+State.Nations[site.Nation].Name:"destroyed";
        return State.Ruins.TryGetValue(b.ObjectiveSite,out var ruin) && JointSight(b,ruin.Position)
            ? "destroyed" : "unconfirmed";
    }

    private void ReviewBattleGround()
    {
        // The FIFO is chronological, persisted across loads and capped at 64.
        // At most one nine-point survey is evaluated on a tick.
        var pending=FieldArmy.BattleSurveys;
        if(State.Battles.TryGetValue(pending[0],out var b) && b.FollowUp is {Day:null} review)
        {
            if(review.Due>Tick)return;
            review.Day=Day;
            review.Control=GroundSample(b);
            review.Objective=CheckObjective(b);
        }
        pending.RemoveAt(0);
    }

    public static string? GroundReport(Engagement battle)
    {
        return GroundChange(battle.GroundAtContact,battle.GroundAtClose);
    }

    public static string? GroundChange(int[]? before,int[]? after)
    {
        if(before is not {Length:9} || after is not {Length:9})return null;
        int seen=0,changed=0;
        for(int i=0;i<9;i++)
        {
            if(before[i]<-1 || after[i]<-1)continue;
            seen++;
            if(before[i]!=after[i])changed++;
        }
        return seen==0?null:$"Control changed at {changed} of {seen} observed points";
    }

    private Engagement? SupplyRecipient(Citizen c)
    {
        if(State.ActiveBattles.Count==0 || c.Health<=0 || c.Field is {Captor:>=0})return null;
        Engagement? match=null;
        foreach(var b in State.ActiveBattles.Values)
        {
            if(Tick-b.LastAction>BattleGap || c.Nation!=b.First.Nation && c.Nation!=b.Second.Nation ||
                b.ServiceHits?.ContainsKey(c.Id)!=true)continue;
            // A participant might be fighting two opponents simultaneously.
            // There is no evidence for splitting that delivery between them.
            if(match!=null)return null;
            match=b;
        }
        return match;
    }

    private void BattleMeal(Citizen c,float quantity)
    {
        if(quantity<=0 || SupplyRecipient(c) is not {} b)return;
        (b.First.Nation==c.Nation?b.First:b.Second).Rations+=quantity;
    }

    // Count confirmed handovers, never dispatch reservations, returns, or
    // stocks merely passing through a depot. Consumption is a separate total.
    private void BattleDelivery(Citizen soldier,Resource kind,float quantity=1,CompanySupply? carrier=null)
    {
        if(quantity<=0 || SupplyRecipient(soldier) is not {} battle)return;
        var side=battle.First.Nation==soldier.Nation?battle.First:battle.Second;
        var received=side.Supplies??=new();
        switch(kind)
        {
            case Resource.Food:received.Food+=quantity;break;
            case Resource.Wood:received.Wood++;break;
            case Resource.Steel:received.Steel++;break;
            case Resource.Iron:received.Iron++;break;
            case Resource.Tools:received.Tools++;break;
            default:return;
        }
        if(carrier==null)return;
        bool distant=State.Buildings.TryGetValue(carrier.Depot,out var depot) && depot.Position.DistanceTo(battle.Position)>24;
        if(kind==Resource.Food)
        {
            received.ConvoyFood+=quantity;
            if(distant)received.DistantFood+=quantity;
        }
        else if(kind is Resource.Wood or Resource.Steel)
        {
            received.ConvoyAmmo+=ArrowBundle;
            if(distant)received.DistantAmmo+=ArrowBundle;
        }
        else
        {
            received.ConvoyRepairs++;
            if(distant)received.DistantRepairs++;
        }
    }

    private void RecordFront(Engagement b,Point from,Point to,int attacker,bool closing=false)
    {
        if(b.Trace.Count>0 && !closing && Tick-b.Trace[^1].Tick<Rules.TickRate)return;
        // Retain both endpoints and decimate the middle of very long battles.
        if(b.Trace.Count>=64)
        {
            for(int i=1;i<=31;i++)b.Trace[i]=b.Trace[2*i];
            b.Trace.RemoveRange(32,32);
        }
        if(closing && b.Trace.Count>0)
        {
            from=b.Trace[^1].First;
            to=b.Trace[^1].Second;
            attacker=b.First.Nation;
        }
        if(b.Trace.Count>0 && b.Trace[^1].Tick==b.LastAction)b.Trace.RemoveAt(b.Trace.Count-1);
        b.Trace.Add(new(b.LastAction,attacker==b.First.Nation?from:to,attacker==b.First.Nation?to:from,
            b.First.MilitaryLosses,b.Second.MilitaryLosses,b.First.Routs,b.Second.Routs,b.Attacks));
    }

    public static string BattleVerdict(Engagement battle,BattleSide side)
    {
        if(battle.EndedDay==null)return "In progress";
        if(battle.Trace.Count==0)return "No field record";
        var enemy=battle.First==side?battle.Second:battle.First;
        static float Loss(BattleSide s)=>Math.Min(1f,(s.MilitaryLosses+s.PrisonersLost)/(float)Math.Max(1,s.Engaged));
        float own=Loss(side),other=Loss(enemy);
        if(side.Withdrawing>0 && side.Withdrawing*2>=side.Survivors && own<.5f)return "Organised withdrawal";
        if(Math.Abs(own-other)<.1f)return "Inconclusive";
        bool decisive=Math.Abs(own-other)>=.4f && Math.Min(own,other)<.25f;
        if(own>other)return decisive?"Decisive defeat":"Defeat";
        return decisive?"Decisive victory":own>=.3f?"Costly victory":"Victory";
    }
}
