using System.Text.Json.Serialization;

namespace RaidFight.Sim;

/// <summary>
/// The one raider the player makes: name, class, look, trait, and how they start out. They begin worse than the others and learn from every
/// fight they are in, which nobody else does without drills. They never leave. Whether they become the best one is up to the player.
/// </summary>
public sealed partial class Guild
{
    public const int GiftPoints = 8, MostGifts = 4, LongestName = 12;
    public const string OwnId = "own";

    private const float StartsAt = 0.3f, GiftGives = 0.05f; // of a habit, 0..1

    /// <summary>What the points can go into, in the order of the sheet.</summary>
    public static readonly string[] GiftHabits = ["rotation", "footwork", "awareness", "discipline", "composure"];

    [JsonIgnore] public Member? Own => Members.Find(m => m.IsOwn);

    /// <summary>The unchanged founding roster, before anyone has taken part in a fight.</summary>
    [JsonIgnore] public bool OpeningParty => Rounds.Count == 0 && Kills.Count == 0 && Members.Count == PartySize && Members.All(m => Roster.Starting.Any(r => r.Id == m.Id));

    // Six station markers and a welcome. Older guilds have already toured the hall.
    public int HallTour { get; set; }
    public bool VisitStation(int station)
    {
        if (station is < 0 or > 6 || (HallTour & (1 << station)) == 0) return false;
        HallTour &= ~(1 << station);
        return true;
    }

    public bool Drafting { get; set; }

    // Zero starts a draft. Each bit then selects one volunteer in the saved member order.
    public bool Draft(int picks)
    {
        if (picks == 0)
        {
            if (!OpeningParty || Members.Any(m => m.Gear.Count != 0 || m.Xp != 0)) return false;
            Random rng = Dice();
            HashSet<string> taken = Known();
            Members.Clear();
            foreach (Role role in Enum.GetValues<Role>())
            {
                ClassDef[] choices = [.. Classes.All.Where(c => c.Role == role)];
                rng.Shuffle(choices);
                int count = role is Role.Tank or Role.Healer ? 2 : 3;
                for (int i = 0; i < count; i++)
                {
                    Member m = Hire(Roster.Newcomer(rng, choices[i % choices.Length], taken));
                    m.InParty = false;
                    LearnTheGiven(m);
                    Members.Add(m);
                }
            }
            HandOutTraits();
            HandOutOutfits();
            HallTour = 127;
            Drafting = true;
            return true;
        }
        if (!Drafting || picks < 0 || picks >> Members.Count != 0) return false;
        List<Member> team = [.. Members.Where((_, i) => (picks & (1 << i)) != 0)];
        if (team.Count != PartySize || team.Count(m => m.Role == Role.Tank) != 1 || team.Count(m => m.Role == Role.Healer) != 1) return false;
        Members = team;
        foreach (Member m in Members) m.InParty = true;
        Drafting = false;
        RebuildBonds();
        Restock();
        return true;
    }

    /// <summary>Traits that would do something for this class.</summary>
    public static Trait[] TraitsFor(ClassDef cls) => [.. Trait.All.Where(t => t.Suits(Newborn(cls, "", "", new()).Def))];

    /// <summary>The raider as they would start out. They belong to no guild yet.</summary>
    public static Member Newborn(ClassDef cls, string name, string trait, Dictionary<string, int> gifts)
    {
        float Start(string habit) => StartsAt + GiftGives * gifts.GetValueOrDefault(habit);
        var habits = new Personality(Start("awareness"), 0.5f, Start("composure"), Start("discipline")) { Rotation = Start("rotation"), Footwork = Start("footwork") };
        Member m = Hire(new RaiderDef(OwnId, name, cls.Id, cls.Role, cls.MaxHp, habits) { Temper = "Newcomer", Morale = 0.75f });
        (m.Trait, m.Gifts, m.InParty) = (trait, gifts, false);
        return m;
    }

    /// <summary>The name as it will be written: no spaces around it, and a capital first.</summary>
    private static string Tidy(string name) => name.Trim() is { Length: > 0 } s ? char.ToUpperInvariant(s[0]) + s[1..] : "";

    /// <summary>Why nobody of this name and look can join, or empty.</summary>
    public string OwnProblem(string name, string cls, int outfit, bool beforeRecruits = false)
    {
        name = Tidy(name);
        bool Same(string other) => string.Equals(other, name, StringComparison.OrdinalIgnoreCase);
        // Strangers nobody has met yet do not count: they make room for the name.
        IEnumerable<string> known = [.. Everybody().Except(Pool).Select(m => m.Name), .. Roster.Starting.Select(r => r.Name), .. BossNames,
            .. new[] { this, Rival }.OfType<Guild>().SelectMany(g => g.LeadersForHire.Concat(g.Staff)).Select(l => l.Name)];
        return _host is not null ? "This guild cannot have one."
            : Own is not null ? "There can only be one."
            : name.Length < 2 ? "They need a name."
            : name.Length > LongestName ? $"A name has at most {LongestName} letters."
            : !name.All(c => char.IsLetter(c) || c is '-' or '\'') ? "Only letters, please."
            : known.Any(Same) ? $"There is a {name} already."
            : !(beforeRecruits && OpeningParty) && Members.Any(m => m.Def.Class == cls && m.Outfit == outfit) ? "Somebody in the guild looks like that already."
            : "";
    }

