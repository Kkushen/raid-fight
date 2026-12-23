using System.Numerics;

namespace RaidFight.Sim;

/// <summary>Everybody's one big ability, used or saved on the player's word, and bringing the fallen back.</summary>
public sealed partial class Fight
{
    private const float SpecialPatience = 8f, RaisePatience = 14f, RaiseAgain = 150f;

    private static readonly SpellDef RaiseSpell = new("raise", "Raise", School.Holy, 2f);

    private float _raiseBackAt = float.MaxValue;

    /// <summary>How many of the fallen can still be brought back. One returns after a while.</summary>
    public int Raises { get; private set; }
    public int MostRaises => Math.Max(1, Raiders.Count / 10) + _extraRaises;
    private int _extraRaises;

    /// <summary>One more, bought before the fight.</summary>
    internal void BringSalts() { _extraRaises++; Raises++; }
    /// <summary>When the next one returns, or 0 if none is missing.</summary>
    public float RaiseBackAt => Raises < MostRaises ? _raiseBackAt : 0f;

    public static bool CanRaise(Raider r) => r.Role == Role.Healer;

    /// <summary>The kit's longest cooldown, as an index, or -1.</summary>
    internal static int SpecialOf(IReadOnlyList<SpellDef> kit)
    {
        int best = -1;
        for (int i = 0; i < kit.Count; i++) if (kit[i].Cooldown > (best < 0 ? 0f : kit[best].Cooldown)) best = i;
        return best;
    }

    private void StepRaises()
    {
        if (Raises >= MostRaises || Time < _raiseBackAt) return;
        Raises++;
        _raiseBackAt = Time + RaiseAgain;
    }

    private (bool Followed, Moment Answer) AskForSpecial(Raider r, string? targetId)
    {
        if (r.Special < 0 || r.KitReadyAt[r.Special] > Time + SpecialPatience) return (false, Moment.NotReady);
        r.SpecialUntil = Time + SpecialPatience;
        r.SpecialTarget = Find(targetId);
        return (true, Moment.SpecialNow);
    }

    private (bool Followed, Moment Answer) SaveSpecial(Raider r, bool save, float exact)
    {
        if (save && exact < 0.4f) return (false, Moment.WontSave); // they know better
        r.Saves = save;
        return (true, save ? Moment.Saving : Moment.Freed);
    }

    /// <summary>At the first good moment after being asked.</summary>
    private void StepSpecial(Raider r)
    {
        if (Time >= r.SpecialUntil || Time < r.KitReadyAt[r.Special] || r.Raising is not null) return;
        SpellDef spell = r.Kit[r.Special];
        if (r.Moving && spell.CastTime > 0f && !spell.Mobile) return;
        if (SpecialTarget(r, spell) is not Unit target) return;
        r.SpecialUntil = 0f;
        CancelCast(r);
        CastSpell(r, r.Special, target);
    }

    private Unit? SpecialTarget(Raider r, SpellDef spell)
    {
        if (spell.Aim is Aim.Self or Aim.Group || spell.Use is Use.UnderAttack) return r;
        if (spell.IsHeal || spell.Use == Use.Rescue)
        {
            if (r.SpecialTarget is Raider { Alive: true } wanted && (wanted != r || spell.IsHeal)) return wanted;
            Raider? worst = null;
            foreach (Raider o in Raiders) if (o != r && o.Alive && (worst is null || o.HpFraction < worst.HpFraction)) worst = o;
            return worst;
        }
        Enemy enemy = r.SpecialTarget as Enemy is { Alive: true } chosen ? chosen : PickEnemy(r);
        return InRange(r, spell, enemy) ? enemy : null;
    }

    // ---- bringing people back -------------------------------------------------------------

    /// <summary>Finds who should do it. False if nobody can, or there is nobody to raise.</summary>
    private bool SendRaiser(ref Order order)
    {
        if (Raises <= PromisedRaises() || Find(order.TargetId) is not Raider { Alive: false } fallen) return false;
        Raider? best = null;
        float least = float.MaxValue;
        foreach (Raider r in Raiders)
        {
            if (r.Raising == fallen) return false; // already on it
            if (!r.Alive || !CanRaise(r) || r.Raising is not null) continue;
            float score = Vector2.Distance(r.Pos, fallen.Pos) * 0.05f - r.Def.Personality.Discipline + r.Stress
                + (r == Boss.Target ? 100f : 0f) + (Groups.Includes(order.RaiderId, r) || r.Id == order.RaiderId ? 0f : 10f);
            if (score < least) (best, least) = (r, score);
        }
        if (best is null) return false;
        order = order with { RaiderId = best.Id };
        return true;
    }

    private int PromisedRaises()
    {
        int promised = 0;
        foreach (Raider r in Raiders) if (r.Alive && r.Raising is { Alive: false }) promised++;
        return promised;
    }

    private (bool Followed, Moment Answer) StartRaising(Raider r, string? targetId)
    {
        if (Raises <= PromisedRaises() || Find(targetId) is not Raider { Alive: false } fallen) return (false, Moment.NotReady);
        CancelCast(r);
        r.Raising = fallen;
        r.RaisingUntil = Time + RaisePatience;
        return (true, Moment.Raising);
    }

    /// <summary>True while they are busy with it.</summary>
    private bool StepRaising(Raider r)
    {
        if (r.Raising is null) return false;
        if (r.Raising.Alive || Raises <= 0 || Time > r.RaisingUntil) { r.Raising = null; return false; }
        r.Moving = false;
        Face(r, r.Raising.Pos);
        BeginCast(r, RaiseSpell, null, RaiseSpell.CastTime / r.HasteMod);
        r.NextActionAt = r.CastEndsAt + 0.2f;
        return true;
    }

    private void GetUp(Raider by)
    {
        Raider? fallen = by.Raising;
        by.Raising = null;
        if (fallen is null || fallen.Alive || Raises <= 0) return;
        if (Raises == MostRaises) _raiseBackAt = Time + RaiseAgain;
        Raises--;
        fallen.Hp = fallen.MaxHp * 0.5f;
        fallen.Pos = ClampToArena(fallen.Pos);
        fallen.Escape = fallen.OrderedSpot = null;
        fallen.Duty = null;
        fallen.Raising = null;
        fallen.LastHits.Clear();
        fallen.FocusId = null;
        fallen.KnockedUntil = fallen.FormationUntil = fallen.HoldUntil = fallen.RecklessUntil = fallen.IncomingHeal = 0f;
        fallen.Stress = MathF.Min(fallen.Stress, 0.5f);
        fallen.NextActionAt = Time + 1f;
        fallen.DefensiveUntil = Time + 3f; // enough to get out of whatever killed them
        foreach (Hazard h in Hazards) h.NoticedAt[fallen.Index] = -1f;
        RefreshMods(fallen);
        Emit(EventKind.Raised, by.Id, fallen.Id);
        Say(fallen, Moment.Raised, by);
    }
}
