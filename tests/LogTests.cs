using RaidFight.Sim;

namespace Tests;

/// <summary>The log has to say the same as the meter, only in more detail.</summary>
public class LogTests
{
    private static Fight Played(string boss, int size, int seed)
    {
        var fight = new Fight(seed, Encounters.Get(boss), (size == 5 ? Roster.Starting : Roster.Generate(seed, size)).Select(r => r with { Stats = new Stats { Crit = 20 } }));
        var leader = new Leader(seed);
        return Sim.Run(fight, leader.Lead);
    }

    [Theory]
    [InlineData("ashka", 5), InlineData("morvane", 10), InlineData("ysolde", 20), InlineData("gravemaw", 20), InlineData("voltharax", 20)]
    public void ItAddsUpToTheMeter(string boss, int size)
    {
        Fight f = Played(boss, size, 7);
        foreach (Raider r in f.Raiders)
        {
            foreach ((LogKind kind, float all) in new[] { (LogKind.Damage, r.DamageDone), (LogKind.Healing, r.HealingDone), (LogKind.Taken, r.DamageTaken) })
            {
                float near = 0.5f + all * 0.001f;
                Assert.Equal(all, f.Sums(kind, r.Id, LogSplit.Ability).Sum(s => s.Amount), near);
                Assert.Equal(all, f.Sums(kind, r.Id, LogSplit.Other).Sum(s => s.Amount), near);
                Assert.Equal(all, f.Sums(kind, null, LogSplit.Raider).FirstOrDefault(s => s.Key == r.Id)?.Amount ?? 0f, near);
                Assert.Equal(all, f.Flow(kind, r.Id).Sum(), near);
            }
            Assert.Equal(r.AvoidableTaken, f.Sums(LogKind.Taken, r.Id, LogSplit.Ability).Sum(s => s.Wasted), 0.5f + r.AvoidableTaken * 0.001f);
        }
        Assert.Contains(f.Log, l => l.Kind == LogKind.Healing && l.Wasted > 0f);
        Assert.Contains(f.Log, l => l.Critical);
    }

    [Fact]
    public void APartOfTheFightCanBeLookedAt()
    {
        Fight f = Played("morvane", 10, 7);
        float half = f.Time / 2, all = f.Sums(LogKind.Damage, null, LogSplit.Ability).Sum(s => s.Amount);
        float first = f.Sums(LogKind.Damage, null, LogSplit.Ability, 0f, half).Sum(s => s.Amount), rest = f.Sums(LogKind.Damage, null, LogSplit.Ability, MathF.BitIncrement(half)).Sum(s => s.Amount);
        Assert.InRange(first, all * 0.1f, all * 0.9f);
        Assert.Equal(all, first + rest, all * 0.001f);
    }

    [Fact]
    public void CastsStandBesideWhatTheyDid()
    {
        Fight f = Played("morvane", 10, 7);
        List<LogSum> sums = f.Sums(LogKind.Damage, null, LogSplit.Ability);
        Assert.Contains(sums, s => s.Casts > 0 && s.Hits > 0);
        Assert.All(sums, s => Assert.True(s.Hits > 0 && s.Criticals <= s.Hits && s.Largest <= s.Amount));
        Assert.NotEmpty(f.Sums(LogKind.Casts, null, LogSplit.Ability));
    }

    [Fact]
    public void LookingChangesNothing()
    {
        int plain = Sim.Fingerprint(new Fight(5, Encounters.Get("morvane"), Roster.Generate(5, 10)), 60f);
        var watched = new Fight(5, Encounters.Get("morvane"), Roster.Generate(5, 10));
        int seen = Sim.Fingerprint(watched, 30f);
        watched.Sums(LogKind.Damage, null, LogSplit.Other);
        watched.Flow(LogKind.Taken, null);
        Assert.NotEqual(plain, seen); // only half as long
        Assert.Equal(new Fight(5, Encounters.Get("morvane"), Roster.Generate(5, 10)).RunTo(60f), watched.RunTo(60f));
    }
}

file static class Further
{
    public static (float, float) RunTo(this Fight f, float until) { Sim.Run(f, null, until); return (f.Boss.Hp, f.Raiders.Sum(r => r.Hp)); }
}
