using System.Numerics;

namespace RaidFight.Sim;

/// <summary>
/// The live boss fight. Advances in fixed steps, accepts orders at any moment, and is
/// deterministic: the same seed and the same orders at the same times replay identically.
/// This file is the loop; damage, encounters, orders, thinking and relationships have their own.
/// </summary>
public sealed partial class Fight
{
    public const float Dt = 0.05f;
    public const float RunSpeed = 6.5f;
    public const int MaxRaiders = 40;

    private static readonly int[] Sizes = [5, 10, 20, 40];
    private static readonly float[] ArenaRadii = [19f, 20f, 22f, 25f];
    private static readonly Vector2 Anchor = new(0, -2); // where the boss is fought

    private readonly Random _rng;
    private readonly int _seed;
    private readonly Dictionary<string, Unit> _byId = new();
    private readonly SizeTuning _tuning;
    private int _tick;
    private int _nextHazardId;
    private int _nextAddId;

    public EncounterDef Encounter { get; }
    /// <summary>0..3 for a raid of about 5, 10, 20 or 40.</summary>
    public int Tier { get; }
    /// <summary>How far from the middle anybody can go. Some bosses take a part of it away.</summary>
    public float ArenaRadius { get; private set; }
    public float Time => _tick * Dt;
    public List<Raider> Raiders { get; } = new();
    public List<Enemy> Enemies { get; } = new(); // the dead stay listed
    public Enemy Boss => Enemies[0];
    public List<Hazard> Hazards { get; } = new();
    public List<FightEvent> Events { get; } = new(); // events of the most recent step
    /// <summary>False for a raid that has beaten this boss before: the same fight, but it does not stop to explain anything.</summary>
    public bool Teaches { get; init; } = true;
    /// <summary>The boss gives up when so much of his health is left. 0: never.</summary>
    public float BossFallsAt { get; init; }
    public bool Over { get; private set; }
    public bool Won { get; private set; }

    public Fight(int seed, IEnumerable<RaiderDef> raid) : this(seed, Morvane.Boss, raid) { }

    /// <param name="waits">The raid stands ready and nothing begins before <see cref="Pull"/>.</param>
    public Fight(int seed, EncounterDef encounter, IEnumerable<RaiderDef> raid, bool waits = false)
    {
        _rng = new Random(seed);
        _seed = seed;
        _chatter = new Random(seed ^ 0x5EED);
        Encounter = encounter;

        RaiderDef[] defs = raid.ToArray();
        if (defs.Length is 0 or > MaxRaiders) throw new ArgumentException($"A raid needs 1 to {MaxRaiders} raiders.");
        Tier = defs.Length <= 7 ? 0 : defs.Length <= 14 ? 1 : defs.Length <= 29 ? 2 : 3;
        ArenaRadius = ArenaRadii[Tier];
        _tuning = encounter.Tuning[Tier];
        _nextRageAt = encounter.EnrageAt;

        float health = encounter.Boss.Health * _tuning.Health * defs.Length / Sizes[Tier];
        Enemy boss = NewEnemy("boss", encounter.Boss, health, true);
        boss.Pos = Anchor;
        boss.Facing = new Vector2(0, 1);
        Enemies.Add(boss);
        _byId["boss"] = boss;

        for (int i = 0; i < defs.Length; i++) AddRaider(defs[i], i);
        AssignPlaces();
        _bonds = ReadBonds(defs);
        Raises = MostRaises;
        if (waits) LineUp();
    }

    private void AddRaider(RaiderDef def, int index)
    {
        ClassDef cls = Classes.Get(def.Class);
        (SpellDef[] kit, Quirk quirks) = Talents.Apply(cls, def.Talents);
        Gain gains = Talents.Gains(cls, def.Talents).With(new Gain { Damage = def.Backing.Damage, Healing = def.Backing.Healing, Speed = def.Backing.Speed });
        int special = SpecialOf(kit);
        kit = Skills.Trained(kit, def.Ranks);
        var raider = new Raider
        {
            Id = def.Id, Name = def.Name, Def = def, Index = index, Dice = new Random(_seed * 397 + index), MaxHp = def.Health, Hp = def.Health,
            Power = def.Power, DamageDoneMod = def.Power * gains.Damage, HealingDoneMod = def.Power * gains.Healing, Gains = gains,
            Crit = def.Stats.Crit / 100f, Quickness = 1f + def.Stats.Haste / 100f, Toughness = gains.Taken, DamageTakenMod = gains.Taken,
            Class = cls, Fuel = cls.Resource == Resource.None ? 0f : cls.StartsWith,
            ComesBack = cls.ComesBack * (cls.Resource is Resource.Mana or Resource.None ? 1f : Habits.WastesLess(def.Personality)) + (cls.Resource == Resource.Mana ? def.Stats.ManaPerSecond : 0f) + gains.Fuel, MostCharges = Math.Max(cls.MostCharges, kit.Max(s => s.Spends)),
            Kit = kit, Quirks = quirks | def.Boons, Undying = quirks.HasFlag(Quirk.CheatDeath), KitReadyAt = new float[kit.Length], Special = special, Morale = def.Morale, Potions = def.Potions,
        };
        RefreshMods(raider);
        if (!_byId.TryAdd(def.Id, raider)) throw new ArgumentException($"Two raiders share the id '{def.Id}'.");
        Raiders.Add(raider);
    }

