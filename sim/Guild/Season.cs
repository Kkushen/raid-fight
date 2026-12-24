namespace RaidFight.Sim;

/// <summary>What happened on a pull, for the screen that follows it.</summary>
public sealed record PullReport(EncounterDef Boss, bool Won, bool FirstKill, float BossHealthLeft, float Seconds, List<Item> Drops, int Gold)
{
    // The small guild only.
    public List<Quest> Quests { get; init; } = [];     // finished in this fight, already paid
    public List<Member> LevelUps { get; init; } = [];
    public int Xp { get; init; }                       // for those who fought, on average. The bench gets half
    public int Shared { get; init; }                   // what the co-leader took of it. Gold is without that
    public int Bounty { get; init; }                   // the part of the gold for being the first guild to beat this boss
    public int Group { get; init; } = 1;               // which party fought. 1 is the player's, or the raid
    public string Leader { get; init; } = "";          // the co-leader, if there was one
    public List<PullReport> Others { get; init; } = []; // the other parties at the same time
    public PullReport? Theirs { get; init; }           // the fight of the rival guild at the same time
    public int Sold { get; init; }                     // gold for things nobody had a use for
}

/// <summary>The rules of a week: raiding, loot, moods, wages and the race.</summary>
public sealed partial class Guild
{
    /// <summary>The strongest sensible raid of this size: enough tanks and healers first, then whoever is good, equipped and rested.</summary>
    public List<Member> Suggest(int size)
    {
        float Value(Member m) => m.Power * (0.75f + 0.35f * Rating(m.Def)) * (0.85f + 0.15f * m.Rest) + 0.02f * m.WeeksBenched;
        int tanks = size < 8 ? 1 : size < 30 ? 2 : 3, healers = size < 8 ? 1 : size < 15 ? 2 : size < 30 ? 4 : 8;
        var raid = new List<Member>();
        void Take(int n, Func<Member, bool> who) => raid.AddRange(Members.Where(m => !raid.Contains(m) && who(m)).OrderByDescending(Value).Take(n));
        Take(tanks, m => m.Role == Role.Tank);
        Take(healers, m => m.Role == Role.Healer);
        Take(size - raid.Count, m => m.Role is Role.Melee or Role.Ranged);
        Take(size - raid.Count, _ => true);
        return raid;
    }

    /// <summary>Why this raid cannot be pulled, or null.</summary>
    public string? Problem(EncounterDef boss, IReadOnlyCollection<Member> raid) =>
        !Unlocked(boss) ? "Beat the boss before this one first." :
        ClearedThisWeek(boss) ? "Already beaten this week." :
        PullsLeft <= 0 ? "Everybody is spent. End the week." :
        Dilemmas.Count > 0 ? "Somebody is waiting for an answer." :
        raid.Count == 0 ? "Pick at least one raider." :
        raid.Count > Fight.MaxRaiders ? $"At most {Fight.MaxRaiders} raiders." : null;

    public Fight StartPull(EncounterDef boss, IEnumerable<Member> raid) => new(Dice().Next(), boss, raid.Select(m => m.ForTheFight()));

    /// <summary>Books a finished fight. A pull that is walked out of counts as a wipe.</summary>
    public PullReport Finish(Fight fight) => Weekly ? Book(fight) : Round(fight);

