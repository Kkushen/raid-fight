using System.Numerics;
using RaidFight.Sim;

namespace Tests;

/// <summary>
/// Somebody who does what the briefing says, about a second late: warns in time, kicks, and gives the one order that
/// each mechanic wants.
/// </summary>
public static class Pupil
{
    /// <summary>The five as the stage of this boss expects them: its level, and the gear of the stage before.</summary>
    public static Fight Start(string id, int seed)
    {
        EncounterDef boss = Encounters.Get(id);
        int stage = Stages.Of(boss);
        return new Fight(seed, boss, Party.Five(stage, stage - 1, seed));
    }

    /// <summary>With forgets, the calls and orders that answer this spell never come.</summary>
    public static Action<Fight> Leads(string? forgets = null)
    {
        var timers = new List<BossTimer>();
        var said = new Dictionary<CallKind, float>();
        var due = new List<(float At, Action<Fight> Do)>();
        return f =>
        {
            f.Upcoming(timers);
            foreach (BossTimer t in timers) if (t.SpellId != forgets && t.At - f.Time is > 2f and < 5f && f.Time > said.GetValueOrDefault(t.Call, -9f) + 5f && f.Call(t.Call)) said[t.Call] = f.Time;
            if (f.Boss.Casting is { Interruptible: true } kick && kick.Id != forgets && f.Time > f.Boss.CastStartedAt + 1.5f)
                foreach (Raider r in f.Raiders.Where(r => r.Alive && r.Role != Role.Healer && r.InterruptReadyAt <= f.Time).Take(1)) f.Issue(new Order(r.Id, OrderKind.Interrupt, TargetId: f.Boss.Id));
            if (f.Boss.FindAura("dazed") is not null && f.Time >= f.BurstReadyAt) f.Issue(new Order(Groups.Everyone, OrderKind.Burst));
            if (f.Offer is { Id: "last_toll" } && f.Time > f.Boss.CastStartedAt + 1.5f && forgets != "last_toll") f.Choose(1);
            foreach (FightEvent e in f.Events)
            {
                if (e is { Kind: EventKind.AuraApplied, Text: "last_shot" } && forgets != "four_shots") due.Add((f.Time + e.Duration - 1.8f, g => g.Issue(new Order(e.TargetId!, OrderKind.Defensive))));
                if (e is { Kind: EventKind.AuraApplied, Text: "hunted" } && forgets != "blood_scent") due.Add((f.Time + 1f, g => g.Issue(new Order(g.Raiders.First(r => r.Role == Role.Tank).Id, OrderKind.Taunt, TargetId: g.Boss.Id))));
                if (e.Kind == EventKind.Death && forgets != "cold_coffin" && f.Find(e.SourceId) is Enemy { Def.Id: "coffin" } && f.Enemies.Find(o => o is { Alive: true, Def.Id: "coffin" }) is Enemy other)
                    due.Add((f.Time + 0.8f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Focus, TargetId: other.Id)))); // and now the second one
                if (e.Kind == EventKind.AddSpawn && forgets != "the_pack") due.Add((f.Time + 1.2f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Focus, TargetId: e.SourceId))));
                if (e.Kind != EventKind.HazardSpawn && !(e.Kind == EventKind.Phase && e.HazardId >= 0) || f.Hazards.Find(h => h.Id == e.HazardId) is not Hazard zone || zone.SpellId == forgets) continue;
                if (zone.SpellId == "soul_harvest") due.Add((f.Time + 1f, g =>
                {
                    Raider? near = g.Raiders.Where(r => r.Alive && r.Id != e.TargetId && r.Role != Role.Tank).MinBy(r => Vector2.Distance(r.Pos, zone.Center));
                    if (near is not null && g.Hazards.Contains(zone)) g.Issue(new Order(near.Id, OrderKind.Move, zone.Center));
                }));
                else if (zone.SpellId == "planted_blade") due.Add((f.Time + 1.5f, g => g.Issue(new Order(Groups.Everyone, OrderKind.DragBoss, g.ClearOf(zone)))));
                else if (zone.SpellId == "stampede") due.Add((f.Time + 1f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Behind))));
                else if (zone.Rotating) due.Add((f.Time + 1f, g =>
                {
                    Vector2 raid = g.Raiders.Where(r => r.Alive).Aggregate(Vector2.Zero, (sum, r) => sum + r.Pos - zone.Center);
                    g.Issue(new Order(Groups.Everyone, OrderKind.Shift, Geometry.Rotate(raid, MathF.Sign(zone.TurnRate) * MathF.PI / 2f)));
                }));
                else if (zone.Spread) due.Add((f.Time + 1f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Spread))));
                else if (zone.Cover && f.Hazards.Where(o => o.Cover && !o.Impacted).MinBy(o => o.Center.LengthSquared()) == zone) due.Add((f.Time + 1f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Stack, zone.Center + zone.Direction * 3.6f))));
                else if (zone is { Soak: true, Cover: false, FollowId: string on }) due.Add((f.Time + 1f, g => g.Issue(new Order(Groups.Everyone, OrderKind.Stack, TargetId: on))));
            }
            foreach (var plan in due.Where(d => d.At <= f.Time).ToArray()) { due.Remove(plan); plan.Do(f); }
        };
    }
}
