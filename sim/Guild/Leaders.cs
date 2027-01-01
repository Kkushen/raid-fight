using System.Globalization;
using System.Text.Json.Serialization;

namespace RaidFight.Sim;

/// <summary>What one talent of a co-leader does to their skill.</summary>
public sealed record LeadTalent(string Id, string Name, string Text, Func<LeadSkill, LeadSkill> Does);

/// <summary>
/// Somebody who can be hired to lead the raid for the player. They want a fee once, and a share of the gold of every win. Skill is what
/// they came with, and what they are paid for: teaching them something does not make them dearer.
/// </summary>
public sealed record CoLead(string Id, string Name, string Temper, LeadSkill Skill)
{
    public int Xp { get; set; }
    public List<string> Drills { get; set; } = [];  // a habit for every drill that was paid for
    public List<string> Talents { get; set; } = [];
    public int Group { get; set; }                 // the party they lead. 1 is the player's, or the raid. 0: none

    public const int Contract = 10;
    public int FightsLeft { get; set; } = Contract; // existing staff get a full term
    public bool Guest { get; set; }
    [JsonIgnore] public int Booking => Prices.OneFight(Skill);
    [JsonIgnore] public int Fee => Prices.ForLeader(Skill);
    [JsonIgnore] public int Share => Prices.ShareOf(Skill); // percent
    [JsonIgnore] public int Level => Prices.LevelAt(Xp).Level;
    [JsonIgnore] public int OpenRows => Prices.RowsOpenAt(Tree.Length).Count(at => Level >= at);

    /// <summary>Rows of talents that are open and have none chosen.</summary>
    [JsonIgnore] public int Undecided => Tree.Take(OpenRows).Count(row => !row.Any(t => Talents.Contains(t.Id)));

    /// <summary>How well they lead now, with drills and talents. This is what a fight gets.</summary>
    [JsonIgnore] public LeadSkill Leads
    {
        get
        {
            LeadSkill s = Drills.Aggregate(Skill, Drilled);
            foreach (LeadTalent t in Tree.SelectMany(row => row)) if (Talents.Contains(t.Id)) s = t.Does(s);
            return s;
        }
    }

    // ---- drills ---------------------------------------------------------------------------------------

    /// <summary>The same leader one drill later. Nothing changes where they are already about as good as drills can make them.</summary>
    private static LeadSkill Drilled(LeadSkill s, string habit) => habit switch
    {
        "attention" when s.Attention < Prices.DrillsUpTo - 0.02f => s with { Attention = MathF.Min(Prices.DrillsUpTo, s.Attention + 0.06f) },
        "late" when s.Late > 0.3f => s with { Late = MathF.Max(0.2f, s.Late - 0.2f) },
        "off" when s.Off > 0.5f => s with { Off = MathF.Max(0.4f, s.Off - 0.3f) },
        "cool" when s.Cool > 0.63f => s with { Cool = MathF.Max(0.6f, s.Cool - 0.1f) },
        _ => s,
    };

    public bool CanDrill(string habit)
    {
        LeadSkill now = Drills.Aggregate(Skill, Drilled);
        return Drills.Count < Prices.MostDrills && Drilled(now, habit) != now;
    }

    /// <summary>What they do well and badly, in the same form as a raider's sheet.</summary>
    /// <param name="guild">Where they are drilled, because prices differ.</param>
    public List<StatLine> Sheet(Guild? guild = null)
    {
        LeadSkill s = Leads;
        StatLine Line(string id, string name, Func<LeadSkill, string> value, string means, Func<LeadSkill, string> now)
        {
            var line = new StatLine(id, name, value(s), means, now(s), true);
            return CanDrill(id) ? line with { DrillPrice = guild?.DrillPrice(Drills.Count) ?? Prices.ForDrill(Drills.Count), AfterDrill = now((this with { Drills = [.. Drills, id] }).Leads) } : line;
        }
        return
        [
            Line("attention", "Attention", x => $"{MathF.Round(x.Attention * 100f)}", "How much of what happens they react to, with calls and with orders.", x => $"Reacts to about {MathF.Round(x.Attention * 100f)} of 100 things. The rest goes by, or they say something wrong."),
            Line("late", "Reactions", x => $"{S(x.Late)} s", "How long they need before they give an order.", x => $"Orders come {S(x.Late)} s later than they could."),
            Line("off", "Timing", x => $"{S(x.Off)} s", "How close their calls come to the best moment, and how exactly they place people.", x => $"Calls miss the best moment by about {S(x.Off)} s, and positions by about as many metres."),
            Line("cool", "Voice", x => $"{MathF.Round(x.Cool * 100f)}%", "How much rage their calls build up. When the raid has had enough, they have to be quiet for a while.",
                x => x.Cool < 0.95f ? $"Calm: every call costs {MathF.Round((1f - x.Cool) * 100f)}% less rage." : x.Cool > 1.05f ? $"Loud: every call costs {MathF.Round((x.Cool - 1f) * 100f)}% more rage." : "Every call costs the usual rage."),
        ];
    }

