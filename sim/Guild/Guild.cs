using System.Text.Json;
using System.Text.Json.Serialization;

namespace RaidFight.Sim;

/// <summary>A raider you employ: who they are, what they wear, and how they feel about you.</summary>
public sealed class Member
{
    public required RaiderDef Def { get; set; }
    public List<Item> Gear { get; set; } = [];
    public float Mood { get; set; } = 0.6f;       // 0..1, their morale on the night
    public float Rest { get; set; } = 1f;         // 0..1, raiding tires people out
    public int Wage { get; set; }
    public int WeeksHere { get; set; }
    public int WeeksBenched { get; set; }
    public int Kills { get; set; }
    public int Deaths { get; set; }
    public bool Leaving { get; set; }             // has given notice: gone at the end of the week unless their mood turns

    // The small guild only: see Five.cs.
    public int Xp { get; set; }
    public Dictionary<string, int> Ranks { get; set; } = []; // what their skill points went into, by spell
    public int Drills { get; set; }               // how often a drill was paid for
    public bool InParty { get; set; } = true;     // the party the player leads
    public int Group { get; set; }                // the other party they are in, 2 or more. 0: none. See Groups.cs
    public bool InRaid { get; set; }              // comes along to raids, whether or not they are in the party
    public int Outfit { get; set; } = -1;         // which look of their class they wear: 0 is the usual one. -1 until they got one

    public int Stays { get; set; }                // on the board: gone after so many wins

    public string Trait { get; set; } = "";       // see Traits.cs

    /// <summary>What the player gave the raider they made themselves, by habit. Null for everybody else. See Own.cs.</summary>
    public Dictionary<string, int>? Gifts { get; set; }
    [JsonIgnore] public bool IsOwn => Gifts is not null;

    [JsonIgnore] public string Id => Def.Id;
    [JsonIgnore] public string Name => Def.Name;
    [JsonIgnore] public Role Role => Def.Role;
    /// <summary>From gear and level: 1.05 is 5% more damage, healing and health.</summary>
    [JsonIgnore] public float Power => Loot.Power(Gear) + Prices.PowerPerLevel * (Prices.LevelAt(Xp).Level - 1);
    [JsonIgnore] public Wearer Wears => Loot.WearerOf(Def.Class, Role);
    [JsonIgnore] public MainStat Main => Loot.MainOf(Def.Class, Role);
    [JsonIgnore] public Stats Stats => Loot.Bonuses(Gear);
    [JsonIgnore] public Trait? Born => RaidFight.Sim.Trait.Get(Trait);
    /// <summary>From gear and from what they were born with.</summary>
    [JsonIgnore] public Stats AllStats => Stats + (Born?.Stats ?? default);

    public Item? Worn(Slot slot) => Gear.Find(i => i.Slot == slot);

    /// <summary>How much better this item is than what they wear. Zero or less means it is no use to them.</summary>
    public int Gain(Item item) => item.Suits(Wears) ? Loot.Gain(this, item) : 0;
    /// <summary>The average level of what they wear, with 0 for an empty place.</summary>
    [JsonIgnore] public float GearLevel => Gear.Sum(i => i.Level) / 5f;

    /// <summary>The raider as they walk into the next pull.</summary>
    public RaiderDef ForTheFight() => Def with
    {
        Morale = Math.Clamp(Mood * (0.6f + 0.4f * Rest), 0.05f, 1f),
        Power = Power * (0.94f + 0.06f * Rest),
        Stats = AllStats,
        Boons = Gear.Aggregate(Born?.Boon ?? Quirk.None, (q, i) => q | i.Boon),
        Ranks = Ranks,
    };
}

/// <summary>Another guild racing you to the same bosses.</summary>
public sealed class Rival
{
    public required string Name { get; init; }
    public required string Motto { get; init; }
    public float Skill { get; init; }
    public int Progress { get; set; }             // bosses beaten, counted through all difficulties
    public int LastKillWeek { get; set; }
}

public enum NewsKind { Info, Good, Bad, Loot, Race }
public sealed record News(int Week, NewsKind Kind, string Text);

/// <summary>A decision somebody wants from you.</summary>
public sealed record Dilemma(string Kind, string WhoId, string? OtherId, string Text, string[] Answers);

/// <summary>
/// Everything that lasts between fights. A week goes: pick a raid, pull until somebody wins or everybody is tired,
/// hand out loot, settle what people want from you, pay wages. Plain data plus rules, saved as JSON, no engine code.
/// </summary>
public sealed partial class Guild
{
    public const int PullsPerWeek = 6, MaxMembers = 48;

    /// <summary>False for a small guild that simply fights again: no weeks, wages, rest or rivals, but levels, quests and a shop. See <see cref="FoundFive"/>.</summary>
    public bool Weekly { get; set; } = true;