    /// <summary>
    /// They join, on the bench if the party is full, and as far as whoever knows least in the guild. False if there is a problem with them.
    /// </summary>
    /// <param name="gifts">All of <see cref="GiftPoints"/>, at most <see cref="MostGifts"/> on one of <see cref="GiftHabits"/>.</param>
    public bool MakeOwn(string name, string cls, string trait, int outfit, Dictionary<string, int> gifts, bool beforeRecruits = false)
    {
        ClassDef of = Array.Find(Classes.All, c => c.Id == cls) ?? throw new ArgumentException($"There is no class \"{cls}\".");
        if (!TraitsFor(of).Any(t => t.Id == trait)) throw new ArgumentException($"\"{trait}\" is no trait for a {of.Name}.");
        ArgumentOutOfRangeException.ThrowIfNegative(outfit);
        if (gifts.Any(g => !GiftHabits.Contains(g.Key) || g.Value is < 0 or > MostGifts) || gifts.Values.Sum() != GiftPoints)
            throw new ArgumentException($"There are {GiftPoints} points to spend, and at most {MostGifts} on one habit.");
        if (Drafting) return false;
        bool replace = beforeRecruits && OpeningParty;
        if (OwnProblem(name, cls, outfit, replace) != "") return false;

        Settled();
        Member m = Newborn(of, Tidy(name), trait, new(gifts));
        Pool.RemoveAll(o => string.Equals(o.Name, m.Name, StringComparison.OrdinalIgnoreCase));
        m.Outfit = outfit;
        m.Xp = Prices.XpAt(Members.Min(LevelOf));
        LearnTheGiven(m);
        (m.InParty, m.InRaid) = (Party.Count() < PartySize && HasPartySlot(m.Role), Raid.Count() < RaidSize);
        Members.Add(m);
        if (replace) ReplaceOpeningFive(m);
        else Meet(m);
        HandOutOutfits(); // a recruit who looks the same changes
        Tell(NewsKind.Good, $"You stop at the last name on the roll. {m.Name}. Your child has already signed the waiver and left you the box marked 'Parent or guardian'.");
        return true;
    }

    /// <summary>The new guild meets its own raider before the first five recruits are drawn.</summary>
    private bool ReplaceOpeningFive(Member own)
    {
        Member[] old = [.. Members.Where(m => m != own)];
        if (Rounds.Count != 0 || Kills.Count != 0 || old.Length != PartySize || old.Any(m => !Roster.Starting.Any(r => r.Id == m.Id))) return false;

        Members.RemoveAll(old.Contains);
        Random rng = Dice();
        HashSet<string> taken = Known();
        Role extra = rng.Next(2) == 0 ? Role.Melee : Role.Ranged;
        foreach (Role role in new[] { Role.Tank, Role.Healer, Role.Melee, Role.Ranged, extra })
        {
            ClassDef[] classes = [.. Classes.All.Where(c => c.Role == role)];
            ClassDef cls = classes[rng.Next(classes.Length)];
            Member recruit = Hire(Roster.Newcomer(rng, cls, taken));
            recruit.Xp = own.Xp;
            recruit.InParty = true;
            LearnTheGiven(recruit);
            Members.Insert(Members.Count - 1, recruit); // keep the founding party together before the bench
        }

        foreach (Member member in Members) member.Def = member.Def with { Bonds = [] };
        RebuildBonds();
        HandOutTraits();
        Restock(); // the merchant had packed for the original five
        return true;
    }

    private const float LearnsFromWinning = 0.028f, LearnsFromLosing = 0.014f, OwnLimit = 0.97f;

    /// <summary>One fight later. What they were given points for comes easier to them, for good.</summary>
    /// <param name="left">Of the boss, 0..1. Walking out at once teaches nothing.</param>
    private static void GrowUp(Member m, float left, Random rng)
    {
        Personality p = m.Def.Personality;
        float by = 0.6f * (left <= 0f ? LearnsFromWinning : LearnsFromLosing * (1f - left));
        float Grow(string habit, float v) => Math.Max(v, Math.Min(OwnLimit, v + by * (0.76f + 0.15f * m.Gifts!.GetValueOrDefault(habit)) * (1f - v) * (0.5f + rng.NextSingle())));
        m.Def = m.Def with
        {
            Personality = p with
            {
                Rotation = Grow("rotation", p.Rotation), Footwork = Grow("footwork", p.Footwork), Awareness = Grow("awareness", p.Awareness),
                Discipline = Grow("discipline", p.Discipline), Composure = Grow("composure", p.Composure),
            },
        };
    }
}
