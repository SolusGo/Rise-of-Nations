namespace Sovereign.Core;

internal static class SeatPatricianRules
{
    internal static void Validate(SeatState s,int day)
    {
        int V(string k)=>s.Read(k);
        bool bid=V("bidClose")!=0,active=V("contract")!=0;
        bool bad=V("silkPatron")<0||V("ironPatron")<0||V("silkPatron")>0&&V("silkPatron")==V("ironPatron")||
            V("silk")==0&&V("silkPatron")!=0||V("iron")==0&&V("ironPatron")!=0||
            V("arrears") is <0 or >1||V("arrears")==1&&(bid||active)||
            V("silkBid") is <0 or >5||V("ironBid") is <0 or >5||
            V("timberQuote") is <0 or >6 or 1||V("bidWins")<0||V("bidWins")>V("deliveries")||
            V("awardsPaid")<0||V("deliveries")<0||V("bidClose")<0||V("bidClose")>day+2;
        if(bid)
            bad|=active||V("silkBid")==0||V("ironBid")==0||V("silkPatron")==0||V("ironPatron")==0||
                V("timberQuote")==0;
        else if(active)
            bad|=V("closing")<=0||V("closing")>day+4||
                V("contract")==1&&V("ironBid")!=0||V("contract")==2&&V("silkBid")!=0||
                V("silkBid")>0&&V("silkPatron")==0||V("ironBid")>0&&V("ironPatron")==0||
                (V("silkBid")+V("ironBid")>0&&V("timberQuote")==0);
        else bad|=V("silkBid")+V("ironBid")!=0||V("timberQuote")!=0;
        // Old direct awards have a named inspector and district but no bid or quote.
        if((bid||active)&&(V("marketTown")<=0||V("clerk")<=0)||V("challenges")<0||bad)
            throw new InvalidDataException("Invalid patrician auction, tender or household account.");
    }
}

public sealed record PatricianDocket(string Silk,string Iron,string District,string Inspector,
    string Terms,string Settlement,string Succession);

