using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum FoodKind
{
    Berries, WildFruits, Nuts, Roots, Mushrooms, WildVegetables, Honey,
    WildEggs, RawMeat, GameMeat, Poultry, Fish, Shellfish, Milk,
    Eggs, AnimalFat, Wheat, Barley, Rice, Maize, Potatoes,
    Vegetables, Fruits, Beans, Legumes, Oilseeds, SugarCrops, Flour,
    Bread, CookedMeat, SmokedMeat, DriedMeat, SaltedMeat, DriedFish, SmokedFish,
    Cheese, Butter, CookingOil, PreservedFruits, PickledVegetables, PreparedMeals, Sugar,
    CannedFood, PackagedMeals, RefrigeratedFood, FrozenFood, ProcessedGrain, EmergencyFood, FortifiedMeals,
    MilitaryRations, HydroponicProduce, Algae, CultivatedMeat, SyntheticProtein, FermentedFood, NutrientConcentrates,
    FabricatedMeals, HabitatFood, Hides, Leather, Fur, Wool, Feathers,
    Bones, Horns, Ivory, Beeswax, Manure, AnimalFeed, Fodder,
    Compost, OrganicWaste, Salt, Seeds, Fertiliser, Provisions
}
public enum FoodGroup { Wild, Animal, Farm, Prepared, Industrial, Advanced, Materials, Legacy }
[Flags] public enum Diet { None=0, Staple=1, Protein=2, Produce=4, Fat=8 }
public enum FoodComplexity { Classic, Simplified, Standard, Advanced, Realistic }
public enum FoodDistribution { Balanced, CiviliansFirst, MilitaryFirst, EqualRations, Emergency, VulnerableFirst }
public enum FoodTrade { Surplus, Free, Protect, ExportBan, Import }
public enum FoodFocus { Balanced, Hunting, Fishing, Crops, Livestock, Preservation }
public sealed record FoodSettings
{
    public FoodComplexity Complexity { get; init; } = FoodComplexity.Standard;
    public float Density {get;init;}=1;
    public float Predators {get;init;}=1;
    public float Reproduction {get;init;}=1;
    public float Pressure {get;init;}=1;
    public float Spoilage {get;init;}=1;
    public float Seasons {get;init;}=1;
    public float Disasters {get;init;}=1;
    public float Severity {get;init;}=1;
    public float Hunger {get;init;}=1;
    public float StartingFood {get;init;}=1;
    public bool Regional {get;init;}=true;
    public bool Mammoths {get;init;}
    public bool Migration {get;init;}=true;
    public bool PermanentExtinction {get;init;}
    public bool Recolonise {get;init;}=true;
    public bool StartingLivestock {get;init;}
    public bool StartingSeeds {get;init;}=true;
    public bool HuntingGear {get;init;}
    public bool FarmGear {get;init;}
    public bool Protection {get;init;}=true;
    public int Fertility {get;init;}=1;
    public int Livestock {get;init;}=1;
    public bool Automatic {get;init;}=true;
    public FoodFocus Focus {get;init;}

