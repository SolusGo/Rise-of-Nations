namespace Sovereign.Core;

internal static class SeatSecretChecks
{
    public static void Run(Balance rules)=>Simulation.CheckSecretInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckSecretInstitutions(Balance rules)
    {
        string[] actions=["caucus","clue","mask","archive","oath","compass","brief","essay","recruit","tradition","witness","seal","office","register","door"];
        var errors=new List<Exception>();
        for(int id=486;id<=500;id++)
            try{ CheckCase(id); }catch(Exception e){errors.Add(new InvalidOperationException($"#{id} {e.Message}",e));}
        if(errors.Count>0)throw new AggregateException(errors);
        foreach(int age in new[]{1,5,9,11,14})
        {
            var open=new RuralTrial(RuralStart(rules,500,age:age));
            foreach(var c in open.Sim.Trials(open.N)){c.Happiness=85;c.Fatigue=0;}
            open.Act("door");open.Next();open.Act("guide1");open.Next();open.Act("resolve1");
            foreach(var trial in new[]{open,new RuralTrial(Load(rules,open.Sim.Save()))})
            {
                trial.Next();trial.Act("legacy");int duration=3+trial.Sim.ScienceGrade(trial.N);
                trial.Need(trial.R("caseDays")==duration&&trial.R("followed")==1,"Retelling duration");
                trial.Next(duration);
                trial.Need(trial.R("caseDays")==0&&trial.Sim.DecideSeat(0,"legacy")!=null,"Duplicate retelling");
            }
        }
        void CheckCase(int id)
        {
            void Verify(bool ok,string why)
            {
                if(!ok)throw new InvalidOperationException($"{id} · {why}");
            }
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Diplomacy:id==492,Ages:id==495?new AgesSettings(8,8):null));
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
                    SeatSecretRules.Validate(s);
                }
            }
            foreach(var c in sim.Trials(n)){c.Happiness=86;c.Fatigue=0;}
            sim.Record(HistoricalEventKind.StructureCompleted,0,n.SeatBuilding+1,"School",n.Capital,"Construction");
            sim.Record(HistoricalEventKind.Office,0,sim.Trials(n).First().Id,"Official",n.Capital,"Appointment");
            Act(actions[id-486]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 486:
                    for(int j=0;j<4;j++){Act(j%2==0?"faculty":"council");Dawn();}Act("motion");Verify(R("coalitions")==1 && R("office")==3,"coalition");
                    Dawn();Act("scrutiny");Verify(R("office")==0&&R("caseDays")==3,"programme scrutiny");Dawn(7);Verify(R("office")==0,"programme expiry");break;
                case 487:
                    int seed=R("seed");Act("mark"+(1-seed%2));Dawn();for(int j=0;j<3;j++){Act("mark"+(seed>>j)%2);Dawn();}
                    Verify(R("solved")==1&&R("perfect")==0,"fragments");Act("index");Verify(R("wrong")==0&&R("perfect")==0,"index");break;
                case 488:
                    Act("lot");Dawn();Act("seal");Dawn();int chosen=R("nominee");
                    var copy=Load(rules,sim.Save());var branch=copy.State.Nations[0];branch.Leader=branch.Leader! with{NextDay=copy.Day};
                    copy.ReviewLeadership();Verify(branch.Leader!.Citizen==chosen && branch.Seat.Read("successions")==1,"sealed succession");
                    Act("sponsor");Verify(R("sponsor")!=chosen&&R("caseDays")>0,"independent sponsor");
                    sim.State.Citizens[chosen].Health=0;n.Leader=n.Leader! with{NextDay=sim.Day};sim.ReviewLeadership();
                    Verify(n.Leader!.Citizen!=chosen&&R("sealed")==0&&R("successions")==0,"ineligible reserve");break;
                case 489:Act("survey");Dawn(5);Act("recover");Verify(R("finds")==1,"fieldwork");Dawn();
                    float stock=n.Amount(Resource.Wood);Act("exhibit");Verify(n.Amount(Resource.Wood)==stock-2,"exhibit timber");break;
                case 490:Act("vow2");Dawn(2);Verify(R("ceremonies")==1&&R("work")==2,"vow");
                    Verify(sim.DecideSeat(0,"fulfil")!=null,"existing construction counted");
                    var house=sim.AddBuilding(0,BuildingKind.House,n.Capital+new Point(12,0),1);
                    sim.Record(HistoricalEventKind.StructureCompleted,0,house.Id,"New home",house.Position,"Construction");
                    Act("fulfil");Dawn(7);Act("oath");Dawn(3);Verify(R("broken")==1,"unratified vow");break;
                case 491:Act("survey");Dawn();Act("rotate");Verify(R("mapped")==1&&R("range")==10&&R("bearing")==2,"geographic trail");
                    Dawn();Act("marker");Dawn();Act("withdraw");Verify(R("range")==0&&R("mapped")==0,"withdrawal");break;
                case 492:
                    var (pact,error)=sim.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
                    Verify(pact!=null&&sim.AnswerTreaty(1,pact.Id,true)==null,error??"pact");
                    Act("priority1");Dawn();Act("accord");Verify(R("accords")==1,"diplomatic compact");Dawn();Act("exchange");Verify(R("exchange")==R("counterparty"),"exchange");break;
                case 493:Act("school1");Dawn(5);Act("read");Dawn();Act("rebut");Verify(R("practical")==1&&R("term")==0,"doctrine");break;
                case 494:Act("study1");Dawn();Act("exam");Verify(R("failed")==1,"unprepared student");Dawn(2);Act("study1");Dawn();Act("study1");Dawn();Act("exam");Verify(R("medical")==1&&R("failed")==0,"graduation");Dawn();Act("practicum");break;
                case 495:Dawn(4);Act("renew");Verify(R("source")==7&&R("renewals")==1,"earlier age");Dawn();Act("recite");break;
                case 496:Act("hear");Dawn();Act("rule"+R("truth"));Verify(R("correct")==1,"witness verdict");Dawn();
                    sim.Record(HistoricalEventKind.Office,0,sim.Trials(n).Last().Id,"New office",n.Capital,"Appointment");
                    Act("hear");Dawn();Act("rule"+(3-R("truth")));Dawn();Act("appeal");Verify(R("wrong")==0&&R("correct")==1,"appeal");break;
                case 497:Act("elect");Dawn();Act("open");Dawn();Act("deposit");Verify(R("openings")==1&&R("keeper")==0,"custodial release");break;
                case 498:Act("post1");int holder=R("official");Dawn(4);Verify(R("reveals")==1&&R("last")==holder,"mask");Act("cite");Dawn();Act("post2");Verify(R("official")!=holder,"rotation");break;
                case 499:Act("trace");Dawn(6);Act("meet");Verify(R("reunions")==1&&R("source")>0,"provenance");Dawn();Act("correspond");break;
                case 500:Act("guide1");Dawn();Act("resolve1");Dawn();Act("door");Dawn();Act("guide2");Dawn();Act("resolve2");Verify(R("endings")==2&&R("public")==1&&R("sealed")==1,"branch outcomes");Dawn();Act("legacy");Verify(R("folios")==1,"private binding");break;
            }
            SeatSecretRules.Validate(s);
        }
        Console.WriteLine("Secret · 15 decision, persistence and consequence scenarios passed.");
    }
}
