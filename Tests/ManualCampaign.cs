using Sovereign.Core;

// Replay a different player decision from the saved five-citizen campaign.
// No edits to the economy, population, training, terrain, votes or clock.
internal static class ManualCampaign
{
    internal static void Run(Balance rules, string folder)
    {
        static void Check(bool ok, string note)
        {
            if (!ok) throw new InvalidOperationException(note);
        }
        var game = Simulation.LoadCheckpoint(rules, Path.Combine(folder, "day-99.json"));
        var owner = game.State.Nations[0];
        Check(game.Day == 99 && !owner.Computer && game.HasLocalInventories, "Use a fresh campaign-story directory.");
        var soldiers = game.State.Citizens.Values.Where(c => c.Nation == 0 && c.Unit != null).Select(c => c.Id).ToArray();
        var post = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.Barracks && b.Complete);
        var troop = game.FormCompany(0, soldiers, "Home watch")!;
        troop.ReinforcementBarracks = post.Id;
        troop.Targets[UnitKind.Scout] = 1;
        troop.MaintainStrength = false;
        game.SetConstructionAutomation(0, false);
        game.SetManualConstructionStaffing(0, false);
        var idle = game.IdleWorkers(0).Where(p => p.WorkOrder == WorkerOrder.Automatic && p.Id != owner.Leader?.Citizen)
            .OrderBy(c => c.Age).ThenBy(c => c.Id).First();
        Check(game.OrderWorkers(0, [idle.Id], owner.Capital + new Point(7, 2)) == 1, "Hold a civilian at the capital.");
        var district = owner.HousingDistricts.Values.First();
        var survey = game.PreviewHousing(0, district.Bounds, district.Compact, district);
        Check(survey.Ready > 0, $"Find a reachable surveyed plot. {survey.Message}");
        var selected = survey.Plots.Last(p => !survey.Blocked.ContainsKey(p));
        Check(game.BuildDistrictPlot(0, district.Id, selected, out var message), message);
        int house = game.State.Buildings.Values.Single(b => b.Nation == 0 && b.Kind == BuildingKind.House && b.Position == selected).Id;
        Check(game.ProposePolicy(0, CivicPolicy.WageRelief).Problem == null, "Introduce wage relief.");
        var order = game.TrainReplacement(0, troop.Id, UnitKind.Scout);
        Check(order == null, $"One-off scout order. {order}");
        int trainee = post.Queue.Single(e => e.Company == troop.Id).Citizen;
        game.SetAdministrationPause(0, true);
        int opening = game.State.Buildings.Values.Count(b => b.Nation == 0 && b.Kind == BuildingKind.House);
        var replay = Simulation.Load(rules, game.Save());
        int compares = 0;
        int start = game.Day;
        while (game.Day < start + 2 * CampaignDate.DaysPerYear)
        {
            int today = game.Day;
            foreach (var branch in new[] { game, replay })
            {
                if (today == start + 1) branch.SetAdministrationPause(0, false);
                if (today == start + 10) branch.SetAdministrationPause(0, true);
                if (today == start + 11) branch.SetAdministrationPause(0, false);
                if (today == start + CampaignDate.DaysPerYear)
                {
                    Check(branch.ResumeHeldWorkers(0, [idle.Id]) == 1, "Release the held citizen only on explicit request.");
                    branch.SetConstructionAutomation(0, true);
                }
                while (branch.Day == today) branch.Advance();
            }
            Check(game.Save() == replay.Save(), $"Manual override divergence on day {game.Day}");
            compares++;
            if (today < start + CampaignDate.DaysPerYear)
            {
                Check(!owner.ConstructionAutomation && !owner.StaffManualConstruction &&
                    idle.WorkOrder == WorkerOrder.Hold && idle.Workplace == 0 && idle.Unit == null &&
                    game.State.Buildings.Values.Count(b => b.Nation == 0 && b.Kind == BuildingKind.House) == opening,
                    $"Automatic work overrode an explicit hold or housing policy on day {game.Day}.");
            }
            Check(!troop.MaintainStrength && game.StrengthOf(troop, UnitKind.Scout).Training <= 1,
                "The one-off order enabled automatic training or trained a duplicate.");
            replay = Simulation.Load(rules, replay.Save());
        }
        Check(game.State.Buildings[house].Complete && game.State.Citizens[trainee].Company == troop.Id &&
            game.StrengthOf(troop, UnitKind.Scout).Active == 1 && owner.ConstructionAutomation &&
            idle.WorkOrder != WorkerOrder.Hold && !owner.StaffManualConstruction, "Check the house, service and restored policy.");
        Console.WriteLine($"Day {game.Day} · {compares} matching reloads · worker #{idle.Id} held for one year · " +
            $"house #{house} complete · scout #{trainee} in Home watch · {game.Population(0)} residents.");
    }
}
