using RaidFight.Bridge;
using RaidFight.Sim;
using System.Text;
using System.Text.Json.Nodes;
using Xunit.Abstractions;

namespace Tests;

/// <summary>Levels by stage, what stops paying, who was first, and several parties at once.</summary>
[Collection("one open guild")] // the bridge has only one
public unsafe class GroupTests(ITestOutputHelper output)
{
    private static Guild New(int seed = 1) => Guild.FoundFive("Test", seed);
    private static readonly EncounterDef First = Brannoch.Boss, Last = Encounters.Five[^1];

    private static PullReport Win(Guild g, EncounterDef boss) =>
        g.Finish(Sim.Run(g.Begin(boss with { Tuning = [.. boss.Tuning.Select(t => t with { Health = t.Health * 0.01f })] }, g.Rolls)));

    /// <summary>A Longhouse with fifteen people in it, all of this level.</summary>
    private static Guild Big(int seed = 1, int level = 1)
    {
        Guild g = New(seed);
        g.Home = 1;
        Role[] needs = [Role.Tank, Role.Healer, Role.Melee, Role.Ranged, Role.Ranged];
        foreach (Role role in needs.Concat(needs))
        {
            Member m = g.Pool.First(m => m.Role == role);
            g.Pool.Remove(m);
            (m.InParty, m.InRaid) = (false, false);
            g.Members.Add(m);
        }
        foreach (Member m in g.Members) m.Xp = Prices.XpAt(level);
        g.FillAll();
        return Guild.Load(g.Save()); // they know what their level gives
    }

    [Fact]
    public void TwoWinsAreALevelAndThenItRunsDry()
    {
        Guild g = New();
        Member m = g.Find("varedan")!;
        var levels = new List<int>();
        for (int i = 0; i < 10; i++) { Win(g, First); levels.Add(Guild.LevelOf(m)); }
        Assert.Equal([1, 2, 2, 2, 2, 3, 3, 3, 3, 3], levels); // half a level each, then a quarter, then nothing
        int xp = m.Xp;
        Assert.Equal(0, Win(g, First).Xp);
        Assert.Equal((xp, 1.12f), (m.Xp, MathF.Round(m.Power - Loot.Power(m.Gear) + 1f, 3)));
        Win(g, Encounters.Five[2]);
        Assert.Equal(xp + 5, m.Xp); // one stage below their level
    }

    [Fact]
    public void OldBossesStopPaying()
    {
        Guild g = New();
        Assert.Equal((10, 20), g.Pays(First));
        PullReport first = Win(g, First);
        Assert.Equal((30, 20), (first.Gold, first.Bounty));
        Assert.Equal((10, 0), g.Pays(First));
        Win(g, Encounters.Five[2]);
        Assert.Equal((5, 0), (Win(g, First).Gold, g.Pays(First).Bounty));
        Win(g, Encounters.Five[4]);
        Assert.Equal((0, 0), g.Pays(First));
        Assert.Equal((0, 0), (Win(g, First).Gold, Win(g, First).Bounty));
        // and quests that are not about one boss want the stage they have reached
        foreach (Quest q in g.Quests.Where(q => q.Boss == "" && q.Least > 1)) Assert.Contains($"stage {q.Least}", q.Text);
        Assert.Contains(Enumerable.Range(0, 20), _ => { g.Swapped = false; g.SwapQuest(g.Quests[0].Id); return g.Quests[0].Least == 3; });
    }

    [Fact]
    public void TheSameBossDoesNotPayForever()
    {
        Guild g = New();
        int[] gold = [.. Enumerable.Range(0, 14).Select(_ => Win(g, First)).Select(r => r.Gold - r.Bounty)];
        Assert.Equal([10, 10, 10, 10, 10, 10, 5, 5, 5, 5, 5, 5, 0, 0], gold);
        Quest wins = g.Quests.Find(q => q.Kind == QuestKind.Wins) ?? new Quest("w", QuestKind.Wins, 3, 25);
        g.Quests = [wins];
        Win(g, First);
        Assert.Equal(wins.Done, g.Quests.Find(q => q.Id == wins.Id)!.Done);
        Assert.Equal(10, g.Pays(Encounters.Five[1]).Gold); // the next one does
    }

    [Fact]
    public void TheFirstGuildTakesTheBounty()
    {
        Guild g = New(5);
        for (int n = 0; n < 3; n++) g.Finish(g.Begin(First, n)); // walked out, while the rival plays
        Assert.False(g.WeWereFirst[Guild.KeyOf(First)]);
        Assert.Contains(g.Log, n => n.Text.Contains("before you, and got"));
        PullReport late = Win(g, First);
        Assert.Equal((true, 0, 10), (late.FirstKill, late.Bounty, late.Gold));
        Assert.Equal(Prices.Bounty(5), Win(g, Last).Bounty);
        Assert.True(g.WeWereFirst[Guild.KeyOf(Last)]);
    }

