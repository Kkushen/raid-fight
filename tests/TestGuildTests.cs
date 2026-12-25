using RaidFight.Sim;
using Xunit;

namespace Tests;

/// <summary>The guilds that test.cmd starts still load, and every boss is open to them.</summary>
public class TestGuildTests
{
    [Theory, InlineData("torrick", "morvane", 10), InlineData("hedda", "ysolde", 10), InlineData("barrow", "gravemaw", 10), InlineData("skerry", "voltharax", 10), InlineData("great-hall", "voltharax", 20)]
    public void EveryBossIsOpen(string file, string boss, int size)
    {
        Guild g = Guild.Load(File.ReadAllText(Path.Combine(Repo, "tools", "testguild", file + ".json")));
        Assert.All(Encounters.All, e => Assert.Equal("", g.Locked(e)));
        Assert.Equal((size, ""), (g.Raid.Count(), g.RaidWarning));
        Assert.Equal(size == 20, g.Kills.ContainsKey($"{boss}/Normal")); // the ten stand in front of theirs
        Assert.False(g.EndWaits);
        Assert.Equal(size, g.Begin(Encounters.Get(boss), 1).Raiders.Count);
    }

    private static string Repo
    {
        get
        {
            string at = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(at, "test.cmd"))) at = Path.GetDirectoryName(at)!;
            return at;
        }
    }
}
