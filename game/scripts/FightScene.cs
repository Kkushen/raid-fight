using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>Runs the simulation and turns its events into animation and spells. Never decides anything about the fight.</summary>
public partial class FightScene(Main main, EncounterDef boss, IReadOnlyList<RaiderDef> raid, int seed) : Node3D
{
    private Fight _fight = null!;
    private CameraRig _camera = null!;
    private Hud _hud = null!;
    private readonly Dictionary<string, RaiderView> _raiders = new();
    private readonly Dictionary<string, EnemyView> _enemies = new();
    private readonly Dictionary<int, ZoneView> _zones = new();
    private readonly Bench _bench = new();
    private readonly bool _auto = Main.Args.ContainsKey("auto");
    private float _accumulator;
    private int _frames;
    private bool _celebrated;
    private Audio _audio = null!;
    private Node3D? _warmup;

    public override void _Ready()
    {
        _fight = new Fight(seed, boss, raid);
        AddChild(new Arena(ArenaTheme.Of(boss.ThemeId), _fight.ArenaRadius));
        _camera = new CameraRig { Distance = 17f + 4f * MathF.Sqrt(raid.Count / 5f) };
        AddChild(_camera);
        foreach (Raider r in _fight.Raiders)
        {
            var v = new RaiderView(r);
            _raiders[r.Id] = v;
            AddChild(v);
        }
        foreach (Enemy e in _fight.Enemies) AddEnemy(e, quiet: true);
        AddChild(_audio = new Audio(ArenaTheme.Of(boss.ThemeId).Id));
        _hud = new Hud(_fight, _camera, _raiders, _enemies) { Sound = _audio.Signal, Again = () => main.StartFight(boss, raid, seed + 1), Leave = main.OpenSetup };
        AddChild(_hud);
        if (Main.Args.ContainsKey("handtest")) AddChild(new HandTest(_fight, _hud, _raiders));
        float at = Main.Number("at", 0);
        while (_fight.Time < at && !_fight.Over)
        {
            if (_auto) Lead();
            _fight.Step();
            foreach (FightEvent e in _fight.Events) KeepUp(e, quiet: true);
        }
    }

    private void AddEnemy(Enemy e, bool quiet)
    {
        EnemyView v = EnemyView.For(e);
        _enemies[e.Id] = v;
        AddChild(v);
        if (!quiet) SpellFx.Impact(this, ArenaTheme.Of(boss.ThemeId).Flame, v.Position, 2f);
    }

    public override void _Process(double delta)
    {
        _frames++;
        if (!Warm((float)delta)) return;
        _bench.Enter();
        if (!_hud.Paused)
        {
            _accumulator += MathF.Min((float)delta, 0.1f);
            while (_accumulator >= Fight.Dt)
            {
                _accumulator -= Fight.Dt;
                if (_auto) Lead();
                _bench.Step(_fight.Step);
                _bench.Mark("step");
                foreach (FightEvent e in _fight.Events)
                {
                    if (e.Kind is not (EventKind.Damage or EventKind.SpellHit)) _bench.Note($"{e.Kind}:{e.Text}");
                    KeepUp(e, quiet: false);
                    Show(e);
                    _hud.On(e);
                    _bench.Mark($"{e.Kind}:{e.Text}");
                }
            }
        }
        double shown = _hud.Paused ? 0 : delta;
        float now = _fight.Time + _accumulator;
        Vector3 centre = Vector3.Zero;
        int alive = 0;
        foreach (RaiderView v in _raiders.Values)
        {
            v.Tick(shown, _fight.Over);
            _bench.Mark($"raider {v.Unit.Name} {v.Unit.Alive} {v.Unit.Casting?.Id} {v.Unit.Moving}");
            if (v.Unit.Alive) { centre += v.Position; alive++; }
        }
        _bench.Mark("raiders");
        foreach (EnemyView b in _enemies.Values) b.Tick(shown, now);
        foreach ((int id, ZoneView z) in _zones) if (z.Follow(now)) { z.QueueFree(); _zones.Remove(id); }
        _camera.Follow(alive > 0 ? centre / alive : Vector3.Zero, RaiderView.Stage(_fight.Boss.Pos), delta);
        _bench.Leave();
        _bench.Frame(delta, this);

        if (Main.Args.TryGetValue("out", out string? file) && _frames == (int)(Main.Number("wait", 3) * 60))
        {
            GetViewport().GetTexture().GetImage().SavePng(file);
            GetTree().Quit();
        }
    }

