namespace Sovereign.Core;

public enum LandUse { Grazing, Crops, Habitat, Settlement, Woodland }
public enum StockKind { Cattle, Sheep, Goats, Pigs, Chickens, Ducks, Geese, Horses, Donkeys, Mules, Camels, WaterBuffalo, Llamas, Alpacas, Reindeer, Dogs, Bees }
public enum HerdGoal { Maintain, Breed, Milk, Eggs, Wool, Meat, Protect, Emergency, Sell, Transport }
public enum CropStage { Prepare, Sow, Grow, Ripen, Harvest, Fallow }
public enum FarmWorks { Shelter, FeedRack, Trough, Irrigation, Machinery }
public sealed record LandReserve(int Site, int Nation, LandUse Use, HousingZone Zone);
public sealed partial class FoodWorld
{
    public SortedDictionary<int, FarmPlot> Fields { get; set; } = [];
    public SortedDictionary<int, Herd> Herds { get; set; } = [];
    public List<LandReserve> Reserves { get; set; } = [];
    public List<StockDrive> Drives { get; set; } = [];
}
public sealed partial class FoodPolicy
{
    public FoodKind? PreferredCrop { get; set; }
    public bool Rotation { get; set; } = true;
    public bool AmendSoil { get; set; } = true;
    public bool RotateGrazing { get; set; } = true;
    public bool WinterFeed { get; set; } = true;
    public bool StarterPair { get; set; }
}
public sealed class FarmPlot
{
    public int Nation { get; set; }
    public FoodKind? Selected { get; set; }
    public FoodKind? Last { get; set; }
    public FoodKind Crop { get; set; } = FoodKind.Roots;
    public CropStage Stage { get; set; }
    public int StageDay { get; set; }
    public float Soil { get; set; }
    public float Progress { get; set; }
    public float SavedSeeds { get; set; }
    public float Yield { get; set; }
    public int Harvests { get; set; }
    public int Workers { get; set; }
    public int FallowUntil { get; set; }
    public bool Irrigated { get; set; }
    public bool Mechanised { get; set; }
    public int MachineUntil { get; set; }
    public string Status { get; set; } = "Awaiting a field crew";
    public FarmWorks? Project { get; set; }
    public int WorkDays { get; set; }
}
public sealed class Herd
{
    public int Nation { get; set; }
    public StockKind Species { get; set; }
    public HerdGoal Goal { get; set; }
    public bool Capture { get; set; } = true;
    public int Adults { get; set; }
    public int Young { get; set; }
    public int Taming { get; set; }
    public int Matures { get; set; }
    public float Health { get; set; } = 1;
    public float Pasture { get; set; } = 1;
    public float Resting { get; set; } = 1;
    public float Breeding { get; set; }
    public int Workers { get; set; }
    public int Limit { get; set; } = 6;
    public int Protected { get; set; } = 2;
    public int Guide { get; set; }
    public int Turn { get; set; }
    public float FeedDue { get; set; }
    public float WaterDue { get; set; }
    public float Production { get; set; }
    public int LastLoss { get; set; }
    public int LastBirth { get; set; }
    public int SoldDay { get; set; }
    public bool Shelter { get; set; }
    public bool FeedRack { get; set; }
    public bool Trough { get; set; }
    public FarmWorks? Project { get; set; }
    public int WorkDays { get; set; }
    public string Status { get; set; } = "Waiting for a herder";
    public SortedDictionary<FoodKind,float> Products { get; set; } = [];
    public int Count => Adults + Young;
    public int Housing => (Shelter ? 14 : 8) * (Species is StockKind.Chickens or StockKind.Ducks or StockKind.Geese ? 2 : 1);
}

public sealed partial class Simulation
{
    private void InitHusbandry()
    {
        foreach (var nation in State.Nations)
        {
            var id = nation.Id;
            FoodPlan(id).StarterPair = FoodRules.StartingLivestock;
            int depot = FoodStoreNear(id, nation.Capital);
            if (FoodRules.StartingSeeds && depot >= 0) PutFood(id, depot, FoodKind.Seeds, 8);
        }
        RefreshHoldings();
    }

