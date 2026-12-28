using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Sovereign.Core;

internal static class CampaignRunner
{
    internal static int ExpectedPopulation(int start, IReadOnlyCollection<HistoricalEvent> history)
    {
        // A completed international move creates two private reports in the same tick.
        // Both refer to the same person, including when that person later dies or returns.
        var departures = history.Where(e => e.Kind == HistoricalEventKind.Departure)
            .Select(e => (e.Tick, e.Subject, e.Nation, e.Related)).Order();
        var arrivals = history.Where(e => e.Kind == HistoricalEventKind.Immigration)
            .Select(e => (e.Tick, e.Subject, e.Related, e.Nation)).Order();
        if (!departures.SequenceEqual(arrivals))
            throw new InvalidOperationException("An international move has no matching report from the other country.");
        return start + history.Count(e => e.Kind == HistoricalEventKind.Birth) -
            history.Count(e => e.Kind == HistoricalEventKind.Death);
    }

    public static void Run(string[] args)
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        string[] parameters = ["seed", "size", "nations", "days", "controllers", "output", "checkpoint", "checkpoint-every", "resume",
            "stress-citizens", "victory", "endurance-day", "geography", "warmup-days", "until-day", "checkpoint-slots", "trace-citizens", "start-age", "max-age", "research-cost"];
        for (int i = 0; i < args.Length; i++)
        {
            string key = args[i].TrimStart('-');
            if (key is "ages" or "ages-diary" or "shared-frontier" or "no-diffusion" or "all-ai" or "all-ticks" or "profile" or "compare" or "reconnaissance" or "local-stores" or "diplomacy" or "hostile-start"
                or "seasons" or "calm-weather" or "currency" or "communities" or "frontier-scenario" or "negotiated"
                or "crossing" or "stress-granaries" or "route-cache" or "no-route-cache" or "no-corridors" or "soak-log" or "audit-checkpoints" or "compress-checkpoints" or "plain-checkpoints")
                options.Add(key, "true");
            else if (parameters.Contains(key) && i + 1 < args.Length) options.Add(key, args[++i]);
            else throw new ArgumentException($"Unknown campaign option or missing value: {args[i]}.");
        }

