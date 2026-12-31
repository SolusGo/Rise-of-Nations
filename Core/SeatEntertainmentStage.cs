using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class CulturalOffice
    {
        void Orchestra()
        {
            string[] names=["River Steps","The Lantern Keeper","Hills in Rain","Saltwind Procession"];
            var first=Member("strings");var second=Member("winds");var third=Member("rhythm");
            bool full=first!=null && second!=null && third!=null;
            int balance=Math.Min(V("melody"),V("pulse"));
            if(Review)
            {
                if(!Busy)return;
                if(!full){Outcome(false,"concerts","An instrumentalist withdrew before the concert.");return;}
                if(!Last)return;
                var audience=Crowd(n.Capital,28+Grade*5).Where(x=>x!=first && x!=second && x!=third).Take(18).ToArray();
                bool ready=balance>=2 && audience.Length>0;
                if(ready)
                {
                    foreach(var listener in audience)Cheer(listener,Math.Min(7,2+balance));
                    Archive(names[V("piece")],"An original concert programme led by "+first!.PersonalName,n.Capital,first.Id);
                    Set("programmes",V("programmes")|(1<<V("piece")));
                }
                Outcome(ready,"concerts",ready?$"{names[V("piece")]} reached {audience.Length} listeners.":"The programme lacked balanced rehearsal or listeners.");
                Set("melody",0);Set("pulse",0);
                return;
            }
            var cast=Talent().Take(3).ToArray();
            Show("The orchestra season",$"Strings {first?.PersonalName??"vacant"} · Winds {second?.PersonalName??"vacant"} · Percussion {third?.PersonalName??"vacant"}\n"+
                $"{names[V("piece")]} · Ensemble {V("melody")}/6 · Rhythm {V("pulse")}/6 · Concerts {V("concerts")}\n"+
                "Give each section at least two rehearsal credits before the concert date. Full rehearsals fatigue everyone. A live audience in the capital must attend.",
                "Present three original programmes",System.Numerics.BitOperations.PopCount((uint)V("programmes"))>=3,
                "A concert fell through. Review the programme and fill any vacancies.");
            Offer("season","Appoint an orchestra","Invite three musicians to form the string, wind and percussion sections.",4,
                full || Busy || cast.Length<3?"Need three volunteers and an open season.":null,90,()=>
            {Set("strings",cast[0].Id);Set("winds",cast[1].Id);Set("rhythm",cast[2].Id);return "The ensemble assembled.";});
            for(int i=0;i<names.Length;i++)
            {
                int piece=i;
                Offer("piece-"+i,$"Schedule {names[i]}","Set a concert five reviews from now. Prepare both ensemble and rhythm.",0,
                    !full || Busy || Blocked?"Need three performers and an open schedule.":null,(V("programmes")&(1<<i))==0?78:50,()=>
                {Set("piece",piece);Set("days",5);Set("melody",0);Set("pulse",0);return names[piece]+" scheduled.";});
            }
            foreach(bool ensemble in new[]{true,false})
            {
                string section=ensemble?"melody":"pulse";
                Offer(section,ensemble?"Rehearse as an ensemble":"Rehearse the rhythm section","Two credits for the selected section at a cost of six exertion per participant.",0,
                    !full || !Busy || V(section)>=6?"Schedule a concert and check the section.":null,V(section)<2?87:0,()=>
                {
                    Add(section,2);
                    foreach(var c in ensemble?new[]{first!,second!,third!}:new[]{third!})c.Fatigue=Math.Min(100,c.Fatigue+6);
                    return "Section rehearsal complete.";
                });
            }
            ReviewFailure("Review the concert season","Clear the missed booking or cancel the next concert.");
        }

        void Comedy()
        {
            var comic=Member("comic");int pressure=V("pressure");
            if(Review)
            {
                if(pressure>0 && !Blocked && sim.Day%3==0)Add("pressure",-1);
                if(Busy && Last)Outcome(false,"shows","The topical performance missed its date.");
                return;
            }
            var item=Source(V("headline"));
            string Line(HistoricalEvent e)=>e.Kind switch
            {
                H.Office=>$"“{e.Name} has the chair. Has anyone found the desk?”",
                H.Technology=>$"“We discovered {e.Name}. Next, where we put the instructions.”",
                H.StructureCompleted=>$"“{e.Name} opened today. The ribbon already needs repairs.”",
                H.Fiscal=>"“The treasury balanced its books by standing on the smaller one.”",
                H.Voyage=>"“The ship sailed on time. The harbour office is still requesting a departure date.”",
                _=>$"“The minutes for day {e.Day} took all afternoon.”"
            };
            Show("Topical comedy nights",$"Host {comic?.PersonalName??"vacant"} · Public tension {pressure}/8 · Shows {V("shows")}\n"+
                (item==null?"Select a national headline.":$"{item.Kind} · day {item.Day} · {Line(item)}")+
                "\nA sharp performance attracts more attention and tension. Gentle humour helps the audience relax.",
                "Respond to five public events",V("shows")>=5,"The stage is under review. Meet listeners before reopening.");
            Offer("stage","Book an open mic","Invite a willing performer to host topical comedy.",3,comic!=null || !Talent().Any()?"Need a vacancy and a volunteer.":null,90,()=>
            {Set("comic",Talent().First().Id);return "Comedy host booked.";});
            foreach(int i in Headlines().Where(x=>x>V("used")).Take(4))
            {
                var e=Source(i)!;
                Offer("headline-"+i,$"{e.Kind} · day {e.Day}",Line(e),0,comic==null || Busy || Blocked?"Need a free stage and host.":null,74,()=>
                {Set("headline",i);Set("days",4);return "The host selected a headline.";});
            }
            foreach(bool sharp in new[]{false,true})
                Offer(sharp?"sharp":"gentle",sharp?"Deliver pointed satire":"Perform gentle comedy",sharp?"Gain influence but add four tension.":"Raise audience happiness and remove two tension.",0,
                    !Busy || item==null || comic==null || Blocked?"Prepare a headline for the next show.":null,pressure<3 && sharp?90:84,()=>
                {
                    var crowd=Crowd(n.Capital,27+Grade*4).Where(c=>c!=comic).Take(16).ToArray();
                    if(crowd.Length==0)return "No listeners arrived. The show remains scheduled.";
                    foreach(var listener in crowd)Cheer(listener,sharp?2:5);
                    Set("pressure",Math.Clamp(pressure+(sharp?4:-2),0,8));Set("risk",V("pressure")>=7?1:0);
                    Set("used",V("headline"));Set("days",0);Add("shows");if(sharp)Add("satire");
                    Archive($"Comedy on day {item!.Day}",Line(item),n.Capital,comic!.Id);
                    return $"{comic.PersonalName} · {Line(item)}";
                });
            Offer("forum","Hold a listener forum","Settle tension and cancel late bookings.",0,pressure==0 && !Blocked?"No listener complaints.":null,Blocked?98:0,()=>
            {Set("risk",0);Set("pressure",0);Set("days",0);return "The stage reopened.";});
        }

        void Festivals()
        {
            var town=District;
            int attendance=V("attendance");
            if(Review)
            {
                if(!Busy)return;
                if(town==null || Member("host")==null){Outcome(false,"festivals","The district lost its host.");return;}
                var crowd=Crowd(town.Center,22+4*Grade).Where(c=>sim.AtHomeIn(c,town)).Take(20).ToArray();
                Add("attendance",crowd.Length);
                if(!Last)return;
                int total=V("attendance");
                bool good=total>=V("target");
                if(good)
                {
                    foreach(var c in crowd)Cheer(c,V("theme")==1?7:3);
                    town.Loyalty=Math.Min(100,town.Loyalty+(V("theme")==2?7:3));
                    if(V("last")!=0)Add("rotations");Set("last",town.Id);Set("district",0);
                }
                Outcome(good,"festivals",$"{town.Name} recorded {total} visits during the festival.");
                return;
            }
            Show("Rotating district festivals",$"Next host {town?.Name??"vacant"} · Attendance {attendance}/{V("target")} · Festivals {V("festivals")} · Changes of host {V("rotations")}\n"+
                "Rotate between settlements. A neighbourhood feast favours happiness. A regional procession requires larger crowds and builds loyalty. Residents attend only in their own district.",
                "Rotate through three changes of host",V("rotations")>=3,"Festival attendance fell short. Reopen host selection.");
            Charter("festival","Charter a festival federation","Establish a rotating calendar of two-day public events.",4);
            OpenDistrict("Select the next district. Consecutive festivals need different hosts.");
            var local=town==null?null:Crowd(town.Center,22+4*Grade).FirstOrDefault(c=>sim.AtHomeIn(c,town) && sim.CareVolunteer(n,c.Id)!=null);
            foreach(int theme in new[]{1,2})
                Offer("plan-"+theme,theme==1?"Hold a neighbourhood feast":"Organise a regional procession",$"Host {local?.PersonalName??"a local resident"} · Need {theme*2} visits in two days.",theme,
                    town==null || local==null || V("last")==town.Id || Busy || Blocked?"Choose a new district with a willing local host.":null,theme==1?81:72,()=>
                {Set("host",local!.Id);Set("days",2);Set("theme",theme);Set("target",2*theme);Set("attendance",0);return "Festival approved.";});
            ReviewFailure("Reopen festival bidding","Close a failed or pending event without moving its residents.");
        }

        void Agency()
        {
            string[] roles=["Comedy","Drama","Narration"];
            int Aptitude(Citizen c,int role)=>4+sim.RandomInt(c.Id*41+role*313,7);
            var performer=Member("artist");
            if(Review)
            {
                if(!Busy)return;
                if(performer==null){Outcome(false,"roles","The performer withdrew before opening night.");return;}
                if(!Last)return;
                bool success=Aptitude(performer,V("role"))+V("coach")>=V("target");
                if(success)Cheer(performer,6);
                Outcome(success,"roles",$"{performer.PersonalName} {(success?"secured":"missed")} the {roles[V("role")]} part.");
                Set("coach",0);Set("artist",0);return;
            }
            Show("The casting agency",$"Roster {performer?.PersonalName??"vacant"} · Auditions {V("auditions")} · Coaching {V("coach")} · Roles filled {V("roles")}\n"+
                "Scout a willing performer. Match comedy, drama or narration aptitude to the production or invest in coaching before opening night.",
                "Place five performers",V("roles")>=5,"The production lost its artist or missed its standard. Reopen auditions.");
            Offer("audition","Fund a casting call","Fund three auditions. No performers leave their occupations.",3,
                V("auditions")>0?"Available auditions remain.":null,86,()=>{Set("auditions",3);return "Auditions opened.";});
            foreach(var artist in Talent().Where(c=>c!=performer).Take(4))
                Offer("sign-"+artist.Id,$"Scout {artist.PersonalName}",string.Join(" · ",roles.Select((x,i)=>$"{x} {Aptitude(artist,i)}")),0,
                    V("auditions")==0 || Busy || Blocked?"Need an open audition.":null,performer==null?70+Aptitude(artist,1):0,()=>
                {Set("artist",artist.Id);Set("coach",0);Add("auditions",-1);return "Candidate signed for an audition.";});
            for(int i=0;i<3;i++)
            {
                int role=i,score=performer==null?0:Aptitude(performer,i);
                Offer("cast-"+i,$"Cast for {roles[i]}",$"Aptitude {score} · Target eight · Two reviews to prepare.",0,
                    performer==null || Blocked || Busy?"Recruit a performer first.":null,70+score,()=>
                {Set("role",role);Set("target",8);Set("days",2);return "Opening night scheduled.";});
            }
            Offer("coach","Coach the performer","Raise audition score by four for this production.",1,
                performer==null || !Busy || V("coach")>0?"Need an active production without coaching.":null,94,()=>{Set("coach",4);return "The performer rehearsed.";});
            ReviewFailure("Reopen auditions","Remove the failed production from the calendar.");
        }
    }
}
