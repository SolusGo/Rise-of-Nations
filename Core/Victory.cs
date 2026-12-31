namespace Sovereign.Core;

public enum VictoryMode { Sandbox, Dominion, Prosperity, Scientific, Endurance, DiplomaticUnion }

public sealed record VictoryProgress(int Nation, bool Qualifies, string Status, int SustainedDays, int RequiredDays, float Score);
public sealed record VictoryOutcome(VictoryMode Mode, long Tick, int Day, int[] Winners, string Reason);

public sealed partial class Simulation
{
    public VictoryProgress CampaignProgress(int nation)
    {
        var faction = State.Nations[nation];
        var citizens = State.Citizens.Values.Where(c => c.Nation == nation && c.Health > 0).ToArray();
        var towns = State.Settlements.Values.Where(s => s.Nation == nation && s.AbandonedDay is null).ToArray();
        int count = citizens.Length;
        float meals = faction.MealCoverage;
        float happiness = count > 0 ? citizens.Average(c => c.Happiness) : 0;
        float housed = count > 0 ? citizens.Count(c => c.Home != 0) / (float)count : 0;
        int adult = citizens.Count(c => c.Adult && c.Age < Rules.RetirementAge);
        float employed = adult > 0 ? citizens.Count(c => c.Adult && c.Age < Rules.RetirementAge &&
            (c.Workplace != 0 || c.WorkOrder is WorkerOrder.Gather or WorkerOrder.Freight)) / (float)adult : 0;
        int research = faction.Research.Completed.Count;
        bool alive = count > 0 && State.Buildings.Values.Any(b => b.Nation == nation && b.Complete && b.Health > 0 &&
            (b.Kind is BuildingKind.TownHall or BuildingKind.MeetingHouse || b.Id == faction.SeatBuilding &&
                SettlementOf(b) is { AbandonedDay: null } town && Occupant(town) == null));
        int streak = State.VictoryStreak.GetValueOrDefault(nation);
        var mode = State.World.Victory;
        float survival = count * 2;
        float wellbeing = happiness * .25f + employed * 12 + housed * 10 + meals * 12;
        float science = research * 5;
        if(State.World.Ages is {} settings)
        {
            research=faction.Research.Completed.Count(key=>AgeBook.Current.ById[key] is {Common:true} d&&d.Age>=settings.Start);
            science=125f*research/(16*(settings.Ceiling-settings.Start+1));
        }
        float security = Math.Min(15, citizens.Count(c => c.Unit is not null)) * 1.5f;
        float influence = towns.Length * 12;
        float treaties = State.Treaties.Values.Count(t => t.Ended is null && Day < t.Expires && (t.Proposer == nation || t.Receiver == nation)) * 3;
        float score = survival + wellbeing + science + security + influence + treaties;
        switch (mode)
        {
            case VictoryMode.Dominion:
                int population = State.Citizens.Values.Count(c => c.Health > 0);
                var occupied = State.Settlements.Values.Where(t => Occupant(t) == nation && t.Residents > 0).ToArray();
                var occupiedIds = occupied.Select(t => t.Id).ToHashSet();
                int centres = State.Nations.Count(n => occupied.Any(t => t.Capital && t.Nation == n.Id) || Borders.OwnerAt(n.Capital) == nation &&
                    !State.Buildings.Values.Any(b => b.Nation != nation && b.Health > 0 && b.Complete &&
                        (b.Kind == BuildingKind.TownHall || b.Id == State.Nations[b.Nation].SeatBuilding) &&
                        b.Position.DistanceTo(n.Capital) < 10) &&
                    State.Buildings.Values.Any(b => b.Nation == nation && b.Health > 0 && b.Complete &&
                        (b.Kind is BuildingKind.TownHall or BuildingKind.MeetingHouse || b.Id == faction.SeatBuilding) &&
                        b.Position.DistanceTo(n.Capital) <= 20) &&
                    citizens.Any(c => c.Home != 0 && State.Buildings.TryGetValue(c.Home, out var home) && home.Position.DistanceTo(n.Capital) <= 24));
                int target = Math.Max(2, (int)Math.Ceiling(State.World.Nations * .6));
                int controlledPopulation = State.Citizens.Values.Count(c => c.Health > 0 && (c.Nation == nation ||
                    State.Buildings.TryGetValue(c.Home, out var home) && occupiedIds.Contains(home.Settlement)));
                float share = controlledPopulation / (float)Math.Max(1, population);
                return new(nation, alive && centres >= target && share >= .6f,
                    $"Residents {share:P0}/60% · Strategic centres {centres}/{target}", streak, 10, score);
            case VictoryMode.Prosperity:
                int targetPopulation = 15 + (int)State.World.Size * 5 + State.World.Nations;
                float harvest = faction.Production[(int)Resource.Food];
                float need = count * Rules.Meal;
                return new(nation, alive && count >= targetPopulation && happiness >= 73 && housed >= .95f && employed >= .7f &&
                    meals >= .99f && harvest >= need && FoodDays(nation, count) >= 3,
                    $"Residents {count}/{targetPopulation} · happiness {happiness:0}/73 · housed {housed:P0}/95%\n" +
                    $"Employment {employed:P0}/70% · meals {meals:P0}/99% · food {harvest:0.#}/{need:0.#} per day · {FoodDays(nation, count):0.0}/3 reserve days",
                    streak, 14, score);
            case VictoryMode.Scientific:
                if(State.World.Ages is {} ages)
                {
                    var k=Studies(nation);var gate=GateProgress(nation);
                    bool open=k.LastAttendance>0&&k.LastAttendance>=Day-1&&State.Buildings.Values.Any(b=>
                        b.Nation==nation&&b.Complete&&b.Health>0&&TeachingTier(b)>=NeededTier(k.Age)&&Workers(b.Id)>0);
                    string destination=k.Age==ages.Ceiling?$"{AgeBook.Name(k.Age)} ceiling":$"{AgeBook.Name(k.Age)} → {AgeBook.Name(ages.Ceiling)}";
                    return new(nation,alive&&k.Age==ages.Ceiling&&k.Capstone&&gate.Common>=10&&gate.Fields>=5&&gate.Foundations==2&&open,
                        $"{destination} · {gate.Summary} · Exhibition {(k.Capstone?"complete":"needed")} · {(open?"operating":"staff required")}",streak,10,score);
                }
                int fields = faction.Research.Completed.Where(Rules.Technologies.ContainsKey)
                    .Select(key => Rules.Technologies[key].Field).Distinct().Count();
                bool institute = State.Buildings.Values.Any(b => b.Nation == nation && b.Kind == BuildingKind.ResearchInstitute &&
                    b.Complete && b.Health >= Rules.Buildings[b.Kind].Health * .6f && b.LastStaffedDay > 0 && b.LastStaffedDay >= Day - 1);
                return new(nation, alive && fields >= 5 && research >= 12 && institute,
                    $"Research {research}/12 · fields {fields}/5 · Institute {(institute ? "operating" : "not operating")}", streak, 10, score);
            case VictoryMode.Endurance:
                return new(nation, alive, $"{score:0.0} points · day {Day}/{State.World.EnduranceDay}\n" +
                    $"Survival {survival:0.#} · prosperity {wellbeing:0.#} · science {science:0.#} · security {security:0.#} · influence {influence:0.#} · diplomacy {treaties:0.#}",
                    0, 0, score);
            case VictoryMode.DiplomaticUnion:
                var members = FederationMembers(nation);
                var people = State.Citizens.Values.Where(c => c.Health > 0).ToLookup(c => c.Nation);
                int signatories = members.Count(id => people[id].Any());
                int targetMembers = Math.Max(2, (int)Math.Ceiling(State.World.Nations * .66));
                float support = members.Sum(id => people[id].Count()) / (float)Math.Max(1, people.Sum(p => p.Count()));
                bool internalPeace = members.All(a => members.All(b => !MayFight(a, b)));
                return new(nation, alive && internalPeace && signatories >= targetMembers && support >= .6f,
                    $"Ratified members {signatories}/{targetMembers} · Resident share {support:P0}/60% · {(internalPeace ? "Internal peace" : "Internal war")}",
                    streak, 20, score);
            default:
                return new(nation, false, "Open-ended campaign", 0, 0, score);
        }
    }

