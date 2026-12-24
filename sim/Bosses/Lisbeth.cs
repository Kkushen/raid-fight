namespace RaidFight.Sim;

using static School;

/// <summary>
/// The sixth boss teaches left and right. A beam turns around her, one way or the other, and those who run on their own
/// run as often into it as away. Told which way, everybody walks around her ahead of it.
/// </summary>
public static class Lisbeth
{
    public static readonly EncounterDef Boss = new("lisbeth", "Lisbeth, Ferry Singer", "The river crossing", "crypt",
        new("lisbeth", "Lisbeth, Ferry Singer", "drowned_voice", 2625f)
        {
            Speed = 3f, Reach = 3.2f, MeleeDamage = 10.5f, SwingEvery = 1.8f,
            Abilities =
            [
                Grasp(9f, 23f) with { UntilPhase = 0 },
                SweepingLight(9.2f, 42f) with { FromPhase = 1, UntilPhase = 1 },
                Grasp(29f, 42f) with { FromPhase = 1, UntilPhase = 1 },
                LastNote(9.2f, 56f) with { FromPhase = 2 },
                SweepingLight(22f, 56f) with { FromPhase = 2 },
                Grasp(42f, 56f) with { FromPhase = 2 },
            ],
        })
    {
        Intro = "She drowned with the ferry. People still hear her.",
        Story = "Lisbeth sang on the river ferry until it sank with forty people on board. She came back up, and the others did not. Boats that follow her lantern at night are found empty.",
        Briefing =
        [
            "Grasp: a thread pulls one raider to her. Call Kick, then interrupt her before they arrive.",
            "From 75%, Sweeping Light: a beam turns around her. Call Dodge, look which way it turns, then send everybody left or right, ahead of it.",
            "From 40%, Last Note: her voice hits everybody. Call Brace.",
        ],
        Phases = [new(0.75f, "Lisbeth lights her lantern!"), new(0.4f, "Lisbeth begins to sing!")],
        EnrageAt = 123f,
        Hardnesses = [1f, 2.4f, 3.3f],
        Harder = b => b.Change("sweeping_light", "Heroic, Sweeping Light: the beam turns faster.", a => a.Its<Zone>(z => z with { TurnRate = 0.6f })),
        Asks = false,
        Teaches =
        [
            new("sweeping_light", "Something new: Sweeping Light", "A beam of light will turn around her. Warn them, then look at the arrow and send everybody the same way, left or right. They will walk around her, ahead of the light.", CallKind.Dodge),
        ],
        Tuning = ForFive.Tuned(2.9f, 2.65f, 0.95f, 2.25f),
    };

    private static AuraDef Dazzled => new("dazzled", "Dazzled", Holy, 60f) { Harmful = true, MaxStacks = 3, DamageTaken = 1.35f };

    private static BossAbility SweepingLight(float first, float every) => new(new("sweeping_light", "Sweeping Light", Holy, 1.4f), first, every)
    {
        Holds = 12f,
        OnFinish = [new Zone("sweeping_light", "Sweeping Light", Holy, HazardShape.Line, 45f)
        {
            Place = Place.OnCaster, HalfWidth = 1.1f, TurnRate = 0.5f, Delay = 3f, Lasts = 8f, Damage = 32f, Dazzles = true, Leaves = Dazzled,
        }],
    };

    private static BossAbility Grasp(float first, float every) => new(new("grasp", "Grasp", Frost, 5.5f) { Interruptible = true }, first, every)
    {
        Target = TargetRule.RandomNonTank, Drags = 1.8f, Holds = 6f, OnFinish = [new HitTarget("Grasp", Frost, 32f)],
    };

    private static BossAbility LastNote(float first, float every) => new(new("last_note", "Last Note", Frost, 4f) { Danger = Danger.RaidHit }, first, every)
    {
        Holds = 9f, OnFinish = [new HitRaid("Last Note", Frost, 22f)],
    };

    internal static readonly Loot.Set Drops = new("lisbeth", ["Shipwreck Shield", "Anchor Splinter", "Glass Fishing Knives", "Harpoon Bow", "Staff of the Last Boat"], ["Barnacle Plate", "Drowned Sailor's Coat", "Gown of Still Water"],
        ["Diver's Leaden Greaves", "Saltstiff Leathers", "Tideline Leggings"], ["Ring of the Front Row", "Pearl She Cried"],
        [("Note Nobody Heard", Quirk.QuickKick), ("Bottled Encore", Quirk.HealingDefense)]);
}
