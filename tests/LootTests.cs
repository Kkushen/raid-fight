using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>What the stats on gear do, and that gear stays with whoever gets it.</summary>
public class LootTests(ITestOutputHelper output)
{
    [Theory, MemberData(nameof(Everybody))]
    public void EverybodyHasAGearGuide(string cls)
    {
        ClassDef c = Classes.Get(cls);
        var member = new Member { Def = new RaiderDef("a", "A", cls, c.Role, c.MaxHp, Sim.Average) };
        Assert.InRange(Sheet.GearGuide(member).Length, 1, 90);
    }

    [Theory, MemberData(nameof(Everybody))]
    public void OneMainStatPerClassAndSpiritOnlyForMana(string cls)
    {
        ClassDef c = Classes.Get(cls);
        var member = new Member { Def = new RaiderDef("a", "A", cls, c.Role, c.MaxHp, Sim.Average) };
        Item ring = Ring(1, 1, Bonus.Spirit, 2);
        Assert.True(ring.Suits(member.Wears));
        var usable = Enum.GetValues<MainStat>().Where(stat =>
            stat != MainStat.Any && (ring with { Main = stat }).Suits(member.Wears));
        Assert.Equal(c.Main, Assert.Single(usable));
        if (cls == "ranger") Assert.Equal(MainStat.Agility, c.Main);
        int expected = c.Resource == Resource.Mana ? 2 : 0;
        Item crit = Ring(1, 1, Bonus.Crit, 1);
        Assert.Equal(expected, Loot.StatChange(member, ring, crit, Bonus.Spirit));
        Assert.Equal(-expected, Loot.StatChange(member, crit, ring, Bonus.Spirit));
        Assert.Equal("Crit pair 1/4", Loot.Trade(member, crit));
        member.Gear.Add(ring with { Slot = Slot.Upper, Id = "coat", Quality = Quality.Rare });
        Assert.Equal("+Calm", Loot.Trade(member, ring));
    }

    private static void CheckBudget(Item item)
    {
        int cap = Loot.PointsOf(item.Level, item.Quality);
        Assert.InRange(item.Total, cap >= 4 ? cap - 1 : cap, cap);
        Assert.InRange(item.Might, 0, cap);
        Assert.Equal(item.Amount, item.Value(item.Bonus));
        Assert.Equal(item.Total, item.Might + Enum.GetValues<Bonus>().Sum(item.Value));
    }

    [Fact]
    public void FourPointsCanSpecialiseOrSpreadWithoutChangingTheItem()
    {
        var rng = new Random(79);
        var boss = Stages.All.Single(s => s.Number == 3).Bosses[0];
        var raid = Enumerable.Repeat(new Wearer(MainStat.Intellect, WeaponKind.Staff), 5).ToArray();
        var rolls = Enumerable.Range(0, 4000).SelectMany(_ => Loot.Drop(boss, raid, rng))
            .Where(i => i.Quality == Quality.Rare && i.Slot == Slot.Weapon).ToArray();
        Assert.Single(rolls.Select(i => i.Name).Distinct());
        Assert.All(rolls, CheckBudget);
        Assert.Contains(rolls, i => i.Might == 0 && i.Amount == 4);
        Assert.Contains(rolls, i => i.Might == 1 && i.Amount == 2 && i.Total == 3);
        Assert.Contains(rolls, i => i.Might == 2 && i.Amount == 2);
        Assert.Contains(rolls, i => i.Might == 1 && i.Amount == 1 && i.Total == 4);
        var guild = Guild.FoundFive("Test", 4);
        guild.Unclaimed.AddRange(rolls.Take(32));
        Assert.Equal(guild.Unclaimed, Guild.Load(guild.Save()).Unclaimed);
    }

    [Fact]
    public void MixedPiecesCountOncePerStatAndKeepBothPairs()
    {
        Member m = Guild.FoundFive("Test", 4).Find("cruella")!;
        Item ring = Ring(4, 0, Bonus.Crit, 2) with { Extra = new Stats(0, 0, 0, 2) };
        m.Gear.Add(ring);
        Assert.Equal("", Loot.Pairs(m));
        Item upper = ring with { Id = "other", Slot = Slot.Upper };
        Assert.Equal("+Speed  +Kill reset", Loot.Trade(m, upper));
        m.Gear.Add(upper);
        Assert.Equal(new Stats(4, 0, 0, 4), Loot.Bonuses(m.Gear));
        Assert.Contains("Speed", Loot.Pairs(m));
        Assert.Contains("Kill reset", Loot.Pairs(m));
    }

