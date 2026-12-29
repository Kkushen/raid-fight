using System.Numerics;

namespace RaidFight.Sim;

/// <summary>
/// The louder half of raid leading: where to go and how to play. Nobody carries a command out perfectly.
/// How close they come is <see cref="Exactness"/>, and every command turns that into metres, degrees or seconds.
/// </summary>
public sealed partial class Fight
{
    private static readonly AuraDef
        Allin = new("all_in", "All In", School.Fire, 10f) { DamageDone = 1.25f, DamageTaken = 1.12f },
        Caution = new("caution", "Caution", School.Holy, 10f) { DamageDone = 0.75f, DamageTaken = 0.85f },
        Triaged = new("heal_up", "Heal Up", School.Nature, 8f) { HealingDone = 1.3f },
        Fired = new("fired_up", "Fired Up", School.Storm, 10f) { DamageDone = 1.07f, HealingDone = 1.07f };

    private Vector2 _holdAt = Anchor, _holdWay = new(0, 1); // where the boss is held, and which way the tank stands from it
    private bool _turned;
    private bool _placed;                        // the player said where: the boss comes back to it even after a jump
    private Vector2? _tankAt;                    // the tank itself was sent somewhere, and the boss follows

    /// <summary>When a command can be given again: at once, unless the player has overheated or it only works once.</summary>
    public float OrderReadyAt(OrderKind kind) => kind == OrderKind.Burst ? MathF.Max(BurstReadyAt, _player.SilentUntil) : _player.SilentUntil;

    /// <summary>How closely this raider carries out one command, 0.2 to 1. A new roll each time.</summary>
    public float Exactness(Raider r)
    {
        Personality p = r.Def.Personality;
        float base01 = 0.52f + 0.22f * p.Discipline + 0.12f * p.Awareness - 0.25f * r.Stress * (1f - p.Composure) - 0.2f * Hot(Loudest);
        float luck = (Roll() - 0.5f) * 0.3f;
        if (Time < _clearUntil) luck += 0.2f;
        return Math.Clamp(base01 * Voice.Power + luck, 0.2f, 1f);
    }

    /// <summary>Being shouted at wears people down, above all those who cannot shrug it off.</summary>
    private void Press(Raider r, Speaker who)
    {
        if (Hot(who.Rage) is float hot and > 0f)
            r.Stress = MathF.Min(r.Has(Quirk.Unshaken) ? 0.3f : 1f, r.Stress + hot * 0.08f * (1.3f - r.Def.Personality.Composure));
    }

    private Raider? WhoHoldsTheBoss()
    {
        if (Boss.Target is { Alive: true } now) return now;
        foreach (Raider r in Raiders) if (r.Alive && r.Role == Role.Tank) return r;
        return null;
    }

    /// <summary>Told to ignore the floor. They still save themselves at the last moment.</summary>
    private bool Stubborn(Raider r) =>
        (Time < r.HoldUntil || Time < r.RecklessUntil) && r.HpFraction > 0.2f;

