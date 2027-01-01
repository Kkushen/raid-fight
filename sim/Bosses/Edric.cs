using System.Numerics;

namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>
/// The other half of the frozen lake. He plants his sword in the ice, and as long as he stands close to it hardly anything hurts
/// him. Nobody else can do anything about that: the tank has to drag him away from it, and that is what he teaches. In between
/// his men climb out of the ice, many and weak, so he asks for people who can fight a crowd, as Halvard asks for those who are good against one.
/// </summary>
public static class Edric
{
    private static readonly EnemyDef Drowned = new("drowned", "Drowned Soldier", 48f)
    {
        Speed = 2.8f, Reach = 1.8f, MeleeDamage = 8f, SwingEvery = 1.6f,
    };

    public static readonly EncounterDef Boss = new("edric", "Edric, Drowned Champion", "The far shore of the frozen lake",
        new("edric", "Edric, Drowned Champion", 2625f)
        {
            Speed = 3.2f, Reach = 3.3f, MeleeDamage = 11f, SwingEvery = 2.1f,
            Abilities =
            [
                TheDrowned(9f, 25f) with { UntilPhase = 0 },
                PlantedBlade(9.2f, 44f) with { FromPhase = 1, UntilPhase = 1 },
                TheDrowned(30f, 44f) with { FromPhase = 1, UntilPhase = 1 },
                Thunderclap(9.2f, 56f) with { FromPhase = 2 },
                PlantedBlade(21f, 56f) with { FromPhase = 2 },
                TheDrowned(42f, 56f) with { FromPhase = 2 },
            ],
        })
    {
        Intro = "He went through the ice with his sword in his hand.",
        Story = "Edric led the army that met Halvard on the frozen lake. The ice broke, and he went down with four hundred men. He asked for one more battle, and got his men back for it. The twenty had to beat them all again.",
        Briefing =
        [
            "The Drowned: Six drowned soldiers with little health climb out of the ice at the edge.",
            "Planted Blade: Drives his sword into the ice. After 3 seconds the ground within 7 metres of it damages everybody inside, and burns for 14 seconds. While Edric stands in it, he takes 90% less damage and deals 35% more.",
            "Thunderclap: After 4 seconds, lightning damages the whole raid. Cannot be interrupted. Contagion hurts one non-tank for 12s and spreads to one ally within 5m every 3s. Can be dispelled.",
            "Lightning [Area]: Below 35%, it strikes two spots near random raiders every 6 seconds, 2 seconds after they light up. It damages everybody within 3 metres.",
        ],
        Phases = [new(0.75f, "Edric turns his sword to the ice!"), new(0.35f, "The sky over the lake goes dark!") { Turns = true, Weather = new(Lightning, 5f, 6f) }],
        EnrageAt = 131f,
        Hardnesses = [1f, 2.05f, 2.5f],
        Harder = b => b.Change("planted_blade", "Heroic, Planted Blade: The circle reaches 9 metres instead of 7.", a => a.Its<Zone>(z => z with { Radius = 9f })),
        Asks = false,
        Tuning = TunedForFive(2.621f, 2.776f, 0.952f, 2.508f),
        Drops = new(["Shield of the Four Hundred", "Sword They Let Him Keep", "Ice-Chipped Blades", "Bow of the Far Shore", "Standard of the Drowned"], ["Cuirass Full of Lake", "Scout's Frozen Coat", "Robes of the Field Chaplain"],
            ["Marching Greaves", "Leathers of the Rear Guard", "Leggings of Thin Ice"], ["Ring of the Lost Regiment", "Band of the Last Order"],
            [("Four Hundredth Coin", Quirk.CheatDeath), ("Whistle for Drowned Men", Quirk.Steady)]),
    };

    private static Zone Lightning => new("lightning", "Lightning", Storm, HazardShape.Circle, 2.6f)
    {
        Place = Place.Near, Target = TargetRule.Random, Count = new(2, 4, 8, 14), Delay = 2.2f, Damage = 15f,
    };

    /// <summary>What the sword gives him while he is near it.</summary>
    private static AuraDef Sheltered => new("blade_ward", "Ward of the Blade", Storm, 60f) { DamageTaken = 0.1f, DamageDone = 1.35f };

