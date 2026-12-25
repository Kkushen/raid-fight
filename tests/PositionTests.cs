using System.Numerics;
using RaidFight.Sim;

namespace Tests;

public class PositionTests
{
    [Theory, InlineData(5), InlineData(10), InlineData(20), InlineData(40)]
    public void ARaidAtRestStandsInOrderAndStill(int size)
    {
        for (int seed = 0; seed < 5; seed++)
        {
            var f = new Fight(seed, Sim.Boss(), Sim.Raid(size, Sim.Average, seed));
            Sim.Run(f, until: 12f);
            foreach (Raider r in f.Raiders)
            {
                float toBoss = Vector2.Distance(r.Pos, f.Boss.Pos);
                if (r.Role is Role.Tank or Role.Melee || r.Class.UpClose) Assert.True(toBoss is > 2.5f and < 5.3f, $"seed {seed} {r.Name} {r.Role} {r.Index} at {toBoss} boss {f.Boss.Pos} pos {r.Pos} moving {r.Moving} target {f.Boss.TargetId}");
                else Assert.InRange(toBoss, 7f, 18f);
                if (r.Role == Role.Melee) Assert.True(Vector2.Dot(Vector2.Normalize(r.Pos - f.Boss.Pos), f.Boss.Facing) < 0.35f, $"seed {seed}, {r.Class.Id} {r.Index} stands in front at {r.Pos - f.Boss.Pos}, facing {f.Boss.Facing}, moving {r.Moving}, tank {f.Raiders.First(t => t.Role == Role.Tank).Class.Id} on {f.Raiders.First(t => t.Role == Role.Tank).Pos - f.Boss.Pos}, target {f.Boss.TargetId}");
            }
            for (int i = 0; i < size; i++)
            for (int j = 0; j < i; j++)
                Assert.True(Vector2.Distance(f.Raiders[i].Pos, f.Raiders[j].Pos) > 0.75f, $"{f.Raiders[i].Name} and {f.Raiders[j].Name} overlap");

            // From here on they only shuffle now and then: no trembling on the spot.
            int moved = 0, reversals = 0, steps = 0;
            var last = f.Raiders.Select(r => r.Pos).ToArray();
            var step = new Vector2[size];
            Sim.Run(f, x =>
            {
                foreach (Raider r in x.Raiders)
                {
                    Vector2 d = r.Pos - last[r.Index];
                    steps++;
                    if (d.LengthSquared() > 1e-8f) moved++;
                    if (Vector2.Dot(d, step[r.Index]) < -1e-6f) reversals++;
                    (step[r.Index], last[r.Index]) = (d, r.Pos);
                }
            }, 42f);
            Assert.True(moved < steps * 0.06f, $"{moved} of {steps}");
            Assert.True(reversals < steps * 0.001f, $"{reversals} reversals");
        }
    }

    [Fact]
    public void TheBossStaysPutWhileTankedAndTheArenaGrows()
    {
        float before = 0f;
        foreach (int size in Sim.Sizes)
        {
            Fight f = Sim.Run(new Fight(1, Sim.Boss(), Sim.Raid(size, Sim.Average)), x => Assert.True(x.Boss.Pos.Length() < 3.5f), 30f);
            Assert.True(f.ArenaRadius > before);
            before = f.ArenaRadius;
        }
    }

    /// <summary>After a run nobody stares where they came to until their next spell. What they cast at is in front of them all the time.</summary>
    [Fact]
    public void WhoeverStandsLooksAtWhomTheyFight()
    {
        float still = 0f, away = 0f;
        foreach (EncounterDef boss in Encounters.Five)
            Sim.Run(new Fight(3, boss, Party.AnyFive(3, 0, 3)), f =>
            {
                foreach (Raider r in f.Raiders.Where(r => r.Alive && !r.Moving))
                {
                    bool Sees(Unit u) => Vector2.Distance(u.Pos, r.Pos) < 0.3f || Vector2.Dot(Vector2.Normalize(u.Pos - r.Pos), r.Facing) > 0.7f;
                    still++;
                    if (r.Casting is not null && r.CastTargetId is { } id && id != r.Id && f.Find(id) is { } target) Assert.True(Sees(target), $"{boss.Id} {f.Time}: {r.Def.Class} looks away from what they cast at");
                    else if (!f.Raiders.Any(o => o != r && Sees(o)) && !f.Enemies.Any(e => e.Alive && Sees(e))) away++;
                }
            }, 120f);
        Assert.InRange(away / still, 0f, 0.01f);
    }
}
