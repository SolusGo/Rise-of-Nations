using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum WildRole { Hunt, Forage, Fish, Capture }
public enum WildAction { Grazing, Feeding, Resting, Drinking, Roaming, Fleeing, Defence, Pursuit, Migration, Swimming }
public enum HuntMode { Sustainable, Balanced, Intensive, Emergency, PredatorControl, Conservation }
public enum FishMode { Sustainable, Balanced, MaximumCatch, SeasonalClosure, ProtectedWaters, Aquaculture }
public enum WildRegion { Forest, Grassland, Steppe, Cold, Arid, Tropical, Highland, Marsh, Coast, Lake, Sea }
public enum WildForm { Rabbit, Bird, Duck, Deer, Goat, Boar, Horse, Bovine, Elephant, Bear, Dog, Cat, Crocodile, Bee, Fish, Shell }
public enum WildSpecies
{
    Rabbit, Hare, WildBird, Duck, Goose, Deer, Antelope, WildGoat, WildSheep, WildBoar, Kangaroo,
    Elk, Moose, Bison, Buffalo, WildCattle, WildHorse, Elephant, Mammoth, Wolf, Bear, Lion, Tiger, Crocodile, WildCat, Fox,
    RiverFish, LakeFish, CoastalFish, DeepWaterFish, Shellfish, Crustacean,
    Chicken, Donkey, Camel, WaterBuffalo, Llama, Alpaca, Reindeer, Bee
}

public sealed record WildTraits(WildForm Form, string Habitats, float Size, int Capacity, float Reproduction,
    float Speed, float Fear, float Aggression, float Meat, string? Domestic = null, bool Predator = false)
{
    public bool Aquatic => Form is WildForm.Fish or WildForm.Shell;
    public bool Dangerous => Aggression >= .45f || Size >= 1.6f;
    public int Crew => Size > 2 ? 3 : Size > 1.3f || Aggression > .6f ? 2 : 1;
    public float Water => Form is WildForm.Duck or WildForm.Crocodile ? 1 : Size * .25f;
    public float Health => Size * 3 + Aggression;
    public float Feed => Math.Max(.15f, Size * .5f);
    public bool Migratory => Form is WildForm.Deer or WildForm.Bovine or WildForm.Horse or WildForm.Duck or WildForm.Fish;
    public FoodKind Yield => Form switch
    {
        WildForm.Fish => FoodKind.Fish, WildForm.Shell => FoodKind.Shellfish, WildForm.Bee => FoodKind.Honey,
        WildForm.Duck or WildForm.Bird => FoodKind.Poultry, _ => FoodKind.GameMeat
    };
}

public static class Wildlife
{
    public static readonly IReadOnlyDictionary<WildSpecies, WildTraits> Species = Build();
    private static readonly IReadOnlyDictionary<StockKind, WildSpecies> DomesticModels = Species
        .Where(entry => entry.Value.Domestic != null).ToDictionary(entry => Enum.Parse<StockKind>(entry.Value.Domestic!),entry=>entry.Key);

