using System.Numerics;

namespace RaidFight.Sim;

/// <summary>What a class did to the dummies, a second. Parts are its spells, the biggest first.</summary>
public sealed record Measurement(float Damage, float Healing, IReadOnlyList<MeasuredPart> Parts);

/// <summary>One spell: what it did a second, and how often it was used in a minute.</summary>
public sealed record MeasuredPart(string Name, float Amount, float Uses);

/// <summary>One raider and some dummies that never hit back: for looking at spells, and for comparing classes.</summary>
public static class Practice
{
    public const int MostTargets = 5;
    private const float Reach = 2.5f, Health = 1000f, Endless = 100000f;

    private static readonly EncounterDef Yard = new("dummy", "Training dummy", "", "", new EnemyDef("dummy", "Training dummy", "", Health) { Reach = Reach, Still = true })
    {
        EnrageAt = float.MaxValue, IsLesson = true, Tuning = Enumerable.Repeat(new SizeTuning(1f, 1f, 1f, 1f), 4).ToArray(),
    };

    private static readonly string[] Friends = ["dawnguard", "shadowblade", "pyromancer", "ranger", "shadowblade"];

    /// <summary>The raider comes first. A healer brings as many hurt friends as there are targets, everybody else fights alone.</summary>
    public static Fight Begin(string cls, IReadOnlyList<string> talents, int targets, int seed) => Begin(cls, talents, targets, seed, Health);

    private static Fight Begin(string cls, IReadOnlyList<string> talents, int targets, int seed, float health)
    {
        if (targets is < 1 or > MostTargets) throw new ArgumentException($"There are 1 to {MostTargets} dummies.");
        ClassDef who = Classes.Get(cls);
        var raid = new List<RaiderDef> { new("hero", who.Name, who.Id, who.Role, who.MaxHp, new(0.6f, 0.4f, 0.6f, 0.6f)) { Talents = [.. talents] } };
        if (who.Role == Role.Healer)
            for (int i = 0; i < targets; i++)
            {
                ClassDef friend = Classes.Get(Friends[i]);
                raid.Add(new($"friend{i}", friend.Name, friend.Id, friend.Role, 100f, new(0.6f, 0.4f, 0.6f, 0.6f)));
            }
        var fight = new Fight(seed, Yard with { Boss = Yard.Boss with { Health = health * 5f / raid.Count } }, raid);
        fight.SetUpPractice(targets);
        return fight;
    }

    /// <summary>
    /// The average of several long fights with the normal rotation. Dummies lose health evenly over the whole fight, so spells
    /// for the end get their turn. Friends of a healer are always hurt, so this is the most the healer can do.
    /// </summary>
    public static Measurement Measure(string cls, IReadOnlyList<string> talents, int targets, float seconds = 180f, int seeds = 6)
    {
        double damage = 0, healing = 0;
        var amounts = new Dictionary<string, double>();
        var uses = new Dictionary<string, int>();
        for (int seed = 1; seed <= seeds; seed++)
        {
            Fight f = Begin(cls, talents, targets, seed, Endless);
            f.Rotates = true;
            Raider hero = f.Raiders[0];
            while (f.Time < seconds)
            {
                f.WearDown(1f - 0.99f * f.Time / seconds); // and still far more than one hit
                f.Step();
                foreach (FightEvent e in f.Events)
                {
                    if (e.SourceId != hero.Id || e.Text is not string name) continue;
                    if (e.Kind is EventKind.Damage or EventKind.Heal) amounts[name] = amounts.GetValueOrDefault(name) + e.Amount;
                    else if (e.Kind == EventKind.CastDone) uses[NameOf(hero, name)] = uses.GetValueOrDefault(NameOf(hero, name)) + 1;
                }
            }
            damage += hero.DamageDone;
            healing += hero.HealingDone;
        }
        double all = seconds * seeds, shields = damage + healing - amounts.Values.Sum();
        if (shields > all * 0.05) amounts["Shields"] = shields;
        MeasuredPart[] parts = amounts.Keys.Union(uses.Keys)
            .Select(n => new MeasuredPart(n, (float)(amounts.GetValueOrDefault(n) / all), (float)(uses.GetValueOrDefault(n) / all * 60)))
            .OrderByDescending(p => p.Amount).ThenByDescending(p => p.Uses).ToArray();
        return new Measurement((float)(damage / all), (float)(healing / all), parts);
    }

    private static string NameOf(Raider hero, string spell)
    {
        foreach (SpellDef s in hero.Kit) if (s.Id == spell) return s.Name;
        return spell;
    }
}

public sealed partial class Fight
{
    private bool _practice, _again, _worn; // worn: a measurement sets how much health the dummies have left
    private int _wish = -1;
    private float _nextDrain;
    private bool _rotates;

    /// <summary>In practice: the raider fights as they would in a raid. Otherwise they wait for <see cref="Perform"/>.</summary>
    public bool Rotates
    {
        get => _rotates;
        set
        {
            _rotates = value;
            _wish = -1;
            Raider r = Raiders[0];
            Array.Clear(r.KitReadyAt);
            r.Fuel = r.Class.Resource == Resource.None ? 0f : r.Class.StartsWith;
            r.Charges = 0;
        }
    }

