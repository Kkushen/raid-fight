using System.Numerics;
using RaidFight.Sim;

namespace Tests;

/// <summary>Shared ways to set up and run fights.</summary>
internal static class Sim
{
    public static readonly int[] Sizes = [5, 10, 20, 40], Balanced = [5, 10, 20]; // raids stop at 20 for now
    public static readonly Personality Sharp = new(0.95f, 0.1f, 0.95f, 0.95f), Sloppy = new(0.1f, 0.95f, 0.1f, 0.2f), Average = new(0.6f, 0.4f, 0.6f, 0.6f);

    public static IEnumerable<object[]> Bosses => Encounters.All.Select(e => new object[] { e.Id });

    public static Fight Run(Fight f, Action<Fight>? each = null, float until = 500f)
    {
        while (!f.Over && f.Time < until) { f.Step(); each?.Invoke(f); }
        return f;
    }

    /// <summary>A healer, "protector", who does nothing but shield whoever is in danger.</summary>
    public static void AddProtector() => Classes.Add(new("protector", "Protector", Role.Healer, 100f, "",
        [new("cover", "Cover", School.Holy, 0f, 20f, 30f) { IsHeal = true, Use = Use.Rescue, Aura = new("cover", "Cover", School.Holy, 6f) { DamageTaken = 0.5f } }], []));

    /// <summary>A boss that only does what the test asks. It hardly scratches anybody by itself.</summary>
    public static EncounterDef Boss(params BossAbility[] abilities) => Boss(1e6f, abilities);

    public static EncounterDef Boss(float health, params BossAbility[] abilities) =>
        new("test", "Test", "", "", new EnemyDef("test", "Test", "", health) { Reach = 4f, MeleeDamage = 1f, Abilities = abilities })
        { EnrageAt = 1e6f, Tuning = Enumerable.Repeat(new SizeTuning(1f, 1f, 1f, 1f), 4).ToArray() };

    /// <summary>Casts once, a second into the fight.</summary>
    public static BossAbility Once(Piece piece, TargetRule target = TargetRule.None, bool interruptible = false) =>
        new(new SpellDef("test_cast", "Test Cast", School.Arcane, interruptible ? 3f : 0.5f) { Interruptible = interruptible }, 1f, 1e6f) { Target = target, OnFinish = [piece] };

    public static RaiderDef[] Raid(int size, Personality p, int seed = 1) =>
        Roster.Generate(seed, size).Select(r => r with { Personality = p, Talents = [], Bonds = [] }).ToArray();

    public static Raider Get(this Fight f, string id) => (Raider)f.Find(id)!;

    /// <summary>Everything observable about a fight, boiled down for comparing two runs.</summary>
    public static int Fingerprint(Fight f, float until = 500f)
    {
        var hash = new HashCode();
        Run(f, x =>
        {
            foreach (FightEvent e in x.Events) if (e.Kind is not (EventKind.Callout or EventKind.Social)) hash.Add(e);
            foreach (Raider r in x.Raiders) hash.Add(r.Pos);
        }, until);
        return hash.ToHashCode();
    }
}
