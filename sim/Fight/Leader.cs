using System.Numerics;

namespace RaidFight.Sim;

/// <summary>
/// Plays a whole fight: calls, orders, positions, interrupts, taunts and dispels, using only what the player can see and
/// order. The same script plays every boss at every size. Without a skill it is the Autopilot: about a second late, and it
/// forgets roughly one thing in five. With one it is a co-leader, who has a rage of their own and is as good as they are:
/// poor ones miss most of it, come late, send people to the wrong spot, and now and then shout something that makes no sense.
/// </summary>
public sealed class Leader
{
    private const float LeavesToPlayer = 4f; // seconds: a co-leader does not talk over what the player just said

    private const float BetweenBlunders = 30f; // seconds: more goes on in a raid, but nobody talks nonsense all the time

    private readonly Random _rng;
    private readonly LeadSkill? _skill;
    private readonly List<(float At, Action<Fight> Do)> _plans = new();
    private readonly Dictionary<string, float> _castsSeen = new();
    private readonly Caller _calls;
    private readonly float _sparesFrom; // calls that would make them hotter than this stay unsaid, to leave room for orders
    private readonly float _burstsAt;
    private float _swapPlannedUntil, _shellSeen = -1f, _fireSeenAt = -100f;
    private float _keepsQuietUntil;
    private bool _burst;
    private int _down;
    private string? _answering;

    public Leader(int seed) : this(seed, null) { }

    internal Leader(int seed, LeadSkill? skill)
    {
        _rng = new Random(seed * 31 + 7);
        _skill = skill;
        _calls = new Caller(skill ?? new LeadSkill(0.68f, 0.4f, 1f, CallKind.Kick, CallKind.Gather), new Random(seed * 17 + 3));
        // Who does not see much does not see their own temper either.
        _sparesFrom = skill is null ? 0.6f : 0.6f + 0.6f * Math.Clamp((0.8f - skill.Attention) / 0.4f, 0f, 1f);
        _burstsAt = skill is null || _rng.NextDouble() < skill.Attention ? 0.32f : 0.4f + 0.55f * (float)_rng.NextDouble();
    }

    public void Lead(Fight f) => Lead(f, f.Events);

    internal void Lead(Fight f, List<FightEvent> events)
    {
        for (int i = 0; i < _plans.Count; i++)
        {
            if (_plans[i].At > f.Time) continue;
            Action<Fight> act = _plans[i].Do;
            _plans.RemoveAt(i--);
            act(f);
        }
        foreach (Enemy e in f.Enemies) WatchCast(f, e);
        bool adds = false;
        foreach (FightEvent e in events)
        {
            if (e.Kind == EventKind.HazardSpawn || (e.Kind == EventKind.Phase && e.HazardId >= 0)) WatchZone(f, f.Hazards.Find(h => h.Id == e.HazardId));
            else if (e.Kind == EventKind.AuraApplied && e.TargetId is string on) WatchMark(f, e, on);
            else if (e.Kind == EventKind.AddSpawn && !adds)
            {
                adds = true;
                Plan(f, CallKind.Adds, 1.2f, CallAdds);
            }
        }
        WatchTanks(f);
        WatchHarm(f);
        _calls.Watch(f, kind => Call(f, kind));
        WatchOffer(f);
        WatchFallen(f);
        if (!_burst && f.BurstReadyAt <= f.Time && f.Boss.HpFraction < _burstsAt)
        {
            _burst = true;
            Plan(f, null, 0.5f, g => Say(g, new Order(Groups.Everyone, OrderKind.Burst)), certain: true);
        }
    }

    /// <summary>True when there is nothing more to say about it.</summary>
    private bool Call(Fight f, CallKind kind)
    {
        if (_skill is null) return f.Rage + f.PriceNow(kind) > _sparesFrom || f.Call(kind);
        return f.CoLeaderRage + f.CoLeaderPrice(kind) > _sparesFrom || f.Time < f.PlayerCalledAt(kind) + LeavesToPlayer || f.CoLeaderCalls(kind);
    }

