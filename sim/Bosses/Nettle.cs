namespace RaidFight.Sim;

using static School;

/// <summary>
/// The fourth boss teaches to spread. Five people rarely stand close, so her vines see to it first. Her seeds do little to the one who carries them and a lot to whoever stands
/// close. Kick and Dodge come back.
/// </summary>
public static class Nettle
{
    public static readonly EncounterDef Boss = new("nettle", "Nettle, Queen of the Mire", "Everything Grows Here", "crypt",
        new("nettle", "Nettle, Queen of the Mire", "mire_queen", 2625f)
        {
            Speed = 3.4f, Reach = 3.2f, MeleeDamage = 10f, SwingEvery = 1.9f,
            Abilities =
            [
                Brew(9f, 22f) with { UntilPhase = 0 },
                Seeds(7f, 38f) with { FromPhase = 1, UntilPhase = 1 },
                Brew(24f, 38f) with { FromPhase = 1, UntilPhase = 1 },
                Leap(6f, 52f) with { FromPhase = 2 },
                Seeds(19f, 52f) with { FromPhase = 2 },
                Brew(37f, 52f) with { FromPhase = 2 },
            ],
        })
    {
        Intro = "Everything grows here. Especially on you.",
        Story = "The village by the mire asked its herb woman for a harvest that would never fail. Nettle kept her word. The wheat came through the floors, then through the beds, then through the villagers. She is proud of them all and waters them daily. She would love to show you where you could stand.",
        Briefing =
        [
            "Bitter Brew heals her. Call Kick, then interrupt her.",
            "From 75%, Spore Seeds: vines drag everybody into one heap, and two carry a seed that bursts. Call Dodge, then Spread.",
            "Spore Rot stays on whoever stood too close to a seed. Order a dispel.",
            "From 45%, Bog Leap: a ring under somebody, then she lands on it. Call Dodge.",
        ],
        Phases = [new(0.75f, "Nettle opens her seed pods!"), new(0.45f, "Nettle leaves the mire!")],
        EnrageAt = 420f,
        Hardnesses = [1f, 1.15f, 1.22f],
        Asks = false,
        Teaches =
        [
            new("spore_seeds", "Something new: Spore Seeds", "Her vines drag everybody into one heap, and two of them carry a seed. When it bursts, everybody close by is hit. Warn them, and as soon as you see the rings, spread them out.", CallKind.Dodge),
        ],
        Tuning = ForFive.Tuned(2.2f, 2.4f, 1f, 2.4f),
    };

    /// <summary>For everybody who stood too close. The carrier only takes the burst.</summary>
    private static AuraDef Rot => new("spore_rot", "Spore Rot", Nature, 24f) { Harmful = true, Cleansable = true, MaxStacks = 4, TickEvery = 2f, TickAmount = 5f };

    private static BossAbility Seeds(float first, float every) => new(new("spore_seeds", "Spore Seeds", Nature, 1.6f), first, every)
    {
        Holds = 10f,
        OnFinish = [new Vines("Vines", Nature, 6f), new Zone("spore_seeds", "Spore Seeds", Nature, HazardShape.Circle, 4.2f)
        {
            Place = Place.Carried, Count = new(2, 4, 6, 10), Delay = 5.5f, Damage = 20f, Mark = new("spore_seed", "Spore Seed", Nature, 5f) { Harmful = true }, Leaves = Rot,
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

    internal static readonly Loot.Set Drops = new("nettle", ["Barkwall Shield", "Root That Bit Back", "Reed-Thin Blades", "Willow Recurve", "Staff of Slow Rot"], ["Barkmail Hauberk", "Mudlark's Coat", "Robes of Wet Moss"],
        ["Stilts of the Mire", "Leech-Proof Leathers", "Fen-Walker Leggings"], ["Ring of Clinging Ivy", "Toadstool Signet"],
        [("Last Sip of the Brew", Quirk.Vampiric), ("Seed That Never Burst", Quirk.QuickDefense)]);
}
