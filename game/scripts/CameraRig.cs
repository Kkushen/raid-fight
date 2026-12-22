using System;
using Godot;

namespace RaidFight;

/// <summary>Over-the-raid camera: orbit with the middle mouse button, zoom with the wheel, shakes on big hits.</summary>
public partial class CameraRig : Node3D
{
    public Camera3D Camera { get; } = new() { Fov = 46f, Far = 260f };

    private float _yaw, _pitch = 34f, _distance = 21f, _wantDistance = 21f, _shake, _clock;
    private Vector3 _focus = new(0, 1.4f, 2.4f);
    private bool _fixed;

    public override void _Ready() => AddChild(Camera);

    public void Shake(float amount) => _shake = MathF.Max(_shake, amount);

    /// <summary>Locks the camera to a composed shot (used for stills).</summary>
    public void Compose(Vector3 from, Vector3 at, float fov)
    {
        _fixed = true;
        Camera.Fov = fov;
        Camera.GlobalPosition = from;
        Camera.LookAt(at);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } b)
        {
            if (b.ButtonIndex == MouseButton.WheelUp) _wantDistance = MathF.Max(9f, _wantDistance * 0.9f);
            if (b.ButtonIndex == MouseButton.WheelDown) _wantDistance = MathF.Min(34f, _wantDistance * 1.1f);
        }
        if (e is InputEventMouseMotion m && (m.ButtonMask & MouseButtonMask.Middle) != 0)
        {
            _yaw -= m.Relative.X * 0.25f;
            _pitch = Mathf.Clamp(_pitch + m.Relative.Y * 0.2f, 12f, 75f);
        }
    }

    public void Follow(Vector3 raidCentre, double delta)
    {
        if (_fixed) return;
        _clock += (float)delta;
        _shake = MathF.Max(0f, _shake - (float)delta * 1.6f);
        _distance = Mathf.Lerp(_distance, _wantDistance, 1f - MathF.Exp(-9f * (float)delta));
        Vector3 want = raidCentre.Lerp(new Vector3(0, 0, -2f), 0.42f) + new Vector3(0, 0.9f, 0.6f);
        _focus = _focus.Lerp(want, 1f - MathF.Exp(-1.6f * (float)delta));
        float yaw = Mathf.DegToRad(_yaw), pitch = Mathf.DegToRad(_pitch);
        var back = new Vector3(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch));
        float s = _shake * _shake * 0.5f;
        var jolt = new Vector3(MathF.Sin(_clock * 71f), MathF.Sin(_clock * 83f + 1f), MathF.Sin(_clock * 67f + 2f)) * s;
        Camera.GlobalPosition = _focus + back * _distance + jolt;
        Camera.LookAt(_focus + jolt * 0.5f);
    }
}
