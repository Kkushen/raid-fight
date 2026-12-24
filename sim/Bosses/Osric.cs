using System.Numerics;

namespace RaidFight.Sim;

using static School;

/// <summary>
/// One of the last for five. He pulls souls out of people, and somebody has to step in the way before he
/// eats them, because each one makes him stronger. Near the end he lifts his hammer, and the player says who takes it.
/// </summary>
public static class Osric
{
    public static readonly EncounterDef Boss = new("osric", "Osric, Bell Ringer", "The town chapel", "crypt",
        new("osric", "Osric, Bell Ringer", "soulkeeper", 2625f)
        {
            Speed = 2.8f, Reach = 3.8f, MeleeDamage = 11f, SwingEvery = 2.3f, Scale = 1.1f,
            Abilities =
            [
                GhostHand(9.2f, 22f) with { UntilPhase = 0 },
                Harvest(9.2f, 40f) with { FromPhase = 1, UntilPhase = 1 },
                Harvest(21f, 40f) with { FromPhase = 1, UntilPhase = 1 },
                GhostHand(34f, 40f) with { FromPhase = 1, UntilPhase = 1 },
                LastToll with { FromPhase = 2 },
                Harvest(22f, 40f) with { FromPhase = 2 },
                Harvest(34f, 40f) with { FromPhase = 2 },
                GhostHand(47f, 40f) with { FromPhase = 2 },
            ],
        })
    {
        Intro = "He takes souls and keeps them in his lantern.",
        Story = "Osric rang the bell for the town's dead for forty years. Then he learned to keep their souls, and he stopped waiting for people to die. A third of the town is in his lantern.",
        Briefing =
        [
            "Ghost Hand: a huge hand pushes everybody back. Call Brace.",
            "From 75%, Soul Harvest: a soul floats towards him. Call Gather, and send somebody into it. Each soul he eats makes him stronger.",
            "At 25% he lifts his hammer for the Last Toll. You decide who takes it.",
        ],
        Phases = [new(0.75f, "Osric opens his lantern!"), new(0.25f, "Osric lifts his hammer!")],
        EnrageAt = 143f,
        Hardnesses = [1f, 1.7f, 2.3f],
        Harder = b => b.Change("soul_harvest", "Heroic, Soul Harvest: he pulls two souls at once. Somebody has to catch each of them.", a => a.Its<Soul>(s => s with { Count = 2 })),
        Asks = false,
        Teaches =
        [
            new("soul_harvest", "Something new: Soul Harvest", "He pulls a soul out of somebody, and it floats to him. If he eats it, he grows and hits harder until the end. Ask for somebody to catch it, or pick one yourself and send them into it.", CallKind.Gather),
        ],
        Tuning = ForFive.Tuned(3.41f, 4.94f, 1.77f, 4.24f),
    };

    private static BossAbility Harvest(float first, float every) => new(new("soul_harvest", "Soul Harvest", Shadow, 1.6f), first, every)
    {
        Holds = 9.5f, OnFinish = [new Soul("soul_harvest", "Soul Harvest", Shadow, 8f, 14f)],
    };

    private static BossAbility GhostHand(float first, float every) => new(new("ghost_hand", "Ghost Hand", Shadow, 3.2f) { Danger = Danger.RaidHit }, first, every)
    {
        Holds = 9f, OnFinish = [new HitRaid("Ghost Hand", Shadow, 14f), new Repel(9f)],
    };

    private static BossAbility LastToll => new(new("last_toll", "Last Toll", Shadow, 7f) { Danger = Danger.TankHit }, 9.2f, 600f)
    {
        Target = TargetRule.CurrentTank, Holds = 9f, OnStart = [new Toll("last_toll", "Last Toll", Shadow, 85f, 27f, 230f)], OnFinish = [new HammerFalls()],
    };

    internal static readonly Loot.Set Drops = new("osric", ["Shield of the Last Guard", "Bell Clapper", "Lantern Hooks", "Bow of the Long Goodbye", "Staff of the Last Hour"], ["Soulkeeper's Plate", "Coat with Someone in It", "Robes of the Kindly End"],
        ["Pallbearer's Greaves", "Quiet Leathers", "Procession Leggings"], ["Ring of Everyone He Met", "Band of Borrowed Breath"],
        [("Lantern, Still Occupied", Quirk.CheatDeath), ("Receipt for One Soul", Quirk.Vampiric)]);
}

/// <summary>Pulls a soul out of somebody. It floats to the boss, and anybody else who touches it catches it.</summary>
public sealed record Soul(string Id, string Name, School School, float Takes, float From) : Piece
{
    public int Count { get; init; } = 1;
    internal override void Run(Fight fight, Enemy by) => fight.PullSoul(this, by);
}

/// <summary>Asks the player who takes the hammer. HammerFalls does what they said.</summary>
public sealed record Toll(string Id, string Name, School School, float Damage, float Everybody, float Tank) : Piece
{
    internal override void Run(Fight fight, Enemy by) => fight.LiftHammer(this, by);
}

public sealed record HammerFalls : Piece
{
    internal override void Run(Fight fight, Enemy by) => fight.DropHammer(by);
}

public sealed partial class Fight
{
    private const float Mouth = 3.2f; // he breathes them in from here, beyond the reach of his blows

    private static readonly AuraDef Fed = new("fed", "Fed", Shadow, 600f) { MaxStacks = 4, DamageDone = 1.38f };

    private enum Hammer { OnEverybody, OnTheTank, Shared, Bought }

    private Hammer _hammer;
    private Toll? _toll;

    internal void PullSoul(Soul s, Enemy by)
    {
        PickTargets(TargetRule.RandomNonTank, s.Count, by);
        foreach (Raider owner in _picked.ToArray()) PullSoul(s, by, owner);
    }

