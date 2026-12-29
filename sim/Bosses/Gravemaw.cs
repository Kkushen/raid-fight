namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>Fill the graves, silence the callers, brace for the crusher.</summary>
public static class Gravemaw
{
    private static readonly EnemyDef Boneling = new("boneling", "Boneling", 65f)
    {
        Speed = 3.1f, MeleeDamage = 5.5f, Fixates = true,
    };

    private static readonly EnemyDef Gravecaller = new("gravecaller", "Gravecaller", 98f)
    {
        Speed = 2.4f, MeleeDamage = 4f,
        Abilities =
        [
            new(new("dark_mending", "Dark Mending", Shadow, 3.4f) { Interruptible = true }, 6f, 9f)
            {
                OnFinish = [new MendBoss(0.025f, "Dark Mending")],
            },
        ],
    };

    private static readonly AuraDef Crushed = new("crushed", "Crushed Armor", Physical, 28f) { Harmful = true, DamageTaken = 1.6f }; // nobody takes two in a row

    private static readonly Zone Graves = new("grave_pact", "Grave Pact", Shadow, HazardShape.Circle, 3f)
    {
        Place = Place.Open, Count = new(1, 2, 3, 5), Delay = 6f, Damage = 52f, MissDamage = 30f, Soak = true, SoakNeeded = new(2, 2, 3, 4), Rises = Boneling,
    };

    public static readonly EncounterDef Boss = new("gravemaw", "Barrow, Dead of Hollow Hill", "The plague pits of Hollow Hill",
        new("gravemaw", "Barrow, Dead of Hollow Hill", 2620f)
        {
            Speed = 2.6f, Reach = 5f, MeleeDamage = 15.5f, SwingEvery = 2.3f,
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
                new(new("grave_pact", "Grave Pact", Shadow, 1.2f), 22f, 27f) { UntilPhase = 0, OnFinish = [Graves] },
                new(new("grave_pact", "Grave Pact", Shadow, 1.2f), 5f, 27f)
                {
                    FromPhase = 1,
                    OnFinish = [Graves with { Sprouts = new("open_grave", "Open Grave", Shadow, HazardShape.Circle, 3f) { Delay = 2.3f, Lasts = 40f, Damage = 12f, Burn = 10f } }],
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
        Story = "The plague filled the pits at Hollow Hill, and nobody buried the dead properly. They got up as one body and took the living from the farms. The twenty buried him properly. It took a lot of shovels.",
        Briefing =
        [
            "Bonecrusher: Winds up for 2.6 seconds, then nearly kills the tank, who takes 60% more damage for 28 seconds. With only one tank it is 20% for 10 seconds. Cannot be interrupted.",
            "Grave Pact: Opens several graves around him. After 6 seconds, the damage of each is split between those who stand in it. Each one with too few inside damages the whole raid, and a Boneling climbs out.",
            "Open Grave [Area]: Below 50%, no grave closes any more. 2 seconds after a pact, the ground in it starts to damage whoever stands there, for 40 seconds.",
            "Raise Dead: Calls Bonelings and Gravecallers from the edge of the pit.",
            "Bonelings [Summon]: Each one chases a random raider until that raider is dead. Tanks cannot taunt them.",
            "Dark Mending [Cast, Heal]: Every 9 seconds, all living Gravecallers together heal Barrow for 2.5% of his health.",
            "Bone Spikes: Shoot up under several random raiders after 2 seconds. Damages everybody within 3 metres of the spot.",
            "Grave Wind: Damages the whole raid every 6 seconds. Cannot be avoided.",
        ],
        Phases =
        [
            new(0.5f, "The floor gives up its dead!") { Turns = true, Pace = 0.9f },
            new(0.2f, "Barrow begins to come apart!") { Pace = 0.75f },
        ],
        EnrageAt = 215f,
        Hardnesses = [1f, 3f, 3.9f],
        Tuning = [new(1.44f, 1.8f, 0.85f, 0.68f), new(8.475f, 2.376f, 2.726f, 2.2f), new(6.59f, 1.67f, 0.85f, 1.5f), new(12.53f, 1.67f, 0.85f, 1.5f)],
        Drops = new(["Coffin-Lid Shield", "Bonecrusher", "Last Rites", "Sinew Bow", "Femur of Command"], ["Ossuary Plate", "Graverobber's Coat", "Burial Finery"],
            ["Gravedigger's Greaves", "Quiet-Step Leathers", "Mourner's Skirts"], ["Bone-Button Ring", "Widow's Band"],
            [("Pebble That Said No", Quirk.CheatDeath), ("Borrowed Heartbeat", Quirk.HealingDefense)]),
    };
}
