using System.Text.Json.Serialization;

namespace RaidFight.Sim;

/// <summary>Where the two guilds stood after one round of fights.</summary>
public sealed record RaceStep(int Ours, int Theirs, string Boss, Difficulty Difficulty, bool Won, float Left)
{
    public string OurBoss { get; init; } = "";
    public bool OurWin { get; init; }
    public float OurLeft { get; init; }
}

/// <summary>
/// Everybody who does not belong to the player: a pool of raiders looking for a guild, and one rival guild that recruits from the same
/// pool. The rival is a guild like the player's, with the same rules, prices and fights. Only a script decides for it: <see cref="Manager"/>.
/// </summary>
public sealed partial class Guild
{
    public const int PoolSize = 160, OnTheBoard = 5, StarsStay = 3;

    private Guild? _host;                         // the player's guild, for a rival

    [JsonIgnore] public Guild World => _host ?? this;

    /// <summary>Raiders without a guild. Whoever is on somebody's board is not in here. Empty for a rival.</summary>
    public List<Member> Pool { get; set; } = [];

    /// <summary>The role the guild asks for on the board, or null for anybody.</summary>
    public Role? Seeks { get; set; }

    public Guild? Rival { get; set; }
    public string Motto { get; set; } = "";
    public List<RaceStep> Rounds { get; set; } = [];

    /// <summary>Who beat a boss first, by boss and difficulty: the player or the rival.</summary>
    public Dictionary<string, bool> WeWereFirst { get; set; } = [];

    /// <summary>For a guild that nobody plays: the worst tier it hires. 0 takes whoever is cheap and is large early, 2 waits for stars.</summary>
    public int Picky { get; set; }

    /// <summary>Lost fights against bosses they have never beaten, since the last one they beat for the first time.</summary>
    public int Lost { get; set; }

    /// <summary>Fights against bosses they know, less three for every try against a new one.</summary>
    public int Rested { get; set; }

    /// <summary>Lost fights against the next boss since the last win.</summary>
    public int Stuck { get; set; }
    // A repeat kill that went wrong is a poor choice for the next training run.
    public string FailedRepeat { get; set; } = "";

    internal IEnumerable<Member> Everybody() => [.. Members, .. Applicants, .. Rival is Guild r ? r.Members.Concat(r.Applicants) : [], .. Pool];

    /// <summary>All names that are in use somewhere.</summary>
    private HashSet<string> Known() =>
    [
        .. Everybody().Select(m => m.Name), .. Roster.Starting.Select(r => r.Name), .. BossNames,
        .. new[] { this, Rival }.OfType<Guild>().SelectMany(g => g.LeadersForHire.Concat(g.Staff)).Select(l => l.Name),
    ];

    // ---- the pool -------------------------------------------------------------------------------------

    /// <summary>
    /// Brings every class to its share of the pool. Also after loading: classes come and go, and people of a class that is too common make
    /// room for those of a new one. Changes nothing when all is well.
    /// </summary>
    private void FillThePool()
    {
        int share = (PoolSize + Classes.All.Length - 1) / Classes.All.Length;
        Pool.RemoveAll(m => !BringUpToDate(m));
        Dictionary<string, int> there = Everybody().GroupBy(m => m.Def.Class).ToDictionary(c => c.Key, c => c.Count());
        for (int i = Pool.Count - 1; i >= 0; i--)
        {
            string cls = Pool[i].Def.Class;
            if (there[cls] <= share || Array.Exists(Roster.Starting, r => r.Id == Pool[i].Id)) continue;
            there[cls]--;
            Pool.RemoveAt(i);
        }
        if (Classes.All.All(c => there.GetValueOrDefault(c.Id) >= share)) return;

        Random rng = Dice();
        HashSet<string> taken = Known();
        int usual = Members.Count == 0 ? 0 : (int)Members.Average(m => m.Xp);
        foreach (ClassDef cls in Classes.All)
            for (int n = there.GetValueOrDefault(cls.Id); n < share; n++)
            {
                Member m = Hire(Roster.Newcomer(rng, cls, taken));
                m.Xp = Math.Max((int)(usual * Eagerness(m)), Prices.XpAt(rng.Next(4) == 0 ? 2 : 1)); // one of four knows a little already
                m.InParty = false;
                LearnTheGiven(m);
                Pool.Add(m);
            }
        HandOutTraits();
    }

