using System.Text.Json.Nodes;
using RaidFight.Sim;
using Xunit;
using Xunit.Abstractions;

namespace Tests;

/// <summary>The pool of raiders and the rival guild.</summary>
public class WorldTests(ITestOutputHelper output)
{
    private static Guild New(int seed = 1) => Guild.FoundFive("Test", seed);

    private static PullReport Win(Guild g, EncounterDef? against = null)
    {
        EncounterDef boss = against ?? Brannoch.Boss;
        return g.Finish(Sim.Run(g.Begin(boss with { Tuning = [.. boss.Tuning.Select(t => t with { Health = t.Health * 0.01f })] }, g.Rolls)));
    }

    private static Member[] All(Guild g) => [.. g.Members, .. g.Applicants, .. g.Rival!.Members, .. g.Rival.Applicants, .. g.Pool];

    [Fact]
    public void ThePoolIsFullOfDifferentPeople()
    {
        Guild g = New();
        Member[] all = All(g);
        output.WriteLine($"{g.Pool.Count} free, {all.Length} in all: " + string.Join(", ", g.Pool.Take(12).Select(m => $"{m.Name} ({m.Def.Class}, {m.Def.Temper}, {m.Born!.Name}, level {Guild.LevelOf(m)}, {Prices.ForHiring(m)} gold)")));
        Assert.InRange(all.Length, Guild.PoolSize, Guild.PoolSize + 25);
        Assert.Equal(all.Length, all.Select(m => m.Id).Distinct().Count());
        Assert.All(all, m => Assert.NotNull(m.Born));
        int[] each = [.. Classes.All.Select(c => all.Count(m => m.Def.Class == c.Id))];
        Assert.True(each.Max() - each.Min() <= 1);
        // another game, other people
        Guild other = New(2);
        Assert.True(g.Pool.Select(m => (m.Name, m.Def.Class, m.Def.Temper)).Intersect(other.Pool.Select(m => (m.Name, m.Def.Class, m.Def.Temper))).Count() < 10);
        Assert.NotEqual(g.Applicants.Select(a => a.Name), other.Applicants.Select(a => a.Name));
    }

    [Fact]
    public void NobodyIsLostOrInTwoPlaces()
    {
        Guild g = New(3);
        string[] before = [.. All(g).Select(m => m.Id).Order()];
        for (int i = 0; i < 25; i++)
        {
            g.Gold = 500;
            if (i % 3 == 0) g.HireOne(g.Applicants[0]);
            if (i % 4 == 3) Assert.True(g.LetGo(g.Members[i % g.Members.Count]));
            string[] board = [.. g.Applicants.Where(a => a.Stays <= 1).Select(a => a.Id)]; // stars wait a little
            Win(g);
            Assert.Equal(Guild.OnTheBoard, g.Applicants.Count);
            Assert.Empty(board.Intersect(g.Applicants.Select(a => a.Id)));
            if (i % 5 == 0) g = Guild.Load(g.Save());
            Assert.Equal(before, All(g).Select(m => m.Id).Order());
        }
        Assert.All(g.Pool, m => Assert.True(m.Gear.Count == 0 && !m.InParty && m.Def.Bonds.Count == 0));
        Assert.True(g.Pool.Average(m => Guild.LevelOf(m)) > 2.5); // they do not stand still either
    }

    [Fact]
    public void YouGetWhoYouAskFor()
    {
        Guild g = New(4);
        foreach (Role role in Enum.GetValues<Role>())
        {
            g.Seeks = role;
            Win(g);
            Assert.True(g.Applicants.Count(a => a.Role == role) >= 3);
        }
    }

