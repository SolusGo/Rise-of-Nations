using Godot;

namespace Sovereign.View;

internal static partial class UnitModels
{
    private static readonly Color Iron = new("#a4adb2"), Steel = new("#647179"), Leather = new("#77533e");
    private static readonly Color Wood = new("#97704a"), Brass = new("#d6b581"), Canvas = new("#c2b793");

    public static Mesh Tunic(bool close = false) => Mesh(mesh =>
    {
        Loft(mesh, [(-0.42f, 0.27f, 0.18f), (-0.17f, 0.22f, 0.17f), (0.02f, 0.24f, 0.18f),
            (0.23f, 0.30f, 0.20f), (0.37f, 0.25f, 0.16f), (0.42f, 0.13f, 0.13f)], Colors.White, facets: close ? 20 : 10);
        if (close)
        {
            var trim = Colors.White.Darkened(.23f);
            Loft(mesh,[(-.421f,.272f,.184f),(-.386f,.268f,.184f)],trim,facets:20);
            for (int i=-1;i<=1;i+=2)
            {
                Bar(mesh,new(i*.11f,.387f,.122f),new(0,.255f,.20f),.021f,trim);
                Bar(mesh,new(i*.177f,-.359f,.131f),new(i*.119f,-.14f,.149f),.017f,trim);
            }
        }
        Box(mesh, new(0.41f, 0.032f, 0.07f), new(0, -0.37f, 0.15f), Colors.White.Darkened(0.22f));
        Loft(mesh, [(.33f,.255f,.19f),(.39f,.206f,.166f),(.434f,.148f,.145f)], new Color("#ffe7b8"), facets: close ? 20 : 10);
        for (int i = 0; i < 3; i++)
            Box(mesh, new(.033f,.034f,.032f), new(0, .285f - i * .075f, .197f), Brass);
    });

    public static Mesh Head(bool close = false) => Mesh(mesh =>
    {
        Loft(mesh, [(-0.22f, 0.09f, 0.115f), (-0.14f, 0.142f, 0.133f), (0.02f, 0.17f, 0.15f),
            (0.14f, 0.15f, 0.13f), (0.21f, 0.10f, 0.10f)], Colors.White, facets: close ? 20 : 10);
        Vector3 bridge = new(0,.049f,.148f), tip = new(0,-.031f,.19f);
        Vector3 right = new(.031f,-.039f,.139f), left = new(-.031f,-.039f,.139f);
        TwoSided(mesh, bridge, tip, right, Colors.White);
        TwoSided(mesh, bridge, left, tip, Colors.White);
        TwoSided(mesh, tip, left, right, Colors.White.Darkened(.2f));
        foreach (int side in new[] { -1, 1 })
        {
            Box(mesh, new(0.042f, 0.055f, 0.052f), new(side * 0.164f, -0.009f, 0), Colors.White.Darkened(0.10f));
            Box(mesh, new(.042f, .031f, .023f), new(side * .067f, .035f, .146f), new Color("#483836"));
            Box(mesh, new(.068f, .013f, .023f), new(side * .067f, .071f, .139f), new Color("#71493b"));
            Bar(mesh, new(0, -.092f, .145f), new(side * .049f, -.081f, .141f), .012f, new Color("#a45649"));
        }
    });

    public static Mesh Hair(bool close = false) => Mesh(mesh =>
    {
        Loft(mesh, [(.086f,.174f,.158f), (.167f,.17f,.151f), (.237f,.10f,.094f)], Colors.White, facets: close ? 20 : 10);
        Loft(mesh, [(-.143f,.158f,.158f), (.02f,.184f,.17f), (.131f,.174f,.156f)], Colors.White.Darkened(.14f), true, facets: close ? 20 : 10);
        if (close)
        {
            for (int i=0;i<11;i++)
            {
                float a=1.13f+i*.39f;
                Vector3 r=new(MathF.Sin(a),0,MathF.Cos(a));
                Vector3 side=r.Cross(Vector3.Up)*.041f;
                Vector3 root=r*.167f+Vector3.Up*.136f;
                Vector3 point=r*.182f-Vector3.Up*(.058f+.018f*(i%4));
                var mid=root.Lerp(point,.54f)+r*.026f;
                Art.Triangle(mesh,root-side,point,mid,Colors.White.Darkened(.12f));
                Art.Triangle(mesh,root+side,mid,point,Colors.White.Darkened(.23f));
            }
        }
        Box(mesh, new(.097f,.108f,.065f), new(-.119f,.09f,.106f), Colors.White, new Basis(Vector3.Back,.36f));
    });

