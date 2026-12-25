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
            "Rock Throw: a rock lands on somebody and stays there. Call Dodge. Nobody can shoot or heal through a rock.",
            "From 75%, Earthshaker: only the space behind a rock is safe. Call Gather, then send everybody behind the same one. The quake breaks them.",
            "From 30%, Pummel: he stands up and beats the tank. Call Brace.",
        ],
        Phases = [new(0.75f, "Gorrum raises both fists!"), new(0.3f, "Gorrum stands up!")],
        EnrageAt = 145f,
        Hardnesses = [1f, 2.9f, 3.9f],
        Harder = b => b.Change("earthshaker", "Heroic, Earthshaker: it comes much sooner after he raises his fists. Call Gather in time.", a => a with { Spell = a.Spell with { CastTime = 4.6f } }),
        Asks = false,
        Teaches =
        [
            new("earthshaker", "Something new: Earthshaker", "He is about to shake the whole floor. The rocks he threw are still lying there, and behind one of them nothing can hit you. Get everybody behind the same rock, the tank too.", CallKind.Gather),
        ],
        Tuning = TunedForFive(2.41f, 4.04f, 1.15f, 3.57f),
        Drops = new(["Slab That Held", "Unfinished Statue's Arm", "Chipped Obsidian", "Quarry Longbow", "Dowsing Branch"], ["Slate Breastplate", "Quarryman's Jerkin", "Dust-White Robes"],
            ["Rubble Greaves", "Sure-Foot Leathers", "Leggings of the Deep Vein"], ["Ring He Could Not Chew", "Band of Fool's Gold"],
            [("Finger Bone, Still Pointing", Quirk.KillRush), ("Gorrum's Second Breakfast", Quirk.HealingDefense)]),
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
        Target = TargetRule.CurrentTank, Holds = 8f, OnFinish = [new HitTarget("Pummel", Physical, 45f)],
    };
}
