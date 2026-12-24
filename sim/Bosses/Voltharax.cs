namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>Keep moving, keep swapping.</summary>
public static class Voltharax
{
    private static readonly AuraDef StaticCharge = new("static_charge", "Static Charge", Storm, 22f) { Harmful = true, MaxStacks = 7, DamageTaken = 1.15f };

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
                        Count = new(2, 4, 7, 12), Delay = 2.2f, Lasts = 7f, Damage = 22f, Burn = 9f,
                    }],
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
        Story = "Hunters put a harpoon through Skerry's chest, and she lived. The storm has not left the coast since. She has sunk eleven ships and burned the harbour they came from.",
        Briefing =
        [
            "Static Charge piles up on the tank. Swap tanks before it kills them.",
            "Arc Sweep turns around the boss. Walk ahead of it, not through it.",
            "Thunder Ring rolls outward with three gaps. Stand in a gap.",
            "Tempest Call hits everybody. Kick it.",
            "Below 65% Repulse throws you back and leaves pools where you land. Whoever stands in one keeps burning until dispelled.",
        ],
        Phases =
        [
            new(0.65f, "The air itself pushes back!"),
            new(0.3f, "The storm splits in two!") { Pace = 0.85f },
        ],
        EnrageAt = 210f,
        Hardnesses = [1f, 4f, 5f],
        Tuning = [new(2.38f, 1.73f, 1.15f, 1.34f), new(15.33f, 4.83f, 4.25f, 3.83f), new(8.23f, 2.29f, 1.76f, 1.59f), new(15.65f, 2.09f, 1.76f, 1.59f)],
        Drops = new(["Stormwall", "Arc Sweeper", "What the Sky Threw", "Thunderhead Bow", "Conductor's Staff"], ["Hollow Sky Hauberk", "Stormchaser Jerkin", "Robes of the Hollow Storm"],
            ["Thunderhead Greaves", "Updraft Leathers", "Cloudbreak Leggings"], ["Halo of Quiet Thunder", "Static Loop"],
            [("Bottled Lightning", Quirk.Fleet), ("Eye of the Storm", Quirk.QuickDefense)]),
    };

    // The briefing promises this, but it has never been in the fight. To switch it on, put it in front of Boss and give the zone "Leaves = StormBurn".
    // That makes the fight harder, so Tuning has to follow.
    private static readonly AuraDef StormBurn = new("storm_burn", "Storm Burn", Storm, 18f) { Harmful = true, Cleansable = true, MaxStacks = 3, TickEvery = 2f, TickAmount = 2.5f };

    private static Zone Beam(int count) => new("arc_sweep", "Arc Sweep", Storm, HazardShape.Line, 45f)
    {
        Place = Place.OnCaster, Count = count, HalfWidth = 0.9f, TurnRate = 0.32f, Delay = 1.6f, Lasts = 8f, Damage = 15f, Burn = 30f,
    };
}
