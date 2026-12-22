namespace RaidFight.Sim;

using static School;

public sealed record ClassDef(string Id, string Name, Role Role, float MaxHp, string Text, SpellDef[] Kit, TalentDef[][] Tree)
{
    public TalentDef Talent(string id)
    {
        foreach (TalentDef[] row in Tree)
        foreach (TalentDef t in row)
            if (t.Id == id) return t;
        throw new ArgumentException($"{Name} has no talent '{id}'.");
    }
}

/// <summary>Every class: its kit in order of preference, and three rows of three talents.</summary>
public static class Classes
{
    private const float Bolt = 20f, Arrow = 34f;

    private static AuraDef Dot(string id, string name, School school, float duration, float every, float amount) =>
        new(id, name, school, duration) { Harmful = true, TickEvery = every, TickAmount = amount };

    private static AuraDef Hot(string id, string name, School school, float duration, float every, float amount) =>
        new(id, name, school, duration) { TickEvery = every, TickAmount = amount };

    private static AuraDef Guard(string id, string name, School school, float duration, float absorb) =>
        new(id, name, school, duration) { Absorb = absorb };

    // ---- tanks ----------------------------------------------------------------------------

    private static readonly ClassDef Warden = new("warden", "Warden", Role.Tank, 1500f, "Shield and stubbornness.",
    [
        new("vigilance", "Vigilance", Holy, 0f, 45f, 22f) { Use = Use.Rescue, Aura = new("vigilance", "Vigilance", Holy, 6f) { DamageTaken = 0.55f } },
        new("shield_block", "Shield Block", Physical, 0f, 13f) { Aim = Aim.Self, Use = Use.UnderAttack, Aura = Guard("shield_block", "Shield Block", Physical, 7f, 170f) },
        new("shield_bash", "Shield Bash", Physical, 0f, 6f, 5f, 74f),
        new("cleave", "Cleave", Physical, 0f, 0f, 5f, 44f) { Aim = Aim.Blast, Radius = 4f },
    ],
    [
        [
            new("warden_slam", "Heavy Shield", "Shield Bash also raises a small shield.",
                new Tweak("shield_bash", s => s with { CasterAura = Guard("heavy_shield", "Heavy Shield", Physical, 6f, 65f) })),
            new("warden_thunder", "Thunderclap", "Learn Thunderclap: hits everything nearby and saps its strength.",
                new Learn(new("thunderclap", "Thunderclap", Storm, 0f, 11f, 5f, 40f)
                    { Aim = Aim.Blast, Radius = 8f, Aura = new("sapped", "Sapped", Storm, 8f) { Harmful = true, DamageDone = 0.88f } }, "shield_bash")),
            new("warden_dash", "Light Plate", "Runs 30% faster.", new Habit(Quirk.Fleet)),
        ],
        [
            new("warden_laststand", "Last Stand", "Once per fight a killing blow does not kill.", new Habit(Quirk.CheatDeath)),
            new("warden_rally", "Rallying Cry", "Learn Rallying Cry: shields the most hurt raiders when many are wounded.",
                new Learn(new("rallying_cry", "Rallying Cry", Holy, 0f, 50f, 40f)
                    { Aim = Aim.Group, Targets = 10, Use = Use.Wounds, Crowd = 3, Aura = Guard("rallying_cry", "Rallying Cry", Holy, 10f, 130f) })),
            new("warden_line", "Hold the Line", "Defensive also covers everybody close by.", new Habit(Quirk.SharedDefense)),
        ],
        [
            new("warden_throw", "Hurled Shield", "Learn Hurled Shield: bounces between three enemies from any range.",
                new Learn(new("hurled_shield", "Hurled Shield", Holy, 0f, 9f, 28f, 62f) { Aim = Aim.Chain, Targets = 3, Radius = 10f, ProjectileSpeed = Arrow }, "shield_bash")),
            new("warden_vigil", "Eternal Vigil", "Defensive is ready in half the time.", new Habit(Quirk.QuickDefense)),
            new("warden_guard", "Bodyguard", "Steps in front of the most hurt raider beside them.", new Habit(Quirk.Bodyguard)),
        ],
    ]);

