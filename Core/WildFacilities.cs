namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static readonly string[] HuntingGear = ["Open ground","Trapper's hut","Hunter's lodge","Game processing lodge","Wildlife station"];
    private static readonly string[] FisheryGear = ["Fishing spot","Fishing hut","Fishing dock","Fishing village","Fish and shellfish beds","Advanced aquaculture"];
    private static readonly int[] GroundAges = [1,1,2,3,5,11];

    public static string? GroundFacility(WildZone z, int levels = 0)
    {
        var names = z.Role == WildRole.Hunt ? HuntingGear : FisheryGear;
        return z.Role == WildRole.Forage || z.Rank+levels >= names.Length ? null : names[z.Rank+levels];
    }

    public string? EquipGround(int nation, WildZone zone)
    {
        if (!HasFood || !FoodPlan(nation).Grounds.Contains(zone) || GroundFacility(zone,1)==null ||
            zone.BuildSeconds > 0 || zone.Suspended || zone.Protected) return "Choose active hunting or fishing grounds.";
        if (!KnowsFood(nation,GroundAges[zone.Rank+1])) return $"Requires Age {GroundAges[zone.Rank+1]}.";
        if (zone.Site is not Point place)
        {
            var group = Food.Wildlife.FirstOrDefault(g=>g.Role==zone.Role && zone.Contains(g.Position) &&
                CanTrack(nation,g) && (zone.Only==null || zone.Only==g.Species));
            if (group==null) return "Scout a suitable population in these grounds first.";
            place = group.Beach ?? group.Position;
        }
        if (VisibilityAt(nation,place)!=Sight.Visible || !Terrain.Walkable(place) || BlocksMovement(nation,place))
            return "The crew needs clear, scouted ground.";
        int wood = 8+zone.Rank*4;
        if (!CanPayNearby(nation,new() { [Resource.Wood]=wood },place))
            return $"Needs {wood} unreserved wood nearby.";
        SpendNear(nation,Resource.Wood,wood,place);
        zone.Site=place;
        zone.BuildSeconds=3+zone.Rank;
        return null;
    }

    private bool FitGround(Citizen worker, WildZone zone, float dt)
    {
        if (zone.BuildSeconds<=0 || zone.Site is not Point at) return false;
        if (!ApproachWild(worker,at,1.8f)) return true;
        worker.Activity=Activity.Building;
        zone.BuildSeconds=Math.Max(0,zone.BuildSeconds-dt);
        if (zone.BuildSeconds<=0)
        {
            zone.Rank++;
            Tell(worker.Nation,$"{GroundFacility(zone)} opened at {zone.Role} grounds #{zone.Id}.");
            Sound?.Invoke(GameCue.Construction,at,worker.Nation);
        }
        return true;
    }

    private void ConsiderGround(Nation nation)
    {
        if (!nation.Computer || Day % 5 != nation.Id % 5 || nation.Amount(Resource.Wood)<95 ||
            Population(nation.Id)<8 || nation.Administration.Paused) return;
        var plan=FoodPlan(nation.Id);
        if (!plan.Automation || !plan.Build) return;
        var zone=plan.Grounds.FirstOrDefault(z=>z.Role is WildRole.Fish or WildRole.Hunt);
        if (zone==null)
        {
            var role = State.World.SeparateShores ? WildRole.Fish : WildRole.Hunt;
            var group = WildChoice(nation.Id,nation.Capital,role);
            if (group==null) return;
            var span=new Point(19,19);
            zone=SetWildZone(nation.Id,role,group.Position-span,group.Position+span);
            zone.Quota = role == WildRole.Fish ? 18 : 3;
        }
        if (zone.Role==WildRole.Fish && zone.Rank>=4) plan.Fishing=FishMode.Aquaculture;
        EquipGround(nation.Id,zone);
    }
}
