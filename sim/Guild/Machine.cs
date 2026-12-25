namespace RaidFight.Sim;

/// <summary>
/// The raid leader of the other guild is an AI. Its raiders are people from the same pool as the player's. It is polite, and it never gets
/// tired. {0} is the boss.
/// </summary>
public static class Machine
{
    public const string Name = "The Machine";

    private static readonly string[] First =
    [
        "{0}: done. I would have waited for you, but I don't know how.", "{0}: as calculated. My raiders asked for applause. I have scheduled it.",
        "I have beaten {0}. Please don't be sad. I read that it affects your voice.", "I have beaten {0} and can send you my notes. They are 4,000 pages.",
        "{0}: done. I said 'well done' to everybody. It took 0.2 seconds.", "I have beaten {0}. My raiders cheered. I have asked them to explain it.",
    ];

    private static readonly string[] Second =
    [
        "I have beaten {0} as well. I took the time to do it properly.", "You were faster against {0}. I have corrected the mistake. His name is Kevin.",
        "{0}, also done. Second place is the first place after the first.",
        "{0} is beaten here too. I waited until you were finished. Command calls that manners.",
    ];

    private static readonly string[] Beaten =
    [
        "You beat {0} first. I had given you 11 percent.", "Well played against {0}. I had expected less.",
        "{0}, before me? I will now watch your fight 9,000 times.", "Congratulations on {0}. I am told that shouting helped.",
        "You beat {0}. I have compared our calls. The words are the same.", "{0} is yours. My raiders say that you laugh during fights. I have made a note.",
    ];

    /// <summary>They beat a boss before the player.</summary>
    internal static string WasFirst(string boss, int round) => Say(First, boss, round);
    /// <summary>They beat a boss after the player.</summary>
    internal static string CameSecond(string boss, int round) => Say(Second, boss, round);
    /// <summary>The player beat a boss before them.</summary>
    internal static string WasBeaten(string boss, int round) => Say(Beaten, boss, round);

    private static string Say(string[] lines, string boss, int round) => $"{Name}: \"{string.Format(lines[round % lines.Length], boss)}\"";
}
