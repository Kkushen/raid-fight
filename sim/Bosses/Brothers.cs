using System.Numerics;

namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>
/// The seventh boss is two. The tank holds Dorn, and Krag charges through everybody he can reach. The one he aims at
/// decides where he runs. If he hits nothing but people, he turns round and comes again. If they stand behind Dorn, he
/// runs into his own brother, and both are open to everything for a while.
/// </summary>
public static class Brothers
{
    internal static readonly EnemyDef Krag = new("krag", "Krag", 1f) { Speed = 5f, Reach = 3f, Twin = true };

    public static readonly EncounterDef Boss = new("brothers", "Krag and Dorn", "The north road",
        new("dorn", "Krag and Dorn", 2625f)
        {
            Speed = 3.2f, Reach = 3.4f, MeleeDamage = 10.5f, SwingEvery = 2f,
            Abilities =
            [
                FourStrikes(9f, 20f) with { UntilPhase = 0 },
                Stampede(9.2f, 42f) with { FromPhase = 1, UntilPhase = 1 },
                FourStrikes(31f, 42f) with { FromPhase = 1, UntilPhase = 1 },
                Stampede(9.2f, 43f, runs: 4, holds: 21f) with { FromPhase = 2 },
                FourStrikes(32.5f, 43f) with { FromPhase = 2 },
            ],
        })
    {
        Intro = "Two brothers. Dorn hits, and Krag runs people down.",
        Story = "Krag and Dorn robbed the north road and hung the toll keepers from their own gate. They were looking for whoever had killed their brother Brannoch. Then the twenty came up the road and saved them the trouble.",
        Briefing =
        [
            "Four Strikes: Dorn winds up for 2.4 seconds, then hits the tank four times in a row. Cannot be interrupted.",
            "Stampede: Krag aims at a random raider for 5.5 seconds and then charges along that line. Whoever stands in it takes damage, and 35% more damage from then on, for 60 seconds. He charges up to three times, and below 35% up to four times.",
            "Collision [Stun]: If Dorn stands between Krag and his target, Krag runs into him. Both are stunned for 8 seconds and take double damage, and the charges end.",
        ],
        Phases = [new(0.75f, "Krag has seen enough!") { OnEnter = [new Join(Krag)] }, new(0.35f, "The brothers are furious!") { Turns = true, Pace = 0.9f }],
        EnrageAt = 139f,
        Hardnesses = [1f, 2.1f, 2.7f],
        Harder = b => b.Change("stampede", "Heroic, Stampede: Krag joins at 95% health instead of 75%.", a => a) with { Phases = [b.Phases[0] with { BelowHealth = 0.95f }, .. b.Phases[1..]] },
        Asks = false,
        Tuning = TunedForFive(3.28f, 4.49f, 1.402f, 4.481f),
        Drops = new(["Warchief's Wall", "Older Brother's Fist", "Younger Brother's Knives", "Horn-Tipped Bow", "Staff of the Bad News"], ["Warchief's Red Plate", "Hide of the Third Brother", "Smoke-Cured Robes"],
            ["Hoof-Dented Greaves", "Stampede Leathers", "Leggings for Standing Behind Someone"], ["Ring They Fought Over", "Band of the Other One"],
            [("Tooth, Lent by Dorn", Quirk.KillRush), ("Letter About Brannoch", Quirk.Unshaken)]),
    };

    private static BossAbility Stampede(float first, float every, int runs = 3, float holds = 17f) => new(new("stampede", "Stampede", Physical, 1.4f), first, every)
    {
        Holds = holds, OnFinish = [new Charge("stampede", "Stampede", Physical, 40f) { Leaves = Trampled, Runs = runs }],
    };

    private static AuraDef Trampled => new("trampled", "Trampled", Physical, 60f) { Harmful = true, MaxStacks = 3, DamageTaken = 1.35f };

    private static BossAbility FourStrikes(float first, float every) => new(new("four_strikes", "Four Strikes", Physical, 2.4f) { Danger = Danger.TankHit }, first, every)
    {
        Target = TargetRule.CurrentTank, Holds = 8f, OnFinish = [new Flurry("Four Strikes", Physical, 14f, 4, 0.35f)],
    };
}

/// <summary>A second boss who shares the health of the first. Nobody can hurt him, and nobody has to hold him.</summary>
public sealed record Join(EnemyDef Who) : Piece
{
    internal override void Run(Fight fight, Enemy by) => fight.Arrive(this);
}