    private void RefreshHoldings()
    {
        foreach (int key in Food.Fields.Keys.Where(id => ReviewWorkplace(id)==null).ToArray()) Food.Fields.Remove(key);
        foreach (int key in Food.Herds.Keys.Where(id => ReviewWorkplace(id)==null).ToArray()) Food.Herds.Remove(key);
        Food.Reserves.RemoveAll(zone => zone.Site != 0 && (!State.Buildings.TryGetValue(zone.Site, out var site) ||
            site.Nation != zone.Nation || site.Health <= 0));
        foreach (var site in State.Buildings.Values)
        {
            if (!site.Complete || site.Health <= 0) continue;
            if (site.Kind == BuildingKind.Farm)
            {
                if (!Food.Fields.TryGetValue(site.Id, out var plot))
                {
                    site.CropStock = 0;
                    Food.Fields[site.Id] = new FarmPlot { Nation = site.Nation, Soil = NaturalSoil(site), StageDay = Day };
                }
                else if (plot.Nation != site.Nation)
                {
                    plot.Nation = site.Nation;
                    plot.Selected = null;
                }
            }
            if (site.Kind != BuildingKind.Pasture) continue;
            if (!Food.Herds.TryGetValue(site.Id, out var herd))
            {
                site.CropStock = 0;
                herd = Food.Herds[site.Id] = new Herd { Nation = site.Nation, Species = SuitableHerd(site) };
                var options = FoodPlan(site.Nation);
                if (options.StarterPair && KnowsFood(site.Nation, 2, "domestication"))
                {
                    options.StarterPair = false;
                    herd.Adults = 2;
                }
            }
            else if (herd.Nation != site.Nation)
            {
                herd.Nation = site.Nation;
                herd.Guide = 0;
                herd.Goal = HerdGoal.Maintain;
                herd.Capture = false;
            }
        }
    }

    private IEnumerable<byte> TickHusbandry()
    {
        if (Tick % Rules.TickRate != 0) yield break;
        RefreshHoldings();
        int processed = 0;
        foreach (var (id, plot) in Food.Fields)
        {
            if ((++processed & 15) == 0 && SliceDue) yield return 0;
            var site = ReviewWorkplace(id) ?? State.Buildings[id];
            if (site.Health > 0 && site.Complete) WorkField(site, plot);
        }
    }

    private IEnumerable<byte> DayHusbandry()
    {
        int processed = 0;
        foreach (var (id, herd) in Food.Herds)
        {
            if ((++processed & 15) == 0 && SliceDue) yield return 0;
            if (ReviewWorkplace(id) is { Health: >0, Complete:true } site && site.Nation == herd.Nation)
                TendHerd(site, herd);
        }
        foreach (var (id, plot) in Food.Fields)
        {
            if ((++processed & 15) == 0 && SliceDue) yield return 0;
            if (ReviewWorkplace(id) is { Health: >0, Complete:true } site && site.Nation == plot.Nation)
                TendSoil(site, plot);
        }
        foreach (var country in State.Nations)
        {
            if (SliceDue) yield return 0;
            int n = country.Id;
            var plan = FoodPlan(n);
            if (!plan.Automation || country.Administration.Paused || !plan.Build || !plan.Herd ||
                !KnowsFood(n, 2, "domestication") || country.AbsorbedBy.HasValue || Day % 4 != n % 4) continue;
            int population = Population(n);
            if (population < (plan.Focus==FoodFocus.Livestock?6:9) || FoodDays(n, population) < 3) continue;
            int pastureLimit = Math.Min(6, 1 + population / 65), pastures = 0;
            bool farms = false;
            foreach (var b in ReviewSites(n))
            {
                if (b.Nation != n) continue;
                if (b.Kind == BuildingKind.Farm && b.Complete) farms = true;
                if (b.Kind == BuildingKind.Pasture && ++pastures >= pastureLimit) break;
            }
            if (!farms || pastures >= pastureLimit) continue;
            Plan(country, BuildingKind.Pasture, country.Capital, true);
        }
    }