    private static readonly ClassDef Graveknight = new("graveknight", "Graveknight", Role.Tank, 1580f, "Drinks from what it hits.",
    [
        new("grave_grip", "Grave Grip", Shadow, 0f, 15f, 26f, 20f) { Use = Use.LooseAdd, Pull = true },
        new("bone_armor", "Bone Armor", Shadow, 0f, 17f) { Aim = Aim.Self, Use = Use.UnderAttack, Aura = new("bone_armor", "Bone Armor", Shadow, 8f) { DamageTaken = 0.78f } },
        new("death_strike", "Death Strike", Shadow, 0f, 5f, 5f, 78f) { Leech = 0.9f },
        new("blood_plague", "Blood Plague", Shadow, 0f, 4f, 5f, 18f) { Aim = Aim.Blast, Radius = 6f, Use = Use.Missing, Aura = Dot("blood_plague", "Blood Plague", Shadow, 15f, 3f, 18f) },
        new("reap", "Reap", Physical, 0f, 0f, 5f, 42f),
    ],
    [
        [
            new("graveknight_hunger", "Hunger", "Every hit gives back some health.", new Habit(Quirk.Vampiric)),
            new("graveknight_reach", "Long Arm of Death", "Grave Grip is ready far more often and chills its victim.",
                new Tweak("grave_grip", s => s with { Cooldown = 7f, Aura = new("grave_chill", "Grave Chill", Frost, 6f) { Harmful = true, Speed = 0.5f, DamageDone = 0.7f } })),
            new("graveknight_sweep", "Wide Reaping", "Single hits splash onto a second enemy.", new Habit(Quirk.Sweeping)),
        ],
        [
            new("graveknight_unburied", "Unburied", "Once per fight a killing blow does not kill.", new Habit(Quirk.CheatDeath)),
            new("graveknight_shell", "Shed Bone", "Defensive also heals for 35%.", new Habit(Quirk.HealingDefense)),
            new("graveknight_plague", "Festering Plague", "Blood Plague weakens whatever carries it.",
                new Tweak("blood_plague", s => s with { Aura = s.Aura! with { DamageDone = 0.92f } })),
        ],
        [
            new("graveknight_decay", "Defiled Ground", "Learn Defiled Ground: hits a crowd and heals for it.",
                new Learn(new("defiled_ground", "Defiled Ground", Shadow, 0f, 10f, 5f, 48f) { Aim = Aim.Blast, Radius = 7f, Leech = 0.6f }, "death_strike")),
            new("graveknight_vow", "Vow of Vengeance", "A raider's death enrages the Graveknight.", new Habit(Quirk.Avenger)),
            new("graveknight_cold", "Cold Blood", "Stress never gets to them.", new Habit(Quirk.Unshaken)),
        ],
    ]);

    // ---- melee ----------------------------------------------------------------------------

    private static readonly ClassDef Reaver = new("reaver", "Reaver", Role.Melee, 950f, "Big axe, bigger opinions.",
    [
        new("bloodrage", "Bloodrage", Physical, 0f, 40f) { Aim = Aim.Self, Aura = new("bloodrage", "Bloodrage", Physical, 10f) { Haste = 1.35f } },
        new("whirlwind", "Whirlwind", Physical, 0f, 6f, 5f, 82f) { Aim = Aim.Blast, Radius = 6f, Use = Use.Crowd },
        new("rend", "Rend", Physical, 0f, 5f, 5f, 95f) { Aura = Dot("rend", "Rend", Physical, 6f, 2f, 22f) },
        new("strike", "Strike", Physical, 0f, 0f, 5f, 88f),
    ],
    [
        [
            new("reaver_execute", "Executioner", "Learn Execute: a brutal blow against nearly dead enemies.",
                new Learn(new("execute", "Execute", Physical, 0f, 4f, 5f, 210f) { Use = Use.Execute })),
            new("reaver_wide", "Wide Swings", "Single hits splash onto a second enemy.", new Habit(Quirk.Sweeping)),
            new("reaver_charge", "Hot Feet", "Runs 30% faster.", new Habit(Quirk.Fleet)),
        ],
        [
            new("reaver_leech", "Bloodthirst", "Every hit gives back some health.", new Habit(Quirk.Vampiric)),
            new("reaver_pummel", "Pummel", "Interrupts twice as often, from afar, and watches for casts unasked.", new Habit(Quirk.QuickKick)),
            new("reaver_refuse", "Too Angry to Die", "Once per fight a killing blow does not kill.", new Habit(Quirk.CheatDeath)),
        ],
        [
            new("reaver_storm", "Bladestorm", "Whirlwind becomes a three second storm of steel, worth it on one target too.",
                new Tweak("whirlwind", s => s with { Name = "Bladestorm", CastTime = 3f, TickEvery = 0.5f, Cooldown = 18f, Use = Use.Always, Amount = 66f })),
            new("reaver_wounds", "Deep Wounds", "Rend stacks up to three times.",
                new Tweak("rend", s => s with { Amount = 70f, Aura = s.Aura! with { MaxStacks = 3, Duration = 9f, TickAmount = 17f } })),
            new("reaver_spoils", "Spoils", "An enemy's death readies every cooldown.", new Habit(Quirk.KillRush)),
        ],
    ]);

