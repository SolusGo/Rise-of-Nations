using Sovereign.Core;

internal static class SeatLeadershipChecks
{
    public static void Run(Balance rules)
    {
        static void Require(bool condition,string problem)
        {
            if (!condition) throw new InvalidOperationException(problem);
        }
        var record=new TermOutcomes{Since=17};
        record.CloseDay(17,true,false,true);
        record.CloseDay(17,true,true,true);
        record.CloseDay(18,false,true,false);
        Require(record is {Days:2,ShortPay:1,ShortLocal:1,ShortField:1} &&
            !record.Invalid(1,18) && (record with {ShortPay=3}).Invalid(1,18) &&
            (record with {AgreementsKept=2,AgreementsBroken=1}).Invalid(1,18) &&
            (record with {AgreementsRepaired=-1}).Invalid(1,18) &&
            !(record with {AgreementsRepaired=1}).Invalid(1,18) &&
            (record with {Joint=1}).Invalid(1,18) && record.Invalid(1,17),"Invalid term counts or duplicate daily report.");
        var traits = SeatPersonalities.All;
        Require(traits.Length == 150 && SeatPersonalities.ByName.Count == 150 &&
            traits.Select(t => (t.Skill,t.Priority,t.Preference)).Distinct().Count() == 150,
            "Missing or duplicate leadership disposition.");
        Require(Simulation.Portfolios.Length == 25,"Missing ministerial portfolios.");
        var profiles = rules.Nations.CampaignProfiles(3,42);
        profiles[0] = profiles[0] with { Government = Government.Monarchy, Traits = [], FounderName = "Mae Hollow",
            FounderPersonality = "Builder", LeaderTitle = "High Warden", Succession = SuccessionMode.Hereditary };
        profiles[1] = profiles[1] with { Government = Government.Commonwealth, Traits = [], Succession = SuccessionMode.PopularVote };
        var sim = Simulation.New(rules,42,profiles);
        var n = sim.State.Nations[0];
        var m = n.Ministry;
        Require(n.Leader!.Name == "Mae Hollow" && m.Current is { Personality: "Builder", Title: "High Warden" } &&
            sim.State.Citizens[n.Leader.Citizen].PersonalName == n.Leader.Name,"Founder lost their citizen identity.");
        var choices = sim.MinistryCandidates(n,Portfolio.Infrastructure).Take(3).ToArray();
        var first = choices[0];
        Require(sim.AssignMinister(0,Portfolio.Infrastructure,first.Id,true)==null &&
            sim.AssignMinister(0,Portfolio.Infrastructure,first.Id)==null,"Interim promotion failed.");
        m.Current!.Outcomes=new(){Since=sim.Day,Laws=1};
        var detached = CampaignSnapshot.Capture(sim.State).Nations[0].Ministry;
        Require(detached.Current?.Outcomes?.Laws==1 &&
            !ReferenceEquals(detached.Current.Outcomes,m.Current.Outcomes),"Shared mandate record in snapshot.");
        var saved = m.Clone();
        Require(!ReferenceEquals(detached.Current!.Skills,m.Current!.Skills) &&
            !ReferenceEquals(detached.Cabinet,m.Cabinet) && !ReferenceEquals(saved.Cabinet,m.Cabinet),"Shared campaign records.");
        Require(sim.AssignMinister(0,Portfolio.Infrastructure,0)==null && detached.Cabinet.Count == 1,"Minister dismissal damaged a snapshot.");
        var heir = choices[1];
        heir.Age = 14;
        Require(sim.DesignateSuccessor(0,heir.Id)==null && sim.DesignateSuccessor(0,first.Id,true)==null,"Regency refused.");
        sim.State.Citizens[n.Leader.Citizen].Health = 0;
        sim.ReviewLeadership();
        Require(n.Leader.Citizen == first.Id && m.RegentFor == heir.Id && m.History.Count == 1,"Regency succession.");
        heir.Age = 16;
        sim.ReviewLeadership();
        Require(n.Leader.Citizen == heir.Id && m.RegentFor == 0 && m.History.Count == 2,"Heir did not inherit.");
        sim.FillCabinet(n);
        Require(m.Cabinet.Count > 0 && m.Cabinet.Count <= sim.CabinetCapacity(n) &&
            m.Cabinet.Values.All(v=>v.Citizen!=n.Leader.Citizen),"Cabinet capacity or eligibility.");
        var elect = sim.State.Nations[1];
        foreach (var mode in Enum.GetValues<SeatVote>())
        {
            elect.Ministry.Voting = mode;
            elect.Leader = elect.Leader! with { NextDay=sim.Day };
            sim.ReviewLeadership();
            var vote = Simulation.CurrentElection(elect)!;
            var count = elect.Ministry.Counts[^1];
            Require(count.Method == mode && count.Eligible == vote.Turnout && count.Rounds.All(r => r.Sum()==vote.Turnout) &&
                count.Districts.Sum(d=>d.Votes.Sum())==vote.Turnout && vote.Candidates.Sum(c=>c.Votes)==vote.Turnout,"Lost or duplicated a vote.");
            if (mode == SeatVote.RegionalCollege) Require(count.Seats.Sum()==count.Districts.Length,"College seat mismatch.");
            elect.Ministry.Validate();
        }
        m.Validate();
        var copy = Simulation.Load(rules,sim.Save());
        Require(copy.State.Nations[0].Ministry.History[0].Outcomes?.Laws==1 &&
            copy.State.Nations[0].Ministry.Current?.Outcomes==null,"Inherited or lost the predecessor's record.");
        Require(copy.State.Nations[0].Ministry.History.Count==2 && copy.State.Nations[1].Ministry.Counts[^1].Method==SeatVote.RegionalCollege,
            "Lost succession or regional counts on load.");
        saved.Current!.Skills[0] = 101;
        bool invalid = false;
        try { saved.Validate(); } catch (InvalidDataException) { invalid=true; }
        Require(invalid,"Invalid leader skills accepted.");
        Simulation.CheckMandateChallenges(rules);
        Console.WriteLine("150 dispositions, 25 portfolios, 4 ballot systems, founding, regency, cabinet, succession and detached records.");
    }
}
