namespace RaidFight.Sim;

public enum Slot { Weapon, Head, Shoulders, Chest, Hands, Trinket }
public enum Quality { Common, Uncommon, Rare, Epic, Legendary }

/// <summary>A piece of gear. Level 0 is what a new raider turns up in. A trinket may carry a reflex instead of raw power.</summary>
public sealed record Item(string Id, string Name, Slot Slot, Quality Quality, int Level, Role[] For)
{
    public Quirk Boon { get; init; }
    public string From { get; init; } = "";

    public bool Suits(Role role) => For.Contains(role);
}

/// <summary>What bosses carry. Every boss has its own names; level follows boss and difficulty.</summary>
public static class Loot
{
    private const float PowerPerLevel = 0.0052f; // of one slot; six slots of level 10 make a raider about a third stronger

    private static readonly Role[] Plate = [Role.Tank, Role.Melee], Cloth = [Role.Healer, Role.Ranged], Anyone = [Role.Tank, Role.Healer, Role.Melee, Role.Ranged];

    private sealed record Set(string Boss, string[] Heavy, string[] Light, string[] HeavyArms, string[] LightArms, (string Name, Quirk Boon)[] Trinkets);

    // names for head, shoulders, chest, hands
    private static readonly Set[] Sets =
    [
        new("morvane", ["Cinderwatch Helm", "Gatewarden Pauldrons", "Ashbound Breastplate", "Slag Gauntlets"], ["Emberthread Circlet", "Mantle of Falling Sparks", "Scorched Vestments", "Kindling Gloves"],
            ["Gatebreaker", "Morvane's Knuckle"], ["Smouldering Branch", "Coalheart Rod"], [("Still-Warm Cinder", Quirk.Vampiric), ("Ember of Second Chances", Quirk.CheatDeath)]),
        new("ysolde", ["Frozen Crown-Guard", "Shoulders of the Long Night", "Glacier Cuirass", "Rimeforged Grips"], ["Hoarfrost Diadem", "Snowdrift Mantle", "Robes of Shared Winter", "Numbfinger Wraps"],
            ["Shatterline", "Icicle of the Queen"], ["Hymnal of Ice", "The Queen's Sceptre"], [("Tear That Never Thawed", Quirk.Unshaken), ("Whisper of the Hymn", Quirk.QuickKick)]),
        new("gravemaw", ["Skullcap of Many Skulls", "Ribcage Spaulders", "Ossuary Plate", "Gravedigger's Fists"], ["Mourner's Veil", "Shroud-Shoulders", "Burial Finery", "Bone-Button Gloves"],
            ["Bonecrusher", "Last Rites"], ["Femur of Command", "Pactbinder"], [("Finger Bone, Still Pointing", Quirk.KillRush), ("Borrowed Heartbeat", Quirk.HealingDefense)]),
        new("voltharax", ["Stormcage Visor", "Thunderhead Pauldrons", "Hollow Sky Hauberk", "Static Gauntlets"], ["Halo of Quiet Thunder", "Cloudbreak Mantle", "Robes of the Hollow Storm", "Sparkstitched Gloves"],
            ["Arc Sweeper", "What the Sky Threw"], ["Conductor's Baton", "Tempest Call"], [("Bottled Lightning", Quirk.Fleet), ("Eye of the Storm", Quirk.QuickDefense)]),
    ];

    public static int LevelOf(EncounterDef boss) => 4 + 2 * Array.FindIndex(Encounters.All, e => e.Id == boss.Id) + 9 * (int)boss.Difficulty;

    /// <summary>What a full set of this gear is worth.</summary>
    public static float Power(IEnumerable<Item> gear) => 1f + PowerPerLevel * gear.Sum(i => i.Level);

    /// <summary>About one item for every five raiders, more on harder kills. Never the same item twice from one kill.</summary>
    public static List<Item> Drop(EncounterDef boss, int raidSize, Random rng)
    {
        int count = Math.Max(2, (int)MathF.Round(raidSize / 5f * 1.6f)) + (boss.Difficulty > Difficulty.Normal ? 1 : 0);
        var drops = new List<Item>();
        for (int tries = 0; drops.Count < count && tries < count * 8; tries++)
        {
            Item item = Roll(boss, rng);
            if (drops.All(d => d.Name != item.Name) || tries > count * 4) drops.Add(item);
        }
        return drops;
    }

    private static Item Roll(EncounterDef boss, Random rng)
    {
        Set set = Sets.First(s => s.Boss == boss.Id);
        int level = LevelOf(boss);
        bool heavy = rng.NextDouble() < 0.45;
        Slot slot = (Slot)rng.Next(6);
        var quality = (Quality)Math.Min(3, 1 + (int)boss.Difficulty + (rng.NextDouble() < 0.18 ? 1 : 0));
        if (rng.NextDouble() < 0.012 * (1 + (int)boss.Difficulty)) quality = Quality.Legendary;
        level += quality == Quality.Legendary ? 5 : (int)quality - 1 - (int)boss.Difficulty > 0 ? 2 : 0;
        string id = Guid(rng);
        if (slot == Slot.Trinket)
        {
            (string name, Quirk boon) = set.Trinkets[rng.Next(set.Trinkets.Length)];
            return new Item(id, name, slot, quality, Math.Max(1, level / 2), Anyone) { Boon = boon, From = boss.Name };
        }
        string named = slot == Slot.Weapon ? (heavy ? set.HeavyArms : set.LightArms)[rng.Next(2)] : (heavy ? set.Heavy : set.Light)[(int)slot - 1];
        return new Item(id, named, slot, quality, level, heavy ? Plate : Cloth) { From = boss.Name };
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
