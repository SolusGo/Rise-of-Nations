using static Sovereign.Core.FoodKind;
using F = Sovereign.Core.FoodFacility;
namespace Sovereign.Core;

// Each annex belongs to the depot where its inputs and products are stored.
public enum FoodFacility
{
    Hearth, Cache, DryingRack, Tannery, Granary, Jars, Mill, Butcher, Smokehouse, SaltWorks,
    Dairy, Bakery, OilPress, Cellar, Kitchen, Watermill, Preserves, FieldKitchen, Cannery,
    FertiliserPlant, ColdStore, Freezer, Greenhouse, Laboratory, Distribution, VerticalFarm,
    Cultures, Bioreactor, ClosedFarm, Fabricator
}
public enum FoodOrder { Automatic, Continuous, Target, Fixed, Reserve, Surplus, Expiring, Suspended }

public sealed record FoodAnnex(string Name, int Age, string? Technology, float Wood, float Stone,
    float Metal, int Seconds, string Use, bool Power = false)
{
    public Dictionary<Resource, float> Cost()
    {
        Dictionary<Resource, float> cost = [];
        if (Wood > 0) cost[Resource.Wood] = Wood;
        if (Stone > 0) cost[Resource.Stone] = Stone;
        if (Metal > 0) cost[Resource.Steel] = Metal;
        return cost;
    }
}

public sealed record FoodRecipe(string Id, FoodFacility Facility, FoodKind Output, float Yield, int Seconds,
    Resource? Material, float Cost, params (FoodKind Kind, float Amount)[] Inputs)
{
    public string Label => string.Join(" + ", Inputs.Select(i => $"{i.Amount:0.##} {FoodCatalog.Get(i.Kind).Name}")
        .Concat(Material is Resource m ? new[] { $"{Cost:0.##} {m}" } : [])) +
        $" → {Yield:0.##} {FoodCatalog.Get(Output).Name} · {Seconds}s";
}

public static class FoodWorks
{
    public static readonly IReadOnlyDictionary<FoodFacility, FoodAnnex> Facilities = new Dictionary<FoodFacility, FoodAnnex>
    {
        [F.Hearth] = new("Community hearth", 1, null, 0, 0, 0, 0, "Small batches cooked by the local community."),
        [F.Cache] = new("Lined cache", 1, null, 4, 1, 0, 4, "Dry insulated storage slows decay by a quarter."),
        [F.DryingRack] = new("Drying rack", 1, "hearthcraft", 6, 0, 0, 5, "Air-dry meat and fish without fuel."),
        [F.Tannery] = new("Hideworking bench", 1, "hideworking", 5, 1, 0, 5, "Cure recovered hides into leather."),
        [F.Granary] = new("Raised granary", 2, "village-silos", 12, 4, 0, 9, "Protect grains, flour and seeds against damp."),
        [F.Jars] = new("Pottery store", 2, "pottery", 3, 6, 0, 6, "Seal liquids, fruit and pickles in fired jars."),
        [F.Mill] = new("Hand mill & feed loft", 2, "cultivation", 7, 5, 0, 6, "Mill grain and prepare animal feed."),
        [F.Butcher] = new("Butcher & rendering shed", 2, "domestication", 7, 3, 0, 7, "Render fat and cook large meat batches."),
        [F.Smokehouse] = new("Smokehouse", 3, "charcoal-pits", 11, 6, 0, 9, "Burn wood to cure meat and fish."),
        [F.SaltWorks] = new("Rock salt works", 3, "quarry-tools", 8, 10, 0, 8, "Crush mineral stone for curing salt."),
        [F.Dairy] = new("Dairy & cheese workshop", 3, "domestication", 13, 6, 0, 10, "Churn milk and age cheese."),
        [F.Bakery] = new("Bakery", 3, "pottery", 10, 9, 0, 9, "Bake bread and grain dishes in larger batches."),
        [F.OilPress] = new("Oil press & sugar boiler", 3, "wheel", 10, 4, 0, 8, "Extract oils and refine sugar crops."),
        [F.Cellar] = new("Stone cellar", 4, "masonry", 7, 14, 0, 12, "Cool storage doubles shelf life for fresh food."),
        [F.Kitchen] = new("Public kitchen", 4, "market-days", 14, 8, 0, 10, "Turn meat, vegetables and grain into meals."),
        [F.Watermill] = new("Watermill", 4, "waterwheels", 18, 10, 0, 12, "Water-powered high-output flour milling near shore."),
        [F.Preserves] = new("Preservation workshop", 5, "glassmaking", 12, 9, 0, 10, "Bottle fruit, pickle vegetables and salt meat."),
        [F.FieldKitchen] = new("Provisioning kitchen", 6, "guilds", 15, 9, 0, 13, "Wrap preserved foods for campaigns and emergencies."),
        [F.Cannery] = new("Industrial cannery", 9, "mechanical-workshops", 14, 16, 4, 22, "Seal food in durable steel tins."),
        [F.FertiliserPlant] = new("Fertiliser plant", 9, "mechanised-farming", 12, 14, 4, 18, "Recover nutrients from manure and compost."),
        [F.ColdStore] = new("Refrigerated warehouse", 10, "refrigeration", 14, 16, 6, 22, "Refrigerate food and insulate departing loads.", true),
        [F.Freezer] = new("Blast freezer", 11, "refrigeration", 12, 14, 8, 22, "Freeze prepared meals. Cold mass bridges outages.", true),
        [F.Greenhouse] = new("Commercial greenhouse", 11, "farm-cooperatives", 17, 12, 6, 21, "Grow fresh vegetables under glass from seeds and compost.", true),
        [F.Laboratory] = new("Food safety laboratory", 12, "food-science", 10, 16, 8, 23, "Ferment produce and fortify packaged meals.", true),
        [F.Distribution] = new("Automated packing line", 13, "smart-dispatch", 8, 16, 9, 24, "Package large batches and accelerate processing.", true),
        [F.VerticalFarm] = new("Vertical hydroponics", 14, "autonomous-farms", 8, 16, 10, 26, "Grow food in stacked beds from seed and fertiliser.", true),
        [F.Cultures] = new("Algae & culture tanks", 14, "robotics", 9, 13, 8, 24, "Convert fertiliser and light into edible algae.", true),
        [F.Bioreactor] = new("Cultivated meat laboratory", 14, "automated-industry", 7, 16, 12, 26, "Grow protein and meat from algae and fat.", true),
        [F.ClosedFarm] = new("Closed-loop habitat farm", 15, "closed-farms", 6, 18, 14, 31, "Recycle compost in a sealed growing environment.", true),
        [F.Fabricator] = new("Nutrient fabricator", 16, "adaptive-fabrication", 5, 18, 18, 34, "Concentrate and assemble balanced meals.", true)
    };

