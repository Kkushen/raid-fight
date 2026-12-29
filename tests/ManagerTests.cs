using System.Text;
using System.Text.RegularExpressions;
using RaidFight.Bridge;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>The player's own level and what they spend their points on.</summary>
[Collection("one open guild")] // the bridge has only one
public unsafe class ManagerTests(ITestOutputHelper output)
{
    /// <summary>A guild whose manager is at the highest level and has learned this.</summary>
    private static Guild With(params string[] talents)
    {
        Guild g = Guild.FoundFive("Test", 1);
        g.ManagerXp = Prices.XpAt(Prices.MostLevels);
        Assert.All(talents, t => Assert.True(g.LearnAsManager(t), t));
        return g;
    }

    private static readonly string[] ForFight = ["manager_standards", "manager_standards", "manager_breakfast", "manager_voice", "manager_voice", "manager_enough"];
    private static readonly string[] ForPurse = ["manager_books", "manager_books", "manager_haggling", "manager_lessons", "manager_lessons", "manager_usual"];
    private static readonly string[] ForRoster = ["manager_name", "manager_name", "manager_scouts", "manager_bench", "manager_bench", "manager_course"];

    [Theory, InlineData(OrderKind.Burn, "all_in"), InlineData(OrderKind.HealUp, "heal_up")]
    public void FightTalentsChangeTheOrderWhenItLands(OrderKind kind, string aura)
    {
        var g = With("manager_standards", "manager_standards", "manager_bandages");
        var f = g.Begin(Brannoch.Boss, 1);
        Sim.Run(f, until: 6f);
        f.Issue(new Order(Groups.Everyone, kind));
        Sim.Run(f, until: 9f);
        var effects = f.Raiders.SelectMany(r => r.Auras).Where(a => a.Def.Id == aura).ToArray();
        Assert.NotEmpty(effects);
        Assert.All(effects, a => Assert.Equal(kind == OrderKind.Burn ? 1.45f : 12f,
            kind == OrderKind.Burn ? a.Def.DamageDone : a.Def.Duration, 3));
    }

    private static PullReport Win(Guild g, EncounterDef? boss = null)
    {
        boss ??= Brannoch.Boss;
        return g.Finish(Sim.Run(g.Begin(boss with { Tuning = [.. boss.Tuning.Select(t => t with { Health = t.Health * 0.01f })] }, g.Rolls)));
    }

    [Fact]
    public void TheFirstFightPointCanBuyMovementInsteadOfDamage()
    {
        Guild g = With("manager_march");
        Assert.False(g.LearnAsManager("manager_standards"));
        Assert.Equal(1.05f, g.Backing.Speed);
        Assert.True(g.LearnAsManager("manager_march"));
        Assert.Equal(1f, g.Backing.Damage);
        var race = Guild.Load(g.Save()).Begin(Brannoch.Boss, 7);
        var control = With().Begin(Brannoch.Boss, 7);
        foreach (var (fast, slow) in race.Raiders.Zip(control.Raiders))
            Assert.Equal(slow.Def.Backing.Speed * 1.1f, fast.Def.Backing.Speed, 4);
    }

    [Fact]
    public void CapstonesChangeWhatWeBringAndWhoLearns()
    {
        Guild rescue = With([.. ForFight[..^1], "manager_rescue"]);
        rescue.Supplies.Add("salts");
        Assert.Equal(3, rescue.Begin(Brannoch.Boss, 1).Raises);
        Assert.True(rescue.RuledOut(ManagerTalents.Find("manager_enough")!));
        Guild stock = With([.. ForPurse[..^1], "manager_restock"]);
        stock.Supplies.AddRange(["ale", "stew", "potions"]);
        stock.Finish(stock.Begin(Brannoch.Boss, 1));
        Assert.Equal(["stew", "potions"], stock.Supplies);
        Win(stock);
        Assert.Empty(stock.Supplies);
        Guild pack = With([.. ForRoster[..^1], "manager_pack"]);
        Member bench = pack.Find("cruella")!;
        pack.Pick(bench, false);
        Win(pack);
        Assert.Equal(pack.Find("varedan")!.Xp, bench.Xp);
        Assert.True(bench.Xp > 0);
    }