    private (bool Followed, Moment Answer) CarryOutCommand(Raider r, Order order, float exact)
    {
        float wobble = (Roll() - 0.5f) * 2f * (1f - exact); // which way they err
        Vector2 fromBoss = Geometry.DirectionOr(r.Pos - Boss.Pos, new Vector2(0, 1));
        bool holds = r == WhoHoldsTheBoss();
        switch (order.Kind)
        {
            case OrderKind.TurnBoss:
                Vector2 from = Engaged ? Geometry.DirectionOr(r.Pos - Boss.Pos, _holdWay) : _holdWay;
                _holdWay = Geometry.Rotate(from, MathF.PI * exact * EmptierSide(from));
                bool placed = _placed;
                if (Engaged) DragTo(Boss.Pos);
                _placed = placed;
                _turned = true;
                return (true, Moment.Turning);

            case OrderKind.DragBoss:
                Vector2 held = _holdAt;
                DragTo(order.Point);
                bool burns = Burns(r, WhereToHoldTheBoss(Boss, Boss.Reach - 0.4f));
                DragTo(OutOfHisFire(order.Point, OutOfShelter(order.Point, held + (order.Point - held) * exact + new Vector2(wobble, -wobble) * 2f)));
                return burns ? (false, Moment.InTheFire) : (true, Moment.Moving);

            case OrderKind.Shift when Beam() is Hazard beam:
                Circle(r, beam, order.Point);
                return (true, Moment.Moving);

            case OrderKind.Shift:
                Vector2 way = Geometry.Rotate(Geometry.DirectionOr(order.Point, new Vector2(1, 0)), wobble * 0.8f);
                if (holds) DragTo(_holdAt + way * 7f * exact);
                else Post(r, r.Pos + way * 7f * exact);
                return (true, Moment.Moving);

            case OrderKind.GetIn:
                if (!holds) Post(r, Boss.Pos + Geometry.Rotate(fromBoss, wobble * 0.5f) * (Boss.Reach + 1f + 7f * (1f - exact)));
                return (true, Moment.Moving);

            case OrderKind.GetOut:
                if (!holds) Post(r, Boss.Pos + Geometry.Rotate(fromBoss, wobble * 0.5f) * (Boss.Reach + 4f + 8f * exact));
                return (true, Moment.Moving);

            case OrderKind.Behind when Aimed() is Hazard charge && Twin() is Enemy twin: // whoever holds Dorn stays
                if (holds) return (true, Moment.Holding);
                CancelCast(r);
                r.Escape = r.OrderedSpot = null;
                r.Duty = null;
                r.FormationSpot = BehindTheBrother(r, twin);
                r.FormationUntil = charge.ImpactAt + 0.2f;
                return (true, Moment.Moving);

            case OrderKind.Behind:
                if (!holds) Post(r, Boss.Pos + Geometry.Rotate(-Boss.Facing, Fan(r.Index, 0.08f) * (0.6f + 0.4f * exact) + wobble) * (Boss.Reach + 0.8f + r.Index % 3));
                return (true, Moment.Moving);

            case OrderKind.Hold:
                r.HoldUntil = Time + 3f + 4f * exact;
                r.OrderedSpot = r.Escape = null;
                return (true, Moment.Holding);

            case OrderKind.Home:
                r.HomeOffset = r.HomeSlot = r.FirstSlot;
                r.OrderedSpot = r.Escape = null;
                r.FormationUntil = r.HoldUntil = 0f;
                r.Placed = r.Astray = false;
                if (!Engaged)
                {
                    r.GatherSpot = r.FirstGather;
                    return (true, Moment.Moving);
                }
                if (holds) { DragTo(Anchor); _holdWay = new Vector2(0, 1); _turned = true; }
                return (true, Moment.Moving);

            case OrderKind.Burn:
                r.CarefulUntil = 0f;
                r.RecklessUntil = Time + Allin.Duration * exact;
                ApplyAura(r, Allin with { DamageDone = Allin.DamageDone + r.Def.Backing.BurnBonus / 100f }, r);
                return (true, Moment.Burning);

            case OrderKind.PlaySafe:
                r.RecklessUntil = r.HoldUntil = 0f;
                r.CarefulUntil = Time + Caution.Duration * exact;
                ApplyAura(r, Caution, r);
                return (true, Moment.Careful);

            case OrderKind.HealUp:
                if (r.Role != Role.Healer) return (false, Moment.Warned);
                ApplyAura(r, Triaged with { Duration = Triaged.Duration + r.Def.Backing.HealSeconds }, r);
                return (true, Moment.Healing);

            case OrderKind.Calm:
                r.Stress *= 1f - 0.75f * exact;
                return (true, Moment.Calmed);

            case OrderKind.Hype:
                r.Morale = MathF.Min(1f, r.Morale + 0.15f * exact);
                ApplyAura(r, Fired, r);
                return (true, Moment.Hyped);

            case OrderKind.Special: return AskForSpecial(r, order.TargetId);
            case OrderKind.Save: return SaveSpecial(r, order.Point.X > 0.5f, exact);
            case OrderKind.Dispel:
                bool done = TryDispel(r, Find(order.TargetId) as Raider);
                return (done, done ? Moment.Dispelled : Moment.NotReady);
            case OrderKind.Raise: return StartRaising(r, order.TargetId);
        }
        return (false, Moment.NotReady);
    }

    /// <summary>The side of the boss with fewer people on it, to turn him over: 1 or -1.</summary>
    private float EmptierSide(Vector2 way)
    {
        float crowd = 0f;
        foreach (Raider o in Raiders)
        {
            Vector2 d = Geometry.DirectionOr(o.Pos - Boss.Pos, way);
            if (o.Alive) crowd += way.X * d.Y - way.Y * d.X;
        }
        return crowd > 0f ? -1f : 1f;
    }

    /// <summary>Whoever holds the boss goes there and stays, dodging aside. The boss follows.</summary>
    private void HoldFrom(Vector2 spot)
    {
        _tankAt = ClampToArena(spot);
        _placed = true;
    }

    /// <summary>It will burn there for a while, and this raider will not go in before it is over.</summary>
    private bool Burns(Raider r, Vector2 spot)
    {
        if (Stubborn(r)) return false;
        foreach (Hazard h in Hazards)
            if (!h.Rotating && Fears(r, h) && h.ExpiresAt - MathF.Max(Time, h.ImpactAt) > 1f && h.Contains(spot, 0.4f)) return true;
        return false;
    }

    private void DragTo(Vector2 spot)
    {
        _tankAt = null;
        _placed = true;
        float room = ArenaRadius - Boss.Reach - 2f;
        _holdAt = spot.LengthSquared() > room * room ? Vector2.Normalize(spot) * room : spot;
    }

    /// <summary>Ranged and healers stay where they are sent. Those who need to be close return to the boss after a while.</summary>
    private void Post(Raider r, Vector2 spot)
    {
        spot = spot.LengthSquared() > ArenaRadius * ArenaRadius ? Vector2.Normalize(spot) * ArenaRadius : spot;
        if (!r.UpClose) { GoTo(r, spot); return; }
        CancelCast(r);
        r.Escape = r.OrderedSpot = null;
        r.Duty = null;
        r.FormationSpot = spot;
        r.FormationUntil = Time + 5f;
    }
}
