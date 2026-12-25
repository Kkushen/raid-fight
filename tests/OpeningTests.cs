using System.Numerics;
using RaidFight.Sim;

namespace Tests;

/// <summary>Before the pull people stand where the player puts them, and whoever comes too close starts it.</summary>
public class OpeningTests
{
    private static Fight Waiting(int size = 10, int seed = 1) =>
        Sim.Run(new Fight(seed, Sim.Boss(), Sim.Raid(size, Sim.Average, seed), waits: true), until: 6f);

    [Theory, InlineData(Role.Tank), InlineData(Role.Melee), InlineData(Role.Ranged), InlineData(Role.Healer)]
    public void EverybodyStaysWhereTheyArePut(Role role)
    {
        Fight f = Waiting();
        Raider r = f.Raiders.First(r => r.Role == role);
        var spot = new Vector2(-11, 7);
        f.Issue(new Order(r.Id, OrderKind.Move, spot));
        Sim.Run(f, until: 11f);
        Sim.Run(f, _ => Assert.True(Vector2.Distance(r.Pos, spot) < 1.5f, $"{role} at {r.Pos}"), 30f);
        Assert.False(f.Engaged);
    }

    [Fact]
    public void TheBossIsBroughtToAPlacedTank()
    {
        Fight f = Waiting(5);
        Raider tank = f.Raiders.First(r => r.Role == Role.Tank);
        var spot = new Vector2(-11, 7);
        f.Issue(new Order(tank.Id, OrderKind.Move, spot));
        Sim.Run(f, until: 11f);
        f.Pull();
        Sim.Run(f, until: 26f);
        Assert.True(Vector2.Distance(tank.Pos, spot) < 2f && Vector2.Distance(f.Boss.Pos, spot) < f.Boss.Reach + 1f, $"{tank.Pos}, boss at {f.Boss.Pos}");
    }

    [Fact]
    public void WhoeverComesTooCloseStartsIt()
    {
        Fight f = Waiting();
        Raider r = f.Raiders.First(r => r.Role == Role.Ranged);
        f.Issue(new Order(r.Id, OrderKind.Move, f.Boss.Pos + new Vector2(0, f.PullRadius - 1.5f)));
        string? by = null;
        Sim.Run(f, x => by ??= x.Events.Where(e => e.Kind == EventKind.Countdown).Select(e => e.SourceId).FirstOrDefault(), 12f);
        Assert.True(f.Engaged);
        Assert.Equal(r.Id, by);
        Sim.Run(f, until: 25f);
        Assert.Equal(Role.Tank, f.Get(f.Boss.TargetId!).Role); // and a tank takes over
    }

    [Theory, InlineData(5), InlineData(10), InlineData(20), InlineData(40)]
    public void NobodyWaitsTooClose(int size)
    {
        foreach (EncounterDef e in Encounters.All)
            Assert.False(Sim.Run(new Fight(1, e, Roster.Generate(1, size), waits: true), until: 20f).Engaged, $"{e.Id} at {size}");
    }

    [Fact]
    public void EverybodyStandsReadyFromTheStart()
    {
        Fight f = new(1, Sim.Boss(), Sim.Raid(10, Sim.Average), waits: true);
        Raider r = f.Raiders[3];
        var spot = new Vector2(-11, 7);
        Assert.True(f.PutAt(r.Id, spot));
        Assert.False(f.PutAt(r.Id, f.Boss.Pos));
        var from = f.Raiders.ToDictionary(r => r.Id, r => r.Pos);
        Sim.Run(f, _ => Assert.All(f.Raiders, r => Assert.True(Vector2.Distance(r.Pos, from[r.Id]) < 1f, $"{r.Id} walked from {from[r.Id]} to {r.Pos}")), 8f);
        Assert.Equal(spot, from[r.Id]);
        Assert.False(f.Engaged);
        f.Pull();
        Sim.Run(f, until: 12f);
        Assert.False(f.PutAt(r.Id, spot));
    }

    [Fact]
    public void BloodlustCanWaitForThePull()
    {
        Fight f = Waiting();
        var lust = new Order(Groups.Everyone, OrderKind.Burst);
        f.Issue(lust);
        Assert.True(f.BurstArmed);
        f.Issue(lust);
        Assert.False(f.BurstArmed);
        f.Issue(lust);
        f.Pull();
        Sim.Run(f, until: 12f);
        Assert.True(f.BurstUntil > f.Time);
        Assert.All(f.Raiders, r => Assert.NotNull(r.FindAura("bloodlust")));
    }

    private static readonly EnemyDef Add = new("add", "Add", 1e6f) { Speed = 3f, MeleeDamage = 0.01f };

    [Fact]
    public void HelpersRunToHealersThenToWhoeverHurtsThem()
    {
        Fight f = new(2, Sim.Boss(Sim.Once(new Summon(Add, 1))), Sim.Raid(10, Sim.Average).Where(r => r.Role != Role.Tank));
        Enemy? one = null;
        string? first = null;
        Sim.Run(f, x => { one ??= x.Enemies.Find(e => !e.IsBoss); first ??= one?.TargetId; }, 1.8f);
        Assert.Equal(Role.Healer, f.Get(first!).Role);
        string shooter = f.Raiders.First(r => r.Role == Role.Ranged).Id;
        f.Issue(new Order(shooter, OrderKind.Focus, TargetId: one!.Id));
        Sim.Run(f, until: 9f);
        Assert.True(f.Get(one.TargetId!).Role is Role.Ranged or Role.Melee, one.TargetId);
    }

    [Fact]
    public void OnceATankHasThemTheyStay()
    {
        for (int seed = 0; seed < 12; seed++)
        {
            Fight f = new(seed, Sim.Boss(Sim.Once(new Summon(Add, 1))), Sim.Raid(5, Sim.Average));
            bool held = false;
            Sim.Run(f, x =>
            {
                if (x.Enemies.Find(e => !e.IsBoss) is not Enemy one) return;
                bool now = x.Get(one.TargetId!).Role == Role.Tank;
                Assert.True(now || !held);
                held |= now;
                if (x.Time < 1.8f) x.Issue(new Order(Groups.Ranged, OrderKind.Focus, TargetId: one.Id));
            }, 30f);
            Assert.True(held);
        }
    }
}
