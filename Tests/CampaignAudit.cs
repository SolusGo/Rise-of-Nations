using System.Text.Json;
using Sovereign.Core;

// Read-only inspection at saved boundaries. Timings and memory are diagnostic
// evidence only. They never influence a nation or enter the saved simulation.
internal sealed class CampaignAudit
{
    private readonly record struct Load(Point At, float Quantity, Resource Kind, int Rested, int Store);
    private Dictionary<int, Load> _previous = [];
    private static Load Sample(Citizen c) => new(c.Position, c.Cargo, c.CargoKind, c.RestedDay, c.Storehouse);
    // Soldiers have no nightly rest schedule. Watch uninterrupted movement
    // orders directly, including the actual distance covered between samples.
    private sealed class March(Citizen person)
    {
        public readonly Point Start = person.Position, Destination = person.Destination;
        public readonly int Nation = person.Nation, Company = person.Company;
        public readonly bool Manual = person.ManualMilitaryOrder;
        private Point _last = person.Position;
        public double Walked { get; private set; }
        public int PeakWait { get; private set; }

        public bool Observe(Citizen c)
        {
            if (!Marching(c) || c.Destination != Destination || c.Nation != Nation ||
                c.Company != Company || c.ManualMilitaryOrder != Manual) return false;
            Walked += _last.DistanceTo(c.Position);
            PeakWait = Math.Max(PeakWait, c.TrafficWait);
            _last = c.Position;
            return true;
        }
    }

    private static bool Marching(Citizen c) => c.Health > 0 && c.Unit is not null && c.Embarked == 0 &&
        c.Activity == Activity.Marching && c.Moving && c.Order == Order.Move && c.Destination == c.OrderPoint;
    private readonly Dictionary<int, March> _marches = [];
    private void StartMarches(Simulation game)
    {
        _marches.Clear();
        foreach (var person in game.State.Citizens.Values)
            if (Marching(person)) _marches.Add(person.Id, new March(person));
    }

    private int _previousDay;
    private int _previousEvents;
    private int _daysObserved;

    // A price at the end of an interval misses most purchases because
    // a household that just bought clothing waits five days to buy again.
    private sealed class MarketDays
    {
        public int Occupied { get; set; }
        public int ShortMeals { get; set; }
        public int Grain { get; set; }
        public int Textiles { get; set; }
        public int Baskets { get; set; }
        public double OutsideEarnings { get; set; }
        public int PriceChanges { get; set; }
        public float? MinimumBasket { get; set; }
        public float? MaximumBasket { get; set; }
        public float? PeakAbsoluteChange { get; set; }

        public void Observe(Nation nation, bool monetary)
        {
            Occupied++;
            OutsideEarnings += nation.Money.LastMarketIncome;
            if (nation.MealCoverage < .999f) ShortMeals++;
            if (!monetary) return;
            var money = nation.Money;
            if (money.GrainPrice.HasValue) Grain++;
            if (money.TextilePrice.HasValue) Textiles++;
            if (money.BasketIndex is not float index) return;
            Baskets++;
            MinimumBasket = Math.Min(MinimumBasket ?? index, index);
            MaximumBasket = Math.Max(MaximumBasket ?? index, index);
            if (money.PriceChange is not float change) return;
            PriceChanges++;
            PeakAbsoluteChange = Math.Max(PeakAbsoluteChange ?? 0, Math.Abs(change));
        }
    }
    // This is a snapshot, independent of whether a worker kept a load
    // throughout the interval. No recorded rest is not proof of a missed night.
    internal static bool OverdueTraveller(Citizen c, int day) =>
        c.Health > 0 && c.Unit is null && c.Embarked == 0 && c.Home > 0 && c.RestedDay > 0 &&
        day - c.RestedDay >= 8 && c.WorkOrder == WorkerOrder.Automatic && c.Migration is null &&
        c.Court is null && c.IslandCamp == 0 && c.Moving &&
        c.Activity is Activity.GoingToWork or Activity.GoingHome or Activity.Hauling;

    // A world total can hide offsetting errors after an international
    // transfer. Compare each treasury with its own recorded flows too.
    // A new nation has no known opening balance until the next interval.
    private sealed class BudgetDays(double? opening)
    {
        public double? Opening { get; } = opening;
        public int Days { get; private set; }
        public double Received { get; private set; }
        public double Spent { get; private set; }
        public double GrossPay { get; private set; }
        public double WageTax { get; private set; }
        public double MilitaryUpkeep { get; private set; }
        public double OutsideSales { get; private set; }
        public int DaysWithArrears { get; private set; }
        public double? Closing { get; private set; }
        public double? Difference => Closing - Opening - (Received - Spent);