/// <summary>The twin aims at somebody, and then runs along that line.</summary>
public sealed record Charge(string Id, string Name, School School, float Damage) : Piece
{
    public AuraDef? Leaves { get; init; }
    public int Runs { get; init; } = 3;
    internal override void Run(Fight fight, Enemy by) => fight.TakeAim(this);
}

/// <summary>Several quick blows for whoever the cast was aimed at.</summary>
public sealed record Flurry(string Name, School School, float Damage, int Times, float Every) : Piece
{
    internal override void Run(Fight fight, Enemy by) => fight.Rain(this, by);
}

public sealed partial class Fight
{
    private const float AimFor = 5.5f, AimAgainFor = 3.4f, LocksBefore = 0.5f, ChargeSpeed = 26f, ChargeWidth = 1.7f, DazedFor = 8f;

    private static readonly AuraDef Dazed = new("dazed", "Dazed", Physical, DazedFor) { Harmful = true, DamageTaken = 2f };

    /// <summary>They lie there, cannot do anything, and take double damage.</summary>
    private void Daze(params Enemy[] who)
    {
        _dazedUntil = Time + DazedFor;
        CancelCast(Boss);
        Boss.NextCastAt = MathF.Max(Boss.NextCastAt, _dazedUntil + 1f);
        foreach (Enemy e in who) ApplyAura(e, Dazed, e);
    }

    private readonly List<(float At, Flurry Blow, Enemy By, Raider On)> _blows = new();
    private Vector2 _rushTo;
    private float _rushUntil, _dazedUntil;
    private bool _crashes;
    private int _runs;                           // how often he has charged since Dorn called him
    private Charge? _charge;

    private Enemy? Twin()
    {
        foreach (Enemy e in Enemies) if (e.Def.Twin) return e;
        return null;
    }

    private Hazard? Aimed()
    {
        foreach (Hazard h in Hazards) if (h.Aims is not null && !h.Impacted) return h;
        return null;
    }

    internal void Arrive(Join who)
    {
        Enemy twin = NewEnemy($"add{_nextAddId++}", who.Who, Boss.MaxHp, false);
        twin.Hp = Boss.Hp;
        twin.Pos = Geometry.Rotate(new Vector2(0, ArenaRadius - 2f), Roll() * MathF.Tau);
        Enemies.Add(twin);
        _byId[twin.Id] = twin;
        Emit(EventKind.AddSpawn, twin.Id);
    }

    internal void TakeAim(Charge c)
    {
        _runs = 0;
        _charge = c;
        TakeAim(c, AimFor);
    }

    private void TakeAim(Charge c, float lasts)
    {
        _runs++;
        if (Twin() is not Enemy twin) return;
        PickTargets(TargetRule.RandomNonTank, 1, twin);
        if (_picked.Count == 0) return;
        Raider at = _picked[0];
        var noticed = new float[Raiders.Count];
        Array.Fill(noticed, -1f);
        var h = new Hazard
        {
            Id = _nextHazardId++, SpellId = c.Id, Name = c.Name, School = c.School, Shape = HazardShape.Line, Center = twin.Pos,
            Direction = Geometry.DirectionOr(at.Pos - twin.Pos, twin.Facing), Radius = ArenaRadius * 2f, HalfWidth = ChargeWidth,
            SpawnedAt = Time, ImpactAt = Time + lasts, ExpiresAt = Time + lasts + 0.1f, ImpactDamage = c.Damage * _tuning.Mechanics,
            NoticedAt = noticed, Aims = at, Leaves = c.Leaves,
        };
        Hazards.Add(h);
        AimAgain(h, twin);
        ApplyAura(at, new AuraDef("stampede_mark", "Krag Wants You", c.School, lasts) { Harmful = true }, twin);
        Emit(EventKind.HazardSpawn, twin.Id, at.Id, h.Name, duration: lasts, hazard: h.Id, school: h.School);
    }

    /// <summary>He follows his victim with his eyes. The line ends at Dorn if Dorn is in the way.</summary>
    private void AimAgain(Hazard h, Enemy twin)
    {
        if (h.Aims is { Alive: true } at) h.Direction = Geometry.DirectionOr(at.Pos - twin.Pos, h.Direction);
        twin.Facing = h.Direction;
        Vector2 d = Boss.Pos - twin.Pos;
        float along = Vector2.Dot(d, h.Direction), off = MathF.Abs(d.X * h.Direction.Y - d.Y * h.Direction.X);
        float victim = h.Aims is { Alive: true } v ? Vector2.Dot(v.Pos - twin.Pos, h.Direction) : float.MaxValue;
        _crashes = off < ChargeWidth + 0.6f && along > 0f && victim > along;
        h.Radius = _crashes ? along : ArenaRadius * 2f;
    }

