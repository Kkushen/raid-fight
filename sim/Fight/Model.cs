using System.Numerics;

namespace RaidFight.Sim;

public enum Role { Tank, Healer, Melee, Ranged }

/// <summary>How a raider plays, 0..1 each. These drive decisions, never flat damage bonuses.</summary>
public sealed record Personality(
    float Awareness,   // how quickly they notice danger
    float Greed,       // how far they push a cast before moving
    float Composure,   // resists stress; low composure picks worse escapes
    float Discipline) // how fast they follow your orders
{
    /// <summary>What a usual raider has, and everybody of whom nothing else is known, such as people from old saves.</summary>
    public const float Usual = 0.6f;

    private readonly float _rotation, _footwork;

    /// <summary>False for people from saves that are older than the two habits below.</summary>
    internal bool Complete => _rotation > 0f && _footwork > 0f;

    /// <summary>How well they play their class: the right spell, without gaps, and cooldowns as soon as they are back.</summary>
    public float Rotation { get => _rotation > 0f ? _rotation : Usual; init => _rotation = value; }

    /// <summary>How well they move: short ways, back to work at once, no needless steps.</summary>
    public float Footwork { get => _footwork > 0f ? _footwork : Usual; init => _footwork = value; }
}

/// <summary>How one raider feels about another: -1 bitter rivals, 1 best friends. Applies both ways unless the other says otherwise.</summary>
public readonly record struct Bond(string OtherId, float Value);

public sealed record RaiderDef(string Id, string Name, string Class, Role Role, float MaxHp, Personality Personality)
{
    public IReadOnlyList<string> Talents { get; init; } = [];
    public IReadOnlyList<Bond> Bonds { get; init; } = [];
    public string Temper { get; init; } = "";   // a word for the UI, such as "Hothead"
    public float Morale { get; init; } = 0.6f;  // how they walk into the fight, 0..1
    public float Power { get; init; } = 1f;     // what their gear and level are worth: scales damage, healing and health alike
    public Stats Stats { get; init; }           // bonuses from gear
    /// <summary>What they walk in with. Stamina adds to gear and level instead of multiplying them, so a point of it means less the further a guild comes.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public float Health => MaxHp * ((Vitality ?? Power) + Stats.MoreHealth) * Backing.Health;
    [System.Text.Json.Serialization.JsonIgnore] public float? Vitality { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public Backing Backing { get => _backing ?? Backing.None; init => _backing = value; } // from the manager's talents
    private readonly Backing? _backing; // whoever comes out of a save has none, whatever stands here as the default
    public Quirk Boons { get; init; }           // reflexes that come from gear instead of talents
    /// <summary>How far each spell was trained, by its id: see <see cref="Skills"/>.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public IReadOnlyDictionary<string, int> Ranks { get; init; } = Skills.None;
    [System.Text.Json.Serialization.JsonIgnore] public int Potions { get; init; } // drunk one by one when they are in trouble
}

public enum OrderKind
{
    Move, Interrupt, Defensive, Focus, Spread, Stack, Burst, Taunt,
    TurnBoss, DragBoss,                // whoever holds the boss: turn it away, or bring it to Point
    Shift, GetIn, GetOut, Behind,      // Shift goes the way Point says
    Hold, Home,                        // stand still whatever happens, or back to the places they came with
    Burn, PlaySafe, HealUp, Calm, Hype, // how to play for the next while
    Special, Save,                     // use the big ability soon, on TargetId if it can choose; or keep it (Point.X 1) or not (0)
    Raise,                             // bring the fallen TargetId back
    Dispel                             // a healer takes a harmful thing off TargetId, or off whoever needs it most. A group sends its best healer
}

/// <summary>RaiderId may also name a group: see <see cref="Groups"/>.</summary>
public readonly record struct Order(string RaiderId, OrderKind Kind, Vector2 Point = default, string? TargetId = null);

/// <summary>Who an order can go to, besides one raider.</summary>
public static class Groups
{
    public const string Everyone = "*", Tanks = "@tanks", Healers = "@healers", Melee = "@melee", Ranged = "@ranged";

    /// <summary>Parties of five in raid order, numbered from 1.</summary>
    public static string Party(int number) => $"@{number}";

