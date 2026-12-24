using System.Numerics;
using RaidFight.Sim;

namespace Tests;

/// <summary>Classes that nobody can see yet: complete, balanced, and doing what their text says.</summary>
public class DraftTests
{
    private static readonly EnemyDef Pest = new("pest", "Pest", "", 60f) { Speed = 3f, Reach = 2f, MeleeDamage = 1f };

    private static BossAbility Adds(int n, float health = 1e5f) =>
        new(new SpellDef("s", "s", School.Shadow, 0.1f), 1f, 1e6f) { OnFinish = [new Summon(Pest with { Health = health }, n)] };

    /// <summary>A normal group of five in which one raider of the same role is replaced.</summary>
    private static Fight With(string cls, string talent, EncounterDef boss, int seed = 1)
    {
        RaiderDef[] raid = Sim.Raid(5, Sim.Average, seed);
        ClassDef c = Classes.Get(cls);
        int at = Array.FindIndex(raid, r => r.Role == c.Role);
        raid[at] = raid[at] with { Id = "me", Class = cls, MaxHp = c.MaxHp, Talents = talent == "" ? [] : [talent] };
        return new Fight(seed, boss, raid);
    }

    private static float Dps(ClassDef c, int targets) => Practice.Measure(c.Id, [], targets).Damage;

    [Fact]
    public void DraftsAreCompleteAndNobodyMeetsThem()
    {
        Assert.All(Drafts.All, c =>
        {
            Assert.InRange(c.Kit.Length, 3, 7);
            Assert.Equal([1, 2, 1, 3, 1, 2], c.Tree.Select(row => row.Length));
            Assert.Same(c, Classes.Get(c.Id));
        });
        ClassDef[] both = [.. Classes.All, .. Drafts.All];
        string[] talents = both.SelectMany(c => c.Tree).SelectMany(r => r).Select(t => t.Id).ToArray();
        Assert.Equal(both.Length, both.Select(c => c.Id).Distinct().Count());
        Assert.Equal(talents.Length, talents.Distinct().Count());
        Assert.DoesNotContain(Enumerable.Range(0, 40).SelectMany(s => Roster.Generate(s, 20)), r => Drafts.All.Any(d => d.Id == r.Class));
    }

    [Fact]
    public void TheyDealAsMuchAsTheOthersToOneTarget()
    {
        float usual = Classes.All.Where(c => c.Role is Role.Melee or Role.Ranged).Average(c => Dps(c, 1));
        Assert.All(Drafts.All.Where(c => c.Role is Role.Melee or Role.Ranged), c => Assert.InRange(Dps(c, 1), usual * 0.85f, usual * 1.15f));
    }

    [Fact]
    public void EverySpellAndTalentOfADraftMatters()
    {
        var wrong = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(Drafts.All, c =>
        {
            var used = new HashSet<string>();
            Dictionary<string, int> plain = [];
            Fight Real(int seed, string[] talents)
            {
                RaiderDef[] raid = Roster.Generate(seed, 10).Select(r => r with { Talents = [] }).ToArray();
                int at = Array.FindIndex(raid, r => r.Role == c.Role);
                raid[at] = raid[at] with { Id = "me", Class = c.Id, MaxHp = c.MaxHp, Talents = talents };
                return new Fight(seed, Encounters.All[seed % Encounters.All.Length], raid);
            }
            foreach (string[] talents in c.Tree.SelectMany(r => r).Select(t => new[] { t.Id }))
            {
                bool matters = false;
                for (int seed = 0; seed < (matters ? 12 : 60); seed++)
                {
                    Sim.Run(Real(seed, talents), f => { foreach (FightEvent e in f.Events) if (e.SourceId == "me" && e.Kind == EventKind.CastDone) used.Add(e.Text!); });
                    if (matters) continue;
                    if (!plain.TryGetValue($"{seed}", out int before)) plain[$"{seed}"] = before = Sim.Fingerprint(Real(seed, []));
                    matters = Sim.Fingerprint(Real(seed, talents)) != before;
                }
                if (!matters) wrong.Add($"{talents[0]} changes nothing");
                foreach (SpellDef s in Talents.Apply(c, talents).Kit) if (!used.Contains(s.Id)) wrong.Add($"{s.Id} is never used");
            }
        });
        Assert.Empty(wrong.Distinct());
    }

