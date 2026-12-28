namespace Sovereign.Core;

// Calendar windows indicate the best time to sow and reap. Off-season
// planting is possible at reduced yield, especially in sheltered fields.
public sealed record CropRule(FoodKind Kind, float Days, Season Plant, Season Harvest, float Water,
    float Soil, float Warmth, int Hands, float Seed, float Yield, float Resilience, string Colour)
{
    public FoodDefinition Product => FoodCatalog.Get(Kind);
    public bool Restores => Kind is FoodKind.Legumes or FoodKind.Beans;
    public static readonly CropRule[] All = [
        new(FoodKind.Wheat, 2.5f, Season.Spring, Season.Autumn,.48f,.70f,.48f,2,1,95,.42f,"#e0bc54"),
        new(FoodKind.Barley,2,Season.Spring,Season.Summer,.35f,.5f,.35f,1,.8f,80,.72f,"#d7b57a"),
        new(FoodKind.Rice,3,Season.Spring,Season.Autumn,.89f,.7f,.78f,3,1.2f,123,.3f,"#94b956"),
        new(FoodKind.Maize,3,Season.Summer,Season.Autumn,.58f,.72f,.68f,2,1,98,.52f,"#d8ac36"),
        new(FoodKind.Potatoes,2.1f,Season.Spring,Season.Autumn,.52f,.52f,.38f,2,1.3f,88,.75f,"#869b42"),
        new(FoodKind.Roots,1.55f,Season.Autumn,Season.Winter,.33f,.34f,.31f,1,.45f,54,.9f,"#ab6e53"),
        new(FoodKind.Vegetables,1.65f,Season.Spring,Season.Summer,.65f,.68f,.52f,2,.7f,66,.45f,"#70b659"),
        new(FoodKind.Beans,2,Season.Summer,Season.Autumn,.42f,.45f,.66f,1,.7f,64,.63f,"#8fc06e"),
        new(FoodKind.Legumes,1.9f,Season.Spring,Season.Summer,.35f,.28f,.42f,1,.55f,60,.8f,"#669d56"),
        new(FoodKind.Fruits,3.5f,Season.Spring,Season.Summer,.60f,.63f,.67f,2,1.6f,112,.4f,"#b74832"),
        new(FoodKind.Oilseeds,2.35f,Season.Spring,Season.Autumn,.33f,.56f,.62f,2,.7f,72,.69f,"#efc13d"),
        new(FoodKind.SugarCrops,3.3f,Season.Summer,Season.Autumn,.78f,.77f,.8f,3,1.1f,105,.32f,"#96b574"),
        new(FoodKind.Fodder,1.5f,Season.Spring,Season.Autumn,.32f,.3f,.42f,1,.45f,65,.85f,"#a7bf65")
    ];
    public static CropRule For(FoodKind kind) => All.First(rule => rule.Kind == kind);
}

public sealed partial class Simulation
{
    private float NaturalSoil(Building b) => Math.Clamp(.35f + Terrain.Fertility(b.Position)*.65f, .35f, 1);
    public float FarmHeat(Point at)
    {
        if (!FoodRules.Regional) return .55f;
        float equator = 1 - Math.Abs(at.Y / Terrain.Half);
        return Math.Clamp(.28f + equator*.58f - Math.Max(0,Terrain.Height(at)-6)*.027f, .08f, .95f);
    }
    private float Rain(Point at) => Math.Clamp(.18f + Terrain.Fertility(at)*.56f +
        (Terrain.Height(at) < 3 ? .18f : 0) + (1 - FarmHeat(at))*.13f,.1f,1);
    private bool HasSeason => State.World.Seasons && FoodRules.Seasons > 0;
    private float FarmSeason(Point at)
    {
        if (!HasSeason) return 1;
        float heat = FarmHeat(at);
        float gain = CurrentSeason switch
        {
            Season.Spring => .14f, Season.Summer => .2f, Season.Autumn => .03f,
            _ => -.65f * (1-heat)
        };
        return Math.Clamp(1 + gain*FoodRules.Seasons, .26f, 1.5f);
    }

    private float Suitability(Building site, FarmPlot plot, CropRule crop)
    {
        if (site.Design is { Paused:false } d && d.IndoorUntil > Day && Connected(site)) return 1.2f;
        float water = plot.Irrigated ? 1 : Rain(site.Position);
        float loss = Math.Abs(crop.Warmth - FarmHeat(site.Position))*.45f +
            Math.Max(0, crop.Water-water)*.7f + Math.Max(0,crop.Soil-plot.Soil)*.55f;
        return Math.Clamp(1-loss*(1-crop.Resilience*.53f),.32f,1);
    }

