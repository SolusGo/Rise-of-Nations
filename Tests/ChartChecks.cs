using Sovereign.Core;

internal static class ChartChecks
{
    public static void Run(Balance rules)
    {
        static void Check(bool good, string problem)
        {
            if (!good) throw new InvalidOperationException(problem);
        }
        var sim = Simulation.New(rules, 42);
        var ids = sim.State.Citizens.Values.Where(c => sim.CanOrder(c, 0)).Take(5).Select(c => c.Id).ToArray();
        Check(sim.AssignGroup(0, 1, [ids[0], ids[1]], false), "Static assignment failed");
        var legacy = Simulation.Load(rules, sim.Save());
        Check(legacy.State.Nations[0].Chart == null && legacy.GroupMembers(0, 1).SequenceEqual(ids.Take(2)), "Legacy group lost");
        var owner = sim.State.Nations[0];
        owner.Chart = new() { LinkNewCompanies = true };
        var marker = new MapBookmark("Port", owner.Capital, 84, 1.3f, true);
        Check(sim.SetView(0, 9, marker) && !sim.SetView(0, 0, marker) && !sim.SetView(1, 9, marker) &&
            !sim.SetView(0, 9, marker with { Position = new Point(99999, 0) }), "Invalid bookmark accepted");
        Check(sim.DecorateGroup(0, 1, "Town crew", "TC", "ffd6a0"), "Static identity failed");
        foreach (var id in ids.Skip(2)) sim.State.Citizens[id].Unit = UnitKind.Infantry;
        var unit = sim.FormCompany(0, [ids[2], ids[3]], "Town guard")!;
        Check(sim.GroupInfo(0, 2)?.Company == unit.Id && sim.GroupMembers(0, 1).SequenceEqual(ids.Take(2)), "Auto slot replaced static group");
        Check(sim.AddCompanyMembers(0, unit.Id, [ids[4]]) == 1 && sim.GroupMembers(0, 2).Count == 3, "Reinforcement missing");
        Check(sim.AssignGroup(0, 2, ids.Skip(2), true) && sim.RemoveCompanyMembers(0, unit.Id, [ids[2]]) == 1 &&
            sim.GroupMembers(0, 2).SequenceEqual(ids.Skip(3)), "Membership did not follow company");
        Check(sim.SetGroupSource(0, 3, GroupSource.Independent) && sim.GroupMembers(0, 3).SequenceEqual([ids[2]]), "Role filter incorrect");
        Check(sim.SetGroupSource(0, 7, GroupSource.UnitType, type: UnitKind.Archer) &&
            !sim.SetGroupSource(0, 7, GroupSource.Static) && sim.GroupInfo(0, 7)?.Type == UnitKind.Archer,
            "Freezing an empty membership destroyed its link");
        Check(sim.SetGroupSource(0, 4, GroupSource.UnitType, type: UnitKind.Infantry) &&
            sim.RemoveFromGroup(0, 4, [ids[4]]) && sim.GroupMembers(0, 4).SequenceEqual(ids.Skip(2).Take(2)), "Role exclusion failed");
        Check(sim.AssignGroup(0, 2, [ids[1]], true) && sim.RemoveFromGroup(0, 2, [ids[3]]), "Company edits failed");
        Check(sim.SwapGroups(0, 2, 5) && sim.FreeGroup(0) == 2, "Moving a linked group retained a stale slot");
        var copy = CampaignSnapshot.Capture(sim.State);
        Check(sim.SetView(0, 9, marker with { Name = "Trade quay" }) && copy.Nations[0].Chart!.Views[9] == marker,
            "Asynchronous save shared the live bookmark");
        var loaded = Simulation.Load(rules, sim.Save());
        Check(loaded.State.Nations[0].Chart!.Views[9].Name == "Trade quay" && loaded.GroupInfo(0, 1)?.Name == "Town crew" &&
            loaded.GroupMembers(0, 5).SequenceEqual([ids[1], ids[4]]) && loaded.GroupMembers(0, 4).Count == 2,
            "Group, linked edits or view missing after reload");
        Check(loaded.ArchiveCompany(0, unit.Id) && loaded.GroupInfo(0, 5) == null && loaded.GroupMembers(0, 5).Count == 0,
            "Archived company did not release its slot");
        Check(loaded.GroupMembers(0, 3).Count == 3, "Role group did not refresh after disbanding");
        Check(loaded.AssignGroup(0, 1, loaded.GroupMembers(0, 3), true) && loaded.GroupMembers(0, 1).Count == 5,
            "Static merge failed");
        loaded.State.Citizens[ids[0]].Embarked = 17;
        loaded.State.Citizens[ids[1]].Nation = 1;
        loaded.State.Citizens[ids[2]].Health = 0;
        Check(loaded.GroupMembers(0, 1).Count == 2 && loaded.GroupMembers(0, 3).Count == 2, "Ineligible group member");
        loaded.State.Citizens[ids[0]].Embarked = 0;
        Check(loaded.GroupMembers(0, 1).Count == 3, "Disembarked member not restored");
        Check(loaded.ClearGroup(0, 1) && loaded.FreeGroup(0) == 1, "Clear did not restore slot");
        Console.WriteLine("PASS control groups, company links, role membership, temporary absence, camera bookmarks, save compatibility");
    }
}
