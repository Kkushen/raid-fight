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
    public const int PartySize = 5;
    private const int Newest = 4, OnTheShelf = 3;

    /// <summary>Which rules the save was written by. 0 is from before levels and gold.</summary>
    public int Version { get; set; }
    public List<Item> Shelf { get; set; } = [];       // what the merchant sells, new after every win
    public List<string> Supplies { get; set; } = [];  // offers bought for the next fight

    [JsonIgnore] public IEnumerable<Member> Party => Members.Where(m => m.InParty);

    private void OpenTown()
    {
        if (Kills.Count > 0) FillTheBoard();
        else Quests = [new Quest("first1", QuestKind.Reach, 50, 15) { Boss = Encounters.Five[0].Id, About = Short(Encounters.Five[0]) }, new Quest("first2", QuestKind.Kicks, 3, 15), new Quest("first3", QuestKind.Wins, 1, 20)];
        Restock();
        LookForRecruits();
        LookForLeaders();
    }

    /// <summary>After loading: whatever the save does not know yet.</summary>
    private void Renew()
    {
        if (Version < 2)
        {
            foreach (Member m in Members) m.Xp = m.Kills * Prices.XpForWinning; // their old wins count
            Gold += Prices.Start;
        }
        foreach (Member m in Members) m.Gear = [.. m.Gear.Select(i => Loot.Renewed(i, Classes.Find(m.Def.Class)?.Wears))]; // an old save can name a class that is gone
        Unclaimed = [.. Unclaimed.Select(i => Loot.Renewed(i, null))];
        Shelf = [.. Shelf.Where(ForSale).Select(i => Loot.Renewed(i, null))];
        MeetTheFive();
        if (Version < 2) OpenTown();
        RenewTheManager(Version < 4);
        Version = Newest;
        Quests.RemoveAll(q => q.Boss != "" && !Array.Exists(Ladder, e => e.Id == q.Boss));
        Quests = [.. Quests.Select(q => q.Boss == "" || q.Who != "" ? q : q with { About = Short(Encounters.Get(q.Boss)) + (q.About.IndexOf(" (") is int at and >= 0 ? q.About[at..] : "") })]; // bosses change their names
        FillTheBoard();
        HandOutOutfits();
        HandOutTraits();
        if (OnlyLeader is CoLead only)
        {
            only.Group = OnlyLeaderComes == false ? 0 : 1;
            Staff.Add(only);
        }
        (OnlyLeader, OnlyLeaderComes) = (null, null);
        static CoLead Voiced(CoLead l) => l.Skill.Cool > 0f ? l : l with { Skill = l.Skill with { Cool = 1f } }; // saves from before that was a thing
        Staff = [.. Staff.Select(Voiced)];
        LeadersForHire = [.. LeadersForHire.Select(Voiced)];
        if (LeadersForHire.Count == 0 && !Staff.Any(l => l.Guest)) LookForLeaders();
    }

    // ---- who fights -----------------------------------------------------------------------------------

    /// <summary>Puts somebody into the party of five or on the bench. Its role must still have a place.</summary>
    public bool Pick(Member m, bool comes)
    {
        if (!comes) { m.InParty = false; return true; }
        if (m.InParty) return true;
        if (!HasPartySlot(m.Role)) return false;
        m.InParty = comes;
        m.Group = 0;
        return true;
    }

    private bool HasPartySlot(Role role)
    {
        int limit = role is Role.Tank or Role.Healer ? 1 : 3;
        return Party.Count() < PartySize && Party.Count(o => o.Role == role || ((role is Role.Melee or Role.Ranged) && (o.Role is Role.Melee or Role.Ranged))) < limit;
    }

    /// <summary>What the player should know before leaving, or empty.</summary>
    [JsonIgnore] public string Warning
    {
        get
        {
            Member[] party = [.. Party];
            int tanks = party.Count(m => m.Role == Role.Tank), healers = party.Count(m => m.Role == Role.Healer), damage = party.Count(m => m.Role is Role.Melee or Role.Ranged);
            return party.Length == 0 ? "Nobody comes along." : tanks == 0 ? "Nobody can hold the boss." : tanks != 1 ? "Take one tank." : healers == 0 ? "Nobody can heal." : healers != 1 ? "Take one healer." : damage != 3 ? "Take three damage raiders." : party.Length < PartySize ? $"There is room for {PartySize - party.Length} more." : "";
        }
    }

    /// <summary>The party or the raid walks in, with everything that was bought for it.</summary>
    public Fight Begin(EncounterDef boss, int seed, bool waits = false)
    {
        if (Locked(boss) is { Length: > 0 } locked) throw new InvalidOperationException(locked);
        Settled();
        // Keep the teaching pull short enough for the three lessons. Replays use full health.
        if (boss.Id == Brannoch.Boss.Id && boss.Difficulty == Difficulty.Normal && !Kills.ContainsKey(KeyOf(boss)))
            boss = boss with { Tuning = [.. boss.Tuning.Select(t => t with { Health = t.Health * 0.56f, Mechanics = t.Mechanics * 0.78f, Tank = t.Tank * 0.8f })] };
        bool stew = Supplies.Contains("stew"), potions = Supplies.Contains("potions");
        var fight = new Fight(seed, boss, Lineup(boss).Select(m => m.ForTheFight()).Select(d => d with { Backing = Backing, Power = d.Power + (stew ? StewGives : 0f), Potions = potions ? 1 : 0 }), waits) { Teaches = !Kills.ContainsKey(KeyOf(boss)), CoLeader = CoLeader?.Leads, Voice = OwnVoice, BossFallsAt = BossesFallAt };
        if (Supplies.Contains("salts")) fight.BringSalts(); // honour a purchase in a saved guild
        if (Knows("manager_rescue")) fight.BringSalts();
        return fight;
    }

    private static IEnumerable<string> BossNames => Encounters.All.Select(e => e.Name.Split(',')[0]).Concat(["Dorn", "Krag"]);

    private const float Distinct = 0.4f;

    /// <summary>How differently two people play, by the habit in which they differ most. The same temper counts as the same person.</summary>
    public static float Apart(RaiderDef a, RaiderDef b)
    {
        (Personality p, Personality q) = (a.Personality, b.Personality);
        float apart = MathF.Max(MathF.Max(MathF.Abs(p.Awareness - q.Awareness), MathF.Abs(p.Discipline - q.Discipline)), MathF.Max(MathF.Abs(p.Greed - q.Greed), MathF.Abs(p.Composure - q.Composure)));
        apart = MathF.Max(apart, MathF.Max(MathF.Abs(p.Rotation - q.Rotation), MathF.Abs(p.Footwork - q.Footwork)));
        return a.Temper == b.Temper ? apart * 0.5f : apart;
    }

    /// <summary>Everybody has one trait, and those of a class share theirs only when there are no others left.</summary>
    private void HandOutTraits()
    {
        Member[] all = [.. World.Everybody()];
        Random? rng = null;
        foreach (Member m in all.Where(m => m.Born is null))
        {
            if (Trait.Of(m.Id) is string own) { m.Trait = own; continue; }
            Trait[] fit = [.. Trait.All.Where(t => t.Suits(m.Def))];
            int Have(Trait t) => all.Count(o => o.Trait == t.Id && o.Def.Class == m.Def.Class);
            int fewest = fit.Min(Have);
            Trait[] from = [.. fit.Where(t => Have(t) == fewest)];
            m.Trait = from[(rng ??= Dice()).Next(from.Length)].Id;
        }
    }

    /// <summary>Everybody gets a look of their own once and keeps it: the first one nobody else of their class wears.</summary>
    private void HandOutOutfits()
    {
        Member[] all = [.. Members, .. Applicants];
        for (int i = 0; i < all.Length; i++) // whoever was here first keeps theirs
            while (all[i].Outfit < 0 || all.Take(i).Any(o => o.Def.Class == all[i].Def.Class && o.Outfit == all[i].Outfit)) all[i].Outfit++;
    }

    public bool HireOne(Member applicant)
    {
        int fee = FeeOf(applicant);
        if (Gold < fee || Members.Count >= MostRaiders || !Applicants.Remove(applicant)) return false;
        Gold -= fee;
        (applicant.InParty, applicant.InRaid) = (Party.Count() < PartySize && HasPartySlot(applicant.Role), Raid.Count() < RaidSize);
        TakeTheCourse(applicant);
        Members.Add(applicant);
        Meet(applicant);
        Tell(NewsKind.Good, $"{applicant.Name} joins as {Classes.Get(applicant.Def.Class).Name}.");
        return true;
    }

    /// <summary>Lets somebody go for good. They take their gear along. Never below five, and never the player's own.</summary>
    public bool LetGo(Member m)
    {
        if (m.IsOwn || Members.Count <= PartySize || !Members.Contains(m)) return false;
        Settled();
        Dismiss(m);
        m.Def = m.Def with { Bonds = [] };
        (m.InParty, m.Group, m.InRaid) = (false, 0, false);
        World.Pool.Add(m);
        if (Party.Count() < PartySize && (Members.Find(o => !o.InParty && o.Group == 0 && HasPartySlot(o.Role)) ?? Members.Find(o => !o.InParty && HasPartySlot(o.Role))) is Member next) Assign(next, 1);
        if (Raid.Count() < RaidSize && Members.Find(o => !o.InRaid) is Member other) other.InRaid = true;
        FillTheBoard();
        return true;
    }

    // ---- learning -------------------------------------------------------------------------------------

    public static int LevelOf(Member m) => Prices.LevelAt(m.Xp).Level;

    /// <summary>One for every level gained, less what was spent.</summary>
    public static int PointsOf(Member m) => LevelOf(m) - 1 - m.Ranks.Values.Sum();

    private int OpenRows(Member m) => OpenRows(m, Classes.Get(m.Def.Class));
    private int OpenRows(Member m, ClassDef cls) => Prices.RowsOpenAt(cls.Tree.Length).Count(at => LevelOf(m) >= at);

    /// <summary>Open rows with a single talent leave nothing to choose, so it is simply theirs.</summary>
    private void LearnTheGiven(Member m)
    {
        string[] given = [.. Classes.Get(m.Def.Class).Tree.Take(OpenRows(m)).Where(row => row.Length == 1 && !m.Def.Talents.Contains(row[0].Id)).Select(row => row[0].Id)];
        if (given.Length > 0) m.Def = m.Def with { Talents = [.. m.Def.Talents, .. given] };
    }

    /// <summary>Things to decide for this raider: free skill points, and open rows without a talent.</summary>
    public int Undecided(Member m)
    {
        TalentDef[][] tree = Classes.Get(m.Def.Class).Tree;
        int trainable = Kit(m).Where(Skills.CanTrain).Sum(s => Skills.MostRanks - m.Ranks.GetValueOrDefault(s.Id));
        return Math.Min(PointsOf(m), trainable) + tree.Take(OpenRows(m)).Count(row => row.Length > 1 && !row.Any(t => m.Def.Talents.Contains(t.Id)));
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

    /// <summary>Pays for a drill that makes somebody play better: rotation, footwork, awareness, composure or discipline.</summary>
    public bool Drill(Member m, string habit)
    {
        int price = DrillPrice(m.Drills);
        if (!CanDrill(m, habit) || Gold < price) return false;
        Personality p = m.Def.Personality;
        static float Up(float v) => MathF.Min(Prices.DrillsUpTo, v + Prices.DrillGives);
        m.Def = m.Def with { Personality = habit switch { "awareness" => p with { Awareness = Up(p.Awareness) }, "composure" => p with { Composure = Up(p.Composure) },
            "rotation" => p with { Rotation = Up(p.Rotation) }, "footwork" => p with { Footwork = Up(p.Footwork) }, _ => p with { Discipline = Up(p.Discipline) } } };
        m.Drills++;
        Gold -= price;
        return true;
    }

    public static bool CanDrill(Member m, string habit)
    {
        Personality p = m.Def.Personality;
        float now = habit switch { "awareness" => p.Awareness, "composure" => p.Composure, "discipline" => p.Discipline, "rotation" => p.Rotation, "footwork" => p.Footwork, _ => 1f };
        return m.Drills < Prices.MostDrills && now < Prices.DrillsUpTo - 0.001f;
    }

    // ---- the merchant ---------------------------------------------------------------------------------

    private const float StewGives = 0.01f;

    public static readonly Offer[] Offers =
    [
        new("stew", "Hearty Stew", "Everybody gains 1 main stat for the next fight.", Prices.Stew),
        new("potions", "Healing Potions", "One for everybody in the next fight. They drink it below 35% health, and it heals 30% of their health.", Prices.Potions),
        new("ale", "A Round of Ale", "Lifts everybody's mood at once. One round between two fights. Command's books call it liquid morale.", Prices.Ale),
    ];

    /// <summary>Buys one of the <see cref="Offers"/>, or an item from the shelf, which then waits to be handed out. See also <see cref="BuyFor"/>.</summary>
    public bool Buy(string id)
    {
        Settled(); // an undo must not bring back gold that is spent
        if (Array.Find(Offers, o => o.Id == id) is Offer offer)
        {
            if (Gold < PriceOf(offer) || Supplies.Contains(id)) return false;
            Gold -= PriceOf(offer);
            Supplies.Add(id);
            if (id == "ale") foreach (Member m in Members) Cheer(m, 0.12f);
            return true;
        }
        if (Shelf.Find(i => i.Id == id) is not Item item || Gold < PriceOf(item)) return false;
        Gold -= PriceOf(item);
        Shelf.Remove(item);
        Unclaimed.Add(item);
        return true;
    }

    /// <summary>Buys an item from the shelf straight for somebody. It is theirs for good.</summary>
    public bool BuyFor(string id, Member to)
    {
        if (Shelf.Find(i => i.Id == id) is not Item item || !item.Suits(to.Wears) || !Buy(id)) return false;
        Award(item, to);
        Settled();
        return true;
    }

    /// <summary>Everything in the chest to whoever gains most by it, those who fight for the player first. Answers how many things found somebody.</summary>
    public int GiveAll()
    {
        int given = 0;
        for (; Unclaimed.Find(Wanted) is Item i; given++) Award(i, Wanting(i).OrderByDescending(m => m.InParty || m.InRaid).First());
        return given;
    }

    /// <summary>Sells something from the chest. Answers the gold, or 0.</summary>
    public int Sell(Item item)
    {
        if (!Unclaimed.Remove(item)) return 0;
        Settled();
        Gold += SellsFor(item);
        return SellsFor(item);
    }

    private int SellTheUseless() => Unclaimed.Where(i => !WorthKeeping(i)).ToArray().Sum(Sell);

    /// <summary>What is epic has to be won.</summary>
    private static bool ForSale(Item i) => i.Quality < Quality.Epic && i.Slot != Slot.Trinket;

    /// <summary>Things somebody could use, as good as what the strongest boss beaten so far carries.</summary>
    private void Restock()
    {
        EncounterDef from = Met().FindLast(e => Kills.ContainsKey(KeyOf(e))) ?? Encounters.Five[0];
        Shelf = [];
        for (int tries = 0; Shelf.Count < OnTheShelf && tries < 20; tries++)
            foreach (Item i in Loot.Drop(from, [.. Members.Select(m => m.Wears)], Dice(), i => ForSale(i) && Wanted(i), shop: true))
                if (Shelf.Count < OnTheShelf && Shelf.All(o => o.Name != i.Name)) Shelf.Add(i);
    }

    // ---- after a fight --------------------------------------------------------------------------------

    /// <summary>The highest stage of a boss they have beaten, or 1. What is far below it no longer pays.</summary>
    [JsonIgnore] public int Reached => Ladder.Where(e => Kills.ContainsKey(KeyOf(e))).Select(Loot.LevelOf).DefaultIfEmpty(1).Max();

    /// <summary>The share of the gold that is left for a win against this boss: less when they are stages ahead of it, and less when they have beaten it often.</summary>
    public float Worth(EncounterDef boss) => MathF.Min(Prices.Worth(Reached - Loot.LevelOf(boss)), Prices.Fresh(Kills.GetValueOrDefault(KeyOf(boss))));

    /// <summary>The gold for a win against this boss just now, before a co-leader takes a share, and what comes on top for beating it before the other guild.</summary>
    public (int Gold, int Bounty) Pays(EncounterDef boss)
    {
        int stage = Loot.LevelOf(boss), many = Prices.ForMany(IsRaid(boss) ? RaidSize : PartySize), cents = Cents;
        return (WithMore((int)(Prices.ForWinning(stage) * many * Worth(boss)), ref cents), World.WeWereFirst.ContainsKey(KeyOf(boss)) ? 0 : WithMore(Prices.Bounty(stage) * many, ref cents));
    }

    /// <summary>
    /// Books a finished fight, those of the other parties, and then a new day begins in town.
    /// A fight that is walked out of counts as a wipe.
    /// </summary>
    public PullReport Finish(Fight fight)
    {
        Settled();
        int sold = SellTheUseless();
        if (!fight.Won && Knows("manager_restock")) Supplies.Remove("ale");
        else Supplies.Clear();
        List<(int Group, Fight Fight)> elsewhere = ElsewhereToday(fight);
        PullReport ours = Settle(fight, 1);
        PullReport[] others = [.. elsewhere.Select(e => Settle(e.Fight, e.Group))];

        foreach (Member m in Members) // the others watch and learn less
            if (fight.Find(m.Id) is null && elsewhere.All(e => e.Fight.Find(m.Id) is null) && Learns(m, ours, BenchLearns)) ours.LevelUps.Add(m);
        if (ours.Won || others.Any(o => o.Won)) { Restock(); LookForRecruits(); LookForLeaders(); }
        else if (LeadersForHire.Count == 0) LookForLeaders();
        Swapped = false;
        FillTheBoard();
        ours = ours with { Sold = sold, Others = [.. others] };
        if (this != World) return ours;
        ours = MeanwhileElsewhere(ours);
        if (ours.Won)
        {
            TellAboutOwn();
            TellTheStory(); // on top of everything else that happened
        }
        return ours;
    }

    /// <summary>Experience from a fight. True if that was a new level.</summary>
    private bool Learns(Member m, PullReport from, float share)
    {
        int before = LevelOf(m);
        m.Xp += (int)MathF.Round(Prices.XpFor(before, Loot.LevelOf(from.Boss), from.Won, from.BossHealthLeft) * share * (m.Born?.Learns ?? 1f));
        if (LevelOf(m) == before) return false;
        LearnTheGiven(m);
        return true;
    }

    /// <summary>What one fight brings home, whichever party had it.</summary>
    private PullReport Settle(Fight fight, int group)
    {
        // The other parties live from repeating what is known, so for them it does not run dry. That is what a large guild is good for.
        float worth = group > 1 ? Prices.WorthElsewhere(Reached - Loot.LevelOf(fight.Encounter)) : Worth(fight.Encounter);
        bool known = Kills.ContainsKey(KeyOf(fight.Encounter));
        PullReport report = Book(fight);
        if (group == 1) (Lost, Rested) = (report.FirstKill ? 0 : known ? Lost : Lost + 1, known ? Rested + 1 : Math.Max(0, Rested - 3)); // a few tries at a time
        int stage = Loot.LevelOf(report.Boss), gold = 0, shared = 0, bounty = 0;
        CoLead? led = fight.CoLeader is null ? null : LeaderOf(group);
        Member[] who = [.. Members.Where(m => fight.Find(m.Id) is Raider)];
        int level = who.Length == 0 ? 1 : (int)Math.Round(who.Average(m => (double)LevelOf(m)));
        List<Member> levelUps = [.. who.Where(m => Learns(m, report, 1f))];
        if (led is { Guest: false })
        {
            int before = led.Level;
            led.Xp += (int)MathF.Round(Prices.XpFor(before, stage, report.Won, report.BossHealthLeft));
            if (led.Level > before) Tell(NewsKind.Good, $"{led.Name} is now level {led.Level} as a leader.");
        }
        if (report.Won)
        {
            string key = KeyOf(report.Boss);
            int many = Prices.ForMany(fight.Raiders.Count);
            gold = Earn((int)(Prices.ForWinning(stage) * many * worth));
            if (World.WeWereFirst.TryAdd(key, this == World)) gold += bounty = Earn(Prices.Bounty(stage) * many);
            if (led is not null) gold -= shared = gold * led.Share / 100;
            Gold += gold;
            Fastest[key] = MathF.Min(Fastest.GetValueOrDefault(key, float.MaxValue), fight.Time - fight.PulledAt);
            if (report.FirstKill) Tell(NewsKind.Good, $"{Label(report.Boss)} is beaten for the first time!{(bounty > 0 ? $" Nobody did that before you: {bounty} gold on top." : "")}");
        }
        if (led is not null && led.Id != "lead_machine" && led.FightsLeft > 0 && --led.FightsLeft == 0)
        {
            led.Group = 0;
            if (led.Guest) Staff.Remove(led);
            Tell(NewsKind.Info, led.Guest ? $"{led.Name} finished the booking." : $"{led.Name} finished the contract. Renew in Guild to keep their training.");
        }
        int managerLevel = group == 1 ? ManagerLearns(report.Boss, report.Won, report.BossHealthLeft) : 0;
        if (group > 1) { Squad s = SquadOf(group); s.Lost = report.Won ? 0 : s.Lost + 1; }
        return report with
        {
            Gold = gold, Shared = shared, Bounty = bounty, Xp = (int)MathF.Round(Prices.XpFor(level, stage, report.Won, report.BossHealthLeft)),
            LevelUps = levelUps, Quests = CheckQuests(fight, worth > 0f), Group = group, Leader = led?.Name ?? "", ManagerLevel = managerLevel,
        };
    }
}
