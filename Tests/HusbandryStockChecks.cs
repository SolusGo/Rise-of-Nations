namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyStockDrives(Balance rules)
    {
        static void Check(bool ok,string why)
        {
            if(!ok)throw new InvalidOperationException(why);
        }
        var game=New(rules,42,world:new WorldSettings(Diplomacy:true,LocalStores:true,Food:new()));
        Building Build(int n)
        {
            for(int i=0;i<160;i++)
            {
                var p=game.State.Nations[n].Capital+Point.Polar(i*2.39996f,10+i*.06f);
                if(game.PlacementProblem(n,BuildingKind.Pasture,p,false)==null)
                    return game.AddBuilding(n,BuildingKind.Pasture,p,1);
            }
            throw new InvalidOperationException("No pasture location.");
        }
        int source=Build(0).Id, dest=Build(1).Id;
        game.RefreshHoldings();
        var a=game.Food.Herds[source];
        var b=game.Food.Herds[dest];
        a.Species=b.Species=StockKind.Sheep;
        a.Adults=8;
        a.Limit=4;
        a.Goal=HerdGoal.Sell;
        var seller=game.State.Nations[0];
        var buyer=game.State.Nations[1];
        float funds=seller.Amount(Resource.Gold), purse=buyer.Amount(Resource.Gold);
        bool Send()=>game.TradeStock(0,1,source,dest,2,16);
        void Move(int seconds)
        {
            for(int i=0;i<seconds*rules.TickRate && game.Food.Drives.Count!=0;i++)
                game.MoveStockDrives();
        }
        Check(!Send(),"Foreign drive bypassed access.");
        var treaty=new Treaty { Id=800,Proposer=1,Receiver=0,Kind=TreatyKind.FreightAccess,Expires=30 };
        game.State.Treaties.Add(800,treaty);
        Check(Send(),"Livestock shipment rejected.");
        Move(2);
        Check(a.Adults==6 && b.Count==0 && game.Food.Drives.Single().Count==2 &&
            seller.Amount(Resource.Gold)==funds && buyer.Amount(Resource.Gold)==purse,"Food or gold transferred before arrival.");
        game.State.Treaties.Clear();
        Move(120);
        Check(a.Adults==8 && b.Count==0 && game.Food.Drives.Count==0 && buyer.Amount(Resource.Gold)==purse,
            "Interrupted shipment lost stock or paid the seller.");
        game.State.Treaties.Add(800,treaty);
        Check(Send(),"Livestock shipment rejected after restored access.");
        Move(2);
        Check(game.RecallStock(1,source) && !game.RecallStock(1,source),"Recall did not apply once.");
        Move(120);
        Check(a.Adults==8 && Send(),"Buyer cancellation lost stock.");
        Move(150);
        Check(game.Food.Drives.Count==0 && a.Adults==6 && b.Adults==2 &&
            seller.Amount(Resource.Gold)==funds+16 && buyer.Amount(Resource.Gold)==purse-16,
            $"Paid delivery failed. Origin {a.Adults}, destination {b.Adults}, pending {game.Food.Drives.Count}.");
        Check(Send(),"Repeated trade rejected.");
        Move(2);
        game.State.Buildings[dest].Health=0;
        Move(120);
        Check(a.Adults==6 && game.Food.Drives.Count==0 && buyer.Amount(Resource.Gold)==purse-16,
            "Razed destination caused a second charge or lost the herd.");
        game.State.Buildings[dest].Health=10;
        Check(Send(),"Reopened destination rejected.");
        Move(2);
        game.State.Buildings[dest].Health=0;
        game.State.Buildings[source].Health=0;
        Move(1);
        Check(game.Food.Drives.Single().StrandedSince==game.Day,"Stranding not reported.");
        int alternative=Build(0).Id;
        game.RefreshHoldings();
        game.Food.Herds[alternative].Species=StockKind.Sheep;
        Move(120);
        Check(game.Food.Herds[alternative].Adults==2 && game.Food.Drives.Count==0 && buyer.Amount(Resource.Gold)==purse-16,
            "Stranded animals failed to reach replacement shelter.");
        Console.WriteLine("Physical livestock transport, access loss, recall, payment and destroyed destination passed.");
    }

    internal static void VerifyStockIndustries(Balance rules)
    {
        static void Check(bool ok,string why)
        {
            if(!ok)throw new InvalidOperationException(why);
        }
        var game=New(rules,42,world:new WorldSettings(MapSize.Small,1,Seasons:true,Food:new()));
        var capital=game.State.Nations[0].Capital;
        game.FoodPlan(0).Build=false;
        Building Place(BuildingKind kind)
        {
            for(int i=0;i<1500;i++)
            {
                var p=capital+Point.Polar(i*2.39996f,9+MathF.Sqrt(i)*1.45f);
                if(game.PlacementProblem(0,kind,p,false)==null)return game.AddBuilding(0,kind,p,1);
            }
            throw new InvalidOperationException("No pasture location for "+kind);
        }
        var pens=Enum.GetValues<StockKind>().ToDictionary(k=>k,k=>Place(BuildingKind.Pasture));
        for(int i=0;i<7;i++)Place(BuildingKind.Farmhouse);
        game.RefreshHoldings();
        var observed=new Dictionary<StockKind,HashSet<FoodKind>>();
        foreach(var (species,pen) in pens)
        {
            var herd=game.Food.Herds[pen.Id];
            herd.Species=species;
            herd.Goal=HerdGoal.Protect;
            herd.Adults=8;
            herd.Shelter=herd.Trough=herd.FeedRack=true;
            observed.Add(species,[]);
            for(int i=0;i<2;i++)
            {
                var worker=game.AddCitizen(0,game.BuildingEntrance(pen),28);
                worker.Activity=Activity.Gathering;
                worker.Workplace=pen.Id;
            }
        }
        game.RefreshPeople();
        game.RefreshAssignments();
        // Isolate production from haul time. Supply the initial winter feed
        // once and remove collected output after every daily roll call.
        float feed=game.PutFood(0,0,FoodKind.AnimalFeed,1150);
        float waste=game.PutFood(0,0,FoodKind.OrganicWaste,45);
        int min=8*pens.Count;
        var seasons=new HashSet<Season>();
        for(int day=0;day<24;day++)
        {
            seasons.Add(game.CurrentSeason);
            foreach(var (species,pen) in pens)
            {
                var herd=game.Food.Herds[pen.Id];
                game.TendHerd(pen,herd);
                Check(herd.Count<=herd.Housing && herd.Workers==2 && herd.WaterDue>0 && herd.FeedDue>0,
                    $"Invalid carrying capacity or labor for {species}.");
                observed[species].UnionWith(herd.Products.Keys);
                herd.Products.Clear();
                pen.CropStock=0;
            }
            min=Math.Min(min,game.Food.Herds.Values.Sum(h=>h.Count));
            game.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
            game.State.LastDay=game.Day;
        }
        float spent=feed-game.FoodStock(0,0,FoodKind.AnimalFeed);
        Check(seasons.Count==4 && min>=8*pens.Count && spent>0 && game.FoodStock(0,0,FoodKind.OrganicWaste)<waste,
            $"Failed seasonal feeding. Seasons {seasons.Count}, min stock {min}, feed consumed {spent}.");
        foreach(var (species,pen) in pens)
        {
            var output=observed[species];
            if(Dairy(species))Check(output.Contains(FoodKind.Milk),species+" milk");
            if(Poultry(species))Check(output.Contains(FoodKind.Eggs),species+" eggs");
            if(Woolly(species))Check(output.Contains(FoodKind.Wool),species+" wool");
            if(Pack(species))Check(game.PackAnimalBonus(0,pen.Position)>1,species+" hauling");
            if(species==StockKind.Dogs)Check(game.DogAssistance(0,pen.Position),"Missing guard dogs.");
            if(species==StockKind.Bees)Check(output.Contains(FoodKind.Honey) && output.Contains(FoodKind.Beeswax),"Missing apiary output.");
            if(!MeatStock(species))continue;
            var h=game.Food.Herds[pen.Id];
            h.Goal=HerdGoal.Emergency;
            int before=h.Adults;
            game.TendHerd(pen,h);
            Check(h.Adults==before-1 && h.Products.ContainsKey(Poultry(species)?FoodKind.Poultry:FoodKind.RawMeat) &&
                h.Products.ContainsKey(Poultry(species)?FoodKind.Feathers:species==StockKind.Pigs?FoodKind.AnimalFat:FoodKind.Hides),
                "No slaughter output from "+species);
        }
        Console.WriteLine($"Four-season staffed husbandry passed. {pens.Count} species, minimum {min} animals, {spent:0.0} feed used.");
    }

    internal static void VerifyHarvestSpace(Balance rules)
    {
        var game=New(rules,42,world:new WorldSettings(LocalStores:true,Food:new FoodSettings {Automatic=false}));
        var hall=game.State.Buildings.Values.First(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
        var worker=game.State.Citizens.Values.First(c=>c.Nation==0);
        float space=game.FoodSpace(0,hall.Id);
        game.PutFood(0,hall.Id,FoodKind.Manure,space);
        float load=3;
        if(space<=0 || game.RoomForHarvest(worker,Resource.Food,ref load))
            throw new InvalidOperationException("A pantry full of inedible bulk requested another load.");
        var store=game.AddBuilding(0,BuildingKind.Farmhouse,hall.Position+new Point(12,0),1);
        game.RefreshAssignments();
        worker.Position=game.Entrance(hall,worker.Id);
        worker.Storehouse=hall.Id;
        worker.CargoKind=Resource.Food;
        worker.Cargo=3;
        worker.FoodLoad=FoodKind.Potatoes;
        worker.FoodFreshness=1;
        worker.Activity=Activity.Hauling;
        game.Deliver(worker);
        if(worker.Storehouse!=store.Id)throw new InvalidOperationException("Carrier still travelling to full depot.");
        while(game.Day<3 && worker.Cargo>0)game.Advance();
        if(game.FoodStock(0,store.Id,FoodKind.Potatoes)!=3 || worker.Cargo>0)
            throw new InvalidOperationException("Carrier failed to reach alternative food store.");
        Console.WriteLine("Full-bulk depot skipped and typed harvest delivered to open farmhouse.");
    }
}
