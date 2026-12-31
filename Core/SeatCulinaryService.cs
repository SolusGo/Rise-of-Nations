using B=Sovereign.Core.BuildingKind;
using F=Sovereign.Core.FoodKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void FastFood()
        {
            if(b==null)
            {
                if(!Booked)return;
                if(Due||Worker("cook")==null)
                {
                    Set("streak",0);Set("packed",0);Outcome(false,"Missed counter service","","Customers left without their orders.","orders");
                }
                return;
            }
            bool standard=R("standard")>0;
            var cook=Willing().FirstOrDefault();
            var queue=Willing().Where(c=>c.Id!=R("cook")&&c.Position.DistanceTo(n.Capital)<22).Take(3).ToArray();
            F[] meal=R("standard")==2?[F.Roots,F.Roots]:[F.Bread,F.Bread];
            Kitchen("Counter service",$"Standard {Contents(meal)} · queue {queue.Length} · ready portions {R("packed")} · consecutive services {R("streak")}\nKeep a fixed recipe and serve two real customers before the short deadline. Switching ingredients resets consistency. Each three consecutive orders earns goodwill.",
                "Consistent service",R("streak")>=5,"Staff or stock failed to meet the service window. Reset the line.");
            Choice("manual","Publish the service manual","Standardise two bread portions per order.",3,12,
                ()=>Set("standard",1),standard?"Standards already set.":null);
            Choice("switch","Change the standard","Switch bread and root portions. Reset the current streak.",0,standard&&!Ingredients(meal)?9:0,()=>{
                Set("standard",3-R("standard"));Set("streak",0);
            },Booked||!standard?"Publish standards and clear the queue first.":null);
            Choice("pack","Prepare the next order",$"Station {cook?.PersonalName}. Serve two customers within {(era>=3?3:2)} days.",0,13,()=>{
                Cook(meal);Set("packed",2);Set("cook",cook!.Id);Set("due",Day+(era>=3?3:2));
            },Booked||!standard||cook==null||!Ingredients(meal)?"Need a cook, current recipe and two portions above reserve.":null);
            Choice("serve","Serve the first two customers","Reward prompt service. Three consecutive days of service improve public trust.",0,16,()=>{
                Serve(queue.Take(2),3);Set("packed",0);Add("streak");
                if(R("streak")%3==0)Report("Reliable counter","Three consecutive services kept their promises.",2);
                Outcome(true,"Quick service","Two customers received their orders.","","orders");
            },!Booked||R("packed")!=2||queue.Length<2||Worker("cook")==null?"Needs two nearby customers, the assigned cook and two servings.":null);
            Remedy("reset","Reset the counter","Discard unserved orders and start again.",()=>{Set("packed",0);Set("streak",0);});
        }

        void Dining()
        {
            var chef=Worker("chef");var critic=Worker("critic");
            if(b==null)
            {
                if(!Booked)return;
                if(chef!=null&&Meals)Move("practice",1,5);
                if(Due)Outcome(false,"Reservation lost","","The tasting menu missed its booking.","stars");
                return;
            }
            var crew=Willing().OrderByDescending(c=>c.Age).Take(2).ToArray();
            int taste=critic==null?0:1+((int)critic.Culture+(int)SeasonNow)%2;
            int baseScore=R("practice")+Math.Min(3,R("experience"));
            string[] names=["none","Garden trio","River platter"];
            Kitchen("Critics’ table",$"Chef {chef?.PersonalName??"vacant"} · reviewer {critic?.PersonalName??"vacant"} · preference {names[taste]} · rehearsals {R("practice")} · latest review {R("rating")}/10\nA rating of seven wins a star. Rehearsals, previous successful reviews, complexity and matching the critic’s seasonal preference all count.",
                "Acclaimed dining room",R("stars")>=4&&R("rating")>=9,"A poor review or missed booking damaged prestige. Retrain the chef.");
            Choice("menu","Plan a tasting menu",$"Appoint a chef and independent critic for {6+era} days.",4,10,()=>{
                Set("panel",0);Set("chef",crew[0].Id);Set("critic",crew[1].Id);Set("practice",0);Set("due",Day+6+era);
            },Booked||crew.Length<2?"Requires two independent participants.":null);
            foreach(int kind in new[]{1,2})
            {
                F[] courses=kind==1?[F.Vegetables,F.Roots,F.Nuts]:[F.Fish,F.Vegetables,F.Butter,F.Bread];
                var second=Worker("panel");
                int extra=R("panel")==0?0:second!=null&&1+((int)second.Culture+(int)SeasonNow)%2==kind?2:-1;
                int score=Math.Min(10,baseScore+courses.Length+(taste==kind?2:0)+extra);
                Choice("plate"+kind,names[kind],Contents(courses)+$". Expected review {score}/10. A poor review uses the entire meal.",0,score>=7?14+score:0,()=>{
                    Cook(courses);Set("rating",score);if(second!=null)Thank(second,extra>0?3:1);
                    if(score>=7){Serve([critic!],5);Thank(chef);Move("experience",1,3);}
                    Outcome(score>=7,"Dining review",names[kind]+" earned "+score+"/10.","The tasting scored "+score+"/10.","stars");
                },!Booked||chef==null||critic==null||R("practice")==0||!Ingredients(courses)?"Requires one rehearsal, the chef and critic, and the full menu above reserve.":null);
            }
            Remedy("retrain","Retrain the chef","Cancel the current reservation.");
        }

        Citizen[] Diners(Building? place,int omit=0)=>place==null?[]:Willing().Where(c=>c.Id!=omit&&c.Position.DistanceTo(place.Position)<13)
            .OrderByDescending(c=>c.Hunger).ThenBy(c=>c.Id).Take(8).ToArray();
        IEnumerable<Building> Streets()=>Sites().Where(x=>x.Kind is B.TownHall or B.School or B.Marketplace or B.MeetingHouse or B.CivicOffice).Take(10);
        void Vendors()
        {
            var site=Site("stall");
            if(b==null)
            {
                if(!Booked)return;
                var visitors=Diners(site,R("vendor"));
                if(visitors.Length>=2&&Worker("vendor")!=null&&Meals)
                {
                    Serve(visitors.Take(2));Thank(Worker("vendor"));
                    if(R("previous")!=0&&R("previous")!=R("stall"))Add("moves");
                    Set("previous",R("stall"));Outcome(true,"Busy street","The stall reached two customers.","","stalls");
                }
                else if(Due)Outcome(false,"Empty street","","The crowd moved away before opening.","stalls");
                return;
            }
            var seller=Willing().FirstOrDefault();
            Kitchen("Street vendor licences",$"Permits {R("permits")} · stall #{R("stall")} · vendor {Worker("vendor")?.PersonalName??"vacant"} · changes of pitch {R("moves")}\nEstimate footfall from residents within thirteen metres. Spend a permit and {Contents(F.Roots,F.Roots)}. Two customers must still be near the pitch when it opens. Reassign a poor location before expiry.",
                "Follow the crowd",R("moves")>=3,"A pitch lost its crowd. Reissue permits.");
            Choice("permit","Issue vendor permits",$"Prepare {2+era} pitches and clear six pressure.",3,Crisis||R("permits")==0?15:0,
                ()=>{Set("permits",2+era);Risk(-6);},Booked||R("permits")>0&&!Crisis?"Use existing permits first.":null);
            foreach(var pitch in Streets())
            {
                int count=Diners(pitch,Booked?R("vendor"):seller?.Id??0).Length;
                Choice("pitch"+pitch.Id,pitch.Kind+" #"+pitch.Id+" · "+count+" visitors",Booked?"Move the stall without a new supply charge.":"Open the stall for three days at this site.",Booked?1:0,
                    count>=2&&(!Booked||count>Diners(site,R("vendor")).Length)?10+count:0,()=>{
                        if(!Booked){Cook(F.Roots,F.Roots);Add("permits",-1);Set("vendor",seller!.Id);Set("due",Day+3);}
                        Set("stall",pitch.Id);
                    },Booked?site==pitch?"Already assigned.":null:R("permits")==0||seller==null||!Ingredients(F.Roots,F.Roots)?"Needs a permit, ingredients and a vendor.":null);
            }
            Remedy("close","Close the pitch","Release the vendor without a refund.");
        }

        void MobileKitchen()
        {
            var road=new TransitOffice(sim,n,b);
            var site=Site("to");
            if(b==null)
            {
                if(!Booked)return;
                var customers=Diners(site,R("carrier"));
                bool met=site!=null&&customers.Length>0&&road.TourArrival(site)&&Worker("carrier")!=null;
                if(!met&&!Due&&site!=null)return;
                if(met)
                {
                    Serve(customers.Take(R("packed")),5);Add("served",Math.Min(R("packed"),customers.Length));
                    if(R("previous")!=0&&R("previous")!=R("to"))Add("moves");
                    Set("previous",R("to"));
                }
                road.ReleaseDispatch();Set("until",0);Set("packed",0);
                Outcome(met,"Mobile kitchen", "The driver served residents at the stop.","No accessible customers before the meals spoiled.","stops");
                return;
            }
            var driver=road.AvailableArtist();
            F[] order=R("box")==0?[F.Roots,F.Roots]:[F.Roots,F.Roots,F.Roots];
            Kitchen("Mobile food service",$"Kitchen licence {R("kitchen")} · stop #{R("to")} · portions {R("packed")} · customers served {R("served")}\nSend a free driver and {Contents(order)} to a busy stop. Hunger determines priority. A stop counts after actual arrival and service. Choose another site for the next trip.",
                "Neighbourhood circuit",R("moves")>=3,"A trip missed its customers. Recall the kitchen.");
            Choice("kitchen","Fit a mobile kitchen","Use five timber to fit a kitchen for future journeys.",4,12,
                ()=>{Pay(Resource.Wood,5);Set("kitchen",1);},R("kitchen")>0||!Has(Resource.Wood,5)?"Already equipped or insufficient timber.":null);
            foreach(var stop in Streets())
            {
                int pending=Diners(stop,driver?.Id??0).Length;
                Choice("stop"+stop.Id,stop.Kind+" #"+stop.Id+" · "+pending+" customers",$"Load a kitchen and dispatch {driver?.PersonalName??"an idle worker"} for {4+era} days.",0,
                    pending>0?10+pending:0,()=>{
                        if(!road.StartTour(driver!,stop,4+era)){Report("No kitchen route","Food remained in the depot.");return;}
                        Cook(order);Set("packed",order.Length);Set("box",0);Set("repair",0);Set("due",Day+4+era);driver!.CartInUse=true;
                    },Booked||driver==null||R("kitchen")==0||R("previous")==stop.Id||driver.Position.DistanceTo(Near(stop))<5||!Ingredients(order)?
                        "Requires an equipped kitchen, free driver, a different stop at least five metres away and the full portions.":null);
            }
            Remedy("recall","Recall the kitchen","Release the driver and discard any remaining meals.",()=>{road.ReleaseDispatch();Set("until",0);Set("packed",0);});
            Choice("service","Service the wheels","Consume two timber to extend the current journey by two days once.",1,0,()=>{
                Pay(Resource.Wood,2);Add("due",2);Set("until",R("due"));Set("repair",R("due"));
            },!Booked||R("repair")==R("due")||!Has(Resource.Wood,2)?"Already serviced, no trip or insufficient timber.":null);
        }
    }
}
