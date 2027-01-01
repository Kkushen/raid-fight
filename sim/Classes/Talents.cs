namespace RaidFight.Sim;

/// <summary>Talent effects that are habits or reflexes rather than changes to one spell.</summary>
[Flags]
public enum Quirk
{
    None = 0,
    CheatDeath = 1 << 0,       // once per fight a killing blow leaves them at 25%
    Vampiric = 1 << 1,         // 12% of damage dealt comes back as health
    QuickKick = 1 << 3,        // interrupts twice as often, from afar, and watches for casts unasked
    HealingDefense = 1 << 5,   // their defensive heals them for 35%
    Overflow = 1 << 6,         // healing past full becomes a shield
    Fleet = 1 << 8,            // runs 20% faster
    Unshaken = 1 << 9,         // stress never climbs past 30%
    KillRush = 1 << 10,        // an enemy's death readies all their cooldowns
    Swift = 1 << 14,            // 15% faster on foot
    PurifyingLight = 1 << 16,
    NaturalRemedy = 1 << 17,
    QuickCleanse = 1 << 18,
    CleansingTide = 1 << 19,
    Steady = 1 << 15,           // a quarter less stress gained
    QuickDefense = 1 << 13,    // defensive is ready again in half the time
}

/// <summary>One thing a talent does. New kinds of change only need a new subclass.</summary>
public abstract record Perk
{
    internal virtual void Shape(List<SpellDef> kit) { }
    internal virtual Quirk Grants => Quirk.None;
}

/// <summary>Reworks a spell already in the kit.</summary>
public sealed record Tweak(string SpellId, Func<SpellDef, SpellDef> Change) : Perk
{
    internal override void Shape(List<SpellDef> kit)
    {
        int i = kit.FindIndex(s => s.Id == SpellId);
        if (i >= 0) kit[i] = Change(kit[i]);
    }
}

/// <summary>Adds a spell, in front of the one named (or in front of everything).</summary>
public sealed record Learn(SpellDef Spell, string? Before = null) : Perk
{
    internal override void Shape(List<SpellDef> kit)
    {
        int i = Before is null ? 0 : kit.FindIndex(s => s.Id == Before);
        kit.Insert(Math.Max(0, i), Spell);
    }
}

/// <summary>Plain numbers that are always on.</summary>
public sealed record Gain : Perk
{
    public float Damage { get; init; } = 1f;
    public float CritDamage { get; init; } = Skills.CritMultiplier;
    public float Healing { get; init; } = 1f;
    public float Taken { get; init; } = 1f;      // of a hit, what is left
    public float Speed { get; init; } = 1f;
    public float Fuel { get; init; }             // more of what they pay with, every second
    public float Rage { get; init; }             // more for every hit they take

    internal Gain With(Gain o) => new()
    {
        CritDamage = MathF.Max(CritDamage, o.CritDamage),
        Damage = Damage * o.Damage, Healing = Healing * o.Healing, Taken = Taken * o.Taken, Speed = Speed * o.Speed, Fuel = Fuel + o.Fuel, Rage = Rage + o.Rage,
    };
}

public sealed record Habit(Quirk Quirk) : Perk
{
    internal override Quirk Grants => Quirk;
}

public sealed record TalentDef(string Id, string Name, string Text, params Perk[] Perks);

public static class Talents
{
    /// <summary>A class kit with the chosen talents applied. Unknown ids, and ids of other classes, are errors.</summary>
    public static (SpellDef[] Kit, Quirk Quirks) Apply(ClassDef cls, IReadOnlyList<string> chosen)
    {
        if (chosen.Count == 0) return (cls.Kit, cls.Quirks);
        var kit = new List<SpellDef>(cls.Kit);
        Quirk quirks = cls.Quirks;
        Perk[] perks = [.. chosen.SelectMany(id => cls.Talent(id).Perks).OrderBy(p => p is not Learn)]; // first the new spells, so that others can change them
        foreach (Perk perk in perks)
        {
            perk.Shape(kit);
            quirks |= perk.Grants;
        }
        return (kit.ToArray(), quirks);
    }

    internal static Gain Gains(ClassDef cls, IReadOnlyList<string> chosen) =>
        chosen.SelectMany(id => cls.Talent(id).Perks).OfType<Gain>().Aggregate(new Gain(), (a, b) => a.With(b));
}