    [Theory]
    [InlineData(5, Quality.Uncommon, Quality.Rare)]
    [InlineData(10, Quality.Rare, Quality.Epic)]
    [InlineData(20, Quality.Epic, Quality.Epic)]
    public void RarityFollowsTheSizeOfTheFight(int size, Quality usual, Quality special)
    {
        var raid = Enumerable.Range(0, size).Select(i => Classes.All[i % Classes.All.Length].Wears).ToArray();
        var rng = new Random(172);
        var found = Enumerable.Range(0, 500).SelectMany(_ => Loot.Drop(Halvard.Boss, raid, rng)).ToArray();
        Assert.All(found, i => Assert.True(i.Quality == usual || i.Quality == special));
        if (usual != special)
        {
            Assert.InRange(found.Count(i => i.Quality == usual) / (float)found.Length, .65f, .85f);
            Assert.All(found.Where(i => i.Slot != Slot.Trinket), i => CheckBudget(i));
        }
        Assert.All(found.Where(i => i.Slot == Slot.Trinket), i => Assert.Equal(special, i.Quality));
    }

    [Fact]
    public void GreensGiveStatsButAPairNeedsOneBlue()
    {
        Member m = Guild.FoundFive("Test", 4).Find("cruella")!;
        Item ring = Ring(3, 2, Bonus.Haste, 2) with { Quality = Quality.Uncommon };
        m.Gear = [ring, ring with { Id = "boots", Slot = Slot.Lower }];
        Assert.Equal(4, Loot.Bonuses(m.Gear).Haste);
        Assert.False(Loot.Effects(m).HasFlag(Quirk.Fleet));
        m.Gear[0] = ring with { Quality = Quality.Rare };
        Assert.True(Loot.Effects(m).HasFlag(Quirk.Fleet));
    }

    [Fact]
    public void ArchiveKeepsTheLastTwelvePullsAndTheirAbilityTotals()
    {
        Guild g = Guild.FoundFive("Test", 4);
        Fight f = Sim.Run(g.Pull(Brannoch.Boss));
        for (int i = 0; i < 13; i++) g.Remember(f);
        var history = Guild.Load(g.Save()).History;
        Assert.Equal(12, history.Count);
        Assert.Equal(f.Raiders.Count, history[0].Team.Count);
        foreach (var (r, saved) in f.Raiders.Zip(history[0].Team))
            foreach (var kind in new[] { LogKind.Damage, LogKind.Healing, LogKind.Taken })
                Assert.Equal(f.Sums(kind, r.Id, LogSplit.Ability).Select(a => (a.Key, a.Amount, a.Hits, a.Criticals)),
                    saved.Abilities.Where(a => a.Kind == kind).Select(a => (a.Ability, a.Amount, a.Hits, a.Crits)));
    }

    private static Item Ring(int level, int might, Bonus bonus, int amount, string id = "ring") =>
        new(id, "Ring", Slot.Ring, Quality.Rare, level, MainStat.Any) { Points = might, Bonus = bonus, Amount = amount };

    private static float Yard(string cls, Stats stats, float power = 1f)
    {
        Measurement m = Practice.Measure(cls, [], Classes.Get(cls).Role == Role.Healer ? 5 : 1, seeds: 16, power: power, stats: stats);
        return m.Damage + m.Healing;
    }

    public static IEnumerable<object[]> Everybody => Classes.All.Select(c => c.Id).Distinct().Select(id => new object[] { id });

    /// <summary>The gains the player reads come from a formula. The training yard has to agree with it.</summary>
    [Theory, MemberData(nameof(Everybody))]
    public void WhatTheItemSaysIsWhatTheFightDoes(string cls)
    {
        ClassDef c = Classes.Get(cls);
        var who = new Member { Def = new RaiderDef("a", "A", cls, c.Role, c.MaxHp, Sim.Average) };
        float plain = Yard(cls, default);
        double off = 0;
        Stats[] all = [new(20, 0, 0), new(0, 0, 0, 20), new(20, 0, 0, 20), new(40, 0, 0, 10), new(10, 0, 0, 40), .. c.Resource == Resource.Mana ? new Stats[] { new(10, 0, 30, 10), new(0, 0, 10, 30) } : []];
        foreach (Stats s in all)
        {
            Item[] gear = [Ring(1, 0, Bonus.Crit, s.Crit), Ring(1, 0, Bonus.Haste, s.Haste), Ring(1, 0, Bonus.Spirit, s.Spirit)];
            double real = Yard(cls, s) / plain, said = Loot.Strength(who, gear).Output;
            output.WriteLine($"{s}: {real:0.00}, the item says {said:0.00}");
            off += Math.Abs(said / real - 1) / all.Length;
        }
        Assert.True(off < 0.08, $"{cls} is off by {off:0.0%}");
    }

