using RaidFight.Sim;
using Tests;

/// <summary>Single fights with parties made to measure. Always the same seeds, so two lines differ only by what they say.</summary>
internal static class Fights
{
    /// <summary>How well the fight is led. Autopilot is an ordinary player: a second late, and one thing in five forgotten.</summary>
    internal static readonly (string Name, LeadSkill? Skill, bool Autopilot)[] Leaders =
    [
        ("nobody", null, false), ("cheap", new(0.35f, 1.1f, 2.2f, CallKind.Kick, CallKind.Dodge), false), ("player", null, true),
        ("good", new(0.9f, 0.3f, 0.5f, CallKind.Gather, CallKind.Adds) { Cool = 0.7f }, false), ("perfect", Perfect, false),
    ];
    internal static LeadSkill Perfect => new(1f, 0f, 0f, CallKind.Dodge, CallKind.Dodge) { Cool = 0.6f };

    private static EncounterDef[] Bosses => [.. Stages.All.SelectMany(s => s.Bosses)];
    private static bool Ten(EncounterDef boss) => Encounters.IsRaid(boss);

    private static Fight Run(EncounterDef boss, RaiderDef[] who, int seed, int leader)
    {
        var f = new Fight(seed, boss, who) { CoLeader = Leaders[leader].Skill };
        var lead = Leaders[leader].Autopilot ? new Leader(seed) : null;
        while (!f.Over && f.Time < 500f) { f.Step(); lead?.Lead(f); }
        return f;
    }

    private static RaiderDef[] Party(EncounterDef boss, int level, int gear, int seed) => Ten(boss) ? Tests.Party.Ten(level, gear, seed) : Tests.Party.AnyFive(level, gear, seed);

    /// <summary>The same people, playing as well as this.</summary>
    private static RaiderDef Plays(RaiderDef r, float good) => r with { Personality = r.Personality with { Rotation = good, Footwork = good, Awareness = good, Discipline = good, Composure = good } };

    private static int Percent(int seeds, Func<int, bool> won) => Enumerable.Range(0, seeds).AsParallel().Count(won) * 100 / seeds;

    public static void Factors(int seeds)
    {
        Console.WriteLine($"Wins in percent, {seeds} fights each. Gear and level: as the stage expects, unless it says otherwise.\n");
        Console.WriteLine($"{"boss",-11}|{string.Join("", Leaders.Select(l => $"{l.Name,8}"))} | player with: {"lvl-1",7}{"gear-1",7}{"no gear",8}{"lvl+1",7}{"gear+1",7} | {"weak",5}{"solid",6}{"star",5} | {"farmed",7}{"far.+0",7}{"far.weak",9} | {"perf.weak",10}{"perf.-1",8}");
        foreach (EncounterDef boss in Bosses)
        {
            int s = Stages.Of(boss);
            int W(int leader, int level, int gear, float good = -1f) => Percent(seeds, seed =>
                Run(boss, [.. Party(boss, Math.Clamp(level, 1, 10), Math.Clamp(gear, 0, 9), seed).Select(r => good < 0f ? r : Plays(r, good))], seed, leader).Won);
            Console.Write($"{boss.Id,-11}|");
            for (int l = 0; l < Leaders.Length; l++) Console.Write($"{W(l, s, s - 1),8}");
            Console.Write($" |             {W(2, s - 1, s - 1),7}{W(2, s, s - 2),7}{W(2, s, 0),8}{W(2, s + 1, s - 1),7}{W(2, s, s),7}");
            Console.Write($" | {W(2, s, s - 1, 0.35f),5}{W(2, s, s - 1, 0.6f),6}{W(2, s, s - 1, 0.85f),5}");
            // farmed: all that this boss's own stage gives and one level more, but nobody says a word
            Console.Write($" | {W(2, s + 1, s),7}{W(0, s + 1, s),7}{W(2, s + 1, s, 0.35f),9}");
            Console.WriteLine($" | {W(4, s, s - 1, 0.35f),10}{W(4, s - 1, s - 2),8}");
        }
    }

