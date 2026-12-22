using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>
/// Plays with a real mouse and keyboard, as far as the game can tell: feeds input events in at the front door and
/// checks that the right raiders obey. Run with "size=10 handtest"; exits with 1 if anything failed.
/// </summary>
public partial class HandTest(Fight fight, Hud hud, Dictionary<string, RaiderView> views) : Node
{
    private readonly List<(string Name, Action Do, Func<bool> Holds, float Patience)> _steps = new();
    private readonly HashSet<OrderKind> _obeyed = new();
    private int _at = -1, _failed;
    private float _wait;

    public override void _Ready()
    {
        Raider second = fight.Raiders[1];
        Raider ranged = fight.Raiders.First(r => r.Role == Role.Ranged);
        System.Numerics.Vector2 goal = default;
        Check("clicking a raid frame selects that raider", () => Click(hud.FrameAt(1), MouseButton.Left), () => Only(second.Id));
        Check("clicking a raider in the arena selects them", () => Click(hud.At(views[ranged.Id].Chest), MouseButton.Left), () => hud.Selection.Count == 1 && !hud.Selection.Contains(second.Id));
        Check("F5 selects every ranged raider", () => Press(Key.F5), () => hud.Selection.SetEquals(fight.Raiders.Where(r => r.Role == Role.Ranged).Select(r => r.Id)));
        Check("number 1 selects the first raider", () => Press(Key.Key1), () => Only(fight.Raiders[0].Id));
        Check("dragging a box selects several", () => Drag(new Vector2(420, 130), new Vector2(1700, 880)), () => hud.Selection.Count > 2);
        Check("space pauses", () => Press(Key.Space), () => hud.Paused);
        Check("space resumes", () => Press(Key.Space), () => !hud.Paused);
        Check("right-click on the floor sends a raider there", () =>
        {
            Press(Key.F5);
            goal = ranged.Pos + System.Numerics.Vector2.Normalize(-ranged.Pos) * 1f + new System.Numerics.Vector2(3f, 0);
            Click(hud.At(new Vector3(goal.X, 0, goal.Y)), MouseButton.Right);
        }, () => fight.Raiders.Any(r => r.Role == Role.Ranged && System.Numerics.Vector2.Distance(r.Pos, goal) < 1f), 7f);
        Check("W makes them defend", () => Press(Key.W), () => _obeyed.Contains(OrderKind.Defensive), 4f);
        Check("the Burst button works", () => { Press(Key.F1); Click(hud.ButtonAt(OrderKind.Burst), MouseButton.Left); }, () => _obeyed.Contains(OrderKind.Burst), 4f);
        Check("A spreads the raid", () => Press(Key.A), () => _obeyed.Contains(OrderKind.Spread), 4f);
        Check("S stacks the raid", () => { Motion(new Vector2(960, 700)); Press(Key.S); }, () => _obeyed.Contains(OrderKind.Stack), 4f);
        Check("R makes a tank taunt", () => { Press(Key.F2); Press(Key.R); }, () => _obeyed.Contains(OrderKind.Taunt), 5f);
        Check("Q stops an interruptible cast", () => { }, () =>
        {
            if (!fight.Enemies.Any(e => e.Casting is { Interruptible: true } && fight.Time - e.CastStartedAt > 0.3f) || _asked > fight.Time) return _obeyed.Contains(OrderKind.Interrupt);
            _asked = fight.Time + 1.5f;
            Press(Key.F1);
            Press(Key.Q);
            return false;
        }, 40f);
    }

    private float _asked;

    private void Check(string name, Action act, Func<bool> holds, float patience = 0.5f) => _steps.Add((name, act, holds, patience));
    private bool Only(string id) => hud.Selection.Count == 1 && hud.Selection.Contains(id);

    private static void Send(InputEvent e) => Input.ParseInputEvent(e);
    private static void Press(Key k) { Send(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true }); Send(new InputEventKey { Keycode = k, PhysicalKeycode = k }); }
    private static void Motion(Vector2 at) => Send(new InputEventMouseMotion { Position = at, GlobalPosition = at });
    private static void Button(Vector2 at, MouseButton b, bool down) => Send(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = b, Pressed = down });
    private static void Click(Vector2 at, MouseButton b) { Motion(at); Button(at, b, true); Button(at, b, false); }
    private static void Drag(Vector2 a, Vector2 b) { Motion(a); Button(a, MouseButton.Left, true); Motion(b); Button(b, MouseButton.Left, false); }

    public override void _Process(double delta)
    {
        foreach (FightEvent e in fight.Events)
            if (e.Kind == EventKind.OrderFollowed && Enum.TryParse(e.Text, out OrderKind k)) _obeyed.Add(k);
        if (fight.Time < 3f) return;
        if (_at >= 0)
        {
            var s = _steps[_at];
            _wait += (float)delta;
            bool ok = _wait > 0.1f && s.Holds();
            if (!ok && _wait < s.Patience && !fight.Over) return;
            GD.Print($"HANDTEST {(ok ? "ok  " : "FAIL")} {s.Name}");
            if (!ok) _failed++;
        }
        (_at, _wait) = (_at + 1, 0);
        if (_at < _steps.Count) { _steps[_at].Do(); return; }
        GD.Print($"HANDTEST {_steps.Count - _failed} of {_steps.Count} passed");
        GetTree().Quit(_failed == 0 ? 0 : 1);
    }
}
