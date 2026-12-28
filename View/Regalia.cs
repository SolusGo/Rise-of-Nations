using Godot;

namespace Sovereign.View;

// A vector crest so the lines remain sharp at the user's chosen interface scale.
internal sealed partial class Regalia : Control
{
    public Regalia()
    {
        CustomMinimumSize = new(190, 100);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        Vector2 centre = Size * .5f;
        Color gold = new("#efcc84"), bronze = new("#977047"), light = new("#ffebaf");
        for (int i = 0; i < 48; i++)
        {
            Vector2 radial = Vector2.Up.Rotated(i * Mathf.Tau / 48);
            DrawLine(centre + radial * 27, centre + radial * (i % 4 == 0 ? 39 : 32), bronze, 1, true);
        }
        DrawCircle(centre, 27, new Color("#0c1a2b"));
        DrawCircle(centre, 26, gold, false, 1.7f, true);
        DrawCircle(centre, 23, bronze, false, 1, true);
        DrawTexture(Heraldry.Icon("crown", 38), centre - new Vector2(19, 19));
        foreach (int sign in new[] { -1, 1 })
        {
            Vector2 outward = Vector2.Right * sign;
            var start = centre + outward * 62;
            var end = centre + outward * (centre.X - 8);
            DrawLine(start, end, bronze, 1, true);
            DrawLine(start + outward * 14 + Vector2.Down * 4, end + Vector2.Down * 4, bronze, 1, true);
            DrawColoredPolygon([start - outward * 4, start + Vector2.Up * 3, start + outward * 8, start + Vector2.Down * 3], gold);
            for (int i = 0; i < 12; i++)
            {
                float angle = i * .194f;
                var n = Vector2.Down.Rotated(-angle * sign);
                var tangent = n.Rotated(-Mathf.Pi * .5f * sign);
                var stem = centre + n * 42;
                DrawLine(stem, centre + n.Rotated(-.20f * sign) * 42, gold, 1.25f, true);
                foreach (int side in new[] { -1, 1 })
                {
                    var leaf = n * side;
                    DrawColoredPolygon([stem, stem + tangent * 4 + leaf * 5,
                        stem + tangent * 10 + leaf * 7, stem + tangent * 6 + leaf * 2],
                        side > 0 ? gold : bronze);
                }
            }
        }
        foreach (int y in new[] { -42, 42 })
        {
            Vector2 p = centre + Vector2.Down * y;
            DrawColoredPolygon([p + Vector2.Up * 6,p + Vector2.Right * 4,p + Vector2.Down * 6,p + Vector2.Left * 4],light);
        }
    }
}
