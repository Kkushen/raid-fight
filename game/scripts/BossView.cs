using System;
using System.Collections.Generic;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>An ember golem: chiselled boulders held together by heat, animated in code. Also used small for Cinderlings.</summary>
public partial class BossView : Node3D
{
    public Enemy Unit { get; }
    public float Size { get; }
    public Vector3 Chest => GlobalPosition + new Vector3(0, 3.3f * Size, 0);

    private readonly List<ShaderMaterial> _mats = new();
    private Node3D _body = null!, _torso = null!, _head = null!, _armL = null!, _armR = null!, _legL = null!, _legR = null!;
    private Node3D _foreL = null!, _foreR = null!;
    private OmniLight3D _core = null!;
    private float _clock, _swing, _flash, _dead, _walk, _spawn;
    private bool _left;

    public BossView(Enemy unit)
    {
        Unit = unit;
        Size = unit.IsBoss ? 1.15f : 0.34f;
    }

    private ShaderMaterial Stone(string hex, float crack)
    {
        ShaderMaterial m = Forge.Paint(new Color(hex), 0.7f, 2.2f, 0.85f, crack: crack, rim: 0.35f);
        _mats.Add(m);
        return m;
    }

    public override void _Ready()
    {
        Position = RaiderView.Stage(Unit.Pos);
        ShaderMaterial slab = Stone("#3f3440", 0f), hot = Stone("#2c2228", 1f), pale = Stone("#5f4c55", 0f);
        ShaderMaterial shard = Forge.Glow(new Color(1f, 0.24f, 0.03f), 1.5f);
        ShaderMaterial molten = Forge.Glow(new Color(1f, 0.26f, 0.03f), 2.6f);
        _body = new Node3D { Scale = Vector3.One * Size };
        AddChild(_body);

        MeshInstance3D B(Node3D parent, int seed, Material m, Vector3 at, Vector3 scale, Vector3 turn = default, float chisel = 0.68f)
        {
            MeshInstance3D p = Forge.Part(Forge.Rock(seed, chisel, 15), m, at, turn, scale);
            parent.AddChild(p);
            return p;
        }
        Node3D N(Node3D parent, Vector3 at) { var n = new Node3D { Position = at }; parent.AddChild(n); return n; }

        _torso = N(_body, new Vector3(0, 2.5f, 0));
        B(_torso, 1, hot, new Vector3(0, 0.15f, 0), new Vector3(0.95f, 0.8f, 0.8f));
        B(_torso, 2, slab, new Vector3(0, 1.35f, 0.05f), new Vector3(1.75f, 1.15f, 1.15f));
        B(_torso, 3, pale, new Vector3(-0.62f, 1.4f, 0.75f), new Vector3(0.8f, 0.75f, 0.45f), new Vector3(8, -14, 6));
        B(_torso, 4, pale, new Vector3(0.62f, 1.4f, 0.75f), new Vector3(0.8f, 0.75f, 0.45f), new Vector3(8, 14, -6));
        B(_torso, 5, molten, new Vector3(0, 1.05f, 0.98f), new Vector3(0.3f, 0.42f, 0.25f));
        B(_torso, 6, slab, new Vector3(0, 1.7f, -0.8f), new Vector3(1.25f, 1.1f, 0.7f), new Vector3(-20, 0, 0));
        for (int i = 0; i < 7; i++)
        {
            float x = (i - 3) * 0.42f;
            _torso.AddChild(Forge.Part(Forge.Lathe([new(0.17f, 0), new(0.2f, 0.35f), new(0f, 1.15f + 0.45f * MathF.Cos(x))], 5), shard, new Vector3(x, 2.05f - MathF.Abs(x) * 0.2f, -0.85f), new Vector3(-38, 0, -x * 26)));
        }

        _head = N(_torso, new Vector3(0, 2.3f, 0.75f));
        B(_head, 10, slab, new Vector3(0, 0.12f, 0), new Vector3(0.56f, 0.55f, 0.55f));
        B(_head, 11, pale, new Vector3(0, 0.36f, 0.32f), new Vector3(0.56f, 0.2f, 0.32f), new Vector3(16, 0, 0));
        B(_head, 12, pale, new Vector3(0, -0.28f, 0.28f), new Vector3(0.46f, 0.24f, 0.38f));
        B(_head, 13, molten, new Vector3(0, -0.07f, 0.36f), new Vector3(0.34f, 0.1f, 0.14f));
        for (int i = 0; i < 6; i++)
            _head.AddChild(Forge.Part(Forge.Lathe([new(0.055f, 0), new(0.04f, 0.08f), new(0f, 0.2f)], 5), pale, new Vector3((i - 2.5f) * 0.115f, i % 2 == 0 ? -0.17f : 0.06f, 0.5f - MathF.Abs(i - 2.5f) * 0.03f), new Vector3(i % 2 == 0 ? 0 : 180, 0, 0)));
        foreach (float s in new[] { 1f, -1f })
        {
            B(_head, 14, molten, new Vector3(0.21f * s, 0.17f, 0.5f), new Vector3(0.115f, 0.07f, 0.08f), new Vector3(0, 0, 18 * s));
            Node3D horn = N(_head, new Vector3(0.42f * s, 0.4f, 0));
            horn.RotationDegrees = new Vector3(18, 0, -62 * s);
            horn.AddChild(Forge.Part(Forge.Lathe([new(0.2f, 0), new(0.19f, 0.4f), new(0.13f, 0.75f)], 7), pale));
            Node3D end = N(horn, new Vector3(0, 0.7f, 0));
            end.RotationDegrees = new Vector3(28, 0, 48 * s);
            end.AddChild(Forge.Part(Forge.Lathe([new(0.135f, 0), new(0.09f, 0.4f), new(0f, 0.95f)], 7), shard));
        }

        (_armL, _foreL) = Arm(1f);
        (_armR, _foreR) = Arm(-1f);
        _legL = Leg(1f);
        _legR = Leg(-1f);

        (Node3D, Node3D) Arm(float s)
        {
            Node3D arm = N(_torso, new Vector3(1.75f * s, 1.75f, 0.1f));
            B(arm, 20, slab, new Vector3(0.28f * s, 0.2f, 0), new Vector3(0.98f, 0.85f, 0.95f), new Vector3(0, 0, -14 * s));
            B(arm, 21, pale, new Vector3(0.36f * s, 0.62f, 0), new Vector3(0.95f, 0.42f, 0.98f), new Vector3(0, 0, -20 * s));
            for (int i = 0; i < 3; i++)
                arm.AddChild(Forge.Part(Forge.Lathe([new(0.15f, 0), new(0.16f, 0.25f), new(0f, 0.95f)], 5), shard, new Vector3((0.4f + 0.2f * i) * s, 0.85f - 0.14f * i, (i - 1) * 0.48f), new Vector3((i - 1) * 22, 0, -34 * s)));
            B(arm, 22, hot, new Vector3(0.4f * s, -0.75f, 0.05f), new Vector3(0.46f, 0.62f, 0.46f));
            Node3D fore = N(arm, new Vector3(0.48f * s, -1.3f, 0.12f));
            B(fore, 23, slab, new Vector3(0.05f * s, -0.45f, 0.15f), new Vector3(0.66f, 0.85f, 0.68f));
            B(fore, 24, pale, new Vector3(0.22f * s, -0.4f, 0.15f), new Vector3(0.58f, 0.62f, 0.72f), new Vector3(0, 0, 8 * s));
            B(fore, 25, hot, new Vector3(0, -1.35f, 0.25f), new Vector3(0.72f, 0.6f, 0.74f));
            for (int f = 0; f < 3; f++) B(fore, 26 + f, slab, new Vector3((f - 1) * 0.42f, -1.65f, 0.62f), new Vector3(0.24f, 0.4f, 0.28f), new Vector3(-28, 0, 0));
            return (arm, fore);
        }
        Node3D Leg(float s)
        {
            Node3D leg = N(_body, new Vector3(0.78f * s, 2.15f, 0));
            B(leg, 30, hot, new Vector3(0, -0.4f, 0), new Vector3(0.56f, 0.7f, 0.58f));
            B(leg, 31, slab, new Vector3(0.05f * s, -1.25f, 0.08f), new Vector3(0.7f, 0.75f, 0.72f));
            B(leg, 32, pale, new Vector3(0.05f * s, -1.85f, 0.32f), new Vector3(0.85f, 0.42f, 1.1f));
            return leg;
        }

        _core = new OmniLight3D { Position = new Vector3(0, 3.2f * Size, 1.8f * Size), LightColor = new Color(1f, 0.38f, 0.1f), LightEnergy = 3f * Size, OmniRange = 8f * Size + 1f };
        AddChild(_core);
        AddChild(new GpuParticles3D
        {
            Amount = 40, Lifetime = 1.6, Position = new Vector3(0, 3.6f * Size, 0), LocalCoords = false,
            ProcessMaterial = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = 1.9f * Size, Direction = Vector3.Up, Spread = 30, InitialVelocityMin = 0.5f, InitialVelocityMax = 1.8f, Gravity = new Vector3(0, 0.8f, 0), ScaleMin = 0.4f, ScaleMax = 1.2f },
            DrawPass1 = new QuadMesh { Size = Vector2.One * 0.08f, Material = SpellFx.Sprite(new Color(1f, 0.45f, 0.12f) * 4f) },
        });
    }

    public void Swing() { _swing = 1f; _left = !_left; }
    public void Hit(float amount) => _flash = MathF.Max(_flash, Mathf.Clamp(amount / 350f, 0.1f, 0.5f));

    public void Tick(double deltaD)
    {
        float delta = (float)deltaD;
        _clock += delta;
        _spawn = MathF.Min(1f, _spawn + delta * 1.6f);
        _swing = MathF.Max(0f, _swing - delta * 1.7f);
        _flash = MathF.Max(0f, _flash - delta * 3.5f);
        foreach (ShaderMaterial m in _mats) m.SetShaderParameter("flash", _flash * 0.12f);
        Position = Position.Lerp(RaiderView.Stage(Unit.Pos), 1f - MathF.Exp(-10f * delta));
        if (!Unit.Alive) { Crumble(delta); return; }
        Rotation = new Vector3(0, Mathf.LerpAngle(Rotation.Y, MathF.Atan2(Unit.Facing.X, Unit.Facing.Y), 1f - MathF.Exp(-6f * delta)), 0);

        float breath = MathF.Sin(_clock * 1.5f);
        _walk = Mathf.Lerp(_walk, Unit.Moving ? 1f : 0f, delta * 6f);
        float stride = MathF.Sin(_clock * (Unit.IsBoss ? 5f : 11f)) * _walk;
        float hit = _swing > 0 ? Mathf.Sin(_swing * MathF.PI) : 0f;

        // targets: arm raise (degrees, negative is up and forward), torso pitch, forearm bend
        float raiseL = -8 + breath * 4 + stride * 26, raiseR = -8 - breath * 4 - stride * 26, pitch = 6 + breath * 2, spread = 6, bend = -26;
        float strike = _swing > 0.62f ? Mathf.SmoothStep(1f, 0.62f, _swing) * -125f : _swing > 0 ? Mathf.Lerp(-10f, -125f, MathF.Pow((_swing) / 0.62f, 2.2f)) : 0f;
        if (_left) raiseL += strike; else raiseR += strike;
        float twist = hit * (_left ? 16f : -16f);

        string? spell = Unit.Casting?.Id;
        float progress = Unit.Casting is null ? 0 : Mathf.Clamp(1f - (Unit.CastEndsAt - _simTime) / Unit.Casting.CastTime, 0, 1);
        if (spell == "slam")
        {
            float up = progress < 0.86f ? Mathf.SmoothStep(0f, 0.5f, progress) : 1f - Mathf.SmoothStep(0.86f, 0.97f, progress);
            raiseL = raiseR = Mathf.Lerp(-35f, -172f, up);
            pitch = Mathf.Lerp(34f, -16f, up);
            bend = -12;
        }
        else if (spell == "scorch" || spell == "embers")
        {
            float k = MathF.Min(1f, progress * 4f);
            raiseL = raiseR = Mathf.Lerp(-8, spell == "scorch" ? -62 : -120, k) + MathF.Sin(_clock * 22f) * 2f;
            spread = Mathf.Lerp(6, 48, k);
            pitch = Mathf.Lerp(6, -12, k);
        }
        float w = 1f - MathF.Exp(-(spell == "slam" && progress > 0.86f ? 26f : 11f) * delta);
        _armL.RotationDegrees = _armL.RotationDegrees.Lerp(new Vector3(raiseL, 0, spread), w);
        _armR.RotationDegrees = _armR.RotationDegrees.Lerp(new Vector3(raiseR, 0, -spread), w);
        _foreL.RotationDegrees = _foreL.RotationDegrees.Lerp(new Vector3(bend, 0, 0), w);
        _foreR.RotationDegrees = _foreR.RotationDegrees.Lerp(new Vector3(bend, 0, 0), w);
        _torso.RotationDegrees = _torso.RotationDegrees.Lerp(new Vector3(pitch, twist, 0), w);
        _head.RotationDegrees = new Vector3(-pitch * 0.7f, MathF.Sin(_clock * 0.6f) * 8f, 0);
        _legL.RotationDegrees = new Vector3(-stride * 24, 0, 0);
        _legR.RotationDegrees = new Vector3(stride * 24, 0, 0);
        _body.Position = new Vector3(0, (MathF.Abs(stride) * 0.12f + breath * 0.04f - (1f - _spawn) * 4f) * Size, 0);
        _core.LightEnergy = (3f + (Unit.Casting is null ? 0 : 7f * progress)) * Size;
    }

    private float _simTime;
    public void Sync(float simTime) => _simTime = simTime;

    private void Crumble(float delta)
    {
        if (_dead == 0f)
        {
            GetParent().AddChild(At(SpellFx.Burst(new Color(1f, 0.4f, 0.1f), Unit.IsBoss ? 5f : 1.6f, Unit.IsBoss ? 220 : 50, 0.3f, 1.3f), Chest));
        }
        _dead += delta;
        _body.RotationDegrees = new Vector3(Mathf.Min(24f, _dead * 26f), 0, 0);
        _body.Position = new Vector3(0, -_dead * _dead * 1.6f * Size, 0);
        _core.LightEnergy = MathF.Max(0, _core.LightEnergy - delta * 5f);
        if (_dead > 2.6f) Visible = false;
    }

    private static Node3D At(Node3D n, Vector3 p) { n.Position = p; return n; }
}
