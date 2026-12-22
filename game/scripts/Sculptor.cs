using System;
using System.Collections.Generic;
using Godot;

namespace RaidFight;

/// <summary>What a surface is made of. Baked into the vertices, so a whole armored character is one mesh and one draw call.</summary>
public readonly record struct Mat(Color Color, float Metal = 0f, float Rough = 0.8f, float Glow = 0f, float Sway = 0f)
{
    public Mat Tint(float k) => this with { Color = new Color(Color.R * k, Color.G * k, Color.B * k) };
}

/// <summary>One cross section of a <see cref="Sculptor.Loft"/>: centre, half-width and half-depth axes, and how it follows the bones.</summary>
public readonly record struct Ring(Vector3 C, Vector3 U, Vector3 V, Bone A, Bone B = Bone.Hips, float Blend = 0f, Mat? Mat = null);

/// <summary>Builds a skinned character mesh out of lofts, curved plates and solid pieces, all in metres in the T-pose.</summary>
public sealed class Sculptor
{
    private readonly List<Vector3> _pos = new(), _nor = new();
    private readonly List<Color> _col = new();
    private readonly List<Vector2> _uv = new(), _uv2 = new();
    private readonly List<int> _bones = new(), _index = new();
    private readonly List<float> _weights = new(), _rest = new();

    public int Triangles => _index.Count / 3;

    private int Add(Vector3 p, Vector3 n, Mat m, float shade, Bone a, Bone b, float blend)
    {
        _pos.Add(p);
        _nor.Add(n);
        Color c = m.Color.SrgbToLinear();
        _col.Add(new Color(c.R * shade, c.G * shade, c.B * shade));
        _uv.Add(new Vector2(m.Metal, m.Rough));
        _uv2.Add(new Vector2(m.Glow, m.Sway));
        _bones.Add((int)a); _bones.Add((int)b); _bones.Add(0); _bones.Add(0);
        _weights.Add(1f - blend); _weights.Add(blend); _weights.Add(0); _weights.Add(0);
        _rest.Add(p.X); _rest.Add(p.Y); _rest.Add(p.Z);
        return _pos.Count - 1;
    }

    /// <summary>Adds a triangle facing the way its normals point, so callers never think about winding.</summary>
    private void Tri(int a, int b, int c)
    {
        Vector3 face = (_pos[b] - _pos[a]).Cross(_pos[c] - _pos[a]);
        if (face.LengthSquared() < 1e-14f) return;
        bool flip = face.Dot(_nor[a] + _nor[b] + _nor[c]) > 0; // Godot front faces are clockwise
        _index.Add(a); _index.Add(flip ? c : b); _index.Add(flip ? b : c);
    }

    private static float Pow(float v, float e) => MathF.Sign(v) * MathF.Pow(MathF.Abs(v), e);

    /// <summary>A smooth tube through cross sections. <paramref name="square"/> below 1 makes sections boxier.</summary>
    public void Loft(IReadOnlyList<Ring> rings, int sides, Mat mat, float square = 0.85f, bool caps = true)
    {
        int first = _pos.Count, n = rings.Count;
        Vector3 P(int i, int s)
        {
            Ring r = rings[Math.Clamp(i, 0, n - 1)];
            float a = MathF.Tau * s / sides;
            return r.C + r.U * Pow(MathF.Cos(a), square) + r.V * Pow(MathF.Sin(a), square);
        }
        for (int i = 0; i < n; i++)
        for (int s = 0; s <= sides; s++)
        {
            Ring r = rings[i];
            Vector3 p = P(i, s), along = P(Math.Min(i + 1, n - 1), s) - P(Math.Max(i - 1, 0), s), round = P(i, s + 1) - P(i, s - 1);
            Vector3 normal = along.Cross(round);
            normal = normal.LengthSquared() < 1e-12f ? (p - r.C).Normalized() : normal.Normalized();
            if (normal.Dot(p - r.C) < 0) normal = -normal;
            Add(p, normal, r.Mat ?? mat, 1f, r.A, r.B, r.Blend);
        }
        for (int i = 0; i + 1 < n; i++)
        for (int s = 0; s < sides; s++)
        {
            int a = first + i * (sides + 1) + s, b = a + 1, c = a + sides + 1, d = c + 1;
            Tri(a, b, d);
            Tri(a, d, c);
        }
        if (!caps) return;
        foreach (int i in new[] { 0, n - 1 })
        {
            Ring r = rings[i];
            Vector3 outward = (r.C - rings[i == 0 ? 1 : n - 2].C).Normalized();
            int centre = Add(r.C, outward, r.Mat ?? mat, 0.9f, r.A, r.B, r.Blend), start = _pos.Count;
            for (int s = 0; s <= sides; s++) Add(P(i, s), outward, r.Mat ?? mat, 0.9f, r.A, r.B, r.Blend);
            for (int s = 0; s < sides; s++) Tri(centre, start + s, start + s + 1);
        }
    }

