using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    internal void ShowSettlements()
    {
        if (!_playing) return;
        var body = CampaignPanel("Settlements", 466, 264);
        var head = Ui.Row(body, 9);
        var search = new LineEdit { PlaceholderText = "Find a settlement or nation", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        head.AddChild(search);
        var sort = new OptionButton();
        sort.AddItem("Population");
        sort.AddItem("Name");
        sort.AddItem("Age");
        head.AddChild(sort);
        var history = new CheckButton { Text = "Include archives" };
        head.AddChild(history);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var rows = Ui.Column(scroll, 7);
        rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        void Refresh()
        {
            Ui.Clear(rows);
            var towns = Sim.State.Settlements.Values.Where(t => t.Nation == Sim.ObservationNation || Sim.VisibilityAt(Sim.ObservationNation, t.Center) == Sight.Visible)
                .Where(t => history.ButtonPressed || t.AbandonedDay is null)
                .Where(t => $"{t.Name} {Sim.State.Nations[t.Nation].Name}".Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase));
            towns = sort.Selected switch
            {
                1 => towns.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ThenBy(t => t.Id),
                2 => towns.OrderBy(t => t.FoundedDay).ThenBy(t => t.Id),
                _ => towns.OrderByDescending(t => t.Residents).ThenBy(t => t.Id)
            };
            int shown = 0;
            if (Spectating)
                foreach (var country in Sim.State.Nations)
                {
                    if (country.Expedition is not { } voyage ||
                        Sim.ObservationNation >= 0 && Sim.ObservationNation != country.Id ||
                        !$"{country.Name} Island expedition".Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
                    shown++;
                    var ship = Sim.State.Vessels.GetValueOrDefault(voyage.Ship);
                    var origin = Sim.State.Buildings.GetValueOrDefault(voyage.Origin);
                    string stage = voyage.Returning ? "Returning to harbour" :
                        voyage.House != 0 ? "Building island homes" :
                        voyage.Landing != 0 ? "Establishing a dock" :
                        voyage.Sailed ? "Under sail" :
                        voyage.Settlers.Length != 0 ? "Boarding" : "Gathering supplies";
                    var row = Ui.Row(rows, 9);
                    NationFlags.Add(row, new Vector2(42, 27), _view.Nations.Flag(country.Id));
                    var identity = Ui.Column(row, 3);
                    identity.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                    Ui.Text(identity, "Island expedition", 21, Ui.Gold, true);
                    Ui.Text(identity, $"{country.Name} · {stage}", 14, Ui.Paper);
                    int living = voyage.Settlers.Count(id => Sim.State.Citizens.GetValueOrDefault(id) is { Health: > 0 });
                    string hold = ship is null ? "Awaiting transport" :
                        $"Ship #{ship.Id} · {ship.Hold.Sum():0.#} cargo";
                    Ui.Text(identity, $"{hold} · {living} settlers", 13, Ui.Muted);
                    MenuButton(row, "Locate", () =>
                    {
                        CloseOverlay();
                        Camera.Focus(voyage.Landing != 0 && !voyage.Returning ? voyage.Shore :
                            ship?.Position ?? origin?.Position ?? voyage.Shore);
                    }, true);
                }
            foreach (var town in towns)
            {
                shown++;
                var row = Ui.Row(rows, 9);
                NationFlags.Add(row, new Vector2(42, 27), _view.Nations.Flag(town.Nation));
                var identity = Ui.Column(row, 3);
                identity.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                Ui.Text(identity, town.Name, 21, Ui.Paper, true);
                Ui.Text(identity, $"{Sim.State.Nations[town.Nation].Name} · {town.Tier}" + (town.Capital ? " · Capital" : ""), 13, Ui.Muted);
                if (town.District is { Joined: true } && town.AbandonedDay is int joined)
                    Ui.Text(identity, $"District since {new CampaignDate(joined)}", 13, Ui.Gold);
                else if (town.AbandonedDay is int abandoned)
                    Ui.Text(identity, $"Abandoned {new CampaignDate(abandoned)}", 13, Ui.Red);
                else
                    Ui.Text(identity, $"{town.Residents} residents · {Simulation.SpecialityName(town.Speciality)} · {town.Loyalty:0}% loyalty", 14);
                Ui.Text(identity, $"Founded {new CampaignDate(town.FoundedDay)}", 12, Ui.Muted);
                MenuButton(row, "Details", () => ShowTownDetails(town));
                if (!Spectating && town.Nation == 0 && town.AbandonedDay is null)
                    MenuButton(row, "Rename", () => ShowSettlementName(town));
                MenuButton(row, "Locate", () =>
                {
                    CloseOverlay();
                    Camera.Focus(town.Center);
                }, true);
            }
            if (shown == 0) Ui.Text(rows, "No matching settlements.", 15, Ui.Muted);
        }

        search.TextChanged += _ => Refresh();
        sort.ItemSelected += _ => Refresh();
        history.Toggled += _ => Refresh();
        MenuButton(body, "Return to campaign", CloseOverlay, true);
        Refresh();
    }

    private void ShowTownDetails(Settlement town)
    {
        var body = CampaignPanel(town.Name, 400, 285);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var details = Ui.Column(scroll, 6);
        details.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if (Sim.ObservationNation >= 0 && Sim.ObservationNation != town.Nation)
        {
            Ui.Text(details, $"{town.Tier} · {Sim.State.Nations[town.Nation].Name}", 16);
            if (Sim.VisibilityAt(Sim.ObservationNation, town.Center) == Sight.Visible &&
                Sim.Occupant(town) is int occupyingNation && Sim.KnowsNation(Sim.ObservationNation, occupyingNation))
                Ui.Text(details, $"Under occupation by {Sim.State.Nations[occupyingNation].Name}", 14, Ui.Red);
            if (!Spectating && Sim.InspectSiege(0, town) is { } siege)
            {
                Ui.Text(details, $"Siege · {siege.Days}/3 days held · {siege.Ready} ready", 16, Ui.Gold, true);
                var issues = new List<string>();
                if (siege.Screened > 0) issues.Add($"{siege.Screened} behind defences");
                if (siege.Wounded > 0) issues.Add($"{siege.Wounded} badly wounded");
                if (siege.NeedFood > 0) issues.Add($"{siege.NeedFood} short of food");
                if (issues.Count > 0) NationText.Paragraph(details, string.Join(" · ", issues), 14, Ui.Red);
                if (siege.Days < 3 || siege.Ready < 3)
                    NationText.Paragraph(details, "Keep at least three supplied combat troops within 17 m of the centre. Outnumber defenders by two and keep the approach clear. Three consecutive days secure occupation.", 14);
            }
            int remaining = Spectating ? 0 : Sim.SurrenderCooldown(0, town);
            if (remaining > 0)
            {
                Ui.Text(details, $"Next demand on day {Sim.Day + remaining}", 14, Ui.Muted);
                MenuButton(details, "Review diplomacy", () => ShowEmbassy(town.Nation));
            }
            else if (!Spectating && Sim.SurrenderTerms(0, town.Id) is { } terms)
            {
                NationText.Paragraph(details, DescribeSettlementTerms(terms), 14, Ui.Gold);
                NationText.Paragraph(details, "Acceptance ends the war and demilitarises the town for 12 days. The demand lapses if relief arrives.", 14);
                var note = Ui.Text(details, "", 14, Ui.Muted);
                MenuButton(details, "Demand surrender", () =>
                {
                    // Never submit newly changed ownership terms from an old preview.
                    if (terms != Sim.SurrenderTerms(0, town.Id)) { ShowTownDetails(town); return; }
                    string? issue = Sim.DemandSurrender(0, town.Id);
                    if (issue is null) ShowEmbassy(town.Nation);
                    else note.Text = issue;
                });
            }
            MenuButton(body, "Back", ShowSettlements, true);
            return;
        }
        var rules = Sim.Rules.Settlements;
        MenuButton(details, "Jobs and town history", () => ShowTownRecords(town, town.AbandonedDay != null));
        if (town.District is { } link && Sim.State.Settlements.TryGetValue(link.Hub, out var hub) && hub.Nation == town.Nation)
        {
            if (link.Joined)
            {
                Ui.Text(details, $"District of {hub.Name}", 18, Ui.Gold, true);
                NationText.Paragraph(details, $"The town keeps its name and homes. Local administration returns when at least {rules.ResidentsByTier[0]} residents live here and {rules.CommuteShare:P0} work locally for {rules.LocalWorkDays} days. Progress {link.Days}/{rules.LocalWorkDays} days.", 14);
                MenuButton(details, $"View {hub.Name}", () => ShowTownDetails(hub));
                MenuButton(body, "Back", ShowSettlements, true);
                return;
            }
            NationText.Paragraph(details, $"At least {rules.CommuteShare:P0} of residents commute to {hub.Name}. Administration will transfer after {rules.IntegrationDays} consecutive days. Progress {link.Days}/{rules.IntegrationDays} days.", 14, Ui.Gold);
        }
        foreach (var child in Sim.State.Settlements.Values.Where(t => t.Nation == town.Nation &&
            t.District is { Joined: true } joined && joined.Hub == town.Id))
            MenuButton(details, $"District · {child.Name}", () => ShowTownDetails(child));
        if (!Spectating && town.Nation == 0 && !town.Capital && town.AbandonedDay is null && Sim.Occupant(town) is null &&
            (town.Residents < rules.ResidentsByTier[1] || town.KeepSeparate))
            MenuButton(details, town.KeepSeparate ? "Allow shared administration" : "Keep administration separate", () =>
            {
                if (Sim.SetSeparateAdministration(0, town.Id, !town.KeepSeparate)) ShowTownDetails(town);
            });
        if (town.AbandonedDay is int abandoned)
        {
            Ui.Text(details, $"Abandoned {new CampaignDate(abandoned)}", 16, Ui.Red);
            MenuButton(body, "Back", ShowSettlements, true);
            return;
        }
        if (!Spectating && town.Nation == 0 && Sim.UnderSiege(town))
        {
            var emergencies = Ui.Row(details, 6);
            if (Sim.State.World.LivingPopulation) MenuButton(emergencies, "Civilian evacuation", () => ShowEvacuation(town), true);
            MenuButton(emergencies, "Scorched earth", () => ShowSupplyDenial(town));
        }
        float penalty = Sim.ScorchPenalty(town);
        if (town.Nation == 0 && penalty > 0)
        {
            NationText.Paragraph(details, $"Scorched earth · −{penalty:0.#} loyalty target. Rebuild the lost site to reduce the penalty. It fades over 12 days.", 14, Ui.Red);
            if (!Spectating)
                foreach (var ruin in Sim.State.Ruins.Values.Where(r => r.Scorched && r.Nation == 0 && r.Settlement == town.Id &&
                    r.Day + 12 > Sim.Day && r.RestoredBy == 0 && r.ClearedDay == 0 && Sim.VisibilityAt(0, r.Position) == Sight.Visible))
                    MenuButton(details, $"Review {Sim.Rules.Buildings[ruin.Kind].Name} ruins #{ruin.Id}", () => InspectRuin(ruin));
        }
        if (Sim.State.World.LivingPopulation)
        {
            MenuButton(details, "Residents and loyalty", () => ShowTownLife(town));
            MenuButton(details, "Community life", () => ShowCommunityLearning(town));
        }
        var report = Sim.InspectTown(town);
        NationText.Paragraph(details, $"{town.Tier} · {town.Residents} residents · {report.Households} households · {town.ResidentsEmployed} working", 16);
        string scope = Sim.HasLocalInventories ? "Local food" : "National food";
        string services = report.ServiceSites == 0 ? "No civic or trade services built" :
            $"{report.WorkingServices}/{report.ServiceSites} civic and trade services staffed now";
        NationText.Paragraph(details, $"{scope} {report.FoodDays:0.#} days · {town.Wealth:0.#} gold saved · {services}", 14);
        if (town.Accounts is { } ledger)
        {
            if (ledger.WagesDue > 0)
                NationText.Paragraph(details, $"Last payroll · {ledger.WagesPaid:0.##} of {ledger.WagesDue:0.##} gold paid · {ledger.Tax:0.##} tax · {ledger.WagesPaid - ledger.Tax:0.##} take-home pay",
                    14, ledger.WagesDue - ledger.WagesPaid > .001f ? Ui.Red : Ui.Paper);
            if (Sim.HasLocalInventories)
            {
                static string Goods(SortedDictionary<Resource, float>? cargo) => cargo is null ? "none" :
                    string.Join(", ", cargo.Select(pair => $"{pair.Value:0.#} {pair.Key.ToString().ToLowerInvariant()}"));
                NationText.Paragraph(details, $"Freight yesterday · Imports {Goods(ledger.LastImports)} · Exports {Goods(ledger.LastExports)}", 14, Ui.Muted);
                if (ledger.Incoming is not null || ledger.Outgoing is not null)
                    NationText.Paragraph(details, $"Delivered today · Imports {Goods(ledger.Incoming)} · Exports {Goods(ledger.Outgoing)}", 14, Ui.Green);
            }
        }
        if (!Spectating && town.Nation == 0 && town.AbandonedDay is null && Sim.Occupant(town) is null)
        {
            var row = Ui.Row(details, 8);
            var price = Ui.Cost(Sim.Rules.Buildings[BuildingKind.Farm].Cost);
            var result = NationText.Paragraph(details, "Order one farm near town and send available idle builders.");
            MenuButton(row, $"Order farm and crew  ·  {price}", () => result.Text = Sim.OrderTownFarm(0, town.Id));
        }
        if (town.OccupationDays is 1 or 2 && town.OccupyingNation is not null)
            NationText.Paragraph(details, $"Under siege for {town.OccupationDays} of 3 days. Reinforce the centre or intercept supplies to break the siege.", 14, Ui.Red);
        if (Sim.Occupant(town) is int occupier)
            Ui.Text(details, $"Occupied by {Sim.State.Nations[occupier].Name} · Local production and trade are disrupted", 14, Ui.Red);
        Ui.Text(details, town.CapitalAccess ? "Route to the capital is available" : "No accessible route to the capital", 14,
            town.CapitalAccess ? Ui.Green : Ui.Red);
        Ui.Text(details, Simulation.SpecialityName(town.Speciality), 19, Ui.Gold, true);
        var top = town.Evidence.OrderByDescending(e => e.Value).ThenBy(e => e.Key).Take(3);
        Ui.Text(details, string.Join("   ·   ", top.Select(e => $"{Simulation.SpecialityName(e.Key)} {e.Value:0.#}")), 13, Ui.Muted);
        int wait = Math.Max(0, town.LastSpecialityDay + rules.SpecialityCooldown - Sim.Day);
        NationText.Paragraph(details, $"Staff workplaces, assign gatherers or deliver freight to build a specialisation. A focus needs {rules.SpecialityMinimum:0.#} points and a lead of 0.85. " +
            (wait > 0 ? $"Next review in {wait} days." : "Reviewed daily."), 13, Ui.Muted);
        Ui.Text(details, $"Loyalty {town.Loyalty:0}%", 19, town.Loyalty < 45 ? Ui.Red : Ui.Gold, true);
        Ui.Text(details, "Daily loyalty moves towards 65 plus the factors below.", 13, Ui.Muted);
        var factors = new GridContainer { Columns = 2 };
        factors.AddThemeConstantOverride("h_separation", 24);
        details.AddChild(factors);
        foreach (var (label, delta) in town.LoyaltyFactors)
            Ui.Text(factors, $"{label}  {delta:+0.#;-0.#;0}", 14, delta < 0 ? Ui.Red : Ui.Paper);
        if (town.Labour.Stage != LabourStage.Quiet)
        {
            Ui.Text(details, $"Labour dispute · {town.Labour.Stage}", 18, Ui.Gold, true);
            Ui.Text(details, town.Labour.Grievance, 14, Ui.Muted);
            if (town.Labour.AutonomyRequest is AutonomyPetition petition)
                NationText.Paragraph(details, $"{petition.Name} asks to reserve this town's priority for food. " +
                    $"Current support among working petitioners {petition.Support:P0}.", 14);
            if (!Spectating && town.Nation == 0 && town.Labour.Stage is LabourStage.Petition or LabourStage.Strike)
            {
                var result = Ui.Text(details, "", 13, Ui.Muted);
                MenuButton(details, $"Fund relief · {Sim.ReliefCost(town):0} gold", () =>
                {
                    string? error = Sim.NegotiateLabourRelief(0, town.Id);
                    if (error is null) ShowTownDetails(town);
                    else result.Text = error;
                });
                if (town.Labour.AutonomyRequest is not null)
                    MenuButton(details, "Grant local food charter", () =>
                    {
                        string? error = Sim.GrantFoodCharter(0, town.Id);
                        if (error is null) ShowTownDetails(town);
                        else result.Text = error;
                    });
            }
        }
        if (town.Challenge is CapitalChallenge challenge)
        {
            Ui.Text(details, "Capital leadership challenge", 18, Ui.Gold, true);
            if (challenge.Resolution is string outcome) NationText.Paragraph(details, outcome, 14);
            else
            {
                NationText.Paragraph(details, $"{challenge.Name} has support from {challenge.Support} of {challenge.Electorate} adults. " +
                    $"{challenge.Dissidents} of {challenge.Soldiers} soldiers back the strike. Review on {new CampaignDate(challenge.ReviewDay)}.", 14);
                NationText.Paragraph(details, challenge.CoupRisk ? "A military takeover is likely if the strike continues." :
                    "Sustained civilian support could replace the government with a commonwealth.", 13, Ui.Red);
                if (!Spectating && town.Nation == 0)
                {
                    var warning = Ui.Text(details, "An early ballot replaces the leader and keeps your government.", 13, Ui.Muted);
                    MenuButton(details, "Hold a leadership ballot", () =>
                    {
                        string? error = Sim.CallConfidenceBallot(0, town.Id);
                        if (error is null) ShowTownDetails(town);
                        else warning.Text = error;
                    });
                }
            }
        }
        if (town.Governor is Office office)
        {
            Ui.Text(details, $"Governor {office.Name} #{office.Citizen}", 19, Ui.Gold, true);
            NationText.Paragraph(details, office.Reason, 14);
            Ui.Text(details, $"In office since {new CampaignDate(office.SinceDay)}" +
                (office.NextDay == 0 ? " · No fixed term" : $" · Next term {new CampaignDate(office.NextDay)}"), 14, Ui.Muted);
            var policy = new OptionButton { Disabled = Spectating || town.Nation != 0 || town.FoodCharterDay > 0 };
            foreach (var priority in Enum.GetValues<LocalPriority>())
                policy.AddItem(priority == LocalPriority.PublicWorks ? "Public works" : priority.ToString());
            policy.Select((int)town.Priority);
            details.AddChild(policy);
            var effects = Ui.Text(details, "", 14, Ui.Muted);
            void Explain()
            {
                effects.Text = Sim.Rules.Settlements.Priorities.TryGetValue(town.Priority, out var modifiers)
                    ? string.Join("  ·  ", modifiers.Select(e => $"{e.Key} {e.Value:+0%;-0%} in this settlement"))
                    : "No governor priority modifiers.";
            }
            Explain();
            policy.ItemSelected += item =>
            {
                Sim.SetLocalPriority(town.Nation, town.Id, (LocalPriority)item);
                Explain();
            };
        }
        else
            NationText.Paragraph(details, town.Tier < SettlementTier.Town
                ? $"A governor takes office at town rank. Maintain {rules.ResidentsByTier[(int)SettlementTier.Town]} residents for {rules.TierDays} days."
                : "Office vacant. An eligible local adult is needed at the next review.", 14, Ui.Muted);
        if (town.FoodCharterDay > 0)
            NationText.Paragraph(details, $"Local food charter since {new CampaignDate(town.FoodCharterDay)}. The town keeps its food priority.", 14, Ui.Gold);
        if (town.Movement is RegionalMovement movement)
        {
            Ui.Text(details, $"Regional movement · {movement.Stage}", 18, Ui.Gold, true);
            NationText.Paragraph(details, $"{movement.Name} represents {movement.VotesFor} of {movement.Electorate} residents of voting age.", 14);
            if (movement.Stage == MovementStage.Referendum && town.Nation == 0 && !Spectating && Sim.HasDiplomacy)
            {
                var (frontier, remainder) = Sim.ForecastIndependence(town);
                Ui.Text(details, "Food after independence", 16, Ui.Gold, true);
                void Supply(string label, RegionalFood food)
                {
                    string warning = food.Supplied ? "" : " · Food risk";
                    string land = food.Fields switch { 0 => "No farmland", 1 => "1 farm or pasture", _ => $"{food.Fields} farms or pastures" };
                    NationText.Paragraph(details, $"{label} · Population {food.Population} · {food.Stock:0.#} food · " +
                        $"{food.Days:0.0} days · {land}{warning}", 14, food.Supplied ? Ui.Paper : Ui.Red);
                }
                Supply("New state", frontier);
                Supply("Remaining nation", remainder);
                NationText.Paragraph(details, "Aim for three days of food on each side, or half a day with farmland. " +
                    "The new state must negotiate its own imports.", 13, Ui.Muted);
                var status = Ui.Text(details, "", 13, Ui.Red);
                MenuButton(details, "Recognise independence", () =>
                {
                    string? problem = Sim.RecogniseIndependence(0, town.Id);
                    if (problem is null) ShowTownDetails(town);
                    else status.Text = problem;
                });
                MenuButton(details, "Reject the referendum", () =>
                {
                    if (Sim.RejectIndependence(0, town.Id)) ShowTownDetails(town);
                });
                var consequences = NationText.Paragraph(details, "Rejection gives the government five days to restore support. A local garrison can back secession.", 13);
                // Wait for wrapped labels to acquire their final heights before scrolling.
                GetTree().ProcessFrame += FocusVote;
                void FocusVote()
                {
                    GetTree().ProcessFrame -= FocusVote;
                    if (IsInstanceValid(consequences) && consequences.IsVisibleInTree())
                        scroll.CallDeferred(ScrollContainer.MethodName.EnsureControlVisible, consequences);
                }
            }
        }
        if (Sim.State.World.LivingPopulation)
        {
            var locals = Sim.State.Citizens.Values.Where(person => person.Health > 0 && person.Nation == town.Nation &&
                Sim.State.Buildings.TryGetValue(person.Home, out var home) && home.Settlement == town.Id).ToArray();
            Ui.Text(details, "Community", 18, Ui.Gold, true);
            ShowBreakdown(locals);
            if (town.LastGathering is { } session && session.Nation == town.Nation)
            {
                string topic = session.Speaker is { } guest ? $" · {Simulation.BeliefName(guest)}" : "";
                NationText.Paragraph(details, $"Day {session.Day} · {Simulation.ProgrammeName(session.Programme)}{topic} · " +
                    $"{session.Learners} learning {session.Language} · {session.Served} served food · +{session.Support:0} support for the following day", 13);
            }
            if (town.Nation == 0 && !Spectating && Sim.Occupant(town) is null)
            {
                NationText.Paragraph(details, "A staffed meeting house holds one daily gathering. A forum builds support. Classes speed up language learning. Shared meals use up to two meals for four neighbours. Guest speakers rotate between groups and attendance is voluntary.", 13);
                var options = Ui.Row(details);
                foreach (var programme in Enum.GetValues<CommunityProgramme>())
                {
                    if (programme == CommunityProgramme.SharedMeals) options = Ui.Row(details);
                    MenuButton(options, Simulation.ProgrammeName(programme), () =>
                    {
                        if (Sim.SetCommunityProgramme(0, town.Id, programme)) ShowTownDetails(town);
                    }, town.Programme == programme);
                }
            }
            Ui.Text(details, "Across the nation", 16, Ui.Gold, true);
            ShowBreakdown(Sim.State.Citizens.Values.Where(p => p.Health > 0 && p.Nation == town.Nation).ToArray());
            int changes = 0, local = 0;
            for (int i = Sim.State.History.Count - 1; i >= 0; i--)
            {
                var entry = Sim.State.History[i];
                if (entry.Day <= Sim.Day - CampaignDate.DaysPerYear) break;
                if (entry.Nation != town.Nation || entry.Kind != HistoricalEventKind.Community) continue;
                changes++;
                if (entry.Related == town.Id && ++local <= 3)
                    NationText.Paragraph(details, $"Day {entry.Day} · {entry.Name} · {entry.Cause}", 13);
            }
            NationText.Paragraph(details, $"Identity and affiliation changes in the past 24 days · {local} local · {changes} nationwide", 13);

            void ShowBreakdown(Citizen[] people)
            {
                NationText.Paragraph(details, $"Origins · {string.Join(", ", people.GroupBy(p => p.Culture)
                    .OrderBy(group => group.Key).Select(group => $"{group.Key} {group.Count()}"))}", 13);
                NationText.Paragraph(details, $"Beliefs · {string.Join(", ", people.GroupBy(p => p.Belief)
                    .OrderBy(group => group.Key).Select(group => $"{Simulation.BeliefName(group.Key)} {group.Count()}"))}", 13);
                int plural = people.Count(p => p.CommunityCulture is not null);
                if (plural > 0) NationText.Paragraph(details, $"{plural} residents also identify with a local culture.", 13);
            }
        }
        MenuButton(body, "Back", ShowSettlements, true);
    }

    private void ShowSettlementName(Settlement town)
    {
        var body = CampaignPanel("Rename settlement", 238, 102);
        var entry = new LineEdit { Text = town.Name, MaxLength = 36 };
        body.AddChild(entry);
        var status = Ui.Text(body, "", 13, Ui.Red);
        void SaveName()
        {
            if (Sim.RenameSettlement(0, town.Id, entry.Text)) ShowSettlements();
            else status.Text = "Enter a name that no other settlement in your nation uses.";
        }
        var buttons = Ui.Row(body);
        MenuButton(buttons, "Rename", SaveName, true);
        MenuButton(buttons, "Back", ShowSettlements);
        entry.TextSubmitted += _ => SaveName();
        entry.GrabFocus();
        entry.SelectAll();
    }
}

