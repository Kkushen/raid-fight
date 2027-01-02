namespace RaidFight.Sim;

/// <summary>Runs a guild the way a reasonable person would. This is how the rival guild plays.</summary>
public static class Manager
{
    private const int GivesUpAfter = 3, TriesAnywayAfter = 8, Spare = 2, KeepsGold = 40;

    /// <summary>One round for a guild that nobody plays: a fight, led by its raid leader, and everything that comes after it.</summary>
    public static PullReport PlayRound(Guild g)
    {
        (EncounterDef boss, bool rests) = Choose(g);
        Fight f = g.Begin(boss, unchecked(g.Seed + 7919 * g.Rolls));
        while (!f.Over && f.Time < 500f) f.Step();
        RecordAttempt(g, boss, rests, f.Won);
        PullReport report = g.Finish(f);
        Tend(g);
        return report;
    }

    public static void RecordAttempt(Guild g, EncounterDef boss, bool rests, bool won)
    {
        g.Stuck = rests || won ? 0 : g.Stuck + 1;
        if (rests || won) g.FailedRepeat = rests && !won ? Guild.KeyOf(boss) : "";
    }

    /// <summary>The next boss, if they are about ready for it. Otherwise one they have beaten, for levels and gear, and the same after losing too often.</summary>
    public static (EncounterDef Boss, bool Rests) Choose(Guild g)
    {
        EncounterDef[] beaten = [.. Guild.Ladder.Where(e => g.Kills.ContainsKey(Guild.KeyOf(e)) && g.Locked(e) == "")];
        EncounterDef? next = Array.Find(Guild.Ladder, e => !g.Kills.ContainsKey(Guild.KeyOf(e)) && g.Locked(e) == "");
        if (beaten.Length == 0) return (next!, false);
        // Of the best they can beat, the one they know least.
        var practice = beaten.Where(e => Guild.KeyOf(e) != g.FailedRepeat).ToArray();
        if (practice.Length == 0) practice = beaten;
        int level = practice.Max(Loot.LevelOf);
        EncounterDef again = practice.Where(e => Loot.LevelOf(e) == level).MinBy(e => g.Kills[Guild.KeyOf(e)])!;
        return next is null || g.Stuck >= GivesUpAfter || (!Ready(g, next) && g.Rested < TriesAnywayAfter && StillPays(g, again)) ? (again, true) : (next, false);
    }

    /// <summary>A stage wants its level, and most of the gear from the one before.</summary>
    private static bool Ready(Guild g, EncounterDef boss)
    {
        int stage = Loot.LevelOf(boss);
        float training = Prices.Growth(Prices.XpAt(stage));
        float gear = stage == 1 ? 0f : 0.02f * Loot.PointsOf(stage - 1);
        return g.Lineup(boss).Select(m => m.Power).DefaultIfEmpty(1f).Average() >= 1f + training + gear - 0.02f;
    }

    private static bool StillPays(Guild g, EncounterDef boss) => g.Lineup(boss).Any(m => Guild.LevelOf(m) <= Loot.LevelOf(boss) || m.Gear.Count(i => i.Level >= Loot.LevelOf(boss)) < 5);

    /// <summary>Everything between two fights: gear, talents, skills, recruits and drills, the best five into the party.</summary>
    public static void Tend(Guild g)
    {
        var rng = new Random(unchecked(g.Seed + g.Rolls));
        g.SwapQuest(g.Quests[rng.Next(g.Quests.Count)].Id); // whatever hangs there for long is not for them
        LearnTalents(g);
        g.GiveAll();
        while (g.Grow()) { }
        // Room for more comes first, then people to fill it. Only then better things.
        int saves = g.NextHall is Hall hall && g.HallNeeds == "" ? hall.Price : 0;
        if (saves == 0) Recruit(g);
        bool complete = saves == 0 && g.Members.Count >= Wants(g);
        while (complete && g.Shelf.Where(i => g.PriceOf(i) <= g.Gold && g.Wanting(i).Count > 0).MaxBy(i => g.Wanting(i)[0].Gain(i)) is Item buy && g.Buy(buy.Id)) g.Award(buy, g.Wanting(buy)[0]);

        foreach (Member m in g.Members) Teach(g, m, rng);
        foreach (CoLead leader in g.Staff)
            foreach (LeadTalent[] row in CoLead.Tree.Take(leader.OpenRows)) if (!row.Any(t => leader.Talents.Contains(t.Id))) g.TeachLeader(leader, row[rng.Next(row.Length)].Id);
        g.FillAll();
        for (int n = 2; n <= g.Groups; n++)
            if (g.GroupOf(n).Any() && g.LeaderOf(n) is null && g.Staff.Where(l => l.FightsLeft == 0).Concat(g.LeadersForHire).Where(l => l.Fee + 2 * KeepsGold <= g.Gold).MaxBy(l => l.Fee) is CoLead helps && g.HireLeader(helps.Id)) g.Lead(helps, n);
        if (complete && g.Gold >= g.DrillPrice(0) + 2 * KeepsGold && !(g.CoLeader is CoLead first && first.Leads.Attention < 0.8f && g.DrillLeader(first, "attention")))
            foreach (Member m in g.Party.OrderBy(m => m.Drills)) if (g.Gold >= g.DrillPrice(m.Drills) + KeepsGold && g.Drill(m, "rotation")) break;
        Rethink(g, rng);
    }

