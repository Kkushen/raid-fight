using RaidFight.Sim;

namespace Tests;

public class RosterTests
{
    [Fact]
    public void GeneratedRaidsAreSaneAtEverySize()
    {
        foreach (int size in Sim.Sizes)
        for (int seed = 0; seed < 100; seed++)
        {
            RaiderDef[] raid = Roster.Generate(seed, size);
            int Count(Role role) => raid.Count(r => r.Role == role);
            Assert.Equal(size, raid.Length);
            (int tankMin, int tankMax, int healMin, int healMax) = size switch { 5 => (1, 1, 1, 1), 10 => (2, 2, 2, 3), 20 => (2, 2, 4, 5), _ => (3, 4, 8, 9) };
            Assert.InRange(Count(Role.Tank), tankMin, tankMax);
            Assert.InRange(Count(Role.Healer), healMin, healMax);
            Assert.True(Count(Role.Melee) >= 1 && Count(Role.Ranged) >= 1);
            Assert.Equal(size, raid.Select(r => r.Id).Distinct().Count());
            Assert.Equal(size, raid.Select(r => r.Name).Distinct().Count());
            Assert.All(raid, r =>
            {
                Assert.Equal(Classes.Get(r.Class).Role, r.Role);
                Assert.Equal(6, r.Talents.Count);
                Assert.All(r.Bonds, b => Assert.Contains(raid, o => o.Id == b.OtherId && o.Id != r.Id));
            });
        }
    }

    [Fact]
    public void SameSeedSameRaidOtherSeedOtherRaid()
    {
        string Text(int seed) => string.Join('|', Roster.Generate(seed, 20).Select(r => $"{r} {string.Join(',', r.Talents)} {string.Join(',', r.Bonds)}"));
        Assert.Equal(Text(5), Text(5));
        Assert.NotEqual(Text(5), Text(6));
    }

    [Fact]
    public void BigRaidsHaveFriendsAndRivals()
    {
        RaiderDef[] raid = Roster.Generate(3, 40);
        Assert.InRange(raid.Average(r => r.Bonds.Count(b => b.Value > 0)), 0.8, 3.0);
        Assert.InRange(raid.Average(r => r.Bonds.Count(b => b.Value < 0)), 0.3, 2.0);
        Assert.True(raid.Select(r => r.Temper).Distinct().Count() > 6);
    }

    [Theory, InlineData(1), InlineData(2), InlineData(3), InlineData(7), InlineData(13), InlineData(25), InlineData(33)]
    public void OddSizesWorkToo(int size)
    {
        Fight f = Sim.Run(new Fight(1, Encounters.Voltharax, Roster.Generate(1, size)));
        Assert.True(f.Over);
    }
}
