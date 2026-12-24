namespace RaidFight.Sim;

public enum Slot { Weapon, Upper, Lower, Ring, Trinket }
public enum Quality { Common, Uncommon, Rare, Epic, Legendary }

/// <summary>What an item makes stronger. Every class lives off exactly one of them; rings and trinkets serve everybody.</summary>
public enum MainStat { Any, Strength, Agility, Intellect }

/// <summary>What a weapon is. Every class fights with exactly one kind, so nobody is ever offered somebody else's.</summary>
public enum WeaponKind { None, Shield, TwoHander, Blades, Bow, Staff }

/// <summary>What somebody can wear: armour follows the main stat (plate, leather, cloth), weapons their kind.</summary>
public readonly record struct Wearer(MainStat Main, WeaponKind Weapon);

/// <summary>What most items give next to their main stat. Crit and haste count in percent; one spirit is one more mana a minute. Stamina is 1.5% more health, of what they have without gear and levels.</summary>
public enum Bonus { None, Crit, Stamina, Spirit, Haste }

/// <summary>What all bonuses on a raider add up to.</summary>
public readonly record struct Stats(int Crit, int Stamina, int Spirit, int Haste = 0)
{
    /// <summary>What stamina adds, as a share of their health without gear and levels. More for a point than the main stat gives, because it does nothing else.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public float MoreHealth => 0.015f * Stamina;
    public static Stats operator +(Stats a, Stats b) => new(a.Crit + b.Crit, a.Stamina + b.Stamina, a.Spirit + b.Spirit, a.Haste + b.Haste);

    /// <summary>What spirit adds to the mana that comes back by itself. For the rules of mana.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public float ManaPerSecond => Spirit / 60f;
}

/// <summary>
/// A piece of gear. Its level says how many points it has, which go to the main stat and mostly to a bonus too. A trinket carries a reflex instead.
/// It belongs to whoever gets it, for good.
/// </summary>
public sealed record Item(string Id, string Name, Slot Slot, Quality Quality, int Level, MainStat Main)
{
    public WeaponKind Kind { get; init; }         // weapons only
    /// <summary>Points of the main stat, each one percent more damage, healing and health. Null in items from before levels were split up: see <see cref="Loot.Renewed"/>.</summary>
    public int? Points { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public int Might => Points ?? Level;
    public Bonus Bonus { get; init; }
    public int Amount { get; init; }              // of the bonus
    public Quirk Boon { get; init; }
    public string From { get; init; } = "";

    public bool Suits(Wearer who) => (Main == MainStat.Any || Main == who.Main) && (Kind == WeaponKind.None || Kind == who.Weapon);
}

/// <summary>
/// How much more a class does with crit and haste, for telling what an item is worth. Crit and Haste: percent more for one point. Room: how much haste their
/// mana can pay for, and by how much each point of crit and spirit widens that. Measured in the training yard. LootTests measures them again.
/// </summary>
internal readonly record struct Taste(float Crit, float Haste, float Room = 999f, float CritPays = 0f, float SpiritPays = 0f)
{
    public float Output(Stats s) => (1f + Crit * s.Crit / 100f) * (1f + Haste * MathF.Min(s.Haste, Room + CritPays * s.Crit + SpiritPays * s.Spirit) / 100f) / (1f + Haste * MathF.Min(0f, Room) / 100f);
}

/// <summary>What bosses carry. Every boss has its own names; level follows boss and difficulty.</summary>
public static class Loot
{
    // ---- the numbers to tune --------------------------------------------------------------------------

    private const float PowerPerPoint = 0.01f;    // damage, healing and health
    private const float BonusChance = 0.8f;       // weapons and armour; rings always have a bonus, trinkets never
    private static readonly float[] MainShares = [0.25f, 0.4f, 0.4f, 0.6f]; // of the points of an item with a bonus
    public static int PointsOf(int level) => 2 * level + 2;
    /// <summary>How many things a boss carries: three for five raiders, five for ten, nine for twenty. This decides how often a stage has to be repeated.</summary>
    public static int DropsFor(int raiders) => Math.Max(2, (int)MathF.Round(1f + raiders * 0.4f));

    private const int WorthOfBoon = 4;            // in percent. Only for judging who gains most

    /// <summary>
    /// What one item from this boss gives: as much as its stage. A raid gives three more for each difficulty. Five raiders come back for heroic
    /// and mythic after the raids before them, so there it is what a raider of that time can use, and one more for the last two stages.
    /// </summary>
    public static int LevelOf(EncounterDef boss) =>
        FiveBosses.IndexOf(boss.Id) < 0 ? Stages.Of(boss) + 3 * (int)boss.Difficulty
        : boss.Difficulty == Difficulty.Normal ? Stages.Of(boss) : 6 + 3 * (int)boss.Difficulty + (Stages.Of(boss) > 3 ? 1 : 0);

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

    private static Taste TasteOf(string classId) => classId switch
    {
        "dawnguard" => new(0.89f, 0.94f), "warden" => new(1.06f, 0.92f), "painbearer" => new(1.01f, 0.85f),
        "wildkeeper" => new(0.86f, 1.04f, 37f, 0f, 0.8f), "lightbringer" => new(1f, 1f, -23f, 0.43f, 0.82f), "stormkeeper" => new(1f, 0.78f, 48f, 0.57f, 0.56f), "tidecaller" => new(0.96f, 1.1f, 13f, 0.7f, 1.8f),
        "shadowblade" => new(1.11f, 0.89f), "nightfang" => new(1.11f, 0.99f), "reaver" => new(1f, 0.81f), "sunwing" => new(1.23f, 0.87f), "frostweaver" => new(1.26f, 0.86f),
        "ranger" => new(1.09f, 0.95f), "revenant" => new(0.98f, 0.8f), "tinker" => new(0.99f, 0.95f), "pyromancer" => new(1.21f, 0.99f, 26f, 0f, 0.8f), "hexweaver" => new(1f, 1.05f, 20f, 1f, 1.6f),
        _ => new(1f, 0.9f),
    };

