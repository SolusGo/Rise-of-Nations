namespace Sovereign.Core;

// A standing offer to outside buyers. It can cover a lean payday, but cannot
// be used to accumulate money without workers or pay for an unlimited army.
public sealed record PaySale(int Day,float Wood,float Stone,float Gold)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float Food {get;init;}
}
public sealed record PaydayCollection(int Day,int Donors,float Gold,double Total);
public sealed partial class Simulation
{
    public const int PaySaleLimit=48;

    // A collection is a gift for today's civilian payroll. Never borrow from
    // tomorrow, take from soldiers, or turn an incomplete pledge into revenue.
    public string? SetPaydayCollection(int id,bool enabled)
    {
        if((uint)id>=State.Nations.Count || State.Nations[id].Computer)return "Choose your own treasury.";
        State.Nations[id].Money.AllowCollection=enabled;
        return null;
    }

    public const float PledgeLimit=2, SavingsFloor=15;
    private float Pledge(int nation,Citizen c)
    {
        if(c.Nation!=nation || !c.Adult || c.Unit!=null || c.Health<=0 || c.Hunger>=10 ||
            c.Happiness<55 || c.StrikeUntilDay>Day || c.Wealth<=SavingsFloor || c.Embarked!=0)return 0;
        // Less enthusiastic neighbours only contribute from deeper savings.
        if(c.Happiness<65)return Math.Clamp(c.Wealth-2*SavingsFloor,0,1);
        return Math.Min(PledgeLimit,c.Wealth-SavingsFloor);
    }

    // Run after shopping and commissions, before any wages. The last
    // worker's tax is returned only after the gross wage has been paid.
    private void CollectForPayday(Nation n,Citizen[] people,float coverage,float tax,List<Building>? sites=null)
    {
        var m=n.Money;
        if(!n.Computer && !m.AllowCollection || m.Collection?.Day==Day || n.Administration.Paused ||
            n.Exile!=null || n.AbsorbedBy!=null || n.SeatLostDay!=0 || n.MealCoverage<.99f ||
            coverage<.99f || n.Treasury>=Math.Max(20,people.Length*3))return;
        double spent=0,peak=0,civilian=0,offers=0;
        foreach(var person in people)
        {
            if(person.Unit is UnitKind unit)
                spent+=Rules.Units[unit].Upkeep*Policy(n.Id).Factor(NationEffect.Upkeep);
            else
            {
                offers+=Pledge(n.Id,person);
                if(person.Reserved || person.StrikeUntilDay>Day ||
                    person.Workplace==0 && person.WorkOrder!=WorkerOrder.Gather ||
                    person.Age+1f/CampaignDate.DaysPerYear>=Rules.RetirementAge)continue;
                float wage=WageDue(n,person);
                peak=Math.Max(peak,spent+wage);
                double net=(double)wage-wage*tax;
                spent+=net;
                civilian+=wage;
            }
        }
        double gap=Math.Max(peak,spent)-n.Treasury;
        if(gap<=.0001 || gap>civilian)return;
        if(gap>offers)
        {
            if(sites==null)return;
            if(n.Computer && !HasLocalInventories && HasAges && CurrentAge(n.Id)>6)
            {
                CloseSharedPayday(n,people,tax);
                return;
            }
            if(!SellPaydaySurplus(n,people,sites,gap,offers))return;
            gap=Math.Max(peak,spent)-n.Treasury;
            if(gap<=.0001)return;
        }
        // The service check is strict. Keep one ten-thousandth of a
        // gold piece for the final float conversion when upkeep comes last.
        if(spent>peak)gap=Math.Min(Math.Min(offers,civilian),gap+.0001);
        // Spread cost proportionally so roster order cannot select a
        // permanent set of donors. Credit only the exact gold removed.
        double amount=0;
        int donors=0;
        foreach(var person in people)
        {
            float offer=Pledge(n.Id,person);
            if(offer<=0)continue;
            float before=person.Wealth;
            person.Wealth-=Math.Min(offer,(float)(offer*Math.Max(0,gap-amount)/offers));
            offers-=offer;
            float given=before-person.Wealth;
            if(given<=0)continue;
            person.LastBudget=person.LastBudget with {Nation=n.Id,Contribution=given};
            amount+=given;
            donors++;
        }
        if(amount<=0)return;
        n.Store(Resource.Gold,(float)amount,float.PositiveInfinity);
        m.Collection=new(Day,donors,(float)amount,(m.Collection?.Total??0)+amount);
    }


