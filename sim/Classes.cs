namespace RaidFight.Sim;

using static School;

/// <summary>What a class pays with. Mana lasts a fight, energy comes back by itself, focus has to be earned, rage comes from hits.</summary>
public enum Resource { None, Mana, Energy, Focus, Rage }

/// <summary>A class: its kit in order of preference, and six rows of talents of which they get one each: a boost, style, a boost, help, a boost, big change.</summary>
public sealed record ClassDef(string Id, string Name, Role Role, float MaxHp, string Text, SpellDef[] Kit, TalentDef[][] Tree)
{
    public const float FullFuel = 100f;

    /// <summary>At least this long between two abilities.</summary>
    public float Pace { get; init; } = 1.5f;
    public Resource Resource { get; init; }
    public float StartsWith { get; init; } = FullFuel;
    public float ComesBack { get; init; }        // a second
    public float HitGives { get; init; }         // for every hit they take
    public bool UpClose { get; init; }           // a healer who stands with the melee
    /// <summary>The second, small resource, if they have one, such as embers. Counted one by one, from 0.</summary>
    public string Charges { get; init; } = "";
    public int MostCharges { get; init; }
    public float ChargeEvery { get; init; }      // seconds until one comes by itself, 0 = never
    /// <summary>Their emergency defence: what it is called and how long it lasts.</summary>
    public string Defence { get; init; } = "Defensive";
    public float DefenceLasts { get; init; } = 6f;
    public Quirk Quirks { get; init; }           // in their blood, without a talent

    public TalentDef Talent(string id)
    {
        foreach (TalentDef[] row in Tree)
        foreach (TalentDef t in row)
            if (t.Id == id) return t;
        throw new ArgumentException($"{Name} has no talent '{id}'.");
    }
}

/// <summary>Every class there is.</summary>
public static class Classes
{
    private const float Bolt = 20f, Arrow = 34f, Close = SpellDef.MeleeRange;

    private static AuraDef Dot(string id, string name, School school, float duration, float every, float amount) =>
        new(id, name, school, duration) { Harmful = true, TickEvery = every, TickAmount = amount };

    private static AuraDef Hot(string id, string name, School school, float duration, float every, float amount) =>
        new(id, name, school, duration) { TickEvery = every, TickAmount = amount };

    // ---- tanks ----------------------------------------------------------------------------

    private static readonly ClassDef Dawnguard = new("dawnguard", "Dawnguard", Role.Tank, 150f, "Every sword hit builds light, and light becomes a shield.",
    [
        new("hold_the_dawn", "Hold the Dawn", Holy, 0f, 90f, 8f)
            { IsHeal = true, Aim = Aim.Group, Targets = 40, Use = Use.RaidHit, Aura = new("hold_the_dawn", "Hold the Dawn", Holy, 6f) { DamageTaken = 0.75f } },
        new("bulwark", "Bulwark", Holy, 0f, 45f) { Aim = Aim.Self, Use = Use.Endangered, Aura = new("bulwark", "Bulwark", Holy, 8f) { DamageTaken = 0.6f } },
        new("shield_of_dawn", "Shield of Dawn", Holy)
            { Aim = Aim.Self, Use = Use.UnderAttack, Spends = 3, Quick = true, Aura = new("shield_of_dawn", "Shield of Dawn", Holy, 4f) { Block = 4f } },
        new("hallowed_ground", "Hallowed Ground", Holy, 0f, 8f) { Aim = Aim.Self, Aura = Hot("hallowed_ground", "Hallowed Ground", Holy, 8f, 1f, 1f) with { Field = 8f } },
        new("thrown_light", "Thrown Light", Holy, 0f, 10f, 28f, 8f) { Aim = Aim.Chain, Targets = 3, Radius = 12f, Rest = 1f, Use = Use.Stray, ProjectileSpeed = Arrow },
        new("sunstrike", "Sunstrike", Holy, 0f, 0f, Close, 8f) { Lights = 1 },
    ],
    [
        [
            new("dawnguard_oath", "Old Oath", "Takes 4% less damage.",
                new Gain { Taken = 0.96f }),
        ],
        [
            new("dawnguard_blade", "Burning Blade", "Sunstrike also hits a second enemy for 3.",
                new Tweak("sunstrike", s => s with { Aim = Aim.Chain, Targets = 2, Radius = 8f, Rest = 0.375f })),
            new("dawnguard_answer", "Radiant Answer", "Every hit that Shield of Dawn blocks deals 1 damage back.",
                new Tweak("shield_of_dawn", s => s with { Aura = s.Aura! with { Thorns = 1f } })),
        ],
        [
            new("dawnguard_edge", "Honed Edge", "Sunstrike hits for 9.",
                new Tweak("sunstrike", s => s with { Amount = 9f })),
        ],
        [
            new("dawnguard_charge", "Charge of Light", "Learn Charge of Light: jumps to an enemy far away.",
                new Learn(new("charge_of_light", "Charge of Light", Holy, 0f, 20f) { Aim = Aim.Self, Use = Use.Far, Leap = Leap.Front }, "shield_of_dawn")),
            new("dawnguard_braced", "Braced", "Bulwark is ready every 30 seconds.",
                new Tweak("bulwark", s => s with { Cooldown = 30f })),
            new("dawnguard_kind", "Kind Light", "Sunstrike also heals the most hurt ally for a quarter of its damage.",
                new Tweak("sunstrike", s => s with { Gift = 0.25f })),
        ],
        [
            new("dawnguard_thick", "Thick Light", "Shield of Dawn blocks 5 of every hit.",
                new Tweak("shield_of_dawn", s => s with { Aura = s.Aura! with { Block = 5f } })),
        ],
        [
            new("dawnguard_long", "Long Dawn", "Hold the Dawn lasts 10 seconds.",
                new Tweak("hold_the_dawn", s => s with { Aura = s.Aura! with { Duration = 10f } })),
            new("dawnguard_warm", "Warm Light", "Hold the Dawn also heals everybody inside for 15.",
                new Tweak("hold_the_dawn", s => s with { Amount = 15f })),
        ],
    ])
    {
        Charges = "Resolve", MostCharges = 5, Defence = "Kneel",
    };