    [Fact]
    public void OtherPartiesFightAtTheSameTime()
    {
        Guild g = Big();
        Assert.Equal((3, "", ""), (g.Groups, g.GroupWarning(2), g.GroupWarning(3)));
        Assert.Equal(15, Enumerable.Range(1, 3).SelectMany(g.GroupOf).Distinct().Count());
        g.Gold = 5000;
        CoLead who = g.LeadersForHire[1];
        Assert.True(g.HireLeader(who.Id));
        Assert.Equal((2, who, null), (who.Group, g.LeaderOf(2), g.CoLeader)); // the player still leads alone

        PullReport r = Win(g, First);
        Assert.Equal([(2, First.Id, who.Name), (3, First.Id, "")], r.Others.Select(o => (o.Group, o.Boss.Id, o.Leader)));
        output.WriteLine(string.Join(", ", r.Others.Select(o => $"{o.Group}: {(o.Won ? "won" : $"{o.BossHealthLeft:0%} left")}, {o.Gold} gold, {o.Xp} xp, {o.Drops.Count} items")));
        foreach (PullReport o in r.Others)
        {
            Assert.All(g.GroupOf(o.Group).Where(m => m.Born!.Learns == 1f), m => Assert.Equal(o.Xp, m.Xp)); // what they did themselves, not half of the player's
            Assert.True(o.Won ? o.Gold > 0 && o.Drops.All(i => g.Unclaimed.Contains(i)) : o.Gold == 0);
        }
        Assert.Equal(r.Others[0].Won ? 10 : r.Others[0].Xp, who.Xp);
        Assert.Equal(g.Save(), Guild.Load(g.Save()).Save());

        // they still earn something when the guild is stages ahead of what they fight
        g.Kills[Guild.KeyOf(Encounters.Raids[^1])] = 1;
        g.GiveAll();
        do r = Win(g, First); while (!r.Others.Any(o => o.Won));
        PullReport easy = r.Others.First(o => o.Won);
        Assert.Equal(Prices.ForWinning(Loot.LevelOf(easy.Boss)) / 2, easy.Gold + easy.Shared);

        // whoever is needed in the raid is not in two places
        g.FillRaid();
        Win(g, Morvane.Boss);
        Assert.All(g.Members.Where(m => m.InRaid && m.Group > 0).Select(m => m.Group), n => Assert.DoesNotContain(n, Win(g, Morvane.Boss).Others.Select(o => o.Group)));

        // somebody missing: they stay at home
        Member one = g.GroupOf(3).First();
        Assert.True(g.Assign(one, 0));
        Assert.StartsWith("1 more", g.GroupWarning(3));
        Assert.DoesNotContain(3, Win(g, First).Others.Select(o => o.Group));
        Assert.False(g.Assign(one, 2) || g.Assign(one, 4));
        Assert.True(g.Assign(one, 3));
    }

    [Fact]
    public void TheyChooseWhatFitsAndDoWhatTheyAreTold()
    {
        Guild g = Big(level: 3);
        foreach (EncounterDef e in Encounters.Five.Take(7)) g.Kills[Guild.KeyOf(e)] = 1;
        Assert.Equal(3, Stages.Of(g.Goal(2)));
        g.Squads.Find(s => s.Number == 2)!.Lost = 2;
        Assert.Equal(2, Stages.Of(g.Goal(2)));
        Assert.True(g.Send(2, Last));
        Assert.Equal(Last.Id, g.Goal(2).Id);
        Assert.False(g.Send(2, Morvane.Boss) || g.Send(1, First) || g.Send(4, First));
        Assert.True(g.Send(2, null));
        Assert.Equal(3, Stages.Of(g.Goal(2)));
    }

    [Fact]
    public void AGuildEmploysSeveralCoLeaders()
    {
        Guild g = Big();
        for (int i = 0; i < 6; i++)
        {
            g.Gold = 1000;
            Assert.Equal(i < 3, g.HireLeader(g.LeadersForHire[0].Id));
            Win(g, First);
        }
        Assert.Equal([1, 2, 3], g.Staff.Select(l => l.Group).Order());
        CoLead a = g.LeaderOf(2)!, b = g.LeaderOf(3)!;
        Assert.True(g.Lead(a, 3));
        Assert.Equal((3, 0), (a.Group, b.Group));
        Assert.True(g.LetGo(b) && g.Staff.Count == 2);
        Assert.NotNull(g.Begin(First, 1).CoLeader);
        Assert.True(g.Lead(g.CoLeader!, 0));
        Assert.Null(g.Begin(First, 1).CoLeader);
    }

