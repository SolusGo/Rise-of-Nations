using System.Text.Json;
using Sovereign.Core;

// Read-only inspection at saved boundaries. Timings and memory are diagnostic
// evidence only. They never influence a nation or enter the saved simulation.
internal sealed class CampaignAudit
{
    private Dictionary<int, (Point At, float Cargo, Resource Kind)> _previous = [];
    private int _previousDay;
    private int _previousEvents;

    public void Checkpoint(Simulation game, string path, string snapshot)
    {
        string disk = File.ReadAllText(path);
        if (disk != snapshot || Simulation.Load(game.Rules, disk).Save() != snapshot)
            throw new InvalidDataException($"Checkpoint failed its round trip at day {game.Day}. Kept {path} for diagnosis.");

        var s = game.State;
        if (game.Time + game.Step <= game.Time || game.Tick >= long.MaxValue - game.Rules.TickRate ||
            s.NextId <= 0 || s.NextDiplomaticId <= 0 || s.NextSettlementId <= 0)
            throw new InvalidDataException($"Time precision or identifier overflow on day {game.Day}");
        var seated = new HashSet<int>();
        void VerifyPassenger(int id, int carrier)
        {
            if (!seated.Add(id) || !s.Citizens.TryGetValue(id, out var passenger) || passenger.Embarked != carrier)
                throw new InvalidDataException($"Passenger {id} has an inconsistent seat on {carrier} on day {game.Day}");
        }
        foreach (var train in s.Trains.Values)
        {
            if (!s.Railways.ContainsKey(train.Line) || !float.IsFinite(train.Load) || train.Load is < 0 or > 42 ||
                train.Via != 0 && game.TrainTrack(train).Via != train.Via)
                throw new InvalidDataException($"Invalid train {train.Id} on day {game.Day}");
            foreach (int id in train.Passengers ?? []) VerifyPassenger(id, train.Id);
        }
        foreach (var vessel in s.Vessels.Values)
        {
            foreach (int id in vessel.Crew) VerifyPassenger(id, vessel.Id);
            foreach (int id in vessel.Passengers) VerifyPassenger(id, vessel.Id);
        }

        var loads = new Dictionary<int, (Point, float, Resource)>();
        var unchanged = new List<int>();
        foreach (var citizen in s.Citizens.Values)
        {
            if ((uint)citizen.Nation >= s.Nations.Count || citizen.Embarked != 0 && !seated.Contains(citizen.Id) ||
                !float.IsFinite(citizen.Age) || !float.IsFinite(citizen.Cargo) || citizen.Cargo < 0)
                throw new InvalidDataException($"Invalid citizen {citizen.Id} on day {game.Day}");
            if (citizen.Cargo <= .001f) continue;
            var sample = (citizen.Position, citizen.Cargo, citizen.CargoKind);
            loads.Add(citizen.Id, sample);
            if (_previous.TryGetValue(citizen.Id, out var then) && then == sample)
                unchanged.Add(citizen.Id);
        }

        var people = s.Citizens.Values.ToLookup(c => c.Nation);
        var nations = s.Nations.Select(n =>
        {
            var residents = people[n.Id];
            int count = residents.Count();
            if (n.Leader is { } office && (!s.Citizens.TryGetValue(office.Citizen, out var leader) ||
                leader.Health <= 0 || leader.Nation != n.Id))
                throw new InvalidDataException($"Invalid leader of {n.Name} on day {game.Day}");
            return new
            {
                n.Id, n.Name, population = count, children = residents.Count(c => !c.Adult),
                retired = residents.Count(c => c.Age >= game.Rules.RetirementAge),
                workers = residents.Count(c => game.CanOrder(c, n.Id)),
                foodDays = game.FoodDays(n.Id, count), n.MealCoverage, gold = n.Amount(Resource.Gold),
                n.Money.UnitsPerGold, n.Money.BasketIndex, n.Money.PriceChange,
                leadershipTerm = n.Leader?.Sequence, settlements = s.Settlements.Values.Count(t => t.Nation == n.Id)
            };
        }).ToArray();
        var changes = s.History.Skip(_previousEvents).GroupBy(e => e.Kind).ToDictionary(g => g.Key, g => g.Count());
        var summary = new
        {
            game.Day, calendar = new CampaignDate(game.Day), completedDays = game.Day - 1, game.Tick,
            secondsResolution = MathF.BitIncrement(game.Time) - game.Time,
            idsRemaining = int.MaxValue - s.NextId, bytes = new FileInfo(path).Length,
            workingSet = Environment.WorkingSet, managedBytes = GC.GetTotalMemory(false),
            frames = s.Atlas.Count, history = s.History.Count, biographies = s.CitizenArchive.Count,
            sinceDay = _previousDay, changes, game.PendingReplans, game.OldestReplanTicks, game.FailedRoutes,
            carrying = loads.Count, sameCargoAtSamePosition = unchanged, embarked = seated.Count,
            waitingTrains = s.Trains.Values.Where(t => !t.Moving && t.Load > 0).Select(t => new { t.Id, t.Load, t.Status }),
            nations
        };
        string report = Path.ChangeExtension(path, ".audit.json");
        File.WriteAllText(report + ".tmp", JsonSerializer.Serialize(summary, Balance.Json));
        File.Move(report + ".tmp", report, overwrite: true);
        _previous = loads;
        _previousDay = game.Day;
        _previousEvents = s.History.Count;
        Console.WriteLine($"Verified day {game.Day}, {s.Citizens.Count} residents, {unchanged.Count} repeated cargo positions.");
    }

    public CampaignAudit(Simulation game)
    {
        _previousDay = game.Day;
        _previousEvents = game.State.History.Count;
    }
}
