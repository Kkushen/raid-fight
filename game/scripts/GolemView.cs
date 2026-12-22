using System;
using System.Collections.Generic;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>An ember golem: chiselled boulders held together by heat. One mesh on its own little skeleton, posed in code.</summary>
public partial class GolemView(Enemy unit, float size) : EnemyView(unit, size)
{
    private enum J { Body, Torso, Head, ArmL, ForeL, ArmR, ForeR, LegL, LegR }
    private static readonly Vector3[] At =
    [
        Vector3.Zero, new(0, 2.5f, 0), new(0, 4.8f, 0.75f), new(1.75f, 4.25f, 0.1f), new(2.23f, 2.95f, 0.22f),
        new(-1.75f, 4.25f, 0.1f), new(-2.23f, 2.95f, 0.22f), new(0.78f, 2.15f, 0), new(-0.78f, 2.15f, 0),
    ];
    private static readonly int[] Up = [-1, 0, 1, 1, 3, 1, 5, 0, 0];

    private static ArrayMesh? _shared;
    private static Skin? _skin;

    private readonly Vector3[] _turn = new Vector3[9];
    private Skeleton3D _skeleton = null!;
    private MeshInstance3D _mesh = null!;
    private OmniLight3D _core = null!;
    private float _swing, _flash, _walk, _spawn;
    private bool _left;

    public override Vector3 Chest => GlobalPosition + GlobalBasis.Z * 0.9f * Size + new Vector3(0, 3.4f * Size, 0);
    public override float Height => 6.6f * Size;

