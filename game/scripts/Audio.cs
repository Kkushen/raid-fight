using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>
/// Plays the synthesised sounds. Everything is rendered once, on background threads, and kept. In a big raid each kind of
/// sound may only repeat so often, and the number of voices is fixed, so forty raiders never turn into mush.
/// </summary>
public partial class Audio : Node3D
{
    private const int Voices = 28;
    private static readonly ConcurrentDictionary<string, AudioStreamWav> Bank = new();
    private static Task? _rendering;
    private readonly AudioStreamPlayer3D[] _voices = new AudioStreamPlayer3D[Voices];
    private readonly System.Collections.Generic.Dictionary<string, ulong> _last = new();
    private readonly AudioStreamPlayer _music = new() { VolumeDb = -13f }, _signals = new() { VolumeDb = -7f, MaxPolyphony = 5 };
    private readonly Random _rng = new();
    private readonly string _song;
    private int _next;

    public Audio(string theme) => _song = "battle-" + theme;

    /// <summary>Renders the whole bank in the background; call it as early as possible.</summary>
    public static void Prepare() => _rendering ??= Task.Run(() =>
    {
        var jobs = new System.Collections.Generic.List<(string, Func<float[]>)>
        {
            ("slam", Synth.Slam), ("roar", Synth.Roar), ("alarm", Synth.Alarm), ("interrupted", Synth.Interrupted), ("order", Synth.Order), ("select", Synth.Select),
            ("ward", Synth.Ward), ("toll", Synth.Toll), ("horn", () => Synth.Horn(false)), ("triumph", () => Synth.Horn(true)),
            ("battle-ember", () => Synth.Battle(36.7f, 104, 1)), ("battle-frost", () => Synth.Battle(41.2f, 92, 2)), ("battle-grave", () => Synth.Battle(32.7f, 98, 3)), ("battle-storm", () => Synth.Battle(38.9f, 116, 4)),
        };
        for (int i = 0; i < 3; i++) { int v = i; jobs.Add(($"swing{v}", () => Synth.Swing(v))); jobs.Add(($"steel{v}", () => Synth.Steel(v))); jobs.Add(($"thud{v}", () => Synth.Thud(v))); }
        foreach (School s in Enum.GetValues<School>()) { jobs.Add(($"launch-{s}", () => Synth.Launch(s))); jobs.Add(($"impact-{s}", () => Synth.Impact(s))); }
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, System.Environment.ProcessorCount / 2) }, j => Bank[j.Item1] = Pack(j.Item2(), j.Item1.StartsWith("battle", StringComparison.Ordinal)));
    });

    private static AudioStreamWav Pack(float[] samples, bool loop)
    {
        var bytes = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++) BitConverter.TryWriteBytes(bytes.AsSpan(i * 2), (short)(Math.Clamp(samples[i], -1f, 1f) * 32000f));
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Synth.Rate, Data = bytes, LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled, LoopEnd = loop ? samples.Length : 0 };
    }

    public override void _Ready()
    {
        Prepare();
        AddChild(_music);
        AddChild(_signals);
        for (int i = 0; i < Voices; i++) AddChild(_voices[i] = new AudioStreamPlayer3D { UnitSize = 16f, MaxDistance = 90f, AttenuationFilterCutoffHz = 20500 });
    }

    public override void _Process(double delta)
    {
        if (!_music.Playing && Bank.TryGetValue(_song, out AudioStreamWav? s) && _music.Stream is null) { _music.Stream = s; _music.Play(); }
    }

    /// <summary>A sound somewhere in the arena. <paramref name="gap"/> is the least time between two of the same kind.</summary>
    public void At(string sound, Vector3 where, float db = 0f, float gap = 0.05f, int variants = 0)
    {
        ulong now = Time.GetTicksMsec();
        if (_last.TryGetValue(sound, out ulong then) && now - then < gap * 1000f) return;
        if (!Bank.TryGetValue(variants > 0 ? sound + _rng.Next(variants) : sound, out AudioStreamWav? stream)) return;
        _last[sound] = now;
        for (int i = 0; i < Voices; i++)
        {
            _next = (_next + 1) % Voices;
            if (!_voices[_next].Playing) break;
        }
        AudioStreamPlayer3D v = _voices[_next];
        (v.Position, v.Stream, v.VolumeDb, v.PitchScale) = (where, stream, db, 0.93f + _rng.NextSingle() * 0.14f);
        v.Play();
    }

    /// <summary>A sound meant for the raid leader, equally loud wherever the camera is.</summary>
    /// <summary>A bare sound for menus; null until it has been synthesised.</summary>
    public static AudioStream? Sample(string sound) => Bank.TryGetValue(sound, out AudioStreamWav? s) ? s : null;

    public void Signal(string sound)
    {
        if (!Bank.TryGetValue(sound, out AudioStreamWav? stream)) return;
        if (_signals.Playing && _signals.GetStreamPlayback() is AudioStreamPlaybackPolyphonic p) { p.PlayStream(stream); return; }
        _signals.Stream = new AudioStreamPolyphonic { Polyphony = 5 };
        _signals.Play();
        ((AudioStreamPlaybackPolyphonic)_signals.GetStreamPlayback()).PlayStream(stream);
    }

    /// <summary>The fight is over: the music bows out.</summary>
    public void Close(bool won)
    {
        CreateTween().TweenProperty(_music, "volume_db", -50f, 2.5f);
        Signal(won ? "triumph" : "toll");
    }

    /// <summary>Writes every sound to disk as .wav, for listening to them one by one.</summary>
    public static void Export(string folder)
    {
        Prepare();
        _rendering!.Wait();
        foreach ((string name, AudioStreamWav wav) in Bank) wav.SaveToWav($"{folder}/{name}.wav");
    }
}
