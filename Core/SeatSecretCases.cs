using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void SecretCases(Nation n,SeatBoard? b,int grade)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Put(string key,int value)=>s.Set(key,value);
        Citizen? Volunteer(int exclude=0)=>Trials(n).FirstOrDefault(c=>ScienceWilling(c)&&c.Id!=exclude);
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        HistoricalEvent? Entry(int i)=>i>0&&i<=State.History.Count&&State.History[i-1].Nation==n.Id?State.History[i-1]:null;
        bool Contact(int id)=>HasDiplomacy&&ValidParties(n.Id,id)&&KnowsNation(n.Id,id)&&!MayFight(n.Id,id)&&!TradeRestricted(n.Id,id);
        if(b==null)
        {
            if(V("caseDays")>0)s.Add("caseDays",-1);
            if(s.Number==488&&V("sponsor")>0&&(V("sealed")==0||V("backed")!=V("nominee")||
                    Person("sponsor")==null||Person("backed")==null))
            {
                Put("sponsor",0);Put("caseDays",0);
            }
            if(s.Number==492&&V("caseDays")>0&&!Contact(V("exchange")-1))
            {
                Put("caseDays",0);Minute(n,"Exchange cancelled","The other court is no longer available.",-1);
            }
            return;
        }
        int days=3+grade;
        if(V("caseDays")>0)b.Describe(b.Title,b.Briefing+$"\n{SecretCaseRules.Benefit(s)} +8% · {V("caseDays")} days.");
        void Act(string id,string name,string detail,int cost,string? reason,Action run,int priority=11)=>
            b.Offer(id,name,detail,cost,reason,priority,()=>{run();return detail;});
        void Benefit(string original,string id,string name,string detail,int cost,string? reason,Action run)
        {
            var effect=SecretCaseRules.Benefit(s);
            Act(id,name,detail+$" {effect} +8% for {days} days.",cost,
                V(original)<=V("followed")?"Complete another case first.":V("caseDays")>0?"Current programme active.":reason,()=>{
                    Put("followed",V(original));Put("caseDays",days);
                    Put("caseKind",s.Number switch{492=>V("agreed"),493=>V("active"),494=>V("licence"),500=>V("ending"),_=>0});run();
                });
        }
        bool Timber(Point p)=>CanPayNearby(n.Id,new(){[Resource.Wood]=2},p);
        void Publish(Citizen c,string detail)=>Record(H.Community,n.Id,c.Id,c.PersonalName,c.Position,detail);
        switch(s.Number)
        {
            case 486:
            {
                var host=CommerceHosts(n).FirstOrDefault(x=>V("office")==1?x.Kind is B.School or B.University:x.Kind is B.TownHall or B.CivicOffice);
                Benefit("motions","scrutiny","Open the accounts","End this session early. The host publishes the caucus accounts.",2,
                    host==null||V("session")==0?"Require an active motion and a working school for the faculty or civic office for the council or coalition.":null,()=>{
                        Put("office",0);Put("session",0);s.Legitimacy=Math.Min(100,s.Legitimacy+3);
                        Minute(n,"Open accounts",host!.Kind+" published the caucus records. Legitimacy +3.",2);
                    });
                break;
            }
            case 487:
            {
                int seed=V("folio");
                string Key(int i)=>(seed>>i)%2==0?"sun":"moon";
                var reader=Volunteer();
                Benefit("solved","index","Annotate the last scroll",$"A new reading of {Key(0)}, {Key(1)}, {Key(2)} records the solution and clears the error count.",2,
                    seed==0||V("seed")>0||reader==null?"Finish the current scroll and find a willing reader.":null,()=>{
                        Publish(reader!,$"Illuminated fragment {seed} · {Key(0)}, {Key(1)}, {Key(2)}.");Put("wrong",0);
                    });break;
            }
            case 488:
            {
                var sponsor=Volunteer(V("nominee"));
                Act("sponsor","Sponsor a sealed lot","A separate volunteer attests to the draw without disclosing it. Influence +8% while both remain eligible, for up to "+days+" days.",2,
                    V("sealed")==0||Person("nominee")==null||sponsor==null||V("sponsor")>0?"Require a sealed, unsupported reserve and an independent volunteer.":null,()=>{
                        Put("backed",V("nominee"));Put("sponsor",sponsor!.Id);Put("caseDays",days);
                    });
                break;
            }
            case 489:
            {
                var site=Entry(V("provenance"));
                Benefit("finds","exhibit","Build a field exhibit","Use two timber at the last surveyed site to open the volume to residents.",2,
                    site==null||!ScienceVisible(n,site.Position)||!Timber(site.Position)?"Requires the original visible site and two timber.":null,()=>{
                        SpendNear(n.Id,Resource.Wood,2,site!.Position);Minute(n,"Field exhibit",site.Name+" · day "+site.Day,3);
                    });break;
            }
            case 490:
            {
                B kind=V("work")==1?B.Road:B.House;
                Building? work=null;
                for(int i=State.History.Count;i>=Math.Max(V("since"),State.History.Count-255)&&i>0;i--)
                    if(Entry(i) is {Kind:H.StructureCompleted} ev&&WorksTarget(n,ev.Subject) is {Complete:true} site&&site.Kind==kind)
                    {work=site;break;}
                Benefit("ceremonies","fulfil","Confirm completed work","Both witnesses inspect the new "+kind+" and restore confidence.",1,
                    work==null||V("term")==0||V("since")==0||Person("first")==null||Person("second")==null?
                    "Finish pledged construction after the invitation and retain both witnesses through inspection.":null,()=>{
                        Put("broken",0);Minute(n,"Pledge fulfilled",kind+" · "+ScienceLocation(work!.Position),4);
                    });break;
            }
            case 491:
            {
                var point=n.Capital+Point.Polar(V("angle")*MathF.PI/4,V("radius"));
                Benefit("discoveries","marker","Set a survey marker","Use two timber at "+ScienceLocation(point)+" to publish the measured slope.",1,
                    V("radius")==0||!ScienceVisible(n,point)||!Timber(point)?"Revisit the last bearing with two timber available.":null,()=>{
                        SpendNear(n.Id,Resource.Wood,2,point);
                        Record(H.Community,n.Id,0,"Survey marker",point,$"{V("angle")*45}° · {Terrain.Slope(point):P0} slope.");
                    });
                // A blocked ring must be recoverable even when every remaining point lies outside the map.
                Act("withdraw","Withdraw the expedition","Lose this unfinished ring and all of its bearing marks.",0,
                    V("range")==0?"No active expedition.":null,()=>{Put("range",0);Put("mapped",0);},0);
                break;
            }
            case 492:
            {
                int other=V("counterparty")-1;
                bool accessible=Contact(other);
                Benefit("accords","exchange","Publish the joint brief","Disclose the last matched priority with "+(accessible?State.Nations[other].Name:"the previous partner")+". Improve trust by two.",3,
                    !accessible?"Requires continuing peaceful access to the original partner.":null,()=>{
                        Put("exchange",other+1);ChangeRelation(other,n.Id,2,-1,"Published matching priorities");
                    });
                break;
            }
            case 493:
            {
                var writer=Person("reader");
                var critic=Volunteer(V("reader"));
                Benefit("readings","rebut","Commission a reply","End the current doctrine, including its penalty. Both contributors gain experience.",2,
                    writer==null||critic==null||V("term")==0?"Require a running doctrine, its author and a second volunteer.":null,()=>{
                        Put("term",0);AddExperience(writer!,1);AddExperience(critic!,1);
                        Publish(critic!,"Commentary on the work of "+writer!.PersonalName+".");
                    });break;
            }
            case 494:
            {
                var graduate=Person("last");bool medical=V("licence")==1;
                var colleague=Volunteer(V("last"));
                Benefit("graduates","practicum","Fund graduate fieldwork",medical?"Teach a second volunteer to manage fatigue.":"Teach maintenance with two timber.",2,
                    graduate==null||colleague==null||V("licence")==0||!medical&&!Timber(graduate.Position)?"Require the last graduate and a second volunteer. Technical training needs two timber.":null,()=>{
                        if(medical)colleague!.Fatigue=Math.Max(0,colleague.Fatigue-8);
                        else SpendNear(n.Id,Resource.Wood,2,graduate!.Position);
                        AddExperience(colleague!,2);
                    });break;
            }
            case 495:
            {
                var elder=Trials(n).Where(ScienceWilling).MaxBy(c=>c.Age);
                Benefit("renewals","recite","Record an oral account","The oldest willing reader passes on the custom and names its source.",1,
                    elder==null||V("traced")>0?"Need a reader and no unfinished tracing.":null,()=>{
                        Publish(elder!,"Custom "+V("custom")+" · "+(V("source")==0?"founding generation":"Age "+V("source")));
                        elder!.Happiness=Math.Min(100,elder.Happiness+4);
                    });break;
            }
            case 496:
            {
                var record=Entry(V("appeal"));var outsider=Volunteer(V("juror"));
                Act("appeal","Reopen a disputed ruling","A different reader corrects the record. Remove one wrong verdict without adding an achievement.",2,
                    record==null||outsider==null||V("wrong")==0?"Need the last incorrect ruling and a different reader.":null,()=>{
                        Put("appeal",0);s.Add("wrong",-1);s.Add("corrections",1);Minute(n,"Corrected ruling",outsider!.PersonalName+" · "+record!.Name+" · day "+record.Day,2);
                    });break;
            }
            case 497:
            {
                var keeper=Person("keeper");var entry=Entry(V("last"));
                Benefit("openings","deposit","Deposit a public copy","Spend two timber to bind a copy, then close this custodian’s term early.",2,
                    keeper==null||keeper.Id!=V("previous")||entry==null||!Timber(keeper.Position)?"Require the original serving keeper, an opened entry and two timber.":null,()=>{
                        SpendNear(n.Id,Resource.Wood,2,keeper!.Position);Put("keeper",0);Put("term",0);Publish(keeper,"Custodial copy of "+entry!.Name);
                    });break;
            }
            case 498:
            {
                var former=Person("last");
                Benefit("reveals","cite","Honour a former holder","Publish a citation for the revealed holder before filling the next office.",1,
                    former==null||V("days")>0?"Require a revealed willing holder and a vacancy.":null,()=>{
                        former!.Happiness=Math.Min(100,former.Happiness+5);Publish(former,"Completed a term under mask "+V("role")+".");
                    });break;
            }
            case 499:
            {
                var member=Person("last");var friend=Volunteer(V("last"));
                Benefit("reunions","correspond","Establish correspondence","Pair the last member with a current volunteer. Each recovers five fatigue.",2,
                    member==null||friend==null?"Require a returned member and another willing volunteer.":null,()=>{
                        member!.Fatigue=Math.Max(0,member.Fatigue-5);friend!.Fatigue=Math.Max(0,friend.Fatigue-5);
                        Publish(friend,"Correspondence with "+member.PersonalName+".");
                    });break;
            }
            case 500:
            {
                int seed=V("story"),guide=V("last");
                var reader=Volunteer();bool open=V("ending")==1;
                string[] symbols=["heron","star","crown","rose"];
                string mark=symbols[(seed/8+guide)%4];
                Benefit("endings","legacy",open?"Retell the "+mark+" story":"Bind the private folio",
                    open?"The guide’s account enters public history.":"Spend two timber to preserve this ending without disclosure.",guide==V("ending")?1:3,
                    reader==null||seed==0||!open&&!Timber(n.Capital)?"Finish a mystery and recruit a reader. Sealed copies need two timber.":null,()=>{
                        if(open)Publish(reader!,"The "+(guide==1?"keeper":"traveller")+" followed the "+mark+".");
                        else{SpendNear(n.Id,Resource.Wood,2,n.Capital);s.Add("folios",1);}
                    });break;
            }
        }
    }
}

