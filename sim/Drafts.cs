namespace RaidFight.Sim;

using static School;

/// <summary>
/// Classes whose rules are done but who have no looks or animations yet. Nobody meets them by chance: they can be asked for by id,
/// and measured with balance.cmd. Once a class can be seen, move it from <see cref="All"/> to <see cref="Classes.All"/>.
/// </summary>
public static class Drafts
{
    private const float Close = SpellDef.MeleeRange;

    // ---- Nightfang ------------------------------------------------------------------------

    private static readonly AuraDef Wound = new("open_wound", "Open Wound", Physical, 12f) { Harmful = true, TickEvery = 1f, TickAmount = 3f };

    /// <summary>For both spells that open wounds.</summary>
    private static Perk[] Wounds(Func<AuraDef, AuraDef> change) =>
    [
        new Tweak("open_wound", s => s with { Aura = change(s.Aura!) }),
        new Tweak("blood_whirl", s => s with { Aura = change(s.Aura!) }),
    ];

    private static readonly ClassDef Nightfang = new("nightfang", "Nightfang", Role.Melee, 85f, "Two swords, many light cuts, and bleeds on several enemies.",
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
            new("nightfang_quick", "Quick Cuts", "Slice costs 11 energy.",
                new Tweak("slice", s => s with { Cost = 11f })),
            new("nightfang_deep", "Deep Cuts", "Bleeds last 15 seconds.",
                Wounds(a => a with { Duration = 15f })),
        ],
        [
            new("nightfang_mist", "Red Mist", "When a bleeding enemy dies, the bleed jumps to the next one.",
                Wounds(a => a with { Infectious = true })),
            new("nightfang_shield", "Blood Shield", "Healing past full becomes a shield.",
                new Habit(Quirk.Overflow)),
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
    };

    // ---- Reaver ---------------------------------------------------------------------------

    // Every hit makes the next one come sooner, up to one a second. Gone after a pause.
    private static readonly AuraDef Frenzy = new("frenzy", "Frenzy", Physical, 5f) { MaxStacks = 10, Haste = 1.04f };

    private static Perk[] Frenzied(Func<AuraDef, AuraDef> change) =>
        new[] { "hack", "wild_cleave", "axe_throw", "pounce", "blood_roar" }.Select(id => (Perk)new Tweak(id, s => s with { CasterAura = change(s.CasterAura!) })).ToArray();

    private static readonly ClassDef Reaver = new("reaver", "Reaver", Role.Melee, 110f, "Two axes that swing faster the longer the fight goes on.",
    [
        new("blood_roar", "Blood Roar", Physical, 0f, 90f)
            { Aim = Aim.Self, Quick = true, Aura = new("blood_roar", "Blood Roar", Physical, 8f) { DamageDone = 1.3f }, CasterAura = Frenzy, CasterStacks = 10 },
        new("pounce", "Pounce", Physical, 0f, 15f) { Aim = Aim.Self, Use = Use.Far, Quick = true, Leap = Leap.Front, CasterAura = Frenzy },
        new("axe_throw", "Axe Throw", Physical, 0f, 8f, 20f, 8f) { Use = Use.OnTheRun, ProjectileSpeed = 24f, CasterAura = Frenzy },
        new("wild_cleave", "Wild Cleave", Physical, 0f, 6f, Close, 8f) { Aim = Aim.Blast, Radius = 6f, Use = Use.Crowd, CasterAura = Frenzy },
        new("hack", "Hack", Physical, 0f, 0f, Close, 10f) { Leech = 0.1f, CasterAura = Frenzy },
    ],
    [
        [
            new("reaver_relentless", "Relentless", "Frenzy lasts 8 seconds without a hit.",
                Frenzied(a => a with { Duration = 8f })),
            new("reaver_savage", "Savage", "Frenzy goes up to 12.",
                Frenzied(a => a with { MaxStacks = 12 })),
        ],
        [
            new("reaver_hide", "Thick Hide", "He takes 30% less damage during Blood Roar.",
                new Tweak("blood_roar", s => s with { Aura = s.Aura! with { DamageTaken = 0.7f } })),
            new("reaver_hunter", "Long Hunt", "Pounce is ready every 8 seconds.",
                new Tweak("pounce", s => s with { Cooldown = 8f })),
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
    };

    // ---- Frostweaver ----------------------------------------------------------------------

    private static AuraDef Frozen(float seconds) => new("frozen", "Frozen", Frost, seconds) { Harmful = true, AddsOnly = true, Speed = 0.01f };

    private static readonly ClassDef Frostweaver = new("frostweaver", "Frostweaver", Role.Melee, 100f, "Slow, heavy blows of ice. Collects frost, then shatters it.",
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
            new("frostweaver_brisk", "Brisk Cold", "Shatter needs 4 frost and hits for 30.",
                new Tweak("shatter", s => s with { Spends = 4, Amount = 30f })),
            new("frostweaver_splinters", "Splinters", "Shatter hits everybody else for 20.",
                new Tweak("shatter", s => s with { Rest = 20f / 36f })),
        ],
        [
            new("frostweaver_reach", "Long Reach", "Shatter reaches 12 metres.",
                new Tweak("shatter", s => s with { Range = 12f })),
            new("frostweaver_skin", "Cold Skin", "After Frozen Image she takes 40% less damage for 4 seconds.",
                new Tweak("frozen_image", s => s with { Aura = new("cold_skin", "Cold Skin", Frost, 4f) { DamageTaken = 0.6f } })),
        ],
        [
            new("frostweaver_long", "Long Winter", "Deep Winter freezes adds for 8 seconds.",
                new Tweak("deep_winter", s => s with { Aura = Frozen(8f) })),
            new("frostweaver_brittle", "Brittle", "Everybody deals 5% more to enemies hit by Deep Winter for 10 seconds.",
                new Tweak("deep_winter", s => s with { Then = new("brittle", "Brittle", Frost, Range: 12f) { Aim = Aim.Blast, Radius = 12f, Aura = new("brittle", "Brittle", Frost, 10f) { Harmful = true, DamageTaken = 1.05f } } })),
        ],
    ])
    {
        Charges = "Frost", MostCharges = 5, Defence = "Ice Shell",
    };