        public void Observe(Nation nation, TreasuryStatement account)
        {
            Closing = account.Balance - account.OpenReceipts + account.OpenSpending;
            if (!account.Closed) return;
            Days++;
            Received += account.Received;
            Spent += account.Spent;
            GrossPay += account.Payroll;
            WageTax += account.WageTax;
            MilitaryUpkeep += account.Upkeep;
            OutsideSales += account.OutsideSales;
            if (nation.MissedPay is { Count: > 0 }) DaysWithArrears++;
        }
    }

    private readonly Dictionary<int, BudgetDays> _budgetDays = [];

    private void OpenBudgets(Simulation game)
    {
        _budgetDays.Clear();
        foreach (var nation in game.State.Nations)
            _budgetDays[nation.Id] = new BudgetDays(nation.Treasury - nation.ProducedToday[Gold] + nation.UsedToday[Gold]);
    }

    private readonly Dictionary<int, MarketDays> _marketDays = [];
    private const int Gold = (int)Resource.Gold;
    private double _openingTreasury, _reportedGoldFlow;

    // Operations since the last close already affect stock, but belong to
    // tomorrow's flow statement. Compare like-for-like daily boundaries.
    private static double ClosedTreasury(Simulation game) => game.State.Nations.Sum(n =>
        n.Treasury - n.ProducedToday[Gold] + n.UsedToday[Gold]);
    private (float Fraction, int Nation, int Day)? _lowestMeal;

    // A commuter can pick up an identical load and arrive at exactly the
    // same door on two successive inspection dates. Stop tracking the old
    // load on its first change, even when a whole trip fits inside one day.
    public void Observe(Simulation game, bool dayChanged)
    {
        if (_previous.Count > 0)
        {
            // Dictionary.Remove is safe during enumeration in .NET 8.
            foreach (var (id, old) in _previous)
                if (!game.State.Citizens.TryGetValue(id, out var carrier) || carrier.Health <= 0 ||
                    carrier.Cargo != old.Quantity || carrier.CargoKind != old.Kind)
                    _previous.Remove(id);
        }
        foreach (var (id, march) in _marches)
            if (!game.State.Citizens.TryGetValue(id, out var soldier) || !march.Observe(soldier))
                _marches.Remove(id);
        if (!dayChanged) return;
        _daysObserved++;
        _reportedGoldFlow += game.State.Nations.Sum(n => (double)n.Production[Gold] - n.Consumption[Gold]);
        foreach (var nation in game.State.Nations)
        {
            if (!_budgetDays.TryGetValue(nation.Id, out var account))
                _budgetDays[nation.Id] = account = new BudgetDays(null);
            account.Observe(nation, game.InspectTreasury(-1, nation.Id)!.Value);
            if (nation.Viability is not { Population: > 0 } || nation.AbsorbedBy is not null) continue;
            if (!_lowestMeal.HasValue || nation.MealCoverage < _lowestMeal.Value.Fraction)
                _lowestMeal = (nation.MealCoverage, nation.Id, game.Day);
            if (!_marketDays.TryGetValue(nation.Id, out var days)) _marketDays[nation.Id] = days = new MarketDays();
            days.Observe(nation, game.HasMonetaryEconomy);
        }
    }

    internal bool StillCarrying(int id) => _previous.ContainsKey(id);

