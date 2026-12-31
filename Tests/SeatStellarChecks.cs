namespace Sovereign.Core;

internal static class SeatStellarChecks
{
    public static void Run(Balance rules)=>Simulation.CheckStellarInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckStellarInstitutions(Balance rules)
    {
        string[] actions=["programme","launch","core","pulse","council","survey","manifest","plot","base","house","compute","convention","line","consortium","centre"];
        var errors=new List<Exception>();
        for(int id=626;id<=640;id++)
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
            var sim=New(rules,42,profiles,new WorldSettings(Diplomacy:id==630));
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
                    SeatStellarRules.Validate(s);
                }
            }
            foreach(var c in sim.Trials(n)){c.Happiness=85;c.Fatigue=0;}
            if(id is 626 or 627 or 638)n.Store(Resource.Iron,4,1000);
            Act(actions[id-626]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 626:Act("fit1");Dawn(7);Verify(R("service")==0,"equipment expiry");Act("visit");Dawn();Act("release");Verify(R("wearer")==0&&R("visits")==1,"voluntary release");break;
                case 627:Act("frame");Dawn();Act("fly");Dawn(7);Act("analyse");Verify(R("missions")==1&&R("stage")==0,"survey flight");break;
                case 628:Act("factory");Dawn();Act("registry");Dawn();Act("factory");Dawn();Verify(R("outage")==1 && R("tasks")>0,"processing overload");Act("recover");Verify(R("core")==3,"capacity");break;
                case 629:Act("vote1");Dawn();Act("sync");Verify(R("consensus")==1,"link");break;
                case 630:
                    Verify(sim.DecideSeat(0,"admit")!=null,"unauthorised partner");
                    var (pact,error)=sim.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
                    Verify(pact!=null&&sim.AnswerTreaty(1,pact.Id,true)==null,error??"pact");Act("admit");Dawn();Act("share");Dawn(7);Verify(R("projects")==1,"federation");break;
                case 631:Act("select");Dawn();Act("plan1");Dawn(6);Verify(R("plans")==1&&R("term")==0,"mandate");break;
                case 632:
                    float food=n.Amount(Resource.Food);Act("stock");Dawn(6);Act("relay");Verify(R("generations")==1&&n.Amount(Resource.Food)==food-6,"community provisions");break;
                case 633:
                    var farm=sim.AddBuilding(0,BuildingKind.Farm,n.Capital+new Point(14,0),1);farm.CropStock=1;Act("adapt");Dawn();Act("guard");Dawn(5);
                    Verify(farm.CropStock>1&&farm.CropStock<=rules.Buildings[BuildingKind.Farm].Crops&&R("restored")==1,"bounded restoration");break;
                case 634:
                    var school=sim.AddBuilding(0,BuildingKind.School,n.Capital+new Point(14,0),1);
                    var clerk=sim.Trials(n).First(x=>x.Workplace==0);clerk.Workplace=school.Id;sim.CountWorker(clerk);
                    Act("link");Dawn();Act("service2");sim.LeaveWorkplace(clerk);Dawn();Verify(R("missed")==1,"offline service");clerk.Workplace=school.Id;sim.CountWorker(clerk);Dawn(4);
                    Verify(R("services")==1,"control restored");break;
                case 635:Dawn();Act("works");Dawn();Act("dedicate");Verify(R("ventures")==1,"dynasty");break;
                case 636:Act("models");Dawn();Act("planning");Dawn();Act("models");Dawn();Act("planning");Dawn();Act("resolve");Verify(R("solutions")==1&&R("pool")==0,"computer allocation");break;
                case 637:Act("expand");Dawn();Act("expand");Dawn();Verify(sim.DecideSeat(0,"ratify")!=null,"excess authority");Act("reduce");Dawn();Act("ratify");Verify(R("charters")==1,"participation vote");break;
                case 638:
                    float iron=n.Amount(Resource.Iron);Act("make1");Dawn(3);Act("use");Verify(n.Amount(Resource.Iron)==iron-2&&R("batches")==1,"template debit");break;
                case 639:
                    double money=n.Treasury;Act("fund");Dawn();Act("trip1");Dawn(6);Verify(R("returns")==1&&n.Treasury==money+1,"expedition finances");break;
                case 640:Act("rule1");Dawn(6);Verify(R("regions")==1,"regional term");break;
            }
            SeatStellarRules.Validate(s);
        }
        StellarFollowup(rules);
        Console.WriteLine("Stellar · 15 decision, persistence and consequence scenarios passed.");
    }
}
