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
    /// <summary>Points of the main stat, each one percent more base damage and healing. Null in items from before levels were split up: see <see cref="Loot.Renewed"/>.</summary>
    public int? Points { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public int Might => Points ?? Level;
    public int? ArmourPoints { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public int Armour => ArmourPoints ?? (Slot is Slot.Upper or Slot.Lower ? 2 * Level : 0);
    public Bonus Bonus { get; init; }
    public int Amount { get; init; }              // of the bonus
    // Older saves have only Bonus and Amount. Extra contains distinct additional lines.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public Stats Extra { get; init; }
    public int Value(Bonus stat) => (Bonus == stat ? Amount : 0) + (stat switch
    {
        Bonus.Crit => Extra.Crit, Bonus.Haste => Extra.Haste,
        Bonus.Stamina => Extra.Stamina, Bonus.Spirit => Extra.Spirit, _ => 0
    });
    [System.Text.Json.Serialization.JsonIgnore] public int Total => Might + Amount + Extra.Crit + Extra.Haste + Extra.Stamina + Extra.Spirit;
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
    // Yard weights were measured with double crits. Keep the resource benefit intact.
    public float Output(Stats s, float critDamage) => (1f + (Crit + critDamage - 2f) * s.Crit / 100f) * (1f + Haste * MathF.Min(s.Haste, Room + CritPays * s.Crit + SpiritPays * s.Spirit) / 100f) / (1f + Haste * MathF.Min(0f, Room) / 100f);
}

/// <summary>What bosses carry. Every boss has its own names; level follows boss and difficulty.</summary>
public static class Loot
{
    // ---- the numbers to tune --------------------------------------------------------------------------

    private const float PowerPerPoint = 0.01f;    // damage and healing
    private const float BonusChance = 0.8f;       // weapons and armour; rings always have a bonus, trinkets never
    private static readonly float[] MainShares = [0.25f, 0.4f, 0.4f, 0.6f]; // of the points of an item with a bonus
    // Greens grow every other stage. Blue and purple pieces grow one point per stage.
    public static int PointsOf(int level, Quality quality = Quality.Rare) => quality switch
    {
        Quality.Uncommon => 2 + (level - 1) / 2,
        Quality.Epic => level + 2,
        _ => level + 1,
    };
    public const int PairPoints = 4;
    /// <summary>How many things a boss carries: three for five raiders, five for ten, nine for twenty. This decides how often a stage has to be repeated.</summary>
    public static int DropsFor(int raiders) => Math.Max(2, (int)MathF.Round(1f + raiders * 0.4f));

    // Two matching pieces grant a reflex. Identical reflexes never stack.
    public static Quirk Pair(Bonus bonus) => bonus switch
    {
        Bonus.Crit => Quirk.KillRush,
        Bonus.Haste => Quirk.Fleet,
        Bonus.Stamina => Quirk.HealingDefense,
        Bonus.Spirit => Quirk.Unshaken,
        _ => Quirk.None,
    };

    internal static readonly Bonus[] Secondaries = [Bonus.Crit, Bonus.Haste, Bonus.Stamina, Bonus.Spirit];

    public static string ItemEffect(Item item) => item.Boon != Quirk.None ? Describe(item.Boon)
        : item.Bonus == Bonus.None ? "" : item.Extra == default ? $"Two pieces with {PairPoints}+ total {item.Bonus}, one blue or better. {Describe(Pair(item.Bonus))}"
        : $"Per stat, {PairPoints}+ on two pieces, one blue or better. " +
          string.Join(" / ", Secondaries.Where(b => item.Value(b) > 0).Select(b => $"{b} – {Short(Pair(b))}"));

    private static string Short(Quirk boon) => boon switch
    {
        Quirk.KillRush => "Kill reset", Quirk.Fleet => "Speed", Quirk.HealingDefense => "Self-heal",
        Quirk.Unshaken => "Calm", Quirk.QuickDefense => "Defense", Quirk.QuickKick => "Kick",
        Quirk.CheatDeath => "Death save", Quirk.Vampiric => "Leech", _ => "",
    };

    private readonly record struct Loadout(int Might, int Health, Stats Stats, Quirk Boons, Quirk Pairs);

    private static Loadout Read(IEnumerable<Item> gear, Item? replacement = null)
    {
        int might = 0, health = 0, crit = 0, haste = 0, stamina = 0, spirit = 0;
        Quirk seen = 0, pairs = 0, boons = 0, rare = 0;
        void Add(Item i)
        {
            might += i.Might;
            health += i.Armour;
            boons |= i.Boon;
            if (i.Amount <= 0) return;
            crit += i.Value(Bonus.Crit);
            haste += i.Value(Bonus.Haste);
            stamina += i.Value(Bonus.Stamina);
            spirit += i.Value(Bonus.Spirit);
            Quirk effect = Pair(i.Bonus);
            if (i.Extra != default)
                foreach (Bonus b in Secondaries) if (i.Value(b) > 0) effect |= Pair(b);
            if (i.Quality >= Quality.Rare) rare |= effect;
            pairs |= seen & effect;
            seen |= effect;
        }
        foreach (Item i in gear) if (replacement is null || i.Slot != replacement.Slot) Add(i);
        if (replacement is not null) Add(replacement);
        pairs &= rare;
        if (crit < PairPoints) pairs &= ~Pair(Bonus.Crit);
        if (haste < PairPoints) pairs &= ~Pair(Bonus.Haste);
        if (stamina < PairPoints) pairs &= ~Pair(Bonus.Stamina);
        if (spirit < PairPoints) pairs &= ~Pair(Bonus.Spirit);
        return new(might, health, new(crit, stamina, spirit, haste), boons | pairs, pairs);
    }

    public static Quirk Effects(Member m) => Read(m.Gear).Boons | (m.Born?.Boon ?? Quirk.None);

    private static Quirk Innate(Member m)
    {
        ClassDef cls = Classes.Get(m.Def.Class);
        Quirk result = cls.Quirks | (m.Born?.Boon ?? Quirk.None);
        if (m.Role == Role.Healer) result |= Quirk.QuickKick; // a healer cannot interrupt
        foreach (string id in m.Def.Talents)
            foreach (Perk perk in cls.Talent(id).Perks) result |= perk.Grants;
        return result;
    }

    public static string Pairs(Member m)
    {
        Quirk active = Read(m.Gear).Pairs;
        Quirk already = Innate(m);
        return string.Join("   /   ", Enum.GetValues<Bonus>().Where(b => (active & Pair(b)) != 0).Select(b => $"{b} pair  {Short(Pair(b))}{((already & Pair(b)) != 0 ? " (duplicate)" : "")}"));
    }

    internal static bool AddsEffect(Member m, Item item) =>
        (Read(m.Gear, item).Boons & ~(Read(m.Gear).Boons | Innate(m))) != Quirk.None;

    // Spirit can still complete a Calm pair on gear worn by a non-caster.
    public static int StatChange(Member m, Item offered, Item? old, Bonus stat) =>
        stat == Bonus.Spirit && Classes.Get(m.Def.Class).Resource != Resource.Mana
            ? 0 : offered.Value(stat) - (old?.Value(stat) ?? 0);

    public static string Trade(Member m, Item item)
    {
        Quirk innate = Innate(m);
        Quirk before = Read(m.Gear).Boons | innate, after = Read(m.Gear, item).Boons | innate;
        var changes = new List<string>();
        foreach (Quirk q in Enum.GetValues<Quirk>())
            if (((before ^ after) & q) != 0) changes.Add(((after & q) != 0 ? "+" : "-") + Short(q));
        if (changes.Count == 0 && m.Role == Role.Healer && item.Boon == Quirk.QuickKick) return "Cannot kick";
        if (changes.Count == 0 && (item.Boon & before) != 0) return "Already active";
        if (changes.Count == 0 && item.Amount > 0)
        {
            string? hint = null;
            int closest = -1;
            foreach (Bonus b in Secondaries)
            {
                if (item.Value(b) == 0 || (after & Pair(b)) != 0) continue;
                if (b == Bonus.Spirit && Classes.Get(m.Def.Class).Resource != Resource.Mana)
                {
                    if (item.Extra == default) return "No mana";
                    continue;
                }
                var others = m.Gear.Where(i => i.Slot != item.Slot && i.Value(b) > 0);
                int total = others.Sum(i => i.Value(b)) + item.Value(b);
                int score = Math.Min(PairPoints, total) + (others.Any() ? PairPoints : 0);
                if (score <= closest) continue;
                closest = score;
                hint = others.Any() && item.Quality < Quality.Rare && !others.Any(i => i.Quality >= Quality.Rare)
                    ? $"Need blue {b}" : total < PairPoints ? $"{b} pair {total}/{PairPoints}" : $"Need 2nd {b}";
            }
            if (hint != null) return hint;
        }
        return string.Join("  ", changes);
    }

    /// <summary>
    /// What one item from this boss gives: as much as its stage. A raid gives three more for each difficulty. Five raiders come back for heroic
    /// and mythic after the raids before them, so there it is what a raider of that time can use, and one more for the last two stages.
    /// </summary>
    public static int LevelOf(EncounterDef boss) =>
        Encounters.IsRaid(boss) ? Stages.Of(boss) + 3 * (int)boss.Difficulty
        : boss.Difficulty == Difficulty.Normal ? Stages.Of(boss) : 6 + 3 * (int)boss.Difficulty + (Stages.Of(boss) > 3 ? 1 : 0);

    /// <summary>How much more damage and healing somebody does with this gear than with none, and how much more it takes to kill them. 1.1 is 10% more.</summary>
    public static (float Output, float Survival) Strength(Member m, IEnumerable<Item> gear) => Strength(m, Read(gear));

    internal static float Vitality(int health, int xp) => 1f + health * 0.01f + Prices.Growth(xp);

    private static (float Output, float Survival) Strength(Member m, Loadout gear)
    {
        Stats s = gear.Stats + (m.Born?.Stats ?? default);
        float power = 1f + PowerPerPoint * gear.Might + Prices.Growth(m.Xp);
        ClassDef cls = Classes.Get(m.Def.Class);
        float critDamage = Skills.CritMultiplier;
        if (s.Crit > 0 && cls.Role != Role.Healer)
            for (int i = 0; i < m.Def.Talents.Count; i++)
                foreach (Perk perk in cls.Talent(m.Def.Talents[i]).Perks)
                    if (perk is Gain gain) critDamage = MathF.Max(critDamage, gain.CritDamage);
        return (power * cls.Taste.Output(s, critDamage), Vitality(gear.Health, m.Xp) + s.MoreHealth);
    }

    /// <summary>What it would change for them to wear this instead of what they have in that place, in percent.</summary>
    public static (float Output, float Survival) Change(Member m, Item item) => Change(m, Read(m.Gear), Read(m.Gear, item));

    private static (float Output, float Survival) Change(Member m, Loadout before, Loadout after)
    {
        (float output, float survival) = Strength(m, before);
        (float then, float alive) = Strength(m, after);
        return ((then / output - 1f) * 100f, (alive / survival - 1f) * 100f);
    }

    /// <summary>The change as one number, for whoever has to decide without the player. Tanks have to stay alive first, all others do their work first.</summary>
    internal static int Gain(Member m, Item item)
    {
        Loadout before = Read(m.Gear), after = Read(m.Gear, item);
        (float output, float survival) = Change(m, before, after);
        int boon = 0;
        if (before.Boons != after.Boons)
        {
            Quirk innate = Innate(m);
            int Score(Quirk q) => 4 * System.Numerics.BitOperations.PopCount((uint)(q & ~innate));
            boon = Score(after.Boons) - Score(before.Boons);
        }
        return (int)MathF.Round((m.Role == Role.Tank ? survival + 0.4f * output : output + 0.25f * survival) + boon);
    }

    /// <summary>What a boss can put on something: spirit is only for those with mana, and stamina mostly for tanks.</summary>
    private static Bonus[] BonusesFor(Slot slot, Wearer who) => slot == Slot.Ring ? [Bonus.Crit, Bonus.Haste, Bonus.Stamina, Bonus.Spirit]
        : who.Main == MainStat.Intellect ? [Bonus.Crit, Bonus.Haste, Bonus.Spirit]
        : who.Main == MainStat.Strength && who.Weapon == WeaponKind.Shield ? [Bonus.Crit, Bonus.Haste, Bonus.Stamina, Bonus.Stamina] : [Bonus.Crit, Bonus.Haste];

    // ---------------------------------------------------------------------------------------------------

    /// <summary>Weapons: shield, two-hander, blades, bow, staff. Upper and lower armour: plate, leather, cloth. In this order.</summary>
    internal sealed record Set(string[] Weapons, string[] Uppers, string[] Lowers, string[] Rings, (string Name, Quirk Boon)[] Trinkets);
    internal static readonly Set Nothing = new([], [], [], [], []);

    /// <summary>
    /// Which picture an item needs, such as "brannoch_shield", "ashka_plate_upper", "osric_ring_2" or "brannoch_trinket_1".
    /// The word after the boss is always one of a few, so that a general picture can stand in.
    /// </summary>
    public static string Look(Item item)
    {
        foreach (EncounterDef boss in Encounters.All)
        {
            Set s = boss.Drops;
            int i;
            if (item.Slot == Slot.Weapon && Array.IndexOf(s.Weapons, item.Name) >= 0) return $"{boss.Id}_{LookOf(item)}";
            if (item.Slot is Slot.Upper or Slot.Lower && Array.IndexOf(item.Slot == Slot.Upper ? s.Uppers : s.Lowers, item.Name) >= 0) return $"{boss.Id}_{LookOf(item)}";
            if (item.Slot == Slot.Ring && (i = Array.IndexOf(s.Rings, item.Name)) >= 0) return $"{boss.Id}_ring_{i + 1}";
            if (item.Slot == Slot.Trinket && (i = Array.FindIndex(s.Trinkets, t => t.Name == item.Name)) >= 0) return $"{boss.Id}_trinket_{i + 1}";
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
        EncounterDef? from = Encounters.All.FirstOrDefault(e => e.Name == item.From) ?? Encounters.All.FirstOrDefault(e => e.Id == (item.From ?? "").Split(',')[0].ToLowerInvariant());
        if (item.Points is null) item = item with { Points = item.Boon != Quirk.None ? item.Level : item.Bonus == Bonus.None ? (2 * item.Level + 2) : item.Level, Amount = item.Bonus == Bonus.None ? 0 : (2 * item.Level + 2) - item.Level };
        item = item with
        {
            From = from?.Name ?? item.From,
            Name = item.Name switch
            {
                "Morvane's Claws" => "Torrick's Claws",
                "Ashbound Breastplate" => "Gate Warden's Breastplate",
                "Shield of the Broken Gate" => "Iris Guard",
                "Battering Beam" => "Breach Cutter",
                "Hinge-Iron Blades" => "Slipstream Talons",
                "Gatewatch Bow" => "Relay Bow",
                "Branch from the Broken Gate" => "Orbit Staff",
                "Gatekeeper's Breastplate" => "Gatecrash Rig",
                "Doorman's Leathers" => "Runner's Harness",
                "Vest of Patched Banners" => "Field Medic Jacket",
                "Greaves That Held the Door" => "Piston Greaves",
                "Climber's Breeches" => "Quiet Steps",
                "Leggings of the Long Walk" => "Vector Boots",
                "Door Knocker Ring" => "Lockring",
                "Band of the First Watch" => "Split Halo",
                "Last Nail of the Gate" => "Last Pulse",
                "Brannoch's Lost Voice" => "Brannoch's Scrambler",
                _ => item.Name
            }
        };
        if (item.Slot != Slot.Weapon || item.Kind != WeaponKind.None) return item;
        WeaponKind kind = owner is Wearer w && w.Main == item.Main ? w.Weapon : item.Main switch { MainStat.Strength => WeaponKind.Shield, MainStat.Agility => WeaponKind.Blades, _ => WeaponKind.Staff };
        return item with { Kind = kind, Name = from?.Drops.Weapons[(int)kind - 1] ?? item.Name };
    }

    /// <summary>What a full set of this gear is worth.</summary>
    public static float Power(IEnumerable<Item> gear) => 1f + PowerPerPoint * gear.Sum(i => i.Might);

    public static Stats Bonuses(IEnumerable<Item> gear) => Read(gear).Stats;

    /// <summary>
    /// As many items as <see cref="DropsFor"/> says, more for harder kills. Never the same item twice from one kill.
    /// Weapons and armour come as often as there are raiders who use them. With wanted, only items that pass it: a guild that
    /// already has everything may get less.
    /// </summary>
    public static List<Item> Drop(EncounterDef boss, IReadOnlyList<Wearer> raid, Random rng, Func<Item, bool>? wanted = null, bool shop = false)
    {
        int size = shop ? 5 : raid.Count is 5 or 10 or 20 ? raid.Count : Encounters.IsRaid(boss) ? 10 : 5;
        int count = DropsFor(raid.Count) + (raid.Count > 5 && boss.Difficulty > Difficulty.Normal ? 1 : 0);
        var drops = new List<Item>();
        for (int tries = 0; drops.Count < count && tries < 60 + count * 8; tries++)
        {
            Item item = Roll(boss, raid[rng.Next(raid.Count)], size, rng);
            if (wanted is not null && !wanted(item)) continue;
            if (drops.All(d => d.Name != item.Name) || tries > 40 + count * 4) drops.Add(item);
        }
        return drops;
    }

    /// <summary>One weapon from every second stage that somebody of this class could win. For showing how gear gets better, so nobody owns them.</summary>
    public static Item[] Path(Wearer who) => [.. Stages.All.Where(s => s.Number % 2 == 1).Select(s =>
    {
        EncounterDef boss = s.Bosses[0];
        int level = LevelOf(boss), points = PointsOf(level), might = points / 2;
        return new Item($"path_{boss.Id}", boss.Drops.Weapons[(int)who.Weapon - 1], Slot.Weapon, Quality.Rare, level, who.Main) { Kind = who.Weapon, Points = might, Bonus = Bonus.Crit, Amount = points - might, From = boss.Name };
    })];

    private static Item Roll(EncounterDef boss, Wearer wearer, int size, Random rng)
    {
        Set set = boss.Drops;
        MainStat main = wearer.Main;
        int level = LevelOf(boss);
        // Reuse the item's random roll so rarity doesn't change the seeded slot and stat rolls.
        long roll = rng.NextInt64();
        string id = roll.ToString("x"), from = boss.Name;
        var slot = (Slot)rng.Next(5);
        if (size <= 5 && slot == Slot.Trinket && (roll & 1) == 0) slot = (Slot)rng.Next(4);
        bool special = slot == Slot.Trinket || (roll >> 1) % 16 < (size <= 5 ? 3 : 1);
        Quality quality = size >= 20 ? Quality.Epic
            : size <= 5 ? special ? Quality.Rare : Quality.Uncommon
            : special ? Quality.Epic : Quality.Rare;
        if (slot == Slot.Trinket)
        {
            (string name, Quirk boon) = set.Trinkets[rng.Next(set.Trinkets.Length)];
            return new Item(id, name, slot, quality, level, MainStat.Any) { Points = Math.Max(1, (level + 1) / 2), Boon = boon, From = from };
        }
        Bonus[] fit = BonusesFor(slot, wearer);
        Bonus bonus = slot == Slot.Ring || rng.NextDouble() < (quality == Quality.Uncommon ? .45 : BonusChance) ? fit[rng.Next(fit.Length)] : Bonus.None;
        int points = PointsOf(level, quality);
        // Rings specialise. Weapons favour reliable output. Armour can roll either way.
        float share = slot switch { Slot.Ring => 0.25f, Slot.Weapon => 0.65f, _ => MainShares[rng.Next(MainShares.Length)] };
        int might = bonus == Bonus.None ? points : Math.Clamp((int)MathF.Round(points * share), 1, points - 1);
        Stats extra = default;
        if (points >= 4)
        {
            // Derive the spread from the item id, without consuming the next drop's random numbers.
            bool large = points > 4;
            if ((roll >> 8) % 8 == 0) points--;
            int style = (int)((roll >> 12) % 100);
            if (!large && style < 12 && points == 4)
            {
                // A specialist spends everything on one useful stat. Never roll pure mana on a universal ring.
                bonus = fit[(roll >> 20) % fit.Length];
                if (bonus == Bonus.Spirit) bonus = (roll & 128) == 0 ? Bonus.Crit : Bonus.Haste;
                might = 0;
            }
            else if (style < 35 && (!large || bonus != Bonus.None))
            {
                Bonus[] choices = fit.Distinct().ToArray();
                int lines = Math.Min(choices.Length, points >= 4 && style < 23 ? 3 : 2);
                int start = large ? Array.IndexOf(choices, bonus) : (int)((roll >> 20) % choices.Length);
                bonus = choices[start];
                might = Math.Clamp((int)MathF.Round(points * share), 1, points - lines);
                // Preserve the leading bonus for pair builds. A hybrid branches into smaller stats.
                int each = (points - might) / lines;
                for (int n = 1; n < lines; n++)
                    extra += choices[(start + n) % choices.Length] switch
                    {
                        Bonus.Crit => new Stats(each, 0, 0), Bonus.Haste => new Stats(0, 0, 0, each),
                        Bonus.Stamina => new Stats(0, each, 0), _ => new Stats(0, 0, each)
                    };
            }
            else if (bonus != Bonus.None)
            {
                // A higher tier shouldn't turn a weapon into a ring. Shift at most one main point.
                int shift = style < 60 ? (int)((roll >> 24) % 3) - 1 : 0;
                might = Math.Clamp(Math.Min(might, points - 1) + shift, 1, points - 1);
            }
            else might = points;
        }
        string named = slot == Slot.Ring ? set.Rings[rng.Next(set.Rings.Length)]
            : slot == Slot.Weapon ? set.Weapons[(int)wearer.Weapon - 1] : (slot == Slot.Upper ? set.Uppers : set.Lowers)[(int)main - 1];
        return new Item(id, named, slot, quality, level, slot == Slot.Ring ? MainStat.Any : main)
        {
            ArmourPoints = slot is Slot.Upper or Slot.Lower ? level : 0,
            Kind = slot == Slot.Weapon ? wearer.Weapon : WeaponKind.None, Points = might, Bonus = bonus, Amount = points - might - extra.Crit - extra.Haste - extra.Stamina - extra.Spirit, Extra = extra, From = from,
        };
    }


    public static string Describe(Quirk boon) => boon switch
    {
        Quirk.CheatDeath => $"Once per fight, a killing blow leaves them standing. Such trinkets save {Fight.SavedByTrinkets} raiders per fight.",
        Quirk.Vampiric => "Heals for 12% of damage dealt.",
        Quirk.Unshaken => "Stress stops at 30%.",
        Quirk.QuickKick => "Interrupts twice as often, and from afar.",
        Quirk.KillRush => "An enemy's death readies all their spells.",
        Quirk.HealingDefense => "Using a defensive restores 35% of maximum health.",
        Quirk.Fleet => "Runs 20% faster.",
        Quirk.QuickDefense => "Their defensive is ready in half the time.",
        _ => "",
    };
}
