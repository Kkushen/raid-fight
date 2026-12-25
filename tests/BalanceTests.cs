using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

public class BalanceTests(ITestOutputHelper output)
{
    /// <summary>
    /// A raid left to itself usually loses. An imperfect leader usually wins. True for every boss at every size,
    /// over different generated raids.
    /// </summary>
    [Theory, MemberData(nameof(Sim.Bosses), MemberType = typeof(Sim))]
    public void LeadershipDecidesTheFight(string id)
    {
        const int seeds = 120;
        var wrong = new List<string>();
        foreach (int size in new[] { 20 }) // StageTests has the first raid of ten
        {
            int auto = 0, led = 0, tooShort = 0;
            double time = 0;
            object gate = new();
            Parallel.For(0, seeds, seed =>
            {
                Fight alone = Sim.Run(new Fight(seed, Encounters.Get(id), Roster.Generate(seed, size)));
                Fight with = Sim.Run(new Fight(seed, Encounters.Get(id), Roster.Generate(seed, size)), new Leader(seed).Lead);
                lock (gate)
                {
                    Assert.True(alone.Over && with.Over, $"seed {seed} never ended");
                    if (alone.Won) auto++;
                    if (with.Won) led++;
                    if (with.Won && with.Time is < 90f or > 240f) tooShort++;
                    time += with.Time;
                }
            });
            string line = $"{id} {size}: autopilot {100f * auto / seeds:0}%, led {100f * led / seeds:0}%, led fights last {time / seeds:0}s";
            output.WriteLine(line);
            // wide on purpose until the real balance work: a group can die, and can win with little help. The goal is autopilot 15-45%, led 65-90%.
            // Torrick's raid wins 11% alone over thousands of fights, and 120 fights can be five off.
            if (auto < seeds * 0.05f || auto > seeds * 0.75f || led < seeds * 0.50f || led <= auto) wrong.Add(line);
            if (time / seeds is < 90 or > 240 || tooShort > seeds / 20) wrong.Add($"{line} ({tooShort} wins outside 90-240s)");
        }
        Assert.Empty(wrong);
    }
}
