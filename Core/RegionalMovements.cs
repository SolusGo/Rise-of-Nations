namespace Sovereign.Core;

public enum MovementStage { Organising, Referendum, Conceded, Withdrawn, Recognised, Contested, Seceded }

public sealed record RegionalMovement(int Leader, string Name, int StartedDay, int ReviewDay, int VotesFor, int Electorate,
    MovementStage Stage, int? Successor = null, int WeakDays = 0);

public readonly record struct RegionalFood(int Population, float Stock, float Days, int Fields)
{
    public bool Supplied => Population > 0 && (Days >= 3 || Days >= .5f && Fields > 0);
}

public sealed partial class Simulation
{
    private void ReviewRegionalMovements()
    {
        var residents = State.Citizens.Values.Where(person => person.Health > 0 && person.Adult &&
                State.Buildings.ContainsKey(person.Home))
            .ToLookup(person => State.Buildings[person.Home].Settlement);
        if (HasDiplomacy)
            foreach (var capital in State.Settlements.Values.Where(town => town.Capital && town.AbandonedDay is null &&
                (town.Challenge is { Resolution: null } || town.Labour.Stage == LabourStage.Strike)))
                ReviewCapitalChallenge(capital, residents[capital.Id].Where(person => person.Nation == capital.Nation).ToArray());
        foreach (var town in State.Settlements.Values.Where(town => !town.Capital && town.AbandonedDay is null))
        {
            if (town.Movement is { Stage: MovementStage.Recognised or MovementStage.Seceded }) continue;
            var adults = residents[town.Id].Where(person => person.Nation == town.Nation).ToArray();
            if (adults.Length < 5 || town.Governor is null)
            {
                if (town.Movement is { Stage: MovementStage.Organising or MovementStage.Referendum or MovementStage.Contested } old)
                {
                    town.Movement = old with { Stage = MovementStage.Withdrawn, VotesFor = 0, Electorate = adults.Length };
                    Record(HistoricalEventKind.Unrest, town.Nation, town.Id, town.Name, town.Center,
                        "The movement lost its local mandate. A new petition needs five adult residents and a governor.", old.Leader);
                }
                continue;
            }
            var support = adults.Where(person => town.Labour.Signers.Contains(person.Id) || person.Hunger >= 46 ||
                person.Happiness < 38 && town.Loyalty < 50).ToArray();
            if (town.Movement is null or { Stage: MovementStage.Withdrawn or MovementStage.Conceded })
            {
                if (town.Loyalty >= 60 || support.Length * 5 < adults.Length * 3) continue;
                // A food charter settles a petition. A subsequent shortage cannot
                // ask for the same charter twice, but can start a fresh movement.
                var petition = town.Labour.AutonomyRequest;
                if (petition is null && HasDiplomacy && town.FoodCharterDay > 0 &&
                    town.Labour.Stage is LabourStage.Petition or LabourStage.Strike &&
                    town.Labour.SinceDay > town.FoodCharterDay && town.Loyalty < 50 &&
                    support.Count(p => p.Hunger >= 46) * 2 >= adults.Length)
                {
                    var organiser = support.Where(p => town.Labour.Signers.Contains(p.Id))
                        .OrderByDescending(p => p.Age).ThenBy(p => p.Id).FirstOrDefault();
                    if (organiser is not null)
                        petition = new AutonomyPetition(organiser.Id, organiser.PersonalName, Day, (float)support.Length / adults.Length);
                }
                if (petition is null) continue;
                town.Movement = new RegionalMovement(petition.Leader, petition.Name, Day, Day + 8, support.Length, adults.Length,
                    MovementStage.Organising);
                string reason = town.FoodCharterDay > 0 ? "Hunger returned under the food charter. " : "";
                Record(HistoricalEventKind.Unrest, town.Nation, town.Id, town.Name, town.Center,
                    $"{petition.Name} organised a regional movement. {reason}{town.Labour.Grievance}", petition.Leader);
                continue;
            }
            var movement = town.Movement;
            int weakness = support.Length * 5 < adults.Length * 3 ? movement.WeakDays + 1 : 0;
            var stage = weakness >= 3 ? MovementStage.Withdrawn :
                movement.Stage == MovementStage.Organising && Day >= movement.ReviewDay && weakness == 0
                    ? MovementStage.Referendum : movement.Stage;
            var leader = support.FirstOrDefault(person => person.Id == movement.Leader) ??
                support.OrderByDescending(person => person.Age).ThenBy(person => person.Id).FirstOrDefault();
            town.Movement = movement with { Leader = leader?.Id ?? movement.Leader, Name = leader?.PersonalName ?? movement.Name,
                VotesFor = support.Length, Electorate = adults.Length, Stage = stage, WeakDays = weakness };
            if (stage != movement.Stage)
                Record(HistoricalEventKind.Unrest, town.Nation, town.Id, town.Name, town.Center,
                    stage == MovementStage.Referendum ? $"Independence referendum passed {support.Length}–{adults.Length - support.Length}" :
                        "The movement withdrew after losing local support", town.Movement.Leader);
            if (stage == MovementStage.Referendum && State.Nations[town.Nation].Computer && town.Loyalty < 42 && weakness == 0)
            {
                // Only a militarist leadership with a loyal force outside the
                // voting town risks refusing the vote. Keep the normal five-day
                // window for civilian relief or a collapse in local support.
                bool resist = Policy(town.Nation).Government.Focus == AiFocus.Military &&
                    State.Citizens.Values.Count(p => p.Nation == town.Nation && p.Health > 0 && p.Unit is not null &&
                        p.Embarked == 0 && p.Happiness >= 50 && HomeTown(p.Home) != town.Id) >= 3;
                if (resist) RejectIndependence(town.Nation, town.Id);
                else if (ForecastIndependence(town) is { Frontier.Supplied: true, Remainder.Supplied: true })
                    RecogniseIndependence(town.Nation, town.Id);
                else if (stage != movement.Stage)
                    Record(HistoricalEventKind.Unrest, town.Nation, town.Id, town.Name, town.Center,
                        "Recognition deferred. Both sides need three days of food, or farmland with half a day of food in reserve.", town.Movement.Leader);
            }
            if (stage == MovementStage.Contested && Day >= movement.ReviewDay && support.Length * 10 >= adults.Length * 7 &&
                town.Loyalty < 38 && adults.Count(person => person.Unit is not null && person.Embarked == 0 &&
                    person.Position.DistanceTo(town.Center) < 22 && (person.Happiness < 50 ||
                        support.Any(worker => HouseholdAccount(worker) == HouseholdAccount(person)))) >= 3)
                EstablishSuccessor(town.Nation, town.Id, contested: true);
        }
    }

