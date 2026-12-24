namespace RaidFight.Sim;

/// <summary>Who shows up on raid night.</summary>
public static class Roster
{
    /// <summary>Five familiar faces from Dungeon Manager, each with their own way of playing badly.</summary>
    public static readonly RaiderDef[] Starting =
    [
        new("varedan", "Varedan", "dawnguard", Role.Tank, 150f, new(0.75f, 0.3f, 0.85f, 0.9f) { Rotation = 0.6f, Footwork = 0.55f })
        {
            Temper = "Rock", Talents = ["dawnguard_oath", "dawnguard_answer", "dawnguard_edge", "dawnguard_braced", "dawnguard_thick", "dawnguard_warm"], Bonds = [new("mythmaster", 0.7f), new("wurstbrot", 0.4f)],
        },
        new("mythmaster", "Mythmaster", "wildkeeper", Role.Healer, 100f, new(0.8f, 0.35f, 0.6f, 0.8f) { Rotation = 0.7f, Footwork = 0.65f })
        {
            Temper = "Perfectionist", Talents = ["wildkeeper_green", "wildkeeper_germinate", "wildkeeper_sap", "wildkeeper_swiftmend", "wildkeeper_buds", "wildkeeper_roots"], Bonds = [new("cruella", -0.4f)],
        },
        new("wurstbrot", "Wurstbrot", "shadowblade", Role.Melee, 90f, new(0.4f, 0.65f, 0.7f, 0.45f) { Rotation = 0.35f, Footwork = 0.45f })
        {
            Temper = "Brawler", Talents = ["shadowblade_keen", "shadowblade_deep", "shadowblade_stab", "shadowblade_smoke", "shadowblade_cold", "shadowblade_marked"], Bonds = [new("yolofant", 0.8f)],
        },
        new("cruella", "Cruella", "pyromancer", Role.Ranged, 100f, new(0.7f, 0.95f, 0.55f, 0.35f) { Rotation = 0.9f, Footwork = 0.75f })
        {
            Temper = "Diva", Talents = ["pyromancer_heat", "pyromancer_fourth", "pyromancer_hands", "pyromancer_steps", "pyromancer_fuel", "pyromancer_long"], Bonds = [new("yolofant", -0.7f)],
        },
        new("yolofant", "Yolofant", "ranger", Role.Ranged, 90f, new(0.5f, 0.5f, 0.2f, 0.7f) { Rotation = 0.6f, Footwork = 0.65f })
        {
            Temper = "Nervous wreck", Talents = ["ranger_aim", "ranger_steady", "ranger_arrows", "ranger_jump", "ranger_eye", "ranger_mark"],
        },
    ];

    private sealed record Archetype(string Temper, float Awareness, float Greed, float Composure, float Discipline);

    private static readonly Archetype[] Archetypes =
    [
        new("Veteran", 0.8f, 0.35f, 0.8f, 0.7f),
        new("Hothead", 0.55f, 0.85f, 0.35f, 0.35f),
        new("Soldier", 0.6f, 0.25f, 0.65f, 0.95f),
        new("Daydreamer", 0.25f, 0.4f, 0.7f, 0.6f),
        new("Diva", 0.7f, 0.95f, 0.5f, 0.3f),
        new("Nervous wreck", 0.65f, 0.3f, 0.15f, 0.75f),
        new("Joker", 0.45f, 0.6f, 0.75f, 0.4f),
        new("Rock", 0.5f, 0.3f, 0.95f, 0.8f),
        new("Perfectionist", 0.85f, 0.5f, 0.45f, 0.85f),
        new("Newcomer", 0.35f, 0.5f, 0.35f, 0.85f),
        new("Meter-watcher", 0.65f, 0.9f, 0.6f, 0.55f),
        new("Night owl", 0.4f, 0.45f, 0.6f, 0.5f),
    ];

    private static readonly string[] Names =
    [
        "Aldric", "Anniki", "Ashka", "Bramble", "Brunhild", "Bubbles", "Cassia", "Cindra", "Corvin", "Dagny",
        "Dorn", "Edda", "Elowen", "Embry", "Falk", "Fennick", "Fizz", "Gerta", "Grimbold", "Gustav",
        "Hakon", "Hexa", "Hilda", "Ignatz", "Ilka", "Isolde", "Jorunn", "Juno", "Kaelis", "Kiki",
        "Krumel", "Lorcan", "Lumi", "Magda", "Mirko", "Moss", "Nettle", "Nila", "Nubsi", "Oda",
        "Orrin", "Ottokar", "Pascha", "Perrin", "Pip", "Quill", "Ragna", "Ravenna", "Rollo", "Runa",
        "Sable", "Schnitzel", "Selma", "Sigurd", "Snorri", "Sorrel", "Tamsin", "Thilo", "Thrain", "Tilda",
        "Ulf", "Ursel", "Vael", "Vesper", "Viggo", "Waldo", "Wilma", "Wren", "Xander", "Yara",
        "Ylva", "Yorick", "Zadok", "Zenzi", "Zilla", "Zwiebel",
    ];

