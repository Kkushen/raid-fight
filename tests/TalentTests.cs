using System.Numerics;
using RaidFight.Sim;

namespace Tests;

public class TalentTests
{
    [Theory]
    [InlineData("tinker", "tinker_powder")]
    [InlineData("revenant", "revenant_grudge")]
    public void CriticalDamageTalentsRewardCritGear(string cls, string talent)
    {
        // Later casts can differ because zero Crit skips an RNG roll.
        float Damage(int crit, params string[] choices)
        {
            var hero = new RaiderDef("a", "A", cls, Role.Ranged, 100f, Sim.Average)
                { Talents = choices, Stats = new Stats(crit, 0, 0) };
            Fight fight = Sim.Run(new Fight(1, Sim.Boss(), [hero]), until: 15f);
            return fight.Log.First(line => line.Kind == LogKind.Damage).Amount;
        }
        float plain = Damage(0);
        Assert.Equal(1.8f, Damage(100) / plain, 3);
        Assert.Equal(1.02f, Damage(0, talent) / plain, 3);
        Assert.Equal(2f, Damage(100, talent) / Damage(0, talent), 3);
    }

    [Fact]
    public void ClassesAreCompleteAndTheirIdsUnique()
    {
        Assert.True(Classes.All.Length >= 5);
        Assert.All(Classes.All, c =>
        {
            Assert.InRange(c.Kit.Length, 3, 7);
            Assert.Equal([2, 2, 1, 3, 1, 2], c.Tree.Select(row => row.Length));
            Assert.Equal(c.Kit.Length, c.Kit.Select(s => s.Id).Distinct().Count());
        });
        string[] talents = Classes.All.SelectMany(c => c.Tree).SelectMany(r => r).Select(t => t.Id).ToArray();
        Assert.Equal(talents.Length, talents.Distinct().Count());
        Assert.Throws<ArgumentException>(() => new Fight(1, Roster.Starting.Select(r => r with { Talents = ["nonsense"] })));
    }

    /// <summary>The same fights with and without the talent must not play out the same, and dead data would.</summary>
    [Fact]
    public void EveryTalentChangesTheFight()
    {
        var dead = new System.Collections.Concurrent.ConcurrentBag<string>();
        var all = Classes.All.SelectMany(c => c.Tree.SelectMany(r => r).Select(t => (Class: c, Talent: t))).ToArray();
        Parallel.ForEach(all, x =>
        {
            for (int seed = 0; seed < 60; seed++)
            {
                RaiderDef[] raid = Roster.Generate(seed, 10).Select(r => r with { Talents = [], Power = 2f }).ToArray();
                int at = Array.FindIndex(raid, r => r.Role == x.Class.Role);
                raid[at] = raid[at] with { Class = x.Class.Id, MaxHp = x.Class.MaxHp };
                EncounterDef boss = Encounters.Raids[seed % Encounters.Raids.Length];
                int without = Sim.Fingerprint(new Fight(seed, boss, raid));
                raid[at] = raid[at] with { Talents = [x.Talent.Id] };
                if (Sim.Fingerprint(new Fight(seed, boss, raid)) != without) return;
            }
            dead.Add(x.Talent.Id);
        });
        Assert.Empty(dead);
    }

    [Fact]
    public void EverySpellOfEveryKitGetsUsedAndAnnounced()
    {
        var seen = new System.Collections.Concurrent.ConcurrentDictionary<string, bool>();
        Parallel.For(0, 96, seed => Sim.Run(new Fight(seed, Encounters.Raids[seed % 4], Roster.Generate(seed, 20)), f =>
        {
            foreach (FightEvent e in f.Events) if (e.Kind == EventKind.SpellHit) seen[e.Text!] = true;
        }));
        var expected = Classes.All.SelectMany(c => c.Tree.SelectMany(r => r).SelectMany(t => Talents.Apply(c, [t.Id]).Kit)).Select(s => s.Id).Distinct();
        Assert.Empty(expected.Where(id => !seen.ContainsKey(id)));
    }

    private static Fight With(string cls, string talent, EncounterDef boss, int seed = 1)
    {
        RaiderDef[] raid = Sim.Raid(5, Sim.Average, seed);
        ClassDef c = Classes.Get(cls);
        int at = Array.FindIndex(raid, r => r.Role == c.Role);
        raid[at] = raid[at] with { Id = "me", Class = cls, MaxHp = c.MaxHp, Talents = talent == "" ? [] : [talent] };
        return new Fight(seed, boss, raid);
    }

