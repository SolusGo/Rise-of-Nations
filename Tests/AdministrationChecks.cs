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

    internal static void Run(Balance rules)
    {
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
                if (!edgeCase.BuildDistrictHouse(0, district.Id, out _)) continue;
                found = edgeCase.State.Buildings.Values.Last().Position.DistanceTo(valid[0].p) < .001f;
            }
            Check(found, "The only usable corner of an eight-metre zone must be found");
            Point low = seat + new Point(9, -14), high = seat + new Point(23, 5);
            Check(!world.DesignateHousing(0, low, low + new Point(7, 8)), "Reject narrow housing");
            Check(world.DesignateHousing(0, high, low), "Reverse drag");
            var zone = nation.HousingDistricts.Values.Single();
            Check(world.PreviewHousing(0, zone.Bounds).Plots.Count > 0, "Zoning preview found no plots");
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
        force.CarrierLimit = 1;
        sim.SetAutomaticSupply(force, true);
        float stock = sim.LocalStock(hall, Resource.Food);
        for (int i = 0; i < 160 && !people.Any(p => p.Resupply is { Automatic: true } && p.Cargo > 0); i++) sim.Advance();
        Check(people.Any(p => p.Resupply is { Automatic: true } && p.Cargo > 0), "Carrier collected real food");
        Check(sim.LocalStock(hall, Resource.Food) < stock && sim.LocalStock(hall, Resource.Food) >= force.CivilianFoodReserve, "Stock and reserve");
        var copy = Simulation.Load(rules, sim.Save());
        RunTicks(sim, 100);
        RunTicks(copy, 100);
        Check(sim.Save() == copy.Save() && people[2].Rations > 0, "Supply arrival across reload");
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
        var write = Task.Run(() => slots.Write(captured));
        RunTicks(sim, 56);
        var saved = slots.Load(rules, write.GetAwaiter().GetResult().Id).World;
        Check(saved.Tick == captured.Tick && saved.Save() == originalState, "Snapshot tick and detached data");
        RunTicks(saved, 56);
        Check(sim.Save() == saved.Save(), "Background snapshot continuation");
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
        Reinforcement(rules);
        TwoTowns(rules);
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
        var fallback = Simulation.Load(rules, sim.Save());
        var reserve = fallback.State.Companies[company.Id];
        reserve.ReserveTreasury = 0;
        reserve.ReinforcementBarracks = int.MaxValue;
        fallback.RemoveCompanyMembers(0, reserve.Id, [commander.Id]);
        RunTicks(fallback, 65);
        Check(reserve.Members.Length == 0 && fallback.State.Buildings[barracks.Id].Queue.Count == 1,
            "An empty roster can use a valid alternate barracks");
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
        var sim = Simulation.New(rules, 42);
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
