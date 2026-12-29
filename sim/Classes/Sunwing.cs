namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Sunwing
{
    public static readonly ClassDef Class = new("sunwing", "Sunwing", Role.Melee, 100f, "Holy blows that gather light, then a dive from the air.",
    [
        new("holy_fire", "Holy Fire", Fire, 0f, 60f) { Aim = Aim.Self, Quick = true, Aura = new("holy_fire", "Holy Fire", Fire, 8f) { DamageDone = 1.3f } },
        new("glide", "Glide", Holy, 0f, 20f) { Aim = Aim.Self, Use = Use.Far, Quick = true, Leap = Leap.Front },
        new("dive", "Dive", Holy, 1f, 0f, 15f, 34f) { Aim = Aim.Chain, Targets = 6, Radius = 5f, Rest = 15f / 34f, Spends = 5, Aloft = true, Leap = Leap.Front },
        new("flare", "Flare", Holy, 0f, 8f, Close, 8f) { Aim = Aim.Blast, Radius = 6f, Use = Use.Crowd, Lights = 1 },
        new("bright_swing", "Bright Swing", Holy, 0f, 0f, Close, 11f) { Lights = 1 },
    ],
    [
        [
            new("sunwing_grace", "Grace", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
            new("sunwing_opening", "Falling Star", "Dive deals 35% more damage below 30% target health.",
                new Tweak("dive", s => s with { Finisher = 1.35f })),
        ],
        [
            new("sunwing_landing", "Blessed Landing", "Dive also heals the five most hurt for 6.",
                new Tweak("dive", s => s with { Then = new("blessed_landing", "Blessed Landing", Holy, Range: 30f, Amount: 6f) { IsHeal = true, Aim = Aim.Group, Targets = 5 } })),
            new("sunwing_wide", "Wide Swing", "Bright Swing also hits a second enemy for 4.",
                new Tweak("bright_swing", s => s with { Aim = Aim.Chain, Targets = 2, Radius = 6f, Rest = 4f / 11f })),
        ],
        [
            new("sunwing_mace", "Heavy Mace", "Bright Swing hits for 11.5.",
                new Tweak("bright_swing", s => s with { Amount = 11.5f })),
        ],
        [
            new("sunwing_swift", "Swift Wings", "Dive can start on the run.",
                new Tweak("dive", s => s with { Mobile = true })),
            new("sunwing_feather", "Soft Landing", "After a Dive she takes 40% less damage for 3 seconds.",
                new Tweak("dive", s => s with { CasterAura = new("soft_landing", "Soft Landing", Holy, 3f) { DamageTaken = 0.6f } })),
            new("sunwing_wings", "Wings for All", "Holy Fire also makes everybody run 25% faster for 6 seconds.",
                new Tweak("holy_fire", s => s with { Then = new("wings_for_all", "Wings for All", Holy, Range: 40f) { IsHeal = true, Aim = Aim.Group, Targets = 40, Aura = new("wings_for_all", "Wings for All", Holy, 6f) { Speed = 1.25f } } })),
        ],
        [
            new("sunwing_high", "High Flight", "Dive hits for 38.",
                new Tweak("dive", s => s with { Amount = 38f, Rest = s.Rest * 34f / 38f })),
        ],
        [
            new("sunwing_long", "Long Fire", "Holy Fire lasts 12 seconds.",
                new Tweak("holy_fire", s => s with { Aura = s.Aura! with { Duration = 12f } })),
            new("sunwing_dawn", "First Light", "Holy Fire also fills her light.",
                new Tweak("holy_fire", s => s with { Lights = 5 })),
        ],
    ])
    {
        Charges = "Light", MostCharges = 5, Defence = "Hover",
        Main = MainStat.Strength, Taste = new(1.23f, 0.87f),
    };
}
