namespace RaidFight.Sim;

/// <summary>Runs a guild the way a reasonable person would. Used to check the season's pace and to fill in example guilds.</summary>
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
}