    private int FieldCrew(Building site)
    {
        int count = 0;
        foreach (var cell in _people.NearbyCells(site.Position, 7))
        foreach (var c in cell)
            if ((c.Workplace == site.Id || c.GatherTarget?.Farm == site.Id) &&
                c.Nation == site.Nation && c.Health > 0 && c.Embarked == 0 && c.Unit is null && c.StrikeUntilDay <= Day &&
                c.Activity is Activity.Gathering or Activity.Working && c.Position.DistanceTo(site.Position) <= 7)
                count++;
        return count;
    }

    private int FieldStore(Building site)
    {
        if (!HasLocalInventories) return 0;
        int store = FoodStoreNear(site.Nation, site.Position);
        if (store < 0 || !State.Buildings.TryGetValue(store, out var depot) ||
            depot.Position.DistanceTo(site.Position) > LocalReach ||
            !StoreReachable(site.Nation, BuildingEntrance(site), BuildingEntrance(depot), LocalReach)) return -1;
        return store;
    }

    // The unload point, travel and queue are the ordinary civilian haul.
    // Keep separate lots for wool, eggs, meat and the other animal products.
    // A booked cooperative round changes only which product the next
    // ordinary carrier picks up. Preview and loading must select the same lot.
    private KeyValuePair<FoodKind,float> NextHerdLoad(Building pen,Herd herd)
    {
        var board=State.Nations[pen.Nation].Seat;
        if(board.Number==445 && board.Read("routePen")==pen.Id && board.Read("due")>Day &&
            board.Read("milk")==0 && herd.Products.TryGetValue(FoodKind.Milk,out float milk) && milk>=.001f)
            return new(FoodKind.Milk,milk);
        if (board.Number == 445 && board.Read("milkPen") == pen.Id &&
            herd.Products.TryGetValue(FoodKind.Butter, out float butter) && butter >= .001f)
            return new(FoodKind.Butter, butter);
        return herd.Products.First();
    }

    private float HarvestLot(Building field, float rate)
    {
        if (field.Kind == BuildingKind.Farm)
            return Food.Fields.TryGetValue(field.Id, out var plot) && plot.Stage == CropStage.Harvest ? rate : 0;
        if (field.Kind != BuildingKind.Pasture) return rate;
        if (!Food.Herds.TryGetValue(field.Id, out var herd) || herd.Products.Count == 0) return 0;
        return Math.Min(rate, NextHerdLoad(field,herd).Value);
    }

    private void LoadHarvest(Citizen worker, Building site, float amount)
    {
        if (Food.Fields.TryGetValue(site.Id, out var plot))
            worker.FoodLoad = plot.Crop;
        else if (Food.Herds.TryGetValue(site.Id, out var herd))
        {
            var (kind, available) = NextHerdLoad(site,herd);
            worker.FoodLoad = kind;
            if (available - amount < .001f) herd.Products.Remove(kind);
            else herd.Products[kind] = available - amount;
            site.CropStock = herd.Products.Values.Sum();
        }
        worker.FoodFreshness = 1;
    }