    private void PullSoul(Soul s, Enemy by, Raider owner)
    {
        // Out of the body and away first, so that it always has a way to go.
        Vector2 way = Geometry.Rotate(Geometry.DirectionOr(owner.Pos - by.Pos, by.Facing), (Roll() - 0.5f) * 2f);
        var noticed = new float[Raiders.Count];
        Array.Fill(noticed, -1f);
        var h = new Hazard
        {
            Id = _nextHazardId++, SpellId = s.Id, Name = s.Name, School = s.School, Shape = HazardShape.Circle, Center = ClampToArena(by.Pos + way * s.From), Radius = 1.6f,
            SpawnedAt = Time, ImpactAt = Time + s.Takes, ExpiresAt = Time + s.Takes + 0.1f, ImpactDamage = 0f, Soak = true, SoakNeeded = 1, NoticedAt = noticed, SoulOf = owner,
        };
        Hazards.Add(h);
        ApplyAura(owner, new AuraDef("soulless", "Soulless", s.School, s.Takes) { Harmful = true, DamageDone = 0.5f, HealingDone = 0.5f }, by);
        Emit(EventKind.HazardSpawn, by.Id, owner.Id, h.Name, duration: s.Takes, hazard: h.Id, school: h.School);
    }

    /// <summary>One step towards him. The first to touch it sends it back.</summary>
    private void Float(Hazard h)
    {
        float left = h.ImpactAt - Time;
        Vector2 way = Boss.Pos - h.Center;
        float far = way.Length() - Boss.Reach - Mouth;
        if (far > 0f && left > 0f) h.Center += Vector2.Normalize(way) * MathF.Min(far, far * Dt / left);
        foreach (Raider r in Raiders)
        {
            if (!r.Alive || r == h.SoulOf || Time - h.SpawnedAt < 1f || !h.Contains(r.Pos)) continue;
            h.Impacted = true;
            h.ExpiresAt = Time;
            r.Morale = MathF.Min(1f, r.Morale + 0.03f);
            if (h.SoulOf is Raider back) for (int i = back.Auras.Count - 1; i >= 0; i--) if (back.Auras[i].Def.Id == "soulless") RemoveAura(back, i);
            if (h.SoulOf is not null) RefreshMods(h.SoulOf);
            Emit(EventKind.Soaked, r.Id, h.SoulOf?.Id, h.SpellId, 1f, hazard: h.Id, school: h.School);
            return;
        }
    }

    private void EatSoul(Hazard h)
    {
        Emit(EventKind.Soaked, Boss.Id, text: h.SpellId, amount: 0f, hazard: h.Id, school: h.School);
        Feed();
    }

    private void Feed()
    {
        ApplyAura(Boss, Fed, Boss);
        Emit(EventKind.Phase, Boss.Id, text: "Osric grows!");
    }

    internal void LiftHammer(Toll t, Enemy by)
    {
        _toll = t;
        _hammer = Hammer.OnEverybody;
        if (by.CastTarget is not Raider tank) return;
        Offer = new Choice("last_toll", "The Last Toll", "He lifts his hammer. Who takes it?",
        [
            new($"{tank.Name} takes it", "All of it on one, with every protection there is.", f =>
            {
                f._hammer = Hammer.OnTheTank;
                f.Shout(OrderKind.Defensive, tank.Id);
                f.Shout(OrderKind.HealUp);
            }),
            new("We share it", $"Everybody runs to {tank.Name}. Whoever is late makes it worse for the others.", f =>
            {
                f._hammer = Hammer.Shared;
                f.ShareTheHammer(tank);
                f.Shout(OrderKind.Stack, target: tank.Id);
            }),
            new("Give him a soul", "No hammer. But he grows by two, and stays that way.", f => f._hammer = Hammer.Bought),
        ]);
        _offerEndsAt = Time + ChoiceLasts;
    }

    private void ShareTheHammer(Raider tank)
    {
        var noticed = new float[Raiders.Count];
        Array.Fill(noticed, -1f);
        int alive = 0;
        foreach (Raider r in Raiders) if (r.Alive) alive++;
        var h = new Hazard
        {
            Id = _nextHazardId++, SpellId = _toll!.Id, Name = _toll.Name, School = _toll.School, Shape = HazardShape.Circle, Center = tank.Pos, Radius = 4.2f, FollowId = tank.Id, Follow = tank,
            SpawnedAt = Time, ImpactAt = Boss.CastEndsAt - Dt, ExpiresAt = Boss.CastEndsAt + 0.1f, ImpactDamage = _toll.Damage * _tuning.Mechanics, Soak = true, SoakNeeded = alive,
            SoakMissDamage = _toll.Everybody * 0.6f * _tuning.Mechanics, NoticedAt = noticed,
        };
        Hazards.Add(h);
        Emit(EventKind.HazardSpawn, Boss.Id, tank.Id, h.Name, duration: h.ImpactAt - Time, hazard: h.Id, school: h.School);
    }

    internal void DropHammer(Enemy by)
    {
        if (_toll is not Toll t) return;
        switch (_hammer)
        {
            case Hammer.OnTheTank when by.CastTarget is Raider { Alive: true } tank:
                Hurt(tank, t.Tank * _tuning.Mechanics * Braced(tank), by, t.Name, t.School);
                break;
            case Hammer.Bought:
                Feed();
                Feed();
                break;
            case Hammer.OnEverybody:
                foreach (Raider r in Raiders) if (r.Alive) Hurt(r, t.Everybody * _tuning.Mechanics * Braced(r), by, t.Name, t.School);
                break;
        }
    }
}