    // ---- talents --------------------------------------------------------------------------------------

    /// <summary>Three rows, open at the same levels as those of the raiders. One of each row counts.</summary>
    public static readonly LeadTalent[][] Tree =
    [
        [
            new("lead_stopwatch", "Stopwatch", "Calls miss the best moment by 40% less.", s => s with { Off = s.Off * 0.6f }),
            new("lead_tongue", "Quick Tongue", "Orders come twice as fast.", s => s with { Late = s.Late * 0.5f }),
        ],
        [
            new("lead_eyes", "Eyes Open", "No longer has a kind of trouble they never see coming.", s => s with { Blind = s.Best }),
            new("lead_lookout", "Lookout", "Reacts to one more thing out of 10.", s => s with { Attention = MathF.Max(s.Attention, MathF.Min(0.97f, s.Attention + 0.1f)) }),
        ],
        [
            new("lead_calm", "Calm Voice", "Calls cost 35% less rage.", s => s with { Cool = s.Cool * 0.65f }),
            new("lead_seen", "Seen It All", "Reacts to a little more, and is 20% faster and more exact.", s => s with { Attention = MathF.Max(s.Attention, MathF.Min(0.97f, s.Attention + 0.05f)), Late = s.Late * 0.8f, Off = s.Off * 0.8f }),
        ],
    ];

    // ---- words ----------------------------------------------------------------------------------------

    private static string S(float seconds) => seconds.ToString("0.0", CultureInfo.InvariantCulture);
    private static string Kind(CallKind k) => k switch { CallKind.Dodge => "danger on the ground", CallKind.Brace => "big hits", CallKind.Kick => "casts to interrupt", CallKind.Adds => "adds", _ => "moments to gather" };

    [JsonIgnore] public string Text
    {
        get
        {
            LeadSkill s = Leads;
            string how = s.Rating switch { < 0.4f => "Barely does anything, and some of it is wrong.", < 0.6f => "Gets the easy things right.", < 0.8f => "Leads well, with mistakes.", _ => "Hardly misses anything." };
            return $"Leads the fight for you: calls, orders and positions. {how} Has an eye for {Kind(s.Best)}{(s.Blind == s.Best ? "" : $", but hardly ever sees {Kind(s.Blind)} coming")}."
                + (s.Cool > 1.2f ? " So loud that the raid stops listening now and then." : "");
        }
    }
}

public sealed partial class Guild
{
    /// <summary>A sought-after co-leader looks for a guild until so many wins later, so that there is time to save up for them.</summary>
    private const int GoodOnesWait = 3;

    /// <summary>Everybody who was hired. They stay, with all they have learned.</summary>
    public List<CoLead> Staff { get; set; } = [];

    /// <summary>As many as there are parties, and at least two to choose from.</summary>
    [JsonIgnore] public int MostLeaders => Math.Max(2, Groups);

    /// <summary>Whoever leads for the player.</summary>
    [JsonIgnore] public CoLead? CoLeader => LeaderOf(1);

