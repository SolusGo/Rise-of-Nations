using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckCommunityCases(Balance rules)
    {
        RuralTrial Copy(RuralTrial g)=>new(Load(rules,g.Sim.Save()));
        void Ranger()
        {
            var g=ProvinceTrial(rules,46);var site=g.Sim.WorksTestSite(B.LumberCamp);
            var p=g.Sim.Trials(g.N).Single(x=>x.Workplace==site.Id);p.Happiness=80;
            ProvincePlay(g,"reserve");double cash=g.N.Treasury;float wealth=p.Wealth;
            g.Act("ranger");g.Need(g.R("compensation")==p.Id&&p.Wealth==wealth+3&&cash-g.N.Treasury==3,"Unpaid compensation.");
            g=Copy(g);g.Next();ProvinceReject(g,"ranger");ProvinceInvalid(g,"rangers",0);
        }
        void Beds()
        {
            var g=ProvinceTrial(rules,47);var p=g.Sim.Trials(g.N).First();p.Wealth=0;p.Home=0;
            var home=g.Build(B.House,5,3);ProvincePlay(g,"social2","bond");
            int fund=g.R("fund");g.Act("place");
            g.Need(g.R("tenant")==p.Id&&p.Home!=0&&g.R("fund")==fund-1&&g.Sim.Residents(p.Home)>0,"Shelter did not reach the applicant.");
            g=Copy(g);ProvinceInvalid(g,"residence",0);
        }
        void Workers()
        {
            var g=ProvinceTrial(rules,48);var site=g.Sim.WorksTestSite(B.Farm);
            var extra=g.Sim.AddCitizen(0,site.Position,29);extra.Workplace=site.Id;extra.Activity=Activity.Working;
            foreach(var p in g.Sim.State.Citizens.Values.Where(c=>c.Workplace==site.Id))p.Happiness=85;
            g.Sim.RefreshAssignments();g.Sim.RefreshPeople();
            ProvincePlay(g,"organise","works"+site.Id,"distribution");
            int end=g.R("renewal");var rep=g.Sim.State.Citizens[g.R("delegate")];rep.Fatigue=30;
            g.Act("relieve");g.Need(g.R("delegate")!=rep.Id&&rep.Fatigue==18&&g.R("renewal")==end,"Relief started a new term.");
            g=Copy(g);g.Next();ProvinceReject(g,"distribution");ProvinceInvalid(g,"reliefTerm",2);
        }
        void Surgeon()
        {
            var g=ProvinceTrial(rules,49);var w=g.Sim.State;
            var ship=new Vessel{Id=w.NextId++,Nation=0,Kind=VesselKind.Warship,Position=g.N.Capital,Health=200};
            w.Vessels.Add(ship.Id,ship);
            var crew=Enumerable.Range(0,rules.Vessels[ship.Kind].Crew).Select(_=>g.Sim.AddCitizen(0,g.N.Capital,30)).ToArray();
            foreach(var p in crew){p.Embarked=ship.Id;p.Happiness=90;}
            ship.Crew=crew.Select(p=>p.Id).ToArray();g.Sim.RefreshPeople();
            ProvincePlay(g,"purse","articles"+ship.Id+"-1");ProvinceReject(g,"surgeon");
            crew[0].Health=64;g.Act("surgeon");g.Need(crew[0].Health==72&&g.R("purse")==10&&g.R("surgery")==2,"Prize fund debit mismatch.");
            ProvinceInvalid(g,"surgery",1);
        }
        void Frontier()
        {
            var g=ProvinceTrial(rules,50);var site=g.Sim.WorksTestSite(B.Farm);
            var town=g.Sim.AddSettlement(0,site.Position,site.Id,"Mills");site.Settlement=town.Id;town.Loyalty=55;
            var p=g.Sim.Trials(g.N).Single(x=>x.Workplace==site.Id);p.Happiness=90;float cash=p.Wealth;
            ProvincePlay(g,"front"+town.Id,"grant");g.Act("homestead");
            g.Need(g.R("grants")==0&&g.R("seats")==0&&town.Loyalty==61&&p.Wealth==cash+3,"Grant created a fictitious constituency.");
            ProvinceInvalid(g,"settler",0);
        }
        void Return()
        {
            var g=ProvinceTrial(rules,51);ProvincePlay(g,"relay");g.First("remote");g.Next();
            double cash=g.N.Treasury;g.Act("prepay");g.Need(cash-g.N.Treasury==1,"No network prepayment.");
            g=Copy(g);g.N.SetTreasury(0);g.Next();g.Need(g.R("prepaid")==0&&g.R("settled")==1&&g.R("relay")==1,"Prepayment ignored.");
            ProvinceInvalid(g,"prepaid",6);g.Next(3);g.Need(g.R("passed")==1,"Paid poll failed.");g.Next();
            g.Need(g.R("relay")==0&&g.R("outages")==1,"The next fee was also waived.");
        }
        void Extension()
        {
            var g=ProvinceTrial(rules,52);var p=g.Sim.RepublicVolunteers(g.N).First();p.Wealth=0;
            ProvincePlay(g,"petition11","gather");int end=g.R("deadline"),signed=g.R("signatures");
            g.Act("extend");g.Need(g.R("deadline")==end+2&&g.R("signatures")==signed&&p.Fatigue==6,"Extension fabricated signatures or missed carrying costs.");
            g=Copy(g);g.Next();ProvinceReject(g,"extend");ProvinceInvalid(g,"extensions",0);
            g.Next(end+2-g.Sim.Day);g.Need(g.R("bill")==11,"Petition closed one day early.");g.Next();g.Need(g.R("lapsed")==1,"Overdue petition stayed open.");
        }
        void Circuit()
        {
            var g=ProvinceTrial(rules,53);var home=g.Sim.WorksTestSite(B.House);var town=g.Sim.AddSettlement(0,home.Position,home.Id,"Market cross");
            town.Loyalty=50;g.Act("meeting");g.Next(2);g.Act("meeting");g.Next();g=Copy(g);
            int before=g.R("accord");g.Act("reciprocity");g.Need(g.R("accord")==before-2&&g.Sim.State.Settlements[town.Id].Loyalty==55,"Host transfer failed.");
            g.Next();ProvinceReject(g,"reciprocity");ProvinceInvalid(g,"exchangeAt",2);
        }
        void Grievance()
        {
            var g=ProvinceTrial(rules,54);var p=g.Sim.Trials(g.N).First();p.Happiness=32;p.Hunger=24;g.N.Ministry.Approval=40;
            g.N.Stock[(int)R.Food]=50;g.Next();g.Act("relief");g.Need(g.R("heard")==0&&g.R("critic")==p.Id&&p.Hunger==12,"Relief silenced a petitioner.");
            g=Copy(g);g.Next();g.Need(g.R("signers")>0,"Continuing dissent was erased.");ProvinceInvalid(g,"critic",0);
        }
        void Broker()
        {
            var g=ProvinceTrial(rules,55);var reps=g.Sim.Trials(g.N).ToArray();
            void Prepare()
            {
                g.S.Census.Begin();g.S.Census.Add(reps[0],PoliticalInterest.Labour);g.S.Census.Add(reps[1],PoliticalInterest.Commerce);
            }
            Prepare();ProvincePlay(g,"pact1","largest","largest");g.Act("arbitrate");
            g.Need(g.R("balance")==0&&g.R("right")==0&&g.R("left")==2,"Mediation fabricated a partner concession.");
            ProvinceInvalid(g,"mediator",0);g.Next(3);g.Need(g.R("collapses")==1&&g.R("accords")==0,"Unfulfilled agreement survived.");
        }
        RunProvinceCases([("046 Compensation",Ranger),("047 Housing",Beds),("048 Relief",Workers),("049 Surgeon",Surgeon),
            ("050 Homestead",Frontier),("051 Relay",Return),("052 Signatures",Extension),("053 Rotation",Circuit),("054 Dissent",Grievance),("055 Arbitration",Broker)]);
    }
}