    /// <summary>What the manager's talents for the fight are worth, against what a level is worth and what calling well is worth.</summary>
    public static void ByManager(int seeds)
    {
        string voice = "manager_voice", enough = "manager_enough";
        (string Name, Backing Backing, string[] Knows, int Level)[] ways =
        [
            ("nothing", Backing.None, [], 0), ("damage", new(1.02f), [], 0), ("healing", new(1f, 1.03f), [], 0), ("health", new(1f, 1f, 1.02f), [], 0), ("voice", Backing.None, [voice], 0), ("falls at 3%", Backing.None, [enough], 0),
            ("all of it", new(1.02f, 1f, 1.02f), [voice, enough], 0), ("a level", Backing.None, [], 1),
        ];
        Console.WriteLine($"Wins in percent, {seeds} fights each, at the level and with the gear of the stage.\n\n{"boss",-11}{string.Join("", ways.Select(w => $"{w.Name,13}"))}{"all, no calls",15}{"no calls",10}");
        var sums = new float[ways.Length + 2];
        foreach (EncounterDef boss in Bosses)
        {
            int s = Stages.Of(boss);
            int W((string Name, Backing Backing, string[] Knows, int Level) way, bool calls) => Percent(seeds, seed =>
            {
                var f = new Fight(seed, boss, Party(boss, Math.Min(10, s + way.Level), s - 1, seed).Select(r => r with { Backing = way.Backing })) { Voice = new Voice(way.Knows.Contains(voice) ? 0.9f : 1f), BossFallsAt = way.Knows.Contains(enough) ? 0.03f : 0f };
                Leader? lead = calls ? new Leader(seed) : null;
                while (!f.Over && f.Time < 500f) { f.Step(); lead?.Lead(f); }
                return f.Won;
            });
            int[] won = [.. ways.Select(w => W(w, true)), W(ways[^2], false), W(ways[0], false)];
            for (int i = 0; i < won.Length; i++) sums[i] += (float)won[i] / Bosses.Length;
            Console.WriteLine($"{boss.Id,-11}{string.Join("", won.Select((w, i) => i < ways.Length ? $"{w,13}" : i == ways.Length ? $"{w,15}" : $"{w,10}"))}");
        }
        Console.WriteLine($"{"average",-11}{string.Join("", sums.Select((w, i) => i < ways.Length ? $"{w,13:0.0}" : i == ways.Length ? $"{w,15:0.0}" : $"{w,10:0.0}"))}");
    }

    /// <summary>The bosses for five on heroic and mythic, against the best five of a guild that has just got there and of one that has been there for a while.</summary>
    public static void Hard(int seeds)
    {
        Console.WriteLine($"{"wins of an ordinary player",-28}{"heroic, gear 7",16}{"gear 9",8}   {"mythic, gear 9",16}");
        foreach (EncounterDef boss in Encounters.Five)
        {
            int W(Difficulty d, int gear) => Percent(seeds, seed => Run(boss.At(d), Tests.Party.AnyFive(10, gear, seed), seed, 2).Won);
            Console.WriteLine($"{boss.Id,-28}{W(Difficulty.Heroic, 7),15}%{W(Difficulty.Heroic, 9),7}%   {W(Difficulty.Mythic, 9),15}%");
        }
    }

    private static RaiderDef As(RaiderDef r, ClassDef cls, int level, int gear, int seed, string? talent = null)
    {
        RaiderDef one = Tests.Party.Of([r with { Class = cls.Id, Role = cls.Role, MaxHp = cls.MaxHp }], level, gear, seed)[0] with { Personality = r.Personality, Morale = r.Morale, Boons = r.Boons };
        if (talent is null) return one;
        TalentDef[] row = cls.Tree.First(x => x.Any(t => t.Id == talent));
        return one with { Talents = [.. one.Talents.Where(t => row.All(o => o.Id != t)), talent] };
    }

