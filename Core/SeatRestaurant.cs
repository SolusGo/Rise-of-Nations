namespace Sovereign.Core;

internal static class SeatRestaurantRules
{
    internal static void Validate(SeatState s)
    {
        int V(string key)=>s.Read(key);
        bool ValidBranch(int slot)
        {
            int cook=V("chef"+slot),site=V("venue"+slot);
            return V("price"+slot)<=3&&V("plate"+slot)<=28&&V("feature"+slot)<=28&&V("base"+slot)<4&&V("side"+slot)<4&&
                (slot==0||(cook==0)==(site==0)&&(cook==0||cook!=V("chef")&&cook!=V("apprentice")));
        }
        if(s.Accounts.Values.Any(x=>x<0)||V("skill")>3||V("stars")>5||V("price")>3||V("branches")>3||
            !ValidBranch(0)||!ValidBranch(1)||!ValidBranch(2)||V("room")>2||V("room")!=0&&V("venue"+V("room"))==0||
            V("venue1")>0&&(V("venue1")==V("venue2")||V("chef1")==V("chef2"))||
            V("supplyRoom")>2||V("load")>6||V("orderedDish")>12||V("reviewRoom")>2||V("booking")>2||V("diner")!=0&&(V("ordered")==0||V("deadline")-V("ordered") is <1 or >4)||
            V("contest")>1||V("theme")>12||V("eventRoom")>2||V("fresh")>100||V("score")>25||
            V("contest")>0&&(V("theme")==0||V("judge")==0||V("entrant")==0||V("entrant")==V("judge")||V("judging")==0)||
            V("keep")>6||V("requested")>4||V("requested")>0&&V("critic")==0||V("practice")>2||
            V("apprentice")>0&&V("apprentice")==V("chef")||V("practice")>0&&V("apprentice")==0)
            throw new InvalidDataException("Invalid restaurant service records.");
        for(int i=0;i<4;i++)
            if(V("rating"+i)>5||V("dish"+i)>28||V("answered"+i)>1||V("quality"+i)>25)
                throw new InvalidDataException("Invalid restaurant review.");
    }
}

public sealed partial class Simulation
{
    private static FoodKind MenuCourse(int dish)=>dish switch
    {
        1=>FoodKind.Roots,2=>FoodKind.Nuts,3=>FoodKind.Berries,_=>FoodKind.Provisions
    };

    private void KitchenReview(Nation n,Citizen chef,int result,Building site,int dishIndex,int slot)
    {
        var s=n.Seat;int grade=ScienceGrade(n);
        var apprentice=ScienceFellow(n,s.Read("apprentice"));
        if(slot==0&&apprentice!=null&&apprentice.Fatigue<65&&s.Read("practice")<2&&apprentice.Position.DistanceTo(chef.Position)<=20+grade*4&&
            SameShore(apprentice.Position,chef.Position))
        {s.Add("practice",1);apprentice.Fatigue+=6;}
        if(s.Read("served")%4!=0)return;
        var critic=CareNeighbours(n,site.Position,25+4*grade).Take(40).Where(c=>c!=chef&&c!=apprentice&&c.Id!=s.Read("chef1")&&
            c.Id!=s.Read("chef2")&&c.Id!=s.Read("chef")).OrderBy(c=>c.Id==s.Read("critic")).ThenByDescending(c=>c.Hunger).FirstOrDefault();
        if(critic==null){s.Set("requested",0);return;}
        int key=s.Read("reviews")%4;s.Add("reviews",1);
        s.Set("reviewRoom",slot);s.Set("criticSite",site.Id);
        s.Set("reviewDay"+key,Day);s.Set("reviewer"+key,critic.Id);s.Set("dish"+key,dishIndex+1);
        s.Set("rating"+key,s.Read("stars"));s.Set("quality"+key,Math.Clamp(result+10,0,25));s.Set("answered"+key,0);s.Set("place"+key,site.Id);
        s.Set("critic",critic.Id);s.Set("requested",1+(int)CurrentSeason);s.Set("replyBy",Day+3+grade);
        var dish=MenuCourse(s.Read("requested"));
        Minute(n,"Kitchen review",$"{critic.PersonalName} gave {s.Read("stars")} stars and requested {dish} by day {s.Read("replyBy")}.",Math.Sign(result));
    }

