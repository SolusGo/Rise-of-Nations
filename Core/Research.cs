namespace Sovereign.Core;

public enum ResearchField { Agriculture, Administration, Engineering, Commerce, Navigation, Military, Industry }

public sealed record TechnologyRule(string Name, ResearchField Field, string[] Requires, Dictionary<Resource, float> Cost,
    float Work, int Facility, Dictionary<NationEffect, float> Effects, float Sight = 0, float Capacity = 0);

public sealed class ResearchProgramme
{
    public List<string> Queue { get; set; } = [];
    public SortedDictionary<string, float> Progress { get; set; } = new(StringComparer.Ordinal);
    public SortedSet<string> Funded { get; set; } = new(StringComparer.Ordinal);
    public SortedSet<string> Completed { get; set; } = new(StringComparer.Ordinal);
    public bool Paused { get; set; }
}

public sealed partial class Simulation
{
    internal static void VerifyTechnologies(Dictionary<string, TechnologyRule> technologies)
    {
        var done = new HashSet<string>(StringComparer.Ordinal);
        var visiting = new HashSet<string>(StringComparer.Ordinal);
        foreach (string key in technologies.Keys) Visit(key);

        void Visit(string key)
        {
            if (done.Contains(key)) return;
            if (!technologies.TryGetValue(key, out var node))
                throw new InvalidDataException($"Research prerequisite '{key}' is missing.");
            if (!visiting.Add(key)) throw new InvalidDataException($"Research prerequisites form a cycle at '{key}'.");
            if (string.IsNullOrWhiteSpace(node.Name) || node.Work <= 0 || node.Facility is < 1 or > 3 ||
                !Enum.IsDefined(node.Field) || node.Cost.Any(c => c.Value < 0 || !Enum.IsDefined(c.Key)))
                throw new InvalidDataException($"Research node '{key}' has invalid costs, work or facility requirements.");
            foreach (string dependency in node.Requires) Visit(dependency);
            visiting.Remove(key);
            done.Add(key);
        }
    }

    public string? QueueTechnology(int nation, string id)
    {
        var programme = State.Nations[nation].Research;
        if (!Rules.Technologies.TryGetValue(id, out var rule)) return "Unknown technology";
        if (programme.Completed.Contains(id) || programme.Queue.Contains(id)) return "Already completed or queued";
        if (programme.Queue.Count >= 8) return "The research queue is full";
        if (rule.Requires.Any(prerequisite => !programme.Completed.Contains(prerequisite) && !programme.Queue.Contains(prerequisite)))
            return "Queue the missing prerequisites first";
        programme.Queue.Add(id);
        return null;
    }

    public bool PrioritiseTechnology(int nation, string id)
    {
        var programme = State.Nations[nation].Research;
        if (!programme.Queue.Contains(id) || Rules.Technologies[id].Requires.Any(key => !programme.Completed.Contains(key)))
            return false;
        programme.Queue.Remove(id);
        programme.Queue.Insert(0, id);
        return true;
    }

    public bool RemoveTechnology(int nation, string id)
    {
        var programme = State.Nations[nation].Research;
        if (!programme.Queue.Remove(id)) return false;
        programme.Queue.RemoveAll(key => Rules.Technologies[key].Requires.Any(req =>
            !programme.Completed.Contains(req) && !programme.Queue.Contains(req)));
        return true;
    }

    public void PauseResearch(int nation, bool pause) => State.Nations[nation].Research.Paused = pause;

    private int StaffedTier(Citizen person)
    {
        if (person.Health <= 0 || person.Unit is not null || person.Activity != Activity.Working ||
            !State.Buildings.TryGetValue(person.Workplace, out var office) || !office.Complete || office.Health <= 0 ||
            IsMonument(office.Kind) && !ActiveMonument(office)) return int.MinValue;
        return Facility(office.Kind);
    }

    public int ResearchStaff(int nation, int required) =>
        State.Citizens.Values.Count(c => c.Nation == nation && StaffedTier(c) >= required);

    public string ResearchProblem(int nation, string id) => ResearchProblem(nation, id, null);

    private string ResearchProblem(int nation, string id, int? staffedTier)
    {
        var programme = State.Nations[nation].Research;
        if (programme.Paused) return "Research paused";
        var rule = Rules.Technologies[id];
        if (rule.Requires.Any(key => !programme.Completed.Contains(key))) return "Waiting for prerequisites";
        if (staffedTier is int tier ? tier < rule.Facility : ResearchStaff(nation, rule.Facility) == 0)
            return $"Needs a working scholar in a {FacilityName(rule.Facility)} or higher";
        Point here = ResearchLocation(nation, rule.Facility);
        if (!programme.Funded.Contains(id) && !CanPayNearby(nation, rule.Cost, here))
            return UnfundedResearch;
        return "";
    }

