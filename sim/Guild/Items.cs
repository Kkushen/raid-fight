namespace RaidFight.Sim;

public enum Slot { Weapon, Upper, Lower, Ring, Trinket }
public enum Quality { Common, Uncommon, Rare, Epic, Legendary }

/// <summary>What an item makes stronger. Every class lives off exactly one of them; rings and trinkets serve everybody.</summary>
public enum MainStat { Any, Strength, Agility, Intellect }

/// <summary>What a weapon is. Every class fights with exactly one kind, so nobody is ever offered somebody else's.</summary>
public enum WeaponKind { None, Shield, TwoHander, Blades, Bow, Staff }

/// <summary>What somebody can wear: armour follows the main stat (plate, leather, cloth), weapons their kind.</summary>
public readonly record struct Wearer(MainStat Main, WeaponKind Weapon);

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
    public WeaponKind Kind { get; init; }         // weapons only
    public Bonus Bonus { get; init; }
    public int Amount { get; init; }              // of the bonus
    public Quirk Boon { get; init; }
    public string From { get; init; } = "";

    public bool Suits(Wearer who) => (Main == MainStat.Any || Main == who.Main) && (Kind == WeaponKind.None || Kind == who.Weapon);
}

/// <summary>What bosses carry. Every boss has its own names; level follows boss and difficulty.</summary>
public static class Loot
{
    // ---- the numbers to tune --------------------------------------------------------------------------

    private const float PowerPerLevel = 0.01f;    // damage, healing and health for one level of one item
    private const float BonusChance = 0.5f;       // weapons and armour; rings always have a bonus, trinkets never
    /// <summary>How many things a boss carries: three for five raiders, five for ten, nine for twenty. This decides how often a stage has to be repeated.</summary>
    public static int DropsFor(int raiders) => Math.Max(2, (int)MathF.Round(1f + raiders * 0.4f));

    private const int WorthOfBoon = 4;            // against power, which counts 2 a level. Only for judging who gains most

    /// <summary>What one item from this boss gives: as much as its stage. Heroic is one stage more for five raiders and three more for a raid.</summary>
    public static int LevelOf(EncounterDef boss) => Stages.Of(boss) + (FiveBosses.IndexOf(boss.Id) < 0 ? 3 : 1) * (int)boss.Difficulty;

    /// <summary>2% on the first items, 6% on the very last.</summary>
    private static int BonusOf(int level) => 2 + level / 3;

    /// <summary>The one main stat a class uses.</summary>
    public static MainStat MainOf(string classId, Role role) => classId switch
    {
        "ranger" or "revenant" => MainStat.Agility,
        "reaver" or "sunwing" => MainStat.Strength,
        "frostweaver" => MainStat.Intellect,
        _ => role switch { Role.Tank => MainStat.Strength, Role.Melee => MainStat.Agility, _ => MainStat.Intellect },
    };

    public static WeaponKind WeaponOf(string classId, Role role) => (MainOf(classId, role), role) switch
    {
        (_, Role.Tank) when classId != "reaver" => WeaponKind.Shield,
        (MainStat.Strength, _) => WeaponKind.TwoHander,
        (MainStat.Agility, Role.Ranged) => WeaponKind.Bow,
        (MainStat.Agility, _) => WeaponKind.Blades,
        _ => WeaponKind.Staff,
    };

    public static Wearer WearerOf(string classId, Role role) => new(MainOf(classId, role), WeaponOf(classId, role));

    /// <summary>The bonus a class gets most out of. Everybody can use the others too, this only decides who is said to gain most.</summary>
    public static Bonus Favourite(string classId, Role role) => classId switch
    {
        "reaver" => Bonus.Crit,
        _ => role switch { Role.Tank => Bonus.Toughness, Role.Healer => Bonus.Spirit, _ => Bonus.Crit },
    };

    /// <summary>What bosses drop.</summary>
    private static readonly Bonus[] Dropping = [Bonus.Crit, Bonus.Toughness, Bonus.Spirit];

    /// <summary>How much an item is worth to somebody, for comparing two of them.</summary>
    public static int Worth(Item i, Member to) =>
        2 * i.Level + (i.Bonus == Bonus.None ? 0 : i.Bonus == Favourite(to.Def.Class, to.Role) ? 2 * i.Amount : i.Amount) + (i.Boon != Quirk.None ? WorthOfBoon : 0);

    // ---------------------------------------------------------------------------------------------------