    private void Say(Fight f, Order order)
    {
        if (_skill is null) { f.Issue(order); return; }
        bool theirPlace = order.Kind is OrderKind.Interrupt or OrderKind.Defensive or OrderKind.Taunt or OrderKind.Dispel;
        if (!theirPlace && f.Time < f.PlayerOrderedAt + LeavesToPlayer) return;
        f.CoLeaderOrders(order);
    }

    /// <summary>Where they mean, and where they point.</summary>
    private Vector2 Roughly(Vector2 spot) =>
        _skill is null ? spot : spot + Geometry.Rotate(new Vector2(0.8f * _skill.Off * (float)_rng.NextDouble(), 0), MathF.Tau * (float)_rng.NextDouble());

    private void Plan(Fight f, CallKind? about, float after, Action<Fight> act, bool certain = false)
    {
        double sees = _skill is null ? 0.8 : about is CallKind kind ? _skill.AttentionFor(kind) : _skill.Attention;
        float at = f.Time + after + (_skill?.Late ?? 0f) + (float)_rng.NextDouble() * 0.6f;
        if (certain || _rng.NextDouble() < sees) _plans.Add((at, act));
        else if (_skill is not null && f.Time >= _keepsQuietUntil && _rng.NextDouble() < _skill.Blunders)
        {
            _keepsQuietUntil = f.Time + BetweenBlunders;
            _plans.Add((at, Blunder));
        }
    }

    /// <summary>Something has to be said, and this is the first thing that came to mind.</summary>
    private void Blunder(Fight f)
    {
        Vector2 anywhere = Geometry.Rotate(new Vector2(0, f.ArenaRadius * 0.6f), MathF.Tau * (float)_rng.NextDouble());
        switch (_rng.Next(6))
        {
            case 0: Say(f, new Order(Groups.Everyone, OrderKind.Spread)); break;
            case 1: Say(f, new Order(Groups.Everyone, OrderKind.Stack, anywhere)); break;
            case 2: Say(f, new Order(Groups.Ranged, OrderKind.GetIn)); break;
            case 3: Say(f, new Order(Groups.Melee, OrderKind.GetOut)); break;
            case 4: Say(f, new Order(Groups.Everyone, OrderKind.Shift, anywhere)); break;
            default: f.CoLeaderCalls((CallKind)_rng.Next(5)); break;
        }
    }

    /// <summary>The Autopilot only knows the one that decides a fight. A co-leader answers for a player who does not.</summary>
    private void WatchOffer(Fight f)
    {
        if (f.Offer is not Choice offer || offer.Id == _answering) return;
        bool toll = offer.Id == "last_toll";
        int wise = toll ? 1 : 0; // everybody shares the hammer
        if (_skill is null)
        {
            if (!toll) return;
            _answering = offer.Id;
            Plan(f, null, 1f, g => { if (g.Offer?.Id == offer.Id) g.Choose(1); }, certain: true);
        }
        else if (f.OfferEndsAt - f.Time < 1.5f)
        {
            _answering = offer.Id;
            f.Choose(_rng.NextDouble() < _skill.Attention ? wise : _rng.Next(offer.Options.Length));
        }
    }

    /// <summary>A co-leader sees to it that somebody comes back: even a poor one notices who is on the floor. The Autopilot leaves that to the player.</summary>
    private void WatchFallen(Fight f)
    {
        int down = f.Raiders.Count(r => !r.Alive);
        if (_skill is not null && down > _down) Plan(f, null, 2f, g => { if (g.Offer is null && g.Missed().FirstOrDefault() is Raider first) Say(g, new Order(Groups.Everyone, OrderKind.Raise, TargetId: first.Id)); }, certain: true);
        _down = down;
    }

