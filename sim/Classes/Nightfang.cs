namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Nightfang
{
    private static readonly AuraDef Wound = new("open_wound", "Open Wound", Physical, 12f) { Harmful = true, TickEvery = 1f, TickAmount = 3f };

    /// <summary>For both spells that open wounds.</summary>
    private static Perk[] Wounds(Func<AuraDef, AuraDef> change) =>
    [
        new Tweak("open_wound", s => s with { Aura = change(s.Aura!) }),
        new Tweak("blood_whirl", s => s with { Aura = change(s.Aura!) }),
    ];

    public static readonly ClassDef Class = new("nightfang", "Nightfang", Role.Melee, 85f, "Two swords, many light cuts, and bleeds on several enemies.",
    [
        new("mist_step", "Mist Step", Shadow, 0f, 15f) { Aim = Aim.Self, Use = Use.Far, Quick = true, Leap = Leap.Behind },
        new("veil", "Veil", Shadow, 0f, 30f) { Aim = Aim.Self, Quick = true, Hides = true, Aura = new("veil", "Veil", Shadow, 6f) { Sharpens = "slice", Edge = 10f } },
        new("blood_whirl", "Blood Whirl", Physical, 0f, 15f, Close, 4f) { Cost = 35f, Aim = Aim.Blast, Radius = 6f, Use = Use.Crowd, Patient = true, Aura = Wound },
        new("open_wound", "Open Wound", Physical, 0f, 0f, Close) { Cost = 25f, Use = Use.Missing, Patient = true, Aura = Wound },
        new("crimson_feast", "Crimson Feast", Shadow, 0f, 60f, 12f, 12f) { Leap = Leap.Front, CasterAura = new("crimson_feast", "Crimson Feast", Shadow, 8f) { Fester = 2f, Drink = 1f } },
        new("slice", "Slice", Physical, 0f, 0f, Close, 8f) { Cost = 12f },
    ],
    [
        [
            new("nightfang_noble", "Noble Blood", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
            new("nightfang_opening", "Blood Price", "Slice returns 20% of its damage as health.",
                new Tweak("slice", s => s with { Leech = 0.2f })),
        ],
        [
            new("nightfang_quick", "Quick Cuts", "Slice costs 11 energy.",
                new Tweak("slice", s => s with { Cost = 11f })),
            new("nightfang_deep", "Deep Cuts", "Bleeds last 15 seconds.",
                Wounds(a => a with { Duration = 15f })),
        ],
        [
            new("nightfang_thin", "Thin Blades", "Open Wound costs 20 energy.",
                new Tweak("open_wound", s => s with { Cost = 20f })),
        ],
        [
            new("nightfang_mist", "Red Mist", "When a bleeding enemy dies, the bleed jumps to the next one.",
                Wounds(a => a with { Infectious = true })),
            new("nightfang_shield", "Blood Shield", "Healing past full becomes a shield.",
                new Habit(Quirk.Overflow)),
            new("nightfang_red_veil", "Red Veil", "Veil also heals her for 12.",
                new Tweak("veil", s => s with { Amount = 12f })),
        ],
        [
            new("nightfang_bite", "Deep Bite", "Crimson Feast bites for 24.",
                new Tweak("crimson_feast", s => s with { Amount = 24f })),
        ],
        [
            new("nightfang_night", "First Night", "Veil is ready every 15 seconds.",
                new Tweak("veil", s => s with { Cooldown = 15f })),
            new("nightfang_endless", "Endless Feast", "Crimson Feast lasts 12 seconds.",
                new Tweak("crimson_feast", s => s with { CasterAura = s.CasterAura! with { Duration = 12f } })),
        ],
    ])
    {
        Pace = 1f, Resource = Resource.Energy, ComesBack = 10f, Defence = "Mist Form", DefenceLasts = 3f, Quirks = Quirk.QuickKick,
        Taste = new(1.11f, 0.99f),
    };
}