    private static readonly ClassDef Shadowblade = new("shadowblade", "Shadowblade", Role.Melee, 860f, "Quick, quiet, usually behind you.",
    [
        new("shadow_dance", "Shadow Dance", Shadow, 0f, 32f) { Aim = Aim.Self, Aura = new("shadow_dance", "Shadow Dance", Shadow, 6f) { DamageDone = 1.5f } },
        new("deadly_poison", "Deadly Poison", Nature, 0f, 0f, 5f, 30f) { Use = Use.Missing, Aura = Dot("deadly_poison", "Deadly Poison", Nature, 14f, 2f, 38f) },
        new("eviscerate", "Eviscerate", Physical, 0f, 7f, 5f, 165f),
        new("quick_stab", "Quick Stab", Physical, 0f, 0f, 5f, 72f),
    ],
    [
        [
            new("shadowblade_ambush", "Opening", "Quick Stab sometimes readies Eviscerate.",
                new Tweak("quick_stab", s => s with { Primes = "eviscerate", PrimeChance = 0.2f })),
            new("shadowblade_kick", "Dirty Tricks", "Interrupts twice as often, from afar, and watches for casts unasked.", new Habit(Quirk.QuickKick)),
            new("shadowblade_steps", "Light Steps", "Runs 30% faster.", new Habit(Quirk.Fleet)),
        ],
        [
            new("shadowblade_vanish", "Not Today", "Once per fight a killing blow does not kill.", new Habit(Quirk.CheatDeath)),
            new("shadowblade_feint", "Feint", "Defensive is ready in half the time.", new Habit(Quirk.QuickDefense)),
            new("shadowblade_plague", "Contagion", "Poisons jump to another enemy when their victim dies.", new Habit(Quirk.Epidemic)),
        ],
        [
            new("shadowblade_fan", "Fan of Knives", "Learn Fan of Knives: poisons a whole crowd.",
                new Learn(new("fan_of_knives", "Fan of Knives", Physical, 0f, 4f, 5f, 48f)
                    { Aim = Aim.Blast, Radius = 8f, Use = Use.Crowd, Aura = Dot("fan_poison", "Nicked", Nature, 8f, 2f, 20f) })),
            new("shadowblade_marked", "Marked for Death", "Eviscerate opens the target up to everybody's hits.",
                new Tweak("eviscerate", s => s with { Aura = new("exposed", "Exposed", Physical, 4f) { Harmful = true, DamageTaken = 1.06f } })),
            new("shadowblade_spree", "Killing Spree", "An enemy's death readies every cooldown.", new Habit(Quirk.KillRush)),
        ],
    ]);

    // ---- ranged ---------------------------------------------------------------------------

    private static readonly ClassDef Pyromancer = new("pyromancer", "Pyromancer", Role.Ranged, 760f, "Solves problems with more fire.",
    [
        new("combustion", "Combustion", Fire, 0f, 45f) { Aim = Aim.Self, Aura = new("combustion", "Combustion", Fire, 9f) { DamageDone = 1.35f } },
        new("pyroblast", "Pyroblast", Fire, 2.8f, 12f, 28f, 330f) { ProjectileSpeed = Bolt },
        new("flame_wave", "Flame Wave", Fire, 1.5f, 8f, 28f, 120f) { Aim = Aim.Blast, Radius = 7f, Use = Use.Crowd },
        new("fireball", "Fireball", Fire, 1.8f, 0f, 28f, 145f) { ProjectileSpeed = Bolt },
    ],
    [
        [
            new("pyromancer_streak", "Hot Streak", "Fireball sometimes makes the next Pyroblast instant.",
                new Tweak("fireball", s => s with { Primes = "pyroblast", PrimeChance = 0.16f })),
            new("pyromancer_ignite", "Ignite", "Fireballs set their target alight, stacking.",
                new Tweak("fireball", s => s with { Amount = 125f, Aura = Dot("ignite", "Ignite", Fire, 6f, 1.5f, 6f) with { MaxStacks = 5 } })),
            new("pyromancer_blink", "Blink Step", "Runs 30% faster.", new Habit(Quirk.Fleet)),
        ],
        [
            new("pyromancer_barrier", "Blazing Barrier", "Learn Blazing Barrier: a fiery shield when hurt.",
                new Learn(new("blazing_barrier", "Blazing Barrier", Fire, 0f, 22f) { Aim = Aim.Self, Use = Use.SelfHurt, Aura = Guard("blazing_barrier", "Blazing Barrier", Fire, 12f, 200f) })),
            new("pyromancer_cauterize", "Cauterize", "Once per fight a killing blow does not kill.", new Habit(Quirk.CheatDeath)),
            new("pyromancer_focus", "Eye of the Inferno", "Stress never gets to them.", new Habit(Quirk.Unshaken)),
        ],
        [
            new("pyromancer_meteor", "Meteor", "Learn Meteor: slow, heavy, hits everything around the target.",
                new Learn(new("meteor", "Meteor", Fire, 2.4f, 24f, 28f, 360f) { Aim = Aim.Blast, Radius = 7f, ProjectileSpeed = 14f }, "pyroblast")),
            new("pyromancer_scorchrun", "Scorch", "Learn Scorch: a weak instant to throw while running.",
                new Learn(new("searing_touch", "Searing Touch", Fire, 0f, 4f, 28f, 95f) { ProjectileSpeed = Arrow }, "fireball")),
            new("pyromancer_wildfire", "Wildfire", "Fire left on an enemy jumps on when it dies, and Pyroblast always leaves some.",
                new Habit(Quirk.Epidemic), new Tweak("pyroblast", s => s with { Aura = Dot("wildfire", "Wildfire", Fire, 10f, 2f, 16f) })),
        ],
    ]);

