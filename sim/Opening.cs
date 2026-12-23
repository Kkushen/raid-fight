using System.Numerics;

namespace RaidFight.Sim;

/// <summary>Before the fight: the raid walks in together, takes the places the player wants, and waits for the pull.</summary>
public sealed partial class Fight
{
    public const float Countdown = 3f;

    /// <summary>True once the fight is on.</summary>
    public bool Engaged => PulledAt >= 0f;
    /// <summary>When the fight began, or -1 while the raid still waits.</summary>
    public float PulledAt { get; private set; }
    /// <summary>When the countdown ends, or -1 without one.</summary>
    public float PullAt { get; private set; } = -1f;

    /// <summary>Starts the countdown. False if it is already running or the fight is on.</summary>
    public bool Pull()
    {
        if (Engaged || PullAt >= 0f) return false;
        PullAt = Time + Countdown;
        Emit(EventKind.Countdown, "raid", amount: Countdown);
        return true;
    }

    /// <summary>Everybody starts outside, in one group, tanks in front.</summary>
    private void WalkIn()
    {
        PulledAt = -1f;
        int i = 0;
        foreach (Raider r in Raiders.OrderBy(r => r.Role switch { Role.Tank => 0, Role.Melee => 1, Role.Ranged => 2, _ => 3 }).ThenBy(r => r.Index))
        {
            const int wide = 5;
            int row = i / wide, inRow = Math.Min(wide, Raiders.Count - row * wide);
            float across = (i % wide - (inRow - 1) * 0.5f) * 1.7f;
            r.GatherSpot = new Vector2(across, ArenaRadius - 9f + row * 1.8f) + new Vector2(Roll() - 0.5f, Roll() - 0.5f) * 0.6f;
            r.Pos = r.GatherSpot + new Vector2(0, 17f);
            i++;
        }
    }

    private void StepBeforeThePull()
    {
        ApplyDueOrders();
        foreach (Raider r in Raiders)
        {
            if (FollowOrder(r)) continue;
            if (r.HomeSlot != r.FirstSlot) r.GatherSpot = r.Pos; // the player gave them a place
            Vector2 spot = Time < r.FormationUntil ? r.GatherSpot = r.FormationSpot : r.GatherSpot; // and it keeps
            if (MoveToward(r, spot, RunSpeed * 0.8f, r.Moving ? 0.15f : 0.8f)) Face(r, Boss.Pos);
            else if (Time > 5f && Vector2.DistanceSquared(r.Pos, spot) > 300f) r.Pos = spot;
        }
        Separate();
        if (Roll() < 0.012f && PullAt < 0f && Time > 3f) Say(Raiders[(int)(Roll() * 0.999f * Raiders.Count)], Moment.ReadyToPull);

        if (PullAt < 0f) return;
        float left = PullAt - Time, before = left + Dt;
        if (left > 0.01f)
        {
            if (MathF.Ceiling(left - 0.01f) < MathF.Ceiling(before - 0.01f)) Emit(EventKind.Countdown, "raid", amount: MathF.Ceiling(left - 0.01f));
            return;
        }
        Emit(EventKind.Countdown, "raid");
        PulledAt = Time;
        // Everything the boss has planned counts from now.
        for (int i = 0; i < Boss.AbilityReadyAt.Length; i++) Boss.AbilityReadyAt[i] += Time;
        Boss.NextSwingAt += Time;
        Boss.NextCastAt += Time;
        _nextRageAt += Time;
        foreach (Raider r in Raiders)
        {
            r.NextStrafeAt += Time;
            r.NextActionAt = Time + 0.1f + (1f - r.Def.Personality.Awareness) * 0.7f;
            r.FormationUntil = 0f;
        }
    }
}
