using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void WorkshopOrders(Nation n,SeatBoard? board,int grade)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int delta=1)=>s.Add(key,delta);
        int duration=3+grade;
        void Benefit(string count){Add(count);Set("orderDays",duration);}
        if(board==null)
        {
            if(V("orderDays")>0)Add("orderDays",-1);
            switch(s.Number)
            {
                case 321 when V("trial")>0:
                    if(V("kit")==0 || V("type")!=V("discipline") || V("supplied")!=V("run"))
                    {Set("trial",0);Add("misfits");Minute(n,"Tool trial interrupted","The issued tools were changed or expired.",-2);}
                    else
                    {
                        bool output=V("type") switch{
                            1=>n.Production[(int)R.Food]>0,2=>n.Production[(int)R.Stone]>0,
                            _=>V("worksite")>0 && WorksTarget(n,V("worksite")) is {} build && (int)(build.Progress*1000)>V("built")};
                        Add("trial",-1);
                        if(output)
                        {
                            Set("trial",0);Benefit("tested");Minute(n,"Tools proved","A matching harvest, quarry delivery or building milestone proved the kit. Repairs +8%.",2);
                        }
                        else if(V("trial")==0){Add("misfits");Minute(n,"Unused tools","No qualifying work during the trial. Regrind the rejected kit.",-2);}
                    }
                    break;
                case 324 when V("print")>0:
                    if(CareVolunteer(n,V("editor"))==null || V("backlog")>0)
                    {Set("print",0);Minute(n,"Gazette withdrawn","An editor left or overdue cabinet work took priority.",-1);}
                    else
                    {
                        Add("print",-1);
                        if(V("print")==0)
                        {Benefit("gazettes");CollectiveSide(s,PoliticalInterest.Regional,4);Minute(n,"Cabinet gazette","Regional offices received the gazette. Influence +8%.",2);}
                    }
                    break;
                case 325 when V("calibrate")>0:
                {
                    var worker=CareResident(n,V("operator"));
                    if(worker==null || worker.Workplace!=V("fitted") || V("working")==0 || V("fitted")!=V("machine"))
                    {Set("calibrate",0);Minute(n,"Machine trial cancelled","The drive or operator went out of service.",-1);}
                    else
                    {
                        Add("calibrate",-1);
                        if(V("calibrate")==0)
                        {
                            Set("life",Math.Min(12+grade,V("life")+3));Add("alignments");
                            worker.Happiness=Math.Min(100,worker.Happiness+4);Minute(n,"Drive aligned","The operator recovered up to three shifts of service life.",2);
                        }
                    }
                    break;
                }
                case 328 when V("observe")>0:
                {
                    var supervisor=CareVolunteer(n,V("supervisor"));
                    if(supervisor==null || V("observedLine")!=V("line") || V("service")==0)
                    {Set("observe",0);Minute(n,"Automation review interrupted","The supervisor or maintained controller was lost.",-2);}
                    else
                    {
                        Add("observe",-1);
                        if(V("cycles")>V("baseline"))
                        {
                            Set("observe",0);Benefit("observations");
                            Minute(n,"Observed factory run","A new batch passed the controller review. Research +8%.",2);
                        }
                        else if(V("observe")==0)Minute(n,"Automation review inconclusive","No new batch completed within two reviews.",-1);
                    }
                    break;
                }
                case 329 when V("pupil")>0:
                {
                    var student=ScienceFellow(n,V("pupil"));var teacher=ScienceFellow(n,V("tutor"));
                    if(student==null || teacher==null || V("master")!=teacher.Id || V("gallery")==0)
                    {Set("pupil",0);Minute(n,"Inlay class cancelled","A tutor, apprentice or demonstration piece is missing.",-2);}
                    else
                    {
                        Add("study",-1);
                        if(V("study")==0)
                        {
                            Set("trained",student.Id);Set("pupil",0);Add("students");student.Happiness=Math.Min(100,student.Happiness+4);
                            Minute(n,"Inlay class complete",$"{student.PersonalName} can take over the studio.",3);
                        }
                    }
                    break;
                }
                case 330 when V("commission")>0:
                {
                    var town=MissionStop(n,V("district"));
                    if(town==null || n.MealCoverage<.95f)
                    {Set("commission",0);Minute(n,"District test failed","The settlement was unavailable or food deliveries fell short.",-2);}
                    else
                    {
                        Add("commission",-1);
                        if(V("commission")==0)
                        {
                            MandateLoyalty(town,4);Benefit("connections");
                            Minute(n,"Water connection",town.Name+" accepted its aqueduct connection. Housebuilding +8%.",3);
                        }
                    }
                    break;
                }
            }
            return;
        }
        void Note(string line)=>board.Describe(board.Title,board.Briefing+"\n"+line);
        void Offer(string key,string title,string text,int cost,int ai,string? block,Action commit)=>
            board.Offer(key,title,text,cost,block,ai,()=>{commit();return text;});
        string? wait=V("orderDays")>0?"Wait for the previous order benefit to end.":null;
        if(wait!=null)Note($"Order benefit · {V("orderDays")} days");
        switch(s.Number)
        {
            case 321:
            {
                var site=V("type")==3?ReviewSites(n.Id).FirstOrDefault(x=>!x.Complete && WorksTarget(n,x.Id)!=null):null;
                Note($"Kits proved {V("tested")} · trial days {V("trial")}");
                Offer("prove","Test the issued kit",$"Show matching food or stone output, or progress at project #{site?.Id}, within two days to gain 8% repairs for {duration} days. A missed trial adds a reject.",1,
                    V("type")==3 && site==null?0:11,wait??(V("kit")<3 || V("run")>=V("supplied") || V("trial")>0 || V("type")==3 && site==null?
                    "Need a newly matched kit with three days of life and work to test.":null),()=>{
                        Set("trial",2);Set("run",V("supplied"));Set("discipline",V("type"));Set("worksite",site?.Id??0);Set("built",(int)((site?.Progress??0)*1000));
                    });break;
            }
            case 322:
            {
                var guests=Trials(n).Where(c=>CareResident(n,c.Id)!=null && c.Hunger>=10 && c.Position.DistanceTo(n.Capital)<=24+grade*4)
                    .DistinctBy(HouseholdAccount).OrderByDescending(c=>c.Hunger).Take(2).ToArray();
                Note($"Filled household jars {V("filled")}");
                Offer("fill","Fill two household jars","Release two jars and two food to separate hungry households. Protect five days of food and reduce each recipient’s hunger by ten.",0,13,
                    guests.Length<2 || V("jars")<2 || n.Amount(R.Food)-2<Math.Max(LockedReserve(n.Id),5*Rules.Meal*Math.Max(1,s.Census.Adults)) ||
                    !CanPayNearby(n.Id,new(){[R.Food]=2},n.Capital)?"Need two hungry households, two jars and two local surplus food.":null,()=>{
                        SpendNear(n.Id,R.Food,2,n.Capital);Add("jars",-2);Add("filled",2);
                        foreach(var c in guests)c.Hunger=Math.Max(0,c.Hunger-10);
                    });break;
            }
            case 323:
            {
                var need=Trials(n).Where(c=>CareResident(n,c.Id)!=null && (c.LastClothedDay==0 || Day-c.LastClothedDay>4))
                    .OrderByDescending(c=>c.Home==0).ThenBy(c=>c.Wealth).FirstOrDefault();
                Note($"Individual fittings {V("tailored")}");
                Offer("fit","Tailor a coat · "+need?.PersonalName,"Give up one bolt to clothe a resident due new clothing. Unhoused residents and poorer households have priority.",0,
                    need?.Home==0 || V("warm")>0?9:4,need==null || V("bolts")==0?"Need a spare bolt and an eligible resident.":null,()=>{
                        Add("bolts",-1);Add("tailored");need!.LastClothedDay=Day;need.Happiness=Math.Min(100,need.Happiness+3+grade);
                    });break;
            }
            case 324:
            {
                var writer=Trials(n).FirstOrDefault(c=>CareVolunteer(n,c.Id)!=null);
                Note($"Gazettes issued {V("gazettes")} · editorial days {V("print")}");
                Offer("gazette","Publish a cabinet gazette",$"Pay {writer?.PersonalName??"a volunteer"} two gold and use three sheets. Keep filings current for two reviews for 8% influence for {duration} days.",2,
                    V("paper")>=5?9:0,wait??(V("backlog")>0 || writer==null || V("paper")<3 || V("print")!=0?"Need a free editor, three sheets and current filings.":null),()=>{
                        Add("paper",-3);writer!.Wealth+=2;Set("print",2);Set("editor",writer.Id);
                    });break;
            }
            case 325:
            {
                var worker=V("fitted")==0?null:ReviewRoster(n.Id).FirstOrDefault(c=>c.Workplace==V("fitted") && CareResident(n,c.Id)!=null);
                Note($"Operating {V("working")} · alignments {V("alignments")} · days remaining {V("calibrate")}");
                Offer("align","Align the drive · "+worker?.PersonalName,"Pay the current operator two gold to monitor the same drive for two shifts. Restore up to three shifts. Once per installation.",2,
                    V("life")<=8?10:0,worker==null || V("life")<3 || V("calibrate")>0 || V("adjusted")>=V("upgrades")?"Requires a working, unadjusted drive with at least three shifts and an operator.":null,()=>{
                        Set("adjusted",V("upgrades"));Set("machine",V("fitted"));Set("operator",worker!.Id);worker.Wealth+=2;Set("calibrate",2);
                    });break;
            }
            case 326:
            {
                var project=ReviewSites(n.Id).Where(x=>x.Nation==n.Id && x.Complete && x.Health>0 && x.Health<MaxStructureHealth(x) &&
                    x.Improvement==null && WorksTarget(n,x.Id)!=null).MinBy(x=>x.Health/MaxStructureHealth(x));
                Note($"Certified components installed {V("installed")} · last part #{V("part")}");
                Offer("install","Install the latest certified part",$"Fit the component to {project?.Kind} #{project?.Id}. Restore up to {12+grade*4} health after inspection. One repair per certification.",1,12,
                    project==null || V("part")==V("certified")?"Need a new certificate and a damaged building without active improvement.":null,()=>{
                        project!.Health=Math.Min(MaxStructureHealth(project),project.Health+12+grade*4);Set("part",V("certified"));Add("installed");
                    });break;
            }
            case 327:
            {
                var school=CommerceHosts(n).FirstOrDefault(x=>x.Kind is B.School or B.Toolworks);
                Note($"Workshop classes {V("classes")}");
                Offer("reuse","Offer a workshop class",$"Use three debris at {school?.Kind} #{school?.Id} instead of reclaiming timber. Gain 8% research for {duration} days and labour standing.",1,
                    V("debris")>=6?10:4,wait??(V("debris")<3 || school==null?"Requires three debris and a working school or toolworks.":null),()=>{
                        Add("debris",-3);Benefit("classes");CollectiveSide(s,PoliticalInterest.Labour,4);
                    });break;
            }
            case 328:
            {
                var supervisor=Trials(n).FirstOrDefault(c=>CareVolunteer(n,c.Id)!=null);
                Note($"Observed batches {V("observations")} · audit days {V("observe")}");
                Offer("monitor","Observe an automated run",$"Pay {supervisor?.PersonalName??"an observer"} two gold to verify a new batch within two reviews. Keep the same controller serviced to gain 8% research for {duration} days.",2,8,
                    wait??(V("service")<3 || V("observe")>0 || supervisor==null?"Need an observer and a controller with three days of service.":null),()=>{
                        supervisor!.Wealth+=2;Set("supervisor",supervisor.Id);Set("observe",2);Set("baseline",V("cycles"));Set("observedLine",V("line"));
                    });break;
            }
            case 329:
            {
                var master=ScienceFellow(n,V("master"));var student=Trials(n).FirstOrDefault(c=>c!=master && ScienceFellow(n,c.Id)!=null);
                var successor=ScienceFellow(n,V("trained"));
                Note($"Apprentices trained {V("students")} · tutor #{V("tutor")} · apprentice #{V("pupil")} · trained successor {successor?.PersonalName??"vacant"}");
                Offer("teach","Invite an apprentice",$"Use a gallery piece for a two-day inlay class with {student?.PersonalName??"a volunteer"}. Keep both roles and the exhibit until completion.",1,12,
                    V("gallery")==0 || master==null || student==null || V("pupil")!=0 || successor!=null?"Need a master, a volunteer, an exhibit and an open place.":null,()=>{
                        Set("tutor",master!.Id);Set("pupil",student!.Id);Set("study",2);Set("trained",0);
                    });
                Offer("succeed","Hand over the studio","The trained apprentice takes the studio at skill four. The collection stays on display. The rest period continues.",0,master==null?15:0,
                    successor==null || master==successor?"No available trained successor.":null,()=>{
                        Set("master",successor!.Id);Set("skill",4);Set("trained",0);Add("handoffs");
                    });break;
            }
            case 330:
            {
                var town=VotingTowns(n).OrderBy(t=>t.Id==V("district")).ThenBy(t=>t.Loyalty).FirstOrDefault();
                Note($"Connected districts {V("connections")} · inspection days {V("commission")}");
                Offer("connect","Connect "+(town?.Name??"a district"),$"Spend two timber and keep meals reliable through two reviews. Earn four loyalty and 8% housebuilding for {duration} days. One attempt per new aqueduct section.",1,11,
                    wait??(V("stages")<=V("linked") || V("commission")>0 || town==null || !CanPayNearby(n.Id,new(){[R.Wood]=2},town.Center)?"Requires a new section, an accessible settlement and two local timber.":null),()=>{
                        SpendNear(n.Id,R.Wood,2,town!.Center);Set("district",town.Id);Set("linked",V("stages"));Set("commission",2);
                    });break;
            }
        }
    }
}

internal static class WorkshopOrderRules
{
    internal static bool Valid(SeatState s)
    {
        int V(string k)=>s.Read(k);
        return s.Accounts.Count<=128 && V("orderDays")<=7 && (s.Number switch
        {
            321=>V("trial")<=2 && V("discipline")<=3 && V("run")<=V("supplied"),
            324=>V("print")<=2 && (V("print")==0 || V("editor")>0),
            325=>V("calibrate")<=2 && V("adjusted")<=V("upgrades") && V("working")<=1 && (V("calibrate")==0 || V("operator")>0 && V("machine")>0),
            326=>V("installed")<=V("part") && V("part")<=V("certified"),
            328=>V("observe")<=2 && (V("observe")==0 || V("supervisor")>0 && V("observedLine")>0),
            329=>V("study")<=2 && (V("pupil")==0 || V("study")>0 && V("pupil")!=V("tutor") && V("tutor")>0),
            330=>V("connections")<=V("linked") && V("linked")<=V("stages") && V("commission")<=2 && (V("commission")==0 || V("district")>0),
            _=>true
        });
    }
}
