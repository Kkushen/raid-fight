using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>The bosses for five: what holds for all of them, then what each one teaches.</summary>
public class FiveBossTests(ITestOutputHelper output)
{
    public static IEnumerable<object[]> Bosses => Encounters.Five.Skip(1).Select(e => new object[] { e.Id });

    private sealed record Score(int Wins, float Seconds, float Down);

    private static Score Play(string id, int seeds, Func<Action<Fight>?> lead)
    {
        Fight[] fights = Enumerable.Range(0, seeds).AsParallel().Select(seed => Sim.Run(Pupil.Start(id, seed), lead())).ToArray();
        Assert.All(fights, f => Assert.True(f.Over));
        return new(fights.Count(f => f.Won) * 100 / seeds, fights.Average(f => f.Time), (float)fights.Average(f => f.Raiders.Count(r => !r.Alive)));
    }

    [Theory, MemberData(nameof(Bosses))]
    public void ListeningToTheBriefingWinsIt(string id)
    {
        Score alone = Play(id, 200, () => null), taught = Play(id, 200, () => Pupil.Leads());
        string line = $"{id}: {alone.Wins}% alone ({alone.Down:0.0} down, {alone.Seconds:0} s), {taught.Wins}% led ({taught.Down:0.0} down, {taught.Seconds:0} s)";
        output.WriteLine(line);
        // On the two practice fights, leading saves raiders even when the party would win anyway.
        if (id is "ashka" or "gorrum")
            Assert.True(taught.Wins >= 95 && taught.Down + 0.25f < alone.Down, line);
        else
            Assert.True(taught.Wins >= 50 && alone.Wins <= taught.Wins - 25, line);
        Assert.True(taught.Seconds is > 110 and < 240, line);
    }

    [Theory, MemberData(nameof(Bosses))]
    public void OneThingHappensAtATime(string id)
    {
        for (int seed = 0; seed < 20; seed++)
        {
            float last = -100f;
            Sim.Run(Pupil.Start(id, seed), f =>
            {
                Assert.True(f.Offer is null or { Id: "last_toll" });
                foreach (FightEvent e in f.Events.Where(e => e.Kind == EventKind.CastStart && e.SourceId == f.Boss.Id))
                {
                    Assert.True(f.Time - last > 7.5f, $"{e.Text} came {f.Time - last:0.0} s after the one before");
                    last = f.Time;
                }
            });
        }
    }

    [Theory, MemberData(nameof(Bosses))]
    public void ItIsExplainedAndItDropsSomething(string id)
    {
        EncounterDef boss = Encounters.Get(id);
        PreviewLine[] lines = Preview.Of(boss);
        Assert.All(boss.Boss.Abilities, a => Assert.Contains(lines, l => l.SpellId == a.Spell.Id));
        Wearer[] five = [.. Roster.Starting.Select(r => Classes.Get(r.Class).Wears)];
        for (int seed = 0; seed < 50; seed++) Assert.Equal(Loot.DropsFor(5), Loot.Drop(boss, five, new Random(seed)).Count);
    }

    /// <summary>What Autopilot does in the game: a leader who reacts late and forgets things, but knows every mechanic.</summary>
    [Theory, MemberData(nameof(Bosses))]
    public void TheAutopilotCanLeadIt(string id)
    {
        int wins = Enumerable.Range(0, 200).AsParallel().Count(seed => Sim.Run(Pupil.Start(id, seed), new Leader(seed).Lead).Won) / 2;
        output.WriteLine($"{id}: the autopilot wins {wins}%");
        if (id is "ashka" or "gorrum") Assert.InRange(wins, 90, 100);
        else Assert.InRange(wins, 45, 88);
    }

