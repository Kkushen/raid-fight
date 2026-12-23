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

    // ---- Hexweaver ------------------------------------------------------------------------

    private static AuraDef Curse(string id, string name, float duration) => new(id, name, Shadow, duration) { Harmful = true, TickEvery = 1f, TickAmount = 2f };

    /// <summary>For everything that leaves one of the two curses.</summary>
    private static Perk[] Curses(Func<AuraDef, AuraDef> change) =>
        new[] { "rot", "swarm" }.Select(id => (Perk)new Tweak(id, s => s with { Aura = change(s.Aura!) })).ToArray();

    private static readonly ClassDef Hexweaver = new("hexweaver", "Hexweaver", Role.Ranged, 95f, "Curses many enemies and lets them wither.",
    [
        new("harvest", "Harvest", Shadow, 0f, 60f) { Aim = Aim.Self, Quick = true, Aura = new("harvest", "Harvest", Shadow, 8f) { Fester = 2f } },
        new("rot", "Rot", Shadow) { Cost = 2f, Use = Use.Missing, Spreads = true, Aura = Curse("rot", "Rot", 14f) },
        new("swarm", "Swarm", Nature) { Cost = 2f, Use = Use.Missing, Spreads = true, Aura = Curse("swarm", "Swarm", 18f) },
        new("siphon", "Siphon", Shadow, 3f, 12f, 28f, 4f) { Cost = 3f, TickEvery = 0.5f, Leech = 0.5f },
        new("hex_bolt", "Hex Bolt", Shadow, 2f, 0f, 28f, 14f) { Cost = 2f, ProjectileSpeed = 20f },
    ],
    [
        [
            new("hexweaver_long", "Slow Death", "Rot and Swarm last 22 seconds.",
                Curses(a => a with { Duration = 22f })),
            new("hexweaver_contagious", "Contagious", "When a cursed enemy dies, the curses jump to the next one.",
                Curses(a => a with { Infectious = true })),
        ],
        [
            new("hexweaver_hive", "Broken Hive", "Learn Broken Hive: puts Swarm on every enemy near the target.",
                new Learn(new("broken_hive", "Broken Hive", Nature, 0f, 18f) { Cost = 4f, Aim = Aim.Blast, Radius = 7f, Use = Use.Crowd, Aura = Curse("swarm", "Swarm", 18f) }, "rot")),
            new("hexweaver_needle", "Needle", "Learn Needle: 14 damage at once, also on the run.",
                new Learn(new("needle", "Needle", Shadow, 0f, 10f, 28f, 14f) { Cost = 2f, ProjectileSpeed = 34f }, "siphon")),
        ],
        [
            new("hexweaver_frailty", "Frailty", "Enemies with Rot deal 4% less damage.",
                new Tweak("rot", s => s with { Aura = s.Aura! with { DamageDone = 0.96f } })),
            new("hexweaver_harvest", "Long Harvest", "Harvest lasts 14 seconds.",
                new Tweak("harvest", s => s with { Aura = s.Aura! with { Duration = 14f } })),
        ],
    ])
    {
        Resource = Resource.Mana, ComesBack = 0.5f, Defence = "Bone Mask",
    };

    // ---- Revenant -------------------------------------------------------------------------

    private static Perk[] Bolts(Func<SpellDef, SpellDef> change) => [new Tweak("soul_bolt", change), new Tweak("last_soul", change)];

    private static readonly ClassDef Revenant = new("revenant", "Revenant", Role.Ranged, 100f, "Fires four souls and calls them back. What he hurts heals the raid.",
    [
        new("shadow_form", "Shadow Form", Shadow, 0f, 60f) { Aim = Aim.Self, Quick = true, Lights = 4, Aura = new("shadow_form", "Shadow Form", Shadow, 8f) { DamageDone = 1.3f } },
        new("soul_mark", "Soul Mark", Shadow, 0f, 30f) { Quick = true, Aura = new("soul_mark", "Soul Mark", Shadow, 8f) { Harmful = true, Grudge = 1.5f } },
        new("last_soul", "Last Soul", Shadow, 0f, 0f, 28f, 20f) { Spends = 1, Last = true, Gift = 0.2f, ProjectileSpeed = 34f },
        new("soul_bolt", "Soul Bolt", Shadow, 0f, 0f, 28f, 9f) { Spends = 1, Gift = 0.2f, ProjectileSpeed = 34f },
        new("gather_souls", "Gather Souls", Shadow, 2f) { Aim = Aim.Self, Use = Use.Empty, Mobile = true, Lights = 4 },
    ],
    [
        [
            new("revenant_quick", "Quick Return", "Gather Souls takes 1.6 seconds.",
                new Tweak("gather_souls", s => s with { CastTime = 1.6f })),
            new("revenant_split", "Split Soul", "Last Soul also hits two more enemies for 10.",
                new Tweak("last_soul", s => s with { Aim = Aim.Chain, Targets = 3, Radius = 10f, Rest = 0.5f })),
        ],
        [
            new("revenant_gift", "Dark Gift", "40% of the damage from his souls heals the most hurt ally.",
                Bolts(s => s with { Gift = 0.4f })),
            new("revenant_restless", "Restless", "Ghost Step is ready again in half the time.",
                new Habit(Quirk.QuickDefense)),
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
    };

    // ---- Tinker ---------------------------------------------------------------------------

    private static readonly ClassDef Tinker = new("tinker", "Tinker", Role.Ranged, 110f, "A goblin and his beast: grenades, poison and a turret.",
    [
        new("furnace_breath", "Furnace Breath", Fire, 4f, 60f, 16f, 12f) { Aim = Aim.Front, TickEvery = 1f },
        new("oil_dash", "Oil Dash", Fire, 0f, 20f) { Aim = Aim.Self, Use = Use.OnTheRun, Quick = true, Aura = new("oil_dash", "Oil Dash", Fire, 3f) { Speed = 1.6f } },
        new("turret", "Turret", Physical, 0f, 15f) { Aim = Aim.Self, Spends = 1, Aura = new("turret", "Turret", Physical, 15f) { TickEvery = 1f, TickAmount = 3f, Field = 24f, Shoots = true } },
        new("toxic_spit", "Toxic Spit", Nature, 0f, 0f, 24f) { Spends = 1, Use = Use.Missing, ProjectileSpeed = 20f, Aura = new("toxic_spit", "Toxic Spit", Nature, 10f) { Harmful = true, TickEvery = 1f, TickAmount = 3f, Cloud = 4f } },
        new("grenade", "Grenade", Fire, 0f, 0f, 24f, 8f) { Aim = Aim.Chain, Targets = 2, Radius = 6f, Rest = 1f, ProjectileSpeed = 16f },
    ],
    [
        [
            new("tinker_strong", "Strong Mix", "Toxic Spit lasts 14 seconds.",
                new Tweak("toxic_spit", s => s with { Aura = s.Aura! with { Duration = 14f } })),
            new("tinker_shrapnel", "Shrapnel", "Grenade hits up to four enemies.",
                new Tweak("grenade", s => s with { Targets = 4 })),
        ],
        [
            new("tinker_leaky", "Leaky Flask", "When a poisoned enemy dies, the poison jumps to the next one.",
                new Tweak("toxic_spit", s => s with { Aura = s.Aura! with { Infectious = true } })),
            new("tinker_plating", "Scrap Plating", "He takes 40% less damage during Oil Dash.",
                new Tweak("oil_dash", s => s with { Aura = s.Aura! with { DamageTaken = 0.6f } })),
        ],
        [
            new("tinker_breath", "Deep Lungs", "Furnace Breath lasts 6 seconds.",
                new Tweak("furnace_breath", s => s with { CastTime = 6f })),
            new("tinker_leftovers", "Leftovers", "Furnace Breath also fills the gadgets.",
                new Tweak("furnace_breath", s => s with { Lights = 1 })),
        ],
    ])
    {
        Charges = "Gadgets", MostCharges = 3, ChargeEvery = 7f, Defence = "Hatch Shut",
    };

    public static readonly ClassDef[] All = [Nightfang, Reaver, Frostweaver, Sunwing, Hexweaver, Revenant, Tinker];
}
