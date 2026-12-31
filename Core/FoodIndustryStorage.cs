using F = Sovereign.Core.FoodFacility;
using K = Sovereign.Core.FoodKind;
namespace Sovereign.Core;

public sealed partial class FoodPolicy
{
    public bool AutoAnnexes { get; set; }
}

public sealed partial class Simulation
{
    public bool ColdChain(int nation, int store) => HasFood && Food.Workshops.Any(pair =>
        (!HasLocalInventories || pair.Key == store) && pair.Value.Chill >= .5f &&
        State.Buildings.TryGetValue(pair.Key, out var site) && site.Nation == nation && KitchenSite(site));

    private static float StorageFactor(Building b, FoodWorkshop w, K kind)
    {
        float factor = w.Installed.Contains(F.Cache) ? 1.333f : 1;
        if (kind is K.Rice or K.Wheat or K.Barley or K.Flour or K.Maize or K.Seeds or K.ProcessedGrain)
        {
            if (b.Kind == BuildingKind.Granary || w.Installed.Contains(F.Granary)) factor = 2.5f;
        }
        if (w.Installed.Contains(F.Jars) && kind is K.Milk or K.Honey or K.CookingOil or K.Fruits or K.WildFruits or
            K.Berries or K.PreservedFruits or K.PickledVegetables) factor = Math.Max(factor, 1.8f);
        if (FoodCatalog.Get(kind).Life <= 30)
        {
            if (w.Installed.Contains(F.Cellar)) factor = Math.Max(factor, 2);
            float full = kind == K.FrozenFood && w.Installed.Contains(F.Freezer) ? 30 :
                kind == K.RefrigeratedFood ? 12 : 6;
            factor += w.Chill * (full - factor);
        }
        return factor;
    }

    // In a national pool a small cellar can only protect its own share
    // of the stock. In a physical world only the actual depot counts.
    public float Preservation(int nation, int store, K kind)
    {
        if (!HasFood) return 1;
        if (HasLocalInventories)
            return Food.Workshops.TryGetValue(store, out var w) && State.Buildings.TryGetValue(store, out var site) &&
                site.Nation == nation && KitchenSite(site) ? StorageFactor(site, w, kind) : 1;
        float capacity = 0, protection = 0;
        foreach (var (id, workshop) in Food.Workshops)
        {
            if (!State.Buildings.TryGetValue(id, out var b) || b.Nation != nation || !KitchenSite(b)) continue;
            float factor = StorageFactor(b, workshop, kind);
            if (factor <= 1) continue;
            float space = DepotCapacity(b, Resource.Food);
            capacity += space;
            protection += (factor - 1) * space;
        }
        if (capacity <= 0) return 1;
        float stock = Food.Stores.Values.Where(s => s.Nation == nation).Sum(s => s.Bulk);
        return 1 + protection / Math.Max(capacity, stock);
    }

    private IEnumerable<Citizen> IndustrialReliefCrew(Nation owner) =>
        KitchenCandidates(owner).Where(c=>c.Workplace==0 ||
            State.Buildings[c.Workplace] is {BlockAutomaticCrew:false,Priority:<=0} donor &&
            Rules.Buildings[donor.Kind].Recipe==null);

    // The first industrial shift can be blocked indefinitely when every adult
    // already has an assignment. Start one missing link per review. Leave
    // essential crews, reserved workers, manual orders and food jobs alone.
    private void StaffFoodIndustry(Nation n)
    {
        if (!n.Computer || !HasAges || CurrentAge(n.Id)<10 || n.MealCoverage<.99f ||
            Population(n.Id)<32 || FoodDays(n.Id,Population(n.Id))<8) return;
        foreach (var site in ReviewSites(n.Id))
        {
            if (site.Nation!=n.Id || !site.Complete || site.Health<=0 || site.BlockAutomaticCrew ||
                site.Kind is not (BuildingKind.CharcoalKiln or BuildingKind.Foundry or BuildingKind.Toolworks or BuildingKind.PowerStation) ||
                site.Factory is { AirPause:true } or { OperatorPause:true } || Workers(site.Id)>0 ||
                StaffingLimit(site)<1 || Line(site) is not {} line) continue;
            if (line.Product is {} output && n.Amount(output)>=48) continue;
            if (line.Inputs.Any(i=>n.Amount(i.Key)<i.Value)) continue;
            foreach (var worker in IndustrialReliefCrew(n)
                .OrderBy(c=>c.Workplace!=0).ThenBy(c=>c.Position.DistanceTo(site.Position)))
            {
                if (!SameShore(worker.Position,site.Position) ||
                    TravelRoute(worker.Position,WorkPosition(site,worker),n.Id).Count==0) continue;
                Release(worker);
                Assign(worker,site);
                return;
            }
        }
    }

