namespace Sovereign.Core;

internal static class SeatElectiveChecks
{
    public static void Run(Balance rules)=>Simulation.CheckElectiveCollege(rules);
}

public sealed partial class Simulation
{
    internal static void CheckElectiveCollege(Balance rules)
    {
        RuralTrial Start(int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,2,age:age));
            var voters=g.Sim.State.Citizens.Values.Where(c=>CanServe(c,0)).ToArray();
            g.Need(voters.Length>=5,"The college fixture needs five adult citizens.");
            foreach(var c in voters)
            {
                c.Household=c.Id;c.Parent=0;c.Health=90;c.Happiness=75;c.Age=32;c.Hunger=0;c.Wealth=5;
            }
            g.N.Ministry.Approval=70;g.N.MealCoverage=1;
            g.Need(g.Sim.Policy(0).Government.Succession==SuccessionMode.Parliament,"Incorrect founding franchise.");
            return g;
        }
        RuralTrial Copy(RuralTrial g)=>new(Load(rules,g.Sim.Save()));
        static void Play(RuralTrial g,params string[] acts)
        {
            foreach(string act in acts){g.Act(act);g.Next();}
        }
        static void Reject(RuralTrial g,string action)
        {
            var prior=g.S.Accounts.ToArray();double gold=g.N.Treasury;int day=g.S.Acted;
            g.Need(g.Sim.DecideSeat(0,action)!=null&&g.S.Accounts.SequenceEqual(prior)&&
                g.N.Treasury==gold&&day==g.S.Acted,"A blocked decision had an effect · "+action);
        }
        static ElectionResult Poll(RuralTrial g)
        {
            var previous=g.N.Leader!;
            string? issue=g.Sim.RetireLeader(0);
            g.Need(issue==null&&previous.Citizen!=g.N.Leader?.Citizen,"Failed to hand over office. "+issue);
            var result=CurrentElection(g.N)!;
            g.Need(result!=null&&result.Winner==g.N.Leader!.Citizen&&result.Term==previous.Sequence+1&&
                result.Turnout==g.Sim.State.Citizens.Values.Where(c=>CanServe(c,0)).Select(HouseholdAccount).Distinct().Count(),
                "The electoral register lost a household or counted a second ballot.");
            g.Validate();return result!;
        }

        int stage=0;
        foreach(int age in new[]{1,5,8,11,14})
        {
            var g=Start(age);
            var board=g.Sim.SeatOptions(0);
            g.Need(board.Briefing.Contains("+"+NobleStrength(stage)+" preference"),"Missing electoral strength.");
            g.Act("promise");int speaker=g.R("elector");
            g.Need(g.R("due")==g.Sim.Day+3+stage++&&g.R("pendingSeats")==2&&speaker>0,"Wrong age, speaker or seats.");
            var saved=Copy(g);
            foreach(var x in new[]{g,saved})
            {
                x.Next();Reject(x,"diet");x.Deadline();
                x.Need(x.R("broken")==0,"Default arrived before the end of the day.");
                x.Next();x.Warning();x.Need(x.R("aggrieved")==speaker&&x.R("votes")==0&&
                    x.Sim.State.Citizens[speaker].Happiness==69,"The broken promise had no personal cost.");
                Reject(x,"promise");double before=x.N.Treasury;
                x.Act("repair");x.Warning(false);
                x.Need(x.N.Treasury==before-12&&x.Sim.State.Citizens[speaker].Happiness==75&&x.R("votes")==0,
                    "Compensation minted votes, failed to pay or ignored the injured house.");
            }
            g.Need(g.S.Accounts.SequenceEqual(saved.S.Accounts)&&g.S.Log.SequenceEqual(saved.S.Log),"Default replay diverged.");
        }
        var diet=Start();
        Play(diet,"promise","honour","estate","hear","diet","promise","honour","estate","hear","diet");
        var sponsors=Enumerable.Range(1,5).Select(i=>diet.R("noble"+i)).Where(id=>id>0).ToArray();
        diet.Need(sponsors.Length==4&&sponsors.Distinct().Count()==4,"The diet failed to register four different households.");
        int target=sponsors[3];
        var candidate=diet.Sim.State.Citizens[target];
        candidate.Happiness=72;
        var control=Copy(diet);
        foreach(int id in sponsors.Take(3))Play(diet,$"back{id}-{target}");
        var restored=Copy(diet);
        diet.Need(diet.Sim.ElectiveRoll(0).Houses.Count(h=>h.Nominee!=null)==3,"The live roll omitted a nomination.");
        var ordinary=Poll(control);
        var chosen=Poll(diet);var recurrent=Poll(restored);
        diet.Need(ordinary.Winner!=target&&chosen.Winner==target&&chosen.WinningCandidate().Votes>=3&&
            diet.R("backers")==3&&diet.R("returned")==3&&chosen.Candidates.SequenceEqual(recurrent.Candidates)&&
            chosen.Groups.SequenceEqual(recurrent.Groups)&&diet.S.Log.SequenceEqual(restored.S.Log),
            "Equal control and endorsed elections, or reload changed the winner.");
        diet.Need(diet.R("collegeTerm")==0&&diet.R("votes")==0&&!LegacyProof(diet.N)&&
            diet.N.Ministry.Current!.Ceremony=="Return of the royal electors"&&diet.Sim.ElectiveRoll(0).LastReturn!=null,
            "The new monarch inherited votes or lost the return.");
        foreach(var mode in Enum.GetValues<SeatVote>())
        {
            var g=Start();g.N.Ministry.Voting=mode;
            Play(g,"promise","honour","estate","hear","diet");g.First("back");g.Next();
            var elector=g.Sim.State.Citizens[g.R("noble1")];
            elector.Happiness=25;
            Poll(g);
            g.Need(g.R("backers")==0,"A withdrawn signature altered the count.");
        }
        var inherited=Start();Play(inherited,"promise","honour","promise");
        int due=inherited.R("due"),debtor=inherited.R("pledgeBy");
        Poll(inherited);
        inherited.Need(inherited.R("due")==due&&inherited.R("pledgeBy")==debtor&&inherited.R("votes")==2,
            "A succession either cleared the deadline or inherited settled votes.");
        inherited.Act("release");inherited.Need(inherited.R("due")==0&&inherited.R("votes")==0,"Released votes survived.");

        var change=Start();Play(change,"promise","honour","estate","hear","diet");
        change.First("back");change.Next();change.S.Statutes[123]=0;
        change.Sim.ApplySuccessionSettlement(change.N,true);
        change.Need(change.R("collegeTerm")==0&&change.Sim.SeatOptions(0).Choices.All(a=>!a.Id.StartsWith("back")),
            "The hereditary settlement left a competing electoral appointment.");
        change.Act("promise");var petitioner=change.Sim.State.Citizens[change.R("elector")];
        double priorMood=petitioner.Happiness;
        change.Need(change.Sim.AdoptCharter(0,Government.GrandDuchy)==null&&petitioner.Happiness==priorMood-6&&
            change.S.Log.Any(e=>e.Subject=="Unsettled electoral petition")&&change.R("due")==0,
            "Dissolving the college silently erased a promise.");

        var lost=Start();Play(lost,"promise","honour","estate");
        lost.Sim.State.Citizens[lost.R("seatHolder1")].Health=0;
        lost.Next();lost.Need(lost.R("votes")==1&&lost.R("pendingSeats")==1,"Vacancy displaced the wrong promise.");
        lost.Act("hear");lost.Next();Reject(lost,"diet");

        var poor=Start();poor.N.SetTreasury(0);poor.N.Computer=true;
        poor.Act("promise");poor.Next(poor.R("due")-poor.Sim.Day+1);poor.Warning();
        poor.Sim.RunDelegation(poor.N,poor.Sim.SeatOptions(0));
        poor.Need(poor.R("broken")==0&&poor.N.Treasury==0,"Unaffordable redress trapped the AI.");
        for(int i=0;i<10;i++){poor.Next();poor.Sim.RunDelegation(poor.N,poor.Sim.SeatOptions(0));}
        poor.Need(poor.R("mandates")==1&&poor.R("due")==0&&poor.N.Treasury==0&&poor.R("nominee1")!=0,
            "An insolvent court could not rebuild support and nominate a candidate.");

        var old=Start();old.S.Set("votes",3);old=Copy(old);old.Act("diet");
        old.Need(old.R("mandates")==1&&old.R("noble1")==0,"Pooled votes in a legacy save were lost or issued new endorsements.");
        var invalid=Start();invalid.S.Set("nominee1",10);
        bool rejected=false;
        try{invalid.Validate();}catch(InvalidDataException){rejected=true;}
        invalid.Need(rejected,"An endorsement without an elector passed validation.");
        Console.WriteLine("Elective Kingdom · five ages, debtor continuity, controlled and endorsed succession, all voting methods, default, reform, AI and replay.");
    }
}