    // Use the same roster as the transfer. Crews and recruits can be
    // assigned to a different district from their household.
    private (Building[] Sites, HashSet<int> Local, Citizen[] Residents, HashSet<int> People) Partition(Settlement town)
    {
        var sites = State.Buildings.Values.Where(b => b.Nation == town.Nation && b.Settlement == town.Id && b.Health > 0).ToArray();
        var local = sites.Select(b => b.Id).ToHashSet();
        var residents = State.Citizens.Values.Where(c => c.Nation == town.Nation && c.Health > 0).ToArray();
        return (sites, local, residents, RegionalResidents(town.Nation, residents, local));
    }

    // Only the owner's settlement view and that government's AI see
    // the projection. Count stored food before future harvests or trade.
    public (RegionalFood Frontier, RegionalFood Remainder) ForecastIndependence(Settlement town)
    {
        var (_, local, residents, people) = Partition(town);
        var parent = State.Nations[town.Nation];
        float pooled = HasLocalInventories ? parent.LegacyReserve[(int)Resource.Food] : parent.Amount(Resource.Food);
        float share = pooled * (people.Count / (float)Math.Max(1, residents.Length));
        var stores = State.Buildings.Values.Where(b => b.Nation == town.Nation && b.Health > 0)
            .ToLookup(b => local.Contains(b.Id));
        RegionalFood Count(bool leaving, int count, float stock)
        {
            if (HasLocalInventories) stock += stores[leaving].Sum(b => LocalStock(b, Resource.Food));
            int fields = stores[leaving].Count(b => b.Complete && b.Kind is BuildingKind.Farm or BuildingKind.Pasture);
            return new(count, stock, count > 0 ? stock / (count * Rules.Meal) : 0, fields);
        }
        return (Count(true, people.Count, share), Count(false, residents.Length - people.Count, pooled - share));
    }

    public bool RejectIndependence(int nation, int settlement)
    {
        if (!HasDiplomacy || !State.Settlements.TryGetValue(settlement, out var town) || town.Nation != nation ||
            town.Movement is not { Stage: MovementStage.Referendum } movement)
            return false;
        town.Movement = movement with { Stage = MovementStage.Contested, ReviewDay = Day + 5 };
        Record(HistoricalEventKind.Unrest, nation, town.Id, town.Name, town.Center,
            "The government rejected the independence vote. The movement will review support and military allegiance.",
            movement.Leader);
        return true;
    }