    private PullReport Book(Fight fight)
    {
        EncounterDef boss = fight.Encounter;
        Random rng = Dice();
        if (Weekly) PullsLeft--;
        string key = KeyOf(boss);
        bool won = fight.Won, first = won && !Kills.ContainsKey(key);
        float left = fight.Boss.HpFraction, before = Best.GetValueOrDefault(key, 1f);
        Raider? mvp = fight.Raiders.Where(r => r.Role is Role.Melee or Role.Ranged).MaxBy(r => r.DamageDone);
        foreach (Raider r in fight.Raiders)
        {
            if (Find(r.Id) is not Member m) continue;
            if (Weekly) m.Rest = Math.Max(0f, m.Rest - 0.09f);
            else m.Mood += (Usual - m.Mood) * 0.2f; // no week ends here to calm them down, so every fight does a little
            m.WeeksBenched = 0;
            if (!r.Alive) m.Deaths++;
            if (won) { m.Kills++; Cheer(m, first ? 0.2f : 0.05f); }
            else Cheer(m, left < before - 0.03f ? 0.005f : -0.035f); // progress keeps people going
            if (first && Weekly) m.Wage = (int)MathF.Ceiling(m.Wage * 1.08f); // fame has its price
            if (r == mvp && won) Cheer(m, 0.04f + 0.05f * m.Def.Personality.Greed);
            if (m.IsOwn) GrowUp(m, won ? 0f : left, rng);
            else Practise(m, won, r.AvoidableTaken / Math.Max(1f, r.MaxHp), rng);
        }
        CarryBonds(fight);

        var drops = new List<Item>();
        int gold = 0;
        if (won)
        {
            Kills[key] = Kills.GetValueOrDefault(key) + 1;
            Best.Remove(key);
            drops = Loot.Drop(boss, [.. fight.Raiders.Select(r => Loot.WearerOf(r.Def.Class, r.Role))], rng, Weekly ? null : i => Wanting(i).Count > 0);
            Unclaimed.AddRange(drops);
        }
        if (won && Weekly)
        {
            Cleared.Add(key);
            gold = (int)((25 + 9 * fight.Raiders.Count) * (1f + 0.08f * StepOf(boss)) * (first ? 1.8f : 1f));
            Gold += gold;
            Renown += first ? 30 + fight.Raiders.Count * 2 + 12 * StepOf(boss) : 4 + fight.Raiders.Count / 4;
            if (first)
            {
                Progress = Math.Max(Progress, StepOf(boss) + 1);
                int ahead = Rivals.Count(r => r.Progress >= Progress);
                Tell(NewsKind.Good, $"{Label(boss)} is dead! {(ahead == 0 ? "First guild in the world." : $"{ahead} {(ahead == 1 ? "guild" : "guilds")} got there before you.")}");
            }
        }
        if (!won && !(Kills.ContainsKey(key) && !Weekly)) Best[key] = Math.Min(before, left);
        return new PullReport(boss, won, first, left, fight.Time, drops, gold);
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

    private const float Usual = 0.6f; // where the mood of a small guild comes to rest

    // ---- loot ------------------------------------------------------------------------------------------

    /// <summary>Who would like this, most to gain first. Between equals, whoever has the least so far.</summary>
    public List<Member> Wanting(Item item) => Members.Where(m => m.Gain(item) > 0).OrderByDescending(m => m.Gain(item)).ThenBy(m => m.GearLevel).ThenByDescending(m => m.Kills).ToList();

    /// <summary>
    /// Hands an item over, for good. Everybody who needed it more notices, and their rivals notice twice.
    /// What they wore before turns into gold. Until <see cref="Settled"/>, <see cref="TakeBack"/> can undo it.
    /// </summary>
    public void Award(Item item, Member to)
    {
        if (!item.Suits(to.Wears) || !Unclaimed.Contains(item)) return;
        Item? old = to.Worn(item.Slot);
        var before = new Handout(item, to, old, Weekly || old is null ? 0 : Prices.ForSelling(old), [.. Members.Select(m => (m, m.Mood, m.Def.Bonds))]) { At = Unclaimed.IndexOf(item) };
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
            Tell(NewsKind.Loot, $"{to.Name} receives {item.Name}.");
            before = before with { News = Log[0] };
        }
        _handed.Push([before]);
    }

    /// <summary>One item handed over, and how things were before.</summary>
    private sealed record Handout(Item Item, Member To, Item? Old, int Gold, (Member Who, float Mood, IReadOnlyList<Bond> Bonds)[] Moods) 
    {
        public int At { get; init; }              // in the chest
        public News? News { get; init; }
    }

    private readonly Stack<Handout[]> _handed = [];

    /// <summary>Whether <see cref="TakeBack"/> has something to undo.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool CanTakeBack => _handed.Count > 0;

    /// <summary>Undoes the last hand-over, or all of the last <see cref="ShareEvenly"/>, as if it never happened. False if there is nothing to undo.</summary>
    public bool TakeBack()
    {
        if (!_handed.TryPop(out Handout[]? last)) return false;
        foreach (Handout h in last.Reverse())
        {
            h.To.Gear.Remove(h.Item);
            if (h.Old is not null) h.To.Gear.Add(h.Old);
            Unclaimed.Insert(h.At, h.Item);
            Gold -= h.Gold;
            foreach ((Member who, float mood, IReadOnlyList<Bond> bonds) in h.Moods) { who.Mood = mood; who.Def = who.Def with { Bonds = bonds }; }
            if (h.News is not null) Log.Remove(h.News);
        }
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
        Handout[][] all = [.. Enumerable.Range(0, _handed.Count - before).Select(_ => _handed.Pop()).Reverse()];
        if (all.Length > 0) _handed.Push([.. all.SelectMany(h => h)]);
        return all.Length;
    }