    /// <summary>Weapons: shield, two-hander, blades, bow, staff. Upper and lower armour: plate, leather, cloth. In this order.</summary>
    internal sealed record Set(string Boss, string[] Weapons, string[] Uppers, string[] Lowers, string[] Rings, (string Name, Quirk Boon)[] Trinkets);

    private static readonly Set[] Sets =
    [
        new("brannoch", ["Shield of the Broken Gate", "Battering Beam", "Hinge-Iron Blades", "Gatewatch Bow", "Branch from the Broken Gate"], ["Gatekeeper's Breastplate", "Doorman's Leathers", "Vest of Patched Banners"],
            ["Greaves That Held the Door", "Climber's Breeches", "Leggings of the Long Walk"], ["Door Knocker Ring", "Band of the First Watch"],
            [("Last Nail of the Gate", Quirk.CheatDeath), ("Brannoch's Lost Voice", Quirk.QuickKick)]),
        new("morvane", ["Ashen Bulwark", "Gatebreaker", "Torrick's Claws", "Cinderstring", "Smouldering Branch"], ["Gate Warden's Breastplate", "Sootstalker Jerkin", "Scorched Vestments"],
            ["Slagwalker Greaves", "Coalrunner Leathers", "Emberthread Leggings"], ["Cinderwatch Signet", "Ring of Falling Sparks"],
            [("Still-Warm Cinder", Quirk.Vampiric), ("Ember of Second Chances", Quirk.CheatDeath)]),
        new("ysolde", ["Frozen Aegis", "Shatterline", "Icicles of the Queen", "Winter's Reach", "Staff of the Frozen Hymn"], ["Glacier Cuirass", "Snowfox Jerkin", "Robes of Shared Winter"],
            ["Rimeforged Greaves", "Thin-Ice Leathers", "Snowdrift Leggings"], ["Hoarfrost Band", "Ring of the Long Night"],
            [("Tear That Never Thawed", Quirk.Unshaken), ("Whisper of the Hymn", Quirk.QuickKick)]),
        new("gravemaw", ["Coffin-Lid Shield", "Bonecrusher", "Last Rites", "Sinew Bow", "Femur of Command"], ["Ossuary Plate", "Graverobber's Coat", "Burial Finery"],
            ["Gravedigger's Greaves", "Quiet-Step Leathers", "Mourner's Skirts"], ["Bone-Button Ring", "Widow's Band"],
            [("Finger Bone, Still Pointing", Quirk.KillRush), ("Borrowed Heartbeat", Quirk.HealingDefense)]),
        new("voltharax", ["Stormwall", "Arc Sweeper", "What the Sky Threw", "Thunderhead Bow", "Conductor's Staff"], ["Hollow Sky Hauberk", "Stormchaser Jerkin", "Robes of the Hollow Storm"],
            ["Thunderhead Greaves", "Updraft Leathers", "Cloudbreak Leggings"], ["Halo of Quiet Thunder", "Static Loop"],
            [("Bottled Lightning", Quirk.Fleet), ("Eye of the Storm", Quirk.QuickDefense)]),
    ];

    private static IEnumerable<Set> Every => Sets.Concat(FiveBosses.Drops);

    /// <summary>
    /// Which picture an item needs, such as "brannoch_shield", "ashka_plate_upper", "osric_ring_2" or "brannoch_trinket_1".
    /// The word after the boss is always one of a few, so that a general picture can stand in.
    /// </summary>
    public static string Look(Item item)
    {
        foreach (Set s in Every)
        {
            int i;
            if (item.Slot == Slot.Weapon && Array.IndexOf(s.Weapons, item.Name) >= 0) return $"{s.Boss}_{LookOf(item)}";
            if (item.Slot is Slot.Upper or Slot.Lower && Array.IndexOf(item.Slot == Slot.Upper ? s.Uppers : s.Lowers, item.Name) >= 0) return $"{s.Boss}_{LookOf(item)}";
            if (item.Slot == Slot.Ring && (i = Array.IndexOf(s.Rings, item.Name)) >= 0) return $"{s.Boss}_ring_{i + 1}";
            if (item.Slot == Slot.Trinket && (i = Array.FindIndex(s.Trinkets, t => t.Name == item.Name)) >= 0) return $"{s.Boss}_trinket_{i + 1}";
        }
        return LookOf(item);
    }

    private static string LookOf(Item item) => item.Slot switch
    {
        Slot.Weapon => item.Kind.ToString().ToLowerInvariant(),
        Slot.Ring => "ring",
        Slot.Trinket => "trinket",
        _ => $"{item.Main switch { MainStat.Strength => "plate", MainStat.Agility => "leather", _ => "cloth" }}_{(item.Slot == Slot.Upper ? "upper" : "lower")}",
    };

