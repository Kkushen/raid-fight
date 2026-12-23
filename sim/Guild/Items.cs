namespace RaidFight.Sim;

public enum Slot { Weapon, Upper, Lower, Ring, Trinket }
public enum Quality { Common, Uncommon, Rare, Epic, Legendary }

/// <summary>What an item makes stronger. Every class lives off exactly one of them; rings and trinkets serve everybody.</summary>
public enum MainStat { Any, Strength, Agility, Intellect }

/// <summary>What some items give on top. Crit and toughness count in percent; one spirit is one more mana a minute.</summary>
public enum Bonus { None, Crit, Toughness, Spirit }

/// <summary>What all bonuses on a raider add up to.</summary>
public readonly record struct Stats(int Crit, int Toughness, int Spirit)
{
    /// <summary>What spirit adds to the mana that comes back by itself. For the rules of mana.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public float ManaPerSecond => Spirit / 60f;
}

/// <summary>
/// A piece of gear. One level is one point of its main stat: one percent more damage, healing and health.
/// Some items add a bonus, and a trinket carries a reflex.
/// </summary>
public sealed record Item(string Id, string Name, Slot Slot, Quality Quality, int Level, MainStat Main)
{
    public Bonus Bonus { get; init; }
    public int Amount { get; init; }              // of the bonus
    public Quirk Boon { get; init; }
    public string From { get; init; } = "";

    public bool Suits(MainStat main) => Main == MainStat.Any || Main == main;
}

/// <summary>What bosses carry. Every boss has its own names; level follows boss and difficulty.</summary>
public static class Loot
{
    // ---- the numbers to tune --------------------------------------------------------------------------

    private const float PowerPerLevel = 0.01f;    // damage, healing and health for one level of one item
    private const float BonusChance = 0.5f;       // weapons and armour; rings always have a bonus, trinkets never
    private const int WorthOfBoon = 4;            // against power, which counts 2 a level. Only for judging who gains most

    /// <summary>What one item from this boss gives. The first four steps of a new guild are 1, 2, 3 and 4.</summary>
    public static int LevelOf(EncounterDef boss) =>
        boss.Id == Encounters.Brannoch.Id ? 1 + (int)boss.Difficulty : 3 + Array.FindIndex(Encounters.All, e => e.Id == boss.Id) + 3 * (int)boss.Difficulty;

    /// <summary>2% on the first items, 6% on the very last.</summary>
    private static int BonusOf(int level) => 2 + level / 3;

    /// <summary>The one main stat a class uses.</summary>
    public static MainStat MainOf(string classId, Role role) => classId switch
    {
        "reaver" => MainStat.Strength,
        "ranger" or "wolfcaller" => MainStat.Agility,
        _ => role switch { Role.Tank => MainStat.Strength, Role.Melee => MainStat.Agility, _ => MainStat.Intellect },
    };

    /// <summary>The bonus a class gets most out of. Everybody can use the others too, this only decides who is said to gain most.</summary>
    public static Bonus Favourite(string classId, Role role) => classId switch
    {
        "painbearer" => Bonus.Toughness,
        "wildkeeper" or "wardsinger" or "hexweaver" => Bonus.Spirit,
        _ => role == Role.Tank ? Bonus.Toughness : Bonus.Crit,
    };

    /// <summary>What bosses drop. Spirit joins as soon as spells cost mana: until then it would do nothing.</summary>
    private static readonly Bonus[] Dropping = [Bonus.Crit, Bonus.Toughness];

    /// <summary>How much an item is worth to somebody, for comparing two of them.</summary>
    public static int Worth(Item i, Member to) =>
        2 * i.Level + (i.Bonus == Bonus.None ? 0 : i.Bonus == Favourite(to.Def.Class, to.Role) ? 2 * i.Amount : i.Amount) + (i.Boon != Quirk.None ? WorthOfBoon : 0);

    // ---------------------------------------------------------------------------------------------------

    /// <summary>Weapons, upper and lower armour each come for strength, agility and intellect, in this order.</summary>
    private sealed record Set(string Boss, string[] Weapons, string[] Uppers, string[] Lowers, string[] Rings, (string Name, Quirk Boon)[] Trinkets);

