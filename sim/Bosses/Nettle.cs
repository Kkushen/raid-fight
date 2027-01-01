namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>
/// The fourth boss teaches to spread. Five people rarely stand close, so her vines see to it first. Her seeds do little to the one who carries them and a lot to whoever stands
/// close. Kick and Dodge come back.
/// </summary>
public static class Nettle
{
    public static readonly EncounterDef Boss = new("nettle", "Nettle, Queen of the Mire", "The mire",
        new("nettle", "Nettle, Queen of the Mire", 2625f)
        {
            Speed = 3.4f, Reach = 3.2f, MeleeDamage = 10f, SwingEvery = 1.9f,
            Abilities =
            [
                Brew(9f, 22f) with { UntilPhase = 0 },
                Seeds(8f, 38f) with { FromPhase = 1, UntilPhase = 1 },
                Brew(24f, 38f) with { FromPhase = 1, UntilPhase = 1 },
                Leap(14f, 52f) with { FromPhase = 2 },
                Seeds(25f, 52f) with { FromPhase = 2 },
                Brew(42f, 52f) with { FromPhase = 2 },
            ],
        })
    {
        Intro = "Her roots are under the whole village.",
        Story = "Nettle was the herb woman of a village by the mire. The harvest failed, and she asked for fields that grow. They grew through the houses. The twenty needed three days to cut a path to her.",
        Briefing =
        [
            "Bitter Brew: After 5 seconds, she heals herself for 9% of her health.",
            "Spore Seeds: Vines drag everybody but the tank into one heap and hold them for up to 6 seconds. Two random raiders carry a seed that bursts after 5.5 seconds and damages everybody within 4 metres.",
            "Thorns [Area]: Grow where a seed bursts, for 40 seconds. Whoever stands in them takes damage.",
            "Spore Rot [Debuff]: Stays for 24 seconds on everybody hit by the seed of somebody else, and deals increasing poison damage every 2 seconds. Stacks up to 4 times. Can be dispelled.",
            "Bog Leap: Picks the spot where a random raider stands, and lands on it 3 seconds later. Damages everybody within 4 metres of it. She does not follow whoever walks away.",
        ],
        Phases = [new(0.75f, "Nettle opens her seed pods!"), new(0.45f, "Nettle leaves the mire!") { Turns = true }],
        EnrageAt = 164f,
        Hardnesses = [1f, 2.25f, 2.6f],
        Harder = b => b.Change("spore_seeds", "Heroic, Spore Seeds: Three raiders carry a seed instead of two.", a => a.Its<Zone>(z => z with { Count = new(3, 6, 9, 14) })),
        Asks = false,
        Tuning = TunedForFive(2.425f, 3.8f, 2f, 3.38f),
        VeteranTuning = TunedForFive(2.37f, 4.3f, 2.0f, 4.22f),
        Drops = new(["Barkwall Shield", "Root That Bit Back", "Reed-Thin Blades", "Willow Recurve", "Staff of Slow Rot"], ["Barkmail Hauberk", "Mudlark's Coat", "Robes of Wet Moss"],
            ["Stilts of the Mire", "Leech-Proof Leathers", "Fen-Walker Leggings"], ["Ring of Clinging Ivy", "Toadstool Signet"],
            [("Last Sip of the Brew", Quirk.Vampiric), ("Seed That Never Burst", Quirk.QuickDefense)]),
    };

    /// <summary>For everybody who stood too close. The carrier only takes the burst.</summary>
    private static AuraDef Rot => new("spore_rot", "Spore Rot", Nature, 24f) { Harmful = true, Cleansable = true, MaxStacks = 4, TickEvery = 2f, TickAmount = 3.25f, Effect = Affliction.Poison };

    private static Zone Thorns => new("thorns", "Thorns", Nature, HazardShape.Circle, 2.4f) { Delay = 1.2f, Lasts = 40f, Burn = 5f };

    private static BossAbility Seeds(float first, float every) => new(new("spore_seeds", "Spore Seeds", Nature, 1.6f), first, every)
    {
        Holds = 10f,
        OnFinish = [new Vines("Vines", Nature, 6f), new Zone("spore_seeds", "Spore Seeds", Nature, HazardShape.Circle, 4.2f)
        {
            Place = Place.Carried, Count = new(2, 4, 6, 10), Delay = 5.5f, Damage = 16f, Mark = new("spore_seed", "Spore Seed", Nature, 5f) { Harmful = true }, Leaves = Rot, Sprouts = Thorns,
        }],
    };

    private static BossAbility Brew(float first, float every) => new(new("bitter_brew", "Bitter Brew", Nature, 5f) { Interruptible = true }, first, every)
    {
        Holds = 7f, OnFinish = [new MendBoss(0.09f, "Bitter Brew")],
    };

    private static BossAbility Leap(float first, float every) => new(new("bog_leap", "Bog Leap", Nature, 1.2f), first, every)
    {
        Holds = 9f,
        OnFinish = [new Zone("bog_leap", "Bog Leap", Nature, HazardShape.Circle, 4.2f) { Delay = 2.8f, Damage = 30f, Lands = true }],
    };
}
