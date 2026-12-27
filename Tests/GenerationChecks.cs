namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyLocalTransition(Balance rules)
    {
        var game = New(rules, 42, world: new WorldSettings(Nations: 2, LivingPopulation: true));
        var state = game.State;
        var town = state.Settlements.Values.Single(t => t.Nation == 0 && t.Capital);
        town.Tier = SettlementTier.Town;
        var residents = state.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        var field = game.AddBuilding(0, BuildingKind.Farm, town.Center + new Point(-10, -8), 1);
        var works = game.AddBuilding(0, BuildingKind.Foundry, town.Center + new Point(13, 0), 1);
        field.Settlement = works.Settlement = town.Id;
        void Transition(Simulation sim, Government government)
        {
            var district = sim.State.Settlements[town.Id];
            var winner = sim.State.Citizens.Values.First(c => c.Nation == 0 && c.Id != district.Governor?.Citizen &&
                c.Id != sim.State.Nations[0].Leader?.Citizen);
            district.Challenge = new(winner.Id, winner.PersonalName, sim.Day, sim.Day, 5, 5, 0, 0);
            sim.InstallTransition(district, winner, government, "Constitutional transition");
            sim.ReviewLocalGovernments();
        }
        Transition(game, Government.Monarchy);
        void Season(Simulation sim, int work)
        {
            foreach (var person in sim.State.Citizens.Values.Where(c => c.Nation == 0)) person.Workplace = work;
            for (int day = 0; day < rules.Settlements.SpecialityCooldown + 1; day++)
            {
                sim.State.Tick += (long)(rules.SecondsPerDay * rules.TickRate);
                sim.ReviewLocalGovernments();
            }
        }
        Season(game, field.Id);
        if (town.Speciality != SettlementSpeciality.Agriculture || town.Governor is not { NextDay: 0 } prior)
            throw new InvalidOperationException("No appointed governor for the agricultural town.");
        var mirror = Load(rules, game.Save());
        foreach (var sim in new[] { game, mirror })
        {
            Transition(sim, Government.Commonwealth);
            var district = sim.State.Settlements[town.Id];
            if (district.Governor is not { } elected || elected.NextDay != sim.Day + sim.Policy(0).Government.TermDays ||
                elected.Sequence != prior.Sequence + 1 || elected.Citizen == prior.Citizen ||
                !elected.Reason.Contains("Elected") || elected.Citizen == sim.State.Nations[0].Leader?.Citizen)
                throw new InvalidOperationException($"A change to elections left a permanent appointment. {district.Governor}");
            Season(sim, works.Id);
            if (district.Speciality != SettlementSpeciality.Industry || district.Governor != elected)
                throw new InvalidOperationException("Industrial change interrupted the term or failed to register.");
            Transition(sim, Government.Monarchy);
            if (district.Governor is not { NextDay: 0 } appointed || !appointed.Reason.Contains("Appointed") ||
                appointed.Sequence != elected.Sequence + 1 || appointed.Citizen == elected.Citizen)
                throw new InvalidOperationException("The prior local ballot survived a change to appointments.");
        }
        if (game.Save() != mirror.Save()) throw new InvalidOperationException("Governor succession diverged.");
        Console.WriteLine("PASS local appointment, election, change of industry and appointment after a national transition.");
    }

    // Exercise the same community reviews as a daily language class, without
    // expiring the short ferry permits in the crossing scenario.
    private void StudyInExile(Citizen parent, Citizen traveller)
    {
        var district = State.Settlements[State.Buildings[parent.Home].Settlement];
        var hosts = State.Citizens.Values.Where(c => c.Nation == 1 && c.BirthNation == 1).ToArray();
        Culture local = hosts[0].Culture;
        if (local == parent.Culture) local = Enum.GetValues<Culture>().First(l => l != parent.Culture);
        foreach (var host in hosts) host.Culture = local;
        var meeting = AddBuilding(1, BuildingKind.MeetingHouse, district.Center + new Point(10, 6), 1);
        meeting.Settlement = district.Id;
        district.Programme = CommunityProgramme.LanguageClasses;
        var teacher = hosts.First(h => h.Adult && h.Embarked == 0 && h.Id != State.Nations[1].Leader?.Citizen);
        teacher.Workplace = meeting.Id;
        teacher.Position = BuildingEntrance(meeting);
        teacher.Activity = Activity.Working;
        parent.Happiness = traveller.Happiness = 76;
        RefreshAssignments();
        RefreshPeople();
        for (int i = 0; i < 16 && !traveller.Speaks(local); i++) ReviewCommunities();
        if (!traveller.Speaks(local) || traveller.Culture != parent.Culture || traveller.BirthNation != 0)
            throw new InvalidOperationException($"Class failed. {traveller.Culture} {traveller.Integration} {local}");
    }

    private void FollowDescendants(Citizen elder, Citizen returned)
    {
        var state = State;
        foreach (var nation in state.Nations)
        {
            var depot = CourtSeat(nation)!;
            depot.Inventory![(int)Resource.Food] += 620;
            nation.Stock[(int)Resource.Food] += 620;
        }
        var district = state.Settlements[state.Buildings[returned.Home].Settlement];
        var language = returned.CommunityCulture!.Value;
        var original = returned.Culture;
        var belief = returned.Belief;
        returned.MaturesOn = Day + 2;
        for (int i = 0; i < 3 * Rules.SecondsPerDay * Rules.TickRate && !returned.Adult; i++) Advance();
        if (!returned.Adult) throw new InvalidOperationException("The returning child did not come of age.");
        var next = AddCitizen(0, returned.Position, 0, returned);
        next.Home = returned.Home;
        RefreshAssignments();
        RefreshPeople();
        if (next.Speaks(language)) throw new InvalidOperationException("Birth granted instant fluency.");
        var control = Load(Rules, Save());
        control.State.Citizens[returned.Id].Household = 5000;
        for (int i = 0; i < 3; i++) control.ReviewCommunities();
        if (control.State.Citizens[next.Id].LearningLanguage == language)
            throw new InvalidOperationException("A parent in another household supplied daily tuition.");
        var mirror = Load(Rules, Save());
        int days = 0;
        while (days < 32)
        {
            int day = Day;
            while (Day == day) { Advance(); mirror.Advance(); }
            days++;
            if (Save() != mirror.Save()) throw new InvalidOperationException($"Family replay diverged on day {day}.");
            mirror = Load(Rules, Save());
            if (days == 4)
            {
                var hungry = Load(Rules, Save());
                var pupil = hungry.State.Citizens[next.Id];
                hungry.State.Citizens[returned.Id].Hunger = 45;
                hungry.ReviewCommunities();
                if (!pupil.LearningAtHome || hungry.FamilyLessonPause(pupil) != "Needs food first" ||
                    pupil.Integration != next.Integration)
                    throw new InvalidOperationException("A hungry parent taught a class.");
            }
            if (days == 4 && (next.LearningLanguage != language || next.Integration is <= 0 or >= 1))
                throw new InvalidOperationException($"Missing home learning. {next.LearningLanguage} {next.Integration}, " +
                    $"town {InspectCommunity(0, district.Id)?.Language}, source {language}, " +
                    $"house {returned.Home}/{next.Home}, mood {returned.Happiness}/{next.Happiness}.");
        }
        if (!next.Adult || next.Parent != returned.Id || returned.Parent != elder.Id || next.Household != elder.Household ||
            next.Culture != original || next.Belief != belief || next.BirthNation != 0 || next.Nation != 0 ||
            !next.Speaks(language) || next.FurtherLanguages?.Count(l => l == language) != 1 ||
            state.History.Count(e => e.Subject == next.Id && e.Kind == HistoricalEventKind.Community && e.Cause.Contains("at home")) != 1)
            throw new InvalidOperationException($"Lost family or duplicate tuition. {next.Integration} {next.Culture} {next.CommunityCulture} {next.Parent}");
        Console.WriteLine($"PASS returned family · three generations · {original} and {language} · {days} matched daily reloads.");
    }
}
