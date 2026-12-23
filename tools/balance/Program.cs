using RaidFight.Sim;

// balance.cmd            every class against 1, 3 and 5 dummies
// balance.cmd ranger     one class: each spell, and what each talent changes
if (args.Length == 0)
{
    Console.WriteLine($"{"a second",-14}{"1 target",20}{"3 targets",20}{"5 targets",20}");
    foreach (ClassDef c in Classes.All.Concat(Drafts.All))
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