internal sealed class SettlementMarkers(Node3D root, Landscape land, Simulation simulation, NationVisuals visuals)
{
    // At world scale, long names can span the gap between neighbours.
    // Use the fixed start spacing rather than moving labels as armies pass.
    private readonly float _capitalSpan = .76f * simulation.Terrain.Capitals
        .SelectMany(a => simulation.Terrain.Capitals.Where(b => b != a).Select(a.DistanceTo))
        .DefaultIfEmpty(simulation.Terrain.Half).Min();
    private readonly Dictionary<int, Label3D> _signs = [];
    private readonly List<Label3D> _standards = [];
    private int _observer = -2;
    private long _tick = -1;
    private float _scale;
    private bool _strategic;
    private int _revision = -1;

    public void Update(float metresPerPixel, bool strategic)
    {
        int revision = simulation.SettlementRevision + simulation.SightRevision;
        float scale = strategic ? Math.Max(.024f, metresPerPixel * .44f) : .024f;
        if (_revision == revision && _observer == simulation.ObservationNation && _strategic == strategic &&
            Math.Abs(_scale - scale) < .002f && (!strategic || _tick == simulation.Tick)) return;
        _scale = scale;
        _tick = simulation.Tick;
        _observer = simulation.ObservationNation;
        _strategic = strategic;
        _revision = revision;
        foreach (var pair in _signs)
            if (!simulation.State.Settlements.ContainsKey(pair.Key)) pair.Value.Visible = false;
        foreach (var town in simulation.State.Settlements.Values)
        {
            if (!_signs.TryGetValue(town.Id, out var sign))
            {
                sign = new Label3D
                {
                    FontSize = town.Capital ? 44 : 32,
                    PixelSize = .024f, OutlineSize = 10, OutlineModulate = new Color("#172126"),
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                    NoDepthTest = true
                };
                root.AddChild(sign);
                _signs.Add(town.Id, sign);
            }
            bool internalView = _observer < 0 || town.Nation == _observer;
            string? district = strategic && internalView && town.District is { Joined: true } link &&
                simulation.State.Settlements.TryGetValue(link.Hub, out var hub) && hub.Nation == town.Nation ? hub.Name : null;
            sign.Visible = district is not null || town.AbandonedDay is null &&
                (internalView || simulation.VisibilityAt(_observer, town.Center) == Sight.Visible);
            sign.Position = land.Ground(town.Center, town.Capital ? 14.6f : 4.2f + (int)town.Tier * .7f);
            sign.Modulate = strategic ? visuals.Color(town.Nation).Lightened(.12f) : visuals.Color(town.Nation);
            bool overview = strategic && town.Capital;
            sign.OutlineSize = overview ? 14 : 10;
            sign.PixelSize = overview ? Math.Min(scale, Math.Max(metresPerPixel * .32f, _capitalSpan / 250)) : scale;
            sign.AutowrapMode = overview ? TextServer.AutowrapMode.Word : TextServer.AutowrapMode.Off;
            if (overview) sign.Width = Math.Clamp(_capitalSpan / sign.PixelSize, 215, 880);
            sign.Text = district is not null ? $"{town.Name}  →  {district}" :
                town.Capital ? town.Name.ToUpperInvariant() : $"{town.Name}  ·  {town.Tier}";
        }
        int used = 0;
        if (strategic)
        {
            foreach (var company in simulation.State.Companies.Values)
            {
                if (company.Archived) continue;
                int visible = 0;
                var centre = new Point(0, 0);
                foreach (int id in company.Members)
                {
                    if (!simulation.State.Citizens.TryGetValue(id, out var member) || member.Embarked != 0 ||
                        member.Health <= 0 || !simulation.CanSeeCitizen(_observer, member)) continue;
                    centre += member.Position;
                    visible++;
                }
                if (visible == 0) continue;
                if (used == _standards.Count)
                {
                    var label = new Label3D { Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                        NoDepthTest = true, FontSize = 32, OutlineSize = 12, OutlineModulate = new Color("#101820") };
                    root.AddChild(label);
                    _standards.Add(label);
                }
                var standard = _standards[used++];
                standard.Position = land.Ground(centre * (1f / visible), 4);
                standard.Modulate = visuals.Color(company.Nation).Lightened(.18f);
                standard.PixelSize = scale;
                standard.Text = $"◆  {visible}";
                standard.Visible = true;
            }
        }
        for (int i = used; i < _standards.Count; i++) _standards[i].Visible = false;
    }
}
