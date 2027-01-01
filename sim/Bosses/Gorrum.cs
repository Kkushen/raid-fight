namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>
/// The third boss teaches that the floor can help. The rock he throws stays where it fell, and when he shakes the earth
/// only the space behind a rock is safe. Everybody has to go, the tank too. The quake breaks the rocks, and until then nobody can
/// shoot or heal through them.
/// </summary>
public static class Gorrum
{
    public static readonly EncounterDef Boss = new("gorrum", "Gorrum, Quarry King", "The stone quarry",
        new("gorrum", "Gorrum, Quarry King", 2625f)
        {
            Speed = 2.6f, Reach = 4f, MeleeDamage = 10.5f, SwingEvery = 2.4f,
            Abilities =
            [
                RockThrow(8f, 17f) with { UntilPhase = 0 },
                RockThrow(6f, 36f) with { FromPhase = 1, UntilPhase = 1 },
                Earthshaker(20f, 36f) with { FromPhase = 1, UntilPhase = 1 },
                Pummel(7f, 48f) with { FromPhase = 2 },
                RockThrow(19f, 48f) with { FromPhase = 2 },
                Earthshaker(32f, 48f) with { FromPhase = 2 },
            ],
        })
    {
        Intro = "He throws rocks as big as carts.",
        Story = "The quarrymen dug into the cave where Gorrum slept. He killed the day shift, and nobody went down to look for them. The twenty did. The first line of their report says: \"He throws rocks.\"",
        Briefing =
        [
            "Rock Throw: Throws a rock at the spot where a random raider stands. It lands 3 seconds later and damages everybody within 4 metres. The rock stays there, and nobody can shoot, cast or heal through it.",
            "Earthshaker: After 6 seconds, damages everybody who has no rock between him and them. Whoever is hit takes 35% more damage for 50 seconds. All rocks break. Cannot be interrupted.",
            "Pummel: Winds up for 2.6 seconds, then hits the tank very hard. Cannot be interrupted. Leaves a bleed until healed above 90%. Cannot be dispelled.",
        ],
        Phases = [new(0.75f, "Gorrum raises both fists!"), new(0.3f, "Gorrum stands up!") { Turns = true }],
        EnrageAt = 145f,
        Hardnesses = [1f, 2.9f, 3.9f],
        Harder = b => b.Change("earthshaker", "Heroic, Earthshaker: Comes after 4.6 seconds instead of 6.", a => a with { Spell = a.Spell with { CastTime = 4.6f } }),
        Asks = false,
        Tuning = TunedForFive(1.86f, 1.7f, 1.058f, 2.3f),
        VeteranTuning = TunedForFive(2.4f, 3.8f, 1.058f, 3.18f),
        Drops = new(["Slab That Held", "Unfinished Statue's Arm", "Chipped Obsidian", "Quarry Longbow", "Dowsing Branch"], ["Slate Breastplate", "Quarryman's Jerkin", "Dust-White Robes"],
            ["Rubble Greaves", "Sure-Foot Leathers", "Leggings of the Deep Vein"], ["Ring He Could Not Chew", "Band of Fool's Gold"],
            [("Finger Bone, Still Pointing", Quirk.Steady), ("Gorrum's Second Breakfast", Quirk.HealingDefense)]),
    };

    /// <summary>One quake hurts. Two in a row are what kills.</summary>
    private static AuraDef Rattled => new("rattled", "Rattled", Physical, 50f) { Harmful = true, MaxStacks = 3, DamageTaken = 1.35f };

    private static BossAbility RockThrow(float first, float every) => new(new("rock_throw", "Rock Throw", Physical, 1.8f), first, every)
    {
        Holds = 8f,
        OnFinish = [new Zone("rock_throw", "Rock Throw", Physical, HazardShape.Circle, 4.2f) { Delay = 3f, Damage = 30f, Rock = true }],
    };

    private static BossAbility Earthshaker(float first, float every) => new(new("earthshaker", "Earthshaker", Physical, 6f), first, every)
    {
        Holds = 5f, OnStart = [new Shade("earthshaker", "Earthshaker", Physical, 26f) { Leaves = Rattled }],
    };

    private static BossAbility Pummel(float first, float every) => new(new("pummel", "Pummel", Physical, 2.6f) { Danger = Danger.TankHit }, first, every)
    {
        Target = TargetRule.CurrentTank, Holds = 8f, OnFinish = [new HitTarget("Pummel", Physical, 45f) { Aura = new("grievous_wound", "Grievous Wound", Physical, 3600f) { Harmful = true, Effect = Affliction.Wound, TickEvery = 2f, TickAmount = 1f } }],
    };
}