    /// <summary>How much more damage and healing somebody does with this gear than with none, and how much more it takes to kill them. 1.1 is 10% more.</summary>
    public static (float Output, float Survival) Strength(Member m, IEnumerable<Item> gear)
    {
        Item[] all = [.. gear];
        Stats s = Bonuses(all) + (m.Born?.Stats ?? default);
        float power = Power(all) + Prices.PowerPerLevel * (Prices.LevelAt(m.Xp).Level - 1);
        return (power * TasteOf(m.Def.Class).Output(s), power + s.MoreHealth);
    }

    /// <summary>What it would change for them to wear this instead of what they have in that place, in percent.</summary>
    public static (float Output, float Survival) Change(Member m, Item item)
    {
        (float output, float survival) = Strength(m, m.Gear);
        (float then, float alive) = Strength(m, m.Gear.Where(i => i.Slot != item.Slot).Append(item));
        return ((then / output - 1f) * 100f, (alive / survival - 1f) * 100f);
    }

    /// <summary>The change as one number, for whoever has to decide without the player. Tanks have to stay alive first, all others do their work first.</summary>
    internal static int Gain(Member m, Item item)
    {
        (float output, float survival) = Change(m, item);
        int boon = (item.Boon != Quirk.None ? WorthOfBoon : 0) - (m.Worn(item.Slot) is { Boon: not Quirk.None } ? WorthOfBoon : 0);
        return (int)MathF.Round((m.Role == Role.Tank ? survival + 0.4f * output : output + 0.25f * survival) + boon);
    }

    /// <summary>What a boss can put on something: spirit is only for those with mana, and stamina mostly for tanks.</summary>
    private static Bonus[] BonusesFor(Slot slot, Wearer who) => slot == Slot.Ring ? [Bonus.Crit, Bonus.Haste, Bonus.Stamina, Bonus.Spirit]
        : who.Main == MainStat.Intellect ? [Bonus.Crit, Bonus.Haste, Bonus.Spirit]
        : who.Main == MainStat.Strength && who.Weapon == WeaponKind.Shield ? [Bonus.Crit, Bonus.Haste, Bonus.Stamina, Bonus.Stamina] : [Bonus.Crit, Bonus.Haste];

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
        if (item.Points is null) item = item with { Points = item.Boon != Quirk.None ? item.Level : item.Bonus == Bonus.None ? PointsOf(item.Level) : item.Level, Amount = item.Bonus == Bonus.None ? 0 : PointsOf(item.Level) - item.Level };
        item = item with { From = from?.Name ?? item.From, Name = item.Name switch { "Morvane's Claws" => "Torrick's Claws", "Ashbound Breastplate" => "Gate Warden's Breastplate", _ => item.Name } };
        if (item.Slot != Slot.Weapon || item.Kind != WeaponKind.None) return item;
        WeaponKind kind = owner is Wearer w && w.Main == item.Main ? w.Weapon : item.Main switch { MainStat.Strength => WeaponKind.Shield, MainStat.Agility => WeaponKind.Blades, _ => WeaponKind.Staff };
        return item with { Kind = kind, Name = Every.FirstOrDefault(s => s.Boss == from?.Id)?.Weapons[(int)kind - 1] ?? item.Name };
    }

    /// <summary>What a full set of this gear is worth.</summary>
    public static float Power(IEnumerable<Item> gear) => 1f + PowerPerPoint * gear.Sum(i => i.Might);

    public static Stats Bonuses(IEnumerable<Item> gear)
    {
        int Of(Bonus bonus) => gear.Where(i => i.Bonus == bonus).Sum(i => i.Amount);
        return new Stats(Of(Bonus.Crit), Of(Bonus.Stamina), Of(Bonus.Spirit), Of(Bonus.Haste));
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
            return new Item(id, name, slot, Quality.Epic, level, MainStat.Any) { Points = level, Boon = boon, From = from };
        }
        Bonus[] fit = BonusesFor(slot, wearer);
        Bonus bonus = slot == Slot.Ring || rng.NextDouble() < BonusChance ? fit[rng.Next(fit.Length)] : Bonus.None;
        int points = PointsOf(level), might = bonus == Bonus.None ? points : (int)MathF.Round(points * MainShares[rng.Next(MainShares.Length)]);
        string named = slot == Slot.Ring ? set.Rings[rng.Next(set.Rings.Length)]
            : slot == Slot.Weapon ? set.Weapons[(int)wearer.Weapon - 1] : (slot == Slot.Upper ? set.Uppers : set.Lowers)[(int)main - 1];
        return new Item(id, named, slot, bonus == Bonus.None ? Quality.Uncommon : Quality.Rare, level, slot == Slot.Ring ? MainStat.Any : main)
        {
            Kind = slot == Slot.Weapon ? wearer.Weapon : WeaponKind.None, Points = might, Bonus = bonus, Amount = points - might, From = from,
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
