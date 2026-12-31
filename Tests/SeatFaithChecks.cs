namespace Sovereign.Core;

internal static class SeatFaithChecks
{
    public static void Run(Balance rules)=>Simulation.CheckFaithInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckFaithInstitutions(Balance rules)
    {
        string[] actions=["foundation","retreat","bench","claim2","assembly","bread","vault","kitchen","provisions","rally","cache","observe","reserve","memorial","forum"];
        for(int id=151;id<=165;id++)
        {
            void Verify(bool ok,string why)
            {
                if(!ok)throw new InvalidOperationException($"{id} · {why}");
            }
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Food:id==163?new FoodSettings():null));
            var n=sim.State.Nations[0];var s=n.Seat;
            n.SetTreasury(300);
            int R(string key)=>s.Read(key);
            void Act(string act)
            {
                var pick=sim.SeatOptions(0).Choices.Single(x=>x.Id==act);
                double before=n.Treasury;
                string? problem=sim.DecideSeat(0,act);
                Verify(problem==null && n.Treasury==before-pick.Gold,$"{act} · {problem}");
                Verify(sim.DecideSeat(0,act)!=null && n.Treasury==before-pick.Gold,"repeat allowed");
            }
            void Dawn(int days=1)
            {
                while(days-->0)
                {
                    sim.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                    sim.InstitutionDay(n);
                    SeatFaithRules.Validate(s);
                }
            }
            int index=0;
            foreach(var c in sim.Trials(n))
            {
                c.Happiness=90;
                if(id is 155 or 165)c.Belief=(Belief)(index++%4);
            }
            Act(actions[id-151]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 151:
                    Act("stone");Dawn();Verify(R("work")>0 && R("stone")==3 && R("fund")==3,"stone and patronage");
                    sim.State.Buildings[R("site")].Health=0;Dawn();Verify(R("neglect")==1 && R("stone")==3,"abandoned site");break;
                case 152:
                    Act("quiet");Dawn(8);Verify(R("insights")==3,"silent retreat");Act("study");
                    Verify(R("tradition")==1 && R("insights")==1,"insight accounting");break;
                case 153:
                    Act("election");Dawn();
                    int code=SeatLaw.Book.First(x=>!x.Value.Reform).Key;
                    int old=sim.PredictAct(0,code).Threshold;
                    Act("assent");Verify(R("accord")==1 && sim.PredictAct(0,code).Threshold==old-5,"joint assent");
                    Dawn(11);Verify(sim.PredictAct(0,code).Threshold==old,"expired assent");break;
                case 154:
                    Dawn(7);Verify(R("doubt")==2,"missed forecast");Act("apology");Verify(R("doubt")==0,"apology");break;
                case 155:
                    Verify(R("consent")==R("invited") && R("invited")>0,"sitting");Act("assent");Verify(R("accords")==1,"ratification");break;
                case 156:
                    n.MealCoverage=.1f;Dawn();Verify(R("breach")==1 && R("oath")==0,"broken promise");
                    Act("repay");Verify(R("breach")==0,"restitution");break;
                case 157:
                    var host=sim.State.Buildings[R("vault")];float hp=host.Health;
                    host.Health=1;Dawn(4);Verify(R("atRisk")==1,"vault damage");
                    host.Health=hp;Act("rescue");Verify(R("rescued")==1 && R("atRisk")==0,"return artefacts");break;
                case 158:
                    Act("rota");var cook=sim.State.Citizens[R("cook")];cook.Happiness=1;Dawn();
                    Verify(R("shift")==0 && R("meals")==0,"volunteer withdrawal");break;
                case 159:
                    Act("depart");Dawn();Verify(R("visits")==1 && R("packs")==3,"itinerary");break;
                case 160:
                    Verify(R("figure")==n.Leader?.Citizen && R("fatigue")>0,"rally");
                    Act("rest");Verify(R("fatigue")==0,"appearance fatigue");break;
                case 161:
                    Act("alarm");n.MealCoverage=.1f;Dawn(2);Verify(R("response")==6 && R("kits")==0,"consume kits");
                    Act("alarm");Dawn(2);Verify(R("panic")==1,"unprepared emergency");break;
                case 162:
                    Act("appoint");Dawn(R("festival")-sim.Day);Act("gather");Verify(R("held")==1,"booked observance");break;
                case 163:
                    var wildlife=new WildGroup{Position=n.Capital,Count=9};
                    Verify(sim.WildAllowance(0,wildlife)==0,"sanctuary");
                    Dawn(12);Verify(R("harm")>0 && R("seasons")>0,"seasonal duty");Act("lift");
                    Verify(sim.WildAllowance(0,wildlife)==9,"release sanctuary");break;
                case 164:
                    Act("keeper");Dawn(6);Verify(R("observances")==1 && R("record")!=R("caretaker"),"memorial attendance");break;
                case 165:
                    Act("clinic");Dawn();Verify(R("sharedDays")==1,"joint fund");
                    sim.State.Citizens[R("a")].Happiness=1;Dawn();Verify(R("institution")==0 && R("disputes")==1,"joint consent");break;
            }
            SeatFaithRules.Validate(s);
        }
        CheckFaithServices(rules,151);
        Console.WriteLine("Faith · 15 decision, persistence and consequence scenarios passed.");
    }
}
