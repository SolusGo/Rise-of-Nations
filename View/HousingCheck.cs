using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void StageHousingDrag(string[] args)
    {
        SetSpeed(0);
        Point center = Sim.State.Nations[0].Capital;
        Camera.Focus(center + new Point(-9, -4), true);
        Camera.Zoom(4);
        Camera.Animate(1, Vector2.Zero, args.Contains("--rotated") ? .67f : 0);
        ToggleHousingArea();
        Point a = center + new Point(-20, -12);
        Point b = center + (args.Contains("--tiny") ? new Point(-14, -8) : new Point(4, 5));
        Vector2 from = Camera.UnprojectPosition(_view.Land.Ground(a));
        Vector2 to = Camera.UnprojectPosition(_view.Land.Ground(b));
        if (args.Contains("--reverse")) (from, to) = (to, from);
        GetViewport().PushInput(new InputEventMouseMotion { Position = from, GlobalPosition = from }, true);
        GetViewport().PushInput(new InputEventMouseButton { Position = from, GlobalPosition = from, ButtonIndex = MouseButton.Left, Pressed = true }, true);
        GetViewport().PushInput(new InputEventMouseMotion { Position = to, GlobalPosition = to }, true);
    }

    private async void HousingCheck()
    {
        try
        {
            if (DisplayServer.GetName() == "headless") throw new InvalidOperationException("Housing input checks need an interactive viewport.");
            foreach (int scale in new[] { 100, 110, 85 })
            foreach (bool localStores in new[] { false, true })
            {
                _performance = _performance with { InterfaceScale = scale };
                ApplyInterfaceScale();
                Mount(Simulation.New(_rules, 42, world: WorldSettings.Standard with { LocalStores = localStores }), true);
                SetSpeed(0);
                await NextFrame();
                await NextFrame();
                using (var preview = new Image())
                {
                    if (SaveThumbnail() is not { Length: > 0 } jpeg || preview.LoadJpgFromBuffer(jpeg) != Error.Ok ||
                        preview.GetSize() != new Vector2I(288, 180))
                        throw new InvalidOperationException("Campaign thumbnails must be readable 288 × 180 JPEGs.");
                }
                await ClickControl("Auto housing:");
                if (!Sim.State.Nations[0].ConstructionAutomation) throw new InvalidOperationException("The HUD did not receive the Auto housing click.");
                await ClickControl("Housing area");
                if (!DrawingHousing) throw new InvalidOperationException("The HUD did not receive the Housing area click.");
                Point capital = Sim.State.Nations[0].Capital;
                Vector2 start = Camera.UnprojectPosition(_view.Land.Ground(capital + new Point(-20, -13)));
                Vector2 end = Camera.UnprojectPosition(_view.Land.Ground(capital + new Point(-9, -2)));
                MovePointer(start);
                Button(start, true);
                for (int step = 1; step <= 4; step++)
                {
                    await NextFrame();
                    if (_housingStart is null) throw new InvalidOperationException($"Housing lost the drag origin after viewport frame {step}.");
                    MovePointer(start.Lerp(end, step / 4f));
                }
                await NextFrame();
                await NextFrame();
                var map = _view.HousingMap;
                if (!map.Visible || map.Draft is not HousingZone shown || !map.CanSave ||
                    shown.Min.DistanceTo(capital + new Point(-20,-13)) > .08f ||
                    shown.Max.DistanceTo(capital + new Point(-9,-2)) > .08f)
                    throw new InvalidOperationException($"Draft must follow the pointer at {scale}% scale. {map.Draft} {map.Message}");
                Button(end, false);
                await NextFrame();
                if (Sim.State.Nations[0].HousingArea is not HousingZone zone || DrawingHousing)
                    throw new InvalidOperationException("The viewport drag did not commit the housing area.");
                if (shown != zone) throw new InvalidOperationException("Saved housing bounds differ from the preview.");
                Camera.Focus(capital + new Point(30, 0), true);
                await NextFrame();
                Camera.Focus(capital, true);
                if (Simulation.Load(_rules, Sim.Save()).State.Nations[0].HousingArea != zone)
                    throw new InvalidOperationException("The designated area did not survive reload.");
                await ClickControl("Housing area");
                MovePointer(end);
                Button(end, true);
                MovePointer(end.Lerp(start,.27f));
                await NextFrame();
                await NextFrame();
                if (map.CanSave || map.Draft is null || map.Plots > 0)
                    throw new InvalidOperationException("An undersized housing zone was marked as ready.");
                MovePointer(start);
                await NextFrame();
                await NextFrame();
                if (map.Draft != zone || !map.CanSave)
                    throw new InvalidOperationException("Reversing the drag changed the footprint.");
                var header = _hud!.Root.FindChildren("*", "Button", true, false).OfType<Button>()
                    .Single(button => button.IsVisibleInTree() && button.Text.StartsWith("Auto housing:", StringComparison.Ordinal));
                var overPanel = header.GetGlobalRect().GetCenter();
                MovePointer(overPanel);
                await NextFrame();
                await NextFrame();
                if (map.CanSave) throw new InvalidOperationException("Draft still savable over HUD.");
                Button(overPanel, false);
                await NextFrame();
                await NextFrame();
                if (map.Draft is not null) throw new InvalidOperationException("Draft outline remained after cancel.");
                if (_housingStart is not null || Sim.State.Nations[0].HousingDistricts.Count != 1)
                    throw new InvalidOperationException($"HUD release left draft {_housingStart} and {Sim.State.Nations[0].HousingDistricts.Count} zones.");
                await ClickControl("Auto housing:");
                if (Sim.State.Nations[0].ConstructionAutomation) throw new InvalidOperationException("Panel release swallowed the following click.");
                await ClickControl("Manage housing");
                if (_overlay is null) throw new InvalidOperationException("Civic housing panel did not open.");
                CloseOverlay();
                await NextFrame();
                if (scale == 85) continue;
                var kind = scale == 100 ? BuildingKind.Road : BuildingKind.Wall;
                ChooseBuild(kind);
                Vector2 from = Camera.UnprojectPosition(_view.Land.Ground(capital + new Point(-15, -9)));
                Vector2 to = Camera.UnprojectPosition(_view.Land.Ground(capital + new Point(-4, -9)));
                MovePointer(from);
                Button(from, true);
                await NextFrame();
                MovePointer(to);
                await NextFrame();
                if (InfrastructureDraft.Count < 3)
                    throw new InvalidOperationException($"{kind} draft has {InfrastructureDraft.Count} segments. {InfrastructureProblem}");
                MovePointer(overPanel);
                Button(overPanel, false);
                await NextFrame();
                if (_lastRoad is not null || Sim.State.Buildings.Values.Any(b => b.Nation == 0 && b.Kind == kind))
                    throw new InvalidOperationException($"Release over the HUD committed an interrupted {kind} draft.");
                MovePointer(from);
                Button(from, true);
                await NextFrame();
                MovePointer(to);
                await NextFrame();
                int cost = (int)Sim.Rules.Buildings[kind].Cost[Sovereign.Core.Resource.Stone];
                var owner = Sim.State.Nations[0];
                owner.Stock[(int)Sovereign.Core.Resource.Stone] = cost * 2;
                if (localStores)
                    Sim.State.Buildings.Values.Single(b => b.Nation == 0).Inventory![(int)Sovereign.Core.Resource.Stone] = cost * 2;
                Button(to, false);
                await NextFrame();
                if (_lastRoad is not null || Sim.State.Buildings.Values.Count(b => b.Nation == 0 && b.Kind == kind) != 2 ||
                    owner.Amount(Sovereign.Core.Resource.Stone) != (localStores ? cost * 2 : 0))
                    throw new InvalidOperationException($"Release must limit {kind} construction to two affordable segments and respect pickup billing.");
            }
            GD.Print("Interrupted road and wall drafts and reduced stock at release passed in both inventory modes.");
            var rules = Balance.Read(Godot.FileAccess.GetFileAsString("res://Data/balance.json"),
                Godot.FileAccess.GetFileAsString("res://Data/nations.json"));
            rules.StartingCitizens = 36;
            Mount(Simulation.New(rules, 42, world: WorldSettings.Standard with { LocalStores = true }), true);
            SetSpeed(0);
            _performance = _performance with { InterfaceScale = 110 };
            ApplyInterfaceScale();
            int count = 0;
            foreach (var person in Sim.IdleWorkers(0).Take(30).ToArray())
            {
                person.Unit = UnitKind.Infantry;
                if (Sim.FormCompany(0, [person.Id], $"{new string('W', 34)}{++count:D2}") is null)
                    throw new InvalidOperationException("Long company name rejected.");
            }
            ShowCompanies();
            await NextFrame();
            await NextFrame();
            var buttons = _overlay!.FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.Text == "Manage").ToArray();
            if (buttons.Length != 30) throw new InvalidOperationException("Incomplete roster.");
            var scroll = _overlay.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>().First();
            scroll.EnsureControlVisible(buttons[^1]);
            await NextFrame();
            var rect = buttons[^1].GetGlobalRect();
            if (!scroll.GetGlobalRect().Encloses(rect) || !GetViewport().GetVisibleRect().Encloses(rect))
                throw new InvalidOperationException($"Cannot reach the last company at {rect} inside {scroll.GetGlobalRect()}.");
            buttons[^1].EmitSignal(BaseButton.SignalName.Pressed);
            await NextFrame();
            Press(_overlay!, "Back");
            ShowOverview();
            Press(_overlay!, "Next");
            await NextFrame();
            Press(_overlay!, "Previous");
            await NextFrame();
            Press(_overlay!, "Return to campaign");
            GD.Print("Verified 30 maximum-length company names and the final management button at 110%.");
            var observed = Simulation.New(_rules, 42, world: WorldSettings.Standard with { Spectator = true, Reconnaissance = true }, allComputer: true);
            Mount(observed, true);
            SetSpeed(0);
            var reference = Simulation.Load(_rules, observed.Save());
            var all = _view.Land.CaptureBorders();
            observed.SetObservationNation(0);
            _view.Land.ShowBorders(false);
            var first = _view.Land.CaptureBorders();
            observed.SetObservationNation(1);
            var second = _view.Land.CaptureBorders();
            observed.SetObservationNation(-1);
            var again = _view.Land.CaptureBorders();
            if (first.Fill.Length == 0 || second.Fill.Length == 0 || first.Edges.Length == 0 || second.Edges.Length == 0 ||
                all.Fill.Length <= Math.Max(first.Fill.Length, second.Fill.Length) || first.Fill.SequenceEqual(second.Fill) ||
                !again.Edges.SequenceEqual(all.Edges) || !again.Fill.SequenceEqual(all.Fill))
                throw new InvalidOperationException("Borders did not follow the active observer and political overlay.");
            GD.Print($"Verified border geometry for the world and two nations ({all.Fill.Length}, {first.Fill.Length}, {second.Fill.Length} vertices).");
            for (int i = 0; i < PerformancePresets.Length; i++)
            {
                ApplyPerformance(PerformancePresets[i] with { FrameLimit = i % 2 == 0 ? 30 : 120 }, i % 2 == 0);
                observed.SetObservationNation(i % 3 - 1);
                Camera.Zoom(i % 2 == 0 ? -10 : 10);
                for (int j = 0; j < 24; j++)
                {
                    observed.Advance();
                    reference.Advance();
                    if (j % 3 == 0) await NextFrame();
                }
                if (observed.Save() != reference.Save()) throw new InvalidOperationException($"Presentation changed tick {observed.Tick}.");
            }
            GD.Print("Verified campaign equality across five presets, three observers and 30/120 FPS caps.");
            GD.Print($"Housing viewport check passed for national and local inventories at {GetWindow().Size}.");
            await DrainTestAudio();
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }

        async Task NextFrame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        async Task ClickControl(string label)
        {
            var control = _hud!.Root.FindChildren("*", "Button", true, false).OfType<Button>()
                .Single(button => button.IsVisibleInTree() && button.Text.StartsWith(label, StringComparison.Ordinal));
            Vector2 center = control.GetGlobalRect().GetCenter();
            MovePointer(center);
            await NextFrame();
            Button(center, true);
            Button(center, false);
            await NextFrame();
        }

        void MovePointer(Vector2 at) => GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true);
        void Button(Vector2 at, bool pressed) => GetViewport().PushInput(new InputEventMouseButton
            { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = pressed }, true);
    }
}
