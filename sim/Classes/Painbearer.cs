namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Painbearer
{
    private static readonly AuraDef Bond = new("bond", "Bond", Holy, 20f) { DamageTaken = 0.85f, Toll = 1f };
    private static readonly AuraDef Circle = new("safe_circle", "Safe Circle", Holy, 8f) { DamageTaken = 0.75f, Toll = 1f };

    public static readonly ClassDef Class = new("painbearer", "Painbearer", Role.Tank, 160f, "A giant who takes the pain of others and shakes it off.",
    [
        new("safe_circle", "Safe Circle", Holy, 0f, 90f, 8f) { IsHeal = true, Aim = Aim.Group, Targets = 40, Use = Use.RaidHit, Aura = Circle },
        new("stone_wall", "Stone Wall", Physical, 0f, 40f) { Aim = Aim.Self, Use = Use.Endangered, Aura = new("stone_wall", "Stone Wall", Physical, 4f) { DamageTaken = 0.4f } },
        new("shake_off", "Shake Off", Holy, 0f, 0f, 28f, 20f) { IsHeal = true, Aim = Aim.Self, Use = Use.Sore, Below = 0.75f, Spends = 5, Quick = true },
        new("bond", "Bond", Holy, 0f, 0f, 30f) { IsHeal = true, Use = Use.Bond, Targets = 2, Quick = true, Aura = Bond },
        new("ground_slam", "Ground Slam", Physical, 0f, 10f, Close, 8f) { Aim = Aim.Blast, Radius = 8f },
        new("fist_blow", "Fist Blow", Physical, 0f, 0f, Close, 7f) { Lights = 1 },
    ],
    [
        [
            new("painbearer_back", "Broad Back", "Takes 4% less damage.",
                new Gain { Taken = 0.96f }),
            new("painbearer_opening", "Second Skin", "Stone Wall blocks 80% of incoming damage instead of 60%.",
                new Tweak("stone_wall", s => s with { Aura = s.Aura! with { DamageTaken = 0.2f } })),
        ],
        [
            new("painbearer_three", "Wide Shoulders", "Bond can be on three allies.",
                new Tweak("bond", s => s with { Targets = 3 })),
            new("painbearer_strong", "Strong Bond", "Bond takes 25% of the damage instead of 15%.",
                new Tweak("bond", s => s with { Aura = Bond with { DamageTaken = 0.75f } })),
        ],
        [
            new("painbearer_quick", "Used to Pain", "Shake Off needs 4 burden.",
                new Tweak("shake_off", s => s with { Spends = 4 })),
        ],
        [
            new("painbearer_deep", "Second Breath", "Shake Off heals for 30.",
                new Tweak("shake_off", s => s with { Amount = 30f })),
            new("painbearer_rooted", "Rooted", "Stone Wall is ready every 25 seconds, and nothing throws him back while it stands.",
                new Tweak("stone_wall", s => s with { Cooldown = 25f, Aura = s.Aura! with { Firm = true } })),
            new("painbearer_comfort", "Comfort", "Bond also heals the ally for 10.",
                new Tweak("bond", s => s with { Amount = 10f })),
        ],
        [
            new("painbearer_stone", "Living Stone", "Stone Wall lasts 6 seconds.",
                new Tweak("stone_wall", s => s with { Aura = s.Aura! with { Duration = 6f } })),
        ],
        [
            new("painbearer_circle", "Great Circle", "Safe Circle reaches 14 metres.",
                new Tweak("safe_circle", s => s with { Range = 14f })),
            new("painbearer_free", "No Regrets", "Safe Circle costs him no health.",
                new Tweak("safe_circle", s => s with { Aura = Circle with { Toll = 0f } })),
        ],
    ])
    {
        Charges = "Burden", MostCharges = 5, Defence = "Brace",
        Taste = new(1.01f, 0.85f),
    };
}
