using System.Numerics;

namespace RaidFight.Sim;

/// <summary>
/// Circle: Radius around Center.
/// Cone: Radius long, HalfAngle either side of Direction.
/// Ring: between InnerRadius and Radius, may expand; Gaps openings of HalfAngle, the first along Direction.
/// Line: from Center along Direction for Radius, HalfWidth either side; may rotate by TurnRate.
/// </summary>
public enum HazardShape { Circle, Cone, Ring, Line }

/// <summary>
/// An area that matters. It telegraphs until <see cref="ImpactAt"/>, then may linger, expand or rotate.
/// A <see cref="Soak"/> area is the opposite of danger: it needs people inside.
/// </summary>
public sealed class Hazard
{
    private readonly float _turnRate;
    private const float ComesBack = 1.4f;  // so much faster than it went
    private const float LookAhead = 1.15f; // seconds of warning a moving hazard gives those in its path

    public required int Id { get; init; }
    public required string SpellId { get; init; }
    public required string Name { get; init; }
    public required School School { get; init; }
    public required HazardShape Shape { get; init; }
    public required Vector2 Center { get; set; }
    public required float Radius { get; set; }
    public float InnerRadius { get; set; }
    public Vector2 Direction { get; set; } = new(0, 1);
    public float HalfAngle { get; init; }
    public float HalfWidth { get; init; }
    public int Gaps { get; init; }
    public float GrowSpeed { get; init; }   // metres per second outward, after impact
    public float TurnRate { get => HasTurned ? -_turnRate * ComesBack : _turnRate; init => _turnRate = value; } // radians per second, after impact
    public string? FollowId { get; init; }  // stays centred on this unit

    public required float SpawnedAt { get; init; }
    public required float ImpactAt { get; init; }
    public required float ExpiresAt { get; set; }
    public required float ImpactDamage { get; init; } // for a soak this is shared between everybody inside
    public float BurnPerSecond { get; init; }
    public bool Impacted { get; set; }

    public bool Soak { get; init; }
    public int SoakNeeded { get; init; }
    public int SoakersInside { get; internal set; }
    public float SoakMissDamage { get; init; } // hits everybody when too few came

    /// <summary>The dead angle behind a rock: a soak that shares nothing. Those outside take the full blow.</summary>
    public bool Cover { get; init; }
    /// <summary>Something heavy that stays where it fell, and is harmless from then on.</summary>
    public bool Rock { get; init; }

    /// <summary>A turning beam that hits each time it passes somebody. Unasked, some misjudge which way it turns.</summary>
    public bool Dazzles { get; init; }

    public bool Expanding => GrowSpeed > 0f;
    public bool Rotating => TurnRate != 0f;
    /// <summary>A personal mark: only the carrier can take it away from the others.</summary>
    public bool Spread => FollowId is not null && !Soak && !Rotating;

    internal AuraDef? Leaves { get; init; }          // on everybody it hits, except whoever carries it
    internal AuraDef? Shelters { get; init; }        // on the boss, while he stands in it
    internal AuraDef? Feeds { get; init; }           // on the boss, while he stands in it, and it stays with him
    internal Zone? Sprouts { get; init; }
    internal EnemyDef? Rises { get; init; }
    internal string Opens { get; init; } = "";
    internal int Among { get; init; } = 1;           // how many of its kind came at once
    internal Raider? SoulOf { get; init; }           // floats to the boss unless somebody else catches it
    internal Unit? Aims { get; init; }               // points at this one until just before it goes off
    internal Unit? Follow { get; init; }
    internal float TurnsBackAt { get; init; } = float.MaxValue;
    internal bool HasTurned { get; set; }
    internal float Pace { get; set; } = 1f;          // of its turning, while it slows down to go back
    internal float[] NoticedAt { get; init; } = [];  // per raider: when they react to it
    internal ulong Struck { get; set; }              // raiders an expanding ring has already hit

