using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class PersonaOffice
    {

        void Giving()
        {
            var beneficiary=Member("partner");
            if(Review)
            {
                if(!Busy)return;
                if(beneficiary==null || Site()==null){Finish(false,"gifts","A beneficiary withdrew or the public host closed.");return;}
                if(beneficiary.Position.DistanceTo(Site()!.Position)<=20+Grade*5)Add("visits");
                if(Last)
                {
                    bool met=V("visits")>=2;
                    if(met){beneficiary.Happiness=Math.Min(100,beneficiary.Happiness+6);Set("last",beneficiary.Id);Reward();}
                    Finish(met,"gifts",met?$"{beneficiary.PersonalName} completed the voluntary programme.":"The project lacked local participation.");
                }
                return;
            }
            var host=Sites().FirstOrDefault(x=>x.Kind is B.School or B.MeetingHouse or B.TownHall);
            Show("A personal matching gift",$"Leader wealth {Leader?.Wealth:0.0} · Beneficiary {beneficiary?.PersonalName??"vacant"} · Personal gifts {V("personal")} · Causes completed {V("gifts")}\n"+
                "Donate one personal gold to a less wealthy volunteer. Spend two public gold on the venue. Attend twice in four days. Gifts remain with recipients if the programme closes.",
                "Complete four public causes",V("gifts")>=4,"Attendance fell short. Choose volunteers closer to a working venue.");
            Charter("cause","Create a public trust","Sponsor projects with personal gifts and public venue funding.",3);
            foreach(var c in Pool().Where(c=>c.Id!=V("last") && c.Id!=n.Leader?.Citizen).OrderBy(c=>c.Wealth).Take(5))
                Offer("give-"+c.Id,"Sponsor "+c.PersonalName,$"Wealth {c.Wealth:0.0} · Venue #{host?.Id??0} · The leader gives one personal gold.",2,
                    !Free || host==null || Leader is not {Wealth:>=1} donor || c.Wealth>=donor.Wealth?"Need a wealthier donor and an open venue.":null,73,()=>
                {Leader!.Wealth-=1;c.Wealth+=1;Add("personal");Set("site",host!.Id);Set("partner",c.Id);Set("visits",0);Begin(4);return "Personal gold transferred and venue funded.";});
            Extend("Fund extra attendance time");Reset("Conclude the cause");
        }

        void Gardener()
        {
            bool Garden(Building b)=>b.Kind is B.Farm or B.Pasture or B.House or B.Farmhouse or B.MeetingHouse;
            if(Review)
            {
                if(!Busy)return;
                var a=Site("start");var z=Site();var grower=Member("grower");
                if(a==null || z==null || grower==null || grower.Workplace!=a.Id)
                {Finish(false,"gardens","The garden path lost its cultivated plot, neighbour or grower.");return;}
                if(V("fieldTrial")>0 || n.Production[(int)R.Food]>0 && sim.OnDuty(a))Add("harvests");
                Set("fieldTrial",0);
                if(Last)
                {
                    bool ok=V("harvests")>=3;
                    if(ok)
                    {
                        Set("plot"+(V("gardens")%6),z.Id);Reward();
                        foreach(var c in sim.ReviewRoster(Id).Where(c=>c.Nation==Id && c.Health>0 && c.Home==z.Id))
                            c.Happiness=Math.Min(100,c.Happiness+5);
                    }
                    Finish(ok,"gardens",$"Recorded {V("harvests")} harvests along the cultivated path.");
                }
                return;
            }
            var beds=Enumerable.Range(0,6).Select(i=>V("plot"+i)).Where(x=>x>0 && sim.CollectiveSite(n,x)!=null).ToHashSet();
            var plots=Sites().Where(Garden).ToArray();
            var farms=plots.Where(x=>x.Kind is B.Farm or B.Pasture).ToArray();
            int reach=25+Grade*5;
            Show("A chain of gardens",$"Farm #{V("start")} · Garden #{V("site")} · Harvests {V("harvests")} · Live links {beds.Count} · Gardens {V("gardens")}\n"+
                $"Connect each garden to a working food plot and, after the first, to another garden within {reach} m. Three productive days in four cheer local residents.",
                "Maintain four connected gardens",beds.Count>=4,"A plot lost service. Check staffing and crops before planting again.");
            Charter("grounds","Found public gardens","Plan cultivated routes around existing homes, halls and food plots.",3);
            foreach(var target in plots.Where(x=>!beds.Contains(x.Id)).Take(7))
            {
                var source=farms.Where(x=>x!=target).MinBy(x=>target.Position.DistanceTo(x.Position));
                var worker=source==null?null:sim.ReviewRoster(Id).FirstOrDefault(c=>c.Workplace==source.Id && sim.CareVolunteer(n,c.Id)!=null);
                bool joins=beds.Count==0 || beds.Any(i=>sim.CollectiveSite(n,i)!.Position.DistanceTo(target.Position)<=reach);
                Offer("plant-"+target.Id,$"Cultivate {target.Kind} #{target.Id}",$"Grower {worker?.PersonalName??"vacant"} · Source #{source?.Id??0} · Two nearby timber for beds.",0,
                    !Free || !joins || worker==null || source==null || source.Position.DistanceTo(target.Position)>reach || !sim.WorksLocal(target,R.Wood,2)?"Need nearby gardens, timber and a willing grower.":null,74,()=>
                {
                    sim.SpendNear(Id,R.Wood,2,sim.BuildingEntrance(target));Set("grower",worker!.Id);Set("start",source!.Id);Set("site",target.Id);
                    Set("harvests",0);Set("fieldTrial",0);Begin(4);return "The cultivated path was planted.";
                });
            }
            Extend("Allow another planting season");Reset("Close the failed planting");
        }

        void Reform()
        {
            int stage=V("phases")%3;
            string[] labels=["Listen to the public","Build public confidence","Enact a reform"];
            if(Review)
            {
                if(!Busy)return;
                int count=S.Census.Adults;
                bool ok=stage switch
                {
                    0=>Member("speaker")!=null && count>0 && S.Census.Mood.Sum()>=count*55,
                    1=>S.Trust>=58 && n.MealCoverage>=.9f,
                    _=>S.Legislated>V("law") && S.Statutes.Count>0
                };
                if(ok)Add("backing");
                if(V("backing")>=(stage==2?1:3))
                {
                    Reward();CollectiveSide(S,PoliticalInterest.Labour,3);
                    Finish(true,"phases",labels[stage]+" succeeded.");
                }
                else if(Last)Finish(false,"phases","The reform lost public backing.");
                return;
            }
            var voice=Pool().FirstOrDefault(c=>c.Id!=n.Leader?.Citizen);
            string[] details=["Maintain adult happiness of 55 for three reviews with a volunteer speaker.","Sustain trust of 58 and 90% meals for three reviews.","Pass a new law through ordinary legislative procedures."];
            Show("The reform campaign",$"Stage {stage+1} · {labels[stage]} · Backing {V("backing")} · Completed phases {V("phases")}\n"+
                "Build a mandate through public hearings, confidence and a genuine legislative decision. Campaign activity costs trade.",
                "Complete a full reform campaign",V("phases")>=3,"The reform stalled. Restore confidence or change the proposed law.");
            Charter("reform","Adopt a reform charter","Seek reform through hearings and the legislative process.",3);
            Offer("phase",labels[stage],details[stage],0,!Free || stage==0 && voice==null?"Need an open campaign and a speaker for hearings.":null,72,()=>
            {Set("speaker",voice?.Id??0);Set("law",S.Legislated);Set("backing",0);Begin(7+Grade);return labels[stage]+" began.";});
            Offer("assemble","Convene a confidence assembly","Spend two gold for four trust once in the confidence phase.",2,
                !Busy || stage!=1 || V("extra")>0?"Only once during the second phase.":null,S.Trust<58?83:0,()=>
            {S.Trust=Math.Min(100,S.Trust+4);Set("extra",1);return "Confidence assembly concluded.";});
            Reset("Suspend the reform campaign");
        }

        void Nobody()
        {
            string[] beginnings=["A mill hand’s child","An apprentice scribe","An unrecorded traveller","A village courier"];
            string[] chapters=["Open another civic workplace","Welcome a new citizen","Finish a discovery","Win trust of 70"];
            int origin=V("origin"),chapter=V("chapter");
            if(Review)
            {
                if(!Busy)return;
                bool ok=chapter switch{0=>NewSites>0,1=>Population>V("base"),2=>n.Research.Completed.Count>V("base"),_=>S.Trust>=70};
                if(ok)
                {
                    Set("story",V("story")|(1<<chapter));Reward();
                    Finish(true,"achievements",$"{beginnings[origin]} · {n.Leader?.Name} · {chapters[chapter]}.");
                }
                else if(Last)Finish(false,"achievements","The next chapter remained unwritten.");
                return;
            }
            Show("From obscurity",$"Origin {(V("charter")==0?"unwritten":beginnings[origin])} · Chapters {V("achievements")}/4 · Current {(Busy?chapters[chapter]:"none")}\n"+
                "Generate a personal origin tale without altering family records. Each chapter needs a different national achievement. The chapter closest to the origin has a longer deadline.",
                "Write four chapters",V("story")==15,"The memoir stalled. Open another chapter while the nation prepares.");
            Offer("memoir","Record a personal origin","Generate the leader’s origin from the campaign and citizen identity.",3,V("charter")>0?"Origin recorded.":null,90,()=>
            {Set("origin",sim.RandomInt(n.Leader!.Citizen+313,4));Set("charter",1);return beginnings[V("origin")]+" began a public life.";});
            for(int i=0;i<4;i++)
            {
                int next=i,days=10+Grade+(origin==i?2:0);
                Offer("chapter-"+i,chapters[i],$"Allow {days} days. Each achievement can be claimed once.",0,
                    !Free || (V("story")&(1<<i))!=0?"Choose an unwritten chapter outside an active attempt.":null,
                    V("personalState")==1 && next==3 && S.Trust<70?0:next==origin?78:70,()=>
                {
                    Set("chapter",next);Set("base",next==0?sim.State.NextId:next==1?Population:n.Research.Completed.Count);Begin(days);return "A new chapter began.";
                });
            }
            if(V("personalState")==1 && V("achievements")>V("readings"))
                Offer("recital","Read a chapter in public","Spend two gold to share one completed chapter for six trust. Feed at least 95% of residents and pay the workforce first.",2,
                    !Free || n.MealCoverage<.95f || n.MissedPay is {Count:>0}?"Wait for a break between chapters with meals and wages covered.":null,
                    V("achievements")>=3 && S.Trust<71?81:0,()=>
                    {
                        Add("readings");sim.Minute(n,"Public reading","The leader shared a completed chapter.",6);
                        return "One chapter presented to residents.";
                    });
            Reset("Set aside this chapter");
        }
    }
}
