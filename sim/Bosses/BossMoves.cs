using System.Numerics;

namespace RaidFight.Sim;

// What the bosses for five can do beyond the usual pieces.

/// <summary>
/// While the cast runs, the space behind the last rock is safe. When it ends, everybody else is hit. Goes on OnStart.
/// </summary>
public sealed record Shade(string Id, string Name, School School, float Damage) : Piece
{
    public AuraDef? Leaves { get; init; }        // on everybody it hits
    internal override void Run(Fight fight, Enemy by) => fight.CastShade(this, by);
}

/// <summary>Drags everybody but the one who holds the boss into one heap, where they stay until told or until it ends.</summary>
public sealed record Vines(string Name, School School, float Lasts) : Piece
{
    internal override void Run(Fight fight, Enemy by) => fight.Tangle(this, by);
}

public sealed partial class Fight
{
    // ---- jumping onto a zone ------------------------------------------------------------------

    private const float Airtime = 0.7f;

    private static void TakeOff(Enemy e, Hazard where) => e.JumpsTo = where;

    /// <summary>True while crouching or in the air. They come down as the zone goes off.</summary>
    private bool StepJump(Enemy e)
    {
        if (e.JumpsTo is not Hazard h) return false;
        e.Moving = false;
        Face(e, h.Center);
        float left = h.ImpactAt - Time;
        if (left > Airtime) return true;
        float far = Vector2.Distance(e.Pos, h.Center);
        if (!e.Airborne && far > 0.1f) Emit(EventKind.Leap, e.Id, text: h.SpellId, amount: far, duration: left, school: h.School);
        e.Airborne = true;
        if (left > Dt * 0.5f)
        {
            e.Pos += (h.Center - e.Pos) * MathF.Min(1f, Dt / left);
            return true;
        }
        e.Pos = ClampToArena(h.Center);
        e.JumpsTo = null;
        e.Airborne = false;
        return false;
    }

    // ---- packs ----------------------------------------------------------------------------------

    /// <summary>It turns to the tank, and a pack turns as one.</summary>
    private void Grab(Enemy e, Raider tank)
    {
        e.Target = tank;
        if (!e.Def.Hunts) return;
        foreach (Enemy o in Enemies) if (ReferenceEquals(o.Def, e.Def)) o.Target = tank;
    }

    private float _nextSpurAt;

    /// <summary>While her young are in danger, she gets angrier and angrier.</summary>
    private void StepSpurs()
    {
        if (Time < _nextSpurAt) return;
        foreach (Enemy e in Enemies)
        {
            if (!e.Alive || e.Def.Spurs is not AuraDef fury) continue;
            _nextSpurAt = Time + fury.Duration - 0.5f;
            ApplyAura(Boss, fury, Boss);
            return;
        }
    }

    private Raider? PreyOfThePack(Enemy e)
    {
        foreach (Enemy o in Enemies) if (o != e && o.Alive && ReferenceEquals(o.Def, e.Def) && o.Target is { Alive: true } prey) return prey;
        return null;
    }

    /// <summary>The tank cannot leave a boss that would follow. One in the air, or busy with the floor, does not.</summary>
    private bool HasToHold(Raider r) => Boss.Target == r && Boss.JumpsTo is null && Cover() is null;

    // ---- threads --------------------------------------------------------------------------------

    private static bool IsDragged(Raider r, Enemy by) => by.Alive && by.Casting is not null && by.CastingAbility is { Drags: > 0f } && by.CastTarget == r;

    private bool IsDragged(Raider r)
    {
        foreach (Enemy e in Enemies) if (IsDragged(r, e)) return true;
        return false;
    }

    private void Drag(Enemy by)
    {
        if (by.CastTarget is not Raider { Alive: true } r || !IsDragged(r, by)) return;
        CancelCast(r);
        r.Moving = false;
        Vector2 way = by.Pos - r.Pos;
        float left = way.Length() - by.Reach * 0.6f;
        if (left > 0f) r.Pos += Vector2.Normalize(way) * MathF.Min(left, by.CastingAbility!.Drags * Dt);
        Face(r, by.Pos);
    }

    // ---- beams that turn, and walking ahead of them ---------------------------------------------