    /// <summary>What the intro shows of the way ahead.</summary>
    [Theory, MemberData(nameof(Everybody))]
    public void TheWeaponsAheadFitAndGetBetter(string cls)
    {
        Wearer who = Classes.Get(cls).Wears;
        Item[] path = Loot.Path(who);
        Assert.Equal(5, path.Length);
        Assert.All(path, i => Assert.True(i.Suits(who) && i.Name.Length > 0));
        Assert.All(path.Zip(path.Skip(1)), p => Assert.True(p.Second.Might > p.First.Might && p.Second.Amount > p.First.Amount));
    }

    [Fact]
    public void CritAndHasteMakeEachOtherBetter()
    {
        foreach (ClassDef c in Classes.All.DistinctBy(c => c.Id))
        {
            var who = new Member { Def = new RaiderDef("a", "A", c.Id, c.Role, c.MaxHp, Sim.Average) };
            float More(Item wears, Bonus more) => Loot.Strength(who, [wears, Ring(1, 0, more, 10)]).Output / Loot.Strength(who, [wears]).Output;
            Assert.True(More(Ring(1, 0, Bonus.Crit, 30), Bonus.Haste) / More(Ring(1, 0, Bonus.Crit, 30), Bonus.Crit) > More(Ring(1, 0, Bonus.Haste, 30), Bonus.Haste) / More(Ring(1, 0, Bonus.Haste, 30), Bonus.Crit), c.Id);
        }
    }

    [Fact]
    public void StaminaIsHealthAndNothingElse()
    {
        RaiderDef tank = Roster.Starting.First(r => r.Role == Role.Tank);
        Raider Walks(RaiderDef d) => new Fight(1, Brannoch.Boss, [d]).Raiders[0];
        Raider plain = Walks(tank), tough = Walks(tank with { Stats = new(0, 20, 0) }), old = Walks(tank with { Power = 2f }), both = Walks(tank with { Power = 2f, Stats = new(0, 20, 0) });
        Assert.Equal(1.3f, tough.MaxHp / plain.MaxHp, 3);
        Assert.Equal(1.15f, both.MaxHp / old.MaxHp, 3); // worth less, the further they are
    }

    [Fact]
    public void OnlyTanksFindStaminaOnTheirWeaponsAndOnlyCastersSpirit()
    {
        Wearer[] all = [.. Classes.All.Select(c => c.Wears)];
        Item[] found = [.. Enumerable.Range(0, 300).SelectMany(seed => Loot.Drop(Encounters.Get("halvard"), all, new Random(seed)))];
        Assert.All(found.Where(i => i.Slot != Slot.Trinket), i => CheckBudget(i));
        Assert.All(found.Where(i => i.Value(Bonus.Spirit) > 0), i => Assert.True(i.Main is MainStat.Any or MainStat.Intellect));
        Assert.All(found.Where(i => i.Value(Bonus.Stamina) > 0 && i.Slot == Slot.Weapon), i => Assert.Equal(WeaponKind.Shield, i.Kind));
        Assert.True(found.Select(i => i.Bonus).Distinct().Count() == 5 && found.Select(i => i.Might).Distinct().Count() >= 4);
    }

    [Fact]
    public void AHandOverCanBeTakenBackUntilThePlayerIsDone()
    {
        Guild g = Guild.FoundFive("Test", 3);
        Member hunter = g.Find("yolofant")!, mage = g.Find("cruella")!;
        Item first = Ring(1, 2, Bonus.Crit, 2, "a"), better = Ring(3, 3, Bonus.Haste, 5, "b");
        g.Unclaimed.AddRange([first, better]);
        g.Award(first, hunter);
        g.Settled();
        string before = g.Save();
        g.Award(better, hunter);
        Assert.NotEqual(before, g.Save());
        Assert.True(g.TakeBack());
        Assert.Equal(before, g.Save());
        Assert.False(g.CanTakeBack || g.TakeBack()); // the first one is his for good
        Assert.Same(first, hunter.Worn(Slot.Ring));

        g.Award(better, mage);
        g.Gold = 1000;
        Assert.True(g.Buy("stew"));
        Assert.False(g.TakeBack());
    }

