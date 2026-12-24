using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>Every word of a leader costs rage. Whoever never stops shouting is not heard at all.</summary>
public class RageTests(ITestOutputHelper output)
{
    private static readonly SpellDef Slow = new("test_cast", "Test", School.Fire, 0.5f);
    private static readonly Zone Fire = new("fire", "Fire", School.Fire, HazardShape.Circle, 3f) { Count = 3, Delay = 2f, Damage = 1f };

    private static Fight Ready(float until = 5f, float boomAt = 200f) =>
        Sim.Run(new Fight(1, Sim.Boss(new BossAbility(Slow, boomAt, 1e6f) { OnFinish = [Fire] }), Sim.Raid(10, Sim.Average)), until: until);

    [Fact]
    public void WordsHeatUpAndSilenceCools()
    {
        Fight f = Ready();
        Assert.Equal(0f, f.Rage);
        f.Issue(new Order(Groups.Everyone, OrderKind.Stack, new Vector2(5, 5)));
        float hot = f.Rage;
        Assert.Equal(Temper.PriceOf(OrderKind.Stack), hot, 0.001f);
        Sim.Run(f, until: 5f + Temper.QuietFor - 0.2f);
        Assert.Equal(hot, f.Rage, 0.001f);
        Sim.Run(f, until: 5f + Temper.QuietFor + 4f);
        Assert.Equal(hot - 4f * Temper.CoolsBy, f.Rage, 0.01f);
        Sim.Run(f, until: 40f);
        Assert.Equal(0f, f.Rage);
    }

    [Fact]
    public void AWellTimedCallIsCheap()
    {
        float Costs(float ahead)
        {
            Fight f = Ready(20.5f - ahead, 20f);
            float said = f.PriceNow(CallKind.Dodge);
            f.Call(CallKind.Dodge);
            Assert.Equal(said, f.Rage, 0.001f);
            return f.Rage / Temper.PriceOf(CallKind.Dodge);
        }
        Assert.InRange(Costs(4f), Temper.WellTimed, Temper.WellTimed + 0.3f);
        Assert.InRange(Costs(14f), Temper.BadlyTimed - 0.3f, Temper.BadlyTimed);
    }

    [Fact]
    public void ManyNamesInOneBreathCostNoMoreThanTheWholeRaid()
    {
        Fight f = Ready();
        f.Issue(new Order(f.Raiders[0].Id, OrderKind.Move, new Vector2(5, 5)));
        Assert.Equal(Temper.PriceOf(OrderKind.Move) * Temper.OneRaider, f.Rage, 0.001f);
        foreach (Raider r in f.Raiders) f.Issue(new Order(r.Id, OrderKind.Move, new Vector2(5, 5)));
        Assert.Equal(Temper.PriceOf(OrderKind.Move), f.Rage, 0.001f);
    }

    [Fact]
    public void ShoutingWithoutAPauseEndsInSilence()
    {
        Fight f = Ready();
        var heard = new List<FightEvent>();
        for (int i = 0; i < 40 && f.SilentUntil <= 0f; i++)
        {
            f.Call((CallKind)(i % 5));
            heard.AddRange(f.Events.Where(e => e.Kind == EventKind.Overheated));
            Sim.Run(f, until: f.Time + 0.3f);
        }
        float back = f.SilentUntil;
        Assert.True(back > f.Time + 4f);
        Assert.Equal("raid", Assert.Single(heard).SourceId);
        Assert.False(f.Call(CallKind.Dodge));
        Assert.True(f.OrderReadyAt(OrderKind.Stack) == back && f.CallReadyAt(CallKind.Dodge) == back);
        float rage = f.Rage;
        f.Issue(new Order(Groups.Everyone, OrderKind.Stack, new Vector2(5, 5)));
        Assert.Equal(rage, f.Rage);
        Sim.Run(f, x => heard.AddRange(x.Events.Where(e => e.Kind == EventKind.Overheated)), back + 0.1f);
        Assert.Equal(0f, heard.Last().Amount);
        Assert.Equal(Temper.AfterSilence, f.Rage, 0.02f);
        Assert.True(f.Call(CallKind.Dodge));
    }

    [Fact]
    public void AnAngryLeaderIsHeardLaterAndNotByEverybody()
    {
        (int Followed, float After, int Ignored) Try(bool angry)
        {
            int followed = 0, ignored = 0;
            float after = 0f;
            for (int seed = 0; seed < 20; seed++)
            {
                var f = Sim.Run(new Fight(seed, Sim.Boss(), Sim.Raid(20, Sim.Average, seed)), until: 5f);
                if (angry) for (int i = 0; i < 3; i++) f.Issue(new Order(Groups.Everyone, new[] { OrderKind.HealUp, OrderKind.Calm, OrderKind.Spread }[i]));
                Assert.True(f.SilentUntil <= 0f);
                f.Issue(new Order(Groups.Everyone, OrderKind.Hold));
                ignored += f.Events.Count(e => e.Kind == EventKind.Ignored);
                Sim.Run(f, x =>
                {
                    foreach (FightEvent e in x.Events) if (e is { Kind: EventKind.OrderFollowed, Text: "Hold" }) { followed++; after += x.Time - 5f; }
                }, 10f);
            }
            return (followed, after / followed, ignored);
        }
        var calm = Try(false); var angry = Try(true);
        output.WriteLine($"calm {calm}, angry {angry}");
        Assert.True(calm.Followed == 400 && calm.Ignored == 0);
        Assert.True(angry.Followed is > 200 and < 390 && angry.Ignored > 0 && angry.After > calm.After * 1.2f);
    }

    [Fact]
    public void TheCoLeaderHasTheirOwn()
    {
        var f = new Fight(4, Encounters.Morvane, Roster.Generate(4, 10)) { CoLeader = new(0.95f, 0f, 0.3f, CallKind.Dodge, CallKind.Dodge) { Cool = 1.5f } };
        float most = 0f;
        Sim.Run(f, x => most = MathF.Max(most, x.CoLeaderRage), 90f);
        Assert.True(most > 0.1f);
        Assert.Equal(0f, f.Rage);
    }
}