    public string Name { get; set; } = "";
    public int Seed { get; set; }
    public int Rolls { get; set; }                // how many random draws were seeded so far, so a loaded game goes on as it would have
    public int Week { get; set; } = 1;
    public int Gold { get; set; }
    public int Renown { get; set; }               // attracts better applicants
    public int PullsLeft { get; set; } = PullsPerWeek;
    public List<Member> Members { get; set; } = [];
    public List<Member> Applicants { get; set; } = [];
    public List<Item> Unclaimed { get; set; } = [];
    public List<Rival> Rivals { get; set; } = [];
    public List<News> Log { get; set; } = [];
    public List<Dilemma> Dilemmas { get; set; } = [];
    public int Progress { get; set; }             // bosses beaten, counted through all difficulties
    public List<string> Cleared { get; set; } = []; // this week's kills: "boss/difficulty"
    public List<string> LastRaid { get; set; } = []; // who went last time, to go again
    public Dictionary<string, int> Kills { get; set; } = [];
    public Dictionary<string, float> Best { get; set; } = []; // lowest boss health seen, for bosses not beaten yet

    private Random Dice() => new(HashCode(Seed, Rolls++));
    private static int HashCode(int a, int b) { unchecked { uint h = (uint)a * 2654435761u ^ (uint)b * 1597334677u; h ^= h >> 15; h *= 2246822519u; return (int)(h ^ h >> 13); } }

    // ---- the ladder of bosses ---------------------------------------------------------------------

    public static int Steps => Encounters.All.Length * 3;
    public static EncounterDef StepAt(int i) => Encounters.All[i % Encounters.All.Length].At((Difficulty)(i / Encounters.All.Length));
    public static int StepOf(EncounterDef e) => Array.FindIndex(Encounters.All, x => x.Id == e.Id) + Encounters.All.Length * (int)e.Difficulty;
    public static string KeyOf(EncounterDef e) => $"{e.Id}/{e.Difficulty}";
    public static string Label(EncounterDef e) => e.Difficulty == Difficulty.Normal ? e.Name : $"{e.Name} ({e.Difficulty})";

    /// <summary>Everything beaten so far, and the one after that.</summary>
    public bool Unlocked(EncounterDef e) => StepOf(e) <= Progress;
    public bool OnFarm(EncounterDef e) => StepOf(e) < Progress;
    public bool ClearedThisWeek(EncounterDef e) => Cleared.Contains(KeyOf(e));

    // ---- founding ---------------------------------------------------------------------------------

    private static readonly (string Name, string Motto, float Skill)[] RivalGuilds =
    [
        ("Method Acting", "Dying is just part of the role", 0.92f), ("Echo Chamber", "We agree with us", 0.84f), ("Wipe Club", "First rule: do not talk about pull 300", 0.7f),
        ("Loot Goblins Anonymous", "Need. Always need.", 0.62f), ("Casual Fridays", "Two nights a week, both of them Friday", 0.5f), ("The Afkalypse", "brb", 0.38f), ("Bench Warmers", "Put us in, coach", 0.3f),
    ];

    public static Guild Found(string name, int seed)
    {
        var g = new Guild { Name = name, Seed = seed, Gold = 900 };
        foreach (RaiderDef r in Roster.Starting) g.Members.Add(Hire(r with { Morale = 0.6f }));
        var taken = g.Members.Select(m => m.Name).ToHashSet();
        foreach (Role role in new[] { Role.Tank, Role.Healer, Role.Melee, Role.Ranged, Role.Ranged })
            g.Members.Add(Hire(Roster.Stranger(g.Dice(), role, 0f, taken)));
        g.RebuildBonds();
        foreach (var (n, motto, skill) in RivalGuilds) g.Rivals.Add(new Rival { Name = n, Motto = motto, Skill = skill });
        g.FindApplicants();
        g.Tell(NewsKind.Info, $"{name} is founded. Ten raiders, one borrowed banner, and a gate full of cinders to walk into.");
        return g;
    }

    /// <summary>The five familiar faces, an empty chest, a few coins and three quests.</summary>
    public static Guild FoundFive(string name, int seed)
    {
        var g = new Guild { Name = name, Seed = seed, Weekly = false, Version = Newest, Gold = Prices.Start };
        g.MeetTheFive();
        g.FillThePool();
        g.OpenTown();
        g.MeetTheRival();
        g.Tell(NewsKind.Info, $"{name} is founded. Five raiders and an empty chest.");
        return g;
    }

