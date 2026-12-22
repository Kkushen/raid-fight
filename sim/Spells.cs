namespace RaidFight.Sim;

public enum School { Physical, Fire, Frost, Holy, Nature, Shadow, Storm, Arcane }

/// <summary>Who a spell lands on once it goes off.</summary>
public enum Aim
{
    One,    // the target
    Self,   // the caster
    Blast,  // every enemy within Radius of the target
    Chain,  // the target, then the nearest others within Radius, up to Targets
    Group,  // the Targets most hurt raiders within Range
}

/// <summary>When a raider wants to press a spell. Kits are ordered: the first spell that wants pressing wins.</summary>
public enum Use
{
    Always,      // filler, or simply whenever it is ready
    Missing,     // the target does not carry its aura (dots)
    Crowd,       // at least Crowd enemies would be hit
    Execute,     // the target is nearly dead
    LooseAdd,    // an add is chewing on somebody who is not a tank
    UnderAttack, // an enemy is hitting the caster
    SelfHurt,    // the caster is below 60%
    Critical,    // heal: somebody is about to die
    Hurt,        // heal: somebody is missing a fair chunk
    Scratched,   // heal: somebody lacks its aura and is not full
    TankUpkeep,  // heal: the tank does not carry its aura
    Wounds,      // heal: at least Crowd raiders are hurt
    Rescue,      // a protective cooldown for somebody else in mortal danger
}

/// <summary>What a boss cast means to the people it is aimed at.</summary>
public enum Danger { None, TankHit, RaidHit }

/// <summary>A lasting effect on a unit: a dot, a hot, a shield, a buff, a mark. Multipliers apply once per stack.</summary>
public sealed record AuraDef(string Id, string Name, School School, float Duration)
{
    public bool Harmful { get; init; }
    public int MaxStacks { get; init; } = 1;
    public float TickEvery { get; init; }
    public float TickAmount { get; init; }   // damage when harmful, healing otherwise
    public float Absorb { get; init; }
    public float DamageDone { get; init; } = 1f;
    public float DamageTaken { get; init; } = 1f;
    public float HealingDone { get; init; } = 1f;
    public float Haste { get; init; } = 1f;
    public float Speed { get; init; } = 1f;

    /// <summary>Ticking auras belong to their caster, so two casters can each keep one up.</summary>
    internal bool PerSource => TickAmount > 0f;
}

public sealed record SpellDef(
    string Id, string Name, School School, float CastTime = 0f, float Cooldown = 0f, float Range = 28f, float Amount = 0f)
{
    public const float MeleeRange = 5f;

    public bool IsHeal { get; init; }
    public float ProjectileSpeed { get; init; }  // metres per second, 0 = lands at once
    public bool Interruptible { get; init; }
    public Danger Danger { get; init; }

    public Aim Aim { get; init; }
    public float Radius { get; init; }
    public int Targets { get; init; } = 1;

    public Use Use { get; init; }
    public int Crowd { get; init; } = 2;

    public AuraDef? Aura { get; init; }          // left on whoever it lands on
    public AuraDef? CasterAura { get; init; }    // gained by the caster each time it lands
    public float TickEvery { get; init; }        // above 0 the cast is a channel that lands this often
    public float Leech { get; init; }            // share of the damage returned as health
    public bool Pull { get; init; }              // drags the enemy to the caster and keeps its attention
    public SpellDef? Then { get; init; }         // a follow-up that goes off when this lands
    public string? Primes { get; init; }         // may make another spell instant and ready
    public float PrimeChance { get; init; }

    public bool Projectile => ProjectileSpeed > 0f;
    public bool Channel => TickEvery > 0f;
    public bool Melee => Range <= MeleeRange;
}
