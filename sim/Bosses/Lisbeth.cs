namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>
/// The sixth boss teaches left and right. A beam turns around her, one way or the other, and those who run on their own
/// run as often into it as away. Told which way, everybody walks around her ahead of it.
/// </summary>
public static class Lisbeth
{
    public static readonly EncounterDef Boss = new("lisbeth", "Lisbeth, Ferry Singer", "The river crossing",
        new("lisbeth", "Lisbeth, Ferry Singer", 2625f)
        {
            Speed = 3f, Reach = 3.2f, MeleeDamage = 10.5f, SwingEvery = 1.8f,
            Abilities =
            [
                Grasp(9f, 23f) with { UntilPhase = 0 },
                SweepingLight(9.2f, 42f) with { FromPhase = 1, UntilPhase = 1 },
                Grasp(29f, 42f) with { FromPhase = 1, UntilPhase = 1 },
                LastNote(9.2f, 56f) with { FromPhase = 2 },
                SweepingLight(22f, 56f, back: 2.5f) with { FromPhase = 2 },
                Grasp(42f, 56f) with { FromPhase = 2 },
            ],
        })
    {
        Intro = "She drowned with the ferry. People still hear her.",
        Story = "Lisbeth sang on the river ferry until it sank with forty people on board. She asked to be heard again. Boats that followed her lantern at night were found empty. The twenty came by daylight.",
        Briefing =
        [
            "Grasp: Pulls a random raider towards her for 5.5 seconds. They cannot move or cast meanwhile, and take heavy damage at the end. Corruption halves healing received for 10s or until dispelled.",
            "Sweeping Light: A beam as long as the arena turns around her for 8 seconds, left or right at random. It damages whoever it passes, and they take 35% more damage for 60 seconds. Below 40%, it turns back after 2.5 seconds and moves 40% faster from then on.",
            "Last Note: After 4 seconds, her voice damages the whole raid. Cannot be interrupted.",
        ],
        Phases = [new(0.75f, "Lisbeth lights her lantern!"), new(0.4f, "Lisbeth begins to sing!") { Turns = true }],
        EnrageAt = 123f,
        Hardnesses = [1f, 2.4f, 3.3f],
        Harder = b => b.Change("sweeping_light", "Heroic, Sweeping Light: The beam turns 20% faster.", a => a.Its<Zone>(z => z with { TurnRate = 0.6f })),
        Asks = false,
        Tuning = TunedForFive(2.45f, 2.56f, 0.855f, 2.07f),
        VeteranTuning = TunedForFive(2.494f, 2.491f, 0.855f, 2.025f),
        Drops = new(["Shipwreck Shield", "Anchor Splinter", "Glass Fishing Knives", "Harpoon Bow", "Staff of the Last Boat"], ["Barnacle Plate", "Drowned Sailor's Coat", "Gown of Still Water"],
            ["Diver's Leaden Greaves", "Saltstiff Leathers", "Tideline Leggings"], ["Ring of the Front Row", "Pearl She Cried"],
            [("Note Nobody Heard", Quirk.QuickKick), ("Bottled Encore", Quirk.HealingDefense)]),
    };

    private static AuraDef Dazzled => new("dazzled", "Dazzled", Holy, 60f) { Harmful = true, MaxStacks = 3, DamageTaken = 1.35f };

    private static BossAbility SweepingLight(float first, float every, float back = 0f) => new(new("sweeping_light", "Sweeping Light", Holy, 1.4f), first, every)
    {
        Holds = 12f,
        OnFinish = [new Zone("sweeping_light", "Sweeping Light", Holy, HazardShape.Line, 45f)
        {
            Place = Place.OnCaster, HalfWidth = 1.1f, TurnRate = 0.5f, Delay = 3f, Lasts = 8f, Damage = 32f, TurnsBack = back, Dazzles = true, Leaves = Dazzled,
        }],
    };

    private static BossAbility Grasp(float first, float every) => new(new("grasp", "Grasp", Frost, 5.5f) { Interruptible = true }, first, every)
    {
        Target = TargetRule.RandomNonTank, Drags = 1.8f, Holds = 6f, OnFinish = [new HitTarget("Grasp", Frost, 32f) { Aura = new("corruption", "Corruption", Frost, 10f) { Harmful = true, Cleansable = true, Effect = Affliction.Corruption } }],
    };

    private static BossAbility LastNote(float first, float every) => new(new("last_note", "Last Note", Frost, 4f) { Danger = Danger.RaidHit }, first, every)
    {
        Holds = 9f, OnFinish = [new HitRaid("Last Note", Frost, 22f)],
    };
}
