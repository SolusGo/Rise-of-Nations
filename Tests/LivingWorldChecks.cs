using Sovereign.Core;

internal static class LivingWorldChecks
{
    internal static void Run(string balance, string nations)
    {
        Simulation.VerifyTownLife(Balance.Read(balance, nations));
        Simulation.VerifyRefugees(Balance.Read(balance, nations));
        Simulation.VerifyFamilyCrossings(Balance.Read(balance, nations));
        Simulation.VerifySupplyDenial(Balance.Read(balance, nations));
        Simulation.VerifyDefenceReports(Balance.Read(balance, nations));
        Simulation.VerifyCoalitionWars(Balance.Read(balance, nations));
        Simulation.VerifyAlliedRelief(Balance.Read(balance, nations));
        Simulation.VerifyCapitalRecovery(Balance.Read(balance, nations));
        Simulation.VerifyIronPartners(Balance.Read(balance, nations));
        Simulation.VerifyFrontierPatrols(Balance.Read(balance, nations));
        Simulation.VerifyPassageDecisions(Balance.Read(balance, nations));
        Simulation.VerifyWarAccounts(Balance.Read(balance, nations));
        Simulation.VerifyProtection(Balance.Read(balance, nations));
        Simulation.VerifyTariffs(Balance.Read(balance, nations));
        Simulation.VerifyOverseasCourt(Balance.Read(balance, nations));
        ExileAndReturn(Balance.Read(balance, nations));
        ServicePay(Balance.Read(balance, nations));
        RecoveredGuard(Balance.Read(balance, nations));
        GrainPurchases(Balance.Read(balance, nations));
        MillerRetirement(Balance.Read(balance, nations));
        ContextReports(Balance.Read(balance, nations));
        FactoryControls(Balance.Read(balance, nations));
        PowerService(Balance.Read(balance, nations));
        foreach (bool fog in new[] { false, true })
        foreach (bool diplomacy in new[] { false, true })
        {
            var rules = Balance.Read(balance, nations);
            var game = Fixture(rules, WorldSettings.Standard with { Reconnaissance = fog, Diplomacy = diplomacy });
            var warehouse = Place(game, 1, BuildingKind.Warehouse);
            var observer = game.State.Nations[0];
            if (fog)
            {
                observer.Intel.Nations.Add(1);
                observer.Intel.Structures.Add(warehouse.Id, new KnownStructure(warehouse.Id, 1, warehouse.Kind,
                    warehouse.Position, true, warehouse.Level, ArchitectureTheme.Mercantile, game.Tick, game.Day));
            }
            Advance(game, rules.TickRate * 5);
            Check(diplomacy ? observer.Operation is null : observer.Operation is not null,
                $"Strategic force respects fog={fog}, diplomacy={diplomacy}: {observer.PlanningNote}");
            if (!diplomacy)
            {
                Check(observer.Operation!.Participants is { Length: > 0 } participants &&
                    participants.Length < game.State.Citizens.Values.Count(c => c.Nation == observer.Id),
                    "An expedition leaves a home reserve");
                if (fog)
                    Check(observer.Operation.Target == warehouse.Id, "An observed warehouse is actionable without discovering a hall");
            }
        }

        foreach (string control in new[] { "dispute", "trade", "shortage", "truce", "coalition", "guarantee", "bound ally", "sale" })
        {
            var rules = Balance.Read(balance, nations);
            rules.Conflict.MineRange = 380;
            rules.Conflict.DemandDays = 3;
            var game = Fixture(rules, WorldSettings.Standard with { Diplomacy = true });
            var mine = Place(game, 1, BuildingKind.IronMine);
            game.State.Nations[0].Stock[(int)Resource.Iron] = 0;
            if (control == "shortage") game.State.Nations[0].Stock[(int)Resource.Food] = 3;
            if (control == "truce") Sign(game, 0, 1, TreatyKind.NonAggression);
            if (control is "guarantee" or "bound ally" or "sale")
            {
                Arm(game, 2, 150);
                game.State.Nations[1].Computer = game.State.Nations[2].Computer = true;
                game.State.Nations[2].Stock[(int)Resource.Iron] = 80;
                game.State.Relations["1/2"] = new Relation { Trust = 40 };
                game.State.Relations["2/1"] = new Relation { Trust = 40 };
                if (control != "sale") game.State.Relations["1/0"] = new Relation { Grievance = 45 };
                if (control == "bound ally") Sign(game, 0, 2, TreatyKind.NonAggression);
                if (control == "sale") game.State.Nations[1].Stock[(int)Resource.Iron] = 50;
            }
            if (control == "coalition")
            {
                Arm(game, 2, 150);
                Sign(game, 1, 2, TreatyKind.DefensiveAlliance);
            }

            int dayTicks = (int)(rules.SecondsPerDay * rules.TickRate);
            Advance(game, dayTicks * 2);
            if (control is "guarantee" or "bound ally" or "sale")
            {
                bool requested = game.State.DiplomaticOffers.Values.Any(o => o.Kind == TreatyKind.DefensiveAlliance &&
                    o.Proposer == 1 && o.Receiver == 2 && o.Status == OfferState.Pending);
                Check(requested == (control == "guarantee"),
                    $"The response to the ultimatum must reflect the available options in {control}. {game.WarAssessment(0)}");
                var waiting = Simulation.Load(rules, game.Save());
                Advance(game, dayTicks);
                Advance(waiting, dayTicks);
                Check(game.Save() == waiting.Save(), "A pending alliance changed across reload.");
                Advance(game, dayTicks * 2);
                if (control == "guarantee")
                    Check(game.State.Treaties.Values.Count(t => t.Kind == TreatyKind.DefensiveAlliance) == 1 &&
                        !game.MayFight(0, 1) && game.State.Nations[0].Demand is null &&
                        game.State.History.Any(e => e.Cause.Contains("military balance no longer support it")),
                        "A newly formed coalition should deter the attack before the deadline.");
                if (control == "bound ally")
                    Check(game.MayFight(0, 1) && !game.MayFight(0, 2), "A binding pact prevents intervention.");
                if (control == "sale")
                    Check(!game.MayFight(0, 1) && game.State.Treaties.Values.Any(t => t.IronDelivered > 0),
                        "The seller can meet the demand without calling allies.");
                Console.WriteLine($"Autonomous response to ultimatum passed · {control}.");
                continue;
            }
            if (control is "dispute" or "trade")
                Check(game.State.Nations[0].Demand?.Mine == mine.Id,
                    $"A known iron shortage leads to a specific demand. {game.WarAssessment(0)}");
            if (control == "trade")
            {
                game.State.Nations[1].Stock[(int)Resource.Iron] = 30;
                var offer = game.State.DiplomaticOffers.Values.Single(o => o.Kind == TreatyKind.IronSupply);
                Check(game.AnswerTreaty(1, offer.Id, true) is null, "The seller can accept terms for iron");
            }

            Advance(game, dayTicks * 3 - 1);
            var copy = Simulation.Load(rules, game.Save());
            game.Advance();
            copy.Advance();
            Check(game.Save() == copy.Save(), $"A tick before the declaration deadline reloads identically in {control}");
            Check(game.MayFight(0, 1) == (control == "dispute"), $"The conflict decision respected {control}. {game.WarAssessment(0)}");
            if (control == "dispute")
                Check(game.State.Wars.Values.Single().ObjectiveSite == mine.Id &&
                    game.State.History.Count(entry => entry.Kind == HistoricalEventKind.Diplomacy &&
                        entry.Cause.StartsWith("War declared", StringComparison.Ordinal)) == 1,
                    "The AI declares a single war with a measurable mine objective through the treaty service");
            if (control == "trade")
                Check(game.State.Treaties.Values.Single(treaty => treaty.Kind == TreatyKind.IronSupply).IronDelivered >= 3 &&
                    game.State.Nations[0].Amount(Resource.Iron) >= 3,
                    "Actual iron delivery satisfies the demand");
        }
        Independence(balance, nations);
        HarvestRecovery(balance, nations);
        CommunityMeetings(balance, nations);
        CommunityLearning(balance, nations);
        CapitalStrike(balance, nations);
        Weather(balance, nations);
        Intelligence(balance, nations);
        FiscalAndPassage(balance, nations);
        RetailPrices(balance, nations);
        Organisations(balance, nations);
        Mediation(balance, nations);
        MonumentRace(balance, nations);
        FamineResponse(balance, nations);
        IndustrialRecovery(balance, nations);
        LocalTrade(balance, nations);
        MaritimeTrade(balance, nations);
        MaritimeTrade(balance, nations, customs: true);
        DisasterRelief(balance, nations);
        FloodRelief(balance, nations);
        FrontierArmistice(balance, nations);
        DefunctWarParty(balance, nations);
        var staged = Simulation.FrontierScenario(Balance.Read(balance, nations), spectator: true, negotiate: true);
        Check(staged.State.DiplomaticOffers.Values.Any(offer => offer.Kind == TreatyKind.IronSupply && offer.Status == OfferState.Accepted) &&
            staged.State.Buildings.Values.Any(site => site.Complete && site.Kind == BuildingKind.Dock),
            "The playable scenario has a real coastal port and an accepted supply agreement");
        Console.WriteLine("Living World: strategic disputes, territorial transitions, weather, intelligence, currencies, migration, monuments, relief freight and the Frontier scenario.");
    }

    private static void FrontierArmistice(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var game = Simulation.FrontierScenario(rules, spectator: true, negotiate: false);
        var open = Simulation.FrontierScenario(rules, spectator: false, negotiate: true);
        var closed = Simulation.FrontierScenario(rules, spectator: false, negotiate: false);
        Check(open.State.Seed == closed.State.Seed && open.State.Nations.Zip(closed.State.Nations)
            .All(pair => pair.First.Stock.SequenceEqual(pair.Second.Stock) && pair.First.Capital == pair.Second.Capital) &&
            open.State.Buildings.Values.Select(b => (b.Nation, b.Kind, b.Position))
                .SequenceEqual(closed.State.Buildings.Values.Select(b => (b.Nation, b.Kind, b.Position))) &&
            open.State.DiplomaticOffers.Values.Single().Status == OfferState.Pending &&
            closed.State.DiplomaticOffers.Count == 0, "Opening negotiations must only change the offer, not the starting economy");
        int dailyTicks = (int)(rules.TickRate * rules.SecondsPerDay);
        bool workInterrupted = false;
        for (int i = 0; i < dailyTicks * 24; i++)
        {
            game.Advance();
            var current = game.State.Wars.Values.FirstOrDefault(war => war.Ended is null);
            if (current is null || !game.State.Buildings.TryGetValue(current.ObjectiveSite, out var objective) ||
                !game.MineWorkSuspended(objective.Nation, objective.Position)) continue;
            Check(objective.Nation == current.Defender, "Control of the disputed mine does not transfer its ownership");
            workInterrupted = true;
        }
        var war = game.State.Wars.Values.Single();
        var mine = game.State.Buildings[war.ObjectiveSite];
        Check(workInterrupted && war.Ended is not null && !game.MineWorkSuspended(mine.Nation, mine.Position) &&
            game.State.Treaties.Values.Any(treaty => treaty.Kind == TreatyKind.WhitePeace) &&
            game.State.Nations.All(faction => game.Population(faction.Id) > 0) &&
            game.State.History.Any(entry => entry.Cause == "The mine reopened when hostilities ended"),
            "The same autonomous mine dispute can suspend mining and end in a recorded armistice with all three factions alive");
    }

    private static void DefunctWarParty(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var game = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        foreach (var faction in game.State.Nations) faction.Computer = false;
        Sign(game, 2, 1, TreatyKind.Tribute, tribute: 3);
        Check(game.DeclareWar(0, 1, "Continuity fixture") is null && game.DeclareWar(0, 2, "Separate ongoing war") is null,
            "The same country can have separate active wars");
        var pending = game.ProposeTreaty(0, 1, TreatyKind.WhitePeace).Offer!;
        foreach (var citizen in game.State.Citizens.Values.Where(person => person.Nation == 1)) citizen.Health = 0;
        int dailyTicks = (int)(rules.TickRate * rules.SecondsPerDay);
        var copy = Simulation.Load(rules, game.Save());
        Advance(game, dailyTicks * 2);
        Advance(copy, dailyTicks * 2);
        Check(game.Save() == copy.Save() && !game.MayFight(0, 1) && game.MayFight(0, 2) && pending.Status == OfferState.Expired &&
            game.State.History.Count(entry => entry.Cause.StartsWith("Hostilities ended after", StringComparison.Ordinal)) == 1 &&
            game.ProposeTreaty(2, 1, TreatyKind.NonAggression).Offer is null,
            "The regular diplomacy review retires a defunct party's offer and war without ending other hostilities, including after reload");
    }

    private static void FamineResponse(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var simulation = Simulation.New(rules, 42);
        foreach (var nation in simulation.State.Nations) nation.Computer = false;
        var delivered = simulation.State.Citizens.Values.First(person => person.Nation == 0);
        var missed = simulation.State.Citizens.Values.First(person => person.Nation == 1);
        delivered.Hunger = missed.Hunger = 92;
        delivered.Health = missed.Health = 5;
        simulation.State.Nations[1].Stock[(int)Resource.Food] = 0;
        Advance(simulation, (int)(rules.TickRate * rules.SecondsPerDay));
        Check(simulation.State.Citizens.ContainsKey(delivered.Id) && delivered.Hunger < 92 &&
            !simulation.State.Citizens.ContainsKey(missed.Id) && simulation.State.History.Any(entry =>
                entry.Subject == missed.Id && entry.Kind == HistoricalEventKind.Death && entry.Cause == "Starvation"),
            "A full meal stabilises a hungry resident while continuing deprivation can still be fatal");
    }

