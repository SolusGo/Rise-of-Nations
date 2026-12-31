namespace Sovereign.Core;

internal static class SeatCoalitionChecks
{
    public static void Run(Balance rules)=>Simulation.CheckPartyPromises(rules);
}

public sealed partial class Simulation
{
    internal static void CheckPartyPromises(Balance rules)
    {
        const PoliticalInterest labour=PoliticalInterest.Labour;
        static void Need(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException("Coalitions · "+message);
        }
        Simulation Start()
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=Government.ElectiveKingdom,Traits=[]};
            var game=New(rules,42,profiles);
            var n=game.State.Nations[0];var s=n.Seat;
            n.Ministry.Approval=90;s.Trust=85;s.Legitimacy=80;n.SetTreasury(500);n.MealCoverage=.6f;
            var c=s.Census;c.Begin();
            foreach(var person in game.Trials(n)){person.Happiness=60;c.Add(person,labour);}
            game.OrganiseInterests(n);
            Need(s.Factions[0].Priority==47,"Hunger did not produce a food movement.");
            return game;
        }
        static void Review(Simulation game,int days)
        {
            game.State.Tick+=(long)(game.Rules.TickRate*game.Rules.SecondsPerDay)*days;
            var n=game.State.Nations[0];
            game.CoalitionReview(n);
            n.Seat.Validate(game.Day,n.Seat.Number);
        }
        var original=Start();var nation=original.State.Nations[0];var seat=nation.Seat;
        Need(original.FormAlliance(0,labour,11)!=null&&original.FormAlliance(0,labour,47)==null&&
            original.AllyInterest(0,labour)!=null,"Invalid or duplicate pact.");
        Need(original.PredictAct(0,47).Forecast.Contains("promise"),"A promised bill lacked its forecast.");
        var previewState=original.Save();
        var forecast=original.ReviewAct(0,11);
        Need(forecast.Division==original.PredictAct(0,11) && forecast.Positions.Length==1 &&
            forecast.Positions[0].Group==labour && forecast.Positions[0].Priority==47 &&
            forecast.Changes.Length>0 && original.Save()==previewState,"Detached bill preview changed the nation or lost a party.");
        Need(original.RatifyAct(0,11,false)==null&&seat.Parties!.Pledge!.Passed==0,"Unrelated bill discharged a specific obligation.");
        var division=seat.Divisions!.Single();
        Need(division.Support==forecast.Division.Support && division.Positions.SequenceEqual(forecast.Positions) &&
            division.Citizen==nation.Leader!.Citizen && division.Term==nation.Leader.Sequence &&
            forecast.Changes.All(x=>Math.Abs(original.Policy(0).Adjustment(x.Effect)-x.After)<.0001f),
            "The vote or its effects diverged from the preview.");
        Need(original.RatifyAct(0,11,false)!=null && seat.Divisions!.Count==1,"Rejected measure entered the record.");
        var detached=CampaignSnapshot.CaptureForWrite(original.State);
        var savedPosition=division.Positions[0];
        division.Positions[0]=savedPosition with{Support=101};
        Need(detached.Value.Nations[0].Seat.Divisions!.Single().Positions[0]==savedPosition,"Snapshot shared a constituency.");
        bool invalid=false;
        try{Load(rules,original.Save());}catch(InvalidDataException){invalid=true;}
        Need(invalid,"Malformed constituency support was accepted.");
        division.Positions[0]=savedPosition;
        Need(original.ExtendAlliance(0)==null&&seat.Legitimacy==75&&original.ExtendAlliance(0)!=null,
            "Extension did not charge authority or was repeatable.");
        var copy=Load(rules,original.Save());
        foreach(var game in new[]{original,copy})
        {
            var s=game.State.Nations[0].Seat;
            Review(game,8);
            Need(s.Coalition==0&&s.Parties!.Pledge is {Extended:true},"Extension was lost.");
            Need(game.RatifyAct(0,47,false)==null&&s.Parties!.Pledge!.Passed==47,"The promised act was not delivered.");
            Review(game,4);
            Need(s.Coalition<0&&s.Parties is {Kept:1,Broken:0},"Honoured agreement was lost.");
            Need(game.AllyInterest(0,labour)==null,"A new open agreement could not be negotiated.");
            Review(game,8);
            Need(s.Parties is {Broken:1,Breach:not null}&&game.AllyInterest(0,labour)!=null,
                "A prior statute discharged a new promise or the breach went unnoticed.");
            Need(game.RatifyAct(0,23,false)==null&&s.Parties is {Repaired:1,Breach:null},
                "A new labour act failed to repair the relationship.");
            game.CoalitionReview(game.State.Nations[0]);
            var record=game.State.Nations[0].Ministry.Current?.Outcomes;
            Need(record is {AgreementsKept:1,AgreementsBroken:1,AgreementsRepaired:1},
                "A coalition result was lost or counted twice.");
            var resumed=Load(rules,game.Save());
            Need(resumed.State.Nations[0].Ministry.Current?.Outcomes==record,"Coalition term history changed after loading.");
        }
        Need(seat.Parties!.History.SequenceEqual(copy.State.Nations[0].Seat.Parties!.History),"Coalition record diverged after restoration.");

        var reversal=Start();var cabinet=reversal.State.Nations[0];var docket=cabinet.Seat;
        Need(reversal.FormAlliance(0,labour,47)==null&&reversal.RatifyAct(0,47,false)==null,"Could not enact the programme.");
        Review(reversal,1);
        var substitute=reversal.ReviewAct(0,50);
        Need(substitute.Division.Replaces==47 && substitute.Changes.Length>0,"No comparison with the replaced act.");
        Need(reversal.RatifyAct(0,50,false)==null&&docket.Parties!.Pledge!.Passed==0,"Replacing the promised bill was ignored.");
        Need(docket.Divisions!.Last() is {Bill:50,Replaced:47} &&
            substitute.Changes.All(x=>Math.Abs(reversal.Policy(0).Adjustment(x.Effect)-x.After)<.0001f) &&
            Load(rules,reversal.Save()).State.Nations[0].Seat.Divisions!.Count==2,"Replacement or reload lost the vote.");
        Review(reversal,7);
        Need(docket.Parties!.Breach is {Bill:47},"Broken priority was not preserved.");
        Review(reversal,6);
        Need(docket.Parties.Breach==null&&docket.Parties.Repaired==0,"Timed-out recovery was counted as success.");

        var election=Start();var country=election.State.Nations[0];var house=country.Seat;
        country.Ministry.Voting=SeatVote.RegionalCollege;
        Review(election,1);
        Need(election.RetireLeader(0)==null,"A regional ballot was unavailable.");
        election.OrganiseInterests(country);
        var faction=house.Factions[0];
        var latest=faction.Ballots.Last();
        Need(latest.Districts>0&&latest.Total==CurrentElection(country)!.Turnout,"Regional seat or turnout count missing.");
        var archive=CampaignSnapshot.CaptureForWrite(election.State);
        int priorCount=faction.Ballots.Count;
        country.MealCoverage=1;country.CrowdedDays=4;
        election.OrganiseInterests(country);
        var updated=house.Factions[0];
        Need(updated.Priority==11&&updated.Since==faction.Since&&updated.Ballots.Count==priorCount,
            "A new grievance discarded election history or counted the ballot again.");
        Need(OppositionVote(house,0,62,false)<0&&OppositionVote(house,0,62,true)>0,
            "A rival franchise had no effect on the vote.");
        updated.Ballots.Clear();house.Parties!.History.Clear();
        Need(archive.Value.Nations[0].Seat.Factions[0].Ballots.Count==priorCount&&
            archive.Value.Nations[0].Seat.Parties!.History.Count>0,"A detached snapshot shared party data.");

        var agent=Start();var admin=agent.State.Nations[0];
        Need(agent.FormAlliance(0,labour,47)==null,"Delegated agreement missing.");
        agent.ConsiderLaws(admin);
        Need(admin.Seat.Parties!.Pledge!.Passed==47,"The delegate ignored an affordable obligation.");
        admin.Seat.Parties.Pledge=admin.Seat.Parties.Pledge with {Passed=6};
        bool rejected=false;
        try{admin.Seat.Validate(agent.Day,admin.Seat.Number);}catch(InvalidDataException){rejected=true;}
        Need(rejected,"A forged agreement with another sponsor was accepted.");
        Console.WriteLine("Political interests · election returns, changing priorities, opposition, pledges, extension, repeal, reconciliation, AI and save continuity passed.");
    }
}
