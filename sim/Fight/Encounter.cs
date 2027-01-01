using System.Numerics;

namespace RaidFight.Sim;

/// <summary>A count that depends on the size of the raid.</summary>
public readonly record struct BySize(int Five, int Ten, int Twenty, int Forty)
{
    public int this[int tier] => tier switch { 0 => Five, 1 => Ten, 2 => Twenty, _ => Forty };
    public static implicit operator BySize(int same) => new(same, same, same, same);
}

/// <summary>
/// How a boss stretches to a raid size, as multipliers. Mechanics is what mistakes cost, Attrition the steady
/// damage healers work against, Tank what the boss does to whoever holds it.
/// </summary>
public readonly record struct SizeTuning(float Health, float Mechanics, float Attrition, float Tank);

public enum Difficulty { Normal, Heroic, Mythic }

public enum TargetRule { None, CurrentTank, Random, RandomNonTank, Farthest, Nearby }

/// <summary>Something that fights the raid: the boss, or one of its helpers.</summary>
public sealed record EnemyDef(string Id, string Name, float Health)
{
    public float Speed { get; init; } = 3f;
    public float Reach { get; init; } = 2f;      // distance between centres at which it trades blows
    public float MeleeDamage { get; init; }
    public float SwingEvery { get; init; } = 1.8f;
    public bool Fixates { get; init; }           // picks a random victim and ignores tanks until that victim dies
    public AuraDef? Spurs { get; init; }         // while one of them lives, the boss gets this again and again
    public bool Hunts { get; init; }             // a pack: those who fixate all pick the same victim, until a tank gets hold of them
    internal bool Minds => !Fixates || Hunts;    // whether a tank can get its attention
    public bool Twin { get; init; }              // shares the health of the boss, and no spell or tank is meant for him
    public bool Still { get; init; }             // a training dummy: never moves, never hits
    public BossAbility[] Abilities { get; init; } = [];
}

/// <summary>
/// A timed ability. Earlier abilities in the list win when several are ready. What it does is up to its pieces:
/// OnStart runs when the cast begins (telegraphs), OnFinish when it completes. Interrupting skips OnFinish.
/// </summary>
public sealed record BossAbility(SpellDef Spell, float First, float Every)
{
    public TargetRule Target { get; init; }
    /// <summary>Seconds after the cast before the caster starts anything else, so big mechanics have room to play out.</summary>
    public float Holds { get; init; } = 1.1f;
    /// <summary>While it is cast, the target cannot walk and is pulled this many metres a second towards the caster.</summary>
    public float Drags { get; init; }
    public int FromPhase { get; init; }
    public int UntilPhase { get; init; } = int.MaxValue;
    public Piece[] OnStart { get; init; } = [];
    public Piece[] OnFinish { get; init; } = [];
}

/// <summary>From this much health down, the boss fights differently. Pace below 1 makes everything come faster.</summary>
public sealed record PhaseDef(float BelowHealth, string Announce)
{
    public float Pace { get; init; } = 1f;
    public Piece[] OnEnter { get; init; } = [];
    /// <summary>The point where the fight changes for good. One for each boss, and what is seen and heard follows it.</summary>
    public bool Turns { get; init; }
    public Weather? Weather { get; init; }
}

public sealed record EncounterDef(string Id, string Name, string Title, EnemyDef Boss)
{
    public float Health => Boss.Health;
    public string Intro { get; init; } = "";
    /// <summary>Who he is and why the raid is here, in a few sentences.</summary>
    public string Story { get; init; } = "";
    /// <summary>
    /// What he does, one line for each ability: "Name: who it hits, how and when". It informs and never says what to call or order, that is for the player to find out.
    /// What is no ability of its own, such as a helper, says what kind of thing it is: "Name [Tag, Tag]: ...", see <see cref="Preview"/>.
    /// </summary>
    public string[] Briefing { get; init; } = [];
    public PhaseDef[] Phases { get; init; } = [];
    public float EnrageAt { get; init; } = 240f;
    /// <summary>For learning: nothing asks for a decision that the fight has not explained.</summary>
    public bool IsLesson { get; init; }
    /// <summary>Whether the usual turning points come up: a tank about to fall, a raid that bleeds, a boss almost down.</summary>
    public bool Asks { get; init; } = true;
    /// <summary>What it carries.</summary>
    internal Loot.Set Drops { get; init; } = Loot.Nothing;
    public Difficulty Difficulty { get; init; } = Difficulty.Normal;
    /// <summary>How much more health and punch everything has than on normal.</summary>
    public float Hardness { get; init; } = 1f;