    // Saves from when there was only one.
    [JsonPropertyName("CoLeader"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public CoLead? OnlyLeader { get; set; }
    [JsonPropertyName("CoLeaderComes"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? OnlyLeaderComes { get; set; }

    /// <summary>Wins since the good one for hire came to town.</summary>
    public int GoodOneWaits { get; set; }

    /// <summary>One who is cheap and one who is good.</summary>
    public List<CoLead> LeadersForHire { get; set; } = [];

    private sealed record LeaderKind(string Temper, bool Good, float Attention, float Late, float Off, float Cool, string Past);

    private static readonly LeaderKind[] LeaderKinds =
    [
        new("Somebody's Cousin", false, 0.3f, 1.2f, 2.4f, 1.1f, "Nobody remembers whose cousin."), new("Half-Asleep Veteran", false, 0.4f, 1.3f, 0.8f, 0.7f, "They knew some of the twenty, and don't talk about it before noon."),
        new("Eager Newcomer", false, 0.5f, 0.7f, 1.8f, 1.3f, "They know the names of all twenty by heart, and say them when they are nervous."), new("Bookworm", false, 0.62f, 1.2f, 0.6f, 1f, "They have asked Command for the whole report of the twenty, and sent back corrections."),
        new("Loudmouth", true, 0.85f, 0.3f, 2.2f, 1.5f, "The Machine measured 104 decibels, and sent a card."), new("Old Captain", true, 0.78f, 0.6f, 0.9f, 0.7f, "They were asked to lead the last ride, and had a cold that day."),
        new("Tactician", true, 0.85f, 0.6f, 0.6f, 0.9f, "They already have a seating plan for the last ride."), new("Famous Raid Leader", true, 0.93f, 0.25f, 0.4f, 0.8f, "The Machine offered them more, but it never laughs at their jokes."),
    ];

    /// <summary>A new cheap one every time, and a new good one when the last has been hired or has waited long enough.</summary>
    private void LookForLeaders()
    {
        Random rng = Dice();
        if (++GoodOneWaits > GoodOnesWait) GoodOneWaits = 1;
        CoLead? waiting = GoodOneWaits == 1 ? null : LeadersForHire.Find(l => Array.Exists(LeaderKinds, k => k.Good && k.Temper == l.Temper));
        HashSet<string> taken = World.Known();
        LeadersForHire = [Somebody(false), waiting ?? Somebody(true)];

        CoLead Somebody(bool good)
        {
            float Vary(float around, float by) => around + (rng.NextSingle() - 0.5f) * by;
            LeaderKind k = rng.GetItems(LeaderKinds.Where(k => k.Good == good).ToArray(), 1)[0];
            CallKind[] calls = Enum.GetValues<CallKind>();
            rng.Shuffle(calls);
            string name = Roster.FreeName(rng, taken);
            taken.Add(name);
            return new CoLead($"lead_{name.ToLowerInvariant()}", name, k.Temper,
                new LeadSkill(Vary(k.Attention, 0.06f), Vary(k.Late, 0.2f), Vary(k.Off, 0.3f), calls[0], calls[1]) { Cool = Vary(k.Cool, 0.1f) });
        }
    }

    /// <summary>Hires a co-leader. They lead the first of the other parties that has nobody, or the player's.</summary>
    public bool HireLeader(string id, bool guest = false)
    {
        CoLead? renewal = Staff.Find(l => l.Id == id && l.FightsLeft == 0);
        if ((renewal ?? LeadersForHire.Find(l => l.Id == id)) is not CoLead who) return false;
        if (renewal is null && Staff.Count >= MostLeaders) return false;
        if (guest && (renewal is not null || CoLeader is not null)) return false;
        int cost = guest ? who.Booking : who.Fee;
        if (Gold < cost) return false;
        Gold -= cost;
        who.Guest = guest;
        who.FightsLeft = guest ? 1 : CoLead.Contract;
        if (renewal is null)
        {
            LeadersForHire.Remove(who);
            Staff.Add(who);
        }
        if (guest)
        {
            Lead(who, 1);
            Tell(NewsKind.Info, $"{who.Name} will call your next fight for {cost} gold and {who.Share}% of the winnings.");
            return true;
        }
        int free = Enumerable.Range(2, Groups - 1).FirstOrDefault(n => LeaderOf(n) is null && GroupOf(n).Any());
        if (CoLeader?.Guest != true || free > 0) Lead(who, free > 0 ? free : 1);
        Tell(NewsKind.Good, $"{who.Name} signed for {CoLead.Contract} fights. {LeaderKinds.FirstOrDefault(k => k.Temper == who.Temper)?.Past}".TrimEnd());
        return true;
    }

    /// <summary>Gives them a party to lead: 1 is the player's or the raid, 0 none. Whoever led it before is free.</summary>
    public bool Lead(CoLead who, int group)
    {
        if (who.FightsLeft == 0 || (who.Guest && group != 1) || !Staff.Contains(who) || (group != 0 && !Exists(group)) || who.Group == group) return false;
        if (group != 0 && LeaderOf(group) is CoLead before)
        {
            if (before.Guest) return false;
            before.Group = 0;
        }
        who.Group = group;
        return true;
    }

    /// <summary>For good. Nobody gets a fee back.</summary>
    public bool LetGo(CoLead who)
    {
        if (!Staff.Remove(who)) return false;
        if (who.Guest)
        {
            Gold += who.Booking;
            who.Group = 0;
            who.Guest = false;
            who.FightsLeft = CoLead.Contract;
            LeadersForHire.Add(who);
            return true;
        }
        Tell(NewsKind.Info, $"{who.Name} is let go.");
        return true;
    }

    /// <summary>Pays for a drill that makes a co-leader better at one thing: attention, late, off or cool.</summary>
    public bool DrillLeader(CoLead who, string habit)
    {
        if (who.Guest || who.FightsLeft == 0 || !Staff.Contains(who) || !who.CanDrill(habit) || Gold < DrillPrice(who.Drills.Count)) return false;
        Gold -= DrillPrice(who.Drills.Count);
        who.Drills.Add(habit);
        return true;
    }

    /// <summary>Chooses a talent instead of the other one in its row, or drops it if it was chosen. Free.</summary>
    public bool TeachLeader(CoLead who, string talent)
    {
        int row = Array.FindIndex(CoLead.Tree, r => r.Any(t => t.Id == talent));
        if (who.Guest || who.FightsLeft == 0 || !Staff.Contains(who) || row < 0 || row >= who.OpenRows) return false;
        bool had = who.Talents.Contains(talent);
        who.Talents.RemoveAll(id => CoLead.Tree[row].Any(t => t.Id == id));
        if (!had) who.Talents.Add(talent);
        return true;
    }
}
