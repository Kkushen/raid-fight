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
}