    public void Checkpoint(Simulation game, string path, string? reportPath = null)
    {
        // The first pass proves that storage contains the live state. The second
        // proves that reading this exact file and serialising it is lossless.
        if (!CheckpointFile.Matches(path, game.State) ||
            !CheckpointFile.Matches(path, CheckpointFile.Read(path, game.Rules).State))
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

        var loads = new Dictionary<int, Load>();
        var nearby = new List<object>();
        var unchanged = new List<int>();
        foreach (var citizen in s.Citizens.Values)
        {
            if ((uint)citizen.Nation >= s.Nations.Count || citizen.Embarked != 0 && !seated.Contains(citizen.Id) ||
                !float.IsFinite(citizen.Age) || !float.IsFinite(citizen.Cargo) || citizen.Cargo < 0)
                throw new InvalidDataException($"Invalid citizen {citizen.Id} on day {game.Day}");
            if (citizen.Cargo <= .001f) continue;
            var sample = Sample(citizen);
            loads.Add(citizen.Id, sample);
            if (!_previous.TryGetValue(citizen.Id, out var then) || then.Kind != sample.Kind ||
                then.Quantity != sample.Quantity) continue;
            if (then.At == sample.At) unchanged.Add(citizen.Id);
            float metres = then.At.DistanceTo(sample.At);
            if (metres <= 4 && sample.Rested == then.Rested)
                nearby.Add(new { citizen.Id, citizen.Nation, sample.Kind, sample.Quantity, metres, sample.Rested,
                    previousDepot = then.Store, currentDepot = sample.Store, citizen.TrafficWait, citizen.Activity });
        }

        var closeMarches = _marches.Select(pair =>
        {
            var c = s.Citizens[pair.Key];
            var trip = pair.Value;
            return new { c.Id, c.Nation, c.Company, trip.Manual, trip.Start, c.Position, c.Destination,
                trip.Walked, trip.PeakWait, displacement = trip.Start.DistanceTo(c.Position) };
        }).Where(m => m.displacement <= 4).OrderBy(m => m.Id).ToArray();

        var overdue = s.Citizens.Values.Where(c => OverdueTraveller(c, game.Day))
            .OrderBy(c => c.RestedDay).ThenBy(c => c.Id).ToArray();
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
                foodDays = game.FoodDays(n.Id, count), n.MealCoverage, gold = n.Treasury,
                n.Money.UnitsPerGold, n.Money.BasketIndex, n.Money.PriceChange,
                marketReserve = game.MarketReserve(n), marketRate = game.MarketRate(n),
                strategy = n.Strategy?.Goal, since = n.Strategy?.StartedDay,
                marketDays = _marketDays.GetValueOrDefault(n.Id), budgetDays = _budgetDays.GetValueOrDefault(n.Id),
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
            reportedGoldFlow = _reportedGoldFlow, actualGoldFlow = ClosedTreasury(game) - _openingTreasury,
            goldDifference = ClosedTreasury(game) - _openingTreasury - _reportedGoldFlow,
            daysObserved = _daysObserved, lowestMealCoverage = _lowestMeal?.Fraction,
            lowestMealNation = _lowestMeal?.Nation, lowestMealDay = _lowestMeal?.Day,
            overdueTravellers = overdue.Length, overdueWithoutCargo = overdue.Count(p => p.Cargo <= 0),
            oldestTravellers = overdue.Take(20).Select(c => new { c.Id, c.Nation, c.Activity, c.RestedDay,
                c.Position, c.Destination, c.Workplace, c.Home, c.TrafficWait, c.Cargo, c.Storehouse }),
            continuousMarches = _marches.Count, sameMarchNearby = closeMarches,
            continuousLoads = _previous.Count, carrying = loads.Count,
            sameCargoAtSamePosition = unchanged, sameLoadNearby = nearby, embarked = seated.Count,
            waitingTrains = s.Trains.Values.Where(t => !t.Moving && t.Load > 0).Select(t => new { t.Id, t.Load, t.Status }),
            nations
        };
        string report = reportPath ?? Path.ChangeExtension(path, ".audit.json");
        File.WriteAllText(report + ".tmp", JsonSerializer.Serialize(summary, Balance.Json));
        File.Move(report + ".tmp", report, overwrite: true);
        _previous = loads;
        StartMarches(game);
        _openingTreasury = ClosedTreasury(game);
        _reportedGoldFlow = 0;
        _daysObserved = 0;
        _marketDays.Clear();
        OpenBudgets(game);
        _lowestMeal = null;
        _previousDay = game.Day;
        _previousEvents = s.History.Count;
        Console.WriteLine($"Verified day {game.Day}, {s.Citizens.Count} residents, {unchanged.Count} repeated cargo positions, {nearby.Count} nearby loads without rest, {overdue.Length} overdue travellers.");
    }

    public CampaignAudit(Simulation game)
    {
        StartMarches(game);
        OpenBudgets(game);
        _openingTreasury = ClosedTreasury(game);
        foreach (var person in game.State.Citizens.Values)
            if (person.Cargo > .001f) _previous.Add(person.Id, Sample(person));
        _previousDay = game.Day;
        _previousEvents = game.State.History.Count;
    }
}
