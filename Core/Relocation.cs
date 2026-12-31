namespace Sovereign.Core;

public sealed class ResidenceMove
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Transport { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool FacultyHousehold { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public WeatherParty? Weather { get; set; }
    public int FormerHome { get; set; }
    public int Destination { get; set; }
    public int BeganDay { get; set; }
    public string Reason { get; set; } = "";
    public int? AdmittedNation { get; set; }
    public bool UsesProvisions { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int FleeingTown { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Returning { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int OriginTown { get; set; }
}

public sealed partial class Simulation
{
    // Reservations include travellers from other nations. Keep this snapshot
    // local to one decision so cancellation, rerouting and death need no cache
    // invalidation. A batch placing several people adds each successful move.
    private Dictionary<int, int> ReservedBedsByHome()
    {
        var beds = new Dictionary<int, int>();
        foreach (var migrant in State.Citizens.Values)
            if (migrant.Health > 0) CountReservation(migrant, beds);
        return beds;
    }

    private static void CountReservation(Citizen person, Dictionary<int, int> beds)
    {
        if (person.Migration is { Destination: > 0 } move)
            beds[move.Destination] = beds.GetValueOrDefault(move.Destination) + 1;
    }

    private bool FreeToRelocate(Citizen person) =>
        person.Health > 0 && person.Unit is null && !person.Reserved && person.Embarked == 0 &&
        person.Migration is null && person.Court is null && person.IslandCamp == 0 && person.AgentMission == 0 &&
        person.Cargo == 0 && person.WorkOrder == WorkerOrder.Automatic && person.PendingTasks is not { Count: > 0 } &&
        person.Supply is null && person.Resupply is null && person.Freight is null && person.StrikeUntilDay <= Day &&
        person.Id != State.Nations[person.Nation].Leader?.Citizen &&
        !State.Settlements.Values.Any(town => town.Governor?.Citizen == person.Id && town.AbandonedDay is null);

    // Keep the person working until both a bed and a route are available.
    // Rotate the first search so a disconnected shore cannot stall a nation.
    private void ReviewHousingRequests(Nation nation, Citizen[] residents, bool severe, bool pressure)
    {
        List<Citizen>? applicants = null;
        foreach (var person in residents)
        {
            if (!pressure && person.SeekingHomeSince == 0) continue;
            bool unhoused = !State.Buildings.TryGetValue(person.Home, out var home) || home.Nation != nation.Id ||
                !home.Complete || home.Health <= 0;
            if ((!unhoused && Residents(home!.Id) <= Capacity(home)) || person.Migration is not null || person.Unit is not null)
            {
                person.SeekingHomeSince = 0;
                continue;
            }
            if (!person.Adult || !FreeToRelocate(person) ||
                person.SeekingHomeSince == 0 && (person.Happiness >= (severe ? 43 : 54) || unhoused && !severe)) continue;
            (applicants ??= []).Add(person);
        }
        if (applicants is null) return;
        var applicant = applicants[Day % applicants.Count];
        if (BeginRelocation(applicant, "Overcrowding")) return;
        if (applicant.SeekingHomeSince == 0)
        {
            applicant.SeekingHomeSince = Day;
            if (!applicants.Any(p => p != applicant && p.SeekingHomeSince > 0))
                Tell(nation.Id, $"{applicant.PersonalName} needs a reachable home. Build housing or restore access.");
        }
    }

    private Building? FindResidence(Citizen resident, Point prefer, int skip)
    {
        var reserved = ReservedBedsByHome();
        var options = State.Buildings.Values.Where(b => b.Id != skip && b.Nation == resident.Nation && b.Complete &&
                b.Health > 0 && Capacity(b) > Residents(b.Id) + reserved.GetValueOrDefault(b.Id) &&
                SameShore(resident.Position, b.Position) && SettlementOf(b)?.OccupyingNation is null)
            .OrderBy(b => b.Position.DistanceTo(prefer)).ThenBy(b => b.Id).ToArray();
        if (options.Length == 0) return null;
        var relatives = State.Citizens.Values.Where(c => c.Nation == resident.Nation && c.Health > 0 &&
            c.Id != resident.Id && c.Home > 0 && ImmediateFamily(c, resident)).Select(c => c.Home).ToHashSet();
        Building? best = null;
        float bestCost = float.PositiveInfinity;
        var nation = State.Nations[resident.Nation];
        foreach (var home in options)
        {
            var door = HomePosition(home, resident.Id);
            // The largest discounts are 12 for kin, 6 for work and 6 for
            // loyalty. Even a perfectly straight paved route cannot do better.
            if (resident.Position.DistanceTo(door) / Paving.Speed - 24 > bestCost) continue;
            var path = TravelRoute(resident.Position, door, resident.Nation);
            if (path.Count == 0) continue;
            var town = SettlementOf(home);
            float cost = TravelCost(resident.Position, path) - Math.Clamp(town?.Loyalty ?? 65, 0, 100) * .06f;
            if (town is { CapitalAccess: false }) cost += 12;
            bool work = false, kin = false;
            float shopping = HasLocalInventories && HasMonetaryEconomy ? 6 : 0;
            foreach (var nearby in _sites.Around(home.Position, 24))
            {
                if (nearby.Nation != nation.Id || !nearby.Complete || nearby.Health <= 0 ||
                    nearby.Position.DistanceTo(home.Position) > 24) continue;
                kin |= relatives.Contains(nearby.Id);
                work |= nearby.Id == resident.Workplace || Workers(nearby.Id) < StaffingLimit(nearby) && AutomaticJob(nation, nearby);
                if (shopping == 0 || nearby.Kind != BuildingKind.Marketplace || nearby.LastStaffedDay <= 0 ||
                    nearby.LastStaffedDay < Day - 1) continue;
                float food = FactoryStock(nearby, Resource.Food);
                if (food > .001f) shopping = Math.Min(shopping, GrainAsk(nation, food, nearby.Retail));
            }
            cost += shopping - (kin ? 12 : 0) - (work ? 6 : 0);
            if (best is null || cost < bestCost || cost == bestCost && home.Id < best.Id) (best, bestCost) = (home, cost);
        }
        return best;
    }

    private bool BeginRelocation(Citizen person, string reason, Building? destination = null)
    {
        if (person.Migration is not null || person.Unit is not null || person.Reserved || person.Embarked != 0 || !person.Adult ||
            person.Cargo > .001f || person.Id == State.Nations[person.Nation].Leader?.Citizen)
            return false;
        var home = destination ?? FindResidence(person, person.Position, person.Home);
        if (home is null) return false;
        Point entry = HomePosition(home, person.Id);
        var route = TravelRoute(person.Position, entry, person.Nation);
        if (route.Count == 0) return false;
        int former = person.Home;
        Release(person);
        person.WorkOrder = WorkerOrder.Automatic;
        person.GatherTarget = null;
        person.SeekingHomeSince = 0;
        person.Home = 0;
        person.Migration = new ResidenceMove { FormerHome = former, Destination = home.Id, BeganDay = Day, Reason = reason,
            OriginTown = State.World.LivingPopulation ? HomeTown(former) : 0 };
        _residents[former] = Math.Max(0, Residents(former) - 1);
        FollowRoute(person, entry, route);
        person.Activity = Activity.Migrating;
        return true;
    }

    private bool DelayedMove(Citizen person) =>
        person.Migration is { Destination: > 0 } move && person.Activity == Activity.Migrating &&
        Day - move.BeganDay >= 4 && person.WorkOrder == WorkerOrder.Automatic && !person.Reserved &&
        person.Unit is null && person.Embarked == 0 && person.Cargo == 0 &&
        person.PendingTasks is not { Count: > 0 } && person.Supply is null && person.Freight is null &&
        (move.AdmittedNation is not int host || ShelterOpen(person.Nation, host)) &&
        State.Buildings.TryGetValue(move.Destination, out var site) && site.Complete && site.Health > 0 &&
        site.Nation == (move.AdmittedNation ?? person.Nation) && person.Destination == HomePosition(site, person.Id);

    private bool ShelterOpen(int origin, int host) => !MayFight(origin, host) &&
        LiveTreaties(origin, host, TreatyKind.MilitaryAccess).Any(t => t.Proposer == origin);

    private bool AvailableResidence(Citizen person, ResidenceMove move,
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Building? home) =>
        State.Buildings.TryGetValue(move.Destination, out home) && home.Nation == (move.AdmittedNation ?? person.Nation) &&
        home.Complete && home.Health > 0 && Capacity(home) > Residents(home.Id) &&
        (move.Weather == null || SafeWeatherHome(person.Nation, home)) &&
        (!move.Returning || home.Settlement == move.FleeingTown && SettlementOf(home) is { AbandonedDay: null, OccupyingNation: null }) &&
        (move.FleeingTown == 0 || SettlementOf(home) is not { } target || !UnderSiege(target));

    private void ContinueRelocation(Citizen person)
    {
        var moving = person.Migration!;
        if (moving.Weather is { } party)
        {
            ContinueWeatherJourney(person, moving, party);
            return;
        }
        if (moving.Transport != 0)
        {
            ReachFamilyShip(person, moving);
            return;
        }
        int origin = person.Nation;
        if (moving.FleeingTown > 0 && State.Settlements.TryGetValue(moving.FleeingTown, out var siege) &&
            (moving.AdmittedNation is int host && !ShelterOpen(origin, host) ||
                !AvailableResidence(person, moving, out _) || person.RouteFailures >= 3))
        {
            RedirectRefugees(person, moving, siege);
            return;
        }
        if (HasAges&&moving.FacultyHousehold&&moving.AdmittedNation is int visiting)
        {
            var group=TravellingFamily(person,moving);
            if(!ShelterOpen(origin,visiting)||!AvailableResidence(person,moving,out var destination)||
                Capacity(destination)-Residents(destination.Id)<group.Length||person.RouteFailures>=3)
            {
                foreach(var member in group)
                {
                    var route=member.Migration!;
                    route.FacultyHousehold=false;route.Reason="Returning from a cancelled post";
                    route.AdmittedNation=null;route.Destination=route.FormerHome;
                    member.Path.Clear();member.Waypoint=0;member.RouteFailures=0;
                    if(member.CareerStudy is {} scholar){scholar.HostCode=0;scholar.ContractSite=0;}
                }
                Tell(visiting,"The household turned back. Restore passage and check the receiving home.");
                return;
            }
        }
        if (moving.AdmittedNation is int receiving && !ShelterOpen(origin, receiving))
        {
            moving.Reason = "Returning after passage closed";
            moving.AdmittedNation = null;
            moving.Destination = moving.FormerHome;
        }
        if (!AvailableResidence(person, moving, out var home) || person.RouteFailures >= 3)
        {
            moving.AdmittedNation = null;
            var replacement = FindResidence(person, person.Position, moving.Destination);
            if (replacement is null)
            {
                // A failed domestic move should not keep a worker out of
                // the labour force. Cross-border travellers retain their packs.
                if (!moving.UsesProvisions && person.Adult)
                {
                    person.SeekingHomeSince = Math.Max(1, moving.BeganDay);
                    person.Migration = null;
                }
                else moving.Destination = 0;
                person.NextAction = Time + Rules.SecondsPerDay * .5f;
                person.Activity = Activity.Idle;
                return;
            }
            moving.Destination = replacement.Id;
            person.RetryRouteAt = 0;
            person.RouteFailures = 0;
            home = replacement;
        }
        Point at = HomePosition(home, person.Id);
        if (person.Position.DistanceTo(at) > .8f)
        {
            if (!Travel(person, at)) person.NextAction = Time + 2;
            return;
        }
        if (moving.FleeingTown > 0||HasAges&&moving.FacultyHousehold&&moving.AdmittedNation.HasValue)
        {
            var family = TravellingFamily(person, moving);
            if (Capacity(home) - Residents(home.Id) < family.Length &&
                State.Settlements.TryGetValue(moving.FleeingTown, out var town))
            {
                RedirectRefugees(person, moving, town);
                return;
            }
            if (family.Any(p => p.Embarked != 0 || p.Position.DistanceTo(HomePosition(home, p.Id)) > .8f))
            {
                person.NextAction = Time + .5f;
                return;
            }
            foreach (var traveller in family) FinishRelocation(traveller, home, traveller.Migration!);
            return;
        }
        FinishRelocation(person, home, moving);
    }

    private void FinishRelocation(Citizen person, Building home, ResidenceMove moving)
    {
        int origin = person.Nation;
        if (moving.FleeingTown > 0 || moving.Weather != null)
        {
            person.Path.Clear();
            person.Waypoint = 0;
        }
        if (moving.AdmittedNation.HasValue && origin != home.Nation)
        {
            RecordDeparture(person, home.Nation);
            person.Nation = home.Nation;
            _reviewRosterCurrent = false;
            if(HasAges&&person.CareerStudy is {Work:>0} scientist)
                ExchangeLead(home.Nation,origin,"Visiting scholar",.18f,scientist.Field);
        }
        if (moving.Returning || person.Refuge is { } originTown && home.Nation == originTown.Nation &&
            home.Settlement == originTown.Town && SettlementOf(home) is { OccupyingNation: null })
            person.Refuge = null;
        else if (moving.FleeingTown > 0 && State.Settlements.TryGetValue(moving.FleeingTown, out var departed) &&
            moving.FleeingTown != home.Settlement)
            person.Refuge ??= new(origin, departed.Id, departed.Name, moving.FormerHome, Day);
        RecordTownMove(origin, moving.OriginTown > 0 ? moving.OriginTown : HomeTown(moving.FormerHome), home,
            moving.FleeingTown > 0 && !moving.Returning);
        person.Home = home.Id;
        person.Migration = null;
        person.Activity = Activity.Resting;
        person.RestedDay = Day;
        _residents[home.Id] = Residents(home.Id) + 1;
        if (moving.UsesProvisions && person.Rations > 0)
        {
            person.Cargo = person.Rations;
            person.CargoKind = Resource.Food;
            person.CargoAlreadyCounted = true;
            person.Rations = 0;
        }
        if(HasAges&&person.Nation!=origin)ArrivingResearcher(person);
        if (person.Nation == origin)
            Record(HistoricalEventKind.Relocation, origin, person.Id, person.PersonalName, person.Position,
                moving.Reason, home.Id, moving.FormerHome);
        else
            Record(HistoricalEventKind.Immigration, person.Nation, person.Id, person.PersonalName, person.Position,
                moving.Returning ? $"Returned home after taking shelter in {State.Nations[origin].Name}" :
                moving.FleeingTown > 0 ? $"Found refuge after fleeing the siege in {State.Nations[origin].Name}" :
                    $"Arrived from {State.Nations[origin].Name} under a shelter agreement", origin);
        if (moving.FleeingTown > 0 && !moving.Returning && person.Adult && person.ReceptionGrantDay == 0 &&
            PolicyActive(person.Nation, CivicPolicy.RefugeeReception))
        {
            var host = State.Nations[person.Nation];
            float grant = Rules.DailyWage * 2;
            bool paid = CanFundInitiative(host, grant);
            if (paid)
            {
                host.Spend(Resource.Gold, grant);
                person.Wealth += grant;
                person.ReceptionGrantDay = Day;
            }
            Record(HistoricalEventKind.CivicPolicy, host.Id, person.Id, person.PersonalName, home.Position,
                paid ? $"Received {grant:0.##} gold on arrival under refugee reception" :
                    "Arrival grant withheld to protect wages and the defence reserve", home.Id);
        }
        if (moving.Reason == "Overcrowding")
            Tell(person.Nation, $"{person.PersonalName} found a new home after overcrowding.");
    }
}
