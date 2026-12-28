using System.Collections.Immutable;

namespace Sovereign.Core;

public enum Culture { Vale, Estuary, Highland, Heath, Fen, Orchard }
public enum Belief { Unaffiliated, HearthCircle, TideObservance, LanternSociety }
public enum CommunityProgramme { OpenForum, LanguageClasses, SharedMeals, GuestSpeakers }
public sealed record CommunitySession(int Nation, int Day, CommunityProgramme Programme, Culture Language,
    Belief? Speaker, int Learners, int Served, float Support);

public sealed record ShelterPreview(int Origin, int Destination, int Household, ImmutableArray<int> Travellers,
    float Food, int Index, int Choices, string? Problem = null, bool NeedsPassage = false);

public sealed record LanguageStudy(int Citizen, float Progress, float DailyGain, int Mentor, string? Blocker, int Interpreter = 0);
public sealed record CommunityOutlook(Culture? Language, CommunityProgramme Programme, bool Hosted, bool Teaching,
    bool MarketExchange, int Present, int Plural, LanguageStudy[] Students);

public sealed partial class Simulation
{
    public static string ProgrammeName(CommunityProgramme programme) => programme switch
    {
        CommunityProgramme.LanguageClasses => "Language classes",
        CommunityProgramme.SharedMeals => "Shared meals",
        CommunityProgramme.GuestSpeakers => "Guest speakers",
        _ => "Open forum"
    };

    public static string BeliefName(Belief group) => group switch
    {
        Belief.HearthCircle => "Hearth Circle", Belief.TideObservance => "Tide Observance",
        Belief.LanternSociety => "Lantern Society", _ => "Unaffiliated"
    };

    public bool SetCommunityProgramme(int nation, int townId, CommunityProgramme programme)
    {
        if (!State.World.LivingPopulation || !Enum.IsDefined(programme) ||
            !State.Settlements.TryGetValue(townId, out var town) || town.Nation != nation ||
            town.AbandonedDay is not null || Occupant(town) is not null || town.Programme == programme) return false;
        town.Programme = programme;
        Record(HistoricalEventKind.CivicPolicy, nation, town.Id, town.Name, town.Center,
            $"Meeting house priority changed to {ProgrammeName(programme)}", town.Id);
        return true;
    }

    private Culture FoundingCulture(int nation) => (Culture)RandomInt(unchecked(18679459 + nation * 56123), Enum.GetValues<Culture>().Length);

    private bool CommunityService(Building site) =>
        site.Kind is BuildingKind.MeetingHouse or BuildingKind.School or BuildingKind.University or BuildingKind.Marketplace &&
        site.Complete && site.Health > 0 && OnDuty(site);

    public CommunityOutlook? InspectCommunity(int viewer, int townId)
    {
        if (!State.World.LivingPopulation || !State.Settlements.TryGetValue(townId, out var town) ||
            town.AbandonedDay is not null || viewer >= 0 && town.Nation != viewer) return null;
        var residents = State.Citizens.Values.Where(person => person.Health > 0 && person.Nation == town.Nation &&
            person.Embarked == 0 && person.Position.DistanceTo(town.Center) <= 40 &&
            State.Buildings.TryGetValue(person.Home, out var home) && home.Settlement == town.Id).ToArray();
        var services = State.Buildings.Values.Where(site => site.Nation == town.Nation &&
            site.Settlement == town.Id && CommunityService(site)).ToArray();
        return PlanLearning(town, residents, services);
    }

