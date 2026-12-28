using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    internal void ShowFormation() => OpenFormation(true);

    private void OpenFormation(bool persist)
    {
        if (!_playing || Spectating) return;
        var roster = People(Selection).ToArray();
        var soldiers = roster.Where(p => p.Unit != null).ToArray();
        var companies = soldiers.Select(p => p.Company).Distinct().Select(id => Sim.State.Companies.GetValueOrDefault(id))
            .OfType<Company>().Where(c => c.Nation == 0 && !c.Archived).ToArray();
        Company? force = companies.Length == 1 ? companies[0] : null;
        var leader = force == null ? null : People([force.Commander]).FirstOrDefault();
        var standard = soldiers.FirstOrDefault(p => p.Unit == UnitKind.FlagBearer);
        var body = CampaignPanel("Field formations", 395, 277);
        var top = Ui.Row(body, 10);
        var diagram = new Control
        {
            CustomMinimumSize = new(153, 85),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        top.AddChild(diagram);
        var description = Ui.Column(top, 3);
        description.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var summary = NationText.Paragraph(description, "", 16, Ui.Gold);
        var hint = NationText.Paragraph(description, "", 14, Ui.Muted);
        var status = NationText.Paragraph(description, "", 14, Ui.Green);
        SpinBox? degrees = null;
        int count = roster.Length;
        int diagramCount = Math.Max(1, count);
        diagram.Draw += () => DrawFormationDiagram(diagram, diagramCount, Plan);
        diagram.Resized += diagram.QueueRedraw;

        void UpdatePlan(FormationPlan plan, string message = "")
        {
            _options.Plan = plan;
            Formation = plan.Shape;
            _nextPreview = 0;
            int width = plan.Frontage(diagramCount);
            int depth = (diagramCount + width - 1) / width;
            summary.Text = $"{count} selected   ·   {width} across × {depth} deep   ·   {plan.Interval:0.##} m apart";
            hint.Text = plan.Cohesion switch
            {
                Cohesion.Strict => "Match the slowest included unit and regroup in tight ranks.",
                Cohesion.ProtectSupport => "Keep the vanguard close to standards and civilian support.",
                Cohesion.Standard => "Slow leaders when the ranks stretch past the separation limit.",
                Cohesion.Loose => "Let faster units lead until the gap is almost twice the limit.",
                _ => "Each unit travels at its own speed. Turn on cohesion to keep ranks together."
            };
            float heading = (MathF.Atan2(plan.Facing.X, -plan.Facing.Y) * 180 / MathF.PI + 360) % 360;
            status.Text = message.Length > 0 ? message : plan.Facing == default ? "Facing follows the march" :
                $"Facing {heading:0}° clockwise from north";
            degrees?.SetValueNoSignal(plan.Facing == default ? -1 : MathF.Round(heading));
            diagram.QueueRedraw();
            _hud?.Refresh();
        }

        void Save(FormationPlan plan)
        {
            UpdatePlan(plan);
            if (persist) SaveCommandOptions();
        }

        UpdatePlan(Plan);
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        body.AddChild(scroll);
        var rows = Ui.Column(scroll, 8);
        rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var ranks = NationText.Section(rows, 0);
        var row = Flow(ranks);
        Pick(row, "Shape", Formation, shape => Save(Plan with { Shape = shape }));
        NumberSetting(row, "Frontage · 0 auto", Plan.Width, 0, Math.Max(2000,count), i => Save(Plan with { Width = i }));
        var interval = Ui.Row(row);
        Ui.Text(interval,"Spacing (m)", 14, Ui.Muted);
        var space = new SpinBox
        {
            MinValue = 1.15, MaxValue = 10, Step = .05, Value = Plan.Spacing, CustomMinimumSize = new(90, 28),
            TooltipText = "Base separation in metres. Loose, Tight and Marching adjust it further."
        };
        interval.AddChild(space);
        space.ValueChanged += v => Save(Plan with { Spacing = (float)v });
        var presets = Flow(ranks);
        foreach (var (label, metres) in new[] { ("Very tight",1.15), ("Tight",1.5), ("Standard",2d), ("Loose",2.8), ("Very loose",4d) })
            Chip(presets,label,() => space.Value = metres,$"Set the base spacing to {metres:0.##} m.");
        Chip(presets,"Reuse last ranks", () =>
        {
            Save(roster.First(p => p.Tactics != null).Tactics!.Plan);
            ShowFormation();
        }, "Copy spacing, facing and cohesion from the most recent march of the first ordered unit.").Disabled =
            !roster.Any(p => p.Tactics != null);

        var compass = Flow(ranks);
        Ui.Text(compass,"Face",14,Ui.Muted);
        Chip(compass, "March", () => Save(Plan with { Facing = default }), "Turn toward the next destination.");
        foreach (var (label, direction) in new[] { ("North", new Point(0,-1)), ("East", new Point(1,0)),
                         ("South", new Point(0,1)), ("West",new Point(-1,0)) })
            Chip(compass,label,() => Save(Plan with { Facing = direction }),"Face " + label.ToLowerInvariant() + " when the ranks arrive.");
        Chip(compass, "Reverse", () => Save(Plan with { Facing = Plan.Facing == default ? new(0,1) : Plan.Facing * -1 }),
            $"Turn the selected facing around. Use {KeyLabel("Reverse")} during placement to reverse a drag.");
        degrees = new SpinBox { MinValue = -1, MaxValue = 359, Step = 1, Suffix = "°",
            CustomMinimumSize = new(98,28), TooltipText = "Clockwise from north in degrees. Set -1 to face the march." };
        compass.AddChild(degrees);
        degrees.ValueChanged += i => Save(Plan with { Facing = i < 0 ? default : Point.Polar(((float)i - 90) * MathF.PI / 180, 1) });
        UpdatePlan(Plan);
        NationText.Paragraph(ranks,
            $"Right-drag from the centre to set the front. {ModText(Mod("Spacing"))}wheel changes spacing. " +
            $"Hold {ModText(Mod("Lock facing")).TrimEnd('+')} to lock facing. Release to march or press Esc to cancel.", 14, Ui.Muted);

        var pace = NationText.Section(rows, 0);
        var mode = Flow(pace);
        Pick(mode,"Cohesion",Plan.Cohesion,c => Save(Plan with { Cohesion = c }));
        NumberSetting(mode,"Max separation (m)",(int)Plan.Separation,2,100,i => Save(Plan with { Separation = i }));
        Chip(mode,"Apply pace now", () =>
        {
            int changed = Sim.ChangeCohesion(0, Selection, Plan);
            status.Text = $"{changed} of {count} current orders updated. Destinations unchanged.";
        }, "Update only the pace and regroup options on existing formation orders. Use Free to override immediately.").Disabled =
            !roster.Any(p => p.Tactics != null);
        var flags = Flow(pace);
        Check(flags, "Wait for slower units",Plan.WaitSlow,x => Save(Plan with { WaitSlow=x }));
        Check(flags, "Wait for artillery",Plan.WaitArtillery,x => Save(Plan with { WaitArtillery=x }));
        Check(flags, "Wait for standards",Plan.WaitSupport,x => Save(Plan with { WaitSupport=x }));
        Check(flags, "Wait for carriers",Plan.WaitCarriers,x => Save(Plan with { WaitCarriers=x }));
        Check(flags, "Maintain ranks",Plan.Maintain,x => Save(Plan with { Maintain=x }));
        Check(flags, "Regroup on arrival",Plan.Regroup,x => Save(Plan with { Regroup=x }));
        Check(flags, "Break ranks to engage",Plan.BreakCombat,x => Save(Plan with { BreakCombat=x }));
        Check(flags, "Reform after combat",Plan.Reform,x => Save(Plan with { Reform=x }));
        NationText.Paragraph(pace,"The column leaves blocked stragglers room to catch up. Carriers with reserved cargo finish their deliveries.", 14, Ui.Muted);

        var orders = NationText.Section(rows, 0);
        var defence = Flow(orders);
        Pick(defence,"Retreat to",_options.Refuge, choice => { _options.Refuge=choice; SaveCommandOptions(); });
        NumberSetting(defence,"Defend (m)",_options.Defend,2,100,i => { _options.Defend=i; SaveCommandOptions(); });
        NumberSetting(defence,"Follow (m)",_options.Follow,2,50,i => { _options.Follow=i; SaveCommandOptions(); });
        var actions = Flow(orders);
        foreach (var tactic in new[]{Tactic.Defend,Tactic.Escort,Tactic.Follow,Tactic.Retreat})
            Chip(actions, Words(tactic), () =>
            {
                if (tactic == Tactic.Retreat && _options.Refuge != RetreatTo.Selected)
                {
                    CloseOverlay();
                    Direct(tactic);
                }
                else Arm(tactic);
            }, $"Order selected soldiers to {Words(tactic).ToLowerInvariant()}. " +
                (tactic == Tactic.Follow ? "Choose a friendly target." : KeyLabel(tactic.ToString()))).Disabled = soldiers.Length == 0;
        Chip(actions,"Resume prior march",() =>
        {
            var reports = new List<OrderReceipt>();
            foreach (var person in roster)
            {
                bool resumed = Sim.ResumeAfterFollow(0, [person.Id]) == 1;
                reports.Add(new(person.Id,person.Destination,resumed ? null : "No prior march or route unavailable"));
            }
            CloseOverlay();
            Publish(new("Resume march", SelectionCentre()),reports);
        },"End follow or escort and return to each soldier’s previous compatible march.").Disabled =
            !soldiers.Any(p => p.Tactics is { Follow: > 0, Previous: not null });

        var rally = Flow(orders);
        Ui.Text(rally,"Regroup at",14,Ui.Muted);
        void At(string label, Point? position)
        {
            Chip(rally,label,() => { CloseOverlay(); Direct(Tactic.Regroup,position); },
                position == null ? "Choose soldiers with this anchor first." : $"Regroup only selected units around {label.ToLowerInvariant()}.")
                .Disabled = position == null || count == 0;
        }
        At("Centre",SelectionCentre());
        At("Commander",leader?.Position);
        At("Standard",standard?.Position);
        At("Headquarters",force?.Rally);
        Chip(rally,"Unit or point",() => Arm(Tactic.Regroup),"Choose a unit or a point on the map.").Disabled = count == 0;

        if (force != null)
        {
            var company = NationText.Section(rows, 0);
            var header = NationText.Paragraph(company, force.Name, 16, Ui.Gold);
            void Describe() => header.Text = force.Name + "   ·   " + (force.PreferredFormation is { } saved ?
                $"{Words(saved.Shape)}   ·   {Words(saved.Cohesion)}" : "No saved formation");
            Describe();
            var commands = Flow(company);
            Chip(commands,"Save for company",() =>
            {
                force.PreferredFormation = Plan;
                ShowFormation();
            }, "Remember these ranks for this company in the campaign. No soldiers will move.");
            Chip(commands,"Use company settings",() =>
            {
                Save(force.PreferredFormation!);
                ShowFormation();
            },"Copy the company’s formation, pace and facing into current orders.").Disabled = force.PreferredFormation == null;
            Chip(commands,"Clear preference",() => { force.PreferredFormation=null; ShowFormation(); },
                "Remove the company's formation preference.").Disabled = force.PreferredFormation == null;
            NationText.Paragraph(company,"Choose Automatic and set frontage to zero to use saved ranks when only this company is selected.",14,Ui.Muted);
        }
        var bottom = Ui.Row(body, 8);
        Chip(bottom,"Reform here",() => { CloseOverlay(); Direct(Tactic.Move,SelectionCentre()); },
            $"{KeyLabel("Reform")} · Move the selected units into formation around their centre.",true).Disabled = count == 0;
        Chip(bottom,"Place on map",()=>Arm(Tactic.Move),"Choose a location or right-drag a formation.").Disabled = count == 0;
        Ui.Space(bottom);
        Chip(bottom,"Back to map",CloseOverlay,"Your formation settings are saved as you edit them.");
    }

    private static void DrawFormationDiagram(Control panel, int count, FormationPlan plan)
    {
        var center = panel.Size * .5f;
        panel.DrawRect(new Rect2(Vector2.Zero,panel.Size), new Color("#10202c"));
        var facing = plan.Normalise(new Point(0,-1));
        var vector = new Vector2(facing.Facing.X,facing.Facing.Y);
        var side = new Vector2(-vector.Y,vector.X);
        var extent = Vector2.One * 3;
        int stride = Math.Max(1, (count + 299) / 300);
        for (int i=0; i<count; i+=stride)
        {
            var p = facing.Slot(i,count);
            extent.X = Math.Max(extent.X, MathF.Abs(p.X));
            extent.Y = Math.Max(extent.Y, MathF.Abs(p.Y));
        }
        float scale = Math.Min((center.X - 10) / extent.X, (center.Y - 10) / extent.Y);
        for (int i=0; i<count; i+=stride)
        {
            var p = facing.Slot(i,count);
            panel.DrawCircle(center + new Vector2(p.X,p.Y)*scale, count <= 50 ? 2.5f : 1.5f, Ui.Green);
        }
        var end = center + vector*31;
        panel.DrawLine(center,end,Ui.Gold,2,true);
        panel.DrawPolyline([end - vector*6 + side*5,end,end - vector*6 - side*5],Ui.Gold,2,true);
    }

    // Exercise actual controls without persisting test preferences to the player profile.
    private void FormationChecks()
    {
        var selected = People(Soldiers).ToArray();
        if (selected.Length == 0) throw new InvalidOperationException("Formation controls need selected troops.");
        var saved = _options.Plan;
        var shape = Formation;
        long sequence = Sim.State.TacticalSequence;
        try
        {
            OpenFormation(false);
            void SetPicker(string name, int index)
            {
                var box = _overlay!.FindChildren("*","OptionButton",true,false)
                    .OfType<OptionButton>().Single(b => b.TooltipText == name);
                box.Select(index);
                box.EmitSignal(OptionButton.SignalName.ItemSelected,index);
            }
            SetPicker("Shape",(int)Formation.MixedArms);
            SetPicker("Cohesion",(int)Cohesion.ProtectSupport);
            Press(_overlay!,"Very loose");
            Press(_overlay!,"East");
            Press(_overlay!,"Reverse");
            if (Plan is not { Shape: Formation.MixedArms, Cohesion: Cohesion.ProtectSupport, Spacing: 4 } ||
                Plan.Facing != new Point(-1,0)) throw new InvalidOperationException("Formation controls did not update placement.");
            var preview = Sim.TacticalOrder(0,Selection,Tactic.Move,SelectionCentre(),Plan,preview:true);
            if (preview.Count != CountSelected || Sim.State.TacticalSequence != sequence)
                throw new InvalidOperationException("Preview changed orders or lost a recipient.");
            foreach (var c in selected)
            {
                float range = Sim.AttackRange(c);
                if (!float.IsFinite(range) || Sim.VisionRange(c) <= 0 ||
                    (c.Unit == UnitKind.FlagBearer ? range != 0 || Sim.SupportRange(c) <= 0 : range <= 0))
                    throw new InvalidOperationException($"Unexpected operational range for {c.PersonalName}.");
            }
            Press(_overlay!,"Back to map");
            GD.Print($"Formation controls and operational ranges verified for {selected.Length} troops.");
        }
        finally
        {
            if (_overlay != null) CloseOverlay();
            _options.Plan = saved;
            Formation = shape;
            _hud?.Refresh();
        }
    }
}