    public static Mesh Cap(bool close = false) => Mesh(mesh =>
    {
        Loft(mesh, [(-0.10f, .21f, .20f), (-0.058f, .24f, .21f), (-0.03f, .205f, .17f),
            (.074f, .17f, .15f), (.105f, .11f, .10f)], Colors.White, facets: close ? 20 : 10);
        Loft(mesh, [(-.094f,.245f,.225f),(-.069f,.254f,.23f)], Leather, facets: close ? 20 : 10);
        Loft(mesh, [(-.042f,.215f,.183f),(.003f,.203f,.173f)], Colors.White.Darkened(.29f), facets: close ? 20 : 10);
    });

    public static Mesh Helmet(bool close = false) => Mesh(mesh =>
    {
        Loft(mesh, [(-.09f, .198f, .19f), (-.045f, .207f, .20f), (.045f, .199f, .19f),
            (.15f, .165f, .16f), (.235f, .081f, .083f), (.258f, .037f, .042f)], Steel, facets: close ? 20 : 10);
        Loft(mesh, [(-.21f,.215f,.201f),(-.149f,.208f,.196f),(-.043f,.21f,.199f)], Steel.Darkened(.25f), true, facets: close ? 20 : 10);
        Loft(mesh, [(-.073f, .223f, .214f), (-.031f, .213f, .209f)], Iron, facets: close ? 20 : 10);
        Loft(mesh, [(-.035f,.216f,.211f),(-.012f,.214f,.208f)], Brass, facets: close ? 20 : 10);
        if (close)
        {
            for (int i=0;i<12;i++)
            {
                float a=i*Mathf.Tau/12;
                var pos=new Vector3(MathF.Sin(a)*.221f,-.051f,MathF.Cos(a)*.209f);
                Box(mesh,new(.021f,.021f,.018f),pos,Brass,new Basis(Vector3.Up,a));
            }
        }
        Box(mesh, new(.057f, .22f, .045f), new(0, -.094f, .202f), Iron);
        foreach (int side in new[] { -1, 1 })
            Box(mesh, new(.065f, .16f, .104f), new(side * .168f, -.10f, .036f), Steel);
        Bar(mesh, new(0, .046f, .196f), new(0, .264f, .04f), .044f, Brass);
        Bar(mesh, new(0, .264f, .04f), new(0, .195f, -.13f), .044f, Brass);
    });

    public static Mesh Hood(bool close = false) => Mesh(mesh =>
    {
        Loft(mesh, [(-.26f, .241f, .21f), (-.13f, .218f, .206f), (.03f, .211f, .204f)], Colors.White, true, facets: close ? 20 : 10);
        Loft(mesh, [(.021f,.221f,.219f), (.066f,.211f,.213f), (.154f,.165f,.173f), (.205f,.094f,.083f)], Colors.White, facets: close ? 20 : 10);
        Loft(mesh, [(.006f,.223f,.222f),(.042f,.225f,.23f)], Colors.White.Darkened(.20f), facets: close ? 20 : 10);
    });

    public static Mesh Vest(bool close = false) => Mesh(mesh =>
    {
        Loft(mesh, [(-.19f, .242f, .172f), (.03f, .264f, .197f), (.30f, .303f, .207f), (.37f, .185f, .154f)], Steel, facets: close ? 20 : 10);
        for (int y = 0; y < 4; y++)
        for (int x = -2; x <= 2; x++)
            Box(mesh, new Vector3(.065f, .058f, .029f), new Vector3(x * .078f, .24f - y * .084f, .206f - Math.Abs(x) * .015f),
                (x + y) % 2 == 0 ? Iron : Steel.Lightened(.17f));
        foreach (int side in new[] { -1, 1 })
            Box(mesh, new(.095f, .26f, .045f), new(side * .177f, .13f, .16f), Leather);
    });

