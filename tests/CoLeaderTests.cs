using System.Numerics;
using RaidFight.Sim;
using Xunit.Abstractions;

namespace Tests;

/// <summary>A co-leader can play the fight for the player. How well is a question of money and training.</summary>
public class CoLeaderTests(ITestOutputHelper output)
{
    private static readonly LeadSkill
        Cousin = new(0.35f, 1.1f, 2.2f, CallKind.Kick, CallKind.Dodge),
        Trained = new(0.95f, 0.1f, 0.3f, CallKind.Dodge, CallKind.Dodge) { Cool = 0.7f };

    private static Fight With(string boss, int seed, LeadSkill? who)
    {
        EncounterDef def = Encounters.Get(boss);
        float power = 1f + 0.05f * (Loot.LevelOf(def) - 1);
        return new Fight(seed, def, Roster.Starting.Select(r => r with { Power = power, MaxHp = r.MaxHp * power })) { CoLeader = who };
    }

    [Fact]
    public void AGoodOneWinsForYouAndACheapOneHardlyHelps()
    {
        int none = 0, cheap = 0, good = 0, all = 0;
        foreach (string boss in new[] { "gorrum", "nettle", "brothers", "halvard" })
        {
            int Wins(LeadSkill? who) => Enumerable.Range(0, 60).AsParallel().Count(seed => Sim.Run(With(boss, seed, who)).Won);
            (none, cheap, good, all) = (none + Wins(null), cheap + Wins(Cousin), good + Wins(Trained), all + 60);
        }
        output.WriteLine($"of {all}: nobody {none}, the cheap one {cheap}, the good one {good}");
        Assert.True(good > all * 0.9f);
        Assert.True(cheap < all * 0.7f && cheap < good - all * 0.25f);
    }

    [Fact]
    public void TheyPlayTheWholeFightWithoutThePlayersMeter()
    {
        var followed = new HashSet<string>();
        for (int seed = 0; seed < 4; seed++)
        {
            Sim.Run(With("osric", seed, Trained), f =>
            {
                Assert.True(f.Rage == 0f && f.SilentUntil == 0f);
                foreach (FightEvent e in f.Events) if (e is { Kind: EventKind.OrderFollowed, Text: string what }) followed.Add(what);
            });
        }
        output.WriteLine(string.Join(", ", followed));
        Assert.True(followed.Count >= 4);
    }

    [Fact]
    public void TheyDoNotTalkOverThePlayer()
    {
        // The player gathers everybody again and again; nobody sends them apart in between.
        var f = With("nettle", 2, Trained);
        float said = -10f;
        Sim.Run(f, x =>
        {
            if (x.Time > said + 3f && x.SilentUntil <= 0f && x.Rage < 0.6f)
            {
                x.Issue(new Order(Groups.Everyone, OrderKind.Stack, new Vector2(5, 5)));
                said = x.Time;
            }
            if (x.Time - said is > 2f and < 4f) Assert.DoesNotContain(x.Events, e => e is { Kind: EventKind.OrderFollowed, Text: "Spread" or "Shift" });
        }, 60f);
    }

    [Fact]
    public void TheyAnswerWhenThePlayerDoesNot()
    {
        int asked = 0, answered = 0;
        for (int seed = 0; seed < 10; seed++)
        {
            bool open = false;
            float since = 0f;
            Fight f = With("osric", seed, Trained);
            Sim.Run(f, x =>
            {
                if (x.Offer is not null && !open) (asked, since) = (asked + 1, x.Time);
                if (x.Offer is null && open && x.Time - since < 3.8f) answered++; // an offer nobody answers lasts 4 seconds
                open = x.Offer is not null;
            });
        }
        Assert.True(asked > 0 && answered > 0);
    }

    [Fact]
    public void TheSameSeedPlaysTheSameFight()
    {
        Fight a = Sim.Run(With("ashka", 5, Cousin)), b = Sim.Run(With("ashka", 5, Cousin));
        Assert.Equal((a.Time, a.Boss.Hp, a.CoLeaderRage), (b.Time, b.Boss.Hp, b.CoLeaderRage));
    }
}
