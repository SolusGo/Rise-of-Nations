namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyOpeningCrew(Balance rules)
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }
        foreach (bool local in new[] { false, true })
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: local, Diplomacy: true));
            var owner = game.State.Nations[0];
            Point at = Enumerable.Range(0, 100).Select(i => owner.Capital + Point.Polar(i * 2.399963f, 13))
                .First(p => game.PlacementProblem(0, BuildingKind.Marketplace, p) == null);
            Check(game.Place(0, BuildingKind.Marketplace, at, out string reason), reason);
            var site = game.State.Buildings.Values.Last();
            int id = site.Id;
            site.MinimumWorkers = 1;
            site.MaximumWorkers = 1;
            string old = game.Save();
            int seats = rules.Buildings[site.Kind].Jobs;
            Check(!game.PlanOpeningCrew(1, id, 1, 2) && !game.PlanOpeningCrew(0, id, -1, 1) &&
                !game.PlanOpeningCrew(0, id, 3, 2) && !game.PlanOpeningCrew(0, id, 0, seats + 1) &&
                game.PlanOpeningCrew(0, id, 0, 0) && game.PlanOpeningCrew(0, id, 0, seats) &&
                game.Save() == old && Load(rules, old).Save() == old, "Invalid or cleared plan altered old settings.");
            Check(game.PlanOpeningCrew(0, id, 1, 2) && game.StaffingLimit(site) == 1 && site.MinimumWorkers == 1,
                "Planning regular jobs changed the builders.");
            var transfer = Load(rules, game.Save());
            var remote = transfer.AddSettlement(0, at, id, "Market Hill");
            transfer.State.Buildings[id].Settlement = remote.Id;
            transfer.CedeSettlement(remote, 1);
            Check(transfer.State.Buildings[id].Nation == 1 && transfer.State.Buildings[id].OnCompletion == null,
                "A new owner inherited a private staffing order.");
            var builders = game.State.Citizens.Values.Where(c => game.CanOrder(c, 0)).Select(c => c.Id).Take(1).ToArray();
            owner.Administration.Paused = true;
            Check(game.OrderConstruction(0, builders, id) == 1, "Manual builder could not start while automation was paused.");
            int dayTicks = (int)(rules.SecondsPerDay * rules.TickRate);
            var builder = game.State.Citizens[builders[0]];
            bool InProgress() => local ? builder.Supply is { Collected: true } && builder.Cargo > 0 : site.Progress > 0;
            for (int i = 0; !InProgress() && i < dayTicks * 3; i++) game.Advance();
            Check(InProgress() && !site.Complete, $"Missing active builder, {builder.Activity}, {site.Progress}.");
            var copy = CampaignSnapshot.Capture(game.State);
            var replay = Load(rules, System.Text.Json.JsonSerializer.Serialize(copy, Balance.Json));
            Check(replay.Save() == game.Save() && replay.State.Buildings[id].OnCompletion == new OpeningCrew(1, 2),
                "The plan was lost from the detached save.");
            for (int i = 0; !site.Complete && i < dayTicks * 18; i++) { game.Advance(); replay.Advance(); }
            Check(site.Complete && game.Save() == replay.Save() && site.OnCompletion == null &&
                site.MinimumWorkers == 1 && site.MaximumWorkers == 2 && !game.PlanOpeningCrew(0, id, 0, 0),
                 $"Opening plan lost · completion {site.Progress}, worker {builder.Activity}, day {game.Day}, {game.ConstructionMaterials(site, Resource.Wood)} wood, {game.ConstructionMaterials(site, Resource.Stone)} stone.");
            game.AssignJobsAndHomes();
            Check(game.Workers(id) == 0, "The plan bypassed paused automation.");
            game.SetCrewLock(site, true);
            owner.Administration.Paused = false;
            game.AssignJobsAndHomes();
            Check(game.Workers(id) == 0, "The plan bypassed a manual crew lock.");
            game.SetCrewLock(site, false);
            game.AssignJobsAndHomes();
            Check(game.Workers(id) == 2, $"Expected two workers, found {game.Workers(id)}.");
            Console.WriteLine($"Local inventories {local} · one builder, paused opening, two regular jobs, ownership and mid-build save passed.");
        }
    }
}
