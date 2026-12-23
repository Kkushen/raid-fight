namespace RaidFight.Sim;

/// <summary>
/// How well somebody leads next to the player. Attention: the share of things they call, 0..1. Late: how many seconds they are
/// slower than a good leader. Off: by how many seconds their calls usually miss the best moment. Best: the kind of trouble they
/// have an eye for. Blind: the kind they hardly ever see coming.
/// </summary>
public sealed record LeadSkill(float Attention, float Late, float Off, CallKind Best, CallKind Blind)
{
    /// <summary>The chance that they call something of this kind.</summary>
    public float AttentionFor(CallKind kind) => kind == Best ? MathF.Min(0.95f, Attention + 0.25f) : kind == Blind ? Attention * 0.25f : Attention;

    /// <summary>All of it as one number, 0..1.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public float Rating =>
        Math.Clamp(0.5f * Attention + 0.25f * (1f - Late / 1.5f) + 0.25f * (1f - Off / 3f), 0f, 1f);
}

public sealed partial class Fight
{
    /// <summary>Somebody who leads next to the player, or null. Their calls have cooldowns of their own, so they never take the player's turn.</summary>
    public LeadSkill? CoLeader { get; init; }
}