    public string? RecogniseIndependence(int nation, int settlement) => EstablishSuccessor(nation, settlement, contested: false);

    private string? EstablishSuccessor(int nation, int settlement, bool contested)
    {
        if (!HasDiplomacy) return "Enable diplomacy for peaceful recognition";
        if (!State.Settlements.TryGetValue(settlement, out var town) || town.Nation != nation || town.Capital ||
            town.AbandonedDay is not null || Occupant(town) is not null ||
            town.Movement is not RegionalMovement movement || movement.Stage != (contested ? MovementStage.Contested : MovementStage.Referendum) ||
            movement.Electorate < 5 ||
            movement.VotesFor * 5 < movement.Electorate * 3)
            return "A recognised vote and an unoccupied frontier settlement are required";
        if (State.Nations.Count >= 254) return "The historical atlas has no free country identifiers";
        var (sites, local, residents, people) = Partition(town);
        var seat = sites.FirstOrDefault(site => site.Complete && site.Kind is BuildingKind.TownHall or BuildingKind.CivicOffice);
        if (seat is null || !sites.Any(site => site.Complete && Rules.Buildings[site.Kind].Storage > 0))
            return "The settlement needs a completed seat and a general depot";
        var parent = State.Nations[nation];
        if (people.Count < 5 || people.Count == residents.Length)
            return "Both the successor and the parent need a resident population";
        int successor = State.Nations.Count;
        string name = IndependentName(town.Name);
        var profile = parent.Profile! with
        {
            Name = name, Motto = "", OriginId=null, Color = $"#{(0x486050u | (unchecked((uint)town.Id * 2654435761u) & 0xBFBFBFu)):X6}",
            FlagStyle = FlagStyle.Diagonal, FlagPng = null, Government = Government.Commonwealth, Traits = [NationTrait.CommunalCare]
        };
        var country = new Nation { Id = successor, Name = name, Profile = profile, OriginNation = nation,
            Capital = seat.Position, SeatBuilding = seat.Id, Computer = true, ConstructionAutomation = true,
            MealCoverage = parent.MealCoverage,
            Tax = Math.Min(parent.Tax, Rules.Nations.Governments[profile.Government].MaxTax) };
        if (State.World.Ages is {} settings)
        {
            country.Profile=profile=profile with { OriginId=null };
            var inherited=country.Knowledge=FoundKnowledge(country,settings);
            inherited.Age=CurrentAge(nation);
            inherited.Chronicle.Clear();
            inherited.Chronicle.Add(new(){Id="independence",Era=inherited.Age,Site=seat.Id,Day=Day,Source=parent.Name});
            inherited.Entered[inherited.Age]=Day;
            country.Research.Completed.UnionWith(parent.Research.Completed.Where(key=>AgeBook.Current.ById[key].Common));
        }
        else country.Research.Completed.UnionWith(parent.Research.Completed);
        if (_recon is not null) country.Intel.Explored = new byte[_recon.ByteCount];
        country.Intel.Nations.Add(nation);
        parent.Intel.Nations.Add(successor);
        State.Nations.Add(country);
        Array.Resize(ref _storage, State.Nations.Count);
        Array.Resize(ref _foodStorage, State.Nations.Count);
        Array.Resize(ref _beds, State.Nations.Count);
        Array.Resize(ref _policies, State.Nations.Count);
        _policies[successor] = new NationPolicy(Rules.Nations, profile);
        PrepareSeat(country, false);

        town.Capital = true;
        town.AnchorBuilding = seat.Id;
        town.Movement = movement with { Stage = contested ? MovementStage.Seceded : MovementStage.Recognised, Successor = successor };
        TransferRegionalAssets(parent, country, [town], sites, local, residents, people, people.Count / (float)residents.Length);
        if (contested) DeclareWar(successor, nation, $"Defend the secession of {name}");
        if (!HasLocalInventories && country.MealCoverage < .99f && FoodDays(successor, people.Count) < 2)
            ReviewFoodImports([country], State.Citizens.Values.Where(person => person.Health > 0)
                .Select(person => person.Nation).ToHashSet(), parent.Id);
        Record(HistoricalEventKind.Independence, successor, town.Id, name, town.Center, contested ?
            $"Seceded after a rejected referendum and an organised local garrison joined the movement" :
            $"Recognised by {parent.Name} after a {movement.VotesFor}–{movement.Electorate - movement.VotesFor} referendum",
            nation, witnesses: [nation, successor]);
        Tell(nation, $"{name} became independent after the regional referendum.");
        return null;
    }