    /// <summary>The same boss, for a better equipped raid. Mistakes grow a little faster than gear can make up for.</summary>
    public EncounterDef At(Difficulty difficulty)
    {
        float hard = Hardnesses[(int)difficulty], mistakes = 1f + 0.04f * (int)difficulty;
        EncounterDef boss = difficulty > Difficulty.Normal && Difficulty == Difficulty.Normal && Harder is not null ? Harder(this) : this;
        SizeTuning[] tuning = difficulty > Difficulty.Normal && VeteranTuning is { } veteran ? veteran : Tuning;
        return boss with
        {
            Difficulty = difficulty, Hardness = hard,
            Tuning = tuning.Select(t => new SizeTuning(t.Health * hard, t.Mechanics * hard * mistakes, t.Attrition * hard, t.Tank * hard)).ToArray(),
        };
    }

    /// <summary>What he does differently from heroic on: one mechanic that is new or changed, and the line that says so.</summary>
    internal Func<EncounterDef, EncounterDef>? Harder { get; init; }

    /// <summary>The same boss with one of his abilities changed, wherever it comes up, and one more line in the briefing.</summary>
    internal EncounterDef Change(string spellId, string says, Func<BossAbility, BossAbility> how) => this with
    {
        Boss = Boss with { Abilities = [.. Boss.Abilities.Select(a => a.Spell.Id == spellId ? how(a) : a)] },
        Briefing = [.. Briefing, says],
    };

    /// <summary>How much harder normal, heroic and mythic are.</summary>
    public float[] Hardnesses { get; init; } = [1f, 1.4f, 1.9f];
    // Opening dungeons teach the new guild. Heroic and mythic still use the veteran party's numbers.
    internal SizeTuning[]? VeteranTuning { get; init; }
    /// <summary>For 5, 10, 20 and 40 raiders.</summary>
    public SizeTuning[] Tuning { get; init; } = [new(1f, 1f, 1f, 1f), new(1.9f, 1f, 1.2f, 1.2f), new(4.2f, 1f, 1.3f, 1.4f), new(8.5f, 1f, 1.4f, 1.5f)];
}

internal static class Change
{
    /// <summary>The same ability, with every piece of this kind changed.</summary>
    public static BossAbility Its<T>(this BossAbility a, Func<T, T> how) where T : Piece => a with
    {
        OnStart = [.. a.OnStart.Select(p => p is T t ? how(t) : p)], OnFinish = [.. a.OnFinish.Select(p => p is T t ? how(t) : p)],
    };
}

// ---- pieces -----------------------------------------------------------------------------------

/// <summary>One small thing an ability or phase does. A new mechanic is a new combination, or a new subclass.</summary>
public abstract record Piece
{
    internal abstract void Run(Fight fight, Enemy by);
}

/// <summary>Where a zone appears.</summary>
public enum Place
{
    OnRaider,  // on the ground beneath a target
    Carried,   // on a target, and it moves with them
    Aimed,     // from the caster towards a target
    OnCaster,  // around the caster, pointing a random way
    Open,      // on free ground around the caster
    Near,      // a few metres from a target, and sometimes right on it
}

