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

    [Theory, InlineData(5), InlineData(40)]
    public void StackGathersThemWithoutPilingUpAndThenTheyGoHome(int size)
    {
        Fight f = Calm(size);
        var before = f.Raiders.Select(r => r.Pos).ToArray();
        var point = new Vector2(6, 8);
        f.Issue(new Order(Groups.Everyone, OrderKind.Stack, point));
        Sim.Run(f, until: 11f);
        foreach (Raider r in f.Raiders.Where(r => r.Id != f.Boss.TargetId)) Assert.True(Vector2.Distance(r.Pos, point) < 4.6f, $"{r.Name} is at {r.Pos}");
        Assert.True(f.Raiders.Average(r => NearestNeighbour(f, r)) > 0.6f);
        Assert.Equal(0f, Vector2.Distance(f.Get(f.Boss.TargetId!).Pos, before[f.Get(f.Boss.TargetId!).Index]), 1.5f); // the tank holds the boss

        Sim.Run(f, until: 24f);
        Assert.True(f.Raiders.Average(r => Vector2.Distance(r.Pos, before[r.Index])) < 2.5f);
    }

    [Fact]
    public void StackingOnAMarkedRaiderCatchesNearlyEverybody()
    {
        Zone mark = Encounters.Ysolde.Boss.Abilities.SelectMany(a => a.OnFinish).OfType<Zone>().First(z => z.Id == "shared_winter");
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
}
