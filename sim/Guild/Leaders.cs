using System.Globalization;
using System.Text.Json.Serialization;

namespace RaidFight.Sim;

/// <summary>Somebody who can be hired to make calls next to the player. They want a fee once, and a share of the gold of every win.</summary>
public sealed record CoLead(string Id, string Name, string Temper, LeadSkill Skill)
{
    [JsonIgnore] public int Fee => Prices.ForLeader(Skill);
    [JsonIgnore] public int Share => Prices.ShareOf(Skill); // percent

    [JsonIgnore] public string Text
    {
        get
        {
            static string S(float seconds) => seconds.ToString("0.0", CultureInfo.InvariantCulture);
            static string Kind(CallKind k) => k switch { CallKind.Dodge => "danger on the ground", CallKind.Brace => "big hits", CallKind.Kick => "casts to interrupt", CallKind.Adds => "adds", _ => "moments to gather" };
            return $"Notices about {MathF.Round(Skill.Attention * 10f)} of 10 things and calls them about {S(Skill.Off)} s off the best moment. Gives orders {S(Skill.Late)} s late. "
                + $"Has an eye for {Kind(Skill.Best)}, but hardly ever sees {Kind(Skill.Blind)} coming.";
        }
    }
}

public sealed partial class Guild
{
    private const int LeadersLooking = 2;

    public CoLead? CoLeader { get; set; }
    public bool CoLeaderComes { get; set; } = true;
    public List<CoLead> LeadersForHire { get; set; } = [];

    private static readonly (string Temper, float Attention, float Late, float Off)[] LeaderKinds =
    [
        ("Old Captain", 0.75f, 0.6f, 1f), ("Tactician", 0.85f, 0.8f, 0.6f), ("Loudmouth", 0.9f, 0.3f, 2.6f), ("Bookworm", 0.7f, 1.3f, 0.5f),
        ("Eager Newcomer", 0.5f, 0.8f, 1.8f), ("Half-Asleep Veteran", 0.45f, 1.2f, 0.6f), ("Somebody's Cousin", 0.35f, 1.1f, 2.2f),
    ];

    private void LookForLeaders()
    {
        Random rng = Dice();
        HashSet<string> taken = [.. Members.Concat(Applicants).Select(m => m.Name), CoLeader?.Name ?? "", .. BossNames];
        var kinds = LeaderKinds.ToArray();
        rng.Shuffle(kinds);
        LeadersForHire = [.. kinds.Take(LeadersLooking).Select(k =>
        {
            float Vary(float around, float by) => around + (rng.NextSingle() - 0.5f) * by;
            CallKind[] calls = Enum.GetValues<CallKind>();
            rng.Shuffle(calls);
            string name = Roster.FreeName(rng, taken);
            return new CoLead($"lead_{name.ToLowerInvariant()}", name, k.Temper, new LeadSkill(Vary(k.Attention, 0.1f), Vary(k.Late, 0.3f), Vary(k.Off, 0.4f), calls[0], calls[1]));
        })];
    }

    /// <summary>Hires a co-leader. Whoever led before goes, without their fee.</summary>
    public bool HireLeader(string id)
    {
        if (LeadersForHire.Find(l => l.Id == id) is not CoLead who || Gold < who.Fee) return false;
        Gold -= who.Fee;
        LeadersForHire.Remove(who);
        (CoLeader, CoLeaderComes) = (who, true);
        Tell(NewsKind.Good, $"{who.Name} will lead next to you.");
        return true;
    }
}
