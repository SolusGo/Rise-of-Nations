namespace Sovereign.Core;

// Isolated benchmark scenario. Uses the campaign's normal soldiers, field
// commands and tick pipeline. No campaign inventory or player profile is loaded.
public sealed partial class Simulation
{
    internal static Simulation StagedEngagement(Balance rules,int perSide)
    {
        if(perSide is <10 or >2500)throw new ArgumentOutOfRangeException(nameof(perSide));
        var s=New(rules,42,world:new(MapSize.Large,2,Spectator:true));
        foreach(var nation in s.State.Nations)nation.Computer=false;
        var centre=s.State.Nations[0].Capital+new Point(0,18);
        s.PlaceCombatants(centre,perSide,perSide,"mixed");
        return s;
    }

    private Citizen[] TrialRanks(int owner,int count,Point centre,UnitKind kind,int width)
    {
        var troops=new List<Citizen>();
        for(int i=0;troops.Count<count&&i<20000;i++)
        {
            var offset=new Point((i%width-(Math.Min(count,width)-1)*.5f)*1.3f,(owner%2==0?-1:1)*(i/width)*1.3f);
            Point p=centre+offset;
            if(!Terrain.Walkable(p)||BlocksMovement(owner,p))continue;
            var c=AddCitizen(owner,p,25);
            c.Unit=kind;c.Health=Rules.Units[kind].Health;c.Order=Order.Hold;c.Activity=Activity.Guarding;
            c.Field=new(){Facing=new(0,owner%2==0?1:-1)};
            troops.Add(c);
        }
        if(troops.Count!=count)throw new InvalidOperationException("Walkable mustering ground");
        RefreshPeople();RefreshAssignments();
        return [..troops];
    }

    private void PlaceCombatants(Point centre,int count,int other,string mode)
    {
        var s=this;
        for(int k=0;k<(mode=="multi"?4:2);k++)
        {
            bool home=k%2==0;
            Point mid=k<2?centre:s.State.Nations[2].Capital+new Point(0,18);
            var at=mid+new Point(0,home?-6:6);
            int n=home?count:other,width=Math.Max(12,(int)Math.Sqrt(n*2));
            var force=s.TrialRanks(k,n,at,UnitKind.Infantry,width);
            for(int i=0;i<n;i++)
            {
                var c=force[i];
                if(mode is "mixed" or "large" or "multi" or "civil")
                {
                    int r=(int)(i*800f/n);
                    c.Unit=r<300?UnitKind.Infantry:r<500?UnitKind.Archer:r<650?UnitKind.Spearman:r<750?UnitKind.Scout:UnitKind.Infantry;
                    if(r>=750)c.Experience=90;
                    if(r<300 && mode=="large")c.Kit=new(){Equipped="plated-armour"};
                }
                if(mode=="archers"&&home&&i>=50)c.Unit=UnitKind.Archer;
                if(mode=="levies"){if(home)c.Experience=70;else c.Unit=UnitKind.Clubman;}
                if(count==50)c.Unit=home?UnitKind.Scout:mode=="pikes"?UnitKind.Spearman:UnitKind.Infantry;
                if(c.Unit==UnitKind.Scout)c.Field!.Horse=100;
                c.Health=s.Rules.Units[c.Unit!.Value].Health;
            }
            s.Organise(k,force.Select(c=>c.Id),Muster.Elite,true,200);
            foreach(var w in s.FieldArmy.Wings.Values.Where(w=>w.Nation==k))
            {
                var plan=w.Plan with{Shape=w.Number switch{2=>Formation.Line,3=>Formation.Wedge,5=>Formation.Phalanx,
                    _=>mode=="loose"?Formation.Loose:Formation.ShieldWall},Facing=new(0,home?1:-1)};
                if(s.FormationIssue(w,plan.Shape)!=null)plan=plan with{Shape=Formation.Line};
                if(w.Number==2)s.SetFire(w,FireRule.Volley);
                if(w.Number==5)w.Brace=true;
                var act=w.Number==2||count==50&&!home?Manoeuvre.Stop:w.Number==3?Manoeuvre.Charge:Manoeuvre.Advance;
                if(mode=="large" && w.Reserve)
                {
                    w.Link=s.FieldArmy.Wings.Values.First(other=>other.Nation==k && other.Number==6).Id;
                    s.Deploy(w,new(plan,w.Centre,Manoeuvre.Stop));
                }
                else s.Deploy(w,new(plan,mid,act));
                if(mode=="multi"||mode=="large")s.DelegateWing(w,w.Reserve?Delegation.HoldReserve:Delegation.Automatic);
            }
        }
    }
}
