namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Frostweaver
{
    private static AuraDef Frozen(float seconds) => new("frozen", "Frozen", Frost, seconds) { Harmful = true, AddsOnly = true, Speed = 0.01f, Stuns = true };

    public static readonly ClassDef Class = new("frostweaver", "Frostweaver", Role.Melee, 100f, "Slow, heavy blows of ice. Collects frost, then shatters it.",
    [
        new("deep_winter", "Deep Winter", Frost, 0f, 60f, Close, 20f) { Aim = Aim.Blast, Radius = 12f, Aura = Frozen(4f) },
        new("ice_slide", "Ice Slide", Frost, 0f, 15f) { Aim = Aim.Self, Use = Use.Far, Quick = true, Leap = Leap.Front },
        new("frozen_image", "Frozen Image", Frost, 0f, 30f) { Aim = Aim.Self, IsHeal = true, Use = Use.Danger, Quick = true, Hides = true, Leap = Leap.Away },
        new("ring_of_frost", "Ring of Frost", Frost, 0f, 15f, Close, 10f) { Aim = Aim.Blast, Radius = 6f, Use = Use.Crowd, Lights = 1, Aura = Frozen(3f) },
        new("shatter", "Shatter", Frost, 0f, 0f, Close, 36f) { Aim = Aim.Chain, Targets = 6, Radius = 6f, Rest = 1f / 3f, Spends = 5 },
        new("frost_cut", "Frost Cut", Frost, 0f, 0f, Close, 11f) { Lights = 1 },
    ],
    [
        [
            new("frostweaver_blood", "Cold Blood", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
            new("frostweaver_opening", "Winter's End", "Shatter hits 40% harder below 30% target health.",
                new Tweak("shatter", s => s with { Finisher = 1.4f })),
        ],
        [
            new("frostweaver_brisk", "Brisk Cold", "Shatter needs 4 frost and hits for 32.",
                new Tweak("shatter", s => s with { Spends = 4, Amount = 32f })),
            new("frostweaver_splinters", "Splinters", "Shatter hits everybody else for 20.",
                new Tweak("shatter", s => s with { Rest = 20f / 36f })),
        ],
        [
            new("frostweaver_edge", "Cold Edge", "Frost Cut hits for 12.",
                new Tweak("frost_cut", s => s with { Amount = 12f })),
        ],
        [
            new("frostweaver_reach", "Long Reach", "Shatter reaches 12 metres.",
                new Tweak("shatter", s => s with { Range = 12f })),
            new("frostweaver_skin", "Cold Skin", "After Frozen Image she takes 40% less damage for 4 seconds.",
                new Tweak("frozen_image", s => s with { Aura = new("cold_skin", "Cold Skin", Frost, 4f) { DamageTaken = 0.6f } })),
            new("frostweaver_thin", "Thin Ice", "Everybody deals 20% more to frozen adds.",
                new Tweak("ring_of_frost", s => s with { Aura = s.Aura! with { DamageTaken = 1.2f } }),
                new Tweak("deep_winter", s => s with { Aura = s.Aura! with { DamageTaken = 1.2f } })),
        ],
        [
            new("frostweaver_deep", "Deep Frost", "Ring of Frost gives 3 frost.",
                new Tweak("ring_of_frost", s => s with { Lights = 3 })),
        ],
        [
            new("frostweaver_long", "Long Winter", "Deep Winter freezes adds for 8 seconds.",
                new Tweak("deep_winter", s => s with { Aura = s.Aura! with { Duration = 8f } })),
            new("frostweaver_brittle", "Brittle", "Everybody deals 5% more to enemies hit by Deep Winter for 10 seconds.",
                new Tweak("deep_winter", s => s with { Then = new("brittle", "Brittle", Frost, Range: 12f) { Aim = Aim.Blast, Radius = 12f, Aura = new("brittle", "Brittle", Frost, 10f) { Harmful = true, DamageTaken = 1.05f } } })),
        ],
    ])
    {
        Charges = "Frost", MostCharges = 5, Defence = "Ice Shell",
        Main = MainStat.Intellect, Taste = new(1.26f, 0.86f),
    };
}