    private void WatchCast(Fight f, Enemy e)
    {
        if (!e.Alive || e.Casting is null || _castsSeen.GetValueOrDefault(e.Id, -1f) == e.CastStartedAt) return;
        if (e.Casting.Interruptible && !e.CanStop)
        {
            // First the ice, with everything there is. The kick comes once it is broken.
            if (_shellSeen == e.CastStartedAt) return;
            _shellSeen = e.CastStartedAt;
            Plan(f, CallKind.Kick, 0.5f, g => Say(g, new Order(Groups.Everyone, OrderKind.Special)));
            return;
        }
        _castsSeen[e.Id] = e.CastStartedAt;
        if (e.Casting.Interruptible)
        {
            Plan(f, CallKind.Kick, 0.7f, g =>
            {
                Raider? kicker = g.Raiders.Where(r => r.Alive && r.Role != Role.Healer && r.InterruptReadyAt <= g.Time)
                    .Where(r => r.Role == Role.Ranged || Vector2.Distance(r.Pos, e.Pos) < e.Reach + 2f)
                    .MaxBy(r => r.Def.Personality.Discipline);
                if (kicker is not null) Say(g, new Order(kicker.Id, OrderKind.Interrupt, TargetId: e.Id));
            });
        }
        else if (e.Casting.Danger == Danger.TankHit && e.CastTargetId is string tank)
        {
            Plan(f, CallKind.Brace, MathF.Max(0f, e.Casting.CastTime - 1.6f), g => Say(g, new Order(tank, OrderKind.Defensive)));
        }
    }

    /// <summary>Marks that ask for one raider, or that open the boss up.</summary>
    private void WatchMark(Fight f, FightEvent e, string on)
    {
        // Early enough for a slow listener, late enough that the shortest defensive still holds.
        if (e.Text == "last_shot") Plan(f, CallKind.Brace, MathF.Max(0f, e.Duration - 2.2f), g => Say(g, new Order(on, OrderKind.Defensive)));
        else if (e.Text == "hunted")
        {
            Plan(f, CallKind.Brace, 0.5f, g =>
            {
                Raider? tank = g.Raiders.Where(r => r.Alive && r.Role == Role.Tank).MinBy(r => r.TauntReadyAt);
                if (tank is not null) Say(g, new Order(tank.Id, OrderKind.Taunt, TargetId: g.Boss.Id));
            });
        }
        else if (e.Text == "dazed" && on == f.Boss.Id && !_burst)
        {
            _burst = true;
            Plan(f, null, 0.5f, g => Say(g, new Order(Groups.Everyone, OrderKind.Burst)), certain: true);
        }
    }

    private void WatchZone(Fight f, Hazard? h)
    {
        if (h is null) return;
        if (h.Cover)
        {
            if (f.Hazards.Where(o => o.Cover && !o.Impacted).MinBy(o => o.Center.LengthSquared()) != h) return; // one rock for all, the most central
            Plan(f, CallKind.Gather, 0.8f, g => { if (h.Radius > 0f) Say(g, new Order(Groups.Everyone, OrderKind.Stack, Roughly(h.Center + h.Direction * 3.6f))); });
        }
        else if (h.Feeds is not null)
        {
            if (f.Time < _fireSeenAt + 5f) return; // one answer for all of them
            _fireSeenAt = f.Time;
            Plan(f, CallKind.Dodge, 0.8f, g => { if (g.StandsInHisFire()) Say(g, new Order(Groups.Everyone, OrderKind.DragBoss, Roughly(g.ClearOfFires()))); });
        }
        else if (h.Shelters is not null) Plan(f, CallKind.Dodge, 1.4f, g => Say(g, new Order(Groups.Everyone, OrderKind.DragBoss, Roughly(g.ClearOf(h)))));
        else if (h.Dazzles) Plan(f, CallKind.Dodge, 0.6f, g => Say(g, new Order(Groups.Everyone, OrderKind.Shift, AheadOf(g, h))));
        else if (h.Aims is not null) Plan(f, CallKind.Dodge, 0.6f, g => Say(g, new Order(Groups.Everyone, OrderKind.Behind)));
        else if (h.SoulOf is not null) Plan(f, CallKind.Gather, 0.8f, g => CatchSoul(g, h));
        else if (h.Soak && h.FollowId is string carrier) Plan(f, CallKind.Gather, 0.8f, g => Say(g, new Order(Groups.Everyone, OrderKind.Stack, TargetId: carrier)));
        else if (h.Soak) Plan(f, CallKind.Gather, 2f, g => FillSoak(g, h));
        else if (h.Spread && f.Hazards.Last(x => x.Spread) == h) Plan(f, CallKind.Dodge, 0.6f, g => Say(g, new Order(Groups.Everyone, OrderKind.Spread)));
    }

