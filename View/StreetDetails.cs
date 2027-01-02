using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal static partial class Art
{
    // The night pass uses the same local centres as the metalwork in the baked mesh.
    internal static readonly Vector3 HallLamp = new(1.91f, 2.01f, 3.83f);
    internal static readonly Vector3 GateLamp = new(1.01f, 2.31f, .94f);
    internal static readonly Vector3 TowerLamp = new(.71f, 1.97f, 1.47f);
    internal static readonly Vector3 MarketLamp = new(2.16f, 1.84f, 1.53f);

    private static void Lantern(Node3D model, Vector3 centre, bool post)
    {
        if (model is BuildingParts shell) shell.Lamp(centre);
        Color iron = Dark.Darkened(.24f);
        if (post)
        {
            float height = centre.Y - .21f;
            Cone(model, .235f, .18f, .36f, new(centre.X, .18f, centre.Z), Stone.Lightened(.09f));
            Cone(model, .113f, .067f, height, centre - Vector3.Up * (.21f + height * .5f), iron);
            Cone(model, .142f, .114f, .104f, new(centre.X, .41f, centre.Z), Brass);
        }
        else
        {
            Box(model, new(.09f, .1f, .55f), centre + new Vector3(0, -.3f, -.21f), iron);
            Beam(model, centre + new Vector3(0, -.72f, -.39f), centre - Vector3.Up * .29f, .07f, iron);
        }
        Cone(model, .22f, .18f, .17f, centre - Vector3.Up * .28f, Brass);
        Cone(model, .191f, .236f, .41f, centre, new Color("#ffdf90"));
        Cone(model, .31f, .056f, .192f, centre + Vector3.Up * .30f, iron);
        Cone(model, .079f, .016f, .158f, centre + Vector3.Up * .453f, Brass);
        for (int i = -1; i <= 1; i += 2)
            Box(model, new(.04f, .45f, .07f), centre + new Vector3(.16f * i, 0, .093f), iron);
    }

    private static void Crest(Node3D model, Vector3 centre, Color ground)
    {
        Color thread = ground.R * .213f + ground.G * .715f + ground.B * .072f > .55f ? new Color("#482f28") : new Color("#ffda81");
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector3 corner = centre + Vector3.Right * (sign * .245f);
            Beam(model, centre + Vector3.Up * .36f, corner, .055f, thread);
            Beam(model, centre - Vector3.Up * .36f, corner, .055f, thread);
        }
        Box(model, new(.145f, .18f, .065f), centre, thread);
    }

    private static void FlowerBox(Node3D model, Vector3 basePoint, Color flowers)
    {
        Box(model, new(1.25f, .28f, .35f), basePoint, Wood);
        Box(model, new(1.31f, .074f, .39f), basePoint + Vector3.Up * .125f, Wood.Lightened(.24f));
        for (int i = -2; i <= 2; i++)
        {
            Vector3 p = basePoint + new Vector3(i * .226f, .21f + .07f * (i & 1), .093f * (i % 2));
            Cone(model, .20f, .117f, .29f, p, (i & 1) == 1 ? new("#72954a") : new("#42703b"));
            var bloom=p+new Vector3(.032f,.16f,.075f);
            Cone(model,.048f,.041f,.092f,bloom,new Color("#dc9b3c"));
            if(model is BuildingParts parts)
                for(int j=0;j<5;j++)
                {
                    float angle=j*Mathf.Tau/5+i;
                    var petal=new Vector3(.064f*MathF.Cos(angle),.026f,.064f*MathF.Sin(angle));
                    parts.Collect(Shape("fruit",new(.056f,.077f,0)),bloom+petal, i==0 ? new("#f9c068") : flowers,0);
                }
        }
    }

    private static void Cask(Node3D model, Vector3 p)
    {
        Color staves = new("#96623a");
        Cone(model, .32f, .37f, .43f, p + Vector3.Up * .215f, staves);
        Cone(model, .37f, .32f, .43f, p + Vector3.Up * .645f, staves.Lightened(.065f));
        Cone(model, .293f, .293f, .034f, p + Vector3.Up * .858f, Wood);
        for (int i = -1; i <= 1; i += 2)
            Cone(model, .352f, .352f, .071f, p + Vector3.Up * (.43f + i * .31f), Dark);
    }

    private static void StreetDetails(Node3D model, BuildingKind kind, Color banner)
    {
        switch (kind)
        {
            case BuildingKind.TownHall:
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Lantern(model, HallLamp * new Vector3(sign, 1, 1), true);
                    Crest(model, new(1.46f * sign, 2.69f, 3.38f), banner);
                    FlowerBox(model, new(2.78f * sign, .71f, 3.06f), new("#ef6460"));
                    Box(model, new(.13f, .14f, .12f), new(.144f * sign, 1.26f, 2.78f), Brass);
                }
                Box(model, new(1.37f, .13f, .24f), new(0, 2.31f, 2.71f), Brass);
                break;
            case BuildingKind.House:
                FlowerBox(model, new(-.88f, .52f, 1.71f), new("#faeed6"));
                Cask(model, new(1.08f, 0, 1.78f));
                for (int sign = -1; sign <= 1; sign += 2)
                    Box(model, new(.22f, .68f, .076f), new(-.88f + .45f * sign, 1.13f, 1.54f), new("#39625d"), sign * .19f);
                break;
            case BuildingKind.Watchtower:
                Crest(model, new(0, 5.58f, 1.39f), banner);
                Lantern(model, TowerLamp, false);
                for (int side = -1; side <= 1; side += 2)
                    Beam(model, new(side * .87f, 4.06f, 1.03f), new(side * .87f, 4.77f, 1.45f), .175f, Oak);
                break;
            case BuildingKind.Gate:
                for (int sign = -1; sign <= 1; sign += 2)
                    Lantern(model, GateLamp * new Vector3(sign, 1, 1), false);
                break;
            case BuildingKind.Farmhouse:
                Cask(model, new(1.31f, 0, 2.28f));
                Window(model, new(-.89f, 1.36f, 1.56f), .65f, .66f, Linen);
                for (int i = 0; i < 3; i++)
                {
                    var tie = new Vector3(-1.4f + i * .45f, .51f, 1.97f);
                    Cone(model, .255f, .088f, .25f, tie, new("#cdaf77"));
                    Cone(model, .096f, .133f, .13f, tie + Vector3.Up * .17f, Linen);
                }
                break;
            case BuildingKind.Warehouse:
                Cask(model, new(1.52f, 0, 2.24f));
                Cask(model, new(.85f, 0, 2.35f));
                break;
            case BuildingKind.Barracks:
                for (int i = -1; i <= 1; i += 2)
                    Crest(model, new(1.3f * i, 1.28f, 2.01f), banner);
                break;
        }
    }

    private static ArrayMesh StallCover(bool close)
    {
        // The edge of each strip droops between sewn seams. The valance
        // turns vertically at the front beam and has a scalloped hem.
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        int columns = close ? 8 : 2, rows = close ? 12 : 2;
        Vector3 Cloth(int col,int row)
        {
            float u=col/(float)columns;
            float f=Math.Min(row,rows)/(float)rows;
            float fold=MathF.Sin(Mathf.Pi*u);
            float y=3.01f-.785f*f-.129f*MathF.Sin(f*Mathf.Pi)-.046f*fold;
            float z=-1.23f+2.635f*f;
            if(row>rows) {y-=.13f+.084f*fold;z+=.031f*fold;}
            return new((u-.5f)*.299f,y,z);
        }
        for(int j=0;j<=rows;j++)
        for(int i=0;i<columns;i++)
        {
            var a=Cloth(i,j); var b=Cloth(i+1,j); var c=Cloth(i+1,j+1); var d=Cloth(i,j+1);
            var n=j==rows?Vector3.Back:Vector3.Up;
            var color=Colors.White.Darkened(i==0 || i==columns-1 ? .08f : 0);
            Panel(s,a,b,c,d,n,color);
            Panel(s,a,b,c,d,-n,color.Darkened(.17f));
        }
        s.Index();
        return s.Commit();
    }

    private static void MarketStall(BuildingParts model, int index, Color banner, Color trim, Color roof)
    {
        float x = index * 1.52f;
        Color dyed = index switch { -1 => new("#a44c3c"), 0 => banner, _ => new("#26706a") };
        Color goods = index switch { -1 => new("#dea63b"), 0 => new("#b13c25"), _ => new("#8bad52") };
        for (int sign = -1; sign <= 1; sign += 2)
            Box(model, new(.10f, 2.07f, .10f), new(x + sign * .62f, 1.135f, 1.19f), Oak.Lerp(roof, .52f));
        Box(model, new(1.48f, .14f, .14f), new(x, 2.793f, -1.12f), trim);
        for (int bay = 0; bay < 5; bay++)
        {
            Color cloth = bay % 2 == 0 ? dyed : new("#f2dfb1");
            float offset = x + (bay - 2) * .298f;
            model.Collect(Shape("sailcloth",Vector3.One),new Transform3D(Basis.Identity,new(offset,0,0)),cloth,7);
            float pile = x + (bay - 2) * .205f;
            for(int j=0;j<3;j++)
            {
                var p=new Vector3(pile+.023f*(j%2),1.285f+.046f*j,1.31f-.19f*j);
                var tone=goods.Lightened(.057f*((bay+j)%3)).Darkened(.08f*j);
                model.Collect(Shape("fruit",new(.106f,.203f,0)),p,tone,0);
                Beam(model,p+Vector3.Up*.084f,p+new Vector3(.022f,.136f,0),.018f,Oak);
            }
        }
        Box(model, new(1.23f, .12f, 1.64f), new(x, 1.12f, .63f), Wood.Lightened(.17f));
        Box(model, new(1.16f, .09f, .06f), new(x, 1.20f, 1.44f), trim);
        if (index != 0) Lantern(model, MarketLamp * new Vector3(index, 1, 1), true);
    }
}