    public static Mesh Belt() => Mesh(mesh =>
    {
        Loft(mesh, [(-.044f, .251f, .18f), (.044f, .255f, .186f)], Leather);
        Box(mesh, new(.105f, .083f, .035f), new(0, 0, .192f), Brass);
        Box(mesh, new(.058f, .046f, .033f), new(0, 0, .21f), Leather);
        Box(mesh, new(.15f, .15f, .13f), new(-.203f, -.071f, -.025f), Wood);
    });

    public static Mesh Apron() => Mesh(mesh =>
    {
        Box(mesh, new(.35f, .50f, .054f), new(0, -.05f, .18f), Canvas);
        foreach (int side in new[] { -1, 1 })
            Box(mesh, new(.045f, .29f, .046f), new(side * .13f, .21f, .17f), Leather);
        Box(mesh, new(.28f, .045f, .055f), new(0, -.19f, .211f), Canvas.Darkened(.25f));
    });

    public static Mesh Shield() => Mesh(mesh =>
    {
        Vector2[] edge = [new(-.33f, .33f), new(0, .43f), new(.33f, .33f), new(.29f, -.15f), new(.14f, -.35f),
            new(0, -.44f), new(-.14f, -.35f), new(-.29f, -.15f)];
        for (int i = 0; i < edge.Length; i++)
        {
            var a = edge[i];
            var b = edge[(i + 1) % edge.Length];
            TwoSided(mesh, new(a.X, a.Y, .015f), new(b.X, b.Y, .015f), new(0, 0, .055f), Colors.White.Darkened(.22f));
            TwoSided(mesh, new(a.X * .89f, a.Y * .89f, .042f), new(b.X * .89f, b.Y * .89f, .042f),
                new(0, 0, .075f), Colors.White);
        }
        Box(mesh, new(.047f, .65f, .029f), new(0, -.01f, .081f), Brass);
        Box(mesh, new(.52f, .047f, .029f), new(0, .14f, .081f), Brass);
        for (int i = 0; i < 10; i++)
        {
            float a = i * Mathf.Tau / 10, b = (i+1) * Mathf.Tau / 10;
            Vector3 p = new(.101f * MathF.Sin(a), .06f + .101f * MathF.Cos(a), .095f);
            Vector3 q = new(.101f * MathF.Sin(b), .06f + .101f * MathF.Cos(b), .095f);
            Art.Triangle(mesh, p, q, new(0,.06f,.177f), i%2 == 0 ? Iron : Steel.Lightened(.22f));
        }
        for (int i = 0; i < edge.Length; i++)
        {
            var a = edge[i];
            var b = edge[(i+1)%edge.Length];
            Bar(mesh, new(a.X, a.Y, .036f), new(b.X, b.Y, .036f), .036f, Brass);
        }
    });

    public static Mesh Blade(bool shortBlade) => Mesh(mesh =>
    {
        float length = shortBlade ? .43f : .71f;
        Box(mesh, new(.073f, .23f, .07f), new(0, -.064f, 0), Leather);
        Box(mesh, new(.27f, .063f, .075f), new(0, .062f, 0), Brass);
        Box(mesh, new(.095f, .07f, .09f), new(0, -.204f, 0), Steel);
        Loft(mesh, [(.09f, .065f, .032f), (.17f, .077f, .038f), (length - .08f, .057f, .030f), (length, .004f, .004f)], Iron, false, 4);
    });

    public static Mesh Bow() => Mesh(mesh =>
    {
        Vector3[] curve = [new(0,-.61f,-.05f), new(0,-.48f,.06f), new(0,-.28f,.135f), new(0,0,.17f),
            new(0,.28f,.135f), new(0,.48f,.06f), new(0,.61f,-.05f)];
        for (int i = 1; i < curve.Length; i++)
            Bar(mesh, curve[i-1], curve[i], i is 1 or 6 ? .048f : .068f, Wood);
        Box(mesh, new(.088f, .18f, .085f), new(0, 0, .17f), Leather);
    });

