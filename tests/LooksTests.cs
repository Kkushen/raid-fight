using System.Text.RegularExpressions;
using RaidFight.Sim;

namespace Tests;

/// <summary>Whoever is in the rules can also be seen. Reads the sources of the Unreal side, so a forgotten part shows up here and not in the game.</summary>
public class LooksTests
{
    private static readonly string Heroes = Code("Looks.cpp"), Colours = Code("PaintedHud.cpp"), Sheets = Code("BossLooks.cpp");
    private static readonly HashSet<string> Symbols = [.. BridgeTests.Source("unreal", "Interface", "symbols.txt").Split('\n').SelectMany(l => l.Split('|')[0].Split(' ')).Select(n => n.Split(':')[0])];

    private static string Code(string file) => BridgeTests.Source("unreal", "Source", "Raid", "Private", file);

    /// <summary>Everybody a boss brings along: pups, twins, blocks of ice.</summary>
    private static IEnumerable<string> HelpersOf(EncounterDef boss)
    {
        IEnumerable<EnemyDef> By(IEnumerable<Piece> pieces) => pieces.SelectMany(p => p.GetType().GetProperties().Select(x => x.GetValue(p)).OfType<EnemyDef>()).SelectMany(e => With(e));
        IEnumerable<EnemyDef> With(EnemyDef e) => By(e.Abilities.SelectMany(a => a.OnStart.Concat(a.OnFinish))).Prepend(e);
        return With(boss.Boss).Concat(By(boss.Phases.SelectMany(p => p.OnEnter))).Select(e => e.Id).Where(id => id != boss.Id).Distinct();
    }

    private static bool IsFigure(string look)
    {
        if (look == "Ice") return true;
        string[] parts = look.Split('/');
        string hero = Regex.Match(Heroes, $@"\{{ TEXT\(""{parts[0]}""\), \{{(.*?)\}} \}},", RegexOptions.Singleline).Groups[1].Value;
        return hero.Contains($"{{ TEXT(\"{parts[1]}\"), TEXT(");
    }

    [Fact]
    public void EveryBossAndHelperHasASheet()
    {
        var rows = Regex.Matches(Sheets, @"^\t\t\{ TEXT\(""(\w+)""\),\s+\{ TEXT\(""([\w/]+)""\), ([\d.]+)f, TEXT\(""([0-9a-f]{6})""\)(.*)", RegexOptions.Multiline)
            .ToDictionary(m => m.Groups[1].Value, m => (Look: m.Groups[2].Value, Extras: m.Groups[5].Value));
        Assert.All(Encounters.All, boss =>
        {
            string[] helpers = [.. HelpersOf(boss)];
            Assert.All(helpers.Prepend(boss.Id), id =>
            {
                Assert.True(rows.ContainsKey(id), $"{id} has no row in BossLooks.cpp");
                Assert.True(IsFigure(rows[id].Look), $"{id} should look like {rows[id].Look}, which is not in Looks.cpp");
                Assert.Contains($"boss/{id}", Symbols);
            });
            Assert.Equal(helpers.Order(), Regex.Matches(rows[boss.Id].Extras.Split("//")[0], @"TEXT\(""(\w+)""\)").Select(m => m.Groups[1].Value).Order());
        });
        Assert.Empty(rows.Keys.Except(Encounters.All.SelectMany(b => HelpersOf(b).Prepend(b.Id))));
    }

    [Fact]
    public void EveryBossRoarsWhenTheFightTurnsAndAFewChangeTheLight()
    {
        string[] turns = [.. Regex.Matches(Sheets, @"^\t\t\{ TEXT\(""(\w+)""\),\s+\{ \w+,", RegexOptions.Multiline).Select(m => m.Groups[1].Value)];
        Assert.InRange(turns.Length, 1, 4);
        Assert.Empty(turns.Except(Encounters.All.Select(b => b.Id)));
        string art = Code("SpellArt.cpp");
        Assert.All(Regex.Matches(Sheets, @"TEXT\(""(turned_\w+)""\)").Select(m => m.Groups[1].Value), id => Assert.Contains($".Spell = TEXT(\"{id}\")", art));
        Assert.All(Encounters.All.Select(b => b.Id), id => Assert.Contains($".Spell = TEXT(\"phase:{id}\")", art));
    }