    [Fact]
    public void TheManagerLevelsUpWithTheRaiders()
    {
        Guild g = Guild.FoundFive("Test", 1);
        Assert.Equal((1, 0), (g.ManagerLevel, g.ManagerPoints));
        Assert.False(g.LearnAsManager("manager_books"));
        Assert.Equal(0, Win(g).ManagerLevel);
        Assert.Equal(0, Win(g).ManagerLevel);
        Assert.Equal(g.Find("varedan")!.Xp, 2 * g.ManagerXp);
        Assert.Equal(0, Win(g).ManagerLevel);
        Assert.Equal(2, Win(g).ManagerLevel);
        Assert.Contains(g.Log, n => n.Text.Contains("level 2 as a manager"));
        Assert.True(g.LearnAsManager("manager_books"));
        Assert.Equal(0, g.ManagerPoints);
        Guild back = Guild.Load(g.Save());
        Assert.Equal((g.Save(), "manager_books"), (back.Save(), Assert.Single(back.Learned)));
    }

    [Fact]
    public void PointsAreForChoosing()
    {
        Assert.All(ManagerTalents.All.GroupBy(t => t.Branch), b => Assert.Equal(6, b.GroupBy(t => t.Row).Sum(r => r.Max(t => t.Ranks))));
        Guild g = With();
        Assert.Equal(9, g.ManagerPoints);
        Assert.False(g.LearnAsManager("manager_enough") || g.LearnAsManager("manager_breakfast") || g.LearnAsManager("nonsense")); // not open yet
        foreach (string t in ForFight) Assert.True(g.LearnAsManager(t), t);
        Assert.False(g.LearnAsManager("manager_bandages")); // the other one was chosen
        Assert.False(g.LearnAsManager("manager_standards")); // as high as it goes
        Assert.True(g.LearnAsManager("manager_name") && g.LearnAsManager("manager_name") && g.LearnAsManager("manager_scouts"));
        Assert.False(g.LearnAsManager("manager_bench")); // nothing left
        foreach (string[] plan in Manager.Plans) Assert.Equal(0, With(plan).ManagerPoints);
        foreach (ManagerTalent t in ManagerTalents.All) for (int n = 1; n <= t.Ranks; n++) output.WriteLine($"{t.Branch} {t.Row}, {t.Name} {n}: {t.Text(n)}");
    }

    [Fact]
    public void AnOldGuildGetsItsLevelAndEveryPoint()
    {
        Guild g = Guild.FoundFive("Test", 1);
        foreach (Member m in g.Members) m.Xp = Prices.XpAt(7);
        string old = Regex.Replace(g.Save(), "\"(ManagerXp|Cents)\":\\d+,?|\"Learned\":\\[\\],?", "").Replace(",}", "}").Replace("\"Version\":4", "\"Version\":3");
        Assert.DoesNotContain("ManagerXp", old);
        Guild back = Guild.Load(old);
        Assert.Equal((7, 6), (back.ManagerLevel, back.ManagerPoints));
        Assert.Equal(1, back.Rival!.ManagerLevel);
        back.ManagerXp += 5;
        Assert.Equal(back.ManagerXp, Guild.Load(back.Save()).ManagerXp); // only once

        // talents that are gone give their point back, and so does what stood on them
        Guild later = With(ForFight);
        later.Learned[0] = "manager_long_gone";
        Guild fixedUp = Guild.Load(later.Save());
        Assert.Equal(["manager_standards"], fixedUp.Learned);
        Assert.Equal(8, fixedUp.ManagerPoints);
    }

