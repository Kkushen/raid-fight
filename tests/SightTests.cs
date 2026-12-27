using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>Rocks in the way, people out of reach, and what healers can take off somebody.</summary>
public class SightTests(ITestOutputHelper output)
{
    private static BossAbility Drop(float time, bool rock) => new(new SpellDef("rock", "Rock", School.Physical, 0.5f), time, 1e6f)
    {
        Target = TargetRule.RandomNonTank, OnFinish = [new Zone("rock", "Rock", School.Physical, HazardShape.Circle, 4f) { Delay = 3f, Damage = 1f, Rock = rock }],
    };

    private static float FromLine(Vector2 a, Vector2 b, Vector2 p)
    {
        Vector2 way = b - a;
        float along = Math.Clamp(Vector2.Dot(p - a, way) / way.LengthSquared(), 0f, 1f);
        return Vector2.Distance(p, a + way * along);
    }

    [Fact]
    public void NobodyShootsOrHealsThroughARock()
    {
        int shots = 0;
        for (int seed = 0; seed < 25; seed++)
        {
            var f = new Fight(seed, Encounters.Get("gorrum"), Roster.Starting);
            Sim.Run(f, x =>
            {
                Hazard[] rocks = [.. x.Hazards.Where(h => h.Rock && h.Impacted && h.ExpiresAt > x.Time)];
                if (rocks.Length == 0) return;
                foreach (FightEvent e in x.Events.Where(e => e.Kind == EventKind.CastStart))
                {
                    if (x.Find(e.SourceId) is not Raider { Role: Role.Ranged or Role.Healer } r || x.Find(e.TargetId) is not Unit on || on == r) continue;
                    Assert.All(rocks, rock => Assert.True(FromLine(r.Pos, on.Pos, rock.Center) > 1.1f, $"{r.Name} casts {e.Text} through a rock"));
                    shots++;
                }
            });
        }
        Assert.True(shots > 500);
    }

    [Fact]
    public void RangedStillFindAPlaceToShootFrom()
    {
        // With rocks around they do nearly as much as without.
        float Done(bool rock) => Enumerable.Range(0, 30).Sum(seed =>
            Sim.Run(new Fight(seed, Sim.Boss(Drop(3f, rock), Drop(12f, rock)), Sim.Raid(5, Sim.Average, seed)), until: 60f).Raiders.Where(r => r.Role == Role.Ranged).Sum(r => r.DamageDone));
        float with = Done(true), without = Done(false);
        output.WriteLine($"{with:0} with rocks, {without:0} without");
        Assert.True(with > without * 0.85f);
    }