    /// <summary>People without a guild learn too, the disciplined ones most: this share of what a raider of the player gets from a fight.</summary>
    private static float Eagerness(Member m) => 0.35f + 0.55f * m.Def.Personality.Discipline;

    /// <summary>New faces on the board. Whoever nobody wanted goes back into the pool, but stars give the guild some time to save up for them.</summary>
    private void LookForRecruits()
    {
        Random rng = Dice();
        List<Member> pool = World.Pool, before = Applicants;
        Applicants = [.. before.Where(m => --m.Stays > 0)];
        List<Role[]> places = [.. Enumerable.Range(0, OnTheBoard).Select(i => Seeks is Role wish && i < 3 ? new[] { wish } : i == 0 ? [Role.Tank] : i == 1 ? [Role.Healer] : [Role.Melee, Role.Ranged])];
        foreach (Member m in Applicants) places.RemoveAt(places.FindIndex(p => p.Contains(m.Role)) is >= 0 and int at ? at : places.Count - 1);
        int scouted = Knows("manager_scouts") && places.Count > 0 ? rng.Next(places.Count) : -1;
        foreach (Role[] roles in places)
        {
            Member[] fit = [.. pool.Where(m => roles.Contains(m.Role))];
            if (fit.Length == 0) fit = [.. pool];
            if (fit.Length == 0) break;
            // Nobody needs a second one of somebody they have.
            Member[] others = [.. fit.Where(m => Members.Concat(Applicants).All(o => o.Def.Class != m.Def.Class || (o.Trait != m.Trait && Apart(o.Def, m.Def) >= Distinct)))];
            if (others.Length > 0) fit = others;
            Member who = scouted-- == 0 ? rng.GetItems(fit, ManagerTalents.LooksAt).MaxBy(m => Rating(m.Def))! : fit[rng.Next(fit.Length)];
            pool.Remove(who);
            who.Stays = TierOf(who.Def) == 2 ? StarsWait : 1;
            Applicants.Add(who);
        }
        pool.AddRange(before.Except(Applicants)); // only now, so that they do not come right back
        HandOutOutfits();
    }

    // ---- the rival ------------------------------------------------------------------------------------

    /// <summary>One of them is there in every game. Attention, as in <see cref="LeadSkill"/>, is what makes one harder to beat than another.</summary>
    private static readonly (string Name, string Motto, float Attention)[] Contenders =
    [
        ("Team Fluid", "We learn from every run.", 0.75f),
    ];

    /// <summary>Bosses beaten, all difficulties counted.</summary>
    [JsonIgnore] public int Beaten => Ladder.Count(e => Kills.ContainsKey(KeyOf(e)));

    /// <summary>All bosses of the small guild in the order in which somebody sensible fights them.</summary>
    public static readonly EncounterDef[] Ladder = [.. Enum.GetValues<Difficulty>().SelectMany(d => Encounters.All.Select(e => e.At(d)))];

    /// <summary>Another guild starts like the player's, with five people from the pool and as many coins. Their raid leader is the <see cref="Machine"/>, and costs them a share all the same.</summary>
    private void MeetTheRival()
    {
        Random rng = Dice();
        var (name, motto, attention) = Contenders[rng.Next(Contenders.Length)];
        var r = new Guild { Name = name, Motto = motto, Seed = rng.Next(), Version = Newest, Gold = Prices.Start, Picky = attention >= 0.6f ? 1 : 0, _host = this };
        Rival = r;
        foreach (Role[] roles in new Role[][] { [Role.Tank], [Role.Healer], [Role.Melee], [Role.Ranged], [Role.Melee, Role.Ranged] })
        {
            Member who = Pool.Where(m => roles.Contains(m.Role) && r.Members.All(o => o.Def.Class != m.Def.Class)).DefaultIfEmpty(Pool.First(m => roles.Contains(m.Role))).OrderBy(m => m.Xp).ThenBy(_ => rng.Next()).First();
            Pool.Remove(who);
            who.InParty = true;
            r.Members.Add(who);
        }
        r.RebuildBonds();
        r.HandOutOutfits();
        CallKind[] calls = Enum.GetValues<CallKind>();
        rng.Shuffle(calls);
        r.Staff.Add(new CoLead("lead_machine", Machine.Name, "Raid Leader", new LeadSkill(attention, 1.3f - attention, 2f - 1.3f * attention, calls[0], calls[1])) { Group = 1 });
        r.OpenTown();
        foreach (string key in Kills.Keys) WeWereFirst.TryAdd(key, true);
        for (int i = 0; i < 40 && r.Beaten < Beaten; i++) Manager.PlayRound(r); // in a game that has been going on, they are about as far
        Tell(NewsKind.Race, $"Command has a second program: {name}. The raiders are people, and their raid leader is a machine. It chose the name and the motto itself: \"{motto}\"");
    }