    /// <summary>A save from before levels took the same each keeps its levels, and the one co-leader their place.</summary>
    [Fact]
    public void AnOlderSaveKeepsItsLevels()
    {
        Guild g = New(3);
        JsonNode save = JsonNode.Parse(g.Save())!;
        save["Version"] = 2;
        save["Members"]![0]!["Xp"] = 10 + 15 + 10; // level 3 and half of the 20 to the next
        save["Rival"]!["Members"]![0]!["Xp"] = 10;
        Guild back = Guild.Load(save.ToJsonString());
        Assert.Equal((3, 10), Prices.LevelAt(back.Members[0].Xp));
        Assert.Equal(2, Guild.LevelOf(back.Rival!.Members[0]));
        Assert.Equal(back.Save(), Guild.Load(back.Save()).Save());
    }

    private static byte[] C(string s) => Encoding.UTF8.GetBytes(s + "\0");

    [Fact]
    public void PartiesWorkFromUnreal()
    {
        delegate* unmanaged[Cdecl]<byte*, int> open = &Exports.GuildOpen, hire = &Exports.GuildLeaderHire, letGo = &Exports.GuildLeaderDismiss;
        delegate* unmanaged[Cdecl]<RfGroup*, int, int> groups = &Exports.GuildGroups;
        delegate* unmanaged[Cdecl]<RfOther*, int, int> others = &Exports.GuildOthers;
        delegate* unmanaged[Cdecl]<byte*, int, int> assign = &Exports.GuildAssign, lead = &Exports.GuildLeaderLead;
        delegate* unmanaged[Cdecl]<int, byte*, int> send = &Exports.GuildGroupBoss;
        delegate* unmanaged[Cdecl]<int, int> fill = &Exports.GuildFill;
        delegate* unmanaged[Cdecl]<byte*, int, int, int, int> fight = &Exports.GuildFight;
        delegate* unmanaged[Cdecl]<int, RfItem*, int, int> finish = &Exports.GuildFinish;
        delegate* unmanaged[Cdecl]<RfTown*, int> town = &Exports.GuildTown;
        delegate* unmanaged[Cdecl]<RfRung*, int, int> ladder = &Exports.GuildLadder;
        string file = Path.Combine(Directory.CreateTempSubdirectory("parties").FullName, "guild.json");
        Guild g = Big();
        g.Gold = 1000;
        File.WriteAllText(file, g.Save());
        fixed (byte* path = C(file), boss = C(First.Id), raid = C("morvane"), none = C(""), who = C(g.GroupOf(2).First().Id), leader = C(g.LeadersForHire[0].Id))
        {
            Assert.Equal(1, open(path));
            var gs = stackalloc RfGroup[5]; var os = stackalloc RfOther[5]; var items = stackalloc RfItem[16]; var rungs = stackalloc RfRung[40]; RfTown t;
            Assert.Equal((3, 1, 2, 5, 0), (groups(gs, 5), gs[0].Number, gs[1].Number, gs[1].Members, gs[1].Warning));
            Assert.Equal((1, 0, 0), (send(2, boss), send(2, raid), send(1, boss)));
            Assert.Equal((3, 1, 0), (groups(gs, 5), gs[1].Chosen, gs[2].Chosen));
            Assert.Equal(1, send(2, none));
            Assert.Equal((1, 1, 1), (assign(who, 0), fill(2), fill(0)));
            Assert.Equal((1, 1, 0), (hire(leader), lead(leader, 3), lead(leader, 3)));
            Assert.True(groups(gs, 5) == 3 && gs[2].Leader != 0 && gs[1].Leader == 0);
            Assert.True(ladder(rungs, 40) > 0 && rungs[0] is { Stage: 1, Pays: 100, Gold: 10, Bounty: 20 });
            Assert.True(finish(fight(boss, 0, 1, 0), items, 16) >= 0);
            Assert.Equal((2, 2, 3), (others(os, 5), os[0].Group, os[1].Group));
            Assert.True(os[1].Leader != 0 && os[0].Boss != 0);
            Assert.Equal((0, 3, 1, 3), (town(&t), t.Groups, t.Leaders, t.MostLeaders));
            Assert.Equal(1, letGo(leader));
        }
    }
}