    private HashSet<int> RegionalResidents(int nation, Citizen[] residents, HashSet<int> local)
    {
        var people = residents.Where(person => local.Contains(person.Home)).Select(person => person.Id).ToHashSet();
        var living = residents.Select(person => person.Id).ToHashSet();
        foreach (var work in State.Buildings.Values.Where(site => site.Nation == nation && site.Health > 0))
        {
            AssignPersonnel(work.Queue.Select(recruit => recruit.Citizen), local.Contains(work.Id));
            if (work.VesselWork is VesselProject hull) AssignPersonnel(hull.Crew, local.Contains(work.Id));
        }
        foreach (var ship in State.Vessels.Values.Where(ship => ship.Nation == nation))
            AssignPersonnel(ship.Crew.Concat(ship.Passengers), local.Contains(ship.HomePort));
        if(HasAges)
        {
            foreach(var trip in Studies(nation).Trips)AssignPersonnel(trip.Riders,local.Contains(trip.From));
            foreach(var wing in Studies(nation).Aviation)
                if(wing.Flight is {} flight)AssignPersonnel(flight.Passengers,local.Contains(wing.Base));
        }
        return people;

        void AssignPersonnel(IEnumerable<int> ids, bool transfer)
        {
            if (transfer) people.UnionWith(ids.Where(living.Contains));
            else people.ExceptWith(ids);
        }
    }

    public bool CanCedeSettlement(Settlement town)
    {
        if (town.Capital || town.AbandonedDay is not null || town.Residents == 0) return false;
        var (_, _, citizens, people) = Partition(town);
        return people.Count > 0 && people.Count < citizens.Length;
    }

    private void CedeSettlement(Settlement town, int recipient)
    {
        int ceding = town.Nation;
        var (sites, local, residents, people) = Partition(town);
        town.OccupyingNation = null;
        town.OccupationDays = 0;
        town.Movement = null;
        town.Labour = new LabourDispute();
        TransferRegionalAssets(State.Nations[ceding], State.Nations[recipient], [town], sites, local, residents, people, share: 0);
        UpdateSettlementTotals(advance: false);
        Record(HistoricalEventKind.Diplomacy, recipient, town.Id, town.Name, town.Center,
            $"{State.Nations[ceding].Name} agreed to transfer {town.Name}, its residents and local assets in the peace settlement",
            ceding, people.Count, [ceding, recipient]);
    }

