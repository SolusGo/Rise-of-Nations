namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifyDiplomaticMemory(Balance rules)
    {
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
}
