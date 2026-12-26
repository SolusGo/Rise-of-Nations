using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // Only used by smoke tests and the explicit campaign screen capture.
    private void StageProtectionCheck(int partner, bool request)
    {
        ShowEmbassy(partner);
        Press(_overlay!, "Offer agreement");
        var kinds = _overlay!.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>().Single();
        ChooseOption(kinds, kinds.GetItemIndex((int)TreatyKind.Vassalage));
        var ask = _overlay!.FindChildren("*", "CheckButton", true, false).OfType<CheckButton>().Single();
        ask.ButtonPressed = request;
        Press(_overlay!, "Send offer");
        var bid = Sim.State.DiplomaticOffers.Values.Single(o => o.Status == OfferState.Pending &&
            o.Kind == TreatyKind.Vassalage && o.Awaiting == partner);
        int subject = request ? 0 : partner;
        if (Sim.AnswerTreaty(partner, bid.Id, true) is not null || Sim.ProtectionOf(subject)?.Id != bid.Id)
            throw new InvalidOperationException("Protection offer reversed the parties.");
        ShowEmbassy(partner);
        if (request)
        {
            Press(_overlay!, "Seek independence");
            Press(_overlay!, "Submit petition");
        }
        else
        {
            Sim.RequestIndependence(partner, bid.Id);
            ShowEmbassy(partner);
        }
        if (Sim.ProtectionOf(subject)!.IndependenceDay <= Sim.Day)
            throw new InvalidOperationException("The independence petition was not delivered.");
    }

    private string ProtectionTerms(int patron, int subject, TreatyKind kind, float tribute)
    {
        string country = Sim.State.Nations[subject].Name;
        string terms = $"{Sim.State.Nations[patron].Name} defends {country}. {country} cannot declare war or make military alliances.";
        return terms + (kind == TreatyKind.Vassalage
            ? $" {country} pays {tribute:0.##} gold daily and cannot grant outsiders military access."
            : " No tribute is due. Military access stays under local control.");
    }

    private void ProtectionActions(Node records, int nation, Treaty treaty)
    {
        NationText.Paragraph(records, ProtectionTerms(treaty.Proposer, treaty.Receiver, treaty.Kind, treaty.Tribute), 13);
        Ui.Text(records, $"Discontent {treaty.Discontent:0}/100 · Tribute overdue {treaty.Arrears:0.##} gold", 14,
            treaty.Discontent >= 60 ? Ui.Red : Ui.Gold);
        bool seeking = treaty.IndependenceDay > 0;
        if (seeking)
            NationText.Paragraph(records, $"Independence takes effect on {new CampaignDate(treaty.IndependenceDay)} unless the petition is withdrawn or contested by force.", 13, Ui.Gold);
        var actions = Ui.Row(records, 5);
        void Act(bool done) => ShowEmbassy(nation, done ? null : "The terms changed. Review the agreement.");
        if (treaty.Receiver == 0)
        {
            if (seeking)
                MenuButton(actions, "Withdraw petition", () => Act(Sim.WithdrawIndependence(0, treaty.Id)));
            else MenuButton(actions, "Seek independence", () =>
            {
                var body = CampaignPanel("Petition for independence", 322, 144);
                NationText.Paragraph(body, "Release takes effect in four days or when the agreement expires, whichever comes first. The protector can grant independence immediately or declare war to contest it.");
                MenuButton(body, "Submit petition", () => Act(Sim.RequestIndependence(0, treaty.Id)));
                MenuButton(body, "Cancel", () => ShowEmbassy(nation));
            });
            return;
        }
        MenuButton(actions, "Grant independence", () => Act(Sim.RevokeTreaty(0, treaty.Id)));
        if (treaty.Kind == TreatyKind.Vassalage)
        {
            var button = MenuButton(actions, "Grant autonomy", () => Act(Sim.GrantAutonomy(0, treaty.Id)));
            button.TooltipText = "Keep the defence guarantee, forgive arrears, end tribute and restore control over military access.";
        }
        if (seeking)
            MenuButton(actions, "Contest by force", () =>
            {
                var body = CampaignPanel("Contest independence?", 322, 144);
                NationText.Paragraph(body, "This declares war, breaks the guarantee and ends tribute. Other pacts between you will also break.", 15, Ui.Red);
                MenuButton(body, "Declare independence war", () =>
                    ShowEmbassy(nation, Sim.ContestIndependence(0, treaty.Id) ?? "War declared."));
                MenuButton(body, "Cancel", () => ShowEmbassy(nation));
            });
    }
}
