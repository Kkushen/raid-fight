namespace RaidFight.Sim;

using static BossParts;
using static School;

/// <summary>Together for one mark, apart for the other.</summary>
public static class Ysolde
{
    private static readonly AuraDef RimeBrand = new("rime_brand", "Rime Brand", Frost, 3.8f) { Harmful = true };
    private static readonly AuraDef SharedWinter = new("shared_winter", "Shared Winter", Frost, 7f) { Harmful = true };
    private static readonly AuraDef Chill = new("chill", "Bone Chill", Frost, 20f) { Harmful = true, Cleansable = true, MaxStacks = 5, Effect = Affliction.Frostbite, Speed = 0.93f, TickEvery = 2f, TickAmount = 1f };

    private static readonly AuraDef IceArmour = new("ice_armour", "Ice Armour", Frost, 12f);

    public static readonly EncounterDef Boss = new("ysolde", "Hedda, Queen of Coldwater", "Coldwater hall",
        new("ysolde", "Hedda, Queen of Coldwater", 2760f)
        {
            Speed = 3.2f, Reach = 3.4f, MeleeDamage = 12f, SwingEvery = 1.7f,
            Abilities =
            [
                new(new("last_hymn", "Hymn of the Hall", Frost, 12f) { Interruptible = true, Danger = Danger.RaidHit }, 14f, 62f)
                {
                    FromPhase = 1, Holds = 4f, OnStart = [new Shell(IceArmour, 0.05f, "Break the ice!", "The ice breaks. Stop her!")], OnFinish = [new HitRaid("Hymn of the Hall", Frost, 40f) { Aura = Chill }],
                },
                new(new("glacial_hymn", "Glacial Hymn", Frost, 3f) { Interruptible = true, Danger = Danger.RaidHit }, 24f, 26f)
                {
                    OnFinish = [new HitRaid("Glacial Hymn", Frost, 30f) { Aura = Chill }],
                },
                new(new("whiteout", "Whiteout", Frost, 3.1f), 6f, 34f)
                {
                    FromPhase = 1,
                    OnStart = [new Zone("whiteout", "Whiteout", Frost, HazardShape.Ring, 60f) { Place = Place.OnCaster, InnerRadius = 9f, WithCast = true, Lasts = 5f, Damage = 28f, Burn = 11f }],
                },
                new(new("shared_winter", "Shared Winter", Frost, 1f), 16f, 31f)
                {
                    Holds = 7f,
                    OnFinish = [new Zone("shared_winter", "Shared Winter", Frost, HazardShape.Circle, 4.5f)
                    {
                        Place = Place.Carried, Delay = 7f, Damage = 112f, MissDamage = 52f, Soak = true, SoakNeeded = new(3, 7, 15, 30), Mark = SharedWinter,
                    }],
                },
                new(new("rime_brand", "Rime Brand", Frost, 1f), 9f, 31f)
                {
                    Holds = 2.9f,
                    OnFinish = [new Zone("rime_brand", "Rime Brand", Frost, HazardShape.Circle, 4.6f)
                    {
                        Place = Place.Carried, Count = new(2, 4, 5, 8), Delay = 3.8f, Damage = 24f, Mark = RimeBrand,
                    }],
                },
                new(new("shatterline", "Shatterline", Frost, 1.2f), 13f, 12f)
                {
                    OnFinish = [new Zone("shatterline", "Shatterline", Frost, HazardShape.Line, 45f)
                    {
                        Place = Place.Aimed, Count = new(2, 3, 5, 7), HalfWidth = 1.1f, Delay = 2f, Lasts = 5f, Damage = 29f, Burn = 9f,
                    }],
                },
                new(new("cold_coffin", "Cold Coffin", Frost, 1.8f), 21f, 38f)
                {
                    Holds = 6f, OnFinish = [new Cage(Halvard.Coffin, new("frozen", "Frozen", Frost, 40f) { Harmful = true, TickEvery = 1f, TickAmount = 4f }) { Count = new(1, 2, 3, 5) }],
                },
                Pulse("biting_cold", "Biting Cold", Frost, 12.5f, 4f, 6f),
            ],
        })
    {
        Intro = "The hall froze with her in it. She is still alive.",
        Story = "Hedda asked the winter to stop her enemies at the door. It killed them, and her people too, and then it went on to the farms. The twenty fought her in her own hall. They write that it was draughty.",
        Briefing =
        [
            "Glacial Hymn: After 3 seconds, damages the whole raid and gives everybody Bone Chill.",
            "Bone Chill [Debuff]: For 20 seconds, hurts every 2 seconds and slows by 7%. Gains a stack every 4s. At 5 stacks, freezes for 2s and resets to 1. Can be dispelled.",
            "Rime Brand: Marks several random raiders. After 4 seconds, each mark bursts and damages everybody within 4 metres of whoever carries it.",
            "Shared Winter: Marks a random raider. After 7 seconds, the damage is split between everybody within 4 metres of them. With too few inside, the whole raid takes damage on top.",
            "Shatterline: Walls of ice shoot from her towards several random raiders after 2 seconds. They damage whoever stands in the way, and stay for 5 seconds.",
            "Cold Coffin: Freezes several random raiders in blocks of ice. They can do nothing and lose health every second, until the others destroy the ice.",
            "Hymn of the Hall: Closes herself in ice worth 5% of her health and sings for 12 seconds. She cannot be interrupted until the ice is broken. At the end, heavy damage and Bone Chill for the whole raid.",
            "Whiteout: After 3 seconds, a storm damages everybody more than 9 metres away from her. It stays there for 5 seconds.",
            "Biting Cold: Damages the whole raid every 6 seconds. Cannot be avoided.",
        ],
        Phases =
        [
            new(0.6f, "The windows burst. Winter comes in!") { Turns = true },
            new(0.25f, "Hedda calls the winter in!") { Pace = 0.8f },
        ],
        EnrageAt = 210f,
        Hardnesses = [1f, 2.8f, 3.6f],
        Tuning = [new(2.29f, 1.24f, 0.6f, 0.8f), new(6.873f, 3.195f, 2.94f, 1.218f), new(9f, 1.8f, 1.94f, 1.62f), new(16.59f, 1.71f, 1.94f, 1.62f)],
        Drops = new(["Frozen Aegis", "Shatterline", "Icicles of the Queen", "Winter's Reach", "Staff of the Frozen Hymn"], ["Glacier Cuirass", "Snowfox Jerkin", "Robes of Shared Winter"],
            ["Rimeforged Greaves", "Thin-Ice Leathers", "Snowdrift Leggings"], ["Hoarfrost Band", "Ring of the Long Night"],
            [("Tear That Never Thawed", Quirk.Steady), ("Whisper of the Hymn", Quirk.QuickKick)]),
    };
}