    [Fact]
    public void IntellectDoesNotSubstituteForStamina()
    {
        Guild g = Guild.FoundFive("Test", 4);
        Member mage = g.Find("cruella")!;
        mage.Gear.Add(Ring(2, 1, Bonus.Crit, 3, "a"));
        float health = mage.ForTheFight().Health;
        var (output, hp) = Loot.Change(mage, Ring(2, 9, Bonus.Crit, 3, "b"));
        Assert.True(output > 0);
        Assert.Equal(0f, hp);
        mage.Gear[0] = Ring(2, 9, Bonus.Stamina, 4, "c");
        Assert.Equal(health + 0.06f * mage.Def.MaxHp, mage.ForTheFight().Health, 3);
    }

    [Fact]
    public void EarlyPartyDamageGrowsWithoutDoubling()
    {
        float previous = 0f, first = 0f;
        for (int level = 1; level <= 5; level++)
        {
            float damage = Enumerable.Range(0, 120).AsParallel().Average(seed =>
            {
                var f = Sim.Run(new Fight(seed, Sim.Boss(), Party.AnyFive(level, level - 1, seed)), until: 90);
                return f.Raiders.Where(r => r.Role is Role.Melee or Role.Ranged).Sum(r => r.DamageDone) / 90;
            });
            output.WriteLine($"Level {level}, three damage dealers over 90 seconds, {damage:F2} DPS");
            if (level == 1) first = damage;
            else Assert.InRange(damage / previous, 1.03f, 1.16f);
            previous = damage;
        }
        Assert.InRange(previous / first, 1.3f, 1.6f);
    }

    [Fact]
    public void ProgressIsContinuousAndStopsAtTheLevelCap()
    {
        Member m = Guild.FoundFive("Test", 4).Find("cruella")!;
        for (int xp = 0; xp <= 80; xp++)
        {
            m.Xp = xp;
            Assert.Equal(1f + xp * 0.002f, m.Power, 4);
            Assert.Equal(m.Power, m.Vitality, 4);
        }
        Assert.Equal(Prices.Growth(Prices.XpAt(10)), Prices.Growth(10000));
    }

    [Fact]
    public void EarlyDropsNeedAThirdPieceOrMorePoints()
    {
        Assert.Equal([2, 2, 3, 3, 4, 4, 5], Enumerable.Range(1, 7).Select(n => Loot.PointsOf(n, Quality.Uncommon)));
        Assert.Equal([2, 3, 4, 5, 6, 7, 8], Enumerable.Range(1, 7).Select(n => Loot.PointsOf(n)));
        Guild g = Guild.FoundFive("Test", 4);
        Member mage = g.Find("cruella")!;
        Item ring = Ring(1, 1, Bonus.Haste, 1, "a");
        mage.Gear.Add(ring);
        mage.Gear.Add(ring with { Id = "b", Slot = Slot.Upper });
        Assert.False(Loot.Effects(mage).HasFlag(Quirk.Fleet));
        Assert.Equal(1.02f, mage.Vitality, 4);
        Assert.Equal("Haste pair 3/4", Loot.Trade(mage, ring with { Amount = 2 }));
        Assert.Equal("+Speed", Loot.Trade(mage, ring with { Amount = 3 }));
        mage.Gear.RemoveAt(1);
        Assert.Equal("Need 2nd Haste", Loot.Trade(mage, ring with { Amount = 6 }));
    }

    [Fact]
    public void MatchingSecondariesChangeCombatAndSurviveUndoAndReload()
    {
        Guild g = Guild.FoundFive("Test", 4);
        Member caster = g.Find("cruella")!;
        Item upper = Ring(2, 3, Bonus.Haste, 3, "a") with { Slot = Slot.Upper };
        Item lower = upper with { Id = "b", Slot = Slot.Lower };
        Item ring = Ring(2, 3, Bonus.Crit, 3, "c");
        Item swap = lower with { Id = "d", Bonus = Bonus.Crit };
        caster.Gear = [upper, lower, ring];
        g.Unclaimed.Add(swap);
        Assert.True(g.Begin(Brannoch.Boss, 3).Get(caster.Id).Has(Quirk.Fleet));
        Assert.Equal("-Speed  +Kill reset", Loot.Trade(caster, swap));
        g.Award(swap, caster);
        Assert.Equal(Quirk.KillRush, Guild.Load(g.Save()).Find(caster.Id)!.ForTheFight().Boons);
        Assert.True(g.TakeBack());
        Assert.Equal(Quirk.Fleet, caster.ForTheFight().Boons);
        caster.Trait = "feet";
        Assert.Equal("+Kill reset", Loot.Trade(caster, swap));
        Assert.Equal("Already active", Loot.Trade(caster, new Item("t", "Boots", Slot.Trinket, Quality.Epic, 2, MainStat.Any) { Boon = Quirk.Fleet }));
    }

