using System;
using System.Collections.Generic;
using Godot;

namespace RaidFight;

public enum Bone
{
    Hips, Abdomen, Torso, Neck, Head, ShoulderL, UpperArmL, LowerArmL, HandL, ShoulderR, UpperArmR, LowerArmR, HandR,
    UpperLegL, LowerLegL, FootL, UpperLegR, LowerLegR, FootR
}

/// <summary>How a character carries their weapon. Decides stance and attack moves.</summary>
public enum Stance { SwordShield, DualWield, TwoHand, Staff, Bow, Unarmed }

/// <summary>
/// Our own heroic skeleton (metres, T-pose, facing +Z, left is +X, every rest rotation zero), plus its animations:
/// legs and body language are retargeted once from the free CC0 clips, arms and attacks are authored here.
/// All characters, humanoid bosses included, share one skeleton layout and one set of clips per stance.
/// </summary>
public static class Rig
{
    public const int Count = (int)Bone.FootR + 1;
    public const string SkeletonName = "Rig";

    /// <summary>Joint positions at rest.</summary>
    public static readonly Vector3[] Joint =
    [
        new(0, 1.04f, 0), new(0, 1.15f, 0), new(0, 1.30f, 0), new(0, 1.63f, -0.01f), new(0, 1.71f, 0.01f),
        new(0.07f, 1.52f, -0.01f), new(0.25f, 1.53f, -0.01f), new(0.55f, 1.53f, -0.01f), new(0.82f, 1.53f, -0.01f),
        new(-0.07f, 1.52f, -0.01f), new(-0.25f, 1.53f, -0.01f), new(-0.55f, 1.53f, -0.01f), new(-0.82f, 1.53f, -0.01f),
        new(0.13f, 1.0f, 0), new(0.14f, 0.55f, 0.01f), new(0.14f, 0.1f, -0.02f),
        new(-0.13f, 1.0f, 0), new(-0.14f, 0.55f, 0.01f), new(-0.14f, 0.1f, -0.02f),
    ];

    public static readonly int[] Parent = [-1, 0, 1, 2, 3, 2, 5, 6, 7, 2, 9, 10, 11, 0, 13, 14, 0, 16, 17];

    private static readonly string[] Source =
    [
        "Hips", "Abdomen", "Torso", "Neck", "Head", "Shoulder.L", "UpperArm.L", "LowerArm.L", "Fist.L", "Shoulder.R", "UpperArm.R", "LowerArm.R", "Fist.R",
        "UpperLeg.L", "LowerLeg.L", "Foot.L", "UpperLeg.R", "LowerLeg.R", "Foot.R",
    ];

    public sealed class Clip(int frames)
    {
        public const float Rate = 30f;
        public readonly int Frames = frames;
        public readonly Vector3[] Hips = new Vector3[frames];
        public readonly Quaternion[,] Local = new Quaternion[frames, Count];
        public float Length => (Frames - 1) / Rate;
    }

    private static Dictionary<string, Clip>? _base;
    private static readonly Dictionary<Stance, AnimationLibrary> Libraries = new();
    private static Skin? _skin;

    public static Skeleton3D NewSkeleton()
    {
        var sk = new Skeleton3D { Name = SkeletonName };
        for (int i = 0; i < Count; i++)
        {
            sk.AddBone(((Bone)i).ToString());
            if (Parent[i] >= 0) sk.SetBoneParent(i, Parent[i]);
            sk.SetBoneRest(i, new Transform3D(Basis.Identity, Joint[i] - (Parent[i] >= 0 ? Joint[Parent[i]] : Vector3.Zero)));
        }
        sk.ResetBonePoses();
        return sk;
    }

    public static Skin Skin
    {
        get
        {
            if (_skin is not null) return _skin;
            _skin = new Skin();
            for (int i = 0; i < Count; i++) _skin.AddBind(i, new Transform3D(Basis.Identity, -Joint[i]));
            return _skin;
        }
    }

    // ---- retargeting ----------------------------------------------------------------------------

    private static Dictionary<string, Clip> Base => _base ??= Retarget();