    private void TransferRegionalAssets(Nation parent, Nation country, Settlement[] towns, Building[] sites, HashSet<int> local,
        Citizen[] parentCitizens, HashSet<int> people, float share, bool entireNation = false)
    {
        _policyPopulation = null;
        _deliveryNextId = -1; // Ownership can change without constructing or removing any sites.
        int nation = parent.Id;
        int successor = country.Id;
        var territory = towns.Select(t => t.Id).ToHashSet();
        foreach (var district in State.Settlements.Values)
            if (district.Nation == nation && district.District is { Joined: true } link && territory.Contains(link.Hub))
            {
                district.Nation = successor;
                territory.Add(district.Id);
            }
        var vessels = State.Vessels.Values.Where(ship => ship.Nation == nation && (entireNation || local.Contains(ship.HomePort)));
        foreach (var ruin in State.Ruins.Values.Where(r => r.Nation == nation &&
            (entireNation || local.Contains(r.RestoredBy) || r.RestoredBy == 0 && territory.Contains(r.Settlement))).ToArray())
            State.Ruins[ruin.Id] = ruin with { Nation = successor };
        foreach (var site in sites)
        {
            site.Nation = successor;
            site.OnCompletion = null;
            if (site.Factory is { } operation)
            {
                operation.OperatorPause = false;
                operation.AirPause = false;
                operation.PoweredBy = 0;
                operation.Working = false;
            }
            if (IsMonument(site.Kind))
            {
                site.MonumentPaidDay = 0;
                Record(HistoricalEventKind.Monument, successor, site.Id, Rules.Buildings[site.Kind].Name, site.Position,
                    $"{country.Name} assumed stewardship from {parent.Name}. Staff and fund upkeep to resume service.",
                    nation, witnesses: [nation, successor]);
            }
            site.RallyOrders = null;
            site.Rally = null;
            if (site.Kind != BuildingKind.Barracks) continue;
            site.AutomaticTrainingLimit = null;
            site.EnlistRemaining = 0;
            site.EnlistRole = default;
        }
        if(HasAges)
        {
            // Transfer the vehicle and its manifest once, according to the
            // departure terminal. Destination checks still run on the next tick.
            var previous=Studies(nation);var next=Studies(successor);
            foreach(var trip in previous.Trips.Where(t=>entireNation||local.Contains(t.From)).ToArray())
            {
                previous.Trips.Remove(trip);next.Trips.Add(trip);
            }
            foreach(var wing in previous.Aviation.Where(a=>entireNation||local.Contains(a.Base)||
                a.Base<0&&vessels.Any(v=>v.Id==-a.Base)).ToArray())
            {
                previous.Aviation.Remove(wing);next.Aviation.Add(wing);
            }
            foreach(var b in sites)
            {
                var d=b.Design!;
                d.Dispatch=false;d.Priority=false;
                if(d.CargoUntil>0&&d.CargoOwner==nation)d.CargoOwner=successor;
            }
        }
        // Resolve bookings before moving the ship and passengers to different
        // rosters. A new government cannot inherit an admission agreement.
        ReviewPassageTransfers(nation, local, entireNation);
        foreach (var ship in vessels)
        {
            ResetSeaQueue(ship);
            ship.Nation = successor;
            // Budgets and combat deployments need the new owner's consent.
            ship.Repair = null;
            if (ship.DefendingPort != 0)
            {
                ship.DefendingPort = 0;
                ship.Path.Clear();
                ship.Waypoint = 0;
            }
            if (ship.Commerce is not CommercialVoyage manifest) continue;
            // The old supplier's contract does not pass to a successor.
            // Keep the physical cargo and return it to the new owner's port.
            ReturnCommercialVessel(ship, manifest);
        }
        // Resolve allegiance first so a carrier's destination can be checked
        // independently of the home or workplace of its individual soldiers.
        foreach (var company in State.Companies.Values.Where(company => company.Nation == nation))
        {
            int[] transferred = company.Members.Where(people.Contains).ToArray();
            if (entireNation || transferred.Length > 0 && transferred.Length == company.Members.Length) company.Nation = successor;
            else if (transferred.Length > 0)
            {
                company.Members = company.Members.Where(id => !people.Contains(id)).ToArray();
                foreach (int id in transferred) State.Citizens[id].Company = 0;
            }
        }
        foreach (var person in parentCitizens)
        {
            bool crosses = people.Contains(person.Id);
            if (crosses)
            {
                person.Nation = successor;
                person.IslandCamp = 0;
            }
            if (person.Home != 0 && State.Buildings.TryGetValue(person.Home, out var home) && home.Nation != person.Nation)
                person.Home = 0;
            if (person.JoiningCompany != 0 && ActiveCompany(person.Nation, person.JoiningCompany) is null)
                person.JoiningCompany = 0;
            if (crosses || person.Workplace != 0 && State.Buildings.TryGetValue(person.Workplace, out var job) && job.Nation != person.Nation ||
                person.Freight is { } freight && (local.Contains(freight.Origin) || local.Contains(freight.Destination)) ||
                person.Supply is { } supply && (local.Contains(supply.Site) || !supply.Collected && local.Contains(supply.Source)) ||
                person.Resupply is { } run && (local.Contains(run.Depot) || ActiveCompany(person.Nation, run.Company) is null) ||
                person.Migration is { } move && local.Contains(move.Destination))
            {
                var relocation = person.Migration;
                Release(person);
                if (crosses && person.AgentMission != 0 && State.Missions.TryGetValue(person.AgentMission, out var mission))
                {
                    mission.Report = null;
                    mission.Stage = MissionStage.Lost;
                    person.AgentMission = 0;
                    person.Reserved = false;
                }
                if (crosses) person.PendingTasks = null;
                person.Order = Order.Hold;
                person.Objective = null;
                person.WorkOrder = WorkerOrder.Automatic;
                person.Orders.Clear();
                person.PatrolReturn = null;
                person.Storehouse = 0;
                if (relocation is { Transport: > 0 } && person.Embarked == relocation.Transport &&
                    State.Vessels.TryGetValue(person.Embarked, out var transport) &&
                    transport.Ferry is { } booking && booking.Group.Contains(person.Id))
                {
                    // The transport still owns the crossing. Clearing the trip
                    // here strands a passenger and turns their meals into cargo.
                    person.Migration = relocation;
                    person.Activity = Activity.Resting;
                }
                else if (relocation is not null && crosses && State.Buildings.TryGetValue(relocation.Destination, out var destination) &&
                    destination.Nation == person.Nation &&
                    (relocation.AdmittedNation is null || relocation.AdmittedNation == parent.Id || relocation.AdmittedNation == country.Id))
                {
                    relocation.AdmittedNation = null;
                    person.Migration = relocation;
                }
                else if (relocation is { UsesProvisions: true } && person.Rations > 0 && person.Cargo <= .001f)
                {
                    person.Cargo = person.Rations;
                    person.CargoKind = Resource.Food;
                    person.CargoAlreadyCounted = true;
                    person.Rations = 0;
                }
            }
        }
        foreach (var site in State.Buildings.Values.Where(site => site.Nation == nation || site.Nation == successor))
        {
            foreach (var trainee in site.Queue)
                if (trainee.Company != 0 && ActiveCompany(site.Nation, trainee.Company) is null) trainee.Company = 0;
            foreach (var recruit in site.Queue.Where(recruit => State.Citizens.TryGetValue(recruit.Citizen, out var person) &&
                         person.Nation != site.Nation).ToArray())
            {
                State.Citizens[recruit.Citizen].Reserved = false;
                site.Queue.Remove(recruit);
            }
            if (site.VesselWork is VesselProject hull && hull.Crew.Any(id => State.Citizens.TryGetValue(id, out var crew) && crew.Nation != site.Nation))
            {
                foreach (int id in hull.Crew)
                    if (State.Citizens.TryGetValue(id, out var crew)) crew.Reserved = false;
                site.VesselWork = null;
            }
        }
        foreach (var line in State.Railways.Values.Where(line => line.Nation == nation &&
                     (entireNation || local.Contains(line.From) || local.Contains(line.To))))
        {
            if (entireNation || local.Contains(line.From)) line.Nation = successor;
            if (!State.Buildings.TryGetValue(line.From, out var from) || !State.Buildings.TryGetValue(line.To, out var to) ||
                from.Nation != to.Nation) line.Closed = true;
        }
        foreach (var resource in Enum.GetValues<Resource>())
        {
            int index = (int)resource;
            if (resource == Resource.Gold)
            {
                double transfer = parent.Treasury * share;
                country.SetTreasury(country.Treasury + transfer);
                parent.SetTreasury(parent.Treasury - transfer);
            }
            else if (!HasLocalInventories)
            {
                float transfer = parent.Stock[index] * share;
                country.Stock[index] += transfer;
                parent.Stock[index] -= transfer;
            }
            else
            {
                float transfer = parent.LegacyReserve[index] * share;
                country.LegacyReserve[index] += transfer;
                parent.LegacyReserve[index] -= transfer;
                country.Stock[index] = country.LegacyReserve[index] + State.Buildings.Values
                    .Where(site => site.Nation == successor && site.Health > 0).Sum(site => LocalStock(site, resource));
                parent.Stock[index] = parent.LegacyReserve[index] + State.Buildings.Values
                    .Where(site => site.Nation == nation && site.Health > 0).Sum(site => LocalStock(site, resource));
            }
        }

        foreach (var town in towns)
        {
            town.Nation = successor;
            town.Life = null;
            if (town.District is { Joined: false }) town.District = null;
            town.Challenge = null;
            if (town.Governor is Office governor && !people.Contains(governor.Citizen))
            {
                LeaveOffice(parent, governor, "Town changed allegiance", town);
                town.Governor = null;
            }
        }
        SettlementRevision++;
        if (parent.Leader is Office office && people.Contains(office.Citizen))
        {
            LeaveOffice(parent, office, "Changed allegiance");
            parent.Leader = null;
        }
        State.RoadRevision++;
        RefreshAssignments();
        RefreshPeople();
        Borders.Update();
        if (_recon is not null) PrepareReconnaissance();
        Survey();
        PruneControlGroups();
        ReviewLeadership();
        ReviewCompanies();
    }

    private string IndependentName(string town)
    {
        string clean = town.Trim();
        string name = clean[..Math.Min(clean.Length, NationProfile.NameLimit)];
        if (!State.Nations.Any(nation => nation.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) return name;
        string suffix = $" {State.Nations.Count + 1}";
        return clean[..Math.Min(clean.Length, NationProfile.NameLimit - suffix.Length)] + suffix;
    }
}