    [Fact]
    public void SharingEvenlyGoesByWhoHasLeast()
    {
        Guild g = Guild.FoundFive("Test", 4);
        Member[] all = [.. g.Members];
        for (int i = 1; i < all.Length; i++) all[i].Gear.Add(new Item($"t{i}", "Trinket", Slot.Trinket, Quality.Epic, i, MainStat.Any));
        g.Unclaimed.AddRange([Ring(1, 2, Bonus.Crit, 2, "a"), Ring(1, 2, Bonus.Haste, 2, "b")]);
        string before = g.Save();
        Assert.Equal(2, g.ShareEvenly());
        Assert.True(all[0].Worn(Slot.Ring) is not null && all[1].Worn(Slot.Ring) is not null);
        Assert.True(g.TakeBack()); // both at once
        Assert.Equal(before, g.Save());
    }

    [Fact]
    public void GearGoesWithWhoeverIsLetGo()
    {
        Guild g = Guild.FoundFive("Test", 5);
        g.Gold = 1000;
        Assert.True(g.HireOne(g.Applicants[0]));
        Member goes = g.Members[^1];
        Item ring = Ring(1, 2, Bonus.Crit, 2);
        g.Unclaimed.Add(ring);
        g.Award(ring, goes);
        Assert.True(g.LetGo(goes));
        Assert.Same(ring, goes.Worn(Slot.Ring));
        Assert.Empty(g.Unclaimed);
        Item offered = g.Shelf[0];
        Member to = g.Wanting(offered)[0];
        Assert.True(g.BuyFor(offered.Id, to) && to.Gear.Contains(offered) && !g.CanTakeBack);
    }

    [Fact]
    public void OldSavesKeepTheirGear()
    {
        Guild g = Guild.FoundFive("Test", 6);
        g.Members[0].Gear.Add(new Item("a", "Ring", Slot.Ring, Quality.Rare, 3, MainStat.Any) { Bonus = Bonus.Stamina, Amount = 3 });
        Item now = Guild.Load(g.Save().Replace("\"Bonus\":\"Stamina\"", "\"Bonus\":\"Toughness\"")).Members[0].Gear[0];
        Assert.Equal((Bonus.Stamina, 3, 5), (now.Bonus, now.Might, now.Amount));
    }

    /// <summary>A stage wants four of five things from the stage before. Nothing passes down any more, so the drops have to be enough.</summary>
    [Fact]
    public void AStageOrSoOfFourWinsDressesAParty()
    {
        const int guilds = 60, wins = 4;
        double[] best = new double[6], even = new double[6];
        foreach (bool fair in new[] { false, true })
            for (int seed = 0; seed < guilds; seed++)
            {
                Guild g = Guild.FoundFive("Test", seed);
                var rng = new Random(seed);
                foreach (Stage stage in Stages.All.Where(s => s.Size == 5))
                {
                    for (int win = 0; win < wins; win++)
                    {
                        g.Unclaimed.AddRange(Loot.Drop(stage.Bosses.ElementAt(win % stage.Bosses.Count()), [.. g.Party.Select(m => m.Wears)], rng, i => g.Wanting(i).Count > 0));
                        if (fair) g.ShareEvenly(); else g.GiveAll();
                    }
                    (fair ? even : best)[stage.Number] += g.Party.Average(m => m.GearLevel) / guilds;
                }
            }
        for (int s = 1; s <= 5; s++) output.WriteLine($"after stage {s}: {best[s]:0.0} by most gain, {even[s]:0.0} shared evenly. The next stage expects {0.8 * s:0.0}");
        Assert.All(Enumerable.Range(1, 5), s => Assert.True(best[s] > 0.8 * s - 0.7));
    }
}
