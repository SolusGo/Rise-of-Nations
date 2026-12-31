namespace Sovereign.Core;

internal static class SeatHospitalityChecks
{
    public static void Run(Balance rules)=>Simulation.CheckHospitalityInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckHospitalityInstitutions(Balance rules)
    {
        string[] actions=["kitchen","hotel","menu","garden","source","freezer","preserve","farm","contest","exchange","relief","cater"];
        var errors=new List<Exception>();
        for(int id=454;id<=465;id++)
            try{ CheckCase(id); }catch(Exception e){errors.Add(new InvalidOperationException($"#{id} {e.Message}",e));}
        if(errors.Count>0)throw new AggregateException(errors);
        void CheckCase(int id)
        {
            void Verify(bool ok,string why)
            {
                if(!ok)throw new InvalidOperationException($"{id} · {why}");
            }
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Diplomacy:id==463));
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
                    SeatHospitalityRules.Validate(s);
                }
            }
            foreach(var c in sim.Trials(n)){c.Happiness=86;c.Fatigue=0;if(id==464)c.Wealth=1;}
            Act(actions[id-454]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 454:case 464:
                    float pantry=n.Amount(Resource.Food);Act("pot");Dawn();Act("serve");
                    Verify(n.Amount(Resource.Food)==pantry-2 && R("portions")==1 && R(id==454?"servings":"recipients")==1,"soup stocks");
                    Dawn(4);Verify(R("portions")==0 && R("waste")==1,"spoilage");
                    Act("pot");Dawn();Act(id==454?"supper":"outreach");Verify(id==454?R("servings")==3:R("rounds")==1,"separate distribution modes");break;
                case 455:Act("book");Dawn();Act("dinner");Dawn(2);Verify(R("stays")==1&&R("meals")==0,"stay");break;
                case 456:Act("landing");Dawn();Act("plate");Dawn();Act("landing");Dawn(8);Verify(R("catch")==0&&R("plates")==1&&R("stress")>0,"lost landing");break;
                case 457:
                    for(int j=0;j<3;j++){Act("course"+j);Dawn();}
                    Act("serve");Verify(R("diet")==0&&R("menus")==1,"diet balance");break;
                case 458:Act("temper");Dawn();Act("finish");Dawn();Act("box");Dawn(8);Verify(R("beans")==0&&R("premium")==1,"supplier expiry");break;
                case 459:
                    Act("churn");Dawn();Act("scoop");Dawn(6);Verify(R("scoops")==2&&R("loss")==1&&R("stress")==6,"melted serving");Act("cool");Verify(R("stress")==0,"cold repair");break;
                case 460:Act("contract12");Dawn(12);Verify(R("stress")==6,"unfilled order");Act("settle");Dawn();Act("jar");Dawn();Act("contract6");Dawn(6);Verify(R("deliveries")==1&&R("jars")==0,"preservation");break;
                case 461:
                    var farm=sim.AddBuilding(0,BuildingKind.Farm,n.Capital+new Point(14,0),1);
                    var farmer=sim.Trials(n).First();sim.LeaveWorkplace(farmer);farmer.Workplace=farm.Id;sim.CountWorker(farmer);
                    Act("field");Dawn();Verify(sim.DecideSeat(0,"table")!=null,"inactive production");
                    n.Production[(int)Resource.Food]=5;Dawn();Act("table");Verify(R("harvests")==1,"harvest");break;
                case 462:Act("dish1");Dawn();Act("dish2");Dawn();Act("judge");Verify(R("contests")==1&&R("variety")==1&&R("winner")>0,"cook-off");break;
                case 463:
                    Verify(sim.DecideSeat(0,"invite")!=null,"missing pact");
                    var (pact,error)=sim.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
                    Verify(pact!=null&&sim.AnswerTreaty(1,pact.Id,true)==null,error??"pact");
                    Act("invite");Dawn();Act("service");Verify(R("cuisines")==1,"exchange service");break;
                case 465:
                    Act("event1");Dawn();Act("tray");Dawn();Act("tray");Dawn();Verify(R("contracts")==1,"civic contract");
                    Verify(sim.DecideSeat(0,"event2")!=null,"no barracks");Act("event3");Dawn(5);Verify(R("stress")==6,"failed dinner");break;
            }
            SeatHospitalityRules.Validate(s);
        }
        HospitalityFollowup(rules);
        Console.WriteLine("Hospitality · 12 decision, persistence and consequence scenarios passed.");
    }
}
