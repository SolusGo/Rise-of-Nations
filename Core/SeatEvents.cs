namespace Sovereign.Core;

public enum SeatTrigger
{
    Dispute, Election, Cabinet, Minister, Deadlock, Coalition, Regions, Strike, Hunger, Supply,
    Housing, Spending, Deficit, Treaty, Scandal, Corruption, Crown, Faith, Science, Environment,
    Recession, Roads, Win, Defeat, Sponsor, Company, Character, Culture, Anniversary, Victory,
    Loss, Rebuild, Generations, Honour, Windfall, Veterans, Regency, Deputy, Restaurant, Port, Statute
}

public sealed record SeatDocket(int Id, SeatTrigger Trigger, Portfolio Office, PoliticalInterest Side,
    PoliticalInterest Other, string Title, string Question, SeatReply First, SeatReply Second, int Law = 0)
{
    public bool Major => Trigger is SeatTrigger.Dispute or SeatTrigger.Strike or SeatTrigger.Hunger or SeatTrigger.Supply
        or SeatTrigger.Loss or SeatTrigger.Regency or SeatTrigger.Statute;
    public int Cooldown => Major ? 24 : 36;
}

public sealed record SeatReply(string Name,int Cost,int Trust,int Legitimacy,int Standing,int Support,
    LeadershipSkill Skill,int Days,int Gain,bool Repeal = false)
{
    public string Forecast(PoliticalInterest side,PoliticalInterest other) =>
        $"{Cost} gold   ·   Trust {Trust:+0;-0;0}   ·   Legitimacy {Legitimacy:+0;-0;0}   ·   Reputation {Standing:+0;-0;0}\n" +
        $"{side} {Support:+0;-0;0}   ·   {other} {-Support:+0;-0;0}   ·   After {Days} days, {Skill} +{Gain} for the serving sponsor";
}

public sealed record SeatNotice(int Id,int Opened,int Deadline,int Leader,string Reason);
public sealed record SeatConsequence(int Id,int Due,int Leader,bool Second);
public sealed record SeatDisposition(int Id,int Day,string Resolution,bool Second);
public sealed class SeatAgenda
{
    public SeatNotice? Pending { get; set; }
    public SeatConsequence? FollowUp { get; set; }
    public List<SeatDisposition> Closed { get; set; } = [];
    public int Next { get; set; }
    public int LastReview { get; set; }
    public int Serial { get; set; }
    public bool DelegateMinor { get; set; }
    public void Validate()
    {
        if (Serial < 0 || Next < 0 || LastReview < 0 || Closed is null or {Count: > 24} ||
            Closed.Any(c => c == null || !SeatDebates.Book.ContainsKey(c.Id) || c.Day < 1 || c.Resolution == null) ||
            Pending != null && (FollowUp != null || Pending.Leader <= 0 || Pending.Reason == null ||
                !SeatDebates.Book.ContainsKey(Pending.Id) || Pending.Opened < 1 || Pending.Deadline <= Pending.Opened) ||
            FollowUp != null && (!SeatDebates.Book.ContainsKey(FollowUp.Id) || FollowUp.Leader <= 0 || FollowUp.Due < 1 ||
                Closed.Count == 0 || Closed[^1].Id != FollowUp.Id || Closed[^1].Second != FollowUp.Second))
            throw new InvalidDataException("Invalid political docket or outstanding commitment.");
    }
}

public static partial class SeatDebates
{
    // These are shared procedural consequences. Each petition specifies two
    // competing resolutions and the factions that stand to gain or lose.
    private static SeatReply Route(string text) => text[0] switch
    {
        'G' => new(text[1..],7,5,0,2,7,LeadershipSkill.Economics,4,2),
        'T' => new(text[1..],5,2,1,1,5,LeadershipSkill.Organisation,5,3),
        'I' => new(text[1..],3,2,4,-2,-4,LeadershipSkill.Integrity,5,2),
        'P' => new(text[1..],2,4,-1,2,3,LeadershipSkill.Speaking,3,2),
        'R' => new(text[1..],4,3,-2,1,6,LeadershipSkill.Administration,4,3),
        'V' => new(text[1..],0,-2,3,-2,-6,LeadershipSkill.Discipline,3,1),
        'C' => new(text[1..],0,1,-2,1,2,LeadershipSkill.Negotiation,5,1),
        'E' => new(text[1..],0,-3,4,-1,-8,LeadershipSkill.Command,3,2),
        'K' => new(text[1..],0,-1,2,1,-4,LeadershipSkill.Foresight,4,1),
        'L' => new(text[1..],0,2,-3,2,5,LeadershipSkill.Charisma,5,1),
        'S' => new(text[1..],0,-2,1,-1,-3,LeadershipSkill.Resilience,3,2),
        'B' => new(text[1..],0,1,-1,-1,4,LeadershipSkill.Diplomacy,4,1),
        'Q' => new(text[1..],0,0,-4,-3,-7,LeadershipSkill.Adaptability,4,2,true),
        _ => throw new InvalidDataException("Unknown petition response.")
    };

