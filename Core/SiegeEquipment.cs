namespace Sovereign.Core;

public sealed partial class Simulation
{
    public const int RamLife = 12;
    private static readonly Dictionary<Resource, float> RamCost = new()
    {
        [Resource.Wood] = 24, [Resource.Iron] = 4
    };

    public string? EquipRam(int nation, IEnumerable<int> soldiers)
    {
        if(HasAges&&!State.Nations[nation].Research.Completed.Contains("siege-carpentry"))return "Study Siege carpentry to assemble a ram.";
        var infantry = soldiers.Distinct().Select(id => State.Citizens.GetValueOrDefault(id)).OfType<Citizen>()
            .Where(c => c.Nation == nation && c.Unit == UnitKind.Infantry && c.Health > 0 && c.Embarked == 0)
            .OrderBy(c => c.Id).ToArray();
        if (infantry.Length < 2) return "Bring two infantry to a completed barracks.";
        if (infantry.Any(c => c.RamBlows > 0)) return "These troops already carry a ram.";
        bool present = false;
        foreach (var barracks in State.Buildings.Values.Where(b => b.Nation == nation && b.Kind == BuildingKind.Barracks &&
                     b.Complete && b.Health > 0).OrderBy(b => b.Id))
        {
            Point door = BuildingEntrance(barracks);
            var pair = infantry.Where(c => c.Position.DistanceTo(door) <= 7 &&
                Navigation.Clear(c.Position, door, TravelBarrier(nation))).Take(2).ToArray();
            if (pair.Length != 2) continue;
            present = true;
            if (!CanPayNearby(nation, RamCost, door)) continue;
            foreach (var (resource, amount) in RamCost) SpendNear(nation, resource, amount, door);
            var carrier = pair[0];
            carrier.RamBlows = RamLife;
            Record(HistoricalEventKind.MilitaryService, nation, carrier.Id, carrier.PersonalName,
                carrier.Position, "Issued a battering ram", barracks.Id);
            return null;
        }
        return present ? "Bring 24 wood and 4 iron to stores near the barracks." :
            "Gather two infantry within 7 m of the same barracks entrance.";
    }

    public bool RamSupported(Citizen soldier) => soldier.RamBlows > 0 && soldier.Unit == UnitKind.Infantry &&
        soldier.Embarked == 0 && soldier.Health > 0 &&
        _people.Around(soldier.Position, 4).Any(other => other.Id != soldier.Id && other.Nation == soldier.Nation &&
            other.Unit == UnitKind.Infantry && other.RamBlows == 0 && other.Health > 0 && other.Embarked == 0 &&
            other.Stance != SoldierStance.Passive && other.Position.DistanceTo(soldier.Position) <= 4 &&
            Navigation.Clear(soldier.Position, other.Position, TravelBarrier(soldier.Nation)));

    private void RamImpact(Citizen soldier, Building fortification)
    {
        soldier.RamBlows--;
        if (fortification.Health <= 0)
            Record(HistoricalEventKind.MilitaryService, soldier.Nation, soldier.Id, soldier.PersonalName,
                fortification.Position, $"Breached {Rules.Buildings[fortification.Kind].Name} with a battering ram", fortification.Id);
        if (soldier.RamBlows == 0)
            Record(HistoricalEventKind.MilitaryService, soldier.Nation, soldier.Id, soldier.PersonalName,
                soldier.Position, "Battering ram broke", fortification.Id);
    }

    // Prefer the side the attacker is already on. A connected wall may
    // prevent a path to the exact gate centre even when the gate is in reach.
    private Point BreachApproach(int nation, Point start, Point wall, float radius)
    {
        Point delta = start - wall;
        float bearing = MathF.Atan2(delta.Y, delta.X);
        for (int i = 0; i < 13; i++)
        {
            float offset = ((i + 1) / 2) * (i % 2 == 0 ? -.24f : .24f);
            Point edge = wall + Point.Polar(bearing + offset, radius);
            if (!Terrain.Walkable(edge) || BlocksMovement(nation, edge) || !ShotClear(edge, wall)) continue;
            if (!StructureScreens(nation, edge, Point.Lerp(wall, edge, 1.05f / radius))) return edge;
        }
        return AccessiblePoint(nation, wall, 3, start);
    }

    private static float AssaultPriority(Building site) => site.Kind switch
    {
        BuildingKind.Road => 30,
        BuildingKind.Gate => -3,
        BuildingKind.Watchtower or BuildingKind.Barracks => -2,
        BuildingKind.Wall => 1,
        _ => 0
    };
}