    /// <summary>For the many who look for a guild in the small game. Kept apart, so that seeded raids stay what they are.</summary>
    private static readonly string[] MoreNames =
    [
        "Aelis", "Agnar", "Alrik", "Amara", "Anselm", "Arvid", "Asta", "Badger", "Balder", "Barnaby", "Bavaria", "Beatrix", "Benno", "Biscuit", "Bjarne", "Blaubart",
        "Bosse", "Brezel", "Brie", "Caspar", "Celeste", "Chugs", "Clovis", "Cosima", "Critney", "Damaris", "Darius", "Ditmar", "Drizzle", "Eberhard", "Eirik", "Elric",
        "Emmerich", "Enid", "Esker", "Fabian", "Faelan", "Fergus", "Finja", "Flicker", "Freya", "Frieda", "Gandolf", "Garrick", "Gisela", "Gnocchi", "Goose", "Greta",
        "Gunnar", "Halla", "Hanno", "Harald", "Heidrun", "Hobb", "Holger", "Ida", "Imke", "Ingrid", "Isbert", "Ivo", "Jasper", "Jette", "Jorik", "Kasimir",
        "Katla", "Keela", "Knut", "Konrad", "Kragen", "Lagertha", "Leif", "Lenka", "Leopold", "Liesel", "Linnea", "Lootje", "Ludo", "Maelis", "Malte", "Mandrake",
        "Marlow", "Mathis", "Meatball", "Merle", "Mina", "Morten", "Muffin", "Nadja", "Nemo", "Nestor", "Njord", "Noodle", "Odette", "Olaf", "Oskar", "Otis",
        "Palina", "Pepper", "Petra", "Pickle", "Pretzel", "Quentin", "Ragnar", "Rasmus", "Rhea", "Rika", "Roderick", "Rosalind", "Ruben", "Rufus", "Saga", "Sander",
        "Schorsch", "Selim", "Sigrid", "Silas", "Solveig", "Spud", "Stellan", "Svea", "Tabitha", "Talia", "Tarek", "Teodor", "Tjark", "Toffel", "Torben", "Torvi",
        "Trudi", "Tuck", "Udo", "Ulrike", "Uwe", "Valka", "Veit", "Veronika", "Vidar", "Volker", "Waltraud", "Wendel", "Wiebke", "Wido", "Wolfram", "Yannick",
        "Ygritta", "Yusuf", "Zacharias", "Zelda", "Ziggy", "Zora",
    ];

    /// <summary>Somebody of this class for the pool of raiders, untalented yet.</summary>
    internal static RaiderDef Newcomer(Random rng, ClassDef cls, HashSet<string> taken)
    {
        float good = Quality(rng);
        RaiderDef who = Person(cls, FreeName(rng, taken, [.. Names, .. MoreNames]), (good - Personality.Usual) * 0.6f, 0f, rng);
        return who with { Talents = [], Personality = Practised(who.Personality, good, rng) };
    }

    /// <summary>Most are all right, a good few are bad, and one of five is really good.</summary>
    private static float Quality(Random rng) => rng.NextSingle() switch { < 0.35f => 0.32f, < 0.8f => 0.58f, _ => 0.87f };

    /// <summary>How well they play their class and how well they move. Nobody is equally good at both.</summary>
    private static Personality Practised(Personality p, float good, Random rng)
    {
        float Around() => Math.Clamp(good + (rng.NextSingle() - 0.5f) * 0.24f, 0.1f, 1f);
        return p with { Rotation = Around(), Footwork = Around() };
    }

    /// <summary>For people from before that was known about anybody. The same person always turns out the same.</summary>
    internal static Personality Completed(RaiderDef who)
    {
        if (Array.Find(Starting, r => r.Id == who.Id) is RaiderDef old) return who.Personality with { Rotation = old.Personality.Rotation, Footwork = old.Personality.Footwork };
        var rng = new Random(who.Id.Aggregate(17, (sum, c) => unchecked(sum * 31 + c)));
        return Practised(who.Personality, Quality(rng), rng);
    }

