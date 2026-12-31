using E = Sovereign.Core.NationEffect;
using R = Sovereign.Core.Resource;
using static Sovereign.Core.ProgrammeGoal;

namespace Sovereign.Core;

// All tests read a closed daily account or a small national register. No
// path searches, world scans or synthetic work orders to meet a target.
public enum ProgrammeGoal
{
    Meals, Harvest, Woodcutting, Quarries, Foundries, Workshops, Sales, Deliveries,
    Homes, BuildingSupply, FoodStores, Army, Veterans, Guard, Schools, Science, Service,
    Assembly, Province, Wages, Thrift, Trust, Cabinet, Morale, Neighbours, Docks,
    Voyage, Land, Care, Rivalry, NightShift, Patience, League, Climb, Independence
}

public sealed record SeatPlatform(string Name,int Primary,int Alternative,int LongTerm,ProgrammeGoal Goal)
{
    // Measures are ordinary laws. The legislature still decides by its own
    // franchise. Each category can pursue a second field after its first win.
    public static SeatPlatform For(int number)=>number switch
    {
        <1 or >765=>throw new ArgumentOutOfRangeException(nameof(number)),
        <=25=>new("Endow the royal archives",82,54,90,Trust),
        <=55=>new("Publish the public accounts",89,81,86,Assembly),
        <=80=>new("Review the chain of command",34,35,39,Guard),
        <=100=>new("A wage for every shift",23,22,100,Wages),
        <=120=>new("Protect the common pastures",13,18,76,Land),
        <=135=>new("Keep the manors supplied",44,12,67,FoodStores),
        <=165=>new("Open the parish kitchens",7,21,45,Meals),
        <=190=>new("Bring the veterans home",32,30,33,Veterans),
        <=225=>new("Secure the weekly payroll",22,26,94,Wages),
        <=240=>new("Cover the public debt",89,1,67,Thrift),
        <=265=>new("Keep the laboratories funded",59,28,95,Science),
        <=280=>new("Open the classrooms",51,54,85,Schools),
        <=290=>new("Extend district care",57,55,53,Care),
        <=310=>new("Protect the seed harvest",41,50,43,Harvest),
        <=330=>new("Supply the workshops",92,9,93,Workshops),
        <=350=>new("Maintain the freight network",27,62,63,Deliveries),
        <=380=>new("Open the training grounds",58,30,87,League),
        <=400=>new("Host a ranked season",58,26,86,League),
        <=425=>new("Fund the public arts",82,90,86,Morale),
        <=440=>new("Defend independent reporting",81,89,86,Assembly),
        <=465=>new("Keep civilian tables supplied",47,50,43,Meals),
        <=485=>new("Protect the caravan trade",70,61,26,Sales),
        <=500=>new("Maintain a trusted inner circle",8,28,95,Cabinet),
        <=515=>new("Maintain mobile supply camps",13,70,67,Deliveries),
        <=535=>new("Protect the pilot stations",65,64,61,Docks),
        <=550=>new("Restore the watersheds",75,71,72,Land),
        <=565=>new("Give the districts a voice",88,23,81,Province),
        <=580=>new("Guarantee civic housing",11,17,55,Homes),
        <=595=>new("Enforce the production quota",98,20,94,Foundries),
        <=625=>new("Preserve the ancestral orders",82,15,90,Service),
        <=655=>new("Fund frontier science",8,59,96,Science),
        <=695=>new("Win a personal mandate",90,60,81,Trust),
        <=715=>new("Open the information commons",54,81,95,Schools),
        <=735=>new("Provide community meeting space",58,82,54,Neighbours),
        _=>new("Put the experiment to a vote",80,60,100,Rivalry)
    };

    public static ProgrammeGoal Challenge(TraitSynergy pair)=>pair.First switch
    {
        NationTrait.Militaristic when pair.Second==NationTrait.VeteranCulture=>Veterans,
        NationTrait.FamilyOriented when pair.Second==NationTrait.AgriculturalInnovation=>Harvest,
        NationTrait.CompetitiveGamingCulture when pair.Second==NationTrait.RidiculouslyCompetitive=>League,
        NationTrait.ScientificMethod when pair.Second==NationTrait.AntEnthusiasts=>Science,
        NationTrait.ClimbingEnthusiasts when pair.Second==NationTrait.UnderdogMentality=>Climb,
        NationTrait.StrategicPatience when pair.Second==NationTrait.DefensiveSpecialists=>Patience,
        NationTrait.NightOwls when pair.Second==NationTrait.IndustrialExpertise=>NightShift,
        NationTrait.Resourceful when pair.Second==NationTrait.LowWaste=>Workshops,
        NationTrait.Isolationist when pair.Second==NationTrait.SelfSufficient=>Independence,
        NationTrait.MainCharacterSyndrome when pair.Second==NationTrait.HeroWorship=>Rivalry,
        _=>Target(pair.Effect)
    };

