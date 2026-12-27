using Sovereign.Core;

internal static class FoundationChecks
{
    public static void Run(string balanceText, string nationText)
    {
        var rules = Balance.Read(balanceText, nationText);
        Simulation.VerifyClosingAccounts(rules);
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
        Check(!world.State.History.Any(e => e.Kind == HistoricalEventKind.Employment),
            "Issuing an order alone does not create a job history");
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
        Check(workers.All(c => c.LastTrade == "Farmer" &&
            world.State.History.Count(e => e.Kind == HistoricalEventKind.Employment && e.Subject == c.Id) == 1),
            "Each farmer records real work exactly once even across repeated harvests");
        var career = Simulation.Load(rules, world.Save());
        var retiree = career.State.Citizens[workers[0].Id];
        retiree.Age = rules.RetirementAge - .01f;
        for (int i = 0; i < rules.TickRate * rules.SecondsPerDay * 2; i++) career.Advance();
        Check(retiree.LastTrade == "Farmer" &&
            career.State.History.Count(e => e.Subject == retiree.Id && e.Kind == HistoricalEventKind.Retirement) == 1,
            "The archived occupation survives reload and the citizen retires only once");
        SaveLibrary(rules, world);
        TestWorkspace(rules, world);
        RollingCampaign(Balance.Read(balanceText, nationText));
        CargoContinuity(Balance.Read(balanceText, nationText));
        var marketRules = Balance.Read(balanceText, nationText);
        WorldSizes(marketRules);
        RemoteSettlement(marketRules);
        DistrictTransitions(Balance.Read(balanceText, nationText));
        TownLeadership(Balance.Read(balanceText, nationText));
        GateTraffic(marketRules);
        OccupiedWorkSlot(marketRules);
        ShortShoulder(Balance.Read(balanceText, nationText));
        MarchUnderFire(marketRules);
        Improvements(marketRules);
        WorkingLandscape(marketRules);
        Salvage(marketRules, false);
        Salvage(marketRules, true);
        Reconnaissance(marketRules);
        Companies(marketRules);
        LocalInventory(marketRules);
        RetailMarketChecks(marketRules);
        FieldSupply(marketRules);
        Relocation(marketRules);
        Diplomacy(marketRules);
        OccupationChecks(marketRules);
        CouncilAndResearch(marketRules);
        VerifyCouncilVotes(Balance.Read(balanceText, nationText));
        Simulation.VerifySocialPolicies(Balance.Read(balanceText, nationText));
        SharedResearch(marketRules);
        BattleAndInheritance(marketRules);
        RecordedLineage(marketRules);
        DistinguishedService(marketRules);
        LabourDisputeChecks(marketRules);
        Fleet(marketRules);
        OverseasExpedition(marketRules);
        LateCampaign(marketRules);
    }

    internal static void OccupationChecks(Balance rules, AgesSettings? ages = null, int seed = 42)
    {
        var world = Simulation.New(rules, seed, world: WorldSettings.Standard with { Diplomacy = true, Victory = VictoryMode.Dominion, Ages = ages });
        world.State.Nations[1].Computer = false;
        var seat = world.State.Settlements.Values.Single(t => t.Capital && t.Nation == 1);
        var force = world.State.Citizens.Values.Where(p => p.Nation == 0).Take(3).ToArray();
        for (int i = 0; i < force.Length; i++)
        {
            force[i].Unit = UnitKind.Infantry;
            force[i].Stance = SoldierStance.Passive;
            force[i].Position = seat.Center + new Point((i - 1) * 1.6f, 8);
        }
        Check(world.DeclareWar(0, 1, "Control test") is null && world.Occupant(seat) is null && !world.CampaignProgress(0).Qualifies,
            "Troops in a rival centre do not instantly qualify as a lasting occupation");
        for (int i = 0; i < rules.TickRate * rules.SecondsPerDay * 4; i++) world.Advance();
        Check(world.Occupant(seat) == 0 && seat.Nation == 1 && world.CampaignProgress(0).Qualifies &&
            world.State.History.Count(e => e.Kind == HistoricalEventKind.Occupation && e.Subject == seat.Id && e.Cause == "Occupation established") == 1,
            "A sustained garrison controls an inhabited centre and begins the Dominion countdown");
        var loaded = Simulation.Load(rules, world.Save());
        Check(loaded.Occupant(loaded.State.Settlements[seat.Id]) == 0, "Occupied settlements retain their controller after reload");
        var siege = Simulation.Load(rules, world.Save());
        Check(siege.SurrenderTerms(0, seat.Id) is { Surrender: true, Demilitarise: true, CedingNation: null } &&
            siege.DemandSurrender(0, seat.Id) is null && siege.DemandSurrender(0, seat.Id) is not null,
            "A siege can yield one demilitarisation demand without annexing a capital.");
        int demand = siege.State.DiplomaticOffers.Values.Single(o => o.SettlementTerms is { Surrender: true }).Id;
        var relieved = Simulation.Load(rules, siege.Save());
        relieved.State.Citizens[force[0].Id].Position = relieved.State.Nations[0].Capital;
        Check(relieved.AnswerTreaty(1, demand, true) is not null && relieved.MayFight(0, 1),
            "A withdrawn garrison cannot impose stale terms.");
        for (int tick = 0; tick < rules.TickRate * rules.SecondsPerDay; tick++) relieved.Advance();
        Check(relieved.State.DiplomaticOffers[demand].Status == OfferState.Expired, "Relief must expire the demand.");
        var rejected = Simulation.Load(rules, siege.Save());
        Check(rejected.AnswerTreaty(1, demand, false) is null && rejected.MayFight(0, 1) &&
            rejected.DemandSurrender(0, seat.Id) is not null, "Refusal preserves the war and enforces the cooldown.");
        var accepted = Simulation.Load(rules, siege.Save());
        Check(accepted.AnswerTreaty(1, demand, true) is null && siege.AnswerTreaty(1, demand, true) is null &&
            accepted.Save() == siege.Save() && !accepted.MayFight(0, 1) &&
            accepted.State.Settlements[seat.Id].Nation == 1 && accepted.Occupant(accepted.State.Settlements[seat.Id]) is null &&
            accepted.AnswerTreaty(1, demand, true) is not null, "Signing once must lift occupation and preserve sovereignty.");
        Console.WriteLine("Surrender, rejection, relief, cooldown and pending demand reload passed.");
        for (int i = 0; i < rules.TickRate * rules.SecondsPerDay * 10 && loaded.State.VictoryOutcome is null; i++) loaded.Advance();
        Check(loaded.State.VictoryOutcome is { Mode: VictoryMode.Dominion, Winners.Length: 1 } && loaded.State.VictoryOutcome.Winners[0] == 0,
            "The same occupation earns victory only after the full Dominion countdown");
        float recipientGold = world.State.Nations[0].Amount(Resource.Gold);
        float proposerGold = world.State.Nations[1].Amount(Resource.Gold);
        var peace = world.ProposeTreaty(1, 0, TreatyKind.WhitePeace, tribute: 5,
            settlementTerms: new SettlementPeaceTerms(seat.Id, Demilitarise: true, ProtectLocalFood: false));
        Check(peace.Offer is not null && world.AnswerTreaty(0, peace.Offer.Id, true) is null && world.Occupant(seat) is null &&
            !world.CampaignProgress(0).Qualifies && world.State.Nations[0].Amount(Resource.Gold) == recipientGold + 5 &&
            world.State.Nations[1].Amount(Resource.Gold) == proposerGold - 5,
            "Negotiated peace lifts occupation, breaks Dominion qualification and transfers reparations once");
        var peaceReloaded = Simulation.Load(rules, world.Save());
        var ids = force.Select(soldier => soldier.Id).ToArray();
        Check(world.Command(0, ids, Order.Move, seat.Center, Formation.Line) == 0 &&
            peaceReloaded.Command(0, ids, Order.Move, seat.Center, Formation.Line) == 0 &&
            peaceReloaded.State.Nations[0].Amount(Resource.Gold) == recipientGold + 5,
            "The settlement's demilitarisation and one-time payment survive reload");
        Console.WriteLine("Occupation: sustained garrison, saved control, Dominion contribution, reparations and demilitarisation.");
    }

    private static void DistinguishedService(Balance rules)
    {
        var game = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        var attacker = game.State.Citizens.Values.First(c => c.Nation == 0);
        var defender = game.State.Citizens.Values.First(c => c.Nation == 1);
        attacker.Unit = defender.Unit = UnitKind.Infantry;
        defender.Stance = SoldierStance.Passive;
        defender.Health = 200;
        attacker.Position = game.State.Nations[0].Capital + new Point(9, 4);
        defender.Position = attacker.Position + new Point(.6f, 0);
        Check(game.DeclareWar(0, 1, "Field service") is null, "Service fixture war");
        for (int i = 0; i < rules.TickRate * 10 && game.State.ActiveBattles.Values.FirstOrDefault()?.Attacks is not >= 3; i++)
            game.Advance();
        var battle = game.State.ActiveBattles.Values.Single();
        Check(battle.Attacks == 3 && game.KnownHistory(0).Count(e => e.Kind == HistoricalEventKind.MilitaryService) == 1 &&
            game.KnownHistory(1).Count(e => e.Kind == HistoricalEventKind.MilitaryService) == 1 &&
            !game.KnownHistory(2).Any(e => e.Kind == HistoricalEventKind.MilitaryService),
            "Actual combatants have separate and private service records");
        var restored = Simulation.Load(rules, game.Save());
        for (int i = 0; i < rules.TickRate * 12; i++)
        {
            game.Advance();
            restored.Advance();
        }
        Check(game.Save() == restored.Save() && game.State.History.Count(e => e.Kind == HistoricalEventKind.MilitaryService) == 2 &&
            game.State.History.Single(e => e.Kind == HistoricalEventKind.Honour) is { } medal &&
            medal.Subject == attacker.Id && medal.Related == battle.Id, "One honour for five hits on soldiers across a mid-battle reload");
        Console.WriteLine("Private service, target participation and once-only honours passed.");
    }

    private static void RecordedLineage(Balance rules)
    {
        var crown = rules.Nations.Defaults[0] with { Government = Government.Monarchy, Traits = [] };
        var world = Simulation.New(rules, 42, [crown, rules.Nations.Defaults[1], rules.Nations.Defaults[2]]);
        var court = world.State.Nations[0];
        var ruler = world.State.Citizens[court.Leader!.Citizen];
        var eligible = world.State.Citizens.Values.Where(c => c.Nation == 0 && c.Id != ruler.Id).ToArray();
        var parent = eligible[0];
        var heir = eligible[1];
        var impostor = eligible[2];
        parent.Parent = ruler.Id;
        heir.Parent = parent.Id;
        heir.Age = 18;
        heir.Family = "Other";
        impostor.Age = 65;
        impostor.Family = ruler.Family;
        parent.Health = 0;
        for (int i = 0; i < rules.TickRate; i++) world.Advance();
        Check(world.KnownArchive(0, parent.Id)?.Parent == ruler.Id && world.KnownArchive(1, parent.Id) is null,
            "The deceased parent's ancestry is retained privately");
        var restored = Simulation.Load(rules, world.Save());
        foreach (var game in new[] { world, restored })
        {
            game.State.Citizens[ruler.Id].Health = 0;
            game.ReviewLeadership();
            Check(game.State.Nations[0].Leader?.Citizen == heir.Id &&
                game.State.History.Count(e => e.Kind == HistoricalEventKind.LeftOffice && e.Subject == ruler.Id) == 1,
                "A grandchild inherits through a deceased parent before an unrelated namesake");
            game.State.Citizens[heir.Id].Health = 0;
            game.ReviewLeadership();
            Check(game.State.Nations[0].Leader?.Reason.Contains("new dynasty") == true,
                "An unrelated successor founds a new dynasty");
        }
        Check(world.Save() == restored.Save(), "Succession follows stable identity across save and reload");
        Console.WriteLine("Lineage, archive privacy and succession through deceased parents passed.");
    }

    private static void BattleAndInheritance(Balance rules)
    {
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        var aggressor = world.State.Citizens.Values.First(c => c.Nation == 0);
        var defenders = world.State.Citizens.Values.Where(c => c.Nation == 1).ToArray();
        var casualty = defenders[0];
        var heir = defenders[1];
        Point field = world.State.Nations[0].Capital + new Point(9, 4);
        aggressor.Unit = UnitKind.Infantry;
        aggressor.Position = field;
        casualty.Unit = UnitKind.Scout;
        casualty.Health = 1;
        casualty.Position = field + new Point(.65f, 0);
        casualty.Wealth = 16;
        heir.Parent = casualty.Id;
        Check(world.FormCompany(0, [aggressor.Id], "Civic Guard") is not null && world.DeclareWar(0, 1, "Field fixture") is null,
            "A living officer commands the attacking company");
        for (int i = 0; i < rules.TickRate * 3 && world.State.ActiveBattles.Count == 0; i++) world.Advance();
        var active = world.State.ActiveBattles.Values.Single();
        Check(active.Second.MilitaryLosses == 1 && active.Second.CivilianLosses == 0 && active.First.Commander == aggressor.Id,
            "A real recorded hit attributes one military death to the correct engagement and records the commander");
        var restored = Simulation.Load(rules, world.Save());
        for (int i = 0; i < rules.TickRate * 10; i++)
        {
            world.Advance();
            restored.Advance();
        }
        Check(world.State.Battles[active.Id].Second.MilitaryLosses == 1 && world.Save() == restored.Save() &&
            world.State.History.Count(e => e.Kind == HistoricalEventKind.Death && e.Subject == casualty.Id) == 1,
            "The engagement closes after inactivity and a reload does not double-count casualties");
        Check(world.State.CitizenArchive[casualty.Id] is { Estate: 16 } departed && departed.Battle == active.Id &&
            departed.Heirs.SequenceEqual([heir.Id]) && heir.Wealth >= 16,
            "The archived citizen retains the final engagement and transfers actual savings to a living child");
        Console.WriteLine("Battle chronicle and biographies: command, single casualty attribution, retained history and conserved inheritance.");
    }

    private static void LabourDisputeChecks(Balance rules)
    {
        var world = Simulation.New(rules, 42);
        var nation = world.State.Nations[0];
        var initial = world.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        Point loggingSite = world.Terrain.Deposits.First(d => d.Kind == DepositKind.Forest).Position;
        Check(world.OrderWorkers(0, initial.Select(c => c.Id), loggingSite, world.GatherAt(loggingSite, 0)) == initial.Length,
            "Manual workers have an actual extraction job before the dispute");
        world.SetTax(0, .4f);
        var town = world.State.Settlements[nation.Id + 1];
        int last = world.Day;
        for (int i = 0; i < rules.TickRate * rules.SecondsPerDay * 11 && town.Labour.Stage != LabourStage.Strike; i++)
        {
            if (world.Day != last || i == 0)
            {
                last = world.Day;
                nation.Stock[(int)Resource.Food] = 0;
                nation.Stock[(int)Resource.Gold] = 1;
                foreach (var worker in initial.Where(p => p.Health > 0))
                {
                    worker.Hunger = 55;
                    worker.Happiness = 35;
                }
            }
            world.Advance();
        }
        Check(town.Labour.Stage == LabourStage.Strike && town.Labour.Signers.Length >= 3 &&
            town.Labour.Signers.All(id => world.State.Citizens[id].Activity == Activity.Resting),
            $"Sustained shortfalls lead to a real petition and withdrawal of labour. {town.Labour.Stage}, pressure {town.Labour.Pressure:0}.");
        var loaded = Simulation.Load(rules, world.Save());
        Check(loaded.State.Settlements[town.Id].Labour.Stage == LabourStage.Strike, "The strike persists across save/load");
        var signers = town.Labour.Signers.Select(id => world.State.Citizens[id]).ToArray();
        float before = signers.Sum(p => p.Wealth);
        float cost = world.ReliefCost(town);
        nation.Stock[(int)Resource.Gold] = 28;
        Check(world.NegotiateLabourRelief(0, town.Id) is null && town.Labour.Stage == LabourStage.Settled &&
            Math.Abs(nation.Amount(Resource.Gold) - (28 - cost)) < .01f && Math.Abs(signers.Sum(p => p.Wealth) - before - cost) < .01f &&
            signers.All(p => p.StrikeUntilDay <= world.Day), "A paid peaceful concession ends strike activity and transfers relief to the signers");
        Console.WriteLine("Domestic unrest: petition, withdrawal of real labour, persistent strike and negotiated relief.");
    }