    public int Salvage(Item item)
    {
        if (!Unclaimed.Remove(item)) return 0;
        int worth = 4 + item.Level * (1 + (int)item.Quality) / 2;
        Gold += worth;
        return worth;
    }

    /// <summary>What a fair loot council would do: everything to whoever gains most, the rest melted down.</summary>
    public void ShareOut()
    {
        foreach (Item item in Unclaimed.OrderByDescending(i => i.Level).ToArray())
            if (Wanting(item).FirstOrDefault() is Member m) Award(item, m); else Salvage(item);
    }

    // ---- the end of the week -----------------------------------------------------------------------------

    public int Wages => Members.Sum(m => m.Wage);

    public void EndWeek()
    {
        Random rng = Dice();
        bool broke = Gold < Wages;
        Gold = Math.Max(0, Gold - Wages);
        if (broke) Tell(NewsKind.Bad, "There was not enough gold for wages. People have noticed.");
        bool raided = PullsLeft < PullsPerWeek;

        foreach (Member m in Members.ToArray())
        {
            m.WeeksHere++;
            m.WeeksBenched++;
            m.Rest = Math.Min(1f, m.Rest + 0.42f + 0.1f * m.Def.Personality.Composure);
            float friends = Math.Clamp(m.Def.Bonds.Sum(b => b.Value), -1f, 1.5f);
            float settled = 0.55f + 0.08f * friends + (Cleared.Count > 0 ? 0.05f : 0f);
            m.Mood += (settled - m.Mood) * 0.25f;
            if (broke) Cheer(m, -0.2f);
            if (raided && m.WeeksBenched > 1) Cheer(m, -(0.03f + 0.05f * m.Def.Personality.Greed) * Math.Min(3, m.WeeksBenched - 1));
            if (m.Leaving && m.Mood < 0.35f)
            {
                Members.Remove(m); // and takes their gear with them
                foreach (Member o in Members)
                {
                    float bond = Bond(o.Id, m.Id);
                    if (bond != 0f) Cheer(o, -0.15f * bond);
                    if (bond != 0f) o.Def = o.Def with { Bonds = o.Def.Bonds.Where(x => x.OtherId != m.Id).ToList() };
                }
                Tell(NewsKind.Bad, $"{m.Name} has left the guild, and took everything they were wearing.");
            }
            else m.Leaving = false;
        }

        foreach (Rival r in Rivals) Race(r, rng);
        Week++;
        PullsLeft = PullsPerWeek;
        Cleared.Clear();
        Dilemmas.Clear();
        FindApplicants();
        ComeForward(rng);
        if (Members.Count < 5) for (int i = Members.Count; i < 5; i++) // a guild can always scrape five people together
        {
            Member help = Hire(Roster.Stranger(rng, Scarcest(), -0.1f, Members.Select(m => m.Name).ToHashSet()));
            Members.Add(help);
            Meet(help);
            Tell(NewsKind.Info, $"{help.Name} helps out, for want of anybody else.");
        }
    }

    private void Race(Rival r, Random rng)
    {
        if (r.Progress >= Steps) return;
        // the further up, the longer every boss takes
        double chance = (0.12 + 0.55 * r.Skill * r.Skill) / (1 + 0.13 * r.Progress);
        if (rng.NextDouble() > chance) return;
        r.Progress++;
        r.LastKillWeek = Week;
        bool worldFirst = r.Progress > Progress && Rivals.All(o => o == r || o.Progress < r.Progress);
        if (worldFirst) Tell(NewsKind.Race, $"World first: {r.Name} have beaten {Label(StepAt(r.Progress - 1))}.");
        else if (r.Progress == Progress + 1) Tell(NewsKind.Race, $"{r.Name} have overtaken you.");
    }

    /// <summary>Your place in the world, 1 is the best.</summary>
    public int Rank => 1 + Rivals.Count(r => r.Progress > Progress);

    // ---- people who want something ---------------------------------------------------------------------------

