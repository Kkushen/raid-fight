namespace RaidFight.Sim;

using static School;

/// <summary>Every boss, as data. What the pieces do is in Encounter.cs.</summary>
public static class Encounters
{
    /// <summary>The steady ache that keeps healers honest: a small instant hit on everybody.</summary>
    private static BossAbility Pulse(string id, string name, School school, float damage, float first, float every) =>
        new(new(id, name, school), first, every) { OnFinish = [new HitRaid(name, school, damage) { Steady = true }] };

    // ---- Brannoch: three lessons, one at a time -----------------------------------------------

    /// <summary>
    /// The first boss anybody meets, for five. Every mechanic winds up slowly, has the floor to itself and one call that
    /// answers it, and each part of the fight adds one. A mistake hurts, it does not end the evening.
    /// </summary>
    public static readonly EncounterDef Brannoch = new("brannoch", "Brannoch, Gatebreaker", "The valley gate", "stone",
        new("brannoch", "Brannoch, Gatebreaker", "brute", 2625f)
        {
            Speed = 2.4f, Reach = 3.8f, MeleeDamage = 10.5f, SwingEvery = 2.6f,
            Abilities =
            [
                Boulder(9f, 17f) with { UntilPhase = 0 },
                Boulder(20f, 34f) with { FromPhase = 1, UntilPhase = 1 },
                new(new("war_chant", "War Chant", Physical, 5f) { Interruptible = true, Danger = Danger.RaidHit }, 9f, 34f)
                {
                    FromPhase = 1, UntilPhase = 1, Holds = 9f, OnFinish = [new HitRaid("War Chant", Physical, 30f)],
                },
                new(new("great_roar", "Great Roar", Physical, 4f) { Danger = Danger.RaidHit }, 9f, 48f)
                {
                    FromPhase = 2, Holds = 9f, OnFinish = [new HitRaid("Great Roar", Physical, 34f)],
                },
                Boulder(23f, 48f) with { FromPhase = 2 },
                new(new("war_chant", "War Chant", Physical, 5f) { Interruptible = true, Danger = Danger.RaidHit }, 39f, 48f)
                {
                    FromPhase = 2, Holds = 9f, OnFinish = [new HitRaid("War Chant", Physical, 30f)],
                },
            ],
        })
    {
        Intro = "Slow and strong. He hits what stands in front of him.",
        Story = "Brannoch broke the valley gate in one night and killed the six guards who held it. He has stayed in the ruins since, and the road is closed. The valley pays for his head.",
        Briefing =
        [
            "Boulder Toss: a rock lands on somebody. Call Dodge while it is coming.",
            "From 72%, War Chant: he sings himself strong. Call Kick, then interrupt him.",
            "From 40%, Great Roar: it hits everybody. Call Brace.",
        ],
        Phases = [new(0.72f, "Brannoch starts to chant!"), new(0.4f, "Brannoch takes a deep breath!")],
        EnrageAt = 165f,
        Hardnesses = [1f, 2.85f, 3.6f],
        Harder = b => b.Change("boulder", "Heroic, Boulder Toss: he throws two at once.", a => a.Its<Zone>(z => z with { Count = 2 })),
        IsLesson = true,
        Tuning = [new(1.9f, 2.65f, 0.95f, 2.6f), new(4.4f, 2.85f, 1.2f, 3f), new(9.5f, 2.6f, 1.2f, 3.4f), new(18f, 2.6f, 1.2f, 3.6f)],
    };

    private static BossAbility Boulder(float first, float every) => new(new("boulder", "Boulder Toss", Physical, 1.6f), first, every)
    {
        Holds = 9f,
        OnFinish = [new Zone("boulder", "Boulder Toss", Physical, HazardShape.Circle, 4.4f) { Delay = 3.2f, Damage = 31f }],
    };

    // ---- Morvane: dodge the fire, kick the scorch, kill the cinderlings -----------------------

    private static readonly EnemyDef Cinderling = new("cinderling", "Cinderling", "cinderling", 106f)
    {
        Speed = 3.4f, MeleeDamage = 6f, Scale = 0.45f,
    };

