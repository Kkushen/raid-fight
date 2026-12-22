using System.Numerics;

namespace RaidFight.Sim;

/// <summary>Tuning for the first boss. Everything about the encounter lives in this file.</summary>
public static class Encounter
{
    public const string BossName = "Morvane, the Ashbound";
    public const float BossHp = 21000f;

    public static readonly SpellDef Slam = new("slam", "Cinder Slam", 2.4f, 13f, 14f, 420f);
    public static readonly SpellDef Embers = new("embers", "Falling Embers", 1.2f, 15f, 40f, 260f);
    public static readonly SpellDef Scorch = new("scorch", "Soul Scorch", 3.2f, 22f, 40f, 330f);
}

public static class Kits
{
    public static readonly SpellDef GreaterHeal = new("greater_heal", "Radiant Mend", 1.9f, 0f, 26f, 250f, IsHeal: true);
    public static readonly SpellDef Mend = new("quick_mend", "Quick Mend", 0.9f, 0f, 26f, 165f, IsHeal: true);

    private static readonly Dictionary<string, SpellDef[]> ByClass = new()
    {
        ["warden"] = [new("shield_bash", "Shield Bash", 0f, 6f, 5f, 70f, Projectile: false), new("cleave", "Cleave", 0f, 0f, 5f, 42f, Projectile: false)],
        ["reaver"] = [new("rend", "Rend", 0f, 5f, 5f, 135f, Projectile: false), new("strike", "Strike", 0f, 0f, 5f, 82f, Projectile: false)],
        ["pyromancer"] = [new("pyroblast", "Pyroblast", 2.8f, 12f, 28f, 330f), new("fireball", "Fireball", 1.8f, 0f, 28f, 150f)],
        ["ranger"] = [new("aimed_shot", "Aimed Shot", 1.6f, 7f, 28f, 210f), new("quick_shot", "Quick Shot", 0.5f, 0f, 28f, 82f)],
        ["lightbringer"] = [new("smite", "Smite", 1.7f, 0f, 28f, 60f)],
    };

    public static IReadOnlyList<SpellDef> For(string cls) => ByClass[cls];
}

/// <summary>Five familiar faces from Dungeon Manager, each with their own way of playing badly.</summary>
public static class Roster
{
    public static readonly RaiderDef[] Starting =
    [
        new("varedan", "Varedan", "warden", Role.Tank, 1500f, new(0.75f, 0.3f, 0.85f, 0.9f)),
        new("mythmaster", "Mythmaster", "lightbringer", Role.Healer, 820f, new(0.8f, 0.35f, 0.6f, 0.8f)),
        new("wurstbrot", "Wurstbrot", "reaver", Role.Melee, 950f, new(0.4f, 0.65f, 0.7f, 0.45f)),
        new("cruella", "Cruella", "pyromancer", Role.Ranged, 760f, new(0.7f, 0.95f, 0.55f, 0.35f)),
        new("yolofant", "Yolofant", "ranger", Role.Ranged, 800f, new(0.5f, 0.5f, 0.2f, 0.7f)),
    ];
}

public sealed partial class Fight
{
    private float _slamAt = 8f, _embersAt = 14f, _scorchAt = 21f;
    private int _addWaves;
    private bool _enraged;

