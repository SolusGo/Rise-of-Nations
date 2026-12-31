using B=Sovereign.Core.BuildingKind;
using K=Sovereign.Core.FoodKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed record RestaurantBranch(int Slot,int Building,int Store,string Place,string Chef,int Served,string Favourite,
    string Special,string? Problem,int Price,int LastDay);

public sealed partial class Simulation
{
    private sealed record Course(string Name,K Main,int Qty=1,K? Side=null,int Training=0);
    private static readonly Course[] Dishes=
    [
        new("Roasted roots",K.Roots,2),new("Nut crumble",K.Nuts),new("Seasonal compote",K.Berries),
        new("Pantry supper",K.Provisions,3),new("Orchard salad",K.Berries,1,K.Nuts,1),
        new("Harvest bowl",K.Roots,1,K.Nuts,1),new("Harbour chowder",K.SmokedFish,1,K.Roots,2),
        new("Country platter",K.Bread,1,K.Cheese,2),new("Winter conserve",K.PreservedFruits,1,K.Nuts,1),
        new("Market pickles",K.PickledVegetables,1,K.Provisions,1),new("Garden stew",K.Vegetables,1,K.Beans,2),
        new("Festival loaf",K.Bread,1,K.Honey,3)
    ];
    private static readonly K[] ChefBases=[K.Roots,K.Provisions,K.Bread,K.Rice];
    private static readonly K[] ChefSides=[K.Nuts,K.Berries,K.Cheese,K.PickledVegetables];
    public static string RestaurantDishName(int index)=>(uint)index<Dishes.Length?Dishes[index].Name:
        index is >=12 and <28?ChefBases[(index-12)/4]+" with "+ChefSides[(index-12)%4]:"None";
    private static bool KitchenHost(B kind)=>kind is B.Marketplace or B.MeetingHouse or B.TownHall or B.Farmhouse;
    private Building? RestaurantVenue(Nation n,int slot)
    {
        if(slot>0)return CollectiveSite(n,n.Seat.Read("venue"+slot)) is {} branch&&KitchenHost(branch.Kind)?branch:null;
        var seat=InstitutionSite(n,n.SeatBuilding);
        if(seat==null||seat.Position.DistanceTo(n.Capital)>10)
            seat=ReviewSites(n.Id).FirstOrDefault(x=>x.Kind==B.TownHall&&x.Position.DistanceTo(n.Capital)<10&&InstitutionSite(n,x.Id)!=null);
        return seat!=null&&seat.Design?.Paused!=true?seat:null;
    }
    private Citizen? RestaurantChef(Nation n,int slot,Building? venue)
    {
        var person=ScienceFellow(n,n.Seat.Read(slot==0?"chef":"chef"+slot));
        return person!=null&&venue!=null&&person.Fatigue<85&&person.Position.DistanceTo(venue.Position)<=24+ScienceGrade(n)*3&&
            SameShore(person.Position,venue.Position)?person:null;
    }
    private bool KitchenAccess(Nation n,Building venue,Building store)=>store.Nation==n.Id&&store.Complete&&store.Health>0&&
        store.Design?.Paused!=true&&DepotCapacity(store,R.Food)>0&&store.Position.DistanceTo(venue.Position)<=26+ScienceGrade(n)*3&&
        SameShore(store.Position,venue.Position)&&InstitutionSite(n,store.Id)!=null;
    private int KitchenPantry(Nation n,int slot,Building? venue)
    {
        if(!HasFood||venue==null)return -1;
        if(!HasLocalInventories)return 0;
        int fixedStore=n.Seat.Read("store"+slot);
        if(fixedStore>0)return State.Buildings.TryGetValue(fixedStore,out var store)&&KitchenAccess(n,venue,store)?store.Id:-1;
        if(KitchenAccess(n,venue,venue))return venue.Id;
        return ReviewSites(n.Id).Where(x=>KitchenAccess(n,venue,x)).MinBy(x=>x.Position.DistanceTo(venue.Position))?.Id??-1;
    }
    public int RestaurantActiveKitchens(Nation n)
    {
        if(n.Seat.Number!=441||!HasFood)return 0;
        int total=0;
        for(int slot=0;slot<3;slot++)
        {
            if(slot!=0&&n.Seat.Read("venue"+slot)==0)continue;
            var room=RestaurantVenue(n,slot);
            if(RestaurantChef(n,slot,room)!=null&&KitchenPantry(n,slot,room)>=0)total++;
        }
        return total;
    }
    private int RegionalDish(Nation n,Building room)
    {
        var town=SettlementOf(room);
        if(town is {Capital:false}&&!SameShore(n.Capital,town.Center))return 6;
        if(room.Kind==B.Farmhouse)return 10;
        if(room.Kind==B.Marketplace)return 7;
        return (town?.Id??room.Id)%2==0?4:5;
    }
    public IEnumerable<RestaurantBranch> RestaurantBranches(Nation n)
    {
        if(n.Seat.Number!=441)yield break;
        var s=n.Seat;
        for(int i=0;i<3;i++)
        {
            if(i!=0&&s.Read("venue"+i)==0)continue;
            var room=RestaurantVenue(n,i);
            var cook=RestaurantChef(n,i,room);
            int pantry=KitchenPantry(n,i,room);
            yield return new(i,room?.Id??s.Read("venue"+i),pantry,room==null?"Closed":(SettlementOf(room)?.Name??"Local")+" · "+room.Kind,
                cook?.PersonalName??"Unavailable",s.Read("covers"+i),room==null?"—":RestaurantDishName(RegionalDish(n,room)),
                RestaurantDishName(s.Read("feature"+i)-1),!HasFood?"Enable food inventories at founding.":room==null?"Restore the kitchen and staff.":
                cook==null?"Appoint a willing local chef.":pantry<0?"Select a nearby working pantry.":null,
                s.Read(i==0?"price":"price"+i,2),s.Read("mealDay"+i));
        }
    }

