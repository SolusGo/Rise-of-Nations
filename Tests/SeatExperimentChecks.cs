namespace Sovereign.Core;

internal static class SeatExperimentChecks
{
    public static void Run(Balance rules)=>Simulation.CheckExperimentInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckExperimentInstitutions(Balance rules)
    {
        string[] actions=["archive","ground","docket","idea","convene","census","queue","appoint","chance","invert","roster","menu","design","ballot"];
        var errors=new List<Exception>();
        for(int id=737;id<=750;id++)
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
                    SeatExperimentRules.Validate(s);
                }
            }
            n.MealCoverage=1;
            foreach(var c in sim.Trials(n)){c.Happiness=88;c.Fatigue=0;c.Hunger=0;}
            Act(actions[id-737]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 737:
                    Act("craft");Dawn(4);Act("store");Dawn();
                    Verify(R("copies")==0&&R("revivals")==2&&R("technique")==2,"revival");break;
                case 738:
                    Act("deliver");Dawn();Act("swap");Dawn(6);
                    Verify(R("stages")==1&&R("delays")==1,"materials and expiry");break;
                case 739:
                    Act("delay");Dawn();Act("sign");Dawn();Act("docket");Dawn(2);
                    Verify(R("settled")==1&&R("lastMinute")==1&&R("backlog")==1,"deadline");break;
                case 740:
                    Act("show");Dawn(3);
                    Verify(R("findings")==1&&R("result") is 2 or 3,"no outcome");break;
                case 741:
                    Act("extend");Dawn();Act("replace");Dawn(2);Verify(R("minutes")==1&&R("active")==5,"committee");
                    CheckExperimentObligation(rules,sim);
                    Act("convene");sim.State.Citizens[R("chair")].Happiness=5;Dawn();
                    Verify(R("lost")==1,"no quorum loss");break;
                case 742:
                    Act("crown");Dawn(4);
                    Verify(R("ceremonies")==1&&R("care")==0&&R("court")<=R("cats"),"court");break;
                case 743:
                    Act("join2");Dawn();
                    sim.Record(HistoricalEventKind.Technology,0,0,"Early",n.Capital,"Research");
                    Verify(sim.DecideSeat(0,"serve")!=null,"queue skipped");
                    sim.Record(HistoricalEventKind.StructureCompleted,0,0,"Site",n.Capital,"Built");
                    Act("serve");Dawn();Verify(sim.DecideSeat(0,"serve")!=null,"credited old event");
                    sim.Record(HistoricalEventKind.Technology,0,0,"Next",n.Capital,"Research");Act("serve");
                    Verify(R("count")==0&&R("delivered")==2,"queue did not drain");break;
                case 744:
                    Act("work");Dawn(3);Verify(R("tours")==1&&sim.DecideSeat(0,"markets")!=null,"rest ignored");
                    Dawn(2);Act("markets");Dawn(2);Verify(R("tours")==2,"return");break;
                case 745:
                    Dawn(3);int roll=R("roll");
                    if(roll<4){Act("reroll");Dawn();Verify(R("tokens")==0&&R("throws")==2,"free reroll");}
                    else Verify(sim.DecideSeat(0,"reroll")!=null,"rerolled winning draw");
                    Act("accept");Verify(R("roll")==0,"repeat draw");break;
                case 746:
                    Act("outreach");Dawn();Act("outreach");Dawn();Act("outreach");Dawn(2);
                    Verify(R("reversals")==1&&R("outlay")==0,"reversal");break;
                case 747:
                    Verify(R("rotations")==1&&R("shift")==2,"shift did not rotate");
                    CheckExperimentObligation(rules,sim);
                    sim.State.Citizens[R("dusk")].Fatigue=72;Dawn();
                    Verify(R("due")==0&&R("active")==0,"exhaustion ignored");break;
                case 748:
                    float before=n.Amount(Resource.Food);
                    Act("supply");Dawn();Verify(R("covers")==8&&n.Amount(Resource.Food)==before-6,"phantom servings");
                    Act("expand");Dawn(4);Verify(R("tables")==0&&R("covers")==24,"closure");break;
                case 749:
                    Act("survey");Dawn(2);Verify(R("reports")==1&&R("responses")>0,"responses");
                    Act("extend");Dawn(2);Verify(R("fatigue")==0&&R("length")==2,"fatigue");break;
                case 750:
                    int seq=n.Leader!.Sequence;
                    Act("cover");Dawn();Act("method");Dawn(2);
                    Verify(n.Leader!.Sequence>seq&&R("smooth")==1&&R("votes")==1&&n.Elections?.Length>0,"election failure");break;
            }
            SeatExperimentRules.Validate(s);
            if(id is not (741 or 747))CheckExperimentObligation(rules,sim);
        }
        Console.WriteLine("Experiment · 14 decision, persistence and consequence scenarios passed.");
    }
}
