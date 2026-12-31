using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class ArtsCouncil
    {
        void Authors()
        {
            var author=Person("author");
            int school=R("school");
            string[] names=["Unassigned","Regional realism","Speculative writing","Historical fiction"];
            if(b==null)
            {
                if(!Open)return;
                if(author!=null&&n.MealCoverage>=.95f)
                    Add("pages",Talent(author,school)+(author.Culture==sim.FoundingCulture(n.Id)?2:0));
                if(Expired)Close(false,"Lost manuscript","books","","The patronage term ended without publication.");
                return;
            }
            Show("Literary patronage",$"{names[school]} · author {author?.PersonalName??"vacant"} · pages {R("pages")}/18 · editions {R("books")}\nInvite a consenting writer. Personal aptitude determines daily pages. Pay the author directly and spend timber on physical copies. Publishing under all three movements improves scholarship.",
                "Three literary schools",R("movements")==7,"A manuscript lapsed. Reopen the literary salon.");
            Decision("salon","Convene a literary salon","Rotate between three movements and clear six pressure.",3,school==0||Crisis?15:0,
                ()=>{Set("school",school%3+1);Risk(-6);},Open?"Finish the active manuscript first.":null);
            foreach(var writer in People().Take(8))
                Decision("patron"+writer.Id,"Patronise "+writer.PersonalName,$"Transfer four gold to this author. Aptitude {Talent(writer,school)}. Publish within {7+era} days.",4,
                    4+Talent(writer,school),()=>{writer.Wealth+=4;NewTitle();Set("author",writer.Id);Set("pages",0);Set("due",Day+7+era);},
                    school==0||Open?"Choose a school before funding a new text.":null);
            Decision("publish","Print "+Title(R("piece")),"Use two timber for an edition. Improve Scholarship standing by four.",0,16,()=>{
                Pay(Resource.Wood,2);Set("movements",R("movements")|1<<(school-1));Cheer(author);MandateRelation(s,(int)PoliticalInterest.Scholarship,4);
                Close(true,"New edition","books",$"{author!.PersonalName} published {Title(R("piece"))} in {names[school]}.","");
            },!Open||author==null||R("pages")<18||!Has(Resource.Wood,2)?"Needs eighteen pages, the author and two local wood.":null);
            Decision("withdraw","Release the author","End the writing term. The writer keeps the original grant.",0,author==null?14:0,
                ()=>{Set("due",0);Risk(2);},!Open?"No outstanding grant.":null);
        }

        void Circus()
        {
            var travel=new TransitOffice(sim,n,b);
            var venue=Site("to");
            if(b==null)
            {
                if(!Open)return;
                bool arrived=travel.TourArrival(venue);
                if(!arrived&&!Expired&&venue!=null)return;
                if(arrived)
                {
                    Set("returnLead",R("carrier"));
                    if(R("previous")!=0&&venue!.Settlement!=R("previous")&&venue.Settlement!=0)Add("regions");
                    Set("previous",venue!.Settlement);Add("reputation",2+era);
                    if(sim.SettlementOf(venue) is {} town)MandateLoyalty(town,3);
                    sim.EarnMarketIncome(n,1+era);
                }
                travel.ReleaseDispatch();
                Close(arrived,"Travelling show","stops","The performers reached the next venue.","The troupe missed its booked performance.");
                return;
            }
            var artist=travel.AvailableArtist();
            Show("Travelling repertoire",$"Props {R("props")} · performer {Person("carrier")?.PersonalName??"vacant"} · stage #{R("to")} · stops {R("stops")} · reputation {R("reputation")}\nA volunteer carries the attraction between real venues along open land routes. A new district earns a regional credit. Trade partners can host guest publicity after two successful shows.",
                "Acclaimed abroad",R("foreign")>=1&&R("regions")>=1,"A tour was interrupted. Rebuild the props.");
            Decision("tour","Prepare touring props","Use four timber for three travelling performances. Clear six pressure.",4,R("props")==0||Crisis?16:0,
                ()=>{Pay(Resource.Wood,4);Set("props",3);Risk(-6);},Open||R("props")>0&&!Crisis||!Has(Resource.Wood,4)?"Needs an open tour and four local timber.":null);
            foreach(var stage in Sites().Where(x=>x.Kind is B.TownHall or B.MeetingHouse or B.Marketplace or B.School).Take(12))
                Decision("visit"+stage.Id,"Travel to "+stage.Kind+" #"+stage.Id,$"Send {artist?.PersonalName??"an available volunteer"} for a performance within {5+era} days.",0,
                    stage.Settlement!=R("previous")?14:10,()=>{
                        if(!travel.StartTour(artist!,stage,5+era)){Report("Closed route","The performer stayed home.");return;}
                        Set("due",Day+5+era);Add("props",-1);
                    },Open||artist==null||R("props")==0||R("to")==stage.Id||artist.Position.DistanceTo(Door(stage))<5?
                        "Needs touring props, a free participant and a new venue at least five metres away.":null);
            foreach(var host in sim.State.Nations.Where(x=>x.Id!=n.Id&&x.AbsorbedBy==null&&sim.KnowsNation(n.Id,x.Id)))
                Decision("guest"+host.Id,"Guest publicity · "+host.Name,"Spend four reputation on publicity through a current international agreement. Raise Commerce standing by four.",1,12,
                    ()=>{Add("reputation",-4);Add("foreign");MandateRelation(s,(int)PoliticalInterest.Commerce,4);},
                    R("stops")<2||R("reputation")<4||!sim.HasDiplomacy||!sim.Agreements(n.Id,host.Id).Any()?"Needs two completed stops, four reputation and a treaty.":null);
            Decision("cancel","Cancel a performance","Release the tour appointment and keep subsequent orders. Lose two public trust.",0,0,()=>{
                travel.ReleaseDispatch();Set("due",0);Set("until",0);Report("Tour cancellation","Advance tickets were cancelled.",-2);
            },!Open?"No performance booked.":null);
            Decision("local","Hold an open rehearsal","Spend one prop to boost the happiness of two consenting participants by two.",0,0,
                ()=>{Add("props",-1);foreach(var c in People().Take(2))Cheer(c,2);},Open||R("props")==0?"Needs a free prop.":null);
        }

        void Studios()
        {
            if(b==null)
            {
                for(int i=0;i<2;i++)
                {
                    if(R("artist"+i)==0)continue;
                    var c=Person("artist"+i);
                    if(c==null||Site("room"+i)==null)
                    {Set("artist"+i,0);Set("room"+i,0);Set("work"+i,0);Risk(6);Report("Studio closure","The artist or space was lost.",-2);continue;}
                    if(n.MealCoverage>=.95f)Set("work"+i,Math.Min(24,R("work"+i)+Talent(c,i)+era));
                    if(R("work"+i)==24&&Day-R("start"+i)>6)Risk(2);
                }
                return;
            }
            string Line(int i)=>$"Studio {i+1} · #{R("room"+i)} · {Person("artist"+i)?.PersonalName??"vacant"} · progress {R("work"+i)}/18";
            Show("Communal studios",Line(0)+"\n"+Line(1)+"\nAssign separate rooms to emerging artists. The second studio can collaborate on a new movement. Full studios suffer mounting pressure after six days until works go on public view.",
                "A new movement",R("joint")>=2,"Work is waiting or a studio closed. Reallocate space or hold a public review.");
            int open=R("artist0")==0?0:1;
            var artist=People().Where(c=>c.Id!=R("artist0")&&c.Id!=R("artist1")).MaxBy(c=>Talent(c,open));
            var rooms=Sites().Where(x=>x.Kind is B.TownHall or B.School or B.MeetingHouse or B.House).Take(10).ToArray();
            foreach(var room in rooms)
                Decision(room==rooms[0]?"studio":"space"+room.Id,"Allocate "+room.Kind+" #"+room.Id,$"Share work space with {artist?.PersonalName}. No beds or permanent jobs change.",3,
                    10,()=>{Set("artist"+open,artist!.Id);Set("room"+open,room.Id);Set("work"+open,0);Set("start"+open,Day);},
                    artist==null||room.Id==R("room0")||room.Id==R("room1")||R("artist"+open)>0?"Requires a separate space, available artist and vacant licence.":null);
            for(int j=0;j<2;j++)
            {
                int i=j;
                Decision("present"+i,"Display studio "+(i+1),"Consume one wood for framing and display this work. The artist gains four happiness.",0,12,
                    ()=>{Pay(Resource.Wood,1);Cheer(Person("artist"+i),4);Set("work"+i,0);Set("start"+i,Day);Add("works");Risk(-4);},
                    Person("artist"+i)==null||R("work"+i)<18||!Has(Resource.Wood,1)?"Needs eighteen progress and one timber.":null);
            }
            Decision("movement","Present a joint movement","Exhibit two complete works. Raise Labour and Scholarship standing by five.",2,16,()=>{
                for(int i=0;i<2;i++){Set("work"+i,0);Set("start"+i,Day);Cheer(Person("artist"+i));}
                Set("castA",R("artist0"));Set("castB",R("artist1"));
                Add("works",2);Add("joint");MandateRelation(s,0,5);MandateRelation(s,2,5);Risk(-8);
            },R("work0")<18||R("work1")<18||Person("artist0")==null||Person("artist1")==null?"Both studios must complete work.":null);
            Decision("review","Review studio access","Clear six pressure and allow another six days for display.",2,Crisis?17:0,
                ()=>{Set("start0",Day);Set("start1",Day);Risk(-6);},!Crisis?"No backlog.":null);
        }

        void Dance()
        {
            var town=Region();
            int style=R("form");
            var dancers=Enumerable.Range(0,3).Select(i=>Person("dancer"+i)).ToArray();
            if(b==null)
            {
                if(!Open)return;
                if(town!=null&&dancers.All(c=>c!=null)&&n.MealCoverage>=.95f)Add("steps");
                if(Expired)Close(false,"Cancelled dance","dances","","The ensemble missed the regional showcase.");
                return;
            }
            string[] forms=["Unassigned","Circle","Line","Partner"];
            var group=People().OrderByDescending(c=>Talent(c,style)).Take(3).ToArray();
            int familiar=town==null?0:1+town.Id%3;
            Show("Regional dance academy",$"{town?.Name??"No district"} · local form {forms[familiar]} · trained {forms[style]} · rehearsals {R("steps")}\nChoose a regional form or introduce a new one. A familiar dance needs two practice days. New dances need four. Diverse ensemble traditions earn extra loyalty.",
                "A shared language",R("forms")==7,"The performance did not open. Release the ensemble or review the schedule.");
            ChooseRegion("Determine which dance tradition residents recognise.");
            foreach(int mode in new[]{1,2,3})
                Decision(mode==1?"rehearse":"form"+mode,"Rehearse · "+forms[mode],$"Form a trio for {6+era} days.",3,mode==familiar?12:7,()=>{
                    var chosen=People().OrderByDescending(c=>Talent(c,mode)).Take(3).ToArray();
                    for(int i=0;i<3;i++)Set("dancer"+i,chosen[i].Id);
                    Set("steps",0);Set("due",Day+6+era);Set("form",mode);
                },Open||town==null||group.Length<3?"Select a region and three willing dancers.":null);
            Decision("dance","Stage the regional dance","Complete the show. Improve district loyalty and reward all three dancers.",1,15,()=>{
                int cultures=dancers.Select(c=>c!.Culture).Distinct().Count();
                foreach(var dancer in dancers)Cheer(dancer);
                Set("forms",R("forms")|1<<(style-1));MandateLoyalty(town!,2+cultures);
                Close(true,"Dance premiere","dances",$"{town!.Name} welcomed a {forms[style]} performance.","");
            },!Open||town==null||dancers.Any(c=>c==null)||R("steps")<(style==familiar?2:4)?"Needs three performers and sufficient rehearsal.":null);
            Decision("review","Review performance dates","Release unfinished rehearsals and clear six pressure.",1,Crisis?16:0,()=>{Set("due",0);Risk(-6);},!Crisis&&!Open?"No failed or active engagement.":null);
        }

        void Animation()
        {
            var director=Person("director");var illustrator=Person("artist");var editor=Person("editor");
            int phase=R("phase");
            if(b==null)
            {
                if(!Open)return;
                if(director!=null&&illustrator!=null&&editor!=null&&n.MealCoverage>=.95f)
                {
                    var specialist=phase==1?director:phase==2?illustrator:editor;
                    Add("frames",Talent(specialist,phase)+era);
                }
                if(Expired){Set("phase",0);Close(false,"Pipeline halted","shorts","","The animation missed its release slot.");}
                return;
            }
            string[] stages=["Idle","Storyboard","Illustration","Editing"];
            var crew=People().OrderByDescending(c=>Talent(c,1)).Take(3).ToArray();
            Show("Animation workshop",$"{Title(R("piece"))} · {stages[phase]} · stage progress {R("frames")}/10\n{director?.PersonalName??"Director"} · {illustrator?.PersonalName??"Illustrator"} · {editor?.PersonalName??"Editor"}\nAdvance an original short from storyboards to illustrations and final editing. Each stage uses a different specialist. Reserve two timber for illustrated panels.",
                "Collaborative studio",R("shorts")>=3,"A contributor or deadline was lost. Replan the production.");
            Decision("board","Storyboard an original short",$"Appoint three willing creators to finish within {12+era} days.",3,10,()=>{
                NewTitle();Set("director",crew[0].Id);Set("artist",crew[1].Id);Set("editor",crew[2].Id);Set("frames",0);Set("phase",1);Set("due",Day+12+era);
            },Open||crew.Length<3?"Needs three creators and a free production line.":null);
            foreach(int step in new[]{1,2,3})
                Decision("step"+step,step==1?"Approve storyboards":step==2?"Send panels to editing":"Release the short",
                    step==1?"Consume two wood for illustration panels.":"Advance the completed specialist stage.",0,14,()=>{
                        if(step==1)Pay(Resource.Wood,2);
                        Set("frames",0);Set("phase",step%3+1);
                        if(step==3)
                        {
                            Set("phase",0);Cheer(director);Cheer(illustrator);Cheer(editor);
                            Close(true,"Animated premiere","shorts",Title(R("piece"))+" completed all three stages.","");
                        }
                    },!Open||phase!=step||R("frames")<10||director==null||illustrator==null||editor==null||step==1&&!Has(Resource.Wood,2)?
                        "Complete this stage with all three creators and supply any required materials.":null);
            Decision("revise","Replan the short","Close this production without refund and clear six pressure.",2,Crisis?16:0,
                ()=>{Set("phase",0);Set("due",0);Risk(-6);},!Crisis&&!Open?"No current project or missed release.":null);
        }
    }
}
