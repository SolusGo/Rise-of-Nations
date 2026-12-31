namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CheckResidentNotes(Balance rules)
    {
        static void Need(bool ok,string detail)
        {
            if(!ok)throw new InvalidOperationException("Payroll notes · "+detail);
        }
        foreach(bool local in new[]{true,false})
        {
            var game=New(rules,42,world:new WorldSettings(Nations:1,LocalStores:local,Ages:new AgesSettings(4)));
            var n=game.State.Nations[0];
            var people=game.State.Citizens.Values.Where(c=>c.Nation==0 && c.Health>0).ToArray();
            var first=people.First(c=>c.Adult && c.Unit==null);
            foreach(var c in people)c.Wealth=15;
            first.Wealth=19;first.Happiness=80;first.Hunger=0;
            n.SetTreasury(0);n.Seat.Trust=60;n.MealCoverage=1;
            void Review(double gross=30)
            {
                WageEstimate? cost=new(gross,gross,.9f);
                game.ReviewPaydayNotes(n,people,ref cost);
            }
            Review();
            Need(n.Money.Notes==null && first.Wealth==19,"No issue without consent.");
            n.Research.Completed.Add("barter");
            n.Research.Completed.Add("market-days");
            Need(game.SetPaydayNotes(0,true)==null && n.Treasury==0,"Enabling should not move cash.");
            n.Administration.Paused=true;Review();n.Administration.Paused=false;
            n.MealCoverage=.97f;Review();n.MealCoverage=1;
            n.Seat.Trust=39;Review();n.Seat.Trust=60;
            first.Hunger=20;Review();first.Hunger=0;
            Review(0);
            Need(n.Money.Notes==null && n.Treasury==0,"Issued against weak support or no wages.");
            Review();Review();
            var notes=n.Money.Notes!;
            Need(notes is {Borrowed:4,Principal:4,Issued:4} && n.Treasury==4 && first.Wealth==15,
                "Issue duplicated, cap broken or savings created.");
            string before=game.Save();
            var replay=Load(rules,before);
            var debtor=replay.State.Nations[0];var creditor=replay.State.Citizens[first.Id];
            WageEstimate? bill=new(30,30,.9f);
            replay.ReviewPaydayNotes(debtor,people,ref bill);
            Need(debtor.Money.AllowNotes && debtor.Money.Notes?.Principal==4 && debtor.Treasury==4 && creditor.Wealth==15,
                "Issue repeated across reload.");
            Need(game.SetPaydayNotes(0,false)==null,"Could not stop borrowing.");
            notes.LastReview=0;
            n.SetTreasury(84);
            Review();
            Need(notes.Principal==2 && notes.Redeemed==2 && Math.Abs(n.Treasury-81.9)<.001 &&
                Math.Abs(first.Wealth-17.1)<.001,"Partial repayment crossed the reserve or lost the premium.");
            notes.LastReview=0;
            n.SetTreasury(100);Review();Review();
            Need(notes.Principal==0 && notes.Repaid==4 && Math.Abs(first.Wealth-19.2)<.001 &&
                Math.Abs(n.Treasury-97.9)<.001,"Unpaid or repeated premium after closing.");
            notes.Holdings[first.Id]=1;
            try{Load(rules,game.Save());throw new InvalidOperationException("Invalid balance accepted.");}
            catch(InvalidDataException){}
        }
        Console.WriteLine("Payroll notes · consent, real savings, lending limits, partial redemption, premium, reload and invalid accounts.");
    }

    private static void CheckPaydayCollection(Balance rules)
    {
        static void Need(bool ok,string why)
        {
            if(!ok)throw new InvalidOperationException("Payday collection · "+why);
        }
        foreach(bool local in new[]{false,true})
        {
            var sim=New(rules,42,world:new WorldSettings(Nations:1,LocalStores:local));
            var n=sim.State.Nations[0];
            var pair=sim.State.Citizens.Values.Where(c=>c.Nation==0 && c.Adult && c.Unit==null && !c.Reserved &&
                c.Age<rules.RetirementAge-1).Take(2).ToArray();
            foreach(var c in pair)
            {
                c.WorkOrder=WorkerOrder.Gather;c.Happiness=80;c.Hunger=0;c.Wealth=16;
            }
            var a=pair[0];var b=pair[1];
            double due=sim.WageDue(n,a)*.9+sim.WageDue(n,b);
            n.SetTreasury(due-.6);n.MealCoverage=1;n.Money.BudgetDay=sim.Day;
            double initial=n.Treasury;
            void Review(float meals=1)=>sim.CollectForPayday(n,pair,meals,.1f);
            Review();
            Need(n.Money.Collection==null && n.Treasury==initial && sim.SetPaydayCollection(-1,true)!=null &&
                sim.SetPaydayCollection(0,true)==null,"Permission or invalid nation.");
            a.Wealth=15.2f;b.Happiness=60;Review();
            b.Happiness=80;b.Hunger=16;Review();
            a.Wealth=16;b.Hunger=0;n.Administration.Paused=true;Review();n.Administration.Paused=false;
            Review(.95f);n.MealCoverage=.9f;Review();n.MealCoverage=1;
            Need(n.Money.Collection==null && n.Treasury==initial && a.Wealth==16 && b.Wealth==16,
                "Partial support, hunger or suspension caused a charge.");
            b.Happiness=60;b.Wealth=40;
            Need(sim.Pledge(0,b)==1,"Small pledge cap.");
            b.Wealth=30;Need(sim.Pledge(0,b)==0,"Small pledge breached reserve.");
            b.Happiness=54;b.Wealth=40;Need(sim.Pledge(0,b)==0,"Discontent resident charged.");
            b.Happiness=80;a.Wealth=19;b.Wealth=16;
            Need(sim.Pledge(0,a)==PledgeLimit && sim.Pledge(0,b)==1,"Savings limits.");
            Review();Review();
            var receipt=n.Money.Collection!;
            Need(receipt is {Donors:2} && Math.Abs(receipt.Gold-.6)<.0001 && Math.Abs(a.Wealth-18.6)<.0001 &&
                Math.Abs(b.Wealth-15.8)<.0001 && Math.Abs(receipt.Total-receipt.Gold)<.0001 &&
                Math.Abs(n.Treasury-due)<.0001 && Math.Abs(n.Treasury+a.Wealth+b.Wealth-initial-35)<.0001 &&
                n.Money.Notes==null && n.Money.MarketIncomeToday==0,"Donation, proportional shares or conservation.");
            Need(Math.Abs(sim.InspectHouseholds(0,0).Sum(h=>h.Contribution)-receipt.Gold)<.0001,"Household record.");
            var copy=Load(rules,sim.Save());var after=copy.State.Nations[0];
            after.SetTreasury(initial);
            copy.CollectForPayday(after,[copy.State.Citizens[a.Id],copy.State.Citizens[b.Id]],1,.1f);
            Need(after.Money.AllowCollection && after.Money.Collection==receipt && after.Treasury==initial &&
                Math.Abs(copy.State.Citizens[a.Id].LastBudget.Contribution-.4)<.0001 &&
                copy.SetPaydayCollection(0,false)==null && !after.Money.AllowCollection,"Restored account or duplicate payment.");
            n.Money.Collection=receipt with {Total=0};
            try{Load(rules,sim.Save());throw new InvalidOperationException("Invalid contribution accepted.");}
            catch(InvalidDataException){}
        }
        Console.WriteLine("Payday collection · consent, savings, eligibility, household records, conservation and reload.");
    }

    private static void CheckSurplusSale(Balance rules)
    {
        var sim=New(rules,42,world:new WorldSettings(Nations:1,Ages:new(),Food:new()));
        var n=sim.State.Nations[0];
        var people=sim.State.Citizens.Values.Where(p=>p.Nation==0).ToArray();
        var sites=sim.State.Buildings.Values.Where(b=>b.Nation==0).ToList();
        foreach(var p in people)
        {
            p.Wealth=15;
            if(p.Adult && p.Unit==null)p.WorkOrder=WorkerOrder.Gather;
        }
        var plan=sim.FoodPlan(0);
        n.SetTreasury(0);n.MealCoverage=1;n.Money.BudgetDay=sim.Day;
        n.Money.AllowCollection=true;
        n.Stock[(int)Resource.Food]=100;
        var pantry=sim.GetPantry(0,0)!;
        sim.Reconcile(pantry);
        void Close()=>sim.CollectForPayday(n,people,1,.1f,sites);
        void Block()
        {
            Close();
            if(n.Treasury!=0 || n.Amount(Resource.Food)!=100 || n.Money.Collection!=null || plan.Exports!=0)
                throw new InvalidOperationException("Unapproved sale of provisions.");
        }
        Block();
        n.Computer=true;
        plan.Trade=FoodTrade.ExportBan;Block();
        plan.Trade=FoodTrade.Protect;plan.ReserveDays=100;Block();
        plan.Trade=FoodTrade.Surplus;plan.PausedByPlayer=true;Block();
        plan.PausedByPlayer=false;
        n.Money.LastPaySale=new(sim.Day,120,0,PaySaleLimit);Block();
        n.Money.LastPaySale=null;
        Close();Close();
        if(n.Money.LastPaySale is not {Food:>0} sale || sale.Gold!=sale.Food ||
            n.Treasury!=sale.Gold || n.Money.LastMarketIncome!=sale.Gold ||
            Math.Abs(n.Amount(Resource.Food)+sale.Food-100)>.001f || Math.Abs(pantry.Edible-n.Amount(Resource.Food))>.001f ||
            plan.Exports!=sale.Food || Load(rules,sim.Save()).State.Nations[0].Money.LastPaySale!=sale)
            throw new InvalidOperationException("Provisions or sale receipt did not balance.");
        n.Money.LastPaySale=sale with {Food=sale.Gold+1};
        try{Load(rules,sim.Save());throw new InvalidOperationException("Accepted an invalid food receipt.");}
        catch(InvalidDataException){}
    }

    private static void CheckSharedWithholding(Balance rules)
    {
        var sim=New(rules,42,world:new WorldSettings(Nations:1,Ages:new AgesSettings(14),Food:new()));
        var n=sim.State.Nations[0];
        var workers=sim.State.Citizens.Values.Where(p=>p.Nation==0 && p.Adult && p.Unit==null && !p.Reserved &&
            p.Age<rules.RetirementAge-1).Take(3).ToArray();
        foreach(var p in workers){p.WorkOrder=WorkerOrder.Gather;p.Wealth=0;}
        var sites=sim.State.Buildings.Values.Where(b=>b.Nation==0).ToList();
        n.Computer=true;n.MealCoverage=1;
        float tax=sim.EffectiveWageTax(0);
        void Close()=>sim.CollectForPayday(n,workers,1,tax,sites);
        n.SetTreasury(0);Close();
        if(n.Tax!=tax || n.Money.TradeTaxBase!=null)
            throw new InvalidOperationException("Unfunded first wage raised the tax.");
        double earlier=workers.SkipLast(1).Sum(p=>(double)sim.WageDue(n,p));
        n.SetTreasury(earlier*(1-tax)+sim.WageDue(n,workers[^1])-.025);
        double cash=n.Treasury;
        n.Administration.Paused=true;Close();n.Administration.Paused=false;
        if(n.Tax!=tax)throw new InvalidOperationException("Paused withholding.");
        Close();
        if(n.Money.TradeTaxBase!=tax || n.Tax<=tax || n.Tax>.30f || cash!=n.Treasury ||
           Math.Abs((n.Tax-tax)*earlier-.025)>.001 || n.Money.LastPaySale!=null || n.Money.Collection!=null)
            throw new InvalidOperationException("Withholding exceeded the final wage gap or created cash.");
        sim.ReviewPayrollRate(n);
        if(n.Tax!=tax || n.Money.TradeTaxBase!=null)throw new InvalidOperationException("Temporary rate did not lapse.");
    }

    internal static void CheckPayrollRules(Balance rules)
    {
        CheckSurplusSale(rules);
        CheckSharedWithholding(rules);
        CheckResidentNotes(rules);
        CheckPaydayCollection(rules);
        static void Need(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        static bool Equal(double a,double b)=>Math.Abs(a-b)<.001;
        foreach(bool local in new[]{false,true})
        foreach(bool money in new[]{false,true})
        {
            var game=New(rules,42,world:new WorldSettings(Nations:1,LocalStores:local,MonetaryEconomy:money,Ages:new()));
            var n=game.State.Nations[0];
            var people=game.State.Citizens.Values.Where(c=>c.Nation==0 && c.Health>0).ToArray();
            var sites=game.State.Buildings.Values.Where(b=>b.Nation==0).ToList();
            var hall=sites.First(b=>b.Kind==BuildingKind.TownHall);
            n.Money.MarketReserve=600;
            n.SetTreasury(0);
            n.Money.LastPayroll=7;
            n.Money.LastTax=1;
            string before=game.Save();
            Need(game.NationalBulletins().Any(i=>i.Route==BulletinRoute.Payroll) && before==game.Save(),"Unsafe payroll forecast.");
            Need(game.PayrollLimit(n)==0 && game.SetPayrollLimit(0,-1)!=null && game.SetPayrollLimit(0,49)!=null &&
                game.SetPayrollLimit(1,8)!=null && game.SetPayrollLimit(0,8)==null,"Sales opt-in and bounds.");
            Need(!game.NationalBulletins().Any(i=>i.Route==BulletinRoute.Payroll),"Stale payroll recommendation.");
            var saved=Load(rules,game.Save());
            n.Money.PaySaleLimit=49;
            try{Load(rules,game.Save());throw new InvalidOperationException("Accepted invalid daily sales limit.");}
            catch(InvalidDataException){}
            n.Money.PaySaleLimit=8;
            Need(saved.PayrollLimit(saved.State.Nations[0])==8,"Lost human sales cap.");
            void Close()=>game.CoverEarlyPayday(n,people,sites);
            void Block(string reason)
            {
                Close();
                Need(n.Money.LastPaySale==null && n.Treasury==0,reason);
            }
            foreach(var c in people){c.WorkOrder=WorkerOrder.Automatic;c.Workplace=0;}
            Block("No wage earners.");
            foreach(var c in people.Where(c=>c.Adult && c.Unit==null))c.WorkOrder=WorkerOrder.Gather;
            n.Administration.Paused=true;
            Block("Administration pause.");
            n.Administration.Paused=false;
            n.SeatLostDay=1;
            Block("Occupied capital.");
            n.SeatLostDay=0;
            float hp=hall.Health;
            hall.Health=0;
            Block("Destroyed capital.");
            hall.Health=hp;
            n.Seat.Orders=new(){MaterialReserve=500};
            Block("Material floor.");
            n.Seat.Orders=null;
            game.SetPayrollLimit(0,0);
            Block("Human cancellation.");
            game.SetPayrollLimit(0,2);
            n.SetTreasury(200);
            Close();
            Need(n.Treasury==200 && n.Money.LastPaySale==null,"Sale without need.");
            n.SetTreasury(0);
            if(local)
            {
                foreach(var store in sites.Where(b=>b.Inventory!=null))
                    foreach(var k in new[]{Resource.Wood,Resource.Stone})store.Inventory![(int)k]=0;
                foreach(var k in new[]{Resource.Wood,Resource.Stone})
                {
                    n.LegacyReserve[(int)k]=0;
                    hall.Inventory![(int)k]=n.Stock[(int)k]=k==Resource.Wood?110:70;
                }
                people[0].Freight=new(){Origin=hall.Id,Material=Resource.Wood};
                Block("Active freight order.");
                people[0].Freight=new(){Stops=[new(hall.Id,0,Resource.Wood,0,10)]};
                Block("Later freight stop.");
                people[0].Freight=null;
                people[0].Supply=new(){Source=hall.Id,Material=Resource.Wood,Quantity=10};
                Block("Promised construction pickup.");
                people[0].Supply=null;
            }
            var wood=n.Amount(Resource.Wood);
            var stone=n.Amount(Resource.Stone);
            float food=n.Amount(Resource.Food);
            var supply=n.Money.MoneySupply;
            Close();
            var sale=n.Money.LastPaySale??throw new InvalidOperationException($"Expected sale, local {local}, currency {money}.");
            var price=PayPrices(n);
            Need(sale.Gold<=2.001 && sale.Gold>0 && Equal(sale.Gold,sale.Wood*price.Timber+sale.Stone*price.Rock) &&
                Equal(sale.Gold,n.Treasury) && Equal(n.Money.MarketIncomeToday,sale.Gold) && Equal(n.Money.MoneySupply,supply) &&
                Equal(wood-n.Amount(Resource.Wood),sale.Wood) && Equal(stone-n.Amount(Resource.Stone),sale.Stone) &&
                Equal(n.Amount(Resource.Food),food) && (!local || Equal(game.LocalStock(hall,Resource.Wood),n.Amount(Resource.Wood))),
                "Ledger, stock or sales cap mismatch.");
            Close();
            Need(Equal(n.Treasury,sale.Gold) && n.Money.LastPaySale==sale,"Duplicate sale at same daily close.");
            foreach(var tech in new[]{"barter","market-days","weighed-trade","coinage"})
            {
                n.Research.Completed.Add(tech);
                var next=PayPrices(n);
                Need(next.Timber>price.Timber && next.Rock>price.Rock,"No price progression at "+tech);
                price=next;
            }

            // Use an untouched world for the real tick, monetary ledger and
            // reload path. The controlled refusals above never advance a day.
            var play=New(rules,42,world:new WorldSettings(Nations:1,LocalStores:local,MonetaryEconomy:money,Ages:new()));
            var owner=play.State.Nations[0];
            owner.SetTreasury(0);
            play.SetPayrollLimit(0,24);
            var source=play.Terrain.Deposits[0].Position;
            var crew=play.State.Citizens.Values.Where(c=>play.CanOrder(c,0)).Take(3).Select(c=>c.Id).ToArray();
            Need(crew.Length==3 && play.OrderWorkers(0,crew,source,play.GatherAt(source,0))==3,"No collection crew.");
            for(int i=0;i<rules.SecondsPerDay*rules.TickRate;i++)play.Advance();
            var receipt=owner.Money.LastPaySale;
            Need(receipt!=null && owner.Money.LastPayroll>0 && play.InspectTreasury(0,0) is {} statement &&
                Equal(receipt.Gold,statement.OutsideSales) && owner.MissedPay==null,
                $"First real payday failed · local {local} · money {money} · sale {receipt} · paid {owner.Money.LastPayroll}.");
            play=Load(rules,play.Save());
            Need(play.State.Nations[0].Money.LastPaySale==receipt && play.PayrollLimit(play.State.Nations[0])==24,"Lost daily receipt.");
            Console.WriteLine($"Paid from surplus · local stores {local} · currency {money} · {receipt!.Gold:0.00} gold.");
        }
        foreach(int age in new[]{0,7,16})
        {
            var outside=New(rules,42,world:new WorldSettings(Nations:1,Ages:age==0?null:new(age)));
            Need(outside.SetPayrollLimit(0,8)!=null && outside.PayrollLimit(outside.State.Nations[0])==0,"Unavailable age accepted.");
        }
    }
}
