using Sovereign.Core;

internal static class AdministrationChecks
{
    private static void Check(bool valid, string problem)
    {
        if (!valid) throw new InvalidOperationException(problem);
    }

    private static void RunTicks(Simulation sim, int count)
    {
        for (int i = 0; i < count; i++) sim.Advance();
    }

    private static void ArchiveCapture(Balance rules)
    {
        var sim = Simulation.New(rules, 42, world: WorldSettings.Standard with { Reconnaissance = true });
        var source = sim.State;
        int id = source.NextId++;
        var entry = new ArchivedCitizen(id, 0, "Alex", "West", 0, 1, 70, 1, "Miller", "Age", 3, 0, [2, 3], 5);
        source.CitizenArchive[id] = entry;
        var frame = source.Atlas.Single();
        var expected = sim.Save();
        var copy = CampaignSnapshot.Capture(source);
        var date = copy.Atlas.Single();
        Check(ReferenceEquals(copy.CitizenArchive[id], entry) && ReferenceEquals(frame.Nations[0], date.Nations[0]) &&
            ReferenceEquals(frame.Settlements[0], date.Settlements[0]) && ReferenceEquals(frame.Statistics[0], date.Statistics[0]),
            "Immutable biographies and dated records can be shared");
        source.CitizenArchive[id] = entry with { Heirs = [4] };
        frame.Borders[0] ^= 1;
        frame.KnownBorders[0][0] ^= 1;
        frame.Settlements[0] = frame.Settlements[0] with { KnownBy = [99] };
        frame.Nations[0] = frame.Nations[0] with { Name = "Later" };
        frame.Statistics[0] = frame.Statistics[0] with { Population = 999 };
        Check(System.Text.Json.JsonSerializer.Serialize(copy, Balance.Json) == expected &&
            Simulation.Load(rules, expected).Save() == expected && copy.CitizenArchive[id].Heirs.SequenceEqual([2, 3]),
            "Live replacements, border bytes and viewer maps must stay separate from a save in progress");

        // Exercise the large-index path, including an obsolete live order,
        // removal, and a new occupant before the writer even starts.
        while (source.Citizens.Count < 520)
        {
            int next = source.NextId++;
            source.Citizens.Add(next, new Citizen { Id = next, Name = $"Carrier {next}", Path = [new Point(next, 3)] });
        }
        source.Citizens[source.NextId - 1].StepHints.Detours = [42];
        string atCapture = sim.Save();
        var deferred = CampaignSnapshot.CaptureForWrite(source);
        int last = source.NextId - 1;
        source.Citizens[last].Path.Clear();
        source.Citizens[last].Name = "Changed after capture";
        source.Citizens.Remove(last - 1);
        source.Citizens.Add(source.NextId, new Citizen { Id = source.NextId });
        Check(!deferred.IsValueCreated, "Large indexes must wait for the writer.");
        var assembled = Task.Run(() => deferred.Value).GetAwaiter().GetResult();
        Check(ReferenceEquals(assembled, deferred.Value) && assembled.Citizens[last].StepHints.Detours is null &&
            System.Text.Json.JsonSerializer.Serialize(assembled, Balance.Json) == atCapture,
            "Deferred indexes changed the captured tick or reused a live resident.");
    }

    private static void VerifySoakLog(Balance rules)
    {
        var game = Simulation.New(rules, 42, world: new WorldSettings(LocalStores: true));
        var group = game.State.Citizens.Values.ToArray();
        group[0].Activity = Activity.Building;
        group[1].Freight = new FreightOrder { Loaded = true };
        group[1].Cargo = 2;
        group[2].Unit = UnitKind.Infantry;
        group[2].ShortMeals = 1;
        var farms = Simulation.New(rules, 42);
        var owner = farms.State.Nations[0];
        var plot = owner.Capital + new Point(12, 1);
        Check(farms.Place(0, BuildingKind.Farm, plot, out string reason), reason);
        var field = farms.At(plot)!;
        field.Progress = 1;
        var workers = farms.State.Citizens.Values.Where(c => c.Nation == 0).Take(2).ToArray();
        foreach (var worker in workers) worker.Workplace = field.Id;
        workers[0].Activity = Activity.Gathering;
        workers[1].CargoKind = Resource.Food;
        workers[1].Cargo = 3;
        owner.Stock[(int)Resource.Food] = farms.Storage(0, Resource.Food);
        string path = Path.Combine(Path.GetTempPath(), $"Sovereign-{Guid.NewGuid():N}.soak.tsv");
        string before = game.Save();
        try
        {
            using (var log = new SoakLog(path))
            {
                log.Observe(game, 2.25);
                log.Observe(game, 1.5);
                log.WriteDay(game, 1.5, 4.125, 100);
                Check(game.Save() == before, "Measuring a day altered the simulation.");
                group[1].Cargo = 0;
                group[2].ShortMeals = 0;
                log.Observe(game, .25);
                log.WriteDay(farms, .25, 0, 0);
            }
            var rows = File.ReadAllLines(path);
            Check(rows.Length == 3, "Expected one soak log entry per day.");
            var header = rows[0].Split('\t');
            var first = header.Zip(rows[1].Split('\t')).ToDictionary(pair => pair.First, pair => pair.Second);
            var second = header.Zip(rows[2].Split('\t')).ToDictionary(pair => pair.First, pair => pair.Second);
            Check(first["SimulationMs"] == "3.750" && first["WorstTickMs"] == "2.250" &&
                first["BoundaryMs"] == "1.500" && first["CheckpointMs"] == "4.125" &&
                first["CheckpointBytes"] == "100" && first["Building"] == "1" &&
                first["ShortSoldiers"] == "1" && first["LoadedFreight"] == "1", "Missing day or checkpoint data.");
            Check(second["SimulationMs"] == "0.250" && second["WorstTickMs"] == "0.250" &&
                second["CheckpointBytes"] == "0" && second["ShortSoldiers"] == "0" &&
                second["LoadedFreight"] == "0", "Stale counters crossed a day boundary.");
            Check(int.Parse(first["AdultsAwaitingFirstRest"]) == group.Length - 1 &&
                first["FullNationalFoodStores"] == "0" && second["FullNationalFoodStores"] == "1" &&
                first["FieldWorkers"] == "0" && second["FieldWorkers"] == "2" &&
                second["GatheringFood"] == "1" && second["FieldLoads"] == "1",
                "Missing saturation, harvest or physical load at a completed field.");
            bool refused = false;
            try { using var duplicate = new SoakLog(path); }
            catch (IOException) { refused = true; }
            Check(refused && rows.SequenceEqual(File.ReadAllLines(path)), "A repeated run replaced an earlier log.");
        }
        finally { File.Delete(path); }
        Console.WriteLine("Soak log verified daily reset, stock in transit, protected output and unchanged campaign state.");
    }

    private static void DailyReport(Balance rules)
    {
        var sim = Simulation.New(rules, 42);
        var nation = sim.State.Nations[0];
        var crew = sim.State.Citizens.Values.Where(person => sim.CanOrder(person, 0)).Take(2).ToArray();
        crew[0].Unit = UnitKind.Infantry;
        var plot = nation.Capital + new Point(12, 1);
        Check(sim.Place(0, BuildingKind.Farm, plot, out string reason), reason);
        var field = sim.At(plot)!;
        field.Progress = 1;
        field.CropStock = rules.Buildings[field.Kind].Crops;
        sim.State.RoadRevision++;
        Check(sim.OrderWorkers(0, [crew[1].Id], plot, sim.GatherAt(plot, 0)) == 1, "Report test harvest");
        RunTicks(sim, (int)(rules.SecondsPerDay * rules.TickRate) - 1);
        float harvest = nation.HarvestToday;
        Check(harvest > 0, "Count a real harvest before the day ends");
        nation.Spend(Resource.Gold, nation.Amount(Resource.Gold));
        var continued = Simulation.Load(rules, sim.Save());
        sim.Advance();
        continued.Advance();
        Check(nation.LastHarvest == harvest && nation.MissedPay is { } shortfalls &&
            shortfalls.Any(item => item.Person == crew[0].Id && item.Upkeep && item.Amount > 0) &&
            shortfalls.Any(item => item.Person == crew[1].Id && !item.Upkeep && item.Amount > 0), "Daily harvest and unpaid jobs");
        var snapshot = CampaignSnapshot.Capture(sim.State);
        Check(sim.Save() == continued.Save() && snapshot.Nations[0].MissedPay!.SequenceEqual(nation.MissedPay!),
            "Daily report continuation");
        Console.WriteLine("Actual harvest, unpaid jobs, military upkeep and daily reporting passed.");
    }

