namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Shadowblade
{
    private static readonly AuraDef Venom = Dot("venom", "Poison", Nature, 10f, 2f, 1f) with { MaxStacks = 5 };

    public static readonly ClassDef Class = new("shadowblade", "Shadowblade", Role.Melee, 90f, "Two blades, fast stabs, stacks of poison, then one big finish.",
    [
        new("shadow_dance", "Shadow Dance", Shadow, 0f, 45f) { Aim = Aim.Self, Use = Use.Dry, Below = 50f, Quick = true, Aura = new("shadow_dance", "Shadow Dance", Shadow, 8f) { Refuel = 2f } },
        new("shadow_step", "Shadow Step", Shadow, 0f, 20f) { Aim = Aim.Self, Use = Use.Far, Quick = true, Leap = Leap.Behind },
        new("eviscerate", "Eviscerate", Shadow, 0f, 0f, Close, 6f) { Cost = 30f, PerStack = 4f, Eats = "venom", Use = Use.Ripe, Patient = true },
        new("twin_stab", "Twin Stab", Physical, 0f, 0f, Close, 7f) { Cost = 12f, Aura = Venom },
    ],
    [
        [
            new("shadowblade_keen", "Keen Blades", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
            new("shadowblade_opening", "Cheap Shot", "Eviscerate costs 20 energy instead of 30.",
                new Tweak("eviscerate", s => s with { Cost = 20f })),
        ],
        [
            new("shadowblade_deep", "Deep Poison", "Poison goes up to 6 stacks.",
                new Tweak("twin_stab", s => s with { Aura = s.Aura! with { MaxStacks = 6 } })),
            new("shadowblade_knives", "Fan of Knives", "Learn Fan of Knives: damage and poison for every enemy nearby.",
                new Learn(new("fan_of_knives", "Fan of Knives", Physical, 0f, 0f, Close, 5f) { Cost = 35f, Aim = Aim.Blast, Radius = 6f, Use = Use.Crowd, Aura = Venom }, "eviscerate")),
        ],
        [
            new("shadowblade_stab", "Sharp Points", "Twin Stab hits for 7.5.",
                new Tweak("twin_stab", s => s with { Amount = 7.5f })),
        ],
        [
            new("shadowblade_smoke", "Smoke Trail", "Shadow Step also halves the damage they take for 3 seconds.",
                new Tweak("shadow_step", s => s with { Aura = new("smoke_trail", "Smoke Trail", Shadow, 3f) { DamageTaken = 0.5f } })),
            new("shadowblade_grim", "Grim Comfort", "Eviscerate heals for half of its damage.",
                new Tweak("eviscerate", s => s with { Leech = 0.5f })),
            new("shadowblade_stalker", "Stalker", "Shadow Step is ready every 10 seconds and returns 15 energy on landing.",
                new Tweak("shadow_step", s => s with { Cooldown = 10f, Gives = 15f })),
        ],
        [
            new("shadowblade_cold", "Cold Finish", "Eviscerate hits for 4 more.",
                new Tweak("eviscerate", s => s with { Amount = 10f })),
        ],
        [
            new("shadowblade_marked", "Marked for Death", "After Eviscerate everybody deals 4% more to the target for 5 seconds.",
                new Tweak("eviscerate", s => s with { Aura = new("marked", "Marked for Death", Shadow, 5f) { Harmful = true, DamageTaken = 1.04f } })),
            new("shadowblade_long", "Long Dance", "Shadow Dance lasts 12 seconds.",
                new Tweak("shadow_dance", s => s with { Aura = s.Aura! with { Duration = 12f } })),
        ],
    ])
    {
        Pace = 1f, Resource = Resource.Energy, ComesBack = 10f, Defence = "Vanish", DefenceLasts = 3f, Quirks = Quirk.QuickKick,
        Taste = new(1.11f, 0.89f),
    };
}