    private static readonly ClassDef Ranger = new("ranger", "Ranger", Role.Ranged, 800f, "Two shots ahead of everybody.",
    [
        new("rapid_fire", "Rapid Fire", Physical, 2.4f, 20f, 28f, 74f) { TickEvery = 0.4f, ProjectileSpeed = Arrow },
        new("serpent_sting", "Serpent Sting", Nature, 0f, 0f, 28f, 25f) { ProjectileSpeed = Arrow, Use = Use.Missing, Aura = Dot("serpent_sting", "Serpent Sting", Nature, 15f, 3f, 34f) },
        new("volley", "Volley", Physical, 0.8f, 7f, 28f, 75f) { Aim = Aim.Blast, Radius = 7f, Use = Use.Crowd, ProjectileSpeed = Arrow },
        new("aimed_shot", "Aimed Shot", Physical, 1.6f, 7f, 28f, 205f) { ProjectileSpeed = Arrow },
        new("quick_shot", "Quick Shot", Physical, 0.5f, 0f, 28f, 78f) { ProjectileSpeed = Arrow },
    ],
    [
        [
            new("ranger_nimble", "Nimble", "Quick Shot is instant, so it can be fired on the run.",
                new Tweak("quick_shot", s => s with { CastTime = 0f, Amount = 72f })),
            new("ranger_steady", "Steady Hands", "Quick Shot sometimes readies Aimed Shot.",
                new Tweak("quick_shot", s => s with { Primes = "aimed_shot", PrimeChance = 0.14f })),
            new("ranger_stride", "Trail Stride", "Runs 30% faster.", new Habit(Quirk.Fleet)),
        ],
        [
            new("ranger_silence", "Silencing Shot", "Interrupts twice as often, and watches for casts unasked.", new Habit(Quirk.QuickKick)),
            new("ranger_mend", "Field Dressing", "Learn Field Dressing: patches themselves up when hurt.",
                new Learn(new("field_dressing", "Field Dressing", Nature, 0f, 24f, Amount: 180f) { IsHeal = true, Aim = Aim.Self, Use = Use.SelfHurt })),
            new("ranger_turtle", "Play Dead", "Defensive is ready in half the time.", new Habit(Quirk.QuickDefense)),
        ],
        [
            new("ranger_ricochet", "Ricochet", "Aimed Shot bounces to two more enemies.",
                new Tweak("aimed_shot", s => s with { Aim = Aim.Chain, Targets = 3, Radius = 9f, Amount = 215f })),
            new("ranger_killshot", "Kill Shot", "Learn Kill Shot against nearly dead enemies.",
                new Learn(new("kill_shot", "Kill Shot", Physical, 0f, 6f, 30f, 240f) { ProjectileSpeed = Arrow, Use = Use.Execute })),
            new("ranger_mark", "Hunter's Mark", "Serpent Sting opens the target up to everybody's hits.",
                new Tweak("serpent_sting", s => s with { Aura = s.Aura! with { DamageTaken = 1.03f } })),
        ],
    ]);