    private static void IndependentRations(Balance rules)
    {
        // The route to a farmhouse in the seed 19 campaign grazed a steep
        // patch that lay between the long segment's two navigation samples.
        var coast = Simulation.New(rules, 19, world: WorldSettings.Standard with { LocalStores = true, Diplomacy = true });
        // These recorded waypoints belong to the legacy terrain. Recreate
        // that surface before replaying them, including the post-load leg.
        coast.State.VariedRelief = false;
        coast = Simulation.Load(rules, coast.Save());
        var scout = coast.State.Citizens.Values.First(c => c.Nation == 0);
        scout.Unit = UnitKind.Scout;
        scout.Position = new Point(32.622173f, -131.95334f);
        scout.Path = [new Point(26, -122), new Point(2, -102), new Point(-3.6232665f, -102.14896f)];
        scout.Destination = scout.OrderPoint = scout.Path[^1];
        scout.Order = Order.Move;
        scout.RouteRoadRevision = coast.State.RoadRevision;
        var replica = Simulation.Load(rules, coast.Save());
        RunTicks(coast, rules.TickRate * 10);
        RunTicks(replica, rules.TickRate * 10);
        Check(scout.Position.DistanceTo(scout.OrderPoint) < 1 && coast.Save() == replica.Save(),
            "A scout takes a legal step around a steep patch and completes the trip after reload");

        var sim = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true, Diplomacy = true });
        var capital = sim.State.Nations[0].Capital;
        var guards = sim.State.Citizens.Values.Where(p => p.Nation == 0).Take(2).ToArray();
        foreach (var guard in guards)
        {
            guard.Unit = UnitKind.Archer;
            guard.Activity = Activity.Guarding;
            guard.Order = Order.Hold;
            guard.OrderPoint = guard.Position = capital + new Point(guard == guards[0] ? 12 : -12, 7);
            guard.NextAction = 0;
            guard.Rations = 0;
        }
        RunTicks(sim, rules.TickRate);
        Check(guards.All(c => !c.Moving && !c.ReturningToSafety), "Human guards stay at their posts");
        sim.State.Nations[0].Computer = true;
        guards[1].ManualMilitaryOrder = true;
        float before = sim.State.Nations[0].Amount(Resource.Food);
        RunTicks(sim, rules.TickRate);
        Check(guards[0].Moving && guards[0].ReturningToSafety && guards[0].Rations == 0 &&
            !guards[1].Moving && !guards[1].ReturningToSafety, "Only the autonomous guard returns and food stays at the depot");
        var loaded = Simulation.Load(rules, sim.Save());
        RunTicks(sim, rules.TickRate * 5);
        RunTicks(loaded, rules.TickRate * 5);
        Check(sim.Save() == loaded.Save() && !guards[0].ReturningToSafety && guards[0].Rations == sim.RationCapacity &&
            guards[0].Stance == SoldierStance.Advance && !guards[1].Moving && guards[1].Rations == 0 &&
            Math.Abs(before - sim.State.Nations[0].Amount(Resource.Food) - sim.RationCapacity) < .001f,
            "The guard refills physically, restores stance and preserves explicit orders through reload");
        Console.WriteLine("Independent guards: player control, manual orders, physical collection and mid-return reload passed.");

        // Deliberately add one float of drift before the last physical withdrawal.
        var last = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true });
        var depot = last.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var archer = last.State.Citizens.Values.First(p => p.Nation == 0);
        archer.Unit = UnitKind.Archer;
        archer.Position = last.BuildingEntrance(depot);
        depot.Inventory![(int)Resource.Food] = rules.Meal;
        last.State.Nations[0].Stock[(int)Resource.Food] = MathF.BitDecrement(rules.Meal);
        RunTicks(last, rules.TickRate);
        Check(last.State.Nations[0].Amount(Resource.Food) == 0 && last.LocalStock(depot, Resource.Food) == 0 &&
              archer.Rations == rules.Meal, "Empty stores reconcile rounding without creating or losing a load");
    }

    private static void FullDepot(Balance rules, bool local)
    {
        var game = Simulation.New(rules, 42, world: new WorldSettings(LocalStores: local));
        var nation = game.State.Nations[0];
        var store = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var carrier = game.State.Citizens.Values.First(c => c.Nation == 0 && c.Id % 7 == 3);
        const Resource wood = Resource.Wood;
        float capacity = game.Storage(0, wood);
        nation.Stock[(int)wood] = capacity;
        if (local) store.Inventory![(int)wood] = capacity;
        carrier.Age = rules.RetirementAge + 1;
        carrier.CargoKind = wood;
        carrier.Cargo = 6;
        carrier.NextAction = 0;
        carrier.Storehouse = store.Id;
        carrier.Position = game.BuildingEntrance(store) + new Point(0, .4f);
        carrier.WorkOrder = WorkerOrder.Automatic;
        var manual = Simulation.Load(rules, game.Save());
        manual.State.Citizens[carrier.Id].WorkOrder = WorkerOrder.Gather;
        RunTicks(manual, 12);
        Check(manual.State.Citizens[carrier.Id].Cargo == 6 && manual.State.Buildings[store.Id].WaitingHarvest is null,
            "Manual cargo must stay on the worker at a full depot");
        RunTicks(game, 12);
        Check(carrier.Cargo == 0 && store.WaitingHarvest?[wood] == 6 &&
            nation.Amount(wood) == capacity && nation.ProducedToday[(int)wood] == 0,
            "Retiring worker unloaded but goods were neither spendable nor counted");
        var fork = CampaignSnapshot.Capture(game.State);
        var loaded = Simulation.Load(rules, game.Save());
        foreach (int spend in new[] { 2, 4 })
        {
            foreach (var branch in new[] { game, loaded })
            {
                if (local) branch.State.Buildings[store.Id].Inventory![(int)wood] -= spend;
                branch.State.Nations[0].Spend(wood, spend);
                RunTicks(branch, rules.TickRate);
            }
            Check(game.Save() == loaded.Save() && nation.Amount(wood) == capacity &&
                (!local || game.LocalStock(store, wood) == capacity) &&
                nation.ProducedToday[(int)wood] == (spend == 2 ? 2 : 6) &&
                (spend == 2 ? store.WaitingHarvest?[wood] == 4 : store.WaitingHarvest is null),
                "Queued harvest must enter stock exactly once across reload");
        }
        Check(fork.Buildings[store.Id].WaitingHarvest?[wood] == 6, "Detached save shared the live receipt queue");
        Console.WriteLine($"Full depot, local {local}. Retirement, manual cargo, partial receipt, snapshot isolation and reload passed.");
    }

    private static void CrossingTraffic()
    {
        var grid = new TrafficGrid();
        var people = Enumerable.Range(1, 1600).Select(id => new Citizen
        {
            Id = id, Nation = id % 3, Health = id % 23 == 0 ? 0 : 100,
            Position = new((id % 40 - 20) * .39f + (id % 7 == 0 ? 256 : 0), (id / 40 - 20) * .47f)
        }).ToArray();
        foreach (var person in people) grid.Add(person);
        grid.FinishCensus();
        var originals = people.Select(person => person.Position).ToArray();
        int hint = int.MaxValue;
        foreach (var person in people)
        {
            var from = person.Position;
            var next = from + Point.Polar(person.Id * 1.34f, 1.13f);
            bool room = !people.Any(other =>
            {
                if (other == person || person.Nation != other.Nation || other.Health <= 0) return false;
                float gap = (other.Position - next).LengthSquared;
                return gap < .45f * .45f && gap <= (other.Position - from).LengthSquared + .0001f;
            });
            Check(grid.RoomToStep(person, next) == room, $"Live spacing for traveler {person.Id}");
            Check(grid.RoomToStep(person, next, ref hint) == room &&
                grid.RoomToStep(person, next, ref hint) == room, $"Stale and repeated obstruction for {person.Id}");
            person.Position = next;
            grid.Moved(person, from);
        }
        var starts = new SpatialIndex<Citizen>(3);
        grid.IndexOrigins(starts);
        grid.IndexOrigins(starts);
        foreach (var bucket in people.GroupBy(p => (MathF.Floor(originals[p.Id - 1].X / 3), MathF.Floor(originals[p.Id - 1].Y / 3))))
            Check(starts.At(originals[bucket.First().Id - 1]).SequenceEqual(bucket),
                "Two construction sites must see one copy of each original occupant in census order");
        grid.Clear();
        for (int i = 0; i < 5000; i++)
            grid.Add(new Citizen { Id = i + 1, Position = new(i % 100, i / 100) });
        grid.FinishCensus();
        grid.Clear();
        grid.FinishCensus();
        Check(grid.RoomToStep(new Citizen(), new(99, 49)), "Dense census survived a population drop");
        foreach (var person in people) Check(grid.RoomToStep(new Citizen { Nation = person.Nation }, person.Position),
            "Previously occupied cell survived a new tick");
        var walker = new Citizen { Id = 8, Position = new(0, 0) };
        var blocker = new Citizen { Id = 5, Position = new(1, 0) };
        grid.Add(walker);
        grid.Add(blocker);
        Check(!grid.RoomToStep(walker, blocker.Position, ref hint) && hint > 0, "A live blocker must be checked");
        grid.Clear();
        grid.Add(blocker);
        grid.Add(walker);
        Check(!grid.RoomToStep(walker, blocker.Position, ref hint), "Changed roster order concealed a blocker");
        var old = blocker.Position;
        blocker.Position = new(2, 0);
        grid.Moved(blocker, old);
        Check(grid.RoomToStep(walker, old, ref hint), "A departed blocker must release the lane");
        Console.WriteLine("Live movement matches a full scan across negative coordinates and wrapped cells.");
    }

    private static void CapitalTerrain()
    {
        foreach (var geography in Enum.GetValues<Geography>())
        foreach (var world in new[] { WorldSettings.Standard, new WorldSettings(MapSize.Huge, 20) })
        foreach (bool varied in new[] { false, true })
        {
            var terrain = new Terrain(2412, world with { Geography = geography }, varied);
            float limit = varied ? .78f : 1.2f;
            Check(terrain.MaximumGrade == limit, "Campaign grade limit");
            foreach (var town in terrain.Capitals)
            for (int i = 0; i < 128; i++)
            foreach (float radius in new[] { i % 41, 40.99f, 41f, 41.01f, 42f, 56f })
            {
                Point p = town + Point.Polar(i * MathF.Tau / 128, radius);
                bool expected = Math.Abs(p.X) < terrain.Half - 1 && Math.Abs(p.Y) < terrain.Half - 1 &&
                    terrain.Height(p) > .36f && terrain.Slope(p) < limit;
                Check(terrain.Walkable(p) == expected, $"Walkability at {p} in {geography}");
            }
        }
        Console.WriteLine("Capital terrain and boundary samples match full height and slope checks.");
    }

    internal static void Run(Balance rules)
    {
        var paths = Simulation.New(rules, 42);
        paths.Navigation.VerifyIsolatedTargets(paths.State.Nations[0].Capital, new RoadNetwork(paths));
        Simulation.VerifyCatchmentReuse(rules);
        Simulation.VerifyConstructionRelief(rules);
        Simulation.VerifyOpeningCrew(rules);
        Simulation.VerifyHarvestEntrance(rules);
        SiegeChecks.Run(rules);
        FieldSupplyChecks.Run(rules);
        Simulation.VerifyConvoySecurity(rules);
        Simulation.VerifyFieldEquipment(rules);
        Simulation.VerifyFreightCarts(rules);
        Simulation.VerifyFreightRoutes(rules);
        Simulation.VerifySiegeSupply(rules);
        Simulation.VerifyCompanyRoutes(rules);
        Simulation.VerifyPlanner(rules);
        BarracksLane(rules);
        FieldOrders(rules);
        FullDepot(rules, false);
        FullDepot(rules, true);
        Simulation.VerifyStoreTotals(rules);
        CapitalTerrain();
        CrossingTraffic();
        IndependentRations(rules);
        ArchiveCapture(rules);
        DailyReport(rules);
        VerifySoakLog(rules);
        LossReports(rules);
        Workforce(rules);
        HeldWorkers(rules);
        Simulation.VerifyHousingMaterials(rules);
        foreach (bool local in new[] { false, true })
        {
            var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = local });
            var nation = world.State.Nations[0];
            Point seat = nation.Capital;
            var margins = new float[world.State.Nations.Count];
            for (int i = 0; i < 512; i++)
            {
                var point = seat + Point.Polar(i * 2.39f, i * .4f);
                world.Borders.SignedMargins(point, margins);
                for (int n = 0; n < margins.Length; n++)
                    Check(margins[n] == world.Borders.Signed(n, point), "Map border differs from reference query");
            }
            var edgeCase = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = local });
            float edge = rules.Buildings[BuildingKind.House].Radius + .5f;
            bool found = false;
            for (int x = -14; x <= 6 && !found; x++)
            for (int y = -14; y <= 6 && !found; y++)
            {
                Point origin = seat + new Point(x, y);
                var valid = (from row in Enumerable.Range(0, 3)
                    from column in Enumerable.Range(0, 3)
                    let p = origin + new Point(edge + column * (4 - edge), edge + row * (4 - edge))
                    where edgeCase.PlacementProblem(0, BuildingKind.House, p) is null
                    select (row, column, p)).ToArray();
                if (valid.Length != 1 || valid[0].row == 1 || valid[0].column == 1) continue;
                Check(edgeCase.DesignateHousing(0, origin, origin + new Point(8, 8)), "Minimum zone designation");
                var district = edgeCase.State.Nations[0].HousingDistricts.Values.Last();
                var corner = edgeCase.PreviewHousing(0, district.Bounds);
                if (!edgeCase.BuildDistrictHouse(0, district.Id, out _)) continue;
                Check(corner.Plots.Count == 1 && corner.Plots[0].DistanceTo(valid[0].p) < .001f, "Preview matches the corner-only plot");
                found = edgeCase.State.Buildings.Values.Last().Position.DistanceTo(valid[0].p) < .001f;
            }
            Check(found, "The only usable corner of an eight-metre zone must be found");
            Point low = seat + new Point(9, -14), high = seat + new Point(23, 5);
            Check(!world.DesignateHousing(0, low, low + new Point(7, 8)), "Reject narrow housing");
            Check(world.DesignateHousing(0, high, low), "Reverse drag");
            var zone = nation.HousingDistricts.Values.Single();
            Check(world.PreviewHousing(0, zone.Bounds).Plots.Count > 0, "Zoning preview found no plots");
            string beforePreview = world.Save();
            var sample = world.PreviewHousing(0, zone.Bounds);
            Check(sample.Message.Contains("crew and materials") && beforePreview == world.Save(), "Read-only access preview");
            var occupied = Simulation.Load(rules, beforePreview);
            foreach (var person in occupied.IdleWorkers(0).ToArray()) person.WorkOrder = WorkerOrder.Hold;
            Check(occupied.PreviewHousing(0, zone.Bounds).Message.Contains("No free builders"), "Occupied crew preview");
            var choice = Simulation.Load(rules, beforePreview);
            var chosen = choice.State.Nations[0].HousingDistricts[zone.Id];
            chosen.CapacityLimit = 1;
            var options = choice.PreviewHousing(0, chosen.Bounds, chosen.Compact, chosen);
            var house = rules.Buildings[BuildingKind.House];
            Check(options.Ready > 1 && options.Beds == house.Housing, "Limit caps beds without hiding alternatives");
            var lastPlot = options.Plots.Last(plot => !options.Blocked.ContainsKey(plot));
            Check(!occupied.BuildDistrictPlot(0, zone.Id, lastPlot, out var why) && why.Contains("No free builders"), "Recheck crew after preview");
            var oldStock = choice.State.Nations[0].Amount(Resource.Wood);
            Check(!choice.BuildDistrictPlot(0, zone.Id, seat, out _), "Reject off-grid selection");
            Check(choice.BuildDistrictPlot(0, zone.Id, lastPlot, out _), "Queue a specific plot in manual mode");
            var atPlot = choice.State.Buildings.Values.Single(b => b.HousingDistrict == zone.Id);
            Check(atPlot.Position == lastPlot && !choice.State.Nations[0].ConstructionAutomation &&
                choice.State.Citizens.Values.Count(c => c.Workplace == atPlot.Id) == house.Builders,
                "Survey starts the selected plot with one crew, preserving manual control");
            var full = choice.PreviewHousing(0, chosen.Bounds, chosen.Compact, chosen);
            string afterPayment = choice.Save();
            Check(full.Ready == 0 && full.Beds == 0 &&
                !choice.BuildDistrictPlot(0, zone.Id, options.Plots[0], out _) &&
                !choice.BuildDistrictPlot(0, zone.Id, lastPlot, out _) && choice.Save() == afterPayment,
                "Rechecking the limit must not charge twice");
            var continued = Simulation.Load(rules, afterPayment);
            RunTicks(choice, 450);
            RunTicks(continued, 450);
            Check(choice.Save() == continued.Save() && atPlot.Complete &&
                Math.Abs(oldStock - choice.State.Nations[0].Amount(Resource.Wood) - house.Cost[Resource.Wood]) < .001f,
                "Survey charges once and finishes the chosen plot, including after reload");
            var old = Simulation.Load(rules, world.Save());
            old.State.Version = 23;
            old.State.Nations[0].HousingDistricts.Clear();
            var migrated = Simulation.Load(rules, old.Save()).State.Nations[0];
            Check(migrated.HousingDistricts.Values.Single().Bounds == zone.Bounds && !migrated.ConstructionAutomation, "Legacy housing migration");
            Check(world.DesignateHousing(0, low, high), "Overlapping districts");
            float wood = nation.Amount(Resource.Wood);
            Check(world.BuildDistrictHouse(0, zone.Id, out string message), message);
            var project = world.State.Buildings.Values.Single(site => site.HousingDistrict == zone.Id);
            Check(zone.Bounds.Contains(project.Position, rules.Buildings[project.Kind].Radius), "Inside the zone");
            Check(world.DesignateHousing(0, high, low + new Point(2, 1), zone.Id), "Edit district");
            world.ClearHousing(0, zone.Id);
            Check(nation.HousingDistricts.Count == 1 && world.State.Buildings.ContainsKey(project.Id), "Deleting one zone preserves paid construction");
            RunTicks(world, 8);
            var resumed = Simulation.Load(rules, world.Save());
            RunTicks(world, 360);
            RunTicks(resumed, 360);
            Check(project.Complete && world.Save() == resumed.Save(), $"Paid construction continuation, local {local}");
            Check(Math.Abs(nation.Amount(Resource.Wood) - wood + rules.Buildings[project.Kind].Cost[Resource.Wood]) < .001f, "Housing material cost");
            Console.WriteLine($"Housing, migration and paid site continuation passed, local stores {local}.");
        }
        var sim = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true });
        var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var hall = sim.State.Buildings.Values.First();
        var front = sim.State.Nations[0].Capital + new Point(18, -9);
        for (int i = 0; i < 3; i++)
        {
            people[i].Unit = i == 0 ? UnitKind.Infantry : UnitKind.Archer;
            people[i].Position = front + new Point(0, i);
            people[i].Rations = i == 2 ? 0 : sim.RationCapacity;
        }
        var force = sim.FormCompany(0, [people[0].Id], "Guard")!;
        force.Rally = front;
        force.Casualties = 3;
        var commander = force.Commander;
        int foreign = sim.State.Citizens.Values.First(p => p.Nation == 1).Id;
        Check(sim.AddCompanyMembers(0, force.Id, [people[1].Id, people[2].Id, people[1].Id, foreign, people[3].Id]) == 2, "Roster eligibility");
        Check(force.Commander == commander && force.Casualties == 3 && force.Rally == front && sim.FieldSupply(force).AtRisk == 1, "Company identity and individual risk");
        var succession = Simulation.Load(rules, sim.Save());
        var sailors = succession.State.Companies[force.Id];
        var veteran = succession.State.Citizens[people[1].Id];
        veteran.Embarked = 81;
        veteran.Experience = 90;
        Check(succession.Demobilise(0, [veteran.Id]) == 0, "Disembark before demobilising");
        succession.State.Citizens[commander].Health = 0;
        RunTicks(succession, rules.TickRate);
        Check(sailors.Commander == people[2].Id && sailors.Casualties == 4, "Field officer succeeds the commander once");
        var marines = succession.FormCompany(0, [veteran.Id], "Marines")!;
        Check(succession.MergeCompanies(0, marines.Id, sailors.Id) == 1 && veteran.Embarked == 81 &&
            veteran.Company == sailors.Id && sailors.Commander == people[2].Id && sailors.Casualties == 4, "Embarked split and merge");
        force.CarrierLimit = 1;
        sim.SetAutomaticSupply(force, true);
        int warnings = 0;
        sim.Notified += notice =>
        {
            if (notice.Nation == 0 && notice.Text.Contains("Guard") && notice.Text.Contains("less than one day")) warnings++;
        };
        float stock = sim.LocalStock(hall, Resource.Food);
        for (int i = 0; i < 160 && !people.Any(p => p.Resupply is { Automatic: true } && p.Cargo > 0); i++) sim.Advance();
        Check(people.Any(p => p.Resupply is { Automatic: true } && p.Cargo > 0), "Carrier collected real food");
        Check(sim.LocalStock(hall, Resource.Food) < stock && sim.LocalStock(hall, Resource.Food) >= force.CivilianFoodReserve, "Stock and reserve");
        var copy = Simulation.Load(rules, sim.Save());
        RunTicks(sim, 100);
        RunTicks(copy, 100);
        Check(sim.Save() == copy.Save() && people[2].Rations > 0, "Supply arrival across reload");
        Check(warnings == 1, "One hungry soldier among healthy comrades should issue one warning");
        var paused = Simulation.Load(rules, sim.Save());
        paused.SetAdministrationPause(0, true);
        Check(!paused.State.Citizens.Values.Any(c => c.Nation == 0 && c.Resupply is { Automatic: true }) &&
            paused.State.Companies[force.Id].AutoResupply, "Pause releases carriers without losing preferences");
        var defence = paused.State.Companies[force.Id];
        paused.SetAdministrationPause(0, false);
        defence.ReturnWhenCritical = true;
        defence.MinimumHealth = 90;
        var guard = paused.State.Citizens[commander];
        guard.Health = 20;
        guard.Stance = SoldierStance.Defend;
        RunTicks(paused, 65);
        Check(guard.ReturningToSafety, "Critical soldier should retreat");
        paused.Command(0, [guard.Id], Order.Hold, guard.Position, Formation.Column);
        RunTicks(paused, 65);
        Check(guard.ManualMilitaryOrder && !guard.ReturningToSafety && guard.Stance == SoldierStance.Defend,
            "Manual order must override retreat and restore previous stance");
        var split = sim.FormCompany(0, [people[1].Id], "Scouts")!;
        Check(sim.MergeCompanies(0, split.Id, force.Id) == 1 && split.Archived && force.Members.Length == 3 && force.Casualties == 3, "Merge history");
        Check(sim.ArchiveCompany(0, force.Id) && people.Take(3).All(c => c.Company == 0 && c.Unit is not null), "Disband and retain enlisted status");
        var worker = people[4];
        sim.ReleaseWorkers(0, [worker.Id]);
        Check(sim.OrderWorkers(0, [worker.Id], front) == 1 && sim.QueueWorkerTask(0, [worker.Id], new WorkerTask(front + new Point(8, 0))) == 1, "Queue move");
        sim.SetAdministrationPause(0, true);
        RunTicks(sim, 100);
        Check(worker.PendingTasks is null && worker.WorkOrder == WorkerOrder.Hold, "Manual tasks survive automation pause");
        var directory = Path.Combine(Path.GetTempPath(), $"sovereign-admin-{Guid.NewGuid():N}");
        var slots = new CampaignSaves(directory);
        string originalState = sim.Save();
        var captured = slots.Capture(sim, Guid.NewGuid(), "Administration", SaveSlotKind.Automatic, 0, null);
        Check(!ReferenceEquals(sim.State.History, captured.World.History) && sim.State.History.Count > 0 &&
            ReferenceEquals(sim.State.History[0], captured.World.History[0]),
            "Capture must own its event list while sharing immutable entries.");
        var last = sim.State.History[^1];
        sim.State.History[^1] = last with { Witnesses = [97] };
        Check(captured.World.History[^1] == last, "Replacing live witness records changed the captured event.");
        sim.State.History[^1] = last;
        var write = Task.Run(() => slots.Write(captured));
        RunTicks(sim, 56);
        var saved = slots.Load(rules, write.GetAwaiter().GetResult().Id).World;
        Check(saved.Tick == captured.Tick && saved.Save() == originalState, "Snapshot tick and detached data");
        RunTicks(saved, 56);
        Check(sim.Save() == saved.Save(), "Background snapshot continuation");
        Check(slots.List(rules).Single().Slot!.Name == "Administration", "Cache before replacing a slot");
        var newer = slots.Capture(sim, captured.Slot.Campaign, "Updated snapshot", SaveSlotKind.Automatic, 0, null);
        string temporary = Path.Combine(directory, captured.Slot.Id.ToString("N") + ".save.tmp");
        using (var busy = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            bool failed = false;
            try { Task.Run(() => slots.Write(newer)).GetAwaiter().GetResult(); }
            catch (IOException) { failed = true; }
            Check(failed && slots.Load(rules, captured.Slot.Id).World.Save() == originalState,
                "A blocked autosave must leave the original slot readable");
        }
        slots.Write(newer);
        Check(slots.List(rules).Single().Slot!.Name == newer.Slot.Name &&
            slots.Load(rules, captured.Slot.Id).World.Tick == newer.Tick, "Retry updates the slot listing and tick");
        slots.Delete(captured.Slot.Id);
        Directory.Delete(directory);
        Console.WriteLine("Company transfers, supply conservation, manual queue and background save continuation passed.");
        var civil = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true, HostileStart = false });
        Check(!civil.AuthoriseOffer(0, 1, TreatyKind.WhitePeace) && civil.AuthoriseOffer(0, 1, TreatyKind.NonAggression),
            "Consent only covers specific permitted offers");
        civil.SetAdministrationPause(0, true);
        RunTicks(civil, 40);
        Check(civil.State.Nations[0].Administration.Mandates.Count == 1, "Paused administration must not send offers");
        civil = Simulation.Load(rules, civil.Save());
        civil.SetAdministrationPause(0, false);
        RunTicks(civil, 70);
        Check(civil.State.Nations[0].Administration.Mandates.Count == 0 &&
            civil.State.DiplomaticOffers.Values.Count(o => o.Proposer == 0 && o.Receiver == 1 && o.Kind == TreatyKind.NonAggression) == 1,
            "Authorise only one bounded offer across a save");
        InterruptedConvoy(rules);
        Reinforcement(rules);
        TwoTowns(rules);
        YieldAtDepot(rules);
        SharedEntrance(rules);
        foreach (var material in new[] { Resource.Food, Resource.Wood, Resource.Stone, Resource.Iron })
        foreach (bool local in new[] { false, true })
            BreakHaulingLoop(rules, material, local);
        RouteAdmission(rules);
    }

    private static void BreakHaulingLoop(Balance rules, Resource material, bool local)
    {
        var sim = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = local });
        var capital = sim.State.Nations[0].Capital;
        var hall = sim.State.Buildings.Values.First(b => b.Nation == 0);
        Check(Enumerable.Range(0, 24).Any(i => sim.Place(0, BuildingKind.Warehouse,
            capital + Point.Polar(i * MathF.Tau / 24, 14), out _)), "A delayed hauler needs a second receiving site");
        var second = sim.State.Buildings.Values.Last();
        second.Progress = 1;
        sim.State.RoadRevision++;
        sim.State.Nations[0].Computer = true;
        var carrier = sim.State.Citizens.Values.First(c => c.Nation == 0);
        int interval = (int)(rules.SecondsPerDay * rules.TickRate);
        sim.State.Tick = interval * 5 + carrier.Id % interval - 1;
        sim.State.LastDay = sim.Day;
        carrier.Activity = Activity.Hauling;
        carrier.CargoKind = material;
        carrier.WorkOrder = WorkerOrder.Automatic;
        carrier.Cargo = 4;
        carrier.Storehouse = hall.Id;
        carrier.NextAction = 1;
        carrier.TrafficWait = 3;
        carrier.Position = capital + new Point(12, 1);
        carrier.Destination = sim.BuildingEntrance(hall);
        carrier.Path = [carrier.Destination];
        carrier.Waypoint = 0;
        carrier.RouteRoadRevision = sim.State.RoadRevision;
        var saved = sim.Save();
        var replay = Simulation.Load(rules, saved);
        sim.Advance();
        replay.Advance();
        Check(carrier.Storehouse == second.Id && carrier.Cargo == 4 && sim.Save() == replay.Save(),
            "An overdue AI harvest must try another depot even when a repeated retreat resets its wait counter");
        var queued = Simulation.Load(rules, saved);
        queued.State.Tick += 5 * interval;
        queued.State.LastDay = queued.Day;
        var delayed = queued.State.Citizens[carrier.Id];
        Point origin = capital + new Point(6, 10);
        Point corner = origin + new Point(-2, 0);
        delayed.Position = origin;
        delayed.Path = [corner, delayed.Destination];
        var resumed = Simulation.Load(rules, queued.Save());
        queued.Advance();
        resumed.Advance();
        Check(delayed.Storehouse == second.Id && delayed.Path.Count >= 2 &&
            delayed.Path[0].DistanceTo(corner) > origin.DistanceTo(corner) + .5f &&
            delayed.Position.DistanceTo(origin) <= rules.WalkingSpeed / rules.TickRate + .001f &&
            delayed.Cargo == 4 && queued.Save() == resumed.Save(),
            "A long-delayed delivery needs a walkable way out before the new route. Keep cargo and normal movement speed.");
        foreach (string kind in new[] { "manual", "counted", "recent", "player", "unblocked", "full" })
        {
            var branch = Simulation.Load(rules, saved);
            var worker = branch.State.Citizens[carrier.Id];
            switch (kind)
            {
                case "manual": worker.WorkOrder = WorkerOrder.Gather; break;
                case "counted": worker.CargoAlreadyCounted = true; break;
                case "recent": worker.NextAction = branch.Time - 2; break;
                case "player": branch.State.Nations[0].Computer = false; break;
                case "unblocked": worker.TrafficWait = 0; break;
                case "full":
                    if (local)
                    {
                        var receiver = branch.State.Buildings[second.Id];
                        receiver.Inventory ??= new float[Nation.ResourceCount];
                        receiver.Inventory[(int)material] = branch.DepotCapacity(receiver, material) - 2;
                        branch.State.Nations[0].Stock[(int)material] += receiver.Inventory[(int)material];
                        break;
                    }
                    branch.State.Nations[0].Stock[(int)material] = branch.Storage(0, material);
                    branch.State.Buildings[second.Id].WaitingHarvest = new() { [material] = 40 };
                    break;
            }
            branch.Advance();
            Check(worker.Storehouse == hall.Id && worker.Cargo == 4, $"Do not divert {kind} deliveries");
        }
        Console.WriteLine($"Overdue {material} rerouting, receiving space, protected orders and reload passed. Local stores {local}.");
    }

    private static void SharedEntrance(Balance rules)
    {
        var world = Simulation.New(rules, 42);
        var hall = world.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var resident = world.State.Citizens.Values.First(c => c.Nation == 0 && c.Id % 2 == 0);
        resident.Home = hall.Id;
        resident.Activity = Activity.GoingHome;
        resident.WorkOrder = WorkerOrder.Automatic;
        resident.RestedDay = 1;
        resident.Position = world.BuildingEntrance(hall) + new Point(.8f, .6f);
        resident.Destination = hall.Position + new Point(0, -8);
        resident.Path = [resident.Position + new Point(7, 0), resident.Destination];
        resident.RouteRoadRevision = world.State.RoadRevision;
        resident.TrafficWait = 16;
        world.State.Tick = 10 * (int)(rules.SecondsPerDay * rules.TickRate) + 8 - resident.Id % 8 - 1;
        world.State.LastDay = world.Day;
        string saved = world.Save();
        var replay = Simulation.Load(rules, saved);
        Point before = resident.Position;
        world.Advance();
        replay.Advance();
        Check(resident.Position == before && resident.RestedDay == world.Day && !resident.Moving &&
            world.Save() == replay.Save(), "A delayed resident at their front door can rest in place across reload");
        foreach (string mode in new[] { "manual", "cargo", "distant", "recent" })
        {
            var branch = Simulation.Load(rules, saved);
            var person = branch.State.Citizens[resident.Id];
            if (mode == "manual") person.WorkOrder = WorkerOrder.Hold;
            if (mode == "cargo") person.Cargo = 3;
            if (mode == "distant") person.Position += new Point(0, 3);
            if (mode == "recent") person.RestedDay = branch.Day - 2;
            branch.Advance();
            Check(person.Moving && person.RestedDay < branch.Day, $"Preserve a {mode} journey at a shared entrance");
        }
    }

    private static void BarracksLane(Balance rules)
    {
        var sim = Simulation.New(rules, 42);
        var nation = sim.State.Nations[0];
        Check(sim.Place(0, BuildingKind.Barracks, nation.Capital + new Point(-13, 0), out string problem), problem);
        var yard = sim.State.Buildings.Values.Last();
        yard.Progress = 1;
        sim.State.RoadRevision++;
        var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(4).ToArray();
        var officer = people[0];
        officer.Unit = UnitKind.Infantry;
        officer.Position = officer.OrderPoint = yard.Position + new Point(0, 3.4f);
        officer.Activity = Activity.Guarding;
        officer.Order = Order.Hold;
        var hauler = people[1];
        hauler.Position = yard.Position + new Point(0, 4);
        hauler.CargoKind = Resource.Wood;
        hauler.Cargo = 4;
        hauler.Activity = Activity.Hauling;
        hauler.WorkOrder = WorkerOrder.Automatic;
        hauler.TrafficWait = 10;
        people[2].Position = hauler.Position + new Point(.46f, -.25f);
        people[3].Position = hauler.Position + new Point(-.46f, -.25f);
        people[2].NextAction = people[3].NextAction = 120;
        hauler.Destination = officer.Position + new Point(3, 0);
        hauler.Path = [officer.Position, hauler.Destination];
        hauler.RouteRoadRevision = sim.State.RoadRevision;
        hauler.NextAction = 1;
        nation.Computer = true;
        sim.State.Tick = rules.TickRate * 80 - 1;
        sim.State.LastDay = sim.Day;
        var saved = sim.Save();
        var replay = Simulation.Load(rules, saved);
        sim.Advance();
        replay.Advance();
        Check(sim.Save() == replay.Save() && officer.Order == Order.Move && officer.Moving &&
            officer.Position.DistanceTo(yard.Position) < 4 && officer.Destination.DistanceTo(yard.Position) >= 6 &&
            hauler.Cargo == 4, $"Clear a blocked yard on foot and preserve the cargo. Order {officer.Order}, wait {hauler.TrafficWait}");
        foreach (string mode in new[] { "player", "manual", "company", "recent" })
        {
            var branch = Simulation.Load(rules, saved);
            var sentinel = branch.State.Citizens[officer.Id];
            if (mode == "player") branch.State.Nations[0].Computer = false;
            if (mode == "manual") sentinel.ManualMilitaryOrder = true;
            if (mode == "company") branch.FormCompany(0, [sentinel.Id], "Watch");
            if (mode == "recent") branch.State.Citizens[hauler.Id].NextAction = branch.Time;
            branch.Advance();
            Check(!sentinel.Moving && sentinel.Order == Order.Hold, $"Do not redirect a guard in the {mode} case");
        }
        foreach (string mode in new[] { "commuter", "manual", "company", "recent", "hold" })
        {
            var branch = Simulation.Load(rules, saved);
            var sentinel = branch.State.Citizens[officer.Id];
            var walker = branch.State.Citizens[hauler.Id];
            branch.State.Tick = rules.TickRate * 400 - 1;
            branch.State.LastDay = branch.Day;
            walker.Home = branch.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall).Id;
            walker.Workplace = yard.Id;
            walker.Cargo = 0;
            walker.RestedDay = mode == "recent" ? branch.Day - 4 : 1;
            walker.Activity = Activity.GoingToWork;
            walker.Destination = yard.Position + new Point(0, 3);
            walker.Path = [walker.Destination];
            if (mode == "manual") sentinel.ManualMilitaryOrder = true;
            if (mode == "company") branch.FormCompany(0, [sentinel.Id], "Watch");
            if (mode == "hold") walker.WorkOrder = WorkerOrder.Hold;
            var other = Simulation.Load(rules, branch.Save());
            branch.Advance();
            other.Advance();
            Check(sentinel.Moving == (mode == "commuter") && branch.Save() == other.Save(),
                $"Guard clearance ({mode}) moving {sentinel.Moving}, wait {walker.TrafficWait}, {walker.Activity} home {walker.Home}, rested {walker.RestedDay}, order {walker.WorkOrder}, reload {branch.Save() == other.Save()}");
        }
        Console.WriteLine("Barracks access, commuters, company duty, human control and reload passed.");
    }

    private static void FieldOrders(Balance rules)
    {
        var sim = Simulation.New(rules, 42, world: WorldSettings.Standard with { Reconnaissance = true, Diplomacy = true });
        foreach (var country in sim.State.Nations) country.Computer = false;
        var squad = sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(3).ToArray();
        var rivals = sim.State.Citizens.Values.Where(c => c.Nation == 1).Take(2).ToArray();
        var archer = squad[0];
        archer.Unit = UnitKind.Archer;
        archer.Stance = SoldierStance.Advance;
        squad[2].Unit = UnitKind.FlagBearer;
        var worker = squad[1];
        Point here = sim.State.Nations[0].Capital + new Point(10, 1);
        archer.Position = here;
        worker.Position = here + new Point(1, 0);
        foreach (var p in squad.Concat(rivals)) p.NextAction = 100;
        int[] ids = [archer.Id];
        var escort = new FieldTarget(worker.Id, 0);
        var focus = new FieldTarget(rivals[1].Id, 1);
        Check(sim.Command(0, ids, Order.Focus, here, Formation.Line, objective: escort) == 0 &&
            sim.Command(0, ids, Order.Escort, here, Formation.Line, objective: focus) == 0 &&
            sim.Command(0, ids, Order.Focus, here, Formation.Line, objective: focus) == 0, "Reject invalid, hostile escort and neutral targets");
        Check(sim.Command(0, ids, Order.Escort, default, Formation.Line, objective: escort) == 1, "Guard a worker");
        worker.Position = here + new Point(1, 8);
        var loaded = Simulation.Load(rules, sim.Save());
        RunTicks(sim, rules.TickRate * 4);
        RunTicks(loaded, rules.TickRate * 4);
        Check(sim.Save() == loaded.Save() && archer.Position.DistanceTo(worker.Position) < 4 &&
            archer.Order == Order.Escort, $"Follow a moving worker across reload. Gap {archer.Position.DistanceTo(worker.Position)}");
        sim.State.Nations[0].Intel.Nations.Add(1);
        sim.State.Nations[1].Intel.Nations.Add(0);
        Check(sim.DeclareWar(0, 1, "Field orders") is null, "Field order test needs a legal war");
        Check(sim.Command(0, ids, Order.Focus, here, Formation.Line, objective: focus) == 0 &&
            sim.QueueOrders(0, ids, Order.Focus, here, Formation.Line, focus) == 0 && archer.Order == Order.Escort,
            "Do not leak a hidden contact by ID or lose current orders");
        var home = rivals[1].Position;
        rivals[0].Position = archer.Position + new Point(2, 0);
        rivals[1].Position = archer.Position + new Point(4, 0);
        foreach (var foe in rivals) { foe.Unit = UnitKind.Infantry; foe.Stance = SoldierStance.Passive; }
        RunTicks(sim, rules.TickRate);
        float prior = rivals[1].Health, closer = rivals[0].Health;
        archer.NextAttack = 0;
        Check(sim.Command(0, [archer.Id, squad[2].Id], Order.Focus, here, Formation.Line, objective: focus) == 1 &&
            sim.QueueOrders(0, ids, Order.Escort, here, Formation.Line, escort) == 1,
            "Focus with armed troops, then queue a worker escort");
        loaded = Simulation.Load(rules, sim.Save());
        RunTicks(sim, rules.TickRate);
        RunTicks(loaded, rules.TickRate);
        Check(sim.Save() == loaded.Save() && rivals[1].Health < prior && rivals[0].Health == closer &&
            archer.Orders.Count == 1, "Select the designated enemy over a closer opponent and retain the queue");
        var peace = loaded.ProposeTreaty(0, 1, TreatyKind.WhitePeace);
        Check(peace.Offer is not null && loaded.AnswerTreaty(1, peace.Offer.Id, true) is null, "End the war");
        RunTicks(loaded, rules.TickRate * 2);
        Check(loaded.State.Citizens[archer.Id] is { Order: Order.Hold, Objective: null, Orders.Count: 0 },
            "Ratifying peace demobilises troops and discards outstanding targets and queued orders");
        rivals[1].Position = home;
        RunTicks(sim, rules.TickRate * 2);
        Check(archer.Order == Order.Escort && archer.Objective == escort && archer.Orders.Count == 0,
            "Contact lost under fog must not reveal the target's new position");
        Check(sim.Command(0, ids, Order.Hold, default, Formation.Line) == 1 && archer.Objective is null,
            "A stop order releases the protected worker");
        var building = sim.State.Buildings.Values.First(s => s.Nation == 1);
        var objective = new FieldTarget(building.Id, 1, true);
        Check(sim.Command(0, ids, Order.Focus, default, Formation.Line, objective: objective) == 0,
            "Unseen buildings cannot be marked for bombardment");
        building.Position = archer.Position + new Point(6, 0);
        sim.State.RoadRevision++;
        RunTicks(sim, rules.TickRate);
        Check(sim.Command(0, ids, Order.Focus, default, Formation.Line, objective: objective) == 1 &&
            archer.Objective == objective, "Mark a visible hostile site for focused fire");
        float health = building.Health;
        archer.NextAttack = 0;
        RunTicks(sim, rules.TickRate);
        Check(building.Health < health, "Focus fire can hit a hostile site despite a closer soldier");
        building.Nation = 0;
        RunTicks(sim, rules.TickRate);
        Check(archer.Objective is null && archer.Order == Order.Hold, "Captured buildings are released from targeting");
        Console.WriteLine("Worker escort, focus fire, visibility, peace, queued follow-up and reload passed.");
    }

    private static void YieldAtDepot(Balance rules)
    {
        var sim = Simulation.New(rules, 42);
        var crew = sim.IdleWorkers(0).Take(4).ToArray();
        var carrier = crew[0];
        Point door = sim.State.Nations[0].Capital + new Point(12, 1);
        foreach (var worker in crew) worker.NextAction = 100;
        crew[1].Position = door + new Point(.52f, 0);
        crew[2].Position = door + new Point(.25f, .46f);
        crew[3].Position = door + new Point(.25f, -.46f);
        carrier.Position = door;
        carrier.CargoKind = Resource.Food;
        carrier.Cargo = 4;
        carrier.Destination = door + new Point(3, 0);
        carrier.Path = [carrier.Destination];
        carrier.Waypoint = 0;
        carrier.RouteRoadRevision = sim.State.RoadRevision;
        carrier.TrafficWait = 120;
        var replay = Simulation.Load(rules, sim.Save());
        for (int i = 0; i < 8 && carrier.Position == door; i++)
        {
            sim.Advance();
            replay.Advance();
        }
        Check(carrier.Position.X < door.X && carrier.Position.DistanceTo(door) <= .441f &&
            crew.Skip(1).All(person => person.Position.DistanceTo(carrier.Position) >= .45f) &&
            carrier.Cargo == 4 && carrier.Moving && !sim.BlocksMovement(0, carrier.Position) &&
            sim.Save() == replay.Save(), "A boxed-in hauler must yield safely without losing cargo or its route");
        Console.WriteLine("Congested depot retreat, spacing, cargo and save continuation passed.");
    }

    private static void RouteAdmission(Balance rules)
    {
        rules.StartingCitizens = 60;
        var sim = Simulation.New(rules, 42);
        var people = sim.IdleWorkers(0).Take(40).ToArray();
        var goal = sim.State.Nations[0].Capital + new Point(12, 1);
        Check(people.Length == 40, "Crowd fixture needs forty workers");
        foreach (var person in people)
        {
            person.Destination = goal;
            person.Path = [goal];
            person.Waypoint = 0;
            person.TrafficWait = 2;
        }
        people[^1].WorkOrder = WorkerOrder.Hold;
        sim.State.RoadRevision++;
        sim.Advance();
        Check(people.Count(p => p.RouteRoadRevision == sim.State.RoadRevision) == 12 &&
            people[^1].RouteRoadRevision == sim.State.RoadRevision && people[15].RouteDeferredAt == sim.Tick,
            "Manual orders precede equal-age automatic work within the twelve-route budget");
        var resumed = Simulation.Load(rules, sim.Save());
        for (int i = 0; i < 7; i++)
        {
            sim.Advance();
            resumed.Advance();
            Check(sim.Save() == resumed.Save(), $"Deferred route order diverged at {sim.Tick}");
        }
        Check(people.All(p => p.RouteDeferredAt == 0), "Stale queue did not drain after the topology stabilised");
        Console.WriteLine("Prioritised route admission, bounded crowd wait and mid-backlog reload passed.");
    }

    // A reproducible combined load, kept separate from the natural-population benchmark.
    internal static void Soak(Balance rules, bool transfer)
    {
        rules.StartingCitizens = 24;
        rules.StartingStock[Resource.Food] = 540;
        var sim = Simulation.New(rules, 2412, world: new WorldSettings(MapSize.Huge, 20, LocalStores: true, Diplomacy: true));
        var seat = sim.State.Nations[0].Capital;
        var hall = sim.State.Buildings.Values.First(site => site.Nation == 0);
        Check(Enumerable.Range(0, 24).Any(i => sim.Place(0, BuildingKind.Warehouse,
            seat + Point.Polar(i * MathF.Tau / 24, 14), out _)), "Place a second freight depot");
        var receiver = sim.State.Buildings.Values.Last();
        receiver.Progress = 1;
        sim.State.RoadRevision++;
        var people = sim.State.Citizens.Values.Where(c => sim.CanOrder(c, 0)).ToArray();
        int[] army = people.Take(10).Select(c => c.Id).ToArray();
        int borderTown = 0;
        if (transfer)
        {
            // Start with a populated border hamlet. The peace offer and resulting
            // change of ownership go through the campaign's real diplomatic rules.
            var point = Enumerable.Range(0, 48).Select(i => seat + Point.Polar(i * MathF.Tau / 48, 46))
                .First(p => sim.PlacementProblem(0, BuildingKind.TownHall, p) is null);
            Check(sim.Place(0, BuildingKind.TownHall, point, out var reason), reason);
            var remote = sim.State.Buildings.Values.Last();
            remote.Progress = 1;
            // Fill all four beds so the capital's hauler cannot move here during setup.
            remote.HousingCapacity = 4;
            remote.Settlement = borderTown = sim.State.NextSettlementId++;
            sim.State.Settlements.Add(borderTown, new Settlement { Id = borderTown, Nation = 0,
                Name = "East bank", Center = point, AnchorBuilding = remote.Id, Residents = 4 });
            foreach (var person in people.TakeLast(4))
            {
                person.Home = remote.Id;
                person.Position = point + Point.Polar(person.Id, 7);
            }
            sim.State.Nations[0].Intel.Nations.Add(1);
            sim.State.Nations[1].Intel.Nations.Add(0);
            Check(sim.DeclareWar(0, 1, "Disputed border hamlet") is null, "Soak war");
            sim.State.RoadRevision++;
        }
        foreach (int id in army)
        {
            var person = sim.State.Citizens[id];
            person.Unit = UnitKind.Infantry;
            person.Rations = rules.Meal;
            person.Stance = SoldierStance.Defend;
        }
        sim = Simulation.Load(rules, sim.Save());
        var company = sim.FormCompany(0, army, "Marching guard")!;
        sim.SetAutomaticSupply(company, true);
        Check(sim.AssignFreight(0, [people[12].Id], hall.Id, receiver.Id, Resource.Food, 70, 55) == 1, "Assign freight");
        sim.SetConstructionAutomation(0, true);
        string path = Path.Combine(Path.GetTempPath(), $"sovereign-soak-{Guid.NewGuid():N}");
        var saves = new CampaignSaves(path);
        Guid campaign = Guid.NewGuid();
        var previous = Simulation.Load(rules, sim.Save());
        long oldest = 0, peakMemory = 0;
        int peakRequests = 0, deliveries = 0, peakVacancies = 0;
        float freight = 0;
        int dayTicks = (int)(rules.SecondsPerDay * rules.TickRate);
        for (int day = 1; day <= 12; day++)
        {
            Point destination = seat + Point.Polar(day * .67f, 24);
            foreach (var world in new[] { sim, previous })
            {
                if (transfer && day == 3)
                {
                    var hauler = world.State.Citizens[people[12].Id];
                    var route = hauler.Freight;
                    float cargo = hauler.Cargo;
                    var unaffected = world.State.Citizens.Values.Where(c => c.Resupply?.Company == company.Id &&
                        c.Resupply.Depot == hall.Id).Select(c => (Worker: c, Order: c.Resupply, Cargo: c.Cargo)).ToArray();
                    var terms = new SettlementPeaceTerms(borderTown, false, true, 0);
                    var treaty = world.ProposeTreaty(0, 1, TreatyKind.WhitePeace, settlementTerms: terms);
                    Check(treaty.Offer is not null && world.AnswerTreaty(1, treaty.Offer.Id, true) is null &&
                        world.State.Settlements[borderTown].Nation == 1, "Transfer the occupied town during freight and resupply");
                    Check(route is not null && hauler.Freight == route && hauler.Cargo == cargo &&
                        unaffected.All(x => x.Worker.Cargo == x.Cargo && (x.Worker.Nation == 0
                            ? x.Worker.Resupply == x.Order : x.Worker.Resupply is null)),
                        "Preserve local orders and loads, releasing carriers who change allegiance");
                }
                Check(world.Command(0, army, Order.Move, destination, Formation.Column) > 0, "Issue formation move");
            }
            long last = company.LastRationDelivery;
            for (int step = 0; step < dayTicks; step++)
            {
                sim.Advance();
                previous.Advance();
                oldest = Math.Max(oldest, sim.OldestReplanTicks);
                peakRequests = Math.Max(peakRequests, sim.PendingReplans);
                if (company.LastRationDelivery != last) { last = company.LastRationDelivery; deliveries++; }
                freight = Math.Max(freight, sim.State.Citizens[people[12].Id].Freight?.Delivered ?? 0);
            }
            int vacancies = sim.State.Buildings.Values.Where(site => site.Complete && site.Health > 0)
                .Sum(site => Math.Max(0, sim.StaffingLimit(site) - sim.Workers(site.Id)));
            peakVacancies = Math.Max(peakVacancies, vacancies);
            peakMemory = Math.Max(peakMemory, GC.GetTotalMemory(false));
            string state = sim.Save();
            Check(state == previous.Save(), $"Daily reload diverged at tick {sim.Tick}");
            var capture = saves.Capture(sim, campaign, "Field test", SaveSlotKind.Automatic,
                CampaignSaves.RotationIndex(sim.Day, 1, 3), null);
            var saved = Task.Run(() => saves.Write(capture)).GetAwaiter().GetResult();
            previous = saves.Load(rules, saved.Id).World;
            Check(previous.Tick == capture.Tick && previous.Save() == state, $"Snapshot mismatch on day {day}");
        }
        var slots = saves.List(rules);
        Check(slots.Count == 3 && slots.All(s => s.Slot!.Day >= sim.Day - 2), "Keep the last three daily slots");
        foreach (var slot in slots) saves.Delete(slot.Id);
        Directory.Delete(path);
        int homes = sim.State.Buildings.Values.Count(site => site.Nation == 0 && site.Complete && site.Kind == BuildingKind.House);
        Console.WriteLine($"20 nations · political transfer {transfer} · {sim.Tick} ticks · {sim.State.Citizens.Count} people · {homes} new homes · " +
            $"{freight:0.##} freight · {deliveries} ration delivery ticks · peak {peakRequests} replans / {oldest} ticks oldest · " +
            $"{peakVacancies} peak unfilled positions · {peakMemory / 1048576} MiB peak daily managed sample.");
        Check(homes > 0 && deliveries > 0 && freight > 0, "Workers must complete real housing, freight and field supply");
    }

    private static void HeldWorkers(Balance rules)
    {
        var sim = Simulation.New(rules, 42);
        var local = sim.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        var foreign = sim.State.Citizens.Values.First(p => p.Nation == 1);
        foreach (var person in local.Append(foreign)) person.WorkOrder = WorkerOrder.Hold;
        local[1].PendingTasks = [new WorkerTask(sim.State.Nations[0].Capital)];
        local[2].Cargo = 5;
        local[3].Reserved = true;
        local[4].Path = [sim.State.Nations[0].Capital];
        sim.SetAdministrationPause(0, true);
        var ids = local.Select(c => c.Id).Append(local[0].Id).Append(foreign.Id).Append(-1).ToArray();
        string before = sim.Save();
        var replay = Simulation.Load(rules, before);
        Check(sim.ResumeHeldWorkers(0, ids.Skip(1).Take(4)) == 0 && sim.Save() == before, "Protected orders changed.");
        foreach (var game in new[] { sim, replay })
            Check(game.ResumeHeldWorkers(0, ids) == 1 && game.ResumeHeldWorkers(0, ids) == 0,
                "Only stationary, empty, uncommitted holds may resume once.");
        Check(local[0].WorkOrder == WorkerOrder.Automatic && local.Skip(1).Append(foreign).All(c => c.WorkOrder == WorkerOrder.Hold) &&
            local[1].PendingTasks?.Count == 1 && local[2].Cargo == 5 && local[4].Moving &&
            sim.State.Nations[0].Administration.Paused && sim.Save() == replay.Save(), "Filtered release, pause or reload mismatch.");
        Console.WriteLine("Held workers verified orders, cargo, ownership, reservations, movement, pause and replay.");
    }

    private static void Workforce(Balance rules)
    {
        var sim = Simulation.New(rules, 42);
        var owner = sim.State.Nations[0];
        var plot = owner.Capital + new Point(12, 1);
        Check(sim.Place(0, BuildingKind.Farm, plot, out string reason), reason);
        var field = sim.At(plot)!;
        field.Progress = 1;
        field.Health *= .7f;
        field.CropStock = rules.Buildings[field.Kind].Crops;
        field.MaximumWorkers = 3;
        field.Settlement = sim.State.Settlements.Values.First(t => t.Nation == 0).Id;
        sim.State.RoadRevision++;
        var policy = new TownStaffing { Food = true, Repairs = true };
        owner.Administration.Towns[field.Settlement] = policy;
        RunTicks(sim, 32);
        Check(sim.Workers(field.Id) == 3 && sim.Builders(field) == 2 && field.Improvement?.Kind == ImprovementKind.Repair,
            $"Farm needs 3 farmers plus 2 builders. Found {sim.Workers(field.Id)} and {sim.Builders(field)}. {owner.Administration.LastAction}");
        var restored = Simulation.Load(rules, sim.Save());
        RunTicks(sim, 8);
        RunTicks(restored, 8);
        Check(sim.Save() == restored.Save(), "Repair continuation");
        policy.Repairs = false;
        sim.ReconcileWorkforce(0);
        Check(sim.Builders(field) == 0 && sim.Workers(field.Id) == 3, "Town override released the wrong workers");
        Check(sim.AssignIdleCrew(field) == 2 && sim.Builders(field) == 2, "Manual repair at a staffed farm");
        sim.SetAdministrationPause(0, true);
        Check(sim.Builders(field) == 2 && sim.Workers(field.Id) == 0, "Pause must preserve manual repairs");

        var mixed = Simulation.New(rules, 42);
        var worker = mixed.IdleWorkers(0).First();
        Check(mixed.Place(0, BuildingKind.Farm, plot, out reason), reason);
        var farm = mixed.At(plot)!;
        var source = new GatherSource(Resource.Food, plot, rules.Buildings[farm.Kind].Radius, farm.Id);
        Check(mixed.OrderWorkers(0, [worker.Id], plot + new Point(-6, 1)) == 1 &&
            mixed.QueueWorkerTask(0, [worker.Id], new WorkerTask(plot, Construction: farm.Id)) == 1 &&
            mixed.QueueWorkerTask(0, [worker.Id], new WorkerTask(plot, source)) == 1 &&
            mixed.QueueWorkerTask(0, [worker.Id], new WorkerTask(plot + new Point(-7, 1))) == 1, "Mixed worker orders");
        var other = Simulation.Load(rules, mixed.Save());
        bool harvesting = false;
        for (int i = 0; i < 960; i++)
        {
            mixed.Advance();
            other.Advance();
            harvesting |= worker.Cargo > 0 && worker.CargoKind == Resource.Food;
            if (worker.PendingTasks is null && !worker.Moving) break;
        }
        Check(farm.Complete && harvesting && worker.WorkOrder == WorkerOrder.Hold && worker.PendingTasks is null &&
            worker.Cargo == 0 && mixed.Save() == other.Save(), "Mixed orders must finish delivery before moving on");
        Console.WriteLine("Occupied repairs, town override, manual crews and mixed order continuation passed.");
    }

    private static void LossReports(Balance rules)
    {
        var sim = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true });
        var nation = sim.State.Nations[0];
        var squad = sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(3).ToArray();
        for (int i = 0; i < squad.Length; i++)
        {
            var c = squad[i];
            c.Unit = UnitKind.Infantry;
            c.Order = Order.Hold;
            c.Stance = SoldierStance.Passive;
            c.Position = nation.Capital + new Point(19, i * 4);
            c.Rations = i == 0 ? 0 : sim.RationCapacity;
            c.Hunger = i == 0 ? 95 : 0;
            c.Health = i == 0 ? 9 : 1;
        }
        var force = sim.FormCompany(0, squad.Select(c => c.Id).ToArray(), "Vanguard")!;
        var foe = sim.State.Citizens.Values.First(c => c.Nation == 1);
        foe.Unit = UnitKind.Infantry;
        foe.Order = Order.Hold;
        foe.Position = squad[2].Position + new Point(.8f, 0);
        nation.Spend(Resource.Gold, nation.Amount(Resource.Gold));
        var messages = new List<string>();
        sim.Notified += notice => { if (notice.Nation == 0) messages.Add(notice.Text); };
        RunTicks(sim, (int)(rules.SecondsPerDay * rules.TickRate) - 1);
        nation.Spend(Resource.Gold, nation.Amount(Resource.Gold));
        RunTicks(sim, 1 + rules.TickRate);
        string[] causes = ["Starvation", "Unpaid military upkeep", "Combat"];
        for (int i = 0; i < squad.Length; i++)
            Check(messages.Any(text => text.Contains(squad[i].PersonalName) && text.Contains(force.Name) &&
                text.Contains(causes[i]) && text.Contains("Chronicle")),
                $"{causes[i]} · {squad[i].Health} HP · {nation.Amount(Resource.Gold)} gold · {string.Join(" / ", messages)}");
        Console.WriteLine("Starvation, missed military upkeep and combat issue distinct named company reports.");
    }

    private static void InterruptedConvoy(Balance rules)
    {
        var sim = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true, Diplomacy = true });
        var hall = sim.State.Buildings.Values.First();
        Point crossing = hall.Position + new Point(0, 11);
        int gate = 0;
        for (int i = -3; i <= 3; i++)
        {
            var point = crossing + new Point(i * Simulation.WallSpacing, 0);
            Check(sim.Place(0, i == 0 ? BuildingKind.Gate : BuildingKind.Wall, point, out var reason), reason);
            var site = sim.State.Buildings.Values.Last();
            site.Progress = 1;
            if (i == 0) gate = site.Id;
        }
        sim.State.RoadRevision++;
        var soldier = sim.State.Citizens.Values.First();
        soldier.Unit = UnitKind.Infantry;
        soldier.Position = crossing + new Point(0, 7);
        soldier.Order = Order.Hold;
        var company = sim.FormCompany(0, [soldier.Id], "Pass guard")!;
        company.CarrierLimit = 1;
        sim.SetAutomaticSupply(company, true);
        var protectedLabour = Simulation.Load(rules, sim.Save());
        protectedLabour.State.Nations[0].Administration.DedicatedBuilders = protectedLabour.IdleWorkers(0).Count();
        RunTicks(protectedLabour, 70);
        Check(!protectedLabour.State.Citizens.Values.Any(c => c.Nation == 0 && c.Resupply is not null) &&
            protectedLabour.State.Companies[company.Id].SupplyBlocker?.Contains("reserve") == true, "Protect dedicated builders from resupply");
        Citizen? carrier = null;
        for (int i = 0; i < 130 && carrier is null; i++)
        {
            sim.Advance();
            carrier = sim.State.Citizens.Values.FirstOrDefault(c => c.Resupply is { Automatic: true } && c.Cargo > 0 && c.Moving);
        }
        Check(carrier is not null && carrier.Position.Y < crossing.Y, "Automatic convoy must depart with rations");
        float loaded = carrier!.Cargo + soldier.Rations;
        var border = Simulation.Load(rules, sim.Save());
        foreach (var wall in border.State.Buildings.Values.Where(site => site.Kind is BuildingKind.Gate or BuildingKind.Wall))
            wall.Nation = 1;
        border.State.RoadRevision++;
        var pass = border.ProposeTreaty(0, 1, TreatyKind.MilitaryAccess);
        Check(pass.Offer is not null && border.AnswerTreaty(1, pass.Offer.Id, true) is null &&
            !border.BlocksMovement(0, crossing), "Foreign gate opens under military access");
        int permit = border.State.Treaties.Values.Single(t => t.Kind == TreatyKind.MilitaryAccess).Id;
        Check(border.RevokeTreaty(1, permit) && !border.BlocksMovement(0, crossing), "Withdrawal grace after revocation");
        Check(border.DeclareWar(1, 0, "Border incident") is null && border.BlocksMovement(0, crossing), "Hostility closes the gate");
        var borderReload = Simulation.Load(rules, border.Save());
        for (int tick = 0; tick < 25; tick++)
        {
            border.Advance();
            borderReload.Advance();
            var runner = border.State.Citizens[carrier.Id];
            Check(!border.BlocksMovement(0, runner.Position), "Carrier entered a gate after losing access");
            Check(Math.Abs(runner.Cargo + border.State.Citizens[soldier.Id].Rations - loaded) < .001f, "Food lost at closed border");
        }
        Check(border.Save() == borderReload.Save(), "Access revocation must be deterministic across reload");
        var diversion = Simulation.Load(rules, sim.Save());
        var directed = diversion.State.Citizens[carrier.Id];
        var origin = diversion.State.Buildings[hall.Id];
        float remaining = diversion.LocalStock(origin, Resource.Food);
        Check(diversion.OrderWorkers(0, [directed.Id], hall.Position + new Point(9, 0)) == 1 &&
            directed.Resupply is null && directed.Cargo == carrier.Cargo, "Manual carrier orders retain the physical load");
        diversion.SetAutomaticSupply(diversion.State.Companies[company.Id], false);
        diversion.ReleaseWorkers(0, [directed.Id]);
        for (int i = 0; i < 80 && directed.Cargo > 0; i++) diversion.Advance();
        Check(directed.Cargo == 0 && Math.Abs(diversion.LocalStock(origin, Resource.Food) - remaining - carrier.Cargo) < .001f,
            "A released carrier must return the exact load once");
        var casualty = Simulation.Load(rules, sim.Save());
        casualty.SetAutomaticSupply(casualty.State.Companies[company.Id], false);
        casualty.State.Citizens[carrier.Id].Health = 0;
        RunTicks(casualty, rules.TickRate);
        Check(!casualty.State.Citizens.ContainsKey(carrier.Id) && casualty.State.Citizens[soldier.Id].Rations == soldier.Rations &&
            casualty.LocalStock(casualty.State.Buildings[hall.Id], Resource.Food) == remaining,
            "Cargo lost with a carrier cannot silently reappear in a store or on a soldier");
        Check(sim.ToggleGate(0, gate), "Lock the gate ahead of the convoy");
        var resumed = Simulation.Load(rules, sim.Save());
        for (int i = 0; i < 80; i++)
        {
            if (i == 10) Check(sim.ToggleGate(0, gate) && resumed.ToggleGate(0, gate), "Reopen the gate");
            sim.Advance();
            resumed.Advance();
            Check(!sim.BlocksMovement(0, carrier.Position), "Carrier crossed a locked wall");
            if (soldier.Rations > 0 && i >= 10) break;
        }
        Check(soldier.Rations > 0 && Math.Abs(loaded - carrier.Cargo - soldier.Rations) < .001f &&
            resumed.Save() == sim.Save(), "Interrupted convoy must deliver its real cargo exactly once after a reload");
        Console.WriteLine("Automatic company convoy, locked gate, restored route and reload passed.");
    }

    private static void Reinforcement(Balance rules)
    {
        rules.StartingCitizens = 18;
        rules.StartingStock[Resource.Food] = 500;
        var sim = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true });
        var owner = sim.State.Nations[0];
        var commander = sim.State.Citizens.Values.First();
        commander.Unit = UnitKind.Infantry;
        commander.Rations = sim.RationCapacity;
        commander.Position = owner.Capital + new Point(22, 0);
        var company = sim.FormCompany(0, [commander.Id], "Reserves")!;
        Check(sim.Place(0, BuildingKind.Barracks, owner.Capital + new Point(-13, 0), out string error), error);
        var barracks = sim.State.Buildings.Values.Last();
        barracks.Progress = 1;
        sim.State.RoadRevision++;
        company.ReinforcementBarracks = barracks.Id;
        company.AlternateBarracks = barracks.Id;
        company.MaintainStrength = true;
        company.ReserveTreasury = 999;
        company.Targets[UnitKind.Archer] = 1;
        RunTicks(sim, 65);
        Check(barracks.Queue.Count == 0, "Protected treasury must block recruitment");
        var drill = Simulation.Load(rules, sim.Save());
        var post = drill.State.Buildings[barracks.Id];
        var guard = drill.State.Citizens[commander.Id];
        var garrison = drill.State.Companies[company.Id];
        garrison.GarrisonSite = post.Id;
        garrison.MaintainStrength = false;
        post.AutomaticTrainingLimit = 0;
        post.EnlistRemaining = 1;
        post.EnlistRole = UnitKind.Scout;
        drill.State.Nations[0].Administration.Recruit = true;
        var capture = Simulation.Load(rules, drill.Save());
        var sentry = capture.State.Citizens[commander.Id];
        for (int i = 0; i < 70 && sentry.GuardDestination == 0; i++) capture.Advance();
        Check(sentry.Moving && sentry.GuardDestination == post.Id, "Guard starts a real march");
        Point stop = sentry.Position;
        capture.State.Buildings[post.Id].Nation = 1;
        capture.Advance();
        Check(!sentry.Moving && sentry.Position == stop && sentry.GuardDestination == 0, "Captured post cancels the march before the next step");
        RunTicks(drill, 128);
        Check(guard.Position.DistanceTo(post.Position) < 7 && guard.Stance == SoldierStance.Defend &&
            post.Queue.Count == 0 && post.EnlistRemaining == 1, "Guard must reach the post while automatic training is capped");
        Check(drill.Command(0, [guard.Id], Order.Move, commander.Position, Formation.Column) == 1, "Override garrison");
        post.AutomaticTrainingLimit = 1;
        var resumed = Simulation.Load(rules, drill.Save());
        RunTicks(drill, 192);
        RunTicks(resumed, 192);
        Check(guard.Position.DistanceTo(commander.Position) < 2 && post.EnlistRemaining == 0 &&
            drill.State.Citizens.Values.Count(c => c.Nation == 0 && c.Unit == UnitKind.Scout) == 1 && drill.Save() == resumed.Save(),
            "Manual override and one bounded request across reload");
        var concurrent = Simulation.Load(rules, sim.Save());
        Check(concurrent.Place(0, BuildingKind.Barracks, owner.Capital + new Point(0, -12), out string placement), placement);
        var second = concurrent.State.Buildings.Values.Last();
        second.Progress = 1;
        concurrent.State.RoadRevision++;
        var roster = concurrent.State.Companies[company.Id];
        roster.ReserveTreasury = 0;
        roster.AlternateBarracks = second.Id;
        concurrent.State.Buildings[barracks.Id].AutomaticTrainingLimit = 0;
        RunTicks(concurrent, 65);
        Check(concurrent.Workers(barracks.Id) > 0 && concurrent.Workers(second.Id) > 0 &&
            second.Queue.Count == 1 && concurrent.StrengthOf(roster, UnitKind.Archer).Training == 1,
            $"Two trainers, one vacancy and a limited primary. {roster.ReplacementBlocker}");
        concurrent.State.Buildings[barracks.Id].AutomaticTrainingLimit = 6;
        RunTicks(concurrent, 64);
        Check(concurrent.StrengthOf(roster, UnitKind.Archer) is var tally && tally.Active + tally.Training + tally.Travelling == 1,
            "Reopening the primary must not order a duplicate recruit");
        var fallback = Simulation.Load(rules, sim.Save());
        var reserve = fallback.State.Companies[company.Id];
        reserve.ReserveTreasury = 0;
        reserve.ReinforcementBarracks = int.MaxValue;
        fallback.RemoveCompanyMembers(0, reserve.Id, [commander.Id]);
        RunTicks(fallback, 65);
        Check(reserve.Members.Length == 0 && fallback.State.Buildings[barracks.Id].Queue.Count == 1,
            "An empty roster can use a valid alternate barracks");
        var mixed = Simulation.Load(rules, sim.Save());
        var unit = mixed.State.Companies[company.Id];
        unit.ReserveTreasury = 0;
        unit.Targets[UnitKind.Infantry] = 2;
        unit.Targets[UnitKind.Scout] = 1;
        unit.DailyRecruitmentBudget = rules.Units[UnitKind.Archer].Cost[Resource.Gold];
        string snapshot = mixed.Save();
        Check(mixed.ReplacementProblem(0, company.Id, UnitKind.Infantry)?.Contains("iron") == true &&
              mixed.ReplacementProblem(0, company.Id, UnitKind.Archer) is null && snapshot == mixed.Save(),
            "Role preview identifies iron shortage without spending, assigning or resetting the budget");
        var explicitOrder = Simulation.Load(rules, snapshot);
        var manualUnit = explicitOrder.State.Companies[company.Id];
        manualUnit.MaintainStrength = false;
        explicitOrder.State.Nations[0].Administration.Paused = true;
        manualUnit.AlternateBarracks = manualUnit.ReinforcementBarracks;
        manualUnit.ReinforcementBarracks = 0;
        Check(explicitOrder.TrainReplacement(1, company.Id, UnitKind.Archer) != null &&
              explicitOrder.TrainReplacement(0, company.Id, UnitKind.Archer) is null &&
              explicitOrder.TrainReplacement(0, company.Id, UnitKind.Archer) == "Target covered." &&
              explicitOrder.TrainReplacement(0, company.Id, UnitKind.Scout)?.Contains("budget") == true &&
              explicitOrder.State.Buildings[barracks.Id].Queue.Count == 1 && !manualUnit.MaintainStrength &&
              explicitOrder.State.Nations[0].Administration.Paused, "Explicit order through alternate, automation and budget");
        var mixedReplay = Simulation.Load(rules, snapshot);
        for (int i = 0; i < 160 && mixed.State.Buildings[barracks.Id].Queue.Count == 0; i++)
        {
            mixed.Advance();
            mixedReplay.Advance();
        }
        Check(mixed.Save() == mixedReplay.Save() && mixed.State.Buildings[barracks.Id].Queue.Count == 1 &&
            mixed.StrengthOf(unit, UnitKind.Archer).Training == 1 && mixed.StrengthOf(unit, UnitKind.Infantry).Missing == 1 &&
            mixed.StrengthOf(unit, UnitKind.Scout).Missing == 1 && unit.RecruitmentSpent == unit.DailyRecruitmentBudget,
            $"Blocked infantry must not stall archer replacements. {unit.ReplacementBlocker}");
        Console.WriteLine("Mixed roles, a missing iron supply, one-off replacement, daily spending and replay passed.");
        var protectedLabour = Simulation.Load(rules, sim.Save());
        protectedLabour.State.Companies[company.Id].ReserveTreasury = 0;
        protectedLabour.State.Companies[company.Id].ReserveWorkers = 100;
        RunTicks(protectedLabour, 65);
        Check(protectedLabour.State.Buildings[barracks.Id].Queue.Count == 0, "Protected civilian workforce");
        company.ReserveTreasury = 0;
        for (int i = 0; i < 160 && barracks.Queue.Count == 0; i++) sim.Advance();
        Check(barracks.Queue.Count == 1 && sim.StrengthOf(company, UnitKind.Archer).Missing == 0,
            $"One real recruit should cover the deficit. {company.ReplacementBlocker}");
        var training = Simulation.Load(rules, sim.Save());
        var merger = Simulation.Load(rules, sim.Save());
        var other = merger.State.Citizens.Values.First(person => merger.CanOrder(person, 0));
        other.Unit = UnitKind.Scout;
        var receiving = merger.FormCompany(0, [other.Id], "Receiving guard")!;
        Check(merger.MergeCompanies(0, company.Id, receiving.Id) == 1 &&
            merger.StrengthOf(receiving, UnitKind.Archer).Training == 1, "Paid trainees follow merged companies");
        Check(merger.ArchiveCompany(0, receiving.Id) &&
            merger.State.Buildings[barracks.Id].Queue.Single().Company == 0, "Disband preserves training without a stale company");
        int recruitId = barracks.Queue[0].Citizen;
        var recruit = sim.State.Citizens[recruitId];
        for (int i = 0; i < 360 && recruit.JoiningCompany == 0; i++)
        {
            sim.Advance();
            training.Advance();
        }
        Check(recruit.JoiningCompany == company.Id && sim.Save() == training.Save(), "Saved trainee deploys once");
        var travelling = Simulation.Load(rules, sim.Save());
        for (int i = 0; i < 160; i++)
        {
            sim.Advance();
            travelling.Advance();
            string original = sim.Save(), reloaded = travelling.Save();
            if (original == reloaded) continue;
            int offset = 0;
            while (offset < Math.Min(original.Length, reloaded.Length) && original[offset] == reloaded[offset]) offset++;
            int start = Math.Max(0, offset - 75);
            throw new InvalidDataException($"Transit divergence on tick {sim.Tick}. {original[start..Math.Min(original.Length, offset + 75)]} / {reloaded[start..Math.Min(reloaded.Length, offset + 75)]}");
        }
        Check(recruit.Company == company.Id && recruit.Rations > 0 &&
            sim.StrengthOf(company, UnitKind.Archer) == new CompanyStrength(1, 0, 0, 1),
            $"Joining {recruit.JoiningCompany} at {recruit.Position}, goal {commander.Position}, {recruit.Order}/{recruit.Moving}, strength {sim.StrengthOf(company, UnitKind.Archer)}.");
        sim.RemoveCompanyMembers(0, company.Id, [recruitId]);
        RunTicks(sim, 64);
        Check(barracks.Queue.Count == 1, "One replacement after removal");
        int reserved = barracks.Queue[0].Citizen;
        barracks.Health = 0;
        RunTicks(sim, 8);
        Check(!sim.State.Citizens[reserved].Reserved && sim.StrengthOf(company, UnitKind.Archer).Missing == 1, "Destroyed trainer releases reservations");
        Console.WriteLine("Recruitment limits, training, resupply journey, replacement and destroyed barracks passed.");
    }

    private static void TwoTowns(Balance rules)
    {
        var sim = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true, HostileStart = false });
        var nation = sim.State.Nations[0];
        var town = sim.State.Settlements[1];
        var far = new Settlement { Id = sim.State.NextSettlementId++, Nation = 0, Name = "South bank", Center = town.Center + new Point(46, 0) };
        sim.State.Settlements.Add(far.Id, far);
        var hall = new Building { Id = sim.State.NextId++, Kind = BuildingKind.TownHall, Nation = 0, Settlement = far.Id,
            Health = 100, Progress = 1, Position = far.Center, HousingCapacity = 8 };
        far.AnchorBuilding = hall.Id;
        sim.State.Buildings.Add(hall.Id, hall);
        foreach (var person in sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(8))
        {
            person.Home = hall.Id;
            person.Position = far.Center + Point.Polar(person.Id, 7);
        }
        sim = Simulation.Load(rules, sim.Save());
        foreach (var center in new[] { town.Center, far.Center })
            Check(sim.DesignateHousing(0, center + new Point(-10, -18), center + new Point(10, -8)), "Town zone");
        var zones = sim.State.Nations[0].HousingDistricts.Values.ToArray();
        Check(zones[0].Settlement != zones[1].Settlement, "Distinct catchments");
        var boundary = Simulation.Load(rules, sim.Save());
        var original = boundary.State.Nations[0];
        var displaced = original.HousingDistricts[zones[1].Id];
        displaced.Settlement = zones[0].Settlement;
        boundary.RefreshHousingCatchments(original);
        Check(displaced.Settlement == far.Id, "New catchment must inherit its own local demand");
        Check(boundary.BuildDistrictHouse(0, displaced.Id, out var error), error);
        int paid = boundary.State.Buildings.Values.Last().Id;
        var ceded = Simulation.Load(rules, boundary.Save());
        var transferTown = ceded.State.Settlements[far.Id];
        transferTown.Residents = ceded.State.Citizens.Values.Count(c => c.Home == hall.Id);
        ceded.State.Nations[0].Intel.Nations.Add(1);
        ceded.State.Nations[1].Intel.Nations.Add(0);
        Check(ceded.DeclareWar(0, 1, "South bank fixture") is null, "Open dispute over South bank");
        var terms = new SettlementPeaceTerms(far.Id, Demilitarise: false, ProtectLocalFood: true, CedingNation: 0);
        var proposal = ceded.ProposeTreaty(0, 1, TreatyKind.WhitePeace, settlementTerms: terms);
        Check(proposal.Offer is not null && !ceded.State.Buildings[paid].Complete, "Offer during paid construction");
        int offer = proposal.Offer!.Id;
        var reloaded = Simulation.Load(rules, ceded.Save());
        foreach (var world in new[] { ceded, reloaded })
        {
            Check(world.AnswerTreaty(1, offer, true) is null && world.State.Buildings[paid].Nation == 1 &&
                !world.BuildDistrictHouse(0, displaced.Id, out _), "Ratification transfers the site and blocks the old zoning authority");
            RunTicks(world, 128);
        }
        Check(ceded.Save() == reloaded.Save() && ceded.State.Buildings.ContainsKey(paid), "Housing cession must survive reload");
        boundary.State.Settlements[far.Id].Nation = 1;
        boundary.RefreshHousingCatchments(original);
        Check(!boundary.BuildDistrictHouse(0, displaced.Id, out _) && boundary.State.Buildings.ContainsKey(paid) &&
            !boundary.State.Nations[1].HousingDistricts.ContainsKey(displaced.Id), "Lost town retains the paid site and blocks further building");
        var detached = Simulation.Load(rules, sim.Save());
        var outskirts = detached.State.Nations[0].HousingDistricts[zones[0].Id];
        outskirts.Bounds = new HousingZone(new Point(-180, -180), new Point(-166, -166));
        detached.RefreshHousingCatchments(detached.State.Nations[0]);
        Check(outskirts.Settlement == 0 && !detached.BuildDistrictHouse(0, outskirts.Id, out _), "Detached district waits for access");
        zones[0].Paused = true;
        sim.SetConstructionAutomation(0, true);
        RunTicks(sim, 40);
        Check(sim.State.Buildings.Values.Any(site => site.HousingDistrict == zones[1].Id) &&
            !sim.State.Buildings.Values.Any(site => site.HousingDistrict == zones[0].Id), "Paused district isolated");
        zones[0].Paused = false;
        RunTicks(sim, 480);
        Check(zones.All(zone => sim.State.Buildings.Values.Any(site => site.HousingDistrict == zone.Id && site.Complete &&
            zone.Bounds.Contains(site.Position))), "Houses completed in both towns");
        Console.WriteLine("Independent housing in two towns passed.");
    }
}