    /// <summary>Is this point inside the area right now?</summary>
    public bool Contains(Vector2 p, float margin = 0f)
    {
        Vector2 d = p - Center;
        float distSq = d.LengthSquared(), outer = Radius + margin;
        if (distSq > outer * outer) return false;
        switch (Shape)
        {
            case HazardShape.Circle:
                return true;
            case HazardShape.Line:
                return Vector2.Dot(d, Direction) >= -margin && MathF.Abs(Cross(Direction, d)) <= HalfWidth + margin;
            case HazardShape.Ring:
                float inner = MathF.Max(0f, InnerRadius - margin);
                return distSq >= inner * inner && !InGap(d, MathF.Sqrt(distSq), margin);
            default:
                float dist = MathF.Sqrt(distSq);
                if (dist < 0.01f) return true;
                float angle = MathF.Acos(Math.Clamp(Vector2.Dot(d / dist, Direction), -1f, 1f));
                return angle <= HalfAngle + margin / MathF.Max(dist, 1f);
        }
    }

    /// <summary>Is this point in danger now or very soon? Moving hazards threaten what lies in their path.</summary>
    public bool Threatens(Vector2 p, float margin = 0f)
    {
        if (Soak) return false;
        if (Expanding)
        {
            Vector2 d = p - Center;
            float dist = d.Length();
            return dist > InnerRadius - margin && !InGap(d, dist, margin);
        }
        if (Rotating)
        {
            if (Contains(p, margin)) return true;
            return AngleAhead(p) < MathF.Abs(TurnRate) * LookAhead;
        }
        return Contains(p, margin);
    }

    /// <summary>When this point starts to hurt, given that it is threatened.</summary>
    public float ArrivesAt(Vector2 p, float now)
    {
        if (Expanding) return MathF.Max(now, ImpactAt) + MathF.Max(0f, Vector2.Distance(p, Center) - Radius) / GrowSpeed;
        if (Rotating && !Contains(p)) return MathF.Max(now, ImpactAt) + AngleAhead(p) / MathF.Abs(TurnRate);
        return ImpactAt;
    }

    /// <summary>Would walking from one point to the other mean crossing this beam?</summary>
    internal bool Separates(Vector2 from, Vector2 to) =>
        Rotating && AngleAhead(from) < MathF.PI != AngleAhead(to) < MathF.PI && AngleAhead(from) < MathF.PI;

    /// <summary>Rough distance somebody at this point must run to be clear of it.</summary>
    internal float WayOut(Vector2 p)
    {
        Vector2 d = p - Center;
        return Shape switch
        {
            HazardShape.Circle => Radius + 0.6f - d.Length(),
            HazardShape.Line => HalfWidth + 0.6f - MathF.Abs(Cross(Direction, d)),
            HazardShape.Ring when !Expanding => d.Length() - InnerRadius + 0.6f,
            HazardShape.Ring => 5f,
            _ => 4f,
        };
    }

    internal void Advance(float dt)
    {
        if (Follow is not null) Center = Follow.Pos;
        if (!Impacted) return;
        if (Expanding)
        {
            Radius += GrowSpeed * dt;
            InnerRadius += GrowSpeed * dt;
        }
        if (Rotating) Direction = Vector2.Normalize(Geometry.Rotate(Direction, TurnRate * Pace * dt));
    }

    private bool InGap(Vector2 d, float dist, float margin)
    {
        if (Gaps == 0) return false;
        float step = MathF.Tau / Gaps;
        float angle = MathF.Atan2(Cross(Direction, d), Vector2.Dot(Direction, d));
        float off = MathF.Abs(angle - step * MathF.Round(angle / step));
        return off <= HalfAngle - margin / MathF.Max(dist, 1f);
    }

    /// <summary>How far the beam still has to turn to reach this point, 0 to a full turn.</summary>
    internal float AngleAhead(Vector2 p)
    {
        Vector2 d = p - Center;
        float angle = MathF.Atan2(Cross(Direction, d), Vector2.Dot(Direction, d)) * MathF.Sign(TurnRate);
        return angle < 0f ? angle + MathF.Tau : angle;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
}

public static class Geometry
{
    public static Vector2 Rotate(Vector2 v, float angle)
    {
        (float sin, float cos) = MathF.SinCos(angle);
        return new(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    public static Vector2 DirectionOr(Vector2 v, Vector2 fallback) =>
        v.LengthSquared() < 0.0001f ? fallback : Vector2.Normalize(v);

    /// <summary>The n-th spot of an even spiral, for packing people around a point.</summary>
    public static Vector2 Spiral(int n, float spacing) =>
        n == 0 ? Vector2.Zero : Rotate(new Vector2(0, spacing * MathF.Sqrt(n)), n * 2.39996f);
}
