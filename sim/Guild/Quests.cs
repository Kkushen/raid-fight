namespace RaidFight.Sim;

public enum QuestKind
{
    Wins,      // win Goal fights, whoever the boss is
    Flawless,  // beat Boss and nobody falls
    Swift,     // beat Boss in Goal seconds
    Kicks,     // interrupt Goal casts, over as many fights as it takes
    Tidy,      // beat Boss and nobody loses more than Goal percent of their health to things they could have avoided
    Star,      // win with Who on top of the damage meter
    Reach,     // bring a boss nobody has beaten down to Goal percent
}

/// <summary>Something the town pays for. Quests are done by fighting, so they give a reason to fight differently.</summary>
public sealed record Quest(string Id, QuestKind Kind, int Goal, int Gold)
{
    public string Boss { get; init; } = "";       // id, or empty for any
    public Difficulty Difficulty { get; init; }   // at least
    public string Who { get; init; } = "";        // raider id
    public string About { get; init; } = "";      // name of the boss or the raider, for the text
    public int Done { get; init; }                // so far, for those that count
    public int Least { get; init; }               // the stage from which fights count, for quests that are not about one boss

    [System.Text.Json.Serialization.JsonIgnore] public bool Counts => Kind is QuestKind.Wins or QuestKind.Kicks;

    [System.Text.Json.Serialization.JsonIgnore] public string Name => Kind switch
    {
        QuestKind.Wins => "Command wants results",
        QuestKind.Flawless => "Everybody comes home",
        QuestKind.Swift => "Before the bell rings",
        QuestKind.Kicks => "Silence, please",
        QuestKind.Tidy => "Clean boots",
        QuestKind.Star => $"A song about {About}",
        _ => "Command wants a report",
    };

    [System.Text.Json.Serialization.JsonIgnore] public string Text => Kind switch
    {
        QuestKind.Wins => $"Win {(Goal == 1 ? "a fight" : $"{Goal} fights")}{Where}.",
        QuestKind.Flawless => $"Beat {About} without anybody falling.",
        QuestKind.Swift => $"Beat {About} in {Goal / 60}:{Goal % 60:00} or less.",
        QuestKind.Kicks => $"Interrupt {Goal} casts{Where}.",
        QuestKind.Tidy => $"Beat {About}. Nobody may lose more than {Goal}% of their health to things they could have avoided.",
        QuestKind.Star => $"Win a fight{Where} in which {About} deals the most damage.",
        _ => $"Bring {About} down to {Goal}% health.",
    };

    /// <summary>What Command says when it pays.</summary>
    internal string Thanks => Kind switch
    {
        QuestKind.Wins => "Command files it under results.",
        QuestKind.Flawless => "Somebody at Command had already written the letters, and is glad to throw them away.",
        QuestKind.Swift => "The bell rang in an empty room.",
        QuestKind.Kicks => "Command enjoyed the quiet.",
        QuestKind.Tidy => "The cleaners send their regards.",
        QuestKind.Star => "The song has three verses, and two of them rhyme.",
        _ => "Command has read it, and wants to know how it ends.",
    };

    private string Where => Least > 1 ? $" at stage {Least} or above" : "";

    /// <summary>The quest after this fight, and whether that finished it. Those that are not about one boss need one who still pays.</summary>
    internal (Quest Now, bool Finished) After(Fight f, bool pays = true)
    {
        bool here = Boss == "" ? pays && Loot.LevelOf(f.Encounter) >= Least : (f.Encounter.Id == Boss && f.Encounter.Difficulty >= Difficulty), won = here && f.Won;
        int done = Done + (Kind == QuestKind.Kicks && here ? f.Raiders.Sum(r => r.Kicks) : Kind == QuestKind.Wins && won ? 1 : 0);
        bool finished = Kind switch
        {
            QuestKind.Wins or QuestKind.Kicks => done >= Goal,
            QuestKind.Flawless => won && f.Raiders.All(r => r.Falls == 0),
            QuestKind.Swift => won && f.Time - f.PulledAt <= Goal,
            QuestKind.Tidy => won && f.Raiders.All(r => r.AvoidableTaken <= r.MaxHp * Goal / 100f),
            QuestKind.Star => won && f.Raiders.MaxBy(r => r.DamageDone)!.Id == Who,
            _ => here && (won || f.Boss.HpFraction <= Goal / 100f),
        };
        return (this with { Done = Math.Min(done, Goal) }, finished);
    }
}

public sealed partial class Guild
{
    public const int QuestsAtOnce = 3;

    public List<Quest> Quests { get; set; } = [];
    public bool Swapped { get; set; }             // one quest was already sent back since the last fight
    public Dictionary<string, float> Fastest { get; set; } = []; // seconds, by boss and difficulty

    /// <summary>Bosses this guild has stood in front of, the newest last. Nobody asks about others.</summary>
    private List<EncounterDef> Met()
    {
        List<EncounterDef> met = [];
        foreach (EncounterDef e in Ladder) if (Kills.ContainsKey(KeyOf(e)) || Best.ContainsKey(KeyOf(e))) met.Add(e);
        if (met.Count == 0) met.Add(Encounters.Five[0]);
        return [.. met.OrderBy(Loot.LevelOf)];
    }

