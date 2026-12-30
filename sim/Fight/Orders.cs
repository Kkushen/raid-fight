using System.Numerics;

namespace RaidFight.Sim;

/// <summary>The player's voice. Orders are heard at once and carried out after a short, personal delay.</summary>
public sealed partial class Fight
{
    private const float FormationLasts = 9f;
    private const float BurstLasts = 27f;

    private readonly record struct Pending(float At, Raider Raider, Order Order, Vector2 Spot, bool Answers);

    private static readonly AuraDef Bloodlust = new("bloodlust", "Bloodlust", School.Fire, BurstLasts) { Haste = 1.2f };

    private readonly List<Pending> _pending = new();

    /// <summary>When the raid can burst: at once, or never again. It works once per fight.</summary>
    public float BurstReadyAt { get; private set; }
    /// <summary>Asked for before the pull: the fight begins with it. Asking again takes it back.</summary>
    public bool BurstArmed { get; private set; }
    public float BurstUntil { get; private set; }

    /// <summary>
    /// Tell a raider, or a group (see <see cref="Groups"/>), what to do. Spread, Stack and Burst are usually for everyone;
    /// Interrupt to a group picks the best kicker in it. Stack gathers at Point, or on the raider named by TargetId.
    /// </summary>
    public void Issue(Order order) => Issue(order, _player);

    /// <summary>Without a speaker nobody has to raise their voice: choices cost nothing.</summary>
    private void Issue(Order order, Speaker? by)
    {
        if (Over || (by is { IsSilent: true } && !by.IsSaying(order.Kind, Time))) return;
        if (!Engaged && order.Kind == OrderKind.Burst)
        {
            BurstArmed = !BurstArmed;
            return;
        }
        if (!Engaged && PullAt < 0f && order.Kind is OrderKind.Special or (>= OrderKind.Burn and <= OrderKind.Hype and not OrderKind.Calm)) return; // it would only be wasted
        if (order.Kind == OrderKind.Burst && !StartBurst(ref order)) return;
        if (order.Kind == OrderKind.Raise && !SendRaiser(ref order)) return;
        if (order.Kind is OrderKind.TurnBoss or OrderKind.DragBoss)
        {
            if (WhoHoldsTheBoss() is not Raider holder) return;
            order = order with { RaiderId = holder.Id };
        }

        if (!Groups.IsGroup(order.RaiderId))
        {
            if (Find(order.RaiderId) is not Raider { Alive: true } one) return;
            Vector2 spot = order.Kind == OrderKind.Spread ? PickLonelySpot(one, 4f) : StackPoint(order);
            if (Engaged && by is not null) Heat(by, by.Charge(order.Kind, one: true, Time));
            Hear(one, order, spot, by, answers: true);
            return;
        }

        if (Engaged && by is not null) Heat(by, by.Charge(order.Kind, one: false, Time));
        if (order.Kind == OrderKind.Interrupt)
        {
            if (BestKicker(order) is Raider kicker) Hear(kicker, order, default, by, answers: true);
            else _early = (order, by, Time + EarlyKick); // said a little too soon: it counts once there is something to stop
            return;
        }

        if (order.Kind == OrderKind.Dispel)
        {
            if (BestDispeller(order) is Raider healer) Hear(healer, order, default, by, answers: true);
            return;
        }

        var called = new List<Raider>();
        foreach (Raider r in Raiders) if (r.Alive && Groups.Includes(order.RaiderId, r)) called.Add(r);
        if (called.Count == 0) return;
        Vector2[] spots = order.Kind switch
        {
            OrderKind.Spread => SpreadSpots(called),
            OrderKind.Stack or OrderKind.Move => StackSpots(called.Count, StackPoint(order)),
            _ => new Vector2[called.Count],
        };
        // Whoever they gather on takes the middle, or a mark they carry would wander off with them.
        int middle = order.Kind == OrderKind.Stack ? called.FindIndex(r => r.Id == order.TargetId) : -1;
        if (middle > 0) (spots[0], spots[middle]) = (spots[middle], spots[0]);
        int voice = _chatter.Next(called.Count);
        for (int i = 0; i < called.Count; i++) Hear(called[i], order, spots[i], by, answers: i == voice);
    }

    private void Hear(Raider r, Order order, Vector2 spot, Speaker? by, bool answers)
    {
        if (by is not null && Ignores(r, by)) return;
        float delay = Habits.FollowsAfter(r.Def.Personality) + r.Stress * 0.3f + MathF.Max(0f, 0.5f - r.Morale) * 0.4f;
        delay *= (by is null ? 1f : 1f + Temper.SlowerBy * Hot(by.Rage)) * (0.75f + 0.5f * Roll());
        if (order.Kind is OrderKind.Interrupt or OrderKind.Defensive or OrderKind.Taunt or OrderKind.Dispel) delay *= 0.6f; // one button, nothing to think about
        if (by is not null) Press(r, by);
        _pending.Add(new Pending(Time + delay, r, order, spot, answers));
    }