    /// <summary>
    /// Brings saved raiders up to date with <see cref="Roster.Starting"/> and the classes, so that a save survives when those
    /// change. Gear, mood, friendships and what they learned stay. Gear they can no longer wear goes into the chest, and so does
    /// everything of raiders whose class is gone.
    /// </summary>
    private void MeetTheFive()
    {
        List<Member> before = Members;
        if (before.Count == 0)
        {
            Members = [.. Roster.Starting.Select(r => Hire(r with { Morale = 0.6f, Talents = [] }))]; // they earn those
            RebuildBonds();
            return;
        }
        Members = [];
        foreach (Member m in before)
        {
            if (!BringUpToDate(m)) { Unclaimed.AddRange(m.Gear); continue; }
            Unclaimed.AddRange(m.Gear.Where(i => !i.Suits(m.Wears)));
            m.Gear.RemoveAll(i => !i.Suits(m.Wears));
            Members.Add(m);
        }
    }

    /// <summary>What their class can do today. False if it is gone.</summary>
    private bool BringUpToDate(Member m)
    {
        RaiderDef now = Array.Find(Roster.Starting, r => r.Id == m.Id) ?? m.Def;
        ClassDef? cls = Classes.All.Concat(Drafts.All).FirstOrDefault(c => c.Id == now.Class);
        if (cls is null && m.IsOwn) // they never leave, so they learn something else
        {
            cls = Classes.All.First(c => c.Role == now.Role);
            now = now with { Class = cls.Id, MaxHp = cls.MaxHp };
        }
        if (cls is null) return false;
        string[] known = [.. cls.Tree.Take(OpenRows(m, cls)).SelectMany(row => row).Select(t => t.Id)];
        m.Def = now with { Role = cls.Role, Personality = m.Def.Personality.Complete ? m.Def.Personality : Roster.Completed(m.Def), Bonds = m.Def.Bonds, Talents = [.. m.Def.Talents.Where(known.Contains)] };
        LearnTheGiven(m);
        DropForgottenRanks(m);
        return true;
    }

    private static Member Hire(RaiderDef d) => new() { Def = d, Mood = Math.Clamp(d.Morale + 0.05f, 0.3f, 0.9f), Wage = WageFor(d) };

    /// <summary>Good players know what they are worth.</summary>
    private static int WageFor(RaiderDef d) => (int)(12 + 22 * MathF.Pow(Rating(d), 2f));

    /// <summary>How well somebody plays, 0..1. Greed cuts both ways, so it is left out.</summary>
    public static float Rating(RaiderDef d) => d.Personality is var p
        ? Math.Clamp(p.Rotation * 0.35f + p.Footwork * 0.25f + p.Awareness * 0.2f + p.Composure * 0.08f + p.Discipline * 0.12f, 0f, 1f) : 0f;

    /// <summary>The same as a word: 0 weak, 1 solid, 2 a star.</summary>
    public static int TierOf(RaiderDef d) => Rating(d) switch { < 0.5f => 0, < 0.7f => 1, _ => 2 };
    public static readonly string[] Tiers = ["Weak", "Solid", "Star"];

    public Member? Find(string? id) => Members.Find(m => m.Id == id);
    private void Tell(NewsKind kind, string text) { Log.Insert(0, new News(Week, kind, text)); if (Log.Count > 60) Log.RemoveAt(60); }

    // ---- people ------------------------------------------------------------------------------------

    public float Bond(string a, string b) => Find(a)?.Def.Bonds.FirstOrDefault(x => x.OtherId == b).Value ?? 0f;

    private void SetBond(string a, string b, float value)
    {
        value = Math.Clamp(value, -1f, 1f);
        foreach ((string from, string to) in new[] { (a, b), (b, a) })
        {
            if (Find(from) is not Member m) continue;
            List<Bond> bonds = m.Def.Bonds.Where(x => x.OtherId != to).ToList();
            if (MathF.Abs(value) > 0.08f) bonds.Add(new Bond(to, value));
            m.Def = m.Def with { Bonds = bonds };
        }
    }

    /// <summary>Makes every bond mutual, and gives people without any a first opinion of somebody.</summary>
    private void RebuildBonds()
    {
        foreach (Member m in Members.ToArray())
            foreach (Bond b in m.Def.Bonds.ToArray()) SetBond(m.Id, b.OtherId, b.Value);
        foreach (Member m in Members) if (m.Def.Bonds.Count == 0) Meet(m);
    }

    private void Meet(Member m)
    {
        Random rng = Dice();
        Member[] others = Members.Where(o => o != m).ToArray();
        if (others.Length == 0) return;
        rng.Shuffle(others);
        SetBond(m.Id, others[0].Id, 0.35f + rng.NextSingle() * 0.4f);
        if (others.Length > 1 && rng.NextDouble() < 0.6) SetBond(m.Id, others[1].Id, -0.35f - rng.NextSingle() * 0.4f);
    }