    public string? ReserveLand(int nation, LandUse purpose, Point a, Point b, int pen = 0)
    {
        if (!HasFood || (uint)nation >= State.Nations.Count || !Enum.IsDefined(purpose)) return "Unknown owner or purpose.";
        var zone = new HousingZone(new(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y)),new(Math.Max(a.X,b.X),Math.Max(a.Y,b.Y)));
        Point size = zone.Max - zone.Min;
        if (size.X < 6 || size.Y < 6 || size.X > 60 || size.Y > 60 || !float.IsFinite(size.X + size.Y) ||
            !Terrain.Walkable(zone.Center) || VisibilityAt(nation, zone.Center) == Sight.Unexplored)
            return "Choose surveyed ground, 6–60 metres on each side.";
        if (purpose == LandUse.Grazing && (!State.Buildings.TryGetValue(pen, out var site) || site.Kind != BuildingKind.Pasture ||
            site.Nation != nation || site.Health <= 0 || site.Position.DistanceTo(zone.Center) > 25 ||
            TravelRoute(BuildingEntrance(site), zone.Center, nation).Count == 0))
            return "Keep the grazing area within 25 metres of a reachable pen.";
        if (purpose != LandUse.Grazing && pen != 0) return "Only pasture zones belong to pens.";
        if (Food.Reserves.Any(r => (pen == 0 || r.Site != pen) && r.Zone.Min.X < zone.Max.X && r.Zone.Max.X > zone.Min.X &&
            r.Zone.Min.Y < zone.Max.Y && r.Zone.Max.Y > zone.Min.Y)) return "The area overlaps another reservation.";
        if (State.Buildings.Values.Any(bld => bld.Id != pen && bld.Health > 0 && zone.Contains(bld.Position) &&
            !FitsLand(purpose, bld.Kind))) return "An existing building conflicts with this reservation.";
        for (int i=0; i<=4; i++)
        for (int j=0; j<=4; j++)
        {
            var p = zone.Min + new Point(size.X*i/4,size.Y*j/4);
            if (!Terrain.Walkable(p) || VisibilityAt(nation,p)==Sight.Unexplored || Borders.OwnerAt(p) is int owner && owner >= 0 && owner != nation)
                return "Keep the whole area on surveyed, friendly or unclaimed land.";
        }
        if (pen != 0) Food.Reserves.RemoveAll(r => r.Site == pen);
        Food.Reserves.Add(new LandReserve(pen,nation,purpose,zone));
        return null;
    }

    private static bool FitsLand(LandUse purpose, BuildingKind kind) =>
        kind is BuildingKind.Road or BuildingKind.Gate or BuildingKind.Wall || purpose switch
        {
            LandUse.Grazing => false,
            LandUse.Crops => kind is BuildingKind.Farm or BuildingKind.Farmhouse or BuildingKind.Windmill,
            LandUse.Settlement => kind is not (BuildingKind.Farm or BuildingKind.Pasture),
            _ => false
        };

    private bool ReservedForOtherUse(int nation, BuildingKind kind, Point p, float radius) =>
        Food.Reserves.Any(zone => zone.Nation == nation && zone.Zone.Contains(p, -radius) && !FitsLand(zone.Use,kind));

    public string? OrderFarmWorks(int nation, int id, FarmWorks work)
    {
        if (!HasFood || !Enum.IsDefined(work) || !State.Buildings.TryGetValue(id, out var site) || site.Nation != nation ||
            site.Health <= 0 || !site.Complete) return "No working holding.";
        if (Food.Fields.TryGetValue(id, out var plot) && plot.Project is null &&
            (work == FarmWorks.Irrigation && !plot.Irrigated || work == FarmWorks.Machinery && !plot.Mechanised))
        {
            if (!KnowsFood(nation, work == FarmWorks.Irrigation ? 2 : 9, work == FarmWorks.Irrigation ? "irrigation" : "mechanised-farming"))
                return "Research the required agricultural technique first.";
        }
        else if (!Food.Herds.TryGetValue(id, out var herd) || herd.Project is not null ||
            !(work == FarmWorks.Shelter && !herd.Shelter || work == FarmWorks.FeedRack && !herd.FeedRack || work == FarmWorks.Trough && !herd.Trough))
            return "Already built, incompatible, or a project is underway.";
        Resource material = work == FarmWorks.Machinery ? Resource.Tools : Resource.Wood;
        float required = material == Resource.Tools ? 3 : 10;
        Point at = BuildingEntrance(site);
        float stock = HasLocalInventories ? AvailableNearby(nation, material, at) : State.Nations[nation].Amount(material);
        if (stock < required) return $"Needs {required} {material} near the holding.";
        SpendNear(nation, material, required, at);
        if (site.Kind == BuildingKind.Farm) Food.Fields[id].Project = work;
        else Food.Herds[id].Project = work;
        return null;
    }
}
