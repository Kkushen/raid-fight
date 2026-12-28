using RaidFight.Sim;

/// <summary>Whole guilds from the first fight on. What to do between two fights is up to <see cref="Manager"/>, the same script that runs the rival.</summary>
internal static class Careers
{
    private const int Rounds = 120;
    private static readonly int[] Looks = [5, 10, 20, 30, 40, 60, 80, 100, 120];

    internal enum Loots { Best, Evenly, Random, One, SellAll }

    /// <param name="Leader">As in <see cref="Fights.Leaders"/>.</param>
    /// <param name="Rushes">Always the next boss, ready or not. Otherwise the script decides when to go back for gear.</param>
    /// <param name="Plan">The talents of the manager, in order. Null: one of <see cref="Manager.Plans"/>, by seed.</param>
    /// <param name="Farms">Wins every boss so often before going on.</param>
    internal sealed record Way(string Name, int Leader = 2, bool Rushes = false, int Farms = 0, Loots Loot = Loots.Best, bool Hires = true, bool Own = false, string[]? Plan = null);

    private sealed class Seen
    {
        public readonly float[] Beaten = new float[Rounds + 1], Theirs = new float[Rounds + 1], Level = new float[Rounds + 1], Gear = new float[Rounds + 1], Gold = new float[Rounds + 1], Home = new float[Rounds + 1];
        public readonly float[] OwnRating = new float[Rounds + 1], BestOther = new float[Rounds + 1], PartyRating = new float[Rounds + 1], Income = new float[Rounds + 1], Stubborn = new float[Rounds + 1];
        public readonly List<(int Round, int Tier, int Fee, bool Hired)> Board = [];
        public readonly Dictionary<string, int> FirstWin = [], Tries = [];
        public readonly Dictionary<string, float> Money = [];
        public int Bounties, Outings, OutingsWon;
        public void Pay(string what, float gold) => Money[what] = Money.GetValueOrDefault(what) + gold;
    }

    private static Seen Play(Way way, int seed)
    {
        var seen = new Seen();
        Guild g = Guild.FoundFive("Test", seed);
        g.Plan = way.Plan;
        var rng = new Random(seed * 71 + 3);
        if (way.Own)
        {
            g.MakeOwn("Kushen", "pyromancer", "sharp", 3, new() { ["rotation"] = 4, ["footwork"] = 4 });
            g.Assign(g.Party.First(m => m.Role == Role.Ranged), 0);
            g.Assign(g.Own!, 1);
        }
        for (int n = 1; n <= Rounds; n++)
        {
            (EncounterDef boss, bool rests) = Manager.Choose(g);
            EncounterDef? next = Array.Find(Guild.Ladder, e => !g.Kills.ContainsKey(Guild.KeyOf(e)) && g.Locked(e) == "");
            if (way.Rushes && next is not null) (boss, rests) = (next, false);
            if (way.Farms > 0 && next is not null)
            {
                EncounterDef? known = Guild.Ladder.LastOrDefault(e => g.Kills.GetValueOrDefault(Guild.KeyOf(e)) is int k && k > 0 && k < way.Farms && g.Locked(e) == "");
                (boss, rests) = known is null ? (next, false) : (known, true);
            }
            CoLead? hired = null;
            if (Fights.Leaders[way.Leader].Skill is LeadSkill skill)
            {
                hired = g.CoLeader;
                if (hired is null || hired.Skill != skill) g.Staff.Add(new CoLead("test", "Test", "Test", skill) { Group = 1 });
            }
            Fight f = g.Begin(boss, seed * 1000 + n);
            var lead = Fights.Leaders[way.Leader].Autopilot ? new Leader(seed * 1000 + n) : null;
            while (!f.Over && f.Time < 500f) { f.Step(); lead?.Lead(f); }
            string key = Guild.KeyOf(boss);
            if (!g.Kills.ContainsKey(key)) seen.Tries[key] = seen.Tries.GetValueOrDefault(key) + 1;
            g.Stuck = rests || f.Won ? 0 : g.Stuck + 1;
            PullReport r = g.Finish(f);
            if (r.FirstKill) seen.FirstWin[key] = n;
            if (r.Bounty > 0) seen.Bounties++;
            g.Gold += r.Shared; // the leader of a test works for nothing
            seen.Pay("+wins", r.Gold + r.Shared - r.Bounty);
            seen.Pay("+bounties", r.Bounty);
            seen.Pay("+quests", r.Quests.Sum(q => q.Gold) + r.Others.Sum(o => o.Quests.Sum(q => q.Gold)));
            seen.Pay("+other parties", r.Others.Sum(o => o.Gold));
            seen.Pay("+sold", r.Sold);
            (seen.Outings, seen.OutingsWon) = (seen.Outings + r.Others.Count, seen.OutingsWon + r.Others.Count(o => o.Won));
            int fromLoot = g.Gold;
            HandOut(g, way, rng, seen);
            seen.Income[n] = r.Gold + r.Shared + r.Quests.Sum(q => q.Gold) + r.Others.Sum(o => o.Gold + o.Quests.Sum(q => q.Gold)) + r.Sold + g.Gold - fromLoot;
            var board = g.Applicants.Select(a => (a.Id, Guild.TierOf(a.Def), Prices.ForHiring(a))).ToArray();
            Spend(g, way, seen);
            seen.Board.AddRange(board.Select(a => (n, a.Item2, a.Item3, g.Find(a.Id) is not null)));
            if (way.Own && !g.Own!.InParty) { g.Assign(g.Party.Where(m => m.Role is Role.Ranged or Role.Melee).MinBy(m => Guild.Rating(m.Def))!, 0); g.Assign(g.Own, 1); }
            if (way.Own && g.RaidSize > 0 && !g.Own!.InRaid) { if (g.Raid.Count() >= g.RaidSize) g.PickForRaid(g.Raid.Last(m => m.Role is Role.Ranged or Role.Melee), false); g.PickForRaid(g.Own, true); }

            seen.Beaten[n] = g.Beaten; seen.Theirs[n] = g.Rival!.Beaten; seen.Gold[n] = g.Gold; seen.Home[n] = g.Home;
            Member[] five = [.. (g.RaidSize > 0 ? g.Raid : g.Party)];
            seen.Level[n] = (float)five.Average(m => Guild.LevelOf(m)); seen.Gear[n] = five.Average(m => m.GearLevel);
            seen.Stubborn[n] = 100f * five.Count(m => m.Gear.Exists(i => i.Boon == Quirk.CheatDeath)) / five.Length;
            seen.PartyRating[n] = five.Average(m => Guild.Rating(m.Def));
            if (way.Own) { seen.OwnRating[n] = Guild.Rating(g.Own!.Def); seen.BestOther[n] = g.Members.Where(m => !m.IsOwn).Max(m => Guild.Rating(m.Def)); }
        }
        return seen;
    }