    [Fact]
    public void TheRivalFightsWhenYouDo()
    {
        Guild g = New(5);
        Guild them = g.Rival!;
        int hired = 0;
        for (int n = 1; n <= 15; n++)
        {
            HashSet<string> had = [.. them.Members.Select(m => m.Id)];
            PullReport ours = g.Finish(g.Begin(Brannoch.Boss, n)); // walked out at once: they do not mind
            Assert.NotNull(ours.Theirs);
            Assert.Equal((Guild.Label(ours.Boss), ours.Won, ours.BossHealthLeft), (g.Rounds[^1].OurBoss, g.Rounds[^1].OurWin, g.Rounds[^1].OurLeft));
            Assert.Equal((n, ours.Theirs.Won, them.Beaten, 0), (g.Rounds.Count, g.Rounds[^1].Won, g.Rounds[^1].Theirs, g.Rounds[^1].Ours));
            Assert.Equal(5, them.Party.Count());
            Assert.Equal("", them.Warning);
            hired += them.Members.Count(m => !had.Contains(m.Id));
        }
        output.WriteLine($"{them.Name}: {them.Beaten} bosses, {them.Gold} gold, {string.Join(", ", them.Members.Select(m => $"{m.Name} level {Guild.LevelOf(m)} x{m.Power:0.00} {m.Def.Talents.Count} talents"))}");
        foreach (News n in g.Log.Where(n => n.Kind == NewsKind.Race).Reverse()) output.WriteLine("  " + n.Text);
        Assert.True(them.Beaten >= 3 && hired >= 1 && them.Members.Any(m => m.Gear.Count >= 3 && m.Def.Talents.Count > 0));
        Assert.True(g.Log.Count(n => n.Text.Contains("before you")) >= 3 && g.WeWereFirst.Values.All(first => !first));
        Assert.True(them.Gold >= 0);

        // the same save goes on in the same way
        Guild a = Guild.Load(g.Save()), b = Guild.Load(g.Save());
        for (int n = 0; n < 3; n++) { Win(a); Win(b); }
        Assert.Equal(a.Save(), b.Save());
    }

    /// <summary>How far both get when a script plays the player's side too, for the later balancing.</summary>
    [Fact]
    public void TheRaceIsClose()
    {
        const int games = 24, rounds = 15;
        var ours = new int[games, rounds]; var theirs = new int[games, rounds];
        Parallel.For(0, games, i =>
        {
            Guild g = New(i);
            for (int n = 0; n < rounds; n++)
            {
                (EncounterDef boss, bool rests) = Manager.Choose(g);
                Fight f = g.Begin(boss, i * 1000 + n);
                var leader = new Leader(i * 1000 + n);
                while (!f.Over && f.Time < 500f) { f.Step(); leader.Lead(f); }
                g.Stuck = rests || f.Won ? 0 : g.Stuck + 1;
                g.Finish(f);
                Manager.Tend(g);
                (ours[i, n], theirs[i, n]) = (g.Beaten, g.Rival!.Beaten);
            }
        });
        foreach (int n in new[] { 0, 4, 9, 14 }) output.WriteLine($"after {n + 1} rounds: " + string.Join("  ", Enumerable.Range(0, games).Select(i => $"{ours[i, n]}:{theirs[i, n]}")));
        double apart = Enumerable.Range(0, games).Average(i => ours[i, rounds - 1] - theirs[i, rounds - 1]);
        Assert.InRange(apart, -2, 5);
        Assert.Contains(Enumerable.Range(0, games), i => ours[i, rounds - 1] < theirs[i, rounds - 1]);
        Assert.Contains(Enumerable.Range(0, games), i => ours[i, rounds - 1] > theirs[i, rounds - 1]);
    }

    [Fact]
    public void AFailedTrainingRunChangesTheNextPracticeBoss()
    {
        Guild g = New();
        Win(g);
        Win(g, Ashka.Boss);
        g.Stuck = 3;
        var (first, practice) = Manager.Choose(g);
        Assert.True(practice);
        Manager.RecordAttempt(g, first, practice, false);
        g.Stuck = 3; // Back to farming after three more progression wipes.
        var (other, retry) = Manager.Choose(Guild.Load(g.Save()));
        Assert.True(retry);
        Assert.NotEqual(first.Id, other.Id);
    }

    [Fact]
    public void AStuckGuildTriesOtherPeople()
    {
        Guild g = New(7);
        g.Kills.Clear();
        foreach (Role role in new[] { Role.Tank, Role.Healer, Role.Melee, Role.Ranged })
        {
            Member m = g.Pool.First(m => m.Role == role);
            g.Pool.Remove(m);
            m.InParty = false;
            g.Members.Add(m);
        }
        var parties = new HashSet<string>();
        for (int n = 0; n < 10; n++)
        {
            g.Finish(g.Begin(Brannoch.Boss, n)); // walked out at once
            Manager.Tend(g);
            Assert.Equal((n + 1, "", 5), (g.Lost, g.Warning, g.Party.Count()));
            if (n > 0) parties.Add(string.Join(",", g.Party.Select(m => m.Id).Order()));
        }
        Assert.True(parties.Count >= 4);
        Win(g);
        Assert.Equal((0, 0), (g.Lost, g.Rested));
        Win(g);
        Assert.Equal((0, 1), (g.Lost, g.Rested));
    }

