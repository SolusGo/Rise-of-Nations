using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class CulturalOffice
    {
        string Chapter(int slot)
        {
            var source=Source(V("story"+slot));
            if(source==null)return "No chapter recorded";
            string image=V("ending"+slot)==1?"a boat made of old calendars":"a bell that rang only at dawn";
            return slot switch
            {
                0=>$"On day {source.Day}, the apprentice found {image} near the celebrations for {source.Name}.",
                1=>$"When word of {source.Kind} reached the valley, the ferryman offered {image} for the journey home.",
                _=>$"Years later, the children of {n.Name} marked day {source.Day} by building {image}."
            };
        }
        void Stories()
        {
            int count=V("chapters");
            if(Review)
            {
                if(Busy && Last)Outcome(false,"volumes","The manuscript missed its publication date.");
                return;
            }
            bool Contributed(Citizen c)=>Enumerable.Range(0,count).Any(i=>V("writer"+i)==c.Id);
            var author=Talent().FirstOrDefault(x=>!Contributed(x));
            string story=string.Join(" ",Enumerable.Range(0,count).Select(Chapter));
            Show("The travelling manuscript",$"Volume {V("volumes")+1} · Chapters {count}/3 · Next contributor {author?.PersonalName??"vacant"}\n"+
                (count==0?"Choose a real national event as the starting point for a fictional story.":story)+
                "\nThree different citizens contribute a chapter each. Choose a motif and a source for each chapter before publication.",
                "Publish three collective volumes",V("volumes")>=3,"Publication overdue. Return the manuscript for revision.");
            Offer("story","Convene a story circle","Begin a new three-chapter volume with an eight-day publication window.",3,
                Busy || Blocked?"Complete or review the current manuscript.":null,Headlines().Any()?80:0,()=>
            {Set("days",8+Grade);Set("chapters",0);Set("bound",0);return "A new story circle opened.";});
            if(count<3)
            foreach(int h in Headlines().Take(3))
            foreach(int motif in new[]{1,2})
            {
                var e=Source(h)!;
                Offer($"write-{h}-{motif}",$"Day {e.Day} · {(motif==1?"The calendar boat":"The dawn bell")}",$"{author?.PersonalName??"An available writer"} reimagines {e.Kind} · {e.Name}.",0,
                    !Busy || author==null?"Convene a circle and find a new contributor.":null,motif==1+count%2?80:66,()=>
                {Set("writer"+count,author!.Id);Set("story"+count,h);Set("ending"+count,motif);Add("chapters");return Chapter(count);});
            }
            Offer("publish","Publish the volume","Preserve the fictional text and its contributors in the campaign history.",0,
                !Busy || count!=3?"Finish all three chapters before the deadline.":null,95,()=>
            {
                string writers=string.Join(", ",Enumerable.Range(0,3).Select(i=>sim.State.Citizens.GetValueOrDefault(V("writer"+i))?.PersonalName??$"Writer #{V("writer"+i)}"));
                Archive($"Tales of {n.Name} · volume {V("volumes")+1}",$"{story} — {writers}",n.Capital);
                Add("volumes");Set("bound",V("volumes"));Set("days",0);return "The story circle published a new volume.";
            });
            ReviewFailure("Return the manuscript","Archive the unfinished attempt and call a new circle.");
        }

        void Park()
        {
            var site=Site("host");
            int waiting=V("queue"),capacity=V("rides")*(1+Grade/2),wear=V("wear");
            if(Review)
            {
                if(V("host")==0)return;
                if(site==null || !sim.SiteOperational(site)){Set("risk",1);return;}
                if(Blocked || V("rides")==0)return;
                bool Present(Citizen c)=>c.Position.DistanceTo(site.Position)<=20 && sim.SameShore(c.Position,site.Position);
                int filled=0,served=0;
                // Attendance is rechecked at the gate. A departed visitor loses
                // the queue place and is never billed in absentia.
                for(int i=0;i<waiting;i++)
                {
                    var person=Member("visitor"+i);
                    if(person==null || !Present(person) || person.Wealth<V("fare"))continue;
                    if(served<capacity)
                    {
                        int fee=V("fare");
                        person.Wealth-=fee;n.Store(R.Gold,fee,float.PositiveInfinity);
                        Cheer(person,fee==0?5:3);served++;Set("last"+served,person.Id);
                    }
                    else Set("visitor"+(filled++),person.Id);
                }
                if(served>0){Add("visitors",served);Set("wear",Math.Min(10,wear+served));}
                int arrivals=0;
                foreach(var c in Crowd(site.Position,20).Take(24))
                {
                    if(V("encoreDays")>0 || filled>=8 || arrivals>=3+Grade)break;
                    if(c.Wealth<V("fare") || sim.CareVolunteer(n,c.Id)==null || c.Workplace==site.Id ||
                        Enumerable.Range(1,served).Any(i=>V("last"+i)==c.Id) || Enumerable.Range(0,filled).Any(i=>V("visitor"+i)==c.Id))continue;
                    Set("visitor"+(filled++),c.Id);arrivals++;
                }
                Set("queue",filled);
                if(V("wear")>=8 || filled==8){Set("risk",1);sim.Minute(n,"Park safety review","Service closed temporarily for maintenance or crowd relief.",-1);}
                return;
            }
            var venues=sim.CommerceHosts(n).Where(x=>x.Kind is B.MeetingHouse or B.Marketplace or B.TownHall).Take(4).ToArray();
            Show("The public amusement grounds",$"Host #{site?.Id??0} · Attractions {V("rides")}/3 · Capacity {capacity} per day · Queue {waiting}/8 · Fare {V("fare")} gold · Wear {wear}/10 · Visits {V("visitors")}\n"+
                "Add attractions at a working civic venue. Local visitors queue voluntarily. Charge only on entry, or choose free admission. Full queues and excessive wear close the gates.",
                "Entertain thirty visitors",V("visitors")>=30,"Park closed. Service attractions and release the queue.");
            Charter("park","License amusement grounds","Permit up to three attractions at a working civic venue.",4);
            foreach(var venue in venues)
                Offer("host-"+venue.Id,$"Open at {venue.Kind} #{venue.Id}","Choose the park location. Each attraction needs six timber and two stone.",0,
                    V("office")==0 || V("host")>0?"Fund the licence and close any previous park.":null,79,()=>
                {Set("host",venue.Id);return "Amusement ground designated.";});
            var cost=new Dictionary<R,float>{{R.Wood,6},{R.Stone,2}};
            Offer("build","Build an attraction","Use six timber and two stone from stores near the venue. Raise daily admissions.",1,
                site==null || V("rides")>=3 || Blocked || !sim.CanPayNearby(Id,cost,sim.BuildingEntrance(site))?"Need an open venue, room and nearby materials.":null,
                V("rides")==0 || waiting>=4?85:0,()=>
            {
                foreach(var (r,amount) in cost)sim.SpendNear(Id,r,amount,sim.BuildingEntrance(site!));
                Add("rides");return "The new attraction opened.";
            });
            Offer("fare","Change admission","Alternate between free entry and one gold per visitor. Release the old queue before changing terms.",0,
                V("office")==0?"License the park first.":null,0,()=>{Set("queue",0);Set("fare",1-V("fare"));return "Admission terms changed.";});
            Offer("service","Service the grounds","Clear the queue and wear. No visitor pays for a cancelled place.",1,
                !Blocked && waiting==0 && wear==0?"Grounds clear.":null,Blocked || wear>=7?99:0,()=>
            {Set("queue",0);Set("wear",0);Set("risk",0);if(site==null){Set("host",0);Set("rides",0);}return "Park inspection complete.";});
            Offer("close","Close the grounds","Remove all attractions and release the queue. Materials are not recovered.",0,
                V("host")==0?"No park.":null,site==null?100:0,()=>
            {Set("host",0);Set("rides",0);Set("queue",0);Set("risk",0);Set("wear",0);return "The amusement grounds closed.";});
        }

        void Exports()
        {
            bool Eligible(int other)=>sim.HasDiplomacy && (uint)other<sim.State.Nations.Count && sim.ValidParties(Id,other) &&
                sim.KnowsNation(Id,other) && sim.KnowsNation(other,Id) && !sim.MayFight(Id,other) && !sim.TradeRestricted(Id,other);
            bool Consent(int other)=>Eligible(other) && sim.LiveTreaties(Id,other,TreatyKind.ResearchPact).Any();
            var writer=Member("writer");
            int partner=V("partner")-1;
            string title=V("work")==0?"No work":$"The Last Boat of {n.Name} · {V("work")}";
            if(Review)
            {
                if(V("wait")>0)Add("wait",-1);
                if(!Busy)return;
                if(writer==null || !Consent(partner))
                {Outcome(false,"exports","The agreement ended or the creator withdrew. Distribution stopped.");return;}
                if(!Last)return;
                if(V("adapted")==0){Outcome(false,"exports","The publisher missed the translation deadline.");return;}
                sim.ChangeRelation(partner,Id,3,-1,"A shared cultural publication");Cheer(writer,5);
                Archive(title,$"An original work by {writer.PersonalName}, distributed in {sim.State.Nations[partner].Name}.",n.Capital,writer.Id);
                Set("published",V("work"));Outcome(true,"exports",$"Distribution completed in {sim.State.Nations[partner].Name}.");
                return;
            }
            var author=Talent().FirstOrDefault();
            Show("The international rights catalogue",$"Author {writer?.PersonalName??"vacant"} · {title} · Translation {V("adapted")}/1 · Licences {V("exports")}\n"+
                "Commission a new work, negotiate a research pact and translate for a partner before the window closes. The partnership must remain active. No foreign treasury is charged.",
                "Distribute three original works",V("exports")>=3,"The licence failed. Review the rights and partnership.");
            Offer("catalogue","Commission an original work",$"Engage {author?.PersonalName??"a willing author"} for an original publication.",3,
                author==null || Busy || Blocked || V("work")>V("published") && writer!=null?"Finish the current work first.":null,80,()=>
            {Set("writer",author!.Id);Set("adapted",0);Add("work");return "A new work entered the catalogue.";});
            foreach(var country in sim.State.Nations.Where(x=>x.Id!=Id && Eligible(x.Id)).Take(6))
            {
                if(!Consent(country.Id))
                    Offer("invite-"+country.Id,"Offer a research pact to "+country.Name,"Submit a sixteen-day pact through diplomacy. The other nation must accept.",0,
                        writer==null || Busy || Blocked || V("wait")>0?"Commission an original work or wait for the next invitation.":null,n.Computer?68:0,()=>
                    {var offer=sim.ProposeTreaty(Id,country.Id,TreatyKind.ResearchPact);Set("wait",5);return offer.Problem??"Invitation submitted.";});
                else
                    Offer("partner-"+country.Id,"License for "+country.Name,"Arrange translation during the active partnership. No foreign funds are committed.",1,
                        writer==null || Busy || Blocked || V("work")==V("published")?"Need a new publication and a valid pact.":null,87,()=>
                    {Set("days",4+Grade);Set("partner",country.Id+1);Set("adapted",0);return "An international edition entered preparation.";});
            }
            Offer("translate","Commission a translation","Prepare the work for the chosen community.",2,
                !Busy || V("adapted")>0 || !Consent(partner)?"Secure a partner before translation.":null,93,()=>
            {Set("adapted",1);return "Translation delivered.";});
            ReviewFailure("Review distribution rights","Close the failed edition and retain the original work.");
        }
    }
}
