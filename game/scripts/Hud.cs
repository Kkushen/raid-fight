using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>
/// Raid frames, boss frame, order bar, speech bubbles, combat text and the damage meter. Also where your orders come in:
/// click, drag a box or press a group key to select, then give an order. Works the same for 5 and for 40 raiders.
/// </summary>
public partial class Hud : CanvasLayer
{
    public bool Paused { get; private set; }
    public Action Again { get; init; } = () => { };
    public Action<string> Sound { get; init; } = _ => { };
    public Action Leave { get; init; } = () => { };
    public string Hint { get; init; } = ""; // which keys do what once it is over

    /// <summary>How black the screen is, while the arena gets ready.</summary>
    public float Curtain { get; set; } = 1f;

    private readonly Fight _fight;
    private readonly CameraRig _camera;
    private readonly Dictionary<string, RaiderView> _raiders;
    private readonly Dictionary<string, EnemyView> _enemies;
    private readonly Painter _p = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly HashSet<string> _selected = new();
    private readonly List<Floater> _floaters = new();
    private readonly Dictionary<string, (string Text, float Until)> _bubbles = new();
    private readonly List<(string Who, Color Color, string Text, float At)> _log = new();
    private readonly List<Raider> _ranking = new();
    private readonly Random _rng = new(1);
    private readonly bool _big;
    private (string Text, float Until) _banner = ("", 0);
    private (Vector3 At, float Since) _marker = (Vector3.Zero, -9);
    private Vector2? _dragFrom;
    private float _clock;
    private int _side;

    private sealed class Floater { public Vector3 At; public string Text = ""; public Color Color; public float Age; public int Size; public float Drift; }

    private readonly record struct OrderButton(Key Key, string Label, OrderKind Kind, string Hint);
    private static readonly OrderButton[] Orders =
    [
        new(Key.Q, "Interrupt", OrderKind.Interrupt, "Stop the cast"), new(Key.W, "Defensive", OrderKind.Defensive, "Brace"), new(Key.E, "Focus", OrderKind.Focus, "Attack adds, or the enemy under the mouse"),
        new(Key.R, "Taunt", OrderKind.Taunt, "Tanks: take the boss"), new(Key.A, "Spread", OrderKind.Spread, "Get apart"), new(Key.S, "Stack", OrderKind.Stack, "Gather at the mouse"), new(Key.D, "Burst", OrderKind.Burst, "Everything now"),
    ];
    private static readonly (Key Key, string Label, Func<Raider, bool> Who)[] Squads =
    [
        (Key.F1, "All", _ => true), (Key.F2, "Tanks", r => r.Role == Role.Tank), (Key.F3, "Healers", r => r.Role == Role.Healer), (Key.F4, "Melee", r => r.Role == Role.Melee), (Key.F5, "Ranged", r => r.Role == Role.Ranged),
    ];

    public Hud(Fight fight, CameraRig camera, Dictionary<string, RaiderView> raiders, Dictionary<string, EnemyView> enemies)
    {
        (_fight, _camera, _raiders, _enemies) = (fight, camera, raiders, enemies);
        _big = fight.Raiders.Count > 10;
        _ranking.AddRange(fight.Raiders);
        _p.Paint = Draw;
    }

    public override void _Ready()
    {
        AddChild(_p);
        _p.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        Select(_fight.Raiders.Take(1), false);
    }

    public override void _Process(double delta)
    {
        _clock += (float)delta;
        for (int i = 0; i < _floaters.Count; i++)
            if ((_floaters[i].Age += (float)delta) > 1.3f) _floaters.RemoveAt(i--);
        _ranking.Sort((a, b) => b.DamageDone.CompareTo(a.DamageDone));
        _p.QueueRedraw();
    }

    // ---- selecting and ordering ---------------------------------------------------------------------

    /// <summary>For the input test: what is selected, and where things are on screen.</summary>
    public IReadOnlySet<string> Selection => _selected;
    public Vector2 At(Vector3 p) => Screen(p);
    public Vector2 ButtonAt(OrderKind kind) => OrderRect(Array.FindIndex(Orders, o => o.Kind == kind)).GetCenter();
    public Vector2 FrameAt(int i) => Frame(i).GetCenter();

