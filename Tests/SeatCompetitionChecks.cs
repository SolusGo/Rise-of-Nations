using Sovereign.Core;

internal static class SeatCompetitionChecks
{
    public static void Run(Balance rules)
    {
        static void Check(bool ok, string issue)
        {
            if (!ok) throw new InvalidOperationException(issue);
        }
        Simulation Start(int number)
        {
            var profiles = rules.Nations.CampaignProfiles(3,42);
            var key = rules.Nations.Governments.Single(pair => pair.Value.CatalogueNumber == number).Key;
            profiles[0] = profiles[0] with { Government = key, Traits = [] };
            return Simulation.New(rules,42,profiles);
        }
        static void Next(Simulation sim)
        {
            int until = sim.Day + 1;
            while (sim.State.Nations[0].Seat.Reviewed < until)
            {
                sim.Advance();
                if (sim.Day > until) throw new InvalidOperationException($"Missing competition review on day {until}.");
            }
        }
        static void Act(Simulation sim, string id)
        {
            var problem = sim.DecideSeat(0,id);
            if (problem != null) throw new InvalidOperationException($"Day {sim.Day} · {id} · {problem}");
        }
        var gym = Start(363);
        var host = gym.State.Nations[0];
        var wall = host.Seat;
        host.SetTreasury(0);
        Check(gym.DecideSeat(0,"wall") != null && wall.Read("wall") == 0, "A free climbing wall bypassed funding.");
        host.SetTreasury(200);
        Act(gym,"wall");
        Check(host.Treasury == 195 && wall.Read("player0") != 0 && gym.DecideSeat(0,"harder") != null,
            "The gym failed to charge, assign residents or limit daily decisions.");
        Next(gym);
        Act(gym,"route-4");
        Check(wall.Read("style")==4 && wall.Read("hold")==5, "Technical footwork problem lost its holds.");
        Next(gym);
        Act(gym,"harder");
        Next(gym);
        Act(gym,"attempt-0");
        Check(wall.Read("tries0")==1 && wall.Read("load0")>0 && wall.Read("skill0")>0,
            "A project must track practice, progression and recovery.");
        int fatigue = wall.Read("load0");
        Next(gym);
        Check(wall.Read("load0") < fatigue && wall.Read("dues") > 0, "Recovery or membership income failed.");
        var project=Simulation.Load(rules,gym.Save());
        Act(project,"project-0");
        project=Simulation.Load(rules,project.Save());
        var wallJob=project.State.Nations[0].Seat;
        Check(wallJob.Read("projectOwner")==wallJob.Read("player0") && wallJob.Read("tops")==wall.Read("tops"),"Rehearsal scored an ascent.");
        Next(project);
        var reset=Simulation.Load(rules,project.Save());
        Act(reset,"route-0");
        Check(reset.State.Nations[0].Seat.Read("projectOwner")==0,"Project survived a changed route.");
        int flashes=wallJob.Read("flashes");
        Act(project,"attempt-0");
        Check(wallJob.Read("personalAttempts")==1 && wallJob.Read("projectOwner")==0 && wallJob.Read("flashes")==flashes,
            "A second try recorded a flash or retained a bonus.");
        Act(gym,"scale");
        string saved = gym.Save();
        var replay = Simulation.Load(rules,saved);
        Check(replay.SeatOptions(0).Briefing.Contains("Font 5+") && replay.Save()==saved, "Grade, route or climber failed reload.");
        Next(gym);
        Next(replay);
        Act(gym,"meet");
        Act(replay,"meet");
        Check(replay.Save()==gym.Save(), "Meet results diverged after reloading.");
        Next(gym);
        Act(gym,"holds");
        Check(wall.Read("tries0")==0 && wall.Read("games0")==1, "A new problem must clear attempts and keep career totals.");

        var game = Start(381);
        var team = game.State.Nations[0];
        var s = team.Seat;
        team.SetTreasury(200);
        Check(game.DecideSeat(0,"league")!=null, "An empty roster entered a league.");
        for(int i=0; i<5; i++)
        {
            var recruit = game.SeatOptions(0).Choices.First(a => a.Id.StartsWith("sign-") && a.Problem==null);
            Act(game,recruit.Id);
            Next(game);
        }
        Check(Enumerable.Range(0,5).Select(i=>s.Read("player"+i)).Distinct().Count()==5, "Duplicated competitive players.");
        int academy = s.Read("player4");
        Act(game,"promote-4");
        Check(Enumerable.Range(0,3).Any(j=>s.Read("player"+j)==academy), "Promotion changed no starters.");
        Next(game);
        var community=Simulation.Load(rules,game.Save());
        var club=community.State.Nations[0];
        double before=club.Treasury;
        Act(community,"community");
        Check(club.Treasury==before&&club.Seat.Read("community")==1&&club.Seat.Read("target")==2,
            "A prize share paid an advance or opened the wrong target.");
        Next(community);
        Check(community.DecideSeat(0,"sponsor")!=null,"Sponsor contracts overlapped.");
        before=club.Treasury;
        int earned=club.Seat.Read("wins"),paid=club.Seat.Read("fees");
        var parallel=Simulation.Load(rules,community.Save());
        Act(community,"league");Act(parallel,"league");
        Check(club.Treasury==before+3*(club.Seat.Read("wins")-earned)&&club.Seat.Read("fees")==paid&&
            community.Save()==parallel.Save()&&community.ClubResults(0).Single().Contains("League"),
            "Community match settlement or result replay failed.");
        while(community.Day<club.Seat.Read("sponsor"))Next(community);
        Check(club.Seat.Read("community")==0&&club.Seat.Read("lastPayment")==0&&club.Seat.Read("missedDeals")==1,
            "A short sponsor campaign earned the payment.");
        Act(game,"sponsor");
        Check(s.Read("sponsor")==game.Day+9 && s.Read("target")==2,"Sponsorship did not open a win target.");
        Next(game);
        Act(game,"plan-6");
        Next(game);
        Act(game,"scrim");
        Check(s.Read("prep")>0 && s.Read("scrims")==1, "Scrimmage did not prepare the team.");
        Next(game);
        replay = Simulation.Load(rules,game.Save());
        Act(game,"league");
        Act(replay,"league");
        Check(s.Read("wins")+s.Read("losses")==1 && s.Read("games0")==1 && s.Read("load0")>0 &&
            game.Save()==replay.Save(), "League records, fatigue or deterministic replay failed.");
        Next(game);Next(replay);
        int skill=s.Read("skill4"),record=s.Read("games0");
        Act(game,"review");Act(replay,"review");
        Check(s.Read("games0")==record && s.Read("skill4")==Math.Min(20,skill+3) && game.Save()==replay.Save(),
            "Match review changed the score or lost a reserve.");
        Next(game);Check(game.DecideSeat(0,"review")!=null,"The same game was analysed twice.");
        Check(game.ClubResults(0).Count()==2&&game.ClubResults(0).First().Contains("League")&&game.ClubResults(0).Last().Contains("Scrim"),
            "Fixture and practice history were not kept separately.");
        var bad=Simulation.Load(rules,game.Save()).State.Nations[0].Seat;
        bad.Set("recordHead",SeatClubRecord.Size);
        bool blocked=false;
        try{SeatClubRecord.Validate(bad,game.Day);}catch(InvalidDataException){blocked=true;}
        Check(blocked,"Overflowing result index accepted.");
        Simulation.CheckCompetitiveManagers(rules);
        Check(s.Accounts.Count<=128 && wall.Accounts.Count<=128, "Competition exceeded the national ledger.");
        Console.WriteLine("Competition checks passed for climbing projects, holds, grading, meets, rosters, promotions, sponsors, scrims and league replay.");
    }
}