    private void DayIndustry() { foreach (var _ in DayIndustrySteps()) { } }

    private IEnumerable<byte> DayIndustrySteps()
    {
        RefreshWorkshops();
        if (!HasAges) DispatchTimelessColdStorage();
        foreach (var (id, _) in Food.Workshops)
            if (State.Buildings[id] is { Improvement.Addition: not null } site) AssignKitchenBuilder(site);
        foreach (var n in State.Nations)
        {
            if (SliceDue) yield return 0;
            var plan = FoodPlan(n.Id);
            RunLocalFoodIndustry(n);
            if (n.Administration.Paused || !plan.Automation || !plan.Build || !plan.Process || !(n.Computer || plan.AutoAnnexes) ||
                Day % 3 != n.Id % 3 || n.Amount(Resource.Wood) < 55 || n.MealCoverage < .75f ||
                Population(n.Id)<12) continue;
            StaffFoodIndustry(n);
            if (!KitchenCandidates(n).Any()) continue;
            // Both the ownership census and workshop map are in building
            // order. Intersect locally instead of resolving every foreign ID.
            var sites = ReviewSites(n.Id).Where(b => b.Nation == n.Id && Food.Workshops.ContainsKey(b.Id)).ToArray();
            if (sites.Any(b => b.Improvement?.Addition != null)) continue;
            // Concentrate the first advanced line where there is room for its
            // output. Remote inputs trigger real deliveries, never a pooled draw.
            var hub=HasLocalInventories && n.Computer && plan.Distribute && FoodUnlocked(n.Id,F.VerticalFarm)
                ? sites.Where(b=>!b.BlockAutomaticCrew && Food.Workshops[b.Id] is {PowerOff:false,Order:FoodOrder.Automatic} &&
                    InFoodGrid(b) && FoodSpace(n.Id,b.Id)>=24)
                    .OrderByDescending(b=>Food.Workshops[b.Id].Installed.Count(AdvancedLine))
                    .ThenByDescending(b=>Installed(Food.Workshops[b.Id],F.FertiliserPlant))
                    .ThenByDescending(b=>DepotCapacity(b,Resource.Food)).ThenBy(b=>b.Id).FirstOrDefault() : null;
            Building? bestSite = null;
            F best = F.Hearth;
            float priority = 0;
            foreach (var b in sites)
            {
                if (b.Improvement != null || b.BlockAutomaticCrew) continue;
                var w = Food.Workshops[b.Id];
                float At(K k) => b==hub && k is K.Compost or K.Manure or K.Seeds or K.Fertiliser
                    ? sites.Max(site=>FoodStock(n.Id,site.Id,k)) : FoodStock(n.Id,b.Id,k);
                bool coldNeeded = At(K.Fish) + At(K.Milk) + At(K.RawMeat) > 2;
                bool grain = At(K.Barley) + At(K.Wheat) + At(K.Rice) > 3;
                bool powered = !w.PowerOff && InFoodGrid(b);
                bool industrial = powered && FoodUnlocked(n.Id,F.Greenhouse);
                bool tools = industrial && (HasLocalInventories ?
                    AvailableNearby(n.Id,Resource.Tools,BuildingEntrance(b)) : n.Amount(Resource.Tools)) >= .25f;
                bool compost = tools && (At(K.Compost)>=1 || At(K.Manure)>=3 || At(K.OrganicWaste)>=3);
                bool fertiliser = tools && (At(K.Fertiliser)>=1 || Installed(w,F.FertiliserPlant) &&
                    (compost || w.Batches>0));
                bool seed = tools && At(K.Seeds)>=1;
                bool feeding = Installed(w,F.VerticalFarm) || At(K.HydroponicProduce)>=20;
                bool protein = Installed(w,F.Cultures) || At(K.Algae)>=12;
                foreach (var (f, rule) in FoodWorks.Facilities)
                {
                    if (Installed(w, f) || !FoodUnlocked(n.Id, f) || n.Amount(Resource.Wood) - rule.Wood < 18 ||
                        n.Amount(Resource.Stone) < rule.Stone + 3 || n.Amount(Resource.Steel) < rule.Metal ||
                        hub!=null && b!=hub && (AdvancedLine(f) || f==F.FertiliserPlant) ||
                        rule.Power && !powered) continue;
                    float score = f switch
                    {
                        // Plan the next stage before its input appears. Inputs
                        // from earlier batches may be eaten between reviews.
                        F.FertiliserPlant when compost && n.Amount(Resource.Fuel)>=.25f => 20,
                        F.VerticalFarm when fertiliser && seed => 19,
                        F.Cultures when fertiliser => 18,
                        F.Bioreactor when tools && protein => 17,
                        F.Fabricator when tools && feeding && (Installed(w,F.Bioreactor) || At(K.SyntheticProtein)>=4) => 17,
                        F.ClosedFarm when compost && seed => 16,
                        F.Greenhouse when compost && seed => 15,
                        F.Laboratory when tools && (Installed(w,F.Greenhouse) || Installed(w,F.Distribution)) => 13,
                        F.Cache => plan.Focus==FoodFocus.Preservation?15:5,
                        F.ColdStore when coldNeeded => 14,
                        F.DryingRack when (coldNeeded || At(K.GameMeat) > 1) && plan.Preserve => 10,
                        F.Granary when grain => 10,
                        F.Mill when grain => 9,
                        F.Bakery when grain || At(K.Flour) > 2 => 8,
                        F.Jars when At(K.Berries) + At(K.Fruits) > 3 => 8,
                        F.Cellar when plan.Waste > 0 => 7,
                        F.Preserves when At(K.Fruits) + At(K.Vegetables) > 5 => 9,
                        F.SaltWorks when w.Installed.Contains(F.Preserves) => 6,
                        F.FieldKitchen when plan.Military && w.Installed.Contains(F.DryingRack) => 7,
                        F.Distribution when w.Batches >= 10 => 9,
                        _ => FoodWorks.Recipes.Any(r => r.Facility == f && r.Inputs.Length > 0 &&
                            r.Inputs.All(i => At(i.Kind) >= i.Amount)) ? (rule.Age >= 11 ? 12 : 6) : 0
                    };
                    if (score <= priority || AdditionProblem(n.Id, b, f) != null) continue;
                    bestSite = b;
                    best = f;
                    priority = score;
                }
            }
            if (bestSite != null) AddFoodFacility(n.Id, bestSite.Id, best);
        }

    }