    public static readonly IReadOnlyDictionary<int,SeatDocket> Book = Register();
    internal static readonly Dictionary<SeatTrigger,SeatDocket[]> ByTrigger = Book.Values.GroupBy(v=>v.Trigger).ToDictionary(g=>g.Key,g=>g.ToArray());
    private static Dictionary<int,SeatDocket> Register()
    {
        var result = new Dictionary<int,SeatDocket>();
        foreach (var section in Chapters)
        {
            int number = (int)section.Trigger*10+1;
            foreach (var line in section.Text.Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries))
            {
                var row = line.Split('|');
                var first = Route(row[1]);
                var second = Route(row[2]);
                if (row.Length != 3 || first.Cost > 0 && second.Cost > 0 || first.Name == second.Name ||
                    section.Side == section.Other || string.IsNullOrEmpty(row[0])) throw new InvalidDataException(line);
                result.Add(number,new(number,section.Trigger,section.Office,section.Side,section.Other,row[0],
                    $"The {SeatPersonalities.Label(section.Office)} committee asks which proposal should prevail.",
                    first,second));
                number++;
            }
        }
        foreach(var line in Challenges.Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries))
        {
            var row = line.Split('|');
            int id = int.Parse(row[0],System.Globalization.CultureInfo.InvariantCulture);
            var law = SeatLaw.Book[id];
            result.Add(1000+id,new(1000+id,SeatTrigger.Statute,Portfolio.Justice,law.Supporter,law.Opponent,
                row[1],$"The {law.Opponent} caucus challenges {law.Name}. Its existing effects are {law.Description}.",
                Route(row[2]),Route("QRepeal "+law.Name) with { Cost = (law.Gold+2)/3 },id));
        }
        return result;
    }
}

public sealed partial class Simulation
{
    private void SeatEventsDay(Nation n)
    {
        var a = n.Agenda;
        if (a.LastReview >= Day) return;
        a.LastReview = Day;
        if (a.FollowUp is {} due)
        {
            if (due.Due > Day) return;
            a.FollowUp = null;
            var item = SeatDebates.Book[due.Id];
            var r = due.Second ? item.Second : item.First;
            bool served = n.Ministry.Current?.Citizen == due.Leader;
            if (served)
            {
                var skills = n.Ministry.Current!.Skills;
                skills[(int)r.Skill] = Math.Min(100,skills[(int)r.Skill]+r.Gain);
            }
            Minute(n,item.Title,served ? $"Review complete · {r.Skill} +{r.Gain}." : "A change of office ended the sponsor’s review.");
        }
        if (a.Pending is {} active)
        {
            var item = SeatDebates.Book[active.Id];
            if (n.Leader?.Citizen != active.Leader || item.Law > 0 &&
                (!n.Seat.Statutes.TryGetValue(item.Law,out var expiry) || expiry > 0 && expiry <= Day))
            {
                a.Pending = null;
                Minute(n,item.Title,"Withdrawn after the mandate or law changed.");
            }
            else if (Day >= active.Deadline || n.Computer ||
                a.DelegateMinor && !item.Major && n.Ministry.Cabinet.ContainsKey(item.Office))
                DelegateDocket(n,item);
            return;
        }
        if (n.Leader == null || Day < a.Next || Day < n.Seat.Founded+3) return;
        a.Next = Day + 2;
        var choices = AgendaCauses(n);
        if (choices.Count == 0) return;
        int serial = a.Serial++;
        int start = (int)(unchecked((uint)(State.Seed+n.Id*211+serial*437)) % (uint)choices.Count);
        for(int pass=0;pass<2;pass++)
        for(int offset=0;offset<choices.Count;offset++)
        {
            var cause=choices[(start+offset)%choices.Count];
            if(cause.Urgent!=(pass==0))continue;
            SeatDocket? item = null;
            if (cause.Law > 0) item = SeatDebates.Book.GetValueOrDefault(1000+cause.Law);
            else
            {
                var options = SeatDebates.ByTrigger[cause.Kind];
                for (int i=0;i<options.Length;i++)
                {
                    var test = options[(int)(unchecked((uint)(serial*7+State.Seed+n.Id+i))%(uint)options.Length)];
                    if (a.Closed.All(c=>c.Id!=test.Id || Day-c.Day>=test.Cooldown)) { item=test;break; }
                }
            }
            if (item==null || a.Closed.Any(c=>c.Id==item.Id && Day-c.Day<item.Cooldown)) continue;
            a.Pending = new(item.Id,Day,Day+5,n.Leader.Citizen,cause.Reason);
            Minute(n,item.Title,cause.Reason);
            if (n.Computer || a.DelegateMinor && !item.Major && n.Ministry.Cabinet.ContainsKey(item.Office))
                DelegateDocket(n,item);
            else Tell(n.Id,$"{item.Title} · Review political events by day {Day+5}.");
            return;
        }
    }