    /// <summary>Left or right: the way that keeps most of the raid in front of the beam.</summary>
    private static Vector2 AheadOf(Fight f, Hazard beam)
    {
        Vector2 raid = Vector2.Zero;
        foreach (Raider r in f.Raiders) if (r.Alive) raid += r.Pos - beam.Center;
        return Geometry.Rotate(Geometry.DirectionOr(raid, new Vector2(0, 1)), MathF.Sign(beam.TurnRate) * MathF.PI / 2f);
    }

    private void CatchSoul(Fight f, Hazard soul)
    {
        Raider? near = f.Raiders.Where(r => r.Alive && r != soul.SoulOf && r.Id != f.Boss.TargetId).MinBy(r => Vector2.DistanceSquared(r.Pos, soul.Center));
        if (near is not null && f.Hazards.Contains(soul)) Say(f, new Order(near.Id, OrderKind.Move, soul.Center));
    }

    private void FillSoak(Fight f, Hazard h)
    {
        foreach (Raider r in f.Raiders.Where(r => r.Alive && r.Id != f.Boss.TargetId && !h.Contains(r.Pos))
                     .OrderBy(r => Vector2.DistanceSquared(r.Pos, h.Center)).Take(Math.Max(0, h.SoakNeeded - h.SoakersInside)))
        {
            Say(f, new Order(r.Id, OrderKind.Move, h.Center));
        }
    }

    private void CallAdds(Fight f)
    {
        Enemy? add = f.Enemies.Where(e => !e.IsBoss && e.Alive).MaxBy(e => e.Def.Abilities.Length);
        if (add is null) return;
        Say(f, new Order(Groups.Ranged, OrderKind.Focus, TargetId: add.Id));
        Say(f, new Order(Groups.Melee, OrderKind.Focus, TargetId: add.Id));
    }

    private float _dispelsAt;

    private void WatchHarm(Fight f)
    {
        if (f.Time < _dispelsAt || !f.Raiders.Exists(r => r.Alive && r.Auras.Exists(a => a.Def.Cleansable && !f.UnsafeDispel(r, a)))) return;
        _dispelsAt = f.Time + 6f;
        Plan(f, null, 1f, g => Say(g, new Order(Groups.Healers, OrderKind.Dispel)));
    }

    private void WatchTanks(Fight f)
    {
        if (f.Time < _swapPlannedUntil || f.Find(f.Boss.TargetId) is not Raider { Role: Role.Tank } holding) return;
        if (!holding.Auras.Any(a => a.Def.Harmful && (a.Def.MaxStacks > 1 ? a.Stacks >= 3 : a.Def.DamageTaken >= 1.5f))) return;
        _swapPlannedUntil = f.Time + 5f;
        Plan(f, CallKind.Brace, 0.4f, g =>
        {
            Raider? fresh = g.Raiders.Where(r => r.Alive && r.Role == Role.Tank && r != holding && r.TauntReadyAt <= g.Time)
                .MinBy(r => r.Auras.Where(a => a.Def.Harmful).Sum(a => a.Stacks));
            if (fresh is not null && !fresh.Auras.Any(a => a.Def.Harmful && a.Def.MaxStacks == 1 && a.Def.DamageTaken >= 1.5f)) Say(g, new Order(fresh.Id, OrderKind.Taunt));
        });
    }
}
