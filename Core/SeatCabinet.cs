namespace Sovereign.Core;

public sealed partial class Simulation
{
    public static readonly Portfolio[] Portfolios = Enum.GetValues<Portfolio>();

    public int CabinetCapacity(Nation n)
    {
        int residents = Population(n.Id);
        int offices = 1 + residents / 16 + Math.Min(residents / 10,CurrentAge(n.Id)/3);
        if (Policy(n.Id).Government.Succession == SuccessionMode.Parliament && residents >= 16) offices++;
        return Math.Clamp(offices,1,n.Ministry.MaxOffices);
    }

    public static string MinistryTitle(Government g,Portfolio p) => (g,p) switch
    {
        (Government.Monarchy,Portfolio.Defence) => "Marshal",
        (Government.Monarchy,Portfolio.Finance) => "Royal treasurer",
        (Government.Monarchy,Portfolio.Health) => "Court physician",
        (Government.Monarchy,Portfolio.Infrastructure) => "Master of works",
        (Government.Monarchy,Portfolio.Research) => "Court scholar",
        (Government.Monarchy,Portfolio.GovernmentAffairs) => "Royal chancellor",
        (Government.Monarchy,Portfolio.Agriculture) => "Steward",
        (Government.Monarchy,Portfolio.ForeignAffairs) => "Royal diplomat",
        (Government.EsportOrganization,Portfolio.Defence) => "Head coach",
        (Government.EsportOrganization,Portfolio.Labour) => "Assistant coach",
        (Government.EsportOrganization,Portfolio.Research) => "Performance analyst",
        (Government.EsportOrganization,Portfolio.ForeignAffairs) => "Talent scout",
        (Government.EsportOrganization,Portfolio.Education) => "Academy director",
        (Government.EsportOrganization,Portfolio.Finance) => "Sponsorship manager",
        (Government.EsportOrganization,Portfolio.InternalAffairs) => "Team captain",
        (Government.EsportOrganization,Portfolio.Intelligence) => "Tactical analyst",
        (Government.EsportOrganization,Portfolio.PublicWelfare) => "Player welfare manager",
        (Government.Restaurant,Portfolio.GovernmentAffairs) => "Executive chef",
        (Government.Restaurant,Portfolio.Labour) => "Sous chef",
        (Government.Restaurant,Portfolio.Logistics) => "Procurement manager",
        (Government.Restaurant,Portfolio.Finance) => "Restaurant manager",
        (Government.Restaurant,Portfolio.Health) => "Food quality inspector",
        (Government.Restaurant,Portfolio.PublicWelfare) => "Hospitality director",
        _ => SeatPersonalities.Label(p)
    };

    private static PoliticalInterest Expertise(Portfolio p) => p switch
    {
        Portfolio.Defence or Portfolio.Intelligence or Portfolio.EmergencyManagement => PoliticalInterest.Officers,
        Portfolio.Research or Portfolio.Education or Portfolio.Health or Portfolio.Justice => PoliticalInterest.Scholarship,
        Portfolio.Industry or Portfolio.Energy or Portfolio.Infrastructure => PoliticalInterest.Industry,
        Portfolio.Trade or Portfolio.Logistics or Portfolio.Finance or Portfolio.ForeignAffairs => PoliticalInterest.Commerce,
        Portfolio.Environment or Portfolio.Housing => PoliticalInterest.Property,
        Portfolio.Transport or Portfolio.MaritimeAffairs or Portfolio.RegionalDevelopment => PoliticalInterest.Regional,
        Portfolio.Culture or Portfolio.GovernmentAffairs => PoliticalInterest.Clergy,
        _ => PoliticalInterest.Labour
    };

    private static bool Favoured(CabinetPreference preference,Citizen c,SeatTerm term,PoliticalInterest bloc,Portfolio p) =>
        preference switch
        {
            CabinetPreference.Experience => c.ServiceDays > 8 || c.Age > 45,
            CabinetPreference.Scholars => bloc == PoliticalInterest.Scholarship || c.CareerStudy != null,
            CabinetPreference.Service => c.ServiceDays > 0,
            CabinetPreference.Loyalists => bloc == term.Interest,
            CabinetPreference.Workers => c.Workplace != 0,
            CabinetPreference.Wealth => c.Wealth > 20,
            CabinetPreference.Popularity => c.Happiness >= 75,
            CabinetPreference.Youth => c.Age < 30,
            CabinetPreference.Elders => c.Age >= 50,
            CabinetPreference.Reform => bloc != term.Interest && c.Age < 45,
            CabinetPreference.Family => c.Parent == term.Citizen || c.Id == term.Parent || c.Family == term.Family,
            CabinetPreference.Outsiders => bloc != term.Interest,
            CabinetPreference.Austerity => c.Wealth <= 5,
            CabinetPreference.Specialists => Expertise(p) == bloc,
            _ => c.Fatigue < 20 && c.Health >= 90
        };

