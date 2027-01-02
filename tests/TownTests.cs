using System.Text;
using RaidFight.Bridge;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>What happens between two fights: levels, skills, talents, quests, the merchant and the roster.</summary>
[Collection("one open guild")] // the bridge has only one
public unsafe class TownTests(ITestOutputHelper output)
{
    private static Guild New(int seed = 1) => Guild.FoundFive("Test", seed);

    /// <summary>A won fight with hardly any boss health, so that only the bookkeeping matters.</summary>
    private static PullReport Win(Guild g, EncounterDef? boss = null)
    {
        boss ??= Brannoch.Boss;
        return g.Finish(Sim.Run(g.Begin(boss with { Tuning = [.. boss.Tuning.Select(t => t with { Health = t.Health * 0.01f })] }, g.Rolls)));
    }

    private static Fight Play(Guild g, EncounterDef boss, int seed)
    {
        Fight f = g.Begin(boss, seed);
        var leader = new Leader(seed);
        while (!f.Over && f.Time < 500f) { f.Step(); leader.Lead(f); }
        return f;
    }

    // ---- items ------------------------------------------------------------------------------------------

    [Fact]
    public void WeaponsFitWhoeverUsesThem()
    {
        var kinds = Roster.Starting.ToDictionary(r => r.Id, r => Classes.Get(r.Class).Wears.Weapon);
        Assert.Equal([WeaponKind.Shield, WeaponKind.Staff, WeaponKind.Blades, WeaponKind.Staff, WeaponKind.Bow], Roster.Starting.Select(r => kinds[r.Id]));
        Wearer[] everybody = [.. Classes.All.Select(c => c.Wears)];
        var looks = new HashSet<string>();
        foreach (EncounterDef boss in Encounters.All)
            for (int seed = 0; seed < 300; seed++)
                foreach (Item i in Loot.Drop(boss, everybody, new Random(seed)))
                {
                    Assert.Equal(i.Slot == Slot.Weapon, i.Kind != WeaponKind.None);
                    Assert.Contains(everybody, w => i.Suits(w));
                    Assert.StartsWith(boss.Id + "_", Loot.Look(i));
                    looks.Add(Loot.Look(i));
                }
        output.WriteLine($"{looks.Count} pictures: {string.Join(' ', looks.Where(l => l.StartsWith("brannoch")).Order())}");
        Assert.Equal((Encounters.Five.Length + Encounters.Raids.Length) * 15, looks.Count);
    }

    // ---- stats and skills ---------------------------------------------------------------------------------

    [Fact]
    public void EveryStatIsExplained()
    {
        foreach (Member m in New().Members)
        {
            m.Gear.Add(new Item("x", "Ring", Slot.Ring, Quality.Rare, 3, MainStat.Any) { Bonus = Bonus.Crit, Amount = 4 });
            output.WriteLine($"\n{m.Name}, {m.Def.Class}");
            foreach (StatLine l in Sheet.Of(m))
            {
                output.WriteLine($"  {l.Name} {l.Value}: {l.Means} {l.Now}{(l.DrillPrice > 0 ? $" ({l.DrillPrice} gold: {l.AfterDrill})" : "")}");
                Assert.All(new[] { l.Name, l.Value, l.Means, l.Now }, Assert.NotEmpty);
                Assert.True(l.DrillPrice == 0 || l.AfterDrill != l.Now);
            }
            Assert.Contains("1.03", $"{m.Power:0.00}".Replace(',', '.'));
        }
    }

    [Fact]
    public void EverySpellSaysWhatItDoesAndARankShows()
    {
        foreach (ClassDef c in Classes.All)
            foreach (SpellDef s in c.Kit)
            {
                string now = Skills.Describe(s, c, 1f), next = Skills.Describe(Skills.Trained(s, 1), c, 1f);
                output.WriteLine($"{c.Name}, {s.Name}: {now}");
                Assert.NotEmpty(now);
                Assert.True(Skills.CanTrain(s) == (now != next), $"{s.Name}: {now} / {next}");
            }
    }

    [Fact]
    public void TheSheetTellsTheTruthAboutOrders()
    {
        // the time between an order and the first one who follows it, against what the sheet says
        float Measure(float discipline)
        {
            var times = new List<float>();
            for (int seed = 0; seed < 40; seed++)
            {
                var f = new Fight(seed, Sim.Boss(), Sim.Raid(1, Sim.Average with { Discipline = discipline }));
                f.Step();
                f.Issue(new Order(f.Raiders[0].Id, OrderKind.Hold));
                float from = f.Time;
                while (f.Time < from + 3f) { f.Step(); if (f.Events.Any(e => e.Kind == EventKind.OrderFollowed)) { times.Add(f.Time - from); break; } }
            }
            return times.Average();
        }
        foreach (float d in new[] { 0.2f, 0.9f }) Assert.Equal(Habits.FollowsAfter(Sim.Average with { Discipline = d }), Measure(d), 0.12f);
    }