    public string ResearchStatus(int nation, string id)
    {
        string reason = ResearchProblem(nation, id);
        if (reason != UnfundedResearch) return reason;
        var rule = Rules.Technologies[id];
        var country = State.Nations[nation];
        var location = ResearchLocation(nation, rule.Facility);
        var shortfalls = new List<string>();
        bool local = false;
        foreach (var (material, amount) in rule.Cost)
        {
            float available = !HasLocalInventories || material == Resource.Gold ?
                country.Amount(material) : AvailableNearby(nation, material, location);
            float deficit = amount - available;
            if (deficit > (material == Resource.Gold || !HasLocalInventories ? 0 : .001f))
            {
                shortfalls.Add($"{Math.Ceiling(deficit * 100) / 100:0.##} {material}");
                local |= material != Resource.Gold && HasLocalInventories;
            }
        }
        return "Needs " + string.Join(" and ", shortfalls) + (local ? " near the scholars" : "");
    }

    private const string UnfundedResearch = "Research funds or supplies are missing nearby";

    public static string FacilityName(int tier) => tier switch { 3 => "University", 2 => "School", _ => "Civic Office" };

    public float ResearchRate(int nation, string id)
    {
        if (ResearchProblem(nation, id).Length > 0) return 0;
        float observatory = State.UniqueMonuments.TryGetValue(BuildingKind.MeridianObservatory, out int landmark) &&
            State.Buildings.TryGetValue(landmark, out var site) && site.Nation == nation && ActiveMonument(site) ? 1.12f : 1;
        return ResearchStaff(nation, Rules.Technologies[id].Facility) * (PolicyActive(nation, CivicPolicy.Education) ? 1.2f : 1)
            * observatory * Policy(nation).Factor(NationEffect.Research);
    }

    private void AdvanceResearch()
    {
        foreach (var institute in State.Buildings.Values.Where(b => b.Kind == BuildingKind.ResearchInstitute && b.Complete && b.Health > 0))
            if (OnDuty(institute)) institute.LastStaffedDay = Day;
        if (!State.Nations.Any(n => n.Research.Queue.Count > 0 && !n.Research.Paused)) return;
        var agreements = TreatyCandidates.Where(t => t.Kind == TreatyKind.ResearchPact && t.Ended is null && Day < t.Expires).ToArray();
        var contributed = agreements.Length > 0 ? new HashSet<int>() : null;
        foreach (var nation in State.Nations)
        {
            var programme = nation.Research;
            if (programme.Queue.Count == 0 || programme.Paused) continue;
            string id = programme.Queue[0];
            float rate = ResearchRate(nation.Id, id);
            if (rate <= 0) continue;
            var definition = Rules.Technologies[id];
            if (programme.Funded.Add(id))
            {
                Point location = ResearchLocation(nation.Id, definition.Facility);
                foreach (var (material, amount) in definition.Cost) SpendNear(nation.Id, material, amount, location);
            }
            float remaining = definition.Work - programme.Progress.GetValueOrDefault(id);
            if (remaining > rate && contributed is not null)
                rate += ReceiveResearch(nation.Id, id, definition.Facility, remaining - rate, agreements, contributed);
            programme.Progress[id] = Math.Min(definition.Work, programme.Progress.GetValueOrDefault(id) + rate);
            if (programme.Progress[id] < definition.Work) continue;
            programme.Completed.Add(id);
            programme.Queue.RemoveAt(0);
            Record(HistoricalEventKind.Technology, nation.Id, 0, definition.Name, nation.Capital, "Research completed");
            Tell(nation.Id, $"{definition.Name} researched.");
        }
    }

    private float ReceiveResearch(int recipient, string id, int facility, float remaining, Treaty[] agreements, HashSet<int> contributed)
    {
        foreach (var treaty in agreements)
        {
            int partner = treaty.Proposer == recipient ? treaty.Receiver : treaty.Receiver == recipient ? treaty.Proposer : -1;
            if (partner < 0 || contributed.Contains(partner) || MayFight(recipient, partner)) continue;
            var donor = State.Nations[partner];
            if (!donor.Research.Completed.Contains(id) || donor.Research.Queue.Count > 0 && !donor.Research.Paused ||
                ResearchStaff(partner, facility) == 0) continue;
            float work = Math.Min(Math.Min(remaining, .35f), donor.Amount(Resource.Gold) / .30f);
            if (work < .001f) continue;
            donor.Spend(Resource.Gold, work * .30f);
            contributed.Add(partner);
            treaty.ResearchShared += work;
            return work;
        }
        return 0;
    }

