using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

internal static class Muster
{
    internal static string Upkeep(Simulation sim, UnitKind kind) => Simulation.IsLevy(kind)
        ? "Food only"
        : $"Food + {sim.Rules.Units[kind].Upkeep * sim.Policy(0).Factor(NationEffect.Upkeep):0.##} gold";

    internal static string Description(Simulation sim, UnitKind kind)
    {
        var rule = sim.Rules.Units[kind];
        string role = kind switch
        {
            UnitKind.Militia => "Takes 20% less damage from soldiers while holding position.",
            UnitKind.Spearman => "Long reach. Deals 40% more damage to scouts.",
            UnitKind.Slinger => "Ranged attack. Collects stones in the field.",
            UnitKind.Clubman => "Low-cost fighter for close combat.",
            UnitKind.Scout => "Fast reconnaissance and exploration.",
            UnitKind.Archer => "Ranged attack with a bow.",
            UnitKind.FlagBearer => "Raises nearby soldiers’ morale and damage.",
            _ => "Professional close-combat soldier."
        };
        string combat = kind == UnitKind.FlagBearer ? $"Aura {rule.StandardRadius:0.#} m" :
            $"Damage {rule.Damage:0.#}   ·   Reach {rule.Range:0.##} m";
        return $"{Simulation.UnitName(kind)}   ·   {role}\nTraining   ·   {Ui.Cost(rule.Cost)}   ·   Base time {rule.Seconds:0.#} s\n" +
            $"Daily upkeep   ·   {Upkeep(sim, kind)}\nHealth {rule.Health:0}   ·   {combat}";
    }
}

