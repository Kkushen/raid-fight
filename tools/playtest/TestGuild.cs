using RaidFight.Sim;
using Tests;

/// <summary>
/// Guilds that stand right in front of a raid boss, so that nobody has to play ten bosses to try one. Everybody has the level, training and gear
/// the stage of the boss is made for, and the bosses before it are beaten. test.cmd copies them to where the player's own saves are not.
/// </summary>
internal static class TestGuild
{
    /// <param name="Size">Of the raid: 10 lives in the Longhouse, 20 in the Great Hall.</param>
    private sealed record Kind(string File, string Boss, int Size, int Level, int Gear, bool Known = false);

    private static readonly Kind[] Kinds =
    [
        new("torrick", "morvane", 10, 6, 5), new("hedda", "ysolde", 10, 7, 6), new("barrow", "gravemaw", 10, 8, 7), new("skerry", "voltharax", 10, 9, 8),
        new("great-hall", "voltharax", 20, 10, 9, Known: true),
    ];

    private const int Seeds = 24, Fights = 200, Fair = 62; // percent, what StageTests expects of raids of ten

    public static void Write(string folder)
    {
        Directory.CreateDirectory(folder);
        foreach (Kind k in Kinds)
        {
            // Some raids are luckier than others. The one for which the boss is as hard as he should be is written.
            (string Save, int Wins)[] all = [.. Enumerable.Range(1, Seeds).Select(seed => Make(k, seed).Save()).Select(save => (save, Wins(save, k.Boss))).OrderBy(x => Math.Abs(100 * x.Item2 / Fights - Fair))];
            (string save, int wins) = all[0];
            File.WriteAllText(Path.Combine(folder, k.File + ".json"), save);
            Guild g = Guild.Load(save);
            Console.WriteLine($"{k.File,-11} {g.Members.Count} raiders, {g.Raid.Count()} in the raid, level {g.Raid.Average(m => Guild.LevelOf(m)):0.0}, gear {g.Raid.Average(m => m.GearLevel):0.0}, " +
                $"an ordinary player wins {100f * wins / Fights:0}% (others {100f * all.Min(x => x.Wins) / Fights:0} to {100f * all.Max(x => x.Wins) / Fights:0}%), {save.Length / 1024} KB");
        }
    }

    private static int Wins(string save, string boss)
    {
        EncounterDef against = Encounters.Get(boss);
        return Enumerable.Range(1, Fights).AsParallel().Count(seed =>
        {
            Fight f = Guild.Load(save).Begin(against, seed);
            Play(f, seed);
            return f.Won;
        });
    }

    private static void Play(Fight f, int seed)
    {
        var leader = new Leader(seed);
        while (!f.Over && f.Time < 500f) { f.Step(); leader.Lead(f); }
    }

    private static Guild Make(Kind k, int seed)
    {
        Guild g = Guild.FoundFive("Test guild", seed);
        (g.Home, g.Gold) = (k.Size > 10 ? 2 : 1, 500);
        int stage = Stages.Of(Encounters.Get(k.Boss));
        foreach (EncounterDef e in Stages.All.SelectMany(s => s.Bosses).Where(e => Stages.Of(e) < stage || k.Known)) g.Kills[Guild.KeyOf(e)] = 1;

        g.Members = [.. People(k, seed)];
        for (int i = 0; i < g.Members.Count; i++) g.Members[i].InParty = false;
        foreach (Member m in g.Suggest(Guild.PartySize)) m.InParty = true;
        foreach (Member m in g.Pool.Concat(g.Applicants)) m.Xp = Prices.XpAt(Math.Max(1, k.Level - 2));

        // One won evening fills the shop, the board and the news as they would be by now.
        EncounterDef before = Stages.All[(k.Known ? stage : stage - 1) - 1].Bosses[0];
        g.FillRaid();
        for (int n = 1; g.Rounds.Count == 0; n++)
        {
            Fight f = g.Begin(before, seed * 1000 + n);
            Play(f, seed * 1000 + n);
            if (f.Won) g.Finish(f);
        }
        g.Unclaimed.Clear();
        g.Supplies.Clear();
        foreach (Member m in g.Members) (m.Xp, m.Mood, m.Kills, m.Deaths) = (Prices.XpAt(k.Level), 0.8f, 0, 0);
        g.StoryTold = [.. Story.Chapters.Where(c => g.Kills.ContainsKey($"{c.Boss}/{c.Difficulty}")).Select(c => c.Id)];
        g.Log = [new(NewsKind.Info, "This is a test guild. Your own guild stays as it is, whatever happens here.")];
        g.FillRaid();
        return g;
    }

    /// <summary>The raid, and a few for the bench.</summary>
    private static IEnumerable<Member> People(Kind k, int seed)
    {
        var names = new HashSet<string>();
        for (int ten = 0, left = k.Size + 4; left > 0; ten++)
            foreach (RaiderDef r in Party.Ten(k.Level, k.Gear, seed * 10 + ten))
            {
                if (left == 0 || !names.Add(r.Name)) continue;
                left--;
                var rng = new Random(seed * 7919 + left);
                Wearer wears = Classes.Get(r.Class).Wears;
                Item[] worn = Party.Worn(r, k.Gear, rng);
                EncounterDef from = Stages.All[k.Gear - 1].Bosses[0];
                Item? trinket = null;
                while (trinket is null) trinket = Loot.Drop(from, [wears], rng).Find(i => i.Slot == Slot.Trinket);
                yield return new Member { Def = r with { Boons = Quirk.None, Power = 1f, Stats = default }, Xp = Prices.XpAt(k.Level), Ranks = r.Ranks.ToDictionary(x => x.Key, x => x.Value), Gear = [.. worn, trinket] };
            }
    }
}