    /// <summary>An item from an older save, with the boss's name of today. A weapon older than the kinds becomes the one from the same boss that its owner can use.</summary>
    internal static Item Renewed(Item item, Wearer? owner)
    {
        // The first word of a boss's old name is still his id.
        EncounterDef? from = FiveBosses.All.Concat(Encounters.All).FirstOrDefault(e => e.Name == item.From) ?? FiveBosses.All.Concat(Encounters.All).FirstOrDefault(e => e.Id == (item.From ?? "").Split(',')[0].ToLowerInvariant());
        item = item with { From = from?.Name ?? item.From, Name = item.Name switch { "Morvane's Claws" => "Torrick's Claws", "Ashbound Breastplate" => "Gate Warden's Breastplate", _ => item.Name } };
        if (item.Slot != Slot.Weapon || item.Kind != WeaponKind.None) return item;
        WeaponKind kind = owner is Wearer w && w.Main == item.Main ? w.Weapon : item.Main switch { MainStat.Strength => WeaponKind.Shield, MainStat.Agility => WeaponKind.Blades, _ => WeaponKind.Staff };
        return item with { Kind = kind, Name = Every.FirstOrDefault(s => s.Boss == from?.Id)?.Weapons[(int)kind - 1] ?? item.Name };
    }

    /// <summary>What a full set of this gear is worth.</summary>
    public static float Power(IEnumerable<Item> gear) => 1f + PowerPerLevel * gear.Sum(i => i.Level);

    public static Stats Bonuses(IEnumerable<Item> gear)
    {
        int Of(Bonus bonus) => gear.Where(i => i.Bonus == bonus).Sum(i => i.Amount);
        return new Stats(Of(Bonus.Crit), Of(Bonus.Toughness), Of(Bonus.Spirit));
    }

    /// <summary>
    /// As many items as <see cref="DropsFor"/> says, more for harder kills. Never the same item twice from one kill.
    /// Weapons and armour come as often as there are raiders who use them. With wanted, only items that pass it: a guild that
    /// already has everything may get less.
    /// </summary>
    public static List<Item> Drop(EncounterDef boss, IReadOnlyList<Wearer> raid, Random rng, Func<Item, bool>? wanted = null)
    {
        int count = DropsFor(raid.Count) + (raid.Count > 5 && boss.Difficulty > Difficulty.Normal ? 1 : 0);
        var drops = new List<Item>();
        for (int tries = 0; drops.Count < count && tries < 60 + count * 8; tries++)
        {
            Item item = Roll(boss, raid[rng.Next(raid.Count)], rng);
            if (wanted is not null && !wanted(item)) continue;
            if (drops.All(d => d.Name != item.Name) || tries > 40 + count * 4) drops.Add(item);
        }
        return drops;
    }

    private static Item Roll(EncounterDef boss, Wearer wearer, Random rng)
    {
        Set set = Every.First(s => s.Boss == boss.Id);
        MainStat main = wearer.Main;
        int level = LevelOf(boss);
        string id = Guid(rng), from = boss.Name;
        var slot = (Slot)rng.Next(5);
        if (slot == Slot.Trinket)
        {
            (string name, Quirk boon) = set.Trinkets[rng.Next(set.Trinkets.Length)];
            return new Item(id, name, slot, Quality.Epic, level, MainStat.Any) { Boon = boon, From = from };
        }
        Bonus bonus = slot == Slot.Ring || rng.NextDouble() < BonusChance ? Dropping[rng.Next(main is MainStat.Strength or MainStat.Agility ? 2 : Dropping.Length)] : Bonus.None; // only casters have a use for spirit
        string named = slot == Slot.Ring ? set.Rings[rng.Next(set.Rings.Length)]
            : slot == Slot.Weapon ? set.Weapons[(int)wearer.Weapon - 1] : (slot == Slot.Upper ? set.Uppers : set.Lowers)[(int)main - 1];
        return new Item(id, named, slot, bonus == Bonus.None ? Quality.Uncommon : Quality.Rare, level, slot == Slot.Ring ? MainStat.Any : main)
        {
            Kind = slot == Slot.Weapon ? wearer.Weapon : WeaponKind.None, Bonus = bonus, Amount = bonus == Bonus.None ? 0 : BonusOf(level), From = from,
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