    private void ReviewVictory()
    {
        var mode = State.World.Victory;
        if (mode == VictoryMode.Sandbox || State.VictoryOutcome is not null) return;
        if (mode == VictoryMode.Endurance && Day < State.World.EnduranceDay) return;
        var progress = State.Nations.Select(n => CampaignProgress(n.Id)).ToArray();
        VictoryProgress[] winners;
        if (mode == VictoryMode.Endurance)
        {
            var ranked = progress.Where(p => p.Qualifies).OrderByDescending(p => p.Score).ThenBy(p => p.Nation).ToArray();
            winners = ranked.Length == 0 ? [] : ranked.Where(p => MathF.Abs(p.Score - ranked[0].Score) < .001f).ToArray();
        }
        else
        {
            foreach (var entry in progress)
                State.VictoryStreak[entry.Nation] = entry.Qualifies ? entry.SustainedDays + 1 : 0;
            winners = progress.Where(p => p.Qualifies && p.SustainedDays + 1 >= p.RequiredDays).ToArray();
            if (winners.Length == 0 && State.Citizens.Values.Any(c => c.Health > 0)) return;
        }
        string reason = winners.Length == 0 ? "No surviving contenders" : winners[0].Status;
        State.VictoryOutcome = new(mode, Tick, Day, winners.Select(p => p.Nation).ToArray(), reason);
        foreach(var nation in State.Nations)ReviewPersonalGoal(nation);
        CaptureClosingAccounts(progress);
    }
}
