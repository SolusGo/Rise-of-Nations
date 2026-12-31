using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class HobbyOffice
    {

        void Reading()
        {
            string[] titles=["The Green Post Road","The Clockmaker’s Summer","Six Letters from the Inlet"];
            int title=V("title");
            if(Review)
            {
                if(!Busy)return;
                var chair=Host;var hall=Site();
                if(chair==null || hall==null){Finish(false,"debates","The reading society lost its chair or venue.");return;}
                if(Nearby(chair,hall) && Pool().Any(c=>c!=chair && Nearby(c,hall)))Add("visits");
                if(Last)
                {
                    bool ok=V("visits")>=3 && V("voices")>=2;
                    if(ok){Set("library",V("library")|(1<<title));Award(chair);}
                    Finish(ok,"debates",ok?$"Readers discussed {titles[title]}.":"The reading programme lacked a quorum or two different responses.");
                }
                return;
            }
            Show("The national reading circle",$"Selection {titles[title]} · Sessions {V("visits")}/3 · Responses {V("voices")}/2 · Debates {V("debates")}\n"+
                "Choose an original reading programme. Host three discussions and invite two distinct readers to share personal interpretations over five days.",
                "Discuss all three books",V("library")==7,"The discussion stalled. Find a venue with willing readers.");
            Charter("reading","Charter a reading circle","Start a national programme of voluntary literary discussions.",3);
            for(int i=0;i<titles.Length;i++)
            {
                int book=i;Invite("book-"+i,titles[i],"Chair a five-day programme.",5,0,(V("library")&(1<<i))==0 || V("library")==7 && title!=i?Hall:null,
                    _=>{Set("title",book);Set("voices",0);Set("first",0);});
            }
            if(Busy && Site() is {} hallNow)
            foreach(var person in Pool().Where(c=>c.Id!=V("first") && Nearby(c,hallNow)).Take(5))
                Offer("response-"+person.Id,"Hear "+person.PersonalName,"Invite a reader’s response to the current title.",0,V("voices")>=2?"Both responses received.":null,88,()=>
                {if(V("voices")==0)Set("first",person.Id);Add("voices");return person.PersonalName+" addressed the circle.";});
            Reset("End the reading programme");
        }

        void Cats()
        {
            string cat=PetNames[V("cat")];
            if(Review)
            {
                if(!Busy)return;
                var host=Host;var shelter=Site();
                if(host==null || shelter==null){Set("waiting",1);Finish(false,"adoptions","A foster placement ended. The cat returned to shelter.");return;}
                if(Nearby(host,shelter))Set("comfort",Math.Min(100,V("comfort")+15+Grade));
                if(Last){Set("waiting",1);Finish(false,"adoptions","The cat awaits another adoption window.");}
                return;
            }
            Show("The municipal cat shelter",$"Resident {cat} · Comfort {V("comfort")}/100 · Keeper {Host?.PersonalName??"vacant"} · Rescues {V("rescued")} · Adoptions {V("adoptions")}\n"+
                "Offer one simulated shelter place at a time. A foster carer raises comfort to 70. Find a different willing resident with a safe home to adopt. An unsuccessful placement returns to shelter.",
                "Find four permanent homes",V("adoptions")>=4,"The placement ended. Reopen care for the same cat before another rescue.");
            Charter("shelter","Found a municipal cat shelter","Support one simulated resident at a time with volunteer care.",4);
            Invite("rescue",V("waiting")==0?"Rescue a cat":"Resume foster care","Arrange up to seven days of supervised care.",7,1,Hall,_=>
            {
                if(V("waiting")==0){Set("cat",sim.RandomInt(Id+V("rescued")*67,8));Add("rescued");Set("comfort",35);}
                Set("waiting",1);
            });
            foreach(var person in Pool().Where(c=>c.Id!=V("host") && c.Id!=V("last") && sim.CollectiveSite(n,c.Home)!=null).Take(5))
                Offer("adopt-"+person.Id,$"{person.PersonalName} adopts {cat}",$"Home #{person.Home} · Comfort required 70.",0,
                    !Busy || V("comfort")<70 || Site()==null || Host==null?"Need a settled resident and a functioning shelter.":null,82,()=>
                {Set("last",person.Id);Set("waiting",0);Set("days",0);Add("adoptions");Award(person);return cat+" settled into a new home.";});
            Extend("Extend supervised care");Reset("Reopen shelter care");
        }

        void Dogs()
        {
            string dog=PetNames[V("dog")];
            if(Review)
            {
                if(!Busy)return;
                var teacher=Host;var venue=Site();
                if(teacher==null || venue==null){Finish(false,"companions","The trainer or venue became unavailable.");return;}
                if(Nearby(teacher,venue) && teacher.Fatigue<70 && V("sessions")<3)
                {Add("sessions");teacher.Fatigue=Math.Min(100,teacher.Fatigue+3);}
                if(V("client")>0)
                {
                    var resident=sim.CareResident(n,V("client"));
                    if(resident==null){Finish(false,"companions","The participant withdrew.");return;}
                    if(Nearby(resident,venue))
                    {
                        resident.Fatigue=Math.Max(0,resident.Fatigue-10-Grade);Award(resident);Set("last",resident.Id);
                        Finish(true,"companions",$"{dog} completed a supervised visit with {resident.PersonalName}.");return;
                    }
                }
                if(Last)Finish(false,"companions","No supervised introduction took place.");
                return;
            }
            Show("Companions for civilian service",$"Companion {dog} · Trainer {Host?.PersonalName??"vacant"} · Sessions {V("sessions")}/3 · Visits {V("companions")}\n"+
                "Train a simulated companion over three sessions. Pair with a tired civilian volunteer for supervised assistance. Trainers need fatigue below 70. No military assignments.",
                "Complete four assisted visits",V("companions")>=4,"The introduction failed. Restore the venue and rest the trainer.");
            Charter("training","Establish companion training","Offer supervised companion visits for civilian volunteers.",4);
            Invite("train","Begin companion lessons","Allow eight days to train and introduce a companion.",8,1,Hall,
                _=>{Set("dog",sim.RandomInt(Id+V("companions")*31,8));Set("sessions",0);Set("client",0);});
            foreach(var resident in Pool().Where(x=>x.Fatigue>=10 && x.Id!=V("last") && x.Id!=V("host")).Take(6))
                Offer("assist-"+resident.Id,"Introduce "+resident.PersonalName,$"Fatigue {resident.Fatigue:0} · Meet at the training venue.",0,
                    !Busy || V("sessions")<3 || V("client")>0?"Complete three sessions before the introduction.":null,84,()=>
                {Set("client",resident.Id);return "A supervised visit was arranged.";});
            Extend("Allow another introduction day");Reset("Review the introduction");
        }

        void Exercise()
        {
            var person=Host;
            string[] programmes=["Balance","Endurance","Mobility"];
            if(Review)
            {
                if(!Busy)return;
                if(person==null || Site() is not {} venue){Finish(false,"classes","The participant withdrew or the venue closed.");return;}
                if(V("visits")<2 && Nearby(person,venue) && person.Fatigue<=60)
                {Add("visits");person.Fatigue+=6;}
                else if(V("visits")>=2)
                {
                    person.Fatigue=Math.Max(0,person.Fatigue-8);
                    if(person.Fatigue<=V("start"))
                    {
                        Set("last",person.Id);Set("mask",V("mask")|(1<<V("style")));Award(person);
                        Finish(true,"classes",$"{person.PersonalName} completed {programmes[V("style")]} and recovered.");return;
                    }
                }
                if(Last)Finish(false,"classes","Attendance or recovery was incomplete.");
                return;
            }
            Show("Personal exercise groups",$"Participant {person?.PersonalName??"vacant"} · Visits {V("visits")}/2 · Fatigue {person?.Fatigue:0} · Return to {V("start")} · Classes {V("classes")}\n"+
                "Choose a volunteer’s preferred programme. Allow two exercise sessions followed by recovery to starting fatigue. Rotate participants.",
                "Offer all three programmes",V("mask")==7,"Recovery was incomplete. Pause classes and rest before the next session.");
            Charter("fitness","Open public exercise groups","Choose suitable activities according to individual preferences and fatigue.",3);
            var hall=Hall;
            foreach(var participant in Pool().Where(c=>c.Id!=V("last") && c.Fatigue<=50).Take(6))
            {
                int style=sim.RandomInt(participant.Id+217,3);
                Offer("exercise-"+participant.Id,$"{participant.PersonalName} · {programmes[style]}",$"Fatigue {participant.Fatigue:0} · Two sessions and recovery.",0,
                    !Free || hall==null || !Nearby(participant,hall)?"Need a nearby open venue.":null,(V("mask")&(1<<style))==0?80:68,()=>
                {Session(participant,hall!,6);Set("start",(int)Math.Ceiling(participant.Fatigue));Set("style",style);return "Exercise programme began.";});
            }
            Extend("Allow further recovery");Reset("Pause public classes");
        }

        void Crafts()
        {
            int craft=V("craft");
            string[] designs=["Wooden keepsake","Stone medallion","Iron miniature"];
            if(Review)
            {
                if(!Busy)return;
                var maker=Host;var bench=Site();
                if(maker==null || bench==null){Finish(false,"projects","The workshop lost a maker or its tools.");return;}
                if(Nearby(maker,bench) && sim.OnDuty(bench))Add("visits");
                if(V("visits")>=2+craft)
                {
                    Set("range",V("range")|(1<<craft));Set("last",maker.Id);Award(maker);
                    Finish(true,"projects",$"{maker.PersonalName} completed {designs[craft]}.");return;
                }
                if(Last)Finish(false,"projects","The shared bench was not staffed often enough.");
                return;
            }
            Show("The shared makers’ bench",$"Maker {Host?.PersonalName??"vacant"} · Design {designs[craft]} · Visits {V("visits")}/{2+craft} · Projects {V("projects")}\n"+
                "Share staffed tools with a different resident each project. Spend two materials at the bench. More demanding materials require more supervised visits.",
                "Complete all three craft designs",V("range")==7,"The workshop closed or the maker left. Restore staffing before the next project.");
            Charter("craft","Open a shared workshop","Offer original craft projects at staffed toolworks, forges and timber camps.",3);
            foreach(var workshop in Sites().Where(x=>x.Kind is B.Toolworks or B.Forge or B.LumberCamp).Take(3))
            {
                var maker=Pool().FirstOrDefault(c=>c.Id!=V("last") && Nearby(c,workshop));
                foreach(var item in new[]{R.Wood,R.Stone,R.Iron})
                {
                    int type=(int)item-1;
                    Offer("make-"+workshop.Id+"-"+item,designs[type]+" at #"+workshop.Id,$"Maker {maker?.PersonalName??"vacant"} · Two local {item} · {2+type} visits.",0,
                        !Free || maker==null || !sim.WorksLocal(workshop,item,2)?"Need materials and another local maker.":null,(V("range")&(1<<type))==0?77:65,()=>
                    {
                        sim.SpendNear(Id,item,2,sim.BuildingEntrance(workshop));Session(maker!,workshop,6+Grade);Set("craft",type);return "Materials committed to the design.";
                    });
                }
            }
            Extend("Allow more workshop days");Reset("Return the shared bench");
        }
    }
}
