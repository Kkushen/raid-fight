using System.Text.Json.Serialization;

namespace RaidFight.Sim;

/// <summary>Something the merchant always sells. Supplies last for the next fight, the ale works at once.</summary>
public sealed record Offer(string Id, string Name, string Text, int Price);

/// <summary>
/// The small guild between two fights: who comes along, what they learned, where the gold goes. No weeks and no waiting:
/// every fight brings experience, and gold for a win or a finished quest.
/// </summary>
public sealed partial class Guild
{
    public const int PartySize = 5, MostRaiders = 10;
    private const int Newest = 2, OnTheShelf = 3, Looking = 3;

    /// <summary>Which rules the save was written by. 0 is from before levels and gold.</summary>
    public int Version { get; set; }
    public List<Item> Shelf { get; set; } = [];       // what the merchant sells, new after every win
    public List<string> Supplies { get; set; } = [];  // offers bought for the next fight

    [JsonIgnore] public IEnumerable<Member> Party => Members.Where(m => m.InParty);

    private void OpenTown()
    {
        if (Kills.Count > 0) FillTheBoard();
        else Quests = [new Quest("first1", QuestKind.Reach, 50, 15) { Boss = FiveBosses.All[0].Id, About = Short(FiveBosses.All[0]) }, new Quest("first2", QuestKind.Kicks, 3, 15), new Quest("first3", QuestKind.Wins, 1, 20)];
        Restock();
        LookForRecruits();
        LookForLeaders();
    }

    /// <summary>After loading: whatever the save does not know yet.</summary>
    private void Renew()
    {
        if (Version < 2)
        {
            foreach (Member m in Members) m.Xp = m.Kills * Prices.XpForWinning(1); // their old wins count
            Gold += Prices.Start;
        }
        foreach (Member m in Members) m.Gear = [.. m.Gear.Select(i => Loot.Renewed(i, m.Wears))];
        Unclaimed = [.. Unclaimed.Select(i => Loot.Renewed(i, null))];
        MeetTheFive();
        if (Version < 2) OpenTown();
        Version = Newest;
        Quests.RemoveAll(q => q.Boss != "" && FiveBosses.IndexOf(q.Boss) < 0);
        Quests = [.. Quests.Select(q => q.Boss == "" || q.Who != "" ? q : q with { About = Short(Encounters.Get(q.Boss)) + (q.About.IndexOf(" (") is int at and >= 0 ? q.About[at..] : "") })]; // bosses change their names
        FillTheBoard();
        HandOutOutfits();
        HandOutTraits();
        static CoLead Voiced(CoLead l) => l.Skill.Cool > 0f ? l : l with { Skill = l.Skill with { Cool = 1f } }; // saves from before that was a thing
        CoLeader = CoLeader is null ? null : Voiced(CoLeader);
        LeadersForHire = [.. LeadersForHire.Select(Voiced)];
        if (LeadersForHire.Count == 0) LookForLeaders();
    }

    // ---- who fights -----------------------------------------------------------------------------------

    /// <summary>Puts somebody into the party of five or on the bench. False if the party is full.</summary>
    public bool Pick(Member m, bool comes)
    {
        if (comes && !m.InParty && Party.Count() >= PartySize) return false;
        m.InParty = comes;
        return true;
    }

    /// <summary>What the player should know before leaving, or empty.</summary>
    [JsonIgnore] public string Warning
    {
        get
        {
            Member[] party = [.. Party];
            return party.Length == 0 ? "Nobody comes along." : party.All(m => m.Role != Role.Tank) ? "Nobody can hold the boss." : party.All(m => m.Role != Role.Healer) ? "Nobody can heal."
                : party.Length < PartySize ? $"There is room for {PartySize - party.Length} more." : "";
        }
    }

    /// <summary>The party walks in, with everything that was bought for it.</summary>
    public Fight Begin(EncounterDef boss, int seed, bool waits = false)
    {
        bool stew = Supplies.Contains("stew"), potions = Supplies.Contains("potions");
        var fight = new Fight(seed, boss, Party.Select(m => m.ForTheFight()).Select(d => d with { Power = d.Power + (stew ? StewGives : 0f), Potions = potions ? 1 : 0 }), waits) { Teaches = !Kills.ContainsKey(KeyOf(boss)), CoLeader = CoLeaderComes ? CoLeader?.Leads : null };
        if (Supplies.Contains("salts")) fight.BringSalts();
        return fight;
    }

