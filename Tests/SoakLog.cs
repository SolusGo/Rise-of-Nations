using System.Globalization;
using Sovereign.Core;

// Daily measurements are streamed so a multi-year run does not retain
// another list of samples. The game owns no profiler state or file handles.
internal sealed class SoakLog : IDisposable
{
    private readonly StreamWriter _writer;
    private int _replans;
    private long _wait;
    private double _tickMs;
    private double _worst;
    private long _allocated = GC.GetTotalAllocatedBytes();

    internal SoakLog(string path)
    {
        _writer = new StreamWriter(File.Open(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read));
        _writer.WriteLine("Day\tTick\tResidents\tMoving\tFreeJobSlots\tBuilding\tLoadedFreight\tSupplyCarriers\tShortSoldiers\tFoodProduced\tLowestCoverage" +
            "\tPeakPending\tOldestTicks\tSimulationMs\tWorstTickMs\tBoundaryMs\tCheckpointMs\tCheckpointBytes\tAllocatedBytes\tManagedBytes\tWorkingSetBytes" +
            "\tFullNationalFoodStores\tFieldWorkers\tGatheringFood\tFieldLoads\tAdultsAwaitingFirstRest");
    }

    internal void Observe(Simulation game, double tickMs)
    {
        _replans = Math.Max(_replans, game.PendingReplans);
        _wait = Math.Max(_wait, game.OldestReplanTicks);
        _tickMs += tickMs;
        _worst = Math.Max(_worst, tickMs);
    }

    internal void WriteDay(Simulation game, double boundary, double writeMs, long bytes)
    {
        int moving = 0, jobs = 0, building = 0, loads = 0, carriers = 0, hungry = 0;
        int farmers = 0, gathering = 0, carrying = 0, firstRest = 0;
        foreach (var c in game.State.Citizens.Values)
        {
            if (c.Health <= 0) continue;
            if (c.Moving) moving++;
            if (c.Adult && c.Unit is null && c.Home != 0 && c.RestedDay == 0) firstRest++;
            if (c.Activity == Activity.Building) building++;
            if (c.Freight is { Loaded: true } && c.Cargo > 0) loads++;
            if (c.Resupply is not null) carriers++;
            if (c.Unit is not null && c.ShortMeals > 0) hungry++;
            if (c.Workplace != 0 && game.State.Buildings.TryGetValue(c.Workplace, out var site) &&
                site.Complete && site.Health > 0 && site.Kind is BuildingKind.Farm or BuildingKind.Pasture)
            {
                farmers++;
                if (c.Activity == Activity.Gathering) gathering++;
                if (c.CargoKind == Resource.Food && c.Cargo > 0) carrying++;
            }
        }
        foreach (var site in game.State.Buildings.Values)
            if (site.Health > 0 && site.Complete)
                jobs += Math.Max(0, game.StaffingLimit(site) - game.Workers(site.Id));
        int full = game.HasLocalInventories ? 0 : game.State.Nations.Count(n =>
            game.Storage(n.Id, Resource.Food) - n.Amount(Resource.Food) <= .001f);
        float produced = game.State.Nations.Sum(n => n.Production[(int)Resource.Food]);
        float coverage = game.State.Nations.Min(n => n.MealCoverage);
        long allocated = GC.GetTotalAllocatedBytes();
        _writer.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"{game.Day}\t{game.Tick}\t{game.State.Citizens.Count}\t{moving}\t{jobs}\t{building}\t{loads}\t{carriers}\t{hungry}\t{produced:R}\t{coverage:R}" +
            $"\t{_replans}\t{_wait}\t{_tickMs:F3}\t{_worst:F3}\t{boundary:F3}\t{writeMs:F3}\t{bytes}\t{allocated - _allocated}\t{GC.GetTotalMemory(false)}\t{Environment.WorkingSet}" +
            $"\t{full}\t{farmers}\t{gathering}\t{carrying}\t{firstRest}"));
        _writer.Flush();
        _allocated = allocated;
        _tickMs = _worst = 0;
        _replans = 0;
        _wait = 0;
    }

    public void Dispose() => _writer.Dispose();
}
