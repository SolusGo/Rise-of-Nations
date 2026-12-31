using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void FutureChoices(Nation n,SeatBoard b,int grade)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        IEnumerable<Citizen> Near(Point site)=>Trials(n).Where(c=>ScienceWilling(c)&&c.Position.DistanceTo(site)<=18+grade*3&&SameShore(c.Position,site));
        bool Wood(int count,Point site)=>CanPayNearby(n.Id,new(){[R.Wood]=count},site);
        void Note(string line)=>b.Describe(b.Title,b.Briefing+"\n"+line);
        void Learn(Citizen c)
        {
            if(HasAges)
            {
                var book=c.CareerStudy??=new(){Field=ResearchField.Scholarship};
                book.Work=Math.Min(1000000,book.Work+3+grade);book.TrainedDay=Day;
            }
            else AddExperience(c,2);
        }
        switch(s.Number)
        {
            case 641 when V("days")>0:
            {
                int distance=6+Math.Min(8,V("records"))*4;
                var scout=Trials(n).Where(c=>ScienceWilling(c)&&c.Position.DistanceTo(n.Capital)>=distance/2&&ScienceVisible(n,c.Position))
                    .OrderByDescending(c=>c.Fatigue).ThenBy(c=>c.Id).FirstOrDefault();
                b.Offer("trail","Provision a trail camp",
                    $"Bring two nearby timber to {scout?.PersonalName??"a scout"}. Restore 25 fatigue and gain two days. Recording still needs the full radius of {distance} tiles.",0,
                    V("camp")!=0||V("days")>9||scout==null||scout.Fatigue<20||!Wood(2,scout.Position)?
                    "One camp per survey. Need two timber near a tired volunteer at least halfway out, on visible ground, with nine or fewer days remaining.":null,
                    scout?.Fatigue>=45?12:4,()=>{
                        SpendNear(n.Id,R.Wood,2,scout!.Position);scout.Fatigue=Math.Max(0,scout.Fatigue-25);
                        s.Set("camp",scout.Id);s.Add("days",2);s.Add("stops",1);
                        return scout.PersonalName+" rested on the survey route.";
                    });
                break;
            }
            case 642 when V("path")!=0&&Person("member") is {} resident:
            {
                int role=V("path");
                b.Offer("switch","Offer a change of calling",
                    $"Confirm {resident.PersonalName}’s first role and invite a fresh reflection on the other. Both bonuses pause.",1,
                    V("study")!=0||resident.Happiness<70||resident.Fatigue>=60||(V("known")&role)!=0?
                    "Needs a new completed role, 70 happiness and fatigue below 60.":null,(V("known")&(3-role))==0?11:0,()=>{
                        s.Set("known",V("known")|role);s.Set("path",3-role);s.Set("study",grade>=3?2:3);s.Add("changes",1);
                        return resident.PersonalName+" began a second reflection.";
                    });
                break;
            }
            case 643 when V("service")>0:
                b.Offer("reroute","Switch the hosted service",
                    "Spend two days of remaining power to change the live directory. Keep the same host and uptime.",0,
                    V("power")<3||V("rerouted")!=0||InstitutionSite(n,V("host"))==null?"Once per connection with a live host and three powered days.":null,
                    V("service")==1&&n.Production[(int)R.Wood]>5?9:0,()=>{
                        s.Set("service",3-V("service"));s.Add("power",-2);s.Set("rerouted",1);s.Add("switches",1);return "The other service is online.";
                    });
                break;
            case 644 when V("policy")>0:
                b.Offer("veto","Suspend the recommendation",
                    "End the active policy early. Sacrifice one unused review to settle up to three dissent. The original decision stays on record.",0,
                    V("dissent")==0||V("orders")==0?"Requires dissent and an unused review.":null,
                    V("dissent")>=3&&n.Treasury<10?14:0,()=>{
                        s.Set("term",0);s.Set("policy",0);s.Add("orders",-1);s.Set("dissent",Math.Max(0,V("dissent")-3));s.Add("vetos",1);
                        return "The engines stood down pending a new recommendation.";
                    });
                break;
            case 645 when V("build")>0:
            {
                var builder=Near(n.Capital).Where(c=>c.Fatigue<=45).MinBy(c=>c.Fatigue);
                b.Offer("lift","Raise the final section early",
                    $"Pay {builder?.PersonalName??"a volunteer"} two gold for a lifting shift. Spend two timber and 18 fatigue to save two days.",2,
                    V("lift")!=0||V("build")<3||builder==null||!Wood(2,n.Capital)?"Once per span. Need a rested volunteer, three days left and two timber.":null,
                    V("build")>=4?9:0,()=>{
                        builder!.Wealth+=2;builder.Fatigue+=18;SpendNear(n.Id,R.Wood,2,n.Capital);
                        s.Set("lift",builder.Id);s.Add("build",-2);s.Add("shifts",1);return builder.PersonalName+" helped raise the span.";
                    });
                break;
            }
            case 646 when V("rings")>0:
            {
                var recipients=Near(n.Capital).Where(c=>c.Fatigue>=20).OrderByDescending(c=>c.Fatigue).Take(2+grade).ToList();
                b.Offer("warm","Give households first call",
                    $"Use four light to restore 15 fatigue to {recipients.Count} nearby residents. Diverts reserves from the industrial grid.",0,
                    V("light")<4||recipients.Count==0?"Need four light and a local volunteer with 20 fatigue.":null,recipients.Count>1?13:2,()=>{
                        foreach(var c in recipients)c.Fatigue-=15;
                        s.Add("light",-4);s.Add("households",recipients.Count);
                        return "Light shared with "+string.Join(", ",recipients.Select(c=>c.PersonalName))+".";
                    });
                break;
            }
            case 647 when V("flight")>0&&V("failed")==0&&Person("founder") is {} captain:
            {
                var relief=Near(captain.Position).Where(c=>c.Id!=captain.Id&&c.Fatigue<=45).MinBy(c=>c.Fatigue);
                b.Offer("relief","Change the flight steward",
                    $"Pay {relief?.PersonalName??"a substitute"} two gold. Extend flight training by one day. Keep the original stores sealed.",2,
                    V("relief")>0||captain.Fatigue<60||V("flight")>=6||relief==null?
                    "Once during a viable trial. Requires a tired steward, a rested local substitute and room for one training day.":null,14,()=>{
                        relief!.Wealth+=2;s.Set("relief",captain.Id);s.Set("founder",relief.Id);s.Add("flight",1);s.Add("handoffs",1);
                        return relief.PersonalName+" took charge of the same manifest.";
                    });
                break;
            }
            case 648 when V("mirror")>0&&InstitutionSite(n,V("mirror")) is {} mirror:
            {
                int index=V("index");
                var scholar=Near(mirror.Position).Where(c=>c.Fatigue<=60).MaxBy(c=>Aptitude(c.Id));
                b.Offer("read","Open the duplicate for study",
                    $"Invite {scholar?.PersonalName??"a reader"} to study one domestic record for eight fatigue. Both hosts retain their copies.",1,
                    V("read")>=index||index<=0||index>State.History.Count||State.History[index-1].Nation!=n.Id||scholar==null||InstitutionSite(n,V("primary"))==null?
                    "One reading per new event, with two working copies and a rested reader near the mirror.":null,9,()=>{
                        Learn(scholar!);scholar!.Fatigue+=8;s.Set("read",index);s.Set("reader",scholar.Id);s.Add("readings",1);
                        return scholar.PersonalName+" studied "+State.History[index-1].Name+".";
                    });
                break;
            }
            case 649 when V("catalogue")>0:
            {
                int band=(Day-1)%3+1,bit=1<<(band-1);
                Note($"Confirmed again on {System.Numerics.BitOperations.PopCount((uint)V("verified"))} of three bands.");
                b.Offer("repeat","Verify tonight’s previous discovery",
                    "Use a second matching window and two timber to teach the finding to a local observer. No new discovery credit.",0,
                    (V("catalogue")&bit)==0||(V("verified")&bit)!=0||V("calibration")>0||!Wood(2,n.Capital)||!Near(n.Capital).Any()?
                    "Need idle instruments, a previously observed band, two nearby timber and a volunteer. Once per band.":null,V("catalogue")==7?10:4,()=>{
                        var observer=Near(n.Capital).MinBy(c=>c.Fatigue)!;SpendNear(n.Id,R.Wood,2,n.Capital);
                        Learn(observer);s.Set("verified",V("verified")|bit);s.Set("observer",observer.Id);
                        return observer.PersonalName+" independently confirmed the signal.";
                    });
                break;
            }
            case 650 when V("vow")>0:
            {
                var learner=Near(n.Capital).OrderBy(c=>c.Age).ThenBy(c=>c.Id).FirstOrDefault();
                Note($"Nominated resident #{V("beneficiary")} · grants {V("grants")} · missed {V("unclaimed")}.");
                b.Offer("nominate","Name a future beneficiary",
                    $"Invite {learner?.PersonalName??"a resident"} to receive a lesson or a household visit on opening. Recheck consent on delivery. Escrow stays intact.",1,
                    learner==null||V("wait")==0||Person("beneficiary")!=null?"Nominate one willing resident before maturity.":null,7,()=>{
                        s.Set("beneficiary",learner!.Id);return learner.PersonalName+" is named in the capsule.";
                    });
                break;
            }
            case 651 when V("service")>0:
                b.Offer("reinforce","Install a second component",
                    "Use a second matching kit to extend a current service by two days. A fresh installation would last three.",0,
                    V("kits")==0||V("service")>2||V("paired")!=0?"One reinforcement per installation. Need a spare kit and at most two days left.":null,
                    V("service")==1&&V("kits")>=2?10:0,()=>{
                        s.Add("kits",-1);s.Add("used",1);s.Add("service",2);s.Set("paired",1);s.Add("reinforced",1);return "Two kits now support the same service.";
                    });
                break;
            case 652 when V("fleet")>0:
                Note($"One unit resting for {V("rest")} more days.");
                b.Offer("rotate","Rest one unit from each mixed shift",
                    "Give transport priority for two days. Only the carrier works. Wear rises by one per day and workshop output pauses.",0,
                    V("rest")!=0||V("work")!=1||V("wear")>6?"Need a mixed fleet with room for two days of wear.":null,
                    V("wear")>=4&&!Wood(1,n.Capital)?11:0,()=>{
                        s.Set("rest",2);s.Add("rotations",1);return "Production support paused for a transport-only rotation.";
                    });
                break;
            case 653 when V("local")==0&&InstitutionSite(n,V("post")) is {} post:
            {
                var residentHere=Near(post.Position).Where(c=>c.Position.DistanceTo(post.Position)<=8&&c.Fatigue<55).MinBy(c=>c.Fatigue);
                b.Offer("depot","Organise a local supply depot",
                    $"Pay {residentHere?.PersonalName??"a local organiser"} two gold to convert one timber near the outpost to two supply days. Adds ten fatigue.",2,
                    V("supply")>5||residentHere==null||!Wood(1,post.Position)?"Need a rested organiser within eight tiles, one nearby timber and room for supplies.":null,
                    V("supply")<=1&&post.Position.DistanceTo(n.Capital)>=32?13:4,()=>{
                        SpendNear(n.Id,R.Wood,1,post.Position);residentHere!.Wealth+=2;residentHere.Fatigue+=10;
                        s.Add("supply",2);s.Add("depots",1);return residentHere.PersonalName+" supplied the outpost locally.";
                    });
                break;
            }
            case 654 when V("term")>0:
                Note($"Shared catalogues {V("published")} · attached to current term {V("report")}.");
                b.Offer("publish","Offer the joint catalogue",
                    "Commit three timber to a joint publication. The partner gains three trust in you only on completion. A lapse wastes the material.",0,
                    V("report")!=0||!Wood(3,n.Capital)?"One publication per active term. Need three timber.":null,10,()=>{
                        SpendNear(n.Id,R.Wood,3,n.Capital);s.Set("report",1);return "The joint catalogue awaits ratification.";
                    });
                break;
            case 655 when V("trial")>0:
            {
                var speaker=Near(n.Capital).Where(c=>c.Happiness<65).MinBy(c=>c.Happiness);
                b.Offer("minority","Invite a dissenting witness",
                    $"Hear {speaker?.PersonalName??"a concerned resident"}. Gain two trust and restore eight happiness, in exchange for one qualifying day. The original deadline stands.",0,
                    V("minority")!=0||speaker==null||V("good")==0?"Need a qualifying day and a willing resident below 65 happiness. Once per trial.":null,
                    V("good")+V("trial")>3&&s.Trust<55?12:0,()=>{
                        s.Add("good",-1);s.Set("minority",speaker!.Id);speaker.Happiness+=8;
                        s.Trust=Math.Min(100,s.Trust+2);s.Add("appeals",1);return speaker.PersonalName+" spoke against the proposed transition.";
                    });
                break;
            }
        }
    }

    private void DeliverFutureGift(Nation n)
    {
        var s=n.Seat;
        int id=s.Read("beneficiary");
        if(id==0)return;
        s.Set("beneficiary",0);
        var c=ScienceFellow(n,id);
        if(c==null){s.Add("unclaimed",1);Minute(n,"Capsule beneficiary","The nominated resident was no longer eligible.");return;}
        if(s.Read("vow")==1)
        {
            if(HasAges)
            {
                var book=c.CareerStudy??=new(){Field=ResearchField.Scholarship};
                book.Work=Math.Min(1000000,book.Work+5);book.TrainedDay=Day;
            }
            else AddExperience(c,3);
        }
        else {c.Fatigue=Math.Max(0,c.Fatigue-25);c.Happiness=Math.Min(100,c.Happiness+5);}
        s.Add("grants",1);Minute(n,"Capsule beneficiary",c.PersonalName+" received the promised benefit.");
    }
}
