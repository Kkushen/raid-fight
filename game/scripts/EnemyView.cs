using System;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>Anything hostile on screen. Each boss model is one subclass; the fight scene only knows this.</summary>
public abstract partial class EnemyView(Enemy unit, float size) : Node3D
{
    public Enemy Unit { get; } = unit;
    public float Size { get; } = size;
    protected float Now { get; private set; }
    protected float Clock { get; private set; }

    /// <summary>Where spells strike, and how high the name plate floats.</summary>
    public abstract Vector3 Chest { get; }
    public abstract float Height { get; }

    public static EnemyView For(Enemy e)
    {
        string model = e.ModelId;
        return model switch
        {
            "golem" or "ember_golem" or "cinderling" => new GolemView(e, e.IsBoss ? 1.15f : 0.36f),
            _ => new RiggedEnemyView(e, BossLooks.Of(model, e.IsBoss)),
        };
    }

    public abstract void Swing();
    public abstract void Hit(float amount);
    protected abstract void Animate(float delta);
    protected abstract void Dying(float delta, float since);

    private float _dead;

    public void Tick(double delta, float simTime)
    {
        float dt = (float)delta;
        Now = simTime;
        Clock += dt;
        Position = Position.Lerp(RaiderView.Stage(Unit.Pos), 1f - MathF.Exp(-10f * dt));
        if (!Unit.Alive)
        {
            if (_dead == 0f) Died();
            _dead += dt;
            Dying(dt, _dead);
            return;
        }
        Rotation = new Vector3(0, Mathf.LerpAngle(Rotation.Y, MathF.Atan2(Unit.Facing.X, Unit.Facing.Y), 1f - MathF.Exp(-6f * dt)), 0);
        Animate(dt);
    }

    protected virtual void Died() { }

    protected float CastProgress => Unit.Casting is null ? 0f : Mathf.Clamp((Now - Unit.CastStartedAt) / MathF.Max(0.1f, Unit.CastEndsAt - Unit.CastStartedAt), 0f, 1f);
}
