using System.Numerics;

namespace RaidFight.Sim;

using static School;

/// <summary>
/// The other half of the frozen lake. He plants his sword in the ice, and as long as he stands close to it hardly anything hurts
/// him. Nobody else can do anything about that: the tank has to drag him away from it, and that is what he teaches. In between
/// his men climb out of the ice, many and weak, so he asks for people who can fight a crowd, as Halvard asks for those who are good against one.
/// </summary>
public static class Edric
{
    private static readonly EnemyDef Drowned = new("drowned", "Drowned Soldier", "drowned", 48f)
    {
        Speed = 2.8f, Reach = 1.8f, MeleeDamage = 8f, SwingEvery = 1.6f, Scale = 0.95f,
    };

    public static readonly EncounterDef Boss = new("edric", "Edric, Drowned Champion", "The far shore of the frozen lake", "frost",
        new("edric", "Edric, Drowned Champion", "drowned_champion", 2625f)
        {
            Speed = 3.2f, Reach = 3.3f, MeleeDamage = 11f, SwingEvery = 2.1f, Scale = 1.1f,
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
        Story = "Edric led the army that met Halvard on the frozen lake. The ice broke, and he went down with four hundred men. Now he stands on the far shore again, and his men climb out when he calls them.",
        Briefing =
        [
            "The Drowned: his men climb out of the ice, many and weak. Call Adds, and let your tank gather them.",
            "From 75%, Planted Blade: his sword stands in the ice, and near it almost nothing hurts him. Call Dodge, then order your tank to drag him out of the circle.",
            "From 35%, Thunderclap: lightning hits everybody. Call Brace.",
        ],
        Phases = [new(0.75f, "Edric turns his sword to the ice!"), new(0.35f, "The sky over the lake goes dark!")],
        EnrageAt = 131f,
        Hardnesses = [1f, 2.05f, 2.5f],
        Harder = b => b.Change("planted_blade", "Heroic, Planted Blade: the circle is wider, and the tank has to drag him further.", a => a.Its<Zone>(z => z with { Radius = 9f })),
        Asks = false,
        Teaches =
        [
            new("planted_blade", "Something new: Planted Blade", "He will drive his sword into the ice, and the ground around it burns. As long as he stands in that circle, almost nothing hurts him. Warn them, then order your tank to drag him out of it, well clear of the edge.", CallKind.Dodge),
        ],
        Tuning = ForFive.Tuned(3.36f, 3.05f, 1.12f, 2.95f),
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
        Holds = 9f, OnFinish = [new HitRaid("Thunderclap", Storm, 21f)],
    };

    internal static readonly Loot.Set Drops = new("edric", ["Shield of the Four Hundred", "Sword They Let Him Keep", "Ice-Chipped Blades", "Bow of the Far Shore", "Standard of the Drowned"], ["Cuirass Full of Lake", "Scout's Frozen Coat", "Robes of the Field Chaplain"],
        ["Marching Greaves", "Leathers of the Rear Guard", "Leggings of Thin Ice"], ["Ring of the Lost Regiment", "Band of the Last Order"],
        [("Four Hundredth Coin", Quirk.CheatDeath), ("Whistle for Drowned Men", Quirk.KillRush)]);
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
