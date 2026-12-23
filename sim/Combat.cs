using System.Numerics;

namespace RaidFight.Sim;

/// <summary>What happens when spells land: damage, healing, auras, projectiles in the air, death.</summary>
public sealed partial class Fight
{
    private readonly record struct Flight(float LandsAt, Raider By, SpellDef Spell, Unit Target);

    private readonly List<Flight> _flights = new();

    // ---- casting --------------------------------------------------------------------------

    private void BeginCast(Unit who, SpellDef spell, Unit? target, float castTime)
    {
        who.Casting = spell;
        who.CastStartedAt = Time;
        who.CastEndsAt = Time + castTime;
        who.CastTarget = target;
        who.CastTargetId = target?.Id;
        if (castTime > 0f) who.Moving = false;
        if (target is not null && target != who && !who.Moving) Face(who, target.Pos);
        Emit(EventKind.CastStart, who.Id, target?.Id, spell.Id, duration: castTime, school: spell.School);
    }

    private void CancelCast(Unit who)
    {
        if (who.Casting is null) return;
        Emit(EventKind.CastCancelled, who.Id, text: who.Casting.Id, school: who.Casting.School);
        ForgetPromisedHeal(who);
        who.Casting = null;
    }

    /// <summary>Healers can see what is already on its way to somebody.</summary>
    private static void ForgetPromisedHeal(Unit who)
    {
        if (who is not Raider { CastHealAmount: > 0f } healer) return;
        if (healer.CastTarget is Raider target) target.IncomingHeal = MathF.Max(0f, target.IncomingHeal - healer.CastHealAmount);
        healer.CastHealAmount = 0f;
    }

    private void CastSpell(Raider r, int kitIndex, Unit target)
    {
        SpellDef spell = r.Kit[kitIndex];
        bool primed = r.Primed == spell.Id && !spell.Channel;
        float castTime = primed ? 0f : spell.CastTime / r.HasteMod;
        if (r.Primed == spell.Id) r.Primed = null;

        r.KitReadyAt[kitIndex] = Time + spell.Cooldown;
        // Personality shows in the pause between actions: rivals hurry, the disheartened dawdle.
        float pause = Roll() * 0.25f * (r.Racing ? 0.4f : 1f) + MathF.Max(0f, 0.5f - r.Morale) * 0.35f;
        r.NextActionAt = Time + MathF.Max(1.3f / r.HasteMod, castTime) + pause;

        BeginCast(r, spell, target, castTime);
        if (spell.Channel)
        {
            r.NextChannelTickAt = Time + spell.TickEvery / r.HasteMod;
        }
        else if (castTime <= 0f)
        {
            FinishCast(r);
        }
        else if (spell.IsHeal && target is Raider friend)
        {
            r.CastHealAmount = spell.Amount;
            friend.IncomingHeal += spell.Amount;
        }
    }

    private void StepCast(Raider r)
    {
        if (r.Casting is not SpellDef spell) return;
        if (r.CastTarget is { Alive: false })
        {
            CancelCast(r);
            r.NextActionAt = MathF.Min(r.NextActionAt, Time + 0.3f);
            return;
        }
        if (spell.Channel)
        {
            if (Time >= r.NextChannelTickAt && r.NextChannelTickAt <= r.CastEndsAt + Dt)
            {
                r.NextChannelTickAt += spell.TickEvery / r.HasteMod;
                Release(r, spell, r.CastTarget!);
                if (r.Casting is null) return;
            }
            if (Time < r.CastEndsAt) return;
            r.Casting = null;
            Emit(EventKind.CastDone, r.Id, r.CastTargetId, spell.Id, school: spell.School);
        }
        else if (Time >= r.CastEndsAt)
        {
            FinishCast(r);
        }
    }

    private void FinishCast(Raider r)
    {
        SpellDef spell = r.Casting!;
        ForgetPromisedHeal(r);
        r.Casting = null;
        Emit(EventKind.CastDone, r.Id, r.CastTargetId, spell.Id, school: spell.School);
        if (spell == RaiseSpell) GetUp(r);
        else Release(r, spell, r.CastTarget!);
    }

