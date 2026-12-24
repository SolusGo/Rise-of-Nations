using System.Text.Json;

namespace Sovereign.Core;

public sealed partial class Simulation
{
    public Balance Rules { get; }
    public Terrain Terrain { get; }
    public Navigation Navigation { get; }
    public GameState State { get; }
    public long Tick => State.Tick;
    public float Time => (float)Tick / Rules.TickRate;
    public float Calendar => Time / Rules.SecondsPerDay;
    public int Day => (int)Calendar + 1;
    public float Step => 1f / Rules.TickRate;
    public event Action<Notice>? Notified;

    private readonly SpatialIndex<Building> _sites = new(14);
    private readonly SpatialIndex<Citizen> _people = new(12);
    private readonly Dictionary<int, int> _assigned = [];
    private readonly Dictionary<int, int> _residents = [];
    private readonly float[] _storage = new float[3];
    private readonly float[] _foodStorage = new float[3];
    private readonly int[] _beds = new int[3];
    private readonly NationPolicy[] _policies = new NationPolicy[Territory.NationCount];
    private readonly Territory _territory;
    public Territory Borders => _territory;

    private Simulation(Balance balance, GameState state)
    {
        Rules = balance;
        State = state;
        Terrain = new Terrain(state.Seed);
        Navigation = new Navigation(Terrain);
        _territory = new Territory(this);
        foreach (var nation in state.Nations)
            _policies[nation.Id] = new NationPolicy(balance.Nations, nation.Profile!);
        foreach (var building in State.Buildings.Values)
            _sites.Add(building.Position, building);
        RefreshAssignments();
        RefreshPeople();
        Borders.Update();
    }

    public static Simulation New(Balance balance, int seed, IReadOnlyList<NationProfile>? profiles = null)
    {
        profiles ??= balance.Nations.Defaults;
        if (profiles.Count != Territory.NationCount)
            throw new ArgumentException($"A campaign requires {Territory.NationCount} nation profiles.", nameof(profiles));
        var state = new GameState { Seed = seed, LastDay = 1 };
        var simulation = new Simulation(balance, state);
        for (int i = 0; i < profiles.Count; i++)
        {
            Point capital = simulation.Terrain.Capitals[i];
            var profile = profiles[i].Clean(balance.Nations);
            var policy = new NationPolicy(balance.Nations, profile);
            simulation._policies[i] = policy;
            var nation = new Nation
            {
                Id = i, Capital = capital, Name = profile.Name, Profile = profile, Computer = i > 0, ConstructionAutomation = i > 0,
                Tax = Math.Clamp(policy.Government.StartingTax ?? balance.BaseTax, 0, policy.Government.MaxTax)
            };
            foreach (var (resource, amount) in balance.StartingStock)
                nation.Stock[(int)resource] = amount;
            state.Nations.Add(nation);
            var hall = simulation.AddBuilding(i, BuildingKind.TownHall, capital, 1);
            for (int j = 0; j < balance.StartingCitizens; j++)
            {
                int id = state.NextId;
                Point p = capital + Point.Polar(j * 2.399963f, 6.6f + j % 10 * 0.65f);
                var citizen = simulation.AddCitizen(i, p, 18 + simulation.RandomInt(id, 45));
                if (j < balance.Buildings[hall.Kind].Housing)
                    citizen.Home = hall.Id;
            }
        }
        simulation.RefreshAssignments();
        simulation.RefreshPeople();
        simulation.Borders.Update();
        simulation.ReviewLeadership();
        return simulation;
    }

    public string Save() => JsonSerializer.Serialize(State, Balance.Json);

