namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Reaver
{
    // Every hit makes the next one come sooner, up to one a second. Gone after a pause.
    private static readonly AuraDef Frenzy = new("frenzy", "Frenzy", Physical, 5f) { MaxStacks = 10, Haste = 1.04f };

    private static Perk[] Frenzied(Func<AuraDef, AuraDef> change) =>
        new[] { "hack", "wild_cleave", "axe_throw", "pounce", "blood_roar" }.Select(id => (Perk)new Tweak(id, s => s with { CasterAura = change(s.CasterAura!) })).ToArray();

    public static readonly ClassDef Class = new("reaver", "Reaver", Role.Melee, 110f, "Two axes that swing faster the longer the fight goes on.",
    [
        new("blood_roar", "Blood Roar", Physical, 0f, 90f)
            { Aim = Aim.Self, Quick = true, Aura = new("blood_roar", "Blood Roar", Physical, 8f) { DamageDone = 1.3f }, CasterAura = Frenzy, Stacks = 10 },
        new("pounce", "Pounce", Physical, 0f, 15f) { Aim = Aim.Self, Use = Use.Far, Quick = true, Leap = Leap.Front, CasterAura = Frenzy },
        new("axe_throw", "Axe Throw", Physical, 0f, 8f, 20f, 8f) { Use = Use.OnTheRun, ProjectileSpeed = 24f, CasterAura = Frenzy },
        new("wild_cleave", "Wild Cleave", Physical, 0f, 6f, Close, 8f) { Aim = Aim.Blast, Radius = 6f, Use = Use.Crowd, CasterAura = Frenzy },
        new("hack", "Hack", Physical, 0f, 0f, Close, 10f) { Leech = 0.1f, CasterAura = Frenzy },
    ],
    [
        [
            new("reaver_arms", "Strong Arms", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
            new("reaver_opening", "Last Cut", "Hack hits 25% harder below 30% target health.",
                new Tweak("hack", s => s with { Finisher = 1.25f })),
        ],
        [
            new("reaver_relentless", "Relentless", "Frenzy lasts 8 seconds without a hit.",
                Frenzied(a => a with { Duration = 8f })),
            new("reaver_savage", "Savage", "Frenzy goes up to 12.",
                Frenzied(a => a with { MaxStacks = 12 })),
        ],
        [
            new("reaver_axes", "Sharp Axes", "Hack hits for 10.5.",
                new Tweak("hack", s => s with { Amount = 10.5f })),
        ],
        [
            new("reaver_hide", "Thick Hide", "He takes 30% less damage during Blood Roar.",
                new Tweak("blood_roar", s => s with { Aura = s.Aura! with { DamageTaken = 0.7f } })),
            new("reaver_hunter", "Long Hunt", "Pounce is ready every 8 seconds.",
                new Tweak("pounce", s => s with { Cooldown = 8f })),
            new("reaver_drinker", "Blood Drinker", "Hack heals him for a quarter of its damage.",
                new Tweak("hack", s => s with { Leech = 0.25f })),
        ],
        [
            new("reaver_howl", "Louder Roar", "Blood Roar gives 40% more damage.",
                new Tweak("blood_roar", s => s with { Aura = s.Aura! with { DamageDone = 1.4f } })),
        ],
        [
            new("reaver_long", "Long Roar", "Blood Roar lasts 12 seconds.",
                new Tweak("blood_roar", s => s with { Aura = s.Aura! with { Duration = 12f } })),
            new("reaver_prey", "Scent of Prey", "When an enemy dies, all his abilities are ready again.",
                new Habit(Quirk.KillRush)),
        ],
    ])
    {
        Defence = "Thick Skin",
        Main = MainStat.Strength, Taste = new(1f, 0.81f),
    };
}