    private FoodKind ChooseCrop(Building site, FarmPlot plot, int store)
    {
        if (plot.Selected is FoodKind manual) return manual;
        int nation = site.Nation;
        var options = FoodPlan(nation);
        bool urgent = FoodDays(nation, Population(nation)) < Math.Min(7,options.ReserveDays);
        bool rotate = options.Rotation && KnowsFood(nation,4,"crop-rotation");
        // A mill turns fodder into animal feed. Count both when ordering
        // more or the automated fields will fill every store with feed.
        int animals=Food.Herds.Values.Where(h=>h.Nation==nation).Sum(h=>h.Count);
        float feed=store<0?0:FoodStock(nation,store,FoodKind.Fodder)+FoodStock(nation,store,FoodKind.AnimalFeed);
        bool livestock=animals>0 && feed<Math.Max(12,animals*3);
        float seeds = plot.SavedSeeds + (store >= 0 ? FoodStock(nation,store,FoodKind.Seeds) : 0);
        foreach (var field in Food.Fields.Values)
            if (field != plot && field.Nation == nation && field.Crop == FoodKind.Fodder && field.Stage != CropStage.Fallow)
                livestock = false;
        float best = float.NegativeInfinity;
        FoodKind selected = FoodKind.Roots;
        foreach (var crop in CropRule.All)
        {
            bool food = crop.Product.Edible;
            if (!food && (urgent || store < 0 || (crop.Kind == FoodKind.Fodder ? !livestock :
                !options.Process || !CanProcessFood(nation,store,crop.Kind)))) continue;
            float score = Suitability(site,plot,crop)*2 + crop.Yield/crop.Days/45 -
                Math.Max(0,crop.Hands-plot.Workers)*.25f + (crop.Seed <= seeds ? .27f : 0) +
                (HasSeason && crop.Plant == CurrentSeason ? .36f : 0) +
                (options.PreferredCrop == crop.Kind ? 2 : 0) + (urgent ? (4-crop.Days)*.34f : 0);
            if (rotate && plot.Last == crop.Kind) score -= .9f;
            if (rotate && crop.Restores && plot.Soil < .58f) score += 2;
            if (crop.Kind == FoodKind.Fodder && livestock && store >= 0 &&
                feed < 12) score += 1.7f;
            if (store >= 0 && FoodSpace(nation,store) < crop.Yield*.6f) score += Math.Min(40,crop.Product.Life)*.012f;
            if (crop.Kind == FoodKind.Fruits && site.Design is {} d && d.OrchardUntil > Day) score += .65f;
            score += ((site.Id*13 + (int)crop.Kind*17 + plot.Harvests*5) % 31) * .012f;
            if (score > best) { best = score; selected = crop.Kind; }
        }
        return selected;
    }

    private void WorkField(Building site, FarmPlot plot)
    {
        int n = site.Nation;
        plot.Workers = FieldCrew(site);
        void Begin(CropStage stage,string status)
        {
            plot.Stage = stage;
            plot.StageDay = Day;
            plot.Progress = 0;
            plot.Status = status;
        }
        float dt = 1f/Rules.SecondsPerDay;
        var plan = FoodPlan(n);
        switch (plot.Stage)
        {
            case CropStage.Fallow:
                if (Day >= plot.FallowUntil) Begin(CropStage.Prepare,"Fallow complete");
                return;
            case CropStage.Harvest:
                if (site.CropStock >= .001f)
                {
                    // A crew may already be carrying a load or waiting for
                    // space at a depot. Absence from the plot is not a vacancy.
                    plot.Status = plot.Workers > 0 ? "Harvesting and hauling" : "Ripe · awaiting pickup";
                    return;
                }
                plot.Last = plot.Crop;
                plot.Harvests++;
                if (plot.Soil < .37f && plan.Rotation && plan.Automation && plan.Farm &&
                    KnowsFood(n,4,"crop-rotation") && FoodDays(n,Population(n)) > 7)
                {
                    plot.FallowUntil = Day+2;
                    Begin(CropStage.Fallow,"Resting exhausted soil");
                }
                else Begin(CropStage.Prepare,"Ready to replant");
                return;
            case CropStage.Prepare:
                if (!KnowsFood(n,2,"cultivation")) { plot.Status = "Requires cultivation"; return; }
                if (plot.Selected == null && (!plan.Farm || !plan.Automation || State.Nations[n].Administration.Paused))
                { plot.Status = "Choose a crop or enable farming"; return; }
                if (plot.Workers == 0) { plot.Status = "Awaiting a field crew"; return; }
                int store = FieldStore(site);
                plot.Crop = ChooseCrop(site,plot,store);
                Begin(CropStage.Sow, "Preparing seedbeds");
                break;
        }
        var crop = CropRule.For(plot.Crop);
        float hands = Math.Min(1, (float)plot.Workers / crop.Hands);
        if (plot.Stage == CropStage.Sow)
        {
            if (hands == 0) { plot.Status = "Sowing needs workers"; return; }
            float need = Math.Max(0,crop.Seed - plot.SavedSeeds);
            if (need > .001f)
            {
                int depot = FieldStore(site);
                if (depot >= 0) plot.SavedSeeds += TakeFood(n,depot,FoodKind.Seeds,need);
                if (plot.SavedSeeds + .001f < crop.Seed)
                {
                    // Hand-selection from local volunteer plants costs a
                    // separate growing interval if no planting stock remains.
                    plot.Status = "Gathering seed from local plants";
                    plot.SavedSeeds += dt*hands*NaturalSoil(site);
                    return;
                }
            }
            plot.Status = "Sowing";
            plot.Progress += dt*hands*4*(FoodRules.FarmGear ? 1.2f : 1);
            if (plot.Progress < 1) return;
            plot.SavedSeeds = Math.Max(0,plot.SavedSeeds-crop.Seed);
            Begin(CropStage.Grow,"Growing");
            return;
        }
        float equipment = plot.MachineUntil > Day ? 1.27f : 1;
        float weather = HasAges ? FieldConditions(site) : CropWeather(site.Position);
        if (plot.Irrigated) weather = Math.Max(weather, .85f);
        float conditions = weather * FarmSeason(site.Position) * equipment *
            NearbyMonument(n,site.Position,BuildingKind.TerracedReservoir,1.18f) *
            (HasAges && Studies(n).SeedDeliveryUntil > Day ? 1.25f : 1);
        plot.Progress += dt*conditions*(.72f+.28f*hands)/crop.Days;
        if (plot.Progress >= .76f && plot.Stage == CropStage.Grow)
        { plot.Stage = CropStage.Ripen; plot.Status = "Ripening"; }
        if (plot.Progress < 1) return;
        float yield = crop.Yield * Suitability(site,plot,crop) * (.35f + .77f*plot.Soil) *
            (HasSeason && crop.Harvest == CurrentSeason ? 1.14f : 1);
        if (NearStock(n,site.Position,StockKind.Bees)) yield *= 1.15f;
        if (NearStock(n,site.Position,StockKind.Cattle, StockKind.Horses, StockKind.WaterBuffalo))
            yield *= Terrain.Height(site.Position)<3 ? 1.18f : 1.09f;
        if (KnowsFood(n,13,"precision-agriculture")) yield *= 1.08f;
        float seed = Math.Min(yield*.1f,crop.Seed*1.2f);
        plot.SavedSeeds += seed;
        plot.Yield = site.CropStock = Math.Max(0,yield-seed);
        float stress = (plot.Last == crop.Kind ? .17f : .09f) * (.35f+crop.Soil);
        if (FoodRules.Fertility > 0)
            plot.Soil = Math.Clamp(plot.Soil + (crop.Restores ? .16f : -stress*(FoodRules.Fertility==2?1.3f:1)),.15f,1);
        Begin(CropStage.Harvest,"Ready for harvest");
    }

