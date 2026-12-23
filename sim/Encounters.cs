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
    public static readonly EncounterDef Brannoch = new("brannoch", "Brannoch, the Gatebreaker", "Every Raid Starts Somewhere", "stone",
        new("brannoch", "Brannoch, the Gatebreaker", "brute", 21000f)
        {
            Speed = 2.4f, Reach = 3.8f, MeleeDamage = 85f, SwingEvery = 2.6f,
            Abilities =
            [
                Boulder(9f, 17f) with { UntilPhase = 0 },
                Boulder(20f, 34f) with { FromPhase = 1, UntilPhase = 1 },
                new(new("war_chant", "War Chant", Physical, 5f) { Interruptible = true, Danger = Danger.RaidHit }, 7f, 34f)
                {
                    FromPhase = 1, UntilPhase = 1, Holds = 9f, OnFinish = [new HitRaid("War Chant", Physical, 240f)],
                },
                new(new("great_roar", "Great Roar", Physical, 4f), 7f, 48f)
                {
                    FromPhase = 2, Holds = 9f, OnFinish = [new HitRaid("Great Roar", Physical, 275f)],
                },
                Boulder(23f, 48f) with { FromPhase = 2 },
                new(new("war_chant", "War Chant", Physical, 5f) { Interruptible = true, Danger = Danger.RaidHit }, 39f, 48f)
                {
                    FromPhase = 2, Holds = 9f, OnFinish = [new HitRaid("War Chant", Physical, 240f)],
                },
            ],
        })
    {
        Intro = "He has been knocking on doors since before there were doors.",
        Briefing =
        [
            "Boulder Toss: a rock lands on somebody. Call Dodge while it is coming.",
            "From 72%, War Chant: he sings himself strong. Call Kick, then interrupt him.",
            "From 40%, Great Roar: it hits everybody. Call Brace.",
        ],
        Phases = [new(0.72f, "Brannoch starts to chant!"), new(0.4f, "Brannoch takes a deep breath!")],
        EnrageAt = 420f,
        IsLesson = true,
        Tuning = [new(2.6f, 2.6f, 1f, 2.8f), new(1.9f, 1f, 1f, 1f), new(4.2f, 1f, 1f, 1f), new(8.5f, 1f, 1f, 1f)],
    };

    private static BossAbility Boulder(float first, float every) => new(new("boulder", "Boulder Toss", Physical, 1.6f), first, every)
    {
        Holds = 9f,
        OnFinish = [new Zone("boulder", "Boulder Toss", Physical, HazardShape.Circle, 4.4f) { Delay = 3.2f, Damage = 250f }],
    };

    // ---- Morvane: dodge the fire, kick the scorch, kill the cinderlings -----------------------

    private static readonly EnemyDef Cinderling = new("cinderling", "Cinderling", "cinderling", 850f)
    {
        Speed = 3.4f, MeleeDamage = 48f, Scale = 0.45f,
    };

    public static readonly EncounterDef Morvane = new("morvane", "Morvane, the Ashbound", "Warden of the Cinder Gate", "ember",
        new("morvane", "Morvane, the Ashbound", "golem", 21000f)
        {
            Speed = 3f, Reach = 4.2f, MeleeDamage = 108f, SwingEvery = 1.9f,
            Abilities =
            [
                new(new("scorch", "Soul Scorch", Fire, 3.2f) { Interruptible = true, Danger = Danger.RaidHit }, 21f, 22f)
                {
                    OnFinish = [new HitRaid("Soul Scorch", Fire, 330f)],
                },
                new(new("slam", "Cinder Slam", Fire, 2.4f), 8f, 13f)
                {
                    Target = TargetRule.CurrentTank,
                    OnStart = [new Zone("slam", "Cinder Slam", Fire, HazardShape.Cone, 14f) { Place = Place.Aimed, Target = TargetRule.CurrentTank, HalfAngle = 0.62f, WithCast = true, Damage = 420f }],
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
                Pulse("heat_wave", "Heat Wave", Fire, 108f, 4f, 6f),
            ],
        })
    {
        Intro = "The gate remembers every footstep. It has burned most of them.",
        Briefing =
        [
            "Soul Scorch burns everybody. Kick it.",
            "Cinder Slam hits everything in front of the tank. Stand to the side.",
            "Falling Embers land on people and keep burning. Walk out.",
            "Cinderlings crawl out twice and go for the soft ones. Switch to them.",
        ],
        Phases =
        [
            new(0.68f, "Cinderlings crawl from the cracks!") { OnEnter = [new Summon(Cinderling, new(2, 3, 5, 8))] },
            new(0.4f, "Cinderlings crawl from the cracks!") { OnEnter = [new Summon(Cinderling, new(2, 3, 5, 8))] },
            new(0.25f, "Morvane burns brighter!") { Pace = 0.75f },
        ],
        EnrageAt = 210f,
        Tuning = [new(1.99f, 1.8f, 0.95f, 1f), new(2.96f, 2.4f, 1.83f, 1.2f), new(6.69f, 2.4f, 2.22f, 1.4f), new(12.85f, 2.4f, 2.59f, 1.5f)],
    };

    private static Zone Embers(BySize count) => new("embers", "Falling Embers", Fire, HazardShape.Circle, 3.4f)
    {
        Count = count, Delay = 2.3f, Lasts = 7.7f, Damage = 260f, Burn = 85f,
    };

    // ---- Ysolde: together for one mark, apart for the other ----------------------------------

    private static readonly AuraDef RimeBrand = new("rime_brand", "Rime Brand", Frost, 4.4f) { Harmful = true };
    private static readonly AuraDef SharedWinter = new("shared_winter", "Shared Winter", Frost, 7f) { Harmful = true };
    private static readonly AuraDef Chill = new("chill", "Bone Chill", Frost, 20f) { Harmful = true, MaxStacks = 5, Speed = 0.93f, TickEvery = 2f, TickAmount = 6f };

    public static readonly EncounterDef Ysolde = new("ysolde", "Ysolde, the Hoarfrost Queen", "She Who Outlasts", "frost",
        new("ysolde", "Ysolde, the Hoarfrost Queen", "witch", 20000f)
        {
            Speed = 3.2f, Reach = 3.4f, MeleeDamage = 96f, SwingEvery = 1.7f,
            Abilities =
            [
                new(new("glacial_hymn", "Glacial Hymn", Frost, 3f) { Interruptible = true, Danger = Danger.RaidHit }, 24f, 26f)
                {
                    OnFinish = [new HitRaid("Glacial Hymn", Frost, 240f) { Aura = Chill }],
                },
                new(new("whiteout", "Whiteout", Frost, 3.1f), 6f, 34f)
                {
                    FromPhase = 1,
                    OnStart = [new Zone("whiteout", "Whiteout", Frost, HazardShape.Ring, 60f) { Place = Place.OnCaster, InnerRadius = 9f, WithCast = true, Lasts = 5f, Damage = 220f, Burn = 90f }],
                },
                new(new("shared_winter", "Shared Winter", Frost, 1f), 16f, 31f)
                {
                    Holds = 7f,
                    OnFinish = [new Zone("shared_winter", "Shared Winter", Frost, HazardShape.Circle, 4.5f)
                    {
                        Place = Place.Carried, Delay = 7f, Damage = 900f, MissDamage = 420f, Soak = true, SoakNeeded = new(3, 7, 15, 30), Mark = SharedWinter,
                    }],
                },
                new(new("rime_brand", "Rime Brand", Frost, 1f), 9f, 23f)
                {
                    Holds = 3.5f,
                    OnFinish = [new Zone("rime_brand", "Rime Brand", Frost, HazardShape.Circle, 4.6f)
                    {
                        Place = Place.Carried, Count = new(2, 3, 5, 8), Delay = 4.4f, Damage = 230f, Mark = RimeBrand,
                    }],
                },
                new(new("shatterline", "Shatterline", Frost, 1.2f), 13f, 12f)
                {
                    OnFinish = [new Zone("shatterline", "Shatterline", Frost, HazardShape.Line, 45f)
                    {
                        Place = Place.Aimed, Count = new(2, 3, 5, 7), HalfWidth = 1.1f, Delay = 2f, Lasts = 5f, Damage = 230f, Burn = 70f,
                    }],
                },
                Pulse("biting_cold", "Biting Cold", Frost, 100f, 4f, 6f),
            ],
        })
    {
        Intro = "Come in. Close the door. You are letting the cold out.",
        Briefing =
        [
            "Rime Brand bursts around whoever carries it. Marked raiders run out, or call Spread.",
            "Shared Winter is split by everybody in the circle. Call Stack on the marked one.",
            "Shatterline sends walls of ice at people. Step sideways.",
            "Glacial Hymn chills everybody for a long time. Kick it.",
            "Below 60% Whiteout freezes everything far from her. Come in close.",
        ],
        Phases =
        [
            new(0.6f, "The windows burst. Winter comes in!"),
            new(0.25f, "Ysolde stops being polite!") { Pace = 0.8f },
        ],
        EnrageAt = 210f,
        Tuning = [new(2.05f, 1.6f, 0.67f, 1f), new(3.59f, 2.0f, 2.76f, 1.2f), new(7.9f, 2.2f, 2.68f, 1.4f), new(13.29f, 2.4f, 3.13f, 1.5f)],
    };

    // ---- Gravemaw: fill the graves, silence the callers, brace for the crusher ---------------

    private static readonly EnemyDef Boneling = new("boneling", "Boneling", "skeleton", 520f)
    {
        Speed = 3.1f, MeleeDamage = 44f, Scale = 0.6f, Fixates = true,
    };

    private static readonly EnemyDef Gravecaller = new("gravecaller", "Gravecaller", "skeleton_mage", 780f)
    {
        Speed = 2.4f, MeleeDamage = 30f, Scale = 0.75f,
        Abilities =
        [
            new(new("dark_mending", "Dark Mending", Shadow, 3.4f) { Interruptible = true }, 6f, 9f)
            {
                OnFinish = [new MendBoss(0.025f, "Dark Mending")],
            },
        ],
    };

    private static readonly AuraDef Crushed = new("crushed", "Crushed Armor", Physical, 10f) { Harmful = true, DamageTaken = 1.2f };

    public static readonly EncounterDef Gravemaw = new("gravemaw", "Gravemaw, the Bone Colossus", "Every Grave at Once", "crypt",
        new("gravemaw", "Gravemaw, the Bone Colossus", "colossus", 20000f)
        {
            Speed = 2.6f, Reach = 5f, MeleeDamage = 125f, SwingEvery = 2.3f, Scale = 1.3f,
            Abilities =
            [
                new(new("bonecrusher", "Bonecrusher", Physical, 2.6f) { Danger = Danger.TankHit }, 11f, 19f)
                {
                    Target = TargetRule.CurrentTank,
                    OnFinish = [new HitTarget("Bonecrusher", Physical, 1150f) { Aura = Crushed }],
                },
                new(new("raise_dead", "Raise Dead", Shadow, 1.8f), 15f, 42f)
                {
                    OnFinish = [new Summon(Boneling, new(2, 3, 5, 7)), new Summon(Gravecaller, new(1, 1, 2, 3))],
                },
                new(new("grave_pact", "Grave Pact", Shadow, 1.2f), 22f, 27f)
                {
                    OnFinish = [new Zone("grave_pact", "Grave Pact", Shadow, HazardShape.Circle, 3f)
                    {
                        Place = Place.Open, Count = new(1, 2, 3, 5), Delay = 6f, Damage = 420f, MissDamage = 330f, Soak = true, SoakNeeded = new(2, 2, 3, 4),
                    }],
                },
                new(new("bone_spikes", "Bone Spikes", Physical, 0.9f), 7f, 11f)
                {
                    OnFinish = [new Zone("bone_spikes", "Bone Spikes", Physical, HazardShape.Circle, 2.8f) { Count = new(3, 5, 9, 16), Delay = 1.9f, Damage = 230f }],
                },
                Pulse("grave_wind", "Grave Wind", Shadow, 95f, 4f, 6f),
            ],
        })
    {
        Intro = "It does not hate you. It is only collecting.",
        Briefing =
        [
            "Bonecrusher nearly kills a tank. Call a defensive.",
            "Grave Pact needs people standing in every circle, or everybody pays.",
            "Gravecallers heal the boss. Kick them, then kill them.",
            "Bonelings chase one person each and cannot be taunted.",
            "Bone Spikes come up under people. Step off.",
        ],
        Phases =
        [
            new(0.5f, "The floor gives up its dead!") { Pace = 0.9f },
            new(0.2f, "Gravemaw begins to come apart!") { Pace = 0.75f },
        ],
        EnrageAt = 215f,
        Tuning = [new(1.71f, 1.6f, 1.26f, 1f), new(3.2f, 1.6f, 2.51f, 1.2f), new(6.94f, 2.2f, 1.34f, 1.4f), new(14.07f, 2.0f, 1.95f, 1.5f)],
    };

    // ---- Voltharax: keep moving, keep swapping -----------------------------------------------

    private static readonly AuraDef StaticCharge = new("static_charge", "Static Charge", Storm, 22f) { Harmful = true, MaxStacks = 7, DamageTaken = 1.15f };

    public static readonly EncounterDef Voltharax = new("voltharax", "Voltharax, the Hollow Storm", "What the Sky Threw Away", "storm",
        new("voltharax", "Voltharax, the Hollow Storm", "drake", 19500f)
        {
            Speed = 3.4f, Reach = 4.4f, MeleeDamage = 88f, SwingEvery = 1.6f, Scale = 1.15f,
            Abilities =
            [
                new(new("tempest_call", "Tempest Call", Storm, 3f) { Interruptible = true, Danger = Danger.RaidHit }, 27f, 25f)
                {
                    OnFinish = [new HitRaid("Tempest Call", Storm, 290f)],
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
                        Place = Place.OnCaster, InnerRadius = 3.2f, GrowSpeed = 5f, Gaps = 3, HalfAngle = 0.42f, Delay = 1.6f, Lasts = 6f, Damage = 260f,
                    }],
                },
                new(new("repulse", "Repulse", Storm, 2.2f), 9f, 29f)
                {
                    FromPhase = 1,
                    OnFinish = [new Repel(8f), new HitRaid("Repulse", Storm, 70f), new Zone("void_pool", "Void Pool", Shadow, HazardShape.Circle, 3f)
                    {
                        Count = new(2, 4, 7, 12), Delay = 2.2f, Lasts = 7f, Damage = 180f, Burn = 70f,
                    }],
                },
                new(new("static_charge", "Static Charge", Storm, 0.8f), 6f, 7f)
                {
                    Target = TargetRule.CurrentTank,
                    OnFinish = [new HitTarget("Static Charge", Storm, 90f) { Aura = StaticCharge, SoloAura = StaticCharge with { Duration = 6f, DamageTaken = 1.35f } }],
                },
                Pulse("discharge", "Discharge", Storm, 105f, 4f, 6f),
            ],
        })
    {
        Intro = "The storm had a heart once. This is what grew around the hole.",
        Briefing =
        [
            "Static Charge piles up on the tank. Swap tanks before it gets silly.",
            "Arc Sweep turns around the boss. Walk ahead of it, not through it.",
            "Thunder Ring rolls outward with three gaps. Stand in a gap.",
            "Tempest Call hits everybody. Kick it.",
            "Below 65% Repulse throws you back and leaves pools where you land.",
        ],
        Phases =
        [
            new(0.65f, "The air itself pushes back!"),
            new(0.3f, "The storm splits in two!") { Pace = 0.85f },
        ],
        EnrageAt = 210f,
        Tuning = [new(2.13f, 2.0f, 1.57f, 1f), new(3.98f, 2.0f, 2.76f, 1.2f), new(8.92f, 2.2f, 2.59f, 1.4f), new(15.24f, 2.4f, 2.94f, 1.5f)],
    };

    private static Zone Beam(int count) => new("arc_sweep", "Arc Sweep", Storm, HazardShape.Line, 45f)
    {
        Place = Place.OnCaster, Count = count, HalfWidth = 0.9f, TurnRate = 0.32f, Delay = 1.6f, Lasts = 8f, Damage = 120f, Burn = 240f,
    };

    /// <summary>The bosses of a season, in the order they are met.</summary>
    public static readonly EncounterDef[] All = [Morvane, Ysolde, Gravemaw, Voltharax];

    public static EncounterDef Get(string id)
    {
        if (id == Brannoch.Id) return Brannoch;
        foreach (EncounterDef e in All) if (e.Id == id) return e;
        throw new ArgumentException($"There is no boss called \"{id}\".");
    }
}