internal static class SecretCaseRules
{
    internal static E Benefit(SeatState s)
    {
        int Mode(string key)=>s.Read("caseDays")>0?s.Read("caseKind"):s.Read(key);
        return s.Number switch
        {
        486=>E.CivicBuilding,487 or 497=>E.Research,489=>E.Scouting,490=>E.Repairs,491=>E.Roadworks,
            492=>Mode("agreed")==1?E.Trade:E.Research,493=>Mode("active")==1?E.Research:E.Industry,
            494=>Mode("licence")==1?E.Recovery:E.Repairs,499=>E.Recovery,500 when Mode("ending")==2=>E.Research,_=>E.Influence
        };
    }
    internal static bool Valid(SeatState s)
    {
        int V(string k)=>s.Read(k);
        string? target=s.Number switch
        {
            486=>"motions",487=>"solved",489=>"finds",490=>"ceremonies",491=>"discoveries",492=>"accords",
            493=>"readings",494=>"graduates",495=>"renewals",497=>"openings",498=>"reveals",499=>"reunions",500=>"endings",_=>null
        };
        return V("caseDays")<=7&&V("caseKind")<=2&&V("followed")<=(target==null?0:V(target))&&(V("caseDays")==0||V("followed")>0||
            s.Number==488&&V("backed")>0&&V("sponsor")>0&&V("backed")!=V("sponsor"))&&
            V("folio")<=127&&V("angle")<=7&&V("radius")<=34&&V("agreed")<=2&&V("counterparty")<=WorldSettings.MaximumNations&&
            V("exchange")<=WorldSettings.MaximumNations&&V("licence")<=2&&V("story")<=1023&&V("ending")<=2&&
            (s.Number!=500||V("last")<=2)&&(s.Number!=496||V("corrections")<=V("verdicts"));
    }
}
