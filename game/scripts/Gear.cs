using System;
using Godot;

namespace RaidFight;

/// <summary>Every piece of armor and every weapon in the game, sculpted in code and hung on bones.</summary>
public static class Gear
{
    private static readonly Color Steel = new("#9fb0c4"), Gold = new("#e0a43c"), Leather = new("#7a4a2c"), Dark = new("#3a3544"), Skin = new("#e8b08a");

    public static (Color, float Metal, float Rough) BodyPaint(string cls, string part)
    {
        (Color main, Color second, Color hair) = cls switch
        {
            "warden" => (new Color("#6f87a8"), new Color("#2c5fa8"), new Color("#5a3a22")),
            "lightbringer" => (new Color("#e9dcc0"), new Color("#c98f2e"), new Color("#f0c869")),
            "reaver" => (new Color("#5a2a2a"), new Color("#a83224"), new Color("#c9c2c2")),
            "pyromancer" => (new Color("#a8321f"), new Color("#6d1b3a"), new Color("#e8622a")),
            _ => (new Color("#4f8a3a"), new Color("#7a5230"), new Color("#b5652c")),
        };
        return part switch
        {
            "Skin" => (Skin, 0, 0.6f),
            "Face" => (new Color("#fff4e6"), 0, 0.5f),
            "Hair" => (hair, 0, 0.55f),
            "Armor" or "Main" or "Clothes" => (main, cls is "warden" ? 0.55f : 0.05f, cls is "warden" ? 0.4f : 0.8f),
            "Gold" => (Gold, 0.7f, 0.35f),
            "Belt" or "Detail" => (Leather, 0, 0.7f),
            "Hat" or "Red" or "Details" => (second, 0.05f, 0.7f),
            _ => (Dark, 0.4f, 0.5f),
        };
    }

    private static ShaderMaterial Metal(Color c) => Forge.Paint(c, 0.55f, 9f, 0.34f, 0.65f, rim: 0.5f);
    private static ShaderMaterial Cloth(Color c) => Forge.Paint(c, 0.5f, 8f, 0.85f, rim: 0.4f);

    public static void Dress(RaiderView v, string cls)
    {
        switch (cls)
        {
            case "warden":
                Shoulders(v, 0.34f, Metal(new Color("#4f7ec2")), Metal(Gold), 3, gem: new Color("#5cc8ff"));
                Sword(v, 1.15f, Metal(Steel), Metal(Gold), new Color("#4ab4ff"), 0.6f);
                Shield(v);
                break;
            case "lightbringer":
                Shoulders(v, 0.27f, Metal(new Color("#f1e2bd")), Metal(Gold), 2, gem: new Color("#ffd35c"));
                Staff(v, new Color("#ffcf5a"), Metal(Gold), halo: true);
                break;
            case "reaver":
                Shoulders(v, 0.33f, Metal(new Color("#7c2f2b")), Metal(new Color("#c9b29a")), 4, spikes: true, gem: new Color("#ff4a2a"));
                Axe(v, "Fist.R");
                Axe(v, "Fist.L");
                break;
            case "pyromancer":
                Shoulders(v, 0.25f, Metal(new Color("#8e2436")), Metal(Gold), 3, spikes: true, gem: new Color("#ff8a2a"));
                Staff(v, new Color("#ff5a14"), Metal(new Color("#5b3a34")), halo: false);
                break;
            case "ranger":
                Shoulders(v, 0.25f, Cloth(new Color("#5d7f39")), Metal(new Color("#c49a55")), 2);
                Bow(v);
                break;
        }
    }

