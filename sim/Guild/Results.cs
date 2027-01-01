namespace RaidFight.Sim;

/// <summary>What happened on a pull, for the screen that follows it.</summary>
public sealed record PullReport(EncounterDef Boss, bool Won, bool FirstKill, float BossHealthLeft, float Seconds, List<Item> Drops, int Gold)
{
    public List<Quest> Quests { get; init; } = [];     // finished in this fight, already paid
    public List<Member> LevelUps { get; init; } = [];
    public int Xp { get; init; }                       // for those who fought, on average. The bench gets half
    public int Shared { get; init; }                   // what the co-leader took of it. Gold is without that
    public int Bounty { get; init; }                   // the part of the gold for being the first guild to beat this boss
    public int Group { get; init; } = 1;               // which party fought. 1 is the player's, or the raid
    public string Leader { get; init; } = "";          // the co-leader, if there was one
    public List<PullReport> Others { get; init; } = []; // the other parties at the same time
    public PullReport? Theirs { get; init; }           // the fight of the rival guild at the same time
    public int ManagerLevel { get; init; }             // the player's new level as a manager, or 0
    public int Sold { get; init; }                     // gold for things nobody had a use for
}

/// <summary>What a fight leaves behind: moods, friendships, experience in raiding, and loot to hand out.</summary>
public sealed partial class Guild
{
    /// <summary>The strongest sensible raid of this size: enough tanks and healers first, then whoever is good and equipped.</summary>
    public List<Member> Suggest(int size)
    {
        float Value(Member m) => m.Power * (0.75f + 0.35f * Rating(m.Def));
        int tanks = size < 8 ? 1 : size < 30 ? 2 : 3, healers = size < 8 ? 1 : size < 15 ? 2 : size < 30 ? 4 : 8;
        var raid = new List<Member>();
        void Take(int n, Func<Member, bool> who) => raid.AddRange(Members.Where(m => !raid.Contains(m) && who(m)).OrderByDescending(Value).Take(n));
        Take(tanks, m => m.Role == Role.Tank);
        Take(healers, m => m.Role == Role.Healer);
        Take(size - raid.Count, m => m.Role is Role.Melee or Role.Ranged);
        Take(size - raid.Count, _ => true);
        return raid;
    }

    /// <summary>What it did to people, and what fell. The gold is up to <see cref="Settle"/>.</summary>
    private PullReport Book(Fight fight)
    {
        EncounterDef boss = fight.Encounter;
        Random rng = Dice();
        string key = KeyOf(boss);
        bool won = fight.Won, first = won && !Kills.ContainsKey(key);
        float left = fight.Boss.HpFraction, before = Best.GetValueOrDefault(key, 1f);
        Raider? mvp = fight.Raiders.Where(r => r.Role is Role.Melee or Role.Ranged).MaxBy(r => r.DamageDone);
        foreach (Raider r in fight.Raiders)
        {
            if (Find(r.Id) is not Member m) continue;
            m.Mood += (Usual - m.Mood) * 0.2f; // every fight calms them down a little
            if (!r.Alive) m.Deaths++;
            if (won) { m.Kills++; Cheer(m, first ? 0.2f : 0.05f); }
            else Cheer(m, left < before - 0.03f ? 0.005f : -0.035f); // progress keeps people going
            if (r == mvp && won) Cheer(m, 0.04f + 0.05f * m.Def.Personality.Greed);
            if (m.IsOwn) GrowUp(m, won ? 0f : left, rng);
            else Practise(m, won, r.AvoidableTaken / Math.Max(1f, r.MaxHp), rng);
        }
        CarryBonds(fight);

        var drops = new List<Item>();
        if (won)
        {
            Kills[key] = Kills.GetValueOrDefault(key) + 1;
            Best.Remove(key);
            drops = Loot.Drop(boss, [.. fight.Raiders.Select(r => Classes.Get(r.Def.Class).Wears)], rng, i => Wanted(i) || (WorthKeeping(i) && !Unclaimed.Any(u =>
                u.Slot == i.Slot && u.Main == i.Main && u.Kind == i.Kind && u.Level >= i.Level &&
                u.Boon == i.Boon && u.Quality >= i.Quality && u.Might >= i.Might && Loot.Secondaries.All(b => u.Value(b) >= i.Value(b)))));
            Unclaimed.AddRange(drops);
        }
        if (!won && !Kills.ContainsKey(key)) Best[key] = Math.Min(before, left);
        return new PullReport(boss, won, first, left, fight.Time, drops, 0);
    }

