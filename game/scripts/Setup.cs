using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>Raid setup: pick a boss and a raid size, look at who is coming, and change their talents.</summary>
public partial class Setup(Main main) : Node
{
    private readonly Painter _p = new();
    private readonly List<(Rect2 Area, Action Do)> _hot = new();
    private SubViewportContainer _stage = null!;
    private SubViewport _world = null!;
    private Node3D? _model;
    private RaiderView? _raiderView;
    private EncounterDef _boss = Encounters.All[0];
    private RaiderDef[] _raid = [];
    private int _size = 5, _seed = 1, _who;

    public override void _Ready()
    {
        _raid = Main.RaidOf(_size, _seed).ToArray();
        var layer = new CanvasLayer();
        AddChild(layer);
        layer.AddChild(_p);
        _p.Paint = Draw;
        _p.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } m) return;
            foreach ((Rect2 area, Action act) in _hot.ToArray()) if (area.HasPoint(m.Position)) { act(); return; }
        };
        // the chosen raider stands in a small lit stage of their own
        _stage = new SubViewportContainer { Stretch = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        _world = new SubViewport { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X };
        _stage.AddChild(_world);
        layer.AddChild(_stage);
        var camera = new Camera3D { Fov = 30f, Position = new Vector3(0, 1.45f, 5.1f), RotationDegrees = new Vector3(-3, 0, 0) };
        _world.AddChild(camera);
        _world.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Transparent, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("#8f97c8"), AmbientLightEnergy = 0.55f, TonemapMode = Godot.Environment.ToneMapper.Aces } });
        _world.AddChild(new DirectionalLight3D { LightColor = new Color("#ffe0b8"), LightEnergy = 1.7f, RotationDegrees = new Vector3(-40, 35, 0) });
        _world.AddChild(new DirectionalLight3D { LightColor = new Color("#7c8cff"), LightEnergy = 0.8f, RotationDegrees = new Vector3(-20, -150, 0) });
        Pose();
    }

    private void Pose()
    {
        _model?.QueueFree();
        var fight = new Fight(1, _boss, [_raid[_who]]);
        fight.Raiders[0].Pos = System.Numerics.Vector2.Zero;
        fight.Raiders[0].Facing = System.Numerics.Vector2.Normalize(new(0.3f, 1));
        _raiderView = new RaiderView(fight.Raiders[0]);
        _model = _raiderView;
        _world.AddChild(_model);
    }

    private int _frames;

    public override void _Process(double delta)
    {
        _raiderView?.Tick(delta, false);
        _p.QueueRedraw();
        if (Main.Args.TryGetValue("out", out string? file) && ++_frames == 60) { GetViewport().GetTexture().GetImage().SavePng(file); GetTree().Quit(); }
    }

    private void Resize(int size) { (_size, _who) = (size, 0); _raid = Main.RaidOf(size, _seed).ToArray(); Pose(); }
    private void Reroll() { _seed++; _who = 0; _raid = Roster.Generate(_seed, _size).ToArray(); Pose(); }

    private void Learn(int row, string id)
    {
        RaiderDef r = _raid[_who];
        TalentDef[] options = Classes.Get(r.Class).Tree[row];
        List<string> kept = r.Talents.Where(t => options.All(o => o.Id != t)).ToList();
        if (!r.Talents.Contains(id)) kept.Add(id);
        _raid[_who] = r with { Talents = kept };
    }

    // ---- drawing --------------------------------------------------------------------------------

    private void Button(Rect2 r, string label, bool on, Action act, int size = 18)
    {
        bool over = r.HasPoint(_p.GetLocalMousePosition());
        _p.Panel(r, on ? Painter.Pale : over ? Painter.Gold : Painter.Gold.Darkened(0.5f));
        if (on) _p.DrawRect(r, new Color(1f, 0.8f, 0.4f, 0.13f));
        _p.Text(r.Position + new Vector2(0, r.Size.Y * 0.5f + size * 0.36f), label, size, on || over ? Painter.Pale : Colors.White, HorizontalAlignment.Center, r.Size.X);
        _hot.Add((r, act));
    }

    private static string Trait(float v, string low, string mid, string high) => v < 0.35f ? low : v > 0.68f ? high : mid;

    private void Draw()
    {
        _hot.Clear();
        Vector2 v = GetViewport().GetVisibleRect().Size;
        _p.Size = v;
        _p.DrawRect(new Rect2(Vector2.Zero, v), new Color("#14101c"));
        for (int i = 0; i < 24; i++) _p.DrawRect(new Rect2(0, v.Y * i / 24f, v.X, v.Y / 24f + 1), new Color(0.30f, 0.12f, 0.12f, 0.018f * i));
        _p.Text(new Vector2(48, 66), "Assemble the raid", 44, Painter.Pale);

        // bosses
        float x = 48, w = 330;
        for (int i = 0; i < Encounters.All.Length; i++)
        {
            EncounterDef b = Encounters.All[i];
            var r = new Rect2(x, 104 + i * 92, w, 80);
            bool on = b == _boss, over = r.HasPoint(_p.GetLocalMousePosition());
            _p.Panel(r, on ? Painter.Pale : over ? Painter.Gold : Painter.Gold.Darkened(0.55f));
            _p.DrawRect(new Rect2(r.Position, new Vector2(7, r.Size.Y)), SpellFx.Tint(ArenaTheme.Of(b.ThemeId).Flame));
            _p.Text(r.Position + new Vector2(22, 32), b.Name, 21, Colors.White);
            _p.Text(r.Position + new Vector2(22, 58), b.Title, 16, new Color(1, 1, 1, 0.65f));
            _hot.Add((r, () => _boss = b));
        }
        float y = 104 + Encounters.All.Length * 92 + 26;
        _p.Text(new Vector2(x, y), "Raid size", 19, Painter.Pale);
        int k = 0;
        foreach (int size in new[] { 5, 10, 20, 40 }) { Button(new Rect2(x + k * 84, y + 14, 76, 46), size.ToString(), _size == size, () => Resize(size), 21); k++; }
        Button(new Rect2(x, y + 76, w, 44), "Call other raiders", false, Reroll);
        Button(new Rect2(x, v.Y - 112, w, 70), "Pull!", true, () => main.StartFight(_boss, _raid, _seed), 30);

        // what to know before pulling, in the space under the shorter raid lists
        if (_raid.Length <= 10)
        {
            float top = 104 + _raid.Length * MathF.Min(66, (v.Y - 160) / _raid.Length) + 14;
            var note = new Rect2(418, top, v.X - 418 - 700 - 10, v.Y - top - 42);
            if (note.Size.Y > 150)
            {
                _p.Panel(note, Painter.Gold.Darkened(0.55f), 0.8f);
                _p.Text(note.Position + new Vector2(20, 34), "What to know", 21, Painter.Pale);
                float line = note.Position.Y + 66;
                foreach (string s in _boss.Briefing.Prepend(_boss.Intro).Where(s => s != ""))
                {
                    float used = _p.Paragraph(new Vector2(note.Position.X + 20, line), s, 17, new Color(1, 1, 1, line < note.Position.Y + 67 ? 0.9f : 0.7f), note.Size.X - 40);
                    line += used + 10;
                    if (line > note.End.Y - 26) break;
                }
            }
        }

        // the raid
        float rx = 418, rw = v.X - rx - 700;
        int columns = _raid.Length > 20 ? 2 : 1, perColumn = (_raid.Length + columns - 1) / columns;
        float rowH = MathF.Min(66, (v.Y - 160) / perColumn), colW = rw / columns;
        for (int i = 0; i < _raid.Length; i++)
        {
            RaiderDef d = _raid[i];
            int index = i;
            var r = new Rect2(rx + i / perColumn * colW, 104 + i % perColumn * rowH, colW - 10, rowH - 7);
            Color c = RaiderView.ColorOf(d.Class);
            _p.Panel(r, _who == i ? Painter.Pale : r.HasPoint(_p.GetLocalMousePosition()) ? Painter.Gold : Painter.Gold.Darkened(0.6f));
            _p.DrawRect(new Rect2(r.Position, new Vector2(6, r.Size.Y)), c);
            bool tall = rowH > 50;
            _p.Text(r.Position + new Vector2(16, tall ? 25 : r.Size.Y * 0.5f + 6), d.Name, tall ? 20 : 16, c.Lightened(0.25f));
            string what = $"{Classes.Get(d.Class).Name}, {d.Role.ToString().ToLowerInvariant()}";
            if (tall) _p.Text(r.Position + new Vector2(16, 47), what, 14, new Color(1, 1, 1, 0.65f));
            else if (colW > 250) _p.Text(r.Position + new Vector2(0, r.Size.Y * 0.5f + 5), what, 12, new Color(1, 1, 1, 0.6f), HorizontalAlignment.Right, r.Size.X - 8);
            if (tall && d.Temper != "") _p.Text(r.Position + new Vector2(0, 27), d.Temper, 15, Painter.Gold, HorizontalAlignment.Right, r.Size.X - 12);
            _hot.Add((r, () => { _who = index; Pose(); }));
        }

        Inspect(new Rect2(v.X - 684, 104, 636, v.Y - 146));
    }

    private void Inspect(Rect2 a)
    {
        RaiderDef d = _raid[_who];
        ClassDef cls = Classes.Get(d.Class);
        Color c = RaiderView.ColorOf(d.Class);
        _p.Panel(a, Painter.Gold.Darkened(0.35f), 0.9f);
        (_stage.Position, _stage.Size) = (a.Position + new Vector2(6, 60), new Vector2(250, 350));
        _p.Text(a.Position + new Vector2(22, 42), d.Name, 32, c.Lightened(0.25f));
        _p.Text(a.Position + new Vector2(0, 40), $"{cls.Name}, {d.Role.ToString().ToLowerInvariant()}", 18, new Color(1, 1, 1, 0.75f), HorizontalAlignment.Right, a.Size.X - 22);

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
            _p.Text(new Vector2(x, y), t.Label, 17, Colors.White);
            _p.Text(new Vector2(x, y), t.Text, 15, Painter.Gold, HorizontalAlignment.Right, w);
            _p.Bar(new Rect2(x, y + 9, w, 9), t.Value, t.Label == "Greed" ? new Color("#d9702e") : new Color("#4f9fd0"));
            y += 48;
        }
        var names = _raid.ToDictionary(r => r.Id, r => r.Name);
        foreach (Bond b in d.Bonds.Where(b => names.ContainsKey(b.OtherId)).OrderByDescending(b => MathF.Abs(b.Value)).Take(4))
        {
            _p.Text(new Vector2(x, y), b.Value > 0 ? "Friends with" : "Rival of", 15, b.Value > 0 ? new Color("#7ddc7a") : new Color("#ff7a5a"));
            _p.Text(new Vector2(x, y), names[b.OtherId], 16, Colors.White, HorizontalAlignment.Right, w);
            y += 25;
        }

        // talents: three rows, one choice each
        y = a.Position.Y + 436;
        _p.Text(new Vector2(a.Position.X + 22, y), "Talents", 20, Painter.Pale);
        y += 14;
        float cw = (a.Size.X - 44 - 16) / 3f, ch = MathF.Min(140, (a.End.Y - y - 24) / cls.Tree.Length - 8);
        for (int row = 0; row < cls.Tree.Length; row++)
        {
            for (int k = 0; k < cls.Tree[row].Length; k++)
            {
                TalentDef t = cls.Tree[row][k];
                int at = row;
                var r = new Rect2(a.Position.X + 22 + k * (cw + 8), y, cw, ch);
                bool on = d.Talents.Contains(t.Id), over = r.HasPoint(_p.GetLocalMousePosition());
                _p.Panel(r, on ? c.Lightened(0.2f) : over ? Painter.Gold : Painter.Gold.Darkened(0.6f));
                if (on) _p.DrawRect(r, new Color(c, 0.16f));
                _p.Text(r.Position + new Vector2(10, 22), t.Name, 16, on ? Colors.White : new Color(1, 1, 1, 0.75f));
                _p.Paragraph(r.Position + new Vector2(10, 43), t.Text, 13, new Color(1, 1, 1, on ? 0.85f : 0.55f), cw - 18);
                _hot.Add((r, () => Learn(at, t.Id)));
            }
            y += ch + 9;
        }
    }
}
