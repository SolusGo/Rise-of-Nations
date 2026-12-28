namespace Sovereign.Core;

public sealed partial class Simulation
{
    // One scratch record per simulation. Queries run serially and finish before
    // any events are fired. Traversal order decides ties even after reloading.
    private sealed class HerbivoreQuery
    {
        public Point Origin;
        public Citizen? Person;
        public Building? Site;
        public WildGroup? Predator, Prey;
        public float Distance, MaxSize;
        public bool Forest;
        public int Development;
    }

    private readonly HerbivoreQuery _sense = new();

    private void SenseHerd(Point origin,WildTraits traits)
    {
        _sense.Origin=origin;
        _sense.Person=null;
        _sense.Site=null;
        _sense.Predator=null;
        _sense.Distance=64;
        Point radius=new(8,8);
        _people.AnyOver(origin-radius,origin+radius,_sense,static (c,q) =>
        {
            float d=(c.Position-q.Origin).LengthSquared;
            if (c.Health>0 && c.Embarked==0 && d<q.Distance)
            {
                q.Person=c;
                q.Distance=d;
            }
            return false;
        });
        radius=new(9,9);
        _sites.AnyOver(origin-radius,origin+radius,_sense,static (b,q) =>
        {
            if (b.Health<=0 || b.Kind==BuildingKind.Road || (b.Position-q.Origin).LengthSquared>=81) return false;
            q.Site=b;
            return true;
        });
        if (traits.Predator || _sense.Site != null) return;
        radius=new(5,5);
        _range.AnyOver(origin-radius,origin+radius,_sense,static (g,q) =>
        {
            if (g.Count<=0 || (g.Position-q.Origin).LengthSquared>25 || !g.Traits.Predator) return false;
            q.Predator=g;
            return true;
        });
    }

    private WildGroup? NearbyPrey(Point origin,WildTraits predator)
    {
        _sense.Prey=null;
        _sense.MaxSize=predator.Size*1.85f;
        _sense.Distance=float.MaxValue;
        Point radius=new(18,18);
        _range.AnyOver(origin-radius,origin+radius,_sense,static (g,q) =>
        {
            float d=(g.Position-q.Origin).LengthSquared;
            if (d<=324 && d<q.Distance && g.Count>0 && g.Role==WildRole.Hunt &&
                !g.Traits.Predator && g.Traits.Size<q.MaxSize)
            {
                q.Prey=g;
                q.Distance=d;
            }
            return false;
        });
        return _sense.Prey;
    }

    private int NearbyDevelopment(Point p,WildRegion region)
    {
        _sense.Origin=p;
        _sense.Development=0;
        _sense.Forest=region==WildRegion.Forest;
        Point radius=new(10,10);
        _sites.AnyOver(p-radius,p+radius,_sense,static (b,q) =>
        {
            if (b.Health>0 && b.Kind!=BuildingKind.Road && (b.Position-q.Origin).LengthSquared<100)
                q.Development += b.Kind==BuildingKind.LumberCamp && q.Forest ? 5 : 1;
            return false;
        });
        return _sense.Development;
    }

    private bool Sanctuary(WildGroup group)
    {
        foreach (var n in State.Nations)
        {
            if (Refuge(n.Id,group)) return true;
            foreach (var zone in FoodPlan(n.Id).Grounds)
                if (zone.Role == WildRole.Hunt && zone.Rank>=4 && !zone.Suspended && zone.Contains(group.Position))
                    return true;
        }
        return false;
    }
}
