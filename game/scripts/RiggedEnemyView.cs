using System;
using System.Collections.Generic;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>How a boss that shares the raiders' skeleton looks: an outfit, a size and a school of magic.</summary>
public sealed record BossLook(OutfitSpec Outfit, float Size, School School, bool Floats = false, int Shards = 0);

public static class BossLooks
{
    private static readonly OutfitSpec Queen = new()
    {
        Plate = new("#8fc4e8"), Trim = new("#d8f0ff"), Cloth = new("#24407e"), Glow = new("#7fe0ff"), Skin = new("#9cc3e0"), Hair = new("#eaf6ff"), Metal = 0.7f,
        Robe = true, Helm = HelmKind.Crown, Shoulders = ShoulderKind.Crystal, Main = WeaponKind.Staff, Stance = Stance.Staff, Bulk = 0.9f, ShoulderSize = 1.1f, Ears = true, Wings = WingKind.Ice,
    };
    private static readonly OutfitSpec Colossus = new()
    {
        Plate = new("#4a4f45"), Trim = new("#8a7a4a"), Cloth = new("#33402c"), Glow = new("#8dff4a"), Skin = new("#d6cda8"), Leather = new("#4b3b2a"), Metal = 0.8f, Skeletal = true,
        Helm = HelmKind.Horned, Shoulders = ShoulderKind.Spiked, Main = WeaponKind.Greataxe, Stance = Stance.TwoHand, Bulk = 1.2f, ShoulderSize = 1.35f,
    };
    private static readonly OutfitSpec Storm = new()
    {
        Plate = new("#3a3566"), Trim = new("#b9a4ff"), Cloth = new("#1d1838"), Glow = new("#a080ff"), Skin = new("#4c4480"), Hair = new("#c9b8ff"), Metal = 0.8f, Robe = true,
        Helm = HelmKind.Hood, Shoulders = ShoulderKind.Crystal, Main = WeaponKind.None, Stance = Stance.Unarmed, Bulk = 1.05f, ShoulderSize = 1.4f, Wings = WingKind.Storm,
    };

    public static BossLook Of(string model, bool boss) => model switch
    {
        _ when model.Contains("frost") || model.Contains("ice") || model.Contains("ysolde") || model.Contains("witch") => boss
            ? new(Queen, 3.1f, School.Frost) : new(Queen with { Wings = WingKind.None, Main = WeaponKind.Sword, Robe = false, Helm = HelmKind.GreatHelm, Stance = Stance.TwoHand, Cape = false }, 1.15f, School.Frost),
        "skeleton_mage" => new(Colossus with { Cloth = new("#3c2358"), Shoulders = ShoulderKind.Mantle, Plate = new("#4a2f63"), Helm = HelmKind.None, Main = WeaponKind.Staff, Stance = Stance.Staff, Bulk = 1f, ShoulderSize = 0.9f }, 1.25f, School.Shadow),
        _ when model.Contains("bone") || model.Contains("grave") || model.Contains("skelet") || model.Contains("ghoul") || model.Contains("colossus") => boss
            ? new(Colossus, 3.3f, School.Shadow) : new(Colossus with { Shoulders = ShoulderKind.None, Helm = HelmKind.None, Main = WeaponKind.Axe, Stance = Stance.SwordShield, Cape = false, Tabard = false, Bulk = 1f }, 1.05f, School.Nature),
        _ => boss ? new(Storm, 3.2f, School.Storm, Floats: true, Shards: 7) : new(Storm with { Wings = WingKind.None, ShoulderSize = 1f }, 1.1f, School.Storm, Floats: true),
    };
}

/// <summary>A humanoid boss or add, built with the same outfitter and animation set as the raiders, only bigger and slower.</summary>
public partial class RiggedEnemyView(Enemy unit, BossLook look) : EnemyView(unit, look.Size)
{
    private static readonly Dictionary<OutfitSpec, ArrayMesh> Meshes = new();

    private AnimationPlayer _anim = null!;
    private Skeleton3D _skeleton = null!;
    private MeshInstance3D _mesh = null!;
    private OmniLight3D? _core;
    private readonly List<MeshInstance3D> _shards = new();
    private string _playing = "";
    private float _busyUntil, _flash, _ash, _spawn;
    private bool _second;

    public override Vector3 Chest => _skeleton.GlobalPosition + GlobalBasis.Z * 0.2f * Size + new Vector3(0, 1.35f * Size, 0);
    public override float Height => (look.Floats ? 2.6f : 2.3f) * Size;

