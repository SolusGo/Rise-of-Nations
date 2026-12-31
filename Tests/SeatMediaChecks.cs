namespace Sovereign.Core;

internal static class SeatMediaChecks
{
    public static void Run(Balance rules)=>Simulation.CheckMediaInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckMediaInstitutions(Balance rules)
    {
        string[] actions=["press","schedule","charter","licence","desk","film","agency","forum","host","paper","rights","class","local","office","chronicle"];
        var errors=new List<Exception>();
        for(int id=426;id<=440;id++)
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
            var sim=New(rules,42,profiles,new WorldSettings(Diplomacy:id==432));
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
                    SeatMediaRules.Validate(s);
                }
            }
            foreach(var c in sim.Trials(n)){c.Happiness=86;c.Fatigue=0;}
            foreach(string cause in new[]{"Case opened","Council report"})
                sim.Record(HistoricalEventKind.Fiscal,0,n.Leader!.Citizen,"Budget inquiry",n.Capital,cause);
            sim.Record(HistoricalEventKind.Technology,0,n.Leader!.Citizen,"Workshop tools",n.Capital,"Research");
            Act(actions[id-426]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 426:Act("lead");Dawn();Act("check");Dawn();Act("issue");Verify(R("verified")==1 && R("issues")==1,"newspaper proof");Dawn();Verify(sim.DecideSeat(0,"lead")!=null,"duplicate lead");break;
                case 427:
                    var creator=sim.Trials(n).Where(ScienceWilling).OrderByDescending(c=>c.Happiness).First();var wealth=creator.Wealth;
                    Act("sign");Dawn();Act("show2");Verify(creator.Wealth==wealth+3&&R("streams")==1&&R("booked")==2,"creator payment");Dawn(9);Verify(R("creator")==0,"contract expired");break;
                case 428:Act("arts");Dawn();Act("news");Verify(R("balanced")==1&&R("hours")==0,"public schedule");Dawn();Verify(R("hours")==4,"new cycle");break;
                case 429:Act("mast");Dawn();Act("relay");Dawn();Verify(R("tower")>0 && R("regions")>0,"transmitter did not reach hometown");break;
                case 430:Act("case");Dawn();Act("verify");Dawn();Act("findings");Verify(R("confirmed")==1,"unverified inquiry");break;
                case 431:Act("shoot");Dawn();Verify(sim.DecideSeat(0,"screen")!=null,"unedited film");Dawn(5);Act("screen");Verify(R("films")==1,"film record");break;
                case 432:
                    Verify(sim.DecideSeat(0,"offer")!=null,"unlicensed offer");
                    var (pact,error)=sim.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
                    Verify(pact!=null&&sim.AnswerTreaty(1,pact.Id,true)==null,error??"pact");
                    var other=sim.State.Nations[1];other.SetTreasury(80);sim.Attitude(1,0).Trust=10;
                    Act("offer");Dawn();Verify(R("declined")==1&&sim.DecideSeat(0,"sell")!=null,"buyer declined");
                    sim.Attitude(1,0).Trust=86;Act("offer");Dawn();var gold=n.Treasury;
                    Verify(sim.DecideSeat(0,"sell")==null&&n.Treasury==gold+3&&other.Treasury==77&&R("sales")==1,"licensed sale");break;
                case 433:Act("thread2");Dawn(3);Verify(R("locked")==1,"thread not locked");Act("moderate");Dawn();Act("thread1");Dawn(3);Verify(R("debates")==1,"discussion recovery");break;
                case 434:Act("interview2");Dawn(2);Act("air");Dawn();Act("interview1");Dawn(2);Act("air");Verify(R("episodes")==2,"guest rotation");break;
                case 435:Act("sponsor");Dawn();Act("print");Dawn();Act("print");Dawn();Act("print");Verify(R("free")==1 && R("control")==0,"sponsor obligations");break;
                case 436:Act("contract");Dawn();Act("cover");Dawn(6);Verify(R("events")==1&&R("rights")==0&&sim.DecideSeat(0,"contract")!=null,"broadcast rights");break;
                case 437:Act("route");Dawn();Act("teach");Verify(R("lessons")==1 && R("access")==1,"access");break;
                case 438:Act("post");Dawn();Act("report1");Dawn();Verify(sim.DecideSeat(0,"report1")!=null,"duplicate coverage");Act("report2");Verify(R("reports")==2,"local coverage");break;
                case 439:Act("prepare");Dawn();s.Census.Hungry=1;Act("warn");Verify(R("urgent")==1&&R("advisories")==1,"real emergency");break;
                case 440:Act("recent");Dawn();Act("compare");Dawn();Act("volume");Verify(R("end0")>R("start0")&&R("histories")==1,"chronicle reference");break;
            }
            SeatMediaRules.Validate(s);
        }
        MediaFollowup(rules);
        Console.WriteLine("Media · 15 decision, persistence and consequence scenarios passed.");
    }
}
