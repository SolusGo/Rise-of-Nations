namespace Sovereign.Core;

internal static class SeatLeagueChecks
{
    public static void Run(Balance rules)=>Simulation.LeagueScenarios(rules);
}

public sealed partial class Simulation
{
    internal static void LeagueScenarios(Balance rules)
    {
        string[] opening=["rotation","plays","camp","open","tour","support","academy","rink","chassis","stable"];
        for(int number=351;number<=360;number++)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=New(rules,42,setup,WorldSettings.Standard with {Diplomacy=number==357,Food=number==360?new FoodSettings():null});
            var w=game.State;var n=w.Nations[0];n.SetTreasury(200);var s=n.Seat;
            if(number==357)
                foreach(var c in w.Citizens.Values.Where(c=>c.Nation==0 && c.Id!=n.Leader!.Citizen))c.Age=21;
            int V(string k)=>s.Read(k);
            Citizen Athlete(int slot)=>w.Citizens[V("member"+slot)];
            void Need(bool ok,string issue){if(!ok)throw new InvalidOperationException($"League #{number} · {issue}");}
            void Act(string id)
            {
                var error=game.DecideSeat(0,id);Need(error==null,id+" · "+error);SeatLeagueRules.Validate(s);
            }
            void Next(int times=1)
            {
                for(int i=0;i<times;i++){game.LeagueDay(n);s.Acted=0;SeatLeagueRules.Validate(s);}
            }
            void Hearing(string action,Func<SeatState,bool> verify)
            {
                var a=Load(rules,game.Save());
                var b=Load(rules,a.Save());
                foreach(var sim in new[]{a,b})
                {
                    var trial=sim.State.Nations[0].Seat;
                    trial.Acted=0;
                    var problem=sim.DecideSeat(0,action);
                    Need(problem==null,action+" "+problem);
                    Need(verify(trial),action+" produced the wrong outcome.");
                    trial.Acted=0;
                    Need(sim.DecideSeat(0,action)!=null,action+" repeated without another qualifying event.");
                    SeatLeagueRules.Validate(trial);
                }
                Need(a.Save()==b.Save(),action+" changed after reload.");
            }
            Act(opening[number-351]);
            var reload=Load(rules,game.Save());
            Need(s.Accounts.SequenceEqual(reload.State.Nations[0].Seat.Accounts) && reload.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,
                "Roster changed on reload.");
            var lead=Athlete(0);lead.PendingTasks=[new WorkerTask(n.Capital)];Next();
            switch(number)
            {
                case 351:
                    Act("order");Next();Act("inning");Next();Act("inning");
                    Need(V("arm")==5 && game.SeatOptions(0).Crisis!=null,"Consecutive games ignored pitching strain.");
                    Hearing("bullpen",t=>t.Read("arm")==1 && t.Read("pitcher")==2);
                    Next();Act("rotate");Next();Need(V("pitcher")==1 && V("arm")==0,"Pitching rotation failed.");
                    for(int i=0;i<3;i++){Act("inning");Next(5);}
                    Need(V("seasons")==1 && V("played")==5 && V("fixtures")==0,"Season never closed.");break;
                case 352:
                {
                    var reserve=game.AddCitizen(0,n.Capital,23);Act("join-"+reserve.Id);Next();
                    Act("practice");Next();Act("play");Next();Act("game");Next();
                    Hearing("clinic",t=>t.Read("practice5")==4 && t.Read("chemistry")==V("chemistry")-2);
                    int starter=V("member0"),load=V("load0");
                    Act("sub-0");Need(V("member0")==reserve.Id && V("member5")==starter && V("load5")==load &&
                        V("games")==1 && V("play")==1,"Substitution changed or lost the player's record.");break;
                }
                case 353:
                {
                    Act("footwork");Next();Act("guard");Next();
                    Need(game.DecideSeat(0,"book-4")!=null && V("division0") is >=1 and <=3,"Ineligible title bout accepted.");
                    Act("book-1");Next();Act("terms");Next();
                    var held=Load(rules,game.Save());Need(held.State.Nations[0].Seat.Read("rounds")==5,"Negotiated distance disappeared.");
                    Act("bout");Next();
                    Need(V("played")==1 && V("rest0")==3 && game.DecideSeat(0,"book-1")!=null,"Recovery period bypassed.");
                    Hearing("film",t=>t.Read("rest0")==3 && t.Read("guard1")==3);
                    Act("corner-1");Next();Act("book-1");Next(V("window"));Need(V("risk")==1,"Expired booking silently renewed.");
                    Act("review");Need(V("risk")==0 && V("guard0")==4 && V("guard1")==0,"Review merged fighter training.");break;
                }
                case 354:
                    Act("study");Next();Act("pair");lead.Happiness=10;Next();
                    Need(V("dispute")==1 && game.DecideSeat(0,"pair")!=null,"Withdrawn chess player included.");
                    Act("redraw");lead.Happiness=80;Next();
                    for(int i=0;i<3;i++){Act("pair");Next();}
                    Hearing("seminar",t=>t.Read("lastSeminar")==1 && Enumerable.Range(0,4).Sum(i=>t.Read("rating"+i))==4000);
                    Need(V("events")==1 && V("champion")>0 && Enumerable.Range(0,4).Sum(i=>V("rating"+i))==4000,"Rating pool or round robin failed.");break;
                case 355:
                    Act("schedule-8");Hearing("rain",t=>t.Read("window")==9);Next(8);Need(V("late")==1,"Missed tour deadline ignored.");
                    Act("reschedule");Next();Act("schedule-13");Next();
                    for(int i=0;i<3;i++){Act("bat");Next();Act("bowl");Next();}
                    Need(V("series")==1 && V("window")==0 && V("played")==3,"A full test series did not close.");break;
                case 356:
                    Act("supply");Next();
                    for(int i=0;i<3;i++){Act("lead-"+i);if(i==0)Hearing("bottle",t=>t.Read("elapsed")==V("elapsed")+8 && t.Read("support")==V("support")-1);Next();}
                    Need(V("stages")==3 && V("stage")==0 && V("elapsed")==0 && V("support")==0,"Timing or support persisted across tours.");break;
                case 357:
                {
                    int graduate=V("member4");Next(5);Act("promote-2");
                    Need(graduate>0 && V("member2")==graduate && V("graduates")==1 && V("member4")==0,"Academy did not promote.");
                    Hearing("parade",t=>t.Read("fans")==V("fans")+15);
                    Next();Act("budget");Next();
                    Hearing("release",t=>t.Read("budget")==0);
                    var outgoing=Load(rules,game.Save());
                    var club=outgoing.State.Nations[0];
                    var cash=club.Treasury;
                    club.Ministry.Approval=70;
                    Need(outgoing.AdoptCharter(0,Government.Parliamentary)==null,"Charter switch refused.");
                    Need(club.Seat.Number!=357 && club.Treasury==cash+6-TransitionGold,"Transfer funds lost on dissolution.");
                    var vacancy=Load(rules,game.Save());
                    var school=vacancy.State.Nations[0].Seat;
                    school.Set("member2",0);
                    var replacement=vacancy.SeatOptions(0).Choices.First(x=>x.Id.StartsWith("join-") && x.Problem==null);
                    Need(vacancy.DecideSeat(0,replacement.Id)==null && school.Read("homegrown2")==0,"Replacement inherited academy credit.");
                    float prior=w.Citizens.Values.Where(c=>c.Nation==0).Sum(c=>c.Wealth);
                    Act("domestic");Next();
                    Need(V("budget")==3 && Math.Abs(w.Citizens.Values.Where(c=>c.Nation==0).Sum(c=>c.Wealth)-prior-3)<.001,"Signing money was not transferred exactly once.");
                    Act("tactics");Next();
                    for(int i=0;i<4;i++){Act("fixture");Next(3);}
                    Need(V("seasons")==1 && V("points")==0 && V("fixtures")==0 && game.DecideSeat(0,"cup")!=null,"League scoring or diplomatic competition gate failed.");
                    s.Set("fans",15);Need(game.DecideSeat(0,"fixture")!=null,"Supporter revolt ignored.");Act("assembly");Need(V("fans")==45,"Supporter hearing failed.");break;
                }
                case 358:
                    Act("ice");Next();Act("period");
                    Hearing("timeout",t=>t.Read("ice")==V("ice")-1 && t.Read("period")==1 && t.Read("load0")==V("load0")-22);
                    Next();Act("line");Next();Act("period");Next();
                    Need(V("period")==2 && V("load0")>0 && V("load2")>0,"Ice time did not follow the line change.");
                    Act("period");Next();Need(V("fixtures")==1 && V("period")==0 && V("wins")+V("losses")==1,"No final score.");break;
                case 359:
                    float wood=n.Amount(Resource.Wood);Act("build-1");Next();
                    for(int i=0;i<3;i++){Act("push");if(i==0)Hearing("telemetry",t=>t.Read("wear")==34 && t.Read("time")==V("time")+5);Next();}
                    Need(n.Amount(Resource.Wood)==wood-4 && V("risk")==1 && V("races")==0,"Failed chassis completed the race.");
                    Act("build-2");Next();
                    for(int i=0;i<4;i++){Act("pace");Next();}
                    Need(V("risk")==0 && V("races")==1 && V("lap")==0,"Rebuilt chassis could not finish.");break;
                case 360:
                {
                    var pen=game.WorksTestSite(BuildingKind.Pasture);
                    var herd=new Herd{Nation=0,Adults=3,Species=StockKind.Horses};game.Food.Herds[pen.Id]=herd;
                    Act("horse-"+pen.Id);Next();Act("train");Next();Act("race");Next();
                    Need(V("starts")==1 && herd.Adults==3 && herd.Resting<1,"Race did not respect herd state.");
                    Hearing("visit",t=>t.Read("form")==V("form")-1 && t.Read("lastStableVisit")==1);
                    herd.Health=.5f;Next();Need(V("welfare")==1 && game.DecideSeat(0,"race")!=null,"Unfit horse raced.");
                    Act("rest");Next();herd.Health=1;Act("inspect");Need(V("welfare")==0 && herd.Adults==3,"Welfare inspection failed.");break;
                }
            }
            Need(lead.PendingTasks is {Count:1},"League service changed manual work orders.");
            s.Set("member0",lead.Id);s.Set("member1",lead.Id);
            try{SeatLeagueRules.Validate(s);throw new InvalidOperationException($"League #{number} duplicate entrant accepted.");}
            catch(InvalidDataException){}
        }
        Console.WriteLine("League 351–360 · additional decisions under real match conditions, blocked repeats, live funds and paired reloads.");
    }
}
