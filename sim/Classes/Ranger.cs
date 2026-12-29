namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Ranger
{
    private static readonly AuraDef Sting = Dot("serpent_sting", "Serpent Sting", Nature, 15f, 1f, 1f);

    public static readonly ClassDef Class = new("ranger", "Ranger", Role.Ranged, 90f, "Builds focus on the move and spends it standing still.",
    [
        new("rapid_fire", "Rapid Fire", Physical, 3f, 45f, 28f, 5f) { TickEvery = 0.375f, Mobile = true, ProjectileSpeed = Arrow },
        new("serpent_sting", "Serpent Sting", Nature, 0f, 0f, 28f, 3f) { Cost = 10f, Use = Use.Missing, ProjectileSpeed = Arrow, Aura = Sting },
        new("volley", "Volley", Physical, 0f, 6f, 28f, 10f) { Cost = 30f, Aim = Aim.Blast, Radius = 7f, Use = Use.Crowd },
        new("aimed_shot", "Aimed Shot", Physical, 2f, 0f, 28f, 28f) { Cost = 35f, ProjectileSpeed = Arrow },
        new("quick_shot", "Quick Shot", Physical, 0f, 0f, 28f, 11.5f) { Gives = 10f, ProjectileSpeed = Arrow },
    ],
    [
        [
            new("ranger_aim", "Good Eyes", "Deals 4% more damage.",
                new Gain { Damage = 1.04f }),
            new("ranger_opening", "Running Shot", "Cast Aimed Shot while moving.",
                new Tweak("aimed_shot", s => s with { Mobile = true })),
        ],
        [
            new("ranger_ricochet", "Ricochet", "For packs. Quick Shot bounces to two additional targets within 10 metres for 4 each.",
                new Tweak("quick_shot", s => s with { Aim = Aim.Chain, Targets = 3, Radius = 10f, Rest = 4f / 11.5f })),
            new("ranger_steady", "Steady Hands", "For long openings. After standing still for 3 seconds, Aimed Shot costs 25 focus instead of 35.",
                new Tweak("aimed_shot", s => s with { SteadyCost = 25f })),
        ],
        [
            new("ranger_arrows", "Better Arrows", "Quick Shot hits for 12.",
                new Tweak("quick_shot", s => s with { Amount = 12f })),
        ],
        [
            new("ranger_jump", "Leap Back", "Learn Leap Back: jumps out of danger and heals for 10.",
                new Learn(new("leap_back", "Leap Back", Physical, 0f, 20f, 28f, 10f) { Aim = Aim.Self, IsHeal = true, Use = Use.Danger, Leap = Leap.Away })),
            new("ranger_feet", "Light Feet", "Runs 15% faster.",
                new Gain { Speed = 1.15f }),
            new("ranger_profile", "Keep Low", "Low Profile is ready again in half the time.",
                new Habit(Quirk.QuickDefense)),
        ],
        [
            new("ranger_eye", "Killer's Eye", "Rapid Fire hits 40% harder below 30% health.",
                new Tweak("rapid_fire", s => s with { Finisher = 1.4f })),
        ],
        [
            new("ranger_mark", "Hunter's Mark", "Everybody deals 3% more to an enemy with Serpent Sting.",
                new Tweak("serpent_sting", s => s with { Aura = s.Aura! with { DamageTaken = 1.03f } })),
            new("ranger_quiver", "Full Quiver", "Rapid Fire also fills focus.",
                new Tweak("rapid_fire", s => s with { Gives = 100f })),
        ],
    ])
    {
        Resource = Resource.Focus, StartsWith = 50f, Defence = "Low Profile",
        Main = MainStat.Agility, Taste = new(1.09f, 0.95f),
    };
}