    private static Dictionary<string, Clip> Retarget()
    {
        var clips = new Dictionary<string, Clip>();
        Node3D model = GD.Load<PackedScene>("res://art/characters/Knight.fbx").Instantiate<Node3D>();
        var sk = (Skeleton3D)model.FindChildren("*", "Skeleton3D", true, false)[0];
        var player = (AnimationPlayer)model.FindChildren("*", "AnimationPlayer", true, false)[0];
        Transform3D toModel = Transform3D.Identity;
        for (Node? n = sk; n is Node3D n3; n = n.GetParent()) toModel = n3.Transform * toModel;

        int bones = sk.GetBoneCount();
        var restGlobal = new Quaternion[bones];
        for (int b = 0; b < bones; b++) restGlobal[b] = (toModel * sk.GetBoneGlobalRest(b)).Basis.GetRotationQuaternion();
        var from = new int[Count];
        for (int i = 0; i < Count; i++) from[i] = sk.FindBone(Source[i]);
        int body = sk.FindBone("Body"), footL = sk.FindBone("Foot.L"), footR = sk.FindBone("Foot.R");
        Vector3 bodyRest = (toModel * sk.GetBoneGlobalRest(body)).Origin;

        foreach (string full in player.GetAnimationList())
        {
            Animation a = player.GetAnimation(full);
            string name = full[(full.IndexOf('|') + 1)..];
            var pos = new int[bones];
            var rot = new int[bones];
            var scl = new int[bones];
            for (int b = 0; b < bones; b++)
            {
                var path = new NodePath("CharacterArmature/Skeleton3D:" + sk.GetBoneName(b));
                pos[b] = a.FindTrack(path, Animation.TrackType.Position3D);
                rot[b] = a.FindTrack(path, Animation.TrackType.Rotation3D);
                scl[b] = a.FindTrack(path, Animation.TrackType.Scale3D);
            }
            var clip = new Clip((int)Math.Round(a.Length * Clip.Rate) + 1);
            var g = new Transform3D[bones];
            var global = new Quaternion[Count];
            for (int f = 0; f < clip.Frames; f++)
            {
                double t = Math.Min(a.Length, (double)f / Clip.Rate);
                for (int b = 0; b < bones; b++)
                {
                    Transform3D rest = sk.GetBoneRest(b);
                    Vector3 p = pos[b] >= 0 ? a.PositionTrackInterpolate(pos[b], t) : rest.Origin;
                    Quaternion q = rot[b] >= 0 ? a.RotationTrackInterpolate(rot[b], t) : rest.Basis.GetRotationQuaternion();
                    Vector3 s = scl[b] >= 0 ? a.ScaleTrackInterpolate(scl[b], t) : rest.Basis.Scale;
                    var local = new Transform3D(new Basis(q).ScaledLocal(s), p);
                    int up = sk.GetBoneParent(b);
                    g[b] = (up >= 0 ? g[up] : toModel) * local;
                }
                for (int i = 0; i < Count; i++)
                {
                    global[i] = (g[from[i]].Basis.GetRotationQuaternion() * restGlobal[from[i]].Inverse()).Normalized();
                    clip.Local[f, i] = Parent[i] < 0 ? global[i] : (global[Parent[i]].Inverse() * global[i]).Normalized();
                }
                Vector3 hips = Joint[0] + (g[body].Origin - bodyRest);
                float wantFeet = MathF.Max(0f, MathF.Min(g[footL].Origin.Y, g[footR].Origin.Y) - 0.03f);
                hips.Y = 0f;
                hips.Y = wantFeet - Lowest(clip, f, hips, feetOnly: true);
                hips.Y += MathF.Max(0f, 0.02f - Lowest(clip, f, hips, feetOnly: false));
                clip.Hips[f] = hips;
            }
            clips[name] = clip;
        }
        model.Free();
        return clips;
    }

    private static readonly (Bone Bone, Vector3 Offset, bool Foot)[] Probes =
    [
        (Bone.FootL, new(0, -0.1f, 0.2f), true), (Bone.FootL, new(0, -0.1f, -0.06f), true), (Bone.FootR, new(0, -0.1f, 0.2f), true), (Bone.FootR, new(0, -0.1f, -0.06f), true),
        (Bone.Torso, new(0, 0.15f, -0.22f), false), (Bone.Torso, new(0, 0.15f, 0.22f), false), (Bone.Hips, new(0, 0, -0.18f), false), (Bone.Hips, new(0, 0, 0.18f), false), (Bone.Head, new(0, 0.12f, -0.14f), false),
    ];