    public static bool Includes(string group, Raider r) => group switch
    {
        Everyone => true,
        Tanks => r.Role == Role.Tank,
        Healers => r.Role == Role.Healer,
        Melee => r.Role == Role.Melee,
        Ranged => r.Role == Role.Ranged,
        _ => group.Length > 1 && int.TryParse(group.AsSpan(1), out int n) && r.Index / 5 == n - 1,
    };

    internal static bool IsGroup(string id) => id == Everyone || id.StartsWith('@');
}

/// <summary>An aura on a unit, as the UI should show it.</summary>
public sealed class Aura
{
    public required AuraDef Def { get; init; }
    public required string SourceId { get; init; }
    public int Stacks { get; internal set; } = 1;
    public float FirstAt { get; init; }
    public bool Secondary { get; internal set; }
    public float AppliedAt { get; internal set; }
    public float ExpiresAt { get; internal set; }
    public float AbsorbLeft { get; internal set; }
    public Vector2 Spot { get; internal set; }  // where it was cast, for fields

    public string Id => Def.Id;
    public string Name => Def.Name;

    internal Unit? Source { get; init; }
    internal float NextTickAt { get; set; }
    internal float Stored { get; set; }          // see AuraDef.Stores
}

public abstract class Unit
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required float MaxHp { get; init; }
    public float Hp { get; set; }
    public Vector2 Pos { get; set; }
    public Vector2 Facing { get; set; } = new(0, -1);
    public bool Moving { get; set; }
    public bool Alive => Hp > 0f;
    public float HpFraction => Hp / MaxHp;
    public List<Aura> Auras { get; } = new();
    public float Shield { get; internal set; } // damage all current absorbs would still take

    public SpellDef? Casting { get; set; }
    public float CastStartedAt { get; set; }
    public float CastEndsAt { get; set; }
    public string? CastTargetId { get; set; }

    internal Unit? CastTarget { get; set; }
    internal float NextChannelTickAt { get; set; }

    // Products of all aura multipliers, refreshed whenever the aura list changes.
    internal float Power { get; init; } = 1f;
    internal Gain Gains { get; init; } = new(); // from talents
    internal float Toughness { get; init; } = 1f; // from talents: of a hit, what is left
    internal float Quickness { get; init; } = 1f; // from gear: haste they always have
    internal float Crit { get; init; }          // from gear: chance for a critical hit or heal
    internal float DamageDoneMod { get; set; } = 1f;
    internal float DamageTakenMod { get; set; } = 1f;
    internal float HealingDoneMod { get; set; } = 1f;
    internal float HasteMod { get; set; } = 1f;
    internal float SpeedMod { get; set; } = 1f;
    internal float GrowthMod { get; set; } = 1f;
    internal bool Marked { get; set; }           // carries a Grudge
    internal bool Bonded { get; set; }           // carries a Toll
    internal bool Stunned { get; set; }
    internal bool Firm { get; set; }
    internal float FesterMod { get; set; } = 1f;
    internal float Drink { get; set; }
    internal float RefuelMod { get; set; } = 1f;
    internal float PriceMod { get; set; } = 1f;
    internal float Block { get; set; }
    internal float Thorns { get; set; }

    public Aura? FindAura(string id)
    {
        foreach (Aura a in Auras) if (a.Def.Id == id) return a;
        return null;
    }
}

/// <summary>One hit on a raider, and the health it left them.</summary>
public readonly record struct HitTaken(float Time, string SourceId, string Source, string What, School School, float Amount, float HpAfter);

public sealed class Raider : Unit
{
    public const int HitsKept = 8;
    /// <summary>What hurt them last, oldest first. When they fall, it ends with what killed them and stays like that until they are raised.</summary>
    public List<HitTaken> LastHits { get; } = new(HitsKept);
    public required RaiderDef Def { get; init; }
    public required int Index { get; init; }
    public Role Role => Def.Role;
    internal bool UpClose => Role is Role.Tank or Role.Melee || Class.UpClose;
    public required IReadOnlyList<SpellDef> Kit { get; init; } // the class kit after talents, best first
    public Quirk Quirks { get; init; }

