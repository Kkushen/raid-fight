using System;
using System.Collections.Generic;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>
/// Every spell effect in the game, made in code. Materials and meshes are cached per school and finished effects go back
/// into a pool, so forty raiders casting at once do not create garbage or compile new shaders mid-fight.
/// </summary>
public static partial class SpellFx
{
    private const int MaxLights = 20;
    private static int _lights;
    private static GradientTexture2D? _soft;
    private static readonly Dictionary<(int, int), Godot.Resource> Cache = new();
    private static readonly Dictionary<(string, School, int), Stack<Effect>> Pool = new();

    public static Color Tint(School s) => s switch
    {
        School.Fire => new Color(1f, 0.36f, 0.06f), School.Frost => new Color(0.35f, 0.75f, 1f), School.Holy => new Color(1f, 0.8f, 0.35f), School.Nature => new Color(0.45f, 1f, 0.3f),
        School.Shadow => new Color(0.62f, 0.25f, 1f), School.Storm => new Color(0.5f, 0.62f, 1f), School.Arcane => new Color(1f, 0.4f, 0.9f), _ => new Color(1f, 0.86f, 0.66f),
    };

    /// <summary>Forget pooled nodes when a scene is torn down.</summary>
    public static void Reset() { Pool.Clear(); _lights = 0; }

    // ---- building blocks ------------------------------------------------------------------------

    private static GradientTexture2D Soft => _soft ??= new GradientTexture2D
    {
        Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
        Gradient = new Gradient { Offsets = [0f, 0.35f, 1f], Colors = [Colors.White, new Color(1, 1, 1, 0.45f), new Color(1, 1, 1, 0)] },
    };

