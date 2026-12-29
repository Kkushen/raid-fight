namespace RaidFight.Sim;

/// <summary>What a line of the log counts. The casts of a raider have no amount.</summary>
public enum LogKind { Damage, Healing, Taken, Casts, Avoidable, Overheal }

/// <summary>What lines are added up by: who did or suffered it, the ability, or the one at the other end.</summary>
public enum LogSplit { Raider, Ability, Other }

/// <summary>
/// One hit, heal or cast of a raider. Other is whom it went to or, for damage taken, whom it came from.
/// Wasted: healing that nobody needed. Of damage taken it is the part that could have been dodged.
/// </summary>
public readonly record struct LogLine(float Time, LogKind Kind, Raider Who, Unit? Other, string What, School School, float Amount, float Wasted, bool Critical);

/// <summary>Several lines together. Key is the id of a raider, or the name of an ability or of whoever was at the other end.</summary>
public sealed record LogSum(string Key, School School)
{
    public int Hits { get; internal set; }
    public int Criticals { get; internal set; }
    public int Casts { get; internal set; }     // only when split by ability
    public float Amount { get; internal set; }
    public float Wasted { get; internal set; }
    public float Largest { get; internal set; }
    public float First { get; internal set; }
    public float Last { get; internal set; }
}

/// <summary>Everything the raid did and suffered, line by line, so that any stretch of the fight can be looked at afterwards.</summary>
public sealed partial class Fight
{
    private const int LinesInBlock = 512;
    private readonly List<LogLine[]> _log = []; // in blocks, because one long list would be copied whenever it grows
    private int _lines;
    private Raider? _careless; // is being hit by something they could have dodged

    public IEnumerable<LogLine> Log
    {
        get { for (int i = 0; i < _lines; i++) yield return _log[i / LinesInBlock][i % LinesInBlock]; }
    }

    private void Note(LogKind kind, Raider who, Unit? other, string what, School school, float amount = 0f, float wasted = 0f, bool critical = false)
    {
        if (_practice || (kind != LogKind.Casts && amount + wasted <= 0f)) return; // practice has no end
        if (_lines == _log.Count * LinesInBlock) _log.Add(new LogLine[LinesInBlock]);
        _log[_lines / LinesInBlock][_lines % LinesInBlock] = new LogLine(Time, kind, who, other, what, school, amount, wasted, critical);
        _lines++;
    }

    /// <summary>Hurts somebody with a thing they could have dodged.</summary>
    private float HurtCareless(Raider r, float amount, Unit by, string what, School school)
    {
        _careless = r;
        float hurt = Hurt(r, amount, by, what, school);
        _careless = null;
        r.AvoidableTaken += hurt;
        return hurt;
    }

    // Derived views share the original events and timestamps.
    private static bool Measures(in LogLine line, LogKind kind, out float amount)
    {
        if (kind is LogKind.Avoidable or LogKind.Overheal)
        {
            amount = line.Wasted;
            return amount > 0 && line.Kind == (kind == LogKind.Avoidable ? LogKind.Taken : LogKind.Healing);
        }
        amount = kind == LogKind.Casts ? 1f : line.Amount;
        return line.Kind == kind;
    }

    /// <summary>The largest first. Who is an id, or null for the whole raid. The times are those of the fight, both included.</summary>
    public List<LogSum> Sums(LogKind kind, string? who, LogSplit split, float from = 0f, float to = float.MaxValue)
    {
        var sums = new Dictionary<string, LogSum>();
        bool casts = split == LogSplit.Ability && kind is LogKind.Damage or LogKind.Healing;
        for (int i = 0; i < _lines; i++)
        {
            ref readonly LogLine line = ref _log[i / LinesInBlock][i % LinesInBlock];
            if (line.Time > to) break;
            if (line.Time < from || (who is not null && line.Who.Id != who)) continue;
            if (!Measures(line, kind, out float amount) && !(casts && line.Kind == LogKind.Casts)) continue;
            string key = split switch { LogSplit.Raider => line.Who.Id, LogSplit.Ability => line.What, _ => line.Other?.Name ?? line.Who.Name };
            if (!sums.TryGetValue(key, out LogSum? sum)) sums[key] = sum = new LogSum(key, line.School);
            if (line.Kind == LogKind.Casts && kind != LogKind.Casts) { sum.Casts++; continue; }
            if (sum.Hits == 0) sum.First = line.Time;
            sum.Last = line.Time;
            sum.Hits++;
            if (line.Critical) sum.Criticals++;
            sum.Amount += amount;
            if (kind is LogKind.Taken or LogKind.Healing) sum.Wasted += line.Wasted;
            sum.Largest = MathF.Max(sum.Largest, amount);
        }
        return [.. sums.Values.Where(s => s.Hits > 0).OrderByDescending(s => s.Amount).ThenByDescending(s => s.Hits).ThenBy(s => s.Key, StringComparer.Ordinal)];
    }

    /// <summary>How much of it there was in each second since the pull.</summary>
    public float[] Flow(LogKind kind, string? who)
    {
        if (!Engaged) return [];
        var flow = new float[(int)(Time - PulledAt) + 1];
        for (int i = 0; i < _lines; i++)
        {
            ref readonly LogLine line = ref _log[i / LinesInBlock][i % LinesInBlock];
            if (Measures(line, kind, out float amount) && (who is null || line.Who.Id == who)) flow[Math.Clamp((int)(line.Time - PulledAt), 0, flow.Length - 1)] += amount;
        }
        return flow;
    }
}
