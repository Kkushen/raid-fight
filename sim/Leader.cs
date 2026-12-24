using System.Numerics;

namespace RaidFight.Sim;

/// <summary>
/// A believable raid leader: reacts about a second late, forgets roughly one call in five, and only uses
/// what the player can see and order. The same script plays every boss at every size.
/// </summary>
public sealed class Leader(int seed)
{
    private const double Attention = 0.8;
    private const float SparesFrom = 0.6f; // calls that would make it hotter than this stay unsaid, to leave room for orders

    private readonly Random _rng = new(seed * 31 + 7);
    private readonly List<(float At, Action<Fight> Do)> _plans = new();
    private readonly Dictionary<string, float> _castsSeen = new();
    private readonly Caller _calls = new(new LeadSkill(0.68f, 0.4f, 1f, CallKind.Kick, CallKind.Gather), new Random(seed * 17 + 3));
    private float _swapPlannedUntil;
    private bool _burst, _answering;

    public void Lead(Fight f)
    {
        for (int i = 0; i < _plans.Count; i++)
        {
            if (_plans[i].At > f.Time) continue;
            Action<Fight> act = _plans[i].Do;
            _plans.RemoveAt(i--);
            act(f);
        }
        foreach (Enemy e in f.Enemies) WatchCast(f, e);
        foreach (FightEvent e in f.Events)
        {
            if (e.Kind == EventKind.HazardSpawn) WatchZone(f, f.Hazards.Find(h => h.Id == e.HazardId));
            else if (e.Kind == EventKind.AuraApplied && e.TargetId is string on) WatchMark(f, e, on);
            else if (e.Kind == EventKind.AddSpawn && f.Events.First(x => x.Kind == EventKind.AddSpawn) == e) Plan(f, 1.2f, g => CallAdds(g));
        }
        WatchTanks(f);
        WatchHarm(f);
        _calls.Watch(f, kind => f.Rage + f.PriceNow(kind) > SparesFrom || f.Call(kind)); // better to say nothing than to overheat
        if (f.Offer is { Id: "last_toll" } && !_answering)
        {
            _answering = true;
            Plan(f, 1f, g => { if (g.Offer is { Id: "last_toll" }) g.Choose(1); }, certain: true); // everybody shares the hammer
        }
        if (!_burst && f.BurstReadyAt <= f.Time && f.Boss.HpFraction < 0.32f)
        {
            _burst = true;
            Plan(f, 0.5f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Burst)), certain: true);
        }
    }

    private void Plan(Fight f, float after, Action<Fight> act, bool certain = false)
    {
        if (certain || _rng.NextDouble() < Attention) _plans.Add((f.Time + after + (float)_rng.NextDouble() * 0.6f, act));
    }

    private void WatchCast(Fight f, Enemy e)
    {
        if (!e.Alive || e.Casting is null || _castsSeen.GetValueOrDefault(e.Id, -1f) == e.CastStartedAt) return;
        _castsSeen[e.Id] = e.CastStartedAt;
        if (e.Casting.Interruptible)
        {
            Plan(f, 0.7f, g =>
            {
                Raider? kicker = g.Raiders.Where(r => r.Alive && r.Role != Role.Healer && r.InterruptReadyAt <= g.Time)
                    .Where(r => r.Role == Role.Ranged || Vector2.Distance(r.Pos, e.Pos) < e.Reach + 2f)
                    .MaxBy(r => r.Def.Personality.Discipline);
                if (kicker is not null) g.Issue(new Order(kicker.Id, OrderKind.Interrupt, TargetId: e.Id));
            });
        }
        else if (e.Casting.Danger == Danger.TankHit && e.CastTargetId is string tank)
        {
            Plan(f, MathF.Max(0f, e.Casting.CastTime - 1.6f), g => g.Issue(new Order(tank, OrderKind.Defensive)));
        }
    }

    /// <summary>Marks that ask for one raider, or that open the boss up.</summary>
    private void WatchMark(Fight f, FightEvent e, string on)
    {
        // Early enough for a slow listener, late enough that the shortest defensive still holds.
        if (e.Text == "last_shot") Plan(f, MathF.Max(0f, e.Duration - 2.2f), g => g.Issue(new Order(on, OrderKind.Defensive)));
        else if (e.Text == "dazed" && on == f.Boss.Id && !_burst)
        {
            _burst = true;
            Plan(f, 0.5f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Burst)), certain: true);
        }
    }

    private void WatchZone(Fight f, Hazard? h)
    {
        if (h is null) return;
        if (h.Cover)
        {
            if (f.Hazards.Where(o => o.Cover && !o.Impacted).MinBy(o => o.Center.LengthSquared()) != h) return; // one rock for all, the most central
            Plan(f, 0.8f, g => { if (h.Radius > 0f) g.Issue(new Order(Groups.Everyone, OrderKind.Stack, h.Center + h.Direction * 3.6f)); });
        }
        else if (h.Dazzles) Plan(f, 0.6f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Shift, AheadOf(g, h))));
        else if (h.Aims is not null) Plan(f, 0.6f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Behind)));
        else if (h.SoulOf is not null) Plan(f, 0.8f, g => CatchSoul(g, h));
        else if (h.Soak && h.FollowId is string carrier) Plan(f, 0.8f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Stack, TargetId: carrier)));
        else if (h.Soak) Plan(f, 2f, g => FillSoak(g, h));
        else if (h.Spread && f.Hazards.Last(x => x.Spread) == h) Plan(f, 0.6f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Spread)));
    }

    /// <summary>Left or right: the way that keeps most of the raid in front of the beam.</summary>
    private static Vector2 AheadOf(Fight f, Hazard beam)
    {
        Vector2 raid = Vector2.Zero;
        foreach (Raider r in f.Raiders) if (r.Alive) raid += r.Pos - beam.Center;
        return Geometry.Rotate(Geometry.DirectionOr(raid, new Vector2(0, 1)), MathF.Sign(beam.TurnRate) * MathF.PI / 2f);
    }

    private static void CatchSoul(Fight f, Hazard soul)
    {
        Raider? near = f.Raiders.Where(r => r.Alive && r != soul.SoulOf && r.Id != f.Boss.TargetId).MinBy(r => Vector2.DistanceSquared(r.Pos, soul.Center));
        if (near is not null && f.Hazards.Contains(soul)) f.Issue(new Order(near.Id, OrderKind.Move, soul.Center));
    }

    private static void FillSoak(Fight f, Hazard h)
    {
        foreach (Raider r in f.Raiders.Where(r => r.Alive && r.Id != f.Boss.TargetId && !h.Contains(r.Pos))
                     .OrderBy(r => Vector2.DistanceSquared(r.Pos, h.Center)).Take(Math.Max(0, h.SoakNeeded - h.SoakersInside)))
        {
            f.Issue(new Order(r.Id, OrderKind.Move, h.Center));
        }
    }

    private static void CallAdds(Fight f)
    {
        Enemy? add = f.Enemies.Where(e => !e.IsBoss && e.Alive).MaxBy(e => e.Def.Abilities.Length);
        if (add is null) return;
        f.Issue(new Order(Groups.Ranged, OrderKind.Focus, TargetId: add.Id));
        f.Issue(new Order(Groups.Melee, OrderKind.Focus, TargetId: add.Id));
    }

    private float _dispelsAt;

    private void WatchHarm(Fight f)
    {
        if (f.Time < _dispelsAt || !f.Raiders.Exists(r => r.Alive && r.Auras.Exists(a => a.Def.Cleansable))) return;
        _dispelsAt = f.Time + 6f;
        Plan(f, 1f, g => g.Issue(new Order(Groups.Healers, OrderKind.Dispel)));
    }

    private void WatchTanks(Fight f)
    {
        if (f.Time < _swapPlannedUntil || f.Find(f.Boss.TargetId) is not Raider { Role: Role.Tank } holding) return;
        if (!holding.Auras.Any(a => a.Def.Harmful && a.Def.MaxStacks > 1 && a.Stacks >= 3)) return;
        _swapPlannedUntil = f.Time + 5f;
        Plan(f, 0.4f, g =>
        {
            Raider? fresh = g.Raiders.Where(r => r.Alive && r.Role == Role.Tank && r != holding && r.TauntReadyAt <= g.Time)
                .MinBy(r => r.Auras.Where(a => a.Def.Harmful).Sum(a => a.Stacks));
            if (fresh is not null) g.Issue(new Order(fresh.Id, OrderKind.Taunt));
        });
    }
}
