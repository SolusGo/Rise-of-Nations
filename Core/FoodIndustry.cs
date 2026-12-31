using F = Sovereign.Core.FoodFacility;
using K = Sovereign.Core.FoodKind;
namespace Sovereign.Core;

public sealed partial class FoodWorld
{
    public SortedDictionary<int, FoodWorkshop> Workshops { get; set; } = [];
}

public sealed class FoodWorkshop
{
    public List<F> Installed { get; set; } = [];
    public FoodOrder Order { get; set; }
    public string Recipe { get; set; } = "";
    public int Limit { get; set; } = 10;
    public int Batches { get; set; }
    public string Active { get; set; } = "";
    public float Progress { get; set; }
    public float Chill { get; set; }
    public int PoweredDay { get; set; }
    public int LastDay { get; set; }
    public string Reason { get; set; } = "";
    public string LastRecipe { get; set; } = "";
    public float Preserved { get; set; }
    public bool PowerOff { get; set; }
}

public sealed partial class Simulation
{
    private void InitIndustry() => RefreshWorkshops();

    public static bool KitchenSite(Building b) => b.Complete && b.Health > 0 &&
        b.Kind is BuildingKind.TownHall or BuildingKind.Granary or BuildingKind.Warehouse or BuildingKind.Farmhouse or BuildingKind.Dock;

    private void RefreshWorkshops()
    {
        foreach (int id in Food.Workshops.Keys.ToArray())
            if (!State.Buildings.TryGetValue(id, out var live) || !KitchenSite(live)) Food.Workshops.Remove(id);
        foreach (var b in State.Buildings.Values)
            if (KitchenSite(b) && !Food.Workshops.ContainsKey(b.Id)) Food.Workshops.Add(b.Id, new());
    }

    private int FoodJobs(Building b) => HasFood && Food.Workshops.TryGetValue(b.Id, out var w) &&
        w.Installed.Any(f => !PassiveStore(f)) ? 1 : 0;

    private static bool PassiveStore(F f) => f is F.Cache or F.Cellar or F.Jars or F.Granary;
    private bool FoodGridLoad(Building b) => HasFood && Food.Workshops.TryGetValue(b.Id, out var w) &&
        !w.PowerOff && w.Installed.Any(f => FoodWorks.Facilities[f].Power);

    public bool FoodPowered(Building b, FoodWorkshop w) => !w.PowerOff &&
        (HasAges ? Connected(b) : w.PoweredDay >= Day);

    public bool FoodUnlocked(int nation, F facility)
    {
        var rule = FoodWorks.Facilities[facility];
        if (HasAges || rule.Age <= 8) return KnowsFood(nation, rule.Age, rule.Technology);
        // Timeless uses the original manufacturing and electricity tree.
        return rule.Age <= 10 && State.Nations[nation].Research.Completed.Contains(
            rule.Power ? "electricity" : "mechanical-workshops");
    }

    private static bool Installed(FoodWorkshop w, F facility) => facility == F.Hearth || w.Installed.Contains(facility);
    public bool CanProcessFood(int nation, int store, K ingredient) => HasFood && Food.Workshops.Any(pair =>
        (!HasLocalInventories || pair.Key == store) && State.Buildings.TryGetValue(pair.Key, out var site) &&
        KitchenSite(site) && site.Nation == nation && pair.Value.Order != FoodOrder.Suspended &&
        (pair.Value.Order != FoodOrder.Automatic || FoodPlan(nation) is {Automation:true, Process:true}) &&
        FoodWorks.Recipes.Any(r => Installed(pair.Value, r.Facility) && FoodUnlocked(nation, r.Facility) &&
            (pair.Value.Order == FoodOrder.Automatic || pair.Value.Recipe == r.Id) &&
            r.Inputs.Any(i => i.Kind == ingredient) && (!FoodWorks.Facilities[r.Facility].Power || FoodPowered(site, pair.Value))));

