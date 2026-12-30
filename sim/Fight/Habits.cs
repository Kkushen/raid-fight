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

    /// <summary>How many more seconds of a cast they risk after hearing a formation order.</summary>
    public static float CastGamble(Personality p) => MathF.Max(0f, p.Greed - 0.5f) * 1.6f * (1f - 0.5f * p.Discipline);

    /// <summary>How far below the usual raider they are, 0 for the usual one and everybody better.</summary>
    private static float Lacks(float habit) => MathF.Max(0f, Personality.Usual - habit);

    /// <summary>And how far above, from 0 to 1.</summary>
    private static float Excels(float habit) => MathF.Max(0f, habit - Personality.Usual) / (1f - Personality.Usual);

    /// <summary>What they lose between two spells, in seconds.</summary>
    public static float Gap(Personality p) => 0.125f * GapFactor(p) + ExtraGap(p);
    internal static float GapFactor(Personality p) => 1f - Excels(p.Rotation);
    internal static float ExtraGap(Personality p) => Lacks(p.Rotation) * 0.9f;

    /// <summary>The best have the next spell ready before the last one is done: how much of every action that saves them, 0..1.</summary>
    public static float Overlaps(Personality p) => Excels(p.Rotation) * 0.12f;

    /// <summary>What the best get out of energy and rage, which others let run over. Mana does not run over.</summary>
    internal static float WastesLess(Personality p) => 1f + Excels(p.Rotation) * 0.15f;

    /// <summary>How often they miss the right spell and press the next one, 0..1.</summary>
    public static float WrongSpell(Personality p) => Lacks(p.Rotation) * 0.8f;

    /// <summary>How long a cooldown lies there unused, as a share of the cooldown.</summary>
    public static float ForgetsCooldown(Personality p) => Lacks(p.Rotation) * 0.8f;

    /// <summary>How long it takes them to get going once they have seen the danger, compared with the usual raider.</summary>
    public static float GetsGoing(Personality p) => 1f + Lacks(p.Footwork) * 1.5f - Excels(p.Footwork) * 0.3f;

    /// <summary>How fast they run, compared with the usual raider.</summary>
    public static float Pace(Personality p) => 1f + (p.Footwork - Personality.Usual) * 0.35f;

    /// <summary>From standing still until they are back at work, in seconds.</summary>
    public static float FindsFeet(Personality p) => Lacks(p.Footwork) * 1.6f;

    /// <summary>How much further than needed they run from danger, in metres.</summary>
    public static float RunsTooFar(Personality p) => Lacks(p.Footwork) * 9f;

    /// <summary>How long they stay in one place when nothing makes them move, in seconds.</summary>
    public static float StandsStill(Personality p) => 8f * StandsFactor(p);

    /// <summary>The same for those who fight up close: how long until they shuffle about. Only bad feet do.</summary>
    public static float ShufflesEvery(Personality p) => 1.5f * StandsStill(p);
    internal static float StandsFactor(Personality p) => (1f + Excels(p.Footwork)) / (1f + 5f * Lacks(p.Footwork));

    /// <summary>The needless steps get longer too, in metres.</summary>
    internal static float ExtraSway(Personality p) => Lacks(p.Footwork) * 8f;

    /// <summary>Good feet leave later and still get out in time, in seconds.</summary>
    internal static float LeavesLater(Personality p) => Excels(p.Footwork) * 0.4f;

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
