using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>What the raid bosses, Grenna and Nettle add: ice, fire that feeds, graves, a chain, a hunt, thorns.</summary>
public class RaidMoveTests(ITestOutputHelper output)
{
    private static Fight Ten(EncounterDef boss, int seed, int stage) => new(seed, boss, Party.Ten(stage, stage - 1, seed));

    /// <summary>Plays with the Autopilot and looks at every step. Returns how many of the fights were won.</summary>
    private static int Watch(EncounterDef boss, int stage, int seeds, Action<Fight> each, bool led = true)
    {
        int won = 0;
        for (int seed = 0; seed < seeds; seed++)
        {
            var leader = new Leader(seed);
            if (Sim.Run(Ten(boss, seed, stage), f => { if (led) leader.Lead(f); each(f); }).Won) won++;
        }
        return won;
    }

    [Fact]
    public void NobodyKicksHerThroughTheIce()
    {
        int casts = 0, broken = 0, kicked = 0, sung = 0;
        Watch(Ysolde.Boss, 7, 40, f =>
        {
            bool hymn = f.Boss.Casting?.Id == "last_hymn";
            if (hymn && f.Boss.Shield > 0f) Assert.False(f.Boss.CanStop);
            foreach (FightEvent e in f.Events)
            {
                if (e is { Kind: EventKind.CastStart, Text: "last_hymn" }) casts++;
                if (e is { Kind: EventKind.CastDone, Text: "last_hymn" }) sung++;
                if (e is { Kind: EventKind.Phase } && e.Text!.StartsWith("The ice")) broken++;
                if (e is { Kind: EventKind.Interrupted, Text: "Hymn of the Hall" }) { kicked++; Assert.Equal(0f, f.Boss.Shield); }
            }
        });
        output.WriteLine($"{casts} hymns: ice broken {broken}, kicked {kicked}, sung {sung}");
        Assert.True(casts > 30 && broken > casts * 0.5f && kicked > casts * 0.35f && sung > 0);
    }

    [Fact]
    public void GearDecidesWhetherTheIceBreaksInTime()
    {
        int Sung(int level, int gear)
        {
            int sung = 0, casts = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var leader = new Leader(seed);
                Sim.Run(new Fight(seed, Ysolde.Boss, Party.Ten(level, gear, seed)), f =>
                {
                    leader.Lead(f);
                    casts += f.Events.Count(e => e is { Kind: EventKind.CastStart, Text: "last_hymn" });
                    sung += f.Events.Count(e => e is { Kind: EventKind.CastDone, Text: "last_hymn" });
                });
            }
            return sung * 100 / Math.Max(1, casts);
        }
        int due = Sung(7, 6), ahead = Sung(9, 8);
        output.WriteLine($"she finishes {due}% of her hymns, and {ahead}% against better gear");
        Assert.True(ahead < due);
    }

    [Fact]
    public void FireFeedsHimUntilHeIsDraggedAway()
    {
        float Fed(bool told)
        {
            float stacks = 0f, time = 0f;
            Watch(Morvane.Boss, 6, 40, f =>
            {
                time += Fight.Dt;
                stacks += Fight.Dt * (f.Boss.FindAura("stoked")?.Stacks ?? 0);
            }, told);
            return stacks / time;
        }
        float alone = Fed(false), led = Fed(true);
        output.WriteLine($"stoked on average {alone:0.00} times alone, {led:0.00} when the tank is told");
        Assert.True(alone > 0.5f && led < alone * 0.75f);
    }

    [Fact]
    public void AnEmptyGraveLetsSomebodyOut()
    {
        int empty = 0, full = 0;
        Watch(Gravemaw.Boss, 8, 30, f =>
        {
            int short_ = 0;
            foreach (FightEvent e in f.Events.Where(e => e is { Kind: EventKind.Soaked, Text: "grave_pact" })) { if (e.Amount < 2) short_++; else full++; }
            empty += short_;
            if (short_ > 0) Assert.True(f.Events.Count(e => e.Kind == EventKind.AddSpawn) >= short_);
            else if (f.Events.Any(e => e is { Kind: EventKind.Soaked })) Assert.DoesNotContain(f.Events, e => e.Kind == EventKind.AddSpawn);
        });
        output.WriteLine($"{full} graves filled, {empty} not");
        Assert.True(empty > 5 && full > empty);
    }

    [Fact]
    public void EnoughHandsOnTheChainBringHerDown()
    {
        int pulled = 0, missed = 0;
        Watch(Voltharax.Boss, 9, 40, f =>
        {
            foreach (FightEvent e in f.Events.Where(e => e is { Kind: EventKind.Soaked, Text: "harpoon" }))
            {
                if (!f.Boss.Alive) continue; // she can die in the same step
                bool down = f.Boss.FindAura("dazed") is not null;
                Assert.Equal(e.Amount >= 4, down);
                if (down) pulled++; else missed++;
            }
        });
        output.WriteLine($"pulled down {pulled} times, missed {missed}");
        Assert.True(pulled > missed && missed > 0);
    }

    [Fact]
    public void ATauntEndsTheHunt()
    {
        (int Hunts, float Lasted) Hunts(bool told)
        {
            int hunts = 0;
            float lasted = 0f;
            for (int seed = 0; seed < 60; seed++)
            {
                Action<Fight> lead = Pupil.Leads(told ? null : "blood_scent");
                Sim.Run(Pupil.Start("ashka", seed), f =>
                {
                    lead(f);
                    foreach (FightEvent e in f.Events.Where(e => e is { Kind: EventKind.AuraApplied, Text: "hunted" }))
                    {
                        hunts++;
                        Raider prey = f.Get(e.TargetId!);
                        Assert.All(f.Raiders.Where(r => r.Alive && r.Role != Role.Tank), r => Assert.True(prey.HpFraction <= r.HpFraction + 0.15f));
                    }
                    if (f.Raiders.Any(r => r.Alive && r.FindAura("hunted") is not null)) lasted += Fight.Dt;
                });
            }
            return (hunts, lasted / hunts);
        }
        var (many, told) = Hunts(true);
        var (more, alone) = Hunts(false);
        output.WriteLine($"she hunts for {told:0.0} s ({many}), and {alone:0.0} s ({more}) when nobody says a word");
        Assert.True(many > 30 && told < 3.5f && alone > told + 0.8f);
    }

    [Fact]
    public void ThornsGrowWhereASeedBurst()
    {
        int grown = 0;
        float hurt = 0f;
        for (int seed = 0; seed < 20; seed++)
        {
            Action<Fight> lead = Pupil.Leads();
            Sim.Run(Pupil.Start("nettle", seed), f =>
            {
                lead(f);
                foreach (FightEvent e in f.Events.Where(e => e is { Kind: EventKind.HazardSpawn, Text: "Thorns" }))
                {
                    grown++;
                    Vector2 at = f.Hazards.Find(h => h.Id == e.HazardId)!.Center;
                    Assert.True(f.Raiders.Any(r => Vector2.Distance(r.Pos, at) < 1f));
                }
                Assert.True(f.Hazards.Count(h => h.SpellId == "thorns") <= 4);
                hurt += f.Events.Where(e => e is { Kind: EventKind.Damage, Text: "Thorns" }).Sum(e => e.Amount);
            });
        }
        output.WriteLine($"{grown} patches, {hurt / 20f:0} damage a fight");
        Assert.True(grown > 60);
    }
}
