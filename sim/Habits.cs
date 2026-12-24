namespace RaidFight.Sim;

/// <summary>
/// How a personality turns into seconds. The fight and the raider sheet both use these, so the sheet always tells the truth:
/// change a number here and the sheet explains the new one. Everything is for a calm raider in a good mood, on average.
/// </summary>
public static class Habits
{
    /// <summary>From when danger shows until they start to run.</summary>
    public static float NoticesAfter(Personality p) => 0.25f + (1f - p.Awareness) * 2.1f;

    /// <summary>How much room they like around them when they have ended up somewhere, in metres. The nervous want more.</summary>
    public static float KeepsAway(Personality p) => 1.4f + (1f - p.Composure) * 1.6f;

    /// <summary>From an order until they follow it, before stress and rage.</summary>
    public static float FollowsAfter(Personality p) => 0.55f + (1f - p.Discipline) * 1.3f;

    /// <summary>The best moment to call for them, in seconds before the thing it warns of. The unaware need more time.</summary>
    public static float BestCall(Personality p) => 2.85f + (1f - p.Awareness) * 2.9f;

    /// <summary>
    /// The two moments at which a call is worth half as much. Later than Latest they cannot react in time, and awareness makes up
    /// for some of that. Earlier than Earliest they have forgotten it, and discipline makes them remember longer.
    /// </summary>
    public static (float Latest, float Earliest) CallWindow(Personality p) => (BestCall(p) - (0.8f + 1.4f * p.Awareness), BestCall(p) + 1.2f + 3.5f * p.Discipline);

    /// <summary>How well a call made so long ago fits them, 0..1. A bell around their best moment, with a side of its own for early and late.</summary>
    public static float CallFits(Personality p, float ago)
    {
        if (ago < 0f) return 0f;
        float best = BestCall(p), off = (ago - best) / ((ago < best ? CallWindow(p).Latest : CallWindow(p).Earliest) - best);
        return MathF.Pow(0.5f, off * off);
    }

    /// <summary>The moment at which a call helps these people most together.</summary>
    public static float BestCall(IReadOnlyCollection<Personality> group)
    {
        float best = 0f, most = -1f;
        for (float ago = 0f; ago <= 12f; ago += 0.25f)
        {
            float fits = group.Sum(p => CallFits(p, ago));
            if (fits > most) (best, most) = (ago, fits);
        }
        return best;
    }
}
