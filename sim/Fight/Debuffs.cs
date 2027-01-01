using System.Numerics;

namespace RaidFight.Sim;

public enum Affliction { None, Poison, Bomb, Molten, Unstable, Frostbite, Corruption, Contagion, Wound }
public enum Removal { Clean, Unsafe, Expired, Death, Lost }
public sealed record DispelEvent(float At, Removal Result, string Target, string Effect, string Healer, float Delay);

public sealed record Afflict(AuraDef Aura) : Piece
{
    internal override void Run(Fight fight, Enemy by) => fight.AfflictOne(by, Aura);
}

public sealed partial class Fight
{
    private int _cleansable;
    public List<DispelEvent> DispelLog { get; } = [];

    private static readonly AuraDef FrozenSolid = new("frozen_solid", "Frozen Solid", School.Frost, 2f) { Harmful = true, Stuns = true };
    private static readonly AuraDef Light = new("purifying_light", "Purifying Light", School.Holy, 6f) { Absorb = 8f };
    private static readonly AuraDef Remedy = new("natural_remedy", "Natural Remedy", School.Nature, 6f) { TickEvery = 2f, TickAmount = 3f };
    private static readonly Zone Blood = new("molten_blood", "Molten Blood", School.Fire, HazardShape.Circle, 3f)
        { Delay = 0.8f, Damage = 8f, Lasts = 12f, Burn = 5f };

    internal void AfflictOne(Enemy by, AuraDef aura)
    {
        PickTargets(TargetRule.RandomNonTank, 1, by);
        if (_picked.Count > 0) ApplyAura(_picked[0], aura, by);
    }

    private void SpreadInfection(Unit carrier, Aura a)
    {
        // Only the original infection spreads. Copies never outlive it.
        if (Time >= a.ExpiresAt) return;
        foreach (Raider other in Raiders)
        {
            if (!other.Alive || other == carrier || Vector2.DistanceSquared(other.Pos, carrier.Pos) > 25f || other.FindAura(a.Id) != null) continue;
            Aura copy = ApplyAura(other, a.Def, a.Source ?? Boss);
            copy.Secondary = true;
            copy.ExpiresAt = a.ExpiresAt;
            break;
        }
    }

    public bool UnsafeDispel(Unit carrier, Aura a)
    {
        float range = a.Def.Effect switch { Affliction.Molten => 9f, Affliction.Unstable => 36f, _ => 0f };
        if (range > 0)
            foreach (Raider other in Raiders)
                if (other.Alive && other != carrier && Vector2.DistanceSquared(other.Pos, carrier.Pos) <= range) return true;
        return false;
    }


    private void ResolveDebuff(Raider carrier, Aura a, bool dispelled)
    {
        switch (a.Def.Effect)
        {
            case Affliction.Molten:
                AddZone(Blood, Boss, carrier.Pos, Vector2.UnitX, 1f, null);
                break;
            case Affliction.Unstable when dispelled:
            case Affliction.Bomb when !dispelled:
                foreach (Raider r in Raiders)
                {
                    bool bomb = a.Def.Effect == Affliction.Bomb;
                    if (r.Alive && (bomb || r != carrier && Vector2.DistanceSquared(carrier.Pos, r.Pos) <= 36f))
                        Hurt(r, (bomb ? 15f : 20f) * _tuning.Mechanics, a.Source, a.Def.Name, a.Def.School);
                }
                break;
        }
    }

    private void Review(Raider target, Aura a, Removal result, Raider? healer = null) =>
        DispelLog.Add(new(Time - PulledAt, result, target.Name, a.Def.Name, healer?.Name ?? "", Time - a.FirstAt));

    private void ReviewDeath(Raider r)
    {
        foreach (Aura a in r.Auras) if (a.Def.Cleansable) Review(r, a, Removal.Lost);
        DispelLog.Add(new(Time - PulledAt, Removal.Death, r.Name, r.LastHits.Count > 0 ? r.LastHits[^1].What : "", "", 0));
    }

    private bool CanDispel(Raider r) => r.Alive && r.Role == Role.Healer && Time >= r.DispelReadyAt
        && Time >= r.KnockedUntil && !r.Stunned && !IsLockedUp(r) && !IsDragged(r);

    private bool TryDispel(Raider r, Raider? wanted = null, bool automatic = false, bool ordinary = false)
    {
        if (_cleansable == 0 || !CanDispel(r)) return false;
        Raider? first = CleanseOne(r, wanted, automatic, null, ordinary);
        if (first is null) return false;
        r.DispelReadyAt = Time + (r.Has(Quirk.QuickCleanse) ? 6f : 8f);
        if (r.Has(Quirk.CleansingTide) && r.Alive) CleanseOne(r, null, false, first);
        return true;
    }

    private Raider? CleanseOne(Raider r, Raider? wanted, bool automatic, Raider? first, bool ordinary = false)
    {
        Raider? best = null;
        Aura? selected = null;
        float highest = -1f;
        Personality p = r.Def.Personality;
        float recognition = 2f + 10f * (1f - p.Awareness) + 4f * r.Stress * (1f - p.Composure);
        foreach (Raider o in Raiders)
        {
            if (!o.Alive || (wanted != null && o != wanted) || !CanHeal(r, o)) continue;
            if (first != null && (first == o || Vector2.DistanceSquared(first.Pos, o.Pos) > 64f)) continue;
            foreach (Aura a in o.Auras)
            {
                if (!a.Def.Cleansable || (wanted == null && UnsafeDispel(o, a))) continue;
                float age = Time - a.FirstAt;
                bool bomb = a.Def.Effect == Affliction.Bomb;
                if (automatic && ordinary != (a.Def.Effect == Affliction.None)) continue;
                if (automatic && !ordinary)
                {
                    float wait = recognition * (bomb ? 0.55f : 1f) / MathF.Sqrt(a.Stacks);
                    if (age < wait || (r.Casting != null && age < wait + 3f * p.Greed)) continue;
                }
                float score = (bomb ? 100f : 0f) + 3f * a.Stacks + 5f * (1 - o.HpFraction) + MathF.Min(age, 12f);
                if (score > highest) (best, selected, highest) = (o, a, score);
            }
        }
        if (best == null || selected == null) return null;
        Review(best, selected, UnsafeDispel(best, selected) ? Removal.Unsafe : Removal.Clean, r);
        r.Dispels++;
        RemoveAura(best, best.Auras.IndexOf(selected));
        RefreshMods(best);
        Emit(EventKind.Dispelled, r.Id, best.Id, selected.Id);
        if (r.Has(Quirk.PurifyingLight)) ApplyAura(best, Light, r);
        if (r.Has(Quirk.NaturalRemedy)) ApplyAura(best, Remedy, r);
        ResolveDebuff(best, selected, true);
        return best;
    }
}
