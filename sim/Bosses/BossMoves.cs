using System.Numerics;

namespace RaidFight.Sim;

/// <summary>What the bosses for five can do beyond the usual pieces.</summary>
public sealed partial class Fight
{
    // ---- jumping onto a zone ------------------------------------------------------------------

    private const float Airtime = 0.7f;

    private static void TakeOff(Enemy e, Hazard where) => e.JumpsTo = where;

    /// <summary>True while crouching or in the air. They come down as the zone goes off.</summary>
    private bool StepJump(Enemy e)
    {
        if (e.JumpsTo is not Hazard h) return false;
        e.Moving = false;
        Face(e, h.Center);
        float left = h.ImpactAt - Time;
        if (left > Airtime) return true;
        float far = Vector2.Distance(e.Pos, h.Center);
        if (left > Airtime - Dt * 1.5f && far > 0.1f) Emit(EventKind.Leap, e.Id, text: h.SpellId, amount: far, duration: left, school: h.School);
        if (left > Dt * 0.5f)
        {
            e.Pos += (h.Center - e.Pos) * MathF.Min(1f, Dt / left);
            return true;
        }
        e.Pos = ClampToArena(h.Center);
        e.JumpsTo = null;
        return false;
    }

    // ---- packs ----------------------------------------------------------------------------------

    private Raider? PreyOfThePack(Enemy e)
    {
        foreach (Enemy o in Enemies) if (o != e && o.Alive && ReferenceEquals(o.Def, e.Def) && o.Target is { Alive: true } prey) return prey;
        return null;
    }
}
