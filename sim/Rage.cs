namespace RaidFight.Sim;

/// <summary>
/// Every number of the rage meter. Whoever leads gets louder with every word, and cools down while they are quiet.
/// 1 is a full meter. Change these to change how much a leader can say.
/// </summary>
public static class Temper
{
    public const float QuietFor = 2.5f;         // seconds of silence before it begins to cool
    public const float CoolsBy = 0.028f;        // a second
    public const float WellTimed = 0.5f, BadlyTimed = 2f; // how much of its price a perfect call costs, and a useless one
    public const float OneRaider = 0.35f;       // of the price, when an order is for one raider
    public const float SilentFor = 5f;          // seconds after it was full
    public const float AfterSilence = 0.5f;     // where it stands then
    public const float HotFrom = 0.6f;          // below this nobody minds
    public const float SameCallAfter = 1f;      // seconds, so that a double click is one call
    public const float SlowerBy = 0.6f;         // at most: how much longer they take to react
    public const float IgnoredAt = 0.4f;        // the chance that an order is ignored by an undisciplined raider, when it is full

    public static float PriceOf(CallKind call) => call == CallKind.Kick ? 0.24f : 0.3f;

    /// <summary>For the whole raid.</summary>
    public static float PriceOf(OrderKind order) => order switch
    {
        OrderKind.Burn => 0.45f,
        OrderKind.HealUp => 0.35f,
        OrderKind.Burst or OrderKind.PlaySafe or OrderKind.Hype or OrderKind.Stack => 0.3f,
        OrderKind.Spread or OrderKind.Special or OrderKind.Calm => 0.25f,
        OrderKind.Defensive or OrderKind.Move or OrderKind.Shift or OrderKind.GetIn or OrderKind.GetOut or OrderKind.Behind => 0.2f,
        OrderKind.Focus or OrderKind.TurnBoss or OrderKind.DragBoss => 0.15f,
        OrderKind.Hold or OrderKind.Home or OrderKind.Interrupt or OrderKind.Dispel => 0.1f,
        _ => 0.08f,
    };
}

/// <summary>Somebody who leads: what they have called, and how loud they have become.</summary>
internal sealed class Speaker(string id)
{
    private static readonly int Kinds = Enum.GetValues<CallKind>().Length, Orders = Enum.GetValues<OrderKind>().Length;

    public readonly string Id = id;
    public readonly float[] CalledAt = Enumerable.Repeat(-100f, Kinds).ToArray();
    public float Rage, SilentUntil, Cool = 1f;
    public float OrderedAt = -100f; // the last order to more than one raider

    private readonly float[] _orderedAt = Enumerable.Repeat(-1f, Orders).ToArray(), _paid = new float[Orders];
    private float _spokeAt = -100f;

    public bool IsSilent => SilentUntil > 0f;

    public void Add(float heat, float now)
    {
        Rage = MathF.Min(1f, Rage + heat * Cool);
        _spokeAt = now;
        if (Rage >= 1f && !IsSilent) SilentUntil = now + Temper.SilentFor;
    }

    /// <summary>What an order costs. The same one to several raiders at the same moment never costs more than telling everybody.</summary>
    public float Charge(OrderKind order, bool one, float now)
    {
        int k = (int)order;
        if (_orderedAt[k] != now) (_orderedAt[k], _paid[k]) = (now, 0f);
        float price = Temper.PriceOf(order), more = MathF.Min(price - _paid[k], one ? price * Temper.OneRaider : price);
        _paid[k] += more;
        if (!one) OrderedAt = now;
        return more;
    }

    /// <summary>Whether this is still the same breath in which that order was given. Then nothing stops it halfway.</summary>
    public bool IsSaying(OrderKind order, float now) => _orderedAt[(int)order] == now;

    /// <summary>True at the moment they find their voice again.</summary>
    public bool Step(float now)
    {
        if (SilentUntil > 0f)
        {
            Rage = Temper.AfterSilence + (1f - Temper.AfterSilence) * Math.Clamp((SilentUntil - now) / Temper.SilentFor, 0f, 1f);
            if (now < SilentUntil) return false;
            SilentUntil = 0f;
            return true;
        }
        if (now - _spokeAt >= Temper.QuietFor) Rage = MathF.Max(0f, Rage - Temper.CoolsBy * Fight.Dt);
        return false;
    }
}

public sealed partial class Fight
{
    private readonly Speaker _player = new("raid");
    private readonly Speaker? _second;

    /// <summary>How hot the player has become, 0 to 1. Calls and orders heat it up, silence cools it. When it is full, nobody listens for a while.</summary>
    public float Rage => _player.Rage;
    /// <summary>The player has overheated and cannot say anything before this, or 0.</summary>
    public float SilentUntil => _player.SilentUntil;
    /// <summary>The same for the co-leader.</summary>
    public float CoLeaderRage => _second?.Rage ?? 0f;

    private float Loudest => MathF.Max(_player.Rage, CoLeaderRage);

    /// <summary>How much too hot a leader is, 0..1.</summary>
    private static float Hot(float rage) => MathF.Max(0f, (rage - Temper.HotFrom) / (1f - Temper.HotFrom));

    private void StepRage()
    {
        if (_player.Step(Time)) Emit(EventKind.Overheated, _player.Id);
        if (_second?.Step(Time) == true) Emit(EventKind.Overheated, _second.Id);
    }

    /// <summary>What this call would add to the player's meter right now.</summary>
    public float PriceNow(CallKind kind) => Temper.PriceOf(kind) * Timed(kind, Expected(kind)) * Voice.Cool;
    /// <summary>The same for an order to the whole raid.</summary>
    public float PriceNow(OrderKind kind) => Temper.PriceOf(kind) * Voice.Cool;

    private float Timed(CallKind kind, float ahead)
    {
        (float health, CallKind? call) = NextPhase();
        if (ahead < 0f && call == kind && Boss.HpFraction - health < 0.05f) return 1f; // no timer says when, so nobody can time it
        return Temper.BadlyTimed - (Temper.BadlyTimed - Temper.WellTimed) * (ahead < 0f ? 0f : Readiness(ahead));
    }

    private void Heat(Speaker who, float heat)
    {
        bool was = who.IsSilent;
        who.Add(heat, Time);
        if (!was && who.IsSilent) Emit(EventKind.Overheated, who.Id, amount: 1f, duration: Temper.SilentFor);
    }

    /// <summary>A leader who only shouts is not always obeyed.</summary>
    private bool Ignores(Raider r, Speaker who)
    {
        float hot = Hot(who.Rage);
        if (hot <= 0f || Roll() >= hot * Temper.IgnoredAt * (1.4f - r.Def.Personality.Discipline)) return false;
        Emit(EventKind.Ignored, r.Id, who.Id);
        return true;
    }
}
