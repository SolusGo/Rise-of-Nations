using K=Sovereign.Core.FoodKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class DiningRoom
    {
        private Citizen? Candidate(Building? venue)
        {
            if(venue==null)return null;
            int reach=24+3*grade;
            return sim.CareNeighbours(n,venue.Position,reach).Take(36).Where(c=>ScienceWilling(c)&&!InBrigade(c.Id)&&
                c.Fatigue<70&&c.Id!=V("diner")&&c.Id!=V("critic")).OrderByDescending(c=>c.Workplace==venue.Id).ThenBy(c=>c.Fatigue).FirstOrDefault();
        }
        public void Present()
        {
            var guest=Guest(false);int skill=V("skill");
            string depot=pantry<0?"unavailable":pantry==0?"national":$"#{pantry}";
            b.Describe("The chef’s table",$"Kitchen {slot+1} · {cook?.PersonalName??"No chef"} · training {skill}/3 · {Stars}/5 stars · {Kitchens}/3 kitchens\n"+
                $"Pantry {depot} · cover {price} gold · protect {keep} days or {reserve:0.#} food · {V("served")} services\n"+
                (sim.HasFood?$"{sim.CurrentSeason} · {Dishes[season].Name} in season · local dish {Dishes[regional].Name}\n"+
                    (guest==null?"No guest in reach.":$"{guest.PersonalName} prefers {Dishes[Taste(guest)].Name}." ):
                    "Recipe service requires food inventories at founding."));
            var candidate=Candidate(site);
            Act("chef",slot==0?"Hire a chef":"Replace branch chef",candidate==null?"Need an available resident near the kitchen.":
                $"Recruit {candidate.PersonalName} at #{site!.Id}."+(slot==0?" Restart training.":""),5,cook==null?34:0,
                candidate==null?"No other willing local chef.":null,()=>{
                    if(slot==0){Set("apprentice",0);Set("practice",0);Set("skill",0);}
                    Set(ChefKey,candidate!.Id);Set("branches",Math.Max(V("branches"),Kitchens));return candidate.PersonalName+" joined the kitchen.";
                });
            Act("lesson","Run a kitchen workshop","Build skill without using ingredients. Three workshops qualify the kitchen to train apprentices.",7,
                21,slot!=0||cook==null?"Select a staffed main kitchen.":skill>=3?"Fully trained.":null,()=>{
                    Add("skill");sim.AddExperience(cook!,Office(Portfolio.GovernmentAffairs)?3:1);return "The executive chef completed a workshop.";
                });
            Act("price","Change cover price",$"Set this branch to {price%3+1} gold. Retain one personal gold per guest. Guests unable to pay receive free local service.",0,
                ((Stars==0 || Kitchens==3&&Stars<4) && V("served")>0 && price>1)?19:0,OurBooking?"Honour the advertised cover first.":null,()=>{
                    Set(PriceKey,price%3+1);return "New cover price posted.";
                });
            Act("reserve","Revise civilian reserve",$"Protect {keep%6+1} days of meals. The national reserve always applies. Lowering this setting can expose more food to service.",0,
                0,null,()=>{Set("keep",keep%6+1);return "Civilian reserve recalculated.";});
            for(int i=0;i<Dishes.Length;i++)Menu(i,guest);
            HousePlate(guest);
            Management();
            Supply();
            Reservations(guest);
            Preservation(K.Berries,K.PreservedFruits,"jam","Jar berry preserves");
            Preservation(K.Roots,K.PickledVegetables,"pickle","Pickle root vegetables");
            Competition();
            sim.KitchenBoard(n,b,cook,pantry,reserve,site,slot);
            if(Stars==0&&V("served")>0)b.Warn("Scathing reviews. Lower prices, train the chef and serve fresh seasonal food.");
            if(sim.HasFood&&n.Amount(R.Food)-1<reserve)b.Warn("Civilian reserve reached. Replenish food before serving.");
            b.Badge("Three kitchens, five stars",Stars==5&&Kitchens==3&&V("reviews")>=2&&sim.RestaurantActiveKitchens(n)==3);
        }
        private void Management()
        {
            // Switching rooms and hiring are separate decisions. Preserve bookings
            // and reviews, and only visit a room with a real replacement available.
            bool staff=Stars>=4 && Kitchens==3 && V("reviews")>=2 && !Booked && V("requested")==0 &&
                cook!=null && n.MealCoverage>=.99f && n.MissedPay is not {Count:>0} &&
                n.Treasury>=Math.Max(15,RoutineReserve(n)+5);
            bool train=slot!=0 && Kitchens==3 && V("skill")<3 && !Booked && V("requested")==0 && V("contest")==0 &&
                n.Treasury>=RoutineReserve(n)+7 && sim.RestaurantVenue(n,0)!=null;
            for(int i=0;i<3;i++)
            {
                int dest=i;
                if(dest==slot||dest!=0&&V("venue"+dest)==0)continue;
                var branch=staff?sim.RestaurantVenue(n,dest):null;
                bool replace=branch!=null && sim.RestaurantChef(n,dest,branch)==null &&
                    sim.KitchenPantry(n,dest,branch)>=0 && Candidate(branch)!=null;
                Act("room-"+i,$"Manage kitchen {i+1}","Switch the active menu, pricing, staff and pantry. No ingredients move.",0,
                    V("requested")>0&&V("reviewRoom")==dest||Booked&&V("booking")==dest?29:
                    train&&dest==0?33:replace?32:site==null&&dest==0?27:V("mealDay"+dest)==0&&V("mealDay"+slot)>0?18:0,null,()=>{
                        Set("room",dest);return $"Selected kitchen {dest+1}.";
                    });
            }
            if(slot>0)Act("close","Close this branch","Release this venue. No refund. Keep all civilian inventory and workplace orders.",0,
                site==null?25:0,OurBooking?"Release the reserved table first.":null,()=>{
                    foreach(var key in new[]{"venue","chef","store","feature","covers","mealDay","plate"})Set(key+slot,0);
                    Set(PriceKey,2);Set("room",0);Set("branches",Kitchens);return "Branch closed.";
                });
            var main=sim.RestaurantVenue(n,0);
            // A saved pre-venue licence covers the opening fee once. It
            // cannot count towards an active kitchen or serve a diner.
            bool first=true,licensed=V("branches")>Kitchens;
            if(Kitchens<3)
            foreach(var venue in sim.ReviewSites(n.Id).Where(x=>KitchenHost(x.Kind)&&x!=main&&x.Id!=V("venue1")&&x.Id!=V("venue2")&&
                sim.CollectiveSite(n,x.Id)!=null).Take(8))
            {
                int id=V("venue1")==0?1:2;
                var chef=Candidate(venue);
                Act(first?"expand":"expand-"+venue.Id,"Open at "+venue.Kind+" #"+venue.Id,
                    $"Appoint {chef?.PersonalName??"a resident"} and serve {Dishes[sim.RegionalDish(n,venue)].Name} locally. Requires two timber on site."+
                    (licensed?" Existing branch licence covers the fee.":""),licensed?0:24,
                    V("served")>=4?20:5,!licensed&&Stars<4||V("chef")==0?"Requires a head chef and four stars.":
                    chef==null?"Need another available local chef.":!sim.HasFood||!sim.CanPayNearby(n.Id,new(){[R.Wood]=2},venue.Position)?"Need food inventories and two timber nearby.":null,()=>{
                        sim.SpendNear(n.Id,R.Wood,2,venue.Position);Set("venue"+id,venue.Id);Set("chef"+id,chef!.Id);Set("branches",Math.Max(V("branches"),Kitchens));
                        Set("room",id);return $"Kitchen {id+1} opened at #{venue.Id}.";
                    });
                first=false;
            }
            if(first)Act("expand","Open a branch","Reach four stars and staff a market, farmhouse, town hall or meeting house. Each needs a separate chef and local food access.",24,0,
                Kitchens==3?"All three kitchens established.":"No additional staffed venue available.",()=>"");
            if(!sim.HasLocalInventories||site==null)return;
            Act("auto","Use nearest pantry","Automatically select a nearby depot with room for food.",0,pantry<0?23:0,V("store"+slot)==0?"Already automatic.":null,
                ()=>{Set("store"+slot,0);return "Automatic pantry routing restored.";});
            foreach(var depot in sim.ReviewSites(n.Id).Where(x=>sim.KitchenAccess(n,site,x)).Take(8))
            {
                float free=Math.Max(0,sim.LocalStock(depot,R.Food)-sim.FoodReserved(depot.Id));
                Act("stock-"+depot.Id,"Source from "+depot.Kind+" #"+depot.Id,$"Use only this nearby depot. Unreserved food {free:0.#} · distance {site.Position.DistanceTo(depot.Position):0.#}.",0,
                    free>=2&&(pantry<=0||sim.LocalStock(sim.State.Buildings[pantry],R.Food)<1)?23:0,
                    V("store"+slot)==depot.Id?"Already selected.":null,()=>{Set("store"+slot,depot.Id);return "Kitchen now draws from #"+depot.Id+".";});
            }
        }
        private void Reservations(Citizen? guest)
        {
            var foreign=sim.HasDiplomacy&&!Booked?Guest(true):null;
            int grace=3+(Office(Portfolio.PublicWelfare)?1:0);
            void Book(Citizen? person,bool visiting)
            {
                Act(visiting?"visitor":"book",visiting?"Reserve a visiting table":"Book the local table",
                    person==null?"No eligible diners.":$"{person.PersonalName} asks for {Dishes[Taste(person)].Name}. Serve within {grace} days. Waits above one day hurt ratings.",
                    0,visiting&&foreign!=null?19:0,Booked?"A table is reserved.":cook==null?"Staff the kitchen.":person==null?
                    visiting?"Need a visible foreign civilian nearby with commercial access and peace.":"No local diner available.":
                    visiting&&person.Wealth<price+1?"Visitor cannot afford the cover.":null,()=>{
                        Set("orderedDish",Taste(person!)+1);Set("diner",person!.Id);Set("booking",slot);Set("deadline",Day+grace);Set("ordered",Day);
                        return person.PersonalName+" has a table. Ingredients remain in the pantry.";
                    });
            }
            Book(guest,false);Book(foreign,true);
            Act("release","Release the table","Cancel without payment or food consumption. One trust lost.",0,OurBooking&&Wait>=2?22:0,
                !OurBooking?"No reservation at this kitchen.":null,()=>{Set("diner",0);Add("cancelled");s.Trust=Math.Max(0,s.Trust-1);return "The table was released.";});
            if(Booked)b.Describe(b.Title,b.Briefing+$"\nTable · kitchen {V("booking")+1} · waiting {Day-V("ordered")} days · serve by day {V("deadline")}.");
            foreach(int dish in new[]{regional,season})
                Act("special-"+dish,"Feature "+Dishes[dish].Name,"Promote this dish on the branch menu. A house special gains one quality point.",0,
                    dish==season&&V("feature"+slot)==0?18:0,cook==null||V("feature"+slot)==dish+1?"Requires a chef and a new special.":null,
                    ()=>{Set("feature"+slot,dish+1);return "Featuring "+Dishes[dish].Name+".";});
        }
        private void Preservation(K from,K to,string key,string title)
        {
            var input=new Course(title,from,2);
            Act(key,title,$"Use two {from} and one timber. Store one {to} at the same pantry without production credit.",1,
                Stock(from).Freshness is >.2f and <.5f?19:0,Shortage(input)??(V("skill")==0||Stock(from).Freshness<=.2f||
                site==null||!sim.CanPayNearby(n.Id,new(){[R.Wood]=1},site.Position)?"Requires training, sound ingredients and one nearby timber.":null),()=>{
                    sim.SpendNear(n.Id,R.Wood,1,site!.Position);Debit(input);
                    float saved=sim.CreditFood(n.Id,pantry,to,1,1,n.Id,false);
                    n.UsedToday[(int)R.Food]-=saved;Add("jars");
                    return $"{saved:0.#} {to} stored at the same pantry.";
                });
        }
        private void Competition()
        {
            bool active=V("contest")==1;
            var judge=sim.CareResident(n,V("judge"));
            var juror=site==null?null:sim.CareNeighbours(n,site.Position,24).FirstOrDefault(c=>!InBrigade(c.Id)&&c.Id!=V("diner"));
            int theme=V("events")%2==0?season:regional;
            if(active)b.Describe(b.Title,b.Briefing+$"\nContest · kitchen {V("eventRoom")+1} must serve {RestaurantDishName(V("theme")-1)} by day {V("judging")}. Judge {judge?.PersonalName??"unavailable"}.");
            Act("contest","Enter a culinary competition",$"Serve {Dishes[theme].Name} from this kitchen within {3+grade} days. At least 70% freshness and three quality win the cup.",3,
                V("wins")==0&&Shortage(Dishes[theme])==null?19:0,active?"Contest active.":V("skill")<2||cook==null||juror==null?
                "Need a level two chef and a local judge.":V("cool")>Day?"Wait until day "+V("cool")+".":null,()=>{
                    Set("theme",theme+1);Set("contest",1);Set("eventRoom",slot);Set("entrant",cook!.Id);
                    Set("judge",juror!.Id);Set("judging",Day+3+grade);Add("events");Set("cool",Day+8);
                    return juror.PersonalName+" will judge "+Dishes[theme].Name+".";
                });
            Act("withdraw","Withdraw the entry","Close the competition without a prize. Entry fees remain spent.",0,active&&judge==null?28:0,
                !active?"No open competition.":null,()=>{Set("contest",0);Add("withdrawals");return "Entry withdrawn.";});
        }
        private void Judge(int quality,float freshness,Citizen guest)
        {
            var juror=sim.CareResident(n,V("judge"));
            bool present=juror!=null&&site!=null&&sim.DinerPresent(n,site,juror)&&!InBrigade(juror.Id);
            bool win=present&&quality>=3&&freshness>=.70f&&Day<=V("judging");
            Set("contest",0);Set("score",Math.Clamp(quality+10,0,25));Add(win?"wins":"losses");
            if(win){sim.AddExperience(cook!,4);Set("stars",Math.Min(5,Stars+1));}
            sim.Minute(n,"Culinary competition",win?$"{cook!.PersonalName} won the cup serving {guest.PersonalName}.":present?"Entry missed the quality or freshness threshold.":"Judge unavailable.",win?3:-1);
        }
    }
}
