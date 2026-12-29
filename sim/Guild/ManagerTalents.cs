using System.Text.Json.Serialization;

namespace RaidFight.Sim;

public enum Branch { Fight, Purse, Roster }

/// <summary>
/// Something the player learns as a manager. Two of them in one row of a branch exclude each other. Text says what it does at a rank from 1 to Ranks.
/// </summary>
public sealed record ManagerTalent(string Id, string Name, Branch Branch, int Row, int Ranks, Func<int, string> Text);

/// <summary>What the manager gives everybody who walks into a fight, as factors.</summary>
public sealed record Backing(float Damage = 1f, float Healing = 1f, float Health = 1f, float Speed = 1f, int BurnBonus = 0, int HealSeconds = 0)
{
    public static readonly Backing None = new();
}

/// <summary>
/// The player levels up like their raiders and gets a point for each level, which is there for good: nothing is ever unlearned. All of it is small, a
/// full fight branch is worth a little more than half a level. The points reach for one and a half of the three branches, and that is the choice.
/// </summary>
public static class ManagerTalents
{
    // A row is open once so many points are in its branch.
    private static readonly int[] RowsOpenAt = [0, 2, 3, 5];
    public static int Needs(ManagerTalent t) => RowsOpenAt[t.Row];

    // The numbers, here so that the texts and the rules cannot differ. All in percent.
    internal const int Burn = 10, March = 5, Triage = 4, Health = 2, Rage = 5, FallsAt = 3, Gold = 5, Haggling = 10, Selling = 50, Lessons = 10, Fees = 5, BenchUsual = 50, Bench = 10;
    internal const int Grant = 250;
    internal const int Longer = 2, LooksAt = 3; // wins, raiders

    public static readonly ManagerTalent[] All =
    [
        new("manager_standards", "High Standards", Branch.Fight, 0, 2, n => $"All In raises damage by {25 + n * Burn}% instead of 25% for 10 seconds. Raiders still take 12% more damage."),
        new("manager_march", "Marching Beat", Branch.Fight, 0, 2, n => $"Raiders run {n * March}% faster. They spend less time crossing danger and getting back in range."),
        new("manager_bandages", "Clean Bandages", Branch.Fight, 1, 1, _ => $"Heal Up lasts {8 + Triage} seconds instead of 8. Covers a longer wave of damage for the same rage."),
        new("manager_breakfast", "A Proper Breakfast", Branch.Fight, 1, 1, _ => $"Everybody has {Health}% more health."),
        new("manager_voice", "Indoor Voice", Branch.Fight, 2, 2, n => $"Your calls and orders cost {n * Rage}% less rage."),
        new("manager_enough", "Good Enough", Branch.Fight, 3, 1, _ => $"A boss gives up at {FallsAt}% health."),
        new("manager_rescue", "Raise Dead", Branch.Fight, 3, 1, _ => "Bring back one extra fallen raider per fight."),

        new("manager_books", "Honest Books", Branch.Purse, 0, 2, n => $"Wins and quests pay {n * Gold}% more gold."),
        new("manager_haggling", "Haggling", Branch.Purse, 1, 1, _ => $"The merchant asks {Haggling}% less for everything."),
        new("manager_market", "Flea Market", Branch.Purse, 1, 1, _ => $"Old gear sells for {Selling}% more."),
        new("manager_lessons", "Group Rate", Branch.Purse, 2, 2, n => $"Drills cost {n * Lessons}% less, for raiders and co-leaders."),
        new("manager_usual", "Harvest", Branch.Purse, 3, 1, _ => $"Receive {Grant} gold immediately. This pays once."),
        new("manager_restock", "Second Wind", Branch.Purse, 3, 1, _ => "Keep your stew and potions after every wipe."),

        new("manager_name", "A Good Name", Branch.Roster, 0, 2, n => $"Recruits ask {n * Fees}% less to join."),
        new("manager_scouts", "Scouts", Branch.Roster, 1, 1, _ => $"One of the new faces on the board is the best of {LooksAt}."),
        new("manager_patience", "Waiting List", Branch.Roster, 1, 1, _ => $"Stars wait for you {Longer} wins longer."),
        new("manager_bench", "Eyes on the Field", Branch.Roster, 2, 2, n => $"The bench learns {BenchUsual + n * Bench}% of what the others learn, instead of {BenchUsual}%."),
        new("manager_course", "Crash Course", Branch.Roster, 3, 1, _ => "Whoever joins is at least as far as your average raider."),
        new("manager_pack", "The Pack", Branch.Roster, 3, 1, _ => "Benched raiders earn full fight XP. Keep reserves ready for the crossing."),
    ];

    public static ManagerTalent? Find(string id) => Array.Find(All, t => t.Id == id);
}

public sealed partial class Guild
{
    /// <summary>The player's own experience as a manager. Each fight is worth half the base experience of a raider.</summary>
    public int ManagerXp { get; set; }

    /// <summary>What they learned, one entry for each point, in the order in which it was spent.</summary>
    public List<string> Learned { get; set; } = [];

    /// <summary>Hundredths of a coin that are left over, or a few percent of little gold would be nothing.</summary>
    public int Cents { get; set; }

    /// <summary>For a guild that nobody plays: what it learns, in this order. Null: one of <see cref="Manager.Plans"/>.</summary>
    [JsonIgnore] public string[]? Plan { get; set; }

