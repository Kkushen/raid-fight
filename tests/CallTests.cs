using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>A word at the right moment helps. The same word at the wrong moment does not.</summary>
public class CallTests(ITestOutputHelper output)
{
    [Fact]
    public void GreedyCastersRiskFinishingOneSpellBeforeSpreading()
    {
        static float Follow(float greed)
        {
            RaiderDef mage = Roster.Starting.Single(r => r.Class == "pyromancer");
            var f = new Fight(7, Sim.Boss(), [mage with { Personality = Sim.Sharp with { Greed = greed, Discipline = 1f } }]);
            Raider r = f.Raiders.Single();
            while (f.Time < 30 && !(r.Casting != null && r.CastEndsAt - f.Time is > 0.72f and < 0.8f)) f.Step();
            Assert.NotNull(r.Casting);
            float end = r.CastEndsAt;
            f.Issue(new Order(r.Id, OrderKind.Spread));
            while (f.Time < end + 1f)
            {
                f.Step();
                if (f.Events.Any(e => e.Kind == EventKind.OrderFollowed)) return f.Time - end;
            }
            throw new InvalidOperationException("The caster never spread.");
        }

        Assert.True(Follow(0.2f) < 0f);
        Assert.InRange(Follow(1f), 0f, Fight.Dt * 1.1f);
    }

    private static BossAbility At(float time, params Piece[] finish) => new(new SpellDef("test_cast", "Test Cast", School.Fire, 0.5f), time, 1e6f) { OnFinish = finish };
    private static readonly Zone Fire = new("fire", "Fire", School.Fire, HazardShape.Circle, 3.4f) { Count = 9, Delay = 2f, Lasts = 3f, Damage = 12f, Burn = 6f };

    /// <summary>Total avoidable damage over many fights, with a call so many seconds ahead of the fire, or none.</summary>
    private static float Burnt(float? ahead, Personality p)
    {
        float sum = 0;
        for (int seed = 0; seed < 60; seed++)
        {
            bool called = false;
            var f = new Fight(seed, Sim.Boss(At(20f, Fire)), Sim.Raid(20, p, seed));
            Sim.Run(f, x => { if (!called && ahead is float a && x.Time >= 20.5f - a) called = x.Call(CallKind.Dodge); }, 30f);
            sum += f.Raiders.Sum(r => r.AvoidableTaken);
        }
        return sum;
    }

    [Fact]
    public void ACallInTheWindowSavesThemAndABadlyTimedOneDoesNot()
    {
        float none = Burnt(null, Sim.Average), good = Burnt(5f, Sim.Average), late = Burnt(0.2f, Sim.Average), early = Burnt(14f, Sim.Average);
        output.WriteLine($"none {none:0}, 14 s ahead {early:0}, 5 s ahead {good:0}, 0.2 s ahead {late:0}");
        Assert.True(good < none * 0.75f);
        Assert.True(late > good && late <= none * 1.15f); // shouting for nothing makes it no better
        Assert.Equal(none, early, none * 0.1f);
    }

    [Fact]
    public void TheDisciplinedListenBetterAndStressDeafens()
    {
        var f = new Fight(1, Sim.Boss(), Sim.Raid(5, Sim.Average));
        Raider r = f.Raiders[0];
        float calm = f.Listens(r);
        r.Stress = 1f;
        Assert.True(f.Listens(r) < calm);
        Assert.True(new Fight(1, Sim.Boss(), Sim.Raid(5, Sim.Sharp)).Listens(new Fight(1, Sim.Boss(), Sim.Raid(5, Sim.Sharp)).Raiders[0]) > calm);
        var loud = new Fight(1, Sim.Boss(), Sim.Raid(5, Sim.Average)) { Voice = new Voice(Cool: 0.5f, Power: 1.2f) };
        Assert.True(loud.Listens(loud.Raiders[0]) > calm);
    }

    [Fact]
    public void EveryRaidHasItsBestMoment()
    {
        Fight With(Personality p) => new(1, Sim.Boss(), Sim.Raid(5, p));
        Fight sharp = With(Sim.Sharp), sloppy = With(Sim.Sloppy);
        output.WriteLine($"best: sharp {sharp.BestAhead()} s, average {With(Sim.Average).BestAhead()} s, sloppy {sloppy.BestAhead()} s");
        Assert.True(sharp.BestAhead() + 1.5f < sloppy.BestAhead()); // the slow need it sooner
        foreach (Fight f in new[] { sharp, sloppy, With(Sim.Average) })
        {
            float best = f.BestAhead();
            Assert.True(f.Readiness(best) > 0.95f);
            Assert.True(f.Readiness(best - 1f) > f.Readiness(best - 2.5f) && f.Readiness(best + 1f) > f.Readiness(best + 3f));
            Assert.True(f.Readiness(0f) < 0.3f && f.Readiness(14f) < 0.1f);
        }
        Assert.True(sharp.Readiness(sharp.BestAhead() + 3f) > sloppy.Readiness(sloppy.BestAhead() + 3f)); // and forget it sooner
    }