    /// <summary>A round bar along a path. Used for trims, horns, bow limbs and hafts.</summary>
    public void Sweep(IReadOnlyList<Vector3> path, Func<float, float> radius, Mat mat, Func<int, (Bone A, Bone B, float Blend)> bone, int sides = 6, bool closed = false)
    {
        var rings = new List<Ring>();
        Vector3 side = Vector3.Zero;
        int n = path.Count, last = closed ? n : n - 1;
        for (int k = 0; k <= last; k++)
        {
            int i = k % n;
            Vector3 before = path[closed ? (i + n - 1) % n : Math.Max(i - 1, 0)], after = path[closed ? (i + 1) % n : Math.Min(i + 1, n - 1)];
            Vector3 dir = (after - before).Normalized();
            if (side == Vector3.Zero) side = dir.Cross(MathF.Abs(dir.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized();
            side = (side - dir * side.Dot(dir)).Normalized();
            float r = radius((float)k / last);
            (Bone a, Bone b, float blend) = bone(i);
            rings.Add(new Ring(path[i], side * r, dir.Cross(side) * r, a, b, blend));
        }
        Loft(rings, sides, mat, 1f, caps: !closed);
    }

    /// <summary>A curved, thick armor plate or piece of cloth with an optional raised trim around its border.</summary>
    /// <param name="surface">(u, v) in 0..1 to a point; v runs top to bottom.</param>
    public void Plate(Func<float, float, Vector3> surface, int nu, int nv, float thick, Mat mat, Mat? trim, Func<float, float, (Bone, Bone, float)> bone,
        float trimSize = 0.014f, Vector3? outFrom = null, float shadeTop = 1.18f, float shadeBottom = 0.7f, bool closedU = false, Func<float, float>? sway = null)
    {
        Vector3 centre = outFrom ?? Vector3.Zero;
        Vector3 Normal(float u, float v)
        {
            const float e = 0.01f;
            float u0 = closedU ? u - e : MathF.Max(0, u - e), u1 = closedU ? u + e : MathF.Min(1, u + e);
            Vector3 du = surface(u1, v) - surface(u0, v), dv = surface(u, MathF.Min(1, v + e)) - surface(u, MathF.Max(0, v - e));
            Vector3 n = du.Cross(dv);
            Vector3 off = surface(u, v) - centre;
            n = n.LengthSquared() < 1e-14f ? off.Normalized() : n.Normalized();
            return n.Dot(off) < 0 ? -n : n;
        }
        for (int face = 0; face < 2; face++)
        {
            int first = _pos.Count;
            for (int j = 0; j <= nv; j++)
            for (int i = 0; i <= nu; i++)
            {
                float u = (float)i / nu, v = (float)j / nv;
                Vector3 n = Normal(u, v), p = surface(u, v) + n * (face == 0 ? thick : 0f);
                (Bone a, Bone b, float w) = bone(u, v);
                float shade = Mathf.Lerp(shadeTop, shadeBottom, v) * (face == 0 ? 1f : 0.45f);
                Mat m = sway is null ? mat : mat with { Sway = sway(v) };
                Add(p, face == 0 ? n : -n, m, shade, a, b, w);
            }
            for (int j = 0; j < nv; j++)
            for (int i = 0; i < nu; i++)
            {
                int a = first + j * (nu + 1) + i, b = a + 1, c = a + nu + 1, d = c + 1;
                Tri(a, b, d);
                Tri(a, d, c);
            }
        }
        if (trim is not Mat edge) return;
        var path = new List<Vector3>();
        var uv = new List<Vector2>();
        void Walk(float u, float v) { uv.Add(new Vector2(u, v)); path.Add(surface(u, v) + Normal(u, v) * thick * 0.5f); }
        if (closedU)
        {
            foreach (float v in new[] { 0f, 1f })
            {
                path.Clear(); uv.Clear();
                for (int i = 0; i < nu; i++) Walk((float)i / nu, v);
                if ((path[0] - path[nu / 2]).Length() > 0.03f) EdgeSweep();
            }
            return;
        }
        for (int i = 0; i < nu; i++) Walk((float)i / nu, 0);
        for (int j = 0; j < nv; j++) Walk(1, (float)j / nv);
        for (int i = nu; i > 0; i--) Walk((float)i / nu, 1);
        for (int j = nv; j > 0; j--) Walk(0, (float)j / nv);
        for (int i = path.Count - 1; i > 0; i--) if ((path[i] - path[i - 1]).LengthSquared() < 1e-7f) { path.RemoveAt(i); uv.RemoveAt(i); }
        EdgeSweep();

        void EdgeSweep()
        {
            var at = uv.ToArray();
            Mat m = sway is null ? edge : edge with { Sway = sway(0.8f) };
            if (sway is null) { Sweep(path, _ => trimSize, m, i => bone(at[i].X, at[i].Y), 6, closed: true); return; }
            // cloth: every trim ring sways exactly as much as the cloth beneath it
            int start = _pos.Count;
            Sweep(path, _ => trimSize, m, i => bone(at[i].X, at[i].Y), 6, closed: true);
            for (int i = start; i < _pos.Count; i++) _uv2[i] = new Vector2(m.Glow, sway(at[(i - start) / 7 % at.Length].Y));
        }
    }

    /// <summary>Bakes a solid mesh from <see cref="Forge"/> onto one bone.</summary>
    public void Solid(Mesh mesh, Transform3D at, Bone bone, Mat mat, float shadeTop = 1.15f, float shadeBottom = 0.75f)
    {
        Godot.Collections.Array data = mesh.SurfaceGetArrays(0);
        Vector3[] points = (Vector3[])data[(int)Mesh.ArrayType.Vertex], normals = (Vector3[])data[(int)Mesh.ArrayType.Normal];
        int[]? index = data[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : (int[])data[(int)Mesh.ArrayType.Index];
        Aabb box = mesh.GetAabb();
        Basis turn = at.Basis.Inverse().Transposed();
        int first = _pos.Count;
        for (int i = 0; i < points.Length; i++)
        {
            float k = box.Size.Y > 0 ? (points[i].Y - box.Position.Y) / box.Size.Y : 1f;
            Add(at * points[i], (turn * normals[i]).Normalized(), mat, Mathf.Lerp(shadeBottom, shadeTop, k), bone, bone, 0f);
        }
        int count = index?.Length ?? points.Length;
        for (int i = 0; i + 2 < count; i += 3)
            Tri(first + (index?[i] ?? i), first + (index?[i + 1] ?? i + 1), first + (index?[i + 2] ?? i + 2));
    }

    public ArrayMesh Build(Material material)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _pos.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _nor.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = _col.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2] = _uv2.ToArray();
        arrays[(int)Mesh.ArrayType.Bones] = _bones.ToArray();
        arrays[(int)Mesh.ArrayType.Weights] = _weights.ToArray();
        arrays[(int)Mesh.ArrayType.Custom0] = _rest.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = _index.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, flags: (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift));
        mesh.SurfaceSetMaterial(0, material);
        return mesh;
    }
}