    private static void HandOut(Guild g, Way way, Random rng, Seen seen)
    {
        if (way.Loot == Loots.Best) return; // the script does that by itself
        int before = g.Gold;
        if (way.Loot == Loots.SellAll) foreach (Item i in g.Unclaimed.ToArray()) g.Sell(i);
        if (way.Loot == Loots.Evenly) g.ShareEvenly();
        if (way.Loot is Loots.Random or Loots.One)
            foreach (Item i in g.Unclaimed.ToArray())
            {
                Member[] fit = [.. g.Members.Where(m => (m.InParty || m.InRaid) && i.Suits(m.Wears))];
                if (way.Loot == Loots.One) fit = [.. fit.Where(m => m.Gain(i) > 0).OrderByDescending(m => m.GearLevel).Take(1)]; // whoever already has most
                if (fit.Length > 0) g.Award(i, fit[rng.Next(fit.Length)]);
            }
        seen.Pay("+sold", g.Gold - before);
    }

    private static void Spend(Guild g, Way way, Seen seen)
    {
        int before = g.Gold, home = g.Home;
        HashSet<string> had = [.. g.Members.Select(m => m.Id)], staff = [.. g.Staff.Select(l => l.Id)];
        Dictionary<string, int> fees = g.Applicants.ToDictionary(a => a.Id, Prices.ForHiring), drills = g.Members.ToDictionary(m => m.Id, m => m.Drills);
        int taught = g.Staff.Sum(l => l.Drills.Count);
        if (!way.Hires) g.Applicants.Clear();
        Manager.Tend(g);
        float hall = g.Home > home ? Guild.Halls[g.Home].Price : 0, hires = g.Members.Where(m => !had.Contains(m.Id)).Sum(m => fees.GetValueOrDefault(m.Id));
        float lessons = g.Members.Where(m => m.Drills > drills.GetValueOrDefault(m.Id)).Sum(m => Prices.ForDrill(m.Drills - 1)), leaders = g.Staff.Where(l => !staff.Contains(l.Id)).Sum(l => l.Fee);
        seen.Pay("-halls", hall); seen.Pay("-raiders", hires); seen.Pay("-lessons", lessons); seen.Pay("-co-leaders", leaders);
        seen.Pay("-gear and the rest", before - g.Gold - hall - hires - lessons - leaders);
    }

