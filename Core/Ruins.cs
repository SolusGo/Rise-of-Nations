namespace Sovereign.Core;

public sealed record RuinedSite(int Id, int Nation, BuildingKind Kind, Point Position, int Day,
    ArchitectureTheme Architecture, int Level, int RestoredBy = 0)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Settlement { get; init; }
}

public sealed partial class Simulation
{
    public RuinedSite? RuinAt(Point position) => State.Ruins.Values.Where(ruin => ruin.RestoredBy == 0 &&
            ruin.Position.DistanceTo(position) < Rules.Buildings[ruin.Kind].Radius)
        .MinBy(ruin => ruin.Position.DistanceTo(position));

    public string? Rebuild(int nation, int id)
    {
        if (!State.Ruins.TryGetValue(id, out var ruin) || ruin.RestoredBy != 0 || ruin.Nation != nation)
            return "This ruin cannot be rebuilt by your nation";
        if (!Place(nation, ruin.Kind, ruin.Position, out var problem))
            return problem;
        var rebuilding = At(ruin.Position)!;
        rebuilding.Architecture = ruin.Architecture;
        State.Ruins[id] = ruin with { RestoredBy = rebuilding.Id };
        Record(HistoricalEventKind.StructureImproved, nation, rebuilding.Id, Rules.Buildings[ruin.Kind].Name, ruin.Position,
            "Rebuilding a historic ruin", ruin.Id);
        return null;
    }

    private void LeaveRuins(Building site)
    {
        if (!site.Complete)
        {
            var rebuilding = State.Ruins.Values.FirstOrDefault(ruin => ruin.RestoredBy == site.Id);
            if (rebuilding is not null) State.Ruins[rebuilding.Id] = rebuilding with { RestoredBy = 0 };
            return;
        }
        if (site.Kind == BuildingKind.Road) return;
        State.Ruins[site.Id] = new RuinedSite(site.Id, site.Nation, site.Kind, site.Position, Day,
            site.Architecture ?? State.Nations[site.Nation].Profile!.Architecture, site.Level)
            { Settlement = site.Settlement };
    }
}