    /// <summary>People get better at raiding by raiding, the young ones fastest. Mistakes teach awareness. But nobody outgrows their talent
    /// by much, or after a year they would all be the same: rotation and footwork stay what they are unless somebody pays for a drill.</summary>
    private static void Practise(Member m, bool won, float hurt, Random rng)
    {
        Personality p = m.Def.Personality;
        float most = Math.Min(0.97f, (p.Rotation + p.Footwork) / 2f + 0.2f);
        float Grow(float v, float by) => v >= most ? v : Math.Min(most, v + 0.6f * by * (1f - v) * (0.5f + rng.NextSingle()));
        m.Def = m.Def with
        {
            Personality = p with { Awareness = Grow(p.Awareness, 0.008f + 0.008f * Math.Min(1f, hurt)), Discipline = Grow(p.Discipline, 0.006f), Composure = Grow(p.Composure, won ? 0.012f : 0.003f) },
        };
    }

    /// <summary>What happened between people in the fight stays with them.</summary>
    private void CarryBonds(Fight fight)
    {
        foreach (Raider a in fight.Raiders)
            foreach (Raider b in fight.Raiders)
            {
                if (a.Index >= b.Index) continue;
                float now = (fight.BondBetween(a, b) + fight.BondBetween(b, a)) / 2f, was = Bond(a.Id, b.Id);
                float drift = (now - was) * 0.5f + (fight.Won && MathF.Abs(was) > 0.08f ? 0.02f : 0f);
                if (MathF.Abs(drift) > 0.005f) SetBond(a.Id, b.Id, was + drift);
            }
    }

    private const float Usual = 0.6f; // where moods come to rest

    // ---- loot ------------------------------------------------------------------------------------------

    /// <summary>Who would like this, most to gain first. Between equals, whoever has the least so far.</summary>
    public List<Member> Wanting(Item item) => Members.Select(m => (Who: m, Gain: m.Gain(item))).Where(x => x.Gain > 0)
        .OrderByDescending(x => x.Gain).ThenBy(x => x.Who.GearLevel).ThenByDescending(x => x.Who.Kills).Select(x => x.Who).ToList();

    // Let players prepare a different build without teaching automatic handout to swap endlessly.
    private bool WorthKeeping(Item item) => Wanted(item) || Members.Any(m =>
        item.Suits(m.Wears) && m.Worn(item.Slot) is Item old && item.Level >= old.Level &&
        ((item.Boon != Quirk.None && item.Boon != old.Boon && Loot.AddsEffect(m, item)) ||
         Loot.Secondaries.Any(b => item.Value(b) > old.Value(b) &&
             (b != Bonus.Spirit || Classes.Get(m.Def.Class).Resource == Resource.Mana))));

    private bool Wanted(Item item) => Members.Any(m => m.Gain(item) > 0);

    /// <summary>
    /// Hands an item over, for good. Everybody who needed it more notices, and their rivals notice twice.
    /// What they wore before turns into gold. Until <see cref="Settled"/>, <see cref="TakeBack"/> can undo it.
    /// </summary>
    public void Award(Item item, Member to)
    {
        if (!item.Suits(to.Wears) || !Unclaimed.Contains(item)) return;
        Item? old = to.Worn(item.Slot);
        var before = new Handout(item, to, old, old is null ? 0 : SellsFor(old), [.. Members.Select(m => (m, m.Mood, m.Def.Bonds))]) { At = Unclaimed.IndexOf(item), OldAt = old == null ? -1 : to.Gear.IndexOf(old) };
        int gain = to.Gain(item);
        foreach (Member m in Wanting(item))
        {
            if (m == to) continue;
            float envy = m.Gain(item) - gain;
            if (envy <= 0 && Bond(m.Id, to.Id) > -0.3f) continue;
            float sting = (0.02f + 0.008f * Math.Max(0f, envy)) * (0.4f + m.Def.Personality.Greed) * (1f - 0.8f * Bond(m.Id, to.Id));
            Cheer(m, -Math.Min(0.12f, sting));
            if (m.Def.Personality.Greed > 0.7f && envy > 2) SetBond(m.Id, to.Id, Bond(m.Id, to.Id) - 0.08f);
        }
        Unclaimed.Remove(item);
        if (old is not null) to.Gear.Remove(old);
        to.Gear.Add(item);
        Gold += before.Gold;
        if (gain != 0) Cheer(to, Math.Sign(gain) * Math.Min(0.16f, 0.04f + 0.008f * Math.Abs(gain)) * (0.6f + 0.6f * to.Def.Personality.Greed)); // nobody likes a step down
        if (item.Quality >= Quality.Epic)
        {
            if (Log.Count == 60) before = before with { Displaced = Log[^1] };
            Tell(NewsKind.Loot, $"{to.Name} receives {item.Name}.");
            before = before with { News = Log[0] };
        }
        _handed.Push(before);
    }

