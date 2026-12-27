namespace Sovereign.Core;

public sealed partial class Simulation
{
    // The first shipment is already moving. Follow a real supply agreement
    // through repeated closures with no further manual freight orders.
    internal void VerifyExportRail(int trainId, int contract)
    {
        Load(Rules, Save()).VerifyBorderWait(trainId, contract);
        Load(Rules, Save()).FollowExportRail(trainId, contract, false);
        FollowExportRail(trainId, contract, true);
    }

    private void VerifyBorderWait(int trainId, int contract)
    {
        var train = State.Trains[trainId];
        var line = State.Railways[train.Line];
        var destination = State.Buildings[line.To];
        var origin = State.Buildings[line.From];
        var treaty = State.Treaties[contract];
        var worker = State.Citizens.Values.First(c => c.Workplace == destination.Id);
        worker.Activity = Activity.Resting;
        void FinishLeg()
        {
            for (int i = 0; train.Moving && i < Rules.TickRate * Rules.SecondsPerDay; i++)
            {
                State.Tick++;
                AdvanceTrains();
            }
            if (train.Moving) throw new InvalidOperationException("Train failed to reach the platform.");
        }
        // Finish the first trip while the crew is on break.
        FinishLeg();
        DispatchTrains();
        if (train.Moving || !train.Returning || train.Load != 3 || treaty.IronDelivered != 0 || train.Receipts != null)
            throw new InvalidOperationException("An unstaffed platform must wait without billing.");
        var expired = Load(Rules, Save());
        var other = expired.State.Trains[trainId];
        expired.State.Tick += (long)(Rules.TickRate * Rules.SecondsPerDay);
        expired.DispatchTrains();
        if (!other.Moving || other.Load != 3 || expired.State.Treaties[contract].DutiesRetained != 0)
            throw new InvalidOperationException("A missed day must send the cargo back unpaid.");
        var resumed = Load(Rules, Save());
        worker.Activity = resumed.State.Citizens[worker.Id].Activity = Activity.Working;
        DispatchTrains();
        resumed.DispatchTrains();
        if (Save() != resumed.Save() || train.Load != 0 || train.Delivered != 3 ||
            train.Receipts is not [{ Quantity: 3 }] || treaty.DutiesRetained != 1)
            throw new InvalidOperationException("A returning crew must unlock one payment after reload.");
        FinishLeg();
        DispatchTrains();
        worker.Activity = Activity.Resting;
        string before = Save();
        if (DispatchTreatyTrain(treaty, Resource.Iron, 3) || ExportRailAdvice(1, train.Id) != null ||
            ExportRailAdvice(0, train.Id)?.Contains("receiving station") != true || Save() != before)
            throw new InvalidOperationException("Unconfirmed unloading consumed fuel or shared the seller's advice.");
        worker.Activity = Activity.Working;
        Load(Rules, Save()).VerifyExportSignal(trainId, contract);
        if (!OnDuty(origin) || !DispatchTreatyTrain(treaty, Resource.Iron, 3))
            throw new InvalidOperationException("A staffed pair of platforms failed to resume.");
        Console.WriteLine("Rail export shift change, refused departure, return deadline, receipts and reload passed.");
    }

    private void VerifyExportSignal(int trainId, int contract)
    {
        var train = State.Trains[trainId];
        var line = State.Railways[train.Line];
        var source = State.Buildings[line.From];
        var sale = State.Treaties[contract];
        var buyer = State.Nations[sale.Proposer];
        State.Nations[sale.Receiver].Computer = true;
        sale.LastPaidDay = Day;
        var crossing = new FreightTrain { Id = State.NextId++, Line = line.Id, Material = Resource.Iron, Moving = true, Returning = true };
        State.Trains.Add(crossing.Id, crossing);
        float fuel = LocalStock(source, Resource.Fuel), iron = LocalStock(source, Resource.Iron), gold = buyer.Amount(Resource.Gold);
        bool Untouched(Simulation game) => game.LocalStock(game.State.Buildings[line.From], Resource.Fuel) == fuel &&
            game.LocalStock(game.State.Buildings[line.From], Resource.Iron) == iron &&
            game.State.Nations[buyer.Id].Amount(Resource.Gold) == gold && game.State.Trains[trainId].Load == 0;
        DispatchCommercialCargo(sale);
        DispatchCommercialCargo(sale);
        if (train.AwaitingSignal?.Treaty != contract || !Untouched(this) || train.Moving ||
            State.Citizens.Values.Any(c => c.Freight?.TreatyId == contract) || ExportRailAdvice(buyer.Id, trainId) != null ||
            ExportRailAdvice(line.Nation, trainId)?.Contains("shared track") != true)
            throw new InvalidOperationException("A red signal must hold one request without loading or charging.");
        string waiting = Save();
        var cancelled = Load(Rules, waiting);
        var permit = cancelled.State.Treaties.Values.Single(t => t.Kind == TreatyKind.FreightAccess);
        if (!cancelled.RevokeTreaty(buyer.Id, permit.Id)) throw new InvalidOperationException("Permit revocation failed.");
        cancelled.ReviewExportSignals();
        if (cancelled.State.Trains[trainId].AwaitingSignal != null || !Untouched(cancelled))
            throw new InvalidOperationException("A revoked permit must clear an unpaid signal request.");
        var timeout = Load(Rules, waiting);
        timeout.State.Tick = train.AwaitingSignal.Until;
        timeout.ReviewExportSignals();
        if (timeout.State.Trains[trainId].AwaitingSignal != null || !Untouched(timeout))
            throw new InvalidOperationException("A missed signal deadline must release the shipment for other carriers.");
        var resumed = Load(Rules, waiting);
        foreach (var game in new[] { this, resumed })
        {
            game.State.Trains.Remove(crossing.Id);
            game.ReviewExportSignals();
            game.ReviewExportSignals();
        }
        if (train.AwaitingSignal != null || !train.Moving || train.TreatyId != contract || train.Load != 3 ||
            LocalStock(source, Resource.Iron) != iron - 3 || LocalStock(source, Resource.Fuel) != fuel - 2 * RailFuel(line.Length) ||
            buyer.Amount(Resource.Gold) != gold || Save() != resumed.Save())
            throw new InvalidOperationException("A clear signal must dispatch once, with identical costs after reload.");
        Console.WriteLine("Shared export track, red signal, cancellation, timeout and single departure after reload passed.");
    }

