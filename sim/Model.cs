using System.Numerics;

namespace RaidFight.Sim;

public enum Role { Tank, Healer, Melee, Ranged }

/// <summary>How a raider plays, 0..1 each. These drive decisions, never flat damage bonuses.</summary>
public sealed record Personality(
    float Awareness,   // how quickly they notice danger
    float Greed,       // how far they push a cast before moving
    float Composure,   // resists stress; low composure picks worse escapes
    float Discipline); // how fast they follow your orders

public sealed record RaiderDef(string Id, string Name, string Class, Role Role, float MaxHp, Personality Personality);

public sealed record SpellDef(
    string Id, string Name, float CastTime, float Cooldown, float Range, float Amount,
    bool IsHeal = false, bool Projectile = true);

public enum OrderKind { Move, Interrupt, Defensive, Focus }

public readonly record struct Order(string RaiderId, OrderKind Kind, Vector2 Point = default, string? TargetId = null);

public enum HazardShape { Circle, Cone }

/// <summary>A dangerous area. It telegraphs until <see cref="ImpactAt"/>, then may linger as fire.</summary>
public sealed class Hazard
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required HazardShape Shape { get; init; }
    public required Vector2 Center { get; init; }
    public required float Radius { get; init; }
    public Vector2 Direction { get; init; }
    public float HalfAngle { get; init; }
    public required float SpawnedAt { get; init; }
    public required float ImpactAt { get; init; }
    public required float ExpiresAt { get; init; }
    public required float ImpactDamage { get; init; }
    public float BurnPerSecond { get; init; }
    public bool Impacted { get; set; }

    public bool Contains(Vector2 p, float margin = 0f)
    {
        Vector2 d = p - Center;
        float dist = d.Length();
        if (dist > Radius + margin) return false;
        if (Shape == HazardShape.Circle || dist < 0.01f) return true;
        float angle = MathF.Acos(Math.Clamp(Vector2.Dot(d / dist, Direction), -1f, 1f));
        return angle <= HalfAngle + margin / MathF.Max(dist, 1f);
    }
}

public abstract class Unit
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required float MaxHp { get; init; }
    public float Hp { get; set; }
    public Vector2 Pos { get; set; }
    public Vector2 Facing { get; set; } = new(0, -1);
    public bool Moving { get; set; }
    public bool Alive => Hp > 0f;
    public float HpFraction => Hp / MaxHp;

    public SpellDef? Casting { get; set; }
    public float CastStartedAt { get; set; }
    public float CastEndsAt { get; set; }
    public string? CastTargetId { get; set; }
}

public sealed class Raider : Unit
{
    public required RaiderDef Def { get; init; }
    public Role Role => Def.Role;
    public float Stress { get; set; }
    public float DefensiveUntil { get; set; }
    public float DefensiveReadyAt { get; set; }
    public float InterruptReadyAt { get; set; }
    public float NextActionAt { get; set; }
    public string? FocusId { get; set; }
    public float DamageDone { get; set; }
    public float HealingDone { get; set; }
    public float AvoidableTaken { get; set; }

    internal Dictionary<string, float> ReadyAt { get; } = new();
    internal Dictionary<int, float> NoticesAt { get; } = new(); // hazard id -> when this raider reacts to it
    internal Vector2? Escape { get; set; }
    internal Vector2? OrderedSpot { get; set; }
    internal float NextStrafeAt { get; set; }
    internal Vector2 HomeOffset { get; set; }
    internal float NextCalloutAt { get; set; }
}

public sealed class Enemy : Unit
{
    public required bool IsBoss { get; init; }
    public required float Speed { get; init; }
    public required float MeleeDamage { get; init; }
    public float NextSwingAt { get; set; }
    public string? TargetId { get; set; }
}

public enum EventKind
{
    CastStart, CastDone, CastCancelled, Interrupted, Launch, Damage, Heal, Swing,
    HazardSpawn, HazardImpact, Death, Callout, OrderFollowed, Defensive, AddSpawn, Phase, Victory, Wipe
}

/// <summary>Something that happened. The presentation layer only ever reads these.</summary>
public readonly record struct FightEvent(
    float Time, EventKind Kind, string SourceId, string? TargetId = null, string? Text = null,
    float Amount = 0f, float Duration = 0f, int HazardId = -1);
