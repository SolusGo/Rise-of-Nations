using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void FutureBoard(Nation n,SeatBoard b)=>FutureInstitution(n,b);
    private void FutureDay(Nation n)=>FutureInstitution(n,null);
    private void FutureInstitution(Nation n,SeatBoard? b)
    {
        var s=n.Seat;
        int grade=HasAges?ScienceGrade(n):2;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Add(string k,int value=1)=>s.Add(k,value);
        void Cool(string k){if(V(k)>0)Add(k,-1);}
        Building? Site(string key)=>InstitutionSite(n,V(key));
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(x=>x.Nation==n.Id&&x.Kind!=B.Road&&InstitutionSite(n,x.Id)!=null);
        Citizen? Person(string k)=>ScienceFellow(n,V(k));
        List<Citizen>? pool=null;
        List<Citizen> People()=>pool??=Trials(n).Where(ScienceWilling).ToList();
        bool Have(R good,int qty)=>CanPayNearby(n.Id,new(){[good]=qty},n.Capital);
        void Spend(R good,int qty)=>SpendNear(n.Id,good,qty,n.Capital);
        int Latest(int after)
        {
            for(int i=State.History.Count;i>Math.Max(after,State.History.Count-256);i--)
                if(State.History[i-1].Nation==n.Id)return i;
            return 0;
        }
        void Head(string title,string body,string badge,bool done,string? warning=null)
        {
            string age=grade switch{0=>"Founding vision",1=>"Mechanical model",2=>"Experimental programme",3=>"Pilot systems",_=>"Advanced deployment"};
            b!.Describe(title,$"{age} · {CurrentSeason} · {n.Leader?.Name}\n{body}");
            b.Badge(badge,done);if(warning!=null)b.Warn(warning);
        }
        void Act(string id,string title,string text,int cost,int weight,string? problem,Action run)=>
            b!.Offer(id,title,text,cost,problem,weight,()=>{run();return text;});
        switch(s.Number)
        {
            case 641:
            {
                int radius=6+Math.Min(8,V("records"))*4;
                if(b==null)
                {
                    if(V("days")>0){Cool("days");if(V("days")==0){Add("misses");Set("camp",0);}}
                    break;
                }
                var explorer=People().Where(c=>ScienceVisible(n,c.Position)).OrderByDescending(c=>c.Position.DistanceTo(n.Capital)).ThenBy(c=>c.Id).FirstOrDefault();
                int range=explorer==null?0:(int)explorer.Position.DistanceTo(n.Capital);
                Head("The frontier log",$"Next radius {radius} tiles · {V("days")} days left · {explorer?.PersonalName??"No volunteer"} at {range} tiles.\nSurveys {V("records")} · farthest {V("range")} · last explorer #{V("last")} · expired {V("misses")}.",
                    "Reach the fourth frontier",V("records")>=4,V("days")==1?"One day left. Extend the survey or record a sighting.":null);
                Act("frontier","Commission a survey",$"Send a willing resident at least {radius} tiles from the capital. The union samples up to ten candidates daily.",3,8,V("days")!=0?"Survey under way.":null,()=>Set("days",7+grade));
                Act("extend","Extend the survey","Gain four days using two local timber.",1,V("days")==1?7:0,V("days") is 0 or >3||!Have(R.Wood,2)?"Need two wood in the final three days.":null,()=>{Spend(R.Wood,2);Add("days",4);});
                Act("record","Enter a frontier record","Record a named explorer on visible ground. Later milestones require greater distance.",0,15,
                    V("days")==0||explorer==null||range<radius||!ScienceVisible(n,explorer.Position)?"Move a willing explorer to visible ground beyond the target radius.":null,()=>{
                        Set("last",explorer!.Id);Set("range",Math.Max(range,V("range")));Add("records");Set("days",0);Set("camp",0);
                    });
                break;
            }
            case 642:
            {
                var member=Person("member");
                if(b==null)
                {
                    if(V("path")==0)break;
                    if(member==null||member.Happiness<60||member.Fatigue>=75)
                    {Set("member",0);Set("path",0);Set("study",0);Add("withdrawals");break;}
                    if(V("study")>0){Cool("study");if(V("study")==0)Add("choices");}
                    break;
                }
                var candidate=People().Where(c=>c.Happiness>=60&&c.Fatigue<75).OrderByDescending(c=>c.Happiness).ThenBy(c=>c.Id).FirstOrDefault();
                int path=V("path");
                Head("Voluntary identities",$"Applicant {candidate?.PersonalName??"none"} · member {member?.PersonalName??"none"} · {(path==1?"Archivist":path==2?"Craftsperson":"unassigned")} · reflection {V("study")} days · confirmed {V("choices")} · withdrawn {V("withdrawals")}.\nConsent ends below 60 happiness, at 75 fatigue or on loss of eligibility.",
                    "Confirm both identities",V("known")==3);
                Act("rights","Adopt an identity charter","Guarantee each resident a right to stop or change course.",3,9,V("rights")>0?"Rights already adopted.":null,()=>Set("rights",1));
                foreach(int k in new[]{1,2})
                    Act("path"+k,k==1?"Offer an archivist role":"Offer a maker role",k==1?"After reflection gain research at an industrial cost.":"After reflection gain industry at a research cost.",1,(V("known")&k)==0?9:5,
                        V("rights")==0||candidate==null||path!=0?"Require the charter and an eligible volunteer without a current programme.":null,()=>{
                            Set("member",candidate!.Id);Set("path",k);Set("study",grade>=3?2:3);
                        });
                Act("leave","Close this placement","End the role and its effect. Record the path if reflection finished.",0,path>0&&V("study")==0&&(V("known")&path)==0?10:0,
                    path==0?"No current placement.":null,()=>{
                        if(V("study")==0)Set("known",V("known")|path);
                        Set("member",0);Set("path",0);Set("study",0);
                    });
                break;
            }
            case 643:
            {
                bool Eligible(Building x)=>x.Kind is B.CivicOffice or B.TownHall or B.MeetingHouse or B.HallOfRecords or B.ComputingCentre;
                var host=Site("host");
                if(b==null)
                {
                    if(V("service")>0)
                    {
                        if(host==null||!Eligible(host)){Set("service",0);Set("power",0);Set("host",0);Set("rerouted",0);Add("losses");}
                        else if(V("power")>0){Cool("power");Add("days");}
                    }
                    break;
                }
                var site=Sites().FirstOrDefault(Eligible);
                Head("Virtual services",$"Host #{V("host")} · directory {V("service")} · power {V("power")} days · uptime {V("days")} · lost hosts {V("losses")}.\nThe physical host must remain in service. A registry aids civic construction. A routing desk aids hauling.",
                    "Fourteen service days",V("days")>=14,V("service")>0&&V("power")==0?"Service offline. Reconnect the host or restore paper service.":null);
                Act("network","Register a service network","Authorise one simulated public office hosted by an existing civic building.",4,9,V("network")>0?"Already authorised.":null,()=>Set("network",1));
                foreach(int k in new[]{1,2})
                    Act("service"+k,k==1?"Transfer the registry":"Transfer the routing desk",$"Move this service to {site?.Kind.ToString()??"a civic building"} for {4+grade} days.",2,7,
                        site==null||V("network")==0||V("service")>0?"Need the network, a town hall or civic host, and no running service.":null,()=>{
                            Set("host",site!.Id);Set("power",4+grade);Set("rerouted",0);Set("service",k);
                        });
                Act("connect","Restore the host","Use two wood for six more days of service.",1,10,V("service")==0||host==null||V("power")!=0||!Have(R.Wood,2)?"Requires an offline host and two wood.":null,()=>{Spend(R.Wood,2);Set("power",6);Set("rerouted",0);});
                Act("paper","Return to paper records","Release the host and allow a different service.",0,V("power")==0?5:0,V("service")==0?"No service.":null,()=>{Set("host",0);Set("service",0);Set("power",0);Set("rerouted",0);});
                break;
            }
            case 644:
            {
                if(b==null){Cool("term");if(V("term")==0)Set("policy",0);break;}
                int food=n.Production[(int)R.Food]<=n.Consumption[(int)R.Food]?1:2;
                int works=n.Production[(int)R.Wood]+n.Production[(int)R.Stone]>3?1:2;
                int care=BallotSupport(n)<65?1:2;
                string Advice(int option)=>option==1?"households":"production";
                Head("Three policy engines",$"Provisioning suggests {Advice(food)} · construction suggests {Advice(works)} · welfare suggests {Advice(care)}.\nOrders {V("orders")} · decisions {V("decisions")} · dissent {V("dissent")}/6 · policy {V("policy")} for {V("term")} days.",
                    "Five council decisions",V("decisions")>=5,V("dissent")>=4?"Convene human review to settle conflicting advice.":null);
                Act("panel","Seat the three engines","Commission three reviews of food balance, building output and public support.",4,7,V("orders")>0?"Reviews remain.":null,()=>Set("orders",3));
                foreach(int k in new[]{1,2})
                {
                    int against=(food!=k?1:0)+(works!=k?1:0)+(care!=k?1:0);
                    Act("accept"+k,"Choose "+Advice(k),$"Four days of {(k==1?"better recovery":"faster industry")}. Add {against} dissent.",1,10-against,
                        V("orders")==0||V("term")>0||V("dissent")>=4?"Need a review, an expired policy and less than four dissent.":null,()=>{
                            Cool("orders");Set("term",4);Set("policy",k);Add("decisions");Add("dissent",against);
                        });
                }
                Act("review","Hold human review","Resolve all dissent. The current decision stays in force.",2,V("dissent")>=3?12:0,V("dissent")==0?"No dissent.":null,()=>Set("dissent",0));
                break;
            }
            case 645:
            {
                if(b==null)
                {
                    if(V("build")>0){Cool("build");if(V("build")==0){Add("works");Set("stage",0);Set("lift",0);}}
                    break;
                }
                int stage=V("stage");
                Head("The spanning works",$"Stage {stage}/4 · commissioning {V("build")} days · completed {V("works")}.\nOpen a plan, deliver the stone and timber in either order and assemble. Shipping costs are final.",
                    "Two megastructures",V("works")>=2);
                Act("span","Commission a great span","Reserve a national construction slot.",5,9,stage!=0?"Finish the current span first.":null,()=>Set("stage",1));
                foreach(int k in new[]{1,2})
                {
                    R good=k==1?R.Wood:R.Stone;
                    int load=k==1?9:6;
                    Act("deliver"+k,"Deliver "+good,$"Consume {load} local {good} for the {(k==1?"frame":"foundations")}.",0,9,
                        stage==0||V("build")>0||((stage-1)&k)!=0||!Have(good,load)?"Open a plan with an undelivered stage and enough local material.":null,()=>{
                            Spend(good,load);Add("stage",k);
                        });
                }
                bool combined=n.Production[(int)R.Wood]>0&&n.Production[(int)R.Stone]>0;
                Act("assemble","Assemble the span",$"Complete in {(combined?3:7)} days. Current wood and stone production together save four days.",3,10,
                    stage!=4||V("build")>0?"Deliver both loads first.":null,()=>Set("build",combined?3:7));
                break;
            }
            case 646:
            {
                if(b==null)
                {
                    Cool("grid");
                    if(V("work")>0){Cool("work");if(V("work")==0)Add("rings");}
                    if(V("rings")>0&&V("align")>0){Set("light",Math.Min(24,V("light")+V("rings")));Cool("align");}
                    break;
                }
                int rings=V("rings"),wood=3+rings*2;
                Head("Dyson collector",$"Stellar model · {rings}/4 rings · next ring {V("work")} days · alignment {V("align")} days · light {V("light")}/24 · supply {V("grid")} days.\nEach aligned ring collects one light per day.",
                    "Power a complete collector",V("full")>0,rings>0&&V("align")==0?"Refocus the collector to resume gathering light.":null);
                Act("collector","Approve the collector","Begin with twelve aligned days.",5,9,V("open")>0?"Already approved.":null,()=>{Set("open",1);Set("align",12);});
                Act("ring","Build a collector ring",$"Spend {wood} wood for a ring that takes {7-grade} days to build.",2,8,
                    V("open")==0||rings>=4||V("work")>0||!Have(R.Wood,wood)?"Need a free ring slot and enough wood.":null,()=>{Spend(R.Wood,wood);Set("work",7-grade);});
                Act("align","Refocus the mirrors","Restore twelve aligned days.",2,V("align")==0?11:0,V("open")==0||V("align")>3?"Available in the final three days.":null,()=>Set("align",12));
                Act("feed","Power local workshops","Use six light for four days of industrial service.",0,12,V("light")<6||V("grid")>0?"Need six light and an idle grid.":null,()=>{Add("light",-6);Set("grid",4);Add("dispatches");if(rings==4)Set("full",1);});
                break;
            }
            case 647:
            {
                var founder=Person("founder");
                if(b==null)
                {
                    if(V("flight")==0)break;
                    Cool("flight");
                    if(founder==null||founder.Fatigue>85)Set("failed",1);
                    if(V("flight")==0){Add(V("failed")==0?"launches":"aborts");Set("founder",0);Set("sealed",0);Set("candidate",0);Set("relief",0);}
                    break;
                }
                var next=People().OrderBy(x=>x.Fatigue).FirstOrDefault();
                bool idle=V("candidate")>0&&V("flight")==0;
                Head("The foundation manifest",$"Candidate {V("candidate")} · steward {founder?.PersonalName??"vacant"} · stores sealed {V("sealed")} · simulation {V("flight")} days · successful {V("launches")} · failed {V("aborts")}.\nSupplies are committed once. Keep a willing steward below 86 fatigue during flight.",
                    "Two founding expeditions",V("launches")>=2,V("failed")>0?"Flight training failed. When the trial ends, recruit a rested steward.":null);
                Act("candidate","Select a candidate world","Register the next founding simulation.",5,8,V("candidate")>0?"A candidate is already registered.":null,()=>{Set("candidate",1+V("aborts")+V("launches"));Set("failed",0);});
                Act("crew","Nominate "+(next?.PersonalName??"a steward"),"Choose the least fatigued willing candidate.",1,8,!idle||next==null||next.Fatigue>65||founder!=null&&founder.Fatigue<=65?"Need a vacant or tired steward and an eligible replacement.":null,()=>Set("founder",next!.Id));
                Act("seal","Seal the founding stores","Commit six wood and four stone. Failed trials also consume the stores.",0,9,
                    !idle||V("sealed")>0||!Have(R.Wood,6)||!Have(R.Stone,4)?"Need the full cargo and a candidate with no sealed stores.":null,
                    ()=>{Spend(R.Wood,6);Spend(R.Stone,4);Set("sealed",1);});
                Act("fly","Launch the trial",$"Begin {6-grade} days of closed flight training.",2,10,!idle||V("sealed")!=1||founder==null||founder.Fatigue>65?"Missing stores or rested steward.":null,()=>Set("flight",6-grade));
                break;
            }
            case 648:
            {
                bool Host(string key)=>Site(key)!=null;
                if(b==null)
                {
                    if(V("index")==0)break;
                    if(!Host("primary"))Set("primary",0);
                    if(!Host("mirror"))Set("mirror",0);
                    if(V("primary")==0){Set("primary",V("mirror"));Set("mirror",0);}
                    if(V("primary")==0){Add("lost");Set("index",0);}
                    break;
                }
                int index=V("index"),recent=Latest(V("saved"));
                string Label(int i)=>i>0&&i<=State.History.Count&&State.History[i-1].Nation==n.Id?
                    $"{State.History[i-1].Name} · day {State.History[i-1].Day}":"none";
                var target=Sites().FirstOrDefault(x=>x.Id!=V("primary")&&x.Kind is B.TownHall or B.HallOfRecords or B.CivicOffice or B.School or B.ResearchInstitute or B.ComputingCentre);
                Head("Redundant archives",$"Record {Label(index)} · hosts #{V("primary")} and #{V("mirror")} · protected {V("copies")} · losses {V("lost")}.\nNext record {Label(recent)}. A surviving second host takes over automatically.",
                    "Replicate three events",V("copies")>=3,index>0&&V("mirror")==0?"Only one host. Mirror into a second town hall, civic office, school, records, research or computing building.":null);
                Act("archive","Open the archive","Prepare a national event index. Only domestic history is eligible.",4,9,V("archive")>0?"Archive open.":null,()=>Set("archive",1));
                Act("index","Index the latest national event",$"Store the newest unsaved record at #{target?.Id}.",1,9,
                    V("archive")==0||index>0||target==null||recent==0?"Need an open archive, civic host and new domestic history.":null,()=>{Set("primary",target!.Id);Set("index",recent);});
                Act("mirror","Create an independent copy","Protect the index at a separate physical site. Repeat repairs do not earn credit twice.",2,12,
                    index==0||!Host("primary")||target==null||V("mirror")!=0?"Need one working copy and another civic site.":null,()=>{
                        Set("mirror",target!.Id);if(index>V("saved")){Add("copies");Set("saved",index);}
                    });
                Act("close","Close this volume","Release both hosts and keep the recorded achievement.",0,8,
                    index==0||V("mirror")==0&&index>V("saved")?"Protect a volume before closing it.":null,()=>{Set("index",0);Set("primary",0);Set("mirror",0);});
                break;
            }
            case 649:
            {
                if(b==null){Cool("calibration");break;}
                int target=V("target"),band=(Day-1)%3+1;
                string Band(int id)=>id switch{1=>"Crimson Bridge",2=>"Silent Spiral",3=>"Ivory Lantern",_=>"none"};
                Head("Deep sky windows",$"Sky tonight · {Band(band)}. Selected · {Band(target)}. Calibration {V("calibration")} days · discoveries {V("observations")}/3.\nThe three fictional objects rotate in order, one per day. Calibrate before the matching night.",
                    "Observe every phenomenon",V("catalogue")==7);
                Act("optics","Commission instruments","Equip a three-band observatory.",4,8,V("optics")>0?"Instruments available.":null,()=>Set("optics",1));
                foreach(int k in new[]{1,2,3})
                    Act("aim"+k,"Aim at "+Band(k),$"Calibrate for {3+grade} days.",1,k==band%3+1?12:7,
                        V("optics")==0||V("calibration")>0||(V("catalogue")&(1<<(k-1)))!=0?"Need idle instruments and a new target.":null,()=>{
                            Set("target",k);Set("calibration",3+grade);
                        });
                Act("observe","Record the signal","Accept a reading from the selected object during its window.",0,15,
                    V("calibration")==0||target!=band?"Wait for the matching night with calibrated instruments.":null,()=>{
                        Set("catalogue",V("catalogue")|(1<<(target-1)));Set("target",0);Set("calibration",0);Add("observations");
                    });
                break;
            }
            case 650:
            {
                if(b==null){Cool("wait");Cool("term");break;}
                int vow=V("vow");
                Head("A message to the future",$"Commitment {(vow==1?"education":vow==2?"housing":"none")} · escrow {V("deposit")} gold · {V("wait")} days until opening · honoured {V("opened")} · programme {V("term")} days.\nThe same treasury receives its deposit. Breaking the seal or changing government forfeits it.",
                    "Honour two capsules",V("opened")>=2);
                Act("trust","Establish a capsule trust","Authorise one private deposit at a time.",4,8,V("trust")>0?"Trust established.":null,()=>Set("trust",1));
                foreach(int k in new[]{1,2})
                    Act("seal"+k,k==1?"Promise future teaching":"Promise future housing","Reserve six gold for a full campaign year. Opening grants eight days of the promised service.",6,7,
                        V("trust")==0||vow!=0||V("term")>0?"Need the trust with no current promise.":null,()=>{
                            Set("vow",k);Set("wait",CampaignDate.DaysPerYear);Set("deposit",6);
                        });
                Act("open","Honour the commitment","Return exactly six reserved gold and adopt the promised programme.",0,15,
                    V("deposit")!=6||V("wait")!=0?"Wait for the anniversary.":null,()=>{
                        DeliverFutureGift(n);n.SetTreasury(n.Treasury+6);Set("deposit",0);Set("policy",vow);Set("term",8);Set("vow",0);Add("opened");
                    });
                Act("break","Break the seal","Forfeit the deposit and cancel the promise.",0,0,vow==0?"No promise.":null,()=>{Set("wait",0);Set("vow",0);Set("deposit",0);Set("beneficiary",0);});
                break;
            }
            case 651:
            {
                if(b==null){Cool("service");if(V("service")==0)Set("paired",0);break;}
                int pattern=V("pattern"),kits=V("kits");
                R good=pattern==1?R.Wood:R.Stone;
                Head("Conserved production templates",$"Template {(pattern==0?"none":pattern==1?"wooden brace":"stone fitting")} · kits {kits}/6 · input {V("input")} · fitted {V("used")} · service {V("service")} days.\nOne input unit makes one kit. A kit funds three days of service without creating raw materials.",
                    "Fit twelve components",V("used")>=12);
                Act("bench","Commission a template bench","Authorise a production template.",4,8,V("bench")>0?"Bench open.":null,()=>Set("bench",1));
                foreach(int k in new[]{1,2})
                    Act("pattern"+k,k==1?"Select timber bracing":"Select stone fittings",k==1?"Bracing improves repairs.":"Stone fittings improve construction.",1,pattern==0?9:0,
                        V("bench")==0||kits>0||pattern==k||V("service")>0?"Need a bench with no pending kits or current service.":null,()=>Set("pattern",k));
                Act("copy","Produce three kits",$"Commit three {good} from local stocks.",0,7,pattern==0||kits>3||V("input")>999996||!Have(good,3)?"Choose a template with room and sufficient material.":null,()=>{
                    Spend(good,3);Add("kits",3);Add("input",3);
                });
                Act("fit","Install one component","Use one kit for three days of service.",0,10,kits==0||V("service")!=0?"Need an idle bench and a kit.":null,()=>{Cool("kits");Add("used");Set("service",3);});
                break;
            }
            case 652:
            {
                int work=V("work"),fleet=V("fleet");
                if(b==null)
                {
                    if(fleet>0&&V("wear")<8)
                    {
                        int active=V("rest")>0?0:work;Add("shifts");Set("wear",Math.Min(8,V("wear")+active+fleet-work));
                        Add("output",active);Add("cargo",fleet-work);Cool("rest");
                    }
                    break;
                }
                Head("The service fleet",$"Production units {work} · carriers {fleet-work} · wear {V("wear")}/8 · production shifts {V("output")} · haulage shifts {V("cargo")}.\nEach active unit adds one wear daily. Reaching eight suspends both services.",
                    "Eight shifts in both services",V("output")>=8&&V("cargo")>=8,V("wear")==8?"The fleet needs maintenance.":null);
                Act("fleet","Charter a service fleet","Start two simulated units, one at each task.",5,8,fleet>0?"Already chartered.":null,()=>{Set("fleet",2);Set("work",1);});
                Act("make","Prioritise production","Transfer one carrier to workshop support.",0,work==0?6:0,V("rest")>0?"Wait for the rotation to finish.":work>=fleet?"No spare carrier.":null,()=>Add("work"));
                Act("carry","Prioritise transport","Transfer one unit to hauling.",0,work==fleet?6:0,V("rest")>0?"Wait for the rotation to finish.":work==0?"No workshop unit.":null,()=>Cool("work"));
                Act("repair","Service the fleet","Reset wear for one local wood.",2,V("wear")>=6?12:0,V("wear")==0||!Have(R.Wood,1)?"Need wear and one wood.":null,()=>{Spend(R.Wood,1);Set("wear",0);});
                break;
            }
            case 653:
            {
                var post=Site("post");
                if(b==null)
                {
                    if(V("post")==0)break;
                    if(post==null){Set("post",0);Set("supply",0);Set("run",0);Set("local",0);Add("closed");}
                    else if(V("supply")>0){Cool("supply");Set("run",Math.Min(8,V("run")+1));}
                    else if(V("local")==0){Set("run",0);Add("gaps");}
                    break;
                }
                var target=Sites().Where(x=>(x.Kind is B.Warehouse or B.House or B.CivicOffice or B.TownHall) && x.Position.DistanceTo(n.Capital)>=12)
                    .OrderByDescending(x=>x.Position.DistanceTo(n.Capital)).ThenBy(x=>x.Id).FirstOrDefault();
                int cost=post==null?0:Math.Clamp((int)post.Position.DistanceTo(n.Capital)/16+2,2,8);
                Head("Frontier supply link",$"Outpost #{V("post")} · proposed #{target?.Id} · supplies {V("supply")} days · sustained {V("run")}/8 days · interruptions {V("gaps")} · local council {V("local")}.\nUse a completed warehouse, house, civic office or town hall at least twelve tiles from the capital.",
                    "Constitute a frontier council",V("councils")>0,post!=null&&V("local")==0&&V("supply")==0?"Replenish the outpost before the supply run breaks.":null);
                Act("mandate","Approve the frontier mandate","Open the outpost register.",4,9,V("mandate")!=0?"Mandate granted.":null,()=>Set("mandate",1));
                Act("station","Register the farthest eligible site","The site must stay under your control.",2,8,V("mandate")==0||post!=null||target==null?"Need a mandate and a new remote site.":null,()=>Set("post",target!.Id));
                Act("supply","Dispatch supplies",$"Spend {cost} wood on four days of supplies. Distance increases the cost.",0,V("supply")<2?12:0,
                    post==null||V("supply")>3||V("local")>0||!Have(R.Wood,cost)?"Need a dependent post, room and enough local wood.":null,()=>{Spend(R.Wood,cost);Add("supply",4);});
                Act("local","Constitute a local council","Grant administrative autonomy. The outpost no longer needs charter supplies.",4,14,
                    post==null||V("local")>0||V("run")<8?"Maintain the site for eight consecutive supplied days.":null,()=>{Set("local",1);Add("councils");});
                break;
            }
            case 654:
            {
                bool Partner(int id)=>HasDiplomacy&&id>=0&&id<State.Nations.Count&&ValidParties(n.Id,id)&&KnowsNation(n.Id,id)&&KnowsNation(id,n.Id)&&
                    !MayFight(n.Id,id)&&!TradeRestricted(n.Id,id)&&LiveTreaties(n.Id,id,TreatyKind.ResearchPact).Any();
                int forest=V("forest");
                bool Reserve()=>forest>0&&forest<=Terrain.Deposits.Count&&Terrain.Deposits[forest-1].Kind==DepositKind.Forest&&ScienceVisible(n,Terrain.Deposits[forest-1].Position);
                if(b==null)
                {
                    if(V("term")==0)break;
                    if(!Reserve()||!Partner(V("partner")-1)){Set("term",0);Add("lapses");Set("report",0);}
                    else
                    {
                        Cool("term");
                        if(V("term")==0)
                        {
                            Add("agreements");
                            if(V("report")>0)
                            {
                                Set("report",0);Add("published");ChangeRelation(V("partner")-1,n.Id,3,0,"Joint stewardship catalogue");
                                Minute(n,"Stewardship","The research partners published a joint catalogue.");
                            }
                        }
                    }
                    break;
                }
                int record=Latest(V("saved")),visible=0;
                for(int j=0;j<Math.Min(Terrain.Deposits.Count,256);j++)
                {
                    int i=(int)(((long)Day*256+j)%Terrain.Deposits.Count);
                    var d=Terrain.Deposits[i];
                    if(d.Kind==DepositKind.Forest&&ScienceVisible(n,d.Position)){visible=i+1;break;}
                }
                var guest=HasDiplomacy&&V("records")>0&&Reserve()?State.Nations.FirstOrDefault(x=>Partner(x.Id)):null;
                Head("Shared stewardship",$"Protected local records {V("records")} · reserve {(Reserve()?ScienceLocation(Terrain.Deposits[forest-1].Position):"none")} · joint term {V("term")} days · accords {V("agreements")} · lapses {V("lapses")}.\nDomestic protection costs timber output. A foreign research partner can recognise the register for six days.",
                    "Two joint stewardship terms",V("agreements")>=2);
                Act("custody","Adopt the custody charter","Open a domestic register for historic events and visible woodland.",4,8,V("open")>0?"Charter active.":null,()=>Set("open",1));
                Act("record","Preserve a domestic record",record==0?"Await a new domestic event.":$"Retain {State.History[record-1].Name} from day {State.History[record-1].Day}.",1,6,
                    V("open")==0||record==0?"Need a charter and a new record.":null,()=>{Set("saved",record);Add("records");});
                Act("reserve","Maintain a local reserve","Commit to reduced timber use around a visible forest.",2,8,
                    V("open")==0||visible==0||Reserve()||V("term")!=0?"Need a visible forest and a vacant register.":null,()=>Set("forest",visible));
                Act("joint","Share the protection register","Sustain visibility and the existing research pact for six days to earn a joint accord.",2,12,
                    !Reserve()||V("records")==0||guest==null||V("term")!=0?"Requires a domestic record, visible reserve and mutually known research partner.":null,()=>{
                        Set("partner",guest!.Id+1);Set("term",6);
                    });
                Act("release","Close the reserve","End the timber restriction outside an active joint term.",0,0,forest==0||V("term")!=0?"No free reserve.":null,()=>Set("forest",0));
                break;
            }
            case 655:
            {
                int branch=V("branch");
                if(b==null)
                {
                    if(V("trial")>0)
                    {
                        int support=BallotSupport(n)+V("hearings")*12;
                        if(branch==2&&n.Production[(int)R.Wood]+n.Production[(int)R.Stone]<=0)support-=10;
                        if(support>=V("threshold"))Add("good");
                        Cool("trial");
                        if(V("trial")==0)
                        {
                            if(V("good")>=3){Set("policy",branch);Add("transitions");}
                            else {Set("strain",5);Add("failures");}
                            Set("branch",0);Set("hearings",0);Set("good",0);Set("minority",0);
                        }
                    }
                    else Cool("strain");
                    break;
                }
                Head("The automation threshold",$"Support {BallotSupport(n)} · prior branch {V("policy")} · trial {branch} · remaining {V("trial")} days · target {V("threshold")} · qualifying days {V("good")}/3 · hearings {V("hearings")}/3 · strain {V("strain")} days.\nReach the target on three of five days. Industry loses ten support without timber or stone production. Failure causes five days of strain.",
                    "Complete a transition",V("transitions")>0,V("strain")>0?"Hold a public review or wait for strain to subside.":null);
                Act("assembly","Convene a transition assembly","Authorise competing service and industrial trials.",5,8,V("open")>0?"Assembly seated.":null,()=>Set("open",1));
                foreach(int k in new[]{1,2})
                    Act("trial"+k,k==1?"Test public service":"Test industrial automation",k==1?"Improve recovery at an industrial cost.":"Improve industrial output at a cost to recovery.",3,k==1?8:7,
                        V("open")==0||branch!=0||V("strain")>0||V("policy")==k?"Need an open assembly without a pending trial, current identical policy or strain.":null,()=>{
                            Set("branch",k);Set("threshold",57+(n.Id*13+Day*7+V("transitions"))%14);Set("trial",5);
                        });
                Act("hearing","Invite household testimony","Add twelve support to the rest of this trial.",1,11,branch==0||V("hearings")>=3?"Maximum three hearings per trial.":null,()=>Add("hearings"));
                Act("review","Hold a public review","Remove remaining strain after a failed trial.",2,10,V("strain")==0?"No strain.":null,()=>Set("strain",0));
                break;
            }
        }
        if(b!=null)FutureChoices(n,b,grade);
    }
}