    // Freeze speakers before any learner finishes. A newly bilingual adult
    // cannot teach another resident until the following daily review.
    private CommunityOutlook PlanLearning(Settlement town, Citizen[] residents, IEnumerable<Building> services)
    {
        bool open = Occupant(town) is null;
        bool hosted = open && services.Any(site => site.Kind == BuildingKind.MeetingHouse);
        bool teaching = services.Any(site => site.Kind is BuildingKind.School or BuildingKind.University);
        bool exchange = open && (town.Accounts?.LastImports?.Values.Any(n => n > 0) == true ||
            town.Accounts?.LastExports?.Values.Any(n => n > 0) == true) &&
            services.Any(site => site.Kind == BuildingKind.Marketplace);
        int plural = residents.Count(c => c.CommunityCulture is not null);
        if (residents.Length < 3) return new(null, town.Programme, hosted, teaching, exchange, residents.Length, plural, []);
        var language = residents.GroupBy(person => person.CommunityCulture ?? person.Culture)
            .OrderByDescending(group => group.Count()).ThenBy(group => group.Key).First().Key;
        var students = residents.Where(c => !c.Speaks(language)).ToArray();
        var programme = town.Programme;
        if (hosted && State.Nations[town.Nation].Computer)
            programme = residents.Any(person => person.Hunger >= 28) ? CommunityProgramme.SharedMeals :
                students.Length > 0 ? CommunityProgramme.LanguageClasses :
                Day % 3 == 0 ? CommunityProgramme.GuestSpeakers : CommunityProgramme.OpenForum;
        if (students.Length == 0) return new(language, programme, hosted, teaching, exchange, residents.Length, plural, []);
        var speakers = residents.Where(c => c.Adult && c.Hunger <= 32 && c.Happiness >= 53 && c.Speaks(language)).ToArray();
        var mentors = speakers.Where(c => c.Household > 0)
            .GroupBy(c => (c.Home, c.Household)).ToDictionary(g => g.Key, g => g.Min(c => c.Id));
        // One volunteer helps one learner at the daily class. The home mentor
        // remains independent and cannot be counted again for the same pupil.
        var interpreters = hosted && programme == CommunityProgramme.LanguageClasses
            ? speakers.Where(c => c.CommunityCulture.HasValue && c.Unit == null && !c.Reserved)
                .OrderBy(c => c.Id).ToList() : [];
        var plans = new LanguageStudy[students.Length];
        for (int i = 0; i < students.Length; i++)
        {
            var student = students[i];
            int mentor = mentors.GetValueOrDefault((student.Home, student.Household));
            string? blocked = student.Hunger > 32 ? "Needs food first" :
                student.Happiness < 53 ? "Needs at least 53% happiness" :
                student.Workplace == 0 && !hosted && !teaching && mentor == 0 && !exchange
                    ? "Needs a job, household mentor or active local service" : null;
            int interpreter = 0;
            if (blocked == null && interpreters.Count > 0)
            {
                int match = interpreters.FindIndex(c => c.Id != mentor && (c.Speaks(student.Culture) ||
                    student.CommunityCulture is { } second && c.Speaks(second) ||
                    student.FurtherLanguages?.Any(c.Speaks) == true));
                if (match >= 0)
                {
                    interpreter = interpreters[match].Id;
                    interpreters.RemoveAt(match);
                }
            }
            bool translated=HasAges&&teaching&&services.Any(s=>s.Kind==BuildingKind.School&&s.Design is {Paused:false} d&&d.ToolUntil>Day);
            float gain = blocked is not null ? 0 : (translated?.02f:0)+(hosted ? .052f : .03f) + (teaching ? .015f : 0) +
                (hosted && programme == CommunityProgramme.LanguageClasses ? .028f : 0) +
                (mentor != 0 ? .02f : 0) + (exchange ? .012f : 0) + (interpreter != 0 ? .02f : 0);
            float progress = student.LearningLanguage is { } previous ? previous == language ? student.Integration : 0 :
                student.CommunityCulture.HasValue ? 0 : student.Integration;
            plans[i] = new(student.Id, progress, gain, mentor, blocked, interpreter);
        }
        return new(language, programme, hosted, teaching, exchange, residents.Length, plural, plans);
    }

    public string? FamilyLessonPause(Citizen person)
    {
        if (person.Parent == 0 || person.Household <= 0 ||
            !State.Citizens.TryGetValue(person.Parent, out var parent) || parent.Nation != person.Nation ||
            parent.Home != person.Home || parent.Household != person.Household || !parent.Adult || parent.Health <= 0 ||
            !State.Buildings.TryGetValue(person.Home, out var home) || !State.Settlements.TryGetValue(home.Settlement, out var town))
            return "Needs a parent in the same household";
        if (parent.Migration != null || person.Migration != null || parent.Embarked != 0 || person.Embarked != 0 ||
            parent.Position.DistanceTo(town.Center) > 40 || person.Position.DistanceTo(town.Center) > 40)
            return "Waiting for the family to return";
        if (person.Hunger > 32 || parent.Hunger > 32) return "Needs food first";
        return person.Happiness < 53 || parent.Happiness < 53 ? "Needs at least 53% happiness for both" : null;
    }