    private void ComeForward(Random rng)
    {
        foreach (Member m in Members.Where(m => m.Mood < 0.3f).OrderBy(m => m.Mood).Take(2))
            Dilemmas.Add(new Dilemma("quit", m.Id, null, $"{m.Name} has had enough and wants to leave.", [$"Offer a raise ({RaiseFor(m)} gold now)", "Promise it will get better", "Let them go"]));

        Member? feuding = Members.Where(m => m.Def.Bonds.Any(b => b.Value < -0.6f && Find(b.OtherId) is not null)).OrderBy(_ => rng.Next()).FirstOrDefault();
        if (feuding is not null && rng.NextDouble() < 0.4)
        {
            Member other = Find(feuding.Def.Bonds.MinBy(b => b.Value).OtherId)!;
            Dilemmas.Add(new Dilemma("feud", feuding.Id, other.Id, $"{feuding.Name} and {other.Name} are shouting at each other in the hall again.", [$"Back {feuding.Name}", $"Back {other.Name}", "Make them talk it out"]));
        }
        else if (rng.NextDouble() < 0.35)
        {
            Member m = Members[rng.Next(Members.Count)];
            Dilemmas.Add(rng.Next(3) switch
            {
                0 => new("break", m.Id, null, $"{m.Name} looks worn out and asks for a quiet week.", ["Go and rest", "We need you"]),
                1 => new("feast", m.Id, null, $"{m.Name} suggests a feast to lift spirits. It would cost {FeastCost} gold.", ["Pour the ale", "Not this week"]),
                _ => new("advice", m.Id, null, $"{m.Name} asks what they could do better.", ["Watch your feet", "Trust my calls", "Breathe, stay calm"]),
            });
        }
    }

    public int RaiseFor(Member m) => m.Wage * 3;
    public int FeastCost => 12 * Members.Count;

    /// <summary>Settles a dilemma and says how it was taken.</summary>
    public string Answer(Dilemma d, int choice)
    {
        Dilemmas.Remove(d);
        if (Find(d.WhoId) is not Member m) return "";
        Random rng = Dice();
        string outcome;
        switch (d.Kind)
        {
            case "quit" when choice == 0 && Gold >= RaiseFor(m):
                Gold -= RaiseFor(m);
                m.Wage = (int)(m.Wage * 1.25f) + 1;
                Cheer(m, 0.3f);
                outcome = $"{m.Name} counts the gold twice and stays.";
                break;
            case "quit" when choice < 2:
                bool believed = rng.NextDouble() < 0.25 + 0.5 * m.Def.Personality.Discipline;
                Cheer(m, believed ? 0.2f : -0.02f);
                m.Leaving = !believed;
                outcome = believed ? $"{m.Name} nods. One more week." : $"{m.Name} has heard that before, and starts packing.";
                break;
            case "quit":
                Dismiss(m);
                outcome = $"{m.Name} leaves, and leaves the gear behind.";
                break;
            case "feud" when Find(d.OtherId) is Member o:
                if (choice == 2)
                {
                    bool calm = rng.NextDouble() < 0.2 + 0.35 * (m.Def.Personality.Composure + o.Def.Personality.Composure);
                    SetBond(m.Id, o.Id, Bond(m.Id, o.Id) + (calm ? 0.5f : -0.1f));
                    outcome = calm ? "It takes an hour and two broken mugs, but they shake hands." : "That made it worse. There were chairs involved.";
                }
                else
                {
                    (Member winner, Member loser) = choice == 0 ? (m, o) : (o, m);
                    Cheer(winner, 0.12f);
                    Cheer(loser, -0.16f);
                    outcome = $"{winner.Name} looks smug. {loser.Name} will remember this.";
                }
                break;
            case "break":
                if (choice == 0) { m.Rest = 1f; Cheer(m, 0.12f); m.WeeksBenched = 0; outcome = $"{m.Name} is back on their feet."; }
                else { bool loyal = m.Def.Personality.Discipline > 0.6f; Cheer(m, loyal ? 0.02f : -0.1f); outcome = loyal ? $"{m.Name} straightens up. \"Understood.\"" : $"{m.Name} mutters something about slave drivers."; }
                break;
            case "feast":
                if (choice == 0 && Gold >= FeastCost)
                {
                    Gold -= FeastCost;
                    foreach (Member x in Members) Cheer(x, 0.1f);
                    Member a = Members[rng.Next(Members.Count)], b = Members[rng.Next(Members.Count)];
                    if (a != b) SetBond(a.Id, b.Id, Bond(a.Id, b.Id) + 0.35f);
                    outcome = a != b ? $"A long night. {a.Name} and {b.Name} got on surprisingly well." : "A long night, and nobody remembers the end of it.";
                }
                else { Cheer(m, -0.04f); outcome = "The barrels stay shut."; }
                break;
            default:
                Personality p = m.Def.Personality;
                float Up(float v) => Math.Min(0.97f, v + 0.06f);
                m.Def = m.Def with { Personality = choice switch { 0 => p with { Awareness = Up(p.Awareness) }, 1 => p with { Discipline = Up(p.Discipline) }, _ => p with { Composure = Up(p.Composure) } } };
                Cheer(m, 0.04f);
                outcome = $"{m.Name} takes it to heart.";
                break;
        }
        Tell(NewsKind.Info, outcome);
        return outcome;
    }
}