    private static void PowerService(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var game = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = local });
            var owner = game.State.Nations[0];
            Check(game.QueueTechnology(0, "electricity") != null &&
                game.PlacementProblem(0, BuildingKind.PowerStation, owner.Capital, false)?.Contains("Electricity") == true,
                "Power needs research before construction");
            owner.Research.Completed.UnionWith(["charcoal-ovens", "steam-engines", "precision-tools"]);
            Check(game.QueueTechnology(0, "electricity") == null, "Steam and precision tools open the electricity route");
            owner.Research.Queue.Clear();
            owner.Research.Completed.Add("electricity");
            var hall = game.State.Buildings.Values.Single(b => b.Nation == 0);
            void Supply(Building store, Resource kind, float quantity)
            {
                owner.Stock[(int)kind] += quantity;
                if (!local) return;
                store.Inventory ??= new float[Nation.ResourceCount];
                store.Inventory[(int)kind] += quantity;
            }
            owner.Stock[(int)Resource.Gold] += 200;
            Supply(hall, Resource.Steel, 50);
            Supply(hall, Resource.Tools, 30);
            var kiln = Place(game, 0, BuildingKind.CharcoalKiln);
            var first = Place(game, 0, BuildingKind.PowerStation);
            var second = Place(game, 0, BuildingKind.PowerStation);
            kiln.MaximumWorkers = first.MaximumWorkers = second.MaximumWorkers = 1;
            game.State.RoadRevision++;
            Supply(kiln, Resource.Wood, 60);
            Supply(first, Resource.Fuel, 6);
            Supply(second, Resource.Fuel, 6);
            game.SetFactoryPause(0, kiln.Id, true);
            Advance(game, rules.TickRate * 20);
            Check(first.Factory?.Batches == 0 && second.Factory?.Batches == 0 && owner.Amount(Resource.Fuel) == 12,
                "No fuel is burnt with every customer paused");
            game.SetFactoryPause(0, kiln.Id, false);
            for (int i = 0; i < rules.TickRate * 35 && game.PowerSource(kiln) == 0; i++) game.Advance();
            int supplier = game.PowerSource(kiln);
            Check(supplier != 0 && first.Factory!.Batches + second.Factory!.Batches == 1 &&
                (!local || game.LocalStock(first, Resource.Fuel) + game.LocalStock(second, Resource.Fuel) == 9),
                $"Overlapping stations consume one lot. Local {local}, {game.FactoryStatus(first)}, {game.FactoryStatus(second)}, {game.FactoryStatus(kiln)}");
            var active = game.State.Buildings[supplier];
            Check(active.Factory!.PowerSeconds == 13 && active.Factory.EmissionsToday > 0, "Paid generation starts immediately");
            var restored = Simulation.Load(rules, game.Save());
            var control = Simulation.Load(rules, game.Save());
            control.SetFactoryPause(0, first.Id, true);
            control.SetFactoryPause(0, second.Id, true);
            Advance(game, rules.TickRate);
            Advance(control, rules.TickRate);
            Advance(restored, rules.TickRate);
            var plain = control.State.Buildings[kiln.Id];
            float Work(Building site) => site.Factory!.Batches * rules.Buildings[site.Kind].Recipe!.Work + site.Factory.Work;
            Check(Work(kiln) > Work(plain) && game.PowerSource(kiln) == supplier && control.PowerSource(plain) == 0,
                "An active electrical connection accelerates an otherwise identical batch");
            Advance(game, rules.TickRate * 21);
            Advance(restored, rules.TickRate * 21);
            Check(game.Save() == restored.Save(), "Reload part way through a power cycle preserves service and fuel");
            first.Health = second.Health = 1;
            Advance(game, rules.TickRate);
            Check(game.PowerSource(kiln) == 0, "Damaged stations drop service");
        }
        Console.WriteLine("Power: prerequisites, idle fuel, competing stations, acceleration, physical stores, damage and reload passed.");
    }

    private static void FactoryControls(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var game = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = local });
            var faction = game.State.Nations[0];
            faction.Research.Completed.Add("charcoal-ovens");
            var hall = game.State.Buildings.Values.Single(b => b.Nation == 0);
            var kiln = Place(game, 0, BuildingKind.CharcoalKiln);
            game.State.RoadRevision++; // Synthetic completion must invalidate the same paths as construction.
            kiln.Factory = new FactoryOperation { Work = 3, Pollution = 1 };
            void Supply(Building store, Resource kind, float quantity)
            {
                faction.Stock[(int)kind] += quantity;
                if (!local) return;
                store.Inventory ??= new float[Nation.ResourceCount];
                store.Inventory[(int)kind] += quantity;
            }
            Supply(hall, Resource.Tools, 6);
            float money = faction.Amount(Resource.Gold);
            Check(!game.InstallFilter(0, kiln.Id) && faction.Amount(Resource.Tools) == 6 && faction.Amount(Resource.Gold) == money,
                "Missing steel never consumes tools or money");
            Supply(hall, Resource.Steel, 4);
            Supply(kiln, Resource.Wood, 24);
            Check(!game.InstallFilter(1, kiln.Id) && !game.SetFactoryPause(1, kiln.Id, true) &&
                !game.InstallFilter(0, hall.Id), "Only a working industrial site under our control can be upgraded");
            Check(game.SetFactoryPause(0, kiln.Id, true) && game.InstallFilter(0, kiln.Id) &&
                !game.InstallFilter(0, kiln.Id) && faction.Amount(Resource.Tools) == 2 && faction.Amount(Resource.Steel) == 0 &&
                faction.Amount(Resource.Gold) == money - 12 && kiln.Factory.Pollution == 1 &&
                (!local || game.LocalStock(hall, Resource.Tools) == 2 && game.LocalStock(hall, Resource.Steel) == 0),
                "A single filter uses nearby goods without clearing accumulated pollution");
            var saved = Simulation.Load(rules, game.Save());
            Advance(game, rules.TickRate * 10);
            Advance(saved, rules.TickRate * 10);
            Check(game.Save() == saved.Save() && kiln.Factory is { OperatorPause: true, FilterInstalled: true, Work: 3, Batches: 0 },
                "Pause preserves work, hardware and stock over a reload");
            saved.State.Buildings[kiln.Id].Factory!.FilterInstalled = false;
            Check(game.SetFactoryPause(0, kiln.Id, false) && saved.SetFactoryPause(0, kiln.Id, false), "Production can be resumed");
            for (int i = 0; i < rules.TickRate * 50 && kiln.Factory.Batches == 0; i++)
            {
                game.Advance();
                saved.Advance();
            }
            var plain = saved.State.Buildings[kiln.Id].Factory!;
            Check(kiln.Factory.Batches == 1 && plain.Batches == 1 && plain.EmissionsToday > 0 &&
                Math.Abs(kiln.Factory.EmissionsToday - plain.EmissionsToday * .35f) < .001f &&
                faction.Amount(Resource.Fuel) == saved.State.Nations[0].Amount(Resource.Fuel),
                $"Filtered production cuts emissions without lowering output in local mode {local}. {game.FactoryStatus(kiln)}");
        }
        Console.WriteLine("Industry controls: both stock modes, ownership, cost, pause, saved work, output and emissions passed.");
    }

    private static void IndustrialRecovery(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var game = Simulation.New(rules, 42);
        var faction = game.State.Nations[0];
        faction.Computer = true;
        faction.Research.Completed.Add("charcoal-ovens");
        var kiln = Place(game, 0, BuildingKind.CharcoalKiln);
        kiln.Position = faction.Capital + new Point(6, 0);
        kiln.Factory = new FactoryOperation { Pollution = 12 };
        int dailyTicks = (int)(rules.TickRate * rules.SecondsPerDay);
        Advance(game, dailyTicks);
        Check(game.ResidentialAir(0) is { Endangered: 1, Home.Nation: 0, Peak: > 6 } &&
            game.ResidentialAir(1).Endangered == 0 && kiln.Factory.AirPause && game.FactoryStatus(kiln).Contains("paused", StringComparison.Ordinal) &&
            game.State.History.Any(entry => entry.Kind == HistoricalEventKind.IndustrialAir && entry.Subject == kiln.Id),
            "Unsafe air at an occupied residence pauses the contributing AI facility");
        var saved = Simulation.Load(rules, game.Save());
        Check(saved.State.Buildings[kiln.Id].Factory is { AirPause: true }, "A safety closure remains active after reload");
        Advance(game, dailyTicks * 6);
        Advance(saved, dailyTicks * 6);
        Check(!kiln.Factory.AirPause && game.Save() == saved.Save(), "The facility reopens deterministically once the air clears");
        var senior = game.State.Citizens.Values.First(c => c.Nation == 0 && c.Home > 0);
        senior.Age = 76;
        faction.Stock[(int)Resource.Tools] = faction.Stock[(int)Resource.Steel] = 10;
        faction.Stock[(int)Resource.Gold] = 150;
        kiln.Factory.Pollution = 6;
        kiln.Factory.EmissionsToday = 0;
        Advance(game, dailyTicks);
        Check(kiln.Factory is { AirPause: true, FilterInstalled: true } && kiln.Factory.Pollution < 6,
            "With spare materials the AI protects a vulnerable home before the normal shutdown threshold");
    }

    private static void LocalTrade(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var game = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true, LocalStores = true, MonetaryEconomy = true });
        foreach (var faction in game.State.Nations) faction.Computer = false;
        var source = game.State.Buildings.Values.Single(site => site.Nation == 1);
        var receiving = game.State.Buildings.Values.Single(site => site.Nation == 0);
        source.Inventory![(int)Resource.Iron] = 18;
        game.State.Nations[1].Stock[(int)Resource.Iron] = 18;
        float buyerGold = game.State.Nations[0].Amount(Resource.Gold);
        float sellerGold = game.State.Nations[1].Amount(Resource.Gold);
        Check(game.ProposeTreaty(0, 1, TreatyKind.IronSupply, tribute: 4).Offer is null,
            "Physical international freight needs an active passage agreement");
        Sign(game, 0, 1, TreatyKind.FreightAccess, 24);
        Sign(game, 0, 1, TreatyKind.IronSupply, 24, 4);
        var access = game.State.Treaties.Values.Single(treaty => treaty.Kind == TreatyKind.FreightAccess);
        Check(!game.MayUseGate(1, 0), "Freight access does not create military gate privileges");
        var trade = game.State.Treaties.Values.Single(treaty => treaty.Kind == TreatyKind.IronSupply);
        int dailyTicks = (int)(rules.TickRate * rules.SecondsPerDay);
        for (int i = 0; i < dailyTicks * 8 && !game.State.Citizens.Values.Any(person => person.Freight is { Loaded: true }); i++)
            game.Advance();
        Check(game.State.Citizens.Values.Any(person => person.Freight is { Loaded: true, TreatyId: > 0 } && person.Cargo == 3) &&
            game.LocalStock(source, Resource.Iron) == 15 && game.LocalStock(receiving, Resource.Iron) == 0 &&
            game.State.Nations[0].Amount(Resource.Gold) == buyerGold,
            "An in-transit shipment moves real iron from the selling depot and has not yet charged the buyer");
        game.State.Nations[0].Money.UnitsPerGold = 1.35f;
        game.State.Nations[1].Money.UnitsPerGold = .82f;
        var saved = game.Save();
        var restored = Simulation.Load(rules, saved);
        var revoked = Simulation.Load(rules, saved);
        // Isolate the buyer's ledger during the twelve-day return trip.
        // A separate petition can otherwise spend five gold on day nine.
        revoked.State.Nations[0].Agenda.Next = revoked.Day + 13;
        Check(revoked.RevokeTreaty(0, access.Id), "The recipient can withdraw passage while freight is loaded");
        var expired = Simulation.Load(rules, saved);
        var cart = expired.State.Citizens.Values.Single(c => c.Freight?.TreatyId == trade.Id);
        for (int i = 0; i < dailyTicks && (!cart.Moving || cart.Position.DistanceTo(source.Position) < 10); i++)
            expired.Advance();
        Check(cart.Moving && cart.Cargo == 3 && cart.Position.DistanceTo(receiving.Position) > 20,
            "The old contract must still be moving far from delivery.");
        expired.State.Treaties[trade.Id].Expires = expired.Day;
        var returning = Simulation.Load(rules, expired.Save());
        foreach (var run in new[] { expired, returning })
        {
            Advance(run, 4);
            var carrier = run.State.Citizens[cart.Id];
            Check(carrier.Freight is null && carrier.WorkOrder == WorkerOrder.Automatic && carrier.Cargo == 3 &&
                carrier.CargoAlreadyCounted && run.State.Treaties[trade.Id].IronDelivered == 0 &&
                run.State.Nations[0].Amount(Resource.Gold) == buyerGold && run.State.Nations[1].Amount(Resource.Gold) == sellerGold,
                "A moving cart cannot follow an expired contract, lose its load or charge the buyer.");
            Advance(run, dailyTicks * 2);
            Check(carrier.Cargo == 0 && run.State.Nations[1].Amount(Resource.Iron) == 18 &&
                run.State.Nations[0].Amount(Resource.Iron) == 0, "Unsold iron should re-enter domestic storage exactly once.");
        }
        Check(expired.Save() == returning.Save(), "An expired moving order changed across reload.");
        for (int i = 0; i < dailyTicks * 12 && trade.IronDelivered == 0; i++)
        {
            game.Advance();
            restored.Advance();
        }
        Check(trade.IronDelivered == 3 && game.LocalStock(receiving, Resource.Iron) == 3 && game.Save() == restored.Save() &&
            game.State.Nations[0].Amount(Resource.Gold) == buyerGold - 4 && game.State.Nations[1].Amount(Resource.Gold) == sellerGold + 4,
            "A restored cross-border trip delivers physical stock and a single payment only on arrival");
        var importer = game.State.Nations[0].Money;
        var exporter = game.State.Nations[1].Money;
        float paid = importer.UnitsPerGold * 4, earned = exporter.UnitsPerGold * 4;
        Check(importer.Receipts is { Imports: 4 } && exporter.Receipts is { Exports: 4 } &&
            importer.Receipts.DomesticCost == paid && exporter.Receipts.DomesticRevenue == earned && paid != earned,
            "Book both domestic amounts at delivery, using the same underlying gold");
        int arrival = game.Day;
        var booked = Simulation.Load(rules, game.Save());
        do { game.Advance(); booked.Advance(); } while (game.Day == arrival);
        Check(game.Save() == booked.Save() && importer.LastTrade?.DomesticCost == paid &&
            exporter.LastTrade?.DomesticRevenue == earned && importer.LastImportCost == 4 &&
            importer.Receipts?.Imports == 0 && exporter.Receipts?.Exports == 0,
            "After reload the new rate cannot reprice yesterday's completed shipment");
        Advance(revoked, dailyTicks * 12);
        Check(revoked.State.Treaties[trade.Id].IronDelivered == 0 && revoked.State.Nations[0].Amount(Resource.Gold) == buyerGold &&
            revoked.State.Nations[1].Amount(Resource.Iron) + revoked.State.Citizens.Values.Where(person =>
                person.Nation == 1 && person.CargoKind == Resource.Iron).Sum(person => person.Cargo) == 18,
            "Revoking passage stops the sale and preserves the unsold cargo without debiting the buyer");
    }

    private static void MaritimeTrade(string balance, string nations, bool customs = false)
    {
        var rules = Balance.Read(balance, nations);
        var stage = Simulation.New(rules, 42, world: WorldSettings.Standard with
        {
            Diplomacy = true, LocalStores = true, Geography = Geography.Archipelago
        });
        foreach (var nation in stage.State.Nations) nation.Computer = false;
        var landings = stage.Terrain.OffshoreIslandCentres.Select(centre => Enumerable.Range(0, 180)
            .Select(i => centre + Point.Polar(i * 2.399963f, MathF.Sqrt(i) * 1.12f))
            .Where(stage.Terrain.Walkable).Select(shore => (Shore: shore, Water: stage.Berth(shore)))
            .FirstOrDefault(landing => landing.Water.HasValue)).Where(landing => landing.Water.HasValue).ToArray();
        var origin = landings[0];
        var destination = landings.Skip(1).First(landing => stage.Navigation.Route(origin.Shore, landing.Shore).Count == 0 &&
            stage.Water.Route(origin.Water!.Value, landing.Water!.Value).Count > 0);
        var source = AddPort(0, origin.Shore);
        var target = AddPort(1, destination.Shore);
        MaritimeDispute(stage, source, target);
        source.Inventory![(int)Resource.Iron] = 18;
        stage.State.Nations[0].Stock[(int)Resource.Iron] = 18;
        var cargo = new Vessel { Id = stage.State.NextId++, Nation = 0, Kind = VesselKind.CargoShip, HomePort = source.Id,
            Position = origin.Water!.Value, Health = rules.Vessels[VesselKind.CargoShip].Health };
        cargo.Crew = stage.State.Citizens.Values.Where(person => person.Nation == 0).Take(2).Select(person => person.Id).ToArray();
        foreach (int id in cargo.Crew) stage.State.Citizens[id].Embarked = cargo.Id;
        stage.State.Vessels.Add(cargo.Id, cargo);
        var game = Simulation.Load(rules, stage.Save());
        Sign(game, 1, 0, TreatyKind.FreightAccess, 24);
        Sign(game, 1, 0, TreatyKind.IronSupply, 24, customs ? 5 : 4, customs ? 20 : 0);
        var agreement = game.State.Treaties.Values.Single(treaty => treaty.Kind == TreatyKind.IronSupply);
        var permission = game.State.Treaties.Values.Single(treaty => treaty.Kind == TreatyKind.FreightAccess);
        var ship = game.State.Vessels[cargo.Id];
        float buyerGold = BuyerBalances(game);
        int dayTicks = (int)(rules.TickRate * rules.SecondsPerDay);
        CheckArmedConvoy(Simulation.Load(rules, game.Save()));
        Check(!agreement.PreferSea && !game.SetSeaPreference(2, agreement.Id, true) &&
            !game.SetSeaPreference(0, permission.Id, true) && game.SetSeaPreference(1, agreement.Id, true),
            "Only the parties to a local supply agreement can prioritise a ship");

        void CheckArmedConvoy(Simulation run)
        {
            var merchant = run.State.Vessels[cargo.Id];
            Vessel Arm(Simulation branch, int nation, Point position)
            {
                var hull = rules.Vessels[VesselKind.Escort];
                var sailors = branch.State.Citizens.Values.Where(c => c.Nation == nation && c.Embarked == 0)
                    .Take(hull.Crew).ToArray();
                Check(sailors.Length == hull.Crew, "The escort needs real sailors");
                var armed = new Vessel { Id = branch.State.NextId++, Kind = VesselKind.Escort, Nation = nation,
                    Health = hull.Health, Position = position, HomePort = source.Id, Crew = sailors.Select(p => p.Id).ToArray() };
                foreach (var member in sailors) member.Embarked = armed.Id;
                branch.State.Vessels.Add(armed.Id, armed);
                return armed;
            }

            var guard = Arm(run, 0, merchant.Position);
            Check(run.OrderEscort(1, guard.Id, merchant.Id) is not null &&
                run.OrderEscort(0, merchant.Id, guard.Id) is not null && run.OrderEscort(0, guard.Id, guard.Id) is not null,
                "Only the shipowner may assign a suitable naval escort");
            string ready = run.Save();
            Check(run.OrderEscort(0, guard.Id, merchant.Id) is null && !run.Sail(0, guard.Id, origin.Shore) &&
                guard.Escort?.Ship == merchant.Id, "A rejected course leaves the escort intact");
            var clash = Simulation.Load(rules, run.Save());
            var foe = Arm(clash, 2, guard.Position);
            Check(clash.DeclareWar(2, 0, "Raid on the convoy") is null, "A hostile escort approaches");
            var defending = clash.State.Vessels[guard.Id];
            var protectedShip = clash.State.Vessels[merchant.Id];
            Advance(clash, rules.TickRate);
            Check(defending.Health < guard.Health && protectedShip.Health == merchant.Health &&
                foe.Health < rules.Vessels[foe.Kind].Health, "A close armed screen takes and returns fire");
            var distant = Simulation.Load(rules, clash.Save());
            var remoteGuard = distant.State.Vessels[guard.Id];
            remoteGuard.Position = destination.Water!.Value;
            distant.State.Vessels[merchant.Id].Path.Clear();
            Advance(distant, rules.TickRate);
            Check(distant.State.Vessels[merchant.Id].Health < protectedShip.Health && remoteGuard.Health == defending.Health,
                "A distant escort cannot intercept incoming fire");
            var split = Simulation.Load(rules, run.Save());
            split.State.Vessels[merchant.Id].Nation = 1;
            split.Advance();
            Check(split.State.Vessels[guard.Id].Escort is null, "A change of allegiance ends the escort order");
            protectedShip.Health = 0;
            Advance(clash, rules.TickRate);
            Check(!clash.State.Vessels.ContainsKey(merchant.Id) && defending.Escort is null,
                "A sunk merchant releases its escort");
            Check(clash.SurvivorsAboard(defending) == 2 && defending.Passengers.SequenceEqual(merchant.Crew) &&
                merchant.Crew.All(id => clash.State.Citizens[id].Embarked == defending.Id) &&
                !clash.KnownHistory(2).Any(e => e.Kind == HistoricalEventKind.Rescue) &&
                clash.Disembark(0, defending.Id, source.Id) == 0, "A blockaded escort rescues actual sailors without landing them");
            var savedRescue = Simulation.Load(rules, clash.Save());
            foreach (var branch in new[] { savedRescue, clash })
            {
                branch.State.Vessels[foe.Id].Position = destination.Water!.Value;
                Advance(branch, rules.TickRate * 2);
                Check(merchant.Crew.All(id => branch.State.Citizens[id].Embarked == 0 &&
                        branch.State.Citizens[id].RescuedFrom == 0 &&
                        branch.State.Citizens[id].Position.DistanceTo(origin.Shore) < 12) &&
                    branch.State.History.Count(e => e.Kind == HistoricalEventKind.Rescue) == 4,
                    "Once the blockade lifts both sailors reach dry land and have a personal history");
            }
            Check(savedRescue.Save() == clash.Save(), "Sea rescue and landing persist through a mid-rescue save");

            var limited = Simulation.Load(rules, ready);
            var tender = limited.State.Vessels[guard.Id];
            var evacuees = tender.Crew.Skip(1).ToArray();
            tender.Crew = [tender.Crew[0]];
            tender.Passengers = evacuees;
            limited.State.Vessels[merchant.Id].Health = 0;
            Advance(limited, rules.TickRate * 2);
            Check(tender.Passengers.SequenceEqual(evacuees) && limited.State.Citizens[merchant.Crew[0]].Embarked == 0 &&
                limited.State.CitizenArchive[merchant.Crew[1]].Cause == "Lost at sea",
                "One free seat saves one person, regular passengers remain on board and others are recorded lost");
            distant.State.Vessels[merchant.Id].Health = 0;
            Advance(distant, rules.TickRate);
            Check(merchant.Crew.All(id => distant.State.CitizenArchive[id].Cause == "Lost at sea"),
                "Distant escorts cannot rescue through open ocean");
            Console.WriteLine("Rescue seats, blockade, private histories, automatic landings, loss and reload passed.");
            Check(run.Sail(0, guard.Id, destination.Water!.Value) && guard.Escort is null &&
                run.OrderEscort(0, guard.Id, merchant.Id) is null && run.OrderEscort(0, guard.Id, 0) is null && !guard.Moving,
                "A manual sail or stand-down order supersedes escorting");
            run = Simulation.Load(rules, ready);
            run.State.Nations[0].Computer = true;
            merchant = run.State.Vessels[cargo.Id];
            guard = run.State.Vessels[guard.Id];
            for (int i = 0; i < dayTicks * 3 && merchant.Commerce is null; i++) run.Advance();
            Check(merchant.Commerce is { Returning: false } && guard.Escort == new EscortDuty(merchant.Id, true),
                "The computer sends an available escort with the next loaded trade voyage");
            Advance(run, rules.TickRate * 2);
            var replay = Simulation.Load(rules, run.Save());
            bool protectedAtArrival = false;
            for (int i = 0; i < dayTicks * 15 && (guard.Escort is not null || guard.Moving); i++)
            {
                run.Advance();
                replay.Advance();
                if (merchant.Position.DistanceTo(destination.Water.Value) < 5 &&
                    guard.Position.DistanceTo(merchant.Position) <= 6) protectedAtArrival = true;
                Check(run.Water.Open(guard.Position), "Escorts cannot take shortcuts across land");
            }
            Check(protectedAtArrival && guard.Escort is null && guard.Position.DistanceTo(origin.Water!.Value) < 4 &&
                run.State.Treaties[agreement.Id].IronDelivered >= 3 && run.Save() == replay.Save(),
                $"A protected commercial voyage returns to port across reload. Arrival {protectedAtArrival}, order {guard.Escort}, " +
                $"home distance {guard.Position.DistanceTo(origin.Water!.Value)}, delivered {run.State.Treaties[agreement.Id].IronDelivered}");
            Console.WriteLine("Sea escort orders, interception, sinking, AI shipments, homecoming and mid-voyage reload passed.");
        }

        for (int i = 0; i < dayTicks * 3 && ship.Commerce is null; i++) game.Advance();
        Check(ship.Commerce is { Returning: false } && ship.Hold[(int)Resource.Iron] == 3 &&
            game.LocalStock(game.State.Buildings[source.Id], Resource.Iron) == 15 && Math.Abs(BuyerBalances(game) - buyerGold) < .001f,
            $"A cargo ship should sail without charging the buyer before arrival. Voyage {ship.Commerce}, hold {ship.Hold[(int)Resource.Iron]}, " +
            $"source {game.LocalStock(game.State.Buildings[source.Id], Resource.Iron)}, buyer accounts {BuyerBalances(game):0.##}/{buyerGold:0.##}.");

        string transit = game.Save();
        Simulation.VerifyBoarding(rules, transit, cargo.Id, source.Id, agreement.Id);
        var restored = Simulation.Load(rules, transit);
        var revoked = Simulation.Load(rules, transit);
        var automatic = Simulation.Load(rules, transit);
        Check(automatic.SetSeaPreference(0, agreement.Id, false) &&
            automatic.State.Vessels[cargo.Id].Commerce is { Returning: false } &&
            automatic.State.Vessels[cargo.Id].Hold[(int)Resource.Iron] == 3,
            "Changing a routing preference must not cancel or duplicate a loaded voyage");
        Check(revoked.RevokeTreaty(1, permission.Id), "The buyer can revoke maritime freight access");
        float treasuryBeforeArrival = 0, sellerBeforeArrival = 0;
        for (int i = 0; i < dayTicks * 10 && agreement.IronDelivered == 0; i++)
        {
            treasuryBeforeArrival = game.State.Nations[1].Amount(Resource.Gold);
            sellerBeforeArrival = game.State.Nations[0].Amount(Resource.Gold);
            game.Advance();
            restored.Advance();
        }
        bool equivalent = game.Save() == restored.Save();
        Check(equivalent && agreement.PreferSea && agreement.SeaDeliveries == 1 &&
            agreement.DutiesRetained == (customs ? 1 : 0) && revoked.State.Treaties[agreement.Id].DutiesRetained == 0 &&
            agreement.IronDelivered == 3 && ship.Hold[(int)Resource.Iron] == 0 &&
            game.LocalStock(game.State.Buildings[target.Id], Resource.Iron) == 3 &&
            Math.Abs(game.State.Nations[1].Amount(Resource.Gold) - (treasuryBeforeArrival - 4)) < .001f &&
            Math.Abs(game.State.Nations[0].Amount(Resource.Gold) - (sellerBeforeArrival + 4)) < .001f,
            $"A restored commercial voyage should settle once at the foreign dock. Day {game.Day}, replay matches {equivalent}, " +
            $"delivered {agreement.IronDelivered}, hold {ship.Hold[(int)Resource.Iron]}, dock {game.LocalStock(game.State.Buildings[target.Id], Resource.Iron)}, " +
            $"buyer treasury {game.State.Nations[1].Amount(Resource.Gold):0.##}/{treasuryBeforeArrival - 4:0.##}, voyage {ship.Commerce}.");
        var stranded = Simulation.Load(rules, revoked.Save());
        var old = stranded.State.Buildings[source.Id];
        old.Health = 0;
        var diverted = stranded.State.Vessels[cargo.Id];
        Advance(stranded, rules.TickRate * 5);
        Check(diverted.Commerce is { Returning: true, Origin: 0 } && !diverted.Moving &&
            diverted.Hold[(int)Resource.Iron] == 3, "No port remains, so the undelivered load stays offshore");
        var refuge = new Building { Id = stranded.State.NextId++, Kind = BuildingKind.Dock, Nation = 0,
            Position = origin.Shore, Progress = 1, Health = rules.Buildings[BuildingKind.Dock].Health,
            Inventory = new float[Nation.ResourceCount] };
        stranded.State.Buildings.Add(refuge.Id, refuge);
        var rescued = Simulation.Load(rules, stranded.Save());
        for (int i = 0; i < dayTicks * 5 && diverted.Commerce is not null; i++)
        {
            stranded.Advance();
            rescued.Advance();
        }
        Check(diverted.HomePort == refuge.Id && diverted.Commerce is null && diverted.Hold.Sum() == 0 &&
            stranded.LocalStock(refuge, Resource.Iron) == 3 && stranded.State.Treaties[agreement.Id].IronDelivered == 0 &&
            stranded.State.History.Count(e => e.Kind == HistoricalEventKind.Voyage && e.Related == refuge.Id) == 1 &&
            stranded.Save() == rescued.Save(), "A ship waiting at sea discovers the replacement dock and unloads once across a reload");
        Console.WriteLine("Lost port, retained shipment, replacement harbour and reload passed.");
        Advance(revoked, dayTicks * 8);
        Check(revoked.State.Treaties[agreement.Id] is { IronDelivered: 0, LastDeliveryDay: 0 } &&
            revoked.State.Nations[0].Amount(Resource.Iron) + revoked.State.Vessels[cargo.Id].Hold[(int)Resource.Iron] == 18,
            "Revoking maritime freight access returns the shipment or retains it on board without payment");

        var blockaded = Simulation.Load(rules, transit);
        var convoy = blockaded.State.Vessels[cargo.Id];
        Point berth = destination.Water!.Value;
        for (int i = 0; i < dayTicks * 10 && convoy.Position.DistanceTo(berth) > 9; i++) blockaded.Advance();
        Check(convoy.Moving && convoy.Position.DistanceTo(berth) <= 9, "The loaded convoy approaches the receiving coast");
        var sailor = blockaded.State.Citizens.Values.First(person => person.Nation == 2);
        var patrol = new Vessel { Id = blockaded.State.NextId++, Nation = 2, Kind = VesselKind.Escort, Position = berth,
            Crew = [sailor.Id], Health = rules.Vessels[VesselKind.Escort].Health };
        sailor.Embarked = patrol.Id;
        blockaded.State.Vessels.Add(patrol.Id, patrol);
        Check(blockaded.DeclareWar(2, 0, "Blockade fixture") is null, "A third nation can close the receiving sea lane");
        Advance(blockaded, rules.TickRate * 3);
        Check(blockaded.NavalBlockade(0, berth) && convoy.Hold[(int)Resource.Iron] == 3 &&
            blockaded.State.Treaties[agreement.Id].IronDelivered == 0,
            "The convoy cannot unload or claim payment while the coast is blockaded");
        Sign(blockaded, 2, 0, TreatyKind.WhitePeace);
        Advance(blockaded, rules.TickRate * 2);
        Check(blockaded.State.Treaties[agreement.Id].IronDelivered == 3 && convoy.Hold[(int)Resource.Iron] == 0,
            "The same cargo can be delivered after a third-party ceasefire ends the blockade");

        Building AddPort(int nation, Point shore)
        {
            var port = new Building { Id = stage.State.NextId++, Kind = BuildingKind.Dock, Nation = nation, Position = shore,
                Progress = 1, Health = rules.Buildings[BuildingKind.Dock].Health, Inventory = new float[Nation.ResourceCount] };
            stage.State.Buildings.Add(port.Id, port);
            return port;
        }

        static float BuyerBalances(Simulation run) => run.State.Nations[1].Amount(Resource.Gold) +
            run.State.Citizens.Values.Where(person => person.Nation == 1).Sum(person => person.Wealth);
    }

    private static void MaritimeDispute(Simulation stage, Building source, Building target)
    {
        var rules = stage.Rules;
        // A staged iron works on the far island, watched from a real, navigable berth.
        // Use the same commercial island pair in all branches.
        rules.Conflict.MineRange = 1200;
        int dayTicks = (int)(rules.SecondsPerDay * rules.TickRate);
        var position = Enumerable.Range(0, 32).Select(i => target.Position + Point.Polar(i * MathF.Tau / 32, 9))
            .First(p => stage.Terrain.Walkable(p) && stage.Navigation.Route(stage.State.Nations[0].Capital, p).Count == 0);
        foreach (string branch in new[] { "unarmed", "damaged", "blockade" })
        {
            var sim = Simulation.Load(rules, stage.Save());
            var fleet = sim.State.Nations[0];
            fleet.Computer = true;
            var mine = new Building { Id = sim.State.NextId++, Kind = BuildingKind.IronMine, Nation = 1,
                Position = position,
                Progress = 1, Health = rules.Buildings[BuildingKind.IronMine].Health };
            sim.State.Buildings.Add(mine.Id, mine);
            Arm(sim, 0, 150);
            foreach (var soldier in sim.State.Citizens.Values.Where(person => person.Nation == 0))
                soldier.Rations = 12 * rules.Meal;
            var sailor = sim.State.Citizens.Values.First(c => c.Nation == 0);
            sailor.Unit = null;
            var hull = branch == "unarmed" ? VesselKind.CoastalScout : VesselKind.Escort;
            var ship = new Vessel { Id = sim.State.NextId++, Nation = 0, Kind = hull, HomePort = source.Id,
                Position = sim.Berth(source.Position)!.Value, Crew = [sailor.Id], Health = rules.Vessels[hull].Health };
            sailor.Embarked = ship.Id;
            sim.State.Vessels.Add(ship.Id, ship);
            sim.State.RoadRevision++;
            Advance(sim, dayTicks * 2);
            if (branch == "unarmed")
            {
                Check(fleet.Demand is null, "An unarmed scout cannot threaten a disconnected mine");
                continue;
            }
            Check(fleet.Demand?.Mine == mine.Id, $"A reachable trading port makes negotiation possible. {sim.WarAssessment(0)}");
            if (branch == "damaged") ship.Health *= .25f;
            Advance(sim, dayTicks * rules.Conflict.DemandDays - 1);
            var resumed = Simulation.Load(rules, sim.Save());
            sim.Advance();
            resumed.Advance();
            Check(sim.Save() == resumed.Save(), "Same fleet assessment after a reload on the eve of the deadline");
            if (branch == "damaged")
            {
                Check(!sim.MayFight(0, 1) && fleet.Demand is null, "Losing naval reach cancels the threat");
                continue;
            }
            Check(sim.MayFight(0, 1) && ship.Moving, $"AI should dispatch its own armed ship. {sim.WarAssessment(0)}");
            var war = sim.State.Wars.Values.Single();
            for (int i = 0; i < dayTicks * 14 && war.ObjectiveHeldDays < 2; i++) sim.Advance();
            Check(war.ObjectiveSite == target.Id && war.ObjectiveHeldDays == 2 &&
                sim.NavalBlockade(1, sim.Berth(target.Position)!.Value) &&
                !sim.MineWorkSuspended(1, mine.Position), "A blockade closes the berth without occupying the mine");
            var peace = sim.State.DiplomaticOffers.Values.Single(o => o.Kind == TreatyKind.WhitePeace && o.Status == OfferState.Pending);
            Check(sim.AnswerTreaty(1, peace.Id, true) is null && !sim.MayFight(0, 1) && ship.Moving,
                "Negotiated peace releases the port and recalls the expedition");
        }
    }

    internal static void FloodRelief(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var game = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true, Diplomacy = true, Seasons = true });
        foreach (var nation in game.State.Nations) nation.Computer = false;
        var donor = game.State.Buildings.Values.Single(b => b.Nation == 0);
        var receiver = game.State.Buildings.Values.Single(b => b.Nation == 1);
        var town = game.State.Settlements.Values.Single(t => t.Nation == 1);
        donor.Inventory![(int)Resource.Food] = game.State.Nations[0].Stock[(int)Resource.Food] = 160;
        Sign(game, 1, 0, TreatyKind.FreightAccess, 30);
        var passage = game.State.Treaties.Values.Single(t => t.Kind == TreatyKind.FreightAccess);
        Check(game.SendGrainRelief(0, 1, town.Id) == null, "A legally funded relief shipment");
        var aid = game.State.Treaties.Values.Single(t => t.Kind == TreatyKind.GrainRelief);
        int dayTicks = (int)(rules.SecondsPerDay * rules.TickRate);
        Citizen? carrier = null;
        for (int i = 0; i < dayTicks * 5 && carrier == null; i++)
        {
            game.Advance();
            carrier = game.State.Citizens.Values.FirstOrDefault(c => c.Freight is { Loaded: true } order && order.TreatyId == aid.Id);
        }
        Check(carrier != null && carrier.Cargo == Simulation.ReliefGrain && game.ReliefProgress(2, aid.Id) == null,
            "Relief needs a physical carrier and a private status");
        int person = carrier!.Id;
        int closedUntil = game.Day + 4;
        game.State.Weather.Add(75, new WeatherIncident(75, 1, WeatherHazard.Flood, 1, game.Day, closedUntil,
            game.BuildingEntrance(receiver), .18f, receiver.Id));
        var blocked = Simulation.Load(rules, game.Save());
        Advance(blocked, 24);
        var waiting = blocked.State.Citizens[person];
        Check(waiting.Freight is { WaitingForDepot: true } && waiting.Cargo == Simulation.ReliefGrain &&
            blocked.ReliefProgress(1, aid.Id)?.Contains("Holding") == true &&
            blocked.SendGrainRelief(0, 1, town.Id) != null, "The flood must hold a single real load");
        string interrupted = blocked.Save();
        var revoked = Simulation.Load(rules, interrupted);
        Check(revoked.RevokeTreaty(1, passage.Id), "Close the border while the carrier waits");
        Advance(revoked, 30);
        Check(revoked.State.Citizens[person].Freight == null && revoked.State.Treaties[aid.Id].GrainDelivered == 0,
            "A relief pledge cannot override revoked access");
        foreach (bool divert in new[] { true, false })
        {
            var trip = Simulation.Load(rules, interrupted);
            if (divert)
            {
                var warehouse = Place(trip, 1, BuildingKind.Warehouse);
                warehouse.Settlement = town.Id;
                trip.State.RoadRevision++;
                Advance(trip, 22);
                Check(trip.State.Citizens[person].Freight?.Destination == warehouse.Id &&
                    trip.State.Citizens[person].Cargo == Simulation.ReliefGrain, "Resume with the same grain at a dry depot");
            }
            var copy = Simulation.Load(rules, trip.Save());
            var shipment = trip.State.Treaties[aid.Id];
            for (int i = 0; i < dayTicks * 11 && shipment.Ended == null; i++)
            {
                trip.Advance();
                copy.Advance();
            }
            Check(trip.Save() == copy.Save() && shipment.GrainDelivered == Simulation.ReliefGrain &&
                shipment.Ended.HasValue && (divert ? shipment.Ended < closedUntil : shipment.Ended >= closedUntil) &&
                shipment.NetPrice == 0 && trip.State.History.Count(e => e.Kind == HistoricalEventKind.Relief && e.Subject == town.Id) == 1,
                $"Arrival after flood. Diversion {divert}, day {trip.Day}, delivery {shipment.Ended}, reopening {closedUntil}.");
        }
        Console.WriteLine("Loaded grain, a flooded receiving depot, same-town diversion, revoked access and reopening replay passed.");
    }

    private static void DisasterRelief(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var game = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true, Diplomacy = true, Seasons = true });
        foreach (var faction in game.State.Nations) faction.Computer = false;
        var supplies = game.State.Buildings.Values.Single(site => site.Nation == 0);
        var receiving = game.State.Buildings.Values.Single(site => site.Nation == 1);
        var town = game.State.Settlements.Values.Single(settlement => settlement.Nation == 1);
        receiving.Inventory![(int)Resource.Food] = game.State.Nations[1].Stock[(int)Resource.Food] = 40;
        supplies.Inventory![(int)Resource.Food] = game.State.Nations[0].Stock[(int)Resource.Food] = 150;
        var drought = new WeatherIncident(1, 1, WeatherHazard.Drought, 1, 2, 18, town.Center, .5f, receiving.Id);
        game.State.Weather.Add(drought.Id, drought);
        Sign(game, 1, 0, TreatyKind.FreightAccess, 30);
        var body = game.FoundOrganisation(0, OrganisationKind.RegionalLeague)!;
        var motion = game.SubmitOrganisationMotion(0, body.Id, OrganisationProposal.Relief, 1)!;
        var withheld = Simulation.Load(rules, game.Save());
        Check(withheld.CastOrganisationVote(0, body.Id, motion.Id, false), "The parallel campaign can withhold its relief pledge");
        int dayTicks = (int)(rules.TickRate * rules.SecondsPerDay);
        Treaty? shipment = null;
        for (int i = 0; i < dayTicks * 18 && shipment?.GrainDelivered != Simulation.ReliefGrain; i++)
        {
            game.Advance();
            withheld.Advance();
            shipment ??= game.State.Treaties.Values.FirstOrDefault(treaty => treaty.Kind == TreatyKind.GrainRelief);
        }
        Check(motion.Passed && shipment is { Ended: not null, Tribute: 0, GrainDelivered: Simulation.ReliefGrain } &&
            game.State.History.Count(entry => entry.Kind == HistoricalEventKind.Relief && entry.Subject == town.Id) == 1 &&
            game.LocalStock(receiving, Resource.Food) > withheld.LocalStock(withheld.State.Buildings[receiving.Id], Resource.Food) &&
            game.LocalStock(supplies, Resource.Food) < withheld.LocalStock(withheld.State.Buildings[supplies.Id], Resource.Food) &&
            withheld.State.Treaties.Values.All(treaty => treaty.Kind != TreatyKind.GrainRelief),
            $"A funded vote delivers donated grain to a drought-affected town through an actual freight route. Day {game.Day}, vote {motion.Result}, " +
            $"received {shipment?.GrainDelivered}, stocks {game.LocalStock(receiving, Resource.Food):0.##}/" +
            $"{withheld.LocalStock(withheld.State.Buildings[receiving.Id], Resource.Food):0.##}.");
    }
    private static void RetailPrices(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true, MonetaryEconomy = true });
        var market = Place(world, 0, BuildingKind.Marketplace);
        market.LastStaffedDay = 1;
        market.Inventory = new float[Nation.ResourceCount];
        foreach (var person in world.State.Citizens.Values.Where(c => c.Nation == 0)) person.Wealth = 8;
        world.State.Tick = (long)(rules.SecondsPerDay * rules.TickRate) - 1;
        string start = world.Save();
        MonetaryAccount DayOfSales(float grain, float textiles, bool issue = false)
        {
            var branch = Simulation.Load(rules, start);
            var nation = branch.State.Nations[0];
            var supply = branch.State.Buildings[market.Id].Inventory!;
            nation.Stock[(int)Resource.Food] += supply[(int)Resource.Food] = grain;
            nation.Stock[(int)Resource.Textiles] += supply[(int)Resource.Textiles] = textiles;
            nation.Money.GrainPrice = 1;
            nation.Money.TextilePrice = 1;
            nation.Money.BasketIndex = 45;
            if (issue) Check(branch.IssueEmergencyCurrency(0) is null, "Issue while keeping market stocks constant");
            branch.Advance();
            var change = branch.State.History.SingleOrDefault(e => e.Kind == HistoricalEventKind.MarketPrices && e.Nation == 0);
            Check(textiles == 0 ? change is null : change is not null && change.Value == nation.Money.PriceChange &&
                !branch.KnownHistory(1).Contains(change), "Only completed retail baskets create private price reports");
            return nation.Money;
        }
        var normal = DayOfSales(8, 8);
        var shortage = DayOfSales(2, 8);
        var productive = DayOfSales(8, 24);
        var issued = DayOfSales(8, 8, true);
        var missing = DayOfSales(8, 0);
        Check(normal.BasketIndex > 0 && shortage.GrainPrice > normal.GrainPrice &&
            shortage.TextilePrice == normal.TextilePrice && productive.TextilePrice < normal.TextilePrice &&
            productive.BasketIndex < normal.BasketIndex && issued.GrainPrice > normal.GrainPrice &&
            issued.TextilePrice > normal.TextilePrice && missing.GrainPrice > 0 && missing.BasketIndex is null,
            $"Retail basket must reflect actual sales. Grain {normal.GrainPrice}, cloth {normal.TextilePrice}, shortage {shortage.GrainPrice}, extra supply {productive.TextilePrice}");
    }

    private static void FiscalAndPassage(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with
        {
            Diplomacy = true, LocalStores = true, MonetaryEconomy = true, LivingPopulation = true
        });
        var parent = world.State.Nations[0];
        float offered = parent.Amount(Resource.Gold);
        Check(world.IssueEmergencyCurrency(0) is null && parent.Amount(Resource.Gold) > offered &&
            parent.Money.PricePressure > 1 && world.IssueEmergencyCurrency(0) is not null,
            "Issuing money under fixed output raises price pressure and has a cooldown");
        foreach (var nation in world.State.Nations) nation.Computer = false;
        var home = Place(world, 1, BuildingKind.House);
        home.HousingCapacity = 8;
        Sign(world, 0, 1, TreatyKind.MilitaryAccess);
        var moved = world.State.Citizens.Values.Select(person => person.Id).ToArray();
        string before = world.Save();
        var preview = world.PreviewShelter(0, 1);
        var alternative = world.PreviewShelter(0, 1, 1);
        Check(preview.Problem is null && alternative.Problem is null && alternative.Household != preview.Household &&
            preview.Food == world.RationCapacity * preview.Travellers.Length && world.Save() == before,
            "Reviewing eligible households cannot spend food, book beds or release workers");
        foreach (string change in new[] { "hold", "membership", "room", "access", "supplies" })
        {
            var stale = Simulation.Load(rules, before);
            if (change == "hold") stale.State.Citizens[preview.Travellers[0]].WorkOrder = WorkerOrder.Hold;
            if (change == "membership") stale.State.Citizens[alternative.Travellers[0]].Household = preview.Household;
            if (change == "room")
                foreach (var site in stale.State.Buildings.Values.Where(b => b.Nation == 1)) site.Health = 0;
            if (change == "access") stale.State.Treaties.Values.Single(t => t.Kind == TreatyKind.MilitaryAccess).Ended = stale.Day;
            if (change == "supplies")
            {
                foreach (var site in stale.State.Buildings.Values.Where(b => b.Nation == 0 && b.Inventory is not null))
                    site.Inventory![(int)Resource.Food] = 0;
                stale.State.Nations[0].LegacyReserve[(int)Resource.Food] = 0;
            }
            string atClick = stale.Save();
            Check(stale.ShelterHousehold(0, 1, preview) is not null && stale.Save() == atClick,
                $"Confirmation must reject changed {change} without moving a replacement family or consuming food");
        }
        var chosen = Simulation.Load(rules, before);
        float openingFood = chosen.State.Nations[0].Amount(Resource.Food);
        Check(chosen.ShelterHousehold(0, 1, alternative) is null &&
            chosen.State.Citizens.Values.Where(c => c.Migration is not null).Select(c => c.Id).SequenceEqual(alternative.Travellers) &&
            Math.Abs(openingFood - chosen.State.Nations[0].Amount(Resource.Food) - alternative.Food) < .001f &&
            chosen.ShelterHousehold(0, 1, alternative) is not null,
            "Only the chosen household leaves and packs the quoted amount once");
        Check(world.ShelterHousehold(0, 1, preview) is null, "A real household starts moving after passage and a housing reservation");
        var migrants = world.State.Citizens.Values.Where(person => person.Migration?.AdmittedNation == 1).Select(person => person.Id).ToArray();
        Check(migrants.Length > 0 && migrants.All(id => world.State.Citizens[id].Home == 0 &&
            world.State.Citizens[id].Rations == world.RationCapacity), "Travellers hold the food removed from origin depots");
        var closed = Simulation.Load(rules, world.Save());
        Advance(closed, rules.TickRate);
        foreach (var pass in closed.State.Treaties.Values.Where(t => t.Kind == TreatyKind.MilitaryAccess))
            pass.Ended = closed.Day;
        var returning = Simulation.Load(rules, closed.Save());
        Advance(closed, 4);
        Advance(returning, 4);
        Check(closed.Save() == returning.Save() && migrants.All(id =>
            closed.State.Citizens[id] is { Nation: 0, BirthNation: 0 } citizen &&
            citizen.Migration?.AdmittedNation is null && (citizen.Home != 0 ||
            citizen.Migration is { Reason: "Returning after passage closed" })),
            "A passage closure should interrupt the trip before foreign arrival without removing travellers");
        Advance(closed, (int)(rules.TickRate * rules.SecondsPerDay * 3));
        Check(migrants.All(id => closed.State.Citizens[id] is { Nation: 0, Home: > 0, Migration: null }),
            "Returning households should reach domestic beds and release the foreign reservations");
        Check(closed.State.Nations[0].Departures is null && parent.Departures is null &&
            !closed.KnownHistory(0).Any(e => e.Kind == HistoricalEventKind.Departure),
            "Neither a reservation nor an interrupted journey is emigration");
        var resumed = Simulation.Load(rules, world.Save());
        Advance(world, (int)(rules.TickRate * rules.SecondsPerDay * 4));
        Advance(resumed, (int)(rules.TickRate * rules.SecondsPerDay * 4));
        Check(world.Save() == resumed.Save() && moved.All(world.State.Citizens.ContainsKey) &&
            migrants.All(id => world.State.Citizens[id] is { Nation: 1, BirthNation: 0, Migration: null } person &&
                world.State.Buildings.TryGetValue(person.Home, out var residence) && residence.Nation == 1),
            "Citizenship changes only at arrival and birth origins survive. " + string.Join(", ", migrants.Select(id =>
                world.State.Citizens.TryGetValue(id, out var person) ? $"{id} nation {person.Nation}, home {person.Home}, " +
                    $"moving to {person.Migration?.Destination}, health {person.Health:0.#}" : $"{id} absent")));

        var arrived = Simulation.Load(rules, world.Save());
        Check(arrived.Save() == world.Save() && arrived.KnownArchives(0).Count(c => c.Emigrated) == migrants.Length &&
            migrants.All(id => arrived.KnownArchive(0, id) is { Emigrated: true, Estate: 0, Identity.BirthNation: 0 } file &&
                file.Name == arrived.State.Citizens[id].PersonalName && file.Parent == arrived.State.Citizens[id].Parent &&
                file.Household == arrived.State.Citizens[id].Household && file.Heirs.IsEmpty &&
                arrived.KnownArchive(1, id) is null && arrived.KnownArchive(2, id) is null &&
                arrived.KnownArchive(-1, id) is null && !arrived.State.CitizenArchive.ContainsKey(id) &&
                arrived.KnownHistory(0).Count(e => e.Kind == HistoricalEventKind.Departure && e.Subject == id) == 1 &&
                arrived.KnownHistory(1).Count(e => e.Kind == HistoricalEventKind.Immigration && e.Subject == id) == 1 &&
                !arrived.KnownHistory(0).Any(e => e.Kind == HistoricalEventKind.Immigration && e.Subject == id) &&
                !arrived.KnownHistory(2).Any(e => e.Kind is HistoricalEventKind.Departure or HistoricalEventKind.Immigration && e.Subject == id)),
            "Each emigrant keeps one local family record without a death, an estate or a foreign disclosure");

        int first = migrants[0];
        var departed = arrived.KnownArchive(0, first)!;
        var abroad = arrived.State.Citizens[first];
        abroad.Name = "Later";
        abroad.Belief = abroad.Belief == Belief.TideObservance ? Belief.HearthCircle : Belief.TideObservance;
        abroad.Health = 0;
        abroad.DeathCause = "Death abroad";
        Advance(arrived, rules.TickRate);
        var final = Simulation.Load(rules, arrived.Save());
        Check(final.KnownArchive(1, first) is { Emigrated: false, Cause: "Death abroad" } deceased &&
            deceased.Identity == CitizenIdentity.From(abroad) && final.KnownArchive(-1, first) == deceased &&
            final.KnownArchive(0, first) is { Emigrated: true } earlier && earlier.Name == departed.Name &&
            earlier.Identity == departed.Identity && earlier.Identity != deceased.Identity &&
            final.KnownArchives(0).Single(c => c.Id == first) == earlier &&
            final.KnownArchives(-1).Single(c => c.Id == first) == deceased && final.KnownArchive(2, first) is null,
            "A death abroad must never replace the former country's last known record");

        var snapshot = CampaignSnapshot.Capture(world.State);
        Sign(world, 1, 0, TreatyKind.MilitaryAccess);
        foreach (var person in world.State.Citizens.Values.Where(c => c.Nation == 1))
            person.Hunger = migrants.Contains(person.Id) ? 25 : 0;
        Check(world.ShelterHousehold(1, 0) is null && migrants.All(id => world.State.Citizens[id].Migration?.AdmittedNation == 0),
            "The household can travel back under reciprocal passage");
        // This household had a child after reaching the host. Count the actual
        // travellers on each leg independently, and verify the new family link.
        var returnees = world.State.Citizens.Values.Where(c => c.Migration?.AdmittedNation == 0).ToArray();
        var child = returnees.Single(c => !migrants.Contains(c.Id));
        Check(child.BirthNation == 1 && migrants.Contains(child.Parent) && !child.Adult &&
            world.KnownHistory(1).Any(e => e.Kind == HistoricalEventKind.Birth && e.Subject == child.Id) &&
            !world.KnownHistory(0).Any(e => e.Kind == HistoricalEventKind.Birth && e.Subject == child.Id),
            "A child born abroad travels home with a parent while the host keeps the original birth record");
        Advance(world, (int)(rules.TickRate * rules.SecondsPerDay * 4));
        Check(migrants.All(id => world.State.Citizens[id].Nation == 0 && world.KnownArchive(0, id) is null &&
            world.KnownArchive(1, id) is { Emigrated: true } && snapshot.Nations[0].Departures!.ContainsKey(id)) &&
            !world.KnownArchives(0).Any(c => migrants.Contains(c.Id)) && world.State.Nations[0].Departures is null,
            "A returning household reopens live biographies without altering saved departures or duplicating citizens");
        Check(CampaignRunner.ExpectedPopulation(moved.Length, world.State.History) == world.State.Citizens.Count &&
            CampaignRunner.ExpectedPopulation(moved.Length, final.State.History) == final.State.Citizens.Count,
            "Migrations balance across nations even after return or a death overseas");
        Advance(world, (int)(rules.TickRate * rules.SecondsPerDay * 2));
        var homeSample = world.AtlasSeries(0).Last();
        var hostSample = world.AtlasSeries(1).Last();
        var savedSample = Simulation.Load(rules, world.Save()).AtlasSeries(0).Last();
        Check(homeSample.Day == 11 && homeSample.Emigrants == migrants.Length && homeSample.Immigrants == returnees.Length &&
            hostSample.Immigrants == migrants.Length && hostSample.Emigrants == returnees.Length && hostSample.Births >= 1 &&
            world.State.Citizens[child.Id] is { Nation: 0, BirthNation: 1 } &&
            world.KnownArchive(1, child.Id) is { Emigrated: true, Identity.BirthNation: 1 } &&
            world.AtlasSeries(2).All(s => s.Immigrants == 0 && s.Emigrants == 0) && savedSample == homeSample,
            "Charts count the family as it travelled on each leg and preserve the child's origin across reload");
        Console.WriteLine("Migration, interrupted passage, overseas births, return, death, private archives and charts passed.");
    }

    private static void Mediation(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        foreach (var country in world.State.Nations) country.Computer = false;
        var body = world.FoundOrganisation(0, OrganisationKind.InternationalCongress)!;
        Check(world.SubmitOrganisationMotion(0, body.Id, OrganisationProposal.Mediate, 1) is null,
            "Neutral talks need a real conflict");
        Check(world.DeclareWar(1, 2, "Frontier crossing") is null, "Bilateral dispute for a neutral sponsor");
        var war = world.State.Wars.Values.Single();
        var item = world.SubmitOrganisationMotion(0, body.Id, OrganisationProposal.Mediate, 1, war.Id)!;
        Check(item.MediationWar == war.Id && world.SubmitOrganisationMotion(0, body.Id, OrganisationProposal.Mediate, 2) is null,
            "Only one mediation per war per session");
        int period = (int)(rules.SecondsPerDay * rules.TickRate);
        Advance(world, period * 6 - 1);
        var resumed = Simulation.Load(rules, world.Save());
        world.Advance();
        resumed.Advance();
        Check(item.Passed && world.OpenMediation(body, item) && world.Save() == resumed.Save() &&
            !world.State.DiplomaticOffers.Any() && world.MayFight(1, 2), "A vote may start talks but cannot compel a treaty");
        var saved = world.Save();
        var decline = Simulation.Load(rules, saved);
        Check(decline.AnswerMediation(2, body.Id, item.Id, true) is not null &&
            decline.AnswerMediation(1, body.Id, item.Id, false) is null && decline.MayFight(1, 2) &&
            decline.AnswerMediation(1, body.Id, item.Id, true) is not null, "Only the invited government can open or refuse talks");
        var withdraw = Simulation.Load(rules, saved);
        Check(withdraw.LeaveOrganisation(0, body.Id) && withdraw.AnswerMediation(1, body.Id, item.Id, true) is not null,
            "A sponsor leaving closes the invitation");
        var expiry = Simulation.Load(rules, saved);
        Advance(expiry, period * 6);
        Check(expiry.AnswerMediation(1, body.Id, item.Id, true) is not null && expiry.State.DiplomaticOffers.Count == 0,
            "Expired mediation cannot authorise an offer");
        var ai = Simulation.Load(rules, saved);
        ai.State.Nations[1].Computer = true;
        ai.State.Wars[war.Id].AttackerExhaustion = 100;
        Advance(ai, period);
        Check(ai.State.DiplomaticOffers.Values.Any(o => o.Kind == TreatyKind.WhitePeace && o.Proposer == 1 &&
            o.Receiver == 2), "An exhausted government may open talks");
        Check(resumed.AnswerMediation(1, body.Id, item.Id, true) is null && resumed.MayFight(1, 2) &&
            resumed.AnswerMediation(1, body.Id, item.Id, true) is not null, "The second government must ratify peace independently");
        var offer = resumed.State.DiplomaticOffers.Values.Single();
        Check(offer.Proposer == 1 && offer.Receiver == 2 && offer.Kind == TreatyKind.WhitePeace &&
            resumed.AnswerTreaty(2, offer.Id, true) is null && !resumed.MayFight(1, 2) &&
            resumed.State.Treaties.Values.Single().Expires == resumed.Day + 20,
            "Neutral mediation uses the original belligerents and normal ceasefire");
        var neutral = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        foreach (var country in neutral.State.Nations) country.Computer = false;
        var league = neutral.FoundOrganisation(0, OrganisationKind.RegionalLeague)!;
        neutral.SubmitOrganisationMotion(0, league.Id, OrganisationProposal.Admit, 1);
        Advance(neutral, period * 6);
        Check(neutral.AcceptOrganisationInvitation(1, league.Id) &&
            neutral.DeclareWar(1, 2, "Disputed crossing") is null, "Set up an allied mediator");
        neutral.State.Nations[0].Computer = true;
        Advance(neutral, period * 12);
        Check(league.Motions.Values.Any(m => m.Proposer == 0 && m.Target == 1 && m.MediationWar > 0),
            "An AI delegate should table talks during a prolonged dispute involving a partner");
        Console.WriteLine("Third-party mediation, AI sponsorship, refusal, expiry, AI consent, withdrawal, ratification and reload passed.");
    }

    private static void Organisations(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        foreach (var nation in world.State.Nations) nation.Computer = false;
        var body = world.FoundOrganisation(0, OrganisationKind.RegionalLeague)!;
        Check(body is not null && body.Budget == Simulation.LeagueOpeningCost, "A league starts with contributed gold");
        var admission = world.SubmitOrganisationMotion(0, body!.Id, OrganisationProposal.Admit, 1);
        int dayTicks = (int)(rules.TickRate * rules.SecondsPerDay);
        Advance(world, dayTicks * 6);
        Check(admission?.Passed == true && world.HasOpenInvitation(1, body) && world.AcceptOrganisationInvitation(1, body.Id),
            "Admission requires a session vote and consent");
        var access = Simulation.Load(rules, world.Save());
        var corridor = access.SubmitOrganisationMotion(0, body.Id, OrganisationProposal.Corridor, 1)!;
        Check(access.CastOrganisationVote(1, body.Id, corridor.Id, true), "Member supports a freight corridor");
        Advance(access, dayTicks * 6);
        var offer = access.State.DiplomaticOffers.Values.Single(o => o.Kind == TreatyKind.FreightAccess);
        Check(corridor.Passed && !access.CommercialPassage(1, 0) && access.AnswerTreaty(1, offer.Id, true) is null &&
            access.CommercialPassage(1, 0) && !access.MayUseGate(1, 0) && !access.MayUseGate(0, 1),
            "Freight motions require consent and confer no military passage");
        var joined = access.State.Organisations[body.Id];
        Check(access.LeaveOrganisation(0, body.Id) && access.OrganisationChair(joined) == 1 &&
            access.LeaveOrganisation(1, body.Id) && joined.Dissolved && joined.Budget == 0, "The chair passes to a remaining member until dissolution");
        var leave = Simulation.Load(rules, world.Save());
        Check(leave.LeaveOrganisation(1, body.Id) && !leave.AcceptOrganisationInvitation(1, body.Id),
            "A withdrawn member cannot reuse an old admission vote");
        world.State.Nations[2].Stock[(int)Resource.Iron] = 50;
        Sign(world, 0, 2, TreatyKind.IronSupply, 20, 3);
        var treaty = world.State.Treaties.Values.Single(treaty => treaty.Kind == TreatyKind.IronSupply);
        var sanction = world.SubmitOrganisationMotion(0, body.Id, OrganisationProposal.Sanction, 2)!;
        Check(sanction is not null && world.CastOrganisationVote(1, body.Id, sanction.Id, false), "A member can dissent");
        Advance(world, dayTicks * 6);
        Check(!sanction!.Passed && treaty.IronDelivered > 0, "A tied session leaves actual shipments running");
        var approved = world.SubmitOrganisationMotion(0, body.Id, OrganisationProposal.Sanction, 2)!;
        world.CastOrganisationVote(1, body.Id, approved.Id, true);
        Advance(world, dayTicks * 6);
        Check(approved.Passed && world.State.Treaties.Values.Single(treaty => treaty.Kind == TreatyKind.IronSupply).Ended is null,
            "A sanctions vote suspends delivery without duplicating or destroying the treaty");
        float sent = treaty.IronDelivered;
        var replica = Simulation.Load(rules, world.Save());
        Advance(world, dayTicks);
        Advance(replica, dayTicks);
        Check(treaty.IronDelivered == sent && world.Save() == replica.Save(), "The sanction stops shipment identically after reload");
    }

    private static void MonumentRace(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var world = Simulation.New(rules, 42);
        foreach (var nation in world.State.Nations)
        {
            nation.Computer = false;
            nation.Research.Completed.Add("crop-rotation");
            nation.Stock[(int)Resource.Stone] = 400;
            nation.Stock[(int)Resource.Iron] = 80;
        }
        var contenders = new[] { Place(world, 0, BuildingKind.TerracedReservoir), Place(world, 1, BuildingKind.TerracedReservoir) };
        foreach (var site in contenders)
        {
            site.Progress = .9998f;
            int[] builders = world.State.Citizens.Values.Where(person => person.Nation == site.Nation).Select(person => person.Id).ToArray();
            Check(world.OrderConstruction(site.Nation, builders, site.Id) > 0, "Real builders accept the competing monument projects");
        }
        Advance(world, rules.TickRate * 14);
        Check(world.State.UniqueMonuments.TryGetValue(BuildingKind.TerracedReservoir, out int winner) &&
            world.State.Buildings.Values.Count(site => site.Kind == BuildingKind.TerracedReservoir && site.Health > 0) == 1 &&
            world.State.History.Any(entry => entry.Kind == HistoricalEventKind.Monument && entry.Cause.Contains("returned")) &&
            Simulation.Load(rules, world.Save()).State.UniqueMonuments[BuildingKind.TerracedReservoir] == winner,
            "Only the first completion wins, the losing site is compensated, and the claim survives reload");
        var reservoir = world.State.Buildings[winner];
        int owner = reservoir.Nation;
        var steward = world.State.Nations[owner];
        foreach (var material in rules.Buildings[reservoir.Kind].Cost.Keys) steward.Stock[(int)material] = 1000;
        int[] crew = world.State.Citizens.Values.Where(p => p.Nation == owner).Select(p => p.Id).ToArray();
        reservoir.Health = world.MaxStructureHealth(reservoir) * .45f;
        Check(!world.ActiveMonument(reservoir) && world.StartImprovement(owner, winner, ImprovementKind.Repair) is null &&
            world.OrderConstruction(owner, crew, winner) > 0, "Damaged wonders need a funded repair crew");
        Advance(world, rules.TickRate * 25);
        Check(reservoir.Health > world.MaxStructureHealth(reservoir) * .99f && reservoir.Improvement is null,
            "A real crew restores structural health");
        reservoir.Health = 0;
        Advance(world, rules.TickRate);
        Check(world.State.Ruins.ContainsKey(winner) && world.Rebuild((owner + 1) % 3, winner) is not null &&
            world.Rebuild(owner, winner) is null, "Only the custodian can rebuild the original site");
        int project = world.State.Ruins[winner].RestoredBy;
        Check(world.Cancel(owner, project) && world.State.Ruins[winner].RestoredBy == 0 &&
            world.Place(owner, reservoir.Kind, reservoir.Position, out _), "A cancelled restoration can be restarted on the map");
        var rebuilt = world.State.Buildings[world.State.Ruins[winner].RestoredBy];
        rebuilt.Progress = .9998f;
        Check(world.OrderConstruction(owner, crew, rebuilt.Id) > 0, "Assign the restorers");
        var replay = Simulation.Load(rules, world.Save());
        Advance(world, rules.TickRate * 14);
        Advance(replay, rules.TickRate * 14);
        Check(world.Save() == replay.Save() && rebuilt.Complete && world.State.UniqueMonuments[reservoir.Kind] == rebuilt.Id &&
            world.State.Buildings.Values.Count(site => site.Kind == reservoir.Kind) == 1, "Restoration retains one world claim after reload");
    }

    private static void Weather(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { Seasons = true });
        int duration = (int)(rules.TickRate * rules.SecondsPerDay);
        var hall = world.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var flood = hall.Position + new Point(13, 2);
        world.State.Weather.Add(1, new WeatherIncident(1, 0, WeatherHazard.Flood, 1, 2, 4, flood, .2f, hall.Id));
        var save = world.Save();
        var replica = Simulation.Load(rules, save);
        Check(!world.BlocksMovement(0, flood), "The forecast does not close a route before floodwater arrives");
        var protectedTown = Simulation.Load(rules, save);
        float stone = protectedTown.State.Nations[0].Amount(Resource.Stone);
        Check(protectedTown.PrepareWeather(1, 1) is not null && protectedTown.PrepareWeather(0, 1) is null &&
            protectedTown.PrepareWeather(0, 1) is not null && protectedTown.State.Nations[0].Amount(Resource.Stone) == stone - 12,
            "Only the owner can fund protection and only once");
        var protectedReplay = Simulation.Load(rules, protectedTown.Save());
        var evacuation = Simulation.Load(rules, save);
        var shelter = Place(evacuation, 0, BuildingKind.House);
        shelter.Position = hall.Position + new Point(-14, 0);
        evacuation.State.RoadRevision++;
        var shared = Simulation.Load(rules, evacuation.Save());
        shared.State.Buildings[shelter.Id].HousingCapacity = 2;
        var incoming = shared.State.Citizens.Values.First(person => person.Nation == 1);
        incoming.Migration = new ResidenceMove { Destination = shelter.Id, AdmittedNation = 0 };
        Check(shared.EvacuateWeather(0, 1) == 1 && shared.EvacuateWeather(0, 1) == 0,
            "Repeated warnings must honour a foreign traveller's bed and all reservations from the first warning.");
        incoming.Health = 0;
        Check(shared.EvacuateWeather(0, 1) == 1 && shared.State.Citizens.Values.Count(c =>
            c.Health > 0 && c.Migration?.Destination == shelter.Id) == 2,
            "A missed arrival should free exactly one bed when the next evacuation begins.");
        int evacuated = evacuation.EvacuateWeather(0, 1);
        Check(evacuated > 0 && evacuated <= evacuation.Capacity(shelter) &&
            evacuation.State.Citizens.Values.Count(person => person.Migration?.Destination == shelter.Id) == evacuated,
            "The warning reserves real beds at an unaffected home");
        var travellers = Simulation.Load(rules, evacuation.Save());
        Advance(evacuation, duration * 3);
        Advance(travellers, duration * 3);
        Check(evacuation.Save() == travellers.Save() && evacuation.Residents(shelter.Id) == evacuated,
            "Evacuees complete real journeys after a reload");
        Advance(protectedTown, duration);
        Advance(protectedReplay, duration);
        Advance(world, duration);
        Advance(replica, duration);
        Check(world.BlocksMovement(0, flood) && world.Save() == replica.Save() && world.CropWeather(flood) < 1,
            "The flood blocks a route and reduces crop growth identically after reload");
        var edge = flood + new Point(3.5f, 0);
        Check(protectedReplay.Save() == protectedTown.Save() && protectedTown.BlocksMovement(0, flood) &&
            !protectedTown.BlocksMovement(0, edge) && world.BlocksMovement(0, edge) &&
            protectedTown.CropWeather(flood) > world.CropWeather(flood) &&
            protectedTown.State.Buildings[hall.Id].Health > hall.Health && world.PrepareWeather(0, 1) is not null,
            "The same flood leaves prepared land passable at the edge, with less crop and structural damage");
        Advance(world, duration * 2);
        Check(world.State.Weather.Count == 0 && !world.BlocksMovement(0, flood) &&
            world.State.History.Count(e => e.Kind == HistoricalEventKind.Weather) == 2,
            "Floodwaters recede and restore the route once");
        Advance(world, duration * 3);
        Check(world.CurrentSeason == Season.Summer && world.DaysToNextSeason == 6, "Seasons follow the 24-day public calendar");
    }

    private static void Intelligence(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        var agent = world.State.Citizens.Values.First(c => c.Nation == 0);
        float treasury = world.State.Nations[0].Amount(Resource.Gold);
        Check(world.SendIntelligenceMission(0, 1, agent.Id, ReportSubject.Forces) is null &&
            world.State.Nations[0].Amount(Resource.Gold) == treasury - Simulation.IntelligenceCost &&
            !world.CanOrder(agent, 0), "A mission uses real travel, money, and a civilian");
        var replica = Simulation.Load(rules, world.Save());
        int ticks = (int)(rules.TickRate * rules.SecondsPerDay * 12);
        Advance(world, ticks);
        Advance(replica, ticks);
        var mission = world.State.Missions.Values.Single();
        Check(world.Save() == replica.Save() && mission.Stage is MissionStage.Delivered or MissionStage.Detected &&
            agent.AgentMission == 0 && !agent.Reserved && (mission.Report is null || mission.Report is { Confidence: < 1 }),
            $"The agent returns and yields the same bounded outcome after reload. Stage {mission.Stage}");
        Check(world.FundCounterWatch(0) is not null, "Counterintelligence needs a staffed post");
        var post = Place(world, 0, BuildingKind.CivicOffice);
        agent.Position = world.BuildingEntrance(post);
        agent.Workplace = post.Id;
        agent.Activity = Activity.Working;
        var station = Simulation.Load(rules, world.Save());
        float funds = station.State.Nations[0].Amount(Resource.Gold);
        Check(station.FundCounterWatch(0) is null && station.FundCounterWatch(0) is not null &&
            station.State.Nations[0].Amount(Resource.Gold) == funds - Simulation.CounterWatchCost,
            "A paid watch only charges once");
        station.State.Missions.Clear();
        bool intercepted = false;
        string watched = station.Save();
        for (int trial = 1; trial <= 24 && !intercepted; trial++)
        {
            var guard = Simulation.Load(rules, watched);
            var control = Simulation.Load(rules, watched);
            control.State.Nations[0].CounterWatchUntil = 0;
            float trust = guard.Attitude(0, 1).Trust;
            foreach (var run in new[] { guard, control })
            {
                var visitor = run.State.Citizens.Values.First(person => person.Nation == 1 && run.CanOrder(person, 1));
                visitor.Reserved = true;
                visitor.AgentMission = trial;
                visitor.Position = run.BuildingEntrance(post);
                visitor.Path.Clear();
                visitor.Waypoint = 0;
                var observer = run.State.Citizens[agent.Id];
                observer.NextAction = run.Time + 3;
                run.State.Missions.Add(trial, new IntelligenceMission { Id = trial, Agent = visitor.Id, Nation = 1, Target = 0,
                    Site = post.Id, Subject = ReportSubject.Forces, Objective = visitor.Position, ReadyDay = run.Day,
                    ReturnTo = run.State.Nations[1].Capital, Stage = MissionStage.Observing });
                Advance(run, rules.TickRate);
            }
            intercepted = guard.State.Missions[trial] is { ReturnOutcome: MissionStage.Detected, Report: null } &&
                control.State.Missions[trial].Report is not null && guard.Attitude(0, 1).Trust < trust;
        }
        Check(intercepted, "A staffed local watch can intercept a mission, withhold the report and reduce trust");
        foreach (int id in new[] { 1, 2, 3 })
            station.State.Missions.Add(id, new IntelligenceMission { Id = id, Nation = 0, Target = 1, Site = mission.Site,
                Stage = id == 3 ? MissionStage.Returning : MissionStage.Delivered,
                Report = new IntelligenceReport(ReportSubject.Forces, 1, station.Day - (id == 2 ? 1 : 0),
                    id * 4, id * 4 + 1, .7f, "Watchtower") });
        var estimates = Simulation.Load(rules, station.Save());
        Check(estimates.CurrentMilitaryReport(0, 1) is { Lower: 4, Upper: 9, Confidence: < .5f } &&
            estimates.CurrentMilitaryReport(2, 1) is null, "Conflicting local evidence widens the range without revealing undelivered reports");
        estimates.State.Tick += (long)((Simulation.ReportLifetime + 1) * rules.TickRate * rules.SecondsPerDay);
        Check(estimates.CurrentMilitaryReport(0, 1) is null, "Stale observations cannot guide military decisions");
    }
    private static void CommunityLearning(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var game = Simulation.New(rules, 42, world: new WorldSettings(LivingPopulation: true, LocalStores: true));
        var town = game.State.Settlements.Values.Single(t => t.Nation == 0);
        var market = Place(game, 0, BuildingKind.Marketplace);
        market.Settlement = town.Id;
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var mentor = people[0];
        var pupil = people[1];
        var neighbour = people[2];
        foreach (var person in people)
        {
            person.Position = game.BuildingEntrance(market);
            person.Home = town.AnchorBuilding;
            person.Culture = Culture.Vale;
            person.Happiness = 76;
            person.Hunger = 0;
        }
        pupil.Culture = neighbour.Culture = Culture.Heath;
        pupil.Household = mentor.Household;
        neighbour.Family = pupil.Family;
        var before = game.Save();
        var report = game.InspectCommunity(0, town.Id)!;
        Check(game.InspectCommunity(1, town.Id) is null && game.InspectCommunity(-1, town.Id) is not null &&
            game.Save() == before && report.Students.Single(p => p.Citizen == pupil.Id).Mentor == mentor.Id &&
            report.Students.Single(p => p.Citizen == neighbour.Id).DailyGain == 0,
            "Community preview must respect the viewer, household IDs and shared homes.");
        game.ReviewCommunities();
        Check(pupil.Integration > 0 && neighbour.Integration == 0, "A shared surname or town hall is insufficient.");
        mentor.Embarked = 999;
        Check(game.InspectCommunity(0, town.Id)!.Students.All(p => p.DailyGain == 0),
            "An absent mentor cannot teach.");
        mentor.Embarked = 0;
        town.Accounts = new TownAccounts { Incoming = new() { [Resource.Food] = 5 } };
        var trader = people[3];
        trader.Workplace = market.Id;
        trader.Activity = Activity.Working;
        var active = Simulation.Load(rules, game.Save());
        Check(!active.InspectCommunity(0, town.Id)!.MarketExchange, "Wait for a closed day of actual trade.");
        active.State.Settlements[town.Id].Accounts!.CloseDay();
        var trade = active.InspectCommunity(0, town.Id)!;
        Check(trade.MarketExchange && trade.Students.All(p => p.DailyGain > 0) &&
            trade.Students.Single(p => p.Citizen == pupil.Id).DailyGain > report.Students.Single(p => p.Citizen == pupil.Id).DailyGain,
            "Trade requires a staffed market and a completed shipment.");
        active.State.Citizens[trader.Id].Activity = Activity.Idle;
        Check(!active.InspectCommunity(0, town.Id)!.MarketExchange, "An empty market cannot host an exchange.");
        active.State.Citizens[trader.Id].Activity = Activity.Working;
        active.State.Citizens[neighbour.Id].Hunger = 42;
        var learner = active.State.Citizens[pupil.Id];
        learner.Integration = .96f;
        var copy = Simulation.Load(rules, active.Save());
        active.ReviewCommunities();
        copy.ReviewCommunities();
        Check(active.Save() == copy.Save() && learner.CommunityCulture == Culture.Vale &&
            learner.Culture == Culture.Heath && active.State.Citizens[neighbour.Id].Integration == 0,
            "Real trade, hunger, bilingual identity and reload.");
        Check(active.KnownHistory(0).Count(e => e.Kind == HistoricalEventKind.Community && e.Subject == learner.Id) == 1 &&
            !active.KnownHistory(1).Any(e => e.Kind == HistoricalEventKind.Community && e.Subject == learner.Id),
            "Learning should appear once and only in known history.");
        Console.WriteLine("Community learning verified household, market, hunger, privacy and daily reload.");
    }

    private static void CommunityMeetings(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { LivingPopulation = true });
        var town = world.State.Settlements.Values.Single(t => t.Nation == 0);
        var house = Place(world, 0, BuildingKind.MeetingHouse);
        house.Settlement = town.Id;
        var people = world.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        for (int i = 0; i < people.Length; i++)
        {
            var local = people[i];
            local.Position = world.BuildingEntrance(house);
            local.Home = town.AnchorBuilding;
            local.Hunger = 0;
            local.Happiness = 82;
            local.Belief = (Belief)(i % 4);
            local.Culture = i == 1 ? Culture.Orchard : Culture.Vale;
        }
        Check(!world.SetCommunityProgramme(1, town.Id, CommunityProgramme.LanguageClasses) &&
            world.SetCommunityProgramme(0, town.Id, CommunityProgramme.LanguageClasses), "Only local authorities set meeting priorities");
        world.ReviewCommunities();
        Check(town.LastGathering is null, "An empty meeting house cannot host classes");
        people[0].Workplace = house.Id;
        people[0].Activity = Activity.Working;
        world = Simulation.Load(rules, world.Save());
        town = world.State.Settlements[town.Id];
        var pupil = world.State.Citizens[people[1].Id];
        pupil.Integration = .93f;
        var control = Simulation.Load(rules, world.Save());
        control.SetCommunityProgramme(0, town.Id, CommunityProgramme.OpenForum);
        control.ReviewCommunities();
        var replay = Simulation.Load(rules, world.Save());
        world.ReviewCommunities();
        replay.ReviewCommunities();
        Check(world.Save() == replay.Save() && town.LastGathering is { Learners: 1 } &&
            pupil.CommunityCulture == Culture.Vale && pupil.Culture == Culture.Orchard &&
            control.State.Citizens[pupil.Id].CommunityCulture is null,
            $"Staffed classes preserve origins. Meeting {town.LastGathering}, class {pupil.Integration}, forum {control.State.Citizens[pupil.Id].Integration}");
        var languages = Simulation.Load(rules, world.Save());
        var classList = people.Select(c => languages.State.Citizens[c.Id]).ToArray();
        var newcomer = classList[1];
        var helper = classList[2];
        foreach (var member in classList)
        {
            member.Household = member.Id;
            if (member != newcomer) member.Culture = Culture.Heath;
        }
        helper.Culture = Culture.Vale;
        helper.CommunityCulture = Culture.Heath;
        classList[3].Culture = Culture.Vale;
        var unmodified = languages.Save();
        var classPlan = languages.InspectCommunity(0, town.Id)!;
        var study = classPlan.Students.Single(s => s.Citizen == newcomer.Id);
        Check(languages.Save() == unmodified && study.Interpreter == helper.Id && study.Progress == 0 &&
            classPlan.Students.Count(s => s.Interpreter != 0) == 1 &&
            classPlan.Students.Single(s => s.Interpreter == 0).DailyGain < study.DailyGain,
            "A bilingual volunteer can help one student. Prior language progress cannot be reused");
        helper.Reserved = true;
        Check(languages.InspectCommunity(0, town.Id)!.Students.All(s => s.Interpreter == 0), "Reserved recruits cannot interpret");
        helper.Reserved = false;
        int steps = 0;
        while (steps++ < 5) languages.ReviewCommunities();
        Check(newcomer.Integration is > 0 and < 1 && newcomer.LearningLanguage == Culture.Heath && !newcomer.Speaks(Culture.Heath),
            "The third language needs its own study");
        var lessons = Simulation.Load(rules, languages.Save());
        for (int i = 0; i < 12; i++)
        {
            languages.ReviewCommunities();
            lessons.ReviewCommunities();
        }
        var census = languages.Census(0, 0, town.Id)!;
        Check(languages.Save() == lessons.Save() && newcomer.Speaks(Culture.Orchard) && newcomer.Speaks(Culture.Vale) &&
            newcomer.Speaks(Culture.Heath) && newcomer.FurtherLanguages!.Length == 1 &&
            CitizenIdentity.From(newcomer).FurtherLanguages.Single() == Culture.Heath &&
            census.FurtherSpeakers[(int)Culture.Heath] == 1 && census.Population == classList.Length &&
            languages.Census(0, 0)!.FurtherSpeakers.SequenceEqual(census.FurtherSpeakers) &&
            languages.Census(1, 0) == null && languages.InspectCommunity(0, town.Id)!.Students.Length == 0,
            "Further study, census, privacy and prior languages after replay");
        Console.WriteLine("Further languages, household mentors and one interpreter per learner passed.");
        world.SetCommunityProgramme(0, town.Id, CommunityProgramme.GuestSpeakers);
        var speakers = new HashSet<Belief>();
        int daily = (int)(rules.TickRate * rules.SecondsPerDay);
        foreach (var person in people) world.State.Citizens[person.Id].Happiness = 60;
        for (int day = 0; day < 4; day++)
        {
            world.State.Tick += daily;
            world.ReviewCommunities();
            if (town.LastGathering?.Speaker is Belief speaker) speakers.Add(speaker);
        }
        Check(speakers.Count == 4, "Every belief and unaffiliated residents must have a turn");
        world.State.Tick += daily;
        world.SetCommunityProgramme(0, town.Id, CommunityProgramme.SharedMeals);
        foreach (var person in people) world.State.Citizens[person.Id].Hunger = 50;
        float food = world.State.Nations[0].Amount(Resource.Food);
        world.ReviewCommunities();
        Check(town.LastGathering is { Served: 4 } &&
            Math.Abs(food - world.State.Nations[0].Amount(Resource.Food) - 2 * rules.Meal) < .001f,
            "Meals use food already in stores and have limited seats");
    }

    private static void HarvestRecovery(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        rules.StartingCitizens = 60;
        var game = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        var nation = game.State.Nations[0];
        nation.Computer = true;
        var field = Place(game, 0, BuildingKind.Farm);
        field.CropStock = rules.Buildings[field.Kind].Crops;
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        people[0].WorkOrder = WorkerOrder.Hold;
        nation.Stock[(int)Resource.Food] = 20;
        game.State.Tick = rules.TickRate * 4 - 1;
        game.Advance();
        var helpers = people.Where(person => person.HarvestShiftEnds > 0).ToArray();
        Check(helpers.Length is > 0 and <= 4 && helpers.All(person => person.GatherTarget?.Farm == field.Id) &&
            people[0].WorkOrder == WorkerOrder.Hold, "Emergency harvesters use spare labour and respect direct orders");
        var restored = Simulation.Load(rules, game.Save());
        Advance(game, rules.TickRate * 4);
        Advance(restored, rules.TickRate * 4);
        Check(game.Save() == restored.Save(), "Harvest shifts resume deterministically");
        nation.Stock[(int)Resource.Food] = 500;
        Advance(game, rules.TickRate * 22);
        Check(helpers.All(person => person.HarvestShiftEnds == 0) && people[0].WorkOrder == WorkerOrder.Hold,
            "Temporary shifts release helpers after real deliveries or reserve recovery");
    }

    private static void CapitalStrike(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        rules.StartingCitizens = 10;
        var start = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        var parent = start.State.Nations[0];
        var original = parent.Profile!;
        var seat = start.State.Settlements.Values.Single(town => town.Nation == 0 && town.Capital);
        var citizens = start.State.Citizens.Values.Where(person => person.Nation == 0).ToArray();
        var workers = citizens.Where(person => person.Id != parent.Leader!.Citizen).Take(4).ToArray();
        var guards = citizens.Except(workers).Where(person => person.Id != parent.Leader!.Citizen).Take(3).ToArray();
        foreach (var person in citizens)
        {
            person.Happiness = 6;
            person.Hunger = 88;
            person.Home = seat.AnchorBuilding;
        }
        foreach (var worker in workers)
        {
            worker.Workplace = seat.AnchorBuilding;
            worker.StrikeUntilDay = 6;
        }
        foreach (var guard in guards)
        {
            guard.Unit = UnitKind.Infantry;
            guard.Health = rules.Units[UnitKind.Infantry].Health;
            guard.ServiceDays = guard.Id;
        }
        seat.Loyalty = 10;
        seat.Labour = new LabourDispute { Stage = LabourStage.Strike, SinceDay = 2, Pressure = 85, PressureDays = 6,
            Signers = workers.Select(person => person.Id).ToArray() };
        int dayTicks = (int)(rules.SecondsPerDay * rules.TickRate);
        start.State.Tick = dayTicks - 1;
        start.Advance();
        Check(seat.Challenge is { CoupRisk: true, Resolution: null }, $"A sustained strike warns before a coup. {seat.Challenge}, {seat.Labour.Stage}");
        string crisis = start.Save();
        var ballot = Simulation.Load(rules, crisis);
        Check(ballot.CallConfidenceBallot(1, seat.Id) is not null && ballot.CallConfidenceBallot(0, seat.Id) is null &&
            ballot.CallConfidenceBallot(0, seat.Id) is not null && ballot.State.Nations[0].Leader?.Citizen != parent.Leader?.Citizen &&
            ballot.State.Nations[0].Profile!.Government == original.Government &&
            workers.All(worker => ballot.State.Citizens[worker.Id].StrikeUntilDay <= ballot.Day),
            "An extraordinary civilian ballot ends the stoppage once and preserves the government");
        var paid = Simulation.Load(rules, crisis);
        Check(paid.NegotiateLabourRelief(0, seat.Id) is null && paid.State.Settlements[seat.Id].Challenge?.Resolution is not null &&
            paid.State.Nations[0].Leader == parent.Leader, "Paying relief settles the challenge without replacing the leader");
        foreach (bool military in new[] { true, false })
        {
            var game = Simulation.Load(rules, crisis);
            var capital = game.State.Settlements[seat.Id];
            if (!military)
                foreach (var guard in guards) game.State.Citizens[guard.Id].Position = capital.Center + new Point(40, 0);
            game.State.Tick = (capital.Challenge!.ReviewDay - 1) * dayTicks - 1;
            game.State.LastDay = capital.Challenge.ReviewDay - 1;
            var replica = Simulation.Load(rules, game.Save());
            game.Advance();
            replica.Advance();
            var state = game.State.Nations[0];
            Government expected = military ? Government.Directorate : Government.Commonwealth;
            Check(game.Save() == replica.Save() && state.Profile!.Government == expected &&
                state.Profile.Architecture == original.Architecture && state.Profile.Name == original.Name &&
                state.Leader is Office winner && guards.Any(guard => guard.Id == winner.Citizen) == military &&
                capital.Challenge.Resolution is not null && game.State.Citizens.Count == start.State.Citizens.Count &&
                game.Policy(0).Government == rules.Nations.Governments[expected],
                $"Regime transition should use present forces and real voters. {capital.Challenge}, {state.Profile!.Government}, {state.Leader}");
            Check(Simulation.Load(rules, game.Save()).Save() == game.Save(), "The new leadership and policy persist");
        }
    }

    private static void Independence(string balance, string nations)
    {
        var rules = Balance.Read(balance, nations);
        rules.StartingCitizens = 10;
        var world = Simulation.New(rules, 2412, world: new WorldSettings(MapSize.Huge, 20, Reconnaissance: true,
            LocalStores: true, Diplomacy: true, MonetaryEconomy: true));
        var office = Place(world, 0, BuildingKind.CivicOffice);
        var warehouse = Place(world, 0, BuildingKind.Warehouse);
        var house = Place(world, 0, BuildingKind.House);
        Point seat = world.State.Nations[0].Capital;
        Point outpost = Enumerable.Range(0, 48).Select(i => seat + Point.Polar(i * 2.399963f, 54))
            .First(point => world.Terrain.Walkable(point) && world.Terrain.Walkable(point + new Point(8, 0)) &&
                world.Terrain.Walkable(point + new Point(-8, 0)));
        office.Position = outpost;
        house.Position = outpost + new Point(8, 0);
        warehouse.Position = outpost + new Point(-8, 0);
        house.HousingCapacity = 8;
        var voters = world.State.Citizens.Values.Where(person => person.Nation == 0).TakeLast(5).ToArray();
        var leader = voters[0];
        int id = world.State.NextSettlementId++;
        var town = new Settlement { Id = id, Name = "Frontier Commons", Nation = 0, Center = office.Position, AnchorBuilding = office.Id,
            Residents = 5, Tier = SettlementTier.Town, Governor = new Office(leader.Id, leader.Name, 1, 0, 1, "Fixture governor"),
            Movement = new RegionalMovement(leader.Id, leader.Name, 1, 1, 4, 5, MovementStage.Referendum),
            Labour = new LabourDispute { Stage = LabourStage.Strike, Signers = voters.Select(worker => worker.Id).ToArray(),
                AutonomyRequest = new AutonomyPetition(leader.Id, leader.Name, 1, .8f) } };
        world.State.Settlements.Add(id, town);
        foreach (var building in new[] { office, warehouse, house }) building.Settlement = id;
        foreach (var person in voters) person.Home = house.Id;
        warehouse.Inventory = new float[Nation.ResourceCount];
        warehouse.Inventory[(int)Resource.Iron] = 11;
        world.State.Nations[0].Stock[(int)Resource.Iron] += 11;
        var baseline = world.Save();
        SplitTransport(Simulation.Load(rules, baseline), id, voters.Select(voter => voter.Id).ToArray());
        var custody = Simulation.Load(rules, baseline);
        var hall = new Building { Id = custody.State.NextId++, Nation = 0, Settlement = id,
            Position = town.Center + new Point(0, -10), Kind = BuildingKind.HallOfRecords,
            Health = rules.Buildings[BuildingKind.HallOfRecords].Health, Progress = 1, MonumentPaidDay = custody.Day };
        custody.State.Buildings.Add(hall.Id, hall);
        int lost = custody.State.NextId++;
        custody.State.Ruins[lost] = new RuinedSite(lost, 0, BuildingKind.MeridianObservatory, town.Center + new Point(0, 10),
            custody.Day, custody.State.Nations[0].Profile!.Architecture, 1) { Settlement = id };
        custody.State.UniqueMonuments[BuildingKind.MeridianObservatory] = lost;
        Check(custody.RecogniseIndependence(0, id) is null && hall.Nation == 20 && hall.MonumentPaidDay == 0 &&
            custody.State.Ruins[lost].Nation == 20 && custody.Rebuild(0, lost) is not null &&
            custody.State.History.Any(e => e.Kind == HistoricalEventKind.Monument && e.Subject == hall.Id && e.Nation == 20) &&
            Simulation.Load(rules, custody.Save()).State.UniqueMonuments[BuildingKind.MeridianObservatory] == lost,
            "Independence transfers ruin rights without inheriting prepaid upkeep or duplicating the world claim");
        var concession = Simulation.Load(rules, baseline);
        Check(concession.GrantFoodCharter(0, id) is null && concession.State.Nations.Count == 20 &&
            concession.State.Settlements[id].Movement?.Stage == MovementStage.Conceded &&
            !concession.SetLocalPriority(0, id, LocalPriority.Defence), "The same dispute can end through a real local concession");

        var rich = Simulation.Load(rules, baseline);
        rich.State.Nations[0].SetTreasury(4_719_027.108);
        Check(rich.RecogniseIndependence(0, id) is null, "Treasury split requires a legal referendum");
        var richReload = Simulation.Load(rules, rich.Save());
        Check(Math.Abs(richReload.State.Nations[0].Treasury + richReload.State.Nations[20].Treasury - 4_719_027.108) < .000001,
            "An independence settlement must preserve the fractional treasury across both nations and a save");

        var separation = Simulation.Load(rules, baseline);
        float gold = separation.State.Nations[0].Amount(Resource.Gold);
        int people = separation.State.Citizens.Count;
        Check(separation.RecogniseIndependence(0, id) is null && separation.State.Nations.Count == 21,
            "A recognised referendum can found a 21st government");
        var next = separation.State.Nations[20];
        Check(next.OriginNation == 0 && next.Leader is not null && separation.State.Citizens.Count == people &&
            separation.Population(20) == 5 && separation.State.Buildings[warehouse.Id].Nation == 20 &&
            separation.LocalStock(separation.State.Buildings[warehouse.Id], Resource.Iron) == 11 &&
            next.Amount(Resource.Iron) == 11 &&
            Math.Abs(next.Amount(Resource.Gold) + separation.State.Nations[0].Amount(Resource.Gold) - gold) < .001f,
            "The new state inherits real residents, property, inventory and its share of the treasury");
        Check(separation.Standing(20).Status == NationStatus.Sovereign, "The completed civic seat serves as the successor's capital");
        var saved = separation.Save();
        var loaded = Simulation.Load(rules, saved);
        Check(loaded.Save() == saved && loaded.State.Atlas[0].Nations.Length == 20 &&
            loaded.State.Settlements[id].Movement?.Successor == 20, "Founder-era maps and IDs survive split reload");
        Advance(separation, rules.TickRate * 5);
        Advance(loaded, rules.TickRate * 5);
        Check(separation.Save() == loaded.Save(), "A 21-nation campaign continues deterministically");
        Check(loaded.PopulationSurvey(-1, PopulationMap.Present).Count() ==
            loaded.State.Citizens.Values.Count(person => person.Health > 0) &&
            loaded.PopulationSurvey(20, PopulationMap.Residents).Count() <= loaded.Population(20),
            "The overlay counts each visible person once and never reveals foreign home assignments");

        var returning = Simulation.Load(rules, saved);
        var reject = returning.ProposeTreaty(0, 20, TreatyKind.Reintegration).Offer;
        returning.State.Relations["0/20"] = new Relation { Trust = -60, Grievance = 50 };
        returning.State.Relations["20/0"] = new Relation { Trust = -60, Grievance = 50 };
        Check(reject is not null && returning.AnswerTreaty(20, reject.Id, true) is not null &&
            reject.Status == OfferState.Rejected && returning.Population(20) == 5,
            "Governments cannot waive the two votes required for reunification");
        returning.State.Relations["0/20"] = new Relation { Trust = 80 };
        returning.State.Relations["20/0"] = new Relation { Trust = 80 };
        returning.State.Nations[20].Intel.Nations.Add(2);
        returning.State.Nations[2].Intel.Nations.Add(20);
        Sign(returning, 20, 2, TreatyKind.MilitaryAccess);
        returning.State.Relations["2/20"] = new Relation { Trust = 25 };
        Check(returning.RequestReserveLoan(20, 2) is null, "A third country's actual reserve loan can survive reunification");
        var former = returning.State.Nations[20];
        var parentNation = returning.State.Nations[0];
        float reunitedGold = former.Amount(Resource.Gold) + parentNation.Amount(Resource.Gold);
        var households = returning.State.Citizens.Values.Where(person => person.Nation == 20)
            .ToDictionary(person => person.Id, person => (person.Household, person.BirthNation, person.Culture, person.Wealth));
        var reunification = returning.ProposeTreaty(0, 20, TreatyKind.Reintegration).Offer;
        Check(reunification is not null, "A recognised successor can receive an offer to reunite");
        var beforeRatification = Simulation.Load(rules, returning.Save());
        Check(returning.AnswerTreaty(20, reunification!.Id, true) is null &&
            beforeRatification.AnswerTreaty(20, reunification.Id, true) is null && beforeRatification.Save() == returning.Save() &&
            returning.Standing(20).Status == NationStatus.Absorbed && returning.State.Nations.Count == 21 &&
            former.AbsorbedBy == 0 && returning.Population(0) == 10 && returning.State.Citizens.Count == people &&
            returning.State.Atlas[0].Nations.Length == 20 && returning.State.Settlements[id].Nation == 0 &&
            returning.State.Buildings[warehouse.Id].Nation == 0 && returning.LocalStock(returning.State.Buildings[warehouse.Id], Resource.Iron) == 11 &&
            Math.Abs(parentNation.Amount(Resource.Gold) - reunitedGold) < .001f && former.Amount(Resource.Gold) == 0 &&
            parentNation.Money is { Creditor: 2, Principal: 20 } && former.Money.Principal == 0 &&
            returning.State.Treaties.Values.All(treaty => treaty.Ended.HasValue || treaty.Proposer != 20 && treaty.Receiver != 20) &&
            households.All(pair => returning.State.Citizens[pair.Key] is { Nation: 0 } resident &&
                (resident.Household, resident.BirthNation, resident.Culture, resident.Wealth) == pair.Value),
            "Ratified reintegration keeps identities and campaign IDs, transfers real property and savings once, and retires former treaties");
        var afterRatification = Simulation.Load(rules, returning.Save());
        Advance(returning, (int)(rules.TickRate * rules.SecondsPerDay));
        Advance(afterRatification, (int)(rules.TickRate * rules.SecondsPerDay));
        Check(returning.Save() == afterRatification.Save() && returning.Standing(20).Status == NationStatus.Absorbed &&
            returning.State.History.Count(entry => entry.Kind == HistoricalEventKind.Reintegration && entry.Subject == 20) == 1 &&
            !returning.State.History.Any(entry => entry.Kind == HistoricalEventKind.PopulationFailure && entry.Nation == 20),
            "Reload keeps a reunified nation in the historical record without creating a population-failure story");

        var negotiated = Simulation.Load(rules, baseline);
        var receiver = negotiated.State.Nations[1];
        negotiated.State.Nations[0].Intel.Nations.Add(1);
        receiver.Intel.Nations.Add(0);
        var outgoing = negotiated.State.Nations[0];
        float totalGold = outgoing.Amount(Resource.Gold) + receiver.Amount(Resource.Gold);
        Check(negotiated.DeclareWar(0, 1, "Legal transfer fixture") is null, "Both countries can enter a dispute before signing peace");
        var siege = Simulation.Load(rules, negotiated.Save());
        var held = siege.State.Settlements[id];
        held.OccupyingNation = 1;
        held.OccupationDays = 3;
        var guards = siege.State.Citizens.Values.Where(c => c.Nation == 1).Take(3).ToArray();
        for (int i = 0; i < guards.Length; i++)
        {
            guards[i].Unit = UnitKind.Infantry;
            guards[i].Position = held.Center + new Point((i - 1) * 1.6f, 4);
            guards[i].Order = Order.Hold;
            guards[i].Stance = SoldierStance.Passive;
            guards[i].Rations = 4;
        }
        Advance(siege, rules.TickRate);
        float provision = guards[0].Rations;
        guards[0].Rations = 0;
        Check(siege.SurrenderTerms(1, id) is null, "Three unsupported positions are not a supplied siege.");
        guards[0].Rations = provision;
        Check(siege.SurrenderTerms(1, id) is { Surrender: true, CedingNation: 0, ProtectLocalFood: true } &&
            siege.DemandSurrender(1, id) is null, "Visible, supplied siege permits conditional territorial surrender.");
        int surrenderId = siege.State.DiplomaticOffers.Values.Single(o => o.SettlementTerms is { Surrender: true }).Id;
        var agreed = Simulation.Load(rules, siege.Save());
        Check(agreed.AnswerTreaty(0, surrenderId, true) is null && agreed.State.Settlements[id].Nation == 1 &&
            agreed.Population(1) == 15 && agreed.State.Settlements[id].FoodCharterDay == agreed.Day &&
            agreed.LocalStock(agreed.State.Buildings[warehouse.Id], Resource.Iron) == 11 &&
            agreed.State.Citizens.Count == people && agreed.AnswerTreaty(0, surrenderId, true) is not null,
            "Signed surrender must transfer the occupied town and local stock once.");
        Console.WriteLine("Territorial surrender transferred five residents and preserved warehouse stock after reload.");
        var terms = new SettlementPeaceTerms(id, Demilitarise: true, ProtectLocalFood: true, CedingNation: 0);
        var proposal = negotiated.ProposeTreaty(0, 1, TreatyKind.WhitePeace, tribute: 5, settlementTerms: terms);
        Check(proposal.Offer is not null && negotiated.State.Settlements[id].Nation == 0,
            "An unsigned treaty does not change legal ownership");
        int offerId = proposal.Offer!.Id;
        // Take the snapshot after the poll. Both branches need the same
        // serialized election data, but only the live branch should have
        // the in-memory population counts when the transfer is ratified.
        negotiated.VerifyPolicyCensus();
        var pending = Simulation.Load(rules, negotiated.Save());
        Check(negotiated.AnswerTreaty(1, offerId, true) is null && pending.AnswerTreaty(1, offerId, true) is null &&
            negotiated.Save() == pending.Save() && negotiated.State.Settlements[id].Nation == 1 &&
            negotiated.State.Settlements[id].FoodCharterDay == negotiated.Day && negotiated.Population(1) == 15 &&
            negotiated.State.Buildings[warehouse.Id].Nation == 1 && negotiated.LocalStock(negotiated.State.Buildings[warehouse.Id], Resource.Iron) == 11 &&
            negotiated.State.Citizens.Count == people && Math.Abs(outgoing.Amount(Resource.Gold) + receiver.Amount(Resource.Gold) - totalGold) < .001f &&
            negotiated.AnswerTreaty(1, offerId, true) is not null,
            "Bilateral ratification transfers the town, households and physical stock once, including after a pending-offer reload");

        var contested = Simulation.Load(rules, baseline);
        Check(contested.RejectIndependence(0, id), "A parent can refuse to recognise a referendum");
        var disputed = contested.State.Settlements[id];
        disputed.Loyalty = 23;
        foreach (var resident in contested.State.Citizens.Values.Where(person => person.Nation == 0))
        {
            resident.Happiness = 20;
            resident.Hunger = 67;
        }
        foreach (var voter in voters.Take(3))
        {
            var garrison = contested.State.Citizens[voter.Id];
            garrison.Position = disputed.Center + Point.Polar(voter.Id, 5);
            garrison.Unit = UnitKind.Infantry;
            garrison.Health = rules.Units[UnitKind.Infantry].Health;
        }
        int decision = disputed.Movement!.ReviewDay;
        contested.State.Tick = (long)((decision - 1) * rules.SecondsPerDay * rules.TickRate) - 1;
        contested.State.LastDay = decision - 1;
        contested.Advance();
        Check(contested.State.Nations.Count == 21 && disputed.Movement.Stage == MovementStage.Seceded &&
            contested.MayFight(0, 20), $"Refusal with sustained support and a committed garrison leads to a civil war. " +
            $"Stage {disputed.Movement.Stage}, support {disputed.Movement.VotesFor}/{disputed.Movement.Electorate}, " +
            $"loyalty {disputed.Loyalty:F1}, residents {disputed.Residents}, governor {disputed.Governor?.Citizen}.");
    }
    private static void SplitTransport(Simulation world, int town, int[] residents)
    {
        var seat = world.State.Settlements.Values.First(place => place.Nation == 0 && place.Capital);
        var region = world.State.Settlements[town];
        Building Station(Settlement place, BuildingKind kind)
        {
            var site = new Building { Id = world.State.NextId++, Nation = 0, Kind = kind, Settlement = place.Id,
                Position = place.Center + new Point(0, 12), Progress = 1, Health = world.Rules.Buildings[kind].Health };
            world.State.Buildings.Add(site.Id, site);
            return site;
        }
        var port = Station(region, BuildingKind.Dock);
        var from = Station(region, BuildingKind.FreightStation);
        var to = Station(seat, BuildingKind.FreightStation);
        var line = new RailLine { Id = world.State.NextId++, Nation = 0, From = from.Id, To = to.Id,
            Path = [from.Position, to.Position], Construction = 1, Length = from.Position.DistanceTo(to.Position) };
        var train = new FreightTrain { Id = world.State.NextId++, Line = line.Id, Load = 7, Material = Resource.Stone,
            Moving = true, Distance = line.Length * .5f };
        world.State.Railways.Add(line.Id, line);
        world.State.Trains.Add(train.Id, train);
        var crew = world.State.Citizens.Values.First(person => person.Nation == 0 && !residents.Contains(person.Id));
        var vessel = new Vessel { Id = world.State.NextId++, Nation = 0, HomePort = port.Id, Kind = VesselKind.CargoShip,
            Crew = [crew.Id], Passengers = [residents[1]], Position = port.Position, Health = 100 };
        vessel.Hold[(int)Resource.Wood] = 9;
        crew.Embarked = world.State.Citizens[residents[1]].Embarked = vessel.Id;
        world.State.Vessels.Add(vessel.Id, vessel);
        world.State.Nations[0].Intel.Nations.Add(1);
        var league = world.FoundOrganisation(0, OrganisationKind.RegionalLeague)!;
        var motion = world.SubmitOrganisationMotion(0, league.Id, OrganisationProposal.Admit, 1)!;
        int count = world.State.Citizens.Count;
        // A national average can hide a completely unprovisioned town.
        // The forecast must include the distant crewman and his reserve share.
        vessel.Repair = new HullRepair(port.Id, 1);
        string unchanged = world.Save();
        var preview = world.ForecastIndependence(region);
        Check(world.Save() == unchanged && preview.Frontier.Population == 6 && preview.Remainder.Population == 4 &&
            !preview.Frontier.Supplied && preview.Remainder.Supplied, "The crew follows its port into a town without stores");
        world.State.Nations[0].LegacyReserve[(int)Resource.Food] += 10;
        world.State.Nations[0].Stock[(int)Resource.Food] += 10;
        preview = world.ForecastIndependence(region);
        Check(world.RecogniseIndependence(0, town) is null && world.Population(20) == 6 &&
            Math.Abs(world.State.Nations[20].Amount(Resource.Food) - preview.Frontier.Stock) < .001f &&
            Math.Abs(world.State.Nations[0].Amount(Resource.Food) - preview.Remainder.Stock) < .001f &&
            vessel.Repair is null && world.State.Citizens.Count == count && vessel.Nation == 20 && crew.Nation == 20 &&
            world.State.Citizens[residents[1]].Nation == 20 && vessel.Hold[(int)Resource.Wood] == 9 &&
            line.Closed && line.Nation == 20 && train.Moving && train.Load == 7 &&
            !league.Members.Contains(20) && !motion.Votes.ContainsKey(20), "A secession transfers crew and real cargo without copying votes");
        var loaded = Simulation.Load(world.Rules, world.Save());
        Check(loaded.Save() == world.Save(), "Reload with closed railway and embarked voters");
        league.Members.Add(20);
        var proposal = world.SubmitOrganisationMotion(20, league.Id, OrganisationProposal.Relief, 0)!;
        world.State.Relations["0/20"] = new Relation { Trust = 95 };
        world.State.Relations["20/0"] = new Relation { Trust = 95 };
        Sign(world, 0, 20, TreatyKind.Reintegration);
        Check(proposal.ResolvedDay == world.Day && !proposal.Passed && !league.Members.Contains(20) &&
            !proposal.Votes.ContainsKey(20) && league.Budget == Simulation.LeagueOpeningCost &&
            vessel.Nation == 0 && line.Nation == 0 && train.Load == 7 && world.Population(0) == 10,
            "An absorbed sponsor cannot spend the organisation budget after leaving");
        region.Movement = new RegionalMovement(residents[0], "Assembly", 1, 1, 5, 5, MovementStage.Referendum);
        Check(world.RecogniseIndependence(0, town) is null && region.Nation == 21 && world.State.Nations[20].AbsorbedBy == 0 &&
            vessel.Nation == 21 && line.Nation == 21 && train.Load == 7 && world.State.Citizens.Count == count &&
            world.State.Trains.Count == 1 && world.State.Vessels.Count == 1, "A repeated separation gets a fresh identity without copying trains or ships");
    }

    private static void ContextReports(Balance rules)
    {
        var sim = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true, LocalStores = true });
        var guard = sim.State.Citizens.Values.First(c => c.Nation == 0);
        guard.Unit = UnitKind.Archer;
        guard.Rations = 0;
        guard.Position = sim.State.Nations[0].Capital + new Point(13, 4);
        int ticks = (int)(rules.TickRate * rules.SecondsPerDay);
        sim.State.Tick = ticks - 1;
        sim.Advance();
        var warning = sim.KnownHistory(0).Single(e => e.Kind == HistoricalEventKind.FoodSupply);
        Check(warning.Cause.Contains("field rations") && warning.Position == guard.Position &&
            !sim.KnownHistory(1).Contains(warning), "A shortage locates the affected guard without informing a rival");
        guard.Position = sim.BuildingEntrance(sim.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall));
        var loaded = Simulation.Load(rules, sim.Save());
        Advance(sim, ticks);
        Advance(loaded, ticks);
        Check(sim.Save() == loaded.Save() && sim.RelatedHistory(0, warning).Single().Value >= .99f &&
            sim.RelatedHistory(1, warning).Count == 0, "Meal recovery and its history survive reload and respect the viewer");
        var frontier = Simulation.FrontierScenario(rules, spectator: true, negotiate: false);
        Advance(frontier, ticks * 13);
        var war = frontier.State.Wars.Values.First();
        var start = frontier.State.History.First(e => e.Kind == HistoricalEventKind.Diplomacy &&
            e.Day == war.Since && e.Subject == war.Id);
        var trail = frontier.RelatedHistory(war.Defender, start);
        Check(trail.Any(e => e.Cause.Contains("Demand expires")) && trail.All(e => e.Kind == HistoricalEventKind.Diplomacy) &&
            frontier.RelatedHistory(2, start).Count == 0, "A declaration links to earlier demands only for witnesses");
        Console.WriteLine("Chronicle: witnessed demands, hunger, recovery, location and privacy passed.");
    }

    private static void MillerRetirement(Balance rules)
    {
        var game = Simulation.New(rules, 42);
        var farm = Place(game, 0, BuildingKind.Farm);
        var mill = Place(game, 0, BuildingKind.Windmill);
        var wind = rules.Buildings[mill.Kind];
        Check(farm.Position.DistanceTo(mill.Position) < wind.ProcessingRange, "Field within milling range");
        farm.CropStock = 80;
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        foreach (var c in people) c.WorkOrder = WorkerOrder.Hold;
        var farmer = people.First(c => c.Id % 4 == 1);
        var miller = people.First(c => c != farmer);
        miller.Age = rules.RetirementAge - .01f;
        miller.Workplace = mill.Id;
        miller.WorkOrder = WorkerOrder.Automatic;
        farmer.WorkOrder = WorkerOrder.Gather;
        farmer.GatherTarget = new GatherSource(Resource.Food, farm.Position, rules.Buildings[farm.Kind].Radius, farm.Id);
        farmer.Position = farmer.WorkPoint = farm.Position;
        farmer.NextAction = 0;
        farmer.Worked = rules.GatherSeconds;
        game.State.Tick = (int)(rules.TickRate * rules.SecondsPerDay) - 1;
        var staffed = Simulation.Load(rules, game.Save());
        staffed.State.Citizens[miller.Id].Age = 35;
        game.Advance();
        Check(miller.Workplace == 0 && game.Workers(mill.Id) == 0, "Retirement ends the milling bonus immediately");
        var reloaded = Simulation.Load(rules, game.Save());
        game.Advance();
        reloaded.Advance();
        Advance(staffed, 2);
        Check(farmer.Cargo > 0 && Math.Abs(staffed.State.Citizens[farmer.Id].Cargo -
            farmer.Cargo * (1 + wind.ProcessingBonus)) < .0001f && game.Save() == reloaded.Save(),
            "The next harvest reflects the actual mill staff with and without a day-boundary reload");
        Console.WriteLine("Retirement: reconciled mill staff and crop loads on the first harvest after midnight.");
    }

    private static void GrainPurchases(Balance rules)
    {
        rules.StartingCitizens = 12;
        var config = WorldSettings.Standard with { Diplomacy = true };
        var game = Simulation.New(rules, 42, world: config);
        foreach (var nation in game.State.Nations) nation.Computer = false;
        var buyer = game.State.Nations[0];
        var seller = game.State.Nations[1];
        var physical = Simulation.New(rules, 42, world: config with { LocalStores = true });
        Check(physical.ProposeTreaty(0, 1, TreatyKind.GrainSupply, 6, 28, grainLots: 7).Offer is null &&
            game.ProposeTreaty(0, 1, TreatyKind.GrainSupply, 6, 4, grainLots: 7).Offer is null &&
            game.ProposeTreaty(0, 1, TreatyKind.IronSupply, 6, 28, grainLots: 7).Offer is null,
            "Only funded grain lots in national inventory campaigns are eligible for bulk shipments");
        var agreement = game.ProposeTreaty(0, 1, TreatyKind.GrainSupply, 6, 28, grainLots: 7).Offer!;
        Check(game.AnswerTreaty(1, agreement.Id, true) is null, "The exporter accepts seven grain lots");
        int daily = (int)(rules.TickRate * rules.SecondsPerDay);
        float meals = rules.StartingCitizens * rules.Meal;
        var treaty = game.State.Treaties[agreement.Id];
        seller.Stock[(int)Resource.Food] = 42 + meals * 8 - 1;
        buyer.Stock[(int)Resource.Food] = meals * 3;
        float money = buyer.Amount(Resource.Gold);
        game.State.Tick = daily - 1;
        game.Advance();
        Check(treaty.GrainDelivered == 0 && buyer.Amount(Resource.Gold) == money,
            "If a delivery would leave less than seven days of food the seller keeps the grain");
        seller.Stock[(int)Resource.Food] = 160;
        buyer.Stock[(int)Resource.Food] = game.Storage(0, Resource.Food);
        game.State.Tick = 2 * daily - 1;
        game.Advance();
        Check(treaty.GrainDelivered == 0 && buyer.Amount(Resource.Gold) == money, "No payment for a full receiver");
        float before = buyer.Stock[(int)Resource.Food] = 20;
        float offered = seller.Stock[(int)Resource.Food] = 160;
        game.State.Tick = 3 * daily - 1;
        var repeat = Simulation.Load(rules, game.Save());
        var converted = Simulation.Load(rules, game.Save(), localInventory: true);
        Check(converted.State.Treaties[agreement.Id] is { ExtraGrainLots: 0, Tribute: 4 },
            "Opting into physical inventory keeps the price per six food");
        // Compare with the same day's payroll and taxation without the sale.
        var control = Simulation.Load(rules, game.Save());
        control.State.Treaties[agreement.Id].Ended = control.Day;
        control.Advance();
        game.Advance();
        repeat.Advance();
        Check(treaty.GrainDelivered == 42 && Math.Abs(buyer.Amount(Resource.Food) - (before + 42 - meals)) < .001f &&
            Math.Abs(seller.Amount(Resource.Food) - (offered - 42 - meals)) < .001f &&
            Math.Abs(buyer.Amount(Resource.Gold) - control.State.Nations[0].Amount(Resource.Gold) + 28) < .001f &&
            Math.Abs(seller.Amount(Resource.Gold) - control.State.Nations[1].Amount(Resource.Gold) - 28) < .001f &&
            repeat.Save() == game.Save(), "One delivery transfers the negotiated grain and payment once through reload");
        rules.StartingCitizens = 60;
        var crisis = Simulation.New(rules, 42, world: config);
        var farmers = crisis.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        var country = crisis.State.Nations[0];
        country.Computer = true;
        country.Stock[(int)Resource.Food] = 10;
        var field = Place(crisis, 0, BuildingKind.Farm);
        field.CropStock = 80;
        foreach (var person in farmers) person.Age = 70;
        foreach (var guard in farmers.Take(9))
        {
            guard.Age = 30;
            guard.Unit = UnitKind.Infantry;
            guard.Activity = Activity.Guarding;
        }
        farmers[0].ManualMilitaryOrder = true;
        for (int i = 0; i < 10; i++) crisis.ReviewFoodReserve(country, farmers, [field]);
        Check(farmers.Count(c => c.Unit is not null) == 3 && farmers[0].Unit is not null &&
            crisis.Population(0) == 60, "Emergency farm labour preserves the home reserve, explicit orders and population");
        Console.WriteLine("Emergency grain: seller protection, full receiver, conserved payment, food and reserve labour passed.");
    }

    private static void RecoveredGuard(Balance rules)
    {
        var game = Simulation.New(rules, 42);
        var guard = game.State.Citizens.Values.First(p => p.Nation == 0);
        guard.Unit = UnitKind.Archer;
        guard.Health = 2.5f;
        game.State.Nations[0].Stock[(int)Resource.Gold] = 0;
        int daily = (int)(rules.SecondsPerDay * rules.TickRate);
        Advance(game, daily);
        Check(guard is { Health: > 0, UnpaidServiceDays: 1, DeathCause: null },
            "A missed payment followed by recovery cannot mark a living soldier dead");
        guard.DeathCause = "Unpaid military upkeep";
        guard.Age = 78;
        guard.Health = 1;
        game.State.Nations[0].Stock[(int)Resource.Gold] = 60;
        var saved = Simulation.Load(rules, game.Save());
        Check(saved.State.Citizens[guard.Id].DeathCause is null, "Loading clears obsolete provisional causes on living citizens");
        Advance(saved, daily + rules.TickRate);
        Check(saved.State.History.Any(e => e.Kind == HistoricalEventKind.Death && e.Subject == guard.Id && e.Cause == "Old age"),
            "The Chronicle records the actual later death");
    }

    private static void ServicePay(Balance rules)
    {
        var game = Fixture(rules, WorldSettings.Standard);
        var owner = game.State.Nations[0];
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var sites = game.State.Buildings.Values.Where(b => b.Nation == 0).ToArray();
        var worker = people[^1];
        worker.Unit = null;
        worker.Workplace = sites[0].Id;
        float expected = 2 * (people.Length - 1) * rules.Units[UnitKind.Infantry].Upkeep *
            game.Policy(0).Factor(NationEffect.Upkeep) + rules.DailyWage * (1 - owner.Tax);
        Check(Math.Abs(game.ServiceBudget(owner, people, sites) - expected) < .001f,
            "Recruitment protects civilian payroll and two days of actual service cost");
        owner.Stock[(int)Resource.Gold] = 0;
        foreach (var soldier in people[..^1]) soldier.UnpaidServiceDays = 2;
        people[0].ManualMilitaryOrder = true;
        people[1].Activity = Activity.Fighting;
        people[2].Embarked = 999;
        var guard = people[3];
        guard.Rations = 2;
        Check(float.IsPositiveInfinity(game.ServiceBudget(owner, people, sites)),
            "Arrears block recruiting even if a market sells goods before the next payroll");
        owner.Computer = false;
        game.ReviewServicePay(owner, people);
        Check(guard.Unit is not null, "Human garrisons cannot be discharged by AI budgeting");
        owner.Computer = true;
        var copy = Simulation.Load(rules, game.Save());
        game.ReviewServicePay(owner, people);
        copy.ReviewServicePay(copy.State.Nations[0], copy.State.Citizens.Values.Where(c => c.Nation == 0).ToArray());
        Check(guard.Unit is null && guard.Cargo == 2 && guard.UnpaidServiceDays == 0 &&
            people.Take(3).All(p => p.Unit is not null) && game.Save() == copy.Save(),
            "Only an eligible quiet guard can leave service. Rations and unpaid records persist through reload");
        Arm(game, 1, 20);
        var attacker = game.State.Citizens.Values.First(p => p.Nation == 1);
        attacker.Position = owner.Capital + new Point(9, 3);
        people[0].ManualMilitaryOrder = false;
        game = Simulation.Load(rules, game.Save());
        game.ReviewServicePay(game.State.Nations[0], game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray());
        Check(game.State.Citizens[people[0].Id].Unit is not null, "An enemy at the capital prevents peacetime discharge");
        Console.WriteLine("Service budget: wages, arrears, player control, field orders, home defence and reload passed.");
    }

    private static void ExileAndReturn(Balance rules)
    {
        var game = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        foreach (var country in game.State.Nations)
        {
            country.Computer = false;
            country.ConstructionAutomation = false;
        }
        int day = (int)(rules.TickRate * rules.SecondsPerDay);
        Sign(game, 0, 1, TreatyKind.DefensiveAlliance, 24);
        var domestic = game.State.Nations[0];
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        hall.Progress = .5f;
        Advance(game, day * 2);
        Check(domestic.Exile is null && game.Standing(0).Status == NationStatus.Displaced, "A brief loss does not cause exile");
        var noHost = Simulation.Load(rules, game.Save());
        var pact = noHost.State.Treaties.Values.Single();
        pact.Expires = noHost.Day;
        Advance(noHost, day);
        Advance(game, day);
        Check(domestic.Exile is { Host: 1 } mission && mission.Holder == domestic.Leader!.Citizen &&
            game.Standing(0).Status == NationStatus.Exiled && noHost.State.Nations[0].Exile is null &&
            game.State.Citizens.Keys.SequenceEqual(noHost.State.Citizens.Keys) &&
            game.State.Citizens.Values.All(p => noHost.State.Citizens[p.Id].Position == p.Position &&
                noHost.State.Citizens[p.Id].Nation == p.Nation) &&
            game.State.Nations.All(n => n.Stock.SequenceEqual(noHost.State.Nations[n.Id].Stock)) &&
            game.KnownHistory(1).Any(e => e.Kind == HistoricalEventKind.Exile) &&
            !game.KnownHistory(2).Any(e => e.Kind == HistoricalEventKind.Exile),
            "Recognition requires a living ally and cannot move assets, reveal private records or change citizen positions");
        var travel = Simulation.Load(rules, game.Save());
        var head = travel.State.Citizens[domestic.Leader!.Citizen];
        Point start = head.Position;
        var home = travel.State.Buildings[hall.Id];
        var host = travel.State.Nations[1];
        Check(travel.EvacuateLeader(1) is not null, "A host cannot evacuate another leader.");
        string? failure = travel.EvacuateLeader(0);
        Check(failure is null && head.Moving && head.Position == start && travel.EvacuateLeader(0) is not null,
            $"An eligible leader needs a real route to refuge. {failure} {head.WorkOrder} {head.Cargo} {head.Age}");
        Advance(travel, 5);
        Check(head.Position != start && head.Moving && head.Position.DistanceTo(host.Capital) > 10,
            "Physical evacuation cannot skip the journey.");
        var interrupted = Simulation.Load(rules, travel.Save());
        interrupted.ReleaseWorkers(0, [head.Id]);
        Check(interrupted.State.Citizens[head.Id].Court is null && interrupted.State.Nations[0].Exile is not null,
            "Manual control must cancel travel without withdrawing recognition.");
        var revoked = Simulation.Load(rules, travel.Save());
        revoked.State.Treaties.Values.Single().Expires = revoked.Day + 1;
        Advance(revoked, day);
        Check(revoked.State.Citizens[head.Id].Court is null && revoked.State.Nations[0].Exile is null,
            "Loss of host consent ends the journey.");
        var automatic = Simulation.Load(rules, game.Save());
        automatic.State.Nations[0].Computer = true;
        Advance(automatic, day);
        Check(automatic.State.Citizens[head.Id].Court is not null, "Autonomous government failed to seek refuge.");
        var tripReplay = Simulation.Load(rules, travel.Save());
        foreach (var branch in new[] { travel, tripReplay })
        {
            var person = branch.State.Citizens[head.Id];
            for (int i = 0; i < day * 7 && person.Court?.Arrived != true; i++) branch.Advance();
            Check(person.Court?.Arrived == true && person.Position.DistanceTo(host.Capital) < 8 &&
                person.Nation == 0 && !branch.KnownHistory(2).Any(e => e.Kind == HistoricalEventKind.Exile),
                $"Leader must arrive at the host without changing citizenship. {person.Position} {person.Court}");
            branch.State.Buildings[home.Id].Progress = 1;
            Advance(branch, day);
            Check(person.Court is { Returning: true }, "Restoring the seat should send the leader home.");
            for (int i = 0; i < day * 7 && person.Court is not null; i++) branch.Advance();
            Check(person.Court is null && person.Position.DistanceTo(home.Position) < 8 &&
                branch.State.History.Count(e => e.Kind == HistoricalEventKind.Exile && e.Cause.StartsWith("Returned to")) == 1,
                "Returning to the seat should end the mission exactly once.");
        }
        Check(travel.Save() == tripReplay.Save(), "A mid-journey reload changed the outcome.");
        Console.WriteLine("Exile travel, automatic departure, withdrawal, cancellation and physical return passed.");
        var reload = Simulation.Load(rules, game.Save());
        foreach (var branch in new[] { game, reload })
        {
            Advance(branch, day * 7);
            Check(branch.State.Atlas.Last().Statistics.Single(n => n.Nation == 0).ExileHost == 1,
                "The archived frame remembers the host");
            branch.State.Buildings[hall.Id].Progress = 1;
            Advance(branch, day);
            Check(branch.State.Nations[0].Exile is null && branch.Standing(0).Status == NationStatus.Sovereign &&
                branch.State.History.Any(e => e.Kind == HistoricalEventKind.Exile && e.Cause.Contains("Domestic seat restored")) &&
                branch.State.Atlas.Last().Statistics.Single(n => n.Nation == 0).ExileHost == 1,
                "Domestic restoration leaves the old atlas record intact");
        }
        Check(game.Save() == reload.Save(), "Exile, atlas and restoration survive reload deterministically");
        Console.WriteLine("Government exile, ally recognition, assets, privacy, atlas, reload and restoration passed.");
    }

    private static Simulation Fixture(Balance rules, WorldSettings world)
    {
        var profiles = rules.Nations.Defaults.ToArray();
        profiles[0] = profiles[0] with { Doctrine = MilitaryDoctrine.Raider };
        var game = Simulation.New(rules, 42, profiles, world);
        foreach (var nation in game.State.Nations) nation.Computer = nation.Id == 0;
        Arm(game, 0, 150);
        return game;
    }

    private static void Arm(Simulation game, int nation, float experience)
    {
        foreach (var citizen in game.State.Citizens.Values.Where(person => person.Nation == nation))
        {
            citizen.Unit = UnitKind.Infantry;
            citizen.Health = game.Rules.Units[UnitKind.Infantry].Health;
            citizen.Happiness = 85;
            citizen.Experience = experience;
        }
    }

    private static Building Place(Simulation game, int nation, BuildingKind kind)
    {
        IEnumerable<Point> centres = kind == BuildingKind.IronMine
            ? game.Terrain.Deposits.Where(node => node.Kind == DepositKind.Iron).Select(node => node.Position)
            : [game.State.Nations[nation].Capital];
        foreach (Point centre in centres)
        for (int step = 0; step < 160; step++)
        {
            Point point = centre + Point.Polar(step * 2.399963f, MathF.Sqrt(step) * 1.6f);
            if (!game.Place(nation, kind, point, out _)) continue;
            var site = game.State.Buildings.Values.Last();
            site.Progress = 1;
            return site;
        }
        throw new InvalidOperationException($"No legal {kind} site for the fixture.");
    }

    private static void Sign(Simulation game, int buyer, int other, TreatyKind kind, int duration = 16, float tribute = 0,
        int tariffPercent = 0)
    {
        var offer = game.ProposeTreaty(buyer, other, kind, duration, tribute, tariffPercent: tariffPercent).Offer;
        Check(offer is not null && game.AnswerTreaty(other, offer.Id, true) is null, $"Sign {kind}");
    }

    private static void Advance(Simulation game, int ticks)
    {
        for (int i = 0; i < ticks; i++) game.Advance();
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
