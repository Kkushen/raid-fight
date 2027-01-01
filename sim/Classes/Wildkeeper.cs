namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Wildkeeper
{
    private static readonly AuraDef Rejuvenation = Hot("rejuvenation", "Rejuvenation", Nature, 12f, 1f, 2f);

    public static readonly ClassDef Class = new("wildkeeper", "Wildkeeper", Role.Healer, 100f, "Plants heals early and lets them grow.",
    [
        new("full_bloom", "Full Bloom", Nature, 0f, 90f) { IsHeal = true, Aim = Aim.Self, Use = Use.Wounds, Crowd = 3, Below = 0.6f, Aura = new("full_bloom", "Full Bloom", Nature, 8f) { Growth = 2f } },
        new("lifebloom", "Lifebloom", Nature, 0f, 0f, 30f) { IsHeal = true, Cost = 2f, Use = Use.TankUpkeep, ProjectileSpeed = Bolt, Aura = Hot("lifebloom", "Lifebloom", Nature, 15f, 1f, 4f) with { OnlyOne = true } },
        new("wild_growth", "Wild Growth", Nature, 1.5f, 10f, 30f) { IsHeal = true, Cost = 5f, Aim = Aim.Group, Targets = 6, Use = Use.Wounds, Crowd = 3, Below = 0.8f, Aura = Hot("wild_growth", "Wild Growth", Nature, 6f, 1f, 2f) },
        new("regrowth", "Regrowth", Nature, 2f, 0f, 30f, 16f) { IsHeal = true, Cost = 3f, Use = Use.Hurt, Below = 0.6f, After = "rejuvenation" },
        new("rejuvenation", "Rejuvenation", Nature, 0f, 0f, 30f) { IsHeal = true, Cost = 1f, Use = Use.Scratched, Aura = Rejuvenation },
        new("thorn_dart", "Thorn Dart", Nature, 2f, 0f, 28f, 8f) { ProjectileSpeed = Bolt },
    ],
    [
        [
            new("wildkeeper_green", "Green Hands", "Heals 4% more.",
                new Gain { Healing = 1.04f }),
            new("wildkeeper_opening", "Early Spring", "Regrowth takes 1.2 seconds instead of 2. Natural Remedy heals dispelled allies for 3 every 2s for 6s.",
                new Tweak("regrowth", s => s with { CastTime = 1.2f }), new Habit(Quirk.NaturalRemedy)),
        ],
        [
            new("wildkeeper_germinate", "Germination", "For sustained tank damage. Rejuvenation can stack twice on one ally.",
                new Tweak("rejuvenation", s => s with { Aura = s.Aura! with { MaxStacks = 2 } })),
            new("wildkeeper_canopy", "Great Canopy", "For raid damage. Wild Growth heals up to 9 instead of 6 for the same 5 mana.",
                new Tweak("wild_growth", s => s with { Targets = 9 })),
        ],
        [
            new("wildkeeper_sap", "Sweet Sap", "Rejuvenation lasts 15 seconds.",
                new Tweak("rejuvenation", s => s with { Aura = s.Aura! with { Duration = 15f } })),
        ],
        [
            new("wildkeeper_swiftmend", "Swiftmend", "Learn Swiftmend: uses up a Rejuvenation to heal 24 at once.",
                new Learn(new("swiftmend", "Swiftmend", Nature, 0f, 12f, 30f, 24f) { IsHeal = true, Cost = 2f, Use = Use.Hurt, Below = 0.6f, Eats = "rejuvenation" }, "lifebloom")),
            new("wildkeeper_thorns", "Thornbloom", "Lifebloom also lowers the damage they take by 6%.",
                new Tweak("lifebloom", s => s with { Aura = s.Aura! with { DamageTaken = 0.94f } })),
            new("wildkeeper_steps", "Light Steps", "Runs 15% faster and can cast Regrowth while moving.",
                new Habit(Quirk.Swift), new Tweak("regrowth", s => s with { Mobile = true })),
        ],
        [
            new("wildkeeper_buds", "Fat Buds", "Regrowth heals for 20.",
                new Tweak("regrowth", s => s with { Amount = 20f })),
        ],
        [
            new("wildkeeper_seeds", "Seeds", "Full Bloom also puts Rejuvenation on the ten most hurt.",
                new Tweak("full_bloom", s => s with { Then = new("seeds", "Seeds", Nature, Range: 40f) { IsHeal = true, Aim = Aim.Group, Targets = 10, Aura = Rejuvenation } })),
            new("wildkeeper_roots", "Deep Roots", "Full Bloom lasts 14 seconds.",
                new Tweak("full_bloom", s => s with { Aura = s.Aura! with { Duration = 14f } })),
        ],
    ])
    {
        Resource = Resource.Mana, ComesBack = 0.5f, Defence = "Bark",
        Taste = new(0.86f, 1.04f, 37f, 0f, 0.8f),
    };
}
