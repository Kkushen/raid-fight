using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>Raid frames, boss frame, order buttons, speech bubbles and combat text. Also where your orders come in.</summary>
public partial class Hud : CanvasLayer
{
    public bool Paused { get; private set; }

    private readonly Fight _fight;
    private readonly CameraRig _camera;
    private readonly Dictionary<string, RaiderView> _raiders;
    private readonly Dictionary<string, BossView> _enemies;
    private readonly Canvas _canvas;
    private readonly List<Floater> _floaters = new();
    private readonly Dictionary<string, (string Text, float Until)> _bubbles = new();
    private readonly Random _rng = new(1);
    private readonly Font _font = new SystemFont { FontNames = ["Palatino Linotype", "Georgia"], FontWeight = 700 };
    private string _selected = "";
    private (string Text, float Until) _banner = ("", 0);
    private (Vector3 At, float Since) _marker = (Vector3.Zero, -9);
    private float _clock;

    private sealed class Floater { public Vector3 At; public string Text = ""; public Color Color; public float Age; public int Size; public float Drift; }

    /// <summary>One full-screen control that draws everything, so the look stays in one place.</summary>
    private sealed partial class Canvas : Control { public Action? Paint; public override void _Draw() => Paint?.Invoke(); }

    public Hud(Fight fight, CameraRig camera, Dictionary<string, RaiderView> raiders, Dictionary<string, BossView> enemies)
    {
        (_fight, _camera, _raiders, _enemies) = (fight, camera, raiders, enemies);
        _canvas = new Canvas { MouseFilter = Control.MouseFilterEnum.Ignore };
        _canvas.Paint = Draw;
    }

    public override void _Ready()
    {
        AddChild(_canvas);
        _canvas.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        Select(_fight.Raiders[0].Id);
    }

    public override void _Process(double delta)
    {
        _clock += (float)delta;
        for (int i = 0; i < _floaters.Count; i++)
            if ((_floaters[i].Age += (float)delta) > 1.3f) _floaters.RemoveAt(i--);
        _canvas.QueueRedraw();
    }

    // ---- orders ---------------------------------------------------------------------------------

