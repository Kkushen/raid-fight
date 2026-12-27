using System.Text.RegularExpressions;

namespace RaidFight.Sim;

/// <summary>
/// One line about a boss, for reading before the fight. SpellId and Call are empty for what is no ability of its own. From is the health at which it starts,
/// 1 for the beginning. Tags say in a word or two each what kind of thing it is, the player draws the conclusion.
/// </summary>
public sealed record PreviewLine(string? SpellId, string Name, School School, CallKind? Call, float From, string Text, string[] Tags);

public static partial class Preview
{
    /// <summary>The briefing of a boss, with each line tied to the ability it talks about.</summary>
    public static PreviewLine[] Of(EncounterDef boss)
    {
        var lines = new List<PreviewLine>();
        foreach (string line in boss.Briefing) lines.Add(Tie(boss, line, lines.Count > 0 ? lines[^1] : null));
        return [.. lines];
    }

    // "Heroic, " is for the line a harder difficulty adds, and the tags are for what is no ability
    [GeneratedRegex(@"^(?<hard>Heroic, )?(?<name>[^:\[]+?)( \[(?<tags>[^\]]+)\])?: (?<text>.+)$")]
    private static partial Regex Form();

    private static PreviewLine Tie(EncounterDef boss, string line, PreviewLine? before)
    {
        Match m = Form().Match(line);
        if (!m.Success) throw new FormatException($"{boss.Id}: \"{line}\" should read \"Name: what it does\".");
        string name = m.Groups["name"].Value, text = m.Groups["text"].Value;
        bool hard = m.Groups["hard"].Success;
        BossAbility? about = boss.Boss.Abilities.Where(a => a.Spell.Name == name).OrderBy(a => a.FromPhase).FirstOrDefault();
        string[] tags = hard ? ["Heroic"] : m.Groups["tags"].Success ? m.Groups["tags"].Value.Split(", ") : about is null ? [] : TagsOf(about);
        // what an ability leaves behind starts with it and has its colour
        if (about is null) return new(null, name, before?.School ?? School.Physical, null, before?.From ?? 1f, text, tags);
        return new(about.Spell.Id, name, about.Spell.School, Fight.CallFor(about), about.FromPhase == 0 ? 1f : boss.Phases[about.FromPhase - 1].BelowHealth, text, tags);
    }

    /// <summary>What kind of ability it is, read from what it is made of. Only what can be interrupted is a Cast or a Channel.</summary>
    public static string[] TagsOf(BossAbility a)
    {
        var tags = new List<string>();
        if (a.Spell.Interruptible) tags.Add(a.Drags > 0f ? "Channel" : "Cast");
        foreach (Piece p in a.OnStart.Concat(a.OnFinish))
            switch (p)
            {
                case MendBoss: tags.Add("Heal"); break;
                case HitRaid or Shade: tags.Add("Raid damage"); break;
                case HitTarget h:
                    tags.Add(a.Target == TargetRule.CurrentTank ? "Tank hit" : "Damage");
                    if (h.Aura is not null) tags.Add("Debuff");
                    break;
                case Flurry or Toll: tags.Add("Tank hit"); break;
                case Summon: tags.Add("Summon"); break;
                case Cage: tags.Add("Stun"); break;
                case Vines: tags.Add("Pull"); break;
                case Repel: tags.Add("Knockback"); break;
                case Charge: tags.Add("Charge"); break;
                case Shots: tags.Add("Mark"); break;
                case Hunt: tags.Add("Switches target"); break;
                case Soul: tags.Add("Buff"); break;
                case Shell: tags.Add("Shield"); break;
                case Zone z:
                    if (z.Lands) tags.Add("Leap");
                    if (z.Soak) tags.Add("Shared damage");
                    else tags.Add(z.Place == Place.Carried ? "Mark" : "Area");
                    if (z.Shelters is not null) tags.Add("Buff");
                    break;
            }
        return [.. tags.Distinct()];
    }
}