    public static readonly EncounterDef Morvane = new("morvane", "Torrick, Gate Warden", "The cinder gate", "ember",
        new("morvane", "Torrick, Gate Warden", "golem", 2510f)
        {
            Speed = 3f, Reach = 4.2f, MeleeDamage = 13.5f, SwingEvery = 1.9f,
            Abilities =
            [
                new(new("scorch", "Soul Scorch", Fire, 3.2f) { Interruptible = true, Danger = Danger.RaidHit }, 21f, 22f)
                {
                    OnFinish = [new HitRaid("Soul Scorch", Fire, 41f)],
                },
                new(new("slam", "Cinder Slam", Fire, 2.4f), 8f, 13f)
                {
                    Target = TargetRule.CurrentTank,
                    OnStart = [new Zone("slam", "Cinder Slam", Fire, HazardShape.Cone, 14f) { Place = Place.Aimed, Target = TargetRule.CurrentTank, HalfAngle = 0.62f, WithCast = true, Damage = 52f }],
                },
                new(new("embers", "Falling Embers", Fire, 1.2f), 14f, 15f)
                {
                    UntilPhase = 2,
                    OnFinish = [Embers(new(3, 5, 9, 16))],
                },
                new(new("embers", "Falling Embers", Fire, 1.2f), 4f, 15f)
                {
                    FromPhase = 3,
                    OnFinish = [Embers(new(4, 7, 12, 20))],
                },
                Pulse("heat_wave", "Heat Wave", Fire, 13.5f, 4f, 6f),
            ],
        })
    {
        Intro = "He burns from the inside, and he still guards the gate.",
        Story = "Masons built Torrick to guard the cinder gate, and a fire got into him. He burned the garrison in their beds. The fire is still going, and pieces of it crawl out of him.",
        Briefing =
        [
            "Soul Scorch burns everybody. Kick it.",
            "Cinder Slam hits everything in front of the tank. Stand to the side.",
            "Falling Embers land on people and keep burning. Walk out. Whoever is hit smoulders until dispelled.",
            "Cinderlings crawl out twice and go for the soft ones. Switch to them.",
            "When a whole wave of Cinderlings is dead, his fire goes out for eight seconds and he takes double damage. Keep the big spells for it.",
        ],
        Phases =
        [
            new(0.68f, "Cinderlings crawl from the cracks!") { OnEnter = [new Summon(Cinderling, new(2, 3, 5, 8)) { LeavesOpen = "The fire in him goes out!" }] },
            new(0.4f, "Cinderlings crawl from the cracks!") { OnEnter = [new Summon(Cinderling, new(2, 3, 5, 8)) { LeavesOpen = "The fire in him goes out!" }] },
            new(0.25f, "Torrick burns brighter!") { Pace = 0.75f },
        ],
        EnrageAt = 210f,
        Hardnesses = [1f, 3.3f, 4.3f],
        Tuning = [new(2.1f, 1.81f, 0.81f, 0.97f), new(10.58f, 3.69f, 2.61f, 1.71f), new(8.9f, 2.2f, 2.1f, 1.35f), new(14.19f, 1.88f, 1.84f, 1.18f)],
    };

    private static readonly AuraDef Smoulder = new("smoulder", "Smouldering", Fire, 16f) { Harmful = true, Cleansable = true, MaxStacks = 3, TickEvery = 2f, TickAmount = 1.6f };

    private static Zone Embers(BySize count) => new("embers", "Falling Embers", Fire, HazardShape.Circle, 3.4f)
    {
        Count = count, Delay = 2.3f, Lasts = 7.7f, Damage = 32f, Burn = 10.5f, Leaves = Smoulder,
    };

    // ---- Ysolde: together for one mark, apart for the other ----------------------------------

    private static readonly AuraDef RimeBrand = new("rime_brand", "Rime Brand", Frost, 4.4f) { Harmful = true };
    private static readonly AuraDef SharedWinter = new("shared_winter", "Shared Winter", Frost, 7f) { Harmful = true };
    private static readonly AuraDef Chill = new("chill", "Bone Chill", Frost, 20f) { Harmful = true, Cleansable = true, MaxStacks = 5, Speed = 0.93f, TickEvery = 2f, TickAmount = 1f };