    public int MinistryScore(Nation n,Portfolio p,Citizen c)
    {
        int load = 0;
        foreach (var entry in n.Ministry.Cabinet) if (entry.Key != p && entry.Value.Citizen == c.Id) load++;
        return RateMinister(n,p,c,Interest(c),load);
    }

    private int RateMinister(Nation n,Portfolio p,Citizen c,PoliticalInterest bloc,int load)
    {
        var m = n.Ministry;
        var temperament = Disposition(c);
        var experience = m.Cabinet.TryGetValue(p,out var incumbent) && incumbent.Citizen == c.Id ? incumbent.Experience : 0;
        // Ministry is part-time. Occupied workers retain their physical job,
        // and each additional portfolio cuts the time available to govern.
        int work = c.Unit != null ? 14 : c.Workplace != 0 || c.Moving ? 8 : 0;
        float score = 22 + c.Health*.18f + c.Happiness*.18f - c.Fatigue*.08f + experience - work - load*14;
        if (bloc == Expertise(p)) score += 18;
        if (temperament.Priority == p) score += 10;
        score += 2 * PoliticalIdentity.Priority(n,temperament.Priority);
        if (p == Portfolio.Defence) score += Math.Min(12,c.ServiceDays);
        if (p == Portfolio.Agriculture && SectorMember(c,SuccessionMode.GrowerBallot)) score += 16;
        if (p == Portfolio.MaritimeAffairs && IsCrewMember(c)) score += 18;
        if (p == Portfolio.Finance) score += Math.Clamp(c.Wealth*.2f,0,10);
        if (p == Portfolio.Education && c.CareerStudy != null) score += 12;
        if (m.Current is {} term)
        {
            var patron = SeatPersonalities.ByName[term.Personality];
            if (Favoured(patron.Preference,c,term,bloc,p)) score += 6;
            if (m.Selection == CabinetSelection.Coalition && CurrentElection(n)?.BackedBy(bloc) == true) score += 14;
            if (m.Selection == CabinetSelection.Personal && (bloc == term.Interest || c.Id == term.Ally)) score += 8;
            if (term.Rival == c.Id) score -= 6;
            if (term.Learned != null && SeatPersonalities.ByName[term.Learned].Priority == p) score += 8;
            score += (term.Skills[(int)patron.Skill]-50)*.16f;
        }
        return BoundedStanding(score);
    }

    private static bool AvailableMinister(Nation n,Citizen c) => CanServe(c,n.Id) && c.Id != n.Leader?.Citizen &&
        c.Embarked == 0 && c.AgentMission == 0 && c.Field is not { Routed:true };

    public IEnumerable<Citizen> MinistryCandidates(Nation n,Portfolio p) =>
        ReviewRoster(n.Id).Where(c => AvailableMinister(n,c) && (n.Seat.Number!=266 || ExamMark(n,p,c.Id)>0))
            .OrderByDescending(c=>n.Seat.Number==266 ? ExamMark(n,p,c.Id) : MinistryScore(n,p,c))
            .ThenBy(c=>n.Seat.Number!=266 ? c.Id :
                c.Id==n.Seat.Read("candidate0") ? 0 : c.Id==n.Seat.Read("candidate1") ? 1 : 2);

    public string? AssignMinister(int nation,Portfolio p,int citizen,bool interim = false) =>
        InstallMinister(nation,p,citizen,interim,null);