    private static BossAbility PlantedBlade(float first, float every) => new(new("planted_blade", "Planted Blade", Storm, 1.6f), first, every)
    {
        Holds = 17f,
        OnFinish = [new Zone("planted_blade", "Planted Blade", Storm, HazardShape.Circle, 7f)
        {
            Place = Place.OnCaster, Delay = 3f, Lasts = 14f, Damage = 16f, Burn = 9f, Shelters = Sheltered,
        }],
    };

    private static BossAbility TheDrowned(float first, float every) => new(new("the_drowned", "The Drowned", Frost, 2f), first, every)
    {
        Holds = 9f, OnFinish = [new Summon(Drowned, new(6, 8, 10, 12))],
    };

    private static BossAbility Thunderclap(float first, float every) => new(new("thunderclap", "Thunderclap", Storm, 4f) { Danger = Danger.RaidHit }, first, every)
    {
        Holds = 9f, OnFinish = [new HitRaid("Thunderclap", Storm, 21f), new Afflict(new("contagion", "Contagion", Storm, 12f) { Harmful = true, Cleansable = true, Effect = Affliction.Contagion, TickEvery = 3f, TickAmount = 3f })],
    };
}

public sealed partial class Fight
{
    // ---- a sword in the ground ----------------------------------------------------------------------

    private const float WellClear = 5f;  // how far beyond the edge he has to be held, so that he does not lean back in
    private float _draggedFrom;            // the last sword the tank has thought about, by when it came

    /// <summary>The sword that shelters the boss right now, or is about to.</summary>
    internal Hazard? Shelter()
    {
        foreach (Hazard h in Hazards) if (h.Shelters is not null) return h;
        return null;
    }

    /// <summary>Where whoever holds the boss should bring him, so that the sword cannot help him: on the way they are already going, as far as the lake allows.</summary>
    public Vector2 ClearOf(Hazard blade)
    {
        Vector2 way = Geometry.DirectionOr((Boss.Target?.Pos ?? Boss.Pos) - blade.Center, new Vector2(0, 1));
        float far = blade.Radius + WellClear, room = ArenaRadius - Boss.Reach - 2f;
        for (int turn = 0; turn < 12; turn++)
        {
            Vector2 spot = blade.Center + Geometry.Rotate(way, (turn % 2 == 0 ? 1f : -1f) * ((turn + 1) / 2) * MathF.PI / 6f) * far;
            if (spot.LengthSquared() <= room * room) return spot;
        }
        return blade.Center - way * far;
    }

    /// <summary>Sent clear of the sword, they may stop short, but not so short that it still helps him: anybody can see the edge.</summary>
    private Vector2 OutOfShelter(Vector2 meant, Vector2 spot)
    {
        const float edge = 3f; // he is not held to the metre
        if (Shelter() is not Hazard blade || Vector2.Distance(meant, blade.Center) < blade.Radius + edge || Vector2.Distance(spot, blade.Center) >= blade.Radius + edge) return spot;
        float room = ArenaRadius - Boss.Reach - 2f;
        Vector2 near = blade.Center + Geometry.DirectionOr(spot - blade.Center, meant - blade.Center) * (blade.Radius + edge);
        return near.LengthSquared() <= room * room ? near : blade.Center + Vector2.Normalize(meant - blade.Center) * (blade.Radius + edge);
    }

    private void StepShelter()
    {
        Hazard? blade = Shelter();
        int at = Boss.Auras.FindIndex(a => a.Def.Id == "blade_ward");
        bool inside = blade is { Impacted: true } && Vector2.Distance(Boss.Pos, blade.Center) < blade.Radius;
        if (inside && at < 0) ApplyAura(Boss, blade!.Shelters!, Boss);
        else if (!inside && at >= 0)
        {
            RemoveAura(Boss, at);
            RefreshMods(Boss);
        }
        // On their own, only a sharp tank sees what the sword does for him, and late. A warning helps a lot.
        if (blade is null || _draggedFrom == blade.SpawnedAt || Time < blade.ImpactAt + 2f || Boss.Target is not Raider { Role: Role.Tank } tank) return;
        _draggedFrom = blade.SpawnedAt;
        if (Roll() < 0.25f * tank.Def.Personality.Awareness + 0.35f * Prepared(tank, CallKind.Dodge)) DragTo(ClearOf(blade));
    }
}
