namespace Sovereign.Core;

internal static class SeatOriginChecks
{
    public static void Run(Balance rules)=>Simulation.CheckOriginInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckOriginInstitutions(Balance rules)
    {
        string[] actions=["arc","forecast","legacy","identity"];
        var errors=new List<Exception>();
        for(int id=656;id<=659;id++)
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
                    SeatOriginRules.Validate(s);
                }
            }
            void VerifyBranch(string id,Func<SeatState,bool> condition)
            {
                var copy=Load(rules,sim.Save());Act(id);
                Verify(copy.DecideSeat(0,id)==null && copy.Save()==sim.Save() && condition(s),"lost or incorrect "+id);
                Dawn();Verify(sim.DecideSeat(0,id)!=null,"duplicate "+id);
            }
            Verify(sim.BeginPersonalGoal(0)==null&&sim.BeginPersonalGoal(0)!=null,"invalid opt-in");
            s.Set("personalEnd",sim.Day);
            bool rejected=false;
            try { SeatGoalRules.Validate(s,sim.Day); }catch(InvalidDataException){rejected=true;}
            Verify(rejected,"corrupt goal accepted");s.Set("personalEnd",0);
            Act(actions[id-656]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 656:
                    Act("build");Dawn();
                    Verify(sim.DecideSeat(0,"write")!=null,"invented accomplishment");
                    sim.Record(HistoricalEventKind.StructureCompleted,0,1,"Workshop",n.Capital,"Built");
                    Act("write");Dawn();
                    Verify(R("chapters")==1&&R("built")==1,"missing chapter");
                    VerifyBranch("reading",state=>state.Read("readings")==1 && state.Read("inspire")==2);
                    Verify(sim.RetireLeader(0)==null&&R("personalState")==3,"leadership change retained challenge");
                    Verify(sim.BeginPersonalGoal(0)==null,"could not retry");
                    sim.State.Citizens[n.Leader!.Citizen].Health=12;Dawn();
                    Verify(R("personalState")==3,"incapacity ignored");
                    break;
                case 657:
                    n.MealCoverage=1;Act("pantry");Dawn();
                    Verify(R("drive")==0,"false alarm");n.MealCoverage=.75f;Dawn();
                    Verify(R("drive")==6&&R("prevented")==1,"missed coverage");
                    Act("forecast");Dawn();
                    double gold=n.Treasury;
                    Verify(sim.DecideSeat(0,"fund")==null&&n.Treasury==gold-12,"escrow not funded");
                    Dawn(6);Verify(n.Treasury==gold&&R("missed")==1,"escrow not returned once");
                    VerifyBranch("debrief",state=>state.Read("debriefs")==1 && n.Treasury==gold);
                    sim.State.VictoryOutcome=new(VictoryMode.Dominion,sim.Tick,sim.Day,[1],"Defeat");
                    sim.ReviewPersonalGoal(n);
                    Verify(R("personalState")==3&&sim.BeginPersonalGoal(0)!=null,"defeat ignored");
                    break;
                case 658:
                    sim.Record(HistoricalEventKind.Occupation,0,1,"Our town",n.Capital,"Occupation established",1);
                    Verify(sim.DecideSeat(0,"claim")!=null,"accepted enemy advance");
                    Act("frontier");Dawn();
                    sim.Record(HistoricalEventKind.SettlementFounded,0,2,"The border",n.Capital,"Founded");
                    Act("claim");Dawn();Act("reconcile");
                    Verify(R("frontier")==1&&R("gains")==1&&R("reconciled")==1,"campaign lost");Dawn();
                    VerifyBranch("relief",state=>state.Read("missions")==1 && state.Read("service")==0);
                    break;
                case 659:
                    var ruler=sim.State.Citizens[n.Leader!.Citizen];
                    Verify(EnduringOffice(n,ruler),"no vigil");
                    for(int i=0;i<2;i++)
                    {
                        sim.Record(HistoricalEventKind.Adulthood,0,80+i,"Citizen",n.Capital,"Adult");Dawn();
                    }
                    Verify(R("generations")==2&&R("personalState")==2&&sim.State.VictoryOutcome==null,"personal win ended national campaign or missed");
                    VerifyBranch("witness",state=>state.Read("reader")!=ruler.Id && state.Read("witnessed")==2);
                    Act("remove");
                    Verify(!EnduringOffice(n,ruler)&&n.Leader!.Citizen!=ruler.Id&&R("vigil")==0&&R("personalState")==2,"removal failed");
                    Dawn();Verify(sim.DecideSeat(0,"identity")!=null,"successor stole protection");
                    break;
            }
            SeatOriginRules.Validate(s);
        }
        Console.WriteLine("Origin · 4 decision, persistence and consequence scenarios passed.");
    }
}
