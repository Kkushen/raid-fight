using RaidFight.Sim;
using Xunit;
using Xunit.Abstractions;

namespace Tests;

/// <summary>Good raiders and bad ones: the difference comes from how they play, never from a bonus.</summary>
public class QualityTests(ITestOutputHelper output)
{
    /// <summary>Damage a second and avoidable damage taken of one raider with these habits. All else is equal.</summary>
    private static (float Damage, float Burnt) Play(string who, float rotation, float footwork)
    {
        var all = Enumerable.Range(0, 120).AsParallel().Select(seed =>
        {
            var f = new Fight(seed, Encounters.Get(seed % 3 == 0 ? "gorrum" : seed % 3 == 1 ? "ordane" : "halvard"), Roster.Starting.Select(r => r with
            {
                Power = 1.25f, Personality = Sim.Average with { Rotation = r.Id == who ? rotation : 0.6f, Footwork = r.Id == who ? footwork : 0.6f },
            }));
            var leader = new Leader(seed);
            while (!f.Over && f.Time < 400f) { f.Step(); leader.Lead(f); }
            return (Damage: f.Get(who).DamageDone, Burnt: f.Get(who).AvoidableTaken, f.Time);
        }).ToArray();
        return (all.Sum(a => a.Damage) / all.Sum(a => a.Time), all.Average(a => a.Burnt));
    }

    [Theory, InlineData("wurstbrot"), InlineData("cruella"), InlineData("yolofant")]
    public void BadPlayersDoLessDamage(string who)
    {
        float usual = Play(who, 0.6f, 0.6f).Damage, bad = Play(who, 0.3f, 0.3f).Damage, good = Play(who, 0.9f, 0.9f).Damage, clumsy = Play(who, 0.6f, 0.2f).Damage;
        output.WriteLine($"{who}: bad {bad / usual:0%}, only bad feet {clumsy / usual:0%}, good {good / usual:0%} of the usual damage");
        Assert.True(bad < 0.85f * usual && clumsy < 0.97f * usual && good > 1.02f * usual);
    }

    /// <summary>Bad feet show as shuffling at the boss. Nobody runs away from him and back for no reason one can see.</summary>
    [Fact]
    public void WeakMeleeStayAtTheBossWhenNothingDrivesThemAway()
    {
        int left = 0, shuffled = 0;
        float calm = 0f;
        for (int seed = 0; seed < 40; seed++)
        {
            var f = new Fight(seed, Encounters.Get(seed % 2 == 0 ? "brannoch" : "lisbeth"), Roster.Starting.Select(r => r.Id != "wurstbrot" ? r
                : r with { Class = "reaver", Talents = [], Personality = Sim.Average with { Rotation = 0.3f, Footwork = 0.3f } }));
            var leader = new Leader(seed);
            Raider weak = f.Get("wurstbrot");
            bool near = false, moved = false;
            float quietSince = 0f;
            while (!f.Over && f.Time < 200f)
            {
                f.Step();
                leader.Lead(f);
                if (f.Hazards.Count > 0 || f.Boss.Moving || f.Enemies.Count(e => e.Alive) > 1 || !weak.Alive) quietSince = f.Time;
                bool here = System.Numerics.Vector2.Distance(weak.Pos, f.Boss.Pos) <= f.Boss.Reach + 1.3f;
                if (f.Time > quietSince + 5f)
                {
                    calm += Fight.Dt;
                    if (near && !here) left++;
                    if (weak.Moving && !moved) shuffled++;
                }
                (near, moved) = (here, weak.Moving);
            }
        }
        output.WriteLine($"in {calm:0} quiet seconds they shuffled {shuffled} times and left {left} times");
        Assert.True(calm > 300f && shuffled > calm / 20f && left <= 2);
    }

    [Fact]
    public void AFreshGuildAlreadyShowsWhoIsGood()
    {
        Guild g = Guild.FoundFive("Us", 1);
        Assert.Equal((0, 2), (Guild.TierOf(g.Find("wurstbrot")!.Def), Guild.TierOf(g.Find("cruella")!.Def)));
        var done = Enumerable.Range(0, 60).AsParallel().Select(seed =>
        {
            Fight f = Guild.FoundFive("Us", seed).Begin(Brannoch.Boss, seed);
            var leader = new Leader(seed);
            while (!f.Over && f.Time < 400f) { f.Step(); leader.Lead(f); }
            return (Weak: f.Get("wurstbrot").DamageDone, Star: f.Get("cruella").DamageDone, Best: f.Raiders.Max(r => r.DamageDone));
        }).ToArray();
        output.WriteLine($"the weak one does {done.Sum(d => d.Weak) / done.Sum(d => d.Star):0%} of the star's damage, and is on top {done.Count(d => d.Weak == d.Best)} times in 60");
        Assert.True(done.Sum(d => d.Weak) < 0.8f * done.Sum(d => d.Star) && done.Count(d => d.Weak == d.Best) <= 3);
    }

    [Fact]
    public void ThePoolHasFewStarsAndTheyCostALot()
    {
        Guild g = Guild.FoundFive("Us", 1);
        Member[] pool = [.. g.Pool];
        double Share(int tier) => pool.Count(m => Guild.TierOf(m.Def) == tier) / (double)pool.Length;
        double Fee(int tier) => pool.Where(m => Guild.TierOf(m.Def) == tier).Average(Prices.ForHiring);
        output.WriteLine(string.Join(", ", Enumerable.Range(0, 3).Select(t => $"{Guild.Tiers[t]}: {Share(t):0%} for {Fee(t):0} gold")));
        Assert.InRange(Share(0), 0.2, 0.45);
        Assert.InRange(Share(2), 0.1, 0.3);
        Assert.True(Fee(1) > 1.5 * Fee(0) && Fee(2) > 3 * Fee(0));
    }

    [Fact]
    public void HabitsAreSavedAndOldSavesGetThem()
    {
        Guild g = Guild.FoundFive("Us", 2);
        string save = g.Save();
        Assert.Equal(g.Pool.Select(m => m.Def.Personality), Guild.Load(save).Pool.Select(m => m.Def.Personality));
        string old = System.Text.RegularExpressions.Regex.Replace(save, "\"(Rotation|Footwork)\": ?[0-9.E-]+,?", "").Replace(",}", "}");
        Assert.DoesNotContain("Footwork", old);
        Guild a = Guild.Load(old), b = Guild.Load(old);
        Assert.Equal(0.7f, a.Find("mythmaster")!.Def.Personality.Rotation);
        Assert.Equal(a.Pool.Select(m => m.Def.Personality), b.Pool.Select(m => m.Def.Personality));
        Assert.True(a.Pool.Select(m => m.Def.Personality.Rotation).Distinct().Count() > 50);
    }

    [Fact]
    public void StarsWaitAWhileOnTheBoard()
    {
        Guild g = Guild.FoundFive("Us", 3);
        for (int n = 0; n < 40; n++)
        {
            string[] waiting = [.. g.Applicants.Where(a => a.Stays > 1).Select(a => a.Id)];
            EncounterDef easy = Brannoch.Boss with { Tuning = [.. Brannoch.Boss.Tuning.Select(t => t with { Health = t.Health * 0.01f })] };
            if (!g.Finish(Sim.Run(g.Begin(easy, n))).Won) continue;
            Assert.All(waiting, id => Assert.Contains(g.Applicants, a => a.Id == id));
            Assert.Equal(Guild.OnTheBoard, g.Applicants.Count);
        }
    }
}
