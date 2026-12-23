namespace RaidFight.Sim;

/// <summary>One thing that sets a raider apart from others of their class, for good. Shows in the fight or in how they learn.</summary>
public sealed record Trait(string Id, string Name, string Text)
{
    public Quirk Boon { get; init; }
    public Stats Stats { get; init; }
    public float Learns { get; init; } = 1f;      // times the experience

    public static readonly Trait[] All =
    [
        new("sharp", "Sharp Eyes", "4% more crit.") { Stats = new(4, 0, 0) },
        new("tough", "Thick Skin", "Takes 3% less damage.") { Stats = new(0, 3, 0) },
        new("feet", "Quick Feet", "Runs 30% faster.") { Boon = Quirk.Fleet },
        new("calm", "Nerves of Rope", "Stress never climbs past 30%.") { Boon = Quirk.Unshaken },
        new("kick", "Fast Kick", "Interrupts twice as often, from afar, and watches for casts unasked.") { Boon = Quirk.QuickKick },
        new("wind", "Second Wind", "Their defensive also heals them for 35% of their health.") { Boon = Quirk.HealingDefense },
        new("ready", "Always Ready", "Their defensive is ready again in half the time.") { Boon = Quirk.QuickDefense },
        new("learner", "Fast Learner", "Gets a quarter more experience.") { Learns = 1.25f },
    ];

    public static Trait? Get(string id) => Array.Find(All, t => t.Id == id);

    /// <summary>Whether it would change anything for them.</summary>
    internal bool Suits(RaiderDef d) =>
        !(Boon == Quirk.QuickKick && d.Role == Role.Healer) && !(Boon != Quirk.None && Classes.Get(d.Class).Quirks.HasFlag(Boon)) && !(Boon == Quirk.Unshaken && d.Personality.Composure > 0.7f);

    /// <summary>What the first five have always been like.</summary>
    internal static string? Of(string raiderId) => raiderId switch { "varedan" => "tough", "mythmaster" => "learner", "wurstbrot" => "wind", "cruella" => "sharp", "yolofant" => "feet", _ => null };
}