    private bool StartBurst(ref Order order)
    {
        if (Time < BurstReadyAt)
        {
            foreach (Raider r in Raiders)
            {
                if (!r.Alive) continue;
                Say(r, Moment.BurstSpent);
                break;
            }
            return false;
        }
        BurstReadyAt = float.MaxValue;
        BurstUntil = Time + BurstLasts;
        order = order with { RaiderId = Groups.Everyone };
        return true;
    }

    private Raider? BestKicker(Order order)
    {
        Raider? best = null;
        foreach (Raider r in Raiders)
        {
            if (!Groups.Includes(order.RaiderId, r) || (best is not null && r.Def.Personality.Discipline <= best.Def.Personality.Discipline)) continue;
            foreach (Enemy e in Enemies)
            {
                if (e.Alive && e.CanStop && CanInterrupt(r, e)) { best = r; break; }
            }
        }
        return best;
    }

    private Vector2 StackPoint(Order order) =>
        ClampToArena(order.Kind == OrderKind.Stack && Find(order.TargetId) is Unit on ? on.Pos : order.Point);

    private Vector2[] StackSpots(int count, Vector2 center)
    {
        var spots = new Vector2[count];
        for (int i = 0; i < count; i++) spots[i] = ClampToArena(center + Geometry.Spiral(i, 0.55f));
        return spots;
    }

    /// <summary>Evenly spaced spots all over the arena, each raider getting one close to where they are. No mark reaches the next spot, if there is room for that.</summary>
    private Vector2[] SpreadSpots(List<Raider> called)
    {
        const float least = 4.3f;
        float room = least;
        foreach (Hazard h in Hazards) if (h.Spread && !h.Impacted) room = MathF.Max(room, h.Radius + 0.9f); // nobody stands exactly on their spot
        List<Vector2> free = SpotsApart(room);
        while (free.Count < called.Count && room > least) free = SpotsApart(room = MathF.Max(least, room - 0.2f));
        for (int i = 0; free.Count < called.Count; i++) free.Add(ClampToArena(Boss.Pos + Around[i % Around.Length] * ArenaRadius * 2f)); // along the wall
        var spots = new Vector2[called.Count];
        for (int pass = 0; pass < 2; pass++) // those who need to be close to the boss choose first
        for (int i = 0; i < called.Count; i++)
        {
            Raider r = called[i];
            if (r.UpClose != (pass == 0)) continue;
            int best = 0;
            for (int s = 1; s < free.Count; s++)
            {
                if (Vector2.DistanceSquared(free[s], r.Pos) < Vector2.DistanceSquared(free[best], r.Pos)) best = s;
            }
            spots[i] = free[best];
            free.RemoveAt(best);
        }
        return spots;
    }

    private List<Vector2> SpotsApart(float room)
    {
        var spots = new List<Vector2>();
        for (float radius = Boss.Reach + 0.4f; radius < ArenaRadius * 2f; radius += room)
        {
            int around = Math.Max(1, (int)(MathF.Tau * radius / room));
            for (int i = 0; i < around; i++)
            {
                Vector2 spot = Boss.Pos + Geometry.Rotate(new Vector2(0, radius), i * MathF.Tau / around);
                if (spot.Length() < ArenaRadius) spots.Add(spot);
            }
        }
        return spots;
    }

    /// <summary>How long before a cast "Interrupt" may be said.</summary>
    public const float EarlyKick = 2.5f;
    private (Order Order, Speaker? By, float Until)? _early;

    private void ApplyDueOrders()
    {
        if (_early is { } early)
        {
            if (Time > early.Until) _early = null;
            else if (BestKicker(early.Order) is Raider kicker) { _early = null; Hear(kicker, early.Order, default, early.By, answers: true); }
        }
        for (int i = 0; i < _pending.Count; i++)
        {
            Pending p = _pending[i];
            if (p.At > Time) continue;
            // A greedy caster may squeeze in the end of this spell before moving. Never wait for a second cast.
            if (p.Raider is { Alive: true, Casting: not null } caster &&
                p.Order.Kind is OrderKind.Spread or OrderKind.Stack or OrderKind.Shift or OrderKind.GetIn or OrderKind.GetOut &&
                caster.CastEndsAt >= Time && caster.CastEndsAt - p.At <= Habits.CastGamble(caster.Def.Personality) * (1f - Prepared(caster, CallKind.Dodge)))
                continue;
            _pending.RemoveAt(i--);
            if (!p.Raider.Alive) continue;
            float exact = Exactness(p.Raider);
            (bool followed, Moment answer) = p.Order.Kind >= OrderKind.TurnBoss ? CarryOutCommand(p.Raider, p.Order, exact) : CarryOut(p);
            if (p.Answers) Answer(p.Raider, answer);
            if (followed) Emit(EventKind.OrderFollowed, p.Raider.Id, text: p.Order.Kind.ToString(), amount: exact);
        }
    }