    /// <summary>A stand-in raid leader for recordings and benchmarks.</summary>
    private void Lead()
    {
        int tick = (int)MathF.Round(_fight.Time * 20f);
        if (tick % 10 != 0) return;
        foreach (Enemy e in _fight.Enemies)
        {
            if (!e.Alive || e.Casting is not { Interruptible: true } || _fight.Time - e.CastStartedAt < 0.4f) continue;
            Raider? kicker = _fight.Raiders.FirstOrDefault(r => r.Alive && r.Role != Role.Healer && r.InterruptReadyAt <= _fight.Time);
            if (kicker is not null) _fight.Issue(new Order(kicker.Id, OrderKind.Interrupt, TargetId: e.Id));
        }
        Enemy? add = _fight.Enemies.FirstOrDefault(e => !e.IsBoss && e.Alive);
        if (add is not null && tick % 80 == 0) _fight.Issue(new Order(Groups.Ranged, OrderKind.Focus, TargetId: add.Id));
        if (tick == 200) _fight.Issue(new Order(Groups.Everyone, OrderKind.Burst));
    }

    /// <summary>
    /// Behind a black curtain, draws one of every effect so the graphics driver has them ready. Without this the first
    /// slam or the first meteor of a fight costs a visible stutter.
    /// </summary>
    private bool Warm(float delta)
    {
        const int warmFrames = 12;
        if (_frames == 1)
        {
            AddChild(_warmup = new Node3D());
            foreach (School s in Enum.GetValues<School>())
            {
                var at = new Vector3((int)s * 2 - 7, 1, 4);
                foreach (float size in new[] { 0.5f, 1f, 2f }) SpellFx.Impact(_warmup, s, at, size);
                SpellFx.Nova(_warmup, s, at, 3f);
                SpellFx.Slash(_warmup, s, at, 0, 1, false);
                SpellFx.Slash(_warmup, s, at, 0, 1, true);
                SpellFx.Beam(_warmup, s, at, at + Vector3.Up);
                SpellFx.Motes(_warmup, s);
                for (int size = 0; size < 3; size++) SpellFx.Shoot(_warmup, s, size, at, () => at + Vector3.Up, 0.1f);
                _warmup.AddChild(SpellFx.Fire(0.4f, 1f, 4, at, 0.4f, s));
                _warmup.AddChild(Forge.Part(Forge.Rock(40, 0.6f, 12), Forge.Paint(new Color("#5a464e"), 0.6f, 2.5f, 0.9f, crack: 1f, crackColor: SpellFx.Tint(s)), at));
            }
            foreach (string shader in new[] { "telegraph", "ward" }) _warmup.AddChild(Forge.Part(new PlaneMesh(), Forge.Shaded(shader), new Vector3(0, 1, 5)));
        }
        if (_frames < warmFrames) { _hud.Curtain = 1f; return false; }
        if (_frames == warmFrames) { _warmup?.QueueFree(); SpellFx.Reset(); _audio.At("roar", ChestOf(_fight.Boss.Id), 2f); }
        _hud.Curtain = MathF.Max(0f, _hud.Curtain - delta * 1.1f);
        return true;
    }

    // ---- events to spectacle ------------------------------------------------------------------

    /// <summary>State that must exist even when a recording skips ahead.</summary>
    private void KeepUp(FightEvent e, bool quiet)
    {
        switch (e.Kind)
        {
            case EventKind.AddSpawn when _fight.Find(e.SourceId) is Enemy add: AddEnemy(add, quiet); break;
            case EventKind.HazardSpawn:
                foreach (Hazard h in _fight.Hazards)
                    if (h.Id == e.HazardId) { var z = new ZoneView(h, _fight.ArenaRadius); _zones[h.Id] = z; AddChild(z); }
                break;
            case EventKind.Death: if (_raiders.TryGetValue(e.SourceId, out RaiderView? r)) r.Fall(); break;
        }
    }

    private Vector3 ChestOf(string? id) =>
        id is null ? Vector3.Zero : _raiders.TryGetValue(id, out RaiderView? r) ? r.Chest : _enemies.TryGetValue(id, out EnemyView? b) ? b.Chest : Vector3.Zero;