    // ---- Sunwing --------------------------------------------------------------------------

    private static readonly ClassDef Sunwing = new("sunwing", "Sunwing", Role.Melee, 100f, "Holy blows that gather light, then a dive from the air.",
    [
        new("holy_fire", "Holy Fire", Fire, 0f, 60f) { Aim = Aim.Self, Quick = true, Aura = new("holy_fire", "Holy Fire", Fire, 8f) { DamageDone = 1.3f } },
        new("glide", "Glide", Holy, 0f, 20f) { Aim = Aim.Self, Use = Use.Far, Quick = true, Leap = Leap.Front },
        new("dive", "Dive", Holy, 1f, 0f, 15f, 34f) { Aim = Aim.Chain, Targets = 6, Radius = 5f, Rest = 15f / 34f, Spends = 5, Aloft = true, Leap = Leap.Front },
        new("flare", "Flare", Holy, 0f, 8f, Close, 8f) { Aim = Aim.Blast, Radius = 6f, Use = Use.Crowd, Lights = 1 },
        new("bright_swing", "Bright Swing", Holy, 0f, 0f, Close, 11f) { Lights = 1 },
    ],
    [
        [
            new("sunwing_landing", "Blessed Landing", "Dive also heals the five most hurt for 6.",
                new Tweak("dive", s => s with { Then = new("blessed_landing", "Blessed Landing", Holy, Range: 30f, Amount: 6f) { IsHeal = true, Aim = Aim.Group, Targets = 5 } })),
            new("sunwing_wide", "Wide Swing", "Bright Swing also hits a second enemy for 4.",
                new Tweak("bright_swing", s => s with { Aim = Aim.Chain, Targets = 2, Radius = 6f, Rest = 4f / 11f })),
        ],
        [
            new("sunwing_swift", "Swift Wings", "Dive can start on the run.",
                new Tweak("dive", s => s with { Mobile = true })),
            new("sunwing_feather", "Soft Landing", "After a Dive she takes 40% less damage for 3 seconds.",
                new Tweak("dive", s => s with { CasterAura = new("soft_landing", "Soft Landing", Holy, 3f) { DamageTaken = 0.6f } })),
        ],
        [
            new("sunwing_long", "Long Fire", "Holy Fire lasts 12 seconds.",
                new Tweak("holy_fire", s => s with { Aura = s.Aura! with { Duration = 12f } })),
            new("sunwing_dawn", "First Light", "Holy Fire also fills her light.",
                new Tweak("holy_fire", s => s with { Lights = 5 })),
        ],
    ])
    {
        Charges = "Light", MostCharges = 5, Defence = "Hover",
    };

    public static readonly ClassDef[] All = [Nightfang, Reaver, Frostweaver, Sunwing];
}