    // After the early sales window a shared treasury can be less than a
    // wage short. A one-day withholding increase must fund the entire bill
    // without gifts. Only earlier workers' taxes can fund the next payment.
    private void CloseSharedPayday(Nation n,Citizen[] people,float tax)
    {
        var charter=Policy(n.Id).Government;
        if(n.Money.TradeTaxBase!=null || PolicyActive(n.Id,CivicPolicy.WageRelief) ||
            tax!=Math.Min(charter.StartingTax??Rules.BaseTax,charter.MaxTax))return;
        double available=n.Treasury,earned=0,extra=0;
        foreach(var c in people)
        {
            float due;
            if(c.Unit is UnitKind unit)due=Rules.Units[unit].Upkeep*Policy(n.Id).Factor(NationEffect.Upkeep);
            else
            {
                if(c.Reserved || c.StrikeUntilDay>Day || c.Workplace==0 && c.WorkOrder!=WorkerOrder.Gather ||
                    c.Age+1f/CampaignDate.DaysPerYear>=Rules.RetirementAge)continue;
                due=WageDue(n,c);
            }
            available-=due;
            if(available<0)
            {
                if(earned<=0)return;
                extra=Math.Max(extra,(.0001-available)/earned);
            }
            if(c.Unit==null){available+=due*tax;earned+=due;}
        }
        float rate=tax+(float)extra;
        if(rate<=tax || rate>Math.Min(.30f,charter.MaxTax))return;
        n.Money.TradeTaxBase=tax;
        n.Tax=rate;
    }

    // Shared granaries can sell a final lot to the capital's outside buyers.
    // Price is one gold per meal unit. Only accept an order that closes the
    // civilian shortfall today, after dinner, existing sales and pledges.
    private bool SellPaydaySurplus(Nation n,Citizen[] people,List<Building> sites,double gap,double offers)
    {
        if(!n.Computer || HasLocalInventories || !HasFood || !HasAges || CurrentAge(n.Id)>6 ||
            FoodPlan(n.Id) is not {Automation:true,PausedByPlayer:false} plan ||
            plan.Trade is FoodTrade.ExportBan or FoodTrade.Import)return false;
        var book=n.Money;
        var sale=book.LastPaySale;
        if(sale!=null && (sale.Day!=Day || sale.Food>0))return false;
        float room=PayrollLimit(n)-(sale?.Gold??0);
        float stock=n.Amount(Resource.Food);
        // Dinner has already been charged. Protect a week at full rations,
        // even on a rationing day. Production is still yesterday's figure.
        float reserve=Math.Max(Math.Max(FoodFloor(n.Id),LockedReserve(n.Id)),people.Length*Rules.Meal*7);
        foreach(var c in people)
            if(c.Supply is {Material:Resource.Food,Collected:false} order)reserve+=order.Quantity;
        // Round up to a tenth so the remaining pledge also covers rounding
        // at the final wage or upkeep payment.
        float quantity=(float)Math.Ceiling((gap-offers+.0001)*10)/10;
        if(quantity>room || stock-quantity<reserve || PayrollHall(n,sites)==null ||
            GetPantry(n.Id,0) is not {} pantry)return false;
        Reconcile(pantry);
        n.Spend(Resource.Food,quantity);
        Reconcile(pantry);
        plan.Exports+=quantity;
        float gold=n.Store(Resource.Gold,quantity,float.PositiveInfinity);
        // The ordinary market account has already closed for this day.
        book.LastMarketIncome+=gold;
        book.LastPaySale=new(Day,sale?.Wood??0,sale?.Stone??0,(sale?.Gold??0)+gold){Food=quantity};
        return true;
    }

    public int PayrollLimit(Nation n) => HasAges && CurrentAge(n.Id)<=6
        ? n.Computer ? PaySaleLimit : Math.Clamp(n.Money.PaySaleLimit,0,PaySaleLimit) : 0;