/// <summary>Draws hazards on the ground. Every shape and behaviour of <see cref="Hazard"/> is available as data.</summary>
public sealed record Zone(string Id, string Name, School School, HazardShape Shape, float Radius) : Piece
{
    public Place Place { get; init; }
    public TargetRule Target { get; init; } = TargetRule.RandomNonTank;
    public BySize Count { get; init; } = 1;
    public bool WithCast { get; init; }          // goes off when the cast ends, instead of after Delay
    public float Delay { get; init; } = 2.3f;
    public float Lasts { get; init; } = 0.1f;    // how long it stays after going off
    public float Damage { get; init; }
    public float Burn { get; init; }             // per second while it stays
    public float InnerRadius { get; init; }
    public float HalfAngle { get; init; }
    public float HalfWidth { get; init; }
    public int Gaps { get; init; }
    public float GrowSpeed { get; init; }
    public float TurnRate { get; init; }         // the direction of the turn is random per cast
    public float TurnsBack { get; init; }        // seconds after going off until it turns the other way, or 0
    public bool Soak { get; init; }
    public BySize SoakNeeded { get; init; } = 1;
    public float MissDamage { get; init; }
    public AuraDef? Mark { get; init; }          // shown on whoever it is placed on
    public AuraDef? Leaves { get; init; }        // on everybody it hits, except whoever carries it
    public AuraDef? Shelters { get; init; }      // on the boss, as long as he stands in it
    public bool Lands { get; init; }             // the caster jumps, and comes down on it as it goes off
    public bool Dazzles { get; init; }           // a turning beam that strikes whoever it passes once, and is hard to read
    public AuraDef? Feeds { get; init; }         // on the boss, again and again while he stands in it, and it stays with him
    public Zone? Sprouts { get; init; }          // stays where this one burst
    public EnemyDef? Rises { get; init; }        // comes out of a soak that too few stood in
    public string Opens { get; init; } = "";     // enough in the soak, and the boss lies open. What is said then
    public bool Rock { get; init; }              // what falls stays there, and one can hide behind it, until a quake breaks it

    internal override void Run(Fight fight, Enemy by) => fight.DropZones(this, by);
}

/// <summary>Hits everybody alive.</summary>
public sealed record HitRaid(string Name, School School, float Damage) : Piece
{
    public bool Steady { get; init; }  // part of the constant pressure rather than a punishment
    public AuraDef? Aura { get; init; }
    internal override void Run(Fight fight, Enemy by) => fight.HitEverybody(this, by);
}

/// <summary>Hits whoever the cast was aimed at. Scales as tank damage.</summary>
public sealed record HitTarget(string Name, School School, float Damage) : Piece
{
    public AuraDef? Aura { get; init; }
    public AuraDef? SoloAura { get; init; } // instead, for raids that brought only one tank and cannot swap
    internal override void Run(Fight fight, Enemy by) => fight.HitCastTarget(this, by);
}

public sealed record Summon(EnemyDef Add, BySize Count) : Piece
{
    /// <summary>Once all of them are dead, the boss lies open for a few seconds. What he says then, or empty.</summary>
    public string LeavesOpen { get; init; } = "";
    internal override void Run(Fight fight, Enemy by) => fight.SummonAdds(this);
}

/// <summary>Throws everybody away from the caster.</summary>
public sealed record Repel(float Distance) : Piece
{
    internal override void Run(Fight fight, Enemy by) => fight.ThrowBack(by, Distance);
}

/// <summary>Heals the boss for a share of its health. Several casters of a kind split it between them.</summary>
public sealed record MendBoss(float Share, string Name) : Piece
{
    internal override void Run(Fight fight, Enemy by) => fight.MendTheBoss(by, Share, Name);
}

// ---- running it -------------------------------------------------------------------------------

public sealed partial class Fight
{
    private const float Breather = 1.1f; // after an interrupted cast
    private const int MaxAdds = 12;
    private static readonly float[] DamageDealers = [3f, 5.5f, 13.5f, 28f]; // typical, per raid size

    private static readonly AuraDef Fury = new("rage", "Enrage", School.Fire, 600f) { MaxStacks = 40, DamageDone = 1.25f };

    private readonly List<Raider> _picked = new(); // reused by PickTargets
    private int _phase;
    private float _pace = 1f;
    private float _nextRageAt;

    /// <summary>0 at the start, then one more for every phase the boss has entered.</summary>
    public int Phase => _phase;

