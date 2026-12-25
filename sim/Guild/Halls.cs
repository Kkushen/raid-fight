using System.Text.Json.Serialization;

namespace RaidFight.Sim;

/// <summary>Where the guild lives. Room is how many raiders fit in, RaidSize how many of them go on a raid (0: none yet), Groups how many parties of five go out at once.</summary>
public sealed record Hall(string Name, int Room, int RaidSize, int Groups, int Price);

/// <summary>
/// How a small guild becomes a big one. Everybody starts with a party of five, and moves twice. Whoever has room for a raid can fight the
/// raid bosses. The party stays for the bosses made for five.
/// </summary>
public sealed partial class Guild
{
    public static readonly Hall[] Halls = [new("Back Room", 10, 0, 1, 0), new("Longhouse", 16, 10, 3, 120), new("Great Hall", 28, 20, 5, 300)];

    private const int BossesForTheFirst = 4, RaidBossesForTheSecond = 4;

    /// <summary>Which of the <see cref="Halls"/> they live in.</summary>
    public int Home { get; set; }

    [JsonIgnore] public Hall Hall => Halls[Home];
    [JsonIgnore] public Hall? NextHall => Home + 1 < Halls.Length ? Halls[Home + 1] : null;
    [JsonIgnore] public int MostRaiders => Hall.Room + (Own is null ? 0 : 1); // their own takes nobody's place
    [JsonIgnore] public int RaidSize => Hall.RaidSize;
    [JsonIgnore] public IEnumerable<Member> Raid => Members.Where(m => m.InRaid);

    /// <summary>What is missing for the next hall besides the gold, or empty.</summary>
    [JsonIgnore] public string HallNeeds => Home switch
    {
        0 when Beaten < BossesForTheFirst => $"Beat {BossesForTheFirst} bosses first.",
        1 when Ladder.Count(e => IsRaid(e) && Kills.ContainsKey(KeyOf(e))) < RaidBossesForTheSecond => $"Beat {RaidBossesForTheSecond} raid bosses first.",
        _ => "",
    };

    /// <summary>Moves into the next hall. Whoever is there already comes along to raids, the best ones first.</summary>
    public bool Grow()
    {
        if (NextHall is not Hall next || HallNeeds != "" || Gold < next.Price) return false;
        Gold -= next.Price;
        Home++;
        FillRaid();
        Tell(NewsKind.Good, $"Command likes what it sees. The guild moves into a {next.Name}. There is room for {next.Room} raiders, for raids of {next.RaidSize}, and for {next.Groups} groups at once.");
        if (this == World) Tell(NewsKind.Info, Home == 1 ? "The Longhouse belonged to the twenty. There are still names on the hooks by the door, and nobody takes them down." : "There is a table with twenty chairs in the Great Hall. For the first time you have enough people for all of them.");
        if (_host is not null) World.Tell(NewsKind.Race, $"{Name} moved into a {next.Name}.");
        return true;
    }

    // ---- who goes on a raid ---------------------------------------------------------------------------

    public static bool IsRaid(EncounterDef boss) => Encounters.IsRaid(boss);

    public const int SmallestRaid = 10;

    /// <summary>Why this boss cannot be fought yet, or empty.</summary>
    public string Locked(EncounterDef boss) =>
        IsRaid(boss) && RaidSize == 0 ? "Raids need a Longhouse." : IsRaid(boss) && Raid.Count() < SmallestRaid ? $"A raid takes {SmallestRaid} people, and you have {Raid.Count()}." : boss.Difficulty > Difficulty.Normal && RaidSize < 20 ? "Heroic and mythic fights need a Great Hall." : "";

    /// <summary>Those who fight this boss: the party, or the raid.</summary>
    public IEnumerable<Member> Lineup(EncounterDef boss) => IsRaid(boss) ? Raid : Party;

    /// <summary>Takes somebody along to raids, or leaves them at home. False if the raid is full.</summary>
    public bool PickForRaid(Member m, bool comes)
    {
        if (comes && !m.InRaid && Raid.Count() >= RaidSize) return false;
        m.InRaid = comes;
        return true;
    }

    /// <summary>The best raid they have: enough tanks and healers first.</summary>
    public void FillRaid()
    {
        List<Member> best = RaidSize == 0 ? [] : Suggest(RaidSize);
        foreach (Member m in Members) m.InRaid = best.Contains(m);
    }

    /// <summary>What the player should know before a raid, or empty.</summary>
    [JsonIgnore] public string RaidWarning
    {
        get
        {
            Member[] raid = [.. Raid];
            int healers = RaidSize / 5;
            return RaidSize == 0 ? "" : raid.Length == 0 ? "Nobody comes along." : raid.Count(m => m.Role == Role.Tank) < 2 ? "Raid bosses need two tanks." : raid.Count(m => m.Role == Role.Healer) < healers ? $"A raid of {RaidSize} needs {healers} healers."
                : raid.Length < RaidSize ? $"There is room for {RaidSize - raid.Length} more." : "";
        }
    }
}
