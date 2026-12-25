using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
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
                Button(end, false);
                await NextFrame();
                if (Sim.State.Nations[0].HousingArea is not HousingZone zone || DrawingHousing)
                    throw new InvalidOperationException("The viewport drag did not commit the housing area.");
                Camera.Focus(capital + new Point(30, 0), true);
                await NextFrame();
                Camera.Focus(capital, true);
                if (Simulation.Load(_rules, Sim.Save()).State.Nations[0].HousingArea != zone)
                    throw new InvalidOperationException("The designated area did not survive reload.");
                await ClickControl("Housing area");
                MovePointer(start);
                Button(start, true);
                await NextFrame();
                var header = _hud!.Root.FindChildren("*", "Button", true, false).OfType<Button>()
                    .Single(button => button.IsVisibleInTree() && button.Text.StartsWith("Auto housing:", StringComparison.Ordinal));
                var overPanel = header.GetGlobalRect().GetCenter();
                MovePointer(overPanel);
                await NextFrame();
                Button(overPanel, false);
                await NextFrame();
                if (_housingStart is not null || Sim.State.Nations[0].HousingDistricts.Count != 1)
                    throw new InvalidOperationException($"HUD release left draft {_housingStart} and {Sim.State.Nations[0].HousingDistricts.Count} zones.");
                await ClickControl("Auto housing:");
                if (Sim.State.Nations[0].ConstructionAutomation) throw new InvalidOperationException("Panel release swallowed the following click.");
                await ClickControl("Manage housing");
                if (_overlay is null) throw new InvalidOperationException("Civic housing panel did not open.");
                CloseOverlay();
                await NextFrame();
            }
            GD.Print($"Housing viewport check passed for national and local inventories at {GetWindow().Size}.");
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
