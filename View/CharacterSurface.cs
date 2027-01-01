using Godot;

namespace Sovereign.View;

internal static partial class UnitModels
{
    // Build each design once, in local joint space. Share vertices and smooth
    // only within a continuous piece. Trim, collars and soles keep crisp edges.
    private readonly record struct Section(float Y, float X, float Z, float Depth = 0, float Shift = 0, float Value = 1);
    private readonly record struct Sample(Vector3 Position, Color Tint);

    private static void Patch(SurfaceTool mesh, int across, int rows, Func<int,int,Sample> sample,
        bool wrap = false, bool crown = false, bool baseCap = false, float sky = 0)
    {
        int columns = wrap ? across : across + 1;
        int Index(int x, int y) => y * columns + (wrap ? (x + columns) % columns : Math.Clamp(x,0,across));
        var points = new Vector3[columns * rows];
        var normals = new Vector3[points.Length];
        var colors = new Color[points.Length];
        for (int j=0; j<rows; j++)
        for (int i=0; i<columns; i++)
        {
            int k=Index(i,j);
            var p=sample(i,j);
            points[k]=p.Position;
            colors[k]=p.Tint.SrgbToLinear();
        }
        for (int j=0; j<rows; j++)
        for (int i=0; i<columns; i++)
        {
            var tangent=points[Index(i+1,j)]-points[Index(i-1,j)];
            var rise=points[Index(i,Math.Min(j+1,rows-1))]-points[Index(i,Math.Max(j-1,0))];
            var n=tangent.Cross(rise).Normalized();
            normals[Index(i,j)]=sky>0 ? (n+Vector3.Up*sky).Normalized() : n;
        }
        void Vertex(int n)
        {
            mesh.SetColor(colors[n]);
            mesh.SetNormal(normals[n]);
            mesh.AddVertex(points[n]);
        }
        for (int j=1; j<rows; j++)
        for (int i=0; i<across; i++)
        {
            int a=Index(i,j-1), b=Index(i+1,j-1), c=Index(i+1,j), d=Index(i,j);
            Vertex(a); Vertex(c); Vertex(b);
            Vertex(a); Vertex(d); Vertex(c);
        }
        if (crown) CapRing(rows-1);
        if (baseCap) CapRing(0);
        void CapRing(int row)
        {
            Vector3 centre=default;
            Color tint=default;
            Vector3 normal=default;
            // The shield boss, tool heads and bedroll have rotated axes.
            for(int i=0;i<columns;i++)
            {
                int k=Index(i,row);
                centre+=points[k];
                tint+=colors[k];
                normal+=points[k].Cross(points[Index(i+1,row)]);
            }
            centre/=columns;
            tint/=columns;
            normal=(row==0?-normal:normal).Normalized();
            for(int i=0;i<across;i++)
            {
                int a=Index(i,row), b=Index(i+1,row);
                mesh.SetNormal(normal);
                mesh.SetColor(tint);
                mesh.AddVertex(centre);
                Vertex(row==0?a:b); Vertex(row==0?b:a);
            }
        }
    }

    // Front is +Z. The same seam vertex serves the first and last segment.
    private static void Shell(SurfaceTool mesh, int n, Section[] cuts, Color color,
        Func<Vector3,float,int,Vector3>? shape = null, bool crown = false, bool baseCap = false,
        Func<float,int,float>? shading = null, float sky = 0)
    {
        Patch(mesh,n,cuts.Length,(i,j) =>
        {
            float a=i*Mathf.Tau/n;
            var s=cuts[j];
            var p=new Vector3(MathF.Sin(a)*s.X+s.Shift,s.Y,MathF.Cos(a)*s.Z+s.Depth);
            float shade=s.Value*(shading?.Invoke(a,j) ?? 1);
            return new(shape?.Invoke(p,a,j) ?? p, new Color(color.R*shade,color.G*shade,color.B*shade));
        },true,crown,baseCap,sky);
    }

    // Thin raised piping and straps follow the contour of the underlying cloth.
    private static void Tape(SurfaceTool mesh, Vector3[] path, float width, Color dye, Vector3 outward)
    {
        Patch(mesh,2,path.Length,(i,j) =>
        {
            var delta=path[Math.Min(path.Length-1,j+1)]-path[Math.Max(0,j-1)];
            var tangent=delta.Cross(outward).Normalized();
            return new(path[j]+tangent*((i-1)*width*.5f)+outward*(i==1?width*.1f:0),
                i==0?dye.Darkened(.18f):dye);
        });
    }

    private static void Stud(SurfaceTool s,Vector3 at,Vector3 outward,float size,Color color)
    {
        var across=(MathF.Abs(outward.Y)<.9f?Vector3.Up:Vector3.Right).Cross(outward).Normalized()*size;
        var up=outward.Cross(across);
        var tip=at+outward*(size*.58f);
        Art.Triangle(s,at+up,at+across,tip,color);
        Art.Triangle(s,at+across,at-up,tip,color);
        Art.Triangle(s,at-up,at-across,tip,color.Darkened(.12f));
        Art.Triangle(s,at-across,at+up,tip,color);
    }
}
