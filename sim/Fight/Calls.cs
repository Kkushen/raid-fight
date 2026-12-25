namespace RaidFight.Sim;

/// <summary>What the player can shout before something happens. Each one prepares the raid for one kind of trouble.</summary>
public enum CallKind
{
    Dodge,  // get off the ground, or away with a mark
    Brace,  // a blow or a push is coming
    Kick,   // be ready to interrupt
    Adds,   // helpers of the boss are coming
    Gather, // somebody or something needs people standing close
}

/// <summary>The player's voice. Cool: how much rage their words build up, lower is better. Power: how much of them arrives.</summary>
public sealed record Voice(float Cool = 1f, float Power = 1f);

/// <summary>Something the boss is going to do. At is when the raid has to react to it, not when the cast begins.</summary>
public readonly record struct BossTimer(string SpellId, string Name, School School, CallKind Call, float At);

/// <summary>
/// Calls: a word at the right moment. Too early and it is forgotten, too late and there is no time to use it, and the
/// right moment is different for everybody.
/// How much of it arrives is personal: the disciplined listen, the stressed and the unhappy hear half of it.
/// </summary>
public sealed partial class Fight
{

    private readonly List<BossTimer> _next = new();
    private Leader? _coLead;
    private readonly List<FightEvent> _seen = new(); // what happened in the last step

    private readonly Voice _voice = new();
    public Voice Voice { get => _voice; init { _voice = value; _player.Cool = value.Cool; } }

    /// <summary>When the player can call this: at once, unless they have overheated.</summary>
    public float CallReadyAt(CallKind kind) => _player.SilentUntil;

    /// <summary>False if the player has no voice left, or said the same just now.</summary>
    public bool Call(CallKind kind) => Shout(kind, _player);

    private bool Shout(CallKind kind, Speaker who)
    {
        int k = (int)kind;
        if (Over || !Engaged || who.IsSilent || Time < who.CalledAt[k] + Temper.SameCallAfter) return false;
        who.CalledAt[k] = Time;
        float ahead = Expected(kind);
        Emit(EventKind.Called, who.Id, text: kind.ToString(), amount: ahead < 0f ? 0f : Readiness(ahead), duration: ahead);
        Raider? answers = null; // the one who listens best speaks for the others
        foreach (Raider r in Raiders) if (r.Alive && (answers is null || Listens(r) > Listens(answers))) answers = r;
        if (answers is not null) Say(answers, Moment.Warned);
        Heat(who, Temper.PriceOf(kind) * Timed(kind, ahead));
        return true;
    }

    private void StepCoLeader()
    {
        if (CoLeader is null || _second is null) return;
        _coLead ??= new Leader(_chatter.Next(100000), CoLeader);
        _coLead.Lead(this, _seen);
    }

    internal bool CoLeaderCalls(CallKind kind) => Shout(kind, _second!);
    internal void CoLeaderOrders(Order order) => Issue(order, _second);
    internal float CoLeaderPrice(CallKind kind) => Temper.PriceOf(kind) * Timed(kind, Expected(kind)) * _second!.Cool;
    internal float PlayerCalledAt(CallKind kind) => _player.CalledAt[(int)kind];
    internal float PlayerOrderedAt => _player.OrderedAt;

    private float LastCall(CallKind kind) => MathF.Max(_player.CalledAt[(int)kind], _second?.CalledAt[(int)kind] ?? -100f);

    /// <summary>In how many seconds something comes that this call is for, or -1.</summary>
    private float Expected(CallKind kind)
    {
        Upcoming(_next);
        foreach (BossTimer t in _next) if (t.Call == kind && t.At - Time is >= 0f and < 20f) return t.At - Time;
        return -1f;
    }

    /// <summary>How much of a call gets through to this raider, 0..1.</summary>
    public float Listens(Raider r)
    {
        Personality p = r.Def.Personality;
        float open = 0.35f + 0.65f * p.Discipline - 0.3f * r.Stress - 0.5f * MathF.Max(0f, 0.5f - r.Morale) - 0.35f * Hot(Loudest);
        return Math.Clamp(open * Voice.Power, 0.1f, 1f);
    }

    /// <summary>
    /// How well a call made so many seconds ahead fits this raider, 0..1. Everybody has a best moment: the slow need it sooner,
    /// the careless have forgotten it by then, and the stressed are slower than they think.
    /// </summary>
    private static float Fits(Raider r, float ahead) => ahead < 0f ? 0f : Habits.CallFits(r.Def.Personality, MathF.Max(0f, ahead - 0.8f * r.Stress));