    /// <summary>Ways through the talents of a manager: one branch to its end, and the start of another.</summary>
    public static readonly string[][] Plans =
    [
        ["manager_standards", "manager_standards", "manager_breakfast", "manager_voice", "manager_voice", "manager_enough", "manager_books", "manager_books", "manager_haggling"],
        ["manager_books", "manager_books", "manager_haggling", "manager_lessons", "manager_lessons", "manager_usual", "manager_name", "manager_name", "manager_scouts"],
        ["manager_name", "manager_name", "manager_scouts", "manager_bench", "manager_bench", "manager_course", "manager_standards", "manager_standards", "manager_bandages"],
    ];

    private static void LearnTalents(Guild g)
    {
        string[] plan = g.Plan ?? Plans[(int)((uint)g.Seed % Plans.Length)];
        while (g.ManagerPoints > 0 && g.Learned.Count < plan.Length && g.LearnAsManager(plan[g.Learned.Count])) { }
    }

    /// <summary>What failed twice does not work a third time: somebody from the bench gets a chance, more of them the longer it goes on, and always for the same job.</summary>
    private static void Rethink(Guild g, Random rng)
    {
        if (g.Lost < 2 || Array.Find(Guild.Ladder, e => !g.Kills.ContainsKey(Guild.KeyOf(e)) && g.Locked(e) == "") is not EncounterDef next) return;
        bool raid = Guild.IsRaid(next);
        for (int n = Math.Min(raid ? 4 : 2, g.Lost / 2); n > 0; n--)
        {
            Member[] line = [.. g.Lineup(next)], bench = [.. g.Members.Except(line)];
            if (bench.Length == 0) return;
            Member comes = bench[rng.Next(bench.Length)];
            Member[] same = [.. line.Where(m => Same(m.Role, comes.Role) && Guild.Value(comes) > Guild.Value(m) * 0.85f)];
            if (same.Length == 0) continue;
            Member goes = same[rng.Next(same.Length)];
            if (raid) { g.PickForRaid(goes, false); g.PickForRaid(comes, true); }
            else { int from = comes.Group; g.Assign(goes, 0); g.Assign(comes, 1); g.Assign(goes, from); } // and takes their place, if they had one
        }
    }

    private static bool Same(Role a, Role b) => a == b || (a is Role.Melee or Role.Ranged && b is Role.Melee or Role.Ranged);

    private static int Wants(Guild g) => g.RaidSize == 0 ? 8 : Math.Max(g.RaidSize + Spare, g.Groups * Guild.PartySize);

    /// <summary>Fills the guild first, with whatever job is short of people. After that only somebody clearly better than the worst they take along for the same job.</summary>
    private static void Recruit(Guild g)
    {
        while (true)
        {
            bool full = g.Members.Count >= Wants(g);
            Role needs = g.Scarcest();
            Member? Weakest(Role role) => g.Members.Where(m => (m.InParty || m.InRaid) && Same(m.Role, role)).MinBy(Guild.Value);
            Member? recruit = g.Applicants.Where(a => Guild.TierOf(a.Def) >= g.Picky && g.Gold >= g.FeeOf(a) + (full ? KeepsGold : 0) && (!full || Weakest(a.Role) is not Member worst || Guild.Value(a) > Guild.Value(worst) * 1.03f))
                .OrderByDescending(a => !full && Same(a.Role, needs)).ThenByDescending(Guild.Value).FirstOrDefault();
            if (recruit is null) break;
            if (full && g.Members.Where(m => !m.InParty && !m.InRaid).MinBy(Guild.Value) is Member goes) g.LetGo(goes);
            if (!g.HireOne(recruit)) break;
            if (full) break; // one at a time
        }
        g.Seeks = g.Members.Count < Wants(g) ? g.Scarcest() : null;
        g.GiveAll();
    }

    private static void Teach(Guild g, Member m, Random rng)
    {
        TalentDef[][] tree = Classes.Get(m.Def.Class).Tree;
        for (int row = 0; row < tree.Length; row++) if (!tree[row].Any(t => m.Def.Talents.Contains(t.Id))) g.Learn(m, row, tree[row][rng.Next(tree[row].Length)].Id);
        foreach (SpellDef s in Guild.Kit(m).Reverse()) while (g.Train(m, s.Id)) { }
    }
}