    /// <summary>What comes after the spells of the kit: their defence, their interrupt and their taunt, as far as they have them.</summary>
    public static int ActionsOf(Raider r) => r.Kit.Count + (r.Role == Role.Healer ? 1 : r.Role == Role.Tank ? 3 : 2);

    /// <summary>Practice: does this next, whatever it costs and whether or not it makes sense. With again, over and over. -1 stops.</summary>
    public void Perform(int action, bool again = false)
    {
        if (!_practice) throw new InvalidOperationException("Only a raider in practice does everything they are told.");
        if (action < -1 || action >= ActionsOf(Raiders[0])) throw new ArgumentException($"There is no action {action}.");
        if (_rotates) Rotates = false;
        (_wish, _again) = (action, again);
    }

    internal void SetUpPractice(int targets)
    {
        _practice = true;
        ReadOnlySpan<Vector2> spots = [new(3.6f, -0.6f), new(-3.6f, -0.6f), new(5.8f, 1.8f), new(-5.8f, 1.8f)];
        for (int i = 1; i < targets; i++)
        {
            Enemy more = NewEnemy($"dummy{i}", Boss.Def, Boss.MaxHp, false);
            more.Pos = Boss.Pos + spots[i - 1];
            more.Facing = Boss.Facing;
            Enemies.Add(more);
            _byId[more.Id] = more;
        }
        // it never swings, but it does look at whoever would hold it
        foreach (Raider r in Raiders) if (r.Role == Role.Tank) { Boss.Target = r; break; }
    }

    internal void WearDown(float left)
    {
        _worn = true;
        foreach (Enemy e in Enemies) e.Hp = e.MaxHp * left;
    }

    private void StepPractice()
    {
        foreach (Enemy e in Enemies) if (!_worn && e.HpFraction < 0.15f) e.Hp = e.MaxHp; // a fresh one
        if (Time < _nextDrain) return;
        _nextDrain = Time + 1f;
        for (int i = 1; i < Raiders.Count; i++)
        {
            Raider friend = Raiders[i];
            float spare = friend.Hp - friend.MaxHp * 0.35f;
            if (spare > 0f) Hurt(friend, MathF.Min(spare, friend.MaxHp * 0.1f), null, "Practice", School.Physical);
        }
    }

    /// <summary>Stands ready and does the one thing that was asked for.</summary>
    private void StepPerformer(Raider r)
    {
        if (r.Casting is not null) return;
        r.NextStrafeAt = Time + 5f;
        SpellDef? spell = _wish >= 0 && _wish < r.Kit.Count ? r.Kit[_wish] : null;
        if (spell is { Use: Use.Far })
        {
            Vector2 way = Geometry.DirectionOr(r.Pos - Boss.Pos, Boss.Facing);
            if (Time >= r.NextActionAt && !MoveToward(r, Boss.Pos + way * (MeleeReach(Boss) + 6f), SpeedOf(r))) return;
        }
        else if (TakePosition(r, Boss)) return;
        r.Moving = false;
        Face(r, Boss.Pos);
        if (_wish < 0 || Time < r.NextActionAt) return;
        int wish = _wish;
        if (!_again) _wish = -1;
        if (spell is null) ShowReflex(r, wish - r.Kit.Count);
        else ShowSpell(r, wish, spell);
        r.NextActionAt = MathF.Max(r.NextActionAt, MathF.Max(Time, r.Casting is null ? 0f : r.CastEndsAt) + (_again ? 1.6f : 0.6f));
    }

    private void ShowReflex(Raider r, int which)
    {
        if (which == 0) GiveDefensive(r, r.Class.DefenceLasts);
        else if (which == 1) Emit(EventKind.Interrupted, r.Id, Boss.Id, "practice");
        else Emit(EventKind.Taunt, r.Id, Boss.Id);
    }

    private void ShowSpell(Raider r, int index, SpellDef spell)
    {
        r.Fuel = r.Class.Resource == Resource.None ? 0f : ClassDef.FullFuel;
        r.Charges = Math.Max(r.Charges, spell.Spends);
        Unit target = spell.Aim is Aim.Self or Aim.Group ? r : spell.IsHeal ? MostHurt(r) : Boss;
        if (spell.Eats is not null && !CarriesAny(target, spell.Eats, r))
        {
            foreach (SpellDef s in r.Kit)
            {
                if (s.Aura is not AuraDef food || food.Id != spell.Eats) continue;
                ApplyAura(target, food, r).Stacks = food.MaxStacks;
                break;
            }
        }
        CastSpell(r, index, target);
    }

    private Raider MostHurt(Raider healer)
    {
        Raider worst = healer;
        foreach (Raider o in Raiders) if (o.HpFraction < worst.HpFraction) worst = o;
        return worst;
    }
}
