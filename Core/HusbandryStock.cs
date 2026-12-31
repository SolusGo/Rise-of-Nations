namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static bool Poultry(StockKind s) => s is StockKind.Chickens or StockKind.Ducks or StockKind.Geese;
    private static bool Dairy(StockKind s) => s is StockKind.Cattle or StockKind.Sheep or StockKind.Goats or
        StockKind.Camels or StockKind.WaterBuffalo or StockKind.Reindeer;
    private static bool Pack(StockKind s) => s is StockKind.Horses or StockKind.Donkeys or StockKind.Mules or
        StockKind.Camels or StockKind.Llamas or StockKind.Alpacas or StockKind.Reindeer;
    private static bool Woolly(StockKind s) => s is StockKind.Sheep or StockKind.Llamas or StockKind.Alpacas;
    private static bool MeatStock(StockKind s) => Poultry(s) || Dairy(s) || Woolly(s) || s == StockKind.Pigs;

    public static IEnumerable<HerdGoal> StockGoals(StockKind species) => Enum.GetValues<HerdGoal>().Where(goal => goal switch
    {
        HerdGoal.Meat or HerdGoal.Emergency => MeatStock(species),
        HerdGoal.Milk => Dairy(species),
        HerdGoal.Eggs => Poultry(species),
        HerdGoal.Wool => Woolly(species),
        HerdGoal.Transport => Pack(species),
        HerdGoal.Breed => species != StockKind.Mules,
        _ => true
    });

    public HousingZone GrazingZone(Building pen)
    {
        var zone = Food.Reserves.FirstOrDefault(r => r.Site == pen.Id && r.Nation == pen.Nation)?.Zone;
        return zone ?? new HousingZone(pen.Position-new Point(2.7f,2.1f),pen.Position+new Point(2.7f,2.1f));
    }

    private StockKind SuitableHerd(Building pen)
    {
        var position = pen.Position;
        StockKind best = FarmHeat(position) < .35f ? StockKind.Reindeer :
            Rain(position) < .45f ? StockKind.Camels : Terrain.Slope(position) > .2f ? StockKind.Goats :
            Terrain.Height(position) < 3 ? StockKind.WaterBuffalo : StockKind.Cattle;
        if (FoodPlan(pen.Nation).StarterPair || WildStockAvailable(pen.Nation,position,best.ToString())) return best;
        // A cooperative can milk more than cattle. Look for local dairy
        // species before committing its first new pen to meat or poultry.
        var owner=State.Nations[pen.Nation];
        var plan=FoodPlan(pen.Nation);
        if(owner.Computer && owner.Seat.Number==445 && plan.Automation && plan.Herd &&
            !owner.Administration.Paused && !Food.Herds.Values.Any(h=>h.Nation==owner.Id && Dairy(h.Species)))
        {
            foreach(var candidate in Enum.GetValues<StockKind>())
                if(Dairy(candidate) && candidate!=best &&
                    WildStockAvailable(owner.Id,position,candidate.ToString()))return candidate;
            // Keep an empty pen available for a drove or a later capture.
            return best;
        }
        foreach (var kind in Enum.GetValues<StockKind>())
            if (kind != StockKind.Mules && WildStockAvailable(pen.Nation,position,kind.ToString())) return kind;
        return best;
    }

    private IEnumerable<Herd> WorkingStock(int nation,Point at)
    {
        if (!HasFood || Food.Herds.Count == 0) yield break;
        foreach (var pen in _sites.Around(at,30))
            if (pen.Nation == nation && pen.Kind == BuildingKind.Pasture && pen.Complete && pen.Health > 0 &&
                pen.Position.DistanceTo(at)<=30 && SameShore(at,pen.Position) && Food.Herds.TryGetValue(pen.Id,out var h) &&
                h.Adults>0 && h.Health>=.55f && h.Workers>0) yield return h;
    }
    private bool NearStock(int nation,Point at,params StockKind[] kinds) =>
        WorkingStock(nation,at).Any(h => kinds.Contains(h.Species));
    public bool DogAssistance(int nation,Point at) => NearStock(nation,at,StockKind.Dogs);
    public float PackAnimalBonus(int nation,Point at)
    {
        float best = 1;
        foreach (var herd in WorkingStock(nation,at))
        {
            if (!Pack(herd.Species)) continue;
            bool suited = herd.Species switch
            {
                StockKind.Camels => Rain(at)<.5f, StockKind.Reindeer => FarmHeat(at)<.45f,
                StockKind.Horses => Terrain.Slope(at)<.18f, _ => Terrain.Slope(at)>.18f
            };
            best = Math.Max(best,1+(suited?.22f:.12f)+(herd.Goal == HerdGoal.Transport?.1f:0));
        }
        return best;
    }

    public bool RaidPasture(Building pen)
    {
        if (!HasFood || !Food.Herds.TryGetValue(pen.Id,out var herd) || herd.Count==0 || herd.LastLoss==Day ||
            herd.Species is StockKind.Bees or StockKind.Dogs || DogAssistance(pen.Nation,pen.Position) ||
            herd.Shelter && herd.Workers>0) return false;
        LoseAnimal(herd);
        herd.Status = "Predator raid · shelter or guard dogs needed";
        Tell(pen.Nation, $"Predators took an animal from pasture #{pen.Id}.");
        return true;
    }
    private void LoseAnimal(Herd herd)
    {
        if (herd.Young>0) herd.Young--;
        else if (herd.Adults>0) herd.Adults--;
        herd.LastLoss = Day;
        if (herd.Count==0) herd.Breeding = 0;
    }

    private bool GuideLivestock(Citizen person, Building pasture)
    {
        if (!HasFood || !Food.Herds.TryGetValue(pasture.Id,out var herd) || herd.Nation != person.Nation ||
            !KnowsFood(person.Nation,2,"domestication")) return false;
        var policy = FoodPlan(person.Nation);
        bool directed=person.WorkOrder==WorkerOrder.Gather && person.GatherTarget?.Farm==pasture.Id;
        if (person.Wild?.Role != WildRole.Capture)
        {
            if (!herd.Capture || herd.Count>=Math.Max(2,herd.Protected) || herd.Taming>0 || ReservedStalls(pasture.Id)>0 ||
                !directed && (!policy.Automation || !policy.Herd || State.Nations[person.Nation].Administration.Paused) ||
                herd.Species == StockKind.Mules) return false;
            if (herd.Guide>0 && herd.Guide!=person.Id && State.Citizens.TryGetValue(herd.Guide,out var other) &&
                other.Health>0 && other.Nation==person.Nation && (other.Workplace==pasture.Id || other.GatherTarget?.Farm==pasture.Id) &&
                other.Wild?.Role==WildRole.Capture)
                return false;
            herd.Guide = person.Id;
        }
        // A directed pasture order remains bound to the pen during the round trip.
        // The tracking helper temporarily points its gathering target at the animal.
        var assigned=person.GatherTarget;
        bool caught=TryCatchWild(person,pasture,herd.Species);
        if (directed)
        {
            person.WorkOrder=WorkerOrder.Gather;
            person.GatherTarget=assigned;
        }
        if (caught)
        {
            herd.Taming = DogAssistance(person.Nation,pasture.Position) ? 1 : 2;
            herd.Guide = 0;
            herd.Status = herd.Taming==1 ? "New arrival · herding dogs assisting" : "New arrival · two days of care needed";
            return true;
        }
        if (person.Wild?.Role == WildRole.Capture) return true;
        herd.Guide = 0;
        if (!directed && person.WorkOrder == WorkerOrder.Automatic && herd.Count == 0 && Dairy(herd.Species) &&
            policy.Automation && policy.Herd && !pasture.BlockAutomaticCrew &&
            State.Nations[person.Nation] is { Computer: true, Seat.Number: 445 } owner &&
            owner.Seat.Read("milkPen") == pasture.Id && !owner.Administration.Paused &&
            owner.MealCoverage >= .99f && FoodDays(owner.Id,Population(owner.Id)) >= 5)
            return ScoutDairyStock(person, pasture, herd);
        return false;
    }

    // An empty equipped pen needs a breeding pair. One ordinary herder
    // explores a different part of the grazing area every two days. Sight
    // from actual workers still gates every species choice and capture.
    private bool ScoutDairyStock(Citizen worker, Building pen, Herd herd)
    {
        if (worker.Cargo > 0 || worker.PendingTasks is { Count: > 0 } || worker.Reserved ||
            worker.ManualGround != 0 || worker.Migration != null || worker.Freight != null ||
            worker.Wild != null || !SiteOpen(pen)) return false;
        foreach (var other in ReviewRoster(pen.Nation))
            if (other.Id < worker.Id && other.Nation == pen.Nation && other.Workplace == pen.Id &&
                other.WorkOrder == WorkerOrder.Automatic && other.Health > 0) return false;
        foreach (var kind in Enum.GetValues<StockKind>())
            if (Dairy(kind) && kind != herd.Species && StockInReach(pen,kind) &&
                SetHerdSpecies(pen.Nation,pen.Id,kind))
                return false; // The next normal shift can guide the sighted animal.
        int round = Day / 2;
        int radius=StockSearchRange(pen,herd.Species)>100 ? 100+round%4*16 : 28+round%5*16;
        var target = pen.Position + Point.Polar((round + pen.Id % 17) * 2.399963f, radius);
        if (!Terrain.Walkable(target) || !SameShore(worker.Position, target) ||
            FindEnemy(pen.Nation, target, 12, true) != null) return false;
        if (worker.Position.DistanceTo(target) > 2)
        {
            if (!Travel(worker, target)) return false;
            worker.Activity = Activity.GoingToWork;
        }
        else
        {
            worker.Activity = Activity.Gathering;
            worker.NextAction = Time + 1;
        }
        return true;
    }

    public bool SetHerdSpecies(int nation, int pen, StockKind kind)
    {
        if (!HasFood || !Enum.IsDefined(kind) || !Food.Herds.TryGetValue(pen,out var herd) || herd.Nation!=nation ||
            herd.Count>0 || herd.Guide!=0 || herd.Taming>0 || herd.Products.Count>0 || ReservedStalls(pen)>0) return false;
        herd.Species = kind;
        herd.Goal = HerdGoal.Maintain;
        herd.Breeding = 0;
        herd.Status = "Seeking breeding stock";
        herd.Limit = Math.Clamp(herd.Limit,herd.Protected,herd.Housing);
        return true;
    }

    public int GrazingCapacity(Building pen, Herd herd)
    {
        var zone = GrazingZone(pen);
        Point size = zone.Max-zone.Min;
        float adaptation = herd.Species switch
        {
            StockKind.Camels when Rain(zone.Center)<.5f => 1.42f,
            StockKind.Goats or StockKind.Llamas or StockKind.Alpacas when Terrain.Slope(zone.Center)>.15f => 1.3f,
            StockKind.Reindeer when FarmHeat(zone.Center)<.4f => 1.38f,
            StockKind.WaterBuffalo when Terrain.Height(zone.Center)<3 => 1.3f,
            _ => 1
        };
        return Math.Clamp((int)((5+size.X*size.Y/36)*(.6f+Terrain.Fertility(zone.Center)*.55f)*adaptation*
            (Poultry(herd.Species)?2:1)),3,herd.Housing);
    }

    private void TendHerd(Building pen,Herd h)
    {
        int n = pen.Nation;
        var policy = FoodPlan(n);
        bool auto = policy.Automation && policy.Herd && !State.Nations[n].Administration.Paused;
        // The first scouts may see no dairy animals. Let a cooperative
        // check an unused automatic pen again when new herds are sighted.
        if(auto && State.Nations[n].Computer && State.Nations[n].Seat.Number==445 &&
            h.Capture && Dairy(h.Species) && h.Count==0 && h.Guide==0 && h.Taming==0 &&
            h.Products.Count==0 && ReservedStalls(pen.Id)==0 && Day%6==pen.Id%6 &&
            !StockInReach(pen,h.Species))
        {
            foreach(var kind in Enum.GetValues<StockKind>())
                if(Dairy(kind) && kind!=h.Species && StockInReach(pen,kind) &&
                    SetHerdSpecies(n,pen.Id,kind))break;
        }
        var area = GrazingZone(pen);
        int capacity = GrazingCapacity(pen,h);
        float weather = CropWeather(area.Center)*FarmSeason(area.Center);
        bool winter = HasSeason && CurrentSeason==Season.Winter && FarmHeat(area.Center)<.65f;
        if (h.Guide>0 && (!State.Citizens.TryGetValue(h.Guide,out var guide) || guide.Health<=0 ||
            guide.Nation!=n || guide.Workplace!=pen.Id && guide.GatherTarget?.Farm!=pen.Id ||
            guide.Wild?.Role!=WildRole.Capture)) h.Guide=0;
        h.Workers = FieldCrew(pen);
        h.FeedDue = h.WaterDue = h.Production = 0;
        bool cared = h.Workers>0 && KnowsFood(n,2,"domestication");
        if (auto && State.Nations[n].Computer && Day%3==pen.Id%3)
        {
            float days=FoodDays(n,Population(n));
            h.Limit=Math.Min(h.Housing,Math.Max(h.Protected,capacity-1));
            h.Goal=days<2 && MeatStock(h.Species) ? HerdGoal.Emergency :
                days>=8 && h.Adults>=2 && Dairy(h.Species) && State.Nations[n].Seat.Number==445 &&
                    State.Nations[n].Seat.Read("milkPen")==pen.Id && State.Nations[n].Seat.Read("routePen")==pen.Id
                    ? HerdGoal.Milk :
                h.Count<h.Limit && h.Species!=StockKind.Mules ? HerdGoal.Breed :
                days>8 && Food.Herds.Values.Any(b=>b.Nation!=n && b.Species==h.Species && b.Count<2 && KnowsNation(n,b.Nation)) ?
                    HerdGoal.Sell : MeatStock(h.Species) && days<5 ? HerdGoal.Meat : HerdGoal.Maintain;
        }
        if (cared && h.Project != null && ++h.WorkDays>=2)
        {
            if (h.Project==FarmWorks.Shelter) h.Shelter = true;
            else if (h.Project==FarmWorks.FeedRack) h.FeedRack = true;
            else h.Trough = true;
            h.Project = null;
            h.WorkDays = 0;
        }
        if (auto && policy.Build && h.Project==null && h.Count>0 && Day%5==pen.Id%5 && State.Nations[n].Amount(Resource.Wood)>45)
        {
            if (!h.Trough && Rain(area.Center)<.58f) OrderFarmWorks(n,pen.Id,FarmWorks.Trough);
            else if (!h.Shelter && (winter || PredatorRisk(n,pen.Position) || h.Count>=h.Housing-1)) OrderFarmWorks(n,pen.Id,FarmWorks.Shelter);
            else if (!h.FeedRack) OrderFarmWorks(n,pen.Id,FarmWorks.FeedRack);
        }
        if (auto && policy.RotateGrazing && h.Pasture < .43f && h.Resting>h.Pasture+.2f)
        {
            (h.Resting,h.Pasture) = (h.Pasture,h.Resting);
            h.Turn++;
        }
        float regrowth = (.08f+Rain(area.Center)*.17f)*weather;
        h.Resting = Math.Min(1,h.Resting+regrowth);
        h.Pasture = Math.Min(1,h.Pasture+regrowth*.62f);
        if (h.Count==0 && h.Taming==0)
        {
            if (h.Species==StockKind.Mules && cared && ReservedStalls(pen.Id)==0 &&
                NearStock(n,pen.Position,StockKind.Horses) && NearStock(n,pen.Position,StockKind.Donkeys))
                h.Taming = 3;
            else
            {
                h.Status = h.Guide>0 ? "Guiding a wild animal" : h.Species==StockKind.Mules ? "Needs horses and donkeys nearby" :
                    !h.Capture || !auto ? "Capture paused · import animals" : "Awaiting a local animal and herder";
                return;
            }
        }
        int feeding = h.Count+(h.Taming>0?1:0);
        float mass = Poultry(h.Species) || h.Species==StockKind.Bees ? .12f : .38f;
        h.FeedDue = feeding*mass*(winter ? (h.Shelter ? 1.15f : 1.5f) : 1);
        h.WaterDue = feeding*(h.Species==StockKind.Camels?.23f:.5f);
        float water = h.Trough ? 1 : Math.Clamp(Rain(area.Center)*1.9f*weather*capacity/feeding,.22f,1);
        float available = h.Pasture*capacity*mass*3.5f;
        float grazed = Math.Min(h.FeedDue,Math.Min(available,capacity*mass*weather));
        if (h.Species==StockKind.Dogs) grazed = 0;
        h.Pasture = Math.Max(0,h.Pasture-grazed/(capacity*mass*3.5f));
        float missing = h.FeedDue-grazed;
        int store = FieldStore(pen);
        if (missing>0 && store>=0 && cared && policy.WinterFeed)
        {
            float efficiency = h.FeedRack ? 1.25f : 1;
            void Feed(FoodKind kind)
            {
                if (missing>.001f) missing -= TakeFood(n,store,kind,missing/efficiency)*efficiency;
            }
            if (h.Species==StockKind.Pigs) Feed(FoodKind.OrganicWaste);
            Feed(FoodKind.AnimalFeed);
            if (h.Species!=StockKind.Dogs) Feed(FoodKind.Fodder);
            else Feed(FoodKind.RawMeat);
        }
        float welfare = Math.Min(water,1-missing/h.FeedDue);
        if (FoodRules.Livestock==0 && cared && welfare>0) welfare=Math.Min(1,welfare*1.15f);
        if (!cared) welfare*=.56f;
        float room = Rules.Buildings[pen.Kind].Crops - h.Products.Values.Sum();
        void Make(FoodKind kind, float amount)
        {
            // Leave surplus manure in the pasture and stop collecting
            // fibre or wax when the automatic crew has enough in storage.
            if(auto && store>=0 && FoodCatalog.Get(kind).Group==FoodGroup.Materials &&
                FoodStock(n,store,kind)>=Math.Max(12,feeding*3) &&
                !(kind==FoodKind.Wool && h.Goal==HerdGoal.Wool))return;
            float made = Math.Min(room,amount);
            if (made<.001f) return;
            h.Products[kind] = h.Products.GetValueOrDefault(kind)+made;
            h.Production += made;
            room -= made;
        }
        void Slaughter()
        {
            h.Adults--;
            if (Poultry(h.Species)) { Make(FoodKind.Poultry,4); Make(FoodKind.Feathers,1); }
            else
            {
                Make(FoodKind.RawMeat,h.Species==StockKind.Cattle ? 13 : 8);
                Make(h.Species==StockKind.Pigs?FoodKind.AnimalFat:FoodKind.Hides,2);
                Make(FoodKind.Bones,1);
            }
            h.Status="Slaughtered one surplus adult";
        }
        // An emergency order still applies during a pasture or water shortage.
        if (cared && welfare<.63f && h.Goal==HerdGoal.Emergency && h.Adults>h.Protected && MeatStock(h.Species) && room>=16)
        {
            Slaughter();
            pen.CropStock=h.Products.Values.Sum();
            return;
        }
        h.Health = Math.Clamp(h.Health+(welfare-.72f)*(FoodRules.Livestock==2?.37f:.28f),0,1);
        if (h.Health<=.08f)
        {
            if (h.Taming>0) h.Taming=0;
            else LoseAnimal(h);
            h.Health=.38f;
            h.Status="Animal lost to poor conditions";
            return;
        }
        if (welfare<.63f)
        {
            h.Status = !cared ? "Needs a herder at the pen" : water<.63f ? "Water shortage · build a trough" : "Short of pasture and feed";
            if (auto && h.Adults>h.Protected)
                foreach (var (destination,other) in Food.Herds)
                    if (other.Nation==n && other.Species==h.Species && other.Pasture>.65f && other.Workers>0 &&
                        other.Count<other.Limit && TradeStock(n,n,pen.Id,destination,1,0)) break;
            return;
        }
        if (h.Taming>0 && --h.Taming==0)
        {
            h.Adults++;
            h.Health = Math.Max(h.Health,.72f);
        }
        if (h.Young>0 && Day>=h.Matures) { h.Adults+=h.Young; h.Young=0; }
        bool fertile = h.Adults>=2 && h.Count+ReservedStalls(pen.Id)<Math.Min(h.Housing,capacity) && h.Count<h.Workers*7 &&
            h.Health>.58f && h.Species!=StockKind.Mules && (h.Goal==HerdGoal.Breed || h.Count<h.Limit ||
            h.Goal is HerdGoal.Meat or HerdGoal.Sell);
        if (fertile)
        {
            h.Breeding += (Poultry(h.Species)?.52f:.21f)*FoodRules.Reproduction*welfare*(h.Goal==HerdGoal.Breed?1.45f:1)*
                (HasSeason && CurrentSeason==Season.Spring?1.28f:1);
            if (h.Breeding>=1)
            {
                if (h.Young==0) h.Matures=Day+(Poultry(h.Species)?2:4);
                h.Young++;
                h.LastBirth=Day;
                h.Breeding=0;
            }
        }
        h.Status = h.Taming>0 ? $"Acclimating · {h.Taming} days" : h.Pasture<.23f ? "Overgrazed · rotate or expand pasture" :
            winter ? "Winter feeding" : "Grazing";
        float output = h.Adults*h.Health*welfare*Math.Min(1,h.Workers*5f/feeding);
        if (Dairy(h.Species))
        {
            float milk=output*(h.Goal==HerdGoal.Milk?1.2f:.76f);
            var seat=State.Nations[n].Seat;
            if(seat.Number==445 && seat.Read("milkPen")==pen.Id && SiteOperational(pen))milk*=1.25f;
            Make(FoodKind.Milk,milk);
        }
        if (Woolly(h.Species) && Day%3==pen.Id%3) Make(FoodKind.Wool,output*(h.Goal==HerdGoal.Wool?1.4f:.8f));
        if (Poultry(h.Species)) Make(FoodKind.Eggs,output*(h.Goal==HerdGoal.Eggs?.92f:.58f));
        if (h.Species==StockKind.Bees) { Make(FoodKind.Honey,.53f*output); Make(FoodKind.Beeswax,.1f*output); }
        else if (h.Species!=StockKind.Dogs) Make(FoodKind.Manure,.18f*output);
        int keep = h.Goal switch
        {
            HerdGoal.Meat => Math.Max(h.Protected,h.Limit-2),
            HerdGoal.Emergency => h.Protected, _ => h.Limit
        };
        if (h.Adults>Math.Max(keep,h.Protected) && MeatStock(h.Species) && room>=16 &&
            h.Goal is not (HerdGoal.Breed or HerdGoal.Protect or HerdGoal.Sell or HerdGoal.Transport))
            Slaughter();
        pen.CropStock = h.Products.Values.Sum();
        if (h.Goal==HerdGoal.Sell && auto && h.Adults>Math.Max(h.Limit,h.Protected) && h.SoldDay!=Day)
            foreach (var (otherId,other) in Food.Herds)
                if (other.Nation!=n && State.Nations[other.Nation].Computer && FoodPlan(other.Nation).Herd &&
                    other.Species==h.Species && other.Count<2 && State.Nations[other.Nation].Amount(Resource.Gold)>35 &&
                    TradeStock(n,other.Nation,pen.Id,otherId,1,8)) break;
    }

    public bool TradeStock(int seller,int buyer,int originPen,int destinationPen,int count,float price)
    {
        if (!HasFood || originPen==destinationPen || !float.IsFinite(price) || price<0 || count is <1 or >6 ||
            seller==buyer && price!=0 || ReservedStalls(originPen)>0 || ReservedStalls(destinationPen)>0 ||
            !Food.Herds.TryGetValue(originPen,out var from) || !Food.Herds.TryGetValue(destinationPen,out var to) ||
            seller!=from.Nation || buyer!=to.Nation || !KnowsFood(buyer,2,"domestication") ||
            !State.Buildings.TryGetValue(originPen,out var source) || !State.Buildings.TryGetValue(destinationPen,out var dest) ||
            source.Nation!=seller || dest.Nation!=buyer || !source.Complete || !dest.Complete || source.Health<=0 || dest.Health<=0 ||
            from.Species!=to.Species || from.Adults-count<Math.Max(2,from.Protected) || to.Count+count>to.Housing ||
            to.Taming>0 || to.Guide!=0 || from.Taming>0 || from.Guide!=0 ||
            State.Nations[buyer].Amount(Resource.Gold)<price+Food.Drives.Where(d=>d.Buyer==buyer&&!d.Returning).Sum(d=>d.Price) ||
            !SameShore(source.Position,dest.Position)) return false;
        if (!StockPassage(seller,buyer) || price>0 && (from.Goal!=HerdGoal.Sell || from.Adults-count<from.Limit || price!=8*count))
            return false;
        Point start=BuildingEntrance(source);
        var path=TravelRoute(start,BuildingEntrance(dest),seller);
        if (path.Count==0) return false;
        from.Adults-=count;
        from.SoldDay=Day;
        Food.Drives.Add(new StockDrive { Seller=seller,Buyer=buyer,Origin=originPen,Destination=destinationPen,
            Target=destinationPen,Species=from.Species,Health=from.Health,Count=count,Price=price,Position=start,Route=path });
        Tell(buyer,$"{count} {from.Species} left pasture #{originPen} for #{destinationPen}.");
        return true;
    }
}
