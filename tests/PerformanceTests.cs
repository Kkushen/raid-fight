using System.Diagnostics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

[CollectionDefinition("alone", DisableParallelization = true)]
public class Alone;

[Collection("alone")]
public class PerformanceTests(ITestOutputHelper output)
{
    [Fact]
    public void FortyRaidersAndTwelveAddsAreCheap()
    {
        var add = new EnemyDef("pest", "Pest", 1e7f) { Speed = 3f, MeleeDamage = 1f };
        foreach (EncounterDef original in Encounters.Raids)
        {
            // The real abilities and twelve adds that never die, against people who never die either.
            EncounterDef busy = original with
            {
                Boss = original.Boss with { Health = 1e8f },
                Phases = [new(2f, "") { OnEnter = [new Summon(add, 12)] }],
                EnrageAt = 1e6f,
            };
            RaiderDef[] raid = Roster.Generate(1, 40).Select(r => r with { MaxHp = 1e6f }).ToArray();
            Sim.Run(new Fight(1, busy, raid), until: 30f); // warm up

            var f = new Fight(2, busy, raid);
            foreach (Raider r in f.Raiders) r.Hp *= 0.4f; // so that healers never rest
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            int steps = 0, events = 0;
            double worst = 0;
            var all = Stopwatch.StartNew();
            while (f.Time < 120f)
            {
                double before = all.Elapsed.TotalMilliseconds;
                f.Step();
                worst = Math.Max(worst, all.Elapsed.TotalMilliseconds - before);
                steps++;
                events += f.Events.Count;
            }
            double average = all.Elapsed.TotalMilliseconds / steps;
            bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
            Assert.Equal(13, f.Enemies.Count(e => e.Alive && (e.IsBoss || e.Def == add)));
            Assert.All(f.Raiders, r => Assert.True(r.Alive));
            output.WriteLine($"{original.Id}: {average * 1000:0} us per step, worst {worst:0.00} ms, {bytes / steps} bytes and {events / (float)steps:0.0} events per step");
            Assert.True(events > steps * 4, "the raid is asleep");
            Assert.True(average < 0.3, $"{average} ms");
            long kept = f.Log.Count() * 48L; // the log stays until the fight is gone, so it is no work for the garbage collector
            Assert.True((bytes - kept) / steps < 1024);
        }
    }
}
