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
        if (id is "ashka" or "gorrum")
        {
            Assert.True(alone >= 70 && due >= 90 && ahead >= 95, line);
            return;
        }
        Assert.True(due >= 45 && due <= (stage == 1 ? 98 : 88) && alone < due && ahead >= 75 && ahead > due, line);
        if (stage > 1)
        {
            // At stage two the behind group is already level one. Also check what happens if left alone.
            int behind = Wins(boss, stage - 1, stage - 2), fresh = Wins(boss, 1, 0, led: stage > 2);
            line += $", {behind}% one stage behind, {fresh}% at level 1";
            Assert.True(behind <= 38 && behind < due - 20 && fresh <= 6, line);
        }
        output.WriteLine(line);
    }

    /// <summary>In a raid even a cheap co-leader is better than nobody, and a good one much better.</summary>
    [Fact]
    public void SomebodyHasToLeadARaid()
    {
        LeadSkill cousin = new(0.35f, 1.1f, 2.2f, CallKind.Kick, CallKind.Dodge), captain = new(0.9f, 0.3f, 0.5f, CallKind.Gather, CallKind.Adds) { Cool = 0.7f };
        int nobody = 0, cheap = 0, good = 0;
        foreach (Stage stage in Stages.All.Where(s => s.Size == 10))
            foreach (EncounterDef boss in stage.Bosses)
            {
                int Won(LeadSkill? who) => Enumerable.Range(0, 100).AsParallel().Count(seed => Sim.Run(new Fight(seed, boss, Party.Ten(stage.Number, stage.Number - 1, seed)) { CoLeader = who }).Won);
                (int none, int some, int well) = (Won(null), Won(cousin), Won(captain));
                output.WriteLine($"{boss.Id}: nobody {none}%, a cheap one {some}%, a good one {well}%");
                (nobody, cheap, good) = (nobody + none, cheap + some, good + well);
            }
        Assert.True(cheap > nobody + 25 && good > cheap + 80, $"{nobody}, {cheap}, {good} of 400");
    }
}