    private static readonly ClassDef Frostweaver = new("frostweaver", "Frostweaver", Role.Ranged, 760f, "Patient, precise and cold.",
    [
        new("frozen_orb", "Frozen Orb", Frost, 1.2f, 18f, 28f, 210f) { ProjectileSpeed = 11f, Aim = Aim.Blast, Radius = 7f },
        new("blizzard", "Blizzard", Frost, 3f, 9f, 28f, 48f) { Aim = Aim.Blast, Radius = 7f, TickEvery = 0.5f, Use = Use.Crowd },
        new("ice_lance", "Ice Lance", Frost, 0f, 5f, 28f, 120f) { ProjectileSpeed = Arrow },
        new("frostbolt", "Frostbolt", Frost, 1.7f, 0f, 28f, 142f) { ProjectileSpeed = Bolt },
    ],
    [
        [
            new("frostweaver_fingers", "Fingers of Frost", "Frostbolt sometimes readies Ice Lance.",
                new Tweak("frostbolt", s => s with { Primes = "ice_lance", PrimeChance = 0.3f })),
            new("frostweaver_split", "Splitting Ice", "Single hits splash onto a second enemy.", new Habit(Quirk.Sweeping)),
            new("frostweaver_glide", "Ice Glide", "Runs 30% faster.", new Habit(Quirk.Fleet)),
        ],
        [
            new("frostweaver_barrier", "Ice Barrier", "Learn Ice Barrier: a shield they keep for when it hurts.",
                new Learn(new("ice_barrier", "Ice Barrier", Frost, 0f, 20f) { Aim = Aim.Self, Use = Use.SelfHurt, Aura = Guard("ice_barrier", "Ice Barrier", Frost, 14f, 190f) })),
            new("frostweaver_block", "Ice Block", "Defensive also heals for 35%.", new Habit(Quirk.HealingDefense)),
            new("frostweaver_counter", "Counterspell", "Interrupts twice as often, and watches for casts unasked.", new Habit(Quirk.QuickKick)),
        ],
        [
            new("frostweaver_veins", "Icy Veins", "Learn Icy Veins: a burst of haste.",
                new Learn(new("icy_veins", "Icy Veins", Frost, 0f, 45f) { Aim = Aim.Self, Aura = new("icy_veins", "Icy Veins", Frost, 12f) { Haste = 1.3f } })),
            new("frostweaver_comet", "Comet", "Frozen Orb becomes one heavy comet on a single target.",
                new Tweak("frozen_orb", s => s with { Name = "Comet", Aim = Aim.One, CastTime = 2f, Amount = 390f, ProjectileSpeed = 16f })),
            new("frostweaver_brittle", "Brittle", "Ice Lance leaves the target brittle, stacking.",
                new Tweak("ice_lance", s => s with { Aura = new("brittle", "Brittle", Frost, 11f) { Harmful = true, DamageTaken = 1.015f, MaxStacks = 3 } })),
        ],
    ]);

    private static readonly ClassDef Hexweaver = new("hexweaver", "Hexweaver", Role.Ranged, 820f, "Let it wither. No rush.",
    [
        new("corruption", "Corruption", Shadow, 0f, 0f, 28f) { Use = Use.Missing, Aura = Dot("corruption", "Corruption", Shadow, 15f, 1.5f, 24f) },
        new("agony", "Agony", Shadow, 0f, 0f, 28f) { Use = Use.Missing, Aura = Dot("agony", "Agony", Shadow, 18f, 2f, 28f) },
        new("drain_life", "Drain Life", Shadow, 3f, 14f, 28f, 52f) { TickEvery = 0.5f, Leech = 0.5f },
        new("shadow_bolt", "Shadow Bolt", Shadow, 2f, 0f, 28f, 112f) { ProjectileSpeed = Bolt },
    ],
    [
        [
            new("hexweaver_seed", "Seed of Ruin", "Learn Seed of Ruin: corrupts a whole crowd at once.",
                new Learn(new("seed_of_ruin", "Seed of Ruin", Shadow, 1.4f, 9f, 28f, 90f)
                    { Aim = Aim.Blast, Radius = 7f, Use = Use.Crowd, ProjectileSpeed = Bolt, Aura = Dot("ruin", "Ruin", Shadow, 9f, 1.5f, 14f) })),
            new("hexweaver_spread", "Contagious Curses", "Curses jump to another enemy when their victim dies.", new Habit(Quirk.Epidemic)),
            new("hexweaver_nightfall", "Nightfall", "Shadow Bolt sometimes readies Drain Life.",
                new Tweak("shadow_bolt", s => s with { Primes = "drain_life", PrimeChance = 0.2f })),
        ],
        [
            new("hexweaver_soulleech", "Soul Leech", "Every hit gives back some health.", new Habit(Quirk.Vampiric)),
            new("hexweaver_pact", "Dark Pact", "Learn Dark Pact: a shield when hurt.",
                new Learn(new("dark_pact", "Dark Pact", Shadow, 0f, 24f) { Aim = Aim.Self, Use = Use.SelfHurt, Aura = Guard("dark_pact", "Dark Pact", Shadow, 12f, 210f) })),
            new("hexweaver_lock", "Spell Lock", "Interrupts twice as often, and watches for casts unasked.", new Habit(Quirk.QuickKick)),
        ],
        [
            new("hexweaver_soulfire", "Soulfire", "Learn Soulfire: a very slow, very large bolt.",
                new Learn(new("soulfire", "Soulfire", Fire, 3.2f, 16f, 28f, 350f) { ProjectileSpeed = 16f }, "drain_life")),
            new("hexweaver_weakness", "Curse of Frailty", "Agony saps the strength of whatever carries it.",
                new Tweak("agony", s => s with { Aura = s.Aura! with { DamageDone = 0.95f } })),
            new("hexweaver_death", "Creeping Death", "Learn Haunt: an instant that can be thrown on the run and slows adds.",
                new Learn(new("haunt", "Haunt", Shadow, 0f, 8f, 28f, 130f) { ProjectileSpeed = 15f, Aura = new("haunted", "Haunted", Shadow, 5f) { Harmful = true, Speed = 0.7f } }, "drain_life")),
        ],
    ]);