    private void Release(Raider r, SpellDef spell, Unit target)
    {
        if (!spell.Projectile)
        {
            Land(r, spell, target);
            return;
        }
        float travel = MathF.Max(Dt, Vector2.Distance(r.Pos, target.Pos) / spell.ProjectileSpeed);
        Emit(EventKind.Launch, r.Id, target.Id, spell.Id, duration: travel, school: spell.School);
        _flights.Add(new Flight(Time + travel, r, spell, target));
    }

    private void StepFlights()
    {
        for (int i = 0; i < _flights.Count; i++)
        {
            Flight f = _flights[i];
            if (f.LandsAt > Time + 0.0001f) continue;
            _flights.RemoveAt(i--);
            if (f.Target.Alive) Land(f.By, f.Spell, f.Target);
        }
    }

    // ---- landing --------------------------------------------------------------------------

    private void Land(Raider by, SpellDef spell, Unit target)
    {
        switch (spell.Aim)
        {
            case Aim.Self:
                LandOn(by, spell, by, 1f);
                break;
            case Aim.Blast:
                Vector2 center = target.Pos;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    Enemy e = Enemies[i];
                    if (e.Alive && (e == target || InBlast(center, spell.Radius, e))) LandOn(by, spell, e, 1f);
                }
                break;
            case Aim.Chain:
                LandChain(by, spell, target);
                break;
            case Aim.Group:
                LandGroup(by, spell);
                break;
            default:
                LandOn(by, spell, target, 1f);
                break;
        }
        if (spell.CasterAura is not null && by.Alive) ApplyAura(by, spell.CasterAura, by);
        if (spell.Primes is not null && Roll() < spell.PrimeChance) Prime(by, spell.Primes);
        if (spell.Then is SpellDef then)
        {
            if (then.Aim == Aim.Group || then.Aim == Aim.Self) Land(by, then, by);
            else if (target.Alive) Land(by, then, target);
        }
    }

    private static bool InBlast(Vector2 center, float radius, Enemy e)
    {
        float reach = radius + e.Reach * 0.5f; // big bodies are easier to clip
        return Vector2.DistanceSquared(center, e.Pos) <= reach * reach;
    }

    private void LandChain(Raider by, SpellDef spell, Unit first)
    {
        ulong hit = 0;
        Unit? at = first;
        float strength = 1f;
        for (int jump = 0; jump < spell.Targets && at is not null; jump++)
        {
            Vector2 from = at.Pos;
            hit |= 1UL << SlotOf(at);
            LandOn(by, spell, at, strength);
            strength *= 0.75f;
            at = spell.IsHeal ? NextHurt(from, spell.Radius, hit) : NextEnemy(from, spell.Radius, hit);
        }
    }

    private int SlotOf(Unit u) => u is Raider r ? r.Index : Enemies.IndexOf((Enemy)u) & 63;

    private Raider? NextHurt(Vector2 from, float radius, ulong skip)
    {
        Raider? best = null;
        foreach (Raider r in Raiders)
        {
            if (!r.Alive || (skip >> r.Index & 1) != 0 || r.HpFraction > 0.97f) continue;
            if (Vector2.DistanceSquared(r.Pos, from) > radius * radius) continue;
            if (best is null || r.HpFraction < best.HpFraction) best = r;
        }
        return best;
    }

    private Enemy? NextEnemy(Vector2 from, float radius, ulong skip)
    {
        Enemy? best = null;
        float bestSq = radius * radius;
        for (int i = 0; i < Enemies.Count; i++)
        {
            Enemy e = Enemies[i];
            if (!e.Alive || (skip >> (i & 63) & 1) != 0) continue;
            float distSq = Vector2.DistanceSquared(e.Pos, from);
            if (distSq <= bestSq) (best, bestSq) = (e, distSq);
        }
        return best;
    }

    private void LandGroup(Raider by, SpellDef spell)
    {
        ulong hit = 0;
        for (int n = 0; n < spell.Targets; n++)
        {
            Raider? best = null;
            foreach (Raider r in Raiders)
            {
                if (!r.Alive || (hit >> r.Index & 1) != 0) continue;
                if (Vector2.DistanceSquared(r.Pos, by.Pos) > spell.Range * spell.Range) continue;
                if (best is null || r.HpFraction < best.HpFraction) best = r;
            }
            if (best is null || (n > 0 && best.HpFraction >= 1f && spell.Aura is null)) return;
            hit |= 1UL << best.Index;
            LandOn(by, spell, best, 1f);
        }
    }

    private void LandOn(Raider by, SpellDef spell, Unit target, float strength)
    {
        Emit(EventKind.SpellHit, by.Id, target.Id, spell.Id, school: spell.School);
        if (spell.Amount > 0f)
        {
            float amount = spell.Amount * strength * (0.9f + Roll() * 0.2f);
            if (target is Raider friend) Heal(friend, amount, by, spell.Name, spell.School);
            else Strike(by, spell, (Enemy)target, amount);
        }
        if (!target.Alive) return;
        if (spell.Aura is not null) ApplyAura(target, spell.Aura, by);
        if (spell.Pull && target is Enemy { IsBoss: false } dragged)
        {
            Vector2 toward = Geometry.DirectionOr(dragged.Pos - by.Pos, by.Facing);
            Emit(EventKind.Knockback, by.Id, dragged.Id, spell.Id, Vector2.Distance(dragged.Pos, by.Pos), Dt);
            dragged.Pos = by.Pos + toward * dragged.Reach;
            dragged.Target = by;
            Emit(EventKind.Taunt, by.Id, dragged.Id);
        }
    }

    private void Strike(Raider by, SpellDef spell, Enemy target, float amount)
    {
        Vector2 at = target.Pos;
        float dealt = Hurt(target, amount, by, spell.Name, spell.School);
        if (spell.Leech > 0f && by.Alive) Heal(by, dealt * spell.Leech, by, spell.Name, spell.School);
        // A tank who hits a stray add gets its attention.
        if (by.Role == Role.Tank && target is { Alive: true, IsBoss: false, Def.Fixates: false, Target: not { Role: Role.Tank } }) target.Target = by;
        if (by.Has(Quirk.Sweeping) && spell.Aim == Aim.One)
        {
            ulong self = 1UL << (Enemies.IndexOf(target) & 63);
            if (NextEnemy(at, 7f, self) is Enemy other) Hurt(other, amount * 0.5f, by, spell.Name, spell.School);
        }
    }

    private void Prime(Raider r, string spellId)
    {
        for (int i = 0; i < r.Kit.Count; i++)
        {
            if (r.Kit[i].Id != spellId) continue;
            r.Primed = spellId;
            r.KitReadyAt[i] = 0f;
            return;
        }
    }

    // ---- damage and healing ---------------------------------------------------------------

    /// <summary>Returns the damage that reached the target's health.</summary>
    private float Hurt(Unit target, float amount, Unit? source, string what, School school)
    {
        if (!target.Alive) return 0f;
        if (source is not null) amount *= source.DamageDoneMod * Luck(source);
        amount *= target.DamageTakenMod;
        Raider? raider = target as Raider;
        if (raider is not null)
        {
            if (raider.Role == Role.Tank) amount *= 0.55f;
            if (Time < raider.DefensiveUntil) amount *= 0.4f;
            amount = ShareWithBodyguard(raider, amount, source, what, school);
        }
        if (target.Shield > 0f) amount = SoakIntoShields(target, amount);
        if (raider is not null)
        {
            raider.Stress = MathF.Min(raider.Has(Quirk.Unshaken) ? 0.3f : 1f,
                raider.Stress + amount / raider.MaxHp * (1.2f - raider.Def.Personality.Composure));
        }

        float real = MathF.Min(amount, target.Hp);
        if (source is Raider dealer)
        {
            dealer.DamageDone += real;
            if (dealer.Has(Quirk.Vampiric) && dealer.Alive) Heal(dealer, real * 0.12f, dealer, "Vampirism", School.Shadow);
        }
        target.Hp = MathF.Max(0f, target.Hp - amount);
        if (amount > 0f) Emit(EventKind.Damage, source?.Id ?? target.Id, target.Id, what, amount, school: school);
        if (!target.Alive) Die(target);
        return real;
    }

    /// <summary>2 for a critical hit, otherwise 1. Nobody without crit costs a roll, so their fights stay as they were.</summary>
    private float Luck(Unit by) => by.Crit > 0f && Roll() < by.Crit ? 2f : 1f;

    private float SoakIntoShields(Unit target, float amount)
    {
        float before = amount;
        for (int i = 0; i < target.Auras.Count && amount > 0f; i++)
        {
            Aura a = target.Auras[i];
            if (a.AbsorbLeft <= 0f) continue;
            float taken = MathF.Min(a.AbsorbLeft, amount);
            a.AbsorbLeft -= taken;
            amount -= taken;
            if (a.AbsorbLeft <= 0f) RemoveAura(target, i--);
        }
        RefreshMods(target);
        Emit(EventKind.Absorb, target.Id, target.Id, amount: before - amount);
        return amount;
    }

    private float ShareWithBodyguard(Raider victim, float amount, Unit? source, string what, School school)
    {
        foreach (Raider guard in Raiders)
        {
            if (guard == victim || !guard.Has(Quirk.Bodyguard) || !guard.Alive || guard.HpFraction < 0.35f || victim.HpFraction > 0.6f) continue;
            if (Vector2.DistanceSquared(guard.Pos, victim.Pos) > 64f) continue;
            float share = amount * 0.25f;
            float real = MathF.Min(share, guard.Hp - 1f);
            guard.Hp -= real;
            Emit(EventKind.Damage, source?.Id ?? guard.Id, guard.Id, what, real, school: school);
            return amount - share;
        }
        return amount;
    }

    private void Heal(Raider target, float amount, Raider healer, string what, School school)
    {
        if (!target.Alive) return;
        amount *= healer.HealingDoneMod * Luck(healer);
        float real = MathF.Min(amount, target.MaxHp - target.Hp);
        target.Hp += real;
        healer.HealingDone += real;
        Emit(EventKind.Heal, healer.Id, target.Id, what, real, school: school);
        if (amount > real && healer.Has(Quirk.Overflow)) GiveOverflow(target, amount - real, healer);
    }

    private static readonly AuraDef OverflowShield = new("overflow", "Overflow", School.Holy, 10f) { Absorb = 1f };

    private void GiveOverflow(Raider target, float amount, Raider healer)
    {
        Aura shield = target.FindAura(OverflowShield.Id) ?? ApplyAura(target, OverflowShield, healer);
        shield.AbsorbLeft = MathF.Min(target.MaxHp * 0.15f, shield.AbsorbLeft + amount);
        shield.ExpiresAt = Time + OverflowShield.Duration;
        RefreshMods(target);
    }

    // ---- auras ----------------------------------------------------------------------------

    private Aura ApplyAura(Unit target, AuraDef def, Unit source)
    {
        Aura? aura = null;
        foreach (Aura a in target.Auras)
        {
            if (a.Def.Id == def.Id && (!def.PerSource || a.Source == source)) { aura = a; break; }
        }
        if (aura is null)
        {
            aura = new Aura { Def = def, Source = source, SourceId = source.Id, NextTickAt = Time + def.TickEvery };
            target.Auras.Add(aura);
        }
        else
        {
            aura.Stacks = Math.Min(def.MaxStacks, aura.Stacks + 1);
        }
        aura.AppliedAt = Time;
        aura.ExpiresAt = Time + def.Duration;
        aura.AbsorbLeft = MathF.Max(aura.AbsorbLeft, def.Absorb * source.Power);
        RefreshMods(target);
        Emit(EventKind.AuraApplied, source.Id, target.Id, def.Id, aura.Stacks, def.Duration, school: def.School);
        return aura;
    }

    private void RemoveAura(Unit unit, int index)
    {
        Aura a = unit.Auras[index];
        unit.Auras.RemoveAt(index);
        Emit(EventKind.AuraRemoved, a.SourceId, unit.Id, a.Def.Id, school: a.Def.School);
    }

    private static void RefreshMods(Unit unit)
    {
        float done = 1f, taken = 1f, healing = 1f, haste = 1f, speed = 1f, shield = 0f;
        foreach (Aura a in unit.Auras)
        {
            AuraDef d = a.Def;
            for (int i = 0; i < a.Stacks; i++)
            {
                done *= d.DamageDone;
                taken *= d.DamageTaken;
                healing *= d.HealingDone;
                haste *= d.Haste;
                speed *= d.Speed;
            }
            shield += a.AbsorbLeft;
        }
        (unit.DamageDoneMod, unit.DamageTakenMod, unit.HealingDoneMod) = (done * unit.Power, taken * unit.Toughness, healing * unit.Power);
        (unit.HasteMod, unit.SpeedMod, unit.Shield) = (haste, speed, shield);
    }

    private void StepAuras()
    {
        foreach (Raider r in Raiders) StepAuras(r);
        for (int i = 0; i < Enemies.Count; i++) StepAuras(Enemies[i]);
    }

    private void StepAuras(Unit unit)
    {
        bool changed = false;
        for (int i = 0; i < unit.Auras.Count; i++)
        {
            Aura a = unit.Auras[i];
            if (a.Def.TickAmount > 0f && Time >= a.NextTickAt)
            {
                a.NextTickAt += a.Def.TickEvery;
                float amount = a.Def.TickAmount * a.Stacks;
                if (a.Def.Harmful) Hurt(unit, amount * (unit is Raider ? _tuning.Mechanics : 1f), a.Source, a.Def.Name, a.Def.School);
                else if (unit is Raider friend && a.Source is Raider healer) Heal(friend, amount, healer, a.Def.Name, a.Def.School);
                if (!unit.Alive) return;
                i = unit.Auras.IndexOf(a); // the tick may have broken a shield earlier in the list
            }
            if (Time < a.ExpiresAt) continue;
            RemoveAura(unit, i--);
            changed = true;
        }
        if (changed) RefreshMods(unit);
    }

    // ---- death ----------------------------------------------------------------------------

    private static readonly AuraDef Vengeance = new("vengeance", "Vengeance", School.Physical, 12f) { Haste = 1.2f, DamageDone = 1.15f };

    private void Die(Unit unit)
    {
        if (unit is Raider { CheatedDeath: false } stubborn && stubborn.Has(Quirk.CheatDeath))
        {
            stubborn.CheatedDeath = true;
            stubborn.Hp = stubborn.MaxHp * 0.25f;
            stubborn.DefensiveUntil = MathF.Max(stubborn.DefensiveUntil, Time + 2f);
            Emit(EventKind.Defensive, stubborn.Id, duration: 2f);
            Say(stubborn, Moment.CheatDeath);
            return;
        }

        CancelCast(unit);
        unit.Moving = false;
        if (unit is Raider gone) { gone.Raising = null; gone.SpecialUntil = 0f; }
        if (unit is Enemy enemy) PassOnDots(enemy);
        for (int i = unit.Auras.Count - 1; i >= 0; i--) RemoveAura(unit, i);
        RefreshMods(unit);
        Emit(EventKind.Death, unit.Id);

        if (unit is Raider fallen)
        {
            Mourn(fallen);
            foreach (Raider r in Raiders)
            {
                if (!r.Alive) continue;
                if (r.Has(Quirk.Avenger)) ApplyAura(r, Vengeance, r);
                if (fallen.Has(Quirk.Martyr)) Heal(r, r.MaxHp * 0.3f, fallen, "Martyr", School.Holy);
            }
            return;
        }
        foreach (Raider r in Raiders)
        {
            if (r.Alive && r.Has(Quirk.KillRush)) Array.Clear(r.KitReadyAt);
        }
    }

    private void PassOnDots(Enemy dead)
    {
        for (int i = 0; i < dead.Auras.Count; i++)
        {
            Aura a = dead.Auras[i];
            if (a.Def.TickAmount <= 0f || a.Source is not Raider owner || !owner.Has(Quirk.Epidemic)) continue;
            ulong self = 1UL << (Enemies.IndexOf(dead) & 63);
            if (NextEnemy(dead.Pos, 14f, self) is Enemy next) ApplyAura(next, a.Def, owner);
        }
    }
}