    // Material quantities and yields are per completed batch. Processing is
    // directional: edible inputs cannot pass through a nutrition-gaining loop.
    public static readonly FoodRecipe[] Recipes =
    [
        new("roast-game",F.Hearth,CookedMeat,2,2,null,0,(GameMeat,2)),
        new("roast",F.Hearth,CookedMeat,2,2,null,0,(RawMeat,2)),
        new("poultry",F.Hearth,CookedMeat,2,2,null,0,(Poultry,2)),
        new("grill",F.Hearth,PreparedMeals,2,2,null,0,(Fish,2)),
        new("shellfish",F.Hearth,PreparedMeals,2,2,null,0,(Shellfish,2)),
        new("hand-grind",F.Hearth,Flour,2,3,null,0,(Wheat,2)),
        new("flatbread",F.Hearth,Bread,2,2,null,0,(Flour,2)),
        new("porridge",F.Hearth,PreparedMeals,2,3,null,0,(Barley,2)),
        new("steam-rice",F.Hearth,PreparedMeals,2,2,null,0,(Rice,2)),
        new("compost",F.Hearth,Compost,1,5,null,0,(OrganicWaste,3)),
        new("manure",F.Hearth,Compost,1,5,null,0,(Manure,3)),
        new("dry-game",F.DryingRack,DriedMeat,3,5,null,0,(GameMeat,3)),
        new("dry-meat",F.DryingRack,DriedMeat,3,5,null,0,(RawMeat,3)),
        new("dry-fish",F.DryingRack,DriedFish,3,5,null,0,(Fish,3)),
        new("tan",F.Tannery,Leather,2,5,null,0,(Hides,2)),
        new("mill",F.Mill,Flour,6,3,null,0,(Wheat,6)),
        new("barley",F.Mill,ProcessedGrain,5,4,null,0,(Barley,5)),
        new("polish-rice",F.Mill,ProcessedGrain,5,4,null,0,(Rice,5)),
        new("feed",F.Mill,AnimalFeed,4,3,null,0,(Fodder,4)),
        new("render",F.Butcher,CookingOil,3,3,null,0,(AnimalFat,3)),
        new("joint",F.Butcher,CookedMeat,7,3,Resource.Wood,.25f,(RawMeat,7)),
        new("smoke",F.Smokehouse,SmokedMeat,5,5,Resource.Wood,.5f,(RawMeat,5)),
        new("smoke-game",F.Smokehouse,SmokedMeat,5,5,Resource.Wood,.5f,(GameMeat,5)),
        new("smoke-fish",F.Smokehouse,SmokedFish,5,5,Resource.Wood,.5f,(Fish,5)),
        new("rock-salt",F.SaltWorks,Salt,3,5,Resource.Stone,2),
        new("cheese",F.Dairy,Cheese,4,4,null,0,(Milk,4)),
        new("churn",F.Dairy,Butter,3,3,null,0,(Milk,3)),
        new("bake",F.Bakery,Bread,8,3,Resource.Wood,.3f,(Flour,8)),
        new("grain-bowl",F.Bakery,PreparedMeals,5,3,null,0,(ProcessedGrain,5)),
        new("press",F.OilPress,CookingOil,5,4,null,0,(Oilseeds,5)),
        new("sugar",F.OilPress,Sugar,5,4,Resource.Wood,.3f,(SugarCrops,5)),
        new("stew",F.Kitchen,PreparedMeals,6,3,null,0,(RawMeat,2),(Vegetables,2),(ProcessedGrain,2)),
        new("watermill",F.Watermill,Flour,14,3,null,0,(Wheat,14)),
        new("salt",F.Preserves,SaltedMeat,5,4,null,0,(RawMeat,5),(Salt,1)),
        new("pickle",F.Preserves,PickledVegetables,6,4,null,0,(Vegetables,6),(Salt,1)),
        new("fruit",F.Preserves,PreservedFruits,6,4,null,0,(Fruits,6)),
        new("wild-fruit",F.Preserves,PreservedFruits,4,4,null,0,(WildFruits,4)),
        new("ration",F.FieldKitchen,MilitaryRations,4,4,Resource.Wood,.2f,(DriedMeat,2),(Bread,2)),
        new("sea-ration",F.FieldKitchen,MilitaryRations,4,4,Resource.Wood,.2f,(DriedFish,4)),
        new("field-ration",F.FieldKitchen,MilitaryRations,4,4,Resource.Wood,.2f,(SmokedMeat,4)),
        new("emergency",F.FieldKitchen,EmergencyFood,6,4,Resource.Wood,.3f,(SmokedFish,6)),
        new("tin",F.Cannery,CannedFood,10,4,Resource.Steel,.5f,(CookedMeat,10)),
        new("tin-veg",F.Cannery,CannedFood,10,4,Resource.Steel,.5f,(Vegetables,10)),
        new("enrich",F.FertiliserPlant,Fertiliser,4,4,Resource.Fuel,.25f,(Manure,6)),
        new("fertilise",F.FertiliserPlant,Fertiliser,3,4,Resource.Fuel,.25f,(Compost,3)),
        new("chill",F.ColdStore,RefrigeratedFood,8,2,null,0,(CookedMeat,8)),
        new("freeze",F.Freezer,FrozenFood,8,3,null,0,(PreparedMeals,8)),
        new("glasshouse",F.Greenhouse,Vegetables,12,5,Resource.Tools,.1f,(Compost,1),(Seeds,1)),
        new("ferment",F.Laboratory,FermentedFood,6,4,null,0,(Vegetables,6)),
        new("fortify",F.Laboratory,FortifiedMeals,10,4,null,0,(PackagedMeals,8),(CookingOil,2)),
        new("pack",F.Distribution,PackagedMeals,14,3,Resource.Wood,.4f,(PreparedMeals,14)),
        new("hydroponics",F.VerticalFarm,HydroponicProduce,20,4,Resource.Tools,.15f,(Fertiliser,1),(Seeds,1)),
        new("algae",F.Cultures,Algae,14,4,Resource.Tools,.2f,(Fertiliser,1)),
        new("protein",F.Bioreactor,SyntheticProtein,12,4,Resource.Tools,.12f,(Algae,12)),
        new("culture",F.Bioreactor,CultivatedMeat,10,4,Resource.Tools,.1f,(Algae,8),(AnimalFat,2)),
        new("habitat",F.ClosedFarm,HabitatFood,24,4,Resource.Tools,.25f,(Compost,2),(Seeds,1)),
        new("concentrate",F.Fabricator,NutrientConcentrates,20,3,Resource.Tools,.2f,(HydroponicProduce,20)),
        new("fabricate",F.Fabricator,FabricatedMeals,24,3,Resource.Tools,.2f,(NutrientConcentrates,20),(SyntheticProtein,4))
    ];
}
