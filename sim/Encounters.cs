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
        new("brannoch", "Brannoch, the Gatebreaker", "brute", 2625f)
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
        Intro = "He has been knocking on doors since before there were doors.",
        Story = "Every raiding guild has a story about the day it lost to Brannoch. He guards nothing and wants nothing. He simply cannot see a closed gate without hitting it, and the valley's insurance no longer pays. The guild hall keeps him on the list because he is slow, loud and honest: he shows you what he is about to do, and then he does it.",
        Briefing =
        [
            "Boulder Toss: a rock lands on somebody. Call Dodge while it is coming.",
            "From 72%, War Chant: he sings himself strong. Call Kick, then interrupt him.",
            "From 40%, Great Roar: it hits everybody. Call Brace.",
        ],
        Phases = [new(0.72f, "Brannoch starts to chant!"), new(0.4f, "Brannoch takes a deep breath!")],
        EnrageAt = 420f,
        Hardnesses = [1f, 1.22f, 1.3f], // heroic wants about three normal pieces on everybody, mythic most of a heroic set
        IsLesson = true,
        Tuning = [new(2.1f, 2.85f, 1f, 2.8f), new(4.4f, 2.85f, 1.2f, 3f), new(9.5f, 2.6f, 1.2f, 3.4f), new(18f, 2.6f, 1.2f, 3.6f)],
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

    public static readonly EncounterDef Morvane = new("morvane", "Morvane, the Ashbound", "Warden of the Cinder Gate", "ember",
        new("morvane", "Morvane, the Ashbound", "golem", 2510f)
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
        Intro = "The gate remembers every footstep. It has burned most of them.",
        Story = "Morvane was built to keep the Cinder Gate shut from the outside. Then the masons died, the orders stopped, and the fire behind the gate began to talk to him. He is still on duty. He has only changed his mind about which side he is on. The cinderlings that crawl out of him were once his tools.",
        Briefing =
        [
            "Soul Scorch burns everybody. Kick it.",
            "Cinder Slam hits everything in front of the tank. Stand to the side.",
            "Falling Embers land on people and keep burning. Walk out. Whoever is hit smoulders until dispelled.",
            "Cinderlings crawl out twice and go for the soft ones. Switch to them.",
        ],
        Phases =
        [
            new(0.68f, "Cinderlings crawl from the cracks!") { OnEnter = [new Summon(Cinderling, new(2, 3, 5, 8))] },
            new(0.4f, "Cinderlings crawl from the cracks!") { OnEnter = [new Summon(Cinderling, new(2, 3, 5, 8))] },
            new(0.25f, "Morvane burns brighter!") { Pace = 0.75f },
        ],
        EnrageAt = 210f,
        Tuning = [new(2f, 1.74f, 0.81f, 0.93f), new(2.74f, 2.18f, 1.57f, 0.99f), new(7.11f, 1.81f, 1.84f, 1.13f), new(13.51f, 1.81f, 1.84f, 1.13f)],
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

    public static readonly EncounterDef Ysolde = new("ysolde", "Ysolde, the Hoarfrost Queen", "She Who Outlasts", "frost",
        new("ysolde", "Ysolde, the Hoarfrost Queen", "witch", 2500f)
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
                Pulse("biting_cold", "Biting Cold", Frost, 12.5f, 4f, 6f),
            ],
        })
    {
        Intro = "Come in. Close the door. You are letting the cold out.",
        Story = "Ysolde married into a warm country and never forgave it. She outlived her husband, then his kingdom, then the summer. The court still stands in her hall, exactly as it stood on the last evening, under a hand's width of ice. She likes company. It keeps so well.",
        Briefing =
        [
            "Rime Brand bursts around whoever carries it. Marked raiders run out, or call Spread.",
            "Shared Winter is split by everybody in the circle. Call Stack on the marked one.",
            "Shatterline sends walls of ice at people. Step sideways.",
            "Glacial Hymn chills everybody for a long time. Kick it, or dispel the worst.",
            "Below 60% Whiteout freezes everything far from her. Come in close.",
        ],
        Phases =
        [
            new(0.6f, "The windows burst. Winter comes in!"),
            new(0.25f, "Ysolde stops being polite!") { Pace = 0.8f },
        ],
        EnrageAt = 210f,
        Tuning = [new(2.1f, 1.24f, 0.6f, 0.74f), new(3.41f, 1.64f, 2.16f, 0.68f), new(8.01f, 1.81f, 1.94f, 1.5f), new(15.22f, 1.81f, 1.94f, 1.5f)],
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

    private static readonly AuraDef Crushed = new("crushed", "Crushed Armor", Physical, 10f) { Harmful = true, DamageTaken = 1.2f };

    public static readonly EncounterDef Gravemaw = new("gravemaw", "Gravemaw, the Bone Colossus", "Every Grave at Once", "crypt",
        new("gravemaw", "Gravemaw, the Bone Colossus", "colossus", 2500f)
        {
            Speed = 2.6f, Reach = 5f, MeleeDamage = 15.5f, SwingEvery = 2.3f, Scale = 1.3f,
            Abilities =
            [
                new(new("bonecrusher", "Bonecrusher", Physical, 2.6f) { Danger = Danger.TankHit }, 11f, 19f)
                {
                    Target = TargetRule.CurrentTank,
                    OnFinish = [new HitTarget("Bonecrusher", Physical, 144f) { Aura = Crushed }],
                },
                new(new("raise_dead", "Raise Dead", Shadow, 1.8f), 15f, 42f)
                {
                    OnFinish = [new Summon(Boneling, new(2, 3, 5, 7)), new Summon(Gravecaller, new(1, 1, 2, 3))],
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
        Intro = "It does not hate you. It is only collecting.",
        Story = "After the plague there were more dead than graves, and the gravediggers of Hollow Hill started to stack them. Nobody knows who said the wrong word over the pile. What got up has a hundred hands and one idea: nobody should lie alone. It has been fetching the rest ever since.",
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
        Tuning = [new(1.37f, 1.73f, 0.85f, 0.65f), new(3.01f, 1.23f, 1.69f, 1.32f), new(6.28f, 1.61f, 0.85f, 1.44f), new(11.93f, 1.61f, 0.85f, 1.44f)],
    };

    // ---- Voltharax: keep moving, keep swapping -----------------------------------------------

    private static readonly AuraDef StaticCharge = new("static_charge", "Static Charge", Storm, 22f) { Harmful = true, MaxStacks = 7, DamageTaken = 1.15f };

    public static readonly EncounterDef Voltharax = new("voltharax", "Voltharax, the Hollow Storm", "What the Sky Threw Away", "storm",
        new("voltharax", "Voltharax, the Hollow Storm", "drake", 2438f)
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
                        Count = new(2, 4, 7, 12), Delay = 2.2f, Lasts = 7f, Damage = 22f, Burn = 9f,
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
        Intro = "The storm had a heart once. This is what grew around the hole.",
        Story = "The sky over the Broken Coast once had a dragon in it, and sailors steered by her. Somebody shot her down for the bounty and sold the heart. The storm stayed, and it has been looking for something to beat in its chest again. Lightning rods, church bells and paladins have all been tried.",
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
        Tuning = [new(2.27f, 1.66f, 1.15f, 1.29f), new(4.24f, 1.85f, 1.69f, 1.46f), new(7.84f, 2.2f, 1.76f, 1.53f), new(14.9f, 2.01f, 1.76f, 1.53f)],
    };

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
