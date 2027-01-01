namespace RaidFight.Sim;

/// <summary>Every number of the small guild's economy in one place, for tuning and for playing it through without the fights.</summary>
public static class Prices
{
    // ---- coming in ------------------------------------------------------------------------------------

    public const int Start = 40;
    public static int ForWinning(int stage) => 5 + 5 * stage;

    /// <summary>For the guild that beats a boss before the other one does, on top of the usual gold. The second gets nothing.</summary>
    public static int Bounty(int stage) => 10 + 10 * stage;

    /// <summary>How much a fight is still worth to somebody who is so many stages further: all of it at their own stage, half one below, then nothing.</summary>
    public static float Worth(int ahead) => ahead <= 0 ? 1f : ahead == 1 ? 0.5f : 0f;

    /// <summary>The same for the other parties, who only go to bosses for five: never less than half, or they would earn nothing once the guild raids.</summary>
    public static float WorthElsewhere(int ahead) => MathF.Max(0.5f, Worth(ahead));

    public static int ForMany(int raiders) => Math.Max(1, raiders / Guild.PartySize); // ten raiders earn twice as much as five
    public static int ForSelling(Item i) => 5 + 5 * (i.Level / 3); // little, or old gear would pay for everything

    /// <summary>What a quest pays, by how much work it is and which boss it is about.</summary>
    public static int ForQuest(QuestKind kind, int stage) => 5 * (int)MathF.Round((1f + 0.25f * (stage - 1)) * kind switch
    {
        QuestKind.Kicks or QuestKind.Star => 3f,
        QuestKind.Wins or QuestKind.Reach => 4f,
        _ => 5f,
    });

    private const int PaysFor = 6;

    /// <summary>How much of the gold a boss still brings who was beaten so many times: all of it six times, half of it six more times, then nothing.</summary>
    public static float Fresh(int wins) => wins < PaysFor ? 1f : wins < 2 * PaysFor ? 0.5f : 0f;

    // ---- going out ------------------------------------------------------------------------------------

    public const int Stew = 15, Potions = 20, Salts = 25, Ale = 20;
    public static int ForItem(Item i) => 50 * i.Level + (i.Bonus != Bonus.None || i.Boon != Quirk.None ? 20 : 0);
    public static int ForDrill(int before) => 30 + 15 * before;

    /// <summary>A star costs as much as four or five weak raiders, a solid one as much as two. Their gear comes along, so it costs too.</summary>
    public static int ForHiring(Member m) => 5 * (int)MathF.Round(5f + 110f * MathF.Pow(Guild.Rating(m.Def), 4f) + Guild.LevelOf(m) + 2f * m.GearLevel);


    // A ten-fight contract costs six bookings. Both include a share of wins.
    public static int OneFight(LeadSkill s) => 5 * (int)MathF.Ceiling(1.5f + 25f * MathF.Pow(WorthOf(s), 3f));
    public static int ForLeader(LeadSkill s) => 6 * OneFight(s);
    public static int ShareOf(LeadSkill s) => 5 * (int)MathF.Round(1f + 6f * WorthOf(s));
    private static float WorthOf(LeadSkill s) => Math.Clamp(s.Rating - 0.1f * (s.Cool - 1f), 0f, 1f);

    // ---- experience -----------------------------------------------------------------------------------

    public const int MostLevels = 10, MostDrills = 6;
    public const float DrillGives = 0.05f, DrillsUpTo = 0.95f;

    private static readonly int[] ThreeRowsOpenAt = [2, 4, 6], SixRowsOpenAt = [2, 3, 5, 6, 8, 10];

    /// <summary>The level from which each row of a talent tree is open.</summary>
    public static int[] RowsOpenAt(int rows) => rows <= 3 ? ThreeRowsOpenAt : SixRowsOpenAt;

    /// <summary>Experience increases output and health between levels. Only new choices wait for the full bar.</summary>
    public const float PowerPerLevel = 0.04f;
    public static float Growth(int xp) => PowerPerLevel * Math.Clamp(xp, 0, XpAt(MostLevels)) / XpNeeded;

    /// <summary>From one level to the next. A win at one's own stage is half of it.</summary>
    public const int XpNeeded = 20, XpForWinning = 10, XpForLosing = 3;

    /// <summary>What somebody of this level learns from a fight. Losing teaches a little, more so if it was close.</summary>
    public static float XpFor(int level, int stage, bool won, float bossHealthLeft) => Worth(level - stage) * (won ? XpForWinning : XpForLosing * (1f - bossHealthLeft));

    public static (int Level, int Into) LevelAt(int xp) => xp >= XpAt(MostLevels) ? (MostLevels, xp - XpAt(MostLevels)) : (1 + xp / XpNeeded, xp % XpNeeded);

    public static int XpAt(int level) => XpNeeded * (level - 1);

    /// <summary>The same progress for a save from when every level took longer than the one before.</summary>
    internal static int FromOldXp(int xp)
    {
        int level = 1;
        while (level < MostLevels && xp >= 5 + 5 * level) xp -= 5 + 5 * level++;
        return XpAt(level) + (level == MostLevels ? 0 : xp * XpNeeded / (5 + 5 * level));
    }
}