    public override void _Ready()
    {
        Position = RaiderView.Stage(Unit.Pos);
        if (!Meshes.TryGetValue(look.Outfit, out ArrayMesh? mesh)) Meshes[look.Outfit] = mesh = Outfitter.Build(look.Outfit, RaiderView.Material).Mesh;
        _skeleton = Rig.NewSkeleton();
        _skeleton.Scale = Vector3.One * Size;
        AddChild(_skeleton);
        _mesh = new MeshInstance3D { Mesh = mesh, Skin = Rig.Skin, ExtraCullMargin = 3f };
        _skeleton.AddChild(_mesh);
        _mesh.Skeleton = new NodePath("..");
        _anim = new AnimationPlayer();
        AddChild(_anim);
        _anim.AddAnimationLibrary("", Rig.Library(look.Outfit.Stance));
        Play("Idle", 0, Unit.IsBoss ? 0.6f : 0.9f);
        if (!Unit.IsBoss) return;

        Color c = SpellFx.Tint(look.School);
        _core = new OmniLight3D { Position = new Vector3(0, 1.7f * Size, 1f * Size), LightColor = c, LightEnergy = 2.2f, OmniRange = 9f };
        AddChild(_core);
        AddChild(SpellFx.Aura(look.School, 0.7f * Size, 1.1f * Size, 46));
        for (int i = 0; i < look.Shards; i++)
        {
            MeshInstance3D shard = Forge.Part(Forge.Rock(60 + i, 0.55f, 11), Forge.Paint(new Color("#2c2850"), 0.6f, 3f, 0.6f, crack: 1f, crackColor: c), scale: new Vector3(0.28f, 0.62f, 0.28f) * (0.7f + 0.5f * (i % 3) / 2f));
            AddChild(shard);
            _shards.Add(shard);
        }
    }

    private void Play(string clip, float blend, float speed, bool restart = false)
    {
        if (_playing == clip && !restart) return;
        _playing = clip;
        if (restart) _anim.Stop(true);
        _anim.Play(clip, blend, speed);
    }

    public override void Swing()
    {
        if (Unit.Casting is not null) return;
        _second = !_second && _anim.HasAnimation("Attack2");
        string clip = _second ? "Attack2" : "Attack1";
        float speed = Unit.IsBoss ? 0.72f : 1f;
        Play(clip, 0.1f, speed, restart: true);
        _busyUntil = Clock + (float)_anim.GetAnimation(clip).Length / speed * 0.95f;
    }

    public override void Hit(float amount) => _flash = MathF.Max(_flash, Mathf.Clamp(amount / 900f, 0.05f, 0.3f));

    protected override void Animate(float delta)
    {
        _flash = MathF.Max(0f, _flash - delta * 2.5f);
        _spawn = MathF.Min(1f, _spawn + delta * 1.8f);
        _mesh.SetInstanceShaderParameter("flash", _flash);
        _mesh.SetInstanceShaderParameter("wind", Unit.Moving ? 0.8f : 0.25f);
        float lift = look.Floats ? 0.28f * Size + MathF.Sin(Clock * 1.3f) * 0.07f * Size : 0f;
        _skeleton.Position = new Vector3(0, lift - (Unit.IsBoss ? 0f : (1f - _spawn) * 2.2f), 0);
        for (int i = 0; i < _shards.Count; i++)
        {
            float a = Clock * 0.5f + MathF.Tau * i / _shards.Count, r = 0.95f * Size;
            _shards[i].Position = new Vector3(MathF.Sin(a) * r, (1.1f + 0.35f * MathF.Sin(Clock * 0.9f + i * 1.7f)) * Size, MathF.Cos(a) * r);
            _shards[i].Rotation = new Vector3(0.3f, a * 2f, 0.2f);
        }
        if (_core is not null) _core.LightEnergy = 2.2f + CastProgress * 4f;
        if (Unit.Casting is not null) { _busyUntil = 0; Play("Cast", 0.3f, 0.7f); }
        else if (_playing == "Cast") { Play("Release", 0.08f, 0.8f, restart: true); _busyUntil = Clock + 0.55f; }
        else if (Clock < _busyUntil) { }
        else if (Unit.Moving && !look.Floats) Play("Run", 0.2f, Unit.IsBoss ? 0.55f : 1f);
        else Play("Idle", 0.25f, Unit.IsBoss ? 0.6f : 0.9f);
    }

    protected override void Died()
    {
        SpellFx.Impact(GetParent(), look.School, Chest, Unit.IsBoss ? 4.5f : 1.5f);
        Play("Death", 0.15f, Unit.IsBoss ? 0.6f : 1f);
    }

    protected override void Dying(float delta, float since)
    {
        _ash = MathF.Min(1f, _ash + delta * 0.6f);
        _mesh.SetInstanceShaderParameter("ash", _ash);
        if (_core is not null) _core.LightEnergy = MathF.Max(0, _core.LightEnergy - delta * 4f);
        _skeleton.Position = new Vector3(0, MathF.Min(0, -(since - 3.5f) * 0.5f) , 0) + (look.Floats ? new Vector3(0, MathF.Max(0, 0.28f * Size - since * since * 2f), 0) : Vector3.Zero);
        foreach (MeshInstance3D s in _shards) s.Position += Vector3.Down * delta * (3f + since * 6f);
        if (since > (Unit.IsBoss ? 9f : 5f)) Visible = false;
    }
}
