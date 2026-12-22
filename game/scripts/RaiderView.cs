using System;
using System.Collections.Generic;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>One raider on screen. One skinned mesh, one skeleton, one animation player.</summary>
public partial class RaiderView : Node3D
{
    public Raider Unit { get; }
    public Color ClassColor { get; }
    public Vector3 Chest => GlobalPosition + new Vector3(0, 1.35f, 0);
    public Vector3 WeaponTip => _skeleton.GlobalTransform * (_skeleton.GetBoneGlobalPose((int)_tipBone) * _tip);

    private static readonly Dictionary<OutfitSpec, (ArrayMesh Mesh, Bone TipBone, Vector3 Tip, int Triangles)> Meshes = new();
    private static ShaderMaterial? _material;
    private static int _castLights;

    private readonly Looks.ClassLook _look;
    private AnimationPlayer _anim = null!;
    private Skeleton3D _skeleton = null!;
    private MeshInstance3D _mesh = null!;
    private MeshInstance3D _ring = null!;
    private OmniLight3D? _castLight;
    private Bone _tipBone;
    private Vector3 _tip;
    private string _playing = "";
    private double _busyUntil, _clock;
    private float _wind = 0.15f, _flash, _ash;
    private readonly int? _grade;
    private bool _second;
    private MeshInstance3D? _dome;
    private double _domeUntil;

    public static Color ColorOf(string cls) => Looks.Of(cls).Bar;
    public static ShaderMaterial Material => _material ??= Forge.Shaded("character");

    /// <param name="grade">Forces how ornate the armour is; otherwise it follows from their gear.</param>
    public RaiderView(Raider unit, int? grade = null)
    {
        _grade = grade;
        Unit = unit;
        _look = Looks.Of(unit.Def.Class);
        ClassColor = _look.Bar;
    }

    public override void _Ready()
    {
        OutfitSpec outfit = Looks.For(Unit.Def.Class, Unit.Def.Name, _grade ?? Looks.Grade(Unit.Def.Power));
        if (!Meshes.TryGetValue(outfit, out var built)) Meshes[outfit] = built = Outfitter.Build(outfit, Material);
        (_tipBone, _tip) = (built.TipBone, built.Tip);
        _skeleton = Rig.NewSkeleton();
        AddChild(_skeleton);
        _mesh = new MeshInstance3D { Mesh = built.Mesh, Skin = Rig.Skin, ExtraCullMargin = 1f };
        _skeleton.AddChild(_mesh);
        _mesh.Skeleton = new NodePath("..");
        _anim = new AnimationPlayer();
        AddChild(_anim);
        _anim.AddAnimationLibrary("", Rig.Library(_look.Outfit.Stance));

        _ring = Forge.Part(new TorusMesh { InnerRadius = 0.72f, OuterRadius = 0.8f, Rings = 40, RingSegments = 6 }, Forge.Glow(ClassColor, 1.6f), new Vector3(0, 0.03f, 0), scale: new Vector3(1, 0.25f, 1));
        _ring.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _ring.Visible = false;
        AddChild(_ring);
        Position = Stage(Unit.Pos);
        Play("Idle", 0);
        _anim.Seek(GD.Randf() * 2.3f, true); // nobody breathes in unison
    }

    public static Vector3 Stage(System.Numerics.Vector2 p) => new(p.X, 0, p.Y);

    /// <summary>A spell from this raider's own kit, by id.</summary>
    public SpellDef? Spell(string? id)
    {
        foreach (SpellDef s in Unit.Kit) if (s.Id == id) return s;
        return null;
    }

    public override void _ExitTree() { if (_castLight is not null) _castLights--; }

    public bool Selected { set => _ring.Visible = value; }

    private void Play(string name, float blend = 0.15f, float speed = 1f, bool restart = false)
    {
        if (_playing == name && !restart) return;
        _playing = name;
        if (restart) _anim.Stop(true);
        _anim.Play(name, blend, speed);
    }