    private void LookForRecruits()
    {
        Random rng = Dice();
        HashSet<string> taken = [.. Members.Select(m => m.Name), CoLeader?.Name ?? "", .. BossNames];
        int level = Math.Max(1, (int)Members.Average(m => LevelOf(m)) - 1);
        Applicants = [.. Enumerable.Range(0, Looking).Select(i =>
        {
            Role role = i == 0 ? Role.Tank + rng.Next(2) : rng.Next(3) switch { 0 => Role.Melee, 1 => Role.Ranged, _ => (Role)rng.Next(4) };
            Member m = Hire(SomebodyElse(rng, role, taken) with { Talents = [] });
            m.Xp = Prices.XpAt(level);
            m.InParty = false;
            return m;
        })];
        HandOutOutfits();
        HandOutTraits();
    }

    private static IEnumerable<string> BossNames => FiveBosses.All.Concat(Encounters.All).Select(e => e.Name.Split(',')[0]).Concat(["Dorn", "Krag"]);

    /// <summary>A stranger who plays differently from everybody of their class in the guild. Some are simply better than others, and cost more.</summary>
    private RaiderDef SomebodyElse(Random rng, Role role, HashSet<string> taken)
    {
        RaiderDef? best = null;
        float most = -1f;
        for (int tries = 0; tries < 8 && most < Distinct; tries++)
        {
            RaiderDef one = Roster.Stranger(rng, role, (rng.NextSingle() - 0.5f) * 0.4f, [.. taken]);
            float apart = Members.Where(m => m.Def.Class == one.Class).Select(m => Apart(m.Def, one)).DefaultIfEmpty(1f).Min();
            if (apart > most) (best, most) = (one, apart);
        }
        taken.Add(best!.Name);
        return best;
    }

    private const float Distinct = 0.4f;

    /// <summary>How differently two people play, by the habit in which they differ most. The same temper counts as the same person.</summary>
    public static float Apart(RaiderDef a, RaiderDef b)
    {
        (Personality p, Personality q) = (a.Personality, b.Personality);
        float apart = MathF.Max(MathF.Max(MathF.Abs(p.Awareness - q.Awareness), MathF.Abs(p.Discipline - q.Discipline)), MathF.Max(MathF.Abs(p.Greed - q.Greed), MathF.Abs(p.Composure - q.Composure)));
        return a.Temper == b.Temper ? apart * 0.5f : apart;
    }

    /// <summary>Everybody has one trait, and no two of a class share theirs while there are others left.</summary>
    private void HandOutTraits()
    {
        Member[] all = [.. Members, .. Applicants];
        Random? rng = null;
        foreach (Member m in all.Where(m => m.Born is null))
        {
            if (Trait.Of(m.Id) is string own) { m.Trait = own; continue; }
            Trait[] fit = [.. Trait.All.Where(t => t.Suits(m.Def))], free = [.. fit.Where(t => all.All(o => o.Trait != t.Id || o.Def.Class != m.Def.Class))];
            Trait[] from = free.Length > 0 ? free : fit;
            m.Trait = from[(rng ??= Dice()).Next(from.Length)].Id;
        }
    }

    /// <summary>Everybody gets a look of their own once and keeps it: the first one nobody else of their class wears.</summary>
    private void HandOutOutfits()
    {
        Member[] all = [.. Members, .. Applicants];
        foreach (Member m in all)
            while (m.Outfit < 0 || all.Any(o => o != m && o.Def.Class == m.Def.Class && o.Outfit == m.Outfit)) m.Outfit++;
    }

    public bool HireOne(Member applicant)
    {
        int fee = Prices.ForHiring(applicant);
        if (Gold < fee || Members.Count >= MostRaiders || !Applicants.Remove(applicant)) return false;
        Gold -= fee;
        applicant.InParty = Party.Count() < PartySize;
        Members.Add(applicant);
        Meet(applicant);
        Tell(NewsKind.Good, $"{applicant.Name} joins as {Classes.Get(applicant.Def.Class).Name}.");
        return true;
    }

