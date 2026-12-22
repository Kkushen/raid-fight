using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

public class FightTests(ITestOutputHelper output)
{
    private static Fight New(int seed, Func<RaiderDef, RaiderDef>? change = null) =>
        new(seed, Roster.Starting.Select(change ?? (r => r)));

    private static Fight Run(Fight f, Action<Fight>? each = null)
    {
        while (!f.Over && f.Time < 400f) { f.Step(); each?.Invoke(f); }
        return f;
    }

    /// <summary>A plain, attentive raid leader: calls the kick and sends damage onto adds.</summary>
    private static Action<Fight> Leader()
    {
        var called = new HashSet<float>();
        var switched = new HashSet<string>();
        return f =>
        {
            if (f.Boss.Casting == Encounter.Scorch && f.Time - f.Boss.CastStartedAt > 0.7f && called.Add(f.Boss.CastStartedAt))
            {
                Raider? kicker = f.Raiders.Where(r => r.Alive && r.Role != Role.Healer && r.InterruptReadyAt <= f.Time)
                    .OrderByDescending(r => r.Def.Personality.Discipline).FirstOrDefault();
                if (kicker is not null) f.Issue(new Order(kicker.Id, OrderKind.Interrupt));
            }
            foreach (Enemy add in f.Enemies.Where(e => !e.IsBoss && e.Alive && switched.Add(e.Id)))
                foreach (Raider r in f.Raiders.Where(r => r.Role is Role.Ranged or Role.Melee))
                    f.Issue(new Order(r.Id, OrderKind.Focus, TargetId: add.Id));
        };
    }

    [Fact]
    public void SameSeedAndOrdersReplayIdentically()
    {
        string Trace()
        {
            var log = new System.Text.StringBuilder();
            Run(New(7), f => { if (f.Events.Count > 0) log.AppendJoin('|', f.Events); if (MathF.Abs(f.Time - 5f) < 0.01f) f.Issue(new Order("cruella", OrderKind.Move, new Vector2(8, 8))); });
            return log.ToString();
        }
        Assert.Equal(Trace(), Trace());
    }

    [Fact]
    public void EveryFightEndsAndStaysValid()
    {
        for (int seed = 0; seed < 60; seed++)
        {
            Fight f = Run(New(seed), f =>
            {
                foreach (Raider r in f.Raiders)
                {
                    Assert.InRange(r.Hp, 0f, r.MaxHp);
                    Assert.True(r.Pos.Length() <= Fight.ArenaRadius + 0.01f);
                    Assert.False(r.Moving && r.Casting is not null, $"{r.Name} casts while running");
                }
            });
            Assert.True(f.Over, $"seed {seed} never ended");
        }
    }

    [Fact]
    public void GoodLeadershipWinsFightsThatAutopilotLoses()
    {
        int auto = 0, led = 0; float time = 0f;
        for (int seed = 0; seed < 200; seed++)
        {
            if (Run(New(seed)).Won) auto++;
            Fight f = Run(New(seed), Leader());
            if (f.Won) led++;
            time += f.Time;
        }
        output.WriteLine($"autopilot {auto}/200, led {led}/200, average {time / 200:0}s");
        Assert.True(led >= auto + 40, $"orders barely matter: {led} vs {auto}");
        Assert.InRange(led, 90, 190);
    }

    [Fact]
    public void PersonalityShowsUpInTheFire()
    {
        float Avoidable(Personality p) => Enumerable.Range(0, 80)
            .Sum(s => Run(New(s, r => r with { Personality = p })).Raiders.Sum(r => r.AvoidableTaken));
        float sharp = Avoidable(new(0.95f, 0.1f, 0.95f, 0.9f)), sloppy = Avoidable(new(0.1f, 0.95f, 0.1f, 0.3f));
        output.WriteLine($"avoidable damage: sharp {sharp:0}, sloppy {sloppy:0}");
        Assert.True(sloppy > sharp * 2f);
    }

    [Fact]
    public void OrdersAreFollowedAfterAPersonalDelay()
    {
        float Delay(string id)
        {
            Fight f = New(3);
            f.Issue(new Order(id, OrderKind.Defensive));
            while (f.Time < 5f) { f.Step(); if (f.Events.Any(e => e.Kind == EventKind.Defensive && e.SourceId == id)) return f.Time; }
            return float.MaxValue;
        }
        Assert.True(Delay("varedan") < Delay("cruella"));
        Assert.True(Delay("cruella") < 1.5f);
    }

    [Fact]
    public void MoveOrderPutsThemThere()
    {
        Fight f = New(5);
        var spot = new Vector2(-9, 9);
        f.Issue(new Order("yolofant", OrderKind.Move, spot));
        bool arrived = false;
        while (f.Time < 6f) { f.Step(); arrived |= Vector2.Distance(f.Raiders[4].Pos, spot) < 0.5f; }
        Assert.True(arrived);
    }

    [Fact]
    public void HealerCannotInterrupt()
    {
        Fight f = New(1);
        while (f.Boss.Casting != Encounter.Scorch && !f.Over) f.Step();
        f.Issue(new Order("mythmaster", OrderKind.Interrupt));
        for (int i = 0; i < 30; i++) { f.Step(); Assert.DoesNotContain(f.Events, e => e.Kind == EventKind.Interrupted && e.SourceId == "mythmaster"); }
    }
}