    // ---- healers --------------------------------------------------------------------------

    private static readonly AuraDef Rejuvenation = Hot("rejuvenation", "Rejuvenation", Nature, 12f, 1f, 2f);

    private static readonly ClassDef Wildkeeper = new("wildkeeper", "Wildkeeper", Role.Healer, 100f, "Plants heals early and lets them grow.",
    [
        new("full_bloom", "Full Bloom", Nature, 0f, 90f) { IsHeal = true, Aim = Aim.Self, Use = Use.Wounds, Crowd = 3, Below = 0.6f, Aura = new("full_bloom", "Full Bloom", Nature, 8f) { Growth = 2f } },
        new("lifebloom", "Lifebloom", Nature, 0f, 0f, 30f) { IsHeal = true, Cost = 2f, Use = Use.TankUpkeep, ProjectileSpeed = Bolt, Aura = Hot("lifebloom", "Lifebloom", Nature, 15f, 1f, 4f) with { OnlyOne = true } },
        new("wild_growth", "Wild Growth", Nature, 1.5f, 10f, 30f) { IsHeal = true, Cost = 5f, Aim = Aim.Group, Targets = 6, Use = Use.Wounds, Crowd = 3, Below = 0.8f, Aura = Hot("wild_growth", "Wild Growth", Nature, 6f, 1f, 2f) },
        new("regrowth", "Regrowth", Nature, 2f, 0f, 30f, 16f) { IsHeal = true, Cost = 3f, Use = Use.Hurt, Below = 0.6f, After = "rejuvenation" },
        new("rejuvenation", "Rejuvenation", Nature, 0f, 0f, 30f) { IsHeal = true, Cost = 1f, Use = Use.Scratched, Aura = Rejuvenation },
        new("thorn_dart", "Thorn Dart", Nature, 2f, 0f, 28f, 8f) { ProjectileSpeed = Bolt },
    ],
    [
        [
            new("wildkeeper_green", "Green Hands", "Heals 4% more.",
                new Gain { Healing = 1.04f }),
        ],
        [
            new("wildkeeper_germinate", "Germination", "Rejuvenation can be on one person twice.",
                new Tweak("rejuvenation", s => s with { Aura = s.Aura! with { MaxStacks = 2 } })),
            new("wildkeeper_canopy", "Great Canopy", "Wild Growth reaches nine people.",
                new Tweak("wild_growth", s => s with { Targets = 9 })),
        ],
        [
            new("wildkeeper_sap", "Sweet Sap", "Rejuvenation lasts 15 seconds.",
                new Tweak("rejuvenation", s => s with { Aura = s.Aura! with { Duration = 15f } })),
        ],
        [
            new("wildkeeper_swiftmend", "Swiftmend", "Learn Swiftmend: uses up a Rejuvenation to heal 24 at once.",
                new Learn(new("swiftmend", "Swiftmend", Nature, 0f, 12f, 30f, 24f) { IsHeal = true, Cost = 2f, Use = Use.Hurt, Below = 0.6f, Eats = "rejuvenation" }, "lifebloom")),
            new("wildkeeper_thorns", "Thornbloom", "Lifebloom also lowers the damage they take by 6%.",
                new Tweak("lifebloom", s => s with { Aura = s.Aura! with { DamageTaken = 0.94f } })),
            new("wildkeeper_steps", "Light Steps", "Runs 15% faster.",
                new Gain { Speed = 1.15f }),
        ],
        [
            new("wildkeeper_buds", "Fat Buds", "Regrowth heals for 20.",
                new Tweak("regrowth", s => s with { Amount = 20f })),
        ],
        [
            new("wildkeeper_seeds", "Seeds", "Full Bloom also puts Rejuvenation on the ten most hurt.",
                new Tweak("full_bloom", s => s with { Then = new("seeds", "Seeds", Nature, Range: 40f) { IsHeal = true, Aim = Aim.Group, Targets = 10, Aura = Rejuvenation } })),
            new("wildkeeper_roots", "Deep Roots", "Full Bloom lasts 14 seconds.",
                new Tweak("full_bloom", s => s with { Aura = s.Aura! with { Duration = 14f } })),
        ],
    ])
    {
        Resource = Resource.Mana, ComesBack = 0.5f, Defence = "Bark",
    };

