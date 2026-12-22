using System;
using Godot;

namespace RaidFight;

/// <summary>The Ashen Reliquary: a ruined ring of stone above a lava lake.</summary>
public partial class Arena : Node3D
{
    private readonly Random _rng = new(4);
    private readonly System.Collections.Generic.List<OmniLight3D> _flames = new();
    private float _time;

    public override void _Ready()
    {
        Atmosphere();
        Ground();
        Ruins();
        Embers();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        for (int i = 0; i < _flames.Count; i++)
            _flames[i].LightEnergy = 3.2f + MathF.Sin(_time * 9f + i * 2.1f) * 0.35f + MathF.Sin(_time * 23f + i) * 0.25f;
    }

    private float R(float a, float b) => Mathf.Lerp(a, b, (float)_rng.NextDouble());

    private void Atmosphere()
    {
        var sky = new ProceduralSkyMaterial
        {
            SkyTopColor = new Color("#0d1030"), SkyHorizonColor = new Color("#5a2a2c"), GroundHorizonColor = new Color("#5a2a2c"),
            GroundBottomColor = new Color("#2a0d0a"), SkyCurve = 0.12f, SunAngleMax = 0f,
        };
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky },
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("#7f86c0"), AmbientLightEnergy = 0.5f,
                TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapExposure = 0.95f, TonemapWhite = 6f,
                GlowEnabled = true, GlowIntensity = 0.5f, GlowStrength = 1.0f, GlowBloom = 0.04f, GlowHdrThreshold = 1.1f,
                SsaoEnabled = true, SsaoRadius = 1.2f, SsaoIntensity = 2.2f, SsilEnabled = true, SsilIntensity = 0.8f,
                VolumetricFogEnabled = true, VolumetricFogDensity = 0.0035f, VolumetricFogAlbedo = new Color("#c9a3a0"),
                VolumetricFogEmission = new Color("#4a1a10"), VolumetricFogEmissionEnergy = 0.35f, VolumetricFogLength = 90f,
                AdjustmentEnabled = true, AdjustmentSaturation = 1.12f, AdjustmentContrast = 1.05f,
            },
        });
        var key = new DirectionalLight3D
        {
            LightColor = new Color("#ffd9b0"), LightEnergy = 1.7f, ShadowEnabled = true, DirectionalShadowMaxDistance = 70f,
            RotationDegrees = new Vector3(-48, 38, 0), LightAngularDistance = 1.2f, LightVolumetricFogEnergy = 1.6f,
        };
        AddChild(key);
        AddChild(new DirectionalLight3D { LightColor = new Color("#7c8cff"), LightEnergy = 0.45f, RotationDegrees = new Vector3(-25, -150, 0) });
    }

    private void Ground()
    {
        const float radius = 20.5f;
        var top = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = 0.02f, RadialSegments = 96, Rings = 1 };
        AddChild(Forge.Part(top, Forge.Shaded("floor"), new Vector3(0, -0.01f, 0)));

        ShaderMaterial cliff = Forge.Paint(new Color("#3b3140"), 0.7f, 0.5f, 0.9f, crack: 0.8f);
        Vector2[] rim = [new(12f, -16f), new(15f, -9f), new(17.5f, -4f), new(20.6f, -1.6f), new(21f, -0.9f), new(20.9f, -0.02f), new(20.3f, -0.02f)];
        AddChild(Forge.Part(Forge.Lathe(rim, 56, jitter: 0.7f, seed: 2), cliff));

        // worn curb stones, with gaps where the ring has crumbled away
        ShaderMaterial curb = Forge.Paint(new Color("#6d6066"), 0.6f, 1.5f, 0.85f);
        for (int i = 0; i < 44; i++)
        {
            if (_rng.NextDouble() < 0.2) continue;
            float a = MathF.Tau * i / 44f;
            AddChild(Forge.Part(Forge.Rock(100 + i, 0.72f, 22), curb, new Vector3(MathF.Sin(a) * 20.4f, 0.1f, MathF.Cos(a) * 20.4f),
                new Vector3(R(-4, 4), Mathf.RadToDeg(a), R(-4, 4)), new Vector3(1.55f, R(0.45f, 0.8f), 0.85f)));
        }

        var lava = new PlaneMesh { Size = new Vector2(400, 400) };
        AddChild(Forge.Part(lava, Forge.Shaded("lava"), new Vector3(0, -13f, 0)));
        for (int i = 0; i < 6; i++)
        {
            float a = MathF.Tau * i / 6f;
            AddChild(new OmniLight3D { Position = new Vector3(MathF.Sin(a) * 26f, -5f, MathF.Cos(a) * 26f), LightColor = new Color("#ff5a1c"), LightEnergy = 7f, OmniRange = 26f });
        }
    }

    private void Ruins()
    {
        ShaderMaterial stone = Forge.Paint(new Color("#7d6e78"), 0.65f, 0.8f, 0.85f, groundFade: 0.6f);
        ShaderMaterial trim = Forge.Paint(new Color("#a5733a"), 0.6f, 2f, 0.4f, metal: 0.7f);
        for (int i = 0; i < 12; i++)
        {
            float a = MathF.Tau * (i + 0.5f) / 12f;
            if (MathF.Cos(a) > 0.75f) continue; // keep the camera side open
            var pos = new Vector3(MathF.Sin(a) * 23.2f, -1.5f, MathF.Cos(a) * 23.2f);
            float h = MathF.Cos(a) < -0.5f ? 15f : R(5f, 13f);
            bool broken = h < 14.9f;
            var pillar = new Node3D { Position = pos, RotationDegrees = new Vector3(broken ? R(-3, 3) : 0, Mathf.RadToDeg(a), broken ? R(-3, 3) : 0) };
            Vector2[] shaft = [new(2.3f, -6f), new(2.3f, 0.6f), new(1.9f, 0.8f), new(1.9f, 1.4f), new(1.45f, 1.9f), new(1.3f, h * 0.5f), new(1.25f, h - 1.2f),
                broken ? new(0.9f, h - 0.4f) : new(1.6f, h - 0.7f), broken ? new(0.0f, h) : new(2f, h - 0.2f), broken ? new(0.0f, h) : new(2f, h + 0.6f), new(0, h + (broken ? 0 : 0.6f))];
            pillar.AddChild(Forge.Part(Forge.Lathe(shaft, 8, jitter: 0.12f, seed: i), stone));
            Vector2[] band = [new(1.3f, 0), new(1.52f, 0.08f), new(1.52f, 0.42f), new(1.3f, 0.5f)];
            pillar.AddChild(Forge.Part(Forge.Lathe(band, 8), trim, new Vector3(0, 3.4f, 0)));
            AddChild(pillar);
            if (i % 2 == 0) Brazier(new Vector3(MathF.Sin(a) * 18.9f, 0, MathF.Cos(a) * 18.9f));
        }

        // lintels joining the tall pillars behind the boss
        for (int i = 4; i < 7; i++)
        {
            float a = MathF.Tau * (i + 1f) / 12f;
            var beam = new Node3D { Position = new Vector3(MathF.Sin(a) * 22.6f, 14.7f, MathF.Cos(a) * 22.6f), RotationDegrees = new Vector3(0, Mathf.RadToDeg(a), 0) };
            beam.AddChild(Forge.Part(new BoxMesh { Size = new Vector3(12.6f, 1.5f, 2.2f) }, stone));
            beam.AddChild(Forge.Part(new BoxMesh { Size = new Vector3(12.9f, 0.55f, 2.9f) }, stone, new Vector3(0, 1f, 0)));
            beam.AddChild(Forge.Part(new BoxMesh { Size = new Vector3(12.62f, 0.3f, 2.3f) }, trim, new Vector3(0, -0.35f, 0)));
            AddChild(beam);
        }

        // far crags
        ShaderMaterial crag = Forge.Paint(new Color("#33283a"), 0.7f, 0.15f, 0.95f, crack: 0.35f);
        for (int i = 0; i < 26; i++)
        {
            float a = R(0.5f, MathF.Tau - 0.5f), d = R(48, 105), s = R(7, 19);
            AddChild(Forge.Part(Forge.Rock(700 + i, 0.55f, 14), crag, new Vector3(MathF.Sin(a) * d, -14f, MathF.Cos(a) * d),
                new Vector3(R(-12, 12), R(0, 360), R(-12, 12)), new Vector3(s, s * R(1.6f, 3.2f), s)));
        }
        for (int i = 0; i < 26; i++)
        {
            float a = R(0, MathF.Tau), d = R(18.6f, 20.2f), s = R(0.12f, 0.5f);
            AddChild(Forge.Part(Forge.Rock(900 + i, 0.6f, 12), stone, new Vector3(MathF.Sin(a) * d, s * 0.3f, MathF.Cos(a) * d), new Vector3(R(0, 360), R(0, 360), 0), Vector3.One * s));
        }
    }

    private void Brazier(Vector3 at)
    {
        ShaderMaterial iron = Forge.Paint(new Color("#3d3640"), 0.5f, 3f, 0.5f, metal: 0.6f);
        ShaderMaterial gold = Forge.Paint(new Color("#c08a3e"), 0.5f, 3f, 0.35f, metal: 0.7f);
        var root = new Node3D { Position = at };
        root.AddChild(Forge.Part(Forge.Lathe([new(0.6f, 0), new(0.55f, 0.15f), new(0.22f, 0.3f), new(0.16f, 0.9f), new(0.26f, 1.2f), new(0.75f, 1.55f), new(0.85f, 1.85f), new(0.7f, 1.85f), new(0.5f, 1.65f), new(0, 1.6f)], 10), iron));
        root.AddChild(Forge.Part(Forge.Lathe([new(0.8f, 1.72f), new(0.92f, 1.76f), new(0.92f, 1.88f), new(0.8f, 1.92f)], 10), gold));
        root.AddChild(SpellFx.Fire(0.55f, 1.7f, 46, new Vector3(0, 1.8f, 0)));
        var light = new OmniLight3D { Position = new Vector3(0, 2.6f, 0), LightColor = new Color("#ff9a48"), LightEnergy = 3f, OmniRange = 10f, OmniAttenuation = 1.3f };
        root.AddChild(light);
        _flames.Add(light);
        AddChild(root);
    }

    private void Embers()
    {
        var mat = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(34, 1, 34),
            Direction = Vector3.Up, Spread = 25f, InitialVelocityMin = 0.8f, InitialVelocityMax = 2.4f, Gravity = new Vector3(0.25f, 0.12f, 0),
            TurbulenceEnabled = true, TurbulenceNoiseStrength = 1.2f, TurbulenceNoiseScale = 3f, ScaleMin = 0.4f, ScaleMax = 1.3f,
        };
        AddChild(new GpuParticles3D
        {
            Amount = 420, Lifetime = 9, Preprocess = 9, ProcessMaterial = mat, Position = new Vector3(0, -6f, 0),
            VisibilityAabb = new Aabb(new Vector3(-50, -10, -50), new Vector3(100, 60, 100)),
            DrawPass1 = new QuadMesh { Size = new Vector2(0.055f, 0.055f), Material = SpellFx.Sprite(new Color(1f, 0.42f, 0.1f) * 4f) },
        });
    }
}
