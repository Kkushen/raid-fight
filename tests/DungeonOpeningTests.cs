using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

public class DungeonOpeningTests(ITestOutputHelper output)
{
    // Keep XP from earlier clears. No shop, bench, extra farming or manager perks.
    [Theory]
    [InlineData("brannoch", 0, 99, 100, 99)]
    [InlineData("ashka", 1, 70, 99, 95)]
    [InlineData("gorrum", 2, 70, 99, 95)]
    [InlineData("nettle", 3, 0, 0, 75)]
    [InlineData("ordane", 4, 0, 0, 70)]
    [InlineData("lisbeth", 5, 0, 0, 55)]
    public void TheFirstPartyLearnsToLead(string id, int clears, int leastIdle, int mostIdle, int leastPrepared)
    {
        EncounterDef boss = Encounters.Five[clears];
        Assert.Equal(id, boss.Id);
        var pulls = Enumerable.Range(0, 100).AsParallel().Select(seed =>
        {
            var rng = new Random(seed);
            var guild = new Guild { Members = [.. Roster.Starting.Select(r => new Member
            {
                Def = r with { Talents = [] }, Xp = clears * Prices.XpForWinning,
            })] };
            Fight idle = Sim.Run(guild.Begin(boss, seed));
            Fight bare = Sim.Run(guild.Begin(boss, seed), Pupil.Leads());
            Wearer[] wearers = [.. guild.Party.Select(m => m.Wears)];
            foreach (EncounterDef previous in Encounters.Five.Take(clears))
            {
                guild.Unclaimed.AddRange(Loot.Drop(previous, wearers, rng));
                guild.GiveAll();
            }
            RaiderDef[] trained = Party.Five(1 + clears / 2, 0, seed);
            foreach ((Member m, RaiderDef build) in guild.Members.Zip(trained))
            {
                m.Def = m.Def with { Talents = build.Talents };
                m.Ranks = new(build.Ranks);
            }
            Fight led = Sim.Run(guild.Begin(boss, seed), Pupil.Leads());
            return (Idle: idle.Won, Bare: bare.Won, Prepared: led.Won);
        }).ToArray();
        int idleWins = pulls.Count(p => p.Idle), bareWins = pulls.Count(p => p.Bare), ledWins = pulls.Count(p => p.Prepared);
        output.WriteLine($"{id}: {idleWins} idle, {bareWins} with calls alone, {ledWins} prepared");
        Assert.InRange(idleWins, leastIdle, mostIdle);
        Assert.True(ledWins >= leastPrepared);
        if (clears >= 3) Assert.True(ledWins >= bareWins + 40);
    }
}