    private void StepEncounter()
    {
        Enemy boss = Boss;
        if (!boss.Alive) return;

        if (_addWaves < 2 && boss.HpFraction < (_addWaves == 0 ? 0.68f : 0.4f))
        {
            _addWaves++;
            for (int i = 0; i < 2; i++) SpawnAdd(i);
            Emit(EventKind.Phase, "boss", text: "Cinderlings crawl from the cracks!");
        }
        if (!_enraged && boss.HpFraction < 0.25f)
        {
            _enraged = true;
            Emit(EventKind.Phase, "boss", text: "Morvane burns brighter!");
        }

        if (boss.Casting is SpellDef cast)
        {
            if (Time < boss.CastEndsAt) return;
            boss.Casting = null;
            Emit(EventKind.CastDone, boss.Id, text: cast.Id);
            if (cast == Encounter.Scorch)
            {
                foreach (Raider r in Raiders.Where(r => r.Alive).ToArray()) Hurt(r, cast.Amount, boss.Id, cast.Name);
            }
            else if (cast == Encounter.Embers) DropEmbers();
            return;
        }

        float pace = _enraged ? 0.75f : 1f;
        if (Time >= _scorchAt)
        {
            _scorchAt = Time + Encounter.Scorch.Cooldown * pace;
            BeginCast(boss, Encounter.Scorch, null);
        }
        else if (Time >= _slamAt && Find(boss.TargetId) is Raider { Alive: true } target)
        {
            _slamAt = Time + Encounter.Slam.Cooldown * pace;
            BeginCast(boss, Encounter.Slam, target);
            AddHazard(new Hazard
            {
                Id = _nextHazardId++, Name = Encounter.Slam.Name, Shape = HazardShape.Cone, Center = boss.Pos,
                Direction = boss.Facing, HalfAngle = 0.62f, Radius = Encounter.Slam.Range, SpawnedAt = Time,
                ImpactAt = boss.CastEndsAt, ExpiresAt = boss.CastEndsAt + 0.1f, ImpactDamage = Encounter.Slam.Amount,
            });
        }
        else if (Time >= _embersAt)
        {
            _embersAt = Time + Encounter.Embers.Cooldown * pace;
            BeginCast(boss, Encounter.Embers, null);
        }
    }

    private void DropEmbers()
    {
        Raider[] picks = Raiders.Where(r => r.Alive && r.Role != Role.Tank).OrderBy(_ => _rng.Next()).Take(_enraged ? 4 : 3).ToArray();
        foreach (Raider r in picks)
        {
            AddHazard(new Hazard
            {
                Id = _nextHazardId++, Name = Encounter.Embers.Name, Shape = HazardShape.Circle, Center = r.Pos,
                Radius = 3.4f, SpawnedAt = Time, ImpactAt = Time + 2.3f, ExpiresAt = Time + 10f,
                ImpactDamage = Encounter.Embers.Amount, BurnPerSecond = 85f,
            });
        }
    }

    private void AddHazard(Hazard h)
    {
        Hazards.Add(h);
        Emit(EventKind.HazardSpawn, "boss", text: h.Name, duration: h.ImpactAt - Time, hazard: h.Id);
    }

    private void SpawnAdd(int i)
    {
        var add = new Enemy
        {
            Id = $"add{_nextAddId++}", Name = "Cinderling", MaxHp = 850f, Hp = 850f, IsBoss = false, Speed = 3.4f, MeleeDamage = 48f,
            Pos = Rotate(new Vector2(0, 14), i == 0 ? 1.3f : -1.3f), NextSwingAt = Time + 2f,
        };
        Enemies.Add(add);
        Emit(EventKind.AddSpawn, add.Id);
    }

    private void StepEnemy(Enemy e)
    {
        if (e.Casting is not null) return;
        if (Find(e.TargetId) is not Raider { Alive: true })
        {
            e.TargetId = e.IsBoss
                ? Raiders.Where(r => r.Alive).OrderBy(r => r.Role).ThenBy(r => Vector2.Distance(r.Pos, e.Pos)).FirstOrDefault()?.Id
                : Raiders.Where(r => r.Alive && r.Role != Role.Tank).OrderBy(r => Vector2.Distance(r.Pos, e.Pos)).FirstOrDefault()?.Id
                  ?? Raiders.FirstOrDefault(r => r.Alive)?.Id;
        }
        if (Find(e.TargetId) is not Raider target) return;

        float reach = e.IsBoss ? BossReach + 0.6f : 2f;
        if (Vector2.Distance(e.Pos, target.Pos) > reach)
        {
            MoveToward(e, target.Pos, e.Speed, reach - 0.4f);
            return;
        }
        e.Moving = false;
        Face(e, target.Pos);
        if (Time < e.NextSwingAt) return;
        e.NextSwingAt = Time + (e.IsBoss ? (_enraged ? 1.4f : 1.9f) : 1.8f);
        Emit(EventKind.Swing, e.Id, target.Id);
        Hurt(target, e.MeleeDamage * (0.9f + Roll() * 0.2f), e.Id, "Strike");
    }
}