    /// <summary>After the player's fight: everybody without a guild learns a little, and the rival has a fight of its own.</summary>
    private PullReport MeanwhileElsewhere(PullReport ours)
    {
        foreach (Member m in Pool.Concat(Applicants))
        {
            m.Xp += (int)MathF.Round(Prices.XpFor(LevelOf(m), Loot.LevelOf(ours.Boss), ours.Won, ours.BossHealthLeft) * Eagerness(m));
            LearnTheGiven(m);
        }
        if (Rival is not Guild r) return ours;

        HashSet<string> members = [.. r.Members.Select(m => m.Id)];
        PullReport theirs = Manager.PlayRound(r);
        foreach (Member m in r.Members) if (!members.Contains(m.Id)) Tell(NewsKind.Race, $"The Machine picked {m.Name} for {r.Name}.");
        if (theirs.FirstKill)
        {
            string them = theirs.Boss.Name.Split(',')[0];
            Tell(NewsKind.Race, theirs.Bounty > 0 ? Machine.WasFirst(them, Rounds.Count) : Machine.CameSecond(them, Rounds.Count));
            Tell(NewsKind.Race, theirs.Bounty > 0 ? $"{r.Name} beat {Label(theirs.Boss)} before you, and got {theirs.Bounty} gold for it." : $"{r.Name} have now beaten {Label(theirs.Boss)} too.");
        }
        else if (ours.Bounty > 0) Tell(NewsKind.Race, Machine.WasBeaten(ours.Boss.Name.Split(',')[0], Rounds.Count));
        Rounds.Add(new RaceStep(Beaten, r.Beaten, theirs.Boss.Id, theirs.Boss.Difficulty, theirs.Won, theirs.BossHealthLeft)
        {
            OurBoss = Label(ours.Boss), OurWin = ours.Won, OurLeft = ours.BossHealthLeft,
        });
        return ours with { Theirs = theirs };
    }

    /// <summary>Saves from before every level took the same.</summary>
    private void CountXpAnew()
    {
        foreach (Member m in Everybody()) m.Xp = Prices.FromOldXp(m.Xp);
        foreach (Guild g in new[] { this, Rival }.OfType<Guild>())
            foreach (CoLead l in g.LeadersForHire.Concat(g.Staff).Append(g.OnlyLeader).OfType<CoLead>()) l.Xp = Prices.FromOldXp(l.Xp);
    }

    /// <summary>After loading: brings everybody up to date, and adds the pool and the rival to saves from before they existed.</summary>
    private void RenewTheWorld()
    {
        if (Rival is not null) Rival._host = this;
        if (Version < 3) CountXpAnew();
        Applicants.RemoveAll(m => !BringUpToDate(m));
        Renew();
        FillThePool();
        if (Rival is null) MeetTheRival();
        else
        {
            Rival.Name = "Team Fluid";
            Rival.Motto = "We learn from every run.";
            Rival.Applicants.RemoveAll(m => !BringUpToDate(m));
            Rival.Renew();
            Rival.Staff = [.. Rival.Staff.Select(l => l.Temper == "Raid Leader" ? l with { Name = Machine.Name } : l)]; // it was a person once
        }
        foreach (Guild g in new[] { this, Rival! }) if (g.Applicants.Count == 0) g.LookForRecruits();
    }
}
