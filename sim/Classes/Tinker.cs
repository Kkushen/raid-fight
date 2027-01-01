namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Tinker
{
    public static readonly ClassDef Class = new("tinker", "Tinker", Role.Ranged, 110f, "A goblin and his beast: grenades, poison and a turret.",
    [
        new("furnace_breath", "Furnace Breath", Fire, 4f, 60f, 16f, 12f) { Aim = Aim.Front, TickEvery = 1f },
        new("oil_dash", "Oil Dash", Fire, 0f, 20f) { Aim = Aim.Self, Use = Use.OnTheRun, Quick = true, Aura = new("oil_dash", "Oil Dash", Fire, 3f) { Speed = 1.6f } },
        new("turret", "Turret", Physical, 0f, 15f) { Aim = Aim.Self, Spends = 1, Aura = new("turret", "Turret", Physical, 15f) { TickEvery = 1f, TickAmount = 3f, Field = 24f, Shoots = true } },
        new("toxic_spit", "Toxic Spit", Nature, 0f, 0f, 24f) { Spends = 1, Use = Use.Missing, ProjectileSpeed = 20f, Aura = new("toxic_spit", "Toxic Spit", Nature, 10f) { Harmful = true, TickEvery = 1f, TickAmount = 3f, Cloud = 4f } },
        new("grenade", "Grenade", Fire, 0f, 0f, 24f, 8f) { Aim = Aim.Chain, Targets = 2, Radius = 6f, Rest = 1f, ProjectileSpeed = 16f },
    ],
    [
        [
            new("tinker_powder", "Dry Powder", "Deals 2% more damage. Critical hits deal 200% damage instead of 180%.",
                new Gain { Damage = 1.02f, CritDamage = 2f }),
            new("tinker_opening", "Wide Scatter", "Grenade can bounce across 12 metres instead of 6 and hit one extra target.",
                new Tweak("grenade", s => s with { Radius = 12f, Targets = s.Targets + 1 })),
        ],
        [
            new("tinker_strong", "Strong Mix", "Toxic Spit lasts 14 seconds.",
                new Tweak("toxic_spit", s => s with { Aura = s.Aura! with { Duration = 14f } })),
            new("tinker_shrapnel", "Shrapnel", "Grenade hits two additional enemies.",
                new Tweak("grenade", s => s with { Targets = s.Targets + 2 })),
        ],
        [
            new("tinker_bang", "Bigger Bang", "Grenade hits for 9.",
                new Tweak("grenade", s => s with { Amount = 9f })),
        ],
        [
            new("tinker_leaky", "Leaky Flask", "When a poisoned enemy dies, the poison jumps to the next one.",
                new Tweak("toxic_spit", s => s with { Aura = s.Aura! with { Infectious = true } })),
            new("tinker_plating", "Scrap Plating", "He takes 40% less damage during Oil Dash.",
                new Tweak("oil_dash", s => s with { Aura = s.Aura! with { DamageTaken = 0.6f } })),
            new("tinker_repair", "Repair Kit", "The Turret also heals everybody within 8 metres for 1 a second.",
                new Tweak("turret", s => s with { Then = new("repair_kit", "Repair Kit", Nature) { Aim = Aim.Self, Aura = new("repair_kit", "Repair Kit", Nature, 15f) { TickEvery = 1f, TickAmount = 1f, Pool = 8f } } })),
        ],
        [
            new("tinker_oiled", "Oiled Barrel", "The Turret deals 3.5 damage a second.",
                new Tweak("turret", s => s with { Aura = s.Aura! with { TickAmount = 3.5f } })),
        ],
        [
            new("tinker_breath", "Deep Lungs", "Furnace Breath lasts 6 seconds.",
                new Tweak("furnace_breath", s => s with { CastTime = 6f })),
            new("tinker_leftovers", "Leftovers", "Furnace Breath also fills the gadgets.",
                new Tweak("furnace_breath", s => s with { Lights = 1 })),
        ],
    ])
    {
        Charges = "Gadgets", MostCharges = 3, ChargeEvery = 7f, Defence = "Hatch Shut",
        Taste = new(0.99f, 0.95f),
    };
}
