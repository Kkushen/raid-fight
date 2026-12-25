namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>
/// The second boss teaches to switch. Her pups hunt one raider together until the tank gets hold of them. As long as
/// they live she hits harder and harder, so killing them cannot wait. The pounce is
/// Brannoch's boulder again, except that the boss comes with it and the tank has to fetch her back.
/// </summary>
public static class Ashka
{
    /// <summary>What makes leaving the pups to the tank a bad idea.</summary>
    private static readonly AuraDef Fury = new("mothers_fury", "Mother's Fury", Physical, 5.5f) { MaxStacks = 6, DamageDone = 1.25f };

    private static readonly EnemyDef Pup = new("pup", "Pup", 100f)
    {
        Speed = 3.6f, Reach = 1.8f, MeleeDamage = 7f, SwingEvery = 1.4f, Fixates = true, Hunts = true, Spurs = Fury,
    };

    public static readonly EncounterDef Boss = new("ashka", "Grenna, Pack Mother", "The high pass",
        new("ashka", "Grenna, Pack Mother", 2625f)
        {
            Speed = 4.2f, Reach = 3.4f, MeleeDamage = 10f, SwingEvery = 2.2f,
            Abilities =
            [
                Pounce(9f, 28f) with { UntilPhase = 0 },
                ThePack(8f, 40f) with { FromPhase = 1 },
                Pounce(26f, 40f) with { FromPhase = 1 },
                BloodScent with { FromPhase = 2 },
            ],
        })
    {
        Intro = "She hunts with her young. The pups come when she calls.",
        Story = "Trappers took one of Grenna's pups and sold it. She killed them, and then every caravan that used the pass. She had eleven before the twenty got there. She never asked anybody for anything.",
        Briefing =
        [
            "Pounce: a ring under somebody, then she lands on it. Call Dodge.",
            "From 75%, The Pack: her pups hunt one raider. Call Adds, so that your tank grabs them quickly, then send everybody at them. While they live, she gets stronger.",
            "From 30%, Blood Scent: she leaves the tank for whoever is hurt most. Call Brace, then order your tank to taunt her back.",
        ],
        Phases = [new(0.75f, "Grenna calls her pups!"), new(0.3f, "Grenna smells blood!") { Pace = 0.85f }],
        EnrageAt = 130f,
        Hardnesses = [1f, 3.25f, 4.3f],
        Harder = b => b.Change("the_pack", "Heroic, The Pack: three pups come instead of two.", a => a.Its<Summon>(s => s with { Count = new(3, 6, 10, 12) })),
        Asks = false,
        Teaches =
        [
            new("the_pack", "Something new: The Pack", "Her pups are coming. They hunt one of your raiders until the tank gets hold of them, and as long as they live she hits harder and harder. Warn your people, then send everybody at the pups until they are gone.", CallKind.Adds),
        ],
        Tuning = TunedForFive(1.72f, 3.35f, 1.13f, 2.48f),
        Drops = new(["Shield of the Old Alpha", "Alpha's Jawbone", "Milk Teeth", "Howling Bow", "Moonlit Antler"], ["Packleader's Hauberk", "Shed Winter Fur", "Howler's Mantle"],
            ["Wolfhide Greaves", "Long-Chase Leathers", "Leggings of the Quiet Den"], ["Ring of the Runt", "Band Cut from a Collar"],
            [("Paw Print in Amber", Quirk.Fleet), ("First Howl", Quirk.KillRush)]),
    };

    private static BossAbility Pounce(float first, float every) => new(new("pounce", "Pounce", Physical, 1.2f), first, every)
    {
        Holds = 9f,
        OnFinish = [new Zone("pounce", "Pounce", Physical, HazardShape.Circle, 4.2f) { Target = TargetRule.Nearby, Delay = 2.8f, Damage = 34f, Lands = true }],
    };

    private static BossAbility BloodScent => new(new("blood_scent", "Blood Scent", Physical, 1.6f), 17f, 40f)
    {
        Holds = 8.5f, OnFinish = [new Hunt(new("hunted", "Hunted", Physical, 9f) { Harmful = true })],
    };

    private static BossAbility ThePack(float first, float every) => new(new("the_pack", "The Pack", Physical, 2f), first, every)
    {
        Holds = 9f, OnFinish = [new Summon(Pup, new(2, 4, 7, 12))],
    };
}