    private string? InstallMinister(int nation,Portfolio p,int citizen,bool interim,int? capacity)
    {
        var n = State.Nations[nation];
        var m = n.Ministry;
        if (!Enum.IsDefined(p) || n.Leader == null) return "A serving leader must authorise appointments.";
        if (citizen == 0)
        {
            if (!m.Cabinet.Remove(p)) return "Already vacant.";
            m.Note(Day,$"{SeatPersonalities.Label(p)} · dismissed.");
            m.NextReview = Day + 4;
            return null;
        }
        if (!State.Citizens.TryGetValue(citizen,out var c) || !AvailableMinister(n,c)) return "The candidate is unavailable.";
        if(n.Seat.Number==266 && (ExamMark(n,p,citizen)==0 || !CanSit(n,p,c)))
            return "A current, uncontested examination result for this portfolio is required.";
        if (!m.Cabinet.ContainsKey(p) && m.Cabinet.Count >= (capacity ?? CabinetCapacity(n))) return "No more ministry seats. Release a portfolio first.";
        if (m.Cabinet.TryGetValue(p,out var old) && old.Citizen == citizen && (old.InterimUntil > 0) == interim)
            return "Already appointed.";
        if (m.Cabinet.Count(k => k.Key != p && k.Value.Citizen == citizen) >= 3) return "Three portfolios are the maximum workload.";
        var score = MinistryScore(n,p,c);
        bool promotion = old?.Citizen == citizen;
        m.Cabinet[p] = new(citizen,Day,score,promotion ? old!.Loyalty : 55,promotion ? old!.Experience : 0,interim ? Day + 5 : 0);
        m.Note(Day,$"{c.PersonalName} · {SeatPersonalities.Label(p)} · {(interim ? "interim, 5 days" : "appointed")}");
        if(n.Seat.Number==266)ConfirmExamination(n,p,c);
        return null;
    }

    public void FillCabinet(Nation n,bool reshuffle = false)
    {
        var m = n.Ministry;
        if (m.Current == null) return;
        int limit = CabinetCapacity(n);
        if(n.Seat.Number==266)
        {
            // A routine reshuffle must not dismiss incumbents while their replacements are sitting exams.
            var s=n.Seat;
            if(s.Read("subject")>0 && s.Read("tied")==0)
            {
                var role=(Portfolio)(s.Read("subject")-1);
                if(!m.Cabinet.ContainsKey(role))
                    for(int i=0;i<3;i++)
                    {
                        int id=s.Read("candidate"+i);
                        if(id>0 && InstallMinister(n.Id,role,id,false,limit)==null)break;
                    }
            }
            m.NextReview=Day+1;
            return;
        }
        var patron = SeatPersonalities.ByName[m.Current.Personality];
        bool war = HasDiplomacy && State.Wars.Values.Any(w => w.Ended == null &&
            (w.Attackers.Contains(n.Id) || w.Defenders.Contains(n.Id)));
        int Importance(Portfolio p) =>
            (p == Portfolio.Agriculture && n.MealCoverage < .93f ? 100 : 0) +
            (war && p == Portfolio.Defence ? 90 : 0) + (n.CrowdedDays > 2 && p == Portfolio.Housing ? 80 : 0) +
            (p == patron.Priority ? 50 : 0) + (p == Portfolio.Finance && n.Treasury < 20 ? 40 : 0) +
            (p == Portfolio.GovernmentAffairs ? 20 : 0) + 7 * PoliticalIdentity.Priority(n,p);
        var order = Portfolios.OrderByDescending(Importance).Take(limit).ToArray();
        if (reshuffle)
            foreach (var key in m.Cabinet.Keys.Where(k => !order.Contains(k)).ToArray()) AssignMinister(n.Id,key,0);
        // A reshuffle may fill all 25 posts. Take one eligibility snapshot,
        // then update workloads immediately in the original portfolio order.
        List<(Citizen Person,PoliticalInterest Bloc)>? candidates=null;
        var loads = new Dictionary<int,int>();
        foreach(var post in m.Cabinet.Values)loads[post.Citizen]=loads.GetValueOrDefault(post.Citizen)+1;
        foreach (var role in order)
        {
            if (m.Cabinet.ContainsKey(role) || m.Cabinet.Count >= limit) continue;
            if (candidates==null)
            {
                candidates=[];
                foreach(var c in ReviewRoster(n.Id))
                    if (AvailableMinister(n,c))candidates.Add((c,Interest(c)));
            }
            Citizen? best=null;
            int high=-1;
            foreach(var (c,bloc) in candidates)
            {
                int count=loads.GetValueOrDefault(c.Id);
                if(count>=3)continue;
                int rank=RateMinister(n,role,c,bloc,count);
                if(rank>high || rank==high && c.Id<best!.Id){best=c;high=rank;}
            }
            if (best == null) break;
            if(InstallMinister(n.Id,role,best.Id,false,limit)==null)
                loads[best.Id]=loads.GetValueOrDefault(best.Id)+1;
        }
        m.NextReview = Day + 8;
    }

