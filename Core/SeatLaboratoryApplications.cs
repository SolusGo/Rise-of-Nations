using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class FieldEvidence
    {
        static int CropBalance(Building first,Building other)=>100000+(int)Math.Clamp(Math.Round(10*(first.CropStock-other.CropStock)),-100000,100000);
        internal void Laboratory(Func<List<Citizen>> staff)
        {
            Citizen? Assistant(int except=0)=>staff().FirstOrDefault(c=>ScienceWilling(c) && c.Id!=except);
            switch(s.Number)
            {
                case 254:
                    var engineer=Assistant();
                    Offer("audit-cycle","Inspect the installed controller",$"Use one wood and retain {engineer?.PersonalName} for two days at the certified rig. A safe operating run earns {3+grade} Industry support. Failure suspends the controller.",1,16,
                        engineer==null || V("mode")==0 || !Fresh(V("certified")) || Site(V("host"))==null || !Stock(Resource.Wood,1)?
                        "Needs a fresh certification, civilian technician and one wood.":null,2,V("host"),engineer?.Id??0,V("certified"),V("mode"),()=>Use(Resource.Wood,1));
                    break;
                case 255:
                    var inspector=Assistant();
                    Offer("inspect-air","Order an independent air survey",$"Keep pollution below three at post #{V("post")} for three inspections by {inspector?.PersonalName}. Successful work earns three trust and four Regional support. A breach raises the alarm.",2,10,
                        inspector==null || V("alert")!=0 || Site(V("post"))==null || V("days")<2 || !Fresh(V("restorations")+1)?
                        "Needs two logged observations at a clear post. One survey initially and after each restoration.":null,3,V("post"),inspector?.Id??0,V("restorations")+1);
                    break;
                case 256:
                    Resource material=V("medium")==1?Resource.Wood:Resource.Stone;
                    bool certified=V("medium")==1?V("wood")>0:V("stone")>0;
                    var damaged=certified?game.ReviewSites(n.Id).FirstOrDefault(x=>x.Nation==n.Id && x.Complete && x.Health>0 &&
                        x.Health<game.MaxStructureHealth(x) && Site(x.Id)!=null):null;
                    Offer("patch","Test a repair in service",$"Use one {material} at site #{damaged?.Id} under the published standard. After two reviews repair up to {8+grade*2}% of structural health. A lost site receives nothing.",1,15,
                        damaged==null || !Fresh(V("reports")) || !Stock(material,1)?"Publish a new standard and supply its material to a damaged, complete site.":null,
                        2,damaged?.Id??0,V("medium"),V("reports"),begin:()=>Use(material,1));
                    break;
                case 257:
                    var one=Site(V("a"));var other=Site(V("z"));
                    Offer("repeat-plots","Repeat the farm comparison","Keep both plots equally staffed for two days. Repeating the observed advantage or tie earns five Labour support. A reversal withdraws unsupported advice.",2,15,
                        one==null || other==null || V("method")==0 || V("result")+V("due")!=0 || !Fresh(V("comparisons"))?
                        "Issue fresh advice and retain its original plots.":null,2,V("a"),V("z"),V("comparisons"),one!=null && other!=null?CropBalance(one,other):0);
                    break;
                case 258:
                    var recorder=Assistant();
                    Offer("recount","Verify a wildlife record",$"{recorder?.PersonalName} watches the original visible group for two days. Compare its last published size with the live population and earn four Scholarship support without taking specimens.",1,15,
                        recorder==null || V("watch")<2 || V("wild")==0 || !Fresh(V("records")) || V("recordedGroup")!=V("wild")?
                        "Publish a record with two watch days left and keep its subject in view.":null,2,V("wild"),recorder?.Id??0,V("records"),V("base"));
                    break;
                case 259:
                    Offer("habitat","Measure woodland protection","Maintain the same grove’s timber exclusion until the season changes. A stable or growing colony extends protection for one season. Decline calls for another survey.",1,13,
                        V("forest")==0 || V("buffer")==0 || V("ants")==0 || !Fresh(Day+game.DaysToNextSeason)?
                        "Locate a nest and protect it before the next seasonal review.":null,game.DaysToNextSeason,V("forest"),V("ants"),Day+game.DaysToNextSeason);
                    break;
                case 260:
                    var assistant=Assistant(V("guide"));
                    Offer("practicum","Rehearse field recovery",$"Use two packs at home. {assistant?.PersonalName} and the guide practise documenting finds for two days. Future journeys by that guide take a day less. Rehearsal never awards an artefact.",1,12,
                        assistant==null || Person(V("guide"))==null || V("find")+V("ruin")!=0 || V("packs")<2 || V("trained")==V("guide")?
                        "Commission an untrained guide and recruit a second civilian between missions.":null,2,V("guide"),assistant?.Id??0,begin:()=>s.Add("packs",-2));
                    break;
                case 261:
                    Citizen? speaker=null;
                    int language=0;
                    if(V("entries")!=0)
                        foreach(Culture code in Enum.GetValues<Culture>())
                        {
                            if((V("languages")&(1<<(int)code))==0)continue;
                            speaker=staff().FirstOrDefault(c=>c.Id!=V("linguist") && ScienceWilling(c) && c.Speaks(code));
                            if(speaker!=null){language=(int)code+1;break;}
                        }
                    Offer("bilingual","Check the spoken glossary",$"Have {speaker?.PersonalName} check the compiler’s work for two days. Shorten interpreter delays and win four Commerce support. Foreign meetings still require a research pact.",2,14,
                        speaker==null || Person(V("linguist"))==null || !Fresh(V("entries"))?
                        "Document a new language and find a second local speaker.":null,2,V("linguist"),speaker?.Id??0,V("entries"),language);
                    break;
                case 262:
                    Offer("opposition","Hear the dissenting school","Keep the mentor and challenger available outside new debates for two days. Hearing the opposing school resolves a schism and wins support for the side excluded by the ruling.",1,14,
                        V("forum")!=0 || Person(V("mentor"))==null || Person(V("rival"))==null || !Fresh(V("debates"))?
                        "Resolve a new debate and retain both schools.":null,2,V("mentor"),V("rival"),V("debates"),V("position"));
                    break;
                case 263:
                    Offer("traverse","Verify the expedition marker","Keep the same scout within eight metres of the visible marker for two further days. Gain one survey pack and five Regional support. No automatic movement orders.",2,15,
                        V("end")!=0 || game.Competitor(n,V("scout"))==null || !Fresh(V("returns")) || V("lastMarker")!=V("returns")?
                        "Reach a new marker before beginning another journey.":null,2,V("scout"),V("east"),V("returns"),V("north"));
                    break;
                case 264:
                    int loser=V("otherFinalist");
                    Offer("collaborate","Commission a joint demonstrator","Spend one wood. Keep both finalists available for two days. The unsuccessful finalist receives the two gold fee for independent review and both gain morale.",2,16,
                        V("close")!=0 || !Fresh(V("awards")) || Person(V("winner"))==null || Person(loser)==null || !Stock(Resource.Wood,1)?
                        "Award the challenge and retain both finalists and one timber.":null,2,V("winner"),loser,V("awards"),begin:()=>Use(Resource.Wood,1));
                    break;
                case 265:
                    var third=staff().FirstOrDefault(c=>ScienceWilling(c) && c.Id!=V("author") && c.Id!=V("reviewer"));
                    Offer("independent","Commission a third reading",$"Invite {third?.PersonalName} to check two days of meal coverage before adoption. Staying within five percentage points earns five Scholarship support. Divergence invalidates the replication.",1,
                        Math.Abs(n.MealCoverage*100-V("reading"))<3?18:0,V("passed")==0 || third==null || Person(V("author"))==null || Person(V("reviewer"))==null || !Fresh(V("replications"))?
                        "Complete a fresh replication and appoint an independent third reader.":null,2,V("author"),third?.Id??0,V("replications"),V("reviewer"));
                    break;
            }
        }
        void ReviewLaboratory(int a,int b,int mark,bool last)
        {
            switch(s.Number)
            {
                case 254:
                    if(V("host")!=a || V("mode")!=mark || Person(b)==null)Result(false,"The technician or operating standard changed.");
                    else if(Site(a) is not {} rig || rig.Design?.Paused==true || rig.Health<game.MaxStructureHealth(rig)*.8f)
                    {Set("mode",0);Set("fault",1);Result(false,"The installed controller lost safe operating conditions.",-2);}
                    else if(last){Support(PoliticalInterest.Industry,3+grade);Result(true,"The installed controller passed its operating audit.",2);}
                    break;
                case 255:
                    if(V("post")!=a || Person(b)==null)Result(false,"The inspector or monitored post changed.");
                    else if(V("alert")>0)Result(false,"A new alert interrupted the independent clean-air survey.",-1);
                    else if(last){Support(PoliticalInterest.Regional,4);Result(true,"Three continuous clean inspections were recorded.",3);}
                    break;
                case 256:
                    if(Site(a) is not {} site)Result(false,"The work site is no longer available.");
                    else if(last)
                    {
                        float hp=game.MaxStructureHealth(site);
                        site.Health=Math.Max(site.Health,Math.Min(hp,site.Health+hp*(8+grade*2)/100));
                        Result(true,b==1?"The timber repair was installed.":"Masonry repairs were installed.",2);
                    }
                    break;
                case 257:
                    if(Site(a) is not {} farm || Site(b) is not {} control || V("a")!=a || V("z")!=b ||
                        game.Workers(a)==0 || game.Workers(a)!=game.Workers(b))Result(false,"The paired fields lost comparable staffing.");
                    else if(last)
                    {
                        bool confirmed=Math.Sign(CropBalance(farm,control)-mark)+2==V("method");
                        if(confirmed)Support(PoliticalInterest.Labour,5);
                        else {Set("method",0);Set("spoiled",1);}
                        Result(confirmed,confirmed?"The independent comparison supported the advice.":"Crop measurements changed. Issue fresh advice.",confirmed?2:-2);
                    }
                    break;
                case 258:
                    if(V("wild")!=a || Person(b)==null || game.WildById(a) is not {} group || group.Count<=0 || !game.CanTrack(n.Id,group))
                        Result(false,"The group or observer left the visible survey.");
                    else if(last)
                    {
                        Support(PoliticalInterest.Scholarship,4);
                        Result(true,$"The new count differed from the publication by {group.Count-mark}. No specimen removed.",2);
                    }
                    break;
                case 259:
                    if(V("forest")!=a || !last && V("buffer")==0 || a>game.Terrain.Deposits.Count ||
                        game.VisibilityAt(n.Id,game.Terrain.Deposits[a-1].Position)==Sight.Unexplored)
                        Result(false,"The grove was lost or the exclusion ended.");
                    else if(last)
                    {
                        bool healthy=V("ants")>=b;
                        if(healthy)Set("buffer",Math.Min(6,V("buffer")+1));
                        Result(healthy,healthy?"Protection maintained activity. Exclusion renewed for one season.":"Activity fell despite protection.",healthy?2:0);
                    }
                    break;
                case 260:
                    if(V("guide")!=a || Person(a)==null || Person(b)==null || V("ruin")!=0)Result(false,"Practice ended as the field team changed or deployed.");
                    else if(last)
                    {
                        Set("trained",a);Set("packs",Math.Min(10,V("packs")+2));
                        Result(true,"Practice packs repacked. The guide can now shorten a real expedition.",2);
                    }
                    break;
                case 261:
                    if(Person(a)==null || Person(b) is not {} speaker || V("linguist")!=a || !speaker.Speaks((Culture)(mark-1)))
                        Result(false,"The native speaker or compiler became unavailable.");
                    else if(last)
                    {Set("delay",Math.Max(0,V("delay")-2));Support(PoliticalInterest.Commerce,4);Result(true,"Local speakers checked the glossary.",2);}
                    break;
                case 262:
                    if(Person(a)==null || Person(b)==null || V("position")!=mark || V("forum")!=0)
                        Result(false,"The schools changed or a new debate opened.");
                    else if(last)
                    {
                        Set("schism",Math.Max(0,V("schism")-1));Support(mark==1?PoliticalInterest.Scholarship:PoliticalInterest.Regional,5);
                        Result(true,"The opposing school was heard without changing the public ruling.",2);
                    }
                    break;
                case 263:
                    Point position=new(b-10000,mark-10000);
                    if(game.Competitor(n,a) is not {} scout || V("end")!=0 || scout.Position.DistanceTo(position)>8 || !game.ScienceVisible(n,position))
                        Result(false,"The scout moved or lost sight of the marker.");
                    else if(last)
                    {Set("packs",Math.Min(2,V("packs")+1));Support(PoliticalInterest.Regional,5);Result(true,"The field party confirmed the marker and recovered a survey pack.");}
                    break;
                case 264:
                    if(Person(a) is not {} winner || Person(b) is not {} peer || V("winner")!=a)
                        Result(false,"The demonstration team withdrew. Preparation costs consumed the commission.");
                    else if(last)
                    {
                        peer.Wealth+=2;Encourage(winner,2+grade);Encourage(peer,2+grade);
                        Result(true,$"{peer.PersonalName} received the independent review fee.",2);
                    }
                    break;
                case 265:
                    if(V("passed")==0 || V("author")!=a || V("reviewer")!=mark)Result(false,"The protocol was withdrawn.");
                    else if(Person(a)==null || Person(b)==null || Person(mark)==null || Math.Abs(MathF.Round(n.MealCoverage*100)-V("reading"))>5)
                    {
                        Set("passed",0);Set("author",0);Set("reviewer",0);s.Add("failed",1);
                        Result(false,"The third reading did not confirm the original protocol. Register a new study.",-3);
                    }
                    else if(last){Support(PoliticalInterest.Scholarship,5);Result(true,"Three independent readers confirmed the finding. It may now be adopted.",3);}
                    break;
            }
        }
    }
}