    // A sponsor may instead pledge the sponsoring institution's charter
    // goal. The default for each of the 100 statutes is its policy outcome.
    public static ProgrammeGoal LawTarget(int bill)=>bill switch
    {
        1 or 3 or 10 or 22 or 23 or 92 or 100=>Wages,
        2 or 6 or 26 or 68 or 70=>Sales,
        4 or 89=>Thrift,
        5 or 74=>Quarries,
        7 or 15 or 82 or 90=>Service,
        8 or 28 or 59 or 80 or 85 or 95 or 96=>Science,
        9 or 76=>Woodcutting,
        11 or 12 or 14 or 16 or 17 or 19 or 29 or 56=>Homes,
        13 or 18 or 46 or 71 or 72 or 75 or 78=>Land,
        20 or 39 or 69=>BuildingSupply,
        21 or 25 or 52 or 53 or 55 or 57 or 73 or 77 or 79=>Care,
        24 or 94=>NightShift,
        27 or 48 or 62 or 63 or 66=>Deliveries,
        30 or 32=>Veterans,
        31 or 33 or 34 or 37 or 40 or 99=>Army,
        35 or 36=>Guard,
        38 or 61 or 65=>Voyage,
        41 or 44 or 50 or 97=>Harvest,
        42 or 45 or 47 or 49=>Meals,
        43 or 67=>FoodStores,
        51 or 54=>Schools,
        58=>League,
        60 or 84 or 87=>Morale,
        64=>Docks,
        81 or 86=>Assembly,
        83=>Cabinet,
        88=>Province,
        91=>Foundries,
        93=>Workshops,
        98=>Independence,
        _=>throw new ArgumentOutOfRangeException(nameof(bill))
    };

    public static ProgrammeGoal Target(E effect)=>effect switch
    {
        E.Food=>Meals, E.Harvest or E.FarmBuilding=>Harvest, E.Foraging=>Land,
        E.Housebuilding or E.Growth=>Homes, E.CivicBuilding=>Service,
        E.Timber=>Woodcutting, E.Quarrying=>Quarries, E.IronMining=>Foundries,
        E.Storage=>FoodStores, E.Industry=>Workshops, E.Materials=>BuildingSupply,
        E.Research=>Science, E.Hauling or E.Roadworks=>Deliveries, E.Trade=>Sales,
        E.Sailing=>Voyage, E.Shipbuilding=>Docks, E.Happiness=>Morale, E.Influence=>Assembly,
        E.Fortification or E.TowerDamage=>Guard, E.Scouting=>Province, E.Recovery=>Care,
        E.Upkeep=>Thrift, E.TaxDiscontent=>Wages, E.Construction or E.Repairs=>BuildingSupply,
        E.Training or E.Infantry or E.Archery or E.Damage or E.Siege or E.March=>Army,
        _=>throw new ArgumentOutOfRangeException(nameof(effect))
    };

    public static string Requirement(ProgrammeGoal goal)=>goal switch
    {
        Meals=>"Feed at least 99% of the population",
        Harvest=>"Produce food and feed at least 98% of the population",
        Woodcutting=>"Produce at least three wood",
        Quarries=>"Produce at least two stone",
        Foundries=>"Produce iron, steel or tools",
        Workshops=>"Produce tools, textiles, steel or fuel",
        Sales=>"Earn at least five gold in market income",
        Deliveries=>"Produce wood or stone and keep wages current",
        Homes=>"House at least nine in ten adults",
        BuildingSupply=>"Produce both wood and stone",
        FoodStores=>"Store two units of food per adult",
        Army=>"Have a serving officer constituency and meet payroll",
        Veterans=>"Have a civilian veteran and meet payroll",
        Guard=>"Keep the capital and reach 65 security",
        Schools=>"Have an education minister or a scholarship constituency",
        Science=>"Pursue queued research, employ a research minister or keep both Research Collective circles productive",
        Service=>"Operate the national institution",
        Assembly=>"Keep two organised political interests and 50% approval",
        Province=>"Reach 60 regional loyalty",
        Wages=>"Pay the full wage bill without arrears",
        Thrift=>"Hold the treasury reserve and meet payroll",
        Trust=>"Reach 60 trust and 60 legitimacy",
        Cabinet=>"Keep two ministers and reach a cabinet rating of 55",
        Morale=>"Reach 60 average mood",
        Neighbours=>"House all adults and maintain 98% meal coverage",
        Docks=>"Produce wood and earn market income",
        Voyage=>"Earn market income or maintain a naval expedition",
        Land=>"Produce food without leaving any adult hungry",
        Care=>"Have no hungry adults and maintain 55 average mood",
        Rivalry=>"Keep two competing factions with at least two members apiece",
        NightShift=>"Make industrial goods while keeping average mood at 55",
        Patience=>"Defend the capital with 60 security and keep the treasury reserve",
        League=>"Take a government decision today or yesterday and keep 55% approval",
        Climb=>"Raise trust at least three points from the opening level, up to 100",
        Independence=>"Produce food and timber while maintaining 99% meal coverage",
        _=>throw new ArgumentOutOfRangeException(nameof(goal))
    };
}