    public string? AdditionProblem(int owner, Building site, F facility)
    {
        if (!HasFood || !KitchenSite(site) || site.Nation != owner || !State.Buildings.TryGetValue(site.Id, out var b) ||
            b != site || !Food.Workshops.TryGetValue(site.Id, out var w)) return "Choose an operating food depot";
        if (!FoodWorks.Facilities.TryGetValue(facility, out var rule) || Installed(w, facility)) return "Already installed";
        if (site.Improvement != null) return "Finish the current building project";
        if (!FoodUnlocked(owner, facility))
        {
            string? tech = HasAges ? rule.Technology : rule.Power ? "electricity" : "mechanical-workshops";
            string? name=tech==null ? null : HasAges ? AgeBook.Current.ById.GetValueOrDefault(tech)?.Name :
                Rules.Technologies.GetValueOrDefault(tech)?.Name;
            return !HasAges && rule.Age > 10 ? "Available in Ages of Humanity" :
                $"Requires {(HasAges ? AgeBook.Name(rule.Age) + " · " : "")}{name ?? tech}";
        }
        if (facility == F.Watermill && site.Kind != BuildingKind.Dock && !Enumerable.Range(0, 16).Any(i =>
            Terrain.Height(site.Position + Point.Polar(i * MathF.Tau / 16, 8)) <= Terrain.Sea)) return "Needs a shoreline within 8 metres";
        return CanPayNearby(owner, rule.Cost(), BuildingEntrance(site)) ? null : "Deliver construction materials nearby";
    }

    public string? AddFoodFacility(int owner, int id, F facility)
    {
        if (!State.Buildings.TryGetValue(id, out var site)) return "Building lost";
        if (AdditionProblem(owner, site, facility) is { } problem) return problem;
        var rule = FoodWorks.Facilities[facility];
        var price = rule.Cost();
        foreach (var (r, amount) in price) SpendNear(owner, r, amount, BuildingEntrance(site));
        site.Improvement = new() { Kind = ImprovementKind.FoodAddition, Addition = facility, Seconds = rule.Seconds, Cost = price };
        AssignKitchenBuilder(site);
        return null;
    }

    // Mature AI towns often have no idle residents at the daily review.
    // Borrow a non-essential worker for an annex or one food shipment, keeping the last worker,
    // farmers, cargo, assigned crews and every human order in place.
    private IEnumerable<Citizen> KitchenCandidates(Nation nation)
    {
        var free=IdleWorkers(nation.Id).Where(ReadyToBuild).Skip(nation.Administration.FreeWorkers);
        if(!nation.Computer)return free;
        return free.Concat(ReviewRoster(nation.Id).Where(c=>CanOrder(c,nation.Id)&&
            c.WorkOrder==WorkerOrder.Automatic && c.Activity==Activity.Working &&
            !c.Moving && c.Cargo<=0 && c.PendingTasks is not {Count:>0} &&
            c.Court==null && c.Migration==null && c.AgentMission==0 && c.IslandCamp==0 &&
            c.Supply==null && c.Freight==null && c.Resupply==null && c.Wild==null &&
            c.StrikeUntilDay<=Day && c.RescuedFrom==0 && c.Id!=nation.Leader?.Citizen &&
            State.Buildings.TryGetValue(c.Workplace,out var site) &&
            site.Complete && site.Improvement==null && !FoodWork(site) &&
            Workers(site.Id)>Math.Max(1,site.MinimumWorkers)));
    }

    private void AssignKitchenBuilder(Building site)
    {
        var policy = FoodPlan(site.Nation);
        var owner=State.Nations[site.Nation];
        if (site.BlockAutomaticCrew || owner.Administration.Paused || !policy.Automation || !policy.Build || Builders(site)>0) return;
        foreach(var worker in KitchenCandidates(owner).OrderBy(c=>c.Workplace!=0)
            .ThenBy(c=>c.Position.DistanceTo(site.Position)).Take(4))
        {
            if(OrderConstruction(site.Nation,[worker.Id],site.Id)==0)continue;
            worker.KitchenBuilder=true;
            break;
        }
    }

    private string CompleteFoodAddition(Building site, F facility)
    {
        if (!HasFood) return "Project closed";
        if (!Food.Workshops.TryGetValue(site.Id, out var w)) Food.Workshops.Add(site.Id, w = new());
        if (!Installed(w, facility)) w.Installed.Add(facility);
        return "Opened " + FoodWorks.Facilities[facility].Name;
    }

