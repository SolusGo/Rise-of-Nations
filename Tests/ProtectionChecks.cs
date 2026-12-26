namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyProtection(Balance rules)
    {
        static void Check(bool valid, string message)
        {
            if (!valid) throw new InvalidOperationException(message);
        }
        Simulation Setup()
        {
            var game = New(rules, 42, world: new WorldSettings(Diplomacy: true, Nations: 4));
            foreach (var country in game.State.Nations) country.Computer = false;
            return game;
        }
        Treaty Sign(Simulation game, TreatyKind kind, int a = 0, int b = 1, float gold = 0)
        {
            var (proposal, error) = game.ProposeTreaty(a, b, kind, 24, gold);
            Check(proposal is not null, error ?? "Missing proposal");
            string? result = game.AnswerTreaty(b, proposal!.Id, true);
            Check(result is null, result ?? "Signature failed");
            return game.State.Treaties[proposal.Id];
        }
        static void Tomorrow(Simulation game)
        {
            game.State.Tick += (long)(game.Rules.TickRate * game.Rules.SecondsPerDay);
            game.ReviewTreaties();
        }

        var world = Setup();
        var pending = world.ProposeTreaty(2, 1, TreatyKind.DefensiveAlliance).Offer!;
        var request = world.RequestProtection(1, 0, TreatyKind.Vassalage, 24, 3).Offer!;
        Check(request.SentBy == 1 && request.Awaiting == 0 && !world.WithdrawOffer(0, request.Id) &&
            world.AnswerTreaty(1, request.Id, true) is not null, "An applicant cannot sign for the guarantor.");
        var counter = world.CounterTreaty(0, request.Id, 20, 2).Offer!;
        Check(counter.Awaiting == 1 && counter.SentBy == 0 && world.AnswerTreaty(1, counter.Id, true) is null &&
            world.AnswerTreaty(1, counter.Id, true) is not null, "Reversed roles or repeated signature.");
        var treaty = world.State.Treaties[counter.Id];
        Check(world.AnswerTreaty(1, pending.Id, true) is not null && !world.RevokeTreaty(1, treaty.Id) &&
            world.DeclareWar(1, 2, "Independent campaign") is not null &&
            world.DeclareWar(0, 1, "Invade client", true) is not null, "Subject bypassed its obligations.");
        foreach (var pair in new[] { (0, 1), (1, 0), (2, 1), (1, 2) })
            Check(world.ProposeTreaty(pair.Item1, pair.Item2, TreatyKind.Protectorate).Offer is null,
                "Duplicate, cycle, competing protector or chain accepted.");
        Check(world.ProposeTreaty(2, 1, TreatyKind.MilitaryAccess).Offer is null &&
            world.ProposeTreaty(1, 2, TreatyKind.Federation, 24).Offer is null, "Forbidden foreign policy.");
        var payer = world.State.Nations[1];
        var patron = world.State.Nations[0];
        payer.Spend(Resource.Gold, payer.Amount(Resource.Gold) - 1);
        float gold = patron.Amount(Resource.Gold);
        world.ReviewTreaties();
        world.ReviewTreaties();
        Check(payer.Amount(Resource.Gold) == 0 && patron.Amount(Resource.Gold) == gold + 1 &&
            treaty.Arrears == 1, "Unfunded or duplicate tribute.");
        payer.Store(Resource.Gold, 4, float.PositiveInfinity);
        payer.Leader = null;
        world.ReviewLeadership();
        Tomorrow(world);
        Check(payer.Amount(Resource.Gold) == 1 && patron.Amount(Resource.Gold) == gold + 4 &&
            treaty.Arrears == 0 && treaty.Discontent > 0, "Succession, discontent or arrears failed.");
        Check(world.RequestIndependence(1, treaty.Id) && !world.RequestIndependence(1, treaty.Id),
            "Independence requires a single notice period.");
        string saved = world.Save();
        var repeat = Load(rules, saved);
        for (int i = 0; i < 4; i++) { Tomorrow(world); Tomorrow(repeat); }
        Check(world.ProtectionOf(1) is null && world.Save() == repeat.Save() && world.DeclareWar(1, 2, "Independent") is null,
            "Unopposed independence must take effect across reload.");

        var compromise = Load(rules, saved);
        Check(compromise.GrantAutonomy(0, treaty.Id) && compromise.WithdrawIndependence(1, treaty.Id) &&
            compromise.ProtectionOf(1) is { Kind: TreatyKind.Protectorate, Tribute: 0, Arrears: 0 } &&
            compromise.ProposeTreaty(2, 1, TreatyKind.MilitaryAccess).Offer is not null &&
            compromise.ContestIndependence(0, treaty.Id) is not null, "Peaceful compromise failed.");
        Tomorrow(compromise);
        Check(compromise.State.Nations[1].Amount(Resource.Gold) == 1, "Tribute continued after autonomy.");
        Check(compromise.DeclareWar(2, 1, "Attack") is null && compromise.MayFight(2, 0) &&
            compromise.State.Wars.Values.Single().Defenders.SetEquals([0, 1]), "The protector failed to defend its client.");

        var contest = Load(rules, saved);
        Check(contest.ContestIndependence(2, treaty.Id) is not null && contest.ContestIndependence(0, treaty.Id) is null &&
            contest.ContestIndependence(0, treaty.Id) is not null && contest.State.Wars.Count == 1 &&
            contest.ProtectionOf(1) is null && contest.MayFight(0, 1), "Contested independence must use one real declaration.");
        var settlement = contest.ProposeTreaty(0, 1, TreatyKind.Vassalage, 24, 1).Offer!;
        var peace = Load(rules, contest.Save());
        Check(settlement.SettlesWar > 0 && peace.AnswerTreaty(1, settlement.Id, true) is null &&
            !peace.MayFight(0, 1) && peace.ProtectionOf(1)?.Id == settlement.Id, "Negotiated vassal peace failed.");
        Sign(contest, TreatyKind.WhitePeace);
        Check(contest.AnswerTreaty(1, settlement.Id, true) is not null && contest.ProtectionOf(1) is null,
            "Old war terms were reused after peace.");

        var breach = Setup();
        Sign(breach, TreatyKind.NonAggression, 0, 2);
        Sign(breach, TreatyKind.Protectorate);
        Check(breach.DeclareWar(2, 1, "Test conflicting pact") is null && !breach.MayFight(2, 0) &&
            breach.ProtectionOf(1) is null && breach.Attitude(1, 0).Grievance > 0,
            "A failed guarantee must release the subject and damage trust.");

        var hardship = Setup();
        var claim = Sign(hardship, TreatyKind.Vassalage, gold: 30);
        hardship.State.Nations[1].Computer = true;
        for (int i = 0; i < 16 && claim.IndependenceDay == 0; i++) Tomorrow(hardship);
        Check(claim.IndependenceDay > hardship.Day && claim.Discontent >= 60, "The AI ignored unaffordable rule.");
        hardship.State.Nations[0].Computer = true;
        Tomorrow(hardship);
        Check(hardship.ProtectionOf(1) is null or { Kind: TreatyKind.Protectorate },
            "The AI ignored a petition or imposed an automatic war.");
        var initiative = Setup();
        Sign(initiative, TreatyKind.NonAggression);
        initiative.State.Tick += (long)(14 * rules.SecondsPerDay * rules.TickRate);
        var guarantor = initiative.State.Nations[0];
        guarantor.Computer = initiative.State.Nations[1].Computer = true;
        guarantor.Strategy = new(StrategicGoal.Deterrence, 1, 20, 1, 1, "Defence", "Security", 4, 25);
        initiative.Attitude(0, 1).Trust = initiative.Attitude(1, 0).Trust = 75;
        for (int i = 0; i < 8; i++)
            initiative.AddCitizen(0, guarantor.Capital, 22).Unit = UnitKind.Infantry;
        initiative.SeekPartnership(guarantor, [0, 1]);
        Check(initiative.State.DiplomaticOffers.Values.Any(o => o.Kind == TreatyKind.Protectorate &&
            o.Status == OfferState.Pending && o.Aim == PartnershipAim.Guarantee), "Established partners did not consider defence.");
        initiative.ReviewTreaties();
        Check(initiative.ProtectionOf(1)?.Proposer == 0, "The AI ignored a credible guarantee.");
        Console.WriteLine("Protection, tribute, competing obligations, succession, independent government, dispute and peace reload passed.");
    }
}