    public static WildSpecies Model(StockKind kind) => kind==StockKind.Mules ? WildSpecies.Donkey : DomesticModels[kind];
    public static GameCue Voice(StockKind kind) => kind==StockKind.Dogs ? GameCue.DogBark : Voice(Model(kind));
    public static GameCue Voice(WildSpecies species) => species switch
    {
        WildSpecies.WildBird => GameCue.Songbird, WildSpecies.Chicken => GameCue.HenCluck,
        WildSpecies.Duck => GameCue.Waterfowl, WildSpecies.Goose => GameCue.GooseHonk,
        WildSpecies.WildBoar => GameCue.PigGrunt, WildSpecies.WildSheep => GameCue.Bleat,
        WildSpecies.WildGoat => GameCue.GoatCall, WildSpecies.Llama => GameCue.LlamaHum,
        WildSpecies.Alpaca => GameCue.AlpacaChirp, WildSpecies.WildCattle => GameCue.Lowing,
        WildSpecies.WaterBuffalo or WildSpecies.Buffalo or WildSpecies.Bison => GameCue.BuffaloSnort,
        WildSpecies.Reindeer => GameCue.ReindeerClick,
        WildSpecies.Elk or WildSpecies.Moose => GameCue.StagCall,
        WildSpecies.Elephant or WildSpecies.Mammoth => GameCue.ElephantTrumpet,
        WildSpecies.WildHorse => GameCue.Whinny, WildSpecies.Donkey => GameCue.DonkeyBray,
        WildSpecies.Camel => GameCue.CamelGrumble, WildSpecies.Bee => GameCue.BeeHum,
        WildSpecies.Wolf => GameCue.Howl, WildSpecies.Fox => GameCue.FoxYelp,
        WildSpecies.Tiger => GameCue.TigerChuff, WildSpecies.Lion => GameCue.LionRoar,
        WildSpecies.WildCat or WildSpecies.Bear or WildSpecies.Crocodile => GameCue.Growl,
        WildSpecies.Deer or WildSpecies.Antelope => GameCue.Hooves,
        _ => GameCue.Splash
    };
    private static Dictionary<WildSpecies, WildTraits> Build()
    {
        Dictionary<WildSpecies, WildTraits> all = [];
        // Region letters follow WildRegion. Numbers are adult size, carrying capacity,
        // fractional daily recruitment, speed, alert radius, aggression and carcass weight.
        void Add(WildSpecies kind, WildForm shape, string zones, float size, int cap, float births, float speed, float alert,
            float risk, float meat, string? tame = null, bool predator = false) =>
            all.Add(kind, new(shape, zones, size, cap, births, speed, alert, risk, meat, tame, predator));
        Add(WildSpecies.Rabbit,WildForm.Rabbit,"FGS",.29f,32,.25f,1.7f,3,0,3);
        Add(WildSpecies.Hare,WildForm.Rabbit,"GSC",.34f,25,.20f,1.9f,4,0,4);
        Add(WildSpecies.WildBird,WildForm.Bird,"FGTM",.24f,30,.23f,1.3f,3,0,3);
        Add(WildSpecies.Duck,WildForm.Duck,"M",.38f,20,.18f,1.1f,2,0,5,"Ducks");
        Add(WildSpecies.Goose,WildForm.Duck,"M",.46f,20,.15f,1,2,.13f,6,"Geese");
        Add(WildSpecies.Deer,WildForm.Deer,"FG",.92f,18,.12f,1.4f,5,.03f,11);
        Add(WildSpecies.Antelope,WildForm.Deer,"AS",.9f,18,.13f,2,5,.02f,10);
        Add(WildSpecies.WildGoat,WildForm.Goat,"HS",.7f,14,.14f,1.1f,4,.1f,8,"Goats");
        Add(WildSpecies.WildSheep,WildForm.Goat,"HG",.76f,15,.14f,1,3,0,8,"Sheep");
        Add(WildSpecies.WildBoar,WildForm.Boar,"FT",.82f,12,.11f,1,2,.57f,13,"Pigs");
        Add(WildSpecies.Kangaroo,WildForm.Rabbit,"AS",.87f,16,.11f,1.5f,4,.24f,9);
        Add(WildSpecies.Elk,WildForm.Deer,"FC",1.15f,14,.10f,1.4f,4,.28f,14);
        Add(WildSpecies.Moose,WildForm.Deer,"CM",1.46f,9,.09f,1,3,.55f,25);
        Add(WildSpecies.Bison,WildForm.Bovine,"GS",1.56f,17,.08f,1,2,.6f,34);
        Add(WildSpecies.Buffalo,WildForm.Bovine,"T",1.51f,16,.09f,1,2,.72f,30);
        Add(WildSpecies.WildCattle,WildForm.Bovine,"GS",1.34f,15,.12f,1,3,.33f,23,"Cattle");
        Add(WildSpecies.WildHorse,WildForm.Horse,"GS",1.21f,14,.11f,1.8f,5,.25f,16,"Horses");
        Add(WildSpecies.Elephant,WildForm.Elephant,"T",2.4f,8,.045f,.7f,2,.78f,58);
        Add(WildSpecies.Mammoth,WildForm.Elephant,"C",2.7f,9,.045f,.75f,3,.77f,75);
        Add(WildSpecies.Wolf,WildForm.Dog,"FCS",.72f,6,.08f,1.9f,3,.57f,6,"Dogs",true);
        Add(WildSpecies.Bear,WildForm.Bear,"FC",1.35f,4,.07f,1,2,.8f,15,null,true);
        Add(WildSpecies.Lion,WildForm.Cat,"ST",1.12f,6,.09f,1.7f,3,.76f,11,null,true);
        Add(WildSpecies.Tiger,WildForm.Cat,"T",1.15f,4,.07f,1.6f,3,.79f,12,null,true);
        Add(WildSpecies.Crocodile,WildForm.Crocodile,"M",1.04f,7,.09f,1,2,.79f,12,null,true);
        Add(WildSpecies.WildCat,WildForm.Cat,"FH",.67f,5,.08f,1.8f,4,.44f,6,null,true);
        Add(WildSpecies.Fox,WildForm.Dog,"FGC",.48f,6,.1f,1.6f,4,.12f,4,null,true);
        Add(WildSpecies.RiverFish,WildForm.Fish,"L",.45f,88,.16f,1.2f,0,0,1);
        Add(WildSpecies.LakeFish,WildForm.Fish,"L",.49f,112,.17f,.76f,0,0,1);
        Add(WildSpecies.CoastalFish,WildForm.Fish,"W",.5f,122,.17f,.94f,0,0,1);
        Add(WildSpecies.DeepWaterFish,WildForm.Fish,"D",.8f,210,.14f,1.6f,0,0,1);
        Add(WildSpecies.Shellfish,WildForm.Shell,"WL",.31f,50,.10f,0,0,0,1);
        Add(WildSpecies.Crustacean,WildForm.Shell,"W",.38f,54,.11f,.35f,0,0,1);
        Add(WildSpecies.Chicken,WildForm.Bird,"FGT",.43f,20,.20f,.8f,2,0,4,"Chickens");
        Add(WildSpecies.Donkey,WildForm.Horse,"AH",.93f,12,.10f,1,3,.13f,12,"Donkeys");
        Add(WildSpecies.Camel,WildForm.Horse,"A",1.38f,12,.08f,1,3,.19f,22,"Camels");
        Add(WildSpecies.WaterBuffalo,WildForm.Bovine,"M",1.41f,14,.1f,.9f,2,.45f,23,"WaterBuffalo");
        Add(WildSpecies.Llama,WildForm.Goat,"H",.94f,14,.12f,.8f,3,.15f,10,"Llamas");
        Add(WildSpecies.Alpaca,WildForm.Goat,"H",.75f,14,.13f,1,3,.09f,9,"Alpacas");
        Add(WildSpecies.Reindeer,WildForm.Deer,"C",1.05f,18,.1f,1.3f,4,.1f,14,"Reindeer");
        Add(WildSpecies.Bee,WildForm.Bee,"FGT",.14f,14,.16f,0,1,.1f,2,"Bees");
        return all;
    }
}