    public static readonly EncounterDef Ysolde = new("ysolde", "Hedda, Queen of Coldwater", "Coldwater hall", "frost",
        new("ysolde", "Hedda, Queen of Coldwater", "witch", 2760f)
        {
            Speed = 3.2f, Reach = 3.4f, MeleeDamage = 12f, SwingEvery = 1.7f,
            Abilities =
            [
                new(new("glacial_hymn", "Glacial Hymn", Frost, 3f) { Interruptible = true, Danger = Danger.RaidHit }, 24f, 26f)
                {
                    OnFinish = [new HitRaid("Glacial Hymn", Frost, 30f) { Aura = Chill }],
                },
                new(new("whiteout", "Whiteout", Frost, 3.1f), 6f, 34f)
                {
                    FromPhase = 1,
                    OnStart = [new Zone("whiteout", "Whiteout", Frost, HazardShape.Ring, 60f) { Place = Place.OnCaster, InnerRadius = 9f, WithCast = true, Lasts = 5f, Damage = 28f, Burn = 11f }],
                },
                new(new("shared_winter", "Shared Winter", Frost, 1f), 16f, 31f)
                {
                    Holds = 7f,
                    OnFinish = [new Zone("shared_winter", "Shared Winter", Frost, HazardShape.Circle, 4.5f)
                    {
                        Place = Place.Carried, Delay = 7f, Damage = 112f, MissDamage = 52f, Soak = true, SoakNeeded = new(3, 7, 15, 30), Mark = SharedWinter,
                    }],
                },
                new(new("rime_brand", "Rime Brand", Frost, 1f), 9f, 23f)
                {
                    Holds = 3.5f,
                    OnFinish = [new Zone("rime_brand", "Rime Brand", Frost, HazardShape.Circle, 4.6f)
                    {
                        Place = Place.Carried, Count = new(2, 3, 5, 8), Delay = 4.4f, Damage = 29f, Mark = RimeBrand,
                    }],
                },
                new(new("shatterline", "Shatterline", Frost, 1.2f), 13f, 12f)
                {
                    OnFinish = [new Zone("shatterline", "Shatterline", Frost, HazardShape.Line, 45f)
                    {
                        Place = Place.Aimed, Count = new(2, 3, 5, 7), HalfWidth = 1.1f, Delay = 2f, Lasts = 5f, Damage = 29f, Burn = 9f,
                    }],
                },
                new(new("cold_coffin", "Cold Coffin", Frost, 1.8f), 21f, 38f)
                {
                    Holds = 6f, OnFinish = [new Cage(Halvard.Coffin, new("frozen", "Frozen", Frost, 40f) { Harmful = true, TickEvery = 1f, TickAmount = 4f }) { Count = new(1, 2, 3, 5) }],
                },
                Pulse("biting_cold", "Biting Cold", Frost, 12.5f, 4f, 6f),
            ],
        })
    {
        Intro = "The hall froze with her in it. She is still alive.",
        Story = "Hedda let the winter into her own hall when her enemies came through the door. It killed them, and it killed her people too. The ice has reached the farms below, and it gets further every week.",
        Briefing =
        [
            "Rime Brand bursts around whoever carries it. Marked raiders run out, or call Spread.",
            "Shared Winter is split by everybody in the circle. Call Stack on the marked one.",
            "Shatterline sends walls of ice at people. Step sideways.",
            "Cold Coffin freezes people in blocks of ice, far apart. Break them out, those who reach far first.",
            "Glacial Hymn chills everybody for a long time. Kick it, or dispel the worst.",
            "Below 60% Whiteout freezes everything far from her. Come in close.",
        ],
        Phases =
        [
            new(0.6f, "The windows burst. Winter comes in!"),
            new(0.25f, "Hedda calls the winter in!") { Pace = 0.8f },
        ],
        EnrageAt = 210f,
        Hardnesses = [1f, 3f, 4f],
        Tuning = [new(2.29f, 1.24f, 0.6f, 0.8f), new(8.8f, 3.6f, 3.6f, 1.47f), new(8.73f, 1.71f, 1.94f, 1.62f), new(16.59f, 1.71f, 1.94f, 1.62f)],
    };

    // ---- Gravemaw: fill the graves, silence the callers, brace for the crusher ---------------

    private static readonly EnemyDef Boneling = new("boneling", "Boneling", "skeleton", 65f)
    {
        Speed = 3.1f, MeleeDamage = 5.5f, Scale = 0.6f, Fixates = true,
    };

