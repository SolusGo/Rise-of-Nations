namespace Sovereign.Core;

internal static class LevyChecks
{
    private static readonly UnitKind[] Roles =
        [UnitKind.Militia, UnitKind.Spearman, UnitKind.Slinger, UnitKind.Clubman];

    internal static void Run(Balance rules)
    {
        int population = rules.StartingCitizens;
        float food = rules.StartingStock[Resource.Food];
        float gold = rules.StartingStock[Resource.Gold];
        try
        {
            rules.StartingStock[Resource.Gold] = 0;
            foreach (bool ages in new[] { false, true })
            foreach (bool local in new[] { false, true })
                FoundingGuard(rules, ages, local);
            rules.StartingStock[Resource.Gold] = gold;

            rules.StartingCitizens = 16;
            rules.StartingStock[Resource.Food] = 400;
            foreach (bool ages in new[] { false, true })
            foreach (bool local in new[] { false, true })
                Exercise(rules, ages, local);
        }
        finally
        {
            rules.StartingStock[Resource.Gold] = gold;
            rules.StartingCitizens = population;
            rules.StartingStock[Resource.Food] = food;
        }
    }

    private static void FoundingGuard(Balance rules, bool ages, bool local)
    {
        void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException($"Founding guard (Ages {ages}, local {local}): {message}");
        }

        var game = Simulation.New(rules, 42, world: new WorldSettings(LocalStores: local,
            Ages: ages ? new AgesSettings() : null, Food: new FoodSettings()));
        foreach (var nation in game.State.Nations) nation.Computer = false;
        var owner = game.State.Nations[0];
        var cost = game.Rules.Buildings[BuildingKind.Barracks].Cost;
        Check(owner.Treasury == 0 && cost.Count == 2 && cost[Resource.Wood] == (ages ? 16 : 65)
            && cost[Resource.Stone] == (ages ? 5 : 31), "Unexpected barracks price or starting treasury.");
        float wood = owner.Amount(Resource.Wood), stone = owner.Amount(Resource.Stone);
        Check(game.Place(0, BuildingKind.Barracks, owner.Capital + new Point(-13, 0), out string issue), issue);
        var site = game.State.Buildings.Values.Last();
        // Pooled stores pay at placement. Local builders must deliver the entire
        // consignment before construction starts. Other jobs may spend stock meanwhile.
        if (!local)
            Check(wood - owner.Amount(Resource.Wood) == cost[Resource.Wood] &&
                  stone - owner.Amount(Resource.Stone) == cost[Resource.Stone], "Incorrect placement charges.");
        bool checkedDelivery = false;
        var crew = game.State.Citizens.Values.Where(c => game.CanOrder(c, 0)).Select(c => c.Id).ToArray();
        Check(game.OrderConstruction(0, crew, site.Id) > 0, "Could not assign builders.");
        for (int i = 0; i < 8 * rules.TickRate * rules.SecondsPerDay && !site.Complete; i++)
        {
            game.Advance();
            Check(owner.Treasury == 0, "Treasury changed while building the barracks.");
            if (local && !checkedDelivery && site.Progress > 0)
            {
                foreach (var (material, total) in cost)
                    Check(Math.Abs(game.ConstructionMaterials(site, material) - total * (1 - site.Progress)) < .002f,
                        $"Incorrect {material} delivery.");
                checkedDelivery = true;
            }
        }
        Check(site.Complete, "Barracks did not finish.");
        // Manual builders hold after completing their order. Release them so they
        // can staff the barracks and volunteer for service in a five-person town.
        game.ReleaseWorkers(0, crew.Where(id => game.State.Citizens[id].WorkOrder == WorkerOrder.Hold).ToArray());
        for (int i = 0; i < 2 * rules.TickRate * rules.SecondsPerDay && !game.OnDuty(site); i++)
            game.Advance();
        Check(game.OnDuty(site) && owner.Treasury == 0, "No trainer on duty with an empty treasury.");
        Check(!local || checkedDelivery, "No local delivery recorded.");

