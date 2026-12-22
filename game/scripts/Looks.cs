using System.Collections.Generic;
using Godot;

namespace RaidFight;

/// <summary>What each class wears. Adding a class to the game means adding one entry here.</summary>
public static class Looks
{
    public sealed record ClassLook(Color Bar, OutfitSpec Outfit);

    private static readonly Dictionary<string, ClassLook> All = new()
    {
        ["warden"] = new(new Color("#4aa3ff"), new OutfitSpec
        {
            Plate = new("#6f8fb8"), Trim = new("#e3ab46"), Cloth = new("#24519c"), Glow = new("#4fc3ff"), Helm = HelmKind.GreatHelm, Shoulders = ShoulderKind.Plate,
            ShoulderSize = 1.12f, Bulk = 1.08f, Shield = true, Main = WeaponKind.Sword, Stance = Stance.SwordShield,
        }),
        ["reaver"] = new(new Color("#e0452f"), new OutfitSpec
        {
            Plate = new("#8f3a33"), Trim = new("#cbb08a"), Cloth = new("#4a1a1c"), Glow = new("#ff4322"), Hair = new("#c4b6a6"), Helm = HelmKind.Horned, Shoulders = ShoulderKind.Spiked,
            Main = WeaponKind.Axe, Off = WeaponKind.Axe, Stance = Stance.DualWield, BareArms = true, Beard = true, Bulk = 1.1f, Cape = false, ShoulderSize = 1.05f,
        }),
        ["pyromancer"] = new(new Color("#ff8a3c"), new OutfitSpec
        {
            Plate = new("#5c1f35"), Trim = new("#f0b04a"), Cloth = new("#b5301d"), Glow = new("#ff6a14"), Hair = new("#e0561f"), Metal = 0.2f, Robe = true, Helm = HelmKind.Crown, Shoulders = ShoulderKind.Flame,
            Main = WeaponKind.Staff, Stance = Stance.Staff, Bulk = 0.86f, Cape = false, Ears = true, ShoulderSize = 0.9f,
        }),
        ["ranger"] = new(new Color("#7ddc5a"), new OutfitSpec
        {
            Plate = new("#587a3a"), Trim = new("#c79a56"), Cloth = new("#2f5a34"), Leather = new("#77502f"), Glow = new("#a6ff5c"), Hair = new("#8a5a34"), Metal = 0.15f, Helm = HelmKind.Hood, Shoulders = ShoulderKind.Fur,
            Main = WeaponKind.None, Off = WeaponKind.Bow, Stance = Stance.Bow, Bulk = 0.92f, Tabard = false,
        }),
        ["lightbringer"] = new(new Color("#ffe08a"), new OutfitSpec
        {
            Plate = new("#efe3c2"), Trim = new("#e8a93a"), Cloth = new("#f2ead8"), Glow = new("#ffd45e"), Hair = new("#f0cd70"), Metal = 0.4f, Robe = true, Helm = HelmKind.Crown, Shoulders = ShoulderKind.Winged,
            Main = WeaponKind.Staff, Stance = Stance.Staff, Bulk = 0.88f, ShoulderSize = 0.88f,
        }),
    };

    public static ClassLook Of(string cls) => All.TryGetValue(cls, out ClassLook? look) ? look : All["warden"];
    public static IEnumerable<string> Classes => All.Keys;
}
