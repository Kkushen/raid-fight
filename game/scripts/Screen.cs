using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>
/// Base of every menu screen. A screen is painted from scratch each frame; whatever it paints that can be clicked is
/// registered while painting, so what you see and what you can press never disagree.
/// </summary>
public abstract partial class Screen : Node
{
    protected readonly Painter P = new();
    private readonly List<(Rect2 Area, string Label, Action Do)> _hot = new();
    private SubViewportContainer _stage = null!;
    private SubViewport _world = null!;
    private RaiderView? _model;
    private AudioStreamPlayer _voice = null!;
    private int _frames;
    private bool _placed;

    protected abstract void Open();
    protected abstract void Draw(Vector2 v);
    protected virtual void Back() { }

    public override void _Ready()
    {
        var layer = new CanvasLayer();
        AddChild(layer);
        layer.AddChild(P);
        P.Paint = Paint;
        P.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } m) return;
            // what was painted last lies on top
            for (int i = _hot.Count - 1; i >= 0; i--) if (_hot[i].Area.HasPoint(m.Position)) { Click(); _hot[i].Do(); return; }
        };
        // the chosen raider stands in a small lit stage of their own
        _stage = new SubViewportContainer { Stretch = true, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _world = new SubViewport { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X };
        _stage.AddChild(_world);
        layer.AddChild(_stage);
        _world.AddChild(new Camera3D { Fov = 30f, Position = new Vector3(0, 1.45f, 5.1f), RotationDegrees = new Vector3(-3, 0, 0) });
        _world.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Transparent, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("#8f97c8"), AmbientLightEnergy = 0.55f, TonemapMode = Godot.Environment.ToneMapper.Aces } });
        _world.AddChild(new DirectionalLight3D { LightColor = new Color("#ffe0b8"), LightEnergy = 1.7f, RotationDegrees = new Vector3(-40, 35, 0) });
        _world.AddChild(new DirectionalLight3D { LightColor = new Color("#7c8cff"), LightEnergy = 0.8f, RotationDegrees = new Vector3(-20, -150, 0) });
        AddChild(_voice = new AudioStreamPlayer { VolumeDb = -10f });
        Open();
    }

    private void Click() { _voice.Stream = Audio.Sample("select"); _voice.Play(); }

    /// <summary>Puts a raider on the little stage. Painting decides where the stage goes.</summary>
    protected void Stand(RaiderDef who)
    {
        _model?.QueueFree();
        var fight = new Fight(1, Encounters.All[0], [who]);
        fight.Raiders[0].Pos = System.Numerics.Vector2.Zero;
        fight.Raiders[0].Facing = System.Numerics.Vector2.Normalize(new(0.3f, 1));
        _world.AddChild(_model = new RaiderView(fight.Raiders[0]));
    }

    protected void PlaceModel(Rect2 r)
    {
        _placed = true;
        if (_stage.Position != r.Position) _stage.Position = r.Position;
        if (_stage.Size != r.Size) _stage.Size = r.Size;
    }

    public override void _Process(double delta)
    {
        _model?.Tick(delta, false);
        P.QueueRedraw();
        if (Main.Args.TryGetValue("out", out string? file) && ++_frames == 60) { GetViewport().GetTexture().GetImage().SavePng(file); GetTree().Quit(); }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) Back();
    }

    private void Paint()
    {
        _hot.Clear();
        _placed = false;
        Vector2 v = GetViewport().GetVisibleRect().Size;
        P.Size = v;
        P.DrawRect(new Rect2(Vector2.Zero, v), new Color("#14101c"));
        for (int i = 0; i < 24; i++) P.DrawRect(new Rect2(0, v.Y * i / 24f, v.X, v.Y / 24f + 1), new Color(0.30f, 0.12f, 0.12f, 0.018f * i));
        Draw(v);
        if (_stage.Visible != _placed) _stage.Visible = _placed;
    }

    // ---- parts ------------------------------------------------------------------------------------

    protected Vector2 Mouse => P.GetLocalMousePosition();
    protected static readonly Color Good = new("#7ddc7a"), Bad = new("#ff7a5a"), Soft = new(1, 1, 1, 0.65f);

    protected void Hot(Rect2 r, Action act, string label = "") => _hot.Add((r, label, act));

    /// <summary>Everything under an open dialog stops being clickable.</summary>
    protected void Shield() => _hot.Clear();

    /// <summary>Middle of the clickable thing with this label, for the automatic hand test.</summary>
    public Vector2? Find(string label)
    {
        foreach (var h in _hot) if (h.Label.StartsWith(label, StringComparison.Ordinal)) return h.Area.GetCenter();
        return null;
    }

    protected void Button(Rect2 r, string label, bool on, Action act, int size = 18, bool enabled = true)
    {
        bool over = enabled && r.HasPoint(Mouse);
        P.Panel(r, !enabled ? Painter.Gold.Darkened(0.75f) : on ? Painter.Pale : over ? Painter.Gold : Painter.Gold.Darkened(0.5f));
        if (on && enabled) P.DrawRect(r, new Color(1f, 0.8f, 0.4f, 0.13f));
        P.Text(r.Position + new Vector2(0, r.Size.Y * 0.5f + size * 0.36f), label, size, !enabled ? new Color(1, 1, 1, 0.35f) : on || over ? Painter.Pale : Colors.White, HorizontalAlignment.Center, r.Size.X);
        if (enabled) Hot(r, act, label);
    }

    private static string Trait(float v, string low, string mid, string high) => v < 0.35f ? low : v > 0.68f ? high : mid;

    /// <summary>Everything about one raider: model, traits, friends and talents.</summary>
    protected void Inspect(Rect2 a, RaiderDef d, IReadOnlyDictionary<string, string> names, Action<int, string>? learn, bool talents = true)
    {
        ClassDef cls = Classes.Get(d.Class);
        Color c = RaiderView.ColorOf(d.Class);
        P.Panel(a, Painter.Gold.Darkened(0.35f), 0.9f);
        PlaceModel(new Rect2(a.Position + new Vector2(6, 60), new Vector2(250, 350)));
        P.Text(a.Position + new Vector2(22, 42), d.Name, 32, c.Lightened(0.25f));
        P.Text(a.Position + new Vector2(0, 40), $"{cls.Name}, {d.Role.ToString().ToLowerInvariant()}", 18, new Color(1, 1, 1, 0.75f), HorizontalAlignment.Right, a.Size.X - 22);

        float x = a.Position.X + 270, y = a.Position.Y + 92, w = a.Size.X - 292;
        Personality p = d.Personality;
        (string Label, float Value, string Text)[] traits =
        [
            ("Awareness", p.Awareness, Trait(p.Awareness, "tunnel vision", "keeps an eye out", "sees it coming")),
            ("Greed", p.Greed, Trait(p.Greed, "plays it safe", "one more cast", "will die for damage")),
            ("Composure", p.Composure, Trait(p.Composure, "panics", "holds together", "ice in the veins")),
            ("Discipline", p.Discipline, Trait(p.Discipline, "does their own thing", "listens, mostly", "moves on your word")),
        ];
        foreach (var t in traits)
        {
            P.Text(new Vector2(x, y), t.Label, 17, Colors.White);
            P.Text(new Vector2(x, y), t.Text, 15, Painter.Gold, HorizontalAlignment.Right, w);
            P.Bar(new Rect2(x, y + 9, w, 9), t.Value, t.Label == "Greed" ? new Color("#d9702e") : new Color("#4f9fd0"));
            y += 48;
        }
        foreach (Bond b in d.Bonds.Where(b => names.ContainsKey(b.OtherId)).OrderByDescending(b => MathF.Abs(b.Value)).Take(4))
        {
            P.Text(new Vector2(x, y), b.Value > 0 ? "Friends with" : "Rival of", 15, b.Value > 0 ? new Color("#7ddc7a") : new Color("#ff7a5a"));
            P.Text(new Vector2(x, y), names[b.OtherId], 16, Colors.White, HorizontalAlignment.Right, w);
            y += 25;
        }

        if (!talents) return;
        // talents: three rows, one choice each
        y = a.Position.Y + 436;
        P.Text(new Vector2(a.Position.X + 22, y), "Talents", 20, Painter.Pale);
        y += 14;
        float cw = (a.Size.X - 44 - 16) / 3f, ch = MathF.Min(140, (a.End.Y - y - 24) / cls.Tree.Length - 8);
        for (int row = 0; row < cls.Tree.Length; row++)
        {
            for (int k = 0; k < cls.Tree[row].Length; k++)
            {
                TalentDef t = cls.Tree[row][k];
                int at = row;
                var r = new Rect2(a.Position.X + 22 + k * (cw + 8), y, cw, ch);
                bool on = d.Talents.Contains(t.Id), over = r.HasPoint(P.GetLocalMousePosition());
                P.Panel(r, on ? c.Lightened(0.2f) : over ? Painter.Gold : Painter.Gold.Darkened(0.6f));
                if (on) P.DrawRect(r, new Color(c, 0.16f));
                P.Text(r.Position + new Vector2(10, 22), t.Name, 16, on ? Colors.White : new Color(1, 1, 1, 0.75f));
                P.Paragraph(r.Position + new Vector2(10, 43), t.Text, 13, new Color(1, 1, 1, on ? 0.85f : 0.55f), cw - 18);
                if (learn is not null) Hot(r, () => learn(at, t.Id));
            }
            y += ch + 9;
        }
    }
}
