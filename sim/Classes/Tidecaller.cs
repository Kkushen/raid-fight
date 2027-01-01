namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Tidecaller
{
    public static readonly ClassDef Class = new("tidecaller", "Tidecaller", Role.Healer, 110f, "Drums up waves that jump from one hurt friend to the next.",
    [
        new("high_tide", "High Tide", Frost, 0f, 90f, 30f) { IsHeal = true, Cost = 4f, Use = Use.Wounds, Crowd = 3, Below = 0.65f, Aura = new("high_tide", "High Tide", Frost, 8f) { TickEvery = 1f, TickAmount = 4f, Pool = 10f } },
        new("tide_ward", "Tide Ward", Frost, 0f, 12f, 30f) { IsHeal = true, Cost = 2f, Use = Use.TankUpkeep, Stacks = 6, Aura = new("tide_ward", "Tide Ward", Frost, 20f) { MaxStacks = 6, HitHeals = 5f } },
        new("riptide", "Riptide", Frost, 0f, 6f, 30f, 8f) { IsHeal = true, Cost = 2f, Use = Use.Hurt, Below = 0.85f, Aura = new("riptide", "Riptide", Frost, 8f) { TickEvery = 1f, TickAmount = 2f } },
        new("healing_wave", "Healing Wave", Frost, 2f, 0f, 30f, 32f) { IsHeal = true, Cost = 2f, Use = Use.Hurt, Below = 0.55f },
        new("chain_heal", "Chain Heal", Frost, 2f, 0f, 30f, 16f) { IsHeal = true, Cost = 2f, Aim = Aim.Chain, Targets = 4, Radius = 8f, Rest = 13f / 16f, Use = Use.Wounds, Crowd = 1, Below = 0.85f },
        new("splash", "Splash", Frost, 2f, 0f, 28f, 8f) { ProjectileSpeed = 20f },
    ],
    [
        [
            new("tidecaller_song", "Old Songs", "Heals 4% more.",
                new Gain { Healing = 1.04f }),
            new("tidecaller_opening", "Rolling Wave", "Cast Healing Wave while moving. It takes 1.6 seconds instead of 2. Cleansing Tide safely dispels a second ally within 8m.",
                new Tweak("healing_wave", s => s with { Mobile = true, CastTime = 1.6f }), new Habit(Quirk.CleansingTide)),
        ],
        [
            new("tidecaller_undertow", "Undertow", "Chain Heal jumps once more.",
                new Tweak("chain_heal", s => s with { Targets = 5 })),
            new("tidecaller_drums", "Quick Drums", "Chain Heal takes 1.7 seconds.",
                new Tweak("chain_heal", s => s with { CastTime = 1.7f })),
        ],
        [
            new("tidecaller_strong", "Strong Current", "Chain Heal starts with 18.",
                new Tweak("chain_heal", s => s with { Amount = 18f, Rest = 13f / 18f })),
        ],
        [
            new("tidecaller_current", "Long Current", "Chain Heal jumps up to 14 metres.",
                new Tweak("chain_heal", s => s with { Radius = 14f })),
            new("tidecaller_shell", "Coral Shell", "Healing Wave also leaves a shield of 6.",
                new Tweak("healing_wave", s => s with { Aura = new("coral_shell", "Coral Shell", Frost, 8f) { Absorb = 6f } })),
            new("tidecaller_march", "Marching Beat", "Riptide also makes its target run 25% faster.",
                new Tweak("riptide", s => s with { Aura = s.Aura! with { Speed = 1.25f } })),
        ],
        [
            new("tidecaller_ward", "Longer Ward", "Tide Ward lasts for 8 hits.",
                new Tweak("tide_ward", s => s with { Stacks = 8, Aura = s.Aura! with { MaxStacks = 8 } })),
        ],
        [
            new("tidecaller_spring", "Spring Tide", "High Tide is ready every 60 seconds.",
                new Tweak("high_tide", s => s with { Cooldown = 60f })),
            new("tidecaller_deep", "Deep Water", "High Tide lasts 12 seconds.",
                new Tweak("high_tide", s => s with { Aura = s.Aura! with { Duration = 12f } })),
        ],
    ])
    {
        Resource = Resource.Mana, ComesBack = 0.5f, Defence = "Big Belly",
        Taste = new(0.96f, 1.1f, 13f, 0.7f, 1.8f),
    };
}
