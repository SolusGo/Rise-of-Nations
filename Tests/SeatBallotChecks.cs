using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckBallotCases(Balance rules)
    {
        RuralTrial Copy(RuralTrial g)=>new(Load(rules,g.Sim.Save()));
        void Presidency()
        {
            var g=ProvinceTrial(rules,36);g.Act("campaign");g.Next(2);
            ProvinceReject(g,"commute");g.Next(2);g=Copy(g);double cash=g.N.Treasury;
            g.Act("commute");var p=g.Sim.State.Citizens[g.R("compensated")];
            g.Need(g.R("levy")==0&&g.R("mandate")==1&&g.R("vetoed")==0&&cash-g.N.Treasury==4&&p.Wealth==44,"Commutation did not settle the active levy.");
            ProvinceInvalid(g,"compensated",0);
        }
        void Premier()
        {
            var g=ProvinceTrial(rules,37);ProvincePlay(g,"appoint","executive");
            ProvinceReject(g,"resign");g.Next();int prior=g.R("premier");g=Copy(g);
            ProvincePlay(g,"resign","appoint");
            g.Need(g.R("premier")!=prior&&g.R("rift")==0&&g.R("retired")==prior,"Resignation did not replace the premier.");ProvinceInvalid(g,"retired",0);
        }
        void Observer()
        {
            var g=ProvinceTrial(rules,38);ProvincePlay(g,"elect","canvass");
            g.Act("observe");g=Copy(g);int id=g.R("observer");int district=g.R("canvassed");
            ProvinceInvalid(g,"organiser",id);
            var left=Copy(g);left.Sim.State.Citizens[id].Health=0;left.Next();g.Next();
            g.Need(g.R("certified")==1&&g.R("certifier")==id&&g.Sim.State.Settlements[district].Loyalty==75&&left.R("certified")==0,"Certification ignored the observer.");
        }
        void Budget()
        {
            var g=ProvinceTrial(rules,39);ProvincePlay(g,"invite","rally1");g.Next();g=Copy(g);
            var person=g.Sim.State.Citizens[g.R("sponsor1")];person.Wealth=12;ProvinceReject(g,"match");
            person.Wealth=13;double cash=g.N.Treasury;g.Act("match");
            g.Need(g.R("programme")==1&&g.R("matched")==3&&cash-g.N.Treasury==7&&person.Wealth==10,"Funding source mismatch.");
            ProvinceInvalid(g,"matched",1);g.Next();ProvinceReject(g,"fund");
        }
        void Proxies()
        {
            var g=ProvinceTrial(rules,40);ProvincePlay(g,"register","civil","security");g=Copy(g);
            int end=g.R("untilcivil"),proxy=g.R("civil");g.Act("sever-security");
            g.Need(g.R("security")==0&&g.R("control")==0&&g.R("civil")==proxy&&g.R("untilcivil")==end,"Recall altered the retained mandate.");
            g.Next(end-g.Sim.Day);g.Need(g.R("civil")==0,"Retained mandate became permanent.");ProvinceInvalid(g,"recalled",0);
        }
        void Pact()
        {
            var g=ProvinceTrial(rules,41);var reps=g.Sim.RepublicVolunteers(g.N).Take(2).ToArray();reps[0].Wealth=1;
            g.S.Census.Begin();
            foreach(var p in reps){var interest=g.Sim.Interest(p);g.S.Census.Add(p,interest);g.S.Relations[(int)interest]=0;}
            ProvincePlay(g,"table");g=Copy(g);ProvinceReject(g,"accept");g.Act("exchange");
            g.Need(g.R("objections")==0&&g.R("exchanges")==1&&g.Sim.State.Citizens[g.R("broker")].Happiness==70,"Compromise ignored a participating bloc.");
            ProvinceInvalid(g,"broker",g.R("counterpart"));g.Next();g.Act("accept");
        }
        void Panel()
        {
            var g=ProvinceTrial(rules,42);ProvincePlay(g,"panel");ProvinceReject(g,"substitute");g=Copy(g);
            for(int i=0;i<2;i++)g.Sim.State.Citizens[g.R("juror"+i)].Health=0;
            g.Act("substitute");g.Need(g.R("juror0")==g.R("alternate"),"Juror failed to take the vacancy.");
            g.Next(2);g.Need(g.R("report")!=0&&g.R("quorum")==1,"Quorum not restored.");ProvinceInvalid(g,"alternate",0);
        }
        void Councils()
        {
            var g=ProvinceTrial(rules,43);ProvincePlay(g,"local","region");g=Copy(g);
            int id=g.R("delegate");var t=g.Sim.State.Settlements[g.R("town")];double before=g.N.Treasury;
            g.Act("remit");g.Need(g.R("motions")==0&&g.R("tier")==0&&before-g.N.Treasury==3&&
                g.Sim.State.Citizens[id].Wealth==43&&t.Loyalty==81,"Local award and national votes overlapped.");
            ProvinceInvalid(g,"remitted",0);g.Next();ProvinceReject(g,"national");
        }
        void Bill()
        {
            var g=ProvinceTrial(rules,44);ProvincePlay(g,"conference","people");g=Copy(g);
            int end=g.R("deadline");ProvincePlay(g,"recommit");g.Need(g.R("people")==0&&g.R("deadline")==end,"Reading or deadline retained incorrectly.");
            ProvinceReject(g,"ratify");ProvincePlay(g,"people","land");g.Act("ratify");
            g.Need(g.R("freight")==5&&g.R("acts")==1,"Second readings did not restore full transport terms.");ProvinceInvalid(g,"reopened",0);
        }
        void Article()
        {
            var g=ProvinceTrial(rules,45);g.S.Legitimacy=90;g.S.Trust=90;g.N.MealCoverage=.5f;
            ProvincePlay(g,"convention","meals");g=Copy(g);var hungry=g.Sim.Trials(g.N).First();hungry.Hunger=25;
            g.N.Stock[(int)R.Food]=0;ProvinceReject(g,"enforce");g.N.Stock[(int)R.Food]=50;g.Act("enforce");
            g.Need(g.R("claims")==1&&g.R("beneficiary")==hungry.Id&&g.R("breach")==1&&hungry.Hunger==13,"Individual relief overrode national compliance.");
            ProvinceInvalid(g,"beneficiary",0);g.N.MealCoverage=1;g.Next();ProvinceReject(g,"enforce");
        }
        RunProvinceCases([("036 Levy",Presidency),("037 Resignation",Premier),("038 Observer",Observer),("039 Contribution",Budget),
            ("040 Proxy",Proxies),("041 Compact",Pact),("042 Alternate",Panel),("043 Remittal",Councils),("044 Readings",Bill),("045 Claims",Article)]);
    }
}