    /// <summary>Somebody who does everything right except for the new thing.</summary>
    [Theory]
    [InlineData("ashka", "the_pack"), InlineData("gorrum", "earthshaker"), InlineData("nettle", "spore_seeds"), InlineData("ordane", "judgement"), InlineData("lisbeth", "sweeping_light"), InlineData("brothers", "stampede"), InlineData("osric", "soul_harvest"), InlineData("edric", "planted_blade"), InlineData("halvard", "four_shots")]
    public void TheNewThingDecides(string id, string lesson)
    {
        Score all = Play(id, 200, () => Pupil.Leads()), without = Play(id, 200, () => Pupil.Leads(forgets: lesson));
        output.WriteLine($"{id}: with it {all}, without {without}");
        Assert.True(without.Down > all.Down + 0.3f);
        if (id == "gorrum") Assert.True(without.Wins >= 70);
        else Assert.True(without.Wins <= all.Wins - 10);
    }

    /// <summary>A hit may kill from full health, but not somebody who was warned and did what the briefing says. Rage is another matter.</summary>
    [Fact]
    public void TheRightCallKeepsThemStanding()
    {
        foreach (EncounterDef boss in Encounters.Five)
        {
            string[] taught = [Preview.Of(boss).First(l => l.From < 1f).Name];
            int felled = Enumerable.Range(0, 100).AsParallel().Sum(seed =>
            {
                Fight fight = Pupil.Start(boss.Id, seed);
                Dictionary<string, float> before = fight.Raiders.ToDictionary(r => r.Id, r => r.HpFraction);
                int n = 0;
                Sim.Run(fight, Then(Pupil.Leads(), f =>
                {
                    if (f.Time < boss.EnrageAt)
                        n += f.Raiders.Count(r => !r.Alive && before[r.Id] > 0.85f && f.Events.Exists(e => e.Kind == EventKind.Damage && e.TargetId == r.Id && taught.Contains(e.Text)));
                    foreach (Raider r in f.Raiders) before[r.Id] = r.HpFraction;
                }));
                return n;
            });
            output.WriteLine($"{boss.Id}: {felled} fell from good health in 100 fights");
            Assert.True(felled <= 5, $"{boss.Id}: {felled}");
        }
    }

    // ---- heroic and mythic --------------------------------------------------------------------------

    [Fact]
    public void HeroicChangesOneThingAndSaysSo()
    {
        foreach (EncounterDef boss in Encounters.Five)
            foreach (Difficulty d in new[] { Difficulty.Heroic, Difficulty.Mythic })
            {
                EncounterDef hard = boss.At(d);
                Assert.Equal(boss.Briefing.Length + 1, hard.Briefing.Length);
                Assert.StartsWith("Heroic, ", hard.Briefing[^1]);
                Assert.Equal(boss.Briefing, boss.At(Difficulty.Normal).Briefing);
            }
        var f = new Fight(1, Osric.Boss.At(Difficulty.Heroic), Party.AnyFive(10, 9, 1));
        var leader = new Leader(1);
        int souls = 0;
        while (!f.Over && f.Time < 60f) { f.Step(); leader.Lead(f); souls = Math.Max(souls, f.Raiders.Count(r => r.Auras.Exists(a => a.Def.Id == "soulless"))); }
        Assert.Equal(2, souls);
    }

    /// <summary>Raiders of the highest level: hopeless in the gear of the first raid, a few tries later on, and nothing falls every time.</summary>
    [Theory]
    [InlineData(Difficulty.Heroic, 1.5f, 0, 5), InlineData(Difficulty.Heroic, 2.18f, 25, 65), InlineData(Difficulty.Mythic, 2.18f, 0, 15)]
    public void HarderBossesTakeAFewTries(Difficulty difficulty, float power, int least, int most)
    {
        int[] won = [.. Encounters.Five.Select(b => Enumerable.Range(0, 30).AsParallel().Count(s =>
            Sim.Run(new Fight(s, b.At(difficulty), Party.AnyFive(10, 5, s).Select(r => r with { Power = power, Vitality = power })), new Leader(s).Lead).Won) * 100 / 30)];
        output.WriteLine($"{difficulty} at power {power}: {string.Join(' ', won)}");
        Assert.InRange(won.Average(), least, most);
    }

