using Sovereign.Core;

internal static class FoundationChecks
{
    public static void Run(string balanceText, string nationText)
    {
        var rules = Balance.Read(balanceText, nationText);
        rules.StartingCitizens = 30;
        var world = Simulation.New(rules, 42);
        var hall = world.State.Buildings.Values.First(b => b.Nation == 0);
        hall.HousingCapacity = 42;
        var from = hall.Position + new Point(-10, 0);
        var to = hall.Position + new Point(10, 0);
        var path = world.TravelRoute(from, to);
        Check(path.Count > 1, "A route across the capital detours around its solid hall");
        Point segmentStart = from;
        foreach (var point in path)
        {
            int samples = Math.Max(1, (int)Math.Ceiling(segmentStart.DistanceTo(point) * 20));
            for (int i = 1; i <= samples; i++)
                Check(!world.BlocksMovement(0, Point.Lerp(segmentStart, point, i / (float)samples)), "A route never enters the footprint");
            segmentStart = point;
        }

        var workers = world.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        var ids = workers.Select(p => p.Id).ToArray();
        Check(world.AssignGroup(0, 4, ids.Take(5), false), "Assign group");
        Check(world.AssignGroup(0, 4, ids.Take(9), true), "Append to group");
        var reloaded = Simulation.Load(rules, world.Save());
        Check(reloaded.GroupMembers(0, 4).SequenceEqual(ids.Take(9)), "Group membership persists in order");
        reloaded.State.Citizens[ids[1]].Nation = 1;
        reloaded.State.Citizens[ids[2]].Age = rules.RetirementAge;
        reloaded.State.Citizens[ids[3]].Health = 0;
        Check(reloaded.GroupMembers(0, 4).Count == 6, "Captured, retired and dead workers are excluded");

        var field = hall.Position + new Point(12, 1);
        Check(world.Place(0, BuildingKind.Farm, field, out _), "Place a crop plot for thirty workers");
        var farm = world.At(field)!;
        farm.Progress = 1;
        // Isolate depot congestion from a fixed field's crop regeneration throughput.
        farm.CropStock = rules.Buildings[farm.Kind].Crops = 900;
        rules.CropRegrowth = 90;
        var source = world.GatherAt(field, 0);
        Check(world.OrderWorkers(0, ids, field, source) == 30, "Every worker accepts the harvest");
        var carried = new HashSet<int>();
        var unloaded = new HashSet<int>();
        for (int i = 0; i < rules.TickRate * 100 && unloaded.Count < 30; i++)
        {
            world.Advance();
            foreach (var person in workers)
            {
                if (person.Cargo > 0) carried.Add(person.Id);
                else if (carried.Contains(person.Id)) unloaded.Add(person.Id);
            }
        }
        var waiting = workers.Where(p => !unloaded.Contains(p.Id));
        Check(unloaded.Count == 30, $"Thirty workers unload at one depot ({unloaded.Count} delivered). " +
            string.Join(", ", waiting.Select(p => $"{p.Id} {p.Activity} at {p.Position} to {p.Destination} waits {p.TrafficWait} failed {p.RouteFailures} cargo {p.Cargo}")));
        Console.WriteLine($"Foundations: solid footprint detours, persistent control groups and {unloaded.Count} workers using one depot.");
        SaveLibrary(rules, world);
        var marketRules = Balance.Read(balanceText, nationText);
        WorldSizes(marketRules);
        RemoteSettlement(marketRules);
        GateTraffic(marketRules);
        Improvements(marketRules);
        WorkingLandscape(marketRules);
    }

    private static void WorkingLandscape(Balance rules)
    {
        var world = Simulation.New(rules, 42);
        Point capital = world.State.Nations[0].Capital;
        var pastureAt = capital + new Point(12, 1);
        Check(world.Place(0, BuildingKind.Pasture, pastureAt, out _), "Place a pasture in fertile land");
        var pasture = world.At(pastureAt)!;
        pasture.Progress = 1;
        var herd = world.GatherAt(pastureAt, 0);
        Check(herd is { Resource: Resource.Food } && herd.Value.Farm == pasture.Id, "Pastures provide a real gathering source");
        var worker = world.State.Citizens.Values.First(p => p.Nation == 0);
        Check(world.OrderWorkers(0, [worker.Id], pastureAt, herd) == 1, "Workers can harvest the pasture");
        bool delivered = false;
        world.Sound += (cue, _, nation) => delivered |= cue == GameCue.Delivery && nation == 0;
        for (int i = 0; i < rules.TickRate * 18 && !delivered; i++) world.Advance();
        Check(delivered, "Pasture food is delivered physically");
        var officeAt = capital + new Point(14, -10);
        Check(world.Place(0, BuildingKind.CivicOffice, officeAt, out _), "Place a future ruin");
        var office = world.At(officeAt)!;
        office.Progress = 1;
        office.Health = 0;
        for (int i = 0; i < rules.TickRate; i++) world.Advance();
        Check(world.RuinAt(officeAt)?.Id == office.Id, "Destroyed buildings leave an inspectable ruin");
        Check(world.Rebuild(0, office.Id) is null && world.At(officeAt) is { Complete: false },
            "Rebuilding a ruin funds fresh construction at its original site");
        Check(world.Cancel(0, world.At(officeAt)!.Id) && world.RuinAt(officeAt)?.Id == office.Id,
            "Cancelling restoration puts the historical ruin back");
        Console.WriteLine("Working landscape: pasture food is hauled and ruins remain recoverable across interrupted restoration.");
    }