    /// <summary>The same for the whole raid, on average. The interface draws it as a curve.</summary>
    public float Readiness(float ahead)
    {
        float sum = 0f;
        int n = 0;
        foreach (Raider r in Raiders) if (r.Alive) (sum, n) = (sum + Fits(r, ahead), n + 1);
        return n == 0 ? 0f : sum / n;
    }

    /// <summary>How many seconds ahead a call reaches most of them.</summary>
    public float BestAhead()
    {
        float best = 0f, most = -1f;
        for (float ahead = 1f; ahead <= 9f; ahead += 0.25f)
            if (Readiness(ahead) is float now && now > most) (best, most) = (ahead, now);
        return best;
    }

    private const float Weight = 0.6f; // of a word alone, so that orders and choices still matter

    /// <summary>How prepared a raider is for this kind of trouble if it happens now, 0..1.</summary>
    private float Prepared(Raider r, CallKind kind)
    {
        float since = Time - LastCall(kind);
        if (since > 20f) return 0f;
        float fits = MathF.Max(Fits(r, Time - _player.CalledAt[(int)kind]), _second is null ? 0f : Fits(r, Time - _second.CalledAt[(int)kind]));
        return Weight * fits * Listens(r);
    }

    /// <summary>Somebody caught out although there was a call says why it did not help.</summary>
    private void Regret(Raider r, CallKind kind)
    {
        float ago = Time - LastCall(kind);
        if (ago > 14f || Fits(r, ago) > 0.3f || _chatter.NextDouble() > 0.35) return;
        Say(r, ago < Habits.BestCall(r.Def.Personality) ? Moment.TooLate : Moment.Forgot);
    }

    /// <summary>Those who brace take less of a blow.</summary>
    private float Braced(Raider r) => 1f - 0.6f * Prepared(r, CallKind.Brace);

    // ---- what the boss does next --------------------------------------------------------------

    /// <summary>What to call for an ability, or null when there is nothing to prepare for.</summary>
    public static CallKind? CallFor(BossAbility a)
    {
        if (a.Spell.Interruptible) return CallKind.Kick;
        foreach (Piece p in a.OnStart.Concat(a.OnFinish))
        {
            switch (p)
            {
                case Zone z: return z.Soak ? CallKind.Gather : a.OnFinish.Any(x => x is Repel) ? CallKind.Brace : CallKind.Dodge;
                case Summon: return CallKind.Adds;
                case Vines: continue; // what comes with them says what to do
                case Shade: return CallKind.Gather;
                case Charge: return CallKind.Dodge; // away with the mark, or out of the way
                case Shots: return CallKind.Brace;
                case Hunt: return CallKind.Brace;
                case Cage: return CallKind.Adds;
                case Soul: return CallKind.Gather;
                case Toll: return CallKind.Brace;
                case Flurry: return CallKind.Brace;
                case Repel: return CallKind.Brace;
                case HitTarget { Damage: > 40f }: return CallKind.Brace;
                case HitRaid { Steady: false }: return CallKind.Brace;
            }
        }
        return null;
    }

    /// <summary>What the boss will do, soonest first. It can come later than this if the boss is busy, never sooner.</summary>
    public void Upcoming(List<BossTimer> into)
    {
        into.Clear();
        if (Over || !Engaged) return;
        BossAbility[] all = Boss.Def.Abilities;
        float free = MathF.Max(Time, Boss.NextCastAt);
        if (Boss.Casting is not null) free = MathF.Max(free, Boss.CastEndsAt + (Boss.CastingAbility?.Holds ?? 0f));
        for (int i = 0; i < all.Length; i++)
        {
            BossAbility a = all[i];
            if (_phase < a.FromPhase || _phase > a.UntilPhase || CallFor(a) is not CallKind call) continue;
            float acts = a.OnStart.Length > 0 || a.Spell.Interruptible ? 0f : a.Spell.CastTime;
            bool now = Boss.Casting is not null && Boss.CastingAbility == a && acts > 0f;
            into.Add(new BossTimer(a.Spell.Id, a.Spell.Name, a.Spell.School, call, now ? Boss.CastEndsAt : MathF.Max(Boss.AbilityReadyAt[i], free) + acts));
        }
        into.Sort((x, y) => x.At.CompareTo(y.At));
    }

    /// <summary>The boss's health when it changes next, or 0, and what to call for that.</summary>
    public (float Health, CallKind? Call) NextPhase()
    {
        if (_phase >= Encounter.Phases.Length) return (0f, null);
        PhaseDef next = Encounter.Phases[_phase];
        return (next.BelowHealth, next.OnEnter.Any(p => p is Summon) ? CallKind.Adds : null);
    }
}