    private void FollowExportRail(int trainId, int contract, bool localHousing)
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }
        var train = State.Trains[trainId];
        var line = State.Railways[train.Line];
        var origin = State.Buildings[line.From];
        var destination = State.Buildings[line.To];
        var treaty = State.Treaties[contract];
        var seller = State.Nations[treaty.Receiver];
        var buyer = State.Nations[treaty.Proposer];
        origin.Inventory![(int)Resource.Iron] += 60;
        seller.Stock[(int)Resource.Iron] += 60;
        buyer.SetTreasury(buyer.Treasury + 200);
        seller.Computer = true;
        // Staff the border settlement from a real nearby home. These people
        // still return for rest, draw food and commute under the usual rules.
        if (localHousing)
        {
            var crew = State.Citizens.Values.First(c => c.Workplace == destination.Id);
            var spot = Enumerable.Range(0, 90).Select(i => destination.Position + Point.Polar(i * 2.399963f, 7 + MathF.Sqrt(i)))
                .First(p => Terrain.Walkable(p) && State.Buildings.Values.All(b => p.DistanceTo(b.Position) > 6));
            var lodge = AddBuilding(buyer.Id, BuildingKind.House, spot, 1);
            lodge.Settlement = destination.Settlement;
            crew.Home = lodge.Id;
            destination.Inventory ??= new float[Nation.ResourceCount];
            destination.Inventory[(int)Resource.Food] += 40;
            buyer.Stock[(int)Resource.Food] += 40;
        }
        RefreshAssignments();
        RefreshPeople();
        float supply = LocalStock(origin, Resource.Iron) + LocalStock(destination, Resource.Iron) + train.Load;
        float fuel = LocalStock(origin, Resource.Fuel);
        var mirror = Load(Rules, Save());
        int runs = 0, closed = 0, reopened = 0, paid = 0;
        int start = Day;
        float previous = 0;
        bool loaded = false;
        for (int i = 0; i < Rules.TickRate * Rules.SecondsPerDay * 22; i++)
        {
            if (train.TreatyId == contract && !loaded)
            {
                loaded = true;
                runs++;
                previous = train.Delivered;
                if (runs is 1 or 4)
                {
                    Check(ToggleRail(0, line.Id) && mirror.ToggleRail(0, line.Id) && line.Closed, "Close loaded track");
                    closed++;
                    Check(Save() == mirror.Save(), "Closure diverged before the reload.");
                    mirror = Load(Rules, Save());
                }
            }
            if (loaded && train.TreatyId == 0)
            {
                loaded = false;
                if (line.Closed)
                {
                    Check(train.Load == 0 && train.Delivered == previous && ToggleRail(0, line.Id) &&
                        mirror.ToggleRail(0, line.Id), "Return unpaid goods and reopen after closure");
                    reopened++;
                }
                else if (train.Delivered > previous) paid++;
            }
            int day = Day;
            Advance();
            mirror.Advance();
            if (day != Day)
            {
                Check(Save() == mirror.Save(), $"Daily replay of foreign freight diverged on day {Day}.");
                mirror = Load(Rules, Save());
            }
        }
        if (train.TreatyId == contract && !loaded) runs++;
        Console.WriteLine($"Export service with local housing {localHousing} over {Day - start} days, runs {runs}, paid {paid}, closed {closed}, reopened {reopened}, " +
            $"train {train.Delivered}, treaty {treaty.IronDelivered}, duties {treaty.DutiesRetained}, status {train.Status}, " +
            $"stores {LocalStock(origin, Resource.Iron)}/{LocalStock(destination, Resource.Iron)}, fuel {LocalStock(origin, Resource.Fuel)}, crews {OnDuty(origin)}/{OnDuty(destination)}.");
        float transit = State.Citizens.Values.Where(p => p.Freight?.TreatyId == contract).Sum(p => p.Cargo);
        Check(LocalStock(origin, Resource.Iron) + LocalStock(destination, Resource.Iron) + train.Load + transit == supply &&
            fuel - LocalStock(origin, Resource.Fuel) == (runs - 1) * 2 * RailFuel(line.Length),
            "Lost or duplicated iron or round-trip fuel.");
        Check(Save() == mirror.Save() && closed == reopened &&
            (localHousing ? closed == 2 && paid >= 6 && train.Receipts?.Length == 5 : runs == 1 && treaty.IronDelivered > 0) &&
            train.Delivered == paid * 3 && treaty.IronDelivered >= train.Delivered &&
            treaty.DutiesRetained * 3 == treaty.IronDelivered, "Automatic service did not resume or charged for an undelivered load.");
    }
}
