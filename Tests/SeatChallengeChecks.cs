namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckMandateChallenges(Balance rules)
    {
        static void Need(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException("Confidence vote · "+reason);
        }
        static void Wait(Simulation game,int days)
        {
            game.State.Tick+=(long)(game.Rules.TickRate*game.Rules.SecondsPerDay)*days;
            game.ReviewLeadership();
        }
        Simulation Start(SuccessionMode franchise,SeatVote method)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=Government.Commonwealth,Traits=[],Succession=franchise,FounderPortrait=17};
            var sim=New(rules,42,profiles);
            var n=sim.State.Nations[0];var m=n.Ministry;
            Need(m.Current?.Register is {Portrait:17,EntryApproval:50},"The founder has no accession record.");
            n.SetTreasury(250);m.Voting=method;
            // Hold a regular vote using this method so the incumbent and
            // opponent are chosen in the simulation, including a real tally.
            n.Leader=n.Leader! with{NextDay=sim.Day};
            sim.ReviewLeadership();
            Need(m.History[0].Register?.Successor==n.Leader!.Citizen&&m.History[0].Register?.ExitApproval==50,
                "The first term did not record its successor.");
            n.Leader=n.Leader! with{NextDay=sim.Day+12};
            m.Approval=36;
            Need(sim.CallLeadershipChallenge(0)!=null&&m.Challenge==null,"An unsettled mandate was challenged.");
            Wait(sim,2);
            return sim;
        }

        foreach(var franchise in new[]{SuccessionMode.PopularVote,SuccessionMode.Parliament})
        foreach(var method in Enum.GetValues<SeatVote>())
        {
            var a=Start(franchise,method);var home=a.State.Nations[0];var government=home.Ministry;
            double treasury=home.Treasury;
            string? issue=a.CallLeadershipChallenge(0);
            Need(issue==null&&government.Challenge!=null,"Could not call the confidence vote. "+issue);
            var contest=government.Challenge!;
            Need(a.CallLeadershipChallenge(0)!=null&&home.Treasury==treasury-LeadershipChallengeCost,
                "The filing fee was duplicated.");
            var replay=Load(rules,a.Save());
            foreach(var g in new[]{a,replay})
            {
                var nation=g.State.Nations[0];var m=nation.Ministry;
                Wait(g,1);
                Need(nation.Leader!.Sequence==contest.Term&&m.Challenge==contest,"An early transfer bypassed the campaign.");
                Wait(g,1);
                var vote=CurrentElection(nation)!;
                var result=m.Current!.Register!.Ballot!;
                Need(vote.Term==contest.Term+1&&vote.Candidates.Length==2&&vote.Day==contest.Due&&
                    vote.Candidates[0].Citizen==contest.Incumbent&&vote.Candidates[1].Citizen==contest.Opponent&&
                    result.Method==method&&result.Votes==vote.WinningCandidate().Votes&&result.Voters==vote.Turnout&&
                    vote.Candidates.Sum(x=>x.Votes)==vote.Turnout,"Ballot eligibility or result was changed.");
                var people=g.State.Citizens.Values.Where(c=>CanServe(c,0));
                int entitled=franchise==SuccessionMode.Parliament?people.Select(HouseholdAccount).Distinct().Count():people.Count();
                Need(entitled==result.Voters&&m.Challenge==null&&m.History[^1].Register is
                    {Challenged:true,ExitApproval:36,ClosingGold:not null} previous&&previous.Successor==vote.Winner&&
                    previous.Legacy!=null,"The vote used the wrong electorate or lost its predecessor.");
                Need(m.Current.Register.PriorLeader==contest.Incumbent&&m.Current.Register.EntryApproval==36,
                    "Missing transition measures.");
                m.Validate();
                Wait(g,2);Need(g.CallLeadershipChallenge(0)!=null,"Repeated challenge ignored the cooling period.");
            }
            Need(home.Leader==replay.State.Nations[0].Leader&&
                government.Current!.Register==replay.State.Nations[0].Ministry.Current!.Register,
                "A restored confidence vote produced a different mandate.");
        }

        var cancelled=Start(SuccessionMode.PopularVote,SeatVote.Plurality);
        var country=cancelled.State.Nations[0];var original=country.Leader!;
        Need(cancelled.CallLeadershipChallenge(0)==null,"Unable to open a cancellation fixture.");
        var nominee=country.Ministry.Challenge!.Opponent;
        cancelled.State.Citizens[nominee].Health=0;
        Wait(cancelled,2);
        Need(country.Leader==original&&country.Ministry.Challenge==null,"Disqualified challenger forced an early turnover.");
        var automatic=Start(SuccessionMode.Parliament,SeatVote.Plurality);
        var delegated=automatic.State.Nations[0];
        delegated.Computer=true;delegated.MealCoverage=1;delegated.Ministry.Current!.Failures=2;
        automatic.ConsiderLeadershipChallenge(delegated);
        Need(delegated.Ministry.Challenge!=null,"Cabinet did not respond to repeated setbacks.");
        var broken=delegated.Ministry.Clone();
        broken.Challenge=broken.Challenge! with{Opponent=broken.Challenge!.Incumbent};
        bool rejected=false;
        try{broken.Validate();}catch(InvalidDataException){rejected=true;}
        Need(rejected,"An incumbent could challenge themselves.");
        Console.WriteLine("Confidence ballots · four methods, two franchises, fee, withdrawal, delegation, replay, accession and departure records.");
    }
}
