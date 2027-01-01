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

    private static readonly Afflict MoltenBlood = new(new("molten_blood", "Molten Blood", Fire, 10f)
        { Harmful = true, Cleansable = true, Effect = Affliction.Molten, TickEvery = 2f, TickAmount = 4f });
    private static readonly AuraDef Smoulder = new("smoulder", "Smouldering", Fire, 16f) { Harmful = true, Cleansable = true, MaxStacks = 3, TickEvery = 2f, TickAmount = 1.6f };

    /// <summary>What his own fire does for him while he stands in it.</summary>
    private static readonly AuraDef Stoked = new("stoked", "Stoked", Fire, 7f) { MaxStacks = 6, DamageDone = 1.07f };

    public static readonly EncounterDef Boss = new("morvane", "Torrick, Gate Warden", "The cinder gate",
        new("morvane", "Torrick, Gate Warden", 2510f)
        {
            Speed = 3f, Reach = 4.2f, MeleeDamage = 13.5f, SwingEvery = 1.9f,
            Abilities =
            [
                new(new("scorch", "Soul Scorch", Fire, 3.2f) { Interruptible = true, Danger = Danger.RaidHit }, 21f, 22f)
                {
                    OnFinish = [new HitRaid("Soul Scorch", Fire, 32f)],
                },
                new(new("slam", "Cinder Slam", Fire, 2.4f), 8f, 13f)
                {
                    Target = TargetRule.CurrentTank,
                    OnStart = [new Zone("slam", "Cinder Slam", Fire, HazardShape.Cone, 14f) { Place = Place.Aimed, Target = TargetRule.CurrentTank, HalfAngle = 0.62f, WithCast = true, Damage = 52f }],
                },
                new(new("embers", "Falling Embers", Fire, 1.2f), 14f, 15f)
                {
                    UntilPhase = 2,
                    OnFinish = [MoltenBlood, Embers(new(3, 5, 9, 16))],
                },
                new(new("embers", "Falling Embers", Fire, 1.2f), 4f, 15f)
                {
                    FromPhase = 3,
                    OnFinish = [MoltenBlood, Embers(new(4, 7, 12, 20))],
                },
                Pulse("heat_wave", "Heat Wave", Fire, 13.5f, 4f, 6f),
            ],
        })
    {
        Intro = "He burns from the inside, and he still guards the gate.",
        Story = "Masons built Torrick to guard the cinder gate, and a fire got into him. He burned the garrison in their beds. The twenty had to put him out in pieces, because the pieces kept crawling away.",
        Briefing =
        [
            "Soul Scorch: After 3 seconds, burns the whole raid for heavy damage.",
            "Cinder Slam: Winds up for 2.4 seconds, then hits everybody in a wide cone towards the tank, up to 14 metres.",
            "Falling Embers: Fire falls on the spots where several random raiders stand, 2 seconds later. It damages everybody within 3 metres and burns there for 8 seconds. Molten Blood burns one non-tank every 2s. On dispel or after 10s, it leaves a 3m pool for 12s.",
            "Smouldering [Debuff]: Stays for 16 seconds on everybody hit by falling embers, and hurts every 2 seconds. Stacks up to 3 times. Can be dispelled.",
            "Stoked [Buff]: While Torrick stands in burning embers, he deals 7% more damage every 1.5 seconds, up to 6 times. It fades 7 seconds after he leaves the fire.",
            "Cinderlings [Summon]: Crawl out at 68% and at 40% and attack healers first. When the whole wave is dead, Torrick is stunned for 8 seconds and takes double damage.",
            "Closing Fire [Area]: At 40%, the edge of the arena catches fire. Within 17 seconds it comes in until about half of the ground is left, and it stays. It burns whoever stands in it.",
            "Heat Wave: Damages the whole raid every 6 seconds. Cannot be avoided.",
        ],
        Phases =
        [
            new(0.68f, "Cinderlings crawl from the cracks!") { OnEnter = [new Summon(Cinderling, new(2, 3, 5, 8)) { LeavesOpen = "The fire in him goes out!" }] },
            new(0.4f, "The gate burns, and the fire comes closer!") { Turns = true, OnEnter = [new CloseIn("closing_fire", "Closing Fire", Fire, 0.72f, 14f, 16f), new Summon(Cinderling, new(2, 3, 5, 8)) { LeavesOpen = "The fire in him goes out!" }] },
            new(0.25f, "Torrick burns brighter!") { Pace = 0.75f },
        ],
        EnrageAt = 210f,
        Hardnesses = [1f, 3.3f, 4.3f],
        Tuning = [new(2.2f, 1.81f, 0.81f, 0.97f), new(8.216f, 3.06f, 1.89f, 1.428f), new(8.9f, 2.15f, 2f, 1.35f), new(14.19f, 1.88f, 1.84f, 1.18f)],
        Drops = new(["Ashen Bulwark", "Gatebreaker", "Torrick's Claws", "Cinderstring", "Smouldering Branch"], ["Gate Warden's Breastplate", "Sootstalker Jerkin", "Scorched Vestments"],
            ["Slagwalker Greaves", "Coalrunner Leathers", "Emberthread Leggings"], ["Cinderwatch Signet", "Ring of Falling Sparks"],
            [("Still-Warm Cinder", Quirk.Vampiric), ("Ember of Second Chances", Quirk.CheatDeath)]),
    };

    private static Zone Embers(BySize count) => new("embers", "Falling Embers", Fire, HazardShape.Circle, 3.4f)
    {
        Count = count, Delay = 2.3f, Lasts = 7.7f, Damage = 32f, Burn = 10.5f, Leaves = Smoulder, Feeds = Stoked,
    };
}
