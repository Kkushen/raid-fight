using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

public class MechanicTests(ITestOutputHelper output)
{
    private static Hazard Shape(HazardShape shape, float radius, float inner = 0f, float half = 0.4f, float width = 1f, int gaps = 0, float grow = 0f, float turn = 0f) => new()
    {
        Id = 0, SpellId = "x", Name = "x", School = School.Fire, Shape = shape, Center = Vector2.Zero, Radius = radius, InnerRadius = inner,
        HalfAngle = half, HalfWidth = width, Gaps = gaps, GrowSpeed = grow, TurnRate = turn, SpawnedAt = 0f, ImpactAt = 1f, ExpiresAt = 9f, ImpactDamage = 1f,
    };

    [Fact]
    public void ShapesContainWhatTheyShould()
    {
        Assert.True(Shape(HazardShape.Circle, 3f).Contains(new(2.9f, 0)));
        Assert.False(Shape(HazardShape.Circle, 3f).Contains(new(3.1f, 0)));

        Hazard cone = Shape(HazardShape.Cone, 10f);
        Assert.True(cone.Contains(new(0, 8)));
        Assert.False(cone.Contains(new(0, -2)));
        Assert.False(cone.Contains(new(8, 0)));

        Hazard line = Shape(HazardShape.Line, 20f);
        Assert.True(line.Contains(new(0.9f, 15)));
        Assert.False(line.Contains(new(1.1f, 15)));
        Assert.False(line.Contains(new(0, -5)));

        Hazard ring = Shape(HazardShape.Ring, 6f, inner: 4f, gaps: 3);
        Assert.True(ring.Contains(new(0, -5)));                                     // opposite a gap
        Assert.False(ring.Contains(new(0, 5)));                                     // in the first gap
        Assert.False(ring.Contains(Geometry.Rotate(new(0, 5), MathF.Tau / 3f)));    // in the second
        Assert.False(ring.Contains(new(0, -3)));
    }

    [Fact]
    public void MovingHazardsWarnThoseAhead()
    {
        Hazard ring = Shape(HazardShape.Ring, 6f, inner: 4f, gaps: 2, grow: 5f);
        Assert.True(ring.Threatens(new(12, 0)));   // still to come
        Assert.False(ring.Threatens(new(2, 0)));   // already past
        Assert.False(ring.Threatens(new(0, 12)));  // through the gap

        Hazard beam = Shape(HazardShape.Line, 30f, turn: 0.4f); // turns from +Y towards -X
        Assert.True(beam.Threatens(new(-4, 10)));
        Assert.False(beam.Threatens(new(4, 10)));
    }

