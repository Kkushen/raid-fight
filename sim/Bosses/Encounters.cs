namespace RaidFight.Sim;

/// <summary>Every boss, in the order they are met. The order comes from <see cref="Stages"/>, and what a boss does is in a file of its own.</summary>
public static class Encounters
{
    /// <summary>The bosses for a group of five. Each teaches one new thing and brings back one or two that are known by then.</summary>
    public static readonly EncounterDef[] Five = [.. Stages.All.Where(s => s.Size == 5).SelectMany(s => s.Bosses)];

    /// <summary>The bosses for a whole raid.</summary>
    public static readonly EncounterDef[] Raids = [.. Stages.All.Where(s => s.Size > 5).SelectMany(s => s.Bosses)];

    public static readonly EncounterDef[] All = [.. Five, .. Raids];

    public static EncounterDef Get(string id) =>
        Array.Find(All, e => e.Id == id) ?? throw new ArgumentException($"There is no boss called \"{id}\".");

    public static bool IsRaid(EncounterDef boss) => !Array.Exists(Five, e => e.Id == boss.Id);
}
