namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Hexweaver
{
    private static AuraDef Curse(string id, string name, float duration) => new(id, name, Shadow, duration) { Harmful = true, TickEvery = 1f, TickAmount = 2f };

    /// <summary>For everything that leaves one of the two curses.</summary>
    private static Perk[] Curses(Func<AuraDef, AuraDef> change) =>
        new[] { "rot", "swarm", "broken_hive" }.Select(id => (Perk)new Tweak(id, s => s with { Aura = change(s.Aura!) })).ToArray();

    public static readonly ClassDef Class = new("hexweaver", "Hexweaver", Role.Ranged, 95f, "Curses many enemies and lets them wither.",
    [
        new("harvest", "Harvest", Shadow, 0f, 60f) { Aim = Aim.Self, Quick = true, Aura = new("harvest", "Harvest", Shadow, 8f) { Fester = 2f } },
        new("rot", "Rot", Shadow) { Cost = 2f, Use = Use.Missing, Spreads = true, Aura = Curse("rot", "Rot", 14f) },
        new("swarm", "Swarm", Nature) { Cost = 2f, Use = Use.Missing, Spreads = true, Aura = Curse("swarm", "Swarm", 18f) },
        new("siphon", "Siphon", Shadow, 3f, 12f, 28f, 4f) { Cost = 3f, TickEvery = 0.5f, Leech = 0.5f },
        new("hex_bolt", "Hex Bolt", Shadow, 2f, 0f, 28f, 14f) { Cost = 2f, ProjectileSpeed = 20f },
    ],
    [
        [
            new("hexweaver_spite", "Old Spite", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
            new("hexweaver_opening", "Walking Curse", "Channel Siphon while moving. Its cooldown falls to 10 seconds.",
                new Tweak("siphon", s => s with { Mobile = true, Cooldown = 10f })),
        ],
        [
            new("hexweaver_long", "Slow Death", "Rot and Swarm last 20 seconds.",
                Curses(a => a with { Duration = 20f })),
            new("hexweaver_contagious", "Contagious", "When a cursed enemy dies, the curses jump to the next one.",
                Curses(a => a with { Infectious = true })),
        ],
        [
            new("hexweaver_bolt", "Heavy Hex", "Hex Bolt hits for 15.",
                new Tweak("hex_bolt", s => s with { Amount = 15f })),
        ],
        [
            new("hexweaver_hive", "Broken Hive", "Learn Broken Hive: puts Swarm on every enemy near the target.",
                new Learn(new("broken_hive", "Broken Hive", Nature, 0f, 18f) { Cost = 4f, Aim = Aim.Blast, Radius = 7f, Use = Use.Crowd, Aura = Curse("swarm", "Swarm", 18f) }, "rot")),
            new("hexweaver_needle", "Needle", "Learn Needle: 14 damage at once, also on the run.",
                new Learn(new("needle", "Needle", Shadow, 0f, 10f, 28f, 14f) { Cost = 2f, ProjectileSpeed = 34f }, "siphon")),
            new("hexweaver_doll", "Cursed Doll", "Bone Mask also heals a third of all health.",
                new Habit(Quirk.HealingDefense)),
        ],
        [
            new("hexweaver_hungry", "Hungry Dead", "Siphon heals for all of its damage.",
                new Tweak("siphon", s => s with { Leech = 1f })),
        ],
        [
            new("hexweaver_frailty", "Frailty", "Enemies with Rot deal 4% less damage.",
                new Tweak("rot", s => s with { Aura = s.Aura! with { DamageDone = 0.96f } })),
            new("hexweaver_harvest", "Long Harvest", "Harvest lasts 14 seconds.",
                new Tweak("harvest", s => s with { Aura = s.Aura! with { Duration = 14f } })),
        ],
    ])
    {
        Resource = Resource.Mana, ComesBack = 0.5f, Defence = "Bone Mask",
        Taste = new(1f, 1.05f, 20f, 1f, 1.6f),
    };
}