    [Fact]
    public void ExpandingRingHitsOnceAndSparesTheGaps()
    {
        var zone = new Zone("ring", "Ring", School.Storm, HazardShape.Ring, 5f) { Place = Place.OnCaster, InnerRadius = 3f, GrowSpeed = 6f, Gaps = 2, HalfAngle = 0.3f, Delay = 0.5f, Lasts = 5f, Damage = 100f };
        int hits = 0, spared = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            var taken = new Dictionary<string, int>();
            // Nobody reacts in time, so whoever is spared was standing in a gap.
            Fight f = Sim.Run(new Fight(seed, Sim.Boss(Sim.Once(zone)), Sim.Raid(20, new(0f, 1f, 0f, 0f))), x =>
            {
                foreach (FightEvent e in x.Events) if (e.Kind == EventKind.Damage && e.Text == "Ring") taken[e.TargetId!] = taken.GetValueOrDefault(e.TargetId!) + 1;
            }, 8f);
            Assert.All(taken.Values, n => Assert.Equal(1, n));
            hits += taken.Count;
            spared += 20 - taken.Count;
        }
        Assert.InRange(spared, 1, hits);
    }

    [Fact]
    public void BeamTurnsAndFollowsTheBoss()
    {
        var zone = new Zone("beam", "Beam", School.Storm, HazardShape.Line, 40f) { Place = Place.OnCaster, HalfWidth = 1f, TurnRate = 0.5f, Delay = 1f, Lasts = 4f, Burn = 10f };
        Vector2? first = null;
        float turned = 0f;
        Sim.Run(new Fight(1, Sim.Boss(Sim.Once(zone)), Sim.Raid(5, Sim.Sharp)), f =>
        {
            if (f.Hazards.Count == 0) return;
            first ??= f.Hazards[0].Direction;
            turned = MathF.Acos(Math.Clamp(Vector2.Dot(first.Value, f.Hazards[0].Direction), -1f, 1f));
            Assert.Equal(f.Boss.Pos, f.Hazards[0].Center);
        }, 8f);
        Assert.InRange(turned, 1.8f, 2.1f);
    }

    [Fact]
    public void SoakIsSharedAndPunishesEmptyCircles()
    {
        Zone zone = new("soak", "Soak", School.Shadow, HazardShape.Circle, 3f) { Place = Place.Open, Soak = true, SoakNeeded = 2, Delay = 6f, Damage = 25f, MissDamage = 12f };
        (int Inside, float Worst, int Hurt) Try(bool lead)
        {
            int inside = -1, hurt = 0;
            float worst = 0f;
            bool sent = false;
            Sim.Run(new Fight(2, Sim.Boss(Sim.Once(zone)), Sim.Raid(5, new(0f, 0.5f, 0.5f, lead ? 1f : 0f), 2).Select(r => r with { Morale = lead ? 0.6f : 0f })), f =>
            {
                if (lead && !sent && f.Hazards.Count > 0)
                {
                    sent = true;
                    foreach (Raider r in f.Raiders.Where(r => r.Role != Role.Tank).Take(3)) f.Issue(new Order(r.Id, OrderKind.Move, f.Hazards[0].Center));
                }
                foreach (FightEvent e in f.Events)
                {
                    if (e.Kind == EventKind.Soaked) inside = (int)e.Amount;
                    if (e.Kind == EventKind.Damage && e.Text == "Soak") { hurt++; worst = MathF.Max(worst, e.Amount); }
                }
            }, 10f);
            return (inside, worst, hurt);
        }
        var led = Try(true);
        Assert.InRange(led.Inside, 3, 4);
        Assert.Equal(led.Inside, led.Hurt);       // only those inside
        Assert.InRange(led.Worst, 1f, 9f);        // 25 split at least three ways
        var alone = Try(false);
        Assert.True(alone.Inside < 2);
        Assert.Equal(5, alone.Hurt);              // everybody pays
    }

    [Fact]
    public void SpreadMarkMovesWithItsCarrierAndHitsWhoeverStaysClose()
    {
        var mark = new AuraDef("mark", "Mark", School.Frost, 4f) { Harmful = true };
        Zone zone = new("mark", "Mark", School.Frost, HazardShape.Circle, 5f) { Place = Place.Carried, Delay = 4f, Damage = 12f, Mark = mark };
        int Bystanders(Personality p)
        {
            int hit = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                string? carrier = null;
                Sim.Run(new Fight(seed, Sim.Boss(Sim.Once(zone)), Sim.Raid(20, p, seed)), f =>
                {
                    foreach (Hazard h in f.Hazards)
                    {
                        carrier = h.FollowId;
                        Assert.True(Vector2.Distance(f.Find(h.FollowId)!.Pos, h.Center) < 1.1f);
                        if (!h.Impacted) Assert.NotNull(f.Find(h.FollowId)!.FindAura("mark"));
                    }
                    hit += f.Events.Count(e => e.Kind == EventKind.Damage && e.Text == "Mark" && e.TargetId != carrier);
                }, 7f);
                Assert.NotNull(carrier);
            }
            return hit;
        }
        int sharp = Bystanders(Sim.Sharp), sloppy = Bystanders(Sim.Sloppy);
        output.WriteLine($"bystanders hit over 30 marks: sharp {sharp}, sloppy {sloppy}");
        Assert.True(sharp <= 6);
        Assert.True(sloppy >= sharp * 3 + 10);
    }

    [Fact]
    public void KnockbackThrowsAndInterruptsCasting()
    {
        var before = new Dictionary<string, float>();
        bool flew = false;
        Vector2 origin = default;
        Sim.Run(new Fight(2, Sim.Boss(Sim.Once(new Repel(6f))), Sim.Raid(10, Sim.Average)), f =>
        {
            if (f.Events.Any(e => e.Kind == EventKind.Knockback))
            {
                flew = true;
                origin = f.Boss.Pos;
                foreach (Raider r in f.Raiders)
                {
                    Assert.Null(r.Casting);
                    before[r.Id] = Vector2.Distance(r.Pos, origin);
                }
            }
            if (!flew || before.Count == 0 || !f.Raiders.All(r => f.Time >= r.KnockedUntil)) return;
            foreach (Raider r in f.Raiders) Assert.InRange(Vector2.Distance(r.Pos, origin) - before[r.Id], 5f, 6.5f);
            before.Clear();
        }, 5f);
        Assert.True(flew);
    }

    [Fact]
    public void InterruptingPreventsTheCast()
    {
        var hit = new HitRaid("Doom", School.Shadow, 50f);
        bool kicked = false, hurt = false;
        var f = new Fight(1, Sim.Boss(Sim.Once(hit, interruptible: true)), Sim.Raid(5, Sim.Sharp));
        Sim.Run(f, x =>
        {
            if (x.Boss.Casting is { Interruptible: true } && x.Time > 1.5f && !kicked) x.Issue(new Order(Groups.Everyone, OrderKind.Interrupt));
            kicked |= x.Events.Any(e => e.Kind == EventKind.Interrupted);
            hurt |= x.Events.Any(e => e.Kind == EventKind.Damage && e.Text == "Doom");
        }, 8f);
        Assert.True(kicked);
        Assert.False(hurt);
    }

    [Fact]
    public void TanksRelieveEachOtherWhenStacksPileUp()
    {
        var charge = new AuraDef("charge", "Charge", School.Storm, 20f) { Harmful = true, MaxStacks = 9, DamageTaken = 1.1f };
        var ability = new BossAbility(new SpellDef("charge", "Charge", School.Storm, 0.5f), 2f, 5f) { Target = TargetRule.CurrentTank, OnFinish = [new HitTarget("Charge", School.Storm, 1f) { Aura = charge }] };
        int Swaps(Personality p)
        {
            int n = 0;
            Sim.Run(new Fight(4, Sim.Boss(ability), Sim.Raid(10, p)), x => n += x.Events.Count(e => e.Kind == EventKind.Taunt && e.TargetId == "boss"), 120f);
            return n;
        }
        int sharp = Swaps(Sim.Sharp), sloppy = Swaps(Sim.Sloppy);
        output.WriteLine($"swaps in two minutes: sharp {sharp}, sloppy {sloppy}");
        Assert.InRange(sharp, 4, 10);
        Assert.True(sloppy < sharp);
    }

    [Fact]
    public void AddsScaleWithTheRaidAndFixatersIgnoreTaunts()
    {
        var add = new EnemyDef("pest", "Pest", 1e5f) { Fixates = true, Speed = 3f };
        foreach (int size in Sim.Sizes)
        {
            Fight f = Sim.Run(new Fight(1, Sim.Boss(Sim.Once(new Summon(add, new(1, 2, 4, 7)))), Sim.Raid(size, Sim.Average)), until: 3f);
            Enemy[] pests = f.Enemies.Where(e => !e.IsBoss).ToArray();
            Assert.Equal(size switch { 5 => 1, 10 => 2, 20 => 4, _ => 7 }, pests.Length);
            Assert.All(pests, e => Assert.NotEqual(Role.Tank, f.Get(e.TargetId!).Role));

            string victim = pests[0].TargetId!;
            f.Issue(new Order(f.Raiders[0].Id, OrderKind.Taunt, TargetId: pests[0].Id));
            Sim.Run(f, until: 6f);
            Assert.Equal(victim, pests[0].TargetId);
        }
    }

    [Fact]
    public void TanksPickUpLooseAdds()
    {
        var add = new EnemyDef("brute", "Brute", 1e5f) { Speed = 3f, MeleeDamage = 5f };
        Fight f = Sim.Run(new Fight(1, Sim.Boss(Sim.Once(new Summon(add, 1))), Sim.Raid(10, Sim.Sharp)), until: 15f);
        Assert.Equal(Role.Tank, f.Get(f.Enemies[1].TargetId!).Role);
    }

    [Fact]
    public void CallersMendTheBossUnlessSilenced()
    {
        float Mended(bool kick)
        {
            float sum = 0f;
            for (int seed = 1; seed <= 12; seed++) Sim.Run(new Fight(seed, Gravemaw.Boss, Sim.Raid(5, new(0f, 0.5f, 0.6f, 0.9f))), f =>
            {
                if (kick) foreach (Enemy e in f.Enemies) if (e is { IsBoss: false, Alive: true, Casting: not null } && f.Time - e.CastStartedAt is > 0.5f and < 0.58f) f.Issue(new Order(Groups.Ranged, OrderKind.Interrupt, TargetId: e.Id));
                sum += f.Events.Where(e => e.Kind == EventKind.Heal && e.TargetId == "boss").Sum(e => e.Amount);
            }, 60f);
            return sum;
        }
        Assert.True(Mended(false) > Mended(true));
    }

    [Fact]
    public void PhasesArriveInOrderAndRageEndsLongFights()
    {
        foreach (EncounterDef e in Encounters.Raids)
        {
            Fight f = Sim.Run(new Fight(3, e, Sim.Raid(10, Sim.Sharp)), new Leader(3).Lead);
            if (f.Won) Assert.Equal(e.Phases.Length, f.Phase);
        }
        // A boss nobody can kill still ends the evening.
        EncounterDef wall = Morvane.Boss with { Boss = Morvane.Boss.Boss with { Health = 1e8f } };
        Fight long_ = Sim.Run(new Fight(3, wall, Sim.Raid(10, Sim.Sharp)));
        Assert.True(long_.Over && !long_.Won);
        Assert.InRange(long_.Time, 30f, 330f);
    }

    [Theory, MemberData(nameof(Sim.Bosses), MemberType = typeof(Sim))]
    public void SharpRaidersHandleEveryBossBetterThanSloppyOnes(string id)
    {
        float Avoidable(Personality p)
        {
            float[] taken = new float[24];
            Parallel.For(0, taken.Length, s =>
            {
                Fight f = Sim.Run(new Fight(s, Encounters.Get(id), Sim.Raid(10, p, s)));
                taken[s] = f.Raiders.Sum(r => r.AvoidableTaken) / f.Time;
            });
            return taken.Average();
        }
        float sharp = Avoidable(Sim.Sharp), sloppy = Avoidable(Sim.Sloppy);
        output.WriteLine($"{id}: avoidable damage per second: sharp {sharp:0.0}, sloppy {sloppy:0.0}");
        Assert.True(sloppy > sharp * 2f);
    }

    /// <summary>Each ground effect of each boss, on its own: can people who pay attention actually beat it?</summary>
    [Fact]
    public void EveryGroundEffectCanBeDodged()
    {
        foreach (EncounterDef boss in Encounters.Raids)
        foreach (BossAbility ability in boss.Boss.Abilities)
        {
            if (!ability.OnStart.Concat(ability.OnFinish).OfType<Zone>().Any(z => !z.Soak)) continue;
            float Taken(Personality p)
            {
                float[] sums = new float[16];
                Parallel.For(0, sums.Length, s =>
                {
                    EncounterDef alone = Sim.Boss(ability with { First = 6f, Every = 20f, FromPhase = 0, UntilPhase = 9 });
                    sums[s] = Sim.Run(new Fight(s, alone, Sim.Raid(20, p, s)), until: 90f).Raiders.Sum(r => r.AvoidableTaken) / 20f / 4f;
                });
                return sums.Average();
            }
            float sharp = Taken(Sim.Sharp), sloppy = Taken(Sim.Sloppy);
            output.WriteLine($"{boss.Id} {ability.Spell.Id}: per raider and cast: sharp {sharp:0}, sloppy {sloppy:0}");
            Assert.True(sharp < 45f, $"{ability.Spell.Id} hits even the sharp for {sharp:0} each time");
            Assert.True(sloppy > sharp * 1.5f, $"{ability.Spell.Id} does not tell sharp from sloppy");
        }
    }

    /// <summary>What the briefings of Torrick and Skerry promise: whoever is caught keeps burning, and an order to dispel ends it sooner.</summary>
    [Theory, InlineData("morvane", "smoulder", "Smouldering"), InlineData("voltharax", "storm_burn", "Storm Burn")]
    public void TheirFireKeepsBurningUntilDispelled(string boss, string burn, string name)
    {
        (float Hurt, int Lit, int Dispelled) Play(bool orders)
        {
            (float hurt, int lit, int dispelled) = (0f, 0, 0);
            for (int seed = 0; seed < 12; seed++)
            {
                Sim.Run(new Fight(seed, Encounters.Get(boss), Party.For(Encounters.Get(boss), seed)), f =>
                {
                    foreach (FightEvent e in f.Events)
                    {
                        if (e.Kind == EventKind.AuraApplied && e.Text == burn) lit++;
                        if (e.Kind == EventKind.Damage && e.Text == name) hurt += e.Amount;
                        if (e.Kind == EventKind.Dispelled && e.Text == burn) dispelled++;
                    }
                    if (orders && f.Raiders.Any(r => r.Alive && r.FindAura(burn) is not null)) f.Issue(new Order(Groups.Everyone, OrderKind.Dispel));
                });
            }
            return (hurt, lit, dispelled);
        }
        var alone = Play(false);
        var told = Play(true);
        string line = $"alone {alone}, with orders {told}";
        output.WriteLine(line);
        Assert.True(alone.Lit > 12 && alone.Hurt > 0f, line);
        Assert.True(told.Dispelled > alone.Dispelled && told.Hurt / told.Lit < alone.Hurt / alone.Lit * 0.8f, line);
    }
}
