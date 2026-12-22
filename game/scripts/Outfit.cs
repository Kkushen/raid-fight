using System;
using System.Collections.Generic;
using Godot;

namespace RaidFight;

public enum HelmKind { None, GreatHelm, OpenHelm, Hood, Horned, Crown, Antlers, Mask }
public enum ShoulderKind { None, Plate, Spiked, Winged, Mantle, Fur, Crystal, Flame }
public enum HairKind { Long, Short, Swept, Tail, Braids, Bald }
public enum WingKind { None, Ice, Storm, Bone }
public enum WeaponKind { None, Sword, Axe, Mace, Greatsword, Greataxe, Staff, Bow, Dagger, Totem }

/// <summary>The whole look of a character as data. A class is one of these; a boss can be one too.</summary>
public sealed record OutfitSpec
{
    public Color Plate { get; init; } = new("#7f93ad");
    public Color Trim { get; init; } = new("#d9a441");
    public Color Cloth { get; init; } = new("#2f5fa8");
    public Color Leather { get; init; } = new("#6b4228");
    public Color Glow { get; init; } = new("#5cc8ff");
    public Color Skin { get; init; } = new("#d79a76");
    public Color Hair { get; init; } = new("#5a3a22");
    public float Metal { get; init; } = 1f;
    public HelmKind Helm { get; init; } = HelmKind.GreatHelm;
    public ShoulderKind Shoulders { get; init; } = ShoulderKind.Plate;
    public WeaponKind Main { get; init; } = WeaponKind.Sword;
    public WeaponKind Off { get; init; } = WeaponKind.None;
    public bool Shield { get; init; }
    public bool Robe { get; init; }
    public bool Cape { get; init; } = true;
    public bool Tabard { get; init; } = true;
    public bool BareArms { get; init; }
    public WingKind Wings { get; init; }
    public bool Skeletal { get; init; }
    public bool Beard { get; init; }
    public HairKind HairStyle { get; init; }
    public bool Slim { get; init; }               // softer face, fuller lips, lighter brow
    public Color Eyes { get; init; } = new("#3f7fb8");
    public bool GlowingEyes { get; init; }
    public bool Ears { get; init; }
    public float Bulk { get; init; } = 1f;
    public float ShoulderSize { get; init; } = 1f;
    public Stance Stance { get; init; } = Stance.SwordShield;
}

/// <summary>Turns an <see cref="OutfitSpec"/> into a finished skinned character. All armor and weapons are modelled here.</summary>
public sealed class Outfitter
{
    private readonly Sculptor _s = new();
    private readonly OutfitSpec _o;
    private readonly Mat _plate, _trim, _cloth, _leather, _glow, _skin, _hair, _dark;

    private Outfitter(OutfitSpec o)
    {
        _o = o;
        _plate = new Mat(o.Plate, o.Metal, o.Metal > 0.5f ? 0.38f : 0.7f);
        _trim = new Mat(o.Trim, 1f, 0.32f);
        _cloth = new Mat(o.Cloth, 0f, 0.9f);
        _leather = new Mat(o.Leather, 0f, 0.7f);
        _glow = new Mat(o.Glow, 0f, 0.4f, 2.6f);
        _skin = new Mat(o.Skin, 0f, 0.6f);
        _hair = new Mat(o.Hair, 0f, 0.6f);
        _dark = new Mat(new Color("#1b1720"), 0f, 0.9f);
    }

    /// <summary>Point on the weapon where spells leave, in the space of the hand that holds it.</summary>
    public Vector3 Tip { get; private set; }
    public Bone TipBone { get; private set; } = Bone.HandR;

    public static (ArrayMesh Mesh, Bone TipBone, Vector3 Tip, int Triangles) Build(OutfitSpec spec, Material material)
    {
        var o = new Outfitter(spec);
        if (spec.Skeletal) o.Bones(); else { o.Body(); o.Chest(); }
        o.Waist();
        foreach (float side in new[] { 1f, -1f })
        {
            if (!spec.Skeletal) { o.ArmPiece(side); o.LegPiece(side); }
            o.Pauldron(side);
        }
        o.HeadPiece();
        if (spec.Cape) o.Cape();
        if (spec.Wings != WingKind.None) o.Wings();
        o.Weapon(spec.Main, -1f);
        o.Weapon(spec.Off, 1f);
        if (spec.Shield) o.Shield();
        return (o._s.Build(material), o.TipBone, o.Tip, o._s.Triangles);
    }

    private static Bone L(float side, Bone left) => side > 0 ? left : left switch
    {
        Bone.ShoulderL => Bone.ShoulderR, Bone.UpperArmL => Bone.UpperArmR, Bone.LowerArmL => Bone.LowerArmR, Bone.HandL => Bone.HandR,
        Bone.UpperLegL => Bone.UpperLegR, Bone.LowerLegL => Bone.LowerLegR, Bone.FootL => Bone.FootR, _ => left,
    };

    private static Func<float, float, (Bone, Bone, float)> On(Bone b) => (_, _) => (b, b, 0f);
    private static Func<int, (Bone, Bone, float)> Along(Bone b) => _ => (b, b, 0f);
    private static Ring Y(float y, float w, float d, Bone a, Bone b = Bone.Hips, float k = 0, float z = 0, Mat? m = null, float x = 0) =>
        new(new Vector3(x, y, z), new Vector3(w, 0, 0), new Vector3(0, 0, d), a, b, k, m);

    // ---- body -----------------------------------------------------------------------------------

    private void Body()
    {
        float b = _o.Bulk;
        Mat under = _o.Robe ? _cloth : _cloth.Tint(0.75f);
        _s.Loft(
        [
            Y(0.93f, 0.165f * b, 0.125f, Bone.Hips), Y(1.04f, 0.18f * b, 0.135f, Bone.Hips), Y(1.14f, 0.16f * b, 0.12f, Bone.Abdomen, Bone.Hips, 0.5f),
            Y(1.25f, 0.172f * b, 0.125f, Bone.Abdomen, Bone.Torso, 0.3f), Y(1.36f, 0.22f * b, 0.15f, Bone.Torso), Y(1.46f, 0.25f * b, 0.16f, Bone.Torso),
            Y(1.55f, 0.225f * b, 0.135f, Bone.Torso), Y(1.61f, 0.12f, 0.1f, Bone.Torso, Bone.Neck, 0.3f), Y(1.66f, 0.076f, 0.078f, Bone.Neck, m: _skin), Y(1.73f, 0.07f, 0.074f, Bone.Neck, Bone.Head, 0.5f, m: _skin),
        ], 18, under);
    }

