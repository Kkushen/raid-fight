namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Revenant
{
    private static Perk[] Bolts(Func<SpellDef, SpellDef> change) => [new Tweak("soul_bolt", change), new Tweak("last_soul", change)];

    public static readonly ClassDef Class = new("revenant", "Revenant", Role.Ranged, 100f, "Fires four souls and calls them back. What he hurts heals the raid.",
    [
        new("shadow_form", "Shadow Form", Shadow, 0f, 60f) { Aim = Aim.Self, Quick = true, Lights = 4, Aura = new("shadow_form", "Shadow Form", Shadow, 8f) { DamageDone = 1.3f } },
        new("soul_mark", "Soul Mark", Shadow, 0f, 30f) { Quick = true, Aura = new("soul_mark", "Soul Mark", Shadow, 8f) { Harmful = true, Grudge = 1.5f } },
        new("last_soul", "Last Soul", Shadow, 0f, 0f, 28f, 20f) { Spends = 1, Last = true, Gift = 0.1f, ProjectileSpeed = 34f },
        new("soul_bolt", "Soul Bolt", Shadow, 0f, 0f, 28f, 9f) { Spends = 1, Gift = 0.1f, ProjectileSpeed = 34f },
        new("gather_souls", "Gather Souls", Shadow, 2f) { Aim = Aim.Self, Use = Use.Empty, Mobile = true, Lights = 4 },
    ],
    [
        [
            new("revenant_grudge", "Old Grudge", "Deals 2% more damage. Critical hits deal 200% damage instead of 180%.",
                new Gain { Damage = 1.02f, CritDamage = 2f }),
            new("revenant_opening", "Soul Tithe", "Soul Bolt returns 15% of its damage as health.",
                new Tweak("soul_bolt", s => s with { Leech = 0.15f })),
        ],
        [
            new("revenant_quick", "Quick Return", "Gather Souls takes 1.6 seconds.",
                new Tweak("gather_souls", s => s with { CastTime = 1.6f })),
            new("revenant_split", "Split Soul", "Last Soul also hits two more enemies for 10.",
                new Tweak("last_soul", s => s with { Aim = Aim.Chain, Targets = 3, Radius = 10f, Rest = 0.5f })),
        ],
        [
            new("revenant_dark", "Darker Souls", "Soul Bolt hits for 9.5.",
                new Tweak("soul_bolt", s => s with { Amount = 9.5f })),
        ],
        [
            new("revenant_gift", "Dark Gift", "25% of the damage from his souls heals the most hurt ally.",
                Bolts(s => s with { Gift = 0.25f })),
            new("revenant_restless", "Restless", "Ghost Step is ready again in half the time.",
                new Habit(Quirk.QuickDefense)),
            new("revenant_undying", "Undying", "Once per fight he survives a killing blow.",
                new Habit(Quirk.CheatDeath)),
        ],
        [
            new("revenant_heavy", "Heavy Soul", "Last Soul hits for 23.",
                new Tweak("last_soul", s => s with { Amount = 23f, Rest = s.Rest * 20f / 23f })),
        ],
        [
            new("revenant_long", "Long Shadow", "Shadow Form lasts 12 seconds.",
                new Tweak("shadow_form", s => s with { Aura = s.Aura! with { Duration = 12f } })),
            new("revenant_grave", "Open Grave", "Everybody deals 5% more to an enemy with Soul Mark.",
                new Tweak("soul_mark", s => s with { Aura = s.Aura! with { DamageTaken = 1.05f } })),
        ],
    ])
    {
        Pace = 1f, Charges = "Souls", MostCharges = 4, Defence = "Ghost Step", DefenceLasts = 3f,
        Main = MainStat.Agility, Taste = new(0.98f, 0.8f),
    };
}
