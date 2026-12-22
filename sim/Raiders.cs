using System.Numerics;

namespace RaidFight.Sim;

/// <summary>How raiders think: notice danger, weigh greed against safety, follow orders, do their job.</summary>
public sealed partial class Fight
{
    private void StepRaider(Raider r)
    {
        r.Stress = MathF.Max(0f, r.Stress - 0.06f * Dt);
        FinishCastIfDue(r);
        SaveThemselves(r);

        if (AvoidDanger(r)) return;

        if (r.OrderedSpot is Vector2 spot)
        {
            if (!MoveToward(r, spot, RunSpeed)) return;
            r.OrderedSpot = null;
            r.HomeOffset = SpotAsOffset(r); // they stay where you put them
        }

        if (r.Casting is not null) return;
        AutoInterrupt(r);
        DoJob(r);
    }

    /// <summary>True while the raider is busy getting out of something.</summary>
    private bool AvoidDanger(Raider r)
    {
        Personality p = r.Def.Personality;
        Hazard? threat = null;
        foreach (Hazard h in Hazards)
        {
            if (h.Shape == HazardShape.Cone && r.Role == Role.Tank) continue; // the tank's job is to take it
            if (!h.Contains(r.Pos, 0.4f)) continue;
            if (!r.NoticesAt.TryGetValue(h.Id, out float notices))
            {
                // Everyone gets a fresh reaction roll: awareness helps, stress hurts, nobody is perfect.
                float reaction = 0.25f + (1f - p.Awareness) * 1.5f * (0.5f + Roll()) + r.Stress * 0.5f;
                notices = MathF.Max(Time, h.SpawnedAt) + reaction;
                r.NoticesAt[h.Id] = notices;
            }
            if (Time < notices) continue;
            if (threat is null || h.ImpactAt < threat.ImpactAt) threat = h;
        }

        if (threat is not null && r.Escape is null)
        {
            if (WantsToFinishCast(r, threat)) return false;
            r.Escape = PickEscape(r);
            r.OrderedSpot = null;
            if (r.Stress > 0.45f && r.Def.Personality.Composure < 0.5f) Say(r, "I'm in it, I'm in it!");
            else if (Roll() < 0.25f) Say(r, "Moving out!");
        }

        if (r.Escape is not Vector2 to) return false;
        if (MoveToward(r, to, RunSpeed))
        {
            r.Escape = null;
            return false;
        }
        return true;
    }

    private bool WantsToFinishCast(Raider r, Hazard threat)
    {
        if (r.Casting is null || threat.Impacted) return false;
        // Greedy raiders shave their safety margin, and the greediest gamble on a negative one.
        float distanceOut = threat.Shape == HazardShape.Circle
            ? threat.Radius + 0.6f - Vector2.Distance(r.Pos, threat.Center)
            : 4f;
        float timeNeeded = distanceOut / RunSpeed;
        float margin = 0.7f - r.Def.Personality.Greed * 1.0f;
        bool greedy = r.CastEndsAt + timeNeeded + margin < threat.ImpactAt;
        if (greedy && r.Def.Personality.Greed > 0.7f && Roll() < 0.02f) Say(r, "One more cast...");
        return greedy;
    }

    private Vector2 PickEscape(Raider r)
    {
        // Composed raiders find the short, useful way out. Panicking ones misjudge it.
        float panic = r.Stress * (1f - r.Def.Personality.Composure);
        Vector2 best = r.Pos;
        float bestScore = float.MaxValue;
        for (int ring = 1; ring <= 5; ring++)
        for (int i = 0; i < 16; i++)
        {
            Vector2 spot = ClampToArena(r.Pos + Rotate(new Vector2(0, 1), i * MathF.Tau / 16f) * ring * 1.8f);
            if (Hazards.Any(h => h.Contains(spot, 0.5f) && !(h.Shape == HazardShape.Cone && r.Role == Role.Tank))) continue;
            float score = Vector2.Distance(spot, r.Pos)
                + 0.35f * MathF.Max(0f, Vector2.Distance(spot, Boss.Pos) - PreferredRange(r))
                + 1.5f * Raiders.Count(o => o != r && o.Alive && Vector2.Distance(o.Escape ?? o.Pos, spot) < 1.6f)
                + Roll() * (0.6f + 9f * panic);
            if (score < bestScore) (best, bestScore) = (spot, score);
        }
        return best;
    }

