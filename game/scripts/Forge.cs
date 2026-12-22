using System;
using System.Collections.Generic;
using Godot;

namespace RaidFight;

/// <summary>Builds every hand-made mesh and material: stone, rock, armor plates, blades.</summary>
public static class Forge
{
    private static NoiseTexture2D? _noise;
    private static Shader? _painted;

    public static NoiseTexture2D Noise => _noise ??= new NoiseTexture2D
    {
        Width = 512, Height = 512, Seamless = true, GenerateMipmaps = true, Normalize = true,
        Noise = new FastNoiseLite { Seed = 11, Frequency = 0.012f, FractalOctaves = 4, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth },
    };

    public static ShaderMaterial Shaded(string shader)
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/{shader}.gdshader") };
        m.SetShaderParameter("noise", Noise);
        return m;
    }

    public static ShaderMaterial Paint(Color color, float brush = 0.4f, float scale = 1.2f, float rough = 0.75f,
        float metal = 0f, float crack = 0f, float groundFade = 0f, float rim = 0.25f, Color? crackColor = null)
    {
        _painted ??= GD.Load<Shader>("res://shaders/painted.gdshader");
        var m = new ShaderMaterial { Shader = _painted };
        m.SetShaderParameter("noise", Noise);
        m.SetShaderParameter("base", color);
        m.SetShaderParameter("brush", brush);
        m.SetShaderParameter("brush_scale", scale);
        m.SetShaderParameter("rough", rough);
        m.SetShaderParameter("metal", metal);
        m.SetShaderParameter("crack", crack);
        m.SetShaderParameter("ground_fade", groundFade);
        m.SetShaderParameter("rim", rim);
        if (crackColor is Color cc) m.SetShaderParameter("crack_color", cc);
        return m;
    }

    public static ShaderMaterial Glow(Color color, float power)
    {
        ShaderMaterial m = Paint(color, 0.2f);
        m.SetShaderParameter("glow", color);
        m.SetShaderParameter("glow_power", power);
        return m;
    }

    public static MeshInstance3D Part(Mesh mesh, Material mat, Vector3 at = default, Vector3 turn = default, Vector3? scale = null) =>
        new() { Mesh = mesh, MaterialOverride = mat, Position = at, RotationDegrees = turn, Scale = scale ?? Vector3.One };

    /// <summary>Spins a (radius, height) profile. Few sides plus flat shading gives chunky cut stone.</summary>
    public static ArrayMesh Lathe(IReadOnlyList<Vector2> profile, int sides, bool smooth = false, float jitter = 0f, int seed = 0, float arc = MathF.Tau)
    {
        var rng = new Random(seed);
        var rings = new Vector3[profile.Count, sides + 1];
        for (int i = 0; i < profile.Count; i++)
        {
            for (int s = 0; s <= sides; s++)
            {
                float a = arc * s / sides;
                float r = profile[i].X + ((float)rng.NextDouble() - 0.5f) * jitter * (profile[i].X > 0.01f ? 1 : 0);
                rings[i, s] = new Vector3(MathF.Cos(a) * r, profile[i].Y + ((float)rng.NextDouble() - 0.5f) * jitter * 0.6f, MathF.Sin(a) * r);
            }
            if (arc >= MathF.Tau - 0.001f) rings[i, sides] = rings[i, 0];
        }
        var st = Begin(smooth);
        for (int i = 0; i + 1 < profile.Count; i++)
        for (int s = 0; s < sides; s++)
            Quad(st, rings[i, s + 1], rings[i, s], rings[i + 1, s], rings[i + 1, s + 1]);
        return End(st);
    }

    /// <summary>A chiselled boulder: a sphere cut by random planes, so it gets facets rather than lumps.</summary>
    public static ArrayMesh Rock(int seed, float chisel = 0.75f, int cuts = 16)
    {
        var rng = new Random(seed);
        var planes = new List<(Vector3 N, float D)>();
        for (int i = 0; i < cuts; i++)
        {
            var n = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f).Normalized();
            planes.Add((n, Mathf.Lerp(chisel, 1f, (float)rng.NextDouble())));
        }
        Vector3 Shape(float u, float v)
        {
            float th = u * MathF.Tau, ph = v * MathF.PI;
            var p = new Vector3(MathF.Sin(ph) * MathF.Cos(th), MathF.Cos(ph), MathF.Sin(ph) * MathF.Sin(th));
            float r = 1f;
            foreach ((Vector3 n, float d) in planes)
            {
                float k = p.Dot(n);
                if (k > 0.01f) r = MathF.Min(r, d * 0.9f / k);
            }
            return p * r;
        }
        const int U = 28, V = 18;
        var st = Begin(false);
        for (int v = 0; v < V; v++)
        for (int u = 0; u < U; u++)
            Quad(st, Shape((float)(u + 1) / U, (float)(v + 1) / V), Shape((float)u / U, (float)(v + 1) / V),
                Shape((float)u / U, (float)v / V), Shape((float)(u + 1) / U, (float)v / V));
        return End(st);
    }

    /// <summary>A flat outline with a raised centre ridge on both faces: blades, axe heads, shield plates.</summary>
    public static ArrayMesh Ridge(IReadOnlyList<Vector2> outline, float thickness, Vector2? centre = null, float bevel = 0.72f)
    {
        Vector2 c = centre ?? Vector2.Zero;
        if (centre is null) { foreach (Vector2 p in outline) c += p; c /= outline.Count; }
        float area = 0;
        for (int i = 0; i < outline.Count; i++) area += outline[i].Cross(outline[(i + 1) % outline.Count]);
        if (area < 0) { var turned = new List<Vector2>(outline); turned.Reverse(); outline = turned; }
        var st = Begin(false);
        for (int i = 0; i < outline.Count; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
            Vector2 ai = c + (a - c) * bevel, bi = c + (b - c) * bevel;
            foreach (float z in new[] { 1f, -1f })
            {
                Vector3 A = new(a.X, a.Y, 0), B = new(b.X, b.Y, 0), Ai = new(ai.X, ai.Y, z * thickness * 0.8f), Bi = new(bi.X, bi.Y, z * thickness * 0.8f), C = new(c.X, c.Y, z * thickness);
                if (z > 0) { Quad(st, A, B, Bi, Ai); Tri(st, Ai, Bi, C); }
                else { Quad(st, B, A, Ai, Bi); Tri(st, Bi, Ai, C); }
            }
        }
        return End(st);
    }

    /// <summary>Fuses all still meshes below a node into one mesh per material. Scenery costs a handful of draw calls instead of hundreds.</summary>
    public static Node3D Merge(Node3D root)
    {
        var tools = new Dictionary<Material, SurfaceTool>();
        void Walk(Node n, Transform3D at)
        {
            if (n is Node3D n3 && n != root) at *= n3.Transform;
            if (n is MeshInstance3D { MaterialOverride: Material m, Mesh: Mesh mesh })
            {
                if (!tools.TryGetValue(m, out SurfaceTool? st)) { tools[m] = st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); }
                st.AppendFrom(mesh, 0, at);
            }
            foreach (Node c in n.GetChildren()) Walk(c, at);
        }
        Walk(root, Transform3D.Identity);
        var merged = new Node3D();
        foreach ((Material m, SurfaceTool st) in tools) merged.AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = m });
        root.Free();
        return merged;
    }

    private static SurfaceTool Begin(bool smooth)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetSmoothGroup(smooth ? 0u : uint.MaxValue);
        return st;
    }

    private static ArrayMesh End(SurfaceTool st)
    {
        st.GenerateNormals();
        return st.Commit();
    }

    // Godot front faces wind clockwise; callers pass counter-clockwise outlines.
    private static void Tri(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c)
    {
        if ((b - a).Cross(c - a).LengthSquared() < 1e-12f) return;
        st.AddVertex(a); st.AddVertex(c); st.AddVertex(b);
    }

    private static void Quad(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Tri(st, a, b, c);
        Tri(st, a, c, d);
    }
}
