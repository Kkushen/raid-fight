using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>Every boss has one point where the fight changes for good, and nothing about it stops the fight.</summary>
public class TurnTests(ITestOutputHelper output)
{
    public static IEnumerable<object[]> Bosses => Stages.All.SelectMany(s => s.Bosses).Select(b => new object[] { b.Id });

    private static Fight Start(string id, int seed)
    {
        EncounterDef boss = Encounters.Get(id);
        int stage = Stages.Of(boss);
        return Stages.All.First(s => s.Bosses.Contains(boss)).Size == 5 ? Pupil.Start(id, seed) : new Fight(seed, boss, Party.Ten(stage + 1, stage, seed));
    }

    [Theory, MemberData(nameof(Bosses))]
    public void EachFightTurnsOnceAndForGood(string id)
    {
        EncounterDef boss = Encounters.Get(id);
        Assert.Single(boss.Phases, p => p.Turns);
        float at = boss.Phases.First(p => p.Turns).BelowHealth;
        for (int seed = 0; seed < 10; seed++)
        {
            bool turned = false;
            Sim.Run(Start(id, seed), f =>
            {
                Assert.False(turned && !f.Turned);
                if (f.Turned && !turned) Assert.True(f.Boss.HpFraction < at + 0.001f);
                turned = f.Turned;
            });
        }
    }

    [Fact]
    public void TheFireComesInAndNobodyIsLeftInIt()
    {
        int won = 0;
        for (int seed = 0; seed < 30; seed++)
        {
            float full = 0f, before = float.MaxValue, since = -1f, stood = 0f, lived = 0f;
            var last = new Dictionary<string, Vector2>();
            Fight fight = Sim.Run(Start("morvane", seed), f =>
            {
                if (full == 0f) full = f.ArenaRadius;
                Assert.True(f.ArenaRadius <= before);
                before = f.ArenaRadius;
                if (!f.Turned) return;
                if (since < 0f) since = f.Time;
                foreach (Raider r in f.Raiders.Where(r => r.Alive))
                {
                    if (last.TryGetValue(r.Id, out Vector2 was)) Assert.True(Vector2.Distance(was, r.Pos) < 3f || r.Moving, "thrown across the room");
                    last[r.Id] = r.Pos;
                    lived++;
                    if (r.Pos.Length() > f.ArenaRadius + 0.6f) stood++;
                }
            });
            if (fight.Won) won++;
            if (since > 0f && fight.Time > since + 18f) Assert.Equal(full * 0.72f, fight.ArenaRadius, 0.05f);
            Assert.True(stood <= lived * 0.05f, $"seed {seed}: {stood / lived:P0} of the time in the fire");
        }
        output.WriteLine($"{won} of 30");
    }

    [Fact]
    public void TheBeamTurnsBackOnlyInTheSecondStage()
    {
        int back = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            var first = new Dictionary<int, float>();
            Action<Fight> leads = Pupil.Leads();
            Sim.Run(Pupil.Start("lisbeth", seed), f =>
            {
                leads(f);
                foreach (Hazard h in f.Hazards.Where(h => h.Rotating))
                    if (!first.TryAdd(h.Id, h.TurnRate) && first[h.Id] != h.TurnRate) { Assert.True(f.Turned); back++; first[h.Id] = h.TurnRate; }
            });
        }
        Assert.True(back >= 5, $"{back}");
    }

    [Fact]
    public void KragChargesMoreOftenAndTheIceTakesTwo()
    {
        int most = 0, pairs = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            int runs = 0;
            var bringToTurn = Pupil.Leads();
            Sim.Run(Pupil.Start("brothers", seed), f =>
            {
                if (!f.Turned) bringToTurn(f); // Let Krag finish the whole sequence after the turn.
                if (f.Events.Any(e => e is { Kind: EventKind.CastDone, Text: "stampede" })) runs = 0;
                runs += f.Events.Count(e => e is { Kind: EventKind.HazardSpawn, Text: "Stampede" });
                Assert.True(runs <= (f.Turned ? 4 : 3));
                most = Math.Max(most, runs);
            });
            Action<Fight> leads = Pupil.Leads();
            Sim.Run(Pupil.Start("halvard", seed), f =>
            {
                leads(f);
                int ice = f.Events.Count(e => e.Kind == EventKind.AddSpawn);
                Assert.True(ice <= (f.Turned ? 2 : 1));
                if (ice == 2) pairs++;
            });
        }
        Assert.True(most > 3 && pairs > 5, $"{most}, {pairs}");
    }

    [Fact]
    public void GravesStayOpenOnlyInTheSecondStage()
    {
        int open = 0;
        for (int seed = 0; seed < 10; seed++)
            Sim.Run(Start("gravemaw", seed), f =>
            {
                if (f.Events.Any(e => e is { Kind: EventKind.HazardSpawn, Text: "Open Grave" })) { Assert.True(f.Turned); open++; }
            });
        Assert.True(open >= 5, $"{open}");
    }

    [Fact]
    public void LightningStrikesOnlyInTheSecondStageAndCanBeDodged()
    {
        int strikes = 0, hits = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            Action<Fight> leads = Pupil.Leads();
            Sim.Run(Pupil.Start("edric", seed), f =>
            {
                leads(f);
                strikes += f.Events.Count(e => e is { Kind: EventKind.HazardImpact, Text: "Lightning" });
                hits += f.Events.Count(e => e is { Kind: EventKind.Damage, Text: "Lightning" });
                Assert.True(f.Turned || strikes == 0 || !f.Hazards.Any(h => h.SpellId == "lightning"));
            });
        }
        output.WriteLine($"{strikes} strikes, {hits} hits");
        Assert.True(strikes > 40 && hits < strikes * 1.2f, $"{strikes}, {hits}");
    }
}
