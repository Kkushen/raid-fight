using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using RaidFight.Bridge;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>The small guild: win, open the chest, hand out two items, go again.</summary>
[Collection("one open guild")] // the bridge has only one
public unsafe class FiveTests(ITestOutputHelper output)
{
    private static readonly Slot[] Slots = Enum.GetValues<Slot>();

    /// <summary>A won fight against this boss, without playing it.</summary>
    private static PullReport Win(Guild g, EncounterDef boss) => g.Finish(Beaten(boss, g));

    private static Fight Beaten(EncounterDef boss, Guild g)
    {
        // hardly any health, so that only the bookkeeping matters
        var easy = boss with { Tuning = boss.Tuning.Select(t => t with { Health = t.Health * 0.01f }).ToArray() };
        return Sim.Run(g.Pull(easy));
    }

    [Fact]
    public void EveryDropIsAChoiceAndAnUpgrade()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            Guild g = Guild.FoundFive("Test", seed);
            List<Item> drops = Win(g, Brannoch.Boss).Drops;
            Assert.Equal(Loot.DropsFor(5), drops.Count);
            Assert.Equal(drops, g.Unclaimed);
            foreach (Item i in drops)
            {
                Assert.True(i.Main == MainStat.Any == i.Slot is Slot.Ring or Slot.Trinket);
                Assert.NotEmpty(g.Wanting(i));
                Assert.Equal(1, i.Level);
                Assert.True(i.Slot == Slot.Trinket ? i.Boon != Quirk.None && i.Bonus == Bonus.None : i.Slot != Slot.Ring || i.Bonus != Bonus.None);
                Assert.Equal(i.Slot == Slot.Trinket ? 1 : Loot.PointsOf(1), i.Might + i.Amount);
                Assert.True(i.Might > 0 && i.Bonus == Bonus.None == (i.Amount == 0));
            }
        }
    }

    [Fact]
    public void AFullSetComesInAfterAHandfulOfWins()
    {
        int[] half = new int[50], full = new int[50];
        for (int seed = 0; seed < 50; seed++)
        {
            Guild g = Guild.FoundFive("Test", seed);
            for (int win = 1; win <= 60 && full[seed] == 0; win++)
            {
                Win(g, Brannoch.Boss);
                while (g.Unclaimed.Find(i => g.Wanting(i).Count > 0) is Item i) g.Award(i, g.Wanting(i)[0]);
                int worn = g.Members.Sum(m => m.Gear.Count);
                if (half[seed] == 0 && worn >= 13) half[seed] = win;
                if (worn == 25) full[seed] = win;
            }
            Assert.All(g.Members, m => Assert.Equal(m.Gear.Count, m.Gear.Select(i => i.Slot).Distinct().Count()));
        }
        output.WriteLine($"half dressed after {half.Average():0.0} wins, everything filled after {full.Average():0.0} (at most {full.Max()})");
        Assert.All(full, n => Assert.InRange(n, 25 / Loot.DropsFor(5), 40));
    }

    [Fact]
    public void UpgradesStaySmall()
    {
        float Set(EncounterDef boss) => Loot.Power(Slots.Select(s => new Item("x", "", s, Quality.Rare, Loot.LevelOf(boss), MainStat.Any)));
        Assert.Equal(1.05f, Set(Brannoch.Boss), 3);
        Assert.Equal(1.45f, Set(Brannoch.Boss.At(Difficulty.Heroic)), 3);
        Assert.Equal(1.30f, Set(Morvane.Boss), 3);
    }

    [Fact]
    public void GivingAwayHasConsequences()
    {
        Guild g = Guild.FoundFive("Test", 1);
        Member mage = g.Find("cruella")!, hunter = g.Find("yolofant")!, tank = g.Find("varedan")!;
        var ring = new Item("r1", "Ring", Slot.Ring, Quality.Rare, 1, MainStat.Any) { Bonus = Bonus.Crit, Amount = 2 };
        var staff = new Item("s1", "Staff", Slot.Weapon, Quality.Uncommon, 1, MainStat.Intellect) { Kind = WeaponKind.Staff };
        g.Unclaimed.AddRange([ring, staff]);
        (float hers, float his) = (mage.Mood, hunter.Mood);
        g.Award(ring, hunter);
        Assert.True(hunter.Mood > his && mage.Mood < hers, "he is glad, she is not");
        Assert.Equal(new Stats(2, 0, 0), hunter.ForTheFight().Stats);
        Assert.Equal(1.01f, hunter.ForTheFight().Power, 3);
        g.Award(staff, tank); // cannot use it
        Assert.Contains(staff, g.Unclaimed);
        Assert.Empty(tank.Gear);

        // a better ring replaces the old one, which nobody else can have and which turns into gold
        var better = ring with { Id = "r2", Level = 2 };
        g.Unclaimed.Add(better);
        g.Award(better, hunter);
        Assert.Same(better, Assert.Single(hunter.Gear));
        Assert.DoesNotContain(ring, g.Unclaimed);
        Assert.Equal(Prices.Start + Prices.ForSelling(ring), g.Gold);
    }

    [Theory]
    [InlineData(Difficulty.Heroic, 1.93f)]
    [InlineData(Difficulty.Mythic, 2.40f)]
    public void EachStepWantsTheGearFromTheOneBefore(Difficulty difficulty, float gear)
    {
        int Wins(float power) => Enumerable.Range(0, 90).AsParallel().Count(seed =>
        {
            var f = new Fight(seed, Brannoch.Boss.At(difficulty), Roster.Starting.Select(r => r with { Power = power, MaxHp = r.MaxHp * power }));
            var leader = new Leader(seed);
            while (!f.Over && f.Time < 500f) { f.Step(); leader.Lead(f); }
            return f.Won;
        });
        int bare = Wins(gear - 0.05f), ready = Wins(gear);
        output.WriteLine($"{difficulty}: {bare} of 90 with the gear from two steps before, {ready} with the right one");
        Assert.InRange(ready, 40, 85);
        Assert.True(bare < ready * 0.9f);
    }

    [Fact]
    public void LosingNeverSpirals()
    {
        Guild g = Guild.FoundFive("Test", 3);
        g.Members[0].Gear.Add(new Item("x", "Sword", Slot.Weapon, Quality.Uncommon, 1, MainStat.Strength));
        for (int i = 0; i < 30; i++) g.Finish(g.Pull(Brannoch.Boss)); // walks out every time
        output.WriteLine("mood after 30 wipes: " + string.Join(' ', g.Members.Select(m => $"{m.Mood:0.00}")));
        Assert.All(g.Members, m => Assert.InRange(m.Mood, 0.35f, 0.6f));
        Assert.Single(g.Members[0].Gear);
        Assert.Equal((5, Prices.Start), (g.Members.Count, g.Gold));
    }

    [Fact]
    public void BonusStatsDoWhatTheySay()
    {
        // twenty percent of each, far more than there is, so that it shows over the noise of many fights
        (float Damage, float Taken) Measure(Stats stats)
        {
            float dealt = 0, taken = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var f = new Fight(seed, Sim.Boss(new BossAbility(new SpellDef("ache", "Ache", School.Arcane, 0f), 2f, 5f) { OnFinish = [new HitRaid("Ache", School.Arcane, 5f)] }), Sim.Raid(5, Sim.Average).Select(r => r with { Stats = stats }));
                while (f.Time < 60f)
                {
                    f.Step();
                    taken += f.Events.Where(e => e.Kind == EventKind.Damage && e.Text == "Ache").Sum(e => e.Amount);
                }
                dealt += f.Raiders.Sum(r => r.DamageDone);
            }
            return (dealt, taken);
        }
        var plain = Measure(default);
        var crit = Measure(new(20, 0, 0));
        var haste = Measure(new(0, 0, 0, 20));
        string line = $"damage with 20% crit x{crit.Damage / plain.Damage:0.00}; with 20% haste x{haste.Damage / plain.Damage:0.00}";
        output.WriteLine(line);
        Assert.True(crit.Damage / plain.Damage is > 1.12f and < 1.28f, line);
        Assert.True(haste.Damage / plain.Damage is > 1.08f and < 1.22f, line);
        Assert.Equal(1f, haste.Taken / plain.Taken, 0.01f);
    }

    /// <summary>Nobody leads here, so that there is room for gear to matter: with good calls this boss is won anyway.</summary>
    [Fact]
    public void AFullSetHelpsALittle()
    {
        const int seeds = 300;
        int[] steps = [0, 1, 2, 3];
        int[] wins = steps.Select(level => Enumerable.Range(0, seeds).AsParallel().Count(s =>
            Sim.Run(new Fight(s, Brannoch.Boss, Roster.Starting.Select(r => r with { Power = 1f + 0.05f * level }))).Won)).ToArray();
        string line = $"Brannoch without a leader: {string.Join(", ", steps.Select(i => $"{100 * wins[i] / seeds}% at +{5 * i}%"))}";
        output.WriteLine(line);
        Assert.True(wins[3] > wins[0], line);
    }

    [Fact]
    public void EverybodyKeepsTheirOutfit()
    {
        Guild g = Guild.FoundFive("Test", 3);
        Assert.All(g.Members, m => Assert.Equal(0, m.Outfit));
        var worn = new Dictionary<string, int>();
        void Check()
        {
            Member[] all = [.. g.Members, .. g.Applicants];
            Assert.Equal(all.Length, all.Select(m => (m.Def.Class, m.Outfit)).Distinct().Count());
            Assert.All(all, m => Assert.True(m.Outfit >= 0));
            foreach (string gone in worn.Keys.Except(g.Members.Select(m => m.Id)).ToArray()) worn.Remove(gone);
            foreach (Member m in g.Members) Assert.Equal(m.Outfit, worn.TryGetValue(m.Id, out int had) ? had : worn[m.Id] = m.Outfit);
        }
        for (int round = 0; round < 6; round++)
        {
            Check();
            g.Gold = 1000;
            Assert.True(g.Pick(g.Members[0], false));
            Assert.True(g.HireOne(g.Applicants[0])); // they take the free place
            Check();
            if (round % 2 == 1) Assert.True(g.LetGo(g.Members[1]));
            if (g.Party.Count() < Guild.PartySize) g.Pick(g.Members.First(m => !m.InParty), true);
            Win(g, Brannoch.Boss);
            Check();
            g = Guild.Load(g.Save());
        }
        // a save from before there were outfits
        g = Guild.Load(System.Text.RegularExpressions.Regex.Replace(g.Save(), "\"Outfit\":\\d+,?", "").Replace(",}", "}"));
        worn.Clear();
        Check();
    }

    [Fact]
    public void ASaveSurvivesNewClasses()
    {
        Guild g = Guild.FoundFive("Test", 4);
        Member m = g.Find("wurstbrot")!;
        var sword = new Item("x", "Blade", Slot.Weapon, Quality.Uncommon, 1, m.Main) { Kind = WeaponKind.Blades };
        var robe = new Item("y", "Robe", Slot.Upper, Quality.Uncommon, 1, MainStat.Intellect); // from a time when he was a caster
        m.Gear.AddRange([sword, robe]);
        m.Mood = 0.42f;
        m.Def = m.Def with { MaxHp = 12345f, Class = "a class long gone", Talents = ["old_talent"] };
        g.Members.Add(new Member { Def = m.Def with { Id = "forgotten" }, Gear = [sword with { Id = "z" }] });
        Guild back = Guild.Load(g.Save());
        Assert.Equal(Roster.Starting.Select(r => (r.Id, r.Class, r.MaxHp)), back.Members.Select(x => (x.Id, x.Def.Class, x.Def.MaxHp)));
        Assert.Equal((0.42f, "x"), (back.Find("wurstbrot")!.Mood, Assert.Single(back.Find("wurstbrot")!.Gear).Id));
        Assert.Equal(["y", "z"], back.Unclaimed.Select(i => i.Id).Order());
        Assert.Equal(back.Save(), Guild.Load(back.Save()).Save());
        Sim.Run(back.Pull(Brannoch.Boss)); // and they can fight
    }

    // ---- the same through the bridge, the way Unreal does it -----------------------------------------------

    private static readonly delegate* unmanaged[Cdecl]<byte*, int> Open = &Exports.GuildOpen;
    private static readonly delegate* unmanaged[Cdecl]<byte*, int, int, int, int> Fight = &Exports.GuildFight;
    private static readonly delegate* unmanaged[Cdecl]<int, RfItem*, int, int> Finish = &Exports.GuildFinish;
    private static readonly delegate* unmanaged[Cdecl]<RfMember*, int, int> Members = &Exports.GuildMembers;
    private static readonly delegate* unmanaged[Cdecl]<RfItem*, int, int> Chest = &Exports.GuildChest;
    private static readonly delegate* unmanaged[Cdecl]<byte*, RfItem*, int, int> Worn = &Exports.GuildWorn;
    private static readonly delegate* unmanaged[Cdecl]<byte*, RfGain*, int, int> Gains = &Exports.GuildGains;
    private static readonly delegate* unmanaged[Cdecl]<byte*, byte*, int> Give = &Exports.GuildGive, BuyFor = &Exports.GuildBuyFor;
    private static readonly delegate* unmanaged[Cdecl]<int> Share = &Exports.GuildShare, Settle = &Exports.GuildSettle;
    private static readonly delegate* unmanaged[Cdecl]<int, int> Undo = &Exports.GuildUndo;
    private static readonly delegate* unmanaged[Cdecl]<int, int, int> Step = &Exports.Step;
    private static readonly delegate* unmanaged[Cdecl]<int, int> End = &Exports.End;
    private static readonly delegate* unmanaged[Cdecl]<int, byte*, int, int> Text = &Exports.Text;

    private static byte[] C(string s) => Encoding.UTF8.GetBytes(s + "\0");
    private static string Say(int number)
    {
        byte* room = stackalloc byte[256];
        return Encoding.UTF8.GetString(room, Text(number, room, 256));
    }

    [Fact]
    public void TheWholeRoundWorksFromUnrealAndIsSaved()
    {
        string folder = Directory.CreateTempSubdirectory("guild").FullName, file = Path.Combine(folder, "new folder", "guild.json");
        try
        {
            fixed (byte* path = C(file), boss = C("brannoch"), nobody = C("nobody"))
            {
                Assert.Equal(0, Open(path));
                var chest = stackalloc RfItem[16];
                var gains = stackalloc RfGain[8];
                var members = stackalloc RfMember[8];
                Assert.Equal((5, 0), (Members(members, 8), Chest(chest, 16)));

                int won = 0;
                for (int seed = 1; won == 0 && seed < 20; seed++) // the script wins most of them
                {
                    int fight = Fight(boss, 0, seed, 0);
                    Assert.True(fight > 0);
                    while (Step(fight, 1) == 1) { }
                    won = Finish(fight, chest, 16);
                    Assert.Equal(0, Finish(fight, chest, 16)); // nobody is paid twice
                    End(fight);
                }
                Assert.Equal(Loot.DropsFor(5), won);
                Assert.Equal(won, Chest(chest, 16));

                fixed (byte* item = C(Say(chest[0].Id)))
                {
                    Assert.Equal(5, Gains(item, gains, 8));
                    int to = Enumerable.Range(0, 5).MaxBy(i => gains[i].Gain);
                    Assert.Equal((1, chest[0].Power), (gains[to].CanWear, gains[to].Power));
                    Assert.Equal((chest[0].Armour, chest[0].Crit, chest[0].Haste, chest[0].Stamina, chest[0].Spirit),
                        (gains[to].Armour, gains[to].Crit, gains[to].Haste, gains[to].Stamina, gains[to].Spirit));
                    Assert.True(gains[to].Damage + gains[to].Healing > 0 && gains[to].Damage * gains[to].Healing == 0 );
                    Assert.Equal(chest[0].Armour > 0 || chest[0].Stamina > 0, gains[to].Survival > 0);
                    Assert.Equal((0, won, 1), (Undo(0), Share(), Undo(0)));
                    delegate* unmanaged[Cdecl]<byte*, int, int> undoItem = &Exports.GuildUndoItem;
                    Assert.True(undoItem(item, 0) > 0);
                    Assert.Equal((1, 0, 1), (undoItem(item, 1), undoItem(item, 0), Chest(chest, 16)));
                    for (int i = 2; i <= won; i++) Assert.Equal((1, i), (Undo(1), Chest(chest, 16)));
                    Assert.Equal(0, Undo(1));
                    fixed (byte* who = C(Say(gains[to].Member)))
                    {
                        for (int i = 0; i < 5; i++)
                            if (gains[i].CanWear == 0) fixed (byte* wrong = C(Say(gains[i].Member))) Assert.Equal(0, Give(item, wrong));
                        Assert.Equal(-1, Give(item, nobody));
                        Assert.Equal((1, 1, 1), (Give(item, who), Undo(1), Give(item, who)));
                        Assert.Equal((1, 0), (Settle(), Undo(1)));
                        Assert.Equal(0, BuyFor(item, who)); // not on the shelf
                        Assert.Equal(-1, Give(item, who)); // it is gone

                        Assert.Equal(1, Open(path)); // as after a restart
                        var worn = stackalloc RfItem[5];
                        Assert.Equal((won - 1, 1), (Chest(chest, 16), Worn(who, worn, 5)));
                        Members(members, 8);
                        Assert.Equal((1, 1), (members[to].Power - (int)MathF.Round(100 * Prices.Growth(Prices.XpAt(members[to].Level) + members[to].Xp)) - worn[0].Power + 1, worn[0].Power > 0 ? 1 : 0)); // the rest comes with levels
                    }
                }

                File.WriteAllText(file, "{ half a fi");
                Assert.Equal(2, Open(path));
                Assert.Equal("{ half a fi", File.ReadAllText(file + ".broken"));
                Assert.Equal(1, Open(path));
            }
        }
        finally { Directory.Delete(folder, true); }
    }

    [Theory]
    [InlineData(typeof(RfMember)), InlineData(typeof(RfItem)), InlineData(typeof(RfGain)), InlineData(typeof(RfTown)), InlineData(typeof(RfReport))]
    [InlineData(typeof(RfStat)), InlineData(typeof(RfSkill)), InlineData(typeof(RfPick)), InlineData(typeof(RfQuest)), InlineData(typeof(RfOffer)), InlineData(typeof(RfLeader)), InlineData(typeof(RfPool)), InlineData(typeof(RfRival)), InlineData(typeof(RfRung)), InlineData(typeof(RfRound)), InlineData(typeof(RfNews)), InlineData(typeof(RfGroup)), InlineData(typeof(RfOther)), InlineData(typeof(RfManager)), InlineData(typeof(RfManagerTalent))]
    public void TheHeaderDescribesTheSameStructs(Type type)
    {
        string dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "bridge"))) dir = Path.GetDirectoryName(dir)!;
        string body = Regex.Match(File.ReadAllText(Path.Combine(dir, "bridge", "GuildRules.h")), $@"typedef struct {type.Name} \{{(.*?)\}} {type.Name};").Groups[1].Value;
        var inHeader = Regex.Matches(body, @"(int32_t|float)\s+([^;]+);").SelectMany(m => m.Groups[2].Value.Split(',').Select(n => $"{m.Groups[1].Value} {n.Trim()}"));
        Assert.Equal(type.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => $"{(f.FieldType == typeof(int) ? "int32_t" : "float")} {f.Name}"), inHeader);
    }
}