    private static float Lowest(Clip clip, int frame, Vector3 hips, bool feetOnly)
    {
        Span<Quaternion> q = stackalloc Quaternion[Count];
        Span<Vector3> p = stackalloc Vector3[Count];
        for (int i = 0; i < Count; i++)
        {
            int up = Parent[i];
            q[i] = up < 0 ? clip.Local[frame, i] : q[up] * clip.Local[frame, i];
            p[i] = up < 0 ? hips : p[up] + q[up] * (Joint[i] - Joint[up]);
        }
        float low = float.MaxValue;
        foreach ((Bone b, Vector3 o, bool foot) in Probes)
            if (foot || !feetOnly) low = MathF.Min(low, (p[(int)b] + q[(int)b] * o).Y);
        return low;
    }

    // ---- authored poses --------------------------------------------------------------------------

    /// <summary>An arm described the way an animator would: how far it is lifted out, swung forward, bent and turned (degrees).</summary>
    private readonly record struct Arm(float Out, float Fwd, float Bend, float Turn = 0, float WristX = 0, float WristY = 0)
    {
        public static Arm Mix(Arm a, Arm b, float t) => new(Mathf.Lerp(a.Out, b.Out, t), Mathf.Lerp(a.Fwd, b.Fwd, t), Mathf.Lerp(a.Bend, b.Bend, t), Mathf.Lerp(a.Turn, b.Turn, t), Mathf.Lerp(a.WristX, b.WristX, t), Mathf.Lerp(a.WristY, b.WristY, t));
    }

    /// <summary>Upper body key: left arm, right arm, and torso pitch/twist/lean. Crouch lowers the hips.</summary>
    private readonly record struct Key(float T, Arm L, Arm R, float Pitch = 0, float Twist = 0, float Lean = 0, float Step = 0);

    private static Quaternion Rot(Vector3 axis, float degrees) => new(axis, Mathf.DegToRad(degrees));

    private static void SetArm(Clip c, int f, Arm a, float side)
    {
        int shoulder = side > 0 ? (int)Bone.ShoulderL : (int)Bone.ShoulderR;
        Quaternion hang = Rot(Vector3.Back, -side * (90f - a.Out));
        Quaternion upper = Rot(Vector3.Right, -a.Fwd) * hang * Rot(Vector3.Right, a.Turn * side);
        Quaternion straight = Rot(Vector3.Back, -side * 90f);
        Quaternion bend = straight.Inverse() * Rot(Vector3.Right, -a.Bend) * straight;
        c.Local[f, shoulder] = Rot(Vector3.Back, side * MathF.Max(0, a.Out - 60f) * 0.25f);
        c.Local[f, shoulder + 1] = upper.Normalized();
        c.Local[f, shoulder + 2] = bend.Normalized();
        // keep the weapon upright and a little outwards while the forearm is raised, instead of leaning across the face
        float level = -(a.Out * 0.85f + 7f) * Mathf.Clamp((a.Bend - 25f) / 45f, 0f, 1f);
        c.Local[f, shoulder + 3] = (Rot(Vector3.Right, a.WristX + level) * Rot(Vector3.Up, a.WristY * side)).Normalized();
    }

    private static void SetSpine(Clip c, int f, Key k)
    {
        Quaternion half = (Rot(Vector3.Up, k.Twist * 0.5f) * Rot(Vector3.Right, k.Pitch * 0.5f) * Rot(Vector3.Back, k.Lean * 0.5f)).Normalized();
        c.Local[f, (int)Bone.Abdomen] = half;
        c.Local[f, (int)Bone.Torso] = half;
        c.Local[f, (int)Bone.Neck] = Quaternion.Identity;
        c.Local[f, (int)Bone.Head] = (Rot(Vector3.Up, -k.Twist * 0.8f) * Rot(Vector3.Right, -k.Pitch * 0.8f)).Normalized();
    }