    public static StandardMaterial3D Sprite(Color color) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add, VertexColorUseAsAlbedo = true, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
        BillboardKeepScale = true, AlbedoColor = color, AlbedoTexture = Soft, DisableReceiveShadows = true,
    };

    private static T Cached<T>(int kind, School school, Func<T> make, int size = 0) where T : Godot.Resource
    {
        var key = (kind * 100 + size, (int)school);
        if (Cache.TryGetValue(key, out Godot.Resource? r)) return (T)r;
        T made = make();
        Cache[key] = made;
        return made;
    }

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

    // ---- pooled effects ---------------------------------------------------------------------------

    /// <summary>A short-lived effect that restarts its particles when reused and returns itself to the pool.</summary>
    private sealed partial class Effect : Node3D
    {
        public (string, School, int) Key;
        public float Life, Age, LightPeak;
        public bool LitUp;
        public OmniLight3D? Light;
        public Action<Effect, float>? Animate;
        public readonly List<GpuParticles3D> Particles = new();

        public void Begin()
        {
            Age = 0;
            Visible = true;
            SetProcess(true);
            foreach (GpuParticles3D p in Particles) p.Restart();
            LitUp = Light is not null && _lights < MaxLights;
            if (LitUp) _lights++;
            if (Light is not null) Light.Visible = LitUp;
        }

        public override void _Process(double delta)
        {
            Age += (float)delta;
            float t = MathF.Min(1f, Age / Life);
            if (LitUp) Light!.LightEnergy = LightPeak * MathF.Max(0f, 1f - t * 1.8f);
            Animate?.Invoke(this, t);
            if (Age >= Life) End();
        }

        public void End()
        {
            if (LitUp) { _lights--; LitUp = false; }
            Visible = false;
            SetProcess(false);
            foreach (GpuParticles3D p in Particles) p.Emitting = false;
            GetParent()?.RemoveChild(this);
            if (!Pool.TryGetValue(Key, out Stack<Effect>? free)) Pool[Key] = free = new Stack<Effect>();
            free.Push(this);
        }
    }

    private static Effect Take(string kind, School school, int size, Func<Effect> make)
    {
        var key = (kind, school, size);
        while (Pool.TryGetValue(key, out Stack<Effect>? free) && free.Count > 0)
        {
            Effect e = free.Pop();
            if (GodotObject.IsInstanceValid(e)) return e;
        }
        Effect fresh = make();
        fresh.Key = key;
        return fresh;
    }

    private static GpuParticles3D Shot(Effect into, int amount, float life, ParticleProcessMaterial how, Mesh look)
    {
        var p = new GpuParticles3D { Amount = amount, Lifetime = life, OneShot = true, Explosiveness = 0.95f, ProcessMaterial = how, DrawPass1 = look, Emitting = false };
        into.AddChild(p);
        into.Particles.Add(p);
        return p;
    }

    /// <summary>Sparks, a soft puff, a flash of light, and for big hits a ring racing along the ground.</summary>
    public static void Impact(Node parent, School school, Vector3 at, float size)
    {
        int step = size < 0.7f ? 0 : size < 1.4f ? 1 : size < 2.6f ? 2 : 3;
        float s = step switch { 0 => 0.5f, 1 => 1f, 2 => 2f, _ => 4f };
        Effect e = Take("impact", school, step, () =>
        {
            var fx = new Effect { Life = 0.55f + s * 0.2f, LightPeak = 2.5f + 3f * s };
            Color c = Tint(school);
            Shot(fx, 14 + (int)(26 * s), fx.Life * 0.9f, new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = s * 0.15f, Direction = Vector3.Up, Spread = school == School.Frost ? 180 : 110,
                InitialVelocityMin = s * 1.5f, InitialVelocityMax = 2f + s * 4f, Gravity = new Vector3(0, school is School.Holy or School.Shadow or School.Arcane ? 1.5f : -7f, 0),
                DampingMin = 2, DampingMax = 5, ScaleMin = 0.4f, ScaleMax = 1.2f, ScaleCurve = Curve((0, 1), (1, 0)),
            }, new QuadMesh { Size = Vector2.One * 0.13f * MathF.Sqrt(s), Material = Sprite(c.Lerp(Colors.White, 0.25f) * 3f) });
            Shot(fx, 8 + (int)(4 * s), fx.Life * 0.7f, new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = s * 0.2f, Spread = 180, InitialVelocityMin = s * 0.3f, InitialVelocityMax = s,
                Gravity = new Vector3(0, 0.6f, 0), ScaleCurve = Curve((0, 0.35f), (0.25f, 1), (1, 1.25f)), ColorRamp = Ramp((0, new Color(1, 1, 1, 0.55f)), (1, new Color(1, 1, 1, 0))),
            }, new QuadMesh { Size = Vector2.One * s * 0.85f, Material = Sprite(c * 0.55f) });
            if (step >= 1) { fx.Light = new OmniLight3D { LightColor = c, OmniRange = 3f + s * 3f }; fx.AddChild(fx.Light); }
            return fx;
        });
        Show(parent, e, at);
    }

    /// <summary>A ring that sweeps outwards over the floor: novas, slams, shouts.</summary>
    public static void Nova(Node parent, School school, Vector3 at, float radius, float seconds = 0.6f)
    {
        int size = Mathf.Clamp((int)MathF.Ceiling(radius / 3f), 1, 14);
        Effect e = Take("nova", school, size, () =>
        {
            var fx = new Effect { Life = seconds };
            ShaderMaterial m = Forge.Shaded("nova");
            m.SetShaderParameter("color", Tint(school));
            MeshInstance3D ring = Forge.Part(new PlaneMesh { Size = Vector2.One * size * 6f }, m, new Vector3(0, 0.08f, 0));
            ring.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            fx.AddChild(ring);
            fx.Animate = (_, t) => m.SetShaderParameter("t", t);
            return fx;
        });
        Show(parent, e, at);
    }

    /// <summary>A crescent of light following a melee swing.</summary>
    public static void Slash(Node parent, School school, Vector3 at, float yaw, float size, bool mirrored)
    {
        Effect e = Take("slash", school, mirrored ? 1 : 0, () =>
        {
            var fx = new Effect { Life = 0.24f };
            ShaderMaterial m = Forge.Shaded("slash");
            m.SetShaderParameter("color", Tint(school));
            m.SetShaderParameter("side", mirrored ? -1f : 1f);
            MeshInstance3D arc = Forge.Part(new PlaneMesh { Size = Vector2.One * 3f }, m, turn: new Vector3(18, 0, mirrored ? 28 : -28));
            arc.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            fx.AddChild(arc);
            fx.Animate = (_, t) => m.SetShaderParameter("t", t);
            return fx;
        });
        Show(parent, e, at);
        e.Rotation = new Vector3(0, yaw, 0);
        e.Scale = Vector3.One * size;
    }

    /// <summary>Rising motes around someone who was healed or blessed. Follows them.</summary>
    public static void Motes(Node3D on, School school)
    {
        Effect e = Take("motes", school, 0, () =>
        {
            var fx = new Effect { Life = 1.3f };
            GpuParticles3D p = Shot(fx, 24, 0.8f, new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up, EmissionRingRadius = 0.6f, EmissionRingInnerRadius = 0.4f, EmissionRingHeight = 0.3f,
                Direction = Vector3.Up, Spread = 4, InitialVelocityMin = 1.2f, InitialVelocityMax = 2.6f, Gravity = Vector3.Zero, OrbitVelocityMin = 0.2f, OrbitVelocityMax = 0.35f,
                ScaleMin = 0.4f, ScaleMax = 1.1f, ScaleCurve = Curve((0, 0), (0.2f, 1), (1, 0)),
            }, new QuadMesh { Size = new Vector2(0.11f, 0.11f), Material = Sprite(Tint(school) * 2.6f) });
            p.Explosiveness = 0.35f;
            p.LocalCoords = true;
            return fx;
        });
        Show(on, e, Vector3.Zero);
    }

    /// <summary>A crackling or steady beam between two points: lightning, drains, chain heals.</summary>
    public static void Beam(Node parent, School school, Vector3 from, Vector3 to, float width = 0.5f, float seconds = 0.3f)
    {
        Effect e = Take("beam", school, (int)(seconds * 10), () =>
        {
            var fx = new Effect { Life = seconds };
            ShaderMaterial m = Forge.Shaded("beam");
            m.SetShaderParameter("color", Tint(school));
            m.SetShaderParameter("jag", school == School.Storm ? 1f : 0.25f);
            foreach (float turn in new[] { 0f, 90f })
            {
                MeshInstance3D strip = Forge.Part(new PlaneMesh { Size = new Vector2(1f, 1f) }, m, turn: new Vector3(0, 0, turn));
                strip.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                fx.AddChild(strip);
            }
            fx.Animate = (_, t) => m.SetShaderParameter("fade", 1f - t * t);
            return fx;
        });
        Vector3 d = to - from;
        float len = d.Length();
        if (len < 0.05f) return;
        Show(parent, e, (from + to) * 0.5f);
        Vector3 z = d / len, x = (MathF.Abs(z.Y) > 0.95f ? Vector3.Right : Vector3.Up).Cross(z).Normalized();
        e.Basis = new Basis(x * width, z.Cross(x) * width, z * len);
    }

    private static void Show(Node parent, Effect e, Vector3 at)
    {
        e.Transform = new Transform3D(Basis.Identity, at);
        parent.AddChild(e);
        e.Begin();
    }

    // ---- projectiles -----------------------------------------------------------------------------

    /// <summary>Something flying from a caster to a (moving) target.</summary>
    public sealed partial class Bolt : Node3D
    {
        internal School School;
        internal int Size;
        internal Func<Vector3> To = null!;
        internal Vector3 From;
        internal float T, Duration, Arc;
        internal OmniLight3D Light = null!;
        internal GpuParticles3D Trail = null!;
        internal bool LitUp;

        public override void _Process(double delta)
        {
            T += (float)delta / Duration;
            Vector3 before = Position, to = To();
            float t = MathF.Min(1f, T);
            Position = From.Lerp(to, t) + new Vector3(0, MathF.Sin(t * MathF.PI) * Arc, 0);
            Vector3 dir = Position - before;
            if (dir.LengthSquared() > 1e-5f && MathF.Abs(dir.Normalized().Y) < 0.98f) LookAt(GlobalPosition + dir, Vector3.Up);
            if (t < 1f) return;
            Impact(GetParent(), School, to, Size switch { 0 => 0.5f, 1 => 1f, _ => 2f });
            if (LitUp) { _lights--; LitUp = false; }
            Trail.Emitting = false;
            GetParent().RemoveChild(this);
            Free.Push(this);
        }

        internal Stack<Bolt> Free = null!;
    }

    private static readonly Dictionary<(School, int), Stack<Bolt>> Bolts = new();

    public static void Shoot(Node parent, School school, int size, Vector3 from, Func<Vector3> to, float seconds)
    {
        if (!Bolts.TryGetValue((school, size), out Stack<Bolt>? free)) Bolts[(school, size)] = free = new Stack<Bolt>();
        Bolt? b = null;
        while (free.Count > 0 && b is null) { b = free.Pop(); if (!GodotObject.IsInstanceValid(b)) b = null; }
        b ??= Make(school, size);
        (b.Free, b.From, b.To, b.T, b.Duration, b.Arc) = (free, from, to, 0, MathF.Max(0.08f, seconds), school is School.Physical ? 0.35f : 0.9f);
        b.Position = from;
        parent.AddChild(b);
        b.LitUp = _lights < MaxLights;
        if (b.LitUp) _lights++;
        b.Light.Visible = b.LitUp;
        b.Trail.Restart();
        b.Trail.Emitting = true;
    }

    private static Bolt Make(School school, int size)
    {
        float s = size switch { 0 => 0.24f, 1 => 0.38f, _ => 0.6f };
        Color c = Tint(school);
        var b = new Bolt { School = school, Size = size };
        var core = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = c.Lerp(Colors.White, 0.35f) * 1.8f };
        switch (school)
        {
            case School.Physical or School.Nature when size < 2:
                b.AddChild(Forge.Part(Forge.Lathe([new(0.012f, -0.45f), new(0.012f, 0.35f), new(0.05f, 0.36f), new(0, 0.55f)], 5), core, turn: new Vector3(-90, 0, 0), scale: new Vector3(1.4f, 1.3f, 1.4f)));
                break;
            case School.Frost:
                b.AddChild(Forge.Part(Forge.Lathe([new(0, -0.9f), new(0.3f, -0.2f), new(0.34f, 0.15f), new(0, 1.3f)], 5), core, turn: new Vector3(-90, 0, 0), scale: Vector3.One * s * 0.9f));
                break;
            default:
                b.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = s * 0.4f, Height = s * 0.8f, RadialSegments = 12, Rings = 6 }, MaterialOverride = core });
                break;
        }
        foreach (Node n in b.GetChildren()) ((MeshInstance3D)n).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        b.Trail = new GpuParticles3D
        {
            Amount = school == School.Physical ? 16 : 44, Lifetime = 0.42, LocalCoords = false,
            ProcessMaterial = Cached(1, School.Fire, () => new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = s * 0.22f, Spread = 180f, InitialVelocityMin = 0.1f, InitialVelocityMax = 0.8f, Gravity = Vector3.Zero,
                ScaleMin = 0.5f, ScaleMax = 1.2f, ScaleCurve = Curve((0, 1), (1, 0)), ColorRamp = Ramp((0, new Color(1, 1, 1, 0.8f)), (1, new Color(1, 1, 1, 0))),
            }, size),
            DrawPass1 = new QuadMesh { Size = Vector2.One * s * (school == School.Physical ? 0.5f : 1.6f), Material = Sprite(c * 0.6f) },
        };
        b.AddChild(b.Trail);
        b.Light = new OmniLight3D { LightColor = c, LightEnergy = 1.8f, OmniRange = 4.5f };
        b.AddChild(b.Light);
        return b;
    }

    // ---- lasting things ----------------------------------------------------------------------------

    public static GpuParticles3D Fire(float radius, float height, int amount, Vector3 at, float heat = 1f, School school = School.Fire)
    {
        Color c = Tint(school), hot = c.Lerp(Colors.White, 0.35f);
        return new GpuParticles3D
        {
            Amount = amount, Lifetime = 0.8, Position = at,
            ProcessMaterial = Cached(2, school, () => new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = radius * 0.6f, Direction = Vector3.Up, Spread = 8f,
                InitialVelocityMin = height * 0.7f, InitialVelocityMax = height * 1.4f, Gravity = Vector3.Zero, ScaleMin = 0.7f, ScaleMax = 1.4f,
                ScaleCurve = Curve((0, 0.5f), (0.2f, 1f), (1, 0.05f)),
                ColorRamp = Ramp((0, new Color(hot, 0f)), (0.12f, new Color(hot, 0.8f)), (0.5f, new Color(c * 0.9f, 0.55f)), (1, new Color(c * 0.35f, 0))),
            }, (int)(radius * 20) % 50),
            DrawPass1 = new QuadMesh { Size = Vector2.One * radius * 1.5f, Material = Sprite(Colors.White * heat) },
        };
    }

    /// <summary>Motes that drift off a boss for as long as it lives.</summary>
    public static GpuParticles3D Aura(School school, float radius, float height, int amount) => new()
    {
        Amount = amount, Lifetime = 1.6, Position = new Vector3(0, height, 0), LocalCoords = false,
        ProcessMaterial = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = radius, Direction = school == School.Frost ? Vector3.Down : Vector3.Up, Spread = 30,
            InitialVelocityMin = 0.5f, InitialVelocityMax = 1.8f, Gravity = new Vector3(0, school == School.Frost ? -0.5f : 0.8f, 0), ScaleMin = 0.4f, ScaleMax = 1.2f, ScaleCurve = Curve((0, 0), (0.2f, 1), (1, 0)),
        },
        DrawPass1 = new QuadMesh { Size = Vector2.One * 0.09f, Material = Sprite(Tint(school) * 3f) },
    };
}
