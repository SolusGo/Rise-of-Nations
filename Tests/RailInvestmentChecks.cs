namespace Sovereign.Core;

public sealed partial class Simulation
{
    // An industrial seller has two platforms. Its first platform has no
    // workers or fuel. Only the AI may construct, repair or buy rolling stock.
    internal static void VerifyRailInvestment(Balance rules, bool weather = false)
    {
        rules.StartingStock[Resource.Food] = 700;
        rules.StartingStock[Resource.Gold] = 900;
        var game = New(rules, 42, world: new WorldSettings(Nations: 2, LocalStores: true, Diplomacy: true));
        var state = game.State;
        var seller = state.Nations[0];
        var buyer = state.Nations[1];
        seller.Computer = true;
        buyer.Computer = false;
        seller.Research.Completed.Add("rail-engineering");
        var hall = game.CourtSeat(seller)!;
        var spare = game.AddBuilding(0, BuildingKind.FreightStation, hall.Position + new Point(-12, 9), 1);
        spare.MaximumWorkers = 0;
        var from = game.AddBuilding(0, BuildingKind.FreightStation, hall.Position + new Point(8, 9), 1);
        var to = game.AddBuilding(1, BuildingKind.FreightStation, hall.Position + new Point(30, 9), 1);
        var crossing = new Settlement
        {
            Id = state.NextSettlementId++, Nation = 1, Name = "Border Fields", Center = to.Position,
            AnchorBuilding = to.Id, FoundedDay = game.Day
        };
        state.Settlements.Add(crossing.Id, crossing);
        var house = game.AddBuilding(1, BuildingKind.House, to.Position + new Point(-2, -9), 1);
        to.Settlement = house.Settlement = crossing.Id;
        from.Settlement = spare.Settlement = hall.Settlement;
        state.RoadRevision++;
        void Stock(Building b, Resource resource, float amount)
        {
            b.Inventory ??= new float[Nation.ResourceCount];
            b.Inventory[(int)resource] += amount;
            state.Nations[b.Nation].Stock[(int)resource] += amount;
        }
        // The export platform cannot store three years of iron. Supply
        // the balance from the capital and clear arrivals into a warehouse.
        Stock(hall, Resource.Iron, 100);
        Stock(from, Resource.Iron, 140);
        Stock(from, Resource.Fuel, 130);
        Stock(from, Resource.Tools, 70);
        Stock(from, Resource.Steel, 96);
        Stock(to, Resource.Food, 140);
        foreach (var stop in new[] { from, to })
        {
            stop.MinimumWorkers = 1;
            stop.MaximumWorkers = 1;
            var worker = state.Citizens.Values.First(c => c.Nation == stop.Nation && c.Id != state.Nations[stop.Nation].Leader?.Citizen);
            worker.Workplace = stop.Id;
            worker.Position = game.BuildingEntrance(stop);
            worker.Activity = Activity.Working;
            if (stop == to) worker.Home = house.Id;
        }
        var warehouse = game.AddBuilding(1, BuildingKind.Warehouse, to.Position + new Point(10, 1), 1);
        warehouse.Settlement = crossing.Id;
        state.RoadRevision++;
        var porter = state.Citizens.Values.Last(p => p.Nation == 1 && p.Workplace == 0 && p.Id != buyer.Leader?.Citizen);
        porter.Home = house.Id;
        porter.Position = game.BuildingEntrance(house);
        Check(game.AssignFreight(1, [porter.Id], to.Id, warehouse.Id, Resource.Iron, 3, 120) == 1, "No inbound transfer");
        game.RefreshAssignments();
        game.RefreshPeople();
        void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException($"Year {game.Day / 24 + 1} day {game.Day}. {message}. " +
                $"Crew {game.OnDuty(from)}/{game.OnDuty(to)}, track {state.Railways.Count}, engines {state.Trains.Count}, " +
                $"delivered {state.Trains.Values.Sum(t => t.Delivered)}, iron {game.LocalStock(from, Resource.Iron)}, " +
                $"fuel {game.LocalStock(from, Resource.Fuel)}, health {state.Railways.Values.FirstOrDefault()?.Health}");
        }
        int Sign(Simulation sim, TreatyKind kind, int days)
        {
            var offer = sim.ProposeTreaty(1, 0, kind, days, kind == TreatyKind.IronSupply ? 5 : 0,
                tariffPercent: kind == TreatyKind.IronSupply ? 20 : 0);
            Check(offer.Offer is not null && sim.AnswerTreaty(0, offer.Offer.Id, true) == null, $"Signature {offer.Problem}");
            return offer.Offer!.Id;
        }
        int access = Sign(game, TreatyKind.FreightAccess, 85);
        int contract = Sign(game, TreatyKind.IronSupply, 84);
        var treaty = state.Treaties[contract];
        Check(game.SurveyRail(0, from.Id, to.Id).Problem == null, "No valid survey " + game.SurveyRail(0, from.Id, to.Id).Problem);
        if (weather)
        {
            game.CheckRailFloods(from, to, treaty);
            return;
        }
        var snapshot = game.Save();
        foreach (string refusal in new[] { "no fuel", "low tools", "famine", "permit", "bankrupt", "crew", "paused", "player" })
        {
            var branch = Load(rules, snapshot);
            var owner = branch.State.Nations[0];
            var platform = branch.State.Buildings[from.Id];
            switch (refusal)
            {
                case "no fuel": platform.Inventory![(int)Resource.Fuel] = owner.Stock[(int)Resource.Fuel] = 0; break;
                case "low tools": platform.Inventory![(int)Resource.Tools] = owner.Stock[(int)Resource.Tools] =
                    game.SurveyRail(0, from.Id, to.Id).Cost[Resource.Tools]; break;
                case "famine": owner.MealCoverage = .5f; break;
                case "permit": branch.State.Treaties[access].Expires = branch.Day + 2; break;
                case "bankrupt": branch.State.Nations[1].SetTreasury(0); break;
                case "crew": foreach (var p in branch.State.Citizens.Values) p.Activity = Activity.Resting; break;
                case "paused": owner.Administration.Paused = true; break;
                case "player": owner.Computer = false; break;
            }
            branch.PlanExportRail(branch.State.Treaties[contract], Resource.Iron, 3);
            Check(branch.State.Railways.Count == 0, "Speculative line with " + refusal);
        }

