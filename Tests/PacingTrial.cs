using System.Diagnostics;
using System.Text.Json;
namespace Sovereign.Core;

internal static class PacingTrial
{
    internal static void CheckPacing(Balance balance)
    {
        var random = new Random(240181);
        int samples = 0;
        foreach (var map in new[] { new WorldSettings(MapSize.Huge, 20), new WorldSettings(MapSize.Large, 2),
            WorldSettings.Standard, new WorldSettings(MapSize.Large, 4, Geography: Geography.Continent) })
        {
            var terrain = new Terrain(2412, map);
            void Check(Point p)
            {
                float dx = (terrain.Height(p + new Point(.8f, 0)) - terrain.Height(p - new Point(.8f, 0))) / 1.6f;
                float dy = (terrain.Height(p + new Point(0, .8f)) - terrain.Height(p - new Point(0, .8f))) / 1.6f;
                float expected = MathF.Sqrt(dx * dx + dy * dy);
                float actual = terrain.Slope(p);
                if (terrain.PassageGround(p) != terrain.Walkable(p))
                    throw new InvalidOperationException($"Terrain clearance changed at {p}.");
                if (BitConverter.SingleToInt32Bits(actual) != BitConverter.SingleToInt32Bits(expected))
                    throw new InvalidOperationException($"Slope changed at {p} from {expected:R} to {actual:R}");
                samples++;
            }
            for (int i = 0; i < 20000; i++)
            {
                var p = new Point(random.NextSingle() * 2 - 1, random.NextSingle() * 2 - 1);
                Check(p * terrain.Half);
                if (i < 1000) Check(terrain.Capitals[i % map.Nations] + p * 57);
            }
            foreach (int width in new[] { 12, 15, 30, 40, 44 })
                for (int i = -10; i <= 10; i++)
                    foreach (float d in new[] { -.801f, -.8f, -.799f, 0, .799f, .8f, .801f })
                        Check(new(i * width + d, -i * width - d));
        }
        int ground = 0;
        foreach (int seed in new[] { 42, 2412, 38106, 90017, 180513, 786278, 124872, Terrain.CrossingSeed })
        {
            var map = new WorldSettings(MapSize.Large, 2);
            var terrain = new Terrain(seed, map);
            for (int i = 0; i < 50000; i++)
            {
                var p = i % 2 == 0
                    ? terrain.Capitals[i % 4 / 2] + Point.Polar(random.NextSingle() * MathF.Tau, 39 + random.NextSingle() * 50)
                    : new Point(random.Next(-285, 286), random.Next(-285, 286));
                foreach (var v in new[] { p, new Point(MathF.BitDecrement(p.X), MathF.BitIncrement(p.Y)) })
                {
                    if (terrain.PassageGround(v) != terrain.Walkable(v))
                        throw new InvalidOperationException($"Ground mismatch for {seed} at {v}.");
                    ground++;
                }
            }
        }
        Console.WriteLine($"Matched {ground} route samples at tile boundaries and around capitals.");
        Simulation.CheckPacingRosters(balance);
        Simulation.CheckCasualtyBatches(balance);
        Simulation.CheckDrawHandoff(balance);
        Simulation.CheckDrawCommit(balance);
        Simulation.CheckObserverHandoff(balance);
        CheckDeferredSnapshot();
        Console.WriteLine($"Matched {samples} scalar terrain slopes and verified live census invalidation");
    }

