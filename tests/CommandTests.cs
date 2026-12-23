using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>Commands are carried out roughly. How roughly is up to rage, personality and luck.</summary>
public class CommandTests(ITestOutputHelper output)
{
    private static Fight Ready(float rage, int size = 20, int seed = 1, Personality? p = null, float until = 6f)
    {
        var f = new Fight(seed, Sim.Boss(), Sim.Raid(size, p ?? Sim.Average, seed)) { Rage = rage };
        return Sim.Run(f, until: until);
    }

    private static float Degrees(Vector2 a, Vector2 b) => MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(a), Vector2.Normalize(b)), -1f, 1f)) * 180f / MathF.PI;

    [Fact]
    public void AngryLeadersGetTheBossTurnedAllTheWay()
    {
        (float Mean, float Least, float Most) Turns(float rage)
        {
            var all = new List<float>();
            for (int seed = 0; seed < 30; seed++)
            {
                Fight f = Ready(rage, seed: seed);
                Vector2 before = f.Boss.Facing;
                f.Issue(new Order(Groups.Everyone, OrderKind.TurnBoss));
                Sim.Run(f, until: 14f);
                all.Add(Degrees(before, f.Boss.Facing));
            }
            return (all.Average(), all.Min(), all.Max());
        }
        var low = Turns(0f); var mid = Turns(0.5f); var high = Turns(1f);
        output.WriteLine($"turns by {low} without rage, {mid} with some, {high} with all of it");
        Assert.InRange(high.Mean, 150f, 180f);
        Assert.True(high.Least > 135f);
        Assert.InRange(low.Mean, 60f, 110f);
        Assert.True(mid.Mean > low.Mean + 15f && mid.Mean < high.Mean);
    }

    [Fact]
    public void PeopleGoWhereTheyAreSent()
    {
        foreach (var (kind, group, point) in new[] { (OrderKind.Shift, Groups.Ranged, new Vector2(1, 0)), (OrderKind.GetIn, Groups.Ranged, default), (OrderKind.GetOut, Groups.Melee, default), (OrderKind.Behind, Groups.Ranged, default) })
        {
            Fight f = Ready(1f);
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
        Fight f = Ready(1f);
        f.Issue(new Order(Groups.Everyone, OrderKind.DragBoss, new Vector2(9, 3)));
        Sim.Run(f, until: 18f);
        Assert.True(Vector2.Distance(f.Boss.Pos, new Vector2(9, 3)) < 4f, $"{f.Boss.Pos}");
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
                var f = new Fight(seed, Sim.Boss(new BossAbility(new SpellDef("test_cast", "Test", School.Fire, 0.5f), 7f, 1e6f) { OnFinish = [fire] }), Sim.Raid(20, Sim.Average, seed)) { Rage = 0.8f };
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
    public void CommandsWithACooldownHaveOne()
    {
        Fight f = Ready(0.5f);
        foreach (Raider r in f.Raiders) f.Issue(new Order(r.Id, OrderKind.Burn));
        Sim.Run(f, until: 8.5f);
        Assert.All(f.Raiders, r => Assert.NotNull(r.FindAura("all_in"))); // one shout, many names
        Assert.True(f.OrderReadyAt(OrderKind.Burn) > f.Time + 30f);
        Assert.Equal(0f, f.OrderReadyAt(OrderKind.Shift));
    }

    [Fact]
    public void ShoutingStressesThemAndCalmingHelps()
    {
        float After(float rage)
        {
            Fight f = Ready(rage);
            for (int i = 0; i < 6; i++) f.Issue(new Order(Groups.Everyone, OrderKind.Shift, new Vector2(i % 2 * 2 - 1, 0)));
            return f.Raiders.Average(r => r.Stress);
        }
        Assert.True(After(1f) > After(0.4f) + 0.1f);
        Fight g = Ready(0.5f);
        foreach (Raider r in g.Raiders) r.Stress = 0.9f;
        g.Issue(new Order(Groups.Everyone, OrderKind.Calm));
        Sim.Run(g, until: 8f);
        Assert.True(g.Raiders.Average(r => r.Stress) < 0.55f);
    }

    [Theory, MemberData(nameof(Sim.Bosses), MemberType = typeof(Sim))]
    public void NothingBeginsBeforeThePull(string id)
    {
        var f = new Fight(3, Encounters.Get(id), Roster.Generate(3, 20), waits: true);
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
