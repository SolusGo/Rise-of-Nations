using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private string CoalitionName(int id) => Sim.KnowsNation(0, id) ? Sim.State.Nations[id].Name : "Unidentified country";

    private void DescribeCoalition(Control rows, War war)
    {
        if (war.Defenders.Count <= 1 && war.Withdrawals == null) return;
        NationText.Paragraph(rows, $"War #{war.Id} · Day {war.Since} onward · {CoalitionName(war.Declarer)} attacked {CoalitionName(war.Defender)}.", 14);
        foreach (int ally in war.Defenders.Where(id => id != war.Defender && Sim.KnowsNation(0, id)))
        {
            var row = Ui.Row(rows, 7);
            NationFlags.Add(row, new Vector2(32, 21), _view.Nations.Flag(ally));
            string duty = Sim.ProtectionOf(war.Defender)?.Proposer == ally ? "Protector" : "Defensive ally";
            var caption = Ui.Text(row, $"{duty} · {CoalitionName(ally)}", 14, Ui.Gold);
            caption.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            caption.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            if (ally != 0) MenuButton(row, "Embassy", () => ShowEmbassy(ally));
        }
        if (Sim.InterventionBrief(0, war) is { } advice)
            NationText.Paragraph(rows, advice, 14, Ui.Muted);
        if (war.Withdrawals != null)
            foreach (var (ally, day) in war.Withdrawals.Where(pair => Sim.KnowsNation(0, pair.Key)))
                NationText.Paragraph(rows, $"{CoalitionName(ally)} left on day {day} under a separate truce.", 14, Ui.Muted);
    }

    private string WithdrawalTerms(War war, int other)
    {
        string ally = CoalitionName(war.Declarer == 0 ? other : 0);
        return $"{ally} will leave the war. Any active defensive alliance with {CoalitionName(war.Defender)} will end. " +
            $"This harms trust. {CoalitionName(war.Declarer)} and {CoalitionName(war.Defender)} will keep fighting. No territory changes hands.";
    }

    private void ShowWithdrawal(int other, War war)
    {
        var body = CampaignPanel("Negotiate a separate truce", 368, 219);
        var row = Ui.Row(body, 10);
        NationFlags.Add(row, new Vector2(44, 29), _view.Nations.Flag(other));
        Ui.Text(row, $"War #{war.Id}   ·   {CoalitionName(other)}", 17, Ui.Gold, true);
        NationText.Paragraph(body, WithdrawalTerms(war, other), 15);
        var duration = OptionNumber(body, "Truce duration in days", 120, 16);
        var gold = OptionNumber(body, "Our payment at signing", 30, 1);
        gold.MinValue = 0;
        gold.Value = 0;
        NationText.Paragraph(body, "The other government must agree. Both sides can revise the terms before signing.", 14, Ui.Muted);
        body.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        var buttons = Ui.Row(body, 6);
        MenuButton(buttons, "Cancel", () => ShowEmbassy(other));
        MenuButton(buttons, "Send truce offer", () =>
        {
            var (_, problem) = Sim.OfferWithdrawal(0, other, war.Id, (int)duration.Value, (float)gold.Value);
            ShowEmbassy(other, problem ?? "Separate truce proposed. Fighting continues until both sides agree.");
        }, true);
    }

    private void ConfirmRelief(War war, Settlement town)
    {
        var body = CampaignPanel($"Defend {town.Name}", 365, 213);
        NationText.Paragraph(body, $"Join {CoalitionName(war.Defender)} in war #{war.Id} against {CoalitionName(war.Declarer)}. " +
            "Trade and other agreements with the attacker will end. Your army remains under your command.", 15);
        NationText.Paragraph(body, "The original governments can end the war. A separate truce can cost you the alliance.", 14, Ui.Gold);
        body.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        var row = Ui.Row(body, 6);
        MenuButton(row, "Cancel", () => ShowEmbassy(war.Defender));
        MenuButton(row, "Join defensive war", () =>
        {
            string? issue = Sim.JoinRelief(0, war.Id, town.Id);
            if (issue != null) ShowEmbassy(war.Defender, issue);
            else ShowEmbassy(war.Declarer, $"You joined the defence of {town.Name}. Select your troops and issue orders.");
        }, true);
    }

    private void StageAlliedRelief()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(Diplomacy: true));
        foreach (var nation in game.State.Nations) nation.Computer = false;
        if (game.DeclareWar(1, 2, "Coastal dispute") != null) throw new InvalidOperationException("No coastal dispute.");
        var alliance = game.ProposeTreaty(0, 2, TreatyKind.DefensiveAlliance, 24).Offer!;
        if (game.AnswerTreaty(2, alliance.Id, true) != null) throw new InvalidOperationException("No defensive pact.");
        var town = game.State.Settlements.Values.Single(t => t.Nation == 2);
        town.OccupyingNation = 1;
        town.OccupationDays = 3;
        foreach (var p in game.State.Citizens.Values.Where(p => p.Nation == 1).Take(3))
        {
            p.Unit = UnitKind.Infantry;
            p.Position = town.Center + Point.Polar(p.Id * 1.7f, 5);
        }
        Mount(game, true);
        SetSpeed(0);
        string before = game.Save();
        ShowEmbassy(2);
        Press(_overlay!, $"Relieve {town.Name}");
        Press(_overlay!, "Cancel");
        if (before != game.Save()) throw new InvalidOperationException("Cancellation changed the campaign.");
        Press(_overlay!, $"Relieve {town.Name}");
        Press(_overlay!, "Join defensive war");
        if (!game.MayFight(0, 1) || game.MayFight(0, 2) || game.State.Wars.Count != 1)
            throw new InvalidOperationException("The wrong parties joined.");
        Mount(Simulation.Load(_rules, before), true);
        SetSpeed(0);
        ShowEmbassy(2);
        Press(_overlay!, $"Relieve {town.Name}");
        GD.Print("Verified the occupied ally, cancellation and joining an existing defensive war.");
    }

    private void StageCoalitionCheck()
    {
        var sim = Simulation.New(_rules, 42, world: new WorldSettings(Nations: 4, Reconnaissance: true, Diplomacy: true));
        foreach (var country in sim.State.Nations) country.Computer = false;
        sim.State.Nations[1].Intel.Nations.UnionWith([0, 2, 3]);
        sim.State.Nations[2].Intel.Nations.Add(1);
        foreach (int id in new[] { 0, 3 })
        {
            sim.State.Nations[id].Intel.Nations.Add(1);
            var pact = sim.ProposeTreaty(1, id, TreatyKind.DefensiveAlliance, 24).Offer!;
            if (sim.AnswerTreaty(id, pact.Id, true) != null) throw new InvalidOperationException("No alliance.");
        }
        if (sim.DeclareWar(2, 1, "Disputed frontier") != null) throw new InvalidOperationException("No war.");
        Mount(sim, true);
        SetSpeed(0);
        var before = sim.Save();
        var war = sim.State.Wars.Values.Single();
        if (sim.InterventionBrief(0, war)?.Contains("runs to day") != true)
            throw new InvalidOperationException("Missing defence term.");
        ShowOverview();
        Press(_overlay!, "War details");
        Press(_overlay!, "Separate truce");
        Press(_overlay!, "Cancel");
        if (before != sim.Save()) throw new InvalidOperationException("Viewing a war changed it.");
        Press(_overlay!, "Separate truce");
        Press(_overlay!, "Send truce offer");
        var offer = sim.State.DiplomaticOffers.Values.Single(t => t.WithdrawalWar != 0);
        var revised = sim.CounterTreaty(2, offer.Id, 22, 4).Offer!;
        ShowEmbassy(2);
        Press(_overlay!, "Accept");
        if (revised.Status != OfferState.Accepted || sim.MayFight(0, 2) || !sim.MayFight(1, 2) || !sim.MayFight(3, 2))
            throw new InvalidOperationException("Wrong parties made peace.");
        Mount(Simulation.Load(_rules, before), true);
        SetSpeed(0);
        ShowEmbassy(2);
        GD.Print("Verified defensive call, embassy, cancellation, withdrawal counter and separate truce.");
    }
}