    private void RestaurantDay(Nation n)
    {
        var s=n.Seat;
        if(s.Read("requested")>0&&Day>s.Read("replyBy"))
        {
            s.Set("requested",0);s.Add("missed",1);
            Minute(n,"Review closed","The complimentary tasting window expired.",-1);
        }
        if(s.Read("diner")>0)
        {
            int slot=s.Read("booking");
            bool expired=Day>s.Read("deadline");
            var site=RestaurantVenue(n,slot);
            if(expired||site==null||!State.Citizens.TryGetValue(s.Read("diner"),out var guest)||!DinerPresent(n,site,guest))
            {
                s.Set("diner",0);s.Add("cancelled",1);
                if(expired)s.Set("stars",Math.Max(0,s.Read("stars")-1));
                Minute(n,"Table released",expired?"The reserved guest waited too long. One star lost.":"The venue or guest became unavailable.",expired?-2:0);
            }
        }
        if(s.Read("contest")>0&&Day>s.Read("judging"))
        {
            s.Set("contest",0);s.Add("withdrawals",1);Minute(n,"Competition closed","No qualifying entry arrived in time.",-1);
        }
    }

    private bool DinerPresent(Nation n,Building site,Citizen c)
    {
        if(c.Nation<0||c.Nation>=State.Nations.Count||!CareReceiver(State.Nations[c.Nation],c)||c.Hunger>=90||
            c.Position.DistanceTo(site.Position)>20+ScienceGrade(n)*3||!SameShore(c.Position,site.Position))return false;
        if(c.Nation==n.Id)return true;
        return HasDiplomacy&&KnowsNation(n.Id,c.Nation)&&KnowsNation(c.Nation,n.Id)&&!MayFight(n.Id,c.Nation)&&
            !TradeRestricted(n.Id,c.Nation)&&CommercialPassage(c.Nation,n.Id)&&ScienceVisible(n,c.Position)&&c.Happiness>=50;
    }

