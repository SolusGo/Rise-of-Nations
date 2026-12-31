namespace Sovereign.Core;

public enum ResearchField { Agriculture, Administration, Engineering, Commerce, Navigation, Military, Industry, Medicine, Scholarship, Culture, Transport, Power, Communications, FrontierScience }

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
        if(HasAges && Availability(nation,id).Blocks.FirstOrDefault(b=>b.Code!="discovery") is {} block)return block.Remedy;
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
        if (!programme.Queue.Contains(id)) return false;
        if(HasAges)
        {
            var lost=DependentOrders(nation,id);
            Studies(nation).Plan.RemoveAll(lost.Contains);
            programme.Queue.RemoveAll(lost.Contains);
        }
        programme.Queue.Remove(id);
        programme.Queue.RemoveAll(key => Rules.Technologies[key].Requires.Any(req =>
            !programme.Completed.Contains(req) && !programme.Queue.Contains(req)));
        return true;
    }

    public void PauseResearch(int nation, bool pause) => State.Nations[nation].Research.Paused = pause;

    private int StaffedTier(Citizen person) => StaffedTier(person, false);

    private int StaffedTier(Citizen person, bool teachingOnly)
    {
        if (person.Health <= 0 || person.Unit is not null || person.Activity != Activity.Working ||
            ReviewWorkplace(person.Workplace)
                is not { Complete:true, Health:>0 } office)
            return int.MinValue;
        int tier=TeachingTier(office);
        if (teachingOnly && tier == 0) return int.MinValue;
        if (IsMonument(office.Kind) && !ActiveMonument(office)) return int.MinValue;
        if(HasAges&&(person.Embarked!=0||office.Nation!=person.Nation||Studies(person.Nation).ReliefSeat==office.Id||
            person.Position.DistanceTo(office.Position)>Rules.Buildings[office.Kind].Radius+1.5f))return int.MinValue;
        return HasAges&&tier>0&&BlocksMovement(person.Nation,BuildingEntrance(office))?int.MinValue:tier;
    }

    public int ResearchStaff(int nation, int required)
    {
        int count=0;
        foreach(var person in ReviewRoster(nation))
            if(person.Nation==nation && StaffedTier(person, required > 0)>=required) count++;
        return count;
    }

    public string ResearchProblem(int nation, string id) => ResearchProblem(nation, id, null);

    private string ResearchProblem(int nation, string id, int? staffedTier) =>
        ResearchProblem(nation, id, staffedTier, out _);

    private string ResearchProblem(int nation, string id, int? staffedTier, out Point paymentLocation)
    {
        paymentLocation = default;
        var programme = State.Nations[nation].Research;
        if(HasAges && Availability(nation,id).Problem is {} problem)return problem;
        if(HasAges && Studies(nation).Commissioned)return "Working on "+ProjectTitle(nation);
        if (programme.Paused) return "Research paused";
        var rule = Rules.Technologies[id];
        if (rule.Requires.Any(key => !programme.Completed.Contains(key))) return "Waiting for prerequisites";
        if (staffedTier is int tier ? tier < rule.Facility : ResearchStaff(nation, rule.Facility) == 0)
            return $"Needs a working scholar in a {StudySiteName(rule.Facility)} or higher";
        if (programme.Funded.Contains(id)) return "";
        if (HasLocalInventories)
        {
            paymentLocation = ResearchLocation(nation, rule.Facility);
            var cost=StudyCost(nation,id);
            if(CanPayNearby(nation,cost,paymentLocation))return "";
            if(HasAges)
                foreach(var lab in ReviewSites(nation))
                    if(lab.Nation==nation&&lab.Complete&&lab.Health>0&&TeachingTier(lab)>=rule.Facility&&OnDuty(lab)&&
                        (!IsMonument(lab.Kind)||ActiveMonument(lab))&&CanPayNearby(nation,cost,BuildingEntrance(lab)))
                    {paymentLocation=BuildingEntrance(lab);return "";}
            return UnfundedResearch;
        }
        return CanPayNearby(nation, StudyCost(nation,id), paymentLocation) ? "" : UnfundedResearch;
    }

    public string ResearchStatus(int nation, string id)
    {
        string reason = ResearchProblem(nation, id, null, out var location);
        if (reason != UnfundedResearch) return reason;
        var rule = Rules.Technologies[id];
        var country = State.Nations[nation];
        var shortfalls = new List<string>();
        bool local = false;
        foreach (var (material, amount) in StudyCost(nation,id))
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
        return ResearchOutput(nation, ResearchStaff(nation, Rules.Technologies[id].Facility));
    }

    private float ResearchOutput(int nation, int staff)
    {
        float observatory = State.UniqueMonuments.TryGetValue(BuildingKind.MeridianObservatory, out int landmark) &&
            State.Buildings.TryGetValue(landmark, out var site) && site.Nation == nation && ActiveMonument(site) ? 1.12f : 1;
        return (HasAges ? ScholarOutput(nation,staff) : staff) * (PolicyActive(nation, CivicPolicy.Education) ? 1.2f : 1)
            * observatory * Policy(nation).Factor(NationEffect.Research);
    }

    // Only staffing is stable during this review. Funds, active queues and
    // a donor's completed technologies can all change in nation order.
    private struct ResearchStaffing
    {
        private int _civic, _school, _university, _institute, _computing, _orbital;
        public void Add(int tier)
        {
            if (tier >= 1) _civic++;
            if (tier >= 2) _school++;
            if (tier >= 3) _university++;
            if(tier>=4)_institute++;
            if(tier>=5)_computing++;
            if(tier>=6)_orbital++;
        }

        public readonly int At(int tier) => tier switch { 1 => _civic, 2 => _school, 3 => _university, 4=>_institute,5=>_computing,6=>_orbital, _ => 0 };
    }

    // During completion no job or campus changes. Retain the census order
    // and the actual tiers for the credit ledger, never across reviews.
    private readonly List<List<(Citizen Person, int Tier)>> _teachingStaff = [];
    private void CountResearchStaff(Span<ResearchStaffing> staff)
    {
        staff.Clear();
        foreach (var faculty in _teachingStaff) faculty.Clear();
        while (HasAges && _teachingStaff.Count < staff.Length) _teachingStaff.Add([]);
        foreach (var person in MovementRoster())
            if ((uint)person.Nation < (uint)staff.Length)
            {
                int tier = StaffedTier(person, true);
                if (tier < 1) continue;
                staff[person.Nation].Add(tier);
                if (HasAges) _teachingStaff[person.Nation].Add((person, tier));
            }
#if DEBUG
        foreach (var country in State.Nations)
            for (int tier = 1; tier <= 3; tier++)
                System.Diagnostics.Debug.Assert(staff[country.Id].At(tier) == ResearchStaff(country.Id, tier));
#endif
    }

    private void AdvanceResearch() { foreach (var _ in ResearchSteps()) { } }

    private IEnumerable<byte> ResearchSteps()
    {
        foreach (var institute in State.Buildings.Values.Where(b => b.Kind == BuildingKind.ResearchInstitute && b.Complete && b.Health > 0))
            if (OnDuty(institute)) institute.LastStaffedDay = Day;
        _inStudyReview=true;
        try
        {
            if(HasAges) foreach (var step in StudyProjects()) yield return step;
            CompleteStudies();
        }
        finally
        {
            foreach (var faculty in _teachingStaff) faculty.Clear();
            _inStudyReview=false;
            if (!_inTick) _reviewRosterCurrent=false;
        }
    }

    private void CompleteStudies()
    {
        if (!State.Nations.Any(n => n.Research.Queue.Count > 0 && !n.Research.Paused)) return;
        Span<ResearchStaffing> staff = stackalloc ResearchStaffing[State.Nations.Count];
        CountResearchStaff(staff);
        var agreements = TreatyCandidates.Where(t => t.Kind == TreatyKind.ResearchPact && t.Ended is null && Day < t.Expires).ToArray();
        var contributed = agreements.Length > 0 ? new HashSet<int>() : null;
        foreach (var nation in State.Nations)
        {
            var programme = nation.Research;
            if (programme.Queue.Count == 0 || programme.Paused) continue;
            string id = programme.Queue[0];
            var definition = Rules.Technologies[id];
            int scholars = staff[nation.Id].At(definition.Facility);
            if (scholars == 0 || ResearchProblem(nation.Id, id, definition.Facility, out var location).Length > 0) continue;
            float rate = ResearchOutput(nation.Id, scholars);
            if (rate <= 0) continue;
            CommitResearch(nation,id,location);
            float remaining = definition.Work - programme.Progress.GetValueOrDefault(id);
            if (HasAges) Credit(nation,id,Math.Min(rate,remaining),_teachingStaff[nation.Id]);
            if (remaining > rate && contributed is not null)
            {
                float allowance=remaining-rate;
                if(nation.Knowledge is {} k)
                {
                    float external=k.Donations.GetValueOrDefault(id)+k.Insights.GetValueOrDefault(id);
                    allowance=Math.Min(allowance,.45f*definition.Work-external);
                }
                if(allowance>0)
                {
                    float accepted=ReceiveResearch(nation.Id,id,definition.Facility,allowance,agreements,contributed,staff);
                    rate+=accepted;
                    if(accepted>0&&nation.Knowledge is {} studies)studies.Donations[id]=studies.Donations.GetValueOrDefault(id)+accepted;
                }
            }
            programme.Progress[id] = Math.Min(definition.Work, programme.Progress.GetValueOrDefault(id) + rate);
            if (programme.Progress[id] < definition.Work) continue;
            programme.Completed.Add(id);
            if(nation.Seat.Number==23&&nation.Seat.Read("printDay")>0)PublishRoyalStudy(nation,definition.Name);
            programme.Queue.RemoveAt(0);
            Record(HistoricalEventKind.Technology, nation.Id, 0, definition.Name, nation.Capital, "Research completed");
            if(HasAges)Recognise(nation,AgeBook.Current.ById[id]);else Tell(nation.Id, $"{definition.Name} researched.");
        }
    }

    // The government can authorise the same first payment at dawn. Work and
    // discoveries remain exclusively with the usual programme review.
    private void CommitResearch(Nation nation,string id,Point location)
    {
        if(!nation.Research.Funded.Add(id))return;
        if(Hardship(nation,id))Studies(nation.Id).Bartered.Add(id);
        foreach(var (material,amount) in StudyCost(nation.Id,id))SpendNear(nation.Id,material,amount,location);
        if(nation.Knowledge?.Insights.GetValueOrDefault(id)>0)
            nation.Research.Progress[id]=Math.Min(Rules.Technologies[id].Work*.45f,nation.Knowledge.Insights[id]);
    }

    private float ReceiveResearch(int recipient, string id, int facility, float remaining, Treaty[] agreements,
        HashSet<int> contributed, ReadOnlySpan<ResearchStaffing> staff)
    {
        foreach (var treaty in agreements)
        {
            int partner = treaty.Proposer == recipient ? treaty.Receiver : treaty.Receiver == recipient ? treaty.Proposer : -1;
            if (partner < 0 || contributed.Contains(partner) || MayFight(recipient, partner)) continue;
            var donor = State.Nations[partner];
            if (HasAges&&(donor.Research.Paused||TradeRestricted(recipient,partner)||Studies(partner).Commissioned||!Eligible(partner,AgeBook.Current.ById[id]))||!donor.Research.Completed.Contains(id) || donor.Research.Queue.Count > 0 && !donor.Research.Paused ||
                staff[partner].At(facility) == 0) continue;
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
        if(HasAges){if(nation.Research.Queue.Count>0)PlanResearchFreight(nation,people,strategy);return;}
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

    public Dictionary<Resource,float> StudyCost(int nation,string key)
    {
        var costs=Rules.Technologies[key].Cost;
        if(!HasAges||!Hardship(State.Nations[nation],key))return costs;
        return costs.Where(p=>p.Key!=Resource.Gold).ToDictionary(p=>p.Key,p=>p.Value);
    }

    private Point ResearchLocation(int nation, int required)
    {
        var laboratory = ReviewSites(nation).FirstOrDefault(b => b.Nation == nation && b.Complete && b.Health > 0 &&
            TeachingTier(b) >= required && OnDuty(b) && (!IsMonument(b.Kind) || ActiveMonument(b)));
        return laboratory is not null ? BuildingEntrance(laboratory) : State.Nations[nation].Capital;
    }

    private static int Facility(BuildingKind kind) => kind switch
    {
        BuildingKind.University or BuildingKind.ResearchInstitute or BuildingKind.MeridianObservatory => 3,
        BuildingKind.School => 2, BuildingKind.CivicOffice or BuildingKind.HallOfRecords => 1, _ => 0
    };

    // Completed technologies are additive during a tick, including
    // mergers. Key by count as well so a discovery takes effect immediately.
    private readonly Dictionary<(int Nation, NationEffect Effect, Government Government), (int Count, float Factor)> _researchFactors = [];
    private bool _inTick;

    internal float ResearchFactor(int nation, NationEffect effect)
    {
        var completed = State.Nations[nation].Research.Completed;
        if (completed.Count == 0) return 1;
        var cacheKey=(nation,effect,State.Nations[nation].Profile!.Government);
        if (_inTick && _researchFactors.TryGetValue(cacheKey, out var prior) && prior.Count == completed.Count)
            return prior.Factor;
        float bonus = 1;
        foreach (string key in completed)
            if (Rules.Technologies.TryGetValue(key, out var node) && (!HasAges||Eligible(nation,AgeBook.Current.ById[key]))) bonus += node.Effects.GetValueOrDefault(effect);
        if(HasAges&&Studies(nation).Repeat>0)
        {
            AppliedCourse? course=effect switch
            {
                NationEffect.Storage=>AppliedCourse.Storage,NationEffect.Food=>AppliedCourse.Food,
                NationEffect.Construction=>AppliedCourse.Construction,NationEffect.Recovery=>AppliedCourse.Recovery,
                NationEffect.Research=>AppliedCourse.Research,_=>null
            };
            if(course.HasValue)bonus+=CourseBonus(CourseCount(nation,course.Value));
        }
        if (_inTick) _researchFactors[cacheKey] = (completed.Count, bonus);
        return bonus;
    }

    private float SurveyBonus(int nation) => State.Nations[nation].Research.Completed.Sum(key => Rules.Technologies.GetValueOrDefault(key)?.Sight ?? 0);
    private float ShippingBonus(int nation) => State.Nations[nation].Research.Completed.Sum(key => Rules.Technologies.GetValueOrDefault(key)?.Capacity ?? 0);
}
