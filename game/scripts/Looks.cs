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

    private const int People = 6; // different faces per class; keeps the number of meshes in a big raid sensible
    private static readonly Color[] Skins = [new("#e0a785"), new("#c98a63"), new("#9c6444"), new("#6f4530"), new("#edbd9f"), new("#b57a55")];
    private static readonly Color[] Hairs = [new("#4a2c1a"), new("#d8b061"), new("#1f1a1e"), new("#a34a22"), new("#8c8078"), new("#6b4326")];
    private static readonly Color[] Irises = [new("#3f7fb8"), new("#5a8a3c"), new("#7a4e28"), new("#5c6f86")];
    private static readonly HairKind[] Styles = [HairKind.Long, HairKind.Short, HairKind.Tail, HairKind.Swept, HairKind.Braids, HairKind.Long];
    private static readonly HashSet<string> Otherworldly = ["graveknight", "wildkeeper", "tidecaller"]; // their skin and hair are part of the class

    /// <summary>
    /// This class as worn by one particular person: their own face, hair and build. Better gear shows as more ornate,
    /// brighter armour: grade 0 is worn and dull, grade 3 is what everybody else stops to look at.
    /// </summary>
    public static OutfitSpec For(string cls, string person, int grade)
    {
        OutfitSpec o = Of(cls).Outfit;
        uint h = 2166136261;
        foreach (char c in person) h = (h ^ c) * 16777619;
        int who = (int)(h % People);
        bool slim = who % 2 == 0, own = Otherworldly.Contains(cls);
        float shine = grade switch { 0 => 0.72f, 1 => 0.9f, 2 => 1f, _ => 1.08f };
        Color Dull(Color c, float keep) { float g = c.Luminance; return (new Color(g, g, g).Lerp(c, keep) * shine) with { A = 1 }; }
        return o with
        {
            Skin = own ? o.Skin.Lerp(Skins[who], 0.12f) : Skins[who], Hair = own || cls is "frostweaver" or "pyromancer" && who < 3 ? o.Hair : Hairs[(who + cls.Length) % Hairs.Length],
            HairStyle = Styles[(who + cls.Length) % Styles.Length], Slim = slim, Beard = !slim && (o.Beard || who == 3), Eyes = Irises[(who + cls.Length) % Irises.Length], GlowingEyes = own || o.Helm is HelmKind.GreatHelm or HelmKind.Hood,
            Bulk = o.Bulk * (slim ? 0.93f : 1.02f),
            Plate = Dull(o.Plate, grade == 0 ? 0.6f : 1f), Cloth = Dull(o.Cloth, grade == 0 ? 0.7f : 1f), Trim = grade == 0 ? new Color("#8b7a62") : grade == 3 ? o.Trim.Lerp(new Color("#ffd76a"), 0.45f) : o.Trim,
            Glow = grade == 0 ? (o.Glow * 0.45f) with { A = 1 } : o.Glow, ShoulderSize = o.ShoulderSize * (0.82f + 0.09f * grade),
        };
    }

    /// <summary>How impressive gear of this power looks, 0 to 3.</summary>
    public static int Grade(float power) => power < 1.08f ? 0 : power < 1.32f ? 1 : power < 1.6f ? 2 : 3;
    public static IEnumerable<string> Classes => All.Keys;
}