    private static void OverseasExpedition(Balance rules)
    {
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with
        { LocalStores = true, Diplomacy = true, Geography = Geography.Archipelago });
        Point capital = world.State.Nations[0].Capital;
        var passengers = world.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var cargo = new Vessel { Id = world.State.NextId++, Nation = 0, Kind = VesselKind.CargoShip,
            Health = rules.Vessels[VesselKind.CargoShip].Health, Crew = passengers.Take(2).Select(c => c.Id).ToArray(),
            Passengers = passengers.Skip(2).Select(c => c.Id).ToArray() };
        foreach (var citizen in passengers) citizen.Embarked = cargo.Id;
        cargo.Hold[(int)Resource.Wood] = 49;
        cargo.Hold[(int)Resource.Stone] = 16;
        world.State.Vessels.Add(cargo.Id, cargo);
        var landing = world.Terrain.OffshoreIslandCentres.OrderBy(point => point.DistanceTo(capital))
            .SelectMany(centre => Enumerable.Range(0, 140).Select(i => centre + Point.Polar(i * 2.399963f, MathF.Sqrt(i) * 1.15f)))
            .Select(point => (Shore: point, Berth: world.Berth(point))).First(site => site.Berth is Point berth &&
            OpenLanding(site.Shore, berth) && world.Navigation.Route(capital, site.Shore).Count == 0);
        Point destination = landing.Berth!.Value;
        cargo.Position = Enumerable.Range(0, 64).Select(i => destination + Point.Polar(i * 2.399963f, 28 + i / 8 * 4))
            .First(p => world.Water.Route(p, destination).Count > 0);
        Check(world.Sail(0, cargo.Id, destination), "A loaded expedition can cross open water to a detached island");
        world.Advance();
        var loaded = Simulation.Load(rules, world.Save());
        for (int i = 0; i < rules.TickRate * 40 && cargo.Moving; i++)
        {
            world.Advance();
            loaded.Advance();
        }
        Check(!cargo.Moving && world.Save() == loaded.Save() && loaded.State.World.Geography == Geography.Archipelago,
            "A loaded voyage and its nonlegacy map reload deterministically");
        var blockader = new Vessel { Id = world.State.NextId++, Nation = 1, Kind = VesselKind.Escort, Position = destination,
            Health = rules.Vessels[VesselKind.Escort].Health };
        var rivalCrew = world.State.Citizens.Values.First(c => c.Nation == 1);
        rivalCrew.Embarked = blockader.Id;
        blockader.Crew = [rivalCrew.Id];
        world.State.Vessels.Add(blockader.Id, blockader);
        Check(world.DeclareWar(1, 0, "Blockade") is null && world.LandExpedition(0, cargo.Id, landing.Shore).Problem?.Contains("blockading") == true &&
            cargo.Passengers.Length == 3 && cargo.Hold[(int)Resource.Wood] == 49, "A blockade halts landings without consuming cargo or people");
        var peace = world.ProposeTreaty(1, 0, TreatyKind.WhitePeace);
        Check(peace.Offer is not null && world.AnswerTreaty(0, peace.Offer.Id, true) is null, "Peace lifts the blockade");
        var result = world.LandExpedition(0, cargo.Id, landing.Shore);
        Check(result.Port is { FoundingPort: true } && cargo.Passengers.Length == 0 && cargo.Hold[(int)Resource.Wood] == 0 &&
            passengers.Skip(2).All(p => p.Embarked == 0 && p.Workplace == result.Port.Id),
            $"Existing colonists land with paid construction materials. {result.Problem}");
        var port = result.Port!;
        for (int i = 0; i < rules.TickRate * 65 && !port.Complete; i++) world.Advance();
        Check(port.Complete && world.SettlementOf(port) is { Capital: false, AbandonedDay: null } &&
            world.State.History.Any(e => e.Kind == HistoricalEventKind.SettlementFounded && e.Related == port.Id),
            $"Settlers construct an operating port and establish a recorded overseas settlement. Progress {port.Progress:P0}.");
        Console.WriteLine("Overseas expedition: detached islands, resumed loaded voyage, blockade lifted by treaty, and settlers founding a real port.");

