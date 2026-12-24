namespace RaidFight.Sim;

/// <summary>
/// How well somebody leads. The same numbers for a hired co-leader and for the autopilot. All of it is after training and talents.
/// Attention: the share of things they notice, 0..1, for calls and for orders. Late: how many seconds they are slower than a good
/// leader. Off: by how many seconds their calls usually miss the best moment. Best: the kind of trouble they have an eye for.
/// Blind: the kind they hardly ever see coming, or null. Wrong: the chance that what they do is the wrong thing, 0..1: another
/// call, the wrong raider, the wrong spot. Heat: times the heat that their calls would add for the player.
/// </summary>
public sealed record LeadSkill(float Attention, float Late, float Off, CallKind Best, CallKind? Blind, float Wrong = 0f, float Heat = 1f)
{
    /// <summary>The chance that they notice something of this kind.</summary>
    public float AttentionFor(CallKind kind) => kind == Best ? MathF.Max(Attention, MathF.Min(0.95f, Attention + 0.2f)) : kind == Blind ? Attention * 0.25f : Attention;

    /// <summary>All of it as one number, 0..1.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public float Rating => Math.Clamp(
        0.45f * Attention + 0.2f * (1f - MathF.Min(1f, Late / 1.5f)) + 0.2f * (1f - MathF.Min(1f, Off / 3f)) + 0.15f * (1f - MathF.Min(1f, Wrong / 0.4f)), 0f, 1f);
}

public sealed partial class Fight
{
    /// <summary>Somebody who leads for the player, or null. What they do has cooldowns of its own, so they never take the player's turn.</summary>
    public LeadSkill? CoLeader { get; init; }
}
