using System;
using System.Diagnostics;
using Godot;

namespace RaidFight;

/// <summary>Frame and simulation timing. With "bench" on the command line it prints a report after ten seconds and quits.</summary>
public sealed class Bench
{
    private readonly System.Collections.Generic.List<double> _frames = new(4096);
    private readonly Stopwatch _watch = new();
    private double _sim, _run;
    private int _steps;
    private string _note = "";

    public void Note(string what) { if (Main.Args.ContainsKey("bench")) _note += what + " "; }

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
        if (_run == 0) { DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); RenderingServer.ViewportSetMeasureRenderTime(scene.GetViewport().GetViewportRid(), true); }
        _run += delta;
        if (_run < 3) return; // let shaders settle
        _frames.Add(delta * 1000);
        if (delta > 0.012) GD.Print($"BENCH slow frame {delta * 1000:0.0} ms at {_run:0.00} s, during: {_note}, gc {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}");
        _note = "";
        if (_run < 13) return;
        _frames.Sort();
        double sum = 0;
        foreach (double f in _frames) sum += f;
        Rid view = scene.GetViewport().GetViewportRid();
        GD.Print($"BENCH fps {1000 * _frames.Count / sum:0} | frame ms avg {sum / _frames.Count:0.00} p99 {_frames[(int)(_frames.Count * 0.99)]:0.00} max {_frames[^1]:0.00} | gpu {RenderingServer.ViewportGetMeasuredRenderTimeGpu(view):0.00} cpu-render {RenderingServer.ViewportGetMeasuredRenderTimeCpu(view):0.00} script {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.00}"
            + $" | sim step {_sim / _steps:0.000} | draws {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} tris {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} | {RenderingServer.GetVideoAdapterName()} {DisplayServer.WindowGetSize()}");
        scene.GetTree().Quit();
    }
}