    public string? SetPayrollLimit(int id,int limit)
    {
        if((uint)id>=State.Nations.Count || State.Nations[id].Computer || !HasAges ||
           CurrentAge(id)>6 || limit is <0 or >PaySaleLimit)
            return "Choose a daily sales limit from 0 to 48 in Ages 1–6.";
        State.Nations[id].Money.PaySaleLimit=limit;
        return null;
    }

    public static int PayrollStockFloor(Nation n,Resource kind) =>
        Math.Max(n.Seat.Orders?.MaterialReserve??0,kind==Resource.Wood?100:70);

    // Scheduled buyers and standard lots cut the handling loss on this
    // small emergency consignment. Check knowledge, including custom starts.
    public static (float Timber,float Rock,string Method) PayPrices(Nation n)
    {
        var known=n.Research.Completed;
        if(known.Contains("coinage"))return (.90f,1.10f,"Coinage");
        if(known.Contains("weighed-trade"))return (.80f,1f,"Weighed trade");
        if(known.Contains("market-days"))return (.64f,.80f,"Market days");
        if(known.Contains("barter"))return (.48f,.60f,"Barter");
        return (.40f,.50f,"Local exchange");
    }

    private static void ValidatePaySales(MonetaryAccount book,int day)
    {
        if(book.Collection is {} gifts && (gifts.Day<1 || gifts.Day>day || gifts.Donors<1 ||
            !double.IsFinite(gifts.Total) || !float.IsFinite(gifts.Gold) || gifts.Gold<=0 ||
            gifts.Gold>gifts.Donors*PledgeLimit+.001f || gifts.Total+.0001<gifts.Gold))
            throw new InvalidDataException("Invalid payday collection.");
        if(book.PaySaleLimit is <0 or >PaySaleLimit || book.TradeTaxBase is float rate && (!float.IsFinite(rate) || rate is <0 or >.30f) ||
            book.LastPaySale is {} sale && (sale.Day<1 || sale.Day>day || sale.Gold<=0 ||
            sale.Gold>PaySaleLimit+.001f || sale.Wood<0 || sale.Stone<0 || sale.Food<0 ||
            !float.IsFinite(sale.Gold+sale.Wood+sale.Stone+sale.Food) ||
            sale.Gold+.001f<sale.Wood*.4f+sale.Stone*.5f+sale.Food || sale.Gold>sale.Wood*.9f+sale.Stone*1.1f+sale.Food+.001f))
            throw new InvalidDataException("Invalid payroll sale or limit.");
    }

    // Only draw from reachable depots after freight and building claims.
    // Leave railway platforms, workshops, port cargo and distant stock alone.
    private float CollectPayGoods(Nation n,Building hall,HashSet<(int,Resource)>? promised,Resource kind,float request)
    {
        float floor=PayrollStockFloor(n,kind);
        request=Math.Min(request,n.Amount(kind)-floor);
        if(request<.01f)return 0;
        if(!HasLocalInventories)
        {
            n.Spend(kind,request);
            return request;
        }
        float free=0;
        var stores=new List<(Building Depot,float Available)>();
        foreach(var store in StoresNear(n.Id,kind,BuildingEntrance(hall),LocalReach))
        {
            if(!store.Complete || store.Health<=0 || store.Design?.Paused==true ||
                store.Kind is not (BuildingKind.TownHall or BuildingKind.LumberCamp or BuildingKind.Quarry or BuildingKind.Warehouse) ||
                promised?.Contains((store.Id,kind))==true)continue;
            float stock=FactoryStock(store,kind);
            if(stock<=0)continue;
            free+=stock;
            stores.Add((store,stock));
            if(free>=floor+request)break;
        }
        float left=Math.Min(request,free-floor);
        if(left<.01f)return 0;
        float collected=0;
        foreach(var (depot,stock) in stores)
        {
            float take=Math.Min(stock,left);
            depot.Inventory![(int)kind]-=take;
            collected+=take;
            left-=take;
            if(left<=0)break;
        }
        n.Spend(kind,collected);
        return collected;
    }

