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

/// <summary>How well the player's voice carries. Talents of the raid leader will change it.</summary>
public sealed record Voice(float Cooldown = 1f, float Power = 1f);

/// <summary>Something the boss is going to do. At is when the raid has to react to it, not when the cast begins.</summary>
public readonly record struct BossTimer(string SpellId, string Name, School School, CallKind Call, float At);

/// <summary>
/// Calls: a word at the right moment. Too early and it is forgotten, too late and there is no time to use it.
/// How much of it arrives is personal: the disciplined listen, the stressed and the unhappy hear half of it.
/// </summary>
public sealed partial class Fight
{
    public const float CallEarliest = 8f, CallLatest = 2f; // seconds before it happens
    private const float CallFades = 3f;                    // earlier than that, it is forgotten over this long
    private const float CallCooldown = 15f;

    private readonly float[] _calledAt = Enumerable.Repeat(-100f, Enum.GetValues<CallKind>().Length).ToArray();
    private readonly float[] _callReadyAt = new float[Enum.GetValues<CallKind>().Length];

    public Voice Voice { get; init; } = new();

    public float CallReadyAt(CallKind kind) => _callReadyAt[(int)kind];

    /// <summary>False if that call was made only a moment ago.</summary>
    public bool Call(CallKind kind)
    {
        int k = (int)kind;
        if (Over || Time < _callReadyAt[k]) return false;
        _calledAt[k] = Time;
        _callReadyAt[k] = Time + CallCooldown * Voice.Cooldown;
        Emit(EventKind.Called, "raid", text: kind.ToString());
        Raider? answers = null; // the one who listens best speaks for the others
        foreach (Raider r in Raiders) if (r.Alive && (answers is null || Listens(r) > Listens(answers))) answers = r;
        if (answers is not null) Say(answers, Moment.Warned);
        return true;
    }

    /// <summary>How much of a call gets through to this raider, 0..1.</summary>
    public float Listens(Raider r)
    {
        Personality p = r.Def.Personality;
        float open = 0.35f + 0.65f * p.Discipline - 0.3f * r.Stress - 0.5f * MathF.Max(0f, 0.5f - r.Morale);
        return Math.Clamp(open * Voice.Power, 0.1f, 1f);
    }

    /// <summary>How well a call made so long ago is timed for what happens now, 0..1.</summary>
    public static float Timing(float ago) => ago switch
    {
        < 0f => 0f,
        < CallLatest => 0.2f + 0.8f * ago / CallLatest,
        <= CallEarliest => 1f,
        < CallEarliest + CallFades => 1f - (ago - CallEarliest) / CallFades,
        _ => 0f,
    };

    private const float Weight = 0.5f; // of a word alone, so that orders and choices still matter

    /// <summary>How prepared a raider is for this kind of trouble if it happens now, 0..1.</summary>
    private float Prepared(Raider r, CallKind kind)
    {
        float timing = Timing(Time - _calledAt[(int)kind]);
        return timing <= 0f ? 0f : Weight * timing * Listens(r);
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
