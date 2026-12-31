namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CheckClubSurvival(Balance rules)
    {
        // Start below the reserve. Keep the real contract, fee, performance
        // and supporter rules, with no paid subsidies or invented wins.
        var game=RuralStart(rules,381,age:1);
        var n=game.State.Nations[0];
        n.SetTreasury(0);
        foreach(var c in game.Trials(n)){c.Hunger=0;c.Fatigue=0;c.Happiness=75;c.Health=100;}
        n.Seat.DelegateActions=true;
        for(int i=0;i<40;i++)
        {
            double prior=n.Treasury;
            game.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
            game.InstitutionDay(n);game.RunDelegation(n,game.SeatOptions(0));
            var s=n.Seat;s.Validate(game.Day,381);
            if(n.Treasury<Math.Min(prior,s.Reserve)||n.Treasury!=s.Read("income")-s.Read("fees"))
                throw new InvalidOperationException("Community programme spent protected funds or lost a fee.");
            if(i==6){game=Load(rules,game.Save());n=game.State.Nations[0];}
        }
        if(n.Seat.Read("trials")<3||n.Seat.Read("lastContract")==0||n.Seat.Read("wins")+n.Seat.Read("losses")<3)
            throw new InvalidOperationException("An unfunded roster could not enter and finish matches.");
        Console.WriteLine($"Low cash · {n.Seat.Read("trials")} trials · {n.Seat.Read("wins")}–{n.Seat.Read("losses")} · {n.Treasury} gold.");
    }

    internal static void CheckCompetitiveManagers(Balance rules)
    {
        CheckClubSurvival(rules);
        foreach(int id in new[]{357,363,381})
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(pair=>pair.Value.CatalogueNumber==id).Key,Traits=[]};
            var game=New(rules,42,profiles,new WorldSettings(CharterVictories:true,Diplomacy:id==357));
            var n=game.State.Nations[0];
            n.Computer=true;n.SetTreasury(600);n.MealCoverage=1;n.Ministry.Approval=75;
            n.Seat.Trust=85;n.Seat.Legitimacy=80;
            if(id==357)
            {
                foreach(var c in game.Trials(n)){c.Age=21;c.Happiness=86;c.Fatigue=0;}
                for(int extra=0;extra<3;extra++)game.AddCitizen(0,n.Capital,21);
                var (offer,error)=game.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
                if(offer==null || game.AnswerTreaty(1,offer.Id,true)!=null)throw new InvalidOperationException(error??"Missing international partner.");
                game.State.Treaties.Values.Single(p=>p.Kind==TreatyKind.ResearchPact).Expires=game.Day+125;
            }
            // Exercise real board choices, dates and objectives in a well-fed
            // team. No opposition, contract, score or victory fields are seeded.
            bool replayedFinal=false;
            for(int i=0;i<120;i++)
            {
                game.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                game.InstitutionDay(n);
                var board=game.SeatOptions(0);
                game.RunDelegation(n,board);
                game.ReviewCharterVictory(n);
                n.Seat.Validate(game.Day,id);
                string stage=id==357?"leg":id==363?"round":"circuitRound";
                if(!replayedFinal&&n.Seat.Read(stage)==1)
                {
                    var loaded=Load(rules,game.Save());
                    if(!game.ClubResults(0).SequenceEqual(loaded.ClubResults(0))||loaded.SeatOptions(0).Briefing!=game.SeatOptions(0).Briefing)
                        throw new InvalidOperationException("Pending final or opponent changed on reload "+id);
                    replayedFinal=true;
                    var test=new RuralTrial(loaded);
                    string due=id==357?"legDue":id==363?"roundDue":"tournamentDue";
                    test.Next(test.R(due)-test.Sim.Day+1);
                    test.Need(test.R(stage)==0&&test.R(due)==0&&test.R(id==357?"abandoned":"forfeits")>0,"An expired event stayed open.");
                }
                if(i==59){game=Load(rules,game.Save());n=game.State.Nations[0];}
            }
            var s=n.Seat;
            Console.WriteLine($"Manager #{id} · {string.Join(", ",game.CharterTargets(0).Select(x=>$"{x.Label} {x.Current}/{x.Needed}"))} · {s.Distinctions?.Awards.Count} award · {game.CharterObstacle(0)}");
            if(!replayedFinal||game.ClubResults(0).Count()!=SeatClubRecord.Size)
                throw new InvalidOperationException($"Missing tournament evidence #{id}.");
            if(s.Distinctions?.Awards.Count!=1)throw new InvalidOperationException($"Manager #{id} did not qualify.");
        }
    }
}
