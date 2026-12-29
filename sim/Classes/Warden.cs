namespace RaidFight.Sim;

using static ClassParts;
using static School;

internal static class Warden
{
    private static readonly SpellDef GuardBlow = new("guard_blow", "Guard Blow", Physical, Range: Close, Amount: 5f);

    public static readonly ClassDef Class = new("warden", "Warden", Role.Tank, 160f, "Every hit makes her angrier. She catches the big ones and hits back.",
    [
        new("unstoppable", "Unstoppable", Physical, 0f, 90f) { Aim = Aim.Self, Use = Use.Endangered, Quick = true, Aura = new("unstoppable", "Unstoppable", Physical, 8f) { Absorb = 60f, Firm = true } },
        new("counter_guard", "Counter Guard", Physical, 0f, 10f)
            { Cost = 20f, Aim = Aim.Self, Use = Use.UnderAttack, Timed = true, Aura = new("counter_guard", "Counter Guard", Physical, 2f) { DamageTaken = 0.3f, Stores = 40f, EndsWith = GuardBlow } },
        new("shield_quake", "Shield Quake", Physical, 0f, 12f, Close, 8f) { Aim = Aim.Blast, Radius = 6f, Aura = new("stunned", "Stunned", Physical, 1.5f) { Harmful = true, AddsOnly = true, Stuns = true } },
        new("reckless_spin", "Reckless Spin", Physical, 0f, 0f, Close, 10f) { Cost = 30f, Aim = Aim.Blast, Radius = 6f },
        new("carve", "Carve", Physical, 0f, 0f, Close, 7f) { Gives = 5f },
    ],
    [
        [
            new("warden_scars", "Old Scars", "Takes 4% less damage.",
                new Gain { Taken = 0.96f }),
            new("warden_opening", "Cheap Guard", "Counter Guard costs 10 rage instead of 20.",
                new Tweak("counter_guard", s => s with { Cost = 10f })),
        ],
        [
            new("warden_wide", "Wide Carve", "Carve also hits a second enemy for 3.",
                new Tweak("carve", s => s with { Aim = Aim.Chain, Targets = 2, Radius = 8f, Rest = 0.5f })),
            new("warden_blow", "Heavy Answer", "Counter Guard ends with a blow for 12.",
                new Tweak("counter_guard", s => s with { Aura = s.Aura! with { EndsWith = GuardBlow with { Amount = 12f } } })),
        ],
        [
            new("warden_temper", "Hot Temper", "Every hit she takes gives 7 rage.",
                new Gain { Rage = 2f }),
        ],
        [
            new("warden_leap", "War Leap", "Learn War Leap: jumps to an enemy far away.",
                new Learn(new("war_leap", "War Leap", Physical, 0f, 20f) { Aim = Aim.Self, Use = Use.Far, Quick = true, Leap = Leap.Front }, "counter_guard")),
            new("warden_long", "Steady Shield", "Counter Guard lasts 3 seconds.",
                new Tweak("counter_guard", s => s with { Aura = s.Aura! with { Duration = 3f } })),
            new("warden_follow", "Follow Me", "Shield Quake also makes everybody run 20% faster for 4 seconds.",
                new Tweak("shield_quake", s => s with { Then = new("follow_me", "Follow Me", Physical, Range: 40f) { IsHeal = true, Aim = Aim.Group, Targets = 40, Aura = new("follow_me", "Follow Me", Physical, 4f) { Speed = 1.2f } } })),
        ],
        [
            new("warden_swing", "Whirling Axe", "Reckless Spin hits for 14.",
                new Tweak("reckless_spin", s => s with { Amount = 14f })),
        ],
        [
            new("warden_plate", "Thick Plate", "Unstoppable takes 90 damage.",
                new Tweak("unstoppable", s => s with { Aura = s.Aura! with { Absorb = 90f } })),
            new("warden_cry", "Battle Cry", "Unstoppable also gives everybody else a shield of 12.",
                new Tweak("unstoppable", s => s with { Then = new("battle_cry", "Battle Cry", Physical, Range: 40f) { IsHeal = true, Aim = Aim.Group, Targets = 40, Aura = new("battle_cry", "Battle Cry", Physical, 8f) { Absorb = 12f } } })),
        ],
    ])
    {
        Resource = Resource.Rage, StartsWith = 0f, HitGives = 5f, Defence = "Behind the Shield",
        Taste = new(1.06f, 0.92f),
    };
}
