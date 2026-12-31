namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void MandateBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;var census=s.Census;
        int era=MandateEra(n);
        string medium=HasAges?era switch{0=>"Oral dispatch",1=>"Written orders",2=>"Print network",3=>"National communications",_=>"Automated dispatch"}:"Standing service";
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Move(string key,int delta,int max)=>Set(key,Math.Clamp(R(key)+delta,0,max));
        void Trust(int amount)=>s.Trust=Math.Clamp(s.Trust+amount,0,100);
        void Leg(int amount)=>s.Legitimacy=Math.Clamp(s.Legitimacy+amount,0,100);
        void Show(string title,string details,string award,bool earned,string? crisis=null)
        {
            b.Describe(title,medium+" · "+details);
            b.Badge(award,earned);
            if(crisis!=null)b.Warn(crisis);
        }
        void Offer(string id,string label,string detail,int cost,int priority,Action apply,string? block=null)
            =>b.Offer(id,label,detail,cost,block,priority,()=>{apply();return detail;});
        switch(s.Number)
        {
            case 67:
            {
                int fervour=s.Read("fervour",65),cadres=R("cadres");
                Show("Founders’ mandate",$"Revolutionary backing {fervour}/100 · bureaus {cadres}/4 · forums {R("forum")} days · settled days {R("settled")}\nEach bureau adds 3% civic building and costs one backing daily. Secure meals add one, hunger costs three. Below 25, legitimacy falls.",
                    "From barricades to bureaus",R("settled")>=8 && cadres>=3 && fervour>=50,
                    fervour<25?"The street councils have withdrawn recognition. Call a forum or dissolve a bureau.":null);
                Offer("cadres","Train a revolutionary cadre","Convert ten backing into one permanent bureau. Labour loses five standing.",5,fervour>=57?8:0,
                    ()=>{s.Add("cadres",1);Set("fervour",fervour-10);MandateRelation(s,(int)PoliticalInterest.Labour,-5);},cadres>=4 || fervour<30?"Needs space and at least 30 backing.":null);
                Offer("forum","Reopen the street councils",$"Gain four backing daily for {4+era} days. Civic construction slows by 5% during hearings.",0,fervour<60?11:0,
                    ()=>Set("forum",4+era),R("forum")>0?"The councils are sitting.":null);
                Offer("reconcile","Recognise dissident founders","Restore 15 backing and five Labour standing. Lose three legitimacy.",3,fervour<40?10:0,
                    ()=>{Set("fervour",Math.Min(100,fervour+15));MandateRelation(s,(int)PoliticalInterest.Labour,5);Leg(-3);},fervour>=85?"The founding coalition is intact.":null);
                Offer("dissolve","Dissolve a bureau","Return its powers to citizens for 22 backing.",0,fervour<25?12:0,
                    ()=>{Move("cadres",-1,4);Set("fervour",Math.Min(100,fervour+22));},cadres==0?"No bureau in office.":null);
                break;
            }
            case 68:
            {
                int chair=R("chair"),term=R("tenure"),high=Math.Max(R("army"),Math.Max(R("navy"),R("guard")));
                Show("Branch compact",$"{MandateBranches[chair]} · term {term}/4 · rotations {R("rotations")} · exclusion out of 12\nArmy {R("army")} · Navy {R("navy")} · Guard {R("guard")}. Officers, ships and veterans double their branch’s pressure. Rotate after 2–4 days or lose legitimacy.",
                    "A full circuit of command",R("served")==7 && R("rotations")>=3 && high<7,
                    high>=10?"One branch refuses orders. Convene a summit or grant it the chair.":null);
                for(int i=1;i<=3;i++)
                {
                    int branch=i;
                    string gain=i==1?"Training":i==2?"Sailing":"Fortification";
                    Offer("chair"+i,"Seat the "+MandateBranches[i],$"{gain} +10%. Early rotation costs four legitimacy. The incoming branch waives three exclusion.",0,
                        R("mandateNext")>0?R("mandateNext")==branch&&term>=2?22:0:
                            chair==0 || term>=3 || R(MandateGrievances[i])>=9?5+R(MandateGrievances[i]):0,
                        ()=>{
                            SettleCommandPact(n,branch);
                            if(chair!=0 && term>=2){s.Add("rotations",1);Set("served",R("served")|(1<<(chair-1)));}
                            else if(chair!=0)Leg(-4);
                            Set("chair",branch);Set("tenure",0);Move(MandateGrievances[branch],-3,12);
                        },chair==i?"Already serving.":null);
                }
                Offer("summit","Hold a branch summit",$"Reduce exclusion in all three branches by {3+era}. Lose two civilian trust.",5,high>=8?20:0,
                    ()=>{for(int i=1;i<=3;i++)Move(MandateGrievances[i],-3-era,12);Trust(-2);},high==0?"No excluded branches.":null);
                break;
            }
            case 69:
            {
                int watch=R("watch"),protests=R("protests");
                Show("Public watch commission",$"Coverage {watch*20}% · warrant review {R("warrant")} days · protests {protests}/10 · confidence days {R("confidence")}\nEach district adds 3% scouting. Unreviewed districts beyond the first cost one trust each per day. At six protests, trade falls 12%.",
                    "Watch with consent",R("confidence")>=10 && watch>=2 && s.Trust>=55,
                    protests>=6?"Residents are boycotting markets. Require warrants or close districts.":null);
                Offer("watch","Extend the watch","Cover one more district. Commerce resents monitoring without review.",4,watch<3 && protests<3 && s.Trust>=45?7:0,
                    ()=>Move("watch",1,5),R("mandateOmbud")>0?"The independent review freezes expansion.":watch>=5?"Full coverage.":null);
                Offer("warrants","Require public warrants",$"Review up to three districts for {5+era} days. Scouting loses 2% during review.",2,watch>=1?10:0,
                    ()=>Set("warrant",5+era),R("warrant")>0?"Review already active.":null);
                Offer("close","Close one district","Restore four trust and clear three protests by relinquishing coverage.",0,protests>=5 || s.Trust<40?15:0,
                    ()=>{Move("watch",-1,5);Move("protests",-3,10);Trust(4);},watch==0?"All districts closed.":null);
                Offer("redress","Settle residents’ complaints","Clear five protests and repair Commerce relations by eight.",6,protests>=4?14:0,
                    ()=>{Move("protests",-5,10);MandateRelation(s,(int)PoliticalInterest.Commerce,8);},protests==0?"No complaints filed.":null);
                break;
            }
            case 70:
            {
                int strain=R("strain"),free=R("autonomy");
                Show("Provincial jurisdiction",$"Autonomous towns {free}/3 · strain {strain}/20 · administrative capacity {1+era} · circuit {R("circuit")} days\nDirect rule costs one per town, two extra if isolated and one per two tiers. Each autonomous town gains loyalty to 75 but reduces national influence by 3%.",
                    "One federation, many charters",free>=2 && R("stable")>=6,
                    strain>=10?"Directly governed towns are losing three loyalty daily. Grant autonomy or dispatch inspectors.":null);
                int vacancy=0;
                while(vacancy<3 && R("mandateTown"+vacancy)>0)vacancy++;
                foreach(var t in VotingTowns(n))
                {
                    int slot=0;
                    while(slot<3 && R("mandateTown"+slot)!=t.Id)slot++;
                    bool grant=slot==3;
                    string key="mandateTown"+(grant?vacancy:slot);
                    Offer("charter-"+t.Id,(grant?"Grant autonomy · ":"Reassert control · ")+t.Name,
                        grant?"Remove this town from the administrative load and grant five loyalty.":"Resume direct rule. The town loses eight loyalty.",0,
                        grant && (strain>2 || t.Loyalty<55 || !t.CapitalAccess)?12:
                            grant && !t.Capital && free<2 && t.Loyalty<70 && R("relayDays")==0?7:0,
                        ()=>{
                            Set(key,grant?t.Id:0);Move("autonomy",grant?1:-1,3);
                            if(grant)s.Add("charters",1);
                            MandateLoyalty(t,grant?5:-8);
                        },grant && vacancy>=3?"Three charters outstanding.":null);
                }
                Offer("circuit","Send circuit inspectors",$"Process five extra units of strain daily for {4+era} days.",5,strain>=5?14:0,
                    ()=>Set("circuit",4+era),R("circuit")>0?"Inspection in progress.":null);
                Offer("defer","Suspend imperial business","Clear six strain at the expense of four legitimacy.",0,strain>=10?15:0,
                    ()=>{Move("strain",-6,20);Leg(-4);},strain==0?"No outstanding business.":null);
                // Hear the provinces once after the first quarter if the
                // executive can afford the concession. A loyal capital alone
                // is no reason to grant autonomy or run a costly circuit.
                bool consult=n.Computer && Day-s.Founded>=CampaignDate.DaysPerYear/4 && R("heardRegions")==0 &&
                    s.Relations[(int)PoliticalInterest.Regional]<=0 && s.Legitimacy>=60 && strain==0 &&
                    n.MealCoverage>=.99f && n.MissedPay is not {Count:>0} && n.Treasury>=RoutineReserve(n)+12;
                Offer("delegation","Call a provincial delegation","Raise Regional standing by six. Lose two executive legitimacy.",2,consult?3:0,
                    ()=>{Set("heardRegions",1);MandateRelation(s,(int)PoliticalInterest.Regional,6);Leg(-2);});
                break;
            }
            case 71:
            {
                var ward=MandateTown(n,R("mandateWard"));int pressure=R("petition");
                Show("Territorial guarantee",$"{ward?.Name??"No protected town"} · aid {R("aid")} days · petitions {pressure}/15 · successful returns {R("returns")}\nFunded wards gain three loyalty a day and +8% national repairs. Unfunded wards lose two. Petitions grow faster during shortages and after recovery.",
                    "A promise of self-rule",R("returns")>=3 && ward==null,
                    pressure>=10?"Demonstrations cost five additional loyalty daily. Restore self-rule or announce a timetable.":null);
                foreach(var t in VotingTowns(n))
                    Offer("ward-"+t.Id,"Guarantee · "+t.Name,$"Protect {t.Name} at {t.Loyalty:0} loyalty for two funded days. First return permitted after two days.",2,
                        101-(int)t.Loyalty,()=>{Set("mandateWard",t.Id);Set("term",Day);Set("aid",2);},ward!=null?"Already protecting a town.":null);
                Offer("relief","Fund territorial relief",$"Prepay {4+era} more aid days, up to twelve.",6,ward!=null && R("aid")<=1?11:0,
                    ()=>Move("aid",4+era,12),ward==null || R("aid")>=12?"Needs an active ward with space for aid.":null);
                Offer("timetable","Publish an exit timetable","Clear four petitions. Lose three legitimacy to the local assembly.",0,pressure>=8?7:0,
                    ()=>{Move("petition",-4,15);Leg(-3);},pressure==0?"No pending petition.":null);
                bool ready=ward!=null && ward.Loyalty>=60 && R("aid")>0;
                Offer("return","Restore self-government",ready?"Complete a funded return with +5 trust and +4 loyalty.":"A rushed return costs four trust. Secure 60 loyalty and active aid for a full return.",0,
                    ready || pressure>=9?14:0,()=>{
                        if(ready){s.Add("returns",1);MandateLoyalty(ward!,4);}
                        CompleteMandateReturn(n,ready);
                        Trust(ready?5:-4);Set("aid",0);Set("petition",0);Set("mandateWard",0);
                    },ward==null || Day<R("term")+2?"Complete two days of protection.":null);
                break;
            }
            case 72:
            {
                int forms=R("forms"),graft=R("graft"),delay=R("delays");
                Show("Code of procedure",$"Codes {forms}/4 · capacity {1+forms*(2+era)} daily · pending {delay} · corruption {graft}/20 · waiver {R("waiver")} days\nTwo requests daily plus one per 25 adults and per three laws, up to 14. Every code costs 1% trade. Long queues breed graft and slow construction.",
                    "A spotless administration",R("clean")>=10 && graft==0,
                    graft>=10?"Officials are selling exemptions. Corruption erodes legitimacy and Industry relations. Investigate the seals.":null);
                Offer("forms","Standardise forms",$"Process {2+era} more requests daily. Retraining temporarily adds two to the queue.",5,forms==0 || delay>3?10:0,
                    ()=>{Move("forms",1,4);Move("delays",2,40);},forms>=4?"All codes published.":null);
                Offer("waive","Permit exceptions","Clear six extra files daily for two days. Corruption rises four each day.",0,delay>=8 && graft<5?11:0,
                    ()=>Set("waiver",2),R("mandateClerk")>0?"Finish the independent docket first.":R("waiver")>0?"Exceptions already permitted.":null);
                Offer("seals","Investigate official seals","Stop exceptions, remove nine corruption and reopen three files.",4,graft>=6?15:0,
                    ()=>{Set("waiver",0);Move("graft",-9,20);Move("delays",3,40);},graft==0?"No irregularities.":null);
                Offer("local","Restore local discretion","Withdraw one code and regain two trust. Outstanding files remain.",0,0,
                    ()=>{Move("forms",-1,4);Trust(2);},forms==0?"No enforceable code.":null);
                break;
            }
            case 73:
            {
                int member=R("member"),demand=R("demand"),strain=R("estranged");
                var faction=s.Factions.Values.Where(f=>census.Members[(int)f.Group]>0 && !s.Statutes.ContainsKey(f.Priority))
                    .MaxBy(f=>f.Support*f.Members);
                int group=faction!=null?(int)faction.Group:Array.IndexOf(census.Members,census.Members.Max());
                int bill=faction?.Priority??SeatLaw.Book.Values.FirstOrDefault(x=>(int)x.Supporter==group && !x.Reform &&
                    !s.Statutes.ContainsKey(x.Id) && (!HasAges || x.Age<=CurrentAge(n.Id)))?.Id??0;
                string cause=member>0?$"{(PoliticalInterest)(member-1)} requests {SeatLaw.Book[demand].Name}":faction?.Name??$"{(PoliticalInterest)group} caucus";
                Show("National reconciliation",$"{cause} · days to settlement {R("accord")} · walkout pressure {strain}/12 · agreements {R("unions")}\nPass the requested law through the legislature, or fund a substitute. Settlement earns 14 standing. Failure costs 18 and damages influence.",
                    "Former rivals",R("unions")>=3 && strain==0,
                    strain>=5?"Opposition delegates have walked out. Reopen talks or fund an accord.":null);
                Offer("convention","Convene opposition delegates",$"Invite {cause} to join for {5+era} days to seek {SeatLaw.Book.GetValueOrDefault(bill)?.Name??"a new resolution"}. Gain six caucus standing.",5,10,
                    ()=>{Set("member",group+1);Set("extraTalks",0);Set("demand",bill);Set("accord",5+era);MandateRelation(s,group,6);},
                    member!=0 || bill==0 || census.Members[group]==0?"Needs an uncommitted, represented caucus.":null);
                Offer("concession","Fund a substitute settlement","Promise an alternative programme in lieu of the law. Resolution follows at the next review. Lose three legitimacy.",8,R("accord")<=2?12:0,
                    ()=>{Set("funded",1);Set("accord",1);Leg(-3);},member==0 || R("funded")>0?"No unsettled caucus.":null);
                Offer("reject","Reject the caucus demand","Force an early decision tomorrow. If its law is absent the caucus walks out.",0,0,
                    ()=>Set("accord",1),member==0 || R("funded")>0?"No unsettled caucus.":null);
                Offer("talks","Reopen opposition talks","Lower walkout pressure by five in exchange for three trust.",0,12,
                    ()=>{Move("estranged",-5,12);Trust(-3);},strain==0?"Delegates are present.":null);
                break;
            }
            default:MandateCivilBoard(n,b,medium,era);break;
        }
        MandateReviewBoard(n,b,era);
    }
}