    /// <summary>Changes a mood by an event. Calm people shrug more off, and happy ones are hard to make happier.</summary>
    private static void Cheer(Member m, float by) =>
        m.Mood = Math.Clamp(m.Mood + (by < 0 ? by * (1.35f - 0.7f * m.Def.Personality.Composure) : by * (1.25f - m.Mood)), 0f, 1f);

    public int FeeFor(Member applicant) => applicant.Wage * 8;

    public bool CanSign(Member applicant) => Gold >= FeeFor(applicant) && Members.Count < MaxMembers;

    public bool Sign(Member applicant)
    {
        if (!CanSign(applicant) || !Applicants.Remove(applicant)) return false;
        Gold -= FeeFor(applicant);
        Members.Add(applicant);
        Meet(applicant);
        Tell(NewsKind.Good, $"{applicant.Name} joins as {Classes.Get(applicant.Def.Class).Name.ToLowerInvariant()}.");
        return true;
    }

    public void Dismiss(Member m)
    {
        if (!Members.Remove(m)) return;
        foreach (Bond b in m.Def.Bonds)
            if (Find(b.OtherId) is Member o) { Cheer(o, b.Value > 0 ? -0.18f * b.Value : 0.1f); o.Def = o.Def with { Bonds = o.Def.Bonds.Where(x => x.OtherId != m.Id).ToList() }; }
        Dilemmas.RemoveAll(d => d.WhoId == m.Id || d.OtherId == m.Id);
        Tell(NewsKind.Info, $"{m.Name} is let go.");
    }

    public void Learn(Member m, int row, string talent)
    {
        if (row >= OpenRows(m)) return;
        TalentDef[] options = Classes.Get(m.Def.Class).Tree[row];
        if (options.Length == 1 && !Weekly) return; // nothing to choose: they know it anyway
        List<string> kept = m.Def.Talents.Where(t => options.All(o => o.Id != t)).ToList();
        if (!m.Def.Talents.Contains(talent)) kept.Add(talent);
        m.Def = m.Def with { Talents = kept };
        DropForgottenRanks(m);
    }

    private void FindApplicants()
    {
        Applicants.Clear();
        Random rng = Dice();
        var taken = Members.Select(m => m.Name).ToHashSet();
        float skill = Math.Clamp(Renown / 900f, 0f, 1f) * 0.22f;
        // people apply for what a guild obviously lacks
        for (int i = 0; i < 6 + Math.Min(6, Renown / 120); i++)
        {
            Role role = i == 0 ? Scarcest() : (Role)rng.Next(4);
            RaiderDef d = Roster.Stranger(rng, role, skill + (rng.NextSingle() - 0.5f) * 0.3f, taken);
            Member m = Hire(d);
            int level = Loot.LevelOf(StepAt(Math.Min(Progress, Steps - 1))) - 2;
            if (Progress > 1) foreach (Slot slot in Enum.GetValues<Slot>())
                if (slot != Slot.Trinket && rng.NextDouble() < 0.75) m.Gear.Add(new Item($"start{rng.NextInt64():x}", OldGear[(int)slot], slot, Quality.Common, Math.Max(1, level - rng.Next(2)), m.Main) { From = "Brought along", Kind = slot == Slot.Weapon ? m.Wears.Weapon : WeaponKind.None });
            Applicants.Add(m);
        }
    }

    private static readonly string[] OldGear = ["Trusty Old Weapon", "Hand-Me-Down Jerkin", "Patched Trousers", "Curtain Ring"];

    /// <summary>What the guild has too few of.</summary>
    public Role Scarcest()
    {
        float Share(Role r, float ideal) => Members.Count(m => m.Role == r) / (ideal * Math.Max(1, Members.Count));
        return new[] { (Role.Tank, 0.12f), (Role.Healer, 0.22f), (Role.Melee, 0.24f), (Role.Ranged, 0.42f) }.MinBy(x => Share(x.Item1, x.Item2)).Item1;
    }

    // ---- saving --------------------------------------------------------------------------------------

    public string Save() => JsonSerializer.Serialize(this, GuildJson.Default.Guild);
    public static Guild Load(string json)
    {
        json = json.Replace("\"Bonus\":\"Toughness\"", "\"Bonus\":\"Stamina\""); // what it was called in older saves
        Guild g = JsonSerializer.Deserialize(json, GuildJson.Default.Guild) ?? throw new InvalidDataException("Empty save.");
        if (!g.Weekly) g.RenewTheWorld();
        return g;
    }
}

/// <summary>Written at build time, so saving also works where code cannot be generated at run time.</summary>
[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(Guild))]
internal sealed partial class GuildJson : JsonSerializerContext;
