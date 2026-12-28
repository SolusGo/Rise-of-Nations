using Sovereign.Core;

internal static class FoodTradeChecks
{
    public static void Run(Balance rules)
    {
        // Keep wages, meals and nightly spoilage outside the accounting window.
        float normalDay = rules.SecondsPerDay;
        try
        {
            rules.SecondsPerDay = 180;
            foreach (bool local in new[] { false, true })
            {
                foreach (bool aid in new[] { false, true })
                    CheckDelivery(rules, local, aid);
                CheckImport(rules,local);
            }
        }
        finally { rules.SecondsPerDay = normalDay; }
    }

    private static void CheckImport(Balance rules,bool local)
    {
        var sim=Simulation.New(rules,42,world:new WorldSettings(Nations:2,LocalStores:local,Diplomacy:true,
            Seasons:true,Food:new FoodSettings {Automatic=false}));
        if(local)
        {
            int id=sim.State.NextId++;
            sim.State.Treaties[id]=new Treaty{Id=id,Kind=TreatyKind.FreightAccess,Proposer=0,Receiver=1,Expires=90};
        }
        string before=sim.Save();
        var spring=sim.FoodQuote(1,0,FoodKind.Nuts,4);
        if(!spring.Contains("Spring")||before!=sim.Save())throw new Exception("Missing or impure quote "+spring);
        var samples=new List<float>();
        foreach(int season in new[]{2,3})
        {
            var test=Simulation.Load(rules,before);
            test.State.Tick=(long)(season*6*rules.SecondsPerDay*rules.TickRate);
            if(!test.SendFood(1,0,FoodKind.Nuts,4).StartsWith("Carrier dispatched"))throw new Exception("Seasonal sale unavailable");
            samples.Add(test.State.Citizens.Values.Single(c=>c.Freight?.Contract!=null).Freight!.Contract!.Price);
        }
        if(samples[0]>=samples[1])throw new Exception("Winter and harvest price spread missing");
        // A poor buyer can afford one or two units, never a full eight.
        sim.State.Nations[0].Stock[(int)Resource.Gold]=4;
        string result=sim.RequestFoodImport(0);
        var purchase=sim.State.Citizens.Values.FirstOrDefault(c=>c.Freight?.Contract!=null)?.Freight?.Contract;
        if(!result.StartsWith("Carrier dispatched")||purchase==null||purchase.Quantity>=8||
            purchase.Price*purchase.Quantity>4||!sim.RequestFoodImport(0).Contains("already"))
            throw new Exception("Emergency import fallback failed "+result);
        Console.WriteLine($"Read-only quote, harvest and winter prices, affordable emergency loads passed. Local {local}");
    }