    private void LearnAtHome(Citizen person, Settlement town)
    {
        // A family can carry a language home after living abroad. Speaking
        // it need not change anyone's cultural or religious affiliation.
        if (person.Parent == 0 || FamilyLessonPause(person) != null) return;
        var parent = State.Citizens[person.Parent];
        Culture? subject = person.LearningLanguage is { } lesson && parent.Speaks(lesson) && !person.Speaks(lesson)
            ? lesson : null;
        if (subject == null && !person.Speaks(parent.Culture)) subject = parent.Culture;
        if (subject == null && parent.CommunityCulture is { } local && !person.Speaks(local)) subject = local;
        if (subject == null && parent.FurtherLanguages != null)
            foreach (var item in parent.FurtherLanguages)
                if (!person.Speaks(item)) { subject = item; break; }
        if (subject is not Culture language) return;
        if (person.LearningLanguage != language) person.Integration = 0;
        person.LearningLanguage = language;
        person.LearningAtHome = true;
        person.Integration = Math.Min(1, person.Integration + .05f);
        if (person.Integration < 1) return;
        person.FurtherLanguages = [.. person.FurtherLanguages ?? [], language];
        person.LearningAtHome = false;
        person.LearningLanguage = null;
        // A completed home lesson cannot grant immediate integration in a new town.
        person.Integration = person.CommunityCulture == null ? 0 : 1;
        Record(HistoricalEventKind.Community, person.Nation, person.Id, person.PersonalName, town.Center,
            $"Learned {language} at home with {parent.PersonalName}", town.Id);
    }

    internal void ReviewCommunities()
    {
        if (!State.World.LivingPopulation) return;
        var hosts = State.Buildings.Values.Where(CommunityService).ToLookup(site => (site.Nation, site.Settlement));
        var communities = State.Citizens.Values.Where(person => person.Health > 0 && person.Home != 0 &&
                State.Buildings.ContainsKey(person.Home)).ToLookup(person => State.Buildings[person.Home].Settlement);
        foreach (var town in State.Settlements.Values.Where(town => town.AbandonedDay is null))
        {
            var residents = communities[town.Id].Where(person => person.Nation == town.Nation &&
                person.Embarked == 0 && person.Position.DistanceTo(town.Center) <= 40).ToArray();
            if (residents.Length < 3) continue;
            var outlook = PlanLearning(town, residents, hosts[(town.Nation, town.Id)]);
            if (outlook.Language is not Culture language) continue;
            bool hosted = outlook.Hosted;
            var programme = outlook.Programme;
            // One turn per community, including unaffiliated residents. No creed has a permanent advantage.
            var groups = hosted ? residents.Where(p => p.Adult).Select(p => p.Belief).Distinct().Order().ToArray() : [];
            Belief? speaker = groups.Length > 1 && programme == CommunityProgramme.GuestSpeakers ?
                groups[(Day + town.Id) % groups.Length] : null;
            int learners = 0, index = 0;
            foreach (var resident in residents)
            {
                if (index < outlook.Students.Length && outlook.Students[index].Citizen == resident.Id)
                {
                    var plan = outlook.Students[index++];
                    if (plan.DailyGain > 0)
                    {
                        resident.LearningAtHome = false;
                        resident.LearningLanguage = language;
                        learners++;
                        resident.Integration = Math.Min(1, plan.Progress + plan.DailyGain);
                        if (resident.Integration >= 1)
                        {
                            bool adoption = resident.CommunityCulture == null;
                            if (adoption) resident.CommunityCulture = language;
                            else resident.FurtherLanguages = [.. resident.FurtherLanguages ?? [], language];
                            resident.LearningLanguage = null;
                            string result = adoption
                                ? $"Adopted a local {language} identity while keeping their {resident.Culture} origins"
                                : $"Learned {language} while retaining their {resident.Culture} and {resident.CommunityCulture} identities";
                            if (plan.Interpreter != 0) result += $" with help from {State.Citizens[plan.Interpreter].PersonalName}";
                            Record(HistoricalEventKind.Community, resident.Nation, resident.Id, resident.PersonalName, town.Center,
                                result, town.Id);
                        }
                    }
                }
                else if (resident.Speaks(language)) LearnAtHome(resident, town);
                if (speaker is Belief guest && resident.Belief != guest && resident.Adult &&
                    resident.Happiness >= 65 && resident.Hunger < 27 &&
                    RandomInt(unchecked(Day * 1567 + resident.Id * 7159), resident.Belief == Belief.Unaffiliated ? 42 : 126) == 0)
                {
                    var former = resident.Belief;
                    resident.Belief = guest;
                    Record(HistoricalEventKind.Community, resident.Nation, resident.Id, resident.PersonalName, town.Center,
                        $"Chose a new affiliation after a guest meeting. {BeliefName(former)} → {BeliefName(guest)}", town.Id);
                }
            }
            if (hosted)
            {
                int served = 0;
                foreach (var recipient in residents.Where(person => person.Hunger >= 28)
                    .OrderByDescending(person => person.Hunger).ThenBy(person => person.Id)
                    .Take(programme == CommunityProgramme.SharedMeals ? 4 : 1))
                {
                    float offered = SpendNear(town.Nation, Resource.Food, Rules.Meal / 2, town.Center);
                    if (offered <= 0) break;
                    recipient.Hunger = Math.Max(0, recipient.Hunger - offered / Rules.Meal * 12);
                    served++;
                }
                float support = programme == CommunityProgramme.OpenForum ? 3 :
                    1 + Math.Min(2, served + (programme == CommunityProgramme.LanguageClasses ? learners : 0));
                town.LastGathering = new(town.Nation, Day, programme, language, speaker, learners, served, support);
            }
        }
        if (!HasLocalInventories || !HasDiplomacy) return;
        foreach (var nation in State.Nations.Where(nation => nation.Computer && !nation.Administration.Paused && nation.MealCoverage < .9f && Day % 3 == nation.Id % 3))
        {
            // During a siege the evacuation review has already checked safety,
            // dependants and domestic options. Hunger cannot bypass that decision.
            if (State.Settlements.Values.Any(t => t.Nation == nation.Id && UnderSiege(t))) continue;
            foreach (int partner in State.Treaties.Values.Where(treaty => treaty.Kind == TreatyKind.MilitaryAccess &&
                         treaty.Proposer == nation.Id && treaty.Ended is null && Day < treaty.Expires)
                         .Select(treaty => treaty.Receiver).Distinct().Order())
                if (ShelterHousehold(nation.Id, partner) is null) break;
        }
    }