    private Building? PayrollHall(Nation n,List<Building> sites)
    {
        Building? hall=null;
        foreach(var b in sites)
            if(b.Nation==n.Id && b.Kind==BuildingKind.TownHall && b.Complete && b.Health>0 &&
               b.Design?.Paused!=true && b.Position.DistanceTo(n.Capital)<10){hall=b;break;}
        if(hall==null || SettlementOf(hall) is {} town && (town.Nation!=n.Id || town.AbandonedDay!=null ||
            town.OccupyingNation!=null || UnderSiege(town)))return null;
        return hall;
    }

    private readonly record struct WageEstimate(double Gross,double Net,float Margin);
    private WageEstimate EstimateWages(Nation n,Citizen[] people)
    {
        // The current payroll is more reliable than yesterday's when a new
        // crew opens. Tax goes straight back into the treasury per worker.
        double wages=0,service=0;
        float margin=0;
        foreach(var p in people)
        {
            if(p.Unit is UnitKind unit)service+=Rules.Units[unit].Upkeep;
            else if((p.Workplace!=0 || p.WorkOrder==WorkerOrder.Gather) && !p.Reserved && p.StrikeUntilDay<=Day)
            {
                float wage=WageDue(n,p);
                wages+=wage;
                margin=Math.Max(margin,wage);
            }
        }
        double due=wages*(1-EffectiveWageTax(n.Id))+service*Policy(n.Id).Factor(NationEffect.Upkeep);
        return new(wages,due,margin);
    }

    private void CoverEarlyPayday(Nation n,Citizen[] people,List<Building> sites)
    {
        WageEstimate? estimate=null;
        CoverEarlyPayday(n,people,sites,ref estimate);
    }

    private void CoverEarlyPayday(Nation n,Citizen[] people,List<Building> sites,ref WageEstimate? estimate)
    {
        var book=n.Money;
        if(book.LastPaySale?.Day==Day)return;
        book.LastPaySale=null;
        int limit=PayrollLimit(n);
        if(limit==0 || n.Administration.Paused || n.AbsorbedBy!=null || n.SeatLostDay>0 || n.Exile!=null ||
            n.Treasury>=book.MarketReserve || (n.Amount(Resource.Wood)-PayrollStockFloor(n,Resource.Wood)<.01f &&
            n.Amount(Resource.Stone)-PayrollStockFloor(n,Resource.Stone)<.01f))return;
        var hall=PayrollHall(n,sites);
        if(hall==null)return;

        var bill=estimate??=EstimateWages(n,people);
        if(bill.Gross<=0)return;
        double due=bill.Net;
        float margin=bill.Margin;
        double target=Math.Min(book.MarketReserve,1.5*due+margin);
        float budget=(float)Math.Min(limit,target-n.Treasury);
        if(budget<.02f)return;
        HashSet<(int,Resource)>? promised=null;
        if(HasLocalInventories)
            foreach(var p in people)
            {
                if(p.Freight is not {} order)continue;
                (promised??=[]).Add((order.Origin,order.Material));
                if(order.Stops is {} stops)
                    foreach(var stop in stops)promised.Add((stop.Origin,stop.Material));
            }
        // Keep both production chains viable. Take the larger surplus first.
        var (timber,rock,_)=PayPrices(n);
        float wood=0,stone=0;
        if(n.Amount(Resource.Stone)-PayrollStockFloor(n,Resource.Stone)>n.Amount(Resource.Wood)-PayrollStockFloor(n,Resource.Wood))
        {
            stone=CollectPayGoods(n,hall,promised,Resource.Stone,budget/rock);
            wood=CollectPayGoods(n,hall,promised,Resource.Wood,(budget-stone*rock)/timber);
        }
        else
        {
            wood=CollectPayGoods(n,hall,promised,Resource.Wood,budget/timber);
            stone=CollectPayGoods(n,hall,promised,Resource.Stone,(budget-wood*timber)/rock);
        }
        if(wood+stone<=0)return;
        float gold=n.Store(Resource.Gold,wood*timber+stone*rock,float.PositiveInfinity);
        book.MarketIncomeToday+=gold;
        book.LastPaySale=new(Day,wood,stone,gold);
    }
}
