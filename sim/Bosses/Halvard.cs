using System.Numerics;

namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>
/// The first boss that cannot be led by words to everybody. He names four raiders and shoots them one after the other,
/// and the last one needs a defensive at the right moment. Most forget it on their own, so the player has to say so.
/// </summary>
public static class Halvard
{
    /// <summary>Ice around one raider, who can do nothing until the others have broken it.</summary>
    internal static readonly EnemyDef Coffin = new("coffin", "Cold Coffin", 62f) { Still = true, Reach = 1.6f };

    public static readonly EncounterDef Boss = new("halvard", "Halvard, King Under the Ice", "The frozen lake",
        new("halvard", "Halvard, King Under the Ice", 2625f)
        {
            Speed = 3f, Reach = 3.2f, MeleeDamage = 11f, SwingEvery = 2f,
            Abilities =
            [
                ColdCoffin(9.2f, 24f) with { UntilPhase = 0 },
                FourShots(9.2f, 46f) with { FromPhase = 1, UntilPhase = 1 },
                ColdCoffin(31f, 46f) with { FromPhase = 1, UntilPhase = 1 },
                WinterCourt(9.2f, 58f) with { FromPhase = 2 },
                FourShots(23f, 58f) with { FromPhase = 2 },
                ColdCoffin(45f, 58f, count: 2) with { FromPhase = 2 },
            ],
        })
    {
        Intro = "He names a raider, and then he shoots.",
        Story = "Halvard met Edric's army on the lake, and the ice broke under both sides. He asked to come back. It took a hundred winters, and then he froze everybody who crossed the lake, until twenty of them came at once.",
        Briefing =
        [
            "Cold Coffin: Freezes a random raider in a block of ice. They can do nothing and lose health every second, until the others destroy the ice. Below 33% it freezes two at once.",
            "Four Shots: Numbers four random raiders and shoots them in that order, the first after 4 seconds, then one every 2.5 seconds. The last shot deals 140% of its target's full health.",
            "Winter Court: After 4 seconds, the cold damages the whole raid. Cannot be interrupted.",
        ],
        Phases = [new(0.75f, "Halvard loads four bullets!"), new(0.33f, "Halvard opens his court!") { Turns = true }],
        EnrageAt = 133f,
        Hardnesses = [1f, 1.95f, 2.6f],
        Harder = b => b.Change("four_shots", "Heroic, Four Shots: The last two shots deal 140% of their target's full health.", a => a.Its<Shots>(s => s with { Deadly = 2 })),
        Asks = false,
        Tuning = TunedForFive(2.858f, 2.412f, 0.944f, 2.261f),
        Drops = new(["Door of the Frozen Hall", "Crown Splitter", "Icicles That Never Fell", "Bow of the Silent Hunt", "Sceptre of the Long Night"], ["Breastplate of the Frozen Court", "Coat of the King's Hunter", "Robes of First Snow"],
            ["Glacier Greaves", "Leathers of the Silent Hunt", "Leggings of Black Ice"], ["Ring with Your Name on It", "Signet of the Last Guest"],
            [("The Fifth Bullet", Quirk.KillRush), ("Frozen Heartbeat", Quirk.CheatDeath)]),
    };

    private static BossAbility FourShots(float first, float every) => new(new("four_shots", "Four Shots", Frost, 1.6f), first, every)
    {
        Holds = 13.5f, OnFinish = [new Shots("four_shots", "Four Shots", Frost, 16f, 1.4f, 4, 4f, 2.5f)],
    };

    private static BossAbility ColdCoffin(float first, float every, int count = 1) => new(new("cold_coffin", "Cold Coffin", Frost, 1.8f), first, every)
    {
        Holds = 11f, OnFinish = [new Cage(Coffin, new("frozen", "Frozen", Frost, 40f) { Harmful = true, TickEvery = 1f, TickAmount = count > 1 ? 3f : 4f }) { Count = count }],
    };

    private static BossAbility WinterCourt(float first, float every) => new(new("winter_court", "Winter Court", Frost, 4f) { Danger = Danger.RaidHit }, first, every)
    {
        Holds = 9f, OnFinish = [new HitRaid("Winter Court", Frost, 21f)],
    };
}

/// <summary>
/// Names several raiders, then shoots them in that order. The last shot is worth Last times the health of whoever it hits.
/// </summary>
public sealed record Shots(string Id, string Name, School School, float Damage, float Last, int Count, float After, float Every) : Piece
{
    public int Deadly { get; init; } = 1; // this many of them, from the back
    internal override void Run(Fight fight, Enemy by) => fight.NameThem(this, by);
}