    /// <summary>Five raiders become twenty: two halls, and people to fill them.</summary>
    [Fact]
    public void AGuildGrowsIntoARaid()
    {
        Guild g = New(9);
        g.Gold = 10000;
        Assert.Equal((10, 0, "Beat 4 bosses first.", false), (g.MostRaiders, g.RaidSize, g.HallNeeds, g.Grow()));
        Assert.Equal("Raids need a Longhouse.", g.Locked(Morvane.Boss));
        Assert.Throws<InvalidOperationException>(() => g.Begin(Morvane.Boss, 1));
        foreach (EncounterDef e in Guild.Ladder.Take(4)) g.Kills[Guild.KeyOf(e)] = 1;
        g.Gold = 119;
        Assert.False(g.Grow());
        g.Gold = 120;
        Assert.True(g.Grow());
        Assert.Equal((0, 16, 10, 5, "Beat 4 raid bosses first."), (g.Gold, g.MostRaiders, g.RaidSize, g.Raid.Count(), g.HallNeeds));
        Assert.Equal("A raid takes 10 people, and you have 5.", g.Locked(Morvane.Boss));

        void Fill()
        {
            for (int i = 0; i < 12 && g.Members.Count < g.MostRaiders; i++)
            {
                g.Gold = 1000;
                g.Seeks = g.Scarcest();
                while (g.Applicants.Count > 0 && g.HireOne(g.Applicants[0])) { }
                Win(g);
            }
            g.FillRaid();
        }
        Fill();
        Assert.Equal((16, 10, 5, ""), (g.Members.Count, g.Raid.Count(), g.Party.Count(), g.RaidWarning));
        Assert.Equal((10, 5), (g.Begin(Morvane.Boss, 1).Raiders.Count, g.Begin(Brannoch.Boss, 1).Raiders.Count));
        Member bench = g.Members.First(m => !m.InRaid);
        Assert.False(g.PickForRaid(bench, true));
        Assert.True(g.PickForRaid(g.Raid.First(), false) && g.PickForRaid(bench, true));

        foreach (EncounterDef e in Encounters.Raids) g.Kills[Guild.KeyOf(e)] = 1;
        g.Gold = 300;
        Assert.True(g.Grow() && g.NextHall is null);
        Fill();
        Assert.Equal((28, 20, ""), (g.Members.Count, g.Raid.Count(), g.RaidWarning));
        Fight f = Sim.Run(g.Begin(Morvane.Boss with { Tuning = [.. Morvane.Boss.Tuning.Select(t => t with { Health = 0.01f })] }, 1));
        PullReport r = g.Finish(f);
        Assert.True(r.Won && f.Raiders.Count == 20);
        Assert.Equal((0, 4 * Prices.Bounty(6)), (r.Gold - r.Bounty, r.Bounty)); // three stages below what they have reached
        Assert.True(r.Drops.Count >= 5);
        Assert.True(g.LetGo(g.Raid.First()) && g.Raid.Count() == 20); // the bench steps in
        Assert.Equal(g.Save(), Guild.Load(g.Save()).Save());
    }

    /// <summary>What the player cannot fight, the rival does not either.</summary>
    [Fact]
    public void OnlyBossesWithAFigureCount()
    {
        Assert.Equal(["brannoch", "ashka", "gorrum", "nettle", "ordane", "lisbeth", "brothers", "osric", "edric", "halvard", "morvane", "ysolde", "gravemaw", "voltharax"], Guild.Ladder.Select(e => e.Id).Distinct());
        Assert.Equal(42, Guild.Ladder.Length);
        Guild g = New(2);
        for (int n = 0; n < 20; n++) Win(g);
        Assert.All(g.Rounds, r => Assert.Contains(Guild.Ladder, e => e.Id == r.Boss));
        Assert.All(g.Quests.Concat(g.Rival!.Quests).Where(q => q.Boss != ""), q => Assert.Contains(Guild.Ladder, e => e.Id == q.Boss));
    }

