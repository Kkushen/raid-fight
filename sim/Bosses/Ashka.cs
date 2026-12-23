namespace RaidFight.Sim;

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

    private static readonly EnemyDef Pup = new("pup", "Pup", "wolf_pup", 100f)
    {
        Speed = 3.6f, Reach = 1.8f, MeleeDamage = 7f, SwingEvery = 1.4f, Scale = 0.5f, Fixates = true, Hunts = true, Spurs = Fury,
    };

    public static readonly EncounterDef Boss = new("ashka", "Ashka, Mother of the Pack", "She Has Lost Count of Yours", "frost",
        new("ashka", "Ashka, Mother of the Pack", "wolf", 2625f)
        {
            Speed = 4.2f, Reach = 3.4f, MeleeDamage = 10f, SwingEvery = 2.2f, Scale = 1.1f,
            Abilities =
            [
                Pounce(9f, 28f) with { UntilPhase = 0 },
                ThePack(8f, 40f) with { FromPhase = 1 },
                Pounce(26f, 40f) with { FromPhase = 1 },
            ],
        })
    {
        Intro = "She has never lost a child. She has lost count of yours.",
        Story = "Hunters took one of Ashka's pups for a rich man's garden. They found the garden the next morning, and the rich man in several places. Since then no caravan crosses the pass after dark. She does not hunt for food. She counts her young every night, and as long as one is missing she keeps looking.",
        Briefing =
        [
            "Pounce: a ring under somebody, then she lands on it. Call Dodge.",
            "From 75%, The Pack: her pups hunt one raider. Call Adds, so that your tank grabs them quickly, then send everybody at them. While they live, she gets stronger.",
        ],
        Phases = [new(0.75f, "Ashka calls her pups!"), new(0.3f, "Ashka smells blood!") { Pace = 0.85f }],
        EnrageAt = 420f,
        Hardnesses = [1f, 1.15f, 1.22f],
        Asks = false,
        Teaches =
        [
            new("the_pack", "Something new: The Pack", "Her pups are coming. They hunt one of your raiders until the tank gets hold of them, and as long as they live she hits harder and harder. Warn your people, then send everybody at the pups until they are gone.", CallKind.Adds),
        ],
        Tuning = ForFive.Tuned(2.2f, 3f, 1f, 2.15f),
    };

    private static BossAbility Pounce(float first, float every) => new(new("pounce", "Pounce", Physical, 1.2f), first, every)
    {
        Holds = 9f,
        OnFinish = [new Zone("pounce", "Pounce", Physical, HazardShape.Circle, 4.2f) { Target = TargetRule.Nearby, Delay = 2.8f, Damage = 34f, Lands = true }],
    };

    private static BossAbility ThePack(float first, float every) => new(new("the_pack", "The Pack", Physical, 2f), first, every)
    {
        Holds = 9f, OnFinish = [new Summon(Pup, new(2, 4, 7, 12))],
    };

    internal static readonly Loot.Set Drops = new("ashka", ["Shield of the Old Alpha", "Alpha's Jawbone", "Milk Teeth", "Howling Bow", "Moonlit Antler"], ["Packleader's Hauberk", "Shed Winter Fur", "Howler's Mantle"],
        ["Wolfhide Greaves", "Long-Chase Leathers", "Leggings of the Quiet Den"], ["Ring of the Runt", "Band Cut from a Collar"],
        [("Paw Print in Amber", Quirk.Fleet), ("First Howl", Quirk.KillRush)]);
}
