using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using F=Sovereign.Core.FoodKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void HospitalityBoard(Nation n,SeatBoard b)=>new Stewardship(this,n,b).Hospitality();
    private void HospitalityDay(Nation n)=>new Stewardship(this,n,null).Hospitality();
    private sealed partial class Stewardship
    {
        public void Hospitality()
        {
            switch(s.Number)
            {
                case 454:case 464:PublicMeals();break;
                case 455:Guesthouse();break;
                case 456:Seafood();break;
                case 457:PlantKitchen();break;
                case 458:Chocolate();break;
                case 459:ColdService();break;
                case 460:Preservation();break;
                case 461:FarmTable();break;
                case 462:CookOff();break;
                case 463:ForeignMenu();break;
                case 465:Catering();break;
            }
            if(b!=null)
            {
                HospitalityDecisions();
            }
        }
        void PublicMeals()
        {
            bool relief=s.Number==464;
            if(b==null)
            {
                if(R("portions")>0 && R("expires")<=Day){Add("waste",R("portions"));Set("portions",0);Risk(3);}
                return;
            }
            var donor=Willing().Where(c=>c.Wealth>=4&&c.Id!=R("donor")).OrderByDescending(c=>c.Wealth).FirstOrDefault();
            var guests=sim.Trials(n).Where(c=>c.Embarked==0&&c.Health>0&&c.Hunger>=0&&c.Id!=R("last")&&
                (!relief||c.Hunger>0||c.ShortMeals>0||c.Home==0||c.Wealth<2))
                .OrderByDescending(c=>c.Hunger+c.ShortMeals*2+(c.Home==0?4:0)).ThenBy(c=>c.Wealth).ThenBy(c=>c.Id).ToArray();
            var person=guests.FirstOrDefault();
            F[] food=relief?[F.Roots,F.Beans]:[F.Bread,F.Vegetables];
            string counter=relief?"recipients":"servings";
            Kitchen(relief?"Household soup relief":"Shared supper",$"Contributions {R("fund")}/6 · portions {R("portions")} · served {R(counter)} · priority {person?.PersonalName??"none"} · spoiled {R("waste")}.",
                relief?"Five priority meals":"A table of ten",R(counter)>=(relief?5:10),"Food is spoiling. Check the service roster.");
            Choice(relief?"relief":"kitchen",relief?"Establish a soup kitchen":"Open a community kitchen","Fund the first shared pot.",4,9,()=>{Set("open",1);Set("fund",2);},R("open")>0?"Kitchen operating.":null);
            Choice("pledge","Accept a voluntary pledge",$"{donor?.PersonalName} contributes one gold from surplus wealth.",0,R("fund")<2?8:0,()=>{
                donor!.Wealth-=1;Set("donor",donor.Id);Add("fund");
            },R("open")==0||R("fund")>=6||donor==null?"Need a willing donor and space in the fund.":null);
            Choice("match","Match contributions","Add two public credits.",2,R("fund")==0?7:0,()=>Add("fund",2),R("open")==0||R("fund")>4?"Open the kitchen and use the current fund.":null);
            Choice("pot","Prepare two meals","Use one credit and "+Contents(food)+". Serve within three days.",0,8,()=>{
                Cook(food);Add("fund",-1);Set("portions",2);Set("expires",Day+4);
            },R("fund")==0||R("portions")>0?"Need one credit and an empty pot.":!Ingredients(food)?"Insufficient surplus ingredients.":null);
            Choice("serve","Serve "+(person?.PersonalName??"a household"),"Deliver a meal to the next priority resident.",0,10,()=>{
                Serve([person!],4);Set("last",person!.Id);Add(counter);Add("portions",-1);Risk(-2);
            },R("portions")==0||person==null?"Need a prepared meal and an eligible guest.":null);
            if(relief)
            {
                // Select only on dispatch. Ordinary queues remain bounded to the local rotating sample.
                Choice("outreach","Send a relief round","Find the hungriest eligible resident across the national roll. Return an unused serving to the pot.",0,person==null?8:0,()=>{
                    var recipient=sim.ReviewRoster(n.Id).Where(c=>c.Nation==n.Id&&c.Embarked==0&&c.Health>0&&c.Id!=R("last")&&
                        c.Field is not {Captor:>=0}&&(c.ShortMeals>0||c.Hunger>0||c.Home==0||c.Wealth<2)).OrderByDescending(c=>c.Hunger+2*c.ShortMeals)
                        .ThenBy(c=>c.Wealth).ThenBy(c=>c.Id).FirstOrDefault();
                    if(recipient==null){Report("Relief round","No eligible household was waiting. The serving remains available.");return;}
                    Serve([recipient],5);Set("last",recipient.Id);Add("recipients");Add("rounds");Decay("portions");Risk(-2);
                    Report("Relief delivery",recipient.PersonalName,1);
                },R("portions")==0?"Prepare a serving first.":null);
                Choice("review","Review kitchen rota","Clear six pressure after spoiled servings.",2,Crisis?18:0,()=>Risk(-6),!Crisis?"No open welfare review.":null);
            }
            else
            {
                Choice("supper","Hold a shared supper","Serve two portions to separate guests and bring the group together.",1,7,()=>{
                    Serve(guests.Take(2),5);Set("last",guests[1].Id);Add("servings",2);Set("portions",0);Risk(-3);
                },R("portions")!=2||guests.Length<2?"Need a full pot and two diners.":null);
                Remedy("review","Review kitchen rota","Reopen distribution after waste.");
            }
        }
        void Guesthouse()
        {
            var guest=Worker("guest");
            var house=Site("house");
            if(b==null)
            {
                if(!Booked)return;
                if(Due||guest==null||house==null){Outcome(false,"Booking lost","","The guest or the room became unavailable.","stays");return;}
                if(R("meals")>0&&guest.Position.DistanceTo(house.Position)<=20+5*era&&sim.SameShore(guest.Position,house.Position)){Add("meals",-1);Serve([guest]);Add("nights");}
                if(R("nights")==2)Outcome(true,"Checkout",guest.PersonalName+" received both evening meals.","","stays");
                return;
            }
            var available=Sites().FirstOrDefault(x=>x.Kind is B.House or B.TownHall);
            var traveller=Willing().Where(c=>c.Id!=R("guest")&&(house==null||c.Position.DistanceTo(house.Position)<=20+5*era&&sim.SameShore(c.Position,house.Position))).OrderByDescending(c=>available==null?0:c.Position.DistanceTo(available.Position)).FirstOrDefault();
            Kitchen("Room and board",$"House #{R("house")} · guest {guest?.PersonalName??"none"} · nights {R("nights")}/2 · dinners prepared {R("meals")}.",
                "Four complete stays",R("stays")>=4,"Bookings need two meals and a sound building.");
            Choice("hotel","Open a guesthouse","Reserve space at an existing house or town hall.",6,8,()=>Set("house",available!.Id),house!=null||available==null?"Requires a vacant guesthouse contract and suitable building.":null);
            Choice("book","Reserve two nights","Welcome "+traveller?.PersonalName+" for two dinners.",1,7,()=>{Set("breakfast",0);Set("guest",traveller!.Id);Set("due",Day+5);Set("nights",0);Set("meals",0);},house==null||Booked||traveller==null?"Need a vacant room and willing traveller.":null);
            Choice("dinner","Prepare both dinners","Use "+Contents(F.Bread,F.Cheese)+".",1,9,()=>{Cook(F.Bread,F.Cheese);Set("meals",2);},
                !Booked||R("nights")+R("meals")>0?"Reserve a stay first.":!Ingredients(F.Bread,F.Cheese)?"Insufficient surplus ingredients.":null);
            Remedy("release","Release the room","Clear the booking and plan new service.");
        }
        void Seafood()
        {
            if(b==null)
            {
                if(R("catch")>0&&R("fresh")<Day){Set("catch",0);Risk(4);}
                return;
            }
            bool shell=SeasonNow is Season.Spring or Season.Autumn;
            F catchOfDay=shell?F.Shellfish:F.Fish;
            Kitchen("Harbour catch menu",$"In season {catchOfDay} · landing {R("catch")} · serve by day {R("fresh")} · plates {R("plates")}.",
                "Fish and shellfish",R("fish")>0&&R("shell")>0,"Unsold catches have spoiled.");
            Choice("menu","Plan the seafood menu","Approve seasonal procurement.",3,8,()=>Set("menu",1),R("menu")>0?"Menu established.":null);
            Choice("landing","Receive the catch","Collect "+Contents(catchOfDay)+" from the kitchen store.",1,7,()=>{Cook(catchOfDay);Set("smoked",0);Set("catch",shell?1:2);Set("fresh",Day+2+era);},
                R("menu")==0||R("catch")>0?"Plan the menu and clear the previous landing.":!Ingredients(catchOfDay)?"Deliver seasonal seafood.":null);
            Choice("plate","Plate the catch","Serve the fresh landing to a local guest.",1,9,()=>{Serve(Willing().Take(1));Add(R("catch")==1?"shell":"fish");Set("catch",0);Add("plates");Risk(-2);},
                R("catch")==0||!Willing().Any()?"Need a fresh landing and a guest.":null);
            Remedy("inspection","Inspect fish storage","Review seafood refrigeration.");
        }
        void PlantKitchen()
        {
            if(b==null)return;
            F[] foods=[F.Vegetables,F.Beans,F.Nuts];
            Kitchen("Three plant courses",$"Produce {(R("diet")&1)} · protein {((R("diet")>>1)&1)} · fats {((R("diet")>>2)&1)} · complete menus {R("menus")}.",
                "Three diverse menus",R("menus")>=3,"Protect supply diversity.");
            Choice("garden","Plan a plant menu","Open three supply lines for a varied meal.",3,8,()=>Set("open",1),R("open")>0?"Suppliers invited.":null);
            for(int i=0;i<3;i++)
            {
                int bit=1<<i;F ingredient=foods[i];
                Choice("course"+i,"Order "+ingredient,"Use "+Contents(ingredient)+" from the selected depot.",1,7,()=>{Cook(ingredient);Set("diet",R("diet")|bit);},
                    R("open")==0||(R("diet")&bit)!=0?"Choose a missing course.":!Ingredients(ingredient)?"Supply the missing ingredient.":null);
            }
            Choice("serve","Serve the plant menu","Share three complementary dishes.",0,10,()=>{Serve(Willing().Take(3));Set("diet",0);Add("menus");},
                R("diet")!=7||!Willing().Any()?"Require all three courses and diners.":null);
        }
        void Chocolate()
        {
            if(b==null)
            {
                if(Booked&&Due){Set("due",0);Set("beans",0);Risk(3);}
                return;
            }
            Kitchen("The confectionery house",$"Specialist cocoa lots {R("beans")} · temper {R("temper")}/3 · luxury batches {R("batches")}. Supplier contracts expire after eight days.",
                "A perfect temper",R("premium")>0,"Unused cocoa has been lost.");
            Choice("source","Contract a supplier","Source two cocoa lots for paid confectionery orders.",5,7,()=>{Set("beans",2);Set("due",Day+8);},Booked?"The current supplier still has stock.":null);
            Choice("temper","Temper chocolate","Use a cocoa lot with "+Contents(F.Sugar,F.Milk)+".",2,9,()=>{Cook(F.Sugar,F.Milk);Add("beans",-1);Set("temper",1);if(R("beans")==0)Set("due",0);},
                R("temper")>0||R("beans")==0?"Need a cocoa lot and empty moulds.":!Ingredients(F.Sugar,F.Milk)?"Deliver sugar and milk.":null);
            Choice("finish","Finish with nuts","Use "+Contents(F.Nuts)+" to improve the batch.",1,8,()=>{Cook(F.Nuts);Add("temper",2);},
                R("temper")!=1||!Ingredients(F.Nuts)?"Need tempered chocolate and nuts.":null);
            Choice("box","Box the order","A luxury finish earns public recognition.",1,7,()=>{
                Add("batches");if(R("temper")==3){Add("premium");Report("Luxury goods","Nut pralines delivered.",3);}Set("temper",0);Risk(-2);
            },R("temper")==0?"Prepare chocolate first.":null);
            Remedy("resupply","Review supply","Cancel outstanding lots.",()=>Set("beans",0));
        }
        void ColdService()
        {
            if(b==null)
            {
                if(R("cold")>0)Move("cold",Winter?-1:SeasonNow==Season.Summer?-3:-2);
                if(R("cold")==0&&R("stock")>0){Add("loss",R("stock"));Set("stock",0);Risk(6);}
                return;
            }
            int demand=SeasonNow==Season.Summer?3:Winter?1:2;
            Kitchen("The ice cream counter",$"Cold reserve {R("cold")}/12 · frozen servings {R("stock")} · daily demand {demand} · melted {R("loss")}.",
                "Twelve scoops",R("scoops")>=12,"Replenish cold reserves before another batch.");
            Choice("freezer","Prepare cold storage","Refill the ice supply. Summer consumes three per day.",5,9,()=>Set("cold",Math.Min(12,8+era)),R("cold")>4?"The freezer is still cold.":null);
            Choice("churn","Churn three scoops","Consume "+Contents(F.Milk,F.Sugar,F.Fruits)+".",1,8,()=>{Cook(F.Milk,F.Sugar,F.Fruits);Set("stock",3);},
                R("cold")<4||R("stock")>0?"Need four cold reserve and an empty counter.":!Ingredients(F.Milk,F.Sugar,F.Fruits)?"Supply dairy, sugar and fruit.":null);
            Choice("scoop","Serve seasonal demand","Sell up to "+demand+" portions.",0,10,()=>{
                int sale=Math.Min(demand,R("stock"));Add("stock",-sale);Add("scoops",sale);Risk(-1);Serve(Willing().Take(sale));
            },R("stock")==0?"Churn a fresh batch.":null);
            Remedy("cool","Repair the cold room","Clear spoiled stock.");
        }
        void Preservation()
        {
            if(b==null)
            {
                if(!Due)return;
                bool stored=R("jars")>=2;
                if(stored){Add("jars",-2);Serve(Willing().Take(2));}
                Outcome(stored,"Cellar delivery","Two jars supplied at the agreed date.","Insufficient jars for the contract.","deliveries");return;
            }
            Kitchen("The preservation cellar",$"Jars {R("jars")}/6 · deliveries {R("deliveries")} · long contracts {R("long")}.",
                "Three cellar contracts",R("deliveries")>=3,"Pack fruit ahead of future commitments.");
            Choice("preserve","Open a preservation cellar","Install six sealed jar spaces.",5,7,()=>Set("cellar",1),R("cellar")>0?"Cellar established.":null);
            Choice("jar","Preserve a pair of jars","Consume "+Contents(F.Fruits,F.Sugar)+".",1,R("jars")<2?10:4,()=>{Cook(F.Fruits,F.Sugar);Add("jars",2);},
                R("cellar")==0||R("jars")>4?"Open a cellar with two free spaces.":!Ingredients(F.Fruits,F.Sugar)?"Supply fruit and sugar.":null);
            foreach(int days in new[]{6,12})
                Choice("contract"+days,"Commit for "+days+" days","Reserve two jars for future delivery.",2,days==6?6:5,()=>{Set("due",Day+days);if(days==12)Add("long");},Booked||R("cellar")==0?"Need an available cellar.":null);
            Remedy("settle","Settle the contract","Cancel any outstanding order.");
        }
        void FarmTable()
        {
            var farm=Site("field");
            if(b==null)
            {
                if(!Booked)return;
                if(farm==null||Due)Outcome(false,"Farm collection","","No produce was collected in time.","harvests");
                else if(sim.SiteOperational(farm)&&Production>0)Set("ripe",1);
                return;
            }
            var next=Sites().Where(x=>x.Kind==B.Farm).OrderByDescending(x=>sim.SiteOperational(x)).ThenBy(x=>x.Id==R("field")).FirstOrDefault();
            Kitchen("The farm table",$"Farm #{R("field")} · harvest ready {R("ripe")} · farm meals {R("harvests")}.",
                "Five farm suppers",R("harvests")>=5,"Staff the farm and maintain ingredient stocks.");
            Choice("farm","Establish the commune","Commission meals from working farms.",5,7,()=>Set("charter",1),R("charter")>0?"Commune established.":null);
            Choice("field","Book farm #"+(next?.Id??0),"Wait for a productive shift within six days.",2,6,()=>{Set("breakfast",0);Set("field",next!.Id);Set("ripe",0);Set("due",Day+6);},
                R("charter")==0||next==null||Booked?"Need a commune, an active farm and a free collection date.":null);
            Choice("table","Serve a farm supper","Use "+Contents(F.Vegetables,F.Potatoes)+" after harvest.",1,9,()=>{
                Cook(F.Vegetables,F.Potatoes);Serve(Willing().Take(2));Set("ripe",0);Outcome(true,"Farm supper","Produce collected and served.","","harvests");
            },!Booked||farm==null||!sim.SiteOperational(farm)||R("ripe")==0?"Wait for an active harvest.":!Ingredients(F.Vegetables,F.Potatoes)?"Supply both fresh crops.":null);
            Remedy("reset","Release the field","Cancel the farm booking.",()=>Set("ripe",0));
        }
        void CookOff()
        {
            if(b==null)
            {
                if(Due)Outcome(false,"Cancelled heat","","One of the entries missed judging.","contests");return;
            }
            var chefs=Willing().Take(2).ToArray();
            Kitchen("The national cook-off",$"First entry {R("entry1")} · second entry {R("entry2")} · winner {R("winner")} · contests {R("contests")}.",
                "A diverse final",R("variety")>0,"Two judges' samples must arrive by the deadline.");
            Choice("contest","Announce a cook-off","Invite two chefs to compete within six days.",4,8,()=>{
                Set("juror",0);Set("favourite",0);Set("first",chefs[0].Id);Set("second",chefs[1].Id);Set("due",Day+6);Set("entry1",0);Set("entry2",0);
            },Booked||chefs.Length<2?"Need two willing chefs and a free stage.":null);
            foreach(int i in new[]{1,2})
            {
                F[] food=i==1?[F.Roots,F.Beans]:[F.Milk,F.Fruits,F.Honey];
                int slot=R("entry1")==0?1:2;
                Choice("dish"+i,i==1?"Cook a bean stew":"Prepare a fruit custard","Use "+Contents(food)+" for contestant "+slot+".",1,slot==i?9:7,
                    ()=>{Cook(food);Set("entry"+slot,i);},!Booked||R("entry2")!=0?"Open the contest or complete judging.":!Ingredients(food)?"Deliver surplus ingredients.":null);
            }
            var a=Worker("first");var z=Worker("second");
            Choice("judge","Judge both dishes","Score technique and ingredient variety.",1,10,()=>{
                int preference=Worker("juror") is {} judge&&judge.Position.DistanceTo(n.Capital)<=20+5*era&&sim.SameShore(judge.Position,n.Capital)?R("favourite"):0;
                int Score(int dish)=>dish*2+(dish==preference?3:0);
                var winner=a!.Experience+Score(R("entry1"))>=z!.Experience+Score(R("entry2"))?a:z;
                if(preference>0)Add("heard");
                if(R("entry1")!=R("entry2"))Add("variety");Set("winner",winner.Id);Thank(winner,6);
                Outcome(true,"Cook-off",winner.PersonalName+" won the culinary final.","","contests");
            },!Booked||R("entry2")==0||a==null||z==null?"Require both chefs and both dishes.":null);
            Remedy("cancel","Cancel the final","Release the chefs without a result.");
        }
        void ForeignMenu()
        {
            bool Agreement(int id)=>sim.HasDiplomacy&&sim.ValidParties(n.Id,id)&&!sim.MayFight(n.Id,id)&&
                sim.LiveTreaties(n.Id,id,TreatyKind.ResearchPact).Any()&&!sim.TradeRestricted(n.Id,id);
            int partner=R("partner")-1;
            if(b==null)
            {
                if(Booked&&(!Agreement(partner)||Due))Outcome(false,"Exchange lapsed","","The agreement or service window expired.","cuisines");
                return;
            }
            var other=sim.State.Nations.Where(x=>Agreement(x.Id)).OrderBy(x=>x.Id==R("last")-1).ThenBy(x=>x.Id).FirstOrDefault();
            F[] meal=partner%2==0?[F.Rice,F.Beans]:[F.Fruits,F.Bread];
            Kitchen("The guest chef exchange",$"Partner {other?.Name??"none"} · served menus {R("cuisines")} · current recipe {Contents(meal)}.",
                "Recipes from two partners",R("partners")>=2,"Exchange commitments have lapsed.");
            Choice("exchange","Open a culinary exchange","Invite research partners to share recipes.",4,8,()=>Set("office",1),R("office")==1?"Exchange open.":null);
            Choice("invite","Invite "+(other?.Name??"a partner"),"Agree on a visiting recipe for seven days.",2,7,()=>{Set("learner",0);Set("partner",other!.Id+1);Set("due",Day+7);},
                Booked||R("office")==0||other==null?"Require a live research pact and a free kitchen.":null);
            Choice("service","Host the guest menu","Serve "+Contents(meal)+" to improve mutual trust.",2,9,()=>{
                Cook(meal);Serve(Willing().Take(2));sim.ChangeRelation(partner,n.Id,3,-1,"Shared a guest menu");
                if(R("last")!=partner+1)Add("partners");Set("last",partner+1);
                Outcome(true,"International menu","The kitchen served a recipe from "+sim.State.Nations[partner].Name+".","","cuisines");
            },!Booked||!Agreement(partner)?"Confirm a visiting agreement.":!Ingredients(meal)?"Deliver the ingredients.":null);
            Remedy("settle","Reschedule the exchange","Release the prior agreement.");
        }
        void Catering()
        {
            if(b==null)
            {
                if(!Due)return;
                bool ready=R("trays")>=R("event")+1&&(R("event")!=2||Sites().Any(x=>x.Kind==B.Barracks));
                if(ready)
                {
                    Set("served",R("served")|1<<(R("event")-1));Serve(Willing().Take(R("trays")));
                    if(R("event")==3)Report("Ceremonial dinner","The national banquet was held.",3);
                }
                Outcome(ready,"Catering service","All trays arrived on time.","The contract was not fully supplied.","contracts");
                return;
            }
            Kitchen("The catering calendar",$"Orders {R("contracts")} · trays {R("trays")} of {(Booked?R("event")+1:0)} · completed services {R("served")}/7.",
                "All three tables",R("served")==7,"A contract missed its scheduled meal.");
            Choice("cater","Open the catering office","Accept one national contract at a time.",5,7,()=>Set("office",1),R("office")>0?"Office operating.":null);
            foreach(int i in new[]{1,2,3})
                Choice("event"+i,i==1?"Civic reception":i==2?"Military mess":"Ceremonial dinner",$"Deliver {i+1} trays in {i+2} days.",1+i,(R("served")&(1<<(i-1)))==0?8:4,()=>{
                    Set("kitchenAid",0);Set("event",i);Set("due",Day+2+i);Set("trays",0);
                },Booked||R("office")==0?"Need a free calendar.":i==2&&!Sites().Any(x=>x.Kind==B.Barracks)?"Build a barracks for the mess.":null);
            F meal=R("event") switch{1=>F.Bread,2=>F.MilitaryRations,_=>F.PreparedMeals};
            Choice("tray","Pack a tray","Use "+Contents(meal)+" before the deadline.",0,10,()=>{Cook(meal);Add("trays");},
                !Booked||R("trays")>R("event")?"Accept a contract with trays outstanding.":!Ingredients(meal)?"Deliver surplus food.":null);
            Remedy("settle","Settle a missed contract","Cancel any outstanding order.");
        }
    }
}

