using System.Diagnostics;
using System.Text.Json;
namespace Sovereign.Core;

internal static class PacingTrial
{
    internal static void Run(Balance balance,string[] args)
    {
        string path=Path.GetFullPath(args[1]);
        bool battle=args[1].StartsWith("battle-",StringComparison.Ordinal);
        var sim=battle ? Simulation.StagedEngagement(balance,int.Parse(args[1][7..]))
            : args[1].StartsWith("ai-") ? Simulation.New(balance,2412,world:new WorldSettings(MapSize.Huge,int.Parse(args[1][3..])+1,
            LocalStores:true,Seasons:true,Food:args.Contains("legacy")?null:new(),Ages:new())) : path.EndsWith(".save",StringComparison.OrdinalIgnoreCase)
            ? new CampaignSaves(Path.GetDirectoryName(path)!).Load(balance,Guid.Parse(Path.GetFileNameWithoutExtension(path))).World
            : Simulation.LoadCheckpoint(balance,path);
        var state=sim.State;
        if(args.Contains("warm"))
        {
            var before=sim.Save();
            var begin=Stopwatch.GetTimestamp();
            sim.WarmDailyJobs();
            Console.WriteLine($"Simulating first dawn during loading took {Stopwatch.GetElapsedTime(begin).TotalMilliseconds:F1} ms");
            if(before!=sim.Save())throw new InvalidOperationException("Preloading changed live state");
        }
        var n=state.Nations[0];
        if(args.Contains("no-housing"))n.ConstructionAutomation=false;
        if(args.Contains("no-staff"))n.StaffManualConstruction=false;
        if(args.Contains("open")||args.Contains("closed"))
            foreach(var gate in state.Buildings.Values.Where(b=>b.Nation==0&&b.Kind==BuildingKind.Gate))
                if (gate.GateClosed!=args.Contains("closed")) sim.ToggleGate(0,gate.Id);
        Console.WriteLine($"{sim.Date} tick {sim.Tick} {state.World} Age {sim.CurrentAge(0)} pop {sim.Population(0)}/{sim.Beds(0)} total {state.Citizens.Count} AI {state.Nations.Count(x=>x.Computer)} auto housing {n.ConstructionAutomation} staff {n.StaffManualConstruction}");
        Console.WriteLine($"Buildings {state.Buildings.Count}, walls {state.Buildings.Values.Count(b=>b.Kind==BuildingKind.Wall)}, works {state.Buildings.Values.Count(b=>!b.Complete)}, player works {state.Buildings.Values.Count(b=>!b.Complete&&b.Nation==0)}, wildlife {state.Food?.Wildlife.Count}, soldiers {state.Citizens.Values.Count(c=>c.Unit!=null)}, companies {state.Companies.Count}, ships {state.Vessels.Count}, rail {state.Trains.Count}, wars {state.Wars.Values.Count(w=>w.Ended==null)}, history {state.History.Count}");
        Console.WriteLine(string.Join(" ",state.Buildings.Values.Where(b=>b.Nation==0).GroupBy(b=>b.Kind).Select(g=>$"{g.Key}={g.Count()}")));
        if(args.Contains("checkpoint"))File.WriteAllText(Path.ChangeExtension(path,"trial.json"),sim.Save());
        var times=new double[int.Parse(args[2])*sim.Rules.TickRate];
        var prof=sim.ProfileTicks=new();
        if(args.Contains("uncached")){sim.ReuseRoutes=false;sim.Navigation.ShareCorridors=false;}
        long startBytes=GC.GetAllocatedBytesForCurrentThread();
        var gc=Enumerable.Range(0,3).Select(GC.CollectionCount).ToArray();
        var pause=GC.GetTotalPauseDuration();
        long oldest=0;
        int queue=0;
        bool paced=args.Contains("paced"), sliced=args.Contains("slice"), budget=args.Contains("budget");
        var days=new List<double>();
        var slices=new List<double>();
        for(int i=0;i<times.Length;i++)
        {
            int day=sim.Day;
            long routes=prof.RouteRequests;
            var begin=Stopwatch.GetTimestamp();
            prof.BeginFrame();
            if(sliced || budget)
            {
                bool done;
                do
                {
                    long since=Stopwatch.GetTimestamp();
                    done=sim.AdvanceSlice(sliced ? 0 : sim.Day!=day ? 15 : battle ? 8 : 6);
                    slices.Add(Stopwatch.GetElapsedTime(since).TotalMilliseconds);
                }while(!done);
            }
            else sim.Advance();
            times[i]=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            if(day!=sim.Day)days.Add(times[i]);
            if(times[i]>30 || i<200&&sim.Tick%32==0)Console.WriteLine($"tick {sim.Tick} mod32={sim.Tick%32} day={sim.Day!=day} rev={state.RoadRevision} {times[i]:F2} ms routes {prof.RouteRequests-routes} peak {prof.PeakStage} {prof.PeakMs:F1} {prof.HeavyDetail} {prof.DetailMs:F1}");
            oldest=Math.Max(oldest,sim.OldestReplanTicks);
            queue=Math.Max(queue,sim.PendingReplans);
            // Keep background replays at or below game speed. Idle time is
            // excluded from every tick and slice duration.
            if(paced)Thread.Sleep(Math.Max(1,(int)((battle?2000:1000)*sim.Step-times[i])));
        }
        long bytes=GC.GetAllocatedBytesForCurrentThread()-startBytes;
        static void Summarize(string label,List<double> values)
        {
            if(values.Count==0)return;
            values.Sort();
            double At(double percentile)=>values[(int)Math.Ceiling(percentile*values.Count)-1];
            Console.WriteLine($"{label} {values.Count} median {At(.5):F2} p95 {At(.95):F2} p99 {At(.99):F2} worst {values[^1]:F2} >20 {values.Count(v=>v>20)} >33 {values.Count(v=>v>33)} >200 {values.Count(v=>v>200)}");
        }
        Summarize("days",days);
        Summarize("slices",slices);
        Array.Sort(times);
        Console.WriteLine($"ticks {times.Length} mean {times.Average():F3} p95 {times[(int)(times.Length*.95)]:F3} p99 {times[(int)(times.Length*.99)]:F3} worst {times[^1]:F3} >100 {times.Count(t=>t>100)} >200 {times.Count(t=>t>200)} allocated {bytes/1048576.0:F2} MiB GC {string.Join("/",gc.Select((v,i)=>GC.CollectionCount(i)-v))} pause {(GC.GetTotalPauseDuration()-pause).TotalMilliseconds:F2}ms routes {prof.RouteRequests}/{prof.RouteFailures} failed long {sim.Navigation.LongSearches} hits {prof.RouteHits} store {prof.StoreAccessHits} queue {queue} oldest {oldest}");
        foreach(var t in prof.Timing().OrderByDescending(t=>t.TotalMs).Take(15))Console.WriteLine($"{t.Stage} {t.Samples} total {t.TotalMs:F2} max {t.WorstMs:F2}");
        foreach(var (key,d) in prof.Decisions.Concat(prof.Details).OrderByDescending(p=>p.Value.TotalMs).Take(65))
            Console.WriteLine($"{key} {d.Reviews} total {d.TotalMs:F2} max {d.WorstMs:F2}");
        foreach(var (name,r) in prof.RouteSources.OrderByDescending(p=>p.Value.TotalMs).Take(10))Console.WriteLine($"Route {name} {r}");
        if(battle)
        {
            var contacts=state.ActiveBattles.Values.Concat(state.Battles.Values).ToArray();
            int hits=contacts.Sum(b=>b.Attacks);
            int casualties=contacts.Sum(b=>b.First.MilitaryLosses+b.Second.MilitaryLosses);
            Console.WriteLine($"Observed {hits} strikes and {casualties} military deaths in {contacts.Length} contacts");
            if(hits==0 || times.Length>=15*sim.Rules.TickRate && casualties==0)
                throw new InvalidOperationException("Expected active combat");
        }
        if(args.Contains("final"))Console.WriteLine(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(state,Balance.Json))));
    }
}
