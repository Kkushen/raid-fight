using RaidFight.Sim;

// tools\balance.cmd            every class against 1, 3 and 5 dummies
// tools\balance.cmd ranger     one class: each spell, and what each talent changes
// tools\balance.cmd stats [class [talent ...]]    equal-budget comparisons
if (args.FirstOrDefault() == "stats")
{
    const int seeds = 64;
    string[] talents = args.Skip(2).ToArray();
    Console.WriteLine($"180 seconds, {seeds} seeds. Gain (%) for 10 extra points, one stat at a time.");
    Console.WriteLine("Damage on one dummy or healing with five injured allies. No gear effects.");
    Console.WriteLine("Class           Main stat   Baseline     Main    Crit   Haste  Spirit");
    foreach (var (label, power, stats) in new (string, float, Stats)[]
    {
        ("Fresh", 1f, default), ("Geared", 1.30f, new(5, 0, 0, 5)), ("Fast", 1.30f, new(5, 0, 0, 20))
    })
    {
        var classes = args.Length > 1 ? [Classes.Get(args[1])] : Classes.All;
        var rows = classes.AsParallel().AsOrdered().Select(c =>
        {
            bool healer = c.Role == Role.Healer;
            float Output(float multiplier, Stats gear)
            {
                Measurement result = Practice.Measure(c.Id, talents, healer ? 5 : 1, seeds: seeds, power: multiplier, stats: gear);
                return healer ? result.Healing : result.Damage;
            }
            float baseline = Output(power, stats);
            string Gain(Stats more, float main = 0) => (100 * (Output(power + main, stats + more) / baseline - 1)).ToString("0.0");
            string spirit = c.Resource == Resource.Mana ? Gain(new(0, 0, 10)) : "-";
            return $"{c.Id,-16}{c.Main,-12}{label,-10}{Gain(default, .1f),7}{Gain(new(10, 0, 0)),8}{Gain(new(0, 0, 0, 10)),8}{spirit,8}";
        });
        foreach (string row in rows) Console.WriteLine(row);
    }
    return;
}
if (args.Length == 0)
{
    Console.WriteLine($"{"a second",-14}{"1 target",20}{"3 targets",20}{"5 targets",20}");
    foreach (ClassDef c in Classes.All)
    {
        Console.Write($"{c.Name,-14}");
        foreach (int targets in new[] { 1, 3, 5 }) Console.Write($"{Says(Practice.Measure(c.Id, [], targets)),20}");
        Console.WriteLine();
    }
    return;
}
ClassDef cls = Classes.Get(args[0]);
foreach (int targets in new[] { 1, 5 })
{
    Measurement plain = Practice.Measure(cls.Id, [], targets);
    Console.WriteLine($"\n{cls.Name}, {targets} target{(targets > 1 ? "s" : "")}: {Says(plain)}");
    foreach (MeasuredPart p in plain.Parts) Console.WriteLine($"  {p.Name,-22}{p.Amount,6:0.0} {p.Amount / (plain.Damage + plain.Healing),5:0%}  {p.Uses,5:0.0} a minute");
    foreach (TalentDef t in cls.Tree.SelectMany(row => row))
    {
        Measurement with = Practice.Measure(cls.Id, [t.Id], targets);
        Console.WriteLine($"  with {t.Name,-22} damage {with.Damage - plain.Damage,5:+0.0;-0.0;0}  healing {with.Healing - plain.Healing,5:+0.0;-0.0;0}");
    }
}

static string Says(Measurement m) => m.Healing > 0.05f ? $"{m.Damage:0.0} + {m.Healing:0.0} healed" : $"{m.Damage:0.0}";