public sealed partial class NationPolicy
{
    internal static void FutureEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        switch(s.Number)
        {
            case 641:change(E.Scouting,.03f*Math.Min(5,V("records")));break;
            case 642:
                if(V("path")==0||V("study")>0)break;
                change(E.Research,V("path")==1?.14f:-.05f);
                change(E.Industry,V("path")==2?.14f:-.05f);break;
            case 643:if(V("power")>0)change(V("service")==1?E.CivicBuilding:E.Hauling,.15f);break;
            case 644:
                if(V("term")>0)change(V("policy")==1?E.Recovery:E.Industry,.14f);
                if(V("dissent")>=4)change(E.Influence,-.09f);break;
            case 645:change(E.Construction,.045f*Math.Min(4,V("works")));break;
            case 646:if(V("grid")>0)change(E.Industry,.18f);break;
            case 647:change(E.Research,.04f*Math.Min(4,V("launches")));break;
            case 648:if(V("mirror")>0)change(E.Storage,.12f);change(E.Research,.03f*Math.Min(4,V("copies")));break;
            case 649:change(E.Research,.05f*V("observations"));break;
            case 650:if(V("term")>0)change(V("policy")==1?E.Training:E.Housebuilding,.2f);break;
            case 651:if(V("service")>0)change(V("pattern")==1?E.Repairs:E.Construction,.16f);break;
            case 652:if(V("wear")<8){if(V("rest")==0)change(E.Industry,.075f*V("work"));change(E.Hauling,.075f*(V("fleet")-V("work")));}break;
            case 653:if(V("local")>0)change(E.CivicBuilding,.16f);else if(V("supply")>0)change(E.Hauling,.10f);break;
            case 654:
                if(V("forest")>0){change(E.Timber,-.10f);change(E.Foraging,.15f);}
                if(V("term")>0)change(E.Influence,.15f);break;
            case 655:
                if(V("strain")>0)change(E.Influence,-.12f);
                if(V("policy")==0)break;
                change(E.Recovery,V("policy")==1?.18f:-.06f);change(E.Industry,V("policy")==2?.18f:-.06f);break;
        }
    }
}