    private static void Improvements(Balance rules)
    {
        var world = Simulation.New(rules, 42);
        var hall = world.State.Buildings.Values.First(b => b.Nation == 0);
        var crew = world.State.Citizens.Values.Where(p => p.Nation == 0).Select(p => p.Id).ToArray();
        Check(world.StartImprovement(0, hall.Id, ImprovementKind.Upgrade) is null, "A funded early hall upgrade can start");
        Check(world.OrderConstruction(0, crew, hall.Id) == 5, "Manual workers can improve a finished hall");
        for (int i = 0; i < rules.TickRate * 5; i++) world.Advance();
        Check(hall.Improvement is { Progress: > 0 and < 1 } && hall.Complete, "Occupied halls stay open during improvements");
        var reload = Simulation.Load(rules, world.Save());
        for (int i = 0; i < rules.TickRate * 19; i++)
        {
            world.Advance();
            reload.Advance();
        }
        Check(hall.Level == 2 && world.Beds(0) == 14 && world.Save() == reload.Save(),
            "A same-ID hall gains beds and survives a save midway through upgrading");
        hall.Health -= 170;
        Check(world.StartImprovement(0, hall.Id, ImprovementKind.Repair) is null && world.OrderConstruction(0, crew, hall.Id) == 5,
            "A funded repair uses a manual crew");
        for (int i = 0; i < rules.TickRate * 17; i++) world.Advance();
        Check(hall.Health >= world.MaxStructureHealth(hall) - .01f && hall.Improvement is null && hall.Level == 2,
            "Repair restores integrity and retains the original identity and level");
        Point pavement = hall.Position + new Point(0, 9);
        Check(world.Place(0, BuildingKind.Road, pavement, out _), "Place the paving migration fixture");
        var road = world.At(pavement)!;
        road.Progress = 1;
        var old = System.Text.Json.Nodes.JsonNode.Parse(world.Save())!;
        old["Version"] = 9;
        var restored = Simulation.Load(rules, old.ToJsonString());
        Check(restored.State.Buildings[road.Id].Level == 3 && restored.RoadBonus(restored.State.Buildings[road.Id]) == .5f,
            "Existing paving retains its former speed bonus on migration");
        Console.WriteLine("Improvements: visible work retains occupied sites, upgrades add beds, repairs restore integrity and legacy paving retains speed.");
    }

    private static void GateTraffic(Balance rules)
    {
        var world = Simulation.New(rules, 42);
        Point capital = world.State.Nations[0].Capital;
        Point crossing = capital + new Point(0, 11);
        Building? gate = null;
        for (int i = -3; i <= 3; i++)
        {
            var point = crossing + new Point(i * Simulation.WallSpacing, 0);
            var type = i == 0 ? BuildingKind.Gate : BuildingKind.Wall;
            Check(world.Place(0, type, point, out var reason), $"Set up a gate approach. {reason}");
            var piece = world.At(point)!;
            piece.Progress = 1;
            if (i == 0) gate = piece;
        }
        world.State.RoadRevision++;
        Check(gate is not null, "Gate placed");
        var people = world.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        Point outside = crossing + new Point(0, 4), inside = crossing - new Point(0, 4);
        for (int i = 0; i < 4; i++)
        {
            var soldier = people[i];
            soldier.Unit = UnitKind.Scout;
            float offset = (i % 2 - .5f) * 1.2f;
            var start = i < 2 ? inside : outside;
            var target = i < 2 ? outside : inside;
            soldier.Position = start + new Point(offset, 0);
            Check(world.Command(0, [soldier.Id], Order.Move, target + new Point(offset, 0), Formation.Column) == 1,
                "A traveller can use the friendly gate");
        }
        for (int t = 0; t < rules.TickRate * 18; t++) world.Advance();
        Check(people.Take(4).All(p => p.Position.DistanceTo(p.OrderPoint) < 1.1f),
            "Opposing groups pass through the same narrow gateway");

        var hauler = people[4];
        hauler.Position = outside + new Point(.1f, .8f);
        hauler.Cargo = 3;
        hauler.CargoKind = Resource.Food;
        hauler.Path.Clear();
        hauler.Waypoint = 0;
        hauler.NextAction = 0;
        int budget = rules.TickRate * 3;
        while (!hauler.Moving && budget-- > 0) world.Advance();
        Check(hauler.Moving && hauler.Activity == Activity.Hauling, "Hauler starts a real delivery through the open defences");
        Check(world.ToggleGate(0, gate!.Id), "Lock the gate during delivery");
        for (int t = 0; t < rules.TickRate * 22 && hauler.Cargo > 0; t++)
        {
            world.Advance();
            Check(!world.BlocksMovement(0, hauler.Position), "The in-flight delivery never tunnels across locked walls");
        }
        Check(hauler.Cargo == 0 && hauler.RouteRoadRevision == world.State.RoadRevision, "The delivery arrives using a valid detour");
        Console.WriteLine("Gate navigation: opposing traffic passed a shared opening and a loaded worker detoured after locking it.");
    }

