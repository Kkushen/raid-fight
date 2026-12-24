namespace RaidFight.Sim;

/// <summary>What a class pays with. Mana lasts a fight, energy comes back by itself, focus has to be earned, rage comes from hits.</summary>
public enum Resource { None, Mana, Energy, Focus, Rage }

/// <summary>A class: its kit in order of preference, and six rows of talents of which they get one each: a boost, style, a boost, help, a boost, big change.</summary>
public sealed record ClassDef(string Id, string Name, Role Role, float MaxHp, string Text, SpellDef[] Kit, TalentDef[][] Tree)
{
    public const float FullFuel = 100f;

    /// <summary>At least this long between two abilities.</summary>
    public float Pace { get; init; } = 1.5f;
    public Resource Resource { get; init; }
    public float StartsWith { get; init; } = FullFuel;
    public float ComesBack { get; init; }        // a second
    public float HitGives { get; init; }         // for every hit they take
    public bool UpClose { get; init; }           // a healer who stands with the melee
    /// <summary>The second, small resource, if they have one, such as embers. Counted one by one, from 0.</summary>
    public string Charges { get; init; } = "";
    public int MostCharges { get; init; }
    public float ChargeEvery { get; init; }      // seconds until one comes by itself, 0 = never
    /// <summary>Their emergency defence: what it is called and how long it lasts.</summary>
    public string Defence { get; init; } = "Defensive";
    public float DefenceLasts { get; init; } = 6f;
    public Quirk Quirks { get; init; }           // in their blood, without a talent

    /// <summary>The one main stat they use. Most classes have the usual one of their role.</summary>
    public MainStat Main { get; init; } = Role switch { Role.Tank => MainStat.Strength, Role.Melee => MainStat.Agility, _ => MainStat.Intellect };
    internal Taste Taste { get; init; } = new(1f, 0.9f);
    public Wearer Wears => new(Main, (Main, Role) switch
    {
        (_, Role.Tank) => WeaponKind.Shield,
        (MainStat.Strength, _) => WeaponKind.TwoHander,
        (MainStat.Agility, Role.Ranged) => WeaponKind.Bow,
        (MainStat.Agility, _) => WeaponKind.Blades,
        _ => WeaponKind.Staff,
    });

    public TalentDef Talent(string id)
    {
        foreach (TalentDef[] row in Tree)
        foreach (TalentDef t in row)
            if (t.Id == id) return t;
        throw new ArgumentException($"{Name} has no talent '{id}'.");
    }
}

/// <summary>Every class there is, in the order in which the game lists them. Each has a file of its own.</summary>
public static class Classes
{
    public static readonly ClassDef[] All =
    [
        Dawnguard.Class, Wildkeeper.Class, Shadowblade.Class, Pyromancer.Class, Ranger.Class, Nightfang.Class, Lightbringer.Class, Reaver.Class, Sunwing.Class,
        Revenant.Class, Tinker.Class, Warden.Class, Stormkeeper.Class, Painbearer.Class, Tidecaller.Class, Frostweaver.Class, Hexweaver.Class,
    ];

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, ClassDef> ById = new(All.Select(c => KeyValuePair.Create(c.Id, c)));

    /// <summary>One more class that nobody meets by chance. For trying things out.</summary>
    public static void Add(ClassDef cls) => ById[cls.Id] = cls;

    public static ClassDef? Find(string id) => ById.GetValueOrDefault(id);

    public static ClassDef Get(string id) => Find(id) ?? throw new ArgumentException($"There is no class '{id}'.");
}