    public Unit? Find(string? id) => id is not null && _byId.TryGetValue(id, out Unit? u) ? u : null;

    public void Step()
    {
        if (_second is not null) { _seen.Clear(); _seen.AddRange(Events); }
        Events.Clear();
        if (Over) return;
        _tick++;
        if (!Engaged) { StepBeforeThePull(); return; }

        ApplyDueOrders();
        StepEncounter();
        StepHazards();
        StepFlights();
        StepAuras();
        StepSocial();
        StepRaises();
        StepChoices();
        StepRage();
        StepCoLeader();
        if (_practice) StepPractice();
        foreach (Raider raider in Raiders)
        {
            if (raider.Alive) StepRaider(raider);
            if (raider.Alive) LookAhead(raider);
        }
        for (int i = 0; i < Enemies.Count; i++) // a cast may add to the list
        {
            if (Enemies[i].Alive) StepEnemy(Enemies[i]);
        }

        Separate();
        StepOutOfRocks();
        if (Boss.Alive && Boss.HpFraction <= BossFallsAt && Boss.Casting is not { Aloft: true }) GiveUp(Boss);
        if (!Boss.Alive) End(won: true);
        else if (!AnyoneAlive()) End(won: false);
    }

    private void GiveUp(Enemy boss)
    {
        boss.Hp = 0f;
        Die(boss);
    }

    private bool AnyoneAlive()
    {
        foreach (Raider r in Raiders) if (r.Alive) return true;
        return false;
    }

    private void End(bool won)
    {
        Over = true;
        Won = won;
        Offer = null;
        Emit(won ? EventKind.Victory : EventKind.Wipe, won ? "raid" : Boss.Id);
    }

    // ---- movement -------------------------------------------------------------------------

    /// <summary>One step of running. True once there.</summary>
    private bool MoveToward(Unit who, Vector2 spot, float speed, float tolerance = 0.15f)
    {
        if (_wall is not null) spot = ClampToArena(spot); // their place may have burned
        Vector2 d = spot - who.Pos;
        float dist = d.Length();
        if (dist <= tolerance)
        {
            who.Moving = false;
            return true;
        }
        if (who.Casting is { Mobile: false }) CancelCast(who);
        who.Moving = true;
        who.Facing = d / dist;
        who.Pos = ClampToArena(who.Pos + d / dist * MathF.Min(speed * Dt, dist), who.Pos);
        return false;
    }

    /// <summary>Nudges overlapping raiders apart. Those standing still and spaced out are never touched.</summary>
    private void Separate()
    {
        const float room = 0.9f;
        for (int i = 0; i < Raiders.Count; i++)
        {
            Raider a = Raiders[i];
            if (!a.Alive || a.Casting is not null) continue;
            for (int j = i + 1; j < Raiders.Count; j++)
            {
                Raider b = Raiders[j];
                Vector2 d = b.Pos - a.Pos;
                float distSq = d.LengthSquared();
                if (distSq is >= room * room or < 0.000001f || !b.Alive || b.Casting is not null) continue;
                float dist = MathF.Sqrt(distSq);
                Vector2 push = d / dist * (room - dist) * 0.1f;
                a.Pos = ClampToArena(a.Pos - push, a.Pos);
                b.Pos = ClampToArena(b.Pos + push, b.Pos);
            }
        }
    }

    private Vector2 ClampToArena(Vector2 p) =>
        Engaged && p.LengthSquared() > ArenaRadius * ArenaRadius ? Vector2.Normalize(p) * ArenaRadius : p;

    private static void Face(Unit who, Vector2 at) => who.Facing = Geometry.DirectionOr(at - who.Pos, who.Facing);

    /// <summary>Whoever stands looks at the one they cast at, and otherwise at the enemy they are busy with. Not only once they act: they would stare after their last run until then.</summary>
    private void LookAhead(Raider r)
    {
        if (r.Moving || r.Raising is not null || Time < r.KnockedUntil || IsLockedUp(r)) return;
        bool casts = r.Casting is not null || Time - r.CastEndsAt < 0.6f; // a glance at a friend who was healed at once
        Face(r, casts && r.CastTarget is { } target && (target.Alive || r.Casting is not null) && target != r ? target.Pos : PickEnemy(r).Pos);
    }

    // ---- small helpers --------------------------------------------------------------------

    private void Emit(EventKind kind, string source, string? target = null, string? text = null,
        float amount = 0f, float duration = 0f, int hazard = -1, School school = School.Physical) =>
        Events.Add(new FightEvent(Time, kind, source, target, text, amount, duration, hazard, school));

    private float Roll() => (float)_rng.NextDouble();
}
