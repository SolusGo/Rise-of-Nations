using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Keep Timeless independent of AgeBook. The political service grows from
    // oral messages to written orders, print, national networks and automation.
    private int MandateEra(Nation n)=>CurrentAge(n.Id) switch {0=>2,<=4=>0,<=8=>1,<=10=>2,<=13=>3,_=>4};
    private static readonly string[] MandateBranches=["Vacant","Army","Navy","Guard"];
    private static readonly string[] MandateGrievances=["","army","navy","guard"];
    private static readonly Resource[] MandateGoods=[Resource.Food,Resource.Food,Resource.Wood,Resource.Stone];
    private Settlement? MandateTown(Nation n,int id)=>id>0 && State.Settlements.TryGetValue(id,out var t) &&
        t.Nation==n.Id && t.AbandonedDay==null && t.OccupyingNation==null?t:null;
    private static void MandateLoyalty(Settlement t,int amount)=>t.Loyalty=Math.Clamp(t.Loyalty+amount,0,100);
    private static void MandateRelation(SeatState s,int i,int amount)=>s.Relations[i]=Math.Clamp(s.Relations[i]+amount,-30,30);
    private static bool MandateCivilian(Citizen c)=>c.Unit==null && !c.Reserved && c.AgentMission==0 && c.Embarked==0;
    private static int MandateQuota(Nation n,int shift)=>1+Math.Min(12,n.Seat.Census.Adults/(shift==1?8:20));
    private static int MandateNeed(Nation n,int issue)=>issue switch
    {
        1=>(int)Math.Round(100*n.MealCoverage),
        2=>(int)Math.Floor(Math.Min(n.Treasury,999900)),
        _=>Math.Max(0,n.Seat.Census.Adults-n.Seat.Census.Unhoused)
    };

    private void MandateDay(Nation n)
    {
        var s=n.Seat;var c=s.Census;
        int era=MandateEra(n);
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Move(string key,int delta,int max)=>Set(key,Math.Clamp(R(key)+delta,0,max));
        void Report(string title,string text,int impact)=>Minute(n,title,text,impact);
        void Leg(int amount)=>s.Legitimacy=Math.Clamp(s.Legitimacy+amount,0,100);
        MandateOpeningReview(n,era);
        switch(s.Number)
        {
            case 67:
            {
                int support=s.Read("fervour",65);
                int delta=(R("forum")>0?4:0)+(c.Hungry==0 && n.MealCoverage>=.95f?1:-3)-R("cadres");
                Set("fervour",Math.Clamp(support+delta,0,100));
                Move("forum",-1,8);
                if(R("cadres")>0 && R("fervour")>=50)s.Add("settled",1);
                if(R("fervour")<25){Leg(-3);MandateRelation(s,(int)PoliticalInterest.Labour,-3);}
                break;
            }
            case 68:
            {
                int chair=R("chair");
                if(chair==0)break;
                Move("tenure",1,12);
                if(R("mandateNext")>0&&(R("tenure")>4||ActiveMandateCivilian(n,R("mandateWitness"))==null))
                    SettleCommandPact(n,0);
                bool sea=State.Vessels.Values.Any(v=>v.Nation==n.Id);
                for(int i=1;i<=3;i++)
                {
                    bool service=i==1?c.Members[(int)PoliticalInterest.Officers]>0:i==2?sea:c.Veterans>0;
                    Move(MandateGrievances[i],i==chair?-2:service?2:1,12);
                }
                if(R("tenure")>4){Leg(-2);MandateRelation(s,(int)PoliticalInterest.Officers,-4);}
                break;
            }
            case 69:
            {
                int exposure=R("watch"),loss=Math.Max(0,exposure-(R("warrant")>0?3:1));
                Move("warrant",-1,9);
                Move("protests",loss>0?loss:-1,10);
                if(loss>0){s.Trust=Math.Max(0,s.Trust-loss);MandateRelation(s,(int)PoliticalInterest.Commerce,-loss);}
                if(exposure>=2 && s.Trust>=50 && R("protests")<=3)s.Add("confidence",1);
                break;
            }
            case 70:
            {
                int load=0,free=0;
                for(int i=0;i<3;i++)
                {
                    string key="mandateTown"+i;
                    if(MandateTown(n,R(key))==null)Set(key,0);else free++;
                }
                Set("autonomy",free);
                bool Chartered(int id)=>id==R("mandateTown0")||id==R("mandateTown1")||id==R("mandateTown2");
                int host=R("mandateHost"),outpost=R("mandateOutpost");
                if(host!=0&&(!Chartered(host)||Chartered(outpost)||MandateTown(n,outpost)==null))
                {
                    Set("mandateHost",0);Set("mandateOutpost",0);Set("relayDays",0);
                    Report("Registry partnership ended","The districts no longer share a valid charter arrangement.",-3);
                }
                foreach(var t in VotingTowns(n))
                {
                    if(Chartered(t.Id))
                    {MandateLoyalty(t,t.Loyalty<75?2:0);continue;}
                    if(t.Id==R("mandateOutpost")&&R("relayDays")>0)
                    {
                        MandateLoyalty(t,1);Move("relayDays",-1,7);
                        if(R("relayDays")==0)
                        {
                            s.Add("relays",1);Set("mandateHost",0);Set("mandateOutpost",0);
                            Report("Registry partnership",t.Name+" completed its shared administrative term.",3);
                        }
                        continue;
                    }
                    load+=1+(t.CapitalAccess?0:2)+(int)t.Tier/2;
                    if(R("strain")>=10)MandateLoyalty(t,-3);
                }
                Move("strain",load-(1+era)-(R("circuit")>0?5:0),20);
                Move("circuit",-1,8);
                if(free>0 && R("strain")==0)s.Add("stable",1);
                break;
            }
            case 71 when R("mandateWard")!=0:
            {
                if(MandateTown(n,R("mandateWard")) is not {} t)
                {
                    Set("mandateWard",0);Set("aid",0);Set("petition",0);
                    Report("Broken guarantee","The protectorate lost jurisdiction over its ward.",-5);
                    break;
                }
                bool supplied=R("aid")>0;
                MandateLoyalty(t,supplied?3:-2);
                Move("aid",-1,12);
                Move("petition",1+(supplied?0:2)+(t.Loyalty>=75?1:0),15);
                if(R("petition")>=10)MandateLoyalty(t,-5);
                break;
            }
            case 72:
            {
                int code=R("forms"),requests=2+Math.Min(12,c.Adults/25+s.Statutes.Count/3);
                bool bypass=R("waiver")>0;
                int cleared=Math.Min(R("delays")+requests,1+code*(2+era)+(bypass?6:0));
                Move("delays",requests-cleared,40);
                Move("graft",bypass?4:code==0 || R("delays")>6?1:-1,20);
                Move("waiver",-1,5);
                if(R("delays")+R("graft")+R("sealedFiles")==0)s.Add("clean",1);
                if(R("graft")>=10){Leg(-2);MandateRelation(s,(int)PoliticalInterest.Industry,-2);}
                break;
            }
            case 73 when R("member")>0:
            {
                int group=R("member")-1;
                bool statute=s.Statutes.ContainsKey(R("demand"));
                if(statute || R("accord")<=1 || c.Members[group]==0)
                {
                    bool kept=statute || R("funded")==1;
                    if(R("mandateSpeaker")!=0)
                    {
                        var speaker=Competitor(n,R("mandateSpeaker"));
                        if(statute&&speaker!=null)
                        {
                            s.Add("jointLaws",1);
                            MandateCredit(n,speaker,"Represented the caucus on "+SeatLaw.Book[R("demand")].Name+".");
                            Report("Joint committee","The court enacted the caucus programme.",6);
                        }
                        else Report("Withdrawn endorsement","The named speaker could not attest an enacted settlement.",-4);
                        Set("mandateSpeaker",0);
                    }
                    if(kept)s.Add("unions",1);
                    MandateRelation(s,group,kept?14:-18);
                    Move("estranged",kept?-2:5,12);
                    Set("member",0);Set("accord",0);Set("funded",0);
                    Report("Unity convention",kept?$"{(PoliticalInterest)group} accepted the settlement.":"The delegation walked out over its unfulfilled compact.",kept?4:-6);
                }
                else Move("accord",-1,9);
                break;
            }
            case 74 when R("shift")>0:
            {
                int shift=R("shift");
                var item=MandateGoods[shift];
                Set("output",Math.Min(1000000,R("output")+(int)Math.Clamp(n.Production[(int)item]*100,0,1000000)));
                Move("days",-1,4);
                if(R("days")>0)break;
                bool met=R("output")>=100*R("goal");
                bool supplied=!met&&R("reserveUnits")>0&&R("output")+100*R("reserveUnits")>=100*R("goal");
                if(met)s.Add("deliveries",1);
                if(supplied)s.Add("rescues",1);
                Move("scarcity",met?-2:supplied?0:3,12);
                Report("Dispatch ledger",$"{item} · {R("output")/100f:0.##} produced against {R("goal")}. "+
                    (met?"Quota met.":supplied?"Reserves covered a production shortfall.":"Distribution fell short."),met?2:supplied?0:-3);
                Set("reserveUnits",0);
                Set("shift",R("nextShift"));Set("nextShift",0);Set("days",R("shift")==0?0:3);
                Set("goal",MandateQuota(n,R("shift")));Set("output",0);
                break;
            }
            case 75:
                if(R("hearing")>0)
                {
                    Move("hearing",-1,8);Move("writs",1,6);Move("censure",-1,12);
                }
                if(R("censure")>=8)Leg(-2);
                if(R("extraDay")>0 && R("extraDay")<Day)
                {
                    if(s.Legislated==R("extraDay"))s.Add("expedited",1);
                    else Report("Adjournment","The additional sitting closed without a vote.",-1);
                    Set("extraDay",0);
                }
                // On the normal legislative review day let an automated
                // president spend a writ only after a first successful vote.
                // The ordinary law review can then consider a second bill.
                if((n.Computer || s.DelegateActions && s.DelegateLaws) && n.Leader!=null &&
                    Day>s.Founded+3 && (Day+n.Id)%7==0 && s.Acted<Day && R("writs")>=2 &&
                    R("censure")<=3 && R("mandateReader")==0 && s.Trust>=50 && n.Treasury>=s.Reserve+25)
                    ConsiderLaws(n);
                break;
            case 76 when R("mandateViceroy")!=0:
            {
                var officer=ServingDirector(n,R("mandateViceroy"));
                var t=MandateTown(n,R("mandateProvince"));
                if(officer==null || t==null)
                {
                    CloseMandateSurety(s);
                    Set("mandateViceroy",0);Set("mandateProvince",0);Set("grace",0);Set("quota",0);
                    Report("Vacant viceroyalty","The commission expired. The next viceroy inherits the provincial debts.",-2);break;
                }
                if(R("grace")>0){Move("grace",-1,6);MandateLoyalty(t,1);break;}
                int due=R("quota"),paid=Math.Min(due,(int)Math.Max(0,officer.Wealth-1));
                if(paid>0)
                {
                    officer.Wealth-=paid;n.Store(Resource.Gold,paid,float.PositiveInfinity);s.Add("receipts",paid);
                }
                paid+=PayMandateSurety(n,due-paid);
                Move("arrears",due-paid,30);
                if(due>1 || paid<due)MandateLoyalty(t,-2);
                if(R("arrears")>=6)Leg(-2);
                break;
            }
            case 77:
            {
                if(R("election")==0)
                {
                    if(Day-s.Read("poll",s.Founded)>6)Move("unrest",1,15);
                    break;
                }
                Move("election",-1,6);
                if(R("election")>0)break;
                var challenger=ServingDirector(n,R("mandateRival"));
                int eligible=0,votes=0,unrestricted=0,challengerGroup=challenger==null?-1:(int)Interest(challenger);
                for(int i=0;i<8;i++)
                {
                    int count=c.Members[i];
                    if(count==0)continue;
                    int backing=(int)(c.Mood[i]/count)+(n.Ministry.Approval-50)/2+s.Relations[i]-R("unrest")*2;
                    if(challengerGroup==i)backing-=12;
                    votes+=(int)Math.Round(count*Math.Clamp(backing+R("filter")*10-R("debate")*5,0,100)/100d);
                    unrestricted+=(int)Math.Round(count*Math.Clamp(backing-R("debate")*5,0,100)/100d);
                    eligible+=count;
                }
                bool elected=challenger!=null&&eligible>0&&votes*2<=eligible&&DesignateSuccessor(n.Id,challenger.Id,true)==null;
                var observer=ActiveMandateCivilian(n,R("mandateObserver"));
                bool observed=observer!=null&&challenger!=null&&eligible>0&&n.Leader!=null;
                Set("ballots",eligible);Set("reportedVotes",votes);Set("openVotes",observed?unrestricted:0);
                Set("witnessed",observed?1:0);Set("claimant",observed?challenger!.Id:0);
                Set("countTerm",observed?n.Leader!.Sequence:0);Set("discrepancy",observed&&unrestricted!=votes?1:0);
                Set("mandateObserver",0);
                if(observed)
                {
                    MandateCredit(n,observer!,"Attested the independent election count.");
                    if(votes==unrestricted)Report("Ballot certified","The independent count matched the official tally.",2+era);
                    else {Move("unrest",4,15);Report("Disputed count",$"The open tally showed {unrestricted} executive votes against {votes} reported.",-3);}
                }
                if(challenger!=null)s.Add("contests",1);
                Move("unrest",R("filter")*2-2-R("debate")*3+(challenger==null?4:0),15);
                Set("poll",Day);Set("filter",0);Set("debate",0);Set("mandateRival",0);
                Report("Managed election",$"{votes} of {eligible} backed the executive. "+(elected?$"{challenger!.PersonalName} enters office as deputy.":"The executive retains control."),elected?3:1);
                break;
            }
            case 78 when R("pledge")>0:
            {
                int result=MandateNeed(n,R("pledge"));
                bool changed=n.Leader?.Citizen!=R("mandateMaker");
                var inspector=ActiveMandateCivilian(n,R("mandateInspector"));
                if(R("mandateInspector")>0)
                    Set("streak",result>=R("target")&&inspector!=null?Math.Min(2,R("streak")+1):0);
                if(!changed && Day<R("deadline"))break;
                bool kept=!changed&&result>=R("target")&&(R("mandateInspector")==0||R("streak")==2);
                if(R("mandateInspector")>0)
                {
                    if(kept)
                    {
                        s.Add("sustained",1);MandateCredit(n,inspector!,"Witnessed two final days of a public pledge.");
                        Report("Sustained achievement","The pledge held for both final inspections.",3+era);
                    }
                    else Report("Inspection failed","The sponsor did not demonstrate both final days of delivery.",0);
                    Set("mandateInspector",0);Set("streak",0);
                }
                if(kept){s.Add("kept",1);Move("stakes",1,10);}
                Move("stigma",kept?-2:4,12);Leg(kept?4:-6);
                Set("pledge",0);Set("tour",0);
                Report("Pledge review",changed?"The sponsor left office before delivery.":$"{result} against {R("target")}. "+(kept?"Pledge fulfilled.":"Public promise broken."),kept?4:-5);
                break;
            }
            case 79:
            {
                if(R("leave")>0){Move("leave",-1,4);Move("strain",-2,12);}
                if(R("mandateTrainee")==0)break;
                var recruit=Competitor(n,R("mandateTrainee"));
                if(recruit==null || !MandateCivilian(recruit) || recruit.Hunger>=30)
                {
                    Report("Interrupted training","The reservist is no longer fit for civilian duty.",-2);
                    Set("mandateMentor",0);Set("mandateTrainee",0);Set("tours",0);break;
                }
                Move("tours",-1,5);Move("strain",1,12);
                recruit.Fatigue=Math.Min(100,recruit.Fatigue+3);
                if(R("tours")==0)
                {
                    AddExperience(recruit,2+era);s.Add("graduates",1);
                    if(R("mandateMentor")>0)
                    {
                        var mentor=ActiveMandateCivilian(n,R("mandateMentor"));
                        if(mentor!=null&&mentor.Id!=recruit.Id&&mentor.Fatigue<=75)
                        {
                            mentor.Fatigue=Math.Min(100,mentor.Fatigue+6);Move("strain",1,12);
                            AddExperience(recruit,1+era);s.Add("pairs",1);
                            MandateCredit(n,mentor,"Trained "+recruit.PersonalName+" for the civilian reserve.");
                            Report("Peer instruction",$"{recruit.PersonalName} earned {1+era} additional experience.",1);
                        }
                        else Report("Mentor stood down","The recruit completed only the ordinary training.",0);
                        Set("mandateMentor",0);
                    }
                    Set("mandateVeteran",recruit.Id);Set("mandateTrainee",0);
                    Report("Return to work",$"{recruit.PersonalName} earned {2+era} experience without leaving civilian employment.",2);
                }
                break;
            }
            case 80:
            {
                int transferred=MandatePowers(R("grants"));
                if(R("pause")>0)Move("pause",-1,7);
                else if(transferred>R("clerks"))Move("vacuum",2,12);
                else if(transferred>0)Move("vacuum",-1,12);
                else if(Day-s.Founded>5)Move("vacuum",1,12);
                if(R("vacuum")>=7)Leg(-2);
                if(transferred==3 && R("vacuum")==0 && R("clerks")==3)s.Add("civilDays",1);
                break;
            }
        }
    }

    private static int MandatePowers(int grants)=>(grants&1)+((grants>>1)&1)+((grants>>2)&1);
}
