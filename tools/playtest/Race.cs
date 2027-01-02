using RaidFight.Sim;

// Use the same founding rolls for different management styles.
internal static class Race
{
    private record Pull(string Boss, bool Win, int Deaths, int Ours, int Theirs, string RivalBoss, bool RivalWin);
    private static Guild Start(int seed)
    {
        Guild g = Guild.FoundFive("Test", seed);
        if (!g.Draft(0) || !g.Draft(1 | 4 | 16 | 128 | (seed % 2 == 0 ? 32 : 256)) ||
            !g.MakeOwn("Qyra", "ranger", "sharp", 8, new() { ["rotation"] = 4, ["footwork"] = 4 }))
            throw new InvalidOperationException("Draft failed");
        return g;
    }

    private static Pull[] Run(int seed, bool calls, bool prepare, int rounds)
    {
        Guild g = Start(seed);
        var results = new Pull[rounds];
        for (int n = 0; n < rounds; n++)
        {
            var (boss, rests) = Manager.Choose(g);
            if (!prepare) (boss, rests) = (Guild.Ladder[n], false);
            int roll = seed * 1000 + n;
            Fight fight = g.Begin(boss, roll);
            var caller = calls ? new Leader(roll) : null;
            while (!fight.Over && fight.Time < 500) { fight.Step(); caller?.Lead(fight); }
            Manager.RecordAttempt(g, boss, rests, fight.Won);
            var report = g.Finish(fight);
            if (prepare) Manager.Tend(g);
            results[n] = new(boss.Id, fight.Won, fight.Raiders.Count(r => !r.Alive), g.Beaten,
                g.Rival!.Beaten, report.Theirs!.Boss.Id, report.Theirs.Won);
        }
        return results;
    }

    internal static void Compare(int count)
    {
        foreach (var (label, calls, prepare, rounds) in new[] { ("untouched", false, false, 6), ("managed", true, true, 30), ("managed without calls", false, true, 20) })
        {
            Pull[][] games = new Pull[count][];
            Parallel.For(0, count, i => games[i] = Run(i, calls, prepare, rounds));
            Console.WriteLine($"{label} ({count} guilds)");
            foreach (int n in new[] { 5, 10, 15, 20, 30 }.Where(n => n <= rounds))
            {
                var rows = games.Select(g => g[n-1]).ToArray();
                Console.WriteLine($"Round {n}: {rows.Average(r=>r.Ours):F1} vs {rows.Average(r=>r.Theirs):F1}, ahead {rows.Count(r=>r.Ours>r.Theirs)}, tied {rows.Count(r=>r.Ours==r.Theirs)}, behind {rows.Count(r=>r.Ours<r.Theirs)}");
            }
            foreach (var boss in Stages.All.SelectMany(s => s.Bosses))
            {
                var tried = games.Where(g => g.Any(p => p.Boss == boss.Id)).ToArray();
                if (tried.Length == 0) continue;
                var first = tried.Select(g => g.First(p => p.Boss == boss.Id)).ToArray();
                int kills = tried.Count(g => g.Any(p => p.Boss == boss.Id && p.Win));
                int rival = games.Count(g => g.Any(p => p.RivalBoss == boss.Id && p.RivalWin));
                Console.WriteLine($"{boss.Id} first {first.Count(p=>p.Win)}/{first.Length}, dead {first.Average(p=>p.Deaths):F1}, cleared {kills} vs {rival}");
            }
            if (calls)
                foreach (var (g,i) in games.Select((g,i)=>(g,i)).Where(x=>x.g.Last().Theirs < 9 || x.g.Last().Ours < 9))
                    Console.WriteLine($"seed {i} {g.Last().Ours}:{g.Last().Theirs} last six rival pulls {string.Join(" ",g.TakeLast(6).Select(p=>p.RivalBoss+(p.RivalWin?"+":"-")))}");
        }
    }
}
