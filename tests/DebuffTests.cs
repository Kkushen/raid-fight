using RaidFight.Sim;

namespace Tests;

public class DebuffTests
{
    private static Fight Party(AuraDef aura, string? healer = null)
    {
        var raid = Sim.Raid(5, Sim.Sloppy);
        int i = Array.FindIndex(raid, r => r.Role == Role.Healer);
        if (healer == null) raid = raid.Where(r => r.Role != Role.Healer).ToArray();
        else raid[i] = raid[i] with { Class = healer, Talents = [healer + "_opening"], Personality = Sim.Sharp };
        return new Fight(7, Sim.Boss(Sim.Once(new Afflict(aura))), raid);
    }

    private static AuraDef Effect(Affliction kind) => new("mark", "Mark", School.Fire, 8)
        { Harmful = true, Cleansable = true, Effect = kind };

    [Fact]
    public void BombHitsEveryoneOnlyOnExpiry()
    {
        var f = Party(Effect(Affliction.Bomb));
        int hits = 0;
        Sim.Run(f, x => hits += x.Events.Count(e => e.Kind == EventKind.Damage && e.Text == "Mark"), 12);
        Assert.Equal(f.Raiders.Count, hits);
        Assert.Equal(Removal.Expired, Assert.Single(f.DispelLog).Result);
    }

    [Theory]
    [InlineData("lightbringer", "purifying_light", 8)]
    [InlineData("wildkeeper", "natural_remedy", 8)]
    [InlineData("stormkeeper", "", 6)]
    public void CleanseTalents(string healer, string boon, int cooldown)
    {
        var f = Party(Effect(Affliction.Bomb), healer);
        Sim.Run(f, until: 5);
        var e = Assert.Single(f.DispelLog);
        Assert.Equal(Removal.Clean, e.Result);
        Assert.InRange(f.Raiders.Single(r => r.Role == Role.Healer).DispelReadyAt - f.PulledAt - e.At, cooldown - 0.01f, cooldown + 0.01f);
        if (boon.Length > 0) Assert.NotNull(f.Raiders.Single(r => r.Name == e.Target).FindAura(boon));
    }

    [Fact]
    public void StackedRaidWaitsUnlessExplicitlyTargeted()
    {
        var f = Party(Effect(Affliction.Unstable), "lightbringer");
        Sim.Run(f, x =>
        {
            foreach (var r in x.Raiders) r.Pos = x.Raiders[0].Pos;
            if (Math.Abs(x.Time - 3) < 0.01f) x.Issue(new Order(Groups.Healers, OrderKind.Dispel));
        }, 5);
        var carrier = f.Raiders.Single(r => r.FindAura("mark") != null);
        Assert.Empty(f.DispelLog);
        f.Issue(new Order(Groups.Healers, OrderKind.Dispel, TargetId: carrier.Id));
        Sim.Run(f, x => { foreach (var r in x.Raiders) r.Pos = carrier.Pos; }, 7);
        Assert.Equal(Removal.Unsafe, Assert.Single(f.DispelLog).Result);
        Assert.Contains(f.Raiders, r => r.LastHits.Any(h => h.What == "Mark"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("stormkeeper")]
    public void BloodDropsOnePoolOnEitherEnding(string? healer)
    {
        var f = Party(Effect(Affliction.Molten), healer);
        Sim.Run(f, x =>
        {
            if (healer != null && Math.Abs(x.Time - 2) < 0.01f)
                x.Issue(new Order(Groups.Healers, OrderKind.Dispel, TargetId: x.Raiders.Single(r => r.FindAura("mark") != null).Id));
        }, 11);
        Assert.Single(f.Hazards.Where(h => h.SpellId == "molten_blood"));
        Assert.Equal(healer == null, Assert.Single(f.DispelLog).Result == Removal.Expired);
    }

    [Fact]
    public void FrostbiteBuildsWithoutRefreshingItsLifetime()
    {
        var f = Party(Effect(Affliction.Frostbite) with { Duration = 20, TickAmount = 1, TickEvery = 2, MaxStacks = 5 });
        Sim.Run(f, until: 18);
        Assert.Contains(f.Raiders, r => r.FindAura("frozen_solid") != null);
        Sim.Run(f, until: 23);
        Assert.DoesNotContain(f.Raiders, r => r.FindAura("mark") != null);
    }

    [Fact]
    public void InfectionSpreadsOnlyFromOriginal()
    {
        var f = Party(Effect(Affliction.Contagion) with { TickAmount = 1, TickEvery = 3 });
        Sim.Run(f, x => { foreach (var r in x.Raiders) r.Pos = x.Raiders[0].Pos; }, 8);
        Assert.Equal(3, f.Raiders.Count(r => r.FindAura("mark") != null));
    }
}