        bool OpenLanding(Point shore, Point berth)
        {
            cargo.Position = berth;
            return world.LandingProblem(0, cargo.Id, shore) is null;
        }
    }

    private static void RetailMarketChecks(Balance rules)
    {
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true });
        var nation = world.State.Nations[0];
        Point site = nation.Capital + new Point(11, 0);
        Check(world.Place(0, BuildingKind.Marketplace, site, out _), "A real marketplace supplies local households");
        var market = world.At(site)!;
        market.Progress = 1;
        world.State.RoadRevision++;
        market.Inventory = new float[Nation.ResourceCount];
        market.Inventory[(int)Resource.Textiles] = nation.Stock[(int)Resource.Textiles] = 10;
        foreach (var p in world.State.Citizens.Values.Where(c => c.Nation == 0)) p.Wealth = 7;
        for (int i = 0; i < rules.TickRate * 9 && market.LastStaffedDay == 0; i++) world.Advance();
        Check(market.LastStaffedDay == 1, "Merchants staff the retail market during the day");
        var comparison = Simulation.Load(rules, world.Save());
        comparison.State.Buildings[market.Id].Inventory![(int)Resource.Textiles] = 0;
        comparison.State.Nations[0].Stock[(int)Resource.Textiles] = 0;
        while (world.Day == 1)
        {
            world.Advance();
            comparison.Advance();
        }
        Check(market.Retail is { Sold: > 0, Revenue: > 0 } && world.State.Citizens.Values.Any(p => p.Nation == 0 && p.LastClothedDay == 2),
            "Delivering textiles lets households purchase them with actual savings");
        float TreasuryAndSavings(Simulation sim) => sim.State.Nations[0].Amount(Resource.Gold) +
            sim.State.Citizens.Values.Where(c => c.Nation == 0).Sum(c => c.Wealth);
        Check(Math.Abs(TreasuryAndSavings(world) - TreasuryAndSavings(comparison)) < .01f &&
            Math.Abs(nation.Amount(Resource.Textiles) + market.Retail!.Sold - 10) < .01f,
            "Retail transfers gold to the treasury and accounts for the physical goods sold");
        Console.WriteLine("Market retail: household textile purchases, conserved gold and real inventory.");
    }

    private static void SharedResearch(Balance rules)
    {
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        foreach (var nation in world.State.Nations.Take(2))
        {
            nation.Computer = false;
            nation.ConstructionAutomation = false;
            Point site = Enumerable.Range(0, 24).Select(i => nation.Capital + Point.Polar(i * MathF.Tau / 24, 13))
                .First(point => world.PlacementProblem(nation.Id, BuildingKind.CivicOffice, point) is null);
            Check(world.Place(nation.Id, BuildingKind.CivicOffice, site, out _), "Each partner has a real civic research facility");
            world.At(site)!.Progress = 1;
            world.State.RoadRevision++;
        }
        world.State.Nations[1].Research.Completed.Add("surveying");
        var offer = world.ProposeTreaty(0, 1, TreatyKind.ResearchPact, 16);
        Check(offer.Offer is not null && world.AnswerTreaty(1, offer.Offer.Id, true) is null && world.QueueTechnology(0, "surveying") is null,
            "Sign a research agreement and choose a shared technology");
        var treaty = world.State.Treaties.Values.Single(t => t.Kind == TreatyKind.ResearchPact);
        for (int tick = 0; tick < rules.TickRate * 26 && treaty.ResearchShared <= 0; tick++) world.Advance();
        Check(treaty.ResearchShared is > 0 and <= .35f && world.State.Nations[0].Research.Progress.GetValueOrDefault("surveying") > treaty.ResearchShared,
            "A staffed donor contributes bounded work while the recipient continues its own research");
        float contribution = treaty.ResearchShared;
        Check(world.RevokeTreaty(1, treaty.Id), "Either partner can end the research agreement");
        for (int i = 0; i < rules.TickRate * 8; i++) world.Advance();
        Check(treaty.ResearchShared == contribution, "Ending a treaty stops all subsequent work transfers");
        Console.WriteLine("Research partnership: staffed bilateral contribution, bounded work and clean termination.");
    }

    private static void FieldSupply(Balance rules)
    {
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true });
        var unit = world.State.Citizens.Values.First(c => c.Nation == 0);
        unit.Unit = UnitKind.Infantry;
        var company = world.FormCompany(0, [unit.Id], "Field company")!;
        var carrier = world.State.Citizens.Values.Last(c => c.Nation == 0);
        var hall = world.State.Buildings.Values.First(b => b.Nation == 0);
        unit.Position = Enumerable.Range(0, 20).Select(i => hall.Position + Point.Polar(i * .31f, 27))
            .First(position => world.Terrain.Walkable(position) && world.TravelRoute(world.BuildingEntrance(hall), position, 0).Count > 0);
        Check(world.AssignCompanySupply(0, [carrier.Id], hall.Id, company.Id) == 1, "An existing worker can carry food from a depot to the company");
        for (int i = 0; i < rules.TickRate * 12 && carrier.Cargo <= .01f; i++) world.Advance();
        Check(carrier.Cargo > .01f && unit.Rations == 0, "Physical food leaves the depot and must travel to the soldiers");
        var loaded = Simulation.Load(rules, world.Save());
        for (int i = 0; i < rules.TickRate * 24 && unit.Rations < .01f; i++)
        {
            world.Advance();
            loaded.Advance();
        }
        Check(unit.Rations > 0 && unit.Rations <= world.RationCapacity && world.Save() == loaded.Save(),
            "The same rations reach the field with or without a save during transit");
        Check(world.Demobilise(0, [unit.Id]) == 1 && unit.Rations == 0 && unit.CargoKind == Resource.Food && unit.Cargo > 0,
            "Demobilisation returns unused food as physical cargo");
        Console.WriteLine("Field supply: actual worker delivery, carried rations, saved transit and return of unused packs.");
    }

    public static void LateCampaign(Balance rules)
    {
        IndustryAndRail(rules);
        IndustrialRailPlanning();
        Victory(rules);
        ScientificAndProsperity(rules);
    }

    private static void IndustryAndRail(Balance rules)
    {
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true });
        var faction = world.State.Nations[0];
        var hall = world.State.Buildings.Values.First(b => b.Nation == 0);
        Check(world.PlacementProblem(0, BuildingKind.Foundry, hall.Position, false)?.Contains("Steelmaking") == true,
            "Foundry construction requires actual research");
        faction.Research.Completed.UnionWith(["charcoal-ovens", "steelmaking", "mechanical-workshops", "rail-engineering"]);
        faction.Stock[(int)Resource.Gold] += 500;
        var kiln = Complete(BuildingKind.CharcoalKiln, hall.Position + new Point(9, 4));
        var foundry = Complete(BuildingKind.Foundry, hall.Position + new Point(17, 4));
        Supply(foundry, Resource.Iron, 15);
        Supply(kiln, Resource.Wood, 30);
        var workers = world.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        int carrier = workers[^1].Id;
        Check(world.AssignFreight(0, [carrier], kiln.Id, foundry.Id, Resource.Fuel, 0, 12) == 1,
            "A worker can haul fuel from a kiln to the foundry");
        for (int tick = 0; tick < rules.TickRate * 100 && world.LocalStock(foundry, Resource.Steel) < 4; tick++) world.Advance();
        Check(world.LocalStock(foundry, Resource.Steel) >= 4 && world.LocalStock(foundry, Resource.Iron) < 15 &&
            (foundry.Factory?.EmissionsToday ?? 0) + (foundry.Factory?.Pollution ?? 0) > 0,
            $"Steel requires actual local fuel freight, iron and staff. {world.FactoryStatus(foundry)}. Kiln {world.FactoryStatus(kiln)}. " +
            $"Fuel {world.LocalStock(kiln, Resource.Fuel):0.#}/{world.LocalStock(foundry, Resource.Fuel):0.#}, iron {world.LocalStock(foundry, Resource.Iron):0.#}.");

        var legacy = System.Text.Json.Nodes.JsonNode.Parse(world.Save())!.AsObject();
        legacy["Version"] = 17;
        foreach (var node in legacy["Nations"]!.AsArray())
        foreach (var key in new[] {"Stock", "ProducedToday", "UsedToday", "Production", "Consumption", "LegacyReserve"})
        {
            var amounts = node![key]!.AsArray();
            while (amounts.Count > 5) amounts.RemoveAt(amounts.Count - 1);
        }
        var migrated = Simulation.Load(rules, legacy.ToJsonString());
        Check(migrated.State.Nations[0].Amount(Resource.Wood) == faction.Amount(Resource.Wood) &&
            migrated.State.Nations[0].Amount(Resource.Tools) == 0, "Industrial ledgers extend schema 17 without changing older balances");

        var railRules = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
        world = Simulation.New(railRules, 42, world: WorldSettings.Standard with { LocalStores = true });
        faction = world.State.Nations[0];
        hall = world.State.Buildings.Values.First(b => b.Nation == 0);
        faction.Research.Completed.Add("rail-engineering");
        faction.Stock[(int)Resource.Gold] += 500;
        var origin = Complete(BuildingKind.FreightStation, hall.Position + new Point(8, 9));
        var destination = Complete(BuildingKind.FreightStation, hall.Position + new Point(30, 9),
            p => world.Terrain.Slope(p) < .33f && world.Navigation.Clear(world.BuildingEntrance(origin), p));
        Supply(origin, Resource.Steel, 130);
        Supply(origin, Resource.Tools, 90);
        Supply(origin, Resource.Fuel, 60);
        InternationalRail(Simulation.Load(railRules, world.Save()), origin.Id, destination.Id);
        InternationalRail(Simulation.Load(railRules, world.Save()), origin.Id, destination.Id, customs: true);
        Supply(destination, Resource.Fuel, 55);
        var plan = world.SurveyRail(0, origin.Id, destination.Id);
        Check(plan.Problem is null && world.BuildRail(0, origin.Id, destination.Id) is null, $"The freight corridor can be funded. {plan.Problem}");
        var line = world.State.Railways.Values.Single();
        for (int i = 0; i < railRules.TickRate * 44 && line.Construction < 1; i++) world.Advance();
        Check(line.Construction >= 1, "An on-duty station crew completes the line");
        Check(world.CommissionTrain(0, line.Id, Resource.Steel, 0) is null &&
            world.CommissionTrain(0, line.Id, Resource.Steel, 0) is null, "Commission two physical trains for the same line");
        Simulation.Load(railRules, world.Save()).VerifyRailSchedule(line.Id);
        RailDetour(Simulation.Load(railRules, world.Save()), line.Id);
        RailPassengers(Simulation.Load(railRules, world.Save()), line.Id);
        for (int i = 0; i < railRules.TickRate * 50 && !world.State.Trains.Values.Any(t => t.Moving); i++) world.Advance();
        Check(world.State.Trains.Values.Count(t => t.Moving) == 1 && world.State.Trains.Values.Any(t => t.Status.Contains("Signal red")),
            "Only one train can reserve the shared block");
        float tracked = faction.Amount(Resource.Steel) + world.State.Trains.Values.Sum(t => t.Load);
        var loaded = Simulation.Load(railRules, world.Save());
        for (int i = 0; i < railRules.TickRate * 45 && world.LocalStock(destination, Resource.Steel) < 4; i++)
        {
            world.Advance();
            loaded.Advance();
        }
        Check(world.LocalStock(destination, Resource.Steel) >= 4 && world.Save() == loaded.Save() &&
            MathF.Abs(faction.Amount(Resource.Steel) + world.State.Trains.Values.Sum(t => t.Load) - tracked) < .01f,
            "Reload during a shipment preserves train movement and every unit of steel");
        line.Health = 5;
        Supply(origin, Resource.Steel, 12);
        Check(world.RepairRail(0, line.Id) is null && line.Health == 100, "A staffed station uses stock to restore damaged track");
        Console.WriteLine("Industry and railway: technology gates, physical fuel, steel, pollution, old ledgers, shared block, conserved cargo, repair and reload.");

        Building Complete(BuildingKind kind, Point near, Func<Point, bool>? pick = null)
        {
            foreach (Point point in Enumerable.Range(0, 220).Select(i => near + Point.Polar(i * 2.399963f, MathF.Sqrt(i) * 1.15f)))
            {
                if (pick is not null && !pick(point) || !world.Place(0, kind, point, out _)) continue;
                var building = world.At(point)!;
                building.Progress = 1;
                world.State.RoadRevision++;
                return building;
            }
            throw new InvalidOperationException($"No test position for {kind}");
        }

        void Supply(Building site, Resource material, float amount)
        {
            site.Inventory ??= new float[Nation.ResourceCount];
            site.Inventory[(int)material] += amount;
            faction.Stock[(int)material] += amount;
        }
    }

    private static void IndustrialRailPlanning()
    {
        var rules = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
        rules.StartingCitizens = 28;
        var game = Simulation.New(rules, 42, allComputer: true, world: WorldSettings.Standard with { LocalStores = true });
        var nation = game.State.Nations[0];
        nation.Research.Completed.UnionWith(["charcoal-ovens", "steelmaking", "mechanical-workshops", "rail-engineering"]);
        nation.Stock[(int)Resource.Gold] += 500;
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0);
        var origin = Finish(BuildingKind.FreightStation, new Point(8, 9));
        var destination = Finish(BuildingKind.FreightStation, new Point(30, 9));
        var factory = Finish(BuildingKind.Toolworks, new Point(30, 18));
        Supply(origin, Resource.Steel, 130);
        Supply(origin, Resource.Tools, 70);
        Supply(origin, Resource.Food, 140);
        Supply(destination, Resource.Food, 140);
        Supply(factory, Resource.Food, 65);
        Supply(factory, Resource.Wood, 55);
        var dry = Simulation.Load(rules, game.Save());
        Supply(origin, Resource.Fuel, 55);
        Supply(destination, Resource.Fuel, 55);
        var survey = game.SurveyRail(0, origin.Id, destination.Id);
        Check(survey.Problem is null, $"Industrial route survey {survey.Problem}");

        // The fixture supplies two freight stations and a factory. Only ordinary AI reviews
        // may fund track, commission a train or choose the last-mile carrier.
        for (int i = 0; i < rules.TickRate * 150; i++)
        {
            game.Advance();
            dry.Advance();
            if (game.State.Trains.Values.Any(t => t.Moving && t.Load > 0)) break;
        }
        Check(!dry.State.Railways.Values.Any(l => l.Nation == 0), "Unfuelled trains must not attract investment");
        Check(dry.State.Buildings[factory.Id].Factory is { Batches: > 0 },
            "The unfuelled factory should receive its steel by road instead");
        var line = game.State.Railways.Values.SingleOrDefault(l => l.From == origin.Id && l.To == destination.Id);
        var train = game.State.Trains.Values.FirstOrDefault(t => t.Line == line?.Id);
        Check(line is { Construction: >= 1 } && train is { Material: Resource.Steel, Moving: true, Load: > 0 },
            $"Expected AI steel train. Track {line?.Construction}, train {train?.Status}, stock {game.LocalStock(origin, Resource.Steel)}, " +
            $"factory {game.FactoryStatus(factory)}, workers {game.Workers(origin.Id)} / {game.Workers(destination.Id)}");
        var loaded = Simulation.Load(rules, game.Save());
        bool supplied = false;
        int batches = factory.Factory?.Batches ?? 0;
        for (int i = 0; i < rules.TickRate * 80; i++)
        {
            game.Advance();
            loaded.Advance();
            if (train!.Load > 0 && train.Delivered == 0 && train.Moving != train.Returning &&
                (train.Moving || game.State.Tick - train.ReadySince < rules.TickRate * rules.SecondsPerDay))
                Check(!game.State.Citizens.Values.Any(p => p.Freight is { Material: Resource.Steel } order &&
                    order.Origin == origin.Id && order.Destination == factory.Id),
                    "Do not duplicate a loaded train with a long road haul while waiting to unload");
            if (!supplied && game.State.Citizens.Values.Any(p => p.Freight is { Delivered: > 0, Material: Resource.Steel } job &&
                    job.Origin == destination.Id && job.Destination == factory.Id))
            {
                supplied = true;
                batches = factory.Factory?.Batches ?? 0;
            }
            if (supplied && factory.Factory?.Batches > batches) break;
        }
        Check(train!.Delivered > 0 && supplied && factory.Factory?.Batches > batches && game.Save() == loaded.Save(),
            $"Train should supply actual tool production after reload. Delivered {train.Delivered}, supplied {supplied}, {game.FactoryStatus(factory)}");
        line!.Health = 8;
        var cost = Simulation.RailRepairCost(line);
        // A second train can unload more steel than the repair costs in
        // this same tick. Check both expenses directly on the repair tick.
        for (int i = 0; i < rules.TickRate * 12 && line.Health < 20; i++)
        {
            int day = game.Day;
            var before = nation.UsedToday.ToArray();
            game.Advance();
            if (line.Health <= 20) continue;
            foreach (var (material, amount) in cost)
            {
                float prior = game.Day == day ? before[(int)material] : 0;
                Check(nation.UsedToday[(int)material] >= prior + amount, $"AI must pay {amount} {material} for track repair");
            }
        }
        Check(line.Health > 90, "AI must restore damaged track");
        Console.WriteLine("Domestic industrial rail passed investment, fuel restraint, last mile, repair and mid-trip reload.");

        Building Finish(BuildingKind kind, Point offset)
        {
            for (int i = 0; i < 200; i++)
            {
                Point p = hall.Position + offset + Point.Polar(i * 2.399963f, MathF.Sqrt(i) * 1.15f);
                if (!game.Place(0, kind, p, out _)) continue;
                var site = game.At(p)!;
                site.Progress = 1;
                game.State.RoadRevision++;
                return site;
            }
            throw new InvalidOperationException($"No industrial test position for {kind}");
        }

        void Supply(Building site, Resource material, float amount)
        {
            site.Inventory ??= new float[Nation.ResourceCount];
            site.Inventory[(int)material] += amount;
            nation.Stock[(int)material] += amount;
        }
    }

    private static void RailDetour(Simulation game, int lineId)
    {
        var service = game.State.Railways[lineId];
        var origin = game.State.Buildings[service.From];
        var destination = game.State.Buildings[service.To];
        var train = game.State.Trains.Values.First();
        service.Health = 5;
        Check(game.DispatchTrack(service) is null, "A damaged single line must suspend service");
        var at = origin.Position + new Point(11, -14);
        Check(game.Place(0, BuildingKind.FreightStation, at, out string issue), issue);
        var relay = game.At(at)!;
        relay.Progress = 1;
        game.State.RoadRevision++;
        // Build both links in reverse direction to check path ordering.
        var problem = game.BuildRail(0, relay.Id, origin.Id) ?? game.BuildRail(0, destination.Id, relay.Id);
        Check(problem is null, $"Diversion track survey {problem}");
        var spans = game.State.Railways.Values.Where(l => l != service).ToArray();
        foreach (var span in spans) span.Construction = 1;
        var route = game.DispatchTrack(service);
        Check(route?.Via == relay.Id && route.Path.First() == service.Path.First() &&
            route.Path.Last() == service.Path.Last() && route.Length > service.Length, "Expected one two-span bypass");
        spans[0].Closed = true;
        Check(game.DispatchTrack(service) is null, "An order to close a leg must block the bypass");
        spans[0].Closed = false;
        service.Closed = true;
        Check(game.DispatchTrack(service) is null, "Do not bypass a deliberate service suspension");
        service.Closed = false;
        Check(game.AttachCoach(0, train.Id) is null, "Coach for the diversion");
        var rider = game.State.Citizens.Values.First(c => c.Nation == 0 && c.Workplace == origin.Id &&
            game.Workers(origin.Id) > 1);
        rider.Position = game.BuildingEntrance(origin);
        Check(game.BoardTrain(0, train.Id, [rider.Id]) == 1, "A usable bypass permits boarding");
        float fuel = game.LocalStock(origin, Resource.Fuel);
        for (int i = 0; i < 80 && !train.Moving; i++) game.Advance();
        Check(train.Moving && train.Load > 0 && train.Via == relay.Id &&
            game.State.Trains.Values.Count(t => t.Moving) == 1 &&
            game.LocalStock(origin, Resource.Fuel) == fuel - Simulation.RailFuel(route!.Length),
            $"The bypass needs its full fuel and both block reservations. {train.Status}");
        var mid = game.TrainLocation(train);
        // Stop the second engine so it cannot immediately enter the repaired track.
        game.State.Trains.Values.Last().Reserve = 1000;
        Check(game.RepairRail(0, service.Id) is null && game.TrainLocation(train) == mid &&
            game.DispatchTrack(service) == service, "Repair reopens the direct track for later departures only");
        var loaded = Simulation.Load(game.Rules, game.Save());
        float shipment = train.Load;
        var full = Simulation.Load(game.Rules, game.Save());
        var receiver = full.State.Buildings[destination.Id];
        float extra = full.DepotCapacity(receiver, Resource.Steel) - full.LocalStock(receiver, Resource.Steel);
        receiver.Inventory![(int)Resource.Steel] += extra;
        full.State.Nations[0].Stock[(int)Resource.Steel] += extra;
        var held = full.State.Trains[train.Id];
        float starting = full.State.Nations[0].Amount(Resource.Steel);
        for (int i = 0; i < 320 && held.Load > 0; i++) full.Advance();
        Check(held is { Returning: false, Load: 0, Delivered: 0 } &&
            Math.Abs(full.State.Nations[0].Amount(Resource.Steel) - starting - shipment) < .001f,
            $"Return rejected freight without sale or loss. {held.Status}, {held.Load}");
        float remaining = full.LocalStock(full.State.Buildings[origin.Id], Resource.Fuel);
        for (int i = 0; i < 32; i++) full.Advance();
        Check(held.Load == 0 && !held.Moving && full.LocalStock(full.State.Buildings[origin.Id], Resource.Fuel) == remaining,
            "A full destination should stop repeat dispatches without fuel loss");
        for (int i = 0; i < 120 && train.Delivered == 0; i++)
        {
            game.Advance();
            loaded.Advance();
        }
        Check(train.Delivered == shipment && train.Via == 0 && rider.Embarked == 0 && train.PassengerTrips == 1 &&
            spans.All(s => s.Health < 100) && game.Save() == loaded.Save(), "Diversion wear, one delivery and saved passenger identity");
        Console.WriteLine("Damaged direct track, reserved diversion, full fuel, reversed links, mid-trip repair and reload passed.");
    }

    private static void RailPassengers(Simulation game, int lineId)
    {
        var line = game.State.Railways[lineId];
        var train = game.State.Trains.Values.First();
        train.Returning = true;
        var station = game.State.Buildings[line.To];
        var destination = game.State.Buildings[line.From];
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        foreach (var kind in new[] { Resource.Tools, Resource.Wood, Resource.Steel })
        {
            station.Inventory![(int)kind] += 20;
            game.State.Nations[0].Stock[(int)kind] += 20;
        }
        float steel = game.State.Nations[0].Amount(Resource.Steel);
        Check(game.AttachCoach(1, train.Id) != null && game.AttachCoach(0, train.Id) == null &&
            game.AttachCoach(0, train.Id) != null && game.State.Nations[0].Amount(Resource.Steel) == steel - 6,
            "A domestic coach has one owner and a real one-time cost");
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var soldier = people[0];
        var worker = people[1];
        var migrant = people[2];
        var door = game.BuildingEntrance(station);
        foreach (var c in people)
        {
            c.Position = door;
            c.Path.Clear();
            c.Waypoint = 0;
            c.Workplace = 0;
            c.WorkOrder = WorkerOrder.Hold;
            c.NextAction = game.Time + 2;
            c.Activity = Activity.Idle;
        }
        people[3].Workplace = station.Id;
        people[3].Activity = Activity.Working;
        people[4].Cargo = 1;
        soldier.Unit = UnitKind.Infantry;
        var company = game.FormCompany(0, [soldier.Id], "Rail Guard")!;
        migrant.Home = 0;
        migrant.Migration = new ResidenceMove { Destination = hall.Id, BeganDay = game.Day, Reason = "Moving home" };
        game = Simulation.Load(game.Rules, game.Save());
        train = game.State.Trains[train.Id];
        Check(game.BoardTrain(0, train.Id, [worker.Id, worker.Id, soldier.Id, people[3].Id, people[4].Id]) == 2 &&
            game.BoardTrain(0, train.Id, [worker.Id]) == 0, "No double boarding, cargo abandonment or removal of the last crew");
        var cancel = Simulation.Load(game.Rules, game.Save());
        cancel.ToggleRail(0, line.Id);
        for (int i = 0; i < game.Rules.TickRate; i++) cancel.Advance();
        Check(cancel.State.Trains[train.Id].Passengers is { Length: 0 } &&
            cancel.State.Citizens[worker.Id].Embarked == 0, "A closure before departure lets passengers leave");
        var fuel = game.State.Nations[0].Amount(Resource.Fuel);
        for (int i = 0; i < game.Rules.TickRate && !train.Moving; i++) game.Advance();
        Check(train.Moving && train.Passengers?.Length == 3 && game.State.Citizens[migrant.Id].Embarked == train.Id &&
            game.State.Nations[0].Amount(Resource.Fuel) == fuel - MathF.Ceiling(line.Length / 35),
            $"A relocating resident takes a faster train. {train.Status} with {train.Passengers?.Length} aboard");
        Check(game.PopulationSurvey(0, PopulationMap.Present).Count(p => p.Presence == PopulationPresence.Passenger) == 3 &&
            !game.PopulationSurvey(1, PopulationMap.Present).Any(p => p.Presence == PopulationPresence.Passenger) &&
            game.Command(0, [soldier.Id], Order.Hold, door, Formation.Line) == 0 && game.LeaveTrain(0, train.Id) == 0,
            "Travellers are present once and unavailable to ground orders while moving");
        var disruption = Simulation.Load(game.Rules, game.Save());
        disruption.State.Buildings[destination.Id].Health = 0;
        disruption.State.Citizens[worker.Id].Health = 0;
        for (int i = 0; i < game.Rules.TickRate * 12; i++) disruption.Advance();
        Check(!disruption.State.Citizens.ContainsKey(worker.Id) && !disruption.State.Buildings.ContainsKey(destination.Id) &&
            disruption.State.Trains[train.Id] is { Passengers.Length: 0, PassengerTrips: 2 } &&
            disruption.State.Citizens[soldier.Id].Embarked == 0 && disruption.State.Citizens[migrant.Id].Embarked == 0,
            "A casualty frees a seat and surviving passengers safely leave at a destroyed platform");
        var restored = Simulation.Load(game.Rules, game.Save());
        game.ToggleRail(0, lineId);
        restored.ToggleRail(0, lineId);
        for (int i = 0; i < game.Rules.TickRate * 15 && train.Moving; i++)
        {
            game.Advance();
            restored.Advance();
        }
        Check(train.PassengerTrips == 3 && train.Passengers is { Length: 0 } && game.Save() == restored.Save() &&
            game.State.Citizens[soldier.Id].Company == company.Id && game.State.Citizens[migrant.Id].Migration?.Destination == hall.Id &&
            people.Take(3).All(c => game.State.Citizens[c.Id].Embarked == 0 &&
                game.State.Citizens[c.Id].Position.DistanceTo(game.BuildingEntrance(destination)) < 5),
            "Closing an occupied line preserves the journey, identities, company, housing reservation and save state");
        for (int i = 0; i < game.Rules.TickRate * 22 && game.State.Citizens[migrant.Id].Migration != null; i++) game.Advance();
        Check(game.State.Citizens[migrant.Id].Home == hall.Id, "A rail passenger walks the last leg and occupies the reserved home");
        Console.WriteLine("Rail coach: staff, fuel, boarding, privacy, troop identity, migration, closure and reload passed.");
    }

    private static void InternationalRail(Simulation world, int origin, int destination, bool customs = false)
    {
        var rules = world.Rules;
        world.State.World = world.State.World with { Diplomacy = true };
        foreach (var country in world.State.Nations) country.Computer = false;
        var source = world.State.Buildings[origin];
        var receiver = world.State.Buildings[destination];
        source.Settlement = world.State.Settlements.Values.Single(town => town.Nation == 0 && town.Capital).Id;
        receiver.Nation = 1;
        // This foreign platform lies beyond its country's capital catchment.
        receiver.Settlement = world.State.NextSettlementId++;
        world.State.Settlements.Add(receiver.Settlement, new Settlement
        {
            Id = receiver.Settlement, Nation = 1, Name = "Frontier Crossing", Center = receiver.Position,
            AnchorBuilding = receiver.Id, FoundedDay = world.Day
        });
        source.Inventory![(int)Resource.Iron] = 18;
        world.State.Nations[0].Stock[(int)Resource.Iron] += 18;
        foreach (var station in new[] { source, receiver })
        {
            var worker = world.State.Citizens.Values.First(c => c.Nation == station.Nation);
            worker.Workplace = station.Id;
            worker.Position = world.BuildingEntrance(station);
            worker.Activity = Activity.Working;
        }
        Check(world.SurveyRail(0, origin, destination).Problem is not null, "A foreign rail station requires permission");
        int Sign(TreatyKind kind, int amount)
        {
            bool duty = customs && kind == TreatyKind.IronSupply;
            var proposal = world.ProposeTreaty(1, 0, kind, 24, duty ? 5 : amount, tariffPercent: duty ? 20 : 0);
            Check(proposal.Offer is not null && world.AnswerTreaty(0, proposal.Offer.Id, true) is null, $"Rail agreement {proposal.Problem}");
            return proposal.Offer!.Id;
        }
        int access = Sign(TreatyKind.FreightAccess, 0);
        Check(world.SurveyRail(0, origin, destination).Problem is not null, "Freight access alone cannot fund a foreign railway");
        int contract = Sign(TreatyKind.IronSupply, 4);
        string? issue = world.BuildRail(0, origin, destination);
        Check(issue is null, $"A freight agreement enables construction. {issue}");
        var line = world.State.Railways.Values.Single();
        int dayTicks = (int)(rules.SecondsPerDay * rules.TickRate);
        for (int i = 0; i < dayTicks && line.Construction < 1; i++) world.Advance();
        Check(world.CommissionTrain(0, line.Id, Resource.Wood, 0) is not null &&
            world.CommissionTrain(0, line.Id, Resource.Iron, 4) is null, $"Commission contracted goods only. Progress {line.Construction}");
        var train = world.State.Trains.Values.Single();
        float fuel = world.LocalStock(source, Resource.Fuel);
        for (int i = 0; i < dayTicks * 3 && train.TreatyId == 0; i++) world.Advance();
        Check(train.Moving && train.TreatyId == contract && train.Load == 3 && world.LocalStock(source, Resource.Iron) == 15 &&
            world.State.Treaties[contract].IronDelivered == 0 &&
            world.LocalStock(source, Resource.Fuel) == fuel - 2 * MathF.Ceiling(line.Length / 35) &&
            !world.State.Citizens.Values.Any(c => c.Freight?.TreatyId == contract),
            $"Pay round-trip fuel at dispatch and avoid duplicate carriers. {train.Status}, freight {train.Load}, fuel {world.LocalStock(source, Resource.Fuel)}");
        var restored = Simulation.Load(rules, world.Save());
        if (customs) Simulation.Load(rules, world.Save()).VerifyExportRail(train.Id, contract);
        var recalled = Simulation.Load(rules, world.Save());
        Check(recalled.RevokeTreaty(1, access), "Revoke rail access in transit");
        float before = world.State.Nations[1].Amount(Resource.Gold);
        float seller = world.State.Nations[0].Amount(Resource.Gold);
        for (int i = 0; i < dayTicks - 1 && (train.TreatyId != 0 || recalled.State.Trains[train.Id].TreatyId != 0); i++)
        {
            world.Advance();
            restored.Advance();
            recalled.Advance();
        }
        Check(world.Save() == restored.Save() && train.Load == 0 && train.Delivered == 3 && train.TreatyId == 0 &&
            world.State.Treaties[contract].DutiesRetained == (customs ? 1 : 0) &&
            world.State.Treaties[contract].IronDelivered == 3 && world.LocalStock(receiver, Resource.Iron) == 3 &&
            world.State.Nations[1].Amount(Resource.Gold) == before - 4 && world.State.Nations[0].Amount(Resource.Gold) == seller + 4,
            $"One payment on arrival after a reload. {train.Status}, delivered {train.Delivered}, balance {before} → {world.State.Nations[1].Amount(Resource.Gold)}");
        Check(recalled.State.Treaties[contract].IronDelivered == 0 && recalled.State.Trains[train.Id] is { Load: 0, Delivered: 0, TreatyId: 0 } &&
            recalled.State.Treaties[contract].DutiesRetained == 0 &&
            recalled.LocalStock(recalled.State.Buildings[origin], Resource.Iron) == 18 &&
            recalled.State.Nations[1].Amount(Resource.Gold) == before && recalled.State.Nations[0].Amount(Resource.Gold) == seller,
            "A revoked shipment returns to its staffed origin without charging either party");
        var exports = world.State.Settlements[source.Settlement].Accounts?.Outgoing;
        var imports = world.State.Settlements[receiver.Settlement].Accounts?.Incoming;
        Check(exports?.GetValueOrDefault(Resource.Iron) == 3 && imports?.GetValueOrDefault(Resource.Iron) == 3 &&
            recalled.State.Settlements[source.Settlement].Accounts?.Outgoing is null &&
            recalled.State.Settlements[receiver.Settlement].Accounts?.Incoming is null,
            "Both settlement ledgers credit only the delivered load");
        var snapshot = CampaignSnapshot.Capture(world.State);
        snapshot.Settlements[source.Settlement].Accounts!.Outgoing![Resource.Iron] = 6;
        Check(exports![Resource.Iron] == 3,
            "A detached save never shares mutable delivery records");
        Console.WriteLine("Treaty rail delivery, settlement ledgers, fuel, reload and unpaid recall passed.");
    }

    internal static void Victory(Balance rules, AgesSettings? ages = null, int seed = 42)
    {
        Check((new WorldSettings(MapSize.Small, 1, Victory: VictoryMode.Dominion)).Problem is not null, "Solo dominion is rejected");
        var world = Simulation.New(rules, seed, world: WorldSettings.Standard with
        { Spectator = true, Victory = VictoryMode.Endurance, EnduranceDay = 30, Ages = ages });
        Check(world.State.Nations.All(n => n.Computer) && world.State.VictoryOutcome is null, "Spectator starts all seats as real AI");
        string snapshot = world.Save();
        world.SetObservationNation(-1);
        Check(world.Save() == snapshot, "Changing observers does not modify authoritative state");
        world.State.Tick = (long)rules.TickRate * (int)rules.SecondsPerDay * 29 - 1;
        world.State.LastDay = 29;
        world.Advance();
        Check(world.State.VictoryOutcome is { Mode: VictoryMode.Endurance, Day: 30, Winners.Length: > 0 }, "Endurance resolves on the selected boundary");
        var loaded = Simulation.Load(rules, world.Save());
        long winningTick = loaded.State.VictoryOutcome!.Tick;
        for (int i = 0; i < rules.TickRate * 20; i++) loaded.Advance();
        Check(loaded.Tick > winningTick && loaded.State.VictoryOutcome.Tick == winningTick, "Continuing a loaded outcome does not award it twice");
        var empty = Simulation.Load(rules, snapshot);
        foreach (var citizen in empty.State.Citizens.Values) citizen.Health = 0;
        empty.State.Tick = (long)rules.TickRate * (int)rules.SecondsPerDay * 29 - 1;
        empty.State.LastDay = 29;
        empty.Advance();
        Check(empty.State.VictoryOutcome is { Winners.Length: 0 }, "A campaign without survivors concludes without a victor");
        var opening = Simulation.New(rules, seed, world: WorldSettings.Standard with { Victory = VictoryMode.Prosperity, Ages = ages });
        Check(!opening.CampaignProgress(0).Qualifies, "Opening savings alone cannot satisfy prosperity");
        Check(opening.State.Atlas[0].Statistics.Length == 3 && opening.State.Atlas[0].Statistics.All(s => s.Population == 5),
            "Historical statistics record actual population by nation");
        var union = Simulation.New(rules, seed, world: new WorldSettings(MapSize.Standard, 2, Diplomacy: true, Victory: VictoryMode.DiplomaticUnion, Ages: ages));
        foreach (var faction in union.State.Nations)
        {
            faction.Stock[(int)Resource.Gold] += 220;
            faction.Stock[(int)Resource.Food] += 120;
            foreach (var citizen in union.State.Citizens.Values.Where(c => c.Nation == faction.Id))
            {
                citizen.Happiness = 88;
                citizen.Wealth = 16;
            }
        }
        Check(!union.CampaignProgress(0).Qualifies, "A peaceful opening has no ratified political union");
        for (int i = 0; i < 2; i++)
        {
            Check(union.SendAid(0, 1, 64) && union.SendAid(1, 0, 64), "Both treasuries transfer actual diplomacy aid");
        }
        var offer = union.ProposeTreaty(0, 1, TreatyKind.Federation, 56);
        string? answer = offer.Offer is not null ? union.AnswerTreaty(1, offer.Offer.Id, true) : offer.Problem;
        Check(answer is null && union.CampaignProgress(0).Qualifies &&
            union.State.VictoryOutcome is null && union.State.Treaties.Values.Any(t => t.ProposerYes > 0 && t.ReceiverYes > 0),
            $"Federation requires two ratifications and sustained membership rather than an immediate win. {answer} {union.CampaignProgress(0).Status}");
        for (int i = 0; i < rules.TickRate * rules.SecondsPerDay * 20; i++) union.Advance();
        Check(union.ClosingAccountFor(0, 0)?.Progress is { SustainedDays: 20, RequiredDays: 20 },
            "The closing report includes the deciding day of a shared diplomatic win");
        Check(union.State.VictoryOutcome is { Mode: VictoryMode.DiplomaticUnion, Winners.Length: 2 },
            "Twenty days of ratified union produce a shared victory");
        Console.WriteLine("Campaign outcome: scenario validation, all-AI observation, recorded metrics, bilateral ratification, endurance and continuation after a reload.");
    }

    private static void ScientificAndProsperity(Balance rules)
    {
        var science = Simulation.New(rules, 42, world: WorldSettings.Standard with { Victory = VictoryMode.Scientific });
        var faction = science.State.Nations[0];
        faction.Research.Completed.UnionWith(rules.Technologies.GroupBy(entry => entry.Value.Field)
            .SelectMany(branch => branch.Take(2)).Select(entry => entry.Key).Append("steam-engines"));
        faction.Stock[(int)Resource.Food] += 160;
        faction.Stock[(int)Resource.Steel] = 36;
        faction.Stock[(int)Resource.Tools] = 24;
        faction.Stock[(int)Resource.Textiles] = 16;
        Point site = Enumerable.Range(0, 24).Select(i => faction.Capital + Point.Polar(i * MathF.Tau / 24, 13))
            .First(p => science.PlacementProblem(0, BuildingKind.ResearchInstitute, p) is null);
        Check(science.Place(0, BuildingKind.ResearchInstitute, site, out _) && faction.Amount(Resource.Steel) == 0,
            "A scientific campaign must pay industrial materials for its institute");
        var institute = science.At(site)!;
        institute.Progress = 1;
        science.State.RoadRevision++;
        Check(!science.CampaignProgress(0).Qualifies, "A completed but unstaffed national project cannot qualify");
        for (int i = 0; i < rules.TickRate * rules.SecondsPerDay * 12 && science.State.VictoryOutcome is null; i++) science.Advance();
        Check(science.State.VictoryOutcome is { Mode: VictoryMode.Scientific, Winners.Length: 1 } &&
            science.State.VictoryOutcome.Winners[0] == 0, "Sustained real staffing earns a scientific campaign victory");

        Prosperity();
    }

    internal static void Prosperity(AgesSettings? ages = null, int seed = 42)
    {
        var localRules = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
        localRules.StartingCitizens = 20;
        localRules.Buildings[BuildingKind.TownHall].Housing = 40;
        var prosperity = Simulation.New(localRules, seed, world: new WorldSettings(MapSize.Small, 1, Victory: VictoryMode.Prosperity, Ages: ages));
        var treasury = prosperity.State.Nations[0];
        treasury.Stock[(int)Resource.Gold] = 800;
        Point forest = prosperity.Terrain.Deposits.First(d => d.Kind == DepositKind.Forest).Position;
        var residents = prosperity.State.Citizens.Values.ToArray();
        foreach (var resident in residents) resident.Happiness = 85;
        Check(!prosperity.CampaignProgress(0).Qualifies, "A wealthy but unemployed nation fails the prosperity threshold");
        Check(prosperity.OrderWorkers(0, residents.Select(c => c.Id), forest, prosperity.GatherAt(forest, 0)) >= 15,
            "Most households have real work in the sustained prosperity scenario");
        for (int i = 0; i < localRules.TickRate * localRules.SecondsPerDay * 16 && prosperity.State.VictoryOutcome is null; i++)
        {
            if (i % (localRules.TickRate * (int)localRules.SecondsPerDay) == 0)
                treasury.Store(Resource.Food, 60, prosperity.Storage(0, Resource.Food));
            prosperity.Advance();
        }
        Check(prosperity.State.VictoryOutcome is { Mode: VictoryMode.Prosperity, Winners.Length: 1 },
            $"Real employment, housing, food availability and wellbeing sustain prosperity. {prosperity.CampaignProgress(0).Status}");
        Console.WriteLine("Sustained prosperity with real employment and a failed wealth-only claim passed.");
    }

    private static void Fleet(Balance rules)
    {
        var world = Simulation.New(rules, 42);
        Point capital = world.State.Nations[0].Capital;
        var candidates = Enumerable.Range(0, 3600).Select(i => capital + Point.Polar(i * 2.399963f, 6 + MathF.Sqrt(i) * 1.32f));
        Building? dock = null;
        foreach (Point point in candidates)
        {
            if (!world.Terrain.Walkable(point) || !world.Place(0, BuildingKind.Dock, point, out _)) continue;
            dock = world.At(point);
            break;
        }
        Check(dock is not null && world.Berth(dock.Position) is not null, "A real coastal berth can be placed");
        dock!.Progress = 1;
        world.State.RoadRevision++;
        for (int i = 0; i < rules.TickRate * 16; i++) world.Advance();
        Check(world.LayKeel(0, dock.Id, VesselKind.CoastalScout) is null, "Staffed docks can order a funded scout vessel");
        for (int i = 0; i < rules.TickRate * 65 && world.State.Vessels.Count == 0; i++) world.Advance();
        var ship = world.State.Vessels.Values.FirstOrDefault(vessel => vessel.Nation == 0);
        Check(ship is not null && ship.Crew.Length == 1 && world.State.Citizens[ship.Crew[0]].Embarked == ship.Id &&
            !world.CanOrder(world.State.Citizens[ship.Crew[0]], 0), $"Launching uses an existing citizen who leaves the land workforce. " +
            $"Build progress {dock.VesselWork?.Progress}, port staff {world.Workers(dock.Id)} at {dock.Position}, open berth {world.Berth(dock.Position)}.");
        Point berth = ship!.Position;
        var destination = Enumerable.Range(0, 24).Select(i => berth + Point.Polar(i * MathF.Tau / 24, 22))
            .First(point => world.Water.Route(berth, point).Count > 0);
        Check(!world.Sail(0, ship.Id, capital) && world.Sail(0, ship.Id, destination), "Vessels travel through water and cannot sail to land");
        world.Advance();
        var loaded = Simulation.Load(rules, world.Save());
        for (int i = 0; i < rules.TickRate * 12; i++)
        {
            world.Advance();
            loaded.Advance();
        }
        Check(ship.Position.DistanceTo(destination) < .01f && loaded.Save() == world.Save(), "An underway naval route continues unchanged after load");
        Check(world.Sail(0, ship.Id, berth), "Return along a valid route");
        for (int i = 0; i < rules.TickRate * 12 && ship.Moving; i++) world.Advance();
        float original = world.State.Nations[0].Amount(Resource.Wood);
        Check(world.TransferShipCargo(0, ship.Id, dock.Id, Resource.Wood, 6, load: true) == 6 &&
            world.State.Nations[0].Amount(Resource.Wood) == original - 6, "The cargo hold takes real stock at a berth");
        Check(world.TransferShipCargo(0, ship.Id, dock.Id, Resource.Wood, 6, load: false) == 6 &&
            world.State.Nations[0].Amount(Resource.Wood) == original, "Unloading exactly restores the stock");
        Check(world.OrderSeaPatrol(0, ship.Id, berth) is not null && world.OrderSeaPatrol(1, ship.Id, destination) is not null &&
            world.OrderSeaPatrol(0, ship.Id, destination) is null && ship.Patrolling &&
            world.OrderSeaPatrol(0, ship.Id, capital) is not null && ship.Patrolling, "Only valid naval patrol orders replace the course");
        int launches = world.State.History.Count(h => h.Kind == HistoricalEventKind.Voyage);
        var copy = Simulation.Load(rules, world.Save());
        bool turned = false, returned = false;
        for (int i = 0; i < rules.TickRate * 24 && !returned; i++)
        {
            world.Advance();
            copy.Advance();
            Check(world.Water.Open(ship.Position) && ship.Moving, "The patrol follows navigable segments between both ends");
            if (ship.Position.DistanceTo(destination) < .01f)
            {
                turned = true;
                copy = Simulation.Load(rules, copy.Save());
            }
            if (turned && ship.Position.DistanceTo(berth) < .01f) returned = true;
        }
        Check(returned && ship.Patrolling && ship.Path[^1] == destination && world.Save() == copy.Save() &&
            world.State.History.Count(h => h.Kind == HistoricalEventKind.Voyage) == launches,
            "A two-way patrol reverses after reload without logging a new voyage on each leg");
        Check(world.OrderSeaPatrol(0, ship.Id, null) is null && !ship.Moving && !ship.Patrolling &&
            world.OrderSeaPatrol(0, ship.Id, destination) is null && world.Sail(0, ship.Id, destination) &&
            !ship.Patrolling, "Both cancellation and a new sail command supersede patrol");
        Console.WriteLine("Coastal patrol, return leg, interruption and deterministic reload passed.");
        Console.WriteLine("Naval opening: staffed coastal launch, real crew, water-only travel, cargo and mid-voyage reload.");
    }

    private static void VerifyCouncilVotes(Balance rules)
    {
        rules.StartingCitizens = 24;
        Simulation Create(Government government)
        {
            var profiles = rules.Nations.CampaignProfiles(3, 42);
            profiles[0] = profiles[0] with { Government = government, Traits = [] };
            return Simulation.New(rules, 42, profiles, new WorldSettings(LocalStores: true, MonetaryEconomy: true));
        }
        var game = Create(Government.Commonwealth);
        var nation = game.State.Nations[0];
        var adults = game.State.Citizens.Values.Where(c => c.Nation == 0 && c.Adult).ToArray();
        foreach (var voter in adults)
        {
            voter.Hunger = 0;
            voter.Happiness = 60;
            voter.Wealth = 1;
        }
        string before = game.Save();
        var preview = game.PreviewCouncil(0, CivicPolicy.Rationing);
        Check(game.Save() == before && preview.Yes == 0 && preview.No == adults.Length,
            "Preview uses real eligible adults and does not consume an ID or influence its own vote");
        var motion = game.ProposePolicy(0, CivicPolicy.Rationing).Motion!;
        Check(motion.Opening!.Groups.SequenceEqual(preview.Groups), "Submitting the preview changed the ballot");
        nation.Money.PricePressure = 1.64f;
        var pressure = game.PollCouncil(motion);
        Check(pressure.Yes > 0 && pressure.Reasons.Any(r => r.Reason == VoteReason.Prices && r.For > 0),
            "Price pressure must sway cash-poor households");
        nation.Money.PricePressure = 1;
        foreach (var voter in adults) voter.Hunger = 45;
        var hungry = game.PollCouncil(motion);
        Check(hungry.Yes == adults.Length && hungry.Reasons.Any(r => r.Reason == VoteReason.Hunger && r.For == adults.Length)
            && motion.Opening.Yes == 0, "Hunger moved support without rewriting opening opinions");
        var snapshot = CampaignSnapshot.Capture(game.State);
        Check(!ReferenceEquals(motion.Opening.Groups, snapshot.Motions[motion.Id].Opening!.Groups),
            "The background writer needs its own copy of group votes");
        var resumed = Simulation.Load(rules, game.Save());
        while (game.Day < motion.DecisionDay) { game.Advance(); resumed.Advance(); }
        Check(game.Save() == resumed.Save() && motion.Decision is { } vote && vote.Yes == motion.Yes &&
            vote.No == motion.No && motion.Opening.Yes == 0, "Retain the decision through a reload during debate");
        foreach (var voter in adults) voter.Hunger = 95;
        Check(game.CouncilForecast(motion) == (motion.Yes, motion.No), "Later hunger revised an earlier decision");
        motion.Opening = motion.Decision = null;
        var legacy = Simulation.Load(rules, game.Save()).State.Motions[motion.Id];
        Check(legacy.Opening is null && legacy.Decision is null && legacy.Yes == motion.Yes && legacy.No == motion.No &&
            game.CouncilForecast(legacy) == (motion.Yes, motion.No),
            "Do not invent group totals for an earlier campaign");

        foreach (var government in new[] { Government.Monarchy, Government.Parliamentary, Government.Directorate })
        {
            var world = Create(government);
            var voters = world.State.Citizens.Values.Where(p => p.Nation == 0 && p.Adult).ToArray();
            int leader = world.State.Nations[0].Leader!.Citizen;
            voters.First(v => v.Id != leader).Unit = UnitKind.Infantry;
            foreach (var voter in voters) voter.Household = voters[voter.Id % 3].Id;
            var poll = world.PreviewCouncil(0, CivicPolicy.Education);
            Check(poll.Yes + poll.No == (government == Government.Monarchy ? 1 :
                government == Government.Directorate ? 2 : 3), "Respect each government's franchise");
        }
        var industrial = Create(Government.Commonwealth);
        var hall = industrial.State.Buildings.Values.First(b => b.Nation == 0);
        var plant = new Building { Id = industrial.State.NextId++, Nation = 0, Kind = BuildingKind.Foundry,
            Position = hall.Position + new Point(8, 0), Progress = 1, Health = 100, Factory = new FactoryOperation() };
        industrial.State.Buildings.Add(plant.Id, plant);
        foreach (var worker in industrial.State.Citizens.Values.Where(c => c.Nation == 0))
        {
            worker.Workplace = plant.Id;
            worker.Home = hall.Id;
            worker.Happiness = 60;
        }
        var clean = industrial.PreviewCouncil(0, CivicPolicy.CleanAir);
        plant.Factory.Pollution = 8;
        var exposed = industrial.PreviewCouncil(0, CivicPolicy.CleanAir);
        Check(exposed.Groups.Single().Interest == PoliticalInterest.Industry && exposed.Yes > clean.Yes &&
            exposed.Reasons.Any(r => r.Reason == VoteReason.Pollution), "Industrial households react to pollution at home");
        industrial.State.Nations[0].MissedPay = industrial.State.Citizens.Values.Where(c => c.Nation == 0)
            .Select(c => new PayShortfall(c.Id, c.Name, "Ironworker", 1, false)).ToList();
        var unpaid = industrial.PreviewCouncil(0, CivicPolicy.CleanAir);
        Check(unpaid.Yes < exposed.Yes && unpaid.Reasons.Any(r => r.Reason == VoteReason.Pay && r.Against > 0),
            "Overdue pay should affect support for additional spending");
        Console.WriteLine("Council groups, opening snapshot, price pressure, hunger, pollution, unpaid wages and four electorates passed.");
    }

    private static void CouncilAndResearch(Balance rules)
    {
        var world = Simulation.New(rules, 42);
        var capital = world.State.Nations[0].Capital;
        Check(world.State.Citizens.Values.Where(c => c.Nation == 0).Select(c => c.Household).Distinct().Count() == 5,
            "Five starting households retain separate identities inside one Hall");
        var (motion, error) = world.ProposePolicy(0, CivicPolicy.PublicWorks);
        Check(motion is { Status: MotionStatus.Pending } && error is null, "A serving leader sponsors a public works motion");
        Check(world.QueueTechnology(0, "crop-rotation") is not null && world.QueueTechnology(0, "crop-selection") is null &&
            world.QueueTechnology(0, "surveying") is null, "Research validates prerequisites and can queue distinct branches");
        Point civicAt = capital + new Point(12, 1);
        Check(world.Place(0, BuildingKind.CivicOffice, civicAt, out _), "Place a real research facility");
        world.At(civicAt)!.Progress = 1;
        world.State.RoadRevision++;
        var loaded = Simulation.Load(rules, world.Save());
        for (int i = 0; i < rules.TickRate * 45; i++)
        {
            world.Advance();
            loaded.Advance();
        }
        var programme = world.State.Nations[0].Research;
        Check(programme.Completed.SetEquals(["crop-selection", "surveying"]) && programme.Funded.Count == 2,
            "Staff complete independent branches with real funding");
        Check(world.PolicyActive(0, CivicPolicy.PublicWorks) && motion!.Yes > motion.No && motion.Status == MotionStatus.Enacted,
            "A funded council motion becomes active after its decision date");
        Check(world.Save() == loaded.Save(), "The council vote and research queue continue deterministically after reload");
        var selected = world.State.Atlas[0].Decode(0);
        string current = world.Save();
        Check(selected.Length == world.State.Atlas[0].Resolution * world.State.Atlas[0].Resolution && world.Save() == current,
            "Historical atlas decoding does not change live campaign state");
        Console.WriteLine("Civic history and research: distinct households, a funded vote, independent research branches and read-only atlas frames.");
    }

    private static void Relocation(Balance rules)
    {
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true });
        var hall = world.State.Buildings.Values.First(b => b.Nation == 0);
        hall.HousingCapacity = 2;
        foreach (var person in world.State.Citizens.Values.Where(p => p.Nation == 0)) person.Happiness = 25;
        Point at = hall.Position + new Point(-20, -10);
        Check(world.Place(0, BuildingKind.House, at, out _), "Prepare a vacant destination for a real residential move");
        var home = world.At(at)!;
        home.Progress = 1;
        world.State.RoadRevision++;
        int limit = (int)(rules.TickRate * rules.SecondsPerDay * 2);
        while (limit-- > 0 && !world.State.Citizens.Values.Any(p => p.Nation == 0 && p.Migration is not null)) world.Advance();
        var traveller = world.State.Citizens.Values.FirstOrDefault(p => p.Nation == 0 && p.Migration is not null);
        Check(traveller is { Home: 0 } && traveller.Migration!.Destination == home.Id, "An unhappy household books a real reachable destination");
        var restored = Simulation.Load(rules, world.Save());
        for (int i = 0; i < rules.TickRate * 22; i++)
        {
            world.Advance();
            restored.Advance();
        }
        Check(traveller!.Home == home.Id && traveller.Migration is null && world.Population(0) >= 5 && world.Save() == restored.Save(),
            "Residential travellers keep their identity and finish after a mid-route save");
        Console.WriteLine("Relocation: overcrowded residents walk to real vacancies and survive a mid-journey reload.");
    }

    private static void Diplomacy(Balance rules)
    {
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        Check(!world.MayFight(0, 1), "New diplomatic campaigns start at peace");
        Point at = world.State.Nations[0].Capital + new Point(0, 11);
        Check(world.Place(0, BuildingKind.Gate, at, out _), "Place a controlled border gate");
        var gate = world.At(at)!;
        gate.Progress = 1;
        world.State.RoadRevision++;
        Check(world.BlocksMovement(1, at), "Peace alone does not grant military passage");
        void Sign(int proposer, int receiver, TreatyKind type, int duration = 16, float tribute = 0)
        {
            var (offer, problem) = world.ProposeTreaty(proposer, receiver, type, duration, tribute);
            Check(offer is not null && world.AnswerTreaty(receiver, offer.Id, true) is null, $"Sign {type}. {problem}");
        }
        int beforePassage = world.State.RoadRevision;
        Sign(1, 0, TreatyKind.MilitaryAccess, 3);
        Check(!world.BlocksMovement(1, at) && world.State.RoadRevision > beforePassage,
            "An access treaty opens the same gate used by navigation and refreshes its routes");
        int openRevision = world.State.RoadRevision;
        Sign(1, 0, TreatyKind.NonAggression);
        Check(world.State.RoadRevision == openRevision, "Non-aggression does not invalidate routes through unchanged gates");
        Check(world.DeclareWar(1, 0, "Attack") is not null && !world.MayFight(1, 0), "A pact requires explicit acceptance of the breach");
        Sign(1, 0, TreatyKind.DefensiveAlliance);
        Check(world.DeclareWar(2, 1, "Border dispute") is null && world.MayFight(2, 0),
            "An ally joins the defence without making the original signatories hostile");
        Sign(1, 2, TreatyKind.WhitePeace);
        Check(!world.MayFight(2, 1) && !world.MayFight(2, 0), "An agreed white peace ends the coalition's war");
        int settledRevision = world.State.RoadRevision;
        Sign(0, 1, TreatyKind.Tribute, 12, 4);
        Check(world.State.RoadRevision == settledRevision, "Treasury agreements do not invalidate road routes");
        float treasury = world.State.Nations[0].Amount(Resource.Gold);
        for (int i = 0; i < rules.TickRate * rules.SecondsPerDay + 1; i++) world.Advance();
        Check(world.State.Nations[0].Amount(Resource.Gold) >= treasury + 4, "Tribute is transferred from the other treasury");
        int paidRevision = world.State.RoadRevision;
        var tribute = world.State.Treaties.Values.Single(treaty => treaty.Kind == TreatyKind.Tribute);
        Check(world.RevokeTreaty(0, tribute.Id) && world.State.RoadRevision == paidRevision,
            "Cancelling a treasury agreement leaves travel routes available");
        var clone = Simulation.Load(rules, world.Save());
        Check(clone.Save() == world.Save() && clone.MayUseGate(1, 0), "Pending obligations and permissions survive save/load");
        for (int i = 0; i < 8 * rules.TickRate * rules.SecondsPerDay; i++) world.Advance();
        Check(!world.MayUseGate(1, 0) && world.BlocksMovement(1, at), "Expired access closes after the withdrawal window");
        Console.WriteLine("Diplomacy: peace, access, pact breach checks, defensive alliance, tribute, white peace and treaty expiry.");
    }

    private static void LocalInventory(Balance rules)
    {
        var legacy = Simulation.New(rules, 42);
        Point capital = legacy.State.Nations[0].Capital;
        Point paidAt = capital + new Point(12, 1);
        Check(legacy.Place(0, BuildingKind.Farm, paidAt, out _), "Prepare prepaid legacy construction");
        float startingWood = legacy.State.Nations[0].Amount(Resource.Wood);
        var game = Simulation.Load(rules, legacy.Save(), localInventory: true);
        var hall = game.State.Buildings.Values.First(b => b is { Nation: 0, Kind: BuildingKind.TownHall });
        var farm = game.At(paidAt)!;
        Check(game.LocalStock(hall, Resource.Wood) == startingWood && game.ConstructionMaterials(farm, Resource.Wood) ==
            rules.Buildings[BuildingKind.Farm].Cost[Resource.Wood],
            "Migrating prepaid work preserves stock and stages already funded material");

        Point at = capital + new Point(13, -10);
        Check(game.Place(0, BuildingKind.House, at, out _), "Plan a new unfunded house");
        var work = game.At(at)!;
        var crew = game.State.Citizens.Values.Where(p => game.CanOrder(p, 0)).Take(2).ToArray();
        Check(game.OrderConstruction(0, crew.Select(p => p.Id), work.Id) == 2, "Assign builders to the unfunded site");
        Check(game.State.Nations[0].Amount(Resource.Wood) == startingWood && work.Progress == 0,
            "A new order waits for physical supplies and does not instantly debit distant stock");
        int limit = rules.TickRate * 16;
        while (!crew.Any(p => p.Supply is { Collected: true }) && limit-- > 0) game.Advance();
        Check(crew.Any(p => p.Cargo > 0 && p.Supply is { Collected: true }) && work.Progress == 0,
            "A builder carries a real load before construction can begin");
        var resumed = Simulation.Load(rules, game.Save());
        for (int i = 0; i < rules.TickRate * 64; i++)
        {
            game.Advance();
            resumed.Advance();
        }
        var paid = rules.Buildings[BuildingKind.House].Cost[Resource.Wood];
        Check(work.Complete && Math.Abs(game.LocalStock(hall, Resource.Wood) - (startingWood - paid)) < .01f &&
            game.Save() == resumed.Save(), "Delivered material is paid once and an interrupted delivery resumes deterministically");
        Check(game.State.Nations[0].Amount(Resource.Wood) == game.LocalStock(hall, Resource.Wood),
            "National available stock reconciles against the physical depot");

        Point warehouseAt = capital + new Point(-16, 10);
        Check(game.Place(0, BuildingKind.Warehouse, warehouseAt, out _), "Place second depot for physical freight");
        var warehouse = game.At(warehouseAt)!;
        warehouse.Progress = 1;
        game.State.RoadRevision++;
        float conservedWood = game.State.Nations[0].Amount(Resource.Wood);
        Check(game.AssignFreight(0, crew.Select(p => p.Id), hall.Id, warehouse.Id, Resource.Wood, 10, 20) == 2,
            "Assign two freight carriers to the same capped route");
        for (int i = 0; i < rules.TickRate * 40; i++) game.Advance();
        Check(Math.Abs(game.LocalStock(warehouse, Resource.Wood) - 20) < .01f &&
            Math.Abs(game.State.Nations[0].Amount(Resource.Wood) - conservedWood) < .01f,
            "Simultaneous freight reservations prevent duplicate deposits and reconcile material exactly once");
        Console.WriteLine("Local inventory: migration preserves prepaid work, builders carry supplies, and freight routes conserve stock.");
    }

    private static void Companies(Balance rules)
    {
        var world = Simulation.New(rules, 42);
        Point capital = world.State.Nations[0].Capital;
        var soldiers = world.State.Citizens.Values.Where(p => p.Nation == 0).Take(2).ToArray();
        soldiers[0].Unit = UnitKind.Scout;
        soldiers[1].Unit = UnitKind.Infantry;
        soldiers[0].Experience = 32;
        var ids = soldiers.Select(p => p.Id).ToArray();
        var force = world.FormCompany(0, ids, "Alder Guard");
        Check(force is not null && force.Commander == soldiers[0].Id && world.Rank(soldiers[0]) == SoldierRank.Veteran,
            "A real veteran commands the newly formed company");
        Check(world.SetStance(0, ids, SoldierStance.Defend) == 2 && world.SetCompanyRally(0, force!.Id, capital + new Point(10, -3)),
            "A company has explicit stance and an accessible rally");
        Point first = capital + new Point(11, 7), next = capital + new Point(14, 10);
        Check(world.Command(0, ids, Order.Move, first, Formation.Line) == 2 &&
            world.QueueOrders(0, ids, Order.Move, next, Formation.Column) == 2, "Both soldiers queue a distinct second destination");
        var clone = Simulation.Load(rules, world.Save());
        for (int i = 0; i < rules.TickRate * 10; i++)
        {
            world.Advance();
            clone.Advance();
        }
        Check(world.Save() == clone.Save() && soldiers.All(p => p.Orders.Count == 0 && p.Position.DistanceTo(next) < 1.1f),
            "Queued orders run through to their second destination after deterministic reload");
        int before = world.Population(0);
        Check(world.Demobilise(0, [soldiers[0].Id]) == 1 && world.Population(0) == before && soldiers[0].Unit is null &&
            force!.Commander == soldiers[1].Id, "Demobilisation preserves the person and promotes a surviving commander");
        Console.WriteLine("Companies: veteran command, stances, saved order queues, rally points and demobilisation.");
    }

    private static void Reconnaissance(Balance rules)
    {
        var grid = new ReconGrid(new Terrain(42, new WorldSettings(MapSize.Huge)), new VisionRules(), 2);
        var many = Enumerable.Range(0, 5000).Select(cell => new SightObserver(cell, 2, 1.55f, false)).ToArray();
        var explored = new byte[grid.ByteCount];
        grid.BeginSurvey();
        grid.Draw(0, many, explored);
        var original = explored.ToArray();
        long traces = grid.Traces;
        grid.BeginSurvey();
        grid.Draw(0, many, explored);
        grid.Draw(1, [many[0]]);
        Check(traces == many.Length && grid.Traces == traces && explored.SequenceEqual(original) &&
            grid.At(1, many[^1].Cell, new byte[grid.ByteCount]) == Sight.Unexplored,
            "Large surveys reuse sight geometry without sharing visibility.");
        grid.BeginSurvey();
        grid.Draw(0, [many[0] with { Scout = true }], explored);
        Check(grid.Traces == traces + 1 && grid.At(0, many[^1].Cell, explored) == Sight.Remembered &&
            !grid.CanDetect(0, many[^1].Cell), "Changing observers must retire old detection and preserve exploration.");

        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { Reconnaissance = true });
        var rivalHall = world.State.Buildings.Values.First(b => b.Nation == 1);
        Point home = world.State.Nations[0].Capital;
        Check(world.VisibilityAt(0, home) == Sight.Visible && world.VisibilityAt(0, rivalHall.Position) == Sight.Unexplored &&
            world.KnownCapital(0, 1) is null && !world.KnowsNation(0, 1), "A hidden nation and its capital have no targetable intelligence");
        var scout = world.State.Citizens.Values.First(p => p.Nation == 0);
        scout.Unit = UnitKind.Scout;
        scout.Position = rivalHall.Position + new Point(-6, 0);
        for (int i = 0; i < rules.TickRate; i++) world.Advance();
        Check(world.KnownCapital(0, 1)?.Id == rivalHall.Id && world.KnowsNation(0, 1), "A scout discovers a foreign capital");
        scout.Position = home + new Point(6, 3);
        scout.Path.Clear();
        scout.Waypoint = 0;
        for (int i = 0; i < rules.TickRate; i++) world.Advance();
        var memory = world.KnownCapital(0, 1);
        Check(world.VisibilityAt(0, rivalHall.Position) == Sight.Remembered, "Explored terrain persists when a scout leaves");
        rivalHall.Health = 0;
        for (int i = 0; i < rules.TickRate; i++) world.Advance();
        Check(!world.State.Buildings.ContainsKey(rivalHall.Id) && world.KnownCapital(0, 1) == memory,
            "Unseen destruction never leaks through stale intelligence");
        var loaded = Simulation.Load(rules, world.Save());
        Check(loaded.Save() == world.Save() && loaded.SightPixels(0).SequenceEqual(world.SightPixels(0)),
            "Saved observations reconstruct live sight and preserve stale knowledge");
        loaded.State.Citizens[scout.Id].Position = rivalHall.Position + new Point(-6, 0);
        for (int i = 0; i < rules.TickRate; i++) loaded.Advance();
        Check(loaded.VisibilityAt(0, rivalHall.Position) == Sight.Visible && loaded.KnownCapital(0, 1) is null,
            "Returning scouts correct outdated structure information");

        var archive = Simulation.New(rules, 42, world: WorldSettings.Standard with { Reconnaissance = true, Diplomacy = true });
        var first = archive.State.Atlas.Single();
        Point capital = archive.State.Nations[0].Capital;
        int x = (int)((capital.X / first.HalfExtent * .5f + .5f) * first.Resolution);
        int y = (int)((capital.Y / first.HalfExtent * .5f + .5f) * first.Resolution);
        int pixel = y * first.Resolution + x;
        archive.State.Buildings.Values.First(b => b.Nation == 0).Health = 0;
        foreach (var citizen in archive.State.Citizens.Values.Where(p => p.Nation == 0)) citizen.Position = Point.Lerp(capital, default, .80f);
        for (int i = 0; i < rules.TickRate * 4; i++) archive.Advance();
        archive.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * 10) - 1;
        archive.State.LastDay = 10;
        archive.Advance();
        var later = archive.State.Atlas.Last();
        Check(later.Day == 11 && first.Decode(0)[pixel] == 1 && later.Decode(0)[pixel] == 1 && later.Decode(-1)[pixel] != 1,
            "A restricted historical map retains the last observed border while the authoritative border changes out of sight");
        Check(archive.AtlasIndex(int.MinValue) == 0 && archive.AtlasIndex(6) == 0 &&
            archive.AtlasIndex(7) == 1 && archive.AtlasIndex(11) == 1 && archive.AtlasIndex(int.MaxValue) == 1,
            "Atlas seeking clamps endpoints and selects the earlier date on a tie");
        var selected = later.Statistics[0];
        later.Statistics[0] = selected with { Government = Enum.GetValues<Government>().First(g => g != selected.Government) };
        archive.State.History.Add(new(later.Tick, 11, HistoricalEventKind.Death, 0, 1, "Guard", default, "Watchtower fire"));
        archive.State.History.Add(new(later.Tick, 11, HistoricalEventKind.Death, 0, 2, "Farmer", default, "Old age"));
        archive.State.History.Add(new(later.Tick, 11, HistoricalEventKind.Death, 1, 3, "Scout", default, "Combat", Witnesses: [0]));
        archive.State.History.Add(new(later.Tick, 11, HistoricalEventKind.Birth, 0, 4, "Infant", default, "Birth into the household"));
        archive.State.History.Add(new(later.Tick, 11, HistoricalEventKind.Death, 0, 5, "Miller", default, "Starvation"));
        var saved = archive.Save();
        var limited = archive.AtlasSeries(0).ToArray();
        Check(limited.Length == 2 && limited.All(s => s.Stat.Nation == 0) &&
            limited[0].GovernmentChanges == 0 && limited[1].GovernmentChanges == 1 && limited[1].CombatDeaths == 1 &&
            limited[1].Births == 1 && limited[1].StarvationDeaths == 1 && limited[0].StarvationDeaths == 0 &&
            archive.AtlasSeries(-1).Sum(s => s.CombatDeaths) == 2 && archive.Save() == saved,
            "Atlas series separate military casualties, changes and perspective without modifying the campaign");
        var reloaded = Simulation.Load(rules, saved);
        Check(reloaded.AtlasSeries(0).SequenceEqual(limited) && reloaded.State.Atlas[reloaded.AtlasIndex(7)].Decode(0).SequenceEqual(later.Decode(0)),
            "A historical date restores the recorded perspective and series after save and load");
        later.MapFormat = 99;
        try
        {
            later.Decode(0);
            throw new InvalidOperationException("Unknown map formats must not be presented as authentic historical dates");
        }
        catch (InvalidDataException error) when (error.Message.Contains("unsupported")) { }
        Console.WriteLine("Historical date jumps, visibility, government changes, combat deaths and version checks passed.");
        Console.WriteLine("Reconnaissance: retained observations and borders, rediscovery, hidden changes and deterministic reload.");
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

    private static void Salvage(Balance rules, bool local)
    {
        var world = Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = local });
        var owner = world.State.Nations[0];
        Point at = owner.Capital + new Point(14, -10);
        Check(world.Place(0, BuildingKind.CivicOffice, at, out _), "Place the recovery site");
        var site = world.At(at)!;
        site.Progress = 1;
        site.Health = 0;
        for (int i = 0; i < rules.TickRate; i++) world.Advance();
        var recovered = world.State.Ruins[site.Id];
        var target = world.GatherAt(at, 0);
        var crew = world.State.Citizens.Values.Where(p => p.Nation == 0).Take(3).ToArray();
        var foreign = world.State.Citizens.Values.First(p => p.Nation == 1);
        Check(target?.Ruin == site.Id && world.OrderWorkers(1, [foreign.Id], at, target) == 0,
            "A rival cannot salvage a claimed ruin");
        var available = world.SalvageRemaining(recovered).ToArray();
        Check(available.SequenceEqual(new[] { (Resource.Wood, 12f), (Resource.Stone, 7f) }), "Finite base material yield");
        float wood = owner.Amount(Resource.Wood), stone = owner.Amount(Resource.Stone);
        Check(world.OrderWorkers(0, crew.Select(p => p.Id), at, target) == 3, "Three workers can salvage the same building");
        for (int tick = 0; tick < rules.TickRate * 25 && crew.All(c => c.Cargo == 0); tick++) world.Advance();
        Check(crew.Any(c => c.Cargo > 0) && owner.Amount(Resource.Wood) == wood &&
            world.State.Ruins[site.Id].Salvaged > 0, "Collection creates cargo, not national stock");
        var branch = Simulation.Load(rules, world.Save());
        Check(branch.Rebuild(0, site.Id) is null && branch.OrderWorkers(0, [crew[0].Id], at, target) == 0,
            "Reconstruction closes a partially recovered site to new salvage orders");
        float taken = branch.State.Ruins[site.Id].Salvaged;
        for (int i = 0; i < rules.TickRate * 12; i++) branch.Advance();
        Check(branch.State.Ruins[site.Id].Salvaged == taken && branch.Cancel(0, branch.At(at)!.Id) &&
            branch.State.Ruins[site.Id].Salvaged == taken, "Cancelling work cannot regenerate spent salvage");
        var copy = Simulation.Load(rules, world.Save());
        for (int tick = 0; tick < rules.TickRate * 90 && crew.Any(p => p.GatherTarget?.Ruin == site.Id || p.Cargo > 0); tick++)
        {
            world.Advance();
            copy.Advance();
        }
        Check(world.Save() == copy.Save() && world.RuinAt(at) is null && world.State.Ruins[site.Id].ClearedDay > 0 &&
            world.State.History.Count(e => e.Kind == HistoricalEventKind.Salvage && e.Subject == site.Id) == 1 &&
            world.OrderWorkers(0, [crew[1].Id], at, target) == 0 && world.Rebuild(0, site.Id) is not null,
            "A cleared site remains in history and cannot be exhausted twice");
        Check(Math.Abs(owner.Amount(Resource.Wood) - wood - 12) < .001f &&
            Math.Abs(owner.Amount(Resource.Stone) - stone - 7) < .001f, "Crews deliver exactly the shared material quota");
        if (local)
            foreach (var (material, _) in available)
                Check(Math.Abs(owner.Amount(material) - owner.LegacyReserve[(int)material] -
                    world.State.Buildings.Values.Where(b => b.Nation == 0).Sum(b => world.LocalStock(b, material))) < .001f,
                    "Salvaged materials reconcile with depot stocks");
        Console.WriteLine($"Salvage: three workers, local stores {local}, cargo, restoration, cancellation and reload passed.");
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

    private static void OccupiedWorkSlot(Balance rules)
    {
        var game = Simulation.New(rules, 42);
        Point seat = game.State.Nations[0].Capital;
        Point plot = seat + new Point(12, 1);
        Check(game.Place(0, BuildingKind.House, plot, out var problem), problem);
        var home = game.At(plot)!;
        home.Progress = .94f;
        var workers = game.IdleWorkers(0).Take(2).ToArray();
        var builder = workers[0];
        var occupant = workers[1];
        Check(game.OrderConstruction(0, [builder.Id], home.Id) == 1, "Order a builder to the perimeter");
        for (int t = 0; t < rules.TickRate && !builder.Moving; t++) game.Advance();
        Check(builder.Moving, "Construction uses an approach slot");
        occupant.Position = builder.Destination;
        occupant.NextAction = game.Time + 30;
        occupant.WorkOrder = WorkerOrder.Hold;
        occupant.Path.Clear();
        for (int t = 0; t < rules.TickRate * 15 && !home.Complete; t++)
        {
            game.Advance();
            Check(builder.Position.DistanceTo(occupant.Position) >= .449f, "Builder cannot displace the previous occupant");
        }
        Check(home.Complete && !game.BlocksMovement(0, builder.Position) &&
            !game.BlocksMovement(0, occupant.Position), "An occupied work slot must still permit construction without trapping residents");
    }

    private static void ShortShoulder(Balance rules)
    {
        rules.StartingCitizens = 9;
        var world = Simulation.New(rules, 42);
        Point centre = world.State.Nations[0].Capital + new Point(10, 1);
        var group = world.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var traveler = group[0];
        for (int i = 0; i < 8; i++)
        {
            var person = group[i + 1];
            person.Position = centre + Point.Polar(MathF.Tau * i / 8, .63f);
            person.WorkOrder = WorkerOrder.Hold;
            person.NextAction = 50;
        }
        traveler.Position = centre;
        traveler.Path = [centre + new Point(4, 0)];
        traveler.Destination = traveler.Path[0];
        traveler.Waypoint = 0;
        traveler.RouteRoadRevision = world.State.RoadRevision;
        traveler.TrafficWait = 40;
        traveler.Activity = Activity.Hauling;
        traveler.Cargo = 3;
        traveler.CargoKind = Resource.Food;
        world.State.Tick = 7 - traveler.Id % 8;
        var restored = Simulation.Load(rules, world.Save());
        world.Advance();
        restored.Advance();
        Check(traveler.Position.DistanceTo(centre) is > .05f and < .18f &&
            group.Skip(1).All(p => p.Position.DistanceTo(traveler.Position) >= .45f) &&
            traveler.Cargo == 3 && world.Save() == restored.Save(),
            "Short steps clear space in a packed ring without crossing a neighbour or losing cargo");
        Console.WriteLine("Packed corner: short steps, body spacing, cargo and deterministic reload passed.");
    }

    private static void MarchUnderFire(Balance rules)
    {
        var game = Simulation.New(rules, 42, world: WorldSettings.Standard with { Diplomacy = true, HostileStart = false });
        foreach (var nation in game.State.Nations) nation.Computer = false;
        Check(game.DeclareWar(1, 0, "Test a march under fire") is null, "Declare before engaging");
        Point route = game.State.Nations[0].Capital + new Point(12, 0);
        var army = game.IdleWorkers(0).Take(4).ToArray();
        for (int i = 0; i < army.Length; i++)
        {
            army[i].Unit = UnitKind.Infantry;
            army[i].Health = rules.Units[UnitKind.Infantry].Health;
            army[i].Stance = SoldierStance.Passive;
            army[i].Position = route + new Point((i - 1.5f) * 1.25f, -7);
        }
        var attacker = game.IdleWorkers(1).First();
        attacker.Unit = UnitKind.Archer;
        attacker.Position = route + new Point(6, -5);
        Check(game.Command(1, [attacker.Id], Order.Hold, attacker.Position, Formation.Line) == 1 &&
            game.Command(0, army.Select(p => p.Id), Order.Move, route + new Point(0, 8), Formation.Line) == 4,
            "Prepare an archer and a marching line");
        bool hit = false;
        game.Strike += shot => hit |= army.Any(p => p.Moving && p.Id == shot.Defender);
        for (int t = 0; t < rules.TickRate * 6; t++) game.Advance();
        Check(hit && army.All(p => p.Health > 0 && p.Position.DistanceTo(p.OrderPoint) < 1.1f),
            "A move order remains in force while under fire");
        Console.WriteLine("Successive gates, a street, an occupied work slot and a marching formation under fire passed.");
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

        var drill = Simulation.Load(rules, world.Save());
        var formation = drill.State.Citizens.Values.Where(c => c.Nation == 0 && c.Unit is not null).ToArray();
        for (int i = 0; i < formation.Length; i++) formation[i].Position = inside + new Point((i - 1.5f) * 1.25f, 0);
        Check(drill.Command(0, formation.Select(c => c.Id), Order.Move, outside, Formation.Line) == formation.Length &&
            formation.All(c => c.Path.Contains(crossing)), "A line formation compresses through a shared gate waypoint");
        for (int t = 0; t < rules.TickRate * 25; t++) drill.Advance();
        Check(formation.All(p => p.Position.DistanceTo(p.OrderPoint) < 1.1f) && formation.Select(p => p.OrderPoint).Distinct().Count() == formation.Length,
            "The formation spreads to its separate destinations after the gate");

        var outer = crossing + new Point(0, 7);
        for (int i = -2; i <= 2; i++)
        {
            var position = outer + new Point(i * Simulation.WallSpacing, 0);
            Check(drill.Place(0, i == 0 ? BuildingKind.Gate : BuildingKind.Wall, position, out var problem), problem);
            drill.At(position)!.Progress = 1;
        }
        drill.State.RoadRevision++;
        for (int i = 0; i < formation.Length; i++) formation[i].Position = inside + new Point((i - 1.5f) * 1.25f, 0);
        Point field = outer + new Point(0, 5);
        Check(drill.Command(0, formation.Select(c => c.Id), Order.Move, field, Formation.Line) == formation.Length &&
            formation.All(c => c.Path.IndexOf(crossing) >= 0 && c.Path.IndexOf(outer) > c.Path.IndexOf(crossing)),
            "All ranks share both gate passages in journey order");
        for (int t = 0; t < 5; t++) drill.Advance();
        var resumed = Simulation.Load(rules, drill.Save());
        for (int t = 0; t < rules.TickRate * 14; t++)
        {
            drill.Advance();
            resumed.Advance();
            Check(formation.All(p => !drill.BlocksMovement(0, p.Position)), "Formation cut through a wall");
        }
        Check(drill.Save() == resumed.Save() && formation.All(p => p.Position.DistanceTo(p.OrderPoint) < 1.1f),
            "A line crosses successive gates and reforms identically after loading mid-march");

        var street = Simulation.New(rules, 42);
        foreach (float offset in new[] { -3.1f, 3.1f })
        {
            Point plot = crossing + new Point(offset, 0);
            Check(street.Place(0, BuildingKind.House, plot, out var problem), problem);
            street.At(plot)!.Progress = 1;
        }
        street.State.RoadRevision++;
        var line = street.State.Citizens.Values.Where(c => c.Nation == 0).Take(4).ToArray();
        for (int i = 0; i < line.Length; i++)
        {
            line[i].Unit = UnitKind.Infantry;
            line[i].Position = crossing + new Point((i - 1.5f) * 1.25f, -5);
        }
        Check(street.Command(0, line.Select(c => c.Id), Order.Move, crossing + new Point(0, 5), Formation.Line) == line.Length &&
            line.All(p => p.Path.Any(at => at.DistanceTo(crossing) < 1)), "Ordinary houses also create a shared narrow passage");
        for (int t = 0; t < rules.TickRate * 15; t++)
        {
            street.Advance();
            Check(line.All(p => !street.BlocksMovement(0, p.Position)), "A soldier crossed an occupied house");
        }
        Check(line.All(p => p.Position.DistanceTo(p.OrderPoint) < 1.1f), "The line spreads beyond the houses");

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
        Console.WriteLine("Gate navigation: opposing traffic, compressed line and reforming, plus a loaded worker detouring after a gate lock.");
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

    private static void DistrictTransitions(Balance rules)
    {
        rules.StartingCitizens = 30;
        var game = Simulation.New(rules, 42);
        var capital = game.State.Settlements.Values.Single(t => t.Nation == 0 && t.Capital);
        var hall = game.State.Buildings[capital.AnchorBuilding];
        hall.HousingCapacity = 25;
        capital.Residents = 25;
        capital.Tier = SettlementTier.Village;
        Building Site(BuildingKind kind, Point centre, float radius, int settlement)
        {
            foreach (int i in Enumerable.Range(0, 240))
            {
                Point p = centre + Point.Polar(i * 2.399963f, radius + .01f * i);
                if (!game.Place(0, kind, p, out _)) continue;
                var building = game.At(p)!;
                building.Settlement = settlement;
                building.Progress = 1;
                game.State.RoadRevision++;
                return building;
            }
            throw new InvalidOperationException($"No district site for {kind}");
        }
        int id = game.State.NextSettlementId++;
        var house = Site(BuildingKind.House, capital.Center, 23, id);
        var local = Site(BuildingKind.Farm, house.Position, 7, id);
        var employer = Site(BuildingKind.Marketplace, capital.Center, 8, capital.Id);
        house.HousingCapacity = 5;
        var hamlet = new Settlement { Id = id, Center = house.Position, AnchorBuilding = house.Id,
            FoundedDay = 1, Nation = 0, Name = "East Fold", Residents = 5 };
        game.State.Settlements.Add(id, hamlet);
        var workers = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        foreach (var worker in workers) worker.Home = hall.Id;
        foreach (var worker in workers.TakeLast(5))
        {
            worker.Home = house.Id;
            worker.Workplace = employer.Id;
        }
        var roster = workers.Select(p => (p.Id, p.Household, p.Position, p.Home, p.Wealth)).ToArray();
        var stocks = game.State.Nations[0].Stock.ToArray();
        void Days(Simulation world, int count)
        {
            while (count-- > 0)
            {
                world.State.Tick += (long)(rules.TickRate * rules.SecondsPerDay);
                world.ReviewDistricts();
            }
        }
        Days(game, 2);
        Check(hamlet.District is { Days: 2, Joined: false }, "Sustained commuting starts a district review");
        hamlet.Labour.Stage = LabourStage.Strike;
        Days(game, 1);
        Check(hamlet.District is null && hamlet.AbandonedDay is null, "A merger cannot dissolve a local strike");
        hamlet.Labour.Stage = LabourStage.Quiet;
        Check(!game.SetSeparateAdministration(1, id, true) && game.SetSeparateAdministration(0, id, true),
            "Only the owner can keep a hamlet separate");
        Days(game, rules.Settlements.IntegrationDays);
        Check(hamlet.District is null && game.SetSeparateAdministration(0, id, false), "Local control blocks integration");
        Days(game, rules.Settlements.IntegrationDays - 1);
        Check(hamlet.AbandonedDay is null, "No early merger");
        var copy = Simulation.Load(rules, game.Save());
        Days(game, 1);
        Days(copy, 1);
        Check(game.Save() == copy.Save() && hamlet.District is { Joined: true } && capital.Residents == 30 &&
            house.Settlement == capital.Id && !game.RenameSettlement(0, capital.Id, hamlet.Name),
            "Shared administration preserves identity and links the same residents after reload");
        foreach (var worker in workers.TakeLast(5)) worker.Workplace = local.Id;
        Days(game, rules.Settlements.LocalWorkDays - 1);
        Check(hamlet.AbandonedDay is not null, "Local work must persist before separation");
        copy = Simulation.Load(rules, game.Save());
        Days(game, 1);
        Days(copy, 1);
        Check(game.Save() == copy.Save() && hamlet.AbandonedDay is null && hamlet.District is null &&
            capital.Residents == 25 && hamlet.Residents == 5 && house.Settlement == id && hamlet.Name == "East Fold",
            "A sustained return of jobs restores the original named hamlet");
        Days(game, rules.Settlements.IntegrationDays);
        Check(roster.SequenceEqual(workers.Select(p => (p.Id, p.Household, p.Position, p.Home, p.Wealth))) &&
            stocks.SequenceEqual(game.State.Nations[0].Stock) &&
            game.State.History.Count(e => e.Kind == HistoricalEventKind.SettlementDistrict && e.Subject == id &&
                e.Related == capital.Id) == 2, "No repeated merger, teleport, resource creation or lost household");
        Console.WriteLine("Districts: sustained commuting, protected local control, reactivation and resident conservation passed.");
    }

    private static void TownLeadership(Balance rules)
    {
        rules.StartingCitizens = 75;
        var game = Simulation.New(rules, 42);
        var town = game.State.Settlements.Values.Single(t => t.Nation == 0 && t.Capital);
        var hall = game.State.Buildings[town.AnchorBuilding];
        hall.HousingCapacity = 80;
        town.Tier = SettlementTier.Town;
        var people = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        foreach (var person in people) person.Home = hall.Id;
        Building Place(BuildingKind kind, Point offset)
        {
            Point at = hall.Position + offset;
            Check(game.Place(0, kind, at, out _), $"Place a {kind} for the town economy");
            var site = game.At(at)!;
            site.Progress = 1;
            site.Settlement = town.Id;
            return site;
        }
        var field = Place(BuildingKind.Farm, new Point(12, 1));
        var market = Place(BuildingKind.Marketplace, new Point(-12, 1));
        void Review(int days)
        {
            while (days-- > 0)
            {
                game.State.Tick += (long)(rules.TickRate * rules.SecondsPerDay);
                game.ReviewLocalGovernments();
            }
        }
        foreach (var person in people.Take(5)) person.Workplace = field.Id;
        Review(rules.Settlements.SpecialityCooldown);
        Check(town.Speciality == SettlementSpeciality.Agriculture && town.Governor is not null &&
            game.InspectTown(town).Households == people.Select(p => p.Household).Distinct().Count(),
            "A staffed farm establishes a specialisation and households count once");
        var prior = town.Governor!;
        game.State.Citizens[prior.Citizen].Unit = UnitKind.Infantry;
        foreach (var person in people.Take(5)) person.Workplace = market.Id;
        Review(1);
        Check(town.Governor is { } next && next.Citizen != prior.Citizen && next.Sequence == prior.Sequence + 1 &&
            town.Speciality == SettlementSpeciality.Agriculture &&
            game.State.History.Any(e => e.Kind == HistoricalEventKind.Governor && e.Subject == next.Citizen &&
                e.Related == town.Id), "An enlisted governor is replaced and the focus cannot flip in a single day");
        Review(rules.Settlements.SpecialityCooldown);
        Check(town.Speciality == SettlementSpeciality.Trade && game.SetLocalPriority(0, town.Id, LocalPriority.Trade),
            "A sustained change in employment supports a new specialisation and governor priority");

        rules.StartingCitizens = 5;
        game = Simulation.New(rules, 42);
        town = game.State.Settlements.Values.Single(t => t.Nation == 0 && t.Capital);
        hall = game.State.Buildings[town.AnchorBuilding];
        field = Place(BuildingKind.Farm, new Point(12, 1));
        field.CropStock = 80;
        var worker = game.State.Citizens.Values.First(c => c.Nation == 0);
        worker.Home = hall.Id;
        Check(game.OrderWorkers(0, [worker.Id], field.Position, game.GatherAt(field.Position, 0)) == 1, "Order a paid worker");
        var faction = game.State.Nations[0];
        faction.Stock[(int)Resource.Gold] = 0;
        game.State.Tick = (int)(rules.TickRate * rules.SecondsPerDay) - 1;
        game.Advance();
        Check(town.Accounts is { WagesDue: > 0, WagesPaid: 0 } && town.LoyaltyFactors["Unpaid wages"] < 0,
            "An empty treasury leaves a measurable shortfall for residents");
        faction.Stock[(int)Resource.Gold] = 100;
        game.State.Tick = 2 * (int)(rules.TickRate * rules.SecondsPerDay) - 1;
        game.Advance();
        Check(town.Accounts is { WagesPaid: > 0 } account && account.WagesPaid == account.WagesDue &&
            Math.Abs(account.Tax - faction.Tax * account.WagesPaid) < .001f && !town.LoyaltyFactors.ContainsKey("Unpaid wages"),
            "The following payroll restores full pay, accounts for tax and clears the penalty");
        Console.WriteLine("Town administration: households, governor succession, focus cooldown, wage shortfalls and tax passed.");
    }

    private static void WorldSizes(Balance rules)
    {
        WorldSettings[] cases = [new(MapSize.Small, 1), new(MapSize.Small, 2), WorldSettings.Standard,
            new(MapSize.Standard, 8), new(MapSize.Large, 12), new(MapSize.Huge, 20),
            new(MapSize.Large, 12, Geography: Geography.Continent), new(MapSize.Huge, 20, Geography: Geography.Archipelago)];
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
    private static void TreasuryPrecision(Balance rules)
    {
        var sim = Simulation.New(rules, 42);
        var nation = sim.State.Nations[0];
        const int gold = (int)Resource.Gold;
        nation.Stock[gold] = 4_719_027;
        double expected = nation.Treasury;
        var original = sim.Save();
        Check(!original.Contains("TreasuryRemainder"), "Legacy balances need no migration field");
        for (int i = 0; i < 1001; i++)
        {
            nation.Spend(Resource.Gold, .9f);
            nation.Store(Resource.Gold, .108f, float.PositiveInfinity);
            nation.Refund(Resource.Gold, .025f, float.PositiveInfinity);
            expected += (double).108f + .025f - .9f;
            if (i == 514)
            {
                var save = sim.Save();
                sim = Simulation.Load(rules, save);
                nation = sim.State.Nations[0];
                Check(sim.Save() == save && Math.Abs(nation.Treasury - expected) < .00001,
                    "Sub-unit treasury credits must survive a mid-payroll reload");
            }
        }
        Check(Math.Abs(nation.Treasury - expected) < .00001, "A large treasury cannot lose small wage payments and refunds");
        nation.Spend(Resource.Gold, 10_000_000);
        Check(nation.Amount(Resource.Gold) == 0 && nation.Treasury == 0, "Large withdrawals cannot overdraw the treasury");
        Console.WriteLine("Large treasury debits, credits, refunds and reload passed.");
    }

    private static void MarketEarnings(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var sim = Simulation.New(rules, 42, world: new WorldSettings(LocalStores: local, MonetaryEconomy: local));
            var country = sim.State.Nations[0];
            float limit = sim.MarketReserve(country);
            country.SetTreasury(limit * .875);
            sim.EarnMarketIncome(country, 10);
            Check(country.Treasury == limit * .875 + 5 && country.Money.MarketIncomeToday == 5,
                "Outside market income tapers as reserves fill");
            var replay = Simulation.Load(rules, sim.Save());
            foreach (var game in new[] { sim, replay })
            {
                var nation = game.State.Nations[0];
                game.EarnMarketIncome(nation, limit * 10);
                Check(nation.Treasury == limit, "Oversized merchant shifts cannot exceed the reserve");
                nation.Store(Resource.Gold, 30, float.PositiveInfinity);
                game.EarnMarketIncome(nation, 10);
                Check(nation.Treasury == limit + 30 && nation.Money.MarketIncomeToday == limit * .125f,
                    "Additional outside work stops, existing gold and other sources remain untouched");
                nation.Spend(Resource.Gold, limit);
                game.EarnMarketIncome(nation, 10);
                Check(nation.Treasury == 40, "Outside earnings resume after spending");
                while (game.Day == 1) game.Advance();
                Check(nation.Money.LastMarketIncome == limit * .125f + 10 && nation.Money.MarketIncomeToday == 0,
                    "Market earnings close once per day");
            }
            Check(sim.Save() == replay.Save(), "Market reserve and daily receipts survive a mid-shift save");
        }
        Console.WriteLine("Bounded outside earnings, transfers, spending and mid-shift reload passed.");
    }

    private static void CargoContinuity(Balance rules)
    {
        TreasuryPrecision(rules);
        MarketEarnings(rules);
        var game = Simulation.New(rules, 42);
        var people = game.State.Citizens.Values.Take(3).ToArray();
        foreach (var citizen in people)
        {
            citizen.Cargo = 4;
            citizen.CargoKind = Resource.Food;
        }
        var audit = new CampaignAudit(game);
        people[0].Cargo = 0;
        people[1].CargoKind = Resource.Stone;
        audit.Observe(game, false);
        people[0].Cargo = 4;
        people[1].CargoKind = Resource.Food;
        audit.Observe(game, false);
        Check(!audit.StillCarrying(people[0].Id) && !audit.StillCarrying(people[1].Id) && audit.StillCarrying(people[2].Id),
            "Unloading and replacing goods between checks cannot masquerade as a stalled delivery");
        var walker = people[0];
        walker.Cargo = 0;
        walker.Activity = Activity.GoingHome;
        walker.RestedDay = 2;
        walker.Path = [walker.Position + new Point(3, 0)];
        walker.Waypoint = 0;
        Check(!CampaignAudit.OverdueTraveller(walker, 9) && CampaignAudit.OverdueTraveller(walker, 10),
            "The rest audit includes empty-handed travellers from their eighth day away");
        walker.WorkOrder = WorkerOrder.Hold;
        Check(!CampaignAudit.OverdueTraveller(walker, 10), "Manual holds are not overdue commutes");
        Console.WriteLine("Continuous load and overdue travel checks distinguish returning carriers and manual orders.");
    }

    private static void TestWorkspace(Balance rules, Simulation world)
    {
        string root = Directory.CreateTempSubdirectory("sovereign-workspace-").FullName;
        try
        {
            string manualPath, autoPath;
            using (var run = new TestSaveWorkspace(root))
            {
                var saves = new CampaignSaves(run.Folder);
                Guid campaign = Guid.NewGuid();
                var manual = saves.Write(world, campaign, "Keep", SaveSlotKind.Manual);
                run.Track(manual);
                manualPath = Path.Combine(run.Folder, $"{manual.Id:N}.save");
                var automatic = saves.Write(world, campaign, "Discard", SaveSlotKind.Automatic);
                run.Track(automatic);
                saves.Write(world, campaign, "Next", SaveSlotKind.Automatic);
                autoPath = Path.Combine(run.Folder, $"{automatic.Id:N}.save");
                File.WriteAllText(autoPath + ".tmp", "incomplete");
                using var simultaneous = new TestSaveWorkspace(root);
                Check(saves.Load(rules, automatic.Id).Slot.Name == "Next" && File.Exists(autoPath + ".bak"),
                    "A concurrent test must leave an active session alone");
            }
            Check(File.Exists(manualPath) && !File.Exists(autoPath) && !File.Exists(autoPath + ".bak") &&
                !File.Exists(autoPath + ".tmp"), "Reclaim only automatic saves created in the test workspace");
            string stale = Path.Combine(root, "test-sessions", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stale);
            var id = Guid.NewGuid();
            File.WriteAllBytes(Path.Combine(stale, ".automatic-slots"), id.ToByteArray());
            File.WriteAllText(Path.Combine(stale, $"{id:N}.save"), "interrupted");
            using var next = new TestSaveWorkspace(root);
            Check(!Directory.Exists(stale) && File.Exists(manualPath), "Reclaim interrupted sessions on the next test");
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    private static void MarchContinuity(Balance rules, string directory)
    {
        var sim = Simulation.New(rules, 42);
        var marchers = sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.Id != sim.State.Nations[0].Leader?.Citizen)
            .Take(3).ToArray();
        foreach (var person in marchers)
        {
            person.Unit = UnitKind.Infantry;
            person.Order = Order.Move;
            person.Activity = Activity.Marching;
            person.OrderPoint = person.Destination = person.Position + new Point(15, 0);
            person.Path = [person.Destination];
        }
        var audit = new CampaignAudit(sim);
        var first = marchers[0];
        Point start = first.Position;
        first.Position += new Point(5, 0);
        marchers[1].Activity = Activity.Guarding;
        marchers[2].Position += new Point(6, 0);
        audit.Observe(sim, false);
        first.Position = start;
        marchers[1].Activity = Activity.Marching;
        audit.Observe(sim, false);
        string path = Path.Combine(directory, "march.json");
        File.WriteAllText(path, sim.Save());
        audit.Checkpoint(sim, path);
        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(Path.ChangeExtension(path, ".audit.json")));
        var rows = json.RootElement.GetProperty("sameMarchNearby");
        Check(json.RootElement.GetProperty("continuousMarches").GetInt32() == 2 && rows.GetArrayLength() == 1 &&
            rows[0].GetProperty("Id").GetInt32() == first.Id && Math.Abs(rows[0].GetProperty("Walked").GetDouble() - 10) < .001,
            "An interrupted march or a soldier making progress was counted as circling.");
    }

    private static void BudgetContinuity(Balance rules, string directory)
    {
        var game = Simulation.New(rules, 42);
        var a = game.State.Nations[0];
        var b = game.State.Nations[1];
        a.Spend(Resource.Gold, 2);
        // Starts partway through a day. Its open spending belongs to
        // the first complete statement even though it predates the audit.
        var audit = new CampaignAudit(game);
        a.Spend(Resource.Gold, 4);
        b.Store(Resource.Gold, 4, float.PositiveInfinity);
        while (game.Day == 1) game.Advance();
        // Simulate two offsetting accounting mistakes in the fixture.
        a.SetTreasury(a.Treasury - 3);
        b.SetTreasury(b.Treasury + 3);
        audit.Observe(game, true);
        string path = Path.Combine(directory, "books.json");
        File.WriteAllText(path, game.Save());
        audit.Checkpoint(game, path);
        using var file = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(Path.ChangeExtension(path, ".audit.json")));
        var report = file.RootElement;
        var first = report.GetProperty("nations")[0].GetProperty("budgetDays");
        var second = report.GetProperty("nations")[1].GetProperty("budgetDays");
        Check(Math.Abs(report.GetProperty("goldDifference").GetDouble()) < .01 &&
            Math.Abs(first.GetProperty("Difference").GetDouble() + 3) < .01 &&
            Math.Abs(second.GetProperty("Difference").GetDouble() - 3) < .01 &&
            first.GetProperty("Spent").GetDouble() >= 6 && second.GetProperty("Received").GetDouble() >= 4,
            "A balanced global total must not conceal two incorrect treasuries.");
        Console.WriteLine("Verified opening spending, transfers and offsetting treasury differences.");
    }

    private static void RollingCampaign(Balance rules)
    {
        string directory = Directory.CreateTempSubdirectory("sovereign-rolling-").FullName;
        try
        {
            BudgetContinuity(rules, directory);
            MarchContinuity(rules, directory);
            string[] start = ["--all-ai", "--seed", "42", "--diplomacy", "--reconnaissance", "--local-stores"];
            CampaignRunner.Run([.. start, "--days", "3", "--checkpoint", directory,
                "--checkpoint-every", "1", "--checkpoint-slots", "2", "--plain-checkpoints"]);
            string run = Directory.GetDirectories(directory, "run-*").Single();
            Check(Directory.GetFiles(run, "slot-*.json").Length == 2 && Directory.GetFiles(run, "*.audit.json").Length == 3,
                "Rotate large saves but retain each small report");
            foreach (string audit in Directory.GetFiles(run, "*.audit.json"))
            {
                using var report = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(audit));
                foreach (var nation in report.RootElement.GetProperty("nations").EnumerateArray())
                {
                    var budget = nation.GetProperty("budgetDays");
                    Check(budget.GetProperty("Days").GetInt32() == 1 &&
                        Math.Abs(budget.GetProperty("Difference").GetDouble()) < .01,
                        "Treasury observations must reset and reconcile after each close.");
                }
                var market = report.RootElement.GetProperty("nations")[0].GetProperty("marketDays");
                Check(market.GetProperty("Occupied").GetInt32() == 1 &&
                    market.GetProperty("Baskets").GetInt32() == 0 &&
                    market.GetProperty("MinimumBasket").ValueKind == System.Text.Json.JsonValueKind.Null,
                    "Reset market observations at each checkpoint and preserve missing prices.");
                Check(report.RootElement.GetProperty("daysObserved").GetInt32() == 1 &&
                    report.RootElement.GetProperty("lowestMealCoverage").GetSingle() >= 0,
                    "Audit observes every day including days omitted from the downsampled report");
            }
            File.WriteAllText(Path.Combine(run, "latest.json.tmp"), "unfinished");
            File.WriteAllText(Path.Combine(run, "slot-2.json.tmp"), "unfinished");
            string next = Path.Combine(directory, "resumed");
            CampaignRunner.Run(["--resume", run, "--until-day", "5", "--checkpoint", next, "--compare"]);
            CampaignRunner.Run([.. start, "--days", "4", "--checkpoint", directory]);
            var uninterrupted = File.ReadAllBytes(Path.Combine(directory, "day-000005.json"));
            Check(uninterrupted.SequenceEqual(File.ReadAllBytes(Path.Combine(next, "day-000005.json"))),
                "Resuming the latest published slot must ignore temporary files");
            File.WriteAllText(Path.Combine(run, "latest.json"), "{\"Day\":99,\"Slot\":1}");
            try
            {
                CampaignRunner.Run(["--resume", run, "--days", "1"]);
                throw new InvalidOperationException("A mismatched day cannot be silently accepted");
            }
            catch (InvalidDataException error) when (error.Message.Contains("indexed day")) { }
            string archive = Path.Combine(directory, "compressed");
            CampaignRunner.Run([.. start, "--days", "3", "--checkpoint", archive, "--checkpoint-every", "1",
                "--checkpoint-slots", "2"]);
            string packed = Directory.GetDirectories(archive, "run-*").Single();
            string slot = Path.Combine(packed, "slot-1.json.gz");
            Check(Directory.GetFiles(packed, "slot-*.json.gz").Length == 2 &&
                Directory.GetFiles(packed, "*.audit.json").Length == 3, "Compressed saves rotate and retain all audits");
            File.WriteAllText(slot + ".tmp", "unpublished");
            string dated = Path.Combine(directory, "dated");
            CampaignRunner.Run([.. start, "--days", "4", "--checkpoint", dated, "--compress-checkpoints", "--audit-checkpoints"]);
            string legacyPath = Path.Combine(dated, "day-000005.json");
            using (var reader = Simulation.OpenCheckpointStream(legacyPath))
            using (var decoded = new MemoryStream())
            {
                reader.CopyTo(decoded);
                Check(decoded.ToArray().SequenceEqual(uninterrupted) && File.Exists(legacyPath + ".gz") &&
                    File.Exists(Path.Combine(dated, "day-000005.audit.json")), "Dated archive resolves the original path and audit");
            }
            foreach (string resume in new[] { packed, slot })
            {
                string destination = Path.Combine(directory, resume == slot ? "single" : "indexed");
                CampaignRunner.Run(["--resume", resume, "--until-day", "5", "--checkpoint", destination, "--compare"]);
                Check(uninterrupted.SequenceEqual(File.ReadAllBytes(Path.Combine(destination, "day-000005.json"))),
                    "Compressed resume must produce the same playable save as uninterrupted plain output");
            }
            string sample = new string('x', 65536) + "Élodie";
            CheckpointFile.Write(slot + ".tmp", sample, true);
            Check(CheckpointFile.Matches(slot + ".tmp", sample) && !CheckpointFile.Matches(slot + ".tmp", sample[..^1]) &&
                !CheckpointFile.Matches(slot + ".tmp", sample + "x"), "Compare every character through end of file");
            var raw = Path.Combine(directory, "probe.json.tmp");
            var canonical = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(sample, Balance.Json);
            Check(CheckpointFile.Write(raw, sample, false) == canonical.Length &&
                canonical.SequenceEqual(File.ReadAllBytes(raw)), "Preserve the existing JSON byte representation");
            File.AppendAllText(raw, " ");
            Check(!CheckpointFile.Matches(raw, sample), "Reject extra data even if it is legal trailing whitespace");
            File.WriteAllBytes(raw, canonical[..^1]);
            Check(!CheckpointFile.Matches(raw, sample), "Reject a partial final JSON token");
            canonical[32768] ^= 1;
            File.WriteAllBytes(raw, canonical);
            Check(!CheckpointFile.Matches(raw, sample), "Reject a changed byte on a buffer boundary");
            using (var writer = File.OpenWrite(slot)) writer.SetLength(writer.Length - 1);
            try
            {
                CampaignRunner.Run(["--resume", packed, "--days", "1"]);
                throw new InvalidOperationException("Truncated published archives must be rejected");
            }
            catch (InvalidDataException error) when (error.Message.Contains("indexed length")) { }
            Console.WriteLine("Plain and compressed rolling campaigns verified staged writes, truncation and identical recovery.");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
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
            var beforeBookmark = world.Save();
            library.SaveBookmarks(campaign, [1, 11]);
            var reopened = new CampaignSaves(directory, legacy);
            Check(reopened.ReadBookmarks(manual.Campaign, out bool recoveredDates).SetEquals([1, 11]) &&
                !recoveredDates && reopened.ReadBookmarks(otherCampaign, out _).Count == 0 &&
                world.Save() == beforeBookmark, "Saved dates must be isolated by campaign without changing the simulation");
            reopened.SaveBookmarks(campaign, [1, 11, 21]);
            string bookmarkPath = Path.Combine(directory, $"{campaign:N}.bookmarks.json");
            File.WriteAllText(bookmarkPath, "{");
            Check(library.ReadBookmarks(campaign, out recoveredDates).SetEquals([1, 11]) && recoveredDates,
                "Damaged bookmarks should recover independently of campaign slots");
            library.SaveBookmarks(campaign, [11]);
            Check(reopened.ReadBookmarks(campaign, out recoveredDates).SetEquals([11]) && !recoveredDates,
                "Removed dates cannot reappear when reopening a campaign");
            Console.WriteLine("Atlas dates, separate campaigns, removal and independent backup recovery passed.");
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
            // Replace a format-1 quicksave in place. The previous file must
            // still be recoverable by a fresh reader after a format change.
            var expanded = Simulation.Load(rules, world.Save());
            for (int i = 0; i < 4096; i++)
                expanded.State.History.Add(new(expanded.Tick, expanded.Day, HistoricalEventKind.Employment,
                    0, 1, "Élodie", default, $"Office {i}"));
            var packed = library.Write(expanded, campaign, "Expanded", SaveSlotKind.Quick, thumbnail: [1, 2, 3]);
            var cold = new CampaignSaves(directory);
            byte[] bytes = File.ReadAllBytes(quickPath);
            Check(packed.Id == quick.Id && bytes.AsSpan().StartsWith("SOVSAVE\x02"u8) &&
                cold.List(rules).Single(e => e.Id == packed.Id).Slot?.Thumbnail is [1, 2, 3] &&
                cold.Load(rules, packed.Id).World.Save() == expanded.Save(), "Compressed discovery, thumbnail and load");
            bytes[^20] ^= 1;
            File.WriteAllBytes(quickPath, bytes);
            var backup = new CampaignSaves(directory).Load(rules, packed.Id);
            Check(backup.Recovered && backup.World.Save() == world.Save(), "Corrupt compressed save falls back to format 1");
            library.Write(expanded, campaign, "Restored", SaveSlotKind.Quick);
            library.Rename(packed.Id, "New archive name");
            var renamed = new CampaignSaves(directory).Load(rules, packed.Id);
            Check(!renamed.Recovered && renamed.Slot.Name == "New archive name" &&
                renamed.World.Save() == expanded.Save(), "Rename preserves compressed world bytes");
            using (var partial = File.OpenWrite(quickPath)) partial.SetLength(12);
            var recoveredPacked = new CampaignSaves(directory).Load(rules, packed.Id);
            Check(recoveredPacked.Recovered && recoveredPacked.Slot.Name == "Restored" &&
                recoveredPacked.World.Save() == expanded.Save(), "Truncated header falls back to a compressed backup");
            Console.WriteLine("Mixed-format and compressed backups, checksum failure, cold discovery and rename passed.");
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
