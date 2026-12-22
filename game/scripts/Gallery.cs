using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>Posed shots of raiders and bosses, for judging the art.</summary>
public partial class Gallery(EncounterDef boss, string shot) : Node3D
{
    private readonly List<RaiderView> _raiders = new();
    private EnemyView? _enemy;
    private Fight _fight = null!;
    private int _frames;

    public override void _Ready()
    {
        AddChild(new Arena(ArenaTheme.Of(boss.ThemeId), 19f));
        string[] classes = shot is "portrait" or "face" ? [Main.Args.GetValueOrDefault("class", "warden")] : Classes.All.Select(c => c.Id).ToArray();
        _fight = new Fight(1, boss, classes.Select((c, i) => new RaiderDef("r" + i, Main.Args.GetValueOrDefault("name", "Person " + i), c, Classes.Get(c).Role, 1000, new(0.5f, 0.5f, 0.5f, 0.5f))));
        var camera = new Camera3D { Fov = 34f };
        AddChild(camera);
        if (shot == "boss")
        {
            _enemy = EnemyView.For(_fight.Boss);
            AddChild(_enemy);
            camera.Position = new Vector3(3.2f, 2.4f, 13.5f);
            camera.LookAt(new Vector3(0, 3.7f, -2));
            camera.Fov = 42;
            return;
        }
        for (int i = 0; i < _fight.Raiders.Count; i++)
        {
            Raider r = _fight.Raiders[i];
            int row = i / 6, col = i % 6;
            r.Pos = classes.Length == 1 ? new(0, 6) : new((col - 2.5f) * 1.75f + (row == 1 ? 0.6f : 0), 7.2f - row * 2.6f);
            r.Facing = classes.Length == 1 ? System.Numerics.Vector2.Normalize(new(0.35f, 1f)) : new(0, 1);
            var v = new RaiderView(r, (int)Main.Number("grade", 2));
            _raiders.Add(v);
            AddChild(v);
            v.Rotation = new Vector3(0, MathF.Atan2(r.Facing.X, r.Facing.Y), 0);
        }
        bool one = classes.Length == 1;
        camera.Position = one ? new Vector3(0.3f, 1.6f, 11.2f) : new Vector3(0, 3.4f, 16.2f);
        camera.LookAt(one ? new Vector3(0, 1.15f, 6) : new Vector3(0, 1.3f, 6));
        if (shot == "face") { camera.Position = new Vector3(0.75f, 1.95f, 8.1f); camera.Fov = 22f; camera.LookAt(new Vector3(0, 1.83f, 6)); }
        if (one) AddChild(new OmniLight3D { Position = new Vector3(2.4f, 2.8f, 8.6f), LightColor = new Color("#ffd2a0"), LightEnergy = 1.6f, OmniRange = 7f });
    }

    public override void _Process(double delta)
    {
        // moves=1: one attack or spell every second, for studying the animation
        if (Main.Args.ContainsKey("moves") && _frames % 30 == 10) foreach (RaiderView v in _raiders) if (v.Unit.Role is Role.Tank or Role.Melee) v.Swing(); else v.Release();
        foreach (RaiderView v in _raiders) v.Tick(delta, false);
        _enemy?.Tick(delta, 0);
        if (++_frames != 60 || !Main.Args.TryGetValue("out", out string? file)) return;
        GetViewport().GetTexture().GetImage().SavePng(file);
        GetTree().Quit();
    }
}
