using Sovereign.Core;

internal static class GovernmentChecks
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public static void Run(Balance rules)
    {
        var catalog = rules.Nations;
        var seedProfile = catalog.Defaults[0] with { Traits = [] };
        Check(catalog.Governments.Count == 144 && catalog.Traits.Count == 584, "Incomplete government roster.");
        Check((int)Government.ImperialBureaucracy == 35 && (int)NationTrait.ImperialWorks == 79,
            "Legacy enum IDs were renumbered.");
        Check(catalog.Governments.Values.Select(g => g.Name).Distinct().Count() == 144 &&
            catalog.Traits.Values.Select(t => t.Name).Distinct().Count() == 584, "Duplicate display names.");
        Check(catalog.Traits.Values.Select(t => t.Description).Distinct().Count() == catalog.Traits.Count,
            "Each trait should have its own description.");
        var combinations = new List<NationProfile>();
        var mechanics = new HashSet<string>();
        int tested = 0, pairs = 0;
        foreach (var (government, rule) in catalog.Governments)
        {
            var bare = (seedProfile with { Name = rule.Name, Government = government }).Clean(catalog);
            var signatures = rule.Traits.Where(t => catalog.Traits[t].ExclusiveTo == government).ToArray();
            Check(signatures.Length == 4 && rule.Traits.Length >= 6, $"{government} must have four signatures and shared choices.");
            combinations.Add(bare with { Traits = signatures.TakeLast(2).ToArray() });
            foreach (var trait in signatures)
            {
                var entry = catalog.Traits[trait];
                bool Benefit(KeyValuePair<NationEffect, float> e) =>
                    e.Key is NationEffect.Upkeep or NationEffect.TaxDiscontent ? e.Value < 0 : e.Value > 0;
                Check(entry.Effects.Count >= 3 && entry.Effects.Count(Benefit) >= 2 && entry.Effects.Any(e => !Benefit(e)) &&
                    !string.IsNullOrWhiteSpace(entry.Description), $"{trait} needs a documented trade-off.");
                Check(mechanics.Add(string.Join('/', entry.Effects.OrderBy(e => e.Key))), $"{trait} duplicates another signature.");
                var other = bare with { Government = government == Government.Charter ? Government.Monarchy : Government.Charter,
                    Traits = [trait] };
                bool refused = false;
                try { other.Clean(catalog); }
                catch (InvalidDataException) { refused = true; }
                Check(refused, $"Unrelated government accepted {trait}.");
            }

            for (int a = 0; a < rule.Traits.Length; a++)
            for (int b = a + 1; b < rule.Traits.Length; b++)
            {
                var profile = (bare with { Traits = [rule.Traits[a], rule.Traits[b]] }).Clean(catalog);
                var policy = new NationPolicy(catalog, profile);
                bool paired = profile.Traits.All(signatures.Contains);
                Check(policy.SignaturePair == paired, $"Wrong signature state for {government}.");
                foreach (var effect in Enum.GetValues<NationEffect>())
                {
                    float expected = rule.Effects.GetValueOrDefault(effect) +
                        profile.Traits.Sum(t => catalog.Traits[t].Effects.GetValueOrDefault(effect)) +
                        (paired ? rule.PairBonus.GetValueOrDefault(effect) : 0);
                    Check(MathF.Abs(expected - policy.Adjustment(effect)) < .0001f, $"Incorrect {effect} for {government}.");
                    if (effect != NationEffect.Happiness)
                        Check(expected is >= -.7f and <= 1, $"{government} hits the factor clamp for {effect}.");
                }
                tested++;
                if (paired) pairs++;
            }
        }
        Check(pairs == 864 && mechanics.Count == 576, "Every signature and signature pair must be tested.");
        var seen = new HashSet<Government>();
        for (int seed = 0; seed < catalog.Governments.Count; seed++)
        {
            var entries = catalog.CampaignProfiles(20, seed, foundings: false);
            var repeat = catalog.CampaignProfiles(20, seed, foundings: false);
            Check(entries.Select(n => n.Government).Distinct().Count() == entries.Length,
                "Generated governments should differ across the roster.");
            for (int i = 0; i < entries.Length; i++)
            {
                var n = entries[i].Clean(catalog);
                seen.Add(n.Government);
                Check(n.Traits.Any(t => catalog.Traits[t].ExclusiveTo == n.Government) &&
                    n.Government == repeat[i].Government && n.Traits.SequenceEqual(repeat[i].Traits),
                    "A generated nation must have a repeatable signature.");
            }
        }
        Check(seen.Count == catalog.Governments.Count, "Generated roster skipped governments.");
        var inherited = (seedProfile with { Government = Government.Commonwealth, Traits = [NationTrait.RoyalEstates] }).Restore(catalog);
        Check(inherited.Clean(catalog).Traits.Single() == NationTrait.RoyalEstates, "Legacy political transfer lost its inherited trait.");
        var legacy = Simulation.New(rules, 42, [inherited, catalog.Defaults[1], catalog.Defaults[2]]);
        Check(Simulation.Load(rules, legacy.Save()).Save() == legacy.Save(), "Legacy transferred traits failed reload.");
        ExerciseSpecialties(catalog);
        ExerciseLeadership(rules);
        ExerciseConstruction(rules);
        foreach (var group in combinations.Chunk(WorldSettings.Standard.Nations))
            Succession(rules, group);
        Console.WriteLine($"Verified {combinations.Count} governments, {mechanics.Count} unique signatures, {tested} combinations, " +
            $"{pairs} signature pairs, seeded generation, legacy profiles and saved succession.");
    }

    private static void ExerciseSpecialties(NationCatalog catalog)
    {
        NationPolicy Policy(Government id, params NationTrait[] traits) =>
            new(catalog, (catalog.Defaults[0] with { Government = id, Traits = traits }).Clean(catalog));
        var fields = Policy(Government.Restaurant, NationTrait.BatchCooking, NationTrait.SignatureMenu);
        Check(fields.YieldFactor(Resource.Food, true) > fields.YieldFactor(Resource.Food),
            "Field bonuses should not multiply wild foraging.");
        var works = Policy(Government.ArchitectsGuild, NationTrait.ModelDistricts, NationTrait.PatternBooks);
        Check(works.BuildingFactor(BuildingKind.House, false) > works.BuildingFactor(BuildingKind.Warehouse, false),
            "Housebuilding specialty should apply only to housing.");
        var bow = Policy(Government.ArcherBrotherhood, NationTrait.LongDraw, NationTrait.VolleyPractice);
        Check(bow.StrikeFactor(UnitKind.Archer, false) > bow.StrikeFactor(UnitKind.Infantry, false),
            "Archery must not increase infantry damage.");
        var guild = Policy(Government.SiegeGuild, NationTrait.Counterweight);
        Check(guild.StrikeFactor(UnitKind.Infantry, true) > guild.StrikeFactor(UnitKind.Infantry, false),
            "Siege damage must be specific to structures.");
    }

    private static Simulation WithGovernment(Balance rules, Government government, params NationTrait[] traits)
    {
        var profiles = rules.Nations.CampaignProfiles(3, 42);
        profiles[0] = profiles[0] with { Government = government, Traits = traits };
        return Simulation.New(rules, 42, profiles);
    }

    private static void ExerciseLeadership(Balance rules)
    {
        foreach (var (government, job) in new[] { (Government.MedicalCollege, BuildingKind.University),
            (Government.OrchardLeague, BuildingKind.Farm), (Government.SiegeGuild, BuildingKind.Toolworks) })
        {
            var game = WithGovernment(rules, government, rules.Nations.Governments[government].Traits[2],
                rules.Nations.Governments[government].Traits[3]);
            var nation = game.State.Nations[0];
            var adults = game.State.Citizens.Values.Where(c => c.Nation == 0 && c.Adult).ToArray();
            Check(Simulation.CurrentElection(nation)?.Turnout == adults.Length,
                $"{government} needs a founding vote when it has no specialists.");
            var member = adults.First(c => c.Id != nation.Leader!.Citizen);
            var site = new Building { Id = game.State.NextId++, Nation = 0, Kind = job, Progress = 1, Health = 100,
                Position = nation.Capital + new Point(12, 1) };
            game.State.Buildings.Add(site.Id, site);
            member.Workplace = site.Id;
            member.Activity = Activity.Working;
            var poll = game.PreviewCouncil(0, CivicPolicy.Education);
            Check(poll.Yes + poll.No == 1, $"{government} council should use its professional electorate.");
            nation.Leader = nation.Leader! with { NextDay = game.Day };
            game.ReviewLeadership();
            Check(Simulation.CurrentElection(nation) is { Turnout: 1 } result && result.Winner == member.Id,
                $"{government} did not elect its sole eligible specialist.");
            if (government == Government.MedicalCollege)
            {
                string key = rules.Technologies.First(p => p.Value.Requires.Length == 0).Key;
                nation.Research.Funded.Add(key);
                Check(MathF.Abs(game.ResearchRate(0, key) - 1.30f) < .0001f,
                    "Clinical Trials and the Medical College pair should provide 30% extra research per scholar.");
            }
        }
        var contest = WithGovernment(rules, Government.ArcherBrotherhood);
        var guild = contest.State.Nations[0];
        var challenger = contest.State.Citizens.Values.Last(c => c.Nation == 0 && c.Id != guild.Leader!.Citizen);
        challenger.Experience = 50;
        guild.Leader = guild.Leader! with { NextDay = contest.Day };
        contest.ReviewLeadership();
        Check(guild.Leader.Citizen == challenger.Id, "The most experienced challenger should be champion.");
    }

    private static void ExerciseConstruction(Balance rules)
    {
        float Progress(params NationTrait[] traits)
        {
            var sim = WithGovernment(rules, Government.BakersGuild, traits);
            var project = sim.State.Nations[0].Capital + new Point(12, 1);
            Check(sim.Place(0, BuildingKind.Farm, project, out _), "Cannot start specialty farm test.");
            var farm = sim.State.Buildings.Values.Last();
            var crew = sim.State.Citizens.Values.Where(c => sim.CanOrder(c, 0))
                .Take(rules.Buildings[BuildingKind.Farm].Builders).Select(c => c.Id).ToArray();
            Check(sim.OrderConstruction(0, crew, farm.Id) == crew.Length, "Farm crew failed to start.");
            for (int i = 0; i < rules.TickRate * 12; i++) sim.Advance();
            return farm.Progress;
        }
        float standard = Progress();
        float specialist = Progress(NationTrait.DawnOvens);
        Check(standard > 0 && specialist < 1 && MathF.Abs(specialist / standard - 1.16f) < .001f,
            "Dawn Ovens should accelerate farm construction by 16% in a live campaign.");
    }

    private static void Succession(Balance rules, NationProfile[] group)
    {
        var campaign = Simulation.New(rules, 42, group);
        var offices = campaign.State.Nations.Select(nation => nation.Leader!).ToArray();
        foreach (var nation in campaign.State.Nations)
        {
            var profile = group[nation.Id];
            var office = offices[nation.Id];
            int term = rules.Nations.Governments[profile.Government].TermDays;
            Check(nation.Profile!.Government == profile.Government && nation.Profile.Traits.SequenceEqual(profile.Traits) &&
                office.NextDay == (term == 0 ? 0 : 1 + term) && campaign.State.Citizens[office.Citizen].Adult &&
                !string.IsNullOrWhiteSpace(office.Name), $"{profile.Government} needs a named adult leader with the configured term.");
            if (term == 0) campaign.State.Citizens[office.Citizen].Health = 0;
        }
        campaign.State.Tick = (long)((Math.Max(1, offices.Max(office => office.NextDay)) - 1) * rules.TickRate * rules.SecondsPerDay);
        string before = campaign.Save();
        var reloaded = Simulation.Load(rules, before);
        Check(reloaded.Save() == before, "Government profiles and offices must survive a save round-trip.");
        campaign.ReviewLeadership();
        reloaded.ReviewLeadership();
        foreach (var nation in campaign.State.Nations)
        {
            Check(nation.Leader is { Sequence: 2 } office && office.Citizen != offices[nation.Id].Citizen &&
                (office.NextDay == 0 || office.NextDay > campaign.Day), $"{nation.Profile!.Government} succession failed.");
        }
        Check(campaign.Save() == reloaded.Save(), "Election or succession diverged on reload.");
    }
}
