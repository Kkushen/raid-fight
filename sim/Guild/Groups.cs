using System.Text.Json.Serialization;

namespace RaidFight.Sim;

/// <summary>Where another party goes. Without a boss they choose for themselves.</summary>
public sealed class Squad
{
    public int Number { get; set; }
    public string Boss { get; set; } = "";
    public int Lost { get; set; }                 // in a row
}

/// <summary>
/// Several parties at once. The player leads the first. The others go out at the same time, led by a co-leader or by nobody, and nobody
/// watches them. They fight with the same rules and bring home the same things.
/// </summary>
public sealed partial class Guild
{
    public List<Squad> Squads { get; set; } = [];

    /// <summary>The line-up the player kept for a boss, by its id.</summary>
    public Dictionary<string, List<string>> Lineups { get; set; } = [];

    /// <summary>How many parties can go out, with the player's.</summary>
    [JsonIgnore] public int Groups => Hall.Groups;

    /// <summary>1 is the player's party.</summary>
    public IEnumerable<Member> GroupOf(int number) => number == 1 ? Party : Members.Where(m => m.Group == number);
    public CoLead? LeaderOf(int number) => Staff.Find(l => l.Group == number);
    private bool Exists(int number) => number >= 1 && number <= Groups;

    private Squad SquadOf(int number)
    {
        if (Squads.Find(s => s.Number == number) is Squad there) return there;
        var s = new Squad { Number = number };
        Squads.Add(s);
        return s;
    }

    /// <summary>Puts somebody into a party, or with 0 into none. Whoever changes parties leaves the old one. False if it is full.</summary>
    public bool Assign(Member m, int number)
    {
        if (number != 0 && !Exists(number)) return false;
        if (number != 0 && !GroupOf(number).Contains(m) && GroupOf(number).Count() >= PartySize) return false;
        (m.InParty, m.Group) = (number == 1, number > 1 ? number : 0);
        return true;
    }

    /// <summary>Picks the best five for a party. The first takes them from everybody, the others from those who are in none. Changes nothing if there is no tank or healer.</summary>
    public bool Fill(int number)
    {
        if (!Exists(number)) return false;
        Member[] free = [.. Members.Where(m => number == 1 || (!m.InParty && (m.Group == 0 || m.Group == number))).OrderByDescending(Value)];
        Member? tank = Array.Find(free, m => m.Role == Role.Tank), healer = Array.Find(free, m => m.Role == Role.Healer);
        if (tank is null || healer is null) return false;
        Member[] five = [tank, healer, .. free.Where(m => m.Role is Role.Melee or Role.Ranged).Take(PartySize - 2)];
        foreach (Member m in GroupOf(number).ToArray()) Assign(m, 0);
        foreach (Member m in five) Assign(m, number);
        return true;
    }

    /// <summary>All parties, the player's first, and the raid.</summary>
    public void FillAll()
    {
        foreach (Member m in Members) m.Group = 0;
        for (int n = 1; n <= Groups; n++) Fill(n);
        FillRaid();
    }

    /// <summary>How much somebody brings to a fight: gear and level, and how well they play.</summary>
    internal static float Value(Member m) => m.Power * (0.75f + 0.35f * Rating(m.Def));

    /// <summary>Tells another party where to go. Null: they choose. Only bosses made for five.</summary>
    public bool Send(int number, EncounterDef? boss)
    {
        if (number < 2 || !Exists(number) || (boss is not null && (IsRaid(boss) || boss.Difficulty != Difficulty.Normal))) return false;
        Squad s = SquadOf(number);
        (s.Boss, s.Lost) = (boss?.Id ?? "", 0);
        return true;
    }

    /// <summary>
    /// Where another party goes. By themselves they repeat what the guild has beaten before, at the stage of their level, and easier ones
    /// after losing twice. New bosses are for the player.
    /// </summary>
    public EncounterDef Goal(int number)
    {
        Squad s = SquadOf(number);
        if (s.Boss != "") return Encounters.Get(s.Boss);
        EncounterDef[] known = [.. FiveBosses.All.Where(e => Kills.ContainsKey(KeyOf(e)))];
        if (known.Length == 0) return FiveBosses.All[0];
        double level = GroupOf(number).Select(m => (double)LevelOf(m)).DefaultIfEmpty(1).Average();
        int stage = Math.Max(1, (int)Math.Round(level) - s.Lost / 2);
        EncounterDef[] fit = [.. known.Where(e => Stages.Of(e) <= stage)];
        if (fit.Length == 0) return known[0];
        return fit.Where(e => Stages.Of(e) == fit.Max(Stages.Of)).MinBy(e => Kills[KeyOf(e)])!;
    }

    /// <summary>Why a party stays at home, or empty.</summary>
    public string GroupWarning(int number)
    {
        if (number == 1) return Warning;
        Member[] five = [.. GroupOf(number)];
        return five.Length < PartySize ? $"{PartySize - five.Length} more, or they stay at home." : five.All(m => m.Role != Role.Tank) ? "Nobody can hold the boss." : five.All(m => m.Role != Role.Healer) ? "Nobody can heal." : "";
    }

    /// <summary>The fights of the other parties, all at once. Whoever was in the player's fight cannot be in another.</summary>
    private List<(int Group, Fight Fight)> ElsewhereToday(Fight ours)
    {
        List<(int Group, Fight Fight)> fights = [];
        for (int n = 2; n <= Groups; n++)
        {
            Member[] five = [.. GroupOf(n)];
            if (five.Length < PartySize || five.Any(m => ours.Find(m.Id) is Raider)) continue;
            fights.Add((n, new Fight(Dice().Next(), Goal(n), five.Select(m => m.ForTheFight())) { CoLeader = LeaderOf(n)?.Leads }));
        }
        Parallel.ForEach(fights, f => { while (!f.Fight.Over && f.Fight.Time < 500f) f.Fight.Step(); });
        return fights;
    }

    // ---- kept line-ups ----------------------------------------------------------------------------------

    /// <summary>Remembers who fights this boss now.</summary>
    public bool Keep(EncounterDef boss)
    {
        List<string> who = [.. Lineup(boss).Select(m => m.Id)];
        if (who.Count == 0) return false;
        Lineups[boss.Id] = who;
        return true;
    }

    /// <summary>Brings back whoever was kept for this boss and is still here.</summary>
    public bool Recall(EncounterDef boss)
    {
        if (!Lineups.TryGetValue(boss.Id, out List<string>? ids)) return false;
        Member[] who = [.. ids.Select(Find).OfType<Member>()];
        if (who.Length == 0) return false;
        foreach (Member m in Lineup(boss).ToArray()) if (IsRaid(boss)) m.InRaid = false; else Assign(m, 0);
        foreach (Member m in who) if (IsRaid(boss)) PickForRaid(m, true); else Assign(m, 1);
        return true;
    }
}