    // ---- Nightfang ------------------------------------------------------------------------

    [Fact]
    public void NightfangBleedsEverybodyNearby()
    {
        int most = 0;
        Sim.Run(With("nightfang", "", Sim.Boss(Adds(4))), f =>
            most = Math.Max(most, f.Enemies.Count(e => e.Auras.Any(a => a.Id == "open_wound" && a.SourceId == "me"))), 60f);
        Assert.True(most >= 3, $"only {most} were bleeding");
        Assert.True(Dps(Classes.Get("nightfang"), 5) > Dps(Classes.Get("nightfang"), 1) * 1.7f);
    }

    [Fact]
    public void AFeastMakesWoundsHurtTwiceAsFastAndHealsHer()
    {
        List<float> feasting = [], normal = [];
        float healed = 0f, last = 0f;
        bool before = false;
        Fight fight = With("nightfang", "", Sim.Boss());
        Sim.Run(fight, f =>
        {
            Raider me = f.Get("me");
            me.Hp = me.MaxHp * 0.5f;
            bool now = me.FindAura("crimson_feast") is not null;
            foreach (FightEvent e in f.Events.Where(e => e.SourceId == "me" && e.Text == "Open Wound"))
            {
                if (e.Kind == EventKind.Heal) { Assert.Equal(1f, e.Amount, 0.01f); healed++; }
                if (e.Kind != EventKind.Damage) continue;
                if (now == before && f.Time - last < 1.5f) (now ? feasting : normal).Add(f.Time - last);
                (before, last) = (now, f.Time);
            }
        }, 100f);
        Assert.Equal(1f, normal.Average(), 0.05f);
        Assert.Equal(0.5f, feasting.Skip(1).Average(), 0.08f);
        Assert.InRange(healed, 20f, 36f); // two feasts of 8 seconds
    }

    [Fact]
    public void VeilSharpensOneSliceAndAddsLetGo()
    {
        var slices = new List<float>();
        int veils = 0;
        Sim.Run(With("nightfang", "", Sim.Boss(Adds(3))), f =>
        {
            foreach (FightEvent e in f.Events.Where(e => e.SourceId == "me"))
            {
                if (e.Kind == EventKind.Damage && e.Text == "Slice") slices.Add(e.Amount);
                if (e.Kind != EventKind.CastDone || e.Text != "veil") continue;
                veils++;
                Assert.DoesNotContain(f.Enemies, a => !a.IsBoss && a.Alive && a.TargetId == "me");
            }
        }, 100f);
        Assert.True(veils >= 3);
        Assert.All(slices, d => Assert.True(MathF.Abs(d - 8f) < 0.01f || MathF.Abs(d - 18f) < 0.01f, $"a slice of {d}"));
        Assert.InRange(slices.Count(d => d > 10f), veils - 1, veils);
    }

    [Fact]
    public void RedMistCarriesTheBleedOn()
    {
        int Jumps(string talent)
        {
            int jumps = 0;
            for (int seed = 0; seed < 8; seed++)
                Sim.Run(With("nightfang", talent, Sim.Boss(Adds(5, 60f)), seed), f =>
                {
                    foreach (FightEvent d in f.Events.Where(e => e.Kind == EventKind.Death && f.Find(e.SourceId) is Enemy))
                        if (f.Events.Any(e => e.Kind == EventKind.AuraRemoved && e.SourceId == "me" && e.TargetId == d.SourceId && e.Text == "open_wound")
                            && f.Events.Any(e => e.Kind == EventKind.AuraApplied && e.SourceId == "me" && e.TargetId != d.SourceId && e.Text == "open_wound")
                            && !f.Events.Any(e => e.Kind == EventKind.CastDone && e.SourceId == "me")) jumps++;
                }, 60f);
            return jumps;
        }
        Assert.Equal(0, Jumps(""));
        Assert.True(Jumps("nightfang_mist") > 0);
    }

    [Fact]
    public void SheStepsBehindAFarTarget()
    {
        Fight f = With("nightfang", "", Sim.Boss());
        Sim.Run(f, until: 40f);
        f.Get("me").Pos = new Vector2(0, 16f);
        bool stepped = false;
        Sim.Run(f, x => stepped |= x.Events.Any(e => e.Kind == EventKind.Leap && e.Text == "mist_step"), 43f);
        Assert.True(stepped);
        Assert.True(Vector2.Distance(f.Get("me").Pos, f.Boss.Pos) < f.Boss.Reach + 2f);
    }