    /// <summary>A braced fighting stance for the legs. <paramref name="step"/> pushes the weight onto the front foot.</summary>
    private static void SetLegs(Clip c, int f, float step, float sink, float turn)
    {
        float front = 24f + step * 26f + sink, back = -14f - step * 20f + sink * 0.6f, knee = 30f + step * 16f + sink * 2f, rear = 20f + sink * 1.6f;
        c.Local[f, (int)Bone.Hips] = Rot(Vector3.Up, -12f + turn);
        c.Local[f, (int)Bone.UpperLegL] = (Rot(Vector3.Up, 16f - turn) * Rot(Vector3.Right, -front) * Rot(Vector3.Back, 9f)).Normalized();
        c.Local[f, (int)Bone.LowerLegL] = Rot(Vector3.Right, knee);
        c.Local[f, (int)Bone.FootL] = (Rot(Vector3.Back, -9f) * Rot(Vector3.Right, front - knee)).Normalized();
        c.Local[f, (int)Bone.UpperLegR] = (Rot(Vector3.Up, -28f - turn) * Rot(Vector3.Right, -back) * Rot(Vector3.Back, -10f)).Normalized();
        c.Local[f, (int)Bone.LowerLegR] = Rot(Vector3.Right, rear);
        c.Local[f, (int)Bone.FootR] = (Rot(Vector3.Back, 10f) * Rot(Vector3.Right, back - rear)).Normalized();
        var hips = new Vector3(0, 0, step * 0.22f);
        hips.Y = -Lowest(c, f, hips, feetOnly: true);
        c.Hips[f] = hips;
    }

    /// <summary>
    /// Turns a handful of poses into motion. For a blow (anything that does not breathe) the hips and chest run ahead of
    /// the arms, the second pose whips into the third, and the knees take the weight, which is what makes it look heavy.
    /// </summary>
    private static Clip Author(float length, bool breathe, params Key[] keys)
    {
        const float lead = 0.045f;
        var c = new Clip((int)MathF.Round(length * Clip.Rate) + 1);
        for (int f = 0; f < c.Frames; f++)
        {
            float t = f / Clip.Rate;
            float wave = breathe ? MathF.Sin(t / length * MathF.Tau) : 0f;
            Key arms = Sample(keys, t, !breathe), body = breathe ? arms : Sample(keys, MathF.Min(length, t + lead), true);
            Arm l = arms.L, r = arms.R;
            l = l with { Out = l.Out + wave * 1.6f, Bend = l.Bend + wave * 2f };
            r = r with { Out = r.Out + wave * 1.6f, Bend = r.Bend - wave * 2f };
            float weight = breathe ? 0f : Mathf.Clamp(MathF.Abs(body.Pitch - keys[0].Pitch) / 40f + MathF.Abs(body.Twist - keys[0].Twist) / 110f, 0f, 1f);
            SetSpine(c, f, body with { Pitch = body.Pitch + wave * 1.5f });
            SetArm(c, f, l, 1f);
            SetArm(c, f, r, -1f);
            SetLegs(c, f, body.Step, weight * 16f + wave * 1.2f, (body.Twist - keys[0].Twist) * 0.35f);
        }
        return c;
    }

    private static Key Sample(Key[] keys, float t, bool blow)
    {
        int i = 0;
        while (i + 2 < keys.Length && t > keys[i + 1].T) i++;
        Key a = keys[i], b = keys[Math.Min(i + 1, keys.Length - 1)];
        float k = b.T > a.T ? Mathf.Clamp((t - a.T) / (b.T - a.T), 0, 1) : 0;
        k = blow && i == 0 ? 1 - (1 - k) * (1 - k) : blow && i == 1 ? k * k : k * k * (3 - 2 * k);
        return new Key(t, Arm.Mix(a.L, b.L, k), Arm.Mix(a.R, b.R, k), Mathf.Lerp(a.Pitch, b.Pitch, k), Mathf.Lerp(a.Twist, b.Twist, k), Mathf.Lerp(a.Lean, b.Lean, k), Mathf.Lerp(a.Step, b.Step, k));
    }

