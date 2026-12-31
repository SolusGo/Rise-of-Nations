using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class UtopiaOffice
    {
        // Grant leave between automatic work cycles. Never disturb a journey,
        // delivery, work queue or explicit assignment, or clear accrued work.
        bool CanRest(Citizen person)=>person.WorkOrder==WorkerOrder.Automatic && !person.Moving &&
            person.Activity is Activity.Working or Activity.Resting && person.Workplace>0 && person.Cargo==0 &&
            person.PendingTasks is not {Count:>0} && !person.PausedWorkQueue && person.ManualGround==0 &&
            person.Freight==null && sim.CareVolunteer(n,person.Id)!=null;
        void Leave(Citizen c,float fraction)
        {
            c.Activity=Activity.Resting;
            c.NextAction=Math.Max(sim.Time,c.NextAction)+sim.Rules.SecondsPerDay*fraction;
            c.Fatigue=Math.Max(0,c.Fatigue-6);Cheer(c,2);
        }
        void Teach(Citizen c,int credit)
        {
            if(sim.HasAges && c.Adult)
            {
                var career=c.CareerStudy??=new(){Field=ResearchField.Scholarship};
                career.Work=Math.Min(1000000,career.Work+credit);career.TrainedDay=sim.Day;
            }
            else Cheer(c,Math.Max(1,credit/2));
            Add("credits",credit);
        }
        void ShorterHours()
        {
            int Productivity()
            {
                float output=0;
                for(int i=0;i<n.Production.Length;i++)if(i!=(int)R.Gold)output+=n.Production[i];
                return Math.Clamp((int)(100*output/Math.Max(1,S.Census.Adults)),0,900000);
            }
            int current=Productivity(),floor=V("baseline"),steps=V("reductions");
            if(Review)
            {
                if(Busy)
                {
                    if(current>=floor+Math.Max(1,floor/10))Add("met");
                    if(Last)
                    {
                        bool ok=V("met")>=3;
                        // Three good days and one bad day still pass the review.
                        // The last day cannot reset a proven baseline to zero.
                        if(ok)Set("baseline",Math.Max(current,floor+Math.Max(1,floor/10)));
                        Finish(ok,"reductions",$"Productivity improved on {V("met")}/4 days. {(ok?"An additional 5% of the day is protected.":"No change in hours.")}");
                    }
                }
                if(V("reductions")>0)
                {
                    int count=0;
                    foreach(var person in Residents().Where(CanRest)){Leave(person,.05f*V("reductions"));count++;}
                    Set("rests",count);
                }
                return;
            }
            Show("Dividend of shorter hours",$"Goods per adult ×100 · Baseline {floor} · Current {current} · Better days {V("met")}/3 · Protected time {steps*5}% · Last beneficiaries {V("rests")}\n"+
                "Prove 10% higher output on three of four days to earn a shorter workday. Automatic workers at rest or at work receive time off. Each step makes the next test harder.",
                "Protect 15% of the day",steps>=3,"The productivity test failed. Reopen the study with a realistic output plan.");
            Charter("productivity","Fund a productivity study","Measure closed-day output per adult before reducing hours.",4);
            Offer("measure","Set a baseline","Use actual goods from the last closed day. Exclude gold.",0,
                !Ready || current<=0 || floor>0?"Need a full day of output before setting the first baseline.":null,71,()=>
            {Set("baseline",current);return "Baseline recorded.";});
            Offer("trial","Test a shorter day","Count days that beat the recorded baseline by at least 10%.",0,
                !Ready || floor==0 || steps>=4?"Need an established baseline and less than 20% leave.":null,current>floor?74:0,()=>
            {Set("days",4);Set("met",0);return "Four-day study opened.";});
            Reset("Review the failed productivity study");
        }

        void Education()
        {
            int Group(Citizen c)=>!c.Adult?0:c.Age<sim.Rules.RetirementAge?1:2;
            string[] names=["Children","Working age","Elders"];
            int group=V("class"),mask=V("mask");
            if(Review)
            {
                for(int i=0;i<3;i++)if(V("fresh"+i)>0)Add("fresh"+i,-1);
                if(!Busy)return;
                var tutor=Volunteer("tutor");
                if(tutor==null || Site()==null){Finish(false,"terms","The class lost its venue or teacher.");return;}
                int taught=0;
                foreach(var c in Residents().Where(c=>c.Id!=tutor.Id && Group(c)==group && c.Happiness>=30 &&
                    c.Unit==null && c.Hunger<35 && c.Position.DistanceTo(tutor.Position)<=24+Grade*9).Take(6+Grade*3))
                {Teach(c,2+Grade);taught++;}
                if(taught>0){Add("sessions");Add("attendances",taught);}
                if(Last)
                {
                    bool ok=V("sessions")>=2;
                    if(ok){Set("mask",mask|(1<<group));Set("fresh"+group,10+Grade);}
                    Finish(ok,"terms",$"{names[group]} attended {V("sessions")} of three sessions.");
                }
                return;
            }
            var instructor=Pool().Where(c=>c.Age<sim.Rules.RetirementAge).MaxBy(c=>c.CareerStudy?.Work??c.Age);
            var school=Sites().FirstOrDefault(x=>x.Kind is B.School or B.University or B.MeetingHouse or B.TownHall);
            Show("Learning throughout life",$"Tutor {Volunteer("tutor")?.PersonalName??"vacant"} · Terms {V("terms")} · Attendances {V("attendances")} · Credits {V("credits")}\n"+
                $"Coverage days · Children {V("fresh0")} · Working age {V("fresh1")} · Elders {V("fresh2")}. Hold two classes in three days near a tutor. Renew each age group for continuous coverage.",
                "Teach all three age groups",mask==7,"No class quorum. Check the teacher, hall and nearby pupils.");
            Charter("school","Guarantee education access","Establish renewable terms for all ages, including children and retirees.",3);
            int[] counts=new int[3];foreach(var c in Residents())if(c!=instructor && c.Unit==null)counts[Group(c)]++;
            for(int i=0;i<3;i++)
            {
                int g=i;
                Offer("teach-"+g,names[g],$"{counts[g]} potential students · {instructor?.PersonalName??"no instructor"} · Radius {24+Grade*9} m.",1,
                    !Ready || school==null || instructor==null || counts[g]==0?"Need a hall, a tutor and pupils of this age.":null,V("fresh"+g)<=3?75:0,()=>
                {Set("class",g);Set("site",school!.Id);Set("tutor",instructor!.Id);Set("sessions",0);Set("days",3);return "The new term began.";});
            }
            Reset("Reorganise classes");
        }
        void Support()
        {
            var donor=Volunteer("helper");
            var need=sim.CareResident(n,V("recipient"));
            bool Pair(Citizen a,Citizen z)=>a.Id!=z.Id && (a.Household==0 || a.Household!=z.Household) &&
                a.Position.DistanceTo(z.Position)<=18+Grade*6;
            if(Review)
            {
                if(!Busy)return;
                if(need==null || donor==null || !Pair(donor,need)){Finish(false,"exchanges","The two households are no longer available nearby.");return;}
                if(need.Hunger<12){Set("days",0);sim.Minute(n,"Shortage resolved","The household ate before assistance was needed.",0);return;}
                var service=sim.CollectiveMeal(n,need,2);
                if(service.Reason==null)
                {
                    string detail=sim.CollectiveServe(n,need,service.Store,service.Kind,"meals");
                    Cheer(donor,2);Set("last",donor.Id);Finish(true,"exchanges",donor.PersonalName+" arranged assistance. "+detail);
                }
                else if(Last)Finish(false,"exchanges","The community pantry had no unreserved meals nearby.");
                return;
            }
            var hungry=Residents().Where(c=>CareReceiver(n,c) && c.Hunger>=12).MaxBy(c=>c.Hunger);
            Show("Household pantry partners",$"Helper {donor?.PersonalName??"vacant"} · Recipient {need?.PersonalName??"vacant"} · Exchanges {V("exchanges")} · Shared meals {V("meals")}\n"+
                "Pair the hungriest resident with a different nearby household. Use one real meal from the neighbourhood pantry, preserving two days of civilian food.",
                "Complete five exchanges",V("exchanges")>=5,"Local stocks or assistance failed. Clear the pledge and replenish the pantry.");
            Charter("support","Open mutual assistance","Register household helpers for voluntary meal distribution.",3);
            if(hungry!=null)
            foreach(var helper in Pool().Where(c=>c.Id!=V("last") && c.Hunger<12 && Pair(c,hungry)).Take(5))
                Offer("help-"+helper.Id,$"{helper.PersonalName} helps {hungry.PersonalName}",$"Hunger {hungry.Hunger:0} · Search the pantry for three days.",0,
                    !Ready?"Need an available pantry register.":null,76,()=>
                {Set("recipient",hungry.Id);Set("helper",helper.Id);Set("days",3);Set("extra",0);return "Neighbourhood support pledged.";});
            Offer("extend","Organise a second pantry search","Give the partners two more days to find a meal.",1,!Busy || V("extra")>0?"Need a first search.":null,Last?74:0,()=>
            {Add("days",2);Set("extra",1);return "An additional search was organised.";});
            Reset("Release the pantry pledge");
        }

        void Arts()
        {
            var artist=Volunteer("artist");var host=Site();
            if(Review)
            {
                if(!Busy)return;
                if(artist==null || host==null){Finish(false,"works","The residency lost its sponsor or artist.");return;}
                if(CanRest(artist)){Leave(artist,.15f);Add("sessions");}
                if(V("sessions")>=3)
                {
                    int audience=0;
                    foreach(var c in Residents().Where(c=>c.Position.DistanceTo(host.Position)<=18+Grade*5).Take(12+Grade*8))
                    {Cheer(c,4);audience++;}
                    Set("last",artist.Id);Set("audience",audience);Set("benefit",4+Grade);
                    Finish(true,"works",$"{artist.PersonalName} completed a work for {audience} local residents.");
                }
                else if(Last)Finish(false,"works","Three protected studio sessions could not be scheduled.");
                return;
            }
            var gallery=Sites().FirstOrDefault(x=>x.Kind is B.MeetingHouse or B.School or B.University or B.PrintingHouse);
            Show("Public studio residencies",$"Gallery #{V("site")} · Artist {artist?.PersonalName??"vacant"} · Sessions {V("sessions")}/3 · Works {V("works")} · Last audience {V("audience")}\n"+
                "Provide 15% creative leave during three automatic work cycles within eight days. A public exhibition improves local happiness and civic influence.",
                "Exhibit four original works",V("works")>=4,"The studio lost working time. Restore the gallery and invite a different worker.");
            Charter("studio","Found public studios","Support public galleries at staffed schools, meeting houses and presses.",4);
            foreach(var person in Residents().Where(c=>c.Id!=V("last") && c.Workplace>0 && c.WorkOrder==WorkerOrder.Automatic &&
                sim.CareVolunteer(n,c.Id)!=null).Take(5))
                Offer("artist-"+person.Id,"Invite "+person.PersonalName,$"Venue #{gallery?.Id??0}. Leave is taken only between automatic work cycles.",1,
                    !Ready || gallery==null?"Need a staffed gallery and a vacant residency.":null,73,()=>
                {Set("site",gallery!.Id);Set("artist",person.Id);Set("days",8);Set("sessions",0);Set("extra",0);return "Artist in residence appointed.";});
            Offer("patron","Commission extra studio time","Grant three extra days once per exhibition.",2,!Busy || V("extra")>0?"Need an active residency.":null,Last?85:0,()=>
            {Add("days",3);Set("extra",1);return "Studio commission extended.";});
            Reset("End the residency");
        }
    }
}
