namespace RaidFight.Sim;

/// <summary>
/// The bosses for a group of five, in the order they are met. Each teaches one new thing and brings back one or two
/// that are known by then. Every boss has a file of its own; what they need beyond the usual pieces is in BossMoves.cs.
/// </summary>
public static class FiveBosses
{
    public static readonly EncounterDef[] All = [Encounters.Brannoch, Ashka.Boss, Gorrum.Boss, Nettle.Boss, Ordane.Boss, Lisbeth.Boss, Brothers.Boss, Osric.Boss, Edric.Boss, Halvard.Boss];

    internal static readonly Loot.Set[] Drops = [Ashka.Drops, Gorrum.Drops, Nettle.Drops, Ordane.Drops, Lisbeth.Drops, Brothers.Drops, Osric.Drops, Edric.Drops, Halvard.Drops];

    /// <summary>Its place in the order, or -1. Every second boss drops one level more.</summary>
    public static int IndexOf(string id) => Array.FindIndex(All, e => e.Id == id);
}

internal static class ForFive
{
    /// <summary>They are balanced for five. For more raiders these are only first guesses.</summary>
    public static SizeTuning[] Tuned(float health, float mechanics, float attrition, float tank) => Sized(health, mechanics * Unforgiving, attrition, tank);

    /// <summary>What mistakes cost on all of them. Turn this one to make every boss need its leader more, or less.</summary>
    private const float Unforgiving = 1.1f;

    private static SizeTuning[] Sized(float health, float mechanics, float attrition, float tank) =>
    [
        new(health, mechanics, attrition, tank), new(health * 2.1f, mechanics, attrition * 1.2f, tank * 1.1f),
        new(health * 4.5f, mechanics, attrition * 1.2f, tank * 1.2f), new(health * 8.5f, mechanics, attrition * 1.2f, tank * 1.3f),
    ];
}
