using System.Diagnostics;
using Sovereign.Core;

// A fixed tick count isolates scheduling from frame cadence. Build against
// either revision's Core and use the same runtime and map for both runs.
internal static class FoodLoadChecks
{
    internal static void Run(Balance rules,int population)
    {
        if(population<100 || population>10000 || population%20!=0)throw new ArgumentOutOfRangeException(nameof(population));
        rules.StartingCitizens=population/20;
        rules.StartingStock[Resource.Food]=84*rules.StartingCitizens/5f;
        rules.Buildings[BuildingKind.TownHall].Housing=rules.StartingCitizens+4;
        var game=Simulation.New(rules,2412,world:new WorldSettings(MapSize.Huge,20,Spectator:true,Food:new()),allComputer:true);
        game.ProfileTicks=new SimulationProfile();
        int rate=rules.TickRate;
        for(int i=0;i<rate*4;i++)game.Advance();
        int count=rate*16;
        double[] ticks=new double[count];
        long[] food=new long[count];
        long bytes=GC.GetAllocatedBytesForCurrentThread();
        long wild=game.WildlifeMicroseconds,requests=game.ProfileTicks.RouteRequests;
        for(int i=0;i<count;i++)
        {
            long work=game.FoodMicroseconds;
            long start=Stopwatch.GetTimestamp();
            game.Advance();
            ticks[i]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            food[i]=game.FoodMicroseconds-work;
        }
        bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
        Array.Sort(ticks);
        Array.Sort(food);
        long calls=game.ProfileTicks.RouteRequests-requests;
        double diet=game.State.Nations.Sum(n=>n.Amount(Resource.Food));
        int wildCount=game.Food.Wildlife.Sum(g=>g.Count);
        Console.WriteLine(FormattableString.Invariant($"PROFILE,{population},{count},{ticks.Sum():F2},{ticks[count/2]:F3},{ticks[(int)(count*.95)]:F3},{ticks[^1]:F3},{food.Sum()},{food[^1]},{game.WildlifeMicroseconds-wild},{bytes},{calls},{diet:R},{wildCount}"));
        if(!double.IsFinite(diet)||diet<0||game.State.Citizens.Count!=population||wildCount<1)
            throw new InvalidOperationException("Invalid stress world.");
        if(Environment.GetEnvironmentVariable("SOVEREIGN_PROFILE_SNAPSHOT") is string output) File.WriteAllText(output,game.Save());
    }
}
