using System.Collections.Concurrent;
using System.Numerics;
using RaidFight.Sim;
using Xunit;
using Xunit.Abstractions;

namespace Tests;

/// <summary>Whoever runs gets somewhere: around rocks, past fires, and wherever the player sends them.</summary>
public class StuckTests(ITestOutputHelper output)
{
    public static IEnumerable<object[]> Bosses => Encounters.All.Select(b => new object[] { b.Id });

    /// <summary>Runs on the spot for three seconds, by raider or enemy. With wild orders, half of them right onto a rock.</summary>
    private static List<string> Stuck(string id, int seed, bool wild)
    {
        const int look = 60; // steps
        EncounterDef boss = Encounters.Get(id);
        var f = new Fight(seed, boss, Stages.Of(boss) > 5 ? Party.Ten(8, 5, seed) : Party.Five(6, 5, seed));
        var leader = new Leader(seed);
        var rng = new Random(seed);
        var ran = new Dictionary<string, List<Vector2>>();
        var stuck = new List<string>();
        float next = 5f;
        while (!f.Over && f.Time < 200f)
        {
            f.Step();
            leader.Lead(f);
            if (wild && f.Time > next)
            {
                next = f.Time + 4f + rng.NextSingle() * 5f;
                Hazard[] rocks = [.. f.Hazards.Where(h => h is { Rock: true, Impacted: true })];
                Vector2 at = rocks.Length > 0 && rng.Next(2) == 0 ? rocks[rng.Next(rocks.Length)].Center + new Vector2(rng.NextSingle() - 0.5f, rng.NextSingle() - 0.5f) * 3f
                    : Geometry.Rotate(new Vector2(0, rng.NextSingle() * f.ArenaRadius), rng.NextSingle() * MathF.Tau);
                f.Issue(rng.Next(4) switch
                {
                    0 => new Order(f.Raiders[rng.Next(f.Raiders.Count)].Id, OrderKind.Move, at),
                    1 => new Order(Groups.Ranged, OrderKind.Move, at),
                    2 => new Order(Groups.Everyone, OrderKind.Stack, at),
                    _ => new Order(Groups.Everyone, OrderKind.DragBoss, at),
                });
            }
            foreach (Unit u in f.Raiders.Concat<Unit>(f.Enemies))
            {
                if (!ran.TryGetValue(u.Id, out List<Vector2>? way)) ran[u.Id] = way = [];
                if (!u.Alive || !u.Moving) { way.Clear(); continue; }
                way.Add(u.Pos);
                if (way.Count < look) continue;
                if (way.Max(p => Vector2.Distance(p, way[0])) < 1f) stuck.Add($"{id} {seed}: {u.Name} at {u.Pos:0.0} after {f.Time:0} s");
                way.Clear();
            }
        }
        return stuck;
    }

    [Theory, MemberData(nameof(Bosses))]
    public void NobodyRunsOnTheSpot(string id)
    {
        var all = new ConcurrentBag<string>();
        int seeds = id == "gorrum" ? 100 : 30; // he is the one with the rocks
        Parallel.For(0, seeds * 2, i => { foreach (string s in Stuck(id, i / 2, wild: i % 2 == 1)) all.Add(s); });
        foreach (string s in all) output.WriteLine(s);
        Assert.Empty(all);
    }

    /// <summary>Three times about within a second, on the run: they cannot decide which way to go. It looked like shaking.</summary>
    [Theory, InlineData("lisbeth"), InlineData("ysolde"), InlineData("gravemaw"), InlineData("voltharax")]
    public void NobodyRunsToAndFro(string id)
    {
        const int seeds = 30;
        EncounterDef boss = Encounters.Get(id);
        int stage = Stages.Of(boss), shaking = 0;
        double minutes = 0;
        object gate = new();
        Parallel.For(0, seeds, seed =>
        {
            var f = new Fight(seed, boss, Encounters.IsRaid(boss) ? Party.Ten(stage, stage - 1, seed) : Party.AnyFive(stage, stage - 1, seed));
            var leader = new Leader(seed);
            var was = new Dictionary<string, Vector2>();
            var way = new Dictionary<string, (Vector2 Way, float At)>();
            var turns = new Dictionary<string, List<float>>();
            int times = 0;
            double walked = 0;
            while (!f.Over && f.Time < 400f)
            {
                f.Step();
                leader.Lead(f);
                foreach (Raider r in f.Raiders)
                {
                    if (!r.Alive || !f.Engaged) { was.Remove(r.Id); continue; }
                    walked += 0.05 / 60;
                    if (was.TryGetValue(r.Id, out Vector2 from) && Vector2.Distance(from, r.Pos) is > 0.05f and < 0.6f)
                    {
                        Vector2 now = Vector2.Normalize(r.Pos - from);
                        if (way.TryGetValue(r.Id, out var before) && f.Time - before.At < 0.6f && Vector2.Dot(before.Way, now) < -0.3f)
                        {
                            if (!turns.TryGetValue(r.Id, out var at)) turns[r.Id] = at = [];
                            at.RemoveAll(t => t < f.Time - 1f);
                            at.Add(f.Time);
                            if (at.Count >= 3) { times++; at.Clear(); }
                        }
                        way[r.Id] = (now, f.Time);
                    }
                    was[r.Id] = r.Pos;
                }
            }
            lock (gate) (shaking, minutes) = (shaking + times, minutes + walked);
        });
        output.WriteLine($"{id}: {shaking} times in {minutes:0} minutes of all raiders together");
        Assert.True(shaking / minutes < 0.2, $"{id}: {shaking} times in {minutes:0} minutes"); // it was 0.4 to 1.2, and is below 0.1
    }
}