internal static class SeatFutureRules
{
    internal static void Validate(SeatState s)
    {
        int V(string key)=>s.Read(key);
        bool ok=s.Accounts.Values.All(value=>value is >=0 and <=1000000)&&(s.Number switch
        {
            641=>V("days")<=11&&(V("days")>0||V("camp")==0),
            642=>V("rights")<=1&&V("path")<=2&&V("study")<=3&&V("known")<=3&&
                (V("path")==0?V("study")==0&&V("member")==0:V("member")>0&&V("rights")==1),
            643=>V("rerouted")<=1&&(V("service")!=0||V("rerouted")==0)&&V("network")<=1&&V("service")<=2&&V("power")<=8&&
                (V("service")==0?V("host")==0&&V("power")==0:V("host")>0&&V("network")==1),
            644=>V("orders")<=3&&V("term")<=4&&V("dissent")<=6&&V("policy")<=2&&((V("term")==0)==(V("policy")==0)),
            645=>(V("build")>0||V("lift")==0)&&V("stage")<=4&&V("build")<=7&&(V("build")==0||V("stage")==4),
            646=>V("rings")<=4&&V("light")<=24&&V("align")<=12&&V("grid")<=4&&V("work")<=7&&V("open")<=1&&(V("work")==0||V("rings")<4),
            647=>(V("flight")>0||V("relief")==0)&&V("flight")<=6&&V("failed")<=1&&V("sealed")<=1&&(V("flight")==0||V("founder")>0&&V("candidate")>0&&V("sealed")==1),
            648=>V("read")<=V("saved")&&V("archive")<=1&&(V("index")==0?V("primary")==0&&V("mirror")==0:V("archive")==1&&V("primary")>0&&V("mirror")!=V("primary")),
            649=>(V("verified")&~V("catalogue"))==0&&V("target")<=3&&V("optics")<=1&&V("calibration")<=7&&V("catalogue")<=7&&
                V("observations")==System.Numerics.BitOperations.PopCount((uint)V("catalogue"))&&(V("calibration")==0||V("target")>0&&V("optics")==1),
            650=>(V("vow")>0||V("beneficiary")==0)&&V("trust")<=1&&V("vow")<=2&&V("policy")<=2&&V("wait")<=CampaignDate.DaysPerYear&&V("term")<=8&&
                (V("vow")==0?V("deposit")==0&&V("wait")==0:V("trust")==1&&V("deposit")==6&&V("term")==0),
            651=>V("paired")<=1&&(V("service")>0||V("paired")==0)&&V("bench")<=1&&V("pattern")<=2&&V("kits")<=6&&V("service")<=3+V("paired")&&
                V("input")%3==0&&V("input")==V("kits")+V("used")&&(V("pattern")>0?V("bench")==1:V("input")==0&&V("service")==0),
            652=>V("rest")<=2&&(V("rest")==0||V("work")==1&&V("wear")+V("rest")<=8)&&V("fleet") is 0 or 2&&V("work")<=V("fleet")&&V("wear")<=8,
            653=>V("mandate")<=1&&V("supply")<=7&&V("run")<=8&&V("local")<=1&&(V("post")>0?V("mandate")==1:V("supply")+V("local")+V("run")==0),
            654=>V("report")<=1&&(V("term")>0||V("report")==0)&&V("open")<=1&&V("term")<=6&&V("partner")<=WorldSettings.MaximumNations&&
                (V("term")==0||V("forest")>0&&V("records")>0&&V("partner")>0),
            655=>(V("trial")>0||V("minority")==0)&&V("open")<=1&&V("trial")<=5&&V("branch")<=2&&V("hearings")<=3&&V("policy")<=2&&V("strain")<=5&&
                V("good")+V("trial")<=5&&(V("trial")==0?V("branch")==0:V("branch")>0&&V("threshold") is >=57 and <=70),
            _=>false
        });
        if(!ok)throw new InvalidDataException($"Invalid future programme #{s.Number}.");
    }
}
