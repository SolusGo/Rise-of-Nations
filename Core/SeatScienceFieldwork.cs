using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private RuinedSite? ScienceRuin(Nation n,int id)
    {
        if(id!=0 && State.Ruins.TryGetValue(id,out var current) && current.Nation==n.Id && current.ClearedDay==0 &&
            ScienceVisible(n,current.Position))return current;
        if(id!=0)return null;
        return State.Ruins.Values.Where(r=>r.Nation==n.Id && r.RestoredBy==0 && r.ClearedDay==0 &&
            ScienceVisible(n,r.Position) && At(r.Position)==null).MinBy(r=>r.Day);
    }

    private void ScienceFieldwork(Nation n,SeatBoard b,Citizen[] people,int grade)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        int days=V("days"),risk=V("risk");
        var volunteer=people.MaxBy(c=>c.CareerStudy?.Work??0);
        switch(s.Number)
        {
            case 248:
            {
                int slots=V("slots"),samples=V("motion")+V("light");
                var host=CommerceHosts(n).Where(t=>t.Kind is B.TownHall or B.School or B.University or B.ResearchInstitute or B.Observatory &&
                    Enumerable.Range(0,slots).All(i=>V("lab"+i)!=t.Id)).MinBy(t=>t.Id);
                var material=CommerceStock(n,R.Stone,2);
                ScienceBrief(n,b,"Independent observations",$"Instruments {slots}/3 · Motion {V("motion")}/9 · Light {V("light")}/9 · Replications {V("replications")} · Interference {risk}/6\n"+
                    "Choose one observation programme per session. Alternating subjects limits interference. Replication needs three readings in each subject and a different reviewer.",
                    "Replicate three paired studies",V("replications")>=3,risk>=4?"Readings disagree. Reset instruments before the next session.":null);
                b.Offer("instrument","Install an observation instrument",$"Use two local stone for a support at {host?.Kind.ToString()??"a free host"}. Each active instrument produces one reading.",4,
                    slots>=3 || host==null?"One instrument per working site.":material.Problem,slots==0?82:61,()=>
                {if(!material.Debit())return "Instrument support unavailable.";Set("lab"+slots,host!.Id);Add("slots");return $"Instrument commissioned at {host.Kind} #{host.Id}.";});
                int online=Enumerable.Range(0,slots).Count(i=>CollectiveSite(n,V("lab"+i))!=null);
                foreach(bool light in new[]{false,true})
                {
                    string key=light?"light":"motion";int study=light?2:1;
                    b.Offer(key,light?"Study light":"Study motion",$"{volunteer?.PersonalName??"A volunteer"} operates {online} instruments. Repeating a study adds two interference.",1,
                        online==0 || volunteer==null?"Requires a staffed station and volunteer.":V(key)>=9?"Enough readings.":risk>=4?"Recalibrate.":null,
                        V(key)<=V(light?"motion":"light")?83:47,()=>
                    {
                        Set(key,Math.Min(9,V(key)+online));Set("risk",V("study")==study?risk+2:Math.Max(0,risk-1));
                        Set("study",study);Set("operator",volunteer!.Id);return $"{online} {key} readings recorded.";
                    });
                }
                var reviewer=people.FirstOrDefault(c=>c.Id!=V("operator"));
                b.Offer("replicate","Request an independent replication",$"{reviewer?.PersonalName??"A second scholar"} checks the paired data. Confirmed results improve research for {5+grade} days.",2,
                    V("light")<3 || V("motion")<3 || reviewer==null || risk>=4?"Needs paired readings and an independent reviewer.":null,88,()=>
                {Add("light",-3);Add("motion",-3);Set("days",5+grade);Add("replications");return $"{reviewer!.PersonalName} confirmed the observations.";});
                b.Offer("reset","Discard anomalous readings",$"Clear interference, discarding up to {Math.Min(2,samples)} readings.",0,risk==0?"No anomalies.":null,risk>=4?97:0,()=>
                {Set("motion",Math.Max(0,V("motion")-1));Set("light",Math.Max(0,V("light")-1));Set("risk",0);Set("study",0);return "The instruments were reset.";});
                break;
            }
            case 249:
            {
                var ruin=ScienceRuin(n,V("ruin"));
                var curator=ScienceFellow(n,V("curator"));
                bool building=ruin is {RestoredBy:>0};
                string cost=ruin==null?"":string.Join(", ",Rules.Buildings[ruin.Kind].Cost.Select(p=>$"{p.Value:0.#} {p.Key}"));
                ScienceBrief(n,b,"The historical survey",$"Curator {curator?.PersonalName??"vacant"} · {(ruin==null?"No visible national ruins":$"{ruin.Kind} #{ruin.Id} lost on day {ruin.Day}")} · Records {V("records")}/3 · Reconstructions {V("restored")}\n"+
                    "Excavate existing national ruins. Document the surviving architecture and restore the original structure with normal construction costs. Lost inventory stays lost.",
                    "Complete a documented reconstruction",V("restored")>0,risk>0?"The archive lost access to the site. Restore visibility or close the file.":null);
                b.Offer("curator","Appoint a curator","Open a register of existing national ruins with a willing scholar.",1,
                    curator!=null || volunteer==null?"No vacancy or volunteer.":null,80,()=>
                {Set("curator",volunteer!.Id);return $"{volunteer.PersonalName} opened the register.";});
                b.Offer("excavate","Document the oldest visible ruin",$"Recover archival details and begin {Math.Max(1,3-grade/2)} days of examination. No salvage is collected.",4,
                    curator==null || ruin==null || V("ruin")>0?"Requires a curator and an unregistered visible ruin.":null,83,()=>
                {
                    Set("ruin",ruin!.Id);Set("records",Math.Min(3,grade/2));Add("excavations");
                    return $"Day {ruin.Day} · {ruin.Kind} at {ScienceLocation(ruin.Position)}, {ruin.Architecture}, level {ruin.Level}.";
                });
                string? problem=V("ruin")==0 || V("records")<3 || ruin==null || risk>0?"Complete a visible site survey.":
                    building?"Restoration is under way.":PlacementProblem(n.Id,ruin.Kind,ruin.Position);
                b.Offer("rebuild","Authorise historic reconstruction",$"Use normal construction and supply orders. {cost}. Existing claims and heritage protections apply.",0,
                    problem,ruin!=null && n.Treasury>=Rules.Buildings[ruin.Kind].Cost.GetValueOrDefault(R.Gold)+s.Reserve?91:0,()=>
                    Rebuild(n.Id,ruin!.Id)??$"Rebuilding {ruin.Kind} with its historic design.");
                b.Offer("archive","Close this excavation","Release the register without changing construction or recovering supplies.",0,
                    V("ruin")==0?"No file open.":null,risk>0?95:0,()=>{Set("ruin",0);Set("records",0);Set("risk",0);return "Excavation file closed.";});
                break;
            }
            case 250:
            {
                int count=V("deposits"),reach=44+grade*14;
                int index=-1;
                float distance=float.PositiveInfinity;
                for(int i=0;i<Terrain.Deposits.Count;i++)
                {
                    var d=Terrain.Deposits[i];
                    if(d.Kind is not (DepositKind.Stone or DepositKind.Iron) || !ScienceVisible(n,d.Position))continue;
                    float length=d.Position.DistanceTo(n.Capital);
                    if(length>reach || length>=distance || Enumerable.Range(0,count).Any(j=>V("ore"+j)==i+1))continue;
                    distance=length;index=i;
                }
                string Note(int i)
                {
                    int id=V("ore"+i)-1;
                    if((uint)id>=Terrain.Deposits.Count)return "Archived";
                    var d=Terrain.Deposits[id];
                    return VisibilityAt(n.Id,d.Position)==Sight.Unexplored?"Archived":$"{d.Kind} {ScienceLocation(d.Position)}";
                }
                string chart=string.Join(" · ",Enumerable.Range(0,count).Select(Note));
                ScienceBrief(n,b,"The geological atlas",$"Deposits {count}/10 · Range {reach} m · Unchecked records {risk}/4 · {chart}\n"+
                    "Survey only visible mineral resources. Assess elevation and terrain slope before publishing guidance for quarries or mines. A guide never creates raw material.",
                    "Publish both stone and iron maps",V("published")==3,risk>=2?"The field register awaits verification. Check the survey records.":null);
                b.Offer("office","Establish the surveying office","Create a local archive. A survey still needs visible terrain and a willing observer.",1,V("office")>0?"Archive open.":null,70,()=>
                {Set("office",1);return "The geological register opened.";});
                b.Offer("geology","Survey the nearest visible deposit","Record mineral type, position, elevation and slope.",3,
                    V("office")==0 || volunteer==null?"Need an office and a volunteer.":index<0 || count>=10?"Scout additional stone or iron within range.":risk>=2?"Check existing records.":null,83,()=>
                {
                    var d=Terrain.Deposits[index];Set("ore"+count,index+1);Add("deposits");Add("risk");
                    Set("pending",V("pending")|(d.Kind==DepositKind.Stone?1:2));
                    return $"{volunteer!.PersonalName} · {d.Kind} {ScienceLocation(d.Position)}, {Terrain.Height(d.Position):0.0} m, slope {Terrain.Slope(d.Position):P0}.";
                });
                b.Offer("verify","Check the survey records","Confirm pending mineral types and clear the field backlog.",1,risk==0?"No observations.":null,86,()=>
                {Set("known",V("known")|V("pending"));Set("pending",0);Set("risk",0);return "Resource map verified.";});
                foreach(bool quarry in new[]{true,false})
                {
                    int type=quarry?1:2;
                    b.Offer(quarry?"quarry":"mine",quarry?"Publish quarry guidance":"Publish mining guidance",$"Improve {(quarry?"stone":"iron")} extraction for {5+grade} days at a cost to the other sector.",1,
                        (type&V("known"))==0 || days>0?"Need a verified mineral and an open publication slot.":null,(type&V("published"))==0?88:60,()=>
                    {Set("guide",type);Set("published",V("published")|type);Set("days",5+grade);return "The geological atlas entered use.";});
                }
                break;
            }
            case 251:
            {
                var site=CollectiveSite(n,V("station"));
                var host=CommerceHosts(n).Where(x=>x.Kind is B.Observatory or B.Watchtower or B.TownHall).OrderByDescending(x=>x.Kind==B.Observatory).FirstOrDefault();
                var warning=State.Weather.Values.FirstOrDefault(w=>w.Nation==n.Id && Day>=w.WarnedDay && Day<w.Starts && !w.Prepared &&
                    State.Buildings.TryGetValue(w.Site,out var building) && building.Nation==n.Id && building.Health>0);
                var season=(Season)(((int)CurrentSeason+1)%4);
                float growth=SeasonalGrowth(site?.Position??n.Capital,season);
                string watch=warning==null?"No public warning":$"{warning.Kind} on day {warning.Starts}";
                ScienceBrief(n,b,"Local weather records",$"Station #{site?.Id??0} · Readings {V("readings")}/8 · {watch} · Forecasts {V("forecasts")} · {season} in {DaysToNextSeason} days\n"+
                    $"Next season’s local growth factor {growth:P0}. A seasonal outlook is independent of incident warnings. Respond only to warnings already received.",
                    "Issue four seasonal outlooks and prepare for a real warning",V("forecasts")>=4 && V("prepared")>0,risk>0?"The local weather record was interrupted. Restore the station or recruit an observer.":null);
                b.Offer("station","Establish a weather station",$"Appoint {volunteer?.PersonalName??"an observer"} to record weather at {host?.Kind.ToString()??"a local site"}.",3,
                    site!=null && ScienceFellow(n,V("observer"))!=null?"Already observing.":volunteer==null || host==null?"Needs a host and a willing observer.":null,90,()=>
                {Set("observer",volunteer!.Id);Set("station",host!.Id);Set("risk",0);return $"{volunteer.PersonalName} established the local watch.";});
                b.Offer("outlook","Issue a seasonal outlook",$"Spend two observations. Support {(growth<1?"food reserves":"farm yields")} for {6+grade} days.",1,
                    V("readings")<2 || risk>0 || V("outlook")==Day+DaysToNextSeason?"Requires two readings and an unpublished seasonal outlook.":null,82,()=>
                {
                    Set("outlook",Day+DaysToNextSeason);Add("readings",-2);Add("forecasts");Set("days",6+grade);Set("short",growth<1?1:0);
                    return $"{season} outlook · {growth:P0} local growth.";
                });
                var cost=warning==null?new Dictionary<R,float>():WeatherResponse(warning).Cost;
                b.Offer("prepare","Respond to the public warning",warning==null?"Await a warning.":WeatherResponse(warning).Name+" · "+string.Join(", ",cost.Select(p=>$"{p.Value} {p.Key}")),0,
                    site==null || warning==null || risk>0?"Requires an active weather station and public warning.":
                    !CanPayNearby(n.Id,cost,warning.Center)?"Move materials to the threatened site.":null,n.Treasury>=s.Reserve+cost.GetValueOrDefault(R.Gold)?97:0,()=>
                {if(PrepareWeather(n.Id,warning!.Id) is {} error)return error;Add("prepared");return $"{warning.Kind} precautions completed.";});
                break;
            }
            case 252:
            {
                var ship=State.Vessels.Values.FirstOrDefault(x=>x.Nation==n.Id && x.Health>0 && x.Kind!=VesselKind.Warship &&
                    HasCrew(x) && ScienceVisible(n,x.Position) && Water.Open(x.Position));
                ScienceBrief(n,b,"Coastal sounding expeditions",$"Charts {V("charts")}/6 · Ship #{V("ship")} · Voyage {days} days · Distinct stations {V("samples")}/3 · Soundings {V("depth")/10f:0.0} m · Voyages {V("voyages")}\n"+
                    "Commission a crewed civilian ship. Sail to three visible locations at least 12 m apart. The institute never reroutes the vessel. Current assignments continue.",
                    "Complete two coastal expeditions",V("voyages")>=2,risk>0?"Contact was lost or the route expired. Review the log before sailing again.":null);
                b.Offer("charts","Prepare a coastal chart kit","Stock three survey charts for the next voyage.",2,V("charts")>3?"Chart locker full.":null,V("charts")<3?79:0,()=>
                {Add("charts",3);return "Coastal chart kit prepared.";});
                b.Offer("expedition","Commission an expedition",$"Use three charts to sample depth from {ship?.Kind.ToString()??"a civilian ship"} for {9+grade} days.",4,
                    V("charts")<3 || days>0 || risk>0?"Requires three charts and an open log.":ship==null?"Launch a crewed civilian ship in visible, navigable water.":null,87,()=>
                {Add("charts",-3);Set("days",9+grade);Set("ship",ship!.Id);Set("samples",0);Set("depth",0);return $"Voyage commissioned aboard #{ship.Id}.";});
                b.Offer("review","Review the expedition log","Close an incomplete voyage and clear the failed log. Chart supplies are spent.",0,
                    risk==0 && days==0?"No active or failed voyage.":null,risk>0?94:0,()=>
                {Set("ship",0);Set("days",0);Set("risk",0);Set("samples",0);return "The incomplete log was archived.";});
                break;
            }
            case 253:
            {
                int problem=V("problem"),a=V("width"),h=V("height");
                string question=problem switch{1=>$"Area of a {a} by {h} m rectangle?",2=>$"Perimeter of a {a} by {h} m rectangle?",
                    3=>$"Area of a triangle with base {a} m and height {h} m?",_=>"Choose a planning seminar."};
                int answer=problem switch{1=>a*h,2=>2*(a+h),_=>a*h/2};
                string unit=problem==2?"m":"m²";
                ScienceBrief(n,b,"Geometry for public works",$"Tutor {ScienceFellow(n,V("tutor"))?.PersonalName??"vacant"} · Proofs {V("proofs")} · Planning credits {V("credits")}/9 · Errors {risk}/3\n"+
                    $"{question} Correct proofs unlock district, perimeter and garden planning grants. A wrong answer delays planning.",
                    "Demonstrate all three planning methods",V("methods")==7,risk>=2?"The class needs revision. Attend a tutorial before attempting the next proof.":null);
                b.Offer("seminar","Convene a planning seminar","Prepare an area or perimeter problem with a willing tutor.",3,
                    problem>0 || volunteer==null?"Finish the current problem or recruit a tutor.":null,V("credits")<3?76:0,()=>
                {
                    Set("problem",1+V("proofs")%3);Set("width",2*(3+grade+RandomInt(Day+n.Id,5)));Set("height",3+RandomInt(Day*17+n.Id,7));
                    Set("tutor",volunteer!.Id);return $"{volunteer.PersonalName} opened the geometry class.";
                });
                if(problem>0)
                    for(int i=0;i<3;i++)
                    {
                        int proposed=answer+((i+V("proofs")+h)%3-1)*2;
                        b.Offer("answer-"+i,$"{proposed} {unit}","Submit one solution. A correct answer yields two planning credits.",0,
                            risk>=2?"Complete a tutorial.":null,proposed==answer?92:0,()=>
                        {
                            if(proposed!=answer){Add("risk");return "The dimensions do not match. Recheck the formula.";}
                            Add("proofs");Set("credits",Math.Min(9,V("credits")+2));Set("methods",V("methods")|(1<<(problem-1)));
                            Set("risk",0);Set("problem",0);return $"Confirmed · {answer} {unit}.";
                        });
                    }
                b.Offer("tutorial","Review the formula","Area equals width times height. Perimeter is twice their sum. Triangle area is half base times height.",0,
                    risk==0?"No errors to review.":null,95,()=>{Set("risk",0);return "The class reviewed the formula.";});
                foreach(int method in new[]{1,2,3})
                {
                    string topic=method switch{1=>"Housing",2=>"Fortification",_=>"Farm layout"};
                    b.Offer("grant-"+method,topic+" plan",$"Spend two credits on a {5+grade}-day building grant.",0,
                        V("credits")<2 || days>0 || (V("methods")&(1<<(method-1)))==0?"Complete the matching proof and keep two credits free.":null,85,()=>
                    {Add("credits",-2);Set("grant",method);Set("days",5+grade);return $"{topic} plan adopted.";});
                }
                break;
            }
        }
    }
}
