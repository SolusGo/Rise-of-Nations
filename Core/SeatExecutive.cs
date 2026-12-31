using E = Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void ExecutiveBoard(Nation n,SeatBoard b)
    {
        switch(n.Seat.Number)
        {
            case 60: PartyCongress(n,b); break;
            case 61: EmergencyMandate(n,b); break;
            case 62: SecurityOffice(n,b); break;
            case 65: CouncilSeals(n,b); break;
        }
    }

    private static void ExecutiveBloc(SeatState s,int group,int change)
    {
        if ((uint)group<8) s.Relations[group]=Math.Clamp(s.Relations[group]+change,-30,30);
    }

    private void PartyCongress(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int dissent=s.Read("dissent"), turn=s.Read("convened"), days=s.Read("term");
        bool open=turn>0;
        // Each represented interest sends a delegation in proportion to its
        // actual adult members. Unorganised residents retain their vote.
        int eligible=0,works=0;
        for(int i=0;i<8;i++)
        {
            int people=s.Census.Members[i];
            eligible+=people;
            int share=(PoliticalInterest)i is PoliticalInterest.Industry or PoliticalInterest.Commerce or PoliticalInterest.Property ? 72 : 44;
            if(s.Factions.TryGetValue(i,out var group) && SeatLaw.Book.TryGetValue(group.Priority,out var bill))
                share+=bill.Gain is E.Industry or E.Construction or E.Trade ? 10 : -10;
            works+=(int)Math.Round(people*Math.Clamp(share+s.Relations[i]/2,10,90)/100d);
        }
        if(eligible==0) { eligible=Trials(n).Count; works=eligible/2; }
        int era=MandateEra(n);
        // Keep the delegate roll fixed during the sitting. Outside pressure can
        // change the next roll, but cannot retroactively add votes to this one.
        if(open&&s.Read("delegates")>0)
        {
            eligible=s.Read("delegates");works=s.Read("worksVotes");
        }
        int social=eligible-works;
        int sponsor=works>social?(int)PoliticalInterest.Industry:(int)PoliticalInterest.Labour;
        int platform=s.Read("programme");
        string line=platform switch {1=>"Public works",2=>"Social provision",3=>"Joint platform",_=>"No resolution"};
        b.Describe("Party congress",$"Works caucus {works} · Social caucus {social} · Dissent {dissent}/10 · Resolutions {s.Read("resolutions")}\n"+
            $"{line} · {days} days left. " + (open ? $"Delegates sit through day {turn}. The minority expects concessions. Rider · {ExecutiveMember(n,s.Read("speaker"))?.PersonalName??"none"}." :
            "Convene delegates before choosing a programme. A joint platform shares the benefits."));
        b.Badge("Broad mandate",s.Read("resolutions")>=3 && s.Read("joint")>0 && dissent<=2);
        if(dissent>=7)b.Warn("The minority threatens to leave congress. Reconcile or negotiate joint terms.");
        b.Offer("caucus","Convene the congress","Open a three-day sitting. An early session costs two authority while the previous platform is still active.",0,
            open?"Already in session.":null,days==0?75:0,()=>
            {
                s.Set("convened",Day+2);s.Set("lateSitting",0);
                s.Set("delegates",eligible);s.Set("worksVotes",works);s.Set("speaker",0);s.Set("rider",0);
                if(days>0)s.Legitimacy=Math.Max(0,s.Legitimacy-2);
                return $"Opened debate with {eligible} delegates.";
            });
        if(open&&s.Read("rider")==0)
        {
            foreach(var person in Trials(n).Where(c=>ExecutiveMember(n,c.Id)!=null&&MandateCivilian(c)&&c.Happiness>=40&&c.Hunger<20).Take(4))
            {
                int side=Interest(person) is PoliticalInterest.Industry or PoliticalInterest.Commerce or PoliticalInterest.Property?1:2;
                string group=side==1?"works":"social";
                int pledge=1+era;
                b.Offer("rider-"+person.Id,$"Hear {person.PersonalName} · {group}",
                    $"Promise a {group} clause. Pass that resolution or a joint platform to restore {pledge} dissent and reward the speaker with five happiness. A broken promise adds three dissent and costs seven happiness.",0,
                    turn<=Day?"No day left for ratification.":null,dissent>=2?80:0,()=>{
                        s.Set("speaker",person.Id);s.Set("rider",side);s.Set("concession",pledge);
                        return "The delegates recorded a "+group+" amendment.";
                    });
            }
        }
        void Pass(string id,int choice,string title,string description,int gold,int priority)
        {
            b.Offer(id,title,description,gold,!open?"Convene a congress first.":null,priority,()=>
            {
                s.Set("convened",0);s.Set("programme",choice);s.Set("term",6);s.Add("resolutions",1);
                if(choice==3)
                {
                    s.Add("joint",1);
                    s.Set("dissent",Math.Max(0,dissent-3));
                    ExecutiveBloc(s,(int)PoliticalInterest.Labour,5);
                    ExecutiveBloc(s,(int)PoliticalInterest.Industry,5);
                }
                else
                {
                    int winner=choice==1?(int)PoliticalInterest.Industry:(int)PoliticalInterest.Labour;
                    int losing=choice==1?social:works;
                    ExecutiveBloc(s,winner,10);
                    ExecutiveBloc(s,choice==1?(int)PoliticalInterest.Labour:(int)PoliticalInterest.Industry,-8);
                    s.Set("dissent",Math.Min(10,dissent+1+4*losing/Math.Max(1,eligible)));
                    if(losing*2>eligible)s.Legitimacy=Math.Max(0,s.Legitimacy-4);
                }
                ResolveCongressPromise(n,choice);
                return $"{title} adopted for six days. Dissent now {s.Read("dissent")}/10.";
            });
        }
        Pass("congress",1,"Works resolution","Construction +12%. Alienates Labour. Overruling a majority costs four authority.",1,
            sponsor==(int)PoliticalInterest.Industry?68:52);
        Pass("social",2,"Welfare resolution","Recovery +12%. Alienates Industry. Overruling a majority costs four authority.",1,
            sponsor==(int)PoliticalInterest.Labour?68:52);
        Pass("compromise",3,"Joint platform","Construction and recovery +6%. Remove three dissent and improve both caucuses’ standing.",5,s.Read("rider")>0?94:dissent>=3?93:42);
        b.Offer("reconcile","Hear minority delegates","Reduce dissent by four. The current platform loses two days.",0,
            dissent==0?"No objections outstanding.":null,dissent>=6 && !open?95:0,()=>
            {
                s.Set("dissent",Math.Max(0,dissent-4));s.Set("term",Math.Max(0,days-2));
                if(days<=2)s.Set("programme",0);
                return "The minority accepted a shorter programme.";
            });
    }

    private void ResolveCongressPromise(Nation n,int resolution)
    {
        var s=n.Seat;int side=s.Read("rider");
        if(side==0)return;
        var person=ExecutiveMember(n,s.Read("speaker"));
        bool kept=resolution==3||resolution==side;
        if(person!=null)
        {
            person.Happiness=Math.Clamp(person.Happiness+(kept?5:-7),0,100);
            ExecutiveBloc(s,(int)Interest(person),kept?4:-6);
        }
        s.Set("dissent",Math.Clamp(s.Read("dissent")+(kept?-s.Read("concession"):3),0,10));
        s.Add(kept?"kept":"broken",1);
        ExecutiveRecord(n,"Congress amendment",kept?"The resolution included the promised clause.":"The session ended without the promised clause.",person?.Id??0,kept?2:-3);
        s.Set("speaker",0);s.Set("rider",0);
    }

    private static int ExecutiveNeeds(Nation n) =>
        (n.MealCoverage<.95f || n.Seat.Census.Hungry>0?1:0) +
        (n.CrowdedDays>0 || n.Seat.Census.Unhoused>0?2:0) +
        (n.SeatLostDay>0 || n.MissedPay is {Count:>0}?4:0);

    private void EmergencyMandate(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int needs=ExecutiveNeeds(n), powers=s.Read("powers"), expiry=s.Read("expires"), strain=s.Read("strain");
        bool prepared=s.Read("prepared")!=0, active=powers!=0;
        int era=MandateEra(n);
        string office=powers switch {1=>"Food relief",2=>"Reconstruction",4=>"Continuity of service",_=>"Civil administration"};
        b.Describe("Emergency mandate",$"{office} · {(active?$"Review day {expiry}":"Ordinary powers")} · Strain {strain}/10 · Plans {(prepared?"ready":"absent")}\n"+
            $"Food {((needs&1)!=0?"short":"secure")} · Housing {((needs&2)!=0?"short":"secure")} · Payroll or capital {((needs&4)!=0?"at risk":"secure")}\n"+
            "Strain rises daily, faster when no crisis remains. Every two strain cost one happiness. Civilian administration clears two strain per day.");
        b.Badge("Return to civil administration",s.Read("resolved")>=2 && !active && strain==0);
        if(strain>=7)b.Warn("Emergency administration has exhausted support. Surrender powers or await civilian recovery.");
        b.Offer("prepare","Prepare contingency plans","The next mandate costs two less strain on activation.",2,
            prepared?"Plans ready.":active?"End the mandate first.":null,needs==0?65:38,()=>
            {s.Set("prepared",1);return "A contingency plan is ready.";});
        void Grant(string id,int mode,string name,string detail)
        {
            bool urgent=(needs&mode)!=0;
            b.Offer(id,name,detail+" Three days. A declaration without matching hardship adds two extra strain.",3,
                active?"Already exercising emergency powers.":strain>=5?"Allow civilian recovery first.":null,
                urgent?84:needs==4 && mode==2?52:0,()=>
                {
                    s.Set("powers",mode);s.Set("prepared",0);s.Set("expires",Day+3);s.Set("paid",0);
                    s.Set("cause",needs&mode);s.Set("strain",Math.Min(10,strain+(prepared?0:2)+(urgent?0:2)));
                    return $"{name} authorised until day {Day+3}.";
                });
        }
        Grant("relief",1,"Food relief","Harvest +18%, hauling +8%.");
        Grant("works",2,"Reconstruction","Housebuilding +20%, repairs +15%.");
        Grant("continuity",4,"Continuity of service","Emergency repairs +12%, influence +10%. Intended for a lost capital or pay crisis.");
        if(active)
        {
            var people=Trials(n);
            var recipient=people.Where(c=>powers switch{1=>c.Hunger>=12,2=>c.Home==0,_=>c.UnpaidServiceDays>0})
                .OrderByDescending(c=>powers==1?c.Hunger:powers==4?c.UnpaidServiceDays:-c.Wealth).ThenBy(c=>c.Id).FirstOrDefault();
            int benefit=2+era;
            if(powers==1)
            {
                var meal=CollectiveMeal(n,recipient,0);
                b.Offer("portion","Deliver an emergency meal",
                    $"Give {recipient?.PersonalName??"one hungry resident"} one local serving. Reduce hunger by twelve, raise happiness by three and cut strain by {1+era/2}.",
                    0,meal.Reason,87,()=>{
                        string note=CollectiveServe(n,recipient!,meal.Store,meal.Kind,"portions");
                        s.Set("strain",Math.Max(0,strain-1-era/2));
                        ExecutiveRecord(n,"Food relief",note,recipient!.Id);
                        return note;
                    });
            }
            else
            {
                int scale=powers==4?2:1;
                b.Offer("hardship","Issue hardship assistance",
                    $"Pay {recipient?.PersonalName??"an affected citizen"} a grant of {benefit*scale} gold and restore six happiness. Existing pay claims and housing needs remain outstanding. Once per mandate.",
                    benefit*scale,recipient==null?"No eligible household in this review.":s.Read("paid")==1?"Grant already made.":null,86,()=>{
                        recipient!.Wealth+=Policy(n.Id).ActionGold("hardship",benefit*scale);
                        recipient.Happiness=Math.Min(100,recipient.Happiness+6);s.Set("paid",1);s.Add("grants",1);
                        ExecutiveRecord(n,"Emergency grant",recipient.PersonalName+" received temporary assistance.",recipient.Id,2);
                        return "The contingency grant reached the claimant.";
                    });
            }
        }
        b.Offer("renew","Renew emergency powers","Extend three days. Add three strain and lose five authority.",4,
            !active || expiry<=Day?"No current mandate.":(needs&powers)==0?"The hardship covered by this mandate has ended.":expiry-Day>1?"Only available at the final review.":strain>5?"Support exhausted.":null,
            88,()=>
            {
                s.Add("expires",3);s.Add("strain",3);s.Add("renewals",1);s.Legitimacy=Math.Max(0,s.Legitimacy-5);
                return "Powers renewed for three days.";
            });
        b.Offer("surrender","Surrender powers","End emergency bonuses. Relieve three strain. Resolving the original hardship earns authority.",0,
            !active?"Ordinary administration is in force.":null,(needs&powers)==0 || strain>=6?99:0,()=>
            {
                bool resolved=s.Read("cause")!=0 && (needs&s.Read("cause"))==0;
                s.Set("powers",0);s.Set("strain",Math.Max(0,strain-3));s.Add("releases",1);
                if(resolved){s.Add("resolved",1);s.Legitimacy=Math.Min(100,s.Legitimacy+6);}
                return resolved?"Civilian authority restored after recovery.":"Civilian administration restored.";
            });
    }

    private Citizen? ExecutiveMember(Nation n,int id) =>
        id==n.Leader?.Citizen ? null : Competitor(n,id) is { AgentMission:0 } person ? person : null;

    private void SecurityOffice(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int staff=s.Read("staff"), inspectors=s.Read("inspectors"), load=s.Read("strain"), backlog=s.Read("backlog");
        int patrols=staff-inspectors;
        var people=Trials(n);
        var hire=people.FirstOrDefault(c=>c.Id!=n.Leader?.Citizen && c.AgentMission==0 &&
            c.Id!=s.Read("guard0") && c.Id!=s.Read("guard1") && c.Id!=s.Read("guard2"));
        var roster=new System.Text.StringBuilder();
        for(int i=0;i<staff && i<3;i++)
        {
            var c=ExecutiveMember(n,s.Read("guard"+i));
            roster.AppendLine($"{c?.Name??"Vacant"} · {(i<inspectors?"Oversight":"Public protection")}");
        }
        b.Describe("Security assignments",$"Protection {patrols} · Oversight {inspectors} · Workload {load}/10 · Complaints {backlog}/10\n"+
            roster+"Each patrol adds one complaint per day. Every two complaints cost one happiness. A workload of nine suspends protection until you rotate shifts.");
        b.Badge("Accountable service",s.Read("balanced")>=6 && backlog<=2);
        if(backlog>=7 || load>=9)b.Warn("Complaints or exhaustion are disrupting the service. Assign an inspector and rotate staff.");
        b.Offer("recruit","Recruit an officer",hire==null?"Requires an available adult.":$"{hire.Name} takes a part-time public protection assignment.",3,
            staff>=3?"All three posts are filled.":hire==null?"No candidate available.":null,staff<2?91:34,()=>
            {s.Set("guard"+staff,hire!.Id);s.Add("staff",1);return $"{hire.Name} joined the protection detail.";});
        b.Offer("oversight","Transfer to oversight","Move one patrol officer to oversight. Clear up to two complaints per inspector per day.",0,
            patrols<1?"No patrol officer to transfer.":null,backlog>=5 || inspectors==0 && staff>1?88:0,()=>
            {s.Add("inspectors",1);return "An officer joined the complaints review.";});
        b.Offer("patrol","Transfer to protection","Redeploy an inspector. Gain 5% repairs and 4% fortification per active patrol.",0,
            inspectors<1?"No inspector to transfer.":null,backlog<=1 && (patrols==0 || inspectors>1)?77:0,()=>
            {s.Add("inspectors",-1);return "An inspector returned to patrol duty.";});
        b.Offer("rest","Rotate shifts","Suspend active duty until the next review. Reduce workload by seven.",0,
            load==0?"No fatigue to clear.":null,load>=7?100:0,()=>
            {s.Set("strain",Math.Max(0,load-7));s.Set("offDuty",1);return "The detail took a recovery day.";});
        int reach=18+12*MandateEra(n);
        var inspector=inspectors>0?ExecutiveMember(n,s.Read("guard0")):null;
        var patrol=patrols>0?ExecutiveMember(n,s.Read("guard"+inspectors)):null;
        foreach(var town in VotingTowns(n).Where(t=>t.Residents>0).OrderBy(t=>t.Loyalty).Take(3))
        {
            string? block=inspector==null||patrol==null?"Assign both an inspector and a patrol.":load>=8||s.Read("offDuty")!=0?"Rotate the exhausted detail.":
                patrol.Position.DistanceTo(town.Center)>reach?$"No assigned patrol within {reach} tiles.":s.Read("patrolEnd")>0?$"Review under way through day {s.Read("patrolEnd")}.":null;
            b.Offer("review-"+town.Id,"Independent review · "+town.Name,
                $"Assign {patrol?.PersonalName??"a patrol"} and {inspector?.PersonalName??"an inspector"} for two days. Retain both roles and keep the patrol within {reach} tiles. Success clears three complaints and gains five local loyalty. Interrupted reviews add two complaints.",
                2,block,town.Loyalty<70?86:0,()=>{
                    s.Set("patrolEnd",Day+2);s.Set("warden",patrol!.Id);s.Set("examiner",inspector!.Id);s.Set("district",town.Id);
                    return "A civilian oversight visit was scheduled in "+town.Name+".";
                });
        }
    }

    private void CouncilSeals(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int count=s.Read("councillors"), first=s.Read("seal0"), second=s.Read("seal1"), chair=6-first-second;
        int rivalry=s.Read("rivalry");
        var candidate=Trials(n).FirstOrDefault(c=>c.Id!=n.Leader?.Citizen && c.AgentMission==0 &&
            c.Id!=s.Read("member0") && c.Id!=s.Read("member1"));
        string Person(int i)=>ExecutiveMember(n,s.Read("member"+i))?.Name??"Vacant";
        bool balanced=first==2 && second==2;
        b.Describe("Council of six seals",$"{n.Leader?.Name??"President"} · {chair} votes\n{Person(0)} · {first} votes · Public works\n"+
            $"{Person(1)} · {second} votes · Education\nRivalry {rivalry}/10 · Sessions {s.Read("sessions")} · Active programme {s.Read("term")} days\n"+
            "A session needs both councillors. Give each at least one vote. Any office with four votes can dominate the council.");
        b.Badge("Three equal voices",s.Read("joint")>=2 && balanced && rivalry<5);
        if(rivalry>=7)b.Warn("Councillors are blocking the agenda. Mediate and restore balanced voting rights.");
        b.Offer("appoint","Appoint a councillor",candidate==null?"Recruit another adult.":$"{candidate.Name} takes one presidential vote and the {(count==0?"works":"education")} brief.",2,
            count>=2?"Both seats filled.":candidate==null?"No eligible resident.":null,99,()=>
            {
                s.Set("member"+count,candidate!.Id);s.Set("seal"+count,1);s.Add("councillors",1);
                return $"{candidate.Name} entered the council.";
            });
        for(int i=0;i<2;i++)
        {
            int slot=i, votes=i==0?first:second;
            string name=Person(i);
            b.Offer("delegate-"+i,"Delegate to "+name,"Transfer one presidential vote. The president must retain one.",0,
                i>=count?"Appoint a councillor first.":chair<=1?"The president needs a vote.":null,votes<2?88:0,()=>
                {s.Add("seal"+slot,1);return $"{name} received one vote.";});
            b.Offer("recall-"+i,"Recall from "+name,"Return one vote to the president. Add one rivalry.",0,
                votes<=1?"A councillor must retain one vote.":null,votes>2?86:0,()=>
                {s.Add("seal"+slot,-1);s.Set("rivalry",Math.Min(10,rivalry+1));return $"{name} relinquished one vote.";});
        }
        b.Offer("session","Hold executive session","Five-day programme. Each vote gives 4% to its office’s field. The president favours influence.",3,
            count<2?"Appoint both councillors.":rivalry>=7?"Break the deadlock first.":s.Read("term")>0?"A programme is active.":null,72,()=>
            {
                s.Set("term",5);s.Add("sessions",1);
                s.Set("works",first);s.Set("schools",second);s.Set("chair",chair);
                if(balanced)s.Add("joint",1);
                else s.Set("rivalry",Math.Min(10,rivalry+2));
                for(int i=0;i<2;i++)
                    if(ExecutiveMember(n,s.Read("member"+i)) is {} c)
                        ExecutiveBloc(s,(int)Interest(c),s.Read("seal"+i)*3);
                return $"Programme carried · Influence {chair*4}% · Construction {first*4}% · Research {second*4}%.";
            });
        b.Offer("mediate","Mediate a dispute","Reduce rivalry by five. The president gives up three authority.",0,
            rivalry==0?"No dispute.":null,rivalry>=5?100:0,()=>
            {s.Set("rivalry",Math.Max(0,rivalry-5));s.Legitimacy=Math.Max(0,s.Legitimacy-3);return "Mediation completed.";});
        if(count==2&&s.Read("term")>0&&s.Read("sponsor")==0&&s.Read("lastMotion")!=s.Read("sessions"))
        {
            for(int i=0;i<2;i++)
            {
                int slot=i,kind=i==0?2:1;
                var member=ExecutiveMember(n,s.Read("member"+i));
                int votes=chair+s.Read("seal"+i);
                int time=3+MandateEra(n);
                string objective=i==0?"complete one new building":"complete one new discovery";
                b.Offer("motion-"+i,"Sponsor "+Person(i),
                    $"President and councillor hold {votes}/6 votes. Bind the programme to {objective} in {time} days. Success cuts rivalry by three and earns five authority. Failure adds four rivalry and costs three trust.",
                    2,member==null?"The councillor has left office.":votes<4?"The opposing bloc can veto this motion. Redistribute the seals.":null,
                    i==0&&ReviewSites(n.Id).Any(site=>site.Nation==n.Id&&!site.Complete&&site.Health>0)||i==1&&n.Research.Queue.Count>0?75:0,()=>{
                        s.Set("sponsor",member!.Id);s.Set("brief",kind);s.Set("pledged",DevelopmentOutput(n,kind)+1);
                        s.Set("voteEnd",Day+time);s.Set("extendedMotion",0);s.Set("lastMotion",s.Read("sessions"));
                        return $"{Person(slot)} carried a motion by {votes} votes.";
                    });
            }
        }
        if(s.Read("sponsor")!=0)
        {
            string target=s.Read("brief")==2?"buildings":"discoveries";
            b.Offer("retract","Withdraw the council motion",
                $"Due day {s.Read("voteEnd")} · {DevelopmentOutput(n,s.Read("brief"))}/{s.Read("pledged")} {target}. Withdraw early for two rivalry and two authority.",
                0,null,0,()=>{s.Set("sponsor",0);s.Set("rivalry",Math.Min(10,rivalry+2));s.Legitimacy=Math.Max(0,s.Legitimacy-2);return "Motion withdrawn.";});
        }
    }

    private void ExecutiveDay(Nation n)
    {
        var s=n.Seat;
        void Reduce(string key,int amount)=>s.Set(key,Math.Max(0,s.Read(key)-amount));
        switch(s.Number)
        {
            case 60:
                if(s.Read("term")>0)
                {
                    Reduce("term",1);
                    if(s.Read("term")==0)s.Set("programme",0);
                }
                if(s.Read("convened")>0 && Day>s.Read("convened"))
                {
                    ResolveCongressPromise(n,0);
                    s.Set("convened",0);s.Set("dissent",Math.Min(10,s.Read("dissent")+2));
                    Minute(n,"Adjournment","Congress dispersed without a resolution.",-2);
                }
                break;
            case 61:
                if(s.Read("powers")==0){Reduce("strain",2);break;}
                if(Day>=s.Read("expires"))
                {
                    s.Set("powers",0);
                    ExecutiveRecord(n,"Sunset clause","Extraordinary powers expired. Ordinary administration resumed.",trust:-2);
                }
                else s.Set("strain",Math.Min(10,s.Read("strain")+((ExecutiveNeeds(n)&s.Read("powers"))==0?2:1)));
                break;
            case 62:
            case 65:
            {
                bool security=s.Number==62;
                string prefix=security?"guard":"member", key=security?"staff":"councillors";
                int count=Math.Clamp(s.Read(key),0,security?3:2);
                int inspectors=Math.Clamp(s.Read("inspectors"),0,count);
                // Compact from the end. A vacated councillor's votes return to
                // the president, and a departing inspector takes no patrol with them.
                for(int i=count-1;i>=0;i--)
                {
                    if(ExecutiveMember(n,s.Read(prefix+i))!=null)continue;
                    if(i<inspectors)inspectors--;
                    for(int j=i;j<count-1;j++)
                    {
                        s.Set(prefix+j,s.Read(prefix+(j+1)));
                        if(!security)s.Set("seal"+j,s.Read("seal"+(j+1)));
                    }
                    count--;
                    s.Set(prefix+count,0);
                    if(!security)s.Set("seal"+count,0);
                    Minute(n,security?"Security vacancy":"Council vacancy","A serving member left office. A replacement is needed.");
                }
                s.Set(key,count);
                if(security)
                {
                    s.Set("inspectors",inspectors);
                    if(s.Read("patrolEnd")>0)
                    {
                        var town=MandateTown(n,s.Read("district"));
                        var officer=ExecutiveMember(n,s.Read("warden"));
                        bool assigned=town!=null&&town.Residents>0&&officer!=null&&s.Read("offDuty")==0&&s.Read("strain")<9&&
                            officer.Position.DistanceTo(town.Center)<=18+12*MandateEra(n)&&
                            Enumerable.Range(0,inspectors).Any(i=>s.Read("guard"+i)==s.Read("examiner"))&&
                            Enumerable.Range(inspectors,count-inspectors).Any(i=>s.Read("guard"+i)==s.Read("warden"));
                        if(!assigned||Day>=s.Read("patrolEnd"))
                        {
                            s.Set("patrolEnd",0);
                            if(assigned){MandateLoyalty(town!,5);Reduce("backlog",3);s.Add("visits",1);}
                            else s.Set("backlog",Math.Min(10,s.Read("backlog")+2));
                            ExecutiveRecord(n,"Public oversight",assigned?town!.Name+" confirmed a joint patrol visit.":"The review was interrupted. Two new complaints were filed.",s.Read("examiner"),assigned?2:-1);
                        }
                    }
                    if(s.Read("offDuty")!=0){s.Set("offDuty",0);break;}
                    if(count==0){Reduce("strain",1);break;}
                    int guards=count-inspectors;
                    s.Set("strain",Math.Min(10,s.Read("strain")+1));
                    s.Set("backlog",Math.Clamp(s.Read("backlog")+guards-2*inspectors,0,10));
                    if(guards>0 && inspectors>0 && s.Read("strain")<9)s.Add("balanced",1);
                }
                else
                {
                    if(s.Read("term")>0)Reduce("term",1);
                    if(s.Read("sponsor")>0)
                    {
                        bool serving=s.Read("member0")==s.Read("sponsor")||s.Read("member1")==s.Read("sponsor");
                        bool passed=serving&&DevelopmentOutput(n,s.Read("brief"))>=s.Read("pledged");
                        if(passed||!serving||Day>=s.Read("voteEnd"))
                        {
                            if(passed){Reduce("rivalry",3);s.Legitimacy=Math.Min(100,s.Legitimacy+5);s.Add("fulfilled",1);}
                            else s.Set("rivalry",Math.Min(10,s.Read("rivalry")+4));
                            ExecutiveRecord(n,"Council motion",passed?"The programme met the councillor’s commitment.":"The council failed to honour a sponsored resolution.",s.Read("sponsor"),passed?2:-3);
                            s.Set("sponsor",0);
                        }
                    }
                    if(count<2)break;
                    int first=s.Read("seal0"),second=s.Read("seal1");
                    if(Math.Max(6-first-second,Math.Max(first,second))>=4)
                        s.Set("rivalry",Math.Min(10,s.Read("rivalry")+2));
                    else if(first==2 && second==2)Reduce("rivalry",1);
                }
                break;
            }
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void ExecutiveEffects(SeatState s,Action<E,float> change)
    {
        switch(s.Number)
        {
            case 60:
                change(E.Happiness,-s.Read("dissent")/2);
                if(s.Read("programme") is 1 or 3)change(E.Construction,s.Read("programme")==1?.12f:.06f);
                if(s.Read("programme") is 2 or 3)change(E.Recovery,s.Read("programme")==2?.12f:.06f);
                break;
            case 61:
                if(s.Read("powers")==1){change(E.Harvest,.18f);change(E.Hauling,.08f);}
                if(s.Read("powers")==2){change(E.Housebuilding,.20f);change(E.Repairs,.15f);}
                if(s.Read("powers")==4){change(E.Repairs,.12f);change(E.Influence,.10f);}
                change(E.Happiness,-s.Read("strain")/2);
                break;
            case 62:
                change(E.Happiness,-s.Read("backlog")/2);
                if(s.Read("offDuty")!=0 || s.Read("strain")>=9)break;
                int patrols=s.Read("staff")-s.Read("inspectors");
                change(E.Repairs,.05f*patrols);
                change(E.Fortification,.04f*patrols);
                break;
            case 65 when s.Read("term")>0:
                change(E.Influence,.04f*s.Read("chair"));
                change(E.Construction,.04f*s.Read("works"));
                change(E.Research,.04f*s.Read("schools"));
                break;
        }
    }
}