    private void Select(string id)
    {
        _selected = id;
        foreach (RaiderView v in _raiders.Values) v.Selected = v.Unit.Id == id;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            int n = (int)(k.Keycode - Key.Key1);
            if (n >= 0 && n < _fight.Raiders.Count) Select(_fight.Raiders[n].Id);
            else if (k.Keycode == Key.Q) Give(OrderKind.Interrupt);
            else if (k.Keycode == Key.W) Give(OrderKind.Defensive);
            else if (k.Keycode == Key.E) FocusUnder(GetViewport().GetMousePosition());
            else if (k.Keycode == Key.Space) Paused = !Paused;
            else if (k.Keycode == Key.R && _fight.Over) GetTree().ReloadCurrentScene();
        }
        else if (e is InputEventMouseButton { Pressed: true } m)
        {
            if (m.ButtonIndex == MouseButton.Left) LeftClick(m.Position);
            else if (m.ButtonIndex == MouseButton.Right && EnemyAt(m.Position) is Enemy target) Focus(target);
            else if (m.ButtonIndex == MouseButton.Right) MoveTo(m.Position);
        }
    }

    private void Give(OrderKind kind) => _fight.Issue(new Order(_selected, kind));
    private void Focus(Enemy e) => _fight.Issue(new Order(_selected, OrderKind.Focus, TargetId: e.Id));

    private void FocusUnder(Vector2 mouse)
    {
        Enemy? target = EnemyAt(mouse) ?? _fight.Enemies.FirstOrDefault(e => e.Alive && !e.IsBoss) ?? _fight.Boss;
        Focus(target);
    }

    private void MoveTo(Vector2 mouse)
    {
        Vector3 from = _camera.Camera.ProjectRayOrigin(mouse), dir = _camera.Camera.ProjectRayNormal(mouse);
        if (dir.Y >= -0.01f) return;
        Vector3 at = from - dir * (from.Y / dir.Y);
        _fight.Issue(new Order(_selected, OrderKind.Move, new(at.X, at.Z)));
        _marker = (at, _clock);
    }

    private void LeftClick(Vector2 p)
    {
        for (int i = 0; i < _fight.Raiders.Count; i++)
            if (Frame(i).HasPoint(p)) { Select(_fight.Raiders[i].Id); return; }
        for (int i = 0; i < 3; i++)
        {
            if (!Button(i).HasPoint(p)) continue;
            if (i == 0) Give(OrderKind.Interrupt); else if (i == 1) Give(OrderKind.Defensive); else FocusUnder(new Vector2(-999, -999));
            return;
        }
        RaiderView? near = _raiders.Values.Where(v => v.Unit.Alive).MinBy(v => Screen(v.Chest).DistanceTo(p));
        if (near is not null && Screen(near.Chest).DistanceTo(p) < 60f) Select(near.Unit.Id);
    }

    private Enemy? EnemyAt(Vector2 p) => _enemies.Values.Where(b => b.Unit.Alive)
        .OrderBy(b => b.Unit.IsBoss).FirstOrDefault(b => Screen(b.Chest).DistanceTo(p) < (b.Unit.IsBoss ? 130f : 55f))?.Unit;

    // ---- events ---------------------------------------------------------------------------------

    public void On(FightEvent e)
    {
        switch (e.Kind)
        {
            case EventKind.Damage when _enemies.TryGetValue(e.TargetId ?? "", out BossView? b):
                Float(b.Chest, $"{e.Amount:0}", e.Amount > 180 ? new Color("#ffd84a") : new Color("#fff6e0"), e.Amount > 180 ? 34 : 22);
                break;
            case EventKind.Damage when _raiders.TryGetValue(e.TargetId ?? "", out RaiderView? r) && e.Amount >= 1:
                Float(r.Chest + new Vector3(0, 0.9f, 0), $"-{e.Amount:0}", new Color("#ff5a48"), e.Amount > 180 ? 32 : 22);
                break;
            case EventKind.Heal when _raiders.TryGetValue(e.TargetId ?? "", out RaiderView? h) && e.Amount >= 1:
                Float(h.Chest + new Vector3(0, 0.9f, 0), $"+{e.Amount:0}", new Color("#7dff7a"), 22);
                break;
            case EventKind.Callout: _bubbles[e.SourceId] = (e.Text ?? "", _clock + 1.8f); break;
            case EventKind.Phase: _banner = (e.Text ?? "", _clock + 3.2f); break;
            case EventKind.Interrupted: _banner = ("Interrupted!", _clock + 1.4f); break;
        }
    }

    private void Float(Vector3 at, string text, Color c, int size) =>
        _floaters.Add(new Floater { At = at, Text = text, Color = c, Size = size, Drift = (float)_rng.NextDouble() * 90f - 45f });

    // ---- drawing --------------------------------------------------------------------------------

    private Vector2 View => GetViewport().GetVisibleRect().Size;
    private Vector2 Screen(Vector3 p) => _camera.Camera.IsPositionBehind(p) ? new Vector2(-999, -999) : _camera.Camera.UnprojectPosition(p);
    private Rect2 Frame(int i) => new(24, View.Y - 92 - (_fight.Raiders.Count - i) * 74, 290, 66);
    private Rect2 Button(int i) => new(View.X * 0.5f - 246 + i * 168, View.Y - 92, 156, 62);

    private void Text(Vector2 at, string text, int size, Color c, HorizontalAlignment align = HorizontalAlignment.Left, float width = -1)
    {
        _canvas.DrawStringOutline(_font, at, text, align, width, size, 6, new Color(0.03f, 0.02f, 0.04f, c.A * 0.9f));
        _canvas.DrawString(_font, at, text, align, width, size, c);
    }

    private void Panel(Rect2 r, Color edge, float alpha = 0.82f)
    {
        _canvas.DrawRect(r.Grow(3), new Color(0.02f, 0.015f, 0.03f, alpha));
        _canvas.DrawRect(r, new Color(0.11f, 0.09f, 0.13f, alpha));
        _canvas.DrawRect(new Rect2(r.Position, new Vector2(r.Size.X, r.Size.Y * 0.45f)), new Color(1, 1, 1, 0.035f));
        _canvas.DrawRect(r.Grow(1), edge, false, 2f);
    }

    private void Bar(Rect2 r, float f, Color c)
    {
        f = Mathf.Clamp(f, 0, 1);
        _canvas.DrawRect(r.Grow(2), new Color(0.02f, 0.015f, 0.03f, 0.95f));
        _canvas.DrawRect(r, c.Darkened(0.78f));
        var fill = new Rect2(r.Position, new Vector2(r.Size.X * f, r.Size.Y));
        _canvas.DrawRect(fill, c.Darkened(0.18f));
        _canvas.DrawRect(new Rect2(fill.Position, new Vector2(fill.Size.X, fill.Size.Y * 0.45f)), c.Lightened(0.14f));
        if (f is > 0 and < 1) _canvas.DrawRect(new Rect2(r.Position + new Vector2(fill.Size.X - 2, 0), new Vector2(2, r.Size.Y)), c.Lightened(0.6f));
    }

    private void Draw()
    {
        var gold = new Color("#c9a05a");
        DrawMarker(gold);
        foreach (Floater f in _floaters)
        {
            float t = f.Age / 1.3f, pop = 1f + MathF.Max(0, 0.18f - f.Age) * 4f;
            Vector2 p = Screen(f.At) + new Vector2(f.Drift * t, -80f * MathF.Sqrt(t));
            Text(p - new Vector2(100, 0), f.Text, (int)(f.Size * pop), new Color(f.Color, 1f - t * t), HorizontalAlignment.Center, 200);
        }
        foreach (RaiderView v in _raiders.Values.Where(v => v.Unit.Alive))
        {
            Vector2 p = Screen(v.GlobalPosition + new Vector3(0, 2.75f, 0));
            Bar(new Rect2(p.X - 32, p.Y, 64, 6), v.Unit.HpFraction, new Color("#58c94c"));
            if (_bubbles.TryGetValue(v.Unit.Id, out var b) && b.Until > _clock)
            {
                float w = _font.GetStringSize(b.Text, HorizontalAlignment.Left, -1, 20).X + 24;
                var box = new Rect2(p.X - w / 2, p.Y - 46, w, 32);
                Panel(box, v.ClassColor, 0.9f);
                Text(box.Position + new Vector2(0, 23), b.Text, 20, Colors.White, HorizontalAlignment.Center, w);
            }
        }
        foreach (BossView b in _enemies.Values.Where(b => b.Unit.Alive && !b.Unit.IsBoss))
        {
            Vector2 p = Screen(b.GlobalPosition + new Vector3(0, 2.6f, 0));
            Bar(new Rect2(p.X - 40, p.Y, 80, 8), b.Unit.HpFraction, new Color("#e0482c"));
        }
        DrawBoss(gold);
        for (int i = 0; i < _fight.Raiders.Count; i++) DrawFrame(i, gold);
        DrawButtons(gold);

        if (_banner.Until > _clock)
            Text(new Vector2(0, View.Y * 0.27f), _banner.Text, 44, new Color(1f, 0.75f, 0.35f, MathF.Min(1, _banner.Until - _clock)), HorizontalAlignment.Center, View.X);
        if (Paused) Text(new Vector2(0, View.Y * 0.36f), "Paused. You can still give orders.", 34, Colors.White, HorizontalAlignment.Center, View.X);
        if (_fight.Over)
        {
            Text(new Vector2(0, View.Y * 0.4f), _fight.Won ? "Morvane is slain" : "Your raid has fallen", 72, _fight.Won ? new Color("#ffd870") : new Color("#ff6a50"), HorizontalAlignment.Center, View.X);
            Text(new Vector2(0, View.Y * 0.4f + 50), "Press R to pull again", 28, Colors.White, HorizontalAlignment.Center, View.X);
        }
    }

    private void DrawMarker(Color gold)
    {
        float age = _clock - _marker.Since;
        if (age > 0.9f) return;
        var ring = new Vector2[25];
        for (int i = 0; i < ring.Length; i++)
        {
            float a = MathF.Tau * i / 24f, r = 0.9f - age * 0.6f;
            ring[i] = Screen(_marker.At + new Vector3(MathF.Sin(a) * r, 0.05f, MathF.Cos(a) * r));
        }
        _canvas.DrawPolyline(ring, new Color(gold, 1f - age), 4f, true);
    }

    private void DrawBoss(Color gold)
    {
        Enemy boss = _fight.Boss;
        float w = 720, x = View.X * 0.5f - w / 2;
        Panel(new Rect2(x - 12, 22, w + 24, 74), gold);
        Text(new Vector2(x, 49), boss.Name, 24, new Color("#ffdfa8"));
        Text(new Vector2(x, 49), $"{boss.HpFraction * 100:0.0}%", 22, Colors.White, HorizontalAlignment.Right, w);
        Bar(new Rect2(x, 60, w, 24), boss.HpFraction, new Color("#d23a24"));
        if (boss.Casting is null) return;
        float f = (_fight.Time - boss.CastStartedAt) / boss.Casting.CastTime;
        bool kick = boss.Casting.Id == "scorch";
        float pulse = 0.5f + 0.5f * MathF.Sin(_clock * 12f);
        Panel(new Rect2(x + 110, 108, w - 220, 40), kick ? new Color(1f, 0.3f + pulse * 0.6f, 0.3f) : gold);
        Bar(new Rect2(x + 118, 115, w - 236, 26), f, kick ? new Color("#c93a7c") : new Color("#e88a2c"));
        Text(new Vector2(x + 118, 135), boss.Casting.Name + (kick ? "  (interrupt it!)" : ""), 20, Colors.White, HorizontalAlignment.Center, w - 236);
    }

    private void DrawFrame(int i, Color gold)
    {
        Raider r = _fight.Raiders[i];
        Rect2 f = Frame(i);
        Color cls = RaiderView.ColorOf(r.Def.Class);
        bool on = r.Id == _selected;
        Panel(f, on ? new Color("#ffe9a8") : gold.Darkened(0.45f));
        _canvas.DrawRect(new Rect2(f.Position, new Vector2(7, f.Size.Y)), cls);
        Text(f.Position + new Vector2(18, 23), $"{i + 1}  {r.Name}", 20, r.Alive ? cls.Lightened(0.25f) : Colors.Gray);
        string state = !r.Alive ? "Dead" : r.Casting is not null ? r.Casting.Name : r.Moving ? "Moving" : "Fighting";
        Text(f.Position + new Vector2(0, 22), state, 15, new Color(1, 1, 1, 0.75f), HorizontalAlignment.Right, f.Size.X - 10);
        Bar(new Rect2(f.Position + new Vector2(18, 31), new Vector2(262, 17)), r.HpFraction, r.HpFraction > 0.35f ? new Color("#4fb846") : new Color("#e0482c"));
        Bar(new Rect2(f.Position + new Vector2(18, 54), new Vector2(262, 5)), r.Stress, new Color("#b06ae0"));
    }

    private void DrawButtons(Color gold)
    {
        if (_fight.Find(_selected) is not Raider r) return;
        (string Key, string Name, float Ready)[] orders = [("Q", "Interrupt", r.InterruptReadyAt), ("W", "Defensive", r.DefensiveReadyAt), ("E", "Focus target", 0)];
        for (int i = 0; i < 3; i++)
        {
            Rect2 b = Button(i);
            float left = orders[i].Ready - _fight.Time;
            bool ready = r.Alive && left <= 0;
            Panel(b, ready ? gold : gold.Darkened(0.6f), 0.88f);
            Text(b.Position + new Vector2(0, 26), orders[i].Key, 22, ready ? new Color("#ffe9a8") : Colors.DimGray, HorizontalAlignment.Center, b.Size.X);
            Text(b.Position + new Vector2(0, 50), left > 0 ? $"{left:0} s" : orders[i].Name, 18, ready ? Colors.White : Colors.Gray, HorizontalAlignment.Center, b.Size.X);
        }
        Text(new Vector2(0, View.Y - 12), "Right-click to move or attack    Space to pause", 15, new Color(1, 1, 1, 0.55f), HorizontalAlignment.Center, View.X);
    }
}