    /// <summary>Bare bones instead of a body: spine, ribcage, pelvis and knobbly limbs, lit from inside.</summary>
    private void Bones()
    {
        Mat dark = _skin.Tint(0.8f), soul = _glow with { Glow = 1.8f };
        for (int i = 0; i < 9; i++)
        {
            float y = 1.08f + i * 0.066f;
            Bone b = i < 2 ? Bone.Hips : i < 4 ? Bone.Abdomen : Bone.Torso;
            _s.Solid(Forge.Rock(80 + i, 0.75f, 12), new Transform3D(Basis.FromScale(new Vector3(0.055f, 0.04f, 0.06f)), new Vector3(0, y, -0.05f)), b, dark);
        }
        for (int i = 0; i < 5; i++)
            foreach (float s in new[] { 1f, -1f })
            {
                float y = 1.56f - i * 0.062f, w = 0.2f + 0.03f * MathF.Sin(i * 0.8f), d = 0.15f;
                var p = new Vector3[9];
                for (int k = 0; k < 9; k++) { float a = Mathf.Lerp(3.0f, 0.22f + i * 0.05f, k / 8f); p[k] = new Vector3(s * MathF.Sin(a) * w, y - 0.045f * MathF.Sin(k / 8f * 3f), MathF.Cos(a) * d); }
                _s.Sweep(p, t => 0.021f + 0.006f * MathF.Sin(t * 3f), _skin, Along(Bone.Torso), 7);
            }
        _s.Loft([Y(1.27f, 0.03f, 0.016f, Bone.Torso, z: 0.15f), Y(1.4f, 0.038f, 0.018f, Bone.Torso, z: 0.158f), Y(1.57f, 0.055f, 0.022f, Bone.Torso, z: 0.14f)], 8, _skin);
        _s.Solid(Forge.Rock(9, 0.6f, 12), new Transform3D(Basis.FromScale(new Vector3(0.085f, 0.11f, 0.075f)), new Vector3(0, 1.42f, 0.02f)), Bone.Torso, soul);
        _s.Loft([Y(0.93f, 0.09f, 0.07f, Bone.Hips), Y(0.99f, 0.17f, 0.1f, Bone.Hips), Y(1.05f, 0.18f, 0.1f, Bone.Hips), Y(1.1f, 0.1f, 0.08f, Bone.Hips)], 12, dark);
        foreach (float s in new[] { 1f, -1f })
        {
            void Limb(Vector3 a, Vector3 b, float r, Bone bone, Mat m) => _s.Sweep([a, a.Lerp(b, 0.12f), a.Lerp(b, 0.5f), a.Lerp(b, 0.88f), b], t => r * (0.62f + 0.75f * MathF.Pow(MathF.Abs(t * 2f - 1f), 3f)), m, Along(bone), 9);
            Limb(new(s * 0.05f, 1.56f, 0.1f), new(s * 0.24f, 1.55f, 0), 0.026f, L(s, Bone.ShoulderL), _skin);
            Limb(new(s * 0.25f, 1.53f, -0.01f), new(s * 0.54f, 1.53f, -0.01f), 0.052f, L(s, Bone.UpperArmL), _skin);
            Limb(new(s * 0.55f, 1.55f, -0.01f), new(s * 0.82f, 1.545f, -0.01f), 0.034f, L(s, Bone.LowerArmL), _skin);
            Limb(new(s * 0.55f, 1.505f, -0.01f), new(s * 0.82f, 1.51f, -0.01f), 0.032f, L(s, Bone.LowerArmL), dark);
            for (int f = 0; f < 4; f++)
                _s.Sweep([new(s * 0.84f, 1.55f, (f - 1.5f) * 0.03f), new(s * 0.93f, 1.565f, (f - 1.5f) * 0.032f), new(s * 0.955f, 1.51f, (f - 1.5f) * 0.03f), new(s * 0.91f, 1.485f, (f - 1.5f) * 0.03f)], _ => 0.015f, _skin, Along(L(s, Bone.HandL)));
            float x = s * 0.135f;
            Limb(new(x, 1.0f, 0), new(x, 0.56f, 0.01f), 0.066f, L(s, Bone.UpperLegL), _skin);
            Limb(new(x, 0.55f, 0.015f), new(x, 0.1f, -0.01f), 0.052f, L(s, Bone.LowerLegL), _skin);
            Limb(new(x + s * 0.045f, 0.52f, -0.01f), new(x + s * 0.04f, 0.12f, -0.02f), 0.026f, L(s, Bone.LowerLegL), dark);
            for (int f = 0; f < 3; f++)
                _s.Sweep([new(x, 0.09f, -0.04f), new(x + (f - 1) * 0.04f, 0.06f, 0.08f), new(x + (f - 1) * 0.062f, 0.022f, 0.24f)], t => 0.034f * (1.1f - t * 0.6f), _skin, Along(L(s, Bone.FootL)));
        }
        _s.Sweep([new(0, 1.6f, -0.03f), new(0, 1.7f, -0.01f)], _ => 0.045f, dark, Along(Bone.Neck));
    }

