namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>Dodge the fire, kick the scorch, kill the cinderlings.</summary>
public static class Morvane
{
    private static readonly EnemyDef Cinderling = new("cinderling", "Cinderling", 106f)
    {
        Speed = 3.4f, MeleeDamage = 6f,
    };

    public static readonly EncounterDef Boss = new("morvane", "Torrick, Gate Warden", "The cinder gate",
        new("morvane", "Torrick, Gate Warden", 2510f)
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
        Tuning = [new(2.2f, 1.81f, 0.81f, 0.97f), new(10.58f, 3.69f, 2.61f, 1.71f), new(8.9f, 2.2f, 2.1f, 1.35f), new(14.19f, 1.88f, 1.84f, 1.18f)],
        Drops = new(["Ashen Bulwark", "Gatebreaker", "Torrick's Claws", "Cinderstring", "Smouldering Branch"], ["Gate Warden's Breastplate", "Sootstalker Jerkin", "Scorched Vestments"],
            ["Slagwalker Greaves", "Coalrunner Leathers", "Emberthread Leggings"], ["Cinderwatch Signet", "Ring of Falling Sparks"],
            [("Still-Warm Cinder", Quirk.Vampiric), ("Ember of Second Chances", Quirk.CheatDeath)]),
    };

    // The briefing promises this, but it has never been in the fight. To switch it on, put it in front of Boss and give the zone "Leaves = Smoulder".
    // That makes the fight harder, so Tuning has to follow.
    private static readonly AuraDef Smoulder = new("smoulder", "Smouldering", Fire, 16f) { Harmful = true, Cleansable = true, MaxStacks = 3, TickEvery = 2f, TickAmount = 1.6f };

    private static Zone Embers(BySize count) => new("embers", "Falling Embers", Fire, HazardShape.Circle, 3.4f)
    {
        Count = count, Delay = 2.3f, Lasts = 7.7f, Damage = 32f, Burn = 10.5f,
    };
}