    private static readonly Set[] Sets =
    [
        new("brannoch", ["Splintered Crossbar", "Hinge-Iron Edge", "Branch from the Broken Gate"], ["Gatekeeper's Breastplate", "Doorman's Leathers", "Vest of Patched Banners"],
            ["Boots That Held the Door", "Climber's Breeches", "Leggings of the Long Walk"], ["Door Knocker Ring", "Band of the First Watch"],
            [("Last Nail of the Gate", Quirk.CheatDeath), ("Brannoch's Lost Voice", Quirk.QuickKick)]),
        new("morvane", ["Gatebreaker", "Morvane's Claw", "Smouldering Branch"], ["Ashbound Breastplate", "Sootstalker Jerkin", "Scorched Vestments"],
            ["Slagwalker Greaves", "Coalrunner Leathers", "Emberthread Leggings"], ["Cinderwatch Signet", "Ring of Falling Sparks"],
            [("Still-Warm Cinder", Quirk.Vampiric), ("Ember of Second Chances", Quirk.CheatDeath)]),
        new("ysolde", ["Shatterline", "Icicle of the Queen", "Hymnal of Ice"], ["Glacier Cuirass", "Snowfox Jerkin", "Robes of Shared Winter"],
            ["Rimeforged Greaves", "Thin-Ice Leathers", "Snowdrift Leggings"], ["Hoarfrost Band", "Ring of the Long Night"],
            [("Tear That Never Thawed", Quirk.Unshaken), ("Whisper of the Hymn", Quirk.QuickKick)]),
        new("gravemaw", ["Bonecrusher", "Last Rites", "Femur of Command"], ["Ossuary Plate", "Graverobber's Coat", "Burial Finery"],
            ["Gravedigger's Boots", "Quiet-Step Leathers", "Mourner's Skirts"], ["Bone-Button Ring", "Widow's Band"],
            [("Finger Bone, Still Pointing", Quirk.KillRush), ("Borrowed Heartbeat", Quirk.HealingDefense)]),
        new("voltharax", ["Arc Sweeper", "What the Sky Threw", "Conductor's Baton"], ["Hollow Sky Hauberk", "Stormchaser Jerkin", "Robes of the Hollow Storm"],
            ["Thunderhead Greaves", "Updraft Leathers", "Cloudbreak Leggings"], ["Halo of Quiet Thunder", "Static Loop"],
            [("Bottled Lightning", Quirk.Fleet), ("Eye of the Storm", Quirk.QuickDefense)]),
    ];

    /// <summary>What a full set of this gear is worth.</summary>
    public static float Power(IEnumerable<Item> gear) => 1f + PowerPerLevel * gear.Sum(i => i.Level);

    public static Stats Bonuses(IEnumerable<Item> gear)
    {
        int Of(Bonus bonus) => gear.Where(i => i.Bonus == bonus).Sum(i => i.Amount);
        return new Stats(Of(Bonus.Crit), Of(Bonus.Toughness), Of(Bonus.Spirit));
    }

    /// <summary>
    /// Two items for five raiders, more for bigger raids and harder kills. Never the same item twice from one kill.
    /// Main stats come as often as there are raiders who use them. With wanted, only items that pass it: a guild that
    /// already has everything may get less.
    /// </summary>
    public static List<Item> Drop(EncounterDef boss, IReadOnlyList<MainStat> raid, Random rng, Func<Item, bool>? wanted = null)
    {
        int count = Math.Max(2, (int)MathF.Round(raid.Count / 5f * 1.6f)) + (raid.Count > 5 && boss.Difficulty > Difficulty.Normal ? 1 : 0);
        var drops = new List<Item>();
        for (int tries = 0; drops.Count < count && tries < 60 + count * 8; tries++)
        {
            Item item = Roll(boss, raid[rng.Next(raid.Count)], rng);
            if (wanted is not null && !wanted(item)) continue;
            if (drops.All(d => d.Name != item.Name) || tries > 40 + count * 4) drops.Add(item);
        }
        return drops;
    }

    private static Item Roll(EncounterDef boss, MainStat main, Random rng)
    {
        Set set = Sets.First(s => s.Boss == boss.Id);
        int level = LevelOf(boss);
        string id = Guid(rng), from = boss.Name;
        var slot = (Slot)rng.Next(5);
        if (slot == Slot.Trinket)
        {
            (string name, Quirk boon) = set.Trinkets[rng.Next(set.Trinkets.Length)];
            return new Item(id, name, slot, Quality.Epic, level, MainStat.Any) { Boon = boon, From = from };
        }
        Bonus bonus = slot == Slot.Ring || rng.NextDouble() < BonusChance ? Dropping[rng.Next(Dropping.Length)] : Bonus.None;
        string named = slot == Slot.Ring ? set.Rings[rng.Next(set.Rings.Length)]
            : (slot switch { Slot.Weapon => set.Weapons, Slot.Upper => set.Uppers, _ => set.Lowers })[(int)main - 1];
        return new Item(id, named, slot, bonus == Bonus.None ? Quality.Uncommon : Quality.Rare, level, slot == Slot.Ring ? MainStat.Any : main)
        {
            Bonus = bonus, Amount = bonus == Bonus.None ? 0 : BonusOf(level), From = from,
        };
    }

    private static string Guid(Random rng) => rng.NextInt64().ToString("x");

    public static string Describe(Quirk boon) => boon switch
    {
        Quirk.CheatDeath => "Once per fight, a killing blow leaves them standing.",
        Quirk.Vampiric => "Part of the damage they deal comes back as health.",
        Quirk.Unshaken => "Stress never gets the better of them.",
        Quirk.QuickKick => "Interrupts twice as often, and from afar.",
        Quirk.KillRush => "An enemy's death readies all their spells.",
        Quirk.HealingDefense => "Their defensive also heals them.",
        Quirk.Fleet => "Runs 30% faster.",
        Quirk.QuickDefense => "Their defensive is ready in half the time.",
        _ => "",
    };
}
