using Godot;

namespace Sovereign.View;

internal sealed partial class Landscape
{
    // Layer offset boughs around an asymmetric spine. Each whorl has
    // drooping tips, with shaded undersides and brighter new growth.
    private static Mesh Conifer(float radius, float height)
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        var rng = new Random(216);
        for (int i = 0; i < 6; i++)
        {
            int count = 11 - i;
            float f = i / 6f;
            float y = height * (-.46f + f * .89f);
            float r = radius * (1 - f * .86f);
            var axis = new Vector3(.048f * Mathf.Sin(i), y, -.054f * f);
            var apex = axis + Vector3.Up * (height * (.36f - f * .10f));
            for (int j = 0; j < count; j++)
            {
                float a = (j + .15f * rng.NextSingle()) * Mathf.Tau / count + i * 1.86f;
                var along = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
                var side = along.Cross(Vector3.Up) * (r * 4.7f / count);
                var tip = axis + along * (r * (.78f + rng.NextSingle() * .31f)) -
                    Vector3.Up * (.06f + .19f * rng.NextSingle());
                var mid = axis + along * (r * .61f);
                var fork = mid + Vector3.Up * (.14f + .04f * rng.NextSingle());
                float baseTone = .66f + f * .23f + rng.NextSingle() * .15f;
                var tint = new Color(baseTone, baseTone, baseTone * .95f);
                Art.Triangle(s, apex, mid + side, fork, tint);
                Art.Triangle(s, apex, fork, mid - side, tint.Darkened(.09f));
                Art.Triangle(s, fork, mid + side, tip, tint.Lightened(.08f));
                Art.Triangle(s, fork, tip, mid - side, tint);
                Art.Triangle(s, axis, mid - side, tip, tint.Darkened(.28f));
                Art.Triangle(s, axis, tip, mid + side, tint.Darkened(.28f));
            }
        }
        s.Index();
        return s.Commit();
    }

    // A few overlapping crowns fill the canopy volume. Deliberately break
    // up their silhouette with smaller clusters on the sunlit outer edge.
    private static Mesh Crown(bool bush, bool leaves = false)
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        var rng = new Random(bush ? 315 : 93);
        void Spray(Vector3 at, float r, float light)
        {
            if (leaves) LeafSpray(s,at,r,Colors.White.Darkened(1-Math.Min(1,light)),
                341+(int)(at.X*79+at.Z*149+at.Y*53),bush);
            const int n = 7;
            Span<Vector3> ring = stackalloc Vector3[n];
            for (int k = 0; k < n; k++)
            {
                float a = k * Mathf.Tau / n;
                ring[k] = at + new Vector3(MathF.Cos(a), rng.NextSingle() * .47f - .2f, MathF.Sin(a)) *
                    (r * (.79f + .24f * rng.NextSingle()));
            }
            var top = at + new Vector3(.19f, .78f, .09f) * r;
            var bottom = at - Vector3.Up * (.73f * r);
            for (int k = 0; k < n; k++)
            {
                var a = ring[k]; var b = ring[(k + 1) % n];
                var tint = Colors.White.Darkened(1 - light + .08f * rng.NextSingle());
                Art.Triangle(s, top, a, b, tint);
                Art.Triangle(s, bottom, b, a, tint.Darkened(.16f));
                if (!bush)
                {
                    var leaf = a.Lerp(top, .24f);
                    var tip = a + (a - at) * .20f + Vector3.Up * r * .13f;
                    Art.Triangle(s, leaf, a.Lerp(b, .51f), tip, tint.Lightened(.18f));
                }
            }
        }
        Spray(new Vector3(0, .30f, 0), .67f, 1);
        for (int j = 0; j < (bush ? 7 : 11); j++)
        {
            float a = j * 2.39996f;
            float level = j % 3 * .22f - .25f;
            float r = .61f - level * .24f;
            Spray(new Vector3(r * MathF.Cos(a), level, r * MathF.Sin(a)), .4f + rng.NextSingle() * .16f,
                .9f + level * .34f + .06f * rng.NextSingle());
        }
        s.Index();
        return s.Commit();
    }

    private static ShaderMaterial MineralFinish(bool iron)
    {
        var material = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            render_mode cull_disabled, world_vertex_coords;
            uniform sampler2D strokes : repeat_enable, filter_linear_mipmap;
            uniform bool iron;
            varying vec3 rock;
            varying float height;
            void vertex() {
                rock = VERTEX;
                height = VERTEX.y - MODEL_MATRIX[3].y;
            }
            void fragment() {
                vec2 p = rock.xz + rock.y*vec2(.41,.69);
                vec4 dust = texture(strokes, p*.26);
                vec4 chips = texture(strokes, p*.56);
                float strata = dot(rock, vec3(.37,1.63,-.27)) + .98*dust.r + .56*chips.r;
                float vein = abs(fract(strata)-.50);
                float aa = min(.25, fwidth(strata));
                float streak = (1.-smoothstep(.024,.05+aa,vein)) * (1.-smoothstep(.14,.25,aa));
                float split = 1.-smoothstep(.01,.055+aa,abs(fract(strata+.27)-.5));
                vec3 surface = COLOR.rgb*(.42+.63*dust.g+.56*chips.g);
                vec3 inclusion = iron ? vec3(.29,.145,.064) : vec3(.122,.112,.095);
                surface += inclusion*streak* smoothstep(.27,.71,chips.r);
                surface *= 1.-.41*split*(1.-smoothstep(.08,.24,aa));
                float dark = smoothstep(-.31,.39,height+.33*(dust.r-.54));
                float lichen = (1.-dark)*smoothstep(.37,.71,dust.g+.32*(chips.r-.5));
                ALBEDO = mix(surface,vec3(.115,.132,.056),lichen*.57)*mix(.47,1.,dark);
                vec2 chip = (chips.gb-.48)*.42+(dust.rg-.5)*.26;
                NORMAL = normalize(NORMAL+mat3(VIEW_MATRIX)*vec3(chip.x,0.,chip.y));
                METALLIC = iron ? .26+.38*streak : 0.;
                ROUGHNESS = iron ? .69 - .28*streak : .93;
            }
            """ } };
        material.SetShaderParameter("iron", iron);
        material.SetShaderParameter("strokes", SurfaceDetail.Tile);
        return material;
    }

    private static Mesh Outcrop(bool ore, bool close = false)
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        var rng = new Random(628);
        int facets = close ? 14 : 7;
        Color rock = ore ? new("#875337") : new("#787977");
        Color seam = ore ? new("#c7844d") : new("#acaaa2");
        for (int i = 0; i < 6; i++)
        {
            float a = i * 2.39996f;
            Vector3 centre = i == 0 ? Vector3.Zero : new(MathF.Cos(a) * .88f, -.28f, MathF.Sin(a) * .86f);
            float r = i == 0 ? 1 : .23f + rng.NextSingle() * .31f;
            var top = centre + new Vector3(.12f, .71f, -.12f) * r;
            Vector3 Edge(int k, bool lower)
            {
                float angle = k % facets * Mathf.Tau / facets;
                float height = lower ? -.74f : .33f + .23f * Mathf.Cos(3 * angle + i);
                float fracture = 1 + .17f * Mathf.Sin(5 * angle + i);
                return centre + new Vector3(MathF.Cos(angle) * fracture, height, Mathf.Sin(angle) * fracture) * r * (lower ? 1 : .76f);
            }
            // Keep the same radius and seam colours at both distances.
            float shade = 0;
            for (int k = 0; k < facets; k++)
            {
                var p = Edge(k, false); var q = Edge(k + 1, false);
                var l = Edge(k, true); var m = Edge(k + 1, true);
                if (!close || k % 2 == 0) shade = rng.NextSingle() * .45f;
                var tint = rock.Lerp(seam, shade);
                if (close)
                {
                    var a1 = p.Lerp(top, .38f) + Vector3.Up * (.092f*r);
                    var b1 = q.Lerp(top, .38f) + Vector3.Up * (.092f*r);
                    Art.Triangle(s, top, a1, b1, tint.Lightened(.13f));
                    Art.Triangle(s, a1, p, q, tint.Lightened(.055f));
                    Art.Triangle(s, a1, q, b1, tint.Lightened(.08f));
                }
                else Art.Triangle(s, top, p, q, tint.Lightened(.11f));
                Art.Triangle(s, p, l, m, tint.Darkened(.13f));
                Art.Triangle(s, q, p, m, tint);
            }
        }
        return s.Commit();
    }
}
