using System.Numerics;

namespace RaidFight.Sim;

// What a boss can do that makes the raid work together: ice to break, a hunt to end, fire to leave, graves to fill, a chain to pull.

/// <summary>Closes the caster in ice worth a share of its health. While it holds, nobody can interrupt the cast. Goes on OnStart.</summary>
public sealed record Shell(AuraDef Ice, float Share, string Closes, string Breaks) : Piece
{
    internal override void Run(Fight fight, Enemy by) => fight.CloseUp(this, by);
}

/// <summary>The boss leaves the tank and goes for whoever is hurt most, until somebody taunts it or it loses interest.</summary>
public sealed record Hunt(AuraDef Mark) : Piece
{
    internal override void Run(Fight fight, Enemy by) => fight.GoHunting(this, by);
}

public sealed partial class Fight
{
    // ---- a shell of ice -----------------------------------------------------------------------------

    private Shell? _shell;

    internal void CloseUp(Shell s, Enemy by)
    {
        _shell = s;
        Aura ice = ApplyAura(by, s.Ice with { Duration = by.CastEndsAt - Time }, by);
        ice.AbsorbLeft = by.MaxHp * s.Share;
        RefreshMods(by);
        Emit(EventKind.Phase, by.Id, text: s.Closes); // or they save their kicks and wonder
    }

    private void StepShell()
    {
        if (_shell is not Shell s || Boss.FindAura(s.Ice.Id) is not null) return;
        _shell = null;
        if (Boss.CanStop) Emit(EventKind.Phase, Boss.Id, text: s.Breaks);
    }

    // ---- a hunt -------------------------------------------------------------------------------------

    private Raider? _prey;
    private AuraDef? _preyMark;
    private float _huntUntil;

    internal void GoHunting(Hunt h, Enemy by)
    {
        Raider? weakest = null;
        foreach (Raider r in Raiders)
            if (r.Alive && r.Role != Role.Tank && (weakest is null || r.HpFraction < weakest.HpFraction)) weakest = r;
        if (weakest is null) return;
        (_prey, _preyMark, _huntUntil) = (weakest, h.Mark, Time + h.Mark.Duration);
        by.Target = weakest;
        ApplyAura(weakest, h.Mark, by);
    }

    private void StepHunt()
    {
        if (_prey is not Raider prey) return;
        if (prey.Alive && Boss.Target == prey && Time < _huntUntil) return;
        _prey = null;
        if (Boss.Target == prey) Boss.Target = null; // and back to the tank
        int at = prey.Auras.FindIndex(a => a.Def.Id == _preyMark!.Id);
        if (at < 0) return;
        RemoveAura(prey, at);
        RefreshMods(prey);
    }

    // ---- fire that feeds ----------------------------------------------------------------------------

    private const float FedEvery = 1.5f, ClearOfFire = 2.6f; // he is not held to the metre
    private float _nextFedAt, _firesCameAt = -100f, _looksAtFireAt = float.MaxValue;

    private bool Feeds(Hazard h, Vector2 boss, float margin = 0f) =>
        h.Feeds is not null && Vector2.Distance(boss, h.Center) < h.Radius + Boss.Reach * 0.3f + margin;

    /// <summary>He stands in fire that makes him stronger, or will when it lands.</summary>
    public bool StandsInHisFire()
    {
        foreach (Hazard h in Hazards) if (Feeds(h, Boss.Pos)) return true;
        return false;
    }

    /// <summary>The nearest place where no fire reaches him.</summary>
    public Vector2 ClearOfFires()
    {
        Vector2 best = Boss.Pos;
        float most = float.MinValue, room = ArenaRadius - Boss.Reach - 2f;
        for (float far = 3f; far <= 12f; far += 1.5f)
        for (int i = 0; i < Around.Length; i++)
        {
            Vector2 spot = Boss.Pos + Around[i] * far;
            if (spot.LengthSquared() > room * room) continue;
            float score = -far;
            foreach (Hazard h in Hazards) if (Feeds(h, spot, ClearOfFire)) score -= 20f;
            if (score > most) (best, most) = (spot, score);
        }
        return best;
    }

    /// <summary>Sent clear of the fire, they may stop short, but not in it: anybody can see where it burns.</summary>
    private Vector2 OutOfHisFire(Vector2 meant, Vector2 spot)
    {
        foreach (Hazard h in Hazards) if (Feeds(h, spot, ClearOfFire) && !Feeds(h, meant, ClearOfFire * 0.5f)) return meant;
        return spot;
    }

    private void StepFires()
    {
        if (Time >= _nextFedAt)
        {
            foreach (Hazard h in Hazards)
            {
                if (!h.Impacted || !Feeds(h, Boss.Pos)) continue;
                _nextFedAt = Time + FedEvery;
                ApplyAura(Boss, h.Feeds!, Boss);
                break;
            }
        }
        // On their own, tanks rarely see what the fire does for him. A warning helps.
        if (Time < _looksAtFireAt) return;
        _looksAtFireAt = float.MaxValue;
        if (Boss.Target is Raider { Role: Role.Tank } tank && StandsInHisFire()
            && Roll() < 0.2f * tank.Def.Personality.Awareness + 0.4f * Prepared(tank, CallKind.Dodge)) DragTo(ClearOfFires());
    }

    private void NoticeFire(Hazard h)
    {
        if (h.Feeds is null || Time < _firesCameAt + 5f) return;
        _firesCameAt = Time;
        _looksAtFireAt = h.ImpactAt + 1f;
    }

    // ---- what is left where something went off ---------------------------------------------------------

    /// <summary>Something grows where it burst, and stays.</summary>
    private void Sprout(Hazard h) => AddZone(h.Sprouts!, Boss, h.Center, h.Direction, 1f, null);

    /// <summary>Too few stood on the grave, so whoever lies in it gets up.</summary>
    private void Rise(Hazard h)
    {
        EnemyDef who = h.Rises!;
        Enemy add = NewEnemy($"add{_nextAddId++}", who, who.Health * DamageDealers[Tier] / DamageDealers[0] / h.Among * Encounter.Hardness, false);
        add.Pos = h.Center;
        add.NextSwingAt = Time + 2f;
        Enemies.Add(add);
        _byId[add.Id] = add;
        Emit(EventKind.AddSpawn, add.Id);
        NoticeAdds();
    }

    /// <summary>Enough hands on the chain: down she comes.</summary>
    private void PullDown(Hazard h)
    {
        Emit(EventKind.Phase, Boss.Id, text: h.Opens);
        Daze(Boss);
    }
}
