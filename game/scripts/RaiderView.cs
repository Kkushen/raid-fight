using System;
using System.Collections.Generic;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>One raider on screen: a free CC0 animated body wearing armor and a weapon built in <see cref="Forge"/>.</summary>
public partial class RaiderView : Node3D
{
    public Raider Unit { get; }
    public Color ClassColor { get; }
    public Vector3 Chest => GlobalPosition + new Vector3(0, 1.15f, 0);
    public Vector3 WeaponTip => _tip?.GlobalPosition ?? Chest;

    private readonly string _bodyFile;
    private AnimationPlayer _anim = null!;
    private Node3D _model = null!;
    private Skeleton3D _skeleton = null!;
    private Node3D? _tip;
    private MeshInstance3D _ring = null!;
    private OmniLight3D _castLight = null!;
    private string _playing = "";
    private double _busyUntil;
    private double _clock;
    private bool _altSwing;

    private static readonly Dictionary<string, (string Body, string Color)> Looks = new()
    {
        ["warden"] = ("Knight", "#4aa3ff"), ["lightbringer"] = ("KnightGold", "#ffe08a"), ["reaver"] = ("Vanquisher", "#e0452f"),
        ["pyromancer"] = ("Mystic", "#ff8a3c"), ["ranger"] = ("Ranger", "#7ddc5a"),
    };

    public static Color ColorOf(string cls) => new(Looks[cls].Color);

    public RaiderView(Raider unit)
    {
        Unit = unit;
        _bodyFile = Looks[unit.Def.Class].Body;
        ClassColor = ColorOf(unit.Def.Class);
    }

    public override void _Ready()
    {
        _model = GD.Load<PackedScene>($"res://art/characters/{_bodyFile}.fbx").Instantiate<Node3D>();
        AddChild(_model);
        _skeleton = (Skeleton3D)_model.FindChildren("*", "Skeleton3D", true, false)[0];
        _anim = (AnimationPlayer)_model.FindChildren("*", "AnimationPlayer", true, false)[0];
        foreach (string loop in new[] { "Idle", "Run", "Walk", "Victory" }) _anim.GetAnimation(Clip(loop)).LoopMode = Animation.LoopModeEnum.Linear;
        FitHeight(1.95f);
        PaintBody();
        Gear.Dress(this, Unit.Def.Class);

        _ring = Forge.Part(new TorusMesh { InnerRadius = 0.62f, OuterRadius = 0.7f, Rings = 40, RingSegments = 6 }, Forge.Glow(ClassColor, 1.8f), new Vector3(0, 0.03f, 0), scale: new Vector3(1, 0.25f, 1));
        _ring.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _ring.Visible = false;
        AddChild(_ring);
        _castLight = new OmniLight3D { LightColor = SpellColor(Unit.Def.Class), LightEnergy = 0, OmniRange = 4f, Position = new Vector3(0, 1.5f, 0.6f) };
        AddChild(_castLight);
        Position = Stage(Unit.Pos);
        Play("Idle", 0);
    }

    public static Vector3 Stage(System.Numerics.Vector2 p) => new(p.X, 0, p.Y);

    public static Color SpellColor(string cls) => cls switch
    {
        "pyromancer" => new Color(1f, 0.38f, 0.07f), "ranger" => new Color(0.55f, 1f, 0.35f),
        "lightbringer" => new Color(1f, 0.82f, 0.38f), "warden" => new Color(0.35f, 0.65f, 1f), _ => new Color(1f, 0.22f, 0.14f),
    };

    public bool Selected { set => _ring.Visible = value; }

    /// <summary>Anchors gear to a bone. Offsets are in metres, in the character's own space (facing +Z), measured from the bone at rest.</summary>
    public Node3D Socket(string bone)
    {
        int id = _skeleton.FindBone(bone);
        var attach = new BoneAttachment3D { BoneName = bone };
        _skeleton.AddChild(attach);
        var socket = new Node3D();
        attach.AddChild(socket);
        Transform3D boneWorld = GlobalTransform.AffineInverse() * _skeleton.GlobalTransform * _skeleton.GetBoneGlobalRest(id);
        socket.Transform = new Transform3D(boneWorld.Basis.Inverse(), Vector3.Zero);
        return socket;
    }

    public void SetTip(Node3D tip) => _tip = tip;

    private void FitHeight(float metres)
    {
        float top = 0f;
        foreach (string bone in new[] { "Head_end", "Head" })
        {
            int id = _skeleton.FindBone(bone);
            if (id >= 0) top = MathF.Max(top, (GlobalTransform.AffineInverse() * _skeleton.GlobalTransform * _skeleton.GetBoneGlobalRest(id)).Origin.Y);
        }
        _model.Scale *= metres / top;
    }

    private void PaintBody()
    {
        foreach (Node node in _model.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mesh = (MeshInstance3D)node;
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                string part = mesh.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "";
                (Color c, float metal, float rough) = Gear.BodyPaint(Unit.Def.Class, part);
                ShaderMaterial m = Forge.Paint(c, 0.35f, 60f, rough, metal, rim: 0.45f);
                mesh.SetSurfaceOverrideMaterial(i, m);
            }
        }
    }

    private static string Clip(string name) => "CharacterArmature|" + name;

    private void Play(string name, float blend = 0.15f, float speed = 1f, bool restart = false)
    {
        if (_playing == name && !restart) return;
        _playing = name;
        if (restart) _anim.Stop(true);
        _anim.Play(Clip(name), blend, speed);
    }

    public void Swing()
    {
        _altSwing = !_altSwing;
        string clip = _altSwing || Unit.Role == Role.Tank ? "SwordSlash" : "Punch";
        Play(clip, 0.08f, 1.5f, restart: true);
        _busyUntil = _clock + _anim.GetAnimation(Clip(clip)).Length / 1.5f * 0.85f;
    }

    public void Release() { Play("Shoot_OneHanded", 0.05f, 1.6f, restart: true); _busyUntil = _clock + 0.35; }
    public void Fall() { Play("Death", 0.1f, 1.1f); _castLight.LightEnergy = 0; }
    public void Cheer() => Play("Victory", 0.3f);

    public void Tick(double delta, bool over)
    {
        _clock += delta;
        Vector3 target = Stage(Unit.Pos);
        Position = Position.Lerp(target, 1f - MathF.Exp(-14f * (float)delta));
        if (!Unit.Alive) return;

        var facing = new Vector3(Unit.Facing.X, 0, Unit.Facing.Y);
        float want = MathF.Atan2(facing.X, facing.Z);
        Rotation = new Vector3(0, Mathf.LerpAngle(Rotation.Y, want, 1f - MathF.Exp(-11f * (float)delta)), 0);

        bool casting = Unit.Casting is { CastTime: > 0 };
        _castLight.LightEnergy = Mathf.Lerp(_castLight.LightEnergy, casting ? 3.2f + MathF.Sin((float)_clock * 14f) * 0.6f : 0f, (float)delta * 8f);
        if (over) return;
        if (Unit.Moving) { _busyUntil = 0; Play("Run", 0.12f, 1.25f); }
        else if (_clock < _busyUntil) { }
        else if (casting) Play("Shoot_OneHanded", 0.2f, 0.45f);
        else Play("Idle", 0.2f);
    }
}
