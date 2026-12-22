using System.Numerics;

namespace RaidFight.Sim;

/// <summary>
/// The live boss fight. Advances in fixed steps, accepts orders at any moment, and is
/// deterministic: the same seed and the same orders at the same times replay identically.
/// </summary>
public sealed partial class Fight
{
    public const float Dt = 0.05f;
    public const float ArenaRadius = 19f;
    public const float RunSpeed = 6.5f;
    public const float BossReach = 4.2f;

    private readonly Random _rng;
    private readonly List<(float At, Order Order)> _pending = new();
    private int _tick;
    private int _nextHazardId;
    private int _nextAddId;

    public float Time => _tick * Dt;
    public List<Raider> Raiders { get; } = new();
    public List<Enemy> Enemies { get; } = new();
    public Enemy Boss => Enemies[0];
    public List<Hazard> Hazards { get; } = new();
    public List<FightEvent> Events { get; } = new(); // events of the most recent step
    public bool Over { get; private set; }
    public bool Won { get; private set; }

    public Fight(int seed, IEnumerable<RaiderDef> raid)
    {
        _rng = new Random(seed);
        Enemies.Add(new Enemy
        {
            Id = "boss", Name = Encounter.BossName, MaxHp = Encounter.BossHp, Hp = Encounter.BossHp,
            Pos = new Vector2(0, -2), Facing = new Vector2(0, 1), IsBoss = true, Speed = 3f, MeleeDamage = 108f,
        });

        int ranged = 0;
        foreach (RaiderDef def in raid)
        {
            Vector2 home = def.Role switch
            {
                Role.Tank => new Vector2(0, 1),
                Role.Melee => new Vector2(-0.5f, -1),
                _ => Rotate(new Vector2(0, 1), ranged++ * 0.75f - 0.75f) * 11f,
            };
            Raiders.Add(new Raider
            {
                Id = def.Id, Name = def.Name, Def = def, MaxHp = def.MaxHp, Hp = def.MaxHp,
                HomeOffset = home, Facing = new Vector2(0, -1),
                Pos = def.Role is Role.Tank or Role.Melee
                    ? new Vector2(def.Role == Role.Tank ? 0 : 2.5f, 9)
                    : Boss.Pos + home + new Vector2(0, 3),
                NextStrafeAt = 3f + Roll() * 4f,
            });
        }
    }

    public Unit? Find(string? id) =>
        id is null ? null : (Unit?)Raiders.FirstOrDefault(r => r.Id == id) ?? Enemies.FirstOrDefault(e => e.Id == id);

    /// <summary>Tell a raider what to do. They hear it now and act after a short, personal delay.</summary>
    public void Issue(Order order)
    {
        if (Find(order.RaiderId) is not Raider { Alive: true } raider || Over) return;
        float delay = 0.1f + (1f - raider.Def.Personality.Discipline) * 0.9f + raider.Stress * 0.3f;
        _pending.Add((Time + delay, order));
    }

    public void Step()
    {
        Events.Clear();
        if (Over) return;
        _tick++;

        ApplyDueOrders();
        StepEncounter();
        StepHazards();
        foreach (Raider raider in Raiders)
        {
            if (raider.Alive) StepRaider(raider);
        }
        foreach (Enemy enemy in Enemies.ToArray())
        {
            if (enemy.Alive) StepEnemy(enemy);
        }

        Separate();
        if (!Boss.Alive) End(won: true);
        else if (Raiders.All(r => !r.Alive)) End(won: false);
    }

    private void End(bool won)
    {
        Over = true;
        Won = won;
        Emit(won ? EventKind.Victory : EventKind.Wipe, won ? "raid" : "boss");
    }

    private void ApplyDueOrders()
    {
        for (int i = 0; i < _pending.Count; i++)
        {
            (float at, Order order) = _pending[i];
            if (at > Time) continue;
            _pending.RemoveAt(i--);
            if (Find(order.RaiderId) is not Raider { Alive: true } raider) continue;

            bool followed = true;
            string line = "On it!";
            switch (order.Kind)
            {
                case OrderKind.Move:
                    raider.OrderedSpot = ClampToArena(order.Point);
                    raider.Escape = null;
                    CancelCast(raider);
                    line = "Moving!";
                    break;
                case OrderKind.Interrupt:
                    followed = TryInterrupt(raider);
                    line = followed ? "Kicked it!" : "Can't kick!";
                    break;
                case OrderKind.Defensive:
                    followed = TryDefensive(raider);
                    line = followed ? "Shield up!" : "Not ready!";
                    break;
                case OrderKind.Focus:
                    followed = Find(order.TargetId) is Enemy { Alive: true };
                    if (followed) raider.FocusId = order.TargetId;
                    line = followed ? "Switching!" : "It's dead!";
                    break;
            }
            Emit(EventKind.Callout, raider.Id, text: line);
            if (followed) Emit(EventKind.OrderFollowed, raider.Id, text: order.Kind.ToString());
        }
    }

