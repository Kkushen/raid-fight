namespace RaidFight.Sim;

using static School;

/// <summary>
/// The fifth boss teaches the opposite of the fourth: to stand together. She comes down on one raider, and what would
/// kill one is bearable for five. While she is in the air even the tank is free to come.
/// </summary>
public static class Ordane
{
    public static readonly EncounterDef Boss = new("ordane", "Ordane, the Last Temple Guard", "Nobody Told Her", "storm",
        new("ordane", "Ordane, the Last Temple Guard", "temple_guard", 2625f)
        {
            Speed = 3.2f, Reach = 3.4f, MeleeDamage = 11f, SwingEvery = 2f, Scale = 1.05f,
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
        Intro = "The temple fell long ago. Nobody told her.",
        Story = "Ordane swore to hold the temple until the last prayer was said. The priests ran, the roof came down, and the last prayer was interrupted. So she holds. Pilgrims, looters and rescuers all look the same to her: people without an appointment. She fights by the old rules and expects you to know them.",
        Briefing =
        [
            "Halo: light hits everybody. Call Brace.",
            "From 75%, Judgement: she comes down on one raider. Call Gather, then Stack on the marked one.",
            "From 40%, Holy Ground burns around her. Call Dodge, or tell them to get out.",
        ],
        Phases = [new(0.75f, "Ordane spreads her wings!"), new(0.4f, "The temple floor begins to glow!")],
        EnrageAt = 420f,
        Hardnesses = [1f, 1.15f, 1.22f],
        Asks = false,
        Teaches =
        [
            new("judgement", "Something new: Judgement", "She flies up and comes down on one raider. That would kill one, but five can share it. Warn them, then stack everybody on the marked raider until she has landed.", CallKind.Gather),
        ],
        Tuning = ForFive.Tuned(2.2f, 2.63f, 1f, 2.3f),
    };

    private static BossAbility Judgement(float first, float every) => new(new("judgement", "Judgement", Holy, 1.2f), first, every)
    {
        Holds = 9f,
        OnFinish = [new Zone("judgement", "Judgement", Holy, HazardShape.Circle, 4.2f)
        {
            Place = Place.Carried, Delay = 6f, Damage = 78f, MissDamage = 22f, Soak = true, SoakNeeded = new(5, 8, 15, 30), Lands = true,
            Mark = new("judged", "Judged", Holy, 6f) { Harmful = true },
        }],
    };

    private static BossAbility Halo(float first, float every) => new(new("halo", "Halo", Holy, 4f) { Danger = Danger.RaidHit }, first, every)
    {
        Holds = 9f, OnFinish = [new HitRaid("Halo", Holy, 22f)],
    };

    private static BossAbility HolyGround(float first, float every) => new(new("holy_ground", "Holy Ground", Holy, 1.4f), first, every)
    {
        Holds = 10f,
        OnFinish = [new Zone("holy_ground", "Holy Ground", Holy, HazardShape.Circle, 7.5f) { Place = Place.OnCaster, Delay = 3f, Lasts = 6f, Damage = 16f, Burn = 6f }],
    };

    internal static readonly Loot.Set Drops = new("ordane", ["Temple Door Shield", "Verdict", "Candle Snuffers", "Bow of the Last Vigil", "Staff of the Empty Hall"], ["Temple Guard's Cuirass", "Pilgrim's Coat", "Choir Robes for One"],
        ["Kneeler's Greaves", "Processional Leathers", "Vigil Leggings"], ["Halo, Slightly Bent", "Ring of the Closed Door"],
        [("Feather That Never Fell", Quirk.Fleet), ("Prayer Nobody Answered", Quirk.Unshaken)]);
}
