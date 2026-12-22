using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

public class GuildTests(ITestOutputHelper output)
{
    /// <summary>Plays a guild the way a reasonable person would.</summary>
    private static void PlayWeek(Guild g, int seed)
    {
        while (g.Dilemmas.Count > 0) g.Answer(g.Dilemmas[0], g.Dilemmas[0].Kind is "feud" ? 2 : 0);
        foreach (Member a in g.Applicants.OrderByDescending(a => Guild.Rating(a.Def)).ToArray())
            if (g.Members.Count < 24 && g.Gold - g.FeeFor(a) > g.Wages * 2) g.Sign(a);
        int size = g.Members.Count >= 20 ? 20 : g.Members.Count >= 10 ? 10 : 5;
        int leaderSeed = seed;
        for (int step = 0; step <= Math.Min(g.Progress, Guild.Steps - 1); step++)
        {
            if (step < g.Progress - 4) continue; // long outgrown
            EncounterDef boss = Guild.StepAt(step);
            while (true)
            {
                List<Member> raid = g.Suggest(size);
                if (g.Problem(boss, raid) is not null) break;
                Fight f = Sim.Run(g.StartPull(boss, raid), new Leader(++leaderSeed + g.Week * 100).Lead);
                g.Finish(f);
                g.ShareOut();
            }
        }
        g.EndWeek();
    }

    [Fact]
    public void ASeasonHasACurve()
    {
        const int guilds = 12, weeks = 30;
        var at = new int[guilds, weeks];
        var lines = new string[guilds];
        Parallel.For(0, guilds, i =>
        {
            Guild g = Guild.Found("Test", i);
            for (int w = 0; w < weeks; w++) { PlayWeek(g, i * 1000); at[i, w] = g.Progress; }
            lines[i] = $"{i}: progress {g.Progress} rank {g.Rank} gold {g.Gold} members {g.Members.Count} mood {g.Members.Average(m => m.Mood):0.00} power {g.Members.Average(m => m.Power):0.00} rating {g.Members.Average(m => Guild.Rating(m.Def)):0.00} renown {g.Renown} | {string.Join(' ', Enumerable.Range(0, weeks).Select(w => at[i, w]))} | rivals {string.Join(' ', g.Rivals.Select(r => r.Progress))}";
        });
        foreach (string l in lines) output.WriteLine(l);
        double Average(int week) => Enumerable.Range(0, guilds).Average(i => at[i, week - 1]);
        Assert.InRange(Average(4), 1, 6);    // the first bosses fall in the first weeks
        Assert.InRange(Average(12), 4, 9.5);   // heroic is under way
        Assert.InRange(Average(30), 8, 12);  // mythic by the end, for most
        Assert.True(Enumerable.Range(0, guilds).All(i => at[i, 29] >= 4), "a guild got stuck");
    }

    [Fact]
    public void ASavedGuildGoesOnExactlyAsItWouldHave()
    {
        Guild a = Guild.Found("Test", 3);
        PlayWeek(a, 1);
        Guild b = Guild.Load(a.Save());
        Assert.Equal(a.Save(), b.Save());
        PlayWeek(a, 2);
        PlayWeek(b, 2);
        Assert.Equal(a.Save(), b.Save());
    }

    [Fact]
    public void LootMakesPeopleStrongerAndOthersJealous()
    {
        Guild g = Guild.Found("Test", 5);
        var item = new Item("x", "Test Staff", Slot.Weapon, Quality.Epic, 20, [Role.Ranged]);
        g.Unclaimed.Add(item);
        List<Member> wanting = g.Wanting(item);
        Assert.True(wanting.Count >= 2 && wanting.All(m => m.Role == Role.Ranged));
        Member lucky = wanting[0], other = wanting[1];
        other.Gear.Clear();
        lucky.Gear.Add(new Item("y", "Old Staff", Slot.Weapon, Quality.Rare, 10, [Role.Ranged]));
        float power = lucky.Power, mood = other.Mood;
        g.Award(item, lucky);
        Assert.True(lucky.Power > power && lucky.Gear.Count == 1);
        Assert.True(other.Mood < mood);
        Assert.Empty(g.Unclaimed);
    }

    [Fact]
    public void GearWinsFights()
    {
        int Wins(float power) => Enumerable.Range(0, 60).AsParallel().Count(s => Sim.Run(new Fight(s, Encounters.Ysolde.At(Difficulty.Heroic), Roster.Generate(s, 10).Select(r => r with { Power = power })), new Leader(s).Lead).Won);
        int naked = Wins(1f), geared = Wins(1.35f);
        output.WriteLine($"heroic Ysolde: {naked}/60 without gear, {geared}/60 with");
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