    private void KitchenBoard(Nation n,SeatBoard b,Citizen? chef,int pantry,float floor,Building? site,int slot)
    {
        var s=n.Seat;int grade=ScienceGrade(n);
        int V(string key)=>s.Read(key);
        var trainee=ScienceFellow(n,V("apprentice"));
        var next=Trials(n).Where(c=>ScienceWilling(c)&&c.Id!=V("chef")&&c.Id!=V("chef1")&&c.Id!=V("chef2")&&
            c.Id!=V("diner")&&c.Id!=V("critic")&&c.Fatigue<55).MinBy(c=>c.Fatigue);
        bool ready=trainee!=null&&V("practice")==2;
        b.Describe(b.Title,b.Briefing+$"\nApprentice {trainee?.PersonalName??"vacant"} · supervised services {V("practice")}/2 · customer replies {V("replies")}.");
        b.Offer("apprentice","Hire a kitchen apprentice",
            $"Pay {next?.PersonalName??"a willing cook"} two gold. Attend two services within {20+grade*4} tiles of the chef at six fatigue each. Replacing the head chef ends training.",2,
            slot!=0||chef==null||V("skill")<3?"Complete three workshops at the main kitchen.":next==null||trainee!=null?"Requires an opening and a rested apprentice.":null,
            n.MealCoverage>=.95f?10:0,()=>{
                next!.Wealth+=2;s.Set("apprentice",next.Id);s.Set("practice",0);return next.PersonalName+" joined the brigade.";
            });
        b.Offer("promote","Promote the apprentice","After two attended services the assistant can take charge at skill two, including after a chef leaves.",0,
            ready&&slot==0?null:"Select the main kitchen with a willing apprentice and two supervised services.",chef==null?36:0,()=>{
                s.Set("chef",trainee!.Id);s.Set("skill",2);s.Set("apprentice",0);s.Set("practice",0);s.Add("promotions",1);return trainee.PersonalName+" took over the kitchen.";
            });
        if(V("requested")==0||Day>V("replyBy"))return;
        var critic=CareResident(n,V("critic"));var dish=MenuCourse(V("requested"));
        b.Offer("reply","Invite a reviewer back",
            $"Give {critic?.PersonalName??"the reviewer"} one complimentary {dish} by day {V("replyBy")}. Recover one star, raise happiness and reduce hunger. No paid service or new review.",0,
            slot!=V("reviewRoom")||site==null||V("criticSite")>0&&V("criticSite")!=site.Id?"Select the original kitchen.":
            chef==null||critic==null||critic.Position.DistanceTo(site.Position)>25+4*grade||!SameShore(site.Position,critic.Position)?"Bring the reviewer and chef back to service.":
            pantry<0||FoodStock(n.Id,pantry,dish)<1||n.Amount(Resource.Food)-1<floor?"Protect civilian reserves and supply the requested dish.":null,
            V("stars")<5||critic?.Hunger>=12?24:0,()=>{
                float served=TakeFood(n.Id,pantry,dish,1);n.UsedToday[(int)Resource.Food]+=served;
                critic!.Hunger=Math.Max(0,critic.Hunger-12*served/Rules.Meal);critic.Happiness=Math.Min(100,critic.Happiness+5);
                s.Set("requested",0);s.Set("stars",Math.Min(5,V("stars")+1));s.Add("replies",1);
                if(V("reviews")>0)s.Set("answered"+((V("reviews")-1)%4),1);
                return critic.PersonalName+" accepted a complimentary tasting.";
            });
    }
}
