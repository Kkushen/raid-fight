namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Stormkeeper
{
    private static readonly SpellDef Spark = new("spark", "Storm Cut", Storm, Range: 30f, Amount: 13f) { IsHeal = true, Aim = Aim.Group };
    private static readonly SpellDef BladeReturn = new("blade_return", "Blade Return", Storm, Range: 10f, Amount: 8f) { IsHeal = true, Aim = Aim.Group, Targets = 40 };

    public static readonly ClassDef Class = new("stormkeeper", "Stormkeeper", Role.Healer, 120f, "Heals with his sword: every cut mends the one who needs it most.",
    [
        new("eye_of_the_storm", "Eye of the Storm", Storm, 4f, 90f, Close, 6f)
            { Aim = Aim.Blast, Radius = 8f, TickEvery = 1f, Use = Use.Wounds, Crowd = 3, Below = 0.65f, Then = new("eye_rain", "Eye of the Storm", Storm, Range: 14f, Amount: 2f) { IsHeal = true, Aim = Aim.Group, Targets = 40 } },
        new("storm_shield", "Storm Shield", Storm, 0f, 12f, 30f) { IsHeal = true, Cost = 2f, Use = Use.Rescue, Quick = true, Aura = new("storm_shield", "Storm Shield", Storm, 6f) { DamageTaken = 0.7f } },
        new("planted_blade", "Planted Blade", Storm, 0f, 24f)
            { IsHeal = true, Cost = 4f, Aim = Aim.Self, Use = Use.Wounds, Crowd = 2, Below = 0.85f, Aura = new("planted_blade", "Planted Blade", Storm, 8f) { TickEvery = 1f, TickAmount = 2f, Pool = 8f, EndsWith = BladeReturn } },
        new("storm_cut", "Storm Cut", Storm, 0f, 0f, Close, 4f) { Cost = 1f, Then = Spark },
    ],
    [
        [
            new("stormkeeper_storm", "Gathering Storm", "Heals and deals 4% more.",
                new Gain { Damage = 1.04f, Healing = 1.04f }),
            new("stormkeeper_opening", "Storm Watch", "Storm Shield is ready every 8 seconds instead of 12. Quick Cleanse reduces Dispel cooldown from 8s to 6s.",
                new Tweak("storm_shield", s => s with { Cooldown = 8f }), new Habit(Quirk.QuickCleanse)),
        ],
        [
            new("stormkeeper_twin", "Forked Spark", "Storm Cut heals the two most hurt for 9 each.",
                new Tweak("storm_cut", s => s with { Then = Spark with { Targets = 2, Amount = 9f } })),
            new("stormkeeper_deep", "Rooted Blade", "Planted Blade stands for 12 seconds.",
                new Tweak("planted_blade", s => s with { Aura = s.Aura! with { Duration = 12f } })),
        ],
        [
            new("stormkeeper_sharp", "Sharp Steel", "Storm Cut hits for 5.",
                new Tweak("storm_cut", s => s with { Amount = 5f })),
        ],
        [
            new("stormkeeper_long", "Long Arc", "Storm Cut reaches 12 metres.",
                new Tweak("storm_cut", s => s with { Range = 12f })),
            new("stormkeeper_ride", "Ride the Lightning", "Learn Ride the Lightning: jumps to an enemy far away.",
                new Learn(new("ride_the_lightning", "Ride the Lightning", Storm, 0f, 15f) { Aim = Aim.Self, Use = Use.Far, Quick = true, Leap = Leap.Front }, "planted_blade")),
            new("stormkeeper_guard", "Warm Rain", "Storm Shield also heals for 12.",
                new Tweak("storm_shield", s => s with { Amount = 12f })),
        ],
        [
            new("stormkeeper_thunder", "Rolling Thunder", "Blade Return heals for 12.",
                new Tweak("planted_blade", s => s with { Aura = s.Aura! with { EndsWith = BladeReturn with { Amount = 12f } } })),
        ],
        [
            new("stormkeeper_wide", "Wide Storm", "Eye of the Storm heals everybody within 25 metres.",
                new Tweak("eye_of_the_storm", s => s with { Then = s.Then! with { Range = 25f } })),
            new("stormkeeper_endless", "Long Storm", "Eye of the Storm lasts 6 seconds.",
                new Tweak("eye_of_the_storm", s => s with { CastTime = 6f })),
        ],
    ])
    {
        Resource = Resource.Mana, ComesBack = 0.5f, UpClose = true, Defence = "Storm Cloak",
        Taste = new(1f, 0.78f, 48f, 0.57f, 0.56f),
    };
}