    /// <param name="only">Words of which the name of a way has to have one. Empty: all of them.</param>
    public static void Compare(int guilds, string[] only)
    {
        Way[] ways =
        [
            new("an ordinary player"), new("nobody calls anything", Leader: 0), new("perfect calls", Leader: 4),
            new("ordinary, always the next boss", Rushes: true), new("perfect calls, always the next boss", Leader: 4, Rushes: true),
            new("ordinary, every boss 6 times first", Farms: 6), new("nobody calls, every boss 6 times first", Leader: 0, Farms: 6),
            new("loot evenly", Loot: Loots.Evenly), new("loot at random", Loot: Loots.Random), new("all loot to the best dressed", Loot: Loots.One), new("all loot is sold", Loot: Loots.SellAll),
            new("never hires", Hires: false), new("with their own raider", Own: true),
            new("manager: no talents", Plan: []), new("manager: fight", Plan: Manager.Plans[0]), new("manager: purse", Plan: Manager.Plans[1]), new("manager: roster", Plan: Manager.Plans[2]),
        ];
        if (only.Length > 0) ways = [.. ways.Where(w => only.Any(w.Name.Contains))];
        var all = new Seen[ways.Length][];
        for (int i = 0; i < ways.Length; i++) all[i] = new Seen[guilds];
        Parallel.For(0, ways.Length * guilds, i => all[i / guilds][i % guilds] = Play(ways[i / guilds], i % guilds));

        for (int w = 0; w < ways.Length; w++)
        {
            Seen[] seen = all[w];
            float At(Func<Seen, float[]> of, int n) => seen.Average(s => of(s)[n]);
            Console.WriteLine($"\n=== {ways[w].Name} ({guilds} guilds)");
            Console.WriteLine($"{"after round",-18}{string.Join("", Looks.Select(n => $"{n,7}"))}");
            void Line(string name, Func<Seen, float[]> of, string form = "0.0") => Console.WriteLine($"{name,-18}{string.Join("", Looks.Select(n => $"{At(of, n).ToString(form),7}"))}");
            Line("bosses beaten", s => s.Beaten); Line("by the rival", s => s.Theirs); Line("level", s => s.Level); Line("gear level", s => s.Gear); Line("how well they play", s => s.PartyRating, "0.00"); Line("gold left", s => s.Gold, "0"); Line("hall", s => s.Home); Line("% who cheat death", s => s.Stubborn, "0");
            Console.WriteLine($"{"income a round",-18}{string.Join("", Looks.Select((n, i) => { int from = i == 0 ? 1 : Looks[i - 1] + 1; return $"{Enumerable.Range(from, n - from + 1).Average(k => At(s => s.Income, k)),7:0}"; }))}");
            for (int tier = 0; tier < 3; tier++)
                Console.WriteLine($"{Guild.Tiers[tier] + ", fee/hired",-18}{string.Join("", Looks.Select((n, i) => { int from = i == 0 ? 1 : Looks[i - 1] + 1; var b = seen.SelectMany(s => s.Board).Where(x => x.Tier == tier && x.Round >= from && x.Round <= n).ToArray(); return $"{(b.Length == 0 ? "-" : $"{b.Average(x => x.Fee):0}/{(float)b.Count(x => x.Hired) / guilds:0.0}"),7}"; }))}");
            if (ways[w].Own) { Line("their own plays", s => s.OwnRating, "0.00"); Line("best of the others", s => s.BestOther, "0.00"); }
            Console.WriteLine("gold: " + string.Join(", ", seen.SelectMany(s => s.Money).GroupBy(m => m.Key).Select(m => $"{m.Key} {m.Sum(x => x.Value) / guilds:0}")) + $". {seen.Average(s => s.Bounties):0.0} bounties. Other parties went out {seen.Average(s => s.Outings):0} times and won {seen.Average(s => s.OutingsWon):0}");
            foreach (Difficulty d in Enum.GetValues<Difficulty>())
                foreach (bool raid in new[] { false, true })
                {
                    string[] of = [.. Guild.Ladder.Where(e => e.Difficulty == d && Guild.IsRaid(e) == raid).Select(Guild.KeyOf)];
                    int tries = seen.Sum(s => of.Sum(k => s.Tries.GetValueOrDefault(k))), wins = seen.Sum(s => of.Count(s.FirstWin.ContainsKey));
                    if (tries > 0) Console.WriteLine($"{d} {(raid ? "raids" : "for five")}: {100f * wins / tries:0}% of the fights against bosses they had not beaten yet are won");
                }
            Console.WriteLine("first win, half of those who got there by round (share of guilds, tries): " + string.Join(", ", Guild.Ladder.Select(Guild.KeyOf).Where(k => seen.Any(s => s.FirstWin.ContainsKey(k))).Select(k =>
            {
                int[] at = [.. seen.Where(s => s.FirstWin.ContainsKey(k)).Select(s => s.FirstWin[k]).Order()];
                return $"{k.Replace("/Normal", "")} {at[at.Length / 2]} ({100 * at.Length / guilds}%, {seen.Where(s => s.FirstWin.ContainsKey(k)).Average(s => s.Tries[k]):0.0})";
            })));
        }
    }
}