    private void Once(string clip, float speed)
    {
        Play(clip, 0.07f, speed, restart: true);
        _busyUntil = _clock + _anim.GetAnimation(clip).Length / speed * 0.95f;
    }

    public void Swing()
    {
        _second = !_second && _anim.HasAnimation("Attack2");
        Once(_second ? "Attack2" : "Attack1", 1.1f);
    }

    public bool SecondSwing => _second;
    public bool JustSwung { get; private set; }

    /// <summary>Swings unless a swing is already under way, so fast attackers do not stutter.</summary>
    public bool TrySwing()
    {
        if (_playing.StartsWith("Attack", StringComparison.Ordinal) && _clock < _busyUntil - 0.12) return JustSwung = false;
        Swing();
        return JustSwung = true;
    }

    /// <summary>The follow-through of an instant spell.</summary>
    public void Gesture()
    {
        if (_clock >= _busyUntil && !Unit.Moving) Release();
    }

    /// <summary>A shimmering dome while a personal defensive lasts.</summary>
    public void Ward(float seconds)
    {
        if (_look.Outfit.Shield) Block();
        if (_dome is null)
        {
            ShaderMaterial m = Forge.Shaded("ward");
            m.SetShaderParameter("color", ClassColor);
            _dome = Forge.Part(new SphereMesh { Radius = 1.3f, Height = 2.6f }, m, new Vector3(0, 1.05f, 0));
            _dome.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            AddChild(_dome);
        }
        _domeUntil = _clock + seconds;
    }

    public void Release() => Once("Release", 1f);
    public void Block() => Once("Block", 0.6f);
    public void Hurt() => _flash = 1f;
    public void Fall() => Play("Death", 0.1f, 1.1f);
    public void Cheer() => Play("Victory", 0.3f);

    public void Tick(double delta, bool over)
    {
        float dt = (float)delta;
        _clock += delta;
        if (_dome is not null) _dome.Visible = Unit.Alive && _clock < _domeUntil;
        Position = Position.Lerp(Stage(Unit.Pos), 1f - MathF.Exp(-14f * dt));
        _flash = MathF.Max(0f, _flash - dt * 5f);
        _wind = Mathf.Lerp(_wind, Unit.Moving && Unit.Alive ? 1f : 0.12f, 1f - MathF.Exp(-6f * dt));
        _mesh.SetInstanceShaderParameter("flash", _flash);
        _mesh.SetInstanceShaderParameter("wind", _wind);
        if (!Unit.Alive)
        {
            _ash = MathF.Min(1f, _ash + dt * 0.7f);
            _mesh.SetInstanceShaderParameter("ash", _ash);
            if (_castLight is not null) _castLight.Visible = false;
            return;
        }
        Rotation = new Vector3(0, Mathf.LerpAngle(Rotation.Y, MathF.Atan2(Unit.Facing.X, Unit.Facing.Y), 1f - MathF.Exp(-11f * dt)), 0);
        bool casting = Unit.Casting is { CastTime: > 0 };
        CastGlow(casting, dt);
        if (over) return;
        if (Unit.Moving) { _busyUntil = 0; Play("Run", 0.12f, 1.35f); }
        else if (_clock < _busyUntil) { }
        else if (casting) Play("Cast", 0.18f, 1f);
        else Play("Idle", 0.2f);
    }

    private void CastGlow(bool casting, float dt)
    {
        if (_castLight is null)
        {
            if (!casting || _castLights >= 10) return; // a big raid does not need forty lamps
            _castLights++;
            _castLight = new OmniLight3D { LightColor = _look.Outfit.Glow, LightEnergy = 0, OmniRange = 3.5f };
            AddChild(_castLight);
        }
        _castLight.LightEnergy = Mathf.Lerp(_castLight.LightEnergy, casting ? 2.6f + MathF.Sin((float)_clock * 14f) * 0.5f : 0f, dt * 8f);
        _castLight.Visible = _castLight.LightEnergy > 0.05f;
        if (_castLight.Visible) _castLight.GlobalPosition = WeaponTip;
    }
}
