using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class StrategyCamera : Camera3D
{
    private Point _focus;
    private Point _target;
    private float _yaw = 0.28f;
    private float _zoom = 91;
    public Terrain Terrain { get; set; } = null!;
    public Point FocusPoint => _focus;
    internal Point FocusTarget => _target;
    public float ViewSize => Size;

    public override void _Ready()
    {
        Projection = ProjectionType.Orthogonal;
        Current = true;
        Near = 0.4f;
        Far = Math.Max(620, Terrain.Half * 3.3f);
        Size = _zoom;
        UpdateTransform();
    }

    public void Focus(Point point, bool immediate = false)
    {
        _target = point;
        if (immediate)
        {
            _focus = point;
            UpdateTransform();
        }
    }

    public void Zoom(float direction) => _zoom = Mathf.Clamp(_zoom * Mathf.Pow(0.85f, direction), 8, Terrain.Half * (278f / 190));

    private float Elevation => Mathf.Lerp(.61f, .92637f, Mathf.SmoothStep(8, 23, Size));

    public void Drag(Vector2 movement)
    {
        float scale = Size / GetViewport().GetVisibleRect().Size.Y;
        Pan(-movement.X * scale, -movement.Y * scale / Mathf.Sin(Elevation));
    }

    public void Animate(float dt, Vector2 pan, float rotation)
    {
        if (pan != Vector2.Zero)
        {
            pan *= Size * dt * .68f / MathF.Max(1, pan.Length());
            Pan(pan.X, pan.Y);
        }
        _yaw += rotation * dt * 1.26f;
        float blend = 1 - MathF.Exp(-dt * 12);
        _focus = Point.Lerp(_focus, _target, blend);
        Size = Mathf.Lerp(Size, _zoom, blend);
        UpdateTransform();
    }

    public Point? PickGround(Vector2 cursor)
    {
        var start = ProjectRayOrigin(cursor);
        var direction = ProjectRayNormal(cursor);
        float previous = 0;
        for (float d = 0; d < 475; d += 3)
        {
            var q = start + direction * d;
            var p = new Point(q.X, q.Z);
            if (q.Y > Math.Max(0, Terrain.Height(p)))
            {
                previous = d;
                continue;
            }
            float next = d;
            for (int i = 0; i < 9; i++)
            {
                float mid = (previous + next) * 0.5f;
                var sample = start + direction * mid;
                if (sample.Y > Math.Max(0, Terrain.Height(new Point(sample.X, sample.Z)))) previous = mid;
                else next = mid;
            }
            q = start + direction * next;
            if (Math.Abs(q.X) > Terrain.Half || Math.Abs(q.Z) > Terrain.Half)
                return null;
            return new Point(q.X, q.Z);
        }
        return null;
    }

    private void Pan(float right, float down)
    {
        _target += new Point(MathF.Cos(_yaw), -MathF.Sin(_yaw)) * right
            + new Point(MathF.Sin(_yaw), MathF.Cos(_yaw)) * down;
        var extent = Terrain.Half - 18;
        _target = new Point(Mathf.Clamp(_target.X, -extent, extent), Mathf.Clamp(_target.Y, -extent, extent));
    }

    private void UpdateTransform()
    {
        var look = new Vector3(_focus.X, Math.Max(0, Terrain?.Height(_focus) ?? 0), _focus.Y);
        float distance = 221.4f * MathF.Cos(Elevation);
        Position = look + new Vector3(MathF.Sin(_yaw) * distance, 221.4f * MathF.Sin(Elevation), MathF.Cos(_yaw) * distance);
        LookAt(look, Vector3.Up);
    }
}
