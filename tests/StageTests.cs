using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>Level and gear decide which stage a guild can beat, for the five-mans and the first raid of ten.</summary>
public class StageTests(ITestOutputHelper output)
{
    public static IEnumerable<object[]> Bosses => Stages.All.SelectMany(s => s.Bosses).Select(b => new object[] { b.Id });

    private static int Wins(EncounterDef boss, int level, int gear, bool led = true)
    {
        const int seeds = 150;
        bool ten = Stages.All.First(s => s.Bosses.Contains(boss)).Size == 10;
        return Enumerable.Range(0, seeds).AsParallel().Count(seed =>
            Sim.Run(new Fight(seed, boss, ten ? Party.Ten(level, gear, seed) : Party.AnyFive(level, gear, seed)), led ? new Leader(seed).Lead : null).Won) * 100 / seeds;
    }

    [Theory, MemberData(nameof(Bosses))]
    public void AGuildHasToGrowIntoEachStage(string id)
    {
        EncounterDef boss = Encounters.Get(id);
        int stage = Stages.Of(boss);
        int due = Wins(boss, stage, stage - 1), alone = Wins(boss, stage, stage - 1, led: false), ahead = Wins(boss, stage + 1, stage);
        string line = $"{stage} {id}: {due}% as expected ({alone}% without calls), {ahead}% one stage ahead";
        Assert.True(due >= 45 && due <= (stage == 1 ? 98 : 88) && alone < due && ahead >= 75 && ahead > due, line);
        if (stage > 1)
        {
            int behind = Wins(boss, stage - 1, stage - 2), fresh = Wins(boss, 1, 0);
            line += $", {behind}% one stage behind, {fresh}% at level 1";
            Assert.True(behind <= 38 && behind < due - 20 && fresh <= 6, line);
        }
        output.WriteLine(line);
    }
}
