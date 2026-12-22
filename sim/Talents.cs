namespace RaidFight.Sim;

/// <summary>Talent effects that are habits or reflexes rather than changes to one spell.</summary>
[Flags]
public enum Quirk
{
    None = 0,
    CheatDeath = 1 << 0,       // once per fight a killing blow leaves them at 25%
    Vampiric = 1 << 1,         // 12% of damage dealt comes back as health
    Epidemic = 1 << 2,         // when an enemy dies, their dots jump to the nearest other enemy
    QuickKick = 1 << 3,        // interrupts twice as often, from afar, and watches for casts unasked
    SharedDefense = 1 << 4,    // their defensive also covers everybody within 8 metres
    HealingDefense = 1 << 5,   // their defensive heals them for 35%
    Overflow = 1 << 6,         // healing past full becomes a shield
    Sweeping = 1 << 7,         // single hits splash half onto another enemy close by
    Fleet = 1 << 8,            // runs 30% faster
    Unshaken = 1 << 9,         // stress never climbs past 30%
    KillRush = 1 << 10,        // an enemy's death readies all their cooldowns
    Martyr = 1 << 11,          // their death heals everybody else for 30%
    Avenger = 1 << 12,         // any raider's death sends them into a rage
    QuickDefense = 1 << 13,    // defensive is ready again in half the time
    Bodyguard = 1 << 14,       // takes a quarter of the damage aimed at the most hurt raider beside them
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
        if (chosen.Count == 0) return (cls.Kit, Quirk.None);
        var kit = new List<SpellDef>(cls.Kit);
        var quirks = Quirk.None;
        foreach (string id in chosen)
        {
            foreach (Perk perk in cls.Talent(id).Perks)
            {
                perk.Shape(kit);
                quirks |= perk.Grants;
            }
        }
        return (kit.ToArray(), quirks);
    }
}