    private static readonly EnemyDef Gravecaller = new("gravecaller", "Gravecaller", "skeleton_mage", 98f)
    {
        Speed = 2.4f, MeleeDamage = 4f, Scale = 0.75f,
        Abilities =
        [
            new(new("dark_mending", "Dark Mending", Shadow, 3.4f) { Interruptible = true }, 6f, 9f)
            {
                OnFinish = [new MendBoss(0.025f, "Dark Mending")],
            },
        ],
    };

    private static readonly AuraDef Crushed = new("crushed", "Crushed Armor", Physical, 28f) { Harmful = true, DamageTaken = 1.6f }; // nobody takes two in a row

    public static readonly EncounterDef Gravemaw = new("gravemaw", "Barrow, Dead of Hollow Hill", "The plague pits of Hollow Hill", "crypt",
        new("gravemaw", "Barrow, Dead of Hollow Hill", "colossus", 2620f)
        {
            Speed = 2.6f, Reach = 5f, MeleeDamage = 15.5f, SwingEvery = 2.3f, Scale = 1.3f,
            Abilities =
            [
                new(new("bonecrusher", "Bonecrusher", Physical, 2.6f) { Danger = Danger.TankHit }, 11f, 19f)
                {
                    Target = TargetRule.CurrentTank,
                    OnFinish = [new HitTarget("Bonecrusher", Physical, 144f) { Aura = Crushed, SoloAura = Crushed with { Duration = 10f, DamageTaken = 1.2f } }],
                },
                new(new("raise_dead", "Raise Dead", Shadow, 1.8f), 15f, 42f)
                {
                    OnFinish = [new Summon(Boneling, new(2, 3, 5, 7)), new Summon(Gravecaller, new(1, 2, 3, 4))],
                },
                new(new("grave_pact", "Grave Pact", Shadow, 1.2f), 22f, 27f)
                {
                    OnFinish = [new Zone("grave_pact", "Grave Pact", Shadow, HazardShape.Circle, 3f)
                    {
                        Place = Place.Open, Count = new(1, 2, 3, 5), Delay = 6f, Damage = 52f, MissDamage = 41f, Soak = true, SoakNeeded = new(2, 2, 3, 4),
                    }],
                },
                new(new("bone_spikes", "Bone Spikes", Physical, 0.9f), 7f, 11f)
                {
                    OnFinish = [new Zone("bone_spikes", "Bone Spikes", Physical, HazardShape.Circle, 2.8f) { Count = new(3, 5, 9, 16), Delay = 1.9f, Damage = 29f }],
                },
                Pulse("grave_wind", "Grave Wind", Shadow, 12f, 4f, 6f),
            ],
        })
    {
        Intro = "Hundreds of plague dead in one body.",
        Story = "The plague filled the pits at Hollow Hill, and the dead were never buried properly. Now they walk as one body. It takes the living from the farms and adds them to itself.",
        Briefing =
        [
            "Bonecrusher nearly kills a tank and crushes their armor. Order a defensive, and have the other tank taunt before the next one.",
            "Grave Pact needs people standing in every circle, or everybody pays.",
            "Gravecallers heal the boss, two at a time. Kick both, then kill them.",
            "Bonelings chase one person each and cannot be taunted.",
            "Bone Spikes come up under people. Step off.",
        ],
        Phases =
        [
            new(0.5f, "The floor gives up its dead!") { Pace = 0.9f },
            new(0.2f, "Barrow begins to come apart!") { Pace = 0.75f },
        ],
        EnrageAt = 215f,
        Hardnesses = [1f, 3.25f, 4.4f],
        Tuning = [new(1.44f, 1.8f, 0.85f, 0.68f), new(11f, 2.56f, 3.3f, 2.7f), new(6.59f, 1.67f, 0.85f, 1.5f), new(12.53f, 1.67f, 0.85f, 1.5f)],
    };

    // ---- Voltharax: keep moving, keep swapping -----------------------------------------------

    private static readonly AuraDef StaticCharge = new("static_charge", "Static Charge", Storm, 22f) { Harmful = true, MaxStacks = 7, DamageTaken = 1.15f };

