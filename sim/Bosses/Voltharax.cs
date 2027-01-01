namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>Keep moving, keep swapping.</summary>
public static class Voltharax
{
    private static readonly AuraDef StaticCharge = new("static_charge", "Static Charge", Storm, 22f) { Harmful = true, MaxStacks = 7, DamageTaken = 1.15f };

    private static readonly AuraDef StormBurn = new("storm_burn", "Storm Burn", Storm, 18f) { Harmful = true, Cleansable = true, MaxStacks = 3, TickEvery = 2f, TickAmount = 2.5f };

    public static readonly EncounterDef Boss = new("voltharax", "Skerry, Storm Drake", "The broken coast",
        new("voltharax", "Skerry, Storm Drake", 2395f)
        {
            Speed = 3.4f, Reach = 4.4f, MeleeDamage = 11f, SwingEvery = 1.6f,
            Abilities =
            [
                new(new("tempest_call", "Tempest Call", Storm, 3f) { Interruptible = true, Danger = Danger.RaidHit }, 27f, 25f)
                {
                    OnFinish = [new HitRaid("Tempest Call", Storm, 36f)],
                },
                new(new("harpoon", "The Harpoon", Storm, 1.4f), 16f, 58f)
                {
                    FromPhase = 1, Holds = 9.5f,
                    OnFinish = [new Zone("harpoon", "The Harpoon", Storm, HazardShape.Circle, 3f)
                    {
                        Place = Place.Open, Delay = 8f, Damage = 40f, MissDamage = 34f, Soak = true, SoakNeeded = new(2, 4, 7, 12), Opens = "The chain brings her down!",
                    }],
                },
                new(new("arc_sweep", "Arc Sweep", Storm, 1.6f), 18f, 33f)
                {
                    UntilPhase = 1,
                    OnFinish = [Beam(1)],
                },
                new(new("arc_sweep", "Arc Sweep", Storm, 1.6f), 8f, 33f)
                {
                    FromPhase = 2,
                    OnFinish = [Beam(2)],
                },
                new(new("thunder_ring", "Thunder Ring", Storm, 1.4f), 11f, 21f)
                {
                    OnFinish = [new Zone("thunder_ring", "Thunder Ring", Storm, HazardShape.Ring, 5.2f)
                    {
                        Place = Place.OnCaster, InnerRadius = 3.2f, GrowSpeed = 5f, Gaps = 3, HalfAngle = 0.42f, Delay = 1.6f, Lasts = 6f, Damage = 32f,
                    }],
                },
                new(new("repulse", "Repulse", Storm, 2.2f), 9f, 29f)
                {
                    FromPhase = 1,
                    OnFinish = [new Repel(8f), new HitRaid("Repulse", Storm, 9f), new Zone("void_pool", "Void Pool", Shadow, HazardShape.Circle, 3f)
                    {
                        Count = new(2, 4, 7, 12), Delay = 2.2f, Lasts = 7f, Damage = 22f, Burn = 9f, Leaves = StormBurn,
                    }, new Afflict(new("living_bomb", "Living Bomb", Storm, 8f) { Harmful = true, Cleansable = true, Effect = Affliction.Bomb })],
                },
                new(new("static_charge", "Static Charge", Storm, 0.8f), 6f, 7f)
                {
                    Target = TargetRule.CurrentTank,
                    OnFinish = [new HitTarget("Static Charge", Storm, 11f) { Aura = StaticCharge, SoloAura = StaticCharge with { Duration = 6f, DamageTaken = 1.35f } }],
                },
                Pulse("discharge", "Discharge", Storm, 13f, 4f, 6f),
            ],
        })
    {
        Intro = "An old drake, badly hurt, with a storm around her.",
        Story = "Hunters put a harpoon through Skerry's chest, and she lived. The storm stayed with her. She sank eleven ships and burned their harbour. She was the last one the twenty beat before they set out and didn't come back.",
        Briefing =
        [
            "Static Charge: Hits the tank every 7 seconds and leaves a charge for 22 seconds. Each charge means 15% more damage taken, up to 7 times. With only one tank it is 35% for 6 seconds.",
            "Arc Sweep: A beam as long as the arena turns around her for 8 seconds, left or right at random. It burns whoever stands in it. Below 30% there are two beams.",
            "Thunder Ring: A ring of lightning rolls outwards from her and damages everybody it passes. It has three gaps.",
            "Tempest Call: After 3 seconds, damages the whole raid heavily.",
            "The Harpoon: Its chain lies on the ground for 8 seconds, and the damage is split between those who hold it. With enough of them, she crashes, is stunned for 8 seconds and takes double damage. With too few, the whole raid takes damage.",
            "Repulse: Throws everybody 8 metres away from her for light damage, and Void Pools appear under several raiders. Living Bomb explodes on the raid after 8s unless dispelled.",
            "Void Pool [Area]: After 2 seconds, damages everybody within 3 metres and burns there for 7 seconds. Whoever is hit takes damage for 18 more seconds, which can be dispelled.",
            "Discharge: Damages the whole raid every 6 seconds. Cannot be avoided.",
        ],
        Phases =
        [
            new(0.65f, "The air itself pushes back!"),
            new(0.3f, "The storm splits in two!") { Turns = true, Pace = 0.85f },
        ],
        EnrageAt = 210f,
        Hardnesses = [1f, 4f, 5f],
        Tuning = [new(2.38f, 1.73f, 1.15f, 1.34f), new(12.782f, 4.41f, 3.612f, 3.234f), new(9.3f, 2.45f, 1.85f, 1.65f), new(15.65f, 2.09f, 1.76f, 1.59f)],
        Drops = new(["Stormwall", "Arc Sweeper", "What the Sky Threw", "Thunderhead Bow", "Conductor's Staff"], ["Hollow Sky Hauberk", "Stormchaser Jerkin", "Robes of the Hollow Storm"],
            ["Thunderhead Greaves", "Updraft Leathers", "Cloudbreak Leggings"], ["Halo of Quiet Thunder", "Static Loop"],
            [("Bottled Lightning", Quirk.Swift), ("Eye of the Storm", Quirk.QuickDefense)]),
    };

    private static Zone Beam(int count) => new("arc_sweep", "Arc Sweep", Storm, HazardShape.Line, 45f)
    {
        Place = Place.OnCaster, Count = count, HalfWidth = 0.9f, TurnRate = 0.32f, Delay = 1.6f, Lasts = 8f, Damage = 15f, Burn = 30f,
    };
}