    private void StepEncounter()
    {
        if (!Boss.Alive) return;
        StepBlows();
        StepSpurs();
        StepNamed();
        MeltEmptyCages();
        StepOpening();
        StepShelter();
        StepShell();
        StepHunt();
        StepFires();
        while (_phase < Encounter.Phases.Length && Boss.HpFraction < Encounter.Phases[_phase].BelowHealth)
        {
            PhaseDef phase = Encounter.Phases[_phase++];
            _pace = phase.Pace;
            Turned |= phase.Turns;
            if (phase.Weather is not null) (_weather, _nextWeatherAt) = (phase.Weather, Time + phase.Weather.First);
            Emit(EventKind.Phase, Boss.Id, text: phase.Announce);
            for (int i = 0; i < Boss.Def.Abilities.Length; i++)
            {
                BossAbility a = Boss.Def.Abilities[i];
                if (a.FromPhase == _phase) Boss.AbilityReadyAt[i] = Time + a.First;
            }
            foreach (Piece piece in phase.OnEnter) piece.Run(this, Boss);
        }
        StepTurn();
        if (Time >= _nextRageAt)
        {
            if (Boss.FindAura(Fury.Id) is null) Emit(EventKind.Phase, Boss.Id, text: $"{Boss.Name} loses all patience!");
            _nextRageAt = Time + 5f;
            ApplyAura(Boss, Fury, Boss);
        }
    }

    /// <summary>True while busy casting.</summary>
    private bool StepAbilities(Enemy e)
    {
        if (e.Casting is not null)
        {
            if (Time < e.CastEndsAt) { Drag(e); return true; }
            BossAbility done = e.CastingAbility!;
            e.Casting = null;
            e.NextCastAt = Time + done.Holds;
            Emit(EventKind.CastDone, e.Id, e.CastTargetId, done.Spell.Id, school: done.Spell.School);
            foreach (Piece piece in done.OnFinish) piece.Run(this, e);
            if (done.Spell.Interruptible) BlameTheMissedKick();
            return true;
        }
        if (Time < e.NextCastAt) return false;

        BossAbility[] abilities = e.Def.Abilities;
        for (int i = 0; i < abilities.Length; i++)
        {
            BossAbility a = abilities[i];
            if (Time < e.AbilityReadyAt[i]) continue;
            if (e.IsBoss && (_phase < a.FromPhase || _phase > a.UntilPhase)) continue;
            Raider? target = null;
            if (a.Target != TargetRule.None)
            {
                PickTargets(a.Target, 1, e);
                if (_picked.Count == 0) continue;
                target = _picked[0];
            }
            e.AbilityReadyAt[i] = Time + a.Every * (e.IsBoss ? _pace : 1f);
            e.CastingAbility = a;
            BeginCast(e, a.Spell, target, a.Spell.CastTime);
            foreach (Piece piece in a.OnStart) piece.Run(this, e);
            return true;
        }
        return false;
    }

    /// <summary>Fills <see cref="_picked"/> with different living raiders.</summary>
    private void PickTargets(TargetRule rule, int count, Enemy by)
    {
        _picked.Clear();
        if (rule == TargetRule.Nearby)
        {
            // Not the tank, and not somebody at the other end of the room.
            foreach (Raider r in Raiders) if (r.Alive && r.Role != Role.Tank && Vector2.DistanceSquared(r.Pos, by.Pos) < 100f) _picked.Add(r);
            if (_picked.Count == 0) { PickTargets(TargetRule.RandomNonTank, count, by); return; }
        }
        if (rule == TargetRule.CurrentTank)
        {
            if (by.Target is { Alive: true } tank) _picked.Add(tank);
            return;
        }
        if (_picked.Count == 0) foreach (Raider r in Raiders)
        {
            if (r.Alive && (rule != TargetRule.RandomNonTank || r.Role != Role.Tank)) _picked.Add(r);
        }
        if (_picked.Count == 0 && rule == TargetRule.RandomNonTank) { PickTargets(TargetRule.Random, count, by); return; }
        if (rule == TargetRule.Farthest)
        {
            Vector2 from = by.Pos;
            _picked.Sort((a, b) =>
            {
                int order = Vector2.DistanceSquared(b.Pos, from).CompareTo(Vector2.DistanceSquared(a.Pos, from));
                return order != 0 ? order : a.Index - b.Index;
            });
        }
        else
        {
            for (int i = 0; i < Math.Min(count, _picked.Count); i++)
            {
                int j = _rng.Next(i, _picked.Count);
                (_picked[i], _picked[j]) = (_picked[j], _picked[i]);
            }
        }
        if (_picked.Count > count) _picked.RemoveRange(count, _picked.Count - count);
    }