    public static Simulation Load(Balance rules, string data)
    {
        var state = JsonSerializer.Deserialize<GameState>(data, Balance.Json);
        if (state is null || state.Version is < 1 or > 6 || state.Nations.Count != Territory.NationCount ||
            state.Nations.Where((nation, i) => nation.Id != i).Any())
            throw new InvalidDataException("This save version is unsupported.");
        foreach (var nation in state.Nations)
        {
            if (state.Version == 1)
                nation.Profile = rules.Nations.Defaults[nation.Id] with
                {
                    Name = nation.Name, Motto = "", Government = Government.Charter, Traits = []
                };
            nation.Profile = (nation.Profile ?? throw new InvalidDataException("Missing nation profile.")).Clean(rules.Nations);
            nation.Name = nation.Profile.Name;
            nation.Tax = Math.Clamp(nation.Tax, 0, rules.Nations.Governments[nation.Profile.Government].MaxTax);
        }
        bool migrateLeaders = state.Version < 3;
        if (state.Version < 4)
        {
            foreach (var nation in state.Nations)
                nation.ConstructionAutomation = nation.Computer;
            foreach (var site in state.Buildings.Values.Where(site => !site.Complete))
                site.AutoStaffConstruction = state.Nations[site.Nation].Computer;
            foreach (var worker in state.Citizens.Values)
                if (worker.WorkOrder == WorkerOrder.Automatic &&
                    state.Buildings.TryGetValue(worker.Workplace, out var site) && !site.Complete && !site.AutoStaffConstruction)
                    Release(worker);
        }
        if (migrateLeaders)
            foreach (var citizen in state.Citizens.Values)
                citizen.Family = citizen.Name.Split(' ').ElementAtOrDefault(1) ?? "Alder";
        if (state.Version < 5 && state.Buildings.Values.Any(b => b.Kind == BuildingKind.Road && b.Complete))
            state.RoadRevision++;
        if (state.Version < 6)
        {
            foreach (var building in state.Buildings.Values)
            {
                if (building.Kind == BuildingKind.TownHall) building.HousingCapacity = 32;
                if (building.Kind == BuildingKind.Farm && building.Complete) building.CropStock = rules.Buildings[BuildingKind.Farm].Crops;
            }
            foreach (var child in state.Citizens.Values.Where(c => !c.Adult))
                child.MaturesOn = state.LastDay + Math.Max(1, (int)Math.Ceiling((16 - child.Age) / 16 * rules.ChildhoodDays));
        }
        state.Version = 6;
        var simulation = new Simulation(rules, state);
        if (migrateLeaders) simulation.ReviewLeadership();
        return simulation;
    }

    public NationPolicy Policy(int nation) => _policies[nation];

    public void SetTax(int nation, float rate) =>
        State.Nations[nation].Tax = Math.Clamp(rate, 0, Policy(nation).Government.MaxTax);

    public void Advance()
    {
        State.Tick++;
        bool second = Tick % Rules.TickRate == 0;
        if (second)
        {
            RefreshAssignments();
            AssignJobsAndHomes();
            foreach (var field in State.Buildings.Values.Where(b => b.Kind == BuildingKind.Farm && b.Complete && b.Health > 0))
                field.CropStock = Math.Min(Rules.Buildings[BuildingKind.Farm].Crops, field.CropStock + Rules.CropRegrowth);
        }

        if (Day > State.LastDay)
            NewDay();

        if (Tick % Math.Max(1, Rules.TickRate / 2) == 0)
        {
            RefreshPeople();
            ResolveCombat();
        }
        foreach (var citizen in State.Citizens.Values)
        {
            if (citizen.Health <= 0)
                continue;
            Move(citizen, Step);
            int batch = Math.Min(4, Rules.TickRate);
            if (citizen.Unit is null && !citizen.Reserved && citizen.Id % batch == Tick % batch)
                Civilian(citizen, Step * batch);
        }

        if (second)
        {
            RemoveCasualties();
            AdvanceTraining();
            ReviewLeadership();
        }
        if (Tick % (Rules.TickRate * 4) == 0)
        {
            Borders.Update();
            DevelopNations();
        }
    }