    public static Mesh Quiver() => Mesh(mesh =>
    {
        Loft(mesh, [(-.34f, .095f, .095f), (.29f, .131f, .119f), (.34f, .128f, .117f)], Leather, false, 7);
        Loft(mesh, [(.264f,.134f,.123f),(.306f,.136f,.123f)], Brass, false, 7);
        for (int i = -2; i <= 2; i++)
        {
            Vector3 top = new(i * .057f, .58f + MathF.Sin(i * 4) * .041f, i%2 * .054f);
            Bar(mesh, new(i*.032f,.21f,0), top, .018f, Wood);
            foreach (int s in new[] { -1, 1 })
                TwoSided(mesh, top, top + new Vector3(s * .039f, -.046f, .021f), top - Vector3.Up*.119f, Canvas);
        }
    });

    public static Mesh Tool(bool pick, bool hammer) => Mesh(mesh =>
    {
        Box(mesh, new(.061f, .74f, .061f), new(0, .22f, 0), Wood);
        if (hammer)
        {
            Box(mesh, new(.34f, .16f, .145f), new(0, .57f, 0), Wood.Darkened(.18f));
            Box(mesh, new(.052f, .171f, .15f), new(-.153f, .57f, 0), Iron);
        }
        else if (pick)
        {
            Box(mesh, new(.36f, .072f, .071f), new(0, .57f, 0), Steel);
            Bar(mesh, new(.15f, .57f, 0), new(.28f, .48f, 0), .052f, Iron);
            Bar(mesh, new(-.15f, .57f, 0), new(-.25f, .51f, 0), .052f, Iron);
        }
        else
        {
            Box(mesh, new(.23f, .18f, .068f), new(.083f, .57f, 0), Steel);
            Box(mesh, new(.05f, .23f, .074f), new(.211f, .567f, 0), Iron);
        }
    });

    public static Mesh Sickle() => Mesh(mesh =>
    {
        Box(mesh, new(.056f, .26f, .056f), new(0, .07f, 0), Wood);
        Vector3[] v = [new(0,.20f,0), new(.14f,.34f,0), new(.30f,.33f,0), new(.39f,.23f,0)];
        for (int i = 1; i < v.Length; i++) Bar(mesh, v[i - 1], v[i], .049f, Iron);
    });

    public static Mesh Bundle() => Mesh(mesh =>
    {
        Box(mesh, new(.55f, .34f, .31f), Vector3.Zero, Wood);
        for (int i = -1; i <= 1; i++)
            Box(mesh, new(.51f, .027f, .034f), new(0, i * .102f, .169f), Wood.Lightened(.2f));
        foreach (int side in new[] { -1, 1 })
            Box(mesh, new(.06f, .38f, .345f), new(side * .19f, 0, 0), Leather.Darkened(.18f));
    });

    public static Mesh Timber() => Mesh(mesh =>
    {
        for (int layer = 0; layer <= 1; layer++)
        for (int row = 0; row < 3 - layer; row++)
        {
            float z = (row - (2 - layer) * .5f) * .14f;
            float y = layer * .12f - .073f;
            var log = new Vector3(0, y, z);
            Box(mesh, new(.57f, .115f, .119f), log, Wood.Darkened(.08f + row * .046f));
            foreach (int side in new[] { -1, 1 })
            {
                Box(mesh, new(.018f, .097f, .10f), log + new Vector3(side * .292f, 0, 0), Canvas.Darkened(.15f));
                Box(mesh, new(.020f, .044f, .056f), log + new Vector3(side * .305f, 0, 0), Wood);
            }
        }
        foreach (int side in new[] { -1, 1 })
        {
            Box(mesh, new(.057f, .038f, .39f), new(side * .17f, .113f, 0), Leather);
            Box(mesh, new(.057f, .21f, .029f), new(side * .17f, -.018f, .2f), Leather);
        }
    });