    private static void Shoulders(RaiderView v, float size, Material plate, Material trim, int layers, bool spikes = false, Color? gem = null)
    {
        foreach (float side in new[] { 1f, -1f })
        {
            Node3D s = v.Socket(side > 0 ? "UpperArm.L" : "UpperArm.R");
            var root = new Node3D { Position = new Vector3(side * 0.07f, 0.07f, 0), RotationDegrees = new Vector3(0, 0, -side * 22f) };
            s.AddChild(root);
            for (int i = 0; i < layers; i++)
            {
                float k = 1f - i * 0.17f;
                var layer = new Node3D { Position = new Vector3(side * (0.02f + 0.045f * i) * size / 0.3f, (0.10f - 0.085f * i) * size / 0.3f, 0), RotationDegrees = new Vector3(0, 0, -side * 9f * i), Scale = new Vector3(1f, 0.82f, 1.18f) * size * (0.78f + 0.12f * (layers - 1 - i) + 0.1f) };
                layer.AddChild(Forge.Part(Forge.Lathe([new(0.98f, -0.05f), new(0.95f, 0.18f), new(0.8f, 0.48f), new(0.5f, 0.72f), new(0f, 0.84f)], 12), plate));
                layer.AddChild(Forge.Part(Forge.Lathe([new(0.94f, -0.12f), new(1.08f, -0.1f), new(1.09f, 0.05f), new(0.97f, 0.09f)], 12), trim));
                root.AddChild(layer);
                if (i == 0 && gem is Color g)
                    layer.AddChild(Forge.Part(Forge.Rock(5, 0.7f, 10), Forge.Glow(g, 2.2f), new Vector3(side * 0.25f, 0.62f, 0.45f), scale: new Vector3(0.2f, 0.26f, 0.2f)));
                if (spikes)
                    for (int n = -1; n <= 1; n++)
                        layer.AddChild(Forge.Part(Forge.Lathe([new(0.17f, 0), new(0.12f, 0.3f), new(0f, 0.85f * k)], 6), trim, new Vector3(side * 0.5f, 0.42f, n * 0.5f), new Vector3(n * 22f, 0, -side * 48f)));
            }
        }
    }

    private static void Sword(RaiderView v, float length, Material steel, Material trim, Color glow, float width)
    {
        Node3D hand = Grip(v, "Fist.R");
        Vector2[] blade = [new(-0.07f * width * 1.7f, 0.12f), new(0.07f * width * 1.7f, 0.12f), new(0.1f * width * 1.7f, length * 0.3f), new(0.08f * width * 1.7f, length * 0.85f), new(0f, length), new(-0.08f * width * 1.7f, length * 0.85f), new(-0.1f * width * 1.7f, length * 0.3f)];
        hand.AddChild(Forge.Part(Forge.Ridge(blade, 0.026f, new Vector2(0, length * 0.5f), 0.6f), steel));
        hand.AddChild(Forge.Part(new BoxMesh { Size = new Vector3(0.022f, length * 0.55f, 0.062f) }, Forge.Glow(glow, 1.5f), new Vector3(0, length * 0.45f, 0)));
        Vector2[] guard = [new(-0.24f, 0.17f), new(-0.17f, 0.06f), new(0f, 0.03f), new(0.17f, 0.06f), new(0.24f, 0.17f), new(0.13f, 0.14f), new(0f, 0.15f), new(-0.13f, 0.14f)];
        hand.AddChild(Forge.Part(Forge.Ridge(guard, 0.05f, new Vector2(0, 0.09f)), trim));
        hand.AddChild(Forge.Part(new CylinderMesh { TopRadius = 0.025f, BottomRadius = 0.025f, Height = 0.24f }, Cloth(Leather), new Vector3(0, -0.04f, 0)));
        hand.AddChild(Forge.Part(Forge.Rock(3, 0.8f), trim, new Vector3(0, -0.18f, 0), scale: Vector3.One * 0.055f));
        Tip(v, hand, length * 0.8f);
    }

