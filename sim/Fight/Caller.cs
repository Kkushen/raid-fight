namespace RaidFight.Sim;

/// <summary>Watches the timers and decides when to shout, as well as its skill allows: it misses some, and is early or late with others.</summary>
internal sealed class Caller(LeadSkill skill, Random rng)
{
    private readonly record struct Plan(float For, float Ahead); // Ahead below 0: did not think of it

    private readonly List<BossTimer> _timers = new();
    private readonly Dictionary<string, Plan> _plans = new();

    public void Watch(Fight f, Func<CallKind, bool> call)
    {
        f.Upcoming(_timers);
        foreach (BossTimer t in _timers)
        {
            float left = t.At - f.Time;
            if (left > 14f) continue;
            if (!_plans.TryGetValue(t.SpellId, out Plan plan) || t.At - plan.For > 5f)
            {
                float miss = (float)(rng.NextDouble() + rng.NextDouble() + rng.NextDouble() - 1.5) * 2f * skill.Off;
                plan = new Plan(t.At, rng.NextDouble() < skill.AttentionFor(t.Call) ? MathF.Max(0.3f, f.BestAhead() - skill.Late + miss) : -1f);
            }
            _plans[t.SpellId] = plan with { For = t.At, Ahead = plan.Ahead >= left && call(t.Call) ? -1f : plan.Ahead };
        }
    }
}
