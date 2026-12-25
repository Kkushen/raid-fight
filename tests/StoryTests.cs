using RaidFight.Sim;
using Xunit;
using Xunit.Abstractions;

namespace Tests;

/// <summary>The story in the news: complete, in order, and every piece once.</summary>
public class StoryTests(ITestOutputHelper output)
{
    private static void Win(Guild g)
    {
        EncounterDef boss = Brannoch.Boss;
        PullReport report = g.Finish(Sim.Run(g.Begin(boss with { Tuning = [.. boss.Tuning.Select(t => t with { Health = t.Health * 0.01f })] }, g.Rolls)));
        Assert.True(report.Won);
    }

    private static void HasBeatenAll(Guild g, Difficulty upTo)
    {
        foreach (EncounterDef e in Guild.Ladder.Where(e => e.Difficulty <= upTo)) g.Kills[Guild.KeyOf(e)] = 1;
    }

    [Fact]
    public void EveryBossHasAPageAndEveryPieceCanBeRead()
    {
        Assert.All(Encounters.All, e => Assert.Contains(Story.Chapters, c => c.Boss == e.Id && c.Difficulty == Difficulty.Normal));
        Assert.All(Story.Chapters, c => Assert.Contains(Encounters.All, e => e.Id == c.Boss));
        Assert.Equal(Story.Chapters.Length, Story.Chapters.Select(c => c.Id).Distinct().Count());
        foreach (Story.Chapter c in Story.Chapters)
            foreach (string part in c.Parts)
            {
                output.WriteLine($"{c.Id}: {part}");
                Assert.True(part.Length is > 40 and < 260, $"{c.Id}: {part.Length}");
            }
        // told in the order in which the bosses are met
        int[] order = [.. Story.Chapters.Select(c => Array.FindIndex(Guild.Ladder, e => e.Id == c.Boss && e.Difficulty == c.Difficulty))];
        Assert.Equal(order.Order(), order);
        Assert.Equal(Guild.Ladder.Length - 1, order[^1]); // something is left to read until the very last boss
    }

    [Fact]
    public void OnePieceIsToldForEveryWin()
    {
        Guild g = Guild.FoundFive("Test", 3);
        Win(g);
        Assert.Equal(["report"], g.StoryTold);
        Assert.Contains(Story.Writer, g.Log[0].Text);
        Win(g); // nothing new, however often they beat the same one
        Assert.Equal(["report"], g.StoryTold);
        Assert.Empty(g.Rival!.StoryTold);
    }

    [Fact]
    public void AnOldSaveReadsEverythingInOrder()
    {
        Guild g = Guild.FoundFive("Test", 4);
        HasBeatenAll(g, Difficulty.Mythic);
        g = Guild.Load(g.Save().Replace("\"StoryTold\":[],", ""));
        for (int n = 0; n < Story.Chapters.Length; n++)
        {
            Win(g);
            if (n == 5) g = Guild.Load(g.Save());
            if (g.StoryTold[^1] == "last_ride") Assert.StartsWith("The last ride leaves in the morning. All twenty seats are taken. ", g.Log[0].Text); // the first part on top
        }
        Assert.Equal(Story.Chapters.Select(c => c.Id), g.StoryTold);
        Assert.DoesNotContain(g.Log, n => n.Text.Contains("{0}"));
    }

    [Fact]
    public void TheEndHasAPageThatIsReadOnce()
    {
        Guild g = Guild.FoundFive("Test", 7);
        Assert.False(g.EndWaits || g.ReadTheEnd());
        HasBeatenAll(g, Difficulty.Heroic);
        while (!g.StoryTold.Contains(Story.End)) Win(g);
        g = Guild.Load(g.Save());
        Assert.True(g.EndWaits); // also after the game was closed
        Assert.Equal(g.Ending(), g.Log.Take(g.Ending().Length).Select(n => n.Text));
        Assert.True(g.ReadTheEnd());
        g = Guild.Load(g.Save());
        Assert.False(g.EndWaits || g.ReadTheEnd());
    }

    [Fact]
    public void WhoeverSkipsABossMissesNothing()
    {
        Guild g = Guild.FoundFive("Test", 5);
        g.Kills["gorrum/Heroic"] = 1;
        for (int n = 0; n < Story.Chapters.Length; n++) Win(g);
        Assert.Equal(["report", "page_ashka", "page_gorrum"], g.StoryTold);
    }

    [Fact]
    public void TheirOwnRaiderIsPartOfIt()
    {
        Guild g = Guild.FoundFive("Test", 6);
        ClassDef cls = Classes.All[0];
        Assert.True(g.MakeOwn("Lotta", cls.Id, Guild.TraitsFor(cls)[0].Id, 1, new() { ["rotation"] = 4, ["footwork"] = 4 }));
        HasBeatenAll(g, Difficulty.Mythic);
        Member own = g.Own!;
        g.Pick(g.Party.First(m => m.Role == own.Role), false);
        Assert.True(g.Pick(own, true));
        Win(g);
        Assert.Contains("own_win", g.StoryTold);
        own.Xp = Prices.XpAt(5);
        own.Def = own.Def with { Personality = own.Def.Personality with { Rotation = 0.95f, Footwork = 0.95f, Awareness = 0.95f } };
        for (int n = 1; n < Story.Chapters.Length; n++) Win(g);
        Assert.Contains("own_level", g.StoryTold);
        Assert.Contains("own_star", g.StoryTold);
        Assert.Contains(g.Log, n => n.Text.Contains("taken, and Lotta has the one by the door."));
    }
}