    /// <summary>Lets somebody go for good. Their gear stays. Never below five.</summary>
    public bool LetGo(Member m)
    {
        if (Members.Count <= PartySize || !Members.Contains(m)) return false;
        Dismiss(m);
        if (Party.Count() < PartySize && Members.Find(o => !o.InParty) is Member next) next.InParty = true;
        FillTheBoard();
        return true;
    }

    // ---- learning -------------------------------------------------------------------------------------

    public static int LevelOf(Member m) => Prices.LevelAt(m.Xp).Level;

    /// <summary>One for every level gained, less what was spent.</summary>
    public static int PointsOf(Member m) => LevelOf(m) - 1 - m.Ranks.Values.Sum();

    private int OpenRows(Member m) => Weekly ? 3 : Prices.RowsOpenAt.Count(at => LevelOf(m) >= at);

    /// <summary>Things to decide for this raider: free skill points, and open rows without a talent.</summary>
    public int Undecided(Member m)
    {
        TalentDef[][] tree = Classes.Get(m.Def.Class).Tree;
        int trainable = Kit(m).Where(Skills.CanTrain).Sum(s => Skills.MostRanks - m.Ranks.GetValueOrDefault(s.Id));
        return Math.Min(PointsOf(m), trainable) + tree.Take(OpenRows(m)).Count(row => !row.Any(t => m.Def.Talents.Contains(t.Id)));
    }

    /// <summary>The spells they have with their talents, untrained.</summary>
    public static SpellDef[] Kit(Member m) => Talents.Apply(Classes.Get(m.Def.Class), m.Def.Talents).Kit;

    public bool Train(Member m, string spell)
    {
        if (PointsOf(m) <= 0 || Array.Find(Kit(m), s => s.Id == spell) is not SpellDef s || !Skills.CanTrain(s) || m.Ranks.GetValueOrDefault(spell) >= Skills.MostRanks) return false;
        m.Ranks[spell] = m.Ranks.GetValueOrDefault(spell) + 1;
        return true;
    }

    /// <summary>Gives all skill points back. Free: trying things out is the fun of it.</summary>
    public static void Unlearn(Member m) => m.Ranks.Clear();

    /// <summary>Points in spells that they no longer have come back.</summary>
    private static void DropForgottenRanks(Member m)
    {
        if (m.Ranks.Count == 0) return;
        SpellDef[] kit = Kit(m);
        foreach (string gone in m.Ranks.Keys.Where(id => kit.All(s => s.Id != id || !Skills.CanTrain(s))).ToArray()) m.Ranks.Remove(gone);
        while (PointsOf(m) < 0) // the numbers of a level changed since the save
        {
            string last = m.Ranks.Keys.Last();
            if (--m.Ranks[last] == 0) m.Ranks.Remove(last);
        }
    }

    /// <summary>Pays for a drill that makes somebody play better: awareness, composure or discipline.</summary>
    public bool Drill(Member m, string habit)
    {
        int price = Prices.ForDrill(m.Drills);
        if (!CanDrill(m, habit) || Gold < price) return false;
        Personality p = m.Def.Personality;
        static float Up(float v) => MathF.Min(Prices.DrillsUpTo, v + Prices.DrillGives);
        m.Def = m.Def with { Personality = habit switch { "awareness" => p with { Awareness = Up(p.Awareness) }, "composure" => p with { Composure = Up(p.Composure) }, _ => p with { Discipline = Up(p.Discipline) } } };
        m.Drills++;
        Gold -= price;
        return true;
    }

    public static bool CanDrill(Member m, string habit)
    {
        Personality p = m.Def.Personality;
        float now = habit switch { "awareness" => p.Awareness, "composure" => p.Composure, "discipline" => p.Discipline, _ => 1f };
        return m.Drills < Prices.MostDrills && now < Prices.DrillsUpTo - 0.001f;
    }

    // ---- the merchant ---------------------------------------------------------------------------------

    private const float StewGives = 0.02f;