    private static readonly ClassDef Stormcaller = new("stormcaller", "Stormcaller", Role.Ranged, 780f, "The weather is on our side today.",
    [
        new("flame_shock", "Flame Shock", Fire, 0f, 0f, 28f, 35f) { Use = Use.Missing, Aura = Dot("flame_shock", "Flame Shock", Fire, 14f, 2f, 22f) },
        new("lava_burst", "Lava Burst", Fire, 1.6f, 8f, 28f, 235f) { ProjectileSpeed = Bolt },
        new("chain_lightning", "Chain Lightning", Storm, 1.6f, 0f, 28f, 108f) { Aim = Aim.Chain, Targets = 4, Radius = 10f, Use = Use.Crowd },
        new("lightning_bolt", "Lightning Bolt", Storm, 1.6f, 0f, 28f, 126f),
    ],
    [
        [
            new("stormcaller_surge", "Lava Surge", "Lightning sometimes makes Lava Burst instant.",
                new Tweak("lightning_bolt", s => s with { Primes = "lava_burst", PrimeChance = 0.22f })),
            new("stormcaller_shear", "Wind Shear", "Interrupts twice as often, and watches for casts unasked.", new Habit(Quirk.QuickKick)),
            new("stormcaller_wolf", "Wind Runner", "Runs 30% faster.", new Habit(Quirk.Fleet)),
        ],
        [
            new("stormcaller_shift", "Stone Skin", "Defensive also heals for 35%.", new Habit(Quirk.HealingDefense)),
            new("stormcaller_surge_heal", "Kindred Tide", "Learn Kindred Tide: a shared heal when many are wounded.",
                new Learn(new("kindred_tide", "Kindred Tide", Nature, 0f, 30f, 40f, 90f) { IsHeal = true, Aim = Aim.Group, Targets = 5, Use = Use.Wounds, Crowd = 3 })),
            new("stormcaller_calm", "Eye of the Storm", "Stress never gets to them.", new Habit(Quirk.Unshaken)),
        ],
        [
            new("stormcaller_overload", "Overload", "Lightning Bolt strikes a second, weaker time.",
                new Tweak("lightning_bolt", s => s with { Then = new("overload", "Overload", Storm, Amount: 22f) })),
            new("stormcaller_quake", "Earthquake", "Learn Earthquake: a long rumble under a crowd.",
                new Learn(new("earthquake", "Earthquake", Nature, 0f, 14f, 28f, 30f)
                    { Aim = Aim.Blast, Radius = 8f, Use = Use.Crowd, Aura = Dot("quake", "Quaking", Nature, 8f, 1f, 24f) with { Speed = 0.7f } })),
            new("stormcaller_ascend", "Ascendance", "Learn Ascendance: a burst of haste.",
                new Learn(new("ascendance", "Ascendance", Storm, 0f, 50f) { Aim = Aim.Self, Aura = new("ascendance", "Ascendance", Storm, 12f) { Haste = 1.3f } })),
        ],
    ]);

    // ---- healers --------------------------------------------------------------------------

