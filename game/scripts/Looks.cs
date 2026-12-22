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
        ["graveknight"] = new(new Color("#8fd0c0"), new OutfitSpec
        {
            Plate = new("#4a5866"), Trim = new("#9fb4b0"), Cloth = new("#1d3a3f"), Glow = new("#5cffd0"), Skin = new("#a9b8ae"), Helm = HelmKind.Horned, Shoulders = ShoulderKind.Spiked,
            ShoulderSize = 1.15f, Bulk = 1.1f, Main = WeaponKind.Greatsword, Stance = Stance.TwoHand,
        }),
        ["shadowblade"] = new(new Color("#c98bff"), new OutfitSpec
        {
            Plate = new("#3b3148"), Trim = new("#8d7aa8"), Cloth = new("#4b2a6e"), Leather = new("#33262c"), Glow = new("#c07bff"), Metal = 0.2f, Helm = HelmKind.Mask, Shoulders = ShoulderKind.Mantle,
            Main = WeaponKind.Dagger, Off = WeaponKind.Dagger, Stance = Stance.DualWield, Bulk = 0.9f, ShoulderSize = 0.9f,
        }),
        ["frostweaver"] = new(new Color("#6fd6ff"), new OutfitSpec
        {
            Plate = new("#3f78b0"), Trim = new("#cfe9f5"), Cloth = new("#2a5fa0"), Glow = new("#7fe4ff"), Hair = new("#dfeefa"), Metal = 0.3f, Robe = true, Helm = HelmKind.None, Shoulders = ShoulderKind.Crystal,
            Main = WeaponKind.Staff, Stance = Stance.Staff, Bulk = 0.86f, ShoulderSize = 0.88f, Ears = true, Cape = false,
        }),
        ["hexweaver"] = new(new Color("#b06ae0"), new OutfitSpec
        {
            Plate = new("#3a2348"), Trim = new("#8f9c4a"), Cloth = new("#4a1f66"), Glow = new("#8dff4a"), Metal = 0.2f, Robe = true, Helm = HelmKind.Hood, Shoulders = ShoulderKind.Spiked,
            Main = WeaponKind.Staff, Stance = Stance.Staff, Bulk = 0.88f, ShoulderSize = 0.95f,
        }),
        ["stormcaller"] = new(new Color("#5a86ff"), new OutfitSpec
        {
            Plate = new("#35509a"), Trim = new("#d9b45a"), Cloth = new("#5a3a24"), Leather = new("#6b4a2c"), Glow = new("#8fb0ff"), Hair = new("#2e2a33"), Skin = new("#a8714e"), Metal = 0.7f, Helm = HelmKind.Antlers, Shoulders = ShoulderKind.Fur,
            Main = WeaponKind.Mace, Shield = false, Off = WeaponKind.Axe, Stance = Stance.DualWield, Bulk = 1f,
        }),
        ["wildkeeper"] = new(new Color("#ff9d45"), new OutfitSpec
        {
            Plate = new("#6b7d3a"), Trim = new("#b98a4a"), Cloth = new("#70482a"), Glow = new("#8dff7a"), Hair = new("#4f7a34"), Skin = new("#9a7bb0"), Metal = 0f, Robe = true, Helm = HelmKind.Antlers, Shoulders = ShoulderKind.Fur,
            Main = WeaponKind.Staff, Stance = Stance.Staff, Bulk = 0.92f, Ears = true, Cape = false,
        }),
        ["tidecaller"] = new(new Color("#35d6c0"), new OutfitSpec
        {
            Plate = new("#2f8a8c"), Trim = new("#e3cf9a"), Cloth = new("#1f5a78"), Leather = new("#4f5a4a"), Glow = new("#5cfff0"), Hair = new("#205a66"), Skin = new("#6fa8b8"), Metal = 0.5f, Helm = HelmKind.OpenHelm, Shoulders = ShoulderKind.Winged,
            Main = WeaponKind.Mace, Shield = true, Stance = Stance.SwordShield, Bulk = 0.96f,
        }),
    };

    public static ClassLook Of(string cls) => All.TryGetValue(cls, out ClassLook? look) ? look : All["warden"];
    public static IEnumerable<string> Classes => All.Keys;
}