    private static void RemoteSettlement(Balance rules)
    {
        var world = Simulation.New(rules, 42);
        Point capital = world.State.Nations[0].Capital;
        Building Complete(BuildingKind kind, IEnumerable<Point> proposals)
        {
            foreach (Point point in proposals)
            {
                if (!world.Place(0, kind, point, out _)) continue;
                var site = world.At(point)!;
                site.Progress = 1;
                world.State.RoadRevision++;
                return site;
            }
            throw new InvalidOperationException($"No viable {kind} site for the remote settlement fixture.");
        }

        var ironSites = world.Terrain.Deposits.Where(d => d.Kind == DepositKind.Iron && d.Position.DistanceTo(capital) <= 73);
        var mine = Complete(BuildingKind.IronMine, ironSites.SelectMany(deposit => Enumerable.Range(0, 640)
            .Select(i => deposit.Position + Point.Polar(i * 2.399963f, MathF.Sqrt(i) * .54f)))
            .Where(p => p.DistanceTo(capital) >= rules.Settlements.IndependenceDistance));
        var iron = ironSites.MinBy(d => d.Position.DistanceTo(mine.Position));
        var house = Complete(BuildingKind.House, Enumerable.Range(0, 120)
            .Select(i => mine.Position + Point.Polar(i * 2.399963f, 6.8f + i * .06f))
            .Where(p => p.DistanceTo(capital) >= rules.Settlements.IndependenceDistance));
        var miners = world.State.Citizens.Values.Where(p => p.Nation == 0).Select(p => p.Id).ToArray();
        Check(world.OrderWorkers(0, miners, iron.Position, world.GatherAt(iron.Position, 0)) == 5, "Assign real workers to the remote mine");
        for (int i = 0; i < 8 * rules.TickRate * rules.SecondsPerDay; i++) world.Advance();
        var village = world.State.Settlements.Values.FirstOrDefault(t => t.Nation == 0 && !t.Capital);
        Check(village is { Residents: >= 5, Tier: SettlementTier.Hamlet } && house.Settlement == village.Id,
            $"A remote productive community founds a hamlet after real moves and sustained jobs. Homes {world.Residents(house.Id)}, candidates {world.State.SettlementCandidates.Count}");
        Check(world.State.Citizens.Values.Where(p => p.Nation == 0 && p.Home == house.Id).All(p => p.WorkOrder == WorkerOrder.Gather || p.Parent > 0),
            "Workers living near the mine retain their orders and household residents count once");
        Check(world.RenameSettlement(0, village!.Id, "Iron Ford"), "Rename the organically founded settlement");
        var reloaded = Simulation.Load(rules, world.Save());
        Check(reloaded.State.Settlements[village.Id].Name == "Iron Ford" &&
            reloaded.State.History.Any(e => e.Kind == HistoricalEventKind.SettlementFounded && e.Subject == village.Id && e.Nation == 0 &&
                e.Cause == "Sustained local homes and employment"), "The hamlet retains its identity and founding record after reload");
        Console.WriteLine("Settlement growth: real workers moved closer to iron extraction and founded a persisted hamlet.");
    }