    private const float CircleRadius = 8.5f; // further out, nobody can keep up

    private Hazard? Beam()
    {
        foreach (Hazard h in Hazards) if (h.Rotating) return h;
        return null;
    }

    /// <summary>
    /// Left and right are as the player sees them: most of the raid goes that way across the screen, and the others
    /// around her in the same sense. The wrong way leads into the beam.
    /// </summary>
    private void Circle(Raider r, Hazard beam, Vector2 way)
    {
        float sense = 0f;
        foreach (Raider o in Raiders)
        {
            Vector2 d = o.Pos - beam.Center;
            if (o.Alive) sense += d.X * way.Y - d.Y * way.X;
        }
        r.CircleWay = sense < 0f ? -1f : 1f;
        r.CircleUntil = r.CircleWay * beam.TurnRate > 0f ? beam.ExpiresAt : MathF.Max(Time, beam.ImpactAt) + 2f;
        r.Escape = r.OrderedSpot = null;
        r.Duty = null;
        r.FormationUntil = 0f;
    }

    /// <summary>On their own, they see that the light is coming but not always from where.</summary>
    private void GuessTheWay(Raider r, Hazard beam)
    {
        if (r.CircleWay != 0f || Roll() < 0.25f + 0.45f * r.Def.Personality.Awareness + 0.4f * Prepared(r, CallKind.Dodge)) return;
        r.CircleWay = -MathF.Sign(beam.TurnRate);
        r.CircleUntil = Time + 3f;
    }

    private void Glare(Hazard h)
    {
        foreach (Raider r in Raiders)
        {
            ulong bit = 1UL << r.Index;
            if (!h.Contains(r.Pos)) h.Struck &= ~bit;
            if (!r.Alive || (h.Struck & bit) != 0 || !h.Contains(r.Pos)) continue;
            h.Struck |= bit;
            r.AvoidableTaken += h.ImpactDamage;
            Hurt(r, h.ImpactDamage, Boss, h.Name, h.School);
            if (h.Leaves is not null && r.Alive) ApplyAura(r, h.Leaves, Boss);
        }
    }

    /// <summary>True while on the way around. With enough of a lead they stop and work.</summary>
    private bool WalkTheCircle(Raider r)
    {
        if (r.CircleWay == 0f) return false;
        if (Time >= r.CircleUntil || Beam() is not Hazard beam)
        {
            r.CircleWay = 0f;
            return false;
        }
        Vector2 d = r.Pos - beam.Center;
        bool ahead = r.CircleWay * beam.TurnRate > 0f;
        if (ahead)
        {
            float lead = float.MaxValue;
            foreach (Hazard h in Hazards) if (h.Rotating) lead = MathF.Min(lead, h.AngleAhead(r.Pos));
            if (lead > (r.Moving ? 1.7f : 1.1f)) return false;
        }
        float radius = Math.Clamp(d.Length(), Boss.Reach, CircleRadius);
        MoveToward(r, beam.Center + Geometry.Rotate(Geometry.DirectionOr(d, new Vector2(0, 1)), r.CircleWay * 0.35f) * radius, SpeedOf(r), 0.01f);
        return true;
    }

    // ---- rocks, and hiding behind them ----------------------------------------------------------

    private const float RockSize = 1.7f, ShadeLength = 7f, ShadeWidth = 2.3f;

    private void SetDown(Hazard rock)
    {
        foreach (Hazard h in Hazards) if (h.Rock && h.Impacted && h != rock) h.ExpiresAt = Time;
        rock.Radius = RockSize;
        rock.ExpiresAt = float.MaxValue;
    }

    private Hazard? LastRock()
    {
        for (int i = Hazards.Count - 1; i >= 0; i--) if (Hazards[i] is { Rock: true, Impacted: true } h) return h;
        return null;
    }

    private Hazard? Cover()
    {
        foreach (Hazard h in Hazards) if (h.Cover && !h.Impacted) return h;
        return null;
    }