    [JsonIgnore] public int ManagerLevel => Prices.LevelAt(ManagerXp).Level;
    [JsonIgnore] public int ManagerPoints => ManagerLevel - 1 - Learned.Count;

    public int RankOf(string talent) => Learned.Count(id => id == talent);
    private bool Knows(string talent) => Learned.Contains(talent);
    public int PointsIn(Branch branch) => Learned.Count(id => ManagerTalents.Find(id)?.Branch == branch);

    /// <summary>The other one of the row was chosen, so this one is gone for good.</summary>
    public bool RuledOut(ManagerTalent t) => ManagerTalents.All.Any(o => o != t && o.Branch == t.Branch && o.Row == t.Row && Knows(o.Id));

    public bool CanLearn(ManagerTalent t) => ManagerPoints > 0 && RankOf(t.Id) < t.Ranks && PointsIn(t.Branch) >= ManagerTalents.Needs(t) && !RuledOut(t);

    /// <summary>Spends a point, for good.</summary>
    public bool LearnAsManager(string talent) => LearnAsManager(talent, false);

    private bool LearnAsManager(string talent, bool restoring)
    {
        if (ManagerTalents.Find(talent) is not ManagerTalent t || !CanLearn(t)) return false;
        Learned.Add(t.Id);
        if (!restoring && t.Id == "manager_usual") Gold += ManagerTalents.Grant;
        return true;
    }

    /// <summary>
    /// After loading. A guild from before there were talents gets the level of its five most experienced raiders, with every point still to spend. And
    /// if the tree has changed since the save, points in what is gone or no longer possible come back.
    /// </summary>
    private void RenewTheManager(bool isNew)
    {
        if (isNew) ManagerXp = (int)Members.Select(m => Math.Min(m.Xp, Prices.XpAt(Prices.MostLevels))).OrderDescending().Take(PartySize).DefaultIfEmpty(0).Average();
        List<string> before = Learned;
        Learned = [];
        foreach (string id in before) LearnAsManager(id, true);
    }

    /// <summary>Experience from the fight of the player's party or raid. Answers the new level, or 0.</summary>
    private int ManagerLearns(EncounterDef boss, bool won, float left)
    {
        int before = ManagerLevel;
        ManagerXp += (int)MathF.Round(0.5f * Prices.XpFor(before, Loot.LevelOf(boss), won, left));
        if (ManagerLevel == before) return 0;
        Tell(NewsKind.Good, $"You are now level {ManagerLevel} as a manager, and have a talent point to spend.");
        return ManagerLevel;
    }

    // ---- what the talents do ----------------------------------------------------------------------------

    private static float Less(int percent) => 1f - percent / 100f;
    private static float More(int percent) => 1f + percent / 100f;
    private static int Share(int price, int less) => less == 0 ? price : (int)MathF.Round(price * Less(less));

    [JsonIgnore] public Backing Backing => new(
        Health: Knows("manager_breakfast") ? More(ManagerTalents.Health) : 1f,
        Speed: More(ManagerTalents.March * RankOf("manager_march")),
        BurnBonus: ManagerTalents.Burn * RankOf("manager_standards"),
        HealSeconds: Knows("manager_bandages") ? ManagerTalents.Triage : 0);

    private float BossesFallAt => Knows("manager_enough") ? ManagerTalents.FallsAt / 100f : 0f;
    private Voice OwnVoice => new(Cool: Less(ManagerTalents.Rage * RankOf("manager_voice")));

    private int GoldPercent => ManagerTalents.Gold * RankOf("manager_books");

    /// <summary>This gold and what the talents add. The hundredths that are left over count next time.</summary>
    private int WithMore(int gold, ref int cents)
    {
        cents += gold * GoldPercent;
        gold += cents / 100;
        cents %= 100;
        return gold;
    }

    private int Earn(int gold)
    {
        int cents = Cents;
        gold = WithMore(gold, ref cents);
        Cents = cents;
        return gold;
    }

    /// <summary>What a quest pays this guild. It can be a coin more in the end, see <see cref="Cents"/>.</summary>
    public int RewardOf(Quest q) => q.Gold * (100 + GoldPercent) / 100;

    private int Haggled => Knows("manager_haggling") ? ManagerTalents.Haggling : 0;
    public int PriceOf(Item i) => Share(Prices.ForItem(i), Haggled);
    public int PriceOf(Offer o) => Share(o.Price, Haggled);
    public int SellsFor(Item i) => Knows("manager_market") ? (int)(Prices.ForSelling(i) * More(ManagerTalents.Selling)) : Prices.ForSelling(i);
    /// <summary>The next drill of somebody who has had so many.</summary>
    public int DrillPrice(int before) => Share(Prices.ForDrill(before), ManagerTalents.Lessons * RankOf("manager_lessons"));
    public int FeeOf(Member recruit) => Share(Prices.ForHiring(recruit), ManagerTalents.Fees * RankOf("manager_name"));

    private float BenchLearns => Knows("manager_pack") ? 1f : (ManagerTalents.BenchUsual + ManagerTalents.Bench * RankOf("manager_bench")) / 100f;
    private int StarsWait => StarsStay + (Knows("manager_patience") ? ManagerTalents.Longer : 0);

    /// <summary>A recruit catches up with the others on the first day.</summary>
    private void TakeTheCourse(Member recruit)
    {
        if (!Knows("manager_course")) return;
        recruit.Xp = Math.Max(recruit.Xp, Prices.XpAt((int)Members.Average(m => (double)LevelOf(m))));
        LearnTheGiven(recruit);
    }
}
