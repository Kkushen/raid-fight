namespace RaidFight.Sim;

/// <summary>One line about a boss, for reading before the fight. SpellId and Call are empty for general advice. From is the health at which it starts, 1 for the beginning.</summary>
public sealed record PreviewLine(string? SpellId, string Name, School School, CallKind? Call, float From, string Text);

public static class Preview
{
    /// <summary>The briefing of a boss, with each line tied to the ability it talks about.</summary>
    public static PreviewLine[] Of(EncounterDef boss) => [.. boss.Briefing.Select(line => Tie(boss, line))];

    private static PreviewLine Tie(EncounterDef boss, string line)
    {
        // The ability whose name comes first in the line is the one it is about.
        BossAbility? about = boss.Boss.Abilities.Where(a => Find(line, a) >= 0).OrderBy(a => Find(line, a)).ThenBy(a => a.FromPhase).FirstOrDefault();
        if (about is null) return new(null, "", School.Physical, null, 1f, line);
        string name = about.Spell.Name, text = line;
        if (text.StartsWith("From ") && text.Contains("%, ")) text = text[(text.IndexOf(", ") + 2)..]; // the health has a field of its own
        if (text.StartsWith(name + ": ")) text = text[(name.Length + 2)..];
        text = char.ToUpperInvariant(text[0]) + text[1..];
        return new(about.Spell.Id, name, about.Spell.School, Fight.CallFor(about), about.FromPhase == 0 ? 1f : boss.Phases[about.FromPhase - 1].BelowHealth, text);
    }

    private static int Find(string line, BossAbility a) => line.IndexOf(a.Spell.Name, StringComparison.OrdinalIgnoreCase);
}
