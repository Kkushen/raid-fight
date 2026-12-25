using System.Numerics;
using RaidFight.Sim;

namespace Tests;

public class OrderTests
{
    private static Fight Calm(int size, int seed = 1, Personality? p = null) => Sim.Run(new Fight(seed, Sim.Boss(), Sim.Raid(size, p ?? Sim.Average)), until: 5f);

    private static float NearestNeighbour(Fight f, Raider r) =>
        f.Raiders.Where(o => o != r && o.Alive).Min(o => Vector2.Distance(o.Pos, r.Pos));

    [Theory, InlineData(5), InlineData(10), InlineData(20), InlineData(40)]
    public void SpreadGivesEverybodyRoom(int size)
    {
        Fight f = Calm(size);
        f.Issue(new Order(Groups.Everyone, OrderKind.Spread));
        Sim.Run(f, until: 9.5f);
        Raider[] free = f.Raiders.Where(r => r.Id != f.Boss.TargetId).ToArray();
        Assert.True(free.Average(r => NearestNeighbour(f, r)) > 3.5f);
        Assert.True(free.Count(r => NearestNeighbour(f, r) < 2.5f) <= size / 10 + 1);
    }

    /// <summary>Marks differ in size. Whoever spreads because of a big one needs more room than usual.</summary>
    [Fact]
    public void SpreadLeavesTheRoomThatTheMarksNeed()
    {
        const float reach = 5.6f;
        var mark = new Zone("mark", "Mark", School.Frost, HazardShape.Circle, reach) { Place = Place.Carried, Count = 3, Delay = 7f, Damage = 1f };
        Fight f = Sim.Run(new Fight(1, Sim.Boss(Sim.Once(mark)), Sim.Raid(10, Sim.Average)), until: 2.5f);
        Assert.Contains(f.Hazards, h => h.Spread);
        f.Issue(new Order(Groups.Everyone, OrderKind.Spread));
        Sim.Run(f, until: 8f);
        Raider[] free = f.Raiders.Where(r => r.Id != f.Boss.TargetId).ToArray();
        Assert.True(free.Average(r => free.Where(o => o != r).Min(o => Vector2.Distance(o.Pos, r.Pos))) > reach);
    }

    [Theory, InlineData(5), InlineData(40)]
    public void StackGathersThemWithoutPilingUpAndThenTheyStay(int size)
    {
        Fight f = Calm(size);
        var before = f.Raiders.Select(r => r.Pos).ToArray();
        var point = new Vector2(6, 8);
        f.Issue(new Order(Groups.Everyone, OrderKind.Stack, point));
        Sim.Run(f, until: 11f);
        foreach (Raider r in f.Raiders.Where(r => r.Id != f.Boss.TargetId)) Assert.True(Vector2.Distance(r.Pos, point) < 4.6f, $"{r.Name} is at {r.Pos}");
        Assert.True(f.Raiders.Average(r => NearestNeighbour(f, r)) > 0.6f);
        Raider tank = f.Get(f.Boss.TargetId!);
        Assert.True(Vector2.Distance(tank.Pos, before[tank.Index]) < 3f, $"the tank left for {tank.Pos}"); // he stays with the boss

        var then = f.Raiders.Select(r => r.Pos).ToArray();
        Sim.Run(f, until: 24f);
        Assert.True(f.Raiders.Where(r => r.Role is (Role.Healer or Role.Ranged) && !r.Class.UpClose).Average(r => Vector2.Distance(r.Pos, then[r.Index])) < 3f);
    }

    [Fact]
    public void StackingOnAMarkedRaiderCatchesNearlyEverybody()
    {
        Zone mark = Ysolde.Boss.Boss.Abilities.SelectMany(a => a.OnFinish).OfType<Zone>().First(z => z.Id == "shared_winter");
        for (int seed = 0; seed < 10; seed++)
        {
            int inside = -1;
            bool called = false;
            Sim.Run(new Fight(seed, Sim.Boss(Sim.Once(mark)), Sim.Raid(40, Sim.Average, seed)), f =>
            {
                if (!called && f.Hazards.Count > 0)
                {
                    called = true;
                    f.Issue(new Order(Groups.Everyone, OrderKind.Stack, TargetId: f.Hazards[0].FollowId));
                }
                foreach (FightEvent e in f.Events) if (e.Kind == EventKind.Soaked) inside = (int)e.Amount;
            }, 12f);
            Assert.InRange(inside, 36, 40);
        }
    }