    private void SaveThemselves(Raider r)
    {
        // Careful raiders press their defensive early. Others forget until it is nearly too late.
        float panicLine = 0.2f + 0.2f * r.Def.Personality.Awareness;
        if (r.HpFraction < panicLine && TryDefensive(r)) Say(r, "Popping defensive!");
    }

    private void AutoInterrupt(Raider r)
    {
        if (r.Role == Role.Healer || Boss.Casting?.Id != Encounter.Scorch.Id) return;
        // On their own they only sometimes catch it, and late. That is what your call is for.
        float castAge = Time - Boss.CastStartedAt;
        if (castAge > 1.8f && Roll() < r.Def.Personality.Awareness * 0.012f && TryInterrupt(r)) Say(r, "Got the kick!");
    }

    private bool TryInterrupt(Raider r)
    {
        if (r.Role == Role.Healer || Time < r.InterruptReadyAt) return false;
        if (Boss.Casting?.Id != Encounter.Scorch.Id) return false;
        float reach = r.Role == Role.Ranged ? 25f : BossReach + 2f;
        if (Vector2.Distance(r.Pos, Boss.Pos) > reach) return false;
        r.InterruptReadyAt = Time + 14f;
        Boss.Casting = null;
        Emit(EventKind.Interrupted, r.Id, Boss.Id, Encounter.Scorch.Name);
        return true;
    }

    private bool TryDefensive(Raider r)
    {
        if (Time < r.DefensiveReadyAt) return false;
        r.DefensiveUntil = Time + 6f;
        r.DefensiveReadyAt = Time + 45f;
        Emit(EventKind.Defensive, r.Id, duration: 6f);
        return true;
    }

    private void DoJob(Raider r)
    {
        if (r.Role == Role.Healer)
        {
            Raider? hurt = PickHealTarget(r);
            if (hurt is not null)
            {
                SpellDef spell = hurt.HpFraction < 0.45f ? Kits.Mend : Kits.GreaterHeal;
                if (InRangeOrApproach(r, hurt, spell.Range)) TryCast(r, spell, hurt);
                return;
            }
        }

        Enemy target = PickEnemy(r);
        float range = PreferredRange(r) + (target.IsBoss ? 0f : -1.5f);
        if (r.Role is Role.Tank or Role.Melee)
        {
            Vector2 spot = target.IsBoss && r.Role == Role.Melee
                ? target.Pos + Rotate(-target.Facing, SideOffset(r)) * (range - 0.4f)
                : target.Pos + SafeDirection(r.Pos - target.Pos) * (range - 0.4f);
            if (Vector2.Distance(r.Pos, target.Pos) > range || (r.Role == Role.Melee && Vector2.Distance(r.Pos, spot) > 3.5f))
            {
                if (!SpotIsDangerous(r, spot)) MoveToward(r, spot, RunSpeed);
                else r.Moving = false;
                return;
            }
        }
        else if (Strafe(r))
        {
            return;
        }
        else if (!InRangeOrApproach(r, target, 24f))
        {
            return;
        }

        r.Moving = false;
        Face(r, target.Pos);
        foreach (SpellDef spell in Kits.For(r.Def.Class))
        {
            if (TryCast(r, spell, target)) return;
        }
    }

    private Raider? PickHealTarget(Raider healer) => Raiders
        .Where(o => o.Alive && o.HpFraction < (o.Role == Role.Tank ? 0.88f : 0.8f))
        .OrderBy(o => o.HpFraction - (o.Role == Role.Tank ? 0.18f : 0f) - (o == healer ? 0.08f : 0f))
        .FirstOrDefault();

