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

    private const int GivesUpAfter = 3, Spare = 2, KeepsGold = 40;

    /// <summary>One round for a guild that nobody plays: a fight, led by its raid leader, and everything that comes after it.</summary>
    public static PullReport PlayRound(Guild g)
    {
        EncounterDef? next = Array.Find(Guild.Ladder, e => !g.Kills.ContainsKey(Guild.KeyOf(e)) && g.Locked(e) == ""), last = Array.FindLast(Guild.Ladder, e => g.Kills.ContainsKey(Guild.KeyOf(e)));
        bool rests = next is null || (g.Stuck >= GivesUpAfter && last is not null); // back to one they can beat, for better gear
        Fight f = g.Begin(rests ? last! : next!, unchecked(g.Seed + 7919 * g.Rolls));
        while (!f.Over && f.Time < 500f) f.Step();
        g.Stuck = rests || f.Won ? 0 : g.Stuck + 1;
        PullReport report = g.Finish(f);
        Tend(g);
        return report;
    }

    /// <summary>Everything between two fights: gear, talents, skills, recruits and drills, the best five into the party.</summary>
    public static void Tend(Guild g)
    {
        var rng = new Random(unchecked(g.Seed + g.Rolls));
        Equip(g);
        while (g.Grow()) { }
        // Room for more comes first, then people to fill it. Only then better things.
        int saves = g.NextHall is Hall hall && g.HallNeeds == "" ? hall.Price : 0;
        if (saves == 0) Recruit(g);
        bool complete = saves == 0 && g.Members.Count >= Wants(g);
        while (complete && g.Shelf.Where(i => Prices.ForItem(i) <= g.Gold && g.Wanting(i).Count > 0).MaxBy(i => g.Wanting(i)[0].Gain(i)) is Item buy && g.Buy(buy.Id)) g.Award(buy, g.Wanting(buy)[0]);

        foreach (Member m in g.Members) Teach(g, m, rng);
        if (g.CoLeader is CoLead leader)
            foreach (LeadTalent[] row in CoLead.Tree.Take(leader.OpenRows)) if (!row.Any(t => leader.Talents.Contains(t.Id))) g.TeachLeader(row[rng.Next(row.Length)].Id);
        if (complete && g.Gold >= Prices.ForDrill(0) + 2 * KeepsGold && !g.DrillLeader("attention"))
            foreach (Member m in g.Party.OrderBy(m => m.Drills)) if (g.Gold >= Prices.ForDrill(m.Drills) + KeepsGold && g.Drill(m, "awareness")) break;
        ChooseTheParty(g);
        g.FillRaid();
    }

    private static int Wants(Guild g) => g.RaidSize == 0 ? 8 : g.RaidSize + Spare;

    /// <summary>Fills the guild first, with whatever job is short of people. After that only somebody clearly better than the worst they take along for the same job.</summary>
    private static void Recruit(Guild g)
    {
        static bool Same(Role a, Role b) => a == b || (a is Role.Melee or Role.Ranged && b is Role.Melee or Role.Ranged);
        while (true)
        {
            bool full = g.Members.Count >= Wants(g);
            Role needs = g.Scarcest();
            Member? Weakest(Role role) => g.Members.Where(m => (m.InParty || m.InRaid) && Same(m.Role, role)).MinBy(Value);
            Member? recruit = g.Applicants.Where(a => g.Gold >= Prices.ForHiring(a) + (full ? KeepsGold : 0) && (!full || Weakest(a.Role) is not Member worst || Value(a) > Value(worst) * 1.03f))
                .OrderByDescending(a => !full && Same(a.Role, needs)).ThenByDescending(Value).FirstOrDefault();
            if (recruit is null) break;
            if (full && g.Members.Where(m => !m.InParty && !m.InRaid).MinBy(Value) is Member goes) g.LetGo(goes);
            if (!g.HireOne(recruit)) break;
            if (full) break; // one at a time
        }
        g.Seeks = g.Members.Count < Wants(g) ? g.Scarcest() : null;
        Equip(g);
    }

    private static float Value(Member m) => m.Power * (0.75f + 0.35f * Guild.Rating(m.Def)) * (1f + 0.02f * Guild.LevelOf(m));

    private static void Equip(Guild g)
    {
        while (g.Unclaimed.Find(i => g.Wanting(i).Count > 0) is Item i) g.Award(i, g.Wanting(i)[0]);
    }

    private static void Teach(Guild g, Member m, Random rng)
    {
        TalentDef[][] tree = Classes.Get(m.Def.Class).Tree;
        for (int row = 0; row < tree.Length; row++) if (!tree[row].Any(t => m.Def.Talents.Contains(t.Id))) g.Learn(m, row, tree[row][rng.Next(tree[row].Length)].Id);
        foreach (SpellDef s in Guild.Kit(m).Reverse()) while (g.Train(m, s.Id)) { }
    }

    /// <summary>The best tank and healer, and the three best others.</summary>
    private static void ChooseTheParty(Guild g)
    {
        Member[] best = [.. g.Members.OrderByDescending(Value)];
        Member[] party = [.. best.Where(m => m.Role == Role.Tank).Take(1), .. best.Where(m => m.Role == Role.Healer).Take(1)];
        party = [.. party, .. best.Where(m => m.Role is Role.Melee or Role.Ranged).Take(Guild.PartySize - party.Length)];
        foreach (Member m in g.Members) m.InParty = party.Contains(m);
    }
}