    private static readonly ClassDef Lightbringer = new("lightbringer", "Lightbringer", Role.Healer, 820f, "Big, honest heals.",
    [
        new("guardian_light", "Guardian Light", Holy, 0f, 40f, 30f) { IsHeal = true, Use = Use.Rescue, Aura = new("guardian_light", "Guardian Light", Holy, 6f) { DamageTaken = 0.5f } },
        new("quick_mend", "Quick Mend", Holy, 0.9f, 0f, 30f, 165f) { IsHeal = true, Use = Use.Critical },
        new("prayer", "Prayer of Dawn", Holy, 2.2f, 11f, 30f, 135f) { IsHeal = true, Aim = Aim.Group, Targets = 5, Use = Use.Wounds, Crowd = 3 },
        new("greater_heal", "Radiant Mend", Holy, 1.9f, 0f, 30f, 250f) { IsHeal = true, Use = Use.Hurt },
        new("smite", "Smite", Holy, 1.7f, 0f, 28f, 60f) { ProjectileSpeed = Bolt },
    ],
    [
        [
            new("lightbringer_atonement", "Atonement", "Smite also heals the most hurt raider.",
                new Tweak("smite", s => s with { Then = new("atonement", "Atonement", Holy, Amount: 70f) { IsHeal = true, Aim = Aim.Group } })),
            new("lightbringer_shock", "Holy Shock", "Learn Holy Shock: an instant heal, even on the run.",
                new Learn(new("holy_shock", "Holy Shock", Holy, 0f, 9f, 30f, 150f) { IsHeal = true, Use = Use.Hurt }, "quick_mend")),
            new("lightbringer_wings", "Winged Boots", "Runs 30% faster.", new Habit(Quirk.Fleet)),
        ],
        [
            new("lightbringer_grace", "Overflowing Light", "Healing past full becomes a shield.", new Habit(Quirk.Overflow)),
            new("lightbringer_martyr", "Martyr", "Their death heals everybody else.", new Habit(Quirk.Martyr)),
            new("lightbringer_calm", "Serenity", "Stress never gets to them.", new Habit(Quirk.Unshaken)),
        ],
        [
            new("lightbringer_beacon", "Beacon", "Radiant Mend sends a second, smaller heal to whoever needs it most.",
                new Tweak("greater_heal", s => s with { Amount = 235f, Then = new("beacon", "Beacon", Holy, Amount: 65f) { IsHeal = true, Aim = Aim.Group } })),
            new("lightbringer_chorus", "Chorus", "Prayer of Dawn reaches three more raiders and leaves a glow.",
                new Tweak("prayer", s => s with { Targets = 8, Aura = Hot("afterglow", "Afterglow", Holy, 6f, 2f, 14f) })),
            new("lightbringer_twin", "Twin Guardians", "Guardian Light is ready twice as often.",
                new Tweak("guardian_light", s => s with { Cooldown = 20f })),
        ],
    ]);

    private static readonly ClassDef Wildkeeper = new("wildkeeper", "Wildkeeper", Role.Healer, 840f, "Plants seeds before they are needed.",
    [
        new("ironbark", "Ironbark", Nature, 0f, 38f, 30f) { IsHeal = true, Use = Use.Rescue, Aura = new("ironbark", "Ironbark", Nature, 7f) { DamageTaken = 0.55f } },
        new("swiftbloom", "Swiftbloom", Nature, 1.1f, 0f, 30f, 175f) { IsHeal = true, Use = Use.Critical },
        new("lifebloom", "Lifebloom", Nature, 0f, 0f, 30f) { IsHeal = true, Use = Use.TankUpkeep, Aura = Hot("lifebloom", "Lifebloom", Nature, 14f, 1f, 26f) },
        new("wild_growth", "Wild Growth", Nature, 0.8f, 10f, 30f, 25f) { IsHeal = true, Aim = Aim.Group, Targets = 5, Use = Use.Wounds, Crowd = 3, Aura = Hot("wild_growth", "Wild Growth", Nature, 7f, 1f, 17f) },
        new("rejuvenation", "Rejuvenation", Nature, 0f, 0f, 30f, 25f) { IsHeal = true, Use = Use.Scratched, Aura = Hot("rejuvenation", "Rejuvenation", Nature, 12f, 1.5f, 24f) },
        new("regrowth", "Regrowth", Nature, 1.7f, 0f, 30f, 200f) { IsHeal = true, Use = Use.Hurt },
        new("wrath", "Wrath", Nature, 1.6f, 0f, 28f, 58f) { ProjectileSpeed = Bolt },
    ],
    [
        [
            new("wildkeeper_germinate", "Germination", "Rejuvenation stacks twice.",
                new Tweak("rejuvenation", s => s with { Aura = s.Aura! with { MaxStacks = 2, TickAmount = 20f } })),
            new("wildkeeper_swiftmend", "Swiftmend", "Learn Swiftmend: a strong instant heal in an emergency.",
                new Learn(new("swiftmend", "Swiftmend", Nature, 0f, 13f, 30f, 210f) { IsHeal = true, Use = Use.Critical })),
            new("wildkeeper_dash", "Cat's Grace", "Runs 30% faster.", new Habit(Quirk.Fleet)),
        ],
        [
            new("wildkeeper_overgrowth", "Overgrowth", "Healing past full becomes a shield.", new Habit(Quirk.Overflow)),
            new("wildkeeper_grove", "Grove Ward", "Defensive also covers everybody close by.", new Habit(Quirk.SharedDefense)),
            new("wildkeeper_rebirth", "Hibernate", "Once per fight a killing blow does not kill.", new Habit(Quirk.CheatDeath)),
        ],
        [
            new("wildkeeper_canopy", "Great Canopy", "Wild Growth reaches three more raiders.",
                new Tweak("wild_growth", s => s with { Targets = 8 })),
            new("wildkeeper_thorns", "Thornbloom", "Lifebloom also toughens the tank's hide.",
                new Tweak("lifebloom", s => s with { Aura = s.Aura! with { DamageTaken = 0.94f } })),
            new("wildkeeper_moon", "Moonfire", "Learn Moonfire: a dot to throw between heals.",
                new Learn(new("moonfire", "Moonfire", Arcane, 0f, 0f, 28f, 30f) { Use = Use.Missing, Aura = Dot("moonfire", "Moonfire", Arcane, 14f, 2f, 20f) }, "wrath")),
        ],
    ]);