    private void Show(FightEvent e)
    {
        _raiders.TryGetValue(e.SourceId, out RaiderView? raider);
        _raiders.TryGetValue(e.TargetId ?? "", out RaiderView? victim);
        _enemies.TryGetValue(e.SourceId, out EnemyView? enemy);
        _enemies.TryGetValue(e.TargetId ?? "", out EnemyView? struck);
        switch (e.Kind)
        {
            case EventKind.Swing:
                enemy?.Swing();
                raider?.Swing();
                if (enemy is not null) _audio.At("thud", enemy.Chest, enemy.Unit.IsBoss ? 3f : -4f, 0.12f, 3);
                break;
            case EventKind.CastStart when enemy is not null && enemy.Unit.Casting is { Interruptible: true }: _audio.Signal("alarm"); break;
            case EventKind.Death when raider is not null: _audio.Signal("toll"); break;
            case EventKind.Phase: _audio.Signal("horn"); _audio.At("roar", ChestOf(_fight.Boss.Id), 2f, 3f); break;
            case EventKind.Wipe: _audio.Close(false); break;
            case EventKind.Launch:
                raider?.Release();
                string? to = e.TargetId;
                Vector3 from = raider?.WeaponTip ?? enemy?.Chest ?? Vector3.Zero;
                int size = enemy is not null ? 2 : BoltSize(raider!, e.Text);
                SpellFx.Shoot(this, e.School, size, from, () => ChestOf(to), e.Duration);
                _audio.At("launch-" + e.School, from, enemy is not null ? 0f : -7f, 0.09f);
                break;
            case EventKind.SpellHit: Land(e, raider, enemy, victim, struck); break;
            case EventKind.Damage when struck is not null: struck.Hit(e.Amount); break;
            case EventKind.Damage when victim is not null && e.Amount > 25f: victim.Hurt(); break;
            case EventKind.Defensive when raider is not null:
                raider.Ward(MathF.Max(1f, raider.Unit.DefensiveUntil - _fight.Time));
                _audio.At("ward", raider.Position, -4f, 0.3f);
                break;
            case EventKind.Interrupted:
                SpellFx.Impact(this, School.Storm, ChestOf(e.TargetId is not null && struck is not null ? e.TargetId : "boss"), 2f);
                _audio.Signal("interrupted");
                _camera.Shake(0.4f);
                break;
            case EventKind.HazardImpact: if (_zones.TryGetValue(e.HazardId, out ZoneView? zone)) { zone.Blast(); _audio.At(zone.Hazard.Shape is HazardShape.Cone or HazardShape.Line ? "slam" : "impact-" + zone.Hazard.School, zone.Position, 4f, 0.08f); _camera.Shake(zone.Hazard.Shape == HazardShape.Cone ? 1f : 0.45f); } break;
            case EventKind.Taunt when raider is not null: SpellFx.Nova(this, School.Physical, raider.Position, 3f, 0.4f); break;
            case EventKind.CastDone when enemy is not null && enemy.Unit.IsBoss && raider is null:
                SpellFx.Nova(this, e.School, enemy.Position, 12f, 0.8f);
                break;
            case EventKind.OrderFollowed when e.Text == nameof(OrderKind.Burst) && raider is not null: SpellFx.Motes(raider, School.Fire); break;
            case EventKind.Victory when !_celebrated:
                _celebrated = true;
                foreach (RaiderView v in _raiders.Values) if (v.Unit.Alive) v.Cheer();
                _audio.Close(true);
                _camera.Shake(1.2f);
                break;
        }
    }

    private static int BoltSize(RaiderView from, string? spell)
    {
        SpellDef? def = from.Spell(spell);
        return def is null ? 1 : def.CastTime >= 2.2f || def.Cooldown >= 10f ? 2 : def.CastTime < 1f ? 0 : 1;
    }

    /// <summary>A spell reaching its target. Bolts bring their own impact; everything else is drawn by what kind of spell it is.</summary>
    private void Land(FightEvent e, RaiderView? raider, EnemyView? enemy, RaiderView? victim, EnemyView? struck)
    {
        if (enemy is not null)
        {
            if (victim is not null) SpellFx.Impact(this, e.School, victim.Chest, 1f);
            return;
        }
        if (raider is null) return;
        SpellDef? spell = raider.Spell(e.Text);
        Vector3 heard = victim?.Chest ?? struck?.Chest ?? raider.Chest;
        if (spell is { Melee: true } && e.School == School.Physical) _audio.At("steel", heard, -7f, 0.07f, 3);
        else _audio.At("impact-" + e.School, heard, victim is not null ? -11f : -7f, 0.09f);
        if (spell is { Projectile: true }) return;
        if (victim is not null)
        {
            if (spell is { Aim: Aim.Chain } && victim != raider) SpellFx.Beam(this, e.School, raider.WeaponTip, victim.Chest, 0.45f, 0.5f);
            SpellFx.Motes(victim, e.School);
            raider.Gesture();
            return;
        }
        if (struck is null) return;
        bool melee = raider.Unit.Role is Role.Tank or Role.Melee;
        if (melee)
        {
            Vector3 gap = struck.GlobalPosition - raider.GlobalPosition;
            Vector3 point = raider.Chest + gap.Normalized() * MathF.Min(gap.Length() * 0.6f, 1.7f);
            if (raider.TrySwing()) _audio.At("swing", raider.Chest, -9f, 0.06f, 3);
            if (raider.JustSwung) SpellFx.Slash(this, e.School, raider.Chest - new Vector3(0, 0.15f, 0), raider.Rotation.Y, spell is { Cooldown: > 4 } ? 1.35f : 1f, raider.SecondSwing);
            SpellFx.Impact(this, e.School, point, spell is { Cooldown: > 4 } ? 1f : 0.5f);
        }
        else
        {
            raider.Gesture();
            if (spell is { Channel: true } or { Aim: Aim.Chain } || e.School == School.Storm) SpellFx.Beam(this, e.School, raider.WeaponTip, struck.Chest, 0.6f, 0.3f);
            SpellFx.Impact(this, e.School, struck.Chest, 1f);
        }
        if (spell is { Aim: Aim.Blast }) SpellFx.Nova(this, e.School, melee ? raider.Position : struck.Position, MathF.Max(3f, spell.Radius), 0.5f);
    }
}