    public float Storage(int nation, Resource resource) => resource == Resource.Gold ? float.PositiveInfinity :
        (_storage[nation] + (resource == Resource.Food ? _foodStorage[nation] : 0)) * Policy(nation).Factor(NationEffect.Storage);
    public int Beds(int nation) => _beds[nation];
    public int Workers(int building) => _assigned.GetValueOrDefault(building);
    public int Residents(int building) => _residents.GetValueOrDefault(building);
    public int Capacity(Building building) => building.HousingCapacity ?? Rules.Buildings[building.Kind].Housing;
    public int Population(int nation) => State.Citizens.Values.Count(c => c.Nation == nation && c.Health > 0);
    public float FoodDays(int nation, int population) => population == 0 ? 0 : State.Nations[nation].Amount(Resource.Food) / (population * Rules.Meal);
    public float Wellbeing(int nation) => State.Citizens.Values.Where(c => c.Nation == nation).Select(c => c.Happiness)
        .DefaultIfEmpty().Average();
    public Building? At(Point p) => _sites.Around(p, 9).Where(b => State.Buildings.ContainsKey(b.Id) &&
        p.DistanceTo(b.Position) <= Rules.Buildings[b.Kind].Radius + 0.35f)
        .MinBy(b => p.DistanceTo(b.Position));

    private void RefreshPeople()
    {
        _people.Clear();
        foreach (var citizen in State.Citizens.Values)
            if (citizen.Health > 0)
                _people.Add(citizen.Position, citizen);
    }

    private void RefreshAssignments()
    {
        _assigned.Clear();
        _residents.Clear();
        Array.Clear(_beds);
        Array.Clear(_storage);
        Array.Clear(_foodStorage);
        foreach (var site in State.Buildings.Values)
        {
            if (!site.Complete || site.Health <= 0)
                continue;
            _beds[site.Nation] += Capacity(site);
            _storage[site.Nation] += Rules.Buildings[site.Kind].Storage;
            _foodStorage[site.Nation] += Rules.Buildings[site.Kind].FoodStorage;
        }
        foreach (var citizen in State.Citizens.Values)
        {
            if (citizen.Health <= 0)
                continue;
            if (citizen.Workplace != 0 && citizen.Unit is null && !citizen.Reserved)
                _assigned[citizen.Workplace] = _assigned.GetValueOrDefault(citizen.Workplace) + 1;
            if (citizen.Home != 0)
                _residents[citizen.Home] = _residents.GetValueOrDefault(citizen.Home) + 1;
        }
    }

    private Citizen AddCitizen(int nation, Point p, float age, Citizen? parent = null)
    {
        int id = State.NextId++;
        string[] given = ["Iona", "Mara", "Bram", "Edric", "Sera", "Neris", "Tovin", "Orla", "Rian", "Vela", "Aren", "Tess"];
        string[] family = ["Alder", "Vale", "Flint", "Voss", "Aster", "Moor", "Lark", "Cairn", "Reed", "Birch"];
        string surname = parent?.Family ?? family[RandomInt(id + 99, family.Length)];
        var citizen = new Citizen
        {
            Id = id, Nation = nation, Name = $"{given[RandomInt(id, given.Length)]} {surname} {id}",
            Family = surname, Parent = parent?.Id ?? 0, MaturesOn = age == 0 ? Day + Rules.ChildhoodDays : 0,
            Position = p, Destination = p, OrderPoint = p, Age = age, Wealth = (id % 9) * 0.6f,
            NextAction = Time + id % 7 * 0.23f
        };
        State.Citizens.Add(id, citizen);
        return citizen;
    }

    private int RandomInt(int salt, int max)
    {
        uint value = unchecked((uint)(State.Seed ^ salt) * 2654435761u);
        value ^= value >> 16;
        value *= 0x7feb352du;
        return (int)((value ^ (value >> 15)) % (uint)max);
    }

    private void Tell(int nation, string message) => Notified?.Invoke(new Notice(message, nation));
}
