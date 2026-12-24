using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>Nobody runs back across the room when a mechanic is over.</summary>
public class StayTests(ITestOutputHelper output)
{
    private static bool Close(Raider r) => r.Role is Role.Tank or Role.Melee || r.Class.UpClose;

    /// <summary>How far each raider is from where they stood at one moment, some seconds later.</summary>
    private static (Fight Fight, Vector2[] Then) Gathered(Vector2 at, OrderKind kind, float until)
    {
        Fight f = Sim.Run(new Fight(2, Sim.Boss(), Sim.Raid(10, Sim.Average)), until: 6f);
        f.Issue(new Order(Groups.Everyone, kind, at));
        Sim.Run(f, until: until);
        return (f, [.. f.Raiders.Select(r => r.Pos)]);
    }

    [Theory, InlineData(OrderKind.Stack), InlineData(OrderKind.Spread)]
    public void RangedAndHealersStayWhereAnOrderBroughtThem(OrderKind kind)
    {
        (Fight f, Vector2[] then) = Gathered(new Vector2(-9, 8), kind, 13f);
        Sim.Run(f, until: 30f);
        for (int i = 0; i < then.Length; i++)
        {
            Raider r = f.Raiders[i];
            if (Close(r)) continue;
            Assert.True(Vector2.Distance(then[i], r.Pos) < 4f, $"{r.Id} went {Vector2.Distance(then[i], r.Pos)} m");
        }
    }

    [Fact]
    public void AfterAStackTheyLoosenUpALittle()
    {
        float Nearest(Fight f) => f.Raiders.Where(r => !Close(r)).Average(r => f.Raiders.Where(o => o != r).Min(o => Vector2.Distance(o.Pos, r.Pos)));
        (Fight f, _) = Gathered(new Vector2(-9, 8), OrderKind.Stack, 13f);
        float tight = Nearest(f);
        Sim.Run(f, until: 25f);
        output.WriteLine($"{tight} m apart, then {Nearest(f)}");
        Assert.True(Nearest(f) > tight + 0.3f);
    }

    [Fact]
    public void MeleeComeBackByTheShortestWay()
    {
        (Fight f, Vector2[] then) = Gathered(new Vector2(-9, 8), OrderKind.Stack, 12f);
        Sim.Run(f, until: 25f);
        for (int i = 0; i < then.Length; i++)
        {
            Raider r = f.Raiders[i];
            if (r.Role != Role.Melee) continue;
            Assert.True(Vector2.Distance(r.Pos, f.Boss.Pos) < f.Boss.Reach + 1.5f, $"{r.Id} is not back");
            float needed = Vector2.Distance(then[i], f.Boss.Pos) - f.Boss.Reach;
            Assert.True(Vector2.Distance(then[i], r.Pos) < needed + 5f, $"{r.Id} went {Vector2.Distance(then[i], r.Pos)} m for {needed}");
        }
    }

    [Fact]
    public void SoakersStayNearTheSoak()
    {
        var soak = new Zone("soak", "Soak", School.Holy, HazardShape.Circle, 3f) { Soak = true, Delay = 7f, Damage = 5f };
        int soaked = 0;
        for (int seed = 0; seed < 10; seed++)
        {
            var f = new Fight(seed, Sim.Boss(new BossAbility(new SpellDef("test_cast", "Test", School.Holy, 0.5f), 5f, 1e6f) { OnFinish = [soak] }), Sim.Raid(10, Sim.Average, seed));
            Sim.Run(f, until: 6.5f);
            Hazard h = f.Hazards.First(h => h.Soak);
            Raider[] sent = [.. f.Raiders.Where(r => !Close(r) && Vector2.Distance(h.Center, f.Boss.Pos) is > 8f and < 17f).Take(3)];
            foreach (Raider r in sent) f.Issue(new Order(r.Id, OrderKind.Move, h.Center));
            Sim.Run(f, until: 25f);
            foreach (Raider r in sent) Assert.True(Vector2.Distance(r.Pos, h.Center) < 5.5f, $"{seed} {r.Id} is {Vector2.Distance(r.Pos, h.Center)} m away");
            soaked += sent.Length;
        }
        Assert.True(soaked > 0);
    }

    [Fact]
    public void HomeStillBringsThemHome()
    {
        (Fight f, _) = Gathered(new Vector2(-9, 8), OrderKind.Stack, 18f);
        Fight plain = Sim.Run(new Fight(2, Sim.Boss(), Sim.Raid(10, Sim.Average)), until: 6f);
        f.Issue(new Order(Groups.Everyone, OrderKind.Home));
        Sim.Run(f, until: 30f);
        for (int i = 0; i < f.Raiders.Count; i++) if (!Close(f.Raiders[i])) Assert.True(Vector2.Distance(f.Raiders[i].Pos, plain.Raiders[i].Pos) < 4f);
    }

    [Theory, InlineData(false), InlineData(true)]
    public void APlacedTankComesBackToTheirSpot(bool stack)
    {
        // Fire right under the tank, or everybody called together somewhere else: then back to where the player put them.
        var fire = new Zone("fire", "Fire", School.Fire, HazardShape.Circle, 3.4f) { Target = TargetRule.CurrentTank, Delay = 3f, Lasts = 3f, Damage = 5f, Burn = 2f };
        int dodged = 0;
        for (int seed = 0; seed < 10; seed++)
        {
            var f = Sim.Run(new Fight(seed, Sim.Boss(new BossAbility(new SpellDef("test_cast", "Test", School.Fire, 0.5f), 18f, 1e6f) { OnFinish = [fire] }), Sim.Raid(5, Sim.Average, seed)), until: 5f);
            Raider tank = f.Get(f.Boss.TargetId!);
            var spot = new Vector2(-6, 5);
            f.Issue(new Order(tank.Id, OrderKind.Move, spot));
            Sim.Run(f, until: 17f);
            Assert.True(Vector2.Distance(tank.Pos, spot) < 1.5f, $"{seed}: never got there, {tank.Pos}");
            if (stack) f.Issue(new Order(tank.Id, OrderKind.Stack, new Vector2(6, 5)));
            float away = 0f;
            Sim.Run(f, x => away = MathF.Max(away, Vector2.Distance(tank.Pos, spot)), 40f);
            if (away > 2.5f) dodged++;
            Assert.Equal(tank.Id, f.Boss.TargetId);
            Assert.True(Vector2.Distance(tank.Pos, spot) < 1.5f, $"{seed}: is at {tank.Pos}");
        }
        output.WriteLine($"{dodged} of 10 left the spot for a while");
        Assert.True(dodged > 5);
    }
}