        var reason = game.Recruit(0, site.Id, UnitKind.Militia);
        Check(reason == null, $"Could not enlist militia. {reason}");
        int recruit = site.Queue.Single().Citizen;
        for (int i = 0; i < 4 * rules.TickRate * rules.SecondsPerDay && site.Queue.Count > 0; i++)
        {
            game.Advance();
            Check(owner.Treasury == 0, "Treasury changed while training militia.");
        }
        Check(game.State.Citizens[recruit].Unit == UnitKind.Militia, "Militia never finished training.");
        Console.WriteLine($"Founding guard passed (Ages {ages}, local {local}): {rules.StartingCitizens} founders, {cost[Resource.Wood]} wood, {cost[Resource.Stone]} stone, militia ready at zero gold.");
    }

    private static void Exercise(Balance rules, bool ages, bool local)
    {
        void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException($"Levy check (Ages {ages}, local {local}): {message}");
        }

        var game = Simulation.New(rules, 42, world: new WorldSettings(LocalStores: local,
            Ages: ages ? new AgesSettings() : null, Food: new FoodSettings()));
        foreach (var nation in game.State.Nations) nation.Computer = false;
        var owner = game.State.Nations[0];
        Check(game.Place(0, BuildingKind.Barracks, owner.Capital + new Point(-13, 0), out string issue), issue);
        var site = game.State.Buildings.Values.Last();
        site.Progress = 1;
        game.State.RoadRevision++;
        for (int i = 0; i < 110 && !game.OnDuty(site); i++) game.Advance();
        Check(game.OnDuty(site), "No trainer appeared.");

        owner.SetTreasury(0);
        var defence = Simulation.Load(rules, game.Save());
        defence.OrderHomeGuard();
        var garrison = defence.State.Buildings[site.Id].Queue;
        Check(garrison.Count == 1 && Simulation.IsLevy(garrison[0].Kind) &&
              defence.State.Nations[0].Treasury == 0, "AI did not use an affordable home guard.");
        if (!ages)
        {
            // Same trainer, volunteers and materials as the successful order.
            // Block recruitment if even the cheapest kit eats into four days of meals.
            var lean = Simulation.Load(rules, game.Save());
            var country = lean.State.Nations[0];
            country.Stock[(int)Resource.Food] = 4 * rules.Meal * lean.Population(0) + 4;
            lean.OrderHomeGuard();
            Check(lean.State.Buildings[site.Id].Queue.Count == 0, "AI spent its food reserve on a levy.");

            var hungry = Simulation.Load(rules, game.Save());
            hungry.State.Nations[0].MealCoverage = .5f;
            hungry.OrderHomeGuard();
            Check(hungry.State.Buildings[site.Id].Queue.Count == 0, "AI recruited during a meal shortage.");
        }
        Check(game.Recruit(0, site.Id, UnitKind.Scout) != null && site.Queue.Count == 0,
            "Regular troops must still need gold.");
        foreach (var kind in Roles)
        {
            var unit = game.Rules.Units[kind];
            Check(unit.Cost.GetValueOrDefault(Resource.Gold) == 0 && unit.Cost[Resource.Food] > 0 && unit.Upkeep == 0,
                $"{kind} has incorrect recruitment or service costs.");
            var before = unit.Cost.ToDictionary(p => p.Key, p => owner.Amount(p.Key));
            string? problem = game.Recruit(0, site.Id, kind);
            Check(problem == null && owner.Treasury == 0, $"{kind} training at zero gold failed. {problem}");
            foreach (var (material, quantity) in unit.Cost)
                Check(Math.Abs(before[material] - owner.Amount(material) - quantity) < .001f,
                    $"{kind} did not pay exactly {quantity} {material}.");
        }

        var ids = site.Queue.Select(t => t.Citizen).ToArray();
        var replay = Simulation.Load(rules, game.Save());
        for (int i = 0; i < 640 && site.Queue.Count > 0; i++)
        {
            game.Advance();
            replay.Advance();
        }
        var soldiers = ids.Select(id => game.State.Citizens[id]).ToArray();
        Check(soldiers.Select(c => c.Unit).SequenceEqual(Roles.Cast<UnitKind?>()) && game.Save() == replay.Save(),
            $"Training or save replay failed. {site.Queue.Count} still queued.");

        var company = game.FormCompany(0, ids, "Village guard")!;
        Check(company.Members.Length == Roles.Length, "Missing levy members.");
        company.ReinforcementBarracks = site.Id;
        company.DailyRecruitmentBudget = 0;
        company.Targets[UnitKind.Militia] = 2;
        owner.SetTreasury(0);
        string? blocked = game.TrainReplacement(0, company.Id, UnitKind.Militia);
        Check(blocked == null && company.RecruitmentSpent == 0 && game.StrengthOf(company, UnitKind.Militia).Training == 1,
            $"A zero-price reinforcement should not touch the treasury reserve. {blocked}");
        replay = Simulation.Load(rules, game.Save());
        int finish = game.Day + 3;
        while (game.Day < finish)
        {
            int day = game.Day;
            owner.SetTreasury(0);
            replay.State.Nations[0].SetTreasury(0);
            while (game.Day == day)
            {
                game.Advance();
                replay.Advance();
            }
            Check(owner.Money.LastUpkeep == 0 && owner.MissedPay?.Any(p => p.Upkeep) != true &&
                  soldiers.All(c => c.Unit != null && c.UnpaidServiceDays == 0 && c.MealDeficit == 0) &&
                  game.FoodPlan(0).Service > 0, "Levies must eat normal meals without pay arrears.");
        }
        Check(game.Save() == replay.Save() && game.StrengthOf(company, UnitKind.Militia).Active == 2,
            "Company reinforcement did not arrive exactly once across reload.");

        Drill(game, soldiers, company, Check);
        Console.WriteLine($"Levies passed (Ages {ages}, local {local}): zero-gold training, company replacement, meals, replay, combat bonuses and repeated strikes.");
    }

    private static void Drill(Simulation game, Citizen[] soldiers, Company company, Action<bool, string> check)
    {
        // Isolate a sparring pair so that only the defender's orders and
        // role change between the opening blows. The target does not retaliate.
        Point start = game.State.Nations[0].Capital + new Point(0, 18);
        var foe = game.State.Citizens.Values.First(c => c.Nation == 1 && !c.Reserved);
        game.ReleaseWorkers(1, [foe.Id]);
        foe.Stance = SoldierStance.Passive;
        foreach (var id in company.Members) game.State.Citizens[id].Stance = SoldierStance.Passive;
        var strikes = new List<CombatStrike>();
        game.Strike += strikes.Add;
        foreach (var fighter in soldiers)
        {
            bool ranged = fighter.Unit == UnitKind.Slinger;
            fighter.Position = start;
            fighter.Stance = SoldierStance.Defend;
            game.Command(0, [fighter.Id], Order.Hold, start, Formation.Line);
            foe.Position = start + new Point(ranged ? 6 : 1.5f, 0);
            foe.OrderPoint = foe.Position;
            float Hit(UnitKind role, Order order)
            {
                foe.Path.Clear();
                foe.Unit = role;
                foe.Order = order;
                foe.Health = 100;
                fighter.Fatigue = fighter.Experience = 0;
                fighter.Activity = Activity.Guarding;
                fighter.NextAttack = 0;
                strikes.Clear();
                game.ResolveLevyDrill();
                check(strikes.Count == 1 && strikes[0].Attacker == fighter.Id && strikes[0].Defender == foe.Id &&
                      strikes[0].Ranged == ranged && foe.Health < 100, $"{fighter.Unit} failed to strike.");
                return 100 - foe.Health;
            }

            float basis = Hit(UnitKind.Militia, Order.AttackMove);
            float shielded = Hit(UnitKind.Militia, Order.Hold);
            check(Math.Abs(shielded - basis * .8f) < .001f, $"Militia hold bonus against {fighter.Unit}. {basis} → {shielded}.");
            float multiplier = fighter.Unit == UnitKind.Spearman ? 1.4f : 1;
            float scout = Hit(UnitKind.Scout, Order.Hold);
            check(Math.Abs(scout - basis * multiplier) < .001f, $"Anti-scout bonus for {fighter.Unit}. {basis} → {scout}.");
            // Exceed both the quiver and maximum wear of regular troops.
            for (int i = 0; i < 81; i++) Hit(UnitKind.Infantry, Order.Hold);
            check(fighter.ShotsUsed == 0 && fighter.EquipmentWear == 0, $"{fighter.Unit} requires field equipment.");
            fighter.Stance = SoldierStance.Passive;
        }
        check(game.InspectEquipment(company) is { Archers: 0, Wood: 0, Spares: 0, Worn: 0, Low: 0, Empty: 0 },
            "Company requested quivers or spare equipment for levies.");
        game.Strike -= strikes.Add;
    }
}

public sealed partial class Simulation
{
    internal void OrderHomeGuard()
    {
        var nation = State.Nations[0];
        nation.Computer = true;
        DirectTroops(nation, State.Buildings.Values.Where(b=>b.Nation==0).ToArray(),
            State.Citizens.Values.Where(c=>c.Nation==0).ToArray());
    }

    internal void ResolveLevyDrill()
    {
        RefreshPeople();
        ResolveCombat();
    }
}
