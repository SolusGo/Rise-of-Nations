namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifyDiplomaticMemory(Balance rules)
    {
        VerifyPartnerships(rules);
        VerifyNegotiations(rules);
        var game = New(rules, 42, world: new WorldSettings(Diplomacy: true));
        game.State.Relations["2/1"] = new Relation { Trust = 30 };
        if (!game.SendAid(0, 1, 9) || game.Attitude(1, 0).Trust != 6 || game.Attitude(0, 1).Memory is not null)
            throw new InvalidOperationException("Aid must change the recipient's view first.");
        var offer = game.ProposeTreaty(0, 1, TreatyKind.NonAggression, 24).Offer!;
        if (game.AnswerTreaty(1, offer.Id, true) is not null || game.DeclareWar(0, 1, "Dispute") is null ||
            game.Attitude(1, 0).Memory!.LastBreachDay > 0)
            throw new InvalidOperationException("An illegal war request cannot create a betrayal.");
        var rival = game.Attitude(1, 0);
        if (game.DeclareWar(0, 1, "Dispute", true) is not null || rival.Memory!.LastBreachDay != game.Day ||
            rival.Grievance != 38 || rival.Fear <= 0 || rival.Memory.Changes.Last().Trust != -38)
            throw new InvalidOperationException("The defender lost the memory of a pact breach.");
        var peace = game.ProposeTreaty(0, 1, TreatyKind.WhitePeace).Offer!;
        if (game.AnswerTreaty(1, peace.Id, true) is not null) throw new InvalidOperationException("Test peace failed.");
        var copy = CampaignSnapshot.Capture(game.State);
        if (ReferenceEquals(rival.Memory.Changes, copy.Relations["1/0"].Memory!.Changes))
            throw new InvalidOperationException("A new incident could change a detached autosave.");
        var restored = Load(rules, game.Save());
        var before = rival.Grievance;
        float initialTrust = game.Attitude(0, 1).Trust;
        foreach (var sim in new[] { game, restored })
        {
            sim.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * CampaignDate.DaysPerYear);
            sim.ReviewDiplomaticMemory();
            if (sim.Attitude(1, 0).Grievance != before || sim.Attitude(2, 1).Trust != 30 ||
                sim.Attitude(2, 1).Memory is not null || sim.Attitude(0, 1).Trust != initialTrust - 1)
                throw new InvalidOperationException("Quiet years should cool ordinary ties and preserve a serious breach or an undated legacy relation.");
            sim.State.Tick *= 3;
            sim.ReviewDiplomaticMemory();
            sim.ReviewDiplomaticMemory();
            if (sim.Attitude(1, 0).Grievance != before - 1)
                throw new InvalidOperationException("Cooling must resume exactly once after three peaceful years.");
            for (int i = 0; i < 22; i++)
            {
                sim.State.Tick += (long)(rules.TickRate * rules.SecondsPerDay);
                sim.ChangeRelation(1, 0, 8, 0, "Cooperation");
            }
            var memory = sim.Attitude(1, 0).Memory!;
            if (memory.Changes.Count != 12 || memory.Changes.Last().Trust > 8 ||
                memory.Changes.Last().Trust <= 0 || memory.LastBreachDay != 1)
                throw new InvalidOperationException("A clamped or bounded history lost the breach date.");
        }
        if (game.Save() != restored.Save()) throw new InvalidOperationException("Diplomatic memories changed on reload.");
    }

    private static void VerifyPartnerships(Balance rules)
    {
        var sim = New(rules, 42, world: new WorldSettings(Nations: 4, Diplomacy: true,
            Reconnaissance: true, LocalStores: true), allComputer: true);
        var nation = sim.State.Nations[0];
        nation.Intel.Nations.Clear();
        nation.Intel.Nations.UnionWith([1, 2]);
        nation.Intel.Structures.Clear();
        nation.SetTreasury(200);
        nation.Strategy = new StrategicPlan(StrategicGoal.AllianceBuilding, 1, 9, .6f, 1, "", "", 5, 20);
        sim.ChangeRelation(0, 1, 65, 0);
        sim.ChangeRelation(0, 2, 55, 0);
        sim.ChangeRelation(0, 3, 100, 0);
        var offer = sim.ProposeTreaty(0, 1, TreatyKind.DefensiveAlliance).Offer!;
        sim.AnswerTreaty(1, offer.Id, false);
        var replay = Load(rules, sim.Save());
        var populated = new HashSet<int> { 3, 1, 0, 2 };
        foreach (var game in new[] { sim, replay })
        {
            game.SeekPartnership(game.State.Nations[0], populated);
            var backup = game.State.DiplomaticOffers.Values.Single(o => o.Status == OfferState.Pending);
            if (backup.Receiver != 2 || backup.Kind != TreatyKind.DefensiveAlliance || backup.Aim != PartnershipAim.MutualDefence)
                throw new InvalidOperationException("Skip a recent refusal and an unknown rival before approaching the next partner.");
        }
        if (sim.Save() != replay.Save()) throw new InvalidOperationException("Partner choice changed after a save.");
        var resumed = Load(rules, sim.Save());
        if (resumed.State.DiplomaticOffers.Values.Last().Aim != PartnershipAim.MutualDefence)
            throw new InvalidOperationException("The diplomatic purpose did not survive a reload.");

        sim.WithdrawOffer(0, sim.State.DiplomaticOffers.Values.Last().Id);
        nation.Strategy = nation.Strategy with { Goal = StrategicGoal.Trade };
        sim.ChangeRelation(0, 1, 0, 18, "Disputed border");
        sim.SeekPartnership(nation, populated);
        var trade = sim.State.DiplomaticOffers.Values.Last();
        if (trade.Receiver != 2 || trade.Kind != TreatyKind.FreightAccess ||
            sim.AnswerTreaty(2, trade.Id, true) is not null || !sim.CommercialPassage(2, 0) || sim.CommercialPassage(0, 2))
            throw new InvalidOperationException("An import corridor must run from the trusted seller to the buyer.");
        nation.Strategy = nation.Strategy with { Goal = StrategicGoal.Research };
        string subject = rules.Technologies.Keys.First();
        nation.Research.Queue.Clear();
        nation.Research.Queue.Add(subject);
        nation.Research.Funded.Add(subject);
        sim.SeekPartnership(nation, populated);
        var study = sim.State.DiplomaticOffers.Values.Last();
        if (study.Receiver != 2 || study.Kind != TreatyKind.ResearchPact || study.Aim != PartnershipAim.Research)
            throw new InvalidOperationException("Funded work should allow a research partnership.");
        int count = sim.State.DiplomaticOffers.Count;
        sim.SeekPartnership(nation, populated);
        if (sim.State.DiplomaticOffers.Count != count)
            throw new InvalidOperationException("Do not send additional offers to a nation already considering one.");
    }
}