    // ---- melee ----------------------------------------------------------------------------

    private static readonly AuraDef Venom = Dot("venom", "Poison", Nature, 10f, 2f, 1f) with { MaxStacks = 5 };

    private static readonly ClassDef Shadowblade = new("shadowblade", "Shadowblade", Role.Melee, 90f, "Two blades, fast stabs, stacks of poison, then one big finish.",
    [
        new("shadow_dance", "Shadow Dance", Shadow, 0f, 45f) { Aim = Aim.Self, Use = Use.Dry, Below = 50f, Quick = true, Aura = new("shadow_dance", "Shadow Dance", Shadow, 8f) { Refuel = 2f } },
        new("shadow_step", "Shadow Step", Shadow, 0f, 20f) { Aim = Aim.Self, Use = Use.Far, Quick = true, Leap = Leap.Behind },
        new("eviscerate", "Eviscerate", Shadow, 0f, 0f, Close, 6f) { Cost = 30f, PerStack = 4f, Eats = "venom", Use = Use.Ripe, Patient = true },
        new("twin_stab", "Twin Stab", Physical, 0f, 0f, Close, 7f) { Cost = 12f, Aura = Venom },
    ],
    [
        [
            new("shadowblade_keen", "Keen Blades", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
        ],
        [
            new("shadowblade_deep", "Deep Poison", "Poison goes up to 6 stacks.",
                new Tweak("twin_stab", s => s with { Aura = s.Aura! with { MaxStacks = 6 } })),
            new("shadowblade_knives", "Fan of Knives", "Learn Fan of Knives: damage and poison for every enemy nearby.",
                new Learn(new("fan_of_knives", "Fan of Knives", Physical, 0f, 0f, Close, 5f) { Cost = 35f, Aim = Aim.Blast, Radius = 6f, Use = Use.Crowd, Aura = Venom }, "eviscerate")),
        ],
        [
            new("shadowblade_stab", "Sharp Points", "Twin Stab hits for 7.5.",
                new Tweak("twin_stab", s => s with { Amount = 7.5f })),
        ],
        [
            new("shadowblade_smoke", "Smoke Trail", "Shadow Step also halves the damage they take for 3 seconds.",
                new Tweak("shadow_step", s => s with { Aura = new("smoke_trail", "Smoke Trail", Shadow, 3f) { DamageTaken = 0.5f } })),
            new("shadowblade_grim", "Grim Comfort", "Eviscerate heals for half of its damage.",
                new Tweak("eviscerate", s => s with { Leech = 0.5f })),
            new("shadowblade_stalker", "Stalker", "Shadow Step is ready every 10 seconds.",
                new Tweak("shadow_step", s => s with { Cooldown = 10f })),
        ],
        [
            new("shadowblade_cold", "Cold Finish", "Eviscerate hits for 4 more.",
                new Tweak("eviscerate", s => s with { Amount = 10f })),
        ],
        [
            new("shadowblade_marked", "Marked for Death", "After Eviscerate everybody deals 4% more to the target for 5 seconds.",
                new Tweak("eviscerate", s => s with { Aura = new("marked", "Marked for Death", Shadow, 5f) { Harmful = true, DamageTaken = 1.04f } })),
            new("shadowblade_long", "Long Dance", "Shadow Dance lasts 12 seconds.",
                new Tweak("shadow_dance", s => s with { Aura = s.Aura! with { Duration = 12f } })),
        ],
    ])
    {
        Pace = 1f, Resource = Resource.Energy, ComesBack = 10f, Defence = "Vanish", DefenceLasts = 3f, Quirks = Quirk.QuickKick,
    };

    // ---- ranged ---------------------------------------------------------------------------

    private static readonly ClassDef Pyromancer = new("pyromancer", "Pyromancer", Role.Ranged, 100f, "Slow fire spells that build up to an instant blast.",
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
            new("pyromancer_steps", "Hot Steps", "Scorch hits for 8.",
                new Tweak("scorch", s => s with { Amount = 8f })),
            new("pyromancer_breath", "Deep Breath", "Draw Breath gives 45 mana.",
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
    };

    private static readonly AuraDef Sting = Dot("serpent_sting", "Serpent Sting", Nature, 15f, 1f, 1f);

    private static readonly ClassDef Ranger = new("ranger", "Ranger", Role.Ranged, 90f, "Builds focus on the move and spends it standing still.",
    [
        new("rapid_fire", "Rapid Fire", Physical, 3f, 45f, 28f, 5f) { TickEvery = 0.375f, Mobile = true, ProjectileSpeed = Arrow },
        new("serpent_sting", "Serpent Sting", Nature, 0f, 0f, 28f, 3f) { Cost = 10f, Use = Use.Missing, ProjectileSpeed = Arrow, Aura = Sting },
        new("volley", "Volley", Physical, 0f, 6f, 28f, 10f) { Cost = 30f, Aim = Aim.Blast, Radius = 7f, Use = Use.Crowd },
        new("aimed_shot", "Aimed Shot", Physical, 2f, 0f, 28f, 28f) { Cost = 35f, ProjectileSpeed = Arrow },
        new("quick_shot", "Quick Shot", Physical, 0f, 0f, 28f, 11.5f) { Gives = 10f, ProjectileSpeed = Arrow },
    ],
    [
        [
            new("ranger_aim", "Good Eyes", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
        ],
        [
            new("ranger_ricochet", "Ricochet", "Quick Shot bounces to one more enemy for 4.",
                new Tweak("quick_shot", s => s with { Aim = Aim.Chain, Targets = 2, Radius = 10f, Rest = 4f / 11.5f })),
            new("ranger_steady", "Steady Hands", "After 3 seconds of standing still, Aimed Shot costs 25 focus.",
                new Tweak("aimed_shot", s => s with { SteadyCost = 25f })),
        ],
        [
            new("ranger_arrows", "Better Arrows", "Quick Shot hits for 12.",
                new Tweak("quick_shot", s => s with { Amount = 12f })),
        ],
        [
            new("ranger_jump", "Leap Back", "Learn Leap Back: jumps out of danger and heals for 10.",
                new Learn(new("leap_back", "Leap Back", Physical, 0f, 20f, 28f, 10f) { Aim = Aim.Self, IsHeal = true, Use = Use.Danger, Leap = Leap.Away })),
            new("ranger_feet", "Light Feet", "Runs 15% faster.",
                new Gain { Speed = 1.15f }),
            new("ranger_profile", "Keep Low", "Low Profile is ready again in half the time.",
                new Habit(Quirk.QuickDefense)),
        ],
        [
            new("ranger_eye", "Killer's Eye", "Rapid Fire hits 40% harder below 30% health.",
                new Tweak("rapid_fire", s => s with { Finisher = 1.4f })),
        ],
        [
            new("ranger_mark", "Hunter's Mark", "Everybody deals 3% more to an enemy with Serpent Sting.",
                new Tweak("serpent_sting", s => s with { Aura = s.Aura! with { DamageTaken = 1.03f } })),
            new("ranger_quiver", "Full Quiver", "Rapid Fire also fills focus.",
                new Tweak("rapid_fire", s => s with { Gives = 100f })),
        ],
    ])
    {
        Resource = Resource.Focus, StartsWith = 50f, Defence = "Low Profile",
    };

    public static readonly ClassDef[] All = [Dawnguard, Wildkeeper, Shadowblade, Pyromancer, Ranger, .. Drafts.Ready];

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, ClassDef> ById = new(All.Concat(Drafts.All).Select(c => KeyValuePair.Create(c.Id, c)));

    /// <summary>One more class that nobody meets by chance. For trying things out.</summary>
    public static void Add(ClassDef cls) => ById[cls.Id] = cls;

    public static ClassDef Get(string id) =>
        ById.TryGetValue(id, out ClassDef? c) ? c : throw new ArgumentException($"There is no class '{id}'.");
}
