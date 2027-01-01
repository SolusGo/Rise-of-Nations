using Godot;
using System.Diagnostics;

namespace Sovereign.View;

public sealed partial class Game
{
    private bool _prepareOpeningViews;
    private double _openingViewMs;
    private int _openingStage;
    private long _openingStart;
    private float _openingSize;
    private CanvasLayer? _loadingMap;
    private OmniLight3D? _loadingLight;
    private MeshInstance3D? _loadingCrop;

    // Submit an actual frame for each lighting path. Godot publishes changes
    // to visibility and light transforms at the end of the scene-tree step.
    // Leave the game clock and camera targets alone until the map is ready.
    private bool PrepareOpeningViews()
    {
        if (_openingStage == 0)
        {
            if (_performance.UnitDetail < 2 && _performance.BuildingDetail < 2)
            {
                _prepareOpeningViews = false;
                return false;
            }
            _openingStart = Stopwatch.GetTimestamp();
            _openingSize = Camera.Size;
            _loadingMap = new CanvasLayer { Layer = 100 };
            _world!.AddChild(_loadingMap);
            var panel = new ColorRect { Color = new Color("#101f2c") };
            _loadingMap.AddChild(panel);
            panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var centre = new CenterContainer();
            panel.AddChild(centre);
            centre.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var column = new VBoxContainer();
            centre.AddChild(column);
            Ui.Text(column, "S O V E R E I G N", 34, Ui.Gold, true).HorizontalAlignment = HorizontalAlignment.Center;
            Ui.Text(column, "Preparing the map…", 16, Ui.Muted).HorizontalAlignment = HorizontalAlignment.Center;
            _view.Land.SetGroundCover(_performance.Foliage);
            _view.WindowLights = _performance.WindowLights;

            // A new settlement can finish its first field after the opening
            // draw. Submit its wind shader during both lighting passes.
            _loadingCrop = new MeshInstance3D
            {
                Mesh = Art.Shape("box", Vector3.One), MaterialOverride = Art.Harvest,
                Position = _view.Land.Ground(Camera.FocusPoint, 2)
            };
            _world.AddChild(_loadingCrop);
        }

        float close = Math.Clamp(GetViewport().GetVisibleRect().Size.Y * .043f, 8, 38);
        switch (_openingStage++)
        {
            case 0:
                DrawAt(70, false);
                break;
            case 1:
                if (_performance.WindowLights && _performance.BuildingDetail >= 2 && !_visualOptions.Daylight)
                {
                    _loadingLight = new OmniLight3D
                    {
                        ShadowEnabled = false, OmniRange = 100,
                        Position = _view.Land.Ground(Camera.FocusPoint, 3)
                    };
                    _world!.AddChild(_loadingLight);
                }
                DrawAt(close, false);
                break;
            case 2:
                _loadingLight?.Free();
                _loadingLight = null;
                DrawAt(close, true);
                break;
            case 3:
                DrawAt(70, true);
                break;
            case 4:
                DrawAt(_openingSize, false);
                break;
            default:
                _loadingCrop!.Free();
                _loadingCrop = null;
                _loadingMap!.Visible = false;
                _loadingMap.QueueFree();
                _loadingMap = null;
                _openingViewMs = Stopwatch.GetElapsedTime(_openingStart).TotalMilliseconds;
                _prepareOpeningViews = false;
                return false;
        }
        return true;

        void DrawAt(float span, bool daylight)
        {
            Camera.SetOpeningSize(span);
            _view.Render(0, 0, Political, Soldiers, Workers, Person, Site, null, null, true, null,
                constantDaylight: daylight || _visualOptions.Daylight, reducedEffects: _visualOptions.ReduceEffects || !_performance.Effects,
                shadows: _performance.Shadows, unitDetail: _performance.UnitDetail, buildingDetail: _performance.BuildingDetail,
                animationRange: _performance.AnimationRange, shadowQuality: _performance.ShadowQuality,
                dynamicLod: !_performance.FixedDetail, strategic: Spectating && _performance.Preset == "Strategic spectator",
                preparingView: _openingStage <= 4);
        }
    }
}