    private static int SlotOf(RaiderDef[] raid, Role role) => Array.FindIndex(raid, r => role is Role.Tank or Role.Healer ? r.Role == role : r.Role is Role.Melee or Role.Ranged);

    private readonly record struct Told(float Won, float Output, float Healing, float Hurt, float Fell);

    /// <summary>One person of this class in the place of another, with everybody else the same. Output: their damage against the average of the others who deal it.</summary>
    private static Told With(ClassDef cls, string? talent, IEnumerable<EncounterDef> bosses, int seeds, int level = 0)
    {
        var all = bosses.SelectMany(b => Enumerable.Range(0, seeds).Select(seed => (b, seed))).AsParallel().Select(x =>
        {
            int s = Stages.Of(x.b), lvl = level > 0 ? level : s;
            RaiderDef[] raid = Party(x.b, s, s - 1, x.seed);
            int at = SlotOf(raid, cls.Role);
            raid[at] = As(raid[at], cls, lvl, s - 1, x.seed * 7 + 1, talent);
            Fight f = Run(x.b, raid, x.seed, 2);
            Raider me = f.Raiders[at];
            float others = f.Raiders.Where(r => r != me && r.Role is Role.Melee or Role.Ranged).Select(r => r.DamageDone).DefaultIfEmpty(1f).Average();
            return (Won: f.Won ? 1f : 0f, Output: me.DamageDone / Math.Max(1f, others), Healing: me.HealingDone / Math.Max(1f, f.Time), Hurt: me.AvoidableTaken / me.MaxHp, Fell: me.Falls > 0 ? 1f : 0f);
        }).ToArray();
        return new(100f * all.Average(a => a.Won), 100f * all.Average(a => a.Output), all.Average(a => a.Healing), 100f * all.Average(a => a.Hurt), 100f * all.Average(a => a.Fell));
    }

    public static void ByClass(int seeds, string[] only)
    {
        Console.WriteLine("One raider of each class in the same parties, led by an ordinary player. Damage: against the average of the other damage dealers.\n");
        Console.WriteLine($"{"",-14}{"--- the ten bosses for five ---",42}{"--- the four raids ---",42}  all at level 10");
        Console.WriteLine($"{"",-14}{"wins",7}{"damage",8}{"heals/s",9}{"avoidable",10}{"falls",7}  {"wins",7}{"damage",8}{"heals/s",9}{"avoidable",10}{"falls",7}");
        foreach (IGrouping<int, ClassDef> job in Classes.All.Where(c => only.Length == 0 || only.Contains(c.Id)).GroupBy(c => c.Role == Role.Tank ? 0 : c.Role == Role.Healer ? 1 : 2).OrderBy(g => g.Key))
        {
            foreach (ClassDef c in job)
            {
                Console.Write($"{c.Name,-14}");
                foreach (var bosses in new[] { Encounters.Five, Encounters.Raids })
                {
                    Told t = With(c, null, bosses, bosses == Encounters.Raids ? seeds * 2 : seeds);
                    Console.Write($"{t.Won,6:0}%{t.Output,7:0}%{t.Healing,9:0.0}{t.Hurt,9:0}%{t.Fell,6:0}%  ");
                }
                Console.WriteLine($"{With(c, null, Bosses, seeds, 10).Won,6:0}%");
            }
            Console.WriteLine();
        }
    }

    public static void ByTalent(int seeds, string[] only)
    {
        Console.WriteLine("The same raider of level 10 with each talent of a row, on all bosses.\n");
        foreach (ClassDef c in Classes.All.Where(c => only.Length == 0 || only.Contains(c.Id)))
            foreach (TalentDef[] row in c.Tree.Where(r => r.Length > 1))
            {
                Console.WriteLine($"{c.Name}");
                foreach (TalentDef t in row)
                {
                    Told x = With(c, t.Id, Bosses, seeds, 10);
                    Console.WriteLine($"  {t.Name,-22}{x.Won,5:0.0}% won{x.Output,6:0}% damage{x.Healing,6:0.0} heals/s{x.Hurt,5:0}% avoidable{x.Fell,5:0}% falls  {t.Text}");
                }
            }
    }

