using System;
using System.Collections.Generic;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

public enum Dressing { Pillars, Spires, Graves, Isles }

/// <summary>Everything that makes one place look different from another.</summary>
public sealed record ArenaTheme(string Id, Dressing Dressing, School Flame)
{
    public Color SkyTop { get; init; } = new("#0d1030");
    public Color Horizon { get; init; } = new("#5a2a2c");
    public Color Ambient { get; init; } = new("#7f86c0");
    public Color Sun { get; init; } = new("#ffd9b0");
    public Color Rim { get; init; } = new("#7c8cff");
    public Color FogTint { get; init; } = new("#c9a3a0");
    public Color FogGlow { get; init; } = new("#4a1a10");
    public Color TileDark { get; init; } = new(0.085f, 0.078f, 0.1f);
    public Color TileLight { get; init; } = new(0.155f, 0.135f, 0.14f);
    public Color Inlay { get; init; } = new(0.3f, 0.18f, 0.07f);
    public Color Heat { get; init; } = new(1f, 0.28f, 0.04f);
    public Color Stone { get; init; } = new("#7d6e78");
    public Color Cliff { get; init; } = new("#3b3140");
    public Color Trim { get; init; } = new("#a5733a");
    public Color Deep { get; init; } = new(0.035f, 0.012f, 0.014f);
    public Color Vein { get; init; } = new(0.45f, 0.05f, 0.008f);
    public Color VeinHot { get; init; } = new(1.3f, 0.42f, 0.05f);
    public Color UnderLight { get; init; } = new("#ff5a1c");

    public static readonly ArenaTheme Ember = new("ember", Dressing.Pillars, School.Fire);
    public static readonly ArenaTheme Frost = new("frost", Dressing.Spires, School.Frost)
    {
        SkyTop = new("#0a1838"), Horizon = new("#5f8fb8"), Ambient = new("#8fb0e0"), Sun = new("#e6f0ff"), Rim = new("#59b0ff"), FogTint = new("#bcd6ee"), FogGlow = new("#1c3a5c"),
        TileDark = new(0.07f, 0.11f, 0.165f), TileLight = new(0.15f, 0.215f, 0.29f), Inlay = new(0.32f, 0.5f, 0.62f), Heat = new(0.25f, 0.65f, 1f), Stone = new("#7f9dbb"), Cliff = new("#3a5878"), Trim = new("#c9dbe6"),
        Deep = new(0.02f, 0.05f, 0.09f), Vein = new(0.06f, 0.2f, 0.34f), VeinHot = new(0.35f, 0.65f, 0.85f), UnderLight = new("#4aa8ff"),
    };
    public static readonly ArenaTheme Grave = new("grave", Dressing.Graves, School.Nature)
    {
        SkyTop = new("#0c1414"), Horizon = new("#3a4a34"), Ambient = new("#86a08c"), Sun = new("#dfe8b8"), Rim = new("#5fd08a"), FogTint = new("#a9bf9c"), FogGlow = new("#1e3014"),
        TileDark = new(0.075f, 0.085f, 0.07f), TileLight = new(0.145f, 0.15f, 0.12f), Inlay = new(0.2f, 0.24f, 0.09f), Heat = new(0.35f, 1f, 0.15f), Stone = new("#7c7f6c"), Cliff = new("#343a30"), Trim = new("#6f6a3c"),
        Deep = new(0.012f, 0.03f, 0.012f), Vein = new(0.06f, 0.22f, 0.03f), VeinHot = new(0.35f, 0.9f, 0.15f), UnderLight = new("#7dff4a"),
    };
    public static readonly ArenaTheme Storm = new("storm", Dressing.Isles, School.Storm)
    {
        SkyTop = new("#0b0820"), Horizon = new("#40306e"), Ambient = new("#8d84c8"), Sun = new("#d6ccff"), Rim = new("#ff70c8"), FogTint = new("#a89cd6"), FogGlow = new("#241850"),
        TileDark = new(0.075f, 0.068f, 0.125f), TileLight = new(0.145f, 0.13f, 0.215f), Inlay = new(0.36f, 0.28f, 0.62f), Heat = new(0.55f, 0.35f, 1f), Stone = new("#6f6796"), Cliff = new("#332c55"), Trim = new("#b9a060"),
        Deep = new(0.012f, 0.008f, 0.035f), Vein = new(0.13f, 0.06f, 0.34f), VeinHot = new(0.55f, 0.4f, 1.2f), UnderLight = new("#8a5cff"),
    };

