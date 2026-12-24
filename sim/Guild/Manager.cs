namespace RaidFight.Sim;

/// <summary>Runs a guild the way a reasonable person would: the rival of the small guild, and a big one to check the season's pace.</summary>
public static class Manager
{
    public static void PlayWeek(Guild g, int seed, bool finishWeek = true)
    {
        while (g.Dilemmas.Count > 0) g.Answer(g.Dilemmas[0], g.Dilemmas[0].Kind is "feud" ? 2 : 0);
        foreach (Member a in g.Applicants.OrderByDescending(a => Guild.Rating(a.Def)).ToArray())
            if (g.Members.Count < 24 && g.Gold - g.FeeFor(a) > g.Wages * 2) g.Sign(a);
        int size = g.Members.Count >= 20 ? 20 : g.Members.Count >= 10 ? 10 : 5;
        for (int step = Math.Max(0, g.Progress - 4); step <= Math.Min(g.Progress, Guild.Steps - 1); step++)
        {
            EncounterDef boss = Guild.StepAt(step);
            for (List<Member> raid = g.Suggest(size); g.Problem(boss, raid) is null; raid = g.Suggest(size))
            {
                Fight f = g.StartPull(boss, raid);
                var leader = new Leader(++seed + g.Week * 100);
                while (!f.Over && f.Time < 500f) { f.Step(); leader.Lead(f); }
                g.Finish(f);
                g.ShareOut();
            }
        }
        if (finishWeek) g.EndWeek();
    }

    // ---- the small guild ------------------------------------------------------------------------------

    private const int GivesUpAfter = 3, TriesAnywayAfter = 8, Spare = 2, KeepsGold = 40;

    /// <summary>One round for a guild that nobody plays: a fight, led by its raid leader, and everything that comes after it.</summary>
    public static PullReport PlayRound(Guild g)
    {
        (EncounterDef boss, bool rests) = Choose(g);
        Fight f = g.Begin(boss, unchecked(g.Seed + 7919 * g.Rolls));
        while (!f.Over && f.Time < 500f) f.Step();
        g.Stuck = rests || f.Won ? 0 : g.Stuck + 1;
        PullReport report = g.Finish(f);
        Tend(g);
        return report;
    }

    /// <summary>The next boss, if they are about ready for it. Otherwise one they have beaten, for levels and gear, and the same after losing too often.</summary>
    public static (EncounterDef Boss, bool Rests) Choose(Guild g)
    {
        EncounterDef[] beaten = [.. Guild.Ladder.Where(e => g.Kills.ContainsKey(Guild.KeyOf(e)) && g.Locked(e) == "")];
        EncounterDef? next = Array.Find(Guild.Ladder, e => !g.Kills.ContainsKey(Guild.KeyOf(e)) && g.Locked(e) == "");
        if (beaten.Length == 0) return (next!, false);
        // Of the best they can beat, the one they know least.
        EncounterDef again = beaten.Where(e => Loot.LevelOf(e) == beaten.Max(Loot.LevelOf)).MinBy(e => g.Kills[Guild.KeyOf(e)])!;
        return next is null || g.Stuck >= GivesUpAfter || (!Ready(g, next) && g.Rested < TriesAnywayAfter && StillPays(g, again)) ? (again, true) : (next, false);
    }

    /// <summary>A stage wants its level, and most of the gear from the one before.</summary>
    private static bool Ready(Guild g, EncounterDef boss) => g.Lineup(boss).Select(m => m.Power).DefaultIfEmpty(1f).Average() >= 1f + 0.1f * (Loot.LevelOf(boss) - 1) - 0.01f;

    private static bool StillPays(Guild g, EncounterDef boss) => g.Lineup(boss).Any(m => Guild.LevelOf(m) <= Loot.LevelOf(boss) || m.Gear.Count(i => i.Level >= Loot.LevelOf(boss)) < 5);

    /// <summary>Everything between two fights: gear, talents, skills, recruits and drills, the best five into the party.</summary>
    public static void Tend(Guild g)
    {
        var rng = new Random(unchecked(g.Seed + g.Rolls));
        g.SwapQuest(g.Quests[rng.Next(g.Quests.Count)].Id); // whatever hangs there for long is not for them
        g.GiveAll();
        while (g.Grow()) { }
        // Room for more comes first, then people to fill it. Only then better things.
        int saves = g.NextHall is Hall hall && g.HallNeeds == "" ? hall.Price : 0;
        if (saves == 0) Recruit(g);
        bool complete = saves == 0 && g.Members.Count >= Wants(g);
        while (complete && g.Shelf.Where(i => Prices.ForItem(i) <= g.Gold && g.Wanting(i).Count > 0).MaxBy(i => g.Wanting(i)[0].Gain(i)) is Item buy && g.Buy(buy.Id)) g.Award(buy, g.Wanting(buy)[0]);

        foreach (Member m in g.Members) Teach(g, m, rng);
        foreach (CoLead leader in g.Staff)
            foreach (LeadTalent[] row in CoLead.Tree.Take(leader.OpenRows)) if (!row.Any(t => leader.Talents.Contains(t.Id))) g.TeachLeader(leader, row[rng.Next(row.Length)].Id);
        g.FillAll();
        for (int n = 2; n <= g.Groups; n++)
            if (g.GroupOf(n).Any() && g.LeaderOf(n) is null && g.LeadersForHire.Where(l => l.Fee + 2 * KeepsGold <= g.Gold).MaxBy(l => l.Fee) is CoLead helps && g.HireLeader(helps.Id)) g.Lead(helps, n);
        if (complete && g.Gold >= Prices.ForDrill(0) + 2 * KeepsGold && !(g.CoLeader is CoLead first && g.DrillLeader(first, "attention")))
            foreach (Member m in g.Party.OrderBy(m => m.Drills)) if (g.Gold >= Prices.ForDrill(m.Drills) + KeepsGold && g.Drill(m, "rotation")) break;
        Rethink(g, rng);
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
            Member? recruit = g.Applicants.Where(a => Guild.TierOf(a.Def) >= g.Picky && g.Gold >= Prices.ForHiring(a) + (full ? KeepsGold : 0) && (!full || Weakest(a.Role) is not Member worst || Guild.Value(a) > Guild.Value(worst) * 1.03f))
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