    public static readonly EncounterDef Voltharax = new("voltharax", "Skerry, Storm Drake", "The broken coast", "storm",
        new("voltharax", "Skerry, Storm Drake", "drake", 2395f)
        {
            Speed = 3.4f, Reach = 4.4f, MeleeDamage = 11f, SwingEvery = 1.6f, Scale = 1.15f,
            Abilities =
            [
                new(new("tempest_call", "Tempest Call", Storm, 3f) { Interruptible = true, Danger = Danger.RaidHit }, 27f, 25f)
                {
                    OnFinish = [new HitRaid("Tempest Call", Storm, 36f)],
                },
                new(new("arc_sweep", "Arc Sweep", Storm, 1.6f), 18f, 33f)
                {
                    UntilPhase = 1,
                    OnFinish = [Beam(1)],
                },
                new(new("arc_sweep", "Arc Sweep", Storm, 1.6f), 8f, 33f)
                {
                    FromPhase = 2,
                    OnFinish = [Beam(2)],
                },
                new(new("thunder_ring", "Thunder Ring", Storm, 1.4f), 11f, 21f)
                {
                    OnFinish = [new Zone("thunder_ring", "Thunder Ring", Storm, HazardShape.Ring, 5.2f)
                    {
                        Place = Place.OnCaster, InnerRadius = 3.2f, GrowSpeed = 5f, Gaps = 3, HalfAngle = 0.42f, Delay = 1.6f, Lasts = 6f, Damage = 32f,
                    }],
                },
                new(new("repulse", "Repulse", Storm, 2.2f), 9f, 29f)
                {
                    FromPhase = 1,
                    OnFinish = [new Repel(8f), new HitRaid("Repulse", Storm, 9f), new Zone("void_pool", "Void Pool", Shadow, HazardShape.Circle, 3f)
                    {
                        Count = new(2, 4, 7, 12), Delay = 2.2f, Lasts = 7f, Damage = 22f, Burn = 9f, Leaves = StormBurn,
                    }],
                },
                new(new("static_charge", "Static Charge", Storm, 0.8f), 6f, 7f)
                {
                    Target = TargetRule.CurrentTank,
                    OnFinish = [new HitTarget("Static Charge", Storm, 11f) { Aura = StaticCharge, SoloAura = StaticCharge with { Duration = 6f, DamageTaken = 1.35f } }],
                },
                Pulse("discharge", "Discharge", Storm, 13f, 4f, 6f),
            ],
        })
    {
        Intro = "An old drake, badly hurt, with a storm around her.",
        Story = "Hunters put a harpoon through Skerry's chest, and she lived. The storm has not left the coast since. She has sunk eleven ships and burned the harbour they came from.",
        Briefing =
        [
            "Static Charge piles up on the tank. Swap tanks before it kills them.",
            "Arc Sweep turns around the boss. Walk ahead of it, not through it.",
            "Thunder Ring rolls outward with three gaps. Stand in a gap.",
            "Tempest Call hits everybody. Kick it.",
            "Below 65% Repulse throws you back and leaves pools where you land. Whoever stands in one keeps burning until dispelled.",
        ],
        Phases =
        [
            new(0.65f, "The air itself pushes back!"),
            new(0.3f, "The storm splits in two!") { Pace = 0.85f },
        ],
        EnrageAt = 210f,
        Hardnesses = [1f, 4.1f, 5.5f],
        Tuning = [new(2.38f, 1.73f, 1.15f, 1.34f), new(15.33f, 4.83f, 4.25f, 3.83f), new(8.23f, 2.29f, 1.76f, 1.59f), new(15.65f, 2.09f, 1.76f, 1.59f)],
    };

    private static readonly AuraDef StormBurn = new("storm_burn", "Storm Burn", Storm, 18f) { Harmful = true, Cleansable = true, MaxStacks = 3, TickEvery = 2f, TickAmount = 2.5f };

    private static Zone Beam(int count) => new("arc_sweep", "Arc Sweep", Storm, HazardShape.Line, 45f)
    {
        Place = Place.OnCaster, Count = count, HalfWidth = 0.9f, TurnRate = 0.32f, Delay = 1.6f, Lasts = 8f, Damage = 15f, Burn = 30f,
    };

    /// <summary>The bosses of a season, in the order they are met.</summary>
    public static readonly EncounterDef[] All = [Morvane, Ysolde, Gravemaw, Voltharax];

    public static EncounterDef Get(string id)
    {
        foreach (EncounterDef e in FiveBosses.All) if (e.Id == id) return e;
        foreach (EncounterDef e in All) if (e.Id == id) return e;
        throw new ArgumentException($"There is no boss called \"{id}\".");
    }
}
