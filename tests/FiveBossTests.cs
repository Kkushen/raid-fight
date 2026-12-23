using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>The bosses for five: what holds for all of them, then what each one teaches.</summary>
public class FiveBossTests(ITestOutputHelper output)
{
    public static IEnumerable<object[]> Bosses => FiveBosses.All.Skip(1).Select(e => new object[] { e.Id });

    private sealed record Score(int Wins, float Seconds, float Down);

    private static Score Play(string id, int seeds, Func<Action<Fight>?> lead)
    {
        Fight[] fights = Enumerable.Range(0, seeds).AsParallel().Select(seed => Sim.Run(Pupil.Start(id, seed), lead())).ToArray();
        Assert.All(fights, f => Assert.True(f.Over));
        return new(fights.Count(f => f.Won) * 100 / seeds, fights.Average(f => f.Time), (float)fights.Average(f => f.Raiders.Count(r => !r.Alive)));
    }

    [Theory, MemberData(nameof(Bosses))]
    public void ListeningToTheBriefingWinsIt(string id)
    {
        Score alone = Play(id, 200, () => null), taught = Play(id, 200, () => Pupil.Leads());
        string line = $"{id}: {alone.Wins}% alone ({alone.Down:0.0} down, {alone.Seconds:0} s), {taught.Wins}% led ({taught.Down:0.0} down, {taught.Seconds:0} s)";
        output.WriteLine(line);
        Assert.True(taught.Wins >= 88 && alone.Wins is >= 15 and <= 80 && taught.Seconds is > 120 and < 240, line);
    }

    [Theory, MemberData(nameof(Bosses))]
    public void OneThingHappensAtATime(string id)
    {
        for (int seed = 0; seed < 20; seed++)
        {
            float last = -100f;
            Sim.Run(Pupil.Start(id, seed), f =>
            {
                Assert.Null(f.Offer);
                foreach (FightEvent e in f.Events.Where(e => e.Kind == EventKind.CastStart && e.SourceId == f.Boss.Id))
                {
                    Assert.True(f.Time - last > 9f, $"{e.Text} came {f.Time - last:0.0} s after the one before");
                    last = f.Time;
                }
            });
        }
    }

    [Theory, MemberData(nameof(Bosses))]
    public void ItIsExplainedAndItDropsSomething(string id)
    {
        EncounterDef boss = Encounters.Get(id);
        Assert.NotEmpty(boss.Teaches);
        Assert.All(boss.Teaches, t => Assert.Equal(t.Answer, Fight.CallFor(boss.Boss.Abilities.First(a => a.Spell.Id == t.SpellId))));
        MainStat[] five = [.. Roster.Starting.Select(r => Loot.MainOf(r.Class, r.Role))];
        for (int seed = 0; seed < 50; seed++) Assert.Equal(2, Loot.Drop(boss, five, new Random(seed)).Count);
    }

    // ---- Ashka --------------------------------------------------------------------------------------

    [Fact]
    public void ThePackHuntsOneRaiderAndNotTheTank()
    {
        for (int seed = 0; seed < 20; seed++)
            Sim.Run(Pupil.Start("ashka", seed), f =>
            {
                string?[] prey = [.. f.Enemies.Where(e => !e.IsBoss && e.Alive && f.Find(e.TargetId) is { Alive: true }).Select(e => e.TargetId).Distinct()];
                Assert.True(prey.Length <= 1);
                if (prey.Length == 1 && f.Raiders.Any(r => r.Alive && r.Role != Role.Tank)) Assert.NotEqual(Role.Tank, f.Raiders.First(r => r.Id == prey[0]).Role);
            });
    }

    [Fact]
    public void SwitchingIsWhatAshkaTeaches()
    {
        Score all = Play("ashka", 200, () => Pupil.Leads()), deaf = Play("ashka", 200, () => Pupil.Leads(forgets: "the_pack"));
        output.WriteLine($"with the switch {all}, without {deaf}");
        Assert.True(deaf.Wins <= all.Wins - 10 && deaf.Down > all.Down);
    }

    [Fact]
    public void ShePouncesOntoTheRing()
    {
        int landed = 0;
        Vector2 ring = default;
        Sim.Run(Pupil.Start("ashka", 1), f =>
        {
            foreach (FightEvent e in f.Events)
            {
                if (e.Kind == EventKind.HazardSpawn) ring = f.Hazards.Find(h => h.Id == e.HazardId)!.Center;
                if (e.Kind != EventKind.HazardImpact) continue;
                Assert.True(Vector2.Distance(f.Boss.Pos, ring) < 0.6f);
                landed++;
            }
        });
        Assert.True(landed > 2);
    }
}
