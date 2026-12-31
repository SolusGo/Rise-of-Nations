namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal void VerifyPolicyCensus()
    {
        foreach (var step in CountPolicyPopulation()) { }
        if (_policyPopulation == null || State.Nations.Any(n => Population(n.Id) != CountLiving(n.Id)) || Population(-1) != 0)
            throw new InvalidOperationException("Policy review used a stale resident count.");
    }

    private static void VerifyPolicyBoundary(Balance rules)
    {
        var game = New(rules, 42, world: new WorldSettings(Diplomacy: true));
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        int count = game.Population(0);
        people[0].Embarked = 1;
        people[1].Health = 0;
        game.VerifyPolicyCensus();
        if (game.Population(0) != count - 1) throw new InvalidOperationException("Incorrect passenger or casualty count.");
        people[0].Embarked = 0;
        people[1].Health = 50;
        game.State.Tick = (long)(rules.SecondsPerDay * rules.TickRate) - 1;
        var replay = Load(rules, game.Save());
        game.Advance();
        replay.Advance();
        if (game._policyPopulation is not null || replay._policyPopulation is not null || game.Save() != replay.Save())
            throw new InvalidOperationException("A policy census survived the day or changed a reload.");
        int after = game.Population(0);
        people[0].Health = 0;
        if (game.Population(0) != after - 1) throw new InvalidOperationException("Queries after the review must be live.");
        Console.WriteLine("Policy census verified passengers, casualties, daily scope and reload.");
    }

    private static void VerifyWorkforceRoster(Balance rules, bool local)
    {
        var game = New(rules, 42, world: new WorldSettings(LocalStores: local));
        var hall = game.State.Buildings.Values.Single(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var house = game.AddBuilding(0, BuildingKind.House, hall.Position + new Point(12, 0), 1);
        house.HousingCapacity = 1;
        var project = game.AddBuilding(0, BuildingKind.House, hall.Position + new Point(-12, 0), .2f);
        var visitor = game.State.Citizens.Values.First(c => c.Nation == 1);
        visitor.Migration = new ResidenceMove { Destination = house.Id, AdmittedNation = 0 };
        var resident = game.State.Citizens.Values.First(c => c.Nation == 0);
        resident.Home = 0;
        resident.WorkOrder = WorkerOrder.Hold;
        resident.Position = house.Position + new Point(0, 3);

        // Count cross-border reservations before matching even the first nation.
        game.AssignJobsAndHomes();
        if (resident.Home != hall.Id || game.Beds(0) != game.Capacity(hall) + 1 ||
            !game._workforce.Nations[0].Sites.Contains(project) || game._workforce.Nations[0].Homes.Contains(project))
            throw new InvalidOperationException("Missing reservation or unfinished housing entered the bed count.");
        resident.Home = 0;
        visitor.Unit = UnitKind.Scout;
        visitor.SeekingHomeSince = 1;
        project.Progress = 1;
        project.Nation = 2;
        var saved = game.Save();
        game.RefreshAssignments();
        if (game.Save() != saved || visitor.Migration is null)
            throw new InvalidOperationException("An ordinary counter refresh modified a legacy reservation.");
        var copy = Load(rules, saved);
        foreach (var run in new[] { game, copy })
        {
            run.AssignJobsAndHomes();
            var soldier = run.State.Citizens[visitor.Id];
            if (soldier.Migration is not null || soldier.SeekingHomeSince != 0 || run._workforce.Reserved.Count != 0 ||
                run.State.Citizens[resident.Id].Home != house.Id || run.Residents(house.Id) != 1)
                throw new InvalidOperationException("A released bed was not offered during the scheduled review.");
            foreach (var nation in run.State.Nations)
            {
                var roster = run._workforce.Nations[nation.Id];
                var sites = run.State.Buildings.Values.Where(b => b.Nation == nation.Id && b.Health > 0);
                if (!roster.Sites.SequenceEqual(sites) ||
                    !roster.Homes.SequenceEqual(sites.Where(b => b.Complete && run.Capacity(b) > 0)) ||
                    !roster.People.SequenceEqual(run.State.Citizens.Values.Where(c => c.Nation == nation.Id && c.Health > 0)))
                    throw new InvalidOperationException("Lost the original workforce order after the ownership change.");
            }
            run.State.Buildings.Remove(house.Id);
            soldier.Health = 0;
            run.AssignJobsAndHomes();
            if (run._workforce.SiteIds.Contains(house.Id) || run.State.Citizens[resident.Id].Home != hall.Id ||
                run._workforce.Nations[1].People.Contains(soldier))
                throw new InvalidOperationException("Demolished building or casualty remained in workforce records.");
        }
        if (game.Save() != copy.Save()) throw new InvalidOperationException("Workforce changed across a reload.");
        Console.WriteLine($"Workforce verified vacancies, reservations, transfer, removal, roster order and reload. Local stores {local}.");
    }

    internal static void VerifyPlanner(Balance rules)
    {
        VerifyPolicyBoundary(rules);
        VerifyLateArchive(rules);
        VerifyLocalChanges(rules);
        VerifyRouteBurst(rules);
        VerifyCivicInitiatives(rules);
        VerifyPetitions(rules);
        VerifyElections(rules);
        VerifyServiceOaths(rules);
        VerifyLeagueAgenda(rules);
        VerifyDiplomaticMemory(rules);
        VerifySurveyStamps();
        VerifyResidentialInfluence(rules);
        int trials = 0;
        foreach (bool local in new[] { false, true })
        {
            VerifyWorkforceRoster(rules, local);
            VerifyResearchFactors(rules, local);
            VerifyCivicPlanning(rules, local);
            VerifyStreets(rules, local);
            var game = New(rules, 42, world: new WorldSettings(LocalStores: local, Diplomacy: true));
            var nation = game.State.Nations[0];
            var origin = nation.Capital;
            var school = game.AddBuilding(0, BuildingKind.School, origin + new Point(10, 0), 1);
            var university = game.AddBuilding(0, BuildingKind.University, origin + new Point(0, -12), 1);
            var wall = game.AddBuilding(0, BuildingKind.Wall, origin + new Point(-10, 0), 1);
            var people = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
            foreach (var item in new[] { (school, 2), (university, 3), (school, 2) })
            {
                people[0].Workplace = item.Item1.Id;
                people[0].Activity = Activity.Working;
                game.RefreshAssignments();
                int highest = people.Max(game.StaffedTier);
                if (highest != item.Item2 || game.ResearchStaff(0, highest) != 1 || game.ResearchStaff(0, highest + 1) != 0)
                    throw new InvalidOperationException("A change of research staff did not update eligible facilities.");
                foreach (var technology in rules.Technologies)
                {
                    if (game.ResearchProblem(0, technology.Key, highest) != game.ResearchProblem(0, technology.Key))
                        throw new InvalidOperationException("Research planning disagrees with the funding panel.");
                    trials++;
                }
                people[0].Activity = Activity.Resting;
                if (game.ResearchStaff(0, 1) != 0 || people.Max(game.StaffedTier) > 0)
                    throw new InvalidOperationException("A resting scholar counted toward active research.");
            }
            VerifyResearchStaffing(Load(rules, game.Save()), school.Id, university.Id);
            foreach (var kind in rules.Buildings.Keys)
            for (int i = 0; i < 32; i++)
            {
                Point point = i == 0 ? wall.Position : origin + Point.Polar(i * 2.399963f, i * 1.35f);
                bool preview = game.PlacementProblem(0, kind, point, false) is null;
                bool planned = game.PlacementProblem(0, kind, point, false, false, planning: true) is null;
                if (preview != planned)
                    throw new InvalidOperationException($"Planner and preview disagree for {kind} at {point.X}, {point.Y}.");
                trials++;
            }
        }
        Console.WriteLine($"Verified {trials} planning and preview comparisons, both inventories, civic investment and changing research staff.");
    }

    private static void VerifyResearchStaffing(Simulation game, int school, int university)
    {
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var counts = new ResearchStaffing[game.State.Nations.Count];
        void Compare()
        {
            game.CountResearchStaff(counts);
            foreach (var country in game.State.Nations)
                for (int tier = 1; tier <= 3; tier++)
                    if (counts[country.Id].At(tier) != game.ResearchStaff(country.Id, tier))
                        throw new InvalidOperationException($"Research staff mismatch in nation {country.Id} at tier {tier}.");
        }

        foreach (var person in people)
        {
            person.Workplace = university;
            person.Activity = Activity.Working;
        }
        people[0].Workplace = school;
        people[1].Unit = UnitKind.Infantry;
        people[2].Activity = Activity.GoingToWork;
        people[3].Workplace = int.MaxValue;
        Compare();
        game.State.Buildings[university].Nation = 1;
        Compare();
        people[4].Nation = 1;
        Compare();
        game.State.Buildings[university].Progress = .9f;
        people[0].Health = 0;
        Compare();
        game.State.Buildings[university].Progress = 1;
        game.State.Buildings[university].Health = 0;
        Compare();
    }

    private static void VerifySurveyStamps()
    {
        var terrain = new Terrain(42, WorldSettings.Standard);
        var vision = new VisionRules { ForestDetectionRadius = 0 };
        var grid = new ReconGrid(terrain, vision, 2);
        int forest = Enumerable.Range(0, grid.Size * grid.Size).First(i => terrain.NearDeposit(
            new Point((i % grid.Size + .5f) * grid.Step - terrain.Half, (i / grid.Size + .5f) * grid.Step - terrain.Half),
            DepositKind.Forest, -1));
        int adjacent = forest % grid.Size == 0 ? forest + 1 : forest - 1;
        var guard = new SightObserver(adjacent, 1, 1.55f, false);
        var chart = new byte[grid.ByteCount];
        grid.BeginSurvey();
        grid.Draw(0, [guard], chart);
        if (grid.At(0, forest, chart) != Sight.Visible || grid.CanDetect(0, forest))
            throw new InvalidOperationException("A distant guard must see the canopy without detecting the unit.");
        grid.BeginSurvey();
        grid.Draw(0, [], chart);
        grid.Draw(1, [guard with { Scout = true }]);
        if (grid.At(0, forest, chart) != Sight.Remembered || !grid.CanDetect(1, forest))
            throw new InvalidOperationException("A scout shared a live detection with a different viewer.");
        grid.BeginSurvey();
        grid.Draw(0, [guard], chart);
        if (grid.Traces != 2 || grid.CanDetect(0, forest))
            throw new InvalidOperationException("A returning guard lost the sightline or inherited scout detection.");
        vision.ForestDetectionRadius = 2 * grid.Step;
        grid.Draw(0, [guard], chart);
        if (!grid.CanDetect(0, forest))
            throw new InvalidOperationException("Changing the forest radius did not update detection.");
    }

    private static void VerifyResidentialInfluence(Balance rules)
    {
        var game = New(rules, 42);
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0);
        var second = game.AddBuilding(0, BuildingKind.House, hall.Position + new Point(24, 0), 1);
        var people = game.State.Citizens.Values.ToArray();
        foreach (var person in people) person.Home = hall.Id;
        people[2].Unit = UnitKind.Infantry;
        people[2].Position = hall.Position + new Point(5, 0);
        var reference = new Territory(game);
        var expected = new float[game.State.Nations.Count];
        var actual = new float[expected.Length];
        void Compare()
        {
            game.Borders.Update();
            reference.Update(reuseHomes: false);
            for (int y = 0; y < reference.Resolution; y++)
            for (int x = 0; x < reference.Resolution; x++)
            {
                var at = reference.Position(x, y);
                CheckSample(at);
                CheckSample(at + new Point(.71f, 1.32f));
            }

            void CheckSample(Point at)
            {
                reference.SignedMargins(at, expected);
                game.Borders.SignedMargins(at, actual);
                if (!expected.AsSpan().SequenceEqual(actual) || game.Borders.OwnerAt(at) != reference.OwnerAt(at))
                    throw new InvalidOperationException($"Residential influence changed at {at}.");
                for (int i = 0; i < actual.Length; i++)
                    if (game.Borders.Signed(i, at) != expected[i])
                        throw new InvalidOperationException($"Influence margin changed for nation {i} at {at}.");
            }
        }
        Compare();
        people[0].Home = people[1].Home = second.Id;
        people[2].Unit = null;
        people[3].Health = 0;
        people[4].Nation = 1;
        Compare();
        game.State.Buildings.Remove(hall.Id);
        Compare();
    }

    private static void VerifyCivicInitiatives(Balance rules)
    {
        var profiles = rules.Nations.CampaignProfiles(3, 42);
        profiles[0] = profiles[0] with { Government = Government.Commonwealth, Traits = [] };
        var game = New(rules, 42, profiles);
        var owner = game.State.Nations[0];
        var citizens = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0);
        foreach (var c in citizens) { c.Happiness = 90; c.Wealth = 0; }
        owner.Strategy = new(StrategicGoal.CivicDevelopment, 1, 10, 1, null, "Housing", "More beds", 8, 35);
        owner.CrowdedDays = 5;
        owner.SetTreasury(500);
        owner.Stock[(int)Resource.Food] = citizens.Length * rules.Meal * 30;
        var house = game.AddBuilding(0, BuildingKind.House, hall.Position + new Point(12, 0), .2f);
        citizens[0].Workplace = house.Id;
        game.RefreshAssignments();
        void Review() => game.ReviewCivicInitiatives(owner, citizens.Length);
        Review();
        owner.Computer = true;
        owner.MealCoverage = .8f;
        Review();
        owner.MealCoverage = 1;
        owner.SetTreasury(35 + rules.CivicPolicies[CivicPolicy.PublicWorks].Cost);
        Review();
        owner.SetTreasury(500);
        owner.MissedPay = [new(citizens[0].Id, "Builder", "Builder", 1, false)];
        Review();
        owner.MissedPay = null;
        house.Progress = 0;
        Review();
        if (game.State.Motions.Count != 0)
            throw new InvalidOperationException("Player control, hunger, payroll or a site waiting for materials must prevent spending.");
        house.Progress = .2f;
        Review();
        Review();
        var initiative = game.State.Motions.Values.Single();
        if (initiative.Policy != CivicPolicy.PublicWorks || initiative.Initiative is null ||
            initiative.Opening is not { Yes: > 0 } || owner.Treasury != 500)
            throw new InvalidOperationException("The AI must sponsor one affordable motion without prepayment.");
        var funded = Load(rules, game.Save());
        var shortfall = Load(rules, game.Save());
        shortfall.State.Nations[0].SetTreasury(40);
        foreach (var world in new[] { game, funded, shortfall })
        {
            world.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * (initiative.DecisionDay - 1));
            world.ReviewCouncil();
        }
        if (game.Save() != funded.Save() || initiative.Status != MotionStatus.Enacted ||
            owner.Treasury != 500 - rules.CivicPolicies[CivicPolicy.PublicWorks].Cost ||
            shortfall.State.Motions[initiative.Id].Status != MotionStatus.Unfunded ||
            shortfall.State.Nations[0].Treasury != 40)
            throw new InvalidOperationException("Recheck payroll protection on decision day and charge exactly once across reload.");

        // A region can secure a debate before housing. A council with
        // insufficient backing must not burn motion IDs until a vote passes.
        game = New(rules, 42, profiles);
        owner = game.State.Nations[0];
        owner.Strategy = new(StrategicGoal.Research, 1, 10, 1, null, "School", "Train", 5, 24);
        owner.Computer = true;
        owner.SetTreasury(500);
        owner.Stock[(int)Resource.Food] = citizens.Length * rules.Meal * 30;
        citizens = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var town = new Settlement { Id = game.State.NextSettlementId++, Nation = 0, Residents = 20,
            Name = "Westport", Loyalty = 42 };
        game.State.Settlements.Add(town.Id, town);
        int next = game.State.NextMotionId;
        foreach (var c in citizens) { c.Happiness = 0; c.Wealth = 40; }
        Review();
        if (game.State.NextMotionId != next) throw new InvalidOperationException("A minority could force a discretionary debate.");
        foreach (var c in citizens) { c.Happiness = 95; c.Wealth = 1; }
        Review();
        var assembly = game.State.Motions.Values.Single();
        if (assembly.Policy != CivicPolicy.LocalRepresentation || assembly.Initiative?.Contains(town.Name) != true)
            throw new InvalidOperationException("Respond to an unoccupied region with low loyalty.");
        game.State.Motions.Clear();
        town.Loyalty = 85;
        var school = game.AddBuilding(0, BuildingKind.School, owner.Capital + new Point(10, 0), 1);
        citizens[0].Workplace = school.Id;
        citizens[0].Activity = Activity.Working;
        owner.Research.Completed.Add("civil-register");
        owner.Research.Queue.Add("civic-training");
        Review();
        owner.Research.Funded.Add("civic-training");
        owner.Research.Progress["civic-training"] = rules.Technologies["civic-training"].Work - 1;
        Review();
        if (game.State.Motions.Count > 0)
            throw new InvalidOperationException("A short or unfunded project should not justify a two-day education vote.");
        owner.Research.Progress.Clear();
        Review();
        if (game.State.Motions.Values.Single().Policy != CivicPolicy.Education)
            throw new InvalidOperationException("Fund a long, staffed research project with majority support.");
        Console.WriteLine("AI housing, representation, research, franchise, reserve protection, changed funding and reload passed.");
    }

    private static void VerifyPetitions(Balance rules)
    {
        var profiles = rules.Nations.CampaignProfiles(3, 42);
        profiles[0] = profiles[0] with { Government = Government.Commonwealth, Traits = [] };
        var game = New(rules, 42, profiles);
        var owner = game.State.Nations[0];
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        owner.SetTreasury(500);
        foreach (var c in people) { c.Wealth = 0; c.Happiness = 85; c.Hunger = 0; }
        var bill = game.ProposePolicy(0, CivicPolicy.Rationing).Motion!;
        if (game.PreviewRelief(0, bill.Id) is not null)
            throw new InvalidOperationException("A single interest cannot file a joint petition.");
        people[0].Unit = UnitKind.Infantry;
        var child = game.AddCitizen(0, owner.Capital, 10);
        child.Wealth = 0;
        string before = game.Save();
        var offer = game.PreviewRelief(0, bill.Id)!.Value;
        if (game.Save() != before || offer.Petition.Groups.Length != 2 || offer.Petition.Signatures != people.Length ||
            offer.Forecast.Yes != people.Length || offer.Forecast.Yes <= game.PollCouncil(bill).Yes ||
            !offer.Forecast.Reasons.Any(r => r.Reason == VoteReason.Relief && r.For > 0) || game.AcceptRelief(1, bill.Id))
            throw new InvalidOperationException("Preview must respect age, nation, existing voters and treasury.");
        owner.SetTreasury(rules.CivicPolicies[bill.Policy].Cost);
        if (game.AcceptRelief(0, bill.Id)) throw new InvalidOperationException("A coalition cannot pledge money it lacks.");
        owner.SetTreasury(500);
        if (!game.AcceptRelief(0, bill.Id) || game.AcceptRelief(0, bill.Id) || owner.Treasury != 500 ||
            game.PollCouncil(bill).Yes != offer.Forecast.Yes || bill.Opening!.Yes == offer.Forecast.Yes)
            throw new InvalidOperationException("The concession should move support once without rewriting the opening vote.");
        var next = game.ProposePolicy(0, CivicPolicy.Education).Motion!;
        if (game.AcceptRelief(0, next.Id)) throw new InvalidOperationException("Cannot promise overlapping grants.");
        game.State.Motions.Remove(next.Id);
        var copy = CampaignSnapshot.Capture(game.State);
        if (ReferenceEquals(copy.Motions[bill.Id].Relief!.Groups, bill.Relief!.Groups))
            throw new InvalidOperationException("Petition signature totals leaked into the writer snapshot.");
        people[1].Wealth = 2 * rules.DailyWage;
        string folder = Directory.CreateTempSubdirectory("sovereign-relief-").FullName;
        Simulation reload;
        try
        {
            var slot = new CampaignSaves(folder).Write(game, Guid.NewGuid(), "Council debate", SaveSlotKind.Quick);
            reload = new CampaignSaves(folder).Load(rules, slot.Id).World;
            if (reload.Save() != game.Save()) throw new InvalidOperationException("The saved petition changed on load.");
        }
        finally { Directory.Delete(folder, recursive: true); }
        void Decide(Simulation sim)
        {
            int day = sim.State.Motions.Values.Single(m => m.Status == MotionStatus.Pending).DecisionDay;
            sim.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * (day - 1));
            sim.ReviewCouncil();
        }
        var rejected = Load(rules, game.Save());
        foreach (var voter in rejected.State.Citizens.Values.Where(c => c.Nation == 0)) voter.Happiness = 0;
        rejected.State.Nations[0].SetTreasury(0);
        Decide(rejected);
        if (rejected.State.Motions[bill.Id].Status != MotionStatus.Rejected ||
            rejected.State.Citizens[people[0].Id].Wealth != 0)
            throw new InvalidOperationException("A failed vote made a payment.");
        Decide(game);
        Decide(reload);
        float cost = rules.CivicPolicies[bill.Policy].Cost + (people.Length - 1) * rules.DailyWage;
        if (game.Save() != reload.Save() || bill.Status != MotionStatus.Enacted ||
            Math.Abs(owner.Treasury - (500 - cost)) > .0001 || child.Wealth != 0 ||
            people[1].Wealth != 2 * rules.DailyWage || people.Where(c => c != people[1]).Any(c => c.Wealth != rules.DailyWage) ||
            bill.Relief.EligibleAtDecision != people.Length - 1 || game.AcceptRelief(0, bill.Id))
            throw new InvalidOperationException("Relief must follow current means and transfer exactly once across reload.");
        string paid = game.Save();
        game.ReviewCouncil();
        if (game.Save() != paid) throw new InvalidOperationException("Review paid a second time.");

        // A publicly funded school is unpopular with these households.
        // The AI can reach a majority only by funding the full package.
        var ai = New(rules, 42, profiles);
        owner = ai.State.Nations[0];
        owner.Computer = true;
        owner.SetTreasury(500);
        owner.Strategy = new(StrategicGoal.Research, 1, 10, 1, null, "School", "Train", 5, 24);
        people = ai.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        owner.Stock[(int)Resource.Food] = people.Length * rules.Meal * 30;
        foreach (var c in people) { c.Happiness = 35; c.Wealth = 0; }
        people[0].Workplace = ai.AddBuilding(0, BuildingKind.School, owner.Capital + new Point(10, 0), 1).Id;
        people[0].Activity = Activity.Working;
        owner.Research.Completed.Add("civil-register");
        owner.Research.Queue.Add("civic-training");
        owner.Research.Funded.Add("civic-training");
        ai.ReviewCivicInitiatives(owner, people.Length);
        var education = ai.State.Motions.Values.SingleOrDefault();
        if (education?.Relief is null || education.Opening!.Yes > education.Opening.No ||
            ai.PollCouncil(education).Yes <= ai.PollCouncil(education).No)
            throw new InvalidOperationException("The AI missed a viable education and relief coalition.");
        owner.SetTreasury(ai.CouncilCost(education) + 1);
        Decide(ai);
        if (education.Status != MotionStatus.Unfunded || people.Any(c => c.Wealth != 0))
            throw new InvalidOperationException("AI relief may not draw on protected reserves.");
        profiles[0] = profiles[0] with { Government = Government.Monarchy };
        var monarchy = New(rules, 42, profiles);
        people = monarchy.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        foreach (var c in people) c.Wealth = 0;
        people[0].Unit = UnitKind.Infantry;
        var royal = monarchy.ProposePolicy(0, CivicPolicy.Education).Motion!;
        if (monarchy.PreviewRelief(0, royal.Id) is not { } royalOffer ||
            royalOffer.Petition.Signatures != people.Length || royalOffer.Forecast.Yes + royalOffer.Forecast.No != 1)
            throw new InvalidOperationException("Signatures cannot expand the royal franchise.");
        Console.WriteLine("Joint petitions, support changes, cash transfers, AI reserves, rejection and saved concessions passed.");
    }

    private static void VerifyRouteBurst(Balance rules)
    {
        var game = New(rules, 42);
        int window = 4 * rules.TickRate;
        if (game.RouteBudget(0) != ReplansPerTick || game.RouteBudget(ReplansPerTick * window) != ReplansPerTick ||
            game.RouteBudget(ReplansPerTick * window + 1) != ReplansPerTick + 1 ||
            game.RouteBudget(MaxReplans * window * 2) != MaxReplans)
            throw new InvalidOperationException("Out-of-bounds route budget.");
        game.State.Tick = 100;
        var start = game.State.Nations[0].Capital + new Point(0, 10);
        var target = start + new Point(4, 0);
        var queue = new List<Citizen>();
        for (int i = 0; i < MaxReplans * window + 1; i++)
        {
            var person = game.AddCitizen(0, start, 25);
            game.FollowRoute(person, target, [target]);
            person.RouteRoadRevision--;
            person.RouteDeferredAt = game.Tick - 1;
            queue.Add(person);
        }
        // A new explicit order has a head start, but cannot preempt a
        // civilian who has already waited longer than that allowance.
        queue[^1].RouteDeferredAt = game.Tick - rules.TickRate - 2;
        foreach (var order in queue.Take(MaxReplans)) order.WorkOrder = WorkerOrder.Hold;
        var expected = queue.Take(MaxReplans - 1).Append(queue[^1]).Select(c => c.Id).ToArray();
        var mirror = Load(rules, game.Save());
        foreach (var copy in new[] { game, mirror })
        {
            copy.AdvanceMovement(Math.Min(4, rules.TickRate));
            if (!copy._granted.SetEquals(expected) || copy.PendingReplans != queue.Count - MaxReplans ||
                copy.State.Citizens[queue[MaxReplans - 1].Id].Destination != target)
                throw new InvalidOperationException("A surge lost a deferred order or changed its place in the queue.");
        }
        if (game.Save() != mirror.Save()) throw new InvalidOperationException("Surge scheduling diverged after loading.");
        Console.WriteLine("Route budget, urgent orders, queue age, ID order and burst reload passed.");
    }

    private static void VerifyLocalChanges(Balance rules)
    {
        var game = New(rules, 42);
        var center = game.State.Nations[0].Capital + new Point(12, 0);
        var house = game.AddBuilding(0, BuildingKind.House, center, 0);
        var group = game.State.Citizens.Values.Take(5).ToArray();
        for (int i = 0; i < ReplansPerTick * rules.TickRate; i++)
        {
            var walker = game.AddCitizen(0, center + new Point(30, i * .5f), 25);
            walker.Path = [center + new Point(32, i * .5f)];
        }
        void Assign()
        {
            foreach (var c in group)
            {
                c.Position = center + new Point(42, 0);
                game.FollowRoute(c, center + new Point(46, 0), [center + new Point(46, 0)]);
            }
            group[1].Path.Insert(0, center - new Point(4, 0));
            group[2].Path.Insert(0, center);
            group[2].Waypoint = 1; // Already walked past the obstruction.
            group[3].RouteDeferredAt = 12;
            group[4].RouteRoadRevision--;
        }
        void Verify()
        {
            if (!group.Select(c => c.RouteRoadRevision == game.State.RoadRevision)
                    .SequenceEqual(new[] { true, false, true, false, false }) ||
                group[3].RouteDeferredAt != 12 || group[1].Path.Count != 2)
                throw new InvalidOperationException("Local change lost a bend, resumed a stale walk or reset a waiting order.");
        }
        Assign();
        house.Progress = 1;
        game.CompleteTravelSite(house);
        Verify();
        Assign();
        game.ReviseLocalRoutes(center, 5);
        Verify();
        var tower = game.AddBuilding(0, BuildingKind.Watchtower, center + new Point(6, 0), 0);
        var wall = game.AddBuilding(0, BuildingKind.Wall, center + new Point(10, 0), 0);
        Assign();
        tower.Progress = 1;
        game.CompleteTravelSite(tower);
        Verify();
        Assign();
        wall.Progress = 1;
        game.CompleteTravelSite(wall);
        if (group.Any(c => c.RouteRoadRevision == game.State.RoadRevision))
            throw new InvalidOperationException("A new rampart must trigger a full access check.");
        Assign();
        var linked = game.AddBuilding(0, BuildingKind.Watchtower, center + new Point(14, 0), 1);
        game.CompleteTravelSite(linked);
        if (group.Any(c => c.RouteRoadRevision == game.State.RoadRevision))
            throw new InvalidOperationException("Completing a tower beside a wall must refresh defence links.");
        Console.WriteLine("Local route invalidation, remaining legs, queued orders, lone towers and rampart access passed.");
    }

    private static void VerifyStreets(Balance rules, bool local)
    {
        var game = New(rules, 42, world: new WorldSettings(LocalStores: local, Diplomacy: true), allComputer: true);
        var owner = game.State.Nations[0];
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var store = game.AddBuilding(0, BuildingKind.Warehouse, hall.Position + new Point(10, 2.5f), 1);
        for (int i = game.Population(0); i < 75; i++)
            game.AddCitizen(0, hall.Position + Point.Polar(i * 2.4f, 12), 25);
        game.RefreshPeople();
        game.RefreshAssignments();
        owner.Research.Completed.Add("surveying");
        owner.Stock[(int)Resource.Gold] = 500;
        owner.Stock[(int)Resource.Food] = 600;
        if (local) hall.Inventory![(int)Resource.Food] = 600;
        var trade = new StrategicPlan(StrategicGoal.Trade, 1, 5, 1, null, "", "", 5, 24);
        void Review(Simulation run, StrategicPlan strategy) => run.ReviewStreets(run.State.Nations[0],
            run.State.Buildings.Values.Where(b => b.Nation == 0).ToArray(),
            run.State.Citizens.Values.Where(c => c.Nation == 0).ToArray(), strategy);
        Building[] Roads(Simulation run) => run.State.Buildings.Values.Where(b => b.Kind == BuildingKind.Road).ToArray();
        owner.Computer = false;
        Review(game, trade);
        owner.Computer = true;
        Review(game, trade with { Goal = StrategicGoal.Survival });
        owner.MealCoverage = .8f;
        Review(game, trade);
        owner.MealCoverage = 1;
        owner.Stock[(int)Resource.Gold] = 20;
        Review(game, trade);
        owner.Stock[(int)Resource.Gold] = 500;
        if (Roads(game).Length > 0) throw new InvalidOperationException("Roads bypassed player control or emergency reserves.");
        float stone = owner.Amount(Resource.Stone);
        var clone = Load(rules, game.Save());
        Review(game, trade);
        Review(game, trade);
        Review(clone, trade);
        var roads = Roads(game);
        if (roads.Length is < 3 or > 6 || game.Save() != clone.Save() ||
            roads.Any(r => r.Complete || !game.CanAutoStaff(r)) || game.RoadRoute(roads[0]).Count() != roads.Length ||
            owner.Amount(Resource.Stone) != stone - (local ? 0 : roads.Length * rules.Buildings[BuildingKind.Road].Cost[Resource.Stone]))
            throw new InvalidOperationException($"Street planning, costs or reload failed for {roads.Length} segments, local {local}.");

        var workers = game.State.Citizens.Values.Where(p => p.Nation == 0).Take(2).ToArray();
        var distant = game.State.Citizens.Values.First(p => p.Nation == 1);
        foreach (var c in workers.Append(distant))
        {
            c.Destination = c.Position + new Point(1, 0);
            c.Path = [c.Destination];
            c.RouteRoadRevision = game.State.RoadRevision;
        }
        workers[0].Position = game.RoadApron(hall);
        workers[0].Destination = game.RoadApron(store);
        workers[0].Path = [workers[0].Destination];
        workers[1].RouteRoadRevision--;
        foreach (var segment in roads)
        {
            segment.Progress = 1;
            game.OpenPaving(segment);
        }
        var from = game.RoadApron(hall);
        var to = game.RoadApron(store);
        if (game.EntranceLinks().Count(e => e.Building.Id == hall.Id || e.Building.Id == store.Id) != 2 ||
            game.TravelCost(from, [to]) >= from.DistanceTo(to) ||
            distant.RouteRoadRevision != game.State.RoadRevision || workers.Any(w => w.RouteRoadRevision == game.State.RoadRevision))
            throw new InvalidOperationException("Road opening must connect both doors, benefit travel and preserve unresolved requests.");
        Console.WriteLine($"Connected {roads.Length} AI road segments with local stores {local}. Distant route and replay passed.");
    }

    private static void VerifyLateArchive(Balance rules)
    {
        var sim = New(rules, 42, world: new WorldSettings(Diplomacy: true));
        var state = sim.State;
        for (int i = 0; i < 80; i++)
        {
            int id = state.NextDiplomaticId++;
            state.Treaties.Add(id, new Treaty { Id = id, Proposer = 0, Receiver = 1, Ended = 1, Kind = TreatyKind.ResearchPact });
            state.DiplomaticOffers.Add(id, new TreatyOffer { Id = id, Proposer = 0, Receiver = 1,
                Kind = TreatyKind.ResearchPact, UntilDay = -10, Status = OfferState.Expired });
        }
        sim._inTick = true;
        if (sim.TreatyCandidates.Any() || sim.RecentOffers.Any() || sim.Agreements(0, 1).Count() != 80)
            throw new InvalidOperationException("Historical diplomacy leaked into the active list or was discarded.");
        var pact = sim.ProposeTreaty(0, 1, TreatyKind.ResearchPact).Offer!;
        if (sim.RecentOffers.Single() != pact || sim.ProposeTreaty(0, 1, TreatyKind.ResearchPact).Offer != null ||
            sim.AnswerTreaty(1, pact.Id, true) is not null || sim.LiveTreaties(0, 1, pact.Kind).Count() != 1)
            throw new InvalidOperationException("A same-tick proposal or acceptance was missed.");
        sim.TreatyCandidates.Single().Ended = sim.Day;
        if (sim.LiveTreaties(0, 1, pact.Kind).Any()) throw new InvalidOperationException("Termination was not observed.");
        sim._inTick = false;

        var first = sim.MovementRoster().First();
        state.Citizens.Remove(first.Id);
        sim.AddCitizen(first.Nation, first.Position, 18);
        if (!sim.MovementRoster().SequenceEqual(state.Citizens.Values))
            throw new InvalidOperationException("Equal-sized census replacement left a stale movement list.");
        Console.WriteLine("Large diplomatic history, same-tick changes and equal-sized population replacement passed.");
    }

    private static void VerifyLeagueAgenda(Balance rules)
    {
        var game = New(rules, 42, world: new WorldSettings(Diplomacy: true, Reconnaissance: true), allComputer: true);
        var c = game.State.Nations[2];
        var league = game.FoundOrganisation(0, OrganisationKind.RegionalLeague)!;
        league.Members.Add(1);
        int chair = (game.Day / 6 + league.Id) % 2;
        var delegateNation = game.State.Nations[chair];
        delegateNation.Intel.Nations.UnionWith([1 - chair, c.Id]);
        game.State.Nations[1 - chair].Intel.Nations.Add(c.Id);
        game.ChangeRelation(chair, 1 - chair, 50, 0);
        game.ChangeRelation(chair, c.Id, 50, 0);
        c.Computer = false;
        var pact = game.ProposeTreaty(chair, c.Id, TreatyKind.NonAggression, 36).Offer!;
        if (game.AnswerTreaty(c.Id, pact.Id, true) is not null) throw new InvalidOperationException("Test pact failed.");
        var capital = game.State.Buildings.Values.First(s => s.Nation == c.Id);
        var seat = game.Remember(capital);
        var before = game.Borders.Signed(chair, delegateNation.Capital);
        delegateNation.Research.Completed.UnionWith(rules.Technologies.Keys);
        game.Borders.Update();
        if (game.Borders.Signed(chair, delegateNation.Capital) <= before)
            throw new InvalidOperationException("Surveying did not improve the recorded influence.");
        game.PlanSession(league);
        delegateNation.Intel.Structures[seat.Id] = seat with { SeenDay = game.Day - rules.Conflict.IntelligenceDays - 1 };
        game.PlanSession(league);
        if (league.Motions.Count != 0)
            throw new InvalidOperationException("A completed curriculum or a hidden or stale capital produced a motion.");
        delegateNation.Intel.Structures[seat.Id] = seat;
        var rival = game.FoundOrganisation(1, OrganisationKind.RegionalLeague)!;
        rival.Members.UnionWith([0, c.Id]);
        game.PlanSession(league);
        if (league.Motions.Count > 0) throw new InvalidOperationException("A redundant league invitation was issued.");
        rival.Dissolved = true;
        game.PlanSession(league);
        game.PlanSession(league);
        var invitation = league.Motions.Values.Single();
        if (invitation.Proposal != OrganisationProposal.Admit || invitation.Target != c.Id)
            throw new InvalidOperationException("A trusted neighbouring signatory was not nominated.");
        league.NextSession = game.Day;
        var copy = Load(rules, game.Save());
        foreach (var run in new[] { game, copy })
        {
            var body = run.State.Organisations[league.Id];
            run.ReviewOrganisations();
            if (!run.HasOpenInvitation(c.Id, body) || body.Members.Contains(c.Id) ||
                !run.AcceptOrganisationInvitation(c.Id, body.Id) || body.Members.Count != 3)
                throw new InvalidOperationException("League admission needs a vote and the recipient's consent.");
        }
        if (game.Save() != copy.Save()) throw new InvalidOperationException("League membership changed after reload.");
        var defence = New(rules, 42, world: new WorldSettings(Diplomacy: true), allComputer: true);
        var council = defence.FoundOrganisation(0, OrganisationKind.RegionalLeague)!;
        council.Members.Add(1);
        int sponsor = (defence.Day / 6 + council.Id) % 2;
        int ally = 1 - sponsor;
        defence.ChangeRelation(sponsor, ally, 60, 0);
        defence.State.Nations[sponsor].Strategy = new StrategicPlan(StrategicGoal.Deterrence, 1, 10, 1, ally, "", "", 2, 10);
        defence.PlanSession(council);
        var vote = council.Motions.Values.Single();
        if (vote.Proposal != OrganisationProposal.Defence) throw new InvalidOperationException("Deterrence did not favour mutual protection.");
        council.NextSession = defence.Day;
        defence.ReviewOrganisations();
        var offer = defence.State.DiplomaticOffers.Values.Single();
        if (!vote.Passed || offer.Kind != TreatyKind.DefensiveAlliance || offer.Status != OfferState.Pending ||
            defence.LiveTreaties(sponsor, ally, offer.Kind).Any() || defence.AnswerTreaty(ally, offer.Id, false) is not null)
            throw new InvalidOperationException("A league imposed a defence treaty without consent.");
        Console.WriteLine("Survey influence, dated contacts, league expansion, defence, consent and reload passed.");
    }

    private static void VerifyResearchFactors(Balance rules, bool local)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: local));
        var known = sim.State.Nations[0].Research.Completed;
        known.Add("crop-selection");
        sim._inTick = true;
        float crops = sim.ResearchFactor(0, NationEffect.Food);
        if (crops <= 1 || sim.ResearchFactor(1, NationEffect.Food) != 1 ||
            sim.ResearchFactor(0, NationEffect.Storage) != 1)
            throw new InvalidOperationException("An effect leaked across technologies or borders.");
        known.Add("crop-rotation");
        if (sim.ResearchFactor(0, NationEffect.Food) <= crops)
            throw new InvalidOperationException("New technology must apply in the same tick.");
        sim.Advance();
        if (sim._inTick || sim._researchFactors.Count != 0)
            throw new InvalidOperationException("Research values persisted across a simulation step.");
        known.Clear();
        known.Add("warehouse-inventory");
        if (sim.ResearchFactor(0, NationEffect.Food) != 1 || sim.ResearchFactor(0, NationEffect.Storage) <= 1)
            throw new InvalidOperationException("Commands must use current research.");
    }

    private static void VerifyCivicPlanning(Balance rules, bool local)
    {
        var game = New(rules, 42, world: new WorldSettings(LocalStores: local, Diplomacy: true), allComputer: true);
        var nation = game.State.Nations[0];
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var kinds = new[] { BuildingKind.CharcoalKiln, BuildingKind.Foundry, BuildingKind.Toolworks, BuildingKind.TextileMill };
        for (int i = 0; i < kinds.Length; i++)
        {
            var plant = game.AddBuilding(0, kinds[i], hall.Position + Point.Polar(i * 1.57f, 17), 1);
            plant.Factory = new FactoryOperation { Batches = i < 3 ? 1 : 0 };
        }
        for (int i = game.Population(0); i < 24; i++)
            game.AddCitizen(0, hall.Position + Point.Polar(i * 2.4f, 10), 25);
        game.RefreshAssignments();
        game.RefreshPeople();
        var people = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        var sites = game.State.Buildings.Values.Where(b => b.Nation == 0).ToArray();
        nation.Research.Completed.UnionWith(rules.Technologies.Keys);
        nation.Stock[(int)Resource.Iron] = 40;
        nation.Stock[(int)Resource.Food] = 300;
        nation.Stock[(int)Resource.Gold] = 300;
        var plan = game.ReviewStrategicPlan(nation, sites, people.Length);
        if (plan.Goal != StrategicGoal.Industrialisation)
            throw new InvalidOperationException("An unproductive workshop counted as established industry.");
        nation.Strategy = plan with { ReviewDay = game.Day };
        sites.Single(b => b.Kind == BuildingKind.TextileMill).Factory!.Batches++;
        plan = game.ReviewStrategicPlan(nation, sites, people.Length);
        if (plan.Goal != StrategicGoal.CivicDevelopment)
            throw new InvalidOperationException($"Completed industry stalled development. {plan.Goal}, {game.ImprovementProblem(0, hall, ImprovementKind.Upgrade)}");
        void TryBuild() => game.MaintainLocalWorks(nation, sites, people, plan);
        nation.Stock[(int)Resource.Gold] = 40;
        TryBuild();
        nation.Stock[(int)Resource.Gold] = 300;
        nation.Stock[(int)Resource.Food] = 80;
        TryBuild();
        nation.Stock[(int)Resource.Food] = 300;
        foreach (var p in people) p.WorkOrder = WorkerOrder.Hold;
        TryBuild();
        if (hall.Improvement is not null) throw new InvalidOperationException("Ignored payroll, food or worker reservations.");
        people[0].WorkOrder = WorkerOrder.Automatic;
        float price = game.LevelOf(hall, 1)!.Gold;
        TryBuild();
        if (hall.Improvement?.Kind != ImprovementKind.Upgrade || nation.Amount(Resource.Gold) != 300 - price ||
            people[0].WorkOrder != WorkerOrder.Build || people[0].Workplace != hall.Id ||
            people.Skip(1).Any(p => p.WorkOrder != WorkerOrder.Hold))
            throw new InvalidOperationException("An affordable town improvement did not use the available builder.");
        var restored = Load(rules, game.Save());
        if (restored.State.Nations[0].Strategy != plan || restored.State.Buildings[hall.Id].Improvement?.Kind != ImprovementKind.Upgrade ||
            restored.State.Citizens[people[0].Id].Workplace != hall.Id)
            throw new InvalidOperationException("The construction order did not survive a reload.");
        var builder = restored.State.Citizens[people[0].Id];
        var project = restored.State.Buildings[hall.Id];
        restored.WorkOnImprovement(builder, project, project.Improvement!, project.Improvement!.Seconds * 2);
        if (builder.WorkOrder != WorkerOrder.Automatic || builder.Workplace != 0 || builder.AutomaticRepair)
            throw new InvalidOperationException("An automatic upgrade left its builder on hold.");
        var legacy = people[1];
        legacy.LastTrade = "Builder";
        legacy.WorkOrder = WorkerOrder.Hold;
        legacy.Activity = Activity.Idle;
        legacy.Destination = legacy.Position = game.WorkPosition(hall, legacy);
        game.WorkOnImprovement(people[0], hall, hall.Improvement!, hall.Improvement!.Seconds * 2);
        nation.Computer = false;
        game.RecoverCivicCrew(nation, sites, people);
        if (legacy.WorkOrder != WorkerOrder.Hold) throw new InvalidOperationException("Replaced a player order.");
        nation.Computer = true;
        game.RecoverCivicCrew(nation, sites, people);
        if (legacy.WorkOrder != WorkerOrder.Automatic || people.Skip(2).Any(p => p.WorkOrder != WorkerOrder.Hold))
            throw new InvalidOperationException("Failed to distinguish the old municipal crew from other holds.");

        // A finished project released the entire team before some workers
        // arrived. Occupation alone cannot identify these helpers.
        var waiting = people.Skip(2).Take(9).ToArray();
        foreach (var person in waiting)
        {
            person.WorkOrder = WorkerOrder.Build;
            person.Workplace = hall.Id;
            person.Destination = game.WorkPosition(hall, person);
            person.Position = hall.Position + new Point(12, 0);
            person.RestedDay = 1;
            ClearJob(person);
        }
        waiting[1].WorkPoint = waiting[1].Destination;
        waiting[2].Reserved = true;
        waiting[3].PendingTasks = [new WorkerTask(hall.Position)];
        waiting[4].IslandCamp = hall.Id;
        waiting[5].Destination += new Point(.1f, 0);
        waiting[6].Court = new(1, hall.Id, false);
        waiting[7].RestedDay = 2;
        waiting[8].NextAction = 5;
        game.State.Tick = (long)rules.TickRate * (int)rules.SecondsPerDay * CampaignDate.DaysPerYear;
        nation.Computer = false;
        game.RecoverCivicCrew(nation, sites, people);
        if (waiting.Any(p => p.WorkOrder != WorkerOrder.Hold))
            throw new InvalidOperationException("Reclaimed an idle player-controlled worker.");
        nation.Computer = true;
        game.RecoverCivicCrew(nation, sites, people);
        if (waiting[0].WorkOrder != WorkerOrder.Automatic || waiting.Skip(1).Any(p => p.WorkOrder != WorkerOrder.Hold))
            throw new InvalidOperationException("Recovery must be specific to abandoned municipal assignments.");

        // The next project already has a full crew. A builder left at
        // the hall can take one slot without purchasing another upgrade.
        var helper = waiting[0];
        helper.WorkOrder = WorkerOrder.Hold;
        helper.LastTrade = "Builder";
        helper.Position = helper.Destination;
        int capacity = rules.Buildings[hall.Kind].Builders;
        var team = people.Skip(12).Take(capacity).ToArray();
        hall.Improvement = new BuildingImprovement { Kind = ImprovementKind.Upgrade, Seconds = 16 };
        if (game.OrderConstruction(nation.Id, team.Select(p => p.Id), hall.Id) != capacity)
            throw new InvalidOperationException("Expected a full crew at the second project.");
        foreach (var worker in team)
        {
            worker.RestedDay = 1;
            worker.PendingTasks = [new WorkerTask(hall.Position)];
        }
        var funds = nation.Stock.ToArray();
        game.RecoverCivicCrew(nation, sites, people);
        if (helper.WorkOrder != WorkerOrder.Hold) throw new InvalidOperationException("Replaced a queued order.");
        var relief = team[^1];
        relief.PendingTasks = null;
        relief.Cargo = 1;
        game.RecoverCivicCrew(nation, sites, people);
        if (helper.WorkOrder != WorkerOrder.Hold) throw new InvalidOperationException("Released a loaded worker.");
        relief.Cargo = 0;
        game.RecoverCivicCrew(nation, sites, people);
        if (game.Builders(hall) != capacity || helper.Workplace != hall.Id || !helper.AutomaticRepair ||
            relief.WorkOrder != WorkerOrder.Automatic || relief.Workplace != 0 || !funds.SequenceEqual(nation.Stock) ||
            hall.Improvement.Progress != 0)
            throw new InvalidOperationException("A relief shift must preserve the crew limit, payment and project progress.");
        game.Move(helper, game.Step);
        game.BuildAt(helper, hall, 1);
        if (hall.Improvement.Progress <= 0 || !funds.SequenceEqual(nation.Stock))
            throw new InvalidOperationException("A builder at the hall failed to work on the paid project.");
    }
}
