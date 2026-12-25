using System.Numerics;

namespace RaidFight.Sim;

/// <summary>The way around what lies on the floor: rocks for everybody, and fire for those who look where they walk.</summary>
public sealed partial class Fight
{
    private const int Corners = 12; // places around each circle that a way can lead over. So far out that the straight line between two of them stays clear.

    private readonly List<(Vector2 Center, float Radius)> _obstacles = [];
    private readonly List<Vector2> _corners = [];
    private readonly List<(float Way, int Next, bool Done)> _ways = []; // for each corner: how far to the goal from there, and over which one

    /// <summary>Where to head now to get to that place. The place itself if nothing is in between, and null if there is no way.</summary>
    private Vector2? NextStep(Vector2 from, Vector2 to)
    {
        if (IsOpen(from, to)) return to;
        _corners.Clear();
        _ways.Clear();
        foreach ((Vector2 center, float radius) in _obstacles)
            for (int i = 0; i < Corners; i++)
            {
                Vector2 corner = center + Geometry.Rotate(new Vector2(0, radius * 1.04f + 0.3f), i * MathF.Tau / Corners);
                if (corner.LengthSquared() > ArenaRadius * ArenaRadius || !IsFree(corner)) continue;
                _corners.Add(corner);
                _ways.Add((IsOpen(corner, to) ? Vector2.Distance(corner, to) : float.MaxValue, -1, false));
            }
        while (true)
        {
            int near = -1;
            for (int i = 0; i < _ways.Count; i++) if (!_ways[i].Done && _ways[i].Way < float.MaxValue && (near < 0 || _ways[i].Way < _ways[near].Way)) near = i;
            if (near < 0) break;
            float way = _ways[near].Way;
            _ways[near] = (way, _ways[near].Next, true);
            for (int i = 0; i < _ways.Count; i++)
            {
                float over = way + Vector2.Distance(_corners[i], _corners[near]);
                if (!_ways[i].Done && over < _ways[i].Way && IsOpen(_corners[i], _corners[near])) _ways[i] = (over, near, false);
            }
        }
        Vector2? best = null;
        float shortest = float.MaxValue;
        for (int i = 0; i < _ways.Count; i++)
        {
            if (_ways[i].Way == float.MaxValue) continue;
            // At a corner already: the one after it.
            Vector2 step = Vector2.DistanceSquared(from, _corners[i]) > 0.01f ? _corners[i] : _ways[i].Next < 0 ? to : _corners[_ways[i].Next];
            float all = Vector2.Distance(from, _corners[i]) + _ways[i].Way;
            if (all < shortest && IsOpen(from, step)) (best, shortest) = (step, all);
        }
        return best;
    }

    private bool IsFree(Vector2 spot)
    {
        foreach ((Vector2 center, float radius) in _obstacles) if (Vector2.DistanceSquared(spot, center) < radius * radius) return false;
        return true;
    }

    /// <summary>A straight line touches none of them. Who stands at the edge of one, or a little inside, may leave it.</summary>
    private bool IsOpen(Vector2 from, Vector2 to)
    {
        Vector2 way = to - from;
        float length = MathF.Max(0.0001f, way.LengthSquared());
        foreach ((Vector2 center, float radius) in _obstacles)
        {
            Vector2 d = center - from;
            float room = MathF.Min(radius, d.Length() - 0.01f);
            if (room > 0f && Vector2.DistanceSquared(d, way * Math.Clamp(Vector2.Dot(d, way) / length, 0f, 1f)) < room * room) return false;
        }
        return true;
    }

    /// <summary>One step of running, around rocks. A place under a rock is one beside it. True once there.</summary>
    private bool RunTo(Raider r, Vector2 spot, float speed, float tolerance = 0.15f)
    {
        if (_rocks.Count == 0) return MoveToward(r, spot, speed, tolerance);
        spot = BesideRocks(spot, r.Pos);
        _obstacles.Clear();
        foreach (Hazard rock in _rocks) _obstacles.Add((rock.Center, RockSize));
        if (Vector2.DistanceSquared(r.Pos, spot) > tolerance * tolerance && NextStep(r.Pos, spot) is Vector2 step && step != spot)
        {
            MoveToward(r, step, speed, 0.001f);
            return false;
        }
        return MoveToward(r, spot, speed, tolerance);
    }
}
