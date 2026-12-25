using System.Numerics;
using RaidFight.Sim;

namespace Tests;

public class SpecialTests
{
    private static Fight Start(int seed = 4, string boss = "morvane", float until = 5f, Func<RaiderDef, RaiderDef>? change = null) =>
        Sim.Run(new Fight(seed, Encounters.Get(boss), Roster.Generate(seed, 20).Select(change ?? (r => r))), until: until);

    [Fact]
    public void SavedSpecialsWaitForTheWord()
    {
        Fight f = Start(seed: 5, until: 0.1f);
        f.Issue(new Order(Groups.Everyone, OrderKind.Save, new Vector2(1, 0)));
        Sim.Run(f, until: 8f);
        Raider[] saving = f.Raiders.Where(r => r.Saves && r.Special >= 0).ToArray();
        Assert.True(saving.Length > 15);
        Sim.Run(f, until: 20f);
        saving = saving.Where(r => r.Alive && r.ReadyAt(r.Special) <= f.Time).ToArray();
        Assert.True(saving.Length >= 7, $"{saving.Length}");
        f.Issue(new Order(Groups.Everyone, OrderKind.Special));
        Sim.Run(f, until: 28f);
        int used = saving.Count(r => r.ReadyAt(r.Special) > f.Time - 8f);
        Assert.True(used >= saving.Length * 0.8f, $"{used} of {saving.Length}");
    }

    [Fact]
    public void OneRaiderUsesItOnWhoWasNamed()
    {
        Sim.AddProtector();
        Fight f = Start(until: 0.1f, change: r => r.Role == Role.Healer ? r with { Class = "protector", Talents = [] } : r);
        f.Issue(new Order(Groups.Everyone, OrderKind.Save, new Vector2(1, 0)));
        Sim.Run(f, until: 20f);
        Raider healer = f.Raiders.First(r => r.Special >= 0 && r.Alive && r.Kit[r.Special].Use == Use.Rescue && r.Role == Role.Healer && r.ReadyAt(r.Special) <= f.Time);
        Raider friend = f.Raiders.First(r => r.Alive && r.Role == Role.Ranged);
        f.Issue(new Order(healer.Id, OrderKind.Special, TargetId: friend.Id));
        bool landed = false;
        Sim.Run(f, x => landed |= x.Events.Any(e => e.Kind == EventKind.AuraApplied && e.TargetId == friend.Id && e.Text == healer.Kit[healer.Special].Aura!.Id), 26f);
        Assert.True(landed);
    }

    [Theory, MemberData(nameof(Sim.Bosses), MemberType = typeof(Sim))]
    public void TheFallenComeBackOnlyAsOftenAsAllowed(string boss)
    {
        Fight f = Start(boss: boss);
        Assert.Equal(2, f.Raises);
        Raider[] fallen = f.Raiders.Where(r => r.Role == Role.Ranged).Take(3).ToArray();
        foreach (Raider r in fallen) r.Hp = 0f;
        Sim.Run(f, until: 6f);
        Assert.All(fallen, r => Assert.False(r.Alive));
        foreach (Raider r in fallen) { f.Issue(new Order(Groups.Everyone, OrderKind.Raise, TargetId: r.Id)); f.Issue(new Order(Groups.Everyone, OrderKind.Raise, TargetId: r.Id)); }
        Sim.Run(f, x => Assert.True(x.Raises >= 0), 9f);
        foreach (Raider r in fallen) f.Issue(new Order(Groups.Everyone, OrderKind.Raise, TargetId: r.Id));
        int raised = 0;
        Sim.Run(f, x => raised += x.Events.Count(e => e.Kind == EventKind.Raised), 25f);
        Assert.InRange(2 - f.Raises, 1, 2);
        Assert.True(f.RaiseBackAt > f.Time);
    }

    /// <summary>Time slows once in a fight at most, not in every fight, and what is chosen happens.</summary>
    [Theory, InlineData(10), InlineData(20)]
    public void ChoicesAreRareAndDoWhatTheySay(int size)
    {
        int fights = 0, asked = 0, raised = 0;
        for (int seed = 0; seed < 25; seed++)
        foreach (string boss in Encounters.Raids.Select(e => e.Id))
        {
            int here = 0;
            string? chosen = null;
            var lead = new Leader(seed);
            Sim.Run(new Fight(seed, Encounters.Get(boss), size == 10 ? Party.Ten(Stages.Of(Encounters.Get(boss)), Stages.Of(Encounters.Get(boss)) - 1, seed) : Roster.Generate(seed, size)), x =>
            {
                lead.Lead(x);
                if (x.Events.Any(e => e.Kind == EventKind.Raised && e.TargetId == chosen)) (raised, chosen) = (raised + 1, null);
                if (x.Offer is not Choice c) return;
                here++;
                Assert.InRange(c.Options.Length, 2, 4);
                Assert.Equal("raise", c.Id);
                chosen = x.Raiders.First(r => !r.Alive && c.Options[0].Name.EndsWith(r.Name)).Id;
                Assert.True(x.Choose(0));
                Assert.False(x.Choose(0));
            }, 600f);
            Assert.True(here <= 1, $"{boss} asked {here} times");
            (fights, asked) = (fights + 1, asked + here);
        }
        Assert.InRange(asked, fights / 10, fights * 3 / 4);
        Assert.True(raised > asked / 2, $"{raised} of {asked} came back");
    }

    [Fact]
    public void AnUnansweredChoiceChangesNothing()
    {
        var a = new Fight(5, Encounters.Get("ysolde"), Roster.Generate(5, 20));
        var b = new Fight(5, Encounters.Get("ysolde"), Roster.Generate(5, 20));
        Sim.Run(a, x => x.Choose(-1), 600f);
        Sim.Run(b, until: 600f);
        Assert.Equal((b.Time, b.Won, b.Boss.Hp), (a.Time, a.Won, a.Boss.Hp));
    }
}