    private void TendSoil(Building site, FarmPlot plot)
    {
        int id = site.Nation;
        var plan = FoodPlan(id);
        if (plot.Stage == CropStage.Fallow) plot.Soil = Math.Min(1,plot.Soil+.18f);
        else if (plot.Soil < NaturalSoil(site)) plot.Soil += .012f;
        if (plot.Workers == 0) return;
        if (plot.Project != null && ++plot.WorkDays >= 2)
        {
            if (plot.Project == FarmWorks.Machinery) plot.Mechanised = true;
            else plot.Irrigated = true;
            plot.WorkDays = 0;
            plot.Project = null;
        }
        if (plot.Mechanised && plot.MachineUntil <= Day && KnowsFood(id,9,"mechanised-farming"))
        {
            var at = BuildingEntrance(site);
            if ((HasLocalInventories ? AvailableNearby(id,Resource.Fuel,at) : State.Nations[id].Amount(Resource.Fuel)) >= 1)
            {
                SpendNear(id,Resource.Fuel,1,at);
                plot.MachineUntil = Day + 4;
            }
        }
        if (!plan.Automation || !plan.Farm || State.Nations[id].Administration.Paused) return;
        float extra = plot.SavedSeeds-CropRule.For(plot.Crop).Seed;
        if (extra>.001f && FieldStore(site) is int depot && depot>=0)
            plot.SavedSeeds -= PutFood(id,depot,FoodKind.Seeds,extra);
        if (plan.Build && plot.Project == null && Day % 6 == site.Id % 6)
        {
            if (!plot.Irrigated && Rain(site.Position)<.63f && State.Nations[id].Amount(Resource.Wood)>45)
                OrderFarmWorks(id, site.Id, FarmWorks.Irrigation);
            else if (!plot.Mechanised && State.Nations[id].Amount(Resource.Tools)>6 && State.Nations[id].Amount(Resource.Fuel)>5)
                OrderFarmWorks(id,site.Id,FarmWorks.Machinery);
        }
        if (!plan.AmendSoil || plot.Soil>.78f) return;
        int store = FieldStore(site);
        if (store < 0) return;
        foreach (var kind in new[]{FoodKind.Manure,FoodKind.Compost,FoodKind.Fertiliser})
        {
            float amount = TakeFood(id,store,kind,.65f);
            if (amount <= 0) continue;
            plot.Soil = Math.Min(1,plot.Soil + amount*(kind == FoodKind.Fertiliser ? .34f : .2f));
            break;
        }
    }
}