    public bool SetFoodOrder(int nation, int id, FoodOrder order, string recipe = "", int limit = 10)
    {
        if (!HasFood || !Enum.IsDefined(order) || limit is < 1 or > 10000 ||
            !State.Buildings.TryGetValue(id, out var site) || site.Nation != nation || !KitchenSite(site) ||
            !Food.Workshops.TryGetValue(id, out var w)) return false;
        if (order != FoodOrder.Automatic && order != FoodOrder.Suspended &&
            !FoodWorks.Recipes.Any(r => r.Id == recipe && Installed(w, r.Facility) && FoodUnlocked(nation, r.Facility))) return false;
        if (order != FoodOrder.Suspended && (w.Recipe != recipe || order == FoodOrder.Automatic))
        {
            // Inputs are drawn at completion only. Changing recipes drops work,
            // never returns ingredients or duplicates partially made products.
            w.Recipe = recipe;
            w.Progress = 0;
            w.Active = "";
        }
        w.Order = order;
        w.Limit = limit;
        w.Reason = order == FoodOrder.Suspended ? "Production suspended" : "";
        return true;
    }

    private bool FacilityCrew(Building site, F f) => OnDuty(site) || f == F.Hearth && HearthHelper(site);

    private bool HearthHelper(Building site)
    {
        var reach=new Point(14,14);
        return _people.AnyOver(site.Position-reach,site.Position+reach,site,static (c,b) =>
            c.Health>0 && c.Nation==b.Nation && c.Embarked==0 && c.Unit==null && c.Adult &&
            !c.Reserved && c.Position.DistanceTo(b.Position)<=14);
    }

