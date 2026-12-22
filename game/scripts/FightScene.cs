using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>
/// Runs the simulation and turns its events into animation, spells and sound. Never decides anything about the fight.
/// Command line (after --): shot=portrait|raid|boss|fight, class=warden, at=seconds, out=file.png, auto, seed=n
/// </summary>
public partial class FightScene : Node3D
{
    private Fight _fight = null!;
    private CameraRig _camera = null!;
    private readonly Dictionary<string, RaiderView> _raiders = new();
    private readonly Dictionary<string, BossView> _enemies = new();
    private readonly Dictionary<int, (MeshInstance3D Mesh, ShaderMaterial Mat, Hazard Hazard, List<GpuParticles3D> Fire)> _zones = new();
    private readonly List<Flight> _flights = new();
    private readonly Dictionary<string, string> _args = new();
    private Hud? _hud;
    private float _accumulator;
    private int _frames;
    private bool _still;

    private sealed class Flight { public Node3D Node = null!; public Func<Vector3> To = null!; public Vector3 From; public float T, Duration, Arc; public Color Color; }

    public override void _Ready()
    {
        foreach (string a in OS.GetCmdlineUserArgs())
        {
            string[] kv = a.Split('=', 2);
            _args[kv[0]] = kv.Length > 1 ? kv[1] : "";
        }
        _fight = new Fight(_args.TryGetValue("seed", out string? s) ? int.Parse(s) : (int)(GD.Randi() % 100000), Roster.Starting);
        AddChild(new Arena());
        _camera = new CameraRig();
        AddChild(_camera);

        string shot = _args.GetValueOrDefault("shot", "");
        foreach (Raider r in _fight.Raiders)
        {
            var v = new RaiderView(r);
            _raiders[r.Id] = v;
            AddChild(v);
        }
        AddEnemy(_fight.Boss);

        if (shot is "" or "fight")
        {
            _hud = new Hud(_fight, _camera, _raiders, _enemies);
            AddChild(_hud);
            if (_args.TryGetValue("at", out string? at))
                while (_fight.Time < float.Parse(at, System.Globalization.CultureInfo.InvariantCulture) - 3f && !_fight.Over) { _fight.Step(); React(quiet: true); }
        }
        else ComposeStill(shot);
    }

    private void ComposeStill(string shot)
    {
        _still = true;
        if (shot == "portrait")
        {
            string cls = _args.GetValueOrDefault("class", "warden");
            foreach (RaiderView v in _raiders.Values)
            {
                v.Visible = v.Unit.Def.Class == cls;
                if (!v.Visible) continue;
                v.Unit.Pos = new(0, 6);
                v.Unit.Facing = System.Numerics.Vector2.Normalize(new(0.45f, 1f));
                v.Position = RaiderView.Stage(v.Unit.Pos);
                v.Rotation = new Vector3(0, 0.42f, 0);
            }
            foreach (BossView b in _enemies.Values) b.Visible = false;
            _camera.Compose(new Vector3(0.3f, 1.5f, 11.2f), new Vector3(0, 1.12f, 6), 32f);
            AddChild(new OmniLight3D { Position = new Vector3(2.4f, 2.8f, 8.6f), LightColor = new Color("#ffd2a0"), LightEnergy = 2.2f, OmniRange = 7f });
        }
        else if (shot == "raid")
        {
            int i = 0;
            foreach (RaiderView v in _raiders.Values)
            {
                v.Unit.Pos = new((i - 2) * 1.75f, 6 - MathF.Abs(i - 2) * 0.5f);
                v.Unit.Facing = new(0, 1);
                v.Position = RaiderView.Stage(v.Unit.Pos);
                v.Rotation = Vector3.Zero;
                i++;
            }
            foreach (BossView b in _enemies.Values) b.Visible = false;
            _camera.Compose(new Vector3(0, 1.9f, 14.5f), new Vector3(0, 1.1f, 6), 34f);
        }
        else
        {
            foreach (RaiderView v in _raiders.Values) v.Visible = shot != "boss";
            _camera.Compose(new Vector3(3.5f, 2.6f, 13.5f), new Vector3(0, 3.5f, -2), 40f);
        }
    }

