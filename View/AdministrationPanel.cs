using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private readonly HashSet<string> _readAlerts = new(StringComparer.Ordinal);
    private int _alertDay = -1;

    private string ProjectProgress(Building site, ILookup<int, Citizen>? supplyBySite = null)
    {
        int crew = Sim.Builders(site);
        var details = new List<string>();
        if (crew > 0) details.Add($"{crew} builders");
        else if (site.BlockAutomaticCrew) details.Add("Manual crew only");
        else if (!site.Complete && !Sim.CanAutoStaff(site)) details.Add("Assign a crew");
        else details.Add("Waiting for builders");
        if (Sim.HasLocalInventories && !site.Complete && site.Progress == 0)
            foreach (var (resource, amount) in Sim.Rules.Buildings[site.Kind].Cost)
            {
                if (resource == Resource.Gold) continue;
                float required = amount - Sim.ConstructionMaterials(site, resource);
                if (required <= .001f) continue;
                float incoming = (supplyBySite?[site.Id] ?? Sim.State.Citizens.Values).Where(person => person.Health > 0 &&
                    person.Supply is { } trip && trip.Site == site.Id && trip.Material == resource)
                    .Sum(person => person.Supply!.Collected ? person.Cargo : person.Supply.Quantity);
                details.Add($"{required:0.#} {resource} needed ({incoming:0.#} assigned)");
            }
        return string.Join(" · ", details);
    }
    private VBoxContainer AdministrationRows(Control body)
    {
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        body.AddChild(scroll);
        var rows = Ui.Column(scroll, 8);
        rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return rows;
    }

    internal void ShowOverview()
    {
        if (!_playing || Spectating) return;
        var nation = Sim.State.Nations[0];
        if (_alertDay != Sim.Day) _readAlerts.Clear();
        _alertDay = Sim.Day;
        var body = CampaignPanel("National overview", 500, 329);
        var actions = Ui.Row(body, 6);
        MenuButton(actions, "Automation", ShowAutomation, true);
        MenuButton(actions, "All items", ShowAllItems);
        MenuButton(actions, "Workforce", () => ShowWorkforce());
        MenuButton(actions, "Housing", ShowHousing);
        MenuButton(actions, "Companies", ShowCompanies);
        MenuButton(actions, "Chronicle", ShowChronicle);
        if (Sim.HasLocalInventories) MenuButton(actions, "Freight", ShowFreight);
        foreach (var action in actions.GetChildren().OfType<Button>())
            action.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var people = Sim.State.Citizens.Values.Where(person => person.Nation == 0 && person.Health > 0).ToArray();
        var military = people.Where(person => person.Unit is not null).ToArray();
        float upkeep = military.Sum(person => Sim.Rules.Units[person.Unit!.Value].Upkeep) * Sim.Policy(0).Factor(NationEffect.Upkeep);
        var metrics = Ui.Row(body,8);
        void Metric(string icon, string heading, string value, string detail, bool warn = false)
        {
            var box = Ui.Inset(metrics, warn ? new("#432b2b") : new("#193035"), 12,9);
            box.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var block = Ui.Column(box,2);
            var caption = Ui.Row(block,7);
            Heraldry.Mark(caption, icon, 19);
            Ui.Caption(caption,heading,warn ? Ui.Red : Ui.Gold);
            var number = Ui.Text(block,value,21);
            Ui.Emphasize(number);
            Ui.Text(block,detail,14,warn ? Ui.Paper : Ui.Muted);
        }
        bool completedDay = Sim.Day > 1;
        int beds = Sim.Beds(0), idle = Sim.IdleWorkers(0).Count();
        Metric("home","HOUSING",$"{people.Length:N0} / {beds:N0} beds",
            $"{nation.BirthProgress:P0} toward next birth",people.Length > beds);
        Metric("crew","POPULATION",$"{people.Length:N0} residents",$"{idle:N0} idle workers");
        Metric("Food","FOOD RESERVE",$"{Sim.FoodDays(0,people.Length):0.#} days",
            Sim.HasFood && completedDay ? $"{nation.MealCoverage:P0} of last meal served" : "At standard meals",
            Sim.HasFood && completedDay && nation.MealCoverage < .99f);
        Metric("sword","MILITARY",$"{military.Length:N0} enlisted",$"{upkeep:0.#} gold upkeep tomorrow");
        var tools = Ui.Row(body, 6);
        var search = new LineEdit { PlaceholderText = "Search names, resources, causes or severity", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        tools.AddChild(search);
        var warnings = new CheckButton { Text = "Alerts only" };
        tools.AddChild(warnings);
        var sort = new OptionButton();
        sort.AddItem("Urgency");
        sort.AddItem("Name");
        tools.AddChild(sort);
        var unread = new CheckButton { Text = "Unread alerts" };
        tools.AddChild(unread);
        var rows = AdministrationRows(body);
        rows.AddThemeConstantOverride("separation",3);
        var scroll = rows.GetParent<ScrollContainer>();
        scroll.Name = "ReportList";
        scroll.FollowFocus = true;
        const int pageSize = 24;
        int page = 0;
        var entries = new List<(string Text, int Severity, string Action, Action? Open)>();
        var footer = Ui.Row(body, 6);
        var matches = entries.ToArray();
        var controls = new List<(PanelContainer Row, Label Label, Button Read, Button Open)>(pageSize);
        Button previous = null!, next = null!, acknowledge = null!;
        var counter = Ui.Text(footer, "", 14, Ui.Muted);
        counter.Name = "ReportCount";
        counter.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        acknowledge = MenuButton(footer, "Read page", () =>
        {
            foreach (var item in matches.Skip(page * pageSize).Take(pageSize))
                if (item.Severity > 0) _readAlerts.Add(item.Text);
            Refresh();
        });
        previous = MenuButton(footer, "Previous", () => { page--; Refresh(false); });
        next = MenuButton(footer, "Next", () => { page++; Refresh(false); });
        MenuButton(footer, "Return to campaign", CloseOverlay);
        var deaths = Sim.KnownHistory(0).Where(e => e.Nation == 0 && e.Kind == HistoricalEventKind.Death).ToArray();
        foreach (var war in Sim.State.Wars.Values.Where(w => w.Ended == null && w.Defenders.Count > 1 &&
                     (w.Attackers.Contains(0) || w.Defenders.Contains(0))))
        {
            int rival = war.Declarer == 0 ? war.Defender : war.Declarer;
            if (!Sim.KnowsNation(0, rival)) continue;
            string role = war.Declarer == 0 ? "Attacking" : war.Defender == 0 ? "Defending" : "Called to defend an ally";
            entries.Add(($"War #{war.Id} · {role} · {war.Goal}", 2, "War details", () => ShowEmbassy(rival)));
        }
        if (Sim.Standing(0).Status is NationStatus.Displaced or NationStatus.Exiled or NationStatus.Occupied && nation.Leader != null)
            entries.Add(("Government displaced · Review a safe seat and its construction needs", 3, "Restore seat", () => ShowCapitalRecovery()));
        var journeys = Sim.HouseholdJourneys(0);
        if (journeys.Length > 0)
        {
            int blocked = journeys.Count(j => j.Problem != null);
            int low = journeys.Count(j => j.MinimumDays is < 1);
            entries.Add(($"Household journeys · {journeys.Sum(j => j.Travellers.Length)} travellers · {blocked} households need help · {low} low on food",
                low > 0 ? 3 : blocked > 0 ? 2 : 0, "Journeys", () => ShowJourneys()));
        }
        int sheltered = Sim.ShelteredHouseholds(0).Length;
        if (sheltered > 0)
            entries.Add(($"Sheltered households  ·  {sheltered}   Review safe journeys home", 2, "Return home", () => ShowHomecomings()));
        if (Sim.State.World.LivingPopulation)
            foreach (var town in Sim.State.Settlements.Values.Where(t => t.Nation == 0 && Sim.UnderSiege(t)))
                entries.Add(($"{town.Name} #{town.Id} · Under siege · Review civilian evacuation", 3, "Evacuate", () => ShowEvacuation(town)));
        if (Sim.State.World.LivingPopulation)
            foreach (var town in Sim.State.Settlements.Values.Where(t => t.Nation == 0 && t.AbandonedDay is null &&
                t.Life is { Nation: 0, Days.Count: > 0 }))
            {
                var last = town.Life!.Days[^1];
                if (last.ShortMeals > 0 || last.Loyalty < 45)
                    entries.Add(($"{town.Name} #{town.Id} · {last.ShortMeals} short meals · {last.Loyalty:0.#}% loyalty · {last.Concern}",
                        last.ShortMeals > 0 ? 2 : 1, "Town history", () => ShowTownLife(town)));
            }
        string meals = completedDay ? $"Last completed day · meals served {nation.MealCoverage:P0}" : "Meals served · First report pending";
        entries.Add(($"{meals} · {deaths.Length} recorded deaths in the campaign",
            completedDay && nation.MealCoverage < .99f ? 2 : 0, "Towns", ShowSettlements));
        string harvest = nation.LastHarvest is float foodGathered ? $"{foodGathered:0.#} last day" : "First report pending";
        entries.Add(($"Food harvested from farms and pastures · {harvest} · {nation.HarvestToday:0.#} today, including loads in transit",
            0, "Towns", ShowSettlements));
        if (nation.MissedPay is { } missed)
            foreach (var job in missed.GroupBy(item => (item.Job, item.Upkeep)))
            {
                string title = $"{job.Key.Job} · missed {(job.Key.Upkeep ? "upkeep" : "wages")}";
                entries.Add(($"{title} · {job.Count()} affected · {job.Sum(item => item.Amount):0.00} gold short",
                    2, "View names", () => ShowMissedPay(title, job.ToArray())));
            }
        foreach (var resource in Enum.GetValues<Resource>())
        {
            int index = (int)resource;
            float balance = nation.Production[index] - nation.Consumption[index];
            float amount = nation.Amount(resource);
            if (amount == 0 && nation.Production[index] == 0 && nation.Consumption[index] == 0 &&
                resource is not (Resource.Food or Resource.Gold)) continue;
            string forecast = completedDay ? $"3-day projection {amount + balance * 3:0.#}" : "Projection pending";
            string flows = completedDay ? $"last day +{nation.Production[index]:0.#} −{nation.Consumption[index]:0.#}" : "First day";
            entries.Add(($"{resource} · {amount:0.#} national · {flows} · {forecast}",
                completedDay && amount + balance * 3 < 0 ? 2 : 0, "Trace", () => ShowSupplyTrace(0, resource, ShowOverview)));
        }
        foreach (var force in Sim.State.Companies.Values.Where(force => !force.Archived && force.Nation == 0))
        {
            int risk = Sim.HasLocalInventories ? Sim.HungryMembers(force) : 0;
            string food = Sim.HasLocalInventories ? $" · {risk} with less than a day of food" : "";
            if (Sim.HasLocalInventories && Sim.InspectEquipment(force) is var kit && kit.Empty + kit.Worn > 0)
                entries.Add(($"{force.Name} #{force.Id} · Empty quivers {kit.Empty} · Worn kits {kit.Worn}", 1, "Supply", () => ShowCompanySupply(force)));
            entries.Add(($"{force.Name} #{force.Id} · Casualties {force.Casualties}{food}", risk > 0 ? 2 : 0, "Company",
                () => { if (Sim.HasLocalInventories) ShowCompanySupply(force); else ManageCompany(force); }));
        }
        if (Sim.HasLocalInventories)
            foreach (var soldier in military.Where(p => Sim.NeedsPersonalSupply(0, p)))
                entries.Add(($"{soldier.PersonalName} #{soldier.Id} · {Simulation.UnitName(soldier.Unit!.Value)} · " +
                    $"Low rations · {soldier.ShortMeals} short meals", 2, "Find food", () => ShowPersonalSupply([soldier], ShowOverview)));
        var supplyBySite = Sim.HasLocalInventories ? people.Where(p => p.Supply is not null)
            .ToLookup(p => p.Supply!.Site) : null;
        foreach (var site in Sim.State.Buildings.Values.Where(b => b.Nation == 0 && b.Health > 0))
        {
            if (Simulation.NeedsConstruction(site))
                entries.Add(($"{Sim.Rules.Buildings[site.Kind].Name} #{site.Id} · {ProjectProgress(site, supplyBySite)}",
                    Sim.Builders(site) == 0 ? 1 : 0, "Staffing", () => ShowStaffing(site)));
            if (!Sim.HasLocalInventories || Sim.DepotCapacity(site, Resource.Food) <= 0) continue;
            entries.Add(($"{Sim.SettlementOf(site)?.Name} · {Sim.Rules.Buildings[site.Kind].Name} #{site.Id} · " +
                $"{Sim.LocalStock(site, Resource.Food):0.#} food stored locally", 0, "Locate", () => Locate(site)));
        }
        foreach (var occupation in people.GroupBy(Sim.Occupation).OrderByDescending(group => group.Count()))
            entries.Add(($"{occupation.Key} · {occupation.Count()}", 0, "View people",
                () => ShowWorkforce(occupation: occupation.Key)));
        foreach (var group in deaths.GroupBy(entry => entry.Cause))
            entries.Add(($"{group.Key} · {group.Count()} recorded deaths · latest {group.Last().Name}", 0, "Biography", () => ShowBiography(group.Last().Subject)));
        static string Report(string text, int severity) => severity switch
        {
            >= 3 => $"Urgent · {text}",
            2 => $"Warning · {text}",
            1 => $"Notice · {text}",
            _ => text
        };
        void Refresh(bool filter = true, bool keepPosition = false)
        {
            int previousPage = page;
            if (filter)
            {
                string query = search.Text.Trim().Normalize();
                matches = entries.Where(entry => (!warnings.ButtonPressed || entry.Severity > 0) &&
                    (!unread.ButtonPressed || entry.Severity > 0 && !_readAlerts.Contains(entry.Text)) &&
                    (query.Length == 0 || Report(entry.Text, entry.Severity).Normalize().Contains(query, StringComparison.OrdinalIgnoreCase)))
                    .OrderByDescending(entry => sort.Selected == 0 ? entry.Severity : 0)
                    .ThenBy(entry => entry.Text, StringComparer.OrdinalIgnoreCase).ToArray();
            }
            int pages = Math.Max(1, (matches.Length + pageSize - 1) / pageSize);
            page = Math.Clamp(page, 0, pages - 1);
            if (!keepPosition || page != previousPage) scroll.ScrollVertical = 0;
            previous.Disabled = page == 0;
            next.Disabled = page + 1 >= pages;
            counter.Text = matches.Length switch
            {
                0 => "No matching reports",
                1 => "1 report · page 1 of 1",
                _ => $"{matches.Length} reports · page {page + 1} of {pages}"
            };
            int start = page * pageSize, count = Math.Min(pageSize, matches.Length - start);
            acknowledge.Disabled = true;
            // Keep one page of controls. Callbacks resolve the current page and
            // filtered index at click time, never a stale company or project.
            while (controls.Count < count)
            {
                int slot = controls.Count;
                var strip = Ui.Inset(rows,slot % 2 == 0 ? new("#14272b") : new("#192e32"),10,5);
                var row = Ui.Row(strip, 8);
                var label = Ui.Text(row, "", 15);
                label.VerticalAlignment = VerticalAlignment.Center;
                label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                var read = MenuButton(row, "Acknowledge", () =>
                {
                    string text = matches[page * pageSize + slot].Text;
                    if (!_readAlerts.Add(text)) _readAlerts.Remove(text);
                    Refresh(keepPosition: true);
                });
                var open = MenuButton(row, "View", () => matches[page * pageSize + slot].Open?.Invoke());
                open.CustomMinimumSize = new(110,30);
                Ui.Quiet(read);
                controls.Add((strip, label, read, open));
            }
            for (int slot = 0; slot < controls.Count; slot++)
            {
                var row = controls[slot];
                row.Row.Visible = slot < count;
                if (slot >= count) continue;
                var item = matches[start + slot];
                row.Label.Text = Report(item.Text, item.Severity);
                row.Label.AddThemeColorOverride("font_color", item.Severity >= 2 ? Ui.Red : item.Severity == 1 ? Ui.Gold : Ui.Paper);
                row.Read.Visible = item.Severity > 0;
                bool read = _readAlerts.Contains(item.Text);
                row.Read.Text = read ? "Mark unread" : "Acknowledge";
                if (!read && item.Severity > 0) acknowledge.Disabled = false;
                row.Open.Visible = item.Open is not null;
                row.Open.Text = item.Action;
            }
        }
        void Restart() { page = 0; Refresh(); }
        search.TextChanged += _ => Restart();
        warnings.Toggled += _ => Restart();
        unread.Toggled += _ => Restart();
        sort.ItemSelected += _ => Restart();
        Refresh();
    }

    private void ShowMissedPay(string title, PayShortfall[] people, int page = 0)
    {
        const int pageSize = 24;
        var body = CampaignPanel(title, 340, 234);
        var controls = Ui.Row(body, 8);
        MenuButton(controls, "Overview", ShowOverview);
        if (page > 0) MenuButton(controls, "Previous", () => ShowMissedPay(title, people, page - 1));
        if ((page + 1) * pageSize < people.Length)
            MenuButton(controls, "Next", () => ShowMissedPay(title, people, page + 1));
        Ui.Text(controls, $"Page {page + 1} of {(people.Length + pageSize - 1) / pageSize}", 14, Ui.Muted);
        var rows = AdministrationRows(body);
        foreach (var item in people.Skip(page * pageSize).Take(pageSize))
            MenuButton(rows, $"{item.Name} · #{item.Person} · {item.Amount:0.00} gold unpaid", () => ShowBiography(item.Person));
    }

    private void Locate(Building site)
    {
        CloseOverlay();
        FocusSite(site.Id);
    }

    private void ShowAutomation()
    {
        if (Spectating) return;
        var nation = Sim.State.Nations[0];
        var admin = nation.Administration;
        var body = CampaignPanel("Automation", 374, 245);
        var header = Ui.Row(body, 6);
        MenuButton(header, admin.Paused ? "Resume automation" : "Pause automation", () =>
        {
            Sim.SetAdministrationPause(0, !admin.Paused);
            ShowAutomation();
        });
        var search = new LineEdit { PlaceholderText = "Find a task, site or town", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        header.AddChild(search);
        MenuButton(header, "Workforce", () => ShowWorkforce());
        var district = FreightPicker(body, "Settlement");
        district.Name = "AutomationTown";
        district.AddItem("All towns and national settings", 0);
        var projects = new CheckButton { Text = "Only construction and repairs" };
        body.AddChild(projects);
        Ui.Text(body, $"Select workers and press {Shortcut(WorldAction.Release)} to return them to automatic assignments.", 14, Ui.Muted);
        if (admin.LastAction.Length > 0) Ui.Text(body, admin.LastAction, 14, Ui.Gold);
        var rows = AdministrationRows(body);
        var filters = new List<(Control Row, string Key, int Town, bool Project)>();
        int currentTown = 0;
        var refreshShelter = new List<Action>();
        void Option(string title, bool state, Action<bool> apply, bool shelter = false, string tip = "")
        {
            var option = new CheckButton { Text = title, ButtonPressed = state, TooltipText = tip };
            option.Toggled += enabled =>
            {
                apply(enabled);
                if (shelter) refreshShelter.ForEach(refresh => refresh());
                else if (!enabled) Sim.ReconcileWorkforce(0);
            };
            rows.AddChild(option);
            filters.Add((option, title, currentTown, false));
        }
        Option("Auto housing", nation.ConstructionAutomation, enabled => Sim.SetConstructionAutomation(0, enabled));
        if (Sim.State.World.LivingPopulation && Sim.HasDiplomacy)
        {
            Option("Evacuate besieged households to domestic shelter", admin.EvacuateFamilies, enabled => admin.EvacuateFamilies = enabled, shelter: true);
            Option("Return sheltered households to recovered towns", admin.ReturnFamilies, enabled => admin.ReturnFamilies = enabled, shelter: true);
            var hint = Ui.Text(rows, "Domestic trips may use an idle, empty troop transport. Returns begin after three days. Foreign moves need your order. Essential crews stay at work.", 14, Ui.Muted);
            hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            filters.Add((hint, "evacuate shelter return households", 0, false));
        }
        Option("Auto work · staff my construction", nation.StaffManualConstruction, enabled => Sim.SetManualConstructionStaffing(0, enabled),
            tip: "Send free workers to your unfinished sites and ordered upgrades. Existing manual jobs and worker reserves are protected.");
        Option("Repair damaged buildings", admin.Repair, enabled => admin.Repair = enabled);
        Option("Automatically staff service and industry jobs", admin.AllocateJobs, enabled => admin.AllocateJobs = enabled,
            tip: "Fill service, teaching, manufacturing and processing positions. Manual assignments still work when this is off.");
        Option("Gather at lumber camps, quarries and mines", admin.Gather, enabled => admin.Gather = enabled);
        Option("Automatically staff food production", admin.ProduceFood, enabled => admin.ProduceFood = enabled,
            tip: "Staff hunting and gathering camps, farms and pastures. Fishing grounds and mobile crews use Food & Agriculture automation. Right-click to assign manually even when automation is off.");
        Option("Prioritise farming after missed meals", admin.EmergencyFood, enabled => admin.EmergencyFood = enabled);
        Option("Permit company reinforcement orders", admin.Reinforce, enabled => admin.Reinforce = enabled);
        Option("Train requested recruits at barracks", admin.Recruit, enabled => admin.Recruit = enabled);
        if (Sim.HasLocalInventories)
            Option("Supply companies and let idle recruits fetch food", admin.Supply, enabled => Sim.SetSupplyPermission(0, enabled));
        Option("Permit company defensive orders", admin.AllowDefensiveOrders, enabled => admin.AllowDefensiveOrders = enabled);
        var free = AddLimit(rows, "Free worker reserve", admin.FreeWorkers, 200, value => admin.FreeWorkers = value, true);
        var builders = AddLimit(rows, "Dedicated builders", admin.DedicatedBuilders, 200, value => admin.DedicatedBuilders = value, true);
        filters.Add(((Control)free.GetParent(), "Free worker reserve", 0, false));
        filters.Add(((Control)builders.GetParent(), "Dedicated builders", 0, false));
        if (Sim.HasDiplomacy)
        {
            var partners = Sim.State.Nations.Where(other => other.Id != 0 && Sim.KnowsNation(0, other.Id)).ToArray();
            foreach (var kind in new[] { TreatyKind.GrainSupply, TreatyKind.NonAggression })
            {
                var row = Ui.Row(rows, 5);
                filters.Add((row, "Trade diplomacy " + Simulation.TreatyName(kind), 0, false));
                if (admin.Mandates.TryGetValue(kind, out var pending))
                {
                    Ui.Text(row, $"{Simulation.TreatyName(kind)} · {Sim.State.Nations[pending.Partner].Name} · expires day {pending.Deadline}", 14);
                    MenuButton(row, "Revoke authority", () => { admin.Mandates.Remove(kind); ShowAutomation(); });
                    continue;
                }
                var partner = FreightPicker(row, Simulation.TreatyName(kind));
                foreach (var candidate in partners) partner.AddItem(candidate.Name, candidate.Id);
                if (partners.Length > 0) partner.Select(0);
                MenuButton(row, "Review delegation", () => ConfirmMandate(kind, partner.GetSelectedId())).Disabled = partners.Length == 0;
            }
        }
        foreach (var company in Sim.State.Companies.Values.Where(c => c.Nation == 0 && !c.Archived))
        {
            var row = Ui.Row(rows, 6);
            var name = Ui.Text(row, $"{company.Name} · {company.Members.Length} troops", 14, Ui.Gold);
            name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            MenuButton(row, "Orders", () => ManageCompany(company));
            if (Sim.HasLocalInventories) MenuButton(row, "Supply", () => ShowCompanySupply(company));
            filters.Add((row, company.Name + " company orders supply reinforcement", 0, false));
        }
        foreach (var town in Sim.State.Settlements.Values.Where(t => t.Nation == 0 && t.AbandonedDay is null))
        {
            currentTown = town.Id;
            district.AddItem(town.Name, town.Id);
            if (Sim.State.World.LivingPopulation && Sim.HasDiplomacy)
            {
                var orders = TownShelterControls(rows, town, out var refreshTown);
                refreshShelter.Add(refreshTown);
                filters.Add((orders, town.Name + " evacuate shelter return households", town.Id, false));
            }
            var local = admin.Towns.GetValueOrDefault(town.Id);
            var row = Ui.Row(rows, 6);
            filters.Add((row, town.Name + " staffing override", town.Id, false));
            Ui.Text(row, town.Name, 15, Ui.Gold);
            MenuButton(row, local is null ? "Override national staffing" : "Restore national staffing", () =>
            {
                if (!admin.Towns.Remove(town.Id))
                    admin.Towns[town.Id] = new TownStaffing { Jobs = admin.AllocateJobs, Food = admin.ProduceFood,
                        Gathering = admin.Gather, Repairs = admin.Repair, ManualSites = nation.StaffManualConstruction };
                Sim.ReconcileWorkforce(0);
                ShowAutomation();
            });
            if (local is null) continue;
            Option($"{town.Name} · service jobs", local.Jobs, enabled => local.Jobs = enabled);
            Option($"{town.Name} · food production", local.Food, enabled => local.Food = enabled);
            Option($"{town.Name} · resource gathering", local.Gathering, enabled => local.Gathering = enabled);
            Option($"{town.Name} · repairs", local.Repairs, enabled => local.Repairs = enabled);
            Option($"{town.Name} · staff my sites", local.ManualSites, enabled => local.ManualSites = enabled);
        }
        foreach (var site in Sim.State.Buildings.Values.Where(b => b.Nation == 0 && b.Health > 0 &&
            (Simulation.NeedsConstruction(b) || Sim.StaffingCapacity(b) > 0 || b.Health < Sim.MaxStructureHealth(b)))
            .OrderByDescending(b => b.Priority).ThenByDescending(Simulation.NeedsConstruction))
        {
            var row = Ui.Row(rows, 6);
            string name = $"{Sim.SettlementOf(site)?.Name} · {Sim.Rules.Buildings[site.Kind].Name} #{site.Id}";
            string work = Simulation.NeedsConstruction(site)
                ? $"{site.Improvement?.Progress ?? site.Progress:P0} · {ProjectProgress(site)}"
                : $"{Sim.Workers(site.Id)}/{Sim.StaffingLimit(site)} staff · {Math.Max(0, site.MinimumWorkers - Sim.Workers(site.Id))} below minimum";
            var line = Ui.Text(row, $"{name} · {work}", 14);
            line.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            line.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            MenuButton(row, "Staffing", () => ShowStaffing(site));
            MenuButton(row, "Locate", () => Locate(site));
            filters.Add((row, name + " " + work, site.Settlement, Simulation.NeedsConstruction(site) || site.Health < Sim.MaxStructureHealth(site)));
        }
        void Filter()
        {
            string query = search.Text.Trim();
            int town = district.GetSelectedId();
            foreach (var filter in filters) filter.Row.Visible = (town == 0 || town == filter.Town) &&
                (!projects.ButtonPressed || filter.Project) && filter.Key.Contains(query, StringComparison.OrdinalIgnoreCase);
        }
        search.TextChanged += _ => Filter();
        projects.Toggled += _ => Filter();
        district.ItemSelected += _ => Filter();
        MenuButton(body, "Overview", ShowOverview);
    }

    private void ConfirmMandate(TreatyKind kind, int partner)
    {
        var body = CampaignPanel("Authorise one offer?", 285, 148);
        string terms = kind == TreatyKind.GrainSupply
            ? "Offer an eight-day grain agreement at 4 gold per shipment when food falls below three days and the treasury holds at least 32 gold."
            : "Offer an eight-day non-aggression pact when at peace.";
        Ui.Text(body, $"{Sim.State.Nations[partner].Name} · {terms} Permission expires in ten days. Acceptance binds your nation. Pausing automation cannot withdraw a sent offer.", 15)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        MenuButton(body, "Authorise this offer", () => { Sim.AuthoriseOffer(0, partner, kind); ShowAutomation(); });
        MenuButton(body, "Cancel", ShowAutomation);
    }

    internal void ShowStaffing(Building site, Action? backToTown = null)
    {
        if (Spectating || site.Nation != 0) return;
        var policy = Sim.State.Nations[0].Administration;
        var rule = Sim.Rules.Buildings[site.Kind];
        var panel = CampaignPanel($"{rule.Name} #{site.Id}", 332, 270);
        var body = AdministrationRows(panel);
        int limit = Sim.StaffingCapacity(site);
        Ui.Text(body, $"{Sim.Workers(site.Id)} assigned · {limit} positions · limits apply to new assignments", 14, Ui.Muted);
        if (site.Complete && Simulation.IndoorJob(site.Kind))
            Ui.Text(body, $"{Sim.WorkingInside(site)} working inside · the entrance lantern marks an active shift", 14, Ui.Gold);
        MenuButton(body, "View assigned workers", () => ShowWorkforce(worksite: site.Id));
        if (limit > 0)
        {
            var min = AddLimit(body, site.Complete ? "Minimum staffing" : "Minimum builders", Math.Min(site.MinimumWorkers, Sim.StaffingLimit(site)), limit, value => site.MinimumWorkers = value, true);
            var max = AddLimit(body, site.Complete ? "Maximum workers" : "Maximum builders", Sim.StaffingLimit(site), limit, value => site.MaximumWorkers = value, true);
            min.ValueChanged += value => { if (max.Value < value) max.Value = value; };
            max.ValueChanged += value =>
            {
                if (site.MinimumWorkers <= value) return;
                min.Value = value;
                site.MinimumWorkers = (int)value;
            };
        }
        if (!site.Complete && rule.Jobs > 0)
        {
            Ui.Text(body, "After construction", 16, Ui.Gold, true);
            NationText.Paragraph(body, "Set regular jobs for opening day. A maximum of zero pauses automatic hiring. Manual orders and staffing rules still apply.", 13);
            var low = AddLimit(body, "Minimum staff", site.OnCompletion?.Minimum ?? 0, rule.Jobs, _ => { }, true);
            var high = AddLimit(body, "Maximum staff", site.OnCompletion?.Maximum ?? rule.Jobs, rule.Jobs, _ => { }, true);
            low.Name = "OpeningMinimum";
            high.Name = "OpeningMaximum";
            void Plan() => Sim.PlanOpeningCrew(0, site.Id, (int)low.Value, (int)high.Value);
            low.ValueChanged += value =>
            {
                if (high.Value < value) high.Value = value;
                Plan();
            };
            high.ValueChanged += value =>
            {
                if (low.Value > value) low.Value = value;
                Plan();
            };
            MenuButton(body, "Reset opening staff", () => { low.Value = 0; high.Value = rule.Jobs; });
        }
        AddLimit(body, $"National priority for {rule.Name}", policy.Priorities.GetValueOrDefault(site.Kind), 9, value => policy.Priorities[site.Kind] = value, true);
        MenuButton(body, site.BlockAutomaticCrew ? "Allow automatic staffing" : "Lock to manual crews", () =>
        {
            Sim.SetCrewLock(site, !site.BlockAutomaticCrew);
            ShowStaffing(site, backToTown);
        });
        if (Simulation.NeedsConstruction(site))
        {
            var progress = Ui.Text(body, ProjectProgress(site), 14, Ui.Gold);
            progress.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            if (Sim.HasLocalInventories && !site.Complete && site.Progress == 0)
                foreach (var (material, amount) in rule.Cost)
                {
                    if (material == Resource.Gold || amount <= Sim.ConstructionMaterials(site, material) + .001f) continue;
                    var sources = Sim.ProjectSources(site, material).Take(3).ToArray();
                    if (sources.Length == 0) Ui.Text(body, $"No reachable depot with unreserved {material}.", 14, Ui.Muted);
                    foreach (var (depot, available) in sources)
                        MenuButton(body, $"Locate {Sim.Rules.Buildings[depot.Kind].Name} #{depot.Id} · {available:0.#} {material} free", () => Locate(depot));
                }
            MenuButton(body, "Assign idle crew", () => { Sim.AssignIdleCrew(site); ShowStaffing(site, backToTown); });
            MenuButton(body, site.Priority == 0 ? "Prioritise construction" : "Clear priority", () =>
            {
                Sim.TogglePriority(0, site.Id);
                ShowStaffing(site, backToTown);
            });
        }
        if (site.Kind == BuildingKind.Barracks && site.Complete)
        {
            AddLimit(body, "Automatic queue limit (0 pauses additions)", site.AutomaticTrainingLimit ?? 6, 6,
                value => site.AutomaticTrainingLimit = value);
            var roles = FreightPicker(body, "New recruits");
            foreach (var kind in Enum.GetValues<UnitKind>())
                roles.AddItem($"{Simulation.UnitName(kind)}   ·   {Ui.Cost(Sim.Rules.Units[kind].Cost)}   ·   Upkeep {Muster.Upkeep(Sim, kind)}", (int)kind);
            roles.Select(roles.GetItemIndex((int)site.EnlistRole));
            roles.ItemSelected += _ => site.EnlistRole = (UnitKind)roles.GetSelectedId();
            AddLimit(body, "Recruits still requested (0 cancels request)", site.EnlistRemaining, 100, value => site.EnlistRemaining = value);
            Ui.Text(body, policy.Recruit && !policy.Paused ?
                "Uses normal training costs and idle civilians above your reserves. Company replacements count separately." :
                "Paused. Enable barracks recruitment in Automation. Manual orders still work.", 14, Ui.Muted)
                .AutowrapMode = TextServer.AutowrapMode.WordSmart;
            MenuButton(body, "Rally recruits at camera", () =>
            {
                var point = Camera.FocusPoint;
                if (Sim.SetRallyPoint(0, site.Id, point) is string reason)
                {
                    _hud?.Log(reason);
                    return;
                }
                CloseOverlay();
                _hud?.Log($"Barracks rally set at {MapPoint(point)}.");
            });
            MenuButton(body, "Clear recruit rally", () => { Sim.SetRallyPoint(0, site.Id, null); ShowStaffing(site, backToTown); }).Disabled = site.Rally is null;
        }
        var footer = Ui.Row(panel, 6);
        if (backToTown != null) MenuButton(footer, "Back to local jobs", backToTown);
        Ui.Space(footer);
        MenuButton(footer, "Automation", ShowAutomation);
        MenuButton(footer, "Locate", () => Locate(site));
        MenuButton(footer, "Close", CloseOverlay);
    }
}