    /// <summary>"Brannoch", or "Brannoch (Heroic)", without his title.</summary>
    private static string Short(EncounterDef e) => e.Name.Split(',')[0] + (e.Difficulty == Difficulty.Normal ? "" : $" ({e.Difficulty})");

    private static bool CanBeKicked(EncounterDef e)
    {
        static bool Any(EnemyDef who) => who.Abilities.Any(a => a.Spell.Interruptible || a.OnStart.Concat(a.OnFinish).Any(p => p is Summon s && Any(s.Add)));
        return Any(e.Boss) || e.Phases.Any(p => p.OnEnter.Any(x => x is Summon s && Any(s.Add)));
    }

    /// <summary>Another quest, of a kind that is not on the board yet.</summary>
    private Quest FindQuest(QuestKind? not = null)
    {
        Random rng = Dice();
        List<EncounterDef> met = Met();
        EncounterDef[] worth = [.. met.Where(e => Worth(e) > 0f).TakeLast(3)]; // nobody asks for a boss who has been beaten to death
        EncounterDef boss = worth.Length > 0 ? worth[rng.Next(worth.Length)] : met[^1];
        Member[] stars = [.. Members.Where(m => m.InParty && m.Role is Role.Melee or Role.Ranged)];
        EncounterDef? unbeaten = met.FindLast(e => !Kills.ContainsKey(KeyOf(e)));
        float reach = unbeaten is null ? 0f : Best.GetValueOrDefault(KeyOf(unbeaten), 1f);
        var kinds = new List<QuestKind> { QuestKind.Wins };
        if (worth.Length > 0) kinds.AddRange([QuestKind.Flawless, QuestKind.Tidy]);
        if (stars.Length > 1) kinds.Add(QuestKind.Star);
        if (met.Any(e => Loot.LevelOf(e) >= Reached && CanBeKicked(e))) kinds.Add(QuestKind.Kicks);
        if (worth.Length > 0 && Fastest.ContainsKey(KeyOf(boss))) kinds.Add(QuestKind.Swift);
        if (reach > 0.2f) kinds.Add(QuestKind.Reach);
        if (IsRaid(boss)) kinds.Remove(QuestKind.Flawless); // too many to look after
        kinds.RemoveAll(k => k == not || Quests.Any(q => q.Kind == k));
        QuestKind kind = kinds.Count > 0 ? kinds[rng.Next(kinds.Count)] : QuestKind.Wins;
        if (kind == QuestKind.Reach) boss = unbeaten!;
        Member? star = kind == QuestKind.Star ? stars[rng.Next(stars.Length)] : null;
        bool any = kind is QuestKind.Wins or QuestKind.Kicks or QuestKind.Star;
        int goal = kind switch
        {
            QuestKind.Wins => 3,
            QuestKind.Kicks => 5,
            QuestKind.Tidy => 30,
            QuestKind.Swift => 5 * (int)MathF.Ceiling(Fastest[KeyOf(boss)] * 1.05f / 5f), // almost as fast as ever
            QuestKind.Reach => Math.Max(10, 5 * (int)MathF.Round(reach * 0.6f * 20f)),
            _ => 1,
        };
        return new Quest($"quest{rng.NextInt64():x}", kind, goal, Prices.ForQuest(kind, Loot.LevelOf(any ? met[^1] : boss)))
        {
            Boss = any ? "" : boss.Id, Difficulty = any ? Difficulty.Normal : boss.Difficulty, Who = star?.Id ?? "", Least = any ? Reached : 0, About = star?.Name ?? (any ? "" : Short(boss)),
        };
    }

    private void FillTheBoard()
    {
        Quests.RemoveAll(q => q.Who != "" && Find(q.Who) is null);
        while (Quests.Count < QuestsAtOnce) Quests.Add(FindQuest());
    }

    /// <summary>Sends a quest back for another one. Once between two fights.</summary>
    public bool SwapQuest(string id)
    {
        int i = Quests.FindIndex(q => q.Id == id);
        if (i < 0 || Swapped) return false;
        Quest other = FindQuest(Quests[i].Kind);
        Quests[i] = other;
        Swapped = true;
        return true;
    }

    /// <summary>Pays for what this fight finished.</summary>
    private List<Quest> CheckQuests(Fight fight, bool pays)
    {
        var finished = new List<Quest>();
        for (int i = 0; i < Quests.Count; i++)
        {
            (Quests[i], bool done) = Quests[i].After(fight, pays);
            if (done) finished.Add(Quests[i]);
        }
        Quests.RemoveAll(finished.Contains);
        finished = [.. finished.Select(q => q with { Gold = Earn(q.Gold) })];
        foreach (Quest q in finished)
        {
            Gold += q.Gold;
            Tell(NewsKind.Good, $"\"{q.Name}\" is done: {q.Gold} gold. {q.Thanks}");
        }
        return finished;
    }
}