internal static class SeatHospitalityRules
{
    internal static void Validate(SeatState s)
    {
        int V(string k)=>s.Read(k);
        bool ok=s.Accounts.Values.All(value=>value>=0)&&V("stress")<=12&&(s.Number switch
        {
            454 or 464=>V("portions")<=2&&V("fund")<=6,
            455=>V("breakfast")<=1&&V("nights")+V("meals")<=2,
            456=>V("smoked")<=1&&V("catch")<=2,
            457=>V("diet")<=7,
            458=>V("beans")<=2&&V("temper")<=3,
            459=>V("cold")<=12&&V("stock")<=3,
            460=>V("jars")<=6,
            461=>V("breakfast")<=1&&V("ripe")<=1&&V("charter")<=1,
            462=>V("favourite")<=2&&(V("juror")==0||V("juror")!=V("first")&&V("juror")!=V("second"))&&V("entry1")<=2&&V("entry2")<=2&&(V("due")==0||V("first")!=V("second")),
            463=>V("partner")<=WorldSettings.MaximumNations,
            465=>V("event")<=3&&V("trays")<=4&&V("served")<=7,
            _=>false
        });
        if(!ok)throw new InvalidDataException("Invalid catering ledger.");
    }
}

public sealed partial class NationPolicy
{
    private static void HospitalityEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        if(V("stress")>=6)change(E.Trade,-.08f);
        switch(s.Number)
        {
            case 454:change(E.Happiness,Math.Min(5,V("servings")));break;
            case 455:change(E.Trade,.03f*Math.Min(5,V("stays")));break;
            case 456:change(E.Sailing,.02f*Math.Min(6,V("plates")));break;
            case 457:change(E.Growth,.03f*Math.Min(4,V("menus")));break;
            case 458:change(E.Influence,.05f*Math.Min(3,V("premium")));break;
            case 459:change(E.Trade,.01f*Math.Clamp(V("scoops")-V("loss"),-8,12));break;
            case 460:change(E.Storage,.035f*Math.Min(4,V("deliveries")));break;
            case 461:change(E.Harvest,.02f*Math.Min(6,V("harvests")));break;
            case 462:change(E.Influence,.025f*Math.Min(6,V("contests")));break;
            case 463:change(E.Trade,.03f*Math.Min(5,V("cuisines")));break;
            case 464:change(E.Recovery,.02f*Math.Min(7,V("recipients")));break;
            case 465:change(E.Hauling,.025f*Math.Min(6,V("contracts")));break;
        }
    }
}
