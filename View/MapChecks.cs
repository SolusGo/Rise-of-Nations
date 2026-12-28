using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private async Task VerifyWorldMap(bool detail)
    {
        SetSpeed(0);
        var map = (Minimap)_hud!.Root.FindChild("WorldMinimap", true, false);
        var zoom = (Button)_hud.Root.FindChild("MinimapZoom", true, false);
        async Task Draw()
        {
            map.QueueRedraw();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }

        await Draw();
        await Draw();
        if (Math.Abs(map.Size.X - map.Size.Y) > .1f || !GetViewport().GetVisibleRect().Encloses(map.GetGlobalRect()))
            throw new InvalidOperationException($"Clipped or distorted map at {map.GetGlobalRect()}.");
        var saved = Sim.Save();
        var home = Sim.State.Nations[0].Capital;
        if (Sim.Terrain.Half >= 500 && Camera.ViewSize > Sim.Terrain.Half)
        {
            // At maximum zoom-out, the fixed camera depth used to clip the
            // near shore and mouse rays stopped short on the far side.
            foreach (var capital in Sim.Terrain.Capitals)
            {
                var screen = Camera.UnprojectPosition(new Vector3(capital.X, Sim.Terrain.Height(capital), capital.Y));
                var hit = Camera.PickGround(screen);
                if (hit is null || hit.Value.DistanceTo(capital) > .2f)
                    throw new InvalidOperationException($"Could not select capital at {capital}, projected to {screen}.");
            }
        }
        if (!map._GetTooltip(map.Pixel(home)).Contains(Sim.State.Nations[0].Name))
            throw new InvalidOperationException("Home marker missing.");
        if (Sim.HasReconnaissance && Sim.ObservationNation == 0 &&
            map._GetTooltip(map.Pixel(Sim.State.Nations[1].Capital)) != "Unexplored")
            throw new InvalidOperationException("The map revealed a hidden nation.");

        Vector2 aim = map.Size * new Vector2(.36f, .68f);
        Point expected = map.PointAt(aim);
        var viewport = GetViewport();
        Vector2 cursor = map.GlobalPosition + aim;
        viewport.PushInput(new InputEventMouseMotion { Position = cursor, GlobalPosition = cursor }, true);
        foreach (bool down in new[] { true, false })
            viewport.PushInput(new InputEventMouseButton { Position = cursor, GlobalPosition = cursor,
                ButtonIndex = MouseButton.Left, Pressed = down }, true);
        if (Camera.FocusTarget.DistanceTo(expected) > .1f) throw new InvalidOperationException("Minimap click missed.");
        Camera.Focus(home, true);
        PressControl(zoom);
        await Draw();
        if (map.Zoom != 2) throw new InvalidOperationException("2x minimap control failed.");
        viewport.PushInput(new InputEventMouseMotion { Position = cursor, GlobalPosition = cursor }, true);
        foreach (bool down in new[] { true, false })
            viewport.PushInput(new InputEventMouseButton { Position = cursor, GlobalPosition = cursor,
                ButtonIndex = MouseButton.WheelUp, Pressed = down }, true);
        await Draw();
        if (map.Zoom != 4 || map.PointAt(map.Pixel(home)).DistanceTo(home) > .01f)
            throw new InvalidOperationException("Detailed map lost its focus.");
        // Drag partway through a frame. While held, the cropped map must
        // stay anchored even though the camera has already moved.
        var destination = map.Size * new Vector2(.62f, .53f);
        var dragTarget = map.PointAt(destination);
        viewport.PushInput(new InputEventMouseButton { Position = cursor, GlobalPosition = cursor,
            ButtonIndex = MouseButton.Left, Pressed = true }, true);
        await Draw();
        var moved = map.GlobalPosition + destination;
        viewport.PushInput(new InputEventMouseMotion { Position = moved, GlobalPosition = moved,
            ButtonMask = MouseButtonMask.Left, Relative = moved - cursor }, true);
        viewport.PushInput(new InputEventMouseButton { Position = moved, GlobalPosition = moved,
            ButtonIndex = MouseButton.Left, Pressed = false }, true);
        if (Camera.FocusTarget.DistanceTo(dragTarget) > .1f) throw new InvalidOperationException("Zoomed minimap drag missed.");
        Camera.Focus(home, true);
        if (!detail)
        {
            PressControl(zoom);
            await Draw();
            if (map.Zoom != 1) throw new InvalidOperationException($"Could not restore the world view from 4x, now {map.Zoom}x.");
            if (Camera.ViewSize > Sim.Terrain.Half) Camera.Focus(default, true);
        }
        if (saved != Sim.Save()) throw new InvalidOperationException("Minimap navigation changed campaign data.");
        GD.Print($"Map check passed at {Sim.Terrain.Half * 2} m, {map.Size}. Click, drag, wheel, 1x/2x/4x, visibility and camera projection.");
    }
}