    /// <summary>Legs and torso from a retargeted clip, arms carried the way this stance carries its weapon.</summary>
    private static Clip Carry(Clip source, Arm l, Arm r, float keep)
    {
        var c = new Clip(source.Frames);
        for (int f = 0; f < c.Frames; f++)
        {
            for (int i = 0; i < Count; i++) c.Local[f, i] = source.Local[f, i];
            c.Hips[f] = source.Hips[f];
            foreach (float side in new[] { 1f, -1f })
            {
                SetArm(c, f, side > 0 ? l : r, side);
                for (int i = side > 0 ? 5 : 9; i <= (side > 0 ? 8 : 12); i++)
                    c.Local[f, i] = c.Local[f, i].Slerp(source.Local[f, i], i is 8 or 12 ? 0f : keep);
            }
        }
        return c;
    }

    public static AnimationLibrary Library(Stance stance)
    {
        if (Libraries.TryGetValue(stance, out AnimationLibrary? done)) return done;
        var lib = new AnimationLibrary();
        void Add(string name, Clip clip, bool loop = false) => lib.AddAnimation(name, ToAnimation(clip, loop));

        (Arm l, Arm r, float twist) = stance switch
        {
            Stance.SwordShield => (new Arm(24, 34, 82, 18), new Arm(32, -6, 78, -8), 8f),
            Stance.DualWield => (new Arm(34, 14, 74), new Arm(34, 0, 82), 0f),
            Stance.TwoHand => (new Arm(16, 42, 62, 34), new Arm(26, 10, 82, 10), -10f),
            Stance.Staff => (new Arm(28, 22, 70, 0), new Arm(24, 22, 78), 0f),
            Stance.Bow => (new Arm(30, 30, 40, 0), new Arm(28, 10, 80), 14f),
            _ => (new Arm(24, 20, 90), new Arm(24, 20, 90), 0f),
        };
        Add("Idle", Author(2.4f, true, new Key(0, l, r, 6, twist), new Key(2.4f, l, r, 6, twist)), loop: true);
        Add("Run", Carry(Base["Run"], l, r, 0.35f), loop: true);
        foreach (string plain in new[] { "Death", "Victory", "Roll", "RecieveHit" }) Add(plain, Base[plain], plain == "Victory");

        switch (stance)
        {
            case Stance.SwordShield:
            case Stance.Unarmed:
                Add("Attack1", Author(0.66f, false, new Key(0, l, r, 6, twist), new Key(0.2f, l, new Arm(105, -30, 95, 0), 0, -34, 0, 0.1f), new Key(0.33f, l, new Arm(40, 78, 18, 0, 60), 20, 30, 0, 1f), new Key(0.42f, l, new Arm(20, 52, 12, 0, 70), 22, 42, 0, 1f), new Key(0.66f, l, r, 6, twist)));
                Add("Attack2", Author(0.66f, false, new Key(0, l, r, 6, twist), new Key(0.2f, new Arm(20, 20, 100, 20), r, 4, 38, 0, 0f), new Key(0.32f, new Arm(30, 88, 30, 10), r, 16, -26, 0, 1.1f), new Key(0.44f, new Arm(30, 84, 36, 10), r, 14, -24, 0, 1f), new Key(0.66f, l, r, 6, twist)));
                break;
            case Stance.DualWield:
                Add("Attack1", Author(0.58f, false, new Key(0, l, r, 8), new Key(0.17f, l, new Arm(115, -20, 100), 0, -36, 0, 0.2f), new Key(0.29f, l, new Arm(30, 80, 14, 0, 60), 22, 34, 0, 1f), new Key(0.38f, l, new Arm(12, 50, 10, 0, 70), 24, 44, 0, 1f), new Key(0.58f, l, r, 8)));
                Add("Attack2", Author(0.62f, false, new Key(0, l, r, 8), new Key(0.18f, new Arm(120, -10, 100), new Arm(120, -10, 100), -16, 0, 0, 0.1f), new Key(0.31f, new Arm(26, 82, 14, 0, 60), new Arm(26, 82, 14, 0, 60), 30, 0, 0, 1.2f), new Key(0.4f, new Arm(20, 48, 10, 0, 70), new Arm(20, 48, 10, 0, 70), 34, 0, 0, 1.2f), new Key(0.62f, l, r, 8)));
                break;
            case Stance.TwoHand:
                Add("Attack1", Author(0.8f, false, new Key(0, l, r, 6, twist), new Key(0.28f, new Arm(70, 130, 95, 20), new Arm(120, 0, 105), -14, -20, 0, 0f), new Key(0.42f, new Arm(10, 72, 24, 30), new Arm(16, 80, 14, 0, 62), 34, 18, 0, 1.4f), new Key(0.54f, new Arm(10, 46, 20, 30), new Arm(14, 48, 10, 0, 70), 38, 22, 0, 1.4f), new Key(0.8f, l, r, 6, twist)));
                Add("Attack2", Author(0.8f, false, new Key(0, l, r, 6, twist), new Key(0.26f, new Arm(40, 60, 80), new Arm(80, -40, 70), 6, -62, 0, 0.2f), new Key(0.42f, new Arm(30, 60, 50), new Arm(78, 60, 12, 0, 60), 12, 40, 0, 1.1f), new Key(0.54f, new Arm(30, 40, 60), new Arm(50, 88, 24, 0, 60), 12, 62, 0, 1.1f), new Key(0.8f, l, r, 6, twist)));
                break;
            default:
                Add("Attack1", Author(0.66f, false, new Key(0, l, r, 6, twist), new Key(0.2f, l, new Arm(60, -20, 100), -4, -30), new Key(0.34f, l, new Arm(26, 84, 20), 18, 24, 0, 1f), new Key(0.66f, l, r, 6, twist)));
                break;
        }

        if (stance == Stance.Bow)
        {
            // left arm out to the target, right hand hauls the string back to the cheek
            var aim = new Arm(80, 8, 4);
            Add("Cast", Author(1.2f, false, new Key(0, l, r, 4, 20), new Key(0.3f, aim, new Arm(80, 50, 100), 0, -62), new Key(0.9f, aim, new Arm(88, -14, 138), -3, -70), new Key(1.2f, aim, new Arm(88, -16, 140), -3, -70)));
            Add("Release", Author(0.42f, false, new Key(0, aim, new Arm(88, -16, 138), -3, -70), new Key(0.07f, aim with { Bend = 14 }, new Arm(96, -46, 96), -6, -74), new Key(0.2f, aim, new Arm(80, -40, 90), -3, -66), new Key(0.42f, l, r, 4, twist)));
        }
        else
        {
            // staff held high, free hand gathering power
            Arm lift = new(48, 62, 58, 0, 0), gather = new(52, 74, 44, 0, -30);
            Add("Cast", Author(1.0f, true, new Key(0, gather, lift, -4, 6), new Key(0.5f, gather with { Fwd = 86, Out = 44 }, lift with { Fwd = 68 }, -7, 10), new Key(1f, gather, lift, -4, 6)), loop: true);
            Add("Release", Author(0.5f, false, new Key(0, gather, lift, -6, -14), new Key(0.1f, new Arm(30, 30, 80), new Arm(60, 88, 10, 0, 20), 18, 18, 0, 1f), new Key(0.24f, new Arm(30, 20, 80), new Arm(56, 84, 14, 0, 20), 16, 20, 0, 1f), new Key(0.5f, l, r, 6, twist)));
        }
        Add("Block", Author(0.5f, false, new Key(0, l, r, 6, twist), new Key(0.12f, new Arm(30, 72, 88, 20), r, 16, 16, 0, 0.8f), new Key(0.5f, new Arm(30, 72, 88, 20), r, 16, 16, 0, 0.8f)));
        Libraries[stance] = lib;
        return lib;
    }

    private static Animation ToAnimation(Clip clip, bool loop)
    {
        var a = new Animation { Length = clip.Length, LoopMode = loop ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None };
        int p = a.AddTrack(Animation.TrackType.Position3D);
        a.TrackSetPath(p, $"{SkeletonName}:{Bone.Hips}");
        for (int f = 0; f < clip.Frames; f++) a.PositionTrackInsertKey(p, f / Clip.Rate, clip.Hips[f]);
        for (int i = 0; i < Count; i++)
        {
            int t = a.AddTrack(Animation.TrackType.Rotation3D);
            a.TrackSetPath(t, $"{SkeletonName}:{(Bone)i}");
            for (int f = 0; f < clip.Frames; f++) a.RotationTrackInsertKey(t, f / Clip.Rate, clip.Local[f, i].Normalized());
        }
        a.Optimize();
        return a;
    }
}
