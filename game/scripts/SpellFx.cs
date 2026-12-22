using System;
using Godot;

namespace RaidFight;

/// <summary>Particle and light recipes for every spell. All code-made, no external textures.</summary>
public static class SpellFx
{
    private static GradientTexture2D? _soft;

    private static GradientTexture2D Soft => _soft ??= new GradientTexture2D
    {
        Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
        Gradient = new Gradient { Offsets = [0f, 0.35f, 1f], Colors = [Colors.White, new Color(1, 1, 1, 0.45f), new Color(1, 1, 1, 0)] },
    };

    public static StandardMaterial3D Sprite(Color color, bool add = true) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = add ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix, VertexColorUseAsAlbedo = true,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, AlbedoColor = color, AlbedoTexture = Soft,
        DisableReceiveShadows = true, ProximityFadeEnabled = true, ProximityFadeDistance = 0.3f,
    };

    private static GradientTexture1D Ramp(params (float At, Color C)[] stops)
    {
        var offsets = new float[stops.Length];
        var colors = new Color[stops.Length];
        for (int i = 0; i < stops.Length; i++) (offsets[i], colors[i]) = stops[i];
        return new GradientTexture1D { Gradient = new Gradient { Offsets = offsets, Colors = colors }, UseHdr = true };
    }

    private static CurveTexture Curve(params (float X, float Y)[] pts)
    {
        var c = new Curve();
        foreach ((float x, float y) in pts) c.AddPoint(new Vector2(x, y));
        return new CurveTexture { Curve = c };
    }

    public static GpuParticles3D Fire(float radius, float height, int amount, Vector3 at, float heat = 1f)
    {
        var m = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = radius * 0.6f,
            Direction = Vector3.Up, Spread = 8f, InitialVelocityMin = height * 0.7f, InitialVelocityMax = height * 1.4f, Gravity = Vector3.Zero,
            ScaleMin = 0.7f, ScaleMax = 1.4f, ScaleCurve = Curve((0, 0.5f), (0.2f, 1f), (1, 0.05f)), AngleMin = 0, AngleMax = 360,
            ColorRamp = Ramp((0, new Color(1f, 0.75f, 0.3f, 0.0f)), (0.12f, new Color(1f, 0.6f, 0.18f, 0.8f)), (0.5f, new Color(1f, 0.25f, 0.04f, 0.55f)), (1, new Color(0.4f, 0.04f, 0.01f, 0))),
            TurbulenceEnabled = true, TurbulenceNoiseStrength = 0.6f, TurbulenceNoiseScale = 2f,
        };
        return new GpuParticles3D
        {
            Amount = amount, Lifetime = 0.8, ProcessMaterial = m, Position = at,
            DrawPass1 = new QuadMesh { Size = Vector2.One * radius * 1.5f, Material = Sprite(new Color(1f, 0.8f, 0.7f) * heat) },
        };
    }

    /// <summary>A glowing ball with a trail, used for bolts, arrows and heals.</summary>
    public static Node3D Bolt(Color color, float size)
    {
        var root = new Node3D();
        root.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = size * 0.42f, Height = size * 0.84f },
            MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = (color.Lerp(Colors.White, 0.35f)) * 1.8f },
        });
        var m = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = size * 0.25f, Spread = 180f,
            InitialVelocityMin = 0.1f, InitialVelocityMax = 0.8f, Gravity = Vector3.Zero, ScaleMin = 0.5f, ScaleMax = 1.2f,
            ScaleCurve = Curve((0, 1), (1, 0)), ColorRamp = Ramp((0, new Color(1, 1, 1, 0.8f)), (1, new Color(1, 1, 1, 0))),
        };
        root.AddChild(new GpuParticles3D
        {
            Amount = 90, Lifetime = 0.45, ProcessMaterial = m, LocalCoords = false,
            DrawPass1 = new QuadMesh { Size = Vector2.One * size * 1.7f, Material = Sprite(color * 0.55f) },
        });
        root.AddChild(new OmniLight3D { LightColor = color, LightEnergy = 2f, OmniRange = 5f });
        return root;
    }

    /// <summary>One-shot sparks plus a flash of light. Frees itself.</summary>
    public static Node3D Burst(Color color, float size, int sparks, float up = 0.3f, float life = 0.6f)
    {
        var root = new Node3D();
        var m = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = size * 0.15f, Direction = Vector3.Up,
            Spread = Mathf.Lerp(180f, 40f, up), InitialVelocityMin = size * 1.5f, InitialVelocityMax = size * 5f, Gravity = new Vector3(0, -7, 0),
            DampingMin = 2, DampingMax = 5, ScaleMin = 0.4f, ScaleMax = 1.2f, ScaleCurve = Curve((0, 1), (1, 0)),
        };
        root.AddChild(new GpuParticles3D
        {
            Amount = sparks, Lifetime = life, OneShot = true, Explosiveness = 0.95f, ProcessMaterial = m, Emitting = true,
            DrawPass1 = new QuadMesh { Size = Vector2.One * 0.13f * MathF.Sqrt(size), Material = Sprite(color.Lerp(Colors.White, 0.3f) * 3.5f) },
        });
        var puff = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = size * 0.2f, Spread = 180, InitialVelocityMin = size * 0.3f,
            InitialVelocityMax = size, Gravity = new Vector3(0, 0.6f, 0), ScaleCurve = Curve((0, 0.35f), (0.25f, 1), (1, 1.25f)), ColorRamp = Ramp((0, new Color(1, 1, 1, 0.65f)), (1, new Color(1, 1, 1, 0))),
        };
        root.AddChild(new GpuParticles3D
        {
            Amount = 12, Lifetime = life * 0.7, OneShot = true, Explosiveness = 1f, ProcessMaterial = puff, Emitting = true,
            DrawPass1 = new QuadMesh { Size = Vector2.One * size * 0.95f, Material = Sprite(color * 0.9f) },
        });
        var light = new OmniLight3D { LightColor = color, LightEnergy = 6f * size, OmniRange = 4f + size * 3f };
        root.AddChild(light);
        root.TreeEntered += () =>
        {
            root.CreateTween().TweenProperty(light, "light_energy", 0f, life * 0.6f);
            root.GetTree().CreateTimer(life + 0.4f, false).Timeout += () => { if (GodotObject.IsInstanceValid(root)) root.QueueFree(); };
        };
        return root;
    }

    /// <summary>Rising motes around a healed or shielded raider.</summary>
    public static Node3D Motes(Color color, float seconds, float radius = 0.6f)
    {
        var root = new Node3D();
        var m = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up, EmissionRingRadius = radius, EmissionRingInnerRadius = radius * 0.7f, EmissionRingHeight = 0.3f,
            Direction = Vector3.Up, Spread = 4, InitialVelocityMin = 1.2f, InitialVelocityMax = 2.6f, Gravity = Vector3.Zero, OrbitVelocityMin = 0.2f, OrbitVelocityMax = 0.35f,
            ScaleMin = 0.4f, ScaleMax = 1.1f, ScaleCurve = Curve((0, 0), (0.2f, 1), (1, 0)),
        };
        var p = new GpuParticles3D
        {
            Amount = 34, Lifetime = 0.9, ProcessMaterial = m,
            DrawPass1 = new QuadMesh { Size = new Vector2(0.11f, 0.11f), Material = Sprite(color * 3f) },
        };
        root.AddChild(p);
        root.TreeEntered += () =>
        {
            root.GetTree().CreateTimer(seconds, false).Timeout += () => { if (GodotObject.IsInstanceValid(p)) p.Emitting = false; };
            root.GetTree().CreateTimer(seconds + 1.0, false).Timeout += () => { if (GodotObject.IsInstanceValid(root)) root.QueueFree(); };
        };
        return root;
    }
}
