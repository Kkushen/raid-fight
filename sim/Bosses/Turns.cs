using System.Numerics;

namespace RaidFight.Sim;

// What stays different once a fight has turned: less room, a sky that strikes, a beam that comes back.

/// <summary>The edge of the arena starts to burn and comes in until only this share of the room is left. It stays that way.</summary>
public sealed record CloseIn(string Id, string Name, School School, float Share, float Over, float Burn) : Piece
{
    internal override void Run(Fight fight, Enemy by) => fight.StartClosing(this, by);
}

/// <summary>Comes again and again beside whatever the boss is casting, until the end of the fight.</summary>
public sealed record Weather(Zone What, float First, float Every);

public sealed partial class Fight
{
    private const float Smoulders = 2.5f; // seconds in which the edge only glows

    private Hazard? _wall;
    private float _closesTo, _closesBy;
    private Weather? _weather;
    private float _nextWeatherAt;

    /// <summary>The fight has changed for good, and so has the place.</summary>
    public bool Turned { get; private set; }

    internal void StartClosing(CloseIn c, Enemy by)
    {
        _closesTo = ArenaRadius * c.Share;
        _closesBy = (ArenaRadius - _closesTo) / c.Over;
        var noticed = new float[Raiders.Count];
        Array.Fill(noticed, -1f);
        _wall = new Hazard
        {
            Id = _nextHazardId++, SpellId = c.Id, Name = c.Name, School = c.School, Shape = HazardShape.Ring, Center = Vector2.Zero,
            Radius = ArenaRadius + 3f, InnerRadius = ArenaRadius + Clear, SpawnedAt = Time, ImpactAt = Time + Smoulders, ExpiresAt = float.MaxValue,
            ImpactDamage = 0f, BurnPerSecond = c.Burn * _tuning.Mechanics, NoticedAt = noticed,
        };
        Hazards.Add(_wall);
        Emit(EventKind.HazardSpawn, by.Id, text: _wall.Name, duration: Smoulders, hazard: _wall.Id, school: _wall.School);
    }

    private void StepTurn()
    {
        if (_wall is { Impacted: true } && ArenaRadius > _closesTo)
        {
            ArenaRadius = MathF.Max(_closesTo, ArenaRadius - _closesBy * Dt);
            _wall.InnerRadius = ArenaRadius + Clear; // whoever stands at the edge of what is left is safe
        }
        if (_weather is null || Time < _nextWeatherAt) return;
        _nextWeatherAt = Time + _weather.Every;
        _weather.What.Run(this, Boss);
    }

    /// <summary>Nobody is moved because the edge came in: whoever is still outside has to walk, and can only get closer.</summary>
    private Vector2 ClampToArena(Vector2 p, Vector2 from)
    {
        float room = MathF.Max(ArenaRadius, _wall is null ? 0f : from.Length());
        return Engaged && p.LengthSquared() > room * room ? Vector2.Normalize(p) * room : p;
    }

    /// <summary>The beam slows down, stops and goes back. Whoever ran ahead of it is safe now, and whoever it has just passed is not.</summary>
    private void TurnBack(Hazard beam)
    {
        const float slows = 0.9f;
        beam.Pace = Math.Clamp(MathF.Abs(Time - beam.TurnsBackAt) / slows, 0f, 1f);
        if (Time < beam.TurnsBackAt || beam.HasTurned) return;
        beam.HasTurned = true;
        Emit(EventKind.Phase, Boss.Id, text: "The light turns back!", hazard: beam.Id);
        Array.Fill(beam.NoticedAt, -1f);
        foreach (Raider r in Raiders) if (r.CircleWay != 0f) r.CircleUntil = Time; // further on they would meet it from the other side
    }
}