    [Fact]
    public void ACallSaysHowWellItWasTimed()
    {
        float Verdict(float ahead)
        {
            var f = new Fight(1, Sim.Boss(At(20f, Fire)), Sim.Raid(5, Sim.Average));
            Sim.Run(f, until: 20.5f - ahead);
            f.Call(CallKind.Dodge);
            FightEvent e = f.Events.First(e => e.Kind == EventKind.Called);
            Assert.InRange(e.Duration, ahead - 0.6f, ahead + 0.6f);
            return e.Amount;
        }
        Assert.True(Verdict(4f) > 0.9f && Verdict(12f) < 0.2f && Verdict(0.7f) < 0.4f);
    }

    [Fact]
    public void ACoLeaderCallsWithoutTakingThePlayersTurn()
    {
        int Heard(LeadSkill? who)
        {
            int calls = 0;
            var f = new Fight(4, Morvane.Boss, Roster.Generate(4, 10)) { CoLeader = who };
            Sim.Run(f, x =>
            {
                foreach (FightEvent e in x.Events.Where(e => e.Kind == EventKind.Called)) { calls++; Assert.Equal("coleader", e.SourceId); }
                foreach (CallKind k in Enum.GetValues<CallKind>()) Assert.Equal(0f, x.CallReadyAt(k));
            }, 90f);
            return calls;
        }
        int none = Heard(null), poor = Heard(new(0.3f, 1.5f, 3f, CallKind.Kick, CallKind.Dodge)), good = Heard(new(0.95f, 0f, 0.3f, CallKind.Kick, CallKind.Gather));
        output.WriteLine($"{none}, {poor}, {good}");
        Assert.Equal(0, none);
        Assert.True(good > poor && poor > 0);
    }

    [Fact]
    public void BracingSoftensBlowsAndPushes()
    {
        (float Lost, float Flown) Try(bool call)
        {
            float lost = 0, flown = 0;
            var f = new Fight(3, Sim.Boss(At(8f, new Repel(8f), new HitRaid("Boom", School.Storm, 12f))), Sim.Raid(10, Sim.Average));
            Sim.Run(f, x =>
            {
                if (call && x.Time >= 4f) { x.Call(CallKind.Brace); call = false; }
                foreach (FightEvent e in x.Events)
                {
                    if (e.Kind == EventKind.Knockback) flown += e.Amount;
                    if (e.Kind == EventKind.Damage && e.Text == "Boom") lost += e.Amount;
                }
            }, 10f);
            return (lost, flown);
        }
        var (plain, far) = Try(false);
        var (braced, near) = Try(true);
        Assert.True(plain > 0 && braced < plain * 0.85f, $"{braced} of {plain}");
        Assert.True(near < far * 0.75f);
    }

    [Theory, MemberData(nameof(Sim.Bosses), MemberType = typeof(Sim))]
    public void TimersTellTheTruth(string id)
    {
        // Whatever the timer promises less than two seconds ahead happens within a moment of it, and never early.
        var f = new Fight(5, Encounters.Get(id), Roster.Generate(5, 20));
        var timers = new List<BossTimer>();
        var leader = new Leader(5);
        var promised = new Dictionary<string, float>();
        int kept = 0;
        while (!f.Over && f.Time < 120f)
        {
            f.Step();
            leader.Lead(f);
            foreach (FightEvent e in f.Events)
            {
                if (e.Kind != EventKind.CastStart || e.SourceId != "boss" || !promised.TryGetValue(e.Text!, out float at)) continue;
                Assert.True(at < f.Time + 1.6f + 1.9f, $"{e.Text} came at {f.Time}, promised for {at}");
                kept++;
            }
            f.Upcoming(timers);
            promised.Clear();
            for (int i = timers.Count - 1; i >= 0; i--) promised[timers[i].SpellId] = timers[i].At;
            for (int i = 1; i < timers.Count; i++) Assert.True(timers[i].At >= timers[i - 1].At);
        }
        Assert.True(kept >= 5, $"only {kept}");
    }

    [Theory, MemberData(nameof(Sim.Bosses), MemberType = typeof(Sim))]
    public void GoodCallsWinFights(string id)
    {
        int plain = 0, called = 0;
        const int seeds = 100;
        Parallel.For(0, seeds, seed =>
        {
            if (Sim.Run(new Fight(seed, Encounters.Get(id), Roster.Generate(seed, 20))).Won) Interlocked.Increment(ref plain);
            var timers = new List<BossTimer>();
            Fight f = Sim.Run(new Fight(seed, Encounters.Get(id), Roster.Generate(seed, 20)), x =>
            {
                x.Upcoming(timers);
                foreach (BossTimer t in timers) if (t.At - x.Time is > 3f and < 6f) x.Call(t.Call);
            });
            if (f.Won) Interlocked.Increment(ref called);
        });
        output.WriteLine($"{id}: {plain}% without a word, {called}% with well timed calls alone");
        Assert.True(called > plain + 5, $"{id}: {plain} to {called}");
    }
}
