namespace Sovereign.Core;

internal static class SeatAbsurdChecks
{
    public static void Run(Balance rules)=>Simulation.CheckAbsurdInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckAbsurdInstitutions(Balance rules)
    {
        string[] first=["form","desk","mail","club","queue","compact","rotation","route","ledger","tickets","board","stage","guide","challenge","routine"];
        var errors=new List<Exception>();
        foreach(int age in new[]{0,1,14})
        for(int id=751;id<=765;id++)
            try{Run(id,age);}catch(Exception e){errors.Add(new InvalidOperationException($"Experimental #{id}, age {age} · {e.Message}",e));}
        if(errors.Count>0)throw new AggregateException(errors);
        Console.WriteLine("Experimental institutions · 45 starts, civic decisions, interruptions, handovers, road continuity and persistence.");
        void Run(int id,int age)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Ages:age==0?null:new AgesSettings(age,age)));
            var n=sim.State.Nations[0];n.SetTreasury(400);
            foreach(var c in sim.Trials(n)){c.Happiness=85;c.Fatigue=0;}
            int V(string key)=>n.Seat.Read(key);
            static void Check(bool ok,string problem){if(!ok)throw new InvalidOperationException(problem);}
            void Reject(string key)
            {
                double before=n.Treasury;
                Check(sim.DecideSeat(0,key)!=null&&n.Treasury==before,"Invalid action charged or accepted · "+key);
            }
            void Pick(string key)
            {
                double before=n.Treasury;var option=sim.SeatOptions(0).Choices.Single(o=>o.Id==key);
                string? failure=sim.DecideSeat(0,key);
                Check(failure==null&&n.Treasury==before-option.Gold,$"{key} failed · {failure}");
                Reject(key);SeatAbsurdRules.Validate(n.Seat);
            }
            void Next(int amount=1)
            {
                while(amount-->0)
                {
                    sim.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                    sim.InstitutionDay(n);SeatAbsurdRules.Validate(n.Seat);
                }
            }
            void Reload()
            {
                string save=sim.Save();var copy=Load(rules,save);
                Check(copy.Save()==save&&copy.SeatOptions(0).Briefing==sim.SeatOptions(0).Briefing,"Reviewed board changed on reload.");
                sim=copy;n=copy.State.Nations[0];
            }
            Building Build(BuildingKind kind,int offset)=>sim.AddBuilding(0,kind,n.Capital+new Point(offset,0),1);
            Pick(first[id-751]);Reload();Next();
            switch(id)
            {
                case 751:
                    Reject("issue1");Pick("file2");Next();Pick("file1");Next();Pick("issue1");
                    Check(V("permits")==1&&V("issued")==1&&V("valid")==6,"Both attachments ignored.");Next(6);Check(V("valid")==0,"Permanent permit.");break;
                case 752:
                    var person=sim.Trials(n).First();person.Fatigue=40;Pick("file");Next(5);
                    Check(V("overdue")==1&&V("claim")==person.Id,"Missing complaint.");Pick("remedy");
                    Check(V("settled")==1&&person.Fatigue==15,"Incorrect remedy.");break;
                case 753:
                    Build(BuildingKind.House,12);Pick("link");Next();Pick("post");Next();Check(V("served")==1,"Postal service unavailable.");
                    var host=sim.State.Buildings[V("site0")];float hp=host.Health;host.Health=0;Next();host.Health=hp;
                    Check(V("active")==0&&V("served")==1,"Lost counter still active.");break;
                case 754:
                    Pick("invite");Next();Pick("invite");Next();Pick("pair10");Next(2);Reject("pair10");
                    Check(V("links")==1&&V("mask")==1,"Duplicate introduction.");break;
                case 755:
                    Pick("enter");var town=sim.State.Settlements[V("town")];
                    Build(BuildingKind.House,12).Settlement=town.Id;Next();Check(V("wins")==0,"Incomplete district challenge.");
                    Build(BuildingKind.Road,17).Settlement=town.Id;Next();Check(V("wins")==1,"Finished district challenge ignored.");break;
                case 756:
                    Pick("appoint1");Next();var previous=n.Capital;
                    var other=new Settlement{Id=sim.State.NextSettlementId++,Nation=0,Name="North",Center=n.Capital+new Point(28,0),Residents=1};
                    sim.State.Settlements.Add(other.Id,other);Build(BuildingKind.House,28).Settlement=other.Id;
                    Pick("appoint2");Check(V("seat1")!=V("seat2")&&V("appointments")==2&&n.Capital==previous,"Offices not separated.");Next();Pick("release1");break;
                case 757:
                    Pick("handover");Next(3);Check(V("rotations")==1&&V("misses")==0&&V("current")==2,"Prepared transition.");
                    Next(4);Check(V("misses")==1&&V("current")==3,"Missed transition.");break;
                case 758:
                    Build(BuildingKind.Road,12);var bridge=Build(BuildingKind.Road,14);Build(BuildingKind.Road,16);
                    Pick("mark");Next(2);Check(V("streak")==2,"Consecutive inspections missing.");
                    float old=bridge.Health;bridge.Health=0;Next();bridge.Health=old;Check(V("streak")==0&&V("certified")==0,"Broken road counted.");
                    Next(3);Check(V("certified")==1&&V("target")==6,"Continuous link missed.");break;
                case 759:
                    n.Production[(int)Resource.Wood]=10000;int start=V("total");Next(4);Check(V("total")==start+120,"Production cap missing.");
                    Pick("celebrate");Next();Reject("celebrate");Pick("mode");Check(V("mode")==1,"Counting mode.");break;
                case 760:
                    Pick("join");Next();Pick("join");Next();Reload();Reject("serve1");Pick("serve0");Next();Pick("serve1");
                    Check(V("wait")==4&&V("served")==2,"Queue reordered or waiting time wrong.");break;
                case 761:
                    var applicant=sim.Trials(n).First();applicant.Hunger=0;applicant.Fatigue=55;Pick("accept");Next();Pick("help2");
                    Check(V("favours")==1&&V("types")==1&&applicant.Fatigue==33,"Volunteer branch failed.");
                    Next();Pick("accept");Next();Pick("pass");Check(V("favours")==1&&V("subject")==0,"Abandoned favour counted.");break;
                case 762:
                    Pick("enter");Next(5);Check(V("draws")==1,"Tie awarded a title.");
                    Pick("enter");int winner=V("a");sim.State.Citizens[winner].Experience+=1;Next(5);
                    Check(V("winner")==winner&&V("wins")==1&&sim.State.History.Any(h=>h.Kind==HistoricalEventKind.Honour&&h.Subject==winner),"Personal achievement absent.");break;
                case 763:
                    Build(BuildingKind.House,12);Pick("review");Next();n.Production[(int)Resource.Wood]=0;Reject("review");Pick("hint");Next();
                    n.Production[(int)Resource.Wood]=3;Pick("review");Next();
                    for(int i=0;i<3;i++)Build(BuildingKind.Road,16+2*i);
                    Build(BuildingKind.School,26);Pick("review");Check(V("step")==4&&V("lessons")==3,"Incomplete guidance.");break;
                case 764:
                    int initial=V("pressure");Next(4);Check(V("strain")==1&&V("losses")==1,"Failure had no consequence.");
                    Pick("talk");Next();Pick("challenge");Next();Pick("claim");Next(4);
                    Check(V("waves")==1&&V("claims")==1,"First defence failed.");Pick("challenge");Check(V("pressure")>initial,"Opposition did not rise.");break;
                case 765:
                    Check(V("oddity")==1,"First incident missing.");Pick("answer3");Next();Pick("answer1");
                    Check(V("wrong")==1&&V("normal")==1,"Explanations ignored.");Next(8);
                    Check(V("days")==1&&V("unexplained")==0,"Incident expired early.");
                    Next();Check(V("unexplained")==1&&V("days")==5,"Missed incident overlooked.");break;
            }
            CheckAbsurdObligation(rules,sim);
            Reload();
            n.Seat.Set("open",2);bool refused=false;
            try{SeatAbsurdRules.Validate(n.Seat);}catch(InvalidDataException){refused=true;}
            Check(refused,"Invalid experimental register accepted.");
        }
    }
}
