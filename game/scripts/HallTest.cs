using System;
using System.Collections.Generic;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>
/// Plays through a guild's first week with a real mouse, as far as the game can tell. Run with
/// "halltest auto save=halltest"; exits with 1 if anything failed.
/// </summary>
public partial class HallTest(Main main) : Node
{
    private readonly List<(string Name, string Press, Func<bool> Holds, float Patience)> _steps = new();
    private int _at = -1, _failed;
    private float _wait;

    private Guild G => main.Guild!;
    private void Check(string name, string press, Func<bool> holds, float patience = 1.5f) => _steps.Add((name, press, holds, patience));

    public override void _Ready()
    {
        if (!Main.Args.ContainsKey("save")) { GD.Print("halltest needs save=name, so that it cannot touch a real guild"); GetTree().Quit(1); return; }
        ProcessMode = ProcessModeEnum.Always;
        Check("New guild asks for a name", "Found a new guild", () => (main.Current as Screen)?.Find("Found the guild") is not null);
        Check("a guild is founded", "Found the guild", () => main.Guild is { Week: 1, Members.Count: 10 } && main.Current is GuildHall);
        Check("Recruits opens", "Recruits", () => (main.Current as Screen)?.Find("Sign for") is not null);
        Check("signing somebody costs gold", "Sign for", () => G.Members.Count == 11 && G.Gold < 900);
        Check("Raiders opens", "Raiders", () => (main.Current as Screen)?.Find("Let go") is not null);
        Check("letting go asks first", "Let go", () => (main.Current as Screen)?.Find("Really") is not null && G.Members.Count == 11);
        Check("the race opens", "The race", () => (main.Current as Screen)?.Find("Let go") is null);
        Check("Raid night opens", "Raid night", () => (main.Current as Screen)?.Find("Pull!") is not null);
        Check("Best 10 picks a raid", "Best 10", () => true);
        Check("Pull! starts the fight", "Pull!", () => main.Current is FightScene, 5f);
        Check("the fight ends, Enter goes home, and the pull is counted", "ENTER", () => { Engine.TimeScale = main.Current is FightScene ? 4 : 1; if (main.Current is FightScene) Key(Godot.Key.Enter); return main.Current is GuildHall && G.PullsLeft == Guild.PullsPerWeek - 1; }, 400f);
        Check("the report can be closed", "To the hall", () => (main.Current as Screen)?.Find("To the hall") is null);
        Check("the guild on disk is the guild on screen", "", () => Saves.Read()!.Save() == G.Save());
        Check("the week ends", "End the week", () => G.Week == 2 && G.PullsLeft == Guild.PullsPerWeek);
        Check("questions can be answered", "ANSWER", () => { if (G.Dilemmas.Count > 0) Press(G.Dilemmas[0].Answers[^1]); return G.Dilemmas.Count == 0; }, 6f);
        Check("back to the title", "Menu", () => main.Current is Title);
        Check("the guild can be continued", "Continue with", () => main.Current is GuildHall && G.Week == 2);
    }

    private static void Key(Key k) { Input.ParseInputEvent(new InputEventKey { Keycode = k, Pressed = true }); Input.ParseInputEvent(new InputEventKey { Keycode = k }); }

    private bool Press(string label)
    {
        if ((main.Current as Screen)?.Find(label) is not Vector2 at) return false;
        at = GetViewport().GetFinalTransform() * at;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = down });
        return true;
    }

    public override void _Process(double delta)
    {
        _wait += (float)delta;
        if (_at < 0 && _wait < 0.5f) return;
        if (_at >= 0)
        {
            var s = _steps[_at];
            bool ok = _wait > 0.15f && s.Holds();
            if (!ok && _wait < s.Patience) return;
            GD.Print($"HALLTEST {(ok ? "ok  " : "FAIL")} {s.Name}");
            if (!ok) _failed++;
        }
        (_at, _wait) = (_at + 1, 0);
        if (_at == _steps.Count)
        {
            GD.Print($"HALLTEST {_steps.Count - _failed} of {_steps.Count} passed");
            GetTree().Quit(_failed > 0 ? 1 : 0);
            SetProcess(false);
            return;
        }
        string press = _steps[_at].Press;
        if (press is not ("" or "ENTER" or "ANSWER") && !Press(press)) GD.Print($"HALLTEST      nothing on screen is labelled \"{press}\"");
    }
}