    private static ArrayMesh Model()
    {
        var s = new Sculptor();
        Mat slab = new(new Color("#55454f"), 0, 0.9f), pale = new(new Color("#7d6871"), 0, 0.85f), hot = new(new Color("#33262c"), 0, 0.9f, -1f);
        Mat shard = new(new Color("#ff5a14"), 0, 0.5f, 1.3f), molten = new(new Color("#ff4a0c"), 0, 0.5f, 2.6f);

        void Rock(J j, int seed, Mat m, Vector3 at, Vector3 scale, Vector3 turn = default, float chisel = 0.68f) =>
            Put(j, Forge.Rock(seed, chisel, 15), m, at, scale, turn);
        void Put(J j, Mesh mesh, Mat m, Vector3 at, Vector3 scale, Vector3 turn = default) =>
            s.Solid(mesh, new Transform3D(Basis.FromEuler(turn * (Mathf.Pi / 180f)).ScaledLocal(scale), At[(int)j] + at), (Bone)(int)j, m, 1.2f, 0.6f);
        void Spike(J j, float w, float len, Vector3 at, Vector3 turn, Mat m) =>
            Put(j, Forge.Lathe([new(w, 0), new(w * 1.1f, len * 0.25f), new(0f, len)], 5), m, at, Vector3.One, turn);

        Rock(J.Torso, 1, hot, new(0, 0.15f, 0), new(0.95f, 0.8f, 0.8f));
        Rock(J.Torso, 2, slab, new(0, 1.35f, 0.05f), new(1.75f, 1.15f, 1.15f));
        Rock(J.Torso, 3, pale, new(-0.62f, 1.4f, 0.75f), new(0.8f, 0.75f, 0.45f), new(8, -14, 6));
        Rock(J.Torso, 4, pale, new(0.62f, 1.4f, 0.75f), new(0.8f, 0.75f, 0.45f), new(8, 14, -6));
        Rock(J.Torso, 5, molten, new(0, 1.05f, 0.98f), new(0.3f, 0.42f, 0.25f));
        Rock(J.Torso, 6, slab, new(0, 1.7f, -0.8f), new(1.25f, 1.1f, 0.7f), new(-20, 0, 0));
        for (int i = 0; i < 7; i++)
        {
            float x = (i - 3) * 0.42f;
            Spike(J.Torso, 0.19f, 1.15f + 0.45f * MathF.Cos(x), new(x, 2.05f - MathF.Abs(x) * 0.2f, -0.85f), new(-38, 0, -x * 26), shard);
        }
        Rock(J.Head, 10, slab, new(0, 0.12f, 0), new(0.56f, 0.55f, 0.55f));
        Rock(J.Head, 11, pale, new(0, 0.36f, 0.32f), new(0.56f, 0.2f, 0.32f), new(16, 0, 0));
        Rock(J.Head, 12, pale, new(0, -0.28f, 0.28f), new(0.46f, 0.24f, 0.38f));
        Rock(J.Head, 13, molten, new(0, -0.07f, 0.36f), new(0.34f, 0.1f, 0.14f));
        for (int i = 0; i < 6; i++) Spike(J.Head, 0.05f, 0.2f, new((i - 2.5f) * 0.115f, i % 2 == 0 ? -0.17f : 0.06f, 0.5f - MathF.Abs(i - 2.5f) * 0.03f), new(i % 2 == 0 ? 0 : 180, 0, 0), pale);
        foreach (float k in new[] { 1f, -1f })
        {
            Rock(J.Head, 14, molten, new(0.21f * k, 0.17f, 0.5f), new(0.115f, 0.07f, 0.08f), new(0, 0, 18 * k));
            Vector3 h = At[(int)J.Head];
            s.Sweep([h + new Vector3(0.4f * k, 0.4f, 0), h + new Vector3(0.85f * k, 0.6f, 0.1f), h + new Vector3(1.15f * k, 1.0f, 0.25f), h + new Vector3(1.12f * k, 1.55f, 0.5f)], t => 0.22f * (1.04f - t), pale with { Color = new Color("#4a3a42") }, _ => ((Bone)(int)J.Head, (Bone)(int)J.Head, 0f), 7);

            J arm = k > 0 ? J.ArmL : J.ArmR, fore = k > 0 ? J.ForeL : J.ForeR, leg = k > 0 ? J.LegL : J.LegR;
            Rock(arm, 20, slab, new(0.28f * k, 0.2f, 0), new(0.98f, 0.85f, 0.95f), new(0, 0, -14 * k));
            Rock(arm, 21, pale, new(0.36f * k, 0.62f, 0), new(0.95f, 0.42f, 0.98f), new(0, 0, -20 * k));
            for (int i = 0; i < 3; i++) Spike(arm, 0.155f, 0.95f, new((0.4f + 0.2f * i) * k, 0.85f - 0.14f * i, (i - 1) * 0.48f), new((i - 1) * 22, 0, -34 * k), shard);
            Rock(arm, 22, hot, new(0.4f * k, -0.75f, 0.05f), new(0.46f, 0.62f, 0.46f));
            Rock(fore, 23, slab, new(0.05f * k, -0.45f, 0.15f), new(0.66f, 0.85f, 0.68f));
            Rock(fore, 24, pale, new(0.22f * k, -0.4f, 0.15f), new(0.58f, 0.62f, 0.72f), new(0, 0, 8 * k));
            Rock(fore, 25, hot, new(0, -1.35f, 0.25f), new(0.72f, 0.6f, 0.74f));
            for (int f = 0; f < 3; f++) Rock(fore, 26 + f, slab, new((f - 1) * 0.42f, -1.65f, 0.62f), new(0.24f, 0.4f, 0.28f), new(-28, 0, 0));
            Rock(leg, 30, hot, new(0, -0.4f, 0), new(0.56f, 0.7f, 0.58f));
            Rock(leg, 31, slab, new(0.05f * k, -1.25f, 0.08f), new(0.7f, 0.75f, 0.72f));
            Rock(leg, 32, pale, new(0.05f * k, -1.85f, 0.32f), new(0.85f, 0.42f, 1.05f));
        }
        return s.Build(RaiderView.Material);
    }

    public override void _Ready()
    {
        Position = RaiderView.Stage(Unit.Pos);
        _skeleton = new Skeleton3D { Scale = Vector3.One * Size };
        for (int i = 0; i < At.Length; i++)
        {
            _skeleton.AddBone(((J)i).ToString());
            if (Up[i] >= 0) _skeleton.SetBoneParent(i, Up[i]);
            _skeleton.SetBoneRest(i, new Transform3D(Basis.Identity, At[i] - (Up[i] >= 0 ? At[Up[i]] : Vector3.Zero)));
        }
        _skeleton.ResetBonePoses();
        AddChild(_skeleton);
        if (_skin is null)
        {
            _skin = new Skin();
            for (int i = 0; i < At.Length; i++) _skin.AddBind(i, new Transform3D(Basis.Identity, -At[i]));
        }
        _mesh = new MeshInstance3D { Mesh = _shared ??= Model(), Skin = _skin, ExtraCullMargin = 3f };
        _skeleton.AddChild(_mesh);
        _mesh.Skeleton = new NodePath("..");
        _core = new OmniLight3D { Position = new Vector3(0, 3.2f * Size, 1.8f * Size), LightColor = new Color(1f, 0.38f, 0.1f), LightEnergy = 3f * Size, OmniRange = 8f * Size + 1f };
        AddChild(_core);
        if (Unit.IsBoss) AddChild(SpellFx.Aura(School.Fire, 1.9f * Size, 3.6f * Size, 40));
    }