    private sealed partial class DiningRoom
    {
        private readonly Simulation sim;
        private readonly Nation n;
        private readonly SeatBoard b;
        private readonly SeatState s;
        private readonly int slot,grade,pantry,price,keep,season,regional;
        private readonly Building? site;
        private readonly Citizen? cook;
        private readonly float reserve;
        private readonly Dictionary<K,(float Amount,float Freshness)> available=[];
        private int V(string key,int fallback=0)=>s.Read(key,fallback);
        private void Set(string key,int value)=>s.Set(key,value);
        private void Add(string key,int amount=1)=>s.Add(key,amount);
        private int Day=>sim.Day;
        private int Stars=>V("stars");
        private string PriceKey=>slot==0?"price":"price"+slot;
        private string ChefKey=>slot==0?"chef":"chef"+slot;
        private int Kitchens=>1+(V("venue1")>0?1:0)+(V("venue2")>0?1:0);
        private bool Booked=>V("diner")>0;
        private bool OurBooking=>Booked&&V("booking")==slot;
        private int Wait=>OurBooking?Math.Max(0,Day-V("ordered")):0;
        private bool InBrigade(int id)=>id==V("chef")||id==V("chef1")||id==V("chef2")||id==V("apprentice");
        private bool Office(Portfolio post)=>n.Ministry.Cabinet.TryGetValue(post,out var minister)&&sim.CareResident(n,minister.Citizen)!=null;
        private void Act(string id,string name,string text,int cost,int priority,string? reason,Func<string> execute)=>
            b.Offer(id,name,text,cost,reason,priority,execute);
        internal DiningRoom(Simulation game,Nation owner,SeatBoard board)
        {
            sim=game;n=owner;b=board;s=owner.Seat;slot=V("room");grade=sim.ScienceGrade(n);season=(int)sim.CurrentSeason;
            site=sim.RestaurantVenue(n,slot);cook=sim.RestaurantChef(n,slot,site);pantry=sim.KitchenPantry(n,slot,site);
            price=V(PriceKey,2);keep=V("keep",3);
            reserve=sim.HasFood?Math.Max(sim.LockedReserve(n.Id),sim.Rules.Meal*sim.Population(n.Id)*keep):0;
            regional=site==null?5:sim.RegionalDish(n,site);
        }
        private (float Amount,float Freshness) Stock(K k)
        {
            if(pantry<0)return default;
            if(!available.TryGetValue(k,out var result))available[k]=result=sim.InspectFood(n.Id,pantry,k);
            return result;
        }
        private string? Shortage(Course recipe)
        {
            if(!sim.HasFood)return "Enable food inventories at founding.";
            if(site==null||cook==null)return "Need an operating kitchen and its chef nearby.";
            if(pantry<0)return "Select an accessible pantry near the kitchen.";
            int units=recipe.Qty+(recipe.Side!=null?1:0);
            if(n.Amount(R.Food)-units<reserve)return "Protected civilian reserve. Supply more meals or review the reserve.";
            if(pantry>0&&sim.LocalStock(sim.State.Buildings[pantry],R.Food)-sim.FoodReserved(pantry)<units)
                return "Not enough uncommitted food in this pantry.";
            if(Stock(recipe.Main).Amount<recipe.Qty)return $"Bring {recipe.Qty} {recipe.Main} to this pantry.";
            if(recipe.Side is {} kind&&Stock(kind).Amount<1)return $"Bring one {kind} to this pantry.";
            return null;
        }
        // Validate the whole order before taking the first lot. Inspector
        // projections include pending generic debits and freight reservations.
        private float Debit(Course recipe)
        {
            float freshness=Stock(recipe.Main).Freshness;
            float amount=sim.TakeFood(n.Id,pantry,recipe.Main,recipe.Qty);
            if(recipe.Side is {} side)
            {
                freshness=Math.Min(freshness,Stock(side).Freshness);
                amount+=sim.TakeFood(n.Id,pantry,side,1);
            }
            n.UsedToday[(int)R.Food]+=amount;
            return freshness;
        }
        private Citizen? Guest(bool foreign)
        {
            if(site==null)return null;
            if(OurBooking)
            {
                var person=sim.State.Citizens.GetValueOrDefault(V("diner"));
                return person!=null&&!InBrigade(person.Id)&&sim.DinerPresent(n,site,person)?person:null;
            }
            int limit=20+3*grade;
            Citizen? best=null;float bestScore=float.MinValue;
            int count=0;
            foreach(var c in sim._people.Around(site.Position,limit))
            {
                if(++count>160)break;
                if((c.Nation!=n.Id)!=foreign||InBrigade(c.Id)||Booked&&V("diner")==c.Id||!sim.DinerPresent(n,site,c))continue;
                float score=(c.Wealth>=price+1?100:0)+c.Hunger+(V("lastGuest")==c.Id?-8:0);
                if(score>bestScore||score==bestScore&&best!=null&&c.Id<best.Id){best=c;bestScore=score;}
            }
            return best;
        }
        private int Taste(Citizen guest)=>OurBooking&&V("orderedDish")>0?V("orderedDish")-1:
            guest.Nation==n.Id?(guest.Id%3==0?regional:season):(guest.Nation+guest.Id)%4;
        private Course Special(int index)=>new(RestaurantDishName(index),ChefBases[(index-12)/4],1,ChefSides[(index-12)%4],1);
        private void HousePlate(Citizen? guest)
        {
            int a=V("base"+slot),z=V("side"+slot),dish=12+a*4+z;
            Act("design","Change the main ingredient",$"{ChefBases[a]} → {ChefBases[(a+1)%4]}. Set a new house special for this kitchen.",0,0,
                cook==null?"Hire a local chef.":null,()=>{
                    Set("base"+slot,(a+1)%4);Set("feature"+slot,13+((a+1)%4)*4+z);return "Main course updated.";
                });
            Act("side","Change the accompaniment",$"{ChefSides[z]} → {ChefSides[(z+1)%4]}. Set a new house special for this kitchen.",0,0,
                cook==null?"Hire a local chef.":null,()=>{
                    Set("side"+slot,(z+1)%4);Set("feature"+slot,13+a*4+(z+1)%4);return "Side dish updated.";
                });
            if(V("feature"+slot)!=dish+1)
                Act("designate","Feature the chef’s recipe",RestaurantDishName(dish)+" gains one quality point.",0,0,
                    cook==null?"Hire a local chef.":null,()=>{Set("feature"+slot,dish+1);return "House recipe featured.";});
            Menu(dish,guest);
        }
        private string? MealProblem(Course recipe,Citizen? guest)
        {
            if(guest==null)return "Need a willing local guest in range.";
            if(V("skill")<recipe.Training)return $"Train the head chef to level {recipe.Training}.";
            if(guest.Nation!=n.Id&&guest.Wealth<price+1)return "Visitor cannot afford this cover and retain one gold.";
            return Shortage(recipe);
        }
        private void Menu(int index,Citizen? guest)
        {
            var recipe=index<12?Dishes[index]:Special(index);
            int charge=guest!=null&&guest.Wealth>=price+1?price:0;
            int taste=guest==null?season:Taste(guest);
            bool favourite=regional==index,selected=V("feature"+slot)==index+1;
            int skill=V("skill");
            int quality=skill+(season==index?2:0)+(favourite?2:0)+(taste==index?1:0)+(selected?1:0)-
                (charge==0?1:charge)-(Wait>1?1:0)-(V("served")%4==3?1:0)-(OurBooking&&taste!=index?1:0);
            string Ingredient(K k,int qty)=>$"{qty} {k} ({Stock(k).Amount:0.#} available · {Stock(k).Freshness:P0})";
            string line=Ingredient(recipe.Main,recipe.Qty)+(recipe.Side is {} other?" + "+Ingredient(other,1):"");
            string hint=(favourite?"Regional · ":"")+(season==index?"Seasonal · ":"")+(selected?"House special · ":"");
            bool contest=V("contest")==1&&V("eventRoom")==slot&&V("theme")==index+1&&V("entrant")==V(ChefKey);
            // Forecast with the same lots and critic rules used at service. A stale
            // side dish can spoil an otherwise excellent main course.
            float projected=Stock(recipe.Main).Freshness;
            if(recipe.Side is {} side)projected=Math.Min(projected,Stock(side).Freshness);
            bool inspector=Office(Portfolio.Health);
            int Score(float freshness)=>quality+(freshness>=.75f?1:freshness<.4f?-2:0)+(inspector&&freshness>=.55f?1:0);
            int forecast=Score(projected);
            string outlook=forecast>0?(Stars<5?"Gain a star":"Keep five stars"):
                forecast<0?(Stars>0?"Lose a star":"Remain unrated"):"Rating unchanged";
            int priority=contest?35:OurBooking?25+(taste==index?4:0):12+Math.Clamp(quality,-4,4)+(charge>0?2:0);
            if(Kitchens==3 && !OurBooking && !contest)
                priority=forecast<0?0:forecast==0?9:14+Math.Min(forecast,4);
            Act("menu"+index,(index<12?"":"Chef’s plate · ")+recipe.Name,$"{hint}{line}. "+(charge>0?$"{charge} gold from the guest.":"Community cover · no income.")+
                (contest?" Competition entry.":"")+$" If served now · {outlook}.",0,priority,MealProblem(recipe,guest),()=>{
                    float freshness=Debit(recipe);
                    int result=Score(freshness);
                    if(charge>0){guest!.Wealth-=charge;n.SetTreasury(n.Treasury+charge);Add("receipts",charge);}
                    else Add("free");
                    guest!.Hunger=Math.Max(0,guest.Hunger-Math.Min(35,12*(recipe.Qty+(recipe.Side==null?0:1))/sim.Rules.Meal));
                    guest.Happiness=Math.Clamp(guest.Happiness+Math.Clamp(result,-3,4),0,100);
                    if(guest.Nation!=n.Id)
                    {
                        Add("visitors");sim.ChangeRelation(guest.Nation,n.Id,Math.Sign(result),0,"Visiting diner");
                    }
                    Set("lastGuest",guest.Id);Set("waited",Wait);Set("lastService",Day);Set("mealDay"+slot,Day);
                    Set("plate"+slot,index+1);Set("fresh",Math.Clamp((int)(freshness*100),0,100));Add("served");Add("covers"+slot);
                    if(OurBooking)Set("diner",0);
                    if(favourite)Add("regional");
                    Set("stars",Math.Clamp(Stars+Math.Sign(result),0,5));
                    cook!.Happiness=Math.Clamp(cook.Happiness+Math.Sign(result),0,100);
                    if(contest)Judge(result,freshness,guest);
                    sim.KitchenReview(n,cook,result,site!,index,slot);
                    return $"{guest.PersonalName} received {recipe.Name} at #{site!.Id}. "+(charge==0?"No fee.":$"{charge} gold paid.")+$" {Stars}/5 stars.";
                });
        }
    }
}