    private static void CheckDelivery(Balance rules, bool local, bool aid)
    {
        string mode = $"{(local ? "local" : "national")} {(aid ? "aid" : "sale")}";
        void Require(bool result, string error)
        {
            if (!result) throw new InvalidOperationException($"Food {mode} · {error}");
        }
        var game = Simulation.New(rules, 42, world: new WorldSettings(Nations:2, LocalStores:local,
            Diplomacy:true, Food:new FoodSettings { Automatic=false }));
        var seller = game.State.Nations[0];
        var buyer = game.State.Nations[1];
        buyer.Computer = false;
        game.FoodPlan(1).Automation = false;
        var kind = aid ? FoodKind.Cheese : FoodKind.Wheat;
        int source = game.FoodStoreNear(0,seller.Capital), target = game.FoodStoreNear(1,buyer.Capital);
        Require(game.PutFood(0,source,kind,6,.65f) == 6,"stocking source");
        game.FoodPlan(0).Trade = FoodTrade.Free;
        if (local)
        {
            Require(game.SendFood(0,1,kind,4,aid).Contains("freight passage"),"ignored closed borders");
            int id = game.State.NextId++;
            game.State.Treaties[id] = new Treaty { Id=id, Kind=TreatyKind.FreightAccess, Proposer=1,
                Receiver=0, Since=game.Day, Expires=game.Day+90 };
        }
        game.FoodPlan(0).Trade = FoodTrade.ExportBan;
        Require(game.SendFood(0,1,kind,4,aid).Contains("policy"),"ignored export ban");
        game.FoodPlan(0).Trade = FoodTrade.Free;
        Require(game.SendFood(0,1,kind,16,aid).Contains("at most"),"overweight load silently truncated");
        float goldFrom = seller.Amount(Resource.Gold), goldTo = buyer.Amount(Resource.Gold);
        float foodFrom = seller.Amount(Resource.Food), foodTo = buyer.Amount(Resource.Food);
        string result = game.SendFood(0,1,kind,4,aid);
        Require(result.StartsWith("Carrier dispatched"),result);
        Require(game.SendFood(0,1,kind,1,aid).Contains("already"),"duplicate order");
        var worker = game.State.Citizens.Values.Single(c => c.Freight?.Contract != null);
        float value = 4 * worker.Freight!.Contract!.Price;
        Require(aid ? value==0 : value>0,"wrong price");
        Require(game.FoodStock(0,source,kind)==6,"dispatch removed food before pickup");
        for (int i=0; i<rules.TickRate*25 && worker.Freight is { Loaded:false }; i++) game.Advance();
        Require(worker.Freight is { Loaded:true } && worker.Cargo==4 && game.FoodStock(0,source,kind)==2,
            "carrier did not collect the typed load");
        Require(game.FoodStock(1,target,kind)==0 && seller.Amount(Resource.Gold)==goldFrom &&
            buyer.Amount(Resource.Gold)==goldTo,"payment or goods arrived early");
        string loaded = game.Save();
        if (local)
        {
            var interrupted = Simulation.Load(rules,loaded);
            interrupted.State.Treaties.Values.Single(t=>t.Kind==TreatyKind.FreightAccess).Ended=interrupted.Day;
            var courier = interrupted.State.Citizens[worker.Id];
            for (int i=0; i<rules.TickRate*20 && courier.Cargo>0; i++) interrupted.Advance();
            Require(courier.Freight==null && courier.Cargo==0 &&
                interrupted.FoodStock(0,source,kind)==6 && interrupted.FoodStock(1,target,kind)==0 &&
                interrupted.State.Nations[0].Amount(Resource.Gold)==goldFrom &&
                interrupted.State.Nations[1].Amount(Resource.Gold)==goldTo,"revoked passage failed to return cargo");
        }
        if(aid)
        {
            var perished=Simulation.Load(rules,loaded);
            var carrier=perished.State.Citizens[worker.Id];
            carrier.CargoLots!.Single().Freshness=.001f;
            perished.State.Tick=(long)(rules.SecondsPerDay*rules.TickRate)-1;
            for(int i=0;i<3;i++)perished.Advance();
            Require(carrier.Cargo==0 && carrier.CargoLots==null && carrier.Freight==null &&
                perished.FoodPlan(0).Waste>=4 && perished.FoodStock(1,target,kind)==0,"expired cargo still deliverable");
        }
        var resumed = Simulation.Load(rules,loaded);
        foreach (var sim in new[] { game,resumed })
        {
            var porter = sim.State.Citizens[worker.Id];
            for (int i=0; i<rules.TickRate*130 && porter.Freight!=null; i++) sim.Advance();
            Require(porter.Freight==null && porter.Cargo==0 && porter.CargoLots==null &&
                sim.FoodPlan(0).Exports==4 && sim.FoodPlan(1).Imports==4,"shipment incomplete");
            Require(sim.FoodStock(1,target,kind)==4 && sim.FoodStock(0,source,kind)==2 &&
                sim.FoodFreshness(1,target,kind)==.65f,"wrong commodity, freshness or quantity");
            Require(sim.Food.Stores.Values.Where(s=>s.Nation==1).SelectMany(s=>s.Lots)
                .Single(l=>l.Kind==kind).Origin==0,"origin lost in transit");
            float meals = FoodCatalog.Get(kind).Edible ? 4 : 0;
            Require(Math.Abs(sim.State.Nations[0].Amount(Resource.Food)-foodFrom+meals)<.001f &&
                Math.Abs(sim.State.Nations[1].Amount(Resource.Food)-foodTo-meals)<.001f,"meal accounting");
            Require(Math.Abs(sim.State.Nations[0].Amount(Resource.Gold)-goldFrom-value)<.001f &&
                Math.Abs(sim.State.Nations[1].Amount(Resource.Gold)-goldTo+value)<.001f,"settlement");
        }
        Require(game.Save()==resumed.Save(),"reload diverged");
        Console.WriteLine($"Food {mode} passed including in-transit reload.");
    }
}