    [Fact]
    public void BurstHastensEverybodyOnce()
    {
        Fight f = Calm(10);
        f.Issue(new Order(Groups.Everyone, OrderKind.Burst));
        Sim.Run(f, until: 7f);
        Assert.All(f.Raiders, r => Assert.NotNull(r.FindAura("bloodlust")));
        Assert.True(f.BurstUntil > f.Time && f.BurstReadyAt > f.Time + 100f);

        Sim.Run(f, until: 40f);
        Assert.All(f.Raiders, r => Assert.Null(r.FindAura("bloodlust")));
        f.Issue(new Order(Groups.Everyone, OrderKind.Burst));
        Sim.Run(f, until: 43f);
        Assert.All(f.Raiders, r => Assert.Null(r.FindAura("bloodlust")));
    }

    [Fact]
    public void TauntMovesTheBossToTheOtherTankAndOnlyTanksCan()
    {
        Fight f = Calm(10);
        string holding = f.Boss.TargetId!;
        Raider other = f.Raiders.First(r => r.Role == Role.Tank && r.Id != holding), ranged = f.Raiders.First(r => r.Role == Role.Ranged);
        f.Issue(new Order(ranged.Id, OrderKind.Taunt));
        Sim.Run(f, until: 7f);
        Assert.Equal(holding, f.Boss.TargetId);
        f.Issue(new Order(other.Id, OrderKind.Taunt));
        Sim.Run(f, until: 9f);
        Assert.Equal(other.Id, f.Boss.TargetId);
    }

    [Fact]
    public void GroupOrdersReachOnlyThatGroup()
    {
        Fight f = Calm(20);
        var followed = new HashSet<string>();
        f.Issue(new Order(Groups.Healers, OrderKind.Defensive));
        f.Issue(new Order(Groups.Party(2), OrderKind.Defensive));
        Sim.Run(f, x => { foreach (FightEvent e in x.Events) if (e.Kind == EventKind.OrderFollowed) followed.Add(e.SourceId); }, 7f);
        Assert.Equal(f.Raiders.Where(r => r.Role == Role.Healer || r.Index is >= 5 and < 10).Select(r => r.Id).Order(), followed.Order());
    }

    [Fact]
    public void UndisciplinedRaidersReactLater()
    {
        float LastToMove(Personality p)
        {
            Fight f = Calm(10, p: p);
            float last = 0f;
            f.Issue(new Order(Groups.Everyone, OrderKind.Spread));
            Sim.Run(f, x => { if (x.Events.Any(e => e.Kind == EventKind.OrderFollowed)) last = x.Time; }, 9f);
            return last;
        }
        Assert.True(LastToMove(Sim.Sharp) + 0.4f < LastToMove(Sim.Sloppy));
    }

    [Fact]
    public void NonsenseIsIgnored()
    {
        Fight f = Calm(5);
        foreach (OrderKind kind in Enum.GetValues<OrderKind>())
        {
            f.Issue(new Order("nobody", kind));
            f.Issue(new Order("@whatever", kind));
            f.Issue(new Order("boss", kind, TargetId: "nobody"));
            f.Issue(new Order(f.Raiders[1].Id, kind, new Vector2(1e6f, -1e6f), "nobody"));
        }
        Sim.Run(f, x => Assert.All(x.Raiders, r => Assert.True(r.Pos.Length() <= x.ArenaRadius + 0.01f)), 20f);
    }

    /// <summary>The tank stays where the player put him, dodges when he has to, and comes back to that place.</summary>
    [Fact]
    public void TheTankStaysWhereHeIsPut()
    {
        for (int seed = 0; seed < 10; seed++)
        {
            var post = new Vector2(-7, 5);
            var zone = new Zone("fire", "Fire", School.Fire, HazardShape.Circle, 4f) { Target = TargetRule.CurrentTank, Delay = 3f, Damage = 5f };
            var ability = new BossAbility(new SpellDef("fire", "Fire", School.Fire, 1f), 16f, 1000f) { Target = TargetRule.CurrentTank, OnFinish = [zone] };
            var f = new Fight(seed, Sim.Boss(ability), Sim.Raid(5, Sim.Average, seed));
            Sim.Run(f, until: 4f);
            Raider tank = f.Get(f.Boss.TargetId!);
            f.Issue(new Order(tank.Id, OrderKind.Move, post));
            Sim.Run(f, until: 12f);
            float dodged = 0f;
            Sim.Run(f, g =>
            {
                if (g.Time < 16f) Assert.True(Vector2.Distance(tank.Pos, post) < 2f, $"at {tank.Pos}");
                dodged = MathF.Max(dodged, Vector2.Distance(tank.Pos, post));
            }, 28f);
            Assert.True(dodged > 2f);
            Assert.True(Vector2.Distance(tank.Pos, post) < 2f && Vector2.Distance(f.Boss.Pos, post) < f.Boss.Reach + 1f, $"{tank.Pos}, boss at {f.Boss.Pos}");
        }
    }
}
