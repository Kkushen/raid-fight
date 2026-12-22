using System.Numerics;
using RaidFight.Sim;

namespace Tests;

/// <summary>
/// A believable raid leader: reacts about a second late, forgets roughly one call in five, and only uses
/// what the player can see and order. The same script plays every boss at every size.
/// </summary>
public sealed class Leader(int seed)
{
    private const double Attention = 0.8;

    private readonly Random _rng = new(seed * 31 + 7);
    private readonly List<(float At, Action<Fight> Do)> _plans = new();
    private readonly Dictionary<string, float> _castsSeen = new();
    private float _swapPlannedUntil;
    private bool _burst;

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
            else if (e.Kind == EventKind.AddSpawn && f.Events.First(x => x.Kind == EventKind.AddSpawn) == e) Plan(f, 1.2f, g => CallAdds(g));
        }
        WatchTanks(f);
        if (!_burst && f.Boss.HpFraction < 0.32f)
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

    private void WatchZone(Fight f, Hazard? h)
    {
        if (h is null) return;
        if (h.Soak && h.FollowId is string carrier) Plan(f, 0.8f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Stack, TargetId: carrier)));
        else if (h.Soak) Plan(f, 2f, g => FillSoak(g, h));
        else if (h.Spread && f.Hazards.Last(x => x.Spread) == h) Plan(f, 0.6f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Spread)));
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
