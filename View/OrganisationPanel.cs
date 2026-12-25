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
        int invitations = 0;
        if (!Spectating && viewer == 0)
        foreach (var league in Sim.State.Organisations.Values.Where(league => !league.Dissolved))
        foreach (var request in league.Motions.Values.Where(item => item.Target == viewer && Sim.OpenMediation(league, item)))
        {
            var war = Sim.State.Wars[request.MediationWar];
            int opponent = Simulation.OtherPrincipal(war, viewer);
            if (!Sim.KnowsNation(viewer, opponent)) continue;
            invitations++;
            Ui.Text(entries, $"{league.Name} · Mediation", 18, Ui.Gold, true);
            NationText.Paragraph(entries, $"Offer {Sim.State.Nations[opponent].Name} a 20-day white peace before " +
                $"{new CampaignDate(request.MediationUntil)}. Fighting continues until they accept.");
            var response = Ui.Row(entries, 8);
            MenuButton(response, "Offer peace", () => ShowOrganisations(Sim.AnswerMediation(0, league.Id, request.Id, true)
                ?? "Peace terms sent to the other government."), true);
            MenuButton(response, "Decline talks", () => ShowOrganisations(Sim.AnswerMediation(0, league.Id, request.Id, false)
                ?? "Talks declined."));
        }
        var organisations = Sim.State.Organisations.Values.Where(organisation => !organisation.Dissolved && (viewer < 0 ||
            organisation.Members.Contains(viewer) || Sim.HasOpenInvitation(viewer, organisation))).ToArray();
        if (organisations.Length == 0 && invitations == 0) NationText.Paragraph(entries, "No organisations have invited this nation or admitted it.", 15);
        foreach (var organisation in organisations)
        {
            Ui.Text(entries, organisation.Name, 19, Ui.Gold, true);
            bool member = organisation.Members.Contains(viewer);
            string quorum = organisation.Kind == OrganisationKind.InternationalCongress ? "Two-thirds vote" : "Majority vote";
            if (viewer >= 0 && !member)
            {
                NationText.Paragraph(entries, $"{quorum} · Invitation open for twelve days after the vote.");
                if (!Spectating)
                    MenuButton(entries, "Accept invitation", () => ShowOrganisations(
                        Sim.AcceptOrganisationInvitation(0, organisation.Id) ? "Invitation accepted." : "No current invitation can be accepted."));
                continue;
            }
            NationText.Paragraph(entries, $"{quorum} · {organisation.Budget:0.#} gold · Next session {new CampaignDate(organisation.NextSession)}");
            int chair = Sim.OrganisationChair(organisation);
            NationText.Paragraph(entries, string.Join("   ·   ", organisation.Members.Select(id =>
                !Sim.KnowsNation(viewer, id) ? "Unknown delegate" :
                $"{Sim.State.Nations[id].Name} ({Sim.State.Nations[id].Leader?.Name ?? "seat vacant"}){(id == chair ? " · Chair" : "")}")));
            var controls = Ui.Row(entries, 7);
            if (!Spectating && member)
            {
                MenuButton(controls, "Contribute 10 gold", () => ShowOrganisations(
                    Sim.FundOrganisation(0, organisation.Id, 10) ? "Contribution received." : "Funds unavailable."));
                MenuButton(controls, "Propose", () => ShowOrganisationMotion(organisation));
                MenuButton(controls, "Withdraw membership", () => ShowOrganisations(
                    Sim.LeaveOrganisation(0, organisation.Id) ? "Membership withdrawn." : "Membership unavailable."));
            }
            var recent = organisation.Motions.Values.Reverse().Where(m => m.ResolvedDay is not null).Take(6);
            foreach (var motion in organisation.Motions.Values.Where(m => m.ResolvedDay is null).Concat(recent))
            {
                if (!Sim.KnowsNation(viewer, motion.Target) || !Sim.KnowsNation(viewer, motion.Proposer))
                {
                    NationText.Paragraph(entries, "Motion concerns an uncontacted nation.");
                    continue;
                }
                string recipient = Sim.State.Nations[motion.Target].Name;
                if (motion.MediationWar != 0 && Sim.State.Wars.TryGetValue(motion.MediationWar, out var conflict))
                {
                    int other = Simulation.OtherPrincipal(conflict, motion.Target);
                    if (other != motion.Proposer)
                        recipient += Sim.KnowsNation(viewer, other) ? $" and {Sim.State.Nations[other].Name}" : " and an unknown nation";
                }
                var row = Ui.Row(entries, 7);
                NationText.Paragraph(row, $"{Sim.State.Nations[motion.Proposer].Name} · {motion.Proposal} · {recipient} · " +
                    (motion.ResolvedDay is null ? $"Awaiting vote{(!Spectating && motion.Votes.TryGetValue(viewer, out bool voted) ? voted ? " · You voted yes" : " · You voted no" : "")}" : motion.Result))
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
        var options = new List<(int Nation, int War)>();
        body.AddChild(targets);
        NationText.Paragraph(body, "Relief draws from the budget. Sanctions suspend commercial shipments. " +
            "Corridors allow freight only. All treaty offers need separate acceptance.");
        var buttons = Ui.Row(body, 8);
        var submit = MenuButton(buttons, "Submit for the next session", () => ShowOrganisations(
            Sim.SubmitOrganisationMotion(0, organisation.Id, (OrganisationProposal)proposal.GetSelectedId(),
                options[targets.Selected].Nation, options[targets.Selected].War) is null
                ? "That motion is unavailable." : "Motion scheduled."), true);
        void RefreshTargets()
        {
            options.Clear();
            targets.Clear();
            foreach (var nation in Sim.State.Nations.Where(nation => nation.Id != 0 && Sim.KnowsNation(0, nation.Id)))
            {
                if ((OrganisationProposal)proposal.GetSelectedId() != OrganisationProposal.Mediate)
                {
                    options.Add((nation.Id, 0));
                    targets.AddItem(nation.Name);
                    continue;
                }
                foreach (var war in Sim.MediationConflicts(0, nation.Id))
                {
                    int other = Simulation.OtherPrincipal(war, nation.Id);
                    options.Add((nation.Id, war.Id));
                    targets.AddItem(other == 0 ? $"Offer peace to {nation.Name}" :
                        $"Ask {nation.Name} to offer peace to {Sim.State.Nations[other].Name}");
                }
            }
            submit.Disabled = options.Count == 0;
            if (options.Count == 0) targets.AddItem("No eligible parties");
            targets.Select(0);
        }
        proposal.ItemSelected += _ => RefreshTargets();
        RefreshTargets();
        MenuButton(buttons, "Back", () => ShowOrganisations());
    }
}
