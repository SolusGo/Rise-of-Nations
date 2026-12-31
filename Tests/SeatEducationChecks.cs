namespace Sovereign.Core;

internal static class SeatEducationChecks
{
    public static void Run(Balance rules)=>Simulation.CheckEducationInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckEducationInstitutions(Balance rules)
    {
        string[] actions=["senate","district","intake","house","course","cadre","distance","register","shelves","circuit","exchange","foundation","union","retrain"];
        var errors=new List<Exception>();
        for(int id=267;id<=280;id++)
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
            var sim=New(rules,42,profiles,new WorldSettings(Diplomacy:id==277,Ages:id==274?new AgesSettings(8,8):null));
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
                    SeatEducationRules.Validate(s);
                }
            }
            foreach(var c in sim.Trials(n))
            {
                c.Happiness=86;c.Fatigue=0;
                if(id==280)c.LastTrade="Miner";
                if(id==278)c.Wealth=1;
                if(id==279)c.Age=25;
            }
            if(id==274)sim.Trials(n).First().LastTrade="Farmer";
            Act(actions[id-267]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 267:
                    Act("joint");Verify(R("resolutions")==1 && R("focus")==3,"faculty compromise");
                    Dawn();Act("senate");Dawn(9);Verify(R("walkouts")==1,"unresolved session");break;
                case 268:
                    Act("zone");Dawn();Verify(R("districts")==1 && R("within")<=R("eligible"),"district census");
                    Act("bus");Dawn();Verify(R("route")==1,"school transport");Act("local");break;
                case 269:
                    Act("bursary");Dawn(8);Verify(R("bursaries")==1 && R("graduates")==1,"bursary completion");break;
                case 270:
                    Act("enrol");var p=sim.State.Citizens[R("boarder")];p.Fatigue=70;Dawn();
                    Verify(R("concerns")==1,"welfare concern");Act("care");Dawn(8);Verify(R("alumni")==1,"residential term");break;
                case 271:
                case 280:
                {
                    n.Administration.Paused=false;n.Administration.ProduceFood=true;n.Administration.AllocateJobs=true;
                    sim.AddBuilding(0,BuildingKind.Farm,n.Capital+new Point(9,0),1);
                    Act(id==271?"practice":"switch");Dawn();
                    if(id==280){int due=R("classes");Act("credit");Verify(R("classes")==due-2,"previous employment credit");}
                    Dawn(5);Act("place");
                    var worker=sim.State.Citizens[R("worker")];var job=sim.State.Buildings[R("site")];
                    Verify(worker.Workplace==job.Id,"assigned wrong post");Dawn();
                    Verify(R("assigned")==1,"certificate awarded without work");
                    worker.Activity=Activity.Working;sim.WorkedAs(worker,TradeAt(job.Kind),job.Id);Dawn();
                    Verify(R(id==271?"placements":"careers")==1,"qualification missing");break;
                }
                case 272:
                    for(int i=0;i<3;i++){Act("drill");Dawn(2);}
                    var enrolled=sim.State.Citizens[R("cadet")];Act("commission");Verify(R("commanders")==1 && enrolled.Unit==null,"cadet enlisted");break;
                case 273:
                    Act("grace");Dawn(8);Verify(R("completions")>0,"no course completion");break;
                case 274:
                    Act("bind");var novice=sim.State.Citizens[R("apprentice")];int expert=R("master");
                    novice.Position=sim.State.Citizens[expert].Position;Dawn(4);Act("letters");
                    Verify(R("masters")==1 && novice.CareerStudy?.Mentor==expert,"mentor not recorded");break;
                case 275:
                    Act("loan");Dawn(4);Verify(R("loans")==1 && R("copies")==3,"lost circulated book");break;
                case 276:
                    Act("lesson");sim.State.Citizens[R("teacher")].Position=sim.State.Settlements[R("town")].Center;Dawn();
                    Verify(R("visits")==1 && R("taught")>0,"no local class");break;
                case 277:
                {
                    Verify(sim.DecideSeat(0,"seminar")!=null,"unagreed exchange");
                    var (offer,error)=sim.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
                    Verify(offer!=null && sim.AnswerTreaty(1,offer.Id,true)==null,error??"treaty");
                    Act("seminar");Dawn(8);Verify(R("exchanges")==1,"exchange not completed");break;
                }
                case 278:
                {
                    var wallets=sim.State.Citizens.Values.ToDictionary(c=>c.Id,c=>c.Wealth);
                    Act("need");var student=sim.State.Citizens[R("pupil")];Verify(student.Wealth==wallets[student.Id]+6,"award amount");
                    student.Happiness=5;Dawn();Verify(R("dropouts")==1,"dropout ignored");Act("appeal");Verify(R("rounds")==3,"appeal");break;
                }
                case 279:
                    Act("poll");Dawn();Act("coalition");Verify(R("ballots")==1 && R("policy")==3,"coalition");Dawn(10);Verify(R("term")==0,"permanent influence");break;
            }
            SeatEducationRules.Validate(s);
            if(id is not (271 or 280))Verify(Load(rules,sim.Save()).State.Nations[0].Seat.Accounts.SequenceEqual(s.Accounts),"after-course reload");
        }
        EducationFollowup(rules);
        Console.WriteLine("Education · 14 decision, persistence and consequence scenarios passed.");
    }
}