    [Fact]
    public void TheFightBranchReachesTheFight()
    {
        Fight plain = With().Begin(Brannoch.Boss, 1), backed = With(ForFight).Begin(Brannoch.Boss, 1);
        float FirstHit(string[] talents) // the same seed, so it is the same hit
        {
            Fight f = With(talents).Begin(Brannoch.Boss, 1);
            while (true) { f.Step(); if (f.Events.Find(e => e.Kind == EventKind.Damage && e.TargetId == "boss") is { Amount: > 0f } hit) return hit.Amount; }
        }
        Assert.Equal(1f, FirstHit(ForFight) / FirstHit([]), 3);
        Assert.Equal(plain.Raiders[0].MaxHp * 1.02f, backed.Raiders[0].MaxHp, 2);
        Assert.Equal(plain.PriceNow(OrderKind.Burn) * 0.9f, backed.PriceNow(OrderKind.Burn), 4);
        RaiderDef healer = Roster.Starting.First(r => r.Id == "mythmaster");
        float Heals(Backing backing) // somebody who is always hurt
        {
            var ache = new BossAbility(new SpellDef("ache", "Ache", School.Arcane, 0f), 2f, 2f) { OnFinish = [new HitRaid("Ache", School.Arcane, 12f)] };
            var f = new Fight(1, Sim.Boss(ache), Sim.Raid(4, Sim.Average).Append(healer).Select(r => r with { MaxHp = 2000f, Backing = backing }));
            while (f.Time < 30f) f.Step();
            return f.Get("mythmaster").HealingDone;
        }
        Assert.Equal(1.03f, Heals(new Backing(Healing: 1.03f)) / Heals(Backing.None), 0.015f);
        Assert.Equal(new Backing(BurnBonus: 20, HealSeconds: 4), With("manager_standards", "manager_standards", "manager_bandages").Backing);

        // the boss gives up at 3%, and not before
        int gaveUp = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            Fight f = With(ForFight).Begin(Brannoch.Boss, seed);
            float last = 1f;
            while (!f.Over && f.Time < 500f) { last = f.Boss.HpFraction; f.Step(); }
            if (!f.Won) continue;
            Assert.Equal(0f, f.Boss.HpFraction);
            Assert.True(last > 0.03f, $"{last}");
            gaveUp++;
        }
        Assert.True(gaveUp > 3);
    }

    [Fact]
    public void ThePurseBranchSavesAndEarns()
    {
        Guild g = With(ForPurse);
        g.Quests.Clear();
        g.Gold = 0;
        int before = g.Gold;
        (int gold, int bounty) = g.Pays(Brannoch.Boss);
        PullReport won = Win(g);
        Assert.Equal((11, 22), (gold, bounty)); // 10 and 20
        Assert.Equal((gold + bounty, bounty), (won.Gold, won.Bounty));
        Assert.Equal(before + won.Gold + won.Sold + won.Quests.Sum(q => q.Gold), g.Gold);

        // five percent of ten gold is half a coin, and two halves are one
        Guild small = With("manager_books");
        Assert.Equal((31, 20), (small.Pays(Brannoch.Boss).Gold + small.Pays(Brannoch.Boss).Bounty, 20 * small.Pays(Brannoch.Boss).Gold / 10));

        g.Gold = 1000;
        g.Supplies.Clear();
        Guild grant = With(ForPurse[..^1]);
        int coins = grant.Gold;
        Assert.True(grant.LearnAsManager("manager_usual"));
        Assert.Equal(coins + 250, grant.Gold);
        Assert.Equal(grant.Gold, Guild.Load(grant.Save()).Gold);
        int potions = g.PriceOf(Guild.Offers[1]);
        Assert.True(g.Buy("potions"));
        Assert.Equal((1000 - potions, 14), (g.Gold, g.PriceOf(Guild.Offers[0])));
        Assert.True(g.Drill(g.Members[0], "composure"));
        Assert.Equal(1000 - 24 - potions, g.Gold);
        Item item = g.Shelf[0];
        Assert.Equal((int)MathF.Round(Prices.ForItem(item) * 0.9f), g.PriceOf(item));
        Assert.True(With("manager_books", "manager_books", "manager_market").SellsFor(item) > Prices.ForSelling(item));
    }

    [Fact]
    public void TheRosterBranchFindsPeople()
    {
        Guild g = With(ForRoster);
        g.Gold = 1000;
        foreach (Member m in g.Members) m.Xp = Prices.XpAt(5);
        Member late = g.Applicants[0];
        Assert.Equal((int)MathF.Round(Prices.ForHiring(late) * 0.9f), g.FeeOf(late));
        Assert.True(g.HireOne(late));
        Assert.Equal(5, Guild.LevelOf(late));

        Guild fresh = With(ForRoster);
        Member bench = fresh.Find("varedan")!;
        fresh.Pick(bench, false);
        Win(fresh);
        Assert.Equal(7, bench.Xp);

        // better faces on the board, over many of them
        float Usual(params string[] talents)
        {
            var seen = new List<float>();
            for (int seed = 0; seed < 25; seed++)
            {
                Guild of = Guild.FoundFive("Test", seed);
                of.ManagerXp = Prices.XpAt(10);
                foreach (string t in talents) of.LearnAsManager(t);
                for (int n = 0; n < 6; n++) { Win(of); seen.AddRange(of.Applicants.Select(a => Guild.Rating(a.Def))); }
            }
            return seen.Average();
        }
        float before = Usual(), after = Usual("manager_name", "manager_name", "manager_scouts");
        output.WriteLine($"faces on the board: {before:0.000}, with scouts {after:0.000}");
        Assert.True(after > before + 0.01f);

        Guild waits = With("manager_name", "manager_name", "manager_patience");
        for (int n = 0; n < 12 && !waits.Applicants.Any(a => a.Stays > 3); n++) Win(waits);
        Assert.Contains(waits.Applicants, a => a.Stays == 5);
    }

    private static readonly delegate* unmanaged[Cdecl]<byte*, int> Open = &Exports.GuildOpen, Learn = &Exports.GuildManagerLearn;
    private static readonly delegate* unmanaged[Cdecl]<RfManager*, int> Ask = &Exports.GuildManager;
    private static readonly delegate* unmanaged[Cdecl]<RfManagerTalent*, int, int> Talents = &Exports.GuildManagerTalents;

    [Fact]
    public void TheBridgeShowsTheTree()
    {
        string file = Path.GetTempFileName();
        try
        {
            Guild g = Guild.FoundFive("Test", 1);
            g.ManagerXp = Prices.XpAt(3) + 4;
            File.WriteAllText(file, g.Save());
            fixed (byte* path = Encoding.UTF8.GetBytes(file + "\0"), books = "manager_books\0"u8, course = "manager_course\0"u8, none = "nothing\0"u8)
            {
                Assert.Equal(1, Open(path));
                RfManager m;
                Assert.Equal(1, Ask(&m));
                Assert.Equal((3, 4, 20, 2, 0, 1), (m.Level, m.Xp, m.XpNeeded, m.Points, m.Spent, m.CanSpend));
                Assert.Equal((1, 0, -1), (Learn(books), Learn(course), Learn(none)));
                var all = stackalloc RfManagerTalent[32];
                Assert.Equal(ManagerTalents.All.Length, Talents(all, 32));
                int at = Array.FindIndex(ManagerTalents.All, t => t.Id == "manager_books");
                Assert.Equal((1, 1, 2, 1, 1), (all[at].Rank, all[at].Spent, all[at].MostRanks, all[at].CanLearn, all[at].Next > 0 ? 1 : 0));
                Assert.Equal(1, Open(path)); // it is saved
                Ask(&m);
                Assert.Equal((1, 1), (m.Points, m.Spent));
            }
        }
        finally { File.Delete(file); File.Delete(file + ".new"); }
    }
}