    private void Select(IEnumerable<Raider> who, bool add)
    {
        if (_clock > 0) Sound("select");
        if (!add) _selected.Clear();
        foreach (Raider r in who) _selected.Add(r.Id);
        foreach (RaiderView v in _raiders.Values) v.Selected = _selected.Contains(v.Unit.Id);
    }

    private IEnumerable<Raider> Chosen => _fight.Raiders.Where(r => r.Alive && _selected.Contains(r.Id));

    public override void _UnhandledInput(InputEvent e)
    {
        Vector2 mouse = GetViewport().GetMousePosition();
        if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            int n = (int)(k.Keycode - Key.Key1);
            if (n is >= 0 and < 9 && n < _fight.Raiders.Count) Select([_fight.Raiders[n]], k.ShiftPressed);
            else if (k.Keycode == Key.Space) Paused = !Paused;
            else if (k.Keycode == Key.Enter && _fight.Over) Again();
            else if (k.Keycode == Key.Escape) Leave();
            else
            {
                foreach (var s in Squads) if (s.Key == k.Keycode) Select(_fight.Raiders.Where(s.Who), k.ShiftPressed);
                foreach (OrderButton o in Orders) if (o.Key == k.Keycode) Give(o.Kind, mouse);
            }
        }
        else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } m)
        {
            if (m.Pressed) { if (!Press(m.Position, m.ShiftPressed)) _dragFrom = m.Position; }
            else if (_dragFrom is Vector2 from) { _dragFrom = null; Pick(new Rect2(from, m.Position - from).Abs(), m.ShiftPressed); }
        }
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } right)
        {
            if (EnemyAt(right.Position) is Enemy target) Focus(target);
            else if (GroundAt(right.Position) is Vector3 at) MoveTo(at);
        }
    }

    /// <summary>Buttons and raid frames. True when the click landed on one.</summary>
    private bool Press(Vector2 at, bool add)
    {
        for (int i = 0; i < _fight.Raiders.Count; i++) if (Frame(i).HasPoint(at)) { Select([_fight.Raiders[i]], add); return true; }
        for (int i = 0; i < Orders.Length; i++) if (OrderRect(i).HasPoint(at)) { Give(Orders[i].Kind, null); return true; }
        for (int i = 0; i < Squads.Length; i++) if (SquadRect(i).HasPoint(at)) { Select(_fight.Raiders.Where(Squads[i].Who), add); return true; }
        return false;
    }

    private void Pick(Rect2 box, bool add)
    {
        if (box.Size.Length() > 12)
        {
            Raider[] inside = _raiders.Values.Where(v => v.Unit.Alive && box.HasPoint(Screen(v.Chest))).Select(v => v.Unit).ToArray();
            if (inside.Length > 0) Select(inside, add);
            return;
        }
        RaiderView? near = _raiders.Values.Where(v => v.Unit.Alive).MinBy(v => Screen(v.Chest).DistanceTo(box.Position));
        if (near is not null && Screen(near.Chest).DistanceTo(box.Position) < 55f) Select([near.Unit], add);
    }

    private void Give(OrderKind kind, Vector2? mouse)
    {
        Sound("order");
        switch (kind)
        {
            case OrderKind.Interrupt:
                // one kick is enough: the first selected raider who has theirs ready
                Raider? kicker = Chosen.FirstOrDefault(r => r.Role != Role.Healer && r.InterruptReadyAt <= _fight.Time) ?? Chosen.FirstOrDefault();
                if (kicker is not null) _fight.Issue(new Order(kicker.Id, kind));
                break;
            case OrderKind.Focus:
                Enemy? target = (mouse is Vector2 m ? EnemyAt(m) : null) ?? _fight.Enemies.FirstOrDefault(e => e.Alive && !e.IsBoss) ?? _fight.Enemies.FirstOrDefault(e => e.Alive);
                if (target is not null) Focus(target);
                break;
            case OrderKind.Stack:
                Vector3 at = mouse is Vector2 g && GroundAt(g) is Vector3 p ? p : new Vector3(0, 0, 8);
                _marker = (at, _clock);
                Everyone(kind, at);
                break;
            case OrderKind.Taunt:
                Raider? tank = Chosen.FirstOrDefault(r => r.Role == Role.Tank);
                if (tank is not null) _fight.Issue(new Order(tank.Id, kind));
                break;
            default: Everyone(kind, Vector3.Zero); break;
        }
    }

    private void Everyone(OrderKind kind, Vector3 at)
    {
        var point = new System.Numerics.Vector2(at.X, at.Z);
        if (_selected.Count == _fight.Raiders.Count) { _fight.Issue(new Order(Groups.Everyone, kind, point)); return; }
        foreach (Raider r in Chosen.ToArray()) _fight.Issue(new Order(r.Id, kind, point));
    }

    private void Focus(Enemy e) { foreach (Raider r in Chosen.ToArray()) _fight.Issue(new Order(r.Id, OrderKind.Focus, TargetId: e.Id)); }

    /// <summary>One raider goes exactly there; several keep a loose formation around the point.</summary>
    private void MoveTo(Vector3 at)
    {
        _marker = (at, _clock);
        Sound("order");
        int i = 0;
        foreach (Raider r in Chosen.ToArray())
        {
            float ring = i == 0 ? 0 : 1.5f * MathF.Sqrt(i), a = i * 2.4f;
            _fight.Issue(new Order(r.Id, OrderKind.Move, new(at.X + MathF.Sin(a) * ring, at.Z + MathF.Cos(a) * ring)));
            i++;
        }
    }

    private Vector3? GroundAt(Vector2 mouse)
    {
        Vector3 from = _camera.Camera.ProjectRayOrigin(mouse), dir = _camera.Camera.ProjectRayNormal(mouse);
        return dir.Y >= -0.01f ? null : from - dir * (from.Y / dir.Y);
    }

    private Enemy? EnemyAt(Vector2 p) => _enemies.Values.Where(b => b.Unit.Alive).OrderBy(b => b.Unit.IsBoss)
        .FirstOrDefault(b => Screen(b.Chest).DistanceTo(p) < (b.Unit.IsBoss ? 120f : 48f))?.Unit;

    // ---- events ---------------------------------------------------------------------------------

    public void On(FightEvent e)
    {
        bool mine = _selected.Contains(e.SourceId);
        switch (e.Kind)
        {
            case EventKind.Damage when _enemies.TryGetValue(e.TargetId ?? "", out EnemyView? b) && (!_big || mine || e.Amount > 260):
                Float(b.Chest, $"{e.Amount:0}", e.Amount > 180 ? new Color("#ffd84a") : new Color("#fff6e0"), e.Amount > 180 ? 32 : 21);
                break;
            case EventKind.Damage when _raiders.TryGetValue(e.TargetId ?? "", out RaiderView? r) && e.Amount >= (_big ? 150 : 25):
                Float(r.Chest + new Vector3(0, 0.9f, 0), $"-{e.Amount:0}", new Color("#ff5a48"), e.Amount > 180 ? 30 : 21);
                break;
            case EventKind.Heal when _raiders.TryGetValue(e.TargetId ?? "", out RaiderView? h) && e.Amount >= (_big ? 150 : 25):
                Float(h.Chest + new Vector3(0, 0.9f, 0), $"+{e.Amount:0}", new Color("#7dff7a"), 21);
                break;
            case EventKind.Callout when _raiders.TryGetValue(e.SourceId, out RaiderView? who):
                _bubbles[e.SourceId] = (e.Text ?? "", _clock + 2.2f);
                Log(who.Unit.Name, who.ClassColor, e.Text ?? "");
                break;
            case EventKind.Death when _raiders.TryGetValue(e.SourceId, out RaiderView? dead): Log(dead.Unit.Name, dead.ClassColor, "has died."); break;
            case EventKind.Phase: _banner = (e.Text ?? "", _clock + 3.2f); break;
            case EventKind.Interrupted: _banner = ("Interrupted!", _clock + 1.2f); break;
        }
    }

    private void Log(string who, Color c, string text)
    {
        _log.Add((who, c, text, _clock));
        if (_log.Count > 7) _log.RemoveAt(0);
    }

    private void Float(Vector3 at, string text, Color c, int size)
    {
        if (_floaters.Count > 60) _floaters.RemoveAt(0);
        _floaters.Add(new Floater { At = at, Text = text, Color = c, Size = size, Drift = (_side = (_side + 3) % 7) * 46f - 138f + (float)_rng.NextDouble() * 20f });
    }

    // ---- layout ---------------------------------------------------------------------------------

    private Vector2 View => GetViewport().GetVisibleRect().Size;
    private Vector2 Screen(Vector3 p) => _camera.Camera.IsPositionBehind(p) ? new Vector2(-999, -999) : _camera.Camera.UnprojectPosition(p);

    private Rect2 Frame(int i)
    {
        int n = _fight.Raiders.Count;
        if (!_big)
        {
            float h = n > 5 ? 52 : 64;
            return new Rect2(22, View.Y - 78 - (n - i) * (h + 8), 280, h);
        }
        // one column per party of five; forty raiders become a block of 8 by 5
        int columns = (n + 4) / 5, wrap = columns > 4 ? 4 : columns;
        int party = i / 5, col = party % wrap, row = i % 5 + party / wrap * 5;
        int rows = (columns + wrap - 1) / wrap * 5;
        const float w = 98, high = 38;
        return new Rect2(18 + col * (w + 6), View.Y - 70 - (rows - row) * (high + 5) - (rows > 5 && row < 5 ? 8 : 0), w, high);
    }

    private Rect2 OrderRect(int i) => new(View.X * 0.5f - Orders.Length * 59f + i * 118f, View.Y - 84, 110, 58);
    private Rect2 SquadRect(int i) => new(18 + i * 72, View.Y - 44, 66, 28);

    // ---- drawing --------------------------------------------------------------------------------

    private void Draw()
    {
        DrawMarker();
        foreach (Floater f in _floaters)
        {
            float t = f.Age / 1.3f, pop = 1f + MathF.Max(0, 0.18f - f.Age) * 4f;
            _p.Text(Screen(f.At) + new Vector2(f.Drift * MathF.Sqrt(t) - 100, -85f * MathF.Sqrt(t)), f.Text, (int)(f.Size * pop), new Color(f.Color, 1f - t * t), HorizontalAlignment.Center, 200);
        }
        foreach (RaiderView v in _raiders.Values) if (v.Unit.Alive) DrawOverhead(v);
        foreach (EnemyView b in _enemies.Values)
        {
            if (!b.Unit.Alive || b.Unit.IsBoss) continue;
            Vector2 p = Screen(b.GlobalPosition + new Vector3(0, b.Height + 0.3f, 0));
            _p.Bar(new Rect2(p.X - 36, p.Y, 72, 7), b.Unit.HpFraction, new Color("#e0482c"));
        }
        DrawBosses();
        for (int i = 0; i < _fight.Raiders.Count; i++) if (_big) DrawCell(i); else DrawFrame(i);
        DrawOrders();
        DrawMeter();
        DrawLog();
        if (_dragFrom is Vector2 from && from.DistanceTo(GetViewport().GetMousePosition()) > 12)
        {
            Rect2 box = new Rect2(from, GetViewport().GetMousePosition() - from).Abs();
            _p.DrawRect(box, new Color(0.5f, 0.8f, 1f, 0.12f));
            _p.DrawRect(box, new Color(0.6f, 0.85f, 1f, 0.9f), false, 1.5f);
        }
        if (Curtain > 0) _p.DrawRect(new Rect2(Vector2.Zero, View), new Color(0, 0, 0, Curtain));
        if (Curtain > 0.02f || _fight.Time < 3f)
        {
            float a = Mathf.Clamp(3f - _fight.Time, 0, 1);
            _p.Text(new Vector2(0, View.Y * 0.43f), _fight.Encounter.Name, 60, new Color(Painter.Pale, a), HorizontalAlignment.Center, View.X);
            _p.Text(new Vector2(0, View.Y * 0.43f + 42), (_fight.Encounter.Difficulty == Difficulty.Normal ? "" : _fight.Encounter.Difficulty + ": ") + _fight.Encounter.Title, 26, new Color(1, 1, 1, a * 0.85f), HorizontalAlignment.Center, View.X);
        }
        if (_banner.Until > _clock) _p.Text(new Vector2(0, View.Y * 0.25f), _banner.Text, 40, new Color(1f, 0.78f, 0.4f, MathF.Min(1, _banner.Until - _clock)), HorizontalAlignment.Center, View.X);
        if (Paused) _p.Text(new Vector2(0, View.Y * 0.33f), "Paused. You can still give orders.", 32, Colors.White, HorizontalAlignment.Center, View.X);
        if (!_fight.Over) return;
        _p.Text(new Vector2(0, View.Y * 0.22f), _fight.Won ? $"{_fight.Encounter.Name} is slain" : "Your raid has fallen", 68, _fight.Won ? new Color("#ffd870") : new Color("#ff6a50"), HorizontalAlignment.Center, View.X);
        _p.Text(new Vector2(0, View.Y * 0.22f + 48), Hint, 26, Colors.White, HorizontalAlignment.Center, View.X);
    }

    private void DrawOverhead(RaiderView v)
    {
        Vector2 p = Screen(v.GlobalPosition + new Vector3(0, 2.55f, 0));
        bool on = _selected.Contains(v.Unit.Id);
        if (!_big || on || v.Unit.HpFraction < 0.6f) _p.Bar(new Rect2(p.X - 28, p.Y, 56, 5), v.Unit.HpFraction, v.Unit.HpFraction > 0.35f ? new Color("#58c94c") : new Color("#e0482c"));
        if (!_bubbles.TryGetValue(v.Unit.Id, out var b) || b.Until < _clock) return;
        int size = _big ? 15 : 18;
        float w = _p.Width(b.Text, size) + 20, h = size + 11;
        var box = new Rect2(p.X - w / 2, p.Y - h - 8, w, h);
        _p.Panel(box, v.ClassColor, 0.88f);
        _p.Text(box.Position + new Vector2(0, h - 8), b.Text, size, Colors.White, HorizontalAlignment.Center, w);
    }

    private void DrawMarker()
    {
        float age = _clock - _marker.Since;
        if (age > 0.9f) return;
        var ring = new Vector2[25];
        for (int i = 0; i < ring.Length; i++)
        {
            float a = MathF.Tau * i / 24f, r = 0.9f - age * 0.6f;
            ring[i] = Screen(_marker.At + new Vector3(MathF.Sin(a) * r, 0.05f, MathF.Cos(a) * r));
        }
        _p.DrawPolyline(ring, new Color(Painter.Gold, 1f - age), 4f, true);
    }

    private void DrawBosses()
    {
        const float w = 680;
        float x = View.X * 0.5f - w / 2, y = 20;
        foreach (Enemy b in _fight.Enemies)
        {
            if (!b.IsBoss) continue;
            _p.Panel(new Rect2(x - 12, y, w + 24, 68), Painter.Gold);
            _p.Text(new Vector2(x, y + 26), b.Name, 23, Painter.Pale);
            _p.Text(new Vector2(x, y + 26), $"{b.HpFraction * 100:0.0}%", 20, Colors.White, HorizontalAlignment.Right, w);
            _p.Bar(new Rect2(x, y + 36, w, 22), b.HpFraction, new Color("#d23a24"));
            y += 78;
            if (b.Casting is not SpellDef spell) continue;
            float f = (_fight.Time - b.CastStartedAt) / MathF.Max(0.1f, b.CastEndsAt - b.CastStartedAt);
            float pulse = 0.5f + 0.5f * MathF.Sin(_clock * 12f);
            _p.Panel(new Rect2(x + 110, y + 2, w - 220, 34), spell.Interruptible ? new Color(1f, 0.3f + pulse * 0.6f, 0.3f) : Painter.Gold);
            _p.Bar(new Rect2(x + 116, y + 8, w - 232, 22), f, spell.Interruptible ? new Color("#c93a7c") : new Color("#e88a2c"));
            _p.Text(new Vector2(x + 116, y + 25), spell.Name + (spell.Interruptible ? "   interrupt it!" : ""), 18, Colors.White, HorizontalAlignment.Center, w - 232);
            y += 46;
        }
    }

    private void DrawAuras(Raider r, Vector2 at, float size)
    {
        int shown = 0;
        foreach (Aura a in r.Auras)
        {
            if (!a.Def.Harmful || shown == 4) continue;
            var box = new Rect2(at - new Vector2((shown + 1) * (size + 3), 0), new Vector2(size, size));
            _p.DrawRect(box.Grow(1), Painter.Ink);
            _p.DrawRect(box, SpellFx.Tint(a.Def.School).Darkened(0.25f));
            if (a.Stacks > 1) _p.Text(box.Position + new Vector2(0, size - 2), $"{a.Stacks}", (int)(size * 0.85f), Colors.White, HorizontalAlignment.Center, size);
            shown++;
        }
    }

    private void DrawFrame(int i)
    {
        Raider r = _fight.Raiders[i];
        Rect2 f = Frame(i);
        Color cls = RaiderView.ColorOf(r.Def.Class);
        _p.Panel(f, _selected.Contains(r.Id) ? Painter.Pale : Painter.Gold.Darkened(0.5f));
        _p.DrawRect(new Rect2(f.Position, new Vector2(6, f.Size.Y)), cls);
        _p.Text(f.Position + new Vector2(16, 21), $"{(i < 9 ? $"{i + 1}  " : "")}{r.Name}", 18, r.Alive ? cls.Lightened(0.25f) : Colors.Gray);
        string state = !r.Alive ? "Dead" : r.Casting is not null ? r.Casting.Name : r.Moving ? "Moving" : "Fighting";
        _p.Text(f.Position + new Vector2(0, 20), state, 14, new Color(1, 1, 1, 0.72f), HorizontalAlignment.Right, f.Size.X - 8);
        bool tight = f.Size.Y < 60;
        float y = f.Size.Y - (tight ? 24 : 33), thick = tight ? 11 : 16;
        _p.Bar(new Rect2(f.Position + new Vector2(16, y), new Vector2(f.Size.X - 26, thick)), r.HpFraction, r.HpFraction > 0.35f ? new Color("#4fb846") : new Color("#e0482c"));
        if (r.Shield > 0) _p.DrawRect(new Rect2(f.Position + new Vector2(16, y), new Vector2((f.Size.X - 26) * MathF.Min(1, r.Shield / r.MaxHp), 5)), new Color(0.75f, 0.9f, 1f, 0.85f));
        _p.Bar(new Rect2(f.Position + new Vector2(16, y + thick + 4), new Vector2(f.Size.X - 26, 4)), r.Stress, new Color("#b06ae0"));
        DrawAuras(r, f.Position + new Vector2(f.Size.X - 12, y), thick - 1);
    }

    private void DrawCell(int i)
    {
        Raider r = _fight.Raiders[i];
        Rect2 f = Frame(i);
        Color cls = RaiderView.ColorOf(r.Def.Class);
        bool on = _selected.Contains(r.Id);
        _p.DrawRect(f.Grow(2), on ? Painter.Pale : Painter.Ink);
        _p.DrawRect(f, new Color(0.10f, 0.085f, 0.125f, 0.95f));
        if (r.Alive)
        {
            Color bar = r.HpFraction > 0.35f ? cls.Darkened(0.3f) : new Color("#d23a24");
            _p.DrawRect(new Rect2(f.Position, new Vector2(f.Size.X * r.HpFraction, f.Size.Y - 4)), bar);
            _p.DrawRect(new Rect2(f.Position, new Vector2(f.Size.X * r.HpFraction, (f.Size.Y - 4) * 0.4f)), new Color(1, 1, 1, 0.10f));
            if (r.Shield > 0) _p.DrawRect(new Rect2(f.Position, new Vector2(f.Size.X * MathF.Min(1, r.Shield / r.MaxHp), 4)), new Color(0.75f, 0.9f, 1f, 0.9f));
            _p.DrawRect(new Rect2(f.Position + new Vector2(0, f.Size.Y - 4), new Vector2(f.Size.X * r.Stress, 4)), new Color("#c07bff"));
        }
        _p.Text(f.Position + new Vector2(5, 17), r.Name, 14, r.Alive ? Colors.White : Colors.DimGray, HorizontalAlignment.Left, f.Size.X - 6);
        if (!r.Alive) _p.Text(f.Position + new Vector2(5, 32), "Dead", 12, Colors.DimGray);
        DrawAuras(r, f.Position + new Vector2(f.Size.X - 2, 20), 11);
    }

    private void DrawOrders()
    {
        Raider[] chosen = Chosen.ToArray();
        for (int i = 0; i < Squads.Length; i++)
        {
            Rect2 b = SquadRect(i);
            _p.Panel(b, Painter.Gold.Darkened(0.4f));
            _p.Text(b.Position + new Vector2(0, 19), $"F{i + 1} {Squads[i].Label}", 13, Painter.Pale, HorizontalAlignment.Center, b.Size.X);
        }
        for (int i = 0; i < Orders.Length; i++)
        {
            Rect2 b = OrderRect(i);
            OrderButton o = Orders[i];
            float left = chosen.Length == 0 ? 1f : o.Kind switch
            {
                OrderKind.Interrupt => chosen.Where(r => r.Role != Role.Healer).Select(r => r.InterruptReadyAt - _fight.Time).DefaultIfEmpty(999).Min(),
                OrderKind.Defensive => chosen.Min(r => r.DefensiveReadyAt) - _fight.Time,
                OrderKind.Taunt => chosen.Where(r => r.Role == Role.Tank).Select(r => r.TauntReadyAt - _fight.Time).DefaultIfEmpty(999).Min(),
                _ => 0f,
            };
            bool ready = left <= 0;
            _p.Panel(b, ready ? Painter.Gold : Painter.Gold.Darkened(0.6f), 0.88f);
            _p.Text(b.Position + new Vector2(0, 25), o.Key.ToString(), 21, ready ? Painter.Pale : Colors.DimGray, HorizontalAlignment.Center, b.Size.X);
            _p.Text(b.Position + new Vector2(0, 47), left is > 0 and < 900 ? $"{MathF.Ceiling(left):0} s" : o.Label, 16, ready ? Colors.White : Colors.Gray, HorizontalAlignment.Center, b.Size.X);
        }
        string who = chosen.Length switch { 0 => "Nobody selected", 1 => chosen[0].Name, _ when chosen.Length == _fight.Raiders.Count(r => r.Alive) => "Whole raid", _ => $"{chosen.Length} raiders" };
        _p.Text(new Vector2(0, View.Y - 94), who, 17, Painter.Pale, HorizontalAlignment.Center, View.X);
        _p.Text(new Vector2(0, View.Y - 8), "Right-click: move or attack     Drag: select several     Space: pause", 13, new Color(1, 1, 1, 0.5f), HorizontalAlignment.Center, View.X);
    }

    private void DrawMeter()
    {
        const float w = 232;
        float x = View.X - w - 18, y = 22;
        int rows = Math.Min(8, _ranking.Count);
        _p.Panel(new Rect2(x - 8, y - 4, w + 16, 30 + rows * 23), Painter.Gold.Darkened(0.5f), 0.7f);
        _p.Text(new Vector2(x, y + 14), "Damage per second", 15, Painter.Pale);
        float best = MathF.Max(1f, _ranking[0].DamageDone), time = MathF.Max(1f, _fight.Time);
        for (int i = 0; i < rows; i++)
        {
            Raider r = _ranking[i];
            Color c = RaiderView.ColorOf(r.Def.Class);
            var row = new Rect2(x, y + 24 + i * 23, w, 19);
            _p.DrawRect(row, new Color(0, 0, 0, 0.35f));
            _p.DrawRect(new Rect2(row.Position, new Vector2(w * r.DamageDone / best, 19)), c.Darkened(0.4f));
            _p.Text(row.Position + new Vector2(6, 15), r.Name, 14, r.Alive ? Colors.White : Colors.Gray);
            _p.Text(row.Position + new Vector2(0, 15), $"{r.DamageDone / time:0}", 14, Colors.White, HorizontalAlignment.Right, w - 6);
        }
    }

    private void DrawLog()
    {
        float x = View.X - 400, y = View.Y - 30;
        for (int i = _log.Count - 1; i >= 0; i--)
        {
            var (who, c, text, at) = _log[i];
            float a = Mathf.Clamp(9f - (_clock - at), 0f, 1f);
            if (a <= 0) break;
            _p.Text(new Vector2(x, y), who, 15, new Color(c.Lightened(0.2f), a));
            _p.Text(new Vector2(x + _p.Width(who, 15) + 8, y), text, 15, new Color(1, 1, 1, a * 0.95f));
            y -= 22;
        }
    }
}
