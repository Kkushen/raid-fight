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
        if (who is Raider { CastIndex: >= 0 } r && !who.Casting.Channel) r.KitReadyAt[r.CastIndex] = 0f; // it never happened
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
        float castTime = spell.CastTime / r.HasteMod;
        r.CastIndex = kitIndex;
        r.KitReadyAt[kitIndex] = Time + spell.Cooldown;
        Personality p = r.Def.Personality;
        float gap = 0f;
        if (p.Rotation < Personality.Usual)
        {
            r.Slips = r.Dice.NextSingle() < Habits.WrongSpell(p);
            gap = 2f * Habits.ExtraGap(p) * r.Dice.NextSingle();
            if (kitIndex != r.Special) r.KitReadyAt[kitIndex] += spell.Cooldown * 2f * Habits.ForgetsCooldown(p) * r.Dice.NextSingle();
        }
        // Personality shows in the pause between actions: rivals hurry, the disheartened dawdle.
        float pause = gap + Roll() * 0.25f * Habits.GapFactor(p) * (r.Racing ? 0.4f : 1f) + MathF.Max(0f, 0.5f - r.Morale) * 0.35f;
        r.NextActionAt = Time + (spell.Quick ? 0.4f : MathF.Max(MathF.Max(r.Class.Pace / r.HasteMod, castTime) * (1f - Habits.Overlaps(p)), castTime) + pause);

        BeginCast(r, spell, target, castTime);
        if (spell.Channel)
        {
            r.NextChannelTickAt = Time + spell.TickEvery / r.HasteMod;
            Pay(r, spell);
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
            Note(LogKind.Casts, r, r.CastTarget, spell.Name, spell.School);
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
        Note(LogKind.Casts, r, r.CastTarget, spell.Name, spell.School);
        Emit(EventKind.CastDone, r.Id, r.CastTargetId, spell.Id, school: spell.School);
        if (spell == RaiseSpell) { GetUp(r); return; }
        Pay(r, spell);
        if (spell.Leap != Leap.None) Jump(r, spell);
        Release(r, spell, r.CastTarget!);
    }

    private float CostOf(Raider r, SpellDef spell) =>
        (spell.SteadyCost > 0f && Time - r.StillSince >= 3f ? spell.SteadyCost : spell.Cost) * r.PriceMod;

    private bool CanPay(Raider r, SpellDef spell) => r.Fuel >= CostOf(r, spell) && r.Charges >= spell.Spends && (!spell.Last || r.Charges == spell.Spends);

    private void Pay(Raider r, SpellDef spell)
    {
        r.Fuel = Math.Clamp(r.Fuel - CostOf(r, spell) + spell.Gives, 0f, ClassDef.FullFuel);
        r.Charges = Math.Max(0, r.Charges - spell.Spends);
    }

    private Vector2 WhereToJump(Raider r, SpellDef spell, Enemy e)
    {
        Vector2 side = spell.Leap == Leap.Behind ? -e.Facing : Geometry.DirectionOr(r.Pos - e.Pos, e.Facing);
        if (r.Role != Role.Tank && spell.Leap == Leap.Front && Vector2.Dot(side, e.Facing) > 0.2f) // nobody but a tank lands before its face
        {
            Vector2 flank = new(-e.Facing.Y, e.Facing.X);
            side = Vector2.Normalize(Vector2.Dot(side, flank) < 0f ? -flank - e.Facing * 0.2f : flank - e.Facing * 0.2f);
        }
        return ClampToArena(e.Pos + side * (e.Reach - 0.4f + r.SlotDepth));
    }

    /// <summary>Front and Behind go to the enemy they are busy with, Away goes where <see cref="AvoidDanger"/> wants to be.</summary>
    private void Jump(Raider r, SpellDef spell)
    {
        Vector2 from = r.Pos, to = spell.Leap == Leap.Away ? ClampToArena(r.Escape ?? r.Pos - r.Facing * 8f) : WhereToJump(r, spell, PickEnemy(r));
        float far = Vector2.Distance(from, to);
        if (far < 0.1f) return;
        float airtime = spell.Leap == Leap.Behind ? Dt : 0.4f;
        r.KnockVelocity = (to - from) / airtime;
        r.KnockedUntil = Time + airtime - Dt * 0.5f;
        r.Escape = null;
        r.Facing = (spell.Leap == Leap.Away ? from - to : to - from) / far;
        Emit(EventKind.Leap, r.Id, text: spell.Id, amount: far, duration: airtime, school: spell.School);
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
            case Aim.Tank:
                if (Boss.Target is { Alive: true } holding) LandOn(by, spell, holding, 1f);
                break;
            case Aim.Front:
                Vector2 ahead = Geometry.DirectionOr(target.Pos - by.Pos, by.Facing);
                for (int i = 0; i < Enemies.Count; i++)
                {
                    Enemy e = Enemies[i];
                    if (e.Alive && (e == target || (InBlast(by.Pos, spell.Range, e) && Vector2.Dot(Geometry.DirectionOr(e.Pos - by.Pos, ahead), ahead) > 0.82f))) LandOn(by, spell, e, 1f);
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
        if (spell.Hides) Hide(by);
        if (spell.CasterAura is not null && by.Alive) ApplyAura(by, spell.CasterAura, by, spell.Stacks);
        by.Charges = Math.Min(by.MostCharges, by.Charges + spell.Lights);
        if (spell.Then is SpellDef then)
        {
            if (then.Aim is Aim.Group or Aim.Self or Aim.Tank) Land(by, then, by);
            else if (target.Alive) Land(by, then, target);
        }
    }

    private static bool InBlast(Vector2 center, float radius, Enemy e)
    {
        if (e.Def.Twin) return false;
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
            strength = spell.Rest;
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
            if (!e.Alive || e.Def.Twin || (skip >> (i & 63) & 1) != 0) continue;
            float distSq = Vector2.DistanceSquared(e.Pos, from);
            if (distSq <= bestSq) (best, bestSq) = (e, distSq);
        }
        return best;
    }

    private Raider MostHurt(Raider healer)
    {
        Raider worst = healer;
        foreach (Raider o in Raiders) if (o.Alive && o.HpFraction < worst.HpFraction) worst = o;
        return worst;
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
                if (!CanHeal(by, r, spell.Range)) continue;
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
        float amount = spell.Amount * strength;
        if (spell.Eats is not null) amount += spell.PerStack * Eat(target, spell.Eats, by);
        if (amount > 0f) amount += UseEdge(by, spell) * strength;
        if (spell.Finisher > 1f && target.HpFraction < 0.3f) amount *= spell.Finisher;
        if (amount > 0f)
        {
            _lucky = false;
            if (target is Raider friend) Heal(friend, amount, by, spell.Name, spell.School);
            else Strike(by, spell, (Enemy)target, amount);
            if (_lucky) Thrive(by, spell);
        }
        if (!target.Alive) return;
        if (spell.Aura is { Pool: > 0f }) ApplyAura(by, spell.Aura, by).Spot = target.Pos;
        else if (spell.Aura is not null && !(spell.Aura.AddsOnly && target is Enemy { IsBoss: true })) ApplyAura(target, spell.Aura, by, spell.CasterAura is null ? spell.Stacks : 1);
    }

    /// <summary>What an aura on the caster adds to this one hit. It is gone afterwards.</summary>
    private float UseEdge(Raider by, SpellDef spell)
    {
        int i = by.Auras.FindIndex(a => a.Def.Sharpens == spell.Id);
        if (i < 0) return 0f;
        float edge = by.Auras[i].Def.Edge;
        RemoveAura(by, i);
        RefreshMods(by);
        return edge;
    }

    /// <summary>Adds let go of somebody who vanishes, if there is anybody else to chase.</summary>
    private void Hide(Raider r)
    {
        foreach (Enemy e in Enemies)
        {
            if (e.IsBoss || !e.Alive || !e.Def.Minds || e.Target != r) continue;
            Raider? next = null;
            foreach (Raider o in Raiders)
                if (o != r && o.Alive && (next is null || Vector2.DistanceSquared(o.Pos, e.Pos) < Vector2.DistanceSquared(next.Pos, e.Pos))) next = o;
            if (next is not null) e.Target = next;
        }
    }

    /// <summary>Uses up the caster's own aura. Returns how many stacks it had.</summary>
    private int Eat(Unit from, string aura, Raider by)
    {
        int i = from.Auras.FindIndex(a => a.Def.Id == aura && a.Source == by);
        if (i < 0) return 0;
        int stacks = from.Auras[i].Stacks;
        RemoveAura(from, i);
        RefreshMods(from);
        return stacks;
    }

    private void Strike(Raider by, SpellDef spell, Enemy target, float amount)
    {
        float dealt = Hurt(target, amount, by, spell.Name, spell.School);
        if (spell.Leech > 0f && by.Alive) Heal(by, dealt * spell.Leech, by, spell.Name, spell.School);
        if (spell.Gift > 0f && by.Alive) Heal(MostHurt(by), dealt * spell.Gift, by, spell.Name, spell.School);
        Attract(by, target, dealt);
    }

    /// <summary>A helper turns to whoever hurts it most. Once a tank has hit it, it stays with him.</summary>
    private void Attract(Raider by, Enemy target, float dealt = 0f)
    {
        if (target.IsBoss || !target.Alive || !target.Def.Minds) return;
        target.Anger[by.Index] += dealt;
        if (by.Role != Role.Tank && !target.Def.Fixates && target.Target is { Role: not Role.Tank } now && now != by
            && target.Anger[by.Index] > target.Anger[now.Index] * 1.3f + 4f) target.Target = by;
        if (by.Role == Role.Tank && target is { Alive: true, IsBoss: false, Def.Minds: true, Target: not { Role: Role.Tank } }) Grab(target, by);
    }

    // ---- damage and healing ---------------------------------------------------------------

    /// <summary>Returns the damage that reached the target's health.</summary>
    private float Hurt(Unit target, float amount, Unit? source, string what, School school)
    {
        if (!target.Alive || target is Enemy { Def.Twin: true } || target.Casting is { Aloft: true }) return 0f;
        float luck = 1f;
        if (source is not null) amount *= source.DamageDoneMod * (luck = Luck(source, target));
        if (target.Bonded) amount = PayTolls(target, amount, source);
        amount *= target.DamageTakenMod;
        if (target.Marked && source is not null)
            foreach (Aura a in target.Auras) if (a.Source == source) amount *= a.Def.Grudge;
        Raider? raider = target as Raider;
        if (raider is not null)
        {
            if (raider.Role == Role.Tank) amount *= TankHide;
            if (Time < raider.DefensiveUntil) amount *= 0.4f;
            if (source is Enemy) TakeNote(raider, amount);
            if (raider.Block > 0f) amount -= BlockSome(raider, amount, source);
        }
        if (target.Shield > 0f) amount = SoakIntoShields(target, amount);
        if (raider is not null)
        {
            raider.AddStress(amount / raider.MaxHp * (1.2f - raider.Def.Personality.Composure));
        }

        float real = MathF.Min(amount, target.Hp);
        if (source is Raider dealer)
        {
            dealer.DamageDone += real;
            Note(LogKind.Damage, dealer, target, what, school, real, 0f, luck > 1f);
            if (dealer.Has(Quirk.Vampiric) && dealer.Alive) Heal(dealer, real * 0.12f, dealer, "Vampirism", School.Shadow);
        }
        target.Hp = MathF.Max(0f, target.Hp - amount);
        if (raider is not null && amount > 0f)
        {
            raider.DamageTaken += real;
            if (_careless == raider) raider.Untreated += real;
            Note(LogKind.Taken, raider, source, what, school, real, _careless == raider ? real : 0f, luck > 1f);
            if (raider.LastHits.Count == Raider.HitsKept) raider.LastHits.RemoveAt(0);
            raider.LastHits.Add(new HitTaken(Time, source?.Id ?? raider.Id, source?.Name ?? raider.Name, what, school, amount, target.Hp));
        }
        if (amount > 0f) Emit(EventKind.Damage, source?.Id ?? target.Id, target.Id, what, amount, school: school);
        if (!target.Alive) Die(target);
        else if (raider is not null && source is Enemy) Ward(raider);
        return real;
    }

    private const float TankHide = 0.55f; // of a hit, what is left on somebody in plate

    private bool _paying; // two who carry for each other must not do so forever

    /// <summary>Others take over a part of the hit. Returns what is left of it.</summary>
    private float PayTolls(Unit target, float amount, Unit? source)
    {
        if (_paying) return amount;
        for (int i = 0; i < target.Auras.Count; i++)
        {
            Aura a = target.Auras[i];
            if (a.Def.Toll <= 0f || a.Source is not Raider { Alive: true } by || (by != target && by.HpFraction < 0.3f)) continue;
            float stopped = amount * (1f - a.Def.DamageTaken);
            amount -= stopped;
            if (by == target) continue;
            _paying = true;
            Hurt(by, stopped * a.Def.Toll / (by.Role == Role.Tank ? TankHide : 1f), source, a.Def.Name, a.Def.School);
            _paying = false;
            if (Time < by.NextChargeAt) continue;
            by.NextChargeAt = Time + 1f;
            by.Charges = Math.Min(by.MostCharges, by.Charges + 1);
        }
        return amount;
    }

    /// <summary>What a hit leaves behind on somebody who makes use of being hit.</summary>
    private static void TakeNote(Raider r, float amount)
    {
        if (r.Class.HitGives > 0f && amount > 0f) r.Fuel = MathF.Min(ClassDef.FullFuel, r.Fuel + r.Class.HitGives + r.Gains.Rage);
        foreach (Aura a in r.Auras)
            if (a.Def.Stores > 0f) a.Stored = MathF.Min(a.Def.Stores, a.Stored + amount * (1f / a.Def.DamageTaken - 1f));
    }

    /// <summary>Wards that heal whoever is hit.</summary>
    private void Ward(Raider r)
    {
        int i = r.Auras.FindIndex(a => a.Def.HitHeals > 0f);
        if (i < 0) return;
        Aura ward = r.Auras[i];
        if (--ward.Stacks <= 0) RemoveAura(r, i);
        if (ward.Source is Raider healer) Heal(r, ward.Def.HitHeals, healer, ward.Def.Name, ward.Def.School);
    }

    private static readonly AuraDef StoredShield = new("stored_shield", "Guarded", School.Physical, 6f);

    /// <summary>An aura ran its full time.</summary>
    private void RunOut(Unit unit, Aura a)
    {
        if (a.Stored > 0f)
        {
            Aura shield = ApplyAura(unit, StoredShield, a.Source!);
            shield.AbsorbLeft = a.Stored;
            RefreshMods(unit);
        }
        if (a.Def.EndsWith is not SpellDef end || a.Source is not Raider { Alive: true } by) return;
        if (end.Aim is Aim.Group or Aim.Self) Land(by, end, by);
        else if (PickEnemy(by) is Enemy target && InRange(by, end, target)) Land(by, end, target);
    }

    /// <summary>Nobody without crit costs a roll, so their fights stay as they were.</summary>
    private float Luck(Unit by, Unit on, bool healing = false)
    {
        if (by.Crit <= 0f || Roll() >= by.Crit) return 1f;
        _lucky = true;
        Emit(EventKind.Critical, by.Id, on.Id);
        return healing ? Skills.CritMultiplier : by.Gains.CritDamage;
    }

    private bool _lucky; // since LandOn last looked

    /// <summary>
    /// A critical hit or heal gives a little of what the class lives off: one more charge if the spell builds them, otherwise
    /// some fuel. Damage and healing over time do not count.
    /// </summary>
    private static void Thrive(Raider r, SpellDef spell)
    {
        if (spell.Lights > 0) r.Charges = Math.Min(r.MostCharges, r.Charges + 1);
        else if (r.Class.MostCharges == 0) r.Fuel = MathF.Min(ClassDef.FullFuel, r.Fuel + Skills.CritGives(r.Class));
    }

    private float SoakIntoShields(Unit target, float amount)
    {
        float before = amount;
        for (int i = 0; i < target.Auras.Count && amount > 0f; i++)
        {
            Aura a = target.Auras[i];
            if (a.AbsorbLeft <= 0f) continue;
            float taken = MathF.Min(a.AbsorbLeft, amount);
            a.AbsorbLeft -= taken;
            if (a.Source is Raider shielder && target is Raider)
            {
                shielder.HealingDone += taken;
                Note(LogKind.Healing, shielder, target, a.Def.Name, a.Def.School, taken);
            }
            amount -= taken;
            if (a.AbsorbLeft <= 0f) RemoveAura(target, i--);
        }
        RefreshMods(target);
        Emit(EventKind.Absorb, target.Id, target.Id, amount: before - amount);
        return amount;
    }

    private float BlockSome(Raider raider, float amount, Unit? source)
    {
        float blocked = MathF.Min(amount, raider.Block);
        Emit(EventKind.Blocked, source?.Id ?? raider.Id, raider.Id, amount: blocked);
        if (raider.Thorns > 0f && source is Enemy attacker) Hurt(attacker, raider.Thorns, raider, "Radiant Answer", School.Holy);
        return blocked;
    }

    private void Heal(Raider target, float amount, Raider healer, string what, School school)
    {
        if (!target.Alive) return;
        float luck = Luck(healer, target, healing: true);
        amount *= healer.HealingDoneMod * luck;
        if (target.Auras.Exists(a => a.Def.Effect == Affliction.Corruption)) amount *= 0.5f;
        float real = MathF.Min(amount, target.MaxHp - target.Hp);
        target.Hp += real;
        if (target.HpFraction > 0.9f && target.Auras.Find(a => a.Def.Effect == Affliction.Wound) is Aura wound)
            RemoveAura(target, target.Auras.IndexOf(wound));
        // Only actual recovery costs extra. A self-heal can clear the wound too.
        float urgent = MathF.Min(real, target.Untreated);
        target.Untreated -= urgent;
        if (healer.Def.Role == Role.Healer && healer.Class.Resource == Resource.Mana && real > 0)
        {
            // In a party one healer has to cover the whole mistake. Larger raids share the strain.
            float cost = Raiders.Count == Guild.PartySize ? 1.5f * real + 54f * urgent : 10f * urgent;
            healer.Fuel = MathF.Max(0, healer.Fuel - cost / target.MaxHp);
        }
        healer.HealingDone += real;
        Note(LogKind.Healing, healer, target, what, school, real, amount - real, luck > 1f);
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

    private Aura ApplyAura(Unit target, AuraDef def, Unit source, int stacks = 1)
    {
        if (def.OnlyOne) TakeBack(def, source, target);
        Aura? aura = null;
        foreach (Aura a in target.Auras)
        {
            if (a.Def.Id == def.Id && (!def.PerSource || a.Source == source)) { aura = a; break; }
        }
        if (aura is null)
        {
            aura = new Aura { FirstAt = Time, Def = def, Source = source, SourceId = source.Id, NextTickAt = Time + def.TickEvery, Stacks = Math.Min(def.MaxStacks, stacks) };
            target.Auras.Add(aura);
            if (def.Cleansable && target is Raider) _cleansable++;
        }
        else
        {
            aura.Secondary = false;
            aura.Stacks = Math.Max(aura.Stacks, Math.Min(def.MaxStacks, aura.Stacks + stacks)); // another spell may allow fewer
        }
        if (def.Effect == Affliction.Frostbite && aura.Stacks == 5)
        {
            aura.Stacks = 1;
            CancelCast(target);
            ApplyAura(target, FrozenSolid, source);
        }
        aura.AppliedAt = Time;
        aura.Spot = target.Pos;
        aura.ExpiresAt = Time + def.Duration;
        aura.AbsorbLeft = MathF.Max(aura.AbsorbLeft, def.Absorb * source.Power);
        RefreshMods(target);
        Emit(EventKind.AuraApplied, source.Id, target.Id, def.Id, aura.Stacks, def.Duration, school: def.School);
        return aura;
    }

    private void TakeBack(AuraDef def, Unit source, Unit except)
    {
        foreach (Raider r in Raiders)
        {
            if (r == except) continue;
            int i = r.Auras.FindIndex(a => a.Def.Id == def.Id && a.Source == source);
            if (i < 0) continue;
            RemoveAura(r, i);
            RefreshMods(r);
        }
    }

    private void RemoveAura(Unit unit, int index)
    {
        Aura a = unit.Auras[index];
        unit.Auras.RemoveAt(index);
        if (a.Def.Cleansable && unit is Raider) _cleansable--;
        Emit(EventKind.AuraRemoved, a.SourceId, unit.Id, a.Def.Id, school: a.Def.School);
    }

    private static void RefreshMods(Unit unit)
    {
        float done = 1f, taken = 1f, healing = 1f, haste = 1f, speed = 1f, shield = 0f, growth = 1f, refuel = 1f, price = 1f, block = 0f, thorns = 0f, fester = 1f, drink = 0f;
        bool marked = false, bonded = false, stunned = false, firm = false;
        for (int n = 0; n < unit.Auras.Count; n++)
        {
            Aura a = unit.Auras[n];
            AuraDef d = a.Def;
            growth *= d.Growth;
            fester *= d.Fester;
            drink += d.Drink;
            marked |= d.Grudge != 1f;
            bonded |= d.Toll > 0f;
            stunned |= d.Stuns;
            firm |= d.Firm;
            refuel *= d.Refuel;
            price *= d.Price;
            block += d.Block;
            thorns += d.Thorns;
            if (d.PerSource && (d.DamageTaken != 1f || d.DamageDone != 1f) && unit.Auras.FindIndex(x => x.Def.Id == d.Id) < n) continue; // a mark counts once, whoever left it
            for (int i = 0; i < a.Stacks; i++)
            {
                done *= d.DamageDone;
                if (d.Toll <= 0f) taken *= d.DamageTaken; // see PayTolls
                healing *= d.HealingDone;
                haste *= d.Haste;
                speed *= d.Speed;
            }
            shield += a.AbsorbLeft;
        }
        (unit.DamageDoneMod, unit.DamageTakenMod, unit.HealingDoneMod) = (done * unit.Power * unit.Gains.Damage, taken * unit.Toughness, healing * unit.Power * unit.Gains.Healing);
        (unit.HasteMod, unit.SpeedMod, unit.Shield) = (haste * unit.Quickness, speed, shield);
        // Haste from gear also quickens what works over time, and the energy that comes back by itself. Mana does not: whoever is faster runs dry sooner.
        fester *= unit.Quickness;
        growth *= unit.Quickness;
        if (unit is Raider { Class.Resource: Resource.Energy }) refuel *= unit.Quickness;
        (unit.FesterMod, unit.Drink) = (fester, drink);
        (unit.Marked, unit.Bonded, unit.Stunned, unit.Firm) = (marked, bonded, stunned, firm);
        (unit.GrowthMod, unit.RefuelMod, unit.PriceMod, unit.Block, unit.Thorns) = (growth, refuel, price, block, thorns);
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
                a.NextTickAt += a.Def.TickEvery / (a.Source is not Raider ticker ? 1f : a.Def.Harmful ? ticker.FesterMod : ticker.GrowthMod);
                float amount = a.Def.TickAmount * a.Stacks;
                if (a.Def.Effect == Affliction.Poison) amount *= 1f + 0.1f * MathF.Min(11, MathF.Floor((Time - a.FirstAt + 0.01f) / 2f) - 1);
                if (a.Def.Effect == Affliction.Frostbite && Time < a.ExpiresAt && Time - a.AppliedAt >= 3.99f)
                {
                    float end = a.ExpiresAt;
                    ApplyAura(unit, a.Def, a.Source ?? Boss);
                    a.ExpiresAt = end;
                }
                if (a.Def.Effect == Affliction.Contagion && !a.Secondary) SpreadInfection(unit, a);
                if (a.Def.Field > 0f) BurnTheField(a, amount);
                else if (a.Def.Pool > 0f) FillThePool(a, amount);
                else if (a.Def.Harmful)
                {
                    Hurt(unit, amount * (unit is Raider ? _tuning.Mechanics : 1f), a.Source, a.Def.Name, a.Def.School);
                    if (a.Def.Cloud > 0f && a.Source is Raider poisoner) Choke(unit, a.Def, amount, poisoner);
                    if (a.Source is Raider { Alive: true, Drink: > 0f } drinker) Heal(drinker, drinker.Drink, drinker, a.Def.Name, a.Def.School);
                }
                else if (unit is Raider friend && a.Source is Raider healer) Heal(friend, amount, healer, a.Def.Name, a.Def.School);
                if (!unit.Alive) return;
                i = unit.Auras.IndexOf(a); // a tick may break a shield or heal a wound
            }
            if (Time < a.ExpiresAt) continue;
            RemoveAura(unit, i--);
            changed = true;
            if (unit is Raider r && a.Def.Cleansable)
            {
                Review(r, a, Removal.Expired);
                ResolveDebuff(r, a, false);
                if (!unit.Alive) return;
                i = Math.Min(i, unit.Auras.Count - 1);
            }
            if (a.Stored > 0f || a.Def.EndsWith is not null) (_ranOut ??= []).Add(a);
        }
        if (changed) RefreshMods(unit);
        if (_ranOut is not { Count: > 0 } over) return;
        _ranOut = null;
        foreach (Aura a in over) RunOut(unit, a);
    }

    private List<Aura>? _ranOut;

    private void FillThePool(Aura pool, float amount)
    {
        var by = (Raider)pool.Source!;
        foreach (Raider r in Raiders)
            if (r.Alive && Vector2.DistanceSquared(r.Pos, pool.Spot) <= pool.Def.Pool * pool.Def.Pool) Heal(r, amount, by, pool.Def.Name, pool.Def.School);
    }

    private void BurnTheField(Aura field, float amount)
    {
        var by = (Raider)field.Source!;
        if (field.Def.Shoots)
        {
            Enemy? target = PickEnemy(by);
            if (target is null || !InBlast(field.Spot, field.Def.Field, target)) target = NextEnemy(field.Spot, field.Def.Field, 0);
            if (target is not null) Hurt(target, amount, by, field.Def.Name, field.Def.School);
            return;
        }
        for (int i = 0; i < Enemies.Count; i++)
        {
            Enemy e = Enemies[i];
            if (!e.Alive || !InBlast(field.Spot, field.Def.Field, e)) continue;
            Hurt(e, amount, by, field.Def.Name, field.Def.School);
            Attract(by, e);
        }
    }

    /// <summary>A cloud around its carrier, who has already been hurt.</summary>
    private void Choke(Unit carrier, AuraDef cloud, float amount, Raider by)
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            Enemy e = Enemies[i];
            if (e != carrier && e.Alive && InBlast(carrier.Pos, cloud.Cloud, e)) Hurt(e, amount, by, cloud.Name, cloud.School);
        }
    }

    // ---- death ----------------------------------------------------------------------------

    private Enemy? NearestWithout(Unit from, AuraDef aura, Raider by)
    {
        Enemy? best = null;
        float bestSq = 100f; // 10 metres
        foreach (Enemy e in Enemies)
        {
            float distSq = Vector2.DistanceSquared(e.Pos, from.Pos);
            if (e.Alive && e != from && distSq <= bestSq && !CarriesAny(e, aura.Id, by)) (best, bestSq) = (e, distSq);
        }
        return best;
    }

    /// <summary>How many raiders trinkets save from a killing blow in one fight. Without a limit, a raid in which everybody wears one hardly ever loses.</summary>
    public const int SavedByTrinkets = 2;
    private int _savedByTrinkets;

    private void Die(Unit unit)
    {
        if (unit is Raider { CheatedDeath: false } stubborn && stubborn.Has(Quirk.CheatDeath) && (stubborn.Undying || _savedByTrinkets < SavedByTrinkets))
        {
            if (!stubborn.Undying) _savedByTrinkets++;
            stubborn.CheatedDeath = true;
            stubborn.Hp = stubborn.MaxHp * 0.25f;
            stubborn.DefensiveUntil = MathF.Max(stubborn.DefensiveUntil, Time + 2f);
            Emit(EventKind.Defensive, stubborn.Id, duration: 2f);
            Say(stubborn, Moment.CheatDeath);
            return;
        }

        CancelCast(unit);
        unit.Moving = false;
        if (unit is Raider gone) { ReviewDeath(gone); gone.Falls++; gone.Raising = null; gone.SpecialUntil = 0f; }
        for (int i = unit.Auras.Count - 1; i >= 0; i--)
        {
            Aura a = unit.Auras[i];
            RemoveAura(unit, i);
            if (a.Def.Infectious && a.Source is Raider { Alive: true } by && NearestWithout(unit, a.Def, by) is Enemy next) ApplyAura(next, a.Def, by);
        }
        RefreshMods(unit);
        Emit(EventKind.Death, unit.Id);

        if (unit is Raider fallen)
        {
            Mourn(fallen);
            return;
        }
        foreach (Raider r in Raiders)
        {
            if (r.Alive && r.Has(Quirk.KillRush)) Array.Clear(r.KitReadyAt);
        }
    }
}
