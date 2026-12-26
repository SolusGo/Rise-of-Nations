using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowEmbassy(int nation, string? result = null)
    {
        if (!Sim.HasDiplomacy || !Sim.KnowsNation(0, nation) || nation == 0) return;
        var other = Sim.State.Nations[nation];
        var body = CampaignPanel($"{other.Name} embassy", 440, 271);
        var header = Ui.Row(body, 8);
        NationFlags.Add(header, new Vector2(44, 29), _view.Nations.Flag(nation));
        var attitude = Sim.Attitude(nation, 0);
        Ui.Text(header, $"{(Sim.MayFight(0, nation) ? "At war" : "At peace")} · Trust {attitude.Trust:+0;-0;0} · Grievance {attitude.Grievance:0}", 15);
        Ui.Space(header);
        MenuButton(header, "Relations", () => ShowRelations(nation));
        if (result is not null) Ui.Text(body, result, 14, Ui.Muted).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var records = Ui.Column(scroll, 8);
        records.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if (other.Demand is BorderDemand { Target: 0 } demand)
            NationText.Paragraph(records, $"{demand.Reason}. Reply before {new CampaignDate(demand.Deadline)}.", 15, Ui.Gold);
        foreach (var war in Sim.State.Wars.Values.Where(war => war.Ended is null &&
                     (war.Attackers.Contains(0) && war.Defenders.Contains(nation) || war.Attackers.Contains(nation) && war.Defenders.Contains(0))))
        {
            NationText.Paragraph(records, $"{war.Goal}. War weariness on your side " +
                $"{(war.Attackers.Contains(0) ? war.AttackerExhaustion : war.DefenderExhaustion):0}/100.", 15, Ui.Gold);
            if (war.ObjectiveHeldDays > 0 && Sim.State.Buildings.TryGetValue(war.ObjectiveSite, out var site))
                NationText.Paragraph(records, (war.BlockadeShip != 0 ? "The fleet has blockaded the supply port " :
                    $"A garrison has held the disputed {Sim.Rules.Buildings[site.Kind].Name.ToLowerInvariant()} ") +
                    $"for {war.ObjectiveHeldDays} {(war.ObjectiveHeldDays == 1 ? "day" : "days")}.", 13);
        }
        foreach (var offer in Sim.State.DiplomaticOffers.Values.Where(o => o.Status == OfferState.Pending &&
                     (o.Proposer == 0 && o.Receiver == nation || o.Receiver == 0 && o.Proposer == nation)))
        {
            var line = Ui.Row(records, 6);
            string title = offer.SettlementTerms is { Surrender: true } ? "Surrender demand" : Simulation.TreatyName(offer.Kind);
            Ui.Text(line, $"{title} · {(offer.Receiver == 0 ? "Received" : "Sent")} · Reply before {new CampaignDate(offer.UntilDay)}", 14)
                .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            if (offer.Receiver == 0)
            {
                MenuButton(line, "Accept", () => ShowEmbassy(nation, Sim.AnswerTreaty(0, offer.Id, true) ?? "Agreement signed."), true);
                MenuButton(line, "Decline", () => ShowEmbassy(nation, Sim.AnswerTreaty(0, offer.Id, false) ?? "Offer declined."));
            }
            else MenuButton(line, "Withdraw", () => ShowEmbassy(nation, Sim.WithdrawOffer(0, offer.Id) ? "Offer withdrawn." : "Offer unavailable."));
            if (offer.Aim is { } aim)
                NationText.Paragraph(records, Simulation.PartnershipPurpose(aim), 14, Ui.Gold);
            if (Simulation.IsSupplyTreaty(offer.Kind))
                NationText.Paragraph(records, $"The buyer pays {offer.Tribute:0.#} gold for a delivery of " +
                    (offer.Kind == TreatyKind.IronSupply ? "3 iron." :
                        $"{6 * (1 + offer.ExtraGrainLots)} food while the seller has a surplus."), 13);
            if (offer.Kind == TreatyKind.FreightAccess)
                NationText.Paragraph(records, $"{Sim.State.Nations[offer.Proposer].Name} permits the recipient's supply deliveries by road or sea.", 13);
            if (offer.Kind == TreatyKind.Reintegration)
                NationText.Paragraph(records, "Each state must approve by 60%. The returning state transfers its residents, holdings and obligations.", 13);
            if (offer.Kind == TreatyKind.WhitePeace && offer.Tribute > 0)
                NationText.Paragraph(records, $"The proposer pays {offer.Tribute:0.#} gold when the agreement is signed.", 13);
            if (offer.SettlementTerms is SettlementPeaceTerms conditions)
            {
                NationText.Paragraph(records, DescribeSettlementTerms(conditions), conditions.Surrender ? 15 : 13);
                if (conditions.Surrender)
                    NationText.Paragraph(records, $"Signing ends the war. Demilitarisation lasts {offer.Duration} days.", 14, Ui.Gold);
            }
        }
        foreach (var agreement in Sim.Agreements(0, nation).Where(t => t.Ended is null))
        {
            var line = Ui.Row(records, 4);
            string payment = agreement.Kind == TreatyKind.Tribute
                ? $" · {agreement.Tribute:0.#} gold/day · {agreement.Arrears:0.#} overdue" : "";
            if (agreement.Kind == TreatyKind.Federation)
                payment = $" · Ratified {agreement.ProposerYes}–{agreement.ProposerNo} and {agreement.ReceiverYes}–{agreement.ReceiverNo}";
            if (agreement.Kind == TreatyKind.ResearchPact)
                payment = $" · {agreement.ResearchShared:0.0} work contributed";
            if (agreement.Kind == TreatyKind.IronSupply)
                payment = $" · {agreement.Tribute:0.#} gold per delivery · {agreement.IronDelivered:0} iron delivered";
            if (agreement.Kind == TreatyKind.GrainSupply)
                payment = $" · {agreement.Tribute:0.#} gold per {6 * (1 + agreement.ExtraGrainLots)} food · {agreement.GrainDelivered:0} food delivered";
            if (agreement.Kind == TreatyKind.GrainRelief && agreement.ReliefSettlement is int destination &&
                Sim.State.Settlements.TryGetValue(destination, out var receivingTown))
                payment = $" · {Simulation.ReliefGrain} food for {receivingTown.Name}";
            if (agreement.Kind == TreatyKind.WhitePeace && agreement.Tribute > 0)
                payment = $" · {agreement.Tribute:0.#} gold paid at signing";
            string title = agreement.SettlementTerms is { Surrender: true } ? "Surrender agreement" : Simulation.TreatyName(agreement.Kind);
            Ui.Text(line, $"{title} · Until {new CampaignDate(agreement.Expires)}{payment}", 14)
                .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            MenuButton(line, "Revoke", () => ShowEmbassy(nation, Sim.RevokeTreaty(0, agreement.Id) ? "Agreement revoked." : "Agreement unavailable."));
            if (Sim.HasLocalInventories && agreement.Kind is TreatyKind.GrainSupply or TreatyKind.IronSupply)
            {
                var transport = Ui.Row(records, 8);
                MenuButton(transport, agreement.PreferSea ? "Prefer sea · On" : "Prefer sea · Off", () =>
                    ShowEmbassy(nation, Sim.SetSeaPreference(0, agreement.Id, !agreement.PreferSea)
                        ? agreement.PreferSea ? "Ready ships get priority. Other routes remain available." : "Normal dispatch restored."
                        : "Agreement unavailable."));
                Ui.Text(transport, $"Deliveries by sea · {agreement.SeaDeliveries}", 14, Ui.Muted);
            }
            if (agreement.SettlementTerms is SettlementPeaceTerms terms)
                NationText.Paragraph(records, DescribeSettlementTerms(terms), 13);
        }
        foreach (var occurrence in Sim.State.History.Where(e => e.Kind == HistoricalEventKind.Diplomacy &&
                     (e.Nation == nation && e.Related == 0 || e.Nation == 0 && e.Related == nation)).Reverse().Take(16))
            Ui.Text(records, $"{new CampaignDate(occurrence.Day)}  ·  {occurrence.Cause}", 13, Ui.Muted)
                .AutowrapMode = TextServer.AutowrapMode.WordSmart;

        var actions = Ui.Row(body, 6);
        if (Sim.MayFight(0, nation))
            MenuButton(actions, "Offer peace", () => ShowOfferTerms(nation, TreatyKind.WhitePeace), true);
        else
        {
            if (Sim.CommercialPassage(0, nation) && Sim.ReliefDestination(0, nation) is Settlement recipient)
                MenuButton(records, $"Send emergency grain to {recipient.Name}", () => ShowEmbassy(nation,
                    Sim.SendGrainRelief(0, nation, recipient.Id) ?? "Relief pledged. Delivery uses a worker or cargo ship."));
            MenuButton(actions, "Offer agreement", () => ShowOfferTerms(nation), true);
            MenuButton(actions, "Send 10 gold as aid", () => ShowEmbassy(nation,
                Sim.SendAid(0, nation, 10) ? "Aid sent from your treasury." : "Unable to send aid."));
            MenuButton(actions, "Declare war", () => ConfirmWar(nation));
        }
        if (Sim.State.World.LivingPopulation && Sim.HasLocalInventories && !Sim.MayFight(0, nation))
            MenuButton(actions, "Resettle household", () => ShowEmbassy(nation,
                Sim.ShelterHousehold(0, nation) ?? "The household departed with four days of food."));
        MenuButton(actions, "Intelligence", () => ShowIntelligence(nation));
        MenuButton(actions, "Back", () => { CloseOverlay(); ShowNations(); });
    }

    private string DescribeSettlementTerms(SettlementPeaceTerms terms)
    {
        string name = Sim.State.Settlements.TryGetValue(terms.Town, out var town) ? town.Name : "Historic settlement";
        var clauses = new List<string> { terms.Surrender ? $"Surrender of {name}" : name, "Military occupation ends at signing" };
        if (terms.Surrender && terms.CedingNation is null) clauses.Add("Ownership stays with the defender");
        if (terms.CedingNation is int ceding) clauses.Add($"{Sim.State.Nations[ceding].Name} transfers ownership and local assets");
        if (terms.Demilitarise) clauses.Add("Demilitarised for the treaty's duration");
        if (terms.ProtectLocalFood) clauses.Add("Local food charter");
        return string.Join(" · ", clauses);
    }

    private void ShowOfferTerms(int nation, TreatyKind? specific = null)
    {
        var body = CampaignPanel("Offer terms", 338, specific == TreatyKind.WhitePeace ? 244 : 200);
        var choices = specific is TreatyKind exact ? new[] { exact } : Enum.GetValues<TreatyKind>()
            .Where(k => k is not (TreatyKind.WhitePeace or TreatyKind.GrainRelief) && (k != TreatyKind.FreightAccess || Sim.HasLocalInventories) &&
                (k != TreatyKind.Reintegration || Sim.CanOfferReintegration(0, nation))).ToArray();
        var kinds = new OptionButton();
        foreach (var kind in choices) kinds.AddItem(Simulation.TreatyName(kind), (int)kind);
        kinds.Select(0);
        body.AddChild(kinds);
        var duration = OptionNumber(body, "Duration in days", 120, 16);
        var tribute = OptionNumber(body, "Gold payment", 30, 4);
        var lots = OptionNumber(body, "Grain lots · 6 food each", 7, 1);
        var forecast = Ui.Text(body, "", 14, Ui.Muted);
        Func<SettlementPeaceTerms?> settlementTerms = static () => null;
        if (specific == TreatyKind.WhitePeace)
        {
            tribute.Value = 0;
            var settlement = new OptionButton();
            var demilitarise = new CheckButton { Text = "Demilitarise" };
            var protectFood = new CheckButton { Text = "Protect local food charter" };
            var cede = new CheckButton { Text = "Transfer ownership" };
            settlement.AddItem("No settlement clauses", 0);
            foreach (var town in Sim.State.Settlements.Values.Where(town => town.AbandonedDay is null && town.Residents > 0 &&
                         (town.Nation == 0 || town.Nation == nation && Sim.VisibilityAt(0, town.Center) == Sight.Visible)))
                settlement.AddItem(town.Name, town.Id);
            body.AddChild(settlement);
            var conditions = Ui.Row(body, 7);
            conditions.AddChild(demilitarise);
            conditions.AddChild(protectFood);
            body.AddChild(cede);
            body.MoveChild(forecast, body.GetChildCount() - 1);
            SetConditions();
            settlementTerms = () => Sim.State.Settlements.TryGetValue(settlement.GetSelectedId(), out var town)
                ? new SettlementPeaceTerms(town.Id, demilitarise.ButtonPressed, protectFood.ButtonPressed, cede.ButtonPressed ? town.Nation : null)
                : null;
            settlement.ItemSelected += _ => { SetConditions(); Refresh(); };
            cede.Toggled += _ => Refresh();

            void SetConditions()
            {
                var town = Sim.State.Settlements.GetValueOrDefault(settlement.GetSelectedId());
                demilitarise.Disabled = town is null;
                protectFood.Disabled = town is null || town.Capital;
                cede.Disabled = town is null || !Sim.CanCedeSettlement(town);
                if (demilitarise.Disabled) demilitarise.ButtonPressed = false;
                if (protectFood.Disabled) protectFood.ButtonPressed = false;
                if (cede.Disabled) cede.ButtonPressed = false;
                cede.Text = town?.Nation == nation ? "Request ownership transfer" : "Offer ownership transfer";
            }
        }
        void Refresh()
        {
            var kind = (TreatyKind)kinds.GetSelectedId();
            bool bulk = !Sim.HasLocalInventories && kind == TreatyKind.GrainSupply;
            ((Control)lots.GetParent()).Visible = bulk;
            int quantity = bulk ? (int)lots.Value : 1;
            int willingness = (int)Sim.TreatyWillingness(new TreatyOffer { Proposer = 0, Receiver = nation,
                ExtraGrainLots = quantity - 1,
                Kind = kind, Duration = (int)duration.Value,
                Tribute = kind is TreatyKind.Tribute or TreatyKind.WhitePeace || Simulation.IsSupplyTreaty(kind) ? (float)tribute.Value : 0,
                SettlementTerms = settlementTerms() });
            forecast.Text = $"Estimated willingness {willingness}% · Trust, grievances and terms";
            if (kind == TreatyKind.Federation)
            {
                var ours = Sim.FederationVote(0, nation);
                var theirs = Sim.FederationVote(nation, 0);
                forecast.Text = $"Ratification at 60% each · Votes {ours.Yes}–{ours.No} and {theirs.Yes}–{theirs.No} · Minimum 24 days";
            }
            if (kind == TreatyKind.Reintegration)
                forecast.Text = "Both states need 60% support. A ratified charter reunites their assets, households and reserve loans.";
            if (kind == TreatyKind.ResearchPact)
                forecast.Text = "Spare scholars can teach known technologies. Partners fund their contributions from the treasury.";
            if (kind == TreatyKind.IronSupply)
                forecast.Text = "Buy 3 iron per day from the other nation when the seller has a surplus and your treasury can pay.";
            if (kind == TreatyKind.GrainSupply)
                forecast.Text = quantity > 1 && tribute.Value < 4 * quantity ?
                    $"Offer at least {4 * quantity} gold for {6 * quantity} food per delivery." :
                    $"Buy {6 * quantity} food per day while reserves last. Estimated willingness {willingness}%.";
            if (Simulation.IsSupplyTreaty(kind) && Sim.HasLocalInventories)
                forecast.Text = Sim.CommercialPassage(nation, 0)
                    ? "The seller sends a worker or cargo ship and is paid when the shipment arrives."
                    : "First offer freight access to the seller or accept their request for military access.";
            if (kind == TreatyKind.FreightAccess)
                forecast.Text = "Let this nation deliver commercial shipments along open roads or to a reachable port.";
            if (kind == TreatyKind.WhitePeace)
                forecast.Text = $"Estimated willingness {willingness}%. Your treasury pays reparations once, at signing.";
            ((Control)duration.GetParent()).Visible = kind != TreatyKind.Reintegration;
            ((Control)tribute.GetParent()).Visible = kind is TreatyKind.Tribute or TreatyKind.WhitePeace || Simulation.IsSupplyTreaty(kind);
        }
        kinds.ItemSelected += _ => Refresh();
        tribute.ValueChanged += _ => Refresh();
        lots.ValueChanged += _ =>
        {
            if (lots.Value > 1) tribute.Value = Math.Max(tribute.Value, lots.Value * 4);
            Refresh();
        };
        Refresh();
        var actions = Ui.Row(body);
        MenuButton(actions, "Send offer", () =>
        {
            var kind = (TreatyKind)kinds.GetSelectedId();
            var (_, error) = Sim.ProposeTreaty(0, nation, kind, (int)duration.Value,
                kind is TreatyKind.Tribute or TreatyKind.WhitePeace || Simulation.IsSupplyTreaty(kind) ? (float)tribute.Value : 0, settlementTerms(),
                kind == TreatyKind.GrainSupply && !Sim.HasLocalInventories ? (int)lots.Value : 1);
            ShowEmbassy(nation, error ?? "Offer sent. The recipient will consider it as time advances.");
        }, true);
        MenuButton(actions, "Cancel", () => ShowEmbassy(nation));
    }

    private void ShowRelations(int nation)
    {
        if (Spectating || !Sim.HasDiplomacy || (uint)nation >= Sim.State.Nations.Count ||
            !Sim.KnowsNation(0, nation) || nation == 0) return;
        var body = CampaignPanel("Diplomatic relations", 487, 280);
        NationText.Paragraph(body, "Each country keeps its own record. Figures show how much each event changed the current attitude. Older records may predate the first entry.", 15, Ui.Muted);
        var pair = Ui.Row(body, 18);
        pair.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        foreach (var (viewer, partner) in new[] { (0, nation), (nation, 0) })
        {
            var pane = new ScrollContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            pair.AddChild(pane);
            var rows = Ui.Column(pane, 8);
            rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var header = Ui.Row(rows, 8);
            NationFlags.Add(header, new Vector2(44, 29), _view.Nations.Flag(viewer));
            var feelings = Sim.Attitude(viewer, partner);
            var memory = feelings.Memory;
            Ui.Text(header, Sim.State.Nations[viewer].Name, 18, Ui.Gold, true);
            NationText.Paragraph(rows, $"Trust {feelings.Trust:+0.#;-0.#;0}     Grievance {feelings.Grievance:0.#}     Fear {feelings.Fear:0.#}", 16);
            if (memory?.RecentBreach(Sim.Day) == true)
                NationText.Paragraph(rows, $"Breach on {new CampaignDate(memory.LastBreachDay)}. The grievance persists for at least three years without reconciliation.", 14, Ui.Red);
            if (memory is null || memory.Changes.Count == 0)
            {
                NationText.Paragraph(rows, "No recorded changes yet.", 15, Ui.Muted);
                continue;
            }
            foreach (var note in memory.Changes.AsEnumerable().Reverse())
            {
                var card = Ui.Column(Ui.PanelCard(rows), 4);
                NationText.Paragraph(card, $"{new CampaignDate(note.Day)}   ·   {note.Event}", 15);
                var changes = new List<string>();
                void Add(string title, float value)
                {
                    if (value != 0) changes.Add($"{title} {value:+0.##;-0.##;0}");
                }
                Add("Trust", note.Trust);
                Add("Grievance", note.Grievance);
                Add("Fear", note.Fear);
                NationText.Paragraph(card, string.Join("     ", changes), 14, Ui.Muted);
            }
        }
        var buttons = Ui.Row(body);
        MenuButton(buttons, "Embassy", () => ShowEmbassy(nation));
        Ui.Space(buttons);
        MenuButton(buttons, "Return to campaign", CloseOverlay);
    }

    private void ConfirmWar(int nation)
    {
        var body = CampaignPanel($"Declare war on {Sim.State.Nations[nation].Name}?", 314, 130);
        bool breach = Sim.Agreements(0, nation).Any(t => t.Kind is TreatyKind.NonAggression or TreatyKind.Federation or TreatyKind.WhitePeace && t.Ended is null);
        Ui.Text(body, breach ? "This breaks a non-aggression pact. Their defensive allies can enter the war." :
            "Their defensive allies can enter the war.", 15, breach ? Ui.Red : Ui.Paper)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var goal = new LineEdit { PlaceholderText = "State a war goal", MaxLength = 80 };
        body.AddChild(goal);
        var actions = Ui.Row(body);
        MenuButton(actions, "Cancel", () => ShowEmbassy(nation), true);
        MenuButton(actions, breach ? "Break pact and declare war" : "Declare war", () =>
            ShowEmbassy(nation, Sim.DeclareWar(0, nation, goal.Text, breach) ?? "War declared."));
    }
}