    public static ArenaTheme Of(string id) => id switch
    {
        _ when id.Contains("frost") || id.Contains("ice") || id.Contains("glac") => Frost,
        _ when id.Contains("bone") || id.Contains("grave") || id.Contains("crypt") => Grave,
        _ when id.Contains("storm") || id.Contains("void") || id.Contains("spire") => Storm,
        _ => Ember,
    };
}

/// <summary>A round platform over an abyss, dressed by its theme. Still scenery is fused into a few draw calls.</summary>
public partial class Arena(ArenaTheme theme, float radius) : Node3D
{
    private readonly Random _rng = new(4);
    private readonly List<OmniLight3D> _flames = new();
    private readonly Node3D _still = new();
    private readonly float _edge = radius + 1.4f; // the walkable circle plus a border
    private float _time;

    public override void _Ready()
    {
        Atmosphere();
        Ground();
        Dress();
        AddChild(Forge.Merge(_still));
        Drift();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        for (int i = 0; i < _flames.Count; i++)
            _flames[i].LightEnergy = 3.2f + MathF.Sin(_time * 9f + i * 2.1f) * 0.35f + MathF.Sin(_time * 23f + i) * 0.25f;
    }

    private float R(float a, float b) => Mathf.Lerp(a, b, (float)_rng.NextDouble());
    private Vector3 Ring(float a, float r, float y = 0) => new(MathF.Sin(a) * r, y, MathF.Cos(a) * r);

