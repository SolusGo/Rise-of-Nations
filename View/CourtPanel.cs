using Godot;

namespace Sovereign.View;

// Draw the brass inlay on the existing container. Borders and washes never
// participate in layout or receive mouse input over the map.
internal sealed partial class CourtPanel : PanelContainer
{
    internal bool Ornate { get; set; }
    private static GradientTexture2D? _wash;

    public override void _Draw()
    {
        if (Size.X < 60 || Size.Y < 28) return;
        _wash ??= new GradientTexture2D
        {
            Width = 2, Height = 96, FillFrom = new(0,0), FillTo = new(0,1),
            Gradient = new Gradient
            {
                Offsets = [0,.43f,1],
                Colors = [new("#99e2cb10"), new("#56868102"), new("#030d1223")]
            }
        };
        DrawTextureRect(_wash,new Rect2(3,2,Size.X-6,Size.Y-4),false);
        DrawLine(new(9,1),new(Size.X-9,1),new Color("#d4f4e319"),1);
        if (!Ornate) return;
        // Large dialogs carry one fine gilded rail, leaving the controls unframed.
        Color brass = new("#be9c61");
        float centre = Size.X / 2;
        DrawLine(new(9,1), new(centre-11,1), brass, 1);
        DrawLine(new(centre+11,1), new(Size.X-9,1), brass, 1);
        DrawColoredPolygon([new(centre-8,1),new(centre,-2),new(centre+8,1),new(centre,5)], Ui.Gold);
    }
}
