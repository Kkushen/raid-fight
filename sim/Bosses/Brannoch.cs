namespace RaidFight.Sim;

using static School;

/// <summary>
/// The first boss anybody meets, for five. Every mechanic winds up slowly, has the floor to itself and one call that
/// answers it, and each part of the fight adds one. A mistake hurts, it does not end the evening.
/// </summary>
public static class Brannoch
{
    public static readonly EncounterDef Boss = new("brannoch", "Brannoch, Gatebreaker", "The valley gate",
        new("brannoch", "Brannoch, Gatebreaker", 2625f)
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
        Story = "Brannoch was the smallest of three brothers, and he asked to be strong. He broke the valley gate in one night and killed the six guards who held it. The first twenty beat him in the ruins.",
        Briefing =
        [
            "Boulder Toss: Throws a rock at the spot where a random raider stands. It lands 3 seconds later and damages everybody within 4 metres.",
            "War Chant: After 5 seconds, damages the whole raid.",
            "Great Roar: Draws breath for 4 seconds, then damages the whole raid. Cannot be interrupted.",
        ],
        Phases = [new(0.72f, "Brannoch starts to chant!"), new(0.4f, "Brannoch takes a deep breath!") { Turns = true }],
        EnrageAt = 165f,
        Hardnesses = [1f, 2.85f, 3.6f],
        Harder = b => b.Change("boulder", "Heroic, Boulder Toss: Two rocks at once, at two different raiders.", a => a.Its<Zone>(z => z with { Count = 2 })),
        IsLesson = true,
        Tuning = [new(1.885f, 2.65f, 0.95f, 2.6f), new(4.4f, 2.85f, 1.2f, 3f), new(9.5f, 2.6f, 1.2f, 3.4f), new(18f, 2.6f, 1.2f, 3.6f)],
        Drops = new(["Shield of the Broken Gate", "Battering Beam", "Hinge-Iron Blades", "Gatewatch Bow", "Branch from the Broken Gate"], ["Gatekeeper's Breastplate", "Doorman's Leathers", "Vest of Patched Banners"],
            ["Greaves That Held the Door", "Climber's Breeches", "Leggings of the Long Walk"], ["Door Knocker Ring", "Band of the First Watch"],
            [("Last Nail of the Gate", Quirk.CheatDeath), ("Brannoch's Lost Voice", Quirk.QuickKick)]),
    };

    private static BossAbility Boulder(float first, float every) => new(new("boulder", "Boulder Toss", Physical, 1.6f), first, every)
    {
        Holds = 9f,
        OnFinish = [new Zone("boulder", "Boulder Toss", Physical, HazardShape.Circle, 4.4f) { Delay = 3.2f, Damage = 31f }],
    };
}