    private void AddEnemy(Enemy e)
    {
        var v = new BossView(e);
        _enemies[e.Id] = v;
        AddChild(v);
        if (!e.IsBoss) Spawn(SpellFx.Burst(new Color(1f, 0.4f, 0.1f), 2f, 60, 0.7f, 0.9f), RaiderView.Stage(e.Pos));
    }

    public override void _Process(double delta)
    {
        _frames++;
        if (!_still && _hud is { Paused: false })
        {
            _accumulator += MathF.Min((float)delta, 0.1f);
            while (_accumulator >= Fight.Dt)
            {
                _accumulator -= Fight.Dt;
                if (_args.ContainsKey("auto")) Lead();
                _fight.Step();
                React(quiet: false);
            }
        }
        double shown = _hud?.Paused == true ? 0 : delta;
        foreach (RaiderView v in _raiders.Values) v.Tick(shown, _fight.Over || _still);
        foreach (BossView b in _enemies.Values) { b.Sync(_fight.Time + _accumulator); b.Tick(shown); }
        StepZones();
        StepFlights((float)shown);

        Vector3 centre = Vector3.Zero;
        RaiderView[] alive = _raiders.Values.Where(v => v.Unit.Alive).ToArray();
        foreach (RaiderView v in alive) centre += v.Position / alive.Length;
        _camera.Follow(centre, delta);
        SaveStill();
    }

    private void SaveStill()
    {
        if (!_args.TryGetValue("out", out string? file)) return;
        bool due = _still ? _frames == 90 : _frames == (int)(float.Parse(_args.GetValueOrDefault("wait", "3"), System.Globalization.CultureInfo.InvariantCulture) * 60);
        if (!due) return;
        GetViewport().GetTexture().GetImage().SavePng(file);
        GetTree().Quit();
    }

    /// <summary>A stand-in raid leader for recordings: kicks the scorch, sends the ranged at adds.</summary>
    private void Lead()
    {
        Enemy boss = _fight.Boss;
        if (boss.Casting?.Id == "scorch" && MathF.Abs(_fight.Time - boss.CastStartedAt - 0.5f) < 0.026f)
        {
            Raider? kicker = _fight.Raiders.FirstOrDefault(r => r.Alive && r.InterruptReadyAt <= _fight.Time && r.Role != Role.Healer);
            if (kicker is not null) _fight.Issue(new Order(kicker.Id, OrderKind.Interrupt));
        }
        Enemy? add = _fight.Enemies.FirstOrDefault(e => !e.IsBoss && e.Alive);
        if (add is null) return;
        foreach (Raider r in _fight.Raiders.Where(r => r.Alive && r.Role is Role.Ranged or Role.Melee && _fight.Find(r.FocusId) is not Enemy { Alive: true, IsBoss: false }))
            if ((int)(_fight.Time * 20) % 20 == 0) _fight.Issue(new Order(r.Id, OrderKind.Focus, TargetId: add.Id));
    }

    // ---- events to spectacle ------------------------------------------------------------------