    // ---- Ashka --------------------------------------------------------------------------------------

    [Fact]
    public void TheTankTakesThePackOffWhoeverItHunts()
    {
        (float Hunting, int Packs) Watch(bool warned)
        {
            float hunting = 0f;
            int packs = 0;
            for (int seed = 0; seed < 40; seed++)
                Sim.Run(Pupil.Start("ashka", seed), f =>
                {
                    var coming = new List<BossTimer>();
                    f.Upcoming(coming);
                    if (warned && coming.Any(t => t.Call == CallKind.Adds && t.At - f.Time is > 2f and < 4f)) f.Call(CallKind.Adds);
                    if (f.Events.Any(e => e.Kind == EventKind.AddSpawn)) packs++;
                    string?[] prey = [.. f.Enemies.Where(e => !e.IsBoss && e.Alive).Select(e => e.TargetId).Where(id => f.Find(id) is { Alive: true }).Distinct()];
                    Assert.True(prey.Length <= 1);
                    if (prey.Length == 1 && f.Find(prey[0]) is Raider { Role: not Role.Tank }) hunting += Fight.Dt;
                });
            return (hunting / packs, packs);
        }
        var (alone, _) = Watch(false);
        var (called, _) = Watch(true);
        output.WriteLine($"a pack hunts somebody for {alone:0.0} s, and {called:0.0} s when the tank was warned");
        Assert.True(alone < 8f && called < alone - 1f);
    }