    public static FoodSettings Preset(int id) => id switch
    {
        0=>new(){Complexity=FoodComplexity.Classic},
        2=>new(){Complexity=FoodComplexity.Advanced, Density=.75f, Predators=1.6f, StartingFood=.55f, Hunger=1.4f, Seasons=1.6f, Disasters=1.5f, Protection=false},
        3=>new(){Complexity=FoodComplexity.Simplified,Density=2,Predators=.4f,StartingFood=2,StartingLivestock=true,Spoilage=.5f,Hunger=.65f,Reproduction=1.5f},
        4=>new(){Complexity=FoodComplexity.Realistic,Pressure=1.4f,Spoilage=1.4f,Seasons=1.4f,Fertility=2,Livestock=2,Reproduction=.8f},
        5=>new(){Regional=false,Mammoths=true,HuntingGear=true,FarmGear=true,StartingLivestock=true,Disasters=0},
        _=>new()
    };
}
public sealed record FoodDefinition(FoodKind Kind,string Name,FoodGroup Group,float Life,Diet Diet,bool Edible,
    float Price,int Age,string Icon,float Weight,bool Military)
{
    public float Nutrition => Edible ? 1 : 0;
    public string Preparation => Edible ? "Ready to eat" : Group==FoodGroup.Materials ? "Material" :
        Kind is FoodKind.Wheat or FoodKind.Barley or FoodKind.Rice ? "Mill or cook" :
        Kind is FoodKind.Oilseeds or FoodKind.SugarCrops ? "Press or refine" : "Cook before eating";
}
public static class FoodCatalog
{
    public static readonly FoodDefinition[] All = Enum.GetValues<FoodKind>().Select(Define).ToArray();
    public static FoodDefinition Get(FoodKind kind)=>All[(int)kind];
    public static string Label(object value) => System.Text.RegularExpressions.Regex.Replace(value.ToString()!, "(?<=[a-z])([A-Z])", " $1");
    private static FoodDefinition Define(FoodKind k)
    {
        FoodGroup g=k switch { <= FoodKind.WildEggs=>FoodGroup.Wild, <= FoodKind.AnimalFat=>FoodGroup.Animal,
            <= FoodKind.SugarCrops=>FoodGroup.Farm, <=FoodKind.Sugar=>FoodGroup.Prepared, <=FoodKind.MilitaryRations=>FoodGroup.Industrial,
            <=FoodKind.HabitatFood=>FoodGroup.Advanced, FoodKind.Provisions=>FoodGroup.Legacy,_=>FoodGroup.Materials };
        bool edible=g!=FoodGroup.Materials && k is not (FoodKind.RawMeat or FoodKind.GameMeat or FoodKind.Poultry or FoodKind.Fish or FoodKind.Shellfish
            or FoodKind.Wheat or FoodKind.Barley or FoodKind.Rice or FoodKind.Oilseeds or FoodKind.SugarCrops or FoodKind.Flour);
        float life=k switch {
            FoodKind.Fish or FoodKind.Shellfish=>2.5f, FoodKind.RawMeat or FoodKind.GameMeat or FoodKind.Milk or FoodKind.Poultry=>3,
            FoodKind.Berries or FoodKind.Mushrooms or FoodKind.CookedMeat=>6, FoodKind.Fruits or FoodKind.WildFruits or FoodKind.Vegetables or FoodKind.Bread or FoodKind.WildVegetables=>9,
            FoodKind.Wheat or FoodKind.Barley or FoodKind.Rice or FoodKind.Flour or FoodKind.Honey or FoodKind.Oilseeds or FoodKind.Sugar or FoodKind.ProcessedGrain=>72,
            FoodKind.SmokedFish or FoodKind.SmokedMeat or FoodKind.DriedFish or FoodKind.DriedMeat or FoodKind.SaltedMeat or FoodKind.PickledVegetables or FoodKind.PreservedFruits=>42,
            FoodKind.FrozenFood or FoodKind.RefrigeratedFood=>8,FoodKind.Provisions=>45,
            _=>g switch { FoodGroup.Materials=>0,FoodGroup.Industrial=>120,FoodGroup.Advanced=>65,FoodGroup.Farm=>24,_=>15 }};
        var diet=k switch {
            FoodKind.PreparedMeals or FoodKind.FortifiedMeals or FoodKind.FabricatedMeals or FoodKind.HabitatFood=>Diet.Staple|Diet.Protein|Diet.Produce|Diet.Fat,
            FoodKind.AnimalFat or FoodKind.Butter or FoodKind.CookingOil=>Diet.Fat,
            FoodKind.Nuts or FoodKind.Cheese or FoodKind.Milk=>Diet.Protein|Diet.Fat,
            FoodKind.Beans or FoodKind.Legumes or FoodKind.WildEggs or FoodKind.MilitaryRations or FoodKind.SyntheticProtein or FoodKind.CultivatedMeat=>Diet.Protein,
            >=FoodKind.RawMeat and <=FoodKind.Eggs or >=FoodKind.CookedMeat and <=FoodKind.SmokedFish=>Diet.Protein,
            FoodKind.Berries or FoodKind.WildFruits or FoodKind.Mushrooms or FoodKind.WildVegetables or FoodKind.Vegetables or FoodKind.Fruits or FoodKind.HydroponicProduce or FoodKind.PreservedFruits or FoodKind.PickledVegetables=>Diet.Produce,
            _=>g==FoodGroup.Materials ? Diet.None : Diet.Staple };
        int age=g switch { FoodGroup.Farm=>2, FoodGroup.Industrial=>9, FoodGroup.Advanced=>14, _=>1 };
        float price=age*.09f+(edible?1:.55f)+(diet.HasFlag(Diet.Protein)?.36f:0);
        return new(k,Label(k),g,life,diet,edible,price,age,g switch{FoodGroup.Animal=>"tent",FoodGroup.Prepared=>"home",FoodGroup.Industrial=>"factory",FoodGroup.Advanced=>"compass",FoodGroup.Materials=>"market",_=>"Food"},
            life>=40?.7f:1,edible&&life>=20);
    }
}

public sealed class FoodLot
{
    public FoodKind Kind {get;set;}
    public float Amount {get;set;}
    public float Freshness {get;set;}=1;
    public int Origin {get;set;}
}
public sealed class FoodStore
{
    public int Nation {get;set;}
    public int Site {get;set;}
    public List<FoodLot> Lots {get;set;}=[];
    public float Edible {get;set;}
    public float Bulk {get;set;}
}
public sealed record FoodSample(int Day,float Edible,int People,float Made,float Eaten,float Waste,float Imports,float Exports,float Variety);
public sealed partial class FoodPolicy
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool PausedByPlayer {get;set;}
    public Diet LastMenu {get;set;}
    public bool Automation {get;set;}=true;
    public bool Hunt {get;set;}=true;
    public bool Forage {get;set;}=true;
    public bool Fish {get;set;}=true;
    public bool Herd {get;set;}=true;
    public bool Farm {get;set;}=true;
    public bool Process {get;set;}=true;
    public bool Preserve {get;set;}=true;
    public bool Build {get;set;}=true;
    public bool Distribute {get;set;}=true;
    public bool Military {get;set;}=true;
    public FoodDistribution Distribution {get;set;}
    public FoodTrade Trade {get;set;}
    public FoodFocus Focus {get;set;}
    public int ReserveDays {get;set;}=30;
    public int ArmyDays {get;set;}=3;
    public bool ReleaseReserve {get;set;}=true;
    public int EmergencyDays {get;set;}=2;
    public float Waste {get;set;}
    public float Preserved {get;set;}
    public float Service {get;set;}
    public float Imports {get;set;}
    public float Exports {get;set;}
    public float Variety {get;set;}
    public Diet Served {get;set;}
    public int CrisisUntil {get;set;}
    public string Crisis {get;set;}="";
    public int LastRelief {get;set;}
    public List<FoodSample> History {get;set;}=[];
}
public sealed partial class FoodWorld
{
    public Dictionary<int,FoodStore> Stores {get;set;}=[];
    public Dictionary<int,FoodPolicy> Plans {get;set;}=[];
}
