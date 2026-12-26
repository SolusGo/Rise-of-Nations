namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifyHomecoming(Simulation settled, int household, int host, int originalTown)
    {
        static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException(why);
        }
        var sim = Load(settled.Rules, settled.Save());
        var town = sim.State.Settlements[originalTown];
        var family = sim.State.Citizens.Values.Where(p => p.Household == household && p.Nation == host).ToArray();
        Check(family.Length == 2 && family.All(p => p.Refuge?.Town == originalTown) && sim.ShelteredHouseholds(host).Contains(household),
            "New residents remember their own town of origin");
        var first = family[0];
        var second = family[1];
        var hall = sim.State.Buildings.Values.First(b => b.Kind == BuildingKind.TownHall && b.Nation == host);
        foreach (var person in family)
        {
            if (person.Cargo <= 0) continue;
            float unload = sim.AcceptDelivery(person, hall);
            person.Cargo -= unload;
            person.CargoAlreadyCounted = person.Cargo > 0;
        }
        town.OccupyingNation = 2;
        town.OccupationDays = 2;
        Check(sim.ReviewHomecoming(host, household)?.Problem != null, "No homecoming under siege");
        town.OccupyingNation = null;
        town.OccupationDays = 0;
        if (host != 0)
        {
            Check(sim.ReviewHomecoming(host, household)?.Problem != null, "Access for the outbound journey is not return passage");
            var access = sim.ProposeTreaty(host, 0, TreatyKind.MilitaryAccess).Offer;
            Check(access != null && sim.AnswerTreaty(0, access.Id, true) == null, "Grant return passage");
        }
        string before = sim.Save();
        var plan = sim.ReviewHomecoming(host, household)!;
        Check(plan is { Problem: null } && plan.People.Length == 2 && plan.Food == 2 * sim.RationCapacity &&
            (host == 0 ? plan.DomesticHome > 0 : plan.DomesticHome == 0) && before == sim.Save(),
            $"A safe household return without foreign street addresses. {plan}");
        second.WorkOrder = WorkerOrder.Hold;
        Check(sim.ReturnHousehold(host, plan) != null && first.Migration == null, "Protected duties");
        second.WorkOrder = WorkerOrder.Automatic;
        var agency = Load(sim.Rules, sim.Save());
        agency.State.Tick += (long)(3 * sim.Rules.TickRate * sim.Rules.SecondsPerDay);
        var player = Load(sim.Rules, agency.Save());
        player.State.Nations[host].Administration.ReturnFamilies = true;
        player.ReviewHomecomings();
        Check((player.State.Citizens[first.Id].Migration is { Returning: true }) == (host == 0),
            "Delegated homecomings only operate within national borders");
        agency.State.Nations[host].Computer = true;
        agency.State.Nations[host].Administration.Paused = true;
        agency.State.Nations[0].Computer = true;
        agency.ReviewHomecomings();
        Check(agency.State.Citizens[first.Id].Migration is null, "Paused administration protects sheltered residents");
        agency.State.Nations[host].Administration.Paused = false;
        agency.ReviewHomecomings();
        Check(agency.State.Citizens[first.Id].Migration is { Returning: true }, "AI safe homecoming");
        float prior = sim.State.Nations[host].Amount(Resource.Food);
        Check(sim.ReturnHousehold(host, plan) is null && family.All(p => p.Migration?.Returning == true) &&
            Math.Abs(prior - sim.State.Nations[host].Amount(Resource.Food) - plan.Food) < .001f, "Bookings and paid return supplies");
        int home = first.Migration!.Destination;
        var paused = Load(sim.Rules, sim.Save());
        Check(paused.State.Citizens[first.Id].Migration is { Returning: true } && paused.ReservedBedsByHome()[home] == 2,
            "Saved return trip holds all beds");
        paused.State.Settlements[originalTown].OccupyingNation = 2;
        paused.State.Settlements[originalTown].OccupationDays = 1;
        paused.ContinueRelocation(paused.State.Citizens[first.Id]);
        Check(family.All(p => paused.State.Citizens[p.Id].Migration is { Returning: false } m && m.Destination != home) &&
            !paused.ReservedBedsByHome().ContainsKey(home), "Renewed siege recalls everyone and releases reservations");
        int count = sim.State.Citizens.Count;
        float wealth = family.Sum(c => c.Wealth);
        foreach (var p in family)
        {
            p.Position = sim.HomePosition(sim.State.Buildings[home], p.Id);
            sim.ContinueRelocation(p);
            if (p == first) Check(first.Home == 0 && first.Nation == host, "Wait for the dependent");
        }
        Check(family.All(p => p.Refuge is null && p.Home == home && p.Nation == 0 && p.Household == household) &&
            family.Sum(c => c.Wealth) == wealth && second.Parent == first.Id && sim.State.Citizens.Count == count,
            "Identity, citizenship, kinship, funds and population conserved");
        Console.WriteLine($"Family homecoming from nation {host} passed checks, consent, recall, AI, dependency and save tests.");
    }
}
