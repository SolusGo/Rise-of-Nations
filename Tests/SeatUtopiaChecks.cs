using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

internal static class SeatUtopiaChecks
{
    public static void Run(Balance rules)=>Simulation.UtopiaScenarios(rules);
}

public sealed partial class Simulation
{
    internal static void UtopiaScenarios(Balance rules)
    {
        string[] opening=["standards","access","mediation","scholarship","garden","survey","productivity","school","support","exchange","studio","sanctuary","balance","care","friendship"];
        var failures=new List<string>();
        for(int number=566;number<566+opening.Length;number++)
        {
            try{Scenario(number);}
            catch(Exception error){failures.Add($"#{number} {error.Message}");}
        }
        if(failures.Count>0)throw new InvalidOperationException(string.Join(" · ",failures));
        void Scenario(int number)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=New(rules,42,setup,WorldSettings.Standard with {Diplomacy=number is 568 or 575 or 580});
            var w=game.State;var n=w.Nations[0];var s=n.Seat;n.SetTreasury(200);
            var hall=w.Buildings.Values.First(t=>t.Nation==0 && t.Kind==B.TownHall);
            int V(string k)=>s.Read(k);
            void Need(bool ok,string issue){if(!ok)throw new InvalidOperationException($"Utopia #{number} · {issue}");}
            void Act(string id)
            {
                var issue=game.DecideSeat(0,id);Need(issue==null,id+" · "+issue);SeatUtopiaRules.Validate(s);
            }
            void Next(int times=1)
            {
                for(int i=0;i<times;i++){game.UtopiaDay(n);s.Acted=0;SeatUtopiaRules.Validate(s);}
            }
            string Find(string prefix)=>game.SeatOptions(0).Choices.FirstOrDefault(c=>c.Id.StartsWith(prefix,StringComparison.Ordinal) && c.Problem==null)?.Id??
                throw new InvalidOperationException($"Utopia #{number} · Missing {prefix} choice.");
            Act(opening[number-566]);
            var loaded=Load(rules,game.Save());
            Need(s.Accounts.SequenceEqual(loaded.State.Nations[0].Seat.Accounts) && loaded.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,"Opening lost on reload.");
            Next();
            var people=game.Trials(n).Where(c=>c.Id!=n.Leader!.Citizen).ToArray();
            void Pact()
            {
                Act("invite-1");Next();
                var offer=w.DiplomaticOffers.Values.Single(x=>x.Proposer==0 && x.Receiver==1);
                Need(game.AnswerTreaty(1,offer.Id,true)==null,"Treaty refused.");
            }
            var person=people.First();
            switch(number)
            {
                case 566:
                    s.Census.Begin();foreach(var p in people){p.Home=hall.Id;p.Happiness=68;s.Census.Add(p,PoliticalInterest.Industry);}
                    Act("goal-75");Next(5);Need(V("risk")==1 && V("periods")==0,"Unmet standards rewarded.");
                    Act("review");Next();Act("goal-60");Next(5);Need(V("periods")==1 && V("benefit")>0,"Revised targets missed.");break;
                case 567:
                {
                    var school=game.WorksTestSite(B.School);person.Home=hall.Id;person.Hunger=23;person.Position=school.Position;
                    Act("case-"+school.Id);Need(V("recipient")==person.Id,"The hungriest resident was not selected.");Next();
                    float before=n.Amount(R.Food);Act("meal");Next();
                    Need(n.Amount(R.Food)<before && V("gaps")==1 && V("meals")==1,"Equity meal or provider check failed.");break;
                }
                case 568:
                    Need(game.DecideSeat(0,"observe-1")!=null,"Agreement bypassed.");
                    Pact();Act("observe-1");Next(4);Need(V("accords")==1 && game.DecideSeat(0,"observe-1")!=null,"Pact credited twice.");break;
                case 569:
                    Act(Find("pair-"));Next(2);Need(V("discoveries")==0,"Invented discovery.");
                    n.Research.Completed.Add(rules.Technologies.Keys.First());Next();Need(V("discoveries")==1 && V("credits")>=10,"Award not shared.");break;
                case 570:
                {
                    var home=game.WorksTestSite(B.House);game.WorksTestSite(B.Farm,7);person.Home=home.Id;
                    game.Terrain.Deposits.Add(new(DepositKind.Forest,home.Position,4));n.Production[(int)R.Food]=5;
                    Act("district-"+home.Id);Next(4);Need(V("districts")==1 && V("benefit")>0,"Green belt failed.");break;
                }
                case 571:
                    s.Census.Begin();person.Happiness=70;s.Census.Add(person,PoliticalInterest.Industry);int standing=s.Legitimacy;
                    Act("poll-60");Next(4);Need(s.Legitimacy>standing && V("mandates")==1,"Happiness mandate missing.");
                    CheckUtopiaPledge(rules,game);
                    Act("poll-84");Next(4);Need(V("risk")==1,"Unpopular mandate passed.");break;
                case 572:
                {
                    var site=game.WorksTestSite(B.Farm);var worker=w.Citizens.Values.Single(c=>c.Workplace==site.Id);
                    person.WorkOrder=WorkerOrder.Hold;float before=person.NextAction;
                    n.Production[(int)R.Food]=10;Act("measure");Next();Act("trial");n.Production[(int)R.Food]=14;Next(4);
                    Need(V("reductions")==1 && worker.NextAction>0 && worker.Activity==Activity.Resting && person.NextAction==before,"Leave bypassed work controls.");break;
                }
                case 573:
                    Act("teach-1");Next(3);Need(V("terms")==1 && V("fresh1")>0 && V("credits")>0,"Classes missing.");
                    Next(14);Need(V("fresh1")==0,"Coverage did not expire.");break;
                case 574:
                {
                    person.Hunger=25;person.Household=person.Id;
                    float before=n.Amount(R.Food);Act(Find("help-"));Next(3);
                    Need(V("exchanges")==1 && V("meals")==1 && Math.Abs(before-n.Amount(R.Food)-rules.Meal)<.001,"Pantry duplicated food.");break;
                }
                case 575:
                    Pact();Need(game.DecideSeat(0,"publish-1")!=null,"Publication without discovery.");
                    n.Research.Completed.Add(rules.Technologies.Keys.First());Act("publish-1");Next();Act("translate");Next(2);
                    Need(V("papers")==1 && game.DecideSeat(0,"publish-1")!=null,"Study republished.");break;
                case 576:
                    game.WorksTestSite(B.School);Act(Find("artist-"));Next(3);Need(V("works")==1 && V("audience")>0,"Protected leave failed.");break;
                case 577:
                    person.BirthNation=1;person.Home=hall.Id;
                    Act("welcome-"+person.Id);Next(5);Need(V("placements")==1 && person.BirthNation==1,"Arrival lost origin or housing.");break;
                case 578:
                    n.Consumption[(int)R.Food]=5;Act("crops");Next(5);Need(V("risk")==1,"Food deficit counted as renewal.");
                    Act("review");Next();n.Production[(int)R.Food]=6;Act("crops");Next(5);Need(V("seasons")==1,"Renewable harvest missed.");break;
                case 579:
                {
                    person.Health=55;person.Fatigue=32;person.Home=hall.Id;
                    Need(game.DecideSeat(0,"meal")!=null,"A meal was released without an open case.");
                    // Assess the hunger at intake so the care plan measures the
                    // same unmet need that the later nutritional support treats.
                    person.Hunger=24;
                    Act(Find("care-"));Next();
                    Need(V("client")==person.Id,"Priority client changed.");
                    var fed=Load(rules,game.Save());
                    fed.State.Citizens[person.Id].Hunger=0;
                    Need(fed.DecideSeat(0,"meal")!=null,"Fed a client without hunger.");
                    float food=n.Amount(R.Food);
                    Act("meal");
                    Need(V("meals")==1 && Math.Abs(n.Amount(R.Food)-food+rules.Meal)<.001f &&
                        Math.Abs(person.Hunger-12)<.001f,"A serving failed to use real pantry stock.");
                    var copy=Load(rules,game.Save());
                    Need(copy.State.Nations[0].Seat.Read("meals")==1 && copy.DecideSeat(0,"meal")!=null &&
                        copy.State.Nations[0].Amount(R.Food)==n.Amount(R.Food),"The same meal was released twice.");
                    Next(2);
                    Need(V("recoveries")==1 && person.Health>55 && person.Fatigue<32,"Aid missed highest need.");break;
                }
                case 580:
                    Pact();Act(Find("pair-"));Next(2);Need(V("links")==1 && V("active")==1,"Pair failed to connect.");
                    CheckUtopiaPledge(rules,game);
                    w.Citizens[V("guest")].Health=0;Next();Need(V("active")==0,"Missing participant retained network benefits.");break;
            }
            if(number is not (571 or 580))CheckUtopiaPledge(rules,game);
            s.Set("days",80);
            try{SeatUtopiaRules.Validate(s);throw new InvalidOperationException($"Utopia #{number} allowed excessive deadlines.");}
            catch(InvalidDataException){}
        }
    }
}