    private void StepHazards()
    {
        for (int i = 0; i < Hazards.Count; i++)
        {
            Hazard h = Hazards[i];
            if (!h.Impacted && Time >= h.ImpactAt)
            {
                h.Impacted = true;
                Emit(EventKind.HazardImpact, "boss", hazard: h.Id, text: h.Name);
                foreach (Raider r in Raiders.Where(r => r.Alive && h.Contains(r.Pos)))
                {
                    if (h.Shape != HazardShape.Cone || r.Role != Role.Tank) r.AvoidableTaken += h.ImpactDamage;
                    Hurt(r, h.ImpactDamage, "boss", h.Name);
                }
            }
            else if (h.Impacted && h.BurnPerSecond > 0f && _tick % 10 == 0)
            {
                foreach (Raider r in Raiders.Where(r => r.Alive && h.Contains(r.Pos)))
                {
                    r.AvoidableTaken += h.BurnPerSecond * 0.5f;
                    Hurt(r, h.BurnPerSecond * 0.5f, "boss", "Lingering Fire");
                }
            }
            if (Time >= h.ExpiresAt) Hazards.RemoveAt(i--);
        }
    }

    // ---- shared helpers -------------------------------------------------------------------

    private void Hurt(Unit target, float amount, string sourceId, string what)
    {
        if (!target.Alive) return;
        if (target is Raider r)
        {
            if (r.Role == Role.Tank) amount *= 0.55f;
            if (Time < r.DefensiveUntil) amount *= 0.4f;
            r.Stress = MathF.Min(1f, r.Stress + amount / r.MaxHp * (1.2f - r.Def.Personality.Composure));
        }
        else if (Find(sourceId) is Raider dealer)
        {
            dealer.DamageDone += MathF.Min(amount, target.Hp);
        }
        target.Hp = MathF.Max(0f, target.Hp - amount);
        Emit(EventKind.Damage, sourceId, target.Id, what, amount);
        if (target.Alive) return;
        if (target.Casting is not null) CancelCast(target);
        target.Moving = false;
        Emit(EventKind.Death, target.Id);
    }

    private void Heal(Raider target, float amount, Raider healer, string what)
    {
        if (!target.Alive) return;
        float real = MathF.Min(amount, target.MaxHp - target.Hp);
        target.Hp += real;
        healer.HealingDone += real;
        Emit(EventKind.Heal, healer.Id, target.Id, what, real);
    }

    private void BeginCast(Unit who, SpellDef spell, Unit? target)
    {
        who.Casting = spell;
        who.CastStartedAt = Time;
        who.CastEndsAt = Time + spell.CastTime;
        who.CastTargetId = target?.Id;
        who.Moving = false;
        if (target is not null) Face(who, target.Pos);
        Emit(EventKind.CastStart, who.Id, target?.Id, spell.Id, duration: spell.CastTime);
    }

    private void CancelCast(Unit who)
    {
        if (who.Casting is null) return;
        Emit(EventKind.CastCancelled, who.Id, text: who.Casting.Id);
        who.Casting = null;
    }

    private bool MoveToward(Unit who, Vector2 spot, float speed, float tolerance = 0.15f)
    {
        Vector2 d = spot - who.Pos;
        float dist = d.Length();
        if (dist <= tolerance)
        {
            who.Moving = false;
            return true;
        }
        if (who.Casting is not null) CancelCast(who);
        who.Moving = true;
        who.Facing = d / dist;
        who.Pos = ClampToArena(who.Pos + d / dist * MathF.Min(speed * Dt, dist));
        return false;
    }

    private void Separate()
    {
        for (int i = 0; i < Raiders.Count; i++)
        for (int j = i + 1; j < Raiders.Count; j++)
        {
            Raider a = Raiders[i], b = Raiders[j];
            if (!a.Alive || !b.Alive || a.Casting is not null || b.Casting is not null) continue;
            Vector2 d = b.Pos - a.Pos;
            float dist = d.Length();
            if (dist is >= 1f or < 0.001f) continue;
            Vector2 push = d / dist * (1f - dist) * 0.1f;
            a.Pos = ClampToArena(a.Pos - push);
            b.Pos = ClampToArena(b.Pos + push);
        }
    }

    private void Emit(EventKind kind, string source, string? target = null, string? text = null,
        float amount = 0f, float duration = 0f, int hazard = -1) =>
        Events.Add(new FightEvent(Time, kind, source, target, text, amount, duration, hazard));

    private float Roll() => (float)_rng.NextDouble();

    private static void Face(Unit who, Vector2 at)
    {
        Vector2 d = at - who.Pos;
        if (d.LengthSquared() > 0.001f) who.Facing = Vector2.Normalize(d);
    }

    private static Vector2 Rotate(Vector2 v, float a) =>
        new(v.X * MathF.Cos(a) - v.Y * MathF.Sin(a), v.X * MathF.Sin(a) + v.Y * MathF.Cos(a));

    private static Vector2 ClampToArena(Vector2 p) =>
        p.Length() > ArenaRadius ? Vector2.Normalize(p) * ArenaRadius : p;
}
