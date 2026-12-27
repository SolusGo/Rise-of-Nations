namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyPoliticalTransition(Balance rules)
    {
        static void Check(bool ok, string issue)
        {
            if (!ok) throw new InvalidOperationException(issue);
        }

        // A prepared crisis, deliberately harsher than an ordinary forecast.
        // No trust, votes, elections, strikes, orders or treaties are scripted.
        Simulation Opening(bool field)
        {
            var sim = FrontierScenario(rules, spectator: true, negotiate: false, crossing: true);
            var region = sim.State.Settlements.Values.Single(t => t.Name == "Briar Crossing");
            var parent = sim.State.Nations[0];
            foreach (var person in sim.State.Citizens.Values.Where(c => c.Nation == 0))
            {
                person.Hunger = 88;
                person.Happiness = 24;
                person.Wealth = 0;
            }
            region.FoodCharterDay = 1;
            region.Priority = LocalPriority.Food;
            if (field)
            {
                Check(sim.Plan(parent, BuildingKind.Farm, region.Center, true), "Cannot place the district farm.");
                var farm = sim.State.Buildings.Values.Last();
                farm.Progress = 1;
                farm.CropStock = 0;
                sim.State.Weather.Add(101, new WeatherIncident(101, 0, WeatherHazard.Drought, 1, 1, 12, farm.Position, .8f, farm.Id));
            }
            sim.SetTax(parent.Id, .31f);
            parent.SetTreasury(0);
            parent.Stock[(int)Resource.Food] = parent.Stock[(int)Resource.Wood] = parent.Stock[(int)Resource.Stone] = 0;
            Check(sim.State.Nations.All(n => n.Computer) && region.Movement is null, "The opening needs independent AI governments.");
            return sim;
        }

        var game = Opening(true);
        var town = game.State.Settlements.Values.Single(t => t.Name == "Briar Crossing");
        int id = town.Id;
        int[] original = game.State.Citizens.Values.Where(c => game.HomeTown(c.Home) == id).Select(c => c.Id).ToArray();
        string? petition = null, offer = null;
        int split = 0, referendum = 0;
        var replay = Load(rules, game.Save());
        while (game.Day < 32)
        {
            int day = game.Day;
            while (game.Day == day) { game.Advance(); replay.Advance(); }
            string save = game.Save();
            Check(save == replay.Save(), $"Political reload mismatch on day {game.Day}.");
            replay = Load(rules, save);
            if (town.Movement is { Stage: MovementStage.Organising } m)
            {
                petition ??= save;
                referendum = m.ReviewDay;
            }
            if (town.Movement is { Stage: MovementStage.Recognised, Successor: int state } && split == 0)
            {
                split = game.Day;
                Check(split >= referendum && game.Population(state) == original.Length &&
                    original.All(i => game.State.Citizens[i].Nation == state) && game.State.Nations[state].Leader is not null &&
                    game.State.Buildings.Values.Any(b => b.Nation == state && b.Kind == BuildingKind.Farm && b.Complete),
                    "Recognition lost residents, government or a working field.");
            }
            if (game.State.DiplomaticOffers.Values.Any(o => o.Kind == TreatyKind.Reintegration && o.Status == OfferState.Pending))
                offer ??= save;
        }
        var agreement = game.State.Treaties.Values.SingleOrDefault(t => t.Kind == TreatyKind.Reintegration);
        Check(petition is not null && split > 0 && offer is not null && agreement is { Proposer: 3, Receiver: 0 } &&
            Ratified((agreement.ProposerYes, agreement.ProposerNo)) && Ratified((agreement.ReceiverYes, agreement.ReceiverNo)) &&
            game.State.Nations[3].AbsorbedBy == 0 && game.State.Nations[3].Leader is null &&
            town.Nation == 0 && town.Movement == null && town.FoodCharterDay == 1 &&
            original.All(i => game.State.Citizens.TryGetValue(i, out var c) && c.Health > 0 && c.Nation == 0) &&
            game.State.History.Count(h => h.Kind == HistoricalEventKind.Reintegration && h.Subject == 3) == 1,
            $"Missing AI vote, reunion or survivors. Split day {split}, treaty {agreement?.Since}, population {game.Population(3)}.");
        Console.WriteLine($"Briar Crossing · seed {game.State.Seed} · AI split day {split}, reunited day {agreement!.Since}, " +
            $"ballots {agreement.ProposerYes}/{agreement.ProposerNo} and {agreement.ReceiverYes}/{agreement.ReceiverNo} yes/no, " +
            $"{original.Length} original residents safe, 31 daily reloads.");

        var shortage = Opening(false);
        while (shortage.Day < 16) shortage.Advance();
        Check(shortage.State.Nations.Count == 3 && shortage.State.History.Any(h => h.Kind == HistoricalEventKind.Unrest &&
            h.Subject == id && h.Cause.StartsWith("Recognition deferred")) && original.All(i => shortage.State.Citizens.ContainsKey(i)),
            "A region with no farmland or stocks should stay supplied by the parent.");
        Console.WriteLine("Recognition deferred without a food supply.");

        // Branch before the vote. Lost mandates must not be inherited.
        var vacant = Load(rules, petition!);
        vacant.State.Settlements[id].Governor = null;
        vacant.ReviewRegionalMovements();
        Check(vacant.State.Settlements[id].Movement?.Stage == MovementStage.Withdrawn, "A vacant office preserved a live mandate.");
        var ceded = Load(rules, petition!);
        ceded.CedeSettlement(ceded.State.Settlements[id], 1);
        Check(ceded.State.Settlements[id].Movement is null && ceded.State.Settlements[id].Labour.Stage == LabourStage.Quiet,
            "The next government inherited a petition against its predecessor.");

        // Isolate the five-day decision window and vary only the support
        // of the district's electorate after a military takeover.
        var challenge = Load(rules, petition!);
        var province = challenge.State.Settlements[id];
        var capital = challenge.State.Settlements.Values.Single(t => t.Nation == 0 && t.Capital);
        var commander = challenge.State.Citizens.Values.First(c => c.Nation == 0 && c.Adult &&
            challenge.HomeTown(c.Home) == capital.Id && c.Id != challenge.State.Nations[0].Leader?.Citizen);
        capital.Challenge = new(commander.Id, commander.PersonalName, challenge.Day, challenge.Day, 4, 5, 0, 0);
        challenge.InstallTransition(capital, commander, Government.Directorate, "Military takeover");
        foreach (var district in new[] { capital, province })
        {
            foreach (var guard in challenge.State.Citizens.Values.Where(c => c.Nation == 0 && c.Adult && c.Id != commander.Id &&
                challenge.HomeTown(c.Home) == district.Id && c.Id != district.Governor?.Citizen).Take(3))
            {
                guard.Unit = UnitKind.Infantry;
                guard.Position = district.Center + Point.Polar(guard.Id, 5);
                guard.Happiness = district == capital ? 85 : 10;
            }
        }
        province.Loyalty = 30;
        Review(challenge, referendum);
        Check(province.Movement is { Stage: MovementStage.Contested } dispute && dispute.ReviewDay == referendum + 5 &&
            challenge.State.Nations.Count == 3, "The new leadership failed to oppose the vote or skipped the grace period.");
        var calm = Load(rules, challenge.Save());
        foreach (var i in original)
        {
            calm.State.Citizens[i].Happiness = 90;
            calm.State.Citizens[i].Hunger = 0;
        }
        for (int day = referendum + 1; day <= referendum + 5; day++)
        {
            Review(challenge, day);
            Review(calm, day);
            if (day < referendum + 5) Check(challenge.State.Nations.Count == 3, "The garrison seceded too early.");
        }
        Check(province.Movement?.Stage == MovementStage.Seceded && challenge.MayFight(0, 3) &&
            calm.State.Settlements[id].Movement?.Stage == MovementStage.Withdrawn && calm.State.Nations.Count == 3,
            "Military refusal did not separate a sustained rebellion from a withdrawn mandate.");
        Console.WriteLine("Military refusal, five-day grace period, local secession and civilian withdrawal passed.");

        // A third government has a live motion concerning the returning state.
        var branch = Load(rules, offer!);
        var pending = branch.State.DiplomaticOffers.Values.Single(o => o.Kind == TreatyKind.Reintegration && o.Status == OfferState.Pending);
        branch.State.Nations[1].SetTreasury(100);
        var league = branch.State.Organisations.Values.FirstOrDefault(b => !b.Dissolved && b.Members.Contains(1)) ??
            branch.FoundOrganisation(1, OrganisationKind.RegionalLeague) ?? throw new InvalidOperationException("Missing league.");
        var aid = branch.SubmitOrganisationMotion(1, league.Id, OrganisationProposal.Relief, 3) ??
            throw new InvalidOperationException("Unable to propose aid.");
        float budget = league.Budget;
        Check(branch.AnswerTreaty(pending.Awaiting, pending.Id, true) is null && aid.ResolvedDay == branch.Day && !aid.Passed &&
            league.Budget == budget && branch.SubmitOrganisationMotion(1, league.Id, OrganisationProposal.Admit, 3) is null &&
            Load(rules, branch.Save()).State.Organisations[league.Id].Motions[aid.Id].ResolvedDay == branch.Day,
            "Reunification left a vote open, reused funds or allowed an invitation to a retired state.");
        Console.WriteLine("Vacant mandate, cession and retirement of a third-party relief vote passed.");

        void Review(Simulation state, int day)
        {
            state.State.Tick = (long)((day - 1) * rules.TickRate * rules.SecondsPerDay);
            state.State.LastDay = day;
            state.ReviewRegionalMovements();
        }
    }
}
