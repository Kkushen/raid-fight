namespace RaidFight.Sim;

using static School;

/// <summary>
/// The newer classes. Those in <see cref="Ready"/> play like any other. The rest have rules but no looks or animations yet: nobody meets
/// them by chance, they can be asked for by id and measured with balance.cmd. Once a class can be seen, move it to <see cref="Ready"/>.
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
            new("nightfang_noble", "Noble Blood", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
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
    };

    // ---- Reaver ---------------------------------------------------------------------------

    // Every hit makes the next one come sooner, up to one a second. Gone after a pause.
    private static readonly AuraDef Frenzy = new("frenzy", "Frenzy", Physical, 5f) { MaxStacks = 10, Haste = 1.04f };

    private static Perk[] Frenzied(Func<AuraDef, AuraDef> change) =>
        new[] { "hack", "wild_cleave", "axe_throw", "pounce", "blood_roar" }.Select(id => (Perk)new Tweak(id, s => s with { CasterAura = change(s.CasterAura!) })).ToArray();

    private static readonly ClassDef Reaver = new("reaver", "Reaver", Role.Melee, 110f, "Two axes that swing faster the longer the fight goes on.",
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
    };

    // ---- Frostweaver ----------------------------------------------------------------------

    private static AuraDef Frozen(float seconds) => new("frozen", "Frozen", Frost, seconds) { Harmful = true, AddsOnly = true, Speed = 0.01f, Stuns = true };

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
            new("frostweaver_blood", "Cold Blood", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
        ],
        [
            new("frostweaver_brisk", "Brisk Cold", "Shatter needs 4 frost and hits for 32.",
                new Tweak("shatter", s => s with { Spends = 4, Amount = 32f })),
            new("frostweaver_splinters", "Splinters", "Shatter hits everybody else for 20.",
                new Tweak("shatter", s => s with { Rest = 20f / 36f })),
        ],
        [
            new("frostweaver_edge", "Cold Edge", "Frost Cut hits for 12.",
                new Tweak("frost_cut", s => s with { Amount = 12f })),
        ],
        [
            new("frostweaver_reach", "Long Reach", "Shatter reaches 12 metres.",
                new Tweak("shatter", s => s with { Range = 12f })),
            new("frostweaver_skin", "Cold Skin", "After Frozen Image she takes 40% less damage for 4 seconds.",
                new Tweak("frozen_image", s => s with { Aura = new("cold_skin", "Cold Skin", Frost, 4f) { DamageTaken = 0.6f } })),
            new("frostweaver_thin", "Thin Ice", "Everybody deals 20% more to frozen adds.",
                new Tweak("ring_of_frost", s => s with { Aura = s.Aura! with { DamageTaken = 1.2f } }),
                new Tweak("deep_winter", s => s with { Aura = s.Aura! with { DamageTaken = 1.2f } })),
        ],
        [
            new("frostweaver_deep", "Deep Frost", "Ring of Frost gives 3 frost.",
                new Tweak("ring_of_frost", s => s with { Lights = 3 })),
        ],
        [
            new("frostweaver_long", "Long Winter", "Deep Winter freezes adds for 8 seconds.",
                new Tweak("deep_winter", s => s with { Aura = s.Aura! with { Duration = 8f } })),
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
            new("sunwing_grace", "Grace", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
        ],
        [
            new("sunwing_landing", "Blessed Landing", "Dive also heals the five most hurt for 6.",
                new Tweak("dive", s => s with { Then = new("blessed_landing", "Blessed Landing", Holy, Range: 30f, Amount: 6f) { IsHeal = true, Aim = Aim.Group, Targets = 5 } })),
            new("sunwing_wide", "Wide Swing", "Bright Swing also hits a second enemy for 4.",
                new Tweak("bright_swing", s => s with { Aim = Aim.Chain, Targets = 2, Radius = 6f, Rest = 4f / 11f })),
        ],
        [
            new("sunwing_mace", "Heavy Mace", "Bright Swing hits for 11.5.",
                new Tweak("bright_swing", s => s with { Amount = 11.5f })),
        ],
        [
            new("sunwing_swift", "Swift Wings", "Dive can start on the run.",
                new Tweak("dive", s => s with { Mobile = true })),
            new("sunwing_feather", "Soft Landing", "After a Dive she takes 40% less damage for 3 seconds.",
                new Tweak("dive", s => s with { CasterAura = new("soft_landing", "Soft Landing", Holy, 3f) { DamageTaken = 0.6f } })),
            new("sunwing_wings", "Wings for All", "Holy Fire also makes everybody run 25% faster for 6 seconds.",
                new Tweak("holy_fire", s => s with { Then = new("wings_for_all", "Wings for All", Holy, Range: 40f) { IsHeal = true, Aim = Aim.Group, Targets = 40, Aura = new("wings_for_all", "Wings for All", Holy, 6f) { Speed = 1.25f } } })),
        ],
        [
            new("sunwing_high", "High Flight", "Dive hits for 38.",
                new Tweak("dive", s => s with { Amount = 38f, Rest = s.Rest * 34f / 38f })),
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
        new[] { "rot", "swarm", "broken_hive" }.Select(id => (Perk)new Tweak(id, s => s with { Aura = change(s.Aura!) })).ToArray();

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
            new("hexweaver_spite", "Old Spite", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
        ],
        [
            new("hexweaver_long", "Slow Death", "Rot and Swarm last 20 seconds.",
                Curses(a => a with { Duration = 20f })),
            new("hexweaver_contagious", "Contagious", "When a cursed enemy dies, the curses jump to the next one.",
                Curses(a => a with { Infectious = true })),
        ],
        [
            new("hexweaver_bolt", "Heavy Hex", "Hex Bolt hits for 15.",
                new Tweak("hex_bolt", s => s with { Amount = 15f })),
        ],
        [
            new("hexweaver_hive", "Broken Hive", "Learn Broken Hive: puts Swarm on every enemy near the target.",
                new Learn(new("broken_hive", "Broken Hive", Nature, 0f, 18f) { Cost = 4f, Aim = Aim.Blast, Radius = 7f, Use = Use.Crowd, Aura = Curse("swarm", "Swarm", 18f) }, "rot")),
            new("hexweaver_needle", "Needle", "Learn Needle: 14 damage at once, also on the run.",
                new Learn(new("needle", "Needle", Shadow, 0f, 10f, 28f, 14f) { Cost = 2f, ProjectileSpeed = 34f }, "siphon")),
            new("hexweaver_doll", "Cursed Doll", "Bone Mask also heals a third of all health.",
                new Habit(Quirk.HealingDefense)),
        ],
        [
            new("hexweaver_hungry", "Hungry Dead", "Siphon heals for all of its damage.",
                new Tweak("siphon", s => s with { Leech = 1f })),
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
        new("last_soul", "Last Soul", Shadow, 0f, 0f, 28f, 20f) { Spends = 1, Last = true, Gift = 0.15f, ProjectileSpeed = 34f },
        new("soul_bolt", "Soul Bolt", Shadow, 0f, 0f, 28f, 9f) { Spends = 1, Gift = 0.15f, ProjectileSpeed = 34f },
        new("gather_souls", "Gather Souls", Shadow, 2f) { Aim = Aim.Self, Use = Use.Empty, Mobile = true, Lights = 4 },
    ],
    [
        [
            new("revenant_grudge", "Old Grudge", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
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
            new("revenant_gift", "Dark Gift", "35% of the damage from his souls heals the most hurt ally.",
                Bolts(s => s with { Gift = 0.35f })),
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
            new("tinker_powder", "Dry Powder", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
        ],
        [
            new("tinker_strong", "Strong Mix", "Toxic Spit lasts 14 seconds.",
                new Tweak("toxic_spit", s => s with { Aura = s.Aura! with { Duration = 14f } })),
            new("tinker_shrapnel", "Shrapnel", "Grenade hits up to four enemies.",
                new Tweak("grenade", s => s with { Targets = 4 })),
        ],
        [
            new("tinker_bang", "Bigger Bang", "Grenade hits for 9.",
                new Tweak("grenade", s => s with { Amount = 9f })),
        ],
        [
            new("tinker_leaky", "Leaky Flask", "When a poisoned enemy dies, the poison jumps to the next one.",
                new Tweak("toxic_spit", s => s with { Aura = s.Aura! with { Infectious = true } })),
            new("tinker_plating", "Scrap Plating", "He takes 40% less damage during Oil Dash.",
                new Tweak("oil_dash", s => s with { Aura = s.Aura! with { DamageTaken = 0.6f } })),
            new("tinker_repair", "Repair Kit", "The Turret also heals everybody within 8 metres for 1 a second.",
                new Tweak("turret", s => s with { Then = new("repair_kit", "Repair Kit", Nature) { Aim = Aim.Self, Aura = new("repair_kit", "Repair Kit", Nature, 15f) { TickEvery = 1f, TickAmount = 1f, Pool = 8f } } })),
        ],
        [
            new("tinker_oiled", "Oiled Barrel", "The Turret deals 3.5 damage a second.",
                new Tweak("turret", s => s with { Aura = s.Aura! with { TickAmount = 3.5f } })),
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

    // ---- Warden ---------------------------------------------------------------------------

    private static readonly SpellDef GuardBlow = new("guard_blow", "Guard Blow", Physical, Range: Close, Amount: 5f);

    private static readonly ClassDef Warden = new("warden", "Warden", Role.Tank, 160f, "Every hit makes her angrier. She catches the big ones and hits back.",
    [
        new("unstoppable", "Unstoppable", Physical, 0f, 90f) { Aim = Aim.Self, Use = Use.Endangered, Quick = true, Aura = new("unstoppable", "Unstoppable", Physical, 8f) { Absorb = 60f, Firm = true } },
        new("counter_guard", "Counter Guard", Physical, 0f, 10f)
            { Cost = 20f, Aim = Aim.Self, Use = Use.UnderAttack, Timed = true, Aura = new("counter_guard", "Counter Guard", Physical, 2f) { DamageTaken = 0.3f, Stores = 40f, EndsWith = GuardBlow } },
        new("shield_quake", "Shield Quake", Physical, 0f, 12f, Close, 8f) { Aim = Aim.Blast, Radius = 6f, Aura = new("stunned", "Stunned", Physical, 1.5f) { Harmful = true, AddsOnly = true, Stuns = true } },
        new("reckless_spin", "Reckless Spin", Physical, 0f, 0f, Close, 10f) { Cost = 30f, Aim = Aim.Blast, Radius = 6f },
        new("carve", "Carve", Physical, 0f, 0f, Close, 7f) { Gives = 5f },
    ],
    [
        [
            new("warden_scars", "Old Scars", "Takes 4% less damage.",
                new Gain { Taken = 0.96f }),
        ],
        [
            new("warden_wide", "Wide Carve", "Carve also hits a second enemy for 3.",
                new Tweak("carve", s => s with { Aim = Aim.Chain, Targets = 2, Radius = 8f, Rest = 0.5f })),
            new("warden_blow", "Heavy Answer", "Counter Guard ends with a blow for 12.",
                new Tweak("counter_guard", s => s with { Aura = s.Aura! with { EndsWith = GuardBlow with { Amount = 12f } } })),
        ],
        [
            new("warden_temper", "Hot Temper", "Every hit she takes gives 7 rage.",
                new Gain { Rage = 2f }),
        ],
        [
            new("warden_leap", "War Leap", "Learn War Leap: jumps to an enemy far away.",
                new Learn(new("war_leap", "War Leap", Physical, 0f, 20f) { Aim = Aim.Self, Use = Use.Far, Quick = true, Leap = Leap.Front }, "counter_guard")),
            new("warden_long", "Steady Shield", "Counter Guard lasts 3 seconds.",
                new Tweak("counter_guard", s => s with { Aura = s.Aura! with { Duration = 3f } })),
            new("warden_follow", "Follow Me", "Shield Quake also makes everybody run 20% faster for 4 seconds.",
                new Tweak("shield_quake", s => s with { Then = new("follow_me", "Follow Me", Physical, Range: 40f) { IsHeal = true, Aim = Aim.Group, Targets = 40, Aura = new("follow_me", "Follow Me", Physical, 4f) { Speed = 1.2f } } })),
        ],
        [
            new("warden_swing", "Whirling Axe", "Reckless Spin hits for 14.",
                new Tweak("reckless_spin", s => s with { Amount = 14f })),
        ],
        [
            new("warden_plate", "Thick Plate", "Unstoppable takes 90 damage.",
                new Tweak("unstoppable", s => s with { Aura = s.Aura! with { Absorb = 90f } })),
            new("warden_cry", "Battle Cry", "Unstoppable also gives everybody else a shield of 12.",
                new Tweak("unstoppable", s => s with { Then = new("battle_cry", "Battle Cry", Physical, Range: 40f) { IsHeal = true, Aim = Aim.Group, Targets = 40, Aura = new("battle_cry", "Battle Cry", Physical, 8f) { Absorb = 12f } } })),
        ],
    ])
    {
        Resource = Resource.Rage, StartsWith = 0f, HitGives = 5f, Defence = "Behind the Shield",
    };

    // ---- Painbearer -----------------------------------------------------------------------

    private static readonly AuraDef Bond = new("bond", "Bond", Holy, 20f) { DamageTaken = 0.85f, Toll = 1f };
    private static readonly AuraDef Circle = new("safe_circle", "Safe Circle", Holy, 8f) { DamageTaken = 0.75f, Toll = 1f };

    private static readonly ClassDef Painbearer = new("painbearer", "Painbearer", Role.Tank, 160f, "A giant who takes the pain of others and shakes it off.",
    [
        new("safe_circle", "Safe Circle", Holy, 0f, 90f, 8f) { IsHeal = true, Aim = Aim.Group, Targets = 40, Use = Use.RaidHit, Aura = Circle },
        new("stone_wall", "Stone Wall", Physical, 0f, 40f) { Aim = Aim.Self, Use = Use.Endangered, Aura = new("stone_wall", "Stone Wall", Physical, 4f) { DamageTaken = 0.4f } },
        new("shake_off", "Shake Off", Holy, 0f, 0f, 28f, 15f) { IsHeal = true, Aim = Aim.Self, Use = Use.Sore, Below = 0.75f, Spends = 5, Quick = true },
        new("bond", "Bond", Holy, 0f, 0f, 30f) { IsHeal = true, Use = Use.Bond, Targets = 2, Quick = true, Aura = Bond },
        new("ground_slam", "Ground Slam", Physical, 0f, 10f, Close, 8f) { Aim = Aim.Blast, Radius = 8f },
        new("fist_blow", "Fist Blow", Physical, 0f, 0f, Close, 7f) { Lights = 1 },
    ],
    [
        [
            new("painbearer_back", "Broad Back", "Takes 4% less damage.",
                new Gain { Taken = 0.96f }),
        ],
        [
            new("painbearer_three", "Wide Shoulders", "Bond can be on three allies.",
                new Tweak("bond", s => s with { Targets = 3 })),
            new("painbearer_strong", "Strong Bond", "Bond takes 25% of the damage instead of 15%.",
                new Tweak("bond", s => s with { Aura = Bond with { DamageTaken = 0.75f } })),
        ],
        [
            new("painbearer_quick", "Used to Pain", "Shake Off needs 4 burden.",
                new Tweak("shake_off", s => s with { Spends = 4 })),
        ],
        [
            new("painbearer_deep", "Second Breath", "Shake Off heals for 25.",
                new Tweak("shake_off", s => s with { Amount = 25f })),
            new("painbearer_rooted", "Rooted", "Stone Wall is ready every 25 seconds, and nothing throws him back while it stands.",
                new Tweak("stone_wall", s => s with { Cooldown = 25f, Aura = s.Aura! with { Firm = true } })),
            new("painbearer_comfort", "Comfort", "Bond also heals the ally for 10.",
                new Tweak("bond", s => s with { Amount = 10f })),
        ],
        [
            new("painbearer_stone", "Living Stone", "Stone Wall lasts 6 seconds.",
                new Tweak("stone_wall", s => s with { Aura = s.Aura! with { Duration = 6f } })),
        ],
        [
            new("painbearer_circle", "Great Circle", "Safe Circle reaches 14 metres.",
                new Tweak("safe_circle", s => s with { Range = 14f })),
            new("painbearer_free", "No Regrets", "Safe Circle costs him no health.",
                new Tweak("safe_circle", s => s with { Aura = Circle with { Toll = 0f } })),
        ],
    ])
    {
        Charges = "Burden", MostCharges = 5, Defence = "Brace",
    };

    // ---- Tidecaller -----------------------------------------------------------------------

    private static readonly ClassDef Tidecaller = new("tidecaller", "Tidecaller", Role.Healer, 110f, "Drums up waves that jump from one hurt friend to the next.",
    [
        new("high_tide", "High Tide", Frost, 0f, 90f, 30f) { IsHeal = true, Cost = 4f, Use = Use.Wounds, Crowd = 3, Below = 0.65f, Aura = new("high_tide", "High Tide", Frost, 8f) { TickEvery = 1f, TickAmount = 4f, Pool = 10f } },
        new("tide_ward", "Tide Ward", Frost, 0f, 12f, 30f) { IsHeal = true, Cost = 2f, Use = Use.TankUpkeep, Stacks = 6, Aura = new("tide_ward", "Tide Ward", Frost, 20f) { MaxStacks = 6, HitHeals = 5f } },
        new("riptide", "Riptide", Frost, 0f, 6f, 30f, 8f) { IsHeal = true, Cost = 2f, Use = Use.Hurt, Below = 0.85f, Aura = new("riptide", "Riptide", Frost, 8f) { TickEvery = 1f, TickAmount = 2f } },
        new("healing_wave", "Healing Wave", Frost, 2f, 0f, 30f, 28f) { IsHeal = true, Cost = 2f, Use = Use.Hurt, Below = 0.55f },
        new("chain_heal", "Chain Heal", Frost, 2f, 0f, 30f, 16f) { IsHeal = true, Cost = 2f, Aim = Aim.Chain, Targets = 4, Radius = 8f, Rest = 13f / 16f, Use = Use.Wounds, Crowd = 1, Below = 0.85f },
        new("splash", "Splash", Frost, 2f, 0f, 28f, 8f) { ProjectileSpeed = 20f },
    ],
    [
        [
            new("tidecaller_song", "Old Songs", "Heals 4% more.",
                new Gain { Healing = 1.04f }),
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
    };

    // ---- Lightbringer ---------------------------------------------------------------------

    private static readonly ClassDef Lightbringer = new("lightbringer", "Lightbringer", Role.Healer, 100f, "Big, slow heals along a whip of light, and one that saves a life.",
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
    };

    // ---- Stormkeeper ----------------------------------------------------------------------

    private static readonly SpellDef Spark = new("spark", "Storm Cut", Storm, Range: 30f, Amount: 13f) { IsHeal = true, Aim = Aim.Group };
    private static readonly SpellDef BladeReturn = new("blade_return", "Blade Return", Storm, Range: 10f, Amount: 8f) { IsHeal = true, Aim = Aim.Group, Targets = 40 };

    private static readonly ClassDef Stormkeeper = new("stormkeeper", "Stormkeeper", Role.Healer, 120f, "Heals with his sword: every cut mends the one who needs it most.",
    [
        new("eye_of_the_storm", "Eye of the Storm", Storm, 4f, 90f, Close, 6f)
            { Aim = Aim.Blast, Radius = 8f, TickEvery = 1f, Use = Use.Wounds, Crowd = 3, Below = 0.65f, Then = new("eye_rain", "Eye of the Storm", Storm, Range: 14f, Amount: 2f) { IsHeal = true, Aim = Aim.Group, Targets = 40 } },
        new("storm_shield", "Storm Shield", Storm, 0f, 12f, 30f) { IsHeal = true, Cost = 2f, Use = Use.Rescue, Quick = true, Aura = new("storm_shield", "Storm Shield", Storm, 6f) { DamageTaken = 0.7f } },
        new("planted_blade", "Planted Blade", Storm, 0f, 24f)
            { IsHeal = true, Cost = 4f, Aim = Aim.Self, Use = Use.Wounds, Crowd = 2, Below = 0.85f, Aura = new("planted_blade", "Planted Blade", Storm, 8f) { TickEvery = 1f, TickAmount = 2f, Pool = 8f, EndsWith = BladeReturn } },
        new("storm_cut", "Storm Cut", Storm, 0f, 0f, Close, 8f) { Cost = 1f, Then = Spark },
    ],
    [
        [
            new("stormkeeper_storm", "Gathering Storm", "Heals and deals 4% more.",
                new Gain { Damage = 1.04f, Healing = 1.04f }),
        ],
        [
            new("stormkeeper_twin", "Forked Spark", "Storm Cut heals the two most hurt for 9 each.",
                new Tweak("storm_cut", s => s with { Then = Spark with { Targets = 2, Amount = 9f } })),
            new("stormkeeper_deep", "Rooted Blade", "Planted Blade stands for 12 seconds.",
                new Tweak("planted_blade", s => s with { Aura = s.Aura! with { Duration = 12f } })),
        ],
        [
            new("stormkeeper_sharp", "Sharp Steel", "Storm Cut hits for 9.",
                new Tweak("storm_cut", s => s with { Amount = 9f })),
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
    };

    /// <summary>These can be seen, and are part of <see cref="Classes.All"/>.</summary>
    public static readonly ClassDef[] Ready = [Nightfang, Lightbringer];

    public static readonly ClassDef[] All =
    [
        Reaver, Frostweaver, Sunwing, Hexweaver, Revenant, Tinker,
        Warden, Painbearer, Tidecaller, Stormkeeper,
    ];
}
