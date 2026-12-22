using RaidFight.Sim;

namespace Tests;

public class TalentTests
{
    [Fact]
    public void ClassesAreCompleteAndTheirIdsUnique()
    {
        Assert.True(Classes.All.Length >= 9);
        Assert.All(Classes.All, c =>
        {
            Assert.InRange(c.Kit.Length, 3, 7);
            Assert.Equal(3, c.Tree.Length);
            Assert.All(c.Tree, row => Assert.Equal(3, row.Length));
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
            for (int seed = 0; seed < 12; seed++)
            {
                RaiderDef[] raid = Roster.Generate(seed, 10).Select(r => r with { Talents = [] }).ToArray();
                int at = Array.FindIndex(raid, r => r.Role == x.Class.Role);
                raid[at] = raid[at] with { Class = x.Class.Id, MaxHp = x.Class.MaxHp };
                EncounterDef boss = Encounters.All[seed % Encounters.All.Length];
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
        Parallel.For(0, 96, seed => Sim.Run(new Fight(seed, Encounters.All[seed % 4], Roster.Generate(seed, 20)), f =>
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
        Fight f = Sim.Run(With("pyromancer", "pyromancer_cauterize", Sim.Boss(doom)), until: 5f);
        Assert.Equal(["me"], f.Raiders.Where(r => r.Alive).Select(r => r.Id));
        Sim.Run(f);
        Assert.True(f.Over && !f.Won);
    }

    [Fact]
    public void HotStreakMakesInstantPyroblasts()
    {
        int Instant(string talent)
        {
            int n = 0;
            Sim.Run(With("pyromancer", talent, Sim.Boss()), f => n += f.Events.Count(e => e.Kind == EventKind.CastStart && e.Text == "pyroblast" && e.Duration == 0f), 90f);
            return n;
        }
        Assert.Equal(0, Instant(""));
        Assert.True(Instant("pyromancer_streak") > 2);
    }

    [Fact]
    public void ContagionJumpsToTheNextEnemy()
    {
        var weak = new EnemyDef("weak", "Weak", "", 60f) { Speed = 3f, Reach = 2f };
        // Two short-lived adds and a boss: curses on a dying add should show up again elsewhere, from the same caster, without a cast.
        bool Jumped(string talent)
        {
            bool jumped = false;
            for (int seed = 0; seed < 10 && !jumped; seed++)
            {
                Fight f = With("hexweaver", talent, Sim.Boss(new BossAbility(new SpellDef("s", "s", School.Shadow, 0.1f), 1f, 6f) { OnFinish = [new Summon(weak with { Health = 400f }, 2)] }), seed);
                f.Get("me").FocusId = null;
                Sim.Run(f, x =>
                {
                    Enemy? add = x.Enemies.Find(e => !e.IsBoss && e.Alive);
                    if (add is not null && x.Find(x.Get("me").FocusId) is not Enemy { IsBoss: false }) x.Issue(new Order("me", OrderKind.Focus, TargetId: add.Id));
                    foreach (FightEvent e in x.Events.Where(e => e.Kind == EventKind.AuraApplied && e.SourceId == "me" && e.Text is "corruption" or "agony"))
                        jumped |= x.Events.Any(d => d.Kind == EventKind.Death) && !x.Events.Any(h => h.Kind == EventKind.SpellHit && h.SourceId == "me" && h.TargetId == e.TargetId && h.Text == e.Text);
                }, 60f);
            }
            return jumped;
        }
        Assert.False(Jumped(""));
        Assert.True(Jumped("hexweaver_spread"));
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
