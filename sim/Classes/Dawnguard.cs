namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Dawnguard
{
    public static readonly ClassDef Class = new("dawnguard", "Dawnguard", Role.Tank, 150f, "Every sword hit builds light, and light becomes a shield.",
    [
        new("hold_the_dawn", "Hold the Dawn", Holy, 0f, 90f, 8f)
            { IsHeal = true, Aim = Aim.Group, Targets = 40, Use = Use.RaidHit, Aura = new("hold_the_dawn", "Hold the Dawn", Holy, 6f) { DamageTaken = 0.75f } },
        new("bulwark", "Bulwark", Holy, 0f, 45f) { Aim = Aim.Self, Use = Use.Endangered, Aura = new("bulwark", "Bulwark", Holy, 8f) { DamageTaken = 0.6f } },
        new("shield_of_dawn", "Shield of Dawn", Holy)
            { Aim = Aim.Self, Use = Use.UnderAttack, Spends = 3, Quick = true, Aura = new("shield_of_dawn", "Shield of Dawn", Holy, 4f) { Block = 4f } },
        new("hallowed_ground", "Hallowed Ground", Holy, 0f, 8f) { Aim = Aim.Self, Aura = Hot("hallowed_ground", "Hallowed Ground", Holy, 8f, 1f, 1f) with { Field = 8f } },
        new("thrown_light", "Thrown Light", Holy, 0f, 10f, 28f, 8f) { Aim = Aim.Chain, Targets = 3, Radius = 12f, Rest = 1f, Use = Use.Stray, ProjectileSpeed = Arrow },
        new("sunstrike", "Sunstrike", Holy, 0f, 0f, Close, 8f) { Lights = 1 },
    ],
    [
        [
            new("dawnguard_oath", "Old Oath", "Takes 4% less damage.",
                new Gain { Taken = 0.96f }),
            new("dawnguard_opening", "Last Vigil", "Bulwark lasts 12 seconds instead of 8.",
                new Tweak("bulwark", s => s with { Aura = s.Aura! with { Duration = 12f } })),
        ],
        [
            new("dawnguard_blade", "Burning Blade", "For packs. Sunstrike jumps to two more enemies within 8 metres for 37.5% each.",
                new Tweak("sunstrike", s => s with { Aim = Aim.Chain, Targets = 3, Radius = 8f, Rest = 0.375f })),
            new("dawnguard_answer", "Radiant Answer", "For repeated hits. Shield of Dawn returns 1 damage each time it blocks.",
                new Tweak("shield_of_dawn", s => s with { Aura = s.Aura! with { Thorns = 1f } })),
        ],
        [
            new("dawnguard_edge", "Honed Edge", "Sunstrike hits for 9.",
                new Tweak("sunstrike", s => s with { Amount = 9f })),
        ],
        [
            new("dawnguard_charge", "Charge of Light", "Learn Charge of Light: jumps to an enemy far away.",
                new Learn(new("charge_of_light", "Charge of Light", Holy, 0f, 20f) { Aim = Aim.Self, Use = Use.Far, Leap = Leap.Front }, "shield_of_dawn")),
            new("dawnguard_braced", "Braced", "Bulwark is ready every 30 seconds.",
                new Tweak("bulwark", s => s with { Cooldown = 30f })),
            new("dawnguard_kind", "Kind Light", "Sunstrike also heals the most hurt ally for a quarter of its damage.",
                new Tweak("sunstrike", s => s with { Gift = 0.25f })),
        ],
        [
            new("dawnguard_thick", "Thick Light", "Shield of Dawn blocks 5 of every hit.",
                new Tweak("shield_of_dawn", s => s with { Aura = s.Aura! with { Block = 5f } })),
        ],
        [
            new("dawnguard_long", "Long Dawn", "Hold the Dawn lasts 10 seconds.",
                new Tweak("hold_the_dawn", s => s with { Aura = s.Aura! with { Duration = 10f } })),
            new("dawnguard_warm", "Warm Light", "Hold the Dawn also heals everybody inside for 15.",
                new Tweak("hold_the_dawn", s => s with { Amount = 15f })),
        ],
    ])
    {
        Charges = "Resolve", MostCharges = 5, Defence = "Kneel",
        Taste = new(0.89f, 0.94f),
    };
}
