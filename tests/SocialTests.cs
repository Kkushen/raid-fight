using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

public class SocialTests(ITestOutputHelper output)
{
    /// <summary>How much healing one raider gets from the only healer when three are hit alike, for a given bond.</summary>
    private static int HealedFirst(float bond)
    {
        BossAbility hit = new(new SpellDef("hit", "Hit", School.Shadow, 0.5f), 2f, 12f) { OnFinish = [new HitRaid("Hit", School.Shadow, 40f)] };
        int first = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            RaiderDef[] raid = Sim.Raid(5, Sim.Average, seed).Select((r, i) => r with { Id = $"r{i}", MaxHp = i == 0 ? 1e6f : 100f }).ToArray();
            raid[1] = raid[1] with { Bonds = [new("r4", bond)] };
            string? chosen = null;
            Sim.Run(new Fight(seed, Sim.Boss(hit), raid), f =>
            {
                foreach (FightEvent e in f.Events) if (e.Kind == EventKind.CastStart && e.SourceId == "r1" && e.Text is "rejuvenation" or "regrowth" or "radiant_mend" or "quick_mend" && e.TargetId != "r1") chosen ??= e.TargetId;
            }, 9f);
            if (chosen == "r4") first++;
        }
        return first;
    }

    [Fact]
    public void HealersReachForTheirFriendsFirst()
    {
        int friend = HealedFirst(0.9f), stranger = HealedFirst(0f), rival = HealedFirst(-0.9f);
        output.WriteLine($"healed first in 20 fights: friend {friend}, stranger {stranger}, rival {rival}");
        Assert.True(friend > stranger);
        Assert.True(rival <= stranger);
        Assert.True(friend >= rival + 10);
    }

    private static int Count(string moment, Func<RaiderDef[], RaiderDef[]> change, EncounterDef? boss = null, int size = 10)
    {
        int n = 0;
        Parallel.For(0, 24, seed =>
        {
            int mine = 0;
            Sim.Run(new Fight(seed, boss ?? Morvane.Boss, change(Roster.Generate(seed, size))), f =>
            {
                foreach (FightEvent e in f.Events) if (e.Kind == EventKind.Social && e.Text == moment) mine++;
            });
            Interlocked.Add(ref n, mine);
        });
        return n;
    }

    private static RaiderDef[] AllBonds(RaiderDef[] raid, float value) =>
        raid.Select(r => r with { Bonds = raid.Where(o => o.Id != r.Id).Select(o => new Bond(o.Id, value)).ToArray() }).ToArray();

    [Fact]
    public void FriendsWarnCoverPraiseAndGrieve()
    {
        // Nobody protects others yet, so a class that does has to be made up.
        Sim.AddProtector();
        RaiderDef[] Protected(RaiderDef[] raid, float bond) => AllBonds(raid, bond).Select(r => r.Role == Role.Healer ? r with { Class = "protector", Talents = [] } : r).ToArray();
        foreach (string moment in new[] { Social.Warn, Social.Cover, Social.Praise, Social.Grieve })
        {
            int friends = Count(moment, r => Protected(r, 0.8f)), strangers = Count(moment, r => Protected(r, 0f));
            output.WriteLine($"{moment}: friends {friends}, strangers {strangers}");
            Assert.True(friends > 0);
            Assert.Equal(0, strangers);
        }
    }

    [Fact]
    public void RivalsRaceAndBlameMoreThanFriends()
    {
        Assert.True(Count(Social.Race, r => AllBonds(r, -0.8f)) > 0);
        Assert.Equal(0, Count(Social.Race, r => AllBonds(r, 0.8f)));
        int rivals = Count(Social.Blame, r => AllBonds(r, -0.8f), Gravemaw.Boss), friends = Count(Social.Blame, r => AllBonds(r, 0.8f), Gravemaw.Boss);
        output.WriteLine($"blame: rivals {rivals}, friends {friends}");
        Assert.True(rivals > friends * 2);
    }

    [Fact]
    public void AFriendsWarningGetsPeopleOutSooner()
    {
        var pool = new Zone("pool", "Pool", School.Fire, HazardShape.Circle, 3.4f) { Count = 3, Delay = 1.6f, Lasts = 6f, Damage = 50f, Burn = 50f };
        float Taken(float bond)
        {
            float[] sums = new float[30];
            Parallel.For(0, sums.Length, s =>
            {
                RaiderDef[] raid = AllBonds(Sim.Raid(10, new(0.15f, 0.2f, 0.6f, 0.6f), s), bond);
                for (int i = 0; i < raid.Length; i += 3) raid[i] = raid[i] with { Personality = Sim.Sharp };
                BossAbility drop = new(new SpellDef("pool", "Pool", School.Fire, 0.5f), 3f, 7f) { OnFinish = [pool] };
                sums[s] = Sim.Run(new Fight(s, Sim.Boss(drop), raid), until: 60f).Raiders.Sum(r => r.AvoidableTaken);
            });
            return sums.Sum();
        }
        float friends = Taken(0.8f), strangers = Taken(0f);
        output.WriteLine($"avoidable: with friends {friends:0}, among strangers {strangers:0}");
        Assert.True(friends < strangers * 0.92f);
    }

    [Fact]
    public void ADeathShakesFriendsMoreThanStrangers()
    {
        BossAbility snipe = new(new SpellDef("snipe", "Snipe", School.Shadow, 0.5f), 3f, 1e6f) { Target = TargetRule.CurrentTank, OnFinish = [new HitTarget("Snipe", School.Shadow, 1e6f)] };
        RaiderDef[] raid = Sim.Raid(10, Sim.Average).Select(r => r with { Morale = 0.6f }).ToArray();
        raid[0] = raid[0] with { Bonds = [new(raid[5].Id, 0.9f)] };
        raid[1] = raid[1] with { Bonds = [new(raid[5].Id, 0.9f)] };
        var f = new Fight(1, Sim.Boss(snipe), raid);
        bool died = false;
        Sim.Run(f, x =>
        {
            if (died || !x.Events.Any(e => e.Kind == EventKind.Death)) return;
            died = true;
            Assert.True(x.Raiders[5].Morale < x.Raiders[6].Morale - 0.1f);
            Assert.True(x.Raiders[5].Stress > x.Raiders[6].Stress);
        }, 8f);
        Assert.True(died);
    }

    [Fact]
    public void CalmPeopleSteadyTheOthers()
    {
        static RaiderDef[] Nervous(RaiderDef[] raid, bool anchor) => raid.Select((r, i) => r with
        {
            Bonds = [], Personality = r.Personality with { Composure = anchor && i % 5 == 0 ? 0.95f : 0.2f },
        }).ToArray();
        Assert.True(Count(Social.Steady, r => Nervous(r, true)) > 0);
        Assert.Equal(0, Count(Social.Steady, r => Nervous(r, false)));
    }

    [Fact]
    public void LowSpiritsSlowPeopleDown()
    {
        float Dps(float morale) => Enumerable.Range(0, 8).Average(s =>
            Sim.Run(new Fight(s, Sim.Boss(), Sim.Raid(5, Sim.Average, s).Select(r => r with { Morale = morale })), until: 60f).Raiders.Sum(r => r.DamageDone));
        Assert.True(Dps(0.1f) < Dps(0.8f) * 0.98f);
    }

    [Fact]
    public void PeopleTalkInCharacterButNotAllAtOnce()
    {
        var lines = new HashSet<string>();
        foreach (int size in Sim.Sizes)
        {
            int said = 0;
            float time = 0f; // of three fights: every tenth one with five raiders is a quiet one
            for (int seed = 4; seed < 7; seed++) time += Sim.Run(new Fight(seed, Morvane.Boss, Roster.Generate(seed, size)), x =>
            {
                foreach (FightEvent e in x.Events)
                {
                    if (e.Kind != EventKind.Callout) continue;
                    said++;
                    lines.Add(e.Text!);
                    Assert.DoesNotContain("{0}", e.Text);
                    Assert.False(string.IsNullOrWhiteSpace(e.Text));
                }
            }).Time;
            output.WriteLine($"{size}: {said} lines in {time:0}s");
            Assert.InRange(said / time, 0.05f, 1.6f);
        }
        Assert.True(lines.Count > 40);
    }
}