    internal float SurveyInfluence(int nation) => ResearchFactor(nation, NationEffect.Influence);

    private void PlanResearch(Nation nation, Citizen[] people, StrategicPlan strategy)
    {
        if (nation.Research.Paused || nation.Amount(Resource.Gold) < Math.Max(28, strategy.GoldReserve)) return;
        if (nation.Research.Queue.Count > 0)
        {
            PlanResearchFreight(nation, people, strategy);
            return;
        }
        // The planner only needs to know whether someone can staff each tier.
        // Use this review's people, once, without caching across job changes.
        int population = people.Length;
        int highest = 0;
        foreach (var person in people) highest = Math.Max(highest, StaffedTier(person));
        if (highest == 0) return;
        ResearchField priority = nation.MealCoverage < .99f || FoodDays(nation.Id, population) < 5
            ? ResearchField.Agriculture : Policy(nation.Id).Government.Focus switch
            {
                AiFocus.Military => ResearchField.Military,
                AiFocus.Commerce => ResearchField.Commerce,
                AiFocus.Frontier when HasReconnaissance => ResearchField.Navigation,
                AiFocus.Frontier => ResearchField.Engineering, _ => ResearchField.Administration
            };
        if (priority != ResearchField.Agriculture)
            priority = strategy.Goal switch
            {
                StrategicGoal.Industrialisation => ResearchField.Industry,
                StrategicGoal.MaritimeExpansion => ResearchField.Navigation,
                StrategicGoal.Deterrence or StrategicGoal.RegionalDominance => ResearchField.Military,
                StrategicGoal.Trade or StrategicGoal.AllianceBuilding => ResearchField.Commerce,
                StrategicGoal.Rebuilding or StrategicGoal.FrontierSettlement => ResearchField.Engineering,
                _ => priority
            };
        var definition = Rules.Technologies.Where(candidate => !nation.Research.Completed.Contains(candidate.Key) &&
                ResearchProblem(nation.Id, candidate.Key, highest).Length == 0)
            // Surveying still improves border influence on a revealed map.
            // Defer it behind production and shipping when sight adds no value.
            .OrderBy(candidate => !HasReconnaissance && candidate.Value.Field == ResearchField.Navigation &&
                candidate.Value.Capacity <= 0)
            .ThenByDescending(candidate => candidate.Value.Field == priority)
            .ThenBy(candidate => candidate.Value.Work).ThenBy(candidate => candidate.Key, StringComparer.Ordinal).FirstOrDefault();
        if (!string.IsNullOrEmpty(definition.Key)) QueueTechnology(nation.Id, definition.Key);
        else PlanResearchFreight(nation, people, strategy);
    }

    private Point ResearchLocation(int nation, int required)
    {
        var laboratory = State.Buildings.Values.FirstOrDefault(b => b.Nation == nation && b.Complete && b.Health > 0 &&
            Facility(b.Kind) >= required && OnDuty(b) && (!IsMonument(b.Kind) || ActiveMonument(b)));
        return laboratory is not null ? BuildingEntrance(laboratory) : State.Nations[nation].Capital;
    }

    private static int Facility(BuildingKind kind) => kind switch
    {
        BuildingKind.University or BuildingKind.ResearchInstitute or BuildingKind.MeridianObservatory => 3,
        BuildingKind.School => 2, BuildingKind.CivicOffice or BuildingKind.HallOfRecords => 1, _ => 0
    };

    // Completed technologies are additive during a tick, including
    // mergers. Key by count as well so a discovery takes effect immediately.
    private readonly Dictionary<(int Nation, NationEffect Effect), (int Count, float Factor)> _researchFactors = [];
    private bool _inTick;

    private float ResearchFactor(int nation, NationEffect effect)
    {
        var completed = State.Nations[nation].Research.Completed;
        if (completed.Count == 0) return 1;
        if (_inTick && _researchFactors.TryGetValue((nation, effect), out var prior) && prior.Count == completed.Count)
            return prior.Factor;
        float bonus = 1;
        foreach (string key in completed)
            if (Rules.Technologies.TryGetValue(key, out var node)) bonus += node.Effects.GetValueOrDefault(effect);
        if (_inTick) _researchFactors[(nation, effect)] = (completed.Count, bonus);
        return bonus;
    }

    private float SurveyBonus(int nation) => State.Nations[nation].Research.Completed.Sum(key => Rules.Technologies.GetValueOrDefault(key)?.Sight ?? 0);
    private float ShippingBonus(int nation) => State.Nations[nation].Research.Completed.Sum(key => Rules.Technologies.GetValueOrDefault(key)?.Capacity ?? 0);
}