    private static void WorldSizes(Balance rules)
    {
        WorldSettings[] cases = [new(MapSize.Small, 1), new(MapSize.Small, 2), WorldSettings.Standard,
            new(MapSize.Standard, 8), new(MapSize.Large, 12), new(MapSize.Huge, 20)];
        foreach (var settings in cases)
        {
            var campaign = Simulation.New(rules, 2412, world: settings);
            Check(campaign.State.Nations.Count == settings.Nations && campaign.Terrain.Half == settings.HalfExtent,
                $"The {settings.Size} world preserves the requested {settings.Nations} nations");
            Check(campaign.State.Nations.All(n => campaign.Population(n.Id) == 5 && n.Amount(Resource.Food) == 84 &&
                n.Amount(Resource.Wood) == 300 && n.Amount(Resource.Stone) == 200 && n.Amount(Resource.Gold) == 100),
                "Every starting nation uses the actual opening balance");
            Check(campaign.State.Nations.Select(n => n.Name).Distinct().Count() == settings.Nations &&
                campaign.State.Nations.All(n => campaign.Borders.OwnerAt(n.Capital) == n.Id), "Distinct rosters and capital ownership");
            var clone = Simulation.Load(rules, campaign.Save());
            Check(clone.Terrain.Capitals.SequenceEqual(campaign.Terrain.Capitals) && clone.Save() == campaign.Save(),
                $"{settings.Nations} nations preserve geometry and data on reload");
        }
        Check(new WorldSettings(MapSize.Small, 20).Problem is not null, "Invalid combinations show a reason");
        Console.WriteLine("Configurable worlds: 1, 2, 3, 8, 12 and 20 nations open and preserve their maps on reload.");
    }
    private static void SaveLibrary(Balance rules, Simulation world)
    {
        string directory = Path.Combine(Path.GetTempPath(), $"sovereign-slots-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            string legacy = Path.Combine(directory, "legacy.json");
            var old = System.Text.Json.Nodes.JsonNode.Parse(world.Save())!;
            old["Version"] = 6;
            File.WriteAllText(legacy, old.ToJsonString());
            var library = new CampaignSaves(directory, legacy);
            var original = library.Load(rules, Guid.Empty);
            Check(original.World.Tick == world.Tick && original.World.State.Version == Simulation.SaveVersion, "Legacy schema 6 stays loadable");
            byte[] originalFile = File.ReadAllBytes(legacy);

            Guid campaign = Guid.NewGuid(), otherCampaign = Guid.NewGuid();
            var manual = library.Write(world, campaign, "Test campaign", SaveSlotKind.Manual);
            var quick = library.Write(world, campaign, "Quick", SaveSlotKind.Quick);
            long checkpoint = world.Tick;
            world.Advance();
            Check(library.Write(world, campaign, "Quick", SaveSlotKind.Quick).Id == quick.Id, "Quicksaves use a stable per-campaign slot");
            string quickPath = Path.Combine(directory, quick.Id.ToString("N") + ".save");
            File.WriteAllText(quickPath + ".tmp", "Interrupted write");
            Check(library.Load(rules, quick.Id).World.Tick == world.Tick, "Unfinished temporary writes are ignored");
            File.WriteAllText(quickPath, "Corrupt primary");
            var recovered = library.Load(rules, quick.Id);
            Check(recovered.Recovered && recovered.World.Tick == checkpoint, "Damaged primary recovers the previous valid snapshot");
            library.Write(world, campaign, "Quick", SaveSlotKind.Quick);
            Check(!library.Load(rules, quick.Id).Recovered && File.Exists(quickPath + ".bak"), "Repair retains a healthy backup");

            for (int day = 11; day <= 71; day += 10)
            {
                int rotation = CampaignSaves.RotationIndex(day, 10, 5);
                library.Write(world, campaign, $"Auto {day}", SaveSlotKind.Automatic, rotation);
            }
            library.Write(world, otherCampaign, "Other campaign", SaveSlotKind.Automatic, 0);
            Check(library.List(rules).Count(e => e.Slot is { Kind: SaveSlotKind.Automatic } s && s.Campaign == campaign) == 5 &&
                library.List(rules).Count(e => e.Slot?.Campaign == otherCampaign) == 1,
                "The automatic rotation is bounded and independent for every campaign");
            Check(library.Rename(manual.Id, "New name").Name == library.Load(rules, manual.Id).Slot.Name, "Save rename persists");
            library.Delete(manual.Id);
            Check(library.List(rules).All(e => e.Id != manual.Id), "Deleted slots do not return through their backups");
            Check(File.ReadAllBytes(legacy).SequenceEqual(originalFile), "The original file is preserved byte for byte");
        }
        finally
        {
            foreach (var file in Directory.EnumerateFiles(directory)) File.Delete(file);
            Directory.Delete(directory);
        }
        Console.WriteLine("Campaign saves: schema 6 loading, quicksave recovery, interrupted writes, rename, deletion and independent rotation.");
    }

    private static void Check(bool pass, string reason)
    {
        if (!pass) throw new InvalidOperationException(reason);
    }
}
