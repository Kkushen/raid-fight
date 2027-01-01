namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>
/// The fifth boss teaches the opposite of the fourth: to stand together. She comes down on one raider, and what would
/// kill one is bearable for five. While she is in the air even the tank is free to come.
/// </summary>
public static class Ordane
{
    public static readonly EncounterDef Boss = new("ordane", "Aldith, Temple Guard", "The ruined temple",
        new("ordane", "Aldith, Temple Guard", 2625f)
        {
            Speed = 3.2f, Reach = 3.4f, MeleeDamage = 11f, SwingEvery = 2f,
            Abilities =
            [
                Halo(9f, 24f) with { UntilPhase = 0 },
                Judgement(7f, 38f) with { FromPhase = 1, UntilPhase = 1 },
                Halo(25f, 38f) with { FromPhase = 1, UntilPhase = 1 },
                HolyGround(6f, 54f) with { FromPhase = 2 },
                Judgement(22f, 54f) with { FromPhase = 2 },
                Halo(39f, 54f) with { FromPhase = 2 },
            ],
        })
    {
        Intro = "She holds the temple alone, and lets nobody in.",
        Story = "The priests ran when the temple burned. Aldith asked for the strength to hold it alone, and then she never stopped. She killed looters and pilgrims alike. The twenty knocked first. It didn't help.",
        Briefing =
        [
            "Halo: After 4 seconds, light damages the whole raid. Cannot be interrupted. Unstable Magic hurts one non-tank every 2s for 12s. Dispelling damages allies within 6m.",
            "Judgement: Marks a random raider, follows them, and comes down on them 6 seconds later. The damage is split between everybody within 4 metres. With fewer than four inside, the whole raid takes damage on top.",
            "Holy Ground: The floor within 7 metres of her glows. After 3 seconds it damages everybody inside, and then it burns for 6 seconds.",
        ],
        Phases = [new(0.75f, "Aldith spreads her wings!"), new(0.4f, "The temple floor begins to glow!") { Turns = true }],
        EnrageAt = 135f,
        Hardnesses = [1f, 2.2f, 2.6f],
        Harder = b => b.Change("judgement", "Heroic, Judgement: Takes all five to share it instead of four.", a => a.Its<Zone>(z => z with { SoakNeeded = new(5, 10, 18, 34) })),
        Asks = false,
        Tuning = TunedForFive(2.25f, 3.18f, 1.1f, 2.5f),
        VeteranTuning = TunedForFive(2.39f, 3.1f, 1.1f, 2.57f),
        Drops = new(["Temple Door Shield", "Verdict", "Candle Snuffers", "Bow of the Last Vigil", "Staff of the Empty Hall"], ["Temple Guard's Cuirass", "Pilgrim's Coat", "Choir Robes for One"],
            ["Kneeler's Greaves", "Processional Leathers", "Vigil Leggings"], ["Halo, Slightly Bent", "Ring of the Closed Door"],
            [("Feather That Never Fell", Quirk.Swift), ("Prayer Nobody Answered", Quirk.Steady)]),
    };

    private static BossAbility Judgement(float first, float every) => new(new("judgement", "Judgement", Holy, 1.2f), first, every)
    {
        Holds = 9f,
        OnFinish = [new Zone("judgement", "Judgement", Holy, HazardShape.Circle, 4.2f)
        {
            Place = Place.Carried, Delay = 6f, Damage = 78f, MissDamage = 22f, Soak = true, SoakNeeded = new(4, 8, 15, 30), Lands = true,
            Mark = new("judged", "Judged", Holy, 6f) { Harmful = true },
        }],
    };

    private static BossAbility Halo(float first, float every) => new(new("halo", "Halo", Holy, 4f) { Danger = Danger.RaidHit }, first, every)
    {
        Holds = 9f, OnFinish = [new HitRaid("Halo", Holy, 21f), new Afflict(new("unstable_magic", "Unstable Magic", Holy, 12f) { Harmful = true, Cleansable = true, Effect = Affliction.Unstable, TickEvery = 2f, TickAmount = 2f })],
    };

    private static BossAbility HolyGround(float first, float every) => new(new("holy_ground", "Holy Ground", Holy, 1.4f), first, every)
    {
        Holds = 10f,
        OnFinish = [new Zone("holy_ground", "Holy Ground", Holy, HazardShape.Circle, 7.5f) { Place = Place.OnCaster, Delay = 3f, Lasts = 6f, Damage = 16f, Burn = 6f }],
    };
}