public sealed partial class Game
{
    internal void ShowCompanies()
    {
        if (!_playing) return;
        var body = CampaignPanel("Field companies", 404, 246);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var rows = Ui.Column(scroll, 9);
        rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        PrisonerRows(rows,ShowCompanies);
        var companies = Sim.State.Companies.Values.Where(force => force.Nation == 0 && !force.Archived).ToArray();
        var eligible = Sim.CompanyCandidates(0, Soldiers).ToArray();
        if (!Spectating) MenuButton(rows, "Service register", () => ShowServiceRegister());
        if (Sim.HasLocalInventories)
        {
            Ui.Text(rows, "Select civilians, then assign them to carry rations to a company. Soldiers also refill when near a food depot.", 14,
                Ui.Muted).AutowrapMode = TextServer.AutowrapMode.WordSmart;
            var hungry = IndependentShortages(Sim.State.Citizens.Values);
            if (hungry.Length > 0)
                MenuButton(rows, $"Independent soldiers · {hungry.Length} low on rations", () => ShowPersonalSupply(hungry, ShowCompanies), true);
        }
        if (companies.Length == 0)
            Ui.Text(rows, "Select soldiers to form your first company.", 15, Ui.Muted);
        foreach (var force in companies)
        {
            var card = Ui.Column(rows, 3);
            var row = Ui.Row(card, 8);
            NationFlags.Add(row, new Vector2(40, 25), _view.Nations.Flag(0));
            var identity = Ui.Column(row, 2);
            identity.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var title = Ui.Text(identity, force.Name, 20, Ui.Paper, true);
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            title.MouseFilter = Control.MouseFilterEnum.Stop;
            title.TooltipText = "Double-click to centre on this company";
            title.GuiInput += input =>
            {
                if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, DoubleClick: true })
                {
                    CloseOverlay();
                    Camera.Focus(CompanyLocation(force) ?? force.Rally);
                }
            };
            string commander = Sim.State.Citizens.TryGetValue(force.Commander, out var officer) ? officer.PersonalName : "No commander";
            Ui.Text(identity, $"{force.Members.Length} soldiers · {commander} · {force.Casualties} casualties", 14, Ui.Muted)
                .AutowrapMode = TextServer.AutowrapMode.WordSmart;
            if (Sim.HasLocalInventories)
            {
                var supply = Sim.FieldSupply(force);
                Ui.Text(identity, $"Rations {supply.AverageDays:0.0} days average · {supply.LowestDays:0.0} lowest · {supply.AtRisk} at risk",
                    13, supply.AtRisk > 0 ? Ui.Gold : Ui.Muted);
            }
            if(Sim.AlternateOfficer(0,force) is >0 and var next)
                MenuButton(identity,"Pass command to "+Sim.State.Citizens[next].PersonalName,()=>{Sim.RotateOfficer(0,force.Id);ShowCompanies();});
            if (!Spectating) MenuButton(row, "Command", () => CompanyDesk(force));
            MenuButton(row, "Manage", () => ManageCompany(force), true);
            var commands = Ui.Row(card, 6);
            MenuButton(commands, "Select", () => SelectCompany(force)).Disabled = force.Members.Length == 0;
            if (eligible.Any(id => Sim.State.Citizens[id].Company != force.Id))
                MenuButton(commands, "Add selected", () => AddSelectedToCompany(force), true);
            if (Sim.HasLocalInventories)
                MenuButton(commands, "Supply", () => ShowCompanySupply(force));
            MenuButton(commands, "Rally at camera", () =>
            {
                bool adjusted = Sim.SetCompanyRally(0, force.Id, Camera.FocusPoint);
                CloseOverlay();
                _hud?.Log(adjusted ? $"{force.Name} has a new rally point." : "Choose walkable ground for the rally point.");
            });
        }
        var action = Ui.Row(body, 8);
        if (Soldiers.Count > 0)
        {
            MenuButton(action, "Form company", FormSelectedCompany, true);
            MenuButton(action, "Demobilise selected", ConfirmDemobilisation);
        }
        MenuButton(action, "Return to campaign", CloseOverlay);
    }

    private void AddSelectedToCompany(Company company)
    {
        var members = Sim.CompanyCandidates(0, Soldiers).Where(id => Sim.State.Citizens[id].Company != company.Id).ToArray();
        int transfers = members.Count(id => Sim.State.Citizens[id].Company != 0);
        void Apply()
        {
            Sim.AddCompanyMembers(0, company.Id, members);
            CompanyReport("Join company",company,members,company.Id);
            ShowCompanies();
        }
        if (transfers == 0 && !Sim.HasLocalInventories)
        {
            Apply();
            return;
        }
        var body = CampaignPanel($"Add to {company.Name}?", 310, 132);
        Ui.Text(body, $"{members.Length} soldiers will join, including {transfers} transferring from other companies. " +
            $"New strength {company.Members.Length + members.Length}. " + RationChange(members), 14, Ui.Muted)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var buttons = Ui.Row(body, 6);
        MenuButton(buttons, "Confirm transfer", Apply, true);
        MenuButton(buttons, "Back", ShowCompanies);
    }

    private void ShowReplacements(Company company)
    {
        if (Spectating || company.Nation != 0 || company.Archived) return;
        var body = CampaignPanel("Replacements", 386, 280);
        var header = Ui.Row(body, 6);
        MenuButton(header, "Manage", () => ManageCompany(company));
        MenuButton(header, "Refresh", () => ShowReplacements(company));
        if (Sim.HasLocalInventories) MenuButton(header, "Freight", ShowFreight);
        var rows = AdministrationRows(body);
        var policy = Sim.State.Nations[0].Administration;
        bool automatic = company.MaintainStrength && !policy.Paused && policy.Reinforce;
        float spent = company.RecruitmentDay == Sim.Day ? company.RecruitmentSpent : 0;
        NationText.Paragraph(rows, $"{company.Name}   ·   Automatic replacements {(automatic ? "on" : "off")}   ·   {spent:0.#}/{company.DailyRecruitmentBudget:0.#} gold spent today", 16, Ui.Gold);
        NationText.Paragraph(rows, "Train one fills a vacancy at the assigned barracks or its alternate. Levies cost no gold and require only food for upkeep.", 14, Ui.Muted);
        foreach (int id in new[] { company.ReinforcementBarracks, company.AlternateBarracks }.Where(id => id != 0).Distinct())
        {
            if (Sim.State.Buildings.GetValueOrDefault(id) is not { Nation: 0, Kind: BuildingKind.Barracks, Health: > 0 } site)
                continue;
            var row = Ui.Row(rows, 6);
            Ui.Text(row, $"Barracks #{id}   ·   {Sim.Workers(id)} trainers   ·   {site.Queue.Count}/6 queued", 15);
            MenuButton(row, "Locate", () => Locate(site));
            MenuButton(row, "Staff", () => ShowStaffing(site));
        }
        bool any = false;
        foreach (var kind in Enum.GetValues<UnitKind>())
        {
            var count = Sim.StrengthOf(company, kind);
            if (count.Target == 0 && count.Active + count.Training + count.Travelling == 0) continue;
            any = true;
            var problem = count.Missing == 0 ? null : Sim.ReplacementProblem(0, company.Id, kind);
            var name = Simulation.UnitName(kind);
            NationText.Paragraph(rows, $"{name}   ·   {count.Active}/{count.Target} active   ·   {count.Training} training   ·   {count.Travelling} travelling   ·   {count.Missing} missing", 15, Ui.Paper);
            if (count.Missing == 0) continue;
            string price = $"{Ui.Cost(Sim.Rules.Units[kind].Cost)}   ·   Upkeep {Muster.Upkeep(Sim, kind)}";
            var issue = NationText.Paragraph(rows, problem == null ? $"Ready   ·   {price}" :
                $"{count.Missing} blocked   ·   {problem}   ·   {price}", 14, problem == null ? Ui.Green : Ui.Gold);
            if (problem == null)
                MenuButton(rows, $"Train one {name}", () =>
                {
                    if (Sim.TrainReplacement(0, company.Id, kind) is string reason)
                    {
                        issue.Text = $"{reason} Refresh to review the roster.";
                        issue.Modulate = Ui.Red;
                    }
                    else ShowReplacements(company);
                }).TooltipText = Muster.Description(Sim, kind);
        }
        if (!any) NationText.Paragraph(rows, "Use Manage to set target numbers for each role.", 15, Ui.Gold);
    }

    private void ManageCompany(Company company)
    {
        var body = CampaignPanel(company.Name, 410, 253);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var options = Ui.Column(scroll, 6);
        options.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if(Sim.HasAges)MenuButton(options,"Equipment and refits",()=>ShowRefits(company));
        var identity = Ui.Row(options, 6);
        var name = new LineEdit { Text = company.Name, MaxLength = 36, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        identity.AddChild(name);
        var status = Ui.Text(options, company.ReplacementBlocker ?? "", 14, Ui.Muted);
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        MenuButton(identity, "Rename", () =>
        {
            if (Sim.RenameCompany(0, company.Id, name.Text)) ManageCompany(company);
            else status.Text = "Enter a unique company name.";
        });
        var pref = Ui.Row(options, 6);
        MenuButton(pref, company.MaintainStrength ? "Maintain strength on" : "Maintain strength off", () =>
        {
            company.MaintainStrength = !company.MaintainStrength;
            ManageCompany(company);
        });
        MenuButton(pref, "Review replacements", () => ShowReplacements(company));
        var ram = company.Members.Select(id => Sim.State.Citizens.GetValueOrDefault(id))
            .FirstOrDefault(member => member is { RamBlows: > 0 });
        var siege = Ui.Row(options, 8);
        if (ram is null)
        {
            MenuButton(siege, "Equip battering ram", () =>
            {
                string? problem = Sim.EquipRam(0, company.Members);
                if (problem is null) ManageCompany(company);
                else status.Text = problem;
            });
            Ui.Text(siege, "24 wood · 4 iron", 14, Ui.Gold);
        }
        else
            Ui.Text(siege, $"{ram.PersonalName} · Ram · {ram.RamBlows}/{Simulation.RamLife} blows left", 15, Ui.Gold);
        Ui.Text(options, ram is null ?
            "Bring two infantry within 7 m of a barracks entrance. The carrier marches 22% slower." :
            "Focus a gate or wall. Keep another active infantryman within 4 m for five times the normal structural damage.",
            14, Ui.Muted).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var barracks = FreightPicker(pref, "Assigned barracks");
        barracks.AddItem("Unassigned", 0);
        foreach (var site in Sim.State.Buildings.Values.Where(site => site.Nation == 0 && site.Kind == BuildingKind.Barracks && site.Complete))
            barracks.AddItem($"{Sim.SettlementOf(site)?.Name ?? "Barracks"} #{site.Id}", site.Id);
        barracks.Select(Math.Max(0, barracks.GetItemIndex(company.ReinforcementBarracks)));
        barracks.ItemSelected += _ => company.ReinforcementBarracks = barracks.GetSelectedId();
        var alternate = FreightPicker(options, "Alternate barracks if blocked");
        for (int i = 0; i < barracks.ItemCount; i++) alternate.AddItem(barracks.GetItemText(i), barracks.GetItemId(i));
        alternate.Select(Math.Max(0, alternate.GetItemIndex(company.AlternateBarracks)));
        alternate.ItemSelected += _ => company.AlternateBarracks = alternate.GetSelectedId();
        AddLimit(options, "Recruitment priority (higher first)", company.RecruitmentPriority, 10, value => company.RecruitmentPriority = value);
        var targets = Ui.Row(options, 16);
        foreach (bool levy in new[] { true, false })
        {
            var group = Ui.Column(targets, 4);
            group.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            Ui.Text(group, levy ? "Levy targets · Food upkeep only" : "Regular targets · Food and gold", 15, Ui.Gold);
            foreach (var kind in Enum.GetValues<UnitKind>().Where(kind => Simulation.IsLevy(kind) == levy))
            {
                var strength = Sim.StrengthOf(company, kind);
                var row = Ui.Row(group, 5);
                var label = Ui.Text(row, Simulation.UnitName(kind), 14);
                label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                label.MouseFilter = Control.MouseFilterEnum.Pass;
                label.TooltipText = Muster.Description(Sim, kind);
                var statusText = Ui.Text(row, "", 13, Ui.Muted);
                void Update(int target)
                {
                    int joining = strength.Training + strength.Travelling;
                    int missing = Math.Max(0, target - strength.Active - joining);
                    statusText.Text = $"{strength.Active} active · {missing} missing";
                    statusText.Modulate = missing > 0 ? Ui.Gold : Colors.White;
                }
                statusText.MouseFilter = Control.MouseFilterEnum.Pass;
                statusText.TooltipText = $"{strength.Training} training · {strength.Travelling} travelling";
                Update(strength.Target);
                AddLimit(row, "", strength.Target, 300, value => { company.Targets[kind] = value; Update(value); });
            }
        }
        var templates = Sim.State.Nations[0].CompanyTemplates;
        var saveRow = Ui.Row(options, 6);
        var templateName = new LineEdit { PlaceholderText = "New template name", MaxLength = 36, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        saveRow.AddChild(templateName);
        MenuButton(saveRow, "Save targets", () =>
        {
            string key = templateName.Text.Trim();
            if (key.Length == 0 || templates.ContainsKey(key)) status.Text = "Enter a new template name.";
            else
            {
                templates.Add(key, new(company.Targets));
                ManageCompany(company);
            }
        });
        if (templates.Count > 0)
        {
            var loadRow = Ui.Row(options, 6);
            var choices = FreightPicker(loadRow, "Templates");
            foreach (var key in templates.Keys) choices.AddItem(key);
            choices.Select(0);
            MenuButton(loadRow, "Apply targets", () =>
            {
                company.Targets = new(templates[choices.GetItemText(choices.Selected)]);
                ManageCompany(company);
            });
        }
        AddLimit(options, "Reserve free workers", company.ReserveWorkers, 200, value => company.ReserveWorkers = value);
        AddLimit(options, "Reserve treasury", (int)company.ReserveTreasury, 5000, value => company.ReserveTreasury = value);
        AddLimit(options, "Daily gold budget", (int)company.DailyRecruitmentBudget, 5000, value => company.DailyRecruitmentBudget = value);
        AddLimit(options, "Minimum meal coverage (%)", (int)(company.MinimumMealCoverage * 100), 100,
            value => company.MinimumMealCoverage = value / 100f);
        var roster = Ui.Row(options, 6);
        var selected = Soldiers.Where(company.Members.Contains).ToArray();
        MenuButton(roster, "Remove selected", () =>
        {
            Sim.RemoveCompanyMembers(0, company.Id, selected);
            CompanyReport("Leave company",company,selected,0);
            ManageCompany(company);
        }).Disabled = selected.Length == 0;
        MenuButton(roster, "Split selected", () => FormSelectedCompany(selected)).Disabled = selected.Length == 0;
        MenuButton(roster, "Merge into…", () => ConfirmCompanyChange(company, merge: true));
        MenuButton(roster, "Disband and archive", () => ConfirmCompanyChange(company, merge: false));
        var post = FreightPicker(options, "Garrison post");
        post.Name = "GarrisonPost";
        post.AddItem("No garrison", 0);
        foreach (var site in Sim.State.Buildings.Values.Where(b => b.Nation == 0 && b.Complete && b.Health > 0 &&
            b.Kind is BuildingKind.TownHall or BuildingKind.Barracks or BuildingKind.Watchtower or BuildingKind.Gate))
            post.AddItem($"{Sim.SettlementOf(site)?.Name} · {Sim.Rules.Buildings[site.Kind].Name} #{site.Id}", site.Id);
        post.Select(Math.Max(0, post.GetItemIndex(company.GarrisonSite)));
        post.ItemSelected += _ =>
        {
            company.GarrisonSite = post.GetSelectedId();
            if (company.GarrisonSite != 0) company.DefendRally = false;
            ManageCompany(company);
        };
        Ui.Text(options, "Guards take posts outside the building. Manual orders take priority until you resume company orders.", 14, Ui.Muted)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var defence = Ui.Row(options, 6);
        MenuButton(defence, company.DefendRally ? "Defend rally on" : "Defend rally off", () =>
        {
            company.DefendRally = !company.DefendRally;
            if (company.DefendRally) company.GarrisonSite = 0;
            ManageCompany(company);
        });
        MenuButton(defence, company.ReturnWhenCritical ? "Auto-retreat on" : "Auto-retreat off", () =>
        {
            company.ReturnWhenCritical = !company.ReturnWhenCritical;
            ManageCompany(company);
        });
        MenuButton(defence, "Resume company orders", () =>
        {
            foreach (int id in company.Members)
                if (Sim.State.Citizens.TryGetValue(id, out var soldier)) soldier.ManualMilitaryOrder = false;
            ManageCompany(company);
        });
        AddLimit(options, "Defence radius (m)", company.DefenceRadius, 100, value => company.DefenceRadius = value);
        AddLimit(options, "Retreat below health (%)", company.MinimumHealth, 100, value => company.MinimumHealth = value);
        AddLimit(options, "Retreat below morale", company.MinimumMorale, 100, value => company.MinimumMorale = value);
        if (Sim.HasLocalInventories)
            AddLimit(options, "Retreat below meals", company.MinimumMeals, 4, value => company.MinimumMeals = value);
        MenuButton(body, "Back", ShowCompanies);
    }

    private void ConfirmCompanyChange(Company company, bool merge)
    {
        var body = CampaignPanel(merge ? "Merge companies" : "Disband company?", 285, merge ? 192 : 145);
        Ui.Text(body, merge ? "Soldiers and recruits transfer. The source is archived with its casualties. Carriers you don’t transfer return to civilian work."
            : "Soldiers stay enlisted. Paid recruits finish unassigned. The company is archived and its carriers return to civilian work.", 14, Ui.Muted)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        OptionButton? destination = null;
        CheckBox? carry = null;
        if (merge)
        {
            destination = FreightPicker(body, "Destination");
            foreach (var other in Sim.State.Companies.Values.Where(force => force.Nation == 0 && !force.Archived && force.Id != company.Id))
                destination.AddItem(other.Name, other.Id);
            if (destination.ItemCount > 0) destination.Select(0);
            carry = new CheckBox { Text = "Keep incoming automatic ration deliveries", ButtonPressed = true };
            body.AddChild(carry);
            var preview = Ui.Text(body, "", 14, Ui.Gold);
            preview.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            void Refresh()
            {
                var supply = Sim.MergeSupplyPreview(0, company.Id, destination.GetSelectedId());
                carry.Disabled = supply.Carriers == 0;
                preview.Text = destination.ItemCount == 0 ? "Create another company to receive these soldiers." :
                    supply.Carriers == 0 ? "No eligible supplies. Both companies need auto-resupply and the destination needs room." :
                    !carry.ButtonPressed ? "All source carriers will return to civilian work." :
                    $"{supply.Carriers} carrier{(supply.Carriers == 1 ? "" : "s")} with {supply.Food:0.##} food will transfer." +
                        (Sim.State.Nations[0].Administration.Paused ? " Deliveries stay paused." : "");
            }
            carry.Toggled += _ => Refresh();
            destination.ItemSelected += _ => Refresh();
            Refresh();
        }
        var actions = Ui.Row(body, 6);
        MenuButton(actions, merge ? "Merge and archive" : "Disband", () =>
        {
            var soldiers=company.Members.ToArray();
            var point=CompanyLocation(company)??company.Rally;
            int target=destination?.GetSelectedId()??0;
            if (destination is not null) Sim.MergeCompanies(0, company.Id, target, carry is { ButtonPressed: true, Disabled: false });
            else Sim.ArchiveCompany(0, company.Id);
            CompanyReport(merge?"Merge":"Disband",company,soldiers,target,point,company.Archived?null:"Company change refused");
            ShowCompanies();
        }).Disabled = destination?.ItemCount == 0;
        MenuButton(actions, "Back", () => ManageCompany(company));
    }

    private Citizen[] IndependentShortages(IEnumerable<Citizen> people) => Spectating ? [] :
        people.Where(p => Sim.NeedsPersonalSupply(0, p)).OrderByDescending(p => p.ShortMeals)
            .ThenBy(Sim.FieldDays).ThenBy(p => p.Id).ToArray();

    private void ShowPersonalSupply(Citizen[] people, Action back, int index = 0)
    {
        if (!_playing || Spectating || !Sim.HasLocalInventories) return;
        var soldier = people[index];
        var stops = Sim.PersonalSupplyOptions(0, soldier.Id);
        var panel = CampaignPanel("Field rations", 342, 124 + 34 * Math.Max(1, stops.Count));
        var picker = FreightPicker(panel, "Soldier");
        foreach (var person in people)
            picker.AddItem($"{person.PersonalName} #{person.Id} · {Simulation.UnitName(person.Unit!.Value)} · {Sim.Readiness(person)}");
        picker.Select(index);
        picker.Disabled = people.Length == 1;
        picker.ItemSelected += choice => ShowPersonalSupply(people, back, (int)choice);
        var status = Ui.Row(panel, 12);
        NationFlags.Add(status, new Vector2(48, 30), _view.Nations.Flag(0));
        Ui.Text(status, $"{soldier.Rations:0.##} food carried  /  {Sim.FieldMeal(soldier):0.##} next meal", 16, Ui.Gold);
        Ui.Text(status, $"{soldier.ShortMeals} short meals · {soldier.Order} · {soldier.Orders.Count} queued", 14,
            soldier.ShortMeals >= 2 ? Ui.Red : Ui.Muted);
        var rows = AdministrationRows(panel);
        if (stops.Count == 0)
        {
            NationText.Paragraph(rows, "No reachable depot can cover the next meal away from visible threats. Check local food and route access.", 15, Ui.Gold);
            MenuButton(rows, "Review freight", ShowFreight);
        }
        else
        {
            NationText.Paragraph(rows, "Food is collected on arrival. Stock and travel times may change. A new order replaces this soldier’s current orders and queue.", 14, Ui.Muted);
            foreach (var stop in stops)
            {
                var site = Sim.State.Buildings[stop.Depot];
                var row = Ui.Row(Ui.PanelCard(rows), 8);
                var info = Ui.Column(row, 2);
                info.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                string travel = stop.InReach ? "Within reach" : $"~{stop.Seconds:0.#} s travel";
                Ui.Text(info, $"{Sim.Rules.Buildings[site.Kind].Name} #{site.Id}", 16, Ui.Paper, true);
                Ui.Text(info, $"{stop.Available:0.##} food available · {travel}", 14, Ui.Green);
                MenuButton(row, "Locate depot", () => Locate(site));
                MenuButton(row, stop.InReach ? "Hold here" : "Send soldier", () =>
                {
                    bool sent = Sim.OrderPersonalSupply(0, soldier.Id, site.Id);
                    CloseOverlay();
                    AttackArmed = PatrolArmed = _choosingFieldTarget = false;
                    if (sent) _audio?.SoldierReply(soldier.Unit!.Value, stop.InReach ? MilitaryReply.Hold : MilitaryReply.Move, soldier);
                    _hud?.Log(sent ? $"{soldier.PersonalName} ordered to resupply at depot #{site.Id}." :
                        "Supply order declined. Check the soldier, route and stock.");
                    _hud?.Refresh();
                }, true);
            }
        }
        var footer = Ui.Row(panel, 8);
        MenuButton(footer, "Locate soldier", () => { CloseOverlay(); Camera.Focus(soldier.Position); });
        MenuButton(footer, "Back", back);
        MenuButton(footer, "Return to campaign", CloseOverlay);
    }

    private void ShowCompanySupply(Company company)
    {
        var panel = CampaignPanel($"Supply {company.Name}", 400, Math.Min(338, GetViewport().GetVisibleRect().Size.Y * .46f));
        var body = AdministrationRows(panel);
        var depots = FreightPicker(body, "Food depot");
        foreach (var building in Sim.State.Buildings.Values.Where(b => b.Nation == 0 && Sim.DepotCapacity(b, Resource.Food) > 0))
            depots.AddItem($"{Sim.Rules.Buildings[building.Kind].Name} #{building.Id} · {Sim.LocalStock(building, Resource.Food):0.#} food", building.Id);
        if (depots.ItemCount > 0) depots.Select(0);
        MenuButton(body, "Review supply route", () => ShowCompanyRoute(company, depots.GetSelectedId())).Disabled =
            depots.ItemCount == 0 || !company.Members.Any(id => Sim.State.Citizens.TryGetValue(id, out var p) &&
                p.Health > 0 && p.Unit != null && p.Embarked == 0);
        var supply = Sim.FieldSupply(company);
        var carriers = Sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.Resupply?.Company == company.Id && c.Health > 0).ToArray();
        var inbound = Sim.NextRations(0, company.Id);
        string delivery = inbound != null ? "Rations en route" : carriers.Any(c => c.CargoKind == Resource.Food && c.Cargo > 0)
            ? "Awaiting rendezvous" : "No inbound rations";
        Ui.Text(body, $"Rations · {supply.AverageDays:0.#} days average · {supply.LowestDays:0.#} lowest · {delivery}", 14, Ui.Muted);
        var kit = Sim.InspectEquipment(company);
        if (kit.Archers > 0 || kit.Worn > 0)
        {
            NationText.Paragraph(body, $"Arrows {kit.Arrows} / {kit.Archers * Simulation.Quiver}  ·  Empty quivers {kit.Empty}  ·  Worn kits {kit.Worn}", 15,
                kit.Empty + kit.Worn > 0 ? Ui.Red : Ui.Gold);
            NationText.Paragraph(body, $"One wood makes {Simulation.ArrowBundle} arrows. One tool fully repairs a kit, one iron restores half. Carriers prioritise food. In transit · {kit.Wood} wood, {kit.Spares} spares.", 14, Ui.Muted);
            if (kit.Empty > 0) NationText.Paragraph(body, "Empty quivers force archers to fight at close range. Refill at a depot or send a carrier.", 14, Ui.Gold);
            if (kit.FirstAffected > 0)
            {
                var relief = Ui.Row(body, 6);
                MenuButton(relief, "Find soldier", () =>
                {
                    if (!Sim.State.Citizens.TryGetValue(kit.FirstAffected, out var member) || member.Nation != 0 || member.Embarked != 0) return;
                    Camera.Focus(member.Position, true);
                    CloseOverlay();
                });
                if (kit.Low > 0) MenuButton(relief, "Trace wood", () => ShowSupplyTrace(0, Sovereign.Core.Resource.Wood, () => ShowCompanySupply(company)));
                if (kit.Worn > 0) MenuButton(relief, "Trace tools", () => ShowSupplyTrace(0, Sovereign.Core.Resource.Tools, () => ShowCompanySupply(company)));
            }
        }
        if (supply.AtRisk > 0)
        {
            var lowest = company.Members.Select(id => Sim.State.Citizens.GetValueOrDefault(id))
                .OfType<Citizen>().Where(c => c.Health > 0 && c.Embarked == 0 && c.Unit is not null)
                .MinBy(Sim.FieldDays);
            if (lowest is not null)
            {
                var urgent = Ui.Row(body, 6);
                MenuButton(urgent, $"Locate {lowest.PersonalName}", () =>
                {
                    CloseOverlay();
                    Camera.Focus(lowest.Position);
                });
                MenuButton(urgent, "Send to selected depot", () =>
                {
                    if (!Sim.State.Buildings.TryGetValue(depots.GetSelectedId(), out var store)) return;
                    if (Sim.AvailableRations(company, store) + lowest.Rations < Sim.FieldMeal(lowest))
                    {
                        CloseOverlay();
                        _hud?.Log("That depot cannot provide a full meal after reservations. Choose a different depot.");
                        return;
                    }
                    int recalled = Sim.Command(0, [lowest.Id], Order.Move, Sim.BuildingEntrance(store), Formation.Column);
                    CloseOverlay();
                    if (recalled > 0) _audio?.SoldierReply(lowest.Unit!.Value, MilitaryReply.Move, lowest);
                    _hud?.Log(recalled > 0 ? $"{lowest.PersonalName} is returning to depot #{store.Id}." : "No route to that depot.");
                }).Disabled = depots.ItemCount == 0;
            }
        }
        if (company.SupplyDepot != 0)
            Ui.Text(body, $"Depot #{company.SupplyDepot} · estimated round trip {company.ExpectedRoundTrip:0.#} s · {company.FailedDeliveries} failed runs", 14, Ui.Muted);
        Ui.Text(body, $"Carriers {supply.Assigned} assigned · {company.EstimatedCarriers} estimated · {supply.AtRisk} soldiers below one day", 14);
        var troops = company.Members.Select(id => Sim.State.Citizens.GetValueOrDefault(id)).OfType<Citizen>()
            .Where(p => p.Health > 0 && p.Embarked == 0 && p.Unit is not null).ToArray();
        Ui.Text(body, $"Next meal {troops.Sum(Sim.FieldMeal):0.##} food · recent deliveries {company.DeliveredPerDay:0.#} food/day", 13, Ui.Muted);
        if (inbound is { } next && Sim.State.Citizens.TryGetValue(next.Carrier, out var courier))
        {
            var arrival = Ui.Row(body, 6);
            MenuButton(arrival, "Locate carrier", () =>
            {
                CloseOverlay();
                Camera.Focus(courier.Position, true);
            });
            Ui.Text(arrival, $"{courier.PersonalName} · {next.Food:0.##} food · est. {Math.Ceiling(next.Seconds)} s · " +
                (next.BeforeNextMeal ? "before the next meal" : "after the next meal"), 14, next.BeforeNextMeal ? Ui.Muted : Ui.Gold);
        }
        if (company.AutoResupply)
        {
            float underway = carriers.Where(c => c.CargoKind == Resource.Food).Sum(c => c.Cargo);
            int available = company.CarrierLimit + carriers.Count(c => c.Resupply is { Automatic: false });
            if (company.EstimatedCarriers > available)
                NationText.Paragraph(body, $"Long supply line. Raise the carrier limit by {company.EstimatedCarriers - available} or pin a closer depot.", 14, Ui.Gold);
            NationText.Paragraph(body, $"{underway:0.##} food in transit. Loads account for meals during travel. Long routes may need a second carrier before the first returns.", 13);
        }
        else NationText.Paragraph(body, "Marching and fighting increase the next meal. Automatic supply can stagger deliveries on long routes.", 13);
        if (troops.Any(p => p.ShortMeals > 0))
        {
            string stages = string.Join(" · ", troops.Where(p => p.ShortMeals > 0).GroupBy(Sim.Readiness)
                .OrderByDescending(g => g.Key).Select(g => $"{g.Key} {g.Count()}"));
            NationText.Paragraph(body, $"{stages}. Missed meals reduce morale, recovery, speed and damage. Full meals restore readiness.", 14, Ui.Gold);
        }
        if (company.LastRouteAlertDay > 0)
            NationText.Paragraph(body, $"Last route report · day {company.LastRouteAlertDay} · " +
                (company.LastRouteExposed ? "No safe detour. Select an escort below." : "The carrier took a safer route around visible enemies."),
                14, company.LastRouteExposed ? Ui.Red : Ui.Gold);
        if (company.FoodLostInTransit > 0)
            NationText.Paragraph(body, $"{company.FoodLostInTransit:0.##} food lost with supply carriers. See the Chronicle for names and locations.", 14, Ui.Gold);
        if (company.FoodSeized > 0)
            NationText.Paragraph(body, $"Lost {company.FoodSeized:0.##} food to raids. Order soldiers to escort the carrier on exposed routes.", 14, Ui.Gold);
        if (company.SupplyBlocker is string issue) Ui.Text(body, issue, 14, Ui.Gold);
        if (company.LastRationDelivery > 0)
            Ui.Text(body, $"Last delivery {(Sim.Tick - company.LastRationDelivery) / (float)Sim.Rules.TickRate:0} simulation seconds ago", 14, Ui.Muted);
        var auto = Ui.Row(body, 6);
        MenuButton(auto, company.AutoResupply ? "Auto-resupply on" : "Auto-resupply off", () =>
        {
            Sim.SetAutomaticSupply(company, !company.AutoResupply);
            ShowCompanySupply(company);
        });
        MenuButton(auto, "Pin selected depot", () =>
        {
            company.PreferredFoodDepot = depots.GetSelectedId();
            ShowCompanySupply(company);
        }).Disabled = depots.ItemCount == 0;
        MenuButton(auto, "Clear pin", () =>
        {
            company.PreferredFoodDepot = 0;
            ShowCompanySupply(company);
        }).Disabled = company.PreferredFoodDepot == 0;
        var teams = Ui.Row(body, 6);
        MenuButton(teams, company.HireCarts ? "Hire carts on" : "Hire carts off", () =>
        {
            company.HireCarts = !company.HireCarts;
            ShowCompanySupply(company);
        });
        Ui.Text(teams, $"{carriers.Count(c => c.CartInUse)} carts · {Sim.CartCapacity(company.Nation):0.#} food · {Simulation.CartFee} gold per large trip", 14, Ui.Muted);
        NationText.Paragraph(body, $"Carriers use packs if the trip costs would leave less than {company.ReserveTreasury:0.#} gold in the treasury.", 14, Ui.Muted);
        var backup = Ui.Row(body, 5);
        MenuButton(backup, "Trace carriers", () => TraceOrders(carriers)).Disabled = carriers.Length == 0;
        MenuButton(backup, "Set selected as fallback", () =>
        {
            company.BackupFoodDepot = depots.GetSelectedId();
            ShowCompanySupply(company);
        }).Disabled = depots.ItemCount == 0;
        if (company.BackupFoodDepot > 0) MenuButton(backup, $"Clear fallback #{company.BackupFoodDepot}", () =>
        {
            company.BackupFoodDepot = 0;
            ShowCompanySupply(company);
        });
        if (carriers.Length > 0)
        {
            var pick = FreightPicker(body, "Supply carrier");
            var escorts = Sim.State.Citizens.Values.Where(p => p.Nation == 0 && p.Health > 0 && p.Embarked == 0 &&
                p.Order == Order.Escort && p.Objective is not null).ToLookup(p => p.Objective!.Id);
            foreach (var carrier in carriers.OrderByDescending(c => c.Cargo).ThenBy(c => c.Id))
            {
                int guards = escorts[carrier.Id].Count();
                string count = guards == 1 ? "1 escort" : $"{guards} escorts";
                pick.AddItem($"{carrier.PersonalName} · {carrier.Cargo:0.#} {carrier.CargoKind.ToString().ToLowerInvariant()} · {count}", carrier.Id);
            }
            pick.Select(0);
            var row = Ui.Row(body, 6);
            var eligible = Soldiers.Where(id => Sim.State.Citizens.GetValueOrDefault(id) is
                { Health: > 0, Embarked: 0, Unit: not (null or UnitKind.FlagBearer), Stance: not SoldierStance.Passive }).ToArray();
            MenuButton(row, "Escort carrier", () =>
            {
                if (!Sim.State.Citizens.TryGetValue(pick.GetSelectedId(), out var runner) || runner.Resupply?.Company != company.Id)
                {
                    ShowCompanySupply(company);
                    return;
                }
                int sent = Sim.Command(0, eligible, Order.Escort, runner.Position, Formation.Column,
                    objective: new FieldTarget(runner.Id, 0));
                if (sent > 0) MilitaryVoice(MilitaryReply.Move);
                ShowCompanySupply(company);
                _hud?.Log(sent > 0 ? $"{sent} assigned to escort {runner.PersonalName}." : "No route to this carrier.");
            }).Disabled = eligible.Length == 0;
            Ui.Text(row, eligible.Length == 0 ? "Select armed troops in Advance or Defend stance." :
                $"{eligible.Length} selected · follow until new orders", 13, Ui.Muted);
        }
        if (company.PreferredFoodDepot != 0) depots.Select(Math.Max(0, depots.GetItemIndex(company.PreferredFoodDepot)));
        AddLimit(body, "Maximum automatic carriers", company.CarrierLimit, 100, value => company.CarrierLimit = value);
        AddLimit(body, "Civilian food reserve per depot", (int)company.CivilianFoodReserve, 5000, value => company.CivilianFoodReserve = value);
        var status = Ui.Text(panel, $"{Workers.Count} selected workers", 14, Ui.Muted);
        var buttons = Ui.Row(panel, 7);
        MenuButton(buttons, "Start supply runs", () =>
        {
            int count = Sim.AssignCompanySupply(0, Workers, depots.GetSelectedId(), company.Id);
            if (count > 0)
            {
                ShowCompanySupply(company);
                _hud?.Log($"{count} carriers assigned to {company.Name}.");
            }
            else status.Text = "Choose a reachable food depot and workers with empty hands.";
        }, true).Disabled = depots.ItemCount == 0;
        MenuButton(buttons, "Back", ShowCompanies);
        MenuButton(buttons, "Return to rally", () =>
        {
            int recalled = Sim.Retreat(0, company.Members);
            CloseOverlay();
            _hud?.Log($"{recalled} soldiers returning to the company rally.");
        });
        MenuButton(buttons, "Locate", () => SelectCompany(company));
    }

    private void FormSelectedCompany() => FormSelectedCompany(Soldiers.ToArray());

    private void FormSelectedCompany(int[] members)
    {
        var body = CampaignPanel("Form a company", 300, 147);
        var eligible = Sim.CompanyCandidates(0, members).ToArray();
        int transfers = eligible.Count(id => Sim.State.Citizens[id].Company != 0);
        NationText.Paragraph(body, $"{eligible.Length} soldiers will muster, including {transfers} transfers. " +
            RationChange(eligible) + (transfers == 0 ? "" : " Existing delivery routes remain with their companies."), 14, Ui.Muted);
        var name = new LineEdit { Text = $"Company {Sim.State.NextCompanyId}", MaxLength = 36 };
        body.AddChild(name);
        var status = Ui.Text(body, "", 14, Ui.Red);
        var actions = Ui.Row(body, 8);
        void Create()
        {
            var company = Sim.FormCompany(0, members, name.Text);
            if (company is null) status.Text = "Select active soldiers and enter a unique company name.";
            else
            {
                CompanyReport("Muster",company,eligible,company.Id);
                SelectCompany(company);
            }
        }
        MenuButton(actions, "Muster", Create, true);
        MenuButton(actions, "Back", ShowCompanies);
        name.TextSubmitted += _ => Create();
        name.GrabFocus();
        name.SelectAll();
    }

    private void SelectCompany(Company force) => SelectSoldiers(force.Members);

    private void SelectSoldiers(IEnumerable<int> members)
    {
        CloseOverlay();
        ClearSelection();
        foreach (int id in members)
            if (Sim.State.Citizens.TryGetValue(id, out var soldier) && soldier.Nation == 0 && soldier.Unit is not null &&
                soldier.Embarked == 0 && soldier.Health > 0)
                Soldiers.Add(id);
        RememberSelection();
        if (Soldiers.Count > 0)
        {
            MilitaryVoice(MilitaryReply.Select);
            var selected = Soldiers.Select(id => Sim.State.Citizens[id]).ToArray();
            Camera.Focus(new Point(selected.Average(p => p.Position.X), selected.Average(p => p.Position.Y)));
        }
        _hud?.Refresh();
    }

    private void ShowServiceRegister(int start = 0)
    {
        if (Spectating) return;
        const int page = 16;
        var roster = Sim.State.Citizens.Values.Where(p => p.Nation == 0 && p.Health > 0 &&
            (p.Unit != null || p.ReenlistAfter > Sim.Day))
            .OrderBy(p => p.ServiceUntil == 0 ? int.MaxValue : p.ServiceUntil).ThenBy(p => p.Id).ToArray();
        start = Math.Clamp(start, 0, Math.Max(0, (roster.Length - 1) / page * page));
        var body = CampaignPanel("Service register", 372, 253);
        var tabs = Ui.Row(body, 6);
        MenuButton(tabs, "Companies", ShowCompanies);
        MenuButton(tabs, "Service terms", () => CouncilAgenda(CivicPolicy.FixedService));
        MenuButton(tabs, "Veterans’ pay", () => CouncilAgenda(CivicPolicy.VeteransPay));
        var rows = AdministrationRows(body);
        int fixedCount = roster.Count(c => c.ServiceUntil > 0);
        int due = roster.Count(c => c.ServiceUntil > 0 && c.ServiceUntil <= Sim.Day);
        NationText.Paragraph(rows, $"Soldiers   {roster.Count(c => c.Unit != null)}   ·   Fixed terms   {fixedCount}   ·   Due for release   {due}", 17, Ui.Gold);
        NationText.Paragraph(rows, Sim.PolicyActive(0, CivicPolicy.FixedService)
            ? "New graduates serve for one year. Service ends at peace once the soldier is stationary and safe on home soil."
            : "New graduates enter open service. Prior fixed terms still apply.", 14);
        NationText.Paragraph(rows, Sim.PolicyActive(0, CivicPolicy.VeteransPay)
            ? $"Veterans’ pay is active. After 12 days of service since their last award, veterans may receive {3 * Sim.Rules.DailyWage:0.##} gold on discharge if reserves allow."
            : "Veterans’ pay is inactive.", 14, Ui.Muted);
        foreach (var person in roster.Skip(start).Take(page))
        {
            var row = Ui.Row(rows, 6);
            var details = Ui.Column(row, 2);
            details.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            string role = person.Unit is { } kind ? Simulation.UnitName(kind) : "Civilian";
            NationText.Paragraph(details, $"{person.PersonalName}   ·   {role}   ·   {person.ServiceDays} {(person.ServiceDays == 1 ? "day" : "days")} served", 15, Ui.Paper);
            NationText.Paragraph(details, person.Unit != null ? Sim.ServiceTerm(person) :
                $"May re-enlist on {new CampaignDate(person.ReenlistAfter)}", 14, Ui.Gold);
            MenuButton(row, "Find", () =>
            {
                CloseOverlay();
                ClearSelection();
                if (person.Unit != null) Soldiers.Add(person.Id);
                Camera.Focus(person.Position);
                _hud?.Refresh();
            });
            MenuButton(row, "Biography", () => ShowBiography(person.Id));
        }
        if (roster.Length <= page) return;
        var nav = Ui.Row(body, 6);
        MenuButton(nav, "Previous", () => ShowServiceRegister(start - page)).Disabled = start == 0;
        Ui.Text(nav, $"{start + 1}–{Math.Min(roster.Length, start + page)} of {roster.Length}", 15);
        MenuButton(nav, "Next", () => ShowServiceRegister(start + page)).Disabled = start + page >= roster.Length;
    }

    private void ConfirmDemobilisation()
    {
        var body = CampaignPanel("Demobilise selected soldiers?", 271, 111);
        Ui.Text(body, "Eligible soldiers return to civilian work with the same identity and experience. Soldiers in combat stay in service.", 14)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var actions = Ui.Row(body);
        MenuButton(actions, "Back", ShowCompanies, true);
        MenuButton(actions, "Demobilise", () =>
        {
            int count = Sim.Demobilise(0, Soldiers);
            Soldiers.RemoveWhere(id => Sim.State.Citizens[id].Unit is null);
            CloseOverlay();
            _hud?.Log($"{count} soldiers returned to civilian life.");
            _hud?.Refresh();
        });
    }

    internal void ChangeStance(SoldierStance stance)
    {
        int count = Sim.SetStance(0, Soldiers, stance);
        if (count > 0) MilitaryVoice(stance switch
        {
            SoldierStance.Passive => MilitaryReply.Passive, SoldierStance.Defend => MilitaryReply.Defend,
            _ => MilitaryReply.Select
        });
        _hud?.Log($"{count} soldiers set to {stance.ToString().ToLowerInvariant()}.");
        _hud?.Refresh();
    }

    internal void RetreatSelected()
    {
        int count = Sim.Retreat(0, Soldiers);
        if (count > 0) MilitaryVoice(MilitaryReply.Move);
        _hud?.Log(count > 0 ? $"{count} soldiers recalled to a rally point." : "No reachable rally point.");
        _hud?.Refresh();
    }
}