public sealed partial class Simulation
{
    internal bool GoalMet(Nation n,ProgrammeGoal goal,int openingTrust)
    {
        var s=n.Seat;var c=s.Census;
        if(c.Adults==0 || n.SeatLostDay>0 || n.Exile!=null || n.AbsorbedBy!=null)return false;
        var poll=s.Polls.Count>0?s.Polls[^1]:null;
        bool Paid()=>n.Money.LastPayroll>0 && n.MissedPay is not {Count:>0};
        float Made(R resource)=>n.Production[(int)resource];
        bool Goods()=>Made(R.Tools)>0 || Made(R.Steel)>0 || Made(R.Textiles)>0 || Made(R.Fuel)>0;
        return goal switch
        {
            ProgrammeGoal.Meals=>n.MealCoverage>=.99f,
            ProgrammeGoal.Harvest=>Made(R.Food)>0 && n.MealCoverage>=.98f,
            ProgrammeGoal.Woodcutting=>Made(R.Wood)>=3,
            ProgrammeGoal.Quarries=>Made(R.Stone)>=2,
            ProgrammeGoal.Foundries=>Made(R.Iron)>0 || Made(R.Steel)>0 || Made(R.Tools)>0,
            ProgrammeGoal.Workshops=>Goods(),
            ProgrammeGoal.Sales=>n.Money.LastMarketIncome>=5,
            ProgrammeGoal.Deliveries=>(Made(R.Wood)>0 || Made(R.Stone)>0) && Paid(),
            ProgrammeGoal.Homes=>10L*c.Unhoused<=c.Adults,
            ProgrammeGoal.BuildingSupply=>Made(R.Wood)>0 && Made(R.Stone)>0,
            ProgrammeGoal.FoodStores=>n.Amount(R.Food)>=2f*c.Adults,
            ProgrammeGoal.Army=>c.Members[(int)PoliticalInterest.Officers]>0 && Paid(),
            ProgrammeGoal.Veterans=>c.Veterans>0 && Paid(),
            ProgrammeGoal.Guard=>poll?.Security>=65,
            ProgrammeGoal.Schools=>n.Ministry.Cabinet.ContainsKey(Portfolio.Education) || c.Members[(int)PoliticalInterest.Scholarship]>0,
            ProgrammeGoal.Science=>(n.Research.Queue.Count>0 && !n.Research.Paused) ||
                n.Ministry.Cabinet.ContainsKey(Portfolio.Research) ||
                s.Number==241 && s.Read("risk")<4 && s.Read("split")>0 && s.Read("split")<s.Read("fellows") &&
                (s.Read("soil")>0 && s.Read("structures")>0 || s.Read("days")>0 && s.Read("projects")>0),
            ProgrammeGoal.Service=>s.Project is {Active:true},
            ProgrammeGoal.Assembly=>s.Factions.Count>=2 && n.Ministry.Approval>=50,
            ProgrammeGoal.Province=>poll?.Regions>=60,
            ProgrammeGoal.Wages=>Paid(),
            ProgrammeGoal.Thrift=>n.Treasury>=s.Reserve && Paid(),
            ProgrammeGoal.Trust=>s.Trust>=60 && s.Legitimacy>=60,
            ProgrammeGoal.Cabinet=>n.Ministry.Cabinet.Count>=2 && n.Ministry.CabinetRating>=55,
            ProgrammeGoal.Morale=>poll?.Mood>=60,
            ProgrammeGoal.Neighbours=>c.Unhoused==0 && n.MealCoverage>=.98f,
            ProgrammeGoal.Docks=>Made(R.Wood)>0 && n.Money.LastMarketIncome>0,
            ProgrammeGoal.Voyage=>n.Expedition!=null || n.Money.LastMarketIncome>0,
            ProgrammeGoal.Land=>Made(R.Food)>0 && c.Hungry==0,
            ProgrammeGoal.Care=>c.Hungry==0 && poll?.Mood>=55,
            ProgrammeGoal.Rivalry=>s.Factions.Values.Count(f=>f.Members>=2)>=2,
            ProgrammeGoal.NightShift=>Goods() && poll?.Mood>=55,
            ProgrammeGoal.Patience=>poll?.Security>=60 && n.Treasury>=s.Reserve,
            ProgrammeGoal.League=>s.Acted>=Day-1 && n.Ministry.Approval>=55,
            ProgrammeGoal.Climb=>s.Trust>=Math.Min(100,openingTrust+3),
            ProgrammeGoal.Independence=>Made(R.Food)>0 && Made(R.Wood)>0 && n.MealCoverage>=.99f,
            _=>false
        };
    }
}