    private void DelegateDocket(Nation n,SeatDocket item)
    {
        var t = n.Ministry.Current;
        double reserve=RoutineReserve(n);
        var patron = t == null ? null : SeatPersonalities.ByName[t.Personality];
        int Weight(SeatReply r)
        {
            if (r.Cost > 0 && n.Treasury - r.Cost < reserve) return int.MinValue;
            return r.Trust*(n.Seat.Trust<50?3:1)+r.Legitimacy*(n.Seat.Legitimacy<50?3:1)+r.Standing+
                (patron?.Priority == item.Office && r.Support>0 ? 5 : 0)+(patron?.Skill==r.Skill?3:0)+
                (t?.Interest == item.Side ? r.Support : t?.Interest == item.Other ? -r.Support : 0)-
                (r.Repeal ? 9 : 0);
        }
        int left=Weight(item.First), right=Weight(item.Second);
        bool second=right>left;
        if (Math.Max(left,right)==int.MinValue || ResolveDocket(n.Id,item.Id,second) != null &&
            (Math.Min(left,right)==int.MinValue || ResolveDocket(n.Id,item.Id,!second) != null))
        {
            n.Agenda.Pending=null;
            n.Agenda.Next=Day+8;
            Minute(n,item.Title,"Neither remedy could be enacted. The challenge lapsed.",-2);
        }
    }

    public string? ResolveDocket(int nation,int id,bool second)
    {
        var n=State.Nations[nation];
        var a=n.Agenda;
        if (a.Pending is not {} active || active.Id!=id || active.Leader!=n.Leader?.Citizen ||
            !SeatDebates.Book.TryGetValue(id,out var item)) return "This petition is no longer open.";
        var r=second?item.Second:item.First;
        if (item.Law>0 && !n.Seat.Statutes.ContainsKey(item.Law)) return "The challenged act has already expired.";
        if (n.Treasury<r.Cost) return "The treasury cannot afford this response.";
        if (r.Repeal && RatifyAct(nation,item.Law,true) is {} block)return block;
        a.Pending=null;
        a.Next=Day+8;
        if (!r.Repeal && r.Cost>0)n.Spend(Resource.Gold,r.Cost);
        n.Seat.Legitimacy=Math.Clamp(n.Seat.Legitimacy+r.Legitimacy,0,100);
        if (n.Ministry.Current is {} term)term.Standing=Math.Clamp(term.Standing+r.Standing,0,100);
        void Change(PoliticalInterest bloc,int amount)
        {
            ref int level = ref n.Seat.Relations[(int)bloc];
            level=Math.Clamp(level+amount,-30,30);
        }
        Change(item.Side,r.Support);
        Change(item.Other,-r.Support);
        a.Closed.Add(new(id,Day,r.Name,second));
        if (a.Closed.Count>24)a.Closed.RemoveAt(0);
        a.FollowUp=new(id,Day+r.Days,active.Leader,second);
        Minute(n,item.Title,r.Name,r.Trust);
        Record(HistoricalEventKind.CivicPolicy,nation,active.Leader,item.Title,n.Capital,r.Name);
        return null;
    }
}
