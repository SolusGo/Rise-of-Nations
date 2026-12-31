namespace Sovereign.Core;

internal static class SeatDystopiaChecks
{
    public static void Run(Balance rules)=>Simulation.CheckDystopiaInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckDystopiaInstitutions(Balance rules)
    {
        string[] actions=["departments","desk","tower","model","cards","plan","order","poll","roster","rank","foundation","market","credit","intake","plan"];
        var errors=new List<Exception>();
        for(int id=581;id<=595;id++)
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
            var sim=New(rules,42,profiles,new WorldSettings());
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
                    SeatDystopiaRules.Validate(s);
                }
            }
            foreach(var c in sim.Trials(n)){c.Happiness=76;c.Fatigue=0;c.Wealth=6;if(id==590)c.LastTrade="Farmer";}
            if(id==595)n.Store(Resource.Iron,4,1000);
            Act(actions[id-581]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 581:Act("industry");Dawn();Act("civic");Dawn();Act("industry");Dawn();Act("budget");Verify(R("joint")==1&&R("term")==5,"joint budget");Dawn(5);Verify(R("term")==0,"term");break;
                case 582:Act("process");Dawn();Act("clerk");Dawn();Act("simplify");Verify(R("cleared")>0&&R("forms")==0,"forms");break;
                case 583:sim.AddBuilding(0,BuildingKind.House,n.Capital+new Point(12,0),1);Act("invest");Dawn();Act("share");Verify(R("projects")==R("supported"),"housing support");break;
                case 584:n.Production[(int)Resource.Food]=5;n.Production[(int)Resource.Wood]=2;Act("forecast2");Dawn(3);Verify(R("hits")==1&&R("policy")==0,"forecast");break;
                case 585:Act("stamp");Dawn(3);Verify(sim.DecideSeat(0,"redeem")!=null,"expired ration");Act("stamp");Dawn();float food=n.Amount(Resource.Food);Act("redeem");Verify(R("redemptions")==1&&n.Amount(Resource.Food)<food,"stock");break;
                case 586:sim.AddBuilding(0,BuildingKind.House,n.Capital+new Point(12,0),1);Act("block");Dawn();Act("park");Verify(R("parks")==2,"courtyard");break;
                case 587:Dawn();Act("renew");Dawn();Act("ease");Dawn();Act("order");Dawn(4);Verify(R("terms")==1&&R("duration")==0,"emergency terms");break;
                case 588:Act("publish2");Dawn();Act("audit");Verify(R("errors")==1&&R("audits")==1,"reported happiness");break;
                case 589:Act("shift1");Dawn(3);Verify(R("resistance")==3,"schedule resistance");Act("shift0");Dawn(3);Verify(R("resistance")==0&&R("shifts")==2,"recovery");break;
                case 590:Act("review");Dawn(5);Verify(sim.DecideSeat(0,"promote")!=null,"expired review");Act("review");Dawn();Act("promote");Verify(R("promotions")==1,"privilege");break;
                case 591:sim.AddBuilding(0,BuildingKind.House,n.Capital+new Point(12,0),1);Act("site");Dawn();Act("tier");Dawn(3);Act("repair");Verify(R("tiers")==1&&R("debt")==0,"tower");break;
                case 592:Act("sell");Dawn();Act("sell");Dawn();Act("reset");Verify(R("sales")==2&&R("need")==2,"market demand");break;
                case 593:Act("lend");Dawn(3);Act("restructure");Dawn();double before=n.Treasury;int loan=R("principal");
                    Verify(sim.DecideSeat(0,"repay")==null&&n.Treasury==before+loan&&R("settlements")==1,"household repayment");break;
                case 594:Act("appeal");Dawn(5);Act("review");Verify(R("delay")==0&&R("exceptions")==1,"appeal");break;
                case 595:
                    Verify(sim.DecideSeat(0,"step2")!=null,"out of order");Dawn(3);Verify(R("failures")==1,"deadline");
                    Act("plan");Dawn();Act("step1");Dawn();Act("step2");Dawn();Act("step3");Verify(R("plans")==1&&R("failures")==0,"recovery");break;
            }
            SeatDystopiaRules.Validate(s);
            CheckDystopiaPledge(rules,sim);
        }
        Console.WriteLine("Dystopia · 15 decision, persistence and consequence scenarios passed.");
    }
}
