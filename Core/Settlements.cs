namespace Sovereign.Core;

public enum SettlementTier { Hamlet, Village, Town, City, Metropolis, Megacity }

public sealed class SettlementRules
{
    public int[] ResidentsByTier { get; set; } = [5, 25, 75, 200, 500, 1000];
    public float NeighborhoodRadius { get; set; } = 20;
    public float IndependenceDistance { get; set; } = 41;
    public float CatchmentRadius { get; set; } = 49;
    public int FoundingDays { get; set; } = 3;
    public int TierDays { get; set; } = 3;
    public int AbandonmentDays { get; set; } = 8;
    public int IntegrationDays { get; set; } = 6;
    public int LocalWorkDays { get; set; } = 4;
    public float CommuteShare { get; set; } = .6f;
    public float DistrictTravelLimit { get; set; } = 35;
    public int SpecialityCooldown { get; set; } = 6;
    public float SpecialityMinimum { get; set; } = 4;
    public Dictionary<LocalPriority, Dictionary<NationEffect, float>> Priorities { get; set; } = [];
}

public sealed class Settlement
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TownAccounts? Accounts { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TownLife? Life { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DistrictLink? District { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool KeepSeparate { get; set; }
    public LabourDispute Labour { get; set; } = new();
    public int? OccupyingNation { get; set; }
    public int OccupationDays { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ShelterDecision? ShelterReview { get; set; }
    public int Id { get; set; }
    public int Nation { get; set; }
    public string Name { get; set; } = "";
    public Point Center { get; set; }
    public int AnchorBuilding { get; set; }
    public bool Capital { get; set; }
    public int FoodCharterDay { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public CommunityProgramme Programme { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CommunitySession? LastGathering { get; set; }
    public RegionalMovement? Movement { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CapitalChallenge? Challenge { get; set; }
    public int FoundedDay { get; set; }
    public int? AbandonedDay { get; set; }
    public int Residents { get; set; }
    public int SpareBedTarget { get; set; } = 2;
    public bool PauseHousing { get; set; }
    public bool AllowOutsideHousing { get; set; }
    public int NextHousingZone { get; set; }
    public int ResidentsEmployed { get; set; }
    public float Happiness { get; set; }
    public SettlementTier Tier { get; set; }
    public SettlementTier ProposedTier { get; set; }
    public int TierDays { get; set; }
    public int VacantDays { get; set; }
    public SettlementSpeciality Speciality { get; set; }
    public SortedDictionary<SettlementSpeciality, float> Evidence { get; set; } = [];
    public int LastSpecialityDay { get; set; }
    public Office? Governor { get; set; }
    public LocalPriority Priority { get; set; }
    public float Wealth { get; set; }
    public float Loyalty { get; set; } = 65;
    public SortedDictionary<string, float> LoyaltyFactors { get; set; } = [];
    public bool CapitalAccess { get; set; } = true;
    public int LastLoyaltyNotice { get; set; }
}

public sealed partial class Simulation
{
    public int SettlementRevision { get; private set; }
    public Settlement? SettlementOf(Building building) => State.Settlements.GetValueOrDefault(building.Settlement);

    public bool RenameSettlement(int nation, int id, string name)
    {
        string next = name.Trim();
        if (next.Length is < 1 or > 36 || next.Any(char.IsControl) ||
            !State.Settlements.TryGetValue(id, out var settlement) || settlement.Nation != nation ||
            State.Settlements.Values.Any(s => s.Nation == nation && s.Id != id && (s.AbandonedDay is null || s.District is { Joined: true }) &&
                s.Name.Equals(next, StringComparison.OrdinalIgnoreCase)))
            return false;
        if (settlement.Name == next) return true;
        Record(HistoricalEventKind.SettlementRenamed, nation, id, next, settlement.Center, settlement.Name);
        settlement.Name = next;
        SettlementRevision++;
        return true;
    }

    private void EstablishCapitals(bool record)
    {
        foreach (var nation in State.Nations)
        {
            var hall = State.Buildings.Values.FirstOrDefault(b => b.Nation == nation.Id && b.Kind == BuildingKind.TownHall &&
                b.Position.DistanceTo(nation.Capital) < 1);
            AddSettlement(nation.Id, nation.Capital, hall?.Id ?? 0, nation.Name, capital: true, record);
        }
        RefreshSettlementLinks();
        UpdateSettlementTotals(advance: false);
    }

    private Settlement AddSettlement(int nation, Point point, int anchor, string name, bool capital = false, bool record = true,
        string? foundingReason = null)
    {
        int id = State.NextSettlementId++;
        var town = new Settlement
        {
            Id = id, Nation = nation, Center = point, AnchorBuilding = anchor, Name = name, Capital = capital,
            FoundedDay = capital ? 1 : Day
        };
        State.Settlements.Add(id, town);
        if (record)
            Record(HistoricalEventKind.SettlementFounded, nation, id, name, point,
                foundingReason ?? (capital ? "Founding capital" : "Sustained local homes and employment"), anchor);
        return town;
    }

    private IEnumerable<byte> ReviewSettlements()
    {
        RehouseCommuters();
        if (SliceDue) yield return 0;
        var homes = new Dictionary<int, int>();
        HashSet<(int Nation,Point Position)>? manual = null;
        foreach (var person in MovementRoster())
        {
            if (person.Health <= 0) continue;
            if (person.Home != 0) homes[person.Home] = homes.GetValueOrDefault(person.Home) + 1;
            if (person.WorkOrder == WorkerOrder.Gather && person.GatherTarget is {} target &&
                person.Activity is Activity.Gathering or Activity.Hauling)
                (manual ??= []).Add((person.Nation, target.Position));
        }
        var eligible = new HashSet<int>();
        foreach (var anchor in State.Buildings.Values)
        {
            if (!anchor.Complete || anchor.Health <= 0 || !MayFoundTown(anchor.Nation) ||
                anchor.Kind is not (BuildingKind.Farm or BuildingKind.Pasture or BuildingKind.Windmill or BuildingKind.LumberCamp or
                    BuildingKind.Quarry or BuildingKind.IronMine or BuildingKind.Marketplace))
                continue;
            if (Workers(anchor.Id) == 0 && (SourceForBuilding(anchor) is not GatherSource resource ||
                manual?.Contains((anchor.Nation, resource.Position)) != true))
                continue;
            if (State.Settlements.Values.Any(t => t.Nation == anchor.Nation &&
                (t.AbandonedDay is null && t.Center.DistanceTo(anchor.Position) < Rules.Settlements.IndependenceDistance ||
                 t.District is { Joined: true } && t.Center.DistanceTo(anchor.Position) <= Rules.Settlements.NeighborhoodRadius)))
                continue;
            var occupied = _sites.Around(anchor.Position, Rules.Settlements.NeighborhoodRadius)
                .Where(b => b.Nation == anchor.Nation && b.Complete && b.Health > 0 && b.Kind == BuildingKind.House &&
                    b.Position.DistanceTo(anchor.Position) <= Rules.Settlements.NeighborhoodRadius && homes.ContainsKey(b.Id)).ToArray();
            if (occupied.Sum(b => homes[b.Id]) < Rules.Settlements.ResidentsByTier[0]) continue;
            eligible.Add(anchor.Id);
            int sustained = State.SettlementCandidates.GetValueOrDefault(anchor.Id) + 1;
            State.SettlementCandidates[anchor.Id] = sustained;
            if (sustained < Rules.Settlements.FoundingDays) continue;
            Point centre = occupied.MinBy(b => b.Position.DistanceTo(anchor.Position))!.Position;
            var former = State.Settlements.Values.FirstOrDefault(t => t.Nation == anchor.Nation && t.AbandonedDay is not null &&
                t.District is not { Joined: true } &&
                t.Center.DistanceTo(centre) <= Rules.Settlements.NeighborhoodRadius);
            if (former is not null)
            {
                former.AbandonedDay = null;
                former.VacantDays = 0;
                former.AnchorBuilding = anchor.Id;
                Record(HistoricalEventKind.SettlementFounded, former.Nation, former.Id, former.Name, centre, "Town resettled", anchor.Id);
                Tell(former.Nation, $"{former.Name} has been resettled.");
            }
            else
            {
                string name = SettlementName(anchor);
                AddSettlement(anchor.Nation, centre, anchor.Id, name);
                Tell(anchor.Nation, $"{name} has grown into a hamlet.");
            }
            eligible.Remove(anchor.Id);
        }
        foreach (int id in State.SettlementCandidates.Keys.Where(id => !eligible.Contains(id)).ToArray())
            State.SettlementCandidates.Remove(id);
        if (SliceDue) yield return 0;
        foreach(var step in SettlementLinkSteps(null))yield return step;
        if (SliceDue) yield return 0;
        UpdateSettlementTotals(advance: true);
        if (SliceDue) yield return 0;
        ReviewDistricts();
        if (SliceDue) yield return 0;
        ReviewLocalGovernments();
        SettlementRevision++;
    }

    private string SettlementName(Building anchor)
    {
        string[] stems = ["Alder", "Ash", "Bramble", "Cairn", "Elder", "Flint", "Gorse", "Hazel", "Ivy", "Juniper",
            "Lark", "Moss", "Oak", "Red", "Thorn", "Willow"];
        string suffix = anchor.Kind switch
        {
            BuildingKind.IronMine => "forge", BuildingKind.Quarry => "stone", BuildingKind.LumberCamp => "wood",
            BuildingKind.Marketplace => "market", BuildingKind.Dock => "haven", _ => "field"
        };
        string stem = stems[RandomInt(anchor.Id * 101, stems.Length)] + suffix;
        string name = stem;
        for (int count = 2; State.Settlements.Values.Any(s => s.Name == name); count++) name = $"{stem} {count}";
        return name;
    }

    private const float LongCommute = 29;

    // A bare walking route has different semantics from the paved route
    // used by freight. Cache only its existence for identical endpoints,
    // geometry and passage rights. Floods require a fresh search.
    private int _commuteRevision=-1;
    private readonly Dictionary<(int Nation,Point From,Point To,ulong Passage),bool> _commutes=[];
    private bool CanCommute(int nation, Point work, Building home)
    {
        Point door=BuildingEntrance(home);
        var barrier=TravelBarrier(nation);
        if(!ReuseRoutes || barrier.Passage is not ulong pass)
            return Navigation.Route(work,door,barrier).Count>0;
        if(_commuteRevision!=State.RoadRevision)
        {
            _commutes.Clear();
            _commuteRevision=State.RoadRevision;
        }
        var key=(nation,work,door,pass);
        if(_commutes.TryGetValue(key,out bool possible))return possible;
        possible=Navigation.ProveFreightConnection(work,door,barrier) ||
            Navigation.Route(work,door,barrier).Count>0;
        if(_commutes.Count<RouteCapacity)_commutes.Add(key,possible);
        return possible;
    }

    private void ChangeResidence(Citizen person, Building closer)
    {
        _residents[person.Home] = Math.Max(0, Residents(person.Home) - 1);
        RecordTownMove(person.Nation, HomeTown(person.Home), closer, false);
        person.Home = closer.Id;
        _residents[closer.Id] = Residents(closer.Id) + 1;
    }

    private void RehouseCommuters()
    {
        var reserved = ReservedBedsByHome();
        // Most houses in a mature settlement are full. Share a vacancy list
        // only across this review and update it immediately after every move.
        var vacancies = new List<Building>?[State.Nations.Count];
        bool Open(Building site) => site.Complete && site.Health > 0 &&
            Capacity(site) > Residents(site.Id) + reserved.GetValueOrDefault(site.Id);
        foreach (var site in State.Buildings.Values)
            if (Open(site)) (vacancies[site.Nation] ??= []).Add(site);

        var candidates = new List<(float Distance, Building Site)>();
        foreach (var person in MovementRoster())
        {
            if (person.Unit is not null || person.Reserved || person.Health <= 0 || person.SeekingHomeSince > 0 ||
                vacancies[person.Nation] is not { Count: > 0 } available ||
                ReviewWorkplace(person.Home) is not { } home)
                continue;

            Point work;
            if (ReviewWorkplace(person.Workplace) is { Complete: true } job)
                work = BuildingEntrance(job);
            else if (person.WorkOrder == WorkerOrder.Gather && person.GatherTarget is not null)
                work = person.WorkPoint;
            else continue;
            if (home.Position.DistanceTo(work) < LongCommute) continue;
            candidates.Clear();
            foreach (var site in available)
            {
                float distance = site.Position.DistanceTo(work);
                if (distance < Rules.Settlements.NeighborhoodRadius) candidates.Add((distance, site));
            }
            if (candidates.Count == 0) continue;
            candidates.Sort(static (a, b) => a.Distance == b.Distance
                ? a.Site.Id.CompareTo(b.Site.Id) : a.Distance.CompareTo(b.Distance));
            Building? closer = null;
            foreach (var (_, site) in candidates)
            {
                if (!CanCommute(person.Nation, work, site)) continue;
                closer = site;
                break;
            }
            if (closer is null || closer.Id == home.Id) continue;
            bool previouslyOpen = Open(home);
            ChangeResidence(person, closer);
            if (!Open(closer)) available.Remove(closer);
            if (!previouslyOpen && Open(home)) (vacancies[home.Nation] ??= []).Add(home);
        }
    }

    // Only the raw travel cost is stable. The current district preference,
    // occupants and nearest candidates are deliberately evaluated anew.
    private readonly Dictionary<(Point From, Point To, int Nation, ulong Access), float> _catchmentCosts = [];
    private int _catchmentRevision = -1;
    private const int CatchmentLimit = 8192;

    private float CatchmentCost(Point from, Point to, int nation, ulong access, bool cache)
    {
        var key = (from, to, nation, access);
        if (cache && _catchmentCosts.TryGetValue(key, out float known))
        {
            System.Diagnostics.Debug.Assert(known == Measure(), "Settlement travel costs must match the live route.");
            if (ProfileTicks is not null) ProfileTicks.CatchmentHits++;
            return known;
        }
        float cost = Measure();
        if (cache && _catchmentCosts.Count < CatchmentLimit) _catchmentCosts[key] = cost;
        return cost;

        float Measure()
        {
            var route = QueryTravelRoute(from, to, nation, nameof(RefreshSettlementLinks));
            return route.Count == 0 ? float.PositiveInfinity : TravelCost(from, route);
        }
    }

    // Rebuild cold travel costs in small batches between daily reviews.
    // The queue is optional and never owns an assignment. A topology change
    // invalidates all partial results exactly as it does during the review.
    private const int PreparationWindow = 24;
    private const int SitesPerBatch = 96;
    private Building[]? _pendingLinks;
    private int _nextLink;
    internal bool PrepareSettlementRoutes { get; set; } = true;

    // Seasons alter crops and sailing, but only an active flood changes
    // land routes. Skip early work on the eve of a flood as well.
    private bool FloodAffectsLinks(int throughDay) => State.World.Seasons &&
        State.Weather.Values.Any(w => w.Kind == WeatherHazard.Flood && w.Starts <= throughDay && Day < w.Ends);

    private bool PrepareSettlementLinks()
    {
        if (!PrepareSettlementRoutes || State.Buildings.Count < 512 ||
            State.Nations.Count > 64 || _pendingLinks is null && State.RoadRevision == _catchmentRevision)
            return false;
        if (_pendingLinks is null || State.RoadRevision != _catchmentRevision)
        {
            // Let normal traffic populate shared edges before preparing a
            // cold review. Unfinished candidates are handled on the day.
            if ((double)Day * Rules.TickRate * Rules.SecondsPerDay - Tick > PreparationWindow) return false;
            if (FloodAffectsLinks(Day + 1)) return false;
            _pendingLinks = State.Buildings.Values.ToArray();
            _nextLink = 0;
        }
        int batch = Math.Min(SitesPerBatch, _pendingLinks.Length - _nextLink);
        RefreshSettlementLinks(new ArraySegment<Building>(_pendingLinks, _nextLink, batch));
        _nextLink += batch;
        if (_nextLink >= _pendingLinks.Length || _catchmentCosts.Count >= CatchmentLimit) _pendingLinks = null;
        return true;
    }

    private void RefreshSettlementLinks(IEnumerable<Building>? preparing = null)
    {
        foreach(var _ in SettlementLinkSteps(preparing)) { }
    }

    // Preparation runs in small batches. Reuse only storage, always rebuild
    // the live lists in town ID order after a transfer or abandonment.
    private List<Settlement>?[] _linkTowns=[];
    private readonly ulong[] _linkAccess=new ulong[64];
    private readonly float[] _linkDistances=new float[3];
    private readonly Settlement[] _linkNearest=new Settlement[3];

    private IEnumerable<byte> SettlementLinkSteps(IEnumerable<Building>? preparing)
    {
        if (preparing is null) _pendingLinks = null;
        if (State.RoadRevision != _catchmentRevision)
        {
            _catchmentCosts.Clear();
            _catchmentRevision = State.RoadRevision;
        }
        // Passage can expire after treaty grace without a topology change.
        // Include every current permission in the key, and bypass moving floods.
        CheckFortifications();
        bool reuse = State.Nations.Count <= 64 && !FloodAffectsLinks(Day);
        var access=_linkAccess;
        Array.Clear(access);
        if (reuse && _barrierCount > 0 && HasDiplomacy)
        {
            // Read the archive once, including cancelled passes in their
            // withdrawal grace period. A war overrides even an unexpired pass.
            foreach (var traveller in State.Nations) access[traveller.Id] = 1UL << traveller.Id;
            foreach (var pass in State.Treaties.Values)
                if (GatePassCurrent(pass) && !MayFight(pass.Proposer, pass.Receiver))
                    access[pass.Proposer] |= 1UL << pass.Receiver;
        }
        if(_linkTowns.Length!=State.Nations.Count)_linkTowns=new List<Settlement>?[State.Nations.Count];
        var byNation=_linkTowns;
        foreach(var list in byNation)list?.Clear();
        foreach(var town in State.Settlements.Values)
            if(town.AbandonedDay==null)(byNation[town.Nation]??=[]).Add(town);
        // The settlements are ordered by ID. Insert after ties to preserve the
        // distance/ID ordering without sorting an array for each site.
        var nearest=_linkNearest;
        var distances=_linkDistances;
        int visited=0;
        foreach (var building in preparing ?? State.Buildings.Values)
        {
            if(preparing==null && (++visited & 15)==0 && SliceDue)yield return 0;
            if((uint)building.Nation>=byNation.Length || byNation[building.Nation] is not {} candidates)
            {
                if(preparing==null)building.Settlement=0;
                continue;
            }
            int count = 0;
            foreach (var town in candidates)
            {
                float distance = town.Center.DistanceTo(building.Position);
                if (distance > Rules.Settlements.CatchmentRadius) continue;
                int rank = 0;
                while (rank < count && distances[rank] <= distance) rank++;
                if (rank == 3) continue;
                for (int i = Math.Min(count, 2); i > rank; i--)
                {
                    nearest[i] = nearest[i - 1];
                    distances[i] = distances[i - 1];
                }
                nearest[rank] = town;
                distances[rank] = distance;
                count = Math.Min(3, count + 1);
            }
            if (count < 2)
            {
                if (preparing is null) building.Settlement = count == 0 ? 0 : nearest[0].Id;
                continue;
            }
            float best = float.PositiveInfinity;
            Settlement? preferred = null;
            Point from = BuildingEntrance(building);
            for(int i=0;i<count;i++)
            {
                if(preparing==null && SliceDue)yield return 0;
                var town=nearest[i];
                Point to = State.Buildings.TryGetValue(town.AnchorBuilding, out var around)
                    ? BuildingEntrance(around) : town.Center;
                float cost = CatchmentCost(from, to, building.Nation, reuse ? access[building.Nation] : 0, reuse);
                if (building.Settlement == town.Id) cost -= 3.5f;
                if (cost >= best) continue;
                best = cost;
                preferred = town;
            }
            if (preparing is null) building.Settlement = preferred?.Id ?? 0;
        }
        Array.Clear(nearest);
        foreach(var list in byNation)list?.Clear();
    }

    // Refresh membership at the start of each review. Rehousing, transfers
    // and changes to districts can all happen between reviews on one dawn.
    // Use the tick's ordered roster and resolve each home only once.
    private ILookup<int, Citizen> TownResidents(bool adultsOnly = false)
    {
        return ResidentsAtHome().ToLookup(static item => item.Town, static item => item.Person);

        IEnumerable<(int Town, Citizen Person)> ResidentsAtHome()
        {
            foreach (var person in MovementRoster())
                if (person.Health > 0 && (!adultsOnly || person.Adult) && ReviewWorkplace(person.Home) is { } home)
                    yield return (home.Settlement, person);
        }
    }

    private void UpdateSettlementTotals(bool advance)
    {
        var totals = new Dictionary<int, (int People, int Jobs, double Happiness)>();
        foreach (var person in MovementRoster())
        {
            if (person.Health <= 0 || person.Home == 0 || ReviewWorkplace(person.Home) is not { } home) continue;
            var total = totals.GetValueOrDefault(home.Settlement);
            total.People++;
            if (person.Workplace != 0 || person.WorkOrder == WorkerOrder.Gather) total.Jobs++;
            total.Happiness += person.Happiness;
            totals[home.Settlement] = total;
        }
        foreach (var town in State.Settlements.Values.Where(s => s.AbandonedDay is null))
        {
            var total = totals.GetValueOrDefault(town.Id);
            town.Residents = total.People;
            town.ResidentsEmployed = total.Jobs;
            town.Happiness = (float)(total.Happiness / Math.Max(1, total.People));
            System.Diagnostics.Debug.Assert(town.Residents == State.Citizens.Values.Count(p => p.Health > 0 &&
                p.Home != 0 && State.Buildings.TryGetValue(p.Home, out var home) && home.Settlement == town.Id));
            if (!advance) continue;
            town.VacantDays = town.Residents == 0 ? town.VacantDays + 1 : 0;
            if (!town.Capital && town.VacantDays >= Rules.Settlements.AbandonmentDays)
            {
                town.AbandonedDay = Day;
                Record(HistoricalEventKind.SettlementAbandoned, town.Nation, town.Id, town.Name, town.Center, "No settled residents");
                Tell(town.Nation, $"{town.Name} has been abandoned.");
                continue;
            }
            int level = Array.FindLastIndex(Rules.Settlements.ResidentsByTier, needed => needed <= town.Residents);
            var proposed = (SettlementTier)Math.Max(0, level);
            if (proposed == town.Tier)
            {
                town.TierDays = 0;
                continue;
            }
            town.TierDays = proposed == town.ProposedTier ? town.TierDays + 1 : 1;
            town.ProposedTier = proposed;
            if (town.TierDays < Rules.Settlements.TierDays) continue;
            string prior = town.Tier.ToString();
            town.Tier = proposed;
            town.TierDays = 0;
            Record(HistoricalEventKind.SettlementTier, town.Nation, town.Id, town.Name, town.Center,
                $"{prior} to {proposed}", value: town.Residents);
            Tell(town.Nation, $"{town.Name} is now a {proposed.ToString().ToLowerInvariant()}.");
        }
    }
}