    private static readonly ClassDef Tidecaller = new("tidecaller", "Tidecaller", Role.Healer, 850f, "One wave, many wounds.",
    [
        new("spirit_shell", "Spirit Shell", Frost, 0f, 36f, 30f) { IsHeal = true, Use = Use.Rescue, Aura = Guard("spirit_shell", "Spirit Shell", Frost, 9f, 330f) },
        new("healing_surge", "Healing Surge", Nature, 1f, 0f, 30f, 170f) { IsHeal = true, Use = Use.Critical },
        new("riptide", "Riptide", Frost, 0f, 7f, 30f, 95f) { IsHeal = true, Use = Use.Hurt, Aura = Hot("riptide", "Riptide", Frost, 9f, 1.5f, 15f) },
        new("chain_heal", "Chain Heal", Nature, 1.9f, 0f, 30f, 165f) { IsHeal = true, Aim = Aim.Chain, Targets = 3, Radius = 13f, Use = Use.Wounds, Crowd = 2 },
        new("healing_wave", "Healing Wave", Nature, 1.9f, 0f, 30f, 240f) { IsHeal = true, Use = Use.Hurt },
        new("water_bolt", "Water Bolt", Frost, 1.6f, 0f, 28f, 58f) { ProjectileSpeed = Bolt },
    ],
    [
        [
            new("tidecaller_undertow", "Undertow", "Chain Heal jumps twice more.",
                new Tweak("chain_heal", s => s with { Targets = 5 })),
            new("tidecaller_waves", "Tidal Waves", "Riptide hastens the caster for a moment.",
                new Tweak("riptide", s => s with { CasterAura = new("tidal_waves", "Tidal Waves", Frost, 5f) { Haste = 1.25f } })),
            new("tidecaller_shear", "Current Runner", "Runs 30% faster.", new Habit(Quirk.Fleet)),
        ],
        [
            new("tidecaller_reincarnate", "Reincarnation", "Once per fight a killing blow does not kill.", new Habit(Quirk.CheatDeath)),
            new("tidecaller_deep", "Deep Waters", "Healing past full becomes a shield.", new Habit(Quirk.Overflow)),
            new("tidecaller_still", "Still Waters", "Stress never gets to them.", new Habit(Quirk.Unshaken)),
        ],
        [
            new("tidecaller_flood", "High Tide", "Learn High Tide: a long channel that washes over the whole group.",
                new Learn(new("high_tide", "High Tide", Frost, 3f, 40f, 40f, 42f) { IsHeal = true, Aim = Aim.Group, Targets = 10, TickEvery = 0.75f, Use = Use.Wounds, Crowd = 4 })),
            new("tidecaller_shell", "Coral Shell", "Healing Wave leaves a small shield.",
                new Tweak("healing_wave", s => s with { Aura = Guard("coral_shell", "Coral Shell", Frost, 8f, 40f) })),
            new("tidecaller_brine", "Brine Shock", "Water Bolt saps whatever it hits.",
                new Tweak("water_bolt", s => s with { Aura = new("brine", "Brine", Frost, 8f) { Harmful = true, DamageDone = 0.94f } })),
        ],
    ]);

    public static readonly ClassDef[] All =
        [Warden, Graveknight, Reaver, Shadowblade, Pyromancer, Ranger, Frostweaver, Hexweaver, Stormcaller, Lightbringer, Wildkeeper, Tidecaller];

    private static readonly Dictionary<string, ClassDef> ById = All.ToDictionary(c => c.Id);

    public static ClassDef Get(string id) =>
        ById.TryGetValue(id, out ClassDef? c) ? c : throw new ArgumentException($"There is no class '{id}'.");
}