/// <summary>Closes something around one raider. They can do nothing while it stands.</summary>
public sealed record Cage(EnemyDef Around, AuraDef Holds) : Piece
{
    public BySize Count { get; init; } = 1;
    internal override void Run(Fight fight, Enemy by) => fight.LockUp(this, by);
}

public sealed partial class Fight
{
    // ---- one shot for each name -------------------------------------------------------------------

    private readonly record struct Named(float At, Raider Who, bool Last, Shots Shots, Enemy By);

    private readonly List<Named> _named = new();

    internal void NameThem(Shots s, Enemy by)
    {
        PickTargets(TargetRule.RandomNonTank, s.Count, by);
        for (int i = 0; i < _picked.Count; i++)
        {
            bool last = i >= _picked.Count - s.Deadly;
            float wait = s.After + (s.Count - _picked.Count + i) * s.Every; // the last one always comes at the same time
            _named.Add(new(Time + wait, _picked[i], last, s, by));
            ApplyAura(_picked[i], new AuraDef(last ? "last_shot" : $"shot_{i + 1}", last ? "The Last Shot" : $"Shot {i + 1}", s.School, wait) { Harmful = true }, by);
        }
    }

    private void StepNamed()
    {
        for (int i = 0; i < _named.Count; i++)
        {
            Named n = _named[i];
            if (n.Last && Time >= n.At - 1.2f && Time - Dt < n.At - 1.2f && n.Who.Alive)
            {
                // Some think of it themselves, but do not count on it.
                if (Roll() < 0.1f + 0.3f * n.Who.Def.Personality.Awareness + 0.4f * Prepared(n.Who, CallKind.Brace)) TryDefensive(n.Who);
            }
            if (Time < n.At) continue;
            _named.RemoveAt(i--);
            if (!n.Who.Alive || !n.By.Alive) continue;
            Emit(EventKind.Launch, n.By.Id, n.Who.Id, n.Shots.Id, school: n.Shots.School);
            Hurt(n.Who, n.Last ? n.Who.MaxHp * n.Shots.Last : n.Shots.Damage * _tuning.Mechanics * Braced(n.Who), n.By, n.Shots.Name, n.Shots.School);
        }
    }

    // ---- locked up --------------------------------------------------------------------------------

    internal void LockUp(Cage c, Enemy by)
    {
        PickTargets(TargetRule.RandomNonTank, c.Count[Tier], by);
        foreach (Raider r in _picked.ToArray()) if (r.Cage is null) LockUp(r, c, by);
    }

    private void LockUp(Raider inside, Cage c, Enemy by)
    {
        Enemy cage = NewEnemy($"add{_nextAddId++}", c.Around, c.Around.Health * DamageDealers[Tier] / DamageDealers[0] / c.Count[Tier] * Encounter.Hardness, false);
        cage.Pos = inside.Pos;
        Enemies.Add(cage);
        _byId[cage.Id] = cage;
        inside.Cage = cage;
        CancelCast(inside);
        inside.Moving = false;
        inside.Escape = inside.OrderedSpot = null;
        inside.Duty = null;
        ApplyAura(inside, c.Holds, by);
        Emit(EventKind.AddSpawn, cage.Id, inside.Id);
        NoticeAdds();
        // Nobody leaves a friend in there for good, but without a word it takes them a while.
        foreach (Raider r in Raiders) if (r.Alive && r != inside && r.Role is (Role.Melee or Role.Ranged)) r.MindsAddsAt = MathF.Min(r.MindsAddsAt, Time + 5f + 6f * (1f - r.Def.Personality.Awareness));
    }

    /// <summary>True while they are stuck in it.</summary>
    private bool IsLockedUp(Raider r)
    {
        if (r.Cage is null) return false;
        if (r.Cage.Alive) return true;
        r.Cage = null;
        for (int i = r.Auras.Count - 1; i >= 0; i--) if (r.Auras[i].Def.Id == "frozen") RemoveAura(r, i);
        RefreshMods(r);
        return false;
    }

    /// <summary>Whoever dies in there leaves it empty.</summary>
    private void MeltEmptyCages()
    {
        foreach (Raider r in Raiders)
        {
            if (r.Alive || r.Cage is not Enemy cage) continue;
            r.Cage = null;
            if (!cage.Alive) continue;
            cage.Hp = 0f;
            Die(cage);
        }
    }
}
