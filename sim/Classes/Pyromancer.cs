namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Pyromancer
{
    public static readonly ClassDef Class = new("pyromancer", "Pyromancer", Role.Ranged, 100f, "Slow fire spells that build up to an instant blast.",
    [
        new("combustion", "Combustion", Fire, 0f, 60f) { Aim = Aim.Self, Quick = true, Aura = new("combustion", "Combustion", Fire, 10f) { DamageDone = 1.5f, Price = 2f } },
        new("draw_breath", "Draw Breath", Fire, 3f, 30f) { Aim = Aim.Self, Use = Use.Dry, Below = 15f, Gives = 30f },
        new("flame_wave", "Flame Wave", Fire, 2f, 8f, 28f, 14f) { Cost = 4f, Aim = Aim.Blast, Radius = 7f, Use = Use.Crowd },
        new("pyroblast", "Pyroblast", Fire, 0f, 0f, 28f, 30f) { Cost = 4f, Spends = 3, ProjectileSpeed = Bolt },
        new("fireball", "Fireball", Fire, 2f, 0f, 28f, 14f) { Cost = 2f, Lights = 1, ProjectileSpeed = Bolt },
        new("scorch", "Scorch", Fire, 0f, 0f, 28f, 4f) { Cost = 1f, Use = Use.OnTheRun, ProjectileSpeed = Arrow },
    ],
    [
        [
            new("pyromancer_heat", "Inner Heat", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
            new("pyromancer_opening", "Banked Flame", "After standing still for 3 seconds, Fireball costs 1 mana instead of 2.",
                new Tweak("fireball", s => s with { SteadyCost = 1f })),
        ],
        [
            new("pyromancer_fourth", "Fourth Ember", "Pyroblast needs 4 embers and hits for 44.",
                new Tweak("pyroblast", s => s with { Spends = 4, Amount = 44f })),
            new("pyromancer_ignite", "Ignite", "Fireball also burns for 1 a second, 4 seconds long.",
                new Tweak("fireball", s => s with { Aura = Dot("ignite", "Ignite", Fire, 4f, 1f, 1f) })),
        ],
        [
            new("pyromancer_hands", "Hot Hands", "Fireball hits for 15.",
                new Tweak("fireball", s => s with { Amount = 15f })),
        ],
        [
            new("pyromancer_steps", "Hot Steps", "While moving, Scorch hits for 8 and builds an ember.",
                new Tweak("scorch", s => s with { Amount = 8f, Lights = 1 })),
            new("pyromancer_breath", "Deep Breath", "For long fights. Draw Breath restores 45 mana instead of 30.",
                new Tweak("draw_breath", s => s with { Gives = 45f })),
            new("pyromancer_torn", "Torn Space", "Learn Torn Space: steps through a portal out of danger.",
                new Learn(new("torn_space", "Torn Space", Fire, 0f, 25f) { Aim = Aim.Self, IsHeal = true, Use = Use.Danger, Quick = true, Leap = Leap.Away })),
        ],
        [
            new("pyromancer_fuel", "More Fuel", "Combustion also gives 3 embers.",
                new Tweak("combustion", s => s with { Lights = 3 })),
        ],
        [
            new("pyromancer_meteor", "Meteor", "Pyroblast hits everybody else within 7 metres for 20.",
                new Tweak("pyroblast", s => s with { Aim = Aim.Chain, Targets = 6, Radius = 7f, Rest = 20f / s.Amount })),
            new("pyromancer_long", "Long Burn", "Combustion lasts 14 seconds.",
                new Tweak("combustion", s => s with { Aura = s.Aura! with { Duration = 14f } })),
        ],
    ])
    {
        Resource = Resource.Mana, ComesBack = 0.5f, Charges = "Embers", MostCharges = 3, Defence = "Heat Shield",
        Taste = new(1.21f, 0.99f, 26f, 0f, 0.8f),
    };
}