    internal void CastShade(Shade s, Enemy by)
    {
        Hazard? rock = LastRock();
        int alive = 0;
        foreach (Raider r in Raiders) if (r.Alive) alive++;
        var noticed = new float[Raiders.Count];
        Array.Fill(noticed, -1f);
        // Without a rock there is nowhere to go, and an area without room says so.
        var h = new Hazard
        {
            Id = _nextHazardId++, SpellId = s.Id, Name = s.Name, School = s.School, Shape = HazardShape.Line,
            Center = rock?.Center ?? by.Pos, Direction = Geometry.DirectionOr((rock?.Center ?? by.Pos) - by.Pos, by.Facing),
            Radius = rock is null ? 0f : ShadeLength, HalfWidth = rock is null ? 0f : ShadeWidth,
            SpawnedAt = Time, ImpactAt = by.CastEndsAt, ExpiresAt = by.CastEndsAt + 0.1f,
            ImpactDamage = s.Damage * _tuning.Mechanics, Soak = true, Cover = true, SoakNeeded = alive, NoticedAt = noticed, Leaves = s.Leaves,
        };
        Hazards.Add(h);
        Emit(EventKind.HazardSpawn, by.Id, text: h.Name, duration: h.ImpactAt - Time, hazard: h.Id, school: h.School);
    }

    private void HitTheUncovered(Hazard h)
    {
        foreach (Raider r in Raiders)
        {
            if (!r.Alive || h.Contains(r.Pos, 0.2f)) continue;
            r.AvoidableTaken += h.ImpactDamage;
            Hurt(r, h.ImpactDamage, Boss, h.Name, h.School);
            if (h.Leaves is not null && r.Alive) ApplyAura(r, h.Leaves, Boss);
        }
    }

    /// <summary>It takes a sharp eye to see what the rock is good for. A warning helps a lot.</summary>
    private void SeekCover(Raider r, Hazard h)
    {
        if (h.Radius <= 0f || Roll() > 0.1f + 0.35f * r.Def.Personality.Awareness + 1.6f * Prepared(r, CallKind.Gather)) return;
        r.Duty = h;
        r.DutySpot = h.Direction * (RockSize + 0.9f + r.Index / 2 % 4 * 1.1f) + Geometry.Rotate(h.Direction, MathF.PI / 2f) * (r.Index % 2 == 0 ? 0.8f : -0.8f);
        if (Roll() < 0.5f) Say(r, Moment.Moving);
    }

    /// <summary>Nobody walks through a rock, or stands in one.</summary>
    private void WalkAroundRocks()
    {
        if (LastRock() is not Hazard rock) return;
        foreach (Raider r in Raiders)
        {
            Vector2 d = r.Pos - rock.Center;
            if (r.Alive && d.LengthSquared() < RockSize * RockSize && Time >= r.KnockedUntil)
                r.Pos = ClampToArena(rock.Center + Geometry.Rotate(Geometry.DirectionOr(d, new Vector2(1, 0)), r.Moving ? 0.06f : 0f) * RockSize);
        }
    }

    // ---- vines ------------------------------------------------------------------------------------

    internal void Tangle(Vines v, Enemy by)
    {
        const float airtime = 0.6f;
        Vector2 heap = ClampToArena(by.Pos + Geometry.Rotate(by.Facing, (Roll() < 0.5f ? 1f : -1f) * 0.7f) * (by.Reach + 4.5f));
        int i = 0;
        foreach (Raider r in Raiders)
        {
            if (!r.Alive || r == by.Target) continue;
            Vector2 way = heap + Geometry.Spiral(i++, 1f) - r.Pos;
            CancelCast(r);
            r.Escape = r.OrderedSpot = null;
            r.FormationUntil = 0f;
            r.KnockVelocity = way / airtime;
            r.KnockedUntil = Time + airtime;
            r.TangledUntil = Time + (ShakesLoose(r) ? airtime + Roll() : v.Lasts);
            Emit(EventKind.Knockback, by.Id, r.Id, by.CastingAbility?.Spell.Id, way.Length(), airtime, school: v.School);
        }
    }

    /// <summary>Vines hold those who believe in them. The sharp see through it, and a warning helps a lot.</summary>
    private bool ShakesLoose(Raider r) =>
        Roll() < 0.1f + 0.35f * r.Def.Personality.Awareness + 1.6f * Prepared(r, CallKind.Dodge);
}