    private static void Axe(RaiderView v, string bone)
    {
        Node3D hand = Grip(v, bone);
        hand.AddChild(Forge.Part(new CylinderMesh { TopRadius = 0.024f, BottomRadius = 0.028f, Height = 0.95f }, Cloth(new Color("#4a2f22")), new Vector3(0, 0.27f, 0)));
        Vector2[] head = [new(0.0f, 0.5f), new(0.14f, 0.55f), new(0.34f, 0.36f), new(0.4f, 0.62f), new(0.34f, 0.88f), new(0.14f, 0.7f), new(0f, 0.74f), new(-0.13f, 0.62f)];
        hand.AddChild(Forge.Part(Forge.Ridge(head, 0.04f, new Vector2(0.13f, 0.62f), 0.7f), Metal(new Color("#b9aeb0"))));
        hand.AddChild(Forge.Part(Forge.Lathe([new(0.045f, 0.52f), new(0.06f, 0.55f), new(0.06f, 0.7f), new(0.045f, 0.73f)], 8), Metal(new Color("#8c2a20"))));
        hand.AddChild(Forge.Part(Forge.Rock(8, 0.7f), Forge.Glow(new Color("#ff3a1c"), 2f), new Vector3(0.12f, 0.62f, 0), scale: new Vector3(0.045f, 0.06f, 0.06f)));
        if (bone.EndsWith('R')) Tip(v, hand, 0.65f);
    }