    /// <summary>One item handed over, and how things were before.</summary>
    private sealed record Handout(Item Item, Member To, Item? Old, int Gold, (Member Who, float Mood, IReadOnlyList<Bond> Bonds)[] Moods) 
    {
        public int At { get; init; }              // in the chest
        public int OldAt { get; init; }
        public News? Displaced { get; init; }
        public News? News { get; init; }
    }

    private readonly Stack<Handout> _handed = [];

    /// <summary>Whether <see cref="TakeBack"/> has something to undo.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool CanTakeBack => _handed.Count > 0;

    public string? AwardedTo(string id) => _handed.FirstOrDefault(h => h.Item.Id == id)?.To.Id;

    /// <summary>Replay later awards to preserve their recipients and recalculate sales, envy and bonds.</summary>
    public bool TakeBack(string? id = null)
    {
        if (!_handed.TryPeek(out Handout? last)) return false;
        id ??= last.Item.Id;
        if (AwardedTo(id) == null) return false;
        var later = new Stack<Handout>();
        while (_handed.TryPop(out Handout? h))
        {
            h.To.Gear.Remove(h.Item);
            if (h.Old is not null) h.To.Gear.Insert(h.OldAt, h.Old);
            Unclaimed.Insert(h.At, h.Item);
            Gold -= h.Gold;
            foreach ((Member who, float mood, IReadOnlyList<Bond> bonds) in h.Moods) { who.Mood = mood; who.Def = who.Def with { Bonds = bonds }; }
            if (h.News is not null) Log.Remove(h.News);
            if (h.Displaced is not null) Log.Add(h.Displaced);
            if (h.Item.Id == id) break;
            later.Push(h);
        }
        foreach (Handout h in later) Award(h.Item, h.To);
        return true;
    }

    /// <summary>The player is done handing things out: from now on it all stays where it is.</summary>
    public void Settled() => _handed.Clear();

    /// <summary>
    /// The quick and fair way: everything goes to whoever has the worst gear of all who gain by it, in the whole guild. That is seldom the strongest choice.
    /// Answers how many things found somebody.
    /// </summary>
    public int ShareEvenly()
    {
        int before = _handed.Count;
        foreach (Item item in Unclaimed.OrderByDescending(i => i.Level).ToArray())
            if (Wanting(item).MinBy(m => m.GearLevel) is Member m) Award(item, m); // among equals the one who gains most
        return _handed.Count - before;
    }
}

// Store the sums used by the fight meter, never live units or individual hits.
public sealed record PastAbility(LogKind Kind, string Ability, int Hits, int Crits, int Casts, float Amount, float Wasted, float Largest);
public sealed record PastRaider(string Name, string Class, List<PastAbility> Abilities);
public sealed record PastFight(string Boss, bool Won, float Seconds, List<PastRaider> Team)
{
    public List<DispelEvent> Review { get; init; } = [];
}

public sealed partial class Guild
{
    public List<PastFight> History { get; set; } = [];

    public void Remember(Fight fight)
    {
        if (!fight.Engaged) return;
        var team = new List<PastRaider>();
        foreach (Raider r in fight.Raiders)
        {
            var abilities = new List<PastAbility>();
            foreach (LogKind kind in new[] { LogKind.Damage, LogKind.Healing, LogKind.Taken })
                foreach (LogSum a in fight.Sums(kind, r.Id, LogSplit.Ability))
                    abilities.Add(new(kind, a.Key, a.Hits, a.Criticals, a.Casts, a.Amount, a.Wasted, a.Largest));
            team.Add(new(r.Name, r.Def.Class, abilities));
        }
        History.Insert(0, new(Label(fight.Encounter), fight.Won, fight.Time - fight.PulledAt, team) { Review = [.. fight.DispelLog] });
        if (History.Count > 12) History.RemoveRange(12, History.Count - 12);
    }
}
