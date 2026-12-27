namespace Sovereign.Core;

// A ruin retains its provenance, never the lost inventory or active work.
public sealed record SiteHeritage(int Built, int Installed, int Founder, int Renovated, bool Protected,
    string Exhibit, string Subject, int Patron, int Frame, int Pavement)
{
    public static SiteHeritage? From(DesignHistory? d) => d is null ? null :
        new(d.Built, d.Installed, d.Founder, d.Renovated, d.Protected, d.Exhibit, d.Subject, d.Patron, d.Frame, d.Pavement);

    public DesignHistory Restore() => new()
    {
        Built = Built, Installed = Installed, Founder = Founder, Renovated = Renovated, Protected = Protected,
        Exhibit = Exhibit, Subject = Subject, Patron = Patron, Frame = Frame, Pavement = Pavement
    };
}

public sealed record RuinedSite(int Id, int Nation, BuildingKind Kind, Point Position, int Day,
    ArchitectureTheme Architecture, int Level, int RestoredBy = 0)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Settlement { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SiteHeritage? Heritage { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Scorched { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float Salvaged { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int ClearedDay { get; init; }
}

public sealed partial class Simulation
{
    public RuinedSite? RuinAt(Point position)
    {
        RuinedSite? closest = null;
        float best = float.PositiveInfinity;
        foreach (var ruin in State.Ruins.Values)
        {
            if (ruin.RestoredBy != 0 || ruin.ClearedDay != 0) continue;
            float distance = ruin.Position.DistanceTo(position);
            if (distance >= best || distance >= Rules.Buildings[ruin.Kind].Radius || At(ruin.Position) is not null) continue;
            closest = ruin;
            best = distance;
        }
        return closest;
    }

    private static readonly Resource[] ReclaimedMaterials = [Resource.Wood, Resource.Stone, Resource.Iron];

    // A single cursor over the original construction materials makes every
    // pickup finite even if several crews work the same rubble on one tick.
    public IEnumerable<(Resource Material, float Amount)> SalvageRemaining(RuinedSite ruin)
    {
        if (ruin.ClearedDay != 0 || ruin.RestoredBy != 0 || WorldWonder(ruin.Kind)) yield break;
        float taken = ruin.Salvaged;
        foreach (var material in ReclaimedMaterials)
        {
            float quota = MathF.Floor(Rules.Buildings[ruin.Kind].Cost.GetValueOrDefault(material) * .25f);
            float remaining = quota - taken;
            taken = Math.Max(0, taken - quota);
            if (remaining > .0001f) yield return (material, remaining);
        }
    }

    private GatherSource? SalvageSource(int nation, int id)
    {
        if (!State.Ruins.TryGetValue(id, out var ruin) || ruin.Nation != nation || At(ruin.Position) is not null) return null;
        var next = SalvageRemaining(ruin).FirstOrDefault();
        return next.Amount > 0 ? new GatherSource(next.Material, ruin.Position, Rules.Buildings[ruin.Kind].Radius)
            { Ruin = id } : null;
    }

    private float LoadSalvage(Citizen worker, GatherSource source, float capacity)
    {
        var ruin = State.Ruins[source.Ruin];
        float amount = Math.Min(capacity, SalvageRemaining(ruin).First().Amount);
        ruin = ruin with { Salvaged = ruin.Salvaged + amount };
        if (!SalvageRemaining(ruin).Any())
        {
            ruin = ruin with { ClearedDay = Day };
            Record(HistoricalEventKind.Salvage, ruin.Nation, ruin.Id, Rules.Buildings[ruin.Kind].Name,
                ruin.Position, $"Cleared by {worker.PersonalName}. Crews collected {ruin.Salvaged:0.#} units of building materials",
                worker.Id, ruin.Salvaged);
            Tell(ruin.Nation, $"The {Rules.Buildings[ruin.Kind].Name} ruins have been cleared.");
        }
        State.Ruins[ruin.Id] = ruin;
        return amount;
    }

    public string? Rebuild(int nation, int id)
    {
        if (!State.Ruins.TryGetValue(id, out var ruin) || ruin.RestoredBy != 0 || ruin.ClearedDay != 0 || ruin.Nation != nation)
            return "This ruin cannot be rebuilt by your nation";
        if (!Place(nation, ruin.Kind, ruin.Position, out var problem))
            return problem;
        var rebuilding = At(ruin.Position)!;
        rebuilding.Architecture = ruin.Architecture;
        if (ruin.Heritage is { } heritage) rebuilding.Design = heritage.Restore();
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
            { Settlement = site.Settlement, Heritage = SiteHeritage.From(site.Design) };
    }
}