    // A single depot line performs one recipe at a time. All checks run
    // again before stock is drawn, so urgent meals may pre-empt a batch.
    private void TickIndustry() { foreach (var _ in TickIndustrySteps()) { } }
    private readonly float[] _recipeStock = new float[FoodCatalog.All.Length];
    private readonly float[] _recipeFreshness = new float[FoodCatalog.All.Length];
    private readonly bool[] _recipeFacilities = new bool[FoodWorks.Facilities.Count];
    private IEnumerable<byte> TickIndustrySteps()
    {
        if (Tick % Rules.TickRate != 0) yield break;
        if(HasAges && HasLocalInventories)RetryWorkshopPower();
        var stock = _recipeStock;
        var freshness = _recipeFreshness;
        int processed = 0;
        foreach (var (id, w) in Food.Workshops)
        {
            if (++processed % 16 == 0 && SliceDue) yield return 0;
            if (!State.Buildings.TryGetValue(id, out var b) || !KitchenSite(b)) continue;
            var policy = FoodPlan(b.Nation);
            if (w.Installed.Contains(F.ColdStore) || w.Installed.Contains(F.Freezer))
            {
                bool active = FoodPowered(b, w) && FacilityCrew(b, F.ColdStore);
                w.Chill = Math.Clamp(w.Chill + (active ? 2f : -.45f) / Rules.SecondsPerDay, 0, 1);
            }
            if (w.Order == FoodOrder.Suspended) continue;
            bool auto = w.Order == FoodOrder.Automatic;
            if (auto && (State.Nations[b.Nation].Administration.Paused || !policy.Automation || !policy.Process))
            {
                w.Reason = "Automatic processing off";
                continue;
            }
            if (b.Health < MaxStructureHealth(b) * .35f) { w.Reason = "Repair the depot"; continue; }
            var pantry = GetPantry(b.Nation, id);
            if (pantry == null) continue;
            Reconcile(pantry);
            Array.Clear(stock);
            Array.Fill(freshness, 1f);
            foreach (var lot in pantry.Lots)
            {
                stock[(int)lot.Kind] += lot.Amount;
                freshness[(int)lot.Kind] = Math.Min(freshness[(int)lot.Kind], lot.Freshness);
            }
            FoodRecipe? selected = null;
            bool staff = OnDuty(b), hearth = staff || HearthHelper(b);
            float best = float.NegativeInfinity;
            string problem = "Waiting for ingredients";
            // Preserve recipe priority. Several recipes share a facility,
            // whose installation, research and power are fixed for this pass.
            Array.Clear(_recipeFacilities);
            _recipeFacilities[(int)F.Hearth] = true;
            foreach (var f in w.Installed)
                if ((uint)f < _recipeFacilities.Length) _recipeFacilities[(int)f] = true;
            F? checkedFacility = null;
            string? blocked = null;
            foreach (var r in FoodWorks.Recipes)
            {
                if (!_recipeFacilities[(int)r.Facility] || !auto && r.Id != w.Recipe) continue;
                if (r.Facility == F.Hearth ? !hearth : !staff)
                {
                    bool supplied=true;
                    foreach(var (kind,amount) in r.Inputs)
                        if(stock[(int)kind]<amount) { supplied=false; break; }
                    if (!auto || !hearth || supplied)
                        problem = "Waiting for a worker at the depot";
                    continue;
                }
                if (checkedFacility != r.Facility)
                {
                    checkedFacility = r.Facility;
                    blocked = !FoodUnlocked(b.Nation, r.Facility) ? "Research this annex to operate it" :
                        FoodWorks.Facilities[r.Facility].Power && !FoodPowered(b, w) ? "Needs electrical supply" : null;
                }
                if (blocked != null) { problem = blocked; continue; }
                float scale = BatchScale(stock, r);
                if (!CanCook(b, w, pantry, stock, freshness, r, scale, out string? reason, out float score))
                {
                    if (!auto && reason != null) problem = reason;
                    continue;
                }
                if (r.Id == w.Active) score += 1000;
                if (score <= best) continue;
                best = score;
                selected = r;
            }
            if (selected is not { } recipe)
            {
                w.Reason = problem;
                continue;
            }
            if (w.Active != recipe.Id) { w.Active = recipe.Id; w.Progress = 0; }
            w.Reason = "";
            float speed = staff && w.Installed.Contains(F.Distribution) && FoodPowered(b, w) ? 2 : 1;
            w.Progress += speed;
            if (w.Progress < recipe.Seconds) continue;
            float size = BatchScale(stock, recipe);
            float quality = 1, inputMeals = 0;
            List<FoodLot> drawn = [];
            bool complete = true;
            foreach (var (kind, count) in recipe.Inputs)
            {
                quality = Math.Min(quality, freshness[(int)kind]);
                var inputs = DrawLots(pantry, count * size, kind);
                drawn.AddRange(inputs);
                float taken = inputs.Sum(l => l.Amount);
                if (taken + .00001f < count * size) { complete = false; break; }
                if (FoodCatalog.Get(kind).Edible) inputMeals += taken;
            }
            float output = recipe.Yield * size;
            if (!complete || FreeSpace(pantry) + .0001f < output)
            {
                foreach (var l in drawn) Append(pantry, l.Kind, l.Amount, l.Freshness, l.Origin);
                w.Reason = complete ? "Storage over capacity" : "Waiting for ingredients";
                continue;
            }
            if (recipe.Material is Resource material) SpendNear(b.Nation, material, recipe.Cost * size, BuildingEntrance(b));
            Append(pantry, recipe.Output, output, .7f + quality * .3f, b.Nation);
            float net = (FoodCatalog.Get(recipe.Output).Edible ? output : 0) - inputMeals;
            if (net != 0) ChangeProjection(pantry, net);
            if (net > 0) State.Nations[b.Nation].ProducedToday[0] += net;
            if (IsPreserving(recipe)) w.Preserved += output;
            w.Batches++;
            w.LastRecipe = recipe.Id;
            w.LastDay = Day;
            w.Active = "";
            w.Progress = 0;
            if (w.Order == FoodOrder.Fixed && --w.Limit == 0) w.Order = FoodOrder.Suspended;
        }
    }

    // The hearth can use the last fraction of a catch before it spoils.
    private static float BatchScale(ReadOnlySpan<float> stock, FoodRecipe r) => r.Facility == F.Hearth && r.Inputs.Length == 1
        ? Math.Min(1, stock[(int)r.Inputs[0].Kind] / r.Inputs[0].Amount) : 1;