    // Only the confirmation summary crosses into the player interface. The host's
    // building, location, routes and exact stocks stay private.
    private sealed record ShelterJourney(Citizen[] Family, Building Home, List<Point>[] Paths, FamilyCrossing? Crossing = null);

    public ShelterPreview PreviewShelter(int origin, int destination, int index = 0) =>
        PlanShelter(origin, destination, index, null).Summary;

    private (ShelterPreview Summary, ShelterJourney? Journey) PlanShelter(int origin, int destination,
        int index, ShelterPreview? accepted)
    {
        (ShelterPreview, ShelterJourney?) Blocked(string reason, bool needsPassage = false) =>
            (new(origin, destination, 0, [], 0, 0, 0, reason, needsPassage), null);
        const string changed = "The household or its travel needs changed. Review the travellers again.";
        if (!State.World.LivingPopulation || !HasLocalInventories || !HasDiplomacy || !ValidParties(origin, destination) ||
            !KnowsNation(origin, destination) || MayFight(origin, destination))
            return Blocked("Cross-border shelter requires peace, living communities, local stores and diplomacy.");
        if (!ShelterOpen(origin, destination))
            return Blocked("The host must grant us military access for civilian passage. Review the terms before sending an offer.", true);
        if (FoodDays(destination, Population(destination)) < 4)
            return Blocked("The receiving nation does not have food reserves for more residents");
        var households = State.Citizens.Values.Where(person => person.Nation == origin && person.Health > 0 && person.Household != 0)
            .GroupBy(person => person.Household).Where(group => group.Any(person => person.Adult) && group.All(FreeToRelocate))
            .OrderByDescending(group => group.Average(person => person.Hunger)).ThenBy(group => group.Key).ToArray();
        if (accepted is not null)
        {
            if (accepted.Origin != origin || accepted.Destination != destination || accepted.Problem is not null)
                return Blocked(changed);
            index = Array.FindIndex(households, group => group.Key == accepted.Household);
            if (index < 0) return Blocked(changed);
        }
        if (households.Length == 0) return Blocked("No household can travel together");
        index = Math.Clamp(index, 0, households.Length - 1);
        var family = households[index].ToArray();
        var summary = new ShelterPreview(origin, destination, households[index].Key, [.. family.Select(p => p.Id)],
            family.Length * RationCapacity, index, households.Length);
        if (accepted is not null && (accepted.Food != summary.Food || accepted.Travellers.IsDefault ||
            !accepted.Travellers.SequenceEqual(summary.Travellers))) return Blocked(changed);
        var reserved = ReservedBedsByHome();
        var homes = State.Buildings.Values.Where(site => site.Nation == destination && site.Complete && site.Health > 0 &&
                SettlementOf(site)?.OccupyingNation is null &&
                Capacity(site) - Residents(site.Id) - reserved.GetValueOrDefault(site.Id) >= family.Length)
            .OrderBy(site => site.Position.DistanceTo(family[0].Position)).ThenBy(site => site.Id).ToArray();
        if (homes.Length == 0) return (summary with { Problem = "No receiving home has room for the complete household" }, null);
        var paths = new List<Point>[family.Length];
        Building? home = null;
        foreach (var candidate in homes)
        {
            int i = 0;
            for (; i < family.Length; i++)
            {
                var person = family[i];
                if (!SameShore(person.Position, candidate.Position)) break;
                paths[i] = TravelRoute(person.Position, HomePosition(candidate, person.Id), origin);
                if (paths[i].Count == 0) break;
            }
            if (i != family.Length) continue;
            home = candidate;
            break;
        }
        if (home is null) return (summary with { Problem = "The household cannot travel to any receiving home" }, null);
        if (!CanPayNearby(origin, new() { [Resource.Food] = summary.Food }, family[0].Position))
            return (summary with { Problem = "The household needs four days of food to travel" }, null);
        return (summary, new(family, home, paths));
    }

