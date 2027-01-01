using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class WorldView
{
    private readonly List<(Vector3 At, bool Lantern)> _litOpenings = [];
    private readonly List<OmniLight3D> _localLights = [];
    private Point _lastLampCenter;
    private int _lampBudget;
    private bool _lightsChanged;
    private readonly List<(int Index, float Distance)> _closest = [];

    // The existing lamp and window sprites supply the visible light sources.
    // A small reusable pool illuminates nearby timber, stone and passers-by.
    // No additional shadow maps and no changes to the simulation or visibility.
    private void CastWindowLight(int detail)
    {
        int budget = _windows.Visible && _camera.Size < 76 ? detail switch { 3 => 8, 2 => 5, _ => 0 } : 0;
        Point centre = _camera.FocusPoint;
        if (budget == _lampBudget && (budget == 0 || (!_lightsChanged && (centre-_lastLampCenter).LengthSquared < 4))) return;
        _lightsChanged = false;
        _lampBudget = budget;
        _lastLampCenter = centre;
        _closest.Clear();
        if (budget > 0)
        {
            for (int i = 0; i < _litOpenings.Count; i++)
            {
                var (at,lamp) = _litOpenings[i];
                float distance = (new Point(at.X,at.Z)-centre).LengthSquared;
                if (distance > 65*65) continue;
                if (lamp) distance *= .72f;
                int slot = _closest.Count;
                while (slot > 0 && distance < _closest[slot-1].Distance) slot--;
                if (slot >= budget) continue;
                _closest.Insert(slot,(i,distance));
                if (_closest.Count > budget) _closest.RemoveAt(budget);
            }
        }
        while (_localLights.Count < _closest.Count)
        {
            var light = new OmniLight3D
            {
                ShadowEnabled = false, LightColor = new Color("#ffad63"),
                OmniAttenuation = 1.66f, LightSpecular = .42f
            };
            _root.AddChild(light);
            _localLights.Add(light);
        }
        for (int i = 0; i < _localLights.Count; i++)
        {
            var light = _localLights[i];
            light.Visible = i < _closest.Count;
            if (!light.Visible) continue;
            var source = _litOpenings[_closest[i].Index];
            light.Position = source.At;
            light.OmniRange = source.Lantern ? 4.38f : 3.1f;
            light.LightEnergy = source.Lantern ? 1.32f : .84f;
        }
    }
}