    [Fact]
    public void TrainingAndCritsWorkInTheFight()
    {
        float Damage(RaiderDef who)
        {
            float sum = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var f = new Fight(seed, Sim.Boss(), [who]);
                while (f.Time < 60f) f.Step();
                sum += f.Raiders[0].DamageDone;
            }
            return sum;
        }
        foreach (string id in new[] { "wurstbrot", "cruella", "yolofant" })
        {
            RaiderDef r = Roster.Starting.First(x => x.Id == id);
            float plain = Damage(r);
            float all = Damage(r with { Ranks = Classes.Get(r.Class).Kit.ToDictionary(s => s.Id, _ => 3) }), crit = Damage(r with { Stats = new Stats(20, 0, 0) });
            string line = $"{r.Class}: everything trained x{all / plain:0.00}, 20% crit x{crit / plain:0.00}";
            output.WriteLine(line);
            Assert.True(all / plain is > 1.07f and < 1.25f, line);
            Assert.True(crit / plain is > 1.12f and < 1.4f, line);
        }
    }

    [Fact]
    public void LevelsOpenTalentsAndGivePoints()
    {
        Guild g = New();
        Member m = g.Find("cruella")!;
        Assert.Equal((1, 0, 0), (Guild.LevelOf(m), Guild.PointsOf(m), g.Undecided(m)));
        g.Learn(m, 1, "pyromancer_ignite");
        Assert.Empty(m.Def.Talents); // not yet
        Assert.False(g.Train(m, "fireball"));
        m.Xp = Prices.XpAt(4);
        Assert.Equal((4, 3, 5), (Guild.LevelOf(m), Guild.PointsOf(m), g.Undecided(m)));
        g.Learn(m, 0, "pyromancer_heat");
        g.Learn(m, 1, "pyromancer_ignite");
        g.Learn(m, 1, "pyromancer_fourth"); // instead
        g.Learn(m, 3, "pyromancer_steps");  // too early
        Assert.Contains("pyromancer_fourth", m.Def.Talents);
        Assert.DoesNotContain(m.Def.Talents, t => t is "pyromancer_ignite" or "pyromancer_steps");
        Assert.True(g.Train(m, "fireball") && g.Train(m, "fireball") && g.Train(m, "fireball"));
        Assert.False(g.Train(m, "pyroblast")); // no points left
        Assert.Equal(0, g.Undecided(m));
        SpellDef fireball = g.Begin(Brannoch.Boss, 1).Raiders.First(r => r.Id == "cruella").Kit.First(s => s.Id == "fireball");
        Assert.Equal(14f * 1.09f, fireball.Amount, 3);
        Guild.Unlearn(m);
        Assert.Equal(3, Guild.PointsOf(m));

        // points in a spell that came with a talent return when the talent goes
        Member healer = g.Find("mythmaster")!;
        healer.Xp = Prices.XpAt(6);
        g.Learn(healer, 3, "wildkeeper_swiftmend");
        Assert.True(g.Train(healer, "swiftmend"));
        g.Learn(healer, 3, "wildkeeper_thorns");
        Assert.Equal(5, Guild.PointsOf(healer));
    }

    // ---- quests and money -----------------------------------------------------------------------------------

    [Fact]
    public void FightsPayAndQuestsPayMore()
    {
        Guild g = New();
        Assert.Equal((Prices.Start, 3), (g.Gold, g.Quests.Count));
        PullReport first = Win(g), second = Win(g);
        Assert.Equal((30, 20, 10, 0), (first.Gold, first.Bounty, second.Gold, second.Bounty)); // nobody beat him before
        Assert.Contains(first.Quests, q => q.Kind == QuestKind.Wins);
        Assert.Contains(first.Quests, q => q.Kind == QuestKind.Reach);
        Assert.Equal(Prices.Start + 40 + first.Quests.Concat(second.Quests).Sum(q => q.Gold) + first.Sold + second.Sold, g.Gold);
        Assert.Equal(3, g.Quests.Count);
        Assert.Equal(3, g.Quests.Select(q => q.Kind).Distinct().Count());
        Quest sent = g.Quests[0];
        Assert.True(g.SwapQuest(sent.Id));
        Assert.NotEqual(sent.Kind, g.Quests[0].Kind);
        Assert.False(g.SwapQuest(g.Quests[0].Id)); // once between two fights
    }

    [Fact]
    public void QuestsNeverAskForTheUnknownOrTheImpossible()
    {
        int[] took = new int[7], done = new int[7];
        for (int seed = 0; seed < 12; seed++)
        {
            Guild g = New(seed);
            var since = new Dictionary<string, int>();
            for (int n = 0; n < 40; n++)
            {
                EncounterDef boss = n < 15 ? Brannoch.Boss : Encounters.Five[1];
                foreach (Quest q in g.Quests) { since.TryAdd(q.Id, n); Assert.True(n >= 15 || q.Boss is "" or "brannoch"); Assert.NotEmpty(q.Name + q.Text); }
                foreach (Quest q in g.Finish(Play(g, boss, seed * 100 + n)).Quests) { took[(int)q.Kind] += n + 1 - since[q.Id]; done[(int)q.Kind]++; }
                Manager.Tend(g);
            }
        }
        foreach (QuestKind k in Enum.GetValues<QuestKind>()) output.WriteLine($"{k}: done {done[(int)k]} times, after {(float)took[(int)k] / Math.Max(1, done[(int)k]):0.0} fights");
        Assert.All(done, n => Assert.True(n > 0));
    }

    [Fact]
    public void WhatIsEpicHasToBeWon()
    {
        for (int seed = 0; seed < 40; seed++) Assert.DoesNotContain(Guild.FoundFive("Test", seed).Shelf, i => i.Quality >= Quality.Epic);
        HashSet<string> Carries(EncounterDef boss) => [.. Enumerable.Range(0, 200).SelectMany(seed => Loot.Drop(boss, [new Wearer(MainStat.Agility, WeaponKind.Bow)], new Random(seed))).Select(i => i.Name)];
        Assert.Contains("Pebble That Said No", Carries(Gravemaw.Boss));
        Assert.DoesNotContain("Pebble That Said No", Carries(Gorrum.Boss));

        // An older save can still have one on the shelf.
        Guild g = New();
        g.Shelf.Add(new Item("old", "Pebble That Said No", Slot.Trinket, Quality.Epic, 2, MainStat.Any) { Points = 2, Boon = Quirk.CheatDeath, From = Gorrum.Boss.Name });
        Assert.DoesNotContain(Guild.Load(g.Save()).Shelf, i => i.Id == "old");
    }

    [Fact]
    public void TheMerchantTakesGoldAndGivesSomething()
    {
        Guild g = New();
        Assert.Equal(3, g.Shelf.Count);
        Item item = g.Shelf[0];
        Assert.NotEmpty(g.Wanting(item));
        g.Gold = 0;
        Assert.False(g.Buy(item.Id) || g.Buy("stew") || g.Drill(g.Members[0], "composure"));
        g.Gold = 1000;
        Assert.True(g.Buy(item.Id) && g.Buy("stew") && g.Buy("potions"));
        Assert.False(g.Buy("salts"));
        Assert.False(g.Buy("stew"));
        Assert.Equal(1000 - Prices.ForItem(item) - Prices.Stew - Prices.Potions, g.Gold);
        Assert.Contains(item, g.Unclaimed);
        Assert.True(Prices.ForSelling(item) < Prices.ForItem(item));
        Fight f = g.Begin(Brannoch.Boss, 1);
        Assert.Equal((1, 1.01f, 1), (f.Raises, f.Raiders[0].Def.Power, f.Raiders[0].Potions));
        Assert.Same(f, Sim.Run(f));
        g.Finish(f);
        Assert.Empty(g.Supplies);

        Member m = g.Find("wurstbrot")!;
        float before = m.Def.Personality.Awareness;
        Assert.True(g.Drill(m, "awareness"));
        Assert.Equal(before + 0.05f, m.Def.Personality.Awareness, 3);
        Assert.False(g.Drill(m, "greed"));
    }

    [Fact]
    public void PotionsAreDrunkOnce()
    {
        var f = new Fight(1, Sim.Boss(new BossAbility(new SpellDef("ache", "Ache", School.Arcane, 0f), 2f, 2f) { OnFinish = [new HitRaid("Ache", School.Arcane, 12f)] }), Sim.Raid(5, Sim.Average).Select(r => r with { Potions = 1 }));
        var drunk = new List<string>();
        while (!f.Over && f.Time < 200f) { f.Step(); drunk.AddRange(f.Events.Where(e => e.Kind == EventKind.Heal && e.Text == "Healing Potion").Select(e => e.SourceId)); }
        Assert.NotEmpty(drunk);
        Assert.Equal(drunk.Count, drunk.Distinct().Count());
    }

    // ---- the roster -----------------------------------------------------------------------------------------

    [Fact]
    public void ABenchCanBeHiredAndSwappedIn()
    {
        Guild g = New();
        g.Gold = 1000;
        Assert.False(g.LetGo(g.Members[0])); // never below five
        Member late = g.Applicants[0];
        Assert.True(g.HireOne(late));
        Assert.False(late.InParty || g.Pick(late, true)); // full
        Member tank = g.Find("varedan")!;
        Assert.True(g.Pick(tank, false));
        Assert.True(g.Pick(late, true));
        if (late.Role != Role.Tank) Assert.Equal("Nobody can hold the boss.", g.Warning);
        Fight f = g.Begin(Brannoch.Boss, 1);
        Assert.Contains(f.Raiders, r => r.Id == late.Id);
        Assert.DoesNotContain(f.Raiders, r => r.Id == tank.Id);
        int knew = late.Xp;
        Win(g);
        Assert.Equal(5, tank.Xp); // the bench learns by watching
        Assert.InRange(late.Xp - knew, 10, 12); // some learn faster
        Guild back = Guild.Load(g.Save());
        Assert.Equal(g.Save(), back.Save());
        Assert.Equal(6, back.Members.Count);
        Assert.True(back.LetGo(back.Find("varedan")!));
        Assert.Equal(5, Guild.Load(back.Save()).Members.Count); // and nobody sneaks back in
    }

    [Fact]
    public void CallsHaveABestMomentForEverybody()
    {
        foreach ((string who, Personality p, float best) in new[] { ("sharp", Sim.Sharp, 3f), ("average", Sim.Average, 4f), ("sloppy", Sim.Sloppy, 5.5f) })
        {
            (float latest, float earliest) = Habits.CallWindow(p);
            output.WriteLine($"{who}: best {Habits.BestCall(p):0.0} s ahead, half as good at {latest:0.0} and {earliest:0.0}; follows after {Habits.FollowsAfter(p):0.00} s, notices after {Habits.NoticesAfter(p):0.00} s");
            Assert.Equal(best, Habits.BestCall(p), 0.1f);
            Assert.Equal((1f, 0.5f, 0.5f), (Habits.CallFits(p, Habits.BestCall(p)), MathF.Round(Habits.CallFits(p, latest), 3), MathF.Round(Habits.CallFits(p, earliest), 3)));
            Assert.InRange(latest, 0.5f, best);
        }
        // drills widen it on both sides
        Personality more = Sim.Average with { Awareness = 0.65f, Discipline = 0.65f };
        Assert.True(Habits.CallWindow(more).Latest < Habits.CallWindow(Sim.Average).Latest && Habits.CallFits(more, 9f) > Habits.CallFits(Sim.Average, 9f));
    }

    [Fact]
    public void TwoOfAClassAreTwoPeople()
    {
        var apart = new List<float>(); var ratings = new List<float>(); var fees = new List<int>();
        var examples = new List<string>();
        for (int seed = 0; seed < 100; seed++)
        {
            Guild g = New(seed);
            Assert.All(g.Members.Concat(g.Applicants), m => Assert.NotNull(m.Born));
            Assert.Equal(["tough", "learner", "wind", "sharp", "feet"], g.Members.Select(m => m.Trait));
            foreach (Member a in g.Applicants)
            {
                ratings.Add(Guild.Rating(a.Def)); fees.Add(Prices.ForHiring(a));
                foreach (Member m in g.Members.Where(m => m.Def.Class == a.Def.Class))
                {
                    apart.Add(Guild.Apart(m.Def, a.Def));
                    Assert.NotEqual(m.Trait, a.Trait);
                    if (a.Def.Class == "ranger" && examples.Count < 4) examples.Add($"{a.Name}, {a.Def.Temper}, {a.Born!.Name}, {Prices.ForHiring(a)} gold: starts to run after {Habits.NoticesAfter(a.Def.Personality):0.0} s, follows after {Habits.FollowsAfter(a.Def.Personality):0.0} s, best call {Habits.BestCall(a.Def.Personality):0.0} s ahead");
                }
            }
        }
        output.WriteLine($"differ by {apart.Average():0.00} in one habit, at least {apart.Min():0.00}; rating {ratings.Min():0.00} to {ratings.Max():0.00}, fee {fees.Min()} to {fees.Max()}");
        examples.ForEach(output.WriteLine);
        Assert.True(apart.Min() > 0.25f && apart.Average() > 0.4f);
        Assert.True(ratings.Max() - ratings.Min() > 0.4f);
    }

    [Fact]
    public void TraitsReachTheFightButNotTheGear()
    {
        Guild g = New();
        Fight f = g.Begin(Brannoch.Boss, 1);
        Assert.Equal(new Stats(4, 0, 0), f.Get("cruella").Def.Stats);
        Assert.True(f.Get("yolofant").Has(Quirk.Fleet) && f.Get("wurstbrot").Has(Quirk.HealingDefense));
        Assert.Equal(default, g.Find("cruella")!.Stats);
        Win(g);
        Assert.True(g.Find("mythmaster")!.Xp > g.Find("varedan")!.Xp);
    }

    [Fact]
    public void ACoLeaderCostsAFeeAndAShareOfEveryWin()
    {
        var all = new List<CoLead>();
        for (int seed = 0; seed < 100; seed++) all.AddRange(New(seed).LeadersForHire);
        foreach (CoLead l in all.DistinctBy(l => l.Temper).OrderBy(l => l.Fee)) output.WriteLine($"{l.Name}, {l.Temper}: {l.Fee} gold and {l.Share}% a win. {l.Text}");
        Assert.True(all.Min(l => l.Booking) <= 15 && all.Max(l => l.Booking) >= 85);
        Assert.All(all, l => Assert.Equal(6 * l.Booking, l.Fee));
        Assert.All(all, l => Assert.True(l.Share is >= 10 and <= 40 && l.Skill.Best != l.Skill.Blind && l.Skill.AttentionFor(l.Skill.Best) > 3f * l.Skill.AttentionFor(l.Skill.Blind)));

        Guild g = New();
        CoLead who = g.LeadersForHire[0];
        Assert.Null(g.Begin(Brannoch.Boss, 1).CoLeader);
        g.Gold = who.Fee - 1;
        Assert.False(g.HireLeader(who.Id));
        g.Gold++;
        Assert.True(g.HireLeader(who.Id));
        Assert.Equal((0, who.Skill), (g.Gold, g.Begin(Brannoch.Boss, 1).CoLeader));
        PullReport won = Win(g);
        Assert.Equal((30, 30 * who.Share / 100), (won.Gold + won.Shared, won.Shared));
        Assert.Equal((who.Skill, who.Xp), (Guild.Load(g.Save()).CoLeader!.Skill, 10));
        int gold = g.Gold;
        PullReport lost = g.Finish(g.Begin(Brannoch.Boss, 1)); // walked out
        Assert.Equal((0, gold), (lost.Shared, g.Gold - lost.Quests.Sum(q => q.Gold) - lost.Sold));
        Assert.True(g.Lead(who, 0));
        Assert.Equal((null, 0), (g.Begin(Brannoch.Boss, 1).CoLeader, Win(g).Shared));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GuestBookingIsForOneAttempt(bool win)
    {
        Guild g = New();
        CoLead guest = g.LeadersForHire[0];
        g.Gold = guest.Booking - 1;
        Assert.False(g.HireLeader(guest.Id, true));
        g.Gold++;
        Assert.True(g.HireLeader(guest.Id, true));
        Assert.Equal(0, g.Gold);
        Assert.True(g.LetGo(guest));
        Assert.Equal(guest.Booking, g.Gold);
        Assert.True(g.HireLeader(guest.Id, true));
        g = Guild.Load(g.Save());
        Assert.True(g.CoLeader!.Guest);
        Assert.False(g.Lead(g.CoLeader, 0));
        Assert.Equal(guest.Skill, g.Begin(Brannoch.Boss, 2).CoLeader);
        PullReport report = win ? Win(g) : g.Finish(g.Begin(Brannoch.Boss, 2));
        Assert.Equal(guest.Name, report.Leader);
        Assert.Equal(win, report.Shared > 0);
        Assert.Empty(g.Staff);
        Assert.Null(g.Begin(Brannoch.Boss, 3).CoLeader);
    }

    [Fact]
    public void TourIsPerGuildAndSurvivesLoading()
    {
        Guild g = New();
        Assert.Equal(0, g.HallTour);
        Assert.True(g.Draft(0));
        Assert.True(g.VisitStation(6));
        Assert.True(g.VisitStation(4));
        g = Guild.Load(g.Save());
        Assert.False(g.VisitStation(4));
        Assert.Equal(47, g.HallTour);
        for (int i = 0; i < 6; i++) g.VisitStation(i);
        Assert.Equal(0, g.HallTour);
    }

    [Fact]
    public void ACoLeaderLearnsAndStays()
    {
        Guild g = New(3);
        g.Gold = 1000;
        CoLead who = g.LeadersForHire[0];
        Assert.False(g.DrillLeader(who, "attention") || g.TeachLeader(who, "lead_eyes"));
        g.HireLeader(who.Id);
        (int fee, int share) = (who.Fee, who.Share);
        Assert.False(g.TeachLeader(who, "lead_stopwatch")); // too early
        g.Gold = 1000;
        for (int i = 0; i < Prices.MostDrills; i++) Assert.True(g.DrillLeader(who, new[] { "attention", "late", "off", "cool" }.First(who.CanDrill)));
        Assert.False(g.DrillLeader(who, "attention") || g.DrillLeader(who, "nonsense"));
        Assert.Equal(1000 - Enumerable.Range(0, Prices.MostDrills).Sum(Prices.ForDrill), g.Gold);
        for (int i = 0; i < 10; i++) Win(g, Encounters.Five[^1]);
        Assert.Null(g.CoLeader);
        Assert.False(g.Lead(who, 1));
        Assert.Equal(0, Guild.Load(g.Save()).Staff.Single().FightsLeft);
        Assert.True(g.HireLeader(who.Id));
        for (int i = 0; i < 2; i++) Win(g, Encounters.Five[^1]);
        Assert.True(g.CoLeader == who && who.Level >= 6 && who.Undecided == 3);
        Assert.True(g.TeachLeader(who, "lead_stopwatch") && g.TeachLeader(who, "lead_tongue") && g.TeachLeader(who, "lead_eyes") && g.TeachLeader(who, "lead_calm"));
        Assert.Equal(["lead_tongue", "lead_eyes", "lead_calm"], who.Talents); // one of each row

        LeadSkill now = g.Begin(Brannoch.Boss, 1).CoLeader!;
        Assert.True(now.Rating > who.Skill.Rating && now.Cool < who.Skill.Cool && now.Late < who.Skill.Late && now.Blind == now.Best);
        Assert.Equal((fee, share), (who.Fee, who.Share));
        CoLead again = Guild.Load(g.Save()).CoLeader!;
        Assert.Equal((now, who.Level, who.Text), (again.Leads, again.Level, again.Text));
        Assert.True(g.TeachLeader(who, "lead_calm") && who.Undecided == 1); // dropped again

        int xp = who.Xp;
        Assert.True(g.Lead(who, 0));
        Win(g);
        Assert.Equal(xp, who.Xp); // nobody learns at home
        Assert.Equal(8, who.FightsLeft);
        g.Gold = 1000;
        g.HireLeader(g.LeadersForHire[0].Id);
        Assert.DoesNotContain(who.Id, g.LeadersForHire.Select(l => l.Id).Append(g.CoLeader!.Id));
    }

    [Fact]
    public void ACoLeaderFromAnOldSaveCanLearnToo()
    {
        Guild g = New(3);
        g.Gold = 1000;
        g.HireLeader(g.LeadersForHire[0].Id);
        var save = System.Text.Json.Nodes.JsonNode.Parse(g.Save())!;
        var led = save["Staff"]![0]!.AsObject();
        foreach (string later in new[] { "Xp", "Drills", "Talents" }) Assert.True(led.Remove(later));
        Assert.True(led["Skill"]!.AsObject().Remove("Cool"));
        save["CoLeader"] = save["Staff"]![0]!.DeepClone();
        save["Staff"] = new System.Text.Json.Nodes.JsonArray();
        save["CoLeaderComes"] = true;
        Guild old = Guild.Load(save.ToJsonString());
        Assert.DoesNotContain("\"CoLeaderComes\"", old.Save());
        Assert.Equal((1f, 1, g.CoLeader!.Skill.Attention), (old.CoLeader!.Leads.Cool, old.CoLeader.Level, old.CoLeader.Leads.Attention));
        Assert.True(old.DrillLeader(old.CoLeader, "attention"));
    }

    [Fact]
    public void ThereIsTimeToSaveUpForAGoodCoLeader()
    {
        Guild g = New(5);
        var good = new List<string>();
        for (int i = 0; i < 12; i++)
        {
            Assert.True(g.LeadersForHire.Count == 2 && g.LeadersForHire[0].Skill.Rating < g.LeadersForHire[1].Skill.Rating);
            good.Add(g.LeadersForHire[1].Id);
            Win(g);
        }
        Assert.Equal(4, good.Distinct().Count());
        Assert.All(good.GroupBy(x => x), x => Assert.Equal(3, x.Count()));
    }

    /// <summary>Improving anything on the sheet helps, whoever it is.</summary>
    [Fact]
    public void NoLessonMakesACoLeaderWorse()
    {
        for (int seed = 0; seed < 100; seed++)
            foreach (CoLead l in New(seed).LeadersForHire)
            {
                foreach (StatLine line in l.Sheet()) Assert.True(line.DrillPrice == 0 || line.AfterDrill != line.Now, $"{l.Skill}: {line}");
                IEnumerable<CoLead> better = CoLead.Tree.SelectMany(r => r).Select(t => l with { Talents = [t.Id] })
                    .Concat(new[] { "attention", "late", "off", "cool" }.Select(h => l with { Drills = [h, h, h, h, h, h] }));
                Assert.All(better.Select(b => b.Leads), b => Assert.True(b.Attention >= l.Skill.Attention && b.Late <= l.Skill.Late && b.Off <= l.Skill.Off && b.Cool <= l.Skill.Cool && b.Rating >= l.Skill.Rating));
            }
    }

    [Fact]
    public void GateGearKeepsItsRollsOnLoad()
    {
        Guild g = New(4);
        Item radio = new("legacy", "Brannoch's Lost Voice", Slot.Trinket, Quality.Epic, 2, MainStat.Any)
            { Points = 2, Boon = Quirk.QuickKick, From = Brannoch.Boss.Name };
        g.Unclaimed.Add(radio);
        Guild back = Guild.Load(g.Save());
        Assert.Contains(radio with { Name = "Brannoch's Scrambler" }, back.Unclaimed);
        Assert.Contains(radio with { Name = "Brannoch's Scrambler" }, Guild.Load(back.Save()).Unclaimed);
    }

    [Fact]
    public void AnOldSaveGetsTheNewThings()
    {
        Guild g = New(4);
        g.Members = [.. Roster.Starting.Select(r => new Member { Def = r, Kills = 4 })];
        g.Find("yolofant")!.Gear.Add(new Item("a", "Hinge-Iron Edge", Slot.Weapon, Quality.Uncommon, 1, MainStat.Agility) { From = Brannoch.Boss.Name });
        g.Unclaimed.Add(new Item("b", "Splintered Crossbar", Slot.Weapon, Quality.Uncommon, 1, MainStat.Strength) { From = Brannoch.Boss.Name });
        (g.Version, g.Gold, g.Quests, g.Shelf, g.Applicants) = (0, 0, [], [], []);
        Guild back = Guild.Load(g.Save());
        Assert.Equal((Prices.Start, 3, 3, 5), (back.Gold, back.Quests.Count, back.Shelf.Count, back.Applicants.Count));
        Assert.Equal(("Relay Bow", "Iris Guard"), (back.Find("yolofant")!.Gear[0].Name, back.Unclaimed[0].Name));
        Assert.All(back.Members, m => Assert.Equal((3, 2), (Guild.LevelOf(m), m.Def.Talents.Count))); // four wins open two rows, and both offer a choice
        Assert.Equal(back.Save(), Guild.Load(back.Save()).Save());
    }

    [Fact]
    public void ItemsFollowABossWhoGotANewName()
    {
        Guild g = New(4);
        g.Unclaimed.Add(new Item("a", "Morvane's Claws", Slot.Weapon, Quality.Uncommon, 1, MainStat.Agility) { From = "Morvane, the Ashbound", Kind = WeaponKind.Blades });
        g.Unclaimed.Add(new Item("b", "Milk Teeth", Slot.Weapon, Quality.Uncommon, 1, MainStat.Agility) { From = "Ashka, Mother of the Pack", Kind = WeaponKind.Blades });
        Guild back = Guild.Load(g.Save());
        Assert.Equal([("Torrick's Claws", Morvane.Boss.Name), ("Milk Teeth", Encounters.Get("ashka").Name)], back.Unclaimed.Select(i => (i.Name, i.From)));
    }

    // ---- how it all plays out ---------------------------------------------------------------------------------

    /// <summary>Plays the loop with a scripted leader. The numbers are what the later balancing starts from.</summary>
    [Fact]
    public void AnEveningOfFights()
    {
        const int guilds = 16, fights = 40;
        var gold = new float[guilds, fights]; var level = new float[guilds, fights]; var gear = new float[guilds, fights]; var step = new float[guilds, fights]; var earned = new float[guilds];
        Parallel.For(0, guilds, i =>
        {
            Guild g = New(i);
            int next = 0;
            for (int n = 0; n < fights; n++)
            {
                PullReport r = g.Finish(Play(g, Encounters.Five[next], i * 1000 + n));
                earned[i] += r.Gold + r.Quests.Sum(q => q.Gold) + r.Sold;
                if (r.Won && next < Encounters.Five.Length - 1) next++;
                Manager.Tend(g);
                (gold[i, n], level[i, n], gear[i, n], step[i, n]) = (g.Gold, (float)g.Members.Average(m => Guild.LevelOf(m)), (float)g.Members.Average(m => m.Power), next);
            }
        });
        float At(float[,] of, int n) => Enumerable.Range(0, guilds).Average(i => of[i, n]);
        foreach (int n in new[] { 0, 1, 2, 4, 7, 9, 14, 19, 29, 39 }) output.WriteLine($"after {n + 1} fights: {At(step, n):0.0} bosses beaten, level {At(level, n):0.0}, gear x{At(gear, n):0.000}, {At(gold, n):0} gold left");
        output.WriteLine($"{earned.Average() / fights:0} gold earned a fight");
        Assert.InRange(At(level, 9), 2f, 7f);
        Assert.InRange(At(level, 39), 5f, 10f);
    }

    /// <summary>The very first fight, with nobody trained: it has to be winnable.</summary>
    [Fact]
    public void ANewGuildCanWinItsFirstFight()
    {
        int Wins(Func<Guild> guild) => Enumerable.Range(0, 60).AsParallel().Count(s => Play(guild(), Brannoch.Boss, s).Won);
        int led = Wins(() => New());
        int alone = Enumerable.Range(0, 60).AsParallel().Count(s => Sim.Run(New().Begin(Brannoch.Boss, s)).Won);
        output.WriteLine($"new guild: {led} of 60 with a leader, {alone} without");
        Assert.InRange(led, 42, 60);
    }

    // ---- through the bridge -----------------------------------------------------------------------------------

    private static byte[] C(string s) => Encoding.UTF8.GetBytes(s + "\0");
    private static string Say(int number)
    {
        delegate* unmanaged[Cdecl]<int, byte*, int, int> text = &Exports.Text;
        byte* room = stackalloc byte[512];
        return Encoding.UTF8.GetString(room, text(number, room, 512));
    }

    [Fact]
    public void TheTownWorksFromUnreal()
    {
        delegate* unmanaged[Cdecl]<byte*, int> open = &Exports.GuildOpen, buy = &Exports.GuildBuy, sell = &Exports.GuildSell, swap = &Exports.GuildSwap, hire = &Exports.GuildHire;
        delegate* unmanaged[Cdecl]<RfTown*, int> town = &Exports.GuildTown;
        delegate* unmanaged[Cdecl]<RfReport*, RfQuest*, int, int> report = &Exports.GuildReport;
        delegate* unmanaged[Cdecl]<RfQuest*, int, int> quests = &Exports.GuildQuests;
        delegate* unmanaged[Cdecl]<RfOffer*, int, int> shop = &Exports.GuildShop;
        delegate* unmanaged[Cdecl]<RfItem*, int, int> shelf = &Exports.GuildShelf, chest = &Exports.GuildChest;
        delegate* unmanaged[Cdecl]<RfMember*, int, int> recruits = &Exports.GuildRecruits, members = &Exports.GuildMembers;
        delegate* unmanaged[Cdecl]<byte*, RfStat*, int, int> stats = &Exports.GuildStats;
        delegate* unmanaged[Cdecl]<byte*, RfSkill*, int, int> skills = &Exports.GuildSkills;
        delegate* unmanaged[Cdecl]<byte*, RfPick*, int, int> talents = &Exports.GuildTalents;
        delegate* unmanaged[Cdecl]<byte*, byte*, int> train = &Exports.GuildTrain, learn = &Exports.GuildLearn, drill = &Exports.GuildDrill;
        delegate* unmanaged[Cdecl]<byte*, int, int> pick = &Exports.GuildPick;

        string folder = Directory.CreateTempSubdirectory("town").FullName, file = Path.Combine(folder, "guild.json");
        try
        {
            Guild g = New();
            g.Gold = 500;
            g.Find("cruella")!.Xp = Prices.XpAt(3);
            File.WriteAllText(file, g.Save());
            fixed (byte* path = C(file), her = C("cruella"), fireball = C("fireball"), ignite = C("pyromancer_ignite"), hers = C("pyromancer_long"), nonsense = C("nonsense"), awareness = C("awareness"), stew = C("stew"))
            {
                Assert.Equal(1, open(path));
                RfTown t; RfReport r;
                var q = stackalloc RfQuest[4]; var o = stackalloc RfOffer[8]; var i = stackalloc RfItem[8]; var m = stackalloc RfMember[12]; var s = stackalloc RfStat[16]; var k = stackalloc RfSkill[12]; var p = stackalloc RfPick[12];
                Assert.Equal((0, 500, 5, 1, 0), (town(&t), t.Gold, t.InParty, t.CanSwap, t.Warning));
                Assert.Equal(0, report(&r, q, 4));
                Assert.Equal((3, 3, 3, 5), (quests(q, 4), shop(o, 8), shelf(i, 8), recruits(m, 12)));
                fixed (byte* quest = C(Say(q[0].Id))) Assert.Equal((1, 0), (swap(quest), 0));
                fixed (byte* who = C(Say(m[0].Id)))
                {
                    Assert.True(stats(who, s, 16) >= 8);
                    Assert.Equal(1, hire(who));
                    Assert.Equal((0, 6), (pick(who, 1), members(m, 12)));
                    Assert.Equal((1, 0), (m[3].InParty, m[5].InParty));
                    Assert.Equal((3, 2), (m[3].Level, m[3].Points));
                }
                int price = i[0].Price;
                fixed (byte* item = C(Say(i[0].Id)))
                {
                    Assert.Equal((1, 1), (buy(item), chest(i, 8)));
                    Assert.True(i[0].Price < price);
                    Assert.Equal(i[0].Price, sell(item));
                }
                Assert.Equal((1, 0), (buy(stew), buy(stew)));
                Assert.Equal((1, 0, -1), (learn(her, ignite), learn(her, hers), learn(her, nonsense)));
                Assert.Equal(11, talents(her, p, 12));
                Assert.Equal((0, 1, 1, 0, 5), (p[0].Chosen, p[3].Chosen, p[3].Open, p[4].Open, p[4].OpensAt));
                Assert.Equal((1, 0), (train(her, fireball), train(her, nonsense)));
                Assert.Equal(7, skills(her, k, 12));
                Assert.Equal(("Interrupt", "Stops an interruptible cast. 27 m. 14 s cooldown.", 0), (Say(k[6].Name), Say(k[6].Text), k[6].CanTrain));
                Assert.Equal((1, "Hits for 15.6. Hurts for 1.11 every second for 4 s. Adds 1 to embers. Costs 2 mana. Takes 2 s to cast."), (k[4].Rank, Say(k[4].Text)));
                Assert.Equal(1, drill(her, awareness));
                delegate* unmanaged[Cdecl]<RfLeader*, int, int> leaders = &Exports.GuildLeaders;
                delegate* unmanaged[Cdecl]<byte*, int> lead = &Exports.GuildLeaderHire;
                delegate* unmanaged[Cdecl]<byte*, int, int> leads = &Exports.GuildLeaderLead;
                var l = stackalloc RfLeader[4];
                Assert.Equal((2, 0), (leaders(l, 4), l[0].Hired));
                fixed (byte* leader = C(Say(l[0].Id))) Assert.Equal((1, 2, 1, 1), (lead(leader), leaders(l, 4), l[0].Hired, l[0].Comes));
                fixed (byte* leader = C(Say(l[0].Id))) Assert.Equal((1, 2, 0), (leads(leader, 0), leaders(l, 4), l[0].Comes));
                Assert.Equal((1, 0, 20, 0), (l[0].Level, l[0].Xp, l[0].XpNext, l[0].Undecided));
                delegate* unmanaged[Cdecl]<byte*, RfStat*, int, int> leaderStats = &Exports.GuildLeaderStats;
                delegate* unmanaged[Cdecl]<byte*, RfPick*, int, int> leaderTalents = &Exports.GuildLeaderTalents;
                delegate* unmanaged[Cdecl]<byte*, byte*, int> train2 = &Exports.GuildLeaderTrain, teach = &Exports.GuildLeaderTeach;
                var ls = stackalloc RfStat[8];
                fixed (byte* first = C(Say(l[0].Id)), other = C(Say(l[1].Id)), cool = C("cool"), calm = C("lead_calm"))
                {
                    Assert.Equal((4, 4, 6, -1), (leaderStats(first, ls, 8), leaderStats(other, ls, 8), leaderTalents(first, p, 8), leaderStats(nonsense, ls, 8)));
                    Assert.Equal((0, 0, 0, 2), (p[0].Open, p[0].Chosen, p[1].Row, p[0].OpensAt));
                    Assert.Equal((0, 0), (teach(first, calm), train2(first, nonsense)));
                }
                town(&t);
                Assert.InRange(t.BestCall, 3f, 6f);
                delegate* unmanaged[Cdecl]<RfPool*, int> pool = &Exports.GuildPool;
                delegate* unmanaged[Cdecl]<int, int> seek = &Exports.GuildSeek;
                delegate* unmanaged[Cdecl]<RfRival*, int> rival = &Exports.GuildRival;
                delegate* unmanaged[Cdecl]<RfMember*, int, int> theirs = &Exports.GuildRivalMembers;
                delegate* unmanaged[Cdecl]<RfRung*, int, int> ladder = &Exports.GuildLadder;
                delegate* unmanaged[Cdecl]<RfRound*, int, int> rounds = &Exports.GuildRounds;
                delegate* unmanaged[Cdecl]<RfNews*, int, int> news = &Exports.GuildNews;
                RfPool free; RfRival them; var rungs = stackalloc RfRung[42]; var fought = stackalloc RfRound[4]; var told = stackalloc RfNews[4];
                Assert.Equal((0, -1, 1, 0, -1, 0), (pool(&free), free.Seeks, seek(1), seek(1), seek(9), pool(&free)));
                Assert.True(free.Seeks == 1 && free.Free > 100 && free.Free == free.Tanks + free.Healers + free.Melee + free.Ranged);
                Assert.Equal((0, 42, 0, 5, 42, 0), (rival(&them), them.Bosses, them.OurBosses, theirs(m, 12), ladder(rungs, 42), rounds(fought, 4)));
                fixed (byte* other = C(Say(m[0].Id))) Assert.True(stats(other, s, 16) >= 8 && hire(other) == -1); // looking is free
                delegate* unmanaged[Cdecl]<byte*, int, int, int, int> fight = &Exports.GuildFight;
                delegate* unmanaged[Cdecl]<int, RfItem*, int, int> finish = &Exports.GuildFinish;
                fixed (byte* brannoch = C("brannoch")) Assert.Equal(0, finish(fight(brannoch, 0, 1, 0), i, 8));
                Assert.Equal((1, "Brannoch, Gatebreaker"), (rounds(fought, 4), Say(fought[0].Name)));
                Assert.Equal((1, "Brannoch, Gatebreaker", 0), (fought[0].Round, Say(fought[0].OurBoss), fought[0].OurWin));
                Assert.True(ladder(rungs, 42) == 42 && rungs[0].TheirWins == fought[0].Won && rungs[0].First == 2 * fought[0].Won && news(told, 4) >= 2);
                Assert.Equal((0, 1, "Raids need a Longhouse."), (rungs[0].IsRaid, rungs[10].IsRaid, Say(rungs[10].Locked)));
                delegate* unmanaged[Cdecl]<RfNews*, int, int, int> ending = &Exports.GuildEnding;
                delegate* unmanaged[Cdecl]<int> endRead = &Exports.GuildEndRead;
                Assert.Equal((0, 0, 4), (ending(told, 4, 0), endRead(), ending(told, 4, 1)));
                Assert.StartsWith("The last ride leaves", Say(told[0].Text));
                delegate* unmanaged[Cdecl]<int> grow = &Exports.GuildGrow, fillRaid = &Exports.GuildRaidFill;
                fixed (byte* raidBoss = C("morvane")) Assert.Equal((0, 0, -1), (grow(), fillRaid(), fight(raidBoss, 0, 1, 0)));
                town(&t);
                Assert.Equal((10, 0, "Back Room", "Longhouse", 120, 16, 10, "Beat 4 bosses first."), (t.MostRaiders, t.RaidSize, Say(t.HallName), Say(t.NextHall), t.NextPrice, t.NextRoom, t.NextRaid, Say(t.NextNeeds)));
                Assert.Equal(1, open(path)); // all of it was saved
                Assert.Equal(6, members(m, 12));
                Assert.Equal(1, m[3].Points);
            }
        }
        finally { Directory.Delete(folder, true); }
    }
}
