namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyHouseholdMarkets(Balance rules)
    {
        VerifyHouseholdBooks(rules);
        VerifyDailySites(rules);
        VerifyTreasuryStatement(rules);
        VerifyHousingSearch(rules);
        VerifyCommuterVacancies(rules);
        VerifyCommuterProjects(rules);
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true, MonetaryEconomy: true));
        var nation = sim.State.Nations[0];
        var citizens = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var house = sim.State.Buildings[citizens[0].Home];
        var origin = sim.BuildingEntrance(house);
        var near = sim.AddBuilding(0, BuildingKind.Marketplace, nation.Capital + new Point(10, 0), 1);
        var far = sim.AddBuilding(0, BuildingKind.Marketplace, nation.Capital + new Point(-16, 0), 1);
        var sources = new MealStores();
        foreach (var site in new[] { near, far })
        {
            site.Inventory = new float[Nation.ResourceCount];
            site.LastStaffedDay = sim.Day;
            site.Retail = new RetailMarket();
            sources.Markets.Add((site, sim.BuildingEntrance(site)));
        }
        var adults = citizens.Take(2).ToArray();
        nation.Money.BudgetDay = sim.Day;
        foreach (var c in citizens) { c.Wealth = 0; c.LastClothedDay = sim.Day; }
        if (HouseholdAccount(new Citizen { Id = 3 }) == HouseholdAccount(new Citizen { Household = 3 }) ||
            HouseholdAccount(new Citizen { Id = 3 }) == HouseholdAccount(new Citizen { Id = 4 }))
            throw new InvalidOperationException("Unrelated residents shared a legacy account.");
        foreach (var member in adults) { member.Wealth = .8f; member.Household = 9; }
        const int food = (int)Resource.Food, cloth = (int)Resource.Textiles;
        near.Inventory![food] = 1;
        far.Inventory![food] = 5;
        nation.Stock[food] += 6;
        // Compare the single-account shortcut and the shared-home fallback
        // to separate purchases in first-seen order, including a wealth tie.
        foreach (bool shared in new[] { false, true })
        {
            var actual = Load(rules, sim.Save());
            var reference = Load(rules, sim.Save());
            float Buy(Simulation game, bool shortcut)
            {
                var sellers = new MealStores();
                foreach (var (site, door) in sources.Markets) sellers.Markets.Add((game.State.Buildings[site.Id], door));
                var family = citizens.Take(4).Reverse().Select(p => game.State.Citizens[p.Id]).ToArray();
                family[0].Household = family[2].Household = shared ? 12 : 9;
                family[1].Household = 9;
                family[0].Wealth = .10f;
                family[1].Wealth = 1.2f;
                var home = family.GroupBy(p => p.Home).Single();
                var buyer = game.State.Nations[0];
                return shortcut ? game.PurchaseForHome(buyer, home, origin, 1, sellers) :
                    home.GroupBy(HouseholdAccount).Sum(group =>
                        game.PurchaseGrain(buyer, group, origin, group.Count() * 1f * .30f, sellers));
            }
            if (Buy(actual, true) != Buy(reference, false) || actual.Save() != reference.Save())
                throw new InvalidOperationException("A shared address changed household payments or mixed account balances.");
        }
        double gold = nation.Treasury;
        float stock = nation.Amount(Resource.Food);
        float bought = sim.PurchaseGrain(nation, adults, origin, 1, sources);
        if (bought != 1 || near.Inventory[food] != 1 || far.Inventory[food] != 4 ||
            Math.Abs(adults.Sum(p => p.Wealth) - .1f) > .0001f || nation.Money.GrainRevenue != 1.5f ||
            Math.Abs(nation.Treasury - gold - 1.5) > .0001 || nation.Amount(Resource.Food) != stock - 1)
            throw new InvalidOperationException("Two earners should share payment at the cheaper reachable seller.");
        foreach (var member in adults) member.Wealth = 10;
        citizens[2].Supply = new SupplyAssignment { Source = far.Id, Material = Resource.Food, Quantity = 3.5f };
        bought = sim.PurchaseGrain(nation, adults, origin, 3, sources);
        if (bought != 1.5f || near.Inventory[food] != 0 || far.Inventory[food] != 3.5f)
            throw new InvalidOperationException("Partial sales must leave construction stock reserved.");
        citizens[2].Supply = null;
        far.LastStaffedDay = 0;
        if (sim.PurchaseGrain(nation, adults, origin, 1, sources) != 0)
            throw new InvalidOperationException("A closed seller traded grain.");
        far.LastStaffedDay = sim.Day;
        near.Inventory[cloth] = .1f;
        far.Inventory[cloth] = 2;
        nation.Stock[cloth] = 2.1f;
        foreach (var member in adults) member.LastClothedDay = 0;
        var copy = Load(rules, sim.Save());
        foreach (var game in new[] { sim, copy })
        {
            var world = game.State;
            game.ReviewRetail(world.Nations[0], world.Citizens.Values.Where(c => c.Nation == 0).ToArray());
            if (world.Buildings[near.Id].Retail!.Customers != 0 ||
                world.Buildings[far.Id].Retail is not { Sold: .4f, Customers: 1 } ||
                world.Citizens[adults[0].Id].LastClothedDay != game.Day ||
                world.Citizens[adults[1].Id].LastClothedDay != game.Day)
                throw new InvalidOperationException("An empty first seller stopped a household clothing order.");
        }
        if (sim.Save() != copy.Save()) throw new InvalidOperationException("Household purchases diverged after a reload.");
        var report = copy.InspectHouseholds(0, 0).Single(h => h.Members.Any(p => p.Id == adults[0].Id));
        if (report.Members.Length != 2 || report.ClothingDue != 0 ||
            Math.Abs(report.Grain - nation.Money.GrainRevenue) > .0001f ||
            Math.Abs(report.Clothes - far.Retail!.Revenue) > .0001f ||
            Math.Abs(report.Purchases - (nation.Treasury - gold)) > .001)
            throw new InvalidOperationException("Pooled receipts must match actual grain and clothing sales exactly once.");
    }

    private static void VerifyCommuterProjects(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
            var nation = game.State.Nations[0];
            var hall = game.State.Buildings.Values.First(b => b.Nation == 0);
            var job = game.AddBuilding(0, BuildingKind.Marketplace, hall.Position + new Point(-36, -10), 1);
            var home = game.AddBuilding(0, BuildingKind.House, hall.Position + new Point(-28, -2), 1);
            home.Settlement = hall.Settlement;
            home.HousingCapacity = 1;
            for (int i = game.Population(0); i < 10; i++)
                game.AddCitizen(0, hall.Position + new Point(i, 7), 29);
            var people = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
            var sites = new[] { hall, job, home };
            foreach (var p in people) { p.Home = hall.Id; p.Age = 25; p.WorkOrder = WorkerOrder.Hold; }
            people[9].Home = home.Id;
            foreach (var p in people.Take(2))
            {
                p.WorkOrder = WorkerOrder.Automatic;
                p.Workplace = job.Id;
                p.RestedDay = 2;
            }
            people[1].RestedDay = 1;
            game.State.Tick = 11 * (long)(rules.TickRate * rules.SecondsPerDay);
            game.RefreshAssignments();
            var plan = new StrategicPlan(StrategicGoal.FrontierSettlement, 1, 30, 1, null, "Commutes", "Housing", 8, 35);
            void Review() => game.MaintainLocalWorks(nation, sites, people, plan);
            float wood = nation.Amount(Resource.Wood), stone = nation.Amount(Resource.Stone);
            Review(); // No idle builder.
            people[2].WorkOrder = WorkerOrder.Automatic;
            nation.ConstructionAutomation = false;
            Review();
            nation.ConstructionAutomation = true;
            nation.Computer = false;
            Review();
            nation.Computer = true;
            nation.MealCoverage = .80f;
            Review();
            nation.MealCoverage = 1;
            nation.Stock[(int)Resource.Gold] = 10;
            Review();
            nation.Stock[(int)Resource.Gold] = 100;
            if (local)
            {
                float food = hall.Inventory![(int)Resource.Food];
                hall.Inventory[(int)Resource.Food] = 0;
                Review();
                hall.Inventory[(int)Resource.Food] = food;
            }
            people[0].RestedDay = game.Day - 1;
            Review();
            people[0].RestedDay = 2;
            home.HousingCapacity = 2;
            game.RefreshAssignments();
            Review();
            if (home.Improvement is not null || nation.Amount(Resource.Wood) != wood)
                throw new InvalidOperationException("Housing ignored a vacancy, reserve, manual order or labour shortage.");
            home.HousingCapacity = 1;
            game.RefreshAssignments();
            Review();
            var cost = game.LevelOf(home, 1)!;
            if (home.Improvement is null || people[2].Workplace != home.Id || !people[2].AutomaticRepair ||
                nation.Amount(Resource.Wood) != wood - cost.Wood || nation.Amount(Resource.Stone) != stone - cost.Stone)
                throw new InvalidOperationException($"Housing project did not use one paid crew. Local {local}, " +
                    $"{game.ImprovementProblem(0, home, ImprovementKind.Upgrade)}, {game.Day}, {home.Settlement}");
            // An arrival books one of the two future beds while construction is underway.
            game.State.Citizens.Values.First(c => c.Nation != 0).Migration = new()
                { Destination = home.Id, BeganDay = game.Day, AdmittedNation = 0 };
            var copy = Load(rules, game.Save());
            foreach (var sim in new[] { game, copy })
            {
                var site = sim.State.Buildings[home.Id];
                var builder = sim.State.Citizens[people[2].Id];
                var first = sim.State.Citizens[people[1].Id];
                Point position = first.Position;
                sim.WorkOnImprovement(builder, site, site.Improvement!, cost.Seconds);
                if (site.Level != 2 || first.Home != site.Id || first.Position != position || first.Workplace != job.Id ||
                    sim.State.Citizens[people[0].Id].Home != hall.Id || sim.Residents(site.Id) != 2 ||
                    sim.Residents(hall.Id) != 8 || sim.ReservedBedsByHome()[site.Id] != 1 ||
                    builder.WorkOrder != WorkerOrder.Automatic || builder.Workplace != 0)
                    throw new InvalidOperationException("The oldest commuter, reserved room or released builder was lost.");
            }
            if (copy.Save() != game.Save()) throw new InvalidOperationException("Commuter project diverged on reload.");
        }
        Console.WriteLine("AI commuter upgrades, manual orders, real costs, reserved rooms and reload passed.");
    }

    private static void VerifyCommuterVacancies(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: local));
            var crew = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
            var hall = game.State.Buildings[crew[0].Home];
            var remote = hall.Position + new Point(-36, -10);
            var work = game.AddBuilding(0, BuildingKind.Marketplace, remote, 1);
            var house = game.AddBuilding(0, BuildingKind.House, remote + new Point(0, 8), 1);
            var second = game.AddBuilding(0, BuildingKind.House, remote + new Point(9, 0), 1);
            game.State.RoadRevision++;
            hall.HousingCapacity = crew.Length - 1;
            house.HousingCapacity = 2;
            second.HousingCapacity = 1;
            crew[1].Home = second.Id;
            crew[1].Workplace = hall.Id;
            crew[0].Workplace = crew[2].Workplace = crew[3].Workplace = work.Id;
            var traveller = game.State.Citizens.Values.First(c => c.Nation != 0);
            traveller.Migration = new() { Destination = house.Id, BeganDay = game.Day, AdmittedNation = 0 };
            game.RefreshAssignments();
            var replay = Load(rules, game.Save());
            foreach (var sim in new[] { game, replay })
            {
                sim.RehouseCommuters();
                var people = crew.Select(c => sim.State.Citizens[c.Id]).ToArray();
                if (people[0].Home != house.Id || people[1].Home != hall.Id ||
                    people[2].Home != second.Id || people[3].Home != hall.Id ||
                    sim.Residents(house.Id) != 1 || sim.Residents(second.Id) != 1 ||
                    sim.Residents(hall.Id) != crew.Length - 2 || sim.ReservedBedsByHome()[house.Id] != 1)
                    throw new InvalidOperationException("Lost a vacancy, overfilled a home or consumed a reserved bed.");
                sim.State.Citizens[traveller.Id].Migration = null;
                sim.RehouseCommuters();
                if (people[3].Home != house.Id || sim.Residents(house.Id) != 2)
                    throw new InvalidOperationException("A cancellation must be visible by the next review.");
            }
            if (game.Save() != replay.Save()) throw new InvalidOperationException("Commuter vacancies diverged after reload.");
        }
        Console.WriteLine("Reused vacancies, released reservations, full houses, both stock models and reload passed.");
    }

    private static void VerifyHousingSearch(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: local));
            var nation = game.State.Nations[0];
            var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
            var applicant = people.First(c => c.Id != nation.Leader?.Citizen);
            var hall = game.State.Buildings[applicant.Home];
            hall.HousingCapacity = 2;
            foreach (var person in people)
            {
                person.Happiness = 20;
                person.WorkOrder = WorkerOrder.Hold;
            }
            applicant.WorkOrder = WorkerOrder.Automatic;
            applicant.Age = 27;
            applicant.Wealth = 4;
            applicant.Workplace = hall.Id;
            applicant.Cargo = 1;
            game.RefreshAssignments();
            game.ReviewHousingRequests(nation, people, true, true);
            if (people.Any(c => c.SeekingHomeSince != 0 || c.Migration is not null))
                throw new InvalidOperationException("A manual order or a load must protect a worker.");
            applicant.Cargo = 0;
            game.ReviewHousingRequests(nation, people, true, true);
            if (applicant.SeekingHomeSince != game.Day || applicant.Wealth != 4 || applicant.Workplace != hall.Id ||
                applicant.Home != hall.Id || game.State.CitizenArchive.ContainsKey(applicant.Id))
                throw new InvalidOperationException("An unsuccessful housing search must preserve work, identity and savings.");
            var home = game.AddBuilding(0, BuildingKind.House, hall.Position + new Point(-20, -10), 1);
            home.HousingCapacity = 1;
            game.RefreshAssignments();
            var restored = Load(rules, game.Save());
            foreach (var sim in new[] { game, restored })
            {
                var candidate = sim.State.Citizens[applicant.Id];
                if (candidate.SeekingHomeSince == 0) throw new InvalidOperationException("Lost search on restore.");
                sim.ReviewHousingRequests(sim.State.Nations[0], [candidate], false, false);
                if (candidate.Migration?.Destination != home.Id || candidate.SeekingHomeSince != 0 ||
                    candidate.Home != 0 || candidate.Wealth != 4 || !candidate.Moving ||
                    sim.ReservedBedsByHome().GetValueOrDefault(home.Id) != 1 ||
                    sim.FindResidence(candidate, candidate.Position, hall.Id) is not null)
                    throw new InvalidOperationException("A vacancy should be reserved once for the waiting resident.");
            }
            if (game.Save() != restored.Save()) throw new InvalidOperationException("Housing decisions diverged after reload.");
            var lost = Load(rules, game.Save());
            var displaced = lost.State.Citizens[applicant.Id];
            lost.State.Buildings[home.Id].Health = 0;
            lost.Civilian(displaced, lost.Step);
            if (displaced.Moving || displaced.Migration is not null || displaced.SeekingHomeSince == 0 ||
                displaced.Wealth != 4 || displaced.WorkOrder != WorkerOrder.Automatic)
                throw new InvalidOperationException("A lost reservation must end the old route without costing a person or their savings.");
            var birth = Load(rules, game.Save());
            var owner = birth.State.Nations[0];
            owner.BirthProgress = 1;
            var parents = birth.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
            foreach (var parent in parents) { parent.Age = 25; parent.Happiness = 90; }
            int newborn = birth.State.NextId;
            birth.UpdatePopulation(owner, parents, 1);
            if (!birth.State.Citizens.TryGetValue(newborn, out var baby) || baby.Home == home.Id ||
                birth.ReservedBedsByHome().GetValueOrDefault(home.Id) != 1)
                throw new InvalidOperationException("Birth used a bed already promised to a traveller.");
            var traveling = Load(rules, game.Save());
            for (int i = 0; i < rules.TickRate * 22; i++) { game.Advance(); traveling.Advance(); }
            if (applicant.Home != home.Id || applicant.Migration is not null || game.Save() != traveling.Save())
                throw new InvalidOperationException("The applicant failed to reach the booked bed after a mid-trip reload.");
        }
        Console.WriteLine("Housing searches preserve workers, savings, reservations and arrival in both inventory modes.");
    }

    private static void VerifyTreasuryStatement(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        foreach (bool currency in new[] { false, true })
        {
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: local, MonetaryEconomy: currency));
            var state = sim.State;
            var owner = state.Nations[0];
            var people = state.Citizens.Values.Where(p => p.Nation == 0).ToArray();
            owner.SetTreasury(5_000_000.0625);
            if (sim.InspectTreasury(0, 0) is not { Closed: false, Balance: 5_000_000.0625 } ||
                sim.InspectTreasury(0, 1) is not null || sim.InspectTreasury(-2, 0) is not null ||
                sim.InspectTreasury(-1, -1) is not null || sim.InspectTreasury(0, state.Nations.Count) is not null)
                throw new InvalidOperationException("Treasury permission, precision or opening day failed.");
            owner.SetTreasury(120);
            people[0].Workplace = people[0].Home;
            people[1].Unit = UnitKind.Infantry;
            double start = owner.Treasury;
            Array.Clear(owner.ProducedToday);
            Array.Clear(owner.UsedToday);
            sim.EarnMarketIncome(owner, 4);
            owner.Store(Resource.Gold, 5, float.PositiveInfinity);
            owner.Spend(Resource.Gold, 3);
            state.Tick = (long)(rules.TickRate * rules.SecondsPerDay);
            sim.NewDay();
            owner.Spend(Resource.Gold, 2);
            var saved = sim.Save();
            var read = sim.InspectTreasury(0, 0)!.Value;
            if (!read.Closed || !read.Itemised || read.Payroll <= 0 || read.WageTax <= 0 || read.Upkeep <= 0 ||
                Math.Abs(read.OutsideSales - 4) > .001 || Math.Abs(read.OtherReceipts - 5) > .001 ||
                Math.Abs(read.OtherSpending - 3) > .001 || read.OpenSpending != 2 ||
                Math.Abs(start + read.Net + read.OpenReceipts - read.OpenSpending - read.Balance) > .001 ||
                sim.InspectTreasury(-1, 0) != read || saved != sim.Save() ||
                Load(rules, saved).InspectTreasury(0, 0) != read)
                throw new InvalidOperationException($"Treasury mismatch. Local {local}, currency {currency}, {read}.");
            if (currency) continue;
            owner.Money.StandardPayRecorded = false;
            owner.Money.LastTax = owner.Money.LastPayroll = owner.Money.LastUpkeep = 0;
            var legacy = Load(rules, sim.Save());
            var prior = legacy.InspectTreasury(0, 0)!.Value;
            if (!prior.Closed || prior.Itemised || prior.Net != read.Net)
                throw new InvalidOperationException("A legacy treasury reported an unrecorded breakdown.");
            legacy.State.Tick *= 2;
            legacy.NewDay();
            if (legacy.InspectTreasury(0, 0) is not { Itemised: true })
                throw new InvalidOperationException("The first standard payroll was never recorded.");
        }
        Console.WriteLine("Treasury statement verified both stock modes, currency settings, opening, closing, access and legacy payroll.");
    }

    private static void VerifyDailySites(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: local, MonetaryEconomy: local));
            var house = sim.AddBuilding(0, BuildingKind.House, sim.State.Nations[0].Capital + new Point(8, 0), 1);
            house.Level = 4;
            var shop = sim.AddBuilding(0, BuildingKind.Marketplace, house.Position + new Point(7, 0), .4f);
            sim.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay);
            sim.NewDay();
            if (sim._ownedSites[0].Count < 3 || shop.Retail is not null)
                throw new InvalidOperationException("An unfinished shop participated in trade.");

            // Same number of sites, new owner, completed market and empty treasury.
            house.Nation = shop.Nation = 1;
            shop.Progress = 1;
            shop.LastStaffedDay = sim.Day;
            sim.State.Nations[1].SetTreasury(0);
            float health = house.Health;
            sim.State.Tick *= 2;
            sim.RefreshAssignments();
            var copy = Load(rules, sim.Save());
            foreach (var run in new[] { sim, copy })
            {
                run.NewDay();
                foreach (var nation in run.State.Nations)
                    if (!run._ownedSites[nation.Id].SequenceEqual(run.State.Buildings.Values.Where(b => b.Nation == nation.Id)))
                        throw new InvalidOperationException("Daily sites retained a former owner or changed order.");
                if (run.State.Buildings[house.Id].Health >= health || (run.State.Buildings[shop.Id].Retail is not null) != local)
                    throw new InvalidOperationException($"Daily maintenance or trade mismatch. Local {local}, loaded {run == copy}, " +
                        $"health {health} to {run.State.Buildings[house.Id].Health}, shop {run.State.Buildings[shop.Id].Retail != null}, " +
                        $"upkeep {run.LevelOf(run.State.Buildings[house.Id])?.Maintenance}, day {run.Day}, staffed {run.State.Buildings[shop.Id].LastStaffedDay}.");
            }
            if (sim.Save() != copy.Save()) throw new InvalidOperationException("Daily sites diverged after a transfer and reload.");
        }
        Console.WriteLine("Daily sites verified ownership transfers, maintenance, trade and reload in both store modes.");
    }

    private static void VerifyHouseholdBooks(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        foreach (float tax in new[] { .04f, .25f })
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: local, MonetaryEconomy: local));
            var country = game.State.Nations[0];
            var people = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
            var worker = people[0];
            var child = people[1];
            child.Age = 5;
            worker.Age = 28;
            worker.Household = child.Household = 501;
            people[2].Household = 0;
            people[3].Household = people[2].Id;
            worker.Workplace = worker.Home;
            float savings = worker.Wealth + child.Wealth;
            country.Tax = tax;
            country.SetTreasury(100);
            if (game.InspectHouseholds(1, 0).Length != 0 || game.InspectHouseholds(0, 1).Length != 0 ||
                game.InspectHouseholds(-1, 0).Length != people.Length - 1 || country.Money.BudgetDay != 0)
                throw new InvalidOperationException("Opening household privacy or legacy grouping failed.");
            game.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay);
            game.NewDay();
            var expected = game.Save();
            var first = game.InspectHouseholds(0, 0).Single(h => h.Members.Length == 2);
            if (Math.Abs(first.Gross - rules.DailyWage) > .0001f || Math.Abs(first.Tax - first.Gross * tax) > .0001f ||
                Math.Abs(first.Savings - savings - first.TakeHome) > .0001f || first.Unpaid != 0 || first.ShortMeals != 0 ||
                first.Purchases != 0 || game.Save() != expected || country.Money.BudgetDay != game.Day)
                throw new InvalidOperationException("Household wages, tax or savings did not reconcile.");
            var restored = Load(rules, expected);
            if (restored.State.Citizens[worker.Id].LastBudget != worker.LastBudget)
                throw new InvalidOperationException("Daily receipts changed after reload.");
            country.SetTreasury(0);
            country.Stock[(int)Resource.Food] = 0;
            foreach (var site in game.State.Buildings.Values.Where(s => s.Nation == 0 && s.Inventory is not null))
                site.Inventory![(int)Resource.Food] = 0;
            game.State.Tick *= 2;
            game.NewDay();
            var later = game.InspectHouseholds(0, 0).Single(h => h.Members.Length == 2);
            if (later.Gross != 0 || later.Unpaid <= 0 || later.Tax != 0 || later.ShortMeals != 2 ||
                later.Savings != first.Savings || later.ClothingDue != (local ? 2 : 0))
                throw new InvalidOperationException("Daily reset, missed wages or short meal report failed.");
            worker.Nation = 1;
            if (game.InspectHouseholds(1, 1).Any(h => h.Unpaid > 0))
                throw new InvalidOperationException("A transfer exposed private transactions in a different nation.");
        }
        Console.WriteLine("Household books verified wages, taxes, shared savings, missed meals, privacy and reload.");
    }
}