    /// <summary>She is held where she comes down, and does not spin on the spot.</summary>
    [Fact]
    public void SheMovesLikeAnAnimal()
    {
        float turned = 0f, time = 0f, far = 0f;
        int leaps = 0, landings = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            Fight fight = Pupil.Start("ashka", seed);
            Vector2 faced = fight.Boss.Facing;
            Sim.Run(fight, f =>
            {
                float step = MathF.Acos(Math.Clamp(Vector2.Dot(faced, f.Boss.Facing), -1f, 1f));
                Assert.True(step < 0.2f);
                (turned, time, faced) = (turned + step, time + Fight.Dt, f.Boss.Facing);
                foreach (FightEvent e in f.Events.Where(e => e.SourceId == f.Boss.Id))
                {
                    if (e.Kind == EventKind.Leap) { leaps++; far = MathF.Max(far, e.Amount); }
                    if (e.Kind == EventKind.HazardImpact) landings++;
                }
            });
        }
        output.WriteLine($"{leaps} leaps, at most {far:0.0} m; {turned / time * 60f / MathF.Tau:0.0} full turns a minute");
        Assert.True(leaps <= landings + 20 && leaps / (time / 60f) < 2.5f && far < 16f);
    }

    [Theory, MemberData(nameof(Bosses))]
    public void TheyTalkButNotAllTheTime(string id)
    {
        int lines = 0;
        float time = 0f;
        for (int seed = 0; seed < 10; seed++)
        {
            Action<Fight> each = Pupil.Leads();
            time += Sim.Run(Pupil.Start(id, seed), f => { each(f); lines += f.Events.Count(e => e.Kind == EventKind.Callout); }).Time;
        }
        output.WriteLine($"{id}: {lines / time * 60f:0.0} lines a minute");
        Assert.InRange(lines / time * 60f, 1f, 9f);
    }

    [Fact]
    public void ShePouncesOntoTheRing()
    {
        int landed = 0;
        Vector2 ring = default;
        Sim.Run(Pupil.Start("ashka", 1), Then(Pupil.Leads(), f =>
        {
            foreach (FightEvent e in f.Events)
            {
                if (e.Kind == EventKind.HazardSpawn) ring = f.Hazards.Find(h => h.Id == e.HazardId)!.Center;
                if (e.Kind != EventKind.HazardImpact) continue;
                Assert.True(Vector2.Distance(f.Boss.Pos, ring) < 0.6f);
                landed++;
            }
        }));
        Assert.True(landed > 2);
    }

    // ---- Gorrum -------------------------------------------------------------------------------------

    [Fact]
    public void RocksStayUntilTheQuakeAndHidePeople()
    {
        int hidden = 0, hit = 0, most = 0, quakes = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            string[] covered = [];
            float broken = 1000f;
            Sim.Run(Pupil.Start("gorrum", seed), f =>
            {
                int rocks = f.Hazards.Count(h => h.Rock && h.Impacted);
                Assert.True(rocks <= 5);
                most = Math.Max(most, rocks);
                if (f.Events.Any(e => e.Kind == EventKind.Soaked)) quakes++;
                if (f.Events.Any(e => e.Kind == EventKind.CastDone && e.Text == "earthshaker")) broken = f.Time;
                if (f.Time > broken + 0.2f && f.Time < broken + 1f) Assert.Equal(0, rocks);
                foreach (Hazard rock in f.Hazards.Where(h => h.Rock && h.Impacted && h.ExpiresAt > 1000f))
                    Assert.All(f.Raiders.Where(r => r.Alive && f.Time >= r.KnockedUntil), r => Assert.True(Vector2.Distance(r.Pos, rock.Center) > 1.45f));
                foreach (FightEvent e in f.Events.Where(e => e.Kind == EventKind.Damage && e.Text == "Earthshaker"))
                {
                    Assert.DoesNotContain(e.TargetId, covered);
                    hit++;
                }
                covered = [.. f.Raiders.Where(r => r.Alive && !r.Moving && f.Hazards.Exists(h => h.Cover && !h.Impacted && h.Contains(r.Pos, -0.3f))).Select(r => r.Id)];
                hidden += covered.Length;
            });
        }
        Assert.True(hidden > 0 && hit > 0 && most > 1 && quakes > 0);
    }

    // ---- Nettle -------------------------------------------------------------------------------------

    [Fact]
    public void VinesMakeAHeapButLeaveTheTank()
    {
        int heaps = 0;
        for (int seed = 0; seed < 10; seed++)
        {
            float landed = -1f;
            Sim.Run(Pupil.Start("nettle", seed), f =>
            {
                if (f.Events.Any(e => e.Kind == EventKind.Knockback))
                {
                    Assert.DoesNotContain(f.Events, e => e.Kind == EventKind.Knockback && e.TargetId == f.Boss.TargetId);
                    landed = f.Time + 0.6f;
                }
                if (landed < 0f || f.Time < landed) return;
                landed = -1f;
                Raider[] heap = [.. f.Raiders.Where(r => r.Alive && r.Id != f.Boss.TargetId)];
                Assert.All(heap, a => Assert.All(heap, b => Assert.True(Vector2.Distance(a.Pos, b.Pos) < 4.5f)));
                heaps++;
            });
        }
        Assert.True(heaps > 10);
    }

    // ---- Ordane -------------------------------------------------------------------------------------

    [Fact]
    public void WhoeverIsNotInTheJudgementYetIsMissing()
    {
        var f = new Fight(3, Ordane.Boss, Party.AnyFive(3, 2, 3));
        var leader = new Leader(3);
        int missing = 0, there = 0;
        while (!f.Over && f.Time < 200f)
        {
            f.Step();
            leader.Lead(f);
            Hazard? light = f.Hazards.Find(h => h.Soak && !h.Impacted);
            foreach (Raider r in f.Raiders.Where(r => r.Alive))
            {
                Assert.Equal(light is not null && !light.Contains(r.Pos) && f.Raiders.Count(o => o.Alive && light.Contains(o.Pos)) < Math.Min(light.SoakNeeded, f.Raiders.Count(o => o.Alive)), f.IsMissing(r));
                if (light is not null) { if (f.IsMissing(r)) missing++; else there++; }
            }
        }
        Assert.True(missing > 0 && there > 0);
    }

    [Fact]
    public void TheTankComesToShareTheLanding()
    {
        int full = 0, all = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            Action<Fight> lead = Pupil.Leads();
            Sim.Run(Pupil.Start("ordane", seed), f =>
            {
                lead(f);
                foreach (FightEvent e in f.Events.Where(e => e.Kind == EventKind.Soaked))
                {
                    all++;
                    if ((int)e.Amount == f.Raiders.Count(r => r.Alive)) full++;
                }
            });
        }
        output.WriteLine($"{full} of {all} landings shared by everybody");
        Assert.True(all > 20 && full > all * 0.6f);
    }

    // ---- Lisbeth ------------------------------------------------------------------------------------

    /// <summary>Counts how often the light hits when everybody is sent one way around her.</summary>
    private static (int Beams, int Hits) SendThem(bool theRightWay)
    {
        int beams = 0, hits = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            float tell = -1f;
            Hazard? beam = null;
            Sim.Run(Pupil.Start("lisbeth", seed), f =>
            {
                if (f.Turned) return; // from then on it comes back, which takes a second answer
                hits += f.Events.Count(e => e.Kind == EventKind.Damage && e.Text == "Sweeping Light");
                if (f.Events.Any(e => e.Kind == EventKind.HazardSpawn))
                {
                    beam = f.Hazards.Find(h => h.Rotating);
                    tell = f.Time + 1f;
                    beams++;
                }
                if (beam is null || f.Time < tell) return;
                Vector2 raid = f.Raiders.Where(r => r.Alive).Aggregate(Vector2.Zero, (sum, r) => sum + r.Pos - beam.Center);
                f.Issue(new Order(Groups.Everyone, OrderKind.Shift, Geometry.Rotate(raid, (theRightWay ? 1f : -1f) * MathF.Sign(beam.TurnRate) * MathF.PI / 2f)));
                beam = null;
            });
        }
        return (beams, hits);
    }

    [Fact]
    public void LeftOrRightMatters()
    {
        (int beams, int hits) = SendThem(true);
        (int others, int struck) = SendThem(false);
        output.WriteLine($"ahead of it: {hits} hits by {beams} beams, towards it: {struck} by {others}");
        Assert.True(hits < beams * 0.2f && struck > others);
    }

    [Fact]
    public void TheThreadPullsUntilItIsCut()
    {
        int pulled = 0, cut = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            Raider? held = null;
            float before = 0f;
            Sim.Run(Pupil.Start("lisbeth", seed), f =>
            {
                if (f.Boss.Casting?.Id == "grasp" && f.Find(f.Boss.CastTargetId) is Raider { Alive: true } r)
                {
                    float now = Vector2.Distance(r.Pos, f.Boss.Pos);
                    if (held == r) { Assert.True(now <= before + 0.3f && r.Casting is null); pulled++; }
                    (held, before) = (r, now);
                }
                else
                {
                    if (f.Events.Any(e => e.Kind == EventKind.Interrupted)) cut++;
                    held = null;
                }
            });
        }
        Assert.True(pulled > 100 && cut > 5);
    }

    // ---- Krag and Dorn ------------------------------------------------------------------------------

    /// <summary>What happened to the charges when everybody was, or was not, told to get behind Dorn.</summary>
    private static (int Charges, int Crashes, int Hits) Charges(bool told)
    {
        int charges = 0, crashes = 0, hits = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            float tell = -1f;
            Sim.Run(Pupil.Start("brothers", seed), f =>
            {
                Assert.DoesNotContain(f.Events, e => e.Kind == EventKind.Damage && e.TargetId == "add0"); // nothing is meant for Krag
                hits += f.Events.Count(e => e.Kind == EventKind.Damage && e.Text == "Stampede");
                if (f.Events.Any(e => e.Kind == EventKind.AuraApplied && e.Text == "dazed" && e.TargetId == f.Boss.Id)) crashes++;
                if (f.Events.Any(e => e.Kind == EventKind.HazardSpawn)) { charges++; tell = f.Time + 1f; }
                if (!told || tell < 0f || f.Time < tell) return;
                f.Issue(new Order(Groups.Everyone, OrderKind.Behind));
                tell = -1f;
            });
        }
        return (charges, crashes, hits);
    }

    [Fact]
    public void KragRunsIntoHisBrotherWhenTheyStandBehindDorn()
    {
        var (charges, crashes, hits) = Charges(told: true);
        var (more, luck, struck) = Charges(told: false);
        output.WriteLine($"told: {crashes} of {charges} crashed, {hits} hits. Untold: {luck} of {more}, {struck} hits");
        Assert.True(crashes > charges * 0.65f && hits < charges * 0.2f && more > charges && struck > hits);
    }

    [Fact]
    public void TheyShareTheirHealthAndTheDaze()
    {
        int dazed = 0;
        Sim.Run(Pupil.Start("brothers", 3), Then(Pupil.Leads(), f =>
        {
            if (f.Enemies.Count < 2) return;
            Enemy krag = f.Enemies[1];
            Assert.True(krag.Def.Id == "krag" && MathF.Abs(krag.Hp - f.Boss.Hp) < f.Boss.MaxHp * 0.1f && krag.MaxHp == f.Boss.MaxHp);
            if (f.Boss.FindAura("dazed") is null) return;
            dazed++;
            Assert.NotNull(krag.FindAura("dazed"));
            if (dazed > 1 && !f.Events.Any(e => e is { Kind: EventKind.AuraApplied, Text: "dazed" })) Assert.DoesNotContain(f.Events, e => e.Kind == EventKind.Swing && e.SourceId == f.Boss.Id);
        }));
        Assert.True(dazed > 100);
    }

    private static Action<Fight> Then(Action<Fight> first, Action<Fight> next) => f => { first(f); next(f); };

    // ---- Osric --------------------------------------------------------------------------------------

    [Fact]
    public void ACaughtSoulGoesBackAndAnEatenOneFeedsHim()
    {
        int caught = 0, eaten = 0;
        for (int seed = 0; seed < 30; seed++)
            Sim.Run(Pupil.Start("osric", seed), f =>
            {
                int stacks = f.Boss.FindAura("fed")?.Stacks ?? 0;
                foreach (FightEvent e in f.Events.Where(e => e is { Kind: EventKind.Soaked, Text: "soul_harvest" }))
                {
                    if (e.Amount == 0f) { eaten++; Assert.True(stacks > 0); continue; }
                    caught++;
                    Assert.NotEqual(e.SourceId, e.TargetId);
                    Assert.Null(((Raider)f.Find(e.TargetId)!).FindAura("soulless"));
                }
            });
        output.WriteLine($"unasked they caught {caught}, and he ate {eaten}");
        Assert.True(caught > 10 && eaten > 10);
    }

    [Theory]
    [InlineData(-1), InlineData(0), InlineData(1), InlineData(2)]
    public void ThePlayerSaysWhoTakesTheHammer(int answer)
    {
        int falls = 0, everybody = 0;
        for (int seed = 0; seed < 20; seed++)
            Sim.Run(Pupil.Start("osric", seed), Then(Pupil.Leads("last_toll"), f =>
            {
                if (f.Offer is not null && answer >= 0) Assert.True(f.Choose(answer));
                if (!f.Events.Any(e => e is { Kind: EventKind.CastDone, Text: "last_toll" })) return;
                falls++;
                int hit = f.Events.Where(e => e is { Kind: EventKind.Damage, Text: "Last Toll" }).Select(e => e.TargetId).Distinct().Count();
                if (hit > 1) everybody++;
                if (answer == 0) Assert.True(hit <= 1);
                if (answer == 2) Assert.True(hit == 0 && f.Boss.FindAura("fed") is { Stacks: >= 2 });
            }));
        Assert.True(falls > 10 && everybody == (answer == -1 ? falls : 0) , $"{falls} falls, {everybody} on everybody");
    }

    // ---- Edric --------------------------------------------------------------------------------------

    /// <summary>He is held a step outside the burning circle, looking away from it, so the places behind him are on fire.</summary>
    [Fact]
    public void MeleeGoToHisSideWhenItBurnsBehindHim()
    {
        float held = 0f, idle = 0f;
        for (int seed = 0; seed < 30; seed++)
        {
            Fight f = Pupil.Start("edric", seed);
            Action<Fight> leads = Pupil.Leads(forgets: "planted_blade");
            var sent = new HashSet<int>();
            float still = 0f;
            Vector2 last = f.Boss.Pos;
            Sim.Run(f, g =>
            {
                leads(g);
                Hazard? blade = g.Hazards.Find(h => h.SpellId == "planted_blade");
                if (blade is not null && g.Time > blade.SpawnedAt + 1.5f && sent.Add(blade.Id))
                    g.Issue(new Order(Groups.Everyone, OrderKind.DragBoss, blade.Center + Geometry.DirectionOr(g.ClearOf(blade) - blade.Center, Vector2.UnitY) * (blade.Radius + g.Boss.Reach + 0.8f)));
                still = Vector2.Distance(g.Boss.Pos, last) < 0.02f ? still + Fight.Dt : 0f;
                last = g.Boss.Pos;
                Vector2 back = g.Boss.Pos - g.Boss.Facing * (g.Boss.Reach - 0.4f);
                if (blade is null || still < 3f || blade.Contains(g.Boss.Pos) || !blade.Contains(back)) return; // he stands, and they had time to come
                foreach (Raider r in g.Raiders.Where(r => r.Alive && r.Role == Role.Melee))
                {
                    held += Fight.Dt;
                    if (g.Enemies.Where(e => e.Alive).All(e => Vector2.Distance(r.Pos, e.Pos) > e.Reach + 1.3f)) idle += Fight.Dt;
                }
            });
        }
        output.WriteLine($"melee out of reach for {idle:0} of {held:0} seconds");
        Assert.True(held > 60f);
        Assert.True(idle < held * 0.15f, $"{idle:0} of {held:0} seconds");
    }

    /// <summary>Whoever drags him as told has him out of the shelter, however sloppily they do it.</summary>
    [Fact]
    public void ADragOutOfTheCircleNeverStopsInsideIt()
    {
        int told = 0, still = 0;
        for (int seed = 0; seed < 60; seed++)
        {
            Fight f = Pupil.Start("edric", seed);
            var leader = new Leader(seed);
            float at = -1f;
            Hazard? blade = null;
            Sim.Run(f, g =>
            {
                leader.Lead(g);
                if (g.Hazards.Find(h => h.SpellId == "planted_blade") is Hazard now && now != blade) (blade, at) = (now, -1f);
                if (g.Events.Exists(e => e.Kind == EventKind.OrderFollowed && e.Text == "DragBoss")) at = g.Time;
                if (blade is null || at < 0f || g.Time < at + 7f || !g.Hazards.Contains(blade)) return;
                told++;
                if (g.Boss.FindAura("blade_ward") is not null) still++;
                at = -1f;
            });
        }
        output.WriteLine($"sheltered 7 seconds after the order: {still} of {told}");
        Assert.True(told > 60 && still <= told * 0.04f, $"{still} of {told}");
    }

    [Theory]
    [InlineData(OrderKind.DragBoss), InlineData(OrderKind.Move)]
    public void NobodySaysTheyComeWhenItBurnsThere(OrderKind kind)
    {
        int honest = 0, asked = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            Fight f = Pupil.Start("edric", seed);
            Hazard? blade = null;
            float at = 0f;
            string? tank = null;
            Sim.Run(f, g =>
            {
                Hazard? now = g.Hazards.Find(h => h.SpellId == "planted_blade");
                if (blade is null && now is not null) (blade, at) = (now, 0f);
                if (blade is null || now != blade) return;
                if (at == 0f && g.Time > blade.SpawnedAt + 0.5f) { g.Issue(new Order(Groups.Everyone, OrderKind.DragBoss, g.ClearOf(blade))); at = 1f; }
                if (at == 1f && g.Time > blade.SpawnedAt + 9f && !blade.Contains(g.Boss.Pos) && g.Boss.TargetId is string holds)
                {
                    tank = holds;
                    asked++;
                    at = 2f;
                    g.Issue(new Order(kind == OrderKind.Move ? holds : Groups.Everyone, kind, blade.Center));
                }
                if (at == 2f && g.Events.Find(e => e.Kind == EventKind.Callout && e.SourceId == tank) is { Text: not null } said)
                {
                    at = 3f;
                    if (Callouts.IsAbout(Moment.InTheFire, said.Text)) honest++;
                    else output.WriteLine($"{seed}: {said.Text}");
                }
            });
        }
        output.WriteLine($"{kind}: {honest} of {asked}");
        Assert.True(asked >= 10 && honest >= asked - 2, $"{honest} of {asked}");
    }

    // ---- Halvard ------------------------------------------------------------------------------------

    /// <summary>How many of those named last live through the last shot. Before: when they are told, in seconds before it.</summary>
    private static (int Shots, int Survived) LastShots(float? before)
    {
        int shots = 0, survived = 0;
        for (int seed = 0; seed < 40; seed++)
        {
            string? marked = null;
            float at = 0f;
            bool told = false;
            Action<Fight> lead = Pupil.Leads("four_shots");
            Sim.Run(Pupil.Start("halvard", seed), f =>
            {
                lead(f);
                foreach (FightEvent e in f.Events.Where(e => e is { Kind: EventKind.AuraApplied, Text: "last_shot" })) (marked, at, told) = (e.TargetId, f.Time + e.Duration, false);
                if (marked is null || f.Time > f.Encounter.EnrageAt) return; // nothing helps against him once he rages
                if (before is float ahead && !told && f.Time >= at - ahead)
                {
                    told = true;
                    f.Issue(new Order(marked, OrderKind.Defensive));
                }
                if (!f.Events.Any(e => e is { Kind: EventKind.Launch, Text: "four_shots" }) || f.Time < at - 0.2f) return;
                shots++;
                if (f.Get(marked).Alive) survived++;
                marked = null;
            });
        }
        return (shots, survived);
    }

    [Fact]
    public void TheRightRaiderNeedsTheOrderAtTheRightTime()
    {
        var (all, told) = LastShots(1.8f);
        var (more, early) = LastShots(9f);
        var (most, alone) = LastShots(null);
        output.WriteLine($"told in time {told} of {all} live, far too early {early} of {more}, untold {alone} of {most}");
        Assert.True(told > all * 0.85f && early < more * 0.5f && alone < most * 0.6f);
    }

    [Fact]
    public void IceHoldsUntilItIsBroken()
    {
        int frozen = 0, freed = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            var spots = new Dictionary<string, Vector2>();
            Sim.Run(Pupil.Start("halvard", seed), Then(Pupil.Leads(), f =>
            {
                bool ice = f.Enemies.Any(e => !e.IsBoss && e.Alive);
                foreach (Raider r in f.Raiders)
                {
                    if (r.FindAura("frozen") is null || !r.Alive || !ice) { if (spots.Remove(r.Id) && r.Alive) freed++; continue; }
                    if (spots.TryAdd(r.Id, r.Pos)) frozen++;
                    Assert.True(Vector2.Distance(spots[r.Id], r.Pos) < 0.5f && r.Casting is null);
                }
                Assert.True(f.Enemies.Count(e => !e.IsBoss && e.Alive) <= (f.Turned ? 2 : 1));
            }));
        }
        output.WriteLine($"{freed} of {frozen} freed");
        Assert.True(frozen > 40 && freed > frozen * 0.7f, $"{freed} of {frozen}");
    }
}