        bool progression=options.Keys.Any(k=>k is "start-age" or "max-age" or "research-cost" or "no-diffusion" or "shared-frontier");
        if (progression && !options.ContainsKey("ages") || options.ContainsKey("ages") && (options.ContainsKey("resume")||options.ContainsKey("frontier-scenario")))
            throw new ArgumentException("Age options require --ages on a new standard campaign. Resumed rules cannot change.");
        int Number(string key, int fallback) => options.TryGetValue(key, out string? value)
            ? int.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture) : fallback;
        if (options.ContainsKey("crossing") && !options.ContainsKey("frontier-scenario"))
            throw new ArgumentException("Use --crossing with --frontier-scenario.");
        if (options.ContainsKey("soak-log") && !options.ContainsKey("output"))
            throw new ArgumentException("Use --output with --soak-log.");
        int seed = Number("seed", 2412), days = Number("days", 100), nations = Number("nations", 3);
        var size = Enum.Parse<MapSize>(options.GetValueOrDefault("size", "Standard"), ignoreCase: true);
        var geography = Enum.Parse<Geography>(options.GetValueOrDefault("geography", "ClassicIsland"), ignoreCase: true);
        var victory = Enum.Parse<VictoryMode>(options.GetValueOrDefault("victory", "Sandbox"), ignoreCase: true);
        if (days < 1) throw new ArgumentException("Days must be positive.");
        int interval = Number("checkpoint-every", 10);
        if (interval < 1) throw new ArgumentException("Checkpoint interval must be positive.");
        int slots = Number("checkpoint-slots", 0);
        if (options.ContainsKey("compress-checkpoints") && options.ContainsKey("plain-checkpoints"))
            throw new ArgumentException("Choose one checkpoint format.");
        bool compressed = options.ContainsKey("compress-checkpoints") || (slots > 0 && !options.ContainsKey("plain-checkpoints"));
        if (compressed && !options.ContainsKey("checkpoint"))
            throw new ArgumentException("Specify a --checkpoint directory to save compressed checkpoints.");
        if (options.ContainsKey("checkpoint-slots") && (slots < 2 || !options.ContainsKey("checkpoint")))
            throw new ArgumentException("Use --checkpoint-slots with at least two slots and a --checkpoint directory.");
        bool allAi = options.ContainsKey("all-ai");
        var rules = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
        int synthetic = Number("stress-citizens", 0);
        bool granaries = options.ContainsKey("stress-granaries");
        if (granaries && synthetic <= 0)
            throw new ArgumentException("Use --stress-granaries with a new --stress-citizens campaign.");
        if (synthetic > 0)
        {
            if (nations < 1 || synthetic < nations || synthetic % nations != 0 || options.ContainsKey("resume"))
                throw new ArgumentException("Synthetic stress populations must divide evenly among the starting nations and require a new campaign.");
            rules.StartingCitizens = synthetic / nations;
            rules.StartingStock[Resource.Food] = 84 * rules.StartingCitizens / 5f;
            var hall = rules.Buildings[BuildingKind.TownHall];
            hall.Housing = rules.StartingCitizens + 4;
            // The original load test intentionally retains normal storage.
            // A separate run with headroom can exercise gathering and delivery.
            if (granaries) hall.FoodStorage = checked(20 * rules.StartingCitizens);
        }
        var game = options.ContainsKey("frontier-scenario") ? Simulation.FrontierScenario(rules, allAi,
            options.ContainsKey("negotiated"), options.ContainsKey("crossing")) :
            options.TryGetValue("resume", out string? resume)
            ? Resume(rules, resume, options.ContainsKey("local-stores"))
            : Simulation.New(rules, seed, world: new WorldSettings(size, nations, options.ContainsKey("reconnaissance"),
                options.ContainsKey("local-stores"), options.ContainsKey("diplomacy"), options.ContainsKey("hostile-start"),
                Victory: victory, EnduranceDay: Number("endurance-day", 365), Geography: geography,
                Seasons: options.ContainsKey("seasons") || options.ContainsKey("calm-weather"), CalmWeather: options.ContainsKey("calm-weather"),
                MonetaryEconomy: options.ContainsKey("currency"), LivingPopulation: options.ContainsKey("communities"),
                Ages: options.ContainsKey("ages")?new AgesSettings(Number("start-age",1),Number("max-age",16),
                    !options.ContainsKey("shared-frontier"),float.Parse(options.GetValueOrDefault("research-cost","1"),CultureInfo.InvariantCulture),
                    !options.ContainsKey("no-diffusion")):null), allComputer: allAi);
        if (options.TryGetValue("controllers", out string? controllers))
        {
            string[] choices = controllers.Split(',', StringSplitOptions.TrimEntries);
            if (choices.Length != game.State.Nations.Count || choices.Any(c => c is not ("ai" or "human")))
                throw new ArgumentException("Supply ai or human for every nation in --controllers, separated by commas.");
            foreach (var nation in game.State.Nations)
                nation.Computer = nation.ConstructionAutomation = choices[nation.Id] == "ai";
        }

        int warmup = Number("warmup-days", 0);
        if (options.ContainsKey("route-cache") && options.ContainsKey("no-route-cache"))
            throw new ArgumentException("Choose only one route-cache setting.");
        game.ReuseRoutes = !options.ContainsKey("no-route-cache");
        game.Navigation.ShareCorridors = !options.ContainsKey("no-corridors");
        if (warmup < 0) throw new ArgumentException("Warm-up days cannot be negative.");
        int firstMeasuredDay = checked(game.Day + warmup);
        if (options.ContainsKey("until-day"))
        {
            if (options.ContainsKey("days")) throw new ArgumentException("Choose --days or --until-day.");
            int end = Number("until-day", 0);
            if (end <= firstMeasuredDay) throw new ArgumentException("End day must follow the warm-up period.");
            days = end - firstMeasuredDay;
        }
        if (days > int.MaxValue - firstMeasuredDay) throw new ArgumentException("Campaign duration exceeds the calendar.");
        if (options.ContainsKey("audit-checkpoints") && !options.ContainsKey("checkpoint"))
            throw new ArgumentException("Specify a --checkpoint directory for --audit-checkpoints.");
        while (game.Day < firstMeasuredDay) game.Advance();
        if (options.ContainsKey("profile")) game.ProfileTicks = new SimulationProfile();

        Console.WriteLine($"Campaign seed {game.State.Seed}, {game.State.World.Size}, {game.State.Nations.Count} nations, {days} measured days.");
        int startDay = game.Day;
        var diary=options.ContainsKey("ages-diary")?new AgesDiary(game):null;
        long priorIsolated = game.Navigation.IsolatedTargets;
        long priorCorridors = game.Navigation.CorridorHits;
        long startTick = game.Tick;
        int startPopulation = game.State.Citizens.Count;
        var results = new List<object>();
        var conflictCounts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var lastReview = game.State.Nations.ToDictionary(n => n.Id, n => game.WarAssessment(n.Id));
        var tickSamples = new List<double>();
        var dayBoundaryTicks = new List<double>();
        var dailyTickCosts = new List<double>();
        var clock = Stopwatch.StartNew();
        long allocated = GC.GetTotalAllocatedBytes(precise: true);
        int[] collections = Enumerable.Range(0, GC.MaxGeneration + 1).Select(GC.CollectionCount).ToArray();
        long peakMemory = GC.GetTotalMemory(false);
        int maxReplans = 0;
        long oldestReplanTicks = 0;
        int minPopulation = startPopulation, maxPopulation = startPopulation;
        double totalTickMs = 0;
        bool sampleAllTicks = options.ContainsKey("all-ticks");
        // A millennium of history is nearly half a gigabyte in UTF-8.
        // Keep the starting point for divergence analysis and reuse one
        // daily buffer. Stream the replica directly against its bytes.
        using var firstSnapshot = options.ContainsKey("compare") ? new MemoryStream() : null;
        if (firstSnapshot is not null) JsonSerializer.Serialize(firstSnapshot, game.State, Balance.Json);
        var replica = firstSnapshot is not null ? Reload(rules, firstSnapshot) : null;
        using var dailySnapshot = firstSnapshot is null ? null : new MemoryStream(firstSnapshot.Capacity);
        var audit = slots > 0 || options.ContainsKey("audit-checkpoints") ? new CampaignAudit(game) : null;
        int sequence = 0;
        long saveBytes = 0, uncompressedBytes = 0;
        double saveMs = 0;
        if (options.TryGetValue("checkpoint", out string? checkpoint))
        {
            if (slots > 0)
            {
                checkpoint = Path.Combine(checkpoint, $"run-{Guid.NewGuid():N}");
                Console.WriteLine($"Rotating {slots} verified checkpoints under {checkpoint}");
            }
            Directory.CreateDirectory(checkpoint);
        }

        // Stream selected journeys instead of retaining another history.
        // The companion file is always new. Never overwrite an existing trace.
        int[] traced = options.TryGetValue("trace-citizens", out var ids)
            ? ids.Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).Distinct().Order().ToArray() : [];
        if (traced.Length > 0 && (!options.ContainsKey("output") || traced.Any(i => !game.State.Citizens.ContainsKey(i))))
            throw new ArgumentException("Specify --output and existing citizen IDs for --trace-citizens.");
        using var trace = traced.Length == 0 ? null :
            new StreamWriter(File.Open(options["output"] + ".journeys.tsv", FileMode.CreateNew, FileAccess.Write, FileShare.Read));
        trace?.WriteLine("Day\tTick\tCitizen\tActivity\tX\tY\tWait\tLastRest\tHome\tWork\tCargo\tLoad\tDepot\tGoalX\tGoalY\tNextX\tNextY\tSteps");
        using var soak = options.ContainsKey("soak-log") ? new SoakLog(options["output"] + ".soak.tsv") : null;
        while (game.Day < startDay + days)
        {
            int day = game.Day;
            diary?.BeforeTick();
            long t0 = Stopwatch.GetTimestamp();
            game.Advance();
            double elapsed = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
            diary?.AfterTick();
            if (trace is not null)
                foreach (int id in traced)
                {
                    if (!game.State.Citizens.TryGetValue(id, out var c)) continue;
                    Point next = c.Moving ? c.Path[c.Waypoint] : c.Position;
                    trace.WriteLine(FormattableString.Invariant($"{game.Day}\t{game.Tick}\t{id}\t{c.Activity}\t{c.Position.X:R}\t{c.Position.Y:R}\t{c.TrafficWait}\t{c.RestedDay}\t{c.Home}\t{c.Workplace}\t{c.CargoKind}\t{c.Cargo:R}\t{c.Storehouse}\t{c.Destination.X:R}\t{c.Destination.Y:R}\t{next.X:R}\t{next.Y:R}\t{c.Path.Count - c.Waypoint}"));
                }
            audit?.Observe(game, day != game.Day);
            soak?.Observe(game, elapsed);
            totalTickMs += elapsed;
            dailyTickCosts.Add(elapsed);
            // Sample across all fixed-step phases, with bounded retention on very long runs.
            if (sampleAllTicks || game.Tick % 5 == 0)
            {
                if (tickSamples.Count == 100_000) tickSamples.RemoveRange(0, 20_000);
                tickSamples.Add(elapsed);
            }
            maxReplans = Math.Max(maxReplans, game.PendingReplans);
            oldestReplanTicks = Math.Max(oldestReplanTicks, game.OldestReplanTicks);
            minPopulation = Math.Min(minPopulation, game.State.Citizens.Count);
            maxPopulation = Math.Max(maxPopulation, game.State.Citizens.Count);
            replica?.Advance();
            if (day == game.Day) continue;
            dayBoundaryTicks.Add(elapsed);
            // A government normally reviews disputes every three days.
            // Count a newly issued assessment once, even when its wording
            // repeats. Ignore any assessment left over from warm-up.
            if (game.ProfileTicks is not null && game.HasDiplomacy)
                foreach (var nation in game.State.Nations)
                {
                    var current = game.WarAssessment(nation.Id);
                    if (current is null || ReferenceEquals(current, lastReview.GetValueOrDefault(nation.Id))) continue;
                    lastReview[nation.Id] = current;
                    conflictCounts[current.Decision] = conflictCounts.GetValueOrDefault(current.Decision) + 1;
                }

            if (replica is not null)
            {
                CaptureDay(game, dailySnapshot!);
                if (!CheckpointFile.Matches(dailySnapshot!, replica.State))
                {
                    long divergent = FindDivergence(rules, firstSnapshot!, day, game.Tick, checkpoint);
                    throw new InvalidOperationException($"Seed {game.State.Seed} diverged at tick {divergent} while resuming Day {day}.");
                }
                replica = Reload(rules, dailySnapshot!);
            }
            peakMemory = Math.Max(peakMemory, GC.GetTotalMemory(false));
            foreach (var nation in game.State.Nations)
            {
                for (int i = 0; i < nation.Stock.Length; i++)
                    if (!float.IsFinite(nation.Stock[i]) || nation.Stock[i] < 0)
                        throw new InvalidOperationException($"Invalid {(Resource)i} stock {nation.Stock[i]:R} for nation {nation.Id} at tick {game.Tick}.");
                if (!game.HasLocalInventories) continue;
                foreach (var material in Enum.GetValues<Resource>().Where(r => r != Resource.Gold))
                {
                    float stored = game.State.Buildings.Values.Where(b => b.Nation == nation.Id && b.Health > 0)
                        .Sum(store => game.LocalStock(store, material)) + nation.LegacyReserve[(int)material];
                    if (Math.Abs(nation.Amount(material) - stored) > .05f)
                        throw new InvalidOperationException($"{material} ledger does not match physical stores for nation {nation.Id} at tick {game.Tick}.");
                }
            }
            bool writeCheckpoint = checkpoint is not null && ((game.Day - startDay) % interval == 0 || game.Day == startDay + days);
            if (writeCheckpoint && checkpoint is not null)
            {
                int slot = slots == 0 ? 0 : sequence++ % slots + 1;
                string dayName = $"day-{game.Day:000000}";
                string path = Path.Combine(checkpoint, slots == 0 ? dayName + ".json" : $"slot-{slot}.json");
                long saveStart = Stopwatch.GetTimestamp();
                if (compressed) path += ".gz";
                uncompressedBytes = CheckpointFile.Write(path + ".tmp", game.State, compressed);
                if (slots > 0)
                {
                    // Check the staged copy before reusing a slot. Publish the pointer last.
                    // With two or more slots the previous latest file is always left intact.
                    audit!.Checkpoint(game, path + ".tmp", Path.Combine(checkpoint, dayName + ".audit.json"));
                    File.Move(path + ".tmp", path, overwrite: true);
                    string index = Path.Combine(checkpoint, "latest.json");
                    File.WriteAllText(index + ".tmp", JsonSerializer.Serialize(new Latest(game.Day, slot, compressed, new FileInfo(path).Length), Balance.Json));
                    File.Move(index + ".tmp", index, overwrite: true);
                }
                else File.Move(path + ".tmp", path, overwrite: true);
                saveMs = Stopwatch.GetElapsedTime(saveStart).TotalMilliseconds;
                saveBytes = new FileInfo(path).Length;
                if (slots == 0) audit?.Checkpoint(game, path, Path.Combine(checkpoint, dayName + ".audit.json"));
            }
            soak?.WriteDay(game, elapsed, writeCheckpoint ? saveMs : 0, writeCheckpoint ? saveBytes : 0);
            // Daily records are enough for change over time. Keep one in ten after the first hundred days.
            if (game.Day - startDay <= 100 || (game.Day - startDay) % 10 == 0 || game.Day == startDay + days)
                results.Add(new
                {
                    game.Day, population = game.State.Citizens.Count,
                    medianTickMs = Percentile(dailyTickCosts, .50), p95TickMs = Percentile(dailyTickCosts, .95),
                    nations = game.State.Nations.Select(nation => Daily(game, nation)).ToArray()
                });
            dailyTickCosts.Clear();
        }
        clock.Stop();
        var history = game.State.History.Where(e => e.Tick > startTick).ToArray();
        int expected = ExpectedPopulation(startPopulation, history);
        if (expected != game.State.Citizens.Count)
            throw new InvalidOperationException($"Population ledger expected {expected}, found {game.State.Citizens.Count} at tick {game.Tick}.");
        var archive = game.State.Atlas;
        var seek = new[] { 0, archive.Count / 2, archive.Count - 1 }.Where(index => index >= 0 && index < archive.Count).Distinct().Select(index =>
        {
            var frame = archive[index];
            long start = Stopwatch.GetTimestamp();
            const int attempts = 12;
            for (int i = 0; i < attempts; i++) frame.Decode(-1);
            double averageDecodeMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds / attempts;
            byte[] recorded = frame.Decode(-1);
            start = Stopwatch.GetTimestamp();
            for (int i = 0; i < attempts; i++)
            {
                int selected = game.AtlasIndex(frame.Day);
                if (selected != index || !archive[selected].Decode(-1).AsSpan().SequenceEqual(recorded))
                    throw new InvalidDataException($"Historical jump missed day {frame.Day}.");
            }
            return new { frame.Day, frame.Resolution, compressedBytes = frame.Borders.Length,
                averageDecodeMs, averageVerifiedSeekMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds / attempts };
        }).ToArray();
        var report = new
        {
            game.State.Seed, game.State.GenerationSeed, game.State.World, startDay, endDay = game.Day,
            ages=game.HasAges?game.State.Nations.Select(n=>new
            {
                n.Id,n.Name,age=game.CurrentAge(n.Id),dates=n.Knowledge!.Entered,
                residents=game.Population(n.Id),n.MealCoverage,treasury=n.Amount(Resource.Gold),
                scholars=game.ResearchStaff(n.Id,Simulation.NeededTier(game.CurrentAge(n.Id))),
                project=game.StudySummary(n.Id),blocker=game.ActiveBlock(n.Id),n.Knowledge.Goal,
                discoveries=n.Research.Completed.Count(x=>AgeBook.Current.ById[x].Age>=n.Knowledge.Founded),
                n.Knowledge.Capstone,n.Knowledge.Repeat,n.Knowledge.OperatingDays,
                fields=n.Research.Completed.GroupBy(t=>AgeBook.Current.ById[t].Field).ToDictionary(g=>g.Key,g=>g.Count()),
                victory=game.CampaignProgress(n.Id).Status
            }).ToArray():null,
            synthetic = synthetic > 0, stressGranaries = granaries, warmupDays = warmup,
            startPopulation, endPopulation = game.State.Citizens.Count, minPopulation, maxPopulation,
            ticks = game.Tick - startTick, wallSeconds = clock.Elapsed.TotalSeconds,
            machine = new { os = Environment.OSVersion.ToString(), logicalCores = Environment.ProcessorCount,
                framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription },
            performance = new { tickSampleStride = sampleAllTicks ? 1 : 5, tickSamples = tickSamples.Count,
                medianTickMs = Percentile(tickSamples, .5), p95TickMs = Percentile(tickSamples, .95), p99TickMs = Percentile(tickSamples, .99),
                dayBoundarySamples = dayBoundaryTicks.Count, worstDayBoundaryMs = dayBoundaryTicks.DefaultIfEmpty().Max(),
                simulationSeconds = totalTickMs / 1000, headlessSpeed = (game.Tick - startTick) / rules.TickRate / clock.Elapsed.TotalSeconds,
                allocatedBytes = GC.GetTotalAllocatedBytes() - allocated, peakManagedBytes = peakMemory,
                collections = collections.Select((count, generation) => GC.CollectionCount(generation) - count).ToArray(),
                workingSetBytes = Environment.WorkingSet, maxReplans, oldestReplanTicks, pendingReplansAtEnd = game.PendingReplans, game.FailedRoutes, saveBytes, uncompressedBytes, saveMs,
                corridorHits = game.Navigation.CorridorHits - priorCorridors,
                isolatedTargets = game.Navigation.IsolatedTargets - priorIsolated,
                routeRequests = game.ProfileTicks?.RouteRequests, routeFailures = game.ProfileTicks?.RouteFailures, routeHits = game.ProfileTicks?.RouteHits,
                catchmentHits = game.ProfileTicks?.CatchmentHits, storeAccessHits = game.ProfileTicks?.StoreAccessHits,
                stageTiming = game.ProfileTicks?.Timing(),
                details = game.ProfileTicks?.Details, decisions = game.ProfileTicks?.Decisions, routeSources = game.ProfileTicks?.RouteSources,
                conflictReviews = game.ProfileTicks is null ? null : conflictCounts },
            events = history.GroupBy(e => e.Kind).ToDictionary(g => g.Key, g => g.Count()),
            deaths = history.Where(e => e.Kind == HistoricalEventKind.Death).GroupBy(e => e.Cause).ToDictionary(g => g.Key, g => g.Count()),
            wars = game.State.Wars.Values.ToArray(),
            voyages = history.Where(e => e.Kind == HistoricalEventKind.Voyage && e.Cause != "Voyage completed").ToArray(),
            diplomacy = history.Where(e => e.Kind is HistoricalEventKind.Diplomacy or HistoricalEventKind.Organisation).ToArray(),
            standings = game.State.Nations.Select(nation => new
            {
                nation.Id, nation.Name, standing = game.Standing(nation.Id), nation.Viability, nation.FinalViableCensus
            }).ToArray(),
            game.State.VictoryOutcome, archive = new { mapFrames = archive.Count, events = game.State.History.Count,
                retainedBiographies = game.State.CitizenArchive.Count,
                emigrationRecords = game.State.Nations.Sum(n => n.Departures?.Count ?? 0),
                borderBytes = archive.Sum(frame => (long)frame.Borders.Length + frame.KnownBorders.Values.Sum(map => (long)map.Length)),
                flagBytes = game.State.AtlasFlags.Values.Sum(flag => (long)flag.Length), seek },
            diary=diary?.Report(),
            rollingDirectory = slots > 0 ? checkpoint : null, comparedDailyReload = replica is not null, days = results
        };
        if (options.TryGetValue("output", out string? output))
            File.WriteAllText(output, JsonSerializer.Serialize(report, Balance.Json));
        Console.WriteLine($"{game.Tick - startTick} ticks in {clock.Elapsed.TotalSeconds:F2}s. Population {startPopulation} to {game.State.Citizens.Count}.");
        Console.WriteLine($"Tick median {report.performance.medianTickMs:F3} ms, p95 {report.performance.p95TickMs:F3} ms across {tickSamples.Count} samples.");
        Console.WriteLine($"Events: {string.Join(", ", report.events.Select(entry => $"{entry.Key} {entry.Value}"))}.");
    }

    private static object Daily(Simulation game, Nation nation)
    {
        var people = game.State.Citizens.Values.Where(p => p.Nation == nation.Id && p.Health > 0).ToArray();
        var sites = game.State.Buildings.Values.Where(b => b.Nation == nation.Id && b.Complete && b.Health > 0).ToArray();
        int eligible = people.Count(p => game.CanOrder(p, nation.Id));
        return new
        {
            nation.Id, nation.Name, nation.Computer, population = people.Length, standing = game.Standing(nation.Id),
            progression=nation.Knowledge is {} k?new
            {
                k.Age, entered=k.Entered[k.Age], lag=game.State.Nations.Max(n=>n.Knowledge!.Age)-k.Age,
                studies=nation.Research.Completed.Count(x=>AgeBook.Current.ById[x].Age>=k.Founded),
                current=nation.Research.Queue.FirstOrDefault(), planned=k.Plan.Count,
                staff=game.ResearchStaff(nation.Id,Simulation.NeededTier(k.Age)),k.LastStudied,
                cause=game.ActiveBlock(nation.Id), k.Transition,k.Capstone,k.OperatingDays,k.Repeat,
                upgrades=sites.Count(b=>b.Improvement?.Kind==ImprovementKind.Renovate),
                shifts=sites.Sum(b=>b.Design?.Operations??0),power=sites.Count(game.Connected),
                fieldKits=people.Count(c=>Simulation.Arm(c)!=null),sorties=k.Aviation.Sum(a=>a.Flights),
                materialLoads=people.Count(c=>c.Freight?.ResearchProject!=null),
                k.MissionStages,k.CreditBalance,k.RelayUntil
            }:null,
            nation.MealCoverage, foodDays = game.FoodDays(nation.Id, people.Length),
            workers = eligible, employed = people.Count(p => p.Workplace != 0 || p.WorkOrder == WorkerOrder.Gather),
            completedSites = sites.Length, completedRoads = sites.Count(b => b.Kind == BuildingKind.Road),
            staffedBarracks = sites.Count(b => b.Kind == BuildingKind.Barracks && game.Workers(b.Id) > 0),
            treasury = nation.Amount(Resource.Gold), soldiers = people.Count(p => p.Unit is not null), queued = sites.Sum(b => b.Queue.Count)
        };
    }

    private static double Percentile(List<double> samples, double fraction)
    {
        if (samples.Count == 0) return 0;
        var ordered = samples.Order().ToArray();
        return ordered[(int)Math.Ceiling((ordered.Length - 1) * fraction)];
    }

    private sealed record Latest(int Day, int Slot, bool Compressed = false, long Bytes = 0);

    private static Simulation Resume(Balance rules, string path, bool local)
    {
        if (!Directory.Exists(path)) return CheckpointFile.Read(path, rules, local);
        var latest = JsonSerializer.Deserialize<Latest>(File.ReadAllText(Path.Combine(path, "latest.json")), Balance.Json);
        if (latest is not { Slot: > 0, Day: > 0 }) throw new InvalidDataException("Invalid checkpoint index.");
        string slot = $"slot-{latest.Slot}.json" + (latest.Compressed ? ".gz" : "");
        string file = Path.Combine(path, slot);
        if (latest.Bytes > 0 && new FileInfo(file).Length != latest.Bytes)
            throw new InvalidDataException("The published checkpoint does not match the indexed length.");
        var save = CheckpointFile.Read(file, rules, local);
        if (save.Day != latest.Day) throw new InvalidDataException("The latest checkpoint does not match the indexed day.");
        return save;
    }

    private static void CaptureDay(Simulation game, MemoryStream snapshot)
    {
        snapshot.SetLength(0);
        JsonSerializer.Serialize(snapshot, game.State, Balance.Json);
        snapshot.Position = 0;
    }

    private static Simulation Reload(Balance rules, MemoryStream snapshot)
    {
        snapshot.Position = 0;
        return Simulation.LoadStream(rules, snapshot);
    }

    private static long FindDivergence(Balance rules, MemoryStream initial, int lastMatchingDay, long until, string? checkpoint)
    {
        var continuous = Reload(rules, initial);
        var interrupted = Reload(rules, initial);
        // Once both copies exist the original buffer can be reused.
        while (continuous.Tick < until)
        {
            int day = continuous.Day;
            continuous.Advance();
            interrupted.Advance();
            if (day >= lastMatchingDay || continuous.Day != day) CaptureDay(continuous, initial);
            if (day >= lastMatchingDay && !CheckpointFile.Matches(initial, interrupted.State))
            {
                if (checkpoint is not null)
                {
                    CheckpointFile.Write(Path.Combine(checkpoint, $"continuous-{continuous.Tick}.json"), continuous.State, false);
                    CheckpointFile.Write(Path.Combine(checkpoint, $"reloaded-{continuous.Tick}.json"), interrupted.State, false);
                }
                return continuous.Tick;
            }
            if (continuous.Day != day)
                interrupted = Reload(rules, initial);
        }
        return until;
    }
}
