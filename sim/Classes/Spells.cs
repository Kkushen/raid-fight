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
    Tank,   // whoever the boss is hitting
    Front,  // every enemy within Range in front of the caster
}

/// <summary>When a raider wants to press a spell. Kits are ordered: the first spell that wants pressing wins.</summary>
public enum Use
{
    Always,      // filler, or simply whenever it is ready
    Missing,     // the target does not carry its aura (dots)
    Crowd,       // at least Crowd enemies would be hit
    Ripe,        // the target carries all the stacks that the spell eats
    Stray,       // an add is chewing on somebody who is not a tank, or the target is out of reach
    Far,         // the target is a run away
    Empty,       // no charges left
    Dry,         // running out of what they pay with: below Below
    OnTheRun,    // only while running
    Danger,      // never by itself: used to get out of something
    UnderAttack, // an enemy is hitting the caster
    Endangered,  // a big hit is about to land on the caster, or they are below 40%
    RaidHit,     // everybody is about to be hit hard, or half the group already was
    Hurt,        // heal: somebody is below Below
    Scratched,   // heal: somebody lacks its aura and is not full
    Sore,        // the caster is below Below
    Bond,        // a protective aura: somebody else lacks it and fewer than Targets carry it
    TankUpkeep,  // heal: the tank does not carry its aura
    Wounds,      // heal: at least Crowd raiders are below Below
    Rescue,      // a protective cooldown for somebody else in mortal danger
}

/// <summary>Spells that carry their caster somewhere.</summary>
public enum Leap { None, Front, Behind, Away }

/// <summary>What a boss cast means to the people it is aimed at.</summary>
public enum Danger { None, TankHit, RaidHit }

/// <summary>A lasting effect on a unit: a dot, a hot, a shield, a buff, a mark. Multipliers apply once per stack.</summary>
public sealed record AuraDef(string Id, string Name, School School, float Duration)
{
    public bool Harmful { get; init; }
    public Affliction Effect { get; init; }
    public bool Cleansable { get; init; }        // a healer can take it off
    public int MaxStacks { get; init; } = 1;
    public float TickEvery { get; init; }
    public float TickAmount { get; init; }   // damage when harmful, healing otherwise
    public float Absorb { get; init; }
    public float DamageDone { get; init; } = 1f;
    public float DamageTaken { get; init; } = 1f;
    public float HealingDone { get; init; } = 1f;
    public float Haste { get; init; } = 1f;
    public float Speed { get; init; } = 1f;
    public float Block { get; init; }            // taken off every single hit
    public float Thorns { get; init; }           // dealt back for every hit that Block took something from
    public float Growth { get; init; } = 1f;     // the carrier's heals over time work this much faster
    public float Refuel { get; init; } = 1f;     // what the carrier pays with comes back this much faster
    public float Price { get; init; } = 1f;      // and spells cost this much more
    public float Field { get; init; }            // stays where it was cast, and its ticks hurt every enemy within this many metres
    public bool OnlyOne { get; init; }           // on one unit at a time for each caster
    public float Fester { get; init; } = 1f;     // the carrier's damage over time works this much faster
    public float Drink { get; init; }            // and heals the carrier this much every time it hurts
    public bool Infectious { get; init; }        // when its carrier dies, it moves to the nearest enemy within 10 metres
    public string? Sharpens { get; init; }       // the carrier's next spell with this id uses the aura up
    public float Edge { get; init; }             // and hits for this much more
    public bool AddsOnly { get; init; }          // bosses shrug it off
    public float Cloud { get; init; }            // its ticks also hurt every enemy within this many metres of the carrier
    public bool Shoots { get; init; }            // with Field: every tick hurts only one enemy, the caster's target if it is near enough
    public float Pool { get; init; }             // stays where the target stood, and its ticks heal every raider within this many metres
    public float HitHeals { get; init; }         // every hit on the carrier heals them this much and uses up a stack
    public float Toll { get; init; }             // the caster suffers this share of what DamageTaken stops. Pauses while they are below 30% health
    public float Stores { get; init; }           // what DamageTaken stops becomes a shield when this ends, up to this much
    public SpellDef? EndsWith { get; init; }     // goes off when it runs out
    public bool Firm { get; init; }              // nothing throws the carrier back
    public bool Stuns { get; init; }             // the carrier can neither move nor swing
    public float Grudge { get; init; } = 1f;     // whoever left it hurts the carrier this much more

    /// <summary>Ticking auras belong to their caster, so two casters can each keep one up.</summary>
    internal bool PerSource => TickAmount > 0f || Grudge != 1f || Toll > 0f || HitHeals > 0f;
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
    public SpellDef? Then { get; init; }         // a follow-up that goes off when this lands
    public float Rest { get; init; } = 0.75f;    // chains: how hard each further target is hit, against the first
    public float Finisher { get; init; } = 1f;   // hits this much harder below 30% health
    public Leap Leap { get; init; }

    public float Cost { get; init; }
    public float SteadyCost { get; init; }       // the cost after 3 seconds without a step, if above 0
    public float Gives { get; init; }            // of what they pay with, when the cast is done
    public int Lights { get; init; }             // charges gained when it lands
    public int Spends { get; init; }             // charges needed and used up
    public bool Last { get; init; }              // only when those are the last ones
    public float Gift { get; init; }             // share of the damage that heals the most hurt raider
    public bool Spreads { get; init; }           // when the target already carries its aura, another enemy will do
    public string? Eats { get; init; }           // needs the caster's aura of this id on the target, and uses it up
    public float PerStack { get; init; }         // extra damage for each stack eaten
    public string? After { get; init; }          // waits until the target carries this aura, unless it is urgent
    public float Below { get; init; } = 1f;      // see Use
    public bool Patient { get; init; }           // when it is wanted but cannot be paid yet, they wait for it
    public int Stacks { get; init; } = 1;        // of Aura or CasterAura at once
    public bool Timed { get; init; }             // kept back for a big hit on the caster that comes before it would be ready again
    public bool Aloft { get; init; }             // nothing can hurt the caster during the cast
    public bool Hides { get; init; }             // adds lose sight of the caster and look for somebody else
    public bool Quick { get; init; }             // hardly takes any time: something else can follow at once
    public bool Mobile { get; init; }            // can be cast while running

    public bool Projectile => ProjectileSpeed > 0f;
    public bool Channel => TickEvery > 0f;
    public bool Melee => Range <= MeleeRange;
}