    public static Mesh Basket() => Mesh(mesh =>
    {
        Loft(mesh, [(-.13f, .16f, .12f), (.045f, .235f, .18f), (.11f, .247f, .185f)], Wood);
        Loft(mesh, [(.07f, .246f, .182f), (.106f, .251f, .188f), (.125f, .24f, .18f)], Canvas.Darkened(.12f));
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.Tau / 8;
            Box(mesh, new(.075f, .085f, .089f), new(Mathf.Cos(a) * .145f, .127f + i % 3 * .025f, Mathf.Sin(a) * .105f),
                i % 3 == 0 ? new Color("#a85848") : new Color("#a6a160"));
        }
    });

    private static Mesh Mesh(Action<SurfaceTool> geometry, bool shareNormals = false)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Godot.Mesh.PrimitiveType.Triangles);
        geometry(mesh);
        // Packed uniforms have a face normal in the fragment shader.
        // Merge vertices across edges, retaining the UV joint and material.
        if (shareNormals) mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    private static void TwoSided(SurfaceTool mesh, Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        Art.Triangle(mesh, a, b, c, color);
        Art.Triangle(mesh, a, c, b, color);
    }

    private static void Loft(SurfaceTool mesh, (float Y, float X, float Z)[] rings, Color color, bool openFront = false, int facets = 10)
    {
        Vector3 At(int ring, int facet)
        {
            var (y, x, z) = rings[ring];
            float angle = Mathf.Tau * (facet + .5f) / facets;
            return new Vector3(Mathf.Sin(angle) * x, y, Mathf.Cos(angle) * z);
        }
        void Smooth(int ring,int edge)
        {
            var p = At(ring,edge);
            var tangent = At(ring,edge+1)-At(ring,edge-1);
            var rise = At(Math.Min(ring+1,rings.Length-1),edge)-At(Math.Max(0,ring-1),edge);
            mesh.SetNormal(tangent.Cross(rise).Normalized());
            mesh.AddVertex(p);
        }
        for (int i = 0; i < facets; i++)
        {
            if (openFront && Math.Min(i+1,facets-i-1) <= (int)(.15f*facets))
                continue;
            for (int r = 1; r < rings.Length; r++)
            {
                // Round only the close models. Packed ranks retain their
                // dedicated flat faces, UV joint data and vertex budgets.
                if (facets >= 16)
                {
                    mesh.SetColor(color.SrgbToLinear());
                    Smooth(r-1,i); Smooth(r,i+1); Smooth(r-1,i+1);
                    Smooth(r-1,i); Smooth(r,i); Smooth(r,i+1);
                    continue;
                }
                var a = At(r - 1, i);
                var b = At(r - 1, i + 1);
                var c = At(r, i + 1);
                var d = At(r, i);
                Art.Triangle(mesh, a, c, b, color);
                Art.Triangle(mesh, a, d, c, color);
            }
            var top = new Vector3(0, rings[^1].Y, 0);
            Art.Triangle(mesh, top, At(rings.Length - 1, i + 1), At(rings.Length - 1, i), color);
        }
    }

    private static void Bar(SurfaceTool mesh, Vector3 from, Vector3 to, float thickness, Color color)
    {
        var along = (to - from).Normalized();
        var side = along.Cross(Math.Abs(along.Z) > .92f ? Vector3.Right : Vector3.Forward).Normalized();
        Box(mesh, new Vector3(thickness, from.DistanceTo(to) + .015f, thickness),
            from.Lerp(to, .5f), color, new Basis(side, along, side.Cross(along)));
    }

    private static void Box(SurfaceTool mesh, Vector3 size, Vector3 center, Color color, Basis? basis = null)
    {
        Vector3 At(int corner) => center + (basis ?? Basis.Identity) * new Vector3(
            ((corner & 1) == 0 ? -.5f : .5f) * size.X, ((corner & 2) == 0 ? -.5f : .5f) * size.Y,
            ((corner & 4) == 0 ? -.5f : .5f) * size.Z);
        ReadOnlySpan<int> faces = [0, 2, 3, 1, 4, 5, 7, 6, 0, 4, 6, 2, 1, 3, 7, 5, 0, 1, 5, 4, 2, 6, 7, 3];
        for (int i = 0; i < faces.Length; i += 4)
        {
            var a = At(faces[i]); var b = At(faces[i + 1]); var c = At(faces[i + 2]); var d = At(faces[i + 3]);
            Art.Triangle(mesh, a, c, b, color);
            Art.Triangle(mesh, a, d, c, color);
        }
    }
}