    public float Stress { get; set; }
    internal void AddStress(float amount) =>
        Stress = MathF.Min(Has(Quirk.Unshaken) ? 0.3f : 1f, Stress + amount * (Has(Quirk.Steady) ? 0.75f : 1f));
    public float Morale { get; set; }
    /// <summary>Neck and neck with a rival on the damage meter, and playing greedier for it.</summary>
    public bool Racing { get; internal set; }
    public float DefensiveUntil { get; set; }
    public float DefensiveReadyAt { get; set; }
    public float InterruptReadyAt { get; set; }
    public float TauntReadyAt { get; set; }
    public float DispelReadyAt { get; internal set; }
    public int Dispels { get; internal set; }
    public float DamageTaken { get; internal set; }
    public float NextActionAt { get; set; }
    internal Random Dice { get; init; } = Random.Shared; // for their own slips, so that these change nobody else's luck
    internal bool Slips { get; set; }            // will press the wrong button next
    internal float DriftsUntil { get; set; }     // shuffles along the enemy for no reason
    public string? FocusId { get; set; }
    public float DamageDone { get; set; }
    public float HealingDone { get; set; }
    internal float Untreated { get; set; } // avoidable damage still to heal
    public float AvoidableTaken { get; set; }  // the part of DamageTaken that they could have dodged
    public int Kicks { get; internal set; }     // casts they interrupted
    public int Falls { get; internal set; }     // how often they died, also when somebody brought them back
    public int Potions { get; internal set; }

    public required ClassDef Class { get; init; }
    /// <summary>What is left of what they pay with, 0..100, and their charges, such as embers.</summary>
    public float Fuel { get; internal set; }
    public int Charges { get; internal set; }
    public int MostCharges { get; init; }
    internal float NextChargeAt { get; set; }
    internal float ComesBack { get; init; }      // fuel a second
    internal float StillSince { get; set; }

    /// <summary>Their big ability, as an index into <see cref="Kit"/>, or -1. Saves: they keep it until told.</summary>
    public int Special { get; init; } = -1;
    public bool Saves { get; internal set; }
    internal float SpecialUntil { get; set; }  // asked to use it, until then
    internal Unit? SpecialTarget { get; set; }
    internal Raider? Raising { get; set; }
    internal float RaisingUntil { get; set; }

    /// <summary>When a kit spell comes off cooldown, by its index in <see cref="Kit"/>.</summary>
    public float ReadyAt(int kitIndex) => KitReadyAt[kitIndex];

    public bool Has(Quirk q) => (Quirks & q) != 0;

    internal float[] KitReadyAt { get; init; } = [];
    internal int CastIndex { get; set; } = -1;   // what they are casting, in the kit
    internal bool CheatedDeath { get; set; }
    internal bool Undying { get; init; }        // survives a killing blow by a talent, not by a trinket
    internal float IncomingHeal { get; set; }
    internal float CastHealAmount { get; set; }

    // Where they are going, most urgent first.
    internal Vector2 KnockVelocity { get; set; }
    /// <summary>In the air, out of control, until then.</summary>
    public float KnockedUntil { get; internal set; }
    internal Vector2? Escape { get; set; }
    internal float NextEscapeAt { get; set; }
    internal Vector2? OrderedSpot { get; set; }
    internal Hazard? Duty { get; set; }        // a soak they are filling or a mark they are carrying away
    internal Vector2 DutySpot { get; set; }
    internal Vector2 FormationSpot { get; set; }
    internal float FormationUntil { get; set; }
    internal Enemy? Cage { get; set; }         // locked up in this until somebody breaks it
    internal float CircleWay { get; set; }     // told to walk around the boss ahead of a beam: 1 or -1, 0 for not
    internal float CircleUntil { get; set; }
    internal float HoldUntil { get; set; }     // rooted by order
    internal float TangledUntil { get; set; }  // in vines: works on from where they are, and has to be told
    internal float RecklessUntil { get; set; } // damage first, everything else later
    internal float CarefulUntil { get; set; }
    internal Vector2 FirstSlot { get; set; }   // the place they were given before anybody moved them
    internal Vector2 FirstGather { get; set; } // and before the player moved them
    internal Vector2 GatherSpot { get; set; }  // where they wait for the pull
    internal bool Placed { get; set; }         // that was the player's idea
    internal Vector2 HomeSlot { get; set; }    // ranged and healers: their place, from the anchor of the boss
    internal Vector2 HomeOffset { get; set; }  // the same with a little sway
    internal float SlotAngle { get; set; }     // melee: around the target, from its back
    internal float SlotDepth { get; set; }
    internal bool Astray { get; set; }         // something moved them: they make the best of where they are, instead of going back
    internal float NextStrafeAt { get; set; }
    internal Vector2 SearchSpot { get; set; }  // healers: where they look for somebody out of reach
    internal float SearchUntil { get; set; }
    internal float DetourSide { get; set; }    // which way around the fire they went, and how long they stay with it
    internal float DetourUntil { get; set; }