    private static bool IsPreserving(FoodRecipe r) => r.Facility is F.Smokehouse or F.DryingRack or F.Preserves or
        F.FieldKitchen or F.Cannery or F.ColdStore or F.Freezer or F.Distribution;

    private bool CanCook(Building b, FoodWorkshop w, FoodStore pantry, ReadOnlySpan<float> quantities,
        ReadOnlySpan<float> freshness, FoodRecipe r, float scale, out string? reason, out float score)
    {
        int n = b.Nation;
        bool auto = w.Order == FoodOrder.Automatic;
        reason = null;
        score = 0;
        if(auto && r.Output is K.Compost or K.Fertiliser or K.Leather &&
            quantities[(int)r.Output]>=Math.Max(16,Population(n)))return false;
        float edible = 0, total = 0, oldest = float.MaxValue;
        foreach (var (kind, quantity) in r.Inputs)
        {
            float stock = quantities[(int)kind];
            if (scale <= .0001f || stock < quantity * scale)
            {
                if (!auto) reason = $"Needs {quantity:0.##} {FoodCatalog.Get(kind).Name} at this depot";
                return false;
            }
            float used = quantity * scale;
            total += used;
            var def = FoodCatalog.Get(kind);
            if (def.Edible) edible += used;
            if (def.Life > 0) oldest = Math.Min(oldest, def.Life * freshness[(int)kind]);
            if ((w.Order == FoodOrder.Reserve || w.Order == FoodOrder.Surplus) &&
                stock - used < (w.Order == FoodOrder.Surplus ? quantity : w.Limit))
            { reason = "Holding the ingredient reserve"; return false; }
        }
        float output = r.Yield * scale;
        if (edible > 0 && HasLocalInventories && edible > pantry.Edible - ReservedAt(b.Id, Resource.Food))
        { reason = "Stock committed to deliveries"; return false; }
        if (w.Order == FoodOrder.Target && quantities[(int)r.Output] >= w.Limit)
        { reason = "Stock target reached"; return false; }
        if (w.Order == FoodOrder.Expiring && oldest > w.Limit)
        { reason = "No ingredients near expiry"; return false; }
        if (auto && (IsPreserving(r) && !FoodPlan(n).Preserve ||
            r.Output == K.Salt && quantities[(int)K.Salt] >= 6)) return false;
        if (edible > (FoodCatalog.Get(r.Output).Edible ? output : 0) &&
            State.Nations[n].Amount(Resource.Food) - edible < Rules.Meal * Population(n) * 2)
        { reason = "Preserving two days of meals"; return false; }
        if (output > total && FreeSpace(pantry) < output - total)
        { reason = "Free up storage for the output"; return false; }
        if (r.Material is Resource material &&
            (HasLocalInventories ? AvailableNearby(n, material, BuildingEntrance(b)) : State.Nations[n].Amount(material)) < r.Cost * scale)
        { if (!auto) reason = $"Needs {r.Cost:0.##} {material} nearby"; return false; }
        score = (FoodCatalog.Get(r.Output).Edible ? 30 : 0) + (r.Output == K.Flour ? 20 : 0) +
            (r.Facility != F.Hearth ? 6 : 0) + (IsPreserving(r) ? 7 : 0) + Math.Max(0, 20 - oldest) +
            (r.Output == K.Fertiliser ? 6 : 0);
        // Balance the two fabrication inputs. Do not spend every unit of
        // fertiliser on leafy greens when the protein line needs algae.
        if (auto && Installed(w,F.Fabricator))
        {
            if(HasLocalInventories && State.Nations[n].Computer && AdvancedLine(r.Facility))score+=25;
            float greens=quantities[(int)K.HydroponicProduce]+quantities[(int)K.NutrientConcentrates];
            float protein=quantities[(int)K.SyntheticProtein]+quantities[(int)K.Algae];
            if (r.Output==K.FabricatedMeals) score+=26;
            if (r.Output==K.NutrientConcentrates || r.Output==K.SyntheticProtein) score+=18;
            if (r.Output==K.Algae && protein*5<=greens || r.Output==K.HydroponicProduce && protein*5>greens) score+=12;
        }
        return true;
    }
}
