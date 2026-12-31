namespace Sovereign.Core;

public sealed record ArmyPattern(string Name, MusterPattern[] Wings);
public sealed record MusterPattern(FieldTemplate Orders, Point Offset, int Partner, Dictionary<int,int> Roles,
    Bearing Bearing, float Radius, float Follow, int Threshold, RetreatTo Refuge, bool RulesEnabled, bool Melee);

public sealed partial class Simulation
{
    // Templates contain requirements and relative deployment positions,
    // never live citizen IDs, current orders or free equipment.
    private static int ServiceRole(Citizen c) => (int)c.Unit!.Value*16+ArmGroup(c);

    public ArmyPattern? SaveArmyPattern(string name,IEnumerable<Wing> selection)
    {
        name=name.Trim();
        var wings=selection.Where(w=>w.Nation==0 && FieldArmy.Wings.GetValueOrDefault(w.Id)==w)
            .Distinct().OrderBy(w=>w.Id).ToArray();
        if(wings.Length==0 || name.Length is 0 or >30)return null;
        Point Goal(Wing w)=>FieldArmy.Deployment.GetValueOrDefault(w.Id)?.Target??w.Centre;
        var centre = new Point(wings.Average(w=>Goal(w).X),wings.Average(w=>Goal(w).Y));
        var groups=wings.Select(w=>new MusterPattern(
            w.Template() with {Plan=FieldArmy.Deployment.GetValueOrDefault(w.Id)?.Plan??w.Plan},
            Goal(w)-centre, Array.FindIndex(wings,x=>x.Id==w.Link),
            Ranks(w).GroupBy(ServiceRole).ToDictionary(group=>group.Key,group=>group.Count()),
            w.Bearing,w.Radius,w.FollowDistance,w.ReserveThreshold,w.Refuge,w.RulesEnabled,w.Melee)).ToArray();
        var army=new ArmyPattern(name,groups);
        FieldArmy.Patterns.RemoveAll(t=>t.Name==name);
        FieldArmy.Patterns.Add(army);
        return army;
    }

    // Build a proposal first. Only the player's explicit acceptance calls StageArmyPattern.
    public ArmyPattern? AvailablePattern(ArmyPattern original,IEnumerable<int> ids)
    {
        var available=ids.Distinct().Select(id=>State.Citizens.GetValueOrDefault(id)).OfType<Citizen>()
            .Where(c=>FieldFit(c,0) && InWing(c)?.Locked!=true && c.Field?.Routed!=true)
            .GroupBy(ServiceRole).ToDictionary(g=>g.Key,g=>g.Count());
        var picked=new List<MusterPattern>();
        var indices=new Dictionary<int,int>();
        for(int i=0;i<original.Wings.Length;i++)
        {
            var group=original.Wings[i];
            var roles=new Dictionary<int,int>();
            foreach(var (role,need) in group.Roles)
            {
                int take=Math.Min(need,available.GetValueOrDefault(role));
                if(take<=0)continue;
                roles.Add(role,take); available[role]-=take;
            }
            if(roles.Count==0)continue;
            indices[i]=picked.Count;
            picked.Add(group with {Roles=roles});
        }
        if(picked.Count==0)return null;
        return new(original.Name,picked.Select(p=>p with{Partner=indices.GetValueOrDefault(p.Partner,-1)}).ToArray());
    }

    public string? StageArmyPattern(ArmyPattern army,IEnumerable<int> selection,Point anchor,bool apply)
    {
        var pools=selection.Distinct().Select(id=>State.Citizens.GetValueOrDefault(id)).OfType<Citizen>()
            .Where(c=>FieldFit(c,0) && InWing(c)?.Locked!=true && c.Field?.Routed!=true)
            .OrderBy(c=>c.Id).GroupBy(ServiceRole).ToDictionary(g=>g.Key,g=>new Queue<int>(g.Select(c=>c.Id)));
        var roster=new List<int[]>();
        foreach(var pattern in army.Wings)
        {
            var group=new List<int>();
            foreach(var (role,count) in pattern.Roles)
            {
                if(!pools.TryGetValue(role,out var pool)||pool.Count<count)
                    return $"{pattern.Orders.Name} needs {count-(pool?.Count??0)} more unlocked {(UnitKind)(role/16)} · {Corps[role%16]}";
                for(int i=0;i<count;i++)group.Add(pool.Dequeue());
            }
            if(group.Count==0 || !Terrain.Walkable(anchor+pattern.Offset))
                return $"Check deployment ground for {pattern.Orders.Name}";
            var issue=pattern.Orders.Plan.Shape switch
            {
                Formation.Testudo or Formation.PikeSquare when HasAges && CurrentAge(0)<4 => "Requires the Iron Age",
                Formation.PikeSquare or Formation.Phalanx when !group.Any(id=>Pole(State.Citizens[id]))=>"Needs spears",
                Formation.ShieldWall or Formation.Testudo when !group.Any(id=>Shield(State.Citizens[id]))=>"Needs shields",
                _=>null
            };
            if(issue!=null)return $"{pattern.Orders.Name} · {issue}";
            roster.Add(group.ToArray());
        }
        if(!apply)return null;
        var created=new List<Wing>();
        for(int i=0;i<roster.Count;i++)
        {
            var pattern=army.Wings[i];
            var t=pattern.Orders;
            var w=MusterWing(0,roster[i],t.Number,t.Name)!;
            w.Plan=t.Plan;
            w.Colour=t.Colour;
            w.Icon=t.Icon;
            w.Brace=t.Brace;
            w.Reserve=t.Reserve;
            w.Rules=[..t.Rules];
            w.Orders=t.Orders??new();
            w.RulesEnabled=pattern.RulesEnabled;
            w.Radius=pattern.Radius;
            w.FollowDistance=pattern.Follow;
            w.Refuge=pattern.Refuge;
            w.ReserveThreshold=pattern.Threshold;
            w.Bearing=pattern.Bearing;
            SetFire(w,t.Fire);
            w.Melee=pattern.Melee;
            FieldArmy.Deployment[w.Id]=new(t.Plan,anchor+pattern.Offset,Manoeuvre.Regroup){AfterDeployment=t.Officer};
            created.Add(w);
        }
        for(int i=0;i<created.Count;i++)
        {
            int link=army.Wings[i].Partner;
            if((uint)link<created.Count && link!=i)created[i].Link=created[link].Id;
        }
        return null;
    }
}
