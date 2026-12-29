using System.Text.Json.Nodes;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

public class GuildTests(ITestOutputHelper output)
{
    [Fact]
    public void ASavedGuildGoesOnExactlyAsItWouldHave()
    {
        Guild a = Guild.FoundFive("Test", 3);
        for (int i = 0; i < 5; i++) Manager.PlayRound(a);
        Guild b = Guild.Load(a.Save());
        Assert.Equal(a.Save(), b.Save());
        for (int i = 0; i < 5; i++) { Manager.PlayRound(a); Manager.PlayRound(b); }
        Assert.Equal(a.Save(), b.Save());
    }

    /// <summary>Until December 2026 a save also knew weeks, wages, rest and a race with seven guilds. Those are gone, and everything else has to stay.</summary>
    [Fact]
    public void ASaveFromTheTimeOfWeeksStillLoads()
    {
        Guild g = Guild.FoundFive("Test", 4);
        for (int i = 0; i < 3; i++) Manager.PlayRound(g);
        JsonObject save = JsonNode.Parse(g.Save())!.AsObject();
        foreach (JsonObject guild in new[] { save, save["Rival"]!.AsObject() })
        {
            (guild["Weekly"], guild["Week"], guild["Renown"], guild["PullsLeft"], guild["Progress"], guild["Rank"], guild["Wages"], guild["FeastCost"]) = (false, 1, 0, 6, 0, 1, 100, 60);
            foreach (string list in new[] { "Rivals", "Dilemmas", "Cleared", "LastRaid" }) guild[list] = new JsonArray();
            foreach (JsonNode? m in guild["Members"]!.AsArray()) (m!["Rest"], m["Wage"], m["WeeksHere"], m["WeeksBenched"], m["Leaving"]) = (1f, 20, 0, 0, false);
            foreach (JsonNode? n in guild["Log"]!.AsArray()) n!["Week"] = 1;
        }
        Assert.Equal(g.Save(), Guild.Load(save.ToJsonString()).Save());
    }

    [Fact]
    public void LootMakesPeopleStrongerAndOthersJealous()
    {
        Guild g = Guild.FoundFive("Test", 5);
        var item = new Item("x", "Test Staff", Slot.Weapon, Quality.Epic, 20, MainStat.Intellect);
        g.Unclaimed.Add(item);
        List<Member> wanting = g.Wanting(item);
        Assert.True(wanting.Count >= 2 && wanting.All(m => m.Role is Role.Ranged or Role.Healer));
        Member lucky = wanting[0], other = wanting[1];
        other.Gear.Clear();
        lucky.Gear.Add(new Item("y", "Old Staff", Slot.Weapon, Quality.Rare, 10, MainStat.Intellect));
        float power = lucky.Power, mood = other.Mood;
        g.Award(item, lucky);
        Assert.True(lucky.Power > power && lucky.Gear.Count == 1);
        Assert.True(other.Mood < mood);
        Assert.Empty(g.Unclaimed);
    }

    [Fact]
    public void GearWinsFights()
    {
        int Wins(float power) => Enumerable.Range(0, 60).AsParallel().Count(s => Sim.Run(new Fight(s, Brannoch.Boss.At(Difficulty.Heroic), Party.AnyFive(10, 5, s).Select(r => r with { Power = power, Vitality = power })), new Leader(s).Lead).Won);
        int naked = Wins(1.9f), geared = Wins(2.5f);
        output.WriteLine($"heroic Brannoch: {naked}/60 with poor gear, {geared}/60 with good");
        Assert.True(geared > naked + 20);
    }
}