    // ---- Reaver ---------------------------------------------------------------------------

    [Fact]
    public void FrenzyMakesHimFasterUntilHeStops()
    {
        Fight f = With("reaver", "", Sim.Boss());
        var hacks = new List<float>();
        void Watch(Fight x) { if (x.Events.Any(e => e.Kind == EventKind.CastDone && e.SourceId == "me" && e.Text == "hack")) hacks.Add(x.Time); }
        Sim.Run(f, Watch, 40f);
        Assert.Equal(10, f.Get("me").FindAura("frenzy")!.Stacks);
        Assert.InRange(hacks[^1] - hacks[^11], 9.5f, 12.8f); // ten swings
        f.Get("me").NextActionAt = f.Time + 6f;
        Sim.Run(f, until: f.Time + 5.5f);
        Assert.Null(f.Get("me").FindAura("frenzy"));
        hacks.Clear();
        Sim.Run(f, Watch, f.Time + 6f);
        Assert.InRange(hacks[1] - hacks[0], 1.35f, 1.8f); // and slowly again
    }

    [Fact]
    public void ARoarBringsAllTheFrenzyAtOnce()
    {
        Fight f = Practice.Begin("reaver", [], 1, 1);
        f.Perform(0);
        Sim.Run(f, until: 6f);
        Assert.Equal(10, f.Raiders[0].FindAura("frenzy")?.Stacks);
    }

    // ---- Frostweaver ----------------------------------------------------------------------

    [Fact]
    public void ShatterNeedsFrostAndHitsTheOthersForLess()
    {
        var hits = new List<float>();
        Fight f = Practice.Begin("frostweaver", [], 3, 1);
        f.Rotates = true;
        Sim.Run(f, x => hits.AddRange(x.Events.Where(e => e.Kind == EventKind.Damage && e.Text == "Shatter").Select(e => e.Amount)), 60f);
        Assert.Contains(hits, d => MathF.Abs(d - 36f) < 0.01f);
        Assert.Contains(hits, d => MathF.Abs(d - 12f) < 0.01f);
        Assert.All(hits, d => Assert.True(MathF.Abs(d - 36f) < 0.01f || MathF.Abs(d - 12f) < 0.01f));
    }

    [Fact]
    public void IceHoldsAddsButNoBoss()
    {
        bool held = false;
        var spots = new Dictionary<string, Vector2>();
        Sim.Run(With("frostweaver", "", Sim.Boss(Adds(4))), f =>
        {
            Assert.Null(f.Boss.FindAura("frozen"));
            foreach (Enemy e in f.Enemies.Where(e => e.FindAura("frozen") is { } a && a.AppliedAt < f.Time - 0.1f))
            {
                held = true;
                Assert.True(Vector2.Distance(e.Pos, spots[e.Id]) < 0.01f);
            }
            foreach (Enemy e in f.Enemies) spots[e.Id] = e.Pos;
        }, 60f);
        Assert.True(held);
    }

    // ---- Sunwing --------------------------------------------------------------------------

    [Fact]
    public void NothingHurtsHerInTheAir()
    {
        EncounterDef rain = Sim.Boss(new BossAbility(new SpellDef("rain", "Rain", School.Fire, 0.1f), 1f, 1f) { OnFinish = [new HitRaid("Rain", School.Fire, 1f)] });
        int inTheAir = 0, elsewhere = 0;
        Sim.Run(With("sunwing", "", rain), f =>
        {
            bool flying = f.Get("me").Casting is { Aloft: true };
            bool hurt = f.Events.Any(e => e.Kind == EventKind.Damage && e.TargetId == "me" && e.Text == "Rain");
            if (flying) { inTheAir++; Assert.False(hurt); }
            else if (hurt) elsewhere++;
        }, 60f);
        Assert.True(inTheAir > 40 && elsewhere > 10);
    }

    // ---- Hexweaver ------------------------------------------------------------------------

