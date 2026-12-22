using System;
using System.Diagnostics;
using System.Linq;
using Godot;

namespace RaidFight;

/// <summary>Frame and simulation timing. With "bench" on the command line it prints a report after ten seconds and quits.</summary>
public sealed class Bench
{
    private readonly System.Collections.Generic.List<double> _frames = new(4096);
    private readonly Stopwatch _watch = new();
    private double _sim, _run;
    private int _steps;
    private long _entered;
    private double _mine, _mineMax;

    /// <summary>Brackets the game's own code, to tell it apart from waiting for the driver or for other programs.</summary>
    public void Enter() => _entered = _marked = Stopwatch.GetTimestamp();
    private long _marked;

    /// <summary>Names the piece of work that just ended, and reports it if it took unreasonably long.</summary>
    public void Mark(string what)
    {
        if (!Main.Args.ContainsKey("bench")) return;
        double ms = Stopwatch.GetElapsedTime(_marked).TotalMilliseconds;
        if (ms > 3) GD.Print($"BENCH slow work {ms:0.0} ms at {_run:0.00} s: {what}");
        _marked = Stopwatch.GetTimestamp();
    }
    public void Leave() { _mine = Stopwatch.GetElapsedTime(_entered).TotalMilliseconds; if (_run > 3) _mineMax = Math.Max(_mineMax, _mine); }
    private string _note = "";

    public void Note(string what) { if (Main.Args.ContainsKey("bench")) _note += what + " "; }

    private static string Pipelines() => string.Join('/', new[] { Performance.Monitor.PipelineCompilationsCanvas, Performance.Monitor.PipelineCompilationsMesh, Performance.Monitor.PipelineCompilationsSurface, Performance.Monitor.PipelineCompilationsDraw, Performance.Monitor.PipelineCompilationsSpecialization }.Select(m => Performance.GetMonitor(m)));

    public void Step(Action step)
    {
        _watch.Restart();
        step();
        _sim += _watch.Elapsed.TotalMilliseconds;
        _steps++;
    }

    public void Frame(double delta, Node scene)
    {
        if (!Main.Args.ContainsKey("bench")) return;
        if (_run == 0) { if (Main.Args.ContainsKey("fullscreen")) DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen); if (Main.Args["bench"] != "vsync") DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); RenderingServer.ViewportSetMeasureRenderTime(scene.GetViewport().GetViewportRid(), true); }
        _run += delta;
        if (_run < 3) return; // let shaders settle
        _frames.Add(delta * 1000);
        if (delta > 0.012) GD.Print($"BENCH slow frame {delta * 1000:0.0} ms (own code {_mine:0.0}, gpu {RenderingServer.ViewportGetMeasuredRenderTimeGpu(scene.GetViewport().GetViewportRid()):0.0}, gc pause {GC.GetTotalPauseDuration().TotalMilliseconds:0}) at {_run:0.00} s, during: {_note}, pipelines {Pipelines()}, nodes {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)}, video {Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1e6:0} MB, gc {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}");
        _note = "";
        if (_run < 3 + Main.Number("benchfor", 10)) return;
        _frames.Sort();
        double sum = 0;
        foreach (double f in _frames) sum += f;
        Rid view = scene.GetViewport().GetViewportRid();
        GD.Print($"BENCH screen {DisplayServer.ScreenGetRefreshRate():0} Hz | fps {1000 * _frames.Count / sum:0} | frames {_frames.Count}, over 17.5 ms {_frames.Count(f => f > 17.5)}, over 34 ms {_frames.Count(f => f > 34)}, ms avg {sum / _frames.Count:0.00} p99 {_frames[(int)(_frames.Count * 0.99)]:0.00} max {_frames[^1]:0.00} | gpu {RenderingServer.ViewportGetMeasuredRenderTimeGpu(view):0.00} cpu-render {RenderingServer.ViewportGetMeasuredRenderTimeCpu(view):0.00} script {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.00}"
            + $" | near 60 Hz {_frames.Count(f => f is > 14.5 and < 18.5)} | own code max {_mineMax:0.0} | sim step {_sim / _steps:0.000} | draws {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} tris {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} | {RenderingServer.GetVideoAdapterName()} {DisplayServer.WindowGetSize()}");
        scene.GetTree().Quit();
    }
}