    public void SeatLeadershipDay(Nation n)
    {
        var m = n.Ministry;
        if (n.Leader == null || !State.Citizens.TryGetValue(n.Leader.Citizen,out var leader))
        {
            ArchiveTerm(n,"Office vacant");
            m.CabinetRating = 50;
            return;
        }
        RegisterAccession(n,leader);
        if (m.LastDay >= Day) return;
        m.LastDay = Day;
        var term = m.Current!;
        if (m.Deputy > 0 && (!State.Citizens.TryGetValue(m.Deputy,out var deputy) || !CanServe(deputy,n.Id))) m.Deputy = 0;
        if ((n.Computer || m.Automatic) && Day >= m.NextReview) FillCabinet(n,true);
        bool review = (Day-term.Day)%4 == 0;
        int total = 0;
        foreach (var p in Portfolios)
        {
            if (!m.Cabinet.TryGetValue(p,out var post)) continue;
            if (!State.Citizens.TryGetValue(post.Citizen,out var c) || !AvailableMinister(n,c) || post.Loyalty <= 5 ||
                post.InterimUntil > 0 && post.InterimUntil <= Day || c.Health < 20)
            {
                m.Cabinet.Remove(p);
                m.Note(Day,$"{SeatPersonalities.Label(p)} · vacancy after departure or expiry.");
                continue;
            }
            if (review)
            {
                int score = MinistryScore(n,p,c);
                int alignment = PoliticalIdentity.Priority(n,Disposition(c).Priority);
                int loyalty = Math.Clamp(post.Loyalty + alignment + (score >= 60 ? 3 : score < 40 ? -6 : 0) +
                    (c.Happiness < 30 ? -6 : 0) + (term.Rival == c.Id ? -2 : 0),0,100);
                if (alignment == -2 && loyalty < 50 && post.Loyalty >= 50)
                    m.Note(Day,$"{c.PersonalName} disputes the charter’s priorities for {SeatPersonalities.Label(Disposition(c).Priority)}.");
                m.Cabinet[p] = post = post with { Score=score, Loyalty=loyalty,
                    Experience=Math.Min(20,post.Experience+(score >= 55 ? 1 : 0)) };
                if (loyalty >= 75) term.Ally = c.Id;
            }
            total += post.Score;
        }
        int average = m.Cabinet.Count == 0 ? 50 : total/m.Cabinet.Count;
        m.CabinetRating = Math.Clamp(average - (m.DisputeUntil > Day ? 15 : 0) + (m.Deputy > 0 ? 2 : 0),0,100);
        if (review && Day > term.Day)
        {
            bool strained = n.MealCoverage < .85f || n.CrowdedDays > 3;
            bool success = !strained && m.CabinetRating >= 55;
            if (success) term.Successes++;
            else if (strained) term.Failures++;
            int change = success ? 2 : strained ? -3 : 0;
            term.Standing = Math.Clamp(term.Standing+change,0,100);
            if (success || strained)
            {
                int skill = strained ? (int)LeadershipSkill.Resilience : (int)SeatPersonalities.ByName[term.Personality].Skill;
                term.Skills[skill] = Math.Min(100,term.Skills[skill]+1);
            }
            if (term.Failures >= 2 && term.Successes >= 2 && success && term.Learned == null)
            {
                term.Learned = term.Personality == "Crisis Manager" ? "Resilient" : "Crisis Manager";
                m.Note(Day,$"{term.Name} learned {term.Learned} through recovery.");
            }
        }
        if (CurrentElection(n) is { EnactedDay: > 0 } vote && m.LastDecision != vote.EnactedDay)
        {
            m.LastDecision = vote.EnactedDay;
            if(term.Register is {} entry)term.Register=entry with{PledgeKept=vote.EnactedDay};
            term.Successes++;
            term.Standing = Math.Min(100,term.Standing+6);
            term.Skills[(int)LeadershipSkill.Integrity] = Math.Min(100,term.Skills[(int)LeadershipSkill.Integrity]+4);
            m.Note(Day,$"Pledge fulfilled · {term.Pledge}.");
        }
        if(review)ConsiderLeadershipChallenge(n);
    }
}