    [Fact]
    public void TheRivalGrowsToo()
    {
        Guild g = New(5);
        Guild them = g.Rival!;
        bool There() => them.RaidSize >= 10 && them.RaidWarning == "" && Encounters.Raids.Any(e => them.Kills.ContainsKey(Guild.KeyOf(e)));
        for (int n = 0; n < 100 && !There(); n++) Win(g);
        output.WriteLine($"{them.Name}: {them.Hall.Name} after {g.Rounds.Count} rounds with everybody, {them.Members.Count} raiders, {them.Beaten} bosses");
        foreach (News n in g.Log.Where(n => n.Text.Contains("moved into"))) output.WriteLine(n.Text);
        Assert.True(There());
        Assert.True(them.Beaten >= 10 && them.Staff.Count >= 1); // everything for five, and one for the raid
    }

    /// <summary>A game that began before there was a rival gets one that is about as far.</summary>
    [Fact]
    public void AnOldSaveMeetsItsRival()
    {
        Guild g = New(6);
        foreach (EncounterDef e in Guild.Ladder.Take(5)) g.Kills[Guild.KeyOf(e)] = 1;
        JsonObject save = JsonNode.Parse(g.Save())!.AsObject();
        foreach (string later in new[] { "Pool", "Seeks", "Rival", "Motto", "Rounds", "WeWereFirst", "Stuck", "Home" }) Assert.True(save.Remove(later));
        Guild back = Guild.Load(save.ToJsonString());
        Assert.InRange(back.Rival!.Beaten, 4, 6);
        Assert.InRange(All(back).Length, Guild.PoolSize, Guild.PoolSize + 25);
        Assert.Equal((5, true), (back.WeWereFirst.Count, back.WeWereFirst.Values.All(x => x)));
        Assert.Equal(back.Save(), Guild.Load(back.Save()).Save());
    }

    /// <summary>A class that did not exist when the game was saved still finds its way into the pool.</summary>
    [Fact]
    public void ThePoolMakesRoomForNewClasses()
    {
        Guild g = New(7);
        g.Pool.RemoveAll(m => m.Def.Class == "lightbringer");
        Guild back = Guild.Load(g.Save());
        int[] each = [.. Classes.All.Select(c => All(back).Count(m => m.Def.Class == c.Id))];
        Assert.True(each.Max() - each.Min() <= 1);
    }

    [Fact]
    public void ATreeCanHaveSixRowsAndSingleTalents()
    {
        ClassDef old = Classes.Get("dawnguard");
        TalentDef T(string id) => new(id, id, id);
        TalentDef[][] tree = [[T("six_a")], [T("six_b1"), T("six_b2")], [T("six_c")], [T("six_d1"), T("six_d2"), T("six_d3")], [T("six_e")], [T("six_f1"), T("six_f2")]];
        Classes.Add(old with { Id = "sixrows", Tree = tree });
        Guild g = New(8);
        var m = new Member { Def = g.Members[0].Def with { Id = "somebody", Class = "sixrows", Talents = [] } };
        g.Members.Add(m);
        g.Pick(g.Members[0], false);
        g.Pick(m, true);
        Assert.Equal(0, g.Undecided(m));
        m.Xp = Prices.XpAt(6) - 1;
        Win(g, Encounters.Five[^1]);
        Assert.Equal((6, 2), (Guild.LevelOf(m), g.Undecided(m) - Guild.PointsOf(m))); // two rows with a choice
        Assert.Equal(["six_a", "six_c"], m.Def.Talents);
        g.Learn(m, 3, "six_d3");
        g.Learn(m, 3, "six_d2");
        g.Learn(m, 0, "six_a"); // stays
        g.Learn(m, 4, "six_e"); // not yet
        Assert.Equal(["six_a", "six_c", "six_d2"], m.Def.Talents);
    }

    [Fact]
    public void AMachineLeadsTheOthersAndTalksAboutIt()
    {
        Guild g = Guild.FoundFive("The guild", 5);
        Assert.Equal(Machine.Name, g.Rival!.CoLeader!.Name);
        Assert.Contains(g.Log, n => n.Text.Contains("twenty seats"));
        EncounterDef boss = Encounters.Get("brannoch");
        for (int n = 0; n < 30 && g.Rival.Beaten == 0; n++) g.Finish(g.Begin(boss, n));
        Assert.Contains(g.Log, n => n.Text.StartsWith(Machine.Name + ": \""));
        Assert.DoesNotContain(g.Log, n => n.Text.Contains("{0}"));

        g.Rival.Staff = [.. g.Rival.Staff.Select(l => l with { Name = "Bob" })]; // a save from when it was a person
        Guild again = Guild.Load(g.Save());
        Assert.Equal(Machine.Name, again.Rival!.CoLeader!.Name);
    }
}