    [Fact]
    public void HealersGoLookingForWhoeverIsTooFarAway()
    {
        int healedLate = 0, straight = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            Fight f = Sim.Run(new Fight(seed, Sim.Boss(), Sim.Raid(20, Sim.Average, seed)), until: 4f);
            Raider healer = f.Raiders.First(r => r.Role == Role.Healer && !r.Class.UpClose), far = f.Raiders.First(r => r.Role == Role.Ranged);
            foreach (Raider r in f.Raiders.Where(r => r.Role == Role.Healer && r != healer).ToArray()) r.Hp = 0f;
            healer.Pos = new Vector2(-20, 0);
            far.Pos = new Vector2(20, 0);
            f.Issue(new Order(healer.Id, OrderKind.Move, healer.Pos));
            f.Issue(new Order(far.Id, OrderKind.Move, far.Pos));
            Sim.Run(f, until: 7f);
            far.Hp = far.MaxHp * 0.4f;
            Vector2 from = healer.Pos;
            bool healed = false;
            Sim.Run(f, x =>
            {
                foreach (FightEvent e in x.Events.Where(e => e.Kind == EventKind.CastStart && e.SourceId == healer.Id && e.TargetId == far.Id))
                {
                    Assert.True(Vector2.Distance(healer.Pos, far.Pos) < 21.5f);
                    healed = true;
                }
            }, 14f);
            if (healed) healedLate++;
            if (MathF.Abs(healer.Pos.Y - from.Y) < 0.3f) straight++;
        }
        output.WriteLine($"{healedLate} of 20 found them, {straight} went in a straight line");
        Assert.True(healedLate >= 15 && straight <= 6);
    }

    [Fact]
    public void WhoeverDodgedDoesNotRunStraightBack()
    {
        int stayed = 0, dodged = 0;
        for (int seed = 0; seed < 40; seed++)
        {
            var f = new Fight(seed, Sim.Boss(Drop(6f, true)), Sim.Raid(5, Sim.Sharp, seed));
            Raider? on = null;
            Vector2 was = default;
            Sim.Run(f, x =>
            {
                if (on is null && x.Hazards.Count > 0 && x.Raiders.Find(r => r.Role == Role.Ranged && Vector2.Distance(r.Pos, x.Hazards[0].Center) < 0.5f) is Raider r) (on, was) = (r, r.Pos);
            }, 16f);
            if (on is null) continue;
            dodged++;
            if (Vector2.Distance(on.Pos, was) > 2f) stayed++;
        }
        output.WriteLine($"{stayed} of {dodged} stayed where they had gone");
        Assert.True(dodged > 5 && stayed >= dodged * 0.8);
    }

    [Fact]
    public void ADispelTakesItOffAndHealersAloneAreSlow()
    {
        var rot = new AuraDef("rot", "Rot", School.Nature, 60f) { Harmful = true, Cleansable = true };
        var ability = Sim.Once(new HitTarget("Rot", School.Nature, 1f) { Aura = rot }, TargetRule.RandomNonTank);
        float Lasts(bool order)
        {
            float sum = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                float gone = 60f;
                Sim.Run(new Fight(seed, Sim.Boss(ability), Sim.Raid(5, Sim.Average, seed)), x =>
                {
                    if (order && MathF.Abs(x.Time - 2.5f) < 0.02f) x.Issue(new Order(Groups.Everyone, OrderKind.Dispel));
                    if (x.Events.Any(e => e.Kind == EventKind.Dispelled)) gone = MathF.Min(gone, x.Time);
                }, 60f);
                sum += gone;
            }
            return sum / 40;
        }
        float told = Lasts(true), alone = Lasts(false);
        output.WriteLine($"gone after {told:0.0} s when told, {alone:0.0} s alone");
        Assert.True(told < 5f && alone > told + 4f);
    }

    [Fact]
    public void TheRecapEndsWithWhatKilledThem()
    {
        int fallen = 0;
        Sim.Run(new Fight(3, Morvane.Boss, Roster.Generate(3, 10)), f =>
        {
            foreach (FightEvent e in f.Events.Where(e => e.Kind == EventKind.Death))
            {
                if (f.Find(e.SourceId) is not Raider r) continue;
                fallen++;
                Assert.InRange(r.LastHits.Count, 1, Raider.HitsKept);
                Assert.Equal(0f, r.LastHits[^1].HpAfter);
            }
        });
        Assert.True(fallen > 0);
    }

    [Fact]
    public void AvoidableDamageIsPartOfWhatTheyTook()
    {
        float avoidable = 0f;
        foreach (EncounterDef e in Encounters.Five)
            for (int seed = 0; seed < 8; seed++)
                Sim.Run(new Fight(seed, e, Roster.Starting), f => Assert.All(f.Raiders, r => Assert.True(r.AvoidableTaken <= r.DamageTaken + 0.01f, $"{e.Id}: {r.AvoidableTaken} of {r.DamageTaken}")))
                    .Raiders.ForEach(r => avoidable += r.AvoidableTaken);
        Assert.True(avoidable > 0f);
    }

    [Fact]
    public void EveryBossHasAStoryAndAPreview()
    {
        foreach (EncounterDef e in Encounters.All)
        {
            Assert.True(e.Story.Length is > 100 and < 230, e.Id); // short enough to be read
            PreviewLine[] lines = Preview.Of(e);
            Assert.True(lines.Count(l => l.SpellId is not null) >= 2, e.Id);
            foreach (PreviewLine l in lines) output.WriteLine($"{e.Id} | {l.Name} | {string.Join(", ", l.Tags)} | {l.Call} | {l.From:0%} | {l.Text}");
        }
    }

    /// <summary>The player decides how to answer an ability. The texts say what it does.</summary>
    [Fact]
    public void ThePreviewInformsAndGivesNoOrders()
    {
        foreach (EncounterDef boss in Encounters.All)
            foreach (Difficulty d in Enum.GetValues<Difficulty>())
            {
                PreviewLine[] lines = Preview.Of(boss.At(d));
                foreach (PreviewLine l in lines)
                {
                    Assert.True(l.Tags.Length > 0, $"{boss.Id}: {l.Name} has no tag");
                    Assert.DoesNotMatch(@"(?i)\b(call (dodge|brace|kick|adds|gather|spread|it)|kick (it|him|her)|dodge|brace|send|must|has to|have to|should|need|somebody has|make sure|stand (to|behind|near|close|still)|stay (away|close|near))\b", l.Text);
                }
                foreach (BossAbility a in boss.Boss.Abilities) Assert.True(lines.Any(l => l.SpellId == a.Spell.Id || l.Name == a.Spell.Name), $"{boss.Id} says nothing about {a.Spell.Name}");
            }
    }
}