    [Fact]
    public void CheatDeathSavesThemOnce()
    {
        BossAbility doom = new(new SpellDef("doom", "Doom", School.Shadow, 0.5f), 2f, 8f) { OnFinish = [new HitRaid("Doom", School.Shadow, 1e5f)] };
        Fight f = Sim.Run(new Fight(1, Sim.Boss(doom), Sim.Raid(5, Sim.Average).Select((r, i) => i == 3 ? r with { Id = "me", Boons = Quirk.CheatDeath } : r)), until: 5f);
        Assert.Equal(["me"], f.Raiders.Where(r => r.Alive).Select(r => r.Id));
        Sim.Run(f);
        Assert.True(f.Over && !f.Won);
    }

    /// <summary>Trinkets save two in all. A talent always works, and takes nobody's place.</summary>
    [Fact]
    public void TrinketsSaveOnlyTwo()
    {
        BossAbility doom = new(new SpellDef("doom", "Doom", School.Shadow, 0.5f), 2f, 1e6f) { OnFinish = [new HitRaid("Doom", School.Shadow, 1e5f)] };
        RaiderDef[] raid = [.. Sim.Raid(5, Sim.Average).Select(r => r with { Boons = Quirk.CheatDeath })];
        Assert.Equal(Fight.SavedByTrinkets, Sim.Run(new Fight(1, Sim.Boss(doom), raid), until: 5f).Raiders.Count(r => r.Alive));
        ClassDef c = Classes.Get("revenant");
        raid[4] = raid[4] with { Class = c.Id, Role = c.Role, MaxHp = c.MaxHp, Talents = ["revenant_undying"], Boons = Quirk.None };
        Assert.Equal(Fight.SavedByTrinkets + 1, Sim.Run(new Fight(1, Sim.Boss(doom), raid), until: 5f).Raiders.Count(r => r.Alive));
    }

    private static readonly EnemyDef Pest = new("pest", "Pest", 1e5f) { Speed = 3f, Reach = 2f, MeleeDamage = 1f };
    private static BossAbility Adds(int n) => new(new SpellDef("s", "s", School.Shadow, 0.1f), 1f, 1e6f) { OnFinish = [new Summon(Pest, n)] };

    /// <summary>Everybody pays: nothing below 0, nothing over the top, and what costs embers comes after the fireballs that lit them.</summary>
    [Fact]
    public void AbilitiesArePaidFor()
    {
        foreach (ClassDef c in Classes.All)
        {
            var cast = new Dictionary<string, int>();
            Fight f = With(c.Id, "", Sim.Boss());
            Sim.Run(f, x =>
            {
                Raider me = x.Get("me");
                Assert.InRange(me.Fuel, 0f, ClassDef.FullFuel);
                Assert.InRange(me.Charges, 0, me.MostCharges);
                foreach (FightEvent e in x.Events.Where(e => e.Kind == EventKind.CastDone && e.SourceId == "me")) cast[e.Text!] = cast.GetValueOrDefault(e.Text!) + 1;
            }, 150f);
            if (c.Resource == Resource.Rage || c.ChargeEvery > 0f) continue; // blows or time fill it, too
            foreach (SpellDef s in c.Kit.Where(s => s.Spends > 0))
            {
                int lit = c.Kit.Where(k => k.Lights > 0).Sum(k => k.Lights * cast.GetValueOrDefault(k.Id)) + c.MostCharges;
                Assert.InRange(cast.GetValueOrDefault(s.Id) * s.Spends, s.Use == Use.Sore ? 0 : s.Spends, lit);
            }
        }
    }

    [Fact]
    public void PoisonPilesUpAndTheFinishEatsIt()
    {
        int highest = 0;
        var finishes = new List<float>();
        Sim.Run(With("shadowblade", "", Sim.Boss()), f =>
        {
            highest = Math.Max(highest, f.Boss.FindAura("venom")?.Stacks ?? 0);
            foreach (FightEvent e in f.Events.Where(e => e.Kind == EventKind.Damage && e.Text == "Eviscerate")) { finishes.Add(e.Amount); Assert.Null(f.Boss.FindAura("venom")); }
        }, 60f);
        Assert.Equal(5, highest);
        Assert.True(finishes.Count > 4);
        Assert.All(finishes, d => Assert.Equal(26f, d, 0.01f)); // 6, and 4 for each of 5
    }