public sealed partial class Simulation
{
    // The two guilds bind to distinct household accounts. Hold the original
    // citizen's deposit until it can be returned to that person or the estate.
    private void ReleaseBid(Nation n,string house,bool collect=false)
    {
        var s=n.Seat;
        int gold=s.Read(house+"Bid");
        if(gold==0)return;
        s.Set(house+"Bid",0);
        if(!collect&&State.Citizens.GetValueOrDefault(s.Read(house+"Patron")) is {Health:>0} owner)
        {
            owner.Wealth+=gold;
            Minute(n,"Bond returned",$"{owner.PersonalName} recovered {gold} gold.");
        }
        else
        {
            n.SetTreasury(n.Treasury+gold);
            if(collect)s.Add("awardsPaid",gold);
            Minute(n,collect?"Tender paid":"Unclaimed estate",$"{house} · {gold} gold to the treasury.");
        }
    }
    private void ClosePatrician(Nation n)
    {
        var s=n.Seat;
        ReleaseBid(n,"silk");ReleaseBid(n,"iron");
        s.Set("bidClose",0);s.Set("contract",0);s.Set("timberQuote",0);
        // A later auction can have identical prices and beneficiaries.
        s.Orders?.Queue.RemoveAll(q=>q.Id is "awardsilk" or "awardiron" or "cancelBid" or "replaceClerk" or "deliver");
    }
    private void PatricianDay(Nation n)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        if(V("bidClose")>0&&Day>V("bidClose"))
        {
            ClosePatrician(n);
            Minute(n,"Bids expired","The council adjourned without an award. Both bids were released.",-3);
        }
        if(V("contract")>0&&Day>V("closing"))
        {
            ClosePatrician(n);s.Set("arrears",1);RoyalMood(Competitor(n,V("clerk")),-4);
            Minute(n,"Unfinished tender","The guilds stopped accepting contracts. Outstanding bonds were released.",-4);
        }
        foreach(string house in new[]{"silk","iron"})
        {
            int owner=V(house+"Patron");
            if(owner==0)continue;
            var person=Noble(n,owner);
            bool merged=house=="iron"&&person!=null&&Noble(n,V("silkPatron")) is {} other&&CommonHouse(person,other);
            if(person!=null&&!merged)continue;
            if(V(house+"Bid")>0)
            {
                bool awarded=V("contract")!=0;
                ClosePatrician(n);
                if(awarded)s.Set("arrears",1);
            }
            s.Set(house+"Patron",0);
            string reason=merged?"The two patrons now share a household.":owner==n.Leader?.Citizen?
                "The new First Patrician must relinquish the guild.":"The former patron is unavailable.";
            Minute(n,"Vacant "+house+" chair",reason+" Elect a replacement for the bloc.",-2);
        }
    }

    private (Citizen? Silk,Citizen? Iron,Citizen? Clerk) GuildNominees(Nation n)
    {
        var s=n.Seat;
        var silk=Noble(n,s.Read("silkPatron"));
        var iron=Noble(n,s.Read("ironPatron"));
        var pool=Trials(n).Where(c=>c.Id!=n.Leader?.Citizen).OrderByDescending(c=>c.Wealth).ThenBy(c=>c.Id).ToArray();
        bool Different(Citizen c,Citizen? patron)=>patron==null||!CommonHouse(c,patron);
        var seatedSilk=silk;
        var seatedIron=iron;
        // An empty bloc cannot reserve the last available household ahead
        // of an existing chair. Only seated patrons disqualify an inspector.
        if(iron==null&&s.Read("iron")>0&&s.Read("silk")==0)iron=pool.FirstOrDefault();
        silk??=pool.FirstOrDefault(c=>Different(c,iron));
        iron??=pool.FirstOrDefault(c=>Different(c,silk));
        if(iron==null&&seatedSilk==null&&s.Read("silk")==0)iron=pool.FirstOrDefault();
        // A direct award also works in a small town with only one represented guild.
        var clerk=pool.LastOrDefault(c=>Different(c,silk)&&Different(c,iron))??
            pool.LastOrDefault(c=>Different(c,seatedSilk)&&Different(c,seatedIron));
        return(silk,iron,clerk);
    }
    private static int GuildBid(Citizen? c,int stage)=>c==null?0:
        Math.Clamp((int)MathF.Floor(c.Wealth/2),0,stage+1);

    public PatricianDocket PatricianRegister(int nation)
    {
        var n=State.Nations[nation];var s=n.Seat;
        int V(string k)=>s.Read(k);
        var slate=GuildNominees(n);int grade=RoyalStage(n);
        string Entry(string key,Citizen? person)
        {
            int recorded=V(key+"Patron");
            if(recorded!=0&&person?.Id!=recorded)
            {
                var former=State.Citizens.GetValueOrDefault(recorded)?.PersonalName??"Former patron";
                return $"{V(key)} seats · {former} pending review · {V(key+"Bid")} held";
            }
            string role=recorded==0?"nominee":"patron";
            string name=person==null?"No independent nominee":$"{role} {person.PersonalName} · {person.Wealth:0.0} gold";
            string amount=V(key+"Bid")>0?$"{V(key+"Bid")} held":$"can pledge {GuildBid(person,grade)}";
            return $"{V(key)} seats · {name} · {amount}";
        }
        bool open=V("bidClose")>0||V("contract")>0;
        var town=open?MissionStop(n,V("marketTown")):VotingTowns(n).MinBy(t=>t.Loyalty);
        var clerk=open?Competitor(n,V("clerk")):slate.Clerk;
        int wood=V("timberQuote")>0?V("timberQuote"):6-grade;
        string terms=V("bidClose")>0?$"Award by day {V("bidClose")} · passing over the higher bid costs 5 trust":
            V("contract")>0?$"{(V("contract")==1?"Cloth hall":"Ironworks")} · deliver by day {V("closing")}":
            $"Pledge up to half of personal wealth, capped at {grade+1} gold per house";
        return new(Entry("silk",slate.Silk),Entry("iron",slate.Iron),town?.Name??"District unavailable",
            clerk?.PersonalName??"Vacant",terms+$" · {wood} wood",
            $"{V("deliveries")} deliveries · {V("bidWins")} contested awards fulfilled · {V("awardsPaid")} gold collected",
            (Policy(n.Id).Government.Succession==SuccessionMode.Patricians?
                "The wealthiest eligible candidate takes office. ":"The revised succession law decides the next ruler. ")+
                "An incoming First Patrician gives up their guild chair.");
    }

    private void PatricianCourt(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int v)=>s.Set(k,v);
        void Trust(int delta)=>s.Trust=Math.Clamp(s.Trust+delta,0,100);
        void Decision(string id,string name,string detail,int cost,int priority,Action action,string? issue=null)=>
            b.Offer(id,name,detail,cost,issue,priority,()=>{action();return detail;});
        int silk=V("silk"),iron=V("iron"),total=silk+iron,stage=RoyalStage(n);
        int work=V("contract"),timber=V("timberQuote")>0?V("timberQuote"):6-stage;
        bool bids=V("bidClose")>0,blocked=work>0||bids,arrears=V("arrears")>0;
        var (a,d,officer)=GuildNominees(n);
        var site=VotingTowns(n).MinBy(t=>t.Loyalty);
        var market=MissionStop(n,V("marketTown"));var clerk=Competitor(n,V("clerk"));
        bool Stock(Settlement? town)=>town!=null&&CanPayNearby(n.Id,new(){[Resource.Wood]=timber},town.Center);
        bool stocked=Stock(site);
        bool majority=Math.Abs(silk-iron)>2;
        int offeredA=GuildBid(a,stage),offeredD=GuildBid(d,stage);
        bool activeA=a!=null&&a.Id==V("silkPatron"),activeD=d!=null&&d.Id==V("ironPatron");
        string? issue=blocked?"Finish or cancel the open procurement.":arrears?"Resolve supplier arrears first.":
            site==null?"No district can receive this order.":officer==null?"Needs a clerk outside the represented households.":null;
        string? auction=issue??(!activeA||!activeD||CommonHouse(a!,d!)?"Seat two independent guild patrons.":
            offeredA==0||offeredD==0?"Each patron needs at least 2 personal gold.":null);
        string title=bids?$"Award by day {V("bidClose")} · Silk {V("silkBid")} / Iron {V("ironBid")} gold":
            work>0?$"{(work==1?"Cloth hall":"Ironworks")} · {timber} wood to {market?.Name??"lost district"} by day {V("closing")}":
            $"Next order · {timber} wood · {site?.Name??"no site"} · {V("deliveries")} delivered";
        b.Describe("Patrician tenders",$"Silk {silk} · Iron {iron} · {6-total} open seats\n{title}\n"+
            $"Authority {s.Legitimacy}   ·   Trust {s.Trust}   ·   {n.Leader?.Name??"Vacant"}");
        b.Badge("An open market",silk==3&&iron==3&&V("bidWins")>0&&!arrears);
        if(arrears)b.Warn("Suppliers have suspended tenders. Settle or audit the dominant bloc.");
        else if(majority)b.Warn("One guild controls procurement. Seat its rival or order a tender audit.");
        else if(blocked&&(clerk==null||market==null))b.Warn("The contract lacks an inspector or district. Replace the clerk or cancel the order.");

        void Open(int faction)
        {
            Set("marketTown",site!.Id);Set("clerk",officer!.Id);Set("timberQuote",timber);
            if(faction==0)
            {
                Set("bidClose",Day+2);
                a!.Wealth-=offeredA;d!.Wealth-=offeredD;
                Set("silkBid",offeredA);Set("ironBid",offeredD);
            }
            else{Set("contract",faction);Set("closing",Day+4);}
        }
        Decision("auction","Invite sealed bids",$"{a?.PersonalName??"Silk"} posts {offeredA} gold and {d?.PersonalName??"Iron"} posts {offeredD}. Choose within two days. Fulfilment earns the winner a vacant seat.",3,
            stocked&&V("bidWins")<3?12:0,()=>Open(0),auction);
        var challenger=!blocked&&(activeA||activeD)?Trials(n)
            .Where(c=>c.Id!=n.Leader?.Citizen&&(!activeA||!CommonHouse(c,a!))&&(!activeD||!CommonHouse(c,d!)))
            .OrderByDescending(c=>c.Wealth).ThenBy(c=>c.Id).FirstOrDefault():null;
        foreach(int faction in new[]{1,2})
        {
            bool cloth=faction==1;
            string house=cloth?"silk":"iron",rival=cloth?"iron":"silk",label=cloth?"Silk":"Iron";
            var patron=cloth?a:d;
            bool seated=cloth?activeA:activeD;
            int seats=V(house),other=V(rival);
            bool empty=seats>0&&!seated;
            Decision(house,empty?"Fill the "+label+" chair":"Award to "+label,
                $"{patron?.PersonalName??"A nominee"} represents {label}. "+(empty?"Keep the existing seats.":$"Add one seat and +3% {(cloth?"Trade":"Industry")}."),
                empty?0:6,empty?20:seats<other?10:7-seats,()=>{
                    Set(house+"Patron",patron!.Id);
                    if(!empty)s.Add(house,1);
                },blocked?"Resolve the current tender first.":patron==null?"No independent household available.":!empty&&total>=6?"No vacant seats.":null);
            string reward=cloth?"6 trust":"7 district loyalty";
            Decision(cloth?"cloth":"forge",cloth?"Tender a cloth hall":"Tender an ironworks",
                $"{officer?.PersonalName??"A clerk"} inspects {site?.Name??"the site"}. Supply {timber} wood within four days for {reward}. No private bond or seat.",
                3,stocked&&total>=2&&auction!=null&&V("deliveries")<2?5:0,()=>Open(faction),
                issue??(!seated?"Seat the guild patron first.":null));
            if(seated&&!blocked&&patron!=null)
            {
                // A rival can finance a larger offer. The chair changes hands,
                // but the guild's public seats are never created by a replacement.
                var claimant=challenger;
                if(claimant!=null&&claimant.Wealth>patron.Wealth)
                {
                    int gain=GuildBid(claimant,stage)-GuildBid(patron,stage);
                    Decision("challenge"+house,$"Hear the {label} challenge",
                        $"{claimant.PersonalName} ({claimant.Wealth:0.0} gold) replaces {patron.PersonalName}. Keep {seats} seats. Lose 3 trust and 4 happiness for the outgoing patron.",
                        1,gain>0&&GuildBid(patron,stage)==0&&V("bidWins")==0?8:0,()=>{
                            Set(house+"Patron",claimant.Id);RoyalMood(patron,-4);Trust(-3);s.Add("challenges",1);
                        });
                }
            }
            if(!bids)continue;
            int bond=V(house+"Bid"),diff=bond-V(rival+"Bid");
            bool prefer=diff>0||diff==0&&(seats<other||seats==other&&cloth);
            Decision("award"+house,$"Accept {label} · {bond} gold",
                $"Hearing closes day {V("bidClose")} · {market?.Name??"district lost"}. Refund the rival now. Deliver {timber} wood within four days for {reward}, {bond} public gold"+(total<6?" and one seat.":".")+
                (diff<0?" Passing over the higher bid costs 5 trust.":""),0,prefer?25:12,()=>{
                    ReleaseBid(n,rival);Set("bidClose",0);Set("contract",faction);Set("closing",Day+4);
                    s.Orders?.Queue.RemoveAll(q=>q.Id is "awardsilk" or "awardiron" or "cancelBid");
                    if(diff<0)Trust(-5);
                },!activeA||!activeD||CommonHouse(a!,d!)||market==null||Day>V("bidClose")?"Needs both original households, a district and an open hearing.":null);
        }
        bool bonded=V("silkBid")+V("ironBid")>0;
        bool eligible=work==1?activeA:activeD;
        bool certified=clerk!=null&&clerk.Id!=n.Leader?.Citizen&&(!activeA||!CommonHouse(clerk,a!))&&(!activeD||!CommonHouse(clerk,d!));
        Decision("deliver","Supply the winning bidder",work==0?
            $"Choose a contract first. The inspector needs {timber} wood within four days of the award.":
            $"Deliver {timber} wood to {market?.Name??"the district"} by day {V("closing")}. "+
            $"The clerk gains 2 happiness. {(work==1?"Trust +6.":"District loyalty +7.")}"+
            (bonded&&!bids?$" Pay {V("silkBid")+V("ironBid")} to the treasury"+(total<6?" and grant one seat.":"."):""),0,30,()=>{
                SpendNear(n.Id,Resource.Wood,timber,market!.Center);
                if(work==1)Trust(6);else MandateLoyalty(market,7);
                if(bonded)
                {
                    string house=work==1?"silk":"iron";
                    ReleaseBid(n,house,true);
                    if(total<6)s.Add(house,1);
                    s.Add("bidWins",1);
                }
                s.Add("deliveries",1);ClosePatrician(n);RoyalMood(clerk,2);
                RoyalHonour(n,clerk,work==1?"Certified the cloth hall.":"Certified the ironworks.");
            },work==0||Day>V("closing")?"No open award.":!certified?"Replace the missing or conflicted inspector.":
                bonded&&!eligible?"Winning patron unavailable.":!Stock(market)?"Needs the district and its local wood.":null);
        if(blocked)
        {
            if(!certified)Decision("replaceClerk","Appoint a new inspector",$"{officer?.PersonalName??"A clerk"} takes over. Keep the original deadline.",0,24,
                ()=>Set("clerk",officer!.Id),officer==null?"Needs an independent clerk.":null);
            Decision("cancelBid","Withdraw the tender","Return all bonds. The public filing fee is lost and trust falls by 3.",0,
                market==null||!certified&&officer==null||!Stock(market)&&work!=0&&Day>=V("closing")?22:0,()=>{ClosePatrician(n);Trust(-3);});
        }
        Decision("audit","Order a tender audit","Vacate two seats of the larger bloc and dismiss arrears.",2,majority?19:0,()=>{
            string house=silk>iron?"silk":"iron";
            s.Add(house,-2);if(V(house)==0)Set(house+"Patron",0);Set("arrears",0);
        },blocked?"Resolve the tender first.":silk==iron||Math.Max(silk,iron)<2?"Requires a larger bloc with two seats.":null);
        Decision("settle","Settle the suppliers","Clear the failed contract at the cost of six trust.",0,17,()=>{Set("arrears",0);Trust(-6);},!arrears?"No failed contract.":null);
    }
}