    /// <summary>A raid of 1 to 40 with sensible roles, different people, talents, friendships and rivalries. Same seed, same raid.</summary>
    public static RaiderDef[] Generate(int seed, int size)
    {
        if (size is < 1 or > Fight.MaxRaiders) throw new ArgumentOutOfRangeException(nameof(size));
        var rng = new Random(seed);
        var names = (string[])Names.Clone();
        rng.Shuffle(names);

        int tanks = size < 8 ? 1 : size < 30 ? 2 : rng.Next(3, 5);
        int healers = size < 8 ? Math.Min(1, size - 1) : size < 15 ? rng.Next(2, 4) : size < 30 ? rng.Next(4, 6) : rng.Next(8, 10);
        // Some groups simply play better than others, and some nights start in a better mood.
        float skill = ((float)rng.NextDouble() - 0.5f) * 0.3f, mood = ((float)rng.NextDouble() - 0.5f) * 0.3f;
        int damage = size - tanks - healers;
        int melee = (int)MathF.Round(damage * (0.28f + (float)rng.NextDouble() * 0.12f));

        var raid = new List<RaiderDef>(size);
        AddRole(Role.Tank, tanks);
        AddRole(Role.Healer, healers);
        AddRole(Role.Melee, melee);
        AddRole(Role.Ranged, damage - melee);
        return AddBonds(raid, rng);

        void AddRole(Role role, int count)
        {
            ClassDef[] classes = Classes.All.Where(c => c.Role == role).ToArray();
            for (int i = 0; i < count; i++)
            {
                if (i % classes.Length == 0) rng.Shuffle(classes); // every class once before any twice
                raid.Add(Person(classes[i % classes.Length], names[raid.Count], skill, mood, rng));
            }
        }
    }

    /// <summary>One more person looking for a guild. Their name is added to <paramref name="taken"/>.</summary>
    public static RaiderDef Stranger(Random rng, Role role, float skill, HashSet<string> taken)
    {
        ClassDef[] classes = Classes.All.Where(c => c.Role == role).ToArray();
        string name = FreeName(rng, taken);
        return Person(classes[rng.Next(classes.Length)], name, skill, 0f, rng);
    }

    /// <summary>A name that is not in <paramref name="taken"/> yet. It is afterwards.</summary>
    internal static string FreeName(Random rng, HashSet<string> taken, string[]? names = null)
    {
        names ??= Names;
        string[] free = names.Where(n => !taken.Contains(n)).ToArray();
        string name = free.Length > 0 ? free[rng.Next(free.Length)] : $"{names[rng.Next(names.Length)]} {taken.Count}";
        taken.Add(name);
        return name;
    }

    private static RaiderDef Person(ClassDef cls, string name, float skill, float mood, Random rng)
    {
        Archetype a = Archetypes[rng.Next(Archetypes.Length)];
        float Vary(float around) => Math.Clamp(around + ((float)rng.NextDouble() - 0.5f) * 0.24f, 0.05f, 0.98f);
        return new RaiderDef(name.ToLowerInvariant(), name, cls.Id, cls.Role, MathF.Round(cls.MaxHp * (0.96f + (float)rng.NextDouble() * 0.08f)),
            new Personality(Vary(a.Awareness + skill), Vary(a.Greed), Vary(a.Composure + skill * 0.5f), Vary(a.Discipline + skill * 0.5f)))
        {
            Temper = a.Temper,
            Morale = Math.Clamp(0.45f + mood + (float)rng.NextDouble() * 0.35f, 0.1f, 1f),
            Talents = cls.Tree.Select(row => row[rng.Next(row.Length)].Id).ToArray(),
        };
    }

    private static RaiderDef[] AddBonds(List<RaiderDef> raid, Random rng)
    {
        var bonds = raid.Select(_ => new List<Bond>()).ToArray();
        int n = raid.Count;
        for (int i = 0; i < n; i++)
        for (int j = i + 1; j < n; j++)
        {
            // About two friends and one rival each, whatever the size. Rivals mostly do the same job.
            bool sameRole = raid[i].Role == raid[j].Role;
            double roll = rng.NextDouble() * (n - 1), strength = 0.35 + rng.NextDouble() * 0.6;
            float value = roll < 1.6 ? (float)strength : roll > n - 1 - (sameRole ? 1.8 : 0.4) ? -(float)strength : 0f;
            if (value == 0f) continue;
            bonds[i].Add(new Bond(raid[j].Id, value));
            bonds[j].Add(new Bond(raid[i].Id, value));
        }
        return raid.Select((r, i) => r with { Bonds = bonds[i] }).ToArray();
    }
}