    private void Wings()
    {
        foreach (float s in new[] { 1f, -1f })
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.DegToRad(18 + i * 21), len = (0.95f - MathF.Abs(i - 1.5f) * 0.13f) * (_o.Wings == WingKind.Storm ? 1.1f : 1f), w = _o.Wings == WingKind.Storm ? 0.045f : 0.075f;
            var dir = new Vector3(s * MathF.Sin(a), MathF.Cos(a), -0.35f).Normalized();
            Vector3 side = dir.Cross(Vector3.Forward).Normalized();
            var basis = new Basis(side, dir, side.Cross(dir));
            _s.Solid(Forge.Ridge([new(-w * 0.4f, 0), new(w * 0.4f, 0), new(w, len * 0.35f), new(0, len), new(-w, len * 0.35f)], 0.028f, new Vector2(0, len * 0.4f)),
                new Transform3D(basis, new Vector3(s * 0.1f, 1.45f, -0.2f) + dir * 0.12f), Bone.Torso, i % 2 == 0 ? _glow with { Glow = 0.8f } : _plate with { Glow = 0.12f });
        }
    }

    private void Chest()
    {
        if (_o.Robe)
        {
            // crossed cloth with a broad ornate collar
            _s.Plate((u, v) => { float a = Mathf.Lerp(-0.5f, 0.5f, u); float y = Mathf.Lerp(1.56f, 1.12f, v); return new Vector3(a * (0.2f - v * 0.05f), y, 0.135f + 0.035f * MathF.Sin(v * 2.4f)); }, 6, 8, 0.012f, _plate, _trim, (u, v) => (Bone.Torso, Bone.Abdomen, v), 0.009f);
            _s.Plate((u, v) => { float a = u * MathF.Tau; float r = Mathf.Lerp(0.1f, 0.27f * _o.Bulk, v); return new Vector3(MathF.Sin(a) * r, Mathf.Lerp(1.64f, 1.53f, v * v), MathF.Cos(a) * r * 0.68f); }, 20, 4, 0.018f, _plate, _trim, On(Bone.Torso), 0.012f, new Vector3(0, 1.4f, 0), closedU: true);
            _s.Solid(Forge.Rock(4, 0.7f, 10), new Transform3D(Basis.FromScale(new Vector3(0.035f, 0.045f, 0.025f)), new Vector3(0, 1.5f, 0.19f)), Bone.Torso, _glow);
            return;
        }
        float b = _o.Bulk * 1.06f;
        // breastplate: two swelling pecs that fold into a centre ridge, then a banded belly
        Vector3 Breast(float u, float v, float sign)
        {
            float a = Mathf.Lerp(-1.75f, 1.75f, u), y = Mathf.Lerp(1.585f, 1.31f, v);
            float w = Mathf.Lerp(0.205f, 0.258f, MathF.Sin(v * 2.6f)) * b, d = Mathf.Lerp(0.115f, 0.185f, MathF.Sin(Mathf.Clamp(v * 2.4f, 0, 2.6f)));
            float pec = sign > 0 ? 1f + 0.09f * MathF.Pow(MathF.Abs(MathF.Sin(a * 1.5f)), 1.5f) * MathF.Sin(v * MathF.PI) : 1f;
            return new Vector3(MathF.Sin(a) * w, y, MathF.Cos(a) * d * pec * sign);
        }
        _s.Plate((u, v) => Breast(u, v, 1), 22, 9, 0.018f, _plate, _trim, On(Bone.Torso), 0.013f, new Vector3(0, 1.45f, 0));
        _s.Plate((u, v) => Breast(u, v, -1), 16, 6, 0.018f, _plate, _trim, On(Bone.Torso), 0.013f, new Vector3(0, 1.45f, 0));
        for (int i = 0; i < 3; i++)
        {
            float y0 = 1.325f - i * 0.062f, w = (0.205f - i * 0.013f) * b;
            _s.Plate((u, v) => { float a = u * MathF.Tau; return new Vector3(MathF.Sin(a) * (w + v * 0.012f), y0 - v * 0.075f, MathF.Cos(a) * (w * 0.72f + v * 0.012f)); }, 20, 2, 0.01f, _plate.Tint(0.86f), null, (_, _) => (Bone.Abdomen, Bone.Torso, 0.6f - i * 0.25f), closedU: true, outFrom: new Vector3(0, y0, 0));
        }
        // a class emblem set in the chest
        _s.Solid(Forge.Ridge([new(0, -0.075f), new(0.05f, 0.0f), new(0.075f, 0.06f), new(0, 0.035f), new(-0.075f, 0.06f), new(-0.05f, 0)], 0.022f, Vector2.Zero), new Transform3D(Basis.Identity, new Vector3(0, 1.46f, 0.205f)), Bone.Torso, _trim);
        _s.Solid(Forge.Rock(4, 0.7f, 10), new Transform3D(Basis.FromScale(new Vector3(0.024f, 0.032f, 0.02f)), new Vector3(0, 1.455f, 0.222f)), Bone.Torso, _glow);
        // gorget
        _s.Plate((u, v) => { float a = u * MathF.Tau; float r = Mathf.Lerp(0.108f, 0.165f, v * v); return new Vector3(MathF.Sin(a) * r, Mathf.Lerp(1.68f, 1.575f, v), MathF.Cos(a) * r * 0.85f); }, 18, 4, 0.014f, _plate.Tint(1.1f), _trim, On(Bone.Torso), 0.011f, new Vector3(0, 1.45f, 0), closedU: true);
    }

    private void Waist()
    {
        float b = _o.Bulk;
        _s.Loft([Y(1.015f, 0.2f * b, 0.152f, Bone.Hips), Y(1.03f, 0.212f * b, 0.162f, Bone.Hips), Y(1.10f, 0.208f * b, 0.158f, Bone.Hips), Y(1.115f, 0.195f * b, 0.148f, Bone.Hips)], 20, _leather, caps: false);
        _s.Solid(Forge.Ridge([new(-0.07f, -0.05f), new(0.07f, -0.05f), new(0.095f, 0), new(0.07f, 0.05f), new(-0.07f, 0.05f), new(-0.095f, 0)], 0.03f, Vector2.Zero), new Transform3D(Basis.Identity, new Vector3(0, 1.065f, 0.165f)), Bone.Hips, _trim);
        _s.Solid(Forge.Rock(6, 0.7f, 10), new Transform3D(Basis.FromScale(new Vector3(0.034f, 0.026f, 0.02f)), new Vector3(0, 1.065f, 0.19f)), Bone.Hips, _glow);

        if (_o.Robe)
        {
            (Bone, Bone, float) Skirt(float u, float v) => (Bone.Hips, MathF.Sin(u * MathF.Tau) >= 0 ? Bone.UpperLegL : Bone.UpperLegR, MathF.Min(0.55f, v * 1.1f) * MathF.Min(1f, MathF.Abs(MathF.Sin(u * MathF.Tau)) * 2f));
            _s.Plate((u, v) =>
            {
                float a = u * MathF.Tau, fold = 1f + 0.07f * v * MathF.Sin(a * 9f);
                float r = Mathf.Lerp(0.185f, 0.36f, MathF.Pow(v, 0.8f)) * fold;
                return new Vector3(MathF.Sin(a) * r, Mathf.Lerp(1.05f, 0.05f, v), MathF.Cos(a) * r * 0.88f);
            }, 54, 10, 0.012f, _cloth, _trim, Skirt, 0.014f, new Vector3(0, 0.6f, 0), closedU: true, sway: v => v * v * 0.35f, shadeBottom: 0.55f);
            Banner(1f, 0.105f, 0.97f, _plate, 0.215f, 0.16f);
            return;
        }
        // tassets: hinged thigh plates
        foreach (float side in new[] { 1f, -1f })
        for (int k = 0; k < 2; k++)
        {
            float from = k == 0 ? 0.35f : 1.35f, to = k == 0 ? 1.3f : 2.4f, len = k == 0 ? 0.24f : 0.2f;
            _s.Plate((u, v) =>
            {
                float a = Mathf.Lerp(from, to, u) * side, r = 0.2f * b + 0.045f * v + 0.02f * MathF.Sin(u * MathF.PI);
                float y = 1.035f - v * len * (0.75f + 0.25f * MathF.Sin(u * MathF.PI));
                return new Vector3(MathF.Sin(a) * r, y, MathF.Cos(a) * r * 0.82f);
            }, 7, 5, 0.014f, _plate, _trim, (_, v) => (Bone.Hips, L(side, Bone.UpperLegL), 0.25f + v * 0.35f), 0.011f, new Vector3(0, 0.95f, 0));
        }
        if (_o.Tabard)
        {
            Banner(1f, 0.085f, 0.62f, _cloth, 0.19f, 0.06f);
            Banner(-1f, 0.1f, 0.62f, _cloth, 0.19f, 0.06f);
        }
    }

    /// <summary>A hanging strip of trimmed cloth in front (+1) or behind (-1).</summary>
    private void Banner(float front, float half, float length, Mat mat, float z, float flare)
    {
        _s.Plate((u, v) => new Vector3((u - 0.5f) * 2f * half * (1f + v * 0.35f), 1.03f - v * length - (v > 0.85f ? (1f - MathF.Abs(u - 0.5f) * 2f) * (v - 0.85f) * 0.5f : 0), front * (z + v * flare + 0.012f * MathF.Cos(u * 6.3f))),
            6, 10, 0.008f, mat, _trim, (_, v) => (Bone.Hips, Bone.Hips, 0), 0.009f, new Vector3(0, 0.7f, 0), sway: v => v * v * 0.5f, shadeBottom: 0.65f);
    }

    private void Cape()
    {
        _s.Plate((u, v) =>
        {
            float x = (u - 0.5f) * 2f, w = Mathf.Lerp(0.2f, 0.37f, MathF.Pow(v, 0.7f));
            return new Vector3(x * w, Mathf.Lerp(1.57f, 0.18f, v) - 0.04f * MathF.Abs(x) * v, -0.175f - 0.14f * v - 0.028f * MathF.Cos(x * 9f) * v + 0.05f * x * x * (1 - v));
        }, 22, 14, 0.01f, _cloth, _trim, (_, v) => (Bone.Torso, Bone.Hips, Mathf.Clamp(v * 1.6f, 0, 0.85f)), 0.012f, new Vector3(0, 0.9f, 0.3f), sway: v => v * v, shadeBottom: 0.6f);
    }

    // ---- limbs ----------------------------------------------------------------------------------

    private void ArmPiece(float s)
    {
        Bone up = L(s, Bone.UpperArmL), low = L(s, Bone.LowerArmL), hand = L(s, Bone.HandL), sh = L(s, Bone.ShoulderL);
        float b = Mathf.Lerp(1f, _o.Bulk, 0.8f);
        Ring X(float x, float r, Bone a, Bone c, float k, Mat? m = null) => new(new Vector3(s * x, 1.53f, -0.01f), new Vector3(0, r * b, 0), new Vector3(0, 0, r * b * 0.95f), a, c, k, m);
        Mat sleeve = _o.BareArms ? _skin : _cloth.Tint(0.8f);
        _s.Loft([X(0.15f, 0.095f, sh, Bone.Torso, 0.5f), X(0.22f, 0.105f, sh, up, 0.5f), X(0.29f, 0.102f, up, sh, 0.15f), X(0.37f, 0.095f, up, up, 0), X(0.46f, 0.082f, up, up, 0), X(0.52f, 0.068f, up, low, 0.3f), X(0.56f, 0.067f, low, up, 0.3f), X(0.63f, 0.079f, low, low, 0), X(0.73f, 0.062f, low, low, 0), X(0.83f, 0.047f, low, hand, 0.5f)], 14, sleeve, 0.95f);

        if (_o.Robe)
        {
            // wide falling sleeve
            _s.Plate((u, v) => { float a = u * MathF.Tau; float r = Mathf.Lerp(0.085f, 0.15f, v * v); return new Vector3(s * Mathf.Lerp(0.5f, 0.83f, v), 1.53f + MathF.Cos(a) * r - 0.03f * v, MathF.Sin(a) * r * 0.9f - 0.01f); }, 16, 6, 0.01f, _cloth, _trim, On(low), 0.012f, new Vector3(s * 0.65f, 1.53f, 0), closedU: true);
        }
        else
        {
            // flared gauntlet with two raised bands, and an elbow cop
            _s.Loft([X(0.585f, 0.112f, low, low, 0, _trim), X(0.6f, 0.116f, low, low, 0, _trim), X(0.612f, 0.104f, low, low, 0), X(0.69f, 0.088f, low, low, 0), X(0.76f, 0.074f, low, low, 0), X(0.77f, 0.08f, low, low, 0, _trim), X(0.79f, 0.08f, low, low, 0, _trim), X(0.8f, 0.068f, low, low, 0)], 14, _plate, 0.9f);
            _s.Solid(Forge.Lathe([new(0.085f, 0), new(0.08f, 0.03f), new(0.045f, 0.06f), new(0, 0.085f)], 10), new Transform3D(new Basis(Vector3.Right, -1.57f), new Vector3(s * 0.54f, 1.53f, -0.055f)), low, _plate);
        }
        // a closed fist: palm, a knuckle block and a thumb
        Mat glove = _o.Robe || _o.BareArms ? _skin : _leather;
        Ring F(float x, float h, float d) => new(new Vector3(s * x, 1.528f, 0.004f), new Vector3(0, h, 0), new Vector3(0, 0, d), hand);
        _s.Loft([F(0.81f, 0.046f, 0.042f), F(0.845f, 0.056f, 0.052f), F(0.9f, 0.062f, 0.06f), F(0.935f, 0.06f, 0.058f), F(0.955f, 0.045f, 0.045f)], 12, glove, 0.6f);
        _s.Sweep([new(s * 0.84f, 1.505f, 0.045f), new(s * 0.875f, 1.49f, 0.07f), new(s * 0.91f, 1.485f, 0.06f)], t => 0.021f - t * 0.004f, glove, Along(hand));
        if (!_o.Robe && !_o.BareArms)
            _s.Plate((u, v) => new Vector3(s * Mathf.Lerp(0.8f, 0.93f, v), 1.592f + 0.008f * MathF.Sin(v * 3f), (u - 0.5f) * 0.105f), 3, 3, 0.012f, _plate, _trim, On(hand), 0.007f, new Vector3(s * 0.87f, 1.5f, 0));
    }

    private void LegPiece(float s)
    {
        Bone up = L(s, Bone.UpperLegL), low = L(s, Bone.LowerLegL), foot = L(s, Bone.FootL);
        float x = s * 0.135f, b = Mathf.Lerp(1f, _o.Bulk, 0.7f);
        Ring R(float y, float r, Bone a, Bone c, float k, float z = 0, Mat? m = null) => new(new Vector3(x, y, z), new Vector3(r * b, 0, 0), new Vector3(0, 0, r * b * 1.05f), a, c, k, m);
        _s.Loft([R(1.03f, 0.1f, Bone.Hips, up, 0.3f), R(0.95f, 0.118f, up, Bone.Hips, 0.3f), R(0.8f, 0.11f, up, up, 0, 0.006f), R(0.66f, 0.087f, up, up, 0), R(0.58f, 0.077f, up, low, 0.35f), R(0.52f, 0.076f, low, up, 0.3f), R(0.4f, 0.086f, low, low, 0, -0.012f), R(0.26f, 0.068f, low, low, 0, -0.012f), R(0.12f, 0.055f, low, foot, 0.5f, -0.015f)], 14, _o.Robe ? _cloth.Tint(0.6f) : _leather.Tint(0.8f), 0.95f);

        Mat boot = _o.Metal > 0.5f && !_o.Robe ? _plate : _leather;
        _s.Loft([R(0.49f, 0.112f, low, low, 0, 0, _trim), R(0.475f, 0.116f, low, low, 0, 0, _trim), R(0.46f, 0.104f, low, low, 0, 0), R(0.36f, 0.098f, low, low, 0, -0.012f), R(0.22f, 0.08f, low, low, 0, -0.012f), R(0.13f, 0.074f, low, foot, 0.5f, -0.012f), R(0.06f, 0.078f, foot, foot, 0, -0.012f), R(0.005f, 0.08f, foot, foot, 0, -0.012f)], 14, boot, 0.9f);
        Ring T(float z, float w, float h) => new(new Vector3(x + s * 0.008f, h, z), new Vector3(w, 0, 0), new Vector3(0, h, 0), foot);
        _s.Loft([T(-0.095f, 0.055f, 0.045f), T(-0.05f, 0.074f, 0.065f), T(0.04f, 0.08f, 0.068f), T(0.13f, 0.086f, 0.05f), T(0.2f, 0.07f, 0.038f), T(0.235f, 0.035f, 0.024f)], 14, boot.Tint(0.92f), 0.7f);
        if (_o.Robe) return;
        // pointed knee guard and a shin ridge
        _s.Plate((u, v) => { float a = Mathf.Lerp(-1.25f, 1.25f, u); float r = 0.1f + 0.03f * MathF.Sin(v * MathF.PI); return new Vector3(x + MathF.Sin(a) * r, Mathf.Lerp(0.665f, 0.45f, v) + (v < 0.5f ? 1 : -1) * -0.02f * MathF.Abs(a), MathF.Cos(a) * r * 1.08f); }, 8, 6, 0.014f, _plate, _trim, (_, _) => (low, up, 0.35f), 0.01f, new Vector3(x, 0.55f, 0));
        if (_o.Metal > 0.5f)
            _s.Plate((u, v) => { float a = Mathf.Lerp(-0.8f, 0.8f, u); return new Vector3(x + MathF.Sin(a) * 0.1f, Mathf.Lerp(0.45f, 0.13f, v), MathF.Cos(a) * (0.118f - v * 0.028f) - 0.008f); }, 6, 5, 0.012f, _plate.Tint(1.12f), null, On(low), outFrom: new Vector3(x, 0.3f, 0));
    }

    // ---- shoulders: the signature piece ----------------------------------------------------------

    private void Pauldron(float s)
    {
        if (_o.Shoulders == ShoulderKind.None) return;
        Bone sh = L(s, Bone.ShoulderL), up = L(s, Bone.UpperArmL);
        float k = _o.ShoulderSize;
        var centre = new Vector3(s * 0.275f, 1.5f, -0.012f);

        void Cap(Vector3 at, float tilt, Vector3 r, float open, Mat m, Mat trim, float edge, float lip = 0.13f, float scallop = 0f)
        {
            var turn = new Basis(Vector3.Back, -s * Mathf.DegToRad(tilt));
            _s.Plate((u, v) =>
            {
                float phi = u * MathF.Tau, th = Mathf.Lerp(0.02f, open, v), flare = 1f + lip * MathF.Pow(v, 5f) + scallop * v * v * MathF.Cos(phi * 7f);
                return at + turn * new Vector3(MathF.Cos(phi) * MathF.Sin(th) * r.X * flare, MathF.Cos(th) * r.Y, MathF.Sin(phi) * MathF.Sin(th) * r.Z * flare);
            }, 28, 7, 0.018f * k, m, trim, On(sh), edge, at, closedU: true, shadeTop: 1.25f, shadeBottom: 0.68f);
        }
        void Spike(Vector3 at, Vector3 dir, float len, float w, Mat m, float curl = 0.25f)
        {
            Vector3 d = dir.Normalized(), bend = Vector3.Up * curl;
            _s.Sweep([at, at + d * len * 0.35f, at + (d + bend * 0.5f).Normalized() * len * 0.7f, at + (d + bend).Normalized() * len], t => w * MathF.Max(0.02f, 1f - t), m, Along(sh), 7);
        }

        switch (_o.Shoulders)
        {
            case ShoulderKind.Mantle:
                Cap(centre + new Vector3(s * 0.0f, -0.04f, 0), 30, new Vector3(0.2f, 0.17f, 0.2f) * k, 1.5f, _cloth, _trim, 0.013f, 0.2f, 0.05f);
                Cap(centre + new Vector3(0, 0.01f, 0), 26, new Vector3(0.165f, 0.15f, 0.17f) * k, 1.4f, _plate, _trim, 0.013f, 0.12f);
                break;
            case ShoulderKind.Fur:
                Cap(centre, 30, new Vector3(0.18f, 0.16f, 0.185f) * k, 1.4f, _leather, _trim, 0.012f);
                for (int i = 0; i < 26; i++)
                {
                    float a = i * 2.399f, h = 0.25f + 0.75f * i / 26f;
                    var d = new Vector3(MathF.Cos(a) * h, 1.15f - h * 0.7f, MathF.Sin(a) * h);
                    Spike(centre + d * 0.135f * k, d + new Vector3(s * 0.5f, -0.35f, 0), 0.13f * k, 0.032f * k, _hair.Tint(0.8f + 0.5f * (i % 3) / 2f), -0.3f);
                }
                break;
            default:
                bool crystal = _o.Shoulders == ShoulderKind.Crystal;
                Cap(centre + new Vector3(s * 0.045f, -0.105f, 0) * k, 52, new Vector3(0.165f, 0.13f, 0.18f) * k, 1.4f, _plate.Tint(0.82f), _trim, 0.011f);
                Cap(centre + new Vector3(s * 0.025f, -0.045f, 0) * k, 40, new Vector3(0.19f, 0.155f, 0.205f) * k, 1.4f, _plate.Tint(0.92f), _trim, 0.013f);
                Cap(centre + new Vector3(0, 0.02f, 0) * k, 24, new Vector3(0.2f, 0.175f, 0.215f) * k, 1.38f, _plate, _trim, 0.017f, 0.16f);
                _s.Solid(Forge.Rock(5, 0.7f, 10), new Transform3D(Basis.FromScale(new Vector3(0.04f, 0.05f, 0.035f) * k), centre + new Vector3(s * 0.085f, 0.105f, 0.155f) * k), sh, _glow);
                _s.Sweep(Circle(centre + new Vector3(s * 0.082f, 0.1f, 0.15f) * k, new Vector3(s * 0.35f, 0.35f, 0.87f), 0.052f * k), _ => 0.012f * k, _trim, Along(sh), 6, closed: true);
                if (_o.Shoulders == ShoulderKind.Spiked)
                    for (int i = -1; i <= 1; i++) Spike(centre + new Vector3(s * 0.09f, 0.13f, i * 0.105f) * k, new Vector3(s * 0.75f, 0.8f, i * 0.45f), (i == 0 ? 0.27f : 0.2f) * k, 0.036f * k, _trim.Tint(0.95f), 0.5f);
                if (crystal)
                    for (int i = 0; i < 5; i++) Spike(centre + new Vector3(s * (0.02f + 0.03f * i), 0.13f, (i % 3 - 1) * 0.08f) * k, new Vector3(s * (0.15f + i * 0.2f), 1f, (i % 3 - 1) * 0.45f), (0.16f + 0.05f * (i % 2)) * k, 0.034f * k, _glow with { Glow = 1.1f }, 0f);
                if (_o.Shoulders == ShoulderKind.Flame)
                    for (int i = 0; i < 5; i++) Spike(centre + new Vector3(s * 0.06f, 0.14f, (i - 2) * 0.06f) * k, new Vector3(s * 0.35f, 1f, (i - 2) * 0.25f), (0.27f - MathF.Abs(i - 2) * 0.05f) * k, 0.032f * k, _glow with { Glow = 1.5f }, 0.2f);
                if (_o.Shoulders == ShoulderKind.Winged)
                    for (int i = 0; i < 4; i++)
                    {
                        float len = (0.36f - i * 0.055f) * k;
                        var turn = new Basis(Vector3.Back, -s * Mathf.DegToRad(12 + i * 24)) * new Basis(Vector3.Up, s * 0.35f);
                        _s.Solid(Forge.Ridge([new(-0.034f, 0), new(0.034f, 0), new(0.042f, len * 0.55f), new(0, len), new(-0.042f, len * 0.55f)], 0.016f, new Vector2(0, len * 0.45f)), new Transform3D(turn, centre + new Vector3(s * (0.03f + 0.035f * i), 0.13f - i * 0.02f, -0.05f - i * 0.012f) * k), sh, i % 2 == 0 ? _trim : _plate.Tint(1.2f));
                    }
                break;
        }
        // arm band peeking out underneath, following the arm itself
        if (_o.Robe || _o.BareArms) return;
        Ring X(float x, float r, Mat? m = null) => new(new Vector3(s * x, 1.53f, -0.01f), new Vector3(0, r, 0), new Vector3(0, 0, r), up, up, 0, m);
        _s.Loft([X(0.36f, 0.108f), X(0.44f, 0.103f), X(0.45f, 0.109f, _trim), X(0.468f, 0.109f, _trim), X(0.475f, 0.095f)], 14, _plate.Tint(0.85f));
    }

    private static Vector3[] Circle(Vector3 at, Vector3 normal, float r, int n = 14)
    {
        Vector3 z = normal.Normalized(), x = z.Cross(Vector3.Up).Normalized(), y = x.Cross(z);
        var p = new Vector3[n];
        for (int i = 0; i < n; i++) p[i] = at + x * (MathF.Cos(MathF.Tau * i / n) * r) + y * (MathF.Sin(MathF.Tau * i / n) * r);
        return p;
    }

    // ---- head -----------------------------------------------------------------------------------

    private static readonly SphereMesh Ball = new() { Radius = 1f, Height = 2f, RadialSegments = 12, Rings = 7 };

    private void HeadPiece()
    {
        const Bone h = Bone.Head;
        if (_o.Skeletal)
        {
            _s.Loft([Y(1.79f, 0.062f, 0.08f, h, z: 0.02f), Y(1.83f, 0.092f, 0.112f, h, z: 0.008f), Y(1.89f, 0.106f, 0.128f, h), Y(1.95f, 0.085f, 0.108f, h, z: -0.008f), Y(1.985f, 0.03f, 0.04f, h, z: -0.01f)], 14, _skin);
            _s.Loft([Y(1.735f, 0.05f, 0.035f, h, z: 0.075f), Y(1.765f, 0.056f, 0.04f, h, z: 0.082f), Y(1.8f, 0.062f, 0.045f, h, z: 0.08f)], 10, _skin.Tint(0.9f));
            _s.Loft([Y(1.68f, 0.045f, 0.035f, h, z: 0.07f), Y(1.705f, 0.06f, 0.05f, h, z: 0.06f), Y(1.72f, 0.058f, 0.045f, h, z: 0.062f)], 10, _skin.Tint(0.8f));
            foreach (float s in new[] { 1f, -1f })
            {
                _s.Solid(Forge.Rock(1, 0.9f, 6), new Transform3D(Basis.FromScale(new Vector3(0.034f, 0.03f, 0.02f)), new Vector3(s * 0.045f, 1.835f, 0.104f)), h, _dark);
                _s.Solid(Forge.Rock(1, 0.9f, 6), new Transform3D(Basis.FromScale(new Vector3(0.018f, 0.016f, 0.012f)), new Vector3(s * 0.045f, 1.835f, 0.12f)), h, _glow);
                if (_o.Helm == HelmKind.Horned)
                    _s.Sweep([new(s * 0.09f, 1.93f, 0), new(s * 0.2f, 1.96f, 0), new(s * 0.29f, 2.06f, 0.02f), new(s * 0.3f, 2.2f, 0.07f), new(s * 0.24f, 2.32f, 0.13f)], t => 0.045f * MathF.Max(0.03f, 1f - t * 0.97f), _skin.Tint(0.6f), Along(h), 9);
            }
            return;
        }
        Mat face = _o.Helm == HelmKind.Hood ? _skin.Tint(0.72f) : _skin;
        float jaw = _o.Slim ? 0.86f : 1.06f;
        _s.Loft(
        [
            Y(1.685f, 0.022f * jaw, 0.022f, h, z: 0.082f), Y(1.695f, 0.043f * jaw, 0.045f, h, z: 0.066f), Y(1.715f, 0.064f * jaw, 0.066f, h, z: 0.047f), Y(1.745f, 0.079f * jaw, 0.088f, h, z: 0.03f),
            Y(1.79f, 0.09f, 0.104f, h, z: 0.014f), Y(1.815f, 0.092f, 0.106f, h, z: 0.01f), Y(1.85f, 0.097f, 0.114f, h, z: 0.002f), Y(1.91f, 0.096f, 0.114f, h, z: -0.006f), Y(1.955f, 0.072f, 0.09f, h, z: -0.012f), Y(1.975f, 0.03f, 0.04f, h, z: -0.014f),
        ], 22, face, 0.92f);
        Mat blush = face with { Color = face.Color.Lerp(new Color("#b0483c"), 0.28f) }, brow = _hair.Tint(0.7f);
        void Blob(Vector3 at, Vector3 size, Mat m, float roll = 0f) => _s.Solid(Ball, new Transform3D(new Basis(Vector3.Back, roll).ScaledLocal(size), at), h, m, 1.05f, 0.92f);
        // nose: bridge, tip and wings; lips; chin
        _s.Sweep([new(0, 1.848f, 0.108f), new(0, 1.825f, 0.119f), new(0, 1.802f, _o.Slim ? 0.128f : 0.133f), new(0, 1.79f, 0.124f)], t => (_o.Slim ? 0.0085f : 0.0105f) + 0.004f * t, face, Along(h), 8);
        foreach (float s in new[] { 1f, -1f }) Blob(new(s * 0.0105f, 1.792f, 0.118f), new(0.0085f, 0.0065f, 0.009f), face);
        float lip = _o.Slim ? 1.25f : 1f;
        _s.Sweep([new(-0.033f, 1.7575f, 0.1085f), new(-0.013f, 1.7625f, 0.1185f), new(0, 1.7605f, 0.12f), new(0.013f, 1.7625f, 0.1185f), new(0.033f, 1.7575f, 0.1085f)], t => 0.0052f * lip * MathF.Sin(0.35f + t * 2.44f), blush.Tint(0.8f), Along(h), 7);
        _s.Sweep([new(-0.027f, 1.7555f, 0.111f), new(0, 1.7505f, 0.1185f), new(0.027f, 1.7555f, 0.111f)], t => 0.0066f * lip * MathF.Sin(0.4f + t * 2.34f), blush, Along(h), 7);
        foreach (float s in new[] { 1f, -1f })
        {
            // eye: white, iris, pupil, a dark upper lash line and a lid
            Blob(new(s * 0.0365f, 1.828f, 0.0985f), new(0.0195f, 0.0115f, 0.012f), new Mat(new Color("#f4efe6"), 0, 0.3f));
            Color iris = _o.GlowingEyes ? _o.Glow : _o.Eyes;
            Blob(new(s * 0.0355f, 1.828f, 0.1075f), new(0.0088f, 0.0098f, 0.005f), new Mat(iris, 0, 0.25f, _o.GlowingEyes ? 2.2f : 0.25f));
            if (!_o.GlowingEyes) Blob(new(s * 0.0355f, 1.828f, 0.1112f), new(0.0042f, 0.0048f, 0.0025f), _dark);
            _s.Sweep([new(s * 0.0165f, 1.8315f, 0.108f), new(s * 0.034f, 1.8405f, 0.1115f), new(s * 0.055f, 1.832f, 0.0965f)], _ => _o.Slim ? 0.0034f : 0.0026f, _dark, Along(h), 5);
            _s.Sweep([new(s * 0.017f, 1.838f, 0.1055f), new(s * 0.036f, 1.8465f, 0.108f), new(s * 0.056f, 1.838f, 0.094f)], _ => 0.0058f, face.Tint(0.93f), Along(h), 6);
            _s.Sweep([new(s * 0.013f, 1.8535f, 0.1125f), new(s * 0.036f, 1.8655f, 0.111f), new(s * 0.064f, 1.859f, 0.091f)], t => (_o.Slim ? 0.0042f : 0.0066f) * (1.15f - t * 0.8f), brow, Along(h), 6);
            if (_o.Ears) _s.Sweep([new(s * 0.09f, 1.82f, 0), new(s * 0.15f, 1.87f, -0.03f), new(s * 0.23f, 1.94f, -0.07f)], t => 0.022f * (1.05f - t), face, Along(h));
            else Blob(new(s * 0.099f, 1.818f, -0.004f), new(0.009f, 0.027f, 0.018f), face, s * -0.15f);
        }
        if (_o.Beard)
        {
            foreach (float s in new[] { 1f, -1f }) // moustache
                _s.Sweep([new(0, 1.776f, 0.121f), new(s * 0.024f, 1.771f, 0.118f), new(s * 0.045f, 1.748f, 0.1f)], t => 0.0095f * (1.1f - t * 0.8f), _hair.Tint(0.95f), Along(h), 7);
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 0.33f;
                var root = new Vector3(MathF.Sin(a) * 0.075f, 1.736f + 0.03f * MathF.Pow(MathF.Abs(a), 1.5f), 0.032f + MathF.Cos(a) * 0.072f);
                _s.Sweep([root, root + new Vector3(MathF.Sin(a) * 0.015f, -0.07f, 0.03f), root + new Vector3(-MathF.Sin(a) * 0.02f, -0.17f + MathF.Abs(a) * 0.06f, 0.035f)], t => 0.03f * (1.05f - t), _hair.Tint(0.85f + (i % 2) * 0.25f), Along(h));
            }
        }

        // skull caps are domes with the front cut higher so the face stays open
        void Dome(float r, float drop, float faceCut, Mat m, Mat? trim, float back = 0f)
        {
            _s.Plate((u, v) =>
            {
                float a = u * MathF.Tau, front = MathF.Pow(MathF.Max(0, MathF.Cos(a)), 0.6f);
                float bottom = Mathf.Lerp(drop, faceCut, front), th = v * 1.57f;
                float rr = MathF.Sin(MathF.Min(1.57f, th * 1.25f)) * r, y = Mathf.Lerp(1.99f, bottom, MathF.Pow(v, 1.5f));
                return new Vector3(MathF.Sin(a) * rr * 0.93f, y, MathF.Cos(a) * rr * 1.08f - back * v);
            }, 28, 9, 0.014f, m, trim, On(h), 0.01f, new Vector3(0, 1.8f, 0), closedU: true);
        }

        switch (_o.Helm)
        {
            case HelmKind.GreatHelm:
                Dome(0.135f, 1.7f, 1.875f, _plate, null);
                // face plate with a glowing T slit left open in the middle
                foreach (float s in new[] { 1f, -1f })
                    _s.Plate((u, v) => { float a = s * Mathf.Lerp(0.16f + 0.05f * v, 1.5f, u); float r = 0.142f - 0.02f * v; return new Vector3(MathF.Sin(a) * r * 0.95f, Mathf.Lerp(1.815f, 1.665f + 0.05f * u, v), MathF.Cos(a) * (r + 0.018f * (1 - u))); }, 8, 5, 0.014f, _plate, _trim, On(h), 0.009f, new Vector3(0, 1.75f, 0));
                _s.Plate((u, v) => { float a = Mathf.Lerp(-1.6f, 1.6f, u); return new Vector3(MathF.Sin(a) * 0.14f, Mathf.Lerp(1.9f, 1.845f, v) - 0.012f * MathF.Cos(a), MathF.Cos(a) * 0.162f); }, 14, 2, 0.012f, _trim, null, On(h), outFrom: new Vector3(0, 1.85f, 0));
                // crest
                _s.Plate((u, v) => { float a = Mathf.Lerp(-0.55f, 2.25f, u); float r = Mathf.Lerp(0.27f, 0.13f, v) - 0.03f * MathF.Cos(a * 14f) * (1 - v); return new Vector3(0.004f * (v - 0.5f), 1.85f + MathF.Cos(a) * r, -MathF.Sin(a) * r * 1.05f); }, 30, 3, 0.022f, _cloth.Tint(1.25f), null, On(h), outFrom: new Vector3(-1, 1.85f, 0));
                break;
            case HelmKind.OpenHelm:
            case HelmKind.Horned:
                Dome(0.135f, 1.76f, 1.875f, _plate, _trim);
                foreach (float s in new[] { 1f, -1f })
                    _s.Plate((u, v) => { float a = s * Mathf.Lerp(0.75f, 1.6f, u); return new Vector3(MathF.Sin(a) * 0.123f, Mathf.Lerp(1.86f, 1.69f, v), MathF.Cos(a) * 0.137f); }, 4, 4, 0.012f, _plate, _trim, On(h), 0.007f, new Vector3(0, 1.75f, 0));
                _s.Solid(Forge.Ridge([new(-0.016f, -0.075f), new(0.016f, -0.075f), new(0.028f, 0.02f), new(0, 0.085f), new(-0.028f, 0.02f)], 0.014f, Vector2.Zero), new Transform3D(new Basis(Vector3.Right, -0.12f), new Vector3(0, 1.88f, 0.152f)), h, _trim);
                if (_o.Helm == HelmKind.Horned)
                    foreach (float s in new[] { 1f, -1f })
                        _s.Sweep([new(s * 0.115f, 1.9f, 0), new(s * 0.2f, 1.925f, 0.01f), new(s * 0.265f, 1.995f, 0.03f), new(s * 0.27f, 2.09f, 0.07f), new(s * 0.225f, 2.17f, 0.12f)], t => 0.042f * MathF.Max(0.03f, 1f - t * 0.97f), new Mat(new Color("#d8c7a4"), 0, 0.5f), Along(h), 9);
                break;
            case HelmKind.Mask:
                Dome(0.13f, 1.72f, 1.87f, _cloth, _trim);
                _s.Plate((u, v) => { float a = Mathf.Lerp(-1.4f, 1.4f, u); return new Vector3(MathF.Sin(a) * 0.105f, Mathf.Lerp(1.81f, 1.69f, v), 0.01f + MathF.Cos(a) * (0.13f - 0.03f * v)); }, 12, 4, 0.01f, _leather, _trim, On(h), 0.006f, new Vector3(0, 1.75f, 0));
                break;
            case HelmKind.Hood:
                _s.Plate((u, v) =>
                {
                    float a = Mathf.Lerp(0.62f, MathF.Tau - 0.62f, u), round = MathF.Sin(MathF.Min(1f, v * 1.9f) * 1.57f);
                    float r = 0.148f * round + 0.05f * MathF.Pow(v, 4f), y = Mathf.Lerp(2.02f, 1.6f, MathF.Pow(v, 1.15f));
                    float peak = 0.055f * (1 - v) + 0.035f * MathF.Max(0, MathF.Cos(a));
                    return new Vector3(MathF.Sin(a) * r, y, MathF.Cos(a) * r * 1.1f + peak);
                }, 24, 12, 0.014f, _cloth, _trim, (_, v) => (h, Bone.Torso, MathF.Pow(v, 4f)), 0.012f, new Vector3(0, 1.8f, 0));
                break;
            default:
                HairDo(Dome);
                break;
        }
        if (_o.Helm is HelmKind.Crown)
        {
            _s.Sweep(Circle(new Vector3(0, 1.895f, 0), Vector3.Up, 0.132f, 20).AsReadOnlyList(), _ => 0.013f, _trim, Along(h), 6, closed: true);
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 0.42f;
                _s.Sweep([new(MathF.Sin(a) * 0.132f, 1.895f, MathF.Cos(a) * 0.132f), new(MathF.Sin(a) * 0.15f, 1.96f + 0.05f * (i % 2), MathF.Cos(a) * 0.15f)], t => 0.015f * (1.05f - t), i == 3 ? _glow : _trim, Along(h));
            }
        }
        if (_o.Helm is HelmKind.Antlers)
            foreach (float s in new[] { 1f, -1f })
            {
                var bone = new Mat(new Color("#b89468"), 0, 0.7f);
                _s.Sweep([new(s * 0.06f, 1.95f, 0), new(s * 0.13f, 2.05f, -0.03f), new(s * 0.21f, 2.13f, -0.02f), new(s * 0.23f, 2.27f, 0.03f)], t => 0.024f * (1.08f - t), bone, Along(h));
                _s.Sweep([new(s * 0.14f, 2.06f, -0.03f), new(s * 0.13f, 2.18f, 0.03f)], t => 0.016f * (1.05f - t), bone, Along(h));
                _s.Sweep([new(s * 0.21f, 2.14f, -0.02f), new(s * 0.32f, 2.2f, -0.03f)], t => 0.015f * (1.05f - t), bone, Along(h));
            }
    }

    /// <summary>A cap of hair with locks over it. Style decides how long they are, where they fall and what the fringe does.</summary>
    private void HairDo(Action<float, float, float, Mat, Mat?, float> dome)
    {
        const Bone h = Bone.Head;
        HairKind k = _o.HairStyle;
        if (k == HairKind.Bald) return;
        dome(0.118f, k == HairKind.Short ? 1.8f : 1.76f, 1.895f, _hair.Tint(0.85f), null, 0.012f);
        void Lock(Vector3[] path, float r, float shade) => _s.Sweep(path, t => r * MathF.Sin(0.55f + t * 2.55f), _hair.Tint(shade), Along(h), 7);
        // fringe: locks from the parting, sweeping to the sides
        float part = k == HairKind.Swept ? -0.055f : 0.012f;
        for (int i = 0; i < 8; i++)
        {
            float to = Mathf.Lerp(-0.112f, 0.112f, i / 7f), side = MathF.Sign(to - part), low = 1.885f - 0.05f * MathF.Pow(MathF.Abs(to) / 0.112f, 2f);
            Lock([new(part + (to - part) * 0.12f, 1.985f, 0.0f), new(part + (to - part) * 0.55f, 1.955f, 0.078f - 0.3f * MathF.Abs(to)), new(to, low + 0.012f, 0.126f - 0.7f * MathF.Abs(to)), new(to + side * 0.01f, low - (k == HairKind.Short ? 0.012f : 0.05f), 0.12f - 0.72f * MathF.Abs(to))], 0.023f, 0.92f + 0.16f * (i % 3) / 2f);
        }
        const int locks = 15;
        float length = k switch { HairKind.Short => 0.08f, HairKind.Swept => 0.15f, HairKind.Tail or HairKind.Braids => 0.1f, _ => _o.Slim ? 0.32f : 0.24f };
        for (int i = 0; i < locks; i++)
        {
            float a = MathF.PI + (i - (locks - 1) / 2f) * 0.27f, wave = 0.008f * MathF.Sin(i * 2.3f);
            var root = new Vector3(MathF.Sin(a) * 0.1f, 1.9f, MathF.Cos(a) * 0.112f);
            Vector3 outward = new(MathF.Sin(a), 0, MathF.Cos(a));
            Lock([root + new Vector3(0, 0.04f, 0) - outward * 0.02f, root + outward * 0.006f - new Vector3(0, length * 0.3f, 0), root + outward * (0.01f + wave) - new Vector3(0, length * 0.75f, 0), root - outward * 0.004f - new Vector3(0, length, 0)], 0.025f, 0.82f + 0.12f * (i % 3));
        }
        if (k == HairKind.Tail)
        {
            Lock([new(0, 1.93f, -0.1f), new(0, 1.95f, -0.17f), new(0.01f, 1.84f, -0.21f), new(-0.01f, 1.7f, -0.2f), new(0, 1.58f, -0.17f)], 0.043f, 0.95f);
            _s.Sweep([new(0, 1.935f, -0.115f), new(0, 1.94f, -0.135f)], _ => 0.03f, _trim, Along(h), 9);
        }
        if (k == HairKind.Braids)
            foreach (float s in new[] { 1f, -1f })
            {
                for (int i = 0; i < 9; i++) _s.Solid(Ball, new Transform3D(Basis.FromScale(new Vector3(0.017f, 0.021f, 0.016f) * (1f - i * 0.05f)), new Vector3(s * (0.1f + (i % 2) * 0.007f), 1.8f - i * 0.025f, 0.035f + i * 0.006f)), h, _hair.Tint(0.85f + 0.2f * (i % 2)));
                _s.Sweep([new(s * 0.106f, 1.582f, 0.07f), new(s * 0.106f, 1.566f, 0.072f)], _ => 0.017f, _trim, Along(h), 8);
            }
    }

    // ---- weapons: modelled pointing up (+Y), then laid into the fist pointing forward ----------------

    private void Weapon(WeaponKind kind, float side)
    {
        if (kind == WeaponKind.None) return;
        Bone hand = L(side, Bone.HandL);
        var grip = new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2f), new Vector3(side * 0.9f, 1.525f, 0.0f));
        Mat steel = new(new Color("#c3cedb"), 1f, 0.25f), wood = new(new Color("#5c3a24"), 0, 0.7f);
        void Put(Mesh m, Mat mat, Vector3 at = default, Basis? turn = null) => _s.Solid(m, grip * new Transform3D(turn ?? Basis.Identity, at), hand, mat);
        void Bar(Vector3[] path, Func<float, float> r, Mat m, int sides = 8, bool closed = false)
        {
            var p = new Vector3[path.Length];
            for (int i = 0; i < p.Length; i++) p[i] = grip * path[i];
            _s.Sweep(p, r, m, Along(hand), sides, closed);
        }
        var side90 = new Basis(Vector3.Up, Mathf.Pi / 2f); // turns flat pieces so the edge leads the swing
        void Point(float y) { if (side < 0 || _o.Main == WeaponKind.Bow) (Tip, TipBone) = (grip * new Vector3(0, y, 0) - Rig.Joint[(int)hand], hand); }
        void Haft(float from, float to, float r, Mat m) => Bar([new(0, from, 0), new(0, (from + to) / 2, 0), new(0, to, 0)], _ => r, m);
        void Band(float y, float r) => Bar([new(0, y - 0.014f, 0), new(0, y + 0.014f, 0)], _ => r, _trim);

        switch (kind)
        {
            case WeaponKind.Sword or WeaponKind.Greatsword or WeaponKind.Dagger:
            {
                float len = kind switch { WeaponKind.Greatsword => 1.45f, WeaponKind.Dagger => 0.5f, _ => 0.98f }, w = kind switch { WeaponKind.Greatsword => 0.105f, WeaponKind.Dagger => 0.05f, _ => 0.07f };
                float g = kind == WeaponKind.Greatsword ? 0.2f : 0.09f;
                Put(Forge.Ridge([new(-w, g), new(w, g), new(w * 0.8f, g + len * 0.25f), new(w * 1.15f, g + len * 0.72f), new(0, g + len), new(-w * 1.15f, g + len * 0.72f), new(-w * 0.8f, g + len * 0.25f)], 0.024f, new Vector2(0, g + len * 0.5f), 0.55f), steel, turn: side90);
                Put(new BoxMesh { Size = new Vector3(0.05f, w * 0.0f + len * 0.6f, 0.016f) }, _glow with { Glow = 1.6f }, new Vector3(0, g + len * 0.36f, 0), side90);
                float q = w * 2.1f;
                Put(Forge.Ridge([new(-q, g + 0.05f), new(-q * 0.7f, g - 0.035f), new(0, g - 0.055f), new(q * 0.7f, g - 0.035f), new(q, g + 0.05f), new(q * 0.5f, g + 0.03f), new(0, g + 0.05f), new(-q * 0.5f, g + 0.03f)], 0.042f, new Vector2(0, g)), _trim, turn: side90);
                Haft(-g - 0.06f, g, 0.02f, _leather);
                Put(Forge.Rock(3, 0.8f), _trim, new Vector3(0, -g - 0.08f, 0), Basis.FromScale(Vector3.One * 0.04f));
                Point(g + len * 0.8f);
                break;
            }
            case WeaponKind.Axe or WeaponKind.Greataxe:
            {
                float k = kind == WeaponKind.Greataxe ? 1.45f : 1f, y = (kind == WeaponKind.Greataxe ? 0.95f : 0.52f);
                Haft(-0.22f * k, y + 0.12f * k, 0.02f * k, wood);
                Vector2[] blade = [new(0.0f, y - 0.05f * k), new(0.1f * k, y - 0.03f * k), new(0.2f * k, y - 0.17f * k), new(0.29f * k, y - 0.02f * k), new(0.27f * k, y + 0.14f * k), new(0.19f * k, y + 0.2f * k), new(0.1f * k, y + 0.07f * k), new(0, y + 0.07f * k)];
                Put(Forge.Ridge(blade, 0.028f * k, new Vector2(0.1f * k, y + 0.01f), 0.62f), steel, turn: new Basis(Vector3.Up, -Mathf.Pi / 2f));
                if (kind == WeaponKind.Greataxe) Put(Forge.Ridge(blade, 0.028f * k, new Vector2(0.1f * k, y + 0.01f), 0.62f), steel, turn: side90);
                else Put(Forge.Lathe([new(0.03f, 0), new(0.022f, 0.06f), new(0, 0.15f)], 6), steel, new Vector3(0, y, -0.02f), new Basis(Vector3.Right, -1.57f));
                Band(y - 0.07f * k, 0.036f * k); Band(y + 0.09f * k, 0.036f * k); Band(-0.18f * k, 0.03f * k);
                Put(Forge.Rock(8, 0.7f), _glow, new Vector3(0, y + 0.01f, 0), Basis.FromScale(new Vector3(0.042f, 0.045f, 0.042f) * k));
                Point(y);
                break;
            }
            case WeaponKind.Mace:
                Haft(-0.16f, 0.5f, 0.02f, _leather);
                Put(Forge.Lathe([new(0.03f, 0), new(0.075f, 0.05f), new(0.085f, 0.12f), new(0.06f, 0.2f), new(0, 0.26f)], 8), _trim, new Vector3(0, 0.42f, 0));
                for (int i = 0; i < 6; i++) Put(Forge.Ridge([new(0.05f, 0), new(0.13f, 0.06f), new(0.14f, 0.13f), new(0.05f, 0.21f)], 0.014f), steel, new Vector3(0, 0.42f, 0), new Basis(Vector3.Up, MathF.Tau * i / 6f));
                Put(Forge.Rock(8, 0.7f), _glow, new Vector3(0, 0.68f, 0), Basis.FromScale(Vector3.One * 0.045f));
                Point(0.6f);
                break;
            case WeaponKind.Staff or WeaponKind.Totem:
                Bar([new(0, -0.95f, 0), new(0.012f, -0.4f, 0.008f), new(-0.008f, 0.1f, 0), new(0.01f, 0.5f, -0.006f), new(0, 0.82f, 0)], t => 0.019f + 0.011f * t, wood);
                Band(-0.9f, 0.034f); Band(0.3f, 0.032f); Band(0.55f, 0.036f); Band(0.78f, 0.044f);
                // three claws closing around a burning gem
                for (int i = 0; i < 3; i++)
                {
                    var spin = new Basis(Vector3.Up, MathF.Tau * i / 3f + 0.5f);
                    Bar([spin * new Vector3(0.02f, 0.76f, 0), spin * new Vector3(0.115f, 0.85f, 0), spin * new Vector3(0.14f, 0.99f, 0), spin * new Vector3(0.09f, 1.12f, 0), spin * new Vector3(0.03f, 1.2f, 0)], t => 0.027f * (1.06f - t), _trim);
                }
                Put(Forge.Rock(21, 0.55f, 12), _glow with { Glow = 3.2f }, new Vector3(0, 0.98f, 0), Basis.FromScale(new Vector3(0.07f, 0.105f, 0.07f)));
                Point(0.98f);
                break;
            case WeaponKind.Bow:
                foreach (float e in new[] { 1f, -1f })
                {
                    Bar([new(0, 0.02f * e, 0), new(0, 0.2f * e, 0.055f), new(0, 0.45f * e, 0.03f), new(0, 0.66f * e, -0.1f), new(0, 0.76f * e, -0.13f), new(0, 0.84f * e, -0.09f)], t => 0.028f * (1.12f - t), wood);
                    Bar([new(0, 0.16f * e, 0.05f), new(0, 0.3f * e, 0.06f), new(0, 0.42f * e, 0.05f)], t => 0.034f, _trim);
                    Put(Forge.Lathe([new(0.02f, 0), new(0.016f, 0.05f), new(0, 0.13f)], 6), _trim, new Vector3(0, 0.45f * e, 0.05f), new Basis(Vector3.Right, 1.2f));
                    Put(Forge.Rock(8, 0.7f), _glow, new Vector3(0, 0.13f * e, 0.055f), Basis.FromScale(Vector3.One * 0.03f));
                }
                Bar([new(0, -0.76f, -0.13f), new(0, 0, -0.135f), new(0, 0.76f, -0.13f)], _ => 0.004f, _glow with { Glow = 1f }, 4);
                Point(0f);
                Quiver();
                break;
        }
    }

    private void Quiver()
    {
        var at = new Transform3D(new Basis(Vector3.Back, -0.5f), new Vector3(0.02f, 1.4f, -0.23f));
        _s.Solid(Forge.Lathe([new(0, -0.28f), new(0.055f, -0.27f), new(0.075f, 0.24f), new(0.085f, 0.26f), new(0.07f, 0.27f)], 10), at, Bone.Torso, _leather);
        for (int i = 0; i < 6; i++)
            _s.Solid(Forge.Ridge([new(-0.022f, 0), new(0.022f, 0), new(0.022f, 0.09f), new(0, 0.12f), new(-0.022f, 0.09f)], 0.006f), at * new Transform3D(new Basis(Vector3.Up, i), new Vector3(MathF.Sin(i * 1.05f) * 0.045f, 0.27f + (i % 2) * 0.03f, MathF.Cos(i * 1.05f) * 0.045f)), Bone.Torso, new Mat(new Color("#e6dfc4"), 0, 0.8f));
    }

    private void Shield()
    {
        // held out past the left fist, facing along the forearm: with the arm bent forward that is towards the enemy
        const Bone b = Bone.HandL;
        var at = new Transform3D(new Basis(new Vector3(0, 1, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 0)), new Vector3(0.985f, 1.5f, -0.04f));
        Vector2[] outline = [new(0f, -0.52f), new(0.2f, -0.36f), new(0.31f, -0.08f), new(0.33f, 0.26f), new(0.18f, 0.27f), new(0f, 0.38f), new(-0.18f, 0.27f), new(-0.33f, 0.26f), new(-0.31f, -0.08f), new(-0.2f, -0.36f)];
        Vector2[] Grow(float k) { var r = new Vector2[outline.Length]; for (int i = 0; i < r.Length; i++) r[i] = outline[i] * k; return r; }
        void Put(Mesh m, Mat mat, float z, Basis? s = null) => _s.Solid(m, at * new Transform3D(s ?? Basis.Identity, new Vector3(0, 0, z)), b, mat);
        Put(Forge.Ridge(Grow(1.1f), 0.045f, Vector2.Zero, 0.86f), _trim, 0);
        Put(Forge.Ridge(outline, 0.075f, Vector2.Zero, 0.8f), _plate, 0.008f);
        Put(Forge.Ridge(Grow(0.62f), 0.05f, Vector2.Zero, 0.86f), _trim, 0.045f);
        Put(Forge.Ridge(Grow(0.52f), 0.055f, Vector2.Zero, 0.86f), _cloth, 0.052f);
        Put(Forge.Rock(12, 0.65f, 10), _glow, 0.11f, Basis.FromScale(new Vector3(0.06f, 0.1f, 0.035f)));
    }
}

internal static class ListTools
{
    public static IReadOnlyList<Vector3> AsReadOnlyList(this Vector3[] a) => a;
}
