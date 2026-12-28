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
                Colors = [new("#8ccad322"), new("#4e929004"), new("#00061438")]
            }
        };
        DrawTextureRect(_wash,new Rect2(3,2,Size.X-6,Size.Y-4),false);
        Color stroke = Ornate ? new("#e5bc77") : new("#b69460be");
        float arm = Ornate ? 19 : 9;
        for(int i=0;i<4;i++)
        {
            int dx = i%2==0 ? 1 : -1, dy = i<2 ? 1 : -1;
            Vector2 o = new(dx==1 ? 3 : Size.X-3,dy==1 ? 3 : Size.Y-3);
            Vector2 x = Vector2.Right*dx, y = Vector2.Down*dy;
            DrawPolyline([o+x*arm, o+x*4, o+y*4, o+y*arm],stroke,1,true);
            if (Ornate)
            {
                DrawLine(o+x*5+y*5,o+x*12+y*5,stroke,1,true);
                DrawLine(o+x*5+y*5,o+x*5+y*12,stroke,1,true);
                DrawCircle(o+(x+y)*6,1.5f,Ui.Gold);
            }
        }
        DrawLine(new(11,1),new(Size.X-11,1),new Color("#efdcab3e"),1);
        if (!Ornate) return;
        foreach(float y in new[]{2f,Size.Y-2})
        {
            Vector2 mid=new(Size.X*.5f,y);
            DrawLine(mid+Vector2.Left*44,mid+Vector2.Right*44,stroke,1,true);
            DrawColoredPolygon([mid+Vector2.Left*8,mid+Vector2.Up*3,mid+Vector2.Right*8,mid+Vector2.Down*3],Ui.Gold);
        }
    }
}