public sealed class WildGroup
{
    public int Id { get; set; }
    public WildSpecies Species { get; set; }
    public FoodKind? Plant { get; set; }
    public WildRegion Region { get; set; }
    public Point Home { get; set; }
    public Point Position { get; set; }
    public Point? Beach { get; set; }
    public float Heading { get; set; }
    public int Count { get; set; }
    public int Capacity { get; set; }
    public int Change { get; set; }
    public float Recruitment { get; set; }
    public float Pressure { get; set; }
    public int LastLoss { get; set; }
    public int LastMeal { get; set; }
    public int LastCount { get; set; }
    public WildAction Action { get; set; }
    public float Carrion { get; set; }
    public int Claim { get; set; }
    public Point KillSite { get; set; }
    public int KillDay { get; set; }
    public List<int>? Crew { get; set; }
    [JsonIgnore] public WildTraits Traits => Wildlife.Species[Species];
    [JsonIgnore] public WildRole Role => Plant.HasValue ? WildRole.Forage : Traits.Aquatic ? WildRole.Fish : WildRole.Hunt;
    [JsonIgnore] public string Name => Plant is { } food ? FoodCatalog.Get(food).Name : Species.ToString();
}

public sealed class WildZone
{
    public int Id { get; set; }
    public WildRole Role { get; set; }
    public Point Low { get; set; }
    public Point High { get; set; }
    public int Workers { get; set; } = 1;
    public int Minimum { get; set; } = 2;
    public int Quota { get; set; } = 8;
    public int Today { get; set; }
    public int Distance { get; set; } = 75;
    public bool Dangerous { get; set; }
    public bool Protected { get; set; }
    public bool Suspended { get; set; }
    public WildSpecies? Only { get; set; }
    public FoodKind? Prefer { get; set; }
    public int Rank { get; set; }
    public float BuildSeconds { get; set; }
    public Point? Site { get; set; }
    public bool Contains(Point p) => p.X >= Low.X && p.Y >= Low.Y && p.X <= High.X && p.Y <= High.Y;
}

public sealed partial class FoodPolicy
{
    public HuntMode Hunting { get; set; }
    public FishMode Fishing { get; set; }
    public List<WildZone> Grounds { get; set; } = [];
    public int NextGround { get; set; } = 1;
    public int Hunts { get; set; }
    public int Landings { get; set; }
    public int FishStocked { get; set; }
    public int ShellfishStocked { get; set; }
    public int FishFeed { get; set; }
    public int Foraged { get; set; }
    public int WildLosses { get; set; }
    public float WildDistance { get; set; }
    public float WildDelivered { get; set; }
}

public sealed partial class FoodWorld
{
    public List<WildGroup> Wildlife { get; set; } = [];
}

public sealed class WildTask
{
    public WildRole Role { get; set; }
    public int Target { get; set; }
    public int Zone { get; set; }
    public bool Directed { get; set; }
    public int Started { get; set; }
    public float Progress { get; set; }
    public Point? Boat { get; set; }
    public Point Launch { get; set; }
    public float Catch { get; set; }
    public bool Caught { get; set; }
    public WildTask Copy() => (WildTask)MemberwiseClone();
}
