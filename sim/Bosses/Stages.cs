namespace RaidFight.Sim;

/// <summary>One step of the way up. Number is also the level everybody should have, and the level of what its bosses carry.</summary>
public sealed record Stage(int Number, string Name, int Size, EncounterDef[] Bosses);

/// <summary>
/// The way of a small guild: five dungeons for five, then the first raid for ten, one boss at a time. A stage is made for raiders
/// of its number in level, who wear most of what the stage before gives. Every one of them is about as much harder as a level and a set of gear make them stronger.
/// </summary>
public static class Stages
{
    public static readonly Stage[] All =
    [
        new(1, "The Valley Road", 5, [Brannoch.Boss, Ashka.Boss]),
        new(2, "Quarry and Mire", 5, [Gorrum.Boss, Nettle.Boss]),
        new(3, "The Old Temple", 5, [Ordane.Boss, Lisbeth.Boss]),
        new(4, "The Bell Road", 5, [Brothers.Boss, Osric.Boss]),
        new(5, "The Frozen Lake", 5, [Edric.Boss, Halvard.Boss]),
        new(6, "The Cinder Gate", 10, [Morvane.Boss]),
        new(7, "Coldwater Hall", 10, [Ysolde.Boss]),
        new(8, "Hollow Hill", 10, [Gravemaw.Boss]),
        new(9, "The Broken Coast", 10, [Voltharax.Boss]),
    ];

    /// <summary>The stage of a boss, 1 to 9, whatever the difficulty.</summary>
    public static int Of(EncounterDef boss) => Array.Find(All, s => Array.Exists(s.Bosses, b => b.Id == boss.Id))?.Number ?? 1;
}