    internal void DropZones(Zone z, Enemy by)
    {
        int count = z.Count[Tier];
        float turn = _rng.Next(2) == 0 ? 1f : -1f;
        float angle = Roll() * MathF.Tau;
        if (z.Place is Place.OnCaster or Place.Open)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 way = Geometry.Rotate(new Vector2(0, 1), angle + i * MathF.Tau / count);
                if (z.Opens.Length > 0) way = Geometry.Rotate(Geometry.DirectionOr(-by.Pos, by.Facing), (angle / MathF.Tau - 0.5f) * 1.2f); // towards the middle, where people are and everybody sees it
                Vector2 at = z.Place == Place.Open ? ClampToArena(by.Pos + way * (by.Reach + z.Radius + 1.5f + Roll() * 2.5f)) : by.Pos;
                AddZone(z, by, at, way, turn, null);
            }
            return;
        }
        if (z.Target == TargetRule.CurrentTank && by.CastTarget is Raider aimed) { _picked.Clear(); _picked.Add(aimed); }
        else PickTargets(z.Target, count, by);
        foreach (Raider r in _picked)
        {
            Vector2 way = Geometry.DirectionOr(r.Pos - by.Pos, by.Facing);
            Vector2 at = z.Place switch { Place.Aimed => by.Pos, Place.Near => ClampToArena(r.Pos + Geometry.Rotate(new Vector2(0, Roll() * 4.5f), Roll() * MathF.Tau)), _ => r.Pos };
            AddZone(z, by, at, way, turn, z.Place == Place.Carried ? r : null);
            if (z.Mark is not null) ApplyAura(r, z.Mark, by);
        }
    }

    private void AddZone(Zone z, Enemy by, Vector2 at, Vector2 way, float turn, Raider? carrier)
    {
        float impact = z.WithCast ? by.CastEndsAt : Time + z.Delay;
        Unit? follow = carrier is not null ? carrier : z.TurnRate != 0f ? by : null;
        var noticed = new float[Raiders.Count];
        Array.Fill(noticed, -1f);
        // More circles at once means each one missed costs less.
        float miss = z.MissDamage * _tuning.Mechanics * MathF.Sqrt(z.Count.Five / (float)z.Count[Tier]);
        var h = new Hazard
        {
            Id = _nextHazardId++, SpellId = z.Id, Name = z.Name, School = z.School, Shape = z.Shape, Center = at,
            Radius = z.Radius, InnerRadius = z.InnerRadius, Direction = way, HalfAngle = z.HalfAngle, HalfWidth = z.HalfWidth,
            Gaps = z.Gaps, GrowSpeed = z.GrowSpeed, TurnRate = z.TurnRate * turn, FollowId = follow?.Id, Follow = follow,
            SpawnedAt = Time, ImpactAt = impact, ExpiresAt = impact + z.Lasts, TurnsBackAt = z.TurnsBack > 0f ? impact + z.TurnsBack : float.MaxValue,
            ImpactDamage = z.Damage * _tuning.Mechanics, BurnPerSecond = z.Burn * _tuning.Mechanics,
            Soak = z.Soak, SoakNeeded = z.Soak ? HowManyToSoak(z) : 0, SoakMissDamage = miss,
            NoticedAt = noticed, Rock = z.Rock, Dazzles = z.Dazzles, Leaves = z.Leaves, Shelters = z.Shelters,
            Feeds = z.Feeds, Sprouts = z.Sprouts, Rises = z.Rises, Opens = z.Opens, Among = z.Count[Tier],
        };
        Hazards.Add(h);
        NoticeFire(h);
        if (z.Lands) TakeOff(by, h);
        Emit(EventKind.HazardSpawn, by.Id, carrier?.Id, h.Name, duration: h.ImpactAt - Time, hazard: h.Id, school: h.School);
    }

    /// <summary>Marks that call for the whole raid ask for fewer once people have fallen.</summary>
    private int HowManyToSoak(Zone z)
    {
        int needed = z.SoakNeeded[Tier];
        if (z.Place != Place.Carried) return needed;
        int alive = 0;
        foreach (Raider r in Raiders) if (r.Alive) alive++;
        return Math.Clamp((int)MathF.Ceiling(needed * alive / (float)Raiders.Count), 1, needed);
    }

    private void StepHazards()
    {
        for (int i = 0; i < Hazards.Count; i++)
        {
            Hazard h = Hazards[i];
            if (h.Follow is { Alive: false })
            {
                Hazards.RemoveAt(i--); // a mark dies with its carrier
                continue;
            }
            if (h.TurnsBackAt < float.MaxValue) TurnBack(h);
            h.Advance(Dt);
            if (h.SoulOf is not null && !h.Impacted)
            {
                Float(h);
                if (!h.Impacted && Time >= h.ImpactAt) { h.Impacted = true; EatSoul(h); }
                if (h.Impacted) Hazards.RemoveAt(i--);
                continue;
            }
            if (h.Soak) h.SoakersInside = CountInside(h);
            if (!h.Impacted)
            {
                if (Time < h.ImpactAt) continue;
                h.Impacted = true;
                Emit(EventKind.HazardImpact, Boss.Id, text: h.Name, hazard: h.Id, school: h.School);
                if (h.Soak) ResolveSoak(h);
                else if (h.Dazzles) Glare(h);
                else if (!h.Expanding) Impact(h);
                if (h.Rock) SetDown(h);
                if (h.Sprouts is not null) Sprout(h);
                if (h.Aims is not null) Rush(h);
            }
            else if (h.Expanding) Sweep(h);
            else if (h.Dazzles) Glare(h);
            else if (h.BurnPerSecond > 0f && _tick % 10 == 0) Burn(h);
            if (Time >= h.ExpiresAt) Hazards.RemoveAt(i--);
        }
    }

    private int CountInside(Hazard h)
    {
        int n = 0;
        foreach (Raider r in Raiders) if (r.Alive && h.Contains(r.Pos)) n++;
        return n;
    }

    /// <summary>(Nearly) everybody is wanted somewhere, and this raider is not there yet: in the light that all have to share, as long as too few are in it, or behind a rock.</summary>
    public bool IsMissing(Raider r)
    {
        if (!r.Alive) return false;
        int alive = 0;
        foreach (Raider o in Raiders) if (o.Alive) alive++;
        bool wanted = false;
        foreach (Hazard h in Hazards)
        {
            if (!h.Soak || h.Impacted || !(h.Cover || h.SoakNeeded * 5 >= alive * 4)) continue; // four of five are as good as everybody
            if (h.Contains(r.Pos)) return false;
            int there = 0;
            foreach (Raider o in Raiders) if (o.Alive && h.Contains(o.Pos)) there++;
            if (h.Cover || there < Math.Min(h.SoakNeeded, alive)) wanted = true;
        }
        return wanted;
    }

    private void Impact(Hazard h)
    {
        if (h.ImpactDamage <= 0f) return;
        foreach (Raider r in Raiders)
        {
            if (!r.Alive || !h.Contains(r.Pos)) continue;
            if (h.Spread && h.Follow != r) BlameTheCarrier(r, (Raider)h.Follow!);
            bool theirs = h.Follow == r || IsTheirJob(r, h);
            if (theirs) Hurt(r, h.ImpactDamage, Boss, h.Name, h.School);
            else HurtCareless(r, h.ImpactDamage, Boss, h.Name, h.School);
            if (h.Leaves is not null && h.Follow != r && r.Alive) ApplyAura(r, h.Leaves, Boss);
        }
    }

    /// <summary>An expanding ring hits each raider at most once, as it passes.</summary>
    private void Sweep(Hazard h)
    {
        foreach (Raider r in Raiders)
        {
            ulong bit = 1UL << r.Index;
            if (!r.Alive || (h.Struck & bit) != 0 || !h.Contains(r.Pos)) continue;
            h.Struck |= bit;
            HurtCareless(r, h.ImpactDamage, Boss, h.Name, h.School);
        }
    }

    private void Burn(Hazard h)
    {
        foreach (Raider r in Raiders)
        {
            if (!r.Alive || !h.Contains(r.Pos)) continue;
            HurtCareless(r, h.BurnPerSecond * 0.5f, Boss, h.Name, h.School);
        }
    }

    private void ResolveSoak(Hazard h)
    {
        int inside = h.SoakersInside;
        Emit(EventKind.Soaked, Boss.Id, text: h.SpellId, amount: inside, hazard: h.Id, school: h.School);
        if (h.Cover) { HitTheUncovered(h); return; }
        float share = h.ImpactDamage / Math.Max(1, inside);
        // One missing is already bad; nobody at all is much worse.
        float punishment = inside >= h.SoakNeeded ? 0f : h.SoakMissDamage * (0.4f + 0.6f * (1f - inside / (float)h.SoakNeeded));
        foreach (Raider r in Raiders)
        {
            if (!r.Alive) continue;
            float hit = punishment + (h.Contains(r.Pos) ? share : 0f);
            if (hit > 0f) Hurt(r, hit, Boss, h.Name, h.School);
        }
        if (punishment > 0f) BlameTheEmptySoak(h);
        if (inside < h.SoakNeeded && h.Rises is not null) Rise(h);
        if (inside >= h.SoakNeeded && h.Opens.Length > 0) PullDown(h);
    }

    internal void HitEverybody(HitRaid hit, Enemy by)
    {
        foreach (Raider r in Raiders)
        {
            if (!r.Alive) continue;
            Hurt(r, hit.Damage * (hit.Steady ? _tuning.Attrition : _tuning.Mechanics * Braced(r)), by, hit.Name, hit.School);
            if (r.Alive && hit.Aura is not null) ApplyAura(r, hit.Aura, by);
        }
    }

    internal void HitCastTarget(HitTarget hit, Enemy by)
    {
        if (by.CastTarget is not Raider { Alive: true } target) return;
        if (hit.Damage > 0f) Hurt(target, hit.Damage * _tuning.Tank * Braced(target), by, hit.Name, hit.School);
        AuraDef? aura = _tanks < 2 && hit.SoloAura is not null ? hit.SoloAura : hit.Aura;
        if (target.Alive && aura is not null) ApplyAura(target, aura, by);
    }

    internal void SummonAdds(Summon summon)
    {
        int alive = 0;
        foreach (Enemy e in Enemies) if (e is { IsBoss: false, Alive: true, Def.Twin: false }) alive++;
        int wanted = summon.Count[Tier], count = Math.Min(wanted, MaxAdds - alive);
        // A wave takes the same share of the raid's attention at every size.
        float health = summon.Add.Health * DamageDealers[Tier] / DamageDealers[0] * summon.Count.Five / wanted;
        float offset = Roll() * MathF.Tau;
        for (int i = 0; i < count; i++)
        {
            Enemy add = NewEnemy($"add{_nextAddId++}", summon.Add, health * Encounter.Hardness, false);
            add.Pos = Geometry.Rotate(new Vector2(0, ArenaRadius - 4f), offset + i * MathF.Tau / count);
            add.NextSwingAt = Time + 2f;
            Enemies.Add(add);
            _byId[add.Id] = add;
            Emit(EventKind.AddSpawn, add.Id);
        }
        if (count > 0) NoticeAdds();
        if (count > 0 && summon.LeavesOpen.Length > 0) _opensWith = summon.LeavesOpen;
    }

    private string _opensWith = "";

    /// <summary>The wave that kept him going is dead: this is the time to hit him with everything.</summary>
    private void StepOpening()
    {
        if (_opensWith.Length == 0 || Boss.Airborne) return;
        foreach (Enemy e in Enemies) if (e is { IsBoss: false, Alive: true }) return;
        Emit(EventKind.Phase, Boss.Id, text: _opensWith);
        _opensWith = "";
        Daze(Boss);
    }

    internal void ThrowBack(Enemy by, float distance)
    {
        const float airtime = 0.5f;
        foreach (Raider r in Raiders)
        {
            if (!r.Alive || r.Firm) continue;
            Vector2 away = Geometry.DirectionOr(r.Pos - by.Pos, new Vector2(0, 1));
            float thrown = distance * (1f - 1.2f * Prepared(r, CallKind.Brace));
            r.KnockVelocity = away * (thrown / airtime);
            r.KnockedUntil = Time + airtime;
            r.Facing = -away;
            CancelCast(r);
            Emit(EventKind.Knockback, by.Id, r.Id, by.Casting?.Id, thrown, airtime);
        }
    }

    internal void MendTheBoss(Enemy by, float share, string what)
    {
        int helpers = 0;
        foreach (Enemy e in Enemies) if (e.Alive && ReferenceEquals(e.Def, by.Def)) helpers++;
        float real = MathF.Min(Boss.MaxHp * share / Math.Max(1, helpers), Boss.MaxHp - Boss.Hp);
        Boss.Hp += real;
        Emit(EventKind.Heal, by.Id, Boss.Id, what, real);
    }

    private Enemy NewEnemy(string id, EnemyDef def, float health, bool boss)
    {
        var e = new Enemy
        {
            Id = id, Name = def.Name, Def = def, IsBoss = boss, MaxHp = health, Hp = health,
            MeleeDamage = def.MeleeDamage * _tuning.Tank, Anger = boss ? [] : new float[MaxRaiders], AbilityReadyAt = new float[def.Abilities.Length],
        };
        for (int i = 0; i < def.Abilities.Length; i++) e.AbilityReadyAt[i] = Time + def.Abilities[i].First;
        return e;
    }

    private const float TurnSpeed = 3.2f; // radians a second

    /// <summary>A boss has weight: he turns, he does not flip.</summary>
    private void StepEnemy(Enemy e)
    {
        Vector2 faced = e.Facing;
        ActAsEnemy(e);
        if (e.IsBoss) e.Facing = Geometry.Rotate(faced, Math.Clamp(AngleBetween(faced, e.Facing), -TurnSpeed * Dt, TurnSpeed * Dt));
    }

    private void ActAsEnemy(Enemy e)
    {
        if (e.Def.Twin) { StepTwin(e); return; }
        e.Moving = false; // unless there is a way to go
        if (e.Def.Still || StepJump(e) || Time < _dazedUntil) return;
        if (e.Stunned || StepAbilities(e)) return;
        if (e.Target is not { Alive: true }) e.Target = PickVictim(e);
        if (e.Target is not Raider target) return;

        float reach = e.IsBoss ? e.Reach + 0.6f : e.Reach;
        if (Vector2.DistanceSquared(e.Pos, target.Pos) > reach * reach)
        {
            // A heroic boss catches up after losing a full swing to kiting.
            float pace = e.Speed * e.SpeedMod;
            if (e.IsBoss && Encounter.Difficulty != Difficulty.Normal && Time > e.NextSwingAt + e.Def.SwingEvery)
                pace = MathF.Max(pace, 1.5f * RunSpeed);
            MoveToward(e, target.Pos, pace, reach - 0.4f);
            return;
        }
        Face(e, target.Pos);
        if (Time < e.NextSwingAt) return;
        e.NextSwingAt = Time + e.Def.SwingEvery * (e.IsBoss ? _pace : 1f);
        Emit(EventKind.Swing, e.Id, target.Id);
        Hurt(target, e.MeleeDamage * (0.9f + Roll() * 0.2f), e, "Strike", School.Physical);
    }

    private Raider? PickVictim(Enemy e)
    {
        if (e.Def.Fixates)
        {
            if (e.Def.Hunts && PreyOfThePack(e) is Raider prey) return prey;
            PickTargets(TargetRule.RandomNonTank, 1, e);
            return _picked.Count > 0 ? _picked[0] : null;
        }
        // The boss turns to a tank while there is one. Helpers go for healers first, then for the other soft ones.
        Raider? best = null;
        float bestScore = float.MaxValue;
        foreach (Raider r in Raiders)
        {
            if (!r.Alive) continue;
            float score = Vector2.DistanceSquared(r.Pos, e.Pos) 
                + (e.IsBoss ? r.Role == Role.Tank ? 0f : 10000f : r.Role switch { Role.Healer => 0f, Role.Tank => 20000f, _ => 10000f });
            if (score < bestScore) (best, bestScore) = (r, score);
        }
        return best;
    }
}
