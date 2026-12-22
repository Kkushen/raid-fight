using System;
using System.Collections.Generic;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>A danger area on the floor: it fills up until impact, may burn afterwards, may grow, turn or move.</summary>
public partial class ZoneView(Hazard hazard, float arena) : Node3D
{
    public Hazard Hazard { get; } = hazard;

    private static readonly Color Help = new(0.25f, 0.75f, 1f);
    private readonly List<GpuParticles3D> _fire = new();
    private ShaderMaterial _m = null!;
    private MeshInstance3D _mesh = null!;

    private bool Burns => Hazard.BurnPerSecond > 0f;

    public override void _Ready()
    {
        _m = Forge.Shaded("telegraph");
        _m.SetShaderParameter("shape", Hazard.Shape switch { HazardShape.Cone => 1, HazardShape.Ring => 2, HazardShape.Line => 3, _ => 0 });
        _m.SetShaderParameter("half_angle", Hazard.Shape == HazardShape.Cone ? Hazard.HalfAngle : 4f);
        _m.SetShaderParameter("color", Hazard.Soak ? Help : SpellFx.Tint(Hazard.School) * 1.1f);
        _m.SetShaderParameter("soak", Hazard.Soak ? 1f : 0f);
        _m.SetShaderParameter("gaps", Hazard.Gaps);
        _m.SetShaderParameter("gap_half", Hazard.HalfAngle);
        _m.SetShaderParameter("arena", arena);
        _mesh = Forge.Part(new PlaneMesh { Size = Vector2.One * 2f }, _m);
        _mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        AddChild(_mesh);
        Fit(Hazard.SpawnedAt);
    }

    private void Fit(float now)
    {
        float lift = 0.05f + Hazard.Id % 9 * 0.004f;
        Vector3 dir = RaiderView.Stage(Hazard.Direction);
        if (Hazard.Shape == HazardShape.Line)
        {
            Position = RaiderView.Stage(Hazard.Center) + dir * Hazard.Radius * 0.5f + new Vector3(0, lift, 0);
            _mesh.Scale = new Vector3(Hazard.HalfWidth, 1, Hazard.Radius * 0.5f);
        }
        else
        {
            Position = RaiderView.Stage(Hazard.Center) + new Vector3(0, lift, 0);
            float r = MathF.Max(0.1f, Hazard.Radius);
            _mesh.Scale = new Vector3(r, 1, r);
            _m.SetShaderParameter("inner", Hazard.Shape == HazardShape.Ring ? Hazard.InnerRadius / r : 0f);
        }
        _mesh.Rotation = new Vector3(0, MathF.Atan2(Hazard.Direction.X, Hazard.Direction.Y), 0);
    }

    /// <summary>Returns true once it is completely gone.</summary>
    public bool Follow(float now)
    {
        Fit(now);
        bool live = now >= Hazard.ImpactAt;
        _m.SetShaderParameter("fill", Mathf.Clamp((now - Hazard.SpawnedAt) / MathF.Max(0.05f, Hazard.ImpactAt - Hazard.SpawnedAt), 0, 1));
        _m.SetShaderParameter("burning", live && Burns ? 1f : 0f);
        _m.SetShaderParameter("fade", Mathf.Clamp((Hazard.ExpiresAt + 0.25f - now) * 3f, 0, 1));
        if (live && Burns && _fire.Count == 0 && Hazard.Shape is HazardShape.Circle or HazardShape.Line)
        {
            bool line = Hazard.Shape == HazardShape.Line;
            int n = line ? 8 : 7;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f, r = Hazard.Radius * 0.85f * MathF.Sqrt((i + 0.5f) / n);
                GpuParticles3D f = SpellFx.Fire(0.42f, 1.5f, 9, line ? new Vector3(0, 0.15f, 0) : new Vector3(MathF.Sin(a) * r, 0.15f, MathF.Cos(a) * r), 0.45f, Hazard.School);
                AddChild(f);
                _fire.Add(f);
            }
        }
        if (Hazard.Shape == HazardShape.Line)
            for (int i = 0; i < _fire.Count; i++) _fire[i].Position = RaiderView.Stage(Hazard.Direction) * Hazard.Radius * ((i + 0.7f) / _fire.Count - 0.5f) + new Vector3(0, 0.15f, 0);
        if (now > Hazard.ExpiresAt) foreach (GpuParticles3D f in _fire) f.Emitting = false;
        return now > Hazard.ExpiresAt + (_fire.Count > 0 ? 1f : 0.3f);
    }

    public void Blast()
    {
        Node stage = GetParent();
        Vector3 at = RaiderView.Stage(Hazard.Center);
        switch (Hazard.Shape)
        {
            case HazardShape.Circle:
                SpellFx.Impact(stage, Hazard.School, at + new Vector3(0, 0.4f, 0), 2.2f);
                SpellFx.Nova(stage, Hazard.School, at, Hazard.Radius * 1.2f, 0.45f);
                break;
            case HazardShape.Cone: Upheaval(stage, at); break;
            case HazardShape.Line:
                for (int i = 1; i <= 4; i++) SpellFx.Impact(stage, Hazard.School, at + RaiderView.Stage(Hazard.Direction) * Hazard.Radius * i / 4.5f + new Vector3(0, 0.5f, 0), 1.2f);
                break;
        }
    }

    /// <summary>Slabs of floor thrown up along a cone, which then sink back.</summary>
    private void Upheaval(Node stage, Vector3 at)
    {
        float facing = MathF.Atan2(Hazard.Direction.X, Hazard.Direction.Y);
        ShaderMaterial rock = Forge.Paint(new Color("#5a464e"), 0.6f, 2.5f, 0.9f, crack: 1f, crackColor: SpellFx.Tint(Hazard.School));
        for (int ring = 1; ring <= 4; ring++)
        {
            int r = ring;
            GetTree().CreateTimer((ring - 1) * 0.06f, false).Timeout += () =>
            {
                if (!IsInstanceValid(stage) || !stage.IsInsideTree()) return;
                int n = 1 + r * 2;
                for (int i = 0; i < n; i++)
                {
                    float a = facing + ((i + 0.5f) / n - 0.5f) * 2f * Hazard.HalfAngle, d = Hazard.Radius * r / 4.3f;
                    Vector3 p = at + new Vector3(MathF.Sin(a) * d, 0, MathF.Cos(a) * d);
                    if (i % 2 == 0) SpellFx.Impact(stage, Hazard.School, p + new Vector3(0, 0.4f, 0), 1f);
                    MeshInstance3D spike = Forge.Part(Forge.Rock(40 + i, 0.6f, 12), rock, p + new Vector3(0, -1.3f, 0), new Vector3(24, Mathf.RadToDeg(a), i * 17), new Vector3(0.45f, 1.05f, 0.4f));
                    stage.AddChild(spike);
                    Tween t = spike.CreateTween();
                    t.TweenProperty(spike, "position:y", 0.25f, 0.09f);
                    t.TweenInterval(0.7f);
                    t.TweenProperty(spike, "position:y", -1.6f, 0.6f);
                    t.TweenCallback(Callable.From(spike.QueueFree));
                }
            };
        }
    }
}