    private void React(bool quiet)
    {
        foreach (FightEvent e in _fight.Events.ToArray())
        {
            _raiders.TryGetValue(e.SourceId, out RaiderView? raider);
            _raiders.TryGetValue(e.TargetId ?? "", out RaiderView? victim);
            _enemies.TryGetValue(e.SourceId, out BossView? enemy);
            _enemies.TryGetValue(e.TargetId ?? "", out BossView? struck);

            // state that must exist even when fast-forwarding
            if (e.Kind == EventKind.AddSpawn) AddEnemy((Enemy)_fight.Find(e.SourceId)!);
            if (e.Kind == EventKind.HazardSpawn && _fight.Hazards.FirstOrDefault(h => h.Id == e.HazardId) is Hazard zone) AddZone(zone);
            if (e.Kind == EventKind.Death) raider?.Fall();
            if (quiet) continue;

            switch (e.Kind)
            {
                case EventKind.Swing:
                    enemy?.Swing();
                    raider?.Swing();
                    if (raider is not null && struck is not null) Later(0.18f, () => Impact(struck, raider));
                    break;
                case EventKind.Launch when raider is not null:
                    raider.Release();
                    LaunchBolt(raider, e, struck, victim);
                    break;
                case EventKind.Damage:
                    struck?.Hit(e.Amount);
                    if (victim is not null && e.SourceId.StartsWith("add", StringComparison.Ordinal) | e.Text == "Strike")
                        Spawn(SpellFx.Burst(new Color(1f, 0.5f, 0.2f), 0.5f, 14), victim.Chest);
                    break;
                case EventKind.Heal when victim is not null:
                    Spawn(SpellFx.Motes(new Color(1f, 0.85f, 0.4f), 0.7f), Vector3.Zero, victim);
                    break;
                case EventKind.Defensive when raider is not null:
                    Shield(raider);
                    break;
                case EventKind.Interrupted:
                    Spawn(SpellFx.Burst(new Color(0.5f, 0.75f, 1f), 2.4f, 80), _enemies["boss"].Chest);
                    _camera.Shake(0.5f);
                    break;
                case EventKind.HazardImpact when _zones.TryGetValue(e.HazardId, out var z):
                    HazardBlast(z.Hazard);
                    break;
                case EventKind.CastDone when enemy is not null && e.Text == "scorch":
                    foreach (RaiderView v in _raiders.Values.Where(v => v.Unit.Alive))
                        Spawn(SpellFx.Burst(new Color(1f, 0.2f, 0.35f), 1.5f, 40), v.Chest);
                    _camera.Shake(1f);
                    break;
                case EventKind.Victory:
                    foreach (RaiderView v in _raiders.Values.Where(v => v.Unit.Alive)) v.Cheer();
                    _camera.Shake(1.2f);
                    break;
            }
            _hud?.On(e);
        }
    }

    private void Impact(BossView struck, RaiderView by) =>
        Spawn(SpellFx.Burst(RaiderView.SpellColor(by.Unit.Def.Class), 0.7f, 22), struck.GlobalPosition.Lerp(by.GlobalPosition, struck.Unit.IsBoss ? 0.45f : 0.3f) + new Vector3(0, 1.3f, 0));

    private void LaunchBolt(RaiderView from, FightEvent e, BossView? struck, RaiderView? friend)
    {
        Color color = RaiderView.SpellColor(from.Unit.Def.Class);
        bool big = e.Text is "pyroblast" or "aimed_shot" or "Pyroblast" or "Aimed Shot";
        Node3D bolt = SpellFx.Bolt(color, big ? 0.62f : from.Unit.Def.Class == "ranger" ? 0.26f : 0.4f);
        AddChild(bolt);
        bolt.GlobalPosition = from.WeaponTip;
        _flights.Add(new Flight
        {
            Node = bolt, From = from.WeaponTip, Duration = MathF.Max(0.12f, e.Duration), Color = color, Arc = from.Unit.Def.Class == "ranger" ? 0.3f : 0.9f,
            To = () => struck is not null ? struck.Chest : friend is not null ? friend.Chest : from.Chest,
        });
    }

    private void StepFlights(float delta)
    {
        for (int i = 0; i < _flights.Count; i++)
        {
            Flight f = _flights[i];
            f.T += delta / f.Duration;
            float t = MathF.Min(1f, f.T);
            f.Node.GlobalPosition = f.From.Lerp(f.To(), t) + new Vector3(0, MathF.Sin(t * MathF.PI) * f.Arc, 0);
            if (t < 1f) continue;
            Spawn(SpellFx.Burst(f.Color, 1.1f, 34), f.To());
            f.Node.QueueFree();
            _flights.RemoveAt(i--);
        }
    }

    private void Shield(RaiderView who)
    {
        ShaderMaterial m = Forge.Shaded("ward");
        m.SetShaderParameter("color", RaiderView.SpellColor(who.Unit.Def.Class));
        MeshInstance3D dome = Forge.Part(new SphereMesh { Radius = 1.25f, Height = 2.5f }, m, new Vector3(0, 1.05f, 0));
        dome.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        who.AddChild(dome);
        Later(MathF.Max(0.5f, who.Unit.DefensiveUntil - _fight.Time), () => { if (IsInstanceValid(dome)) dome.QueueFree(); });
    }