    public static readonly Offer[] Offers =
    [
        new("stew", "Hearty Stew", "Everybody has 2 more of their main stat in the next fight.", Prices.Stew),
        new("potions", "Healing Potions", "One for everybody in the next fight. They drink it below 35% health, and it heals 30% of their health.", Prices.Potions),
        new("salts", "Smelling Salts", "You can bring back one more fallen raider in the next fight.", Prices.Salts),
        new("ale", "A Round of Ale", "Lifts everybody's mood at once. One round between two fights.", Prices.Ale),
    ];

    /// <summary>Buys one of the <see cref="Offers"/>, or an item from the shelf, which then lies in the chest.</summary>
    public bool Buy(string id)
    {
        if (Array.Find(Offers, o => o.Id == id) is Offer offer)
        {
            if (Gold < offer.Price || Supplies.Contains(id)) return false;
            Gold -= offer.Price;
            Supplies.Add(id);
            if (id == "ale") foreach (Member m in Members) Cheer(m, 0.12f);
            return true;
        }
        if (Shelf.Find(i => i.Id == id) is not Item item || Gold < Prices.ForItem(item)) return false;
        Gold -= Prices.ForItem(item);
        Shelf.Remove(item);
        Unclaimed.Add(item);
        return true;
    }

    /// <summary>Sells something from the chest. Answers the gold, or 0.</summary>
    public int Sell(Item item)
    {
        if (!Unclaimed.Remove(item)) return 0;
        Gold += Prices.ForSelling(item);
        return Prices.ForSelling(item);
    }

    private int SellTheUseless() => Unclaimed.Where(i => Wanting(i).Count == 0).ToArray().Sum(Sell);

    /// <summary>Things somebody could use, as good as what the strongest boss beaten so far carries.</summary>
    private void Restock()
    {
        EncounterDef from = Met().FindLast(e => Kills.ContainsKey(KeyOf(e))) ?? FiveBosses.All[0];
        Shelf = [];
        for (int tries = 0; Shelf.Count < OnTheShelf && tries < 20; tries++)
            foreach (Item i in Loot.Drop(from, [.. Members.Select(m => m.Wears)], Dice(), i => Wanting(i).Count > 0))
                if (Shelf.Count < OnTheShelf && Shelf.All(o => o.Name != i.Name)) Shelf.Add(i);
    }

    // ---- after a fight --------------------------------------------------------------------------------

    private PullReport Settle(Fight fight, PullReport report)
    {
        string key = KeyOf(report.Boss);
        int loot = Loot.LevelOf(report.Boss), gold = 0, shared = 0;
        int xp = report.Won ? Prices.XpForWinning(loot) : Prices.XpForLosing(report.BossHealthLeft);
        Supplies.Clear();

        var levelUps = new List<Member>();
        foreach (Member m in Members)
        {
            int before = LevelOf(m);
            m.Xp += (int)MathF.Round((fight.Find(m.Id) is Raider ? xp : xp / 2) * (m.Born?.Learns ?? 1f));
            if (LevelOf(m) > before) levelUps.Add(m);
        }
        CoLead? led = fight.CoLeader is null ? null : CoLeader;
        if (led is not null)
        {
            int before = led.Level;
            led.Xp += xp;
            if (led.Level > before) Tell(NewsKind.Good, $"{led.Name} is now level {led.Level} as a leader.");
        }
        if (report.Won)
        {
            gold = (int)(Prices.ForWinning(loot) * (report.FirstKill ? Prices.FirstKill : 1f));
            if (led is not null) gold -= shared = gold * led.Share / 100;
            Gold += gold;
            Fastest[key] = MathF.Min(Fastest.GetValueOrDefault(key, float.MaxValue), fight.Time - fight.PulledAt);
            if (report.FirstKill) Tell(NewsKind.Good, $"{Label(report.Boss)} is beaten for the first time!");
        }
        List<Quest> quests = CheckQuests(fight);
        if (report.Won) { Restock(); LookForRecruits(); LookForLeaders(); }
        return report with { Gold = gold, Shared = shared, Xp = xp, LevelUps = levelUps, Quests = quests };
    }
}
