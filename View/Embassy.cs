using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowGrainReserve(Control records, int extraLots)
    {
        var reserve = Sim.GrainExportReserve(0, extraLots);
        string status = reserve.MealsShort ? "Wait for domestic meals to recover." :
            reserve.Ready ? "Reserve met. Payment depends on delivery." : "Shipments wait for more food.";
        NationText.Paragraph(records, $"Our food reserve · {reserve.Food:0.#} in stock · {reserve.Required:0.#} required before dispatch. {status}",
            14, reserve.Ready ? Ui.Muted : Ui.Gold);
    }

    private void StageGrainOffer()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(Diplomacy: true));
        var offer = game.ProposeTreaty(1, 0, TreatyKind.GrainSupply, 6, 24, grainLots: 6).Offer
            ?? throw new InvalidOperationException("No bulk offer.");
        game.State.Nations[0].Stock[(int)Sovereign.Core.Resource.Food] = 40;
        Mount(game, true);
        SetSpeed(0);
        string before = game.Save();
        ShowEmbassy(1);
        bool Warning() => _overlay!.FindChildren("*", "Label", true, false).OfType<Label>()
            .Any(l => l.Text.Contains("Shipments wait for more food."));
        if (!Warning() || before != game.Save()) throw new InvalidOperationException("Missing reserve warning or preview changed stock.");
        Press(_overlay!, "Accept");
        if (!Warning() || game.State.Treaties[offer.Id].GrainDelivered != 0)
            throw new InvalidOperationException("Signing a sale bypassed the reserve.");
        GD.Print("Seller reserve warning before and after signing, no early shipment.");
    }

    private void StagePermitReview()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true));
        game.State.Nations[1].Computer = false;
        int Sign(TreatyKind kind, int days, int price)
        {
            var offer = game.ProposeTreaty(0, 1, kind, days, price).Offer!;
            if (game.AnswerTreaty(1, offer.Id, true) != null) throw new InvalidOperationException("No trade agreement.");
            return offer.Id;
        }
        int permit = Sign(TreatyKind.FreightAccess, 5, 0);
        int sale = Sign(TreatyKind.GrainSupply, 17, 4);
        Mount(game, true);
        SetSpeed(0);
        string snapshot = Sim.Save();
        ShowEmbassy(1);
        if (Sim.Save() != snapshot) throw new InvalidOperationException("Inspecting the permit changed it.");
        Press(_overlay!, "Offer 12 more days of access");
        var pending = Sim.State.DiplomaticOffers.Values.Single(o => o.Status == OfferState.Pending);
        if (pending.RenewalOf != permit || pending.SupplyAgreement != sale || Sim.State.Treaties[permit].Expires != 6 ||
            Sim.MayUseGate(1, 0) || !_overlay!.FindChildren("*", "Label", true, false).OfType<Label>()
                .Any(l => l.Text.Contains("Waiting for a response")))
            throw new InvalidOperationException("The proposal should need permission and cover freight only.");
        GD.Print("Verified freight gap, pending extension and retained military border.");
    }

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
        var visits=Ui.Row(records,8);
        MenuButton(visits,"State visits",()=>VisitEmbassy(nation),other.Seat.Office?.Outgoing is {Host:0,Accepted:0});
        if(other.Seat.Office?.Outgoing is {Host:0} incoming)
            NationText.Paragraph(visits,(incoming.Accepted>0?"Signed   ·   ":"Reply requested   ·   ")+StateVisitRules.Name(incoming.Kind),14,Ui.Gold)
                .SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        else if(Sim.State.Nations[0].Seat.Office?.Outgoing is {} outgoing && outgoing.Host==nation)
            NationText.Paragraph(visits,"Sent   ·   "+StateVisitRules.Name(outgoing.Kind),14,Ui.Paper).SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        foreach (var (war, town) in Sim.ReliefCalls(0, nation))
        {
            var row = Ui.Row(records, 6);
            MenuButton(row, $"Relieve {town.Name}", () => ConfirmRelief(war, town), true);
            NationText.Paragraph(row, $"{CoalitionName(war.Declarer)} occupies this allied town.", 14, Ui.Muted);
        }
        if (other.Demand is BorderDemand { Target: 0 } demand)
        {
            NationText.Paragraph(records, $"{demand.Reason}. Reply before {new CampaignDate(demand.Deadline)}.", 15, Ui.Gold);
            if (demand.Purpose == DemandPurpose.RestorePassage)
                NationText.Paragraph(records, $"Grant {other.Name} military access through your gates, or restore a route to their capital before the deadline.", 14);
            if (demand.Purpose is DemandPurpose.RestorePassage or DemandPurpose.IronAccess &&
                Sim.State.Buildings.TryGetValue(demand.Mine, out var objective) && objective.Nation == 0 &&
                objective.Health > 0 && objective.Kind is BuildingKind.Gate or BuildingKind.Watchtower or BuildingKind.IronMine)
                MenuButton(Ui.Row(records, 6), $"Locate {Sim.Rules.Buildings[objective.Kind].Name.ToLowerInvariant()}", () =>
                {
                    if (objective.Nation != 0 || objective.Health <= 0) return;
                    CloseOverlay();
                    FocusSite(objective.Id);
                });
            if (demand.Purpose == DemandPurpose.LiftOccupation)
            {
                int[] guards = Sim.OccupationGuards(0, nation);
                NationText.Paragraph(records, "End the occupation or conclude peace to avoid a new opponent. " +
                    "Recall only affects idle independent guards. Move companies yourself.", 14);
                if (guards.Length > 0)
                {
                    var row = Ui.Row(records, 6);
                    MenuButton(row, $"Select garrison ({guards.Length})", () => SelectSoldiers(Sim.OccupationGuards(0, nation)));
                    MenuButton(row, "Recall idle guards", () =>
                    {
                        int count = Sim.WithdrawOccupationGuards(0, nation);
                        ShowEmbassy(nation, count > 0 ? $"{count} guards ordered home." : "No idle independent guards could return.");
                    });
                }
            }
            if (demand.Purpose == DemandPurpose.WithdrawPatrol)
            {
                int count = Sim.FrontierPatrol(0, nation).Length;
                NationText.Paragraph(records, $"{count} of your troops are within {Sim.Rules.Conflict.FrontierRadius:0} m on their land. " +
                    "Recall sends idle independent guards home. Move companies and troops under orders yourself.", 14);
                if (count > 0)
                {
                    var patrolActions = Ui.Row(records, 6);
                    MenuButton(patrolActions, "Select patrol", () => SelectSoldiers(Sim.FrontierPatrol(0, nation)), true);
                    MenuButton(patrolActions, "Recall idle guards", () =>
                    {
                        int sent = Sim.RecallFrontierGuards(0, nation);
                        ShowEmbassy(nation, sent > 0 ? $"Ordered {sent} to return. The patrol must leave before the deadline." :
                            "No free guards could be recalled. Select the patrol to give orders.");
                    });
                }
            }
        }
        if (Sim.ProtectionOf(0) is { } protection && protection.Proposer != nation)
            NationText.Paragraph(records, $"{Sim.State.Nations[protection.Proposer].Name} directs our external defence. Visit their embassy to seek independence.", 13, Ui.Gold);
        foreach (var war in Sim.State.Wars.Values.Where(war => war.Ended is null &&
                     (war.Attackers.Contains(0) && war.Defenders.Contains(nation) || war.Attackers.Contains(nation) && war.Defenders.Contains(0))))
        {
            NationText.Paragraph(records, $"{war.Goal}. War weariness on your side " +
                $"{(war.Attackers.Contains(0) ? war.AttackerExhaustion : war.DefenderExhaustion):0}/100.", 15, Ui.Gold);
            DescribeCoalition(records, war);
            if (war.Accounts?.GetValueOrDefault(0) is { Days: > 0 } costs)
            {
                int nations = war.Attackers.Contains(0) ? war.Attackers.Count : war.Defenders.Count;
                NationText.Paragraph(records, $"Our share over {costs.Days} {(costs.Days == 1 ? "day" : "days")} · " +
                    $"{costs.ServicePaid:0.##} gold paid to troops · {costs.ServiceMissed:0.##} unpaid. " +
                    $"Income shortfall against the opening rate of {costs.OpeningReceipts:0.##} gold per day " +
                    $"totals {costs.ReceiptShortfall:0.##} gold. Our finances added {costs.DailyPressure / nations:0.###} " +
                    "to the side’s weariness today.", 13);
            }
            if (war.ObjectiveHeldDays > 0 && Sim.State.Buildings.TryGetValue(war.ObjectiveSite, out var site))
                NationText.Paragraph(records, (war.BlockadeShip != 0 ? "The fleet has blockaded the supply port " :
                    $"A garrison has held the disputed {Sim.Rules.Buildings[site.Kind].Name.ToLowerInvariant()} ") +
                    $"for {war.ObjectiveHeldDays} {(war.ObjectiveHeldDays == 1 ? "day" : "days")}.", 13);
        }
        foreach (var offer in Sim.State.DiplomaticOffers.Values.Where(o => o.Status == OfferState.Pending &&
                     (o.Proposer == 0 && o.Receiver == nation || o.Receiver == 0 && o.Proposer == nation)))
        {
            string title = offer.WithdrawalWar > 0 ? $"Separate truce · War #{offer.WithdrawalWar}" :
                offer.SettlementTerms is { Surrender: true } ? "Surrender demand" : Simulation.TreatyName(offer.Kind);
            string type = (offer.RenewalOf != 0, offer.CounterOf != 0) switch
            {
                (true, true) => "revised extension",
                (true, false) => "extension",
                (false, true) => "counteroffer",
                _ => "proposal"
            };
            NationText.Paragraph(records, $"{title} · {type} · {offer.Duration} days", 15, Ui.Gold);
            if (offer.CounterOf != 0 && Sim.State.DiplomaticOffers.TryGetValue(offer.CounterOf, out var prior))
                NationText.Paragraph(records, $"Original terms · {prior.Duration} days" +
                    (prior.Tribute != offer.Tribute ? $" · {prior.Tribute:0.##} gold {PaymentSchedule(prior.Kind)}" : "") +
                    (prior.TariffPercent != offer.TariffPercent ? $" · {prior.TariffPercent}% tariff" : ""), 13, Ui.Muted);
            var line = Ui.Row(records, 6);
            Ui.Text(line, $"{(offer.Awaiting == 0 ? "Received" : "Sent")} · Reply before {new CampaignDate(offer.UntilDay)}", 14)
                .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            if (offer.Awaiting == 0)
            {
                MenuButton(line, "Accept", () => ShowEmbassy(nation, Sim.AnswerTreaty(0, offer.Id, true) ?? "Agreement signed."), true);
                if (Sim.CanCounter(0, offer)) MenuButton(line, "Counter", () => ShowCounter(nation, offer));
                MenuButton(line, "Decline", () => ShowEmbassy(nation, Sim.AnswerTreaty(0, offer.Id, false) ?? "Offer declined."));
            }
            else MenuButton(line, "Withdraw", () => ShowEmbassy(nation, Sim.WithdrawOffer(0, offer.Id) ? "Offer withdrawn." : "Offer unavailable."));
            if (offer.Aim is { } aim)
                NationText.Paragraph(records, Simulation.PartnershipPurpose(aim), 14, Ui.Gold);
            if (Simulation.IsSupplyTreaty(offer.Kind))
                NationText.Paragraph(records, $"{Sim.State.Nations[offer.Proposer].Name} pays {offer.NetPrice:0.####} gold for a delivery of " +
                    (offer.Kind == TreatyKind.IronSupply ? "3 iron." :
                        $"{6 * (1 + offer.ExtraGrainLots)} food while the seller has a surplus."), 13);
            if (offer.Kind == TreatyKind.GrainSupply && offer.Receiver == 0) ShowGrainReserve(records, offer.ExtraGrainLots);
            if (offer.TariffPercent > 0)
                NationText.Paragraph(records, CustomsSummary(offer.Tribute, offer.TariffPercent), 13, Ui.Gold);
            if (offer.Kind == TreatyKind.Tribute)
                NationText.Paragraph(records, $"{Sim.State.Nations[offer.Receiver].Name} pays {offer.Tribute:0.##} gold per day.", 13);
            if (Simulation.IsProtection(offer.Kind))
                NationText.Paragraph(records, ProtectionTerms(offer.Proposer, offer.Receiver, offer.Kind, offer.Tribute) +
                    (offer.SettlesWar != 0 ? " Signing ends the current war." : ""), 13);
            if (offer.Kind == TreatyKind.FreightAccess)
            {
                NationText.Paragraph(records, $"{Sim.State.Nations[offer.Proposer].Name} permits supply deliveries by road, rail or sea.", 13);
                if (offer.SupplyAgreement != 0 && Sim.State.Treaties.TryGetValue(offer.SupplyAgreement, out var covered))
                    NationText.Paragraph(records, $"Covers the {Simulation.TreatyName(covered.Kind).ToLowerInvariant()}. Payment and military access stay unchanged.", 13, Ui.Muted);
            }
            if (offer.Kind == TreatyKind.MilitaryAccess)
                NationText.Paragraph(records, $"{Sim.State.Nations[offer.Receiver].Name} opens its gates to {Sim.State.Nations[offer.Proposer].Name}.", 13);
            if (offer.Kind == TreatyKind.Reintegration)
                NationText.Paragraph(records, "Each state must approve by 60%. The returning state transfers its residents, holdings and obligations.", 13);
            if (offer.WithdrawalWar != 0 && Sim.State.Wars.TryGetValue(offer.WithdrawalWar, out var front))
                NationText.Paragraph(records, WithdrawalTerms(front, nation), 14, Ui.Gold);
            if (offer.Kind == TreatyKind.WhitePeace && offer.Tribute > 0)
                NationText.Paragraph(records, $"{Sim.State.Nations[offer.Proposer].Name} pays {offer.Tribute:0.##} gold when the agreement is signed.", 13);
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
                payment = $" · {agreement.NetPrice:0.####} gold per delivery · {agreement.IronDelivered:0} iron delivered";
            if (agreement.Kind == TreatyKind.GrainSupply)
                payment = $" · {agreement.NetPrice:0.####} gold per {6 * (1 + agreement.ExtraGrainLots)} food · {agreement.GrainDelivered:0} food delivered";
            if (agreement.Kind == TreatyKind.GrainRelief && agreement.ReliefSettlement is int destination &&
                Sim.State.Settlements.TryGetValue(destination, out var receivingTown))
                payment = $" · {Simulation.ReliefGrain} food for {receivingTown.Name}";
            if (agreement.Kind == TreatyKind.WhitePeace && agreement.Tribute > 0)
                payment = $" · {agreement.Tribute:0.#} gold paid at signing";
            string title = agreement.SettlementTerms is { Surrender: true } ? "Surrender agreement" : Simulation.TreatyName(agreement.Kind);
            Ui.Text(line, $"{title} · Until {new CampaignDate(agreement.Expires)}{payment}", 14)
                .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            if (Simulation.IsProtection(agreement.Kind)) ProtectionActions(records, nation, agreement);
            else MenuButton(line, "Revoke", () => ShowEmbassy(nation, Sim.RevokeTreaty(0, agreement.Id) ? "Agreement revoked." : "Agreement unavailable."));
            if (agreement.Kind == TreatyKind.GrainSupply && agreement.Receiver == 0) ShowGrainReserve(records, agreement.ExtraGrainLots);
            if (Sim.ReliefProgress(0, agreement.Id) is string delivery)
                NationText.Paragraph(records, $"Emergency shipment   ·   {delivery}", 14, Ui.Gold);
            if (Sim.CanRenew(0, agreement))
                MenuButton(line, "Offer 16 more days", () =>
                    ShowEmbassy(nation, Sim.RenewTreaty(0, agreement.Id, 16).Problem ?? "Extension proposed on the existing terms."));
            if (agreement.TariffPercent > 0)
                NationText.Paragraph(records, CustomsSummary(agreement.Tribute, agreement.TariffPercent) +
                    $" Total retained {agreement.DutiesRetained:0.####} gold.", 13, Ui.Gold);
            if (Sim.HasLocalInventories && agreement.Kind is TreatyKind.GrainSupply or TreatyKind.IronSupply)
            {
                if (Sim.InspectFreightGap(0, agreement.Id) is { } gap)
                {
                    string expiry = gap.DaysLeft == 0 ? "Freight access is missing" :
                        $"Freight access ends {gap.Uncovered} {(gap.Uncovered == 1 ? "day" : "days")} before the contract";
                    string advice = gap.Blocker ?? (agreement.Proposer == 0 ? "The seller must agree." : "The buyer can offer access.");
                    NationText.Paragraph(records, $"{expiry}. {advice}", 14, Ui.Gold);
                    if (agreement.Proposer == 0 && gap.Blocker == null)
                        MenuButton(records, gap.Permit == 0 ? $"Offer {gap.Duration} days of access" :
                            $"Offer {gap.Duration} more days of access", () =>
                            ShowEmbassy(nation, Sim.RequestFreightCover(0, agreement.Id) ?? "Freight proposal sent."));
                }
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
        foreach (var occurrence in Sim.KnownHistory(0).Where(e => e.Kind == HistoricalEventKind.Diplomacy &&
                     (e.Nation == nation && e.Related == 0 || e.Nation == 0 && e.Related == nation)).Reverse().Take(16))
            Ui.Text(records, $"{new CampaignDate(occurrence.Day)}  ·  {occurrence.Cause}", 13, Ui.Muted)
                .AutowrapMode = TextServer.AutowrapMode.WordSmart;

        var actions = Ui.Row(body, 6);
        if (Sim.MayFight(0, nation))
        {
            if (Sim.Intervention(0, nation) is { } intervention)
            {
                int ally = intervention.Declarer == 0 ? nation : 0;
                if (Sim.CanWithdrawFrom(intervention, ally))
                    MenuButton(actions, "Separate truce", () => ShowWithdrawal(nation, intervention), true);
                else NationText.Paragraph(records, "An active protection commitment or disputed occupation prevents a separate truce.", 14, Ui.Gold);
            }
            else
            {
                MenuButton(actions, "Offer peace", () => ShowOfferTerms(nation, TreatyKind.WhitePeace), true);
                MenuButton(actions, "Vassal peace", () => ShowOfferTerms(nation, TreatyKind.Vassalage));
            }
        }
        else
        {
            if (Sim.CommercialPassage(0, nation) && Sim.ReliefDestination(0, nation) is Settlement recipient)
                MenuButton(records, $"Send emergency grain to {recipient.Name}", () => ShowEmbassy(nation,
                    Sim.SendGrainRelief(0, nation, recipient.Id) ?? "Relief pledged. Delivery uses a carrier, train or cargo ship."));
            MenuButton(actions, "Offer agreement", () => ShowOfferTerms(nation), true);
            MenuButton(actions, "Send 10 gold as aid", () => ShowEmbassy(nation,
                Sim.SendAid(0, nation, 10) ? "Aid sent from your treasury." : "Unable to send aid."));
            if (Sim.ProtectionOf(0) is null && Sim.ProtectionOf(nation)?.Proposer != 0)
                MenuButton(actions, "Declare war", () => ConfirmWar(nation));
        }
        if (!Spectating && Sim.State.World.LivingPopulation && Sim.HasLocalInventories && !Sim.MayFight(0, nation))
            MenuButton(actions, "Resettle household", () => ShowShelterPreview(nation));
        MenuButton(actions, "Intelligence", () => ShowIntelligence(nation));
        MenuButton(actions, "Back", () => { CloseOverlay(); ShowNations(); });
    }

    private void ShowShelterPreview(int nation, int selection = 0)
    {
        if (Spectating || !Sim.HasDiplomacy || !Sim.KnowsNation(0, nation) || nation == 0) return;
        var plan = Sim.PreviewShelter(0, nation, selection);
        var body = CampaignPanel("Resettle household", 418, 260);
        var header = Ui.Row(body, 9);
        NationFlags.Add(header, new Vector2(44, 29), _view.Nations.Flag(0));
        Ui.Text(header, "→", 17, Ui.Muted);
        NationFlags.Add(header, new Vector2(44, 29), _view.Nations.Flag(nation));
        var host = Ui.Text(header, Sim.State.Nations[nation].Name, 18, Ui.Gold, true);
        host.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        host.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        if (plan.Choices > 0)
        {
            Ui.Text(header, $"Household {plan.Index + 1} of {plan.Choices}", 14);
            var choose = Ui.Row(body, 7);
            MenuButton(choose, "Previous", () => ShowShelterPreview(nation, plan.Index - 1)).Disabled = plan.Index == 0;
            MenuButton(choose, "Next household", () => ShowShelterPreview(nation, plan.Index + 1)).Disabled = plan.Index + 1 == plan.Choices;
            Ui.Text(choose, "Highest average hunger first", 14, Ui.Muted);
        }
        var rows = AdministrationRows(body);
        if (plan.Travellers.Length > 0)
        {
            int people = plan.Travellers.Length;
            Ui.Text(rows, $"{people} {(people == 1 ? "traveller" : "travellers")}   ·   {plan.Food:0.##} food for four days", 16, Ui.Gold);
            foreach (int id in plan.Travellers)
            {
                var person = Sim.State.Citizens[id];
                NationText.Paragraph(rows, $"{person.PersonalName}  ·  #{id}  ·  Age {person.Age:0.#}  ·  {Sim.Occupation(person)}  ·  Hunger {person.Hunger:0}%  ·  {person.Wealth:0.##} gold saved", 15);
            }
        }
        if (plan.Problem is { } problem)
            NationText.Paragraph(rows, problem, 15, Ui.Red);
        else
        {
            NationText.Paragraph(rows, "Passage is open. Everyone has a route to a bed in the same home. Food is available for the journey.", 15, Ui.Gold);
            NationText.Paragraph(rows, "Confirming packs the food and releases these residents from their jobs. They keep their savings and become citizens of the host nation on arrival. If passage closes en route, they seek a home here again.", 14, Ui.Muted);
        }
        var actions = Ui.Row(body, 8);
        MenuButton(actions, "Cancel", () => ShowEmbassy(nation));
        if (plan.Travellers.Length > 0)
            MenuButton(actions, "Household details", () => ShowHouseholds(0, () => ShowShelterPreview(nation, plan.Index),
                $"#{plan.Travellers[0]}"));
        if (plan.NeedsPassage)
            MenuButton(actions, "Review access terms", () => ShowOfferTerms(nation, TreatyKind.MilitaryAccess), true);
        if (plan.Problem is null)
            MenuButton(actions, "Confirm move", () => ShowEmbassy(nation, Sim.ShelterHousehold(0, nation, plan) ??
                "The household departed with four days of food."), true);
    }

    private static string PaymentSchedule(TreatyKind kind) => kind == TreatyKind.WhitePeace ? "at signing" :
        kind is TreatyKind.Tribute or TreatyKind.Vassalage ? "per day" : "per delivery";

    private static string CustomsSummary(float quote, int rate)
    {
        float net = Simulation.ShipmentPrice(quote, rate);
        return $"Quote {quote:0.##} gold · {rate}% tariff · Buyer keeps {quote - net:0.####} · Seller receives {net:0.####}.";
    }

    private static SpinBox TariffInput(Node body, int value)
    {
        var input = OptionNumber(body, "Import tariff (%)", Simulation.MaxTariff, 1);
        input.Name = "ImportTariff";
        input.MinValue = 0;
        input.Value = value;
        input.TooltipText = "The buyer withholds this share of the quote at customs. Only the balance is paid on delivery.";
        return input;
    }

    private void ShowCounter(int nation, TreatyOffer offer)
    {
        bool commercial = offer.Kind is TreatyKind.IronSupply or TreatyKind.GrainSupply;
        var body = CampaignPanel("Counteroffer", 362, commercial ? 240 : 190);
        string title = offer.WithdrawalWar > 0 ? $"Separate truce · War #{offer.WithdrawalWar}" :
            Simulation.TreatyName(offer.Kind) + (offer.RenewalOf != 0 ? " extension" : "");
        NationText.Paragraph(body, $"{title} · {Sim.State.Nations[nation].Name} proposed {offer.Duration} days.", 16, Ui.Gold);
        var days = OptionNumber(body, "Days", 120, offer.Duration);
        days.MinValue = offer.Kind == TreatyKind.Federation ? 24 : offer.RenewalOf != 0 ? 4 : 1;
        SpinBox? amount = null;
        if (offer.Kind is TreatyKind.WhitePeace or TreatyKind.Tribute or TreatyKind.Vassalage || Simulation.IsSupplyTreaty(offer.Kind))
        {
            string payer = Sim.State.Nations[offer.Kind is TreatyKind.Tribute or TreatyKind.Vassalage ? offer.Receiver : offer.Proposer].Name;
            string when = PaymentSchedule(offer.Kind);
            NationText.Paragraph(body, commercial ? CustomsSummary(offer.Tribute, offer.TariffPercent) :
                $"{payer} pays {offer.Tribute:0.##} gold {when} under the original terms.", 14);
            if (offer.RenewalOf == 0)
            {
                amount = OptionNumber(body, "Revised gold payment", 30, 1);
                amount.MinValue = offer.Kind == TreatyKind.WhitePeace ? 0 : offer.ExtraGrainLots > 0 ? (1 + offer.ExtraGrainLots) * 4 : .01;
                amount.Step = .01;
                amount.Value = offer.Tribute;
            }
        }
        var tariff = commercial && offer.RenewalOf == 0 ? TariffInput(body, offer.TariffPercent) : null;
        if (offer.SettlementTerms is { } terms) NationText.Paragraph(body, DescribeSettlementTerms(terms), 13);
        var summary = Ui.Text(body, "", 16, Ui.Gold);
        summary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        NationText.Paragraph(body, "All other terms stay the same. Sending replaces the original offer and gives the other side the final decision.", 14, Ui.Muted);
        body.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        var row = Ui.Row(body);
        MenuButton(row, "Back", () => ShowEmbassy(nation));
        Ui.Space(row);
        var send = MenuButton(row, "Send counteroffer", () =>
            ShowEmbassy(nation, Sim.CounterTreaty(0, offer.Id, (int)days.Value, (float)(amount?.Value ?? offer.Tribute),
                (int)(tariff?.Value ?? offer.TariffPercent)).Problem ??
                "Counteroffer sent. Awaiting their decision."), true);
        void RefreshTerms(double _)
        {
            double gold = amount?.Value ?? offer.Tribute;
            int rate = (int)(tariff?.Value ?? offer.TariffPercent);
            send.Disabled = days.Value == offer.Duration && (float)gold == offer.Tribute && rate == offer.TariffPercent;
            summary.Text = send.Disabled ? "Change the terms to make a counteroffer." : offer.Kind switch
            {
                TreatyKind.Tribute or TreatyKind.Vassalage => $"{gold:0.##} gold per day for {days.Value} days · up to {gold * days.Value:0.##} gold",
                TreatyKind.WhitePeace => $"{gold:0.##} gold at signing · {days.Value} days of peace",
                TreatyKind.GrainSupply => $"{6 * (1 + offer.ExtraGrainLots)} food per delivery · {days.Value} days. " + CustomsSummary((float)gold, rate),
                TreatyKind.IronSupply => $"3 iron per delivery · {days.Value} days. " + CustomsSummary((float)gold, rate),
                _ => $"{title} · {days.Value} days"
            };
        }
        days.ValueChanged += RefreshTerms;
        if (amount is not null) amount.ValueChanged += RefreshTerms;
        if (tariff is not null) tariff.ValueChanged += RefreshTerms;
        RefreshTerms(0);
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
        var body = CampaignPanel("Offer terms", 338, specific == TreatyKind.WhitePeace ? 244 : 210);
        var choices = specific is TreatyKind exact ? new[] { exact } : Enum.GetValues<TreatyKind>()
            .Where(k => k is not (TreatyKind.WhitePeace or TreatyKind.GrainRelief) && (k != TreatyKind.FreightAccess || Sim.HasLocalInventories) &&
                (k != TreatyKind.Reintegration || Sim.CanOfferReintegration(0, nation))).ToArray();
        var kinds = new OptionButton();
        foreach (var kind in choices) kinds.AddItem(Simulation.TreatyName(kind), (int)kind);
        kinds.Select(0);
        body.AddChild(kinds);
        var request = new CheckButton { Text = "Ask this country to protect us" };
        body.AddChild(request);
        var duration = OptionNumber(body, "Duration in days", 120, 16);
        var tribute = OptionNumber(body, "Gold payment", 30, 4);
        var paymentLabel = tribute.GetParent().GetChild<Label>(0);
        var lots = OptionNumber(body, "Grain lots · 6 food each", 7, 1);
        var tariff = TariffInput(body, 0);
        var forecast = Ui.Text(body, "", 14, Ui.Muted);
        forecast.AutowrapMode = TextServer.AutowrapMode.WordSmart;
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
            duration.MaxValue = Sim.MaximumTerm(0,kind);
            request.Visible = Simulation.IsProtection(kind);
            bool seek = request.Visible && request.ButtonPressed;
            bool bulk = !Sim.HasLocalInventories && kind == TreatyKind.GrainSupply;
            ((Control)lots.GetParent()).Visible = bulk;
            int quantity = bulk ? (int)lots.Value : 1;
            bool commerce = kind is TreatyKind.GrainSupply or TreatyKind.IronSupply;
            paymentLabel.Text = commerce ? "Quoted price in gold" : "Gold payment";
            ((Control)tariff.GetParent()).Visible = commerce;
            int rate = commerce ? (int)tariff.Value : 0;
            int willingness = (int)Sim.TreatyWillingness(new TreatyOffer { Proposer = seek ? nation : 0, Receiver = seek ? 0 : nation,
                RequestedProtection = seek,
                ExtraGrainLots = quantity - 1, TariffPercent = rate,
                Kind = kind, Duration = (int)duration.Value,
                Tribute = kind is TreatyKind.Tribute or TreatyKind.Vassalage or TreatyKind.WhitePeace || Simulation.IsSupplyTreaty(kind) ? (float)tribute.Value : 0,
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
            if (commerce)
            {
                string goods = kind == TreatyKind.IronSupply ? "3 iron" : $"{6 * quantity} food";
                string delivery = Sim.HasLocalInventories ? "on arrival" : "per day while surplus lasts";
                forecast.Text = Sim.HasLocalInventories && !Sim.CommercialPassage(nation, 0)
                    ? "Grant the seller freight access or accept their request for military access first."
                    : quantity > 1 && Simulation.ShipmentPrice((float)tribute.Value, rate) < 4 * quantity
                        ? $"The seller needs at least {4 * quantity} gold after customs for {goods}."
                        : $"Buy {goods} {delivery} · Willingness {willingness}%.";
                forecast.Text += "\n" + CustomsSummary((float)tribute.Value, rate);
            }
            if (kind == TreatyKind.FreightAccess)
                forecast.Text = "Let this nation deliver commercial shipments along open roads or to a reachable port.";
            if (kind == TreatyKind.WhitePeace)
                forecast.Text = $"Estimated willingness {willingness}%. Your treasury pays reparations once, at signing.";
            ((Control)duration.GetParent()).Visible = kind != TreatyKind.Reintegration;
            ((Control)tribute.GetParent()).Visible = kind is TreatyKind.Tribute or TreatyKind.Vassalage or TreatyKind.WhitePeace || Simulation.IsSupplyTreaty(kind);
            if (Simulation.IsProtection(kind))
                forecast.Text = ProtectionTerms(seek ? nation : 0, seek ? 0 : nation, kind, (float)tribute.Value) +
                    (Sim.MayFight(0, nation) ? " Signing ends the war." : "") + $" Willingness {willingness}%.";
        }
        request.Toggled += _ => Refresh();
        kinds.ItemSelected += _ => Refresh();
        tribute.ValueChanged += _ => Refresh();
        tariff.ValueChanged += _ => Refresh();
        lots.ValueChanged += _ =>
        {
            if (lots.Value > 1) tribute.Value = Math.Max(tribute.Value, lots.Value * 4);
            Refresh();
        };
        Refresh();
        body.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        var actions = Ui.Row(body);
        MenuButton(actions, "Send offer", () =>
        {
            var kind = (TreatyKind)kinds.GetSelectedId();
            var (_, error) = Simulation.IsProtection(kind) && request.ButtonPressed
                ? Sim.RequestProtection(0, nation, kind, (int)duration.Value, (float)tribute.Value)
                : Sim.ProposeTreaty(0, nation, kind, (int)duration.Value,
                kind is TreatyKind.Tribute or TreatyKind.Vassalage or TreatyKind.WhitePeace || Simulation.IsSupplyTreaty(kind) ? (float)tribute.Value : 0, settlementTerms(),
                kind == TreatyKind.GrainSupply && !Sim.HasLocalInventories ? (int)lots.Value : 1,
                kind is TreatyKind.GrainSupply or TreatyKind.IronSupply ? (int)tariff.Value : 0);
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
        var body = CampaignPanel($"Declare war on {Sim.State.Nations[nation].Name}?", 333, 189);
        var broken = Sim.WarPacts(0, nation);
        bool breach = broken.Length > 0;
        if (breach)
            NationText.Paragraph(body, $"You will break {string.Join(" and ", broken.Select(kind => Simulation.TreatyName(kind).ToLowerInvariant()))} terms.", 15, Ui.Red);
        var allies = Sim.KnownDefenders(0, nation);
        Ui.Text(body, allies.Length == 0 ? "No known defence partners" : "Known defence partners", 16, Ui.Gold, true);
        if (Sim.HasReconnaissance)
            NationText.Paragraph(body, "Other nations you have yet to meet may also answer the call.", 14, Ui.Muted);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var records = Ui.Column(scroll, 5);
        records.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foreach (int ally in allies)
        {
            var row = Ui.Row(records, 8);
            NationFlags.Add(row, new Vector2(33, 22), _view.Nations.Flag(ally));
            Ui.Text(row, Sim.State.Nations[ally].Name, 15);
            Ui.Space(row);
            bool protector = Sim.ProtectionOf(nation)?.Proposer == ally;
            Ui.Text(row, protector ? "Protector" : "Defensive alliance", 14, Ui.Muted);
        }
        var goal = new LineEdit { PlaceholderText = "State a war goal", MaxLength = 80 };
        body.AddChild(goal);
        var actions = Ui.Row(body);
        MenuButton(actions, "Cancel", () => ShowEmbassy(nation), true);
        MenuButton(actions, breach ? "Break pact and declare war" : "Declare war", () =>
            ShowEmbassy(nation, Sim.DeclareWar(0, nation, goal.Text, breach) ?? "War declared."));
    }
}