    private void AddZone(Hazard h)
    {
        ShaderMaterial m = Forge.Shaded("telegraph");
        m.SetShaderParameter("half_angle", h.Shape == HazardShape.Cone ? h.HalfAngle : 4f);
        MeshInstance3D mesh = Forge.Part(new PlaneMesh { Size = Vector2.One * h.Radius * 2f }, m, RaiderView.Stage(h.Center) + new Vector3(0, 0.05f + h.Id % 7 * 0.004f, 0));
        mesh.Rotation = new Vector3(0, MathF.Atan2(h.Direction.X, h.Direction.Y), 0);
        mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        AddChild(mesh);
        _zones[h.Id] = (mesh, m, h, new List<GpuParticles3D>());
    }

    private void StepZones()
    {
        foreach ((int id, var z) in _zones.ToArray())
        {
            Hazard h = z.Hazard;
            float now = _fight.Time + _accumulator;
            z.Mat.SetShaderParameter("fill", Mathf.Clamp((now - h.SpawnedAt) / (h.ImpactAt - h.SpawnedAt), 0, 1));
            z.Mat.SetShaderParameter("burning", now >= h.ImpactAt && h.BurnPerSecond > 0 ? 1f : 0f);
            z.Mat.SetShaderParameter("fade", Mathf.Clamp((h.ExpiresAt + 0.25f - now) * 2f, 0, 1));
            if (now >= h.ImpactAt && h.BurnPerSecond > 0 && z.Fire.Count == 0)
            {
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 2.4f, r = h.Radius * 0.85f * MathF.Sqrt((i + 0.5f) / 9f);
                    GpuParticles3D fire = SpellFx.Fire(0.42f, 1.5f, 9, z.Mesh.Position + new Vector3(MathF.Sin(a) * r, 0.15f, MathF.Cos(a) * r), 0.45f);
                    AddChild(fire);
                    z.Fire.Add(fire);
                }
            }
            if (now > h.ExpiresAt) foreach (GpuParticles3D f in z.Fire) f.Emitting = false;
            if (now < h.ExpiresAt + 1f) continue;
            foreach (GpuParticles3D f in z.Fire) f.QueueFree();
            z.Mesh.QueueFree();
            _zones.Remove(id);
        }
    }

    private void HazardBlast(Hazard h)
    {
        var orange = new Color(1f, 0.38f, 0.08f);
        if (h.Shape == HazardShape.Circle)
        {
            Spawn(SpellFx.Burst(orange, 2.6f, 70, 0.7f, 0.9f), RaiderView.Stage(h.Center) + new Vector3(0, 0.3f, 0));
            _camera.Shake(0.55f);
            return;
        }
        _camera.Shake(1.1f);
        float facing = MathF.Atan2(h.Direction.X, h.Direction.Y);
        ShaderMaterial rock = Forge.Paint(new Color("#5a464e"), 0.6f, 2.5f, 0.9f, crack: 1f);
        for (int ring = 1; ring <= 4; ring++)
        {
            int r = ring;
            Later((ring - 1) * 0.06f, () =>
            {
                int n = 1 + r * 2;
                for (int i = 0; i < n; i++)
                {
                    float a = facing + ((i + 0.5f) / n - 0.5f) * 2f * h.HalfAngle, d = h.Radius * r / 4.3f;
                    Vector3 at = RaiderView.Stage(h.Center) + new Vector3(MathF.Sin(a) * d, 0, MathF.Cos(a) * d);
                    if (i % 2 == 0) Spawn(SpellFx.Burst(orange, 1.7f, 26, 0.75f, 0.8f), at);
                    // slabs of floor thrown up by the blow, which sink back
                    MeshInstance3D spike = Forge.Part(Forge.Rock(40 + i, 0.6f, 12), rock, at + new Vector3(0, -1.3f, 0), new Vector3(24, Mathf.RadToDeg(a), i * 17), new Vector3(0.45f, 1.05f, 0.4f));
                    AddChild(spike);
                    Tween t = CreateTween();
                    t.TweenProperty(spike, "position:y", 0.25f, 0.09f);
                    t.TweenInterval(0.7f);
                    t.TweenProperty(spike, "position:y", -1.6f, 0.6f);
                    t.TweenCallback(Callable.From(spike.QueueFree));
                }
            });
        }
    }

    private void Spawn(Node3D node, Vector3 at, Node? parent = null)
    {
        node.Position = at;
        (parent ?? this).AddChild(node);
    }

    private void Later(float seconds, Action act) => GetTree().CreateTimer(seconds, false).Timeout += act;
}