    private (bool Followed, Moment Answer) CarryOut(Pending p)
    {
        Raider r = p.Raider;
        bool done;
        switch (p.Order.Kind)
        {
            case OrderKind.Move when Engaged && r == WhoHoldsTheBoss() && r.Role == Role.Tank && !Hazards.Exists(h => h.Soak && !h.Impacted && h.Contains(p.Order.Point)):
                CancelCast(r);
                r.Escape = r.OrderedSpot = null;
                r.Duty = null;
                r.FormationUntil = 0f;
                HoldFrom(Groups.IsGroup(p.Order.RaiderId) ? p.Spot : p.Order.Point);
                return Burns(r, _tankAt!.Value) ? (false, Moment.InTheFire) : (true, Moment.Moving);

            case OrderKind.Move:
                GoTo(r, Groups.IsGroup(p.Order.RaiderId) ? p.Spot : ClampToArena(p.Order.Point));
                return (true, Moment.Moving);

            case OrderKind.Spread:
            case OrderKind.Stack:
                // Whoever holds the boss stays with it, unless he is named. He is free to come while it is in the air or shakes the floor.
                if (r.Role == Role.Tank && HasToHold(r) && (p.Order.Kind == OrderKind.Spread || Groups.IsGroup(p.Order.RaiderId))) return (true, Moment.Holding);
                r.TangledUntil = 0f;
                r.FormationSpot = p.Spot;
                r.FormationUntil = FormationEnds();
                r.OrderedSpot = null;
                r.Escape = null;
                r.Duty = null;
                if (Burns(r, p.Spot)) return (false, Moment.InTheFire);
                return (true, p.Order.Kind == OrderKind.Spread ? Moment.Spreading : Moment.Stacking);

            case OrderKind.Interrupt:
                done = TryInterrupt(r, Find(p.Order.TargetId) as Enemy);
                return (done, done ? Moment.KickedOnOrder : Moment.CannotKick);

            case OrderKind.Defensive:
                done = TryDefensive(r);
                return (done, done ? Moment.DefensiveOnOrder : Moment.NotReady);

            case OrderKind.Focus:
                if (Find(p.Order.TargetId) is not Enemy { Alive: true } target) return (false, Moment.AlreadyDead);
                r.FocusId = target.Id;
                r.ChasingAdds = !target.IsBoss; // and on to the next one after that
                if (target.IsBoss) r.MindsAddsAt = float.MaxValue;
                return (true, Moment.Switching);

            case OrderKind.Burst:
                ApplyAura(r, Bloodlust, r);
                for (int i = 0; i < r.Kit.Count; i++)
                {
                    if (r.Kit[i] is { Aim: Aim.Self, Use: Use.Always }) r.KitReadyAt[i] = 0f; // their own cooldowns join in
                }
                return (true, Moment.Bursting);

            case OrderKind.Taunt:
                done = TryTaunt(r, Find(p.Order.TargetId) as Enemy ?? Boss);
                return (done, done ? Moment.Taunt : r.Role == Role.Tank ? Moment.NotReady : Moment.NotATank);
        }
        return (false, Moment.NotReady);
    }

    /// <summary>Formations are for a reason: once the marks that called for one are gone, people go back to work.</summary>
    private float FormationEnds()
    {
        float marks = 0f;
        foreach (Hazard h in Hazards) if ((h.Follow is not null || h.Cover) && !h.Rotating && !h.Impacted) marks = MathF.Max(marks, h.ImpactAt);
        return marks > 0f ? MathF.Min(marks + 0.2f, Time + FormationLasts) : Time + FormationLasts;
    }

    private void GoTo(Raider r, Vector2 spot)
    {
        CancelCast(r);
        r.Escape = null;
        r.FormationUntil = 0f;
        r.Duty = null;
        foreach (Hazard h in Hazards)
        {
            if (!h.Soak || h.Impacted || !h.Contains(spot)) continue;
            r.Duty = h; // sent into a soak: stand in it until it goes off
            r.DutySpot = spot - h.Center;
            r.OrderedSpot = null;
            return;
        }
        r.OrderedSpot = spot;
    }

    private bool FollowOrder(Raider r)
    {
        if (r.OrderedSpot is not Vector2 spot) return false;
        if (!Walk(r, spot, 0.15f, insist: true)) return true;
        r.OrderedSpot = null;
        if (!r.UpClose)
        {
            r.HomeOffset = r.HomeSlot = r.Pos - Anchor; // they stay where you put them
            r.Placed = true;
            r.Astray = false;
        }
        else if (Engaged && Vector2.DistanceSquared(r.Pos, Boss.Pos) > MeleeReach(Boss) * MeleeReach(Boss))
        {
            r.FormationSpot = r.Pos; // out there they can do nothing, so only for a while
            r.FormationUntil = Time + 6f;
        }
        else if (r.Role == Role.Melee) r.SlotAngle = AngleBetween(-Boss.Facing, r.Pos - Boss.Pos);
        return false;
    }

    private bool HoldFormation(Raider r)
    {
        if (Time >= r.FormationUntil) return false;
        if (Vector2.DistanceSquared(r.Pos, r.FormationSpot) < (r.Moving ? 0.09f : 0.8f)) return false;
        if (SpotIsDangerous(r, r.FormationSpot)) return false;
        return !Walk(r, r.FormationSpot, 0.3f);
    }
}