    internal bool ChasingAdds { get; set; }    // told to deal with adds: carries on to the next one
    internal float MindsAddsAt { get; set; } = float.MaxValue; // when they turn to adds unasked
    internal string LastLine { get; set; } = ""; // people do not repeat themselves word for word
    internal float NextCalloutAt { get; set; }
    internal float NextFavourAt { get; set; }  // steadying, warning and blaming others
}

public sealed class Enemy : Unit
{
    public required EnemyDef Def { get; init; }
    public required bool IsBoss { get; init; }
    public float Speed => Def.Speed;
    public float Reach => Def.Reach;
    public float MeleeDamage { get; init; }
    public float NextSwingAt { get; set; }
    public string? TargetId => Target?.Id;
    /// <summary>What it casts can be interrupted right now: not while a shell protects it.</summary>
    public bool CanStop => Casting is { Interruptible: true } && Shield <= 0f;

    internal Raider? Target { get; set; }
    internal float[] Anger { get; init; } = []; // helpers: how much each raider hurt it
    internal float[] AbilityReadyAt { get; init; } = [];
    internal BossAbility? CastingAbility { get; set; }
    internal float NextCastAt { get; set; }
    internal bool Airborne { get; set; }
    internal Hazard? JumpsTo { get; set; }     // in the air, or about to be
}

public enum EventKind
{
    CastStart, CastDone, CastCancelled, Interrupted, Launch, Damage, Heal, Swing,
    HazardSpawn, HazardImpact, Death, Callout, OrderFollowed, Defensive, AddSpawn, Phase, Victory, Wipe,
    /// <summary>A spell lands on TargetId. Text is the spell id. Every spell use ends in at least one of these.</summary>
    SpellHit,
    /// <summary>Text is the aura id, Amount its stacks, Duration how long it lasts.</summary>
    AuraApplied,
    AuraRemoved,
    /// <summary>A shield on TargetId took Amount.</summary>
    Absorb,
    /// <summary>TargetId is thrown Amount metres over Duration seconds.</summary>
    Knockback,
    /// <summary>SourceId now has the attention of TargetId.</summary>
    Taunt,
    /// <summary>A soak went off. Amount is how many stood in it; Text is the spell id.</summary>
    Soaked,
    /// <summary>Something between two raiders. Text is one of <see cref="Social"/>.</summary>
    Social,
    /// <summary>The player called something out. Text is the <see cref="CallKind"/>.</summary>
    Called,
    /// <summary>Counting down to the pull: Amount seconds left, and 0 is the pull itself.</summary>
    Countdown,
    /// <summary>SourceId brought TargetId back to life.</summary>
    Raised,
    /// <summary>SourceId jumps Amount metres in Duration seconds. Text is the spell id.</summary>
    Leap,
    /// <summary>TargetId blocked Amount of a hit from SourceId.</summary>
    Blocked,
    /// <summary>The next Damage or Heal from SourceId to TargetId counts double.</summary>
    Critical,
    /// <summary>SourceId took the aura Text off TargetId.</summary>
    Dispelled,
    /// <summary>A leader, SourceId "raid" or "coleader", shouted too much. Amount 1: silent for Duration seconds. Amount 0: can speak again.</summary>
    Overheated,
    /// <summary>SourceId did not listen to an order, because TargetId ("raid" or "coleader") has become too loud.</summary>
    Ignored,
}

public static class Social
{
    public const string Cover = "cover", Warn = "warn", Steady = "steady", Race = "race",
        Blame = "blame", Praise = "praise", Grieve = "grieve";
}

/// <summary>Something that happened. The presentation layer only ever reads these.</summary>
public readonly record struct FightEvent(
    float Time, EventKind Kind, string SourceId, string? TargetId = null, string? Text = null,
    float Amount = 0f, float Duration = 0f, int HazardId = -1, School School = School.Physical);
