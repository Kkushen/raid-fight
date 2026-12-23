using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>The bosses for five: what holds for all of them, then what each one teaches.</summary>
public class FiveBossTests(ITestOutputHelper output)
{
    public static IEnumerable<object[]> Bosses => FiveBosses.All.Skip(1).Select(e => new object[] { e.Id });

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
        Assert.True(taught.Wins >= 88 && alone.Wins is >= 15 and <= 80 && taught.Seconds is > 120 and < 240, line);
    }

    [Theory, MemberData(nameof(Bosses))]
    public void OneThingHappensAtATime(string id)
    {
        for (int seed = 0; seed < 20; seed++)
        {
            float last = -100f;
            Sim.Run(Pupil.Start(id, seed), f =>
            {
                Assert.Null(f.Offer);
                foreach (FightEvent e in f.Events.Where(e => e.Kind == EventKind.CastStart && e.SourceId == f.Boss.Id))
                {
                    Assert.True(f.Time - last > 9f, $"{e.Text} came {f.Time - last:0.0} s after the one before");
                    last = f.Time;
                }
            });
        }
    }

    [Theory, MemberData(nameof(Bosses))]
    public void ItIsExplainedAndItDropsSomething(string id)
    {
        EncounterDef boss = Encounters.Get(id);
        Assert.NotEmpty(boss.Teaches);
        Assert.All(boss.Teaches, t => Assert.Equal(t.Answer, Fight.CallFor(boss.Boss.Abilities.First(a => a.Spell.Id == t.SpellId))));
        MainStat[] five = [.. Roster.Starting.Select(r => Loot.MainOf(r.Class, r.Role))];
        for (int seed = 0; seed < 50; seed++) Assert.Equal(2, Loot.Drop(boss, five, new Random(seed)).Count);
    }

    /// <summary>Somebody who does everything right except for the new thing.</summary>
    [Theory]
    [InlineData("ashka", "the_pack"), InlineData("gorrum", "earthshaker"), InlineData("nettle", "spore_seeds"), InlineData("ordane", "judgement"), InlineData("lisbeth", "sweeping_light")]
    public void TheNewThingDecides(string id, string lesson)
    {
        Score all = Play(id, 200, () => Pupil.Leads()), without = Play(id, 200, () => Pupil.Leads(forgets: lesson));
        output.WriteLine($"{id}: with it {all}, without {without}");
        Assert.True(without.Wins <= all.Wins - 10 && without.Down > all.Down + 0.3f);
    }

    // ---- Ashka --------------------------------------------------------------------------------------

    [Fact]
    public void ThePackHuntsOneRaiderAndNotTheTank()
    {
        for (int seed = 0; seed < 20; seed++)
            Sim.Run(Pupil.Start("ashka", seed), f =>
            {
                string?[] prey = [.. f.Enemies.Where(e => !e.IsBoss && e.Alive && f.Find(e.TargetId) is { Alive: true }).Select(e => e.TargetId).Distinct()];
                Assert.True(prey.Length <= 1);
                if (prey.Length == 1 && f.Raiders.Any(r => r.Alive && r.Role != Role.Tank)) Assert.NotEqual(Role.Tank, f.Raiders.First(r => r.Id == prey[0]).Role);
            });
    }

    [Fact]
    public void ShePouncesOntoTheRing()
    {
        int landed = 0;
        Vector2 ring = default;
        Sim.Run(Pupil.Start("ashka", 1), f =>
        {
            foreach (FightEvent e in f.Events)
            {
                if (e.Kind == EventKind.HazardSpawn) ring = f.Hazards.Find(h => h.Id == e.HazardId)!.Center;
                if (e.Kind != EventKind.HazardImpact) continue;
                Assert.True(Vector2.Distance(f.Boss.Pos, ring) < 0.6f);
                landed++;
            }
        });
        Assert.True(landed > 2);
    }

    // ---- Gorrum -------------------------------------------------------------------------------------

    [Fact]
    public void OnlyTheLastRockStaysAndItHidesPeople()
    {
        int hidden = 0, hit = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            string[] covered = [];
            Sim.Run(Pupil.Start("gorrum", seed), f =>
            {
                Assert.True(f.Hazards.Count(h => h.Rock && h.Impacted) <= 2); // the old one goes a step after the new one lands
                foreach (Hazard rock in f.Hazards.Where(h => h.Rock && h.Impacted && h.ExpiresAt > 1000f))
                    Assert.All(f.Raiders.Where(r => r.Alive && f.Time >= r.KnockedUntil), r => Assert.True(Vector2.Distance(r.Pos, rock.Center) > 1.5f));
                foreach (FightEvent e in f.Events.Where(e => e.Kind == EventKind.Damage && e.Text == "Earthshaker"))
                {
                    Assert.DoesNotContain(e.TargetId, covered);
                    hit++;
                }
                Hazard? shade = f.Hazards.Find(h => h.Cover && !h.Impacted);
                covered = shade is null ? [] : [.. f.Raiders.Where(r => r.Alive && !r.Moving && shade.Contains(r.Pos, -0.3f)).Select(r => r.Id)];
                hidden += covered.Length;
            });
        }
        Assert.True(hidden > 0 && hit > 0);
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
}