    [Fact]
    public void HexweaverKeepsSeveralEnemiesCursed()
    {
        int most = 0;
        Sim.Run(With("hexweaver", "", Sim.Boss(Adds(4))), f =>
            most = Math.Max(most, f.Enemies.Count(e => e.Auras.Any(a => a.Id == "rot" && a.SourceId == "me"))), 60f);
        Assert.True(most >= 4, $"only {most} were cursed");
    }

    // ---- Revenant -------------------------------------------------------------------------

    [Fact]
    public void EveryFourthSoulHitsHarderAndThenTheyComeBack()
    {
        var order = new List<string>();
        Fight f = Practice.Begin("revenant", [], 1, 1);
        f.Rotates = true;
        Sim.Run(f, x => order.AddRange(x.Events.Where(e => e.Kind == EventKind.CastDone && e.SourceId == x.Raiders[0].Id && e.Text is "soul_bolt" or "last_soul" or "gather_souls").Select(e => e.Text!)), 40f);
        int first = order.IndexOf("last_soul");
        string[] round = ["gather_souls", "soul_bolt", "soul_bolt", "soul_bolt", "last_soul"];
        Assert.Equal([.. round, .. round], order.Skip(first + 1).Take(10));
    }

    [Fact]
    public void OnlyTheRevenantHitsHisMarkHarder()
    {
        List<float> marked = [], plain = [], others = [];
        Sim.Run(With("revenant", "", Sim.Boss()), f =>
        {
            Assert.InRange(f.Get("me").Charges, 0, 4);
            if (f.Get("me").FindAura("shadow_form") is not null) return;
            bool on = f.Boss.FindAura("soul_mark") is not null;
            foreach (FightEvent e in f.Events.Where(e => e.Kind == EventKind.Damage && e.TargetId == "boss"))
            {
                if (e.SourceId == "me" && e.Text == "Soul Bolt") (on ? marked : plain).Add(e.Amount);
                else if (on && e.Text == "Quick Shot") others.Add(e.Amount);
            }
        }, 60f);
        Assert.NotEmpty(marked);
        Assert.Equal(plain.Min() * 1.5f, marked.Min(), 0.05f);
        Assert.All(others, d => Assert.InRange(d, 0f, 11.5f));
    }

    [Fact]
    public void HisDamageHealsWhoeverIsHurtMost()
    {
        Fight f = With("revenant", "", Sim.Boss());
        Raider friend = f.Raiders.First(r => r.Role == Role.Healer);
        float healed = 0f;
        Sim.Run(f, x =>
        {
            friend.Hp = friend.MaxHp * 0.2f;
            healed += x.Events.Where(e => e.Kind == EventKind.Heal && e.SourceId == "me" && e.TargetId == friend.Id).Sum(e => e.Amount);
        }, 60f);
        Assert.InRange(healed / f.Get("me").DamageDone, 0.13f, 0.16f);
    }

    // ---- Tinker ---------------------------------------------------------------------------

    [Fact]
    public void PoisonHurtsThoseWhoStandCloseToItsCarrier()
    {
        Dictionary<string, float> one = Parts("tinker", 1), three = Parts("tinker", 3);
        Assert.True(three["Toxic Spit"] > one["Toxic Spit"] * 1.5f);
        Assert.Equal(one["Turret"], three["Turret"], 0.3f); // while a turret has one target at a time
    }

    [Fact]
    public void GadgetsComeByThemselvesUpToThree()
    {
        Fight f = Practice.Begin("tinker", [], 1, 1);
        Sim.Run(f, until: 6.5f);
        int early = f.Raiders[0].Charges;
        Sim.Run(f, until: 40f);
        Assert.InRange(early, 0, 1);
        Assert.Equal(3, f.Raiders[0].Charges);
    }

    private static Dictionary<string, float> Parts(string cls, int targets) =>
        Practice.Measure(cls, [], targets).Parts.ToDictionary(p => p.Name, p => p.Amount);

    // ---- Warden ---------------------------------------------------------------------------

    /// <summary>A boss that hits its tank for 30 before armour every second and does nothing else.</summary>
    private static EncounterDef Bruiser(params BossAbility[] more) => Sim.Boss(more) with { Boss = Sim.Boss(more).Boss with { MeleeDamage = 30f } };