    [Fact]
    public void EveryClassHasFiguresAColourAndASymbol()
    {
        string portraits = Code("Portraits.cpp");
        Assert.All(Classes.All, c =>
        {
            string looks = Regex.Match(Heroes, $@"\{{ TEXT\(""{c.Id}""\), \{{(.*?)\}} \}}").Groups[1].Value;
            string[] figures = [.. Regex.Matches(looks, @"TEXT\(""([\w/]+)""\)").Select(m => m.Groups[1].Value)];
            Assert.NotEmpty(figures);
            Assert.All(figures, f => Assert.Contains($"TEXT(\"{f}\")", portraits));
            Assert.All(figures, f => Assert.True(IsFigure(f), $"{c.Id} should look like {f}, which is not in Looks.cpp"));
            Assert.Matches($@"TEXT\(""{c.Id}""\), TEXT\(""[0-9a-f]{{6}}""\)", Colours);
            Assert.Contains($"class/{c.Id}", Symbols);
        });
    }

    private static void PaintedItem(string name) => PaintedImage("Gear", name);

    private static void PaintedImage(string folder, string name)
    {
        string key = name.ToLowerInvariant().Replace(' ', '_');
        string path = BridgeTests.Find("unreal", "Interface", folder, key + ".png");
        using var image = File.OpenRead(path);
        Span<byte> header = stackalloc byte[26];
        image.ReadExactly(header);
        Assert.True(header[25] == 6, $"{name} needs an RGBA PNG for the painted background");
    }

    [Fact]
    public void EverySupplyHasAPicture() => Assert.All(Guild.Offers, offer => PaintedItem(offer.Name));

    [Fact]
    public void EverythingABossCarriesHasAPicture()
    {
        Wearer[] everybody = [.. Classes.All.Select(c => c.Wears)];
        Assert.All(Encounters.All, boss =>
        {
            var names = Enumerable.Range(0, 300).SelectMany(seed => Loot.Drop(boss, everybody, new Random(seed))).Select(i => i.Name).ToHashSet();
            Assert.Equal(15, names.Count);
            Assert.All(names, PaintedItem);
        });
    }

    [Fact]
    public void EveryQuestHasAPicture()
    {
        Assert.All(Enum.GetValues<QuestKind>(), kind =>
        {
            string name = kind == QuestKind.Star ? "a song" : new Quest("quest", kind, 1, 1).Name.ToLowerInvariant(); // whoever it is about
            PaintedImage("Quests", name);
        });
    }

    [Fact]
    public void EveryTalentOfTheManagerHasAPicture()
    {
        string spells = Path.GetDirectoryName(BridgeTests.Find("unreal", "Interface", "Spells", "fireball.jpg"))!;
        Assert.All(ManagerTalents.All, t =>
        {
            string name = t.Name.ToLowerInvariant().Replace(' ', '_');
            Assert.Contains(name, Symbols);
            Assert.True(File.Exists(Path.Combine(spells, name + ".jpg")), $"no picture of {t.Name}");
        });
    }

    [Fact]
    public void EveryKindOfGroundHasAPicture()
    {
        string pictures = Path.GetDirectoryName(BridgeTests.Find("unreal", "Interface", "Ground", "get_out.jpg"))!;
        string[] kinds = [.. Regex.Matches(Code("Ground.cpp"), @"\{ EGround::\w+, TEXT\(""(\w+)""\)").Select(m => m.Groups[1].Value)];
        Assert.True(kinds.Length >= 8, "the table in Ground.cpp looks different now");
        Assert.All(kinds, kind => Assert.True(File.Exists(Path.Combine(pictures, kind + ".jpg")), $"no picture of {kind}")); // the game reads no other format
    }
}