    public string? ShelterHousehold(int origin, int destination, ShelterPreview? accepted = null)
    {
        var (summary, journey) = PlanShelter(origin, destination, 0, accepted);
        if (journey is null) return summary.Problem;
        StartJourney(origin, journey, summary.Food);
        return null;
    }

    private void StartJourney(int origin, ShelterJourney journey, float food, Settlement? siege = null, bool returning = false,
        WeatherIncident? warning = null)
    {
        var (family, home, paths, crossing) = journey;
        int destination = home.Nation;
        var receiving = State.Nations[destination];
        if (food > 0)
        {
            float packed = SpendNear(origin, Resource.Food, food, family[0].Position);
            State.Nations[origin].UsedToday[(int)Resource.Food] -= packed;
        }
        if (crossing is not null)
            State.Vessels[crossing.Ship].Ferry = new(crossing.Origin, crossing.Landing, [.. family.Select(p => p.Id)]);
        WeatherParty? party = warning == null ? null : new(warning.Id, family[0].Id);
        string reason = warning != null ? $"Evacuation from {warning.Kind.ToString().ToLowerInvariant()}" : returning ? "Returning home after a siege" :
            siege is null ? "Cross-border shelter" : $"Fleeing the siege of {siege.Name}";
        for (int i = 0; i < family.Length; i++)
        {
            var person = family[i];
            int former = person.Home;
            Release(person);
            person.WorkOrder = WorkerOrder.Automatic;
            person.Home = 0;
            person.SeekingHomeSince = 0;
            person.Migration = new ResidenceMove { FormerHome = former, Destination = home.Id, BeganDay = Day,
                OriginTown = HomeTown(former), Weather = party, Reason = reason, AdmittedNation = origin == destination ? null : destination,
                FleeingTown = siege?.Id ?? 0, Returning = returning, UsesProvisions = food > 0, Transport = crossing?.Ship ?? 0 };
            if (food > 0) person.Rations = food / family.Length;
            _residents[former] = Math.Max(0, Residents(former) - 1);
            FollowRoute(person, crossing is null ? HomePosition(home, person.Id) :
                Entrance(State.Buildings[crossing.Origin], person.Id), paths[i]);
            person.Activity = Activity.Migrating;
            Record(HistoricalEventKind.Relocation, origin, person.Id, person.PersonalName, person.Position,
                warning != null ? $"Left for shelter during {warning.Kind.ToString().ToLowerInvariant()}" :
                siege is null ? $"Set out for shelter in {receiving.Name}" : reason, home.Id,
                witnesses: warning != null ? [origin] : siege is null ? [origin, destination] : null);
        }
        if (returning) Tell(origin, "A sheltered household has set out for home.");
        else if (siege is not null) Tell(origin, $"A household is evacuating {siege.Name}.");
    }
}
