using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

public class GuildTests(ITestOutputHelper output)
{
    [Fact]
    public void ASeasonHasACurve()
    {
        const int guilds = 12, weeks = 30;
        var at = new int[guilds, weeks];
        var lines = new string[guilds];
        Parallel.For(0, guilds, i =>
        {
            Guild g = Guild.Found("Test", i);
            for (int w = 0; w < weeks; w++) { Manager.PlayWeek(g, i * 1000); at[i, w] = g.Progress; }
            lines[i] = $"{i}: progress {g.Progress} rank {g.Rank} gold {g.Gold} members {g.Members.Count} mood {g.Members.Average(m => m.Mood):0.00} power {g.Members.Average(m => m.Power):0.00} rating {g.Members.Average(m => Guild.Rating(m.Def)):0.00} renown {g.Renown} | {string.Join(' ', Enumerable.Range(0, weeks).Select(w => at[i, w]))} | rivals {string.Join(' ', g.Rivals.Select(r => r.Progress))}";
        });
        foreach (string l in lines) output.WriteLine(l);
        double Average(int week) => Enumerable.Range(0, guilds).Average(i => at[i, week - 1]);
        // These guilds of old raid by the week and never see the five-man bosses, so they have nothing to grow on for heroic, which is made for level 10 and all the gear before it.
        // The guild of the game is in WorldTests.
        Assert.InRange(Average(8), 1, 8.5);  // the first bosses fall in the first weeks
        Assert.InRange(Average(12), 3, 12);
        Assert.True(Enumerable.Range(0, guilds).All(i => at[i, 29] >= 4), "a guild got stuck");
    }

    [Fact]
    public void ASavedGuildGoesOnExactlyAsItWouldHave()
    {
        Guild a = Guild.Found("Test", 3);
        Manager.PlayWeek(a, 1);
        Guild b = Guild.Load(a.Save());
        Assert.Equal(a.Save(), b.Save());
        Manager.PlayWeek(a, 2);
        Manager.PlayWeek(b, 2);
        Assert.Equal(a.Save(), b.Save());
    }

    [Fact]
    public void LootMakesPeopleStrongerAndOthersJealous()
    {
        Guild g = Guild.Found("Test", 5);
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
        int Wins(float power) => Enumerable.Range(0, 60).AsParallel().Count(s => Sim.Run(new Fight(s, Encounters.Brannoch.At(Difficulty.Heroic), Party.AnyFive(10, 5, s).Select(r => r with { Power = power })), new Leader(s).Lead).Won);
        int naked = Wins(1.9f), geared = Wins(2.5f);
        output.WriteLine($"heroic Brannoch: {naked}/60 with poor gear, {geared}/60 with good");
        Assert.True(geared > naked + 20);
    }

    [Fact]
    public void ThePayrollMatters()
    {
        Guild g = Guild.Found("Test", 9);
        g.Gold = 0;
        float mood = g.Members.Average(m => m.Mood);
        g.EndWeek();
        Assert.True(g.Members.Average(m => m.Mood) < mood - 0.05f);
        for (int i = 0; i < 12; i++) { g.Gold = 0; foreach (Dilemma d in g.Dilemmas.ToArray()) g.Answer(d, 1); g.EndWeek(); }
        Assert.Contains(g.Log, n => n.Text.Contains("left the guild"));
        Assert.True(g.Members.Count >= 5);
    }
}
