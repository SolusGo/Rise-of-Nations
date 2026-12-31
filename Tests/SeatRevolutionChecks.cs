using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

internal static class SeatRevolutionChecks
{
    public static void Run(Balance rules)=>Simulation.CheckRevolution(rules);
}
public sealed partial class Simulation
{
    internal static void CheckRevolution(Balance rules)
    {
        ReliefPreparations(rules);
        static void Fail(RuralTrial g,string remedy="review")
        {
            g.Deadline();g.Warning();g.Act(remedy);g.Warning(false);g.Next();
        }
        RuralReplay(rules,551,"petition",g=>{
            Fail(g);g.S.Trust=65;g.Act("petition");g.Next();g.First("town");
            g.Sim.State.Settlements[g.R("town")].Residents=5;
            g.Next();g.Act("relief");g.Deadline();
            g.Need(g.R("homelands")==1&&g.R("home")==g.R("town"),$"Permanent homeland was not recognised. Days {g.R("days")}, recognition {g.R("recognition")}, trust {g.S.Trust}, nominee {g.R("town")}, seat {g.R("home")}, meal coverage {g.N.MealCoverage}");
            CivicReplay(rules,g,"household",x=>x.Need(x.R("home")==x.R("town") && x.R("homelands")==1,"Settlement mandate."),fail:x=>{x.N.MealCoverage=.5f;x.Next();});
        });
        RuralReplay(rules,552,"assembly",g=>{
            Fail(g,"register");g.Act("assembly");g.Next();g.Act("vote1");g.Next(2);
            int sequence=g.N.Leader!.Sequence;g.Act("elect");
            g.Need(g.N.Leader.Sequence>sequence&&g.R("elections")==1&&g.N.Ministry.Voting==SeatVote.Runoff,"Ballot was not conducted.");
            float before=g.Sim.State.Citizens[g.R("chair")].Wealth;
            CivicReplay(rules,g,"certify",x=>x.Need(x.Sim.State.Citizens[x.R("chair")].Wealth==before+2 && x.R("elections")==1,"Election registrar."));
        });
        RuralReplay(rules,553,"rally",g=>{
            Fail(g,"consult");g.Act("rally");g.Next();g.Act("guarantee");g.Next();g.Act("guarantee");g.Next();g.Act("debate");
            g.Next();g.Act("seal");g.Need(g.R("charters")==1&&g.S.Number==553,"Unexpected automatic government switch.");
            int energy=g.R("energy");
            CivicReplay(rules,g,"pledge",x=>x.Need(x.R("energy")==energy-10 && x.S.Number==553,"Guarantee bypassed the charter choice."));
            g.Next();double gold=g.N.Treasury;g.Act("adopt");
            g.Need(g.S.Number==29&&g.N.Treasury==gold-TransitionGold,"Normal constitutional cost or transfer was lost.");
        });
        RuralReplay(rules,554,"relief",g=>{
            var town=g.Sim.State.Settlements.Values.First(x=>x.Nation==0);town.OccupyingNation=1;town.OccupationDays=4;town.Residents=5;
            g.Next();g.Act("district"+town.Id);Fail(g);
            g.Act("district"+town.Id);g.Next();g.Act("supply");g.Next(2);g.Need(g.R("safe")==0,"Restored an occupied district.");
            town.OccupyingNation=null;town.OccupationDays=0;g.Next(2);
            g.Need(g.R("liberations")==1,"Relief ignored the end of an occupation.");
        });
        RuralReplay(rules,555,"forum",g=>{
            Fail(g);g.Act("forum");g.Next();g.Act("law101");
            g.N.Ministry.Approval=100;g.S.Trust=100;
            foreach(int i in Enumerable.Range(0,8).Where(i=>g.S.Census.Members[i]>0))
            {
                g.S.Relations[i]=18;g.Next();g.Act("consult"+i);
            }
            g.Next();double gold=g.N.Treasury;g.Act("pass");
            g.Need(g.S.Statutes.ContainsKey(101)&&g.N.Treasury==gold-SeatLaw.Book[101].Gold&&g.R("reforms")==1,"Legislative reform bypassed normal law handling.");
            CivicReplay(rules,g,"impact",x=>x.Need(x.R("reforms")==1 && x.S.Statutes.ContainsKey(101),"Legislative audit."));
        });
        RuralReplay(rules,556,"cohort",g=>{
            var farm=g.Build(B.Farm);g.Next();g.Act("farm"+farm.Id);Fail(g,"reset");
            g.Output(2);g.Act("farm"+farm.Id);g.Next(2);g.Act("rotate");g.Deadline();
            g.Need(g.R("rotations")==1&&g.R("shift1")==2&&g.R("shift2")>=2,"Failed to rotate farm duties.");
            CivicReplay(rules,g,"rotationplan",x=>x.Need(x.R("rotations")==1 && x.S.Relations[0]>=7,"Rural follow-up."),
                before:x=>x.Output(2),fail:x=>{x.Output(0);x.Next();});
        });
        RuralReplay(rules,557,"union",g=>{
            var workplace=g.Build(B.Farm);var worker=g.Sim.Trials(g.N).First(c=>c.Id!=g.N.Leader!.Citizen);
            worker.Workplace=workplace.Id;g.Next();g.Act("vote"+workplace.Id);g.Next();g.Act("transfer");
            g.Need(g.R("transfers")==1&&g.R("control")>0,"No worker handover.");
            int days=g.R("control");
            CivicReplay(rules,g,"shopfloor",x=>x.Need(x.R("control")==days-1,"Worker control extension."),
                fail:x=>{x.Sim.State.Citizens[x.R("speaker")].Workplace=0;x.Next();});
            worker.Workplace=0;g.Next();g.Warning();g.Act("review");g.Warning(false);
            g.Need(g.R("control")==0,"Control retained by absent worker.");
        });
        RuralReplay(rules,558,"faculty",g=>{
            Fail(g);g.Act("faculty");var school=g.Build(B.University);g.Next();g.Act("campus"+school.Id);
            var student=g.Sim.State.Citizens[g.R("student")];float start=student.Wealth;
            g.Next(2);g.Act("grant");g.Need(g.R("terms")==1&&student.Wealth==start+3,"Missing teaching grant.");
            CivicReplay(rules,g,"peerclass",x=>x.Need(x.R("terms")==1 && x.Sim.State.Citizens[x.R("student")].Wealth==start+3,"Double grant."));
        });
        RuralReplay(rules,559,"convene",g=>{
            Fail(g);g.Act("convene");g.Next();g.Act("draft2");g.Next();g.Act("method3");
            for(int i=0;i<4;i++){g.Next();g.Act("debate");}
            g.Next();g.Act("ratify");g.Need(g.R("drafts")==1&&g.N.Ministry.Voting==SeatVote.RegionalCollege,"Convention did not apply the electoral clause.");
            CivicReplay(rules,g,"reading",x=>x.Need(x.S.Number==559 && x.S.Relations[(int)PoliticalInterest.Regional]>0,"Federal reading."));
            g.Next();g.Act("adopt");g.Need(g.S.Number==31,"Federal constitution was not adopted.");
        });
        RuralReplay(rules,560,"mission",g=>{
            Fail(g,"recall");g.Act("mission");g.Next();g.Act("delegate1");g.Deadline();
            g.Need(g.R("recognitions")==1&&(g.R("recognised0")&2)!=0,"Civic recognition failed.");
            CivicReplay(rules,g,"embassy",x=>x.Need(x.R("recognitions")==1 && x.R("recognised0")==2,"Duplicate witness."),fail:x=>{x.N.SetTreasury(0);x.N.MealCoverage=.5f;x.Next();});
        });
        RuralReplay(rules,561,"mandate",g=>{
            Fail(g);g.Act("mandate");g.Next();g.Act("name");g.Next();g.Act("confirm");
            int holder=g.R("successor");g.Next(g.R("due")-g.Sim.Day-1);
            g.Sim.State.Tick+=(long)(g.Sim.Rules.TickRate*g.Sim.Rules.SecondsPerDay);
            g.Sim.ReviewLeadership();g.Sim.InstitutionDay(g.N);g.Validate();
            g.Need(g.R("handoffs")==1&&g.N.Leader?.Citizen==holder,"The scheduled transfer was not honoured.");
            CivicReplay(rules,g,"handover",x=>x.Need(x.N.Leader?.Citizen==holder && x.R("handoffs")==1,"Replacement leader."));
        });
        RuralReplay(rules,562,"restore",g=>{
            Fail(g);g.Act("restore");g.Next();g.Act("model1");g.Next();g.First("archive");
            g.Next(3);g.Act("endorse");
            CivicReplay(rules,g,"deposition",x=>x.Need(x.S.Number==562 && x.S.Relations[(int)PoliticalInterest.Scholarship]>0,"Unapproved restoration."));
            g.Next();g.Act("adopt");g.Need(g.S.Number==1,"Restoration did not use the endorsed model.");
        });
        var returning=new RuralTrial(RuralStart(rules,554));
        returning.Need(returning.Sim.AdoptCharter(0,Government.RestorationMovement)==null&&returning.R("former")==554,
            "Change of government lost the actual former charter.");
        RuralReplay(rules,563,"audit",g=>{
            Fail(g);g.Act("audit");g.Next();double before=g.N.Treasury;var contractor=g.Sim.State.Citizens[g.R("agent")];
            float personal=contractor.Wealth;g.Act("fund");g.N.MealCoverage=.6f;g.Next(2);g.N.MealCoverage=1;g.Next();g.Act("hear");
            g.Need(g.R("returned")==2&&g.R("cases")==1&&g.N.Treasury==before-1&&contractor.Wealth==personal+1,
                "Public grant accounting was not conserved.");
            CivicReplay(rules,g,"report",x=>x.Need(x.R("returned")==2 && x.Sim.State.Citizens[contractor.Id].Wealth==personal+1,"Second repayment."));
        });
        RuralReplay(rules,564,"devolve",g=>{
            var local=g.Sim.Trials(g.N).First(c=>c.Id!=g.N.Leader!.Citizen);var state=g.Sim.State;
            var town=new Settlement{Id=state.NextId++,Nation=0,Name="Mere",Center=g.N.Capital+new Point(60,0),Residents=5,
                Speciality=SettlementSpeciality.Trade,Governor=new Office(local.Id,local.PersonalName,1,0,1,"Local appointment")};
            state.Settlements.Add(town.Id,town);g.Next();g.Act("town"+town.Id);town.Priority=LocalPriority.Food;g.Next();g.Warning();
            g.Act("review");g.Next();g.Act("town"+town.Id);g.Deadline();
            g.Need(g.R("councils")==1&&town.Priority==LocalPriority.Trade,"Delegated development was not applied.");
            float initial=local.Wealth;
            CivicReplay(rules,g,"matching",x=>x.Need(x.Sim.State.Citizens[local.Id].Wealth==initial+2,"Local grant."),
                fail:x=>{x.Sim.State.Settlements[town.Id].Priority=LocalPriority.Food;x.Next();});
        });
        RuralReplay(rules,565,"table",g=>{
            Fail(g,"mediate");g.Act("table");
            g.S.Census.Begin();int index=0;
            foreach(var participant in g.Sim.Trials(g.N))g.S.Census.Add(participant,(PoliticalInterest)(index++%2));
            g.S.Relations[0]=-6;g.Next();g.Act("pair01");g.Next();g.Act("hear0");g.Next();g.Act("hear1");
            g.Next(2);g.Act("sign");g.Need(g.R("accords")==1&&g.S.Relations[0]>0&&g.S.Relations[1]>0,
                "A settlement failed to improve both sides’ standing.");
            int combined=g.S.Relations[0]+g.S.Relations[1];
            CivicReplay(rules,g,"truce",x=>x.Need(x.S.Relations[0]+x.S.Relations[1]==combined+6,"Reconciliation monitoring."));
        });
    }
}