    [Fact]
    public void EveryHitGivesTheWardenRageAndHerGuardLeavesAShield()
    {
        float most = 0f, rage = 0f, before = 0f;
        bool blow = false;
        Sim.Run(With("warden", "", Bruiser()), f =>
        {
            Raider me = f.Get("me");
            me.Hp = me.MaxHp;
            if (f.Events.Any(e => e.Kind == EventKind.Damage && e.TargetId == "me") && !f.Events.Any(e => e.Kind == EventKind.CastDone && e.SourceId == "me")) rage = Math.Max(rage, me.Fuel - before);
            before = me.Fuel;
            most = Math.Max(most, me.FindAura("stored_shield")?.AbsorbLeft ?? 0f);
            blow |= f.Events.Any(e => e.SourceId == "me" && e.Text == "Guard Blow");
        }, 60f);
        Assert.Equal(5f, rage, 0.01f);
        Assert.InRange(most, 5f, 40f);
        Assert.True(blow);
    }

    [Fact]
    public void NothingThrowsAnUnstoppableWarden()
    {
        BossAbility push = new(new SpellDef("push", "Push", School.Physical, 0.1f), 2f, 2f) { OnFinish = [new Repel(6f)] };
        int stood = 0, flew = 0;
        Sim.Run(With("warden", "", Sim.Boss(push)), f =>
        {
            Raider me = f.Get("me");
            if (f.Time < 20f) me.Hp = me.MaxHp * 0.35f; // so that she wants it
            bool thrown = f.Events.Any(e => e.Kind == EventKind.Knockback && e.TargetId == "me");
            if (!f.Events.Any(e => e.Kind == EventKind.Knockback)) return;
            if (me.FindAura("unstoppable") is null) { if (thrown) flew++; return; }
            stood++;
            Assert.False(thrown);
        }, 60f);
        Assert.True(stood > 0 && flew > 0);
    }

    [Fact]
    public void StunnedAddsDoNotSwing()
    {
        int stunned = 0;
        Sim.Run(With("warden", "", Sim.Boss(Adds(4))), f =>
        {
            Assert.Null(f.Boss.FindAura("stunned"));
            foreach (Enemy e in f.Enemies.Where(e => e.FindAura("stunned") is { } a && a.AppliedAt < f.Time - 0.1f))
            {
                stunned++;
                Assert.DoesNotContain(f.Events, x => x.Kind == EventKind.Swing && x.SourceId == e.Id);
            }
        }, 60f);
        Assert.True(stunned > 0);
    }

    // ---- Painbearer -----------------------------------------------------------------------

    [Fact]
    public void ABondCarriesPartOfTheDamageToHim()
    {
        BossAbility hit = new(new SpellDef("rain", "Rain", School.Fire, 0.1f), 2f, 2f) { OnFinish = [new HitRaid("Rain", School.Fire, 20f)] };
        int shared = 0;
        Sim.Run(With("painbearer", "", Sim.Boss(hit)), f =>
        {
            foreach (Raider r in f.Raiders) r.Hp = r.MaxHp;
            Assert.InRange(f.Raiders.Count(r => r.FindAura("bond") is not null), 0, 2);
            foreach (Raider r in f.Raiders.Where(r => r.Id != "me" && r.Auras is [{ Def.Id: "bond" }]))
            {
                FightEvent hurt = f.Events.FirstOrDefault(e => e.Kind == EventKind.Damage && e.TargetId == r.Id && e.Text == "Rain");
                if (hurt.Amount <= 0f || f.Time < r.DefensiveUntil || f.Time < f.Get("me").DefensiveUntil || f.Get("me").Auras.Count > 0) continue;
                shared++;
                Assert.Contains(f.Events, e => e.Kind == EventKind.Damage && e.TargetId == "me" && e.Text == "Bond" && MathF.Abs(e.Amount - hurt.Amount * 0.15f / 0.85f) < 0.1f);
            }
        }, 60f);
        Assert.True(shared > 5);
    }

    [Fact]
    public void TwoPainbearersDoNotCarryForeverForEachOther()
    {
        RaiderDef[] raid = Sim.Raid(10, Sim.Average, 1);
        for (int i = 0, done = 0; i < raid.Length && done < 2; i++)
            if (raid[i].Role == Role.Tank) { raid[i] = raid[i] with { Class = "painbearer" }; done++; }
        Fight f = new(1, Bruiser(), raid);
        Sim.Run(f, until: 30f);
        Assert.True(f.Time > 25f || f.Over);
    }

    // ---- healers --------------------------------------------------------------------------

