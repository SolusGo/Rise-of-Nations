namespace Sovereign.Core;

public sealed partial class Simulation
{
    private IEnumerable<byte> DevelopNations()
    {
        var peopleByNation = MovementRoster().Where(c => c.Health > 0).ToLookup(c => c.Nation);
        var sitesByNation = State.Buildings.Values.Where(b => b.Health > 0).ToLookup(b => b.Nation);
        foreach (var nation in State.Nations)
        {
            if (SliceDue) yield return 0;
            using var nationTime = ProfileTicks?.Track($"Nation {nation.Id}");
            var people = peopleByNation[nation.Id].Where(c => c.Health > 0).ToArray();
            if (people.Length == 0)
                continue;
            var buildings = sitesByNation[nation.Id].Where(b => b.Health > 0 && b.Nation == nation.Id).ToArray();
            System.Diagnostics.Debug.Assert(buildings.SequenceEqual(State.Buildings.Values.Where(b => b.Nation == nation.Id && b.Health > 0)));
            if (!nation.Computer && nation.Administration.Paused) continue;
            if (!nation.Computer)
            {
                ReviewRepairs(nation, buildings);
                ReviewMandates(nation, people.Length);
                if (nation.Administration.Recruit) ReviewEnlistment(nation, buildings);
            }
            long mark = ProfileTicks is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
            var inventory = new Dictionary<BuildingKind, int>();
            foreach (var building in buildings)
                inventory[building.Kind] = inventory.GetValueOrDefault(building.Kind) + 1;
            int Count(BuildingKind kind) => inventory.GetValueOrDefault(kind);
            bool housingDue = _beds[nation.Id] <= people.Length + 2 && !buildings.Any(b => !b.Complete && b.Kind == BuildingKind.House);
            // Before cultivation, new housing can outgrow the whole
            // foraging reserve. Check the extra beds before expanding. Never
            // delay shelter for people who are already homeless.
            if (housingDue && nation.Computer && HasFood && HasLocalInventories && nation.Knowledge is { Age: <= 2 } &&
                _beds[nation.Id]>=people.Length && !nation.Research.Completed.Contains("cultivation"))
            {
                int future=_beds[nation.Id]+Rules.Buildings[BuildingKind.House].Housing;
                housingDue=FoodDays(nation.Id,future)>=12;
            }
            if (nation.ConstructionAutomation && !nation.Computer)
                PlanDistrictHousing(nation);
            else if (nation.ConstructionAutomation && housingDue && people.Count(c => c.Adult && c.Unit is null && !c.Reserved) >= 3)
                Plan(nation, BuildingKind.House, nation.HousingArea?.Center ?? nation.Capital, true);
            if (ProfileTicks is not null) mark = ProfileTicks.Decision(nation.Computer ? "Housing" : "Player housing", mark);
            if (!nation.Computer) continue;
            if (SliceDue)
            {
                yield return 0;
                if (ProfileTicks != null) mark = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            ReviewServicePay(nation, people);
            OpenServiceLane(nation, buildings, people);
            if (ProfileTicks is not null) mark = ProfileTicks.Decision("Service", mark);
            var strategy = ReviewStrategicPlan(nation, buildings, people.Length);
            if (ProfileTicks is not null) mark = ProfileTicks.Decision("Goals", mark);
            if (nation.Expedition is not null) ReviewExpedition(nation, buildings, people);
            if (nation.Raid is { } raid) ReviewRaid(nation, raid, people.Length);
            MaintainLocalWorks(nation, buildings, people, strategy);
            if (ProfileTicks is not null) mark = ProfileTicks.Decision("Works", mark);
            PlanResearch(nation, people, strategy);
            if (strategy.Goal is not (StrategicGoal.Survival or StrategicGoal.Rebuilding))
            {
                PlanIndustrialFreight(nation, buildings, people);
                PlanNavalActivity(nation, buildings, people.Length);
            }

            if (ProfileTicks is not null) mark = ProfileTicks.Decision("Research and logistics", mark);
            if (SliceDue)
            {
                yield return 0;
                if (ProfileTicks != null) mark = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            var focusPolicy = Policy(nation.Id).Government.Focus;
            var priority = new List<BuildingKind>();
            bool foodPressure = FoodPressure(nation, people.Length);
            bool relief = foodPressure && (people.Length >= 45 || HasLocalInventories && people.Length >= 8 &&
                nation.MealCoverage < .97f) && FoodDays(nation.Id, people.Length) < 4;
            if (relief) ReviewFoodReserve(nation, people, buildings);
            if (relief || people.Any(person => person.HarvestShiftEnds > 0))
                ReviewHarvestShifts(nation, buildings, people, relief);
            if (relief && !buildings.Any(site => !site.Complete && site.Kind is BuildingKind.Farm or
                BuildingKind.Farmhouse or BuildingKind.Windmill) && buildings.Count(site => !site.Complete) < 3 &&
                people.Count(worker => CanOrder(worker, nation.Id) && worker.WorkOrder == WorkerOrder.Automatic &&
                    worker.Workplace == 0 && worker.Cargo <= .001f && worker.Migration is null) >= 4 &&
                PlanFoodRecovery(nation, buildings, people.Length))
            {
                if (ProfileTicks is not null) mark = ProfileTicks.Decision("Priorities", mark);
                DirectTroops(nation, buildings, people);
                ProfileTicks?.Decision("Forces", mark);
                continue;
            }
            bool expandFood = foodPressure && people.Length >= 12;
            Building? remote = expandFood ? RemoteFoodPlot(buildings) : null;
            bool wagePressure = people.Length >= 12 && nation.Amount(Resource.Gold) < people.Length * Rules.DailyWage * 3;
            if (strategy.Goal == StrategicGoal.Rebuilding && Count(BuildingKind.TownHall) == 0 &&
                nation.SeatLostDay == 0 && !buildings.Any(b => !b.Complete && b.Kind == BuildingKind.CivicOffice))
                priority.Add(BuildingKind.TownHall);
            if (Count(BuildingKind.Farm) > 0 && Count(BuildingKind.LumberCamp) == 0 && nation.MealCoverage >= .97f)
                priority.Add(BuildingKind.LumberCamp);
            if (remote is not null && !buildings.Any(site => !site.Complete && site.Kind == BuildingKind.Farmhouse))
                priority.Add(BuildingKind.Farmhouse);
            if (Count(BuildingKind.Farm) < Math.Clamp((people.Length + 14) / 15 + (expandFood ? 2 : 0), 2, 24) &&
                (Count(BuildingKind.Farm) == 0 || expandFood || nation.Amount(Resource.Food) < people.Length * 12))
                priority.Add(BuildingKind.Farm);
            if (Count(BuildingKind.Farm) > 0 && Count(BuildingKind.Farmhouse) == 0 && !priority.Contains(BuildingKind.Farmhouse))
                priority.Add(BuildingKind.Farmhouse);
            // An empty treasury triggers Survival even with full granaries.
            // Keep food and lumber first, then allow a gold-free defence.
            bool survival = strategy.Goal == StrategicGoal.Survival;
            bool needBarracks = Count(BuildingKind.Barracks) == 0 && Day >= (focusPolicy == AiFocus.Military ? 3 : 4) &&
                (!survival || !HasAges && !foodPressure);
            if (survival && needBarracks) priority.Add(BuildingKind.Barracks);
            if (wagePressure && Count(BuildingKind.Marketplace) < Math.Clamp((people.Length + 39) / 40, 1, 6))
                priority.Add(BuildingKind.Marketplace);
            if (!priority.Contains(BuildingKind.LumberCamp) &&
                (Count(BuildingKind.LumberCamp) == 0 || Count(BuildingKind.LumberCamp) < 2 && nation.Amount(Resource.Wood) < 45))
                priority.Add(BuildingKind.LumberCamp);
            if (!priority.Contains(BuildingKind.Marketplace) && Count(BuildingKind.Marketplace) < (Day < 15 && strategy.Goal != StrategicGoal.Trade ? 1 : 2))
                priority.Add(BuildingKind.Marketplace);
            if (!survival && needBarracks && focusPolicy == AiFocus.Military)
                priority.Add(BuildingKind.Barracks);
            if (focusPolicy == AiFocus.Commerce && Count(BuildingKind.Warehouse) == 0 && Day >= 6)
                priority.Add(BuildingKind.Warehouse);
            if (focusPolicy == AiFocus.Frontier && Count(BuildingKind.Watchtower) == 0 && Day >= 6)
                priority.Add(BuildingKind.Watchtower);
            if (Count(BuildingKind.Quarry) == 0)
                priority.Add(BuildingKind.Quarry);
            if (!survival && needBarracks && focusPolicy != AiFocus.Military)
                priority.Add(BuildingKind.Barracks);
            if (Count(BuildingKind.IronMine) == 0 && Day >= 6)
                priority.Add(BuildingKind.IronMine);
            if (!survival && !foodPressure && !wagePressure && !housingDue && (Day+nation.Id)%6==0 &&
                SeatFacilities.All.TryGetValue(nation.Seat.Number,out var institution) && Count(institution.Host)==0 &&
                !priority.Contains(institution.Host) && HostGoal(institution.Host)==strategy.Goal &&
                CivicSurplus(nation) && CanDevelopHost(nation,institution.Host))
                priority.Add(institution.Host);
            if (!priority.Contains(BuildingKind.Warehouse) && Count(BuildingKind.Warehouse) == 0 && Day >= 10)
                priority.Add(BuildingKind.Warehouse);
            if (!priority.Contains(BuildingKind.Watchtower) && Day >= 7 && Count(BuildingKind.Watchtower) < Math.Min(3, 1 + Day / 14))
                priority.Add(BuildingKind.Watchtower);
            if (Day >= 16 && nation.SeatLostDay == 0 && Count(BuildingKind.CivicOffice) == 0 && people.Length >= 18 && nation.Amount(Resource.Gold) >= 55)
                priority.Add(BuildingKind.CivicOffice);
            if (Count(BuildingKind.School) == 0 && nation.Research.Completed.Count > 0 && people.Length >= 27)
                priority.Add(BuildingKind.School);
            if (Day >= 35 && people.Length >= 22 && FoodDays(nation.Id, people.Length) >= 5)
            {
                foreach (var kind in new[] { BuildingKind.CharcoalKiln, BuildingKind.Foundry, BuildingKind.Toolworks, BuildingKind.TextileMill })
                    if (Count(kind) == 0 && Rules.Buildings[kind].Technology is string key && nation.Research.Completed.Contains(key))
                        priority.Add(kind);
                if (!foodPressure && people.Length >= 48 && Count(BuildingKind.PowerStation) == 0 &&
                    nation.Research.Completed.Contains("electricity") && nation.Amount(Resource.Fuel) >= 18 &&
                    nation.Amount(Resource.Gold) >= 95 && nation.CanAfford(Rules.Buildings[BuildingKind.PowerStation].Cost) &&
                    buildings.Count(b => b.Factory is { LastWorkedDay: > 0 } op && Day - op.LastWorkedDay <= 5) >= 2)
                    priority.Add(BuildingKind.PowerStation);
                if (HasLocalInventories && !foodPressure && Count(BuildingKind.FreightStation) == 0 &&
                    nation.Research.Completed.Contains("rail-engineering") && nation.Amount(Resource.Gold) >= 60 &&
                    nation.CanAfford(Rules.Buildings[BuildingKind.FreightStation].Cost) &&
                    State.Treaties.Values.Any(treaty => IsSupplyTreaty(treaty.Kind) && treaty.Ended is null &&
                        treaty.Expires > Day + 5 && (treaty.Proposer == nation.Id || treaty.Receiver == nation.Id)))
                    priority.Add(BuildingKind.FreightStation);
                if (Count(BuildingKind.University) == 0 && people.Length >= 38 && nation.Research.Completed.Count >= 5)
                    priority.Add(BuildingKind.University);
                if (State.World.Victory == VictoryMode.Scientific && Count(BuildingKind.ResearchInstitute) == 0 &&
                    nation.Research.Completed.Contains("steam-engines")) priority.Add(BuildingKind.ResearchInstitute);
            }

            if (ProfileTicks is not null) mark = ProfileTicks.Decision("Priorities", mark);
            if (survival)
            {
                bool needStone = needBarracks &&
                    nation.Amount(Resource.Stone) < Rules.Buildings[BuildingKind.Barracks].Cost.GetValueOrDefault(Resource.Stone);
                priority.RemoveAll(kind => kind is not (BuildingKind.Farm or BuildingKind.Farmhouse or BuildingKind.Marketplace
                    or BuildingKind.LumberCamp or BuildingKind.Barracks) && !(needStone && kind == BuildingKind.Quarry));
            }
            if (HasAges) AgePriorities(nation, buildings, people.Length, priority);
            else if (FoundingTrade(nation,people.Length,foodPressure) && Count(BuildingKind.Marketplace)==0 &&
                buildings.Any(site=>site.Complete && site.Health>0 && FoodWork(site)))
            {
                priority.Remove(BuildingKind.Marketplace);
                priority.Insert(0,BuildingKind.Marketplace);
            }
            bool expandMarket = wagePressure && FullMarketNeedsRelief(nation, buildings, people.Length);
            if (expandMarket)
            {
                priority.Remove(BuildingKind.Marketplace);
                priority.Insert(0, BuildingKind.Marketplace);
            }
            var depletedCamp = !survival && !foodPressure && Count(BuildingKind.TreeFarm) == 0
                ? buildings.FirstOrDefault(b => b.Complete && b.Kind == BuildingKind.LumberCamp &&
                    TimberIn(b.Position, LoggingRange).Loads < 88) : null;
            if (depletedCamp != null) priority.Insert(0, BuildingKind.TreeFarm);
            bool ordinaryPlan = buildings.Count(b => !b.Complete && b.Kind != BuildingKind.House) < 2 ||
                survival && !buildings.Any(b => !b.Complete && b.Kind is BuildingKind.Farm or BuildingKind.Farmhouse);
            if (ordinaryPlan || expandMarket)
                foreach (var kind in priority)
                {
                    // Several failed site searches can coincide with dawn.
                    // Resume at the next design without restarting the search.
                    if (SliceDue)
                    {
                        long paused = ProfileTicks == null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
                        yield return 0;
                        if (paused != 0) mark += System.Diagnostics.Stopwatch.GetTimestamp() - paused;
                    }
                    bool payday = kind == BuildingKind.Marketplace && wagePressure &&
                        (Count(kind) > 0 || HasAges && !foodPressure && NeedsMarketIncome(nation)) &&
                        !buildings.Any(b => b.Kind == kind && !b.Complete) && (buildings.Count(b => !b.Complete) == 2 ||
                            expandMarket && nation.Knowledge is {Age:>6} && buildings.Count(b => !b.Complete) == 3) &&
                        people.Count(p => CanOrder(p, nation.Id) && p.WorkOrder == WorkerOrder.Automatic && p.Workplace == 0 &&
                            p.Cargo == 0 && p.Migration is null && p.StrikeUntilDay <= Day) >= Rules.Buildings[kind].Builders + 4;
                    if (!ordinaryPlan && !payday) continue;
                    if (survival && kind is not (BuildingKind.Farm or BuildingKind.Farmhouse or BuildingKind.GatheringCamp) && !payday && buildings.Count(b => !b.Complete) >= 2)
                        continue;
                    Point focus = kind switch
                    {
                        BuildingKind.TreeFarm when depletedCamp != null => depletedCamp.Position,
                        BuildingKind.Watchtower => Point.Lerp(nation.Capital, new Point(0, 0), 0.35f + 0.12f * Count(kind)),
                        BuildingKind.Farmhouse when remote is not null => remote.Position,
                        BuildingKind.PowerStation => buildings.Where(b => b.Factory is { LastWorkedDay: > 0 })
                            .OrderByDescending(b => b.Factory!.LastWorkedDay).ThenBy(b => b.Id).FirstOrDefault()?.Position ?? nation.Capital,
                        _ => nation.Capital
                    };
                    if (Plan(nation, kind, focus))
                        break;
                    if (wagePressure && kind == BuildingKind.Marketplace &&
                        (Count(kind) >= 1 || HasAges && !foodPressure && NeedsMarketIncome(nation)) &&
                        PlanOutlyingMarket(nation, buildings)) break;
                }
            if (ProfileTicks is not null) mark = ProfileTicks.Decision("Construction", mark);
            if (SliceDue)
            {
                yield return 0;
                if (ProfileTicks != null) mark = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            DirectTroops(nation, buildings, people);
            if (ProfileTicks is not null) mark = ProfileTicks.Decision("Forces", mark);
            if (Day % 3 == nation.Id % 3) PlanMonument(nation, buildings, people.Length, strategy);
            if (ProfileTicks is not null) mark = ProfileTicks.Decision("Monuments", mark);
            if (Day % 12 == nation.Id % 12 && Tick % (long)(Rules.TickRate * Rules.SecondsPerDay) < 4 * Rules.TickRate &&
                !foodPressure && !wagePressure && !State.Buildings.Values.Any(b => b.Nation == nation.Id && !b.Complete))
                ReviewStreets(nation, buildings, people, strategy);
            ProfileTicks?.Decision("Streets", mark);
        }
    }

    private bool CivicInvestment(Nation nation, Building hall, int population)
    {
        if (!nation.Computer || hall.Kind != BuildingKind.TownHall || !hall.Complete ||
            hall.Health < MaxStructureHealth(hall) * .9f || LevelOf(hall, 1) is not { } next ||
            Beds(nation.Id) > population + 4 || FoodDays(nation.Id, population) < 8 || nation.MealCoverage < .99f ||
            nation.Amount(Resource.Gold) < next.Gold + 35 + 3 * population * Rules.DailyWage ||
            nation.Amount(Resource.Wood) < next.Wood + 35 || nation.Amount(Resource.Stone) < next.Stone + 18)
            return false;
        return ImprovementProblem(nation.Id, hall, ImprovementKind.Upgrade) is null;
    }

    private void RecoverCivicCrew(Nation nation, Building[] buildings, Citizen[] people)
    {
        // Older projects put the whole crew on Hold, including helpers
        // who were still walking and never recorded a shift as a builder.
        // ClearJob erased their path and timer but left the exact service
        // destination. Directed walks also set WorkPoint and must stay put.
        if (nation.Computer)
            foreach (var person in people.Where(p => p.WorkOrder == WorkerOrder.Hold && p.Activity == Activity.Idle &&
                p.WorkPoint == default && p.Workplace == 0 && p.Unit is null && p.Cargo == 0 && !p.Moving && !p.Reserved &&
                p.Supply is null && p.Resupply is null && p.Freight is null && p.GatherTarget is null &&
                p.Embarked == 0 && p.Migration is null && p.Court is null && p.IslandCamp == 0 && p.AgentMission == 0 &&
                p.PendingTasks is not { Count: > 0 } && nation.Expedition?.Settlers.Contains(p.Id) != true))
            {
                bool arrived = person.LastTrade == "Builder" && person.Position.DistanceTo(person.Destination) < .85f;
                bool abandoned = person.NextAction == 0 && person.Path.Count == 0 && person.RestedDay > 0 &&
                    Day - person.RestedDay >= CampaignDate.DaysPerYear;
                if (!arrived && !abandoned) continue;
                var hall = buildings.FirstOrDefault(b => b.Kind == BuildingKind.TownHall && b.Complete &&
                    person.Destination.DistanceTo(WorkPosition(b, person)) < .01f);
                if (hall is null) continue;
                if (hall.Improvement is null) person.WorkOrder = WorkerOrder.Automatic;
                else if (arrived && abandoned && hall.Improvement.Progress == 0 &&
                    person.StrikeUntilDay <= Day && CanOrder(person, nation.Id))
                    RelieveCivicBuilder(hall, person, people);
            }
    }

    // A paid upgrade may have a full crew still walking to the hall.
    // Offer the waiting builder a real slot. Only release a distant,
    // overdue traveller who has no materials or follow-up orders.
    private void RelieveCivicBuilder(Building hall, Citizen helper, Citizen[] people)
    {
        Point slot = WorkPosition(hall, helper);
        if (helper.Position.DistanceTo(slot) > .7f || TravelRoute(helper.Position, slot, hall.Nation).Count == 0) return;
        if (Builders(hall) >= Rules.Buildings[hall.Kind].Builders)
        {
            var relief = people.Where(p => p.Workplace == hall.Id && p.WorkOrder == WorkerOrder.Build &&
                    p.Activity == Activity.GoingToWork && p.RestedDay > 0 && Day - p.RestedDay >= CampaignDate.DaysPerYear &&
                    p.Cargo == 0 && p.Supply is null && p.PendingTasks is not { Count: > 0 } && CanOrder(p, hall.Nation) &&
                    p.Position.DistanceTo(WorkPosition(hall, p)) > 3)
                .OrderBy(p => p.RestedDay).ThenBy(p => p.Id).FirstOrDefault();
            if (relief is null) return;
            ReleaseWorkers(hall.Nation, [relief.Id]);
        }
        if (OrderConstruction(hall.Nation, [helper.Id], hall.Id) == 1)
            helper.AutomaticRepair = true;
    }

    private void MaintainLocalWorks(Nation nation, Building[] buildings, Citizen[] people, StrategicPlan strategy)
    {
        // The four-second planning interval does not divide a 14-second day.
        bool review = Day % 6 == nation.Id % 6 && Tick % (long)(Rules.TickRate * Rules.SecondsPerDay) < 4 * Rules.TickRate;
        if (review) RecoverCivicCrew(nation, buildings, people);
        if (nation.Amount(Resource.Food) < people.Length * 3 || people.Length < 8)
            return;
        bool IdleBuilder(Citizen p) => CanOrder(p, nation.Id) && p.WorkOrder == WorkerOrder.Automatic &&
            p.Cargo == 0 && p.Workplace == 0 && !p.Moving && p.Migration is null && p.Supply is null &&
            p.StrikeUntilDay <= Day && p.PendingTasks is not { Count: > 0 };
        bool FreeForHousing(Citizen p) => IdleBuilder(p) && p.Court is null && p.IslandCamp == 0 &&
            p.AgentMission == 0 && p.Freight is null && p.Resupply is null &&
            nation.Expedition?.Settlers.Contains(p.Id) != true;
        var crew = people.Where(IdleBuilder).Select(p => p.Id).Take(4).ToArray();
        if (crew.Length == 0) return;
        void AssignImprovementCrew(Building site)
        {
            OrderConstruction(nation.Id, crew, site.Id);
            foreach (int id in crew)
            {
                var builder = State.Citizens[id];
                if (builder.WorkOrder == WorkerOrder.Build && builder.Workplace == site.Id)
                    builder.AutomaticRepair = true;
            }
        }
        var active = buildings.FirstOrDefault(b => b.Improvement is not null);
        if (active is not null)
        {
            if (Builders(active) < Rules.Buildings[active.Kind].Builders)
            {
                if (active.Kind == BuildingKind.House)
                    crew = people.Where(FreeForHousing).OrderBy(p => p.Position.DistanceTo(active.Position))
                        .Take(4).Select(p => p.Id).ToArray();
                if (crew.Length > 0) AssignImprovementCrew(active);
            }
            return;
        }
        var repair = buildings.FirstOrDefault(site => site.Complete && site.Health < MaxStructureHealth(site) * .64f &&
            ImprovementProblem(nation.Id, site, ImprovementKind.Repair) is null);
        if (repair is not null)
        {
            StartImprovement(nation.Id, repair.Id, ImprovementKind.Repair);
            AssignImprovementCrew(repair);
            return;
        }
        if (buildings.Any(b => !b.Complete)) return;
        if (review && strategy.Goal is StrategicGoal.FrontierSettlement or StrategicGoal.Trade &&
            CommuterProject(nation, buildings, people) is { } home)
        {
            crew = people.Where(FreeForHousing)
                .OrderBy(p => p.Position.DistanceTo(home.Position)).ThenBy(p => p.Id)
                .Where(p => TravelRoute(p.Position, WorkPosition(home, p), nation.Id).Count != 0)
                .Take(Rules.Buildings[home.Kind].Builders).Select(p => p.Id).ToArray();
            if (crew.Length > 0 && StartImprovement(nation.Id, home.Id, ImprovementKind.Upgrade) is null)
                AssignImprovementCrew(home);
            return;
        }
        if (strategy.Goal != StrategicGoal.CivicDevelopment ||
            buildings.FirstOrDefault(b => b.Kind == BuildingKind.TownHall) is not { } hall ||
            !CivicInvestment(nation, hall, people.Length)) return;
        // Check the same work position the normal builder order will use
        // before committing any of the town's resources.
        if (!crew.Any(id => State.Citizens.TryGetValue(id, out var p) &&
                TravelRoute(p.Position, WorkPosition(hall, p), nation.Id).Count > 0)) return;
        if (StartImprovement(nation.Id, hall.Id, ImprovementKind.Upgrade) is null)
            AssignImprovementCrew(hall);
    }

    private bool Plan(Nation nation, BuildingKind kind, Point focus, bool autonomous = false, Point? serveHome = null)
    {
        // A food review may request a granary in a Timeless campaign.
        // Only the Ages catalogue contains that construction plan.
        if (!Rules.Buildings.TryGetValue(kind, out var rule) || !nation.CanAfford(rule.Cost) ||
            BuildLock(nation.Id, kind) != null || kind == BuildingKind.FreightStation && !HasLocalInventories ||
            rule.Technology is { } technology && !nation.Research.Completed.Contains(technology))
            return false;
        // In Ages, basic work sites need no deposit. A struggling settlement
        // should not send its founding crew to another shore for local stone.
        if (rule.Deposit is DepositKind kindOfDeposit)
        {
            var nearest = Terrain.Deposits.Where(d => d.Kind == kindOfDeposit).MinBy(d => d.Position.DistanceTo(focus)).Position;
            if (!(nation.Knowledge is {Age:<=6} && kind is (BuildingKind.LumberCamp or BuildingKind.Quarry) && (NeedsMarketIncome(nation)||EarlySupplyGap(nation))) ||
                nearest.DistanceTo(focus) <= 25 && SameShore(focus, nearest)) focus = nearest;
        }

        Point? best = null;
        float score = float.PositiveInfinity;
        float turn = RandomInt(nation.Id * 1823 + (int)Tick, 314) / 50f;
        var customers = kind != BuildingKind.PowerStation ? [] : ReviewSites(nation.Id).Where(b =>
            b.Nation == nation.Id && b.Health > 0 && b.Position.DistanceTo(focus) <= GridRadius + 33 &&
            (b.Factory is { LastWorkedDay: > 0 } op && Day - op.LastWorkedDay <= 5 ||
             HasFood && HasAges && b.Complete && Food.Workshops.TryGetValue(b.Id,out var kitchen) &&
                 kitchen.Batches>=10 && !kitchen.PowerOff && FoodPlan(nation.Id).Process ||
             HasAges && b.Complete && b.Kind is BuildingKind.VehiclePlant or BuildingKind.Spaceport or BuildingKind.RoboticsWorks or
                 BuildingKind.ComputingCentre or BuildingKind.Substation or BuildingKind.Hospital)).ToArray();
        var kitchens=kind==BuildingKind.PowerStation && HasFood && HasAges && FoodPlan(nation.Id).Process
            ? customers.Where(KitchenSite).ToArray() : [];
        bool checkMeals = kind == BuildingKind.House && nation.Computer && HasLocalInventories && HasFood &&
            !nation.Administration.Paused && FoodPlan(nation.Id) is { Automation: true, Distribute: true };
        Point? sharedGrid=null;
        float sharedScore=float.PositiveInfinity,sharedExposure=0,bestExposure=0;
        Building[] airSensitive = rule.Recipe is null && (kind != BuildingKind.House || !nation.Computer) ? [] :
            _sites.Around(focus, 60).Where(site => site.Health > 0 && site.Position.DistanceTo(focus) < 60 &&
                (rule.Recipe is null ? Rules.Buildings[site.Kind].Recipe is not null : Capacity(site) > 0) &&
                (site.Nation == nation.Id || VisibilityAt(nation.Id, site.Position) == Sight.Visible)).ToArray();
        // A full inner ring must not strand a nation without a school.
        int search = HasAges && kind == College(NeededTier(CurrentAge(nation.Id))) ? 270 : 90;
        for (int i = 0; i < search; i++)
        {
            var p = focus + Point.Polar(turn + i * 2.399963f, 1 + MathF.Sqrt(i) * 3.3f);
            if (kind == BuildingKind.House && nation.Computer && nation.HousingArea is HousingZone zone && !zone.Contains(p, rule.Radius))
                continue;
            // Only fields and power stations can earn a distance discount.
            // For all other sites, exposure is nonnegative and ties keep
            // the previous winner. Compare the actual rounded distance.
            float distance = p.DistanceTo(focus);
            if (distance >= score && kind is not (BuildingKind.Farm or BuildingKind.PowerStation)) continue;
            if (SiteProblem(nation.Id, kind, p, checkFunds: false, overseas: false, planning: true) is not null)
                continue;
            if (!nation.Computer && kind == BuildingKind.House && HousingTown(nation.Id, p)?.Center != focus)
                continue;
            float rank = distance - (kind == BuildingKind.Farm ? Terrain.Fertility(p) * 28 : 0);
            float exposure = 0;
            foreach (var nearby in airSensitive)
                exposure = Math.Max(exposure, ExposureAtDistance(p.DistanceTo(nearby.Position)));
            rank += 48 * exposure;
            if (kind == BuildingKind.PowerStation)
            {
                int served = customers.Count(b => p.DistanceTo(b.Position) <= GridRadius);
                if (served < 2 && !(HasAges && served == 1 && customers.Any(s=>s.Kind>BuildingKind.PowerStation&&p.DistanceTo(s.Position)<=GridRadius))) continue;
                rank -= 12 * Math.Min(served, GridCapacity);
                // Keep the factory and air-quality tests. If the best site
                // misses every active workshop, prefer a comparable shared grid.
                if(rank<sharedScore && kitchens.Any(b=>b.Position.DistanceTo(p)<=GridRadius))
                    (sharedGrid,sharedScore,sharedExposure)=(p,rank,exposure);
            }
            if (rank >= score)
                continue;
            if (checkMeals || serveHome != null)
            {
                var door = BuildingEntrance(new Building { Nation = nation.Id, Kind = kind, Position = p, Id = State.NextId });
                if (serveHome is Point home && !StoreReachable(nation.Id, home, door, LocalReach)) continue;
                if (checkMeals && !MealAccess(nation.Id, door, ReviewSites(nation.Id))) continue;
            }
            (score, best) = (rank, p);
            bestExposure=exposure;
        }
        if(best is Point chosen && sharedGrid!=null && sharedScore<=score+28 &&
            sharedExposure<=bestExposure+.05f && !kitchens.Any(b=>b.Position.DistanceTo(chosen)<=GridRadius))
            best=sharedGrid;
        return best is Point at && (nation.Computer || CanPayNearby(nation.Id, rule.Cost, at)) &&
            Place(nation.Id, kind, at, out _, autonomous);
    }

    private void DirectTroops(Nation nation, Building[] buildings, Citizen[] people)
    {
        var forces = people.Where(c => c.Unit is not null && c.Embarked == 0 && c.Field is not ({Captor:>=0} or {Routed:true}) &&
            (InWing(c)?.Delegate??Delegation.Manual)==Delegation.Manual &&
            nation.Raid?.Troops.Contains(c.Id) != true).ToArray();
        var doctrine = Rules.Doctrines.GetValueOrDefault(nation.Profile!.Doctrine) ??
            new DoctrineRule(.25f, .21f, 1, 1, .5f, 3, 3, .26f);
        var hall = buildings.FirstOrDefault(b => (b.Kind == BuildingKind.TownHall || b.Id == nation.SeatBuilding) && b.Complete);
        if (hall is null)
            return;
        var barracks = buildings.FirstOrDefault(b => b.Kind == BuildingKind.Barracks && b.Complete);
        int serving = people.Count(p => p.Unit is not null) + buildings.Sum(b => b.Queue.Count);
        var limits = barracks is null ? default : SustainableForce(nation, people, doctrine);
        if (barracks is not null && serving < Math.Max(limits.Regulars, limits.Levies) && barracks.Queue.Count < 2)
        {
            UnitKind preferred = PreferredRecruit(nation, barracks, forces, doctrine);
            float payroll = ServiceBudget(nation, people, buildings);
            bool TrySponsor(UnitKind kind) => nation.Amount(Resource.Gold) >= payroll +
                Rules.Units[kind].Cost.GetValueOrDefault(Resource.Gold) +
                2 * Rules.Units[kind].Upkeep * Policy(nation.Id).Factor(NationEffect.Upkeep) &&
                Recruit(nation.Id, barracks.Id, kind) is null;
            bool regular = serving < limits.Regulars && (nation.Amount(Resource.Gold) > 16 || forces.Length == 0) &&
                (TrySponsor(preferred) || preferred != UnitKind.Archer && TrySponsor(UnitKind.Archer));
            if (!regular && serving < limits.Levies)
            {
                bool raider = nation.Profile.Doctrine is MilitaryDoctrine.Raider or MilitaryDoctrine.Blitzkrieg;
                UnitKind choice = (serving % 4) switch
                {
                    1 => UnitKind.Slinger,
                    2 => UnitKind.Spearman,
                    3 => raider ? UnitKind.Militia : UnitKind.Clubman,
                    _ => raider ? UnitKind.Clubman : UnitKind.Militia
                };
                // Recruits already eat as civilians. Keep four days of meals
                // for the entire Timeless population after buying each kit.
                float reserveFood = people.Length * (HasAges ? 1.6f : Math.Max(1.6f, 4 * Rules.Meal));
                bool Levy(UnitKind role) =>
                    nation.Amount(Resource.Food) - Rules.Units[role].Cost[Resource.Food] >= reserveFood &&
                    Recruit(nation.Id, barracks.Id, role) is null;
                if (!Levy(choice) && choice != UnitKind.Militia) Levy(UnitKind.Militia);
            }
        }
        if (HasLocalInventories)
            forces = forces.Where(c => c.Objective is not { UntilDelivery: true } && !c.ReturningToSafety && !c.ManualMilitaryOrder && c.Orders.Count == 0 &&
                c.JoiningCompany == 0 && c.DeploymentRally is null && FieldDays(c) >= 1).ToArray();
        if (forces.Length == 0)
            return;
        int reserve = Math.Max(1, (int)MathF.Ceiling(forces.Length * doctrine.HomeReserve));
        var defenders = forces.OrderBy(c => nation.Operation?.Participants?.Contains(c.Id) == true)
            .ThenBy(c => c.Position.DistanceTo(hall.Position)).ThenBy(c => c.Id).Take(reserve).ToArray();
        var invader = FindEnemy(nation.Id, hall.Position, 49, true);
        if (invader is not null)
        {
            Command(nation.Id, defenders.Where(c => c.Order != Order.AttackMove ||
                c.OrderPoint.DistanceTo(invader.Position) > 8).Select(c => c.Id), Order.AttackMove, invader.Position, Formation.Line);
            return;
        }
        if (nation.Raid is not null) return;
        bool reviewed = StrategicOperation(nation, hall, people.Length, forces, defenders, doctrine);
        if (reviewed && HasReconnaissance && nation.Operation is null)
        {
            var scout = forces.FirstOrDefault(p => p.Unit == UnitKind.Scout && !p.Moving);
            if (scout is not null && ExploreFrom(nation.Id, scout.Position) is Point start)
                Command(nation.Id, [scout.Id], Order.Explore, start, Formation.Column);
        }
    }
}