    // Timeless has industrial stations, but no district grid. Buy a day
    // of service for up to four cold stores from an operating generator.
    private void DispatchTimelessColdStorage()
    {
        foreach (var station in State.Buildings.Values)
        {
            if (station.Kind != BuildingKind.PowerStation || !station.Complete || station.Health <= 0 ||
                station.Factory is { OperatorPause: true } or { AirPause: true } || !OnDuty(station)) continue;
            var loads = _sites.Around(station.Position, GridRadius).Where(b => b.Nation == station.Nation &&
                KitchenSite(b) && FoodGridLoad(b) && Food.Workshops[b.Id].PoweredDay < Day &&
                b.Position.DistanceTo(station.Position) <= GridRadius).OrderBy(b => b.Id).Take(GridCapacity).ToArray();
            if (loads.Length == 0 || FactoryStock(station, Resource.Fuel) < 3) continue;
            if (HasLocalInventories) station.Inventory![(int)Resource.Fuel] -= 3;
            State.Nations[station.Nation].Spend(Resource.Fuel, 3);
            var op = station.Factory ??= new();
            op.Batches++;
            op.EmissionsToday += 1.6f * (op.FilterInstalled ? .35f : 1);
            op.LastWorkedDay = Day;
            foreach (var load in loads) Food.Workshops[load.Id].PoweredDay = Day;
        }
    }
}