    private void Atmosphere()
    {
        var sky = new ProceduralSkyMaterial { SkyTopColor = theme.SkyTop, SkyHorizonColor = theme.Horizon.Darkened(0.5f), GroundHorizonColor = theme.Horizon.Darkened(0.5f), GroundBottomColor = theme.Horizon.Darkened(0.8f), SkyCurve = 0.12f, SunAngleMax = 0f };
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky },
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = theme.Ambient, AmbientLightEnergy = 0.5f,
                TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapExposure = 0.95f, TonemapWhite = 6f,
                GlowEnabled = true, GlowIntensity = 0.5f, GlowStrength = 1.0f, GlowBloom = 0.04f, GlowHdrThreshold = 1.1f,
                SsaoEnabled = true, SsaoRadius = 1.2f, SsaoIntensity = 2.2f,
                VolumetricFogEnabled = true, VolumetricFogDensity = 0.0035f, VolumetricFogAlbedo = theme.FogTint, VolumetricFogEmission = theme.FogGlow, VolumetricFogEmissionEnergy = 0.14f, VolumetricFogLength = 90f,
                AdjustmentEnabled = true, AdjustmentSaturation = 1.12f, AdjustmentContrast = 1.05f,
            },
        });
        AddChild(new DirectionalLight3D
        {
            LightColor = theme.Sun, LightEnergy = 1.7f, ShadowEnabled = true, DirectionalShadowMaxDistance = 60f, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits,
            RotationDegrees = new Vector3(-48, 38, 0), LightVolumetricFogEnergy = 1.6f,
        });
        AddChild(new DirectionalLight3D { LightColor = theme.Rim, LightEnergy = 0.45f, RotationDegrees = new Vector3(-25, -150, 0) });
    }

    private void Ground()
    {
        ShaderMaterial floor = Forge.Shaded("floor");
        floor.SetShaderParameter("dark", theme.TileDark);
        floor.SetShaderParameter("pale", theme.TileLight);
        floor.SetShaderParameter("inlay", theme.Inlay);
        floor.SetShaderParameter("heat", theme.Heat);
        floor.SetShaderParameter("edge", _edge);
        AddChild(Forge.Part(new CylinderMesh { TopRadius = _edge, BottomRadius = _edge, Height = 0.02f, RadialSegments = 96, Rings = 1 }, floor, new Vector3(0, -0.01f, 0)));

        ShaderMaterial cliff = Forge.Paint(theme.Cliff, 0.7f, 0.5f, 0.9f, crack: theme.Dressing == Dressing.Pillars ? 0.8f : 0.35f, crackColor: theme.Heat);
        Vector2[] rim = [new(_edge * 0.58f, -16f), new(_edge * 0.73f, -9f), new(_edge * 0.85f, -4f), new(_edge + 0.1f, -1.6f), new(_edge + 0.5f, -0.9f), new(_edge + 0.4f, -0.02f), new(_edge - 0.2f, -0.02f)];
        AddChild(Forge.Part(Forge.Lathe(rim, 56, jitter: 0.7f, seed: 2), cliff));

        ShaderMaterial curb = Forge.Paint(theme.Stone.Darkened(0.12f), 0.6f, 1.5f, 0.85f);
        int stones = (int)(_edge * 2.15f);
        for (int i = 0; i < stones; i++)
        {
            if (_rng.NextDouble() < 0.2) continue;
            float a = MathF.Tau * i / stones;
            _still.AddChild(Forge.Part(Forge.Rock(100 + i, 0.72f, 22), curb, Ring(a, _edge - 0.1f, 0.1f), new Vector3(R(-4, 4), Mathf.RadToDeg(a), R(-4, 4)), new Vector3(1.55f, R(0.45f, 0.8f), 0.85f)));
        }

        ShaderMaterial abyss = Forge.Shaded("lava");
        abyss.SetShaderParameter("deep", theme.Deep);
        abyss.SetShaderParameter("vein", theme.Vein);
        abyss.SetShaderParameter("hot", new Vector3(theme.VeinHot.R, theme.VeinHot.G, theme.VeinHot.B));
        AddChild(Forge.Part(new PlaneMesh { Size = new Vector2(400, 400) }, abyss, new Vector3(0, -13f, 0)));
        for (int i = 0; i < 5; i++)
            AddChild(new OmniLight3D { Position = Ring(MathF.Tau * i / 5f, _edge + 5.5f, -5f), LightColor = theme.UnderLight, LightEnergy = 6f, OmniRange = 26f });
    }

    private void Dress()
    {
        ShaderMaterial stone = Forge.Paint(theme.Stone, 0.65f, 0.8f, 0.85f, groundFade: 0.6f);
        ShaderMaterial trim = Forge.Paint(theme.Trim, 0.6f, 2f, 0.4f, metal: 0.7f);
        for (int i = 0; i < 12; i++)
        {
            float a = MathF.Tau * (i + 0.5f) / 12f;
            if (MathF.Cos(a) > 0.75f) continue; // keep the camera side open
            switch (theme.Dressing)
            {
                case Dressing.Pillars: Pillar(i, a, stone, trim); break;
                case Dressing.Spires: Spires(i, a); break;
                case Dressing.Graves: Grave(i, a, stone, trim); break;
                case Dressing.Isles: Isle(i, a, stone, trim); break;
            }
            if (i % 2 == 0) Brazier(Ring(a, _edge - 1.6f));
        }
        if (theme.Dressing == Dressing.Pillars)
            for (int i = 4; i < 7; i++)
            {
                float a = MathF.Tau * (i + 1f) / 12f, w = (_edge + 2.8f) * 0.545f;
                var beam = new Node3D { Position = Ring(a, _edge + 2.2f, 14.7f), RotationDegrees = new Vector3(0, Mathf.RadToDeg(a), 0) };
                beam.AddChild(Forge.Part(new BoxMesh { Size = new Vector3(w, 1.5f, 2.2f) }, stone));
                beam.AddChild(Forge.Part(new BoxMesh { Size = new Vector3(w + 0.3f, 0.55f, 2.9f) }, stone, new Vector3(0, 1f, 0)));
                beam.AddChild(Forge.Part(new BoxMesh { Size = new Vector3(w + 0.02f, 0.3f, 2.3f) }, trim, new Vector3(0, -0.35f, 0)));
                _still.AddChild(beam);
            }

        ShaderMaterial crag = Forge.Paint(theme.Cliff.Darkened(0.1f), 0.7f, 0.15f, 0.95f, crack: 0.3f, crackColor: theme.Heat);
        for (int i = 0; i < 26; i++)
        {
            float a = R(0.5f, MathF.Tau - 0.5f), d = R(_edge + 28, 105), s = R(7, 19);
            _still.AddChild(Forge.Part(Forge.Rock(700 + i, 0.55f, 14), crag, Ring(a, d, -14f), new Vector3(R(-12, 12), R(0, 360), R(-12, 12)), new Vector3(s, s * R(1.6f, 3.2f), s)));
        }
        for (int i = 0; i < 26; i++)
        {
            float s = R(0.12f, 0.5f);
            _still.AddChild(Forge.Part(Forge.Rock(900 + i, 0.6f, 12), stone, Ring(R(0, MathF.Tau), R(_edge - 1.9f, _edge - 0.3f), s * 0.3f), new Vector3(R(0, 360), R(0, 360), 0), Vector3.One * s));
        }
    }

    private void Pillar(int i, float a, Material stone, Material trim)
    {
        float h = MathF.Cos(a) < -0.5f ? 15f : R(5f, 13f);
        bool broken = h < 14.9f;
        var pillar = new Node3D { Position = Ring(a, _edge + 2.8f, -1.5f), RotationDegrees = new Vector3(broken ? R(-3, 3) : 0, Mathf.RadToDeg(a), broken ? R(-3, 3) : 0) };
        Vector2[] shaft = [new(2.3f, -6f), new(2.3f, 0.6f), new(1.9f, 0.8f), new(1.9f, 1.4f), new(1.45f, 1.9f), new(1.3f, h * 0.5f), new(1.25f, h - 1.2f),
            broken ? new(0.9f, h - 0.4f) : new(1.6f, h - 0.7f), broken ? new(0.0f, h) : new(2f, h - 0.2f), broken ? new(0.0f, h) : new(2f, h + 0.6f), new(0, h + (broken ? 0 : 0.6f))];
        pillar.AddChild(Forge.Part(Forge.Lathe(shaft, 8, jitter: 0.12f, seed: i), stone));
        pillar.AddChild(Forge.Part(Forge.Lathe([new(1.3f, 0), new(1.52f, 0.08f), new(1.52f, 0.42f), new(1.3f, 0.5f)], 8), trim, new Vector3(0, 3.4f, 0)));
        _still.AddChild(pillar);
    }

    private ShaderMaterial? _ice, _iceGlow;

    private void Spires(int i, float a)
    {
        _ice ??= Forge.Paint(new Color("#9ccbee"), 0.5f, 0.6f, 0.18f, rim: 0.9f);
        _iceGlow ??= Forge.Glow(new Color("#4aa8e8"), 0.7f);
        bool back = MathF.Cos(a) < -0.3f;
        for (int k = 0; k < 6; k++)
        {
            float len = (back ? 13f : 6.5f) * R(0.35f, 1f) * (k == 0 ? 1.15f : 0.75f), w = len * R(0.075f, 0.11f) + 0.25f;
            _still.AddChild(Forge.Part(Forge.Lathe([new(w * 0.8f, -4f), new(w, len * 0.25f), new(w * 0.72f, len * 0.72f), new(0, len)], 6, seed: i * 9 + k, jitter: 0.12f), k % 3 == 2 ? _iceGlow : _ice,
                Ring(a + R(-0.16f, 0.16f), _edge + R(1.2f, 4.2f), -0.6f), new Vector3(R(-16, 16), R(0, 360), R(-16, 16))));
        }
    }

    private void Grave(int i, float a, Material stone, Material trim)
    {
        // the ribs of something enormous curl over the arena
        ShaderMaterial bone = _ice ??= Forge.Paint(new Color("#cfc6a0"), 0.55f, 0.9f, 0.75f, groundFade: 0.7f);
        bool back = MathF.Cos(a) < 0.1f;
        float h = back ? R(11f, 14f) : R(4f, 7f);
        Vector3 inward = -Ring(a, 1f), root = Ring(a, _edge + 2.4f, -5f);
        var side = new Vector3(inward.Z, 0, -inward.X);
        Vector3 before = root;
        for (int k = 1; k <= 9; k++)
        {
            float t = k / 9f;
            Vector3 p = root + Vector3.Up * (h + 5f) * MathF.Sin(t * 1.45f) + inward * (-2.2f * MathF.Sin(t * 3.1f) + h * 0.42f * t * t * t) + side * MathF.Sin(t * 2f) * 0.4f;
            Vector3 dir = (p - before).Normalized();
            float r0 = 0.75f * (1.08f - (k - 1) / 9f), r1 = 0.75f * (1.08f - t);
            var basis = new Basis(dir.Cross(side).Normalized(), dir, side);
            MeshInstance3D part = Forge.Part(Forge.Lathe([new(r0, 0), new(r1 * 1.03f, (p - before).Length() * 1.05f)], 8, seed: k, jitter: 0.05f), bone);
            part.Transform = new Transform3D(basis.Orthonormalized(), before);
            _still.AddChild(part);
            before = p;
        }
        for (int k = 0; k < 2; k++)
        {
            float b = a + R(-0.2f, 0.2f);
            var tomb = new Node3D { Position = Ring(b, _edge - R(0.4f, 1.1f)), RotationDegrees = new Vector3(R(-10, 10), Mathf.RadToDeg(b) + R(-14, 14), R(-9, 9)) };
            float s = R(0.8f, 1.3f);
            tomb.AddChild(Forge.Part(Forge.Ridge([new(-0.5f, -0.3f), new(0.5f, -0.3f), new(0.5f, 1.1f), new(0.32f, 1.5f), new(0, 1.65f), new(-0.32f, 1.5f), new(-0.5f, 1.1f)], 0.2f, new Vector2(0, 0.7f), 0.88f), stone, scale: Vector3.One * s));
            tomb.AddChild(Forge.Part(new BoxMesh { Size = new Vector3(0.12f, 0.7f, 0.46f) * s }, trim, new Vector3(0, 0.95f * s, 0)));
            tomb.AddChild(Forge.Part(new BoxMesh { Size = new Vector3(0.45f, 0.12f, 0.46f) * s }, trim, new Vector3(0, 1.05f * s, 0)));
            _still.AddChild(tomb);
        }
    }

    private void Isle(int i, float a, Material stone, Material trim)
    {
        // shattered obelisks hanging in the air around the platform
        _iceGlow ??= Forge.Glow(new Color("#8a5cff"), 1.6f);
        float y = R(-3f, 4f), h = MathF.Cos(a) < -0.3f ? R(9f, 13f) : R(4f, 7f), d = _edge + R(3f, 6f);
        var isle = new Node3D { Position = Ring(a, d, y), RotationDegrees = new Vector3(R(-7, 7), Mathf.RadToDeg(a), R(-7, 7)) };
        isle.AddChild(Forge.Part(Forge.Lathe([new(0, -5f), new(1.2f, -3f), new(2.6f, -0.6f), new(2.9f, 0), new(0, 0.05f)], 9, seed: i, jitter: 0.6f), stone));
        isle.AddChild(Forge.Part(Forge.Lathe([new(1.25f, 0), new(1.25f, 0.5f), new(0.95f, 0.7f), new(0.7f, h * 0.8f), new(0, h)], 4), stone));
        isle.AddChild(Forge.Part(Forge.Lathe([new(0.99f, 0), new(0.99f, 0.25f)], 4), trim, new Vector3(0, h * 0.3f, 0)));
        isle.AddChild(Forge.Part(Forge.Rock(50 + i, 0.55f, 10), _iceGlow, new Vector3(0, h + 1.1f, 0), scale: new Vector3(0.35f, 0.8f, 0.35f)));
        isle.AddChild(Forge.Part(new BoxMesh { Size = new Vector3(0.1f, h * 0.35f, 0.1f) }, _iceGlow, new Vector3(0, h * 0.5f, -0.62f)));
        _still.AddChild(isle);
    }

    private ShaderMaterial? _iron, _gold;

    private void Brazier(Vector3 at)
    {
        _iron ??= Forge.Paint(new Color("#3d3640"), 0.5f, 3f, 0.5f, metal: 0.6f);
        _gold ??= Forge.Paint(theme.Trim.Lightened(0.1f), 0.5f, 3f, 0.35f, metal: 0.7f);
        _still.AddChild(Forge.Part(Forge.Lathe([new(0.6f, 0), new(0.55f, 0.15f), new(0.22f, 0.3f), new(0.16f, 0.9f), new(0.26f, 1.2f), new(0.75f, 1.55f), new(0.85f, 1.85f), new(0.7f, 1.85f), new(0.5f, 1.65f), new(0, 1.6f)], 10), _iron, at));
        _still.AddChild(Forge.Part(Forge.Lathe([new(0.8f, 1.72f), new(0.92f, 1.76f), new(0.92f, 1.88f), new(0.8f, 1.92f)], 10), _gold, at));
        AddChild(SpellFx.Fire(0.55f, 1.7f, 46, at + new Vector3(0, 1.8f, 0), 1f, theme.Flame));
        var light = new OmniLight3D { Position = at + new Vector3(0, 2.6f, 0), LightColor = SpellFx.Tint(theme.Flame).Lerp(Colors.White, 0.25f), LightEnergy = 3f, OmniRange = 10f, OmniAttenuation = 1.3f };
        AddChild(light);
        _flames.Add(light);
    }

    /// <summary>Embers rise, snow falls.</summary>
    private void Drift()
    {
        bool snow = theme.Dressing == Dressing.Spires;
        AddChild(new GpuParticles3D
        {
            Amount = 420, Lifetime = 9, Preprocess = 9, Position = new Vector3(0, snow ? 14f : -6f, 0),
            ProcessMaterial = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(_edge + 14, 1, _edge + 14),
                Direction = snow ? Vector3.Down : Vector3.Up, Spread = 25f, InitialVelocityMin = 0.8f, InitialVelocityMax = 2.4f, Gravity = new Vector3(0.25f, snow ? -0.1f : 0.12f, 0),
                TurbulenceEnabled = true, TurbulenceNoiseStrength = 1.2f, TurbulenceNoiseScale = 3f, ScaleMin = 0.4f, ScaleMax = 1.3f,
            },
            VisibilityAabb = new Aabb(new Vector3(-60, -30, -60), new Vector3(120, 80, 120)),
            DrawPass1 = new QuadMesh { Size = Vector2.One * (snow ? 0.075f : 0.055f), Material = SpellFx.Sprite(snow ? new Color(0.8f, 0.9f, 1f) * 1.2f : SpellFx.Tint(theme.Flame) * 4f) },
        });
    }
}