    private static void CheckDeferredSnapshot()
    {
        // Exercise the parallel copy and the writer's lazy index construction.
        // Change nested values, remove keys and publish two ticks out of order.
        var state = new GameState { Tick = 104 };
        for (int id = 0; id < 20; id++)
            state.Nations.Add(new Nation { Id = id, Intel = new() { Explored = [(byte)id],
                LastSurvey = [new SightObserver(id, 2, 1.55f, false)] } });
        for (int i = 1; i <= 3100; i++)
        {
            int id = i * 3;
            state.Citizens.Add(id, new Citizen { Id = id, Path = [new Point(i, -i)], Field = new() { Wing = i } });
            if (i <= 700) state.Buildings.Add(id, new Building { Id = id, Health = i });
        }
        var control = CampaignSnapshot.Capture(state);
        var first = CampaignSnapshot.CaptureForWrite(state);
        state.Tick++;
        state.Nations[19].Intel.Explored[0] = 42;
        state.Nations[12].Intel.LastSurvey[0] = default;
        state.Citizens[3].Path.Clear();
        state.Citizens[9300].Field!.Wing = 0;
        state.Citizens.Remove(6);
        state.Buildings[2100].Health = 0;
        var second = CampaignSnapshot.CaptureForWrite(state);
        state.Nations[19].Intel.Explored[0] = 0;
        state.Nations.Clear();
        state.Citizens.Clear();
        state.Buildings.Clear();
        var after = Task.Run(() => second.Value).GetAwaiter().GetResult();
        var before = Task.Run(() => first.Value).GetAwaiter().GetResult();
        if (after.Nations.Count != 20 || after.Nations[19].Intel.Explored[0] != 42 ||
            before.Nations[19].Intel.Explored[0] != 19 || before.Nations[12].Intel.LastSurvey[0].Cell != 12 ||
            after.Nations[12].Intel.LastSurvey[0] != default ||
            after.Tick != 105 || after.Citizens.Count != 3099 || after.Citizens.ContainsKey(6) ||
            after.Citizens[3].Path.Count != 0 || after.Citizens[9300].Field!.Wing != 0 ||
            after.Buildings[2100].Health != 0 || !ReferenceEquals(first.Value, before) ||
            !JsonSerializer.SerializeToUtf8Bytes(control, Balance.Json).AsSpan()
                .SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(before, Balance.Json)))
            throw new InvalidOperationException("Delayed save changed after publication.");
        Console.WriteLine("Verified two isolated snapshots with 20 nations, 3,100 citizens and 700 buildings.");
    }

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
        bool draw=args.Contains("draw");
        int overlaps=0, owner=Environment.CurrentManagedThreadId;
        if(draw)
        {
            sim.CheckEntranceSelection();
            void AssertOwner()
            {
                if(Environment.CurrentManagedThreadId!=owner)
                    throw new InvalidOperationException("A simulation event left the presentation thread.");
            }
            sim.Notified+=_=>AssertOwner();
            sim.Strike+=_=>AssertOwner();
            sim.Sound+=(_,_,_)=>AssertOwner();
        }
        var days=new List<double>();
        var slices=new List<double>();
        for(int i=0;i<times.Length;i++)
        {
            int day=sim.Day;
            long routes=prof.RouteRequests;
            var begin=Stopwatch.GetTimestamp();
            prof.BeginFrame();
            if(sliced || budget || draw)
            {
                bool done;
                do
                {
                    long since=Stopwatch.GetTimestamp();
                    done=sim.AdvanceSlice(sliced ? 0 : draw ? .65 : sim.Day!=day ? 15 : battle ? 8 : 6);
                    long tick=sim.Tick;
                    if(draw && !done && sim.BeginDrawSlice(2) is { } work)
                    {
                        if((i&3)!=0)Thread.Sleep(1);
                        if(work.Finish()>0)overlaps++;
                        if(!sim.TickInProgress || sim.Tick!=tick)
                            throw new InvalidOperationException("A draw crossed the publication boundary.");
                    }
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
        if(draw)sim.CheckEntranceSelection();
        if(draw && overlaps==0)throw new InvalidOperationException("The draw test did not resume any held jobs.");
        if(draw)Console.WriteLine($"Resumed {overlaps} jobs during draws with main-thread callbacks.");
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

public sealed partial class Simulation
{
    // Compare with the original ordered query, including when an observer
    // sees a building but cannot see the road that won the tie.
    internal void CheckEntranceSelection()
    {
        IEnumerable<EntranceLink> Reference()
        {
            foreach (var building in State.Buildings.Values)
            {
                if (building.Kind == BuildingKind.Road || building.Health <= 0)
                    continue;
                Point door = BuildingEntrance(building);
                Point apron = RoadApron(building);
                var road = _sites.Around(apron, EntranceApproach).Where(site =>
                        site.Kind == BuildingKind.Road && site.Nation == building.Nation && site.Health > 0 &&
                        site.Position.Y >= apron.Y - 0.35f && MathF.Abs(site.Position.X - apron.X) <= 1.95f &&
                        site.Position.DistanceTo(apron) <= 1.85f && Navigation.Clear(door, site.Position))
                    .OrderByDescending(site => site.Complete).ThenBy(site => site.Position.DistanceTo(apron)).ThenBy(site => site.Id)
                    .FirstOrDefault();
                if (road is not null)
                    yield return new EntranceLink(building, road, door);
            }
        }
        var expected = Reference().ToArray();
        if (!expected.SequenceEqual(EntranceLinks()))
            throw new InvalidOperationException("A paved approach changed.");
        foreach (var n in State.Nations)
            if (!expected.Where(link => CanSeeBuilding(n.Id, link.Building) && CanSeeBuilding(n.Id, link.Road))
                .SequenceEqual(EntranceLinks(n.Id)))
                throw new InvalidOperationException($"A hidden connection changed for {n.Id}.");
    }

    internal static void CheckDrawCommit(Balance balance)
    {
        var expected = StagedEngagement(balance, 10);
        expected.Advance();
        var sim = StagedEngagement(balance, 10);
        if (sim.AdvanceSlice(0) || !sim._canOverlapDraw)
            throw new InvalidOperationException("A real tick did not suspend for drawing.");
        // Run inline to guarantee the draw reaches the final checkpoint
        // before Finish requests a stop. CheckDrawHandoff covers threading.
        var draw = sim._drawing = new DrawSlice(sim, 10000);
        draw.Run();
        draw.Finish();
        if (!sim.TickInProgress || sim._canOverlapDraw || !sim.AdvanceSlice(double.PositiveInfinity) ||
            sim.TickInProgress || sim.Save() != expected.Save())
            throw new InvalidOperationException("A draw must leave exactly one unchanged tick for the owner to publish.");
    }

    internal static void CheckDrawHandoff(Balance balance)
    {
        var sim = StagedEngagement(balance, 10);
        if (sim.BeginDrawSlice(1) != null) throw new InvalidOperationException("A draw started a fresh tick.");
        int owner = Environment.CurrentManagedThreadId;
        using var started = new ManualResetEventSlim();
        var events = new List<string>();
        int phase = 0;
        void OnOwner(string name)
        {
            if (Environment.CurrentManagedThreadId != owner)
                throw new InvalidOperationException("Worker touched a presentation subscriber.");
            events.Add($"{name}{phase}");
        }
        sim.Notified += n => { OnOwner(n.Text); sim.Sound?.Invoke(GameCue.Hammer, default, 0); };
        sim.Sound += (cue, _, _) => OnOwner(cue.ToString());
        sim.Strike += _ => OnOwner("hit");
        IEnumerable<byte> Jobs()
        {
            phase = 1;
            started.Set();
            sim.Tell(0, "notice");
            phase = 2;
            sim.Sound?.Invoke(GameCue.Food, default, 0);
            phase = 3;
            sim.Strike?.Invoke(default);
            yield return 0;
            phase = 4;
        }
        // A controlled iterator forces all three event paths even when the
        // combat replay happens not to generate a cue during a short draw.
        sim._continuation = Jobs().GetEnumerator();
        sim._canOverlapDraw = true;
        var work = sim.BeginDrawSlice(10000) ?? throw new InvalidOperationException("Missing handoff.");
        bool running = started.Wait(TimeSpan.FromSeconds(10));
        work.Finish();
        sim._canOverlapDraw = false;
        if (!running || !sim.TickInProgress || phase != 3 || sim.BeginDrawSlice(1) != null)
            throw new InvalidOperationException("Draw advanced past a safe checkpoint.");
        sim.Advance();
        sim.Tell(0, "after");
        if (sim.TickInProgress || !events.SequenceEqual(new[] { "notice1", "Hammer1", "Food2", "hit3", "after4", "Hammer4" }))
            throw new InvalidOperationException("Event order, state or subscriptions changed during a draw.");
    }

    internal static void CheckObserverHandoff(Balance balance)
    {
        var sim = New(balance, 42, world: new WorldSettings(MapSize.Large, 2, Reconnaissance: true));
        sim.SetObservationNation(0);
        var home = sim.State.Nations[0].Capital;
        var away = sim.State.Nations[1].Capital;
        if (sim.VisibilityAt(0, home) != Sight.Visible || sim.VisibilityAt(0, away) == Sight.Visible)
            throw new InvalidOperationException("Expected one visible and one hidden capital.");
        int owner = Environment.CurrentManagedThreadId;
        var shown = new List<string>();
        var all = new List<string>();
        void RecordOnOwner(List<string> target, string name)
        {
            if (Environment.CurrentManagedThreadId != owner)
                throw new InvalidOperationException("A viewer callback ran on the draw worker.");
            target.Add(name);
        }
        sim.ObserveEvents(n => RecordOnOwner(shown, n.Text), (cue, _, _) => RecordOnOwner(shown, cue.ToString()));
        using var ready = new ManualResetEventSlim();
        IEnumerable<byte> Jobs(bool extraListener)
        {
            if (extraListener) ready.Set();
            sim.Tell(1, "private");
            sim.Sound?.Invoke(GameCue.Delivery, away, 1);
            sim.Sound?.Invoke(GameCue.NewAge, home, 1);
            sim.Sound?.Invoke(GameCue.Infantry, home, 0);
            // A lone viewer must discard all four without waiting for Finish.
            ready.Set();
            sim.Tell(0, "public");
            sim.Sound?.Invoke(GameCue.Construction, home, 1);
            sim.Sound?.Invoke(GameCue.NewAge, away, 0);
            yield return 0;
        }
        foreach (bool extra in new[] { false, true })
        {
            if (extra)
            {
                sim.Notified += n => RecordOnOwner(all, n.Text);
                sim.Sound += (cue, _, _) => RecordOnOwner(all, cue.ToString());
            }
            ready.Reset();
            sim._continuation = Jobs(extra).GetEnumerator();
            sim._canOverlapDraw = true;
            var work = sim.BeginDrawSlice(10000) ?? throw new InvalidOperationException("No draw worker.");
            bool filtered = ready.Wait(TimeSpan.FromSeconds(5));
            work.Finish();
            sim._canOverlapDraw = false;
            sim.Advance();
            if (!filtered || !shown.SequenceEqual(new[] { "public", "Construction", "NewAge" }))
                throw new InvalidOperationException("Observer filtering or event order changed.");
            shown.Clear();
        }
        if (!all.SequenceEqual(new[] { "private", "Delivery", "NewAge", "Infantry", "public", "Construction", "NewAge" }))
            throw new InvalidOperationException("A second listener lost world events.");
        sim.SetObservationNation(1);
        sim.Tell(0, "old");
        sim.Tell(1, "new");
        sim.SetObservationNation(-1);
        sim.Sound?.Invoke(GameCue.Delivery, away, 0);
        if (!shown.SequenceEqual(new[] { "new", "Delivery" }))
            throw new InvalidOperationException("The observer did not follow the current nation.");
    }

    internal static void CheckCasualtyBatches(Balance balance)
    {
        (string Save, string[] Notices) Run(bool interrupt)
        {
            var sim = StagedEngagement(balance, 32);
            var troops = sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.Unit != null).OrderBy(c => c.Id).ToArray();
            var foreign = sim.State.Citizens.Values.First(c => c.Nation == 1 && c.Unit != null);
            var notices = new List<string>();
            sim.Notified += n => notices.Add(n.Text);
            foreach (var soldier in troops.Take(17))
            {
                soldier.Wealth = 11;
                soldier.Health = 0;
            }
            // Three living heirs, a dead child, and a foreign child. The
            // highest eligible ID gets the rounding remainder as before.
            var heirs = troops.Skip(17).Take(3).ToArray();
            foreach (var child in heirs.Append(troops[1]).Append(foreign))
                child.Parent = troops[0].Id;
            foreach (var child in heirs) child.Wealth = 0;
            float before = foreign.Wealth;
            int pauses = 0;
            if (interrupt) sim._deadline = 0;
            foreach (var _ in sim.CasualtySteps())
            {
                pauses++;
                if (notices.Count != pauses * 8) throw new InvalidOperationException("Partial casualty at checkpoint.");
            }
            sim._deadline = long.MaxValue;
            var archive = sim.State.CitizenArchive;
            float share = 11f / 3;
            if (pauses != (interrupt ? 2 : 0) || notices.Count != 17 ||
                !archive[troops[0].Id].Heirs.SequenceEqual(heirs.Select(c => c.Id)) ||
                archive[troops[1].Id].Heirs.Length != 0 || foreign.Wealth != before ||
                heirs[0].Wealth != share || heirs[1].Wealth != share || heirs[2].Wealth != 11 - share * 2)
                throw new InvalidOperationException("Incorrect inheritance after mass casualties.");
            return (sim.Save(), notices.ToArray());
        }
        var continuous = Run(false);
        var sliced = Run(true);
        if (continuous.Save != sliced.Save || !continuous.Notices.SequenceEqual(sliced.Notices))
            throw new InvalidOperationException("Casualty handoff changed the campaign or notification order.");
        Console.WriteLine("Matched 17 casualties, estates and notices across two handoffs.");
    }

    internal static void CheckPacingRosters(Balance balance)
    {
        var sim = StagedEngagement(balance, 250);
        void Compare()
        {
            foreach (bool adultsOnly in new[] { true, false })
            {
                var residents = sim.TownResidents(adultsOnly);
                foreach (var town in sim.State.Settlements.Values)
                    if (!residents[town.Id].SequenceEqual(sim.State.Citizens.Values.Where(p =>
                        p.Health > 0 && (!adultsOnly || p.Adult) &&
                        sim.State.Buildings.GetValueOrDefault(p.Home)?.Settlement == town.Id)))
                        throw new InvalidOperationException("Stale town membership");
            }
            foreach (var nation in sim.State.Nations)
            {
                var people = sim.State.Citizens.Values.Where(p => p.Nation == nation.Id).ToArray();
                if (!sim.ReviewRoster(nation.Id).SequenceEqual(people) ||
                    sim.Population(nation.Id) != people.Count(p => p.Health > 0) ||
                    !sim.NationalSites(nation.Id).SequenceEqual(sim.State.Buildings.Values.Where(b => b.Nation == nation.Id)))
                    throw new InvalidOperationException("Stale daily census");
                foreach (var person in people)
                    if (!sim.TryFighter(person.Id, out var indexed) || person != indexed)
                        throw new InvalidOperationException("Stale muster");
            }
        }
        // A spiral of hypothetical sites shares an ID. A real, later
        // building can also occupy the same cache slot.
        foreach (var b in sim.State.Buildings.Values)
        {
            foreach (int id in new[] { b.Id, b.Id + 4096, b.Id })
            foreach (var kind in new[] { BuildingKind.House, BuildingKind.Barracks })
            foreach (var at in new[] { b.Position, b.Position + new Point(1, 2) })
            {
                var trial = new Building { Id = id, Nation = b.Nation, Kind = kind, Position = at };
                if (sim.BuildingEntrance(trial) != sim.ResolveDoor(trial) ||
                    sim.BuildingEntrance(trial) != sim.ResolveDoor(trial))
                    throw new InvalidOperationException("Reused a different building's entrance");
            }
        }
        sim._inTick = sim._inStudyReview = true;
        Compare();
        sim.State.NextId++;
        Compare();
        var lost = sim.State.Citizens.Values.First(c => c.Unit != null);
        lost.Health = 0;
        Compare();
        sim.RemoveCasualties();
        sim.AddCitizen(0, sim.State.Nations[0].Capital, 0);
        Compare();
        if (sim.TryFighter(lost.Id, out _)) throw new InvalidOperationException("Casualty still indexed");
    }
}