    private static void Staff(RaiderView v, Color glow, Material metal, bool halo)
    {
        Node3D hand = Grip(v, "Fist.R");
        hand.AddChild(Forge.Part(new CylinderMesh { TopRadius = 0.026f, BottomRadius = 0.032f, Height = 1.75f }, Cloth(new Color("#5a3826")), new Vector3(0, 0.2f, 0)));
        for (int i = 0; i < 3; i++) hand.AddChild(Forge.Part(Forge.Lathe([new(0.03f, 0), new(0.05f, 0.02f), new(0.05f, 0.06f), new(0.03f, 0.08f)], 8), metal, new Vector3(0, 0.35f + i * 0.24f, 0)));
        if (halo)
        {
            hand.AddChild(Forge.Part(new TorusMesh { InnerRadius = 0.17f, OuterRadius = 0.225f, Rings = 24, RingSegments = 6 }, metal, new Vector3(0, 1.28f, 0), new Vector3(90, 0, 0)));
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 0.62f;
                hand.AddChild(Forge.Part(Forge.Lathe([new(0.035f, 0), new(0f, 0.2f)], 5), metal, new Vector3(MathF.Sin(a) * 0.21f, 1.28f + MathF.Cos(a) * 0.21f, 0), new Vector3(0, 0, -Mathf.RadToDeg(a))));
            }
        }
        else
        {
            foreach (float side in new[] { 1f, -1f })
            {
                Vector2[] claw = [new(0.02f * side, 1.0f), new(0.15f * side, 1.1f), new(0.23f * side, 1.28f), new(0.14f * side, 1.52f), new(0.15f * side, 1.3f), new(0.07f * side, 1.16f)];
                if (side < 0) Array.Reverse(claw);
                hand.AddChild(Forge.Part(Forge.Ridge(claw, 0.03f, new Vector2(0.14f * side, 1.24f)), metal));
            }
        }
        hand.AddChild(Forge.Part(Forge.Rock(21, 0.6f, 12), Forge.Glow(glow, 3f), new Vector3(0, 1.28f, 0), scale: new Vector3(0.09f, 0.13f, 0.09f)));
        hand.AddChild(new OmniLight3D { LightColor = glow, LightEnergy = 0.7f, OmniRange = 2.2f, Position = new Vector3(0, 1.28f, 0) });
        Tip(v, hand, 1.28f);
    }

    private static void Bow(RaiderView v)
    {
        Node3D hand = Grip(v, "Fist.L");
        Material wood = Cloth(new Color("#8a5a2e")), gold = Metal(Gold);
        foreach (float side in new[] { 1f, -1f })
        {
            Vector2[] limb = [new(-0.03f, 0f), new(0.04f, 0f), new(0.07f, 0.3f * side), new(0.0f, 0.62f * side), new(-0.16f, 0.82f * side), new(-0.05f, 0.58f * side), new(0.0f, 0.3f * side)];
            if (side < 0) Array.Reverse(limb);
            hand.AddChild(Forge.Part(Forge.Ridge(limb, 0.035f, new Vector2(0.02f, 0.35f * side), 0.6f), wood));
            hand.AddChild(Forge.Part(Forge.Rock(31, 0.7f), gold, new Vector3(0.05f, 0.3f * side, 0), scale: new Vector3(0.045f, 0.07f, 0.045f)));
        }
        hand.AddChild(Forge.Part(new CylinderMesh { TopRadius = 0.005f, BottomRadius = 0.005f, Height = 1.62f }, Forge.Glow(new Color("#c8ff9a"), 0.8f), new Vector3(-0.15f, 0, 0)));
        Tip(v, hand, 0f);
        Node3D back = v.Socket("Torso");
        var quiver = new Node3D { Position = new Vector3(-0.12f, 0.08f, -0.27f), RotationDegrees = new Vector3(0, 0, 24) };
        back.AddChild(quiver);
        quiver.AddChild(Forge.Part(Forge.Lathe([new(0, -0.28f), new(0.075f, -0.27f), new(0.1f, 0.26f), new(0.08f, 0.26f)], 9), Cloth(Leather)));
        for (int i = 0; i < 5; i++) quiver.AddChild(Forge.Part(new BoxMesh { Size = new Vector3(0.012f, 0.2f, 0.05f) }, Cloth(new Color("#e8e2c8")), new Vector3(MathF.Sin(i * 1.3f) * 0.05f, 0.34f, MathF.Cos(i * 1.3f) * 0.05f)));
    }

    private static void Shield(RaiderView v)
    {
        Node3D arm = v.Socket("LowerArm.L");
        // the arm rests pointing out along +X, so the shield face looks along +Z with "up" on +Y
        var root = new Node3D { Position = new Vector3(0.16f, 0f, 0.13f) };
        arm.AddChild(root);
        Vector2[] plate = [new(0f, -0.56f), new(0.27f, -0.3f), new(0.37f, 0.05f), new(0.35f, 0.4f), new(0.13f, 0.36f), new(0f, 0.47f), new(-0.13f, 0.36f), new(-0.35f, 0.4f), new(-0.37f, 0.05f), new(-0.27f, -0.3f)];
        var rim = new Vector2[plate.Length];
        for (int i = 0; i < plate.Length; i++) rim[i] = plate[i] * 1.13f;
        root.AddChild(Forge.Part(Forge.Ridge(rim, 0.05f, Vector2.Zero, 0.85f), Metal(Gold)));
        root.AddChild(Forge.Part(Forge.Ridge(plate, 0.085f, Vector2.Zero, 0.8f), Metal(new Color("#3f6fb8")), new Vector3(0, 0, 0.02f)));
        root.AddChild(Forge.Part(Forge.Rock(12, 0.65f, 10), Forge.Glow(new Color("#66d0ff"), 2.2f), new Vector3(0, 0.02f, 0.1f), scale: new Vector3(0.08f, 0.13f, 0.05f)));
    }

    /// <summary>A hand-held frame: +Y runs along the weapon. At rest the arm points sideways, so the weapon points forward.</summary>
    private static Node3D Grip(RaiderView v, string bone)
    {
        Node3D socket = v.Socket(bone);
        float side = bone.EndsWith('L') ? 1f : -1f;
        var grip = new Node3D { Position = new Vector3(side * 0.07f, 0, 0), RotationDegrees = new Vector3(90, 0, 0) };
        socket.AddChild(grip);
        return grip;
    }

    private static void Tip(RaiderView v, Node3D hand, float y)
    {
        var tip = new Node3D { Position = new Vector3(0, y, 0) };
        hand.AddChild(tip);
        v.SetTip(tip);
    }
}