        var mirror = Load(rules, snapshot);
        float[] byYear = new float[3];
        bool repaired = false, off = false;
        int replays = 0;
        for (int day = 1; day <= 3 * CampaignDate.DaysPerYear; day++)
        {
            var line = state.Railways.Values.FirstOrDefault(l => l.Nation == 0);
            if (day == 17)
            {
                Check(line is { Construction: >= 1 } && line.From == from.Id && line.To == to.Id &&
                    state.Trains.Values.Any(t => t.Line == line.Id && t.Delivered > 0), "No voluntary export service");
                Check(!game.RailContracts(1, line!.Id).Any() &&
                    game.RailContracts(0, line.Id).Single() is { Days: 68, Goods: Resource.Iron, NetPrice: 4, Quantity: 3 },
                    "Wrong terms or disclosed export advice");
                var shortAccess = Load(rules, game.Save());
                shortAccess.State.Treaties[access].Expires = day + 3;
                Check(shortAccess.RailContracts(0, line.Id).Single() is { Days: 3, PermitEndsFirst: true }, "Permit expiry hidden");
                line.Health = mirror.State.Railways[line.Id].Health = 9;
                mirror = Load(rules, game.Save());
            }
            if (day is 29 or 35)
            {
                Check(line != null && game.ToggleRail(0, line.Id) && mirror.ToggleRail(0, line.Id), "Closure failed");
                off = day == 29;
            }
            if (day == 47)
                Check(game.RevokeTreaty(1, access) && mirror.RevokeTreaty(1, access), "Revocation failed");
            if (day == 53)
                Check(Sign(game, TreatyKind.FreightAccess, 32) == Sign(mirror, TreatyKind.FreightAccess, 32), "New permission diverged");
            if (day is >= 47 and < 53)
                Check(!game.RailContracts(0, line!.Id).Any(), "Revoked access still shown");
            float delivered = state.Trains.Values.Sum(t => t.Delivered);
            while (game.Day == day)
            {
                var spent = seller.UsedToday.ToArray();
                var repair = line is { Health: < 20 } ? RailRepairCost(line) : null;
                game.Advance();
                mirror.Advance();
                if (repair != null && line!.Health >= 90)
                {
                    foreach (var (item, n) in repair)
                        Check(seller.UsedToday[(int)item] >= n + (game.Day == day ? spent[(int)item] : 0), $"Unpaid repair of {item}");
                    repaired = true;
                }
            }
            float gain = state.Trains.Values.Sum(t => t.Delivered) - delivered;
            if (off || day is >= 47 and < 53) Check(gain == 0, "Delivery while closed or without consent");
            byYear[(day - 1) / CampaignDate.DaysPerYear] += gain;
            Check(state.Railways.Count <= 1 && state.Trains.Count <= 1 &&
                state.Railways.Values.All(l => l.From == from.Id && l.To == to.Id), "Wrong station or duplicate investment");
            Check(game.Save() == mirror.Save(), "Daily replay diverged");
            mirror = Load(rules, game.Save());
            replays++;
        }
        Console.WriteLine($"Investment over {replays} days · annual train deliveries {string.Join("/", byYear)}, " +
            $"duties {treaty.DutiesRetained}, all shipments {treaty.IronDelivered}, paid repair {repaired}.");
        Check(repaired && byYear.All(amount => amount > 0) && treaty.DutiesRetained * 3 == treaty.IronDelivered &&
            treaty.IronDelivered >= byYear.Sum() && treaty.IronDelivered <= 240 && game.LocalStock(warehouse, Resource.Iron) > 0, "Rail service failed to recover or double-billed");
    }
}
