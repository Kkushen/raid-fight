namespace RaidFight.Sim;

/// <summary>
/// How well somebody leads next to the player, or instead of them. Attention: the share of things they react to, 0..1. Late: how many seconds they are
/// slower than a good leader. Off: by how many seconds their calls usually miss the best moment, and about how many metres their spots are off. Best: the kind of trouble they
/// have an eye for. Blind: the kind they hardly ever see coming.
/// </summary>
public sealed record LeadSkill(float Attention, float Late, float Off, CallKind Best, CallKind Blind)
{
    /// <summary>How much rage their words build up: 1 is normal, 0.6 calm, 1.5 a hothead.</summary>
    public float Cool { get; init; } = 1f;

    /// <summary>How often they say something wrong about what they did not understand, 0..1.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public float Blunders => 0.8f * MathF.Max(0f, 1f - Attention);

    /// <summary>The chance that they call something of this kind.</summary>
    public float AttentionFor(CallKind kind) => kind == Best ? MathF.Min(0.95f, Attention + 0.25f) : kind == Blind ? Attention * 0.25f : Attention;

    /// <summary>All of it as one number, 0..1.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public float Rating =>
        Math.Clamp(0.5f * Attention + 0.25f * (1f - Late / 1.5f) + 0.25f * (1f - Off / 3f), 0f, 1f);
}

public sealed partial class Fight
{
    /// <summary>Somebody who leads next to the player, or null. They have a rage meter of their own.</summary>
    public LeadSkill? CoLeader
    {
        get => _coLeader;
        init { _coLeader = value; _second = value is null ? null : new Speaker("coleader") { Cool = value.Cool }; }
    }
    private readonly LeadSkill? _coLeader;
}
