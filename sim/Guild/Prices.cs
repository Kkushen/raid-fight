namespace RaidFight.Sim;

/// <summary>Every number of the small guild's economy in one place, for tuning and for playing it through without the fights.</summary>
public static class Prices
{
    // ---- coming in ------------------------------------------------------------------------------------

    public const int Start = 40;
    public const float FirstKill = 2f;            // times the usual gold
    public static int ForWinning(int lootLevel) => 10 + 10 * lootLevel;
    public static int ForMany(int raiders) => Math.Max(1, raiders / Guild.PartySize); // ten raiders earn twice as much as five
    public static int ForSelling(Item i) => 5 * i.Level + (i.Bonus != Bonus.None || i.Boon != Quirk.None ? 5 : 0);

    /// <summary>What a quest pays, by how much work it is and which boss it is about.</summary>
    public static int ForQuest(QuestKind kind, int lootLevel) => 5 * (int)MathF.Round((1f + 0.5f * (lootLevel - 1)) * kind switch
    {
        QuestKind.Kicks or QuestKind.Star => 4f,
        QuestKind.Wins or QuestKind.Reach => 5f,
        _ => 6f,
    });

    // ---- going out ------------------------------------------------------------------------------------

    public const int Stew = 15, Potions = 20, Salts = 25, Ale = 20;
    public static int ForItem(Item i) => 50 * i.Level + (i.Bonus != Bonus.None || i.Boon != Quirk.None ? 20 : 0);
    public static int ForDrill(int before) => 30 + 15 * before;
    public static int ForHiring(Member m) => 5 * (int)MathF.Round(7f + 12f * Guild.Rating(m.Def) + Guild.LevelOf(m));

    /// <summary>What a co-leader wants once, 20 to about 200, and then of the gold for every win, in percent. Losing costs nothing.</summary>
    public static int ForLeader(LeadSkill s) => 5 * (int)MathF.Round(3f + 50f * MathF.Pow(WorthOf(s), 3f));
    public static int ShareOf(LeadSkill s) => 5 * (int)MathF.Round(1f + 6f * WorthOf(s));
    private static float WorthOf(LeadSkill s) => Math.Clamp(s.Rating - 0.1f * (s.Cool - 1f), 0f, 1f);

    // ---- experience -----------------------------------------------------------------------------------

    public const int MostLevels = 10, MostDrills = 6;
    public const float DrillGives = 0.05f, DrillsUpTo = 0.95f;

    private static readonly int[] ThreeRowsOpenAt = [2, 4, 6], SixRowsOpenAt = [2, 3, 4, 6, 8, 10];

    /// <summary>The level from which each row of a talent tree is open.</summary>
    public static int[] RowsOpenAt(int rows) => rows <= 3 ? ThreeRowsOpenAt : SixRowsOpenAt;

    public static int XpForWinning(int lootLevel) => 8 + 2 * lootLevel;
    public static int XpForLosing(float bossHealthLeft) => (int)MathF.Round(4f * (1f - bossHealthLeft));

    /// <summary>From this level to the next.</summary>
    public static int XpNeeded(int level) => 5 + 5 * level;

    public static (int Level, int Into) LevelAt(int xp)
    {
        int level = 1;
        while (level < MostLevels && xp >= XpNeeded(level)) xp -= XpNeeded(level++);
        return (level, xp);
    }

    public static int XpAt(int level) => Enumerable.Range(1, level - 1).Sum(XpNeeded);
}
