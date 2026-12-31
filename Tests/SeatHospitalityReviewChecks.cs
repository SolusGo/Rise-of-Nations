using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void HospitalityFollowup(Balance rules)
    {
        ServicePair(rules,454,"kitchen",g=>{
            g.Next();float food=g.N.Amount(R.Food);g.Act("cohost");
            g.Need(g.R("fund")==2&&g.N.Amount(R.Food)==food-2&&g.Sim.State.Citizens[g.R("lastCook")].Fatigue==14,"Volunteer costs missing.");
            g.Next();g.Act("supper");g.Need(g.R("servings")==2,"Shared table not served.");
        });
        ServicePair(rules,455,"hotel",g=>{
            g.Next();g.Act("book");int due=g.R("due");g.Next();g.Act("breakfast");
            g.Need(g.R("due")==due+2&&g.R("nights")==0,"Breakfast credited a night.");
            g.Next();g.Act("dinner");var guest=g.Sim.State.Citizens[g.R("guest")];guest.Position=g.N.Capital+new Point(65,0);g.Next();
            g.Need(g.R("meals")==2&&g.R("nights")==0,"Distant guest ate dinner.");
            guest.Position=g.Sim.State.Buildings[g.R("house")].Position;g.Next(2);g.Need(g.R("stays")==1,"Guest could not resume the stay.");
        });
        ServicePair(rules,456,"menu",g=>{
            g.Next();g.Act("landing");int date=g.R("fresh");g.Next();g.Act("smoke");g.Next(date-g.Sim.Day+1);
            g.Need(g.N.Amount(R.Wood)==98&&g.R("fresh")>date&&g.R("catch")==1,"Curing failed.");
            g.Act("plate");g.Need(g.R("shell")==1&&g.R("fish")==0,"Summer changed the recorded landing.");
        });
        ServicePair(rules,457,"garden",g=>{
            float stock=g.N.Amount(R.Food);g.Next();g.Act("pulse");g.Next();
            g.Need(g.R("diet")==2&&g.N.Amount(R.Food)==stock-2&&g.Sim.DecideSeat(0,"course1")!=null,"Substitute duplicated protein.");
            g.Act("course0");g.Next();g.Act("course2");g.Next();g.Act("serve");g.Need(g.R("menus")==1,"Alternate menu failed.");
        });
        ServicePair(rules,458,"source",g=>{
            var buyer=g.Sim.Trials(g.N).First(c=>MandateCivilian(c));buyer.Wealth=100;
            g.Next();g.Act("temper");g.Next();g.Act("finish");g.Next();var gold=g.N.Treasury;g.Act("privateSale");
            g.Need(g.R("orders")==1&&g.R("premium")==0&&g.N.Treasury==gold+3&&buyer.Wealth==97,"Private sale double counted or missed transfer.");
        });
        ServicePair(rules,459,"freezer",g=>{
            g.Next();g.Act("churn");g.Next();var person=g.Sim.Trials(g.N).First(c=>MandateCivilian(c));person.Fatigue=40;g.Act("sample");
            g.Need(g.R("stock")==2&&g.R("scoops")==0&&person.Fatigue==28,"Free serving earned sales.");
            g.Next();g.Act("scoop");g.Need(g.R("stock")==0&&g.R("scoops")==2,"Sold a fourth portion.");
        });
        ServicePair(rules,460,"preserve",g=>{
            g.Next();g.Act("jar");g.Next();g.Act("contract12");g.Next();
            foreach(var c in g.Sim.Trials(g.N))c.Hunger=15;
            g.Act("draw");g.Next(12);
            g.Need(g.R("emergency")==2&&g.R("jars")==0&&g.R("deliveries")==0&&g.R("stress")==0,"Cancelled order paid again.");
        });
        ServicePair(rules,461,"farm",g=>{
            var farm=g.Sim.HealthTestSite(B.Farm);
            var person=g.Sim.Trials(g.N).First(c=>c.Workplace==farm.Id);person.Happiness=85;person.Hunger=0;person.Fatigue=10;
            g.Next();g.Act("field");int due=g.R("due");g.Next();g.Act("glean");
            g.Need(g.R("ripe")==0&&g.R("due")==due+3,"Breakfast generated a harvest.");
            g.Output(4);g.Next();g.Sim.LeaveWorkplace(person);
            g.Need(g.Sim.DecideSeat(0,"table")!=null,"Unstaffed farm completed the supper.");
            person.Workplace=farm.Id;g.Sim.CountWorker(person);g.Act("table");
        });
        ServicePair(rules,462,"contest",g=>{
            g.Next();g.Act("dish1");g.Next();g.Act("dish2");g.Next();g.Act("juror");
            var a=g.Sim.State.Citizens[g.R("first")];var z=g.Sim.State.Citizens[g.R("second")];a.Experience=z.Experience;
            int expected=g.R("favourite")==1?a.Id:z.Id;g.Next();g.Act("judge");
            g.Need(g.R("heard")==1&&g.R("winner")==expected,"Juror preference omitted.");
        });
        ServicePair(rules,463,"exchange",g=>{
            var (pact,error)=g.Sim.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
            g.Need(pact!=null&&g.Sim.AnswerTreaty(1,pact.Id,true)==null,error??"No culinary partnership.");
            g.Next();g.Act("invite");int expiry=g.R("due");g.Next();g.Act("seminar");
            g.Need(g.R("due")==expiry-1&&g.R("study")>0&&g.R("cuisines")==0,"Lesson bypassed menu.");
            g.Next();g.Act("service");g.Need(g.R("cuisines")==1,"Menu failed after study.");
        });
        ServicePair(rules,464,"relief",g=>{
            g.Next();g.Act("pot");g.Next();
            foreach(var resident in g.Sim.Trials(g.N))resident.Hunger=15;
            g.Act("neighbours");
            g.Need(g.R("recipients")==2&&g.R("portions")==0&&g.R("fund")==0,"Household relief did not balance.");
        });
        ServicePair(rules,465,"cater",g=>{
            g.Next();g.Act("event1");g.Next();float stock=g.N.Amount(R.Food);g.Act("double");
            g.Need(g.N.Amount(R.Food)==stock-2&&g.R("trays")==2&&g.R("contracts")==0,"Double shift bypassed inputs or date.");
            g.Deadline();g.Need(g.R("contracts")==1,"Accelerated catering failed.");
            var barracks=g.Build(B.Barracks);g.Act("event2");g.Next();g.Act("double");g.Next();g.Act("tray");barracks.Health=0;
            g.Deadline();g.Need(g.R("contracts")==1&&g.R("stress")>=6,"Lost military venue credited dinner.");
        });
        InstituteAges(rules,454,465);
    }
}