    [Fact]
    public void ATideWardHealsItsCarrierForSixHits()
    {
        Fight f = With("tidecaller", "", Bruiser());
        int heals = 0, stacks = 0;
        Sim.Run(f, x =>
        {
            Aura? ward = x.Raiders.Select(r => r.FindAura("tide_ward")).FirstOrDefault(a => a is not null);
            stacks = Math.Max(stacks, ward?.Stacks ?? 0);
            heals += x.Events.Count(e => e.Kind == EventKind.Heal && e.Text == "Tide Ward");
        }, 60f);
        Assert.Equal(6, stacks);
        Assert.True(heals >= 6);
    }

    [Fact]
    public void TheStormkeeperStandsWithTheMeleeAndHealsByHitting()
    {
        Fight f = With("stormkeeper", "", Sim.Boss());
        Raider me = f.Get("me"), hurt = f.Raiders.First(r => r.Role == Role.Ranged);
        int cuts = 0;
        Sim.Run(f, x =>
        {
            hurt.Hp = hurt.MaxHp * 0.5f;
            if (x.Events.Any(e => e.Kind == EventKind.Damage && e.SourceId == "me" && e.Text == "Storm Cut"))
            {
                cuts++;
                Assert.Contains(x.Events, e => e.Kind == EventKind.Heal && e.SourceId == "me" && e.TargetId == hurt.Id && MathF.Abs(e.Amount - 11f) < 0.01f);
            }
        }, 60f);
        Assert.True(cuts > 15, $"{cuts} cuts");
        Assert.InRange(Vector2.Distance(me.Pos, f.Boss.Pos), 0f, f.Boss.Reach + 2f);
    }

    [Fact]
    public void ThePlantedBladeHealsEverybodyAroundItWhenItReturns()
    {
        Fight f = Practice.Begin("stormkeeper", [], 3, 1);
        int blade = Array.FindIndex(Classes.Get("stormkeeper").Kit, s => s.Id == "planted_blade");
        f.Perform(blade);
        var healed = new HashSet<string>();
        Sim.Run(f, x => healed.UnionWith(x.Events.Where(e => e.Kind == EventKind.Heal && e.Text == "Blade Return").Select(e => e.TargetId!)), 20f);
        Assert.True(healed.Count >= 2);
    }

    [Fact]
    public void NewTanksHoldAndNewHealersHealAboutAsWellAsTheFirst()
    {
        float Wins(string cls)
        {
            Role role = Classes.Get(cls).Role;
            int won = 0;
            Parallel.For(0, 240, i =>
            {
                RaiderDef[] raid = Roster.Generate(i, 10);
                int at = Array.FindIndex(raid, r => r.Role == role);
                raid[at] = raid[at] with { Class = cls, MaxHp = Classes.Get(cls).MaxHp, Talents = [] };
                var f = new Fight(i, Encounters.All[i % Encounters.All.Length], raid);
                Sim.Run(f);
                if (f.Won) Interlocked.Increment(ref won);
            });
            return won / 240f;
        }
        float tank = Wins("dawnguard"), healer = Wins("wildkeeper");
        Assert.All(Drafts.All.Concat(Drafts.Ready).Where(c => c.Role is Role.Tank or Role.Healer), c =>
        {
            float usual = c.Role == Role.Tank ? tank : healer, wins = Wins(c.Id);
            Assert.True(MathF.Abs(wins - usual) < 0.17f, $"{c.Name} wins {wins:0%} instead of {usual:0%}");
        });
    }

    [Fact]
    public void TheWardenKeepsHerGuardForTheBigHit()
    {
        BossAbility big = new(new SpellDef("big", "Big", School.Physical, 2f) { Danger = Danger.TankHit }, 6f, 12f) { Target = TargetRule.CurrentTank, OnFinish = [new HitTarget("Big", School.Physical, 60f)] };
        int guarded = 0, open = 0;
        Sim.Run(With("warden", "", Sim.Boss(big)), f =>
        {
            foreach (FightEvent e in f.Events.Where(e => e.Kind == EventKind.Damage && e.TargetId == "me" && e.Text == "Big")) { if (e.Amount < 15f) guarded++; else open++; }
        }, 120f);
        Assert.True(guarded > open * 2, $"{guarded} guarded, {open} not");
    }
}