    private Enemy PickEnemy(Raider r)
    {
        if (Find(r.FocusId) is Enemy { Alive: true } focus) return focus;
        r.FocusId = null;
        return Boss;
    }

    /// <summary>Real players never stand perfectly still. Ranged shuffle between casts.</summary>
    private bool Strafe(Raider r)
    {
        Vector2 home = ClampToArena(Boss.Pos + r.HomeOffset);
        if (Time >= r.NextStrafeAt)
        {
            r.NextStrafeAt = Time + 5f + Roll() * 6f;
            r.HomeOffset = Rotate(r.HomeOffset, (Roll() - 0.5f) * 0.45f);
        }
        float off = Vector2.Distance(r.Pos, home);
        if (off < (r.Moving ? 0.3f : 2.2f) || SpotIsDangerous(r, home)) return false;
        return !MoveToward(r, home, RunSpeed, 0.3f);
    }

    private bool InRangeOrApproach(Raider r, Unit target, float range)
    {
        if (Vector2.Distance(r.Pos, target.Pos) <= range) return true;
        Vector2 next = r.Pos + Vector2.Normalize(target.Pos - r.Pos);
        if (!SpotIsDangerous(r, next)) MoveToward(r, target.Pos, RunSpeed, range - 1f);
        return false;
    }

    private bool TryCast(Raider r, SpellDef spell, Unit target)
    {
        if (Time < r.NextActionAt || Time < r.ReadyAt.GetValueOrDefault(spell.Id)) return false;
        if (Vector2.Distance(r.Pos, target.Pos) > spell.Range) return false;
        r.ReadyAt[spell.Id] = Time + spell.Cooldown;
        r.NextActionAt = Time + MathF.Max(1.3f, spell.CastTime) + Roll() * 0.25f;
        r.Moving = false;
        BeginCast(r, spell, target);
        if (spell.CastTime <= 0f) FinishCastIfDue(r);
        return true;
    }

    private void FinishCastIfDue(Raider r)
    {
        if (r.Casting is not SpellDef spell || Time < r.CastEndsAt) return;
        r.Casting = null;
        Unit? target = Find(r.CastTargetId);
        Emit(EventKind.CastDone, r.Id, target?.Id, spell.Id);
        if (target is not { Alive: true }) return;

        float amount = spell.Amount * (0.9f + Roll() * 0.2f);
        if (spell.IsHeal && target is Raider friend) Heal(friend, amount, r, spell.Name);
        else Hurt(target, amount, r.Id, spell.Name);
        if (spell.Projectile) Emit(EventKind.Launch, r.Id, target.Id, spell.Id);
    }

    private bool SpotIsDangerous(Raider r, Vector2 spot) => Hazards.Any(h =>
        !(h.Shape == HazardShape.Cone && r.Role == Role.Tank)
        && r.NoticesAt.GetValueOrDefault(h.Id, h.SpawnedAt + 0.6f) <= Time && h.Contains(spot, 0.4f));

    private Vector2 SpotAsOffset(Raider r) =>
        r.Role is Role.Healer or Role.Ranged ? r.Pos - Boss.Pos : r.HomeOffset;

    private static float SideOffset(Raider r) => r.Id.Length % 2 == 0 ? 0.35f : -0.35f;
    private static float PreferredRange(Raider r) => r.Role is Role.Tank or Role.Melee ? BossReach : 13f;
    private static Vector2 SafeDirection(Vector2 d) => d.LengthSquared() < 0.01f ? new Vector2(0, 1) : Vector2.Normalize(d);

    private void Say(Raider r, string line)
    {
        if (Time < r.NextCalloutAt) return;
        r.NextCalloutAt = Time + 5f;
        Emit(EventKind.Callout, r.Id, text: line);
    }
}
