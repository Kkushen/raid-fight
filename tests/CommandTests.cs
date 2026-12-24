using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>Commands are carried out roughly. How roughly is up to personality, luck, and how loud the leader has become.</summary>
public class CommandTests(ITestOutputHelper output)
{
    private static Fight Ready(int size = 20, int seed = 1, Personality? p = null, float until = 6f)
    {
        var f = new Fight(seed, Sim.Boss(), Sim.Raid(size, p ?? Sim.Average, seed));
        return Sim.Run(f, until: until);
    }

    private static float Degrees(Vector2 a, Vector2 b) => MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(a), Vector2.Normalize(b)), -1f, 1f)) * 180f / MathF.PI;

    [Fact]
    public void TheBossTurnsMostOfTheWay()
    {
        var all = new List<float>();
        for (int seed = 0; seed < 30; seed++)
        {
            Fight f = Ready(seed: seed);
            Vector2 before = f.Boss.Facing;
            f.Issue(new Order(Groups.Everyone, OrderKind.TurnBoss));
            Sim.Run(f, until: 14f);
            all.Add(Degrees(before, f.Boss.Facing));
        }
        output.WriteLine($"turns by {all.Min()} to {all.Max()}, {all.Average()} on average");
        Assert.InRange(all.Average(), 100f, 160f);
    }

    [Fact]
    public void PeopleGoWhereTheyAreSent()
    {
        foreach (var (kind, group, point) in new[] { (OrderKind.Shift, Groups.Ranged, new Vector2(1, 0)), (OrderKind.GetIn, Groups.Ranged, default), (OrderKind.GetOut, Groups.Melee, default), (OrderKind.Behind, Groups.Ranged, default) })
        {
            Fight f = Ready();
            Raider[] sent = f.Raiders.Where(r => Groups.Includes(group, r)).ToArray();
            Vector2[] before = sent.Select(r => r.Pos).ToArray();
            float away = sent.Average(r => Vector2.Distance(r.Pos, f.Boss.Pos));
            f.Issue(new Order(group, kind, point));
            Sim.Run(f, until: kind == OrderKind.GetOut ? 9.5f : 13f); // melee come back after a while
            float now = sent.Average(r => Vector2.Distance(r.Pos, f.Boss.Pos));
            if (kind == OrderKind.Shift) Assert.True(sent.Select((r, i) => r.Pos.X - before[i].X).Average() > 3f);
            if (kind == OrderKind.GetIn) Assert.True(now < f.Boss.Reach + 3.5f && now < away, $"in: {away} to {now}");
            if (kind == OrderKind.GetOut) Assert.True(now > away + 5f, $"out: {away} to {now}");
            if (kind == OrderKind.Behind) Assert.InRange(sent.Average(r => Vector2.Dot(Vector2.Normalize(r.Pos - f.Boss.Pos), f.Boss.Facing)), -1f, -0.6f);
        }
    }

    [Fact]
    public void TheTankBringsTheBoss()
    {
        Fight f = Ready();
        f.Issue(new Order(Groups.Everyone, OrderKind.DragBoss, new Vector2(9, 3)));
        Sim.Run(f, until: 18f);
        Assert.True(Vector2.Distance(f.Boss.Pos, new Vector2(9, 3)) < 5f, $"{f.Boss.Pos}");
        f.Issue(new Order(Groups.Everyone, OrderKind.Home));
        Sim.Run(f, until: 32f);
        Assert.True(Vector2.Distance(f.Boss.Pos, new Vector2(0, -2)) < 4f, $"{f.Boss.Pos}");
    }

    [Fact]
    public void AllInHitsHarderAndIgnoresTheFloor()
    {
        (float Damage, float Burnt) Try(OrderKind? how)
        {
            float damage = 0, burnt = 0;
            var fire = new Zone("fire", "Fire", School.Fire, HazardShape.Circle, 3.4f) { Count = 9, Delay = 2f, Lasts = 3f, Damage = 8f, Burn = 2.5f };
            for (int seed = 0; seed < 25; seed++)
            {
                var f = new Fight(seed, Sim.Boss(new BossAbility(new SpellDef("test_cast", "Test", School.Fire, 0.5f), 7f, 1e6f) { OnFinish = [fire] }), Sim.Raid(20, Sim.Average, seed));
                Sim.Run(f, until: 6f);
                float before = f.Raiders.Sum(r => r.DamageDone);
                if (how is OrderKind k) f.Issue(new Order(Groups.Everyone, k));
                Sim.Run(f, until: 14f);
                damage += f.Raiders.Sum(r => r.DamageDone) - before;
                burnt += f.Raiders.Sum(r => r.AvoidableTaken);
            }
            return (damage, burnt);
        }
        var plain = Try(null); var burn = Try(OrderKind.Burn); var safe = Try(OrderKind.PlaySafe);
        output.WriteLine($"plain {plain}, all in {burn}, safe {safe}");
        Assert.True(burn.Damage > plain.Damage * 1.15f && burn.Burnt > plain.Burnt * 2f);
        Assert.True(safe.Damage < plain.Damage * 0.9f && safe.Burnt < plain.Burnt);
    }

    [Fact]
    public void CalmingHelps()
    {
        Fight g = Ready();
        foreach (Raider r in g.Raiders) r.Stress = 0.9f;
        g.Issue(new Order(Groups.Everyone, OrderKind.Calm));
        Sim.Run(g, until: 8f);
        Assert.True(g.Raiders.Average(r => r.Stress) < 0.55f);
    }

    [Theory, MemberData(nameof(Sim.Bosses), MemberType = typeof(Sim))]
    public void NothingBeginsBeforeThePull(string id)
    {
        var f = new Fight(4, Encounters.Get(id), Roster.Generate(4, 20), waits: true);
        Assert.False(f.Engaged);
        Sim.Run(f, until: 12f);
        Assert.Equal(f.Boss.MaxHp, f.Boss.Hp);
        Assert.All(f.Raiders, r => Assert.False(r.Moving));
        Assert.True(f.Raiders.Min(r => r.Pos.Y) > 5f); // all on one side
        Raider scout = f.Raiders.First(r => r.Role == Role.Ranged);
        f.Issue(new Order(scout.Id, OrderKind.Move, new Vector2(-12, 6)));
        Sim.Run(f, until: 20f);
        Assert.True(Vector2.Distance(scout.Pos, new Vector2(-12, 6)) < 1.5f);

        Assert.True(f.Pull());
        Assert.False(f.Pull());
        var counts = new List<float>();
        Sim.Run(f, x => counts.AddRange(x.Events.Where(e => e.Kind == EventKind.Countdown).Select(e => e.Amount)), 23.5f);
        Assert.Equal([2f, 1f, 0f], counts);
        Assert.True(f.Engaged && MathF.Abs(f.PulledAt - 23f) < 0.2f);
        Sim.Run(f, until: 33f);
        Assert.True(f.Boss.Hp < f.Boss.MaxHp && Vector2.Distance(scout.Pos, new Vector2(-12, 6)) < 5f);
        Sim.Run(f, new Leader(3).Lead, 600f);
        Assert.True(f.Over && f.Time - f.PulledAt > 60f);
    }
}