    [Fact]
    public void ShieldOfDawnTakesFourOffEveryHit()
    {
        EncounterDef boss = Sim.Boss() with { Boss = Sim.Boss().Boss with { MeleeDamage = 20f } };
        int blocked = 0;
        float answered = 0f;
        Sim.Run(With("dawnguard", "dawnguard_answer", boss), f =>
        {
            blocked += f.Events.Count(e => e.Kind == EventKind.Blocked && e.TargetId == "me" && e.Amount == 4f);
            answered += f.Events.Where(e => e.Kind == EventKind.Damage && e.Text == "Radiant Answer").Sum(e => e.Amount);
        }, 60f);
        Assert.True(blocked > 8);
        Assert.Equal(blocked, answered, 0.01f);
    }

    [Fact]
    public void HallowedGroundAndThrownLightCatchLooseAdds()
    {
        Fight f = Sim.Run(With("dawnguard", "", Sim.Boss(Adds(3))), until: 25f);
        Assert.Equal(3, f.Enemies.Count(e => !e.IsBoss));
        Assert.All(f.Enemies.Where(e => !e.IsBoss), e => Assert.Equal("me", e.TargetId));
    }

    [Fact]
    public void JumpsGoWhereTheyShould()
    {
        var fire = new Zone("fire", "Fire", School.Fire, HazardShape.Circle, 4f) { Count = 5, Delay = 3f, Damage = 5f };
        int away = 0;
        Sim.Run(With("ranger", "ranger_jump", Sim.Boss(new BossAbility(new SpellDef("f", "f", School.Fire, 0.1f), 2f, 8f) { OnFinish = [fire] })), f =>
        {
            foreach (FightEvent e in f.Events.Where(e => e.Kind == EventKind.Leap && e.Text == "leap_back")) { away++; Assert.InRange(e.Amount, 1.5f, 8.1f); }
        }, 90f);
        Assert.True(away > 1);

        Fight dash = With("shadowblade", "", Sim.Boss());
        Sim.Run(dash, until: 40f);
        dash.Get("me").Pos = new Vector2(0, 16f);
        bool stepped = false;
        Sim.Run(dash, f => stepped |= f.Events.Any(e => e.Kind == EventKind.Leap && e.Text == "shadow_step"), 43f);
        Assert.True(stepped);
        Raider me = dash.Get("me");
        Assert.True(Vector2.Distance(me.Pos, dash.Boss.Pos) < dash.Boss.Reach + 2f);
        Assert.True(Vector2.Dot(dash.Boss.Facing, me.Pos - dash.Boss.Pos) < 0f, "not behind it");
    }

    [Fact]
    public void ProjectilesHurtWhenTheyArrive()
    {
        var due = new List<(float At, string Spell)>();
        int landed = 0;
        Sim.Run(With("pyromancer", "", Sim.Boss()), f =>
        {
            foreach (FightEvent e in f.Events.Where(e => e.SourceId == "me"))
            {
                if (e.Kind == EventKind.Launch)
                {
                    Assert.True(e.Duration > 0f);
                    due.Add((e.Time + e.Duration, e.Text!));
                }
                if (e.Kind != EventKind.SpellHit || !due.Any(d => d.Spell == e.Text)) continue;
                (float At, string Spell) match = due.First(d => d.Spell == e.Text);
                Assert.InRange(f.Time - match.At, -0.001f, Fight.Dt + 0.001f);
                due.Remove(match);
                landed++;
            }
        }, 60f);
        Assert.True(landed > 15);
    }

    [Fact]
    public void DamageClassesKeepUpWithEachOther()
    {
        float Dps(ClassDef c) => Enumerable.Range(0, 6).Average(s =>
            Sim.Run(new Fight(s, Sim.Boss(), [new RaiderDef("a", "A", c.Id, c.Role, c.MaxHp, Sim.Average)]), until: 120f).Raiders[0].DamageDone / 120f);
        float[] dps = Classes.All.Where(c => c.Role is Role.Melee or Role.Ranged).Select(Dps).ToArray();
        Assert.All(dps, d => Assert.InRange(d, dps.Average() * 0.8f, dps.Average() * 1.2f));
        float[] tanks = Classes.All.Where(c => c.Role == Role.Tank).Select(Dps).ToArray();
        Assert.All(tanks, d => Assert.True(d < dps.Min() * 0.7f));
    }
}