    public static void Reflexes(int seeds, string[] only)
    {
        Quirk[] all = [Quirk.None, Quirk.Fleet, Quirk.CheatDeath, Quirk.Vampiric, Quirk.QuickKick, Quirk.HealingDefense, Quirk.Unshaken, Quirk.Steady, Quirk.Swift, Quirk.QuickDefense];
        if (only.Length > 0) all = [.. all.Where(q => only.Contains($"{q}"))];
        foreach (bool everybody in new[] { false, true })
        {
            Console.WriteLine(everybody ? "\neverybody has it" : "one damage dealer has it");
            foreach (Quirk q in all)
            {
                var runs = Bosses.SelectMany(b => Enumerable.Range(0, seeds).Select(seed => (b, seed))).AsParallel().Select(x =>
                {
                    int s = Stages.Of(x.b);
                    RaiderDef[] raid = [.. Party(x.b, s, s - 1, x.seed).Select(r => r with { Boons = Quirk.None })];
                    int at = SlotOf(raid, Role.Ranged);
                    for (int i = 0; i < raid.Length; i++) if (everybody || i == at) raid[i] = raid[i] with { Boons = q };
                    Fight f = Run(x.b, raid, x.seed, 2);
                    return (f.Won, Hurt: f.Raiders.Where((_, i) => everybody || i == at).Average(r => r.AvoidableTaken / r.MaxHp));
                }).ToArray();
                Console.WriteLine($"  {q,-16}{100f * runs.Count(r => r.Won) / runs.Length,5:0.0}% won, {100f * runs.Average(r => r.Hurt),4:0}% of their health lost to things they could avoid");
            }
        }
    }

    /// <summary>Everybody who can be hired to lead: what they want, and how often their raids win on the first day and when they have learned all there is.</summary>
    public static void ByLeader(int seeds)
    {
        Console.WriteLine($"{"",-20}{"fee",5}{"share",7}{"new: five",11}{"raid",6}{"drilled: five",15}{"raid",6}");
        var all = Enumerable.Range(0, 60).SelectMany(seed => Guild.FoundFive("Test", seed).LeadersForHire).GroupBy(l => l.Temper).OrderBy(g => g.Average(l => l.Fee));
        foreach (var kind in all)
        {
            CoLead[] who = [.. kind];
            Console.Write($"{kind.Key,-20}{who.Average(l => l.Fee),5:0}{who.Average(l => l.Share),6:0}%");
            foreach (bool learned in new[] { false, true })
                foreach (EncounterDef[] bosses in new[] { Encounters.Five, Encounters.Raids })
                {
                    int many = bosses.Length * seeds, won = Enumerable.Range(0, many).AsParallel().Count(i =>
                    {
                        CoLead l = who[i % who.Length];
                        if (learned)
                        {
                            l = l with { Talents = ["lead_tongue", "lead_lookout", "lead_calm"], Drills = [] };
                            foreach (string habit in new[] { "attention", "attention", "attention", "late", "off", "late", "off", "cool" }) if (l.CanDrill(habit)) l.Drills.Add(habit);
                        }
                        EncounterDef boss = bosses[i % bosses.Length];
                        int s = Stages.Of(boss);
                        var f = new Fight(i, boss, Party(boss, s, s - 1, i)) { CoLeader = l.Leads };
                        while (!f.Over && f.Time < 500f) f.Step();
                        return f.Won;
                    });
                    Console.Write($"{100f * won / many:0}%".PadLeft(bosses == Encounters.Raids ? 6 : learned ? 15 : 11));
                }
            Console.WriteLine();
        }
    }
}