    public override void Swing() { _swing = 1f; _left = !_left; }
    public override void Hit(float amount) => _flash = MathF.Max(_flash, Mathf.Clamp(amount / 900f, 0.06f, 0.3f));

    protected override void Animate(float delta)
    {
        _spawn = MathF.Min(1f, _spawn + delta * 1.6f);
        _swing = MathF.Max(0f, _swing - delta * 1.7f);
        _flash = MathF.Max(0f, _flash - delta * 2.5f);
        _mesh.SetInstanceShaderParameter("flash", _flash);

        float breath = MathF.Sin(Clock * 1.5f);
        _walk = Mathf.Lerp(_walk, Unit.Moving ? 1f : 0f, delta * 6f);
        float stride = MathF.Sin(Clock * (Unit.IsBoss ? 5f : 11f)) * _walk;
        float raiseL = -8 + breath * 4 + stride * 26, raiseR = -8 - breath * 4 - stride * 26, pitch = 6 + breath * 2, spread = 6, bend = -26;
        float strike = _swing > 0.62f ? Mathf.SmoothStep(1f, 0.62f, _swing) * -125f : _swing > 0 ? Mathf.Lerp(-10f, -125f, MathF.Pow(_swing / 0.62f, 2.2f)) : 0f;
        if (_left) raiseL += strike; else raiseR += strike;
        float twist = Mathf.Sin(_swing * MathF.PI) * (_left ? 16f : -16f);

        float progress = CastProgress, fast = 11f;
        if (Unit.Casting?.Id == "slam")
        {
            float up = progress < 0.86f ? Mathf.SmoothStep(0f, 0.5f, progress) : 1f - Mathf.SmoothStep(0.86f, 0.97f, progress);
            raiseL = raiseR = Mathf.Lerp(-35f, -172f, up);
            (pitch, bend) = (Mathf.Lerp(34f, -16f, up), -12);
            if (progress > 0.86f) fast = 26f;
        }
        else if (Unit.Casting is not null)
        {
            float k = MathF.Min(1f, progress * 4f);
            raiseL = raiseR = Mathf.Lerp(-8, Unit.Casting.Interruptible ? -62 : -120, k) + MathF.Sin(Clock * 22f) * 2f;
            (spread, pitch) = (Mathf.Lerp(6, 48, k), Mathf.Lerp(6, -12, k));
        }
        float w = 1f - MathF.Exp(-fast * delta);
        Turn(J.ArmL, new(raiseL, 0, spread), w); Turn(J.ArmR, new(raiseR, 0, -spread), w);
        Turn(J.ForeL, new(bend, 0, 0), w); Turn(J.ForeR, new(bend, 0, 0), w);
        Turn(J.Torso, new(pitch, twist, 0), w);
        Turn(J.Head, new(-pitch * 0.7f, MathF.Sin(Clock * 0.6f) * 8f, 0), 1);
        Turn(J.LegL, new(-stride * 24, 0, 0), 1); Turn(J.LegR, new(stride * 24, 0, 0), 1);
        _skeleton.SetBonePosePosition(0, new Vector3(0, MathF.Abs(stride) * 0.12f + breath * 0.04f - (Unit.IsBoss ? 0 : (1f - _spawn) * 5f), 0));
        _core.LightEnergy = (3f + (Unit.Casting is null ? 0 : 5f * progress)) * Size;
    }

    private void Turn(J joint, Vector3 to, float w)
    {
        int i = (int)joint;
        _turn[i] = _turn[i].Lerp(to, w);
        _skeleton.SetBonePoseRotation(i, Quaternion.FromEuler(_turn[i] * (Mathf.Pi / 180f)));
    }

    protected override void Died() => SpellFx.Impact(GetParent(), School.Fire, Chest, Unit.IsBoss ? 5f : 1.8f);

    protected override void Dying(float delta, float since)
    {
        Turn(J.Body, new(MathF.Min(24f, since * 26f), 0, 0), 1);
        _skeleton.SetBonePosePosition(0, new Vector3(0, -since * since * 1.6f, 0));
        _core.LightEnergy = MathF.Max(0, _core.LightEnergy - delta * 5f);
        if (since > 2.6f) Visible = false;
    }
}
