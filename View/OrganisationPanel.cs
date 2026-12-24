using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowOrganisations(string? message = null)
    {
        var body = CampaignPanel("International organisations", 480, 268);
        var actions = Ui.Row(body, 6);
        if (!Spectating)
        {
            MenuButton(actions, "Found regional league", () => Found(OrganisationKind.RegionalLeague), true);
            MenuButton(actions, "Found congress", () => Found(OrganisationKind.InternationalCongress));
        }
        MenuButton(actions, "Back to nations", ShowNations);
        if (message is not null) NationText.Paragraph(body, message, 14, Ui.Gold);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var entries = Ui.Column(scroll, 8);
        entries.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        int viewer = Sim.ObservationNation;
        var organisations = Sim.State.Organisations.Values.Where(organisation => !organisation.Dissolved && (viewer < 0 ||
            organisation.Members.Contains(viewer) || organisation.Motions.Values.Any(motion => motion.Target == viewer &&
                motion.Proposal == OrganisationProposal.Admit && motion.Passed))).ToArray();
        if (organisations.Length == 0) NationText.Paragraph(entries, "No organisations have invited this nation or admitted it.", 15);
        foreach (var organisation in organisations)
        {
            Ui.Text(entries, organisation.Name, 19, Ui.Gold, true);
            bool member = organisation.Members.Contains(0);
            string quorum = organisation.Kind == OrganisationKind.InternationalCongress ? "Two-thirds vote" : "Majority vote";
            NationText.Paragraph(entries, $"{quorum} · {organisation.Budget:0.#} gold · Next session {new CampaignDate(organisation.NextSession)}");
            NationText.Paragraph(entries, string.Join(", ", organisation.Members.Select(id => Sim.State.Nations[id].Name)));
            var controls = Ui.Row(entries, 7);
            if (!Spectating && member)
            {
                MenuButton(controls, "Contribute 10 gold", () => ShowOrganisations(
                    Sim.FundOrganisation(0, organisation.Id, 10) ? "Contribution received." : "Funds unavailable."));
                MenuButton(controls, "Propose", () => ShowOrganisationMotion(organisation));
                MenuButton(controls, "Withdraw membership", () => ShowOrganisations(
                    Sim.LeaveOrganisation(0, organisation.Id) ? "Membership withdrawn." : "Membership unavailable."));
            }
            else if (!Spectating)
                MenuButton(controls, "Accept invitation", () => ShowOrganisations(
                    Sim.AcceptOrganisationInvitation(0, organisation.Id) ? "Invitation accepted." : "No current invitation can be accepted."));
            foreach (var motion in organisation.Motions.Values.Reverse().Take(6))
            {
                var row = Ui.Row(entries, 7);
                NationText.Paragraph(row, $"{motion.Proposal} · {Sim.State.Nations[motion.Target].Name} · " +
                    (motion.ResolvedDay is null ? $"Awaiting vote{(motion.Votes.TryGetValue(0, out bool voted) ? voted ? " · You voted yes" : " · You voted no" : "")}" : motion.Result))
                    .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                if (!Spectating && member && motion.ResolvedDay is null)
                {
                    MenuButton(row, "Yes", () => Vote(organisation, motion, true));
                    MenuButton(row, "No", () => Vote(organisation, motion, false));
                }
            }
        }

        void Vote(DiplomaticOrganization organisation, OrganisationMotion motion, bool support) => ShowOrganisations(
            Sim.CastOrganisationVote(0, organisation.Id, motion.Id, support) ? "Vote recorded." : "The vote could not be recorded.");

        void Found(OrganisationKind kind) => ShowOrganisations(
            Sim.FoundOrganisation(0, kind) is null ? $"Founding needs a leader, {Simulation.LeagueOpeningCost:0} gold, and an available charter." :
            "Organisation founded and its opening budget paid.");
    }

    private void ShowOrganisationMotion(DiplomaticOrganization organisation)
    {
        var body = CampaignPanel($"{organisation.Name} motion", 330, 156);
        var proposal = new OptionButton();
        foreach (var choice in Enum.GetValues<OrganisationProposal>()) proposal.AddItem(choice.ToString(), (int)choice);
        body.AddChild(proposal);
        var targets = new OptionButton();
        foreach (var nation in Sim.State.Nations.Where(nation => nation.Id != 0 && Sim.KnowsNation(0, nation.Id)))
            targets.AddItem(nation.Name, nation.Id);
        body.AddChild(targets);
        NationText.Paragraph(body, "Approved relief draws from the budget. Sanctions halt iron shipments with members. " +
            "Passage, research, mediation, and defence authorise treaty offers that need acceptance.");
        var buttons = Ui.Row(body, 8);
        var submit = MenuButton(buttons, "Submit for the next session", () => ShowOrganisations(
            Sim.SubmitOrganisationMotion(0, organisation.Id, (OrganisationProposal)proposal.GetSelectedId(), targets.GetSelectedId()) is null
                ? "That motion is unavailable." : "Motion scheduled."), true);
        submit.Disabled = targets.ItemCount == 0;
        MenuButton(buttons, "Back", () => ShowOrganisations());
    }
}
