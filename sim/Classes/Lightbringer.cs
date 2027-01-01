namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Lightbringer
{
    public static readonly ClassDef Class = new("lightbringer", "Lightbringer", Role.Healer, 100f, "Big, slow heals along a whip of light, and one that saves a life.",
    [
        new("zenith", "Zenith", Holy, 0f, 60f) { IsHeal = true, Aim = Aim.Self, Use = Use.Wounds, Crowd = 3, Below = 0.6f, Quick = true, Aura = new("zenith", "Zenith", Holy, 8f) { Haste = 2f } },
        new("guardian_light", "Guardian Light", Holy, 0f, 30f, 30f) { IsHeal = true, Cost = 3f, Use = Use.Rescue, Quick = true, Aura = new("guardian_light", "Guardian Light", Holy, 8f) { DamageTaken = 0.6f } },
        new("dawn_prayer", "Dawn Prayer", Holy, 2f, 12f, 30f) { IsHeal = true, Amount = 16f, Cost = 5f, Aim = Aim.Group, Targets = 5, Use = Use.Wounds, Crowd = 3, Below = 0.85f },
        new("quick_mend", "Quick Mend", Holy, 1.2f, 0f, 30f, 24f) { IsHeal = true, Cost = 3f, Use = Use.Hurt, Below = 0.55f },
        new("radiant_mend", "Radiant Mend", Holy, 1.8f, 0f, 30f, 34f) { IsHeal = true, Cost = 2f, Use = Use.Hurt, Below = 0.88f },
        new("light_lash", "Light Lash", Holy, 2f, 0f, 28f, 8f),
    ],
    [
        [
            new("lightbringer_faith", "Faith", "Heals 4% more.",
                new Gain { Healing = 1.04f }),
            new("lightbringer_opening", "First Aid", "Quick Mend takes 0.6 seconds instead of 1.2. Mana cost stays the same. Purifying Light shields dispelled allies for 8 for 6s.",
                new Tweak("quick_mend", s => s with { CastTime = 0.6f }), new Habit(Quirk.PurifyingLight)),
        ],
        [
            new("lightbringer_beacon", "Beacon", "Radiant Mend also heals the tank for 6.",
                new Tweak("radiant_mend", s => s with { Then = new("beacon", "Beacon", Holy, Range: 40f, Amount: 6f) { IsHeal = true, Aim = Aim.Tank } })),
            new("lightbringer_overflow", "Overflowing Light", "Healing past full becomes a shield.",
                new Habit(Quirk.Overflow)),
        ],
        [
            new("lightbringer_cheap", "Easy Words", "Quick Mend costs 2 mana.",
                new Tweak("quick_mend", s => s with { Cost = 2f })),
        ],
        [
            new("lightbringer_flash", "Flash of Dawn", "Learn Flash of Dawn: an instant heal for 18, also on the run.",
                new Learn(new("flash_of_dawn", "Flash of Dawn", Holy, 0f, 10f, 30f, 18f) { IsHeal = true, Cost = 2f, Use = Use.Hurt, Below = 0.8f }, "quick_mend")),
            new("lightbringer_chorus", "Chorus", "Dawn Prayer reaches eight people.",
                new Tweak("dawn_prayer", s => s with { Targets = 8 })),
            new("lightbringer_thread", "Thread of Light", "Guardian Light also heals for 20.",
                new Tweak("guardian_light", s => s with { Amount = 20f })),
        ],
        [
            new("lightbringer_steady", "Steady Light", "Radiant Mend heals for 37.",
                new Tweak("radiant_mend", s => s with { Amount = 37f })),
        ],
        [
            new("lightbringer_twin", "Twin Guardians", "Guardian Light is ready every 15 seconds.",
                new Tweak("guardian_light", s => s with { Cooldown = 15f })),
            new("lightbringer_long", "Long Zenith", "Zenith lasts 12 seconds.",
                new Tweak("zenith", s => s with { Aura = s.Aura! with { Duration = 12f } })),
        ],
    ])
    {
        Resource = Resource.Mana, ComesBack = 0.5f, Defence = "Halo",
        Taste = new(1f, 1f, -23f, 0.43f, 0.82f),
    };
}
