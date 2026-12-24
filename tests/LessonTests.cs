using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>The first boss, on which somebody learns to lead.</summary>
public class LessonTests(ITestOutputHelper output)
{
    /// <summary>Warns in time and kicks, as the fight teaches it. Nothing else.</summary>
    private static Action<Fight> Pupil()
    {
        var timers = new List<BossTimer>();
        return f =>
        {
            f.Upcoming(timers);
            foreach (BossTimer t in timers) if (t.At - f.Time is > 2f and < 5f) f.Call(t.Call);
            if (f.Boss.Casting is { Interruptible: true } && f.Time > f.Boss.CastStartedAt + 1.5f)
                foreach (Raider r in f.Raiders.Where(r => r.Alive && r.Role != Role.Healer && r.InterruptReadyAt <= f.Time).Take(1)) f.Issue(new Order(r.Id, OrderKind.Interrupt, TargetId: f.Boss.Id));
        };
    }

    [Fact]
    public void ListeningToTheLessonWinsIt()
    {
        int alone = 0, taught = 0;
        double time = 0, deaths = 0, idle = 0;
        const int seeds = 100;
        RaiderDef[] fresh = [.. Roster.Starting.Select(r => r with { Talents = [] })]; // this is everybody's first fight
        for (int seed = 0; seed < seeds; seed++)
        {
            Fight a = Sim.Run(new Fight(seed, Encounters.Brannoch, fresh)), b = Sim.Run(new Fight(seed, Encounters.Brannoch, fresh), Pupil());
            if (a.Won) alone++;
            if (b.Won) taught++;
            time += b.Time; idle += a.Raiders.Count(r => !r.Alive); deaths += b.Raiders.Count(r => !r.Alive);
        }
        string line = $"brannoch: {alone}% alone ({idle / seeds:0.0} down), {taught}% with the three calls ({deaths / seeds:0.0} down), {time / seeds:0} s";
        output.WriteLine(line);
        Assert.True(taught >= 95 && alone is >= 25 and <= 75 && time / seeds is > 120 and < 240, line);
    }

    [Fact]
    public void OneThingHappensAtATime()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            float last = -100f;
            var kinds = new List<string>();
            Sim.Run(new Fight(seed, Encounters.Brannoch, Roster.Starting), f =>
            {
                Assert.Null(f.Offer);
                Assert.True(f.Hazards.Count <= 1);
                foreach (FightEvent e in f.Events.Where(e => e.Kind == EventKind.CastStart && e.SourceId == f.Boss.Id))
                {
                    Assert.True(f.Time - last > 9f, $"{e.Text} came {f.Time - last:0.0} s after the one before");
                    last = f.Time;
                    if (!kinds.Contains(e.Text!)) kinds.Add(e.Text!);
                    Assert.True(kinds.Count <= f.Phase + 1, "one new thing for each part of the fight");
                }
            });
            Assert.Equal("boulder", kinds[0]);
        }
    }
}