    /// <summary>The twin: walks to a new place between charges, aims, runs, and lies there with his brother.</summary>
    private void StepTwin(Enemy e)
    {
        e.Hp = Boss.Hp;
        e.Moving = false;
        if (Time < _dazedUntil) return;
        if (Time < _rushUntil)
        {
            MoveToward(e, _rushTo, ChargeSpeed, 0.1f);
            if (Time + Dt < _rushUntil) return;
            if (!_crashes)
            {
                if (_runs < _charge!.Runs) TakeAim(_charge!, AimAgainFor);
                return;
            }
            Daze(e, Boss);
            Emit(EventKind.Phase, Boss.Id, text: "They ran into each other!");
            return;
        }
        if (Aimed() is Hazard h)
        {
            if (h.ImpactAt - Time > LocksBefore) AimAgain(h, e);
            return;
        }
        // Back to the edge, on the side he is on.
        Vector2 edge = Geometry.DirectionOr(e.Pos, new Vector2(0, 1)) * (ArenaRadius - 2f);
        if (MoveToward(e, edge, e.Speed, 0.3f)) Face(e, Boss.Pos);
    }

    /// <summary>The line has gone off: everybody in it was hit, and now he runs it.</summary>
    private void Rush(Hazard h)
    {
        if (Twin() is not Enemy twin) return;
        float far = _crashes ? MathF.Max(0f, h.Radius - Boss.Reach * 0.6f) : ArenaRadius * 2f;
        _rushTo = twin.Pos + h.Direction * far;
        if (_rushTo.LengthSquared() > ArenaRadius * ArenaRadius)
        {
            // where the line leaves the arena
            float b = Vector2.Dot(twin.Pos, h.Direction), c = twin.Pos.LengthSquared() - ArenaRadius * ArenaRadius;
            _rushTo = twin.Pos + h.Direction * (-b + MathF.Sqrt(MathF.Max(0f, b * b - c)));
        }
        float takes = MathF.Max(0.15f, Vector2.Distance(twin.Pos, _rushTo) / ChargeSpeed);
        _rushUntil = Time + takes;
        Emit(EventKind.Leap, twin.Id, text: h.SpellId, amount: takes * ChargeSpeed, duration: takes, school: h.School);
    }

    private static Vector2 BehindFrom(Vector2 boss, Vector2 charger, float far, float side)
    {
        Vector2 way = Geometry.DirectionOr(boss - charger, new Vector2(0, 1));
        return boss + way * far + Geometry.Rotate(way, MathF.PI / 2f) * side;
    }

    /// <summary>A place where Dorn stands between them and Krag.</summary>
    private Vector2 BehindTheBrother(Raider r, Enemy twin) => ClampToArena(BehindFrom(Boss.Pos, twin.Pos, Boss.Reach + 0.4f + r.Index / 3, (r.Index % 3 - 1) * 0.9f));

    /// <summary>Some marked raiders think of Dorn by themselves. A warning helps.</summary>
    private void Lure(Raider r, Hazard h)
    {
        if (Twin() is not Enemy twin || Roll() > 0.05f + 0.35f * r.Def.Personality.Awareness + 0.6f * Prepared(r, CallKind.Dodge)) return;
        r.Duty = null;
        r.FormationSpot = BehindTheBrother(r, twin);
        r.FormationUntil = h.ImpactAt + 0.1f;
        Say(r, Moment.Marked);
    }

    // ---- several blows in a row -----------------------------------------------------------------

    internal void Rain(Flurry f, Enemy by)
    {
        if (by.CastTarget is not Raider { Alive: true } on) return;
        for (int i = 0; i < f.Times; i++) _blows.Add((Time + i * f.Every, f, by, on));
    }

    private void StepBlows()
    {
        for (int i = 0; i < _blows.Count; i++)
        {
            (float at, Flurry blow, Enemy by, Raider on) = _blows[i];
            if (Time < at) continue;
            _blows.RemoveAt(i--);
            if (by.Alive && on.Alive) Hurt(on, blow.Damage * _tuning.Tank * Braced(on), by, blow.Name, blow.School);
        }
    }
}
